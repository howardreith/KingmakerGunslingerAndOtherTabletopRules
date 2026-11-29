<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r12-review part=1/1 sha256=4cc7ab15124fa1d2c1347cbd45f554c995a60e9f8c113238757c47d3903866f2 -->
### Codex GPT-6.2 Astra — review — round 12 — candidate `ccbf44957c`

**Decision:** `changes_required` — The native cleric cast, resource expenditure, flight, focused gate and transaction restoration are established. The CotW registration observer can still certify recovery after a genuine localization fault or the loss of a wrapper-owned object. Its mixed-failure test also bypasses the verdict function used by the current wrapper.

## Continuation for Claude

Under OWNER AMENDMENT 3, confine the correction to the existing registration observer, its focused checks and its evidence record. Distinguish actual pack faults from deliberately altered inputs. Stop on a reported localization collision even when the optional paladin route contains the exception. Verify that both wrapper-owned objects are alive immediately after child release. Replay the retained calculator-plus-foreign-object row through the current verdict and outer slot with only the calculator expected. Run the required focused gate and the affected guarded CotW step for observer changes, recording restoration. Preserve the existing first-turn evidence and leave final gameplay, UI and history work at their scheduled boundaries. Any further invocation remains subject to the controller’s review limit.

#### Findings

**R11-F1** · P2 · evidence_gap · blocks readiness — The mixed-failure replay bypasses the current wrapper verdict
- Location: `tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs:478`; acceptance: TU-36
- Trigger: A pre-existing calculator is the deliberate fault and the child also reports an independently unowned extra-route object.
- Expected: With only the calculator expected, the current wrapper verdict forwards the foreign object into the outer CleanupReport and the outer slot refuses reuse.
- Actual: The native paired control adds both observations to expectedFaults and consumes both. Its refusal belongs to the child slot. The focused test’s first-only case calls ControlledFaultVerdict at line 478, while the registration wrapper calls ControlledFaultsVerdict. The plural verdict was exercised with both faults expected and with an expected fault missing.
- Why it blocks / does not: The requested outer refusal for an unexpected second failure remains unverified on the current decision path.
- Requested correction: Use the registration wrapper’s ControlledFaultsVerdict and RecordWrappedAll for the first-only replay.
- Requested evidence: Replay the two failures from 031618Z with only the calculator expected. Assert the foreign object’s identity in the returned outer CleanupReport, IsolationRestored false and refusal of the next Begin. The retained native row already establishes the entry stop.

**R11-F2** · P2 · defect · blocks readiness — The unreadable-pack control can consume a genuine reader failure
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1156`; acceptance: TU-36
- Trigger: CurrentPack is already unreadable when the unreadablePack case begins, while CurrentPackFast contains the required text.
- Expected: A real pack failure survives into the outer cleanup report. Consumption requires evidence that the control introduced the fault against a readable baseline.
- Actual: The native control removes CurrentPack from an already-read list and appends its name to unreadablePacks. If CurrentPack genuinely has a null dictionary, the removal does nothing and the real reader supplies the same failure. The wrapper compares only readable text before and after, sets targetSet to true and can consume the genuine failure as its injection.
- Why it blocks / does not: The control can report recovery and start another case while an actual localization pack remains unreadable. Its recorded PASS also cannot detect a regression in the null-dictionary reader branch.
- Requested correction: Feed private pack inputs through the reader that classifies them. Preserve faults from the actual baseline independently and require proof that the intended injection occurred before consuming its observation.
- Requested evidence: Pair a present CurrentPack with null Strings and a populated CurrentPackFast through the actual reader. Show zero registrations, the genuine unreadable-pack failure in outer cleanup and refused reuse. Keep the healthy two-pack and deliberately injected controls.

**R12-F1** · P2 · defect · blocks readiness — A destroyed foreign object can count as preserved by the child
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1598`; acceptance: TU-36
- Trigger: The paired control’s calculator survives child release, but its foreign extra-route object has already been destroyed.
- Expected: Both injected objects are independently confirmed alive after child release and before their owner destroys them.
- Actual: Unity makes a destroyed object compare equal to null. The foreignExtra == null arm therefore makes keptByChild true when the child already destroyed the extra object, provided the calculator survived. The subsequent recovery check also accepts that destroyed object, allowing both observations to be consumed.
- Why it blocks / does not: The new control can pass the ownership check after the child destroys an object belonging to its caller.
- Requested correction: Distinguish a case that supplied no extra object from a supplied object that now compares destroyed. Check each required object’s liveness and ownership before wrapper cleanup.
- Requested evidence: Use the existing private pair to show that losing only the extra object during child release makes recovery false, preserves the cleanup failures and prevents outer reuse. Retain the case where the owner recovers both objects.

