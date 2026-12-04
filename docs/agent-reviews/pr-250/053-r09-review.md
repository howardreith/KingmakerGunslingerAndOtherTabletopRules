<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r09-review part=1/1 sha256=42c773b1a711013414303793c0c3aaabaff3f175708577adc6d9f65730fbacd8 -->
### Codex GPT-6.2 Astra — review — round 9 — candidate `f8a7dc1b95`

**Decision:** `changes_required` — E1 and E2 are supported. E3 still permits a native reset under the wrong matched-phase mode or after a failed fixture census. A second cleanup pass can erase a queue mismatch, and the existing pushed-modal control can now stop before it exercises the lease.

Continuation for Codex

Carry phase-specific reset authority and unresolved restoration failures through the final reset decision. Restore the pushed-modal control's ordinary entry path. Address the callback and resource-lifetime defects in the findings, and complete the missing native observations for cast progression, the owned summon view, and the interval under substituted lease input. Reuse attributable evidence where it contains the deciding observations. Qualify changed runtime bytes with the focused gate and the affected guarded controls in the child-specific isolated copy. Preserve intentional request failures, separate protected-host restoration receipts, and the original visual producers.

#### Findings

**R9-F1** · P1 · defect · blocks readiness — Partial first-area reset uses the shared mode rule for matched phases
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:174`; acceptance: E3
- Trigger: Mechanics readiness is incomplete while the identified outdoor world has an empty native Dialog, or while the identified interior world has its expected mansion dialogue.
- Expected: Partial-world reset uses the applicable phase's mode, input and narrative contract independently of mechanics readiness.
- Actual: The new partial-load branch always calls CaptureSharedMode. That predicate accepts either unpaused Default or empty Dialog and requires narrative absence. It can authorize ResetToMainMenu over an outdoor Dialog that the matched phase rejects. It also refuses the interior's admitted mansion dialogue, leaving the positively identified partial world loaded.
- Why it blocks / does not: Incomplete mechanics readiness changes which native mode the request may reset. The same world and input can receive the opposite decision solely because a readiness flag is false.
- Requested correction: Bind partial reset authority to the matched outdoor, matched interior or shared phase as applicable. Preserve the separate native world identity check.
- Requested evidence: Withhold the same readiness predicate in the original world. Show zero resets under an outdoor empty Dialog and one reset under the exact admitted interior dialogue. Retain the outdoor Default positive and replacement-world refusal.

**R9-F2** · P1 · defect · blocks readiness — Ordinary cleanup can reset the world after its exact census fails
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1677`; acceptance: E3
- Trigger: An independent actor survives fixture teardown in the original world without causing a mode or input takeover.
- Expected: An unresolved independent actor or scene difference prevents reset until its disposition is established.
- Actual: CleanupSprint25NativeReview records fixture-restored=false but retains the fixture only for selected recovery conditions. With current input, settled settings and no pending view destruction, PollSprint25NativeReview can return completion. BeginSummoningProfileReset then checks its pending fields and resets the world without consulting the failed census.
- Why it blocks / does not: The request can report the fixture failure and still destroy the unrelated actor during the subsequent world reset.
- Requested correction: Carry an unsuccessful synchronous cleanup verdict into reset eligibility. Allow an identified control difference to settle only after the applicable references have been checked again.
- Requested evidence: Keep an independent same-blueprint summon or other distinguishable unit live through ordinary same-world cleanup, with input unchanged. Show the failed census, the surviving unit and zero native resets while it remains unresolved.

**R8-F5** · P1 · defect · blocks readiness — The repeated census forgets an earlier queue discrepancy
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1758`; acceptance: E3
- Trigger: A native cleanup callback changes unrelated pending entries between the first queue snapshot and comparison, and the residual or independent-summon control then requests another census.
- Expected: Settling the independent effect resolves its known scene difference. An observed loss or reorder of unrelated pending entries remains part of the enclosing verdict.
- Actual: The second EndExpandedSummoningCorrectionFixture call replaces cleaned and the cleanup receipt. Each call computes otherCreations from the queue as it exists at that call. A loss or reorder detected by the first call becomes the second call's baseline. The 16:38:56 control proves that an extra live unit remains detectable because UnitsBefore persists across calls.
- Why it blocks / does not: Stage 7 can report referencesRestored=true and authorize reset after previously observing damage to an unrelated creation queue.
- Requested correction: Preserve the failed queue comparison across control settlement, or re-evaluate against the same ordered references with the attributable removals accounted for. Apply it to both cleanup reruns.
- Requested evidence: Produce a distinguishable unrelated queue loss or reorder during the first cleanup alongside the known residual. Retire the control effect and show that the final verdict still records the queue discrepancy and refuses reset.

**R9-F3** · P2 · defect · blocks readiness — The existing pushed-modal control loses its Dialog setup
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:441`; acceptance: E3
- Trigger: The admitted overhaul-pushed-modal request starts from its ordinary Default world.
- Expected: The existing control reaches a real pushed Default lease, holds the modal through disposal, and settles after the original input returns.
- Actual: ReviewSprint32Core still routes overhaul-pushed-modal to ReviewKytonNativeLeaseBoundary, which now requires an already-bound Dialog. The new startup list that establishes and holds that Dialog omits overhaul-pushed-modal. Its recorded 13:57:44 predecessor reached the real push and modal using the removed setup path.
- Why it blocks / does not: This supported control can produce a failed request before reaching its fault. The historical receipt cannot qualify the changed entry path.
- Requested correction: Connect overhaul-pushed-modal to the production-bound Dialog setup required by its current lease caller.
- Requested evidence: Run that named control from its normal Default intake. Record the actual push, preserved modal and stack, local hook release, one safe withdrawal, final fixture disposition and original request verdict.

