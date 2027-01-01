<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229074158-0958 key=r01-review part=1/1 sha256=4dd4dc6c9fc7cde8893a59efd566aab2d0e3331ff092109b0834cbedc253ab28 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `1332a1275f`

**Decision:** `changes_required` — The focused gate passed, and the requested nested-departure and slot-chain corrections are supported by their tests. The console withdrawal requirement remains incomplete. The hand-edit, wasp and timing probes can still produce misleading results, and interrupted ownership probes can leave fixture state behind.

Continuation for Claude
Address R1-F1 through R1-F6 before requesting another review. Restore next-update withdrawal for the second-dialog case, demonstrate rejection without payment using a genuinely priced command, and apply sting identity to the observer's counting and completion decisions. Make the long-walk verdict enforce its declared buff setup. Ensure interrupted ownership probes release everything they acquire, and narrow the historical paused-texture claim to what its observer established. Add focused regressions that would fail under the current implementations and provide the required controller gate receipt on the repaired candidate. Keep the historical results attached to their original builds. The additional DATA block and six matched walks remain conditional on owner approval. Keep the PR in draft and preserve the installation, saves, rollback evidence, laptop, other PRs, version and release boundaries.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — A second gamepad dialog can still leave rows active for half a second
- Location: `src/KingmakerGunslinger/Spells/Teleportation/ConsoleDialogWatch.cs:19`; acceptance: T17
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review found an explicit exception to the required next-update behavior in the new implementation and its regression test.)
- Consequence: The original stale-row window remains possible under a covering second view. A controller user can continue navigating actions that should already have been withdrawn.
- Evidence: ConsoleDialogWatch.cs lines 16–21, TeleportationConfirmationSurface.cs lines 82–96 and WorldMapPointConsoleSpellActionRuntime.cs lines 263–286 implement the throttle. ConsoleDialogWatchTests.cs lines 71–77 exercise this precise state and allow approximately 0.52 seconds.
- Trigger: Settle the rows, open a second gamepad dialog immediately after a full search, and restore UiTimeScale to 1 before the next row update.
- Expected: A bound covering dialog should withdraw the rows on the next update, independently of the interface clock. A queued choice must leave the destination and unrelated callbacks untouched.
- Actual: After a recently completed search, Covers returns false for up to half a second when the primary view is clear and UiTimeScale is 1. The added test explicitly opens a second dialog, restores the clock and accepts delayed removal. The selection guard protects cancellation, but the rows remain registered and selectable during that interval.
- Why it blocks / does not: The mission requires next-update withdrawal for covered or replaced views. The clock-based exception leaves a supported test case outside that requirement.
- Requested correction: Make coverage detection reliable on the next update for secondary views as well as the primary view. Retain the same-frame selection guard. If relying on an engine invariant, establish specifically why a bound second view cannot coexist with a running clock throughout the interval under test.
- Requested evidence: Change the existing late-dialog fixture to require withdrawal after one Update. Retain the device-switch, replaced-model, same-frame selection, callback preservation and ordinary successful-choice checks.

**R1-F2** · P1 · evidence_gap · blocks readiness — The hand-edit probe cannot establish that rejection costs no action
- Location: `tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs:122`; acceptance: X2
- Basis: `required_evidence` — mission,exit:1; origin: first_review (Tracing the new probe through its pricing and payment callers exposed a misleading positive result despite the passing domain test.)
- Consequence: The test can pass despite an erroneous action debit that expires before sampling. It also cannot establish that the deliberately queued command really had a payable action cost.
- Evidence: BlackTentaclesHandEditsProbe.cs lines 70–74, 110–128 and 145–148. ReloadTestMusketAbilityBlueprints.cs line 114 configures Free. ReloadAbilityPresentationPatches.cs lines 35–37 and 159–195 require the original blueprint. HeldHandsTests.cs lines 28–43 simulate payment independently of the command hooks.
- Trigger: Run either becomes-impossible case with the cloned ability and allow an erroneous cooldown to expire during the probe's existing wait.
- Expected: Exercise a command with a demonstrable price and independently observe that rejection adds no action charge, consumes no relevant ammunition and performs no action.
- Actual: The probe clones ReloadTestMusketAbility, whose configured action is Free. The dynamic reload price requires reference identity with the original blueprint, so it does not price this clone. The rejection branch then waits for both cooldowns to reach zero before asserting that both are zero. The domain Order fixture increments its own Paid counter only after its own refusal checks.
- Why it blocks / does not: No cost on rejection through actual decision paths is an explicit X2 acceptance condition. The current assertion cannot discriminate that behavior.
- Requested correction: Use a genuinely priced command for each editing direction, establish its price with a successful control, and measure the debit at the relevant command boundary before cooldown decay can hide it. Keep the same-array, same-frame availability and reason checks for loading and nested strikes.
- Requested evidence: Provide a focused check demonstrating that an injected debit fails the observer and an unchanged balance passes. Show the successful control's effective command price and the rejection observations. Compile the corrected probe and retain its native execution as deferred until the approved DATA block.

