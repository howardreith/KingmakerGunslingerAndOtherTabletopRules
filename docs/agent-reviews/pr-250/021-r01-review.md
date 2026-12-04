<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r01-review part=1/1 sha256=f6fc2d101d2e19b2b28c3a2dbd24256e6acf1cd7705ba47a22b6139de274a3de -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `05ff89578d`

**Decision:** `changes_required` — E1 and E2 are supported. The seated face preserves the original geometry and four chain regions, and the visual comparisons retain their producer identities. E3 remains open. The runner can discard pending settings, restore them while foreign input is active, and leave its temporary clock mode on the native stack. The entry controls also deliver their stale callbacks before the terminal result is written.

### Continuation for Codex

Retain pending settings independently of the native Default lease and verify the original input context before rollback. Exercise a native pause while the manual pulse still owns its temporary mode. Keep the entry deadline fixed through observer setup and carry an outstanding callback past confirmed terminal delivery. Preserve the initiating error through the final evidence-writing path. Use the bounded Kyton controls in the child-specific copy, qualify changed product bytes, and supply the retained build and copy-restoration receipts. Preserve the expected failed requests and the original visual campaign.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — A comparison interruption can discard the pending settings rollback
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1082`; acceptance: E3
- Trigger: Foreign UI interrupts a matched observation while the original world remains loaded and the native Default lease can release normally.
- Expected: Every outstanding settings restoration survives iterator disposal until the admitted context returns or the runner reports the obligation as unresolved.
- Actual: ReviewSprint32 leaves RestoreSprint32Settings pending after the comparison records an interruption. CleanupSprint25NativeReview retains the fixture only when _kytonNativeDefaultRecovery is set. A modal can invalidate the comparison while NativeRollbackAllowed still permits lease release. Cleanup then drops the fixture, records a failed restoration and lets BeginSummoningProfileReset proceed without the settings callback.
- Why it blocks / does not: The runner can reset the world while request-modified PauseOnEngagement and EnableTurnBasedMode values are still in effect.
- Requested correction: Retain the fixture and applicable clock whenever captured settings remain pending. Make ordinary reset account for that obligation independently of whether releasing Default required a retry.
- Requested evidence: Interrupt the matched iterator with a foreign modal that leaves the native mode stack intact. Show the failed request, released local hooks, pending settings across cleanup, and restoration after the original context returns.

**R1-F2** · P1 · defect · blocks readiness — A matching Default stack can authorize rollback with foreign targeting still active
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs:263`; acceptance: E3
- Trigger: A selected ability survives disposal while the borrowed Default stack and controller objects retain their original identities.
- Expected: Recovery re-establishes the admitted input state before any settings, fixture or world reset writes.
- Actual: Release defers rollback when SelectedAbilityHandler.Ability is non-null. On the next recovery poll, a borrowed Default already satisfies NativeIntakeModeCurrent. That branch skips NativeRollbackAllowed, and KytonOriginalContextCurrent checks world, stack, counts, controllers and tick timing without checking the active selection. The caller can then restore settings, retire actors and reset the world.
- Why it blocks / does not: Recovery can act in the same foreign targeting context that caused disposal to refuse rollback.
- Requested correction: Recheck the applicable input and UI ownership predicates even when the stack and controller references already match intake.
- Requested evidence: Hold a selected ability on the original handler through an actual recovery poll. Record the preserved selection, pending settings and zero resets, followed by recovery after the selection clears.

