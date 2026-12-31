<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r03-review part=1/1 sha256=1028e87723d0382e94dce1330e5b349b0be27b6e7267bbfe24fa5c48911bff5e -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `ff18027fe8`

**Decision:** `ready_for_owner_review` — Both pending cleanup findings are resolved. The controller receipt confirms production compilation and all 10 focused lifecycle tests passing on the candidate. Source inspection confirms that failed releases reach the isolation verdict and that firearm witnesses receive interruption-safe removal. The handoff accurately discloses the cumulative validation overrun and preserves the distinction between historical game results and the current candidate. Native validation remains conditional on owner approval. No blocking finding remains.

#### Findings

**R3-F1** · P3 · optional_polish · non-blocking — Avoid unsubscribing the sword handler in ordinary pistol cases
- Location: `tools/LoaderCompatHarness/FirearmIdentityProbe.cs:143`; acceptance: Pistols
- Basis: `follow_up` — file:tools/LoaderCompatHarness/FirearmIdentityProbe.cs; origin: repair_regression (The repair introduced this asymmetry while transferring subscription cleanup into OwnedResources.)
- Consequence: The three ordinary cases unnecessarily depend on the engine tolerating removal of a handler that was never registered.
- Evidence: FirearmIdentityProbe.cs lines 143–146 register an unconditional release and conditionally subscribe. The previous finally block checked strike before unsubscribing.
- Trigger: Run any of the first three pistol cases, where strike is false.
- Expected: The sword handler's cleanup should correspond to the case that acquires the subscription.
- Actual: The new cleanup scope calls EventBus.Unsubscribe(nested) in every pistol case, although only the fourth case calls EventBus.Subscribe(nested).
- Why it blocks / does not: No failure from an unmatched unsubscribe has been established on the pinned engine. The cleanup reporting and isolation obligations are satisfied.
- Requested correction: Consider guarding the unsubscribe with strike while retaining registration of the cleanup before the subscription attempt.
- Requested evidence: Source inspection of the paired acquisition and release is sufficient for this optional refinement.

#### Prior finding assessments

- **R1-F5** — `fix_verified` — OwnedResources.Hold records release exceptions independently of iterator completion and preserves the original body fault. ReleaseAll reports those exceptions after EndScript, and the runner stops on failed isolation. The passing fixture exercises normal completion, body failure, timeout and predicate termination with either or both releases stuck. It checks the retained reasons, exactly-once release attempts, continuation decision and refusal of the next probe.
- **R2-F1** — `fix_verified` — The firearm probe acquires its unit scope before DualWitness starts. UnitRemoval removes each owned witness from generic ownership before invoking the engine removal and registration checks. The generic callbacks recheck membership when executed. The passing fixture covers partial creation, failure before the first yield, queued and registered abandonment, later faults and completion, including throwing, ineffective and indeterminate removal. The four ordinary pistol controls remain intact.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, workflow, developer report, prior findings ledger, controller receipt and log.; All 11 files in the repair diff, including the lifecycle fixtures and their test registration.; ProbeSlot, HarnessRunner termination and continuation, DeedLifecycleProbe ownership and release ordering, firearm witness creation and removal, creation queue handling, registration checks and the ownership session.; Black Tentacles nested and hand-edit probes, ammunition ownership, visual ownership, work-cost and long-walk cleanup, and the historical pistol evidence and handoff.
- **Executed verification:** Verified the controller-recorded DATA focused gate for ff18027fe8d0a3110aa86352c5da608e0b37c04f. Production compilation passed and loader-compat-probe selected 10 of 3,608 registered tests, with 10 passed and zero failures in 3.7 seconds overall.; Verified the gate log SHA-256 against its receipt and the mission SHA-256 against the enrolled identity.; Ran read-only git diff and git diff --check for the round 2 to round 3 repair. Confirmed identical harness source trees at a3a48a4cf and the candidate, and identical product source trees at 3d250e7fd and the candidate.; Recalculated the four historical DATA pistol records from the committed extract. Per-hand counts and payments match (1,1), (1,0), (0,1), (1,1), with one recorded sword roll in the final case. Confirmed 27 rows in the handoff case table.
- **Source inspection only:** The engine-specific removal path interrupts commands, withdraws queued units or destroys registered units through the engine, then checks the unit registry, scene entities, cross-scene state and creation queue.; The updated firearm assertions retain exact shot counts, payments and nested sword resolution. The revised observer's behavior in Kingmaker remains unverified.; The repair leaves production gameplay code unchanged. The previously accepted X2, T9, T7, T17, wasp and timing corrections retain their earlier evidence and limitations.
- **Required gaps:** none
- **Limitations:** The foreground transcript withholds unrelated session logs. The complete domain suite, harness compilation, safety fixtures, mutation checks and other supplementary runs are developer-reported and lack independent receipts in the supplied evidence.; The lifecycle tests use stand-ins for engine resources and registrations. The changed harness has no confirmed native execution on this candidate. No game, build, network or installation workflow was run by this reviewer.; The handoff reports approximately 34 cumulative minutes of offline validation across corrections and review gates, approximately four minutes above the ordinary ceiling. This is a disclosed process deviation. The available receipt establishes only the final gate's duration.; The historical DATA results belong to their original packages. The optional additional DATA block and six matched long walks remain unapproved.

