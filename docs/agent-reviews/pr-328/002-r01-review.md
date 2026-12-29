<!-- agent-review:v1 enrollment=kmg-codex-kmg-fighter-firearms-20261228121500-3658 key=r01-review part=1/1 sha256=272b2b1cad0345ede1adc9cfeb46619b2b4f04be82cd16ead5293766453a9575 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `e03d4f065b`

**Decision:** `changes_required` — The focused gate passed, and the implementation uses the native training selections and rank machinery. Essential native results remain unverified, several probes can pass without establishing their claimed behavior, and the membership predicate includes the development Test Musket.

Continuation for Claude
Correct the membership boundary and close the specific acceptance gaps below. Supply concise, sanitized observations from the existing DATA sessions wherever they already contain the required information. Rerun the affected native cases when the observer or fixture must change. In particular, establish acquisition with gloves already worn, cancellation after selecting the feature, completed attacks with attributable bonuses, legal multiclass stacking, the weapon-only damage boundary and provider eligibility. Preserve the successful offline coverage and the original failure records. Keep unproven cases explicitly partial until resolved. Follow the guarded runtime, restoration, validation-budget and artifact-reuse rules. No broad release campaign, deployment, merge or reporter contact is requested.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The native PASS ledger cannot be verified against the supplied execution evidence
- Location: `docs/FIGHTER-FIREARMS-TRAINING.md:71`; acceptance: B01, B02, B03, B04, B05, B06, B07, B08, B09, B10, B12
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The initial final-checkpoint submission lacks the native observations required by the enrolled mission.)
- Consequence: The reviewer cannot establish which native observations came from the claimed product and harness, whether all required cases completed, or whether the guarded transactions restored their inputs. Essential gameplay and persistence claims could be accepted on an unverified summary.
- Evidence: The transcript guide identifies only the focused gate receipt. The evidence directory contains its JSON and log. docs/FIGHTER-FIREARMS-TRAINING.md lines 69–88 contain the PASS table and rerun note. The developer report uses 'see scope' for native durations without supplying those durations. The gate log records 3,538 selected of 3,542 registered and one not applicable.
- Trigger: Assessing the final checkpoint using the supplied native PASS table, reported DATA session IDs and controller evidence.
- Expected: Each native or mixed case has a reviewable result bound to the actual product, harness and profile, with expected and observed values, failures, retries, timing and verified restoration. Gate scope is reported accurately.
- Actual: The candidate supplies a summarized before/after table and PASS statements, while the controller inputs contain only the focused compilation/domain receipt. Native report entries give timestamps and claimed artifact hashes but omit actual durations, harness identities and the decisive structured observations and restoration results. The reported attack and earlier-save harness changed after the package commit. The report also describes the focused gate as the complete domain suite, although its receipt explicitly defers that suite.
- Why it blocks / does not: The mission expressly makes legal selection, progression, positive bonuses, crossbow isolation, equipment behavior and persistence essential. The available execution evidence establishes the offline gate only.
- Requested correction: Provide concise sanitized extracts from the guarded session summaries and harness results, linked to the case IDs and exact artifacts. Include the baseline and candidate selection histories, rank and modifier controls, provider profiles, cold-load and respec observations, failure dispositions and restoration results. Correct the focused-suite description. Keep raw logs, local paths, saves and private evidence out of Git. Mark any result that still lacks support as partial or blocked.
- Requested evidence: Machine-derived session and launch outcomes with product and harness identities, elapsed times and restoration status, plus decisive case rows. For B12 include the identified bomb and ordnance daily maxima before and after the belt and distinguish them from remaining charges. Existing immutable records may be reused where they contain these observations.

**R1-F2** · P2 · defect · blocks readiness — The development Test Musket qualifies for Fighter firearm training
- Location: `src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs:141`; acceptance: B03, B07
- Basis: `requirement` — mission; origin: first_review (The first implementation admits a known diagnostic identity through its new positive membership predicate.)
- Consequence: The new group grants gameplay benefits to a diagnostic weapon outside the requested production roster. The current sweep would preserve that behavior through future changes.
- Evidence: BlueprintBootstrap.cs registers the Test Musket at line 980. TestMusketBlueprints.cs creates its marker and item at lines 82–108. The manifest distinguishes KMG.Test.TestMusketItem as manual development insertion only. FighterFirearmTrainingProbe.cs lines 240–249 include it in the marker-based expectation.
- Trigger: Evaluate the already registered KMG.Test.TestMusketItem on a Fighter with the new training, including in the candidate's own weapon coverage sweep.
- Expected: Only supported production firearms and their eligible variants receive the Firearms training rank and modifiers. Diagnostic identities remain excluded from this positive award.
- Actual: Covers accepts every ranged, non-surrogate weapon with one supported marker. The registered development Test Musket is a ranged heavy-crossbow clone with exactly one early-musket marker, so it receives the new group rank and bonuses. The coverage sweep derives its expected result from the same marker conditions and treats this inclusion as correct.
- Why it blocks / does not: B1 explicitly limits group membership to the expansion's actual supported firearms and excludes test or unfinished weapons. This concerns eligibility for the new bonus. No new inventory acquisition route was found.
- Requested correction: Distinguish the known diagnostic weapon identity from eligible production firearms in the authoritative positive coverage decision. Preserve broad firearm exclusion from donor crossbow effects. Add a negative control independent of the predicate being tested.
- Requested evidence: Show zero Firearms rank and attack/damage contribution for KMG.Test.TestMusketItem alongside positive results for the production musket and supported named, battered or magical variants. Retain the malformed-marker and club negatives.

