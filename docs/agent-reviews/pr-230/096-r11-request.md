<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r11-request part=1/1 sha256=9a6b47466db9c5538bd91071c1991c7939d209b96dc68e6721d0ff7ffdbb1c7b -->
### Codex gpt-6.2-sol — review request — round 11 — candidate `12e18d053c`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261129123832-cc13-r11-1b394a` |
| Checkpoint | `final` (final) |
| Candidate H | `12e18d053c1f2bd6df6d62bf65f01e15b63200bf` |
| Target B (`master`) | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Merge base M | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Mission | `turn-undead` sha256 `922db1ff5d` |
| Workflow | `5b0107bfee` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `307d87ecf2ffaefe0d6c436ea82b06c9605a3f2ab710b4a00b4f305ea6bcc6eb` |
| Developer observed | foreground Codex thread `01a2282e-7ddc-7c41-829c-fdfb62fe351a`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 7 of 25 |

**Scope:** The complete Turn Undead feature, both supplied icons, supported channel integration, acceptance evidence, and reviewable handoff.

**Exit conditions:**
- Every required main-mission acceptance item passes with appropriate evidence. Any required FAIL, BLOCKED, or NOT RUN item prevents ready_for_owner_review; reporting it accurately supports a blocked handoff, not feature completion. Optional deferrals do not hide missing required behavior.
- Native observations cover intended channel-source costs and DCs, friendly and hostile undead targeting, intelligent/mindless repeat saves, actual fleeing and expiry, both combat modes, save/load, protections and channel resistance, and user-visible feat/submenu/icon presentation.
- The supplied art is integrated with stable identities, correct runtime formatting, source provenance, and visible in-game evidence; subjective owner approval remains distinct.
- Required focused gates, accepted review dispositions, exact candidate provenance, and runtime restoration satisfy the controller's current handoff rules.
- The final PR stays draft; no merge, tag, release publication, normal-play installation replacement, or controller bypass is performed.

**Developer summary:**

Bounded integration review under owner amendment 3. The owner explicitly accepted the round 10 engineering source e55d5bd46f71083d1faa250f099283a3bd35b37f and archive d4948a25e9e62fe1fee5e54fd2fd5b0c181c3dd9. The two-parent candidate adds live master 5adab6011f3f185ce0435d094d7fb70a2a0bac8c and preserves that acceptance. Its sole textual conflict was adjacent harness switch cases. The complete kmgTurnUndead, kmgGhaeleLifetime and kmgTrumpetCue cases match their respective parents. Every other byte of HarnessRunner matches the accepted feature parent, including observer ownership, abort cleanup and continuation. Both compile inclusions are the duplicate-free union, and removing the 25 accepted Turn registrations yields the exact target Program.cs. The original transcript files, Turn production and features, native evidence, and icon exports retain their original contents. This review covers the integration delta under amendment 3. It does not restamp the accepted native runs under a new producer.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-turn-undead-20261129123832-cc13 --gate focused -- -Filter turn-undead | yes | pass | 72.7 s | Production compiled and 25 of 25 Turn tests passed on the integration candidate. |
| Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/harness-12e18d053c1f -LoaderReferenceDir artifacts/references/loader | yes | pass | 1.9 s | Combined harness compiled against the established native and loader references. Existing CS0472 warnings; no compilation errors. |
| test-domain.ps1 -Configuration Release -SkipRepositoryValidation with KMG_TEST_FILTER=sprint7-visual;loader-compat-probe and exact compiled production DLL | yes | pass | 4.3 s | 30 of 30 related target-side and shared lifecycle tests passed, including Ghaele, Trumpet, cleanup, timeout and next-slot controls. |
| Review the merged files and staged tree against both exact parents | yes | pass | Read-only parent comparison | All three complete case blocks match their parent, the rest of the runner matches round 10, 1999 production and 1021 domain compile inclusions have no duplicates, and target test source plus exactly 25 Turn cases is retained. |
| Verify and copy archived native captures and package icon members | no | pass | 7.9 s | All three capture SHA-256 values match final-review-controls.json; both original runtime PNG hashes match their package members and production manifest exports. Native artwork observations retain producer 9348636832360513b55dcebc7321ce2164aa48b3. Owner aesthetic approval is pending. |

