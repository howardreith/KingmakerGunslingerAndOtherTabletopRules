<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf key=r06-review part=1/1 sha256=600ccc1bc7c596164c151c43652e1dc86a6a0fe3f11572651f1dfc15fc0f56c6 -->
### Codex GPT-6.2 Astra — review — round 6 — candidate `1a92a41d03`

**Decision:** `changes_required` — E1 and E2 are supported. The four pending findings are fixed for their reported triggers. E3 still permits a native world reset while foreign input is active, and several setup and cleanup paths can change native state after losing the context that authorized the operation.

## Continuation for Codex

Keep the admitted context available from the first native fixture operation through the reset decision. Check it again after native callbacks that can change input, before writing the clock or retiring another actor. In particular, hold the startup substitution through the ordinary reset decision. The current control releases it just before that decision.

Use the bounded controls in the findings to measure actual reset calls, creator and destroyer entries, clock writes and actor state. Preserve the initiating failure, independent hook release, same-context progression and protected-host restoration. Qualify changed RuntimeTesting bytes under the existing strict package, harness and focused-gate requirements. The art and historical captures retain their original producers.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — Shared startup refusal can reset the world while foreign input is active
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:903`; acceptance: E3
- Trigger: An occupied handler remains installed after the first shared dispatch refuses setup. The Player, MainCharacter and loaded area still match.
- Expected: The runner preserves the foreign selection and world through the reset decision. Reset proceeds only in the applicable admitted context.
- Actual: With no fixture created, BeginSummoningProfileReset has no deferred fixture or lease. TryResetSummoningProfileNativeWorld checks world identity and calls ResetToMainMenu. ObserveKytonSharedStartupInput restores the original handler in its finally at line 856 before the caller reaches this decision.
- Why it blocks / does not: A correct setup refusal can immediately tear down the world and the interaction that caused it.
- Requested correction: Apply mode and input ownership to the pre-fixture reset path, including first-area admission refusal. Retain a bounded settlement path when an original context was admitted.
- Requested evidence: Hold the occupied handler through the ordinary reset decision and a subsequent update. Record zero native reset calls, the same selection and world, then one bounded reset after the original input returns.

**R6-F2** · P2 · defect · blocks readiness — Input loss during caster creation leaves the fixture without its recovery context
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs:41`; acceptance: E3
- Trigger: Input is admissible at the initial check and changes during SpawnUnit or the native creation callback, before ReviewSprint32 first enters.
- Expected: A partially constructed fixture carries its admitted context before its first native acquisition and can settle its actual obligations after that context returns.
- Actual: Caster creation and registration check world identity alone. SharedRecoveryModeCurrent is assigned only after the first iterator entry rechecks the startup predicate. If a creator callback installs an occupied handler, registration can proceed, then the iterator throws before assigning its recovery predicate. Its finally records pending settings. Stage 7 subsequently requires the missing predicate even after the original handler returns. Matched partial-construction and queued-target callers likewise reach cleanup before the ordinary caller attaches ComparisonTeardownModeCurrent.
- Why it blocks / does not: Setup can register an actor under foreign input and strand an acquired fixture until timeout. Partial rollback can also reach the destroyer with only a world check.
- Requested correction: Bind the applicable ownership predicate during fixture construction, including partial rollback. Preserve the existing rule that the first shared manual pulse waits for phase admission.
- Requested evidence: Change only the input handler at the real caster-queue boundary. Record deferred registration or retirement, local hook release, preserved unrelated queue entries and exact settlement after the handler returns.

