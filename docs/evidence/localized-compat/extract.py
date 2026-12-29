"""Writes the committed extracts next to this file from the guarded sessions' own records, which stay outside the repository.

usage: python extract.py <folder with the session records>
sessions.json: every session of this work in order, failures included, with the exact files, times and restoration.
cases.json: the rows that decide the acceptance cases, copied from the records without judging them again.
Identifiers of units are replaced by id A, id B, ...; the module ids of the game and of the mods stay. Paths, accounts and
run-time identifiers are left out.
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = sys.argv[1]
MODULES = set()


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
        {'name': row['name'], 'status': row['status'], 'expected': short(row['expected']), 'observed': observed(row)} for row in result['assertions']]}


def observed(row):
    text = short(row['observed'], 1800 if row['name'] == 'fcb-elemental-fractional-threshold' else 220)
    # A failed row says at its end what was wrong.
    end = clean(row['observed']).rpartition(';failures=')[2]
    return text if row['status'] == 'PASS' or end in text or ';failures=' not in row['observed'] else text + ' ... failures=' + short(end, 400)


def modules(session):
    """The module ids of the game's mods as the running game reported them."""
    out = {}
    for path in glob.glob(os.path.join(folder(session), '*', 'harness', 'loader-identity.json')):
        for entry in load(path)['modEntries']:
            if entry.get('assembly'):
                MODULES.add(entry['assembly']['mvid'])
                out[entry['id']] = entry['assembly']['mvid']
    return out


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
        'loadedModuleIds': modules(prefix),
        'rebuiltFiles': [pick(row, 'file', 'sha256', 'originalSha256') for row in rebuilt], 'launches': launches,
        'restoration': pick(summary, 'ownership', 'transactionSucceeded', 'registryRestored', 'ownerInstallUnchanged', 'ownerSavesUnchanged')}


def clean(text):
    return re.sub(r'\b[A-Za-z]:[\\/][^"\',;|]*', '<path>', str(text))


def anonymous(value):
    names = {}

    def name(match):
        if match.group(0) in MODULES:
            return match.group(0)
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


