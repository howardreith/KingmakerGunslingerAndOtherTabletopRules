<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-steady-aim-20261130075412-dbaa key=r01-review part=1/1 sha256=c41bcda14e7c9e0007cbfe48dab419e875f9a40f06722c3ff704fa93ccec8616 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `acbc1bdd3f`

**Decision:** `changes_required` — The seven recorded shots support the rifle and direct blunderbuss results, and the focused gate passed at the candidate. The refusal control is missing, the observer can pass rows that contradict its conclusions, and required admission and session evidence is incomplete.

## Continuation for Codex

Add one scoped Steady Aim refusal control. Make the shot verdict enforce the weapon identity, exact buff lifetime and measured boundary it reports. Cover the false-pass cases with focused regressions. Supply the admission results, the failed run’s restoration record and the native game build identity. Preserve the existing observations under their original hashes and reuse the admitted product bytes. Run the affected guarded session for observer or fixture changes and the controller’s focused gate on the corrected commit. Keep gameplay and Child C’s policy decisions outside the correction.

#### Findings

**R1-F1** · P2 · evidence_gap · blocks readiness — No control observes a refused Steady Aim activation
- Location: `tools/LoaderCompatHarness/SteadyAimFirearmRoutesProbe.cs:33`; acceptance: B3
- Trigger: A player attempts Steady Aim while its availability check is false.
- Expected: One control observes the registered ability route refusing an attempted activation and records the resulting grit and exact armed state.
- Actual: All four requested activations succeeded. The three unarmed controls skip activation entirely. availableWhileArmed is an availability readback, and the accepted musket report explicitly says it attempted no command in either unavailable state.
- Why it blocks / does not: The controls distinguish a resolved miss, an ineligible shot and a range effect. They cannot distinguish a working refusal from an ability that reports unavailable but still executes when requested.
- Requested correction: Exercise one unavailable condition on a selected firearm, such as a fresh level-one actor at zero grit. Observe where the normal request stops and what happens to delivery, grit and the armed buff.
- Requested evidence: Provide a guarded native row showing the attempted activation, the refusal or dispatch rejection, and the before/after state and grit. Keep the existing resolved rifle miss as the comparison.

**R1-F2** · P2 · defect · blocks readiness — The shot verdict accepts evidence that contradicts its route controls
- Location: `tools/LoaderCompatHarness/SteadyAimFirearmRoutesProbe.cs:105`; acceptance: B1, B2, B3, B4
- Trigger: The command resolves with an equal-range item, the pistol buff expires after the roll but before command completion, or both measured distances fall outside the blunderbuss increment.
- Expected: The command’s roll must use the selected weapon. The watched buff must have the claimed fate through the stated observation interval. A row used to distinguish center and edge must actually straddle the threshold.
- Actual: The verdict compares the resolved weapon’s range with the selected item’s range, checks removal only against roll end, and checks only the center distance’s side of the increment. It never uses sameInstanceAfterCommand or edgeFeet. For example, a pistol-state removal at sequence 15 after the recorded roll at sequence 14 still passes. A different blunderbuss with the same range also passes.
- Why it blocks / does not: The archived rows contain the expected observations, but the reusable session can report the same PASS after the exact-state, weapon or boundary control has failed.
- Requested correction: Bind the roll to the equipped weapon and track the exact watched buff at roll start, roll end and command completion as applicable. Require the measured center/edge relationship for the boundary control. Add regressions for contradictory rows.
- Requested evidence: Show that an equal-range item substitution, removal after the ineligible roll, and an edge outside the intended threshold each fail the relevant check. Retain a passing guarded observation for the corrected observer.

**R1-F3** · P2 · evidence_gap · blocks readiness — Admission regression execution lacks a reviewable result
- Location: `scripts/compatibility/loader-compat/sessions/tabletop-s2-steady-aim-firearm-routes.json:5`; acceptance: B4
- Trigger: A reviewer needs to establish which admission refusals were exercised for the guarded route.
- Expected: A reviewable focused check shows the relevant guarded admission accepting its intended inputs and rejecting a mismatched input before launch.
- Actual: The new domain test exercises edge-distance arithmetic. The controller log contains four Steady Aim tests. The reported 102 predicates and 44 scenarios from -SafetyTests have no captured output in the supplied evidence. That suite returns before reading the new session file, and the native record shows only successful admission.
- Why it blocks / does not: The claimed admission regression pass cannot be verified from the gate log, native packet or transcript guide.
- Requested correction: Identify or add a focused positive and negative check at the admission boundary used by this route. Existing coverage on byte-identical guard sources can be reused. Attach the recorded safety-suite output if retaining the 102/44 claim.
- Requested evidence: Supply the source identity, command, exercised inputs, per-case results and exit status. A matching development package and a wrong-purpose refusal through the same preflight are one suitable pair.

