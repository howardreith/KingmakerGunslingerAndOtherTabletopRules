<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r03-review part=1/1 sha256=c0917e33d7b181bbec96dd87a7aa5d4958e0c9760db7a5d575dcc195d7d780c9 -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `4683099d71`

**Decision:** `changes_required` — The cleric cast, DC 15 save, flight and one-use debit are demonstrated. The checkpoint remains open because probe cleanup can report restored isolation incorrectly, a valid save can fail validation, and the new profile option can stage the wrong setting. The committed contract records also contain native component dumps that the mission requires keeping outside Git.

Continuation for Claude

Give each probe one owner for its live mutations and its cleanup result. Exercise normal completion, interruption and injected failure, including the production path that reports degraded CotW availability. Judge targeting and recovery from the actual save rolls. Preserve the matrix launcher's existing argument binding and honor every accepted spelling of the new option. Bring the player-facing targeting text and acceptance ledger into agreement with the observed casts.

Regenerate compact contract evidence from the retained records. Preserve artifact hashes, failed attempts and restoration receipts. Check exact modifier membership and obtain the native save's conditional DC fields where the current extract ends at a type name. Run the focused gate on the corrected commit and repeat only the guarded scenarios affected by product or observer changes. Keep the existing GUIDs, four source bindings and supplied art. Alternate-source gameplay, persistence, turn-based coverage and visual acceptance belong to final review.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — Normal completion can still lose a nested cleanup failure
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:484`; acceptance: TU-36
- Trigger: The nested first-turn probe reports a cleanup failure when Abandon resumes normally, or the interruption driver exits while it owns another probe.
- Expected: The containing probe releases each child exactly once and carries its cleanup failures into the final CleanupReport on every exit.
- Actual: Abandon clears abandonNested before calling nested.Release. On normal continuation it adds a failed cleanup only to problems, so ProbeSlot can record a failed test with isolationRestored=true. AbandonInterrupt also holds its outer probe only in a local while polling and can exit early without releasing it.
- Why it blocks / does not: A real nested cleanup failure can be lost from the verdict that controls whether another step may use the process.
- Requested correction: Retain ownership of each active child and retain its completed cleanup report after release. Merge genuine cleanup failures into the containing report, including on early exit from the interruption driver.
- Requested evidence: Inject a nested cleanup failure while Abandon completes normally and show the final ProbeSlot outcome has isolationRestored=false. Keep the existing interruption case and cover the driver's early exit.

**R1-F6** · P2 · evidence_gap · blocks readiness — The drift fixture bypasses the production availability report
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:191`; acceptance: TU-22, TU-27, TU-32, TU-34
- Trigger: A required CotW field is missing after menu placement and an earlier modifier append.
- Expected: The failure fixture shows the production availability result after drift alongside the restored menu, direct actions and modifier lists.
- Actual: CotwRollback catches the exception from PublishWithEngine inside the test. The recorded drift object contains the exception and graph comparison. The module still reports present for the live provider, and restoredAvailability describes the later successful re-publication.
- Why it blocks / does not: The mutation and rollback are now observed. The previously requested observation of what the product reports to the user during degradation is still missing.
- Requested correction: Exercise the production code that consumes the injected adapter exception and reports reduced compatibility. Reuse the existing graph comparison.
- Requested evidence: A focused failure result showing the missing seam, failed CotW availability and visible direct fallback on the same case. An isolated fixture is sufficient.

**R1-F7** · P2 · required_gap · blocks readiness — The acceptance ledger still overstates the tooltip and flight observations
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:240`; acceptance: TU-04, TU-18, TU-21, TU-28, TU-33, TU-36
- Trigger: Use the implementation record to decide which UI, flight and cleanup cases have already been observed.
- Expected: Each acceptance claim describes the field or behavior actually observed on the cited run.
- Actual: TU-21 still says the tooltip exposes no number, and the first-turn probe comment repeats that claim. The probe read localized strings and preview DC 16, then observed rolled DC 15. The record also attributes 15 restored brains to 115645Z, which records 14 of 14, and cites 115645Z for the earlier 105226Z run. TU-18 describes continuous movement for a minute although movement was sampled over 13 seconds and effect lifetime was measured separately.
- Why it blocks / does not: The ledger still presents an unobserved UI result and attributes measurements to the wrong run. The checkpoint requires a reliable account of what remains pending.
- Requested correction: Leave the rendered tooltip pending throughout. Correct the run ID and brain count, distinguish sampled movement from effect lifetime, and limit the transformed-channel conclusion to the identities and parents inspected.
- Requested evidence: Reconcile the text against the retained 105226Z and 115645Z records. These corrections can use the existing observations.

**R3-F1** · P2 · defect · blocks readiness — The CotW rollback probe can strand the live publication
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:180`; acceptance: TU-27, TU-32, TU-34, TU-36
- Trigger: The harness stops at the first yield after live.Rollback, or another step uses the module's publication handle after the probe completes.
- Expected: The probe preserves the published graph and its working rollback handle, or records failed isolation and stops the launch.
- Actual: CotwRollback rolls back the module's live publication and yields before re-publication. Release has no cleanup action for the affected graph. Even on success, the new publication is kept in a local variable while the module retains the original handle whose undo list was cleared.
- Why it blocks / does not: A timeout can leave four children removed and modifier lists reverted while the step reports restored isolation. A successful field comparison also misses the loss of rollback ownership.
- Requested correction: Test with isolated publication objects, or make all live mutations and their restoration owned by Release. Include temporary publications and swapped parents in that ownership.
- Requested evidence: Interrupt just after the live rollback. Show the graph and usable publication handle restored, or an unrestored verdict that prevents continuation. Verify normal completion preserves the same ownership.

