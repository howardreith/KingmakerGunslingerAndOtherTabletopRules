<!-- agent-review:v1 enrollment=kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904 key=r01-review part=1/1 sha256=093c138ab13606502524f9378976df83c5ee2cb20299f83eb823604e372a2383 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `0c7f7e6192`

**Decision:** `changes_required` — The DATA observations demonstrate substantial cleanup improvements. However, the new control can abandon an active child probe, cleanup failures can escape the isolation verdict, and the recorded timeout bypasses the runner's timeout handling.

Continuation for Claude
Keep the S08-A harness-only scope and the iterator disposal already supplied by #329. Make the control responsible for its child on every exit, propagate failed restoration, and prevent further cases after isolation fails. Protect the range probe's independent restoration actions from one another. Exercise the runner-owned timeout path and verify removal of queued setup witnesses by identity. Correct the historical cleanup claims without changing the original gameplay results. Use focused lifecycle checks and the affected guarded native scenario on the corrected harness, retaining the earlier evidence and exact transaction restoration. No launcher redesign, gameplay change or release work is needed.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — The cleanup control can orphan its child and continue after failed isolation
- Location: `tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:86`; acceptance: S08-A
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,guarantee:untruthful_evidence; origin: first_review (The nested driver and its ownership behavior are introduced by this candidate.)
- Consequence: An interrupted control can leave its child observer, spawned units, silenced creatures, combat state or sight blocker in the game. A further attempt can run against contaminated state while the outer termination reports restored isolation.
- Evidence: DeadeyeCleanupProbe.cs lines 85-119 have no child-abandonment boundary and create a new slot for each attempt. HarnessRunner.cs lines 191-221 and 1204-1245 terminate only the runner-owned probe. ProbeLifecycle.cs lines 311-319 and 390-402 enforce failed isolation on the owning slot. The unrepaired extract records actual leftovers alongside isolationRestored=true at line 1091.
- Trigger: The enclosing step or launch expires while the child is waiting for its turn or attack, or an inner release fails before the next attempt.
- Expected: The parent must end any active child exactly once on every exit, retain its cleanup failures, and stop further attempts when restoration fails or residue is established.
- Actual: Each attempt creates a local ProbeSlot and yields while it is active. Neither the iterator nor the outer probe's release owns that slot. Disposing the outer iterator therefore leaves the child active. When a child does finish with cleanup failures or observed residue, the control records ordinary findings and can start another attempt in a fresh slot, bypassing the previous slot's isolation guard.
- Why it blocks / does not: The new cleanup control recreates the interruption hazard it is intended to test and circumvents the runner's established refusal to continue after failed restoration.
- Requested correction: Give the runner or the outer probe explicit ownership of every active child. Forward child restoration failures into the outer cleanup result, including failures received before a settling wait. Permit retries and subsequent cases only after confirmed isolation.
- Requested evidence: Interrupt the enclosing driver while a child is suspended with live resources. Show child cleanup exactly once and a clean baseline afterward. Also exercise a child cleanup failure and demonstrate an unrestored outer verdict with no retry or subsequent case.

