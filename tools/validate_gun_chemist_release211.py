"""Validate the version seal on the owner-approved Gun Chemist release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '669eace4de7676dfc5804da1871ee2b464f16183'  # PR #290 merge
REVIEWED = '6f5866eca56e32d349ee7abc47a19f3f561cd0db'  # exact PR #290 head
PREVIOUS_MASTER = '4c3ca4c170d0e0e9362fc0681ea37f7251fde309'
RELEASED = PREVIOUS_MASTER  # v0.0.210
VERSION = '0.0.211'
PREVIOUS = '0.0.210'
PREVIOUS_LABEL = PREVIOUS + '-gun-chemist'
LABEL = VERSION + '-gun-chemist-reloads'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
LEDGER_TEST = 'tests/KingmakerGunslinger.DomainTests/ExpandedSummoningSprint26Tests.cs'
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
RELEASED_ENTRIES = 8012
ADDED_ENTRIES = 1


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
    require(git('rev-parse', 'v0.0.210^{commit}').strip() == RELEASED, 'Unexpected v0.0.210 source')
    require(git('diff', '--name-only', '9e3e2a5cd01e6cfdc4be5be6fbd4c3cf60d4fbee', PRODUCT, '--',
                'src', 'tests', 'assets', 'assets-source', 'blueprints') == '', 'Product differs from tested C3')
    require(git('merge-base', '--is-ancestor', PRODUCT, 'HEAD') == '', 'Missing Gun Chemist merge')
    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    allowed = METADATA | {LEDGER_TEST}
    require(changed == allowed, f'Release delta must contain exactly {sorted(allowed)}; found {sorted(changed)}')
    # Historical append-only tests share the Gun Chemist block size. Permit only the new menu entry.
    original = git('show', f'{PRODUCT}:{LEDGER_TEST}')
    before = 'GunChemistLedgerIdentityCount = 8 + 12 + 2 + 8 + 22 + 3; // E3:'
    after = 'GunChemistLedgerIdentityCount = 8 + 12 + 2 + 8 + 22 + 3 + 1; // +1 Craft Ammunition menu (PR #290). E3:'
    require(original.count(before) == 1 and
            (ROOT / LEDGER_TEST).read_text(encoding='utf-8-sig') == original.replace(before, after),
            'Unexpected change outside the crafting menu ledger count')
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
    print(f'v{VERSION} source validation passed for PR #290, three version files, exact ledger test update, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Gun Chemist release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