**R6-F3** · P2 · defect · blocks readiness — Shared startup can adopt an active narrative as its baseline
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:417`; acceptance: E3
- Trigger: A shared first-area update is unpaused with a live dialog or visible narrative panel, while the selected-ability handler is idle and no DialogMessageBox is shown.
- Expected: Shared first-area admission establishes that the current mode and narrative are eligible before capturing them as the recovery reference.
- Actual: Shared admission checks pause, selected ability and message-box state. CaptureSharedMode records whichever mode and dialog are present and later compares them to themselves. A live narrative can therefore become the accepted baseline. The caster, grouped settings and hostile are created or changed before the later Default-lease admission checks Cleanup2NoNarrativeOverlay.
- Why it blocks / does not: The shared fixture can change actors and settings while a native narrative interaction owns the screen.
- Requested correction: Validate the phase's eligible native mode and narrative state before shared setup. Preserve any supported idle mode through its actual admission predicates.
- Requested evidence: Present a visible native narrative panel with an idle targeting handler and no message box at shared admission. Show refusal before caster creation or settings changes and retain the ordinary same-context positive.

**R6-F4** · P1 · defect · blocks readiness — An active Default lease grants cleanup more authority than dispatch
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs:596`; acceptance: E3
- Trigger: The matched daylight narrative becomes active while its Default stack and targeting handler stay exact, or a native message box appears while a shared lease owns a pushed Default mode.
- Expected: Local hooks release independently. Actor retirement, destroyer ticks and native mode or pause writes each require the phase and input authority applicable to that operation.
- Actual: CanUseKytonFixtureWorld selects TeardownNativeModeCurrent ahead of ComparisonTeardownModeCurrent. The active lease checks its controllers, stack, ability and message box, omitting the matched narrative check. The daylight finally calls DisposeKytonFixtureSummons before releasing that lease. Separately, NativeRollbackAllowed omits the message-box check, so Release can pop a request-pushed Default mode under a modal that already caused Current to refuse dispatch.
- Why it blocks / does not: While foreign UI still owns input, cleanup can retire the live summon and tick the global destroyer, or change the native mode stack.
- Requested correction: Preserve matched narrative ownership during active-lease teardown. Guard native rollback writes against occupied modal input while allowing local release of a borrowed lease.
- Requested evidence: Hold a narrative-only interruption through actual matched daylight disposal with the same Default stack and a marked pending entity. Record zero destroyer ticks, hook release and later settlement. For a request-pushed lease, show that an unrelated modal survives local release with its stack intact.

**R6-F5** · P2 · defect · blocks readiness — A settings callback can invalidate the following clock rollback
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:1605`; acceptance: E3
- Trigger: The original context returns for Stage 7, then a settings or controller callback changes only the handler before player time is restored.
- Expected: A second takeover during settings restoration leaves remaining clock work pending until the admitted input returns.
- Actual: PollKytonModeRecovery checks the phase context before RestoreKytonSprint32Settings. That method restores native settings and calls TurnBasedCombatController.Activate. The subsequent RecoverExactClockAfterWorldReturns writes the captured GameTime after checking the world and Player only. A handler change during settings restoration survives those checks.
- Why it blocks / does not: Recovery can overwrite the live player's time after losing input ownership. The latest control injects its second takeover after this write.
- Requested correction: Revalidate the applicable context after native settings callbacks and before restoring GameTime. Retain completed and outstanding recovery work across the next poll.
- Requested evidence: Substitute input as a native settings-restoration callback returns. Observe the actual GameTime write count, unchanged foreign input and zero further request pulses until ownership returns, followed by exact settlement.

**R6-F6** · P2 · defect · blocks readiness — Bulk retirement can modify the second summon after input changes
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs:345`; acceptance: E3
- Trigger: Deferred cleanup starts with two live summons and a native callback from retiring the first changes input while the same world remains loaded.
- Expected: After a retirement callback changes ownership, cleanup preserves the remaining actor until the admitted context returns.
- Actual: EndExpandedSummoningCorrectionFixture checks CanUseKytonFixtureWorld once before looping over FixtureTeardownCandidates. CleanupExpandedSummoningUnit removes equipment and buffs and requests destruction on every candidate. The per-actor check in the later loop runs after those effects. The infernal-body fixture holds two real summons during motion.
- Why it blocks / does not: A takeover during retirement of the first summon still allows stripping and destruction of its sibling. A later refusal at the destroyer gate cannot undo those operations.
- Requested correction: Check current ownership before retiring each remaining Kyton fixture actor and retain unfinished retirement for recovery.
- Requested evidence: With both infernal summons retained for cleanup, change input during the first actor's retirement. Show that the second actor keeps its equipment, summon state and destruction status through the blocked poll, then retires under the original context.

#### Prior finding assessments

