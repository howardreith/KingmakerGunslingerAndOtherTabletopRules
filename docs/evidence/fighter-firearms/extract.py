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
    ('20261228T184621Z', 'the session file lacked its list of other mods; the game was not started'),
    ('20261228T184642Z', 'the session file lacked its list of other mods; the game was not started'),
    ('20261228T184703Z', 'first candidate, Call of the Wild; a real fault: the choice had no icon, fixed in the product. The rank message was a test fault'),
    ('20261228T185026Z', 'the session file lacked its list of other mods; the game was not started'),
    ('20261228T185051Z', 'first candidate; the same two faults'),
    ('20261228T193049Z', 'test fault: the attack test read a unit that was already gone'),
    ('20261228T193251Z', 'the same test fault'),
    ('20261228T195524Z', 'test fault: the infused shot was compared with the wrong expected value'),
    ('20261228T195818Z', 'the same test fault'),
    ('20261228T200137Z', 'test fault: the saved companions were looked up by a name that the game had changed'),
    ('20261228T200912Z', 'released 0.0.221 without other mods'),
    ('20261228T201052Z', 'test fault in the two-pistol part'),
    ('20261228T201328Z', 'the same test fault'),
    ('20261228T201633Z', 'earlier repairs, second candidate'),
    ('20261228T203432Z', 'the single control shot with a bow rolled a natural 1'),
    ('20261228T204031Z', 'saves, second candidate'),
    ('20261228T210205Z', 'test fault in the two-pistol part'),
    ('20261228T210616Z', 'the same test fault'),
    ('20261228T210910Z', 'Point-Blank Master and Snap Shot, second candidate'),
    ('20261228T213022Z', 'test fault in the two-pistol part'),
    ('20261228T213339Z', 'the same test fault'),
    ('20261228T213743Z', 'the released 0.0.221 saves a Crossbow Fighter'),
    ('20261228T213928Z', 'the second candidate loads that save'),
    ('20261228T224752Z', 'choice, bonuses and attacks, second candidate'),
    ('20261228T225030Z', 'the same with Call of the Wild'),
    ('20261228T233146Z', 'new attack comparison; three test faults'),
    ('20261229T000433Z', 'test fault: the flaming property was put on before the gun was equipped, and the game removes it then'),
    ('20261229T001837Z', 'choice, bonuses, gloves and attacks'),
    ('20261229T002429Z', 'the same with Call of the Wild'),
    ('20261229T003047Z', 'released 0.0.221 with Call of the Wild: choices only'),
    ('20261229T003412Z', 'saves, retraining, module off and on'),
    ('20261229T004420Z', 'earlier repairs; in one shot of the first launch a companion hit the same target with a fire blast, and the test counted that save too'),
    ('20261229T011358Z', 'that launch again, with the test counting only the shooter\'s own saves'),
    ('20261229T011838Z', 'Point-Blank Master and Snap Shot; the single control shot with a crossbow rolled a natural 1'),
    ('20261229T013919Z', 'the same, with a compared shot repeated after a natural 1'),
    ('20261229T014621Z', 'the released 0.0.221 saves a Crossbow Fighter'),
    ('20261229T014823Z', 'this branch loads that save'),
    ('20261229T030623Z', 'level 9 with the Gunslinger module off, build before the correction. A real fault: a Fighter with only Firearms cannot raise it'),
    ('20261229T031402Z', 'the same steps on the corrected build; the test forgot the +1 attack that level 9 itself gives, for both characters'),
    ('20261229T032109Z', 'saves, retraining, module off and on, corrected build'),
    ('20261229T032848Z', 'choice, bonuses, gloves and attacks, corrected build'),
    ('20261229T033319Z', 'the same with Call of the Wild, corrected build'),
    ('20261229T033940Z', 'level 9 with the module off, corrected build, with the corrected check'),
    ('20261229T034731Z', 'the same with Call of the Wild'),
]
BEFORE, AFTER_FIRST, PERSIST_NEW, CORE_NEW, COTW_NEW, AFTER, AFTER_COTW = '20261229T030623Z', '20261229T031402Z', '20261229T032109Z', '20261229T032848Z', '20261229T033319Z', '20261229T033940Z', '20261229T034731Z'
CORE, COTW, BASE, PERSIST_OLD, REGRESSION, REACTIONS, SETUP, EARLIER = '20261229T001837Z', '20261229T002429Z', '20261229T003047Z', '20261229T003412Z', '20261229T004420Z', '20261229T013919Z', '20261229T014621Z', '20261229T014823Z'
BELT = '20261229T011358Z'
PLAIN_BASE = '20261228T200912Z'


def numbers(rows):
    """attack/damage/training rank for each weapon"""
    return {name: '%d/%d rank %d' % (row['attack'], row['damage'], row['trainingRank']) for name, row in rows.items()}


def history(row):
    levels = [one for name, value in row.items() if name.startswith('levels') for one in value]
    return [{'level': one['level'], 'chosen': [pick['selection'] + ' > ' + pick['feature'] for pick in one['picks']], 'selected': all(pick['selected'] for pick in one['picks']),
             'complete': one['nativeLevelUpComplete'], 'ranks': one['ranks']} for one in levels if one['picks']]


