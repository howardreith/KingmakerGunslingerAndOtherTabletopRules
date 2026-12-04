<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a key=r05-review part=1/1 sha256=2596aa3b7c9ba54af147dc066d597dc1daf24c2646c8ce5323e5abc3b7920e16 -->
### Codex GPT-6.2 Astra — review — round 5 — candidate `96a1c6cb93`

**Decision:** `changes_required` — The seated face, four palm-owned chain regions and attributed visual comparisons satisfy E1 and E2. The exact-candidate gate passed all 21 selected tests. E3 remains open because the native load can start after its entry deadline, a surviving menu can lose its subscription, and cleanup can strand a request before it emits a result.

### Continuation for Codex

Keep the entry deadline in force through the actual LoadNewGame handoff. Verify rollback of the surviving intake menu and completion when an individual cleanup step fails. Exercise the ordinary matched clock path with a main-character change during a pulse, and retain the shared Default-mode substitution through iterator disposal. Use the child-specific guarded copy and the affected controls. Preserve the intentional failure verdicts, record independent hook and protected-host restoration, and retain the visual evidence at its original producer identities.

#### Findings

**R4-F1** · P2 · defect · blocks readiness — Observer setup can outlive the entry deadline
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:506`; acceptance: E3
- Trigger: The callback arrives shortly before expiry and Harmony setup consumes the remaining entry time.
- Expected: The original entry deadline governs the actual native handoff. Expiry ends the request once and makes later delivery inert.
- Actual: TryDispatchKytonLoad checks the deadline, clears the token, changes stage and restarts the stopwatch. DispatchKytonLoad then discovers and patches the native coroutine before invoking LoadNewGame without another deadline check. The control sleeps inside an already delivered callback, calls TryDispatchKytonLoad directly and explicitly requests refusal. A stage-three poll cannot run during that sleep.
- Why it blocks / does not: A callback admitted just before expiry can initiate a new game after its entry budget has elapsed. The recorded run also cannot establish how an outstanding completion behaves after the poller has already terminated the request.
- Requested correction: Preserve the original deadline through observer setup and check it immediately before native handoff. Start the area-load clock when that handoff is admitted.
- Requested evidence: Hold the registered completion across a real stage-three poll, then deliver it. Also cross the deadline between observer setup and native handoff. Record native load count, terminal result count and hook removal. Deliver the stale-Player case at the delayed callback entry.

**R3-F1** · P2 · defect · blocks readiness — A Player change can leave the surviving intake menu unsubscribed
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:590`; acceptance: E3
- Trigger: Pre-dispatch entry aborts after Player changes while the exact detached MainMenu remains active in the same empty game.
- Expected: When the same empty game still presents the exact active intake menu, rollback restores the subscription the request removed.
- Actual: sameIntakeMenu requires the captured Player as well as the identical Game and MainMenu. If only Player changes, Finish skips subscription restoration and clears _summoningProfileMenuDetached. The changed-Player control reinstalls the original Player before finalization. The separate menu-abort control keeps that Player throughout.
- Why it blocks / does not: An abort can leave the exact live menu that the request detached without its original global subscription.
- Requested correction: Determine rollback ownership from the surviving admitted menu and its valid UI context independently of permission to dispatch a load for the current Player.
- Requested evidence: Keep the same active menu and a distinguishable empty replacement Player installed through finalization. Show zero loads, the original subscription restored, both private objects retired and both request observers removed. The current negative receipts expose object retirement but omit guardRemoved and sceneObserverRemoved.

