<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r01-review part=1/1 sha256=eb452d93a4a8c418ba8850a63e6db68d32eab31b1b48278e17cd4e6658363738 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `ddc821b0a6`

**Decision:** `changes_required` — The native first-turn requirement is met, and the mixed-failure replay verifies inherited R11-F1. A core localization collision can still leave the CotW probe slot reusable. Three negative observations required by the successor mission are also missing.

## Continuation for Codex

Carry a factory-rejected localization key into the cleanup report whether registration throws or returns an optional-route diagnostic. Use the existing registration observer and private controls to demonstrate the three inherited cases: an already-unreadable CurrentPack, loss of only the wrapper-owned extra object, and the same rejected PaladinExtra.Name value in both packs. For each case, capture the returned cleanup report and the enclosing slot’s response to its next Begin. For collisions, also record how many registrations started after detection. Run the focused gate and the affected guarded CotW steps for observer changes, with restoration recorded. Preserve the accepted first-turn evidence under its original producer and keep the history cleanup and final acceptance work at their scheduled boundaries.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — A core localization collision can leave the probe slot reusable
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1493`; acceptance: TU-36
- Trigger: After the live module has registered, both readable packs contain the same incorrect KMG.TurnUndead.Cleric.Name when the private registration starts.
- Expected: The named collision reaches the cleanup report and prevents reuse even when every private object is released.
- Actual: The entry check accepts matching values across packs. The core ability factory then throws on the rejected value and destroys its partial ability. Line 1493 adds the exception only to problems. If rollback succeeds and the stray census is empty, line 1528 ends the loop with an empty cleanup report. ProbeSlot can report IsolationRestored and accept the next Begin.
- Why it blocks / does not: A caller can reuse a disposable process after the observer has identified a localization value that makes core registration fail.
- Requested correction: Route an identified core localization collision through the restoration-failure path, or detect the rejected value before registration. Keep ordinary test assertions distinct from isolation failures.
- Requested evidence: Use private inputs with the same rejected Cleric.Name value in both packs. Show the named key in the returned cleanup report, zero registrations after detection, and refusal of the next Begin even with a clean object census.

**R1-F2** · P2 · evidence_gap · blocks readiness — The genuine unreadable-pack case lacks outer-slot evidence
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1151`; acceptance: TU-36
- Trigger: CurrentPack already has a null Strings dictionary while CurrentPackFast contains all required keys.
- Expected: The child stops at entry, the wrapper consumes nothing, and the genuine unreadable-pack failure reaches the enclosing slot.
- Actual: In 20261129T165727Z, unreadablePack has an empty localizationBaselineFailures list, targetApplied=true, and a consumed CurrentPack failure. Its refusal belongs to the child slot. This exercises the deliberately applied fault on a healthy baseline.
- Why it blocks / does not: Inherited R11-F2 requires evidence that a genuine failure with the same text survives the wrapper’s consumption decision.
- Requested correction: Exercise the existing reader and wrapper with the unreadable dictionary present in their private baseline before the control is requested.
- Requested evidence: Record zero registrations, no applied control, the CurrentPack failure in the outer CleanupReport, IsolationRestored=false, and refusal of its next Begin. Retain the healthy and deliberately injected cases.

