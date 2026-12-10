<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r06-request part=1/1 sha256=b9cd23291d3f46b3bbd3693d159fcf625505e807bfae98dc51e41d03818d92c9 -->
### Claude — review request — round 6 — candidate `74b5573b42`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r06-5b1b2d` |
| Checkpoint | `final` (final) |
| Candidate H | `74b5573b42aea97e731e8c5657a55e74917f7fdf` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `d78c0937cf` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 7 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 5 corrections, scroll probe only, under the owner's extension to seven rounds (the owner is satisfied with the production fix, keeps the narrow Waking Rune exception and asked for the verified mc-fix3 package to be reused; product sources are unchanged from 6b80b5592). The three open findings are corrected together. R3-F1: release reads and judges the actors of the run's intake and of a pending control cast's snapshot (ScrollProbeVerdicts.ActorsJudgedAtRelease, ReleaseIsolationFaults); a surviving actor with a baseline that was not read is a fault instead of a skipped actor. R5-F2: BuffChanges uses the recorded caster: an earlier instance cast by a probe character is the probe's own and its removal is never unrestorable, an earlier instance from any other caster is protected, and any probe-cast effect present after cleanup is a fault whether or not the baseline held it. R5-F1: the exact comparison with intake stays at the paused withdrawal; after game time resumes only 'no witness held, none started' is required (WitnessesNeverRan), and the actor's commands and displacement are recorded, not judged. Three focused domain tests cover the cases the review named. As the owner asked, the interrupted-control regression now reaches the pending control cast: a new session (magic-circle-scroll-interrupted-control) holds between the control scroll's Use click and that cast's own check, with an ally that entered after intake and with earlier probe effects on that ally and on the retained party member, and its residue step fails unless the hold was reached with the control dispatched and release judged that state. Reaching that state exposed two defects of the release path itself, both fixed: clearing the pointer mode threw while the inventory was open (Game.ClickEventsController is null in the full-screen mode), and the residue step read the inventory page while the window release had closed was still animating. Self-review: I read the whole correction diff (71c9e2567..74b5573b4) against the three findings and against the live control check that shares BuffChanges, reran both focused gates and five native sessions on the final probe commit, and found and fixed the two release defects above and one missing guard (a late ally that never enters the scene). Limits, stated in the record: the earlier probe effect in the new session is applied directly with a probe character as caster, not left by a cast; the control touches only its reader, so a replaced, extended or lost ally effect and an actor's own move after resumption are shown by the domain tests of the rules the probe calls, not induced natively. Controller note: a new agent-review workflow version was installed on this machine after the resume; with the owner's authorization it was activated for this enrollment between commands (nothing invalidated, round limit unchanged), and both gates above ran under it on the pushed head.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 3.1 s (cached build) | Production compilation and 22 magic-circle domain tests on 74b5573b4, including the new magic-circle.scroll-probe-resumed-own-move, scroll-probe-release-late-actor and scroll-probe-release-ownership. Engine-free. |
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter loader-compat-probe | no | pass | 3.8 s (cached build) | 6 probe-lifecycle tests of the harness release contract. Engine-free. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 (five sessions on candidate mc-fix3, package d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f, harness built from 6b2e484c6, SHA-256 ccaa9a23a654a6a0825cd4ec10815233944796685342deeb3d545b56abfbdaa3, owner UMM 0.33.0 profile copy) | yes | pass | about 15 min | magic-circle-scroll-interrupted-control (new), magic-circle-scroll-interrupted, magic-circle-scroll, magic-circle-scroll-named-story-abilities-owner-stack, magic-circle-scroll-competing-class-spell. Each ended with the transaction completed and owner files verified. Two earlier attempts of the new session on earlier probe commits failed on the release defects described in the summary and are kept in the evidence. Earlier sessions are reused for unaffected guard and casting results; the record names the probe revision of each group. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- tools/LoaderCompatHarness/ScrollProbeVerdicts.cs
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tests/KingmakerGunslinger.DomainTests/MagicCircleScrollProbeVerdictTests.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T182218Z-owner-0.33.0-magic-circle-scroll-interrupted-control
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T182530Z-owner-0.33.0-magic-circle-scroll-interrupted
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T182812Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T183155Z-owner-0.33.0-magic-circle-scroll-named-story-abilities-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T183707Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T181439Z-owner-0.33.0-magic-circle-scroll-interrupted-control (FAIL, probe 91ae2e821: pointer-mode release step)
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T181827Z-owner-0.33.0-magic-circle-scroll-interrupted-control (FAIL, probe 12ffd74fe: residue read during the closing animation)
- scripts/compatibility/loader-compat/sessions/magic-circle-scroll-interrupted-control.json
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T054150Z-owner-0.33.0-magic-circle-scroll-named-story-abilities (before, FAIL by design)
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T051936Z-owner-0.33.0-magic-circle-scroll-named-story-abilities
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T052848Z-owner-0.33.0-magic-circle-scroll-named-story-abilities-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T051422Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T052220Z-owner-0.33.0-magic-circle-scroll-cotw
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T052546Z-owner-0.33.0-magic-circle-scroll-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T053248Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T053416Z-owner-0.33.0-magic-circle-scroll-competing-other-class-list
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T053546Z-owner-0.33.0-magic-circle-scroll-competing-feature-list
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T053715Z-owner-0.33.0-magic-circle-scroll-competing-exposed-variant
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T053846Z-owner-0.33.0-magic-circle-scroll-competing-direct-grant
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T054018Z-owner-0.33.0-magic-circle-scroll-competing-private-list
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T051701Z-owner-0.33.0-magic-circle-scroll-interrupted
- Player session log (lab only): Pistolero-Playtest-Repairs-for-Claude.zip, evidence/output_log(20261209-011243).txt line 10586, SHA-256 25a1de7d54a4939c0d50007b225792c6f0d83f4324f56999e70601de35135a15

**Prior findings to assess:** `R3-F1`, `R5-F1`, `R5-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
