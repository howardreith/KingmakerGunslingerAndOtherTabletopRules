<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r02-review part=1/1 sha256=71269a1548b5a652582bcf82ac6ebce40680f9cbd0a05e8c59a4a817727e72f1 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `38d2fffc85`

**Decision:** `changes_required` — The matched native comparison supports the EXTERNAL disposition for the tested longsword and form. The product-omission guard still permits an unverified save to be loaded, and the handoff needs corrections to its execution record.

## Continuation for Claude

Preserve the successful paired observations and the separate TRE control. Close the remaining omission-mode paths so the harness can consume only the authorized request and a save from a verified clean writer. Demonstrate refusal with focused offline checks. Reconcile the handoff with the recorded save sequence and package identities, and supply the missing guarded invocation arguments. Keep the work within S02-A. No gameplay repair or broad qualification is requested. Follow the existing validation policy for any changed observer or fixture and retain the original run identities.

#### Findings

**R1-F5** · P1 · defect · blocks readiness — Product omission can still load a different or unverified save
- Location: `scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:696`; acceptance: S02-A
- Basis: `protected_guarantee` — instruction:AGENTS.md,guarantee:safety,evidence:source:scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:684-707,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:18315; origin: new_evidence (The repair introduced the admission predicate and supplied previously missing contaminated-writer records. Together they expose a remaining failure of the same safe-save obligation from R1-F5.)
- Consequence: A product-free launch can consume an existing mod-dependent save or reload a save whose writer was contaminated or unverified. The later failure verdict cannot prevent that load.
- Evidence: The extracted admission function returned true for the clean recipe with a second harness request argument. Invoke-LoaderCompatSession.ps1:307-309 appends it, HarnessMain.cs:27-31 selects the last request, and HarnessRunner.cs:124-158 loads it before steps. LoaderCompat.Common.ps1:703-705 authorizes written labels during preflight. Invoke-LoaderCompatSession.ps1:292-296, 368-369 and 462-466 resolve the file and continue after a failed identity check. Historical DATA runs 20261231T205003Z and 20261231T221027Z both recorded a completed saveGame step with TRE unexpectedly active.
- Trigger: Supply an additional harness request through gameArguments, or complete the named save in a writer that subsequently fails its in-process mod identity check.
- Expected: Only the runner-owned request may select the isolated profile and save. A written save must come from a confirmed clean writer before a product-free reader can use it.
- Actual: Test-LcProductOmission validates the declared harness object but ignores gameArguments. The runner appends those arguments after its own request, and HarnessMain selects the last matching request. A second request therefore replaces the validated profile and save. Separately, the guard treats a prior saveGame label as sufficient authority for a written save. The runner continues to the next launch even when the writer's identity failed. The required expectMods match checks that the harness is active, without excluding additional active mods.
- Why it blocks / does not: The mission expressly forbids removing a required mod from an existing save. The new mode must establish which request and save will actually be consumed before loading.
- Requested correction: Prevent omission-mode launch arguments from replacing the guarded request. Require confirmed clean writer identity and successful save completion before admitting a dependent reload. Withhold that reload on missing or unexpected identity. Preserve ordinary product-required sessions and restoration behavior.
- Requested evidence: Focused offline checks showing that a competing request is refused before launch, a contaminated or unidentified writer cannot authorize a reload even when its named file exists, and a verified clean writer still permits the intended reader.

