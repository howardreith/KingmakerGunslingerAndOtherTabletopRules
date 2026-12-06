"""Tabletop follow-up Sprint 6 (VER-03) offline analysis of the guarded harness results, second round.

Usage:
  python analyze_s6.py extract <run-dir> <out.json>                        one session's probe results, by launch
  python analyze_s6.py thresholds <out.json> <cost-b.json> [<cost-b-extra.json>]
                                                                          thresholds from the baseline (pooled if two)
  python analyze_s6.py judge <thresholds.json> <cost-b.json> <cost-c.json> <cost-b2.json> <out.json>

The rules are the ones registered in docs/TABLETOP-S6-QUALIFICATION.md sections 4 and 7. The judge emits one outcome:
  invalid       the evidence is incomplete or unmatched (launch, repeat, leg or cycle counts; missing samples; display
                and camera settings; thresholds not bound to this baseline; a launch reused across sets; unstable or unpooled
                thresholds); nothing is judged
  baseline-failure  a probe recorded a failure on B or B2 (none on C); diagnosed, never rerun as incomplete evidence
  fail          a probe recorded a failure on C, an exact per-cycle rule failed on any set, or the candidate exceeded a
                limit with drift within delta
  inconclusive  the baseline repeat drifted beyond delta on a timing metric; the comparison is repeated, not judged
  pass          everything above holds
"""
import json
import math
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
DISPLAY = ('screen', 'fullScreen', 'quality', 'cameraFov', 'cameraPosition', 'cameraEuler')
# Frame caps the probe lifts for measurement (final-review hardening): both endpoints must record exactly the lifted
# values, vSync off and no target frame rate, so every launch and the threshold baseline ran uncapped.
CAPS = ('vSyncCount', 'targetFrameRate')
LIFTED_CAPS = (0, -1)
# The probe's MinimumLifetimeAtMove (TabletopS6Probes.cs) and its cycle group size.
MINIMUM_LIFETIME_AT_MOVE, CYCLE_GROUP = 17.0, 3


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
            result = load(path)
            launches.append({'path': os.path.relpath(path, run_dir).replace('\\', '/'), 'runId': result.get('runId'), 'probes': probes(result)})
    launches.sort(key=lambda item: item['path'])
    write(out, {'runDir': os.path.basename(os.path.normpath(run_dir)), 'launches': launches})


def canon(values):
    """A hashable display tuple: list-valued entries (camera position and angles) become tuples."""
    return tuple(tuple(v) if isinstance(v, list) else v for v in values)


def number(v):
    if isinstance(v, bool):
        return False
    if isinstance(v, int):
        return True
    return isinstance(v, float) and math.isfinite(v)


def well_formed(d):
    """A display record with every field of the expected type: camera position and angles are three numbers each."""
    return (isinstance(d, dict) and isinstance(d.get('screen'), str) and isinstance(d.get('fullScreen'), bool)
            and isinstance(d.get('quality'), int) and not isinstance(d.get('quality'), bool) and number(d.get('cameraFov'))
            and all(isinstance(d.get(k), list) and len(d[k]) == 3 and all(number(x) for x in d[k]) for k in ('cameraPosition', 'cameraEuler')))


def display_of(route):
    start, end = route.get('displayAtStart'), route.get('displayAtEnd')
    if not well_formed(start) or not well_formed(end):
        return None
    a, b = canon(start.get(k) for k in DISPLAY), canon(end.get(k) for k in DISPLAY)
    return a if a == b else None


def caps_of(route):
    """The frame caps (vSyncCount, targetFrameRate) as a tuple of ints, equal at the route's start and end; else None."""
    start, end = route.get('displayAtStart'), route.get('displayAtEnd')
    if not isinstance(start, dict) or not isinstance(end, dict):
        return None
    values = [start.get(k) for k in CAPS] + [end.get(k) for k in CAPS]
    if not all(isinstance(v, int) and not isinstance(v, bool) for v in values):
        return None
    a, b = tuple(values[:2]), tuple(values[2:])
    return a if a == b == LIFTED_CAPS else None


def workload_met(cycle_rows):
    """Every cycle recorded exactly CYCLE_GROUP finite lifetimes, each at least the probe's floor, when moved."""
    for c in cycle_rows:
        lifetimes = c.get('lifetimes')
        if not isinstance(lifetimes, list) or len(lifetimes) != CYCLE_GROUP:
            return False
        if not all(number(v) and v >= MINIMUM_LIFETIME_AT_MOVE for v in lifetimes):
            return False
    return True


