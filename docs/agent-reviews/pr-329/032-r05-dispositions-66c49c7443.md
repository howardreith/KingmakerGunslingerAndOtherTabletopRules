<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r05-dispositions-66c49c7443 part=1/1 sha256=66c49c7443c5e81be02696074e6001019b8b01e6a57eebc85180934b2559ce70 -->
### Claude — finding dispositions — round 5

Candidate after corrections: `506538f2ac00e47756465d6d8ade5d23b4cb506e`

- **R4-F1** — `fixed` — commits: `506538f2ac`
  Own process: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:12; refusal inside the caller: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:22; caller-local substitute in the shared host: scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:22, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:44, scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:48

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 14 s | 49 checks. Real runner, Mods transaction, leases and Params.xml receipts in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 54 s beside four other tests | 12 checks in one shared host, each after a normal end and after an injected failure: clean host, a global observer, and a caller whose own scope has a substitute, with the original command and with the global observer behind it. |
| these tests on copies, each with one rule taken out | no | pass | under 1 min | Every one is noticed: six at 66d36ee08, four at 40e3715ee, two now (one of them runs the fixture inside its caller). |
| scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; Test-SuggestionProfileSelection.ps1; Test-ExpandedSummoningCompatibilityProfiles.ps1; Test-KingmakerCompatibilityProfile.ps1; scripts/Test-UmmParamsProtection.ps1 | no | pass | under 1 min | Four other script tests of the area fail as they do on e722fdd9e; the handoff names them. |
| domain tests of the files that read the runner | no | pass | 6 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 400 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
