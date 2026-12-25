"""Validate the version seal on the owner-approved summon portrait release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = 'b7b3d59489b6c4962be7cd04e2b1f566502751a4'  # v0.0.217
PRODUCT = '2094502ce6595f736c2e9dc099092e50c4843076'  # the merge of #318, the only one since v0.0.217
PRODUCT_HEAD = '13109786c97d2bbc37e71dc8d28a7782a83383ec'  # the approved head
PRODUCT_TREE = 'd95d0a9f90ad7af34bb361dcaebc8e0425be8eca'  # identical to the tree of the approved head
VERSION = '0.0.218'
PREVIOUS = '0.0.217'
PREVIOUS_LABEL = PREVIOUS + '-heirloom-weapons'
LABEL = VERSION + '-summon-portraits'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8033


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.217^{commit}').strip() == RELEASED, 'Unexpected v0.0.217 source')
    require(git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:] == [RELEASED, PRODUCT_HEAD],
            'Expected the approved PR #318 merge')
    for revision in (PRODUCT, PRODUCT_HEAD):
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
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for pull request #318, three version files and '
          f'{RELEASED_ENTRIES} unchanged identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Summon portrait release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
