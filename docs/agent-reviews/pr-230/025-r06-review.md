<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r06-review part=1/1 sha256=c551807246c57cf0eaebc9676dba2c53a711cb34521dbaacfc568e17493ffb1c -->
### Codex GPT-6.2 Astra — review — round 6 — candidate `a938010de7`

**Decision:** `changes_required` — The native first turn and all five requested correction cases are verified. Three defects remain in the corrections. The paladin DC comparison can accept a different class, a probe can start another case after observing failed cleanup, and the new stop check can pass when a required child failure is missing.

## Continuation for Claude

Compare the two paladin payment routes using the identities and restrictions that determine their effective class levels. In the recording and registration probes, carry observed restoration failures into the cleanup report before another case can start. Keep ownership of private objects through destruction. Make the stop check verify both first-case failures and reject additional child assertions.

Use the existing private fixture and retained result rows for the counterexamples below. Run the controller’s focused gate and the affected guarded scenarios on the corrected sources, retaining artifact identities and restoration receipts. Keep the four-source scope, the seven classification decisions, and the accepted first-turn evidence. The authorized history cleanup belongs at the idle boundary after intermediate acceptance and before final gates and review.

#### Findings

**R6-F1** · P2 · defect · blocks readiness — Paladin progression equality uses asset names instead of class identities
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:335`; acceptance: TU-03, TU-21, TU-32
- Trigger: The extra donor keeps a three-class calculator but substitutes a same-named class asset or lists the same qualifying classes in a different order.
- Expected: Both payment choices count the same qualifying class identities with the same statistic, or the incompatible extra route is explicitly refused.
- Actual: CalculatorShape reduces the class references to an ordered string of Unity asset names and the statistic. A different class named HolyVindicatorClass therefore passes the comparison. ValidateAbility compares the extra child only with its own donor, so it cannot catch the substitution. Reordering the same qualifying classes produces the opposite error and refuses the route. The comparison also omits the CotW calculator’s archetypes field, which was empty on both observed donors.
- Why it blocks / does not: An optional route can report present while omitting levels that the ordinary paladin route counts. Choosing a payment pool can then change the saving throw DC.
- Requested correction: Compare the effective progression using blueprint identities and the source statistic. Preserve the order-independent level sum and account for, or explicitly refuse, restrictions outside the verified calculator shape. Use asset names for diagnostics.
- Requested evidence: In the existing private paladin fixture, substitute a different class identity with the same asset name and show an explicit refusal or a child using the ordinary route’s actual classes. Reorder the same three genuine classes and show that the payment choice retains equivalent progression.

**R6-F2** · P2 · defect · blocks readiness — Observed cleanup failures can still allow another fixture case to run
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1057`; acceptance: TU-36
- Trigger: A private registration detects a surviving object, lost donor, or failed rollback, or the recording probe still sees an owned unit after its destruction wait.
- Expected: An observed restoration failure reaches the enclosing cleanup report and stops the case sequence. Remaining cleanup is attempted with ownership intact.
- Actual: CotwRegistrationBoundary adds privateLive, donorLost, rollback, leftover-entry, and escaped-object failures only to problems, then yields and proceeds to the next donor. It also removes each object from isolatedObjects before DestroyImmediate succeeds. The recording loop has the same distinction at lines 770–773: a still-silenced brain or surviving unit adds a test problem, while only an unexpected entry in the earlier cleanup report sets the stop flag. ProbeSlot derives isolation from CleanupReport.Failures.
- Why it blocks / does not: A failed assertion can ultimately fail the test while further cases have already run against a fixture known to be unrestored. An exception during destruction can also leave the failed object outside its cleanup owner.
- Requested correction: Record failed restoration observations in the cleanup state consulted by Release, stop before another case starts, and retain private-object references until destruction succeeds. Apply the same stop rule to the recording loop’s post-release observations.
- Requested evidence: Use a controlled failed release in the private registration fixture and a residual-unit or brain observation in the recording path. Show one case started, the observed failure in the enclosing cleanup report, refusal of slot reuse, and completion of the remaining cleanup attempts.

