<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r02-review part=1/1 sha256=1369fac13c0c137a2977115665b80007db282e0519dcbcd46e78692370bd8014 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `7e4ab949ea`

**Decision:** `changes_required` — The repair demonstrates restraint, preservation of an existing attack, and successful same-turn arrival. The remaining blockers concern the independence of the baseline comparisons and inaccurate attribution of movement in the acceptance notes.

Continuation for Claude
Restore equivalent starting geometry for the affected comparisons on DATA. A new activation restores the action budget but leaves the pair wherever the preceding failed order took it. Establish the matched field-miss, helper and pointer routes independently, and isolate the pending-attack comparison from earlier travel. Preserve genuine IgnoreClick refusals. Reconcile the acceptance table with the grip-bounded observations and distinguish ignored pointer input from dispatched movement. Retain the existing evidence and concentrate any new native work on the affected comparisons. The verified product repairs and successful arrival cases need no redesign on the evidence reviewed. Keep the official Mounted Combat binary, release pins, guarded loader, disposable fixtures and restoration safeguards unchanged.

#### Findings

**R1-F3** · P2 · required_gap · blocks readiness — Fresh turns still carry earlier movement into later comparisons
- Location: `tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs:141`; acceptance: —
- Basis: `requirement` — mission,exit:1,evidence:source:evidence/black-tentacles-mounted/runs/20261226T225243Z-mounted-held.json:2476-2635; origin: new_evidence (The new isolated-turn reproduction verifies the budget and grip repairs but demonstrates that earlier movement still changes the geometry and validity of subsequent comparisons. This continues the original independence issue.)
- Consequence: The comparisons cannot isolate the input path from differences in starting position and attack reach. An earlier failed check still invalidates a later control, despite the restored action budgets for most cases.
- Evidence: BlackTentaclesMountedTravelProbe.cs lines 83–97, 141–148, 289–316 and 392–430. DATA 225243Z records freeStep travel of 1.200 m, heldHelper travel of 2.000 m, heldClick travel of 1.937 m, the changed attack approach at lines 4843–5021, and the inherited allowance failure at lines 5386–5425 and 5707. The repaired run records zero helper travel.
- Trigger: The uncorrected helper transports the held pair before the pointer or pending-attack comparison, or the held-next-turn order spends movement before the release control.
- Expected: The matched 2 m comparisons begin on equivalent ground with the same available route. A preceding failed order cannot change the reach or available movement needed by a later control.
- Actual: Afresh ends the old field and obtains a new turn, then Catch centers the field on the horse's current position. Ground also derives its destination from that position. The free control walks back 2 m, the free step advances 1.2 m, and the old helper then advances another 2 m before the pointer comparison. In the attack launch the old helper takes the pair away from the stationary enemy before attackThenClick. The subsequent ignored pointer attempt therefore observes a 1.513 m attack approach. The old releasedEdge attempt also inherits 0.778 seconds of movement and requests 7.2 m with 5.644 m available.
- Why it blocks / does not: The mission expressly requires a matched field miss on the same affordable path and independent attempts that remain usable after a failed check.
- Requested correction: Isolate the affected attempts or re-establish their starting geometry and legal movement through the guarded fixture. Preserve the verified fresh grips, empty command state, native budgets and genuine step allocation. Keep an ignored pointer attempt distinct from an admitted ground request, and classify any invalid historical controls explicitly.
- Requested evidence: Focused matched DATA observations on the uncorrected and corrected products showing equivalent start and goal geometry, attack reach where relevant, fresh grips and budgets, selection, IgnoreClick and dispatch outcomes. Show that a failed preceding walk cannot invalidate the following comparison.

