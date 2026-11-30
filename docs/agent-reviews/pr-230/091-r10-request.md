<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r10-request part=1/1 sha256=ed606d10e8f9d0bcf8fb58bab5f5b9334120fa0dbfc9324d9945af26daa9ae64 -->
### Codex gpt-6.2-sol — review request — round 10 — candidate `e55d5bd46f`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r10-e0af20` |
| Checkpoint | `final` (final) |
| Candidate H | `e55d5bd46f71083d1faa250f099283a3bd35b37f` |
| Target B (`master`) | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | revision 2, sha256 `e2794ae0a7999a1a655edf8b3b5255f0749a079b03de5624fec7a544ce996823` |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 25 |

**Scope:** The complete Turn Undead feature, both supplied icons, supported channel integration, acceptance evidence, and reviewable handoff.

**Exit conditions:**
- Every required main-mission acceptance item passes with appropriate evidence. Any required FAIL, BLOCKED, or NOT RUN item prevents ready_for_owner_review; reporting it accurately supports a blocked handoff, not feature completion. Optional deferrals do not hide missing required behavior.
- Native observations cover intended channel-source costs and DCs, friendly and hostile undead targeting, intelligent/mindless repeat saves, actual fleeing and expiry, both combat modes, save/load, protections and channel resistance, and user-visible feat/submenu/icon presentation.
- The supplied art is integrated with stable identities, correct runtime formatting, source provenance, and visible in-game evidence; subjective owner approval remains distinct.
- Required focused gates, accepted review dispositions, exact candidate provenance, and runtime restoration satisfy the controller's current handoff rules.
- The final PR stays draft; no merge, tag, release publication, normal-play installation replacement, or controller bypass is performed.

**Developer summary:**

Self-review traced every initial reload predicate and both teardown paths. The probe publishes any failed initial check in its first poll, before yielding for recovery, and the ordinary cleanup still determines isolation. All four affected valid loads qualify using the hash-verified pinned input from 153919Z. The separate full-recipe seed refusal is preserved with its actual native natural-20 save. A guarded native seed omitted only the hotbar pin and preserved the feat, unique action and both affected identities. The ordinary abort recipe rejected that load and recorded both the actual missing binding and the disposal error. Its retry released the observer while failed isolation remained. All three guarded transactions restored game settings and verified owner files.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --gate focused -- -Filter turn-undead | yes | pass | 4.1 s | Production compilation and 25 focused tests on the exact pushed candidate. |
| Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead | no | pass | 299.9 s | Exact committed observer and strict development package. |
| Invoke-LoaderCompatSession.ps1, turn-undead-cold-load-retained-seed | yes | pass | 305 s of guarded launches | 20261130T161137Z-umm-0.31.1-turn-undead-cold-load-retained-seed. Normal, timeout, disposal failure and active abort all qualify on the previously verified pinned save. The normal reload retains pre-deserialization tracing and the accepted recovery counts. The separate fresh seed failure is retained under its actual producer. |
| Invoke-LoaderCompatSession.ps1, turn-undead-cold-load-missing-pin-control | yes | pass | Two guarded launches | 20261130T160554Z-umm-0.31.1-turn-undead-cold-load-missing-pin-control. This negative check passes by observing the ordinary abort qualification fail with the actual saved binding error. The failed native receipt is retained and the transaction restored. |

**Evidence references:**
- docs/evidence/turn-undead/cold-reload-initial-check.json
- docs/evidence/turn-undead/cold-reload-abort.json and cold-reload-cleanup.json retain their original commits and results
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, current TU-25/TU-36, with all previously verified gameplay and UI evidence carried forward
- gate-focused-e55d5bd46f71-d88e49a1250-a9321f014ea-20261130T161919266705Z.json SHA-256 8d1f20847621d96b751fa36392fe19f662f95214c2f8627347fdaf3c399d79d7
- prepared under owner amendments revision 2 sha256 e2794ae0a7999a1a655edf8b3b5255f0749a079b03de5624fec7a544ce996823

**Prior findings to assess:** `R9-F1`

**Owner amendments to the mission — revision 2, captured-source sha256 `e2794ae0a7999a1a655edf8b3b5255f0749a079b03de5624fec7a544ce996823`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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

----- BEGIN OWNER AMENDMENT 2 (captured 2026-11-30T14:58:17Z; message sha256 d4578a3c5c92e8d50d78d472a55319512fa886fe2d704ecc34320b66fde2ae29) -----
I authorize resuming the same enrollment from its current no-progress pause:

`kmg-codex-turn-undead-20261129123832-cc13`

Keep the existing **25-round total cap**, review history, accepted checkpoints, and owner decisions. Use the workflow’s supported resume and owner-guidance mechanisms.

