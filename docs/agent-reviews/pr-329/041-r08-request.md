<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r08-request part=1/1 sha256=be13bc52eaf98121c170ea50b087ca8f84e01402d170c8d1d1d1dbf612d47ae2 -->
### Claude — review request — round 8 — candidate `81f0376b3b`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229103430-76d3-r08-66fa2c` |
| Checkpoint | `final` (final) |
| Candidate H | `81f0376b3b52a90c9a112ff970ef6865f6fa52ef` |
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

Owner-approved correction of R4-F1 (docs/missions/TABLETOP-PERFORMANCE-REVIEW-4-MISSION.md) and record updates. The fixture opens a child scope of its own around the substitute and everything that calls it, so Invoke-Command -NoNewScope cannot leave it in a caller. Script-wide and global names are gone from it, and no parameter is declared, because a declared one is written into a kept scope. Production scripts are unchanged. Two risks in the scripts for the installed game, found by the owner's fourth review, are recorded as open on the owner's instruction and are not part of this pass. No game, no package, no write to the installed game.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229103430-76d3 --gate focused -- -Filter loader-compat | yes | pass | 5.9 s | focused#d3abaec954 at this commit: filter loader-compat, the tests of the test harness. Not the complete suite, and not the two script tests. |
| scripts/compatibility/Test-OwnerConfigurationProtection.ps1 | no | pass | 9.3 s | 49 checks with the real runner in a temporary folder with a registry key of its own; build checks, deployment and game are stand-ins. Not a native run. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 | no | pass | 42.3 s | 49 checks in one retained host. New: the actual file-backed block runs twice in a caller that keeps its scope, normally and with the injected failure, with the original command and with a caller-local substitute over a global one. All is looked at before that scope ends. Two earlier runs (8.5 and 7.8 s) stopped at the test's own comparison, which had counted a function that PowerShell loads from its Archive module. |
| scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1 beside the fixture of 3f65e5889, in a temporary copy | no | pass | 8.0 + 8.0 + 1.9 + 4.5 s | Intended failure: 'the caller still resolves its own process check after an ordinary end'. The injected failure cannot be requested there with -NoNewScope, because the declared switch refuses the argument (1.9 s run). With only that parameter's declaration changed in the copy, and the failure first, it fails at the same check after the failure. |
| complete domain suite at the present head | no | not_run | 0 s | Outside the approved allowance. Last complete run at a3a48a4cf: 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. The mod source is the same. |
| DATA block on bt-fix-327: ownership-checks, disposable-acadamae-graduate, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate | no | pass | 1,836 s with the build | Source d11cb3c0e, harness ab736eee; not the harness of the present head. 36 s over the limit. Validation of the whole round before this pass: about 2,602 s, 2,352 measured and 250 estimated. No timing. |

**Repair diagnosis for R4-F1**
- underlying blocker — Which scope a script file's top level runs in is decided by whoever calls it, not by the file. Invoke-Command -NoNewScope with the script block of the file makes it the caller's own scope, so a function defined at top level belongs to the caller.
- why repairs failed — The last repair took 'the script's own scope' for a property of the file and refused only the one exception that was known, dot-sourcing. A list of refused call forms can always miss one; -NoNewScope reports an ordinary invocation and passed.
- required property — The lifetime of the substitute must be set by a scope which the fixture's own code opens and closes, so that it holds for every call form, also when the top level runs in a caller that lives on.
- changed approach — The whole body is one scriptblock invoked with the call operator inside the file; the top level holds only the refusals and that call. No script-scope or global variables remain: counters and the state shared with the stand-in game are objects local to that block. The shared scripts are not dot-sourced into it but asked through a small script in the temporary folder. The option is taken from $args, because a param block at top level would write a variable into a kept scope. Nearest neighbours looked at: a Boolean through -NoNewScope (refused), StrictMode and ErrorActionPreference of the caller, a caller-local substitute over a global one.
- new evidence — The extended cleanup test passes 49 checks at this commit and fails at scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:97 beside the fixture of 3f65e5889, after an ordinary end, and in a copy whose option could be delivered also after the injected failure. The guard refuses the controlled PID 900001 before the retained scope ends (scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:80). The handoff withdraws the earlier claim that the point was closed: docs/TABLETOP-PERFORMANCE-HANDOFF.md:210.

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/Test-OwnerConfigurationProtection.ps1:15 (R4-F1) — the scope that the fixture itself opens around everything that runs
- `source` scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:90 (R4-F1) — the requested -NoNewScope call of the file-backed block, here with the injected failure
- `source` scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:97 (R4-F1) — the check that fails on 3f65e5889 and passes now
- `source` scripts/compatibility/Test-OwnerConfigurationFixtureCleanup.ps1:69 (R4-F1) — variables, preferences, functions, folder, temporary folders and registry keys of the caller are compared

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

**Prior findings to assess:** `R4-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