**R2-F1** · P2 · defect · blocks readiness — The acceptance table counts post-release travel as held movement
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:178`; acceptance: —
- Basis: `regression` — file:planning/BLACK-TENTACLES-ACCEPTANCE.md; origin: repair_regression (The repair introduced this replacement comparison table and its descriptions of the new observer. The historical session-attribution error from R1-F8 was separately corrected.)
- Consequence: The acceptance record overstates restrained movement and can lead the owner to attribute an attack approach to a dispatched ground click. It also overstates the scope of the negative verdict checks.
- Evidence: 225243Z-mounted-held.json lines 9156–9168, 10024–10038, 10327–10359 and 4978–4979. The repaired 232312Z record at lines 4547–4548 also has ignored=true and clicked=false. BlackTentaclesMountedTravelProbe.cs line 403 explicitly disables refutation for freeAttackThenWalk.
- Trigger: Following the new before/after table to verify the approach, pending-attack pointer comparison and travel-verdict coverage.
- Expected: Reported held distances use the grip-bounded measurements. The notes distinguish an ignored pointer attempt, a dispatched helper request and travel from the attack itself, and describe the actual scope of verdict checks.
- Actual: The new table defines its distances as travel between grip and release but lists 4.527 m for the old attack approach. HoldWatch records 3.805 m through frame 5100, followed by Departed at frame 5101. The 4.527 m value is from the longer observation ending at frame 5114. The pending-attack pointer row also omits that IgnoreClick refused dispatch on both builds. The blanket statement about 15 or 16 negative copies per walk includes controls for which refutation was disabled.
- Why it blocks / does not: The mission requires reconciled before/after evidence, honest case verdicts and explicit treatment of differences between input paths.
- Requested correction: Correct the approach distance and identify the departure boundary. Explain the ignored pending-attack pointer attempts and the separate direct-helper evidence. Scope the negative-copy claim to the walks that actually ran those checks, and reconcile the table with any replacement observations from R1-F3.
- Requested evidence: A text check against the immutable grip records, input decisions and negative-copy results, with any new comparison sessions identified separately. This attribution correction alone requires no additional native run.

**R2-F2** · P3 · optional_polish · non-blocking — The free-step allowance check reads the earlier movement context
- Location: `tools/LoaderCompatHarness/BlackTentaclesHoldWatch.cs:243`; acceptance: —
- Basis: `follow_up` — step allowance verification; origin: repair_regression (The new verifier reads a pre-prediction allowance even though the same repair records the effective movement context at dispatch.)
- Consequence: The negative-copy check does not exercise the synchronized step allowance. The recorded 1.2 m control is inside both limits, so this does not invalidate that observed step.
- Evidence: 232312Z-mounted-held.json lines 1729–1774 and 1804–1809, together with BlackTentaclesHoldWatch.cs lines 243 and 277.
- Trigger: The rider selects a free step before Mounted Combat synchronizes the horse's movement context.
- Expected: The allowance check and its negative copy use the native movement context effective for the dispatched order.
- Actual: TravelFaults always compares requested distance with input.horseMetres. During the explicit free-step control that value is 7.62 m before the mount adopts the step. The atClick and issued observations both show the effective 2.286 m allowance. The negative copy modifies only the earlier value.
- Why it blocks / does not: The actual free step and paid arrival have sufficient observed allowance and correct accounting. This is a limitation of the additional negative-copy check.
- Requested correction: Use the synchronized allowance when available and mutate that same observation in the negative case.
- Requested evidence: A verdict example in which the earlier ordinary allowance is ample but the effective step allowance is insufficient.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — KeepRefusedAttack covers the second cancellation path for the hold-refused ground report. DATA 232312Z attackThenHelper retains the pending command and intent, records the original command among the paid attacks, and shows zero travel. The stationary attack, escape preservation and accepted free replacement controls are separate. The pointer case was ignored before dispatch.
- **R1-F2** — `fix_verified` — The arrival fixture enables turns before hostile creation and uses alreadyInTurns when joining. The clean precombat state, turn-based combat observations, two paid attempts, activation-2 arrival and round-3 renewal support the corrected setup. The sanitized precombat setting omission is recorded as a limitation.
- **R1-F3** — `fix_rejected` — The new turns and fields correctly restore the grips, selection, command state and budgets for the primary held orders. Both step contexts and actual step time are verified. Spatial state still carries across failed orders, and the old release control demonstrably inherits spent movement. The remaining issue is narrower than in round 1.
- **R1-F4** — `fix_verified` — The grip-event callback and per-frame HoldWatch cover the underway walk, fresh orders, both release orders, attacks and charge. DATA records retain both bodies' maxima, seat displacement, attachment, order identities and movement accounts. The repaired holds show zero horse displacement and no movement-time debit, including the previously unexplained rider adjustment.
- **R1-F5** — `fix_verified` — The positive observer now retains the original UnitMoveTo and requested goal, checks terminal Success, attachment, activation and payment, and fails a missing order. The normal and delayed DATA arrivals reconcile movement time and horse-only payment, and their negative copies reject the prohibited outcomes. The optional step-allowance observation is separate.
- **R1-F6** — `fix_verified` — The loaded KMG and KMC identities match the admitted DLLs and the new records show all seven active bindings. Owner checks both actors and IsCurrentPairOwner. The real-time fixture remounted the pair from generation 2 to 3. The offline receipt resolves the mandatory surface and ground-report text on all five exact releases.
- **R1-F7** — `fix_verified` — The captured DATA safety receipt identifies the command, clean source commit, matching script and recipe hashes, 10-second duration, exit code zero, 268 named passes and 126 required scenarios. It includes the held recipe and positive and negative provider identity checks.
- **R1-F8** — `fix_verified` — The historical queued walk is correctly attributed to 200402Z and the attacks and Auto choice to 200823Z. The final-build mappings to 222644Z and 223109Z also match the records. Historical refusal claims distinguish the three executed earlier releases from offline-only 0.3.0, and the E58/E59 wording is scoped correctly.

#### Evidence assessment

- **Inspected:** Mission and its matching SHA-256, applicable repository instructions, developer report, transcript guide, prior ledger, controller gate receipt and log.; Repair diff from a01df4d1bead6ddc53de85ba029a88296e7a3f61, relevant production changes from master, pinned loader intake and recipe, offline contract checker, harness changes, acceptance notes, decisions, guide and changelog.; Structured records for the new successful and failed sessions, the uncorrected 225243Z comparison, and relevant historical records including 154850Z, 193724Z, 194530Z, 200402Z and 200823Z.
- **Executed verification:** The controller receipt binds the focused black-tentacles gate to 7e4ab949ea886a647ed595fae1702f11ae36a951. Production compilation and 18 selected tests passed in 25.2 seconds. The recorded log hash matches the supplied log.; DATA offline receipts at af92685fe show 268 loader safety checks passed, 126 of 126 required scenarios executed, and all five provider bindings resolved. The recorded script and held-recipe hashes match the snapshot.; Six passing DATA sessions contain 14 passing launches on product producer 12c37dea8642, DLL 932f6c473e6dcc705397162ff6b1bf202ab91ea25388615949d2616424ce45e3. All 28 monitored attached holds recorded zero horse travel. The records report successful restoration, unchanged owner installation and saves, and restored save isolation.; DATA run 232312Z records the original horse walk succeeding 0.027 m from its 4 m goal in activation 2, with 1.567 seconds charged to the horse, unchanged rider budgets, the horse Standard still spent and renewal in round 3. Run 231550Z records the delayed 2 m arrival.; DATA run 222644Z records the same queued walk through paid failure, retry and Success. Runs 220927Z, 223109Z and 231550Z cover both release orders, unmounted behavior, attacks, Auto, interruption, dismount and the second pair.
- **Source inspection only:** The exact-pair owner and generation checks, live HoldOn lookup, cancellation prefixes and unchanged escape scheduling were inspected in source. The offline receipt establishes member resolution across all five releases, while native execution of the new hooks is established only for 0.3.1.; No production files changed between the tested producer 12c37dea8642 and the candidate. Later harness revisions and their recorded session identities were checked separately.
- **Required gaps:** A spatially matched field-miss, helper and pointer comparison independent of preceding movement failures.; Acceptance notes that accurately distinguish movement during a grip from later travel and ignored input from dispatched ground orders.
- **Limitations:** The review was read-only. I did not build, launch Kingmaker, inspect the live installation or access the network. The foreground developer transcript was withheld. Native conclusions rely on the supplied structured DATA observations and their recorded identities.; The sanitized beforeAnyEnemy object omits turnBasedSetting. The pre-admission setting is established by the fixture source, the clean precombat state and the subsequent combat-mode observations. The two round-zero observations precede active turn-based combat.; The pointer attempt over an existing attack was ignored on both builds. The direct helper supplies the exercised cancellation regression. No physical mouse input is established.; Mounted Combat 0.3.0 was checked offline only. The earlier recognized releases were not run with this repair. Stock mounts, additional mod combinations and saving during a rider-only hold remain outside the demonstrated coverage.

#### Summary

- **Delivered behavior:** The repaired adapter prevents the observed voluntary transport of a held rider, preserves pending attacks and escapes on the exercised refusal path, and retains independent actor payments. DATA demonstrates normal and delayed same-turn arrival, queued real-time recovery and the principal cleanup controls. The remaining blockers affect the matched reproduction and its reporting.
- **Scope reviewed:** Round-2 repair, all eight prior findings, exact provider identification and binding, current-pair validation, live holds, cancellation and escape callers, pointer prediction and dispatch, step allocation, charge and attack approach, grip monitoring, ordinary and delayed movement, real-time queued orders, dismount, dispel, second-pair and unmounted controls, loader safety, restoration records and documentation.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Owner acceptance of the gameplay rule and player-facing wording after the evidence corrections.; Merge and release decisions remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b4bd-37f7-7d50-982b-db6504485fe1`, duration 644.7s, response sha256 `439ffe09d1b8cf9529947c7c94a4c09e42ce038d53e82fde0a212ba7935670b1`, request `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r02-5fe2de`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "7e4ab949ea886a647ed595fae1702f11ae36a951",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The repair demonstrates restraint, preservation of an existing attack, and successful same-turn arrival. The remaining blockers concern the independence of the baseline comparisons and inaccurate attribution of movement in the acceptance notes.\n\nContinuation for Claude\nRestore equivalent starting geometry for the affected comparisons on DATA. A new activation restores the action budget but leaves the pair wherever the preceding failed order took it. Establish the matched field-miss, helper and pointer routes independently, and isolate the pending-attack comparison from earlier travel. Preserve genuine IgnoreClick refusals. Reconcile the acceptance table with the grip-bounded observations and distinguish ignored pointer input from dispatched movement. Retain the existing evidence and concentrate any new native work on the affected comparisons. The verified product repairs and successful arrival cases need no redesign on the evidence reviewed. Keep the official Mounted Combat binary, release pins, guarded loader, disposable fixtures and restoration safeguards unchanged.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt binds the focused black-tentacles gate to 7e4ab949ea886a647ed595fae1702f11ae36a951. Production compilation and 18 selected tests passed in 25.2 seconds. The recorded log hash matches the supplied log.",
      "DATA offline receipts at af92685fe show 268 loader safety checks passed, 126 of 126 required scenarios executed, and all five provider bindings resolved. The recorded script and held-recipe hashes match the snapshot.",
      "Six passing DATA sessions contain 14 passing launches on product producer 12c37dea8642, DLL 932f6c473e6dcc705397162ff6b1bf202ab91ea25388615949d2616424ce45e3. All 28 monitored attached holds recorded zero horse travel. The records report successful restoration, unchanged owner installation and saves, and restored save isolation.",
      "DATA run 232312Z records the original horse walk succeeding 0.027 m from its 4 m goal in activation 2, with 1.567 seconds charged to the horse, unchanged rider budgets, the horse Standard still spent and renewal in round 3. Run 231550Z records the delayed 2 m arrival.",
      "DATA run 222644Z records the same queued walk through paid failure, retry and Success. Runs 220927Z, 223109Z and 231550Z cover both release orders, unmounted behavior, attacks, Auto, interruption, dismount and the second pair."
    ],
    "inspected": [
      "Mission and its matching SHA-256, applicable repository instructions, developer report, transcript guide, prior ledger, controller gate receipt and log.",
      "Repair diff from a01df4d1bead6ddc53de85ba029a88296e7a3f61, relevant production changes from master, pinned loader intake and recipe, offline contract checker, harness changes, acceptance notes, decisions, guide and changelog.",
      "Structured records for the new successful and failed sessions, the uncorrected 225243Z comparison, and relevant historical records including 154850Z, 193724Z, 194530Z, 200402Z and 200823Z."
    ],
    "limitations": [
      "The review was read-only. I did not build, launch Kingmaker, inspect the live installation or access the network. The foreground developer transcript was withheld. Native conclusions rely on the supplied structured DATA observations and their recorded identities.",
      "The sanitized beforeAnyEnemy object omits turnBasedSetting. The pre-admission setting is established by the fixture source, the clean precombat state and the subsequent combat-mode observations. The two round-zero observations precede active turn-based combat.",
      "The pointer attempt over an existing attack was ignored on both builds. The direct helper supplies the exercised cancellation regression. No physical mouse input is established.",
      "Mounted Combat 0.3.0 was checked offline only. The earlier recognized releases were not run with this repair. Stock mounts, additional mod combinations and saving during a rider-only hold remain outside the demonstrated coverage."
    ],
    "required_gaps": [
      "A spatially matched field-miss, helper and pointer comparison independent of preceding movement failures.",
      "Acceptance notes that accurately distinguish movement during a grip from later travel and ignored input from dispatched ground orders."
    ],
    "source_inspection_only": [
      "The exact-pair owner and generation checks, live HoldOn lookup, cancellation prefixes and unchanged escape scheduling were inspected in source. The offline receipt establishes member resolution across all five releases, while native execution of the new hooks is established only for 0.3.1.",
      "No production files changed between the tested producer 12c37dea8642 and the candidate. Later harness revisions and their recorded session identities were checked separately."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "Afresh ends the old field and obtains a new turn, then Catch centers the field on the horse's current position. Ground also derives its destination from that position. The free control walks back 2 m, the free step advances 1.2 m, and the old helper then advances another 2 m before the pointer comparison. In the attack launch the old helper takes the pair away from the stationary enemy before attackThenClick. The subsequent ignored pointer attempt therefore observes a 1.513 m attack approach. The old releasedEdge attempt also inherits 0.778 seconds of movement and requests 7.2 m with 5.644 m available.",
      "basis": {
        "consequence": "The comparisons cannot isolate the input path from differences in starting position and attack reach. An earlier failed check still invalidates a later control, despite the restored action budgets for most cases.",
        "evidence": "BlackTentaclesMountedTravelProbe.cs lines 83\u201397, 141\u2013148, 289\u2013316 and 392\u2013430. DATA 225243Z records freeStep travel of 1.200 m, heldHelper travel of 2.000 m, heldClick travel of 1.937 m, the changed attack approach at lines 4843\u20135021, and the inherited allowance failure at lines 5386\u20135425 and 5707. The repaired run records zero helper travel.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new isolated-turn reproduction verifies the budget and grip repairs but demonstrates that earlier movement still changes the geometry and validity of subsequent comparisons. This continues the original independence issue.",
        "reference": "mission,exit:1,evidence:source:evidence/black-tentacles-mounted/runs/20261226T225243Z-mounted-held.json:2476-2635",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires a matched field miss on the same affordable path and independent attempts that remain usable after a failed check.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The matched 2 m comparisons begin on equivalent ground with the same available route. A preceding failed order cannot change the reach or available movement needed by a later control.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs",
        "line": 141
      },
      "priority": "P2",
      "requested_correction": "Isolate the affected attempts or re-establish their starting geometry and legal movement through the guarded fixture. Preserve the verified fresh grips, empty command state, native budgets and genuine step allocation. Keep an ignored pointer attempt distinct from an admitted ground request, and classify any invalid historical controls explicitly.",
      "requested_evidence": "Focused matched DATA observations on the uncorrected and corrected products showing equivalent start and goal geometry, attack reach where relevant, fresh grips and budgets, selection, IgnoreClick and dispatch outcomes. Show that a failed preceding walk cannot invalidate the following comparison.",
      "title": "Fresh turns still carry earlier movement into later comparisons",
      "trigger": "The uncorrected helper transports the held pair before the pointer or pending-attack comparison, or the held-next-turn order spends movement before the release control."
    },
    {
      "acceptance_ids": [],
      "actual": "The new table defines its distances as travel between grip and release but lists 4.527 m for the old attack approach. HoldWatch records 3.805 m through frame 5100, followed by Departed at frame 5101. The 4.527 m value is from the longer observation ending at frame 5114. The pending-attack pointer row also omits that IgnoreClick refused dispatch on both builds. The blanket statement about 15 or 16 negative copies per walk includes controls for which refutation was disabled.",
      "basis": {
        "consequence": "The acceptance record overstates restrained movement and can lead the owner to attribute an attack approach to a dispatched ground click. It also overstates the scope of the negative verdict checks.",
        "evidence": "225243Z-mounted-held.json lines 9156\u20139168, 10024\u201310038, 10327\u201310359 and 4978\u20134979. The repaired 232312Z record at lines 4547\u20134548 also has ignored=true and clicked=false. BlackTentaclesMountedTravelProbe.cs line 403 explicitly disables refutation for freeAttackThenWalk.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced this replacement comparison table and its descriptions of the new observer. The historical session-attribution error from R1-F8 was separately corrected.",
        "reference": "file:planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "related_to": []
      },
      "blocking_rationale": "The mission requires reconciled before/after evidence, honest case verdicts and explicit treatment of differences between input paths.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Reported held distances use the grip-bounded measurements. The notes distinguish an ignored pointer attempt, a dispatched helper request and travel from the attack itself, and describe the actual scope of verdict checks.",
      "id": "R2-F1",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 178
      },
      "priority": "P2",
      "requested_correction": "Correct the approach distance and identify the departure boundary. Explain the ignored pending-attack pointer attempts and the separate direct-helper evidence. Scope the negative-copy claim to the walks that actually ran those checks, and reconcile the table with any replacement observations from R1-F3.",
      "requested_evidence": "A text check against the immutable grip records, input decisions and negative-copy results, with any new comparison sessions identified separately. This attribution correction alone requires no additional native run.",
      "title": "The acceptance table counts post-release travel as held movement",
      "trigger": "Following the new before/after table to verify the approach, pending-attack pointer comparison and travel-verdict coverage."
    },
    {
      "acceptance_ids": [],
      "actual": "TravelFaults always compares requested distance with input.horseMetres. During the explicit free-step control that value is 7.62 m before the mount adopts the step. The atClick and issued observations both show the effective 2.286 m allowance. The negative copy modifies only the earlier value.",
      "basis": {
        "consequence": "The negative-copy check does not exercise the synchronized step allowance. The recorded 1.2 m control is inside both limits, so this does not invalidate that observed step.",
        "evidence": "232312Z-mounted-held.json lines 1729\u20131774 and 1804\u20131809, together with BlackTentaclesHoldWatch.cs lines 243 and 277.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The new verifier reads a pre-prediction allowance even though the same repair records the effective movement context at dispatch.",
        "reference": "step allowance verification",
        "related_to": []
      },
      "blocking_rationale": "The actual free step and paid arrival have sufficient observed allowance and correct accounting. This is a limitation of the additional negative-copy check.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The allowance check and its negative copy use the native movement context effective for the dispatched order.",
      "id": "R2-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesHoldWatch.cs",
        "line": 243
      },
      "priority": "P3",
      "requested_correction": "Use the synchronized allowance when available and mutate that same observation in the negative case.",
      "requested_evidence": "A verdict example in which the earlier ordinary allowance is ample but the effective step allowance is insufficient.",
      "title": "The free-step allowance check reads the earlier movement context",
      "trigger": "The rider selects a free step before Mounted Combat synchronizes the horse's movement context."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "KeepRefusedAttack covers the second cancellation path for the hold-refused ground report. DATA 232312Z attackThenHelper retains the pending command and intent, records the original command among the paid attacks, and shows zero travel. The stationary attack, escape preservation and accepted free replacement controls are separate. The pointer case was ignored before dispatch."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The arrival fixture enables turns before hostile creation and uses alreadyInTurns when joining. The clean precombat state, turn-based combat observations, two paid attempts, activation-2 arrival and round-3 renewal support the corrected setup. The sanitized precombat setting omission is recorded as a limitation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The new turns and fields correctly restore the grips, selection, command state and budgets for the primary held orders. Both step contexts and actual step time are verified. Spatial state still carries across failed orders, and the old release control demonstrably inherits spent movement. The remaining issue is narrower than in round 1."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The grip-event callback and per-frame HoldWatch cover the underway walk, fresh orders, both release orders, attacks and charge. DATA records retain both bodies' maxima, seat displacement, attachment, order identities and movement accounts. The repaired holds show zero horse displacement and no movement-time debit, including the previously unexplained rider adjustment."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The positive observer now retains the original UnitMoveTo and requested goal, checks terminal Success, attachment, activation and payment, and fails a missing order. The normal and delayed DATA arrivals reconcile movement time and horse-only payment, and their negative copies reject the prohibited outcomes. The optional step-allowance observation is separate."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The loaded KMG and KMC identities match the admitted DLLs and the new records show all seven active bindings. Owner checks both actors and IsCurrentPairOwner. The real-time fixture remounted the pair from generation 2 to 3. The offline receipt resolves the mandatory surface and ground-report text on all five exact releases."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The captured DATA safety receipt identifies the command, clean source commit, matching script and recipe hashes, 10-second duration, exit code zero, 268 named passes and 126 required scenarios. It includes the held recipe and positive and negative provider identity checks."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "The historical queued walk is correctly attributed to 200402Z and the attacks and Auto choice to 200823Z. The final-build mappings to 222644Z and 223109Z also match the records. Historical refusal claims distinguish the three executed earlier releases from offline-only 0.3.0, and the E58/E59 wording is scoped correctly."
    }
  ],
  "request_id": "kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r02-5fe2de",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repaired adapter prevents the observed voluntary transport of a held rider, preserves pending attacks and escapes on the exercised refusal path, and retains independent actor payments. DATA demonstrates normal and delayed same-turn arrival, queued real-time recovery and the principal cleanup controls. The remaining blockers affect the matched reproduction and its reporting.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner acceptance of the gameplay rule and player-facing wording after the evidence corrections.",
      "Merge and release decisions remain with Howie."
    ],
    "scope_reviewed": "Round-2 repair, all eight prior findings, exact provider identification and binding, current-pair validation, live holds, cancellation and escape callers, pointer prediction and dispatch, step allocation, charge and attack approach, grip monitoring, ordinary and delayed movement, real-time queued orders, dismount, dispel, second-pair and unmounted controls, loader safety, restoration records and documentation.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
