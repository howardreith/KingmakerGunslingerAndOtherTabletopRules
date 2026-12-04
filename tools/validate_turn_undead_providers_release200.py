"""Validate the version seal on the owner-approved Turn Undead positive-provider release source."""

import hashlib
import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'e6b236487c039bd90db695687ecc6f26c1c8e0c5'
REVIEWED = 'f22d9688a2b73fdbf232b4d3996463abe475cece'
PREVIOUS_MASTER = '832fdac4a3128a7b926ed1222acade78030f5a97'
RELEASED = 'e53e56e4db3b833af72284f211b32634c9328db2'
VERSION = '0.0.200'
PREVIOUS = '0.0.199'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def blob(commit, path):
    return git('rev-parse', f'{commit}:{path}').strip()


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, REVIEWED], 'Release product is not the approved merge of the reviewed head')

    # The reviewed provider change ships exactly as reviewed, beside the
    # separately merged master work that it does not touch.
    reviewed = set(git('diff', '--name-only', RELEASED, REVIEWED, '--', *PRODUCT_PATHS).splitlines())
    master = set(git('diff', '--name-only', RELEASED, PREVIOUS_MASTER, '--', *PRODUCT_PATHS).splitlines())
    require(reviewed and not reviewed & master, 'Reviewed and master product changes overlap')
    for path in sorted(reviewed):
        exists = path in git('ls-tree', '-r', '--name-only', PRODUCT, '--', path).splitlines()
        if exists:
            require(blob(PRODUCT, path) == blob(REVIEWED, path), f'Merged product differs from the reviewed head: {path}')
        else:
            require(path not in git('ls-tree', '-r', '--name-only', REVIEWED, '--', path).splitlines(),
                    f'Reviewed product path missing from the merge: {path}')

    changed = set(git('diff', '--name-only', PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(changed == METADATA, f'Release product/build delta must contain only {sorted(METADATA)}; found {sorted(changed)}')
    require(not git('ls-files', '--others', '--exclude-standard', '--', *PRODUCT_PATHS), 'Untracked product or build inputs')
    for path in METADATA:
        expected = git('show', f'{PRODUCT}:{path}').replace(PREVIOUS + '-turn-undead', VERSION + '-turn-undead-positive-providers')
        expected = expected.replace(PREVIOUS, VERSION)
        require((ROOT / path).read_text(encoding='utf-8-sig') == expected, f'Unexpected release version edit in {path}')
    info = json.loads((ROOT / INFO).read_text(encoding='utf-8'))
    require(info['Id'] == 'KingmakerGunslinger' and info['ManagerVersion'] == '0.31.1', 'UMM identity or minimum changed')

    previous = json.loads(git('show', f'{RELEASED}:{LEDGER}'))['entries']
    current = json.loads((ROOT / LEDGER).read_text(encoding='utf-8'))['entries']
    require(len(previous) == 7946 and current == previous, 'Released blueprint entries changed or were appended')

    for icon in ('turn-undead-feat', 'turn-undead-action'):
        path = f'assets/game/icons/{icon}.png'
        released = hashlib.sha256(subprocess.check_output(['git', 'show', f'{RELEASED}:{path}'], cwd=ROOT)).hexdigest()
        require(hashlib.sha256((ROOT / path).read_bytes()).hexdigest() == released, f'Released icon bytes changed: {icon}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the reviewed head, {len(reviewed)} reviewed product paths, '
          'three version files, 7946 retained identities, two released Turn icons.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Turn Undead provider release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
