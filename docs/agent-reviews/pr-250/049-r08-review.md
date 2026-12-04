<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r08-review part=1/1 sha256=057117fe127ae2235fdbb756226610ecce077067580d17469c0c35c8bbda50e0 -->
### Codex GPT-6.2 Astra — review — round 8 — candidate `ae626514ef`

**Decision:** `changes_required` — E1 and E2 retain their evidence. E3 still has paths that can write settings under replacement input, withdraw another caster's summon, or report restoration with an outstanding difference. The new reset guard also breaks a previously verified original-world restoration case.

## Continuation for Codex

Use the existing first-area replacement control to recover the positive reset case while preserving the verified foreign-Pause refusal. Trace the matched settings rollback, native cast, Default lease and residual cleanup through their actual callers. Keep ownership of each pending actor, view, UI resource and blueprint until its disposition is known. The findings identify the distinguishing observations, including where a control currently supplies its own admission condition. Qualify changed RuntimeTesting bytes on a strict development package with the pinned harness and bounded save-free controls. Retain intentional request failures, protected-host restoration receipts and the original visual producers. The work remains within Kyton E3.

#### Findings

**R8-F1** · P1 · defect · blocks readiness — The first-area guard also refuses the verified partial original world
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:944`; acceptance: E3
- Trigger: The first-area control reinstates the original loaded state and private MainCharacter, then deliberately withholds one observer-readiness predicate.
- Expected: The foreign world and foreign Pause are preserved. When the exact original world and phase-appropriate idle input are established, an incomplete mechanics-readiness check can still unwind that world.
- Actual: RequireSummoningProfileFirstArea can identify the original world and then throw before either assignment to _kytonProfileResetContext. TryResetSummoningProfileNativeWorld now refuses every null predicate, and ResetSummoningProfileNativeWorld immediately finalizes this branch. The existing control still describes the partial original as resettable and tests only identification in its own assertion. Its historical 02:42:14 receipt recorded actual empty-world restoration.
- Why it blocks / does not: An identifiable, idle request-owned world that previously returned to the menu is now left loaded with its private dependencies.
- Requested correction: Establish reset authority independently of successful mechanics admission for the positively identified partial world. Keep the matched Pause and replacement-world refusals.
- Requested evidence: Exercise first-area-replacement on the corrected producer. Record zero resets under replacement, one actual reset after the original returns with incomplete readiness, empty-menu restoration, and the original failed request.

**R7-F2** · P1 · defect · blocks readiness — Matched rollback and native cast advancement still cross a custody change
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1427`; acceptance: E3
- Trigger: A settings callback replaces the idle handler during matched daylight recovery, or a native command callback does so during a Kyton-bearing cast.
- Expected: A callback that changes custody stops the next request-driven native operation. Completed rollback steps remain committed and outstanding steps wait for the admitted context.
- Actual: ObserveKytonReplacementTeardown calls RecoverExactClockAfterWorldReturns() without an input predicate immediately after RestoreKytonSprint32Settings, even when that call returned false. It then invokes the pre-control settings delegate, which groups brain, turn-based and Activate writes. On setup, CastExpandedSummoningVariant checks around ExecuteExpandedSummoningRuntimeAbility, but that helper calls Commands.Run, command.Start, command.Tick and repeated execution-process ticks without passing the Kyton predicate.
- Why it blocks / does not: The matched cleanup can rewind GameTime and overwrite settings after input changes. A native cast can also continue advancing after a callback transfers custody.
- Requested correction: Apply the guarded, resumable restoration used by Stage 7 to the matched replacement caller and its pre-control settings. Carry Kyton admission through the effectful command and execution steps inside the summon helper.
- Requested evidence: Change only the handler on an early settings return in matched replacement recovery and on an actual command return during a fixture cast. Record zero subsequent clock, settings or command advances while held, then exact settlement after return.

