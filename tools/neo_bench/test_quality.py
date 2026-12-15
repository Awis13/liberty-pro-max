"""Offline regression fixtures for the capture contract and image measurements."""
import unittest

from metrics import verify_reference

try:
    import cv2 as cv
    import numpy as np
    import flip_evaluator
except ModuleNotFoundError:
    have_images = False
else:
    have_images = True
    from quality import camera_checks, checks, image_scores, reprojection, revealed_pixels, worst_tile


class ReferenceTests(unittest.TestCase):
    def setUp(self):
        self.meta = dict(scene_inputs=[dict(serial=i, jitter=[x, .1]) for i, x in [(8, 0), (10, .25), (12, .25)]],
                         resets=[], simulation=[dict(tick=35+i, step_s=1/60, time_s=i/60) for i in range(3)])
        self.log = 'gfx: reference A 8\ngfx: reference B 10 from 8\ngfx: reference C 12 from 8\n'

    def test_midpoint(self):
        verify_reference(self.meta, self.log)
        self.assertEqual(self.meta['reference']['endpoints'], [0, 2])
        self.assertEqual(self.meta['reference']['held_out'], 1)

    def test_contaminated_history(self):
        with self.assertRaisesRegex(RuntimeError, 'history'):
            verify_reference(self.meta, self.log.replace('12 from 8', '12 from 10'))
        self.meta['scene_inputs'][2]['jitter'][1] = -.1
        with self.assertRaisesRegex(RuntimeError, 'jitter'):
            verify_reference(self.meta, self.log)

    def test_discontinuity(self):
        for key in ('tick', 'time_s', 'step_s'):
            with self.subTest(key=key):
                sample = self.meta['simulation'][1]
                old = sample[key]
                sample[key] += 1
                with self.assertRaisesRegex(RuntimeError, 'simulation'):
                    verify_reference(self.meta, self.log)
                sample[key] = old
        self.meta['resets'] = [1]
        with self.assertRaisesRegex(RuntimeError, 'sequence'):
            verify_reference(self.meta, self.log)


@unittest.skipUnless(have_images, 'optional requirements-quality.txt')
class ImageTests(unittest.TestCase):
    def setUp(self):
        self.grid = np.indices((192, 256), 'f')[::-1].transpose(1, 2, 0).copy()
        self.image = np.random.default_rng(42).integers(0, 256, (192, 256, 3), 'u1')

    def test_known_backward_motion(self):
        # Move the texture right three pixels and up two in the current image.
        now = np.roll(self.image, (-2, 3), axis=(0, 1))
        region = np.zeros(now.shape[:2], bool)
        region[30:-30, 30:-30] = True
        field = np.zeros_like(self.grid)
        field[:] = [-3, 2]
        frame = dict(image=now, flow=field, mask=~region)
        old = dict(image=self.image)
        def measure():
            return reprojection(frame, old, self.grid, np.zeros_like(field), region, region)[0]
        good = measure()
        self.assertGreater(good['tracks'], 20)
        self.assertLess(good['track_epe_p95_px'], .5)
        self.assertEqual(good['motion_mae'], 0)
        field *= -1
        wrong = measure()
        self.assertGreater(wrong['track_epe_p95_px'], 6)
        self.assertGreater(wrong['motion_mae'], 50)
        frame['mask'][:] = True
        self.assertEqual(measure(), {'samples': 0})

    def test_camera_origin_and_reversed_depth(self):
        vp = np.eye(4)
        vp[2, 0] = 1/8
        m = np.eye(4, dtype='f')
        m[3, 0], m[2, 0] = 1/8, -1/8
        frame = dict(vp=np.eye(4), matrix=m, reverse=True, z=np.full(self.grid.shape[:2], .25))
        flow, _, metrics = camera_checks(frame, dict(vp=vp), self.grid)
        np.testing.assert_allclose(flow[..., 0], 12, atol=.001)
        self.assertLess(metrics['matrix_p95_px'], .001)

    def test_visibility_and_leak(self):
        grid = np.indices((400, 640), 'f')[::-1].transpose(1, 2, 0)
        z = np.full((400, 640), .002)
        old = z.copy()
        old[240:300, 180:400] = .005
        frame = dict(z=z, mask=np.zeros_like(z, bool), flow=np.zeros_like(grid))
        frame['flow'][260, 200, 0] = -12
        stats, _ = revealed_pixels(frame, dict(z=old), grid, -421.9)
        self.assertGreater(stats['distant'], 1000)
        self.assertEqual(stats['suspect_leaks'], 1)

    def test_midpoint_comparison_and_crop(self):
        scores, _ = image_scores(self.image, self.image)
        self.assertTrue(scores['identical'])
        self.assertAlmostEqual(scores['ssim'], 1)
        self.assertLess(scores['flip'], 1e-5)
        changed = self.image.copy()
        changed[10:75, 120:185] = 0
        scores, error = image_scores(self.image, changed)
        self.assertLess(scores['ssim'], .99)
        self.assertGreater(scores['flip'], 0)
        tile = worst_tile(error, np.ones_like(error, bool))
        self.assertTrue(120 <= tile['x'] < 185 and 10 <= tile['y'] < 75)
        with self.assertRaisesRegex(RuntimeError, 'equal'):
            image_scores(self.image, changed[1:])

    def test_camera_cut_must_reset_exactly_once(self):
        rows = [dict(frame=i, turn_deg=120 if i == 2 else 0, reset=i == 2, fov_deg=57 if i == 1 else 45,
                     samples=1000, matrix_p95_px=0, field_camera_delta_p95_px=0) for i in range(4)]
        self.assertTrue(all(checks('camera', dict(resets=[2]), rows).values()))
        self.assertFalse(all(checks('camera', dict(resets=[3]), rows).values()))
