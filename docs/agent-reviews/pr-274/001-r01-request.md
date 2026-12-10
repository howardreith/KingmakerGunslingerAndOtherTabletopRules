<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r01-request part=1/1 sha256=3f5be8f910ece733f54154d343431b9122251e67dce655174d9d99a717a713e8 -->
### Claude — review request — round 1 — candidate `ec88051764`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r01-290969` |
| Checkpoint | `final` (final) |
| Candidate H | `ec88051764cc9f5965258582296b99abac85ec35` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `8239db9610` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 5 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Root cause found in the player's own session log (mod 0.0.205, Kingmaker 2.1.7b): the first-update guard logged [magic-circle][duplicate.final-live] for two Waking Rune boss abilities (KWR_VandianaMagicCircleSpell, KWR_A4Prepared_MagicCircleAgainstGood), matched by name only, and withdrew the whole Magic Circle publication. With the publication absent the scroll's alignment child is on no class list (tooltip 'Can't be used by this character') and MagicCircleCasterChecker refuses every caster, so the belt slot, the prepared spell, a trained Use Magic Device reader and an Oracle all fail before any cast rule. Unchanged v0.0.206 source passes every case in the lab without those abilities (mod alone, with Call of the Wild, with the owner's twelve shared mods, and on UMM 0.31.1) and fails all of them with stand-ins for the two abilities, logging the player's exact line. Change: MagicCircleFinalLiveReconciler counts a named foreign ability as a duplicate only when it is offered on a class spell list that carries one of our grouped spells (entry, variant of an entry, or child of a listed variant parent), checked before and after optional-list reconciliation; the rule is engine-free in MagicCircleForeignContent with four domain tests; named abilities offered nowhere are logged as foreign-named.not-competing. A competing class-list spell still withdraws the publication (native control session). Regression: loader-compat probe magicCircleScroll drives the inventory tooltip sentence, the stash slot's own Use and Copy to Spellbook menu entries, and the action bar quick-items slot plus target click with ordinary party members (wizard who chose only the grouped spell at level 5, rogue with 5 Use Magic Device ranks, fighter control, paladin, second wizard, Oracle with Call of the Wild); Evil, Good, Law and Chaos covered; each activation checked for the named circle at CL 5 for 3000 s, one scroll spent, slots unchanged. Self-review: read the full diff and the surrounding reconciler, publication, caster-check and spell-list patch code and the engine's tooltip, inventory, belt and cast-rule paths; corrected during review: variant lookup made tolerant of malformed foreign list entries, the probe's level-up choice now refuses a spell the list does not offer, the belt case now clicks the action bar's own slot, and scribing and paladin cases were added. Limits: Waking Rune itself is not in the game copy (stand-ins with the logged identities and the shape its developer session described); the player's save was not loaded; controls are driven through their own objects and callbacks without mouse movement and the tooltip sentence is read from the function the tooltip uses; the quick-items group is refilled by the probe with the game's own call in the automated window; console UI, module-OFF and the product's working-save Magic Circle scenarios were not rerun; the similar name-based guards for Shield Other and Word of Recall are unchanged. Details and session identities: docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 5.6 s (builds cached from the same sources; a cold local run took about 100 s) | Production compilation and the 12 magic-circle domain tests, including magic-circle.foreign-named-story-ability, foreign-class-list-spell, foreign-other-list and foreign-name-rule. Engine-free; proves nothing about native behavior. |
| scripts/Build-Local.ps1 -DevelopmentPurpose mc-fix1 -DevelopmentTestFilter 'magic-circle;ledger;manifest' at 333780184 (product and test sources identical to the candidate commit) | no | pass | about 20 min | Development candidate package fb15a7a4ee42dbd6e2940a065657672f13b777d3024d275ec2491ef196a5af85, DLL 20cf3ee22e9c3827cd43d564d728a5f76c075a27381e4f88bc6425f68ef85465; 50 selected tests; not a release qualification. |
| Invoke-LoaderCompatSession.ps1 magic-circle-scroll-named-story-abilities on unchanged v0.0.206 source (candidate mc-base at 90947fde6), session 20261210T002836Z | no | fail | about 2 min | Fails by design: the report reproduced on the unrepaired build (13 findings, the player's duplicate.final-live line in the log). Stand-ins for the other mod's two abilities. |
| Invoke-LoaderCompatSession.ps1 on candidate mc-fix1: magic-circle-scroll-named-story-abilities (20261210T002541Z), magic-circle-scroll (20261210T001324Z), magic-circle-scroll-cotw (20261210T001555Z), magic-circle-scroll-competing-class-spell (20261210T000842Z), magic-circle-scroll-owner-stack (20261210T001020Z) | no | pass | about 1.5 to 3.5 min each | Kingmaker 2.1.7b in the disposable game copy on the owner's UMM 0.33.0 profile; prologue throne-room fixture, out of combat. The first three ran the final probe (dc9f9c612), the last two the probe at 333780184 (without the scribing and paladin cases). Earlier baseline PASS sessions without the foreign abilities are listed in the record. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- docs/MAGIC-CIRCLE-SPELLS.md (section Other mods' Magic Circle)
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tools/LoaderCompatHarness/MagicCircleConditions.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T002836Z-owner-0.33.0-magic-circle-scroll-named-story-abilities (before, FAIL by design)
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T002541Z-owner-0.33.0-magic-circle-scroll-named-story-abilities (after, PASS)
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T001324Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T001555Z-owner-0.33.0-magic-circle-scroll-cotw
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T000842Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T001020Z-owner-0.33.0-magic-circle-scroll-owner-stack
- Player session log (lab only): Pistolero-Playtest-Repairs-for-Claude.zip, evidence/output_log(20261209-011243).txt line 10586, SHA-256 25a1de7d54a4939c0d50007b225792c6f0d83f4324f56999e70601de35135a15

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
