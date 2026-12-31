<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r03-dispositions-d97b80504c part=1/1 sha256=d97b80504ce595649c770867807958de2be0edb574c4d810d50bb2523c8ab433 -->
### Claude — finding dispositions — round 3

Candidate after corrections: `debc65f1e1f14c9f2968237df05b7df5050456ae`

- **R3-F1** — `fixed` — commits: `66d36ee084`
  Protected selections: scripts/compatibility/OwnerConfiguration.Common.ps1:15; intake before staging: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:406; completion under the profile lease before the Mods tree: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:729; failure refuses the verdict: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:766; tests of normal end, failed run, each failed restoration and refusal before staging: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:142, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:158, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:164, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:174, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:186

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | under 10 s | 16 of 3,611 registered domain tests, the ones of the test harness: 0 failed. Not the complete suite. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 11 s | 36 checks. Real runner, Mods transaction, leases and Params.xml receipts in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| the same test on six copies, each with one part of the protection taken out | no | pass | under 1 min | Every one of the six is noticed. |
| scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; Test-SuggestionProfileSelection.ps1; Test-ExpandedSummoningCompatibilityProfiles.ps1; Test-KingmakerCompatibilityProfile.ps1; scripts/Test-UmmParamsProtection.ps1 | no | pass | under 1 min | Test-KingmakerCompatibilityProfile was run with Kingmaker hidden from its process check. Four other script tests of the area fail as they do on e722fdd9e; the handoff names them. |
| domain tests of the files that read the runner | no | pass | 6 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | The validation time of this round was used up. The last complete run was at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit; about 230 s over with the later checks. Ifrit, advanced Ifrit, Sylph and Nereid were not started. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