**R1-F2** · P1 · defect · blocks readiness — A restoration exception can skip cleanup or disappear from the isolation verdict
- Location: `tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs:479`; acceptance: S08-A
- Basis: `protected_guarantee` — guarantee:unsafe_restoration; origin: first_review (The candidate introduces the outer range restoration boundary and the control's temporary machine-mode override.)
- Consequence: An unsuccessful cleanup can leave creatures silenced or the turn-based setting changed, obscure the fault that triggered cleanup, and still produce a restored-isolation verdict.
- Evidence: DeadeyeArmedRangeProbe.cs lines 476-483 and 732-735 use ordinary iterator finalizers. DeadeyeCleanupProbe.cs lines 44-54 change mode before establishing restoration. DeedLifecycleProbes.cs lines 605-608 and 643-647 separate the MoveNext verdict from terminal cleanup. ProbeLifecycle.cs lines 59-69 and 85-135 explicitly distinguish failed releases during iterator unwinding from releases retained by the owner. Quieting.Undo can report a failed wake.
- Trigger: Controller activation throws during restoration, a creature cannot be woken, or a scoped unsubscribe fails while the iterator is completing or unwinding a mid-step exception.
- Expected: Establish restoration before the first setting mutation. Attempt independent releases even when one fails, preserve the original test fault, and report any unsuccessful restoration through the probe's cleanup result.
- Actual: The range iterator restores the setting, activates the controller and restores brains sequentially in one finally. A failure in the first two operations skips brain restoration. A release exception during MoveNext is converted to an ordinary verdict after the iterator has already unwound, so EndScript cannot report that release failure. The new control also switches mode and calls Activate before entering its own try.
- Why it blocks / does not: Failure-safe cleanup requires each independent restoration attempt to survive another release's failure and the isolation result to retain any unsuccessful release.
- Requested correction: Use independent, probe-owned restoration actions or equivalent handling for the mode, silenced creatures and scoped range resources. Cover the control's initial mode change as well. The existing OwnedResources and SilenceOthers(list) pattern provides a local implementation option.
- Requested evidence: Exercise a failing mode or subscription release during ordinary iterator completion and during a body exception. Verify that brain restoration and the remaining releases are attempted, the original fault and cleanup reason survive, isolation is false and continuation is refused.

**R1-F3** · P1 · evidence_gap · blocks readiness — The injected timeout bypasses the affected runner's timeout path
- Location: `scripts/compatibility/loader-compat/sessions/deadeye-probe-cleanup.json:29`; acceptance: S08-A
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The enrolled mission explicitly requests timeout injection through the affected test runner.)
- Consequence: The control can pass if the runner stops forwarding a timeout to the correct probe or fails to enforce isolation before its next step. It establishes disposal after a direct Terminate call but leaves the requested runner behavior unobserved.
- Evidence: DeadeyeCleanupProbe.cs lines 86-96 call slot.Terminate directly. DeadeyeArmedRangeProbe.cs line 621 creates the stall. The session JSON lines 25-39 define only the wrapper step. The repaired extract lines 62-70, 228-230 and 842-858 show one successful outer step and a manually supplied inner reason. The real timeout and termination path is HarnessRunner.cs lines 191-205 and 292-314.
- Trigger: The child reaches InjectedStall and the control terminates its private slot on that same poll.
- Expected: A controlled timeout must reach the affected runner's termination path while the armed-range probe holds the resources being tested. A subsequent case must be admitted only after cleanup.
- Actual: The session has one deadeyeCleanup step. Its private slot is terminated immediately when the child sets pendingName to the injected stall. The 3,600-second wait never expires and HarnessRunner never times out the armed-range step. The recorded timeout reason is supplied by the control itself.
- Why it blocks / does not: The required timeout boundary remains untested, and the distinction matters because the enclosing runner currently has a different cleanup outcome from direct child termination.
- Requested correction: Exercise the actual step-timeout path. The existing expected-failure and subsequent residue-step mechanism is one option. Retain evidence that the intended stall was reached, so an early unrelated timeout cannot satisfy the test.
- Requested evidence: Provide a guarded native record showing the runner-owned timed-out step, the live fault-point resources, its cleanup outcome, a subsequent clean observation and a working ordinary case in the same launch, with exact outer transaction restoration.

