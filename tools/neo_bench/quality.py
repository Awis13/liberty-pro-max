"""Offline image checks on validated Neo Bench scene captures, without interpolation."""
import argparse
import base64
import html
import json
import math
from pathlib import Path
import struct

import cv2 as cv
import numpy as np

from isolation import SHOT_COUNTS, require
from scene_probes import SCENES, probe, road_residual
from metrics import read_scene, verify_shots


def length(v):
    return np.hypot(v[..., 0], v[..., 1])


def p95(values):
    return float(np.percentile(values, 95)) if values.size else None


def read(folder, meta, i):
    path = folder / f'motion-{i}.bmp'
    scene = folder / (path.name + '.motion.scene')
    ow, oh = meta['effective']['output']
    header = read_scene(scene, [ow, oh])
    expected = meta['scene_inputs'][i]
    require(all(expected[k] == v for k, v in header.items()), 'scene metadata changed')
    rgb = np.fromfile(scene, 'u1', offset=struct.calcsize('<4IQ20f')).reshape(oh, ow, 4)[:, :, :3].copy()  # OpenCV BGR
    with (folder / (path.name + '.motion')).open('rb') as f:
        w, h, masked, reset = struct.unpack('<4I', f.read(16))
        require([w, h] == meta['effective']['render'] and masked == 1 and reset == int(i in meta['resets']),
                'motion header changed')
        matrix = np.fromfile(f, '<f4', 16).reshape(4, 4)
        flow = np.fromfile(f, '<f2', 2*w*h).reshape(h, w, 2).astype('f')
        flow *= [w, h]
        z = np.fromfile(f, '<f4', w*h).reshape(h, w)
        mask = np.fromfile(f, 'u1', w*h).reshape(h, w) != 0
        require(not f.read(1), 'unexpected motion data')
    require(np.isfinite(flow).all() and np.isfinite(matrix).all() and np.isfinite(z).all()
            and z.min() >= 0 and z.max() <= 1, 'nonfinite input or invalid depth')
    vp = np.array(header['world_to_clip']).reshape(4, 4)
    return dict(rgb=rgb, image=cv.resize(rgb, (w, h), interpolation=cv.INTER_AREA), vp=vp,
                matrix=matrix, flow=flow, z=z, mask=mask, reverse=header['reversed'], reset=bool(reset))


def camera_matrix(now, old, reversed_z):
    m = np.linalg.solve(now, old)
    if reversed_z:
        m[3] += m[2]
        m[2] *= -1
    return m


def project(clip, matrix, size):
    prev = clip @ matrix
    valid = prev[..., 3] > 1e-5
    xy = prev[..., :2] / np.where(valid, prev[..., 3], 1)[..., None]
    return (xy - clip[..., :2]) * np.array([size[0]/2, -size[1]/2], 'f'), valid


def camera_checks(frame, prev, grid):
    h, w = frame['z'].shape
    clip = np.empty((h, w, 4), 'f')
    clip[..., :2] = (grid + .5) * [2/w, -2/h] + [-1, 1]
    clip[..., 2] = frame['z']
    clip[..., 3] = 1
    flow, valid = project(clip, frame['matrix'], (w, h))
    stats = {}
    if prev is not None:
        # Reconstruct independently from the recorded world-to-clip matrices.
        ref = camera_matrix(frame['vp'], prev['vp'], frame['reverse'])
        check, ok = project(clip[::8, ::8], ref, (w, h))
        distance = length(flow[::8, ::8] - check)
        comparable = valid[::8, ::8] & ok
        if not frame.get('reset'):
            stats['matrix_p95_px'] = p95(distance[comparable])
            if 'flow' in frame:
                difference = frame['flow'][::8, ::8] - check
                stats['field_camera_delta_p95_px'] = p95(length(difference[comparable]))
        a, b = frame['vp'][:3, 3], prev['vp'][:3, 3]
        cosine = np.dot(a, b) / (np.linalg.norm(a) * np.linalg.norm(b))
        stats['turn_deg'] = math.degrees(math.acos(np.clip(cosine, -1, 1)))
    return flow, valid, stats


