"""Validate the version seal on the owner-accepted Tabletop follow-up Sprint 6 closeout release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '6b870dab6ce2f636b3dce2aa00f2039cd68ed8a8'          # PR #265 merge (closeout records)
QUALIFICATION_MERGE = '11243cdbb52b677772ee31bebfa4f99dd5b50510'  # PR #264 merge (qualification tooling)
QUALIFICATION = '55cdf709ed256643e5a59195d4ac5de3af08f1a8'    # owner-accepted #264 head
CLOSEOUT = '9d3200eaaf2a67125eb866066de676d2cc2b2a47'         # owner-accepted #265 head
PREVIOUS_MASTER = 'a2f332b9e11af7ae9b951cf4cf11ac13a15be31d'  # v0.0.203 release
RELEASED = PREVIOUS_MASTER
SPRINT6_COMPOSITION = '9985472ec02d7185d790d4e32220745a74c7b600'  # verified final composition (full suite 3304/3304)
VERSION = '0.0.204'
PREVIOUS = '0.0.203'
PREVIOUS_LABEL = PREVIOUS + '-tabletop-followup-s5'
LABEL = VERSION + '-tabletop-closeout'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# Sprint 6 changed no shipped source: relative to v0.0.203 only these qualification inputs under scripts/ differ.
REVIEWED_PRODUCT_PATHS = {
    'scripts/compatibility/loader-compat/sessions/tabletop-s6-cost.json',
    'scripts/compatibility/loader-compat/sessions/tabletop-s6-life-stack.json',
    'scripts/compatibility/loader-compat/sessions/tabletop-s6-life.json',
    'scripts/historical-release-records.json',
}
SHIPPED_PATHS = ('src', 'assets', 'assets-source', 'blueprints')


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [QUALIFICATION_MERGE, CLOSEOUT], 'Release product is not the approved merge of the accepted closeout head')
    parents = git('rev-list', '--parents', '-n', '1', QUALIFICATION_MERGE).split()[1:]
    require(parents == [PREVIOUS_MASTER, QUALIFICATION], 'Qualification merge is not the accepted #264 head onto v0.0.203')
    require(git('rev-parse', PRODUCT + '^{tree}') == git('rev-parse', CLOSEOUT + '^{tree}'),
            'Release product tree differs from the accepted closeout head')
    for source in (QUALIFICATION, SPRINT6_COMPOSITION):
        require(subprocess.call(['git', 'merge-base', '--is-ancestor', source, PRODUCT], cwd=ROOT) == 0,
                f'Accepted Sprint 6 source {source[:9]} is missing from the release product')

    reviewed = set(git('diff', '--name-only', '--no-renames', RELEASED, PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(reviewed == REVIEWED_PRODUCT_PATHS, f'Unexpected reviewed product paths: {sorted(reviewed ^ REVIEWED_PRODUCT_PATHS)}')
    shipped = git('diff', '--name-only', RELEASED, PRODUCT, '--', *SHIPPED_PATHS).splitlines()
    require(not shipped, f'Shipped source differs from v{PREVIOUS}: {shipped[:3]}')
    # Later Sprint 6 commits changed documentation only; product paths equal the verified composition.
    composed = git('diff', '--name-only', SPRINT6_COMPOSITION, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(not composed, f'Released product differs from the verified Sprint 6 composition: {composed[:3]}')

    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(changed == METADATA, f'Release product/build delta must contain only {sorted(METADATA)}; found {sorted(changed)}')
    require(not git('ls-files', '--others', '--exclude-standard', '--', *PRODUCT_PATHS), 'Untracked product or build inputs')
    for path in METADATA:
        expected = git('show', f'{PRODUCT}:{path}').replace(PREVIOUS_LABEL, LABEL).replace(PREVIOUS, VERSION)
        require((ROOT / path).read_text(encoding='utf-8-sig') == expected, f'Unexpected release version edit in {path}')
    info = json.loads((ROOT / INFO).read_text(encoding='utf-8'))
    require(info['Id'] == 'KingmakerGunslinger' and info['ManagerVersion'] == '0.31.1', 'UMM identity or minimum changed')

    previous = json.loads(git('show', f'{RELEASED}:{LEDGER}'))['entries']
    current = json.loads((ROOT / LEDGER).read_text(encoding='utf-8'))['entries']
    require(len(previous) == 7946 and current == previous, 'Released blueprint entries changed or were appended')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merges of the accepted Sprint 6 heads onto v{PREVIOUS}, shipped source '
          f'unchanged, {len(reviewed)} reviewed qualification inputs equal to the verified composition, three version files '
          f'and 7946 retained identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Tabletop closeout release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
