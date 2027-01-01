<!-- agent-review:v1 enrollment=kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde key=r01-review part=1/1 sha256=8c90ea6b21e7f5122c5dbc4daf7e94c5b8cfb76404752d2d222184b1a9db4770 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `1049cbe95f`

**Decision:** `changes_required` — The native comparison supports the primary draw-delay repair. Two issues remain. A weapon swap can leave the waiting order eligible again if the original pistol returns before execution, and the new probe can skip its cleanup on abandonment while reporting restored isolation.

Continuation for Claude

Check the waiting order through a real weapon-set change and return to the original pistol before the draw cooldown expires. Preserve cancellation of the old intent and demonstrate that a fresh click still works. If the engine already cancels this sequence independently, provide the command and resource trace that establishes it. Also ensure that terminating the probe while it is suspended disposes the active case and reports any cleanup failure. Exercise that path and rerun the affected guarded scenario after changing the observer. Keep the repair confined to ordinary firearm orders and their probe. Preserve native action costs, automatic attack behavior, turn-based refusals, the excluded work and all runtime protections.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — Switching back to the original pistol can revive a waiting attack
- Location: `src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs:249`; acceptance: S04-A
- Basis: `requirement` — mission,exit:1; origin: first_review (The candidate introduces a new period during which a player-owned reload waits through equipment changes.)
- Consequence: A player who changes weapons while the order is waiting can get a late reload and shot at the old target without issuing another attack order.
- Evidence: The repaired weaponChanged trace at evidence/known-issues/s04-a-order-after-drawing.json lines 2625–2691 still has the unstarted reload after the swap at 0.33 seconds, with 2.13 seconds remaining. It disappears at 2.50 seconds. DualPistolActionBinding.Holds and InvalidOrderReason inspect present equipment, and OpeningCurrent checks the present weapon and degradation epoch. QuickDrawEquipmentPatches.cs lines 155–172 and 226–230 interrupt the Standard command on a free switch. This waiting reload occupies Move. QuickDrawPolicy and Gun Twirling permit free pistol holstering and redrawing even when the initial switch from a dagger was charged.
- Trigger: A Gunslinger with Quick Draw, Gun Twirling and grit switches from a dagger to an empty pistol, clicks during the charged draw, then cycles to another weapon set and back before the Move command starts.
- Expected: Once the player switches away from the firearm during the draw wait, that order loses its authority permanently. Returning to the same firearm requires a fresh order.
- Actual: The newly admitted reload retains its original item reference and checks the currently held item when it finally ticks. No intervening loss of that item is recorded. Returning to the original pistol can satisfy the same binding and pending-order checks again.
- Why it blocks / does not: The mission explicitly requires weapon swapping to cancel stale intent and forbids late firing. Checking the final weapon alone cannot distinguish uninterrupted ownership from an intervening swap.
- Requested correction: Make withdrawal of the ordered firearm during this wait invalidate the pending intent before it can spend an action or ammunition. Preserve unrelated equipment changes and existing manual, automatic and turn-based behavior.
- Requested evidence: Record a guarded real-time comparison with an initially charged draw, an accepted waiting reload, a switch away and back to the very same pistol before cooldown expiry, and no intervening attack click. Show the actual equipment transitions, command retirement, unchanged stock and chamber, and no late shot. A subsequent fresh click should reload and fire once. A native trace proving independent engine cancellation would also resolve this finding.

