"""Validate the version seal on the owner-approved Moonlit Fork placement release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '81ac2bc51839b853a66d9b5213037064471ce6df'          # PR #276 merge
REVIEWED = 'befe5e0e03f74d8b3ee9d9efd185757cb7702ec8'         # owner-approved PR head
PREVIOUS_MASTER = '0c3df498cce353fe9f3e5cd35c12d93f586e61b4'  # v0.0.207 release
RELEASED = PREVIOUS_MASTER
VERSION = '0.0.208'
PREVIOUS = '0.0.207'
PREVIOUS_LABEL = PREVIOUS + '-magic-circle-scrolls'
LABEL = VERSION + '-moonlit-fork-placement'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# The placement, its former-source record, the reconciliation policy and patch, the project entries, the native
# reference contract and the weapon route map. No asset, blueprint ledger or script changed.
REVIEWED_PRODUCT_PATHS = {
    'src/KingmakerGunslinger/Acquisition/CampaignWeaponNativeReference.cs',
    'src/KingmakerGunslinger/Acquisition/RelocatedLootReconciliationPatch.cs',
    'src/KingmakerGunslinger/Acquisition/RelocatedLootReconciliationPolicy.cs',
    'src/KingmakerGunslinger/Blueprints/ElvenBranchedSpearCampaignBlueprints.cs',
    'src/KingmakerGunslinger/KingmakerGunslinger.csproj',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.WeaponRoutes.cs',
}
# The move adds no blueprint identity.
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
        print(f'Moonlit Fork placement release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
