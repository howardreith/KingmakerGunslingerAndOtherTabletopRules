<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r01-request part=1/1 sha256=3e3de6b7f5257384286e4c1c3e422fc429f63d2862ccba79935c380a3f1e095f -->
### Claude — review request — round 1 — candidate `1332a1275f`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229074158-0958-r01-d1ed9e` |
| Checkpoint | `final` (final) |
| Candidate H | `1332a1275ff2bb04c89a8716f6799fe9aa3b644d` |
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

Second review round of draft PR #329. docs/TABLETOP-PERFORMANCE-HANDOFF.md is the record; 'Corrections after the second review' lists each point with its commit. X2: a held creature's ability is read anew at every question (HeldHands.cs), for offering, reason, interruption, start and action. T9: after a pass inside a pass the outer pass asks again who is there; the v0.0.221 order has the same fault and the test asserts that. T7: another object of a slot's spell pays only if its own conversion chain ends. T17: rows are searched for covering dialogs every frame while the interface's clock is stopped, and a choice checks everything before it closes the destination. Evidence: exact pistol shots per hand, wasp measurements tied to their own sting, long walks valid only when complete with equal buffs and real movement, the old window reader labelled legacy. Self-review: I read the whole diff of the round; an independent reviewer compared it with v0.0.221 and the decompiled engine. It found a fault in the new native probe (d532a5d1c) and an uncertain scroll reader that still closed the destination (b65f6363a); both are corrected. Limits: the mission makes its DATA block conditional on the owner's approval, which has not been given, so this round has no package and no game run. No earlier game result is credited to this head. The native hand-edits scene, the stricter pistol check and the long-walk check compile but have not run. Pixel, gamepad and mouse checks are open. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-tabletop-performance-20261229074158-0958 --gate focused -- -Filter . | yes | pass | 218.4 s | On this candidate: production compilation and 3,600 of the 3,604 registered domain tests (the filter leaves out four): 0 failed, 1 not applicable. The unfiltered suite is the next entry. Not native qualification. |
| complete domain suite (KingmakerGunslinger.DomainTests.exe) at b65f6363a | no | pass | 135 s | 3,604 registered, 3,602 passed, 0 failed, 2 not applicable. Later commits change documents and evidence only. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | under 1 min | 289 passed, 0 failed, 138 of 138 required scenarios; offline fixtures only. Run at e920f8556 plus the ownership-checks.json edit; no safety script changed since. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <local compile of b65f6363a> | no | pass | under 1 min | 7 of 7 Mounted Combat releases; members only, not behaviour. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed probes compile. None has run in the game. |
| python -I -B tools/validate_icon_catalog.py | no | pass | under 1 min | Catalog, identities and protected bytes. Run at e920f8556; no icon source changed since. |
| DATA validation block of the mission (ownership-checks, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate and others) | no | not_run | 0 s | Conditional on the owner's approval in the mission; not given. Listed as deferred in the handoff. |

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
- src/KingmakerGunslinger/Spells/Teleportation/ConsoleDialogWatch.cs
- src/KingmakerGunslinger/Spells/Teleportation/WorldMapPointConsoleSpellActionRuntime.cs
- src/KingmakerGunslinger/Summoning/GiantWaspVisualSting.cs
- src/KingmakerGunslinger/RuntimeTesting/StingContactVerdict.cs
- tests/KingmakerGunslinger.DomainTests/HeldHandsTests.cs
- tests/KingmakerGunslinger.DomainTests/BlackTentaclesPassTests.cs
- tests/KingmakerGunslinger.DomainTests/AcadamaeInvocationResolverTests.cs
- tests/KingmakerGunslinger.DomainTests/ConsoleDialogWatchTests.cs
- tests/KingmakerGunslinger.DomainTests/StrikeCourseTests.cs
- tests/KingmakerGunslinger.DomainTests/FrameRecordTests.cs
- tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs
- tools/LoaderCompatHarness/FirearmIdentityProbe.cs
- tools/LoaderCompatHarness/FrameRecord.cs
- tools/LoaderCompatHarness/WorkCostProbe.cs
- scripts/compatibility/loader-compat/sessions/ownership-checks.json
- scripts/compatibility/loader-compat/Read-WorkCostWindows.py

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
