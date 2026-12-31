<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r10-request part=1/1 sha256=05020971965bc386abad22c778b5a50bf600bed6773a67507b72050701be4aec -->
### Claude — review request — round 10 — candidate `7f790efa31`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r10-4f85f8` |
| Checkpoint | `final` (final) |
| Candidate H | `7f790efa318fcd380a7e2c91e5a2335096448ef3` |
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

Owner-approved corrections of R9-F1 and R9-F2 (the owner asked to go on until everything is fixed). The question for pending receipts is asked by the compatibility transaction itself, once it holds the lock and before it creates, moves or writes anything; the unlocked check before entry is gone. The game settings are read in ordinal order, recorded in one strict UTF-8 text form, read back the way recovery reads before the launch, and compared by independently computed digests; the receipt records the digest that was read. Self-review: a first version changed the shared reader of the summoning reviews; their recorded copies depend on its order, so that file is unchanged and the protection has its own reader and writer. Also found: an unreadable present state must count as different when restoring and as possibly newer when recovering. No game, package or write to the installed game; its real key was read once, kinds only.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 6.1 s | focused gate at this commit, filter loader-compat: builds the mod and the domain tests with their linked harness helpers. Not the complete harness, not the complete suite, not the script tests. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 25.2 s | 101 checks, 19 new. Real runner, transaction, leases, receipts and recovery script in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 beside the scripts of 1f9f58f8f, in a temporary copy that goes on after a failed check | no | pass | 20.5 s and 20.3 s, beside other tests | Intended failures: Mods staged and deployed with the second wrapper's Params.xml or settings receipt pending; the other spelling taken for the recorded one; a second spelling of a name and an empty key not put back. The copy ended at an exception after these; the refusal of half characters was not reached there. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 155.3 s | 49 checks with the extended fixture, while other sessions used the processor. |
| Test-UmmParamsProtection, Test-KingmakerCompatibilityProfile, Test-ExpandedSummoningCompatibilityProfiles, Test-FeatureModuleCompatibilityParameters on the final scripts; Test-CompatibilityManifestRoundTrip, Test-Sprint22InstalledStack, Test-ExpandedSummoningRuntimeOrchestration, Test-RuntimeScenarioPreflight, Test-SummonOverhaulOffAdmission, Test-SuggestionProfileSelection | no | pass | 25.3 s, 20.5 s and 20.3 s in parallel groups | The second group ran before the shared summoning reader was put back to its committed state. Test-CompatibilityCandidateReuse and Test-SummonCleanup2ColdCurrentStack stop in this worktree with the previous scripts just the same. |
| domain tests of the areas that read these scripts | no | pass | 46.2 s | 1,234 of 3,611 registered, 0 failed, with the test program built at 1f9f58f8f. |
| complete domain suite at the present head | no | not_run | 0 s | Outside the approved allowance. Last complete run at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head, and before this protection existed. 36 s over the limit. No timing. |

**Repair diagnosis for R9-F1**
- underlying blocker — R9-F1: The decision to stage and the act of staging had different owners: the runner decided without a lock, and the transaction that takes the lock and moves the Mods knew nothing of receipts. R9-F2: Equality was asked of PowerShell operators and defaults (-cne, Sort-Object, Get-Content, a scalar for an empty list), each of which has a representation of its own, while the receipt claims byte-exact equality.
- why repairs failed — R9-F1: The round 8 repair moved the backup, which had also served as the exclusion, behind staging, and put a check without ownership in its old place. A check outside the lock can always be overtaken, however late it is. R9-F2: The round 8 repair added a file and a recovery reader but proved only the file's own hash. The fixture used English text and the same linguistic comparison, so it could not see the difference.
- required property — R9-F1: Between the answer that no obligation is pending and the first change of the installation, no other wrapper can publish a receipt. Receipts are only published under the shared lock, so the answer must be obtained while holding it. R9-F2: Copy, file, recovery reading and live reading go through one total and injective text form, compared as bytes; whatever has no such form is refused before staging; the proof is made before the launch and with an oracle independent of the code under test.
- changed approach — R9-F1: The transaction takes the question as a parameter and asks it in the same guarded block as its process check, right after it acquired the lock; the unlocked check was removed instead of being repeated. Neighbours looked at: a corrupt receipt (refused the same way), a missing key, a lock held by someone else, and the second question right before the copies. R9-F2: One serializer with checked kind and type pairs and a strict encoder; ordinal order and deletion; decisions by digest only; the copy is read back through the recovery reader before launch; the fixture compares UTF-16 bytes. The shared summoning reader is untouched because its order is part of copies already on disk.
- new evidence — R9-F1: The new test places real receipts in that gap. Beside the scripts of 1f9f58f8f the Mods are staged and deployed in both cases; at this commit nothing is staged (scripts/compatibility/Test-OwnerConfigurationProtection.ps1:274). R9-F2: New cases at scripts/compatibility/Test-OwnerConfigurationProtection.ps1:288, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:297, scripts/compatibility/Test-OwnerConfigurationProtection.ps1:305 and scripts/compatibility/Test-OwnerConfigurationProtection.ps1:314 pass at this commit; the first three fail beside the scripts of 1f9f58f8f. Record: docs/TABLETOP-PERFORMANCE-HANDOFF.md:285.

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/CompatibilityProfile.Common.ps1:459 (R9-F1) — the question is asked under the lock, before the first change
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:274 (R9-F1) — both kinds of second-wrapper receipt are refused with nothing staged
- `source` scripts/compatibility/OwnerConfiguration.Common.ps1:73 (R9-F2) — one form for copy, file and reading; unsupported shapes refused
- `source` scripts/compatibility/OwnerConfiguration.Common.ps1:161 (R9-F2) — the copy must survive the recovery reader before a launch
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:288 (R9-F2) — another spelling stays pending, then the exact one returns
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:305 (R9-F2) — an empty key, after a pass and after a failed restoration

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
- scripts/compatibility/Enter-KingmakerCompatibilityProfile.ps1
- scripts/compatibility/CompatibilityProfile.Common.ps1

**Prior findings to assess:** `R9-F1`, `R9-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
