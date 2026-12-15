"""Small offline fixtures. No game, player data, or connected display required."""
from pathlib import Path
import json
import plistlib
import struct
import tempfile
import unittest
from unittest.mock import patch

from frames import Frames, bootstrap, low, stable
from isolation import BENCH, DOMAIN, NAME, SAFE, check_games, guard, prepare_env, verify_snapshot
from metrics import (PLACED, check_cascades, check_motion, check_sampling, effective, gpu_clock, motion_samples,
                     crossing_motion, drive_checks, scene_checks, system_metrics, verify_crossing, verify_shots, wheel_angles)


class FrameTests(unittest.TestCase):
    def test_cascade_override(self):
        log = 'gtaiv: cascade atlas 4096x1024, target 2048'
        check_cascades('', None)
        check_cascades(log, 1024)
        check_cascades('gtaiv: cascade atlas 6144x1536, target 1536', 1536)
        for message, tile in [('', 1024), (log, None), (log, 1536), (log.replace('2048', '4096'), 1024)]:
            with self.assertRaises(RuntimeError):
                check_cascades(message, tile)

    def test_display_callbacks(self):
        frames = Frames(['p 1 0 16 1 1 1', 'p 2 .016 16 1 1 1', 'p 3 .032 16 1 1 1',
                         'd 3 2.032 2.052 shown', 'd 2 2.016 0 unavailable', 'd 1 2 2.012 shown'])
        info = frames.report(0, 1)['display']
        self.assertEqual(info['results'], {'shown': 2, 'unavailable': 1})
        self.assertAlmostEqual(info['interval_p99_ms'], 40)
        self.assertAlmostEqual(info['present_to_display_p95_ms'], 20)
        hidden = Frames(['p 1 0 20 1 1 1', 'p 2 .02 20 1 1 1', 's 0', 'd 1 1 0 hidden'])
        info = hidden.report(0, 1)['display']
        self.assertIsNone(info['interval_p99_ms'])
        self.assertIsNone(info['present_to_display_p95_ms'])
        self.assertEqual(info['missing'], 1)
        self.assertIsNone(Frames(['p 1 0 16 1 1 1', 's 0']).report(0, 1)['display'])
        self.assertEqual(Frames(['d 3 2 1 shown', 'd 2 1 0 shown', 'd 1 0 nan hidden']).malformed, 3)

    def test_motion_records(self):
        data = Frames(['p 0 0 20 1 1 1', 'm 0 9 99 0 9 3 6 1 0 8 9',
                       'm 1 5 50 3 2 2 0 0 1 2.5 0.1', 'p 1 1 20 1 1 1',
                       'p 2 1.02 20 1 1 1', 'm 2 2 20 2 0 0 4 0 1 1.5 0.3'])
        stats = data.report(1, 1)
        self.assertEqual(stats['motion'], dict(frames=2, captured=7, vertices=70, matched=5,
                         unmatched=2, ambiguous=2, dropped=4, pack_failed=0, reference_frames=2,
                         overflow_frames=1, capture_mean_ms=2, match_mean_ms=.2))
        samples = motion_samples(PLACED + '\ngfx: motion samples: mask=0 2=38')
        check_motion(stats, samples, False, True)
        with self.assertRaises(RuntimeError):
            check_motion(stats, samples, True, True)
        samples['vehicles'] = 1
        check_motion(stats, samples, True, True)
        for key in ('frames', 'reference_frames', 'pack_failed'):
            with self.assertRaises(RuntimeError):
                check_motion(dict(stats, motion=dict(stats['motion'], **{key: 1})), samples, True, True)
        with self.assertRaises(RuntimeError):
            check_motion(stats, samples, False, False)
        check_motion(Frames(['p 0 0 20 1 1 1']).report(0, 1), motion_samples(''), False, False)
        bad = ['m 2 3 20 2 0 0 4 0 1 1.5 0.3', 'm 2 2 20 2 0 1 4 0 1 1.5 0.3',
               'm 2 2 20 2 0 0 4 0 2 1.5 0.3', 'm 2 2 20 2 0 0 4 0 1 1.5 nan', 'm 2']
        self.assertEqual(Frames(bad).malformed, len(bad))
        owned = Frames(['p 0 0 20 1 1 1', 'm 0 9 99 6 3 1 0 0 1 2 0.1 4', 'p 1 1 20 1 1 1',
                        'm 1 5 50 5 0 0 0 0 1 2 0.1 5'])
        self.assertEqual(owned.report(0, 2)['motion']['owned'], 9)
        self.assertEqual(Frames(['m 0 2 20 2 0 0 0 0 1 1 0.1 3', 'm 0 2 20 2 0 0 0 0 1 1 0.1 -1',
                                 'm 0 2 20 2 0 0 0 0 1 1 0.1 1 1']).malformed, 3)

    def test_sampling_per_scale(self):
        text = 'gfx: MetalFX sampling: 24 phases, material LOD bias -0.786'
        check_sampling(text, .58, True)
        check_sampling('', .67, False)
        for scale, enabled, log in ((.67, True, text), (.58, False, text),
                                    (.58, True, text.replace('0.786', '0.500'))):
            with self.assertRaises(RuntimeError):
                check_sampling(log, scale, enabled)

    def test_interleaving_and_readbacks(self):
        data = Frames("""# began at unix time 123.000; foo
g 8 20 1 1.02
p 5 1.000 40 20 9 2
c 8 2 3 0 0 0
s 0
n 0 light pass
q 8 0:4 0:2 1:4
n 1 tone
p 8 1.040 40 2 2 2
g 5 18 2 2.018
r 8 0 0 0 0 0
s 0
unrecognized text
""".splitlines())
        self.assertEqual(data.epoch, 123)
        info = data.report(1.02, 1)
        self.assertFalse(any(info['missing'].values()))
        self.assertEqual(info['file_missing']['q'], 1)
        self.assertEqual(info['gpu_median_ms'], 20)
        self.assertEqual(info['gpu_p95_ms'], 20)
        self.assertEqual(info['interval_p99_ms'], 40)
        self.assertEqual(info['slot_mean_ms'], 2)
        self.assertEqual(info['cpu_record_mean_ms'], 3)
        self.assertEqual(info['fps'], 1)
        self.assertEqual(info['passes']['light pass'], {'raw_ms': 6, 'normalized_ms': 12})
        self.assertEqual(data.report(1, 1)['present_gaps'], 0)
        self.assertNotIn('w', info['missing'])
        self.assertNotIn('sg', info['missing'])

    def test_gaps_duplicates_bad_samples_and_orphans(self):
        f = Frames(['p 1 1 20 0 0 0', 'p 1 1 20 0 0 0', 'p 2 1.04 20 0 0 0',
                    'g 3 2 1 1', 'c 2 nan 1 2 3 4', 'q 1 broken', 's 1.1',
                    '# 17 lines dropped here: the buffer was full'])
        r = f.report(1, 2)
        self.assertEqual(r['duplicates'], 1)
        self.assertEqual(r['missing']['c'], 2)
        self.assertEqual(r['file_missing']['p'], 1)
        self.assertEqual(r['malformed'], 2)
        self.assertEqual(r['present_gaps'], 1)
        self.assertEqual(r['nonzero_display_records'], 1)
        self.assertEqual(r['dropped_lines'], 17)

    def test_no_pass_counters_is_not_zero_cost(self):
        r = Frames(['# no q lines: unsupported', 'p 1 1 20 0 0 0']).report(1, 1)
        self.assertIsNone(r['passes'])
        self.assertNotIn('q', r['missing'])
        self.assertIsNone(r['gpu_mean_ms'])
        self.assertIsNone(r['slot_mean_ms'])

    def test_frame_weighting_and_empty_pass(self):
        r = Frames(['n 1 layer', 'n 2 extra', 'g 1 8 1 2', 'g 2 10 2 3', 'g 3 12 3 4',
                    'q 1 1:1 2:1', 'q 2 1:10', 'q 3 1:0', 'p 1 0 10 1 1 1',
                    'p 2 .02 20 1 1 1', 'p 3 .05 30 1 1 1']).report(0, 1)
        self.assertEqual(r['pass_frames'], 2)
        self.assertEqual(r['passes']['extra']['normalized_ms'], 2)
        self.assertEqual(r['passes']['layer']['normalized_ms'], 7)
        self.assertEqual(r['fps'], 3)

    def test_low_minimum(self):
        for fraction, count in ((.01, 500), (.001, 5000)):
            self.assertIsNone(low([10] * (count - 1), fraction))
            self.assertEqual(low([10] * (count - 5) + [50] * 5, fraction), 20)

    def test_blocks_and_bootstrap(self):
        times = [i / 50 for i in range(250)] + [5 + i / 25 for i in range(125)]
        r = Frames([f'p {i} {t} {20 if t < 5 else 40} 1 1 1' for i, t in enumerate(times)]).report(0, 10)
        self.assertEqual(r['blocks_fps'], [50, 25])
        self.assertEqual(r['block_ci95_fps'], [25, 50])
        self.assertEqual(bootstrap([40, 35, 29], [42, 37, 31]), [2, 2])
        self.assertIsNone(bootstrap([1]))
        with self.assertRaises(ValueError):
            bootstrap([1, 2], [1])

    def test_straddling_hitch_is_not_a_lost_frame(self):
        f = Frames(['p 1 .5 20 1 1 1', 'p 2 1.1 600 1 1 1',
                    'p 3 1.9 800 1 1 1', 'p 4 2.1 200 1 1 1'])
        self.assertEqual(f.coverage(1, 1), (True, 0))
        self.assertEqual(f.report(1, 1)['fps'], 2)
        self.assertFalse(f.coverage(1, 2)[0])

    def test_stability(self):
        self.assertFalse(stable([10, 10], 3))
        self.assertFalse(stable([10, 12, 12], 3))
        self.assertTrue(stable([10, 12, 12.2, 12.1], 3))