**R9-F4** · P1 · defect · blocks readiness — A different public controller substituted during the push still becomes the lease baseline
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs:209`; acceptance: E3
- Trigger: A native StartMode callback replaces a public controller while leaving the factory pointer and selected-ability handler intact.
- Expected: Controller references used to grant the lease must have established ownership across its native transition.
- Actual: The constructor snapshots all seven PublicControllers after StartMode. It replaces the expected SelectedAbilityHandler with the factory handler and verifies the pointer. The remaining slots, including HandsEquipmentController and PlaceRestMarkerHandler, are compared only to that post-callback snapshot. A substitution in one of those slots passes Current on the shared route.
- Why it blocks / does not: The lease can enable native progression, write pause and subsequently pop the mode over an intervening controller.
- Requested correction: Establish the expected references for the other controller slots used by Current from the installed engine's transition contract. Retain the push for safe withdrawal if ownership is uncertain.
- Requested evidence: Substitute one independently identifiable controller, such as HandsEquipmentController, on the actual Default push return. Observe refusal, preservation and zero request-driven native writes while held, followed by one settlement after its native reference returns.

**R9-F5** · P2 · defect · blocks readiness — Independent residual retirement cannot resume after its first mark
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs:758`; acceptance: E3
- Trigger: Input changes after the control marks its independent effect but before the guarded destroyer tick, or the effect needs another tick to retire.
- Expected: Once preservation has been witnessed and the control has requested its own effect's retirement, recovery resumes from that point.
- Actual: KytonSettleResidualControl requires the independent effect to be live and unmarked on every call. It then calls Destroy and can return false before the destroyer finishes. On retry, ShouldBeDestroyed or Destroyed makes the initial survival check fail permanently, so releaseBlueprint is unreachable.
- Why it blocks / does not: An ordinary temporary interruption can strand the exact temporary blueprint registration and prevent restoration even after the original input returns.
- Requested correction: Retain the completed preservation observation and retirement request across polls, then verify removal and release the exact registration.
- Requested evidence: Transfer input on the independent effect's actual Destroy return. Show zero unauthorized destroyer ticks, followed by effect removal and exact blueprint release after input returns.

**R9-F6** · P2 · defect · blocks readiness — An exception after deferred handoff can discard the residual release callback
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1551`; acceptance: E3
- Trigger: Progress reporting or observer removal fails after the first owned mark has transferred the fixture to deferred recovery.
- Expected: Once deferred recovery accepts the fixture, its resource-release callback survives an exceptional return from the observer.
- Actual: handedOff is assigned only when ObserveKytonResidualMarkBoundary returns normally. CleanupSprint25NativeReview can already have installed the deferred fixture before its progress write or observer unpatch throws. The caller's finally then clears KytonSettleResidualControl. With input still substituted, local cleanup cannot release the resources and can replace the initiating error with its generic cleanup exception.
- Why it blocks / does not: The deferred fixture can survive with no caller able to retire the independent effect and remove its registry entry.
- Requested correction: Determine custody on exceptional exits as well as normal returns. Keep a reachable release path for each acquired resource and retain the initiating error alongside cleanup errors.
- Requested evidence: Induce a bounded failure after the deferred fixture is installed. Show the original failure, preservation while input is foreign, and eventual effect, hook and registry release under the recovered context.

**R9-F7** · P2 · defect · blocks readiness — UI unwind diagnostics can replace the errors they are recording
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs:279`; acceptance: E3
- Trigger: The narrative panel disappears during setup failure, or the progress file becomes unwritable while the failure unwinds.
- Expected: UI observations and evidence publication preserve the initiating exception and independently retain any release or reporting error.
- Actual: The finally block captures cleanupError but calls visible(), dereferences the current Dialog to read its CanvasGroup, and writes the progress row before throwing the saved aggregate. A missing or destroyed panel, or a failed progress write, can replace the observer and cleanup exceptions with a diagnostic exception.
- Why it blocks / does not: The terminal record can lose the failure that initiated rollback even though the marker release was attempted.
- Requested correction: Make the unwind observations tolerate a missing native surface and protect the saved errors across the fallible evidence write.
- Requested evidence: Remove the acquired panel reference or obstruct the unwind progress write while terminal result delivery remains available. Verify marker disposition, preserved initiating and secondary errors, and one terminal result.

