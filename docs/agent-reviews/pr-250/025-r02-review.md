<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r02-review part=1/1 sha256=20f18d62949112908180c88b6d3c49b0e36e83ee6a99e15d91fc2d250cc50756 -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `903d9b4825`

**Decision:** `changes_required` — E1 and E2 are supported. E3 remains open. A native unpause can still expose the request’s controller-less Default mode, shared recovery can act while a foreign mode remains active, and evidence failures can suppress or overwrite a terminal result. The late-entry record also ends before the registered loader operation resumes.

### Continuation for Codex

Exercise the ordinary pulse with Pause clearing before another recovery poll, and with Pause changing while MainCharacter stays current. Keep shared-phase settings, native time and fixture teardown pending until their original context is established. Observe late entry after the expiry poll returns and after the specified profile-write failure. Verify that an unavailable summary or late-observation file preserves one attributable terminal result. Use the child-specific guarded copy, qualify changed product bytes and the pinned harness, and retain both the intentional request failures and the separate restoration receipts. The existing art and capture producers already support the visual handoff.

#### Findings

**R1-F3** · P2 · defect · blocks readiness — Native unpause can still expose the temporary Default mode
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs:294`; acceptance: E3
- Trigger: An early native action replaces MainCharacter and pushes Pause. Pause clears before Stage 7 has retired the private mode.
- Expected: Once the manual pulse unwinds, the foreign owner can release Pause safely. The request preserves the foreign stack order, the initiating refusal and deferred native settings.
- Actual: TryRetireKytonPulseMode refuses retirement while MainCharacter is substituted and permits removal beneath Pause only from a later recovery poll. The refined control restores MainCharacter, waits for that poll to remove the token, and then clears Pause. A native caller can clear Pause earlier. The retained first-correction run already encountered a NullReferenceException when unpausing with the empty Default immediately underneath.
- Why it blocks / does not: Native unpause can try to install controllers from the request’s empty mode. The production path cannot require an unrelated caller to wait for the runner’s next poll.
- Requested correction: Make retirement of the exact private token safe across the native unpause ordering. Keep writes to native time and settings subject to original-context ownership.
- Requested evidence: Use the ordinary interior action boundary. Release the foreign Pause before another recovery poll can run, with MainCharacter still substituted or restored in that same callback. Record the native controller outcome, exact surviving stack, original refusal, zero later progression and eventual settings recovery.

**R1-F4** · P2 · evidence_gap · blocks readiness — Late delivery is observed before the expiry poll returns
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:481`; acceptance: E3
- Trigger: The poll-expiry and profile-write-failure records are used to close inherited R4-F1 and R5-F1.
- Expected: The registered completion crosses the completed Stage 3 poll and is observed on late delivery. The bounded profile-write failure also retains one terminal result through a later callback.
- Actual: The fixed six-second handoff observation is valid. For poll expiry, ObserveKytonEntryAfterTerminal directly invokes the saved delegate inside the poll’s finally block, while the waiter is still registered. It removes the load observer before the loader resumes. The profile-write-failure control still probes only while _kytonFinalizing is true. The marker-failure replay exercises a different publication path.
- Why it blocks / does not: The records establish an inert direct call after flush. They leave the requested post-poll delivery and the later callback following the profile-file failure unobserved.
- Requested correction: Keep the independent load observation through delivery after the expiry poll returns. Observe the profile-write-failure callback after its confirmed terminal publication.
- Requested evidence: Record poll return, confirmed terminal result, late callback delivery, native load and completion counts, and final hook removal in order. Retain the existing before-setup and handoff deadline readings.

