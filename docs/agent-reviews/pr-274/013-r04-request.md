<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r04-request part=1/1 sha256=ae2c5762f6eaf37346ae1600dbbd1fefe0756373e088270f3c1cff92f94767c2 -->
### Claude — review request — round 4 — candidate `efd3c610c6`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r04-42d069` |
| Checkpoint | `final` (final) |
| Candidate H | `efd3c610c623d7e603e528894c9512c811e6b1c1` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `8239db9610` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 5 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 3 corrections, harness only, as the continuation asked. Product sources are unchanged from 6b80b5592 (the candidate mc-fix3 and its twelve sessions are reused for the guard and casting cases). R2-F1: scroll companions are no longer entered in the generic list of spawned units, so the scroll release (Player.DismissCompanion, then the engine's destruction pass) is their only disposal. R2-F2: every existing actor's active slots and queue are read apart before any witness is set up; the witnesses are entered as queue entries through the engine's own UnitCommands.AddToQueueInternal on an actor whose movement slot is free, never through AddToQueue. R2-F3: the Law scroll's slot is looked up again after the Good scroll is consumed, its own copy entry is read from that slot, and the slot must be bound to the Law scroll at the click and when the menu is read. R3-F1: buffs are compared by instance, caster and absolute expiry; a replacement or in-place re-timing fails the control and is carried to the release report as a fault. Each rule is engine-free in ScrollProbeVerdicts.cs with a domain test. Four affected sessions were rerun on the corrected probe (482747937): plain reader, owner-stack reader with the identified abilities, interruption with residue, and one withdrawal control. Limit stated in the record: no actor of the fixture has a queued command of its own at intake, so the existing queued action that survives a witness setup is the probe's first witness; the failing variants (cleared queue, replaced or re-timed buff, rebound widget) are shown by domain tests, not induced natively.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 6.4 s | Production compilation and 17 magic-circle domain tests on efd3c610c, including magic-circle.scroll-probe-second-copy (extended), scroll-probe-command-witness and scroll-probe-buff-instances (new). Engine-free. |
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter loader-compat-probe | no | pass | 4.6 s | 6 probe-lifecycle tests of the harness release contract. Engine-free. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 (four sessions on candidate mc-fix3, package d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f, harness built from 482747937, owner UMM 0.33.0 profile copy) | yes | pass | about 10 min | magic-circle-scroll, magic-circle-scroll-named-story-abilities-owner-stack, magic-circle-scroll-interrupted, magic-circle-scroll-competing-class-spell. Each ended with the transaction completed and owner files verified. The other eight candidate sessions and the baseline reproduction of round 3 (probe 35c9f0f42) are reused for unaffected guard and casting results, as the continuation allowed; the record says which probe each session ran. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- tools/LoaderCompatHarness/ScrollProbeVerdicts.cs
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tests/KingmakerGunslinger.DomainTests/MagicCircleScrollProbeVerdictTests.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T062428Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T160117Z-owner-0.33.0-magic-circle-scroll-named-story-abilities-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T062658Z-owner-0.33.0-magic-circle-scroll-interrupted
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T160534Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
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

**Prior findings to assess:** `R2-F1`, `R2-F2`, `R2-F3`, `R3-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