**R1-F6** · P2 · evidence_gap · blocks readiness — The execution ledger still misidentifies packages and omits a required admission argument
- Location: `docs/KNOWN-ISSUE-S02-A-HANDOFF.md:84`; acceptance: S02-A
- Basis: `required_evidence` — mission,exit:2,exit:3,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:8491-8513,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:18315; origin: new_evidence (The expanded run ledger and new development-candidate records reveal the remaining discrepancies against the original reproducibility and reporting requirement.)
- Consequence: The historical table attributes runs to the wrong package boundary. The documented current session arguments are insufficient to repeat admission of the identified development package through the guarded runner.
- Evidence: The evidence JSON at lines 18626-18638 and 18921-18933 identifies 0.0.223 packages produced by a2078b545. Lines 19035-19040 bind the latter harness to laptop job 53086969362. The new runs identify development mode and hashes but omit the purpose. RuntimeHarness.Common.ps1:386-397 and DevelopmentCandidate.Common.ps1:6-18 require the matching development purpose for admission.
- Trigger: Reconcile the historical package column or attempt to reproduce the new DATA sessions using the reported guarded arguments.
- Expected: Distinguish the admitted package from whether its product was active, and provide the guarded arguments needed to reproduce the recorded development runs.
- Actual: The separate ownership inventories and previously omitted failure records are now present. However, the handoff lists OLD LAPTOP run 53086969362 as package 0.0.222 and DATA run 20270101T134055Z as having no package. Both structured records identify admitted development packages at 0.0.223. The current development sessions also omit the actual CandidateDevelopmentPurpose argument from the supplied execution record.
- Why it blocks / does not: The mission requires accurate artifact identities and actual commands or equivalent reproducible arguments. This was also expressly requested in R1-F6.
- Requested correction: Reconcile the two historical package entries with the structured records. Provide sanitized guarded commands or equivalent arguments for the current executions, including the development purpose. Qualify any unavailable historical invocation detail.
- Requested evidence: A corrected run ledger consistent with the existing package hashes and harness identities, plus the actual development-purpose value and session invocation parameters. Existing records should suffice.

