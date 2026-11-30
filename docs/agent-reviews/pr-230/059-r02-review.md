<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r02-review part=1/1 sha256=8ad1ed22c3ecb72a56bb11c84228d35c28db330620125626dde8d95d13b0642c -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `5d91bdbaa2`

**Decision:** `changes_required` — All five round-one findings are resolved. The native cleric cast, resource debit, flight and transaction restoration remain supported. Two defects in the new collision controls still allow a genuine localization fault to appear restored or an independent registration assertion to disappear from the test verdict.

## Continuation for Codex

Keep the correction within the existing CotW registration observer, its focused tests and evidence. Establish that the original text is acceptable to the factory before injecting a collision. Forward genuine pack failures to the cleanup report. Preserve independent child assertions in the enclosing test verdict. Use private inputs for the pack cases and the retained paladin row for the verdict comparison. Run the required focused gate and the affected guarded CotW steps for observer changes. Preserve the first-turn producer and the scheduled boundary for history cleanup and final acceptance.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — The collision control can certify an invalid live localization baseline
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:2148`; acceptance: TU-36
- Trigger: Both packs already contain the ordinary paladin label for KMG.TurnUndead.PaladinExtra.Name when its collision case starts, or CurrentPack.Strings becomes unreadable during the yield between entry validation and registration.
- Expected: Consumption requires proof that the private substitution introduced the rejection. A genuine live pack failure reaches the enclosing cleanup report and prevents reuse.
- Actual: RegisterWithPrivateCollision accepts any matching original values other than the injection marker. It can restore an already-rejected value and consume the same-key diagnostic as its own. If it detects an unreadable dictionary, its guard throws outside register.Invoke. The iterator records that exception only as a test problem and skips the later live-state check. With clean object release, the slot can accept another Begin.
- Why it blocks / does not: The enclosing runner can receive a restored-isolation verdict while the live localization data would still make registration fail.
- Requested correction: Validate the selected key against the value the factory accepts immediately before substitution. Record genuine unreadability or rejected live text through the restoration ledger before exiting the control.
- Requested evidence: Use private inputs for equal, already-rejected PaladinExtra.Name values and for a dictionary that becomes unreadable after entry. Show the genuine failure in the enclosing cleanup report, zero consumption of that failure and refusal of the next Begin. Retain the healthy injection case.

**R2-F2** · P2 · defect · blocks readiness — The paladin collision control can pass after a core registration assertion fails
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1817`; acceptance: TU-03, TU-36
- Trigger: The optional factory returns the expected localization diagnostic and all eight actions resolve, but the same private registration reports a core source using fallback DC progression.
- Expected: The enclosing test accepts the intended collision while preserving any independent failure of the core registration checks. Cleanup and test verdicts retain their separate meanings.
- Actual: The child checks the flight buff and DC summary at line 1523. The enclosing paladin check examines the feat and eight actions but omits the flight buff and DC summary. It saves outcome.TestFailure only as evidence at line 1830. An additional child assertion therefore has no effect on the enclosing verdict when the cleanup entries match the expected collision.
- Why it blocks / does not: The guarded step can pass after its own registration observer reports that the optional fallback broke a required core contract.
- Requested correction: Carry independent child assertions into the enclosing test verdict and apply the complete core-registration check to the optional fallback result.
- Requested evidence: Replay the retained paladin collision row through the verdict used by the wrapper. The recorded row should pass. With one core progression changed to fallback, the enclosing test should report that independent failure even though the cleanup entries are identical.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — In 183325Z, the real core factory threw for KMG.TurnUndead.Cleric.Name. The named exception reached the registration slot's cleanup report. One registration started, zero followed detection, the stray census was empty and the slot refused reuse.
- **R1-F2** — `fix_verified` — baselineUnreadablePack supplied the unreadable private baseline before the requested injection. The reader stopped at entry with zero registrations and targetApplied=false. The wrapper consumed nothing, forwarded the exact CurrentPack failure and its enclosing slot refused reuse.
- **R1-F3** — `fix_verified` — lostForeignExtra recorded the calculator alive and the supplied extra object destroyed after child release. Recovery was false, the wrapper cleared its remaining object and forwarded both named failures. Its enclosing slot refused reuse. The paired preservation control also passed.
- **R1-F4** — `fix_verified` — The private two-pack input reached the real optional factory and produced the PaladinExtra.Name fallback diagnostic. The recorded result retained the feat, flight buff and eight core actions. The observer started zero registrations after detection, restored the pack references and refused reuse. The healthy and blueprint GUID collision controls were retained.
- **R1-F5** — `fix_verified` — The implementation record labels the predecessor controller and developer session as historical, names successor enrollment kmg-codex-turn-undead-20261129123832-cc13 and identifies the twelve-round archive at ddc821b0a.

