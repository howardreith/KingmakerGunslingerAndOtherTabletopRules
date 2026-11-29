<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r05-review part=1/1 sha256=d0827d9d09c70ab196fd503cfc1c0b7cd94bd5ad94fe4eedbbcead65ebaf77ff -->
### Codex GPT-6.2 Astra — review — round 5 — candidate `af726b011c`

**Decision:** `changes_required` — The native cleric cast, resource debit and transaction restoration are demonstrated. Six prior findings are verified fixed. R2-F1 still lacks the requested observation of interruption with unit destruction pending. The correction also leaves two ways for the optional paladin route to violate its contract and two cleanup defects in the new probes.

## Continuation for Claude

Complete validation of the optional paladin child inside its registration boundary, before it can enter the shared set. Check its DC progression against the ordinary paladin source. Exercise the completed registration path with isolated donors so the same result shows both the rejected route and the surviving core identities.

Keep the immediate recording of child outcomes. In the existing recording probe, measure pending destruction at interruption and stop the outer case loop on any unexpected cleanup failure. Track the temporary Unity components created by the registration checks through release. Use the focused gate and the affected guarded vanilla and CotW scenarios, retaining original verdicts and restoration receipts. The four-source scope, final-checkpoint acceptance work, existing controller limits and owner decision on historical cleanup continue to apply.

#### Findings

**R5-F1** · P1 · defect · blocks readiness — Validation after optional registration can still roll back the core identities
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:208`; acceptance: TU-03, TU-27, TU-30, TU-34
- Trigger: The extra paladin donor passes planning and construction, but its constructed child fails the shared ability validator.
- Expected: A malformed optional child is rejected locally while the core feat, buff and source actions complete registration.
- Actual: BuildPaladinExtra attaches the child and returns present before Register calls Validate on the whole set. An extra donor with a second AbilitySpawnFx passes ExtraRouteDrift. CreateAbility gives both copies the same _Fx name. The distinct-name check then throws outside the optional boundary, reaching the module's registry.RollbackAll.
- Why it blocks / does not: An optional presentation component can still make the learned feat, active flight buff and all four core source actions unresolvable.
- Requested correction: Validate the constructed optional ability before committing it to the registry and shared set. Keep validation failures on that route inside its reduced-compatibility boundary.
- Requested evidence: Use an isolated extra donor with two copied FX components and otherwise healthy contracts. Run through final registration and show the optional outcome together with the resolvable core feat, flight buff and eight direct/menu actions.

**R5-F2** · P2 · defect · blocks readiness — The strict extra-route calculator check accepts a loss of prestige progression
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:577`; acceptance: TU-03, TU-21, TU-32
- Trigger: The ordinary CotW paladin donor retains its progression while the extra donor loses its calculator or acquires a single-class calculator.
- Expected: Both payment choices preserve the verified paladin channel progression, or the incompatible optional route is reported unavailable.
- Actual: PlanDcCalculator returns native for zero calculators or a single ContextCalculateAbilityParamsBasedOnClass before checking allowFallback. Final validation accepts the generated single-class calculator. The extra route can therefore report present while using paladin levels alone. For paladin 8 / Holy Vindicator 2 with Charisma +3, the two choices would give DC 17 and DC 18.
- Why it blocks / does not: Changing only the payment pool can silently change the save DC for the same supported paladin channel.
- Requested correction: Check the optional route against the ordinary paladin source's validated progression. Preserve vanilla single-class behavior and report any incompatible extra-route calculator explicitly.
- Requested evidence: Keep the ordinary donor's three-class progression and give the isolated extra donor a missing or incompatible single-class calculator. Show identical qualifying classes on both payment routes or an explicit DC-related refusal of the extra route.