EARLIER = [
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
    ('20261229T012515Z', 'corrected code, original / original. A real fault: one row of the expected Rage was wrong in the product, so the unchanged original pair was refused'),
    ('20261229T015027Z', 'diagnosis: live changes; a fault of the test'),
    ('20261229T020209Z', 'diagnosis: the 23 changes outside Rage pass, the Rage changes fail from the same wrong row'),
    ('20261229T021847Z', 'corrected Rage row, original / original; one test expected a harmless answer for a power that only one of the two rages gives'),
    ('20261229T023335Z', 'the same with the corrected test'),
    ('20261229T035930Z', 'the action bar change, original / original; the test sorcerer had no spell slots, so the conversion check could not tell and failed'),
    ('20261229T041124Z', 'the same with a sorcerer that has slots'),
    ('20261229T052742Z', 'rebuilt / rebuilt; a fault of the test code in the product: the guarded request refused the declared pair, so the two observers never started and ran into the time limit'),
    ('20261229T063443Z', 'original / original, before the third round of corrections'),
    ('20261229T065156Z', 'rebuilt / rebuilt, before the third round of corrections'),
    ('20261229T070344Z', 'OR, before the third round of corrections'),
    ('20261229T071342Z', 'RO, before the third round of corrections'),
    ('20261229T074230Z', 'race, before the third round of corrections'),
    ('20261229T074436Z', 'predicate, before the third round of corrections'),
    ('20261229T074813Z', 'ranks, before the third round of corrections'),
    ('20261229T075017Z', 'seed, before the third round of corrections'),
    ('20261229T075222Z', 'slot-fixed, before the third round of corrections'),
    ('20261229T075426Z', 'slot-helper, before the third round of corrections'),
    ('20261229T075630Z', 'publication-RR, before the third round of corrections'),
    ('20261229T080038Z', 'publication-OO, before the third round of corrections'),
    ('20261229T084431Z', 'gameplay-RR, before the third round of corrections'),
    ('20261229T084758Z', 'gameplay-OO, before the third round of corrections'),
    ('20261229T100801Z', "a fault of the test code: the probe could not write its counts; it also showed that Favored Class's normal start had undone the fixture's hold"),
    ('20261229T101607Z', "trial of the corrected test code, not a run of the committed harness: the first launch stayed in the game's own configuration window until the runner's time limit, and one launch expected Favored Class to be active although it was held back"),
    ('20261229T110652Z', 'original / original, an elemental reward; correct values, before its verdict was tightened'),
    ('20261229T111355Z', 'rebuilt / rebuilt, the same'),
]
# The last change: the elemental observer's verdicts.
LATEST = [
    ('gameplay-OO', '20261229T141359Z'),
    ('gameplay-RR', '20261229T142042Z'),
    ('interrupted', '20261229T141822Z'),
]
NEW = [
    ('start', '20261229T104853Z'),
    ('OO', '20261229T111928Z'),
    ('RR', '20261229T121309Z'),
    ('OR', '20261229T122817Z'),
    ('RO', '20261229T124145Z'),
    ('race', '20261229T125739Z'),
    ('predicate', '20261229T130035Z'),
    ('ranks', '20261229T130445Z'),
    ('seed', '20261229T130716Z'),
    ('slot-fixed', '20261229T131014Z'),
    ('slot-helper', '20261229T131412Z'),
    ('publication-OO', '20261229T131904Z'),
    ('publication-RR', '20261229T132626Z'),
]
# What these test did not change. The decisions and the registration that run before it did, and NEW checks those.
KEPT = [
    ('misdeclared', '20261229T070153Z'),
    ('presentation', '20261229T080445Z'),
    ('poison-RR', '20261229T080958Z'),
    ('levels-RR', '20261229T082752Z'),
    ('persistence-RR', '20261229T082959Z'),
    ('powers-OO', '20261229T084021Z'),
    ('powers-RR', '20261229T084225Z'),
    ('rewards-saved', '20261229T085123Z'),
    ('rewards-refused', '20261229T085509Z'),
    ('rewards-restored', '20261229T085713Z'),
]
NOTES = {
    'interrupted': 'original / original, no bonus menu for the Monk: this FAIL is the wanted result',
    'start': 'original / original, a provider that starts late, never, or has two owners',
    'OO': 'original / original', 'RR': 'rebuilt / rebuilt', 'OR': 'original / rebuilt', 'RO': 'rebuilt / original',
    'misdeclared': 'rebuilt / rebuilt, declared as the original pair on purpose: this FAIL is the wanted result',
    'race': 'Favored Class race check reversed', 'predicate': 'Favored Class combination rule changed',
    'ranks': 'Call of the Wild rank check, slot helper and Rage check changed', 'seed': 'Favored Class menu identity changed',
    'slot-fixed': 'action bar fault already corrected', 'slot-helper': 'action bar fault already corrected, but the slot helper changed',
    'publication-RR': 'rebuilt / rebuilt, registration cases in English and in Chinese', 'publication-OO': 'original / original, registration cases in English and in Chinese',
    'presentation': 'original / original, creator with the combined archetype in English and in Chinese',
    'poison-RR': 'rebuilt / rebuilt, both pools at level 8', 'levels-RR': 'rebuilt / rebuilt, Toxicant / Gun Chemist levels',
    'persistence-RR': 'rebuilt / rebuilt, Toxicant / Gun Chemist saves, retraining, module off and on',
    'powers-OO': 'original / original, rage powers', 'powers-RR': 'rebuilt / rebuilt, rage powers',
    'gameplay-RR': 'rebuilt / rebuilt, an elemental reward and Urban Barbarian in play', 'gameplay-OO': 'original / original, an elemental reward and Urban Barbarian in play',
    'rewards-saved': 'rewards saved and loaded with the original pair', 'rewards-refused': 'the same save with a refused Favored Class',
    'rewards-restored': 'the same save with the rebuilt pair',
}
FAULTS = {}
LAST = {name: value for name, value in LATEST + NEW + KEPT}
PAIRS = {'original / original': 'OO', 'rebuilt / rebuilt': 'RR', 'original / rebuilt': 'OR', 'rebuilt / original': 'RO'}
DECISIONS = dict(PAIRS, **{
    'race check reversed': 'race', 'combination rule changed': 'predicate', 'menu identity changed': 'seed',
    'rank check, slot helper, Rage check changed': 'ranks', 'action bar already corrected': 'slot-fixed',
    'action bar already corrected, slot helper changed': 'slot-helper'})
