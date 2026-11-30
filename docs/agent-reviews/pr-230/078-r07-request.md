<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r07-request part=1/1 sha256=8051329c74831c408c9294fc97541e3c79efde64f2af325c78455d166ebf1f5d -->
### Codex gpt-6.2-sol — review request — round 7 — candidate `b8fc5f9258`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r07-a8e9f4` |
| Checkpoint | `final` (final) |
| Candidate H | `b8fc5f9258deb97d8dd6913ac15bc4b6f7ee7b6d` |
| Target B (`master`) | `b4c00028a4358ade09fdc0b3dc73d0216113c6eb` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `e4e7f8a2ea2ac5cab42f8df48d221b3406f6228682f28a8d68a28fa96c2051b7` |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 25 |

**Scope:** The complete Turn Undead feature, both supplied icons, supported channel integration, acceptance evidence, and reviewable handoff.

**Exit conditions:**
- Every required main-mission acceptance item passes with appropriate evidence. Any required FAIL, BLOCKED, or NOT RUN item prevents ready_for_owner_review; reporting it accurately supports a blocked handoff, not feature completion. Optional deferrals do not hide missing required behavior.
- Native observations cover intended channel-source costs and DCs, friendly and hostile undead targeting, intelligent/mindless repeat saves, actual fleeing and expiry, both combat modes, save/load, protections and channel resistance, and user-visible feat/submenu/icon presentation.
- The supplied art is integrated with stable identities, correct runtime formatting, source provenance, and visible in-game evidence; subjective owner approval remains distinct.
- Required focused gates, accepted review dispositions, exact candidate provenance, and runtime restoration satisfy the controller's current handoff rules.
- The final PR stays draft; no merge, tag, release publication, normal-play installation replacement, or controller bypass is performed.

**Developer summary:**

Owner amendment 1 settles exactly six martial cyclops identities for intelligent recovery. The only production delta from the last published candidate is the six explicit UnitException entries. The historical fixture expects 29 mindless and 110 intelligent identities. Self-review checked exact exception precedence, all prior controls, the two original tooltip screenshots, the retained pre-deserialization Rulebook coverage, the actual fresh native rolls and the guarded restoration. Original producers remain attached to the previously accepted observations.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 22.9 s | Production compilation and the 25 focused tests on the exact published candidate. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 338.7 s | Strict standalone development package and compiled harness from the recorded material producer. |
| Invoke-LoaderCompatSession.ps1, turn-undead-cyclops-recovery | yes | pass | 88 s | 20261130T124325Z-umm-0.31.1-turn-undead-cyclops-recovery. Fresh Fighter and greater Barbarian applications and ordinary skeleton control, original DC, owned removal, no additional channel use. Restored. |
| Retained exact-source evidence replay | yes | pass | Retained receipts and full screenshots | 062054Z and 061302Z full tooltips have Will negates and source formula only. 071252Z watches before deserialization through first scheduled recovery. Affected files retain their semantics and original producer hashes. |

**Evidence references:**
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md and docs/evidence/turn-undead/martial-cyclops-recovery.json
- docs/evidence/turn-undead/census-reconciliation.json and tests/fixtures/turn-undead/native-undead-classification.json
- docs/evidence/turn-undead/cold-load-coverage.json and final-review-controls.json retain exact original producer and scenario identities
- gate-focused-b8fc5f9258de-d88e49a1250-a9321f014ea-20261130T124619593538Z.json SHA-256 a4e5eb42b8131ad3a6dd551228049c6b5e5ac4df741d0834b1f0951405473eaa
- History map SHA-256 cc4ec215089c50cfcef4845206260ef9ad8aa7f7ba4d9bd92b6ceed30ee30bfa
- prepared under owner amendments revision 1 sha256 e4e7f8a2ea2ac5cab42f8df48d221b3406f6228682f28a8d68a28fa96c2051b7

**Prior findings to assess:** `R5-F3`, `R5-F6`, `R5-F8`, `R6-F1`, `R6-F2`

**Owner amendments to the mission — revision 1, captured-source sha256 `e4e7f8a2ea2ac5cab42f8df48d221b3406f6228682f28a8d68a28fa96c2051b7`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-11-30T12:34:06Z; message sha256 6ab42923e3c432b3e02471394bf1165c0cf7a5539b1a0cb947954a9cfb8d7c24) -----
## Owner decision: the six martial dread zombie cyclopes are intelligent

I approve classifying these six blueprint identities as **intelligent for Turn Undead’s repeat-save rule**:

| Blueprint | GUID |
|---|---|
| `CR11_DreadZombieCyclopFighter` | `037c02096637e864ebe2da0fc1122f70` |
| `CR10_DreadZombieCyclopFighter` | `3fefbe1243265274f89e0280fb87a31b` |
| `UndeadCyclops` | `772a2f0e7584047488f574e783389f6a` |
| `ZombieLairDreadZombieCyclop` | `b421201cd8ab9af4a933602aa0786500` |
| `DreadZombieCyclop` | `bad3213a31f643a4c947766f489f7b4d` |
| `CR14_DreadZombieCyclopGreat` | `ce2d24dec712e094d94c336053abeb57` |

