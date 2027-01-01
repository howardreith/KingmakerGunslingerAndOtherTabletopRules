"""Writes the committed extracts next to this file from the guarded sessions' own records, which stay outside the repository.

usage: python extract.py <folder with the session records>
sessions.json: every game session of this work in order, failures included, with files, load order, times and restoration.
daze.json: the rows of the Daze checks as the running game wrote them, without the single rule events and casters.
options.json: every recorded fact of the other options: each value with the sessions that showed it. Item, feature and deity
descriptions appear as length and hash.
Unit identifiers are replaced by unit 1, unit 2, ... within a session. Paths, accounts and run-time identifiers are left out.
"""
import glob
import hashlib
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = sys.argv[1]
UNIT = re.compile(r'\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b')
DROP = ('events', 'casters', 'screenshots', 'termination', 'graphs')
OPTIONS = ('tables', 'mechanics', 'animate', 'undead', 'magus')


def load(path):
    with open(path, encoding='utf-8-sig') as stream:
        return json.load(stream)


def clean(value, names):
    if isinstance(value, dict):
        return {key: clean(item, names) for key, item in value.items() if key not in DROP}
    if isinstance(value, list):
        return [clean(item, names) for item in value]
    if isinstance(value, str):
        value = UNIT.sub(lambda found: names.setdefault(found.group(0), 'unit %d' % (len(names) + 1)), value)
        return re.sub(r'[A-Za-z]:\\\\?[^\s"]+', '<path>', value)
    return value


def write(name, value):
    with open(os.path.join(HERE, name), 'w', encoding='utf-8', newline='\n') as stream:
        json.dump(value, stream, indent=1, ensure_ascii=False, sort_keys=False)
        stream.write('\n')


sessions, daze, options = [], [], {}
for path in sorted(glob.glob(os.path.join(ROOT, '*-slf-*', 'session-summary.json'))):
    summary = load(path)
    identity = summary['sessionId']
    short = identity.split('-')[0] + ' ' + summary['session']
    names = {}
    staged = summary.get('stagedMods') or {}
    launches = []
    for row in summary['launches']:
        other = row.get('stolenLands') or {}
        launches.append({
            'label': row['label'], 'verdict': row['verdict'], 'seconds': row.get('seconds'), 'problems': clean(row.get('problems') or [], names),
            'loadOrder': (row.get('identity') or {}).get('activeMods'),
            'stolenLands': {key: other.get(key) for key in ('distribution', 'version', 'folder', 'switchedOff', 'sha256', 'settings')} if other else None})
    sessions.append({
        'session': identity, 'result': summary['status'], 'machine': 'DATA', 'loader': summary['loaderProfile'],
        'product': {'version': summary.get('candidateVersion'), 'commit': (summary.get('admission') or {}).get('producerCommit'),
                    'zipSha256': summary.get('candidateZipSha256'), 'dllSha256': summary.get('candidateDllSha256')},
        'harnessSha256': (staged.get('KmgLoaderCompatHarness') or {}).get('dllSha256'),
        'launches': launches,
        'restoration': {key: summary.get(key) for key in ('ownership', 'registryRestore', 'registryRestored', 'ownerIntegrity', 'ownerSavesUnchanged', 'ownerInstallUnchanged', 'transactionSucceeded')}})
    for result in sorted(glob.glob(os.path.join(os.path.dirname(path), '*', 'harness', 'harness-result.json'))):
        label = os.path.basename(os.path.dirname(os.path.dirname(result)))
        for key, value in load(result).items():
            if not isinstance(value, dict) or not key.startswith(('kmgStolenLands', 'kmgInitialization')):
                continue
            if value.get('script') in OPTIONS:
                for fact, seen in (value.get('facts') or {}).items():
                    if fact.startswith('text.') and seen:  # the game's own descriptions are not copied
                        seen = '%d characters, sha256 %s' % (len(seen), hashlib.sha256(seen.encode('utf-8')).hexdigest())
                    rows = options.setdefault(value['script'] + '/' + fact, [])
                    match = next((row for row in rows if row['value'] == seen), None)
                    if match is None:
                        rows.append({'value': seen, 'sessions': [short]})
                    else:
                        match['sessions'].append(short)
                continue
            daze.append({'session': short, 'launch': label, 'step': key, 'record': clean(value, names)})
write('sessions.json', sessions)
write('daze.json', daze)
write('options.json', options)
print(len(sessions), 'sessions,', len(daze), 'records,', len(options), 'facts')
