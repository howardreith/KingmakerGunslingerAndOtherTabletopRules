"""Validate the version seal on the owner-approved Turn Undead tooltip and cast-name cleanup release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = 'e8efcc99cff6cbad431bd46da3df86fbf09ce7e6'         # PR #256 merge
REVIEWED = '80134b5f67ec13dd470457e7e86e587086f3645c'        # owner-reviewed head
PREVIOUS_MASTER = '6b0613e52d51d14821f7ec2ebf77cf80e22488b9'  # v0.0.201 publication record
RELEASED = '2e97c941d44f230c2ba2a64b60514b2167e4686d'         # v0.0.201 release source
VERSION = '0.0.202'
PREVIOUS = '0.0.201'
PREVIOUS_LABEL = PREVIOUS + '-tabletop-followup-s4'
LABEL = VERSION + '-turn-undead-ui'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# The reviewed change may touch only these product/build paths relative to the v0.0.201 publication.
REVIEWED_PRODUCT_PATHS = {
    'src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs',
    'src/KingmakerGunslinger/TurnUndead/TurnUndeadChannelProviders.cs',
    'src/KingmakerGunslinger/TurnUndead/TurnUndeadRules.cs',
    'scripts/compatibility/loader-compat/sessions/turn-undead-ui-cleanup.json',
}


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, REVIEWED], 'Release product is not the approved merge of the reviewed head')
    require(git('rev-parse', PRODUCT + '^{tree}') == git('rev-parse', REVIEWED + '^{tree}'),
            'Release product tree differs from the reviewed head')
    require(subprocess.call(['git', 'merge-base', '--is-ancestor', RELEASED, PRODUCT], cwd=ROOT) == 0,
            'The v0.0.201 release source is missing from the release product')

    reviewed = set(git('diff', '--name-only', '--no-renames', PREVIOUS_MASTER, PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(reviewed == REVIEWED_PRODUCT_PATHS, f'Unexpected reviewed product paths: {sorted(reviewed ^ REVIEWED_PRODUCT_PATHS)}')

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
    require(len(previous) == 7946 and current == previous, 'Released blueprint entries changed or were appended')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed: approved merge of the reviewed head, {len(reviewed)} reviewed product paths, '
          'three version files and 7946 retained identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Turn Undead UI cleanup release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