**R1-F3** · P2 · defect · blocks readiness — A native pause during a manual pulse can strand the temporary Default mode
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs:236`; acceptance: E3
- Trigger: A native action changes MainCharacter and pushes Pause while the manual clock’s temporary mode is still on the stack.
- Expected: The interrupted pulse stops actor progression, preserves the foreign pause and stack order, and accounts for its own temporary mode through safe retirement.
- Actual: Pulse throws on a changed stack before modes.Pop(). If a native Pause sits above _tickMode, the private mode stays underneath it and the finally exception replaces the initiating refusal. Clock disposal has no path to retire that token. The matched control sets IsPaused only after modes.Pop(), and its control-only startup branch skips the first iterator dispatch that ordinarily acquires the daylight lease.
- Why it blocks / does not: Removing the foreign pause can expose the request’s synthetic Default mode. The recorded pause-preservation observation bypasses this ordering.
- Requested correction: Keep ownership of the exact temporary mode through interrupted unwind and retain the initiating failure. Exercise the substitution at a point where the ordinary matched iterator takes a manual pulse.
- Requested evidence: Have the early native action establish the replacement and pause before it returns. Record zero later movement and iterator entries, the foreign stack order, retirement of the exact private token after safe recovery, and the corresponding same-world progression.

**R1-F4** · P2 · evidence_gap · blocks readiness — The entry controls do not establish the required deadline and delivery order
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:776`; acceptance: E3
- Trigger: The entry-poll-expiry, entry-handoff-deadline or entry-finalization-write-failure record is used to qualify late entry.
- Expected: A fixed entry deadline expires across observer setup. A separate outstanding completion is delivered after the expiry poll has finished and its single terminal result is confirmed.
- Actual: Both deadline controls assign _kytonEntryDeadline from the current elapsed time. The poll control holds an inner action after the loader callback has entered. FinishKytonNativeProfile calls that action before Complete, while _kytonFinalizing is true and the native-load observer has already been disposed. The profile-write control also probes the callback only during finalization.
- Why it blocks / does not: These observations cannot distinguish a restarted entry clock from a preserved budget or establish what a callback does after the request has delivered its result.
- Requested correction: Keep the admitted deadline fixed for the deciding observation. Exercise late delivery outside the finalizer with native load observation covering that delivery.
- Requested evidence: Record the same deadline and elapsed readings before setup and at handoff. For poll expiry, record terminal flush before late delivery, zero additional completions and native loads, and final hook release.

**R1-F5** · P2 · defect · blocks readiness — The base-scene waiter can keep running after entry expiry
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:615`; acceptance: E3
- Trigger: The Stage 3 poll expires while the registered base-scene iterator is still waiting for readiness.
- Expected: A queued Kyton base-scene wait becomes inert when its entry closes, with the Stage 3 failure preserved as the terminal outcome.
- Actual: AwaitSummoningProfileBaseScene is registered with LoadingProcess and never checks the entry token or terminal state. A subsequent MoveNext still reads the live scene, updates request evidence and can throw its own TimeoutException into the native loader after Stage 3 has closed the request.
- Why it blocks / does not: Invalidating the completion delegate leaves another request-owned part of the same native loading operation active.
- Requested correction: Bind the Kyton wait iterator to its entry lifetime and let a stale advance end without updating the closed request or throwing into LoadingProcess.
- Requested evidence: Hold the registered waiter before base readiness, let Stage 3 expire, then advance the waiter. Show clean retirement, one terminal result and zero native world loads.

**R1-F6** · P2 · defect · blocks readiness — Terminal publication failure can replace the initiating Kyton error
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:827`; acceptance: E3
- Trigger: A separate terminal evidence write fails after fixture cleanup while the result file can still be written.
- Expected: Callback invalidation remains permanent, confirmed delivery is tracked separately from an attempt, and a writable terminal error result preserves the initiating failure alongside publication errors.
- Actual: _kytonResultDeliveries is incremented before Complete. The later _kytonResultDelivered check only logs. If the terminal trace or flush-marker write fails while runtime-result.json remains writable, Complete calls TryWriteEvidenceFailure, which creates a fresh result with the write exception and drops the initiating failure and cleanup assertions.
- Why it blocks / does not: The final artifact can lose the cause of the failed request while the Kyton finalizer treats its delivery attempt as conclusive.
- Requested correction: Carry the accumulated Kyton failure into the terminal fallback and record the actual publication outcome. Preserve the existing suppression of automatic exit when evidence cannot be verified.
- Requested evidence: Use a bounded terminal trace or marker failure with a writable result destination. Inspect the resulting artifact for both causes, released resources and inert later entry.