**R2-F1** · P2 · defect · blocks readiness — The handoff describes the saved TRE control as a no-save comparison
- Location: `docs/KNOWN-ISSUE-S02-A-HANDOFF.md:46`; acceptance: S02-A
- Basis: `regression` — file:docs/KNOWN-ISSUE-S02-A-HANDOFF.md; origin: repair_regression (The round-two handoff added this description of the newly supplied TRE control. The underlying observations correctly distinguish the writer and reader.)
- Consequence: The handoff credits the TRE-specific control with an unobserved no-save comparison and obscures the distinction between saving and reloading that the mission requires.
- Evidence: The TRE control recipe at weapon-bonus-saved-form-alone.json:35-46 orders saveGame before weaponBonusSavedFormKeepPlaying. The recorded steps at evidence/known-issues/s02-a-saved-form-weapon.json:17177-17186 and the state at 17385 confirm that sequence.
- Trigger: Read the TRE-specific bonus and pistol conclusions against the recorded six-character session.
- Expected: Describe the TRE-specific comparison as saving and continuing versus saving and freshly loading. Bound never-saved attack proof to the stock-longsword comparison.
- Actual: The new handoff says the TRE bonuses and pistol choice are present without a save in between. The cited six-character session actually saves wbsf1 and then continues in the writer process. Its second process loads that save. Only the separate stock-longsword sessions have a never-saved branch.
- Why it blocks / does not: No-save and save-and-continue are separate required investigative conditions. The owner-facing evidence must identify which one supports each conclusion.
- Requested correction: Correct the control description to say that the bonuses and selection remain present after saving and continuing without reloading. Preserve the distinction from the never-saved longsword branch.
- Requested evidence: A handoff description that agrees with the existing wbsf1 steps and observations. No additional TRE control run is needed for this wording correction.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The probe now records named features, buffs, ability availability, toggle state, modifiers and weapon-derived statistics. Independent comparison confirmed the reported 44 equal and 64 differing states. The extra summoning entries also occur on the unchanged actor. The separate TRE control records bonus and pistol-state loss and recovery. Its new handoff wording is assessed separately in R2-F1.
- **R1-F2** — `fix_verified` — Both three-launch DATA comparisons use UMM 0.31.1, the same 0.0.223 package and harness built from 6984736b8. The executable tree is unchanged at the candidate. Active mods, productLoaded values, attack observations and restoration records support the matched comparison.
- **R1-F3** — `fix_verified` — The third launch in each profile records four actual longsword attacks without an intervening save. Dispel and direct removal have same-frame and three-frame observations. Genuine expiry was recorded after 40 seconds in the unsaved and continuing branches and 38.1 or 38.3 seconds after reload. The forced dispel bonus is disclosed.
- **R1-F4** — `fix_verified` — Live physical slot occupants, tracked-object comparisons, attack-object references and distinct saved acquisition-time marks are recorded. The supplied rows preserve each actor's mark across loading, maintain four swords and distinguish process-local object identities from saved identity evidence.
- **R1-F5** — `fix_rejected` — The strict boolean handling, pinned fixture, restricted operations and ordinary-session checks address the original direct admission cases. The effective request can still differ from the validated request, and a rejected writer can still feed a dependent reload. These leave the original save-safety obligation open.
- **R1-F6** — `fix_rejected` — The intake and handoff inventories now distinguish #329's landing, and all three previously missing DATA failures have run identities, durations and verified restoration summaries. The execution record remains incomplete for guarded reproduction and contains two historical package discrepancies.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript guide, prior findings, controller receipt and gate log.; The complete repair diff and the affected full-feature changes to HarnessRunner, SavedFormProbe, the session runner, admission helpers, safety tests and both longsword recipes.; The native evidence JSON, handoff, original WeaponBonusSavedFormProbe and its TRE-only recipe, loader identity capture, profile isolation, harness request selection and session transaction verdict logic.; Commit history for the updated master, #329 and the transition from executable commit 6984736b8 to the reviewed documentation and evidence commit.
- **Executed verification:** Verified the snapshot HEAD, mission SHA-256, repair diff, harness source-tree identity and controller gate-log SHA-256. Git diff whitespace checks passed.; The controller receipt confirms production compilation and 3,627 completed tests at 38d2fffc85e25a1b5d492618c405384dac85a276 in 249.8 seconds, with zero failures and one explicitly inapplicable symbolic-link test.; Independently compared all 108 paired native state records and 12 paired attacks in the supplied DATA evidence. Reproduced 44 equal states and 64 states differing only in the named summoning feature and inactive toggle. Checked saved unit continuity, physical slot identities, marks, inventory counts and attack references.; Inspected the structured results of the three current DATA sessions. The clean and TRE comparisons took 424 and 520 seconds of launch time respectively. The separate TRE effects control took 207 seconds. All eight launches report PASS and all three transactions report verified restoration.; Evaluated the two extracted PowerShell admission and identity functions in memory with a simulated fixture digest. The 18 named positive and negative cases behaved as expected, including five malformed flag values. A recipe with a second harness request argument was also accepted.; Reconciled restoration fields for all seven historical DATA and OLD LAPTOP sessions, including the three previously omitted DATA failures.
- **Source inspection only:** Traced command-line request selection, pre-load behavior, expectMods semantics, continuation after a failed launch, fixture staging and transaction completion. The unsafe load paths were not exercised with Kingmaker.; Verified that 6984736b8 and the candidate share harness tree e79bb1feb81646998da7a80f1422481756b18b9c and that the intervening changes are confined to the handoff and evidence.
- **Required gaps:** R1-F5 remains open because the effective harness request and the provenance of a written save are not fully guarded before loading.; R1-F6 remains open for reproducible development-candidate invocation details and inconsistent historical package reporting.; R2-F1 concerns the newly introduced misdescription of the TRE bonus control's save sequence.
- **Limitations:** The foreground developer transcript was withheld. The complete reported 324-check offline run and its timing relative to live use could not be independently confirmed. The reviewer exercised the relevant pure predicates with simulated digest input only.; Native findings are based on the supplied structured observations and recorded hashes. No game, build, installation, network or runtime workflow was run by the reviewer. Raw machine-local files and independent live PR inventories were unavailable.; The matched comparison covers one stock longsword and one native form on DATA with UMM 0.31.1. The dispel used a disclosed +100 bonus. The separate TRE control used direct removal.

#### Summary

