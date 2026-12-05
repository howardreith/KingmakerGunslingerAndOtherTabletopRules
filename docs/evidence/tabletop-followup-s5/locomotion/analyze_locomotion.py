"""Offline analysis of the tabletop-s5-locomotion samples (VIS-07).

usage: python -I -B analyze_locomotion.py <tabletop-s5-locomotion.json> [out.json]

Every metric is computed from the raw per-frame world samples the review
phase recorded; nothing here re-runs the game.

Salamander (tail points, waist first):
  crossSlipPerMetre  - for tail points past the waist ramp (arc share >= 0.35),
                       the distance from each point to the previous frame's tail
                       polyline, summed over the window and divided by the
                       waist's travel. Sliding along the tail's own curve
                       (including straight on past either end of it) does not
                       count; sliding across it (skating) does.
  tipSwing           - planar travel of the tail tip during the window divided
                       by the waist's travel (a rigid coil swinging through a
                       turn shows a large value); null when the waist travels
                       0.2 m or less (tipTravel then gives the tip's metres).
  seamStretch        - range of |pelvis - tail point 0| over the window.
  maxJump            - largest single-frame displacement of any tail point, with
                       the sample index and tail point where it occurs.
Every creature:
  clearance          - lowest tracked body vertex above the floor under it
                       (own colliders ignored): min / median / max, frames
                       below -1 cm (penetration) and above +5 cm (floating).
  coilRigidity       - for the tracked coil vertices, their spread in the unit's
                       own frame over the window (near zero: carried rigidly).
"""
import json
import math
import statistics
import sys

ARC_SHARE = .35
REST = ((0, .29, 0), (-.45, .27, -.40), (-.78, .25, -.95), (-.50, .23, -1.52), (.15, .22, -1.60), (.72, .21, -1.27),
        (.82, .19, -.66), (.46, .17, -.30), (.20, .155, -.67), (.22, .14, -1.05), (.52, .13, -1.12))


def plan_arc():
    arc = [0.0]
    for a, b in zip(REST, REST[1:]):
        arc.append(arc[-1] + math.hypot(b[0] - a[0], b[2] - a[2]))
    return arc


def dist_to_polyline(p, line):
    # The end segments extend without limit: a point moving straight on past
    # the previous tip (or the waist) slides along the curve, not across it.
    best = float('inf')
    last = len(line) - 2
    for k, (a, b) in enumerate(zip(line, line[1:])):
        bx, bz = b[0] - a[0], b[2] - a[2]
        length = bx * bx + bz * bz
        u = 0 if length < 1e-12 else ((p[0] - a[0]) * bx + (p[2] - a[2]) * bz) / length
        u = max(0 if k > 0 else -1e9, min(1 if k < last else 1e9, u))
        best = min(best, math.hypot(p[0] - (a[0] + bx * u), p[2] - (a[2] + bz * u)))
    return best


def planar(a, b):
    return math.hypot(a[0] - b[0], a[2] - b[2])