**R1-F7** · P2 · evidence_gap · blocks readiness — Current qualification and disposable-copy outcomes are missing from the review evidence
- Location: `docs/evidence/tabletop-followup-s4/kyton/native-kyton-closure.json:24`; acceptance: E3
- Trigger: The 11 native records are used to close qualification and restoration for producer 50c215166.
- Expected: The current record exposes the producer-bound strict admission, full pinned harness compilation, exact loader profile, enclosing transaction verdicts and final disposition of each isolated copy.
- Actual: The current extract records package, DLL, harness, runner and fixture hashes and the protected-host observations. It gives two copy-cleanup digests without the copy outcomes, and loaded UMM/Harmony hashes without the loader-profile digest. The supplied controller receipt covers the focused gate. The strict build and fresh pinned harness compilation at 50c215166 are described in the developer report, while the inspectable compiler and strict-build receipts belong to older producers.
- Why it blocks / does not: The mission expressly requires attributable qualification and separate proof of the child-copy restoration. A loaded DLL hash cannot establish when it was compiled or how the copy transaction ended.
- Requested correction: Attach sanitized extracts from the retained producer and custody receipts, keyed to these sessions and digests. Attribute available older logs to their original runs.
- Requested evidence: Include strict validator and selected-test results, the harness compiler receipt with reference hashes, the loader-profile hash, and each copy’s guarded transaction and retirement outcome. Existing receipts suffice for historical checks.

#### Evidence assessment

- **Inspected:** The enrolled E1–E3 mission, repository instructions, validation policy, review workflow, controller inputs, predecessor round-five decision and feature diff from 832fdac4a3128a7b926ed1222acade78030f5a97.; The shared generator, export and atlas records, closer-lit and later daylight pairs, warm-interior and walking pairs, native chain-contact evidence and visual review packet.; Menu entry and loader callbacks, terminal writing, matched pulse and iterator dispatch, native Default lease disposal, deferred settings recovery, and the affected infernal and overhaul callers.
- **Executed verification:** The controller receipt confirms production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passing at 05ff89578d45625415fcca64e49d1213ed9275a0 in 23.8 seconds.; Read-only comparison with the launch mesh confirmed exact prefixes for positions, normals, UVs, triangles and weights, four identical chain tables, and 186 additional vertices rigidly weighted to Head. Both infernal creatures’ export hashes matched their pins. All four displayed comparison PNGs matched their sidecars.; The 11 current native records identify producer 50c21516619ea0c51c6ff1224b2591749ed988c0, package 795f17481c4e9f16863913b15b76db5229516273c27cd2d23bb92ba828a53579 and DLL 3830c2f1dad2c86f69a47489aeca99cb8adb41d398f85402f16c3f54433192c8. Two same-world requests passed and nine negative requests failed. All 11 report registry restoration, an unchanged installation and 95 protected saves. Git confirms that only evidence and the status register changed after this producer.; Inherited R3-F1 is verified. The earlier controls reinstated the original Player before cleanup or kept it throughout. The new record holds a distinct Player through cleanup of the surviving admitted menu, with zero native loads, subscription restored, both clones retired and both observers released.; Inherited R5-F2 is verified for actor progression. The first native action changed MainCharacter with the old anchor still in the party. One of two actors entered, no movement followed and execution failed. The same-world control recorded two actions and two movements.; The retained queue and residual controls record exact target withdrawal, preservation of unrelated entries and the enclosing scene difference. The current replacement-world daylight control records zero foreign destroyer ticks, a preserved pending reference and a failed fixture verdict. Its same-world counterpart records successful retirement.
- **Source inspection only:** The ordinary dispatch path starts the area-load clock after the final ownership and deadline check. The unrelated manual-clock caller retains its no-argument Pulse path.; The frozen Bearded Devil source has no competing change to the shared generator or either Bearded Devil export. The current harness source tree matches the tree in the historical deterministic compiler receipt.
- **Required gaps:** Inherited R4-F1 is partially verified. Production rechecks entry ownership immediately before native handoff. The controls shorten the deadline at the observation point and deliver the held action inside finalization. R1-F4 and R1-F5 cover the remaining ordering and outstanding-wait issues.; Inherited R5-F1 is partially verified. The profile-path write failure retained the initiating error, released the resources and flushed one failed result. Post-delivery callback behavior and cause preservation through terminal publication remain open under R1-F4 and R1-F6.; Inherited R4-F2 is partially verified. The shared outer step counted zero iterator entries after replacement and one in the positive control. The control changes startup scheduling and introduces the foreign pause after the temporary mode has been removed. R1-F3 covers the exposed unwind path.; Inherited R5-F3 is partially verified. The Pause-through-disposal run retained the failed fixture verdict, released local hooks and recovered the captured settings after Pause was removed. R1-F1 and R1-F2 identify ordinary paths that lose the recovery action or authorize it too early.; Current strict-build, pinned harness compilation, loader-profile and isolated-copy closure evidence remains incomplete under R1-F7.
- **Limitations:** This was a read-only review. Native observations come from the retained session extracts. The controller supplied the exact-candidate focused gate receipt and withheld the mixed foreground transcript.; The earlier visual, queue, residual and build observations retain their original producer identities. The current native runs cover the selected cleanup controls.

