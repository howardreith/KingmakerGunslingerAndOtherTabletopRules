<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r03-review part=1/1 sha256=4ffac202eabadaed8f3d21aa438e3efa5f99a8e6187d3331490235889c9e2375 -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `72a7d80282`

**Decision:** `changes_required` — Both round-two fixes are verified, and the native cleric cast meets the gameplay exit condition. Two observer paths can still report a false pass. Ordinary registration can silently recreate a missing live localization key, and the new late-baseline controls can discard an independent child assertion.

### Continuation for Codex

Keep the correction in the existing Turn Undead registration observer and its focused checks. Use a private pack input to show that a key lost after the frame yield is detected before ordinary registration can write it back. Replay a retained late-baseline row with one additional child assertion and show that it reaches the enclosing test verdict. Run the required focused gate and the affected guarded registration steps with restoration. Carry the first-turn evidence forward under its original producer. Full gameplay and rendered UI acceptance belong to final review.

#### Findings

**R3-F1** · P2 · defect · blocks readiness — Ordinary private registration can silently refill a live localization key
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1437`; acceptance: TU-36
- Trigger: CurrentPack contains KMG.TurnUndead.Duration at entry, then loses it during the yield at line 1342 or between ordinary iterations. CurrentPackFast still contains the expected value.
- Expected: A missing required key stops the affected registration before the factory writes to the pack. The named failure reaches the cleanup report and prevents slot reuse.
- Actual: Only the deliberate collision path revalidates its selected key immediately before registration. The ordinary path calls register.Invoke with the live localization packs. LocalizationService.RegisterInPack adds the missing Duration value back. The later comparison then sees the same text recorded at entry, so the write can go undetected and the loop can continue.
- Why it blocks / does not: The private blueprint fixture can modify live localization data and report restored isolation. This defeats the registration session's explicit missing-key safeguard.
- Requested correction: Check the applicable packs and required keys at each ordinary registration call after a yield. Record late drift before the factory can recreate the missing value.
- Requested evidence: Start with a complete private pack input, remove KMG.TurnUndead.Duration from CurrentPack after entry, and exercise the ordinary invocation decision. Show that the affected call never starts, the key stays absent, the cleanup report names it and the slot refuses its next Begin. Retain the healthy registration result.

**R3-F2** · P2 · defect · blocks readiness — Late-baseline controls can discard a separate calculator assertion
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1862`; acceptance: TU-03, TU-36
- Trigger: During rejectedPaladinBaseline or lateUnreadablePack, the healthy cleric calculator check at line 1332 records a progression failure. That check allows execution to continue to the planned localization stop.
- Expected: The enclosing test accepts the planned baseline diagnostics and reports any independent child assertion. Cleanup retains its separate verdict.
- Actual: The inner call sets forwardBaselineFailure to true and skips the comparison with child.problems. The enclosing baseline branch checks registration counts, fault markers, cleanup and refusal. It never examines independent test assertions. An additional calculator failure can therefore appear in the child's testFailure while the enclosing control passes.
- Why it blocks / does not: A guarded registration step can certify a case in which its own observer detected a broken source-progression contract.
- Requested correction: Forward independent test assertions through both levels of the existing late-baseline controls. Discount only the predetermined diagnostics for the case.
- Requested evidence: Replay a retained late-baseline row through the enclosing verdict, first as recorded and then with the healthy-cleric progression assertion added to the child's problems. The recorded row should pass and the altered row should fail with the named assertion while its cleanup entries and refusal stay identical.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — The collision control now checks the selected name against the factory's accepted value before substitution. In 20261129T185835Z, equal rejected paladin values produced two named failures and a late unreadable CurrentPack produced one. Both cases started zero registrations, consumed nothing at the tested boundary and reached an enclosing slot that refused reuse. The healthy injections still reached the factory.
- **R2-F2** — `fix_verified` — The paladin collision wrapper now applies the same feat, flight buff, eight-action and progression check as its child. The focused replay accepted the retained paladin row and reported both a substituted cleric fallback and a separate child assertion in their respective cases. The new R3-F2 concerns controls that stop before registration.

#### Evidence assessment