def track_error(now, old, mv, region):
    # Independent image correspondence. No renderer vectors initialize
    # Lucas-Kanade. Reject tracks failing the return trip by >0.75 pixels.
    a, b = (cv.cvtColor(im, cv.COLOR_BGR2GRAY) for im in (now, old))
    pts = cv.goodFeaturesToTrack(a, 500, .004, 5, mask=region.astype('uint8'))
    if pts is None:
        return dict(tracks=0, track_epe_p95_px=None)
    dest, good, _ = cv.calcOpticalFlowPyrLK(a, b, pts, None)
    back, other, _ = cv.calcOpticalFlowPyrLK(b, a, dest, None)
    ok = (good[:, 0] & other[:, 0]).astype(bool) & (length(back-pts)[:, 0] <= .75)
    ok &= ((dest[:, 0] >= 0) & (dest[:, 0] < [a.shape[1], a.shape[0]])).all(axis=1)
    x, y = pts[ok, 0].astype(int).T
    epe = length(dest[ok, 0] - pts[ok, 0] - mv[y, x])
    return dict(tracks=len(x), track_epe_p95_px=p95(epe))


def reprojection(frame, prev, grid, cam, valid, region, tracks=True):
    h, w = region.shape
    errors = []
    ok = valid & region & ~frame['mask']
    for field in (frame['flow'], cam):
        coords = grid + field
        ok &= ((coords >= 0) & (coords < [w-1, h-1])).all(axis=-1)
        old = cv.remap(prev['image'], coords, None, cv.INTER_LINEAR)
        errors.append(cv.absdiff(frame['image'], old).mean(axis=-1))
    stats = dict(samples=int(ok.sum()))
    if ok.any():
        stats.update(motion_mae=float(errors[0][ok].mean()), camera_mae=float(errors[1][ok].mean()))
        if tracks:
            stats.update(track_error(frame['image'], prev['image'], frame['flow'], ok))
    return stats, np.where(ok, errors[0], 0), ok


def body_region(kind, frame, grid):
    # Calibrated to the two test cameras, independent of the velocity field.
    z = frame['z']
    x, y = grid[..., 0]/z.shape[1], grid[..., 1]/z.shape[0]
    if kind in ('animation', 'joints'):
        # Reject the sloping ground, estimated from neighbouring columns.
        floor = np.median(z[:, np.r_[425:480, 780:835]], axis=1)
        near = (x > .36) & (x < .62) & (y > .4) & (y < .95) & (z > .0093) & (z > floor[:, None]+.00035)
        n, labels, stats, _ = cv.connectedComponentsWithStats(near.astype('u1'))
        return labels == (1+np.argmax(stats[1:, cv.CC_STAT_AREA])) if n > 1 else near
    return (x > .485) & (x < .60) & (y > .56) & (y < .65) & (z > .003)


def image_scores(reference, candidate):
    """Same-size 8-bit BGR. SSIM uses an 11x11 Gaussian window on luma."""
    import flip_evaluator as flip
    require(reference.shape == candidate.shape and reference.dtype == candidate.dtype == np.uint8
            and reference.ndim == 3 and reference.shape[2] == 3, 'expected equal 8-bit BGR inputs')
    mse = float(np.mean((reference.astype('f')-candidate)**2))
    a, b = [cv.cvtColor(im, cv.COLOR_BGR2GRAY).astype('f') for im in (reference, candidate)]
    def blur(x):
        return cv.GaussianBlur(x, (11, 11), 1.5)
    u, v = blur(a), blur(b)
    c, d = (255*.01)**2, (255*.03)**2
    ssim = ((2*u*v+c) * (2*(blur(a*b)-u*v)+d) /
            ((u*u+v*v+c) * (blur(a*a)-u*u+blur(b*b)-v*v+d)))
    rgb = [np.ascontiguousarray(im[..., ::-1], dtype='f')/255 for im in (reference, candidate)]
    error, mean, params = flip.evaluate(*rgb, 'LDR', applyMagma=False)
    return dict(identical=mse == 0, psnr_db=10*math.log10(255**2/mse) if mse else None,
                ssim=float(ssim.mean()), flip=float(mean), ppd=float(params['ppd'])), error[..., 0]


