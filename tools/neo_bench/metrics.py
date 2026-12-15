"""Combine the launcher's effective log, frame log and system samples."""
import json
import math
import os
from pathlib import Path
import plistlib
import re
from statistics import mean
import struct
import subprocess as sp

from frames import Frames, bootstrap
from isolation import BENCH, REPO, SHOT_COUNTS, command, require

FPS = re.compile(r'fps: ([\d.]+) at t=([\d.]+) s .*?GPU ([\d.]+) ms a frame')
PLACED = 'gtaiv: bench: player placed at -421.90,1494.00,18.90 heading 90.0'
PLAY = re.compile(r'gtaiv: play: at ([-.\d]+),([-.\d]+),([-.\d]+) heading ([-.\d]+), '
                  r'(.*?), (\d+):\d+, interior (\d+)')
ERROR = re.compile(r'(validation (?:error|failed)|failed assertion|command buffer failed|'
                   r'MTLDebug\w+.*(?:error|failed)|Metal API Validation Error)', re.I)


def git(repo):
    return {'sha': command('git', '-C', repo, 'rev-parse', 'HEAD'),
            'dirty': bool(command('git', '-C', repo, 'status', '--porcelain'))}


def machine():
    model, chip, ram = command('sysctl', '-n', 'hw.model', 'machdep.cpu.brand_string',
                               'hw.memsize').splitlines()
    def registry(flag, name):
        return plistlib.loads(sp.check_output(['ioreg', '-a', '-r', flag, name, '-d1']))[0]
    table = {}
    if chip == 'Apple M1':
        # Only this chip's P-state map has been checked. GPUPH also
        # advertises unused states, which must not be assigned a frequency.
        raw = registry('-n', 'pmgr').get('voltage-states9', b'')
        if len(raw) % 8 == 0:
            table = {f'P{i}': hz / 1e6 for i, (hz, _) in enumerate(struct.iter_unpack('<II', raw)) if hz}
    return dict(model=model, chip=chip, ram_bytes=int(ram), gpu_mhz_by_state=table,
                gpu_cores=registry('-c', 'AGXAccelerator').get('gpu-core-count'),
                macos=command('sw_vers', '-productVersion'), build=command('sw_vers', '-buildVersion'),
                game=git(REPO), engine=git(REPO / 'vendor/x86recomp'))


def cache_state(home):
    runtime = home / 'Library/Caches/x86recomp'
    metal = Path(command('getconf', 'DARWIN_USER_CACHE_DIR')) / BENCH

    def files(path):
        sizes = [f.stat().st_size for f in path.rglob('*') if f.is_file()]
        return dict(files=len(sizes), bytes=sum(sizes))
    return dict(runtime=files(runtime), metal=files(metal),
                state='populated' if any(runtime.glob('metal-msl*.bin')) else 'empty')


def read_lines(path):
    if not path.exists():
        return []
    with path.open() as f:
        return [json.loads(line) for line in f if line.endswith('\n')]


def gpu_clock(row, table):
    ticks = {k: v for k, v in row.get('gpu_ticks', {}).items() if k != 'OFF' and v}
    if ticks and ticks.keys() <= table.keys():
        return sum(table[k] * t for k, t in ticks.items()) / sum(ticks.values())
    return None