- **R4-F1** — `fix_verified` — The matched interior fixture now carries its comparison predicate into nested disposal. Session 20261203T121752Z retained the marked pending entity and live summon with zero request-driven destroyer ticks, released the hooks and settled after the original handler returned.
- **R5-F1** — `fix_verified` — During a real shared movement wait, selecting an ability on the existing handler produced one refused native tick, zero admitted action entries and zero iterator entries. The blocked poll preserved the selection and stack. The same-context control advanced three actors.
- **R5-F2** — `fix_verified` — The original handler is now captured before first dispatch. The occupied replacement was refused before fixture creation with zero iterator entries and the measured settings, actors and clock intact. R6-F1 concerns the subsequent reset decision. R6-F2 concerns a takeover after construction has started.
- **R5-F3** — `fix_verified` — Session 20261203T121558Z returned the original handler before iterator disposal with native time still pending. A second takeover at the actual final destroyer admission produced zero ticks. The clock remained settled through two blocked observations and fixture recovery completed. R6-F5 and R6-F6 concern callbacks earlier in that recovery pass.

#### Evidence assessment

- **Inspected:** The fixed mission, repository validation and review instructions, developer report, transcript guide, controller gate receipt and prior-findings ledger.; The 4814c8e47..1a92a41d0 repair diff and its affected first-area admission, fixture constructor, Default lease, iterator, clock, retirement and native reset callers. The repair diff passed git diff --check.; The closer-lit original daylight pair, warm interior, walking and later daylight images, their producer records, seated mesh and atlas checks, and the native chain observations. Git confirms the art and authoring assets match 6225b3198.
- **Executed verification:** The controller receipt at H confirms production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passed in 21.1 seconds. The worktree was unchanged.; Strict development receipts for e5bd9781d and fe200767e record 31 of 31 selected tests for each producer, matching compiler and packaged DLL hashes, and complete pinned-harness compilation. Only evidence files changed between fe200767e and H.; I matched all nine new session records to their package, DLL, harness and guarded transaction receipts. Seven qualified, including two positive controls and five intentional request failures. The startup timeout and the first early-return attempt remain recorded separately. All nine transactions report registry restoration, 95 protected saves and the owner installation unchanged. Both isolated copies were retired.; For the six inherited obligations from predecessor ab5a, R4-F1 is supported by expiry at the actual Stage 3 poll and separately after observer setup before handoff. Late delivery recorded zero native loads and one terminal attempt.; Inherited R3-F1 is supported by the distinct Player remaining installed through cleanup while the original menu subscription returned, both private clones retired and both guards released.; Inherited R5-F1 is supported by the profile-write failure retaining the initiating error. The callback delivered after finalization left terminal bytes unchanged and produced no second completion.; Inherited R4-F2 is supported by zero ordinary matched iterator entries after substitution, preservation of foreign pause and one iterator entry in the same-world control.; Inherited R5-F2 is supported by the first native action replacing MainCharacter while the original anchor remained in the party. One of two actors entered, with zero subsequent movement ticks.; Inherited R5-F3 is supported by local release during ordinary disposal under foreign Pause, retained settings and the failed verdict, followed by clock and fixture settlement after the original context returned.; The retained #248 records support exact queued-target withdrawal and subsequent private dependency retirement, preservation of the unrelated residual with a failed scene verdict, and zero foreign destroyer ticks in the replacement-world daylight control.
- **Source inspection only:** R6-F1 through R6-F6 identify reachable behavior from the candidate's control flow. The retained native runs establish the adjacent tested cases, including takeover at the final destroyer gate. They do not exercise the earlier callback boundaries identified below.
- **Required gaps:** Show the production reset decision with startup input still occupied, and bounded settlement after it returns.; Cover input loss during native fixture creation and distinguish an admissible shared narrative state from an already active interaction.; Verify native teardown under the applicable phase and lease predicates, including changes that occur during settings restoration and between two actor retirements.
- **Limitations:** The review used the detached read-only snapshot. Native results come from retained structured observations and transaction receipts. The foreground session transcript was withheld.; The seven qualifying controls span two identified product producers. The first producer's runs retain their original attribution.; The visual comparisons establish the captured presentation at ordinary scale. Aesthetic acceptance remains with the owner.

#### Summary