**R9-F8** · P1 · defect · blocks readiness — Post-cast placement and matched settings setup can continue after custody changes
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs:749`; acceptance: E3
- Trigger: A native appearance, translocation or settings callback changes the current world or idle handler before the next setup operation.
- Expected: Setup stops at a callback that transfers custody, while retaining already acquired actors and settings for recovery.
- Actual: After a successful cast, CastExpandedSummoningOwnTier removes appearance buffs and calls PlaceExpandedSummoningUnit without another fixture check. Placement calls Translocate and then obtains the grid from the current Game.Instance.CurrentScene. The matched control's settings setup has the same unchecked sequence between the native brain setter, turn-based setter and subsequent brain write at ExpandedSummoningSatyr32.cs lines 112–120.
- Why it blocks / does not: A native callback can leave the next request operation writing settings under foreign input or indexing the fixture unit in the replacement area's grid.
- Requested correction: Carry fixture admission through post-cast placement and the distinguishable-settings setup. Verify the destination grid still belongs to the admitted scene before mutating it.
- Requested evidence: Change custody on the native placement or appearance callback and on an early matched setup setter. Observe an untouched replacement grid, zero later settings writes while held, and exact recovery of acquired state.

**R7-F2** · P2 · evidence_gap · blocks readiness — The cast control does not measure execution-process advancement
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs:577`; acceptance: E3
- Trigger: The cast loses input inside the native summon call before the helper's synchronous execution loop has finished.
- Expected: The native observation distinguishes every subsequent request-driven cast advance covered by the repair.
- Actual: The 17:11:30 control substitutes input in the summon-rule postfix and counts UnitCommand.Tick and EntityCreationController.Tick. It observes zero of both. It does not count AbilityExecutionProcess.Tick, which can advance the cast without entering either counted method. All cast-context refusals use the same diagnostic.
- Why it blocks / does not: The receipt cannot distinguish immediate refusal from an extra execution-process advance followed by a later refusal.
- Requested correction: Supply the missing execution-process observation from retained evidence if available. Otherwise extend the bounded cast control to observe the exact process after the native callback.
- Requested evidence: Identify the last admitted command or process return, then show zero subsequent command, execution-process and creator advances while input is substituted. Preserve the existing matched-settings recovery evidence.

**R8-F3** · P2 · evidence_gap · blocks readiness — The owned summon's live view is missing from the retirement evidence
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs:465`; acceptance: E3
- Trigger: The cast control reports withdrawnSummonActorsAndViewsRetired after the queued unit has been removed.
- Expected: The deciding control positively observes the owned actor's live view and the later destruction of that same Unity object before reset.
- Actual: Withdrawal stores unit.View?.gameObject, which can be null. RetireUnregisteredKytonActor accepts an absent view, and the final predicate accepts a null saved value. The qualifying record positively identifies a live view for the independent summon. For the owned summon it reports only the final derived retirement boolean and actor ID.
- Why it blocks / does not: The same evidence can be produced when the owned view was absent at withdrawal, so it cannot establish destruction of the exact live owned view.
- Requested correction: Bind the control's retirement observation to a positively identified live owned view. Reuse an immutable observation if it already contains both ends of that lifetime.
- Requested evidence: Record the owned unit and live view identity before withdrawal, exact queue removal, disposal and later destruction of that reference, and the subsequent reset. Keep the independent actor and view identified separately.

**R8-F4** · P2 · evidence_gap · blocks readiness — The push control stops measuring pause writes and pops before input returns
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs:496`; acceptance: E3
- Trigger: The lease constructor refuses the substituted handler and ordinary teardown and Stage 7 run while that handler is still installed.
- Expected: Native stop and pause-write observations cover the full interval from substitution through the deciding recovery poll.
- Actual: ObserveKytonLeasePush unpatches the StopMode and IsPaused observers before it installs the after-blocked-poll observation. The foreign handler remains installed across fixture disposal and the ordinary recovery poll. The later pauseWritesHeld and popsHeld fields therefore report counts that stopped earlier.
- Why it blocks / does not: A request-driven pause write or attempted pop during that unobserved interval would escape the reported zero counts.
- Requested correction: Keep attributable observers active through the held-input poll, or supply equivalent retained observations covering the interval. Release the observers independently.
- Requested evidence: For the selected-handler substitution, show zero native ticks, pause writes and pop attempts through the last poll before original input returns, then one actual safe settlement.

#### Prior finding assessments

- **R7-F2** — `fix_rejected` — The 16:59:03 matched control demonstrates both interrupted settings sequences, zero intervening clock writes and eventual restoration. The cast source now guards the command and process loop. The 17:11:30 observation omits subsequent execution-process entries, leaving the cast half open.
- **R7-F4** — `fix_verified` — The modal and pop controls now use the ordinary fixture predicate. The 16:33:06 run measured zero pushes under the modal. The 16:34:33 run held the returned Dialog stack, observed one native pop, settled with the original intake current and restored the fixture. R9-F3 concerns a separate existing control omitted from startup.
- **R7-F7** — `fix_verified` — At 16:41:48 the marker retired despite the panel changing to alpha 0.35. The changed panel and both error causes were retained. The 16:43:12 terminal Dialog control preserved the substituted idle handler and stack with zero resets. R9-F7 concerns the new diagnostic read and write after those release attempts.
- **R8-F1** — `fix_verified` — The 16:25:10 first-area control records zero foreign resets, positive identification of the partial original, one native reset, empty-menu restoration and the original failed request. R9-F1 concerns which other phase contexts the new partial-load branch accepts or rejects.
- **R8-F2** — `fix_verified` — The Kyton cast binds ownership to both the exact initiator and AbilityData and disables blueprint-only fallback. At 17:11:30 the independent same-blueprint actor and its live view survived the measured withdrawal, with the unrelated entries in order.
- **R8-F3** — `fix_rejected` — The revised cleanup reaches the unregistered-actor path and retains a captured non-null view until Unity destruction. The qualifying receipt does not establish that the owned actor had that live view at the start of the observation.
- **R8-F4** — `fix_rejected` — The selected-handler ownership correction is present. The 17:00:31 run proves constructor refusal and later one-pop settlement. Its stop and pause observers were already removed during part of the claimed held-input interval.
- **R8-F5** — `fix_rejected` — The 16:38:56 run correctly retained the extra live unit, failed the full census and made zero resets. A repeated census still loses an earlier unrelated queue discrepancy because it takes a fresh queue baseline.
- **R8-F6** — `fix_verified` — The 16:40:20 setup fault occurred before deferred handoff. The original caller retired the effects and exact registry entry, and the request retained its initiating failure, one delivery and verified outer restoration. R9-F6 covers an exception after deferred recovery has accepted the fixture.
- **R8-F7** — `fix_verified` — The 16:37:28 control kept the next-frame target obligation pending with zero resets during input substitution. After return it recorded exact target withdrawal and destruction of the view, blueprint and faction before the single reset. Stage 7 also retains an unverified observation through its deadline.