**R1-F2** · P2 · defect · blocks readiness — Abandoning a suspended draw case bypasses its cleanup
- Location: `tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs:67`; acceptance: S04-A
- Basis: `protected_guarantee` — guarantee:untruthful_evidence,instruction:docs/VALIDATION-POLICY.md; origin: first_review (The new probe uses the existing wrapper to hold newly introduced case-specific mutations across asynchronous waits.)
- Consequence: A failed or abandoned probe can leave the disposable game process altered while the harness records isolationRestored=true. That makes the cleanup record unreliable and can contaminate a following step. The separate host transaction still protects the owner's installation.
- Evidence: DualPistolRound2Probe.cs lines 59–77 obtain steps with GetEnumerator and never dispose it. DeedLifecycleProbes.cs lines 324–337 return a verdict directly on a pending predicate exception. Release calls ProbeCleanup.EndScript on the outer routine only. ProbeLifecycle.cs lines 64–69 and 253–261 derive restoration from the cleanup report. The passing lifecycle domain test uses nested foreach and owned resources, so it does not exercise this wrapper.
- Trigger: The harness reaches the step timeout, or a pending predicate throws while DrawOrder is suspended inside Round2Step.
- Expected: Ending the step by timeout, abandonment or a throwing wait predicate disposes the active case, attempts each necessary restoration and propagates cleanup failures to the isolation verdict.
- Actual: Both case loops delegate to Round2Step. That helper manually advances the DrawOrder enumerator without disposing it. When the outer script is disposed while suspended, DrawOrder's finally block at lines 256–288 is skipped. Its ammunition scope, log subscription, combat changes and turn-mode restoration are outside the generic release list.
- Why it blocks / does not: The mission requires verified restoration even on failure. The probe's isolation verdict must account for its own outstanding resources independently of the outer game-copy restoration.
- Requested correction: Ensure both loops dispose their active DrawOrder iterator on every exit. Use the existing owned-probe cleanup facilities where needed so that a failed release cannot silently skip other restoration or disappear into a case fault. Keep the change local to this probe where practical.
- Requested evidence: Exercise termination while the case is suspended after changing stock and turn mode. Show that the case cleanup runs, the log subscription is released and the original state returns. Demonstrate that an injected cleanup failure produces an unrestored isolation verdict. Rerun the affected guarded native route after the harness change.

**R1-F3** · P3 · optional_polish · non-blocking — Judge the reload start separately from its ammunition debit
- Location: `tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs:312`; acceptance: S04-A
- Basis: `follow_up` — draw-probe-regression-assertions; origin: first_review (The submitted observations allow direct review of these facts despite the weaker automated assertions.)
- Consequence: Future regressions could pass the automated verdict and require manual inspection of the course records to detect.
- Evidence: OrderAfterDrawingProbe.cs lines 232–239 record command transitions and debit timing separately, but lines 305–313 judge only outcomes and debit time. The current repaired traces themselves show correct admission and start timing.
- Trigger: A future change starts the reload early but delays its inventory transaction until after the draw, or discards an order before a cancellation control acts.
- Expected: The regression verdict directly checks that the expected waiting command was admitted and remained unstarted until the draw cleared.
- Actual: JudgeDrawOrder compares the powder debit time to the remaining draw cooldown. The recorded successful cases debit powder about 1.64 seconds after the reload starts. An early start can therefore pass this timing assertion. Cancellation rows also pass on zero spending and shots even if the opening command was never admitted.
- Why it blocks / does not: The current structured evidence demonstrates the correct timing and admission for the submitted cases.
- Requested correction: Consider asserting the recorded command admission and first started transition, including admission before each cancellation, alongside the existing debit and shot checks.
- Requested evidence: A trace with an early reload start but a later ammunition debit, or a cancellation trace with no initial command, should fail the strengthened verdict.

#### Evidence assessment

