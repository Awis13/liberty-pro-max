"""Frame-log v2 reader and block statistics. No external dependencies."""
from collections import Counter, defaultdict
from math import ceil, isfinite
from random import Random
import re
from statistics import mean, median

MOTION_COUNTS = ('captured', 'vertices', 'matched', 'unmatched', 'ambiguous',
                 'dropped', 'pack_failed', 'reference_frames')


def quantile(values, q):
    ordered = sorted(values)
    return ordered[max(0, ceil(len(ordered) * q) - 1)] if ordered else None


def low(intervals, fraction):
    # At least five slow frames in the tail. No extrapolation for short runs.
    n = int(len(intervals) * fraction)
    if n < 5:
        return None
    return 1000 / mean(sorted(intervals, reverse=True)[:n])


def bootstrap(blocks, paired=None, *, draws=5000, seed=476):
    """Percentile CI for a block mean or mean of matched B-A differences."""
    if paired is not None:
        if len(paired) != len(blocks):
            raise ValueError('unpaired blocks')
        blocks = [b - a for a, b in zip(blocks, paired)]
    if len(blocks) < 2:
        return None
    rng = Random(seed)
    samples = [sum(rng.choices(blocks, k=len(blocks))) / len(blocks) for _ in range(draws)]
    return [quantile(samples, .025), quantile(samples, .975)]


def stable(windows, threshold_pct):
    return len(windows) >= 3 and all(
        a > 0 and b > 0 and abs(b / a - 1) * 100 < threshold_pct
        for a, b in zip(windows[-3:-1], windows[-2:]))


def number(token):
    x = float(token)
    if not isfinite(x) or x < 0:
        raise ValueError('invalid timer')
    return x


