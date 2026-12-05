"""Wing/chain articulation from the tabletop-s5-flyers samples (VIS-08).

usage: python -I -B analyze_flyers.py <tabletop-s5-flyers.json> [out.json]

Each tip is the farthest vertex with at least 0.99 of its skin weight on one
named bone (its remaining influences, at most 1%, are ignored), recorded every
Unity frame in three frames. Each frame removes rotation and translation only,
so values are world metres and include the view's scale: a view drawn twice as
large gives spans twice as large (the record's rootScale gives the scale), and
an animated bone scale would show as motion:
  root   - the unit root: body travel and turning removed, but body bob, lunge
           and limb motion all included;
  anchor - a body anchor bone (pelvis or chest): the appendage's motion
           relative to the body, i.e. its own articulation plus that of any
           joints between it and the anchor;
  own    - the tip's own skinning bone: zero unless the mesh itself deforms
           per frame (owned procedural geometry), by construction.
Per window and frame, tipSpans lists each tip's largest distance from its
window mean (in the order of the record's tip names), span is the largest of
them, and path is the mean tip path length per game second. Every sample must
carry every tip, non-null, in all three frames; a window with a missing field,
a short or null tip list, frame gaps or no samples is reported in its problems
and given no spans, never silently trimmed. captureMsPerSample is wall time per sample
inside the capture loop (sampling, mesh reads, shots and JPEG writes): capture
throughput, not game frame time.
"""
import json
import math
import statistics
import sys

FRAMES = (('root', 'tips'), ('anchor', 'tipsInAnchor'), ('own', 'tipsInOwnBone'))


def spans(samples, field, count, seconds):
    tracks = [[s[field][i] for s in samples] for i in range(count)]
    if any(p is None for track in tracks for p in track):
        return None
    per_tip, paths = [], []
    for track in tracks:
        mean = [statistics.fmean(p[k] for p in track) for k in range(3)]
        per_tip.append(round(max(math.dist(p, mean) for p in track), 3))
        paths.append(sum(math.dist(a, b) for a, b in zip(track, track[1:])) / seconds)
    return {'span': max(per_tip), 'path': round(statistics.fmean(paths), 3), 'tipSpans': per_tip}


def window(w, tip_names):
    samples = w['samples']
    count = len(tip_names)
    out = {'name': w['name'], 'frames': len(samples), 'clips': w.get('clips')}
    problems = []
    if not samples:
        out['problems'] = ['no samples']
        return out
    if count == 0:
        out['problems'] = ['no tips selected']
        return out
    missing = sorted({key for s in samples for key in ('frame', 't') if not isinstance(s.get(key), (int, float))})
    if missing:
        out['problems'] = ['samples without ' + ', '.join(missing)]
        return out
    for field in ('tips', 'tipsInAnchor', 'tipsInOwnBone'):
        malformed = sum(1 for s in samples if isinstance(s.get(field), list)
                        for p in s[field] if p is not None and (not isinstance(p, list) or len(p) != 3 or
                                                                 any(isinstance(c, bool) or not isinstance(c, (int, float)) or not math.isfinite(c) for c in p)))
        if malformed:
            out['problems'] = ['%s: %d tip positions are not three coordinates' % (field, malformed)]
            return out
    for field in ('tips', 'tipsInAnchor', 'tipsInOwnBone'):
        bad = sum(1 for s in samples if not isinstance(s.get(field), list) or len(s[field]) != count or any(p is None for p in s[field]))
        if bad:
            problems.append('%s: %d samples missing, short or with null tips (of %d)' % (field, bad, count))
    gaps = sum(1 for a, b in zip(samples, samples[1:]) if b['frame'] - a['frame'] != 1)
    if gaps:
        problems.append('%d frame gaps' % gaps)
    stalls = sum(1 for a, b in zip(samples, samples[1:]) if b['t'] <= a['t'])
    if stalls:
        problems.append('%d samples where the game clock did not advance' % stalls)
    out['problems'] = problems
    seconds = samples[-1]['t'] - samples[0]['t'] if len(samples) > 1 else 0.0
    out['gameSeconds'] = round(seconds, 3)
    # A stalled game clock gives no path rate (it would divide motion by ~0).
    if seconds < .05:
        problems.append('game clock advanced %.3f s over the window: no path rate' % seconds)
    if not problems:
        for label, field in FRAMES:
            out[label] = spans(samples, field, count, seconds)
    if w.get('wallSeconds'):
        out['captureMsPerSample'] = round(1000 * w['wallSeconds'] / max(1, len(samples)), 2)
    return out


def main():
    record = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    report = {}
    for key, value in record.items():
        if isinstance(value, dict) and 'windows' in value:
            names = value.get('tips') or []
            report[key] = {'tips': names, 'anchor': value.get('anchor'), 'rootScale': value.get('rootScale'),
                           'moveArrival': value.get('moveArrival'), 'returnArrival': value.get('returnArrival'),
                           'attackResult': value.get('attackResult'), 'attackClips': value.get('attackClips'),
                           'windows': [window(w, names) for w in value['windows']]}
    if len(sys.argv) > 2:
        open(sys.argv[2], 'w', newline='\n').write(json.dumps(report, indent=2) + '\n')
    for key, row in report.items():
        print('== %s  %d tips  anchor=%s  scale=%s' % (key, len(row['tips']), row['anchor'], row['rootScale']))
        for w in row['windows']:
            cells = '  '.join('%s %s/%s' % (label, (w.get(label) or {}).get('span'), (w.get(label) or {}).get('path')) for label, _ in FRAMES)
            print('   %-34s %s  %s' % (w['name'], cells, '; '.join(w['problems'])))


if __name__ == '__main__':
    main()