**R5-F1** · P2 · defect · blocks readiness — A cleanup exception can prevent terminal completion
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:578`; acceptance: E3
- Trigger: Menu rollback, observer disposal or profile evidence writing throws after the terminal latch is set.
- Expected: A finalization error preserves the original failure, attempts each independent release and produces one terminal error result.
- Actual: FinishSummoningNativeProfile sets _kytonTerminal and stage -1 before cleanup, evidence writing and Complete. If finalization throws during a delayed refusal, CompleteKytonEntry catches the error and calls Finish again. The terminal latch returns immediately. An exception in scene-observer disposal also skips the following save-guard disposal.
- Why it blocks / does not: The runner can lose its only path to a terminal result while its update callback or an independent guard remains installed.
- Requested correction: Distinguish finalization in progress from completion. Preserve cleanup errors and guarantee an attempt to release independent resources and complete the request.
- Requested evidence: Inject a bounded failure during pre-dispatch finalization, such as failure to write the profile evidence file while the result destination remains writable. Observe one terminal error, independent guard release and inert later delivery.

**R4-F2** · P2 · evidence_gap · blocks readiness — The matched-clock control measures observer progress before dispatch
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:157`; acceptance: E3
- Trigger: The matched main-character replacement control is selected.
- Expected: The replacement exercises the ordinary matched pulse and measures whether the actual presentation iterator advances.
- Actual: The control replaces the ordinary Pulse call with a second call carrying its own copy of the ownership predicate. It measures observerUnchanged inside that clock callback, before Step can invoke the observer, then always throws. Removing the ordinary call's profile guard would leave the deciding control row unchanged.
- Why it blocks / does not: The native row establishes a pause refusal for the control callback. Its observer count cannot establish the requested behavior at the ordinary clock-to-iterator boundary.
- Requested correction: Use the same pause-restoration predicate and dispatch path for the ordinary run and the control. Limit the control to introducing the substitution and observing its effects.
- Requested evidence: Count actual MoveNext entries across the outer step. With the original anchor still in the party, record the preserved replacement pause, zero subsequent observer entries and the enclosing failure from the ordinary guard.

**R5-F2** · P2 · defect · blocks readiness — A manual pulse can continue advancing actors after main-character replacement
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs:187`; acceptance: E3
- Trigger: A native action changes MainCharacter while the matched pulse still has movement or additional actors to advance.
- Expected: Once a native callback changes the admitted world identity, the manual clock stops advancing fixture actors and unwinds its owned temporary state.
- Actual: After a native action returns, Pulse can still tick its movement agent, assign the unit position and advance later actors. The bound profile is checked only after the loop and temporary mode rollback. The new substitution runs after all of those operations.
- Why it blocks / does not: A later pause refusal cannot undo command, cooldown or movement updates already applied after the fixture lost its admitted main character.
- Requested correction: Recheck the bound world identity at the native callback boundaries inside a Kyton manual pulse before continuing actor progression. Preserve the established pulse behavior for unrelated callers.
- Requested evidence: Change MainCharacter during an early native action with the old anchor still in the party. Observe that subsequent movement and actor ticks are suppressed and the enclosing execution fails.

**R5-F3** · P2 · defect · blocks readiness — Persistent Default-mode loss can strand deferred settings restoration
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs:189`; acceptance: E3
- Trigger: The active Default lease changes while the world stays exact and the changed mode remains active through iterator disposal.
- Expected: A mode refusal preserves the foreign stack and pause, releases request-local ownership and keeps deferred settings recoverable when the original context is available.
- Actual: With the world exact and mode.Current false, Release throws before disposing _nativeTicks or clearing _cleanup2NativeDefaultOwner. The outer iterator defers its settings rollback while that owner is present. Ordinary fixture cleanup then drops the fixture reference. The mode-only control restores the stack before raising the execution refusal, so its teardown avoids this branch.
- Why it blocks / does not: The failed fixture can lose its recovery action while request-modified PauseOnEngagement or EnableTurnBasedMode values remain in effect. The protected-host transaction is a separate restoration boundary.
- Requested correction: Handle interrupted Kyton lease disposal independently from native mode rollback. Carry unsettled request-owned settings through a safely identified recovery point.
- Requested evidence: Hold the mode-only substitution through ordinary iterator disposal with distinguishable settings at intake. Verify request-local release, preservation of foreign pause and stack, retained execution failure and settings recovery once the original context returns.

#### Prior finding assessments

