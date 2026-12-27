<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r03-review part=1/1 sha256=edda600573931df9b5eebee14a7d0a1fac3fabd958d8b5bab518d1f4e60ae466 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `1c6ecf38a9`

**Decision:** `ready_for_owner_review` — All three pending findings are verified fixed. The matched DATA runs demonstrate independent turn-based comparisons, correct attribution of movement during restraint, and enforcement of the effective step allowance. The corrected product passes all five replacement launches, including same-turn arrival after paid escape. The required focused gate passed on the exact candidate. No blocking findings remain.

#### Findings

None.

#### Prior finding assessments

- **R1-F3** — `fix_verified` — The replacement observer restores position and facing between turn-based attempts and obtains independent activations and grips. Both DATA runs record identical starts and goals for the free field control, helper, rider pointer and mount selection. On the uncorrected build, the helper's 2.000 m transport is followed by a restored, in-reach attack comparison with zero approach. The subsequent release control starts with 7.620 m available and completes 7.200 m successfully despite the earlier failed movement check. Ignored inputs are distinguished from dispatched requests.
- **R2-F1** — `fix_verified` — The revised acceptance table agrees with the grip-bounded records. The historical 4.527 m observation is correctly qualified as 3.805 m before departure, and the replacement approach records 4.492 m while held. Both ignored pointer cases are identified separately from the direct helper. The five reported negative-copy counts of 15, 15, 17, 15 and 16 match both replacement runs.
- **R2-F2** — `fix_verified` — TravelFaults and the insufficient-allowance mutation now use atClick when available. Both DATA runs show the ordinary 7.620 m allowance becoming an effective 2.286 m step allowance. The legitimate 1.200 m step succeeds without movement charge, and longerThanAStep is rejected specifically for exceeding the effective allowance.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository instructions, validation policy, review workflow, developer report, controller gate receipt and prior findings ledger.; The complete seven-file repair diff from 7e4ab949ea886a647ed595fae1702f11ae36a951, including the four new native records and the revised acceptance notes.; BlackTentaclesMountedTravelProbe.cs, BlackTentaclesHoldWatch.cs and affected callers in BlackTentaclesMountedProbe.cs, including fixture restoration, attack reach, input dispatch, release controls, arrival verification and negative verdict copies.; The mounted adapter, live-field lookup, exact release recognition, loader admission, pinned recipe, domain tests, player guide and historical acceptance records.; Confirmed that production source is unchanged from native producer 12c37dea8642185ad60fd4f7524b4fd0f28145b7 and harness source is unchanged from observer commit 16b179ba2b86c8bcf9f27d9e78844de92914bc77.
- **Executed verification:** Verified the controller receipt and matching log hash for the focused black-tentacles gate on 1c6ecf38a9060c4d24b8084c78f109cb822983f6. Production compilation passed and all 18 selected tests passed in a 5.7-second gate.; Confirmed the recorded DATA comparison between 20261227T002357Z and 20261227T003618Z using identical observer DLL 4cf2426bceb8efc6c564296d7d842501cd45e86219d5b22793a185b8880692e2, UMM 0.31.1 and public KMC 0.3.1. The uncorrected product reproduced transport. The corrected product passed all five launches.; Cross-checked 13 independently prepared rider-only attempts per comparison run against distinct applied grip events, fresh budgets, empty command state and restored geometry. The corrected run recorded zero horse displacement and zero movement debit throughout all 18 watched holds.; Confirmed the corrected DATA arrival retained the original horse UnitMoveTo through Success, traveled 4.000 m, finished 0.027 m from the requested goal and charged only the horse 1.560 seconds of movement during the same paid-escape activation. Both budgets renewed on the next turn.; Confirmed recorded DATA neighboring scenarios for both release orders, the unmounted companion, delayed arrival, interruption by dispel, a second pair, real-time Auto behavior and queued-order continuity through failure and retry.; Checked the DATA offline safety receipt for 268 passes and 126 required scenarios, the five-release contract receipt, and the matching candidate script and recipe hashes. The four new native session records report successful restoration, unchanged installation and 95 protected saves unchanged.; Verified snapshot HEAD, mission digest, repair scope and git diff --check.
- **Source inspection only:** Reviewed the exact-pair ownership and generation guards, live rider restraint lookup, cancellation prefixes and preservation of unrelated movement restrictions.; Reviewed the fixture's between-attempt translocation, fresh activation and field setup, and the synchronized movement-allowance fallback for direct orders.; Reviewed loader identity admission and the offline binding-check implementation. No build, installation, game or network workflow was run by the reviewer.
- **Required gaps:** none
- **Limitations:** This review was read-only. Native execution is supported by the committed structured DATA observations and restoration records. The foreground developer transcript and private raw runtime logs were unavailable.; The native qualification covers public KMC 0.3.1. Version 0.3.0 remains offline-only. Versions 0.2.22, 0.2.23 and 0.2.30 were not run with this repair.; The sanitized arrival record omits the precombat turn-setting value. The fixture source, precombat state, subsequent combat observations and paid-action records support the reported encounter setup.; The documented identical-position reset applies to the turn-based comparisons. Real-time attempts use successive return paths with fresh fields. Their corresponding recorded starts and goals differ by less than 0.01 m between builds.; Other mods, alternative mount types and saving while only the rider is held remain outside the demonstrated native coverage.