- **Inspected:** The enrolled mission and acceptance matrix, repository validation and review policies, prior findings, correction diff, controller receipt and native evidence extracts.; The registration loop, localization factory, child assertion checks, cleanup ledger and ProbeSlot reuse decision.; The installed-reference contract extracts, classification decisions, channel and submenu mappings, and supplied icon destinations. The final commit changes evidence and documentation after the guarded producer.
- **Executed verification:** The controller receipt for 72a7d80282aa records successful production compilation and 24 of 24 turn-undead tests passing in a 4.5-second focused gate, including the retained paladin collision replay.; Guarded run 20261129T185835Z on producer 9fe9709e454e1172a388cb55e13c1d4c62b45bf8 records ten ordinary registrations, eight original stop controls and six negative controls. Transaction 29fc4931f965483cb648aedd2818c759 verified registry restoration, installation integrity and all 95 protected save files.; Retained run 20261129T031853Z on 03b3c5159 records a successful cleric cast, a channel debit from 6 to 5, and a failed DC 15 Will save. The affected skeleton moved from 2.03 to 13.81 metres from the caster during the 13-second sample. Git comparison confirmed the product source and first-turn probe match this candidate.
- **Source inspection only:** Traced the frame yields, ordinary register.Invoke call, LocalizationService.RegisterInPack write and post-registration comparison for R3-F1.; Traced the inner and enclosing late-baseline branches, including the forwardBaselineFailure guard, for R3-F2.
- **Required gaps:** Demonstrate that a required key lost after entry cannot be written into a live pack by an ordinary private registration.; Demonstrate that an independent child assertion survives the late-baseline control even when every cleanup observation matches its retained row.
- **Limitations:** This was a read-only review. Native outcomes were checked against the retained structured extracts. The foreground transcript exposes the controller gate receipt, while raw game logs remain in the lab.; The two new findings are source-traced failure cases. The retained guarded run exercised healthy ordinary registrations and the planned late faults.

#### Summary

