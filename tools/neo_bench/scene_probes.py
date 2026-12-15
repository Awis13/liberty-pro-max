"""Image-space diagnostics for the additional isolated temporal input scenes."""
import math
import re
import struct

import cv2 as cv
import numpy as np

from isolation import require
from metrics import read_scene

SCENES = ('night', 'joints', 'interface', 'glass', 'lod')
JOINTS = {
    417: 'pelvis', 418: 'left thigh', 419: 'left calf', 420: 'left foot', 421: 'left toe',
    423: 'right thigh', 424: 'right calf', 425: 'right foot', 1200: 'right toe',
    1202: 'spine', 1203: 'upper spine', 1204: 'neck', 1205: 'head',
    1216: 'left clavicle', 1217: 'left upper arm', 1218: 'left forearm', 1219: 'left hand',
    1223: 'right clavicle', 1224: 'right upper arm', 1225: 'right forearm', 1232: 'right hand',
}


def vehicle_samples(log, inputs):
    lines = re.findall(r'bench: vehicle (\d+) (\w+) (\w+) (\w+) ([-.\d]+) ([-.\d]+) ([-.\d]+) windows (\d+)', log)
    require(len(lines) == len(inputs) and len({r[1:4] for r in lines}) == 1, 'vehicle changed or missing')
    handle, address, model = lines[0][1:4]
    require(all(int(v, 16) not in (0, 0xffffffff) for v in (address, model, handle)), 'invalid vehicle')
    traces = {}
    pattern = r'gfx: shot owner (\d+) ([0-9A-F]{16}) draws (\d+) triangles (\d+) new (\d+) reused (\d+) matched (\d+)'
    for serial, owner, *stats in re.findall(pattern, log):
        # CPool slot address and generation, vehicle pool tag 0.
        if owner[8:] != address or owner[:4] != '00' + handle[-2:]:
            continue
        require(int(serial) not in traces, 'multiple owners for one vehicle')
        traces[int(serial)] = dict(owner=owner, **dict(zip(
            ('draws', 'triangles', 'fresh', 'reused', 'matched'), map(int, stats))))
    samples = []
    for i, (row, scene) in enumerate(zip(lines, inputs)):
        require(int(row[0]) == i, 'unordered vehicle readbacks')
        samples.append(dict(position=list(map(float, row[4:7])), windows=int(row[7]),
                            geometry=traces.get(scene['serial'])))
    require(len({s['geometry']['owner'] for s in samples if s['geometry']}) <= 1, 'vehicle owner changed')
    return samples


def project_joint(point, vp, size):
    p = np.append(point, 1.) @ vp
    require(np.isfinite(p).all() and p[3] > 0, 'unprojectable joint')
    xy = ((p[:2]/p[3])*[.5, -.5]+.5)*size
    return xy, p[3]


def joint_samples(log, positions):
    entries = re.findall(r'bench: joint (\d+) (\d+) ([-.\d]+) ([-.\d]+) ([-.\d]+)', log)
    require(len(entries) == len(positions)*len(JOINTS), 'incomplete skeleton')
    result = [{} for _ in positions]
    for index, tag, *xyz in entries:
        i, bone = int(index), int(tag)
        require(i < len(result) and bone in JOINTS and bone not in result[i], 'unknown or duplicate joint')
        point = list(map(float, xyz))
        require(math.dist(point, positions[i]) < 2, 'joint outside actor')
        result[i][bone] = point
    for pose in result:
        require(math.dist(pose[417], pose[1205]) > .25, 'degenerate player skeleton')
    return result


