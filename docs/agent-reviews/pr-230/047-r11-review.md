<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r11-review part=1/1 sha256=88755c49a1720c114329adc3ee8224409dec5a3a690dd6b19ca517d7b144ac73 -->
### Codex GPT-6.2 Astra — review — round 11 — candidate `43763b9bc7`

**Decision:** `changes_required` — All four pending findings are fixed. The native evidence establishes the cleric cast, failed Will save, flight and one-use debit. Three failure paths in the revised observers still compromise their cleanup verdicts.

## Continuation for Claude

Keep the correction within the existing Turn Undead probes, focused tests and implementation record. At registration entry, collect the independent read-only checks before deciding which controlled failure can be consumed. Account for localization inputs that the private blueprint factory rejects. In both abandon drivers, use the released probes’ actual subscription state when judging recovery.

Exercise the counterexamples in the findings with private inputs and the existing outer slot. Run the required focused gate and the affected guarded steps for changed observers, and record restoration. Preserve the accepted first-cast evidence under its producer identity. The four-source scope, classification decisions, history-cleanup timing and final gameplay and presentation work retain their existing schedule.

#### Findings

**R11-F1** · P2 · defect · blocks readiness — The new entry return hides independent contamination
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1145`; acceptance: TU-36
- Trigger: The pre-existing-calculator control starts with both its deliberate calculator and an extra-route object outside the live child’s ownership.
- Expected: The child reports both entry failures before any mutation. The independent object reaches the outer cleanup report and prevents reuse.
- Actual: The calculator sets stoppedOnCleanupFailure at line 1113. The new return at line 1145 skips the live identity check and the extra-route ownership check at lines 1170 and 1178. Previously both ran before the entry stop. The wrapper can destroy its controlled calculator, consume the only reported observation and start the next case while the unrelated object remains.
- Why it blocks / does not: A controlled fault can hide independent contamination and allow reuse of the disposable process.
- Requested correction: Complete the independent read-only entry checks before the common stop before the first plan call. Keep the actual text snapshot available for comparisons when a control supplies an incomplete view of it.
- Requested evidence: Combine the controlled pre-existing calculator with one independently unowned extra-route object in the existing entry check. Show zero plan calls, the independent object in the outer CleanupReport, and refused reuse.

**R11-F2** · P2 · defect · blocks readiness — The entry check admits localization inputs that can strand private objects
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1881`; acceptance: TU-36
- Trigger: CurrentPack exists with no string dictionary while CurrentPackFast is populated, or a required key contains a value that private registration rejects.
- Expected: A present unreadable pack stops the probe at entry. A localization collision either stops construction up front or leaves every partially created object accounted for.
- Actual: TurnTextPacks silently skips a present pack whose Strings is null. A populated fast pack now lets that input pass entry, whereas the previous current-pack check stopped. The key-presence check also accepts a conflicting existing value. LocalizationService.RegisterInPack throws for either input. CreateFleeingBuff allocates its clone and state before that call, so neither reaches the registry entries the fixture collects for cleanup. The registration loop records the throw only in problems and can continue.
- Why it blocks / does not: Private registration can leave Unity objects outside the cleanup report and still certify isolation.
- Requested correction: Distinguish an absent pack from a present pack with an unreadable dictionary. Route the latter through the entry restoration failure. Handle a factory-rejected value before allocation or stop on the exception and account for the partial objects.
- Requested evidence: Use private inputs for a populated fast pack paired with an unreadable current pack, and for a conflicting KMG.TurnUndead.Fleeing.Name. Show the entry stop for the unreadable pack and the cleanup outcome for the collision. Retain the healthy two-pack control.

