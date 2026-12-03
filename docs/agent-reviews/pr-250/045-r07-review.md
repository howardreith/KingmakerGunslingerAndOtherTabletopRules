<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r07-review part=1/1 sha256=4865575ea3d22aed47c6865f29e20a998d3554904ff51d89b3f0b59f657ede61 -->
### Codex GPT-6.2 Astra — review — round 7 — candidate `ed3ed817ef`

**Decision:** `changes_required` — E1 and E2 retain their original evidence. Five round-6 repairs are verified. R6-F1 remains open because a first-area refusal can still reset a world whose mode was never admitted. E3 also has paths that can retire a live blueprint, lose a partially acquired fixture, or continue native operations after input changes.

## Continuation for Codex

Trace reset authority through admission failure and terminal expiry. Carry outstanding fixture and control resources through recovery, and recheck authority at the native transitions identified in the findings. Use the existing bounded controls to observe the actual writes, registrations, mode changes and retirements. Resolve the recorded idle-Dialog failure against its original evidence. Keep qualification within the Kyton child, its guarded copy and its existing budget. Bind affected runs to their strict producer and retain the original visual evidence.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — First-area admission failure can still reset a foreign mode
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:924`; acceptance: E3
- Trigger: The outdoor comparison reaches its identified world in Pause with no selected ability, message box or narrative overlay.
- Expected: Every pre-fixture reset uses authority appropriate to the phase, including when first-area admission fails before the recovery predicate is assigned.
- Actual: CaptureKytonComparisonMode calls Require("intake") before returning. If it throws, _kytonProfileResetContext is unset. The fallback accepts idle targeting and a closed narrative, so it can call ResetToMainMenu while the foreign Pause remains active. The shared startup control also installs _kytonAfterBlockedRecoveryPoll, which selects Stage 7 before the ordinary initial reset attempt.
- Why it blocks / does not: A correct refusal can still tear down the loaded world and the interaction that caused the refusal.
- Requested correction: Cover the unbound first-area path without weakening the existing identity check for a partially loaded world. Let production logic decide whether a refused reset enters recovery.
- Requested evidence: Hold an idle-input foreign Pause through failed matched admission and the actual initial reset decision. Record the unchanged stack and world, zero native resets under Pause, and bounded settlement or terminal refusal according to the authority established.

**R7-F1** · P1 · defect · blocks readiness — A reset timeout can retire the loaded main character's blueprint
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:1006`; acceptance: E3
- Trigger: Shared setup refuses before creating a fixture, and foreign input persists until Stage 7 expires while the identified area and MainCharacter remain loaded.
- Expected: Terminal cleanup releases independent hooks and retains private dependencies still used by a loaded world.
- Actual: FinishKytonNativeProfile counts only a deferred fixture or Default lease as pending. With neither present, KytonProfileWorldExact permits retirement of the preset and private actor. World identification itself established that this actor blueprint belongs to the live MainCharacter.
- Why it blocks / does not: A bounded reset refusal can schedule destruction of the blueprint still used by the main character in the world the runner preserved.
- Requested correction: Carry a pending pre-fixture reset into terminal accounting and establish that the live world has released the private actor before retiring its blueprint.
- Requested evidence: Keep the startup interruption through the actual expiry poll. Verify one failed terminal result, zero resets, released hooks, and a live main-character blueprint after Unity has had a frame to process destruction.