def levels(session):
    row = harness(session, '01', 'fighterFirearmLevels')
    one = {'status': row['status'], 'offered in': row['selections']['owners'], 'new group list': row['selections']['b8cecf4e5e464ad41b79d5b42b76b399'],
           'raise list': row['selections']['5f3cc7b9a46b880448275763fe70c0b0'], 'ranks by level': row['histories'].get('ranks'),
           'choices': {name: history(value) for name, value in row['histories'].items() if name != 'ranks'},
           'offers': {name: {key: value[key] for key in value if key.startswith('offersAt') or key == 'afterCancel'} for name, value in row['histories'].items() if name != 'ranks'},
           'advanced training at 9': {name: value['advancedAt9'] for name, value in row['histories'].items() if name != 'ranks' and 'advancedAt9' in value},
           'pure Fighter': row.get('pureFighter'), 'Two-Handed Fighter at 5': row['variant'], 'text': row.get('text')}
    if 'legalBonuses' in row:
        one['with and without the training'] = [{key: numbers(value) for key, value in pair.items()} for pair in row['legalBonuses'].values()]
    return one


def twins(row):
    return {name: {key: value[key] for key in ('pureFighterMayFire', 'pureFighterProficient', 'mayFire', 'ranks', 'dexterity', 'dexterityBonus')} for name, value in row.items()}


def volley(row):
    out = []
    for attack in row['attacks']:
        hits = [value for value in row['damage'] if value['kind'] == 'weapon' and value['attack'] == attack['attack']]
        out.append({'weapon': attack['weapon'], 'hand': attack['hand'], 'target': attack['target'], 'natural': attack['natural'], 'attack bonus': attack['bonus'], 'hit': attack['hit'], 'critical': attack['critical'],
                    'training in attack': [value for value in attack['attackFacts'] if value.startswith('f47b94d0')], 'training in damage': [value for value in attack['damageFacts'] if value.startswith('f47b94d0')],
                    'weapon damage': [value['packets'] for value in hits]})
    one = {'attacks': out}
    other = [{'target': value['target'], 'packets': value['packets']} for value in row['damage'] if value['kind'] != 'weapon']
    if other:
        one['other damage'] = other
    one.update(pick(row, 'command', 'ordnanceBefore', 'ordnanceAfter', 'maximum', 'mayFire', 'roundsAfter', 'weapon', 'error'))
    return one


def compared(row):
    return {'verdict': row.get('verdict'), 'trained': volley(row['trained']), 'control': volley(row['control'])}


def attacks(session):
    row = harness(session, '01', 'fighterFirearmShots')
    ordnance = harness(session, '01', 'fighterFirearmOrdnance')
    dual = row['dualPistols']
    return {'characters': twins(row['build']), 'sheet': {name: numbers(value) for name, value in row['sheet'].items()}, 'shots': {name: compared(value) for name, value in row['shots'].items()},
            'misfire on 1': {name: volley(value) for name, value in row['misfire'].items()}, 'two pistols': dict(compared(dual), volleys={name: len(dual[name + 'Volleys']) for name in ('trained', 'control')}),
            'cone': compared(row['scatter']), 'Gun Chemists': twins(ordnance['build']),
            'ordnance': {name: compared(ordnance[name]) for name in ('infused', 'infused flaming', 'ordinary at zero ordnance', 'infused scatter')}, 'comparison refuses a moved bonus': ordnance['selfCheck']}


def bonuses(session):
    row = harness(session, '01', 'fighterFirearmBonuses')
    return {'covered weapons': row['coverage']['covered'], 'weapons checked': row['coverage']['checked'], 'firearms/crossbows ranks': {name: numbers(value) for name, value in row['matrix'].items()},
            'Test Musket': {name: numbers(value) for name, value in row['testMusket'].items()}, 'Gun Training': {name: numbers(value) for name, value in row['gunTraining'].items()},
            'gun swung as a club': {name: value if isinstance(value, str) else numbers({'club': value})['club'] for name, value in row['club'].items()}}


def gloves(session):
    row = harness(session, '01', 'fighterFirearmGloves')
    return {'cancelled choice': {name: pick(row[name + 'Cancelled'], 'previewTrainings', 'cancelled', 'classLevelAfter') for name in ('firearms', 'crossbows')},
            'stages': {name: {'gain over the Bows Fighter': stage['gain'], 'ranks': {group: stage[group]['ranks'] for group in ('firearms', 'crossbows')},
                              'numbers': {group: numbers({key: value for key, value in stage[group].items() if key.startswith(('pistol', 'crossbow'))}) for group in ('firearms', 'crossbows', 'bows')}}
                       for name, stage in row['stages'].items()}}


def saved(session, label, script='fighterFirearmSaveCheck'):
    row = harness(session, label, script)
    rows = row['check'] if 'check' in row else row['setup']
    return {name: slim(value) for name, value in rows.items()}


