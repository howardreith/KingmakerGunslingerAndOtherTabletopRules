<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r03-review part=1/1 sha256=0f9c69c09367d33a8ff3f3ec448968b223e9f2dad0ffb12ee4bec38dae04501c -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `109f490e22`

**Decision:** `changes_required` — The gameplay comparison and corrected execution ledger are supported. R1-F5 remains open because the new save authorization logic can still release a different writer's file or accept an unsuccessful save step.

Continuation for Claude
Make each product-free reload depend on the successful completion of the exact requested save. Reject ambiguous labels and distinguish a completed save from a failure that the harness expected. Demonstrate both refusals with focused offline checks, alongside the existing clean-writer and ordinary-session controls. Preserve the matched native evidence and its original artifact identities. Keep the correction within the runner and its checks unless an affected observer or fixture genuinely requires further work. No gameplay repair or broader qualification is requested.

#### Findings

**R1-F5** · P1 · defect · blocks readiness — A dependent reload can use another writer's receipt or an expected save failure
- Location: `scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:727`; acceptance: S02-A
- Basis: `regression` — file:scripts/compatibility/loader-compat/LoaderCompat.Common.ps1; origin: repair_regression (The repair introduced the receipt tables, duplicate-label rule and Done-based completion predicate. Their interaction leaves two paths through the existing R1-F5 obligation, even though the competing-request and ordinary contaminated-writer examples are now handled.)
- Consequence: The dependent process can start with an earlier writer's file or a file whose save completion was never confirmed. A later reader assertion cannot prevent that load, and the resulting observations can describe the wrong save.
- Evidence: LoaderCompat.Common.ps1 lines 708-713, 722-730 and 741-745 use different label comparison semantics and accept Done without checking expectedFailure. Invoke-LoaderCompatSession.ps1 lines 185, 294-296 and 465-468 retain and resolve earlier receipts. In the read-only reproduction, the second writer produced no receipt, but the requested uppercase label resolved to Manual_1_kmgform1.zks with no problem. HarnessRunner.cs lines 191-218, 237-243 and 1123-1137 show that an expected timeout can produce Done without observing the save-completion condition. The corresponding synthetic report was accepted by the new predicate.
- Trigger: Declare two save labels differing only by case and let the second writer fail confirmation, or use the supported expectFailure timeout control on saveGame while a matching fresh file exists.
- Expected: A product-free reader must resolve the exact requested label to a uniquely confirmed clean writer and a genuinely completed save. Missing identity, ambiguous labels and expected save failures must withhold the dependent reader.
- Actual: Preflight uses case-sensitive label comparisons, while the new clean-write tables use PowerShell's case-insensitive hashtable lookup. A confirmed kmgform1 followed by an unidentified writer of KMGFORM1 leaves the first receipt usable for $written:KMGFORM1. Separately, Get-LcCleanWrites accepts a matching Done step even when its expectedFailure field records that saving timed out. HarnessRunner deliberately converts matching expected failures to Done.
- Why it blocks / does not: The mission requires stopping on save ambiguity. R1-F5 expressly requires confirmed writer identity and successful save completion before a dependent reload. Both failures occur in the newly introduced authorization path.
- Requested correction: Use consistent label identity across admission, receipt storage and lookup, rejecting ambiguous case variants before staging if appropriate. Prevent an expected-failure save step from supplying a completion receipt. Preserve the successful clean-writer path, ordinary product-required sessions and restoration behavior.
- Requested evidence: Add focused offline cases with a confirmed first writer and a case-colliding second writer that fails identity, plus a fresh matching file and a passed harness report whose save step is Done with a recorded expected timeout. Show that neither case authorizes its dependent reader, while a genuinely completed clean save still does.

#### Prior finding assessments

