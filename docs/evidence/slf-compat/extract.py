"""Writes the committed extracts next to this file from the guarded sessions' own records, which stay outside the repository.

usage: python extract.py <folder with the session records>
sessions.json: every game session of this work in order, failures included, with files, load order, times and restoration.
daze.json: the rows of the Daze checks as the running game wrote them, each with its rule events in short form.
startup.json: for every launch with this mod, how often its start, its completed start and each failure line stand in the loader log.
fields.json: each blueprint that Stolen Lands Fixes edits: the fields that differ between this mod alone and Stolen Lands Fixes
alone, and whether the same blueprint is identical with both mods, in either load order.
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
DROP = ('casters', 'screenshots', 'termination', 'graphs')
OPTIONS = ('tables', 'mechanics', 'animate', 'undead', 'magus', 'stance', 'speed', 'compulsion', 'charge', 'creation', 'levelUp')
BUFFS = {'9934fedff1b14994ea90205d189c8759': 'native daze', '971797b32ba0480791a92f704744cda7': 'Lillend daze', 'a7f3c81e4b2d49a18e5c6f0d12349b71': 'Stolen Lands Fixes immunity',
         'bf54e5c415834e46887a2faa13b4bc74': 'Lillend immunity'}


def load(path):
    with open(path, encoding='utf-8-sig') as stream:
        return json.load(stream)


def brief(event, names):
    """One rule event of a cast as a line; the moment is the game's clock in seconds."""
    kind = event.get('kind')
    unit = lambda key: names.setdefault(event[key], 'unit %d' % (len(names) + 1)) if event.get(key) else 'nobody'
    at = '%.2f ' % event['at'] + unit('unit') + ' '
    if kind == 'save':
        return at + '%s save, natural %s against %s: %s' % (event['type'], event['natural'], event['dc'], 'made' if event['passed'] else 'failed')
    if kind == 'resistance':
        return at + 'spell resistance %s: %s' % (event['resistance'], 'holds' if event['resisted'] else 'passed')
    buff = BUFFS.get(event.get('buff'), event.get('buff'))
    if kind == 'apply':
        return at + buff + (' applied' if event['applied'] else ' refused') + ' from ' + unit('caster')
    return at + '%s %s' % (buff, kind)


def clean(value, names):
    if isinstance(value, dict):
        return {key: [brief(event, names) for event in item] if key == 'events' else clean(item, names) for key, item in value.items()
                if key not in DROP and not (key == 'events' and 'cases' in value)}
    if isinstance(value, list):
        return [clean(item, names) for item in value]
    if isinstance(value, str):
        value = UNIT.sub(lambda found: names.setdefault(found.group(0), 'unit %d' % (len(names) + 1)), value)
        return re.sub(r'[A-Za-z]:\\\\?[^\s"]+', '<path>', value)
    return value


def short_text(value):
    text = json.dumps(value, ensure_ascii=False, sort_keys=True)
    return value if len(text) <= 300 else text[:300] + '... (%d characters)' % len(text)


def write(name, value):
    with open(os.path.join(HERE, name), 'w', encoding='utf-8', newline='\n') as stream:
        json.dump(value, stream, indent=1, ensure_ascii=False, sort_keys=False)
        stream.write('\n')


def differences(first, second, place=''):
    if isinstance(first, dict) and isinstance(second, dict):
        for key in sorted(set(first) | set(second)):
            yield from differences(first.get(key), second.get(key), place + '/' + key)
    elif isinstance(first, list) and isinstance(second, list):
        for index in range(max(len(first), len(second))):
            yield from differences(first[index] if index < len(first) else None, second[index] if index < len(second) else None, place + '/%d' % index)
    elif first != second:
        yield place, first, second


sessions, daze, options, startup, graphs = [], [], {}, [], {}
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
    for row in summary['launches']:
        if row.get('log'):
            startup.append({'session': short, 'launch': row['label'], 'product': (summary.get('admission') or {}).get('producerCommit', '')[:12], **row['log']})
    for result in sorted(glob.glob(os.path.join(os.path.dirname(path), '*', 'harness', 'harness-result.json'))):
        label = os.path.basename(os.path.dirname(os.path.dirname(result)))
        for key, value in load(result).items():
            if not isinstance(value, dict) or not key.startswith(('kmgStolenLands', 'kmgInitialization')):
                continue
            if value.get('script') == 'tables' and value.get('graphs'):
                graphs[summary['session']] = (short, value['graphs'])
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
fields = {}
if all(name in graphs for name in ('slf-options-absent', 'slf-options-only', 'slf-options-first', 'slf-options-second')):
    (absent, alone), (only, provider), (first, before), (second, after) = (graphs[name] for name in ('slf-options-absent', 'slf-options-only', 'slf-options-first', 'slf-options-second'))
    fields['sessions'] = {'thisModAlone': absent, 'stolenLandsFixesAlone': only, 'stolenLandsFixesFirst': first, 'thisModFirst': second}
    for guid, graph in alone.items():
        found = list(differences(graph, provider.get(guid)))
        fields[guid] = {'name': graph.get('name'), 'identicalWithBothMods': {'stolenLandsFixesFirst': before.get(guid) == provider.get(guid), 'thisModFirst': after.get(guid) == provider.get(guid)},
                        'changedFields': len(found), 'changes': [{'field': place, 'without': short_text(was), 'with': short_text(now)} for place, was, now in found[:12]]}
write('fields.json', fields)
write('startup.json', startup)
write('sessions.json', sessions)
write('daze.json', daze)
write('options.json', options)
print(len(sessions), 'sessions,', len(daze), 'records,', len(options), 'facts,', len(startup), 'starts')
