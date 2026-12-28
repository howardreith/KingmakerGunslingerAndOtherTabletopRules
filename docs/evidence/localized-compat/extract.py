"""Writes the committed extracts next to this file from the guarded sessions' own records, which stay outside the repository.

usage: python extract.py <folder with the session records>
sessions.json: every session of this work in order, failures included, with the exact files, times and restoration.
cases.json: the rows that decide the acceptance cases, copied from the records without judging them again.
Identifiers of units and of loaded files are replaced by id A, id B, ...; paths, accounts and run-time identifiers are left out.
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = sys.argv[1]


def load(path):
    with open(path, encoding='utf-8-sig') as stream:
        return json.load(stream)


def folder(session):
    found = glob.glob(os.path.join(ROOT, session + '*'))
    if len(found) != 1:
        raise SystemExit('%s: %d folders' % (session, len(found)))
    return found[0]


def launch(session, label, part):
    return load(glob.glob(os.path.join(folder(session), label + '*', part))[0])


def harness(session, label, script):
    result = launch(session, label, 'harness/harness-result.json')
    return result['kmgDeedLifecycle_' + script]


def product(session, label):
    result = launch(session, label, 'product/runtime-result.json')
    return {'scenario': result['scenario'], 'status': result['status'], 'assertions': [
        {'name': row['name'], 'status': row['status'], 'expected': short(row['expected']), 'observed': short(row['observed'])} for row in result['assertions']]}


def short(text, limit=220):
    text = clean(text)
    return text if len(text) <= limit else text[:limit] + ' ... (%d characters)' % len(text)


def pick(row, *names):
    return {name: row[name] for name in names if name in row}


def session(prefix, note):
    summary = load(os.path.join(folder(prefix), 'session-summary.json'))
    staged = summary.get('stagedMods') or {}
    rebuilt = (summary.get('controlledProviders') or {}).get('rebuilt', [])
    launches = []
    for row in summary['launches']:
        one = {'label': row['label'], 'verdict': row['verdict'], 'seconds': row.get('seconds')}
        if row.get('problems'):
            one['problems'] = [short(clean(value), 400) for value in row['problems']]
        launches.append(one)
    return {
        'session': summary['sessionId'], 'result': summary['status'], 'note': note, 'machine': 'DATA', 'loader': summary['loaderProfile'],
        'product': {'commit': (summary.get('admission') or {}).get('producerCommit'), 'zipSha256': summary.get('candidateZipSha256'), 'dllSha256': summary.get('candidateDllSha256')},
        'harnessSha256': (staged.get('KmgLoaderCompatHarness') or {}).get('dllSha256'),
        'otherMods': {name: {'version': value.get('version'), 'dllSha256': value.get('dllSha256')} for name, value in staged.items()
                      if isinstance(value, dict) and name not in ('KingmakerGunslinger', 'KmgLoaderCompatHarness', 'trees')},
        'rebuiltFiles': [pick(row, 'file', 'sha256', 'originalSha256') for row in rebuilt], 'launches': launches,
        'restoration': pick(summary, 'ownership', 'transactionSucceeded', 'registryRestored', 'ownerInstallUnchanged', 'ownerSavesUnchanged')}


def clean(text):
    return re.sub(r'\b[A-Za-z]:[\\/][^"\',;|]*', '<path>', str(text))


def anonymous(value):
    names = {}

    def name(match):
        return names.setdefault(match.group(0), 'id ' + chr(ord('A') + len(names) % 26) + ('' if len(names) < 26 else str(len(names) // 26)))

    text = json.dumps(value, ensure_ascii=False)
    return json.loads(re.sub(r'[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}', name, text))


def write(name, value):
    text = render(value) + '\n'
    for forbidden in (r'[A-Za-z]:[\\/]{1,2}(?:Dev|Users|Program)', r'\bhowar', r'158288963', r'@gmail'):
        if re.search(forbidden, text, re.I):
            raise SystemExit(name + ': private text ' + forbidden + ' near ' + text[max(0, re.search(forbidden, text, re.I).start() - 160):][:60])
    with open(os.path.join(HERE, name), 'w', encoding='utf-8', newline='\n') as stream:
        stream.write(text)
    print(name, len(text))


def render(value, indent=0, width=230):
    """JSON with every short branch on one line, so that a table of rows reads like a table."""
    flat = json.dumps(value, ensure_ascii=False)
    if len(flat) + indent <= width or not isinstance(value, (dict, list)) or not value:
        return flat
    pad = ' ' * (indent + 1)
    if isinstance(value, dict):
        body = [pad + json.dumps(key, ensure_ascii=False) + ': ' + render(item, indent + 1, width) for key, item in value.items()]
        return '{\n' + ',\n'.join(body) + '\n' + ' ' * indent + '}'
    return '[\n' + ',\n'.join(pad + render(item, indent + 1, width) for item in value) + '\n' + ' ' * indent + ']'


SESSIONS = [
    ('20261228T181116Z', 'first candidate; three checks asked for more than the feature promises'),
    ('20261228T182518Z', 'diagnosis of the first check'),
    ('20261228T182748Z', 'control: the released 0.0.221 fails the same two product checks with the original files'),
    ('20261228T185349Z', 'original / original'),
    ('20261228T190924Z', 'rebuilt / rebuilt'),
    ('20261228T204806Z', 'rewards saved and loaded with the original pair'),
    ('20261228T205324Z', 'the same save with a refused Favored Class'),
    ('20261228T205804Z', 'the same save with the rebuilt pair'),
    ('20261228T211528Z', 'original / original, an elemental reward and Urban Barbarian in play'),
    ('20261228T211927Z', 'Favored Class race check reversed'),
    ('20261228T212138Z', 'Favored Class menu identity changed; wrong expectation in the session'),
    ('20261228T212347Z', 'Favored Class combination rule changed'),
    ('20261228T212612Z', 'Call of the Wild rank helper changed; the file broke more than intended'),
    ('20261228T212754Z', 'Call of the Wild with the action bar fault already corrected'),
    ('20261228T214222Z', 'rebuilt / rebuilt, publication; one outdated case'),
    ('20261228T214555Z', 'rebuilt / rebuilt, Toxicant / Gun Chemist levels'),
    ('20261228T214919Z', 'rebuilt / rebuilt, Toxicant / Gun Chemist saves, retraining, module off and on'),
    ('20261228T220224Z', 'menu identity changed, with the corrected expectation'),
    ('20261228T220601Z', 'rank check, slot helper and Rage check changed, callers unchanged'),
    ('20261228T220925Z', 'original / rebuilt; the first launch crashed in UnityPlayer.dll before the mod loaded, when the remote desktop reconnected'),
    ('20261228T223642Z', 'rebuilt / original'),
    ('20261228T225406Z', 'rage powers, original pair; the fixture never entered combat, so no Rage started'),
    ('20261228T225708Z', 'rage powers, rebuilt pair; the same fixture fault'),
    ('20261228T230016Z', 'publication, rebuilt pair; all 48 cases passed, the test expected 47'),
    ('20261228T230334Z', 'publication, original pair; the same'),
    ('20261228T230651Z', 'original / rebuilt, the one crashed launch repeated once'),
    ('20261228T230952Z', 'rage powers, original pair'),
    ('20261228T231257Z', 'rage powers, rebuilt pair'),
    ('20261228T231609Z', 'publication, rebuilt pair'),
    ('20261228T231929Z', 'publication, original pair'),
]
DECISIONS = {
    'original / original': '20261228T185349Z', 'rebuilt / rebuilt': '20261228T190924Z', 'original / rebuilt': '20261228T230651Z', 'rebuilt / original': '20261228T223642Z',
    'race check reversed': '20261228T211927Z', 'combination rule changed': '20261228T212347Z', 'menu identity changed': '20261228T220224Z',
    'rank check, slot helper, Rage check changed': '20261228T220601Z', 'action bar already corrected': '20261228T212754Z',
}
STATE = ('characterLevel', 'alchemistLevel', 'isGunChemist', 'mayFire', 'intelligence', 'usesMax', 'usesLeft', 'poisonMax', 'poisonLeft', 'bombPool', 'bombs', 'improvements', 'savantRank', 'coatingAction', 'archetypes')


def decision(session):
    row = harness(session, '01', 'localizedCompatibility')
    one = pick(row, 'unmet', 'mostlyHumanPrerequisites', 'stack', 'stackRows', 'urban', 'urbanText', 'slotInstalled', 'slotConversions', 'slotSpellKept', 'findings')
    one.update({name: short(clean(row[name]), 420) for name in ('rewards', 'race')})
    return one


def persist(session, label):
    row = harness(session, label, 'gunChemistStackPersistCheck')['stackCheck']
    one = {'main': pick(row['main'], *STATE), 'companion': pick(row['state'], *STATE), 'wrongRanks': row['wrongRanks'], 'starters': row['starters'], 'coated': row['coated']}
    if 'level8' in row:
        one['level8'] = pick(row['level8']['state'], *STATE)
    if 'awayState' in row:
        one['retrainedAway'] = pick(row['awayState'], *STATE)
    return one


def main():
    write('sessions.json', [session(*entry) for entry in SESSIONS])
    cases = {'A07 decisions': {name: decision(value) for name, value in DECISIONS.items()}}
    cases['A04 rewards and scope'] = {
        pair: [product(value, label) for label in labels] for pair, value, labels in (
            ('original / original', '20261228T185349Z', ('02', '03', '04')), ('rebuilt / rebuilt', '20261228T190924Z', ('02', '03', '04')),
            ('original / rebuilt', '20261228T220925Z', ('02', '03', '04')), ('rebuilt / original', '20261228T223642Z', ('02', '03', '04')),
            ('original / original, elemental', '20261228T211528Z', ('01',)))}
    cases['A05 saved rewards'] = {name: {key: short(clean(value), 420) if key == 'decision' else value for key, value in pick(harness(value, label, 'localizedRewardCheck'), 'decision', 'rewards', 'gains', 'findings').items()}
                                  for name, value, label in (('loaded with the original pair', '20261228T204806Z', '02'), ('loaded with a refused file', '20261228T205324Z', '01'), ('loaded with the rebuilt pair', '20261228T205804Z', '01'))}
    levels = harness('20261228T214555Z', '01', 'gunChemistStackLevels')['stackLevels']
    setup = harness('20261228T214919Z', '01', 'gunChemistStackPersistSetup')['stackSetup']
    off = harness('20261228T214919Z', '04', 'gunChemistStackPersistModuleOff')['stackModuleOff']
    cases['A06 Toxicant / Gun Chemist, rebuilt pair'] = {
        'cancelled creation': pick(levels['cancelledCreation'], 'archetypeAdded', 'cancelled', 'classLevelAfter'),
        'levels': [dict(pick(row['state'], *STATE), wrongRanks=row['wrongRanks']) for row in levels['levels'] if row['level'] in (1, 6, 8, 20)],
        'every level has the right ranks': all(not row['wrongRanks'] for row in levels['levels']) and len(levels['levels']) == 20,
        'other characters': {name: pick(row, 'archetypes', 'wrongRanks') for name, row in levels['controls'].items()},
        'separate debits': pick(setup['coating'], 'action', 'result', 'poisonSpent', 'ordnanceSpent'),
        'retraining': {name: dict(pick(setup[name], 'committed', 'sameCharacter'), **(pick(setup[name + 'State'], *STATE) if name + 'State' in setup else {})) for name in ('cancelled', 'into', 'away', 'back')},
        'after the load': persist('20261228T214919Z', '02'), 'module off': pick(off, 'status', 'offered'), 'module on again': persist('20261228T214919Z', '06')}
    cases['A07, A08 publication'] = {name: {'status at start': row['statusAtInstall'], 'cases': [pick(one, 'case', 'expected', 'status', 'stateHeld', 'restored', 'passed') for one in row['cases']]}
                                     for name, row in ((pair, harness(value, '01', 'gunChemistStackPublication')['stackPublication']) for pair, value in (('rebuilt pair', '20261228T231609Z'), ('original pair', '20261228T231929Z')))}
    cases['A09 Rage'] = {
        'finished Rage': {pair: product(value, '05') for pair, value in (('original / original', '20261228T185349Z'), ('rebuilt / rebuilt', '20261228T190924Z'), ('original / rebuilt', '20261228T220925Z'), ('rebuilt / original', '20261228T223642Z'))},
        'Urban Barbarian in play': product('20261228T211528Z', '02'),
        'powers in ordinary and Controlled Rage': {pair: [pick(one, 'power', 'same', 'ordinaryRage', 'controlledRage') for one in harness(value, '01', 'localizedRagePowers')['powers']]
                                                   for pair, value in (('original pair', '20261228T230952Z'), ('rebuilt pair', '20261228T231257Z'))}}
    write('cases.json', anonymous(cases))


main()
