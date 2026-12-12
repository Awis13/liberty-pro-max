"""Combine the launcher's effective log, frame log and system samples."""
import json
import os
from pathlib import Path
import plistlib
import re
from statistics import mean
import struct
import subprocess as sp

from frames import Frames, bootstrap
from isolation import BENCH, REPO, command, require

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


def analyze(folder, meta, env):
    log = (folder / 'game.log').read_text(errors='replace')
    startup = (folder / 'startup.log').read_text(errors='replace')
    meta['effective'] = effective(log, env)
    if meta.get('temporal'):
        eff = meta['effective']
        require(eff['output'] == [1920, 1200] and eff['render'] == [1286, 804]
                and eff['upscaler'] == 'MetalFX (temporal)', 'wrong temporal configuration')
        mask = 'gfx: MetalFX reactive mask active with lighting depth' in log
        require(mask == (env['GTAIV_MFX_REACTIVE'] == '1'), 'reactive mask activation mismatch')
        sampling = 'gfx: MetalFX sampling: 18 phases' in log
        require(sampling == (env['GTAIV_MFX_SAMPLING'] == '1'), 'sampling activation mismatch')
        if 'RECOMP_FRAME_LOG' in env:
            samples = meta['motion_samples'] = motion_samples(log)
            if env['GTAIV_OBJECT_MOTION'] == '1':
                require(samples['vehicles'] or samples['characters'], 'no tagged motion passed the depth test')
            elif mask:
                require(samples['mask'], 'no visible geometry in mask')
    elif meta['config'] == 'b':
        eff = meta['effective']
        require(eff['output'] == [1920, 1200] and eff['render'] == [1690, 1056]
                and eff['upscaler'] == 'SMAA and MetalFX (spatial)', 'wrong configuration b')
    meta['scene_readbacks'] = scene_checks(log)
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
    common = meta['common_reports']
    meta['common_fps'] = mean(r[0] for r in common)
    meta['common_gpu_ms'] = mean(r[2] for r in common)
    if 'RECOMP_FRAME_LOG' in env:
        with (folder / 'frames.log').open() as f:
            frames = Frames(f)
        start = meta['window_unix_s'] - frames.epoch
        stats = frames.report(start, meta['duration_s'])
        meta['frames'] = stats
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
             f"mean CPU record {fmt(stats.get('cpu_record_mean_ms'))} ms, "
             f"mean slot wait {fmt(stats.get('slot_mean_ms'))} ms",
             f"\nMissing records in window: {stats.get('missing')}",
             f"\nMetal errors: {len(meta['metal_errors']) if 'metal_errors' in meta else 'n/a'}"]
    if meta.get('temporal'):
        lines.extend(['', f"Temporal mode `{meta['temporal']}`",
                      f"Sampled depth-test passes after placement `{meta.get('motion_samples')}`"])
    if stats.get('passes'):
        lines.extend(['', '| GPU pass | Raw ms/frame | Normalized ms/frame |', '|---|---:|---:|'])
        for name, row in sorted(stats['passes'].items(), key=lambda p: -p[1]['raw_ms']):
            lines.append(f"| {name} | {row['raw_ms']:.4f} | {row['normalized_ms']:.4f} |")
    return '\n'.join(lines) + '\n'