def system_metrics(folder, meta):
    all_samples = read_lines(folder / 'system.jsonl')
    start = meta['window_unix_s']
    end = start + meta['duration_s']
    samples = [s for s in all_samples if start <= s['unix_s'] < end]
    require(len(samples) >= meta['duration_s'] - 2, 'missing system samples')
    require(all(s['ac'] and not s['low_power'] for s in all_samples), 'power changed')
    require(all(s['thermal'] in ('nominal', 'fair') for s in all_samples),
            'thermal state serious or critical')
    offset = meta['start']['unix_s'] - meta['start']['uptime_s']
    table = meta['machine']['gpu_mhz_by_state']
    counters = read_lines(folder / 'counters.jsonl')
    for s in counters:
        s['gpu_mhz'] = gpu_clock(s, table)

    def integral(key):
        total = covered = 0
        for row in counters:
            t = row['uptime_s'] + offset
            dt = max(0, min(t, end) - max(t - row['dt_s'], start))
            if row.get(key) is not None:
                total += dt * row[key]
                covered += dt
        if covered < .95 * meta['duration_s']:
            return None, None
        return total / covered, total

    gpu_w, gpu_j = integral('gpu_w')
    cpu_w, cpu_j = integral('cpu_w')
    return dict(thermal=sorted({s['thermal'] for s in samples}), samples=len(samples),
                peak_footprint_bytes=max(s['footprint_bytes'] for s in samples),
                peak_swap_bytes=max(s['swap_bytes'] for s in samples if s['swap_bytes'] is not None),
                gpu_mhz=integral('gpu_mhz')[0], gpu_w=gpu_w, gpu_j=gpu_j,
                cpu_mhz=None, cpu_w=cpu_w, cpu_j=cpu_j)


def effective(log, env):
    backend = re.findall(r'gfx: Metal \(([^)]+)\)', log)
    sizes = re.findall(r'gfx: back buffer (\d+)x(\d+)', log)
    args = re.findall(r"gtaiv: the game's arguments: (.+)", log)
    require(backend and sizes and args, 'missing Metal, resolution or argument evidence')
    output = list(map(int, sizes[-1]))
    scenes = re.findall(r'gfx: scene at ([.\d]+) of the back buffer, then (.+)', log)
    scale, upscaler = scenes[-1] if scenes else ('1', 'off')
    render = output
    if 'metalfx' in env.get('RECOMP_UPSCALER', ''):
        matches = re.findall(r'gfx: MetalFX (?:spatial|temporal) scaler (\d+)x(\d+) -> (\d+)x(\d+)(.*)', log)
        require(matches and 'unavailable' not in matches[-1][-1], 'no working MetalFX scaler')
        render = list(map(int, matches[-1][:2]))
        require(list(map(int, matches[-1][2:4])) == output, 'scaler output mismatch')
    require(float(scale) == float(env.get('RECOMP_RENDER_SCALE', 1)), 'unexpected render scale')
    return dict(backend='Metal', device=backend[-1], render=render, output=output,
                scale=float(scale), upscaler=upscaler, fps_limit=int(env.get('GTAIV_FPS_LIMIT', 0)),
                arguments=args[-1])


def scene_checks(log):
    require(PLACED in log and 'bench: no native' not in log, 'S1 placement failed')
    checks = PLAY.findall(log.split(PLACED, 1)[1])
    require(checks, 'no independent S1 readback')
    for x, y, z, heading, mode, hour, interior in checks:
        require(abs(float(x)+421.9) < 1 and abs(float(y)-1494) < 1 and abs(float(z)-18.9) < 2
                and abs(float(heading)-90) <= 5 and mode == 'on foot' and int(hour) == 13
                and int(interior) == 0, f'S1 mismatch: {x},{y},{z} {heading} {mode} {hour} {interior}')
    return len(checks)


def drive_checks(log, meta):
    start = meta['window_unix_s']
    end = start + meta['duration_s']
    rows = []
    for line in log.partition(PLACED)[2].splitlines():
        if 'gtaiv: bench: coast ' in line:
            t, car, x, y, speed, hour, weather, rain = line.split('gtaiv: bench: coast ')[1].split()
            if start <= float(t) < end:
                rows.append((float(t), int(car, 16), float(x), float(y), float(speed), int(hour),
                             int(weather), float(rain)))
    require(rows and rows[0][0] - start < .5 and end - rows[-1][0] < .5
            and all(0 < b[0] - a[0] < .5 for a, b in zip(rows, rows[1:])), 'incomplete drive readback')
    night = meta['drive'] == 'night'
    require(rows[0][1] and all(r[1] == rows[0][1] and r[5:7] == ((23, 4) if night else (13, 1))
                              and (not night or r[7] > 0) for r in rows), 'car or weather mismatch')
    distance = math.dist(rows[0][2:4], rows[-1][2:4])
    speed = min(r[4] for r in rows)
    require(distance > 20 and speed > 2, 'car stopped or did not travel far enough')
    return dict(samples=len(rows), displacement_m=distance, min_speed_m_s=speed, min_rain=min(r[7] for r in rows))