def triplet(folder, meta, candidate):
    require(meta['reference']['held_out'] == 1 and not meta['resets'], 'invalid reference')
    anchor, truth, end = [read(folder, meta, i) for i in range(3)]
    if candidate is None:
        test = anchor['rgb']
    else:
        test = cv.imread(str(candidate), cv.IMREAD_UNCHANGED)
        require(test is not None, 'unreadable candidate image')
    scores, error = image_scores(truth['rgb'], test)
    scores['source'] = 'hold A (control)' if candidate is None else str(candidate)
    # B is intentionally absent from the endpoint input list.
    manifest = dict(colors=['motion-0.bmp.motion.scene', 'motion-2.bmp.motion.scene'],
                    motion_depth='motion-2.bmp.motion', interval_s=meta['simulation'][2]['time_s'],
                    serials=[meta['scene_inputs'][i]['serial'] for i in (0, 2)])
    panels = [anchor['image'], truth['image'], end['image'], test,
              cv.applyColorMap(np.clip(error*255, 0, 255).astype('uint8'), cv.COLORMAP_INFERNO)]
    tile = scores['worst_flip_tile'] = worst_tile(error, np.ones_like(error, bool), size=96)
    if tile:
        x, y = tile['x'], tile['y']
        panels += [im[max(0, y-100):y+100, max(0, x-160):x+160] for im in (truth['rgb'], test, panels[-1])]
    return scores, manifest, panels


def erode(region, radius=2):
    return cv.erode(region.astype('uint8'), np.ones((radius*2+1,)*2, 'u1')).astype(bool)


def revealed_pixels(frame, prev, grid, lane_x):
    # Fixed camera, reverse depth. Keep the newly exposed second car
    # separate from distant scenery. Selection never uses motion.
    x, y = grid.transpose(2, 0, 1)
    z, old = frame['z'], prev['z']
    center = z.shape[1]/2 + (lane_x+421.9)*107
    near = (abs(x-center) < 280) & (y > 215) & (y < 380) & (old > .00455) & (old < .00645)
    revealed = erode(near & (z < .8*old))
    back = revealed & (z < .0031)
    leak = back & ~frame['mask'] & (frame['flow'][..., 0] < -1)
    return dict(revealed=int(revealed.sum()), distant=int(back.sum()), suspect_leaks=int(leak.sum())), revealed


def background_check(folder, meta, i, frame, grid):
    # A gap between a wheel and the body can expose the road inside
    # a lane window. Compare against the same location in other frames
    # when this car is at least 320 pixels away. Keep the original flags.
    z = frame['z']
    h, w = z.shape
    x, y = grid.transpose(2, 0, 1)
    centers = [w/2 + (p[0]+421.9)*107 for p in meta['lanes'][0]]
    near = erode((abs(x-centers[i]) < 160) & (y >= 225) & (y < 350) & (z > .00455) & (z < .00645))
    yy, xx = np.where(near & ~frame['mask'] & (length(frame['flow']) < 1))
    if not xx.size:
        return {}
    votes = np.zeros_like(xx)
    for j, cx in enumerate(centers):
        clear = abs(xx-cx) > 320
        if not clear.any():
            continue
        data = np.memmap(folder/f'motion-{j}.bmp.motion', mode='r', dtype='<f4',
                         offset=80+4*w*h, shape=(h, w))
        votes += clear & (abs(z[yy, xx]-data[yy, xx]) < .00003)
    return dict(background_matches=int((votes >= 2).sum()), examples=[
        dict(x=int(a), y=int(b), similar_depth_frames=int(n)) for a, b, n in zip(xx[:8], yy[:8], votes[:8])])


def actor_metrics(frame, cam, region, split):
    y = np.where(region)[0]
    if not len(y):
        return {}
    def part(area):
        a = area & ~frame['mask']
        info = dict(pixels=int(area.sum()), unmasked=int(a.sum()))
        if a.any():
            info.update(motion_median_px=float(np.median(length(frame['flow'][a]))),
                        camera_median_px=float(np.median(length(cam[a]))),
                        residual_xy_px=np.median(frame['flow'][a]-cam[a], axis=0).tolist())
        return info
    result = dict(body=part(region))
    if split:
        # Apparent body bands. Do not infer joint IDs from these windows.
        y0, y1 = np.percentile(y, (1, 99))
        t = (np.arange(region.shape[0])[:, None]-y0)/max(y1-y0, 1)
        result.update(head=part(region & (t < .18)), upper=part(region & (t >= .18) & (t < .55)),
                      legs=part(region & (t >= .55)))
    return result