**R12-F2** · P2 · defect · blocks readiness — A contained paladin localization collision permits further registrations
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1473`; acceptance: TU-36
- Trigger: Both readable packs contain the same value for KMG.TurnUndead.PaladinExtra.Name, and that value conflicts with the product’s registration text.
- Expected: Once the collision is identified, the observer stops further registrations and records the offending key in its cleanup report.
- Actual: The entry check compares the packs only with each other. BuildPaladinExtra converts the factory’s localization exception into ExtraRouteStatus and CreateAbility cleans up its partial objects. The healthy run then adds a test problem, but thrown is null and the stray census is empty. The loop proceeds to the next registration with no localization failure in the cleanup ledger.
- Why it blocks / does not: The probe continues mutating its fixture after the product has identified a live localization collision, and its slot can report restored isolation.
- Requested correction: Check required values against what registration accepts, or route an identified localization collision from either the exception or the optional-route status through ObserveRestorationFailure. Preserve the product’s normal optional-route fallback.
- Requested evidence: Use private inputs with the same rejected PaladinExtra.Name value in both packs. Show no registration after detection, the named collision in cleanup and refused reuse. Keep the healthy two-pack result.

#### Prior finding assessments

- **R11-F1** — `fix_rejected` — The early return is fixed. In 031618Z the child checked both objects before its common stop and ran zero registrations. The required outer refusal remains open because the native wrapper expected both failures and the first-only replay used the superseded selector.
- **R11-F2** — `fix_rejected` — Source inspection confirms that the reader now identifies a present null dictionary. The child also rejects differing values across packs and accounts for newly found Turn objects after registration. The unreadable-pack control bypasses the changed reader branch and can consume a genuine failure from that branch.
- **R11-F3** — `fix_verified` — Both drivers now inspect the retained handles of the released probes when judging recovery. The focused replay retained the throwing handle, forwarded both the marker and the disposal error through the outer slot, and verified refusal. The native one-frame removal control also passed.

#### Evidence assessment

- **Inspected:** The fixed request, mission and appendices, all three owner amendments, repository review and validation instructions, feature diff, round-11 ledger and round-12 correction diff.; TurnUndeadCotwProbes, the abandon drivers, observer verdicts, ProbeFailureLedger, ProbeSlot, focused tests, LocalizationService and the product’s private and optional-route registration paths.; The controller gate receipt and log, native run and contract extracts, implementation record, session definitions and icon bindings. Git shows only evidence and documentation changes between the native producer and the reviewed head.
- **Executed verification:** The controller receipt and matching log SHA-256 confirm production compilation and 22 of 22 turn-undead tests passing on ccbf44957 in 3.3 seconds.; Vanilla run 20261129T031853Z records a successful cleric cast, pool 6 to 5, and DC 15 Will saves. The failed skeleton moved from 2.03 to 13.81 metres during the 13-second sample and made zero repeat saves through expiry. The zombie lord recovered on a successful repeat save.; CotW run 20261129T031618Z records ten private registrations with zero surviving result objects and zero reported strays. Its paired entry control recorded both object identities, zero registrations and refusal by the child slot. Separate controls stopped on simulated unreadability and differing text values.; Both native runs used producer 03b3c5159caa6c924d0bbfedf8349d6db95b3f07, package 5646f2d880034f67c3678d826c638ce4451e4308569db77c0a7ca5892b36b9f5 and loaded product DLL 8479713b2fc33ba609ce8950af2aca393b7de266b6fa28a4a5272aa7947ddd1f. Both transactions completed with matching registry restoration hashes and verified owner installation and save integrity.
- **Source inspection only:** The already-unreadable pack, premature destruction of the foreign extra object and contained paladin localization collision are failure paths established from source. The retained runs do not show those failures occurring.; The negative trace-disposal case used a throwing handle and a retained recording row in the focused test. The native run supplied the healthy subscription and one-frame removal controls.
- **Required gaps:** An unexpected foreign-object observation must reach the outer cleanup report through the verdict function the registration wrapper uses.; The pack reader and wrapper must distinguish genuine unreadability from an injected fault and stop on a factory-reported collision shared by both packs.; The paired-object control must distinguish an extra object destroyed by the child from one preserved for its owner.
- **Limitations:** The foreground shell transcript was withheld. Runtime conclusions use the retained structured observations and restoration receipts. The read-only review did not rerun builds or launch the game.; The native unreadable-pack control altered the reader’s output. All ten recorded registration runs had empty stray-object lists. A collision present identically in both packs was not exercised.

#### Summary

- **Delivered behavior:** The private cleric Turn action spends one existing channel use, resolves a native Will save and makes a failed undead target flee. The recorded CotW casts also distinguish qualifying prestige levels from fighter levels and spend the two paladin payment pools independently.
- **Scope reviewed:** The native-contract-and-first-turn intermediate checkpoint, with correction review concentrated on registration entry checks, private-object ownership, subscription recovery and failure forwarding under OWNER AMENDMENT 3.
- **Pending later-phase work:** After intermediate acceptance, perform the owner-authorized evidence-history cleanup at the idle boundary, preserve historical producer identities and run fresh gates and review on the rewritten candidate.; Complete final acceptance for ordinary acquisition, remaining source and resource cases, the installed undead census, resistance and DC modifiers, turn-based execution, persistence and module behavior.; Verify the rendered feat, submenu, tooltip, hotbar and both supplied icon consumers in the supported profiles.
- **Unresolved questions:** none
- **Remaining owner review:** Any continuation beyond the authorized twelve reviews at this checkpoint is an owner decision.; Subjective approval of the rendered artwork and any eventual merge or release remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e`.