#### Evidence assessment

- **Inspected:** The enrolled mission and incorporated owner decisions, acceptance matrix, repository policies, developer report, prior findings, controller receipt and correction diff from ddc821b0a to 5d91bdbaa.; The registration factory, localization service, private pack substitution, Unity object ownership checks, child and enclosing probe verdicts, cleanup ledger and focused tests.; The vanilla and CotW contract extracts, native run records, implementation record and icon bindings. The two production art masters match the supplied originals by SHA-256. Only documentation and evidence files changed between the latest native producer and the review head.
- **Executed verification:** The controller receipt for 5d91bdbaa2c3502c379d3f3c437c9f1ef2828a8f records production compilation and 23 of 23 turn-undead tests passing in 5.8 seconds.; Guarded CotW run 20261129T183325Z completed all three selected steps on producer 47068d6caac5687dbed9d04e6de3f01a64a260d8. The loaded product DLL SHA-256 was cc58da8be507b567e6c9505c82ec11a1bfaa789305cd2970b1c7baebc203b27a. The staged harness SHA-256 was 637854d79249446d8b38b8c5428e1b410ed5a9ae27f2a42706cecfbc353131cf.; The CotW record contains ten ordinary private registrations, eight original stop controls and four new negative controls. All ten registrations finished with zero live private result objects, zero strays and zero lost donor components. The successful run and both preceding timeout runs record completed transactions, matching registry restoration hashes and verified owner installation and save integrity.; Retained vanilla run 20261129T031853Z on producer 03b3c5159caa6c924d0bbfedf8349d6db95b3f07 records a successful cleric cast, pool 6 to 5 and DC 15 Will saves. The failed skeleton moved from 2.03 to 13.81 metres in the 13-second sample and made zero repeat saves through expiry. The intelligent zombie lord recovered on a successful repeat save.
- **Source inspection only:** The late unreadable-pack path and the equal, already-rejected text path follow from RegisterWithPrivateCollision, the iterator exception handler and ProbeSlot. The retained run did not exhibit either failure.; An in-memory comparison using the retained paladin row showed that changing only empyreal:progression to empyreal:fallback makes the child's core check fail while leaving the enclosing paladin predicate true. This was a comparison of the source predicates, not a native run.
- **Required gaps:** Demonstrate that a defective original pack reaches the enclosing cleanup report when the collision control itself encounters it.; Demonstrate that an independent registration assertion fails the enclosing test even when the expected collision is the only cleanup entry.
- **Limitations:** This was a read-only review. The foreground transcript was withheld. Execution findings use the controller receipt and retained structured native records. The underlying machine-local logs were outside the snapshot.; The latest native run covered CotW contracts and registration. The vanilla gameplay observations retain their original producer, and rendered UI acceptance remains pending.

#### Summary

