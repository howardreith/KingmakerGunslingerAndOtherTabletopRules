"""Validate the version seal on the owner-approved heirloom weapon, polymorph and firearm repair release."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
RELEASED = '5b39a96c47ad90a4b83f13f92bcece7efe36f860'  # v0.0.216
# Every merge on master since v0.0.216, oldest first: pull request, merge, merged head.
MERGES = (
    ('#305', 'c8171700f4cd1fb744dcc7be669ff62bf6c83848', 'fca3f110b8ab557c9643971fe41074610adf1643'),
    ('#306', '8341747eaf3b30f17cd6a2dd8c9b2c8229ac9796', 'a2a14ae21a4e8029282a997dbf873da8a494ee55'),
    ('#307', 'b2cfce6a86f9b5b78d0c7004dfb66823695b4257', 'e53692b9bb776d15ad47df0883c847872d0ec82a'),
    ('#315', 'dbc4d0d6078242748671f114a921fcc56436a9d8', '4bddffa5cf3a5644de6f1d1c2e358d006a50778d'),
    ('#308', '2d901aac2c4a66ee3fedc8aee741787b917f18ba', '9f691b186b9b1fe16a401bf02e0807fb978988dc'),
    ('#316', 'a3e1aae3429b39b5553771a3eb1f312b231e334d', '1286bed66aa58ea158553d85288641121786118f'),
)
PRODUCT = MERGES[-1][1]
PRODUCT_TREE = 'd9073bd6fef7c638492ba9db2b64c46ef2fd401d'  # independently computed with git merge-tree
VERSION = '0.0.217'
PREVIOUS = '0.0.216'
PREVIOUS_LABEL = PREVIOUS + '-black-tentacles'
LABEL = VERSION + '-heirloom-weapons'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8023
ADDED_ENTRIES = 10
ADDED_FAMILIES = ('KMG.Traits.HeirloomWeapon.Katana.', 'KMG.Traits.HeirloomWeapon.ElvenBranchedSpear.')


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(git('rev-parse', 'v0.0.216^{commit}').strip() == RELEASED, 'Unexpected v0.0.216 source')
    previous_merge = RELEASED
    for pull_request, merge, head in MERGES:
        parents = git('rev-list', '--parents', '-n', '1', merge).split()[1:]
        require(parents == [previous_merge, head], f'Expected the approved PR {pull_request} merge')
        previous_merge = merge
    require(git('rev-parse', PRODUCT + '^{tree}').strip() == PRODUCT_TREE, 'Unexpected merged tree')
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
    require(len(current) == RELEASED_ENTRIES + ADDED_ENTRIES, 'Unexpected blueprint additions')
    require(all(entry['symbol'].startswith(ADDED_FAMILIES) for entry in current[RELEASED_ENTRIES:]),
            'Unexpected blueprint family')
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for {len(MERGES)} merged pull requests, three version files, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Heirloom weapon release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
