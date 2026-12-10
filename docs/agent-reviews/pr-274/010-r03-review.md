<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r03-review part=1/1 sha256=6967bb80d3f3fd86125158d4bc9e585f6b13e6a865f1e4ec0aefee131eebd4a4 -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `f74ce93a08`

**Decision:** `changes_required` — The native records demonstrate that the production change repairs the reported scroll failure. The regression harness still disposes companions twice, can erase an existing actor’s queued command, and can accept observations from the wrong inventory item or a replaced buff.

## Continuation for Claude

Keep the corrections focused on the harness. Give each scroll companion one disposal path, capture existing commands before setting up the witness, and verify the Law scroll’s current slot after the Good scroll is consumed. Make the retained-ally check detect replacement or refresh of an existing buff. Use the focused gate and the affected guarded reader and interruption cases to demonstrate the corrections. The existing production artifact and evidence for unaffected guard and casting cases can be reused under the validation policy.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — Dismissed scroll companions still enter generic disposal
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:365`; acceptance: —
- Trigger: A reader session completes or times out after creating a persistent companion.
- Expected: Each owned companion should leave the player rosters and holding state through one disposal path.
- Actual: DeedLifecycleProbe.Release captures a generic disposal action for every spawned unit before ProbeCleanup.RunAll calls ReleaseMagicCircleScroll. Removing the member from spawned at line 365 leaves that captured action in place. The 05:28:48 termination record lists six generic unit cleanups after scroll cleanup. The 05:17:01 timeout record lists one.
- Why it blocks / does not: The engine destruction pass already calls UnitEntityData.Dispose through SceneEntitiesState.RemoveEntityData. A second call repeats descriptor teardown after the roster comparison has completed. The empty cleanup-failure arrays do not establish single disposal.
- Requested correction: Assign disposal ownership before the generic release actions are collected. Preserve cleanup for partially constructed companions and propagation of residual-registration failures.
- Requested evidence: Show one disposal path per scroll companion in a normal reader run and the existing timeout-and-residue run, with all four rosters equal to intake and zero cleanup faults.

**R2-F2** · P2 · defect · blocks readiness — Setting up the command witness can clear the queue under test
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:236`; acceptance: —
- Trigger: The chosen actor has a queued follow-up action and a free movement command slot when the probe adds its witness move.
- Expected: Witness setup and brain silencing should preserve commands the actor held at intake. An observation described as queued should identify an entry in the queue.
- Actual: The probe calls AddToQueue before taking commandsBefore. In 2.1.7b, AddToQueueOrRun calls Run when the new command’s type slot is free, and Run clears the existing queue. CommandsOf also combines active and queued commands, so an immediately running witness satisfies witnessStillQueuedAfterSilencing.
- Why it blocks / does not: An unrelated queued action can disappear before the first comparison. Both preservation flags can then be true while a later probe inherits the changed actor.
- Requested correction: Capture the actor’s active commands and queue before any witness mutation. Use an observation or witness setup that preserves the original queue and its order.
- Requested evidence: Show an existing queued action across setup and silencing, with active slots and queue entries recorded separately. Include the case where the actor’s movement slot is free.

