<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r15-review part=1/1 sha256=d4989eea07742db4b1d90337d9be41b217ff70f02dfb09ac51f93a55bade8838 -->
### Codex GPT-6.3 Astra — review — round 15 — candidate `3ca3a381cb`

**Decision:** `ready_for_owner_review` — All three round 14 findings are resolved. The discarded DATA launch now has an attributable restoration record, the wasp report distinguishes measured contact from combat outcomes, and the timing and menu conclusions reflect the limits of their controls. The required focused gate passed at the exact candidate. No remaining finding blocks owner review under the amended mission.

#### Findings

None.

#### Prior finding assessments

- **R14-F1** — `fix_verified` — The discarded 20261231T122838Z entry now identifies the released package and DLL, original 9e84ba3c harness, 232-second launch and failed scenario. Its own extract records verified settings readback, 95 unchanged saves, unchanged installation, completed transaction, no host conflict and no recovery requirement. The package and original harness hashes match their respective records. The six accepted timing launches and all their figures remain unchanged.
- **R14-F2** — `fix_verified` — The verdict and detailed explanation now limit the finding to visual contact and explicitly leave the second sting's hit and damage unknown. The four candidate gaps range from 0.714 to 0.836 m. Three released-build gaps range from 0.604 to 0.722 m, with one zero-gap control. The recorded command starts support 0.95 seconds for that control and 1.93 to 5.68 seconds for the others. The revised text identifies the unfinished-strike explanation as an inference.
- **R14-F3** — `fix_verified` — The handoff limits the measured performance conclusion to the walk and acknowledges that machine contention remains an unproven explanation for the separate ownership workload. The menu table, explanation and session note disclose both missing active providers. The matched released-build failures support the baseline classification, while the Spider Summoner explanation is attributed to source inspection. The corrected package history also matches Git's record of unchanged mod source and subsequent recipe, release-record and harness changes.

#### Evidence assessment

- **Inspected:** The effective mission, all three owner amendments, repository validation instructions, developer report, controller evidence and pending findings ledger.; The complete repair diff, the 27-case handoff, package and restoration receipts, matched timing records, open-case extracts and relevant session recipes.; The frozen source history from 082af19da1796399941871242cda277e038bd21b through the candidate, including the separate harness serialization correction and release baseline registration.
- **Executed verification:** Confirmed the candidate HEAD, parent, merge base and mission and amendment hashes. Inspected the complete round 15 repair and ran git diff --check successfully.; Verified the controller receipt and matching log SHA-256 for the focused loader-compat gate at 3ca3a381cbbd4e9347cc25d5816e96932398624c. Production compilation succeeded and all 16 selected tests passed in 3.2 seconds overall.; Recomputed the timing medians and ranges from the six retained DATA launches. Confirmed the reported pause counts, matching product and harness identities, continuous frame ranges, scene and buff checks, and exclusion of the discarded launch.; Recomputed the command-start intervals and second-sting gaps across eight real-time observations. Compared staged and active providers across the candidate and released-build menu controls.; Checked the 35-session extract against the previous commit. Only two explanatory notes changed, with all launch observations preserved. All 35 sessions report successful transactions and unchanged owner files.
- **Source inspection only:** Inspected Invoke-LoaderCompatSession.ps1 and LoaderCompat.Transaction.ps1 to verify the distinction between scenario failure, restoration verification and transaction completion.; Inspected SummonSameTurnActivationScenario.cs, StingContactVerdict.cs, GiantWaspVisualSting.cs and StrikeCourse.cs for event attribution, command timing and the visual contact threshold.; Inspected LoaderIdentity.cs, the projected-menu fixture, SpiderSummonerCatalog.cs and SpiderSummonerIntegration.cs for provider reporting, projected slot counts and feature-dependent visibility. Checked the adjacent crab attack observer and its recorded failure path.
- **Required gaps:** none
- **Limitations:** The foreground developer transcript was withheld. Native DATA results were assessed from committed extracts and receipts. The read-only review did not rerun Kingmaker, inspect private raw logs or independently inspect the owner's installation and saves.; The focused gate covers production compilation and selected domain tests. Complete harness compilation, native behavior and release qualification are outside that gate.; The menu extract establishes that TweakOrTreat was staged and absent from the active provider list. Its separate assembly-load flags are unavailable in the extract. The crab failure extracts also omit the tail of the detailed diagnostic record.; The benchmark covers one walking scene on DATA. Human visual acceptance, other workloads and the explicitly identified offline-only cases remain outside its conclusions.

#### Summary

- **Delivered behavior:** The frozen bt-fix-328 product has documented gameplay and matched timing evidence from DATA. Each of three 120-second candidate walks recorded two pauses over 33 ms, versus three in each released v0.0.222 walk. Median positive managed-heap growth fell from approximately 273 MB to 141 MB. The handoff retains failed scenarios, baseline controls, restoration outcomes and limits on attribution.
- **Scope reviewed:** Round 15 correction of R14-F1 through R14-F3, including adjacent transaction finalization and recovery reporting, timing aggregation and artifact provenance, wasp pose and command observations, projected-menu visibility and provider activation, and the related crab attack evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** The cause of the slower ownership-check workload remains unproven.; The passing menu comparison changed two active providers and cannot independently isolate their effects.; The retained second-sting measurements establish visual separation without establishing the corresponding attack roll or damage.
- **Remaining owner review:** Judge the appearance of the changed animations and summoned creatures.; Decide whether the older real-time wasp contact fault and baseline test limitations warrant separate work.; Decide the draft PR's disposition and any subsequent merge or release authorization.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83`.