#### Summary

- **Delivered behavior:** The seated Head-bound face, four palm-owned chain regions and attributed visual comparisons are preserved. The candidate restores the surviving menu under Player replacement and stops later actor and movement ticks after the observed MainCharacter substitution.
- **Scope reviewed:** Final Kyton child acceptance E1–E3 on draft PR #250, including the six inherited predecessor obligations, current native controls and affected shared runtime paths.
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

Codex CLI `0.173.0`, thread `01a23a8f-93a3-7002-85d7-751a08c6d389`, duration 1009.7s, response sha256 `7334bd2c52b9bf6f570e13f00657f9dacf0f48e0313e6745f9f3c411c73147b5`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r01-a34805`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "05ff89578d45625415fcca64e49d1213ed9275a0",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 are supported. The seated face preserves the original geometry and four chain regions, and the visual comparisons retain their producer identities. E3 remains open. The runner can discard pending settings, restore them while foreign input is active, and leave its temporary clock mode on the native stack. The entry controls also deliver their stale callbacks before the terminal result is written.\n\n### Continuation for Codex\n\nRetain pending settings independently of the native Default lease and verify the original input context before rollback. Exercise a native pause while the manual pulse still owns its temporary mode. Keep the entry deadline fixed through observer setup and carry an outstanding callback past confirmed terminal delivery. Preserve the initiating error through the final evidence-writing path. Use the bounded Kyton controls in the child-specific copy, qualify changed product bytes, and supply the retained build and copy-restoration receipts. Preserve the expected failed requests and the original visual campaign.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt confirms production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passing at 05ff89578d45625415fcca64e49d1213ed9275a0 in 23.8 seconds.",
      "Read-only comparison with the launch mesh confirmed exact prefixes for positions, normals, UVs, triangles and weights, four identical chain tables, and 186 additional vertices rigidly weighted to Head. Both infernal creatures\u2019 export hashes matched their pins. All four displayed comparison PNGs matched their sidecars.",
      "The 11 current native records identify producer 50c21516619ea0c51c6ff1224b2591749ed988c0, package 795f17481c4e9f16863913b15b76db5229516273c27cd2d23bb92ba828a53579 and DLL 3830c2f1dad2c86f69a47489aeca99cb8adb41d398f85402f16c3f54433192c8. Two same-world requests passed and nine negative requests failed. All 11 report registry restoration, an unchanged installation and 95 protected saves. Git confirms that only evidence and the status register changed after this producer.",
      "Inherited R3-F1 is verified. The earlier controls reinstated the original Player before cleanup or kept it throughout. The new record holds a distinct Player through cleanup of the surviving admitted menu, with zero native loads, subscription restored, both clones retired and both observers released.",
      "Inherited R5-F2 is verified for actor progression. The first native action changed MainCharacter with the old anchor still in the party. One of two actors entered, no movement followed and execution failed. The same-world control recorded two actions and two movements.",
      "The retained queue and residual controls record exact target withdrawal, preservation of unrelated entries and the enclosing scene difference. The current replacement-world daylight control records zero foreign destroyer ticks, a preserved pending reference and a failed fixture verdict. Its same-world counterpart records successful retirement."
    ],
    "inspected": [
      "The enrolled E1\u2013E3 mission, repository instructions, validation policy, review workflow, controller inputs, predecessor round-five decision and feature diff from 832fdac4a3128a7b926ed1222acade78030f5a97.",
      "The shared generator, export and atlas records, closer-lit and later daylight pairs, warm-interior and walking pairs, native chain-contact evidence and visual review packet.",
      "Menu entry and loader callbacks, terminal writing, matched pulse and iterator dispatch, native Default lease disposal, deferred settings recovery, and the affected infernal and overhaul callers."
    ],
    "limitations": [
      "This was a read-only review. Native observations come from the retained session extracts. The controller supplied the exact-candidate focused gate receipt and withheld the mixed foreground transcript.",
      "The earlier visual, queue, residual and build observations retain their original producer identities. The current native runs cover the selected cleanup controls."
    ],
    "required_gaps": [
      "Inherited R4-F1 is partially verified. Production rechecks entry ownership immediately before native handoff. The controls shorten the deadline at the observation point and deliver the held action inside finalization. R1-F4 and R1-F5 cover the remaining ordering and outstanding-wait issues.",
      "Inherited R5-F1 is partially verified. The profile-path write failure retained the initiating error, released the resources and flushed one failed result. Post-delivery callback behavior and cause preservation through terminal publication remain open under R1-F4 and R1-F6.",
      "Inherited R4-F2 is partially verified. The shared outer step counted zero iterator entries after replacement and one in the positive control. The control changes startup scheduling and introduces the foreign pause after the temporary mode has been removed. R1-F3 covers the exposed unwind path.",
      "Inherited R5-F3 is partially verified. The Pause-through-disposal run retained the failed fixture verdict, released local hooks and recovered the captured settings after Pause was removed. R1-F1 and R1-F2 identify ordinary paths that lose the recovery action or authorize it too early.",
      "Current strict-build, pinned harness compilation, loader-profile and isolated-copy closure evidence remains incomplete under R1-F7."
    ],
    "source_inspection_only": [
      "The ordinary dispatch path starts the area-load clock after the final ownership and deadline check. The unrelated manual-clock caller retains its no-argument Pulse path.",
      "The frozen Bearded Devil source has no competing change to the shared generator or either Bearded Devil export. The current harness source tree matches the tree in the historical deterministic compiler receipt."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "ReviewSprint32 leaves RestoreSprint32Settings pending after the comparison records an interruption. CleanupSprint25NativeReview retains the fixture only when _kytonNativeDefaultRecovery is set. A modal can invalidate the comparison while NativeRollbackAllowed still permits lease release. Cleanup then drops the fixture, records a failed restoration and lets BeginSummoningProfileReset proceed without the settings callback.",
      "blocking_rationale": "The runner can reset the world while request-modified PauseOnEngagement and EnableTurnBasedMode values are still in effect.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every outstanding settings restoration survives iterator disposal until the admitted context returns or the runner reports the obligation as unresolved.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1082
      },
      "priority": "P1",
      "requested_correction": "Retain the fixture and applicable clock whenever captured settings remain pending. Make ordinary reset account for that obligation independently of whether releasing Default required a retry.",
      "requested_evidence": "Interrupt the matched iterator with a foreign modal that leaves the native mode stack intact. Show the failed request, released local hooks, pending settings across cleanup, and restoration after the original context returns.",
      "title": "A comparison interruption can discard the pending settings rollback",
      "trigger": "Foreign UI interrupts a matched observation while the original world remains loaded and the native Default lease can release normally."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Release defers rollback when SelectedAbilityHandler.Ability is non-null. On the next recovery poll, a borrowed Default already satisfies NativeIntakeModeCurrent. That branch skips NativeRollbackAllowed, and KytonOriginalContextCurrent checks world, stack, counts, controllers and tick timing without checking the active selection. The caller can then restore settings, retire actors and reset the world.",
      "blocking_rationale": "Recovery can act in the same foreign targeting context that caused disposal to refuse rollback.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recovery re-establishes the admitted input state before any settings, fixture or world reset writes.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs",
        "line": 263
      },
      "priority": "P1",
      "requested_correction": "Recheck the applicable input and UI ownership predicates even when the stack and controller references already match intake.",
      "requested_evidence": "Hold a selected ability on the original handler through an actual recovery poll. Record the preserved selection, pending settings and zero resets, followed by recovery after the selection clears.",
      "title": "A matching Default stack can authorize rollback with foreign targeting still active",
      "trigger": "A selected ability survives disposal while the borrowed Default stack and controller objects retain their original identities."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Pulse throws on a changed stack before modes.Pop(). If a native Pause sits above _tickMode, the private mode stays underneath it and the finally exception replaces the initiating refusal. Clock disposal has no path to retire that token. The matched control sets IsPaused only after modes.Pop(), and its control-only startup branch skips the first iterator dispatch that ordinarily acquires the daylight lease.",
      "blocking_rationale": "Removing the foreign pause can expose the request\u2019s synthetic Default mode. The recorded pause-preservation observation bypasses this ordering.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The interrupted pulse stops actor progression, preserves the foreign pause and stack order, and accounts for its own temporary mode through safe retirement.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs",
        "line": 236
      },
      "priority": "P2",
      "requested_correction": "Keep ownership of the exact temporary mode through interrupted unwind and retain the initiating failure. Exercise the substitution at a point where the ordinary matched iterator takes a manual pulse.",
      "requested_evidence": "Have the early native action establish the replacement and pause before it returns. Record zero later movement and iterator entries, the foreign stack order, retirement of the exact private token after safe recovery, and the corresponding same-world progression.",
      "title": "A native pause during a manual pulse can strand the temporary Default mode",
      "trigger": "A native action changes MainCharacter and pushes Pause while the manual clock\u2019s temporary mode is still on the stack."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Both deadline controls assign _kytonEntryDeadline from the current elapsed time. The poll control holds an inner action after the loader callback has entered. FinishKytonNativeProfile calls that action before Complete, while _kytonFinalizing is true and the native-load observer has already been disposed. The profile-write control also probes the callback only during finalization.",
      "blocking_rationale": "These observations cannot distinguish a restarted entry clock from a preserved budget or establish what a callback does after the request has delivered its result.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A fixed entry deadline expires across observer setup. A separate outstanding completion is delivered after the expiry poll has finished and its single terminal result is confirmed.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 776
      },
      "priority": "P2",
      "requested_correction": "Keep the admitted deadline fixed for the deciding observation. Exercise late delivery outside the finalizer with native load observation covering that delivery.",
      "requested_evidence": "Record the same deadline and elapsed readings before setup and at handoff. For poll expiry, record terminal flush before late delivery, zero additional completions and native loads, and final hook release.",
      "title": "The entry controls do not establish the required deadline and delivery order",
      "trigger": "The entry-poll-expiry, entry-handoff-deadline or entry-finalization-write-failure record is used to qualify late entry."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "AwaitSummoningProfileBaseScene is registered with LoadingProcess and never checks the entry token or terminal state. A subsequent MoveNext still reads the live scene, updates request evidence and can throw its own TimeoutException into the native loader after Stage 3 has closed the request.",
      "blocking_rationale": "Invalidating the completion delegate leaves another request-owned part of the same native loading operation active.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A queued Kyton base-scene wait becomes inert when its entry closes, with the Stage 3 failure preserved as the terminal outcome.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 615
      },
      "priority": "P2",
      "requested_correction": "Bind the Kyton wait iterator to its entry lifetime and let a stale advance end without updating the closed request or throwing into LoadingProcess.",
      "requested_evidence": "Hold the registered waiter before base readiness, let Stage 3 expire, then advance the waiter. Show clean retirement, one terminal result and zero native world loads.",
      "title": "The base-scene waiter can keep running after entry expiry",
      "trigger": "The Stage 3 poll expires while the registered base-scene iterator is still waiting for readiness."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "_kytonResultDeliveries is incremented before Complete. The later _kytonResultDelivered check only logs. If the terminal trace or flush-marker write fails while runtime-result.json remains writable, Complete calls TryWriteEvidenceFailure, which creates a fresh result with the write exception and drops the initiating failure and cleanup assertions.",
      "blocking_rationale": "The final artifact can lose the cause of the failed request while the Kyton finalizer treats its delivery attempt as conclusive.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Callback invalidation remains permanent, confirmed delivery is tracked separately from an attempt, and a writable terminal error result preserves the initiating failure alongside publication errors.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 827
      },
      "priority": "P2",
      "requested_correction": "Carry the accumulated Kyton failure into the terminal fallback and record the actual publication outcome. Preserve the existing suppression of automatic exit when evidence cannot be verified.",
      "requested_evidence": "Use a bounded terminal trace or marker failure with a writable result destination. Inspect the resulting artifact for both causes, released resources and inert later entry.",
      "title": "Terminal publication failure can replace the initiating Kyton error",
      "trigger": "A separate terminal evidence write fails after fixture cleanup while the result file can still be written."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The current extract records package, DLL, harness, runner and fixture hashes and the protected-host observations. It gives two copy-cleanup digests without the copy outcomes, and loaded UMM/Harmony hashes without the loader-profile digest. The supplied controller receipt covers the focused gate. The strict build and fresh pinned harness compilation at 50c215166 are described in the developer report, while the inspectable compiler and strict-build receipts belong to older producers.",
      "blocking_rationale": "The mission expressly requires attributable qualification and separate proof of the child-copy restoration. A loaded DLL hash cannot establish when it was compiled or how the copy transaction ended.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The current record exposes the producer-bound strict admission, full pinned harness compilation, exact loader profile, enclosing transaction verdicts and final disposition of each isolated copy.",
      "id": "R1-F7",
      "location": {
        "file": "docs/evidence/tabletop-followup-s4/kyton/native-kyton-closure.json",
        "line": 24
      },
      "priority": "P2",
      "requested_correction": "Attach sanitized extracts from the retained producer and custody receipts, keyed to these sessions and digests. Attribute available older logs to their original runs.",
      "requested_evidence": "Include strict validator and selected-test results, the harness compiler receipt with reference hashes, the loader-profile hash, and each copy\u2019s guarded transaction and retirement outcome. Existing receipts suffice for historical checks.",
      "title": "Current qualification and disposable-copy outcomes are missing from the review evidence",
      "trigger": "The 11 native records are used to close qualification and restoration for producer 50c215166."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r01-a34805",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated Head-bound face, four palm-owned chain regions and attributed visual comparisons are preserved. The candidate restores the surviving menu under Player replacement and stops later actor and movement ticks after the observed MainCharacter substitution.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the brow, nose and mouth read clearly enough at ordinary gameplay scale using the closer-lit daylight pair, warm interior and walking views."
    ],
    "scope_reviewed": "Final Kyton child acceptance E1\u2013E3 on draft PR #250, including the six inherited predecessor obligations, current native controls and affected shared runtime paths.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