**R2-F3** · P2 · defect · blocks readiness — The second scribing check can inspect a rebound stash slot
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:1249`; acceptance: —
- Trigger: Consuming the Good scroll refreshes or reorders the virtual stash before the second right-click.
- Expected: The second observation should establish which visible item owns the menu after the first scroll has been consumed.
- Actual: CopyToSpellbook finds both slot widgets and computes the Good scroll’s Copy label before the first click. Four frames after that click it opens the cached second widget and passes second != null to NoSecondCopy. Kingmaker’s virtual stash can rebind a surviving widget during refresh. The second menu record contains its buttons but no current item identity.
- Why it blocks / does not: An opened menu on a different item can certify that the Law scroll offers no second copy. This leaves the grouped-scribing regression vulnerable to a false pass.
- Requested correction: Resolve or revalidate the Law scroll’s active slot immediately before the second click. Determine the Copy action from that slot and record its bound item.
- Requested evidence: Show the Law item identity on the opened second menu. A stale or rebound widget must fail the observation, while a correctly bound Law menu without Copy should pass.

**R3-F1** · P2 · defect · blocks readiness — The control can report a replaced ally buff as unchanged
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:1623`; acceptance: —
- Trigger: A retained actor already carries the buff blueprint when an effect of the control cast replaces or prolongs it.
- Expected: The retained-ally comparison should detect a probe-attributable replacement or refresh of an existing effect.
- Actual: BuffState stores only sorted blueprint GUIDs. OtherActorsUnchanged skips a reader-owned buff whenever its GUID existed before the cast. Replacing an ally’s original buff with a reader-owned instance of the same blueprint therefore leaves both checks true. Release can then remove the replacement and only log the loss of the original.
- Why it blocks / does not: The control and isolation verdicts can pass after a surviving actor has lost an existing effect or had its expiry changed.
- Requested correction: Compare the relevant buff instance, caster, and absolute expiry across the control cast. Propagate an attributable change that cleanup cannot restore to the isolation verdict.
- Requested evidence: A focused case should reject replacement by a reader-owned instance with the same GUID and an in-place extension of the original deadline. Preserve the passing single-target control observation.

#### Prior finding assessments

- **R1-F2** — `fix_verified` — The exemption now requires an exact GUID and blueprint-name pair for one of the two diagnosed abilities. The direct-grant session recorded AddKnownSpell on a general feat, zero offering lists, and withdrawal naming the granted spell. The Wizard, Bard, domain, exposed-variant and private-list controls also withdrew. The identified encounter copy kept publication live with its listed donor parent.
- **R2-F1** — `fix_rejected` — Roster restoration is verified on completion and timeout. The requested coordination with generic disposal remains incomplete. Both termination records show the additional unit cleanup after native destruction.
- **R2-F2** — `fix_rejected` — The silencing loop now preserves held commands, and the selected control scrolls produced the expected single-target observations. The witness installation can still clear unrelated commands before the probe captures its comparison state.
- **R2-F3** — `fix_rejected` — The focused tests now reject unopened menus, and the fighter’s native refusal is supported. The second-scroll requirement remains open because the Law item binding is checked only before the Good scroll is consumed.
- **R2-F4** — `fix_verified` — The direct group-opening fallback is gone. Focused tests reject an unreachable header, an undelivered click and any selected ability after refusal. The 05:14:22 wizard row records a closed group opened through its active, interactable header and a cast from its bound slot. The fighter row records a dispatched disabled-slot click, empty selection and zero cast rules.

#### Evidence assessment

- **Inspected:** The enrolled mission and hash, repository instructions, prior findings, developer report, correction diff from d573d0a07, and production diff from master.; MagicCircleFinalLiveReconciler, MagicCircleForeignContent, the native session definitions, scroll probe, generic probe release, and focused verdict tests.; Recorded session summaries, player logs and structured harness results, including the owner-stack reader, direct-grant control, baseline failure, and timeout followed by residue inspection.; Static IL from the pinned Kingmaker 2.1.7b assembly for command queuing, companion destruction and disposal, inventory-slot rebinding, and buff stacking.
- **Executed verification:** Verified both controller receipts and their log hashes at the submitted commit. Production compilation passed. The magic-circle filter passed 15 tests in 3.1 seconds and loader-compat-probe passed 6 tests in 3.0 seconds.; Inspected all 13 cited native session summaries. The baseline run at 90947fde6 failed as expected with 13 findings. All 12 candidate sessions reported PASS. All 13 recorded completed ownership, verified owner installation and saves, and restored registry state.; The sessions used the same harness DLL hash beginning 686446da7f50. Candidate runs loaded product DLL 23a324a7ca63f523c3742b7e04eb0a501d8d70922d422d0a1a0ce23f40cbda4f from package producer 6b80b5592. Git confirms identical production sources at H and a documentation-only change after the reported harness revision 35c9f0f42.; In the 05:41:50 baseline, duplicate.final-live named both encounter abilities. The wizard’s tooltip refused the scroll, inventory nominated the rogue, and neither route reached a cast rule. In the 05:28:48 repaired owner-stack run, the wizard learned the grouped spell, cast prepared Evil, and read Evil from inventory and belt without UMD. All four named circles reached their intended bearers at CL 5 with approximately 3000 seconds remaining, one scroll spent, and unchanged spell slots.; The same owner-stack run recorded successful rogue UMD totals of 26 and 24 against DC 23 on inventory and belt, plus failed rolls that kept the scroll. The Oracle read through its class list. The fighter’s opened menu offered no Use, and its disabled belt slot received a click that selected no ability.
- **Source inspection only:** Scroll GUIDs, stock migration, module gating, and class eligibility code retain their released definitions. Saved vendor stock and module-off behavior were assessed by source comparison without a new native run.; The possible queue loss, stale slot binding, and missed buff replacement follow from the probe and engine contracts. The submitted native records establish the duplicate disposal path directly.
- **Required gaps:** The affected harness cases still need to establish single disposal, command preservation from intake, the second scroll’s binding at click time, and detection of a same-blueprint buff replacement or refresh.
- **Limitations:** Native execution was assessed from existing records. The disposable prologue fixture used stand-ins with the two reported Waking Rune identities. The actual Waking Rune installation and player save were outside that comparison.; The harness dispatched Unity pointer events to the controls and read the native tooltip text function. Physical mouse hit-testing and rendered tooltip presentation were outside those observations.