- **Inspected:** All seven changed files and the complete feature diff, including the three structured native records, mission, handoff, session and harness registration.; AGENTS.md, validation policy, review workflow, controller request, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.; The landed #329 firearm early return, fire-command admission, pending reload ownership, reload pricing and delivery, equipment changes, automatic attack decision, preview and harness lifecycle.
- **Executed verification:** The controller receipt and matching log SHA-256 confirm the focused gate on 1049cbe95f37d871b2fe0aa3d66a6ed1b58ecf8d. Production compilation took 23.8 seconds. The domain run selected 3,627 tests, with 3,626 passes, one unrelated symbolic-link test not applicable and zero failures. Total gate duration was 144.7 seconds.; The committed DATA observations for 20270101T015418Z show the 0.0.223 baseline losing four real-time orders. The matched earlier candidate run 20270101T020039Z corrects those four cases with the same harness. Both runs retain the faulty final turn-based observation.; The DATA run 20270101T025927Z records 17 passing cases. With 2.47 and 1.19 seconds of draw cooldown remaining, reload commands started at 2.50 and 1.20 seconds respectively. Each consumed one powder and one ball and produced one intended pistol attack. The recorded cancellation cases spent neither component and produced no shot.; All three recorded DATA transactions report successful restoration, unchanged owner installation and 95 owner saves, and matching before and after registry hashes. The passing run used product DLL fa795a66cc281914b2af3dde418cadec17a2e6100767717fc40bd7f5486ca0bc and harness DLL 8b91120f7bb626924c6359d7e0541fa836f3ce1f165d34b6f301ddcf0e9202a2.; Read-only Git inspection confirmed unchanged production source since 6a8dd675b and unchanged harness source since 7fd3fa798. The recorded harness source trees match Git. The mission bytes match the controller input and git diff --check passed.
- **Source inspection only:** Fresh-order provenance, the automatic and turn-based fallback exclusions, native submission and replacement accounting, exact-item pricing, delivery checks, and the relationship between completed non-misfire observations and discharged rounds.; Quick Draw and Gun Twirling equipment-change handling, the absence of equipment-change history in the waiting order, and the nested iterator disposal failure.; The game-copy wrapper's installation and save manifests, registry verification and transaction cleanup. The installed game assemblies were unavailable in the snapshot.
- **Required gaps:** The supplied weapon-change control leaves the original pistol unequipped. It does not establish terminal cancellation when that pistol returns before the waiting command starts.; The successful runs do not exercise abandonment of the new nested case iterator or establish truthful isolation reporting on that path.
- **Limitations:** The review sandbox permits source and evidence inspection only. I ran no builds, native tests or network operations. The foreground transcript was withheld, so the native assessment relies on the committed structured observations and source identities. The raw private session files and earlier 0.0.222 attempts were unavailable.; The native fixture used a synthetic level-one Gunslinger, an early pistol with Rapid Reload, disabled shooter AI, direct calls to the game's click handler and forced natural rolls. Other reload prices and active companion AI were not exercised by this session.; The baseline's final turn-based no-action case is invalid as disclosed. The separate move-spent comparison is valid. The corrected harness ran against the candidate.; The initial commit combines the mission with implementation and probe changes. The recorded matched baseline was obtained later. The complete foreground chronology and remote PR ownership checks could not be independently verified.

#### Summary

