"""Validate the version seal on the owner-approved Toxicant / Gun Chemist release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = '57ab042b63819c31710f8c183d2f06658909d005'  # v0.0.218
PRODUCT = 'f688fa45ba2825bfe42e1a20375e9743dddf8869'  # the merge of #322, the only one since v0.0.218
PRODUCT_HEAD = 'dd4ecb8041875e72bc10b7b22c7dd7ee8856b537'  # the approved head
PRODUCT_TREE = '2e572f1d861c420d52727df160908061f6740ba4'  # identical to the tree of the approved head
VERSION = '0.0.219'
PREVIOUS = '0.0.218'
PREVIOUS_LABEL = PREVIOUS + '-summon-portraits'
LABEL = VERSION + '-toxicant-gun-chemist'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8033
ADDED = ('KMG.GunChemist.Toxicant.Archetype', '31dd614828d00b851922618cbfb7c02d')


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.218^{commit}').strip() == RELEASED, 'Unexpected v0.0.218 source')
    require(git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:] == [RELEASED, PRODUCT_HEAD],
            'Expected the approved PR #322 merge')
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
    require(len(previous) == RELEASED_ENTRIES and current[:RELEASED_ENTRIES] == previous,
            'Released identities or order changed')
    require([(entry['symbol'], entry['guid']) for entry in current[RELEASED_ENTRIES:]] == [ADDED],
            'Unexpected added identities')
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for pull request #322, three version files, '
          f'{RELEASED_ENTRIES} unchanged identities and one addition.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Toxicant / Gun Chemist release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