def motion_samples(log):
    # Visibility queries count samples passing the depth test, including
    # overlapping draws. These are neither pixel counts nor object counts.
    rows = re.findall(r'gfx: motion samples: ([^\n]+)', log.partition(PLACED)[2])
    keys = {'mask': 'mask', '0': 'other', '1': 'vehicles', '2': 'characters'}
    counts = dict.fromkeys(keys.values(), 0)
    for row in rows:
        for key, value in re.findall(r'(mask|[0-9]+)=([0-9]+)', row):
            if key in keys:
                counts[keys[key]] += int(value)
    return dict(reports=len(rows), **counts)


def check_sampling(log, scale, enabled):
    settings = re.findall(r'gfx: MetalFX sampling: (\d+) phases, material LOD bias ([-.\d]+)', log)
    require(bool(settings) == enabled, 'sampling activation mismatch')
    for phases, bias in settings:
        scale = max(.25, min(1., scale))
        require(int(phases) == math.floor(8 / scale**2 + .5)
                and abs(float(bias) - math.log2(scale)) <= .00051, 'incorrect temporal sampling')


def check_motion(stats, samples, objects, mask):
    m = stats['motion']
    if not (objects or mask):
        require(not stats['records'].get('m') and not samples['reports'], 'unexpected object capture')
        return
    require(m and m['frames'] == stats['frames'], 'missing motion records')
    require(m['matched'] and not m['pack_failed'], 'no matching or failed replay allocation')
    if mask:
        require(m['reference_frames'] == m['frames'], 'missing lighting depth in measured window')
    if objects:
        require(samples['vehicles'] and samples['characters'], 'need both vehicle and character depth coverage')
    else:
        require(sum(samples[k] for k in ('vehicles', 'characters', 'other', 'mask')),
                'no visible geometry in mask replay')


JOINTS = {
    417: 'pelvis', 418: 'left thigh', 419: 'left calf', 420: 'left foot', 421: 'left toe',
    423: 'right thigh', 424: 'right calf', 425: 'right foot', 1200: 'right toe',
    1202: 'spine', 1203: 'upper spine', 1204: 'neck', 1205: 'head',
    1216: 'left clavicle', 1217: 'left upper arm', 1218: 'left forearm', 1219: 'left hand',
    1223: 'right clavicle', 1224: 'right upper arm', 1225: 'right forearm', 1232: 'right hand',
}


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