Codex CLI `0.170.0`, thread `01a22554-35e5-7f71-a51e-231dc11d25f9`, duration 645.5s, response sha256 `f6185e3fc961a9a9d73158ab4ba3935821d1ec5b8d00b0bb962f13e817517b58`, request `kmg-codex-turn-undead-20261127192607-f909-r12-03ee28`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ccbf44957c22cdef04b9887d4de50146acebf2bc",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native cleric cast, resource expenditure, flight, focused gate and transaction restoration are established. The CotW registration observer can still certify recovery after a genuine localization fault or the loss of a wrapper-owned object. Its mixed-failure test also bypasses the verdict function used by the current wrapper.\n\n## Continuation for Claude\n\nUnder OWNER AMENDMENT 3, confine the correction to the existing registration observer, its focused checks and its evidence record. Distinguish actual pack faults from deliberately altered inputs. Stop on a reported localization collision even when the optional paladin route contains the exception. Verify that both wrapper-owned objects are alive immediately after child release. Replay the retained calculator-plus-foreign-object row through the current verdict and outer slot with only the calculator expected. Run the required focused gate and the affected guarded CotW step for observer changes, recording restoration. Preserve the existing first-turn evidence and leave final gameplay, UI and history work at their scheduled boundaries. Any further invocation remains subject to the controller\u2019s review limit.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log SHA-256 confirm production compilation and 22 of 22 turn-undead tests passing on ccbf44957 in 3.3 seconds.",
      "Vanilla run 20261129T031853Z records a successful cleric cast, pool 6 to 5, and DC 15 Will saves. The failed skeleton moved from 2.03 to 13.81 metres during the 13-second sample and made zero repeat saves through expiry. The zombie lord recovered on a successful repeat save.",
      "CotW run 20261129T031618Z records ten private registrations with zero surviving result objects and zero reported strays. Its paired entry control recorded both object identities, zero registrations and refusal by the child slot. Separate controls stopped on simulated unreadability and differing text values.",
      "Both native runs used producer 03b3c5159caa6c924d0bbfedf8349d6db95b3f07, package 5646f2d880034f67c3678d826c638ce4451e4308569db77c0a7ca5892b36b9f5 and loaded product DLL 8479713b2fc33ba609ce8950af2aca393b7de266b6fa28a4a5272aa7947ddd1f. Both transactions completed with matching registry restoration hashes and verified owner installation and save integrity."
    ],
    "inspected": [
      "The fixed request, mission and appendices, all three owner amendments, repository review and validation instructions, feature diff, round-11 ledger and round-12 correction diff.",
      "TurnUndeadCotwProbes, the abandon drivers, observer verdicts, ProbeFailureLedger, ProbeSlot, focused tests, LocalizationService and the product\u2019s private and optional-route registration paths.",
      "The controller gate receipt and log, native run and contract extracts, implementation record, session definitions and icon bindings. Git shows only evidence and documentation changes between the native producer and the reviewed head."
    ],
    "limitations": [
      "The foreground shell transcript was withheld. Runtime conclusions use the retained structured observations and restoration receipts. The read-only review did not rerun builds or launch the game.",
      "The native unreadable-pack control altered the reader\u2019s output. All ten recorded registration runs had empty stray-object lists. A collision present identically in both packs was not exercised."
    ],
    "required_gaps": [
      "An unexpected foreign-object observation must reach the outer cleanup report through the verdict function the registration wrapper uses.",
      "The pack reader and wrapper must distinguish genuine unreadability from an injected fault and stop on a factory-reported collision shared by both packs.",
      "The paired-object control must distinguish an extra object destroyed by the child from one preserved for its owner."
    ],
    "source_inspection_only": [
      "The already-unreadable pack, premature destruction of the foreign extra object and contained paladin localization collision are failure paths established from source. The retained runs do not show those failures occurring.",
      "The negative trace-disposal case used a throwing handle and a retained recording row in the focused test. The native run supplied the healthy subscription and one-frame removal controls."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The native paired control adds both observations to expectedFaults and consumes both. Its refusal belongs to the child slot. The focused test\u2019s first-only case calls ControlledFaultVerdict at line 478, while the registration wrapper calls ControlledFaultsVerdict. The plural verdict was exercised with both faults expected and with an expected fault missing.",
      "blocking_rationale": "The requested outer refusal for an unexpected second failure remains unverified on the current decision path.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "With only the calculator expected, the current wrapper verdict forwards the foreign object into the outer CleanupReport and the outer slot refuses reuse.",
      "id": "R11-F1",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs",
        "line": 478
      },
      "priority": "P2",
      "requested_correction": "Use the registration wrapper\u2019s ControlledFaultsVerdict and RecordWrappedAll for the first-only replay.",
      "requested_evidence": "Replay the two failures from 031618Z with only the calculator expected. Assert the foreign object\u2019s identity in the returned outer CleanupReport, IsolationRestored false and refusal of the next Begin. The retained native row already establishes the entry stop.",
      "title": "The mixed-failure replay bypasses the current wrapper verdict",
      "trigger": "A pre-existing calculator is the deliberate fault and the child also reports an independently unowned extra-route object."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The native control removes CurrentPack from an already-read list and appends its name to unreadablePacks. If CurrentPack genuinely has a null dictionary, the removal does nothing and the real reader supplies the same failure. The wrapper compares only readable text before and after, sets targetSet to true and can consume the genuine failure as its injection.",
      "blocking_rationale": "The control can report recovery and start another case while an actual localization pack remains unreadable. Its recorded PASS also cannot detect a regression in the null-dictionary reader branch.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A real pack failure survives into the outer cleanup report. Consumption requires evidence that the control introduced the fault against a readable baseline.",
      "id": "R11-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1156
      },
      "priority": "P2",
      "requested_correction": "Feed private pack inputs through the reader that classifies them. Preserve faults from the actual baseline independently and require proof that the intended injection occurred before consuming its observation.",
      "requested_evidence": "Pair a present CurrentPack with null Strings and a populated CurrentPackFast through the actual reader. Show zero registrations, the genuine unreadable-pack failure in outer cleanup and refused reuse. Keep the healthy two-pack and deliberately injected controls.",
      "title": "The unreadable-pack control can consume a genuine reader failure",
      "trigger": "CurrentPack is already unreadable when the unreadablePack case begins, while CurrentPackFast contains the required text."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "Unity makes a destroyed object compare equal to null. The foreignExtra == null arm therefore makes keptByChild true when the child already destroyed the extra object, provided the calculator survived. The subsequent recovery check also accepts that destroyed object, allowing both observations to be consumed.",
      "blocking_rationale": "The new control can pass the ownership check after the child destroys an object belonging to its caller.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Both injected objects are independently confirmed alive after child release and before their owner destroys them.",
      "id": "R12-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1598
      },
      "priority": "P2",
      "requested_correction": "Distinguish a case that supplied no extra object from a supplied object that now compares destroyed. Check each required object\u2019s liveness and ownership before wrapper cleanup.",
      "requested_evidence": "Use the existing private pair to show that losing only the extra object during child release makes recovery false, preserves the cleanup failures and prevents outer reuse. Retain the case where the owner recovers both objects.",
      "title": "A destroyed foreign object can count as preserved by the child",
      "trigger": "The paired control\u2019s calculator survives child release, but its foreign extra-route object has already been destroyed."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The entry check compares the packs only with each other. BuildPaladinExtra converts the factory\u2019s localization exception into ExtraRouteStatus and CreateAbility cleans up its partial objects. The healthy run then adds a test problem, but thrown is null and the stray census is empty. The loop proceeds to the next registration with no localization failure in the cleanup ledger.",
      "blocking_rationale": "The probe continues mutating its fixture after the product has identified a live localization collision, and its slot can report restored isolation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the collision is identified, the observer stops further registrations and records the offending key in its cleanup report.",
      "id": "R12-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1473
      },
      "priority": "P2",
      "requested_correction": "Check required values against what registration accepts, or route an identified localization collision from either the exception or the optional-route status through ObserveRestorationFailure. Preserve the product\u2019s normal optional-route fallback.",
      "requested_evidence": "Use private inputs with the same rejected PaladinExtra.Name value in both packs. Show no registration after detection, the named collision in cleanup and refused reuse. Keep the healthy two-pack result.",
      "title": "A contained paladin localization collision permits further registrations",
      "trigger": "Both readable packs contain the same value for KMG.TurnUndead.PaladinExtra.Name, and that value conflicts with the product\u2019s registration text."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R11-F1",
      "rationale": "The early return is fixed. In 031618Z the child checked both objects before its common stop and ran zero registrations. The required outer refusal remains open because the native wrapper expected both failures and the first-only replay used the superseded selector."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R11-F2",
      "rationale": "Source inspection confirms that the reader now identifies a present null dictionary. The child also rejects differing values across packs and accounts for newly found Turn objects after registration. The unreadable-pack control bypasses the changed reader branch and can consume a genuine failure from that branch."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R11-F3",
      "rationale": "Both drivers now inspect the retained handles of the released probes when judging recovery. The focused replay retained the throwing handle, forwarded both the marker and the disposal error through the outer slot, and verified refusal. The native one-frame removal control also passed."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r12-03ee28",
  "round": 12,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private cleric Turn action spends one existing channel use, resolves a native Will save and makes a failed undead target flee. The recorded CotW casts also distinguish qualifying prestige levels from fighter levels and spend the two paladin payment pools independently.",
    "pending_later_phase_work": [
      "After intermediate acceptance, perform the owner-authorized evidence-history cleanup at the idle boundary, preserve historical producer identities and run fresh gates and review on the rewritten candidate.",
      "Complete final acceptance for ordinary acquisition, remaining source and resource cases, the installed undead census, resistance and DC modifiers, turn-based execution, persistence and module behavior.",
      "Verify the rendered feat, submenu, tooltip, hotbar and both supplied icon consumers in the supported profiles."
    ],
    "remaining_owner_review": [
      "Any continuation beyond the authorized twelve reviews at this checkpoint is an owner decision.",
      "Subjective approval of the rendered artwork and any eventual merge or release remain with the owner."
    ],
    "scope_reviewed": "The native-contract-and-first-turn intermediate checkpoint, with correction review concentrated on registration entry checks, private-object ownership, subscription recovery and failure forwarding under OWNER AMENDMENT 3.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
