<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r05-review part=1/1 sha256=765d2aef8b1c1840876ca29ca4aa6bf3a77b81f95a2e80a48623308012632571 -->
### Codex GPT-6.2 Astra — review — round 5 — candidate `71c9e2567f`

**Decision:** `changes_required` — The native records support the player-facing scroll repair. The revised probe can still report restored isolation after an interrupted cast changes a surviving ally. It can also reject correct cleanup or legitimate movement.

## Continuation for Claude

Keep the correction focused on the probe. Use the actors captured before the control click when evaluating an interrupted cast, and distinguish their protected effects from effects an earlier probe cast created. Check exact command preservation while paused, then allow the actor’s own command to advance. The focused cases in the findings exercise each distinction. Follow the repository policy for rerunning the affected observer with the verified product package.

#### Findings

**R3-F1** · P2 · defect · blocks readiness — Interrupted release skips an ally first seen before the control click
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:559`; acceptance: —
- Trigger: An area-local ally enters after probe intake, is included in the pre-click baseline, and survives an interrupted control cast that replaces or extends one of its buffs.
- Expected: Release should evaluate every surviving actor for which it took a pre-click baseline and report any protected effect it could not restore.
- Actual: OtherActorsBuffs captures the live actor set before dispatch. Release builds beforeCleanup only from scrollIntakeBuffs.Keys at line 405. The pending-control loop at line 559 silently skips a surviving actor missing from that map. Cleanup can therefore remove the replacement without ever comparing that ally against its recorded original effect.
- Why it blocks / does not: The harness can permit another step after an ally has lost an effect or retained an altered expiry. An area-local actor can incur this change without affecting any of the four roster checks.
- Requested correction: Include surviving actors from the pending control baseline in the pre-cleanup reading. Treat a missing observation for a surviving baseline actor as an isolation fault instead of skipping it.
- Requested evidence: Exercise the release actor selection with an ally absent at intake and present before the click. A same-blueprint replacement removed by cleanup and an in-place expiry extension must each fail isolation. An untouched ally should pass.

**R5-F1** · P2 · defect · blocks readiness — The resumed check rejects the actor’s own movement
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:366`; acceptance: —
- Trigger: The witness actor has a free movement slot and a queued move to another destination that the engine starts during the half-second observation.
- Expected: The original active slots, ordered queue and destinations should survive withdrawal while paused. Once time advances, the actor should be free to execute its own move.
- Actual: After GameSeconds(0.5), the probe requires the active slots and queue to equal intake and the actor to have moved less than 0.05 metres. An intake move promoted into the free slot fails the first check even before the actor travels. The focused positive test supplies the same queue on both sides of the comparison.
- Why it blocks / does not: The required regression can report a queue-preservation failure precisely when the actor’s earlier move proceeds correctly. All four native witnesses had empty intake queues.
- Requested correction: Enforce exact command preservation at the paused withdrawal boundary. After time advances, check that neither witness ran and allow the actor’s own commands to progress.
- Requested evidence: Show a focused case where the original move retains its destination at withdrawal, then becomes active or completes after resumption. That case should pass. A witness left queued or started should still fail.

