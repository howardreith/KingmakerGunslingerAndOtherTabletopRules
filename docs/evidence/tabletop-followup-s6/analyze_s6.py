"""Tabletop follow-up Sprint 6 (VER-03) offline analysis of the guarded harness results, second round.

Usage:
  python analyze_s6.py extract <run-dir> <out.json>                        one session's probe results, by launch
  python analyze_s6.py thresholds <out.json> <cost-b.json> [<cost-b-extra.json>]
                                                                          thresholds from the baseline (pooled if two)
  python analyze_s6.py judge <thresholds.json> <cost-b.json> <cost-c.json> <cost-b2.json> <out.json>

The rules are the ones registered in docs/TABLETOP-S6-QUALIFICATION.md sections 4 and 7. The judge emits one outcome:
  invalid       the evidence is incomplete or unmatched (launch, repeat, leg or cycle counts; display settings;
                unstable or unpooled thresholds); nothing is judged
  fail          an exact per-cycle rule failed on any set, or the candidate exceeded a limit with drift within delta
  inconclusive  the baseline repeat drifted beyond delta on a timing metric; the comparison is repeated, not judged
  pass          everything above holds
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
LAUNCHES, REPEATS, LEGS, CYCLES = 3, 3, 2, 10
DISPLAY = ('screen', 'fullScreen', 'quality')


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


def display_of(route):
    start, end = route.get('displayAtStart') or {}, route.get('displayAtEnd') or {}
    a, b = tuple(start.get(k) for k in DISPLAY), tuple(end.get(k) for k in DISPLAY)
    return a if a == b and None not in a else None


def per_launch(extracted):
    """Per launch: structural checks, timing metrics (mean of the repeats), exact per-cycle rules and growth."""
    rows = []
    for launch in extracted['launches']:
        route = next((p for p in launch['probes'].values() if p['mode'] == 'route'), None)
        cycles = next((p for p in launch['probes'].values() if p['mode'] == 'cycles'), None)
        row = {'path': launch['path'], 'complete': route is not None and cycles is not None, 'problems': []}
        rows.append(row)
        if not row['complete']:
            row['problems'].append('a route or cycles record is missing')
            continue
        row['routePassed'] = route['termination']['passed'] and not route.get('problems')
        row['cyclesPassed'] = cycles['termination']['passed'] and not cycles.get('problems')
        row['display'] = display_of(route)
        if row['display'] is None:
            row['problems'].append('display settings missing or changed within the launch')
        repeats = route.get('repeats') or []
        if len(repeats) != REPEATS or any(len(r.get('legs') or []) != LEGS for r in repeats):
            row['problems'].append('expected %d repeats of %d legs' % (REPEATS, LEGS))
        cycle_rows = cycles.get('cycles') or []
        if len(cycle_rows) != CYCLES or any('census' not in c or 'identity' not in c for c in cycle_rows):
            row['problems'].append('expected %d complete cycles' % CYCLES)
        if row['problems']:
            continue
        for name, read, _ in TIMING:
            row[name] = statistics.mean(read(r) for r in repeats)
        census = [c['census'] for c in cycle_rows]
        row['ownedNamesAfterDespawn'] = [sum(c['salamanderOwned'].values()) for c in census]
        row['survivingObjects'] = [c['identity']['survivingObjects'] for c in cycle_rows]
        row['survivingUnits'] = [c['identity']['survivingUnits'] for c in cycle_rows]
        row['minimumLifetimeAtMove'] = min(min(v for v in c['lifetimes']) for c in cycle_rows)
        row['units'] = [c['units'] for c in census]
        row['growth'] = {t: census[9]['byType'].get(t, 0) - census[1]['byType'].get(t, 0) for t in COUNTED}
        row['managedGrowth'] = census[9]['managedBytes'] - census[1]['managedBytes']
        row['fps'] = 1000.0 / row['movingMedianMs'] if row['movingMedianMs'] else None
        row['trailFoldsAtRouteEnd'] = route.get('trailFoldsAtEnd')
        row['exact'] = (row['routePassed'] and row['cyclesPassed'] and all(v == 0 for v in row['ownedNamesAfterDespawn'])
                        and all(v == 0 for v in row['survivingObjects']) and all(v == 0 for v in row['survivingUnits']))
    return rows


def structural(rows, label):
    issues = ['%s %s: %s' % (label, r['path'], p) for r in rows for p in r['problems']]
    if len(rows) != LAUNCHES:
        issues.append('%s: expected %d launches, found %d' % (label, LAUNCHES, len(rows)))
    return issues


def thresholds(out, *baselines):
    sets = [per_launch(load(path)) for path in baselines]
    issues = [i for k, rows in enumerate(sets) for i in structural(rows, 'baseline%d' % (k + 1))]
    rows = [r for s in sets for r in s]
    displays = {r.get('display') and tuple(r['display']) for r in rows}
    if len(displays) != 1:
        issues.append('baseline launches ran under different display settings: %s' % sorted(map(str, displays)))
    result = {'baselineFiles': [os.path.basename(p) for p in baselines], 'baselineLaunches': rows, 'issues': issues,
              'pooled': len(sets) > 1, 'timing': {}, 'growth': {}}
    if issues:
        result['usable'] = False
        write(out, result)
        return
    result['display'] = list(rows[0]['display'])
    stable = True
    for name, _, floor in TIMING:
        values = [r[name] for r in rows]
        spread = max(values) - min(values)
        mean = statistics.mean(values)
        ok = mean == 0 or spread / mean <= 0.15
        stable = stable and ok
        result['timing'][name] = {'baselineMean': mean, 'range': spread, 'relativeRange': spread / mean if mean else 0,
                                  'stable': ok, 'delta': max(2 * spread, floor), 'limit': mean + max(2 * spread, floor)}
    for kind in COUNTED + ['managed']:
        values = [r['managedGrowth'] if kind == 'managed' else r['growth'][kind] for r in rows]
        floor = 1048576 if kind == 'managed' else 10
        # A baseline that shrinks does not oblige the candidate to shrink (first-round amendment, retained).
        result['growth'][kind] = {'baselineGrowth': values, 'limit': max(max(values), 0) + max(2 * (max(values) - min(values)), floor)}
    result['stable'] = stable
    # Section 4: an unstable single baseline is pooled with one more baseline session before thresholds are set.
    result['usable'] = stable or len(sets) > 1
    write(out, result)


def judge(threshold_path, cost_b, cost_c, cost_b2, out):
    limits = load(threshold_path)
    sets = {'B': per_launch(load(cost_b)), 'C': per_launch(load(cost_c)), 'B2': per_launch(load(cost_b2))}
    verdict = {'launches': sets, 'timing': {}, 'growth': {}, 'exact': {}, 'issues': []}
    issues = verdict['issues']
    if not limits.get('usable'):
        issues.append('the thresholds are not usable (incomplete, unmatched or unstable without pooling)')
    for label, rows in sets.items():
        issues.extend(structural(rows, label))
    displays = {tuple(r['display']) for rows in sets.values() for r in rows if r.get('display')}
    if limits.get('display'):
        displays.add(tuple(limits['display']))
    if len(displays) != 1:
        issues.append('the sets ran under different display settings: %s' % sorted(map(str, displays)))
    if issues:
        verdict['outcome'] = 'invalid'
        write(out, verdict)
        return
    exact_ok = True
    for label, rows in sets.items():
        ok = all(r['exact'] for r in rows)
        verdict['exact'][label] = {'allExactRulesHeld': ok, 'minimumLifetimeAtMove': min(r['minimumLifetimeAtMove'] for r in rows)}
        exact_ok = exact_ok and ok
    limits_ok, drift_ok = True, True
    for name, _, _ in TIMING:
        rule = limits['timing'][name]
        c = statistics.mean(r[name] for r in sets['C'])
        b2 = statistics.mean(r[name] for r in sets['B2'])
        ok = c <= rule['limit']
        drift = abs(b2 - rule['baselineMean']) <= rule['delta']
        verdict['timing'][name] = {'baseline': rule['baselineMean'], 'candidate': c, 'baselineRepeat': b2, 'limit': rule['limit'],
                                   'delta': rule['delta'], 'pass': ok, 'driftWithinDelta': drift}
        limits_ok = limits_ok and ok
        drift_ok = drift_ok and drift
    for kind, rule in limits['growth'].items():
        values = [r['managedGrowth'] if kind == 'managed' else r['growth'][kind] for r in sets['C']]
        ok = max(values) <= rule['limit']
        verdict['growth'][kind] = {'candidateGrowth': values, 'limit': rule['limit'], 'pass': ok}
        limits_ok = limits_ok and ok
    if not exact_ok:
        verdict['outcome'] = 'fail'
    elif not drift_ok:
        verdict['outcome'] = 'inconclusive'
    else:
        verdict['outcome'] = 'pass' if limits_ok else 'fail'
    write(out, verdict)


if __name__ == '__main__':
    command = sys.argv[1] if len(sys.argv) > 1 else ''
    if command == 'extract' and len(sys.argv) == 4:
        extract(sys.argv[2], sys.argv[3])
    elif command == 'thresholds' and len(sys.argv) in (4, 5):
        thresholds(sys.argv[2], *sys.argv[3:])
    elif command == 'judge' and len(sys.argv) == 7:
        judge(*sys.argv[2:7])
    else:
        raise SystemExit(__doc__)
