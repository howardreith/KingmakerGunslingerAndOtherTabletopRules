"""Validate the version seal on the owner-approved dual-pistols release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'd72fe7d3721650c8610d9635f3257c63db00c872'          # PR #267 merge
REVIEWED = 'f83a3bfbeaf2e16c95e0d1f417666d3e0d3c666d'         # owner-accepted PR head (review archive + icon note)
ACCEPTED_SOURCE = '905fb2522330c76d88e969ad7a4eeed63d8f39fa'  # review round 10: ready_for_owner_review
PREVIOUS_MASTER = '92f3e0180050f8d7b08a844adff6865056444ff1'  # v0.0.204 release
RELEASED = PREVIOUS_MASTER
VERSION = '0.0.205'
PREVIOUS = '0.0.204'
PREVIOUS_LABEL = PREVIOUS + '-tabletop-closeout'
LABEL = VERSION + '-dual-pistols'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
REVIEWED_PRODUCT_PATH_COUNT = 194
PREVIOUS_ENTRIES = 7946
# The eleven identities the dual-pistols mission appends, in ledger order.
APPENDED = [
    ('KMG.Feats.QuickDraw', 'fb4768a7d0314e268a4ce0b3d2a1db4a'),
    ('KMG.Feats.AmateurGunslinger', 'c77c65ba2b6d46588d2d8455299c88a8'),
    ('KMG.Feats.ExtraGrit', 'b53c4d4da54f42609f6fd7b54eaafc76'),
    ('KMG.Feats.AmateurGunslinger.Exchange', '90eac1e1ef0e462f88ef9f54e2da7550'),
    ('KMG.Feats.AmateurGunslinger.ExchangeForExtraGrit', '2508f4c369f040ba8043fe829714fc9e'),
    ('KMG.Feats.AmateurGunslinger.KeepAmateur', 'a7e310b7bdbe46ef88b3bcb3f1a1996a'),
    ('KMG.Feats.GunTwirling', 'a915aabd17714a56b410de0dff7dad42'),
    ('KMG.Feats.GunTwirling.Feint', 'a2cf1686dcca4c5b925ad41622a0c63b'),
    ('KMG.Feats.GunTwirling.FeintTarget', '24a97d57a4514e0ca559e5cedaa06670'),
    ('KMG.DualPistols.OffHandSelectionMarker', '04433c7381224b71b6a81f10064773da'),
    ('KMG.DualPistols.UseOffHandPistol', '26d0af4308ca4a4c9a2c95913d909d39'),
]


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
    require(subprocess.call(['git', 'merge-base', '--is-ancestor', ACCEPTED_SOURCE, PRODUCT], cwd=ROOT) == 0,
            'The review-accepted source is missing from the release product')
    # After review acceptance only records changed: the product paths ship exactly as reviewed.
    after_review = git('diff', '--name-only', ACCEPTED_SOURCE, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(not after_review, f'Product paths changed after review acceptance: {after_review[:3]}')
    reviewed = git('diff', '--name-only', '--no-renames', RELEASED, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(len(reviewed) == REVIEWED_PRODUCT_PATH_COUNT,
            f'Expected {REVIEWED_PRODUCT_PATH_COUNT} reviewed product paths; found {len(reviewed)}')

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
    require(len(previous) == PREVIOUS_ENTRIES and current[:PREVIOUS_ENTRIES] == previous,
            'Released blueprint entries changed or were reordered')
    appended = [(entry.get('symbol'), entry.get('guid')) for entry in current[PREVIOUS_ENTRIES:]]
    require(appended == APPENDED, f'Unexpected appended identities: {appended}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the accepted PR head, product paths equal to the '
          f'review-accepted source ({len(reviewed)} paths), three version files, {PREVIOUS_ENTRIES} retained identities '
          f'and {len(APPENDED)} appended.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Dual-pistols release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