**R5-F2** · P2 · defect · blocks readiness — Removing an earlier probe buff can falsely fail isolation
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:560`; acceptance: —
- Trigger: A surviving ally still carries a recipient effect from an earlier probe cast when the next control baseline is captured, and release runs before that control’s post-cast check.
- Expected: Release should remove effects created by earlier probe casts and preserve the ally’s own effects. Restoring the actor to its intake state should pass this case.
- Actual: Line 560 passes the pre-click snapshot to ReleaseBuffFaults as the restoration baseline. If it contains an earlier probe-owned circle recipient, removing that recipient during cleanup makes BuffChanges report that its earlier instance is gone. The registered blueprint is enough to produce this fault even when the effect was absent at run intake and the interrupted control never changed it.
- Why it blocks / does not: A correctly restored fixture can receive a cleanup failure and halt the guarded session.
- Requested correction: Use the recorded caster ownership when judging which pre-click effects must survive final cleanup. Keep the checks for a lost ally-owned original and for any probe-owned effect left after cleanup.
- Requested evidence: Cover an empty intake, a reader-owned recipient present both before the click and before cleanup, and an empty final state. That sequence should pass. Losing an ally-owned original of the same blueprint should fail.

#### Prior finding assessments

- **R3-F1** — `fix_rejected` — Registration before dispatch and the pre-cleanup comparison now protect the retained ally present at run intake. The focused tests detect both replacement and extension for an actor supplied to the comparator. Release still omits a surviving ally captured only in the pending cast baseline, leaving the same interrupted-loss outcome possible.
- **R4-F1** — `fix_verified` — Both witness commands are removed by reference while paused, before the first wait. The engine predicate preserves unrelated queue entries. All four corrected native records show both witnesses absent before resumption, with neither started and zero displacement. R5-F1 concerns the separate verdict applied to legitimate movement afterward.

#### Evidence assessment

- **Inspected:** Controller mission, developer report, transcript guide, prior findings ledger, both gate receipts and logs, and the repository review and validation instructions.; The five-file repair diff from efd3c610c to H, including the probe, verdict helpers, domain tests and repair record. The production source matches package producer 6b80b5592. H changes only documentation after probe commit 561c1ef1e.; Named lab session summaries, structured harness results, loader identities and baseline UMM log. The four corrected sessions used package SHA-256 d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f and harness SHA-256 da61e075ff8d6e4e386b40923be872ea9896a9c3091f66f705929bf0354d11da.
- **Executed verification:** Both controller receipts and their log hashes match H. Production compilation passed. The magic-circle filter passed 19 tests in 3.0 seconds and loader-compat-probe passed 6 in 3.2 seconds, including the new witness and interrupted-control verdict tests.; The saved 05:41:50 baseline run at 90947fde6 recorded duplicate.final-live with the two reported Waking Rune identities. The wizard saw the refusal tooltip, inventory Use nominated the rogue, and the click produced zero cast rules. The prepared variant reported that Magic Circle was disabled.; The four corrected sessions at 16:33:11, 16:35:49, 16:38:26 and 16:40:10 UTC loaded the same mc-fix3 package and harness binary. All four transaction summaries record successful restoration and unchanged owner installation and saves. The timeout session also passed its residue check.; The 16:40:10 owner-stack record shows the wizard casting prepared Evil and reading Evil from inventory and belt without UMD. All four named circles appeared on their intended bearers at CL 5, with 3,000 seconds at application or 2,999.5 seconds at the belt observation. Each successful read spent one scroll and preserved slots. The Oracle qualified through its list, the rogue passed DC 23 after recorded failures, and the zero-rank fighter was refused.
- **Source inspection only:** The production exception requires both the GUID and blueprint name of one of the two identified encounter abilities. The scroll definitions, class eligibility, UMD rules, saved identifiers and module gate retain their existing implementations.; Static inspection of the repository-pinned Kingmaker 2.1.7b assembly confirms that InterruptAll(predicate) removes matching commands individually and that RemoveFinishedAndUpdateQueue can promote an eligible queue head into a free slot.; The remaining findings follow from the repair’s actor selection and comparisons. The four successful native sessions establish the outcomes for their recorded states.
- **Required gaps:** A focused interrupted-release case must cover a surviving actor present at the control click whose only baseline is the pre-click snapshot.; The resumed-witness verdict must accept an intake move that legitimately starts or completes after withdrawal.; The interrupted-release verdict must recognize successful removal of an earlier probe-owned effect that was already present before the control click.
- **Limitations:** All four corrected native sessions began with an empty queue on the witness actor and recorded controlCastPendingAtRelease=false. The native timeout occurred before a control cast. The interrupted buff replacements and extensions were exercised by the engine-free comparator tests.; The affected-stack reproduction used the two logged Waking Rune identities in the disposable prologue fixture. The player’s save and Waking Rune installation were not exercised. Module-off behavior and existing saved stock were assessed from the production change.; This review used read-only inspection of saved runs and engine contracts.

#### Summary

- **Delivered behavior:** Two Waking Rune encounter abilities previously triggered duplicate protection and disabled Magic Circle publication. The narrow identity exception restores the prepared spell and scroll routes while preserving withdrawal for a competing player spell. Native evidence also confirms grouped scribing, restricted Paladin access and ordinary UMD outcomes.
- **Scope reviewed:** Final correction for PR #274, covering both pending findings, the changed probe and tests, the production guard, and the baseline and corrected native records.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Merge and release remain owner decisions after the probe corrections receive review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a260da-38f9-7772-9f8a-4dc2d24d7c0d`, duration 901.1s, response sha256 `c6c69ffbccc3106d2e7bd349d8aeadf827ac038970ad77a529de5f16b4a432c2`, request `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r05-44c83b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "71c9e2567f75d02da6c9c29e2e37ce7a5c24b1c2",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native records support the player-facing scroll repair. The revised probe can still report restored isolation after an interrupted cast changes a surviving ally. It can also reject correct cleanup or legitimate movement.\n\n## Continuation for Claude\n\nKeep the correction focused on the probe. Use the actors captured before the control click when evaluating an interrupted cast, and distinguish their protected effects from effects an earlier probe cast created. Check exact command preservation while paused, then allow the actor\u2019s own command to advance. The focused cases in the findings exercise each distinction. Follow the repository policy for rerunning the affected observer with the verified product package.",
  "evidence_assessment": {
    "executed_verification": [
      "Both controller receipts and their log hashes match H. Production compilation passed. The magic-circle filter passed 19 tests in 3.0 seconds and loader-compat-probe passed 6 in 3.2 seconds, including the new witness and interrupted-control verdict tests.",
      "The saved 05:41:50 baseline run at 90947fde6 recorded duplicate.final-live with the two reported Waking Rune identities. The wizard saw the refusal tooltip, inventory Use nominated the rogue, and the click produced zero cast rules. The prepared variant reported that Magic Circle was disabled.",
      "The four corrected sessions at 16:33:11, 16:35:49, 16:38:26 and 16:40:10 UTC loaded the same mc-fix3 package and harness binary. All four transaction summaries record successful restoration and unchanged owner installation and saves. The timeout session also passed its residue check.",
      "The 16:40:10 owner-stack record shows the wizard casting prepared Evil and reading Evil from inventory and belt without UMD. All four named circles appeared on their intended bearers at CL 5, with 3,000 seconds at application or 2,999.5 seconds at the belt observation. Each successful read spent one scroll and preserved slots. The Oracle qualified through its list, the rogue passed DC 23 after recorded failures, and the zero-rank fighter was refused."
    ],
    "inspected": [
      "Controller mission, developer report, transcript guide, prior findings ledger, both gate receipts and logs, and the repository review and validation instructions.",
      "The five-file repair diff from efd3c610c to H, including the probe, verdict helpers, domain tests and repair record. The production source matches package producer 6b80b5592. H changes only documentation after probe commit 561c1ef1e.",
      "Named lab session summaries, structured harness results, loader identities and baseline UMM log. The four corrected sessions used package SHA-256 d70b0b2f35ea48d8294ba5e8bb3232c8c7174dddb91592a60a0956bee86ff48f and harness SHA-256 da61e075ff8d6e4e386b40923be872ea9896a9c3091f66f705929bf0354d11da."
    ],
    "limitations": [
      "All four corrected native sessions began with an empty queue on the witness actor and recorded controlCastPendingAtRelease=false. The native timeout occurred before a control cast. The interrupted buff replacements and extensions were exercised by the engine-free comparator tests.",
      "The affected-stack reproduction used the two logged Waking Rune identities in the disposable prologue fixture. The player\u2019s save and Waking Rune installation were not exercised. Module-off behavior and existing saved stock were assessed from the production change.",
      "This review used read-only inspection of saved runs and engine contracts."
    ],
    "required_gaps": [
      "A focused interrupted-release case must cover a surviving actor present at the control click whose only baseline is the pre-click snapshot.",
      "The resumed-witness verdict must accept an intake move that legitimately starts or completes after withdrawal.",
      "The interrupted-release verdict must recognize successful removal of an earlier probe-owned effect that was already present before the control click."
    ],
    "source_inspection_only": [
      "The production exception requires both the GUID and blueprint name of one of the two identified encounter abilities. The scroll definitions, class eligibility, UMD rules, saved identifiers and module gate retain their existing implementations.",
      "Static inspection of the repository-pinned Kingmaker 2.1.7b assembly confirms that InterruptAll(predicate) removes matching commands individually and that RemoveFinishedAndUpdateQueue can promote an eligible queue head into a free slot.",
      "The remaining findings follow from the repair\u2019s actor selection and comparisons. The four successful native sessions establish the outcomes for their recorded states."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "OtherActorsBuffs captures the live actor set before dispatch. Release builds beforeCleanup only from scrollIntakeBuffs.Keys at line 405. The pending-control loop at line 559 silently skips a surviving actor missing from that map. Cleanup can therefore remove the replacement without ever comparing that ally against its recorded original effect.",
      "blocking_rationale": "The harness can permit another step after an ally has lost an effect or retained an altered expiry. An area-local actor can incur this change without affecting any of the four roster checks.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Release should evaluate every surviving actor for which it took a pre-click baseline and report any protected effect it could not restore.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 559
      },
      "priority": "P2",
      "requested_correction": "Include surviving actors from the pending control baseline in the pre-cleanup reading. Treat a missing observation for a surviving baseline actor as an isolation fault instead of skipping it.",
      "requested_evidence": "Exercise the release actor selection with an ally absent at intake and present before the click. A same-blueprint replacement removed by cleanup and an in-place expiry extension must each fail isolation. An untouched ally should pass.",
      "title": "Interrupted release skips an ally first seen before the control click",
      "trigger": "An area-local ally enters after probe intake, is included in the pre-click baseline, and survives an interrupted control cast that replaces or extends one of its buffs."
    },
    {
      "acceptance_ids": [],
      "actual": "After GameSeconds(0.5), the probe requires the active slots and queue to equal intake and the actor to have moved less than 0.05 metres. An intake move promoted into the free slot fails the first check even before the actor travels. The focused positive test supplies the same queue on both sides of the comparison.",
      "blocking_rationale": "The required regression can report a queue-preservation failure precisely when the actor\u2019s earlier move proceeds correctly. All four native witnesses had empty intake queues.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The original active slots, ordered queue and destinations should survive withdrawal while paused. Once time advances, the actor should be free to execute its own move.",
      "id": "R5-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 366
      },
      "priority": "P2",
      "requested_correction": "Enforce exact command preservation at the paused withdrawal boundary. After time advances, check that neither witness ran and allow the actor\u2019s own commands to progress.",
      "requested_evidence": "Show a focused case where the original move retains its destination at withdrawal, then becomes active or completes after resumption. That case should pass. A witness left queued or started should still fail.",
      "title": "The resumed check rejects the actor\u2019s own movement",
      "trigger": "The witness actor has a free movement slot and a queued move to another destination that the engine starts during the half-second observation."
    },
    {
      "acceptance_ids": [],
      "actual": "Line 560 passes the pre-click snapshot to ReleaseBuffFaults as the restoration baseline. If it contains an earlier probe-owned circle recipient, removing that recipient during cleanup makes BuffChanges report that its earlier instance is gone. The registered blueprint is enough to produce this fault even when the effect was absent at run intake and the interrupted control never changed it.",
      "blocking_rationale": "A correctly restored fixture can receive a cleanup failure and halt the guarded session.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Release should remove effects created by earlier probe casts and preserve the ally\u2019s own effects. Restoring the actor to its intake state should pass this case.",
      "id": "R5-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 560
      },
      "priority": "P2",
      "requested_correction": "Use the recorded caster ownership when judging which pre-click effects must survive final cleanup. Keep the checks for a lost ally-owned original and for any probe-owned effect left after cleanup.",
      "requested_evidence": "Cover an empty intake, a reader-owned recipient present both before the click and before cleanup, and an empty final state. That sequence should pass. Losing an ally-owned original of the same blueprint should fail.",
      "title": "Removing an earlier probe buff can falsely fail isolation",
      "trigger": "A surviving ally still carries a recipient effect from an earlier probe cast when the next control baseline is captured, and release runs before that control\u2019s post-cast check."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F1",
      "rationale": "Registration before dispatch and the pre-cleanup comparison now protect the retained ally present at run intake. The focused tests detect both replacement and extension for an actor supplied to the comparator. Release still omits a surviving ally captured only in the pending cast baseline, leaving the same interrupted-loss outcome possible."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "Both witness commands are removed by reference while paused, before the first wait. The engine predicate preserves unrelated queue entries. All four corrected native records show both witnesses absent before resumption, with neither started and zero displacement. R5-F1 concerns the separate verdict applied to legitimate movement afterward."
    }
  ],
  "request_id": "kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r05-44c83b",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Two Waking Rune encounter abilities previously triggered duplicate protection and disabled Magic Circle publication. The narrow identity exception restores the prepared spell and scroll routes while preserving withdrawal for a competing player spell. Native evidence also confirms grouped scribing, restricted Paladin access and ordinary UMD outcomes.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Merge and release remain owner decisions after the probe corrections receive review."
    ],
    "scope_reviewed": "Final correction for PR #274, covering both pending findings, the changed probe and tests, the production guard, and the baseline and corrected native records.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
