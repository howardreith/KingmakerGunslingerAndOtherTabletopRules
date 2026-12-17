"""Validate the version seal on the owner-approved Gun Chemist release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'b865a501510c7f528bf7456d0bc963f46c806cc4'  # PR #296 merge
REVIEWED = '68c96c1b9a338e5e141b7a4a964820fa62fffc67'  # exact PR #296 head
PREVIOUS_MASTER = '87790292d9937a584dbab31a0fc6936e13aa8972'
RELEASED = PREVIOUS_MASTER  # v0.0.212
VERSION = '0.0.213'
PREVIOUS = '0.0.212'
PREVIOUS_LABEL = PREVIOUS + '-gun-chemist-full-attack'
LABEL = VERSION + '-gun-chemist-infusion'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
RELEASED_ENTRIES = 8013
ADDED_ENTRIES = 0


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, REVIEWED], 'Release product is not the approved merge of the accepted PR head')
    require(git('rev-parse', PRODUCT + '^{tree}') == git('rev-parse', REVIEWED + '^{tree}'),
            'Release product tree differs from the accepted PR head')
    require(git('rev-parse', 'v0.0.212^{commit}').strip() == RELEASED, 'Unexpected v0.0.212 source')
    require(git('diff', '--name-only', 'a0746900a8c7eb283dc21a4b3a4f14ce3fff8c5c', PRODUCT, '--',
                'src', 'tests', 'assets', 'assets-source', 'blueprints') == '', 'Product differs from tested C2')
    require(git('merge-base', '--is-ancestor', PRODUCT, 'HEAD') == '', 'Missing Gun Chemist merge')
    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(changed == METADATA, f'Unexpected release metadata delta {sorted(changed)}')
    require(not git('ls-files', '--others', '--exclude-standard', '--', *PRODUCT_PATHS), 'Untracked product or build inputs')
    for path in METADATA:
        expected = git('show', f'{PRODUCT}:{path}').replace(PREVIOUS_LABEL, LABEL).replace(PREVIOUS, VERSION)
        require((ROOT / path).read_text(encoding='utf-8-sig') == expected, f'Unexpected release version edit in {path}')
    info = json.loads((ROOT / INFO).read_text(encoding='utf-8'))
    require(info['Id'] == 'KingmakerGunslinger' and info['ManagerVersion'] == '0.31.1', 'UMM identity or minimum changed')

    previous = json.loads(git('show', f'{RELEASED}:{LEDGER}'))['entries']
    current = json.loads((ROOT / LEDGER).read_text(encoding='utf-8'))['entries']
    require(len(previous) == RELEASED_ENTRIES and current[:RELEASED_ENTRIES] == previous,
            'Released identities or order changed')
    require(len(current) == RELEASED_ENTRIES + ADDED_ENTRIES, 'Unexpected blueprint additions')
    require(current[-1]['symbol'] == 'KMG.GunChemist.CraftAmmunition' and
            current[-1]['guid'] == 'ad3bd5d24e5844d89181eb660efad9c2', 'Unexpected crafting menu identity')
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for PR #296, three version files, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Gun Chemist release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
