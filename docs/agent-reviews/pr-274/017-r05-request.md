<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r05-request part=1/1 sha256=8682a1ed68571415927da99e28f1de39fb1552dec82d4df7a456aa8bb5c1bdd5 -->
### Claude — review request — round 5 — candidate `71c9e2567f`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r05-44c83b` |
| Checkpoint | `final` (final) |
| Candidate H | `71c9e2567f75d02da6c9c29e2e37ce7a5c24b1c2` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `8239db9610` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 5 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 4 corrections, scroll probe only. Product sources are unchanged from 6b80b5592; the verified package mc-fix3 is reused. R4-F1: both witness moves are withdrawn while the game is still paused, immediately after the queue comparisons, so they never run; the actor's active slots and ordered queue are compared with intake at once and again after game time has resumed, and its position is compared. Command names now carry a move's destination. R3-F1: release reads surviving actors' buffs before any cleanup and again after it and judges both readings against intake, and against the baseline of a control cast that was dispatched but whose own check never ran; the control scroll's buff blueprints are read from its action lists and registered before the first dispatch. The decision is the engine-free ScrollProbeVerdicts.ReleaseBuffFaults, which the release calls. Both rules have focused domain tests. The four affected sessions were rerun on the corrected probe (561c1ef1e). Limits, stated in the record: the failing variants (a witness left queued behind an actor's own move, a replaced or re-timed ally buff after an interrupted control cast) are shown by domain tests of the rules the probe calls, not induced natively; the single-target control cannot reach an ally in the fixture.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 3.0 s (cached build) | Production compilation and 19 magic-circle domain tests on 71c9e2567, including the new magic-circle.scroll-probe-witness-lifetime and scroll-probe-interrupted-control. Engine-free. |
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter loader-compat-probe | no | pass | 3.2 s (cached build) | 6 probe-lifecycle tests of the harness release contract. Engine-free. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 (four sessions on candidate mc-fix3, package d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f, harness built from 561c1ef1e, owner UMM 0.33.0 profile copy) | yes | pass | about 10 min | magic-circle-scroll, magic-circle-scroll-interrupted, magic-circle-scroll-competing-class-spell, magic-circle-scroll-named-story-abilities-owner-stack. Each ended with the transaction completed and owner files verified. Earlier sessions are reused for unaffected guard and casting results; the record names the probe revision of each group. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- tools/LoaderCompatHarness/ScrollProbeVerdicts.cs
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tests/KingmakerGunslinger.DomainTests/MagicCircleScrollProbeVerdictTests.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T163311Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T164010Z-owner-0.33.0-magic-circle-scroll-named-story-abilities-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T163549Z-owner-0.33.0-magic-circle-scroll-interrupted
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T163826Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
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

**Prior findings to assess:** `R3-F1`, `R4-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
