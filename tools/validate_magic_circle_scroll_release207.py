"""Validate the version seal on the owner-approved Magic Circle scroll activation release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '14fad54aca74857502c19ad39e81bb6ef82e5130'          # PR #274 merge
REVIEWED = '924c4274a430580bb55f0b70fd885a1d95ce5005'         # owner-approved PR head (review records archived)
ACCEPTED_SOURCE = '6b80b5592488587580e57864bc75d302fbb56f68'  # candidate mc-fix3: the natively verified product source
PREVIOUS_MASTER = '90947fde6e7b4bf5099bf5c18df22d0bab38f40e'  # v0.0.206 release
RELEASED = PREVIOUS_MASTER
VERSION = '0.0.207'
PREVIOUS = '0.0.206'
PREVIOUS_LABEL = PREVIOUS + '-pistolero-repairs'
LABEL = VERSION + '-magic-circle-scrolls'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# What the package is built from. The repair's later commits changed the loader-compat probe, its session
# definitions and records only; under the product paths that is one session definition.
PACKAGED_PATHS = ('src', 'assets', 'assets-source', 'blueprints', INFO, PROPS)
SESSION_DEFINITIONS = 'scripts/compatibility/loader-compat/sessions/'
# Three source files (the guard, its identity list and the project entry) and thirteen session definitions.
REVIEWED_PRODUCT_PATH_COUNT = 16
# The repair adds no blueprint identity.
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
    # After the verified candidate the packaged inputs did not change: they ship exactly as verified.
    packaged = git('diff', '--name-only', ACCEPTED_SOURCE, PRODUCT, '--', *PACKAGED_PATHS).splitlines()
    require(not packaged, f'Packaged inputs changed after the verified candidate: {packaged[:3]}')
    later = git('diff', '--name-only', ACCEPTED_SOURCE, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(all(path.startswith(SESSION_DEFINITIONS) for path in later),
            f'A product path other than a session definition changed after the verified candidate: {later[:3]}')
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
    print(f'v{VERSION} source validation passed: approved merge of the accepted PR head, packaged inputs equal to the '
          f'natively verified source ({len(reviewed)} reviewed product paths), three version files, {RELEASED_ENTRIES} '
          f'identities retained and none added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Magic Circle scroll release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