**R1-F3** · P2 · defect · blocks readiness — Unrelated attacks still advance the wasp scenario and consume impact captures
- Location: `src/KingmakerGunslinger/RuntimeTesting/SummonSameTurnActivationScenario.cs:1883`; acceptance: T13
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review traced the corrected identity comparison through the surrounding observer and its termination conditions.)
- Consequence: One unrelated attack and one real sting can terminate observation before the second sting arrives, creating a misleading failure. An unrelated attack can also be recorded as a wasp impact and displace the requested capture.
- Evidence: SummonSameTurnActivationScenario.cs lines 1622–1633, 1880–1918, 2050–2058 and 2613–2644. StrikeCourseTests.cs lines 116–124 feed the contact verdict directly, bypassing the counter, completion and capture paths.
- Trigger: A summoned wasp resolves an unrelated weapon attack against the scenario hostile before its second sting, including an attack nested inside the first sting.
- Expected: For the wasp scenario, only matching sting attacks against the intended target count toward the required two attacks, consume sting captures and satisfy the wait. Missing or mismatched poses must remain failed entries for their own stings.
- Actual: ObserveSummonAttack increments _flightTargetAttacksByUnit and enters impact geometry for any weapon against the hostile. Only the inner contact verdict filters for a sting. The real-time wait finishes at two unfiltered attacks, and the first two geometry callbacks can consume the wasp camera captures.
- Why it blocks / does not: The mission specifically requires unrelated attacks to be distinguished by the wasp observer. Filtering the final measurement alone leaves the observation window and evidence selection incorrect.
- Requested correction: Apply the sting admission rule to the wasp-specific count, geometry, capture and completion paths. Preserve general summon attack diagnostics and the existing behavior for other flight creatures.
- Requested evidence: Exercise an unrelated weapon before and between two genuine stings through the observer decision used to count and finish. Confirm the wait continues until two stings, only those stings own captures, and a missing first pose or nested identity mismatch still fails.

**R1-F4** · P2 · defect · blocks readiness — A long walk can qualify with an incomplete planned buff set
- Location: `tools/LoaderCompatHarness/WorkCostProbe.cs:362`; acceptance: Timing
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review compared the passing validity test with the production caller and the declared session recipe.)
- Consequence: A walk can qualify under a different buff workload from the declared matched scene, undermining comparisons between packages.
- Evidence: WorkCostProbe.cs lines 290–305 and 362–365, sessions/long-walk.json line 3 and FrameRecordTests.cs lines 78–82. The domain test retains the original expected set when a buff is absent. The harness constructs its expected set after discovery.
- Trigger: Resolve seven of the eight declared buffs, apply all seven successfully to all six walkers, and otherwise satisfy the frame and movement requirements.
- Expected: The declared permanent buff set must be independently established and present on all six walkers at both observations. Failure to resolve any required identity must invalidate the recorded walk.
- Actual: The harness defines eight named buffs, discovers whichever of them are available, accepts as few as five, and passes that discovered subset to LongWalkRules as the planned set. All six walkers can therefore miss the same expected buff while row.valid remains true.
- Why it blocks / does not: The new validator must establish the matched active-buff workload. It currently permits a missing common buff to disappear from both the observation and its expected value.
- Requested correction: Keep the planned identities independent of successful discovery and incorporate missing planned buffs into the recorded validity verdict. Ensure the published recipe and the enforced fixed workload agree.
- Requested evidence: Add a focused setup-to-verdict case in which one planned blueprint is unavailable to all six walkers. It must produce valid=false even with complete frame coverage and adequate movement. Retain the complete-set, individual mismatch, skipped-frame and stationary-walker controls.

**R1-F5** · P1 · defect · blocks readiness — Interrupted ownership probes can leave shared fixture state behind
- Location: `tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs:50`; acceptance: X2, T9, Pistols
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,instruction:AGENTS.md; origin: first_review (Failure-path inspection found a concrete mismatch between the new probes' resource ownership and the existing runner's abandonment contract.)
- Consequence: A failed probe can report restored isolation and allow the next ownership step to run with altered shared inventory, disabled brains or live event handlers. This compromises the disposable fixture and subsequent observations.
- Evidence: FirearmIdentityProbe.cs lines 118–173, BlackTentaclesDefenceProbe.cs lines 325–327 and BlackTentaclesHandEditsProbe.cs lines 50–86 acquire state across yields. DeedLifecycleProbes.cs lines 320–335 and 610–671 can terminate without unwinding the routine. HarnessRunner.cs lines 191–221 and 292–314 use the resulting cleanup report to decide continuation. ownership-checks.json enables continueOnFailure.
- Trigger: The outer step times out while a probe is suspended, or a pending predicate throws before the next MoveNext call.
- Expected: Every acquired resource must be released on normal completion, predicate failure, outer timeout and abandonment. Cleanup failures must prevent continuation.
- Actual: The new ownership scenarios keep restoration work in iterator finally or using blocks across yields. DeedLifecycleProbe.Release does not dispose the suspended routine. The firearm probe's silenced brains and nested subscriber, the nested tentacle subscriber and the hand-edit ammunition scope are consequently outside guaranteed cleanup when the runner abandons a suspended step.
- Why it blocks / does not: The runner explicitly guarantees isolation before another step starts. The newly added probes can bypass that guarantee on interruption. This finding concerns in-process fixture isolation and makes no claim of observed damage to player saves.
- Requested correction: Make the new probe resources part of the runner's guaranteed cleanup, either through the existing owned-resource mechanism or reliable iterator disposal with separately reported cleanup failures. Cover the other new ownership probes that use the same pattern.
- Requested evidence: Add an offline lifecycle regression that terminates a suspended probe after acquiring inventory, brain and subscription state. Verify restoration, exactly-once release and refusal to continue when restoration itself fails.

