<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r04-request part=1/1 sha256=7ca7714f13484abd97487085965998163e1a72df701ff7d0db0ed86df061224e -->
### Claude — review request — round 4 — candidate `debc65f1e1`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r04-2519c4` |
| Checkpoint | `final` (final) |
| Candidate H | `debc65f1e1f14c9f2968237df05b7df5050456ae` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `tabletop-performance-review-3-mission` sha256 `f4df816228` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `7a52d4bc-7a55-4a59-85c0-4141da822d2e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction of R3-F1; scripts and records only, no file under src, tools or tests. The four selections this branch added and the changed Bodyguard control are admitted only with Params.xml and the game's registry settings held: exact intake before staging, restored under the profile's lease after the game has closed and before the Mods tree, read back, independent of each other and of the Mods restoration; anything unverified throws and gives no receipt. Selections from before this branch are unchanged and unprotected, as recorded. Self-review found my own regression: 192ad0d34 had broken Test-FeatureModuleCompatibilityParameters.ps1; the settings block is again as released and the control uses the shared generator. No live launch, no write to the installed game, its registry key or its backups; no historical settings import. New fact, read only: the installed resolution and Params.xml were found as before after another session's run.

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

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:142 (R3-F1) — normal end for all five selections: removed entries, changed resolution and a new value are put back
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:158 (R3-F1) — exceptional end: same, and the original error is kept
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:164 (R3-F1) — failed Params.xml restoration gives no receipt; the next run is refused before staging
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:174 (R3-F1) — failed settings restoration gives no receipt
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:180 (R3-F1) — owner configuration returns even if the Mods restoration fails

**Evidence references:**
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-3-MISSION.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-327-20261229.json
- evidence/tabletop-performance/bt-fix-327-receipts-20261229.json
- scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/OwnerConfiguration.Common.ps1
- scripts/compatibility/Test-OwnerConfigurationProtection.ps1
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs
- tools/LoaderCompatHarness/DualPistolQuickDrawProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs

**Prior findings to assess:** `R3-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