**R8-F2** · P1 · defect · blocks readiness — A matching summon blueprint is treated as proof of ownership
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs:22005`; acceptance: E3
- Trigger: A nested rule callback produces a summon of the expected blueprint from another caster during the fixture cast.
- Expected: Only summons attributable to the exact fixture cast become cleanup-owned. An ambiguous capture leaves unrelated entries and actors intact.
- Actual: The global RuleSummonUnit postfix stores every SummonedUnit. The new finally block adds every newly observed unit with the expected blueprint to fixture.Created before the caller's Single() can reject ambiguity. Cleanup then uses that list for queue withdrawal, equipment removal and destruction. The state-difference fallback also accepts blueprint identity alone.
- Why it blocks / does not: A second caster's same-blueprint summon can be withdrawn or destroyed as fixture property, including when the requested cast ultimately fails.
- Requested correction: Bind acquired summon references to the native initiator and cast or equivalent proven ownership before adding them to fixture.Created. Apply the same rule to fallback discovery.
- Requested evidence: Use distinguishable casters with the same summon blueprint during the capture window. Show that only the owned summon is withdrawn or retired and that the independent actor, view and queue position survive.

**R8-F3** · P1 · defect · blocks readiness — Withdrawn summons can skip unregistered-view retirement
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs:374`; acceptance: E3
- Trigger: Custody changes after the summon rule returns a queued unit and before the fixture calls EntityCreator.Tick.
- Expected: A captured, unregistered summon remains an explicit obligation until the exact actor and its view have retired.
- Actual: On recovery the first FixtureTeardownCandidates loop calls CleanupExpandedSummoningUnit and adds the unit to RetirementAttempted. That helper requests Destroy. The later loop that calls RetireUnregisteredKytonActor excludes every attempted unit. A withdrawn summon is already absent from the scene and unit census, and queuedViewRetired remains true if its view was never examined.
- Why it blocks / does not: The fixture can report exact restoration without disposing or verifying the view of a summon withdrawn before registration.
- Requested correction: Distinguish registered summons from withdrawn, unregistered summons during retirement. Include the latter's actor and view in the result that permits reset.
- Requested evidence: Interrupt an actual captured summon before the creator registration tick. Observe its exact queue withdrawal, then the actor and view retirement after recovery and before reset.

**R7-F4** · P2 · evidence_gap · blocks readiness — The lease controls replace the admission and change the stack before settlement
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs:341`; acceptance: E3
- Trigger: The final modal-intake and pop-input controls enter a transient Dialog after the shared phase has bound Default.
- Expected: The ordinary lease caller refuses a pre-existing modal and settles a committed withdrawal when its exact input returns, with one native pop.
- Actual: The qualifying controls call Cleanup2EnterNativeDefault with a control-supplied dialogContext that replaces the ordinary fixture predicate and checks modal/input eligibility itself. The pop control restores the handler and then stops the test Dialog before the next production recovery poll. That poll can settle through PhaseContextReturnedAfterPop without observing the recovered lease intake. The real zero-push and one-pop counts are useful, but these substitutions leave the ordinary admission and settlement decision untested.
- Why it blocks / does not: A regression in the ordinary source-context branch can leave both qualifying controls green. The mission requires the production guard to decide the fault.
- Requested correction: Exercise the lease through the ordinary fixture admission. Let production recovery observe the returned handler before the control changes another stack entry.
- Requested evidence: Pair eligible and modal-held entry on the same production binding. For withdrawal, record the exact intake stack/controllers observed by the settling poll, one actual StopMode return, and subsequent settings and fixture restoration.

**R8-F4** · P1 · defect · blocks readiness — A handler substituted on the native push can become the lease's baseline
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs:207`; acceptance: E3
- Trigger: A shared lease pushes Default from admitted Dialog and a callback replaces only SelectedAbilityHandler before StartMode returns.
- Expected: The lease admits the controllers installed by its owned native Default transition and preserves input substituted during that transition.
- Actual: After StartMode the constructor snapshots the current public controllers as _activeControllers. NativeModeCurrent compares the selected handler to that new snapshot and checks factory provenance only for the pointer controller. On the shared route, an empty replacement handler also passes KytonLeaseInputCurrent. It can therefore authorize native ticks and a later pop over the replacement input.
- Why it blocks / does not: A callback during the native push can make foreign input the lease's accepted controller for the rest of its lifetime.
- Requested correction: Verify post-push controller ownership against the actual native mode before granting the lease. Retain the owned push for safe withdrawal when controller identity is uncertain.
- Requested evidence: Substitute an empty selected-ability handler on the actual StartMode return. Measure request-driven ticks, pause writes and pops while it remains installed, then show one safe settlement under verified original input.

**R8-F5** · P1 · defect · blocks readiness — Residual-control settlement can erase another failed restoration check
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1716`; acceptance: E3
- Trigger: The unrelated control effect is present alongside a party, unit, area or creation-queue mismatch.
- Expected: Retiring the independent control effect resolves only that effect's known scene difference. Every other exact-restoration predicate still decides the verdict.
- Actual: PollKytonModeRecovery replaces the full RetireDeferredKytonFixture result with KytonSettleResidualControl(). The latter verifies the two owned effects, the independent effect and the final scene collection. It does not recheck the party, unit census, original areas or creation queue. A false full verdict can therefore become referencesRestored=true.
- Why it blocks / does not: The runner can clear recovery and reset the world while an independent fixture-restoration difference remains.
- Requested correction: Preserve all unaffected cleanup failures or reevaluate the full fixture census after independently removing the control effect.
- Requested evidence: Keep a distinguishable party or queue difference alongside the known scene residual. Show that the effect retires, the other difference survives and the enclosing restoration result stays failed.

**R8-F6** · P2 · defect · blocks readiness — Residual resources are handed off before the observer can assume custody
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1522`; acceptance: E3
- Trigger: Harmony setup fails after the two owned effects, independent effect and temporary blueprint have been created.
- Expected: The creator retains its independent resources until another reachable cleanup path has accepted them.
- Actual: RunKytonResidualOwnershipControl sets handedOff before ObserveKytonResidualMarkBoundary installs its observer or causes deferred recovery. If observer setup throws, the caller skips its cleanup finally. Ordinary fixture cleanup can run in the original context without transferring the fixture to Stage 7, leaving the independent effect and temporary blueprint registration without a release caller.
- Why it blocks / does not: An observer installation failure can leave an entry in the live blueprint library and obscure the actual in-process restoration outcome.
- Requested correction: Make the independent effect and blueprint release reachable from setup failure as well as deferred recovery. Commit the handoff only when that custody is established.
- Requested evidence: Induce an observer setup failure after registration and effect creation. Record the original failure, removal of the exact temporary registry entry, disposition of the control effects, hook release and one terminal result.