def worst_tile(error, region, size=48):
    # Rank by mean error per valid pixel. Sparse areas need at least
    # 10% support so a single outlier cannot win a whole crop.
    total = cv.boxFilter(error.astype('f'), -1, (size, size), normalize=False, borderType=cv.BORDER_CONSTANT)
    n = cv.boxFilter(region.astype('f'), -1, (size, size), normalize=False, borderType=cv.BORDER_CONSTANT)
    means = np.divide(total, n, out=np.zeros_like(total), where=n >= size*size*.1)
    if not means.any():
        return None
    y, x = np.unravel_index(means.argmax(), means.shape)
    return dict(x=int(x), y=int(y), mean=float(means[y, x]))


def data_uri(image):
    ok, buf = cv.imencode('.jpg', image, [cv.IMWRITE_JPEG_QUALITY, 90])
    require(ok, 'cannot encode preview')
    return 'data:image/jpeg;base64,' + base64.b64encode(buf).decode()


def panel(image, label, width=480):
    if image.shape[1] > width:
        image = cv.resize(image, (width, round(image.shape[0]*width/image.shape[1])), interpolation=cv.INTER_AREA)
    return f'<figure><img src="{data_uri(image)}"><figcaption>{html.escape(label)}</figcaption></figure>'


def diagnostics(frame, error, tile):
    flow = frame['flow']
    direction, speed = cv.phase(*cv.split(flow), angleInDegrees=True), length(flow)
    hsv = np.stack((direction/2, np.full_like(speed, 230), np.minimum(255, speed*24)), axis=-1)
    heat = cv.applyColorMap(np.minimum(error*6, 255).astype('uint8'), cv.COLORMAP_INFERNO)
    images = [panel(frame['image'], 'Scene'), panel(cv.cvtColor(hsv.astype('u1'), cv.COLOR_HSV2BGR),
                                                  'Motion · hue = direction'),
              panel(heat, 'Absolute RGB error ×6 · black outside sample')]
    if tile:
        x, y = tile['x'], tile['y']
        for im, label in [(frame['image'], f'Worst area near {x}, {y}'), (heat, 'Error'),
                          (frame['mask'].astype('u1')*255, 'Reactive mask')]:
            images.append(panel(im[max(0, y-80):y+80, max(0, x-100):x+100], label))
    return ''.join(images)


def hud_metrics(folder, i, rgb, off):
    final = cv.imread(str(folder / f'motion-{i}.bmp'))
    require(final is not None and final.shape == rgb.shape, 'invalid final screenshot')
    diff = cv.absdiff(final, rgb).max(axis=2)
    strong = diff > 30
    info = dict(changed=int((diff != 0).sum()), radar=int(strong[750:, :500].sum()),
                overlay=int(strong[:450, 1400:].sum()))
    # Check for a second copy of the same high-contrast overlay in the scene.
    # This is a correlation check, not an assertion about arbitrary UI.
    if strong.any():
        overlay = final[strong].astype('f')-rgb[strong]
        delta = rgb[strong].astype('f')-off[strong]
        info['scene_projection'] = float((delta*overlay).sum()/(overlay*overlay).sum())
    return info