After failing the initial save, they should use the existing intelligent-undead recovery behavior: one repeat Will save per affected round at the original DC, without another channel expenditure. Success ends the owned Turn effect.

This settles the pending owner decision for these six identities.

### Rules basis

The Turn Undead feat expressly gives intelligent undead a new save each round:

https://legacy.aonprd.com/coreRulebook/feats.html#turn-undead

The more specific creature precedent is **Paizo’s Pathfinder Adventure Path #33, The Varnhold Vanishing, pages 18–19**. Its published dread zombie cyclops has **Intelligence 6**, languages, skills, and flash of insight, without requiring spellcasting or Fighter/Barbarian progression.

Official publication:
https://store.paizo.com/pathfinder-adventure-path-33-the-varnhold-vanishing-kingmaker-3-of-6-pdf/

The statblock was checked during the owner review through an unofficial transcription of the book. Cite the publication and page numbers accurately; the product listing itself does not display the statblock.

The dread-zombie template reproduced here supplies additional context:
https://www.d20pfsrd.com/bestiary/monster-listings/templates/dread-zombie/

That template comes from Green Ronin’s Advanced Bestiary and is third-party material. It reduces Intelligence and makes a creature mindless only if that reduction eliminates its Intelligence score. Do not describe it as a Paizo FAQ or an official ruling on Owlcat’s blueprint identities.

Record this as an explicit application of the tabletop precedent to these six game adaptations. Retained martial progression is supporting evidence, not a general intelligence test.

## Keep the classification change scoped and accurate

Use the existing blueprint-identity exception mechanism in `src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs`. Change the existing `b421201cd8ab9af4a933602aa0786500` and `ce2d24dec712e094d94c336053abeb57` entries and add the other four intelligent exceptions. Avoid duplicate dictionary keys.

Preserve the seven previously approved intelligent exceptions. For this release, retain the other seven cyclops entries under the existing native-family classification policy.

Clarify that retained policy in the census: absence of Fighter, Barbarian, or Cleric levels does **not** prove mindlessness. The published dread zombie cyclops is intelligent without those class levels. Describe the remaining seven as the retained game adaptation policy, without claiming a conclusive one-to-one tabletop identification.

Keep classification based on the established identities and evidence. This decision does not require changes to the creatures’ actual Intelligence scores, AI, unrelated immunities, or the general classification architecture.

Update `census-reconciliation.json`, the current implementation record, and the relevant acceptance rows to reflect this decision. Preserve the distinction between completed observations, owner decisions, and independent acceptance.

## Update the existing regression coverage

Update the six expected classifications and their reasons in `tests/fixtures/turn-undead/native-undead-classification.json`. The current 139-row fixture has 35 mindless entries. Changing precisely these six produces **29 mindless and 110 intelligent entries**, so the `mindless >= 30` assertion in `tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs` becomes obsolete.

Update that assertion deliberately with the reviewed expectation or meaningful family-coverage checks. Preserve the specific ordinary skeleton, ordinary zombie, and other retained classification controls. Keep the fixture’s data provenance accurate and distinguish updated policy expectations from historical runtime observations.

Verify that all six identities resolve to intelligent through the production classifier, including the two variants outside the ordinary CyclopZombie family.

Use the existing guarded native validation machinery for a small behavioral check covering a representative Fighter variant and the distinct greater/Barbarian variant, alongside an ordinary mindless control. Verify an observed failed initial save applies Turn, each newly intelligent target receives an owned recovery save at the original DC, recovery does not consume another channel use, successful recovery removes the owned effect, and the mindless control receives no repeat saves. Judge outcomes from actual rolls, including natural 20s.

Use fresh Turn applications. The existing effect captures and persists classification when applied, so an already-active effect from an older development save can retain the old classification. Preserve that persistence behavior; no migration is needed for this short-lived effect.

## Carry the existing evidence into final review

The owner review found that the latest record addresses the earlier tooltip and cold-load observation gaps. The tooltip record identifies “Will negates” and the source formula, with no resolved numeric DC shown. It discloses actual DC 15 versus internal preview 16. The new cold-load observer starts before loading/deserialization and records zero new initial saves, one scheduled intelligent recovery, and zero mindless recoveries.

Have the final reviewer assess those fixes from the retained evidence. Reuse accepted source, UI, persistence, and restoration evidence where the relevant code is unchanged. Broaden testing only to resolve a concrete remaining risk or satisfy an existing required gate.

Keep owner aesthetic judgment of the icons separate from technical rendering acceptance. Include the existing relevant game captures or accessible artifact references in the final handoff, without claiming that I have already approved their appearance.

The documented CotW hover diagnostic remains nonblocking unless new evidence establishes a concrete Turn-related failure. Preserve historical failed receipts and their actual producing commits. Continue keeping full game-blueprint dumps out of Git.

## Complete the bounded work

Run the existing focused gate on the completed candidate, commit and push through the approved workflow to the existing draft PR, and obtain final independent review. Fix any concrete defect within this scope and preserve the accepted intermediate checkpoint, review history, existing 25-round cap, and required gates. Use the isolated game copy and established restoration checks. Keep the PR unmerged and unreleased.
----- END OWNER AMENDMENT 1 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
