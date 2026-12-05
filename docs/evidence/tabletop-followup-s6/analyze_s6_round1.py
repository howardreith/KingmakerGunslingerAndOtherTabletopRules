"""Tabletop follow-up Sprint 6 (VER-03) offline analysis of the guarded harness results.

Usage:
  python analyze_s6.py extract <run-dir> <out.json>      one session's probe results, by launch
  python analyze_s6.py thresholds <cost-b.json> <out.json>   pre-registered thresholds from the baseline
  python analyze_s6.py judge <thresholds.json> <cost-b.json> <cost-c.json> <cost-b2.json> <out.json>

The rules are the ones pre-registered in docs/TABLETOP-S6-QUALIFICATION.md section 4.
"""
import json
import os
import statistics
import sys

TIMING = [
    ('movingMedianMs', lambda r: r['movingFrameMs']['median'], 0.1),
    ('movingP95Ms', lambda r: r['movingFrameMs']['p95'], 0.1),
    ('idleMedianMs', lambda r: r['idleFrameMs']['median'], 0.1),
    ('firstMotionMedianMs', lambda r: r['firstMotionMs']['median'], 5.0),
    ('firstMotionMedianFrames', lambda r: r['firstMotionFrames']['median'], 1.0),
]
COUNTED = ['GameObject', 'Mesh', 'Material', 'Texture2D', 'AnimationClip']


def load(path):
    with open(path, 'rb') as handle:
        return json.loads(handle.read().decode('utf-8-sig'))


def write(path, value):
    with open(path, 'wb') as handle:
        handle.write((json.dumps(value, indent=2, sort_keys=True) + '\n').encode())


def probes(result):
    """Every probe record (a dict with a 'mode' and a 'termination') in one harness-result.json."""
    found = {}
    for key, value in result.items():
        if isinstance(value, dict) and 'mode' in value and 'termination' in value:
            found[key] = value
    return found


def extract(run_dir, out):
    launches = []
    for root, _, files in os.walk(run_dir):
        if 'harness-result.json' in files:
            path = os.path.join(root, 'harness-result.json')
            launches.append({'path': os.path.relpath(path, run_dir).replace('\\', '/'), 'probes': probes(load(path))})
    launches.sort(key=lambda item: item['path'])
    write(out, {'runDir': os.path.basename(os.path.normpath(run_dir)), 'launches': launches})


def per_launch(extracted):
    """Per launch: timing metrics (mean of the three repeats) and accumulation growth."""
    rows = []
    for launch in extracted['launches']:
        route = next((p for p in launch['probes'].values() if p['mode'] == 'route'), None)
        cycles = next((p for p in launch['probes'].values() if p['mode'] == 'cycles'), None)
        if route is None or cycles is None:
            continue
        row = {'path': launch['path'], 'routePassed': route['termination']['passed'], 'cyclesPassed': cycles['termination']['passed']}
        for name, read, _ in TIMING:
            row[name] = statistics.mean(read(r) for r in route['repeats'])
        census = [c['census'] for c in cycles['cycles']]
        before = cycles['censusBefore']
        row['ownedAfterDespawn'] = [sum(c['salamanderOwned'].values()) for c in census]
        units = [c['units'] for c in census]
        # Amended before the candidate ran (section 4): the pre-cycle count included the route's destroyed units the
        # engine had not yet removed, so the exact rule is no cycle leaving a surviving unit, plus the final count.
        row['unitsNonIncreasing'] = all(units[k] <= units[k - 1] for k in range(1, len(units)))
        row['unitsFinal'] = units[-1]
        row['unitsBefore'] = before['units']
        row['growth'] = {t: census[9]['byType'].get(t, 0) - census[1]['byType'].get(t, 0) for t in COUNTED}
        row['managedGrowth'] = census[9]['managedBytes'] - census[1]['managedBytes']
        row['fps'] = 1000.0 / row['movingMedianMs'] if row['movingMedianMs'] else None
        rows.append(row)
    return rows


def thresholds(cost_b, out):
    rows = per_launch(load(cost_b))
    if len(rows) != 3:
        raise SystemExit('the baseline needs three complete launches, found %d' % len(rows))
    result = {'baselineLaunches': rows, 'timing': {}, 'growth': {}, 'stable': True}
    for name, _, floor in TIMING:
        values = [r[name] for r in rows]
        spread = max(values) - min(values)
        mean = statistics.mean(values)
        stable = mean == 0 or spread / mean <= 0.15
        result['stable'] = result['stable'] and stable
        result['timing'][name] = {'baselineMean': mean, 'range': spread, 'relativeRange': spread / mean if mean else 0,
                                  'stable': stable, 'delta': max(2 * spread, floor), 'limit': mean + max(2 * spread, floor)}
    for kind in COUNTED + ['managed']:
        values = [r['managedGrowth'] if kind == 'managed' else r['growth'][kind] for r in rows]
        floor = 1048576 if kind == 'managed' else 10
        # Amended before the candidate ran: a baseline that shrinks does not oblige the candidate to shrink.
        result['growth'][kind] = {'baselineGrowth': values, 'limit': max(max(values), 0) + max(2 * (max(values) - min(values)), floor)}
    write(out, result)


def judge(threshold_path, cost_b, cost_c, cost_b2, out):
    limits = load(threshold_path)
    sets = {'B': per_launch(load(cost_b)), 'C': per_launch(load(cost_c)), 'B2': per_launch(load(cost_b2))}
    verdict = {'launches': sets, 'timing': {}, 'growth': {}, 'exact': {}, 'pass': True, 'conclusive': True}
    for name, _, _ in TIMING:
        rule = limits['timing'][name]
        c = statistics.mean(r[name] for r in sets['C'])
        b2 = statistics.mean(r[name] for r in sets['B2'])
        ok = c <= rule['limit']
        drift = abs(b2 - rule['baselineMean']) <= rule['delta']
        verdict['timing'][name] = {'baseline': rule['baselineMean'], 'candidate': c, 'baselineRepeat': b2, 'limit': rule['limit'],
                                   'pass': ok, 'driftWithinDelta': drift}
        verdict['pass'] = verdict['pass'] and ok
        verdict['conclusive'] = verdict['conclusive'] and drift
    for kind, rule in limits['growth'].items():
        values = [r['managedGrowth'] if kind == 'managed' else r['growth'][kind] for r in sets['C']]
        ok = max(values) <= rule['limit']
        verdict['growth'][kind] = {'candidateGrowth': values, 'limit': rule['limit'], 'pass': ok}
        verdict['pass'] = verdict['pass'] and ok
    for label, rows in sets.items():
        owned = all(all(v == 0 for v in r['ownedAfterDespawn']) for r in rows)
        units = all(r['unitsNonIncreasing'] for r in rows) and all(r['unitsFinal'] == sets['B'][0]['unitsFinal'] for r in rows)
        procedural = all(r['routePassed'] and r['cyclesPassed'] for r in rows)
        verdict['exact'][label] = {'ownedZeroAfterEveryDespawn': owned, 'noSurvivingUnitsAndBaselineFinalCount': units, 'proceduresPassed': procedural}
        verdict['pass'] = verdict['pass'] and owned and units and procedural
    write(out, verdict)


if __name__ == '__main__':
    command = sys.argv[1]
    if command == 'extract':
        extract(sys.argv[2], sys.argv[3])
    elif command == 'thresholds':
        thresholds(sys.argv[2], sys.argv[3])
    elif command == 'judge':
        judge(*sys.argv[2:7])
    else:
        raise SystemExit(__doc__)