def checks(kind, meta, rows):
    pairs = [r for r in rows[1:] if not r['reset']]
    tests = {'camera matrix p95 < 0.1 px': bool(pairs) and all(
        r['matrix_p95_px'] is not None and r['matrix_p95_px'] < .1 for r in pairs),
        'unmasked sample for every usable pair': all(r['samples'] > 0 for r in pairs)}
    if kind == 'static':
        phases = [tuple(x['jitter']) for x in meta['scene_inputs']]
        tests['18 distinct phases and wrap'] = len(set(phases[:-1])) == 18 and phases[0] == phases[-1]
        tests['static motion p95 < 0.1 px'] = all(r['motion_p95_px'] < .1 for r in rows)
    if kind == 'camera':
        cuts = [r['frame'] for r in rows[1:] if r['turn_deg'] > 60]
        fov = [r['fov_deg'] for r in rows]
        tests['static environment field agrees with projection within 0.5 px at p95'] = all(
            r['field_camera_delta_p95_px'] is not None and r['field_camera_delta_p95_px'] < .5 for r in pairs)
        tests['FOV excursion and return'] = max(fov)-fov[0] > 10 and abs(fov[0]-fov[-1]) < .1
        tests['one cut, reset on that frame, history resumes'] = (
            len(cuts) == 1 and cuts == meta['resets'] and cuts[0] < len(rows)-1)
    if kind == 'reference':
        tests['C points to A, distinguishable from B'] = (rows[2]['wrong_anchor_p95_px'] is not None
                                                         and rows[2]['wrong_anchor_p95_px'] > .5)
    if kind in ('follow', 'animation', 'reference', 'joints'):
        tests['at least 1000 unmasked actor samples per pair'] = all(r['samples'] >= 1000 for r in pairs)
        if all(r['samples'] for r in pairs):
            tests['actor reprojection improves on camera alone'] = (
                sum(r['motion_mae'] for r in pairs) < sum(r['camera_mae'] for r in pairs))
            if kind == 'follow':
                tests['car moves less than scenery prediction'] = all(
                    r['body']['motion_median_px'] < r['body']['camera_median_px'] for r in pairs)
            if kind == 'animation':
                tests['three sampled bands with differential motion'] = all(
                    all(r[b]['unmasked'] >= 50 for b in ('head', 'upper', 'legs')) and
                    math.dist(r['head']['residual_xy_px'], r['legs']['residual_xy_px']) > .5 for r in pairs)
    if kind == 'occlusion':
        bodies = [b for scene in meta['scene_inputs'] for b in scene['body_motion']]
        tests['both lanes sampled, no opposing vectors'] = (all(sum(b['samples'] for b in bodies[i::2]) > 0
                                                                 for i in range(2))
                                                           and not any(b['opposite'] for b in bodies))
        tests['distant background revealed, no suspect leaks'] = (sum(r['distant'] for r in pairs) > 500
                                                                 and not any(r['suspect_leaks'] for r in pairs))
        tests['no stationary unmasked body patches'] = not any(b['stationary_unmasked'] for b in bodies)
    if kind == 'hud':
        on = [r['hud'] for r in rows if not 4 <= r['frame'] <= 8]
        tests['radar and overlay present before and after toggle'] = all(
            h['radar'] > 1000 and h['overlay'] > 100 for h in on)
        tests['HUD off matches scene exactly'] = all(r['hud']['changed'] == 0 for r in rows[4:9])
        tests['overlay projection onto scene below 1%'] = all(abs(h.get('scene_projection', 1)) < .01 for h in on)
    return tests