- **Delivered behavior:** The private cleric action spends one existing positive-channel use and makes a failed undead target flee through the native rules. The installed 2.1.7b contracts document source costs, DC progression, immunity and resistance seams, intelligent-only repeat saves, and the native panic adaptation. The CotW extract places the four source children and the extra paladin payment child under their intended wrappers.
- **Scope reviewed:** Intermediate native-contract-and-first-turn checkpoint, concentrating on the round-two registration repair, its enclosing verdicts, the preserved first-turn evidence and runtime restoration.
- **Pending later-phase work:** After intermediate acceptance, perform the authorized evidence-history cleanup at the idle boundary, preserving original producer identities and obtaining fresh final gates and review.; Complete final acceptance for normal feat acquisition, remaining source and resource cases, the installed undead census, resistance and DC modifiers, turn-based behavior, persistence and module transitions.; Verify rendered feat and action icons, submenu use, tooltip and hotbar behavior in the supported profiles.
- **Unresolved questions:** none
- **Remaining owner review:** Subjective acceptance of the rendered artwork and presentation.; Any eventual merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22899-a358-7cf1-bbef-2b4c5b9270b7`, duration 638.7s, response sha256 `d839d97862cdaade38a2570474e9f6b8c09b31e4bbebb4c5c87a83cf9bc3c3f2`, request `kmg-codex-turn-undead-20261129123832-cc13-r02-d9b28b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "5d91bdbaa2c3502c379d3f3c437c9f1ef2828a8f",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "All five round-one findings are resolved. The native cleric cast, resource debit, flight and transaction restoration remain supported. Two defects in the new collision controls still allow a genuine localization fault to appear restored or an independent registration assertion to disappear from the test verdict.\n\n## Continuation for Codex\n\nKeep the correction within the existing CotW registration observer, its focused tests and evidence. Establish that the original text is acceptable to the factory before injecting a collision. Forward genuine pack failures to the cleanup report. Preserve independent child assertions in the enclosing test verdict. Use private inputs for the pack cases and the retained paladin row for the verdict comparison. Run the required focused gate and the affected guarded CotW steps for observer changes. Preserve the first-turn producer and the scheduled boundary for history cleanup and final acceptance.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for 5d91bdbaa2c3502c379d3f3c437c9f1ef2828a8f records production compilation and 23 of 23 turn-undead tests passing in 5.8 seconds.",
      "Guarded CotW run 20261129T183325Z completed all three selected steps on producer 47068d6caac5687dbed9d04e6de3f01a64a260d8. The loaded product DLL SHA-256 was cc58da8be507b567e6c9505c82ec11a1bfaa789305cd2970b1c7baebc203b27a. The staged harness SHA-256 was 637854d79249446d8b38b8c5428e1b410ed5a9ae27f2a42706cecfbc353131cf.",
      "The CotW record contains ten ordinary private registrations, eight original stop controls and four new negative controls. All ten registrations finished with zero live private result objects, zero strays and zero lost donor components. The successful run and both preceding timeout runs record completed transactions, matching registry restoration hashes and verified owner installation and save integrity.",
      "Retained vanilla run 20261129T031853Z on producer 03b3c5159caa6c924d0bbfedf8349d6db95b3f07 records a successful cleric cast, pool 6 to 5 and DC 15 Will saves. The failed skeleton moved from 2.03 to 13.81 metres in the 13-second sample and made zero repeat saves through expiry. The intelligent zombie lord recovered on a successful repeat save."
    ],
    "inspected": [
      "The enrolled mission and incorporated owner decisions, acceptance matrix, repository policies, developer report, prior findings, controller receipt and correction diff from ddc821b0a to 5d91bdbaa.",
      "The registration factory, localization service, private pack substitution, Unity object ownership checks, child and enclosing probe verdicts, cleanup ledger and focused tests.",
      "The vanilla and CotW contract extracts, native run records, implementation record and icon bindings. The two production art masters match the supplied originals by SHA-256. Only documentation and evidence files changed between the latest native producer and the review head."
    ],
    "limitations": [
      "This was a read-only review. The foreground transcript was withheld. Execution findings use the controller receipt and retained structured native records. The underlying machine-local logs were outside the snapshot.",
      "The latest native run covered CotW contracts and registration. The vanilla gameplay observations retain their original producer, and rendered UI acceptance remains pending."
    ],
    "required_gaps": [
      "Demonstrate that a defective original pack reaches the enclosing cleanup report when the collision control itself encounters it.",
      "Demonstrate that an independent registration assertion fails the enclosing test even when the expected collision is the only cleanup entry."
    ],
    "source_inspection_only": [
      "The late unreadable-pack path and the equal, already-rejected text path follow from RegisterWithPrivateCollision, the iterator exception handler and ProbeSlot. The retained run did not exhibit either failure.",
      "An in-memory comparison using the retained paladin row showed that changing only empyreal:progression to empyreal:fallback makes the child's core check fail while leaving the enclosing paladin predicate true. This was a comparison of the source predicates, not a native run."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "RegisterWithPrivateCollision accepts any matching original values other than the injection marker. It can restore an already-rejected value and consume the same-key diagnostic as its own. If it detects an unreadable dictionary, its guard throws outside register.Invoke. The iterator records that exception only as a test problem and skips the later live-state check. With clean object release, the slot can accept another Begin.",
      "blocking_rationale": "The enclosing runner can receive a restored-isolation verdict while the live localization data would still make registration fail.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Consumption requires proof that the private substitution introduced the rejection. A genuine live pack failure reaches the enclosing cleanup report and prevents reuse.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 2148
      },
      "priority": "P2",
      "requested_correction": "Validate the selected key against the value the factory accepts immediately before substitution. Record genuine unreadability or rejected live text through the restoration ledger before exiting the control.",
      "requested_evidence": "Use private inputs for equal, already-rejected PaladinExtra.Name values and for a dictionary that becomes unreadable after entry. Show the genuine failure in the enclosing cleanup report, zero consumption of that failure and refusal of the next Begin. Retain the healthy injection case.",
      "title": "The collision control can certify an invalid live localization baseline",
      "trigger": "Both packs already contain the ordinary paladin label for KMG.TurnUndead.PaladinExtra.Name when its collision case starts, or CurrentPack.Strings becomes unreadable during the yield between entry validation and registration."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-36"
      ],
      "actual": "The child checks the flight buff and DC summary at line 1523. The enclosing paladin check examines the feat and eight actions but omits the flight buff and DC summary. It saves outcome.TestFailure only as evidence at line 1830. An additional child assertion therefore has no effect on the enclosing verdict when the cleanup entries match the expected collision.",
      "blocking_rationale": "The guarded step can pass after its own registration observer reports that the optional fallback broke a required core contract.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The enclosing test accepts the intended collision while preserving any independent failure of the core registration checks. Cleanup and test verdicts retain their separate meanings.",
      "id": "R2-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1817
      },
      "priority": "P2",
      "requested_correction": "Carry independent child assertions into the enclosing test verdict and apply the complete core-registration check to the optional fallback result.",
      "requested_evidence": "Replay the retained paladin collision row through the verdict used by the wrapper. The recorded row should pass. With one core progression changed to fallback, the enclosing test should report that independent failure even though the cleanup entries are identical.",
      "title": "The paladin collision control can pass after a core registration assertion fails",
      "trigger": "The optional factory returns the expected localization diagnostic and all eight actions resolve, but the same private registration reports a core source using fallback DC progression."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "In 183325Z, the real core factory threw for KMG.TurnUndead.Cleric.Name. The named exception reached the registration slot's cleanup report. One registration started, zero followed detection, the stray census was empty and the slot refused reuse."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "baselineUnreadablePack supplied the unreadable private baseline before the requested injection. The reader stopped at entry with zero registrations and targetApplied=false. The wrapper consumed nothing, forwarded the exact CurrentPack failure and its enclosing slot refused reuse."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "lostForeignExtra recorded the calculator alive and the supplied extra object destroyed after child release. Recovery was false, the wrapper cleared its remaining object and forwarded both named failures. Its enclosing slot refused reuse. The paired preservation control also passed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The private two-pack input reached the real optional factory and produced the PaladinExtra.Name fallback diagnostic. The recorded result retained the feat, flight buff and eight core actions. The observer started zero registrations after detection, restored the pack references and refused reuse. The healthy and blueprint GUID collision controls were retained."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The implementation record labels the predecessor controller and developer session as historical, names successor enrollment kmg-codex-turn-undead-20261129123832-cc13 and identifies the twelve-round archive at ddc821b0a."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r02-d9b28b",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private cleric action spends one existing positive-channel use and makes a failed undead target flee through the native rules. The installed 2.1.7b contracts document source costs, DC progression, immunity and resistance seams, intelligent-only repeat saves, and the native panic adaptation. The CotW extract places the four source children and the extra paladin payment child under their intended wrappers.",
    "pending_later_phase_work": [
      "After intermediate acceptance, perform the authorized evidence-history cleanup at the idle boundary, preserving original producer identities and obtaining fresh final gates and review.",
      "Complete final acceptance for normal feat acquisition, remaining source and resource cases, the installed undead census, resistance and DC modifiers, turn-based behavior, persistence and module transitions.",
      "Verify rendered feat and action icons, submenu use, tooltip and hotbar behavior in the supported profiles."
    ],
    "remaining_owner_review": [
      "Subjective acceptance of the rendered artwork and presentation.",
      "Any eventual merge or release decision."
    ],
    "scope_reviewed": "Intermediate native-contract-and-first-turn checkpoint, concentrating on the round-two registration repair, its enclosing verdicts, the preserved first-turn evidence and runtime restoration.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