**R7-F2** · P1 · defect · blocks readiness — Phase setup and grouped rollback continue after a native callback changes input
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs:106`; acceptance: E3
- Trigger: Activation installs Pause or a replacement handler on the first iterator entry, or an engagement or brain-setting callback changes input during restoration.
- Expected: A native callback that changes phase ownership stops the next native operation and preserves unfinished rollback for the original context.
- Actual: ReviewSprint32 calls Activate and immediately clears IsPaused, then enters the core iterator. The outdoor path can create the hostile and reach the global EntityCreator.Tick in CastExpandedSummoningVariant before the next outer check. A takeover during the target or summon callback has the same unchecked continuation. In reverse, RestoreSettings proceeds from engagement and brain restoration to the turn-based setting and Activate in its finally. The new clock check runs after this group.
- Why it blocks / does not: One callback can cause the runner to clear a foreign pause, register queued actors, or apply further settings under replacement input.
- Requested correction: Check the applicable Kyton context between effectful settings, actor acquisition and registration. Track completed restoration steps so recovery can resume safely after an earlier settings callback.
- Requested evidence: Use the real activation return during setup and an earlier native setter during rollback. Measure pause, target creation, creator entries and subsequent settings operations while the substitute is held. Confirm exact settlement on return.

**R7-F3** · P2 · defect · blocks readiness — The queued-target caller drops a fixture whose rollback must wait
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:739`; acceptance: E3
- Trigger: Input changes after the actual outdoor target is queued and remains foreign when the induced setup error unwinds.
- Expected: A partial target rollback retains its initiating error and every outstanding native dependency until retirement can finish.
- Actual: RunKytonQueuedTargetControl owns its fixture in a local variable. EndExpandedSummoningCorrectionFixture can withdraw the queued target and correctly defer actor retirement. The caller then throws on !cleaned. It sets _kytonQueuedRetirement only after successful cleanup and never transfers this refused fixture to deferred recovery.
- Why it blocks / does not: The runner loses the references needed to settle the caster, target view, private blueprint and faction before a later world reset.
- Requested correction: Transfer an interrupted queued-target rollback to the bounded recovery path, including its original error and next-frame retirement obligations.
- Requested evidence: Change only input at the actual outdoor target queue boundary. Verify exact withdrawal and unrelated queue order, preserve the original error, then observe the caster, target view and both dependencies retire before reset.

**R7-F4** · P1 · defect · blocks readiness — Default lease transitions can push under a modal or abandon a completed pop
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs:178`; acceptance: E3
- Trigger: A message box appears immediately before entry from idle Dialog, or the handler changes as a deferred native Default pop returns.
- Expected: Acquiring a lease requires current phase and input authority before the native push. Recovery remembers a completed pop if the remaining intake is temporarily unavailable.
- Actual: The Default constructor checks narrative and selected ability before StartMode, but checks the message box in Current only after the push. Shared borrowing can also snapshot a substituted idle handler as its active controller. During Stage 7, RestoreNativeMode throws if the intake controllers differ after StopMode. A handler substitution on the pop return therefore reaches terminal finalization immediately.
- Why it blocks / does not: The lease can change a stack already occupied by foreign input, or abandon pending settings and actors after successfully popping its own mode.
- Requested correction: Validate the source context immediately before borrowing or pushing Default. Distinguish successful withdrawal of the owned mode from subsequent controller recovery.
- Requested evidence: Present the modal before real lease acquisition and count native pushes. In the deferred-release case, substitute the handler on the real StopMode return. Verify one pop, continued bounded recovery and exact settlement after the handler returns.

**R7-F5** · P2 · defect · blocks readiness — Iterator disposal can change the next actor's combat state after takeover
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.InfernalBodies34.cs:594`; acceptance: E3
- Trigger: An interrupt or LeaveCombat callback changes input or Player while the ordinary motion iterator is disposing its actors.
- Expected: A takeover during command or combat cleanup preserves subsequent actors and the current Player until the admitted context returns.
- Actual: Infernal motion cleanup checks ownsCleanup once, then interrupts commands, leaves combat on the owner and target, and calls Game.Instance.Player.UpdateIsInCombat(). The enclosing two-owner loop similarly interrupts each actor under one initial check. The later per-actor destruction guard runs after those changes.
- Why it blocks / does not: A callback from the first actor can cause cleanup to change another actor's commands or combat state, including updating a replacement Player.
- Requested correction: Carry the per-actor authority check through command and combat cleanup in the affected infernal and overhaul iterator finalizers.
- Requested evidence: Change ownership on the first real interrupt or combat-exit return. Observe the second actor's command and combat state, and count Player combat updates before and after recovery.

