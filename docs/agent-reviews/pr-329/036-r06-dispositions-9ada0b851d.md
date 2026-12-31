<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r06-dispositions-9ada0b851d part=1/1 sha256=9ada0b851d2d763e71d7141eb626b0a76955586653f209fdf42befae832f33ea -->
### Claude — finding dispositions — round 6

Candidate after corrections: `3f65e5889fe5be2c4036c5815614bf27d3c86931`

- **R4-F1** — `fixed` — commits: `3f65e5889f`
  Substitute in the script's own scope: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:31; dot-sourcing refused: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:11; stray arguments in the shared host: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:42, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:53; the game stays visible to the next guard: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:67; earlier controls kept: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:64, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:69

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 221 s on a fully loaded processor (14 s before) | 49 checks. Real runner, Mods transaction, leases and Params.xml receipts in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 208 s on a fully loaded processor | 31 checks in one shared host. Normal end and injected failure with the original command, with a global observer, and from a caller with a local substitute over either. `& $fixture -InjectFailure $true`, `& $fixture $true`, `& $fixture 1` and dot-sourcing: refused, and the original command or the observer resolves afterwards. |
| these tests on copies, each with one rule taken out | no | pass | under 1 min | Every one is noticed: six at 66d36ee08, four at 40e3715ee, three now: a global substitute, no refusal of dot-sourcing, a fixture that sees a game. |
| scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; Test-SuggestionProfileSelection.ps1; Test-ExpandedSummoningCompatibilityProfiles.ps1; Test-KingmakerCompatibilityProfile.ps1; scripts/Test-UmmParamsProtection.ps1 | no | pass | under 1 min | Four other script tests of the area fail as they do on e722fdd9e; the handoff names them. |
| domain tests of the files that read the runner | no | pass | 6 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 800 s over (another session loaded the processor) with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