STATE = ('characterLevel', 'alchemistLevel', 'isGunChemist', 'mayFire', 'intelligence', 'usesMax', 'usesLeft', 'poisonMax', 'poisonLeft', 'bombPool', 'bombs', 'improvements', 'savantRank', 'coatingAction', 'archetypes')


def decision(session):
    row = harness(session, '01', 'localizedCompatibility')
    one = pick(row, 'unmet', 'mostlyHumanPrerequisites', 'stack', 'stackRows', 'urban', 'urbanText', 'slotRegistered', 'slotRepair', 'slotRefreshWithoutConversion', 'slotEligibleConversion', 'slotSpellKept', 'findings')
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


def defects(name):
    row = harness(LAST[name], '01', 'localizedLiveDefects')
    return {'restored hooks': row['loadHooksRestored'], 'cases': [dict(pick(one, 'case', 'expected', 'passed'), **{key: short(value, 200) for key, value in one.items() if key not in ('case', 'expected', 'passed')}) for one in row['cases']]}


def registration(name, label):
    row = harness(LAST[name], label, 'gunChemistStackPublication')['stackPublication']
    return {'status at start': row['statusAtInstall'], 'clean before the real attempt': row['cleanBeforeRealAttempt'], 'hook restored': row['hookRestored'], 'status at the end': row['finalStatus'], 'second pass': row['secondPass'],
            'hooks': row.get('hooks'), 'cases': [pick(one, 'case', 'expected', 'status', 'stateHeld', 'restored', 'passed') for one in row['cases']]}


def pools(name):
    row = harness(LAST[name], '01', 'gunChemistStackPoison')['stackPoison']
    pair = row['pair']
    shot = lambda name: dict(pick(pair[name], 'ordnanceSpent', 'poisonSpentByShot', 'poisonBuffs', 'poisonDc', 'adjacentDamage', 'adjacentPoison'), coating=pick(pair[name].get('coating') or {}, 'poisonSpent', 'ordnanceSpent'))
    return {'at rest': pair['pools'], 'poison only, by touch': pick(pair['touch'], 'poisonSpent', 'ordnanceSpent', 'poisonBuffs'), 'ordnance only': shot('plainInfused'),
            'coated and infused': shot('coatedInfused'), 'coated bow': shot('bow'), 'coated with splash': shot('coatedExploding'), 'rest': pair['rest']}


