"""Validate the version seal on the owner-approved Tabletop follow-up Sprint 4 release source."""

import hashlib
import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '15f0d214fed28f80dee6de32b05b0b9c72b4f43c'        # PR #253 merge
REVIEWED = 'f14f4d111d251109d82bca905cbce8493bb3ede7'       # verified integration head
PREVIOUS_MASTER = '25e46a6da2927db66cdc9282078a9cb2575b65b5'  # v0.0.200 release
RELEASED = PREVIOUS_MASTER
SPRINT4_BASE = '832fdac4a3128a7b926ed1222acade78030f5a97'
SPRINT4_COMPOSITION = 'cc21edfc4008ae607cb6e4c1e23d9d1a3d1e62ab'  # mission section 7 verified source
SOURCES = {
    '251': '8d58d3ce34d869aebdbf386f9a0bb462662079e0',
    '247': '2cd9d699fd4c86e5aff971d2cd2ea884381f4efb',
    '246': '3b2349240820205f17cdcfe40f48a12f1fd1c68b',
    '249': '9a6d592f80956b0552066c720bc6e916d7f8aa43',
    '250': '81d6291a05f1dd89496728faa82e327b9e5b05c4',
}
VERSION = '0.0.201'
PREVIOUS = '0.0.200'
PREVIOUS_LABEL = PREVIOUS + '-turn-undead-positive-providers'
LABEL = VERSION + '-tabletop-followup-s4'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
PROJECT = 'src/KingmakerGunslinger/KingmakerGunslinger.csproj'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def blob(commit, path):
    listed = git('ls-tree', commit, '--', path).split()
    return listed[2] if listed else None


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, REVIEWED], 'Release product is not the approved merge of the reviewed integration head')
    require(git('rev-parse', PRODUCT + '^{tree}') == git('rev-parse', REVIEWED + '^{tree}'),
            'Release product tree differs from the verified integration head')
    for pr, source in SOURCES.items():
        require(subprocess.call(['git', 'merge-base', '--is-ancestor', source, PRODUCT], cwd=ROOT) == 0,
                f'Accepted Sprint 4 source #{pr} is missing from the release product')

    # Sprint 4 product paths ship exactly as verified in the combined composition. The project file
    # is the one path both v0.0.200 and Sprint 4 extended; it must keep every entry from each side.
    sprint4 = set(git('diff', '--name-only', '--no-renames', SPRINT4_BASE, SPRINT4_COMPOSITION, '--', *PRODUCT_PATHS).splitlines())
    master = set(git('diff', '--name-only', '--no-renames', SPRINT4_BASE, RELEASED, '--', *PRODUCT_PATHS).splitlines())
    require(sprint4 and sprint4 & master == {PROJECT}, f'Unexpected Sprint 4 / v0.0.200 overlap: {sorted(sprint4 & master)}')
    for path in sorted(sprint4 - {PROJECT}):
        require(blob(PRODUCT, path) == blob(SPRINT4_COMPOSITION, path), f'Released product differs from the verified Sprint 4 source: {path}')
    for path in sorted(master - {PROJECT}):
        require(blob(PRODUCT, path) == blob(RELEASED, path), f'Released product differs from v{PREVIOUS}: {path}')
    project = git('show', f'{PRODUCT}:{PROJECT}').splitlines()
    for side in (SPRINT4_COMPOSITION, RELEASED):
        missing = [line for line in git('show', f'{side}:{PROJECT}').splitlines() if '<Compile Include=' in line and line not in project]
        require(not missing, f'Project file lost compile entries from {side[:9]}: {missing[:3]}')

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

    for icon in ('bleeding-wound-hp', 'bleeding-wound-strength', 'bleeding-wound-dexterity', 'bleeding-wound-constitution'):
        path = f'assets/game/icons/{icon}.png'
        verified = hashlib.sha256(subprocess.check_output(['git', 'show', f'{SPRINT4_COMPOSITION}:{path}'], cwd=ROOT)).hexdigest()
        require(hashlib.sha256((ROOT / path).read_bytes()).hexdigest() == verified, f'Sprint 4 icon bytes changed: {icon}')
    for icon in ('turn-undead-feat', 'turn-undead-action'):
        path = f'assets/game/icons/{icon}.png'
        released = hashlib.sha256(subprocess.check_output(['git', 'show', f'{RELEASED}:{path}'], cwd=ROOT)).hexdigest()
        require(hashlib.sha256((ROOT / path).read_bytes()).hexdigest() == released, f'Released icon bytes changed: {icon}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the verified integration head, five accepted Sprint 4 sources, '
          f'{len(sprint4)} Sprint 4 and {len(master)} v{PREVIOUS} product paths, three version files, 7946 retained identities, '
          'four Sprint 4 icons and two released Turn icons.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Tabletop follow-up Sprint 4 release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
