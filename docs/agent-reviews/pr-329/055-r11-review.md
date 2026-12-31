<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r11-review part=1/1 sha256=860c17b1a9b2868833740ba3834cfb736cf1e9cb68983afce820a5ca33b628b3 -->
### Codex GPT-6.3 Astra — review — round 11 — candidate `9bbdcbe10d`

**Decision:** `changes_required` — The master merge preserves both sides’ changes and the required focused gate passed. One material evidence attribution error remains in the required 27-case table. It explicitly identifies the historical bt-fix-327 mod as identical to the merged candidate, despite the product changes.

Continuation for Claude

Correct the Cases introduction and make the coverage status unambiguous for the merged mod. Keep the five historical DATA results attached to d11cb3c0e and distinguish them from the merged candidate’s offline results. Check the surrounding handoff for consistency and retain the existing historical receipts. A documentation correction and the required workflow gate are sufficient for this finding. No additional game launch, package, timing campaign, merge into master or release is requested.

#### Findings

**R11-F1** · P2 · defect · blocks readiness — The 27-case table incorrectly equates bt-fix-327 with the merged mod
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:366`; acceptance: —
- Basis: `regression` — file:docs/TABLETOP-PERFORMANCE-HANDOFF.md; origin: repair_regression (The statement was accurate at round 10. The owner-authorized merge changed the product, and the round 11 handoff update retained the obsolete identity statement immediately above the required case table. The mission expressly requires historical results to remain under their actual builds.)
- Consequence: A reader using the required acceptance table can credit five pre-merge game scenarios to the untested merged mod and mistakenly treat native coverage as current.
- Evidence: The product tree at d11cb3c0e and round 10 is d627bd0dfe5019af61bbcd75c6eb80d5b53a84b7. The candidate tree is bb5a7e0599f6cf1289690014cada83a4b09a95ba. The merge introduced localized compatibility and Fighter firearm training, followed by the shared-manifest change in a4996ac76. The committed bt-fix-327 extracts identify d11cb3c0e and version 0.0.221. Handoff lines 14, 345 and 652 correctly distinguish the merged mod, while lines 366–367 expressly equate it with the historical build.
- Trigger: An owner or subsequent developer consults the Cases section to determine which native results apply to the merged PR.
- Expected: The table should identify bt-fix-327 as the pre-merge build from d11cb3c0e and explicitly limit all native columns to their historical builds. Current merged coverage should be described as offline only.
- Actual: The Cases introduction states that bt-fix-327 has the same mod as the present head. This contradicts the merged source and the handoff’s own verdict, merge section and resume instructions.
- Why it blocks / does not: This is a false artifact identity assertion in the mission’s required acceptance record. It can change the reader’s judgment of which gameplay checks have been completed for the current candidate.
- Requested correction: Remove the obsolete equivalence claim and clarify how the historical native columns and Still open column apply after the merge. Preserve the recorded observations and their original build identities.
- Requested evidence: A corrected handoff whose Cases introduction, coverage labels, verdict and resume instructions agree with the committed bt-fix-327 identity and the changed product source tree. Verify the documentation diff and required focused gate.

#### Evidence assessment

- **Inspected:** The effective mission, OWNER AMENDMENT 1, repository instructions, developer report, transcript guide, prior findings ledger and round 10 review.; The 232-file feature change, merge resolution, subsequent Fighter manifest change and updated performance handoff.; Historical package and provider identities, gameplay extracts, transaction receipts, installation and save observations, and elapsed-time accounting.
- **Executed verification:** Verified the detached candidate, both merge parents, mission and amendment SHA-256 values, and controller receipt against its log SHA-256.; The controller recorded successful production compilation and 16 of 3,631 registered domain tests passing on DATA at 9bbdcbe10ddc762cc757f54027e564939bc9a785 with filter loader-compat in 5.4 seconds.; Compared the nine files changed by both merge parents, checked retention of project entries, test registrations and harness dispatch cases, and ran git diff --check successfully.; Compared product source tree identities across d11cb3c0e, round 10 and the merged candidate. The historical and round 10 trees match. The merged candidate differs in 31 product files.; Parsed the committed DATA observations and receipts. Confirmed the four shot and payment pairs, resolved sword strike, four hand edits, paid controls, 33 paused observations, 20 Acadamae assertions, mounted controls, nine cartridge cases, 27 Spellstrike trials and eight successful harness cleanup records.; Counted 27 handoff cases and independently aggregated the 48 historical timing windows.
- **Source inspection only:** Merged probe termination, ownership-aware cleanup, creation-queue removal, witness disposal and isolation failure handling.; Shared manifest loading, Fighter firearm registration and weapon-rank integration, localized provider compatibility and project inclusion.; Firearm identity and reload paths, Acadamae conversion and slot resolution, Black Tentacles hand checks and nested passes, mounted movement, summoning visuals and teleportation controls.; Protected profile admission, shared lease ownership, UMM and registry recovery, independent restoration and fixture cleanup.
- **Required gaps:** The required case table must consistently distinguish historical native results from the merged candidate’s offline coverage.
- **Limitations:** The foreground developer transcript was withheld. The complete harness build, full domain suite, additional PowerShell fixtures, provider checks and development repository validation remain developer-reported. Only the candidate-bound focused gate has a supplied execution log.; The review was read-only. I ran no builds, installation workflows or Kingmaker sessions. Private original runtime records were unavailable.; All five historical native scenarios ran on DATA using bt-fix-327 from d11cb3c0e. No native or timing result establishes behavior of the merged mod.; The historical DATA block reached 1,836 seconds against its 1,800-second allowance. The installed Acadamae run left the UMM log and two Unity session values changed. These exceptions remain documented.

#### Summary

- **Delivered behavior:** Master v0.0.222 is integrated into the draft branch. The conflict resolution preserves ownership-aware probe cleanup and creation-queue removal. Fighter firearm training uses the shared validated manifest. The focused gate passed, and the historical DATA observations support the five reported scenarios on their original build.
- **Scope reviewed:** Reviewed the full feature change and round 11 integration, with emphasis on both merge conflicts, shared manifest consumers, Fighter and localized provider integration, harness dispatch and resource cleanup, adjacent firearm and spell paths, protected compatibility transactions, and the historical gameplay and timing evidence against the 27-case handoff.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Review the historical validation overrun and disclosed installation-restoration exceptions.; Decide whether to authorize a protected package and further DATA gameplay checks on the merged product, plus any separate frozen-build timing campaign.; Assess the outstanding visual and interaction checks and decide any eventual merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `396bfec0a886cb7bdeed5b32ced9fe99f643b4ce3e2d7a1e523bf194968f3fde`.

Codex CLI `0.179.0`, thread `01a2ca78-38ff-71f0-8e32-b69182360cc3`, duration 419.9s, response sha256 `ae125def2e9a61b04998b34c4310ed93b757203f1abc7bfb11030b1f6cfcf5c9`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r11-e8339b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9bbdcbe10ddc762cc757f54027e564939bc9a785",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The master merge preserves both sides\u2019 changes and the required focused gate passed. One material evidence attribution error remains in the required 27-case table. It explicitly identifies the historical bt-fix-327 mod as identical to the merged candidate, despite the product changes.\n\nContinuation for Claude\n\nCorrect the Cases introduction and make the coverage status unambiguous for the merged mod. Keep the five historical DATA results attached to d11cb3c0e and distinguish them from the merged candidate\u2019s offline results. Check the surrounding handoff for consistency and retain the existing historical receipts. A documentation correction and the required workflow gate are sufficient for this finding. No additional game launch, package, timing campaign, merge into master or release is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached candidate, both merge parents, mission and amendment SHA-256 values, and controller receipt against its log SHA-256.",
      "The controller recorded successful production compilation and 16 of 3,631 registered domain tests passing on DATA at 9bbdcbe10ddc762cc757f54027e564939bc9a785 with filter loader-compat in 5.4 seconds.",
      "Compared the nine files changed by both merge parents, checked retention of project entries, test registrations and harness dispatch cases, and ran git diff --check successfully.",
      "Compared product source tree identities across d11cb3c0e, round 10 and the merged candidate. The historical and round 10 trees match. The merged candidate differs in 31 product files.",
      "Parsed the committed DATA observations and receipts. Confirmed the four shot and payment pairs, resolved sword strike, four hand edits, paid controls, 33 paused observations, 20 Acadamae assertions, mounted controls, nine cartridge cases, 27 Spellstrike trials and eight successful harness cleanup records.",
      "Counted 27 handoff cases and independently aggregated the 48 historical timing windows."
    ],
    "inspected": [
      "The effective mission, OWNER AMENDMENT 1, repository instructions, developer report, transcript guide, prior findings ledger and round 10 review.",
      "The 232-file feature change, merge resolution, subsequent Fighter manifest change and updated performance handoff.",
      "Historical package and provider identities, gameplay extracts, transaction receipts, installation and save observations, and elapsed-time accounting."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The complete harness build, full domain suite, additional PowerShell fixtures, provider checks and development repository validation remain developer-reported. Only the candidate-bound focused gate has a supplied execution log.",
      "The review was read-only. I ran no builds, installation workflows or Kingmaker sessions. Private original runtime records were unavailable.",
      "All five historical native scenarios ran on DATA using bt-fix-327 from d11cb3c0e. No native or timing result establishes behavior of the merged mod.",
      "The historical DATA block reached 1,836 seconds against its 1,800-second allowance. The installed Acadamae run left the UMM log and two Unity session values changed. These exceptions remain documented."
    ],
    "required_gaps": [
      "The required case table must consistently distinguish historical native results from the merged candidate\u2019s offline coverage."
    ],
    "source_inspection_only": [
      "Merged probe termination, ownership-aware cleanup, creation-queue removal, witness disposal and isolation failure handling.",
      "Shared manifest loading, Fighter firearm registration and weapon-rank integration, localized provider compatibility and project inclusion.",
      "Firearm identity and reload paths, Acadamae conversion and slot resolution, Black Tentacles hand checks and nested passes, mounted movement, summoning visuals and teleportation controls.",
      "Protected profile admission, shared lease ownership, UMM and registry recovery, independent restoration and fixture cleanup."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The Cases introduction states that bt-fix-327 has the same mod as the present head. This contradicts the merged source and the handoff\u2019s own verdict, merge section and resume instructions.",
      "basis": {
        "consequence": "A reader using the required acceptance table can credit five pre-merge game scenarios to the untested merged mod and mistakenly treat native coverage as current.",
        "evidence": "The product tree at d11cb3c0e and round 10 is d627bd0dfe5019af61bbcd75c6eb80d5b53a84b7. The candidate tree is bb5a7e0599f6cf1289690014cada83a4b09a95ba. The merge introduced localized compatibility and Fighter firearm training, followed by the shared-manifest change in a4996ac76. The committed bt-fix-327 extracts identify d11cb3c0e and version 0.0.221. Handoff lines 14, 345 and 652 correctly distinguish the merged mod, while lines 366\u2013367 expressly equate it with the historical build.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The statement was accurate at round 10. The owner-authorized merge changed the product, and the round 11 handoff update retained the obsolete identity statement immediately above the required case table. The mission expressly requires historical results to remain under their actual builds.",
        "reference": "file:docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "This is a false artifact identity assertion in the mission\u2019s required acceptance record. It can change the reader\u2019s judgment of which gameplay checks have been completed for the current candidate.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The table should identify bt-fix-327 as the pre-merge build from d11cb3c0e and explicitly limit all native columns to their historical builds. Current merged coverage should be described as offline only.",
      "id": "R11-F1",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 366
      },
      "priority": "P2",
      "requested_correction": "Remove the obsolete equivalence claim and clarify how the historical native columns and Still open column apply after the merge. Preserve the recorded observations and their original build identities.",
      "requested_evidence": "A corrected handoff whose Cases introduction, coverage labels, verdict and resume instructions agree with the committed bt-fix-327 identity and the changed product source tree. Verify the documentation diff and required focused gate.",
      "title": "The 27-case table incorrectly equates bt-fix-327 with the merged mod",
      "trigger": "An owner or subsequent developer consults the Cases section to determine which native results apply to the merged PR."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r11-e8339b",
  "round": 11,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Master v0.0.222 is integrated into the draft branch. The conflict resolution preserves ownership-aware probe cleanup and creation-queue removal. Fighter firearm training uses the shared validated manifest. The focused gate passed, and the historical DATA observations support the five reported scenarios on their original build.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the historical validation overrun and disclosed installation-restoration exceptions.",
      "Decide whether to authorize a protected package and further DATA gameplay checks on the merged product, plus any separate frozen-build timing campaign.",
      "Assess the outstanding visual and interaction checks and decide any eventual merge or release."
    ],
    "scope_reviewed": "Reviewed the full feature change and round 11 integration, with emphasis on both merge conflicts, shared manifest consumers, Fighter and localized provider integration, harness dispatch and resource cleanup, adjacent firearm and spell paths, protected compatibility transactions, and the historical gameplay and timing evidence against the 27-case handoff.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
