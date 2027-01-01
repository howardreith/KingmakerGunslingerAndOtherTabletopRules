<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r09-request part=1/1 sha256=5b9ae36ec871f9291954bf3f08e34f42c53829d4c01d536b61f1ee9584e604a7 -->
### Claude — review request — round 9 — candidate `1f9f58f8ff`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r09-5ece37` |
| Checkpoint | `final` (final) |
| Candidate H | `1f9f58f8ff57b150e2995422b2762cb9a71b34b5` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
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

Owner-approved corrections of R8-F1, R8-F2 and R8-F3. The intake of Params.xml and the game settings now happens under the profile's own lease, directly before the first game start, and both restoration attempts happen under that lease. A durable game-settings receipt is pending from before the start until the values are verified, and it blocks the next protected run before staging. Restore-OwnerGameSettings.ps1 recovers it. Protected runs mixed with a summoning review that restores settings from its own copy are refused. The handoff describes the gate as its receipt does. Self-review: traced every path into Enter/Complete, every throw between intake and launch, and the second attempt; found and fixed only mistakes of the new test. Remaining limit, recorded: from the launcher call on the run owns both, so a change by hand in the seconds before the game is up is put back. No game, package or write to the installed game.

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

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:566 (R8-F1) — the intake is the last step before the first launch, under the profile's lease
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:234 (R8-F1) — entry that fails, meets another owner's lock or cannot copy leaves the newer values
- `source` scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:749 (R8-F1) — no attempt after the lease has ended
- `source` scripts/compatibility/OwnerConfiguration.Common.ps1:127 (R8-F2) — the receipt stays pending on every failure and records what the run left behind
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:245 (R8-F2) — refusal while writes fail and after they work again, then verified recovery and admission
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:244 (R8-F3) — corrected description

**Evidence references:**
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-3-MISSION.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-4-MISSION.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/bt-fix-327-20261229.json
- evidence/tabletop-performance/bt-fix-327-receipts-20261229.json
- scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/OwnerConfiguration.Common.ps1
- scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1
- scripts/compatibility/Test-OwnerConfigurationProtection.ps1
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs
- tools/LoaderCompatHarness/DualPistolQuickDrawProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs
- scripts/compatibility/Restore-OwnerGameSettings.ps1
- scripts/UmmParams.Common.ps1

**Prior findings to assess:** `R8-F1`, `R8-F2`, `R8-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
