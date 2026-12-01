<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d key=r03-review part=1/1 sha256=7a7f2e458c12683bd6199529e63c880d4b1fe0558e0594f72b1e8d07f17aa5a1 -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `092946d863`

**Decision:** `changes_required` — The guarded run establishes the selected Quickened D2 route. One required evidence gap remains. The Standard-lane test exercises the ability helper but supplies its own cleanup callback, so it cannot detect a missing registration in the probe.

## Continuation for Codex

Exercise the Standard probe’s cleanup registration through an early exit after it acquires the spell. Show that termination removes a temporary grant and restores the exact prior OverrideParams object on a pre-existing ability. A focused test using the same registration and teardown as the probe, or a bounded guarded diagnostic, can resolve R1-F5. Keep verification within the selected D2 scope and follow the validation policy for any changed observer.

#### Findings

**R1-F5** · P2 · evidence_gap · blocks readiness — Exercise the Standard probe’s registered cleanup on early exit
- Location: `tests/KingmakerGunslinger.DomainTests/SwallowD2ObserverTests.cs:37`; acceptance: D4, D5
- Trigger: The Standard lane acquires Dominate Person and exits before reaching its normal post-command cleanup.
- Expected: Terminating the Standard probe after acquisition removes the newly granted instance. When the ability already exists, teardown keeps that instance and restores its exact prior OverrideParams reference.
- Actual: The test passes temporary.Release to a test-created cleanup list at line 37 and calls retained.Release directly at line 51. Deleting the production assignment to restoreReachAbility at SwallowProbes.cs line 1474 would leave both assertions green. The guarded Quickened run skips that assignment.
- Why it blocks / does not: The helper’s removal and restoration logic is exercised. The requested evidence that the Standard probe actually invokes it on the affected exit is still missing. A lost registration could leave the main character with the temporary spell or altered parameters inside the fixture.
- Requested correction: Drive teardown through the owner that registered the Standard ability. Let the test terminate that owner without supplying the ability’s release callback itself, or capture the equivalent bounded diagnostic.
- Requested evidence: Show the temporary grant absent after a no-hold exit and the original ability and parameter references preserved after an override. The check should fail if the probe omits its cleanup registration.

**R3-F1** · P3 · optional_polish · non-blocking — Disclose the hostile’s disabled AI in the fixture description
- Location: `docs/TABLETOP-S3-SWALLOW-D2.md:49`; acceptance: D3
- Trigger: A reader uses the handoff to reproduce or interpret the cast timing.
- Expected: The fixture description identifies which combatants could act autonomously during the timing-sensitive cast.
- Actual: The handoff lists the geometry and stat adjustments but omits the call that disables the hostile’s brain. The Reach summary also calls the hostile unmodified.
- Why it blocks / does not: The worm’s own grab and maintain and the Wizard’s spell command are established for this controlled fixture.
- Requested correction: Mention that the hostile’s AI was disabled while the worm’s AI remained active, and narrow the source comment about the unmodified hostile to its native faction.
- Requested evidence: Cross-check the wording against the hostile setup in SwallowProbes.cs and SetExpandedSummoningBrainActive.

**R3-F2** · P3 · optional_polish · non-blocking — Describe the independent control’s measured state precisely
- Location: `docs/TABLETOP-S3-SWALLOW-D2.md:35`; acceptance: D4
- Trigger: Reading the save result as evidence of the control’s activity on both sides of dispatch.
- Expected: The handoff distinguishes the control’s observed presence before dispatch from its observed active state after completion.
- Actual: The probe captures the control unit’s buff references before dispatch and checks independentMarker.Active after completion. The statement that the control remained active implies an explicit pre-save activity check as well.
- Why it blocks / does not: Retention of the control reference across the save already supplies the required unrelated-state observation.
- Requested correction: Describe the control as present by the same reference across the save and active after completion.
- Requested evidence: The wording can be verified against the existing control capture and post-save predicate.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — RuleCollectMetamagic included the exact caster-owned Quicken fact in the known and spell-specific results. Native memorization and rest produced the available slot, and the same Wizard spent it on the successful Swift command.
- **R1-F3** — `fix_verified` — The matched trace now determines the route verdict. The focused cases reject swallow before exit and re-entry before swallow. The guarded run records exit at sequence 59 and swallow at 66 for the selected pair.
- **R1-F5** — `fix_rejected` — The shared helper now verifies exact ability and parameter ownership. The test still constructs its own cleanup registration and bypasses SwallowProbe.Release. The native Quickened run cannot establish the missing Standard-lane behavior.
- **R2-F1** — `fix_verified` — The terminal requires activity at dispatch and after completion, reference identity and the original worm owner. The focused check rejects an inactive retained payload and a foreign owner. The guarded save passed the combined predicate.
- **R2-F2** — `fix_verified` — The handoff correctly distinguishes the Medium blueprint filter from the observed effective sizes. The final run records Medium and the earlier completed-save run records Small.

#### Evidence assessment

