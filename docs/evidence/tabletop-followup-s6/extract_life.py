"""Tabletop S6: compact, committed extract of the lifecycle (Q3/Q4) and smoke (Q2) runs.

usage: python -I -B extract_life.py <runs-dir> <out.json> <label> [<label> ...]
Reads each run's receipt.json and the retained copy of its guarded evidence (never the live
runtime-evidence directory)."""
import glob
import json
import os
import sys


def load(p):
    with open(p, encoding='utf-8-sig') as f:
        return json.load(f)


def unit(u):
    if not u:
        return None
    return {k: u.get(k) for k in ('present', 'destroyed', 'summonerIsMain', 'lifetimeRemaining', 'productComponents', 'productTextures')}


def life(ev):
    out = {}
    for p in sorted(glob.glob(os.path.join(ev, '*', 'harness', 'harness-result.json'))):
        d = load(p)
        launch = p.replace('\\', '/').split('/')[-3]
        row = {'status': d.get('status'), 'failure': d.get('failure'), 'modsWithLoadErrors': d.get('modsWithLoadErrors'),
               'loadedFromSave': d.get('loadedFromSave'), 'isolationRestored': d.get('isolationRestored')}
        for key, val in d.items():
            if key.startswith('expectMods') and isinstance(val, dict):
                row[key] = {k: val.get(k) for k in ('passed', 'problems', 'active', 'missing', 'loadErrors') if k in val}
        c = d.get('kmgS6Lifecycle_cast')
        if c:
            row['cast'] = {
                'salamander': c['castSalamander'], 'babau': c['castBabau'],
                'beforeSave': {k: unit(c['beforeSave'].get(k)) for k in ('salamander', 'babau', 'independent')},
                'independentBuffBeforeSave': c['beforeSave'].get('independentBuff'),
                'problems': c.get('problems'), 'terminationPassed': c.get('termination', {}).get('passed'),
                'cleanupFailures': c.get('termination', {}).get('cleanupFailures')}
        r = d.get('kmgS6Lifecycle_reload')
        if r:
            e = r['expiry']
            row['reload'] = {
                'found': r['found'], 'atLoad': {k: unit(r['atLoad'].get(k)) for k in ('salamander', 'babau', 'independent')},
                'independentBuffAtLoad': r['atLoad'].get('independentBuff'),
                'salamanderLifetimeEnd': e.get('salamanderLifetimeEnd'), 'salamanderRemovedAt': e.get('salamanderRemovedAt'),
                'babauLifetimeEnd': e.get('babauLifetimeEnd'), 'babauRemovedAt': e.get('babauRemovedAt'),
                'babauPresentAtSalamanderExpiry': (e.get('atSalamanderExpiry') or {}).get('babau', {}).get('present'),
                'independentAfterBoth': unit((e.get('afterBoth') or {}).get('independent')),
                'independentBuffAfterBoth': (e.get('afterBoth') or {}).get('independentBuff'),
                'ownedSalamanderViewsAfterBoth': (e.get('afterBoth') or {}).get('ownedSalamanderViews'),
                'problems': r.get('problems'), 'terminationPassed': r.get('termination', {}).get('passed'),
                'cleanupFailures': r.get('termination', {}).get('cleanupFailures')}
        out[launch] = row
    return out


def smoke(ev):
    out = {}
    for p in sorted(glob.glob(os.path.join(ev, '*', 'launch-summary.json'))):
        s = load(p)
        launch = p.replace('\\', '/').split('/')[-2]
        out[launch] = {k: s.get(k) for k in ('verdict', 'problems', 'seconds') if k in s}
    return out


def main():
    runs, dst, labels = sys.argv[1], sys.argv[2], sys.argv[3:]
    result = {}
    for label in labels:
        rd = os.path.join(runs, label)
        rc = load(os.path.join(rd, 'receipt.json'))
        ev = os.path.join(rd, 'evidence')
        summary = load(os.path.join(ev, 'session-summary.json'))
        row = {k: rc.get(k) for k in ('session', 'sessionFile', 'version', 'loaderProfile', 'recordedVerdict', 'zipSha256', 'harnessSha256',
                                       'admission', 'transactionSucceeded', 'registryRestored', 'ownerSavesUnchanged', 'ownerInstallUnchanged',
                                       'retained', 'seconds', 'summarySha256')}
        row['launches'] = smoke(ev)
        row['lifecycle'] = life(ev)
        row['summaryStatus'] = summary.get('status')
        result[label] = row
    with open(dst, 'wb') as f:
        f.write((json.dumps(result, indent=1, sort_keys=True) + '\n').encode())
    print('wrote', dst)


if __name__ == '__main__':
    main()