**R1-F3** · P1 · evidence_gap · blocks readiness — Glove refresh and cancellation are tested without taking the corresponding level-up action
- Location: `tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs:316`; acceptance: B04, B10
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial probes do not exercise the equipment and cancellation transitions required by B04 and B10.)
- Consequence: An orphan created only after selecting the feature, a different glove refresh on level-up commit, or a stale contribution on an equipped set could all escape. The player documentation gives a specific re-equip instruction based on this incomplete comparison.
- Evidence: FighterFirearmTrainingProbe.cs lines 52–69, 146–152, 274–282 and 301–330. ReporterRepairsProbe.cs ModifiersOf removes each primary-hand item. DualPistolLevelUpRouteProbe.cs LevelWith already distinguishes selection, cancellation and commit. The save setup equips gloves after selection.
- Trigger: A Fighter wearing Gloves of Dueling selects Firearms, cancels the preview, then commits the choice and switches between an equipped firearm and crossbow.
- Expected: Select Firearms in a legal preview, cancel it, verify the original state, then commit a legal selection with the gloves already worn. Compare its refresh and equipped-set transitions with an equivalent native Crossbows choice.
- Actual: OffersAt only enumerates available features before cancelling. The subsequent afterCancel check therefore never cancels a preview that selected Firearms. The glove-before-acquisition test calls set(1, 1), which directly adds facts to a level-10 fixture. It bypasses the level-up commit and refresh path. ModifiersOf removes the weapons before the set-index round trip, so the recorded set-change check also misses switching between equipped weapons.
- Why it blocks / does not: The mission identifies equipment behavior and persistence as essential and explicitly warns that injected facts and re-equipped gloves cannot establish legal acquisition or refresh.
- Requested correction: Exercise the native selection and cancellation sequence after the feature is actually selected. Compare Firearms and Crossbows through a committed level-up with gloves already on, removal, re-equipping and switching populated weapon sets. Update the player guidance to match the observed native timing.
- Requested evidence: Record the selected preview fact, original facts and unit part after cancellation, committed ranks, native rank queries and matched attack/damage deltas at each glove and weapon-set transition. Show that neither cancellation nor repeated equipment changes leave a contribution behind.

**R1-F4** · P1 · evidence_gap · blocks readiness — The completed-attack probe can pass without a trained off-hand hit or per-target damage delta
- Location: `tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs:448`; acceptance: B05
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial completed-attack probe checks a separate query and event counts in place of several required per-attack observations.)
- Consequence: Two misses, a missing or doubled off-hand damage contribution, or a volley attributed to the wrong target could pass. The documented claim of +1/+1 on each shot would remain unsupported.
- Evidence: FighterFirearmTrainingProbe.cs lines 438–449, 469–491 and 507–537. DamageShape at lines 383–384 discards the attack and target identifiers captured by RepairWatch. The shared Hand helper can also return 'neither'. The guide claims both pistols received +1/+1 at line 75.
- Trigger: The main-hand query contains the feature but an actual off-hand attack lacks its bonus, misses, or produces an incorrectly attributed damage event.
- Expected: Matched trained and untrained attacks establish one attributable weapon contribution for each relevant shot and target, using a legally acquired feature on the positive route.
- Actual: The dual-pistol check triggers a separate main-hand RuleCalculateAttackBonusWithoutTarget, matches its English source label and counts two distinct hand strings in observed rolls. It never requires a successful command, a hit and damage from each hand, or a matched untrained delta. The ordinary, critical and scatter comparisons first remove the legally selected feature and add the positive fact back directly. Scatter compares two array positions without correlating damage to the two distinct targets.
- Why it blocks / does not: Real completed attacks, a critical, multiple attacks or an off-hand shot and per-target scatter behavior are explicit B05 acceptance conditions.
- Requested correction: Keep the native selection on a positive shooter and use a matched control. Correlate command completion, actual rolls, hand, target and weapon damage. Identify the source by stable feature identity. Confirm the critical treatment and ensure the scatter comparison covers the same two distinct targets in both trials.
- Requested evidence: For the three firearm kinds, magical or named variant, critical, representative multiple or off-hand attack and scatter volley, provide matched attack and weapon-packet modifiers with source attribution and hit/critical state. Show the expected +1/+1 once per eligible attack and zero on the crossbow control.