**R1-F4** · P2 · evidence_gap · blocks readiness — Restoration is documented only for the successful retry
- Location: `docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md:29`; acceptance: B5
- Trigger: Auditing protected state across the initial native failure and the subsequent successful run.
- Expected: The failed native attempt retains its own protected-state and cleanup disposition alongside its scenario failure.
- Actual: The priorReaderFailure entry preserves the 12:46:30 session ID, a result digest and the stale-removal diagnosis. The transaction, lease, registry readback, save comparison, installation comparison and probe cleanup in the packet belong to the 12:49:24 retry.
- Why it blocks / does not: The retry compares against its own intake. Its clean restoration cannot establish the outcome of the earlier transaction.
- Requested correction: Export a bounded summary from the original failed session linking the failing observation to its transaction and restoration outcome.
- Requested evidence: Provide the failed session’s summary digest, transaction or lease identity, probe cleanup, registry verification and protected save/installation results. Preserve its failed scenario verdict.

**R1-F5** · P2 · evidence_gap · blocks readiness — The native packet omits the game build identity
- Location: `docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md:28`; acceptance: B5
- Trigger: Child C or the owner needs to reproduce the observed native distance and AC behavior.
- Expected: The environment identity binds the recorded native observations to the supported Kingmaker engine build.
- Actual: The environment record identifies UMM, Harmony, active mods and product bytes. Neither that record nor the linked handoff identifies the Kingmaker build or managed game assembly in the disposable process.
- Why it blocks / does not: Two game copies can share all the recorded loader and mod identities while implementing different native command or distance behavior.
- Requested correction: Link the disposable game’s build identity to the session using retained launch or installation evidence.
- Requested evidence: A run-bound Kingmaker build string from the original player log, or a measured Assembly-CSharp identity tied to the verified 2.1.7b references, would resolve this gap.

**R1-F6** · P3 · optional_polish · non-blocking — Clarify what varied in the rifle comparison
- Location: `docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md:17`; acceptance: B3, B6
- Trigger: A reader interprets “both sides” as two sampled rifle firing distances.
- Expected: The rifle interpretation distinguishes the fixed firing distance from the change in effective increment.
- Actual: The prose says the rifle selected touch AC on “both sides of the 80 ft increment comparison.” All three rifle rolls resolved at 83.00 ft center and 79.72 ft edge.
- Why it blocks / does not: The table and immutable observations give the correct distances and outcomes.
- Requested correction: Say that armed and unarmed rifle shots both selected touch AC at the same 83 ft center distance, while the measured bonus changed from 0 to 10 ft.
- Requested evidence: The existing three rifle rows support the wording correction.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository instructions, validation policy, review workflow, developer report, transcript guide, gate receipt and empty prior-findings ledger.; The full nine-file feature diff, the accepted musket evidence, the NEW-06 register, the blueprint manifest and the production Steady Aim, discharge and AC paths.; The new session, observer and distance test, the shared activation and attack helpers, loader admission and restoration scripts, and the cited native evidence Git object.
- **Executed verification:** The controller receipt and matching log SHA-256 d72b890b6ebd9b209e383ad7c89a2aaa8e5106175cd1fb2f140eef95f25bba6f confirm production compilation and 4 of 4 selected archetype-steady-aim tests passed at the candidate in 29.9 seconds.; The immutable native record at 92d44688a1b85d8da1d5cda7455040d6ae029c02 contains seven command-owned rolls from session 20261130T124924Z. Each row records the actual die, result, AC, range bonus and grit. All four requested activations record successful delivery.; I recomputed all seven center and edge distances from the recorded horizontal coordinates and corpulences. The two 13 ft blunderbuss rows have matching positions and a 9.7192 ft edge distance.; The successful session records completed transaction d6a147524c4744f6a6ad488a9a9f8c1c, verified registry readback, probe isolation, 95 unchanged owner saves and unchanged owner installation. Git confirms that only documentation changed after observer commit 687887c637b4a1a6f69a725388599a30258dbb01.
- **Source inspection only:** The probe obtains the granted ability from a natively levelled Musket Master, issues UnitUseAbility and UnitAttack, and compares the observed roll by reference with the command’s LastAttackRule.AttackRoll. The selected blunderbuss path loads a lead ball and issues a direct attack.; I evaluated the verdict expressions against altered copies of the recorded rows. A late pistol-state removal, a different equal-range blunderbuss and a non-straddling edge distance each satisfied the current predicates. These were checks of the predicates, not additional game observations.
- **Required gaps:** An observed Steady Aim refusal through the registered ability route.; A shot verdict and regression cases that reject contradictory weapon, state and boundary observations.; Reviewable execution evidence for focused admission regression coverage.; The initial failed transaction’s restoration result and the disposable game build identity used for the native observations.
- **Limitations:** This was a read-only review. Native conclusions use the archived structured observations. The foreground developer transcript was withheld.; The measurements cover level-one Medium actors in RTWP with controlled dice, diagnostic ammunition and bypassed action cooldowns. They do not establish ordinary hit rates or action timing.