**R2-F1** · P2 · evidence_gap · blocks readiness — The recording probe can report deferred destruction from an unconditional yield
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:614`; acceptance: TU-36
- Trigger: The recording probe interrupts the driver after a normally completed abandon child has already waited for its spawned unit to disappear.
- Expected: The requested trace establishes that a child slot has closed with a cleanup failure while at least one owned unit is still awaiting destruction.
- Actual: Both recording cases let the abandon child complete. That child already waits for its spawned unit to be destroyed. After 145423Z missed the interruption, 51aa86771 added an unconditional one-frame yield and set awaitingDestruction before testing for a remaining unit. The true interruption flag in 150437Z establishes a post-outcome interruption, but supplies no pending-unit count at that point.
- Why it blocks / does not: The observer can pass the specific deferred-destruction assertion with every unit already destroyed.
- Requested correction: Retain the immediate outcome merge. Drive the interruption from an abandon child released while destruction is pending and record the actual pending count when its driver is interrupted.
- Requested evidence: One trace showing a positive pending count at interruption, the distinct failure in the outer outcome, isolationRestored=false, next-probe refusal and eventual removal of the owned unit.

**R5-F3** · P2 · defect · blocks readiness — The new outer recording probe continues after an unexpected cleanup failure
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:725`; acceptance: TU-36
- Trigger: The first of the two recording cases returns both the expected injected marker and an independent cleanup failure.
- Expected: The outer recording probe consumes only its deliberate marker and stops before starting another case after any genuine cleanup failure.
- Actual: AbandonInterruptRecording retains unexpected failures for its eventual Release, but the failed OnlyInjected check only appends to problems. The loop then creates a fresh ProbeSlot for the second case. The first slot's refusal cannot prevent that new slot from running in the same process.
- Why it blocks / does not: The second case can mutate the fixture after the first case has already reported that isolation failed.
- Requested correction: Apply the stop decision to the outer case loop as soon as it records an unexpected failure. Carry observed restoration failures into the isolation verdict before any further case starts.
- Requested evidence: Give the first outer case its expected marker plus a separate cleanup failure. Show that exactly one outer case starts, the separate failure survives release and the enclosing slot refuses reuse.