**R1-F5** · P1 · evidence_gap · blocks readiness — The stacking and access controls do not establish the required legal character states
- Location: `tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs:341`; acceptance: B06
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The first review found that the distinct fixture and legal-character checks never establish the required combined positive route.)
- Consequence: The arithmetic control could pass while legal class progression fails to combine the two features, proficiency is granted only while training is active, or another firing check rejects an ordinary shot at zero ordnance.
- Evidence: FighterFirearmTrainingProbe.cs lines 169–184, 265–282, 337–352, 397–404 and 575–592. GunTrainingProgression.cs grants the first Gunslinger training at level 5. The legal shooter's pre-multiclass authority check is useful but does not cover all these conditions.
- Trigger: A Fighter/Gunslinger earns both training features through progression, or a trained Gun Chemist attempts an ordinary shot after exhausting ordnance.
- Expected: A legal character with both class features receives exactly the Fighter group bonus and the applicable kind-specific Dexterity bonus. A trained pure Fighter gains neither proficiency nor firing authority, and a Gun Chemist can fire an ordinary round at zero ordnance.
- Actual: The stacking comparison adds Gun Training directly to a Fighter 10 with injected proficiency and adds Firearms through the fixture helper. The legally built Fighter 5/Gunslinger 1 has firing authority but has not reached the first Gunslinger Gun Training level. The pure Fighter proficiency check follows Untrain. The empty-ordnance check calls HasFiringAuthority without completing an ordinary shot.
- Why it blocks / does not: B06 requires a valid trained multiclass to gain both independent bonuses once and preservation of access at zero ordnance.
- Requested correction: Exercise a legal multiclass at levels that grant both features, with known Dexterity and a wrong-kind control. Check proficiency while the pure Fighter still holds the selected training. Complete an ordinary zero-ordnance firing attempt through the existing authorized route and document the unchanged misfire and access checks.
- Requested evidence: Show the legal class levels and selected facts, matched attack and damage values for the trained and other firearm kinds, the trained pure Fighter's proficiency and authority results, and a completed ordinary shot with zero ordnance before and after.

**R1-F6** · P1 · evidence_gap · blocks readiness — The infusion assertion accepts the Fighter bonus on the wrong damage event
- Location: `tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs:584`; acceptance: B07
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial infusion probe does not identify the event receiving the changed modifier or exercise the required legal positive route.)
- Consequence: An increase on ordnance with no increase on the firearm would satisfy the current assertions. Two independent single-packet events can also satisfy the packet count without exercising a multi-packet weapon hit.
- Evidence: FighterFirearmTrainingProbe.cs lines 383–386 and 546–592. GunChemistAcceptanceCartridgeEdgesProbe.cs lines 31–47 builds the Gun Chemist fixture. OrdnanceConversionRuntime.cs lines 142–153 and 178–191 deliver direct ordnance and splash through separate RuleDealDamage events. RepairWatch captures event kinds and targets that can distinguish them.
- Trigger: An infused shot generates separate weapon and ordnance damage rows, and only the first ordnance packet gains one point.
- Expected: A legal trained Fighter/Gun Chemist gains the Fighter bonus on the actual weapon packet alone. Ordnance, splash and other riders retain their independent values, including in a multi-packet control.
- Actual: The infused fixture builds an eighth-level Gun Chemist and injects Firearms directly. Its comparison accepts any single changed damage row whose first packet increases by one, regardless of the row's kind. It counts packets across rows and does not require a weapon packet to change or a specific ordnance, splash or rider packet to remain unchanged.
- Why it blocks / does not: The weapon-only boundary is an explicit gameplay constraint and the decisive B07 observation. The current assertion can accept the opposite behavior.
- Requested correction: Identify the weapon hit, direct ordnance and relevant splash or rider events by their actual source, roll and target. Compare the corresponding packets on a legally trained positive character and matched control. Include a genuine multi-packet control and document the affected Spellstrike, reaction, poison and cartridge boundaries at the appropriate mixed-evidence level.
- Requested evidence: Show +1 on the weapon packet only, unchanged ordnance dice and flat bonus, unchanged splash and rider values, and the matched multi-packet result. Include a check that would reject moving the +1 from the weapon to ordnance.

**R1-F7** · P2 · evidence_gap · blocks readiness — Provider checks leave advanced eligibility and cross-kind Focus sharing unresolved
- Location: `tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs:154`; acceptance: B01, B08, B09
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial provider evidence does not establish the claimed finalized eligibility or the full per-kind comparison.)
- Consequence: An unintended provider prerequisite satisfied by the new rank, a change to the finalized selection graph, or Pistol Focus leaking to another firearm kind could escape while the provider rows are marked PASS.
- Evidence: fighter-firearms-baseline.json declares an empty ownerMods list. fighter-firearms-cotw.json covers the candidate. FighterFirearmTrainingProbe.cs lines 117–125 and 147–156 inspect the two ordinary selectors. ReporterRepairsProbe.cs lines 755–786 record five weapons but check only three for Pistol Focus and inject the provider facts. The guide states that Firearms alone cannot qualify for advanced choices.
- Trigger: CotW evaluates an advanced choice on a Fighter whose only group is Firearms, or WFP evaluates Pistol Focus on a musket or blunderbuss.
- Expected: The official CotW control establishes the finalized native graph and eligibility before and after the change. Firearms alone grants no unintended advanced or Focused Weapon option. Pistol Focus remains limited to the pistol with WFP enabled and disabled.
- Actual: The unchanged-base session has no CotW provider. The candidate records ordinary selection owners and offers, but supplies no trace establishing the advanced-training or Focused Weapon prerequisites for a Firearms-only Fighter. The existing reporter control injects Focused Weapon and Crossbow Focus directly. Its Pistol Focus assertions cover the pistol and crossbows while omitting the recorded musket and blunderbuss comparison.
- Why it blocks / does not: B2 requires the unchanged-base provider comparison. B08 and B09 explicitly require false-eligibility and firearm-kind isolation checks.
- Requested correction: Supply the unchanged-base CotW trace and compare the relevant final prerequisites and selectable options for a Firearms-only Fighter and an eligible native-group control. Evaluate the existing five-weapon Pistol Focus rows in both WFP profiles, retaining the wrong-kind Snap Shot and Point-Blank Master controls. Reuse recorded observations where sufficient.
- Requested evidence: Provide provider identities, finalized selection and prerequisite observations, native rank and modifier comparisons including the two-handed club exception, and five matched Pistol Focus deltas in each WFP state. Show the wrong-kind gating and unchanged crossbow display or configuration observations without expanding into a full provider matrix.

