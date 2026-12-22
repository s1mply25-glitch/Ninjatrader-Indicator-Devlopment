"""Synthetic closed-bar formula checks for Artemis Squeeze Momentum v1.4.0.

Independent batch translation of the calculations by © a_jabbaroff, MPL 2.0
https://mozilla.org/MPL/2.0/ . No platform, rendering or MTF tests here.

python3 parity.py generate bars.csv
# Run the C# test driver for defaults and the alternate settings below.
python3 parity.py check bars.csv default.csv alternate.csv
"""
from collections import Counter
import csv
from math import copysign, floor, fsum, isfinite, nan, sqrt
from pathlib import Path
import random
from statistics import stdev
import sys


def generate(path):
    # Price gaps, changing trend, compression, expansion, and volume outages.
    rng = random.Random(9321)
    p = 1000
    with path.open("w", newline="") as handle:
        out = csv.writer(handle)
        out.writerow(("Open", "High", "Low", "Close", "Volume"))
        for i in range(4096):
            drift, noise = ((0, .16), (.8, 1), (0, 2.1), (-.8, 1),
                            (0, .4), (0, 1.7))[(i // 48) % 6]
            o = p + (rng.uniform(-7, 7) if i % 103 == 0 else 0)
            p = o + drift + rng.uniform(-noise, noise)
            h, l = max(o, p) + rng.random() * .65, min(o, p) - rng.random() * .65
            v = 0 if i % 533 < 26 else rng.randint(30, 2200)
            out.writerow((o, h, l, p, v))


def rolling(xs, n, op):
    return [nan] * (n - 1) + [op(xs[i - n:i]) for i in range(n, len(xs) + 1)]


def mean(xs):
    return fsum(xs) / len(xs)


def endpoint(xs):
    # Least-squares fit evaluated at the last sample, oldest sample at x=0.
    center = (len(xs) - 1) / 2
    offsets = [i - center for i in range(len(xs))]
    slope = fsum(x * y for x, y in zip(offsets, xs)) / fsum(x*x for x in offsets)
    return mean(xs) + center * slope


def wilder(xs, length):
    result = [nan] * len(xs)
    start = next(i for i, value in enumerate(xs) if isfinite(value))
    seed = start + length - 1
    result[seed] = mean(xs[start:seed + 1])
    for i in range(seed + 1, len(xs)):
        result[i] = result[i - 1] + (xs[i] - result[i - 1]) / length
    return result


def directional(hi, lo):
    return ([nan] + [a - b for a, b in zip(hi[1:], hi)],
            [nan] + [a - b for a, b in zip(lo, lo[1:])])


def dmi(hi, lo, tr):
    # Reference assumption for ta.dmi(14, 14). The first move needs a prior bar.
    up, down = directional(hi, lo)
    ranges = wilder([nan] + tr[1:], 14)

    def di(a, b):
        moves = [nan] + [x if x > max(0, y) else 0 for x, y in zip(a[1:], b[1:])]
        return [100 * x / r for x, r in zip(wilder(moves, 14), ranges)]

    plus, minus = di(up, down), di(down, up)
    dx = [100 * abs(a - b) / (a + b or 1) for a, b in zip(plus, minus)]
    return plus, minus, wilder(dx, 14)


def flux(bars, length, ha):
    high, low = [], []
    for o, h, l, c, _ in bars:
        if ha:
            ha_open = (ha_open + ha_close) / 2 if high else (o + c) / 2
            ha_close = (o + h + l + c) / 4
            h, l = max(h, ha_open, ha_close), min(l, ha_open, ha_close)
        high.append(h)
        low.append(l)
    up, down = (wilder([max(x, 0) for x in changes], length)
                for changes in directional(high, low))
    ratios = [0 if u + d < 1e-10 else (u - d) / (u + d) for u, d in zip(up, down)]
    return [100 * v for v in wilder(ratios, length // 2)]


def cross(series, i):
    if not i:
        return 0
    prev, now = series[i - 1:i + 1]
    return int(prev <= 0 < now) - int(prev >= 0 > now)


def divergence(anchors, hidden, side, price, signal, flux_value, min_price, filtered):
    key = (hidden, side)
    if key in anchors:
        p, m = anchors[key]
        swing = -side if hidden else side
        qualifies = (price - p) * swing < 0 < (signal - m) * swing
        passes = (abs(signal - m) >= 10 and abs(price - p) >= min_price
                  and flux_value * side > 0)
        if qualifies and (not filtered or passes):
            del anchors[key]
            return side
    anchors[key] = (price, signal)
    return 0


def reference(bars, alternate):
    # Alternate also swaps the tight and loose inputs. Sorting should undo it.
    n, sig_len, flux_len, look = (13, 5, 15, 5) if alternate else (20, 3, 30, 3)
    _, hi, lo, close, vol = zip(*bars)
    tr = [hi[0] - lo[0]] + [max(h, c) - min(l, c)
                             for h, l, c in zip(hi[1:], lo[1:], close)]
    atr = wilder(tr, n)
    deviation = rolling(close, n, stdev)
    vol_mean = rolling(vol, 20, mean)
    chan_hi, chan_lo = rolling(hi, n, max), rolling(lo, n, min)
    mid = rolling([(a + b) / 2 for a, b in zip(hi, lo)], n, mean)
    raw = [nan] * (n - 1)
    for i in range(n - 1, len(bars)):
        h, l, prev = chan_hi[i], chan_lo[i], close[i - 1]
        width = max(h, prev) - min(l, prev)
        center = (h + l + mid[i] * 2) / 4
        raw.append(100 * (close[i] - center) / (tr[i] if width < 1e-10 else width))
    momentum = rolling(raw, n, endpoint)
    signals = rolling(momentum, sig_len, mean)
    spreads = [a - b for a, b in zip(momentum, signals)]
    flows = flux(bars, flux_len, alternate)
    plus, minus, adx = dmi(hi, lo, tr)
    anchors, last_tier = {}, 0
    for i, (m, sig, f) in enumerate(zip(momentum, signals, flows)):
        mom_cross = cross(spreads, i)
        tier = sum(deviation[i] < atr[i] * k * sqrt(n / 20) for k in (.5, .75, 1))
        release = last_tier > 0 and not tier
        last_tier = tier
        slope = m - momentum[i - look] if release else nan
        pred = int(slope > 5) - int(slope < -5)
        over = f - copysign(25, f) if abs(f) > 25 else nan
        regime = (2 if plus[i] > minus[i] else -2) if adx[i] > 25 else int(adx[i] < 20)
        threshold = 40 + (10 * (abs(regime) == 2) - 10 * (regime == 1) if alternate else 0)
        volume_ok = vol[i] > 0 and vol_mean[i] > 0
        passes = alternate or not volume_ok or vol[i] > vol_mean[i]
        trade = mom_cross if passes and mom_cross * m < -threshold and mom_cross * f < 0 else 0
        bias = int(m > 0) - int(m < 0) if isfinite(f) else 0
        strength = (2 if m * f > 0 else 1) if bias else 0
        score = nan
        if isfinite(m) and isfinite(f):
            conf = 50 + bias * (40 if strength == 2 else 15)
            scores = [max(0, min(100, 50 + v / 2)) for v in (m, f)]
            score = floor(.30 * sum(scores) + .15 * (70 if m > sig else 30) + .25 * conf + .5)
        regular = hidden = 0
        if mom_cross:
            price = lo[i] if mom_cross > 0 else hi[i]
            j = max(0, i - 4*n + 1)
            min_price = .003 * (max(hi[j:i+1]) - min(lo[j:i+1]))
            args = (mom_cross, price, sig, f, min_price, alternate)
            if mom_cross * m < -25:
                regular = divergence(anchors, False, *args)
            hidden = divergence(anchors, True, *args)
        row = dict(Mom=m, Signal=sig, Flux=f, Overflow=over, ReleaseSlope=slope,
                   Score=score, Adx=adx[i], Plus=plus[i], Minus=minus[i], VolAvg=vol_mean[i],
                   MomValid=isfinite(m), SignalValid=isfinite(sig), FluxValid=isfinite(f),
                   OverflowValid=isfinite(over), ScoreValid=isfinite(score),
                   RegimeValid=isfinite(adx[i]), SqueezeValid=isfinite(atr[i]),
                   Released=release, SlopeValid=isfinite(slope), VolumeAvailable=volume_ok,
                   VolumePass=passes, Cross=mom_cross, MomZero=cross(momentum, i),
                   FluxZero=cross(flows, i), Trade=trade, Prediction=pred, Regular=regular,
                   Hidden=hidden, Threshold=threshold, Tier=tier, Bias=bias,
                   Strength=strength, Regime=regime)
        yield {k: v if isfinite(v) else 0 for k, v in row.items()}


def check(bars, path, alternate):
    with path.open(newline="", encoding="utf-8-sig") as handle:
        actual = list(csv.DictReader(handle))
    if len(actual) != len(bars):
        raise ValueError(f"{path}: expected {len(bars)} rows, received {len(actual)}")
    counts, problems, worst = Counter(), {}, 0
    for i, (row, got) in enumerate(zip(reference(bars, alternate), actual)):
        for name, expected in row.items():
            value = got[name].strip()
            observed = float({"True": "1", "False": "0"}.get(value, value))
            tolerance = 1e-8 + 1e-6 * abs(expected) if isinstance(expected, float) else 0
            diff = abs(observed - expected)
            worst = max(worst, diff)
            if not isfinite(observed) or diff > tolerance:
                problems.setdefault(name, f"bar {i} expected {expected}, observed {observed}")
                counts[name] += 1
    for name, first in problems.items():
        print(f"{name}: {counts[name]} failures, first at {first}")
    event_counts = {key: sum(float(r[key]) != 0 for r in actual)
                    for key in ("Trade", "Prediction", "Regular", "Hidden")}
    print(f"{path}: {len(bars)} bars, {len(row)} fields, {sum(counts.values())} failures, "
          f"max absolute error {worst:.3g}, nonzero events {event_counts}")
    return not problems


def main(args):
    if len(args) == 2 and args[0] == "generate":
        generate(Path(args[1]))
        return 0
    if len(args) == 4 and args[0] == "check":
        with Path(args[1]).open(newline="") as handle:
            reader = csv.reader(handle)
            next(reader)
            bars = [tuple(map(float, row)) for row in reader]
        runs = [check(bars, Path(args[2]), False), check(bars, Path(args[3]), True)]
        return 0 if all(runs) else 1
    raise SystemExit(__doc__)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
