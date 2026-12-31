<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r08-review part=1/1 sha256=9f5a97ebd551ad8680cd55b1856eef22481a9fadd07c4481b54870a106c0e1c1 -->
### Codex GPT-6.3 Astra — review — round 8 — candidate `81f0376b3b`

**Decision:** `changes_required` — R4-F1 is fixed. Two installation-protection defects remain in the feature, and the updated handoff overstates the focused gate's compilation coverage. The handoff acknowledges both installation risks, but the affected routes remain executable. No enrolled owner amendment withdraws the protection requirement.

Continuation for Claude

Keep the PR in draft. The protected profile runner must preserve intervening owner edits and prevent a subsequent run from accepting settings left behind by an unsuccessful restoration. Establish those properties with isolated failure and re-entry checks, or refuse the affected routes before mutation until they are safe. Correct the focused-gate description using the existing receipt. Preserve the verified fixture isolation repair and independent cleanup of the installation. Respect the existing stop and validation limits. This review grants no additional work budget, installed-game access, live remediation, packaging, merge or release authority.

#### Findings

**R8-F1** · P1 · defect · blocks readiness — Configuration restoration can overwrite edits made between leases
- Location: `scripts/compatibility/OwnerConfiguration.Common.ps1:54`; acceptance: —
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,guarantee:data_loss,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md; origin: earlier_omission (Earlier reviews checked scenario admission, coordination-root selection and restoration failures. They missed the interval between two valid ownership acquisitions. This is material now because the newly protected public routes can erase owner data despite passing those checks. The new warning in the handoff does not disable the routes.); continues R3-F1
- Consequence: A legitimate change to display settings or UMM configuration can be silently lost, even when the requested profile never starts a game. Verification can subsequently report that the obsolete snapshot was restored exactly.
- Evidence: OwnerConfiguration.Common.ps1 lines 49–64 release the intake lease and can complete the UMM receipt on an intake-recording failure. RuntimeCoordination.Common.ps1 lines 190–192 remove the completed lease's lock. Invoke-KingmakerCompatibilityProfile.ps1 lines 415–428 enter the profile separately. CompatibilityProfile.Common.ps1 line 452 acquires its lock after resolution. Invoke-KingmakerCompatibilityProfile.ps1 lines 735–743 perform configuration completion outside the entered-profile guard. OwnerConfiguration.Common.ps1 lines 70–85 and UmmParams.Common.ps1 lines 154–165 restore differing values. The existing failed-entry and held-lock tests do not introduce an edit between acquisitions.
- Trigger: A valid protected request such as disposable-bodyguard-feats takes its intake. Another writer changes Params.xml or the game settings after the intake lease is released and before the profile obtains its lock. Profile entry then succeeds or fails.
- Expected: The authoritative intake remains protected through staging and cleanup, or the runner revalidates it under actual profile ownership before mutation and preserves any intervening changes on every failure path.
- Actual: Enter-KmgOwnerConfigurationProtection releases its runtime lease immediately after reading the registry and backing up Params.xml. Profile resolution and acquisition of the compatibility lock happen afterward. Neither intake is revalidated under that lock. The runner invokes configuration completion even when profile entry failed, and the restoration helpers can overwrite newer values using the earlier snapshot.
- Why it blocks / does not: Exact restoration requires authority over the state being restored. The current implementation can replace edits made outside its ownership, violating the installation-protection guarantee.
- Requested correction: Maintain continuous ownership or revalidate both configuration components before staging under the compatibility lock. Ensure failed entry, intake-recording errors and restoration retries cannot overwrite changes the run never owned. Account for any additional settings snapshot used by a mixed selection. Refusing the affected routes before mutation is a safe interim alternative.
- Requested evidence: Use redirected temporary configuration and registry fixtures to introduce an independent edit between intake and profile entry. Cover successful entry attempts and failed entry. Demonstrate that competing ownership is refused or that the request aborts without overwriting either newer value. Retain the normal restoration and held-lock controls.