def joint_checks(samples, frames, inputs, rows):
    # Compare joint-centre travel with local *visible surface* motion.
    # Joint centres can lie under the skin. Exclude samples where a closer
    # surface is likely to hide the joint or the joint is outside the view.
    visible, camera, gpu = [], [], []
    labels = {name: [] for name in JOINTS.values()}
    prev = None
    for i, (frame, scene, pose) in enumerate(zip(frames, inputs, samples)):
        h, w = frame['z'].shape
        near, far = scene['near'], scene['far']
        cur = {}
        joints = rows[i]['joints'] = {}
        for tag, xyz in pose.items():
            name = JOINTS[tag]
            xy, depth = project_joint(xyz, frame['vp'], (w, h))
            u, v = np.floor(xy+scene['jitter']).astype(int)
            result = joints[name] = dict(xy=xy.tolist())
            if not (3 <= u < w-3 and 3 <= v < h-3):
                continue
            patch = np.s_[v-3:v+4, u-3:u+4]
            z = frame['z'][patch]
            distance = near*far/(near + (far-near)*z)
            ok = (abs(distance-depth) < .24) & ~frame['mask'][patch]
            result['samples'] = int(ok.sum())
            if ok.sum() < 15:
                continue
            cur[tag] = xy
            if prev is None or tag not in prev:
                continue
            ref = prev[tag]-xy
            mv = np.median(frame['flow'][patch][ok], axis=0)
            clip = np.array([2*(u+.5)/w-1, 1-2*(v+.5)/h, np.median(z[ok]), 1.])
            old = clip @ frame['matrix']
            predicted = (old[:2]/old[3]-clip[:2])*[w/2, -h/2]
            epe, baseline = math.dist(mv, ref), math.dist(predicted, ref)
            labels[name].append(epe)
            gpu.append(epe)
            camera.append(baseline)
            result.update(joint_motion_px=ref.tolist(), surface_motion_px=mv.tolist(),
                          difference_px=epe, camera_difference_px=baseline)
        visible.append(len(cur))
        prev = cur
    summary = {k: dict(pairs=len(v), median_px=float(np.median(v)) if v else None) for k, v in labels.items()}
    return dict(pairs=len(gpu), depth_consistent=visible, by_joint=summary,
                median_px=float(np.median(gpu)) if gpu else None,
                p95_px=float(np.percentile(gpu, 95)) if gpu else None,
                camera_median_px=float(np.median(camera)) if camera else None)


def overlay_metrics(final, scene, baseline, rect):
    # Evaluate the pattern visible only after compositing and measure
    # how much of that same spatial signal is already present in the scene.
    a, b, c = (im[rect].astype('f') for im in (final, scene, baseline))
    overlay = a-b
    strong = np.max(np.abs(overlay), axis=2) > 30
    result = dict(overlay_pixels=int(strong.sum()))
    if strong.any():
        weight = overlay[strong]
        result['scene_projection'] = float(((b-c)[strong]*weight).sum()/(weight*weight).sum())
    return result


def interface_checks(folder, log, rows, read, panel, tests, details):
    events = re.findall(r'gfx: motion shot (\d+) (phone|closed|map|resumed)\.bmp', log)
    require([name for _, name in events] == ['phone', 'closed', 'map', 'resumed'] and
            all(int(a[0]) < int(b[0]) for a, b in zip(events, events[1:])), 'incomplete UI sequence')
    rect = np.s_[800:, 500:1420]
    baseline = read(1)['rgb']
    def final_image(name):
        image = cv.imread(str(folder / (name+'.bmp')))
        require(image is not None and image.shape == baseline.shape, 'missing UI screenshot')
        return image
    visuals = []
    for i, row in enumerate(rows):
        final, scene = final_image(f'motion-{i}'), read(i)['rgb']
        row['subtitle'] = overlay_metrics(final, scene, baseline, rect)
        if i == 4:
            visuals += [panel(final[rect], 'Subtitle · final'), panel(scene[rect], 'Subtitle · scene')]
    tests['subtitle appears after composite and clears'] = all(
        r['subtitle']['overlay_pixels'] > 500 and abs(r['subtitle']['scene_projection']) < .02
        if 3 <= i <= 6 else r['subtitle']['overlay_pixels'] < 50 for i, r in enumerate(rows))

    serial = read_scene(folder/'motion-9.bmp.motion.scene', [1920, 1200])['serial']
    images = {}
    for _, name in events:
        final = final_image(name)
        path = folder / (name+'.bmp.motion')
        source = folder / (path.name+'.scene')
        info = details[name] = dict(scene_present=source.exists(), motion_present=path.exists())
        if path.exists():
            with path.open('rb') as f:
                w, h, mask, reset = struct.unpack('<4I', f.read(16))
            require((w, h, mask) == (1286, 804, 1) and reset in (0, 1) and path.stat().st_size == 80+w*h*9,
                    'bad UI motion readback')
            info['reset'] = bool(reset)
        scene = None
        if source.exists():
            header = read_scene(source, [1920, 1200])
            require(header['serial'] > serial and path.exists(), 'stale UI scene')
            serial = info['serial'] = header['serial']
            scene = np.fromfile(source, 'u1', offset=struct.calcsize('<4IQ20f')).reshape(1200, 1920, 4)[..., :3].copy()
        images[name] = final, scene
    rect = np.s_[400:, 1420:]
    phone, closed = images['phone'], images['closed']
    if phone[1] is not None and closed[1] is not None:
        for name, pair in [('phone', phone), ('closed', closed)]:
            details[name].update(overlay_metrics(*pair, closed[1], rect))
        visuals += [panel(im[rect], label) for im, label in
                    [(phone[0], 'Phone · final'), (phone[1], 'Phone · scene'), (closed[0], 'After closing')]]
    tests['phone confined to final image and closes'] = (
        details['phone'].get('overlay_pixels', 0) > 10000 and
        abs(details['phone'].get('scene_projection', 1)) < .05 and
        details['closed'].get('overlay_pixels', 10000) < 2000)
    menu = images['map'][0]
    rect = np.s_[200:950, 300:1620]
    change = cv.absdiff(menu[rect], closed[0][rect]).max(axis=2)
    details['map']['changed_fraction'] = float(np.mean(change > 30))
    details['pause_states'] = list(map(int, re.findall(r'bench: paused ([01])', log)))
    tests['pause menu changes the view and gameplay resumes'] = (
        details['pause_states'] == [0, 1, 0] and
        details['map']['changed_fraction'] > .5 and details['resumed']['scene_present'] and
        float(np.mean(cv.absdiff(images['resumed'][0][rect], closed[0][rect]).max(axis=2) > 30)) < .4)
    if tests['pause menu changes the view and gameplay resumes']:
        tests['no temporal scene published for menu-only view'] = not (
            details['map']['scene_present'] or details['map']['motion_present'])
    visuals += [panel(menu, 'Pause map · final'), panel(images['resumed'][0], 'Resumed gameplay')]
    return visuals