def verify_shots(folder, meta, env):
    log = (folder / 'game.log').read_text(errors='replace')
    startup = (folder / 'startup.log').read_text(errors='replace')
    require('Metal API Validation Enabled' in startup + log and not ERROR.search(startup + log),
            'Metal validation failed or unavailable')
    require('gfx: MetalFX reactive mask active with lighting depth' in log, 'no reactive mask')
    eff = meta['effective'] = effective(log, env)
    require(eff['upscaler'] == 'MetalFX (temporal)' and eff['output'] == [1920, 1200], 'wrong scaler')
    check_sampling(log, eff['scale'], True)
    shots = re.findall(r'gfx: motion shot (\d+) (motion-\d+\.bmp)', log)
    kind = meta['shots']
    require(len(shots) == SHOT_COUNTS[kind], 'incomplete shot sequence')
    if kind not in ('crossing', 'drive', 'sprint'):
        ticks = re.findall(r'bench: sample (\d+) tick (\d+) step ([.\d]+)', log)
        require(len(ticks) == len(shots), 'missing simulation samples')
        meta['simulation'] = simulation = []
        for i, (n, tick, step) in enumerate(ticks):
            dt = float(step)
            require(int(n) == i and int(tick) == int(ticks[0][1])+i and 0 < dt < 1,
                    'simulation discontinuity')
            simulation.append(dict(tick=int(tick), step_s=dt, time_s=simulation[-1]['time_s']+dt if i else 0))
    if kind in ('crossing', 'occlusion'):
        verify_crossing(log, meta, len(shots))
        meta['wheel_angles'] = wheel_angles(log, meta['handles'][0], len(shots))
    elif kind not in ('static', 'camera', 'hud', 'glass', 'lod', 'interface'):
        samples = re.findall(r'gtaiv: bench: motion (drive|sprint) (\d) at ([-.\d]+),([-.\d]+),([-.\d]+) '
                             r'speed ([.\d]+) handle ([0-9A-F]{8})', log)
        require(len(samples) == len(shots), 'missing scene readback or screenshot')
        handle = meta['actor_handle'] = samples[0][-1]
        require(handle not in ('00000000', 'FFFFFFFF') and all(s[-1] == handle for s in samples),
                'invalid or changing actor handle')
        meta['positions'] = positions = []
        for i, (scene, index, x, y, z, speed, _) in enumerate(samples):
            expected = 'drive' if kind in ('drive', 'follow', 'reference', 'night') else 'sprint'
            require(scene == expected and int(index) == i and float(speed) > (7 if scene == 'drive' else 3),
                    'player motion not confirmed')
            positions.append([float(x), float(y), float(z)])
        require(all(math.dist(a, b) > .01 for a, b in zip(positions, positions[1:])), 'stationary player')
    if kind == 'joints':
        meta['joint_positions'] = joint_samples(log, meta['positions'])
    meta['presents'] = [int(n) for n, _ in shots]
    meta['resets'] = []
    if env.get('GTAIV_SHOT_SCENE') == '1':
        meta['scene_inputs'] = []
    for i, (frame, name) in enumerate(shots):
        require(int(frame) == int(shots[0][0]) + i and name == f'motion-{i}.bmp', 'nonconsecutive shots')
        with (folder / name).open('rb') as f:
            bmp = f.read(26)
        require(bmp[:2] == b'BM' and list(struct.unpack_from('<ii', bmp, 18)) == eff['output'], 'bad screenshot')
        path = folder / (name + '.motion')
        with path.open('rb') as f:
            w, h, mask, reset = struct.unpack('<4I', f.read(16))
        require([w, h] == eff['render'] and mask == 1 and reset in (0, 1)
                and (kind == 'camera' or not reset) and path.stat().st_size == 80 + w * h * 9,
                'missing mask, camera cut or invalid motion readback')
        if reset:
            meta['resets'].append(i)
        if env.get('GTAIV_SHOT_SCENE') == '1':
            inputs = meta['scene_inputs']
            scene = read_scene(folder / (name + '.motion.scene'), eff['output'])
            require(not inputs or scene['serial'] > inputs[-1]['serial'], 'stale scene copy')
            inputs.append(scene)
            if kind in ('crossing', 'occlusion') and scene['reversed'] and (w, h) == (1286, 804):
                scene['body_motion'] = crossing_motion(path, meta['lanes'], i)

    if kind == 'reference':
        verify_reference(meta, log)


def verify_reference(meta, log):
    inputs = meta['scene_inputs']
    serials = [x['serial'] for x in inputs]
    records = re.findall(r'gfx: reference ([ABC]) (\d+)(?: from (\d+))?', log)
    require(len(serials) == 3 and serials[0] < serials[1] < serials[2] and not meta['resets'],
            'invalid reference sequence')
    a, b, c = map(str, serials)
    require(records == [('A', a, ''), ('B', b, a), ('C', c, a)], 'reference history mismatch')
    simulation = meta['simulation']
    require(len(simulation) == 3 and all(
        abs(t['step_s'] - 1/60) < 1e-6 and abs(t['time_s'] - i/60) < 1e-6
        and t['tick'] == simulation[0]['tick']+i for i, t in enumerate(simulation)), 'wrong simulation step')
    require(inputs[0]['jitter'] != inputs[1]['jitter'] == inputs[2]['jitter'], 'reference changed jitter')
    meta['reference'] = dict(endpoints=[0, 2], held_out=1, motion_from=2, motion_to=0)


