"""Validate the version seal on the owner-approved Black Tentacles release source."""

import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[1]
PRODUCT = '9e3f6a1050dec0c7e511b558e18d362b2aa003a0'  # PR #301 merge
PRODUCT_TREE = 'ae3b2d4776390fb95a327400e29988cd6894fd8a'  # independently computed with git merge-tree
REVIEWED = '3e6fbdbe7af0c6f98bf74296ff154af789d88161'
ARCHIVE = '4635a9e26f891c17efc3cdd08406fc6f6453893a'
PREVIOUS_MASTER = '76f508d95698958a72307d164fdcd967b9be5b43'  # PR #302
RELEASED = '54e396dacf00e4b44f5467d3422986e95f9eebab'  # v0.0.215
VERSION = '0.0.216'
PREVIOUS = '0.0.215'
PREVIOUS_LABEL = PREVIOUS + '-refusal-log'
LABEL = VERSION + '-black-tentacles'
ASSEMBLY = 'src/KingmakerGunslinger/Properties/AssemblyInfo.cs'
LEDGER = 'blueprints/blueprints.json'
INFO = 'Info.json'
PROPS = 'Directory.Build.props'
METADATA = {INFO, PROPS, ASSEMBLY}
PRODUCT_PATHS = ('src', 'tests', 'assets', 'assets-source', 'blueprints', 'scripts', 'tools/LoaderCompatHarness', INFO, PROPS)
RELEASED_ENTRIES = 8013
ADDED_ENTRIES = 10


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8-sig')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate():
    parents = git('rev-list', '--parents', '-n', '1', PRODUCT).split()[1:]
    require(parents == [PREVIOUS_MASTER, ARCHIVE], 'Expected the approved PR #301 merge onto PR #302')
    require(git('rev-parse', PRODUCT + '^{tree}').strip() == PRODUCT_TREE, 'Unexpected merged tree')
    require(git('rev-list', '--parents', '-n', '1', ARCHIVE).split() == [ARCHIVE, REVIEWED],
            'Expected the round 14 archive directly after the reviewed source')
    require(not git('diff', '--name-only', REVIEWED, ARCHIVE, '--', '.', ':(exclude)docs/agent-reviews/pr-301/**'),
            'Changes outside the PR #301 archive')
    require(git('rev-parse', 'v0.0.215^{commit}').strip() == RELEASED, 'Unexpected v0.0.215 source')
    require(git('merge-base', ARCHIVE, PREVIOUS_MASTER).strip() == RELEASED, 'Unexpected feature base')
    require(git('merge-base', '--is-ancestor', PRODUCT, 'HEAD') == '', 'Missing Black Tentacles merge')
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
    require(all(entry['symbol'].startswith('KMG.Spells.BlackTentacles.') for entry in current[RELEASED_ENTRIES:]),
            'Unexpected blueprint family')
    for key in ('symbol', 'guid'):
        require(len({entry[key].lower() for entry in current}) == len(current), f'Duplicate {key}')
    require(VERSION in (ROOT / f'docs/RELEASE-NOTES-{VERSION}.md').read_text(encoding='utf-8'), 'Release notes version is missing')
    print(f'v{VERSION} source validation passed for PRs #301 and #302, three version files, '
          f'{RELEASED_ENTRIES} identities retained and {ADDED_ENTRIES} added.')


if __name__ == '__main__':
    try:
        validate()
    except (KeyError, OSError, ValueError, subprocess.CalledProcessError) as exc:
        print(f'Black Tentacles release source validation failed: {exc}', file=sys.stderr)
        sys.exit(1)
