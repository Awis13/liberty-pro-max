"""Controlled checks of scene diagnostics without game data or a display."""
import unittest

try:
    import cv2
    import numpy as np
except ModuleNotFoundError:
    have_images = False
else:
    have_images = True
    from metrics import JOINTS, joint_samples
    from scene_probes import (glass_checks, joint_checks, lod_checks,
                              overlay_metrics, road_residual, vehicle_samples, weather_checks)


@unittest.skipUnless(have_images, 'optional requirements-quality.txt')
class SceneTests(unittest.TestCase):
    def test_weather_requires_rain_not_only_selection(self):
        rows = [{} for _ in range(2)]
        checks = {}
        log = 'bench: weather 0 hour 23 type 4 rain 1.0\nbench: weather 1 hour 23 type 4 rain 0.0'
        weather_checks(log, rows, checks)
        self.assertFalse(all(checks.values()))
        weather_checks(log.replace('rain 0.0', 'rain 1.0'), rows, checks)
        self.assertTrue(all(checks.values()))
        with self.assertRaises(RuntimeError):
            weather_checks(log, [{}], checks)

    def test_reverse_depth_road_correspondence(self):
        h, w = 64, 96
        grid = np.indices((h, w), 'f')[::-1].transpose(1, 2, 0).copy()
        transform = np.eye(4, dtype='f')
        transform[2, 2], transform[3, 2] = -1, 1
        now = dict(matrix=transform, image=np.full((h, w, 3), 120, 'u1'), flow=np.zeros_like(grid),
                   z=np.full((h, w), .005, 'f'), mask=np.zeros((h, w), bool))
        old = dict(image=np.full_like(now['image'], 90), z=now['z'].copy())
        stats = road_residual(now, old, grid)
        self.assertGreater(stats['samples'], 100)
        self.assertEqual(stats['p95_rgb'], 30)
        self.assertEqual(stats['over_20_fraction'], 1)
        old['z'] *= 1.5
        self.assertEqual(road_residual(now, old, grid)['samples'], 0)

    def test_overlay_leak_and_absence(self):
        background = np.zeros((50, 50, 3), 'u1')
        text = background.copy()
        text[15:30] = 100
        clean = overlay_metrics(text, background, background, np.s_[:])
        self.assertEqual(clean['overlay_pixels'], 750)
        self.assertEqual(clean['scene_projection'], 0)
        leak = overlay_metrics(text, text//2, background, np.s_[:])
        self.assertEqual(leak['scene_projection'], 1)
        self.assertEqual(overlay_metrics(text, text, background, np.s_[:])['overlay_pixels'], 0)

    def test_owner_identity_and_recovery(self):
        inputs = [dict(serial=i) for i in [3, 5, 7]]
        lines = []
        for i, scene in enumerate(inputs):
            lines.append(f'bench: vehicle {i} 00000D02 0A001000 01020304 {-70*i} 0 0 windows 0')
            lines.append(f'gfx: shot owner {scene["serial"]} 0002AABB0A001000 draws 1 triangles '
                         f'{100 if not i else 35} new {int(i == 1)} reused 0 matched {int(i != 1)}')
        log = '\n'.join(lines)
        tests, details = {}, {}
        data = vehicle_samples(log, inputs)
        lod_checks(data, tests, details)
        self.assertTrue(all(tests.values()))
        self.assertEqual(details['geometry_changes'], [1])
        data[1]['geometry']['reused'] = 1
        lod_checks(data, tests, details)
        self.assertFalse(all(tests.values()))
        data = vehicle_samples(log.replace('0002AABB', '0003AABB'), inputs)
        lod_checks(data, tests, details)
        self.assertFalse(all(tests.values()))
        self.assertFalse(details['geometry_changes'])

    def test_glass_without_depth_change(self):
        empty = dict(image=np.zeros((400, 960, 3), 'u1'), z=np.ones((400, 960), 'f'),
                     mask=np.zeros((400, 960), bool))
        pane = dict(empty, image=empty['image'].copy())
        pane['image'][200:250, 450:650] = 45
        samples = [dict(position=[0, 0, 0], windows=3 if i < 4 else 0) for i in range(12)]
        tests, details = {}, {}
        def measure():
            glass_checks(samples, lambda i: pane if i < 4 else empty, lambda *args: '', tests, details)
        measure()
        self.assertEqual(details['similar_depth_unmasked'], 10000)
        self.assertFalse(all(tests.values()))
        pane['mask'] = pane['image'][:, :, 0] > 0
        measure()
        self.assertTrue(all(tests.values()))

    def test_joint_projection_sign_visibility_and_gaps(self):
        pose = {tag: [0., 0., 0.] for tag in JOINTS}
        moved = {tag: [.125, -.0625, 0.] for tag in JOINTS}
        frames = [dict(vp=np.eye(4), matrix=np.eye(4), flow=np.full((64, 64, 2), [-4, -2], 'f'),
                       z=np.full((64, 64), 1/11, 'f'), mask=np.zeros((64, 64), bool)) for _ in range(2)]
        inputs = [dict(near=.1, far=10., jitter=[0., 0.])]*2
        def compare():
            return joint_checks([pose, moved], frames, inputs, [{}, {}])
        stats = compare()
        self.assertEqual(stats['pairs'], len(JOINTS))
        self.assertEqual(stats['median_px'], 0.)
        frames[1]['flow'] *= -1
        self.assertGreater(compare()['median_px'], 8)
        frames[1]['mask'][:] = True
        self.assertEqual(compare()['pairs'], 0)
        frames[1]['mask'][:] = False
        frames[0]['z'][:] = 1
        self.assertEqual(compare()['pairs'], 0)
        log = '\n'.join(f'bench: joint 0 {tag} 0 0 0' for tag in JOINTS)
        with self.assertRaisesRegex(RuntimeError, 'degenerate'):
            joint_samples(log, [[0, 0, 0]])
        log = log.replace('1205 0 0 0', '1205 0 0 0.8')
        self.assertEqual(len(joint_samples(log, [[0, 0, 0]])[0]), 21)
        with self.assertRaises(RuntimeError):
            joint_samples(log.replace(' 417 ', ' 418 '), [[0, 0, 0]])