#### Summary

- **Delivered behavior:** At 83 ft center distance, the armed rifle hit and miss each carried +10 ft and removed the watched state. The unarmed rifle also selected touch AC. At matching 13 ft positions, the direct blunderbuss changed from ordinary AC 18 unarmed to touch AC 10 armed. The pistol carried no bonus and retained the same state in the recorded run. Grit read 5 before and after every shot.
- **Scope reviewed:** Child B criteria B1–B6 for draft PR #237, including the accepted musket comparison, new observer and session, focused gate, native evidence and scoped NEW-06 handoff.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** The owner retains the distance-convention and grit-indicator decisions informed by Child C’s packet, along with any eventual merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22c87-5777-73d1-992b-7d5d259e2452`, duration 925.1s, response sha256 `92c229724461dc91b7f50859d30213bc1b7b7cb24d7d91be02b621dda5741b3e`, request `kmg-codex-tabletop-followup-s2-steady-aim-20261130075412-dbaa-r01-0d8376`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "acbc1bdd3faf13a2b0d8bbd7fd8b832b1458022c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The seven recorded shots support the rifle and direct blunderbuss results, and the focused gate passed at the candidate. The refusal control is missing, the observer can pass rows that contradict its conclusions, and required admission and session evidence is incomplete.\n\n## Continuation for Codex\n\nAdd one scoped Steady Aim refusal control. Make the shot verdict enforce the weapon identity, exact buff lifetime and measured boundary it reports. Cover the false-pass cases with focused regressions. Supply the admission results, the failed run\u2019s restoration record and the native game build identity. Preserve the existing observations under their original hashes and reuse the admitted product bytes. Run the affected guarded session for observer or fixture changes and the controller\u2019s focused gate on the corrected commit. Keep gameplay and Child C\u2019s policy decisions outside the correction.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log SHA-256 d72b890b6ebd9b209e383ad7c89a2aaa8e5106175cd1fb2f140eef95f25bba6f confirm production compilation and 4 of 4 selected archetype-steady-aim tests passed at the candidate in 29.9 seconds.",
      "The immutable native record at 92d44688a1b85d8da1d5cda7455040d6ae029c02 contains seven command-owned rolls from session 20261130T124924Z. Each row records the actual die, result, AC, range bonus and grit. All four requested activations record successful delivery.",
      "I recomputed all seven center and edge distances from the recorded horizontal coordinates and corpulences. The two 13 ft blunderbuss rows have matching positions and a 9.7192 ft edge distance.",
      "The successful session records completed transaction d6a147524c4744f6a6ad488a9a9f8c1c, verified registry readback, probe isolation, 95 unchanged owner saves and unchanged owner installation. Git confirms that only documentation changed after observer commit 687887c637b4a1a6f69a725388599a30258dbb01."
    ],
    "inspected": [
      "The enrolled mission, repository instructions, validation policy, review workflow, developer report, transcript guide, gate receipt and empty prior-findings ledger.",
      "The full nine-file feature diff, the accepted musket evidence, the NEW-06 register, the blueprint manifest and the production Steady Aim, discharge and AC paths.",
      "The new session, observer and distance test, the shared activation and attack helpers, loader admission and restoration scripts, and the cited native evidence Git object."
    ],
    "limitations": [
      "This was a read-only review. Native conclusions use the archived structured observations. The foreground developer transcript was withheld.",
      "The measurements cover level-one Medium actors in RTWP with controlled dice, diagnostic ammunition and bypassed action cooldowns. They do not establish ordinary hit rates or action timing."
    ],
    "required_gaps": [
      "An observed Steady Aim refusal through the registered ability route.",
      "A shot verdict and regression cases that reject contradictory weapon, state and boundary observations.",
      "Reviewable execution evidence for focused admission regression coverage.",
      "The initial failed transaction\u2019s restoration result and the disposable game build identity used for the native observations."
    ],
    "source_inspection_only": [
      "The probe obtains the granted ability from a natively levelled Musket Master, issues UnitUseAbility and UnitAttack, and compares the observed roll by reference with the command\u2019s LastAttackRule.AttackRoll. The selected blunderbuss path loads a lead ball and issues a direct attack.",
      "I evaluated the verdict expressions against altered copies of the recorded rows. A late pistol-state removal, a different equal-range blunderbuss and a non-straddling edge distance each satisfied the current predicates. These were checks of the predicates, not additional game observations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B3"
      ],
      "actual": "All four requested activations succeeded. The three unarmed controls skip activation entirely. availableWhileArmed is an availability readback, and the accepted musket report explicitly says it attempted no command in either unavailable state.",
      "blocking_rationale": "The controls distinguish a resolved miss, an ineligible shot and a range effect. They cannot distinguish a working refusal from an ability that reports unavailable but still executes when requested.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "One control observes the registered ability route refusing an attempted activation and records the resulting grit and exact armed state.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/SteadyAimFirearmRoutesProbe.cs",
        "line": 33
      },
      "priority": "P2",
      "requested_correction": "Exercise one unavailable condition on a selected firearm, such as a fresh level-one actor at zero grit. Observe where the normal request stops and what happens to delivery, grit and the armed buff.",
      "requested_evidence": "Provide a guarded native row showing the attempted activation, the refusal or dispatch rejection, and the before/after state and grit. Keep the existing resolved rifle miss as the comparison.",
      "title": "No control observes a refused Steady Aim activation",
      "trigger": "A player attempts Steady Aim while its availability check is false."
    },
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B3",
        "B4"
      ],
      "actual": "The verdict compares the resolved weapon\u2019s range with the selected item\u2019s range, checks removal only against roll end, and checks only the center distance\u2019s side of the increment. It never uses sameInstanceAfterCommand or edgeFeet. For example, a pistol-state removal at sequence 15 after the recorded roll at sequence 14 still passes. A different blunderbuss with the same range also passes.",
      "blocking_rationale": "The archived rows contain the expected observations, but the reusable session can report the same PASS after the exact-state, weapon or boundary control has failed.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The command\u2019s roll must use the selected weapon. The watched buff must have the claimed fate through the stated observation interval. A row used to distinguish center and edge must actually straddle the threshold.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/SteadyAimFirearmRoutesProbe.cs",
        "line": 105
      },
      "priority": "P2",
      "requested_correction": "Bind the roll to the equipped weapon and track the exact watched buff at roll start, roll end and command completion as applicable. Require the measured center/edge relationship for the boundary control. Add regressions for contradictory rows.",
      "requested_evidence": "Show that an equal-range item substitution, removal after the ineligible roll, and an edge outside the intended threshold each fail the relevant check. Retain a passing guarded observation for the corrected observer.",
      "title": "The shot verdict accepts evidence that contradicts its route controls",
      "trigger": "The command resolves with an equal-range item, the pistol buff expires after the roll but before command completion, or both measured distances fall outside the blunderbuss increment."
    },
    {
      "acceptance_ids": [
        "B4"
      ],
      "actual": "The new domain test exercises edge-distance arithmetic. The controller log contains four Steady Aim tests. The reported 102 predicates and 44 scenarios from -SafetyTests have no captured output in the supplied evidence. That suite returns before reading the new session file, and the native record shows only successful admission.",
      "blocking_rationale": "The claimed admission regression pass cannot be verified from the gate log, native packet or transcript guide.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A reviewable focused check shows the relevant guarded admission accepting its intended inputs and rejecting a mismatched input before launch.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/compatibility/loader-compat/sessions/tabletop-s2-steady-aim-firearm-routes.json",
        "line": 5
      },
      "priority": "P2",
      "requested_correction": "Identify or add a focused positive and negative check at the admission boundary used by this route. Existing coverage on byte-identical guard sources can be reused. Attach the recorded safety-suite output if retaining the 102/44 claim.",
      "requested_evidence": "Supply the source identity, command, exercised inputs, per-case results and exit status. A matching development package and a wrong-purpose refusal through the same preflight are one suitable pair.",
      "title": "Admission regression execution lacks a reviewable result",
      "trigger": "A reviewer needs to establish which admission refusals were exercised for the guarded route."
    },
    {
      "acceptance_ids": [
        "B5"
      ],
      "actual": "The priorReaderFailure entry preserves the 12:46:30 session ID, a result digest and the stale-removal diagnosis. The transaction, lease, registry readback, save comparison, installation comparison and probe cleanup in the packet belong to the 12:49:24 retry.",
      "blocking_rationale": "The retry compares against its own intake. Its clean restoration cannot establish the outcome of the earlier transaction.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The failed native attempt retains its own protected-state and cleanup disposition alongside its scenario failure.",
      "id": "R1-F4",
      "location": {
        "file": "docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md",
        "line": 29
      },
      "priority": "P2",
      "requested_correction": "Export a bounded summary from the original failed session linking the failing observation to its transaction and restoration outcome.",
      "requested_evidence": "Provide the failed session\u2019s summary digest, transaction or lease identity, probe cleanup, registry verification and protected save/installation results. Preserve its failed scenario verdict.",
      "title": "Restoration is documented only for the successful retry",
      "trigger": "Auditing protected state across the initial native failure and the subsequent successful run."
    },
    {
      "acceptance_ids": [
        "B5"
      ],
      "actual": "The environment record identifies UMM, Harmony, active mods and product bytes. Neither that record nor the linked handoff identifies the Kingmaker build or managed game assembly in the disposable process.",
      "blocking_rationale": "Two game copies can share all the recorded loader and mod identities while implementing different native command or distance behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The environment identity binds the recorded native observations to the supported Kingmaker engine build.",
      "id": "R1-F5",
      "location": {
        "file": "docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md",
        "line": 28
      },
      "priority": "P2",
      "requested_correction": "Link the disposable game\u2019s build identity to the session using retained launch or installation evidence.",
      "requested_evidence": "A run-bound Kingmaker build string from the original player log, or a measured Assembly-CSharp identity tied to the verified 2.1.7b references, would resolve this gap.",
      "title": "The native packet omits the game build identity",
      "trigger": "Child C or the owner needs to reproduce the observed native distance and AC behavior."
    },
    {
      "acceptance_ids": [
        "B3",
        "B6"
      ],
      "actual": "The prose says the rifle selected touch AC on \u201cboth sides of the 80 ft increment comparison.\u201d All three rifle rolls resolved at 83.00 ft center and 79.72 ft edge.",
      "blocking_rationale": "The table and immutable observations give the correct distances and outcomes.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The rifle interpretation distinguishes the fixed firing distance from the change in effective increment.",
      "id": "R1-F6",
      "location": {
        "file": "docs/TABLETOP-S2-STEADY-AIM-FIREARM-ROUTES.md",
        "line": 17
      },
      "priority": "P3",
      "requested_correction": "Say that armed and unarmed rifle shots both selected touch AC at the same 83 ft center distance, while the measured bonus changed from 0 to 10 ft.",
      "requested_evidence": "The existing three rifle rows support the wording correction.",
      "title": "Clarify what varied in the rifle comparison",
      "trigger": "A reader interprets \u201cboth sides\u201d as two sampled rifle firing distances."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s2-steady-aim-20261130075412-dbaa-r01-0d8376",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "At 83 ft center distance, the armed rifle hit and miss each carried +10 ft and removed the watched state. The unarmed rifle also selected touch AC. At matching 13 ft positions, the direct blunderbuss changed from ordinary AC 18 unarmed to touch AC 10 armed. The pistol carried no bonus and retained the same state in the recorded run. Grit read 5 before and after every shot.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "The owner retains the distance-convention and grit-indicator decisions informed by Child C\u2019s packet, along with any eventual merge or release decision."
    ],
    "scope_reviewed": "Child B criteria B1\u2013B6 for draft PR #237, including the accepted musket comparison, new observer and session, focused gate, native evidence and scoped NEW-06 handoff.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