def read_scene(path, output):
    header = struct.Struct('<4IQ20f')
    with path.open('rb') as f:
        data = f.read(header.size)
    require(len(data) == header.size, 'short scene header')
    version, w, h, reverse, serial, x, y, near, far, *matrix = header.unpack(data)
    require(version == 1 and [w, h] == output and reverse in (0, 1) and serial > 0
            and path.stat().st_size == header.size + w * h * 4, 'invalid scene dimensions or format')
    require(all(math.isfinite(v) for v in [x, y, near, far, *matrix]) and max(abs(x), abs(y)) <= .5
            and 0 < near < far and any(matrix), 'invalid scene camera')
    return dict(serial=serial, reversed=bool(reverse), jitter=[x, y], near=near, far=far, world_to_clip=matrix)


def crossing_motion(path, lanes, index):
    # Fixed side camera at 1286x804. Select regions by lane and reverse
    # depth before inspecting motion. Traffic or a different body shape
    # can enter these windows, so report samples rather than certifying
    # every pixel in them as a particular vehicle.
    data = path.read_bytes()
    w, h = 1286, 804
    depth = memoryview(data)[80 + 4*w*h:80 + 8*w*h].cast('f')
    mask = memoryview(data)[80 + 8*w*h:]
    vector = struct.Struct('<ee')
    reports = []
    windows = [(107, 160, 225, 350, .00455, .00645), (78, 136, 186, 265, .00364, .0044)]
    for lane, (scale, radius, top, bottom, lo, hi) in enumerate(windows):
        cx = w / 2 + (lanes[lane][index][0] + 421.9) * scale
        left, right = max(0, math.floor(cx-radius)+1), min(w, math.ceil(cx+radius))
        rows = []
        for y in range(top, bottom):
            # Two-pixel erosion on all four sides excludes silhouettes.
            row = {x for x in range(left, right) if lo < depth[y*w+x] < hi}
            rows.append({x for x in row if x-2 in row and x-1 in row and x+1 in row and x+2 in row})
        counts = dict(samples=0, opposite=0, masked=0, stationary_unmasked=0, largest_patch=0)
        still = set()
        for j in range(2, len(rows)-2):
            for x in set.intersection(*rows[j-2:j+3]):
                pixel = (j+top)*w+x
                dx, dy = vector.unpack_from(data, 80 + 4*pixel)
                require(math.isfinite(dx) and math.isfinite(dy), 'invalid vehicle motion')
                counts['samples'] += 1
                counts['opposite'] += dx*w * (1 if lane == 0 else -1) > 1
                counts['masked'] += mask[pixel] != 0
                if not mask[pixel] and math.hypot(dx*w, dy*h) < 1:
                    still.add(pixel)
        counts['stationary_unmasked'] = len(still)
        while still:
            stack = [still.pop()]
            size = 0
            while stack:
                pixel = stack.pop()
                size += 1
                for delta in (-w-1, -w, -w+1, -1, 1, w-1, w, w+1):
                    if pixel + delta in still:
                        still.remove(pixel + delta)
                        stack.append(pixel + delta)
            counts['largest_patch'] = max(counts['largest_patch'], size)
        reports.append(counts)
    return reports


def verify_crossing(log, meta, count):
    rows = re.findall(r'gtaiv: bench: crossing (\d+) lane ([01]) model ([0-9A-F]{8}) handle ([0-9A-F]{8}) '
                      r'at ([-.\d]+),([-.\d]+),([-.\d]+)', log)
    require(len(rows) == count * 2, 'missing crossing telemetry')
    model, handles = rows[0][2], [rows[0][3], rows[1][3]]
    require(handles[0] != handles[1] and not {'00000000', 'FFFFFFFF'}.intersection([model, *handles]),
            'invalid cars')
    lanes = [[], []]
    for n, (index, lane, m, handle, x, y, z) in enumerate(rows):
        i = n % 2
        require(int(index) == n // 2 and int(lane) == i and handle == handles[i] and m == model,
                'crossing identity changed')
        lanes[i].append([float(x), float(y), float(z)])
    for lane, sign in zip(lanes, [1, -1]):
        require(all((b[0] - a[0]) * sign > .01 for a, b in zip(lane, lane[1:])), 'wrong direction')
    near, far = lanes
    require(near[0][0] < far[0][0] and near[-1][0] > far[-1][0] and
            all(b[1] - a[1] > 2 for a, b in zip(near, far)), 'cars did not pass in separate lanes')
    meta.update(car_model=model, handles=handles, lanes=lanes)