**R8-F2** · P1 · defect · blocks readiness — A failed registry restore can become the next run's baseline
- Location: `scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:774`; acceptance: —
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,guarantee:false_readiness,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md; origin: earlier_omission (Previous failure checks established that the first request fails and independent cleanup continues. They did not establish safe admission after a persistent write failure with readable settings. This omission permits false restoration assurance on subsequent runs and requires correction before these newly admitted routes are ready.); continues R3-F1
- Consequence: A later run can report successful exact restoration while retaining settings introduced by an earlier failed run. The original owner configuration remains unrecovered without an admission guard directing the operator to that recovery obligation.
- Evidence: OwnerConfiguration.Common.ps1 lines 49–60 and 92–104 capture the intake and handle registry failure independently. UmmParams.Common.ps1 lines 55–58, 85–88 and 165–170 implement pending admission only for UMM receipts. CompatibilityProfile.Common.ps1 lines 626–629 release the restored Mods transaction. Invoke-KingmakerCompatibilityProfile.ps1 lines 739–782 retry and throw without persisting a registry recovery obligation. Test-OwnerConfigurationProtection.ps1 lines 188–195 check the failed request and independent cleanup, then reset the case. The existing registry fault also prevents a normal flat-key read and does not exercise readable changed state on re-entry.
- Trigger: A protected game run changes a registry value. Both restoration attempts encounter a write failure while the key remains readable. The UMM and Mods restorations succeed, and another protected request follows before the original settings are recovered.
- Expected: An unresolved registry restoration survives process exit and blocks another protected run before staging until recovery against the original intake is verified. Independent UMM and Mods cleanup still completes.
- Actual: A persistent registry restoration failure is reported in memory and the original intake remains on disk. Independent Params.xml restoration can mark its receipt restored, and Mods restoration can mark the compatibility transaction restored and release its lock. A failed registry retry leaves no pending state consulted by the next protected request. A readable changed key is accepted as a new intake.
- Why it blocks / does not: Reporting the first failure does not protect the original intake across later invocations. The next request can proceed while a required owner restoration remains outstanding.
- Requested correction: Persist an outstanding registry restoration obligation linked to the original intake and enforce it during admission. Clear it only after verified recovery. Preserve independent cleanup and the original failure information. Alternatively, refuse the affected routes before mutation until that protection exists.
- Requested evidence: In an isolated fixture, leave a changed flat key readable while injecting write failure through both restoration attempts. Show that Params.xml and Mods return, the first run fails, the intake survives and a second invocation refuses before staging even after the write fault clears. Demonstrate admission after verified recovery.

