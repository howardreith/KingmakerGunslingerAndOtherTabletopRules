"""Validate the version seal on the owner-approved Mounted Combat version release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = 'f63f368abf51a3d1e55b40d8b6feefbe2d0a160d'  # v0.0.220
# Every merge on master since v0.0.220, oldest first: pull request, merge, merged head.
MERGES = (
    ('#325', 'c63671ca6cfc00bdcbcea13d3863a83bf26a5caa', 'eb99e91d1a3738246ad8e85a0e2828fce5e2a198'),
)
PRODUCT = MERGES[-1][1]
PRODUCT_TREE = 'cf643c56b3d618ebf2fda8f804d8cfa86dda01e0'  # identical to the tree of the tested #325 head
VERSION = '0.0.221'
PREVIOUS = '0.0.220'
PREVIOUS_LABEL = PREVIOUS + '-firearm-follow-up'
LABEL = VERSION + '-mounted-combat-versions'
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
    require(git('rev-parse', 'v0.0.220^{commit}').strip() == RELEASED, 'Unexpected v0.0.220 source')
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
    print(f'v{VERSION} source validation passed for {len(MERGES)} merged pull request, three version files '
          f'and {RELEASED_ENTRIES} unchanged identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Mounted Combat version release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
