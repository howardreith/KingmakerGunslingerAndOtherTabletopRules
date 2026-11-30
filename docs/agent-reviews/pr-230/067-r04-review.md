<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r04-review part=1/1 sha256=ea52d0c7ea726f13602d705867c97d3cb561ea6c1e4717add83262079c4d6de7 -->
### Codex GPT-6.2 Astra — review — round 4 — candidate `35580ce4a7`

**Decision:** `checkpoint_passed` — Both round-three defects are fixed. The registration loop checks the live localization packs before every factory invocation, and both levels of the late-baseline control preserve independent test failures. The focused gate, restored registration transaction and retained native cleric cast satisfy the intermediate exit conditions.

#### Findings

**R4-F1** · P3 · optional_polish · non-blocking — The missing-Duration control can pass if the ordinary check is removed
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1456`; acceptance: TU-36
- Trigger: A later edit removes the unconditional ObserveRegistrationText call at line 1447 while leaving the private-input call in place.
- Expected: The missing-Duration control should also detect removal of the ordinary per-iteration check.
- Actual: The ordinary check reads the healthy live input. The fault branch then calls ObserveRegistrationText again with the private dictionary. Removing the ordinary call would leave this control green.
- Why it blocks / does not: The ordinary call is present at the correct point, and the guarded run demonstrates the shared check, stopped invocation and slot refusal. This is a weakness in future regression coverage.
- Requested correction: When next editing this control, retain its independent check of the live baseline and pass the selected live or private input through one common pre-invocation call.
- Requested evidence: The existing control should show one completed registration and a refused second invocation through that common call site.

#### Prior finding assessments

- **R3-F1** — `fix_verified` — The loop rereads the applicable packs and required keys before invoking the factory. In the lateMissingDuration row, one healthy registration completed. The second invocation never started, the private CurrentPack key stayed absent, the cleanup report named KMG.TurnUndead.Duration and the slot refused its next Begin.
- **R3-F2** — `fix_verified` — Both wrapper levels now add independent assertions to their test verdicts. The focused replay accepted the recorded lateUnreadablePack row and surfaced the added cleric progression assertion when introduced at either level, with the same cleanup failure and slot refusal.

#### Evidence assessment

- **Inspected:** The enrolled mission, acceptance matrix, repository validation instructions, prior findings and controller receipt.; The 72a7d8028..35580ce4a repair diff, both registration wrapper levels, the shared verdict functions, the retained-record test and LocalizationService.RegisterInPack.; The installed-reference contract extracts, native run records, classification policy, source costs, submenu placement and icon consumers.
- **Executed verification:** The controller receipt for 35580ce4a records successful production compilation and 25 of 25 focused Turn Undead tests passing in 4.6 seconds, including the retained late-baseline replay.; Guarded CotW run 20261130T025441Z records all three steps passing on producer 94400f1b6. All ten ordinary registration cases reached their expected outcomes. Transaction 73d8e094bf244d93977feccb207fde9f records matching registry hashes, verified owner installation integrity and all 95 owner save files unchanged.; Retained vanilla run 20261129T031853Z on producer 03b3c5159 records a successful cleric cast, one channel use spent from 6 to 5, and a skeleton failing its initial Will save at DC 15. Its distance from the caster increased from 2.03 m to 13.81 m over the 13-second sample.; Read-only hash checks matched both production art masters to the supplied originals and both runtime PNGs to their recorded export hashes.
- **Source inspection only:** The unconditional live-pack check is inside the registration loop after each frame yield. The missing-Duration control exercises the same checker and invocation decision through a second call on private input.; The product source and first-turn probe are unchanged from the retained vanilla producer. The implementation uses the native Frightened condition and an owned effect with intelligent-only repeat saves.
- **Required gaps:** none
- **Limitations:** This read-only review used the controller receipt and committed native projections. The raw game logs and binaries remained in the lab.; The latest registration run used the candidate's parent, 94400f1b6. Only documentation and evidence files changed between that producer and the reviewed commit. The first-turn observation retains its separate producer identity.

#### Summary

- **Delivered behavior:** The private cleric action spends its existing channel use and produces native flight after a failed Will save. The 2.1.7b contract records identify the four source bindings, the separate CotW paladin payment route, immunity and resistance seams, and the adaptation that frightened undead flee from visible enemies.
- **Scope reviewed:** Round-four correction of the intermediate native-contract-and-first-turn checkpoint on draft PR #230.
- **Pending later-phase work:** Complete normal feat acquisition, remaining source and multiclass cases, the installed undead census, modifier and protection checks, turn-based execution and save/load coverage.; Verify the rendered feat, action, submenu, tooltip and hotbar consumers using both supplied icons.; Perform the authorized evidence-history cleanup at the scheduled idle boundary before the final candidate's gates and independent review.
- **Unresolved questions:** none
- **Remaining owner review:** Judge the two icons in their rendered game contexts and make the final acceptance decision after the remaining feature evidence is available.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22a64-a0a6-7270-af70-8d19cb61fb25`, duration 667.9s, response sha256 `b243b06795dcb4d1a9cf41f0a54c2bbe89b4eaec868773b1f880da6be3720af6`, request `kmg-codex-turn-undead-20261129123832-cc13-r04-00a260`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "35580ce4a75a4af662f155d28972b6774132ed09",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "checkpoint_passed",
  "decision_rationale": "Both round-three defects are fixed. The registration loop checks the live localization packs before every factory invocation, and both levels of the late-baseline control preserve independent test failures. The focused gate, restored registration transaction and retained native cleric cast satisfy the intermediate exit conditions.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for 35580ce4a records successful production compilation and 25 of 25 focused Turn Undead tests passing in 4.6 seconds, including the retained late-baseline replay.",
      "Guarded CotW run 20261130T025441Z records all three steps passing on producer 94400f1b6. All ten ordinary registration cases reached their expected outcomes. Transaction 73d8e094bf244d93977feccb207fde9f records matching registry hashes, verified owner installation integrity and all 95 owner save files unchanged.",
      "Retained vanilla run 20261129T031853Z on producer 03b3c5159 records a successful cleric cast, one channel use spent from 6 to 5, and a skeleton failing its initial Will save at DC 15. Its distance from the caster increased from 2.03 m to 13.81 m over the 13-second sample.",
      "Read-only hash checks matched both production art masters to the supplied originals and both runtime PNGs to their recorded export hashes."
    ],
    "inspected": [
      "The enrolled mission, acceptance matrix, repository validation instructions, prior findings and controller receipt.",
      "The 72a7d8028..35580ce4a repair diff, both registration wrapper levels, the shared verdict functions, the retained-record test and LocalizationService.RegisterInPack.",
      "The installed-reference contract extracts, native run records, classification policy, source costs, submenu placement and icon consumers."
    ],
    "limitations": [
      "This read-only review used the controller receipt and committed native projections. The raw game logs and binaries remained in the lab.",
      "The latest registration run used the candidate's parent, 94400f1b6. Only documentation and evidence files changed between that producer and the reviewed commit. The first-turn observation retains its separate producer identity."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The unconditional live-pack check is inside the registration loop after each frame yield. The missing-Duration control exercises the same checker and invocation decision through a second call on private input.",
      "The product source and first-turn probe are unchanged from the retained vanilla producer. The implementation uses the native Frightened condition and an owned effect with intelligent-only repeat saves."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The ordinary check reads the healthy live input. The fault branch then calls ObserveRegistrationText again with the private dictionary. Removing the ordinary call would leave this control green.",
      "blocking_rationale": "The ordinary call is present at the correct point, and the guarded run demonstrates the shared check, stopped invocation and slot refusal. This is a weakness in future regression coverage.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The missing-Duration control should also detect removal of the ordinary per-iteration check.",
      "id": "R4-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1456
      },
      "priority": "P3",
      "requested_correction": "When next editing this control, retain its independent check of the live baseline and pass the selected live or private input through one common pre-invocation call.",
      "requested_evidence": "The existing control should show one completed registration and a refused second invocation through that common call site.",
      "title": "The missing-Duration control can pass if the ordinary check is removed",
      "trigger": "A later edit removes the unconditional ObserveRegistrationText call at line 1447 while leaving the private-input call in place."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "The loop rereads the applicable packs and required keys before invoking the factory. In the lateMissingDuration row, one healthy registration completed. The second invocation never started, the private CurrentPack key stayed absent, the cleanup report named KMG.TurnUndead.Duration and the slot refused its next Begin."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F2",
      "rationale": "Both wrapper levels now add independent assertions to their test verdicts. The focused replay accepted the recorded lateUnreadablePack row and surfaced the added cleric progression assertion when introduced at either level, with the same cleanup failure and slot refusal."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r04-00a260",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private cleric action spends its existing channel use and produces native flight after a failed Will save. The 2.1.7b contract records identify the four source bindings, the separate CotW paladin payment route, immunity and resistance seams, and the adaptation that frightened undead flee from visible enemies.",
    "pending_later_phase_work": [
      "Complete normal feat acquisition, remaining source and multiclass cases, the installed undead census, modifier and protection checks, turn-based execution and save/load coverage.",
      "Verify the rendered feat, action, submenu, tooltip and hotbar consumers using both supplied icons.",
      "Perform the authorized evidence-history cleanup at the scheduled idle boundary before the final candidate's gates and independent review."
    ],
    "remaining_owner_review": [
      "Judge the two icons in their rendered game contexts and make the final acceptance decision after the remaining feature evidence is available."
    ],
    "scope_reviewed": "Round-four correction of the intermediate native-contract-and-first-turn checkpoint on draft PR #230.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