**R1-F4** · P2 · evidence_gap · blocks readiness — The setup comparison cannot directly detect a queued witness left behind
- Location: `tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs:103`; acceptance: S08-A
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The setup-injection evidence must establish that the affected spawned witnesses have actually been removed.)
- Consequence: A disposed witness that remains queued can be scored as absent even though it can obstruct subsequent entity creation. The setup assertion cannot distinguish successful withdrawal from a witness that has never entered the observed collection.
- Evidence: DeadeyeCleanupProbe.cs lines 34-37, 98-110 and 172-185 record owned IDs but compare only the state registry. The repaired setup extract lines 126-159 contains two spawned IDs and no new registered unit at the fault. DualPistolProjectileProbe.cs lines 198-213 document and implement queue withdrawal, including silent returns when the queue cannot be read. MagicCircleScrollProbe.cs lines 654-665 already expose registration checks including the creation queue.
- Trigger: Setup fails immediately after spawning while the game is paused, before the entity-creation tick admits the witnesses.
- Expected: Verify the probe's owned witness IDs are absent from their engine registrations after cleanup, including the creation queue for the paused setup.
- Actual: The setup fault records two IDs from the probe's spawned list while neither is visible in Game.State.Units. The after-state check reads only Game.State.Units for unit presence. It never checks whether those IDs remain in the creation queue or another engine registration.
- Why it blocks / does not: Queued witnesses are a concrete part of this setup failure, and their removal is one of the mission's express acceptance observations.
- Requested correction: Check the captured witness identities against the existing engine registration reader or an equivalent direct observation. Treat lingering or unreadable registrations as failed isolation. Keep the subsequent running-game check.
- Requested evidence: Show the two setup witnesses queued at interruption and absent from the queue and engine registrations after release. Include a negative control demonstrating that a remaining queued witness fails the check.

**R1-F5** · P2 · defect · blocks readiness — Historical sessions are credited with cleanup they did not verify
- Location: `docs/DEADEYE-ARMED-RANGE.md:136`; acceptance: S08-A
- Basis: `protected_guarantee` — guarantee:untruthful_evidence; origin: first_review (The candidate extends an older statement about two interruption gaps to include the newly identified generic-disposal gap.)
- Consequence: The handoff converts an unobserved historical cleanup outcome into an affirmative claim, concealing that the old generic-disposal problem could also affect a successful range session.
- Evidence: The historical revisions 1c328a8e2, 8eeb4cf77 and 2d0483e39 all create ReachSecond and release only actor and target. At 2d0483e39 these are DeadeyeArmedRangeProbe.cs lines 679 and 719. DeedLifecycleProbes.cs line 602 uses generic Dispose. The candidate's own evidence establishes the distinction between disposal and removal. The categorical claim is repeated at docs/KNOWN-ISSUE-S08-A-HANDOFF.md line 59.
- Trigger: A reader relies on the new statement that no cleanup gap occurred in the three earlier successful sessions.
- Expected: Preserve the historical range measurements while limiting cleanup claims to what those sessions actually established.
- Actual: The updated range record and handoff assert that none of the three cleanup gaps occurred in the historical sessions. All three referenced harness revisions also create ReachSecond on ordinary completion. Only the primary actor and target receive ReleaseWitness, leaving the second shooter to the old generic Dispose path. The historic records do not establish that this shooter left the registry.
- Why it blocks / does not: The mission requires historical evidence and unverified behavior to remain accurately distinguished. This can be corrected without replaying the historical sessions.
- Requested correction: Qualify both records to distinguish the successful gameplay observations and outer restoration from the unverified historical in-process removal of all witnesses. Describe the actual timeout mechanism and comparison limits accurately.
- Requested evidence: Review the revised text against the three historical harness revisions and the committed observation extracts. No historical native rerun is required for this correction.

#### Evidence assessment