**R5-F4** · P2 · defect · blocks readiness — Temporary registration components escape the fixture's cleanup list
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:815`; acceptance: TU-36
- Trigger: The registration probe builds its healthy isolated extra child, or configuration of a temporary progression copy throws.
- Expected: Every private component created for a registration check has a cleanup owner from allocation through release.
- Actual: The isolated register delegate records only the returned ability. Its calculator, resource logic, burst, effect, copied FX and checks are separately allocated Unity ScriptableObjects. ReleaseIsolatedFixture destroys only listed objects. There is also an allocation gap in CopyProgression if SetField throws before the clone is returned to the caller's finally block.
- Why it blocks / does not: The registration checks can report restored isolation without releasing the temporary Unity objects they created.
- Requested correction: Track and destroy the isolated child's private components on release. Destroy a newly instantiated progression copy if its configuration fails before ownership transfers. Preserve shared donor components.
- Requested evidence: Retain references across fixture release and verify that the private components are destroyed and the donor components remain live. Verify cleanup of the temporary copy on a configuration failure.

#### Prior finding assessments

- **R2-F1** — `fix_rejected` — The driver now records the child outcome before yielding. In 150437Z the distinct failure reached the outer slot, and normal continuation stopped after one inner case. The requested interruption with destruction actually pending remains unobserved because the new flag also becomes true after destruction has finished.
- **R3-F2** — `fix_verified` — Both standalone extracts match the combined records. They preserve profile-specific immunity masks and bypass facts, the wizard donor's failed-save FrightenedUndead application for one minute, zero conditional DC adjustments, resistance values and CotW bonuses of +2, +1 and +3. The record distinguishes UndeadType from CotW's negative-energy-affinity predicate.
- **R4-F1** — `fix_verified` — The reported two-calculator exception is contained before registration. In 150715Z the isolated extra donor produced an explicit drift result, built zero children and attached none. The healthy registration resolved the feat, buff and eight core actions. R5-F1 concerns a different failure after a child has been built.
- **R4-F2** — `fix_verified` — The five disputed GUIDs now carry provisional owner-review decisions in the policy, fixture and record. The focused test covers the beast and a spellcasting priest. SkeletonSummoned retains its separate identification through the installed Animate Dead spawn references.
- **R4-F3** — `fix_verified` — The localized action now halves the total qualifying levels before adding the source statistic. This gives the recorded DC 16 for cleric 5 / Holy Vindicator 2 and DC 15 for cleric 5 / fighter 2 with Charisma +3. The localization keys are preserved.
- **R4-F4** — `fix_verified` — Distinct initial-save unit IDs confirm two extra-channel recipients and three Lay on Hands recipients in 141137Z, then one and two in 150715Z. Each cast debited only its selected pool once. TU-08 correctly limits individual effect checks to each newly spawned skeleton.
- **R4-F5** — `fix_verified` — The tree comparison confirms that 39012ab43, e06386e19 and 4683099d7 introduced the dump-bearing blobs and 29d08f7d1 inherited the first three unchanged. The plan now includes all four trees and reserves execution for an owner decision.

#### Evidence assessment

- **Inspected:** Controller mission, OWNER AMENDMENT 1, checkpoint report, prior ledger, gate artifacts, applicable repository instructions and mission appendices.; The 76-file feature diff and the correction since 445293bbc, including Turn registration, publication, classification, localized text, icon bindings, probes, session definitions and directly affected tests.; The implementation record, evidence extractor, standalone vanilla and CotW contracts, installed identity references and retained native runs, including failed attempts.
- **Executed verification:** The controller receipt and matching log hash confirm production compilation and 12 of 12 turn-undead tests passing at af726b011 in 2.9 seconds.; The retained vanilla run 20261128T150437Z records one successful cleric activation, pool 6 to 5 and three initial DC 15 Will saves. The skeleton moved from 2.29 to 18.00 metres during the 13-second sample and had zero repeat saves through expiry at 61.90 seconds. The zombie lord recovered on a successful repeat save.; The retained CotW run 20261128T150715Z records five menu children, cleric DC 16 with Holy Vindicator versus 15 with fighter, separate paladin pool debits, and rejection of the isolated two-calculator extra donor.; Both runs identify producer 51aa86771626cbab8a63382d612688875b398d49, package b2044d41e141680d73b5d50f5b43063b7ff92a10ba020ba0b5f4658c0abe76dd, loaded DLL 6218cc57be97be3e1f168bf7e1166c295c7d1d971cb6f394638e824db3c46e4c and harness d875c1b05b7ddb408f1e434a57226547b41b4b157e5c736a17cf1012b410997b. Git shows only record, extractor and evidence changes between that producer and H.; Transactions 4bc922b90b5b46e29dc03b51f37d19cd and 271e43c4386844efa4ba8d6c816815e7 record successful completion, matching registry restoration hashes and verified owner integrity.; Read-only comparisons matched both standalone contracts to their combined run records, reconciled the paladin recipient counts, verified the icon master and export hashes, and confirmed all four dump-bearing commit trees.
- **Source inspection only:** The late optional-child rollback, silently reduced extra-route DC, outer-loop continuation and temporary-component ownership findings follow from the candidate's control flow. The retained runs exercised healthy inputs and the specified two-calculator fault.; The descriptor-free native Frightened adaptation, source-specific calculators and saved component identities are present in source. Full immunity interactions, persistence and rendered presentation remain final-checkpoint work.
- **Required gaps:** Observe the closed-slot interruption with an owned unit measurably pending destruction.; Contain validation of the fully built optional child and verify consistent DC progression across the paladin payment choices.; Show that an unexpected cleanup failure stops the outer recording probe before another case starts, and that temporary registration components are released.
- **Limitations:** The controller withheld the mixed foreground transcript. Native execution is assessed from the hash-linked machine-generated projections. This read-only review did not rerun the game or inspect the raw lab files.; The registration probe combines isolated builder calls with observations of an already healthy live registration. It does not exercise final shared validation on a set containing a malformed optional child.; The fixture granted the feat directly. The observed blueprint icon bindings, localized strings and calculator-less preview do not establish rendered UI or normal level-up behavior.

#### Summary

- **Delivered behavior:** The candidate demonstrates a real cleric Turn Undead cast with the intended expenditure, initial Will saves, native flight, intelligent recovery and mindless expiry. The installed CotW profile demonstrates prestige progression and both ordinary paladin payment choices. The feature uses distinct supplied feat and execution icons.
- **Scope reviewed:** Intermediate native-contract-and-first-turn checkpoint for Turn Undead under OWNER AMENDMENT 1, covering the four supported native channel sources and the CotW extra payment choice within ordinary paladin.
- **Pending later-phase work:** Normal feat acquisition, eligibility and source loss, Hospitaler and Empyreal gameplay, independent multiclass pools, depletion and empty-area behavior.; The installed undead census, native modifier and resistance outcomes, separate protections, overlap, turn-based execution and mid-effect save/load.; Module and respec persistence, pinned actions, existing channel consumers, rendered submenu and tooltip behavior, both icon consumers and final handoff.
- **Unresolved questions:** Seven units retain provisional mindless defaults. They are the Bloody Bones Beast, four dread zombie cyclops priests, Skeleton Mage and Lonely Warrior.
- **Remaining owner review:** Decide any genuinely unresolved creature classifications after the installed evidence is exhausted.; Decide whether to authorize the proposed historical cleanup of the dump-bearing commits.; Judge the two icons in the rendered game UI and make the eventual merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9`.