**R3-F2** · P1 · required_gap · blocks readiness — The committed evidence includes native dumps while omitting a relevant DC field
- Location: `docs/evidence/turn-undead/extract_native_evidence.py:91`; acceptance: TU-01, TU-02, TU-21, TU-22, TU-36
- Trigger: Generate the review evidence from the new generic component dump.
- Expected: Git contains compact, hash-linked contract observations. The native save's relevant modifier fields are recorded explicitly.
- Actual: The extractor copies recursively dumped native components into native-runs.json and the standalone contract files. These include FX prefab links and entire foreign ability lists, including 547 entries on Improved Channel. Meanwhile every native harm save's m_ConditionalDCIncrease is serialized only as the type name ConditionalDCIncrease[]. Its contents cannot be determined from the extract.
- Why it blocks / does not: The mission's development-process appendix directs that native dumps stay outside Git. The exported volume also fails to establish whether the newly constructed Will save omits any applicable donor adjustment.
- Requested correction: Project the retained records onto the fields needed for this mission and keep the component dumps in the lab. Include the conditional DC adjustment count and any predicates and values needed to determine applicability. Preserve source hashes, run outcomes, donor identities and required modifier evidence.
- Requested evidence: Compact regenerated records for both profiles showing the required donor, immunity, DC and resistance fields. Use a targeted read for any missing adjustment field. Retain the historical failure and restoration records.

**R3-F3** · P2 · defect · blocks readiness — The new matrix option breaks positional calls and misreads accepted values
- Location: `scripts/Invoke-FeatureModuleRuntimeMatrix.ps1:9`; acceptance: TU-11, TU-30, TU-36
- Trigger: Use the previous positional timeout or pass -TurnUndead On or -TurnUndead Default.
- Expected: Existing positional calls keep their meaning and all accepted spellings select the requested Turn Undead setting.
- Actual: TurnUndead was inserted before TimeoutSeconds, so a previously valid third positional argument of 120 now fails TurnUndead validation. ValidateSet accepts On and Default, but the case-sensitive comparisons at line 90 convert both to an explicit false. The thirteen-module observation does not inspect that choice.
- Why it blocks / does not: Existing callers can fail before validation, and an accepted explicit request can silently stage the opposite feature setting.
- Requested correction: Preserve the original parameter positions and use comparisons consistent with ValidateSet when translating on, off and default.
- Requested evidence: In-memory binding cases for the old positional timeout and mixed-case On, Off and Default, with the resulting settings values. A game launch is unnecessary.

**R3-F4** · P2 · defect · blocks readiness — The action description contradicts the delivered Selective Channel rule
- Location: `src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs:215`; acceptance: TU-14, TU-16, TU-28
- Trigger: A caster with Selective Channel reads the Turn action before using it near an allied undead.
- Expected: The feat and source-action descriptions explain the all-undead default and the enemy-only rule when the caster has Selective Channel.
- Actual: The action description says every undead creature, including an allied one, can attempt a Will save. The new Selective Channel branch excludes allies before their save. Run 115645Z demonstrates precisely that difference.
- Why it blocks / does not: The action gives a player the wrong answer about whether casting beside an allied undead will affect it.
- Requested correction: Qualify the localized targeting text for Selective Channel while preserving the localization keys and verified targeting behavior.
- Requested evidence: The feat and action strings agree with both cases in the retained selective trace. Rendered UI evidence belongs to final review.