**R2-F1** · P1 · defect · blocks readiness — Deferred recovery can write native state before the admitted mode returns
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1252`; acceptance: E3
- Trigger: World identity and native mode are lost together during disposal, then the original world returns first.
- Expected: Recovery verifies the applicable original mode, controllers and input context before restoring native time, settings or fixture state.
- Actual: On world loss, Cleanup2NativeDefaultScope.Release drops the local lease and clears TeardownNativeModeCurrent without retaining the mode for recovery. The shared infernal and overhaul phases also have no Kyton comparison object. Once MainCharacter returns, PollKytonModeRecovery can pass both optional checks, restore settings and time, retire actors and proceed to reset while Pause is still active. The overhaul control clears its Pause before settling the fixture. On the matched manual path, TryRetireKytonPulseMode can also write captured deltas before ContextCurrentForRecovery checks the admitted narrative and handler.
- Why it blocks / does not: An exact world identity can authorize native writes or a reset while another mode or UI still owns that world.
- Requested correction: Retain the mode information needed by shared-phase recovery after releasing local hooks. Separate private-token retirement from native state writes so each write follows its applicable ownership check.
- Requested evidence: In the shared or overhaul path, return the original MainCharacter while the foreign Pause survives a real recovery poll. Show unchanged settings and clock, zero fixture destruction or reset, and recovery after the admitted mode returns. For pending pulse deltas, verify that a still-foreign comparison context leaves them pending.

**R2-F2** · P2 · defect · blocks readiness — A mode-only interruption can advance the remaining actors
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs:223`; acceptance: E3
- Trigger: A native action pushes Pause during an interior manual pulse while world identity remains exact.
- Expected: The ordinary manual clock stops before its next native effect when a callback takes the mode away from the pulse.
- Actual: The check after TickOnUnit calls RequireKytonProfileWorld, which tests the bound world identity. A Pause pushed on the same Game with the same Player, area and MainCharacter passes it. Pulse can then call TickMovement and advance the next actor before its finally block discovers the changed stack. The refined negative control changes MainCharacter at the same time as Pause.
- Why it blocks / does not: The fixture can advance actions and movement while a foreign Pause is active. A later iterator refusal cannot undo those calls.
- Requested correction: Recheck the mode expected during the temporary pulse at native callback boundaries before further movement or actor progression.
- Requested evidence: Have the first ordinary native action push Pause with the original MainCharacter retained. Record zero subsequent movement, actor and presentation entries, the preserved foreign Pause and the enclosing refusal.

**R2-F3** · P2 · defect · blocks readiness — A late observation write can replace an already flushed result
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:654`; acceptance: E3
- Trigger: Stage 3 has published its terminal failure, then the separate late-entry receipt write fails.
- Expected: A failure recording a post-terminal observation preserves the published request outcome and is reported against the observation.
- Actual: The late observer’s finally block unpatches and writes kyton-late-entry.json outside its catch. A write exception escapes the Stage 3 poll’s finally into OnUpdate. Its outer handler calls CompleteStartupError and then Complete again. The _completed check applies only on entry to OnUpdate, and the second call bypasses the Kyton terminal-attempt counter.
- Why it blocks / does not: A failed auxiliary observation can overwrite the confirmed expiry result and its assertions with a startup error and produce a second completion.
- Requested correction: Contain late-observer release and publication failures at the post-terminal boundary. Preserve the first result and account for hook release even if the observation file cannot be written.
- Requested evidence: Make only kyton-late-entry.json unwritable during the expiry control. Verify one terminal completion, the original expiry result and assertions, released observation hooks and a separately reported evidence failure.

**R2-F4** · P2 · defect · blocks readiness — An unavailable summary also blocks the fallback JSON
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs:36842`; acceptance: E3
- Trigger: Writing runtime-summary.txt fails persistently while runtime-result.json remains writable.
- Expected: The writable structured ERROR result carries the initiating failure, assertions and the separate publication error.
- Actual: TryWriteEvidenceFailure calls RuntimeTestResultWriter.Write again. Both the normal and fallback calls write runtime-summary.txt before runtime-result.json. A persistent failure scoped to the summary therefore prevents either call from reaching the writable JSON destination.
- Why it blocks / does not: The guarded request can finish cleanup with no structured terminal result even though the destination for that result is writable.
- Requested correction: Allow the Kyton fallback to commit its structured result independently of the failed summary write. Preserve automatic-exit suppression and accurate delivery status.
- Requested evidence: Obstruct only runtime-summary.txt with the result destination writable. Inspect the final JSON for both causes and the original assertions, and confirm one fallback outcome.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The modal control records successful borrowed-Default release, pending settings, released local hooks, zero resets and zero foreign callbacks through a real recovery poll. The original settings, clock and references then settled after modal removal.
- **R1-F2** — `fix_verified` — The exact selected ability survived the recovery poll on the original handler and stack. Settings stayed pending and reset count stayed zero. Clearing the selection allowed recovery.
- **R1-F3** — `fix_rejected` — The ordinary action now raises the initiating refusal and stops later progression. The passing control gives the runner an intervening poll to retire the token before unpause. The earlier failing unpause order remains possible.
- **R1-F4** — `fix_rejected` — The same 6.0-second deadline was observed at elapsed times 0.453 and 6.040 seconds across setup. Post-flush replay occurred inside the expiry poll, and the profile-write control still probes during finalization.
- **R1-F5** — `fix_verified` — The waiter checks its entry lifetime before accessing the scene. The held registered waiter returned false after terminal publication, with unchanged request evidence, zero loads and one terminal attempt.
- **R1-F6** — `fix_verified` — The marker-failure run produced a confirmed fallback ERROR carrying the initiating setup exception, publication error and original assertions. It suppressed automatic exit and retained inert entry. R2-F4 identifies a separate failure before the fallback JSON writer is reached.
- **R1-F7** — `fix_verified` — The producer-bound strict validation and pinned compiler extracts, loader-profile hash, per-session transaction outcomes and copy retirements reconcile with the native records. The older 31-case and six-case receipts retain separate attribution.

