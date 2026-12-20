"""Analyze a saved benchmark log, or time a street run on the foreground Android app."""
import argparse
from collections import namedtuple
import math
from pathlib import Path
import re
import statistics
import subprocess
import time

PACKAGE = "io.github.bmg09.libertypromax"
FILES = f"/sdcard/Android/data/{PACKAGE}/files"
EXPECTED = {"drive": "in a car", "walk": "on foot"}
POSITION = re.compile(r"gtaiv: play: at ([-.\d]+),([-.\d]+),.*? (in a car|on foot), .*?interior (\d+)")
Sample = namedtuple("Sample", "phase ns frame clock handoff render presents draws passes shows "
                              "submits submit_ns fence_ns vehicles")


def summarize(samples, positions, phase, seconds):
    if len(positions) < 2 or any(p[3] != "0" for p in positions):
        raise ValueError(f"phase {phase} lacks outdoor gameplay samples")
    if len(samples) < 2 or samples[-1].ns - samples[0].ns < (seconds - 1) * 1e9:
        raise ValueError(f"phase {phase} was cut short")
    # Drop the first second and last half-second, including both switch boundaries.
    rows = [r for r in samples if samples[0].ns + 1e9 <= r.ns <= samples[-1].ns - 5e8]
    if len(rows) < 2:
        raise ValueError("no complete interval")
    a, b = rows[0], rows[-1]
    count = len(rows) - 1
    elapsed = (b.ns - a.ns) / 1e9
    dt = [y.ns - x.ns for x, y in zip(rows, rows[1:])]
    if min(dt) <= 0 or any((y.frame - x.frame) % 2**32 != 1 for x, y in zip(rows, rows[1:])):
        raise ValueError(f"phase {phase} game frame counter and loop disagree")
    clock = (b.clock - a.clock) % 2**32
    if not 0 < clock <= elapsed * 2000 or abs(b.presents - a.presents - count) > 2:
        raise ValueError(f"phase {phase} game clock or Present count is inconsistent")
    if b.draws <= a.draws or not any(r.vehicles for r in rows):
        raise ValueError(f"phase {phase} has no draw requests or vehicles")
    if phase == 2:
        if b.passes != a.passes or b.shows != a.shows:
            raise ValueError("render passes or window presentation in minimal phase")
    elif b.passes <= a.passes or b.shows <= a.shows:
        raise ValueError(f"phase {phase} failed to render")
    points = [(float(x), float(y)) for x, y, _, _ in positions]
    steps = [math.dist(x, y) for x, y in zip(points, points[1:])]
    ordered = sorted(dt)
    return dict(seconds=elapsed, game_hz=count / elapsed, present_hz=(b.presents - a.presents) / elapsed,
                clock_pct=clock / (elapsed * 10), budget_pct=100 * sum(t * 60 <= 10**9 for t in dt) / count,
                median_ms=statistics.median(dt) / 1e6, p95_ms=ordered[math.ceil(.95 * count)-1] / 1e6,
                p99_ms=ordered[math.ceil(.99 * count)-1] / 1e6, worst_ms=max(dt) / 1e6,
                handoff_ms=sum(r.handoff for r in rows[1:]) / count / 1e6,
                render_ms=(b.render - a.render) / count / 1e6, draws=(b.draws - a.draws) / count,
                passes=(b.passes - a.passes) / count, submits=(b.submits - a.submits) / count,
                submit_ms=(b.submit_ns - a.submit_ns) / count / 1e6,
                fence_ms=(b.fence_ns - a.fence_ns) / count / 1e6,
                vehicles=statistics.median(r.vehicles for r in rows), distance=sum(steps),
                moving_pct=100 * sum(step >= 1 for step in steps) / len(steps))


def analyze(text):
    start = text.rfind("ceiling: start ")
    if start < 0 or "ceiling: done" not in text[start:]:
        raise ValueError("no complete benchmark at the end of this log")
    block = text[start:].split("ceiling: done", 1)[0]
    seconds = re.match(r"ceiling: start pid=\d+ seconds=(\d+)", block)
    if not seconds or re.findall(r"ceiling: phase=(\d+)", block) != ["1", "2", "3"]:
        raise ValueError("missing phase")
    samples = {1: [], 2: [], 3: []}
    positions = {1: [], 2: [], 3: []}
    phase = 0
    for line in block.splitlines():
        if line.startswith("ceiling: phase="):
            phase = int(line.split("=")[1])
        elif line.startswith("cc "):
            fields = line.split()[1:]
            if len(fields) != len(Sample._fields) or fields[0] not in ("1", "2", "3"):
                raise ValueError("malformed frame sample")
            row = Sample(*map(int, fields))
            samples[row.phase].append(row)
        elif phase and (point := POSITION.search(line)):
            positions[phase].append(point.groups())
    return [summarize(samples[i], positions[i], i, int(seconds[1])) for i in (1, 2, 3)]


