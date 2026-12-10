<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r07-request part=1/1 sha256=8cc4a6a00d775383ec99d728b33922debbbb2f3119eb6c8457f06f0cde7f80f2 -->
### Claude — review request — round 7 — candidate `be676fe4a0`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r07-9c6552` |
| Checkpoint | `final` (final) |
| Candidate H | `be676fe4a051d273c3fba52164593f9e75eb6148` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `d78c0937cf` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 7 of 7 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 6 correction, scroll probe only; product sources are unchanged from 6b80b5592 and the verified mc-fix3 package is reused. R6-F1: the late ally of the pending-control fixture now has one cleanup owner, the scroll script's release, from the moment it is spawned, and is never entered in the generic list of spawned units. It stays in the scene through the buff comparison; release then removes it (in the scene: UnitEntityData.Destroy and the engine's destruction pass; still in the creation queue: taken out of the queue and disposed, the harness's existing RemoveWitness) and requires that its identity is registered nowhere (unit registry, the area's scene entities, cross-scene state, creation queue). It is named 'Scroll Late Ally', so the residue scan sees it. The residue step also requires that no directly controllable unit is registered without a view and that the engine's select-all completes, and the pending-control case requires the same ally identity present for the comparison, judged, removed by release and registered nowhere afterwards. R6-F2 (optional) is deferred: the owner instructed that this extension is not to grow into further harness refinements, and the recorded run holds the matching scroll-sourced cast rule and both control buffs. Self-review: I read the correction diff (74b5573b4..be676fe4a) against R6-F1 and the engine's destruction and select-all code, confirmed the cause in the decompiled 2.1.7b assembly (SelectionManager.SelectAll reads the view of every directly controllable unit in Game.State.Units; a disposed unit stays registered), reran both focused gates and the three affected sessions on the final probe commit, and checked each player log for the selection exception. No further issue found. Limits, stated in the record: the queued-spawn teardown path was not exercised natively (the ally was in the scene in the recorded run); the earlier limits stand.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 3.2 s (cached build) | Production compilation and 22 magic-circle domain tests on be676fe4a. Engine-free; the round-6 correction is in the engine-facing probe and is shown by the native sessions. |
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter loader-compat-probe | no | pass | 2.6 s (cached build) | 6 probe-lifecycle tests of the harness release contract. Engine-free. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 (three sessions on candidate mc-fix3, package d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f, harness built from 454b0bb5d, SHA-256 e213885494a60ba43881848852f39a72731eca3a20d465b5f898741c21f40591, owner UMM 0.33.0 profile copy) | yes | pass | about 8 min | magic-circle-scroll-interrupted-control, magic-circle-scroll-interrupted, magic-circle-scroll. Each ended with the transaction completed and owner files verified. The owner-stack and competing-spell sessions of the previous round (20261210T183155Z, 20261210T183707Z) are reused: the correction adds a release step that does nothing without a late ally and a residue check those sessions do not run. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- tools/LoaderCompatHarness/ScrollProbeVerdicts.cs
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tests/KingmakerGunslinger.DomainTests/MagicCircleScrollProbeVerdictTests.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T195028Z-owner-0.33.0-magic-circle-scroll-interrupted-control
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T195347Z-owner-0.33.0-magic-circle-scroll-interrupted
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T195616Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T182218Z-owner-0.33.0-magic-circle-scroll-interrupted-control (previous probe 6b2e484c6: the run in which the review found the two selection exceptions)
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

**Prior findings to assess:** `R6-F1`, `R6-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