**R7-F6** · P2 · defect · blocks readiness — The residual drain can mark effects after teardown authority changes
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs:22192`; acceptance: E3
- Trigger: Input changes on the final bounded destroyer pass or while the fallback marks the first of two attributable residuals.
- Expected: Each explicit residual destruction requires both attribution and current teardown authority.
- Actual: The residual fallback calls owned.Destroy() based solely on attribution. It does not check current fixture authority between marks or after the eighth destroyer tick. The guard on the final Tick runs after destruction has already been requested.
- Why it blocks / does not: A later engine tick can retire an effect marked while another context owned the world.
- Requested correction: Apply the Kyton teardown predicate at each explicit residual mark and retain unprocessed owned effects for recovery.
- Requested evidence: Change input on the last drain tick or first owned effect's Destroy return. Verify the next owned effect stays unmarked, an unrelated reference survives, and the original context settles only attributable residuals.

**R7-F7** · P2 · defect · blocks readiness — New control-owned UI can survive an observer setup failure
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs:208`; acceptance: E3
- Trigger: The pushed-modal path fails before reaching its modal observation, or the daylight teardown observer cannot attach after the panel becomes visible.
- Expected: A control accounts for each resource from acquisition and can unwind it independently when a later prerequisite fails.
- Actual: The pushed-modal control starts its own Dialog, but its release action is scheduled only after the later modal observation succeeds. An intervening lease, presentation or observer failure leaves recovery waiting for the control's own Dialog to disappear. The daylight narrative control likewise installs its marker and visible panel before entering an observer that can throw, with release armed inside the successful observation.
- Why it blocks / does not: A failed control can itself prevent exact in-process restoration until timeout and obscure the initiating error.
- Requested correction: Make restoration of the exact control-owned Dialog, panel and marker reachable from failure paths as soon as each is acquired. Preserve intervening foreign state.
- Requested evidence: Induce one bounded failure after the control acquires its UI and before the deciding observation. Record the initiating error, restoration of the exact control resources, independent hook release and a single terminal result.

**R7-F8** · P2 · evidence_gap · blocks readiness — The admitted idle-Dialog startup failure is unclassified
- Location: `docs/evidence/tabletop-followup-s4/kyton/README.md:289`; acceptance: E3
- Trigger: A shared first-area request starts in the idle Dialog configuration accepted by CaptureSharedMode.
- Expected: A failure on an admitted first-area mode is attributable to an observed change of ownership or corrected on the supported route.
- Actual: The 13:09 pushed-lease attempt entered from idle Dialog and stopped at 'before shared clock' with zero resets and recovery still pending. The qualifying 13:57 run starts the shared phase in Default and introduces Dialog immediately before lease acquisition. Its observations resolve the pushed-modal rollback question only.
- Why it blocks / does not: CaptureSharedMode explicitly admits idle Dialog. The evidence leaves open whether ordinary setup invalidates that admitted context itself.
- Requested correction: Identify what changed between idle-Dialog intake and the failing shared-clock check. Use retained observations where sufficient and correct any request-induced loss.
- Requested evidence: Show the deciding stack, controller, pause, narrative or pending-action difference at that boundary. If the input stayed admissible, demonstrate progression and settlement from that intake on the corrected producer.

#### Prior finding assessments