**R8-F7** · P2 · defect · blocks readiness — A failed next-frame retirement check still permits reset
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:701`; acceptance: E3
- Trigger: An exact queued-target view, blueprint or faction is still live after the observation allowance, or input changes between recovery and the next Unity frame.
- Expected: Reset eligibility and terminal accounting distinguish confirmed next-frame retirement, a temporarily unavailable context and a failed retirement check.
- Actual: PollKytonQueuedTargetControl records targetRetired=false but still clears _kytonQueuedRetirement and returns true. Stage 7 consumes that return as permission to reset. Conversely, a transient input change before the observation throws directly out of Stage 7 and ends recovery.
- Why it blocks / does not: The new deferred route can discard its last retirement obligation before it has observed the required outcome.
- Requested correction: Retain the outstanding observation while bounded recovery is possible. Carry an unverified retirement into the terminal outcome instead of returning the success signal used for reset.
- Requested evidence: At the post-recovery frame boundary, withhold one retirement witness or briefly change input. Show that reset cannot consume an unverified observation and that recovery or expiry records the actual disposition.

**R7-F7** · P2 · defect · blocks readiness — UI rollback still couples marker release to a fallible panel restore
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs:218`; acceptance: E3
- Trigger: The panel changes before an observer failure unwinds, or terminal cleanup reaches a control-owned Dialog with a substituted idle handler.
- Expected: Each acquired control resource has an independent release attempt. Cleanup preserves the initiating error and any intervening foreign UI or controller.
- Actual: The panel release runs before marker removal in the same delegate. Restore throws when the native panel has already faded or changed, so the marker release is skipped and the cleanup exception can replace the initiating observer failure. The terminal Dialog fallback also accepts any empty handler on the captured stack before calling StopMode, which can replace a different handler.
- Why it blocks / does not: One UI resource can prevent release of another, or terminal cleanup can overwrite intervening input. The post-acquisition fault run kept the panel and handler unchanged.
- Requested correction: Settle the exact marker independently of panel restoration, retain both failure causes, and require exact Dialog input ownership before the terminal pop.
- Requested evidence: Let the acquired panel fade or be replaced before the induced observer failure unwinds. Show marker and hook release, preserved foreign UI and the original error. For a held Dialog, verify a different idle handler survives terminal cleanup.

#### Prior finding assessments

- **R6-F1** — `fix_verified` — The 14:46:15 matched Pause control records an unbound reset context, zero resets and the original world and stack through terminal delivery. The 15:16:33 shared control reaches two ordinary blocked polls, then resets once after input returns. R8-F1 is a separate regression in the positive partial-world case.
- **R7-F1** — `fix_verified` — The 14:47:54 Stage 7 expiry records one failed delivery, zero resets and both hooks released. The following Unity frame still has the same MainCharacter and live private blueprint, with reset pending.
- **R7-F2** — `fix_rejected` — The 15:40:38 activation control and 15:08:55 engagement control establish the new ordinary shared guards. The matched recovery caller still writes the clock after a refused settings step, and the cast helper retains unchecked native command advances.
- **R7-F3** — `fix_verified` — The 15:10:31 input control transfers the exact fixture on unwind, retains the original QueuedOutdoorTarget error and preserves independent queue order. Frames 3852 and 3853 distinguish the retirement request from observed destruction of the view and both dependencies. R8-F7 concerns a subsequent observation failure.
- **R7-F4** — `fix_rejected` — The 15:36:03 and 15:37:43 runs measure zero pushes under the modal and one committed native pop. The control-specific source binding and explicit removal of the intake Dialog before the settling poll leave the ordinary admission and exact-intake recovery evidence incomplete.
- **R7-F5** — `fix_verified` — The affected infernal and overhaul finalizers recheck authority between command and combat operations. The 15:11:59 run records one first interrupt, zero sibling interrupts or Player updates while foreign input is held, the original sibling command still active, and one Player refresh after return.
- **R7-F6** — `fix_verified` — The fallback checks current teardown authority before each explicit mark. The 15:13:37 control records one native mark, the sibling and unrelated effect unmarked, and both attributable effects retired after recovery. R8-F5 and R8-F6 concern the separate control settlement.
- **R7-F7** — `fix_rejected` — The 15:15:05 run proves cleanup when observer setup fails with the same visible panel. The release delegate still skips the independent marker if panel restoration throws, and the terminal Dialog release does not establish exact handler identity.
- **R7-F8** — `fix_verified` — The 15:39:10 trace shows admitted Dialog at frame 3857, DialogController.Tick calling StopDialog with no active dialog, a pending native transition at frame 3858, and Default with changed stack and controllers at frame 3859. This accounts for the shared-clock refusal, one terminal failure and zero resets.