- **Delivered behavior:** The seated face, mesh, albedo, four palm-owned chain regions, native contacts and Bearded Devil export compatibility retain their evidence. The repair protects matched interior disposal, occupied active-lease dispatch and the tested final destroyer boundary. E3 remains open at the setup, reset and recovery paths identified above.
- **Scope reviewed:** Final Kyton child checkpoint for E1, E2 and E3. Review covered the round 5 repair, the affected native callers, the six inherited predecessor obligations and the original visual and chain evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge whether the seated brow, nose and mouth read clearly enough at ordinary gameplay scale in the retained daylight, warm interior and walking views.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.173.0`, thread `01a23bd9-b293-73a0-8e9a-41f97ad1e87c`, duration 1114.6s, response sha256 `9449a28ffee5590470f2a6f122e581dc235b4c2177f47d9eb44ebe9e25a106f0`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r06-6b8fe5`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1a92a41d0340208743e137b69e40b2197c43152f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "E1 and E2 are supported. The four pending findings are fixed for their reported triggers. E3 still permits a native world reset while foreign input is active, and several setup and cleanup paths can change native state after losing the context that authorized the operation.\n\n## Continuation for Codex\n\nKeep the admitted context available from the first native fixture operation through the reset decision. Check it again after native callbacks that can change input, before writing the clock or retiring another actor. In particular, hold the startup substitution through the ordinary reset decision. The current control releases it just before that decision.\n\nUse the bounded controls in the findings to measure actual reset calls, creator and destroyer entries, clock writes and actor state. Preserve the initiating failure, independent hook release, same-context progression and protected-host restoration. Qualify changed RuntimeTesting bytes under the existing strict package, harness and focused-gate requirements. The art and historical captures retain their original producers.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at H confirms production compilation and 21 of 21 selected expanded-summoning.sprint34 tests passed in 21.1 seconds. The worktree was unchanged.",
      "Strict development receipts for e5bd9781d and fe200767e record 31 of 31 selected tests for each producer, matching compiler and packaged DLL hashes, and complete pinned-harness compilation. Only evidence files changed between fe200767e and H.",
      "I matched all nine new session records to their package, DLL, harness and guarded transaction receipts. Seven qualified, including two positive controls and five intentional request failures. The startup timeout and the first early-return attempt remain recorded separately. All nine transactions report registry restoration, 95 protected saves and the owner installation unchanged. Both isolated copies were retired.",
      "For the six inherited obligations from predecessor ab5a, R4-F1 is supported by expiry at the actual Stage 3 poll and separately after observer setup before handoff. Late delivery recorded zero native loads and one terminal attempt.",
      "Inherited R3-F1 is supported by the distinct Player remaining installed through cleanup while the original menu subscription returned, both private clones retired and both guards released.",
      "Inherited R5-F1 is supported by the profile-write failure retaining the initiating error. The callback delivered after finalization left terminal bytes unchanged and produced no second completion.",
      "Inherited R4-F2 is supported by zero ordinary matched iterator entries after substitution, preservation of foreign pause and one iterator entry in the same-world control.",
      "Inherited R5-F2 is supported by the first native action replacing MainCharacter while the original anchor remained in the party. One of two actors entered, with zero subsequent movement ticks.",
      "Inherited R5-F3 is supported by local release during ordinary disposal under foreign Pause, retained settings and the failed verdict, followed by clock and fixture settlement after the original context returned.",
      "The retained #248 records support exact queued-target withdrawal and subsequent private dependency retirement, preservation of the unrelated residual with a failed scene verdict, and zero foreign destroyer ticks in the replacement-world daylight control."
    ],
    "inspected": [
      "The fixed mission, repository validation and review instructions, developer report, transcript guide, controller gate receipt and prior-findings ledger.",
      "The 4814c8e47..1a92a41d0 repair diff and its affected first-area admission, fixture constructor, Default lease, iterator, clock, retirement and native reset callers. The repair diff passed git diff --check.",
      "The closer-lit original daylight pair, warm interior, walking and later daylight images, their producer records, seated mesh and atlas checks, and the native chain observations. Git confirms the art and authoring assets match 6225b3198."
    ],
    "limitations": [
      "The review used the detached read-only snapshot. Native results come from retained structured observations and transaction receipts. The foreground session transcript was withheld.",
      "The seven qualifying controls span two identified product producers. The first producer's runs retain their original attribution.",
      "The visual comparisons establish the captured presentation at ordinary scale. Aesthetic acceptance remains with the owner."
    ],
    "required_gaps": [
      "Show the production reset decision with startup input still occupied, and bounded settlement after it returns.",
      "Cover input loss during native fixture creation and distinguish an admissible shared narrative state from an already active interaction.",
      "Verify native teardown under the applicable phase and lease predicates, including changes that occur during settings restoration and between two actor retirements."
    ],
    "source_inspection_only": [
      "R6-F1 through R6-F6 identify reachable behavior from the candidate's control flow. The retained native runs establish the adjacent tested cases, including takeover at the final destroyer gate. They do not exercise the earlier callback boundaries identified below."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "With no fixture created, BeginSummoningProfileReset has no deferred fixture or lease. TryResetSummoningProfileNativeWorld checks world identity and calls ResetToMainMenu. ObserveKytonSharedStartupInput restores the original handler in its finally at line 856 before the caller reaches this decision.",
      "blocking_rationale": "A correct setup refusal can immediately tear down the world and the interaction that caused it.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The runner preserves the foreign selection and world through the reset decision. Reset proceeds only in the applicable admitted context.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 903
      },
      "priority": "P1",
      "requested_correction": "Apply mode and input ownership to the pre-fixture reset path, including first-area admission refusal. Retain a bounded settlement path when an original context was admitted.",
      "requested_evidence": "Hold the occupied handler through the ordinary reset decision and a subsequent update. Record zero native reset calls, the same selection and world, then one bounded reset after the original input returns.",
      "title": "Shared startup refusal can reset the world while foreign input is active",
      "trigger": "An occupied handler remains installed after the first shared dispatch refuses setup. The Player, MainCharacter and loaded area still match."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Caster creation and registration check world identity alone. SharedRecoveryModeCurrent is assigned only after the first iterator entry rechecks the startup predicate. If a creator callback installs an occupied handler, registration can proceed, then the iterator throws before assigning its recovery predicate. Its finally records pending settings. Stage 7 subsequently requires the missing predicate even after the original handler returns. Matched partial-construction and queued-target callers likewise reach cleanup before the ordinary caller attaches ComparisonTeardownModeCurrent.",
      "blocking_rationale": "Setup can register an actor under foreign input and strand an acquired fixture until timeout. Partial rollback can also reach the destroyer with only a world check.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A partially constructed fixture carries its admitted context before its first native acquisition and can settle its actual obligations after that context returns.",
      "id": "R6-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs",
        "line": 41
      },
      "priority": "P2",
      "requested_correction": "Bind the applicable ownership predicate during fixture construction, including partial rollback. Preserve the existing rule that the first shared manual pulse waits for phase admission.",
      "requested_evidence": "Change only the input handler at the real caster-queue boundary. Record deferred registration or retirement, local hook release, preserved unrelated queue entries and exact settlement after the handler returns.",
      "title": "Input loss during caster creation leaves the fixture without its recovery context",
      "trigger": "Input is admissible at the initial check and changes during SpawnUnit or the native creation callback, before ReviewSprint32 first enters."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "Shared admission checks pause, selected ability and message-box state. CaptureSharedMode records whichever mode and dialog are present and later compares them to themselves. A live narrative can therefore become the accepted baseline. The caster, grouped settings and hostile are created or changed before the later Default-lease admission checks Cleanup2NoNarrativeOverlay.",
      "blocking_rationale": "The shared fixture can change actors and settings while a native narrative interaction owns the screen.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Shared first-area admission establishes that the current mode and narrative are eligible before capturing them as the recovery reference.",
      "id": "R6-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 417
      },
      "priority": "P2",
      "requested_correction": "Validate the phase's eligible native mode and narrative state before shared setup. Preserve any supported idle mode through its actual admission predicates.",
      "requested_evidence": "Present a visible native narrative panel with an idle targeting handler and no message box at shared admission. Show refusal before caster creation or settings changes and retain the ordinary same-context positive.",
      "title": "Shared startup can adopt an active narrative as its baseline",
      "trigger": "A shared first-area update is unpaused with a live dialog or visible narrative panel, while the selected-ability handler is idle and no DialogMessageBox is shown."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "CanUseKytonFixtureWorld selects TeardownNativeModeCurrent ahead of ComparisonTeardownModeCurrent. The active lease checks its controllers, stack, ability and message box, omitting the matched narrative check. The daylight finally calls DisposeKytonFixtureSummons before releasing that lease. Separately, NativeRollbackAllowed omits the message-box check, so Release can pop a request-pushed Default mode under a modal that already caused Current to refuse dispatch.",
      "blocking_rationale": "While foreign UI still owns input, cleanup can retire the live summon and tick the global destroyer, or change the native mode stack.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Local hooks release independently. Actor retirement, destroyer ticks and native mode or pause writes each require the phase and input authority applicable to that operation.",
      "id": "R6-F4",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
        "line": 596
      },
      "priority": "P1",
      "requested_correction": "Preserve matched narrative ownership during active-lease teardown. Guard native rollback writes against occupied modal input while allowing local release of a borrowed lease.",
      "requested_evidence": "Hold a narrative-only interruption through actual matched daylight disposal with the same Default stack and a marked pending entity. Record zero destroyer ticks, hook release and later settlement. For a request-pushed lease, show that an unrelated modal survives local release with its stack intact.",
      "title": "An active Default lease grants cleanup more authority than dispatch",
      "trigger": "The matched daylight narrative becomes active while its Default stack and targeting handler stay exact, or a native message box appears while a shared lease owns a pushed Default mode."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "PollKytonModeRecovery checks the phase context before RestoreKytonSprint32Settings. That method restores native settings and calls TurnBasedCombatController.Activate. The subsequent RecoverExactClockAfterWorldReturns writes the captured GameTime after checking the world and Player only. A handler change during settings restoration survives those checks.",
      "blocking_rationale": "Recovery can overwrite the live player's time after losing input ownership. The latest control injects its second takeover after this write.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A second takeover during settings restoration leaves remaining clock work pending until the admitted input returns.",
      "id": "R6-F5",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 1605
      },
      "priority": "P2",
      "requested_correction": "Revalidate the applicable context after native settings callbacks and before restoring GameTime. Retain completed and outstanding recovery work across the next poll.",
      "requested_evidence": "Substitute input as a native settings-restoration callback returns. Observe the actual GameTime write count, unchanged foreign input and zero further request pulses until ownership returns, followed by exact settlement.",
      "title": "A settings callback can invalidate the following clock rollback",
      "trigger": "The original context returns for Stage 7, then a settings or controller callback changes only the handler before player time is restored."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "EndExpandedSummoningCorrectionFixture checks CanUseKytonFixtureWorld once before looping over FixtureTeardownCandidates. CleanupExpandedSummoningUnit removes equipment and buffs and requests destruction on every candidate. The per-actor check in the later loop runs after those effects. The infernal-body fixture holds two real summons during motion.",
      "blocking_rationale": "A takeover during retirement of the first summon still allows stripping and destruction of its sibling. A later refusal at the destroyer gate cannot undo those operations.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "After a retirement callback changes ownership, cleanup preserves the remaining actor until the admitted context returns.",
      "id": "R6-F6",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
        "line": 345
      },
      "priority": "P2",
      "requested_correction": "Check current ownership before retiring each remaining Kyton fixture actor and retain unfinished retirement for recovery.",
      "requested_evidence": "With both infernal summons retained for cleanup, change input during the first actor's retirement. Show that the second actor keeps its equipment, summon state and destruction status through the blocked poll, then retires under the original context.",
      "title": "Bulk retirement can modify the second summon after input changes",
      "trigger": "Deferred cleanup starts with two live summons and a native callback from retiring the first changes input while the same world remains loaded."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "The matched interior fixture now carries its comparison predicate into nested disposal. Session 20261203T121752Z retained the marked pending entity and live summon with zero request-driven destroyer ticks, released the hooks and settled after the original handler returned."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F1",
      "rationale": "During a real shared movement wait, selecting an ability on the existing handler produced one refused native tick, zero admitted action entries and zero iterator entries. The blocked poll preserved the selection and stack. The same-context control advanced three actors."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F2",
      "rationale": "The original handler is now captured before first dispatch. The occupied replacement was refused before fixture creation with zero iterator entries and the measured settings, actors and clock intact. R6-F1 concerns the subsequent reset decision. R6-F2 concerns a takeover after construction has started."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F3",
      "rationale": "Session 20261203T121558Z returned the original handler before iterator disposal with native time still pending. A second takeover at the actual final destroyer admission produced zero ticks. The clock remained settled through two blocked observations and fixture recovery completed. R6-F5 and R6-F6 concern callbacks earlier in that recovery pass."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261203002236-b9bf-r06-6b8fe5",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated face, mesh, albedo, four palm-owned chain regions, native contacts and Bearded Devil export compatibility retain their evidence. The repair protects matched interior disposal, occupied active-lease dispatch and the tested final destroyer boundary. E3 remains open at the setup, reset and recovery paths identified above.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the seated brow, nose and mouth read clearly enough at ordinary gameplay scale in the retained daylight, warm interior and walking views."
    ],
    "scope_reviewed": "Final Kyton child checkpoint for E1, E2 and E3. Review covered the round 5 repair, the affected native callers, the six inherited predecessor obligations and the original visual and chain evidence.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
