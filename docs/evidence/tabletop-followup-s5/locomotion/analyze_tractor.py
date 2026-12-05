"""Tractor (follow-the-leader) and floor-contact metrics for the Salamander tail.

usage: python -I -B analyze_tractor.py <tabletop-s5-locomotion.json> [out.json]

pathDeviation  - for each tail bone past the waist ramp (index >= FIRST), its
                 planar distance to the trajectory the bone ahead of it traced
                 earlier in the same window (every Unity frame, dense). A tail
                 that follows its own path scores near zero; a body-frame wave
                 swinging across the path scores high. Frames before the bone
                 ahead has travelled one bone spacing are skipped (no history).
                 Reported as median / p90 / max metres over all bones and frames.
                 The match is monotone in (segment, position along it): each
                 frame searches the leader's history only from the previous
                 frame's matched point onwards.
lagRatio       - how far back along the leader's path the matched point lies, in units of
                 the bone spacing (a follower on the path lags by about one
                 spacing, times the serpentine's path-length factor; a frozen
                 follower's lag grows without bound): median / p10 / p90.
travelRatio    - per bone, the follower's planar travel over the counted frames
                 divided by the leader's over the same frames (about 1 for a tail
                 that follows; 0 for a frozen one): min / median over bones.
fold           - every window: the worst plan chord between consecutive tail points
                 divided by its authored plan length (segment compression), the
                 largest single-frame plan move of any tail point, and the
                 largest such move per 10 cm of the waist's travel in that frame
                 (frames where the waist moved under 5 mm are left out of the
                 per-10 cm figure). The straight-reversal window is the case.
heightSpread   - per bone, max - min of (bone height - floor height under it)
                 over the window: a coil that follows the terrain keeps this
                 near zero (the bone runs at a constant height above the floor).
"""
import json
import math
import statistics
import sys

FIRST = 4
REST = ((0, .29, 0), (-.45, .27, -.40), (-.78, .25, -.95), (-.50, .23, -1.52), (.15, .22, -1.60), (.72, .21, -1.27),
        (.82, .19, -.66), (.46, .17, -.30), (.20, .155, -.67), (.22, .14, -1.05), (.52, .13, -1.12))
SEGMENTS = [math.hypot(b[0] - a[0], b[2] - a[2]) for a, b in zip(REST, REST[1:])]


def seg_dist(p, a, b, u_min=0.0):
    """Planar distance from p to segment a-b and the matched parameter u (>= u_min)."""
    bx, bz = b[0] - a[0], b[2] - a[2]
    length = bx * bx + bz * bz
    u = 0 if length < 1e-12 else ((p[0] - a[0]) * bx + (p[2] - a[2]) * bz) / length
    u = max(u_min, min(1, max(0, u)))
    return math.hypot(p[0] - (a[0] + bx * u), p[2] - (a[2] + bz * u)), u


def window(w):
    samples = [s for s in w['samples'] if s.get('tail') and s.get('tailFloor')]
    if len(samples) < 3:
        return None
    n = len(samples[0]['tail'])
    spacing = [math.hypot(samples[0]['tail'][i][0] - samples[0]['tail'][i - 1][0], samples[0]['tail'][i][2] - samples[0]['tail'][i - 1][2]) for i in range(1, n)]
    devs, lags, ratios = [], [], []
    for i in range(FIRST, n):
        lead = [s['tail'][i - 1] for s in samples]
        follow = [s['tail'][i] for s in samples]
        path = [0.0]
        for t in range(1, len(samples)):
            path.append(path[-1] + math.hypot(lead[t][0] - lead[t - 1][0], lead[t][2] - lead[t - 1][2]))
        matched, matched_u, lead_moved, follow_moved = 0, 0.0, 0.0, 0.0
        for t in range(1, len(samples)):
            if path[t] < spacing[i - 1]:
                continue
            if t - 1 <= matched:
                # No segment of the leader's earlier history yet: skipped entirely
                # (deviation, lag and travel ratio alike).
                continue
            lead_moved += path[t] - path[t - 1]
            follow_moved += math.hypot(follow[t][0] - follow[t - 1][0], follow[t][2] - follow[t - 1][2])
            p = follow[t]
            # Monotone in (segment, parameter): never back along the leader's history.
            best = None
            # The leader's current endpoint is excluded: a follower beside where
            # the leader is now has not reached it along the path.
            for k in range(matched, t - 1):
                dist, u = seg_dist(p, lead[k], lead[k + 1], matched_u if k == matched else 0.0)
                if best is None or dist < best[0]:
                    best = (dist, k, u)
            dist, matched, matched_u = best
            devs.append(dist)
            if spacing[i - 1] > 1e-6:
                # Lag from the matched point itself, not its segment's start.
                at = path[matched] + matched_u * (path[matched + 1] - path[matched])
                lags.append((path[t] - at) / spacing[i - 1])
        if lead_moved > .2:
            ratios.append(follow_moved / lead_moved)
    worst, jump, jump10 = 9e9, 0.0, 0.0
    for t, s in enumerate(samples):
        tail = s['tail']
        for i in range(1, n):
            worst = min(worst, math.hypot(tail[i][0] - tail[i - 1][0], tail[i][2] - tail[i - 1][2]) / SEGMENTS[i - 1])
        if t:
            prev = samples[t - 1]['tail']
            move = max(math.hypot(tail[i][0] - prev[i][0], tail[i][2] - prev[i][2]) for i in range(n))
            waist = math.hypot(tail[0][0] - prev[0][0], tail[0][2] - prev[0][2])
            jump = max(jump, move)
            if waist >= .005:
                jump10 = max(jump10, move * .1 / waist)
    heights = [[s['tail'][i][1] - s['tailFloor'][i] for s in samples] for i in range(n)]
    out = {'name': w['name'], 'frames': len(samples),
           'fold': {'worstSegment': round(worst, 3), 'largestPointMove': round(jump, 3), 'largestMovePer10cm': round(jump10, 3)}}
    if devs:
        devs.sort()
        out['pathDeviation'] = {'median': round(statistics.median(devs), 4), 'p90': round(devs[int(.9 * (len(devs) - 1))], 4),
                                'max': round(devs[-1], 4), 'n': len(devs)}
    if lags:
        lags.sort()
        out['lagRatio'] = {'median': round(statistics.median(lags), 3), 'p10': round(lags[len(lags) // 10], 3),
                           'p90': round(lags[int(.9 * (len(lags) - 1))], 3)}
    if ratios:
        out['travelRatio'] = {'min': round(min(ratios), 3), 'median': round(statistics.median(ratios), 3)}
    spread = [max(h) - min(h) for h in heights]
    out['heightSpread'] = {'max': round(max(spread), 4), 'median': round(statistics.median(spread), 4)}
    out['heightAboveFloor'] = {'min': round(min(min(h) for h in heights), 4), 'max': round(max(max(h) for h in heights), 4)}
    return out


def main():
    record = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    report = {}
    for state in ('before', 'after'):
        motion = record['salamander'].get(state)
        if motion:
            report[state] = [r for r in (window(w) for w in motion['windows']) if r]
    text = json.dumps(report, indent=2)
    if len(sys.argv) > 2:
        open(sys.argv[2], 'w', newline='\n').write(text)
    for state, rows in report.items():
        for r in rows:
            print(state, r['name'], r.get('pathDeviation'), r.get('lagRatio'), r.get('travelRatio'), r['heightSpread'], r['fold'])


if __name__ == '__main__':
    main()