#### Evidence assessment

- **Inspected:** The enrolled child mission, repository instructions, validation policy, review workflow, developer report, transcript guide, controller gate receipt and prior-findings ledger.; The ae626514e..f8a7dc1b9 repair diff, its three runtime producers, and affected callers for first-area admission, casting, native mode leases, actor and effect retirement, UI release and reset.; The round-8 native correction records, strict qualification and copy-restoration receipts, earlier pushed-modal and daylight controls, and attributed visual and export evidence.
- **Executed verification:** The controller receipt for f8a7dc1b954a813a3d0fec9e7c1985c9bff05a92 records production compilation and 21 of 21 passing expanded-summoning.sprint34 tests in 21.0 seconds. The worktree was unchanged.; I matched all 17 round-8 correction attempts to their individual transaction summaries, packages, product DLLs and harnesses. The three strict producers each recorded 31 passing focused cases and complete harness compilation. Fifteen attempts qualified across 13 distinct controls. The two unsuccessful cast-control attempts remain recorded.; All 17 transaction records report registry restoration, unchanged protected saves and owner installation, and retirement of the isolated copy. The shared same-context request passed. The injected-failure requests retained their failure verdicts.; The final native cast run used product source 68bcb219c04d1ec250fcc0f23de713cbb828a99a, package SHA-256 f24ca5763d0d2d65cf22d39e2f93ee5ee08ba839cd030278bbc7596d3dcc20f8 and DLL SHA-256 8413217d234c0932b1f162143a928208bafb6b2672da21382d3541858b1c60fe. The change from that producer to H contains evidence files only.; Read-only hash checks confirmed the seated mesh, albedo, both Bearded Devil exports, loader runner and loader profile. I inspected the closer-lit daylight, walking, warm-interior and later daylight comparison images. The generator and art assets are unchanged from the enrolled starting source.; For the expired predecessor's six E3 obligations, the retained records support R4-F1 through the expiry poll and handoff-deadline refusals, R3-F1 through exact menu restoration with the replacement Player held, and R5-F1 through preservation of the initiating error, single terminal delivery and inert late callback.; The retained records support predecessor R4-F2 through the ordinary matched iterator entry counts, R5-F2 through the first native action's MainCharacter substitution and suppressed later movement, and R5-F3 through local lease release, preserved foreign Pause, and later settings recovery. These observations retain their original producer identities.
- **Source inspection only:** I traced the wrong-mode reset, synchronous reset after a failed census, queue re-baselining, omitted pushed-modal setup and remaining callback hazards in the candidate source. The supplied controls do not execute those triggers.; The cast helper now checks context after command and execution-process calls. The native cast receipt directly counts command and creator entries. Its execution-process coverage remains a source-level conclusion.
- **Required gaps:** Phase-correct partial-world reset and a reset decision that retains failed synchronous and deferred restoration checks.; Reachable pushed-modal qualification and verified controller ownership across the complete period of substituted input.; Recoverable residual, UI and fixture-setup operations across the callback boundaries identified below.; Direct native observations of subsequent ability-execution ticks and the exact owned summon's live view through destruction.
- **Limitations:** This was a read-only review. Native and build results come from the supplied controller and repository receipts. The full foreground transcript and raw machine-local runtime logs were withheld.; The closer-lit and later daylight pairs have different lighting matches. Their original captures establish presentation at ordinary scale. The newer teardown runs establish behavior only for their recorded controls.; The parent's five-source composition and the controller's eventual remote handoff and archive are outside this child review.

#### Summary