- **R6-F1** — `fix_rejected` — The 13:03 startup-input run held the occupied handler across two Stage 7 polls, counted zero resets while held and one after return. The initial reset is diverted by the observer, and the unbound first-area fallback still permits a reset under foreign Pause.
- **R6-F2** — `fix_verified` — The constructor binds the applicable predicate before acquisition. The 13:04 caster control recorded zero creator ticks, withdrawal of the exact caster entry, both unrelated entries in order, hook release and later reference settlement. R7-F3 concerns a separate caller losing its target fixture after the predicate correctly refuses cleanup.
- **R6-F3** — `fix_verified` — The shared predicate checks eligible mode and native narrative visibility before creating a fixture. The 13:06 visible-panel control preserved actors and settings with idle targeting, and the 13:26 ordinary shared positive progressed. The separate idle-Dialog startup observation is addressed in R7-F8.
- **R6-F4** — `fix_verified` — Actual daylight disposal preserved the narrative panel, live summon and marked entity with zero destroyer ticks. The pushed lease preserved its stack under a modal and recovered to Dialog. The borrowed modal case released local hooks without a native mode write.
- **R6-F5** — `fix_verified` — The 13:17 control substituted input on the real activation return. The deferred path recorded zero final clock writes while held, released the observer and performed one clock write after return. This verifies the clock boundary named in the finding.
- **R6-F6** — `fix_verified` — The qualifying 13:55 two-actor run observed one native Destroy return for the first actor and zero for its sibling. The sibling remained live and unmarked with its exact equipment and summon buff. The later recovery restored the fixture census.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository instructions, validation policy, workflow, developer report, transcript pointer, candidate gate receipt and prior findings ledger.; The 16-file repair from 1a92a41d to ed3ed817, including the intermediate producer changes, its native controls, and the affected reset, creation, mode, settings and destruction callers.; The visual review packet, closer-lit and later daylight pairs, walking and interior pairs, export checks, producer-specific native observations and guarded restoration receipts.
- **Executed verification:** The controller receipt for ed3ed817 records production compilation and 21 of 21 passing expanded-summoning.sprint34 tests in 7.5 seconds. Its log SHA-256 is 7e1d482879db33901fd715410ae4ec1a0f2fbb41b270323f9ac9a5150afe456e.; The strict receipts for ce802cfc and 8043f424 each record 31 selected tests with zero failures, matching compiler and packaged DLL hashes, and complete pinned harness compilation. The candidate and 8043f424 have the same src tree.; I matched all 16 new session records to their package, product DLL, harness and guarded transaction. Fourteen executions qualified across 13 distinct controls. Three qualifying requests passed and eleven retained their intended FAIL. The two incomplete attempts remain recorded. All 16 transactions report registry restoration, unchanged owner installation and 95 protected saves, and isolated-copy retirement.; I verified the enrolled mission hash and both infernal mesh hashes. The retained export checks report three passing chain geometry cases and zero atlas crossings or seam mismatches for both models. The four requested native comparison images are unchanged from the transferred visual source.; The original #248 records separately support queued-target withdrawal and next-frame dependency retirement, attributable residual removal with the foreign reference reported, and matched daylight disposal in the original and replacement worlds.; For the predecessor enrollment, R3-F1 held the replacement Player through menu resubscription, clone retirement and hook release with zero loads. R4-F1 retained the deadline at handoff and recorded late delivery after the Stage 3 expiry poll with one terminal attempt and zero loads. R5-F1 retained the initiating error and profile-write failure through an inert later callback.; For that same predecessor, R4-F2 recorded zero matched iterator entries after interruption and one on the positive route. R5-F2 recorded one native action return, zero subsequent movement and zero observer entries with the old anchor still in the party. R5-F3 recorded local hook release, preserved foreign Pause and pending settings, followed by settlement in the original context.
- **Source inspection only:** The additional failure paths below were traced through the candidate's ordinary callers and exception handlers. The qualifying controls establish the observations described in their records. The predicted consequences at the other callback boundaries have not been observed on this candidate.
- **Required gaps:** Establish safe behavior at the first unadmitted reset decision and at terminal expiry while the original world is still loaded.; Establish custody through interrupted phase setup, queued-target rollback, native mode transitions, command cleanup and residual retirement.; Show that control setup failures release their own stimuli and explain the first-area idle-Dialog refusal.
- **Limitations:** This was a read-only review. The controller receipt confirms the candidate gate. Native observations come from the identified producer records. The foreground transcript contains the gate pointer only.; The closer-lit daylight pair and the later daylight pair have different lighting matches. The new cleanup sessions supply no new visual observations.; The first pushed-lease attempt and first two-actor attempt verified protected-host restoration but did not reach their deciding native observations.

#### Summary