#### Evidence assessment

- **Inspected:** The enrolled mission and matching repository copy, all 27 changed files in the feature diff, applicable repository instructions, developer report, transcript guide, prior ledger, controller receipt and gate log.; Production feature registration, native rank and bonus handlers, publication rollback and identity tests, firearm classification, optional-provider compatibility, class progression, firing eligibility and damage routes.; Loader session definitions, level-up, equipment, attack, infusion, persistence and provider probes, their shared observers and the existing belt control.
- **Executed verification:** Confirmed controller receipt 49fb4547deba45739400f4425dc48afd and its matching SHA-256 log for the unchanged candidate e03d4f065b81c94f1025d5ef89149c41b0a0d871. The focused gate ran scripts/Invoke-KmgGate.ps1 -Filter . in 145.1 seconds and exited successfully.; The gate compiled production in 2.8 seconds and ran the focused domain checks in 141.6 seconds. Of 3,542 registered tests, 3,538 were selected, 3,537 passed, one was not applicable and none failed. All 33 selected cases in the five mission families passed, including fighter-firearms.coverage, rank, publication and identity.; Read-only Git checks confirmed the requested commit and merge base, a clean feature diff whitespace check, and identical product source and blueprint trees between the reported package commit cf88c2b3376f46503cd30d3b54a51c69845e3e01 and the review candidate.
- **Source inspection only:** The new manifest identity, localization, reused icon, first-update publication, module-off definition retention, shared rank resolver and attack and weapon-stat handlers are present in source.; The controlled publication transaction and its offline tests support B11, including repeated publication, conflicting identity and rollback after a first write.; The supplied native probes describe intended execution. Their source and the developer's PASS table alone do not establish native outcomes.
- **Required gaps:** Reviewable native observations and artifact, profile, timing, failure and restoration provenance for B01–B10 and B12.; Legal acquisition with gloves already equipped, cancellation after selecting Firearms and the resulting fact, part and modifier state.; Attributable completed-shot deltas, legal multiclass stacking, zero-ordnance ordinary firing and damage-packet isolation.; Official CotW eligibility and baseline comparison, complete WFP kind controls and separate belt maximum and remaining-charge observations.
- **Limitations:** The foreground developer transcript is withheld. The supplied evidence directory contains only the focused gate receipt and log. No native session result, harness identity, per-launch observation or restoration record was available for independent inspection.; The developer reports native runs on DATA in a disposable installation, none on OLD LAPTOP. I could not verify those runs, the reported DLL and package hashes against their deployed artifacts, or the installed game and provider assemblies from this read-only snapshot.; I performed no builds, game launches, installation operations, network access or writes. In-game appearance remains unjudged.

#### Summary