class Frames:
    def __init__(self, lines):
        self.rows = defaultdict(dict)
        self.names = {}
        self.counts = Counter()
        self.dropped = self.duplicates = self.malformed = self.nonzero_s = 0
        self.no_counters = False
        self.epoch = None
        for line in lines:
            if line.startswith('#'):
                if m := re.match(r'# began at unix time ([\d.]+)', line):
                    self.epoch = float(m[1])
                if m := re.match(r'# (\d+) lines dropped', line):
                    self.dropped += int(m[1])
                if line.startswith('# no q lines'):
                    self.no_counters = True
                continue
            fields = line.split()
            if not fields:
                continue
            kind = fields[0]
            self.counts[kind] += 1
            try:
                if kind in ('s', 'sg'):  # no serial, never zip these with p
                    self.nonzero_s += number(fields[1]) != 0
                elif kind == 'd':
                    _, serial, start, shown, result = fields
                    start, shown = number(start), number(shown)
                    if result not in ('shown', 'dropped', 'hidden', 'size', 'unavailable') or (
                            (result == 'shown') != (shown > 0) or (shown and shown < start)):
                        raise ValueError('invalid display result')
                    row = self.rows[int(serial)]
                    if kind in row:
                        self.duplicates += 1
                    row[kind] = (start, shown, result)
                elif kind == 'n':
                    self.names[int(fields[1])] = line.split(maxsplit=2)[2].strip()
                elif kind in ('p', 'c', 'g', 'q', 'r', 'm'):
                    serial = int(fields[1])
                    if kind == 'q':
                        value = Counter()
                        for item in fields[2:]:
                            key, ms = item.split(':')
                            value[int(key)] += number(ms)
                    elif kind == 'm':
                        counts = [int(x) for x in fields[2:10]]
                        # (A 13th field, the owned draws, from engines with draw owners.)
                        owned = int(fields[12]) if len(fields) == 13 else None
                        if (len(fields) not in (12, 13) or min(counts) < 0 or counts[2] + counts[3] != counts[0]
                                or counts[4] > counts[3] or counts[7] > 1
                                or (owned is not None and not 0 <= owned <= counts[0])):
                            raise ValueError('invalid motion counts')
                        value = dict(zip(MOTION_COUNTS, counts), capture_ms=number(fields[10]),
                                     match_ms=number(fields[11]))
                        if owned is not None:
                            value['owned'] = owned
                    else:
                        value = [number(x) for x in fields[2:]]
                        if len(value) != {'p': 5, 'c': 5, 'g': 3, 'r': 5}[kind]:
                            raise ValueError('short record')
                    if kind in self.rows[serial]:
                        self.duplicates += 1
                    self.rows[serial][kind] = value
            except (ValueError, IndexError):
                self.malformed += 1

    def missing(self, rows):
        kinds = ['p', 'c', 'g', 'r']
        if not self.no_counters:
            kinds.append('q')
        return {kind: sum(kind not in r for r in rows) for kind in kinds}

    def window(self, start, duration):
        return [r for r in self.rows.values()
                if 'p' in r and start <= r['p'][0] < start + duration]

    def coverage(self, start, duration):
        # A long interval can straddle a boundary. Check the two bracketing
        # records and timing continuity, not the sum of whole intervals.
        ordered = sorted(r['p'] for r in self.rows.values() if 'p' in r)
        covered = bool(ordered and ordered[0][0] < start and ordered[-1][0] >= start + duration)
        gaps = sum(abs((b[0] - a[0]) * 1000 - b[1]) > 1
                   for a, b in zip(ordered, ordered[1:]) if b[0] >= start and a[0] < start + duration)
        return covered, gaps

    def gpu_window(self, start, duration=30):
        rows = self.window(start, duration)
        if not rows or any('g' not in r for r in rows):
            raise ValueError('no complete GPU window')
        if not self.coverage(start, duration)[0]:
            raise ValueError('incomplete stabilization window')
        return median(r['g'][0] for r in rows)

    def display(self, rows):
        # GPU completion and presentation callbacks may arrive out of order.
        # Older logs contain only s records, which cannot identify a Present.
        if not self.counts['d']:
            return None
        samples = [r['d'] for r in rows if 'd' in r]
        times = sorted(t for _, t, _ in samples if t)
        gaps = [1000 * (b - a) for a, b in zip(times, times[1:])]
        latency = [1000 * (t - p) for p, t, _ in samples if t]
        return dict(results=dict(Counter(reason for _, _, reason in samples)),
                    missing=len(rows) - len(samples), shown=len(times),
                    interval_p99_ms=quantile(gaps, .99), longest_ms=max(gaps, default=None),
                    present_to_display_p95_ms=quantile(latency, .95))

    def report(self, start, duration):
        rows = self.window(start, duration)
        intervals = [r['p'][1] for r in rows if r['p'][1] > 0]
        if not intervals:
            raise ValueError('no measured intervals')
        gpu = [r['g'][0] for r in rows if 'g' in r]
        waits = [r['c'][0] for r in rows if 'c' in r]
        cpu = [r['c'][1] for r in rows if 'c' in r]
        raw, normalized = Counter(), Counter()
        covered = 0
        unknown = set()
        for r in rows:
            if 'g' not in r or not sum(r.get('q', {}).values()):
                continue
            covered += 1
            factor = r['g'][0] / sum(r['q'].values())
            for key, ms in r['q'].items():
                if key not in self.names:
                    unknown.add(key)
                name = self.names.get(key, f'unknown {key}')
                raw[name] += ms
                normalized[name] += ms * factor
        passes = {name: {'raw_ms': raw[name] / covered, 'normalized_ms': normalized[name] / covered}
                  for name in raw}
        blocks = []
        for offset in range(0, duration - 4, 5):
            part = self.window(start + offset, 5)
            blocks.append(len(part) / 5)
        # A jump in serial alone is legal (intermediate readback). Check
        # elapsed p time against its interval instead to spot whole lost rows.
        covered_window, gaps = self.coverage(start, duration)
        motion = [r['m'] for r in rows if 'm' in r]
        totals = None
        if motion:
            totals = {key: sum(m[key] for m in motion) for key in MOTION_COUNTS}
            totals.update(frames=len(motion), overflow_frames=sum(m['dropped'] > 0 for m in motion),
                          capture_mean_ms=mean(m['capture_ms'] for m in motion),
                          match_mean_ms=mean(m['match_ms'] for m in motion))
            owned = [m['owned'] for m in motion if 'owned' in m]
            if owned:
                totals['owned'] = sum(owned)
        return dict(start_s=start, duration_s=duration, frames=len(rows), covered_window=covered_window,
                    motion=totals, display=self.display(rows),
                    interval_sum_s=sum(intervals) / 1000, fps=len(rows) / duration,
                    low_1=low(intervals, .01), low_01=low(intervals, .001),
                    blocks_fps=blocks, block_ci95_fps=bootstrap(blocks),
                    gpu_median_ms=median(gpu) if gpu else None, gpu_mean_ms=mean(gpu) if gpu else None,
                    gpu_p95_ms=quantile(gpu, .95), interval_p99_ms=quantile(intervals, .99),
                    cpu_record_mean_ms=mean(cpu) if cpu else None,
                    slot_mean_ms=mean(waits) if waits else None, slot_p99_ms=quantile(waits, .99),
                    passes=passes or None, pass_frames=covered, unknown_ids=sorted(unknown),
                    present_gaps=gaps, missing=self.missing(rows), file_missing=self.missing(self.rows.values()),
                    records=dict(self.counts), dropped_lines=self.dropped, duplicates=self.duplicates,
                    malformed=self.malformed, nonzero_display_records=self.nonzero_s,
                    stage_counters=False if self.no_counters else bool(self.counts['q']))
