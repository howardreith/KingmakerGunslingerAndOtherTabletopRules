<!-- agent-review:v1 enrollment=kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 key=r02-review part=1/1 sha256=61085090a3913dce6ccc1a609ec43a76c5e7548e5a0fcd3a93464b8cc031c371 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `27d0d43791`

**Decision:** `changes_required` — Four prior findings are verified fixed. R1-F1 remains open because the session can continue after its own comparison establishes that cleanup failed. The revised handoff also credits two launches with a delayed observation they did not perform.

Continuation for Claude
Keep the runner-owned steps and the verified restoration fixes. Make observed residue or an unreadable restoration check prevent further probes and produce an unrestored isolation verdict. Demonstrate that behavior with a controlled discrepancy that does not itself throw during release, alongside the clean sequence and existing release-failure controls. Correct the handoff to distinguish immediate observations from delayed ones. Repeat the affected guarded native route after observer or fixture changes, preserve restoration evidence and run the required focused gate on the committed candidate. Keep the repair within S08-A, leaving gameplay, the launcher, unrelated PRs and release work untouched.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — The runner can still advance after the comparison finds leftover state
- Location: `tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:106`; acceptance: S08-A
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,guarantee:untruthful_evidence,evidence:source:tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:118-154,evidence:source:tools/LoaderCompatHarness/HarnessRunner.cs:193-226; origin: new_evidence (The replacement runner-owned comparison and the runner source cited in this round establish that the observed-residue branch of R1-F1 still permits continuation. Direct ownership and throwing-release handling have been repaired.)
- Consequence: A silently retained unit, subscription, wall or setting can affect later probes while the launch still reports restored isolation. A queued disposed witness can also obstruct subsequent entity creation.
- Evidence: DeadeyeCleanupProbe.cs lines 101-115 ignore the comparison results, lines 120-147 record residue in findings, and lines 154-161 propagate comparison failures only for the special release-failure launches. The session enables continuation at lines 57, 83 and 109. HarnessRunner.cs lines 218-234 and ProbeLifecycle.cs lines 390-402 advance after an ordinary failure with restored isolation. DualPistolProjectileProbe.cs lines 203-212 show a concrete nonthrowing queue-withdrawal failure path.
- Trigger: Removal returns without fully withdrawing a witness, or the next comparison detects another leftover resource or cannot read its registrations.
- Expected: A subsequent probe may start only after a successful restoration comparison. Observed residue or inability to establish restoration must produce an unrestored isolation verdict and stop the launch.
- Actual: DeadeyeCleanupAfter ignores both boolean results from JudgeDeadeyeCleanup. Detected leftovers become ordinary test findings. An unreadable registration likewise becomes a test failure. Neither reaches CleanupReport.Failures for the comparison step, and the session explicitly enables continueOnFailure after setup, mid-step and timeout. The runner can therefore record restored isolation and start the next fault or ordinary case despite the failed comparison. The overall run will eventually fail, but subsequent observations can already be contaminated.
- Why it blocks / does not: R1-F1 explicitly requires stopping after established residue. The successful release-failure controls exercise a different path and cannot establish that this obligation is met.
- Requested correction: Carry restoration discrepancies and unreadable restoration observations into the cleanup result, and prevent continuation when the comparison fails. Preserve the distinction between ordinary test assertions and failed isolation. Keep the change local to the Deadeye control and its session.
- Requested evidence: Exercise a controlled discrepancy with a nonthrowing release. Show the named residue or unreadable registration, isolationRestored=false and no subsequent probe. Retain a passing clean sequence, the existing throwing-release controls and verified outer restoration.

**R2-F1** · P2 · defect · blocks readiness — The handoff overstates the observation window for failed releases
- Location: `docs/KNOWN-ISSUE-S08-A-HANDOFF.md:38`; acceptance: S08-A
- Basis: `regression` — file:docs/KNOWN-ISSUE-S08-A-HANDOFF.md; origin: repair_regression (The repair introduced the two negative launches and the new table combining their immediate checks with the twice-sampled ordinary sequence. The separate historical attribution issue in R1-F5 is fixed.)
- Consequence: Readers can mistake the immediate check for evidence that the game also remained clean after another second of live processing.
- Evidence: The table at lines 38-45 applies the same timing header to all rows. DeadeyeCleanupProbe.cs lines 154-161 perform one comparison for a failed release. The committed extract contains only afterFailedRelease at lines 2504 and 2874 for those launches, whose recorded step lists end at the fault.
- Trigger: A reader uses the handoff table to determine whether a delayed cleanup check occurred in either failed-release launch.
- Expected: The handoff must distinguish the four twice-sampled cases from the two failed-release controls that stop immediately.
- Actual: The handoff's third column describes observations both immediately and one second later for all six rows. The two failed-release launches each have only an afterFailedRelease observation during termination. Their next steps correctly never ran.
- Why it blocks / does not: The final checkpoint requires accurate reporting of executed validation and its limits. The table currently claims a delayed observation absent from the evidence.
- Requested correction: Qualify the observation timing by row or separate the failed-release controls from the twice-sampled cases. Preserve their immediate cleanup and stop verdicts.
- Requested evidence: Check the revised wording against the existing two failed-release extracts. No additional native run is needed for this documentation correction.