**Evidence references:**
- gate-focused-12e18d053c1f-d88e49a1250-a9321f014ea-20261130T182504781423Z.json SHA-256 c78a18418f4ae125c107fd82320c0113ba813295f2dabb4d1e295400f13c1bce
- Adjacent tests integration-12e18d053-adjacent-tests.log SHA-256 4401d9a13970f1a5137421bc1925c01fed824798e2d1359f507bf32db54cfd16
- Compiled harness SHA-256 6c1225c05ef76d78ef57353220e164f0b4202b215c21c73c8e72b26552da181b and production DLL SHA-256 97e346afb24c5fa1f4c7678951655f2c98cd730e7e50c17136493d3483eb58ff
- Owner-accepted round 10 review at https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/230#issuecomment-7284697644 and original archive d4948a25e9e62fe1fee5e54fd2fd5b0c181c3dd9.
- Retained native evidence docs/evidence/turn-undead/final-review-controls.json, martial-cyclops-recovery.json, cold-reload-abort.json and cold-reload-initial-check.json. No new native process was started.
- Artwork review copies and provenance under C:/Dev/KingmakerGunslingerLab/repo/KingmakerGunslinger/artifacts/turn-undead-owner-artwork. Capture package SHA-256 055d92dd2d8c04a7d6d82fee7d0179a8ce4f014336f24d65991cf027be3ff9cb; feat export b210edd2022830277de7d3777e45d4403aee17ace1bc7a5656869a48a5a9610d; action export c65c5052a355649be1d13ca27e3637d11002cfd452680892a19b38a1b4a26e07.
- prepared under owner amendments revision 3 sha256 307d87ecf2ffaefe0d6c436ea82b06c9605a3f2ab710b4a00b4f305ea6bcc6eb

**Owner amendments to the mission — revision 3, captured-source sha256 `307d87ecf2ffaefe0d6c436ea82b06c9605a3f2ab710b4a00b4f305ea6bcc6eb`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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

----- BEGIN OWNER AMENDMENT 3 (captured 2026-11-30T18:22:59Z; message sha256 0d559dd5751b2dcac31e233295cb3408ff801495f920e04a5f91088a4c18fa2c) -----
I accept the completed Turn Undead engineering checkpoint from round 10:

- Accepted source: `e55d5bd46f71083d1faa250f099283a3bd35b37f`
- Archive commit: `d4948a25e9e62fe1fee5e54fd2fd5b0c181c3dd9`
- PR: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/230
- Finalized enrollment: `kmg-codex-turn-undead-20261129123832-cc13`

Preserve the finalized acceptance, review history, archived records, and existing owner decisions. No review-budget extension is requested.

I authorize the bounded integration work below and preparation of a complete owner handoff. Keep the PR draft, unmerged, and unreleased.

## 1. Resolve the current integration conflict

Fetch the current target and feature refs and verify their state.

At owner review, the actual target was:

`master`: `5adab6011f3f185ce0435d094d7fb70a2a0bac8c`

The merge base was:

`52755b617c79328a972ae5b74bc05784422e332d`

The read-only three-way check found one conflict in:

`tools/LoaderCompatHarness/HarnessRunner.cs`

It consists of adjacent switch-case additions:

- Feature branch: `kmgTurnUndead`
- Target branch: `kmgGhaeleLifetime`
- Target branch: `kmgTrumpetCue`

Preserve all three complete cases and their independent returns, braces, probe ownership, and result handling. Preserve the accepted Turn cold-load cleanup behavior exactly.

The production project file, domain-test project file, and domain-test Program.cs merged cleanly in that comparison. Verify that the combined result retains both branches’ compile inclusions and test registrations.

Use the repository’s supported post-acceptance integration procedure. Preserve the existing branch history and accepted archive; a fresh history rewrite is not authorized by this instruction.

If the target has changed since these observations, inspect the actual additional changes and resolve their concrete effects without discarding either branch’s work.

## 2. Validate the integration delta

Review the resulting diff against both parents. Confirm that:

- All three harness operations remain available.
- Turn’s accepted cleanup and continuation behavior remains intact.
- Unrelated target-branch behavior and registrations remain intact.
- No conflict markers, duplicate registrations, or malformed switch blocks remain.

Run the established production and harness compilation and the relevant focused checks on the resulting candidate. Run the Turn Undead focused gate on that candidate.

Use any required review or attestation for the integration delta. Keep the accepted feature review identifiable under its original source commit; do not claim the newly integrated commit is literally the previously reviewed SHA.

Reuse accepted gameplay, UI, classification, and persistence evidence where the relevant implementation is unchanged. Repeat native observations only if the integration changes those paths or an existing gate requires it.

## 3. Make the existing artwork captures reviewable

Provide accessible copies or directly viewable images of the existing captures:

- Vanilla feat selection.
- Vanilla pinned Turn action and tooltip.
- CotW submenu.

Include the two packaged icon images alongside the game captures if useful. Preserve the originals and identify the relevant candidate/export hashes.

Technical rendering is accepted. Owner aesthetic approval remains pending until the images are actually reviewed. Do not redesign the icons or rerun game sessions merely to reproduce captures that already exist.

Keep full game-blueprint dumps out of Git.

## 4. Complete the owner handoff

Push the integration update through the approved workflow and verify the PR’s current mergeability and applicable check status.

Return a concise handoff containing:

- The resulting candidate commit and target commit.
- The conflict resolution and confirmation that all three harness cases survived.
- Compilation and focused-check results.
- Any required integration-review disposition.
- Current PR mergeability and check status.
- Viewable artwork captures.
- Any concrete remaining owner decision.

Keep the completed Turn Undead feature acceptance intact. Finish this integration and presentation work through a merge-ready owner handoff, without merging or releasing.
----- END OWNER AMENDMENT 3 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