def lod_checks(samples, tests, details):
    history = [s['geometry'] for s in samples]
    active = [g for g in history if g]
    tests['same vehicle recedes by at least 50 metres'] = (
        samples[0]['position'][0]-samples[-1]['position'][0] > 50)
    tests['vehicle geometry available throughout'] = len(active) == len(samples)
    transitions = []
    for i in range(1, len(history)):
        a, b = history[i-1:i+1]
        if a and b and b['triangles'] < a['triangles']*.75 and b['fresh']:
            transitions.append(i)
    details['geometry_changes'] = transitions
    tests['substantial drop in triangle count with fresh geometry'] = bool(transitions)
    tests['no prior positions on new geometry'] = (any(g['fresh'] for g in active)
                                                    and not any(g['reused'] for g in active))
    tests['history recovers after replacement'] = bool(transitions) and all(
        any(g and g['matched'] and not g['fresh'] for g in history[i+1:i+4]) for i in transitions)


def road_residual(now, old, grid):
    # Areas either side of the player's vehicle. Compare road-like depths
    # only when correspondence lands in frame and the old depth agrees
    # with the current surface projected through the camera.
    h, w = now['z'].shape
    roi = np.s_[int(.57*h):int(.93*h), int(.14*w):int(.86*w)]
    x = grid[roi][..., 0]/w
    z = now['z'][roi]
    coords = grid[roi]+now['flow'][roi]
    clip = np.empty((*z.shape, 4), 'f')
    clip[..., :2] = (grid[roi]+.5)*[2/w, -2/h]+[-1, 1]
    clip[..., 2] = z
    clip[..., 3] = 1
    prev = clip @ now['matrix']
    # The matrix consumes stored reverse Z but produces ordinary clip Z.
    expected = 1 - prev[..., 2]/np.maximum(prev[..., 3], 1e-6)
    old_z = cv.remap(old['z'], coords, None, cv.INTER_NEAREST)
    visible = ((x < .40) | (x > .67)) & (z > .001) & (prev[..., 3] > 0)
    visible &= (abs(old_z-expected) < .02*expected) & ~now['mask'][roi]
    pixels = int(visible.sum())
    if not pixels:
        return dict(samples=0)
    prev_rgb = cv.remap(old['image'], coords, None, cv.INTER_LINEAR)
    residual = cv.absdiff(now['image'][roi], prev_rgb).mean(axis=-1)[visible]
    return dict(samples=pixels, p95_rgb=float(np.percentile(residual, 95)),
                over_20_fraction=float(np.mean(residual > 20)))


def weather_checks(log, rows, tests):
    weather = re.findall(r'bench: weather (\d+) hour (\d+) type (\d+) rain ([.\d]+)', log)
    require(len(weather) == len(rows), 'incomplete weather readback')
    for i, (n, hour, kind, rain) in enumerate(weather):
        require(int(n) == i, 'weather out of order')
        rows[i]['weather'] = dict(hour=int(hour), kind=int(kind), rain=float(rain))
    tests['night and continuous rain confirmed by game'] = all(
        int(hour) == 23 and int(kind) == 4 and 0 < float(rain) <= 1.01 for _, hour, kind, rain in weather)