#### Summary

- **Delivered behavior:** The startup guard now exempts the two identified Waking Rune encounter abilities. The repaired sessions demonstrate prepared and scroll casting, ordinary UMD success and failure, restricted class access, and withdrawal for competing spells. The remaining defects concern the regression harness and its isolation claims.
- **Scope reviewed:** Final mission acceptance for draft PR #274, with the review concentrated on the round-two repairs, their native evidence, and the engine paths those repairs invoke.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether to extend the compatibility rule to other encounter-only abilities remains an owner design decision.
- **Remaining owner review:** Merge and release decisions after the harness corrections.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a25e7d-1caf-7350-b660-82226df56342`, duration 978.4s, response sha256 `943a5ab86d69c98b52b6ace74831d7f815ee6e52570c4a86dda849906f717147`, request `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r03-33564d`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f74ce93a0862b52ff2442ff1804b0ea5b444f99f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native records demonstrate that the production change repairs the reported scroll failure. The regression harness still disposes companions twice, can erase an existing actor\u2019s queued command, and can accept observations from the wrong inventory item or a replaced buff.\n\n## Continuation for Claude\n\nKeep the corrections focused on the harness. Give each scroll companion one disposal path, capture existing commands before setting up the witness, and verify the Law scroll\u2019s current slot after the Good scroll is consumed. Make the retained-ally check detect replacement or refresh of an existing buff. Use the focused gate and the affected guarded reader and interruption cases to demonstrate the corrections. The existing production artifact and evidence for unaffected guard and casting cases can be reused under the validation policy.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified both controller receipts and their log hashes at the submitted commit. Production compilation passed. The magic-circle filter passed 15 tests in 3.1 seconds and loader-compat-probe passed 6 tests in 3.0 seconds.",
      "Inspected all 13 cited native session summaries. The baseline run at 90947fde6 failed as expected with 13 findings. All 12 candidate sessions reported PASS. All 13 recorded completed ownership, verified owner installation and saves, and restored registry state.",
      "The sessions used the same harness DLL hash beginning 686446da7f50. Candidate runs loaded product DLL 23a324a7ca63f523c3742b7e04eb0a501d8d70922d422d0a1a0ce23f40cbda4f from package producer 6b80b5592. Git confirms identical production sources at H and a documentation-only change after the reported harness revision 35c9f0f42.",
      "In the 05:41:50 baseline, duplicate.final-live named both encounter abilities. The wizard\u2019s tooltip refused the scroll, inventory nominated the rogue, and neither route reached a cast rule. In the 05:28:48 repaired owner-stack run, the wizard learned the grouped spell, cast prepared Evil, and read Evil from inventory and belt without UMD. All four named circles reached their intended bearers at CL 5 with approximately 3000 seconds remaining, one scroll spent, and unchanged spell slots.",
      "The same owner-stack run recorded successful rogue UMD totals of 26 and 24 against DC 23 on inventory and belt, plus failed rolls that kept the scroll. The Oracle read through its class list. The fighter\u2019s opened menu offered no Use, and its disabled belt slot received a click that selected no ability."
    ],
    "inspected": [
      "The enrolled mission and hash, repository instructions, prior findings, developer report, correction diff from d573d0a07, and production diff from master.",
      "MagicCircleFinalLiveReconciler, MagicCircleForeignContent, the native session definitions, scroll probe, generic probe release, and focused verdict tests.",
      "Recorded session summaries, player logs and structured harness results, including the owner-stack reader, direct-grant control, baseline failure, and timeout followed by residue inspection.",
      "Static IL from the pinned Kingmaker 2.1.7b assembly for command queuing, companion destruction and disposal, inventory-slot rebinding, and buff stacking."
    ],
    "limitations": [
      "Native execution was assessed from existing records. The disposable prologue fixture used stand-ins with the two reported Waking Rune identities. The actual Waking Rune installation and player save were outside that comparison.",
      "The harness dispatched Unity pointer events to the controls and read the native tooltip text function. Physical mouse hit-testing and rendered tooltip presentation were outside those observations."
    ],
    "required_gaps": [
      "The affected harness cases still need to establish single disposal, command preservation from intake, the second scroll\u2019s binding at click time, and detection of a same-blueprint buff replacement or refresh."
    ],
    "source_inspection_only": [
      "Scroll GUIDs, stock migration, module gating, and class eligibility code retain their released definitions. Saved vendor stock and module-off behavior were assessed by source comparison without a new native run.",
      "The possible queue loss, stale slot binding, and missed buff replacement follow from the probe and engine contracts. The submitted native records establish the duplicate disposal path directly."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "DeedLifecycleProbe.Release captures a generic disposal action for every spawned unit before ProbeCleanup.RunAll calls ReleaseMagicCircleScroll. Removing the member from spawned at line 365 leaves that captured action in place. The 05:28:48 termination record lists six generic unit cleanups after scroll cleanup. The 05:17:01 timeout record lists one.",
      "blocking_rationale": "The engine destruction pass already calls UnitEntityData.Dispose through SceneEntitiesState.RemoveEntityData. A second call repeats descriptor teardown after the roster comparison has completed. The empty cleanup-failure arrays do not establish single disposal.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each owned companion should leave the player rosters and holding state through one disposal path.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 365
      },
      "priority": "P2",
      "requested_correction": "Assign disposal ownership before the generic release actions are collected. Preserve cleanup for partially constructed companions and propagation of residual-registration failures.",
      "requested_evidence": "Show one disposal path per scroll companion in a normal reader run and the existing timeout-and-residue run, with all four rosters equal to intake and zero cleanup faults.",
      "title": "Dismissed scroll companions still enter generic disposal",
      "trigger": "A reader session completes or times out after creating a persistent companion."
    },
    {
      "acceptance_ids": [],
      "actual": "The probe calls AddToQueue before taking commandsBefore. In 2.1.7b, AddToQueueOrRun calls Run when the new command\u2019s type slot is free, and Run clears the existing queue. CommandsOf also combines active and queued commands, so an immediately running witness satisfies witnessStillQueuedAfterSilencing.",
      "blocking_rationale": "An unrelated queued action can disappear before the first comparison. Both preservation flags can then be true while a later probe inherits the changed actor.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Witness setup and brain silencing should preserve commands the actor held at intake. An observation described as queued should identify an entry in the queue.",
      "id": "R2-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 236
      },
      "priority": "P2",
      "requested_correction": "Capture the actor\u2019s active commands and queue before any witness mutation. Use an observation or witness setup that preserves the original queue and its order.",
      "requested_evidence": "Show an existing queued action across setup and silencing, with active slots and queue entries recorded separately. Include the case where the actor\u2019s movement slot is free.",
      "title": "Setting up the command witness can clear the queue under test",
      "trigger": "The chosen actor has a queued follow-up action and a free movement command slot when the probe adds its witness move."
    },
    {
      "acceptance_ids": [],
      "actual": "CopyToSpellbook finds both slot widgets and computes the Good scroll\u2019s Copy label before the first click. Four frames after that click it opens the cached second widget and passes second != null to NoSecondCopy. Kingmaker\u2019s virtual stash can rebind a surviving widget during refresh. The second menu record contains its buttons but no current item identity.",
      "blocking_rationale": "An opened menu on a different item can certify that the Law scroll offers no second copy. This leaves the grouped-scribing regression vulnerable to a false pass.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The second observation should establish which visible item owns the menu after the first scroll has been consumed.",
      "id": "R2-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 1249
      },
      "priority": "P2",
      "requested_correction": "Resolve or revalidate the Law scroll\u2019s active slot immediately before the second click. Determine the Copy action from that slot and record its bound item.",
      "requested_evidence": "Show the Law item identity on the opened second menu. A stale or rebound widget must fail the observation, while a correctly bound Law menu without Copy should pass.",
      "title": "The second scribing check can inspect a rebound stash slot",
      "trigger": "Consuming the Good scroll refreshes or reorders the virtual stash before the second right-click."
    },
    {
      "acceptance_ids": [],
      "actual": "BuffState stores only sorted blueprint GUIDs. OtherActorsUnchanged skips a reader-owned buff whenever its GUID existed before the cast. Replacing an ally\u2019s original buff with a reader-owned instance of the same blueprint therefore leaves both checks true. Release can then remove the replacement and only log the loss of the original.",
      "blocking_rationale": "The control and isolation verdicts can pass after a surviving actor has lost an existing effect or had its expiry changed.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The retained-ally comparison should detect a probe-attributable replacement or refresh of an existing effect.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 1623
      },
      "priority": "P2",
      "requested_correction": "Compare the relevant buff instance, caster, and absolute expiry across the control cast. Propagate an attributable change that cleanup cannot restore to the isolation verdict.",
      "requested_evidence": "A focused case should reject replacement by a reader-owned instance with the same GUID and an in-place extension of the original deadline. Preserve the passing single-target control observation.",
      "title": "The control can report a replaced ally buff as unchanged",
      "trigger": "A retained actor already carries the buff blueprint when an effect of the control cast replaces or prolongs it."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The exemption now requires an exact GUID and blueprint-name pair for one of the two diagnosed abilities. The direct-grant session recorded AddKnownSpell on a general feat, zero offering lists, and withdrawal naming the granted spell. The Wizard, Bard, domain, exposed-variant and private-list controls also withdrew. The identified encounter copy kept publication live with its listed donor parent."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F1",
      "rationale": "Roster restoration is verified on completion and timeout. The requested coordination with generic disposal remains incomplete. Both termination records show the additional unit cleanup after native destruction."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F2",
      "rationale": "The silencing loop now preserves held commands, and the selected control scrolls produced the expected single-target observations. The witness installation can still clear unrelated commands before the probe captures its comparison state."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The focused tests now reject unopened menus, and the fighter\u2019s native refusal is supported. The second-scroll requirement remains open because the Law item binding is checked only before the Good scroll is consumed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F4",
      "rationale": "The direct group-opening fallback is gone. Focused tests reject an unreachable header, an undelivered click and any selected ability after refusal. The 05:14:22 wizard row records a closed group opened through its active, interactable header and a cast from its bound slot. The fighter row records a dispatched disabled-slot click, empty selection and zero cast rules."
    }
  ],
  "request_id": "kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r03-33564d",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The startup guard now exempts the two identified Waking Rune encounter abilities. The repaired sessions demonstrate prepared and scroll casting, ordinary UMD success and failure, restricted class access, and withdrawal for competing spells. The remaining defects concern the regression harness and its isolation claims.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Merge and release decisions after the harness corrections."
    ],
    "scope_reviewed": "Final mission acceptance for draft PR #274, with the review concentrated on the round-two repairs, their native evidence, and the engine paths those repairs invoke.",
    "unresolved_questions": [
      "Whether to extend the compatibility rule to other encounter-only abilities remains an owner design decision."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