def report(text, expected=None):
    rows = analyze(text)
    if expected:
        movement = POSITION.findall(text.rsplit("ceiling: start ", 1)[-1].split("ceiling: done")[0])
        if any(p[2] != expected for p in movement) or any(r["moving_pct"] < 50 for r in rows):
            raise ValueError("player changed transport or moved in fewer than half the position intervals")
    print("Metric                Normal    Minimal   Recovery")
    for key in rows[0]:
        print(f"{key:20}" + "".join(f"{r[key]:10.2f}" for r in rows))
    print("Minimal measures game updates. Present calls include skipped frames.")
    print("budget_pct counts intervals within 1/60 s. moving_pct counts position changes of at least 1 m.")
    print("Vehicle counts include the whole pool. Distance uses sampled positions in metres.")


def capture(serial, seconds, motion, destination):
    """No installs, launches, settings changes or device selection by default."""
    adb = ["adb", "-s", serial]

    def shell(command):
        return subprocess.check_output(adb + ["shell", command], text=True, timeout=10).strip()

    pid = shell(f"pidof {PACKAGE}")
    if not pid.isdecimal():
        raise ValueError("expected exactly one game process")
    focus = (f'test "$(pidof {PACKAGE})" = "{pid}" && '
             f"dumpsys window | grep mCurrentFocus | grep -Fq '{PACKAGE}/'")

    def guarded(command):
        return shell(f"{focus} || exit 1; {command}")

    log = f"{FILES}/log.txt"
    request = f"{FILES}/cpu-ceiling-{pid}.once"
    current = guarded(f"grep -E '^ceiling: |gtaiv: play:' {log}")
    points = POSITION.findall(current)
    status = [line for line in current.splitlines() if line.startswith("ceiling:")]
    ready = f"ceiling: ready pid={pid}"
    if ready not in status or status[-1] not in (ready, "ceiling: done"):
        raise ValueError("need an idle CPU benchmark build in the foreground")
    if not points or points[-1][3] != "0":
        raise ValueError("wait for a logged outdoor position")
    expected = EXPECTED.get(motion)
    if expected and points[-1][2] != expected:
        raise ValueError(f"expected player {expected}")
    if destination.exists():
        raise ValueError("use a new log path")
    destination.parent.mkdir(parents=True, exist_ok=True)
    # Publish a whole request atomically. It is consumed once by this PID.
    guarded(f"test ! -e {request} && echo {seconds} > {request}.tmp && mv {request}.tmp {request}")
    deadline = time.monotonic() + seconds * 3 + 15
    # Leave time for ADB round trips and settle before each phase boundary.
    sequence = {"still": (), "walk": (("W", 3000), ("S", 3000)) * ((seconds - 2) // 7),
                "drive": (("W", 1700), ("SPACE", 1300)) * ((seconds - 2) // 4)}[motion]
    next_phase = 1
    while time.monotonic() < deadline:
        time.sleep(1)
        updates = shell(f"grep '^ceiling: ' {log}").splitlines()[len(status):]
        if not updates:
            continue
        if updates[-1] == "ceiling: done":
            guarded("true")
            subprocess.run(adb + ["pull", log, str(destination)], check=True, timeout=20)
            if expected and next_phase != 4:
                raise ValueError("a control sequence was missed")
            report(destination.read_text(errors="replace"), expected)
            return
        if updates[-1] == f"ceiling: phase={next_phase}":
            print(("normal", "minimal", "recovery")[next_phase - 1], flush=True)
            if sequence:
                time.sleep(1)
                for key, ms in sequence:
                    guarded(f'test "$(grep \'^ceiling: \' {log} | tail -1)" = "ceiling: phase={next_phase}" '
                            f'&& input keyevent --duration {ms} KEYCODE_{key}')
            next_phase += 1
    raise ValueError("benchmark timed out. Check log.txt and game focus")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("log", type=Path, help="existing log, or a new output path with --serial")
    parser.add_argument("--serial", help="run on this ADB serial only, while the game is in front")
    parser.add_argument("--seconds", type=int, default=20, help="10 to 30 seconds per phase")
    parser.add_argument("--motion", choices=["still", "walk", "drive"], default="still")
    args = parser.parse_args()
    try:
        if args.serial:
            if not 10 <= args.seconds <= 30:
                parser.error("use 10 to 30 seconds per phase")
            capture(args.serial, args.seconds, args.motion, args.log)
        else:
            report(args.log.read_text(errors="replace"), EXPECTED.get(args.motion))
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        parser.exit(1, f"{error}\n")


if __name__ == "__main__":
    main()