def examine(folder, meta):
    kind = meta['shots']
    w, h = meta['effective']['render']
    require((w, h) == (1286, 804) and all(s['reversed'] for s in meta['scene_inputs']),
            'uncalibrated resolution or depth')
    grid = np.indices((h, w), 'f')[::-1].transpose(1, 2, 0).copy()
    prev = None
    rows, views = [], {}
    if kind == 'static':
        # Welford variance across one complete cycle at scene resolution.
        mean = np.zeros((h, w), 'f')
        m2 = np.zeros_like(mean)
    if kind == 'hud':
        off = read(folder, meta, 6)['rgb']
    for i in range(SHOT_COUNTS[kind]):
        frame = read(folder, meta, i)
        if i == 0 and kind == 'reference':
            anchor = frame
        old = anchor if kind == 'reference' and i == 2 else prev
        cam, valid, row = camera_checks(frame, old, grid)
        row.update(frame=i, reset=frame['reset'], motion_p95_px=p95(length(frame['flow'])),
                   fov_deg=math.degrees(2*math.atan2(1, np.linalg.norm(frame['vp'][:3, 1]))),
                   masked_fraction=float(frame['mask'].mean()))
        if kind == 'reference' and i == 2:
            row['wrong_anchor_p95_px'] = camera_checks(frame, prev, grid)[2]['matrix_p95_px']
        if kind == 'static':
            luma = cv.cvtColor(frame['image'], cv.COLOR_BGR2GRAY)
            delta = luma - mean
            mean += delta/(i+1)
            m2 += delta*(luma-mean)
            row['temporal_luma_sigma_p95'] = p95(np.sqrt(m2/(i+1)))
        if kind == 'hud':
            row['hud'] = hud_metrics(folder, i, frame['rgb'], off)
        region = np.ones((h, w), bool)
        if kind in ('reference', 'follow', 'animation', 'joints'):
            region = erode(body_region(kind, frame, grid))
            row.update(actor_metrics(frame, cam, region, kind == 'animation'))
        if kind == 'occlusion':
            row['lanes'] = meta['scene_inputs'][i]['body_motion']
            if row['lanes'][0]['stationary_unmasked']:
                row.update(background_check(folder, meta, i, frame, grid))
            if prev:
                stats, region = revealed_pixels(frame, prev, grid, meta['lanes'][0][i-1][0])
                row.update(stats)
        if old is not None and not frame['reset']:
            if kind == 'night':
                row['road'] = road_residual(frame, old, grid)
            # Newly revealed pixels have no valid correspondence in the old view.
            stats, error, ok = reprojection(frame, old, grid, cam, valid, region, tracks=kind != 'occlusion')
            row.update(stats)
            tile = row['worst_tile'] = worst_tile(error, ok)
            rank = tile['mean'] if tile else 0
            if len(views) < 3 or rank > min(views)[0]:
                views[rank, i] = diagnostics(frame, error, tile)
                if len(views) > 3:
                    del views[min(views)]
        rows.append(row)
        prev = frame
    return rows, [(i, views[key, i]) for key, i in sorted(views, reverse=True)]


def render(report, views, reference, extra):
    page = ['''<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Neo Bench · Image diagnostics</title><style>
:root{color-scheme:light dark}body{max-width:1080px;margin:auto;padding:2%;font:16px/1.5 system-ui}
small,figcaption{opacity:.78}figure{margin:0}img{width:100%;border-radius:5px}
section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,290px),1fr));gap:12px}
summary{cursor:pointer;font-weight:600}details{margin:1em 0}table{width:100%;text-align:right}
td,th{padding:.2em;border-bottom:1px solid #8885}pre{white-space:pre-wrap}div{overflow:auto}
</style>''', f'<small>NEO BENCH · {html.escape(report["run"])}</small>',
            f'<h1>{report["scene"]} · {report["status"]}</h1>',
            '<p>Diagnostic checks on rendered inputs. No generated frames. Pixel units refer to the render grid.</p>']
    page.extend(f'<p>{"✓" if ok else "⚠"} {name}</p>' for name, ok in report['checks'].items())
    page.extend(f'<p>ⓘ {html.escape(note)}</p>' for note in report['notes'])
    if extra or 'probe' in report:
        page += ['<section>', extra, '</section><details open><summary>Scene measurements</summary><pre>',
                 html.escape(json.dumps(report['probe'], indent=2)), '</pre></details>']
    if reference:
        page += ['<h2>Held-out frame B</h2><p>The status above rates the input checks only. '
                 'Image differences have no pass threshold. FLIP crop coordinates are in output pixels.</p><pre>', html.escape(json.dumps(report['comparison'], indent=2)),
                 '</pre><section>', reference, '</section>']
    page += ['<h2>Largest local RGB errors</h2><p>48 × 48 regions with at least 10% valid samples. '
             'Revealed surfaces can have high errors even with correct motion.</p>']
    for i, images in views:
        tile = report['frames'][i]['worst_tile']
        title = f'Frame {i} · mean error {tile["mean"]:.2f} / 255' if tile else f'Frame {i} · no ranked region'
        page += [f'<details {"open" if i == views[0][0] else ""}><summary>{title}</summary>',
                 '<section>', images, '</section></details>']
    page.append('''<h2>Sequence</h2><p>MAE in RGB levels. Track EPE estimates motion disagreement
from image features, including effects of visibility, lighting and aliasing. Dashes indicate no measurement.
Camera cuts are excluded from pair scores.</p><div><table><tr><th>Frame</th><th>Time ms</th>
<th>Motion p95</th><th>Matrix p95</th><th>MAE</th><th>Camera MAE</th><th>Tracks</th><th>Track EPE p95</th></tr>''')
    for r in report['frames']:
        cells = [str(r['frame']) + (' reset' if r['reset'] else ''), f'{1000*r["time_s"]:.2f}']
        for k in ('motion_p95_px', 'matrix_p95_px', 'motion_mae', 'camera_mae', 'tracks', 'track_epe_p95_px'):
            cells.append('–' if r.get(k) is None else f'{r[k]:.4g}')
        page.append('<tr>' + ''.join(f'<td>{val}</td>' for val in cells) + '</tr>')
    page += ['</table></div><details><summary>All measurements</summary><pre>',
             html.escape(json.dumps(report['frames'], indent=2)), '</pre></details>']
    return ''.join(page)