- **Inspected:** The enrolled D1–D5 mission, repository validation and review instructions, accepted C2a and C3a records, developer report, transcript guide and pending findings ledger.; The round-two-to-H repair, shared observer helpers, Standard and Quickened probe paths, focused tests, session profiles, three retained D2 evidence records and the VER-02 register.; The native record binds the launch package, fixture, profile and harness. The Quickened profile hash matches the snapshot. Only documentation and evidence changed between exercised harness source 54d9ac68f9178ce5cfb1493ebf596bbb151991f8 and H.
- **Executed verification:** The controller receipt for H records successful production compilation and seven passing swallow tests out of seven selected in 2.5 seconds. The supplied log matches its recorded SHA-256.; Guarded session 20261130T200152Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened records an 88-second launch. The directly controllable Wizard owned the Quicken feat collected for Dominate Person and spent the available ninth-level slot. Combat exit at sequence 59 preceded the matched native swallow at sequence 66 by 2.976 game seconds.; The save callback fired with commit and load both clear and game time unchanged. The receipt records the same active, worm-owned payload, retention of the independent control, and restoration of the registry, installation, harness isolation and all 95 owner saves.
- **Source inspection only:** The Standard lane assigns ownership.Release before target selection, and SwallowProbe.Release includes RestoreReachAbility. The final native session used the Quickened lane, where that callback has no acquired Standard ability to release.; The feature diff preserves product source and the accepted C2a/C3a records for save suspension, inside-death cleanup and intentional fresh-load reset.
- **Required gaps:** R1-F5 requires an observation that exercises the Standard probe’s own ability registration and teardown on early termination.
- **Limitations:** Reviewer verification used read-only source, hashes, the controller gate log and retained structured native observations.; The native result covers one controlled RTWP route. The victim’s self-owned ImpatienceTickingBuff was present at dispatch and absent after completion. Its cause remains unresolved.

#### Summary