**R8-F3** · P2 · required_gap · blocks readiness — The handoff credits the focused gate with compiling the complete loader harness
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:244`; acceptance: —
- Basis: `regression` — file:docs/TABLETOP-PERFORMANCE-HANDOFF.md; origin: repair_regression (The round-eight repair added this specific gate description to the handoff. It conflicts with the candidate-bound receipt and the checkpoint requirement to report validation scope and limits accurately.)
- Consequence: A reader can mistake a green focused gate for compilation coverage of the changed loader harness. The gate can succeed despite a compilation failure in a native probe adapter excluded from the domain project.
- Evidence: The candidate-bound gate log records the production DLL, domain executable and 16 selected tests. scripts/Invoke-KmgGate.ps1 lines 87–104 select production compilation and focused domain tests. KingmakerGunslinger.DomainTests.csproj links FrameRecord.cs and ProbeLifecycle.cs at lines 555 and 684, among selected helpers. FirearmIdentityProbe.cs, DualPistolQuickDrawProbe.cs and WorkCostProbe.cs are outside that build. scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 lines 32–37 provide the separate harness build.
- Trigger: A reviewer uses the updated handoff to determine whether the candidate's changed native probe adapters were compiled by the recorded loader-compat gate.
- Expected: The handoff accurately identifies production compilation and the selected domain tests, with any separately compiled loader harness attributed to its actual build and source.
- Actual: The newly added handoff text states that the focused gate compiles the mod and the harness. Its receipt records compilation of KingmakerGunslinger.dll and KingmakerGunslinger.DomainTests.exe. The domain project links selected harness helpers and omits the complete loader harness and its changed native probe adapters.
- Why it blocks / does not: The final checkpoint explicitly requires honest reporting of executed verification. This is a factual overstatement of what compiled, affecting interpretation of the subsequent harness changes.
- Requested correction: Correct the gate description to distinguish the selected harness-related domain tests from building the complete loader harness. Preserve the separate attribution of historical harness builds and the two PowerShell fixtures.
- Requested evidence: Match the corrected text to the existing candidate-bound gate receipt and project inputs. This reporting correction requires no additional harness build or native run.

#### Prior finding assessments

- **R4-F1** — `fix_verified` — Test-OwnerConfigurationProtection.ps1 now opens its own child scope at line 15 around the substitute at line 38 and all dependent work. The top level validates arguments without binding a caller variable. Both normal return and injected failure unwind the child scope. Test-OwnerConfigurationFixtureCleanup.ps1 lines 80–113 invoke the actual file-backed block with -NoNewScope, verify the intended outcome before leaving the retained caller, check command resolution and controlled PID 900001 through the production guard, and cover a caller-local substitute over a global one. Direct, dot-source and malformed-argument controls remain. The independent reduced PowerShell model corroborated the scope behavior. The full fixture execution counts remain developer-reported.

#### Evidence assessment

- **Inspected:** The enrolled Review 3 mission, repository instructions, validation policy, review workflow, developer report, transcript guide, gate evidence, prior findings ledger and full feature diff, including the five-file round-eight repair.; The bt-fix-327 native extracts, restoration receipts, provider and artifact identities, historical performance evidence, time ledger and updated handoff. The five scenarios cover six DATA launches from d11cb3c0e.; Product source identity across the earlier offline checkpoint, d11cb3c0e and this candidate. The product tree is unchanged across those revisions. The harness and supporting scripts changed after the native runs.
- **Executed verification:** Confirmed the detached candidate, merge base and mission identity. The feature diff whitespace check passed.; Verified the controller's focused gate receipt and matching log SHA-256 at 81f0376b3b52a90c9a112ff970ef6865f6fa52ef. DATA compiled production and ran 16 of 3,611 registered domain tests with filter loader-compat. All 16 passed in a 5.9-second gate, with the worktree unchanged.; Exercised a reduced in-memory PowerShell 5.1 scope model on DATA. The previous retained-scope pattern hid the controlled process after return and exception. The explicit child scope preserved command resolution and detection of PID 900001 on both paths. The model also checked caller-local substitution and refusal controls.; Recomputed the four shot/payment pairs and nested sword result from the committed DATA observations. Checked the ownership step and cleanup records, 33 pause samples, Acadamae slot observations, mounted controls, cartridge and Spellstrike results, and the 27-case table against their recorded build identities.
- **Source inspection only:** The explicit fixture scope, retained-caller regression tests, temporary-resource cleanup, production process guard and argument refusals.; Compatibility profile admission, canonical state-root checks, runtime lease transitions, failed entry, registry restoration, UMM receipt handling, independent Mods restoration and retry behavior.; Pistol setup cleanup, walking-window cutoff and endpoint observations, nested membership, hand legality, Acadamae resolution, mounted scenario definitions and adjacent runtime observers.
- **Required gaps:** The protected runner can overwrite configuration changes made between intake and profile ownership, including after failed entry.; An unsuccessful registry restoration can leave the next protected run free to adopt the changed settings as its baseline.; The handoff incorrectly attributes compilation of the complete loader harness to the focused gate.
- **Limitations:** The foreground developer transcript is withheld. The reported 49-check protection run, 49-check cleanup run and previous-code failure demonstrations have no independent execution logs in the supplied transcript. The PowerShell model was narrower than the complete fixtures.; The read-only review did not build, execute the repository fixtures, launch Kingmaker, access the installation or inspect private raw receipts. Native conclusions are limited to committed observations and their stated provenance. No laptop verification was performed.; The installed Acadamae records support unchanged saves through adjacent snapshots and restoration of the recorded installation components. They also disclose a changed UMM log and two Unity registry values. Later observations cannot establish the current machine state or who restored earlier discrepancies.; The original DATA block reached 1,836 seconds including restoration, 36 seconds over its allocation. The ledger distinguishes later measured and estimated work. The current correction reports 95.3 seconds before the verified 5.9-second gate. No additional validation allowance is inferred.; The complete domain suite was not rerun at this candidate. Timing remains attributable to bt-fix-325. The later harness changes have no corresponding new native execution in the supplied evidence.

#### Summary

- **Delivered behavior:** The committed bt-fix-327 DATA records support the five requested scenario results, including the four ownership pairs, resolved nested sword attack, legal and refused hand edits, sampled pause behavior, ordinary Acadamae casting and slot spending, held rider with free mount, cartridge switching and Spellstrike. The updated table and receipts distinguish historical builds and disclose restoration exceptions. The fixture isolation repair resolves R4-F1. The installation runner still has two unsafe restoration paths.
- **Scope reviewed:** Reviewed the complete feature diff and round-eight correction against Review 3. Adjacent paths included firearm setup and lifecycle cleanup, held-hand and nested strike legality, Acadamae slot resolution, mounted guard recipes, movement timing, profile admission and mixed selections, runtime ownership, failed entry, UMM receipts, registry and Mods cleanup, restoration retries, retained PowerShell callers, production process guards and focused-gate compilation inputs.
- **Pending later-phase work:** none
- **Unresolved questions:** The current state and recovery history of the earlier live configuration discrepancies cannot be established from the supplied historical snapshots.; Native departure from the tentacle field, actual wasp contact, map and gamepad behavior, scaled menus, Favored Class and human visual checks remain outside the recorded native observations. No improvement in the recurring hitch has been established.
- **Remaining owner review:** Review the disclosed validation overrun, installation discrepancies and any further work authorization. The recorded recommendation for a separate correction does not amend this enrolled checkpoint.; Decide whether to authorize future frozen-byte timing, optional elemental scenarios and other deferred native checks. Human visual acceptance remains separate.; Decide integration with current master, merge and release independently. Keep PR #329 in draft pending resolution.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c32f-ce80-71d2-9052-3c7970c02f80`, duration 645.5s, response sha256 `8b72f92b7e5adc8bfba5b9bfc5d8e30814805e2f4758102359be2581f08f4456`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r08-66fa2c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "81f0376b3b52a90c9a112ff970ef6865f6fa52ef",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "R4-F1 is fixed. Two installation-protection defects remain in the feature, and the updated handoff overstates the focused gate's compilation coverage. The handoff acknowledges both installation risks, but the affected routes remain executable. No enrolled owner amendment withdraws the protection requirement.\n\nContinuation for Claude\n\nKeep the PR in draft. The protected profile runner must preserve intervening owner edits and prevent a subsequent run from accepting settings left behind by an unsuccessful restoration. Establish those properties with isolated failure and re-entry checks, or refuse the affected routes before mutation until they are safe. Correct the focused-gate description using the existing receipt. Preserve the verified fixture isolation repair and independent cleanup of the installation. Respect the existing stop and validation limits. This review grants no additional work budget, installed-game access, live remediation, packaging, merge or release authority.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached candidate, merge base and mission identity. The feature diff whitespace check passed.",
      "Verified the controller's focused gate receipt and matching log SHA-256 at 81f0376b3b52a90c9a112ff970ef6865f6fa52ef. DATA compiled production and ran 16 of 3,611 registered domain tests with filter loader-compat. All 16 passed in a 5.9-second gate, with the worktree unchanged.",
      "Exercised a reduced in-memory PowerShell 5.1 scope model on DATA. The previous retained-scope pattern hid the controlled process after return and exception. The explicit child scope preserved command resolution and detection of PID 900001 on both paths. The model also checked caller-local substitution and refusal controls.",
      "Recomputed the four shot/payment pairs and nested sword result from the committed DATA observations. Checked the ownership step and cleanup records, 33 pause samples, Acadamae slot observations, mounted controls, cartridge and Spellstrike results, and the 27-case table against their recorded build identities."
    ],
    "inspected": [
      "The enrolled Review 3 mission, repository instructions, validation policy, review workflow, developer report, transcript guide, gate evidence, prior findings ledger and full feature diff, including the five-file round-eight repair.",
      "The bt-fix-327 native extracts, restoration receipts, provider and artifact identities, historical performance evidence, time ledger and updated handoff. The five scenarios cover six DATA launches from d11cb3c0e.",
      "Product source identity across the earlier offline checkpoint, d11cb3c0e and this candidate. The product tree is unchanged across those revisions. The harness and supporting scripts changed after the native runs."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The reported 49-check protection run, 49-check cleanup run and previous-code failure demonstrations have no independent execution logs in the supplied transcript. The PowerShell model was narrower than the complete fixtures.",
      "The read-only review did not build, execute the repository fixtures, launch Kingmaker, access the installation or inspect private raw receipts. Native conclusions are limited to committed observations and their stated provenance. No laptop verification was performed.",
      "The installed Acadamae records support unchanged saves through adjacent snapshots and restoration of the recorded installation components. They also disclose a changed UMM log and two Unity registry values. Later observations cannot establish the current machine state or who restored earlier discrepancies.",
      "The original DATA block reached 1,836 seconds including restoration, 36 seconds over its allocation. The ledger distinguishes later measured and estimated work. The current correction reports 95.3 seconds before the verified 5.9-second gate. No additional validation allowance is inferred.",
      "The complete domain suite was not rerun at this candidate. Timing remains attributable to bt-fix-325. The later harness changes have no corresponding new native execution in the supplied evidence."
    ],
    "required_gaps": [
      "The protected runner can overwrite configuration changes made between intake and profile ownership, including after failed entry.",
      "An unsuccessful registry restoration can leave the next protected run free to adopt the changed settings as its baseline.",
      "The handoff incorrectly attributes compilation of the complete loader harness to the focused gate."
    ],
    "source_inspection_only": [
      "The explicit fixture scope, retained-caller regression tests, temporary-resource cleanup, production process guard and argument refusals.",
      "Compatibility profile admission, canonical state-root checks, runtime lease transitions, failed entry, registry restoration, UMM receipt handling, independent Mods restoration and retry behavior.",
      "Pistol setup cleanup, walking-window cutoff and endpoint observations, nested membership, hand legality, Acadamae resolution, mounted scenario definitions and adjacent runtime observers."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "Enter-KmgOwnerConfigurationProtection releases its runtime lease immediately after reading the registry and backing up Params.xml. Profile resolution and acquisition of the compatibility lock happen afterward. Neither intake is revalidated under that lock. The runner invokes configuration completion even when profile entry failed, and the restoration helpers can overwrite newer values using the earlier snapshot.",
      "basis": {
        "consequence": "A legitimate change to display settings or UMM configuration can be silently lost, even when the requested profile never starts a game. Verification can subsequently report that the obsolete snapshot was restored exactly.",
        "evidence": "OwnerConfiguration.Common.ps1 lines 49\u201364 release the intake lease and can complete the UMM receipt on an intake-recording failure. RuntimeCoordination.Common.ps1 lines 190\u2013192 remove the completed lease's lock. Invoke-KingmakerCompatibilityProfile.ps1 lines 415\u2013428 enter the profile separately. CompatibilityProfile.Common.ps1 line 452 acquires its lock after resolution. Invoke-KingmakerCompatibilityProfile.ps1 lines 735\u2013743 perform configuration completion outside the entered-profile guard. OwnerConfiguration.Common.ps1 lines 70\u201385 and UmmParams.Common.ps1 lines 154\u2013165 restore differing values. The existing failed-entry and held-lock tests do not introduce an edit between acquisitions.",
        "kind": "protected_guarantee",
        "origin": "earlier_omission",
        "origin_rationale": "Earlier reviews checked scenario admission, coordination-root selection and restoration failures. They missed the interval between two valid ownership acquisitions. This is material now because the newly protected public routes can erase owner data despite passing those checks. The new warning in the handoff does not disable the routes.",
        "reference": "guarantee:unsafe_restoration,guarantee:data_loss,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md",
        "related_to": [
          "R3-F1"
        ]
      },
      "blocking_rationale": "Exact restoration requires authority over the state being restored. The current implementation can replace edits made outside its ownership, violating the installation-protection guarantee.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The authoritative intake remains protected through staging and cleanup, or the runner revalidates it under actual profile ownership before mutation and preserves any intervening changes on every failure path.",
      "id": "R8-F1",
      "location": {
        "file": "scripts/compatibility/OwnerConfiguration.Common.ps1",
        "line": 54
      },
      "priority": "P1",
      "requested_correction": "Maintain continuous ownership or revalidate both configuration components before staging under the compatibility lock. Ensure failed entry, intake-recording errors and restoration retries cannot overwrite changes the run never owned. Account for any additional settings snapshot used by a mixed selection. Refusing the affected routes before mutation is a safe interim alternative.",
      "requested_evidence": "Use redirected temporary configuration and registry fixtures to introduce an independent edit between intake and profile entry. Cover successful entry attempts and failed entry. Demonstrate that competing ownership is refused or that the request aborts without overwriting either newer value. Retain the normal restoration and held-lock controls.",
      "title": "Configuration restoration can overwrite edits made between leases",
      "trigger": "A valid protected request such as disposable-bodyguard-feats takes its intake. Another writer changes Params.xml or the game settings after the intake lease is released and before the profile obtains its lock. Profile entry then succeeds or fails."
    },
    {
      "acceptance_ids": [],
      "actual": "A persistent registry restoration failure is reported in memory and the original intake remains on disk. Independent Params.xml restoration can mark its receipt restored, and Mods restoration can mark the compatibility transaction restored and release its lock. A failed registry retry leaves no pending state consulted by the next protected request. A readable changed key is accepted as a new intake.",
      "basis": {
        "consequence": "A later run can report successful exact restoration while retaining settings introduced by an earlier failed run. The original owner configuration remains unrecovered without an admission guard directing the operator to that recovery obligation.",
        "evidence": "OwnerConfiguration.Common.ps1 lines 49\u201360 and 92\u2013104 capture the intake and handle registry failure independently. UmmParams.Common.ps1 lines 55\u201358, 85\u201388 and 165\u2013170 implement pending admission only for UMM receipts. CompatibilityProfile.Common.ps1 lines 626\u2013629 release the restored Mods transaction. Invoke-KingmakerCompatibilityProfile.ps1 lines 739\u2013782 retry and throw without persisting a registry recovery obligation. Test-OwnerConfigurationProtection.ps1 lines 188\u2013195 check the failed request and independent cleanup, then reset the case. The existing registry fault also prevents a normal flat-key read and does not exercise readable changed state on re-entry.",
        "kind": "protected_guarantee",
        "origin": "earlier_omission",
        "origin_rationale": "Previous failure checks established that the first request fails and independent cleanup continues. They did not establish safe admission after a persistent write failure with readable settings. This omission permits false restoration assurance on subsequent runs and requires correction before these newly admitted routes are ready.",
        "reference": "guarantee:unsafe_restoration,guarantee:false_readiness,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md",
        "related_to": [
          "R3-F1"
        ]
      },
      "blocking_rationale": "Reporting the first failure does not protect the original intake across later invocations. The next request can proceed while a required owner restoration remains outstanding.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An unresolved registry restoration survives process exit and blocks another protected run before staging until recovery against the original intake is verified. Independent UMM and Mods cleanup still completes.",
      "id": "R8-F2",
      "location": {
        "file": "scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "line": 774
      },
      "priority": "P1",
      "requested_correction": "Persist an outstanding registry restoration obligation linked to the original intake and enforce it during admission. Clear it only after verified recovery. Preserve independent cleanup and the original failure information. Alternatively, refuse the affected routes before mutation until that protection exists.",
      "requested_evidence": "In an isolated fixture, leave a changed flat key readable while injecting write failure through both restoration attempts. Show that Params.xml and Mods return, the first run fails, the intake survives and a second invocation refuses before staging even after the write fault clears. Demonstrate admission after verified recovery.",
      "title": "A failed registry restore can become the next run's baseline",
      "trigger": "A protected game run changes a registry value. Both restoration attempts encounter a write failure while the key remains readable. The UMM and Mods restorations succeed, and another protected request follows before the original settings are recovered."
    },
    {
      "acceptance_ids": [],
      "actual": "The newly added handoff text states that the focused gate compiles the mod and the harness. Its receipt records compilation of KingmakerGunslinger.dll and KingmakerGunslinger.DomainTests.exe. The domain project links selected harness helpers and omits the complete loader harness and its changed native probe adapters.",
      "basis": {
        "consequence": "A reader can mistake a green focused gate for compilation coverage of the changed loader harness. The gate can succeed despite a compilation failure in a native probe adapter excluded from the domain project.",
        "evidence": "The candidate-bound gate log records the production DLL, domain executable and 16 selected tests. scripts/Invoke-KmgGate.ps1 lines 87\u2013104 select production compilation and focused domain tests. KingmakerGunslinger.DomainTests.csproj links FrameRecord.cs and ProbeLifecycle.cs at lines 555 and 684, among selected helpers. FirearmIdentityProbe.cs, DualPistolQuickDrawProbe.cs and WorkCostProbe.cs are outside that build. scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 lines 32\u201337 provide the separate harness build.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-eight repair added this specific gate description to the handoff. It conflicts with the candidate-bound receipt and the checkpoint requirement to report validation scope and limits accurately.",
        "reference": "file:docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint explicitly requires honest reporting of executed verification. This is a factual overstatement of what compiled, affecting interpretation of the subsequent harness changes.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff accurately identifies production compilation and the selected domain tests, with any separately compiled loader harness attributed to its actual build and source.",
      "id": "R8-F3",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 244
      },
      "priority": "P2",
      "requested_correction": "Correct the gate description to distinguish the selected harness-related domain tests from building the complete loader harness. Preserve the separate attribution of historical harness builds and the two PowerShell fixtures.",
      "requested_evidence": "Match the corrected text to the existing candidate-bound gate receipt and project inputs. This reporting correction requires no additional harness build or native run.",
      "title": "The handoff credits the focused gate with compiling the complete loader harness",
      "trigger": "A reviewer uses the updated handoff to determine whether the candidate's changed native probe adapters were compiled by the recorded loader-compat gate."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "Test-OwnerConfigurationProtection.ps1 now opens its own child scope at line 15 around the substitute at line 38 and all dependent work. The top level validates arguments without binding a caller variable. Both normal return and injected failure unwind the child scope. Test-OwnerConfigurationFixtureCleanup.ps1 lines 80\u2013113 invoke the actual file-backed block with -NoNewScope, verify the intended outcome before leaving the retained caller, check command resolution and controlled PID 900001 through the production guard, and cover a caller-local substitute over a global one. Direct, dot-source and malformed-argument controls remain. The independent reduced PowerShell model corroborated the scope behavior. The full fixture execution counts remain developer-reported."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r08-66fa2c",
  "round": 8,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The committed bt-fix-327 DATA records support the five requested scenario results, including the four ownership pairs, resolved nested sword attack, legal and refused hand edits, sampled pause behavior, ordinary Acadamae casting and slot spending, held rider with free mount, cartridge switching and Spellstrike. The updated table and receipts distinguish historical builds and disclose restoration exceptions. The fixture isolation repair resolves R4-F1. The installation runner still has two unsafe restoration paths.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the disclosed validation overrun, installation discrepancies and any further work authorization. The recorded recommendation for a separate correction does not amend this enrolled checkpoint.",
      "Decide whether to authorize future frozen-byte timing, optional elemental scenarios and other deferred native checks. Human visual acceptance remains separate.",
      "Decide integration with current master, merge and release independently. Keep PR #329 in draft pending resolution."
    ],
    "scope_reviewed": "Reviewed the complete feature diff and round-eight correction against Review 3. Adjacent paths included firearm setup and lifecycle cleanup, held-hand and nested strike legality, Acadamae slot resolution, mounted guard recipes, movement timing, profile admission and mixed selections, runtime ownership, failed entry, UMM receipts, registry and Mods cleanup, restoration retries, retained PowerShell callers, production process guards and focused-gate compilation inputs.",
    "unresolved_questions": [
      "The current state and recovery history of the earlier live configuration discrepancies cannot be established from the supplied historical snapshots.",
      "Native departure from the tentacle field, actual wasp contact, map and gamepad behavior, scaled menus, Favored Class and human visual checks remain outside the recorded native observations. No improvement in the recurring hitch has been established."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