**R11-F3** · P2 · defect · blocks readiness — The drivers can declare recovery with a rule subscription still open
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:899`; acceptance: TU-36
- Trigger: A released driver or abandon probe retains its rule subscription after disposal throws, while its units, brains and pause flag have recovered.
- Expected: An open subscription on a released probe makes recovery unverified. The held outcome retains the controlled entry as well as the disposal failure.
- Actual: AbandonInterruptRecording passes literal false for subscriptionOpen. If driver.subscription.Dispose() throws, Release retains that handle and reports the exception. With the units gone and brains restored, the recording probe still sets recoveryVerified to true and consumes the distinct marker. AbandonInterrupt likewise checks nested.subscription but omits the enclosing released probe’s own subscription. The disposal error itself is forwarded.
- Why it blocks / does not: The recorded recovery verdict and the decision to consume a failure can contradict the state of a subscription owned by the released probe.
- Requested correction: Use the actual subscription handles of the released probes when computing recovery in both drivers. Preserve the hold across the wait and the existing forwarding of genuine failures.
- Requested evidence: Replay a driver outcome with its expected marker, a throwing trace disposal and a retained handle. Show recoveryVerified false, no consumed entry, both failures in the outer report and refused reuse. Keep the healthy one-frame control.

#### Prior finding assessments

- **R10-F1** — `fix_verified` — Both unit-removal callers now use RequestRemovals. The focused two-target cases confirm that a first-unit deregistration exception still permits both destruction requests, and a failed destruction request retains ownership. The identified failure reaches the slot and prevents reuse.
- **R10-F2** — `fix_verified` — The probe checks each required key in each distinct writable pack. In 024031Z, removing Duration from the private view of CurrentPack stopped the child at entry with zero registrations, unchanged live text, the exact missing-key cleanup failure and refused reuse.
- **R10-F3** — `fix_verified` — The spaces on the blank line were removed. Both the correction diff and the file’s full feature diff passed the whitespace check.
- **R9-F2** — `fix_verified` — Both drivers now count the live units they waited for. The passing survivor replay appends one already-reported survivor to the retained completed-injected case and verifies that both entries reach the outer slot. The healthy native interruption in 024254Z still waited one frame for its pending unit.

#### Evidence assessment

- **Inspected:** The controller mission and amendment hashes, all three owner amendments, the pending findings ledger, repository instructions, validation policy and checkpoint contract.; The 76-file feature diff and the correction delta from 45324e999, including the observer callers, failure ledger, slot lifecycle, focused tests, localization service and private blueprint factories.; The implementation record, both installed-profile contract extracts, native run projections, session definitions, stable identities, classification exceptions and icon consumers.
- **Executed verification:** The controller receipt at 43763b9bc confirms production compilation and 20 passing turn-undead tests with zero failures in 3.2 seconds, including both new observer regressions.; Guarded vanilla run 20261129T024254Z recorded a successful cast, pool 6 to 5, actual Will DC 15, and a failed-save skeleton moving from 2.30 m to 18.81 m over 13.01 game seconds. All 12 top-level probe steps reported restored isolation.; Guarded CotW run 20261129T024031Z recorded 16 required keys in each of two packs, ten healthy-path registration cases, and zero registrations in the missing-key control. It also recorded cleric DCs 16 and 15 for the qualifying prestige and fighter builds, and separate paladin pool debits. All seven top-level probe steps reported restored isolation.; Both run records identify producer bb6ce8a4547bbf502427ae4af650477736d608d9, package 6e2745ddd8636c296559ed01ce5850bfde6230aafc76c9eb696b83ab112b109e, loaded product DLL 7334a024fd9f265aaac78b497611a2de2ca7d5734f35dbaec8ef14afdf8c506b and harness DLL 0d7ac0b16e8cf0819c6ad6a7d40d4902a72c0f26733bc25f508a015d99cabd29. Both report completed transactions, verified registry restoration and unchanged owner saves and installation.; Read-only Git checks confirmed that only evidence and documentation changed between the native producer and H. The round-11 diff passed git diff --check.
- **Source inspection only:** Compared the new registration entry return with the previous ordering of the live identity and extra-route ownership checks.; Traced LocalizationService.RegisterInPack through CreateFleeingBuff, registry insertion and the fixture’s collection of objects for release.; Traced subscription disposal through RecoveryVerified, ConsumeAfterRecovery and the outer cleanup report.
- **Required gaps:** Show that an independent entry failure survives alongside the controlled pre-existing calculator and reaches the outer slot.; Show that the registration probe handles a present unreadable localization pack and a factory-rejected localization value without losing ownership of partial construction.; Show that a released probe retaining its subscription prevents consumption of the controlled entry.
- **Limitations:** The controller withheld the mixed foreground transcript. Native verification relies on the retained structured run projections and their source-record hashes. The reviewer performed read-only inspection.; The two successful native sessions exercised healthy releases and their specified controlled faults. The three findings below identify other paths by source inspection.

#### Summary

- **Delivered behavior:** The private cleric action demonstrates native flight and the intended channel expenditure. The record identifies the installed engine and mod contracts, source-specific costs and DCs, native fear adaptation, classification policy, submenu strategy and both supplied icon destinations.
- **Scope reviewed:** Round 11 of the intermediate native-contract-and-first-turn checkpoint under owner amendment revision 3, including the four pending findings and the code paths directly affected by their corrections.
- **Pending later-phase work:** After intermediate acceptance, perform the owner-authorized evidence-history cleanup at the idle boundary, preserve the producer identities and commit map, and bind final gates and review to the rewritten candidate.; Complete final acceptance for normal acquisition, remaining source and resource cases, resistance and DC modifiers, the installed undead census, turn-based behavior, persistence, overlap and module transitions.; Capture rendered feat, menu, action, hotbar and tooltip behavior for the final handoff.
- **Unresolved questions:** none
- **Remaining owner review:** Judge the two supplied icons in their rendered game contexts and make the final merge or release decision after final review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e`.

