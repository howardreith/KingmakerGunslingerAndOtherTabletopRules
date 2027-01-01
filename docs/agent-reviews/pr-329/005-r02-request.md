<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r02-request part=1/1 sha256=e46f78a6c7c54bd259e4c9d0e614bf1ee5206760ca0f26771218b0ea5d14588b -->
### Claude — review request — round 2 — candidate `2c4c2844ed`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229074158-0958-r02-5d416d` |
| Checkpoint | `final` (final) |
| Candidate H | `2c4c2844ed8f421dc6a26327b466de500e2979d4` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `tabletop-performance-review-2-mission` sha256 `b529c8b20f` |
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

Corrections after Codex review round 1 on PR #329. F1: the clock-based watch is gone; every update of the gamepad rows searches all dialog views again, exactly as v0.0.221, and the test demands withdrawal after one update with the clock stopped or running. F2: the hand-edit probe orders a standard action, reads both cooldowns in every frame from the moment of the order, and pays the same order once as a control; the observer is engine-free and tested with an injected charge that has run down before the last look. F3: one admission rule (FlightAttackLog) decides counting, waiting, geometry and pictures; for the wasp only stings pass. F4: the planned buffs are kept by name; one that is not found stays in the plan and invalidates the walk. F5: ending a probe disposes its suspended script first, for every scenario of this runner, with its own line in the cleanup report; a failure stops the launch. F6: the handoff no longer claims work during a pause, and the check keeps its pause and proves it. F7: the field-set assumption is stated in code and handoff as a limit, also of v0.0.221. F8: the summary bullets agree with the reference tests. Self-review of the corrections: I read the changed probe against the engine's UpdateCooldowns and found that it books six seconds less the time to act, so my first threshold was wrong (ab9016bff); the complete suite found two tests that pinned former source text (2c4973c23). Commit slip, recorded under Rollback: the renamed row files, their new content and their tests are spread over 006789945, 3d250e7fd and 2f611d74a, so these commits belong together. Limits unchanged: no package was built and no game was started; the native probes compile but have not run; the DATA block waits for the owner.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229074158-0958 --gate focused -- -Filter . | yes | pass | 153.8 s | On this candidate: production compilation and 3,603 of the 3,607 registered domain tests (the filter leaves out four): 0 failed, 1 not applicable. Not native qualification. |
| complete domain suite (KingmakerGunslinger.DomainTests.exe) at ab9016bff | no | pass | 157.7 s | 3,607 registered, 3,605 passed, 0 failed, 2 not applicable. Later commits change documents only. An earlier run at 2f611d74a failed two source-text tests, corrected in 2c4973c23. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | under 1 min | 289 passed, 0 failed, 138 of 138 required scenarios; offline fixtures only. Run at ab9016bff. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <local compile of ab9016bff> | no | pass | under 1 min | 7 of 7 Mounted Combat releases; members only, not behaviour. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed probes compile. None has run in the game. |
| python -I -B tools/validate_icon_catalog.py | no | pass | under 1 min | Catalog, identities and protected bytes. Run at ab9016bff. |
| DATA validation block of the mission (ownership-checks, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate and others) | no | not_run | 0 s | Conditional on the owner's approval in the mission; not given. Listed as deferred in the handoff. |

**Evidence delta (new since the previous review):**
- `source` tests/KingmakerGunslinger.DomainTests/ConsoleRowChoiceTests.cs:62-71 (R1-F1) — withdrawal after one update with a second dialog and a running clock
- `source` tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs:120-147 (R1-F2) — priced order, every-frame reading and paid control
- `source` tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs:141-168 (R1-F2) — an injected charge fails the observer, an unchanged balance passes
- `source` src/KingmakerGunslinger/RuntimeTesting/StingContactVerdict.cs:57-87 (R1-F3) — one rule for counting, waiting, measuring and pictures
- `source` tests/KingmakerGunslinger.DomainTests/StrikeCourseTests.cs:115-165 (R1-F3) — other attacks before and between stings do not end the wait
- `source` tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs:58-69 (R1-F4) — one planned buff missing for all six makes the walk invalid
- `source` tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs:66-139 (R1-F5) — a suspended script gives everything back once; a failed release stops the launch
- `source` tools/LoaderCompatHarness/DeedLifecycleProbes.cs:626-630 (R1-F5) — the runner's release ends the script first
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:193-193 (R1-F6) — the narrowed claim
- `source` tools/LoaderCompatHarness/VisualOwnershipProbe.cs:139-164 (R1-F6) — the pause is kept and proved
- `source` src/KingmakerGunslinger/Spells/BlackTentacles/TentacleEncounter.cs:148-160 (R1-F7) — the stated assumption
- `source` docs/TABLETOP-PERFORMANCE-HANDOFF.md:91-94 (R1-F8) — the consistent bullets

**Evidence references:**
- docs/TABLETOP-PERFORMANCE-HANDOFF.md
- docs/missions/TABLETOP-PERFORMANCE-REVIEW-2-MISSION.md
- CHANGELOG.md
- evidence/tabletop-performance/README.md
- evidence/tabletop-performance/pistols-20261229T114405Z.json
- src/KingmakerGunslinger/Spells/BlackTentacles/HeldHands.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs
- src/KingmakerGunslinger/Spells/BlackTentacles/TentacleEncounter.cs
- src/KingmakerGunslinger/Acadamae/AcadamaeInvocationResolver.cs
- src/KingmakerGunslinger/Spells/Teleportation/ConsoleRowChoice.cs
- src/KingmakerGunslinger/Spells/Teleportation/WorldMapPointConsoleSpellActionRuntime.cs
- src/KingmakerGunslinger/Summoning/GiantWaspVisualSting.cs
- src/KingmakerGunslinger/RuntimeTesting/StingContactVerdict.cs
- tests/KingmakerGunslinger.DomainTests/HeldHandsTests.cs
- tests/KingmakerGunslinger.DomainTests/BlackTentaclesPassTests.cs
- tests/KingmakerGunslinger.DomainTests/AcadamaeInvocationResolverTests.cs
- tests/KingmakerGunslinger.DomainTests/ConsoleRowChoiceTests.cs
- tests/KingmakerGunslinger.DomainTests/StrikeCourseTests.cs
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs
- scripts/compatibility/loader-compat/sessions/ownership-checks.json
- scripts/compatibility/loader-compat/Read-WorkCostWindows.py
- tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/VisualOwnershipProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