def analyze(folder, candidate=None):
    meta = json.loads((folder/'summary.json').read_text())
    kind = meta.get('shots')
    require(meta['status'] == 'ok' and meta['isolation']['unchanged'] and
            kind in ('static', 'camera', 'animation', 'follow', 'hud', 'occlusion', 'reference', *SCENES),
            'expected a successful isolated quality capture')
    require(not candidate or kind == 'reference', 'a candidate requires the reference sequence')
    env = dict(line.split('=', 1) for line in (folder/'env.txt').read_text().splitlines() if '=' in line)
    recorded = {k: meta[k] for k in ('scene_inputs', 'simulation', 'presents', 'resets', 'effective')}
    verify_shots(folder, meta, env)
    require(all(meta[k] == v for k, v in recorded.items()), 'capture differs from recorded metadata')
    rows, views = examine(folder, meta)
    for row, sample in zip(rows, meta['simulation']):
        row.update(sample)
    results = checks(kind, meta, rows)
    notes = []
    if any((r.get('track_epe_p95_px') or 0) > 5 for r in rows):
        worst = max(rows, key=lambda r: r.get('track_epe_p95_px') or 0)
        notes.append(f"Inspect feature tracks at frame {worst['frame']}. Image-based EPE p95 reaches "
                     f"{worst['track_epe_p95_px']:.2f} px. This is not a ground-truth measurement.")
    if any(r.get('background_matches') for r in rows):
        count = sum(r.get('background_matches', 0) for r in rows)
        notes.append(f'{count} slow samples match background depth in at least two other frames. '
                     'They remain in the raw lane counts.')
    extra = ''
    if kind in SCENES:
        details, extra = probe(folder, meta, rows, results, notes, lambda i: read(folder, meta, i), panel)
    report = dict(run=folder.name, scene=kind, notes=notes, status='pass' if all(results.values()) else 'review',
                  checks=results, frames=rows, worst_frames=[i for i, _ in views])
    if kind in SCENES:
        report['probe'] = details
    reference = ''
    if kind == 'reference':
        scores, manifest, images = triplet(folder, meta, candidate)
        report['comparison'] = scores
        reference = ''.join(panel(im, label) for im, label in zip(
            images, ['A · start', 'B · real midpoint', 'C · end', scores['source'], 'FLIP · brighter is worse',
                     'Largest FLIP region · truth', 'Compared image', 'Local FLIP']))
        (folder/'endpoints.json').write_text(json.dumps(manifest, indent=2)+'\n')
    name = 'candidate' if candidate else 'quality'
    (folder/f'{name}.json').write_text(json.dumps(report, indent=2, allow_nan=False)+'\n')
    (folder/f'{name}.html').write_text(render(report, views, reference, extra))
    print(report['status'], folder/f'{name}.html', flush=True)
    for check, ok in results.items():
        if not ok:
            print('  review', check)
    return report['status'] == 'pass'


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folders', nargs='+', type=Path)
    parser.add_argument('--candidate', type=Path, help='lossless 8-bit RGB image of the predicted midpoint')
    args = parser.parse_args()
    if args.candidate and len(args.folders) != 1:
        parser.error('pass exactly one reference folder with --candidate')
    passed = [analyze(folder, args.candidate) for folder in args.folders]
    raise SystemExit(0 if all(passed) else 1)