**R1-F6** · P2 · evidence_gap · blocks readiness — The historical texture result overstates paused coverage
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:181`; acceptance: T15
- Basis: `protected_guarantee` — guarantee:untruthful_evidence,instruction:docs/VALIDATION-POLICY.md; origin: first_review (The first review checked whether the historical scenario's asserted conditions matched what its runner actually maintained.)
- Consequence: The recorded pass cannot distinguish a janitor that works while paused from one that only progresses after the forced unpause. The table overstates the established coverage.
- Evidence: TABLETOP-PERFORMANCE-HANDOFF.md line 181, VisualOwnershipProbe.cs lines 139–157 and DeedLifecycleProbes.cs lines 322–333. The same unpause behavior is present at the historical 961d30a96 source, and the subsequent visual-probe edits only add bone checks.
- Trigger: Run the paused iteration of RetiredTextures with the ordinary DeedLifecycleProbe pending-step loop.
- Expected: Describe the historical result as retirement initiated while paused, with sustained paused behavior unverified unless an immutable observation establishes otherwise.
- Actual: The historical table lists paused texture retirement as passed. RetiredTextures sets IsPaused before enqueueing textures, but the shared pending-step loop clears the pause before evaluating the completion predicate. The later release check also proceeds with the game running.
- Why it blocks / does not: The required handoff must preserve the actual scope of historical passes. A completed historical run does not establish a condition its observer did not enforce.
- Requested correction: Retain the historical run and its original verdict, qualify the paused-coverage claim, and ensure any future paused-retirement probe keeps the pause in force through the relevant checks or explicitly reports that it was lifted.
- Requested evidence: Supply the corrected table wording or an immutable observation proving retirement while the pause remained effective. A revised native observer can remain deferred until the authorized validation block.

**R1-F7** · P3 · question · non-blocking — Clarify the field-set assumption during nested passes
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/TentacleEncounter.cs:160`; acceptance: T9
- Basis: `follow_up` — nested-field-creation; origin: first_review (This is an extension of the scripted overlap case. No supported engine trigger for creating a new governing field during the nested damage callback was established.)
- Consequence: In this additional constructed sequence, the weaker field could also check the creature when control returns to the outer pass.
- Evidence: TentacleEncounter.cs lines 88–98, 129–144 and 157–169. The stronger-field fixture at BlackTentaclesPassTests.cs lines 301–311 creates both fields before the outer pass.
- Trigger: Move creation of the strong field in the existing overlap fixture into the first damage callback immediately before the nested pass.
- Expected: If new field creation is supported during nested damage, the current governing field should determine the remaining check.
- Actual: The overtaken pass rechecks positions only against its original live-field list. A stronger field first created inside the nested work would be absent from the outer list, even if the nested pass already checked and held the creature under that field.
- Why it blocks / does not: The requested departure reproduction and existing-field overlap cases pass. The additional field-creation interaction remains hypothetical.
- Requested correction: Consider documenting the field-set stability assumption or extending the overlap fixture to create the stronger field inside OnDamage before the nested Step.
- Requested evidence: A source contract excluding such creation or a focused scripted trace showing one governing check would settle this follow-up.

