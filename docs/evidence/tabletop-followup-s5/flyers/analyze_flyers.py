"""Wing/chain articulation from the tabletop-s5-flyers samples (VIS-08).

usage: python -I -B analyze_flyers.py <tabletop-s5-flyers.json> [out.json]

Tips are recorded in the unit's own frame every Unity frame, so body travel
and turning are already removed. Per window and tip:
  span   - largest distance of the tip from its window mean (metres): how far
           the wing/chain tip moves relative to the body.
  path   - total distance the tip travels in the unit frame per second.
Per window we report the max span and mean path over the tips, plus the
frame-time median (wallSeconds / samples) for the regression comparison.
"""
import json
import math
import statistics
import sys


def window(w):
    samples = w['samples']
    tips = list(zip(*[s['tips'] for s in samples])) if samples and samples[0].get('tips') else []
    spans, paths = [], []
    seconds = max(1e-6, samples[-1]['t'] - samples[0]['t']) if len(samples) > 1 else 1e-6
    for track in tips:
        mean = [statistics.fmean(p[i] for p in track) for i in range(3)]
        spans.append(max(math.dist(p, mean) for p in track))
        paths.append(sum(math.dist(a, b) for a, b in zip(track, track[1:])) / seconds)
    return {'name': w['name'], 'frames': len(samples), 'gameSeconds': round(seconds, 3),
            'maxTipSpan': round(max(spans), 3) if spans else None,
            'meanTipPathPerSecond': round(statistics.fmean(paths), 3) if paths else None,
            'msPerFrame': round(1000 * w['wallSeconds'] / max(1, len(samples)), 2) if w.get('wallSeconds') else None,
            'clips': w.get('clips')}


def main():
    record = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    report = {}
    for key, value in record.items():
        if isinstance(value, dict) and 'windows' in value:
            report[key] = {'tips': value.get('tips'), 'windows': [window(w) for w in value['windows']]}
    if len(sys.argv) > 2:
        open(sys.argv[2], 'w', newline='\n').write(json.dumps(report, indent=2))
    for key, row in report.items():
        print('==', key, len(row['tips'] or []), 'tips')
        for w in row['windows']:
            print('   %-34s span %6s m  path %6s m/s  %5s ms/frame' % (w['name'], w['maxTipSpan'], w['meanTipPathPerSecond'], w['msPerFrame']))


if __name__ == '__main__':
    main()
