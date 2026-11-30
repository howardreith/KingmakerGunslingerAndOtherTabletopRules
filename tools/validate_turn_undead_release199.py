"""Validate the version seal on the owner-approved Turn Undead release source."""

import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'c893e8f3330bc875f38374d05becfa7da15db099'
ARCHIVE = 'e457ddb16dd7558c6277b77ab0913b33b1971589'
RELEASED = '7fec1d61d2c3234f7c5d1c51c7bbf8bc8cd7c4a2'
VERSION = '0.0.199'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    require(not git('diff', '--name-only', ARCHIVE, PRODUCT), 'Merged product differs from the reviewed archive tree')
    product_paths = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
    changed = set(git('diff', '--name-only', PRODUCT, '--', *product_paths).splitlines())
    require(changed == METADATA, f'Release product/build delta must contain only {sorted(METADATA)}; found {sorted(changed)}')
    require(not git('ls-files', '--others', '--exclude-standard', '--', *product_paths), 'Untracked product or build inputs')
    for path in METADATA:
        expected = git('show', f'{PRODUCT}:{path}').replace('0.0.198-gunslinger-remediation-sprint7', VERSION + '-turn-undead')
        expected = expected.replace('0.0.198', VERSION)
        require((ROOT / path).read_text(encoding='utf-8-sig') == expected, f'Unexpected release version edit in {path}')
    info = json.loads((ROOT / INFO).read_text(encoding='utf-8'))
    require(info['Id'] == 'KingmakerGunslinger' and info['ManagerVersion'] == '0.31.1', 'UMM identity or minimum changed')

    previous = json.loads(git('show', f'{RELEASED}:{LEDGER}'))['entries']
    current = json.loads((ROOT / LEDGER).read_text(encoding='utf-8'))['entries']
    added = current[len(previous):]
    require(len(previous) == 7935 and current[:len(previous)] == previous, 'Previously released blueprint entries changed')
    require(len(added) == 11 and all(row['symbol'].startswith('KMG.Feats.TurnUndead.') for row in added),
            'Expected only the eleven new Turn Undead identities')
    require(all(re.fullmatch(r'[0-9a-f]{32}', row['guid']) for row in current), 'Invalid blueprint GUID')
    for key in ('guid', 'symbol'):
        require(len({row[key] for row in current}) == len(current), f'Duplicate blueprint {key}')

    exports = {
        'turn-undead-feat': 'b210edd2022830277de7d3777e45d4403aee17ace1bc7a5656869a48a5a9610d',
        'turn-undead-action': 'c65c5052a355649be1d13ca27e3637d11002cfd452680892a19b38a1b4a26e07',
    }
    for icon, expected in exports.items():
        path = ROOT / 'assets/game/icons' / (icon + '.png')
        require(hashlib.sha256(path.read_bytes()).hexdigest() == expected, f'Rendered icon bytes changed: {icon}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: reviewed product/build inputs, three version files, 7935 retained and 11 new identities, two accepted exports.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Turn Undead release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