**R6-F3** · P2 · defect · blocks readiness — The stop check can pass with a required child failure missing
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:824`; acceptance: TU-36
- Trigger: The driver returns the separate cleanup failure but loses the distinct nested failure, or the recording probe reports another assertion alongside the expected stop message.
- Expected: The stop check verifies that the first case returned both the expected distinct failure and the independent failure, and rejects any additional child assertion.
- Actual: AbandonInterruptRecordingStop accepts any child TestFailure containing the expected stop text. Its first-row checks cover interruption, pending count, and eventual removal. They never require the first row to contain the distinct child failure. Removing that failure from the retained row and appending the child’s missing-marker assertion still satisfies the stop-check predicates.
- Why it blocks / does not: This observer can report a pass when the recording probe itself reports losing the failure the two-marker case was designed to preserve.
- Requested correction: Check the structured first-case failures and the recording probe’s problems. Accept only the intended stop outcome and preserve any additional failure in the verdict.
- Requested evidence: Use the retained 172931Z row as the positive control. Show that deleting its distinct failure or adding an unrelated child assertion makes the verdict fail. This control can use the recorded fields directly.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — In 172931Z the observer counted one live unit in the frame it interrupted the driver. The distinct failure reached the outer outcome, isolationRestored was false, reuse was refused, and the unit disappeared one frame later. All 14 silenced brains were restored.
- **R5-F1** — `fix_verified` — The shared per-ability validator now runs inside the optional registry factory before insertion. The 173211Z duplicate-FX case completed full registration, refused the extra child locally, and resolved the feat, flight buff, and all eight core actions in that same private library.
- **R5-F2** — `fix_verified` — The missing-calculator and single-class cases in 173211Z both refused the extra route while retaining ordinary paladin progression. The healthy case recorded identical three-class GUID lists. R6-F1 concerns the new comparison between two multi-class calculators.
- **R5-F3** — `fix_verified` — For the reported trigger, 172931Z recorded both failures in the first outer case, exactly one case started, the separate failure survived release, and the enclosing slot refused reuse. R6-F2 concerns a restoration failure detected after the child returns. R6-F3 concerns the new stop check’s verdict.
- **R5-F4** — `fix_verified` — The fixture now owns the registered children’s private components, and CopyProgression destroys its clone when configuration throws. Across the six 173211Z registrations, zero of 84–95 private objects remained live per case and no donor component was destroyed. The missing-field control retained one calculator instance before and after, with the donor live.

#### Evidence assessment

- **Inspected:** The fixed request, mission and appendices, both owner amendments, repository directives, developer report, prior ledger, controller receipt, and 54,586-line feature diff.; The round-six changes relative to af726b011, the production path through TurnUndeadBlueprints.Register and BlueprintRegistry, the classification policy and fixture, the affected harness probes, ProbeSlot, and the evidence extractor.; The original failed 172130Z observer result and corrected 173211Z result, including all six private registrations. The earlier failed verdict is preserved.
- **Executed verification:** The controller gate receipt and matching log SHA-256 confirm production compilation and 12 passing turn-undead tests, zero failures, in 3.1 seconds at a938010de.; Vanilla run 20261128T172931Z recorded a successful cleric cast, a channel-pool debit from 6 to 5, and rolled Will DC 15. The mindless skeleton moved from 2.34 m to 20.06 m over 13.03 seconds, made no repeat save, and lost the effect 61.85 seconds after the cast. The intelligent zombie lord recovered on a successful repeat save.; CotW run 20261128T173211Z recorded cleric DC 16 with two Holy Vindicator levels and DC 15 with two fighter levels. The paladin extra-channel action spent one extra use. The ordinary action spent two Lay on Hands uses. Each preserved the other pool.; Both native runs identify producer 8a81f42e6f7426b73bb2e6c2014e5f470968fc86, package SHA-256 5645e1bed01df328d027a1f2084eb07b7e015545bc99aecd97486d7c860cd4f9, and DLL SHA-256 0580407a8a75f29b1f90f35a6fd3deb70a2fcced1ae10cb4445bce9b20d7ad7f. Git shows only documentation and evidence changes between that producer and H. Both transactions recorded verified registry restoration, owner-install integrity, and 95 unchanged owner save files.; Read-only checks matched both profile contract projections to their corresponding run observations and source-record hashes. The supplied art masters and runtime exports matched the production manifest hashes.
- **Source inspection only:** The class-identity counterexample follows from the production comparison at TurnUndeadBlueprints.cs line 335. The recorded healthy profile has matching class GUIDs on both routes.; The cleanup-after-observation paths were traced through the case loops, TurnUndeadProbe.Release, and ProbeSlot. Both recorded native transactions restored successfully.; The stop-check predicates were evaluated against an in-memory variation of the retained 172931Z row. This was a review of the verdict logic, not another native run.
- **Required gaps:** Verify paladin progression equivalence by class identity, including the same-name substitution and equivalent-order cases.; Show that an observed cleanup failure stops further cases and reaches the enclosing slot’s isolation verdict.; Show that the stop check rejects a first case missing the distinct child failure and rejects an additional genuine child assertion.
- **Limitations:** The controller withheld the mixed foreground transcript. Native verification relies on the hash-bound run projections in the snapshot. The raw lab records and a separate receipt for the reported 3,205-test run were unavailable for independent inspection.; The first-turn fixture granted the feat directly and adjusted Will totals. Normal acquisition, rendered UI, and turn-based execution remain final-checkpoint observations.

#### Summary

- **Delivered behavior:** A disposable cleric used the private Turn action through the native ability command, spent one existing channel use, and caused actual flight on a failed Will save. The traces also establish intelligent recovery, mindless expiration, and distinct paladin payment pools. All seven GUIDs selected in OWNER AMENDMENT 2 have explicit intelligent exceptions in the production policy and focused tests.
- **Scope reviewed:** Round-six corrections for the intermediate native-contract-and-first-turn checkpoint under owner amendments revision 2, including their directly affected production, fixture, and evidence paths.
- **Pending later-phase work:** After intermediate acceptance, perform the authorized evidence-history cleanup at an idle boundary before final gates and review. Preserve the product tree, archived records, original native producer identities, and old-to-new commit map.; Complete normal feat acquisition, Hospitaler and Empyreal gameplay, multiclass source choice, remaining resource boundaries, and native resistance, DC-bonus, and explicit-immunity cases.; Complete the installed undead census, including the other identified dread zombie cyclopes, plus turn-based timing, mid-effect save/load, overlap, respec, and module-state behavior.; Verify rendered feat and action icons, submenu and hotbar behavior, tooltip DC, and preservation of existing channel variants and the wizard ability on the final candidate.
- **Unresolved questions:** none
- **Remaining owner review:** Judge both supplied icons in their rendered feat and action consumers.; Decide final acceptance and any merge or release after the final independent review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 2, sha256 `a0d89a7e0ac720ce0945ce24bcee69a418366c8c9676b355443ba31d66acc4ee`.

Codex CLI `0.170.0`, thread `01a2233c-177a-7b40-ae58-fce96e844900`, duration 793.8s, response sha256 `1782c39c12984ed8889f00d91803131b618994ce43858685522b37a94a2f94bd`, request `kmg-codex-turn-undead-20261127192607-f909-r06-89a0a9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "a938010de76b7dbbe39a2bea3b1691976c6fd11a",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native first turn and all five requested correction cases are verified. Three defects remain in the corrections. The paladin DC comparison can accept a different class, a probe can start another case after observing failed cleanup, and the new stop check can pass when a required child failure is missing.\n\n## Continuation for Claude\n\nCompare the two paladin payment routes using the identities and restrictions that determine their effective class levels. In the recording and registration probes, carry observed restoration failures into the cleanup report before another case can start. Keep ownership of private objects through destruction. Make the stop check verify both first-case failures and reject additional child assertions.\n\nUse the existing private fixture and retained result rows for the counterexamples below. Run the controller\u2019s focused gate and the affected guarded scenarios on the corrected sources, retaining artifact identities and restoration receipts. Keep the four-source scope, the seven classification decisions, and the accepted first-turn evidence. The authorized history cleanup belongs at the idle boundary after intermediate acceptance and before final gates and review.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller gate receipt and matching log SHA-256 confirm production compilation and 12 passing turn-undead tests, zero failures, in 3.1 seconds at a938010de.",
      "Vanilla run 20261128T172931Z recorded a successful cleric cast, a channel-pool debit from 6 to 5, and rolled Will DC 15. The mindless skeleton moved from 2.34 m to 20.06 m over 13.03 seconds, made no repeat save, and lost the effect 61.85 seconds after the cast. The intelligent zombie lord recovered on a successful repeat save.",
      "CotW run 20261128T173211Z recorded cleric DC 16 with two Holy Vindicator levels and DC 15 with two fighter levels. The paladin extra-channel action spent one extra use. The ordinary action spent two Lay on Hands uses. Each preserved the other pool.",
      "Both native runs identify producer 8a81f42e6f7426b73bb2e6c2014e5f470968fc86, package SHA-256 5645e1bed01df328d027a1f2084eb07b7e015545bc99aecd97486d7c860cd4f9, and DLL SHA-256 0580407a8a75f29b1f90f35a6fd3deb70a2fcced1ae10cb4445bce9b20d7ad7f. Git shows only documentation and evidence changes between that producer and H. Both transactions recorded verified registry restoration, owner-install integrity, and 95 unchanged owner save files.",
      "Read-only checks matched both profile contract projections to their corresponding run observations and source-record hashes. The supplied art masters and runtime exports matched the production manifest hashes."
    ],
    "inspected": [
      "The fixed request, mission and appendices, both owner amendments, repository directives, developer report, prior ledger, controller receipt, and 54,586-line feature diff.",
      "The round-six changes relative to af726b011, the production path through TurnUndeadBlueprints.Register and BlueprintRegistry, the classification policy and fixture, the affected harness probes, ProbeSlot, and the evidence extractor.",
      "The original failed 172130Z observer result and corrected 173211Z result, including all six private registrations. The earlier failed verdict is preserved."
    ],
    "limitations": [
      "The controller withheld the mixed foreground transcript. Native verification relies on the hash-bound run projections in the snapshot. The raw lab records and a separate receipt for the reported 3,205-test run were unavailable for independent inspection.",
      "The first-turn fixture granted the feat directly and adjusted Will totals. Normal acquisition, rendered UI, and turn-based execution remain final-checkpoint observations."
    ],
    "required_gaps": [
      "Verify paladin progression equivalence by class identity, including the same-name substitution and equivalent-order cases.",
      "Show that an observed cleanup failure stops further cases and reaches the enclosing slot\u2019s isolation verdict.",
      "Show that the stop check rejects a first case missing the distinct child failure and rejects an additional genuine child assertion."
    ],
    "source_inspection_only": [
      "The class-identity counterexample follows from the production comparison at TurnUndeadBlueprints.cs line 335. The recorded healthy profile has matching class GUIDs on both routes.",
      "The cleanup-after-observation paths were traced through the case loops, TurnUndeadProbe.Release, and ProbeSlot. Both recorded native transactions restored successfully.",
      "The stop-check predicates were evaluated against an in-memory variation of the retained 172931Z row. This was a review of the verdict logic, not another native run."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-03",
        "TU-21",
        "TU-32"
      ],
      "actual": "CalculatorShape reduces the class references to an ordered string of Unity asset names and the statistic. A different class named HolyVindicatorClass therefore passes the comparison. ValidateAbility compares the extra child only with its own donor, so it cannot catch the substitution. Reordering the same qualifying classes produces the opposite error and refuses the route. The comparison also omits the CotW calculator\u2019s archetypes field, which was empty on both observed donors.",
      "blocking_rationale": "An optional route can report present while omitting levels that the ordinary paladin route counts. Choosing a payment pool can then change the saving throw DC.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Both payment choices count the same qualifying class identities with the same statistic, or the incompatible extra route is explicitly refused.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 335
      },
      "priority": "P2",
      "requested_correction": "Compare the effective progression using blueprint identities and the source statistic. Preserve the order-independent level sum and account for, or explicitly refuse, restrictions outside the verified calculator shape. Use asset names for diagnostics.",
      "requested_evidence": "In the existing private paladin fixture, substitute a different class identity with the same asset name and show an explicit refusal or a child using the ordinary route\u2019s actual classes. Reorder the same three genuine classes and show that the payment choice retains equivalent progression.",
      "title": "Paladin progression equality uses asset names instead of class identities",
      "trigger": "The extra donor keeps a three-class calculator but substitutes a same-named class asset or lists the same qualifying classes in a different order."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "CotwRegistrationBoundary adds privateLive, donorLost, rollback, leftover-entry, and escaped-object failures only to problems, then yields and proceeds to the next donor. It also removes each object from isolatedObjects before DestroyImmediate succeeds. The recording loop has the same distinction at lines 770\u2013773: a still-silenced brain or surviving unit adds a test problem, while only an unexpected entry in the earlier cleanup report sets the stop flag. ProbeSlot derives isolation from CleanupReport.Failures.",
      "blocking_rationale": "A failed assertion can ultimately fail the test while further cases have already run against a fixture known to be unrestored. An exception during destruction can also leave the failed object outside its cleanup owner.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An observed restoration failure reaches the enclosing cleanup report and stops the case sequence. Remaining cleanup is attempted with ownership intact.",
      "id": "R6-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1057
      },
      "priority": "P2",
      "requested_correction": "Record failed restoration observations in the cleanup state consulted by Release, stop before another case starts, and retain private-object references until destruction succeeds. Apply the same stop rule to the recording loop\u2019s post-release observations.",
      "requested_evidence": "Use a controlled failed release in the private registration fixture and a residual-unit or brain observation in the recording path. Show one case started, the observed failure in the enclosing cleanup report, refusal of slot reuse, and completion of the remaining cleanup attempts.",
      "title": "Observed cleanup failures can still allow another fixture case to run",
      "trigger": "A private registration detects a surviving object, lost donor, or failed rollback, or the recording probe still sees an owned unit after its destruction wait."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "AbandonInterruptRecordingStop accepts any child TestFailure containing the expected stop text. Its first-row checks cover interruption, pending count, and eventual removal. They never require the first row to contain the distinct child failure. Removing that failure from the retained row and appending the child\u2019s missing-marker assertion still satisfies the stop-check predicates.",
      "blocking_rationale": "This observer can report a pass when the recording probe itself reports losing the failure the two-marker case was designed to preserve.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The stop check verifies that the first case returned both the expected distinct failure and the independent failure, and rejects any additional child assertion.",
      "id": "R6-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 824
      },
      "priority": "P2",
      "requested_correction": "Check the structured first-case failures and the recording probe\u2019s problems. Accept only the intended stop outcome and preserve any additional failure in the verdict.",
      "requested_evidence": "Use the retained 172931Z row as the positive control. Show that deleting its distinct failure or adding an unrelated child assertion makes the verdict fail. This control can use the recorded fields directly.",
      "title": "The stop check can pass with a required child failure missing",
      "trigger": "The driver returns the separate cleanup failure but loses the distinct nested failure, or the recording probe reports another assertion alongside the expected stop message."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "In 172931Z the observer counted one live unit in the frame it interrupted the driver. The distinct failure reached the outer outcome, isolationRestored was false, reuse was refused, and the unit disappeared one frame later. All 14 silenced brains were restored."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F1",
      "rationale": "The shared per-ability validator now runs inside the optional registry factory before insertion. The 173211Z duplicate-FX case completed full registration, refused the extra child locally, and resolved the feat, flight buff, and all eight core actions in that same private library."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F2",
      "rationale": "The missing-calculator and single-class cases in 173211Z both refused the extra route while retaining ordinary paladin progression. The healthy case recorded identical three-class GUID lists. R6-F1 concerns the new comparison between two multi-class calculators."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F3",
      "rationale": "For the reported trigger, 172931Z recorded both failures in the first outer case, exactly one case started, the separate failure survived release, and the enclosing slot refused reuse. R6-F2 concerns a restoration failure detected after the child returns. R6-F3 concerns the new stop check\u2019s verdict."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F4",
      "rationale": "The fixture now owns the registered children\u2019s private components, and CopyProgression destroys its clone when configuration throws. Across the six 173211Z registrations, zero of 84\u201395 private objects remained live per case and no donor component was destroyed. The missing-field control retained one calculator instance before and after, with the donor live."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r06-89a0a9",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A disposable cleric used the private Turn action through the native ability command, spent one existing channel use, and caused actual flight on a failed Will save. The traces also establish intelligent recovery, mindless expiration, and distinct paladin payment pools. All seven GUIDs selected in OWNER AMENDMENT 2 have explicit intelligent exceptions in the production policy and focused tests.",
    "pending_later_phase_work": [
      "After intermediate acceptance, perform the authorized evidence-history cleanup at an idle boundary before final gates and review. Preserve the product tree, archived records, original native producer identities, and old-to-new commit map.",
      "Complete normal feat acquisition, Hospitaler and Empyreal gameplay, multiclass source choice, remaining resource boundaries, and native resistance, DC-bonus, and explicit-immunity cases.",
      "Complete the installed undead census, including the other identified dread zombie cyclopes, plus turn-based timing, mid-effect save/load, overlap, respec, and module-state behavior.",
      "Verify rendered feat and action icons, submenu and hotbar behavior, tooltip DC, and preservation of existing channel variants and the wizard ability on the final candidate."
    ],
    "remaining_owner_review": [
      "Judge both supplied icons in their rendered feat and action consumers.",
      "Decide final acceptance and any merge or release after the final independent review."
    ],
    "scope_reviewed": "Round-six corrections for the intermediate native-contract-and-first-turn checkpoint under owner amendments revision 2, including their directly affected production, fixture, and evidence paths.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