def main():
    write('sessions.json', [dict(session(*entry), candidate='earlier code, superseded') for entry in EARLIER] + [
        dict(session(value, FAULTS.get(value) or NOTES[name]), candidate=which) for which, rows in (('final code', LATEST), ('the candidate before the last change, which only concerns the elemental observer', NEW), ('the candidate before the third round of corrections; the mechanics tested here did not change', KEPT))
        for name, value in rows])
    first = harness(LAST['OO'], '01', 'localizedCompatibility')
    MODULES.add(first['game']['assembly']['mvid'])
    cases = {'game and settings': {'game': first['game'], 'mod settings': first['providerSettings'],
                                   'the same in every pair': all(harness(LAST[name], '01', 'localizedCompatibility')[key] == first[key] for name in PAIRS.values() for key in ('game', 'providerSettings'))}}
    cases['A07 decisions'] = {name: decision(LAST[value]) for name, value in DECISIONS.items()}
    cases['A02 provider that starts late'] = {row['label']: dict(pick(harness(LAST['start'], row['label'], 'localizedProviderStart'), 'start', 'startedBeforeTheFixture', 'looks', 'looksGranted', 'calls', 'unchangedOver200MoreFrames', 'hostTablesAtFirstLook', 'hostTables',
                                                                  'rewards', 'race', 'favoredClassStatus', 'published', 'stack', 'stackRows', 'urban', 'callbacksLeft'), verdict=row['verdict'])
                                              for row in session(LAST['start'], '')['launches']}
    cases['A02, A03 observers with the declared pair'] = {name: [product(LAST[value], label) for label in ('02', '03')] for name, value in PAIRS.items()}
    cases['A02 wrongly declared pair'] = product(LAST['misdeclared'], '01')
    cases['A07 only the combination rule changed, rewards observer'] = product(LAST['predicate'], '02')
    cases['A03, A07 one live object changed at a time'] = {name: defects(value) for name, value in (('original / original', 'OO'), ('rebuilt / rebuilt', 'RR'))}
    cases['A04 rewards and scope'] = {name: [product(LAST[value], label) for label in ('04', '05')] for name, value in PAIRS.items()}
    cases['A04 rewards and scope'].update({'elemental, original / original': product(LAST['gameplay-OO'], '01'), 'elemental, rebuilt / rebuilt': product(LAST['gameplay-RR'], '01')})
    cases['A04 interrupted on purpose, no bonus menu for the Monk'] = product(LAST['interrupted'], '01')
    cases['A05 saved rewards'] = {name: {key: short(clean(value), 420) if key == 'decision' else value for key, value in pick(harness(value, label, 'localizedRewardCheck'), 'decision', 'rewards', 'gains', 'findings').items()}
                                  for name, value, label in (('loaded with the original pair', LAST['rewards-saved'], '02'), ('loaded with a refused file', LAST['rewards-refused'], '01'), ('loaded with the rebuilt pair', LAST['rewards-restored'], '01'))}
    levels = harness(LAST['levels-RR'], '01', 'gunChemistStackLevels')['stackLevels']
    setup = harness(LAST['persistence-RR'], '01', 'gunChemistStackPersistSetup')['stackSetup']
    off = harness(LAST['persistence-RR'], '04', 'gunChemistStackPersistModuleOff')['stackModuleOff']
    cases['A06 Toxicant / Gun Chemist, rebuilt pair'] = {
        'cancelled creation': pick(levels['cancelledCreation'], 'archetypeAdded', 'cancelled', 'classLevelAfter'),
        'levels': [dict(pick(row['state'], *STATE), wrongRanks=row['wrongRanks']) for row in levels['levels'] if row['level'] in (1, 6, 8, 20)],
        'every level has the right ranks': all(not row['wrongRanks'] for row in levels['levels']) and len(levels['levels']) == 20,
        'other characters': {name: pick(row, 'archetypes', 'wrongRanks') for name, row in levels['controls'].items()},
        'level 8 pools': pools('poison-RR'), 'coating at level 7': pick(setup['coating'], 'action', 'result', 'poisonSpent', 'ordnanceSpent'),
        'retraining': {name: dict(pick(setup[name], 'committed', 'sameCharacter'), **(pick(setup[name + 'State'], *STATE) if name + 'State' in setup else {})) for name in ('cancelled', 'into', 'away', 'back')},
        'after the load': persist(LAST['persistence-RR'], '02'), 'module off': pick(off, 'status', 'offered'), 'module on again': persist(LAST['persistence-RR'], '06')}
    cases['A07, A08 registration'] = {'%s, %s' % (pair, language): registration(name, label) for pair, name in (('rebuilt / rebuilt', 'publication-RR'), ('original / original', 'publication-OO')) for language, label in (('English', '01'), ('Chinese', '02'))}
    cases['A08 creator in both languages'] = {name: {mode: pick(harness(LAST['presentation'], label, 'gun-chemist-presentation')['presentation'][mode], 'mode', 'classRow', 'pairRow', 'pairVisible', 'pairNeighborRows', 'pairPictureMatches', 'pairSelected', 'pairDescription', 'orderMatched') for mode in ('creation', 'retraining')} for name, label in (('English', '01'), ('Chinese', '02'))}
    cases['A09 Rage'] = {
        'finished Rage': {name: product(LAST[value], '06') for name, value in PAIRS.items()},
        'Urban Barbarian in play': {'original / original': product(LAST['gameplay-OO'], '02'), 'rebuilt / rebuilt': product(LAST['gameplay-RR'], '02')},
        'powers in ordinary and Controlled Rage': {pair: [pick(one, 'power', 'same', 'ordinaryRage', 'controlledRage') for one in harness(value, '01', 'localizedRagePowers')['powers']]
                                                   for pair, value in (('original pair', LAST['powers-OO']), ('rebuilt pair', LAST['powers-RR']))}}
    write('cases.json', anonymous(cases))


main()
