"""Validate the version seal on the owner-approved Pistolero playtest repairs release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '482413eca2d72b0e033f86ae355dbdfbbd67ab2f'          # PR #269 merge
REVIEWED = '18ec76acf8c9018c901aceb7e63572cd2d758dd5'         # owner-approved PR head (c14 record)
ACCEPTED_SOURCE = 'b5ceab3bf6bfb4126ea88c181358a23a52978345'  # candidate c14: the natively verified product source
PREVIOUS_MASTER = '7180aaff2ad62064184e39dfc29cbd55c5373607'  # v0.0.205 release
RELEASED = PREVIOUS_MASTER
VERSION = '0.0.206'
PREVIOUS = '0.0.205'
PREVIOUS_LABEL = PREVIOUS + '-dual-pistols'
LABEL = VERSION + '-pistolero-repairs'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
REVIEWED_PRODUCT_PATH_COUNT = 57
# The repairs add no blueprint identity: Amateur Gunslinger and its trade stay registered (hidden) for saves.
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
    require(subprocess.call(['git', 'merge-base', '--is-ancestor', ACCEPTED_SOURCE, PRODUCT], cwd=ROOT) == 0,
            'The natively verified source is missing from the release product')
    # After the verified candidate only records changed: the product paths ship exactly as verified.
    after_review = git('diff', '--name-only', ACCEPTED_SOURCE, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(not after_review, f'Product paths changed after the verified candidate: {after_review[:3]}')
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
    require(len(previous) == RELEASED_ENTRIES and current == previous,
            'Released blueprint entries changed, were reordered, or an identity was added')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the accepted PR head, product paths equal to the '
          f'natively verified source ({len(reviewed)} paths), three version files, {RELEASED_ENTRIES} identities '
          f'retained and none added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Pistolero repairs release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
