<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r09-review part=1/1 sha256=c4765625c749c5ccbaf47b7a20648086da2ad0a1656c8bbf0197fec21d6bbca7 -->
### Codex GPT-6.2 Astra — review — round 9 — candidate `910b044bb7`

**Decision:** `changes_required` — Both round 8 fixes are verified. One defect remains. An interrupted reload can pass its guarded control after the probe has already detected a missing hotbar binding or an incorrect saved classification.

Continuation for Codex

Make the failed reload check reach the session verdict before the expected timeout or abort can consume it. Ending the probe when its initial snapshot fails validation would address the demonstrated case. Keep the isolation verdict tied to cleanup. Verify the correction with one missing-pin case and the retained valid controls. If the observer changes, rerun the affected guarded cold-load recipe and the focused gate. Reuse the accepted gameplay and presentation evidence with its original producers.

#### Findings

**R9-F1** · P2 · defect · blocks readiness — An interrupted reload can qualify after detecting a missing saved pin
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPersistence.cs:226`; acceptance: TU-25, TU-29, TU-36
- Trigger: The timeout or abort launch restores both affected units and the cleric’s Turn action, but its saved hotbar slot is empty when FinalReload inspects it.
- Expected: A failed check made before the interruption reaches the guarded verdict. Any timeout and disposal outcomes that also occur remain identifiable.
- Actual: FinalReload adds the missing-binding error at line 217, then yields at line 226 to await recovery. Poll returns while the iterator is running. If the control interrupts here, the pending error never reaches the termination record. The adjacent saved-classification check has the same behavior. The candidate reader accepted both interrupted records with the pin cleared in memory.
- Why it blocks / does not: A fresh process can observe a failure of required save/load behavior and still earn a passing session verdict. A successful load in a different process cannot account for that observation.
- Requested correction: Finish the probe on a failed initial reload check before waiting for recovery, or preserve its accumulated failures through interruption and have the reader reject them.
- Requested evidence: Exercise the existing initial check with the feat and action present but the saved pin missing. Show that the guarded verdict identifies the binding failure and rejects the control. The valid timeout and abort records should still qualify.

#### Prior finding assessments

- **R7-F1** — `fix_verified` — Finish now composes cold-observer disposal with the active reload outcome before recording the step. The 153919Z abort retained the run timeout and disposal exception, recorded the observer still owned and isolation false, and refused the next step. Launch-end retry released the observer while both recorded isolation verdicts stayed false.
- **R8-F1** — `fix_verified` — The session reader now checks the exact reported failure, termination, observer ownership, ordered continuation events and retry result. The retained 150823Z replays and independent 153919Z replays verify rejection of the altered outcomes named in R8-F1. R9-F1 occurs earlier, while a detected probe error is still awaiting publication.

#### Evidence assessment

- **Inspected:** The fixed request, mission, both owner amendments, acceptance matrix, repository review instructions, prior findings ledger and six-file correction diff.; HarnessRunner, ProbeSlot, TurnUndeadProbe.Poll and Release, FinalReload, the guarded session reader and recipe, and the 150823Z and 153919Z cleanup records.; The final acceptance index, retained vanilla and CotW gameplay and presentation records, classification reconciliation, icon catalog and capture references.
- **Executed verification:** The controller receipt and matching log confirm production compilation and 25 of 25 Turn Undead tests passing on the submitted commit in 4.3 seconds. Receipt SHA-256 is 796e594907261685c3b340e5dbda7df5fddff8f59c04dec04f690a2df5909594.; Guarded run 153919Z records five launches on bf50dc5789ae9294c81fe11b0049a662a314ef10. Only documentation and evidence differ between that producer and the submitted head. Transaction 6fafce6d1c1245c7a60cc8f0263a5aa2 completed with registry restoration and verified owner installation and saves.; The normal reload recorded zero new initial saves, zero mindless recoveries and one owned intelligent recovery at DC 12. It occurred at game time 43243.52 against a scheduled 43243.489. The partly spent pool stayed at two uses.; I replayed the candidate reader against the three expected-failure controls from 153919Z. All three qualified. It rejected each of five altered outcomes covering a missing continuation, an extra cleanup error, an extra launch error, a failed retry and a forbidden step start. In separate timeout and abort replays, clearing the observed pin while retaining the feat and its grant produced zero reader problems.; I verified both supplied originals against the production sources, checked the 64×64 and 128×128 RGBA exports against the runtime files, counted ten catalog consumers, and confirmed 29 mindless and 110 intelligent fixture identities, including all six amended martial cyclopes.
- **Source inspection only:** FinalReload records binding and classification failures before yielding. TurnUndeadProbe.Poll publishes those failures only when the iterator finishes. Release forwards cleanup outcomes on interruption.
- **Required gaps:** R9-F1 requires evidence that an already-detected reload failure causes the interrupted control to fail the guarded session.
- **Limitations:** Native conclusions use the retained guarded observations. The missing-pin counterexample was an in-memory reader replay. The actual 153919Z loads recorded the correct pin.; The foreground shell transcript and raw game captures are outside the review snapshot. The controller gate log and the capture identities are available in the supplied records.

#### Summary

- **Delivered behavior:** The retained evidence supports all four native channel sources, CotW’s additional paladin payment route, friendly and hostile undead targeting, source-specific saves and costs, intelligent recovery, mindless expiry, flight in both combat modes, protections, persistence and both icon roles. The cleanup controls now distinguish release at the step boundary from successful retry at launch end.
- **Scope reviewed:** Final Turn Undead checkpoint on draft PR #230, with round 9 inspection focused on interrupted reloads, guarded verdicts and their effect on the accepted evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge the supplied artwork in the retained [vanilla feat selection](<C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/03-native-feat-rows/harness/turn-undead-feat.png>) and [CotW action submenu](<C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T061302Z-umm-0.31.1-turn-undead-final-cotw-controls/02-native-palette-and-pin/harness/turn-undead-palette.png>).; Make the final draft PR acceptance decision after the controller completes the review workflow.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 2, sha256 `e2794ae0a7999a1a655edf8b3b5255f0749a079b03de5624fec7a544ce996823`.

Codex CLI `0.172.0`, thread `01a22d23-95bd-7eb2-9835-59487818f261`, duration 721.5s, response sha256 `5ba4eea19b29b97145476358c959f99f53278cb7a040942f6f3b9363fceb745a`, request `kmg-codex-turn-undead-20261129123832-cc13-r09-b37f8b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "910b044bb7a0c648c2f54de6d290c72b7030f3d7",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Both round 8 fixes are verified. One defect remains. An interrupted reload can pass its guarded control after the probe has already detected a missing hotbar binding or an incorrect saved classification.\n\nContinuation for Codex\n\nMake the failed reload check reach the session verdict before the expected timeout or abort can consume it. Ending the probe when its initial snapshot fails validation would address the demonstrated case. Keep the isolation verdict tied to cleanup. Verify the correction with one missing-pin case and the retained valid controls. If the observer changes, rerun the affected guarded cold-load recipe and the focused gate. Reuse the accepted gameplay and presentation evidence with its original producers.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log confirm production compilation and 25 of 25 Turn Undead tests passing on the submitted commit in 4.3 seconds. Receipt SHA-256 is 796e594907261685c3b340e5dbda7df5fddff8f59c04dec04f690a2df5909594.",
      "Guarded run 153919Z records five launches on bf50dc5789ae9294c81fe11b0049a662a314ef10. Only documentation and evidence differ between that producer and the submitted head. Transaction 6fafce6d1c1245c7a60cc8f0263a5aa2 completed with registry restoration and verified owner installation and saves.",
      "The normal reload recorded zero new initial saves, zero mindless recoveries and one owned intelligent recovery at DC 12. It occurred at game time 43243.52 against a scheduled 43243.489. The partly spent pool stayed at two uses.",
      "I replayed the candidate reader against the three expected-failure controls from 153919Z. All three qualified. It rejected each of five altered outcomes covering a missing continuation, an extra cleanup error, an extra launch error, a failed retry and a forbidden step start. In separate timeout and abort replays, clearing the observed pin while retaining the feat and its grant produced zero reader problems.",
      "I verified both supplied originals against the production sources, checked the 64\u00d764 and 128\u00d7128 RGBA exports against the runtime files, counted ten catalog consumers, and confirmed 29 mindless and 110 intelligent fixture identities, including all six amended martial cyclopes."
    ],
    "inspected": [
      "The fixed request, mission, both owner amendments, acceptance matrix, repository review instructions, prior findings ledger and six-file correction diff.",
      "HarnessRunner, ProbeSlot, TurnUndeadProbe.Poll and Release, FinalReload, the guarded session reader and recipe, and the 150823Z and 153919Z cleanup records.",
      "The final acceptance index, retained vanilla and CotW gameplay and presentation records, classification reconciliation, icon catalog and capture references."
    ],
    "limitations": [
      "Native conclusions use the retained guarded observations. The missing-pin counterexample was an in-memory reader replay. The actual 153919Z loads recorded the correct pin.",
      "The foreground shell transcript and raw game captures are outside the review snapshot. The controller gate log and the capture identities are available in the supplied records."
    ],
    "required_gaps": [
      "R9-F1 requires evidence that an already-detected reload failure causes the interrupted control to fail the guarded session."
    ],
    "source_inspection_only": [
      "FinalReload records binding and classification failures before yielding. TurnUndeadProbe.Poll publishes those failures only when the iterator finishes. Release forwards cleanup outcomes on interruption."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-25",
        "TU-29",
        "TU-36"
      ],
      "actual": "FinalReload adds the missing-binding error at line 217, then yields at line 226 to await recovery. Poll returns while the iterator is running. If the control interrupts here, the pending error never reaches the termination record. The adjacent saved-classification check has the same behavior. The candidate reader accepted both interrupted records with the pin cleared in memory.",
      "blocking_rationale": "A fresh process can observe a failure of required save/load behavior and still earn a passing session verdict. A successful load in a different process cannot account for that observation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A failed check made before the interruption reaches the guarded verdict. Any timeout and disposal outcomes that also occur remain identifiable.",
      "id": "R9-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPersistence.cs",
        "line": 226
      },
      "priority": "P2",
      "requested_correction": "Finish the probe on a failed initial reload check before waiting for recovery, or preserve its accumulated failures through interruption and have the reader reject them.",
      "requested_evidence": "Exercise the existing initial check with the feat and action present but the saved pin missing. Show that the guarded verdict identifies the binding failure and rejects the control. The valid timeout and abort records should still qualify.",
      "title": "An interrupted reload can qualify after detecting a missing saved pin",
      "trigger": "The timeout or abort launch restores both affected units and the cleric\u2019s Turn action, but its saved hotbar slot is empty when FinalReload inspects it."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F1",
      "rationale": "Finish now composes cold-observer disposal with the active reload outcome before recording the step. The 153919Z abort retained the run timeout and disposal exception, recorded the observer still owned and isolation false, and refused the next step. Launch-end retry released the observer while both recorded isolation verdicts stayed false."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "The session reader now checks the exact reported failure, termination, observer ownership, ordered continuation events and retry result. The retained 150823Z replays and independent 153919Z replays verify rejection of the altered outcomes named in R8-F1. R9-F1 occurs earlier, while a detected probe error is still awaiting publication."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r09-b37f8b",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The retained evidence supports all four native channel sources, CotW\u2019s additional paladin payment route, friendly and hostile undead targeting, source-specific saves and costs, intelligent recovery, mindless expiry, flight in both combat modes, protections, persistence and both icon roles. The cleanup controls now distinguish release at the step boundary from successful retry at launch end.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the supplied artwork in the retained [vanilla feat selection](<C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/03-native-feat-rows/harness/turn-undead-feat.png>) and [CotW action submenu](<C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T061302Z-umm-0.31.1-turn-undead-final-cotw-controls/02-native-palette-and-pin/harness/turn-undead-palette.png>).",
      "Make the final draft PR acceptance decision after the controller completes the review workflow."
    ],
    "scope_reviewed": "Final Turn Undead checkpoint on draft PR #230, with round 9 inspection focused on interrupted reloads, guarded verdicts and their effect on the accepted evidence.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
