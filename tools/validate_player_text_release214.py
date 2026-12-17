"""Validate the version seal on the owner-approved player-text release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '3bd54ed6ee3a6451f4941698cef2940e3deb9712'  # PR #295 merge
REVIEWED = '2375e48e6639ac82b10908443c7bb2554393f262'  # exact PR #295 head
PREVIOUS_MASTER = 'cdae2395c1c4fb3c1322236f2b85f0255492efe9'
RELEASED = PREVIOUS_MASTER  # v0.0.213
VERSION = '0.0.214'
PREVIOUS = '0.0.213'
PREVIOUS_LABEL = PREVIOUS + '-gun-chemist-infusion'
LABEL = VERSION + '-player-text'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
# Test-only release-branch commit: six source-text contracts outside the focused
# review filter still named the wording PR #295 replaced. Behaviour is unchanged.
TEST_CONTRACTS = {
    'tests/KingmakerGunslinger.DomainTests/' + name for name in (
        'ModelDVendorTests.cs', 'BrownFurArchetypePlanTests.cs', 'TeleportationBlueprintContractTests.cs',
        'FirearmFeatIconTests.cs', 'Program.cs', 'Sprint29Tests.cs')
}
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
    require(git('rev-parse', 'v0.0.213^{commit}').strip() == RELEASED, 'Unexpected v0.0.213 source')
    require(git('merge-base', '--is-ancestor', PRODUCT, 'HEAD') == '', 'Missing player-text merge')
    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(changed == METADATA | TEST_CONTRACTS, f'Unexpected release metadata delta {sorted(changed)}')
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
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for PR #295, three version files, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Player-text release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