- **Delivered behavior:** The seated face, four palm-owned chain regions, matched visual packet and Bearded Devil export evidence are preserved. The repair demonstrates several safe acquisition and retirement boundaries. E3 remains incomplete on the paths identified above.
- **Scope reviewed:** Final Kyton child acceptance E1, E2 and E3 for draft PR #250, including the six pending round-6 findings and the behavior affected by their repair.
- **Pending later-phase work:** none
- **Unresolved questions:** Which native predicate changed before the shared clock in the first idle-Dialog attempt, and did the request itself cause that change?
- **Remaining owner review:** Judge whether the seated brow and facial definition read clearly enough at ordinary gameplay scale across the closer-lit daylight, warm interior and walking views.; Integration and release decisions remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.173.0`, thread `01a23c38-5407-7090-a3ee-67455fea973b`, duration 1219.1s, response sha256 `6415074196751a8043c2b6c3ac025f89bf19814ba73b695f94edca6148b76a33`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r07-c3e5f0`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ed3ed817ef2d588661400f0048a8fe34de5c56d7",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 retain their original evidence. Five round-6 repairs are verified. R6-F1 remains open because a first-area refusal can still reset a world whose mode was never admitted. E3 also has paths that can retire a live blueprint, lose a partially acquired fixture, or continue native operations after input changes.\n\n## Continuation for Codex\n\nTrace reset authority through admission failure and terminal expiry. Carry outstanding fixture and control resources through recovery, and recheck authority at the native transitions identified in the findings. Use the existing bounded controls to observe the actual writes, registrations, mode changes and retirements. Resolve the recorded idle-Dialog failure against its original evidence. Keep qualification within the Kyton child, its guarded copy and its existing budget. Bind affected runs to their strict producer and retain the original visual evidence.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for ed3ed817 records production compilation and 21 of 21 passing expanded-summoning.sprint34 tests in 7.5 seconds. Its log SHA-256 is 7e1d482879db33901fd715410ae4ec1a0f2fbb41b270323f9ac9a5150afe456e.",
      "The strict receipts for ce802cfc and 8043f424 each record 31 selected tests with zero failures, matching compiler and packaged DLL hashes, and complete pinned harness compilation. The candidate and 8043f424 have the same src tree.",
      "I matched all 16 new session records to their package, product DLL, harness and guarded transaction. Fourteen executions qualified across 13 distinct controls. Three qualifying requests passed and eleven retained their intended FAIL. The two incomplete attempts remain recorded. All 16 transactions report registry restoration, unchanged owner installation and 95 protected saves, and isolated-copy retirement.",
      "I verified the enrolled mission hash and both infernal mesh hashes. The retained export checks report three passing chain geometry cases and zero atlas crossings or seam mismatches for both models. The four requested native comparison images are unchanged from the transferred visual source.",
      "The original #248 records separately support queued-target withdrawal and next-frame dependency retirement, attributable residual removal with the foreign reference reported, and matched daylight disposal in the original and replacement worlds.",
      "For the predecessor enrollment, R3-F1 held the replacement Player through menu resubscription, clone retirement and hook release with zero loads. R4-F1 retained the deadline at handoff and recorded late delivery after the Stage 3 expiry poll with one terminal attempt and zero loads. R5-F1 retained the initiating error and profile-write failure through an inert later callback.",
      "For that same predecessor, R4-F2 recorded zero matched iterator entries after interruption and one on the positive route. R5-F2 recorded one native action return, zero subsequent movement and zero observer entries with the old anchor still in the party. R5-F3 recorded local hook release, preserved foreign Pause and pending settings, followed by settlement in the original context."
    ],
    "inspected": [
      "The enrolled mission, repository instructions, validation policy, workflow, developer report, transcript pointer, candidate gate receipt and prior findings ledger.",
      "The 16-file repair from 1a92a41d to ed3ed817, including the intermediate producer changes, its native controls, and the affected reset, creation, mode, settings and destruction callers.",
      "The visual review packet, closer-lit and later daylight pairs, walking and interior pairs, export checks, producer-specific native observations and guarded restoration receipts."
    ],
    "limitations": [
      "This was a read-only review. The controller receipt confirms the candidate gate. Native observations come from the identified producer records. The foreground transcript contains the gate pointer only.",
      "The closer-lit daylight pair and the later daylight pair have different lighting matches. The new cleanup sessions supply no new visual observations.",
      "The first pushed-lease attempt and first two-actor attempt verified protected-host restoration but did not reach their deciding native observations."
    ],
    "required_gaps": [
      "Establish safe behavior at the first unadmitted reset decision and at terminal expiry while the original world is still loaded.",
      "Establish custody through interrupted phase setup, queued-target rollback, native mode transitions, command cleanup and residual retirement.",
      "Show that control setup failures release their own stimuli and explain the first-area idle-Dialog refusal."
    ],
    "source_inspection_only": [
      "The additional failure paths below were traced through the candidate's ordinary callers and exception handlers. The qualifying controls establish the observations described in their records. The predicted consequences at the other callback boundaries have not been observed on this candidate."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "CaptureKytonComparisonMode calls Require(\"intake\") before returning. If it throws, _kytonProfileResetContext is unset. The fallback accepts idle targeting and a closed narrative, so it can call ResetToMainMenu while the foreign Pause remains active. The shared startup control also installs _kytonAfterBlockedRecoveryPoll, which selects Stage 7 before the ordinary initial reset attempt.",
      "blocking_rationale": "A correct refusal can still tear down the loaded world and the interaction that caused the refusal.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every pre-fixture reset uses authority appropriate to the phase, including when first-area admission fails before the recovery predicate is assigned.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 924
      },
      "priority": "P1",
      "requested_correction": "Cover the unbound first-area path without weakening the existing identity check for a partially loaded world. Let production logic decide whether a refused reset enters recovery.",
      "requested_evidence": "Hold an idle-input foreign Pause through failed matched admission and the actual initial reset decision. Record the unchanged stack and world, zero native resets under Pause, and bounded settlement or terminal refusal according to the authority established.",
      "title": "First-area admission failure can still reset a foreign mode",
      "trigger": "The outdoor comparison reaches its identified world in Pause with no selected ability, message box or narrative overlay."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "FinishKytonNativeProfile counts only a deferred fixture or Default lease as pending. With neither present, KytonProfileWorldExact permits retirement of the preset and private actor. World identification itself established that this actor blueprint belongs to the live MainCharacter.",
      "blocking_rationale": "A bounded reset refusal can schedule destruction of the blueprint still used by the main character in the world the runner preserved.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Terminal cleanup releases independent hooks and retains private dependencies still used by a loaded world.",
      "id": "R7-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 1006
      },
      "priority": "P1",
      "requested_correction": "Carry a pending pre-fixture reset into terminal accounting and establish that the live world has released the private actor before retiring its blueprint.",
      "requested_evidence": "Keep the startup interruption through the actual expiry poll. Verify one failed terminal result, zero resets, released hooks, and a live main-character blueprint after Unity has had a frame to process destruction.",
      "title": "A reset timeout can retire the loaded main character's blueprint",
      "trigger": "Shared setup refuses before creating a fixture, and foreign input persists until Stage 7 expires while the identified area and MainCharacter remain loaded."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "ReviewSprint32 calls Activate and immediately clears IsPaused, then enters the core iterator. The outdoor path can create the hostile and reach the global EntityCreator.Tick in CastExpandedSummoningVariant before the next outer check. A takeover during the target or summon callback has the same unchecked continuation. In reverse, RestoreSettings proceeds from engagement and brain restoration to the turn-based setting and Activate in its finally. The new clock check runs after this group.",
      "blocking_rationale": "One callback can cause the runner to clear a foreign pause, register queued actors, or apply further settings under replacement input.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A native callback that changes phase ownership stops the next native operation and preserves unfinished rollback for the original context.",
      "id": "R7-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs",
        "line": 106
      },
      "priority": "P1",
      "requested_correction": "Check the applicable Kyton context between effectful settings, actor acquisition and registration. Track completed restoration steps so recovery can resume safely after an earlier settings callback.",
      "requested_evidence": "Use the real activation return during setup and an earlier native setter during rollback. Measure pause, target creation, creator entries and subsequent settings operations while the substitute is held. Confirm exact settlement on return.",
      "title": "Phase setup and grouped rollback continue after a native callback changes input",
      "trigger": "Activation installs Pause or a replacement handler on the first iterator entry, or an engagement or brain-setting callback changes input during restoration."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "RunKytonQueuedTargetControl owns its fixture in a local variable. EndExpandedSummoningCorrectionFixture can withdraw the queued target and correctly defer actor retirement. The caller then throws on !cleaned. It sets _kytonQueuedRetirement only after successful cleanup and never transfers this refused fixture to deferred recovery.",
      "blocking_rationale": "The runner loses the references needed to settle the caster, target view, private blueprint and faction before a later world reset.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A partial target rollback retains its initiating error and every outstanding native dependency until retirement can finish.",
      "id": "R7-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 739
      },
      "priority": "P2",
      "requested_correction": "Transfer an interrupted queued-target rollback to the bounded recovery path, including its original error and next-frame retirement obligations.",
      "requested_evidence": "Change only input at the actual outdoor target queue boundary. Verify exact withdrawal and unrelated queue order, preserve the original error, then observe the caster, target view and both dependencies retire before reset.",
      "title": "The queued-target caller drops a fixture whose rollback must wait",
      "trigger": "Input changes after the actual outdoor target is queued and remains foreign when the induced setup error unwinds."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The Default constructor checks narrative and selected ability before StartMode, but checks the message box in Current only after the push. Shared borrowing can also snapshot a substituted idle handler as its active controller. During Stage 7, RestoreNativeMode throws if the intake controllers differ after StopMode. A handler substitution on the pop return therefore reaches terminal finalization immediately.",
      "blocking_rationale": "The lease can change a stack already occupied by foreign input, or abandon pending settings and actors after successfully popping its own mode.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Acquiring a lease requires current phase and input authority before the native push. Recovery remembers a completed pop if the remaining intake is temporarily unavailable.",
      "id": "R7-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs",
        "line": 178
      },
      "priority": "P1",
      "requested_correction": "Validate the source context immediately before borrowing or pushing Default. Distinguish successful withdrawal of the owned mode from subsequent controller recovery.",
      "requested_evidence": "Present the modal before real lease acquisition and count native pushes. In the deferred-release case, substitute the handler on the real StopMode return. Verify one pop, continued bounded recovery and exact settlement after the handler returns.",
      "title": "Default lease transitions can push under a modal or abandon a completed pop",
      "trigger": "A message box appears immediately before entry from idle Dialog, or the handler changes as a deferred native Default pop returns."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Infernal motion cleanup checks ownsCleanup once, then interrupts commands, leaves combat on the owner and target, and calls Game.Instance.Player.UpdateIsInCombat(). The enclosing two-owner loop similarly interrupts each actor under one initial check. The later per-actor destruction guard runs after those changes.",
      "blocking_rationale": "A callback from the first actor can cause cleanup to change another actor's commands or combat state, including updating a replacement Player.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A takeover during command or combat cleanup preserves subsequent actors and the current Player until the admitted context returns.",
      "id": "R7-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.InfernalBodies34.cs",
        "line": 594
      },
      "priority": "P2",
      "requested_correction": "Carry the per-actor authority check through command and combat cleanup in the affected infernal and overhaul iterator finalizers.",
      "requested_evidence": "Change ownership on the first real interrupt or combat-exit return. Observe the second actor's command and combat state, and count Player combat updates before and after recovery.",
      "title": "Iterator disposal can change the next actor's combat state after takeover",
      "trigger": "An interrupt or LeaveCombat callback changes input or Player while the ordinary motion iterator is disposing its actors."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The residual fallback calls owned.Destroy() based solely on attribution. It does not check current fixture authority between marks or after the eighth destroyer tick. The guard on the final Tick runs after destruction has already been requested.",
      "blocking_rationale": "A later engine tick can retire an effect marked while another context owned the world.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each explicit residual destruction requires both attribution and current teardown authority.",
      "id": "R7-F6",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.cs",
        "line": 22192
      },
      "priority": "P2",
      "requested_correction": "Apply the Kyton teardown predicate at each explicit residual mark and retain unprocessed owned effects for recovery.",
      "requested_evidence": "Change input on the last drain tick or first owned effect's Destroy return. Verify the next owned effect stays unmarked, an unrelated reference survives, and the original context settles only attributable residuals.",
      "title": "The residual drain can mark effects after teardown authority changes",
      "trigger": "Input changes on the final bounded destroyer pass or while the fallback marks the first of two attributable residuals."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The pushed-modal control starts its own Dialog, but its release action is scheduled only after the later modal observation succeeds. An intervening lease, presentation or observer failure leaves recovery waiting for the control's own Dialog to disappear. The daylight narrative control likewise installs its marker and visible panel before entering an observer that can throw, with release armed inside the successful observation.",
      "blocking_rationale": "A failed control can itself prevent exact in-process restoration until timeout and obscure the initiating error.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A control accounts for each resource from acquisition and can unwind it independently when a later prerequisite fails.",
      "id": "R7-F7",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.KytonCustodyControls.cs",
        "line": 208
      },
      "priority": "P2",
      "requested_correction": "Make restoration of the exact control-owned Dialog, panel and marker reachable from failure paths as soon as each is acquired. Preserve intervening foreign state.",
      "requested_evidence": "Induce one bounded failure after the control acquires its UI and before the deciding observation. Record the initiating error, restoration of the exact control resources, independent hook release and a single terminal result.",
      "title": "New control-owned UI can survive an observer setup failure",
      "trigger": "The pushed-modal path fails before reaching its modal observation, or the daylight teardown observer cannot attach after the panel becomes visible."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The 13:09 pushed-lease attempt entered from idle Dialog and stopped at 'before shared clock' with zero resets and recovery still pending. The qualifying 13:57 run starts the shared phase in Default and introduces Dialog immediately before lease acquisition. Its observations resolve the pushed-modal rollback question only.",
      "blocking_rationale": "CaptureSharedMode explicitly admits idle Dialog. The evidence leaves open whether ordinary setup invalidates that admitted context itself.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A failure on an admitted first-area mode is attributable to an observed change of ownership or corrected on the supported route.",
      "id": "R7-F8",
      "location": {
        "file": "docs/evidence/tabletop-followup-s4/kyton/README.md",
        "line": 289
      },
      "priority": "P2",
      "requested_correction": "Identify what changed between idle-Dialog intake and the failing shared-clock check. Use retained observations where sufficient and correct any request-induced loss.",
      "requested_evidence": "Show the deciding stack, controller, pause, narrative or pending-action difference at that boundary. If the input stayed admissible, demonstrate progression and settlement from that intake on the corrected producer.",
      "title": "The admitted idle-Dialog startup failure is unclassified",
      "trigger": "A shared first-area request starts in the idle Dialog configuration accepted by CaptureSharedMode."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F1",
      "rationale": "The 13:03 startup-input run held the occupied handler across two Stage 7 polls, counted zero resets while held and one after return. The initial reset is diverted by the observer, and the unbound first-area fallback still permits a reset under foreign Pause."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F2",
      "rationale": "The constructor binds the applicable predicate before acquisition. The 13:04 caster control recorded zero creator ticks, withdrawal of the exact caster entry, both unrelated entries in order, hook release and later reference settlement. R7-F3 concerns a separate caller losing its target fixture after the predicate correctly refuses cleanup."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F3",
      "rationale": "The shared predicate checks eligible mode and native narrative visibility before creating a fixture. The 13:06 visible-panel control preserved actors and settings with idle targeting, and the 13:26 ordinary shared positive progressed. The separate idle-Dialog startup observation is addressed in R7-F8."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F4",
      "rationale": "Actual daylight disposal preserved the narrative panel, live summon and marked entity with zero destroyer ticks. The pushed lease preserved its stack under a modal and recovered to Dialog. The borrowed modal case released local hooks without a native mode write."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F5",
      "rationale": "The 13:17 control substituted input on the real activation return. The deferred path recorded zero final clock writes while held, released the observer and performed one clock write after return. This verifies the clock boundary named in the finding."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F6",
      "rationale": "The qualifying 13:55 two-actor run observed one native Destroy return for the first actor and zero for its sibling. The sibling remained live and unmarked with its exact equipment and summon buff. The later recovery restored the fixture census."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r07-c3e5f0",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated face, four palm-owned chain regions, matched visual packet and Bearded Devil export evidence are preserved. The repair demonstrates several safe acquisition and retirement boundaries. E3 remains incomplete on the paths identified above.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the seated brow and facial definition read clearly enough at ordinary gameplay scale across the closer-lit daylight, warm interior and walking views.",
      "Integration and release decisions remain with the owner."
    ],
    "scope_reviewed": "Final Kyton child acceptance E1, E2 and E3 for draft PR #250, including the six pending round-6 findings and the behavior affected by their repair.",
    "unresolved_questions": [
      "Which native predicate changed before the shared clock in the first idle-Dialog attempt, and did the request itself cause that change?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