- **Delivered behavior:** The matched DATA evidence isolates the shared failure for the tested native form and ordinary longsword. After fresh loading, physical slots are inactive while the marked weapons remain present. All three transformed actors attack with WeaponEmptyHand for 1d3 in both profiles. Unsaved, continuing and unchanged controls attack with their own longswords for 1d8. Switching sets restores the effective weapon. The separate TRE observations show the dependent bonuses returning and the pistol choice becoming available again in its off state. No gameplay change was made.
- **Scope reviewed:** Round-two repairs to native observation, live item identity, matched session recipes, product omission, offline safety checks and evidence reporting. Adjacent paths inspected include harness request selection, main-menu save loading, mod identity capture, written-save resolution, isolated profile handling, transaction restoration, development package admission and the existing six-character weapon-bonus control. No reviewer worktrees were created or remain.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Decide whether the shared engine failure warrants a separately authorized equipment workaround or broader form coverage.; Merge and release decisions remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d439-cc59-73b2-9c5f-caa6d4d1b6f1`, duration 691.6s, response sha256 `537c2ab0ee8e67c32cd14a9267a8769a9629bc32bdd3b9cb595068b2f20f457b`, request `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r02-6b4f02`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "38d2fffc85e25a1b5d492618c405384dac85a276",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The matched native comparison supports the EXTERNAL disposition for the tested longsword and form. The product-omission guard still permits an unverified save to be loaded, and the handoff needs corrections to its execution record.\n\n## Continuation for Claude\n\nPreserve the successful paired observations and the separate TRE control. Close the remaining omission-mode paths so the harness can consume only the authorized request and a save from a verified clean writer. Demonstrate refusal with focused offline checks. Reconcile the handoff with the recorded save sequence and package identities, and supply the missing guarded invocation arguments. Keep the work within S02-A. No gameplay repair or broad qualification is requested. Follow the existing validation policy for any changed observer or fixture and retain the original run identities.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, mission SHA-256, repair diff, harness source-tree identity and controller gate-log SHA-256. Git diff whitespace checks passed.",
      "The controller receipt confirms production compilation and 3,627 completed tests at 38d2fffc85e25a1b5d492618c405384dac85a276 in 249.8 seconds, with zero failures and one explicitly inapplicable symbolic-link test.",
      "Independently compared all 108 paired native state records and 12 paired attacks in the supplied DATA evidence. Reproduced 44 equal states and 64 states differing only in the named summoning feature and inactive toggle. Checked saved unit continuity, physical slot identities, marks, inventory counts and attack references.",
      "Inspected the structured results of the three current DATA sessions. The clean and TRE comparisons took 424 and 520 seconds of launch time respectively. The separate TRE effects control took 207 seconds. All eight launches report PASS and all three transactions report verified restoration.",
      "Evaluated the two extracted PowerShell admission and identity functions in memory with a simulated fixture digest. The 18 named positive and negative cases behaved as expected, including five malformed flag values. A recipe with a second harness request argument was also accepted.",
      "Reconciled restoration fields for all seven historical DATA and OLD LAPTOP sessions, including the three previously omitted DATA failures."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript guide, prior findings, controller receipt and gate log.",
      "The complete repair diff and the affected full-feature changes to HarnessRunner, SavedFormProbe, the session runner, admission helpers, safety tests and both longsword recipes.",
      "The native evidence JSON, handoff, original WeaponBonusSavedFormProbe and its TRE-only recipe, loader identity capture, profile isolation, harness request selection and session transaction verdict logic.",
      "Commit history for the updated master, #329 and the transition from executable commit 6984736b8 to the reviewed documentation and evidence commit."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The complete reported 324-check offline run and its timing relative to live use could not be independently confirmed. The reviewer exercised the relevant pure predicates with simulated digest input only.",
      "Native findings are based on the supplied structured observations and recorded hashes. No game, build, installation, network or runtime workflow was run by the reviewer. Raw machine-local files and independent live PR inventories were unavailable.",
      "The matched comparison covers one stock longsword and one native form on DATA with UMM 0.31.1. The dispel used a disclosed +100 bonus. The separate TRE control used direct removal."
    ],
    "required_gaps": [
      "R1-F5 remains open because the effective harness request and the provenance of a written save are not fully guarded before loading.",
      "R1-F6 remains open for reproducible development-candidate invocation details and inconsistent historical package reporting.",
      "R2-F1 concerns the newly introduced misdescription of the TRE bonus control's save sequence."
    ],
    "source_inspection_only": [
      "Traced command-line request selection, pre-load behavior, expectMods semantics, continuation after a failed launch, fixture staging and transaction completion. The unsafe load paths were not exercised with Kingmaker.",
      "Verified that 6984736b8 and the candidate share harness tree e79bb1feb81646998da7a80f1422481756b18b9c and that the intervening changes are confined to the handoff and evidence."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "Test-LcProductOmission validates the declared harness object but ignores gameArguments. The runner appends those arguments after its own request, and HarnessMain selects the last matching request. A second request therefore replaces the validated profile and save. Separately, the guard treats a prior saveGame label as sufficient authority for a written save. The runner continues to the next launch even when the writer's identity failed. The required expectMods match checks that the harness is active, without excluding additional active mods.",
      "basis": {
        "consequence": "A product-free launch can consume an existing mod-dependent save or reload a save whose writer was contaminated or unverified. The later failure verdict cannot prevent that load.",
        "evidence": "The extracted admission function returned true for the clean recipe with a second harness request argument. Invoke-LoaderCompatSession.ps1:307-309 appends it, HarnessMain.cs:27-31 selects the last request, and HarnessRunner.cs:124-158 loads it before steps. LoaderCompat.Common.ps1:703-705 authorizes written labels during preflight. Invoke-LoaderCompatSession.ps1:292-296, 368-369 and 462-466 resolve the file and continue after a failed identity check. Historical DATA runs 20261231T205003Z and 20261231T221027Z both recorded a completed saveGame step with TRE unexpectedly active.",
        "kind": "protected_guarantee",
        "origin": "new_evidence",
        "origin_rationale": "The repair introduced the admission predicate and supplied previously missing contaminated-writer records. Together they expose a remaining failure of the same safe-save obligation from R1-F5.",
        "reference": "instruction:AGENTS.md,guarantee:safety,evidence:source:scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:684-707,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:18315",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly forbids removing a required mod from an existing save. The new mode must establish which request and save will actually be consumed before loading.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only the runner-owned request may select the isolated profile and save. A written save must come from a confirmed clean writer before a product-free reader can use it.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/compatibility/loader-compat/LoaderCompat.Common.ps1",
        "line": 696
      },
      "priority": "P1",
      "requested_correction": "Prevent omission-mode launch arguments from replacing the guarded request. Require confirmed clean writer identity and successful save completion before admitting a dependent reload. Withhold that reload on missing or unexpected identity. Preserve ordinary product-required sessions and restoration behavior.",
      "requested_evidence": "Focused offline checks showing that a competing request is refused before launch, a contaminated or unidentified writer cannot authorize a reload even when its named file exists, and a verified clean writer still permits the intended reader.",
      "title": "Product omission can still load a different or unverified save",
      "trigger": "Supply an additional harness request through gameArguments, or complete the named save in a writer that subsequently fails its in-process mod identity check."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "The separate ownership inventories and previously omitted failure records are now present. However, the handoff lists OLD LAPTOP run 53086969362 as package 0.0.222 and DATA run 20270101T134055Z as having no package. Both structured records identify admitted development packages at 0.0.223. The current development sessions also omit the actual CandidateDevelopmentPurpose argument from the supplied execution record.",
      "basis": {
        "consequence": "The historical table attributes runs to the wrong package boundary. The documented current session arguments are insufficient to repeat admission of the identified development package through the guarded runner.",
        "evidence": "The evidence JSON at lines 18626-18638 and 18921-18933 identifies 0.0.223 packages produced by a2078b545. Lines 19035-19040 bind the latter harness to laptop job 53086969362. The new runs identify development mode and hashes but omit the purpose. RuntimeHarness.Common.ps1:386-397 and DevelopmentCandidate.Common.ps1:6-18 require the matching development purpose for admission.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The expanded run ledger and new development-candidate records reveal the remaining discrepancies against the original reproducibility and reporting requirement.",
        "reference": "mission,exit:2,exit:3,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:8491-8513,evidence:source:evidence/known-issues/s02-a-saved-form-weapon.json:18315",
        "related_to": []
      },
      "blocking_rationale": "The mission requires accurate artifact identities and actual commands or equivalent reproducible arguments. This was also expressly requested in R1-F6.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Distinguish the admitted package from whether its product was active, and provide the guarded arguments needed to reproduce the recorded development runs.",
      "id": "R1-F6",
      "location": {
        "file": "docs/KNOWN-ISSUE-S02-A-HANDOFF.md",
        "line": 84
      },
      "priority": "P2",
      "requested_correction": "Reconcile the two historical package entries with the structured records. Provide sanitized guarded commands or equivalent arguments for the current executions, including the development purpose. Qualify any unavailable historical invocation detail.",
      "requested_evidence": "A corrected run ledger consistent with the existing package hashes and harness identities, plus the actual development-purpose value and session invocation parameters. Existing records should suffice.",
      "title": "The execution ledger still misidentifies packages and omits a required admission argument",
      "trigger": "Reconcile the historical package column or attempt to reproduce the new DATA sessions using the reported guarded arguments."
    },
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "The new handoff says the TRE bonuses and pistol choice are present without a save in between. The cited six-character session actually saves wbsf1 and then continues in the writer process. Its second process loads that save. Only the separate stock-longsword sessions have a never-saved branch.",
      "basis": {
        "consequence": "The handoff credits the TRE-specific control with an unobserved no-save comparison and obscures the distinction between saving and reloading that the mission requires.",
        "evidence": "The TRE control recipe at weapon-bonus-saved-form-alone.json:35-46 orders saveGame before weaponBonusSavedFormKeepPlaying. The recorded steps at evidence/known-issues/s02-a-saved-form-weapon.json:17177-17186 and the state at 17385 confirm that sequence.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-two handoff added this description of the newly supplied TRE control. The underlying observations correctly distinguish the writer and reader.",
        "reference": "file:docs/KNOWN-ISSUE-S02-A-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "No-save and save-and-continue are separate required investigative conditions. The owner-facing evidence must identify which one supports each conclusion.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Describe the TRE-specific comparison as saving and continuing versus saving and freshly loading. Bound never-saved attack proof to the stock-longsword comparison.",
      "id": "R2-F1",
      "location": {
        "file": "docs/KNOWN-ISSUE-S02-A-HANDOFF.md",
        "line": 46
      },
      "priority": "P2",
      "requested_correction": "Correct the control description to say that the bonuses and selection remain present after saving and continuing without reloading. Preserve the distinction from the never-saved longsword branch.",
      "requested_evidence": "A handoff description that agrees with the existing wbsf1 steps and observations. No additional TRE control run is needed for this wording correction.",
      "title": "The handoff describes the saved TRE control as a no-save comparison",
      "trigger": "Read the TRE-specific bonus and pistol conclusions against the recorded six-character session."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The probe now records named features, buffs, ability availability, toggle state, modifiers and weapon-derived statistics. Independent comparison confirmed the reported 44 equal and 64 differing states. The extra summoning entries also occur on the unchanged actor. The separate TRE control records bonus and pistol-state loss and recovery. Its new handoff wording is assessed separately in R2-F1."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "Both three-launch DATA comparisons use UMM 0.31.1, the same 0.0.223 package and harness built from 6984736b8. The executable tree is unchanged at the candidate. Active mods, productLoaded values, attack observations and restoration records support the matched comparison."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The third launch in each profile records four actual longsword attacks without an intervening save. Dispel and direct removal have same-frame and three-frame observations. Genuine expiry was recorded after 40 seconds in the unsaved and continuing branches and 38.1 or 38.3 seconds after reload. The forced dispel bonus is disclosed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Live physical slot occupants, tracked-object comparisons, attack-object references and distinct saved acquisition-time marks are recorded. The supplied rows preserve each actor's mark across loading, maintain four swords and distinguish process-local object identities from saved identity evidence."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The strict boolean handling, pinned fixture, restricted operations and ordinary-session checks address the original direct admission cases. The effective request can still differ from the validated request, and a rejected writer can still feed a dependent reload. These leave the original save-safety obligation open."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The intake and handoff inventories now distinguish #329's landing, and all three previously missing DATA failures have run identities, durations and verified restoration summaries. The execution record remains incomplete for guarded reproduction and contains two historical package discrepancies."
    }
  ],
  "request_id": "kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r02-6b4f02",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The matched DATA evidence isolates the shared failure for the tested native form and ordinary longsword. After fresh loading, physical slots are inactive while the marked weapons remain present. All three transformed actors attack with WeaponEmptyHand for 1d3 in both profiles. Unsaved, continuing and unchanged controls attack with their own longswords for 1d8. Switching sets restores the effective weapon. The separate TRE observations show the dependent bonuses returning and the pistol choice becoming available again in its off state. No gameplay change was made.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether the shared engine failure warrants a separately authorized equipment workaround or broader form coverage.",
      "Merge and release decisions remain with Howie."
    ],
    "scope_reviewed": "Round-two repairs to native observation, live item identity, matched session recipes, product omission, offline safety checks and evidence reporting. Adjacent paths inspected include harness request selection, main-menu save loading, mod identity capture, written-save resolution, isolated profile handling, transaction restoration, development package admission and the existing six-character weapon-bonus control. No reviewer worktrees were created or remain.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
