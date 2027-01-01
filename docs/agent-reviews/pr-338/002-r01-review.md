<!-- agent-review:v1 enrollment=kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde key=r01-review part=1/1 sha256=de2a1110ffd656ea0900fbd1eb2f0c5d015517a3cc846adcf2fdeef0bb6127a7 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `9ce4415785`

**Decision:** `changes_required` — The shared registration check now detects the intended missing-key fault, but the new injection order can bypass cleanup reporting when the live pack becomes unreadable. The native evidence also needs a verifiable connection to the changed harness source, and the handoff miscounts the catalog edits.

Continuation for Claude
Preserve the single ordinary pre-registration check while ensuring an absent or unreadable CurrentPack reaches the restoration ledger before any private copy is attempted. Demonstrate the late unreadable-input refusal and retain the healthy and missing-key controls. Bind the corrected harness and deliberately broken variant to their recorded DLL hashes and native observations. Correct the catalog change summary and distinguish the additional failures recorded by the deliberately broken run. Keep the correction within the diagnostic, its evidence and documentation. Preserve the artwork, GUIDs, product behavior and existing runtime protections. Run the required focused gate and the affected guarded session for the changed observer. No broad qualification or unrelated provider repair is requested.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — Late private-copy preparation can bypass the restoration ledger
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1810`; acceptance: S12-C
- Basis: `regression` — file:tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs; origin: first_review (The changed call order introduces this failure path in the initial candidate.)
- Consequence: The test fails, but its cleanup result can incorrectly certify restoration and permit slot reuse despite a genuine late localization failure.
- Evidence: TurnUndeadCotwProbes.cs lines 1803–1816 and 2802–2845, TurnUndeadProbes.cs lines 251–256 and 452–461, and ProbeLifecycle.cs lines 167–176 and 246–248 establish the path. The original ordering recorded the failure before attempting injection. The implementation record at lines 427–450 documents the existing late unreadable-pack guarantee.
- Trigger: CurrentPack disappears or its Strings dictionary becomes unreadable during the frame yield between healthy and duplicateFx in lateMissingDuration.
- Expected: A genuine missing or unreadable live pack reaches the ordinary guard and restoration ledger, prevents registration and refuses slot reuse without being consumed as the planned Duration fault.
- Actual: The injection now calls Single and constructs a dictionary before the shared check. LiveTurnTextInputs omits an absent pack and returns a null value for an unreadable dictionary. Either condition throws. The iterator catches that exception as a test problem and skips the localization observation and subsequent live-state check. With otherwise successful cleanup, the slot reports restored isolation and accepts another Begin.
- Why it blocks / does not: The affected observer must preserve genuine restoration failures while testing its synthetic fault. An incorrect isolation verdict weakens an existing guard on the exact path being repaired.
- Requested correction: Only prepare the private Duration removal when the reread CurrentPack is available and readable. Preserve genuine baseline failures for the single common pre-invocation check and its normal cleanup reporting.
- Requested evidence: Exercise a private reread with an absent or unreadable CurrentPack after the healthy first registration. Show no second invocation, the actual pack failure forwarded through cleanup, no consumption as the synthetic Duration fault and refused slot reuse. Retain the successful ordinary missing-key control.

**R1-F2** · P2 · evidence_gap · blocks readiness — Native results lack a verifiable link to the changed harness source
- Location: `evidence/known-issues/s12-c-registration-control.json:27`; acceptance: S12-C
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The initial evidence packet omits the source-to-binary association for the changed harness.)
- Consequence: The native results cannot be independently attributed to the changed executable diagnostic and its claimed single-guard mutation. This is the distinguishing evidence required for the test-only repair.
- Evidence: The evidence projection at lines 5–31 and 804–830 supplies package and DLL identities without harness source provenance. The old observation at docs/evidence/turn-undead/native-runs.json line 98458 matches the candidate projection at line 752. The controller transcript supplies only the focused gate receipt.
- Trigger: A reviewer attempts to establish that the passing session exercised the newly shared call site and that the failing session removed precisely that call.
- Expected: The passing harness binary is traceable to the reviewed observer source, and the failing binary is traceable to the same source with the ordinary check deliberately removed.
- Actual: Both records identify bfa1090a6 as the product producer and give different harness DLL hashes. Neither identifies the harness source revision or tree used for compilation. The focused gate does not compile TurnUndeadCotwProbes.cs. The positive lateMissingDuration observation is also identical to the retained pre-repair observation, so that row alone cannot distinguish the repaired call site from the old direct-validator control.
- Why it blocks / does not: The mission requires matching source, harness and artifact identities. The changed executable is the standalone observer, while the recorded product producer legitimately remains the unchanged v0.0.222 base.
- Requested correction: Record the harness source identity and build-to-loaded-DLL association for each run, including the exact deliberate mutation. Keep the unchanged product producer separate. Use retained build evidence where available and preserve the original verdicts.
- Requested evidence: Provide a source revision or tree and matching harness DLL digest for the corrected run, plus a reproducible source delta and matching digest for the broken run. Associate them with the guarded session identifiers and observations. Rerun the affected route after the observer correction in R1-F1.

**R1-F3** · P3 · required_gap · blocks readiness — The handoff counts 19 metadata edits as 19 renamed actions
- Location: `docs/KNOWN-ISSUE-S12-C-HANDOFF.md:12`; acceptance: S12-C
- Basis: `requirement` — mission,exit:2; origin: first_review (The initial handoff mischaracterizes the reviewed catalog diff.)
- Consequence: The owner receives an inaccurate inventory of the metadata repair and cannot reconcile the claimed number of renamed actions with the nine actual consumers.
- Evidence: The catalog diff at the turn-undead-action concept and the nine BlueprintAbility consumers has exactly 19 changed fields distributed across these three properties. The developer summary repeats the incorrect name count.
- Trigger: The owner uses the handoff to audit which catalog entries changed.
- Expected: The handoff accurately distinguishes the renamed catalog consumers from the explanatory metadata corrections and preserves the distinction from in-game text or artwork changes.
- Actual: The handoff says 19 names changed and describes the catalog work as names only. The diff contains nine name changes, nine consumer reason changes and one concept sharingReason change.
- Why it blocks / does not: A reliable account of the catalog corrections is an explicit deliverable of this evidence-reconciliation mission.
- Requested correction: Correct the scope and cause table to report nine renamed action/menu consumers, nine revised reasons and one revised sharing description. Keep the unchanged artwork, GUIDs and game text explicit.
- Requested evidence: Reconcile the revised handoff and checkpoint summary against the catalog field-level diff. No additional native or visual run is needed for this documentation correction.

#### Evidence assessment

- **Inspected:** Mission, developer report, transcript guide, empty prior ledger, applicable repository instructions, focused gate receipt and log.; All seven changed files, including the complete native evidence projection and new loader-compat session.; Historical Turn Undead registration reviews, the merged PR #256 UI cleanup, the source catalog, presentation and payment text construction, localization registration, icon assignment and validation code.; Loader harness compilation, session admission and restoration, probe dispatch, child slots, exception handling, cleanup ledger and controlled-fault verdicts.; Relevant intersections with the seven draft heads identified in the handoff.
- **Executed verification:** Verified the detached HEAD, merge base, mission SHA-256, full 2,063-line feature diff and clean git diff --check result.; Verified the controller receipt and matching log SHA-256 for the focused gate on 9ce44157850b0b24c05b059b64d84ed2e06f5971. Production compilation succeeded. The 91.2-second gate selected 3,554 tests, with 3,553 passes, one inapplicable symbolic-link check and zero failures. All 26 turn-undead tests passed.; Parsed both committed DATA native projections. The corrected-control record reports one registration, the missing Duration observation, refused reuse and verified recovery. The deliberately broken record reports 24 registrations, no missing-key cleanup observation and a failed control. Both report unchanged owner installation and 95 saves, matching registry hashes and completed transactions.; Compared all 14 neighboring registration controls across the two records. Their results agree after normalizing Unity instance IDs.; Checked the two Turn Undead production masters, exports and runtime PNGs against their manifest SHA-256 values. Verified nine action consumers and one separate feat binding against the blueprint ledger and compiled mapping.
- **Source inspection only:** The ordinary registration loop now selects the private input before its sole ObserveRegistrationText call. The invocation counter increments inside the factory delegate, and the wrapper requires a healthy first registration, one invocation, an unchanged missing private key and the exact cleanup failure.; The new private-copy operation precedes validation of the reread pack. A missing CurrentPack or null Strings dictionary throws before ObserveRestorationFailure can record the live failure.; The current presentation builder assigns the plain Turn Undead title and ordinarily identifies the payment pool in the description. The diff changes nine name fields, nine reason fields and one sharingReason field.
- **Required gaps:** Preserve the restoration-ledger failure and slot refusal when CurrentPack becomes absent or unreadable before the late injection.; Connect the recorded native harness binaries to the corrected source and the specific guard-removal variant.; Correct the handoff's account of the catalog changes.
- **Limitations:** The read-only review did not build, launch Kingmaker, access the network or inspect private laboratory files. The native observations are committed projections from DATA.; The foreground developer transcript was withheld. The controller receipt proves the focused gate, but does not establish the source used to build either native harness DLL or independently confirm execution of validate_icon_catalog.py.; The deliberately broken run contains nine additional independent assertions concerning payment, progression and localization cases. Its missing-key failure is separately observable. Those other assertions do not establish new product defects within S12-C.; The open-PR inventory at the two reported check times could not be independently queried.

#### Summary

- **Delivered behavior:** The diagnostic selects a private CurrentPack copy with KMG.TurnUndead.Duration removed and routes it through the ordinary pre-registration check. The supplied DATA records show the intended one-registration stop and a separately failed guard-removal control. The nine catalog action titles match the current presentation builder. Product code, artwork, blueprint GUIDs and runtime text are unchanged.
- **Scope reviewed:** Complete S12-C diff and evidence. Adjacent paths inspected include the registration iterator and factory delegate, per-pack localization reader and writer, private collision controls, healthy registration and rollback, nested probe cleanup and slot reuse, loader session admission and restoration, Turn Undead source and payment presentation, compiled icon bindings, blueprint identities, asset manifests and historical UI and registration records.
- **Pending later-phase work:** none
- **Unresolved questions:** The nine additional independent assertions in the deliberately unguarded run remain unattributed. Their presence does not invalidate the separately recorded missing-key failure or authorize unrelated gameplay changes.
- **Remaining owner review:** Howie decides acceptance of the corrected draft. Merge and release remain separately authorized.; Existing owner aesthetic approval remains separate from this metadata-only change.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2ce46-c5fc-70e3-aa83-914963435c7c`, duration 452.9s, response sha256 `4221e042325819f01d509ddb5c89ed9eb37c97b2eaf9c229a9ded8a98739d87d`, request `kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r01-6f0c58`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9ce44157850b0b24c05b059b64d84ed2e06f5971",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The shared registration check now detects the intended missing-key fault, but the new injection order can bypass cleanup reporting when the live pack becomes unreadable. The native evidence also needs a verifiable connection to the changed harness source, and the handoff miscounts the catalog edits.\n\nContinuation for Claude\nPreserve the single ordinary pre-registration check while ensuring an absent or unreadable CurrentPack reaches the restoration ledger before any private copy is attempted. Demonstrate the late unreadable-input refusal and retain the healthy and missing-key controls. Bind the corrected harness and deliberately broken variant to their recorded DLL hashes and native observations. Correct the catalog change summary and distinguish the additional failures recorded by the deliberately broken run. Keep the correction within the diagnostic, its evidence and documentation. Preserve the artwork, GUIDs, product behavior and existing runtime protections. Run the required focused gate and the affected guarded session for the changed observer. No broad qualification or unrelated provider repair is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD, merge base, mission SHA-256, full 2,063-line feature diff and clean git diff --check result.",
      "Verified the controller receipt and matching log SHA-256 for the focused gate on 9ce44157850b0b24c05b059b64d84ed2e06f5971. Production compilation succeeded. The 91.2-second gate selected 3,554 tests, with 3,553 passes, one inapplicable symbolic-link check and zero failures. All 26 turn-undead tests passed.",
      "Parsed both committed DATA native projections. The corrected-control record reports one registration, the missing Duration observation, refused reuse and verified recovery. The deliberately broken record reports 24 registrations, no missing-key cleanup observation and a failed control. Both report unchanged owner installation and 95 saves, matching registry hashes and completed transactions.",
      "Compared all 14 neighboring registration controls across the two records. Their results agree after normalizing Unity instance IDs.",
      "Checked the two Turn Undead production masters, exports and runtime PNGs against their manifest SHA-256 values. Verified nine action consumers and one separate feat binding against the blueprint ledger and compiled mapping."
    ],
    "inspected": [
      "Mission, developer report, transcript guide, empty prior ledger, applicable repository instructions, focused gate receipt and log.",
      "All seven changed files, including the complete native evidence projection and new loader-compat session.",
      "Historical Turn Undead registration reviews, the merged PR #256 UI cleanup, the source catalog, presentation and payment text construction, localization registration, icon assignment and validation code.",
      "Loader harness compilation, session admission and restoration, probe dispatch, child slots, exception handling, cleanup ledger and controlled-fault verdicts.",
      "Relevant intersections with the seven draft heads identified in the handoff."
    ],
    "limitations": [
      "The read-only review did not build, launch Kingmaker, access the network or inspect private laboratory files. The native observations are committed projections from DATA.",
      "The foreground developer transcript was withheld. The controller receipt proves the focused gate, but does not establish the source used to build either native harness DLL or independently confirm execution of validate_icon_catalog.py.",
      "The deliberately broken run contains nine additional independent assertions concerning payment, progression and localization cases. Its missing-key failure is separately observable. Those other assertions do not establish new product defects within S12-C.",
      "The open-PR inventory at the two reported check times could not be independently queried."
    ],
    "required_gaps": [
      "Preserve the restoration-ledger failure and slot refusal when CurrentPack becomes absent or unreadable before the late injection.",
      "Connect the recorded native harness binaries to the corrected source and the specific guard-removal variant.",
      "Correct the handoff's account of the catalog changes."
    ],
    "source_inspection_only": [
      "The ordinary registration loop now selects the private input before its sole ObserveRegistrationText call. The invocation counter increments inside the factory delegate, and the wrapper requires a healthy first registration, one invocation, an unchanged missing private key and the exact cleanup failure.",
      "The new private-copy operation precedes validation of the reread pack. A missing CurrentPack or null Strings dictionary throws before ObserveRestorationFailure can record the live failure.",
      "The current presentation builder assigns the plain Turn Undead title and ordinarily identifies the payment pool in the description. The diff changes nine name fields, nine reason fields and one sharingReason field."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S12-C"
      ],
      "actual": "The injection now calls Single and constructs a dictionary before the shared check. LiveTurnTextInputs omits an absent pack and returns a null value for an unreadable dictionary. Either condition throws. The iterator catches that exception as a test problem and skips the localization observation and subsequent live-state check. With otherwise successful cleanup, the slot reports restored isolation and accepts another Begin.",
      "basis": {
        "consequence": "The test fails, but its cleanup result can incorrectly certify restoration and permit slot reuse despite a genuine late localization failure.",
        "evidence": "TurnUndeadCotwProbes.cs lines 1803\u20131816 and 2802\u20132845, TurnUndeadProbes.cs lines 251\u2013256 and 452\u2013461, and ProbeLifecycle.cs lines 167\u2013176 and 246\u2013248 establish the path. The original ordering recorded the failure before attempting injection. The implementation record at lines 427\u2013450 documents the existing late unreadable-pack guarantee.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The changed call order introduces this failure path in the initial candidate.",
        "reference": "file:tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "related_to": []
      },
      "blocking_rationale": "The affected observer must preserve genuine restoration failures while testing its synthetic fault. An incorrect isolation verdict weakens an existing guard on the exact path being repaired.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A genuine missing or unreadable live pack reaches the ordinary guard and restoration ledger, prevents registration and refuses slot reuse without being consumed as the planned Duration fault.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1810
      },
      "priority": "P2",
      "requested_correction": "Only prepare the private Duration removal when the reread CurrentPack is available and readable. Preserve genuine baseline failures for the single common pre-invocation check and its normal cleanup reporting.",
      "requested_evidence": "Exercise a private reread with an absent or unreadable CurrentPack after the healthy first registration. Show no second invocation, the actual pack failure forwarded through cleanup, no consumption as the synthetic Duration fault and refused slot reuse. Retain the successful ordinary missing-key control.",
      "title": "Late private-copy preparation can bypass the restoration ledger",
      "trigger": "CurrentPack disappears or its Strings dictionary becomes unreadable during the frame yield between healthy and duplicateFx in lateMissingDuration."
    },
    {
      "acceptance_ids": [
        "S12-C"
      ],
      "actual": "Both records identify bfa1090a6 as the product producer and give different harness DLL hashes. Neither identifies the harness source revision or tree used for compilation. The focused gate does not compile TurnUndeadCotwProbes.cs. The positive lateMissingDuration observation is also identical to the retained pre-repair observation, so that row alone cannot distinguish the repaired call site from the old direct-validator control.",
      "basis": {
        "consequence": "The native results cannot be independently attributed to the changed executable diagnostic and its claimed single-guard mutation. This is the distinguishing evidence required for the test-only repair.",
        "evidence": "The evidence projection at lines 5\u201331 and 804\u2013830 supplies package and DLL identities without harness source provenance. The old observation at docs/evidence/turn-undead/native-runs.json line 98458 matches the candidate projection at line 752. The controller transcript supplies only the focused gate receipt.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial evidence packet omits the source-to-binary association for the changed harness.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission requires matching source, harness and artifact identities. The changed executable is the standalone observer, while the recorded product producer legitimately remains the unchanged v0.0.222 base.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The passing harness binary is traceable to the reviewed observer source, and the failing binary is traceable to the same source with the ordinary check deliberately removed.",
      "id": "R1-F2",
      "location": {
        "file": "evidence/known-issues/s12-c-registration-control.json",
        "line": 27
      },
      "priority": "P2",
      "requested_correction": "Record the harness source identity and build-to-loaded-DLL association for each run, including the exact deliberate mutation. Keep the unchanged product producer separate. Use retained build evidence where available and preserve the original verdicts.",
      "requested_evidence": "Provide a source revision or tree and matching harness DLL digest for the corrected run, plus a reproducible source delta and matching digest for the broken run. Associate them with the guarded session identifiers and observations. Rerun the affected route after the observer correction in R1-F1.",
      "title": "Native results lack a verifiable link to the changed harness source",
      "trigger": "A reviewer attempts to establish that the passing session exercised the newly shared call site and that the failing session removed precisely that call."
    },
    {
      "acceptance_ids": [
        "S12-C"
      ],
      "actual": "The handoff says 19 names changed and describes the catalog work as names only. The diff contains nine name changes, nine consumer reason changes and one concept sharingReason change.",
      "basis": {
        "consequence": "The owner receives an inaccurate inventory of the metadata repair and cannot reconcile the claimed number of renamed actions with the nine actual consumers.",
        "evidence": "The catalog diff at the turn-undead-action concept and the nine BlueprintAbility consumers has exactly 19 changed fields distributed across these three properties. The developer summary repeats the incorrect name count.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The initial handoff mischaracterizes the reviewed catalog diff.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "A reliable account of the catalog corrections is an explicit deliverable of this evidence-reconciliation mission.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff accurately distinguishes the renamed catalog consumers from the explanatory metadata corrections and preserves the distinction from in-game text or artwork changes.",
      "id": "R1-F3",
      "location": {
        "file": "docs/KNOWN-ISSUE-S12-C-HANDOFF.md",
        "line": 12
      },
      "priority": "P3",
      "requested_correction": "Correct the scope and cause table to report nine renamed action/menu consumers, nine revised reasons and one revised sharing description. Keep the unchanged artwork, GUIDs and game text explicit.",
      "requested_evidence": "Reconcile the revised handoff and checkpoint summary against the catalog field-level diff. No additional native or visual run is needed for this documentation correction.",
      "title": "The handoff counts 19 metadata edits as 19 renamed actions",
      "trigger": "The owner uses the handoff to audit which catalog entries changed."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r01-6f0c58",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The diagnostic selects a private CurrentPack copy with KMG.TurnUndead.Duration removed and routes it through the ordinary pre-registration check. The supplied DATA records show the intended one-registration stop and a separately failed guard-removal control. The nine catalog action titles match the current presentation builder. Product code, artwork, blueprint GUIDs and runtime text are unchanged.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie decides acceptance of the corrected draft. Merge and release remain separately authorized.",
      "Existing owner aesthetic approval remains separate from this metadata-only change."
    ],
    "scope_reviewed": "Complete S12-C diff and evidence. Adjacent paths inspected include the registration iterator and factory delegate, per-pack localization reader and writer, private collision controls, healthy registration and rollback, nested probe cleanup and slot reuse, loader session admission and restoration, Turn Undead source and payment presentation, compiled icon bindings, blueprint identities, asset manifests and historical UI and registration records.",
    "unresolved_questions": [
      "The nine additional independent assertions in the deliberately unguarded run remain unattributed. Their presence does not invalidate the separately recorded missing-key failure or authorize unrelated gameplay changes."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