- **Delivered behavior:** The private cleric action spends one existing channel use and produces a native Will save and fleeing response. The contract record identifies the supported source costs and DC routes, the intelligent-undead repeat-save policy, the native Frightened adaptation, and the distinct feat and action icon consumers.
- **Scope reviewed:** Round-three registration observer changes, their ordinary and controlled callers, the focused receipt, the guarded CotW registration evidence and the preserved intermediate first-turn result.
- **Pending later-phase work:** Perform the authorized evidence-history cleanup at the idle boundary after intermediate acceptance and before final gates and review.; Complete normal acquisition, remaining source and resource cases, the installed undead census, resistance and protection observations, turn-based execution and save/load coverage.; Verify rendered feat, submenu, hotbar and icon presentation and complete the final owner-review handoff.
- **Unresolved questions:** none
- **Remaining owner review:** Subjective acceptance of the two supplied icons on their rendered game surfaces and the eventual merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a228b0-463a-7e61-a580-12a399f6af9c`, duration 578.5s, response sha256 `0c258fdb3c63a56469d44086217c5e1e8b1a27f21fad72d240fbb0512c4da9b1`, request `kmg-codex-turn-undead-20261129123832-cc13-r03-97aa1d`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "72a7d80282aae161b657f335c7c80d00c0242afe",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "Both round-two fixes are verified, and the native cleric cast meets the gameplay exit condition. Two observer paths can still report a false pass. Ordinary registration can silently recreate a missing live localization key, and the new late-baseline controls can discard an independent child assertion.\n\n### Continuation for Codex\n\nKeep the correction in the existing Turn Undead registration observer and its focused checks. Use a private pack input to show that a key lost after the frame yield is detected before ordinary registration can write it back. Replay a retained late-baseline row with one additional child assertion and show that it reaches the enclosing test verdict. Run the required focused gate and the affected guarded registration steps with restoration. Carry the first-turn evidence forward under its original producer. Full gameplay and rendered UI acceptance belong to final review.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for 72a7d80282aa records successful production compilation and 24 of 24 turn-undead tests passing in a 4.5-second focused gate, including the retained paladin collision replay.",
      "Guarded run 20261129T185835Z on producer 9fe9709e454e1172a388cb55e13c1d4c62b45bf8 records ten ordinary registrations, eight original stop controls and six negative controls. Transaction 29fc4931f965483cb648aedd2818c759 verified registry restoration, installation integrity and all 95 protected save files.",
      "Retained run 20261129T031853Z on 03b3c5159 records a successful cleric cast, a channel debit from 6 to 5, and a failed DC 15 Will save. The affected skeleton moved from 2.03 to 13.81 metres from the caster during the 13-second sample. Git comparison confirmed the product source and first-turn probe match this candidate."
    ],
    "inspected": [
      "The enrolled mission and acceptance matrix, repository validation and review policies, prior findings, correction diff, controller receipt and native evidence extracts.",
      "The registration loop, localization factory, child assertion checks, cleanup ledger and ProbeSlot reuse decision.",
      "The installed-reference contract extracts, classification decisions, channel and submenu mappings, and supplied icon destinations. The final commit changes evidence and documentation after the guarded producer."
    ],
    "limitations": [
      "This was a read-only review. Native outcomes were checked against the retained structured extracts. The foreground transcript exposes the controller gate receipt, while raw game logs remain in the lab.",
      "The two new findings are source-traced failure cases. The retained guarded run exercised healthy ordinary registrations and the planned late faults."
    ],
    "required_gaps": [
      "Demonstrate that a required key lost after entry cannot be written into a live pack by an ordinary private registration.",
      "Demonstrate that an independent child assertion survives the late-baseline control even when every cleanup observation matches its retained row."
    ],
    "source_inspection_only": [
      "Traced the frame yields, ordinary register.Invoke call, LocalizationService.RegisterInPack write and post-registration comparison for R3-F1.",
      "Traced the inner and enclosing late-baseline branches, including the forwardBaselineFailure guard, for R3-F2."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "Only the deliberate collision path revalidates its selected key immediately before registration. The ordinary path calls register.Invoke with the live localization packs. LocalizationService.RegisterInPack adds the missing Duration value back. The later comparison then sees the same text recorded at entry, so the write can go undetected and the loop can continue.",
      "blocking_rationale": "The private blueprint fixture can modify live localization data and report restored isolation. This defeats the registration session's explicit missing-key safeguard.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A missing required key stops the affected registration before the factory writes to the pack. The named failure reaches the cleanup report and prevents slot reuse.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1437
      },
      "priority": "P2",
      "requested_correction": "Check the applicable packs and required keys at each ordinary registration call after a yield. Record late drift before the factory can recreate the missing value.",
      "requested_evidence": "Start with a complete private pack input, remove KMG.TurnUndead.Duration from CurrentPack after entry, and exercise the ordinary invocation decision. Show that the affected call never starts, the key stays absent, the cleanup report names it and the slot refuses its next Begin. Retain the healthy registration result.",
      "title": "Ordinary private registration can silently refill a live localization key",
      "trigger": "CurrentPack contains KMG.TurnUndead.Duration at entry, then loses it during the yield at line 1342 or between ordinary iterations. CurrentPackFast still contains the expected value."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-36"
      ],
      "actual": "The inner call sets forwardBaselineFailure to true and skips the comparison with child.problems. The enclosing baseline branch checks registration counts, fault markers, cleanup and refusal. It never examines independent test assertions. An additional calculator failure can therefore appear in the child's testFailure while the enclosing control passes.",
      "blocking_rationale": "A guarded registration step can certify a case in which its own observer detected a broken source-progression contract.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The enclosing test accepts the planned baseline diagnostics and reports any independent child assertion. Cleanup retains its separate verdict.",
      "id": "R3-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1862
      },
      "priority": "P2",
      "requested_correction": "Forward independent test assertions through both levels of the existing late-baseline controls. Discount only the predetermined diagnostics for the case.",
      "requested_evidence": "Replay a retained late-baseline row through the enclosing verdict, first as recorded and then with the healthy-cleric progression assertion added to the child's problems. The recorded row should pass and the altered row should fail with the named assertion while its cleanup entries and refusal stay identical.",
      "title": "Late-baseline controls can discard a separate calculator assertion",
      "trigger": "During rejectedPaladinBaseline or lateUnreadablePack, the healthy cleric calculator check at line 1332 records a progression failure. That check allows execution to continue to the planned localization stop."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The collision control now checks the selected name against the factory's accepted value before substitution. In 20261129T185835Z, equal rejected paladin values produced two named failures and a late unreadable CurrentPack produced one. Both cases started zero registrations, consumed nothing at the tested boundary and reached an enclosing slot that refused reuse. The healthy injections still reached the factory."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The paladin collision wrapper now applies the same feat, flight buff, eight-action and progression check as its child. The focused replay accepted the retained paladin row and reported both a substituted cleric fallback and a separate child assertion in their respective cases. The new R3-F2 concerns controls that stop before registration."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r03-97aa1d",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private cleric action spends one existing channel use and produces a native Will save and fleeing response. The contract record identifies the supported source costs and DC routes, the intelligent-undead repeat-save policy, the native Frightened adaptation, and the distinct feat and action icon consumers.",
    "pending_later_phase_work": [
      "Perform the authorized evidence-history cleanup at the idle boundary after intermediate acceptance and before final gates and review.",
      "Complete normal acquisition, remaining source and resource cases, the installed undead census, resistance and protection observations, turn-based execution and save/load coverage.",
      "Verify rendered feat, submenu, hotbar and icon presentation and complete the final owner-review handoff."
    ],
    "remaining_owner_review": [
      "Subjective acceptance of the two supplied icons on their rendered game surfaces and the eventual merge or release decision."
    ],
    "scope_reviewed": "Round-three registration observer changes, their ordinary and controlled callers, the focused receipt, the guarded CotW registration evidence and the preserved intermediate first-turn result.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
