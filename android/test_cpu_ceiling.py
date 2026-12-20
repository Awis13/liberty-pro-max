"""Synthetic traces exercise the report without a device or game files."""
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from cpu_ceiling import analyze, capture, report


def trace():
    lines = ["ceiling: start pid=42 seconds=10"]
    tick = clock = draws = passes = shows = 0
    for phase in (1, 2, 3):
        lines.append(f"ceiling: phase={phase}")
        step = 16 if phase == 2 else 50
        for offset in range(0, 10000, step):
            if offset % 2000 == 0:
                lines.append(f"warning: gtaiv: play: at 900.0,{offset // 200}.0,15.0 heading 0, "
                             "in a car, 06:43, interior 0")
            tick += 1
            clock += step
            draws += 100
            passes += 10 if phase != 2 else 0
            shows += phase != 2
            lines.append(f"cc {phase} {clock * 1000000} {tick} {clock} 500000 {tick * 1000000} "
                         f"{tick} {draws} {passes} {shows} {passes + tick} 0 0 24")
    # The app buffers frame rows until after the final recovery frame.
    return "\n".join([s for s in lines if not s.startswith("cc ")] +
                      [s for s in lines if s.startswith("cc ")] + ["ceiling: done"])


class CeilingTests(unittest.TestCase):
    def test_three_windows(self):
        rows = analyze(trace())
        self.assertEqual([r["game_hz"] for r in rows], [20, 62.5, 20])
        self.assertEqual([r["budget_pct"] for r in rows], [0, 100, 0])
        self.assertEqual(rows[1]["p99_ms"], 16)
        self.assertEqual(rows[1]["passes"], 0)
        self.assertEqual(rows[1]["submits"], 1)
        self.assertEqual(rows[1]["distance"], 40)
        self.assertEqual(rows[1]["vehicles"], 24)

    def test_hitch_included(self):
        lines = trace().splitlines()
        for i, line in enumerate(lines):
            if line.startswith("cc 2 "):
                row = line.split()
                if int(row[2]) > 15_000_000_000:
                    row[2] = str(int(row[2]) + 100_000_000)
                    lines[i] = " ".join(row)
        middle = analyze("\n".join(lines))[1]
        self.assertEqual(middle["worst_ms"], 116)
        self.assertLess(middle["game_hz"], 62.5)
        self.assertLess(middle["budget_pct"], 100)

    def test_invalid(self):
        good = trace()
        for bad in (good[:-5], good.replace("interior 0", "interior 9734"),
                    good.replace("ceiling: phase=2", ""), good + "\nceiling: start pid=42 seconds=10"):
            with self.assertRaises(ValueError):
                analyze(bad)

    def test_bad_counters(self):
        for field in (3, 4, 7, 8, 9, 10):
            lines = trace().splitlines()
            for i, line in enumerate(lines):
                if line.startswith("cc 2 "):
                    row = line.split()
                    row[field] = row[3] if field in (9, 10) else "0"
                    lines[i] = " ".join(row)
            with self.subTest(field=field), self.assertRaises(ValueError):
                analyze("\n".join(lines))

    def test_does_not_credit_a_stationary_or_mixed_drive(self):
        good = trace()
        with self.assertRaises(ValueError):
            report(good.replace("in a car", "on foot", 1), "in a car")
        with self.assertRaises(ValueError):
            report("\n".join(line.replace(line.split(",")[1], "0.0") if "play: " in line else line
                             for line in good.splitlines()), "in a car")

    def test_adb_driver(self):
        ready = "ceiling: ready pid=42"
        position = next(line for line in trace().splitlines() if "play: " in line)
        markers = [ready] + [line for line in trace().splitlines() if line.startswith("ceiling: ")]
        sent = []
        phases = iter([3, 4, 5, 6])

        def fake_output(command, **kwargs):
            self.assertEqual(command[:4], ["adb", "-s", "fake", "shell"])
            cmd = command[-1]
            if cmd.startswith("pidof "):
                return "42"
            if "grep -E" in cmd:
                return ready + "\n" + position
            if cmd.startswith("grep "):
                return "\n".join(markers[:next(phases)])
            self.assertIn("mCurrentFocus", cmd)
            if "input keyevent" in cmd:
                self.assertIn("ceiling: phase=", cmd)
                sent.append(cmd.split()[-1])
            return ""

        def fake_pull(command, **kwargs):
            self.assertEqual(command[3], "pull")
            Path(command[-1]).write_text(trace())

        with tempfile.TemporaryDirectory() as folder, patch("cpu_ceiling.time.sleep"), \
                patch("cpu_ceiling.subprocess.check_output", side_effect=fake_output), \
                patch("cpu_ceiling.subprocess.run", side_effect=fake_pull), patch("builtins.print"):
            capture("fake", 10, "drive", Path(folder) / "test.log")
        self.assertEqual(sent, ["KEYCODE_W", "KEYCODE_SPACE"] * 6)

    def test_no_capture_when_foreground_check_fails(self):
        with patch("cpu_ceiling.subprocess.check_output",
                   side_effect=["42", subprocess.CalledProcessError(1, "focus")]) as adb, \
                self.assertRaises(subprocess.CalledProcessError):
            capture("fake", 20, "drive", Path("unused.log"))
        self.assertEqual(adb.call_count, 2)


if __name__ == "__main__":
    unittest.main()
