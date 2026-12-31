"""Validate the version seal on the owner-approved performance release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = 'bfa1090a6518b9b006ddb6ea8ab914bfd60a026f'  # v0.0.222
# Every merge on master since v0.0.222, oldest first: pull request, merge, merged head.
MERGES = (
    ('#329', 'be08c193bb2835bc960f8fce60a7a1c27a63b58d', '4ac9ac9a1a6cf027f5ca33b2e08e5b6744524bc0'),
)
PRODUCT = MERGES[-1][1]
PRODUCT_TREE = 'cebf7427f38b7afc4b4ffb1f420638a95982591e'  # identical to the tree of the merged #329 head
VERSION = '0.0.223'
PREVIOUS = '0.0.222'
PREVIOUS_LABEL = PREVIOUS + '-localized-builds-fighter-firearms'
LABEL = VERSION + '-fewer-pauses'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8035


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.222^{commit}').strip() == RELEASED, 'Unexpected v0.0.222 source')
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
        print(f'Performance release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
