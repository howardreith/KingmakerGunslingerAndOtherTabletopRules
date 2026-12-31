<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r08-dispositions-3d687eccfe part=1/1 sha256=3d687eccfeda802b86e4db80538b946c75c535f83059355889087889c93654bc -->
### Claude — finding dispositions — round 8

Candidate after corrections: `1f9f58f8ff57b150e2995422b2762cb9a71b34b5`

- **R8-F1** — `fixed` — commits: `1f9f58f8ff`
  Intake under the profile's lease after staging, right before the launch loop: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:566, scripts/compatibility/OwnerConfiguration.Common.ps1:92. Nothing is copied before entry, so a failed or refused entry has nothing to write. Intake errors release the receipt without writing owner values: scripts/compatibility/OwnerConfiguration.Common.ps1:118. Both restoration attempts under the same lease: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:749. Mixed selection refused before entry: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:302. The Params.xml copy accepts the profile's lease: scripts/UmmParams.Common.ps1:82. Tests: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:232, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:234, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:281.
- **R8-F2** — `fixed` — commits: `1f9f58f8ff`
  Pending receipt linked to the intake by path and hash, written before launch: scripts/compatibility/OwnerConfiguration.Common.ps1:92. Cleared only after a verified read: scripts/compatibility/OwnerConfiguration.Common.ps1:127. Admission before staging and again under the lease: scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:424. Recovery under the shared lock: scripts/compatibility/OwnerConfiguration.Common.ps1:204, scripts/compatibility/Restore-OwnerGameSettings.ps1:1. Test with a registry key that Windows makes unwritable but readable, through both attempts and re-entry: scripts/compatibility/Test-OwnerConfigurationProtection.ps1:245.
- **R8-F3** — `fixed` — commits: `1f9f58f8ff`
  The gate builds the mod and the domain tests with some harness helpers, not the complete harness; the separate harness builds keep their own entries: docs/TABLETOP-PERFORMANCE-HANDOFF.md:244, docs/TABLETOP-PERFORMANCE-HANDOFF.md:245.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 3.5 s | focused#d3abaec954 at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness, not the complete suite, not the script tests. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 10.8 s and 10.0 s | 82 checks, 33 new. Real runner, transaction, leases, receipts and recovery script in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Four earlier runs stopped at mistakes of the new test itself. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 beside the scripts of 81f0376b3, in a temporary copy that goes on after a failed check | no | pass | 13.0 s | Intended failures: older values written over newer ones after an entry that succeeds, fails, or cannot make its copy; no receipt; the next run is not refused, while writes fail nor when they work again. With another owner's lock the values stayed, but a Params.xml receipt was left pending. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 58.1 s | 49 checks with the extended fixture. |
| scripts/Test-UmmParamsProtection.ps1; scripts/compatibility/Test-FeatureModuleCompatibilityParameters.ps1; scripts/compatibility/Test-SuggestionProfileSelection.ps1; scripts/compatibility/Test-ExpandedSummoningCompatibilityProfiles.ps1 | no | pass | 17.2 s, run at the same time | 85, 8,260 and 14 checks, and the summoning profiles. |
| domain tests of the files that read the runner | no | pass | 4.9 s | 142 of 3,611 registered, 0 failed. |
| complete domain suite at the present head | no | not_run | 0 s | Outside the approved allowance. Last complete run at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head, and before this protection existed. 36 s over the limit. No timing. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