**R2-F2** · P3 · optional_polish · non-blocking — The scope note misidentifies excluded PR #303
- Location: `docs/KNOWN-ISSUE-S08-A-HANDOFF.md:10`; acceptance: S08-A
- Basis: `follow_up` — handoff ownership description; origin: repair_regression (The revised scope section introduced the incorrect description while retaining the correct excluded head.)
- Consequence: The incorrect label makes the ownership boundary harder to follow. The recorded PR number and head are correct, and the candidate leaves its implementation alone.
- Evidence: The enrolled mission's exclusion table and planning/firearm-spellstrike/STATUS.md at 664ef57df identify the Spellstrike investigation.
- Trigger: A maintainer consults the handoff to identify ownership of overlapping firearm work.
- Expected: The ownership note should identify the excluded behavior accurately.
- Actual: The handoff describes excluded PR #303 as Arcanist archetypes. Its recorded head and the mission identify Eldritch Archer Ranged Spellstrike and firearm diagnostics.
- Why it blocks / does not: The exclusion was respected and the correct head is recorded.
- Requested correction: Replace the Arcanist label with the Eldritch Archer Ranged Spellstrike investigation or omit the incorrect parenthetical.
- Requested evidence: Compare the scope note with the mission's #303 exclusion and recorded head.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — Removing the nested slot fixes child abandonment. The runner also stops on both injected release exceptions. However, the new comparison steps still permit subsequent probes after they establish residue, leaving the isolation obligation incomplete.
- **R1-F2** — `fix_verified` — The range probe registers independent owned releases before changing mode or silencing creatures. The control's earlier unprotected mode override is gone. Both DATA negative launches retain the injected release failure, restore the other observed resources and stop. The body-error launch preserves the original exception first.
- **R1-F3** — `fix_verified` — The armed-range step now stalls under the runner's own 45-second deadline. The DATA record identifies the timed-out step, live witnesses, silenced units, command watcher, sight segment and turn-based fight. Immediate and delayed comparisons are clean, and the subsequent ordinary case records blocked and restored sight.
- **R1-F4** — `fix_verified` — The reader now checks the creation queue, unit registry, scene entities and cross-scene state by identity. The negative control names a queue-only witness. Both setup witnesses are recorded in the queue at interruption and absent immediately and one second after cleanup. The remaining failure to stop on detected residue is covered by R1-F1.
- **R1-F5** — `fix_verified` — Both historical records now distinguish successful range measurements from the unverified removal of ReachSecond. The three referenced harness revisions confirm that only the primary actor and target received explicit witness removal. The records correctly credit the earlier iterator repair and distinguish the original direct termination from the runner timeout.

#### Evidence assessment