def schema_complete(limits):
    """The thresholds carry every timing and growth rule with finite numbers."""
    timing, growth = limits.get('timing'), limits.get('growth')
    if not isinstance(timing, dict) or not isinstance(growth, dict):
        return False
    if set(timing) != {name for name, _, _ in TIMING} or set(growth) != set(COUNTED + ['managed']):
        return False
    return (all(isinstance(r, dict) and all(number(r.get(k)) for k in ('baselineMean', 'delta', 'limit')) for r in timing.values())
            and all(isinstance(r, dict) and number(r.get('limit')) for r in growth.values()))


def trail_flag(route):
    """True or False from the route's trail record; None when the record or its flag is missing or not a boolean."""
    trail = route.get('trail')
    flag = trail.get('trailBuild') if isinstance(trail, dict) else None
    return flag if isinstance(flag, bool) else None


def per_launch(extracted):
    """Per launch: structural checks, timing metrics (mean of the repeats), exact per-cycle rules and growth."""
    rows = []
    for launch in extracted['launches']:
        route = next((p for p in launch['probes'].values() if p['mode'] == 'route'), None)
        cycles = next((p for p in launch['probes'].values() if p['mode'] == 'cycles'), None)
        row = {'path': launch['path'], 'runId': launch.get('runId'), 'complete': route is not None and cycles is not None, 'problems': [],
               'probeFailures': [f for p in (route, cycles) if p is not None for f in (p.get('problems') or [])]}
        rows.append(row)
        changes = route.get('cameraChanges') if route is not None else None
        row['cameraUnmatched'] = route is not None and (not isinstance(changes, list) or bool(changes))
        if row['cameraUnmatched']:
            row['problems'].append('the fixed camera changed during a timed window, or its record is missing: %s' % changes)
        if row['probeFailures'] or row['cameraUnmatched']:
            continue
        if not row['complete']:
            row['problems'].append('a route or cycles record is missing')
            continue
        row['routePassed'] = route['termination']['passed'] and not route.get('problems')
        row['cyclesPassed'] = cycles['termination']['passed'] and not cycles.get('problems')
        row['display'] = display_of(route)
        if row['display'] is None:
            row['problems'].append('display or camera settings missing, malformed or changed within the launch')
        row['caps'] = caps_of(route)
        if row['caps'] is None:
            row['problems'].append('frame caps missing, malformed, changed within the launch or not lifted (vSync 0, target -1)')
        row['trailBuild'] = trail_flag(route)
        if row['trailBuild'] is None:
            row['problems'].append('the trail record or its trailBuild flag is missing or malformed')
        repeats = route.get('repeats') or []
        if len(repeats) != REPEATS or any(len(r.get('legs') or []) != LEGS for r in repeats):
            row['problems'].append('expected %d repeats of %d legs' % (REPEATS, LEGS))
        elif any(r['idleFrameMs']['count'] == 0 or r['movingFrameMs']['count'] == 0 or r['firstMotionMs']['count'] != 2 * 8 for r in repeats):
            row['problems'].append('a repeat is missing idle, moving or first-motion samples')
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
        row['workloadMet'] = workload_met(cycle_rows)
        recorded = [v for c in cycle_rows if isinstance(c.get('lifetimes'), list) for v in c['lifetimes'] if number(v)]
        row['minimumLifetimeAtMove'] = min(recorded) if recorded else None
        row['units'] = [c['units'] for c in census]
        row['growth'] = {t: census[9]['byType'].get(t, 0) - census[1]['byType'].get(t, 0) for t in COUNTED}
        row['managedGrowth'] = census[9]['managedBytes'] - census[1]['managedBytes']
        row['fps'] = 1000.0 / row['movingMedianMs'] if row['movingMedianMs'] else None
        row['trail'] = route.get('trail')
        row['exact'] = (row['routePassed'] and row['cyclesPassed'] and row['workloadMet'] and all(v == 0 for v in row['ownedNamesAfterDespawn'])
                        and all(v == 0 for v in row['survivingObjects']) and all(v == 0 for v in row['survivingUnits']))
    return rows


def structural(rows, label):
    issues = ['%s %s: %s' % (label, r['path'], p) for r in rows for p in r['problems']]
    if len(rows) != LAUNCHES:
        issues.append('%s: expected %d launches, found %d' % (label, LAUNCHES, len(rows)))
    if any(not r.get('runId') for r in rows):
        issues.append('%s: a launch has no harness run id' % label)
    return issues


def failures(rows, label):
    return ['%s %s: %s' % (label, r['path'], f) for r in rows for f in r['probeFailures']]