- **R3-F1** — `fix_rejected` — The same-Player cross-scene marker is preserved, pre-call failure retires both clones, and ordinary dispatch records one load. Rollback still skips the identical surviving menu when Player differs at finalization.
- **R4-F1** — `fix_rejected` — Stage three now checks expiry after base registration. The clock restarts before native observer installation finishes, and the recorded delay occurs inside the delivered callback. It does not exercise terminal polling followed by late delivery.
- **R4-F2** — `fix_rejected` — The ordinary source now checks exact profile ownership around the clock and observer. Native pause preservation was observed on the control's separate Pulse call. Its unconditional throw and early row count leave ordinary observer suppression unverified.
- **R4-F3** — `fix_verified` — Shared and nested infernal contacts now consult the acquired Default lease, and the first native refusal persists. The mode-only session recorded two denied native ticks, two deliveries to the registered handler, unchanged camera and capture count, and a failed execution verdict.
- **R4-F4** — `fix_verified` — The first-area assertion now names the same-Player loaded-area substitution. The overhaul assertion names the main-character substitution in that same player's party. Both match the structured controls.

#### Evidence assessment

- **Inspected:** The enrolled E1–E3 mission, repository validation policy, workflow instructions, developer report, transcript guide, prior ledger and complete round-four-to-round-five repair diff.; Menu admission, delayed dispatch, terminal cleanup, manual clock progression, shared native tick and contact handling, iterator disposal and deferred settings restoration.; The original closer-lit daylight pair, warm interior, walking and later daylight pairs at 1:1 scale, their sidecars, chain-contact rows and shared-generator export records.
- **Executed verification:** The controller receipt and matching log SHA-256 confirm production compilation and 21 of 21 expanded-summoning.sprint34 tests passing at the exact candidate in 7.4 seconds.; The five round-five native session records identify producer e83d4f83584a1798a54358005a79d64e1b37c503, package SHA-256 3f2476c8baba57401273bb7198dcc4a2e4e88134d86f7ac5c96dd219b531bfed, product DLL SHA-256 a19b83c66c2e1d2ebc349ceafdf17ea1ef650d3d1897380b6ffd54b84e82364a, harness, runner, loader and request inputs. Git confirms that only evidence files changed between that producer and the candidate.; The same-world session recorded one native load and passed. The four negative sessions retained their failed verdicts. All five report registry restoration, unchanged protected saves and installation, and successful transactions. The child copy was removed.; Read-only hash checks matched the seated mesh, albedo, Bearded Devil exports, loader runner and four displayed comparison images to their recorded identities. The earlier native records retain the queued-target withdrawal, foreign-effect preservation, zero replacement-world destroyer ticks and same-world iterator teardown.
- **Source inspection only:** The ordinary matched step now checks the exact profile before pause restoration and around MoveNext. The native replacement control uses a separate call to Pulse.; The shared and nested infernal contact paths consult the active Default lease. The native mode-only control delivered both contacts after a tick had recorded the first refusal.; The frozen Bearded Devil source has no competing change to the shared generator or its two exports.
- **Required gaps:** An outstanding stage-three completion crossing a poll deadline, late callback delivery, and expiry during observer installation, with one terminal result and zero native loads.; Exact surviving-menu rollback under a changed Player and explicit save-guard and scene-observer removal observations for the pre-dispatch failures.; Observation at the ordinary matched clock and iterator boundaries, including a replacement before the pulse finishes advancing actors.; Terminal completion after a cleanup exception and recovery of request-owned state when Default-mode loss persists through iterator disposal.
- **Limitations:** This was a read-only review. Native observations come from retained session records. The controller supplied the focused gate log and withheld the mixed foreground transcript.; The reported 31-case package build and six adjacent tests have no separate round-five execution logs in the supplied controller evidence. The native package and harness identities are present in the session records.

#### Summary

- **Delivered behavior:** The seated Head-bound face and original chain regions are preserved. The attributed native comparisons cover warm interior, walking and daylight. The repair rejects same-Player cross-scene occupancy and suppresses shared weapon-contact capture after an observed Default-lease loss.
- **Scope reviewed:** Final Kyton child acceptance E1–E3, all five pending findings, the round-five repair and its directly affected runtime paths.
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