- **Inspected:** The enrolled mission, applicable repository instructions, correction diff from 0c7f7e619, prior findings, developer report, gate receipt and log, and committed native observations.; Runner step termination and continuation, probe ownership and cleanup reporting, armed-range setup and scoped releases, witness removal and registration readers, and the session's expected-failure checks.; Historical range harness revisions 1c328a8e2, 8eeb4cf77 and 2d0483e39, plus the locally available scope of the intersecting draft heads.
- **Executed verification:** The controller receipt for 27d0d437911dc637dad824343175076bfc248924 confirms the focused gate with filter '.', production compilation and 3,627 completed tests with zero failures in 175.8 seconds. One symbolic-link check was inapplicable. The log SHA-256 matches the receipt.; The committed DATA extract for 20270101T131805Z records three successful session verdicts with launch durations of 187, 93 and 92 seconds. The first launch completed nine steps, including the runner's 45-second timeout and a subsequent ordinary blocked-sight case. Both negative launches recorded failed harness verdicts, failed isolation and no next-step.; The DATA extract records successful outer transaction completion, unchanged installation and 95 owner saves, with matching before and after registry hashes. The earlier DATA failures and the old laptop's failed first-control run remain recorded.; Read-only checks confirmed the mission digest, the candidate HEAD, a clean feature-diff whitespace check and identical harness source trees and session files between the native producer 1c4a0f3a3 and the candidate. Only the handoff and evidence changed afterward.
- **Source inspection only:** The remaining continuation defect follows from the comparison's ordinary findings, the session's continueOnFailure flags and ProbeSlot.Decide. The submitted native negative controls exercise throwing releases, without exercising this discrepancy path.; The full ordinary armed-range route and other consumers of the shared generic unit teardown were inspected in source. The submitted native control exercises a narrower ordinary case.
- **Required gaps:** Demonstrate that a failed or unreadable comparison stops the launch with unrestored isolation even when the underlying release returned normally.; Correct the handoff's observation timing for the two failed-release launches.
- **Limitations:** The foreground developer transcript was withheld. Native verification rests on the committed structured extracts and recorded artifact identities. The private raw launch logs, installation snapshots and transaction journals were unavailable.; This review was read-only. I did not build, launch Kingmaker, access the network or independently replay native scenarios.; The corrected native session ran on DATA. The old laptop evidence concerns the earlier control only. Gameplay qualification and release validation remain outside this mission.

#### Summary