#### Evidence assessment

- **Inspected:** The enrolled child mission, all seven pending findings and dispositions, the developer report, the foreground transcript guide, the controller receipt and the three applicable repository instruction files.; The repair from 05ff89578 to 903d9b482, including the native entry waiter, deadline, finalizer, terminal writer, manual clock, Default lease, matched iterator and shared recovery callers.; The original and refined native controls, strict-build and custody extracts, historical visual admissions, mesh and chain records, and the closer-lit daylight, warm-interior, walking and later daylight image pairs.
- **Executed verification:** The controller receipt records production compilation and 21/21 focused Sprint 34 tests passing at the exact candidate in 7.1 seconds.; I verified HEAD and the mission digest, ran git diff --check on the repair, and confirmed that only four evidence files changed after native producer ad1a7742e. The four displayed comparison images match their sidecar SHA-256 values. The seated mesh matches 566c80d6dc38a067bc4b750517be81313e6b1f97976dde9badcf9c42bf91208a. The Bearded Devil exports match frozen source 2cd9d699f.; I matched all 24 session records across the three closure producers to their package, compiler and packaged DLL, harness, guarded summary and copy-retirement receipts. Each producer records strict admission, 31 selected tests with zero failures and 15 pinned harness references. The runner and loader-configuration hashes match the snapshot. All four copies have retirement records and all 24 transactions report registry, save and installation restoration.; For inherited R3-F1, the replacement Player remained installed through cleanup. The record shows the original menu subscription restored, both private clones retired, both guards removed and zero native loads. The earlier control had restored the Player before cleanup.; For inherited R4-F2 and R5-F2, the ordinary interior step recorded one of two actors entering, zero subsequent movement ticks and zero iterator entries after MainCharacter changed. The same-world control recorded two action returns, two movement ticks, one iterator entry and a passing request.; The carried native records cover the queued outdoor target, attributable and unrelated scene effects, replacement-world daylight disposal and successful same-world teardown. The two unsuccessful first-correction observations remain recorded at producer 38210511f.
- **Source inspection only:** I traced same-world Pause through the actor loop, world loss through shared Default-lease disposal, and native delta restoration through the Stage 7 poll.; I traced a late receipt-write exception into OnUpdate’s outer error handler and an unavailable summary through both calls to RuntimeTestResultWriter.Write.
- **Required gaps:** Inherited R4-F1 has fixed-deadline evidence and a post-flush direct replay. Delivery after the expiry poll returns remains unobserved.; Inherited R5-F1 has a recorded profile-write failure and a separate confirmed marker-error fallback. The profile-failure replay and independent terminal-publication behavior remain open.; Inherited R5-F3 has passing modal and targeting recovery observations. Safe pulse-token retirement and shared-phase recovery still depend on the order in which the world and native mode return.
- **Limitations:** This was a read-only review. Native outcomes and compilation results come from the recorded runs at their stated producers. The foreground session supplied a controller gate receipt in place of its whole-session transcript.; The newly identified failure paths below are source findings. The retained failed native unpause demonstrates the consequence of exposing the private mode. The refined run exercised a different return order.

#### Summary