#### Evidence assessment

- **Inspected:** The controller mission, developer report, transcript guide, gate receipt, pending ledger, repository instructions, validation policy and review workflow.; The repair diff from ed3ed817ef2d588661400f0048a8fe34de5c56d7 to H, the two product commits, and the callers that consume their new ownership and recovery state.; The native effect-custody records, qualification receipts, historical first-area control, inherited closure evidence, export records and visual packet.; The closer-lit daylight, warm-interior, walking and later daylight comparison images. Git comparison with 6225b3198 shows the retained art inputs and these captures are unchanged.
- **Executed verification:** The controller receipt for ae626514efe3ea13e53227b1f20a5f9d4dde1226 records production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passing in 7.0 seconds. Its log SHA-256 is 29b44d6f3948602ecc5fef7dfcf9a0430c000fb63a0960c5bce9bd17d57a83ad.; The two strict development receipts record 31 of 31 selected tests, matching compiler and packaged DLL hashes, and complete pinned harness compilation for 14f30e479 and a0ee7cd15. The latter produced package e11b78fb244508dbc27a09e3486560aedc7454205aed16f49e7f61d80a6241d4 and DLL a6900b3fee5a6e6bf5cd5493ec61b3f8da08b8c83a01b62e10d23eeafbc768a3. Only evidence documents changed between that producer and H.; I matched all 21 native session records to their producer, package, DLL, harness and guarded transaction receipts. They include 17 qualifying executions across 16 controls and four incomplete attempts. All 21 transactions record registry restoration, unchanged owner installation and saves, and retirement of the corresponding isolated copy. Product and guard verdicts retain their recorded failures.; The retained predecessor evidence supports ab5a R4-F1 for deadline expiry and late delivery, R3-F1 for menu restoration with the replacement Player held through cleanup, and R5-F1 for one terminal result retaining the initiating and evidence-write errors.; For ab5a R4-F2, the matched pulse records zero later iterator entries under replacement. For R5-F2, the early MainCharacter switch suppresses later actor and movement ticks. For R5-F3, the recorded disposal releases local hooks and holds settings under foreign Pause. R7-F2 below identifies a separate way the matched recovery caller can write after another takeover.; The original #248 queued-target, attributable-residual and selected daylight-iterator controls retain their producer-specific results. The latest queued-target and residual-mark records confirm the particular interruption and recovery sequences described in the prior-finding assessments.
- **Source inspection only:** The newly identified failure paths below are source traces. The latest native packet does not exercise a second caster summoning the same blueprint, an unregistered captured summon's view, or an independent non-scene difference during residual settlement.; The first-area regression follows directly from assignment order and the null reset predicate. The earlier positive native result belongs to its original producer.
- **Required gaps:** Demonstrate the partial original-world reset, settings and cast interruption paths, and ordinary lease admission and recovery identified below.; Establish exact attribution and retirement for queued summons, independent cleanup after observer failure, and propagation of the complete fixture-restoration verdict.
- **Limitations:** This was a read-only review. The controller supplied the exact-head gate receipt. Native conclusions use the committed, producer-bound observations and restoration extracts. The foreground transcript does not include the full session log.; The focused gate establishes compilation and selected test results. Native receipts establish the particular callback, inputs and resource transitions they measured. The original artwork and chain observations retain their earlier package identities.

#### Summary

