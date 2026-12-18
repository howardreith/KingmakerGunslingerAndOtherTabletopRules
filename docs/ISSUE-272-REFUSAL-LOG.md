# Issue #272: firearm refusal log throttled per character and route

Draft PR #299 fixes [#272](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/issues/272).
Mission: [docs/missions/ISSUE-272-REFUSAL-LOG-MISSION.md](missions/ISSUE-272-REFUSAL-LOG-MISSION.md).
Base: master `1e8488a79` (v0.0.214). Product and test candidate: `e898d917965e46119dd7297fff8e98e56aef56ef`.

## Change

`FirearmUseEligibility.Refused` stored one `LoggedRoute`, one last-logged time and one suppressed count per
character. Because of that, alternating routes bypassed the three-second interval, and one route's suppressed
repeats were reported on another route's line. `FirearmRefusalLog` (in `FirearmUsePolicy.cs`) now gives each
character a dictionary keyed by the exact route (ordinal comparison). Each route keeps its own last-logged time
and a 64-bit suppressed count. Only a written line clears its own route's count. The interval and the
backwards-clock rule come from `FirearmUsePolicy.ShouldWarn`. These are unchanged: the banner clock (one per
character, across routes), null-unit logging, the `use.denied-no-grit` event and its fields, and the
`Denied`/`LoggedRefusals` counters. Repeats on a single route behave as before. Across routes, each route now
writes at most one line per three seconds, so switching routes no longer bypasses the interval. This can change
which refusal produces a line. For example, with A at 0 s, B at 1 s, A at 2 s and A at 3.5 s, the old rule wrote
lines at 0, 1 and 2 s, and the new rule writes them at 0, 1 and 3.5 s.

## Validation (development checkpoint, engine-free)

| Command | Tree | Result | Duration |
|---|---|---|---|
| `scripts/Invoke-KmgGate.ps1 -Filter 'pistolero-repairs.firearm-shot-restricted-per-shot'` | packet patch 1 only (extraction and extended test on the old rule), never committed | production compiled; 1 of 3462 selected; **FAIL** `The controller must not inherit the attack route's repeat.` (the 11-second row), which reproduces #272 | 22 s |
| `scripts/Invoke-KmgGate.ps1 -Filter 'pistolero-repairs'` | uncommitted tree, committed unchanged as `e898d9179` | production compiled; 10 of 3462 selected; 10 pass | 19.7 s |
| `scripts/test-domain.ps1 -SkipRepositoryValidation` (complete domain suite, supplementary) | same uncommitted tree | 3462 run: **3461 pass, 0 fail, 1 not applicable** (`blueprints.ledger-symbolic-link`: Windows did not grant symbolic-link creation, so no assertion ran and it does not count as a pass) | 74 s |
| `agent_review.py verify --gate focused -- -Filter pistolero-repairs` | `e898d9179` | pass, 10/10 (controller receipt) | 2.5 s (incremental) |

The first controller verify on `e898d9179` was started from PowerShell 7. It failed in 0.6 s, before
compilation: the gate's Windows PowerShell child inherited PowerShell 7's module path and could not find
`Get-FileHash`. Run from Bash, the same gate passed. This was an environment fault, not a test result.

Deferred: the repository wrapper, the exact-reference Release build, package assembly and validation, and native
or in-game observation. None was requested, and the change has no gameplay effect. Raw logs stay lab-local
(`private/issue-272/`) and are not committed.