**R1-F8** · P3 · optional_polish · non-blocking — Make the baseline behavior consistent throughout the handoff
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:92`; acceptance: T7, T9
- Basis: `follow_up` — handoff-consistency; origin: first_review (The required distinctions are present in the detailed record. This concerns contradictory shorthand in its summary.)
- Consequence: Readers can leave the summary with the wrong understanding of the baseline behavior despite the more precise explanations elsewhere.
- Evidence: TABLETOP-PERFORMANCE-HANDOFF.md lines 90–94 and 126–129, together with the executed slot-chain and nested-reference fixtures.
- Trigger: Read the player-visible change summary alongside the later correction table.
- Expected: The summary should agree with the later reference comparison and finite-chain explanation.
- Actual: The player-visible summary first says the game would never return from any conversion chain exceeding 32 steps. The next bullet correctly distinguishes finite overlong chains from cycles. The preceding nested-pass wording also says v0.0.221 decides the same way while the later reference comparison identifies the inherited double check.
- Why it blocks / does not: The detailed handoff already distinguishes the behaviors and the underlying corrections are covered by focused tests.
- Requested correction: Consolidate the two Acadamae bullets and explicitly name the inherited nested double check.
- Requested evidence: A text review against the reference fixtures is sufficient.

#### Evidence assessment

- **Inspected:** Controller mission, developer report, transcript guidance, prior-findings ledger, changed-file inventory, feature diff, AGENTS.md, validation policy and agent-review workflow.; Black Tentacles command hooks, held-hand traversal, field selection, encounter ordering, nested pass reference and fixtures, movement and mounted adapters.; Acadamae conversion collection, ordered and memorized slot resolution, casting hooks, diagnostics and malformed-chain fixtures.; Console destination creation, navigation, row refresh, queued selection, confirmation and scroll-reader revalidation.; Pistol weapon identity, event correlation, shot payment, attack observation and the historical extract.; Wasp pose application, target renderer selection, contact verdict, attack observer, real-time completion, turn-based observation and camera captures.; Frame sampling, long-walk setup, movement, buff validation, legacy reader, historical timing records and harness ownership lifecycle.; Adjacent performance changes covering blueprint registration, Bodyguard, Brown-Fur, elemental rules, firearm classification and reloads, summon conversion and menus, mesh decoding, textures, pooled rim effects, gesture lifetime and compatibility wrappers.
- **Executed verification:** Confirmed detached HEAD, merge-base relationship, enrolled mission SHA-256 and the 215-file feature diff. The read-only git diff --check completed without errors.; Verified the controller receipt against the candidate and independently matched the gate log SHA-256 681b77a72f298ca34ff4b8018f0ba2f1e9fe331d6396dfa0ce05d6448ef75832.; The DATA focused gate ran scripts/Invoke-KmgGate.ps1 -Filter . on the unchanged candidate in 218.4 seconds. Production compilation passed with UMM 0.31.1.0 and Harmony12 1.2.0.1. Of 3,604 registered tests, 3,600 were selected, 3,599 passed, zero failed and one symbolic-link test was inapplicable.; Confirmed executed passes for the hand-use, nested departure, nested opportunities, nested failure, Acadamae slot-chain, console coverage and same-frame choice, sting verdict and identity, missed-frame and long-walk validity cases.; Recalculated all 48 published historical DATA windows. Frames above 50 ms changed from 5 to 2 walking, 0 to 3 standing and 7 to 5 fighting. The reported 43–44% hook reduction belongs to bt-fix-325.; Re-read the committed DATA pistol extract from bt-fix-326. The four per-hand counts are (1,1), (1,0), (0,1), (1,1), all six rounds were paid, and the fourth event sequence includes the sword roll.; Confirmed the handoff contains 27 case rows and that the changes after b65f6363a are confined to documentation and evidence.
- **Source inspection only:** The held-hand hooks now consult the current component and nested action graph while retaining the no-field exit.; The requested T9 departure sequence, legitimate re-entry, unknown membership, existing overlapping fields and later-round handling are represented in the production decision and executed domain fixtures.; The T7 resolver checks a distinct ready spell's conversion chain before chain-following getters and accepts a valid fallback.; Same-frame console choices now check the current device, destination, unrelated dialogs and refreshed reader before cancellation.; The stricter pistol and hand-edit native probes, the revised wasp observer, impact-time bone refresh and long-walk harness have no execution evidence on this candidate.
- **Required gaps:** A focused rejection check must distinguish an actual action debit from a free command or a cooldown that has already expired.; The console fixture must enforce next-update removal for a covered second view even when interface time is running.; The wasp observer needs an integrated unrelated-attack regression covering counting, captures and real-time completion.; The walk validator must reject an incomplete declared buff setup even when all six walkers share the same incomplete set.; Ownership-probe interruption needs a cleanup regression, and the historical paused-texture coverage must be qualified.
- **Limitations:** The snapshot is read-only. I performed no build, game launch, installation operation, network access or write. No native test was run by this reviewer on DATA or OLD LAPTOP.; The foreground developer transcript is withheld. The controller receipt independently establishes the focused gate. The separate unfiltered suite, harness compilation, loader safety, mounted-member and icon-catalog runs have no corresponding supplied execution receipts.; Private native logs, original pistol record, restoration receipts, installed engine assemblies and decompiled engine were unavailable for independent verification. The historical assessment uses the committed extracts and source available in the snapshot.; The owner has not authorized the additional DATA block. No candidate-native qualification, frozen package, matched long-walk comparison or human visual acceptance is established.

#### Summary

- **Delivered behavior:** The candidate removes stale held-hand answers, fixes the requested nested departure sequence, guards distinct Acadamae slot chains, and protects same-frame console selection before cancellation. Pistol assertions now demand exact per-hand payment. Sting gap measurements use attack identity, impact-time target eligibility is refreshed, incomplete timing intervals are rejected, and the old reader is labelled legacy. The historical timing and pistol records remain associated with their measured builds.
- **Scope reviewed:** Reviewed the full feature diff and the second-review changes against the enrolled mission. I checked for stale decisions hidden by helper tests, erroneous payment hidden by cooldown decay, premature observer completion, incorrect historical attribution and unnecessary demands for conditional native work. Adjacent paths included reload pricing and command construction, field and hold reconciliation, slot binding and diagnostics, console navigation and confirmation, nested weapon events, flight geometry and capture, timing setup and sampling, probe abandonment and restoration, plus the remaining performance-sensitive callers across the 27-case table.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the engine permits a newly created stronger field to participate during the nested damage sequence remains unestablished.; Actual native behavior on the corrected candidate remains unobserved. The mission expressly conditions that work on owner approval.
- **Remaining owner review:** Authorization and scheduling of the additional 30-minute DATA block, including ownership and nested cases, the held-rider/free-mount guard with Mounted Combat 0.3.6, cartridge switching and Spellstrike.; Separate approval for the six matched long walks on frozen bytes.; Human acceptance of gamepad and scaled menus, map spells, Favored Class behavior and outstanding summon, gesture, rim, coat and texture presentation checks.; Any later decision to merge, version or release the draft PR.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c1dc-c942-7651-bab1-05c8494361f6`, duration 793.7s, response sha256 `ee8cfca09f8aee3772ec537b6133a8c44421854b9aa3f122d7ecfe8566c9545a`, request `kmg-codex-tabletop-performance-20261229074158-0958-r01-d1ed9e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1332a1275ff2bb04c89a8716f6799fe9aa3b644d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the requested nested-departure and slot-chain corrections are supported by their tests. The console withdrawal requirement remains incomplete. The hand-edit, wasp and timing probes can still produce misleading results, and interrupted ownership probes can leave fixture state behind.\n\nContinuation for Claude\nAddress R1-F1 through R1-F6 before requesting another review. Restore next-update withdrawal for the second-dialog case, demonstrate rejection without payment using a genuinely priced command, and apply sting identity to the observer's counting and completion decisions. Make the long-walk verdict enforce its declared buff setup. Ensure interrupted ownership probes release everything they acquire, and narrow the historical paused-texture claim to what its observer established. Add focused regressions that would fail under the current implementations and provide the required controller gate receipt on the repaired candidate. Keep the historical results attached to their original builds. The additional DATA block and six matched walks remain conditional on owner approval. Keep the PR in draft and preserve the installation, saves, rollback evidence, laptop, other PRs, version and release boundaries.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed detached HEAD, merge-base relationship, enrolled mission SHA-256 and the 215-file feature diff. The read-only git diff --check completed without errors.",
      "Verified the controller receipt against the candidate and independently matched the gate log SHA-256 681b77a72f298ca34ff4b8018f0ba2f1e9fe331d6396dfa0ce05d6448ef75832.",
      "The DATA focused gate ran scripts/Invoke-KmgGate.ps1 -Filter . on the unchanged candidate in 218.4 seconds. Production compilation passed with UMM 0.31.1.0 and Harmony12 1.2.0.1. Of 3,604 registered tests, 3,600 were selected, 3,599 passed, zero failed and one symbolic-link test was inapplicable.",
      "Confirmed executed passes for the hand-use, nested departure, nested opportunities, nested failure, Acadamae slot-chain, console coverage and same-frame choice, sting verdict and identity, missed-frame and long-walk validity cases.",
      "Recalculated all 48 published historical DATA windows. Frames above 50 ms changed from 5 to 2 walking, 0 to 3 standing and 7 to 5 fighting. The reported 43\u201344% hook reduction belongs to bt-fix-325.",
      "Re-read the committed DATA pistol extract from bt-fix-326. The four per-hand counts are (1,1), (1,0), (0,1), (1,1), all six rounds were paid, and the fourth event sequence includes the sword roll.",
      "Confirmed the handoff contains 27 case rows and that the changes after b65f6363a are confined to documentation and evidence."
    ],
    "inspected": [
      "Controller mission, developer report, transcript guidance, prior-findings ledger, changed-file inventory, feature diff, AGENTS.md, validation policy and agent-review workflow.",
      "Black Tentacles command hooks, held-hand traversal, field selection, encounter ordering, nested pass reference and fixtures, movement and mounted adapters.",
      "Acadamae conversion collection, ordered and memorized slot resolution, casting hooks, diagnostics and malformed-chain fixtures.",
      "Console destination creation, navigation, row refresh, queued selection, confirmation and scroll-reader revalidation.",
      "Pistol weapon identity, event correlation, shot payment, attack observation and the historical extract.",
      "Wasp pose application, target renderer selection, contact verdict, attack observer, real-time completion, turn-based observation and camera captures.",
      "Frame sampling, long-walk setup, movement, buff validation, legacy reader, historical timing records and harness ownership lifecycle.",
      "Adjacent performance changes covering blueprint registration, Bodyguard, Brown-Fur, elemental rules, firearm classification and reloads, summon conversion and menus, mesh decoding, textures, pooled rim effects, gesture lifetime and compatibility wrappers."
    ],
    "limitations": [
      "The snapshot is read-only. I performed no build, game launch, installation operation, network access or write. No native test was run by this reviewer on DATA or OLD LAPTOP.",
      "The foreground developer transcript is withheld. The controller receipt independently establishes the focused gate. The separate unfiltered suite, harness compilation, loader safety, mounted-member and icon-catalog runs have no corresponding supplied execution receipts.",
      "Private native logs, original pistol record, restoration receipts, installed engine assemblies and decompiled engine were unavailable for independent verification. The historical assessment uses the committed extracts and source available in the snapshot.",
      "The owner has not authorized the additional DATA block. No candidate-native qualification, frozen package, matched long-walk comparison or human visual acceptance is established."
    ],
    "required_gaps": [
      "A focused rejection check must distinguish an actual action debit from a free command or a cooldown that has already expired.",
      "The console fixture must enforce next-update removal for a covered second view even when interface time is running.",
      "The wasp observer needs an integrated unrelated-attack regression covering counting, captures and real-time completion.",
      "The walk validator must reject an incomplete declared buff setup even when all six walkers share the same incomplete set.",
      "Ownership-probe interruption needs a cleanup regression, and the historical paused-texture coverage must be qualified."
    ],
    "source_inspection_only": [
      "The held-hand hooks now consult the current component and nested action graph while retaining the no-field exit.",
      "The requested T9 departure sequence, legitimate re-entry, unknown membership, existing overlapping fields and later-round handling are represented in the production decision and executed domain fixtures.",
      "The T7 resolver checks a distinct ready spell's conversion chain before chain-following getters and accepts a valid fallback.",
      "Same-frame console choices now check the current device, destination, unrelated dialogs and refreshed reader before cancellation.",
      "The stricter pistol and hand-edit native probes, the revised wasp observer, impact-time bone refresh and long-walk harness have no execution evidence on this candidate."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "T17"
      ],
      "actual": "After a recently completed search, Covers returns false for up to half a second when the primary view is clear and UiTimeScale is 1. The added test explicitly opens a second dialog, restores the clock and accepts delayed removal. The selection guard protects cancellation, but the rows remain registered and selectable during that interval.",
      "basis": {
        "consequence": "The original stale-row window remains possible under a covering second view. A controller user can continue navigating actions that should already have been withdrawn.",
        "evidence": "ConsoleDialogWatch.cs lines 16\u201321, TeleportationConfirmationSurface.cs lines 82\u201396 and WorldMapPointConsoleSpellActionRuntime.cs lines 263\u2013286 implement the throttle. ConsoleDialogWatchTests.cs lines 71\u201377 exercise this precise state and allow approximately 0.52 seconds.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review found an explicit exception to the required next-update behavior in the new implementation and its regression test.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires next-update withdrawal for covered or replaced views. The clock-based exception leaves a supported test case outside that requirement.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A bound covering dialog should withdraw the rows on the next update, independently of the interface clock. A queued choice must leave the destination and unrelated callbacks untouched.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/Teleportation/ConsoleDialogWatch.cs",
        "line": 19
      },
      "priority": "P2",
      "requested_correction": "Make coverage detection reliable on the next update for secondary views as well as the primary view. Retain the same-frame selection guard. If relying on an engine invariant, establish specifically why a bound second view cannot coexist with a running clock throughout the interval under test.",
      "requested_evidence": "Change the existing late-dialog fixture to require withdrawal after one Update. Retain the device-switch, replaced-model, same-frame selection, callback preservation and ordinary successful-choice checks.",
      "title": "A second gamepad dialog can still leave rows active for half a second",
      "trigger": "Settle the rows, open a second gamepad dialog immediately after a full search, and restore UiTimeScale to 1 before the next row update."
    },
    {
      "acceptance_ids": [
        "X2"
      ],
      "actual": "The probe clones ReloadTestMusketAbility, whose configured action is Free. The dynamic reload price requires reference identity with the original blueprint, so it does not price this clone. The rejection branch then waits for both cooldowns to reach zero before asserting that both are zero. The domain Order fixture increments its own Paid counter only after its own refusal checks.",
      "basis": {
        "consequence": "The test can pass despite an erroneous action debit that expires before sampling. It also cannot establish that the deliberately queued command really had a payable action cost.",
        "evidence": "BlackTentaclesHandEditsProbe.cs lines 70\u201374, 110\u2013128 and 145\u2013148. ReloadTestMusketAbilityBlueprints.cs line 114 configures Free. ReloadAbilityPresentationPatches.cs lines 35\u201337 and 159\u2013195 require the original blueprint. HeldHandsTests.cs lines 28\u201343 simulate payment independently of the command hooks.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Tracing the new probe through its pricing and payment callers exposed a misleading positive result despite the passing domain test.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "No cost on rejection through actual decision paths is an explicit X2 acceptance condition. The current assertion cannot discriminate that behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Exercise a command with a demonstrable price and independently observe that rejection adds no action charge, consumes no relevant ammunition and performs no action.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs",
        "line": 122
      },
      "priority": "P1",
      "requested_correction": "Use a genuinely priced command for each editing direction, establish its price with a successful control, and measure the debit at the relevant command boundary before cooldown decay can hide it. Keep the same-array, same-frame availability and reason checks for loading and nested strikes.",
      "requested_evidence": "Provide a focused check demonstrating that an injected debit fails the observer and an unchanged balance passes. Show the successful control's effective command price and the rejection observations. Compile the corrected probe and retain its native execution as deferred until the approved DATA block.",
      "title": "The hand-edit probe cannot establish that rejection costs no action",
      "trigger": "Run either becomes-impossible case with the cloned ability and allow an erroneous cooldown to expire during the probe's existing wait."
    },
    {
      "acceptance_ids": [
        "T13"
      ],
      "actual": "ObserveSummonAttack increments _flightTargetAttacksByUnit and enters impact geometry for any weapon against the hostile. Only the inner contact verdict filters for a sting. The real-time wait finishes at two unfiltered attacks, and the first two geometry callbacks can consume the wasp camera captures.",
      "basis": {
        "consequence": "One unrelated attack and one real sting can terminate observation before the second sting arrives, creating a misleading failure. An unrelated attack can also be recorded as a wasp impact and displace the requested capture.",
        "evidence": "SummonSameTurnActivationScenario.cs lines 1622\u20131633, 1880\u20131918, 2050\u20132058 and 2613\u20132644. StrikeCourseTests.cs lines 116\u2013124 feed the contact verdict directly, bypassing the counter, completion and capture paths.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review traced the corrected identity comparison through the surrounding observer and its termination conditions.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission specifically requires unrelated attacks to be distinguished by the wasp observer. Filtering the final measurement alone leaves the observation window and evidence selection incorrect.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "For the wasp scenario, only matching sting attacks against the intended target count toward the required two attacks, consume sting captures and satisfy the wait. Missing or mismatched poses must remain failed entries for their own stings.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/SummonSameTurnActivationScenario.cs",
        "line": 1883
      },
      "priority": "P2",
      "requested_correction": "Apply the sting admission rule to the wasp-specific count, geometry, capture and completion paths. Preserve general summon attack diagnostics and the existing behavior for other flight creatures.",
      "requested_evidence": "Exercise an unrelated weapon before and between two genuine stings through the observer decision used to count and finish. Confirm the wait continues until two stings, only those stings own captures, and a missing first pose or nested identity mismatch still fails.",
      "title": "Unrelated attacks still advance the wasp scenario and consume impact captures",
      "trigger": "A summoned wasp resolves an unrelated weapon attack against the scenario hostile before its second sting, including an attack nested inside the first sting."
    },
    {
      "acceptance_ids": [
        "Timing"
      ],
      "actual": "The harness defines eight named buffs, discovers whichever of them are available, accepts as few as five, and passes that discovered subset to LongWalkRules as the planned set. All six walkers can therefore miss the same expected buff while row.valid remains true.",
      "basis": {
        "consequence": "A walk can qualify under a different buff workload from the declared matched scene, undermining comparisons between packages.",
        "evidence": "WorkCostProbe.cs lines 290\u2013305 and 362\u2013365, sessions/long-walk.json line 3 and FrameRecordTests.cs lines 78\u201382. The domain test retains the original expected set when a buff is absent. The harness constructs its expected set after discovery.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review compared the passing validity test with the production caller and the declared session recipe.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The new validator must establish the matched active-buff workload. It currently permits a missing common buff to disappear from both the observation and its expected value.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The declared permanent buff set must be independently established and present on all six walkers at both observations. Failure to resolve any required identity must invalidate the recorded walk.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/WorkCostProbe.cs",
        "line": 362
      },
      "priority": "P2",
      "requested_correction": "Keep the planned identities independent of successful discovery and incorporate missing planned buffs into the recorded validity verdict. Ensure the published recipe and the enforced fixed workload agree.",
      "requested_evidence": "Add a focused setup-to-verdict case in which one planned blueprint is unavailable to all six walkers. It must produce valid=false even with complete frame coverage and adequate movement. Retain the complete-set, individual mismatch, skipped-frame and stationary-walker controls.",
      "title": "A long walk can qualify with an incomplete planned buff set",
      "trigger": "Resolve seven of the eight declared buffs, apply all seven successfully to all six walkers, and otherwise satisfy the frame and movement requirements."
    },
    {
      "acceptance_ids": [
        "X2",
        "T9",
        "Pistols"
      ],
      "actual": "The new ownership scenarios keep restoration work in iterator finally or using blocks across yields. DeedLifecycleProbe.Release does not dispose the suspended routine. The firearm probe's silenced brains and nested subscriber, the nested tentacle subscriber and the hand-edit ammunition scope are consequently outside guaranteed cleanup when the runner abandons a suspended step.",
      "basis": {
        "consequence": "A failed probe can report restored isolation and allow the next ownership step to run with altered shared inventory, disabled brains or live event handlers. This compromises the disposable fixture and subsequent observations.",
        "evidence": "FirearmIdentityProbe.cs lines 118\u2013173, BlackTentaclesDefenceProbe.cs lines 325\u2013327 and BlackTentaclesHandEditsProbe.cs lines 50\u201386 acquire state across yields. DeedLifecycleProbes.cs lines 320\u2013335 and 610\u2013671 can terminate without unwinding the routine. HarnessRunner.cs lines 191\u2013221 and 292\u2013314 use the resulting cleanup report to decide continuation. ownership-checks.json enables continueOnFailure.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "Failure-path inspection found a concrete mismatch between the new probes' resource ownership and the existing runner's abandonment contract.",
        "reference": "guarantee:unsafe_restoration,instruction:AGENTS.md",
        "related_to": []
      },
      "blocking_rationale": "The runner explicitly guarantees isolation before another step starts. The newly added probes can bypass that guarantee on interruption. This finding concerns in-process fixture isolation and makes no claim of observed damage to player saves.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every acquired resource must be released on normal completion, predicate failure, outer timeout and abandonment. Cleanup failures must prevent continuation.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesHandEditsProbe.cs",
        "line": 50
      },
      "priority": "P1",
      "requested_correction": "Make the new probe resources part of the runner's guaranteed cleanup, either through the existing owned-resource mechanism or reliable iterator disposal with separately reported cleanup failures. Cover the other new ownership probes that use the same pattern.",
      "requested_evidence": "Add an offline lifecycle regression that terminates a suspended probe after acquiring inventory, brain and subscription state. Verify restoration, exactly-once release and refusal to continue when restoration itself fails.",
      "title": "Interrupted ownership probes can leave shared fixture state behind",
      "trigger": "The outer step times out while a probe is suspended, or a pending predicate throws before the next MoveNext call."
    },
    {
      "acceptance_ids": [
        "T15"
      ],
      "actual": "The historical table lists paused texture retirement as passed. RetiredTextures sets IsPaused before enqueueing textures, but the shared pending-step loop clears the pause before evaluating the completion predicate. The later release check also proceeds with the game running.",
      "basis": {
        "consequence": "The recorded pass cannot distinguish a janitor that works while paused from one that only progresses after the forced unpause. The table overstates the established coverage.",
        "evidence": "TABLETOP-PERFORMANCE-HANDOFF.md line 181, VisualOwnershipProbe.cs lines 139\u2013157 and DeedLifecycleProbes.cs lines 322\u2013333. The same unpause behavior is present at the historical 961d30a96 source, and the subsequent visual-probe edits only add bone checks.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The first review checked whether the historical scenario's asserted conditions matched what its runner actually maintained.",
        "reference": "guarantee:untruthful_evidence,instruction:docs/VALIDATION-POLICY.md",
        "related_to": []
      },
      "blocking_rationale": "The required handoff must preserve the actual scope of historical passes. A completed historical run does not establish a condition its observer did not enforce.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Describe the historical result as retirement initiated while paused, with sustained paused behavior unverified unless an immutable observation establishes otherwise.",
      "id": "R1-F6",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 181
      },
      "priority": "P2",
      "requested_correction": "Retain the historical run and its original verdict, qualify the paused-coverage claim, and ensure any future paused-retirement probe keeps the pause in force through the relevant checks or explicitly reports that it was lifted.",
      "requested_evidence": "Supply the corrected table wording or an immutable observation proving retirement while the pause remained effective. A revised native observer can remain deferred until the authorized validation block.",
      "title": "The historical texture result overstates paused coverage",
      "trigger": "Run the paused iteration of RetiredTextures with the ordinary DeedLifecycleProbe pending-step loop."
    },
    {
      "acceptance_ids": [
        "T9"
      ],
      "actual": "The overtaken pass rechecks positions only against its original live-field list. A stronger field first created inside the nested work would be absent from the outer list, even if the nested pass already checked and held the creature under that field.",
      "basis": {
        "consequence": "In this additional constructed sequence, the weaker field could also check the creature when control returns to the outer pass.",
        "evidence": "TentacleEncounter.cs lines 88\u201398, 129\u2013144 and 157\u2013169. The stronger-field fixture at BlackTentaclesPassTests.cs lines 301\u2013311 creates both fields before the outer pass.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "This is an extension of the scripted overlap case. No supported engine trigger for creating a new governing field during the nested damage callback was established.",
        "reference": "nested-field-creation",
        "related_to": []
      },
      "blocking_rationale": "The requested departure reproduction and existing-field overlap cases pass. The additional field-creation interaction remains hypothetical.",
      "blocks_readiness": false,
      "category": "question",
      "expected": "If new field creation is supported during nested damage, the current governing field should determine the remaining check.",
      "id": "R1-F7",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/TentacleEncounter.cs",
        "line": 160
      },
      "priority": "P3",
      "requested_correction": "Consider documenting the field-set stability assumption or extending the overlap fixture to create the stronger field inside OnDamage before the nested Step.",
      "requested_evidence": "A source contract excluding such creation or a focused scripted trace showing one governing check would settle this follow-up.",
      "title": "Clarify the field-set assumption during nested passes",
      "trigger": "Move creation of the strong field in the existing overlap fixture into the first damage callback immediately before the nested pass."
    },
    {
      "acceptance_ids": [
        "T7",
        "T9"
      ],
      "actual": "The player-visible summary first says the game would never return from any conversion chain exceeding 32 steps. The next bullet correctly distinguishes finite overlong chains from cycles. The preceding nested-pass wording also says v0.0.221 decides the same way while the later reference comparison identifies the inherited double check.",
      "basis": {
        "consequence": "Readers can leave the summary with the wrong understanding of the baseline behavior despite the more precise explanations elsewhere.",
        "evidence": "TABLETOP-PERFORMANCE-HANDOFF.md lines 90\u201394 and 126\u2013129, together with the executed slot-chain and nested-reference fixtures.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The required distinctions are present in the detailed record. This concerns contradictory shorthand in its summary.",
        "reference": "handoff-consistency",
        "related_to": []
      },
      "blocking_rationale": "The detailed handoff already distinguishes the behaviors and the underlying corrections are covered by focused tests.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The summary should agree with the later reference comparison and finite-chain explanation.",
      "id": "R1-F8",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 92
      },
      "priority": "P3",
      "requested_correction": "Consolidate the two Acadamae bullets and explicitly name the inherited nested double check.",
      "requested_evidence": "A text review against the reference fixtures is sufficient.",
      "title": "Make the baseline behavior consistent throughout the handoff",
      "trigger": "Read the player-visible change summary alongside the later correction table."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-performance-20261229074158-0958-r01-d1ed9e",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate removes stale held-hand answers, fixes the requested nested departure sequence, guards distinct Acadamae slot chains, and protects same-frame console selection before cancellation. Pistol assertions now demand exact per-hand payment. Sting gap measurements use attack identity, impact-time target eligibility is refreshed, incomplete timing intervals are rejected, and the old reader is labelled legacy. The historical timing and pistol records remain associated with their measured builds.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Authorization and scheduling of the additional 30-minute DATA block, including ownership and nested cases, the held-rider/free-mount guard with Mounted Combat 0.3.6, cartridge switching and Spellstrike.",
      "Separate approval for the six matched long walks on frozen bytes.",
      "Human acceptance of gamepad and scaled menus, map spells, Favored Class behavior and outstanding summon, gesture, rim, coat and texture presentation checks.",
      "Any later decision to merge, version or release the draft PR."
    ],
    "scope_reviewed": "Reviewed the full feature diff and the second-review changes against the enrolled mission. I checked for stale decisions hidden by helper tests, erroneous payment hidden by cooldown decay, premature observer completion, incorrect historical attribution and unnecessary demands for conditional native work. Adjacent paths included reload pricing and command construction, field and hold reconciliation, slot binding and diagnostics, console navigation and confirmation, nested weapon events, flight geometry and capture, timing setup and sampling, probe abandonment and restoration, plus the remaining performance-sensitive callers across the 27-case table.",
    "unresolved_questions": [
      "Whether the engine permits a newly created stronger field to participate during the nested damage sequence remains unestablished.",
      "Actual native behavior on the corrected candidate remains unobserved. The mission expressly conditions that work on owner approval."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