**R3-F5** · P2 · defect · blocks readiness — The native checks assume lowered Will guarantees a failed save
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:460`; acceptance: TU-16, TU-17, TU-19, TU-36
- Trigger: An included target rolls a natural 20 despite its lowered Will total.
- Expected: Eligible targets roll once and receive the effect exactly when their save fails. Excluded targets make no save. Intelligent recovery follows the recorded repeat-save result.
- Actual: The new selective step requires a fleeing buff on each included skeleton regardless of whether its save passed. It can reject a valid natural 20 or accept an erroneous buff after that success. The same assumption already produced a false failure at 115155Z when the zombie lord's successful second repeat save correctly ended the effect.
- Why it blocks / does not: The checkpoint observer can grade correct behavior as a defect and incorrect behavior as a pass. Repeating an unchanged launch until the expected rolls occur does not correct the assertion.
- Requested correction: Branch assertions on the recorded save outcome. Treat a required but unobserved outcome as incomplete fixture coverage. Recognize an early successful repeat save as recovery.
- Requested evidence: Show the reader handles eligible success, eligible failure and selective exclusion, and rejects an effect after a successful save. Re-evaluate the 115155Z trace while retaining its original verdict.

**R3-F6** · P2 · defect · blocks readiness — CotW contract checks can pass with a missing identity or unreadable registry
- Location: `tools/LoaderCompatHarness/TurnUndeadContractProbes.cs:343`; acceptance: TU-22, TU-32, TU-33, TU-34
- Trigger: One Turn identity is duplicated in place of another, or the provider's registry field cannot be resolved.
- Expected: The contract check verifies each expected identity on each applicable list and establishes that the selected provider's registry was actually read.
- Actual: DescribeCotw compares the total matching occurrences with eight. Replacing the cleric direct identity with a second cleric menu child in the retained Improved Channel list still counts eight, with only seven distinct identities. An unreadable channel_entires field is also treated as an empty registry and yields zero Turn entries without a problem.
- Why it blocks / does not: The contract check can pass a missing modifier registration or an unavailable channel inventory. The retained healthy run does contain eight distinct identities in each relevant list.
- Requested correction: Compare exact per-GUID membership, including duplicates, and distinguish an unreadable registry from a successful scan. Validate the supported source entries without fixing the total registry size at 533.
- Requested evidence: The observed lists pass. A duplicate replacing one expected identity and a missing registry each fail a focused contract-reader check.

#### Prior finding assessments

- **R1-F2** — `fix_verified` — The previously missing fields are present, including the wizard donor's Will-to-FrightenedUndead graph, undead descriptor masks, Empyreal's two Wisdom overrides, the four original resistance entries and Sun-domain bypass. The record separates four qualifying features from five of twenty plain CotW entries and identifies the extra paladin pool as unbound. R3-F2 covers the new export and inline save adjustment.
- **R1-F5** — `fix_verified` — Both writers now accept an independent Boolean, the compatibility guard accepts it, and the focused loader test passed for all-off, Turn alone, Gunslinger with Turn off and legacy settings. The newly introduced command-line binding defects are tracked separately in R3-F3.
- **R1-F6** — `fix_rejected` — The injected missing field now proves adapter rollback, direct visibility and preservation of list contents and order. The test catches the exception before the product's degraded-availability reporting path, leaving that requested observation open.
- **R1-F7** — `fix_rejected` — The historical classification header, preview and rolled DC values, and all-form CotW count are corrected. TU-21 still asserts a rendered tooltip result, and several statements in the updated run account disagree with the cited extract.
- **R2-F1** — `fix_rejected` — The interrupted outer-release path now restores the nested probe and propagates the injected failure. The normal path clears the child before retaining its cleanup result, so a nested failure can still produce a restored isolation receipt.
- **R2-F2** — `fix_verified` — Expected wrappers are resolved independently from source grants and native harm abilities. All four CotW rows show one correct membership and a hidden direct action. Removing the children flags all four sources, swapping parents flags both affected sources, and vanilla shows four visible direct actions.
- **R2-F3** — `fix_verified` — The extractor and output now identify referenceFixture.sha256AtExtraction as the digest of the lab fixture file when read. The provenance explains that each session staged its own copy.

#### Evidence assessment

- **Inspected:** Controller inputs, all seven pending findings, the mission and its appendices, AGENTS.md, the validation policy, workflow and applicable runtime and art guidance.; The 71-file feature diff and the correction delta from e054c90f4, including the Turn blueprints, classification, module lifecycle, profile writers, CotW publication, harness cleanup, session definitions, evidence extractor and acceptance ledger.; The native donor, immunity, resistance, Empyreal override and CotW holder fields, their source-record hashes, the first-turn traces and the restoration fields for all 14 admitted runs.
- **Executed verification:** The controller receipt at 4683099d7122d63d1e7130a29e112b06bc67ba66 records successful production compilation and 8 of 3,201 tests selected by turn-undead, with zero failures in 2.8 seconds.; The retained 115645Z vanilla run records a successful UnitUseAbility command, pool 6 to 5, initial Will saves at DC 15, skeleton movement from 2.40 to 18.57 m, intelligent recovery and mindless effect expiry at 61.88 seconds. Its Selective Channel step records an allied save without the feat and no allied save with it.; The retained 115425Z CotW run records four correct wrapper placements, an injected sacred_conduit failure with zero differences from the pre-test graph, an absent optional holder and an idempotent second publication. Both final sessions record completed ownership, verified registry restoration and unchanged owner saves and installation.; Both sessions identify producer e06386e19d7d1b42b61d341a9ff9f5db96c7f4d2, package 6e692d4e119658866b5e4aaf0d74c19deb9533ebb01dd9a1072b5f19b1b25f4f and loaded DLL a2c0f2191815cad61964ca4500a95ccd545c32338c42dd9d136ca5bec10636ab. I verified that only documentation and evidence changed between that producer and H.; Read-only checks matched the supplied mission hash, feature diff text and contract extracts to the snapshot. The two production masters match the supplied originals byte for byte. The runtime PNGs match the canonical 64×64 feat and 128×128 action exports.; In-memory checks reproduced the PowerShell case and positional-binding regressions. A mutation of the retained Improved Channel list also reproduced a count of eight with only seven distinct Turn identities.
- **Source inspection only:** The module catch maps a CotW publication exception to the unavailable diagnostic and failed completion status. The injected native case observes the adapter exception but bypasses that catch.; The generator-side comparison of the three profile fixtures, the unexecuted cleanup branches and the localized description paths were inspected in source.; Method hashes identify the loaded engine methods. The accompanying descriptions of their internals come from reference inspection. Rendered tooltips and in-game icon presentation remain pending.
- **Required gaps:** Accurate cleanup verdicts for normal nested failure and interrupted CotW mutation, plus an observation of the production degraded-availability result.; Compact contract evidence with the per-save DC adjustment values, exact per-identity modifier checks and a detectable unreadable registry.; Compatible matrix argument binding, save-outcome-aware probe assertions, accurate Selective Channel text and a corrected evidence ledger.
- **Limitations:** The foreground developer transcript was withheld. The controller supplied the focused-gate receipt. Native conclusions use the retained hash-linked extracts. The underlying lab records, assemblies and game were outside this review snapshot.; Local execution policy refused the read-only compatibility parameter script. Its reported 8,240-check run has no separate controller receipt in the supplied inputs. The loader-side fixture test is confirmed by the focused gate.

#### Summary

- **Delivered behavior:** A real-time cleric Turn used the existing channel pool, produced DC 15 saves, caused native flight, permitted intelligent recovery and expired on the mindless target. Both selected profiles expose the intended source-specific blueprint placement. The supplied feat and action artwork has distinct owned bindings.
- **Scope reviewed:** Round 3 of the intermediate native-contract-and-first-turn checkpoint for draft PR #230, including the seven prior findings and the production, observer and profile paths changed to address them.
- **Pending later-phase work:** Normal feat acquisition, alternate-source and multiclass gameplay, depletion, module transitions and preservation of learned or pinned actions.; Installed classification census, turn-based behavior, mid-effect save/load, overlap, explicit protections, negative-affinity targeting and native DC/resistance modifier outcomes.; Rendered feat, submenu, tooltip and hotbar evidence, package qualification and final owner-review handoff.
- **Unresolved questions:** Whether CotW's extra paladin channel pool or any of the thirteen additional positive-channel features should qualify.; How the owner wants the documented ambiguous skeleton and dread-zombie variants, including SkeletonSummoned, classified.
- **Remaining owner review:** Subjective acceptance of the two icons in the actual Kingmaker UI.; Decisions on disputed undead classifications and any additional CotW source or resource coverage, followed by the owner's final PR decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.170.0`, thread `01a22208-fee2-7c91-ae42-a9d89bcbbe3c`, duration 798.3s, response sha256 `1ccae9506a698968635820633fc850cb1290d8b574903fe6aba8b51a163a6e6b`, request `kmg-codex-turn-undead-20261127192607-f909-r03-f9f1a9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "4683099d7122d63d1e7130a29e112b06bc67ba66",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The cleric cast, DC 15 save, flight and one-use debit are demonstrated. The checkpoint remains open because probe cleanup can report restored isolation incorrectly, a valid save can fail validation, and the new profile option can stage the wrong setting. The committed contract records also contain native component dumps that the mission requires keeping outside Git.\n\nContinuation for Claude\n\nGive each probe one owner for its live mutations and its cleanup result. Exercise normal completion, interruption and injected failure, including the production path that reports degraded CotW availability. Judge targeting and recovery from the actual save rolls. Preserve the matrix launcher's existing argument binding and honor every accepted spelling of the new option. Bring the player-facing targeting text and acceptance ledger into agreement with the observed casts.\n\nRegenerate compact contract evidence from the retained records. Preserve artifact hashes, failed attempts and restoration receipts. Check exact modifier membership and obtain the native save's conditional DC fields where the current extract ends at a type name. Run the focused gate on the corrected commit and repeat only the guarded scenarios affected by product or observer changes. Keep the existing GUIDs, four source bindings and supplied art. Alternate-source gameplay, persistence, turn-based coverage and visual acceptance belong to final review.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at 4683099d7122d63d1e7130a29e112b06bc67ba66 records successful production compilation and 8 of 3,201 tests selected by turn-undead, with zero failures in 2.8 seconds.",
      "The retained 115645Z vanilla run records a successful UnitUseAbility command, pool 6 to 5, initial Will saves at DC 15, skeleton movement from 2.40 to 18.57 m, intelligent recovery and mindless effect expiry at 61.88 seconds. Its Selective Channel step records an allied save without the feat and no allied save with it.",
      "The retained 115425Z CotW run records four correct wrapper placements, an injected sacred_conduit failure with zero differences from the pre-test graph, an absent optional holder and an idempotent second publication. Both final sessions record completed ownership, verified registry restoration and unchanged owner saves and installation.",
      "Both sessions identify producer e06386e19d7d1b42b61d341a9ff9f5db96c7f4d2, package 6e692d4e119658866b5e4aaf0d74c19deb9533ebb01dd9a1072b5f19b1b25f4f and loaded DLL a2c0f2191815cad61964ca4500a95ccd545c32338c42dd9d136ca5bec10636ab. I verified that only documentation and evidence changed between that producer and H.",
      "Read-only checks matched the supplied mission hash, feature diff text and contract extracts to the snapshot. The two production masters match the supplied originals byte for byte. The runtime PNGs match the canonical 64\u00d764 feat and 128\u00d7128 action exports.",
      "In-memory checks reproduced the PowerShell case and positional-binding regressions. A mutation of the retained Improved Channel list also reproduced a count of eight with only seven distinct Turn identities."
    ],
    "inspected": [
      "Controller inputs, all seven pending findings, the mission and its appendices, AGENTS.md, the validation policy, workflow and applicable runtime and art guidance.",
      "The 71-file feature diff and the correction delta from e054c90f4, including the Turn blueprints, classification, module lifecycle, profile writers, CotW publication, harness cleanup, session definitions, evidence extractor and acceptance ledger.",
      "The native donor, immunity, resistance, Empyreal override and CotW holder fields, their source-record hashes, the first-turn traces and the restoration fields for all 14 admitted runs."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The controller supplied the focused-gate receipt. Native conclusions use the retained hash-linked extracts. The underlying lab records, assemblies and game were outside this review snapshot.",
      "Local execution policy refused the read-only compatibility parameter script. Its reported 8,240-check run has no separate controller receipt in the supplied inputs. The loader-side fixture test is confirmed by the focused gate."
    ],
    "required_gaps": [
      "Accurate cleanup verdicts for normal nested failure and interrupted CotW mutation, plus an observation of the production degraded-availability result.",
      "Compact contract evidence with the per-save DC adjustment values, exact per-identity modifier checks and a detectable unreadable registry.",
      "Compatible matrix argument binding, save-outcome-aware probe assertions, accurate Selective Channel text and a corrected evidence ledger."
    ],
    "source_inspection_only": [
      "The module catch maps a CotW publication exception to the unavailable diagnostic and failed completion status. The injected native case observes the adapter exception but bypasses that catch.",
      "The generator-side comparison of the three profile fixtures, the unexecuted cleanup branches and the localized description paths were inspected in source.",
      "Method hashes identify the loaded engine methods. The accompanying descriptions of their internals come from reference inspection. Rendered tooltips and in-game icon presentation remain pending."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "Abandon clears abandonNested before calling nested.Release. On normal continuation it adds a failed cleanup only to problems, so ProbeSlot can record a failed test with isolationRestored=true. AbandonInterrupt also holds its outer probe only in a local while polling and can exit early without releasing it.",
      "blocking_rationale": "A real nested cleanup failure can be lost from the verdict that controls whether another step may use the process.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The containing probe releases each child exactly once and carries its cleanup failures into the final CleanupReport on every exit.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 484
      },
      "priority": "P2",
      "requested_correction": "Retain ownership of each active child and retain its completed cleanup report after release. Merge genuine cleanup failures into the containing report, including on early exit from the interruption driver.",
      "requested_evidence": "Inject a nested cleanup failure while Abandon completes normally and show the final ProbeSlot outcome has isolationRestored=false. Keep the existing interruption case and cover the driver's early exit.",
      "title": "Normal completion can still lose a nested cleanup failure",
      "trigger": "The nested first-turn probe reports a cleanup failure when Abandon resumes normally, or the interruption driver exits while it owns another probe."
    },
    {
      "acceptance_ids": [
        "TU-22",
        "TU-27",
        "TU-32",
        "TU-34"
      ],
      "actual": "CotwRollback catches the exception from PublishWithEngine inside the test. The recorded drift object contains the exception and graph comparison. The module still reports present for the live provider, and restoredAvailability describes the later successful re-publication.",
      "blocking_rationale": "The mutation and rollback are now observed. The previously requested observation of what the product reports to the user during degradation is still missing.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The failure fixture shows the production availability result after drift alongside the restored menu, direct actions and modifier lists.",
      "id": "R1-F6",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 191
      },
      "priority": "P2",
      "requested_correction": "Exercise the production code that consumes the injected adapter exception and reports reduced compatibility. Reuse the existing graph comparison.",
      "requested_evidence": "A focused failure result showing the missing seam, failed CotW availability and visible direct fallback on the same case. An isolated fixture is sufficient.",
      "title": "The drift fixture bypasses the production availability report",
      "trigger": "A required CotW field is missing after menu placement and an earlier modifier append."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-18",
        "TU-21",
        "TU-28",
        "TU-33",
        "TU-36"
      ],
      "actual": "TU-21 still says the tooltip exposes no number, and the first-turn probe comment repeats that claim. The probe read localized strings and preview DC 16, then observed rolled DC 15. The record also attributes 15 restored brains to 115645Z, which records 14 of 14, and cites 115645Z for the earlier 105226Z run. TU-18 describes continuous movement for a minute although movement was sampled over 13 seconds and effect lifetime was measured separately.",
      "blocking_rationale": "The ledger still presents an unobserved UI result and attributes measurements to the wrong run. The checkpoint requires a reliable account of what remains pending.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Each acceptance claim describes the field or behavior actually observed on the cited run.",
      "id": "R1-F7",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 240
      },
      "priority": "P2",
      "requested_correction": "Leave the rendered tooltip pending throughout. Correct the run ID and brain count, distinguish sampled movement from effect lifetime, and limit the transformed-channel conclusion to the identities and parents inspected.",
      "requested_evidence": "Reconcile the text against the retained 105226Z and 115645Z records. These corrections can use the existing observations.",
      "title": "The acceptance ledger still overstates the tooltip and flight observations",
      "trigger": "Use the implementation record to decide which UI, flight and cleanup cases have already been observed."
    },
    {
      "acceptance_ids": [
        "TU-27",
        "TU-32",
        "TU-34",
        "TU-36"
      ],
      "actual": "CotwRollback rolls back the module's live publication and yields before re-publication. Release has no cleanup action for the affected graph. Even on success, the new publication is kept in a local variable while the module retains the original handle whose undo list was cleared.",
      "blocking_rationale": "A timeout can leave four children removed and modifier lists reverted while the step reports restored isolation. A successful field comparison also misses the loss of rollback ownership.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The probe preserves the published graph and its working rollback handle, or records failed isolation and stops the launch.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 180
      },
      "priority": "P2",
      "requested_correction": "Test with isolated publication objects, or make all live mutations and their restoration owned by Release. Include temporary publications and swapped parents in that ownership.",
      "requested_evidence": "Interrupt just after the live rollback. Show the graph and usable publication handle restored, or an unrestored verdict that prevents continuation. Verify normal completion preserves the same ownership.",
      "title": "The CotW rollback probe can strand the live publication",
      "trigger": "The harness stops at the first yield after live.Rollback, or another step uses the module's publication handle after the probe completes."
    },
    {
      "acceptance_ids": [
        "TU-01",
        "TU-02",
        "TU-21",
        "TU-22",
        "TU-36"
      ],
      "actual": "The extractor copies recursively dumped native components into native-runs.json and the standalone contract files. These include FX prefab links and entire foreign ability lists, including 547 entries on Improved Channel. Meanwhile every native harm save's m_ConditionalDCIncrease is serialized only as the type name ConditionalDCIncrease[]. Its contents cannot be determined from the extract.",
      "blocking_rationale": "The mission's development-process appendix directs that native dumps stay outside Git. The exported volume also fails to establish whether the newly constructed Will save omits any applicable donor adjustment.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Git contains compact, hash-linked contract observations. The native save's relevant modifier fields are recorded explicitly.",
      "id": "R3-F2",
      "location": {
        "file": "docs/evidence/turn-undead/extract_native_evidence.py",
        "line": 91
      },
      "priority": "P1",
      "requested_correction": "Project the retained records onto the fields needed for this mission and keep the component dumps in the lab. Include the conditional DC adjustment count and any predicates and values needed to determine applicability. Preserve source hashes, run outcomes, donor identities and required modifier evidence.",
      "requested_evidence": "Compact regenerated records for both profiles showing the required donor, immunity, DC and resistance fields. Use a targeted read for any missing adjustment field. Retain the historical failure and restoration records.",
      "title": "The committed evidence includes native dumps while omitting a relevant DC field",
      "trigger": "Generate the review evidence from the new generic component dump."
    },
    {
      "acceptance_ids": [
        "TU-11",
        "TU-30",
        "TU-36"
      ],
      "actual": "TurnUndead was inserted before TimeoutSeconds, so a previously valid third positional argument of 120 now fails TurnUndead validation. ValidateSet accepts On and Default, but the case-sensitive comparisons at line 90 convert both to an explicit false. The thirteen-module observation does not inspect that choice.",
      "blocking_rationale": "Existing callers can fail before validation, and an accepted explicit request can silently stage the opposite feature setting.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Existing positional calls keep their meaning and all accepted spellings select the requested Turn Undead setting.",
      "id": "R3-F3",
      "location": {
        "file": "scripts/Invoke-FeatureModuleRuntimeMatrix.ps1",
        "line": 9
      },
      "priority": "P2",
      "requested_correction": "Preserve the original parameter positions and use comparisons consistent with ValidateSet when translating on, off and default.",
      "requested_evidence": "In-memory binding cases for the old positional timeout and mixed-case On, Off and Default, with the resulting settings values. A game launch is unnecessary.",
      "title": "The new matrix option breaks positional calls and misreads accepted values",
      "trigger": "Use the previous positional timeout or pass -TurnUndead On or -TurnUndead Default."
    },
    {
      "acceptance_ids": [
        "TU-14",
        "TU-16",
        "TU-28"
      ],
      "actual": "The action description says every undead creature, including an allied one, can attempt a Will save. The new Selective Channel branch excludes allies before their save. Run 115645Z demonstrates precisely that difference.",
      "blocking_rationale": "The action gives a player the wrong answer about whether casting beside an allied undead will affect it.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The feat and source-action descriptions explain the all-undead default and the enemy-only rule when the caster has Selective Channel.",
      "id": "R3-F4",
      "location": {
        "file": "src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs",
        "line": 215
      },
      "priority": "P2",
      "requested_correction": "Qualify the localized targeting text for Selective Channel while preserving the localization keys and verified targeting behavior.",
      "requested_evidence": "The feat and action strings agree with both cases in the retained selective trace. Rendered UI evidence belongs to final review.",
      "title": "The action description contradicts the delivered Selective Channel rule",
      "trigger": "A caster with Selective Channel reads the Turn action before using it near an allied undead."
    },
    {
      "acceptance_ids": [
        "TU-16",
        "TU-17",
        "TU-19",
        "TU-36"
      ],
      "actual": "The new selective step requires a fleeing buff on each included skeleton regardless of whether its save passed. It can reject a valid natural 20 or accept an erroneous buff after that success. The same assumption already produced a false failure at 115155Z when the zombie lord's successful second repeat save correctly ended the effect.",
      "blocking_rationale": "The checkpoint observer can grade correct behavior as a defect and incorrect behavior as a pass. Repeating an unchanged launch until the expected rolls occur does not correct the assertion.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Eligible targets roll once and receive the effect exactly when their save fails. Excluded targets make no save. Intelligent recovery follows the recorded repeat-save result.",
      "id": "R3-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 460
      },
      "priority": "P2",
      "requested_correction": "Branch assertions on the recorded save outcome. Treat a required but unobserved outcome as incomplete fixture coverage. Recognize an early successful repeat save as recovery.",
      "requested_evidence": "Show the reader handles eligible success, eligible failure and selective exclusion, and rejects an effect after a successful save. Re-evaluate the 115155Z trace while retaining its original verdict.",
      "title": "The native checks assume lowered Will guarantees a failed save",
      "trigger": "An included target rolls a natural 20 despite its lowered Will total."
    },
    {
      "acceptance_ids": [
        "TU-22",
        "TU-32",
        "TU-33",
        "TU-34"
      ],
      "actual": "DescribeCotw compares the total matching occurrences with eight. Replacing the cleric direct identity with a second cleric menu child in the retained Improved Channel list still counts eight, with only seven distinct identities. An unreadable channel_entires field is also treated as an empty registry and yields zero Turn entries without a problem.",
      "blocking_rationale": "The contract check can pass a missing modifier registration or an unavailable channel inventory. The retained healthy run does contain eight distinct identities in each relevant list.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The contract check verifies each expected identity on each applicable list and establishes that the selected provider's registry was actually read.",
      "id": "R3-F6",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadContractProbes.cs",
        "line": 343
      },
      "priority": "P2",
      "requested_correction": "Compare exact per-GUID membership, including duplicates, and distinguish an unreadable registry from a successful scan. Validate the supported source entries without fixing the total registry size at 533.",
      "requested_evidence": "The observed lists pass. A duplicate replacing one expected identity and a missing registry each fail a focused contract-reader check.",
      "title": "CotW contract checks can pass with a missing identity or unreadable registry",
      "trigger": "One Turn identity is duplicated in place of another, or the provider's registry field cannot be resolved."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The previously missing fields are present, including the wizard donor's Will-to-FrightenedUndead graph, undead descriptor masks, Empyreal's two Wisdom overrides, the four original resistance entries and Sun-domain bypass. The record separates four qualifying features from five of twenty plain CotW entries and identifies the extra paladin pool as unbound. R3-F2 covers the new export and inline save adjustment."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "Both writers now accept an independent Boolean, the compatibility guard accepts it, and the focused loader test passed for all-off, Turn alone, Gunslinger with Turn off and legacy settings. The newly introduced command-line binding defects are tracked separately in R3-F3."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The injected missing field now proves adapter rollback, direct visibility and preservation of list contents and order. The test catches the exception before the product's degraded-availability reporting path, leaving that requested observation open."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The historical classification header, preview and rolled DC values, and all-form CotW count are corrected. TU-21 still asserts a rendered tooltip result, and several statements in the updated run account disagree with the cited extract."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F1",
      "rationale": "The interrupted outer-release path now restores the nested probe and propagates the injected failure. The normal path clears the child before retaining its cleanup result, so a nested failure can still produce a restored isolation receipt."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "Expected wrappers are resolved independently from source grants and native harm abilities. All four CotW rows show one correct membership and a hidden direct action. Removing the children flags all four sources, swapping parents flags both affected sources, and vanilla shows four visible direct actions."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "The extractor and output now identify referenceFixture.sha256AtExtraction as the digest of the lab fixture file when read. The provenance explains that each session staged its own copy."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r03-f9f1a9",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A real-time cleric Turn used the existing channel pool, produced DC 15 saves, caused native flight, permitted intelligent recovery and expired on the mindless target. Both selected profiles expose the intended source-specific blueprint placement. The supplied feat and action artwork has distinct owned bindings.",
    "pending_later_phase_work": [
      "Normal feat acquisition, alternate-source and multiclass gameplay, depletion, module transitions and preservation of learned or pinned actions.",
      "Installed classification census, turn-based behavior, mid-effect save/load, overlap, explicit protections, negative-affinity targeting and native DC/resistance modifier outcomes.",
      "Rendered feat, submenu, tooltip and hotbar evidence, package qualification and final owner-review handoff."
    ],
    "remaining_owner_review": [
      "Subjective acceptance of the two icons in the actual Kingmaker UI.",
      "Decisions on disputed undead classifications and any additional CotW source or resource coverage, followed by the owner's final PR decision."
    ],
    "scope_reviewed": "Round 3 of the intermediate native-contract-and-first-turn checkpoint for draft PR #230, including the seven prior findings and the production, observer and profile paths changed to address them.",
    "unresolved_questions": [
      "Whether CotW's extra paladin channel pool or any of the thirteen additional positive-channel features should qualify.",
      "How the owner wants the documented ambiguous skeleton and dread-zombie variants, including SkeletonSummoned, classified."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