- **Inspected:** Mission, AGENTS.md, validation policy, review workflow, developer report, transcript guide, prior ledger, gate receipt and log, and the complete feature diff.; Armed-range rules, older firearm decisions, S08-A handoff, native evidence, session configuration and historical harness revisions.; HarnessRunner step and launch termination, ProbeSlot ownership and continuation, DeedLifecycleProbe polling and release, OwnedResources, Quieting, UnitRemoval and the existing lifecycle tests.; Witness creation, queue removal, engine destruction, registration checks, sight geometry, event subscribers, combat and turn-mode restoration, and the guarded loader-compat transaction.
- **Executed verification:** Verified the snapshot HEAD, merge base, eight-file feature diff and matching SHA-256 of the enrolled and committed missions. Read-only git diff --check passed.; Verified the controller's focused gate receipt and log SHA-256 for 0c7f7e61929c41564d20a9839e17fb4bf906715c. Production compilation passed. The 127-second gate selected 3,627 of 3,631 tests, with 3,626 PASS entries, zero failures and one unrelated symbolic-link test marked not applicable. All 11 loader-compat-probe tests passed.; Confirmed the harness source tree 8987e6d22053371b99eaca0988f4ae6205559d78 is identical at a39e4456e and the candidate. Only the handoff and evidence changed afterward. The candidate's product source tree matches master.; Examined all five committed native observation extracts. DATA 20270101T023509Z records the setup and mid-step exceptions, direct termination at the injected stall, empty reported differences after each and a subsequent blocked-sight attack that moved 11.865 ft and fired. The recorded harness DLL SHA-256 is e2d3f4984d6ebb41fe7a2b7b8408996cd278b8b344b6974528fd9c939b475318.; Checked the DATA unrepaired and two earlier control failures, plus OLD LAPTOP run 53058654593. The unrepaired run retained silenced creatures and registered witnesses and did not reach the injected timeout. All five extracts report completed transactions, unchanged owner saves and installation, and matching registry hashes.
- **Source inspection only:** Master already disposes a suspended DeedLifecycleProbe iterator through ProbeCleanup.EndScript. The candidate retains that implementation.; The new outer range iterator covers silencing and spawning. The shared fallback now calls RemoveWitness, which distinguishes queued and registered units.; The existing gate's lifecycle fixtures exercise stand-in probes and owned resource scopes. They do not execute the new Deadeye control or its nested-slot ownership.; The historical range harnesses create a second shooter that remains in generic ownership when the first shooter and target are released.
- **Required gaps:** Demonstrate safe abandonment of an active nested probe and refusal to continue after an unsuccessful child release.; Demonstrate that restoration failures during iterator advancement or exception unwinding reach the cleanup report and leave other independent restoration actions intact.; Record a timeout delivered through the affected runner's step boundary, followed by verified cleanup and a subsequent usable case.; Establish that the setup witnesses have left the engine's creation queue as well as its registered unit collections.
- **Limitations:** The foreground developer transcript is withheld. The candidate-bound controller gate is independently receipted. Native observations and restoration are available as committed extracts without the original machine-local session summaries, harness-result files or binaries.; No build, game, installation, remote-machine or network workflow was run by this reviewer. Open-PR checks could only be assessed from the supplied handoff.; The earlier unrepaired DATA run did not reproduce the timeout fault. The corrected control was not repeated on OLD LAPTOP.; The control explicitly reapplies pause before its comparison, so that comparison cannot independently establish the child's pause restoration.

#### Summary