def thresholds(out, *baselines):
    sets = [per_launch(load(path)) for path in baselines]
    issues = [i for k, rows in enumerate(sets) for i in structural(rows, 'baseline%d' % (k + 1)) + failures(rows, 'baseline%d' % (k + 1))]
    rows = [r for s in sets for r in s]
    issues += ['%s: an exact per-cycle rule failed on the baseline' % r['path'] for r in rows if not r['problems'] and not r['probeFailures'] and not r.get('exact')]
    run_ids = [r.get('runId') for r in rows]
    if len(set(run_ids)) != len(run_ids):
        issues.append('a baseline launch appears more than once')
    displays = {r.get('display') and canon(r['display']) for r in rows}
    if len(displays) != 1:
        issues.append('baseline launches ran under different display settings: %s' % sorted(map(str, displays)))
    if any(r.get('trailBuild') is not False for r in rows if not r['problems']):
        issues.append('a baseline launch is not a build without the trail (trailBuild must be false)')
    if len({r.get('caps') for r in rows}) != 1:
        issues.append('baseline launches ran under different frame caps')
    result = {'baselineFiles': [os.path.basename(p) for p in baselines], 'baselineLaunches': rows, 'issues': issues,
              'baselineRunIds': run_ids, 'pooled': len(sets) > 1, 'timing': {}, 'growth': {}}
    if issues:
        result['usable'] = False
        write(out, result)
        return
    result['display'] = [list(v) if isinstance(v, tuple) else v for v in rows[0]['display']]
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
        issues.append('the thresholds are not usable (incomplete, failed, unmatched or unstable without pooling)')
    elif not schema_complete(limits):
        issues.append('the thresholds do not carry every timing and growth rule with finite numbers')
    recorded = {label: failures(rows, label) for label, rows in sets.items()}
    verdict['probeFailures'] = recorded
    unmatched = ['%s %s: camera unmatched' % (label, r['path']) for label, rows in sets.items() for r in rows if r.get('cameraUnmatched')]
    if unmatched:
        issues.extend(unmatched)
        verdict['outcome'] = 'invalid'
        write(out, verdict)
        return
    if recorded['C']:
        verdict['outcome'] = 'fail'
        write(out, verdict)
        return
    if recorded['B'] or recorded['B2']:
        verdict['outcome'] = 'baseline-failure'
        write(out, verdict)
        return
    for label, rows in sets.items():
        issues.extend(structural(rows, label))
    b_ids = {r.get('runId') for r in sets['B']}
    if not b_ids or not b_ids <= set(limits.get('baselineRunIds') or []):
        issues.append('B is not the baseline the thresholds were computed from')
    all_ids = [r.get('runId') for rows in sets.values() for r in rows]
    if len(set(all_ids)) != len(all_ids) or set(r.get('runId') for r in sets['C'] + sets['B2']) & set(limits.get('baselineRunIds') or []):
        issues.append('a launch is reused across B, C, B2 or the threshold baseline')
    # Build identity: the candidate carries the Sprint 5 trail driver and the baselines do not.
    for label, want in (('B', False), ('C', True), ('B2', False)):
        if any(r.get('trailBuild') is not want for r in sets[label] if not r['problems']):
            issues.append('%s: trail presence does not match its build (expected trailBuild=%s)' % (label, want))
    displays = {canon(r['display']) for rows in sets.values() for r in rows if r.get('display')}
    if not isinstance(limits.get('display'), list) or len(limits['display']) != len(DISPLAY) or not well_formed(dict(zip(DISPLAY, limits['display']))):
        issues.append('the thresholds carry no complete display and camera record')
    else:
        displays.add(canon(limits['display']))
    if len(displays) != 1:
        issues.append('the sets ran under different display settings: %s' % sorted(map(str, displays)))
    caps = {r.get('caps') for rows in sets.values() for r in rows}
    if len(caps) != 1:
        issues.append('the sets ran under different frame caps: %s' % sorted(map(str, caps)))
    if issues:
        verdict['outcome'] = 'invalid'
        write(out, verdict)
        return
    exact_ok = True
    for label, rows in sets.items():
        ok = all(r['exact'] for r in rows)
        floors = [r['minimumLifetimeAtMove'] for r in rows if r['minimumLifetimeAtMove'] is not None]
        verdict['exact'][label] = {'allExactRulesHeld': ok, 'workloadMet': all(r['workloadMet'] for r in rows),
                                   'minimumLifetimeAtMove': min(floors) if floors else None}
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