**R1-F3** · P2 · evidence_gap · blocks readiness — The paired-object control demonstrates only successful preservation
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1623`; acceptance: TU-36
- Trigger: The calculator survives child release and the wrapper still holds a managed reference to the destroyed foreign extra object.
- Expected: Loss of the supplied extra object makes recovery false, leaves both child failures in the outer cleanup report, and prevents reuse.
- Actual: The paired row in 20261129T165727Z records keptByChild=true and targetRecovered=true. The focused mixed-failure replay also uses a recovered pair. Neither exercises the repaired Unity liveness check with a destroyed extra object.
- Why it blocks / does not: Inherited R12-F1 specifically requires the case that distinguishes a destroyed Unity reference from an omitted object. The recorded healthy pair would also pass the predecessor’s faulty check.
- Requested correction: Exercise the existing private pair with only the extra object destroyed by the time child release returns.
- Requested evidence: Show the calculator alive and the supplied extra object destroyed before wrapper recovery, both named failures forwarded, and the enclosing slot refusing its next Begin. Retain the case where the owner recovers both objects.

**R1-F4** · P2 · evidence_gap · blocks readiness — The paladin collision test bypasses the registration loop
- Location: `tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs:494`; acceptance: TU-36
- Trigger: Both packs contain the same incorrect KMG.TurnUndead.PaladinExtra.Name and the optional factory returns its localization failure through ExtraRouteStatus.
- Expected: Private inputs produce the paladin localization rejection and the actual observer records the key and stops further registrations.
- Actual: The focused test constructs the expected diagnostic as a string literal and calls ledger.Observe from WrapperProbe.FinalRelease. It never supplies pack values or enters the registration loop. The native registryCollision case produces a blueprint GUID collision, and conflictingTextValue changes one pack’s Fleeing.Name.
- Why it blocks / does not: The passing test would still pass if the registration loop stopped forwarding the paladin diagnostic or started another registration after detecting it.
- Requested correction: Exercise inherited R12-F2 with identical rejected PaladinExtra.Name values in private pack inputs through the registration observer.
- Requested evidence: Capture the named localization failure, zero registrations after detection, the returned cleanup report, and refusal of the next Begin. Keep the healthy optional route and the contained blueprint GUID collision as controls.

**R1-F5** · P3 · optional_polish · non-blocking — The environment table still identifies the predecessor as current
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:12`; acceptance: TU-01
- Trigger: A maintainer uses the implementation record to locate this checkpoint’s controller run.
- Expected: A reader can distinguish the predecessor’s twelve rounds from the successor’s first review in the implementation record.
- Actual: The Candidate and environment table identifies only the stopped enrollment and its Claude developer session. The current correction section identifies the native producer but omits the successor enrollment.
- Why it blocks / does not: The controller receipt and per-run producer identities already establish provenance for this review.
- Requested correction: Label the original enrollment as historical and identify the successor enrollment in the current correction section.
- Requested evidence: A documentation update matching the controller request and preserving the historical producer references is sufficient.

#### Evidence assessment

- **Inspected:** The fixed mission and its incorporated amendments, acceptance matrix, repository instructions, historical round-12 findings, controller receipt, and feature diff from 52755b617 to the reviewed candidate.; The private ability and flight effect, source costs and DC calculators, classification policy, immunity and resistance contracts, CotW submenu publication, stable blueprint identities, and icon assignments.; LocalizationService, the core and optional blueprint factories, CotwRegistrationBoundary and its stop controls, the focused replay tests, ProbeFailureLedger, and ProbeSlot.
- **Executed verification:** The controller receipt on ddc821b0a60d records successful production compilation and 23 of 23 selected turn-undead tests passing. The gate took 23.1 seconds.; Inherited R11-F1 is verified. The passing focused test replayed the two failures from 20261129T031618Z through ControlledFaultsVerdict with only the calculator expected. RecordWrappedAll forwarded both identities into the outer CleanupReport, and the next Begin was refused.; Vanilla run 20261129T031853Z on producer 03b3c5159 recorded a successful cleric cast, channel pool 6 to 5, and DC 15 Will saves. The failed-save skeleton moved from 2.03 to 13.81 metres during the 13-second sample and made zero repeat saves through expiry. The zombie lord recovered on a successful repeat save.; CotW run 20261129T165727Z on producer dad02402d recorded seven completed steps, ten private registrations with zero reported strays or surviving result objects, and eight controlled stop cases. Cleric 5 / Holy Vindicator 2 rolled DC 16 and cleric 5 / fighter 2 rolled DC 15. The two paladin actions spent one Extra Channel use and two Lay on Hands uses from their respective pools.; The vanilla and CotW transactions, 3391401c344f4e238aec9393a810154c and ac85b4f3dc9a4e7a8c64ef7ea3a58b2b, record completed ownership, matching registry restoration hashes, and verified protected installation and saves.; Read-only comparisons confirmed that all 43 predecessor run records were preserved, both contract extracts match their producing run records, both production art sources match the supplied originals, and the 64×64 feat and 128×128 action PNGs match their canonical exports.
- **Source inspection only:** For inherited R11-F2, the child now checks the actual text baseline before applying its private unreadable-pack control. For inherited R12-F1, the wrapper now checks CLR reference presence and Unity liveness separately.; For inherited R12-F2, the registration loop routes the optional paladin localization diagnostic through ObserveRestorationFailure. The focused test exercises the diagnostic selector and ledger directly. The separate core exception path records the diagnostic only as a test problem.
- **Required gaps:** A factory-rejected core localization key must reach the cleanup report and prevent slot reuse.; The inherited unreadable-baseline, destroyed-extra-object, and paladin localization cases need observations through their actual decision paths as specified in R1-F2 through R1-F4.
- **Limitations:** The review used read-only source and record inspection. The foreground shell transcript was withheld. Runtime conclusions use the committed structured observations and restoration records.; The vanilla first-turn observation retains producer 03b3c5159 and loaded DLL 8479713b2fc33ba609ce8950af2aca393b7de266b6fa28a4a5272aa7947ddd1f. The current CotW observation retains producer dad02402d and loaded DLL 77a40e4b854bb8e4d5597951439699705bf0fb486fadf9ef58a219fddbbc32a5. The intervening changes preserve the vanilla gameplay path, and only evidence, documentation, and review records follow the CotW producer.