def glass_checks(samples, read, panel, tests, details):
    # Compare stable periods on each side of the change, not the transition.
    # Require image evidence in addition to the native window state.
    before, after = read(2), read(11)
    rect = np.s_[145:350, 370:915]
    a, b = before['image'][rect], after['image'][rect]
    change = cv.absdiff(a, b).max(axis=2)
    noise = np.maximum(cv.absdiff(a, read(1)['image'][rect]).max(axis=2),
                       cv.absdiff(b, read(10)['image'][rect]).max(axis=2))
    changed = (change > 20) & (noise < 8)
    stable = np.abs(before['z'][rect] - after['z'][rect]) < .00004
    unmarked = changed & stable & ~before['mask'][rect] & ~after['mask'][rect]
    details.update(changed=int(changed.sum()), similar_depth=int((changed & stable).sum()),
                   similar_depth_unmasked=int(unmarked.sum()))
    tests['intact side glass removed'] = (all(s['windows'] for s in samples[:4])
                                          and all(not s['windows'] for s in samples[5:]))
    tests['stationary vehicle during change'] = all(
        math.dist(samples[0]['position'], s['position']) < .1 for s in samples)
    tests['visible change in window area'] = details['changed'] > 150
    tests['no sizable unmarked change at similar depth'] = details['similar_depth_unmasked'] < 100
    return [panel(a, 'Before'), panel(b, 'After'), panel(unmarked.astype('u1')*255, 'Unmasked · similar depth')]


def probe(folder, meta, rows, tests, notes, read, panel):
    kind = meta['shots']
    log = (folder/'game.log').read_text(errors='replace')
    details, visuals = {}, []
    if kind == 'interface':
        visuals = interface_checks(folder, log, rows, read, panel, tests, details)
        notes.append('Phone and menu shots are separated in time. No adjacent-frame scores across pauses.')
    if kind == 'night':
        weather_checks(log, rows, tests)
        tests['road-side areas have depth-consistent samples'] = all(
            row['road']['samples'] > 500 for row in rows[1:])
        if tests['road-side areas have depth-consistent samples']:
            details['max_road_p95_rgb'] = max(r['road']['p95_rgb'] for r in rows[1:])
        for i in [0, len(rows)//2, len(rows)-1]:
            visuals.append(panel(read(i)['image'], f'Night drive · {i}'))
        notes.append('Image residuals include rain, evolving lighting and reflections. No particle ground truth.')
    if kind in ('glass', 'lod'):
        samples = vehicle_samples(log, meta['scene_inputs'])
        for row, sample in zip(rows, samples):
            row['vehicle'] = sample
        if kind == 'glass':
            visuals = glass_checks(samples, read, panel, tests, details)
            notes.append('Similar depth is a screen-space proxy. A mask cannot identify every transparent surface.')
        else:
            lod_checks(samples, tests, details)
            for i in details['geometry_changes'][:3]:
                for j in range(i-1, min(i+2, len(rows))):
                    visuals.append(panel(read(j)['image'], f'Geometry transition · {j}'))
            notes.append('A triangle-count step and new mesh keys indicate a likely LOD transition, not an engine LOD ID.')
    if kind == 'joints':
        poses = joint_samples(log, meta['positions'])
        frames = (read(i) for i in range(len(rows)))
        details = joint_checks(poses, frames, meta['scene_inputs'], rows)
        tests['every joint has at least two comparable pairs'] = all(
            r['pairs'] >= 2 for r in details['by_joint'].values())
        tests['surface movement follows joints better than camera alone'] = (
            details['pairs'] > 0 and details['median_px'] < details['camera_median_px'])
        notes.append('Surface velocities can differ from joint centres due to rotation, skinning and visibility. '
                     'The joint comparison is diagnostic and has no hard subpixel accuracy target.')
        for i in (1, 4, 8):
            annotated = read(i)['image'].copy()
            for joint in rows[i]['joints'].values():
                xy = np.array(joint['xy'])
                if 'joint_motion_px' in joint:
                    for key, color in [('joint_motion_px', (60, 230, 85)), ('surface_motion_px', (0, 140, 255))]:
                        end = tuple(np.rint(xy+joint[key]).astype(int))
                        cv.line(annotated, tuple(np.rint(xy).astype(int)), end, color, 2, cv.LINE_AA)
                cv.circle(annotated, tuple(np.rint(xy).astype(int)), 3, (255, 255, 255), -1)
            visuals.append(panel(annotated[260:, 330:900], f'Frame {i} · joints green, surfaces orange'))
    return details, ''.join(visuals)