- **Delivered behavior:** The candidate admits a fresh ordinary player order for an otherwise available Move reload during a real-time Move cooldown. The game's command controller performs the wait. DATA observations demonstrate one reload and one intended shot for the reproduced draw failure, correct repeated-click and replacement-target behavior, and successful one-way cancellation controls.
- **Scope reviewed:** Complete S04-A diff and evidence. Adjacent paths inspected include desktop and controller input, automatic attack availability, attack preview, the shared spellstrike query, dual-pistol exclusion, firearm eligibility, order acceptance and merging, Stop and replacement handling, reload quote and delivery, discharge, Quick Draw and Gun Twirling, target-line prediction, fixture setup, probe abandonment and transaction restoration.
- **Pending later-phase work:** none
- **Unresolved questions:** The real-time probe always grants Rapid Reload and starts with both action counters clear. Behavior when an equipment change consumes Standard because Move was already spent remains unobserved.
- **Remaining owner review:** Howie retains gameplay acceptance, merge and release decisions after the blocking findings are resolved.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cf39-e034-78e3-8c0a-2b949427dc7f`, duration 628.3s, response sha256 `76f705f2187878b56fa156f19368dd0929de4e42419064fbc5b67b4d4435d73c`, request `kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde-r01-f7e47b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1049cbe95f37d871b2fe0aa3d66a6ed1b58ecf8d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native comparison supports the primary draw-delay repair. Two issues remain. A weapon swap can leave the waiting order eligible again if the original pistol returns before execution, and the new probe can skip its cleanup on abandonment while reporting restored isolation.\n\nContinuation for Claude\n\nCheck the waiting order through a real weapon-set change and return to the original pistol before the draw cooldown expires. Preserve cancellation of the old intent and demonstrate that a fresh click still works. If the engine already cancels this sequence independently, provide the command and resource trace that establishes it. Also ensure that terminating the probe while it is suspended disposes the active case and reports any cleanup failure. Exercise that path and rerun the affected guarded scenario after changing the observer. Keep the repair confined to ordinary firearm orders and their probe. Preserve native action costs, automatic attack behavior, turn-based refusals, the excluded work and all runtime protections.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log SHA-256 confirm the focused gate on 1049cbe95f37d871b2fe0aa3d66a6ed1b58ecf8d. Production compilation took 23.8 seconds. The domain run selected 3,627 tests, with 3,626 passes, one unrelated symbolic-link test not applicable and zero failures. Total gate duration was 144.7 seconds.",
      "The committed DATA observations for 20270101T015418Z show the 0.0.223 baseline losing four real-time orders. The matched earlier candidate run 20270101T020039Z corrects those four cases with the same harness. Both runs retain the faulty final turn-based observation.",
      "The DATA run 20270101T025927Z records 17 passing cases. With 2.47 and 1.19 seconds of draw cooldown remaining, reload commands started at 2.50 and 1.20 seconds respectively. Each consumed one powder and one ball and produced one intended pistol attack. The recorded cancellation cases spent neither component and produced no shot.",
      "All three recorded DATA transactions report successful restoration, unchanged owner installation and 95 owner saves, and matching before and after registry hashes. The passing run used product DLL fa795a66cc281914b2af3dde418cadec17a2e6100767717fc40bd7f5486ca0bc and harness DLL 8b91120f7bb626924c6359d7e0541fa836f3ce1f165d34b6f301ddcf0e9202a2.",
      "Read-only Git inspection confirmed unchanged production source since 6a8dd675b and unchanged harness source since 7fd3fa798. The recorded harness source trees match Git. The mission bytes match the controller input and git diff --check passed."
    ],
    "inspected": [
      "All seven changed files and the complete feature diff, including the three structured native records, mission, handoff, session and harness registration.",
      "AGENTS.md, validation policy, review workflow, controller request, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.",
      "The landed #329 firearm early return, fire-command admission, pending reload ownership, reload pricing and delivery, equipment changes, automatic attack decision, preview and harness lifecycle."
    ],
    "limitations": [
      "The review sandbox permits source and evidence inspection only. I ran no builds, native tests or network operations. The foreground transcript was withheld, so the native assessment relies on the committed structured observations and source identities. The raw private session files and earlier 0.0.222 attempts were unavailable.",
      "The native fixture used a synthetic level-one Gunslinger, an early pistol with Rapid Reload, disabled shooter AI, direct calls to the game's click handler and forced natural rolls. Other reload prices and active companion AI were not exercised by this session.",
      "The baseline's final turn-based no-action case is invalid as disclosed. The separate move-spent comparison is valid. The corrected harness ran against the candidate.",
      "The initial commit combines the mission with implementation and probe changes. The recorded matched baseline was obtained later. The complete foreground chronology and remote PR ownership checks could not be independently verified."
    ],
    "required_gaps": [
      "The supplied weapon-change control leaves the original pistol unequipped. It does not establish terminal cancellation when that pistol returns before the waiting command starts.",
      "The successful runs do not exercise abandonment of the new nested case iterator or establish truthful isolation reporting on that path."
    ],
    "source_inspection_only": [
      "Fresh-order provenance, the automatic and turn-based fallback exclusions, native submission and replacement accounting, exact-item pricing, delivery checks, and the relationship between completed non-misfire observations and discharged rounds.",
      "Quick Draw and Gun Twirling equipment-change handling, the absence of equipment-change history in the waiting order, and the nested iterator disposal failure.",
      "The game-copy wrapper's installation and save manifests, registry verification and transaction cleanup. The installed game assemblies were unavailable in the snapshot."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S04-A"
      ],
      "actual": "The newly admitted reload retains its original item reference and checks the currently held item when it finally ticks. No intervening loss of that item is recorded. Returning to the original pistol can satisfy the same binding and pending-order checks again.",
      "basis": {
        "consequence": "A player who changes weapons while the order is waiting can get a late reload and shot at the old target without issuing another attack order.",
        "evidence": "The repaired weaponChanged trace at evidence/known-issues/s04-a-order-after-drawing.json lines 2625\u20132691 still has the unstarted reload after the swap at 0.33 seconds, with 2.13 seconds remaining. It disappears at 2.50 seconds. DualPistolActionBinding.Holds and InvalidOrderReason inspect present equipment, and OpeningCurrent checks the present weapon and degradation epoch. QuickDrawEquipmentPatches.cs lines 155\u2013172 and 226\u2013230 interrupt the Standard command on a free switch. This waiting reload occupies Move. QuickDrawPolicy and Gun Twirling permit free pistol holstering and redrawing even when the initial switch from a dagger was charged.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The candidate introduces a new period during which a player-owned reload waits through equipment changes.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires weapon swapping to cancel stale intent and forbids late firing. Checking the final weapon alone cannot distinguish uninterrupted ownership from an intervening swap.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the player switches away from the firearm during the draw wait, that order loses its authority permanently. Returning to the same firearm requires a fresh order.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs",
        "line": 249
      },
      "priority": "P2",
      "requested_correction": "Make withdrawal of the ordered firearm during this wait invalidate the pending intent before it can spend an action or ammunition. Preserve unrelated equipment changes and existing manual, automatic and turn-based behavior.",
      "requested_evidence": "Record a guarded real-time comparison with an initially charged draw, an accepted waiting reload, a switch away and back to the very same pistol before cooldown expiry, and no intervening attack click. Show the actual equipment transitions, command retirement, unchanged stock and chamber, and no late shot. A subsequent fresh click should reload and fire once. A native trace proving independent engine cancellation would also resolve this finding.",
      "title": "Switching back to the original pistol can revive a waiting attack",
      "trigger": "A Gunslinger with Quick Draw, Gun Twirling and grit switches from a dagger to an empty pistol, clicks during the charged draw, then cycles to another weapon set and back before the Move command starts."
    },
    {
      "acceptance_ids": [
        "S04-A"
      ],
      "actual": "Both case loops delegate to Round2Step. That helper manually advances the DrawOrder enumerator without disposing it. When the outer script is disposed while suspended, DrawOrder's finally block at lines 256\u2013288 is skipped. Its ammunition scope, log subscription, combat changes and turn-mode restoration are outside the generic release list.",
      "basis": {
        "consequence": "A failed or abandoned probe can leave the disposable game process altered while the harness records isolationRestored=true. That makes the cleanup record unreliable and can contaminate a following step. The separate host transaction still protects the owner's installation.",
        "evidence": "DualPistolRound2Probe.cs lines 59\u201377 obtain steps with GetEnumerator and never dispose it. DeedLifecycleProbes.cs lines 324\u2013337 return a verdict directly on a pending predicate exception. Release calls ProbeCleanup.EndScript on the outer routine only. ProbeLifecycle.cs lines 64\u201369 and 253\u2013261 derive restoration from the cleanup report. The passing lifecycle domain test uses nested foreach and owned resources, so it does not exercise this wrapper.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The new probe uses the existing wrapper to hold newly introduced case-specific mutations across asynchronous waits.",
        "reference": "guarantee:untruthful_evidence,instruction:docs/VALIDATION-POLICY.md",
        "related_to": []
      },
      "blocking_rationale": "The mission requires verified restoration even on failure. The probe's isolation verdict must account for its own outstanding resources independently of the outer game-copy restoration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Ending the step by timeout, abandonment or a throwing wait predicate disposes the active case, attempts each necessary restoration and propagates cleanup failures to the isolation verdict.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs",
        "line": 67
      },
      "priority": "P2",
      "requested_correction": "Ensure both loops dispose their active DrawOrder iterator on every exit. Use the existing owned-probe cleanup facilities where needed so that a failed release cannot silently skip other restoration or disappear into a case fault. Keep the change local to this probe where practical.",
      "requested_evidence": "Exercise termination while the case is suspended after changing stock and turn mode. Show that the case cleanup runs, the log subscription is released and the original state returns. Demonstrate that an injected cleanup failure produces an unrestored isolation verdict. Rerun the affected guarded native route after the harness change.",
      "title": "Abandoning a suspended draw case bypasses its cleanup",
      "trigger": "The harness reaches the step timeout, or a pending predicate throws while DrawOrder is suspended inside Round2Step."
    },
    {
      "acceptance_ids": [
        "S04-A"
      ],
      "actual": "JudgeDrawOrder compares the powder debit time to the remaining draw cooldown. The recorded successful cases debit powder about 1.64 seconds after the reload starts. An early start can therefore pass this timing assertion. Cancellation rows also pass on zero spending and shots even if the opening command was never admitted.",
      "basis": {
        "consequence": "Future regressions could pass the automated verdict and require manual inspection of the course records to detect.",
        "evidence": "OrderAfterDrawingProbe.cs lines 232\u2013239 record command transitions and debit timing separately, but lines 305\u2013313 judge only outcomes and debit time. The current repaired traces themselves show correct admission and start timing.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The submitted observations allow direct review of these facts despite the weaker automated assertions.",
        "reference": "draw-probe-regression-assertions",
        "related_to": []
      },
      "blocking_rationale": "The current structured evidence demonstrates the correct timing and admission for the submitted cases.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The regression verdict directly checks that the expected waiting command was admitted and remained unstarted until the draw cleared.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs",
        "line": 312
      },
      "priority": "P3",
      "requested_correction": "Consider asserting the recorded command admission and first started transition, including admission before each cancellation, alongside the existing debit and shot checks.",
      "requested_evidence": "A trace with an early reload start but a later ammunition debit, or a cancellation trace with no initial command, should fail the strengthened verdict.",
      "title": "Judge the reload start separately from its ammunition debit",
      "trigger": "A future change starts the reload early but delays its inventory transaction until after the draw, or discards an order before a cancellation control acts."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde-r01-f7e47b",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate admits a fresh ordinary player order for an otherwise available Move reload during a real-time Move cooldown. The game's command controller performs the wait. DATA observations demonstrate one reload and one intended shot for the reproduced draw failure, correct repeated-click and replacement-target behavior, and successful one-way cancellation controls.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains gameplay acceptance, merge and release decisions after the blocking findings are resolved."
    ],
    "scope_reviewed": "Complete S04-A diff and evidence. Adjacent paths inspected include desktop and controller input, automatic attack availability, attack preview, the shared spellstrike query, dual-pistol exclusion, firearm eligibility, order acceptance and merging, Stop and replacement handling, reload quote and delivery, discharge, Quick Draw and Gun Twirling, target-line prediction, fixture setup, probe abandonment and transaction restoration.",
    "unresolved_questions": [
      "The real-time probe always grants Rapid Reload and starts with both action counters clear. Behavior when an equipment change consumes Standard because Move was already spent remains unobserved."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
