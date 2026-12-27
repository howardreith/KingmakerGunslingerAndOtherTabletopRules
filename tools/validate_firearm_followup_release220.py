"""Validate the version seal on the owner-approved firearm follow-up and mounted Black Tentacles release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = '8b2d8e8bcb3e38464b0f453113057171f49ef1bc'  # v0.0.219
# Every merge on master since v0.0.219, oldest first: pull request, merge, merged head.
MERGES = (
    ('#321', '14eeb22534698a5091b16341385663ecce7455a2', 'b2c9e2b7f1fda018e9665c99f04f5af8094ab07f'),
    ('#320', '6521122769b8bff162d7b56f7d1a7928e78fd09b', '18b1c7d4651aa6cb20b0baa3c3d762b8a7b7606b'),
)
PRODUCT = MERGES[-1][1]
PRODUCT_TREE = 'a2888a61888b9ea543db0b11648d83f6eb9286cf'  # identical to the tree of the tested #320 head
VERSION = '0.0.220'
PREVIOUS = '0.0.219'
PREVIOUS_LABEL = PREVIOUS + '-toxicant-gun-chemist'
LABEL = VERSION + '-firearm-follow-up'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8034


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.219^{commit}').strip() == RELEASED, 'Unexpected v0.0.219 source')
    previous_merge = RELEASED
    for pull_request, merge, head in MERGES:
        parents = git('rev-list', '--parents', '-n', '1', merge).split()[1:]
        require(parents == [previous_merge, head], f'Expected the approved PR {pull_request} merge')
        previous_merge = merge
    for revision in (PRODUCT, MERGES[-1][2]):
        require(git('rev-parse', revision + '^{tree}').strip() == PRODUCT_TREE, 'Unexpected merged tree')
    require(git('merge-base', '--is-ancestor', PRODUCT, 'HEAD') == '', 'Missing the merged product')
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
    require(len(previous) == RELEASED_ENTRIES and current == previous, 'Released identities or order changed')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for {len(MERGES)} merged pull requests, three version files '
          f'and {RELEASED_ENTRIES} unchanged identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Firearm follow-up release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
