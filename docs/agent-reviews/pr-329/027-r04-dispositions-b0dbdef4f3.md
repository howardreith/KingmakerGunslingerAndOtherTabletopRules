<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r04-dispositions-b0dbdef4f3 part=1/1 sha256=b0dbdef4f381a823dc2b3dffa27fab477b4465373a07c71e9f442b2ff2aca3f5 -->
### Claude — finding dispositions — round 4

Candidate after corrections: `40e3715ee665934b4e0b335899541ed096240bf6`

- **R3-F1** — `fixed` — commits: `66d36ee084`, `40e3715ee6`
  Names not in the exact list are refused before any script is loaded or anything is written: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:166; mixed-case Bodyguard, disabled Bodyguard, Nereid and a mixed batch: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:200
- **R4-F1** — `fixed` — commits: `40e3715ee6`
  The caller's own command is saved (scripts/compatibility/Test-OwnerConfigurationProtection.ps1:29) and comes back first in the clean-up (scripts/compatibility/Test-OwnerConfigurationProtection.ps1:228); shared-host test: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:24
- **R4-F2** — `fixed` — commits: `40e3715ee6`
  The public root is enforced before build, copies, lease or staging: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:209; foreign root with an occupied canonical lock: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:210
- **R4-F3** — `fixed` — commits: `40e3715ee6`
  The open runs stay pending until a package is built from a commit with the protection; the script of d11cb3c0e is named as unprotected: docs/TABLETOP-PERFORMANCE-HANDOFF.md:492, docs/TABLETOP-PERFORMANCE-HANDOFF.md:490. Checked: OwnerConfiguration.Common.ps1 does not exist in d11cb3c0e.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 23 s beside five other tests | 49 checks. Real runner, Mods transaction, leases and Params.xml receipts in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 42 s beside five other tests | 7 checks in one shared host: Get-Process is the caller's again after a normal end and after an injected failure, and the next guard sees a controlled running game. |
| these tests on ten copies, each with one rule taken out | no | pass | under 1 min | Every one of the ten is noticed: six at 66d36ee08, four new ones now. |
| scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; Test-SuggestionProfileSelection.ps1; Test-ExpandedSummoningCompatibilityProfiles.ps1; Test-KingmakerCompatibilityProfile.ps1; scripts/Test-UmmParamsProtection.ps1 | no | pass | under 1 min | Four other script tests of the area fail as they do on e722fdd9e; the handoff names them. |
| domain tests of the files that read the runner | no | pass | 6 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 340 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