def window_metrics(window):
    samples = window['samples']
    out = {'name': window['name'], 'frames': len(samples), 'shots': window.get('shots'), 'clips': window.get('clips')}
    travel = sum(planar(a['root'], b['root']) for a, b in zip(samples, samples[1:]) if planar(a['root'], b['root']) < 1.5)
    out['rootTravel'] = round(travel, 3)
    tails = [s.get('tail') for s in samples]
    if all(tails) and samples:
        # Tail metrics are per metre of the waist's (tail point 0's) travel.
        waist = sum(planar(a[0], b[0]) for a, b in zip(tails, tails[1:]) if planar(a[0], b[0]) < 1.5)
        out['waistTravel'] = round(waist, 3)
        arc = plan_arc()
        share = [x / arc[-1] for x in arc]
        cross = 0.0
        jump, jump_at, jump_point = 0.0, None, None
        for k, (prev, cur) in enumerate(zip(tails, tails[1:]), start=1):
            for i, point in enumerate(cur):
                step = math.dist(point, prev[i])
                if step > jump:
                    jump, jump_at, jump_point = step, k, i
                if share[i] >= ARC_SHARE:
                    cross += dist_to_polyline(point, prev)
        out['crossSlip'] = round(cross, 4)
        out['crossSlipPerMetre'] = round(cross / waist, 4) if waist > .2 else None
        tip = sum(planar(a[-1], b[-1]) for a, b in zip(tails, tails[1:]))
        out['tipTravel'] = round(tip, 3)
        out['tipSwing'] = round(tip / waist, 3) if waist > .2 else None
        out['maxJump'] = round(jump, 4)
        out['maxJumpSample'] = jump_at
        out['maxJumpPoint'] = jump_point
        seams = [math.dist(s['pelvis'], s['tail'][0]) for s in samples if s.get('pelvis')]
        if seams:
            out['seamStretch'] = round(max(seams) - min(seams), 4)
    clear = [s['lowestClearance'] for s in samples if s.get('lowestClearance') is not None]
    if clear:
        out['clearance'] = {'min': round(min(clear), 4), 'median': round(statistics.median(clear), 4), 'max': round(max(clear), 4),
                            'penetrating': sum(c < -.01 for c in clear), 'floating': sum(c > .05 for c in clear)}
    coils = [s.get('coil') for s in samples]
    if all(coils) and samples:
        # Coil vertices expressed relative to the root and yaw (unit frame).
        local = []
        for s in samples:
            yaw = math.radians(s['yaw'])
            c, n = math.cos(yaw), math.sin(yaw)
            rx, ry, rz = s['root']
            local.append([((p[0] - rx) * c - (p[2] - rz) * n, p[1] - ry, (p[0] - rx) * n + (p[2] - rz) * c) for p in s['coil']])
        spread = max(max(math.dist(frame[i], local[0][i]) for frame in local) for i in range(len(local[0])))
        out['coilRigidity'] = round(spread, 4)
        if travel > .2:
            slide = sum(planar(a, b) for prev, cur in zip(coils, coils[1:]) for a, b in zip(prev, cur)) / len(coils[0])
            out['coilSlidePerMetre'] = round(slide / travel, 3)
    return out


def main():
    data = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    result = {'phase': data.get('phase'), 'runId': data.get('runId'), 'creatures': {}}
    for key in ('salamander', 'viper', 'constrictor-snake'):
        row = data.get(key)
        if not row:
            continue
        creature = {'unit': row.get('unit'), 'attachment': row.get('attachment'), 'gait': row.get('gait'),
                    'mechanicsBefore': row.get('mechanicsBefore'), 'mechanicsAfter': row.get('mechanicsAfter'), 'states': {}}
        for state in ('before', 'after', 'current'):
            if state in row:
                motion = row[state]
                creature['states'][state] = {
                    'moveTravel': motion.get('moveTravel'), 'moveArrival': motion.get('moveArrival'), 'turnDegrees': motion.get('turnDegrees'),
                    'returnTravel': motion.get('returnTravel'), 'returnArrival': motion.get('returnArrival'), 'startFacing': motion.get('startFacing'),
                    'attackActed': motion.get('attackActed'), 'attackResult': motion.get('attackResult'), 'attackClips': motion.get('attackClips'),
                    'slapsBlended': motion.get('slapsBlended'), 'slapsCompleted': motion.get('slapsCompleted'),
                    'dead': (motion.get('death') or {}).get('dead'),
                    'windows': [window_metrics(w) for w in motion['windows']]}
        result['creatures'][key] = creature
    text = json.dumps(result, indent=2)
    if len(sys.argv) > 2:
        open(sys.argv[2], 'w', encoding='utf-8', newline='\n').write(text + '\n')
    print(text)


if __name__ == '__main__':
    main()