- **R1-F5** — `fix_rejected` — The competing-request guard is verified. The active-mod check and receipt checks also reject the originally cited contaminated writers, missing identity, failed reports and changed files. The remaining case-collision and expected-failure paths still permit a dependent reload without confirmation for the requested successful write.
- **R1-F6** — `fix_verified` — The handoff now identifies both OLD LAPTOP job 53086969362 and DATA run 20270101T134055Z as admitting development package 0.0.223 from a2078b545. The invocation record supplies ki-s02a-saved-form, the loader profile, package and harness hashes, fixture default and timeout. These agree with the three current session records and the admission contract.
- **R2-F1** — `fix_verified` — The corrected handoff accurately describes saving wbsf1 and continuing in the writer process. The recorded sequence and observations confirm that the bonuses and pistol selection remain present there. The never-saved assertion is now confined to the separate longsword sessions.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript, prior ledger and all five files in the repair diff.; LoaderCompat.Common.ps1, Invoke-LoaderCompatSession.ps1, Test-LoaderCompatSafety.ps1 and adjacent transaction admission, launch withholding, restoration and final verdict paths.; HarnessMain.cs, HarnessRequest.cs, HarnessRunner.cs, LoaderIdentity.cs, ProfileIsolation.cs and the relevant SavedFormProbe.cs paths.; Both longsword recipes, the six-character TRE control, development-package admission scripts, handoff and structured native evidence.
- **Executed verification:** Verified the detached HEAD, mission SHA-256, repair diff and whitespace checks. The harness and session recipe trees match the recorded native source at 6984736b8.; Verified the controller's focused gate receipt and log SHA-256 for 109f490e226e3f12bfd2a8f1664d8b3b3efe9a77. Production compiled and 3,627 selected tests completed with zero failures in 195.9 seconds overall. One symbolic-link check was inapplicable.; Independently compared the structured DATA observations. Of 108 paired states, 44 matched and 64 differed only by the documented summoning feature and toggle. All 12 paired attacks matched. The three transformed actors attacked unarmed after fresh loading and recovered their swords after switching sets.; Checked the eight current DATA launches and seven historical DATA and OLD LAPTOP sessions against their package, harness, outcome and restoration records. The corrected historical package entries agree with the structured evidence.; Exercised the extracted argument and identity predicates in read-only PowerShell. Competing requests were rejected at all three launch positions. Reproduced the four recorded writer decisions using in-memory file substitutes and confirmed rejection of missing identity, unexpected mods, failed reports, stale files and changed files.; Reproduced two remaining authorization errors with in-memory inputs. Case-distinct writer labels retrieved an earlier writer's file after the second writer failed identification. A save report containing an expected timeout and normalized Done status also authorized a reader.
- **Source inspection only:** The complete offline safety script, actual filesystem save discovery and the live session's integration with process launch and transactional restoration.; The harness's asynchronous save completion and expected-failure normalization, including the distinction between Done and a genuinely completed save.
- **Required gaps:** R1-F5 still requires proof that only the exact successfully completed save can authorize its dependent reload, including case-colliding writer labels and expected-failure save reports.
- **Limitations:** The read-only review ran no build, game, installation or runtime transaction. The native observations are from the earlier DATA runs with unchanged product, harness and recipe inputs.; The foreground developer transcript was withheld. The controller gate receipt is available, but the reported 349-check offline execution has no separate execution log in the supplied inputs.; The independent PowerShell writer checks used simulated file metadata and hashes. ConstrainedLanguage required hashtable substitutes for the helpers' PSCustomObject return values. The case-sensitive comparison and case-insensitive hashtable lookup were also verified directly.; The four recorded guard replays omit the launch-time comparison. The supplied structured records and source support their reported decisions, but the underlying private saves were unavailable for independent hashing.

#### Summary