class HostTests(unittest.TestCase):
    def test_drive_checks(self):
        meta = dict(window_unix_s=10, duration_s=5, drive='night')
        log = PLACED + '\n' + ''.join(f'gtaiv: bench: coast {10+i/4} 000000AB {i*2} 1494 8 23 4 0.7\n'
                                      for i in range(20))
        self.assertEqual(drive_checks(log, meta)['displacement_m'], 38)
        for bad in (log.replace('000000AB', '000000AC', 1), log.replace(' 8 ', ' 0 '),
                    log.replace('0.7\n', '0.0\n'), log.replace('23 4', '13 1'),
                    log.replace(PLACED, ''), '\n'.join(log.splitlines()[:-1])):
            with self.assertRaises(RuntimeError):
                drive_checks(bad, meta)
        day = log.replace('23 4 0.7', '13 1 0.0')
        self.assertEqual(drive_checks(day, dict(meta, drive='day'))['samples'], 20)

    def test_crossing(self):
        track = ''.join(
            f'gtaiv: bench: crossing {i} lane {lane} model AAAAAAAA handle 0000000{lane+1} '
            f'at {x},{lane*3},1.0\n'
            for i in range(15) for lane, x in enumerate((i-7, 7-i)))
        meta = {}
        verify_crossing(track, meta, 15)
        self.assertEqual(meta['handles'], ['00000001', '00000002'])
        self.assertEqual(meta['lanes'][0][7], [0, 0, 1])
        for bad in (track.replace('00000002', '00000001'), track.replace('AAAAAAAA', 'BBBBBBBB', 1),
                    track.replace('00000002', '00000003', 1), track.replace('lane 0', 'lane 1', 1),
                    track.replace('at 7,3,', 'at 4,3,'), track.replace(',3,1.0', ',1,1.0'),
                    track.split('\n', 1)[1]):
            with self.assertRaises(RuntimeError):
                verify_crossing(bad, {}, 15)
        with self.assertRaises(RuntimeError):
            verify_crossing('\n'.join(track.splitlines()[:8]), {}, 4)

    def test_wheel_reference(self):
        log = ''.join(f'gtaiv: bench: wheel {i} car 00000002 index {j} pos 0,0,0 radius 0.3 '
                      f'angle {angle} speed -20.0\n'
                      for i, angle in enumerate([1.0, 0.0, -1.0]) for j in range(4))
        self.assertEqual(wheel_angles(log, '00000002', 3)[2], [1, 0, -1])
        for bad in (log.replace('index 3', 'index 2', 1), log.replace('00000002', '00000003', 1),
                    log.replace('angle 1.0', 'angle 3.14').replace('angle 0.0', 'angle -3.14')
                    .replace('angle -1.0', 'angle 3.14')):
            with self.assertRaises(RuntimeError):
                wheel_angles(bad, '00000002', 3)

    def test_crossing_motion(self):
        with tempfile.TemporaryDirectory() as name:
            path = Path(name) / 'frame.motion'
            w, h = 1286, 804
            data = bytearray(80 + 9*w*h)
            for y in range(280, 290):
                for x in range(620, 630):
                    pixel = y*w+x
                    struct.pack_into('<f', data, 80 + 4*w*h + 4*pixel, .0057)
                    dx = 0 if 623 <= x < 626 else (-20 if x < 627 else 20)
                    struct.pack_into('<ee', data, 80 + 4*pixel, dx/w, 0)
                    if y == 284:
                        data[80 + 8*w*h + pixel] = 255
            path.write_bytes(data)
            near, far = crossing_motion(path, [[[-421.9]], [[-421.9]]], 0)
            self.assertEqual(near, dict(samples=36, opposite=6, masked=6,
                                        stationary_unmasked=15, largest_patch=9))
            self.assertEqual(far['samples'], 0)

    def test_motion_shots(self):
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            (folder / 'startup.log').write_text('Metal API Validation Enabled')
            scene = """gtaiv: the game's arguments: -width 1920
gfx: Metal (Apple M1)
gfx: back buffer 1920x1200
gfx: scene at 0.67 of the back buffer, then MetalFX (temporal)
gfx: MetalFX sampling: 18 phases, material LOD bias -0.578
gfx: MetalFX temporal scaler 1286x804 -> 1920x1200
gfx: MetalFX reactive mask active with lighting depth
"""
            for i in range(3):
                shot = f'motion-{i}.bmp'
                scene += (f'gtaiv: bench: motion drive {i} at {i},1.5,2 speed 12.0 handle 00000412\n'
                          f'gfx: motion shot {22 + i} {shot}\n')
                (folder / shot).write_bytes(b'BM' + bytes(16) + struct.pack('<ii', 1920, 1200))
                with (folder / (shot + '.motion')).open('wb') as f:
                    f.write(struct.pack('<4I', 1286, 804, 1, 0))
                    f.truncate(80 + 1286 * 804 * 9)
            env = dict(RECOMP_RENDER_SCALE='0.67', RECOMP_UPSCALER='metalfx')
            log = folder / 'game.log'
            log.write_text(scene)
            verify_shots(folder, dict(shots='drive'), env)
            diagnostic = dict(env, GTAIV_SHOT_SCENE='1')
            for i in range(3):
                with (folder / f'motion-{i}.bmp.motion.scene').open('wb') as f:
                    f.write(struct.pack('<4IQ20f', 1, 1920, 1200, 1, 2 * i + 1, .2, -.3,
                                        .05, 1000, *([1., 0., 0., 0.] * 4)))
                    f.truncate(104 + 1920 * 1200 * 4)
            verify_shots(folder, dict(shots='drive'), diagnostic)
            with (folder / 'motion-2.bmp.motion.scene').open('r+b') as f:
                f.seek(16)
                f.write(struct.pack('<Q', 3))
            with self.assertRaises(RuntimeError):
                verify_shots(folder, dict(shots='drive'), diagnostic)
            for bad in (scene.replace('shot 23', 'shot 25'), scene.replace('0412', '0413', 1),
                        scene.replace('at 1,', 'at 0,'), scene.replace('12.0 handle', '0 handle')):
                log.write_text(bad)
                with self.assertRaises(RuntimeError):
                    verify_shots(folder, dict(shots='drive'), env)
            log.write_text(scene)
            with (folder / 'motion-2.bmp.motion').open('r+b') as f:
                f.write(struct.pack('<4I', 1286, 804, 1, 1))
            with self.assertRaises(RuntimeError):
                verify_shots(folder, dict(shots='drive'), env)

    def test_checks_readback_and_rejects_bad_scene(self):
        log = PLACED + '\ngtaiv: play: at -421.9,1494.0,18.9 heading 90, on foot, 13:00, interior 0'
        self.assertEqual(scene_checks(log), 1)
        for other in (PLACED, log + 'bench: no native', log.replace('on foot', 'in a car'),
                      log.replace('13:00', '18:00'), log.replace('interior 0', 'interior 3')):
            with self.assertRaises(RuntimeError):
                scene_checks(other)

    def test_effective_last_reset_and_fallback(self):
        text = """gtaiv: the game's arguments: -width 640 -width 1920
gfx: Metal (Apple M1)
gfx: back buffer 1024x768
gfx: scene at 0.88 of the back buffer, then SMAA and MetalFX (spatial)
gfx: back buffer 1920x1200
gfx: MetalFX spatial scaler 1690x1056 -> 1920x1200"""
        env = dict(RECOMP_RENDER_SCALE='0.88', RECOMP_UPSCALER='metalfx-spatial')
        self.assertEqual(effective(text, env)['render'], [1690, 1056])
        with self.assertRaises(RuntimeError):
            effective(text + ' unavailable: bilinear', env)

    def test_motion_samples_after_placement(self):
        log = ('gfx: motion samples: mask=3 1=4444\n' + PLACED +
               '\ngfx: motion samples: mask=16 1=12 2=38\ngfx: motion samples: mask=0 0=6 1=10')
        self.assertEqual(motion_samples(log), dict(reports=2, mask=16, vehicles=22, characters=38, other=6))
        self.assertFalse(motion_samples('unplaced')['reports'])

    def test_unknown_p_states(self):
        row = dict(gpu_ticks={'OFF': 2, 'P1': 3, 'P2': 1})
        self.assertIsNone(gpu_clock(row, {'P1': 100}))
        self.assertEqual(gpu_clock(row, {'P1': 100, 'P2': 200}), 125)

    @patch('isolation.preferences', return_value=b'fixture')
    @patch('isolation.command', return_value='{"GTAIV_SAVE_SYNC":"1","GTAIV_GFX":"metal","GTAIV_FULLSCREEN":"desktop"}')
    @patch.dict('os.environ', {'GTAIV_LOG': '/unsafe', 'DYLD_INSERT_LIBRARIES': 'bad', 'GTAIV_TEST_INPUT': 'bad'})
    def test_allowlist_and_order(self, *_):
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            env, args = prepare_env('helper', folder, folder / 'home', folder, 'b', True, False)
            self.assertTrue(SAFE.items() <= env.items())
            self.assertEqual(env['STDBUF2'], 'L')
            self.assertNotIn('DYLD_INSERT_LIBRARIES', env)
            self.assertNotIn('GTAIV_TEST_INPUT', env)
            self.assertEqual(env['GTAIV_LOG'], str(folder / 'game.log'))
            self.assertEqual(args[0], '--no-launcher')
            self.assertEqual(args[-4:], ['-width', '1920', '-height', '1200'])


    @patch('isolation.preferences', return_value=b'fixture')
    @patch('isolation.command', return_value='{"GTAIV_GFX":"metal"}')
    def test_lean_keeps_live_readbacks(self, *_):
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            env, _ = prepare_env('helper', folder, folder / 'home', folder, 'b', False, False)
            self.assertEqual(env['STDBUF2'], 'L')
            self.assertEqual(env['GTAIV_FPS_REPORT'], '5')
            self.assertNotIn('RECOMP_FRAME_LOG', env)
            self.assertNotIn('GTAIV_PERF', env)
            self.assertNotIn('GTAIV_OBJECT_MOTION', env)
        for mode, flags in [('baseline', '000'), ('mask', '100'), ('objects', '010'), ('both', '110'), ('full', '111')]:
            with tempfile.TemporaryDirectory() as name:
                folder = Path(name)
                env, _ = prepare_env('helper', folder, folder / 'home', folder, 'b', True, True, mode)
                self.assertTrue(SAFE.items() <= env.items())
                self.assertEqual(env['RECOMP_UPSCALER'], 'metalfx')
                self.assertEqual(env['GTAIV_MFX_REACTIVE'] + env['GTAIV_OBJECT_MOTION'] + env['GTAIV_MFX_SAMPLING'],
                                 flags)
                self.assertNotIn('GTAIV_MOTION_OWNERS', env)
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            env, _ = prepare_env('helper', folder, folder / 'home', folder, 'b', True, True, 'full', owners=False)
            self.assertEqual(env['GTAIV_MOTION_OWNERS'], '0')

    @patch('isolation.preferences', return_value=b'fixture')
    @patch('isolation.command', return_value='{"GTAIV_GFX":"metal"}')
    @patch.dict('os.environ', {'GTAIV_CASCADE_TILE_LIMIT': '1024', 'GTAIV_SKIP_CLEARED_DEPTH_COPY': '1'})
    def test_performance_overrides(self, *_):
        for tile in (None, 1024, 1536):
            with tempfile.TemporaryDirectory() as name:
                folder = Path(name)
                env, _ = prepare_env('helper', folder, folder / 'home', folder, 'b', True, False, 'full',
                                     cascade_tile=tile, skip_cleared_depth=bool(tile))
                self.assertEqual(env.get('GTAIV_CASCADE_TILE_LIMIT'), str(tile) if tile else None)
                self.assertEqual(env.get('GTAIV_SKIP_CLEARED_DEPTH_COPY'), '1' if tile else None)
                self.assertNotIn('MTL_DEBUG_LAYER', env)
                self.assertEqual(env['RECOMP_RENDER_SCALE'], '0.67')
                self.assertEqual(env['GTAIV_FPS_LIMIT'], '60')
        for config, tile in (('a', 1024), ('b', 2048)):
            with tempfile.TemporaryDirectory() as name, self.assertRaises(RuntimeError):
                folder = Path(name)
                prepare_env('helper', folder, folder / 'home', folder, config, True, False, cascade_tile=tile)

    @patch('isolation.check_games')
    def test_last_gate(self, check):
        with tempfile.TemporaryDirectory() as name:
            root = Path(name).resolve()
            folder = root / 'result'
            work = folder / 'work'
            home = root / 'state/home'
            app = work / (NAME + '.app') / 'Contents'
            app.mkdir(parents=True)
            exe = app / 'MacOS/gtaiv'
            env = dict(SAFE, GTAIV_LOG=str(folder / 'game.log'), HOME=str(home),
                       CFFIXED_USER_HOME=str(home), XDG_DATA_HOME=str(work / 'data'))
            with patch('isolation.RESULTS', root):
                for identity in (DOMAIN, BENCH):
                    (app / 'Info.plist').write_bytes(plistlib.dumps({'CFBundleIdentifier': identity}))
                    overrides = [{}] if identity == DOMAIN else [{key: 'wrong'} for key in env]
                    for change in overrides:
                        with self.assertRaises(RuntimeError):
                            guard(exe, work, folder, home, {**env, **change})
                check.assert_not_called()
                guard(exe, work, folder, home, env)
                check.assert_called_once()

    @patch('isolation.snapshot', return_value={'created': [1], 'edited': [3]})
    def test_protected_changes_are_recorded_and_rejected(self, _):
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            with self.assertRaises(RuntimeError):
                verify_snapshot(folder, {'removed': [1], 'edited': [2]})
            changes = json.loads((folder / 'isolation.json').read_text())
            self.assertFalse(changes['unchanged'])
            self.assertEqual(changes['changes'], ['created', 'edited', 'removed'])

    def test_energy_integral_clips_boundaries_and_requires_coverage(self):
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            meta = dict(window_unix_s=100, duration_s=5, start=dict(unix_s=100, uptime_s=0),
                        machine=dict(gpu_mhz_by_state={}))
            def rows(path, records):
                (folder / path).write_text(''.join(json.dumps(r) + '\n' for r in records))
            rows('system.jsonl', [dict(unix_s=100+i, thermal='nominal', ac=True, low_power=False,
                                       footprint_bytes=200, swap_bytes=800) for i in range(5)])
            rows('counters.jsonl', [dict(uptime_s=1, dt_s=2, gpu_w=4, cpu_w=10),
                                    dict(uptime_s=6, dt_s=5, gpu_w=2)])
            result = system_metrics(folder, meta)
            self.assertEqual(result['gpu_j'], 12)
            self.assertEqual(result['gpu_w'], 2.4)
            self.assertIsNone(result['cpu_j'])
            self.assertIsNone(result['gpu_mhz'])
            self.assertEqual(result['peak_footprint_bytes'], 200)
            self.assertEqual(result['peak_swap_bytes'], 800)

    @patch('isolation.sp.run')
    def test_foreign_process_or_broken_check(self, run):
        run.return_value.returncode = 0
        run.return_value.stdout = '42\n'
        check_games(42)
        with self.assertRaises(RuntimeError):
            check_games()
        run.return_value.returncode = 2
        with self.assertRaises(RuntimeError):
            check_games(42)


if __name__ == '__main__':
    unittest.main()