- **Delivered behavior:** The seated face, four palm-owned chain regions, creature behavior and attributed visual comparisons remain intact. The repair establishes exact cast attribution, ordinary modal admission and pop settlement, and deferred target-retirement verification. E3 remains open on reset authority, cleanup across callbacks, and the specified native evidence.
- **Scope reviewed:** Final Kyton child acceptance E1–E3, with independent review of the round-8 repair, its affected ordinary callers, the ten pending findings and the retained predecessor evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge whether the seated facial features read clearly enough at normal gameplay scale in the closer-lit daylight, warm interior and walking views.; Any eventual integration or release decision remains with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.173.0`, thread `01a23ce6-7a2f-7e23-ad1e-81e0c37d3030`, duration 982.7s, response sha256 `3ae4f030d13464ba75cd64c60ec9590dd0009cad70709aed457b3738d54bd780`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r09-5d8f24`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f8a7dc1b954a813a3d0fec9e7c1985c9bff05a92",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 are supported. E3 still permits a native reset under the wrong matched-phase mode or after a failed fixture census. A second cleanup pass can erase a queue mismatch, and the existing pushed-modal control can now stop before it exercises the lease.\n\nContinuation for Codex\n\nCarry phase-specific reset authority and unresolved restoration failures through the final reset decision. Restore the pushed-modal control's ordinary entry path. Address the callback and resource-lifetime defects in the findings, and complete the missing native observations for cast progression, the owned summon view, and the interval under substituted lease input. Reuse attributable evidence where it contains the deciding observations. Qualify changed runtime bytes with the focused gate and the affected guarded controls in the child-specific isolated copy. Preserve intentional request failures, separate protected-host restoration receipts, and the original visual producers.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for f8a7dc1b954a813a3d0fec9e7c1985c9bff05a92 records production compilation and 21 of 21 passing expanded-summoning.sprint34 tests in 21.0 seconds. The worktree was unchanged.",
      "I matched all 17 round-8 correction attempts to their individual transaction summaries, packages, product DLLs and harnesses. The three strict producers each recorded 31 passing focused cases and complete harness compilation. Fifteen attempts qualified across 13 distinct controls. The two unsuccessful cast-control attempts remain recorded.",
      "All 17 transaction records report registry restoration, unchanged protected saves and owner installation, and retirement of the isolated copy. The shared same-context request passed. The injected-failure requests retained their failure verdicts.",
      "The final native cast run used product source 68bcb219c04d1ec250fcc0f23de713cbb828a99a, package SHA-256 f24ca5763d0d2d65cf22d39e2f93ee5ee08ba839cd030278bbc7596d3dcc20f8 and DLL SHA-256 8413217d234c0932b1f162143a928208bafb6b2672da21382d3541858b1c60fe. The change from that producer to H contains evidence files only.",
      "Read-only hash checks confirmed the seated mesh, albedo, both Bearded Devil exports, loader runner and loader profile. I inspected the closer-lit daylight, walking, warm-interior and later daylight comparison images. The generator and art assets are unchanged from the enrolled starting source.",
      "For the expired predecessor's six E3 obligations, the retained records support R4-F1 through the expiry poll and handoff-deadline refusals, R3-F1 through exact menu restoration with the replacement Player held, and R5-F1 through preservation of the initiating error, single terminal delivery and inert late callback.",
      "The retained records support predecessor R4-F2 through the ordinary matched iterator entry counts, R5-F2 through the first native action's MainCharacter substitution and suppressed later movement, and R5-F3 through local lease release, preserved foreign Pause, and later settings recovery. These observations retain their original producer identities."
    ],
    "inspected": [
      "The enrolled child mission, repository instructions, validation policy, review workflow, developer report, transcript guide, controller gate receipt and prior-findings ledger.",
      "The ae626514e..f8a7dc1b9 repair diff, its three runtime producers, and affected callers for first-area admission, casting, native mode leases, actor and effect retirement, UI release and reset.",
      "The round-8 native correction records, strict qualification and copy-restoration receipts, earlier pushed-modal and daylight controls, and attributed visual and export evidence."
    ],
    "limitations": [
      "This was a read-only review. Native and build results come from the supplied controller and repository receipts. The full foreground transcript and raw machine-local runtime logs were withheld.",
      "The closer-lit and later daylight pairs have different lighting matches. Their original captures establish presentation at ordinary scale. The newer teardown runs establish behavior only for their recorded controls.",
      "The parent's five-source composition and the controller's eventual remote handoff and archive are outside this child review."
    ],
    "required_gaps": [
      "Phase-correct partial-world reset and a reset decision that retains failed synchronous and deferred restoration checks.",
      "Reachable pushed-modal qualification and verified controller ownership across the complete period of substituted input.",
      "Recoverable residual, UI and fixture-setup operations across the callback boundaries identified below.",
      "Direct native observations of subsequent ability-execution ticks and the exact owned summon's live view through destruction."
    ],
    "source_inspection_only": [
      "I traced the wrong-mode reset, synchronous reset after a failed census, queue re-baselining, omitted pushed-modal setup and remaining callback hazards in the candidate source. The supplied controls do not execute those triggers.",
      "The cast helper now checks context after command and execution-process calls. The native cast receipt directly counts command and creator entries. Its execution-process coverage remains a source-level conclusion."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The new partial-load branch always calls CaptureSharedMode. That predicate accepts either unpaused Default or empty Dialog and requires narrative absence. It can authorize ResetToMainMenu over an outdoor Dialog that the matched phase rejects. It also refuses the interior's admitted mansion dialogue, leaving the positively identified partial world loaded.",
      "blocking_rationale": "Incomplete mechanics readiness changes which native mode the request may reset. The same world and input can receive the opposite decision solely because a readiness flag is false.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Partial-world reset uses the applicable phase's mode, input and narrative contract independently of mechanics readiness.",
      "id": "R9-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 174
      },
      "priority": "P1",
      "requested_correction": "Bind partial reset authority to the matched outdoor, matched interior or shared phase as applicable. Preserve the separate native world identity check.",
      "requested_evidence": "Withhold the same readiness predicate in the original world. Show zero resets under an outdoor empty Dialog and one reset under the exact admitted interior dialogue. Retain the outdoor Default positive and replacement-world refusal.",
      "title": "Partial first-area reset uses the shared mode rule for matched phases",
      "trigger": "Mechanics readiness is incomplete while the identified outdoor world has an empty native Dialog, or while the identified interior world has its expected mansion dialogue."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "CleanupSprint25NativeReview records fixture-restored=false but retains the fixture only for selected recovery conditions. With current input, settled settings and no pending view destruction, PollSprint25NativeReview can return completion. BeginSummoningProfileReset then checks its pending fields and resets the world without consulting the failed census.",
      "blocking_rationale": "The request can report the fixture failure and still destroy the unrelated actor during the subsequent world reset.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An unresolved independent actor or scene difference prevents reset until its disposition is established.",
      "id": "R9-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1677
      },
      "priority": "P1",
      "requested_correction": "Carry an unsuccessful synchronous cleanup verdict into reset eligibility. Allow an identified control difference to settle only after the applicable references have been checked again.",
      "requested_evidence": "Keep an independent same-blueprint summon or other distinguishable unit live through ordinary same-world cleanup, with input unchanged. Show the failed census, the surviving unit and zero native resets while it remains unresolved.",
      "title": "Ordinary cleanup can reset the world after its exact census fails",
      "trigger": "An independent actor survives fixture teardown in the original world without causing a mode or input takeover."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The second EndExpandedSummoningCorrectionFixture call replaces cleaned and the cleanup receipt. Each call computes otherCreations from the queue as it exists at that call. A loss or reorder detected by the first call becomes the second call's baseline. The 16:38:56 control proves that an extra live unit remains detectable because UnitsBefore persists across calls.",
      "blocking_rationale": "Stage 7 can report referencesRestored=true and authorize reset after previously observing damage to an unrelated creation queue.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Settling the independent effect resolves its known scene difference. An observed loss or reorder of unrelated pending entries remains part of the enclosing verdict.",
      "id": "R8-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1758
      },
      "priority": "P1",
      "requested_correction": "Preserve the failed queue comparison across control settlement, or re-evaluate against the same ordered references with the attributable removals accounted for. Apply it to both cleanup reruns.",
      "requested_evidence": "Produce a distinguishable unrelated queue loss or reorder during the first cleanup alongside the known residual. Retire the control effect and show that the final verdict still records the queue discrepancy and refuses reset.",
      "title": "The repeated census forgets an earlier queue discrepancy",
      "trigger": "A native cleanup callback changes unrelated pending entries between the first queue snapshot and comparison, and the residual or independent-summon control then requests another census."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "ReviewSprint32Core still routes overhaul-pushed-modal to ReviewKytonNativeLeaseBoundary, which now requires an already-bound Dialog. The new startup list that establishes and holds that Dialog omits overhaul-pushed-modal. Its recorded 13:57:44 predecessor reached the real push and modal using the removed setup path.",
      "blocking_rationale": "This supported control can produce a failed request before reaching its fault. The historical receipt cannot qualify the changed entry path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The existing control reaches a real pushed Default lease, holds the modal through disposal, and settles after the original input returns.",
      "id": "R9-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 441
      },
      "priority": "P2",
      "requested_correction": "Connect overhaul-pushed-modal to the production-bound Dialog setup required by its current lease caller.",
      "requested_evidence": "Run that named control from its normal Default intake. Record the actual push, preserved modal and stack, local hook release, one safe withdrawal, final fixture disposition and original request verdict.",
      "title": "The existing pushed-modal control loses its Dialog setup",
      "trigger": "The admitted overhaul-pushed-modal request starts from its ordinary Default world."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The constructor snapshots all seven PublicControllers after StartMode. It replaces the expected SelectedAbilityHandler with the factory handler and verifies the pointer. The remaining slots, including HandsEquipmentController and PlaceRestMarkerHandler, are compared only to that post-callback snapshot. A substitution in one of those slots passes Current on the shared route.",
      "blocking_rationale": "The lease can enable native progression, write pause and subsequently pop the mode over an intervening controller.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Controller references used to grant the lease must have established ownership across its native transition.",
      "id": "R9-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs",
        "line": 209
      },
      "priority": "P1",
      "requested_correction": "Establish the expected references for the other controller slots used by Current from the installed engine's transition contract. Retain the push for safe withdrawal if ownership is uncertain.",
      "requested_evidence": "Substitute one independently identifiable controller, such as HandsEquipmentController, on the actual Default push return. Observe refusal, preservation and zero request-driven native writes while held, followed by one settlement after its native reference returns.",
      "title": "A different public controller substituted during the push still becomes the lease baseline",
      "trigger": "A native StartMode callback replaces a public controller while leaving the factory pointer and selected-ability handler intact."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "KytonSettleResidualControl requires the independent effect to be live and unmarked on every call. It then calls Destroy and can return false before the destroyer finishes. On retry, ShouldBeDestroyed or Destroyed makes the initial survival check fail permanently, so releaseBlueprint is unreachable.",
      "blocking_rationale": "An ordinary temporary interruption can strand the exact temporary blueprint registration and prevent restoration even after the original input returns.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once preservation has been witnessed and the control has requested its own effect's retirement, recovery resumes from that point.",
      "id": "R9-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs",
        "line": 758
      },
      "priority": "P2",
      "requested_correction": "Retain the completed preservation observation and retirement request across polls, then verify removal and release the exact registration.",
      "requested_evidence": "Transfer input on the independent effect's actual Destroy return. Show zero unauthorized destroyer ticks, followed by effect removal and exact blueprint release after input returns.",
      "title": "Independent residual retirement cannot resume after its first mark",
      "trigger": "Input changes after the control marks its independent effect but before the guarded destroyer tick, or the effect needs another tick to retire."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "handedOff is assigned only when ObserveKytonResidualMarkBoundary returns normally. CleanupSprint25NativeReview can already have installed the deferred fixture before its progress write or observer unpatch throws. The caller's finally then clears KytonSettleResidualControl. With input still substituted, local cleanup cannot release the resources and can replace the initiating error with its generic cleanup exception.",
      "blocking_rationale": "The deferred fixture can survive with no caller able to retire the independent effect and remove its registry entry.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once deferred recovery accepts the fixture, its resource-release callback survives an exceptional return from the observer.",
      "id": "R9-F6",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1551
      },
      "priority": "P2",
      "requested_correction": "Determine custody on exceptional exits as well as normal returns. Keep a reachable release path for each acquired resource and retain the initiating error alongside cleanup errors.",
      "requested_evidence": "Induce a bounded failure after the deferred fixture is installed. Show the original failure, preservation while input is foreign, and eventual effect, hook and registry release under the recovered context.",
      "title": "An exception after deferred handoff can discard the residual release callback",
      "trigger": "Progress reporting or observer removal fails after the first owned mark has transferred the fixture to deferred recovery."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The finally block captures cleanupError but calls visible(), dereferences the current Dialog to read its CanvasGroup, and writes the progress row before throwing the saved aggregate. A missing or destroyed panel, or a failed progress write, can replace the observer and cleanup exceptions with a diagnostic exception.",
      "blocking_rationale": "The terminal record can lose the failure that initiated rollback even though the marker release was attempted.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "UI observations and evidence publication preserve the initiating exception and independently retain any release or reporting error.",
      "id": "R9-F7",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs",
        "line": 279
      },
      "priority": "P2",
      "requested_correction": "Make the unwind observations tolerate a missing native surface and protect the saved errors across the fallible evidence write.",
      "requested_evidence": "Remove the acquired panel reference or obstruct the unwind progress write while terminal result delivery remains available. Verify marker disposition, preserved initiating and secondary errors, and one terminal result.",
      "title": "UI unwind diagnostics can replace the errors they are recording",
      "trigger": "The narrative panel disappears during setup failure, or the progress file becomes unwritable while the failure unwinds."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "After a successful cast, CastExpandedSummoningOwnTier removes appearance buffs and calls PlaceExpandedSummoningUnit without another fixture check. Placement calls Translocate and then obtains the grid from the current Game.Instance.CurrentScene. The matched control's settings setup has the same unchecked sequence between the native brain setter, turn-based setter and subsequent brain write at ExpandedSummoningSatyr32.cs lines 112\u2013120.",
      "blocking_rationale": "A native callback can leave the next request operation writing settings under foreign input or indexing the fixture unit in the replacement area's grid.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Setup stops at a callback that transfers custody, while retaining already acquired actors and settings for recovery.",
      "id": "R9-F8",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
        "line": 749
      },
      "priority": "P1",
      "requested_correction": "Carry fixture admission through post-cast placement and the distinguishable-settings setup. Verify the destination grid still belongs to the admitted scene before mutating it.",
      "requested_evidence": "Change custody on the native placement or appearance callback and on an early matched setup setter. Observe an untouched replacement grid, zero later settings writes while held, and exact recovery of acquired state.",
      "title": "Post-cast placement and matched settings setup can continue after custody changes",
      "trigger": "A native appearance, translocation or settings callback changes the current world or idle handler before the next setup operation."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The 17:11:30 control substitutes input in the summon-rule postfix and counts UnitCommand.Tick and EntityCreationController.Tick. It observes zero of both. It does not count AbilityExecutionProcess.Tick, which can advance the cast without entering either counted method. All cast-context refusals use the same diagnostic.",
      "blocking_rationale": "The receipt cannot distinguish immediate refusal from an extra execution-process advance followed by a later refusal.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The native observation distinguishes every subsequent request-driven cast advance covered by the repair.",
      "id": "R7-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs",
        "line": 577
      },
      "priority": "P2",
      "requested_correction": "Supply the missing execution-process observation from retained evidence if available. Otherwise extend the bounded cast control to observe the exact process after the native callback.",
      "requested_evidence": "Identify the last admitted command or process return, then show zero subsequent command, execution-process and creator advances while input is substituted. Preserve the existing matched-settings recovery evidence.",
      "title": "The cast control does not measure execution-process advancement",
      "trigger": "The cast loses input inside the native summon call before the helper's synchronous execution loop has finished."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Withdrawal stores unit.View?.gameObject, which can be null. RetireUnregisteredKytonActor accepts an absent view, and the final predicate accepts a null saved value. The qualifying record positively identifies a live view for the independent summon. For the owned summon it reports only the final derived retirement boolean and actor ID.",
      "blocking_rationale": "The same evidence can be produced when the owned view was absent at withdrawal, so it cannot establish destruction of the exact live owned view.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The deciding control positively observes the owned actor's live view and the later destruction of that same Unity object before reset.",
      "id": "R8-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
        "line": 465
      },
      "priority": "P2",
      "requested_correction": "Bind the control's retirement observation to a positively identified live owned view. Reuse an immutable observation if it already contains both ends of that lifetime.",
      "requested_evidence": "Record the owned unit and live view identity before withdrawal, exact queue removal, disposal and later destruction of that reference, and the subsequent reset. Keep the independent actor and view identified separately.",
      "title": "The owned summon's live view is missing from the retirement evidence",
      "trigger": "The cast control reports withdrawnSummonActorsAndViewsRetired after the queued unit has been removed."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "ObserveKytonLeasePush unpatches the StopMode and IsPaused observers before it installs the after-blocked-poll observation. The foreign handler remains installed across fixture disposal and the ordinary recovery poll. The later pauseWritesHeld and popsHeld fields therefore report counts that stopped earlier.",
      "blocking_rationale": "A request-driven pause write or attempted pop during that unobserved interval would escape the reported zero counts.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Native stop and pause-write observations cover the full interval from substitution through the deciding recovery poll.",
      "id": "R8-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonClosureBoundaryControls.cs",
        "line": 496
      },
      "priority": "P2",
      "requested_correction": "Keep attributable observers active through the held-input poll, or supply equivalent retained observations covering the interval. Release the observers independently.",
      "requested_evidence": "For the selected-handler substitution, show zero native ticks, pause writes and pop attempts through the last poll before original input returns, then one actual safe settlement.",
      "title": "The push control stops measuring pause writes and pops before input returns",
      "trigger": "The lease constructor refuses the substituted handler and ordinary teardown and Stage 7 run while that handler is still installed."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R7-F2",
      "rationale": "The 16:59:03 matched control demonstrates both interrupted settings sequences, zero intervening clock writes and eventual restoration. The cast source now guards the command and process loop. The 17:11:30 observation omits subsequent execution-process entries, leaving the cast half open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F4",
      "rationale": "The modal and pop controls now use the ordinary fixture predicate. The 16:33:06 run measured zero pushes under the modal. The 16:34:33 run held the returned Dialog stack, observed one native pop, settled with the original intake current and restored the fixture. R9-F3 concerns a separate existing control omitted from startup."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F7",
      "rationale": "At 16:41:48 the marker retired despite the panel changing to alpha 0.35. The changed panel and both error causes were retained. The 16:43:12 terminal Dialog control preserved the substituted idle handler and stack with zero resets. R9-F7 concerns the new diagnostic read and write after those release attempts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "The 16:25:10 first-area control records zero foreign resets, positive identification of the partial original, one native reset, empty-menu restoration and the original failed request. R9-F1 concerns which other phase contexts the new partial-load branch accepts or rejects."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F2",
      "rationale": "The Kyton cast binds ownership to both the exact initiator and AbilityData and disables blueprint-only fallback. At 17:11:30 the independent same-blueprint actor and its live view survived the measured withdrawal, with the unrelated entries in order."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R8-F3",
      "rationale": "The revised cleanup reaches the unregistered-actor path and retains a captured non-null view until Unity destruction. The qualifying receipt does not establish that the owned actor had that live view at the start of the observation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R8-F4",
      "rationale": "The selected-handler ownership correction is present. The 17:00:31 run proves constructor refusal and later one-pop settlement. Its stop and pause observers were already removed during part of the claimed held-input interval."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R8-F5",
      "rationale": "The 16:38:56 run correctly retained the extra live unit, failed the full census and made zero resets. A repeated census still loses an earlier unrelated queue discrepancy because it takes a fresh queue baseline."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F6",
      "rationale": "The 16:40:20 setup fault occurred before deferred handoff. The original caller retired the effects and exact registry entry, and the request retained its initiating failure, one delivery and verified outer restoration. R9-F6 covers an exception after deferred recovery has accepted the fixture."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F7",
      "rationale": "The 16:37:28 control kept the next-frame target obligation pending with zero resets during input substitution. After return it recorded exact target withdrawal and destruction of the view, blueprint and faction before the single reset. Stage 7 also retains an unverified observation through its deadline."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r09-5d8f24",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated face, four palm-owned chain regions, creature behavior and attributed visual comparisons remain intact. The repair establishes exact cast attribution, ordinary modal admission and pop settlement, and deferred target-retirement verification. E3 remains open on reset authority, cleanup across callbacks, and the specified native evidence.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the seated facial features read clearly enough at normal gameplay scale in the closer-lit daylight, warm interior and walking views.",
      "Any eventual integration or release decision remains with the owner."
    ],
    "scope_reviewed": "Final Kyton child acceptance E1\u2013E3, with independent review of the round-8 repair, its affected ordinary callers, the ten pending findings and the retained predecessor evidence.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