- **Delivered behavior:** The matched DATA sessions support EXTERNAL attribution for the tested stock longsword and native form. Fresh loading leaves the physical sword present but inactive, produces unarmed attacks and allows recovery by switching sets. The separate TRE control documents temporary bonus and off-hand command loss. Gameplay is unchanged. Two save authorization cases remain unresolved.
- **Scope reviewed:** Round-three repair against 38d2fffc8, including product omission, request selection, save creation and completion, writer identity, receipt resolution, dependent launches, ordinary session behavior, transaction verdicts and restoration. Reconciled the development admission arguments, historical DATA and OLD LAPTOP package records, and six-character TRE control with the matched native comparison. No reviewer-created worktrees remain.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Howie retains the decision on any separately scoped global equipment workaround, merging and release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d44c-fb27-7122-a59d-d01c4de132b6`, duration 503.9s, response sha256 `97a32db40e15e4b113bb4b43b35e030bff4aa8fd470c9c21af53638bb51cff48`, request `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r03-e06eb9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "109f490e226e3f12bfd2a8f1664d8b3b3efe9a77",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The gameplay comparison and corrected execution ledger are supported. R1-F5 remains open because the new save authorization logic can still release a different writer's file or accept an unsuccessful save step.\n\nContinuation for Claude\nMake each product-free reload depend on the successful completion of the exact requested save. Reject ambiguous labels and distinguish a completed save from a failure that the harness expected. Demonstrate both refusals with focused offline checks, alongside the existing clean-writer and ordinary-session controls. Preserve the matched native evidence and its original artifact identities. Keep the correction within the runner and its checks unless an affected observer or fixture genuinely requires further work. No gameplay repair or broader qualification is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD, mission SHA-256, repair diff and whitespace checks. The harness and session recipe trees match the recorded native source at 6984736b8.",
      "Verified the controller's focused gate receipt and log SHA-256 for 109f490e226e3f12bfd2a8f1664d8b3b3efe9a77. Production compiled and 3,627 selected tests completed with zero failures in 195.9 seconds overall. One symbolic-link check was inapplicable.",
      "Independently compared the structured DATA observations. Of 108 paired states, 44 matched and 64 differed only by the documented summoning feature and toggle. All 12 paired attacks matched. The three transformed actors attacked unarmed after fresh loading and recovered their swords after switching sets.",
      "Checked the eight current DATA launches and seven historical DATA and OLD LAPTOP sessions against their package, harness, outcome and restoration records. The corrected historical package entries agree with the structured evidence.",
      "Exercised the extracted argument and identity predicates in read-only PowerShell. Competing requests were rejected at all three launch positions. Reproduced the four recorded writer decisions using in-memory file substitutes and confirmed rejection of missing identity, unexpected mods, failed reports, stale files and changed files.",
      "Reproduced two remaining authorization errors with in-memory inputs. Case-distinct writer labels retrieved an earlier writer's file after the second writer failed identification. A save report containing an expected timeout and normalized Done status also authorized a reader."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript, prior ledger and all five files in the repair diff.",
      "LoaderCompat.Common.ps1, Invoke-LoaderCompatSession.ps1, Test-LoaderCompatSafety.ps1 and adjacent transaction admission, launch withholding, restoration and final verdict paths.",
      "HarnessMain.cs, HarnessRequest.cs, HarnessRunner.cs, LoaderIdentity.cs, ProfileIsolation.cs and the relevant SavedFormProbe.cs paths.",
      "Both longsword recipes, the six-character TRE control, development-package admission scripts, handoff and structured native evidence."
    ],
    "limitations": [
      "The read-only review ran no build, game, installation or runtime transaction. The native observations are from the earlier DATA runs with unchanged product, harness and recipe inputs.",
      "The foreground developer transcript was withheld. The controller gate receipt is available, but the reported 349-check offline execution has no separate execution log in the supplied inputs.",
      "The independent PowerShell writer checks used simulated file metadata and hashes. ConstrainedLanguage required hashtable substitutes for the helpers' PSCustomObject return values. The case-sensitive comparison and case-insensitive hashtable lookup were also verified directly.",
      "The four recorded guard replays omit the launch-time comparison. The supplied structured records and source support their reported decisions, but the underlying private saves were unavailable for independent hashing."
    ],
    "required_gaps": [
      "R1-F5 still requires proof that only the exact successfully completed save can authorize its dependent reload, including case-colliding writer labels and expected-failure save reports."
    ],
    "source_inspection_only": [
      "The complete offline safety script, actual filesystem save discovery and the live session's integration with process launch and transactional restoration.",
      "The harness's asynchronous save completion and expected-failure normalization, including the distinction between Done and a genuinely completed save."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S02-A"
      ],
      "actual": "Preflight uses case-sensitive label comparisons, while the new clean-write tables use PowerShell's case-insensitive hashtable lookup. A confirmed kmgform1 followed by an unidentified writer of KMGFORM1 leaves the first receipt usable for $written:KMGFORM1. Separately, Get-LcCleanWrites accepts a matching Done step even when its expectedFailure field records that saving timed out. HarnessRunner deliberately converts matching expected failures to Done.",
      "basis": {
        "consequence": "The dependent process can start with an earlier writer's file or a file whose save completion was never confirmed. A later reader assertion cannot prevent that load, and the resulting observations can describe the wrong save.",
        "evidence": "LoaderCompat.Common.ps1 lines 708-713, 722-730 and 741-745 use different label comparison semantics and accept Done without checking expectedFailure. Invoke-LoaderCompatSession.ps1 lines 185, 294-296 and 465-468 retain and resolve earlier receipts. In the read-only reproduction, the second writer produced no receipt, but the requested uppercase label resolved to Manual_1_kmgform1.zks with no problem. HarnessRunner.cs lines 191-218, 237-243 and 1123-1137 show that an expected timeout can produce Done without observing the save-completion condition. The corresponding synthetic report was accepted by the new predicate.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced the receipt tables, duplicate-label rule and Done-based completion predicate. Their interaction leaves two paths through the existing R1-F5 obligation, even though the competing-request and ordinary contaminated-writer examples are now handled.",
        "reference": "file:scripts/compatibility/loader-compat/LoaderCompat.Common.ps1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires stopping on save ambiguity. R1-F5 expressly requires confirmed writer identity and successful save completion before a dependent reload. Both failures occur in the newly introduced authorization path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A product-free reader must resolve the exact requested label to a uniquely confirmed clean writer and a genuinely completed save. Missing identity, ambiguous labels and expected save failures must withhold the dependent reader.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/compatibility/loader-compat/LoaderCompat.Common.ps1",
        "line": 727
      },
      "priority": "P1",
      "requested_correction": "Use consistent label identity across admission, receipt storage and lookup, rejecting ambiguous case variants before staging if appropriate. Prevent an expected-failure save step from supplying a completion receipt. Preserve the successful clean-writer path, ordinary product-required sessions and restoration behavior.",
      "requested_evidence": "Add focused offline cases with a confirmed first writer and a case-colliding second writer that fails identity, plus a fresh matching file and a passed harness report whose save step is Done with a recorded expected timeout. Show that neither case authorizes its dependent reader, while a genuinely completed clean save still does.",
      "title": "A dependent reload can use another writer's receipt or an expected save failure",
      "trigger": "Declare two save labels differing only by case and let the second writer fail confirmation, or use the supported expectFailure timeout control on saveGame while a matching fresh file exists."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The competing-request guard is verified. The active-mod check and receipt checks also reject the originally cited contaminated writers, missing identity, failed reports and changed files. The remaining case-collision and expected-failure paths still permit a dependent reload without confirmation for the requested successful write."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The handoff now identifies both OLD LAPTOP job 53086969362 and DATA run 20270101T134055Z as admitting development package 0.0.223 from a2078b545. The invocation record supplies ki-s02a-saved-form, the loader profile, package and harness hashes, fixture default and timeout. These agree with the three current session records and the admission contract."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The corrected handoff accurately describes saving wbsf1 and continuing in the writer process. The recorded sequence and observations confirm that the bonuses and pistol selection remain present there. The never-saved assertion is now confined to the separate longsword sessions."
    }
  ],
  "request_id": "kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r03-e06eb9",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The matched DATA sessions support EXTERNAL attribution for the tested stock longsword and native form. Fresh loading leaves the physical sword present but inactive, produces unarmed attacks and allows recovery by switching sets. The separate TRE control documents temporary bonus and off-hand command loss. Gameplay is unchanged. Two save authorization cases remain unresolved.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains the decision on any separately scoped global equipment workaround, merging and release."
    ],
    "scope_reviewed": "Round-three repair against 38d2fffc8, including product omission, request selection, save creation and completion, writer identity, receipt resolution, dependent launches, ordinary session behavior, transaction verdicts and restoration. Reconciled the development admission arguments, historical DATA and OLD LAPTOP package records, and six-character TRE control with the matched native comparison. No reviewer-created worktrees remain.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