- **Delivered behavior:** The range setup now runs inside an outer restoration boundary, the existing #329 iterator disposal is retained, and generic witness cleanup uses engine removal. The new DATA control records successful cleanup after its three directly injected faults and a working follow-on attack. The remaining defects concern interruption of the control itself, retention of restoration failures and the completeness of acceptance evidence.
- **Scope reviewed:** Complete S08-A feature diff and acceptance evidence. Adjacent paths inspected include HarnessRunner timeout, termination and continuation, ProbeSlot ownership, DeedLifecycleProbe release ordering, quieting and restoration, friendly and hostile witness acquisition, normal and fallback removal, the entity-creation queue, sight blocker and subscriber teardown, turn and combat handling, ammunition and forced-roll cleanup, ordinary range sessions, FirearmIdentity and Magic Circle registration checks, Black Tentacles and Gun Chemist cleanup callers, nested Turn Undead ownership, and loader-compat transaction restoration.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Howie retains the merge and release decision after the cleanup findings are resolved. No firearm balance or gameplay ruling is required for S08-A.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cf22-da83-7292-a905-4e961c56709e`, duration 569.7s, response sha256 `d3a59c00959bde37ccf63dc71037a8b8539bebfc18f91aa9844014b961be18e8`, request `kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r01-bb6d91`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "0c7f7e61929c41564d20a9839e17fb4bf906715c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The DATA observations demonstrate substantial cleanup improvements. However, the new control can abandon an active child probe, cleanup failures can escape the isolation verdict, and the recorded timeout bypasses the runner's timeout handling.\n\nContinuation for Claude\nKeep the S08-A harness-only scope and the iterator disposal already supplied by #329. Make the control responsible for its child on every exit, propagate failed restoration, and prevent further cases after isolation fails. Protect the range probe's independent restoration actions from one another. Exercise the runner-owned timeout path and verify removal of queued setup witnesses by identity. Correct the historical cleanup claims without changing the original gameplay results. Use focused lifecycle checks and the affected guarded native scenario on the corrected harness, retaining the earlier evidence and exact transaction restoration. No launcher redesign, gameplay change or release work is needed.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, merge base, eight-file feature diff and matching SHA-256 of the enrolled and committed missions. Read-only git diff --check passed.",
      "Verified the controller's focused gate receipt and log SHA-256 for 0c7f7e61929c41564d20a9839e17fb4bf906715c. Production compilation passed. The 127-second gate selected 3,627 of 3,631 tests, with 3,626 PASS entries, zero failures and one unrelated symbolic-link test marked not applicable. All 11 loader-compat-probe tests passed.",
      "Confirmed the harness source tree 8987e6d22053371b99eaca0988f4ae6205559d78 is identical at a39e4456e and the candidate. Only the handoff and evidence changed afterward. The candidate's product source tree matches master.",
      "Examined all five committed native observation extracts. DATA 20270101T023509Z records the setup and mid-step exceptions, direct termination at the injected stall, empty reported differences after each and a subsequent blocked-sight attack that moved 11.865 ft and fired. The recorded harness DLL SHA-256 is e2d3f4984d6ebb41fe7a2b7b8408996cd278b8b344b6974528fd9c939b475318.",
      "Checked the DATA unrepaired and two earlier control failures, plus OLD LAPTOP run 53058654593. The unrepaired run retained silenced creatures and registered witnesses and did not reach the injected timeout. All five extracts report completed transactions, unchanged owner saves and installation, and matching registry hashes."
    ],
    "inspected": [
      "Mission, AGENTS.md, validation policy, review workflow, developer report, transcript guide, prior ledger, gate receipt and log, and the complete feature diff.",
      "Armed-range rules, older firearm decisions, S08-A handoff, native evidence, session configuration and historical harness revisions.",
      "HarnessRunner step and launch termination, ProbeSlot ownership and continuation, DeedLifecycleProbe polling and release, OwnedResources, Quieting, UnitRemoval and the existing lifecycle tests.",
      "Witness creation, queue removal, engine destruction, registration checks, sight geometry, event subscribers, combat and turn-mode restoration, and the guarded loader-compat transaction."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The candidate-bound controller gate is independently receipted. Native observations and restoration are available as committed extracts without the original machine-local session summaries, harness-result files or binaries.",
      "No build, game, installation, remote-machine or network workflow was run by this reviewer. Open-PR checks could only be assessed from the supplied handoff.",
      "The earlier unrepaired DATA run did not reproduce the timeout fault. The corrected control was not repeated on OLD LAPTOP.",
      "The control explicitly reapplies pause before its comparison, so that comparison cannot independently establish the child's pause restoration."
    ],
    "required_gaps": [
      "Demonstrate safe abandonment of an active nested probe and refusal to continue after an unsuccessful child release.",
      "Demonstrate that restoration failures during iterator advancement or exception unwinding reach the cleanup report and leave other independent restoration actions intact.",
      "Record a timeout delivered through the affected runner's step boundary, followed by verified cleanup and a subsequent usable case.",
      "Establish that the setup witnesses have left the engine's creation queue as well as its registered unit collections."
    ],
    "source_inspection_only": [
      "Master already disposes a suspended DeedLifecycleProbe iterator through ProbeCleanup.EndScript. The candidate retains that implementation.",
      "The new outer range iterator covers silencing and spawning. The shared fallback now calls RemoveWitness, which distinguishes queued and registered units.",
      "The existing gate's lifecycle fixtures exercise stand-in probes and owned resource scopes. They do not execute the new Deadeye control or its nested-slot ownership.",
      "The historical range harnesses create a second shooter that remains in generic ownership when the first shooter and target are released."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "Each attempt creates a local ProbeSlot and yields while it is active. Neither the iterator nor the outer probe's release owns that slot. Disposing the outer iterator therefore leaves the child active. When a child does finish with cleanup failures or observed residue, the control records ordinary findings and can start another attempt in a fresh slot, bypassing the previous slot's isolation guard.",
      "basis": {
        "consequence": "An interrupted control can leave its child observer, spawned units, silenced creatures, combat state or sight blocker in the game. A further attempt can run against contaminated state while the outer termination reports restored isolation.",
        "evidence": "DeadeyeCleanupProbe.cs lines 85-119 have no child-abandonment boundary and create a new slot for each attempt. HarnessRunner.cs lines 191-221 and 1204-1245 terminate only the runner-owned probe. ProbeLifecycle.cs lines 311-319 and 390-402 enforce failed isolation on the owning slot. The unrepaired extract records actual leftovers alongside isolationRestored=true at line 1091.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The nested driver and its ownership behavior are introduced by this candidate.",
        "reference": "guarantee:unsafe_restoration,guarantee:untruthful_evidence",
        "related_to": []
      },
      "blocking_rationale": "The new cleanup control recreates the interruption hazard it is intended to test and circumvents the runner's established refusal to continue after failed restoration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The parent must end any active child exactly once on every exit, retain its cleanup failures, and stop further attempts when restoration fails or residue is established.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs",
        "line": 86
      },
      "priority": "P1",
      "requested_correction": "Give the runner or the outer probe explicit ownership of every active child. Forward child restoration failures into the outer cleanup result, including failures received before a settling wait. Permit retries and subsequent cases only after confirmed isolation.",
      "requested_evidence": "Interrupt the enclosing driver while a child is suspended with live resources. Show child cleanup exactly once and a clean baseline afterward. Also exercise a child cleanup failure and demonstrate an unrestored outer verdict with no retry or subsequent case.",
      "title": "The cleanup control can orphan its child and continue after failed isolation",
      "trigger": "The enclosing step or launch expires while the child is waiting for its turn or attack, or an inner release fails before the next attempt."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The range iterator restores the setting, activates the controller and restores brains sequentially in one finally. A failure in the first two operations skips brain restoration. A release exception during MoveNext is converted to an ordinary verdict after the iterator has already unwound, so EndScript cannot report that release failure. The new control also switches mode and calls Activate before entering its own try.",
      "basis": {
        "consequence": "An unsuccessful cleanup can leave creatures silenced or the turn-based setting changed, obscure the fault that triggered cleanup, and still produce a restored-isolation verdict.",
        "evidence": "DeadeyeArmedRangeProbe.cs lines 476-483 and 732-735 use ordinary iterator finalizers. DeadeyeCleanupProbe.cs lines 44-54 change mode before establishing restoration. DeedLifecycleProbes.cs lines 605-608 and 643-647 separate the MoveNext verdict from terminal cleanup. ProbeLifecycle.cs lines 59-69 and 85-135 explicitly distinguish failed releases during iterator unwinding from releases retained by the owner. Quieting.Undo can report a failed wake.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The candidate introduces the outer range restoration boundary and the control's temporary machine-mode override.",
        "reference": "guarantee:unsafe_restoration",
        "related_to": []
      },
      "blocking_rationale": "Failure-safe cleanup requires each independent restoration attempt to survive another release's failure and the isolation result to retain any unsuccessful release.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Establish restoration before the first setting mutation. Attempt independent releases even when one fails, preserve the original test fault, and report any unsuccessful restoration through the probe's cleanup result.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/DeadeyeArmedRangeProbe.cs",
        "line": 479
      },
      "priority": "P1",
      "requested_correction": "Use independent, probe-owned restoration actions or equivalent handling for the mode, silenced creatures and scoped range resources. Cover the control's initial mode change as well. The existing OwnedResources and SilenceOthers(list) pattern provides a local implementation option.",
      "requested_evidence": "Exercise a failing mode or subscription release during ordinary iterator completion and during a body exception. Verify that brain restoration and the remaining releases are attempted, the original fault and cleanup reason survive, isolation is false and continuation is refused.",
      "title": "A restoration exception can skip cleanup or disappear from the isolation verdict",
      "trigger": "Controller activation throws during restoration, a creature cannot be woken, or a scoped unsubscribe fails while the iterator is completing or unwinding a mid-step exception."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The session has one deadeyeCleanup step. Its private slot is terminated immediately when the child sets pendingName to the injected stall. The 3,600-second wait never expires and HarnessRunner never times out the armed-range step. The recorded timeout reason is supplied by the control itself.",
      "basis": {
        "consequence": "The control can pass if the runner stops forwarding a timeout to the correct probe or fails to enforce isolation before its next step. It establishes disposal after a direct Terminate call but leaves the requested runner behavior unobserved.",
        "evidence": "DeadeyeCleanupProbe.cs lines 86-96 call slot.Terminate directly. DeadeyeArmedRangeProbe.cs line 621 creates the stall. The session JSON lines 25-39 define only the wrapper step. The repaired extract lines 62-70, 228-230 and 842-858 show one successful outer step and a manually supplied inner reason. The real timeout and termination path is HarnessRunner.cs lines 191-205 and 292-314.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The enrolled mission explicitly requests timeout injection through the affected test runner.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The required timeout boundary remains untested, and the distinction matters because the enclosing runner currently has a different cleanup outcome from direct child termination.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A controlled timeout must reach the affected runner's termination path while the armed-range probe holds the resources being tested. A subsequent case must be admitted only after cleanup.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/compatibility/loader-compat/sessions/deadeye-probe-cleanup.json",
        "line": 29
      },
      "priority": "P1",
      "requested_correction": "Exercise the actual step-timeout path. The existing expected-failure and subsequent residue-step mechanism is one option. Retain evidence that the intended stall was reached, so an early unrelated timeout cannot satisfy the test.",
      "requested_evidence": "Provide a guarded native record showing the runner-owned timed-out step, the live fault-point resources, its cleanup outcome, a subsequent clean observation and a working ordinary case in the same launch, with exact outer transaction restoration.",
      "title": "The injected timeout bypasses the affected runner's timeout path",
      "trigger": "The child reaches InjectedStall and the control terminates its private slot on that same poll."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The setup fault records two IDs from the probe's spawned list while neither is visible in Game.State.Units. The after-state check reads only Game.State.Units for unit presence. It never checks whether those IDs remain in the creation queue or another engine registration.",
      "basis": {
        "consequence": "A disposed witness that remains queued can be scored as absent even though it can obstruct subsequent entity creation. The setup assertion cannot distinguish successful withdrawal from a witness that has never entered the observed collection.",
        "evidence": "DeadeyeCleanupProbe.cs lines 34-37, 98-110 and 172-185 record owned IDs but compare only the state registry. The repaired setup extract lines 126-159 contains two spawned IDs and no new registered unit at the fault. DualPistolProjectileProbe.cs lines 198-213 document and implement queue withdrawal, including silent returns when the queue cannot be read. MagicCircleScrollProbe.cs lines 654-665 already expose registration checks including the creation queue.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The setup-injection evidence must establish that the affected spawned witnesses have actually been removed.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Queued witnesses are a concrete part of this setup failure, and their removal is one of the mission's express acceptance observations.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify the probe's owned witness IDs are absent from their engine registrations after cleanup, including the creation queue for the paused setup.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/DeadeyeCleanupProbe.cs",
        "line": 103
      },
      "priority": "P2",
      "requested_correction": "Check the captured witness identities against the existing engine registration reader or an equivalent direct observation. Treat lingering or unreadable registrations as failed isolation. Keep the subsequent running-game check.",
      "requested_evidence": "Show the two setup witnesses queued at interruption and absent from the queue and engine registrations after release. Include a negative control demonstrating that a remaining queued witness fails the check.",
      "title": "The setup comparison cannot directly detect a queued witness left behind",
      "trigger": "Setup fails immediately after spawning while the game is paused, before the entity-creation tick admits the witnesses."
    },
    {
      "acceptance_ids": [
        "S08-A"
      ],
      "actual": "The updated range record and handoff assert that none of the three cleanup gaps occurred in the historical sessions. All three referenced harness revisions also create ReachSecond on ordinary completion. Only the primary actor and target receive ReleaseWitness, leaving the second shooter to the old generic Dispose path. The historic records do not establish that this shooter left the registry.",
      "basis": {
        "consequence": "The handoff converts an unobserved historical cleanup outcome into an affirmative claim, concealing that the old generic-disposal problem could also affect a successful range session.",
        "evidence": "The historical revisions 1c328a8e2, 8eeb4cf77 and 2d0483e39 all create ReachSecond and release only actor and target. At 2d0483e39 these are DeadeyeArmedRangeProbe.cs lines 679 and 719. DeedLifecycleProbes.cs line 602 uses generic Dispose. The candidate's own evidence establishes the distinction between disposal and removal. The categorical claim is repeated at docs/KNOWN-ISSUE-S08-A-HANDOFF.md line 59.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The candidate extends an older statement about two interruption gaps to include the newly identified generic-disposal gap.",
        "reference": "guarantee:untruthful_evidence",
        "related_to": []
      },
      "blocking_rationale": "The mission requires historical evidence and unverified behavior to remain accurately distinguished. This can be corrected without replaying the historical sessions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Preserve the historical range measurements while limiting cleanup claims to what those sessions actually established.",
      "id": "R1-F5",
      "location": {
        "file": "docs/DEADEYE-ARMED-RANGE.md",
        "line": 136
      },
      "priority": "P2",
      "requested_correction": "Qualify both records to distinguish the successful gameplay observations and outer restoration from the unverified historical in-process removal of all witnesses. Describe the actual timeout mechanism and comparison limits accurately.",
      "requested_evidence": "Review the revised text against the three historical harness revisions and the committed observation extracts. No historical native rerun is required for this correction.",
      "title": "Historical sessions are credited with cleanup they did not verify",
      "trigger": "A reader relies on the new statement that no cleanup gap occurred in the three earlier successful sessions."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s08a-probe-cleanup-20261231214230-9904-r01-bb6d91",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The range setup now runs inside an outer restoration boundary, the existing #329 iterator disposal is retained, and generic witness cleanup uses engine removal. The new DATA control records successful cleanup after its three directly injected faults and a working follow-on attack. The remaining defects concern interruption of the control itself, retention of restoration failures and the completeness of acceptance evidence.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains the merge and release decision after the cleanup findings are resolved. No firearm balance or gameplay ruling is required for S08-A."
    ],
    "scope_reviewed": "Complete S08-A feature diff and acceptance evidence. Adjacent paths inspected include HarnessRunner timeout, termination and continuation, ProbeSlot ownership, DeedLifecycleProbe release ordering, quieting and restoration, friendly and hostile witness acquisition, normal and fallback removal, the entity-creation queue, sight blocker and subscriber teardown, turn and combat handling, ammunition and forced-roll cleanup, ordinary range sessions, FirearmIdentity and Magic Circle registration checks, Black Tentacles and Gun Chemist cleanup callers, nested Turn Undead ownership, and loader-compat transaction restoration.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