def wheel_angles(log, handle, count):
    # The far car has its heading constrained. Only the near car provides
    # a reference for the rotation of the two wheels facing the camera.
    rows = re.findall(r'gtaiv: bench: wheel (\d+) car ' + re.escape(handle) +
                      r' index ([0-3]) pos [^\n]+? angle ([-.\d]+) speed ', log)
    require(len(rows) == count * 4, 'incomplete foreground wheel data')
    angles = [[] for _ in range(4)]
    for n, (shot, wheel, angle) in enumerate(rows):
        require(int(shot) == n // 4 and int(wheel) == n % 4, 'wheel sample order changed')
        angles[n % 4].append(float(angle))
    for track in angles[2:]:
        require(sum(abs(math.remainder(b - a, math.tau)) for a, b in zip(track, track[1:])) > 1,
                'no significant foreground rotation')
    return angles


def check_cascades(log, tile):
    sizes = re.findall(r'gtaiv: cascade atlas (\d+)x(\d+), target (\d+)', log)
    if tile is None:
        require(not sizes, 'unexpected cascade override')
        return
    require(sizes and all(int(w) == 4 * tile and int(h) == tile and int(target) in (tile, 2 * tile)
                          for w, h, target in sizes), 'cascade override absent or wrong size')


def analyze(folder, meta, env):
    log = (folder / 'game.log').read_text(errors='replace')
    startup = (folder / 'startup.log').read_text(errors='replace')
    if meta['config'] == 'b':
        check_cascades(log, meta.get('cascade_tile'))
    meta['effective'] = effective(log, env)
    if meta.get('temporal'):
        eff = meta['effective']
        require(eff['output'] == [1920, 1200] and eff['render'] == [1286, 804]
                and eff['upscaler'] == 'MetalFX (temporal)', 'wrong temporal configuration')
        mask = 'gfx: MetalFX reactive mask active with lighting depth' in log
        require(mask == (env['GTAIV_MFX_REACTIVE'] == '1'), 'reactive mask activation mismatch')
        check_sampling(log, eff['scale'], env['GTAIV_MFX_SAMPLING'] == '1')
        if 'RECOMP_FRAME_LOG' in env:
            meta['motion_samples'] = motion_samples(log)
    elif meta['config'] == 'b':
        eff = meta['effective']
        require(eff['output'] == [1920, 1200] and eff['render'] == [1690, 1056]
                and eff['upscaler'] == 'SMAA and MetalFX (spatial)', 'wrong configuration b')
    meta['scene_readbacks'] = drive_checks(log, meta) if meta.get('drive') else scene_checks(log)
    loaded = [line for line in (startup + log).splitlines() if 'dyld[' in line and 'librecomp_' in line]
    libraries = [Path(os.path.normpath(line[line.index('/'):])) for line in loaded]
    meta['loaded_libraries'] = sorted({p.name for p in libraries})
    private = Path(meta['argv'][0]).parents[1] / 'Frameworks'
    require(all(p.parent == private for p in libraries)
            and {'librecomp_runtime.dylib', 'librecomp_gfx.dylib'} <= set(meta['loaded_libraries']),
            'dyld did not confirm private libraries')
    meta['validation_enabled'] = 'Metal API Validation Enabled' in startup + log
    require(meta['mode'] != 'validate' or meta['validation_enabled'], 'no Metal validation acknowledgement')
    meta['metal_errors'] = sorted(set(line for line in (startup + log).splitlines() if ERROR.search(line)))
    meta['system'] = system_metrics(folder, meta)
    if not meta.get('drive'):
        common = meta['common_reports']
        meta['common_fps'] = mean(r[0] for r in common)
        meta['common_gpu_ms'] = mean(r[2] for r in common)
    if 'RECOMP_FRAME_LOG' in env:
        with (folder / 'frames.log').open() as f:
            frames = Frames(f)
        start = meta['window_unix_s'] - frames.epoch
        stats = frames.report(start, meta['duration_s'])
        meta['frames'] = stats
        display = stats['display']
        if display is not None:
            require(not display['missing'] and display['results'] == {'hidden': stats['frames']},
                    'missing or unexpected display feedback in hidden run')
        if meta.get('temporal'):
            check_motion(stats, meta['motion_samples'], env['GTAIV_OBJECT_MOTION'] == '1', mask)
        require(not any(stats['missing'].values()) and not stats['unknown_ids']
                and not (stats['dropped_lines'] or stats['malformed'] or stats['duplicates']
                         or stats['nonzero_display_records'] or stats['present_gaps'])
                and stats['covered_window'], 'incomplete frame log')
    else:
        meta['frames'] = None
        meta['common_ci95'] = bootstrap([r[0] for r in common])
    require(not meta['metal_errors'], 'Metal error in log')


def markdown(meta):
    def fmt(x):
        return f'{x:.3f}' if x is not None else 'n/a'
    stats = meta.get('frames') or {}
    eff = meta.get('effective', {})
    system = meta.get('system', {})
    lines = [f"# S1 hidden / {meta['mode']} / {meta['status']}", '',
             'P1 measures rendering. No display rate or latency is measured.', '',
             f"Protected paths unchanged: {meta.get('isolation', {}).get('unchanged')}",
             f"\n{meta.get('error', '')}", f"\nMachine: `{meta.get('machine')}`",
             f"\nLaunch: `{meta.get('start')}`", f"\nCache: `{meta.get('cache_before')}`",
             f"\nEffective settings: `{eff}`", f"\nSystem: `{system}`",
             f"\nGPU medians in 30 s windows (ms): {meta.get('stabilization_ms')}",
             f"\nCommon 5 s reports: {fmt(meta.get('common_fps'))} fps, {fmt(meta.get('common_gpu_ms'))} GPU ms",
             f"\nFrame log: {stats.get('frames')} frames, {fmt(stats.get('fps'))} fps, "
             f"95% block CI {stats.get('block_ci95_fps')}, "
             f"1% low {fmt(stats.get('low_1'))}, 0.1% low {fmt(stats.get('low_01'))}",
             f"\nMedian GPU {fmt(stats.get('gpu_median_ms'))} ms, "
             f"p95 GPU {fmt(stats.get('gpu_p95_ms'))} ms, "
             f"p99 render interval {fmt(stats.get('interval_p99_ms'))} ms, "
             f"mean CPU record {fmt(stats.get('cpu_record_mean_ms'))} ms, "
             f"mean slot wait {fmt(stats.get('slot_mean_ms'))} ms",
             f"\nMissing records in window: {stats.get('missing')}",
             f"\nMetal errors: {len(meta['metal_errors']) if 'metal_errors' in meta else 'n/a'}"]
    if meta.get('drive'):
        lines.append(f"\nDrive {meta['drive']} {meta.get('scene_readbacks')}")
    if meta.get('cascade_tile') or meta.get('skip_cleared_depth'):
        lines.append(f"\nCascade tile limit {meta.get('cascade_tile') or 'off'}, "
                     f"skip cleared depth copy {meta.get('skip_cleared_depth')}")
    if meta.get('temporal'):
        lines.extend(['', f"Temporal mode `{meta['temporal']}`",
                      f"Sampled depth-test passes after placement `{meta.get('motion_samples')}`"])
        if m := stats.get('motion'):
            lines.extend(['', f"Motion totals in the measured window and mean CPU times per frame `{m}`"])
            if m['dropped']:
                lines.append(f"Capture budget exceeded in {m['overflow_frames']} frames.")
    if stats.get('passes'):
        lines.extend(['', '| GPU pass | Raw ms/frame | Normalized ms/frame |', '|---|---:|---:|'])
        for name, row in sorted(stats['passes'].items(), key=lambda p: -p[1]['raw_ms']):
            lines.append(f"| {name} | {row['raw_ms']:.4f} | {row['normalized_ms']:.4f} |")
    return '\n'.join(lines) + '\n'