- **Delivered behavior:** The disposable Wizard’s legal Swift cast reached the held target before it became untargetable. The party left combat, the worm’s ordinary maintain swallowed the same victim, and the permitted save preserved reciprocal ownership, the exact active payload and the independent control.
- **Scope reviewed:** Final review of VER-02 D1–D5 at the fixed candidate, including all five pending findings. G5 and the broader lifecycle matrix are outside this selected route.
- **Pending later-phase work:** none
- **Unresolved questions:** What removed the victim’s ImpatienceTickingBuff during the paused save interval? The retained evidence bounds the change but does not attribute it to the product.
- **Remaining owner review:** Acceptance of the bounded RTWP D2 result and its stated limits once the Standard-lane cleanup evidence is complete.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22e0f-b2a7-7012-ae3b-1478a511c808`, duration 485.8s, response sha256 `3ad43dfb97c63d91dbd6dc99fda5824a85c3e6464ef9ab2cd50fd0f26ace85ef`, request `kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d-r03-f7986b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "092946d863a2951f1d811ddbeed11a0754995aea",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The guarded run establishes the selected Quickened D2 route. One required evidence gap remains. The Standard-lane test exercises the ability helper but supplies its own cleanup callback, so it cannot detect a missing registration in the probe.\n\n## Continuation for Codex\n\nExercise the Standard probe\u2019s cleanup registration through an early exit after it acquires the spell. Show that termination removes a temporary grant and restores the exact prior OverrideParams object on a pre-existing ability. A focused test using the same registration and teardown as the probe, or a bounded guarded diagnostic, can resolve R1-F5. Keep verification within the selected D2 scope and follow the validation policy for any changed observer.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for H records successful production compilation and seven passing swallow tests out of seven selected in 2.5 seconds. The supplied log matches its recorded SHA-256.",
      "Guarded session 20261130T200152Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened records an 88-second launch. The directly controllable Wizard owned the Quicken feat collected for Dominate Person and spent the available ninth-level slot. Combat exit at sequence 59 preceded the matched native swallow at sequence 66 by 2.976 game seconds.",
      "The save callback fired with commit and load both clear and game time unchanged. The receipt records the same active, worm-owned payload, retention of the independent control, and restoration of the registry, installation, harness isolation and all 95 owner saves."
    ],
    "inspected": [
      "The enrolled D1\u2013D5 mission, repository validation and review instructions, accepted C2a and C3a records, developer report, transcript guide and pending findings ledger.",
      "The round-two-to-H repair, shared observer helpers, Standard and Quickened probe paths, focused tests, session profiles, three retained D2 evidence records and the VER-02 register.",
      "The native record binds the launch package, fixture, profile and harness. The Quickened profile hash matches the snapshot. Only documentation and evidence changed between exercised harness source 54d9ac68f9178ce5cfb1493ebf596bbb151991f8 and H."
    ],
    "limitations": [
      "Reviewer verification used read-only source, hashes, the controller gate log and retained structured native observations.",
      "The native result covers one controlled RTWP route. The victim\u2019s self-owned ImpatienceTickingBuff was present at dispatch and absent after completion. Its cause remains unresolved."
    ],
    "required_gaps": [
      "R1-F5 requires an observation that exercises the Standard probe\u2019s own ability registration and teardown on early termination."
    ],
    "source_inspection_only": [
      "The Standard lane assigns ownership.Release before target selection, and SwallowProbe.Release includes RestoreReachAbility. The final native session used the Quickened lane, where that callback has no acquired Standard ability to release.",
      "The feature diff preserves product source and the accepted C2a/C3a records for save suspension, inside-death cleanup and intentional fresh-load reset."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "D4",
        "D5"
      ],
      "actual": "The test passes temporary.Release to a test-created cleanup list at line 37 and calls retained.Release directly at line 51. Deleting the production assignment to restoreReachAbility at SwallowProbes.cs line 1474 would leave both assertions green. The guarded Quickened run skips that assignment.",
      "blocking_rationale": "The helper\u2019s removal and restoration logic is exercised. The requested evidence that the Standard probe actually invokes it on the affected exit is still missing. A lost registration could leave the main character with the temporary spell or altered parameters inside the fixture.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Terminating the Standard probe after acquisition removes the newly granted instance. When the ability already exists, teardown keeps that instance and restores its exact prior OverrideParams reference.",
      "id": "R1-F5",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/SwallowD2ObserverTests.cs",
        "line": 37
      },
      "priority": "P2",
      "requested_correction": "Drive teardown through the owner that registered the Standard ability. Let the test terminate that owner without supplying the ability\u2019s release callback itself, or capture the equivalent bounded diagnostic.",
      "requested_evidence": "Show the temporary grant absent after a no-hold exit and the original ability and parameter references preserved after an override. The check should fail if the probe omits its cleanup registration.",
      "title": "Exercise the Standard probe\u2019s registered cleanup on early exit",
      "trigger": "The Standard lane acquires Dominate Person and exits before reaching its normal post-command cleanup."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The handoff lists the geometry and stat adjustments but omits the call that disables the hostile\u2019s brain. The Reach summary also calls the hostile unmodified.",
      "blocking_rationale": "The worm\u2019s own grab and maintain and the Wizard\u2019s spell command are established for this controlled fixture.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The fixture description identifies which combatants could act autonomously during the timing-sensitive cast.",
      "id": "R3-F1",
      "location": {
        "file": "docs/TABLETOP-S3-SWALLOW-D2.md",
        "line": 49
      },
      "priority": "P3",
      "requested_correction": "Mention that the hostile\u2019s AI was disabled while the worm\u2019s AI remained active, and narrow the source comment about the unmodified hostile to its native faction.",
      "requested_evidence": "Cross-check the wording against the hostile setup in SwallowProbes.cs and SetExpandedSummoningBrainActive.",
      "title": "Disclose the hostile\u2019s disabled AI in the fixture description",
      "trigger": "A reader uses the handoff to reproduce or interpret the cast timing."
    },
    {
      "acceptance_ids": [
        "D4"
      ],
      "actual": "The probe captures the control unit\u2019s buff references before dispatch and checks independentMarker.Active after completion. The statement that the control remained active implies an explicit pre-save activity check as well.",
      "blocking_rationale": "Retention of the control reference across the save already supplies the required unrelated-state observation.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The handoff distinguishes the control\u2019s observed presence before dispatch from its observed active state after completion.",
      "id": "R3-F2",
      "location": {
        "file": "docs/TABLETOP-S3-SWALLOW-D2.md",
        "line": 35
      },
      "priority": "P3",
      "requested_correction": "Describe the control as present by the same reference across the save and active after completion.",
      "requested_evidence": "The wording can be verified against the existing control capture and post-save predicate.",
      "title": "Describe the independent control\u2019s measured state precisely",
      "trigger": "Reading the save result as evidence of the control\u2019s activity on both sides of dispatch."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "RuleCollectMetamagic included the exact caster-owned Quicken fact in the known and spell-specific results. Native memorization and rest produced the available slot, and the same Wizard spent it on the successful Swift command."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The matched trace now determines the route verdict. The focused cases reject swallow before exit and re-entry before swallow. The guarded run records exit at sequence 59 and swallow at 66 for the selected pair."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The shared helper now verifies exact ability and parameter ownership. The test still constructs its own cleanup registration and bypasses SwallowProbe.Release. The native Quickened run cannot establish the missing Standard-lane behavior."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The terminal requires activity at dispatch and after completion, reference identity and the original worm owner. The focused check rejects an inactive retained payload and a foreign owner. The guarded save passed the combined predicate."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The handoff correctly distinguishes the Medium blueprint filter from the observed effective sizes. The final run records Medium and the earlier completed-save run records Small."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d-r03-f7986b",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The disposable Wizard\u2019s legal Swift cast reached the held target before it became untargetable. The party left combat, the worm\u2019s ordinary maintain swallowed the same victim, and the permitted save preserved reciprocal ownership, the exact active payload and the independent control.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Acceptance of the bounded RTWP D2 result and its stated limits once the Standard-lane cleanup evidence is complete."
    ],
    "scope_reviewed": "Final review of VER-02 D1\u2013D5 at the fixed candidate, including all five pending findings. G5 and the broader lifecycle matrix are outside this selected route.",
    "unresolved_questions": [
      "What removed the victim\u2019s ImpatienceTickingBuff during the paused save interval? The retained evidence bounds the change but does not attribute it to the product."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