Codex CLI `0.170.0`, thread `01a22533-3543-7501-a134-7e59e027095c`, duration 770.5s, response sha256 `4474f3bece02757afd00476fe56dc140e09aa19ecc34adbb5c55a69b331f2ee2`, request `kmg-codex-turn-undead-20261127192607-f909-r11-cf8e88`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "43763b9bc7a9891378c0462b5137aa774d63c88d",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "All four pending findings are fixed. The native evidence establishes the cleric cast, failed Will save, flight and one-use debit. Three failure paths in the revised observers still compromise their cleanup verdicts.\n\n## Continuation for Claude\n\nKeep the correction within the existing Turn Undead probes, focused tests and implementation record. At registration entry, collect the independent read-only checks before deciding which controlled failure can be consumed. Account for localization inputs that the private blueprint factory rejects. In both abandon drivers, use the released probes\u2019 actual subscription state when judging recovery.\n\nExercise the counterexamples in the findings with private inputs and the existing outer slot. Run the required focused gate and the affected guarded steps for changed observers, and record restoration. Preserve the accepted first-cast evidence under its producer identity. The four-source scope, classification decisions, history-cleanup timing and final gameplay and presentation work retain their existing schedule.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at 43763b9bc confirms production compilation and 20 passing turn-undead tests with zero failures in 3.2 seconds, including both new observer regressions.",
      "Guarded vanilla run 20261129T024254Z recorded a successful cast, pool 6 to 5, actual Will DC 15, and a failed-save skeleton moving from 2.30 m to 18.81 m over 13.01 game seconds. All 12 top-level probe steps reported restored isolation.",
      "Guarded CotW run 20261129T024031Z recorded 16 required keys in each of two packs, ten healthy-path registration cases, and zero registrations in the missing-key control. It also recorded cleric DCs 16 and 15 for the qualifying prestige and fighter builds, and separate paladin pool debits. All seven top-level probe steps reported restored isolation.",
      "Both run records identify producer bb6ce8a4547bbf502427ae4af650477736d608d9, package 6e2745ddd8636c296559ed01ce5850bfde6230aafc76c9eb696b83ab112b109e, loaded product DLL 7334a024fd9f265aaac78b497611a2de2ca7d5734f35dbaec8ef14afdf8c506b and harness DLL 0d7ac0b16e8cf0819c6ad6a7d40d4902a72c0f26733bc25f508a015d99cabd29. Both report completed transactions, verified registry restoration and unchanged owner saves and installation.",
      "Read-only Git checks confirmed that only evidence and documentation changed between the native producer and H. The round-11 diff passed git diff --check."
    ],
    "inspected": [
      "The controller mission and amendment hashes, all three owner amendments, the pending findings ledger, repository instructions, validation policy and checkpoint contract.",
      "The 76-file feature diff and the correction delta from 45324e999, including the observer callers, failure ledger, slot lifecycle, focused tests, localization service and private blueprint factories.",
      "The implementation record, both installed-profile contract extracts, native run projections, session definitions, stable identities, classification exceptions and icon consumers."
    ],
    "limitations": [
      "The controller withheld the mixed foreground transcript. Native verification relies on the retained structured run projections and their source-record hashes. The reviewer performed read-only inspection.",
      "The two successful native sessions exercised healthy releases and their specified controlled faults. The three findings below identify other paths by source inspection."
    ],
    "required_gaps": [
      "Show that an independent entry failure survives alongside the controlled pre-existing calculator and reaches the outer slot.",
      "Show that the registration probe handles a present unreadable localization pack and a factory-rejected localization value without losing ownership of partial construction.",
      "Show that a released probe retaining its subscription prevents consumption of the controlled entry."
    ],
    "source_inspection_only": [
      "Compared the new registration entry return with the previous ordering of the live identity and extra-route ownership checks.",
      "Traced LocalizationService.RegisterInPack through CreateFleeingBuff, registry insertion and the fixture\u2019s collection of objects for release.",
      "Traced subscription disposal through RecoveryVerified, ConsumeAfterRecovery and the outer cleanup report."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The calculator sets stoppedOnCleanupFailure at line 1113. The new return at line 1145 skips the live identity check and the extra-route ownership check at lines 1170 and 1178. Previously both ran before the entry stop. The wrapper can destroy its controlled calculator, consume the only reported observation and start the next case while the unrelated object remains.",
      "blocking_rationale": "A controlled fault can hide independent contamination and allow reuse of the disposable process.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The child reports both entry failures before any mutation. The independent object reaches the outer cleanup report and prevents reuse.",
      "id": "R11-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1145
      },
      "priority": "P2",
      "requested_correction": "Complete the independent read-only entry checks before the common stop before the first plan call. Keep the actual text snapshot available for comparisons when a control supplies an incomplete view of it.",
      "requested_evidence": "Combine the controlled pre-existing calculator with one independently unowned extra-route object in the existing entry check. Show zero plan calls, the independent object in the outer CleanupReport, and refused reuse.",
      "title": "The new entry return hides independent contamination",
      "trigger": "The pre-existing-calculator control starts with both its deliberate calculator and an extra-route object outside the live child\u2019s ownership."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "TurnTextPacks silently skips a present pack whose Strings is null. A populated fast pack now lets that input pass entry, whereas the previous current-pack check stopped. The key-presence check also accepts a conflicting existing value. LocalizationService.RegisterInPack throws for either input. CreateFleeingBuff allocates its clone and state before that call, so neither reaches the registry entries the fixture collects for cleanup. The registration loop records the throw only in problems and can continue.",
      "blocking_rationale": "Private registration can leave Unity objects outside the cleanup report and still certify isolation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A present unreadable pack stops the probe at entry. A localization collision either stops construction up front or leaves every partially created object accounted for.",
      "id": "R11-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1881
      },
      "priority": "P2",
      "requested_correction": "Distinguish an absent pack from a present pack with an unreadable dictionary. Route the latter through the entry restoration failure. Handle a factory-rejected value before allocation or stop on the exception and account for the partial objects.",
      "requested_evidence": "Use private inputs for a populated fast pack paired with an unreadable current pack, and for a conflicting KMG.TurnUndead.Fleeing.Name. Show the entry stop for the unreadable pack and the cleanup outcome for the collision. Retain the healthy two-pack control.",
      "title": "The entry check admits localization inputs that can strand private objects",
      "trigger": "CurrentPack exists with no string dictionary while CurrentPackFast is populated, or a required key contains a value that private registration rejects."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "AbandonInterruptRecording passes literal false for subscriptionOpen. If driver.subscription.Dispose() throws, Release retains that handle and reports the exception. With the units gone and brains restored, the recording probe still sets recoveryVerified to true and consumes the distinct marker. AbandonInterrupt likewise checks nested.subscription but omits the enclosing released probe\u2019s own subscription. The disposal error itself is forwarded.",
      "blocking_rationale": "The recorded recovery verdict and the decision to consume a failure can contradict the state of a subscription owned by the released probe.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An open subscription on a released probe makes recovery unverified. The held outcome retains the controlled entry as well as the disposal failure.",
      "id": "R11-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 899
      },
      "priority": "P2",
      "requested_correction": "Use the actual subscription handles of the released probes when computing recovery in both drivers. Preserve the hold across the wait and the existing forwarding of genuine failures.",
      "requested_evidence": "Replay a driver outcome with its expected marker, a throwing trace disposal and a retained handle. Show recoveryVerified false, no consumed entry, both failures in the outer report and refused reuse. Keep the healthy one-frame control.",
      "title": "The drivers can declare recovery with a rule subscription still open",
      "trigger": "A released driver or abandon probe retains its rule subscription after disposal throws, while its units, brains and pause flag have recovered."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R10-F1",
      "rationale": "Both unit-removal callers now use RequestRemovals. The focused two-target cases confirm that a first-unit deregistration exception still permits both destruction requests, and a failed destruction request retains ownership. The identified failure reaches the slot and prevents reuse."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R10-F2",
      "rationale": "The probe checks each required key in each distinct writable pack. In 024031Z, removing Duration from the private view of CurrentPack stopped the child at entry with zero registrations, unchanged live text, the exact missing-key cleanup failure and refused reuse."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R10-F3",
      "rationale": "The spaces on the blank line were removed. Both the correction diff and the file\u2019s full feature diff passed the whitespace check."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F2",
      "rationale": "Both drivers now count the live units they waited for. The passing survivor replay appends one already-reported survivor to the retained completed-injected case and verifies that both entries reach the outer slot. The healthy native interruption in 024254Z still waited one frame for its pending unit."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r11-cf8e88",
  "round": 11,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private cleric action demonstrates native flight and the intended channel expenditure. The record identifies the installed engine and mod contracts, source-specific costs and DCs, native fear adaptation, classification policy, submenu strategy and both supplied icon destinations.",
    "pending_later_phase_work": [
      "After intermediate acceptance, perform the owner-authorized evidence-history cleanup at the idle boundary, preserve the producer identities and commit map, and bind final gates and review to the rewritten candidate.",
      "Complete final acceptance for normal acquisition, remaining source and resource cases, resistance and DC modifiers, the installed undead census, turn-based behavior, persistence, overlap and module transitions.",
      "Capture rendered feat, menu, action, hotbar and tooltip behavior for the final handoff."
    ],
    "remaining_owner_review": [
      "Judge the two supplied icons in their rendered game contexts and make the final merge or release decision after final review."
    ],
    "scope_reviewed": "Round 11 of the intermediate native-contract-and-first-turn checkpoint under owner amendment revision 3, including the four pending findings and the code paths directly affected by their corrections.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