#### Summary

- **Delivered behavior:** The harness now retains cleanup failures across iterator exit paths and prevents subsequent probes after failed isolation. Firearm witnesses, rim witnesses and timing parties receive engine-aware removal with registration checks. Both pending findings are verified at the appropriate offline checkpoint.
- **Scope reviewed:** Round 3 correction against 2c4c2844e, including the complete repair diff and adjacent runner, iterator, firearm spawning, queue withdrawal, destruction, registration, Black Tentacles stage, visual ownership and timing paths. Reviewed the candidate-bound gate evidence and historical evidence attribution.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Decide whether to authorize the additional guarded DATA block and, separately, the six matched long walks on frozen bytes.; Review the disclosed cumulative validation overrun before authorizing further validation.; Review the outstanding gamepad, scaled-menu, map-spell, Favored Class and human visual checks identified in the 27-case table.; Keep PR #329 in draft pending owner acceptance. Merge and release remain owner decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c20f-4c92-7593-8535-32658c6050a8`, duration 481.5s, response sha256 `b954c4719a2f5d02bbfe797a70534ee4e2cf03bed2b597c50353da05a2993fa7`, request `kmg-codex-tabletop-performance-20261229074158-0958-r03-083a14`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ff18027fe8d0a3110aa86352c5da608e0b37c04f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "Both pending cleanup findings are resolved. The controller receipt confirms production compilation and all 10 focused lifecycle tests passing on the candidate. Source inspection confirms that failed releases reach the isolation verdict and that firearm witnesses receive interruption-safe removal. The handoff accurately discloses the cumulative validation overrun and preserves the distinction between historical game results and the current candidate. Native validation remains conditional on owner approval. No blocking finding remains.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller-recorded DATA focused gate for ff18027fe8d0a3110aa86352c5da608e0b37c04f. Production compilation passed and loader-compat-probe selected 10 of 3,608 registered tests, with 10 passed and zero failures in 3.7 seconds overall.",
      "Verified the gate log SHA-256 against its receipt and the mission SHA-256 against the enrolled identity.",
      "Ran read-only git diff and git diff --check for the round 2 to round 3 repair. Confirmed identical harness source trees at a3a48a4cf and the candidate, and identical product source trees at 3d250e7fd and the candidate.",
      "Recalculated the four historical DATA pistol records from the committed extract. Per-hand counts and payments match (1,1), (1,0), (0,1), (1,1), with one recorded sword roll in the final case. Confirmed 27 rows in the handoff case table."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, workflow, developer report, prior findings ledger, controller receipt and log.",
      "All 11 files in the repair diff, including the lifecycle fixtures and their test registration.",
      "ProbeSlot, HarnessRunner termination and continuation, DeedLifecycleProbe ownership and release ordering, firearm witness creation and removal, creation queue handling, registration checks and the ownership session.",
      "Black Tentacles nested and hand-edit probes, ammunition ownership, visual ownership, work-cost and long-walk cleanup, and the historical pistol evidence and handoff."
    ],
    "limitations": [
      "The foreground transcript withholds unrelated session logs. The complete domain suite, harness compilation, safety fixtures, mutation checks and other supplementary runs are developer-reported and lack independent receipts in the supplied evidence.",
      "The lifecycle tests use stand-ins for engine resources and registrations. The changed harness has no confirmed native execution on this candidate. No game, build, network or installation workflow was run by this reviewer.",
      "The handoff reports approximately 34 cumulative minutes of offline validation across corrections and review gates, approximately four minutes above the ordinary ceiling. This is a disclosed process deviation. The available receipt establishes only the final gate's duration.",
      "The historical DATA results belong to their original packages. The optional additional DATA block and six matched long walks remain unapproved."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The engine-specific removal path interrupts commands, withdraws queued units or destroys registered units through the engine, then checks the unit registry, scene entities, cross-scene state and creation queue.",
      "The updated firearm assertions retain exact shot counts, payments and nested sword resolution. The revised observer's behavior in Kingmaker remains unverified.",
      "The repair leaves production gameplay code unchanged. The previously accepted X2, T9, T7, T17, wasp and timing corrections retain their earlier evidence and limitations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "Pistols"
      ],
      "actual": "The new cleanup scope calls EventBus.Unsubscribe(nested) in every pistol case, although only the fourth case calls EventBus.Subscribe(nested).",
      "basis": {
        "consequence": "The three ordinary cases unnecessarily depend on the engine tolerating removal of a handler that was never registered.",
        "evidence": "FirearmIdentityProbe.cs lines 143\u2013146 register an unconditional release and conditionally subscribe. The previous finally block checked strike before unsubscribing.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced this asymmetry while transferring subscription cleanup into OwnedResources.",
        "reference": "file:tools/LoaderCompatHarness/FirearmIdentityProbe.cs",
        "related_to": []
      },
      "blocking_rationale": "No failure from an unmatched unsubscribe has been established on the pinned engine. The cleanup reporting and isolation obligations are satisfied.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The sword handler's cleanup should correspond to the case that acquires the subscription.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmIdentityProbe.cs",
        "line": 143
      },
      "priority": "P3",
      "requested_correction": "Consider guarding the unsubscribe with strike while retaining registration of the cleanup before the subscription attempt.",
      "requested_evidence": "Source inspection of the paired acquisition and release is sufficient for this optional refinement.",
      "title": "Avoid unsubscribing the sword handler in ordinary pistol cases",
      "trigger": "Run any of the first three pistol cases, where strike is false."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "OwnedResources.Hold records release exceptions independently of iterator completion and preserves the original body fault. ReleaseAll reports those exceptions after EndScript, and the runner stops on failed isolation. The passing fixture exercises normal completion, body failure, timeout and predicate termination with either or both releases stuck. It checks the retained reasons, exactly-once release attempts, continuation decision and refusal of the next probe."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The firearm probe acquires its unit scope before DualWitness starts. UnitRemoval removes each owned witness from generic ownership before invoking the engine removal and registration checks. The generic callbacks recheck membership when executed. The passing fixture covers partial creation, failure before the first yield, queued and registered abandonment, later faults and completion, including throwing, ineffective and indeterminate removal. The four ordinary pistol controls remain intact."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229074158-0958-r03-083a14",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The harness now retains cleanup failures across iterator exit paths and prevents subsequent probes after failed isolation. Firearm witnesses, rim witnesses and timing parties receive engine-aware removal with registration checks. Both pending findings are verified at the appropriate offline checkpoint.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether to authorize the additional guarded DATA block and, separately, the six matched long walks on frozen bytes.",
      "Review the disclosed cumulative validation overrun before authorizing further validation.",
      "Review the outstanding gamepad, scaled-menu, map-spell, Favored Class and human visual checks identified in the 27-case table.",
      "Keep PR #329 in draft pending owner acceptance. Merge and release remain owner decisions."
    ],
    "scope_reviewed": "Round 3 correction against 2c4c2844e, including the complete repair diff and adjacent runner, iterator, firearm spawning, queue withdrawal, destruction, registration, Black Tentacles stage, visual ownership and timing paths. Reviewed the candidate-bound gate evidence and historical evidence attribution.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