- **Delivered behavior:** The candidate registers a stable localized Firearms feature, publishes it through the native new-group and advancement selections, supplies attack and weapon-stat handlers, and shares a rank resolver with CotW isolation. It adds focused offline tests, guarded session definitions, gameplay probes, player documentation and an unsent reporter update. The focused gate passed. Native acceptance remains incomplete.
- **Scope reviewed:** Reviewed the complete feature diff, manifest and icon catalog changes, initialization and module lifecycle, blueprint registry and transactional publication, rank and bonus consumers, firearm markers and development identities, crossbow and melee-surrogate isolation, Nodachi handling, CotW and Weapon Focus Plus integrations, Gun Training progression, proficiency and firing eligibility, misfire, dual-pistol, scatter, Spellstrike, reaction and Gun Chemist damage paths. Reviewed adjacent level-up, equipment, observer, belt, cold-load, respec and earlier-save helpers and all supplied validation evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** The actual native glove refresh timing after a committed level-up and the provider eligibility results remain unestablished.; The reported DATA session outcomes, executed harness versions and per-transaction restoration results require reviewable evidence.
- **Remaining owner review:** Judge the level-up icon and wording in game after the required corrections and evidence review.; Decide merge and release separately. Release qualification remains deferred under the repository policy.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2bee3-6b35-7ac1-913d-8964942a8bfa`, duration 704.3s, response sha256 `029ef85706970ccc320d13defbcaae31a2b4f09595be8f9f4ecc7115f9fc6aff`, request `kmg-codex-kmg-fighter-firearms-20261228121500-3658-r01-a2105f`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e03d4f065b81c94f1025d5ef89149c41b0a0d871",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the implementation uses the native training selections and rank machinery. Essential native results remain unverified, several probes can pass without establishing their claimed behavior, and the membership predicate includes the development Test Musket.\n\nContinuation for Claude\nCorrect the membership boundary and close the specific acceptance gaps below. Supply concise, sanitized observations from the existing DATA sessions wherever they already contain the required information. Rerun the affected native cases when the observer or fixture must change. In particular, establish acquisition with gloves already worn, cancellation after selecting the feature, completed attacks with attributable bonuses, legal multiclass stacking, the weapon-only damage boundary and provider eligibility. Preserve the successful offline coverage and the original failure records. Keep unproven cases explicitly partial until resolved. Follow the guarded runtime, restoration, validation-budget and artifact-reuse rules. No broad release campaign, deployment, merge or reporter contact is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed controller receipt 49fb4547deba45739400f4425dc48afd and its matching SHA-256 log for the unchanged candidate e03d4f065b81c94f1025d5ef89149c41b0a0d871. The focused gate ran scripts/Invoke-KmgGate.ps1 -Filter . in 145.1 seconds and exited successfully.",
      "The gate compiled production in 2.8 seconds and ran the focused domain checks in 141.6 seconds. Of 3,542 registered tests, 3,538 were selected, 3,537 passed, one was not applicable and none failed. All 33 selected cases in the five mission families passed, including fighter-firearms.coverage, rank, publication and identity.",
      "Read-only Git checks confirmed the requested commit and merge base, a clean feature diff whitespace check, and identical product source and blueprint trees between the reported package commit cf88c2b3376f46503cd30d3b54a51c69845e3e01 and the review candidate."
    ],
    "inspected": [
      "The enrolled mission and matching repository copy, all 27 changed files in the feature diff, applicable repository instructions, developer report, transcript guide, prior ledger, controller receipt and gate log.",
      "Production feature registration, native rank and bonus handlers, publication rollback and identity tests, firearm classification, optional-provider compatibility, class progression, firing eligibility and damage routes.",
      "Loader session definitions, level-up, equipment, attack, infusion, persistence and provider probes, their shared observers and the existing belt control."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The supplied evidence directory contains only the focused gate receipt and log. No native session result, harness identity, per-launch observation or restoration record was available for independent inspection.",
      "The developer reports native runs on DATA in a disposable installation, none on OLD LAPTOP. I could not verify those runs, the reported DLL and package hashes against their deployed artifacts, or the installed game and provider assemblies from this read-only snapshot.",
      "I performed no builds, game launches, installation operations, network access or writes. In-game appearance remains unjudged."
    ],
    "required_gaps": [
      "Reviewable native observations and artifact, profile, timing, failure and restoration provenance for B01\u2013B10 and B12.",
      "Legal acquisition with gloves already equipped, cancellation after selecting Firearms and the resulting fact, part and modifier state.",
      "Attributable completed-shot deltas, legal multiclass stacking, zero-ordnance ordinary firing and damage-packet isolation.",
      "Official CotW eligibility and baseline comparison, complete WFP kind controls and separate belt maximum and remaining-charge observations."
    ],
    "source_inspection_only": [
      "The new manifest identity, localization, reused icon, first-update publication, module-off definition retention, shared rank resolver and attack and weapon-stat handlers are present in source.",
      "The controlled publication transaction and its offline tests support B11, including repeated publication, conflicting identity and rollback after a first write.",
      "The supplied native probes describe intended execution. Their source and the developer's PASS table alone do not establish native outcomes."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B01",
        "B02",
        "B03",
        "B04",
        "B05",
        "B06",
        "B07",
        "B08",
        "B09",
        "B10",
        "B12"
      ],
      "actual": "The candidate supplies a summarized before/after table and PASS statements, while the controller inputs contain only the focused compilation/domain receipt. Native report entries give timestamps and claimed artifact hashes but omit actual durations, harness identities and the decisive structured observations and restoration results. The reported attack and earlier-save harness changed after the package commit. The report also describes the focused gate as the complete domain suite, although its receipt explicitly defers that suite.",
      "basis": {
        "consequence": "The reviewer cannot establish which native observations came from the claimed product and harness, whether all required cases completed, or whether the guarded transactions restored their inputs. Essential gameplay and persistence claims could be accepted on an unverified summary.",
        "evidence": "The transcript guide identifies only the focused gate receipt. The evidence directory contains its JSON and log. docs/FIGHTER-FIREARMS-TRAINING.md lines 69\u201388 contain the PASS table and rerun note. The developer report uses 'see scope' for native durations without supplying those durations. The gate log records 3,538 selected of 3,542 registered and one not applicable.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial final-checkpoint submission lacks the native observations required by the enrolled mission.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly makes legal selection, progression, positive bonuses, crossbow isolation, equipment behavior and persistence essential. The available execution evidence establishes the offline gate only.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each native or mixed case has a reviewable result bound to the actual product, harness and profile, with expected and observed values, failures, retries, timing and verified restoration. Gate scope is reported accurately.",
      "id": "R1-F1",
      "location": {
        "file": "docs/FIGHTER-FIREARMS-TRAINING.md",
        "line": 71
      },
      "priority": "P1",
      "requested_correction": "Provide concise sanitized extracts from the guarded session summaries and harness results, linked to the case IDs and exact artifacts. Include the baseline and candidate selection histories, rank and modifier controls, provider profiles, cold-load and respec observations, failure dispositions and restoration results. Correct the focused-suite description. Keep raw logs, local paths, saves and private evidence out of Git. Mark any result that still lacks support as partial or blocked.",
      "requested_evidence": "Machine-derived session and launch outcomes with product and harness identities, elapsed times and restoration status, plus decisive case rows. For B12 include the identified bomb and ordnance daily maxima before and after the belt and distinguish them from remaining charges. Existing immutable records may be reused where they contain these observations.",
      "title": "The native PASS ledger cannot be verified against the supplied execution evidence",
      "trigger": "Assessing the final checkpoint using the supplied native PASS table, reported DATA session IDs and controller evidence."
    },
    {
      "acceptance_ids": [
        "B03",
        "B07"
      ],
      "actual": "Covers accepts every ranged, non-surrogate weapon with one supported marker. The registered development Test Musket is a ranged heavy-crossbow clone with exactly one early-musket marker, so it receives the new group rank and bonuses. The coverage sweep derives its expected result from the same marker conditions and treats this inclusion as correct.",
      "basis": {
        "consequence": "The new group grants gameplay benefits to a diagnostic weapon outside the requested production roster. The current sweep would preserve that behavior through future changes.",
        "evidence": "BlueprintBootstrap.cs registers the Test Musket at line 980. TestMusketBlueprints.cs creates its marker and item at lines 82\u2013108. The manifest distinguishes KMG.Test.TestMusketItem as manual development insertion only. FighterFirearmTrainingProbe.cs lines 240\u2013249 include it in the marker-based expectation.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first implementation admits a known diagnostic identity through its new positive membership predicate.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "B1 explicitly limits group membership to the expansion's actual supported firearms and excludes test or unfinished weapons. This concerns eligibility for the new bonus. No new inventory acquisition route was found.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only supported production firearms and their eligible variants receive the Firearms training rank and modifiers. Diagnostic identities remain excluded from this positive award.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs",
        "line": 141
      },
      "priority": "P2",
      "requested_correction": "Distinguish the known diagnostic weapon identity from eligible production firearms in the authoritative positive coverage decision. Preserve broad firearm exclusion from donor crossbow effects. Add a negative control independent of the predicate being tested.",
      "requested_evidence": "Show zero Firearms rank and attack/damage contribution for KMG.Test.TestMusketItem alongside positive results for the production musket and supported named, battered or magical variants. Retain the malformed-marker and club negatives.",
      "title": "The development Test Musket qualifies for Fighter firearm training",
      "trigger": "Evaluate the already registered KMG.Test.TestMusketItem on a Fighter with the new training, including in the candidate's own weapon coverage sweep."
    },
    {
      "acceptance_ids": [
        "B04",
        "B10"
      ],
      "actual": "OffersAt only enumerates available features before cancelling. The subsequent afterCancel check therefore never cancels a preview that selected Firearms. The glove-before-acquisition test calls set(1, 1), which directly adds facts to a level-10 fixture. It bypasses the level-up commit and refresh path. ModifiersOf removes the weapons before the set-index round trip, so the recorded set-change check also misses switching between equipped weapons.",
      "basis": {
        "consequence": "An orphan created only after selecting the feature, a different glove refresh on level-up commit, or a stale contribution on an equipped set could all escape. The player documentation gives a specific re-equip instruction based on this incomplete comparison.",
        "evidence": "FighterFirearmTrainingProbe.cs lines 52\u201369, 146\u2013152, 274\u2013282 and 301\u2013330. ReporterRepairsProbe.cs ModifiersOf removes each primary-hand item. DualPistolLevelUpRouteProbe.cs LevelWith already distinguishes selection, cancellation and commit. The save setup equips gloves after selection.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial probes do not exercise the equipment and cancellation transitions required by B04 and B10.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission identifies equipment behavior and persistence as essential and explicitly warns that injected facts and re-equipped gloves cannot establish legal acquisition or refresh.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Select Firearms in a legal preview, cancel it, verify the original state, then commit a legal selection with the gloves already worn. Compare its refresh and equipped-set transitions with an equivalent native Crossbows choice.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs",
        "line": 316
      },
      "priority": "P1",
      "requested_correction": "Exercise the native selection and cancellation sequence after the feature is actually selected. Compare Firearms and Crossbows through a committed level-up with gloves already on, removal, re-equipping and switching populated weapon sets. Update the player guidance to match the observed native timing.",
      "requested_evidence": "Record the selected preview fact, original facts and unit part after cancellation, committed ranks, native rank queries and matched attack/damage deltas at each glove and weapon-set transition. Show that neither cancellation nor repeated equipment changes leave a contribution behind.",
      "title": "Glove refresh and cancellation are tested without taking the corresponding level-up action",
      "trigger": "A Fighter wearing Gloves of Dueling selects Firearms, cancels the preview, then commits the choice and switches between an equipped firearm and crossbow."
    },
    {
      "acceptance_ids": [
        "B05"
      ],
      "actual": "The dual-pistol check triggers a separate main-hand RuleCalculateAttackBonusWithoutTarget, matches its English source label and counts two distinct hand strings in observed rolls. It never requires a successful command, a hit and damage from each hand, or a matched untrained delta. The ordinary, critical and scatter comparisons first remove the legally selected feature and add the positive fact back directly. Scatter compares two array positions without correlating damage to the two distinct targets.",
      "basis": {
        "consequence": "Two misses, a missing or doubled off-hand damage contribution, or a volley attributed to the wrong target could pass. The documented claim of +1/+1 on each shot would remain unsupported.",
        "evidence": "FighterFirearmTrainingProbe.cs lines 438\u2013449, 469\u2013491 and 507\u2013537. DamageShape at lines 383\u2013384 discards the attack and target identifiers captured by RepairWatch. The shared Hand helper can also return 'neither'. The guide claims both pistols received +1/+1 at line 75.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial completed-attack probe checks a separate query and event counts in place of several required per-attack observations.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Real completed attacks, a critical, multiple attacks or an off-hand shot and per-target scatter behavior are explicit B05 acceptance conditions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Matched trained and untrained attacks establish one attributable weapon contribution for each relevant shot and target, using a legally acquired feature on the positive route.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs",
        "line": 448
      },
      "priority": "P1",
      "requested_correction": "Keep the native selection on a positive shooter and use a matched control. Correlate command completion, actual rolls, hand, target and weapon damage. Identify the source by stable feature identity. Confirm the critical treatment and ensure the scatter comparison covers the same two distinct targets in both trials.",
      "requested_evidence": "For the three firearm kinds, magical or named variant, critical, representative multiple or off-hand attack and scatter volley, provide matched attack and weapon-packet modifiers with source attribution and hit/critical state. Show the expected +1/+1 once per eligible attack and zero on the crossbow control.",
      "title": "The completed-attack probe can pass without a trained off-hand hit or per-target damage delta",
      "trigger": "The main-hand query contains the feature but an actual off-hand attack lacks its bonus, misses, or produces an incorrectly attributed damage event."
    },
    {
      "acceptance_ids": [
        "B06"
      ],
      "actual": "The stacking comparison adds Gun Training directly to a Fighter 10 with injected proficiency and adds Firearms through the fixture helper. The legally built Fighter 5/Gunslinger 1 has firing authority but has not reached the first Gunslinger Gun Training level. The pure Fighter proficiency check follows Untrain. The empty-ordnance check calls HasFiringAuthority without completing an ordinary shot.",
      "basis": {
        "consequence": "The arithmetic control could pass while legal class progression fails to combine the two features, proficiency is granted only while training is active, or another firing check rejects an ordinary shot at zero ordnance.",
        "evidence": "FighterFirearmTrainingProbe.cs lines 169\u2013184, 265\u2013282, 337\u2013352, 397\u2013404 and 575\u2013592. GunTrainingProgression.cs grants the first Gunslinger training at level 5. The legal shooter's pre-multiclass authority check is useful but does not cover all these conditions.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review found that the distinct fixture and legal-character checks never establish the required combined positive route.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "B06 requires a valid trained multiclass to gain both independent bonuses once and preservation of access at zero ordnance.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A legal character with both class features receives exactly the Fighter group bonus and the applicable kind-specific Dexterity bonus. A trained pure Fighter gains neither proficiency nor firing authority, and a Gun Chemist can fire an ordinary round at zero ordnance.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs",
        "line": 341
      },
      "priority": "P1",
      "requested_correction": "Exercise a legal multiclass at levels that grant both features, with known Dexterity and a wrong-kind control. Check proficiency while the pure Fighter still holds the selected training. Complete an ordinary zero-ordnance firing attempt through the existing authorized route and document the unchanged misfire and access checks.",
      "requested_evidence": "Show the legal class levels and selected facts, matched attack and damage values for the trained and other firearm kinds, the trained pure Fighter's proficiency and authority results, and a completed ordinary shot with zero ordnance before and after.",
      "title": "The stacking and access controls do not establish the required legal character states",
      "trigger": "A Fighter/Gunslinger earns both training features through progression, or a trained Gun Chemist attempts an ordinary shot after exhausting ordnance."
    },
    {
      "acceptance_ids": [
        "B07"
      ],
      "actual": "The infused fixture builds an eighth-level Gun Chemist and injects Firearms directly. Its comparison accepts any single changed damage row whose first packet increases by one, regardless of the row's kind. It counts packets across rows and does not require a weapon packet to change or a specific ordnance, splash or rider packet to remain unchanged.",
      "basis": {
        "consequence": "An increase on ordnance with no increase on the firearm would satisfy the current assertions. Two independent single-packet events can also satisfy the packet count without exercising a multi-packet weapon hit.",
        "evidence": "FighterFirearmTrainingProbe.cs lines 383\u2013386 and 546\u2013592. GunChemistAcceptanceCartridgeEdgesProbe.cs lines 31\u201347 builds the Gun Chemist fixture. OrdnanceConversionRuntime.cs lines 142\u2013153 and 178\u2013191 deliver direct ordnance and splash through separate RuleDealDamage events. RepairWatch captures event kinds and targets that can distinguish them.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial infusion probe does not identify the event receiving the changed modifier or exercise the required legal positive route.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The weapon-only boundary is an explicit gameplay constraint and the decisive B07 observation. The current assertion can accept the opposite behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A legal trained Fighter/Gun Chemist gains the Fighter bonus on the actual weapon packet alone. Ordnance, splash and other riders retain their independent values, including in a multi-packet control.",
      "id": "R1-F6",
      "location": {
        "file": "tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs",
        "line": 584
      },
      "priority": "P1",
      "requested_correction": "Identify the weapon hit, direct ordnance and relevant splash or rider events by their actual source, roll and target. Compare the corresponding packets on a legally trained positive character and matched control. Include a genuine multi-packet control and document the affected Spellstrike, reaction, poison and cartridge boundaries at the appropriate mixed-evidence level.",
      "requested_evidence": "Show +1 on the weapon packet only, unchanged ordnance dice and flat bonus, unchanged splash and rider values, and the matched multi-packet result. Include a check that would reject moving the +1 from the weapon to ordnance.",
      "title": "The infusion assertion accepts the Fighter bonus on the wrong damage event",
      "trigger": "An infused shot generates separate weapon and ordnance damage rows, and only the first ordnance packet gains one point."
    },
    {
      "acceptance_ids": [
        "B01",
        "B08",
        "B09"
      ],
      "actual": "The unchanged-base session has no CotW provider. The candidate records ordinary selection owners and offers, but supplies no trace establishing the advanced-training or Focused Weapon prerequisites for a Firearms-only Fighter. The existing reporter control injects Focused Weapon and Crossbow Focus directly. Its Pistol Focus assertions cover the pistol and crossbows while omitting the recorded musket and blunderbuss comparison.",
      "basis": {
        "consequence": "An unintended provider prerequisite satisfied by the new rank, a change to the finalized selection graph, or Pistol Focus leaking to another firearm kind could escape while the provider rows are marked PASS.",
        "evidence": "fighter-firearms-baseline.json declares an empty ownerMods list. fighter-firearms-cotw.json covers the candidate. FighterFirearmTrainingProbe.cs lines 117\u2013125 and 147\u2013156 inspect the two ordinary selectors. ReporterRepairsProbe.cs lines 755\u2013786 record five weapons but check only three for Pistol Focus and inject the provider facts. The guide states that Firearms alone cannot qualify for advanced choices.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial provider evidence does not establish the claimed finalized eligibility or the full per-kind comparison.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "B2 requires the unchanged-base provider comparison. B08 and B09 explicitly require false-eligibility and firearm-kind isolation checks.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The official CotW control establishes the finalized native graph and eligibility before and after the change. Firearms alone grants no unintended advanced or Focused Weapon option. Pistol Focus remains limited to the pistol with WFP enabled and disabled.",
      "id": "R1-F7",
      "location": {
        "file": "tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs",
        "line": 154
      },
      "priority": "P2",
      "requested_correction": "Supply the unchanged-base CotW trace and compare the relevant final prerequisites and selectable options for a Firearms-only Fighter and an eligible native-group control. Evaluate the existing five-weapon Pistol Focus rows in both WFP profiles, retaining the wrong-kind Snap Shot and Point-Blank Master controls. Reuse recorded observations where sufficient.",
      "requested_evidence": "Provide provider identities, finalized selection and prerequisite observations, native rank and modifier comparisons including the two-handed club exception, and five matched Pistol Focus deltas in each WFP state. Show the wrong-kind gating and unchanged crossbow display or configuration observations without expanding into a full provider matrix.",
      "title": "Provider checks leave advanced eligibility and cross-kind Focus sharing unresolved",
      "trigger": "CotW evaluates an advanced choice on a Fighter whose only group is Firearms, or WFP evaluates Pistol Focus on a musket or blunderbuss."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-kmg-fighter-firearms-20261228121500-3658-r01-a2105f",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate registers a stable localized Firearms feature, publishes it through the native new-group and advancement selections, supplies attack and weapon-stat handlers, and shares a rank resolver with CotW isolation. It adds focused offline tests, guarded session definitions, gameplay probes, player documentation and an unsent reporter update. The focused gate passed. Native acceptance remains incomplete.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the level-up icon and wording in game after the required corrections and evidence review.",
      "Decide merge and release separately. Release qualification remains deferred under the repository policy."
    ],
    "scope_reviewed": "Reviewed the complete feature diff, manifest and icon catalog changes, initialization and module lifecycle, blueprint registry and transactional publication, rank and bonus consumers, firearm markers and development identities, crossbow and melee-surrogate isolation, Nodachi handling, CotW and Weapon Focus Plus integrations, Gun Training progression, proficiency and firing eligibility, misfire, dual-pistol, scatter, Spellstrike, reaction and Gun Chemist damage paths. Reviewed adjacent level-up, equipment, observer, belt, cold-load, respec and earlier-save helpers and all supplied validation evidence.",
    "unresolved_questions": [
      "The actual native glove refresh timing after a committed level-up and the provider eligibility results remain unestablished.",
      "The reported DATA session outcomes, executed harness versions and per-transaction restoration results require reviewable evidence."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