- **Delivered behavior:** The candidate preserves the seated face, four palm-owned chain regions and attributed visual comparisons. The repair retains interrupted settings, rejects stale waiter advances, preserves the entry deadline and carries the initiating error into the demonstrated marker-failure fallback.
- **Scope reviewed:** Final Kyton child acceptance E1–E3, the seven current dispositions, the six inherited E3 obligations and the runtime paths affected by the repair.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge whether the brow, nose and mouth read clearly enough at ordinary gameplay scale using the closer-lit daylight pair, warm interior and walking views.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.173.0`, thread `01a23ae4-daa7-7740-bd4a-4289691034b2`, duration 1155.8s, response sha256 `9153700efda0086b69611909f854f818e735e324094895396617b606746a26fa`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r02-52f972`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "903d9b482524371ece869d6df7fdffa69d61ad76",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 are supported. E3 remains open. A native unpause can still expose the request\u2019s controller-less Default mode, shared recovery can act while a foreign mode remains active, and evidence failures can suppress or overwrite a terminal result. The late-entry record also ends before the registered loader operation resumes.\n\n### Continuation for Codex\n\nExercise the ordinary pulse with Pause clearing before another recovery poll, and with Pause changing while MainCharacter stays current. Keep shared-phase settings, native time and fixture teardown pending until their original context is established. Observe late entry after the expiry poll returns and after the specified profile-write failure. Verify that an unavailable summary or late-observation file preserves one attributable terminal result. Use the child-specific guarded copy, qualify changed product bytes and the pinned harness, and retain both the intentional request failures and the separate restoration receipts. The existing art and capture producers already support the visual handoff.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt records production compilation and 21/21 focused Sprint 34 tests passing at the exact candidate in 7.1 seconds.",
      "I verified HEAD and the mission digest, ran git diff --check on the repair, and confirmed that only four evidence files changed after native producer ad1a7742e. The four displayed comparison images match their sidecar SHA-256 values. The seated mesh matches 566c80d6dc38a067bc4b750517be81313e6b1f97976dde9badcf9c42bf91208a. The Bearded Devil exports match frozen source 2cd9d699f.",
      "I matched all 24 session records across the three closure producers to their package, compiler and packaged DLL, harness, guarded summary and copy-retirement receipts. Each producer records strict admission, 31 selected tests with zero failures and 15 pinned harness references. The runner and loader-configuration hashes match the snapshot. All four copies have retirement records and all 24 transactions report registry, save and installation restoration.",
      "For inherited R3-F1, the replacement Player remained installed through cleanup. The record shows the original menu subscription restored, both private clones retired, both guards removed and zero native loads. The earlier control had restored the Player before cleanup.",
      "For inherited R4-F2 and R5-F2, the ordinary interior step recorded one of two actors entering, zero subsequent movement ticks and zero iterator entries after MainCharacter changed. The same-world control recorded two action returns, two movement ticks, one iterator entry and a passing request.",
      "The carried native records cover the queued outdoor target, attributable and unrelated scene effects, replacement-world daylight disposal and successful same-world teardown. The two unsuccessful first-correction observations remain recorded at producer 38210511f."
    ],
    "inspected": [
      "The enrolled child mission, all seven pending findings and dispositions, the developer report, the foreground transcript guide, the controller receipt and the three applicable repository instruction files.",
      "The repair from 05ff89578 to 903d9b482, including the native entry waiter, deadline, finalizer, terminal writer, manual clock, Default lease, matched iterator and shared recovery callers.",
      "The original and refined native controls, strict-build and custody extracts, historical visual admissions, mesh and chain records, and the closer-lit daylight, warm-interior, walking and later daylight image pairs."
    ],
    "limitations": [
      "This was a read-only review. Native outcomes and compilation results come from the recorded runs at their stated producers. The foreground session supplied a controller gate receipt in place of its whole-session transcript.",
      "The newly identified failure paths below are source findings. The retained failed native unpause demonstrates the consequence of exposing the private mode. The refined run exercised a different return order."
    ],
    "required_gaps": [
      "Inherited R4-F1 has fixed-deadline evidence and a post-flush direct replay. Delivery after the expiry poll returns remains unobserved.",
      "Inherited R5-F1 has a recorded profile-write failure and a separate confirmed marker-error fallback. The profile-failure replay and independent terminal-publication behavior remain open.",
      "Inherited R5-F3 has passing modal and targeting recovery observations. Safe pulse-token retirement and shared-phase recovery still depend on the order in which the world and native mode return."
    ],
    "source_inspection_only": [
      "I traced same-world Pause through the actor loop, world loss through shared Default-lease disposal, and native delta restoration through the Stage 7 poll.",
      "I traced a late receipt-write exception into OnUpdate\u2019s outer error handler and an unavailable summary through both calls to RuntimeTestResultWriter.Write."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "TryRetireKytonPulseMode refuses retirement while MainCharacter is substituted and permits removal beneath Pause only from a later recovery poll. The refined control restores MainCharacter, waits for that poll to remove the token, and then clears Pause. A native caller can clear Pause earlier. The retained first-correction run already encountered a NullReferenceException when unpausing with the empty Default immediately underneath.",
      "blocking_rationale": "Native unpause can try to install controllers from the request\u2019s empty mode. The production path cannot require an unrelated caller to wait for the runner\u2019s next poll.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the manual pulse unwinds, the foreign owner can release Pause safely. The request preserves the foreign stack order, the initiating refusal and deferred native settings.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs",
        "line": 294
      },
      "priority": "P2",
      "requested_correction": "Make retirement of the exact private token safe across the native unpause ordering. Keep writes to native time and settings subject to original-context ownership.",
      "requested_evidence": "Use the ordinary interior action boundary. Release the foreign Pause before another recovery poll can run, with MainCharacter still substituted or restored in that same callback. Record the native controller outcome, exact surviving stack, original refusal, zero later progression and eventual settings recovery.",
      "title": "Native unpause can still expose the temporary Default mode",
      "trigger": "An early native action replaces MainCharacter and pushes Pause. Pause clears before Stage 7 has retired the private mode."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The fixed six-second handoff observation is valid. For poll expiry, ObserveKytonEntryAfterTerminal directly invokes the saved delegate inside the poll\u2019s finally block, while the waiter is still registered. It removes the load observer before the loader resumes. The profile-write-failure control still probes only while _kytonFinalizing is true. The marker-failure replay exercises a different publication path.",
      "blocking_rationale": "The records establish an inert direct call after flush. They leave the requested post-poll delivery and the later callback following the profile-file failure unobserved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The registered completion crosses the completed Stage 3 poll and is observed on late delivery. The bounded profile-write failure also retains one terminal result through a later callback.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 481
      },
      "priority": "P2",
      "requested_correction": "Keep the independent load observation through delivery after the expiry poll returns. Observe the profile-write-failure callback after its confirmed terminal publication.",
      "requested_evidence": "Record poll return, confirmed terminal result, late callback delivery, native load and completion counts, and final hook removal in order. Retain the existing before-setup and handoff deadline readings.",
      "title": "Late delivery is observed before the expiry poll returns",
      "trigger": "The poll-expiry and profile-write-failure records are used to close inherited R4-F1 and R5-F1."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "On world loss, Cleanup2NativeDefaultScope.Release drops the local lease and clears TeardownNativeModeCurrent without retaining the mode for recovery. The shared infernal and overhaul phases also have no Kyton comparison object. Once MainCharacter returns, PollKytonModeRecovery can pass both optional checks, restore settings and time, retire actors and proceed to reset while Pause is still active. The overhaul control clears its Pause before settling the fixture. On the matched manual path, TryRetireKytonPulseMode can also write captured deltas before ContextCurrentForRecovery checks the admitted narrative and handler.",
      "blocking_rationale": "An exact world identity can authorize native writes or a reset while another mode or UI still owns that world.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recovery verifies the applicable original mode, controllers and input context before restoring native time, settings or fixture state.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1252
      },
      "priority": "P1",
      "requested_correction": "Retain the mode information needed by shared-phase recovery after releasing local hooks. Separate private-token retirement from native state writes so each write follows its applicable ownership check.",
      "requested_evidence": "In the shared or overhaul path, return the original MainCharacter while the foreign Pause survives a real recovery poll. Show unchanged settings and clock, zero fixture destruction or reset, and recovery after the admitted mode returns. For pending pulse deltas, verify that a still-foreign comparison context leaves them pending.",
      "title": "Deferred recovery can write native state before the admitted mode returns",
      "trigger": "World identity and native mode are lost together during disposal, then the original world returns first."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The check after TickOnUnit calls RequireKytonProfileWorld, which tests the bound world identity. A Pause pushed on the same Game with the same Player, area and MainCharacter passes it. Pulse can then call TickMovement and advance the next actor before its finally block discovers the changed stack. The refined negative control changes MainCharacter at the same time as Pause.",
      "blocking_rationale": "The fixture can advance actions and movement while a foreign Pause is active. A later iterator refusal cannot undo those calls.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The ordinary manual clock stops before its next native effect when a callback takes the mode away from the pulse.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs",
        "line": 223
      },
      "priority": "P2",
      "requested_correction": "Recheck the mode expected during the temporary pulse at native callback boundaries before further movement or actor progression.",
      "requested_evidence": "Have the first ordinary native action push Pause with the original MainCharacter retained. Record zero subsequent movement, actor and presentation entries, the preserved foreign Pause and the enclosing refusal.",
      "title": "A mode-only interruption can advance the remaining actors",
      "trigger": "A native action pushes Pause during an interior manual pulse while world identity remains exact."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The late observer\u2019s finally block unpatches and writes kyton-late-entry.json outside its catch. A write exception escapes the Stage 3 poll\u2019s finally into OnUpdate. Its outer handler calls CompleteStartupError and then Complete again. The _completed check applies only on entry to OnUpdate, and the second call bypasses the Kyton terminal-attempt counter.",
      "blocking_rationale": "A failed auxiliary observation can overwrite the confirmed expiry result and its assertions with a startup error and produce a second completion.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A failure recording a post-terminal observation preserves the published request outcome and is reported against the observation.",
      "id": "R2-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 654
      },
      "priority": "P2",
      "requested_correction": "Contain late-observer release and publication failures at the post-terminal boundary. Preserve the first result and account for hook release even if the observation file cannot be written.",
      "requested_evidence": "Make only kyton-late-entry.json unwritable during the expiry control. Verify one terminal completion, the original expiry result and assertions, released observation hooks and a separately reported evidence failure.",
      "title": "A late observation write can replace an already flushed result",
      "trigger": "Stage 3 has published its terminal failure, then the separate late-entry receipt write fails."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "TryWriteEvidenceFailure calls RuntimeTestResultWriter.Write again. Both the normal and fallback calls write runtime-summary.txt before runtime-result.json. A persistent failure scoped to the summary therefore prevents either call from reaching the writable JSON destination.",
      "blocking_rationale": "The guarded request can finish cleanup with no structured terminal result even though the destination for that result is writable.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The writable structured ERROR result carries the initiating failure, assertions and the separate publication error.",
      "id": "R2-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs",
        "line": 36842
      },
      "priority": "P2",
      "requested_correction": "Allow the Kyton fallback to commit its structured result independently of the failed summary write. Preserve automatic-exit suppression and accurate delivery status.",
      "requested_evidence": "Obstruct only runtime-summary.txt with the result destination writable. Inspect the final JSON for both causes and the original assertions, and confirm one fallback outcome.",
      "title": "An unavailable summary also blocks the fallback JSON",
      "trigger": "Writing runtime-summary.txt fails persistently while runtime-result.json remains writable."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The modal control records successful borrowed-Default release, pending settings, released local hooks, zero resets and zero foreign callbacks through a real recovery poll. The original settings, clock and references then settled after modal removal."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The exact selected ability survived the recovery poll on the original handler and stack. Settings stayed pending and reset count stayed zero. Clearing the selection allowed recovery."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The ordinary action now raises the initiating refusal and stops later progression. The passing control gives the runner an intervening poll to retire the token before unpause. The earlier failing unpause order remains possible."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F4",
      "rationale": "The same 6.0-second deadline was observed at elapsed times 0.453 and 6.040 seconds across setup. Post-flush replay occurred inside the expiry poll, and the profile-write control still probes during finalization."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The waiter checks its entry lifetime before accessing the scene. The held registered waiter returned false after terminal publication, with unchanged request evidence, zero loads and one terminal attempt."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The marker-failure run produced a confirmed fallback ERROR carrying the initiating setup exception, publication error and original assertions. It suppressed automatic exit and retained inert entry. R2-F4 identifies a separate failure before the fallback JSON writer is reached."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The producer-bound strict validation and pinned compiler extracts, loader-profile hash, per-session transaction outcomes and copy retirements reconcile with the native records. The older 31-case and six-case receipts retain separate attribution."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r02-52f972",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the seated face, four palm-owned chain regions and attributed visual comparisons. The repair retains interrupted settings, rejects stale waiter advances, preserves the entry deadline and carries the initiating error into the demonstrated marker-failure fallback.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the brow, nose and mouth read clearly enough at ordinary gameplay scale using the closer-lit daylight pair, warm interior and walking views."
    ],
    "scope_reviewed": "Final Kyton child acceptance E1\u2013E3, the seven current dispositions, the six inherited E3 obligations and the runtime paths affected by the repair.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