def slim(value):
    if not isinstance(value, dict):
        return value
    out = {}
    for name, one in value.items():
        if name.startswith('levels'):
            out['choices'] = history(value)
        elif name in ('bonuses', 'glovesOffBonuses'):
            out[name] = numbers(one)
        elif name in ('ranks', 'part', 'gloves', 'loaded', 'state', 'glovesOff', 'offersAt10', 'committed', 'sameCharacter'):
            out[name] = one
    return out


def focus(session, label):
    row = harness(session, label, 'reporterModifiers')
    return {'Weapon Focus Plus': row['weaponFocusPlusStatus'], 'Weapon Focus in': {name: numbers(value) for name, value in row['weaponFocus'].items()}}


def module_level(session):
    """Fighter 8 saved with the module on, level 9 with it off, loaded with it on again."""
    out = {}
    for label, script, key in (('01', 'fighterFirearmModuleSetup', 'setup'), ('03', 'fighterFirearmModuleLevel', 'moduleOff'), ('05', 'fighterFirearmModuleReturn', 'moduleOn')):
        row = harness(session, label, script)
        one = {'findings': row.get('findings')}
        for name, value in row[key].items():
            if not isinstance(value, dict):
                one[name] = value
                continue
            part = {'choices': history(value)}
            part.update(pick(value, 'state', 'loaded', 'choiceAt9', 'offers'))
            part.update({name: numbers(value[name]) for name in ('bonusesAt8', 'bonusesAt9') if name in value})
            one[name] = part
        out[{'setup': 'saved at 8, module on', 'moduleOff': 'level 9, module off', 'moduleOn': 'loaded, module on again'}[key]] = one
    return out


def verdicts(old, new):
    """The corrected build against the reviewed one: the sheet must be equal, and each attack comparison ok again."""
    a, b = attacks(old), attacks(new)
    rows = {}
    for name in ('shots', 'ordnance'):
        rows.update({key: value['verdict'] for key, value in b[name].items()})
    rows.update({'two pistols': b['two pistols']['verdict'], 'cone': b['cone']['verdict']})
    return {'comparisons': rows, 'sheet equal': a['sheet'] == b['sheet'], 'bonuses equal': bonuses(old) == bonuses(new), 'choices and ranks equal': levels(old) == levels(new), 'gloves equal': gloves(old) == gloves(new)}


def main():
    write('sessions.json', [session(*entry) for entry in SESSIONS])
    old, new = levels(BASE), levels(COTW)
    own = 'KMG_WeaponTrainingFirearms'
    lists = {name: {'before': old[name], 'after without Firearms equals before': [value for value in new[name] if value != own] == old[name], 'Firearms once': new[name].count(own) == 1} for name in ('new group list', 'raise list')}
    write('cases.json', anonymous({
        'B01, B02 choice and progression': {'released 0.0.221': levels(PLAIN_BASE), 'this branch': levels(CORE)},
        'B03 bonuses': bonuses(CORE), 'B04, B10 gloves and cancelling': gloves(CORE), 'B05, B06, B07 attacks': attacks(CORE),
        'B08 Call of the Wild': {'selection lists, released 0.0.221 and this branch': lists,
                                 'advanced training at 9, released 0.0.221, Crossbows only': old['advanced training at 9'], 'advanced training at 9, this branch': new['advanced training at 9'],
                                 'ranks by level': new['ranks by level'], 'bonuses equal those without it': comparable(bonuses(COTW)) == comparable(bonuses(CORE)), 'gloves equal': gloves(COTW)['stages'] == gloves(CORE)['stages'],
                                 'gun swung as a club': bonuses(COTW)['gun swung as a club'], 'attack verdicts': {name: value['verdict'] for part in ('shots', 'ordnance') for name, value in attacks(COTW)[part].items()},
                                 'two pistols and cone': [attacks(COTW)[name]['verdict'] for name in ('two pistols', 'cone')]},
        'B09 Weapon Focus per kind': {'without Weapon Focus Plus': focus(CORE, '01'), 'with Weapon Focus Plus': focus(REGRESSION, '03'),
                                      'Snap Shot': pick(harness(REACTIONS, '01', 'followUpSnapShot'), 'prerequisites', 'greaterSnapShotAdds')},
        'B10 level 9 with the module off': {'before the correction': module_level(BEFORE), 'corrected': module_level(AFTER), 'corrected, Call of the Wild': module_level(AFTER_COTW)},
        'corrected build, same checks again': {'without other mods': verdicts(CORE, CORE_NEW), 'Call of the Wild': verdicts(COTW, COTW_NEW)},
        'B10 saves': {'saved': saved(PERSIST_NEW, '01', 'fighterFirearmSaveSetup'), 'loaded': saved(PERSIST_NEW, '02'), 'Gunslinger module off': saved(PERSIST_NEW, '04', 'module-off'), 'module on again': saved(PERSIST_NEW, '06', 'module-on-again'),
                      'saved by the released 0.0.221': saved(SETUP, '01', 'fighterFirearmSaveSetup'), 'loaded by this branch': saved(EARLIER, '01')},
        'B12 Bombardier\'s Utility Belt': harness(BELT, '01', 'followUpBelt')['daily']}))


def comparable(value):
    return {name: one for name, one in value.items() if name not in ('gun swung as a club', 'weapons checked')}


main()