#### Summary

- **Delivered behavior:** The exact mounted-pair adapter prevents voluntary travel while either actor is held, preserves independent escape payments and stationary attacks, and permits legal movement after release. Matched DATA evidence demonstrates the original failure and corrected behavior, including arrival within the same paid-escape turn.
- **Scope reviewed:** Round 3 repair and acceptance evidence, including adjacent movement admission and execution, pending attack and escape preservation, direct and pointer input paths, step accounting, edge travel, attack approach and charge, real-time queue continuity, delayed and ordinary arrival, independent grip ownership, cleanup, exact provider recognition and restoration records.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Owner evaluation of the draft PR and its documented compatibility limits.; Any subsequent merge, release or broader qualification decision remains with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b4ff-e743-7f80-b351-45f753c46cd9`, duration 276.4s, response sha256 `c1e24b33c9e7355f6fc0f0fd73e137cea06adc8d2fd0d847d1ce7dc00b3933a3`, request `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r03-063378`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1c6ecf38a9060c4d24b8084c78f109cb822983f6",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All three pending findings are verified fixed. The matched DATA runs demonstrate independent turn-based comparisons, correct attribution of movement during restraint, and enforcement of the effective step allowance. The corrected product passes all five replacement launches, including same-turn arrival after paid escape. The required focused gate passed on the exact candidate. No blocking findings remain.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller receipt and matching log hash for the focused black-tentacles gate on 1c6ecf38a9060c4d24b8084c78f109cb822983f6. Production compilation passed and all 18 selected tests passed in a 5.7-second gate.",
      "Confirmed the recorded DATA comparison between 20261227T002357Z and 20261227T003618Z using identical observer DLL 4cf2426bceb8efc6c564296d7d842501cd45e86219d5b22793a185b8880692e2, UMM 0.31.1 and public KMC 0.3.1. The uncorrected product reproduced transport. The corrected product passed all five launches.",
      "Cross-checked 13 independently prepared rider-only attempts per comparison run against distinct applied grip events, fresh budgets, empty command state and restored geometry. The corrected run recorded zero horse displacement and zero movement debit throughout all 18 watched holds.",
      "Confirmed the corrected DATA arrival retained the original horse UnitMoveTo through Success, traveled 4.000 m, finished 0.027 m from the requested goal and charged only the horse 1.560 seconds of movement during the same paid-escape activation. Both budgets renewed on the next turn.",
      "Confirmed recorded DATA neighboring scenarios for both release orders, the unmounted companion, delayed arrival, interruption by dispel, a second pair, real-time Auto behavior and queued-order continuity through failure and retry.",
      "Checked the DATA offline safety receipt for 268 passes and 126 required scenarios, the five-release contract receipt, and the matching candidate script and recipe hashes. The four new native session records report successful restoration, unchanged installation and 95 protected saves unchanged.",
      "Verified snapshot HEAD, mission digest, repair scope and git diff --check."
    ],
    "inspected": [
      "The enrolled mission, repository instructions, validation policy, review workflow, developer report, controller gate receipt and prior findings ledger.",
      "The complete seven-file repair diff from 7e4ab949ea886a647ed595fae1702f11ae36a951, including the four new native records and the revised acceptance notes.",
      "BlackTentaclesMountedTravelProbe.cs, BlackTentaclesHoldWatch.cs and affected callers in BlackTentaclesMountedProbe.cs, including fixture restoration, attack reach, input dispatch, release controls, arrival verification and negative verdict copies.",
      "The mounted adapter, live-field lookup, exact release recognition, loader admission, pinned recipe, domain tests, player guide and historical acceptance records.",
      "Confirmed that production source is unchanged from native producer 12c37dea8642185ad60fd4f7524b4fd0f28145b7 and harness source is unchanged from observer commit 16b179ba2b86c8bcf9f27d9e78844de92914bc77."
    ],
    "limitations": [
      "This review was read-only. Native execution is supported by the committed structured DATA observations and restoration records. The foreground developer transcript and private raw runtime logs were unavailable.",
      "The native qualification covers public KMC 0.3.1. Version 0.3.0 remains offline-only. Versions 0.2.22, 0.2.23 and 0.2.30 were not run with this repair.",
      "The sanitized arrival record omits the precombat turn-setting value. The fixture source, precombat state, subsequent combat observations and paid-action records support the reported encounter setup.",
      "The documented identical-position reset applies to the turn-based comparisons. Real-time attempts use successive return paths with fresh fields. Their corresponding recorded starts and goals differ by less than 0.01 m between builds.",
      "Other mods, alternative mount types and saving while only the rider is held remain outside the demonstrated native coverage."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Reviewed the exact-pair ownership and generation guards, live rider restraint lookup, cancellation prefixes and preservation of unrelated movement restrictions.",
      "Reviewed the fixture's between-attempt translocation, fresh activation and field setup, and the synchronized movement-allowance fallback for direct orders.",
      "Reviewed loader identity admission and the offline binding-check implementation. No build, installation, game or network workflow was run by the reviewer."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The replacement observer restores position and facing between turn-based attempts and obtains independent activations and grips. Both DATA runs record identical starts and goals for the free field control, helper, rider pointer and mount selection. On the uncorrected build, the helper's 2.000 m transport is followed by a restored, in-reach attack comparison with zero approach. The subsequent release control starts with 7.620 m available and completes 7.200 m successfully despite the earlier failed movement check. Ignored inputs are distinguished from dispatched requests."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The revised acceptance table agrees with the grip-bounded records. The historical 4.527 m observation is correctly qualified as 3.805 m before departure, and the replacement approach records 4.492 m while held. Both ignored pointer cases are identified separately from the direct helper. The five reported negative-copy counts of 15, 15, 17, 15 and 16 match both replacement runs."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "TravelFaults and the insufficient-allowance mutation now use atClick when available. Both DATA runs show the ordinary 7.620 m allowance becoming an effective 2.286 m step allowance. The legitimate 1.200 m step succeeds without movement charge, and longerThanAStep is rejected specifically for exceeding the effective allowance."
    }
  ],
  "request_id": "kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r03-063378",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The exact mounted-pair adapter prevents voluntary travel while either actor is held, preserves independent escape payments and stationary attacks, and permits legal movement after release. Matched DATA evidence demonstrates the original failure and corrected behavior, including arrival within the same paid-escape turn.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner evaluation of the draft PR and its documented compatibility limits.",
      "Any subsequent merge, release or broader qualification decision remains with the owner."
    ],
    "scope_reviewed": "Round 3 repair and acceptance evidence, including adjacent movement admission and execution, pending attack and escape preservation, direct and pointer input paths, step accounting, edge travel, attack approach and charge, real-time queue continuity, delayed and ordinary arrival, independent grip ownership, cleanup, exact provider recognition and restoration records.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