- **Delivered behavior:** The repair gives the runner ownership of every injected fault, protects the armed-range resources with scoped releases, observes queued witnesses by identity and establishes the real timeout and subsequent ordinary case on DATA. A failed comparison can still allow another probe to run, and the handoff overstates the timing of two negative observations.
- **Scope reviewed:** Round-two repair and all five prior findings, including HarnessRunner timeout and abandonment, ProbeSlot continuation, OwnedResources release reporting, shared DeedLifecycleProbe teardown, quieting and witness removal, engine registrations, the loader session's expected-failure and outer restoration checks, native extracts and historical range records.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Howie retains final acceptance, merge and release decisions after the required corrections. No gameplay or balance ruling is needed for S08-A.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d192-16eb-77b0-a623-a8eda60a6aec`, duration 388.2s, response sha256 `b3191b67fba9bab8f0a7fd6b115b13c596f7b7e3dbd5175d802f22e1f9995386`, request `kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r02-f67e0e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "27d0d437911dc637dad824343175076bfc248924",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Four prior findings are verified fixed. R1-F1 remains open because the session can continue after its own comparison establishes that cleanup failed. The revised handoff also credits two launches with a delayed observation they did not perform.\n\nContinuation for Claude\nKeep the runner-owned steps and the verified restoration fixes. Make observed residue or an unreadable restoration check prevent further probes and produce an unrestored isolation verdict. Demonstrate that behavior with a controlled discrepancy that does not itself throw during release, alongside the clean sequence and existing release-failure controls. Correct the handoff to distinguish immediate observations from delayed ones. Repeat the affected guarded native route after observer or fixture changes, preserve restoration evidence and run the required focused gate on the committed candidate. Keep the repair within S08-A, leaving gameplay, the launcher, unrelated PRs and release work untouched.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for 27d0d437911dc637dad824343175076bfc248924 confirms the focused gate with filter '.', production compilation and 3,627 completed tests with zero failures in 175.8 seconds. One symbolic-link check was inapplicable. The log SHA-256 matches the receipt.",
      "The committed DATA extract for 20270101T131805Z records three successful session verdicts with launch durations of 187, 93 and 92 seconds. The first launch completed nine steps, including the runner's 45-second timeout and a subsequent ordinary blocked-sight case. Both negative launches recorded failed harness verdicts, failed isolation and no next-step.",
      "The DATA extract records successful outer transaction completion, unchanged installation and 95 owner saves, with matching before and after registry hashes. The earlier DATA failures and the old laptop's failed first-control run remain recorded.",
      "Read-only checks confirmed the mission digest, the candidate HEAD, a clean feature-diff whitespace check and identical harness source trees and session files between the native producer 1c4a0f3a3 and the candidate. Only the handoff and evidence changed afterward."
    ],
    "inspected": [
      "The enrolled mission, applicable repository instructions, correction diff from 0c7f7e619, prior findings, developer report, gate receipt and log, and committed native observations.",
      "Runner step termination and continuation, probe ownership and cleanup reporting, armed-range setup and scoped releases, witness removal and registration readers, and the session's expected-failure checks.",
      "Historical range harness revisions 1c328a8e2, 8eeb4cf77 and 2d0483e39, plus the locally available scope of the intersecting draft heads."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. Native verification rests on the committed structured extracts and recorded artifact identities. The private raw launch logs, installation snapshots and transaction journals were unavailable.",
      "This review was read-only. I did not build, launch Kingmaker, access the network or independently replay native scenarios.",
      "The corrected native session ran on DATA. The old laptop evidence concerns the earlier control only. Gameplay qualification and release validation remain outside this mission."
    ],
    "required_gaps": [
      "Demonstrate that a failed or unreadable comparison stops the launch with unrestored isolation even when the underlying release returned normally.",
      "Correct the handoff's observation timing for the two failed-release launches."
    ],
    "source_inspection_only": [
      "The remaining continuation defect follows from the comparison's ordinary findings, the session's continueOnFailure flags and ProbeSlot.Decide. The submitted native negative controls exercise throwing releases, without exercising this discrepancy path.",
      "The full ordinary armed-range route and other consumers of the shared generic unit teardown were inspected in source. The submitted native control exercises a narrower ordinary case."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "DeadeyeCleanupAfter ignores both boolean results from JudgeDeadeyeCleanup. Detected leftovers become ordinary test findings. An unreadable registration likewise becomes a test failure. Neither reaches CleanupReport.Failures for the comparison step, and the session explicitly enables continueOnFailure after setup, mid-step and timeout. The runner can therefore record restored isolation and start the next fault or ordinary case despite the failed comparison. The overall run will eventually fail, but subsequent observations can already be contaminated.",
      "basis": {
        "consequence": "A silently retained unit, subscription, wall or setting can affect later probes while the launch still reports restored isolation. A queued disposed witness can also obstruct subsequent entity creation.",
        "evidence": "DeadeyeCleanupProbe.cs lines 101-115 ignore the comparison results, lines 120-147 record residue in findings, and lines 154-161 propagate comparison failures only for the special release-failure launches. The session enables continuation at lines 57, 83 and 109. HarnessRunner.cs lines 218-234 and ProbeLifecycle.cs lines 390-402 advance after an ordinary failure with restored isolation. DualPistolProjectileProbe.cs lines 203-212 show a concrete nonthrowing queue-withdrawal failure path.",
        "kind": "protected_guarantee",
        "origin": "new_evidence",
        "origin_rationale": "The replacement runner-owned comparison and the runner source cited in this round establish that the observed-residue branch of R1-F1 still permits continuation. Direct ownership and throwing-release handling have been repaired.",
        "reference": "guarantee:unsafe_restoration,guarantee:untruthful_evidence,evidence:source:tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:118-154,evidence:source:tools/LoaderCompatHarness/HarnessRunner.cs:193-226",
        "related_to": []
      },
      "blocking_rationale": "R1-F1 explicitly requires stopping after established residue. The successful release-failure controls exercise a different path and cannot establish that this obligation is met.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A subsequent probe may start only after a successful restoration comparison. Observed residue or inability to establish restoration must produce an unrestored isolation verdict and stop the launch.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs",
        "line": 106
      },
      "priority": "P1",
      "requested_correction": "Carry restoration discrepancies and unreadable restoration observations into the cleanup result, and prevent continuation when the comparison fails. Preserve the distinction between ordinary test assertions and failed isolation. Keep the change local to the Deadeye control and its session.",
      "requested_evidence": "Exercise a controlled discrepancy with a nonthrowing release. Show the named residue or unreadable registration, isolationRestored=false and no subsequent probe. Retain a passing clean sequence, the existing throwing-release controls and verified outer restoration.",
      "title": "The runner can still advance after the comparison finds leftover state",
      "trigger": "Removal returns without fully withdrawing a witness, or the next comparison detects another leftover resource or cannot read its registrations."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The handoff's third column describes observations both immediately and one second later for all six rows. The two failed-release launches each have only an afterFailedRelease observation during termination. Their next steps correctly never ran.",
      "basis": {
        "consequence": "Readers can mistake the immediate check for evidence that the game also remained clean after another second of live processing.",
        "evidence": "The table at lines 38-45 applies the same timing header to all rows. DeadeyeCleanupProbe.cs lines 154-161 perform one comparison for a failed release. The committed extract contains only afterFailedRelease at lines 2504 and 2874 for those launches, whose recorded step lists end at the fault.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced the two negative launches and the new table combining their immediate checks with the twice-sampled ordinary sequence. The separate historical attribution issue in R1-F5 is fixed.",
        "reference": "file:docs/KNOWN-ISSUE-S08-A-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint requires accurate reporting of executed validation and its limits. The table currently claims a delayed observation absent from the evidence.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The handoff must distinguish the four twice-sampled cases from the two failed-release controls that stop immediately.",
      "id": "R2-F1",
      "location": {
        "file": "docs/KNOWN-ISSUE-S08-A-HANDOFF.md",
        "line": 38
      },
      "priority": "P2",
      "requested_correction": "Qualify the observation timing by row or separate the failed-release controls from the twice-sampled cases. Preserve their immediate cleanup and stop verdicts.",
      "requested_evidence": "Check the revised wording against the existing two failed-release extracts. No additional native run is needed for this documentation correction.",
      "title": "The handoff overstates the observation window for failed releases",
      "trigger": "A reader uses the handoff table to determine whether a delayed cleanup check occurred in either failed-release launch."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The handoff describes excluded PR #303 as Arcanist archetypes. Its recorded head and the mission identify Eldritch Archer Ranged Spellstrike and firearm diagnostics.",
      "basis": {
        "consequence": "The incorrect label makes the ownership boundary harder to follow. The recorded PR number and head are correct, and the candidate leaves its implementation alone.",
        "evidence": "The enrolled mission's exclusion table and planning/firearm-spellstrike/STATUS.md at 664ef57df identify the Spellstrike investigation.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The revised scope section introduced the incorrect description while retaining the correct excluded head.",
        "reference": "handoff ownership description",
        "related_to": []
      },
      "blocking_rationale": "The exclusion was respected and the correct head is recorded.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The ownership note should identify the excluded behavior accurately.",
      "id": "R2-F2",
      "location": {
        "file": "docs/KNOWN-ISSUE-S08-A-HANDOFF.md",
        "line": 10
      },
      "priority": "P3",
      "requested_correction": "Replace the Arcanist label with the Eldritch Archer Ranged Spellstrike investigation or omit the incorrect parenthetical.",
      "requested_evidence": "Compare the scope note with the mission's #303 exclusion and recorded head.",
      "title": "The scope note misidentifies excluded PR #303",
      "trigger": "A maintainer consults the handoff to identify ownership of overlapping firearm work."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "Removing the nested slot fixes child abandonment. The runner also stops on both injected release exceptions. However, the new comparison steps still permit subsequent probes after they establish residue, leaving the isolation obligation incomplete."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The range probe registers independent owned releases before changing mode or silencing creatures. The control's earlier unprotected mode override is gone. Both DATA negative launches retain the injected release failure, restore the other observed resources and stop. The body-error launch preserves the original exception first."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The armed-range step now stalls under the runner's own 45-second deadline. The DATA record identifies the timed-out step, live witnesses, silenced units, command watcher, sight segment and turn-based fight. Immediate and delayed comparisons are clean, and the subsequent ordinary case records blocked and restored sight."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The reader now checks the creation queue, unit registry, scene entities and cross-scene state by identity. The negative control names a queue-only witness. Both setup witnesses are recorded in the queue at interruption and absent immediately and one second after cleanup. The remaining failure to stop on detected residue is covered by R1-F1."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "Both historical records now distinguish successful range measurements from the unverified removal of ReachSecond. The three referenced harness revisions confirm that only the primary actor and target received explicit witness removal. The records correctly credit the earlier iterator repair and distinguish the original direct termination from the runner timeout."
    }
  ],
  "request_id": "kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r02-f67e0e",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair gives the runner ownership of every injected fault, protects the armed-range resources with scoped releases, observes queued witnesses by identity and establishes the real timeout and subsequent ordinary case on DATA. A failed comparison can still allow another probe to run, and the handoff overstates the timing of two negative observations.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains final acceptance, merge and release decisions after the required corrections. No gameplay or balance ruling is needed for S08-A."
    ],
    "scope_reviewed": "Round-two repair and all five prior findings, including HarnessRunner timeout and abandonment, ProbeSlot continuation, OwnedResources release reporting, shared DeedLifecycleProbe teardown, quieting and witness removal, engine registrations, the loader session's expected-failure and outer restoration checks, native extracts and historical range records.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
