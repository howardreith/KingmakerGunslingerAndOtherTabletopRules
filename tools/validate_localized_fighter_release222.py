"""Validate the version seal on the owner-approved localized builds and Fighter firearms release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = 'e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4'  # v0.0.221
# Every merge on master since v0.0.221, oldest first: pull request, merge, merged head.
MERGES = (
    ('#328', 'd00c98f9ddacded8150727d465df21b880f64bf9', '5715c625ae2de773d1b0ff6a0ddc5152b353b62c'),
    ('#327', 'b281aa38e30fc3ff49cbc164b03b4addf5f35d1f', '91c0e4a658ad5835e9ce83937c981e10ba38fe98'),
)
PRODUCT = MERGES[-1][1]
PRODUCT_TREE = '46a27829f8149e2b8a8dba64a5bd506c2784dfd3'  # identical to the tree of the merged #327 head
VERSION = '0.0.222'
PREVIOUS = '0.0.221'
PREVIOUS_LABEL = PREVIOUS + '-mounted-combat-versions'
LABEL = VERSION + '-localized-builds-fighter-firearms'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8034
NEW_ENTRIES = [('KMG.Feats.FighterWeaponTrainingFirearms', 'f47b94d0eb924f21a4c536e584739edf')]


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.221^{commit}').strip() == RELEASED, 'Unexpected v0.0.221 source')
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
    require(len(previous) == RELEASED_ENTRIES and current[:RELEASED_ENTRIES] == previous, 'Released identities or order changed')
    require([(entry['symbol'], entry['guid']) for entry in current[RELEASED_ENTRIES:]] == NEW_ENTRIES, 'Unexpected new identities')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for {len(MERGES)} merged pull requests, three version files '
          f'and {RELEASED_ENTRIES} unchanged and {len(NEW_ENTRIES)} new identity.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Localized builds and Fighter firearms release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