- **Delivered behavior:** The candidate preserves the seated face, four palm-owned chain regions, Bearded Devil export evidence and attributed native comparisons. The repair verifies foreign-Pause refusal, live-blueprint retention on expiry, transfer of the interrupted queued target, sibling combat protection and per-effect destruction checks. E3 remains open on the findings above.
- **Scope reviewed:** The final Kyton child checkpoint for E1–E3, all nine pending findings, the six inherited ab5a obligations and the three original #248 teardown obligations. Wider source inspection followed the changed actor ownership list, lease admission, reset predicate and recovery results to the code that uses them.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge face readability and appearance at ordinary party-camera scale using the closer-lit daylight pair, warm interior, walking comparison and later daylight pair.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.173.0`, thread `01a23c95-aa23-76c0-9d12-c54bdf45f6ab`, duration 1171.0s, response sha256 `5eb24e8eb34d84d1b5173098dc1b09b88d28172d2cf744a3b533a4a056323ba6`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r08-eedd4a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ae626514efe3ea13e53227b1f20a5f9d4dde1226",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 retain their evidence. E3 still has paths that can write settings under replacement input, withdraw another caster's summon, or report restoration with an outstanding difference. The new reset guard also breaks a previously verified original-world restoration case.\n\n## Continuation for Codex\n\nUse the existing first-area replacement control to recover the positive reset case while preserving the verified foreign-Pause refusal. Trace the matched settings rollback, native cast, Default lease and residual cleanup through their actual callers. Keep ownership of each pending actor, view, UI resource and blueprint until its disposition is known. The findings identify the distinguishing observations, including where a control currently supplies its own admission condition. Qualify changed RuntimeTesting bytes on a strict development package with the pinned harness and bounded save-free controls. Retain intentional request failures, protected-host restoration receipts and the original visual producers. The work remains within Kyton E3.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for ae626514efe3ea13e53227b1f20a5f9d4dde1226 records production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passing in 7.0 seconds. Its log SHA-256 is 29b44d6f3948602ecc5fef7dfcf9a0430c000fb63a0960c5bce9bd17d57a83ad.",
      "The two strict development receipts record 31 of 31 selected tests, matching compiler and packaged DLL hashes, and complete pinned harness compilation for 14f30e479 and a0ee7cd15. The latter produced package e11b78fb244508dbc27a09e3486560aedc7454205aed16f49e7f61d80a6241d4 and DLL a6900b3fee5a6e6bf5cd5493ec61b3f8da08b8c83a01b62e10d23eeafbc768a3. Only evidence documents changed between that producer and H.",
      "I matched all 21 native session records to their producer, package, DLL, harness and guarded transaction receipts. They include 17 qualifying executions across 16 controls and four incomplete attempts. All 21 transactions record registry restoration, unchanged owner installation and saves, and retirement of the corresponding isolated copy. Product and guard verdicts retain their recorded failures.",
      "The retained predecessor evidence supports ab5a R4-F1 for deadline expiry and late delivery, R3-F1 for menu restoration with the replacement Player held through cleanup, and R5-F1 for one terminal result retaining the initiating and evidence-write errors.",
      "For ab5a R4-F2, the matched pulse records zero later iterator entries under replacement. For R5-F2, the early MainCharacter switch suppresses later actor and movement ticks. For R5-F3, the recorded disposal releases local hooks and holds settings under foreign Pause. R7-F2 below identifies a separate way the matched recovery caller can write after another takeover.",
      "The original #248 queued-target, attributable-residual and selected daylight-iterator controls retain their producer-specific results. The latest queued-target and residual-mark records confirm the particular interruption and recovery sequences described in the prior-finding assessments."
    ],
    "inspected": [
      "The controller mission, developer report, transcript guide, gate receipt, pending ledger, repository instructions, validation policy and review workflow.",
      "The repair diff from ed3ed817ef2d588661400f0048a8fe34de5c56d7 to H, the two product commits, and the callers that consume their new ownership and recovery state.",
      "The native effect-custody records, qualification receipts, historical first-area control, inherited closure evidence, export records and visual packet.",
      "The closer-lit daylight, warm-interior, walking and later daylight comparison images. Git comparison with 6225b3198 shows the retained art inputs and these captures are unchanged."
    ],
    "limitations": [
      "This was a read-only review. The controller supplied the exact-head gate receipt. Native conclusions use the committed, producer-bound observations and restoration extracts. The foreground transcript does not include the full session log.",
      "The focused gate establishes compilation and selected test results. Native receipts establish the particular callback, inputs and resource transitions they measured. The original artwork and chain observations retain their earlier package identities."
    ],
    "required_gaps": [
      "Demonstrate the partial original-world reset, settings and cast interruption paths, and ordinary lease admission and recovery identified below.",
      "Establish exact attribution and retirement for queued summons, independent cleanup after observer failure, and propagation of the complete fixture-restoration verdict."
    ],
    "source_inspection_only": [
      "The newly identified failure paths below are source traces. The latest native packet does not exercise a second caster summoning the same blueprint, an unregistered captured summon's view, or an independent non-scene difference during residual settlement.",
      "The first-area regression follows directly from assignment order and the null reset predicate. The earlier positive native result belongs to its original producer."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "RequireSummoningProfileFirstArea can identify the original world and then throw before either assignment to _kytonProfileResetContext. TryResetSummoningProfileNativeWorld now refuses every null predicate, and ResetSummoningProfileNativeWorld immediately finalizes this branch. The existing control still describes the partial original as resettable and tests only identification in its own assertion. Its historical 02:42:14 receipt recorded actual empty-world restoration.",
      "blocking_rationale": "An identifiable, idle request-owned world that previously returned to the menu is now left loaded with its private dependencies.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The foreign world and foreign Pause are preserved. When the exact original world and phase-appropriate idle input are established, an incomplete mechanics-readiness check can still unwind that world.",
      "id": "R8-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 944
      },
      "priority": "P1",
      "requested_correction": "Establish reset authority independently of successful mechanics admission for the positively identified partial world. Keep the matched Pause and replacement-world refusals.",
      "requested_evidence": "Exercise first-area-replacement on the corrected producer. Record zero resets under replacement, one actual reset after the original returns with incomplete readiness, empty-menu restoration, and the original failed request.",
      "title": "The first-area guard also refuses the verified partial original world",
      "trigger": "The first-area control reinstates the original loaded state and private MainCharacter, then deliberately withholds one observer-readiness predicate."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "ObserveKytonReplacementTeardown calls RecoverExactClockAfterWorldReturns() without an input predicate immediately after RestoreKytonSprint32Settings, even when that call returned false. It then invokes the pre-control settings delegate, which groups brain, turn-based and Activate writes. On setup, CastExpandedSummoningVariant checks around ExecuteExpandedSummoningRuntimeAbility, but that helper calls Commands.Run, command.Start, command.Tick and repeated execution-process ticks without passing the Kyton predicate.",
      "blocking_rationale": "The matched cleanup can rewind GameTime and overwrite settings after input changes. A native cast can also continue advancing after a callback transfers custody.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A callback that changes custody stops the next request-driven native operation. Completed rollback steps remain committed and outstanding steps wait for the admitted context.",
      "id": "R7-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1427
      },
      "priority": "P1",
      "requested_correction": "Apply the guarded, resumable restoration used by Stage 7 to the matched replacement caller and its pre-control settings. Carry Kyton admission through the effectful command and execution steps inside the summon helper.",
      "requested_evidence": "Change only the handler on an early settings return in matched replacement recovery and on an actual command return during a fixture cast. Record zero subsequent clock, settings or command advances while held, then exact settlement after return.",
      "title": "Matched rollback and native cast advancement still cross a custody change",
      "trigger": "A settings callback replaces the idle handler during matched daylight recovery, or a native command callback does so during a Kyton-bearing cast."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The global RuleSummonUnit postfix stores every SummonedUnit. The new finally block adds every newly observed unit with the expected blueprint to fixture.Created before the caller's Single() can reject ambiguity. Cleanup then uses that list for queue withdrawal, equipment removal and destruction. The state-difference fallback also accepts blueprint identity alone.",
      "blocking_rationale": "A second caster's same-blueprint summon can be withdrawn or destroyed as fixture property, including when the requested cast ultimately fails.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only summons attributable to the exact fixture cast become cleanup-owned. An ambiguous capture leaves unrelated entries and actors intact.",
      "id": "R8-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs",
        "line": 22005
      },
      "priority": "P1",
      "requested_correction": "Bind acquired summon references to the native initiator and cast or equivalent proven ownership before adding them to fixture.Created. Apply the same rule to fallback discovery.",
      "requested_evidence": "Use distinguishable casters with the same summon blueprint during the capture window. Show that only the owned summon is withdrawn or retired and that the independent actor, view and queue position survive.",
      "title": "A matching summon blueprint is treated as proof of ownership",
      "trigger": "A nested rule callback produces a summon of the expected blueprint from another caster during the fixture cast."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "On recovery the first FixtureTeardownCandidates loop calls CleanupExpandedSummoningUnit and adds the unit to RetirementAttempted. That helper requests Destroy. The later loop that calls RetireUnregisteredKytonActor excludes every attempted unit. A withdrawn summon is already absent from the scene and unit census, and queuedViewRetired remains true if its view was never examined.",
      "blocking_rationale": "The fixture can report exact restoration without disposing or verifying the view of a summon withdrawn before registration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A captured, unregistered summon remains an explicit obligation until the exact actor and its view have retired.",
      "id": "R8-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
        "line": 374
      },
      "priority": "P1",
      "requested_correction": "Distinguish registered summons from withdrawn, unregistered summons during retirement. Include the latter's actor and view in the result that permits reset.",
      "requested_evidence": "Interrupt an actual captured summon before the creator registration tick. Observe its exact queue withdrawal, then the actor and view retirement after recovery and before reset.",
      "title": "Withdrawn summons can skip unregistered-view retirement",
      "trigger": "Custody changes after the summon rule returns a queued unit and before the fixture calls EntityCreator.Tick."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The qualifying controls call Cleanup2EnterNativeDefault with a control-supplied dialogContext that replaces the ordinary fixture predicate and checks modal/input eligibility itself. The pop control restores the handler and then stops the test Dialog before the next production recovery poll. That poll can settle through PhaseContextReturnedAfterPop without observing the recovered lease intake. The real zero-push and one-pop counts are useful, but these substitutions leave the ordinary admission and settlement decision untested.",
      "blocking_rationale": "A regression in the ordinary source-context branch can leave both qualifying controls green. The mission requires the production guard to decide the fault.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The ordinary lease caller refuses a pre-existing modal and settles a committed withdrawal when its exact input returns, with one native pop.",
      "id": "R7-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs",
        "line": 341
      },
      "priority": "P2",
      "requested_correction": "Exercise the lease through the ordinary fixture admission. Let production recovery observe the returned handler before the control changes another stack entry.",
      "requested_evidence": "Pair eligible and modal-held entry on the same production binding. For withdrawal, record the exact intake stack/controllers observed by the settling poll, one actual StopMode return, and subsequent settings and fixture restoration.",
      "title": "The lease controls replace the admission and change the stack before settlement",
      "trigger": "The final modal-intake and pop-input controls enter a transient Dialog after the shared phase has bound Default."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "After StartMode the constructor snapshots the current public controllers as _activeControllers. NativeModeCurrent compares the selected handler to that new snapshot and checks factory provenance only for the pointer controller. On the shared route, an empty replacement handler also passes KytonLeaseInputCurrent. It can therefore authorize native ticks and a later pop over the replacement input.",
      "blocking_rationale": "A callback during the native push can make foreign input the lease's accepted controller for the rest of its lifetime.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The lease admits the controllers installed by its owned native Default transition and preserves input substituted during that transition.",
      "id": "R8-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs",
        "line": 207
      },
      "priority": "P1",
      "requested_correction": "Verify post-push controller ownership against the actual native mode before granting the lease. Retain the owned push for safe withdrawal when controller identity is uncertain.",
      "requested_evidence": "Substitute an empty selected-ability handler on the actual StartMode return. Measure request-driven ticks, pause writes and pops while it remains installed, then show one safe settlement under verified original input.",
      "title": "A handler substituted on the native push can become the lease's baseline",
      "trigger": "A shared lease pushes Default from admitted Dialog and a callback replaces only SelectedAbilityHandler before StartMode returns."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "PollKytonModeRecovery replaces the full RetireDeferredKytonFixture result with KytonSettleResidualControl(). The latter verifies the two owned effects, the independent effect and the final scene collection. It does not recheck the party, unit census, original areas or creation queue. A false full verdict can therefore become referencesRestored=true.",
      "blocking_rationale": "The runner can clear recovery and reset the world while an independent fixture-restoration difference remains.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Retiring the independent control effect resolves only that effect's known scene difference. Every other exact-restoration predicate still decides the verdict.",
      "id": "R8-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1716
      },
      "priority": "P1",
      "requested_correction": "Preserve all unaffected cleanup failures or reevaluate the full fixture census after independently removing the control effect.",
      "requested_evidence": "Keep a distinguishable party or queue difference alongside the known scene residual. Show that the effect retires, the other difference survives and the enclosing restoration result stays failed.",
      "title": "Residual-control settlement can erase another failed restoration check",
      "trigger": "The unrelated control effect is present alongside a party, unit, area or creation-queue mismatch."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "RunKytonResidualOwnershipControl sets handedOff before ObserveKytonResidualMarkBoundary installs its observer or causes deferred recovery. If observer setup throws, the caller skips its cleanup finally. Ordinary fixture cleanup can run in the original context without transferring the fixture to Stage 7, leaving the independent effect and temporary blueprint registration without a release caller.",
      "blocking_rationale": "An observer installation failure can leave an entry in the live blueprint library and obscure the actual in-process restoration outcome.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The creator retains its independent resources until another reachable cleanup path has accepted them.",
      "id": "R8-F6",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1522
      },
      "priority": "P2",
      "requested_correction": "Make the independent effect and blueprint release reachable from setup failure as well as deferred recovery. Commit the handoff only when that custody is established.",
      "requested_evidence": "Induce an observer setup failure after registration and effect creation. Record the original failure, removal of the exact temporary registry entry, disposition of the control effects, hook release and one terminal result.",
      "title": "Residual resources are handed off before the observer can assume custody",
      "trigger": "Harmony setup fails after the two owned effects, independent effect and temporary blueprint have been created."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "PollKytonQueuedTargetControl records targetRetired=false but still clears _kytonQueuedRetirement and returns true. Stage 7 consumes that return as permission to reset. Conversely, a transient input change before the observation throws directly out of Stage 7 and ends recovery.",
      "blocking_rationale": "The new deferred route can discard its last retirement obligation before it has observed the required outcome.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Reset eligibility and terminal accounting distinguish confirmed next-frame retirement, a temporarily unavailable context and a failed retirement check.",
      "id": "R8-F7",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 701
      },
      "priority": "P2",
      "requested_correction": "Retain the outstanding observation while bounded recovery is possible. Carry an unverified retirement into the terminal outcome instead of returning the success signal used for reset.",
      "requested_evidence": "At the post-recovery frame boundary, withhold one retirement witness or briefly change input. Show that reset cannot consume an unverified observation and that recovery or expiry records the actual disposition.",
      "title": "A failed next-frame retirement check still permits reset",
      "trigger": "An exact queued-target view, blueprint or faction is still live after the observation allowance, or input changes between recovery and the next Unity frame."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The panel release runs before marker removal in the same delegate. Restore throws when the native panel has already faded or changed, so the marker release is skipped and the cleanup exception can replace the initiating observer failure. The terminal Dialog fallback also accepts any empty handler on the captured stack before calling StopMode, which can replace a different handler.",
      "blocking_rationale": "One UI resource can prevent release of another, or terminal cleanup can overwrite intervening input. The post-acquisition fault run kept the panel and handler unchanged.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each acquired control resource has an independent release attempt. Cleanup preserves the initiating error and any intervening foreign UI or controller.",
      "id": "R7-F7",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs",
        "line": 218
      },
      "priority": "P2",
      "requested_correction": "Settle the exact marker independently of panel restoration, retain both failure causes, and require exact Dialog input ownership before the terminal pop.",
      "requested_evidence": "Let the acquired panel fade or be replaced before the induced observer failure unwinds. Show marker and hook release, preserved foreign UI and the original error. For a held Dialog, verify a different idle handler survives terminal cleanup.",
      "title": "UI rollback still couples marker release to a fallible panel restore",
      "trigger": "The panel changes before an observer failure unwinds, or terminal cleanup reaches a control-owned Dialog with a substituted idle handler."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F1",
      "rationale": "The 14:46:15 matched Pause control records an unbound reset context, zero resets and the original world and stack through terminal delivery. The 15:16:33 shared control reaches two ordinary blocked polls, then resets once after input returns. R8-F1 is a separate regression in the positive partial-world case."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F1",
      "rationale": "The 14:47:54 Stage 7 expiry records one failed delivery, zero resets and both hooks released. The following Unity frame still has the same MainCharacter and live private blueprint, with reset pending."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R7-F2",
      "rationale": "The 15:40:38 activation control and 15:08:55 engagement control establish the new ordinary shared guards. The matched recovery caller still writes the clock after a refused settings step, and the cast helper retains unchecked native command advances."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F3",
      "rationale": "The 15:10:31 input control transfers the exact fixture on unwind, retains the original QueuedOutdoorTarget error and preserves independent queue order. Frames 3852 and 3853 distinguish the retirement request from observed destruction of the view and both dependencies. R8-F7 concerns a subsequent observation failure."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R7-F4",
      "rationale": "The 15:36:03 and 15:37:43 runs measure zero pushes under the modal and one committed native pop. The control-specific source binding and explicit removal of the intake Dialog before the settling poll leave the ordinary admission and exact-intake recovery evidence incomplete."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F5",
      "rationale": "The affected infernal and overhaul finalizers recheck authority between command and combat operations. The 15:11:59 run records one first interrupt, zero sibling interrupts or Player updates while foreign input is held, the original sibling command still active, and one Player refresh after return."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F6",
      "rationale": "The fallback checks current teardown authority before each explicit mark. The 15:13:37 control records one native mark, the sibling and unrelated effect unmarked, and both attributable effects retired after recovery. R8-F5 and R8-F6 concern the separate control settlement."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R7-F7",
      "rationale": "The 15:15:05 run proves cleanup when observer setup fails with the same visible panel. The release delegate still skips the independent marker if panel restoration throws, and the terminal Dialog release does not establish exact handler identity."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F8",
      "rationale": "The 15:39:10 trace shows admitted Dialog at frame 3857, DialogController.Tick calling StopDialog with no active dialog, a pending native transition at frame 3858, and Default with changed stack and controllers at frame 3859. This accounts for the shared-clock refusal, one terminal failure and zero resets."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r08-eedd4a",
  "round": 8,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the seated face, four palm-owned chain regions, Bearded Devil export evidence and attributed native comparisons. The repair verifies foreign-Pause refusal, live-blueprint retention on expiry, transfer of the interrupted queued target, sibling combat protection and per-effect destruction checks. E3 remains open on the findings above.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge face readability and appearance at ordinary party-camera scale using the closer-lit daylight pair, warm interior, walking comparison and later daylight pair."
    ],
    "scope_reviewed": "The final Kyton child checkpoint for E1\u2013E3, all nine pending findings, the six inherited ab5a obligations and the three original #248 teardown obligations. Wider source inspection followed the changed actor ownership list, lease admission, reset predicate and recovery results to the code that uses them.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