#### Summary

- **Delivered behavior:** A private cleric Turn Undead action spends one existing positive-channel use, resolves a native Will save, and makes a failed undead target flee. The recorded contracts establish the four source mappings, the native frightened-condition adaptation, the classification approach, and source-specific submenu children. The supplied feat emblem and action painting have distinct bindings.
- **Scope reviewed:** The native-contract-and-first-turn intermediate checkpoint, including all four findings incorporated from the predecessor enrollment. The remaining blockers concern the disposable CotW observer and its required evidence.
- **Pending later-phase work:** After intermediate acceptance, perform the authorized evidence-history cleanup at the idle boundary, preserve the producer map and receipts, and run fresh gates and review on the rewritten candidate.; Complete ordinary acquisition, remaining source and resource cases, the installed undead census, native resistance and DC modifier cases, turn-based execution, persistence, and module behavior.; Verify the rendered feat, submenu, tooltip, pinned action, and both icon consumers in the supported profiles before the final draft-PR handoff.
- **Unresolved questions:** none
- **Remaining owner review:** Judge the supplied artwork on its rendered in-game surfaces and make the final acceptance and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a2286b-20d0-7ec0-9800-eca439365d42`, duration 623.7s, response sha256 `65573a71862749508c9bd74f5dc565d4054d7e1baa54288ed9e51addd92ab6e1`, request `kmg-codex-turn-undead-20261129123832-cc13-r01-33af18`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ddc821b0a60dd5f30880932bf5c5edd79c30a298",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native first-turn requirement is met, and the mixed-failure replay verifies inherited R11-F1. A core localization collision can still leave the CotW probe slot reusable. Three negative observations required by the successor mission are also missing.\n\n## Continuation for Codex\n\nCarry a factory-rejected localization key into the cleanup report whether registration throws or returns an optional-route diagnostic. Use the existing registration observer and private controls to demonstrate the three inherited cases: an already-unreadable CurrentPack, loss of only the wrapper-owned extra object, and the same rejected PaladinExtra.Name value in both packs. For each case, capture the returned cleanup report and the enclosing slot\u2019s response to its next Begin. For collisions, also record how many registrations started after detection. Run the focused gate and the affected guarded CotW steps for observer changes, with restoration recorded. Preserve the accepted first-turn evidence under its original producer and keep the history cleanup and final acceptance work at their scheduled boundaries.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt on ddc821b0a60d records successful production compilation and 23 of 23 selected turn-undead tests passing. The gate took 23.1 seconds.",
      "Inherited R11-F1 is verified. The passing focused test replayed the two failures from 20261129T031618Z through ControlledFaultsVerdict with only the calculator expected. RecordWrappedAll forwarded both identities into the outer CleanupReport, and the next Begin was refused.",
      "Vanilla run 20261129T031853Z on producer 03b3c5159 recorded a successful cleric cast, channel pool 6 to 5, and DC 15 Will saves. The failed-save skeleton moved from 2.03 to 13.81 metres during the 13-second sample and made zero repeat saves through expiry. The zombie lord recovered on a successful repeat save.",
      "CotW run 20261129T165727Z on producer dad02402d recorded seven completed steps, ten private registrations with zero reported strays or surviving result objects, and eight controlled stop cases. Cleric 5 / Holy Vindicator 2 rolled DC 16 and cleric 5 / fighter 2 rolled DC 15. The two paladin actions spent one Extra Channel use and two Lay on Hands uses from their respective pools.",
      "The vanilla and CotW transactions, 3391401c344f4e238aec9393a810154c and ac85b4f3dc9a4e7a8c64ef7ea3a58b2b, record completed ownership, matching registry restoration hashes, and verified protected installation and saves.",
      "Read-only comparisons confirmed that all 43 predecessor run records were preserved, both contract extracts match their producing run records, both production art sources match the supplied originals, and the 64\u00d764 feat and 128\u00d7128 action PNGs match their canonical exports."
    ],
    "inspected": [
      "The fixed mission and its incorporated amendments, acceptance matrix, repository instructions, historical round-12 findings, controller receipt, and feature diff from 52755b617 to the reviewed candidate.",
      "The private ability and flight effect, source costs and DC calculators, classification policy, immunity and resistance contracts, CotW submenu publication, stable blueprint identities, and icon assignments.",
      "LocalizationService, the core and optional blueprint factories, CotwRegistrationBoundary and its stop controls, the focused replay tests, ProbeFailureLedger, and ProbeSlot."
    ],
    "limitations": [
      "The review used read-only source and record inspection. The foreground shell transcript was withheld. Runtime conclusions use the committed structured observations and restoration records.",
      "The vanilla first-turn observation retains producer 03b3c5159 and loaded DLL 8479713b2fc33ba609ce8950af2aca393b7de266b6fa28a4a5272aa7947ddd1f. The current CotW observation retains producer dad02402d and loaded DLL 77a40e4b854bb8e4d5597951439699705bf0fb486fadf9ef58a219fddbbc32a5. The intervening changes preserve the vanilla gameplay path, and only evidence, documentation, and review records follow the CotW producer."
    ],
    "required_gaps": [
      "A factory-rejected core localization key must reach the cleanup report and prevent slot reuse.",
      "The inherited unreadable-baseline, destroyed-extra-object, and paladin localization cases need observations through their actual decision paths as specified in R1-F2 through R1-F4."
    ],
    "source_inspection_only": [
      "For inherited R11-F2, the child now checks the actual text baseline before applying its private unreadable-pack control. For inherited R12-F1, the wrapper now checks CLR reference presence and Unity liveness separately.",
      "For inherited R12-F2, the registration loop routes the optional paladin localization diagnostic through ObserveRestorationFailure. The focused test exercises the diagnostic selector and ledger directly. The separate core exception path records the diagnostic only as a test problem."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The entry check accepts matching values across packs. The core ability factory then throws on the rejected value and destroys its partial ability. Line 1493 adds the exception only to problems. If rollback succeeds and the stray census is empty, line 1528 ends the loop with an empty cleanup report. ProbeSlot can report IsolationRestored and accept the next Begin.",
      "blocking_rationale": "A caller can reuse a disposable process after the observer has identified a localization value that makes core registration fail.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The named collision reaches the cleanup report and prevents reuse even when every private object is released.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1493
      },
      "priority": "P2",
      "requested_correction": "Route an identified core localization collision through the restoration-failure path, or detect the rejected value before registration. Keep ordinary test assertions distinct from isolation failures.",
      "requested_evidence": "Use private inputs with the same rejected Cleric.Name value in both packs. Show the named key in the returned cleanup report, zero registrations after detection, and refusal of the next Begin even with a clean object census.",
      "title": "A core localization collision can leave the probe slot reusable",
      "trigger": "After the live module has registered, both readable packs contain the same incorrect KMG.TurnUndead.Cleric.Name when the private registration starts."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "In 20261129T165727Z, unreadablePack has an empty localizationBaselineFailures list, targetApplied=true, and a consumed CurrentPack failure. Its refusal belongs to the child slot. This exercises the deliberately applied fault on a healthy baseline.",
      "blocking_rationale": "Inherited R11-F2 requires evidence that a genuine failure with the same text survives the wrapper\u2019s consumption decision.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The child stops at entry, the wrapper consumes nothing, and the genuine unreadable-pack failure reaches the enclosing slot.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1151
      },
      "priority": "P2",
      "requested_correction": "Exercise the existing reader and wrapper with the unreadable dictionary present in their private baseline before the control is requested.",
      "requested_evidence": "Record zero registrations, no applied control, the CurrentPack failure in the outer CleanupReport, IsolationRestored=false, and refusal of its next Begin. Retain the healthy and deliberately injected cases.",
      "title": "The genuine unreadable-pack case lacks outer-slot evidence",
      "trigger": "CurrentPack already has a null Strings dictionary while CurrentPackFast contains all required keys."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The paired row in 20261129T165727Z records keptByChild=true and targetRecovered=true. The focused mixed-failure replay also uses a recovered pair. Neither exercises the repaired Unity liveness check with a destroyed extra object.",
      "blocking_rationale": "Inherited R12-F1 specifically requires the case that distinguishes a destroyed Unity reference from an omitted object. The recorded healthy pair would also pass the predecessor\u2019s faulty check.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Loss of the supplied extra object makes recovery false, leaves both child failures in the outer cleanup report, and prevents reuse.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1623
      },
      "priority": "P2",
      "requested_correction": "Exercise the existing private pair with only the extra object destroyed by the time child release returns.",
      "requested_evidence": "Show the calculator alive and the supplied extra object destroyed before wrapper recovery, both named failures forwarded, and the enclosing slot refusing its next Begin. Retain the case where the owner recovers both objects.",
      "title": "The paired-object control demonstrates only successful preservation",
      "trigger": "The calculator survives child release and the wrapper still holds a managed reference to the destroyed foreign extra object."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The focused test constructs the expected diagnostic as a string literal and calls ledger.Observe from WrapperProbe.FinalRelease. It never supplies pack values or enters the registration loop. The native registryCollision case produces a blueprint GUID collision, and conflictingTextValue changes one pack\u2019s Fleeing.Name.",
      "blocking_rationale": "The passing test would still pass if the registration loop stopped forwarding the paladin diagnostic or started another registration after detecting it.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Private inputs produce the paladin localization rejection and the actual observer records the key and stops further registrations.",
      "id": "R1-F4",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs",
        "line": 494
      },
      "priority": "P2",
      "requested_correction": "Exercise inherited R12-F2 with identical rejected PaladinExtra.Name values in private pack inputs through the registration observer.",
      "requested_evidence": "Capture the named localization failure, zero registrations after detection, the returned cleanup report, and refusal of the next Begin. Keep the healthy optional route and the contained blueprint GUID collision as controls.",
      "title": "The paladin collision test bypasses the registration loop",
      "trigger": "Both packs contain the same incorrect KMG.TurnUndead.PaladinExtra.Name and the optional factory returns its localization failure through ExtraRouteStatus."
    },
    {
      "acceptance_ids": [
        "TU-01"
      ],
      "actual": "The Candidate and environment table identifies only the stopped enrollment and its Claude developer session. The current correction section identifies the native producer but omits the successor enrollment.",
      "blocking_rationale": "The controller receipt and per-run producer identities already establish provenance for this review.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "A reader can distinguish the predecessor\u2019s twelve rounds from the successor\u2019s first review in the implementation record.",
      "id": "R1-F5",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 12
      },
      "priority": "P3",
      "requested_correction": "Label the original enrollment as historical and identify the successor enrollment in the current correction section.",
      "requested_evidence": "A documentation update matching the controller request and preserving the historical producer references is sufficient.",
      "title": "The environment table still identifies the predecessor as current",
      "trigger": "A maintainer uses the implementation record to locate this checkpoint\u2019s controller run."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r01-33af18",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A private cleric Turn Undead action spends one existing positive-channel use, resolves a native Will save, and makes a failed undead target flee. The recorded contracts establish the four source mappings, the native frightened-condition adaptation, the classification approach, and source-specific submenu children. The supplied feat emblem and action painting have distinct bindings.",
    "pending_later_phase_work": [
      "After intermediate acceptance, perform the authorized evidence-history cleanup at the idle boundary, preserve the producer map and receipts, and run fresh gates and review on the rewritten candidate.",
      "Complete ordinary acquisition, remaining source and resource cases, the installed undead census, native resistance and DC modifier cases, turn-based execution, persistence, and module behavior.",
      "Verify the rendered feat, submenu, tooltip, pinned action, and both icon consumers in the supported profiles before the final draft-PR handoff."
    ],
    "remaining_owner_review": [
      "Judge the supplied artwork on its rendered in-game surfaces and make the final acceptance and release decisions."
    ],
    "scope_reviewed": "The native-contract-and-first-turn intermediate checkpoint, including all four findings incorporated from the predecessor enrollment. The remaining blockers concern the disposable CotW observer and its required evidence.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
