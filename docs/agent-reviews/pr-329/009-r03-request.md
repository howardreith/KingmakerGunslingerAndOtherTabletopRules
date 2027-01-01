<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r03-request part=1/1 sha256=63a102a8df7e4e3a580cdb3805896d8f3b4f006066196e35ece3268405da1497 -->
### Claude — review request — round 3 — candidate `ff18027fe8`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-performance-20261229074158-0958-r03-083a14` |
| Checkpoint | `final` (final) |
| Candidate H | `ff18027fe8d0a3110aa86352c5da608e0b37c04f` |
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

Corrections after Codex review round 2 on PR #329, both in the test harness (a3a48a4cf); no file of the mod changed. R1-F5: OwnedResources.Hold gives a script a scope whose release belongs to the probe's owner. A using block ends it on every way out; a failure is kept there, does not hide the fault that ended the block, is tried once and is reported by ReleaseAll, which runs after the script is ended. The pistol, nested-pass, hand-edit, strike-target and rim checks use it for everything they take for a while. R2-F1: HoldNewUnits holds every unit from its spawn on, by the probe's own list, so a half-made pair is covered; at the end each leaves that list, is removed as queued or registered through the existing engine route, and must then be registered nowhere (unit registry, scenes, cross-scene state, creation queue). The generic releases ask at run time whether a unit is still theirs. The rim check and the work-cost and long-walk parties use the same. Self-review: three deliberate breaks (kept failures dropped, generic list unconditional, registrations not judged) each fail the new tests. Limits: tested with stand-ins, not in the game. Older checks of the harness keep plain finally blocks, and units they leave are still only disposed; the shared stage of the Black Tentacles checks removes its units through the engine as before, without the registration check. Validation of this round is about 34 minutes, four beyond the ordinary limit, stated in the handoff; so the gate on this last, documents-only commit ran the harness tests alone.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| scripts/Invoke-KmgGate.ps1 -Level Focused -Filter loader-compat-probe | yes | pass | 3.7 s | This candidate: production compilation and the 10 harness lifecycle tests. The same gate with -Filter . passed on ac0cdd592 in 189.6 s (3,604 tests, 0 failed, 1 not applicable); since then only the handoff changed. Not native qualification. |
| complete domain suite (KingmakerGunslinger.DomainTests.exe) at a3a48a4cf | no | pass | 127.2 s | 3,608 registered, 3,606 passed, 0 failed, 2 not applicable. Later commits change documents only. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | under 1 min | 289 passed, 0 failed, 138 of 138 required scenarios; offline fixtures only. Run at a3a48a4cf. |
| scripts/compatibility/loader-compat/Test-MountedContract.ps1 -ProductDll <local compile of ab9016bff> | no | pass | under 1 min | 7 of 7 Mounted Combat releases; members only, not behaviour. |
| scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 | no | pass | under 1 min | The changed probes compile. None has run in the game. |
| python -I -B tools/validate_icon_catalog.py | no | pass | under 1 min | Catalog, identities and protected bytes. Run at ab9016bff. |
| DATA validation block of the mission (ownership-checks, black-tentacles-mounted-guard, firearm-followup-cartridge-switch-candidate, reporter-repairs-spellstrike-candidate and others) | no | not_run | 0 s | Conditional on the owner's approval in the mission; not given. Listed as deferred in the handoff. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/ProbeLifecycle.cs:85-138 (R1-F5) — a held release that fails is kept and reported by its owner
- `source` tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs:76-166 (R1-F5) — four ways out with each combination of stuck releases, through the real slot
- `source` tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs:51-52 (R1-F5) — the ammunition is held this way
- `source` tools/LoaderCompatHarness/ProbeLifecycle.cs:139-168 (R2-F1) — one removal for each unit, then it must be registered nowhere
- `source` tools/LoaderCompatHarness/FirearmIdentityProbe.cs:121-146 (R2-F1) — witnesses, subscription, forced roll and brains are held
- `source` tests/KingmakerGunslinger.DomainTests/LoaderCompatProbeLifecycleTests.cs:168-241 (R2-F1) — queued, registered, half-made and unremovable units

**Evidence delta (cited before (not new)):**
- `source` tools/LoaderCompatHarness/DeedLifecycleProbes.cs:650-656 (R2-F1) — the generic release leaves alone what is already removed
- `source` tools/LoaderCompatHarness/DeedLifecycleProbes.cs:776-790 (R2-F1) — new units are held from their spawn on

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

**Prior findings to assess:** `R1-F5`, `R2-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
