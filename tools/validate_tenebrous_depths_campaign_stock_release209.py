"""Validate the version seal on the owner-approved Tenebrous Depths campaign stock release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'f9873c878cb915dbaae94a7abb2609df283f7885'          # PR #280 merge
REVIEWED = 'dfc89b3ad00d59c30ee6a2ef5d658d22de502da4'         # owner-approved PR head
PREVIOUS_MASTER = '0784fcd76f609503ec6f47939047362eb8388e83'  # PR #278 merge (manifest size fix)
RELEASED = '12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972'         # v0.0.208 release
VERSION = '0.0.209'
PREVIOUS = '0.0.208'
PREVIOUS_LABEL = PREVIOUS + '-moonlit-fork-placement'
LABEL = VERSION + '-tenebrous-depths-campaign-stock'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# PR #278: manifest size read from the open stream. PR #280: campaign Honest Guy stock, its runtime observers.
# No asset, blueprint ledger or script changed.
REVIEWED_PRODUCT_PATHS = {
    'src/KingmakerGunslinger/Blueprints/BlueprintManifest.cs',
    'src/KingmakerGunslinger/Blueprints/BeneathStolenLandsVendorBlueprints.cs',
    'src/KingmakerGunslinger/Blueprints/EasternWeaponCampaignBlueprints.cs',
    'src/KingmakerGunslinger/Blueprints/ElvenBranchedSpearCampaignBlueprints.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs',
}
# Neither change adds a blueprint identity.
RELEASED_ENTRIES = 7957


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
    require(git('merge-base', '--is-ancestor', RELEASED, PREVIOUS_MASTER) == '', 'v0.0.208 is not an ancestor')
    reviewed = set(git('diff', '--name-only', '--no-renames', RELEASED, PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(reviewed == REVIEWED_PRODUCT_PATHS,
            f'Reviewed product paths differ from the approved change: {sorted(reviewed ^ REVIEWED_PRODUCT_PATHS)[:3]}')

    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(changed == METADATA, f'Release product/build delta must contain only {sorted(METADATA)}; found {sorted(changed)}')
    require(not git('ls-files', '--others', '--exclude-standard', '--', *PRODUCT_PATHS), 'Untracked product or build inputs')
    for path in METADATA:
        expected = git('show', f'{PRODUCT}:{path}').replace(PREVIOUS_LABEL, LABEL).replace(PREVIOUS, VERSION)
        require((ROOT / path).read_text(encoding='utf-8-sig') == expected, f'Unexpected release version edit in {path}')
    info = json.loads((ROOT / INFO).read_text(encoding='utf-8'))
    require(info['Id'] == 'KingmakerGunslinger' and info['ManagerVersion'] == '0.31.1', 'UMM identity or minimum changed')

    previous = json.loads(git('show', f'{RELEASED}:{LEDGER}'))['entries']
    current = json.loads((ROOT / LEDGER).read_text(encoding='utf-8'))['entries']
    require(len(previous) == RELEASED_ENTRIES and current == previous,
            'Released blueprint entries changed, were reordered, or an identity was added')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the accepted PR head ({len(reviewed)} reviewed '
          f'product paths), three version files, {RELEASED_ENTRIES} identities retained and none added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Tenebrous Depths campaign stock release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