Codex CLI `0.172.0`, thread `01a239fe-f201-73b1-b375-46477fbb346b`, duration 1041.3s, response sha256 `39c112e2ce3634c19659ef902dab1dbf6ad304a2c28d88553c8d9bf463da5288`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a-r05-1bf792`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "96a1c6cb934d8ddc0d62a9cba650bc4c5bab7b34",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The seated face, four palm-owned chain regions and attributed visual comparisons satisfy E1 and E2. The exact-candidate gate passed all 21 selected tests. E3 remains open because the native load can start after its entry deadline, a surviving menu can lose its subscription, and cleanup can strand a request before it emits a result.\n\n### Continuation for Codex\n\nKeep the entry deadline in force through the actual LoadNewGame handoff. Verify rollback of the surviving intake menu and completion when an individual cleanup step fails. Exercise the ordinary matched clock path with a main-character change during a pulse, and retain the shared Default-mode substitution through iterator disposal. Use the child-specific guarded copy and the affected controls. Preserve the intentional failure verdicts, record independent hook and protected-host restoration, and retain the visual evidence at its original producer identities.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log SHA-256 confirm production compilation and 21 of 21 expanded-summoning.sprint34 tests passing at the exact candidate in 7.4 seconds.",
      "The five round-five native session records identify producer e83d4f83584a1798a54358005a79d64e1b37c503, package SHA-256 3f2476c8baba57401273bb7198dcc4a2e4e88134d86f7ac5c96dd219b531bfed, product DLL SHA-256 a19b83c66c2e1d2ebc349ceafdf17ea1ef650d3d1897380b6ffd54b84e82364a, harness, runner, loader and request inputs. Git confirms that only evidence files changed between that producer and the candidate.",
      "The same-world session recorded one native load and passed. The four negative sessions retained their failed verdicts. All five report registry restoration, unchanged protected saves and installation, and successful transactions. The child copy was removed.",
      "Read-only hash checks matched the seated mesh, albedo, Bearded Devil exports, loader runner and four displayed comparison images to their recorded identities. The earlier native records retain the queued-target withdrawal, foreign-effect preservation, zero replacement-world destroyer ticks and same-world iterator teardown."
    ],
    "inspected": [
      "The enrolled E1\u2013E3 mission, repository validation policy, workflow instructions, developer report, transcript guide, prior ledger and complete round-four-to-round-five repair diff.",
      "Menu admission, delayed dispatch, terminal cleanup, manual clock progression, shared native tick and contact handling, iterator disposal and deferred settings restoration.",
      "The original closer-lit daylight pair, warm interior, walking and later daylight pairs at 1:1 scale, their sidecars, chain-contact rows and shared-generator export records."
    ],
    "limitations": [
      "This was a read-only review. Native observations come from retained session records. The controller supplied the focused gate log and withheld the mixed foreground transcript.",
      "The reported 31-case package build and six adjacent tests have no separate round-five execution logs in the supplied controller evidence. The native package and harness identities are present in the session records."
    ],
    "required_gaps": [
      "An outstanding stage-three completion crossing a poll deadline, late callback delivery, and expiry during observer installation, with one terminal result and zero native loads.",
      "Exact surviving-menu rollback under a changed Player and explicit save-guard and scene-observer removal observations for the pre-dispatch failures.",
      "Observation at the ordinary matched clock and iterator boundaries, including a replacement before the pulse finishes advancing actors.",
      "Terminal completion after a cleanup exception and recovery of request-owned state when Default-mode loss persists through iterator disposal."
    ],
    "source_inspection_only": [
      "The ordinary matched step now checks the exact profile before pause restoration and around MoveNext. The native replacement control uses a separate call to Pulse.",
      "The shared and nested infernal contact paths consult the active Default lease. The native mode-only control delivered both contacts after a tick had recorded the first refusal.",
      "The frozen Bearded Devil source has no competing change to the shared generator or its two exports."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "TryDispatchKytonLoad checks the deadline, clears the token, changes stage and restarts the stopwatch. DispatchKytonLoad then discovers and patches the native coroutine before invoking LoadNewGame without another deadline check. The control sleeps inside an already delivered callback, calls TryDispatchKytonLoad directly and explicitly requests refusal. A stage-three poll cannot run during that sleep.",
      "blocking_rationale": "A callback admitted just before expiry can initiate a new game after its entry budget has elapsed. The recorded run also cannot establish how an outstanding completion behaves after the poller has already terminated the request.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The original entry deadline governs the actual native handoff. Expiry ends the request once and makes later delivery inert.",
      "id": "R4-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 506
      },
      "priority": "P2",
      "requested_correction": "Preserve the original deadline through observer setup and check it immediately before native handoff. Start the area-load clock when that handoff is admitted.",
      "requested_evidence": "Hold the registered completion across a real stage-three poll, then deliver it. Also cross the deadline between observer setup and native handoff. Record native load count, terminal result count and hook removal. Deliver the stale-Player case at the delayed callback entry.",
      "title": "Observer setup can outlive the entry deadline",
      "trigger": "The callback arrives shortly before expiry and Harmony setup consumes the remaining entry time."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "sameIntakeMenu requires the captured Player as well as the identical Game and MainMenu. If only Player changes, Finish skips subscription restoration and clears _summoningProfileMenuDetached. The changed-Player control reinstalls the original Player before finalization. The separate menu-abort control keeps that Player throughout.",
      "blocking_rationale": "An abort can leave the exact live menu that the request detached without its original global subscription.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "When the same empty game still presents the exact active intake menu, rollback restores the subscription the request removed.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 590
      },
      "priority": "P2",
      "requested_correction": "Determine rollback ownership from the surviving admitted menu and its valid UI context independently of permission to dispatch a load for the current Player.",
      "requested_evidence": "Keep the same active menu and a distinguishable empty replacement Player installed through finalization. Show zero loads, the original subscription restored, both private objects retired and both request observers removed. The current negative receipts expose object retirement but omit guardRemoved and sceneObserverRemoved.",
      "title": "A Player change can leave the surviving intake menu unsubscribed",
      "trigger": "Pre-dispatch entry aborts after Player changes while the exact detached MainMenu remains active in the same empty game."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "FinishSummoningNativeProfile sets _kytonTerminal and stage -1 before cleanup, evidence writing and Complete. If finalization throws during a delayed refusal, CompleteKytonEntry catches the error and calls Finish again. The terminal latch returns immediately. An exception in scene-observer disposal also skips the following save-guard disposal.",
      "blocking_rationale": "The runner can lose its only path to a terminal result while its update callback or an independent guard remains installed.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A finalization error preserves the original failure, attempts each independent release and produces one terminal error result.",
      "id": "R5-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 578
      },
      "priority": "P2",
      "requested_correction": "Distinguish finalization in progress from completion. Preserve cleanup errors and guarantee an attempt to release independent resources and complete the request.",
      "requested_evidence": "Inject a bounded failure during pre-dispatch finalization, such as failure to write the profile evidence file while the result destination remains writable. Observe one terminal error, independent guard release and inert later delivery.",
      "title": "A cleanup exception can prevent terminal completion",
      "trigger": "Menu rollback, observer disposal or profile evidence writing throws after the terminal latch is set."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "The control replaces the ordinary Pulse call with a second call carrying its own copy of the ownership predicate. It measures observerUnchanged inside that clock callback, before Step can invoke the observer, then always throws. Removing the ordinary call's profile guard would leave the deciding control row unchanged.",
      "blocking_rationale": "The native row establishes a pause refusal for the control callback. Its observer count cannot establish the requested behavior at the ordinary clock-to-iterator boundary.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The replacement exercises the ordinary matched pulse and measures whether the actual presentation iterator advances.",
      "id": "R4-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 157
      },
      "priority": "P2",
      "requested_correction": "Use the same pause-restoration predicate and dispatch path for the ordinary run and the control. Limit the control to introducing the substitution and observing its effects.",
      "requested_evidence": "Count actual MoveNext entries across the outer step. With the original anchor still in the party, record the preserved replacement pause, zero subsequent observer entries and the enclosing failure from the ordinary guard.",
      "title": "The matched-clock control measures observer progress before dispatch",
      "trigger": "The matched main-character replacement control is selected."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "After a native action returns, Pulse can still tick its movement agent, assign the unit position and advance later actors. The bound profile is checked only after the loop and temporary mode rollback. The new substitution runs after all of those operations.",
      "blocking_rationale": "A later pause refusal cannot undo command, cooldown or movement updates already applied after the fixture lost its admitted main character.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once a native callback changes the admitted world identity, the manual clock stops advancing fixture actors and unwinds its owned temporary state.",
      "id": "R5-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint22Review.cs",
        "line": 187
      },
      "priority": "P2",
      "requested_correction": "Recheck the bound world identity at the native callback boundaries inside a Kyton manual pulse before continuing actor progression. Preserve the established pulse behavior for unrelated callers.",
      "requested_evidence": "Change MainCharacter during an early native action with the old anchor still in the party. Observe that subsequent movement and actor ticks are suppressed and the enclosing execution fails.",
      "title": "A manual pulse can continue advancing actors after main-character replacement",
      "trigger": "A native action changes MainCharacter while the matched pulse still has movement or additional actors to advance."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "With the world exact and mode.Current false, Release throws before disposing _nativeTicks or clearing _cleanup2NativeDefaultOwner. The outer iterator defers its settings rollback while that owner is present. Ordinary fixture cleanup then drops the fixture reference. The mode-only control restores the stack before raising the execution refusal, so its teardown avoids this branch.",
      "blocking_rationale": "The failed fixture can lose its recovery action while request-modified PauseOnEngagement or EnableTurnBasedMode values remain in effect. The protected-host transaction is a separate restoration boundary.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A mode refusal preserves the foreign stack and pause, releases request-local ownership and keeps deferred settings recoverable when the original context is available.",
      "id": "R5-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ElementalPresentation.cs",
        "line": 189
      },
      "priority": "P2",
      "requested_correction": "Handle interrupted Kyton lease disposal independently from native mode rollback. Carry unsettled request-owned settings through a safely identified recovery point.",
      "requested_evidence": "Hold the mode-only substitution through ordinary iterator disposal with distinguishable settings at intake. Verify request-local release, preservation of foreign pause and stack, retained execution failure and settings recovery once the original context returns.",
      "title": "Persistent Default-mode loss can strand deferred settings restoration",
      "trigger": "The active Default lease changes while the world stays exact and the changed mode remains active through iterator disposal."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F1",
      "rationale": "The same-Player cross-scene marker is preserved, pre-call failure retires both clones, and ordinary dispatch records one load. Rollback still skips the identical surviving menu when Player differs at finalization."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F1",
      "rationale": "Stage three now checks expiry after base registration. The clock restarts before native observer installation finishes, and the recorded delay occurs inside the delivered callback. It does not exercise terminal polling followed by late delivery."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F2",
      "rationale": "The ordinary source now checks exact profile ownership around the clock and observer. Native pause preservation was observed on the control's separate Pulse call. Its unconditional throw and early row count leave ordinary observer suppression unverified."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F3",
      "rationale": "Shared and nested infernal contacts now consult the acquired Default lease, and the first native refusal persists. The mode-only session recorded two denied native ticks, two deliveries to the registered handler, unchanged camera and capture count, and a failed execution verdict."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F4",
      "rationale": "The first-area assertion now names the same-Player loaded-area substitution. The overhaul assertion names the main-character substitution in that same player's party. Both match the structured controls."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a-r05-1bf792",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated Head-bound face and original chain regions are preserved. The attributed native comparisons cover warm interior, walking and daylight. The repair rejects same-Player cross-scene occupancy and suppresses shared weapon-contact capture after an observed Default-lease loss.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the brow, nose and mouth read clearly enough at ordinary gameplay scale using the closer-lit daylight pair, warm interior and walking views."
    ],
    "scope_reviewed": "Final Kyton child acceptance E1\u2013E3, all five pending findings, the round-five repair and its directly affected runtime paths.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
