"""Validate the version seal on the owner-approved Gun Chemist release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '8349ccc724169c40367d24c0aa1aac3ceacc6d63'  # PR #293 merge
REVIEWED = '67429d62ae0849031d18014c575afd0ad88f20f9'  # exact PR #293 head
PREVIOUS_MASTER = '5f4024be8b69d4dad5097c3560758a25286e9f1c'
RELEASED = PREVIOUS_MASTER  # v0.0.211
VERSION = '0.0.212'
PREVIOUS = '0.0.211'
PREVIOUS_LABEL = PREVIOUS + '-gun-chemist-reloads'
LABEL = VERSION + '-gun-chemist-full-attack'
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
    require(git('rev-parse', 'v0.0.211^{commit}').strip() == RELEASED, 'Unexpected v0.0.211 source')
    require(git('diff', '--name-only', '42d2255cc5a0cbfcbc6a267c73510b52a7cd93e9', PRODUCT, '--',
                'src', 'tests', 'assets', 'assets-source', 'blueprints') == '', 'Product differs from tested C1')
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
    print(f'v{VERSION} source validation passed for PR #293, three version files, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Gun Chemist release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