Codex CLI `0.170.0`, thread `01a222b6-ff3d-7510-a716-1d93cb25cc0a`, duration 884.4s, response sha256 `def736a895a1f52e8667fecfa3cadbbfab7c1dfc3f6f9fd8fae170b97ff7e550`, request `kmg-codex-turn-undead-20261127192607-f909-r05-9d20fe`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "af726b011cbb8c2cb967edaf5d3427c9577fce13",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native cleric cast, resource debit and transaction restoration are demonstrated. Six prior findings are verified fixed. R2-F1 still lacks the requested observation of interruption with unit destruction pending. The correction also leaves two ways for the optional paladin route to violate its contract and two cleanup defects in the new probes.\n\n## Continuation for Claude\n\nComplete validation of the optional paladin child inside its registration boundary, before it can enter the shared set. Check its DC progression against the ordinary paladin source. Exercise the completed registration path with isolated donors so the same result shows both the rejected route and the surviving core identities.\n\nKeep the immediate recording of child outcomes. In the existing recording probe, measure pending destruction at interruption and stop the outer case loop on any unexpected cleanup failure. Track the temporary Unity components created by the registration checks through release. Use the focused gate and the affected guarded vanilla and CotW scenarios, retaining original verdicts and restoration receipts. The four-source scope, final-checkpoint acceptance work, existing controller limits and owner decision on historical cleanup continue to apply.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log hash confirm production compilation and 12 of 12 turn-undead tests passing at af726b011 in 2.9 seconds.",
      "The retained vanilla run 20261128T150437Z records one successful cleric activation, pool 6 to 5 and three initial DC 15 Will saves. The skeleton moved from 2.29 to 18.00 metres during the 13-second sample and had zero repeat saves through expiry at 61.90 seconds. The zombie lord recovered on a successful repeat save.",
      "The retained CotW run 20261128T150715Z records five menu children, cleric DC 16 with Holy Vindicator versus 15 with fighter, separate paladin pool debits, and rejection of the isolated two-calculator extra donor.",
      "Both runs identify producer 51aa86771626cbab8a63382d612688875b398d49, package b2044d41e141680d73b5d50f5b43063b7ff92a10ba020ba0b5f4658c0abe76dd, loaded DLL 6218cc57be97be3e1f168bf7e1166c295c7d1d971cb6f394638e824db3c46e4c and harness d875c1b05b7ddb408f1e434a57226547b41b4b157e5c736a17cf1012b410997b. Git shows only record, extractor and evidence changes between that producer and H.",
      "Transactions 4bc922b90b5b46e29dc03b51f37d19cd and 271e43c4386844efa4ba8d6c816815e7 record successful completion, matching registry restoration hashes and verified owner integrity.",
      "Read-only comparisons matched both standalone contracts to their combined run records, reconciled the paladin recipient counts, verified the icon master and export hashes, and confirmed all four dump-bearing commit trees."
    ],
    "inspected": [
      "Controller mission, OWNER AMENDMENT 1, checkpoint report, prior ledger, gate artifacts, applicable repository instructions and mission appendices.",
      "The 76-file feature diff and the correction since 445293bbc, including Turn registration, publication, classification, localized text, icon bindings, probes, session definitions and directly affected tests.",
      "The implementation record, evidence extractor, standalone vanilla and CotW contracts, installed identity references and retained native runs, including failed attempts."
    ],
    "limitations": [
      "The controller withheld the mixed foreground transcript. Native execution is assessed from the hash-linked machine-generated projections. This read-only review did not rerun the game or inspect the raw lab files.",
      "The registration probe combines isolated builder calls with observations of an already healthy live registration. It does not exercise final shared validation on a set containing a malformed optional child.",
      "The fixture granted the feat directly. The observed blueprint icon bindings, localized strings and calculator-less preview do not establish rendered UI or normal level-up behavior."
    ],
    "required_gaps": [
      "Observe the closed-slot interruption with an owned unit measurably pending destruction.",
      "Contain validation of the fully built optional child and verify consistent DC progression across the paladin payment choices.",
      "Show that an unexpected cleanup failure stops the outer recording probe before another case starts, and that temporary registration components are released."
    ],
    "source_inspection_only": [
      "The late optional-child rollback, silently reduced extra-route DC, outer-loop continuation and temporary-component ownership findings follow from the candidate's control flow. The retained runs exercised healthy inputs and the specified two-calculator fault.",
      "The descriptor-free native Frightened adaptation, source-specific calculators and saved component identities are present in source. Full immunity interactions, persistence and rendered presentation remain final-checkpoint work."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-03",
        "TU-27",
        "TU-30",
        "TU-34"
      ],
      "actual": "BuildPaladinExtra attaches the child and returns present before Register calls Validate on the whole set. An extra donor with a second AbilitySpawnFx passes ExtraRouteDrift. CreateAbility gives both copies the same _Fx name. The distinct-name check then throws outside the optional boundary, reaching the module's registry.RollbackAll.",
      "blocking_rationale": "An optional presentation component can still make the learned feat, active flight buff and all four core source actions unresolvable.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A malformed optional child is rejected locally while the core feat, buff and source actions complete registration.",
      "id": "R5-F1",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 208
      },
      "priority": "P1",
      "requested_correction": "Validate the constructed optional ability before committing it to the registry and shared set. Keep validation failures on that route inside its reduced-compatibility boundary.",
      "requested_evidence": "Use an isolated extra donor with two copied FX components and otherwise healthy contracts. Run through final registration and show the optional outcome together with the resolvable core feat, flight buff and eight direct/menu actions.",
      "title": "Validation after optional registration can still roll back the core identities",
      "trigger": "The extra paladin donor passes planning and construction, but its constructed child fails the shared ability validator."
    },
    {
      "acceptance_ids": [
        "TU-03",
        "TU-21",
        "TU-32"
      ],
      "actual": "PlanDcCalculator returns native for zero calculators or a single ContextCalculateAbilityParamsBasedOnClass before checking allowFallback. Final validation accepts the generated single-class calculator. The extra route can therefore report present while using paladin levels alone. For paladin 8 / Holy Vindicator 2 with Charisma +3, the two choices would give DC 17 and DC 18.",
      "blocking_rationale": "Changing only the payment pool can silently change the save DC for the same supported paladin channel.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Both payment choices preserve the verified paladin channel progression, or the incompatible optional route is reported unavailable.",
      "id": "R5-F2",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 577
      },
      "priority": "P2",
      "requested_correction": "Check the optional route against the ordinary paladin source's validated progression. Preserve vanilla single-class behavior and report any incompatible extra-route calculator explicitly.",
      "requested_evidence": "Keep the ordinary donor's three-class progression and give the isolated extra donor a missing or incompatible single-class calculator. Show identical qualifying classes on both payment routes or an explicit DC-related refusal of the extra route.",
      "title": "The strict extra-route calculator check accepts a loss of prestige progression",
      "trigger": "The ordinary CotW paladin donor retains its progression while the extra donor loses its calculator or acquires a single-class calculator."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "Both recording cases let the abandon child complete. That child already waits for its spawned unit to be destroyed. After 145423Z missed the interruption, 51aa86771 added an unconditional one-frame yield and set awaitingDestruction before testing for a remaining unit. The true interruption flag in 150437Z establishes a post-outcome interruption, but supplies no pending-unit count at that point.",
      "blocking_rationale": "The observer can pass the specific deferred-destruction assertion with every unit already destroyed.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The requested trace establishes that a child slot has closed with a cleanup failure while at least one owned unit is still awaiting destruction.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 614
      },
      "priority": "P2",
      "requested_correction": "Retain the immediate outcome merge. Drive the interruption from an abandon child released while destruction is pending and record the actual pending count when its driver is interrupted.",
      "requested_evidence": "One trace showing a positive pending count at interruption, the distinct failure in the outer outcome, isolationRestored=false, next-probe refusal and eventual removal of the owned unit.",
      "title": "The recording probe can report deferred destruction from an unconditional yield",
      "trigger": "The recording probe interrupts the driver after a normally completed abandon child has already waited for its spawned unit to disappear."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "AbandonInterruptRecording retains unexpected failures for its eventual Release, but the failed OnlyInjected check only appends to problems. The loop then creates a fresh ProbeSlot for the second case. The first slot's refusal cannot prevent that new slot from running in the same process.",
      "blocking_rationale": "The second case can mutate the fixture after the first case has already reported that isolation failed.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The outer recording probe consumes only its deliberate marker and stops before starting another case after any genuine cleanup failure.",
      "id": "R5-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 725
      },
      "priority": "P2",
      "requested_correction": "Apply the stop decision to the outer case loop as soon as it records an unexpected failure. Carry observed restoration failures into the isolation verdict before any further case starts.",
      "requested_evidence": "Give the first outer case its expected marker plus a separate cleanup failure. Show that exactly one outer case starts, the separate failure survives release and the enclosing slot refuses reuse.",
      "title": "The new outer recording probe continues after an unexpected cleanup failure",
      "trigger": "The first of the two recording cases returns both the expected injected marker and an independent cleanup failure."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The isolated register delegate records only the returned ability. Its calculator, resource logic, burst, effect, copied FX and checks are separately allocated Unity ScriptableObjects. ReleaseIsolatedFixture destroys only listed objects. There is also an allocation gap in CopyProgression if SetField throws before the clone is returned to the caller's finally block.",
      "blocking_rationale": "The registration checks can report restored isolation without releasing the temporary Unity objects they created.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every private component created for a registration check has a cleanup owner from allocation through release.",
      "id": "R5-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 815
      },
      "priority": "P2",
      "requested_correction": "Track and destroy the isolated child's private components on release. Destroy a newly instantiated progression copy if its configuration fails before ownership transfers. Preserve shared donor components.",
      "requested_evidence": "Retain references across fixture release and verify that the private components are destroyed and the donor components remain live. Verify cleanup of the temporary copy on a configuration failure.",
      "title": "Temporary registration components escape the fixture's cleanup list",
      "trigger": "The registration probe builds its healthy isolated extra child, or configuration of a temporary progression copy throws."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F1",
      "rationale": "The driver now records the child outcome before yielding. In 150437Z the distinct failure reached the outer slot, and normal continuation stopped after one inner case. The requested interruption with destruction actually pending remains unobserved because the new flag also becomes true after destruction has finished."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F2",
      "rationale": "Both standalone extracts match the combined records. They preserve profile-specific immunity masks and bypass facts, the wizard donor's failed-save FrightenedUndead application for one minute, zero conditional DC adjustments, resistance values and CotW bonuses of +2, +1 and +3. The record distinguishes UndeadType from CotW's negative-energy-affinity predicate."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "The reported two-calculator exception is contained before registration. In 150715Z the isolated extra donor produced an explicit drift result, built zero children and attached none. The healthy registration resolved the feat, buff and eight core actions. R5-F1 concerns a different failure after a child has been built."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F2",
      "rationale": "The five disputed GUIDs now carry provisional owner-review decisions in the policy, fixture and record. The focused test covers the beast and a spellcasting priest. SkeletonSummoned retains its separate identification through the installed Animate Dead spawn references."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F3",
      "rationale": "The localized action now halves the total qualifying levels before adding the source statistic. This gives the recorded DC 16 for cleric 5 / Holy Vindicator 2 and DC 15 for cleric 5 / fighter 2 with Charisma +3. The localization keys are preserved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F4",
      "rationale": "Distinct initial-save unit IDs confirm two extra-channel recipients and three Lay on Hands recipients in 141137Z, then one and two in 150715Z. Each cast debited only its selected pool once. TU-08 correctly limits individual effect checks to each newly spawned skeleton."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F5",
      "rationale": "The tree comparison confirms that 39012ab43, e06386e19 and 4683099d7 introduced the dump-bearing blobs and 29d08f7d1 inherited the first three unchanged. The plan now includes all four trees and reserves execution for an owner decision."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r05-9d20fe",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate demonstrates a real cleric Turn Undead cast with the intended expenditure, initial Will saves, native flight, intelligent recovery and mindless expiry. The installed CotW profile demonstrates prestige progression and both ordinary paladin payment choices. The feature uses distinct supplied feat and execution icons.",
    "pending_later_phase_work": [
      "Normal feat acquisition, eligibility and source loss, Hospitaler and Empyreal gameplay, independent multiclass pools, depletion and empty-area behavior.",
      "The installed undead census, native modifier and resistance outcomes, separate protections, overlap, turn-based execution and mid-effect save/load.",
      "Module and respec persistence, pinned actions, existing channel consumers, rendered submenu and tooltip behavior, both icon consumers and final handoff."
    ],
    "remaining_owner_review": [
      "Decide any genuinely unresolved creature classifications after the installed evidence is exhausted.",
      "Decide whether to authorize the proposed historical cleanup of the dump-bearing commits.",
      "Judge the two icons in the rendered game UI and make the eventual merge or release decision."
    ],
    "scope_reviewed": "Intermediate native-contract-and-first-turn checkpoint for Turn Undead under OWNER AMENDMENT 1, covering the four supported native channel sources and the CotW extra payment choice within ordinary paladin.",
    "unresolved_questions": [
      "Seven units retain provisional mindless defaults. They are the Bloody Bones Beast, four dread zombie cyclops priests, Skeleton Mage and Lonely Warrior."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