Continue draft PR #230:
https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/230

The current reviewed head is `b8fc5f9258deb97d8dd6913ac15bc4b6f7ee7b6d`. Preserve any subsequent legitimate work.

Complete the following corrections, focused verification, independent review, and controller finalization. Keep the PR draft, unmerged, and unreleased.

## 1. Close R7-F1: observer ownership and cleanup

Integrate the pre-load Rulebook observer into the existing cleanup result that determines whether the final-reload step has restored isolation and whether another step may start.

Preserve observation before loading/deserialization and preserve launch-level cleanup for failures before the reload step begins. Preparation steps may intentionally retain the observer until the reload check.

Normal completion, failure, exception, and timeout must reach the appropriate cleanup path before the definitive step result and continuation decision.

Required outcomes:

- Successful disposal clears the observer’s ownership.
- Failed disposal retains ownership, records the error, and reports failed isolation.
- Failed isolation prevents the next step even with `continueOnFailure=true`.
- An original probe failure or timeout and a disposal failure both remain recorded.
- A later launch-end cleanup retry does not erase the failed step or retroactively justify continuation.

The existing disposal helper already retains its handle when disposal throws. Address the ownership and verdict propagation rather than redesigning that helper without a demonstrated need.

Verify through the actual runner cleanup and continuation path:

1. Normal completion with successful release.
2. Reload timeout with successful release, preserving the timeout and releasing the observer before any permitted continuation.
3. Controlled disposal failure with `continueOnFailure=true`, proving failed isolation and refusal of the next step. Include an ordinary probe failure so the evidence demonstrates that both errors survive.

Use the existing test infrastructure and fault-control conventions. After changing the lifecycle, rerun the affected guarded cold-load scenario and confirm that pre-deserialization coverage and the accepted save counts remain correct.

## 2. Close R5-F8 completely

Reconcile all current Turn-specific records in one pass.

In `assets-source/original-icons/icon-catalog.json`, correct:

- The feat concept’s technical status.
- The action concept’s technical status.
- All ten Turn consumer entries’ qualification wording.
- `runtimeMapping.turnUndeadStatus`.

Identify completed native observations using the existing vanilla `062054Z` and CotW `061302Z` evidence. Describe the actual observed surfaces and binding evidence accurately; do not imply every consumer has an individual screenshot. Keep owner aesthetic approval pending.

In `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md`:

- Correct the current fixture summary to **139 identities: 29 mindless and 110 intelligent**.
- Qualify the CyclopZombie family rationale as the owner-retained game adaptation policy.
- Distinguish the original seven approved exceptions from the six additional martial cyclops exceptions.

In `tests/fixtures/turn-undead/native-undead-classification.json`, correct the seven retained cyclops rows’ reasons. Their treatment follows the owner-retained Kingmaker adaptation policy; “Bestiary Int -” does not accurately describe its basis.

Keep the classifications unchanged. Those decisions are settled.

Compare the catalog, fixture, census reconciliation, current implementation summary, and TU-04/TU-35/TU-36 entries before submission. They must agree about current observations, policy, and pending owner judgment.

Preserve historical observations, failed receipts, producing commits, and historically accurate counts. Perform a scoped search and inspect remaining matches; do not globally replace historical wording or create a new documentation-testing framework.

## 3. Correct the optional settings label

For R7-F2, change the wording accompanying `_state.ActiveTurnUndead` from “offered this process” to an accurate description such as “startup setting.”

Keep the separate publication status. This is a wording correction, not a new publication-state feature or a reason for a broad validation campaign.

## 4. Finish the existing review process

Reuse the gameplay, classification, UI, persistence, and restoration evidence accepted in round 7 where the relevant code is unchanged. Broaden verification only for a concrete remaining defect or an existing required gate.

Run the focused gate on the submitted candidate. Continue using the isolated game copy and established restoration checks. Keep full game-blueprint dumps out of Git.

Before resubmitting, compare the complete wording of both blocking findings with the changes and evidence, covering every named location and required outcome.

Commit and push through the approved workflow, obtain independent review, and complete controller finalization when its requirements are satisfied. Preserve accepted work and respect genuine controller stops.

Return a concise final handoff with:

- Candidate commit and review/controller disposition.
- The cleanup controls and observed outcomes.
- The guarded cold-load result and restoration verification.
- The focused gate receipt.
- The current records reconciled.
- Viewable icon captures or accessible image artifacts for owner aesthetic review.

Keep owner artwork judgment separate from engineering acceptance. Carry this bounded work through to the completed handoff.
----- END OWNER AMENDMENT 2 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
