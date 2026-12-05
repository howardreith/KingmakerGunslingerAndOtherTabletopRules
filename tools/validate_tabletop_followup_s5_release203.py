"""Validate the version seal on the owner-approved Tabletop follow-up Sprint 5 release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '56e71652b0d26a5b401ee030eead522196e59595'          # PR #262 merge
REVIEWED = '7dcdf720e3e57c90e2e3f02dbd2c09202d839248'         # owner-accepted integration head
PREVIOUS_MASTER = '865000868bb76ccd6275e271b05988524db596e9'  # v0.0.202 release
RELEASED = PREVIOUS_MASTER
SPRINT5_COMPOSITION = '3ad1bf465977576f4738ceab140116195d6f6e78'  # verified combined source (full suite 3299/3299)
SOURCES = {
    '258': '645bd679db71c3418c1ea94137974906699ed7fa',
    '259': 'cb98d905c9420e8b774b8b33edea6915836c849d',
    '261': '5f862e9bc3dad501f17c9122e450bfd431bb0d5b',
    '260': '3f5b40540270dcf1930097bf6318362b5ab4ea62',
}
VERSION = '0.0.203'
PREVIOUS = '0.0.202'
PREVIOUS_LABEL = PREVIOUS + '-turn-undead-ui'
LABEL = VERSION + '-tabletop-followup-s5'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'assets', 'assets-source', 'blueprints', 'scripts', INFO, PROPS)
# The accepted Sprint 5 sources may touch only these product/build paths relative to v0.0.202.
REVIEWED_PRODUCT_PATHS = {
    'src/KingmakerGunslinger/Assets/PteranodonAssetRuntime.Infernal36.cs',
    'src/KingmakerGunslinger/KingmakerGunslinger.csproj',
    'src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningNativeProfilePolicy.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonPlaytestR6Presentation.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.TabletopS5Babau.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.TabletopS5CrowdHover.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.TabletopS5Flyers.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.TabletopS5Locomotion.cs',
    'src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.TabletopS5SummonLedger.cs',
    'src/KingmakerGunslinger/RuntimeTesting/TabletopS5SummonOwnershipPolicy.cs',
    'src/KingmakerGunslinger/Summoning/BabauReadabilityPolicy.cs',
    'src/KingmakerGunslinger/Summoning/SalamanderHumanVisualAttachment.cs',
    'src/KingmakerGunslinger/Summoning/SalamanderTailAction.cs',
    'src/KingmakerGunslinger/Summoning/SalamanderTailGait.cs',
    'src/KingmakerGunslinger/Summoning/SalamanderTailTrail.cs',
}


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, REVIEWED], 'Release product is not the approved merge of the accepted integration head')
    require(git('rev-parse', PRODUCT + '^{tree}') == git('rev-parse', REVIEWED + '^{tree}'),
            'Release product tree differs from the accepted integration head')
    for pr, source in SOURCES.items():
        require(subprocess.call(['git', 'merge-base', '--is-ancestor', source, PRODUCT], cwd=ROOT) == 0,
                f'Accepted Sprint 5 source #{pr} is missing from the release product')

    reviewed = set(git('diff', '--name-only', '--no-renames', RELEASED, PRODUCT, '--', *PRODUCT_PATHS).splitlines())
    require(reviewed == REVIEWED_PRODUCT_PATHS, f'Unexpected reviewed product paths: {sorted(reviewed ^ REVIEWED_PRODUCT_PATHS)}')
    # The product paths ship exactly as verified in the combined composition (the accepted head adds only the packet).
    composed = git('diff', '--name-only', SPRINT5_COMPOSITION, PRODUCT, '--', *PRODUCT_PATHS).splitlines()
    require(not composed, f'Released product differs from the verified Sprint 5 composition: {composed[:3]}')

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
    print(f'v{VERSION} source validation passed: approved merge of the accepted integration head, four accepted Sprint 5 sources, '
          f'{len(reviewed)} reviewed product paths equal to the verified composition, three version files and 7946 retained identities.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Tabletop follow-up Sprint 5 release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