Codex CLI `0.179.0`, thread `01a2cdcf-58eb-78a1-bc00-111aa77ac4bb`, duration 232.5s, response sha256 `1c48674e174b68d44852d078b560887fd44c0a735d3a8cd1cd250e4047ed0d6d`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r15-d4ec58`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3ca3a381cbbd4e9347cc25d5816e96932398624c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All three round 14 findings are resolved. The discarded DATA launch now has an attributable restoration record, the wasp report distinguishes measured contact from combat outcomes, and the timing and menu conclusions reflect the limits of their controls. The required focused gate passed at the exact candidate. No remaining finding blocks owner review under the amended mission.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the candidate HEAD, parent, merge base and mission and amendment hashes. Inspected the complete round 15 repair and ran git diff --check successfully.",
      "Verified the controller receipt and matching log SHA-256 for the focused loader-compat gate at 3ca3a381cbbd4e9347cc25d5816e96932398624c. Production compilation succeeded and all 16 selected tests passed in 3.2 seconds overall.",
      "Recomputed the timing medians and ranges from the six retained DATA launches. Confirmed the reported pause counts, matching product and harness identities, continuous frame ranges, scene and buff checks, and exclusion of the discarded launch.",
      "Recomputed the command-start intervals and second-sting gaps across eight real-time observations. Compared staged and active providers across the candidate and released-build menu controls.",
      "Checked the 35-session extract against the previous commit. Only two explanatory notes changed, with all launch observations preserved. All 35 sessions report successful transactions and unchanged owner files."
    ],
    "inspected": [
      "The effective mission, all three owner amendments, repository validation instructions, developer report, controller evidence and pending findings ledger.",
      "The complete repair diff, the 27-case handoff, package and restoration receipts, matched timing records, open-case extracts and relevant session recipes.",
      "The frozen source history from 082af19da1796399941871242cda277e038bd21b through the candidate, including the separate harness serialization correction and release baseline registration."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. Native DATA results were assessed from committed extracts and receipts. The read-only review did not rerun Kingmaker, inspect private raw logs or independently inspect the owner's installation and saves.",
      "The focused gate covers production compilation and selected domain tests. Complete harness compilation, native behavior and release qualification are outside that gate.",
      "The menu extract establishes that TweakOrTreat was staged and absent from the active provider list. Its separate assembly-load flags are unavailable in the extract. The crab failure extracts also omit the tail of the detailed diagnostic record.",
      "The benchmark covers one walking scene on DATA. Human visual acceptance, other workloads and the explicitly identified offline-only cases remain outside its conclusions."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Inspected Invoke-LoaderCompatSession.ps1 and LoaderCompat.Transaction.ps1 to verify the distinction between scenario failure, restoration verification and transaction completion.",
      "Inspected SummonSameTurnActivationScenario.cs, StingContactVerdict.cs, GiantWaspVisualSting.cs and StrikeCourse.cs for event attribution, command timing and the visual contact threshold.",
      "Inspected LoaderIdentity.cs, the projected-menu fixture, SpiderSummonerCatalog.cs and SpiderSummonerIntegration.cs for provider reporting, projected slot counts and feature-dependent visibility. Checked the adjacent crab attack observer and its recorded failure path."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R14-F1",
      "rationale": "The discarded 20261231T122838Z entry now identifies the released package and DLL, original 9e84ba3c harness, 232-second launch and failed scenario. Its own extract records verified settings readback, 95 unchanged saves, unchanged installation, completed transaction, no host conflict and no recovery requirement. The package and original harness hashes match their respective records. The six accepted timing launches and all their figures remain unchanged."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R14-F2",
      "rationale": "The verdict and detailed explanation now limit the finding to visual contact and explicitly leave the second sting's hit and damage unknown. The four candidate gaps range from 0.714 to 0.836 m. Three released-build gaps range from 0.604 to 0.722 m, with one zero-gap control. The recorded command starts support 0.95 seconds for that control and 1.93 to 5.68 seconds for the others. The revised text identifies the unfinished-strike explanation as an inference."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R14-F3",
      "rationale": "The handoff limits the measured performance conclusion to the walk and acknowledges that machine contention remains an unproven explanation for the separate ownership workload. The menu table, explanation and session note disclose both missing active providers. The matched released-build failures support the baseline classification, while the Spider Summoner explanation is attributed to source inspection. The corrected package history also matches Git's record of unchanged mod source and subsequent recipe, release-record and harness changes."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r15-d4ec58",
  "round": 15,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The frozen bt-fix-328 product has documented gameplay and matched timing evidence from DATA. Each of three 120-second candidate walks recorded two pauses over 33 ms, versus three in each released v0.0.222 walk. Median positive managed-heap growth fell from approximately 273 MB to 141 MB. The handoff retains failed scenarios, baseline controls, restoration outcomes and limits on attribution.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the appearance of the changed animations and summoned creatures.",
      "Decide whether the older real-time wasp contact fault and baseline test limitations warrant separate work.",
      "Decide the draft PR's disposition and any subsequent merge or release authorization."
    ],
    "scope_reviewed": "Round 15 correction of R14-F1 through R14-F3, including adjacent transaction finalization and recovery reporting, timing aggregation and artifact provenance, wasp pose and command observations, projected-menu visibility and provider activation, and the related crab attack evidence.",
    "unresolved_questions": [
      "The cause of the slower ownership-check workload remains unproven.",
      "The passing menu comparison changed two active providers and cannot independently isolate their effects.",
      "The retained second-sting measurements establish visual separation without establishing the corresponding attack roll or damage."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
