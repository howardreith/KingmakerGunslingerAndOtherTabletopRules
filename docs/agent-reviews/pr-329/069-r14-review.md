<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r14-review part=1/1 sha256=6420b340a39e5999ad34b15bec06890a8406ad4cd5716a345be2131a5f925144 -->
### Codex GPT-6.3 Astra — review — round 14 — candidate `8057ebb923`

**Decision:** `changes_required` — The matched timing results are supported, and the recorded controls reproduce several candidate failures on the released build. One discarded DATA transaction lacks its restoration evidence, and the new handoff presents several conclusions more strongly than the observations support.

Continuation for Claude
Recover the existing session receipt for the discarded 122838Z walk and report its duration, restoration and transaction outcome. Keep its measurements excluded. Correct the handoff to distinguish observed sting geometry from mechanical hits and damage, and distinguish the matched walking results from explanations of the earlier ownership slowdown and menu discrepancy. Use existing records where available and qualify anything they cannot establish. Preserve the frozen product, the six valid timing runs and all failure records. These corrections do not require new gameplay changes, installed-game testing or a release.

#### Findings

**R14-F1** · P1 · evidence_gap · blocks readiness — The discarded timing launch lacks its restoration receipt
- Location: `evidence/tabletop-performance/timing-bt-fix-328-20261231.json:692`; acceptance: —
- Basis: `required_evidence` — mission,amendment:3,exit:2; origin: scope_change (OWNER AMENDMENT 3 authorized the matched timing work. This additional failed DATA transaction first appears in the resulting evidence, and the mission's failure and restoration reporting requirements remain applicable.)
- Consequence: The owner cannot verify that the failed measurement completed its own restoration or reconcile the full validation history. Later successful transactions cannot supply that missing receipt.
- Evidence: The discarded object at lines 692–695 has only session and why. Invoke-LoaderCompatSession.ps1 lines 467–500 records ownership, registry restoration, owner integrity and transaction outcome independently of the scenario verdict.
- Trigger: The first v0.0.222 walk completed gameplay and then failed while serializing its summary.
- Expected: Every executed DATA transaction, including a failed benchmark attempt, has an attributable result, duration and restoration record, with any uncertainty disclosed.
- Actual: The discarded entry records the session ID and the summary-writing failure only. Its launch duration, transaction completion, registry restoration and installation/save integrity results are absent. The six later timing receipts and the separate 35-session extract do not include this session.
- Why it blocks / does not: The mission explicitly requires reporting durations, restoration receipts and failures. Discarding measurements does not remove the restoration obligation for a game process that ran.
- Requested correction: Add the sanitized completion and duration information from the existing 122838Z session records, identifying its original harness. Keep the failed measurement excluded from the comparison. If any outcome cannot be recovered, report its actual unknown status and the applicable recovery evidence.
- Requested evidence: The 20261231T122838Z runner summary or an attributable extract showing launch duration, transaction outcome, registry verification, owner installation and save integrity, and any retained recovery or cleanup failure.

**R14-F2** · P2 · evidence_gap · blocks readiness — The wasp contact measurements do not establish hits or damage
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:639`; acceptance: T13
- Basis: `regression` — file:docs/TABLETOP-PERFORMANCE-HANDOFF.md; origin: repair_regression (The newly added round 14 verdict and native failure explanation introduce affirmative mechanical claims that the earlier handoff did not make.)
- Consequence: An animation observation is presented to the owner as verification of combat resolution. A missed sting can produce the same recorded geometry without establishing either a hit or damage.
- Evidence: SummonSameTurnActivationScenario.cs lines 1879–1906 admits stings independently of IsHit. The separate hit diagnostic is absent from the committed sting extracts. For example, bt-fix-328-open-cases-20261231.json lines 1526–1550 records the 0.723 m gap without a hit or damage result. The mission explicitly notes that missed attacks count for animation measurement.
- Trigger: A second real-time sting resolves with a measured visual gap, including when the underlying attack misses.
- Expected: The handoff reports the measured pose gap and matched baseline result, and attributes mechanical hit or damage outcomes only to correlated native observations.
- Actual: The verdict and failure explanation say the short sting hits and its damage counts. The retained sting records contain command identity, start times and geometry. The observer accepts resolved stings regardless of attack-roll success, and the supplied checks do not establish damage for those events.
- Why it blocks / does not: The required handoff must accurately distinguish the observed visual failure and baseline comparison from mechanical outcomes that remain unverified.
- Requested correction: Narrow the statements at lines 16 and 638–640 to the observed contact results. Alternatively, retain the existing correlated hit and damage observations supporting those statements. Qualify the precise impact separation if only command-start times are available.
- Requested evidence: A corrected handoff separating animation from combat resolution, or existing native records matching the relevant second sting to its attack roll, damage outcome and any claimed impact timing.

**R14-F3** · P2 · defect · blocks readiness — The handoff overstates what the timing and menu controls isolate
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:678`; acceptance: T15, T16
- Basis: `regression` — file:docs/TABLETOP-PERFORMANCE-HANDOFF.md; origin: repair_regression (The new timing conclusion and explanation of the isolation run were added in this round's handoff and evidence. The earlier ownership observation was explicitly tentative.)
- Consequence: The handoff closes two causal questions more confidently than the comparisons permit. This can obscure a workload-specific performance problem or misdirect a subsequent compatibility investigation.
- Evidence: The ownership observations at lines 585–587 concern 81 versus 298 frames and a materials pass of 4.2 versus 1.1 ms. The timing recipe measures a firearm party walking. The open-case extract lists both providers active in the failing projected menu at lines 1387–1400, while lines 2818–2851 show TweakOrTreat staged but absent from the passing launch, alongside the removed Races Unleashed provider. The released-build menu control independently supports the baseline failure classification.
- Trigger: The matched walking benchmark is used to explain an earlier materials and command workload, and a passing projected-menu launch changes two active providers.
- Expected: The report limits conclusions to the measured workload, distinguishes plausible explanations from demonstrated causes and identifies material differences in active providers.
- Actual: The timing section says machine load caused the earlier ownership slowdown. The matched walk compares v0.0.222 with bt-fix-328 and does not exercise the bt-fix-327 versus bt-fix-328 ownership workload. The menu explanation also treats the 181901Z run as isolating Races Unleashed, although TweakOrTreat was staged but absent from its active-mod list.
- Why it blocks / does not: The performance handoff is a required deliverable. Its new causal conclusions need to reflect the workloads and providers actually compared. The valid timing and baseline observations can be preserved without additional launches.
- Requested correction: Keep the measured walking result and describe machine contention as a possible explanation for the ownership slowdown. At lines 641–642 and in the 181901Z note, disclose the second active-provider difference and distinguish the Spider Summoner explanation supported by source inspection from what the comparison alone establishes. Also clarify that the frozen mod source stayed unchanged while the timing harness and recipes subsequently changed.
- Requested evidence: A corrected handoff and matching evidence annotations that preserve the observed timing figures and baseline failures while accurately identifying the comparison limits. Existing direct observations may support stronger conclusions if available.

#### Evidence assessment

- **Inspected:** Mission, all three owner amendments, repository instructions, checkpoint report, transcript guide, prior findings ledger, controller gate evidence and the 256-file feature diff.; The 27-case handoff, package and provider identities, historical timing records, frozen-build receipts, new session recipes, timing extract and open-case controls.; The disposable session runner's independent scenario, transaction, registry and owner-integrity reporting paths.
- **Executed verification:** Verified the controller's focused receipt and matching log for commit 8057ebb923c0f033c66461121d1b4c5be93f9e2f. Production compilation succeeded and all 16 selected loader-compat tests passed in a 3.9-second gate.; Verified through Git that the candidate's mod source and tests match the frozen 082af19da build, and that the v0.0.222 tag resolves to the stated master commit. The feature diff passed Git's whitespace check.; Recomputed the six recorded DATA walk comparisons, including sample counts, elapsed spans, slow-frame counts and intervals, heap figures, walker movement, scene fields and restoration flags. All six recorded valid walks used the corrected harness.; Checked the 35 additional DATA session records against their recipes. They contain 76 launches, 21 passing sessions and 14 failing sessions. All 35 report successful transactions, restored settings and unchanged owner saves and installation.; Compared the archived bt-fix-327 and bt-fix-328 gameplay extracts with the mission's shot, payment, nested attack, hand-edit, pause, casting, mounted movement, cartridge and registration requirements.
- **Source inspection only:** Reviewed firearm event identity and payment, Black Tentacles membership and held-item decisions, mounted guards, Acadamae slot resolution, Bodyguard, elemental and Brown-Fur checks, registration, visual ownership, summon presentation and map/gamepad callers.; Reviewed probe cleanup registration, interrupted quieting, timed-window boundaries, frame accounting, endpoint buff capture and the corrected JSON summary writer.; Reviewed the wasp attack admission and pose correlation, projected-menu fixture and Spider Summoner integration, plus the guarded compatibility staging and restoration paths.
- **Required gaps:** The discarded 20261231T122838Z timing transaction has no supplied duration or restoration outcome.; The handoff's affirmative wasp hit and damage statements exceed the retained native observations.; The handoff treats two comparisons with different workloads or active providers as conclusive causal findings.
- **Limitations:** The foreground transcript was withheld. Native results were assessed from committed extracts and controller receipts. I did not independently run Kingmaker, build the project, inspect DATA or access private evidence.; The focused gate compiles production and selected linked helpers. It does not establish compilation of the entire harness, full-suite qualification or native behavior.; The timing comparison covers one DATA scene and six measured launches. The raw frame files and private screenshots were unavailable for independent inspection.; The historical bt-fix-327 time overrun and installed-session exceptions remain disclosed in the earlier records. They are separate from the new disposable-copy results.

#### Summary

- **Delivered behavior:** The frozen merged mod retains the reviewed gameplay corrections. The recorded DATA walks show three pauses per released-build launch and two per candidate launch, with overlapping median frame times. The additional native records retain failures and reproduce the recurring wasp contact gap and several menu and presentation failures on v0.0.222. I found no new supported gameplay regression in the reviewed implementation.
- **Scope reviewed:** Reviewed the complete feature diff under the three owner amendments, with particular attention to the new timing writer, release baseline, disposable session recipes, native failure controls and handoff. Adjacent paths included weapon payment and suppression, nested tentacle damage and mounted movement, prepared-spell slots, visual resource release, summon attack correlation, projected-menu filtering, gamepad selection, runtime isolation and transaction restoration.
- **Pending later-phase work:** none
- **Unresolved questions:** What did the failed 122838Z timing transaction report for restoration and duration?; Do existing native records establish mechanical hits and damage for the measured short stings?; The cause of the earlier ownership slowdown remains unconfirmed by the matched walking benchmark.
- **Remaining owner review:** Visual acceptance of the wasp, crab, brachiosaurus, giants, coats and rim lighting.; Whether to pursue the older real-time wasp contact issue and baseline test-fixture problems separately.; Disposition of the disclosed historical validation exceptions and any eventual merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `f9b3e37e71a40807c1521d4ede512dc91ad0e4058e22ab052968b3c619145c83`.

Codex CLI `0.179.0`, thread `01a2cdc3-954e-7161-93bb-4569630c7fa4`, duration 618.9s, response sha256 `d011f35ee9a14e98850745c1caf7d34137c26452bde885b9177be6619723cef8`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r14-127b1c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "8057ebb923c0f033c66461121d1b4c5be93f9e2f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The matched timing results are supported, and the recorded controls reproduce several candidate failures on the released build. One discarded DATA transaction lacks its restoration evidence, and the new handoff presents several conclusions more strongly than the observations support.\n\nContinuation for Claude\nRecover the existing session receipt for the discarded 122838Z walk and report its duration, restoration and transaction outcome. Keep its measurements excluded. Correct the handoff to distinguish observed sting geometry from mechanical hits and damage, and distinguish the matched walking results from explanations of the earlier ownership slowdown and menu discrepancy. Use existing records where available and qualify anything they cannot establish. Preserve the frozen product, the six valid timing runs and all failure records. These corrections do not require new gameplay changes, installed-game testing or a release.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's focused receipt and matching log for commit 8057ebb923c0f033c66461121d1b4c5be93f9e2f. Production compilation succeeded and all 16 selected loader-compat tests passed in a 3.9-second gate.",
      "Verified through Git that the candidate's mod source and tests match the frozen 082af19da build, and that the v0.0.222 tag resolves to the stated master commit. The feature diff passed Git's whitespace check.",
      "Recomputed the six recorded DATA walk comparisons, including sample counts, elapsed spans, slow-frame counts and intervals, heap figures, walker movement, scene fields and restoration flags. All six recorded valid walks used the corrected harness.",
      "Checked the 35 additional DATA session records against their recipes. They contain 76 launches, 21 passing sessions and 14 failing sessions. All 35 report successful transactions, restored settings and unchanged owner saves and installation.",
      "Compared the archived bt-fix-327 and bt-fix-328 gameplay extracts with the mission's shot, payment, nested attack, hand-edit, pause, casting, mounted movement, cartridge and registration requirements."
    ],
    "inspected": [
      "Mission, all three owner amendments, repository instructions, checkpoint report, transcript guide, prior findings ledger, controller gate evidence and the 256-file feature diff.",
      "The 27-case handoff, package and provider identities, historical timing records, frozen-build receipts, new session recipes, timing extract and open-case controls.",
      "The disposable session runner's independent scenario, transaction, registry and owner-integrity reporting paths."
    ],
    "limitations": [
      "The foreground transcript was withheld. Native results were assessed from committed extracts and controller receipts. I did not independently run Kingmaker, build the project, inspect DATA or access private evidence.",
      "The focused gate compiles production and selected linked helpers. It does not establish compilation of the entire harness, full-suite qualification or native behavior.",
      "The timing comparison covers one DATA scene and six measured launches. The raw frame files and private screenshots were unavailable for independent inspection.",
      "The historical bt-fix-327 time overrun and installed-session exceptions remain disclosed in the earlier records. They are separate from the new disposable-copy results."
    ],
    "required_gaps": [
      "The discarded 20261231T122838Z timing transaction has no supplied duration or restoration outcome.",
      "The handoff's affirmative wasp hit and damage statements exceed the retained native observations.",
      "The handoff treats two comparisons with different workloads or active providers as conclusive causal findings."
    ],
    "source_inspection_only": [
      "Reviewed firearm event identity and payment, Black Tentacles membership and held-item decisions, mounted guards, Acadamae slot resolution, Bodyguard, elemental and Brown-Fur checks, registration, visual ownership, summon presentation and map/gamepad callers.",
      "Reviewed probe cleanup registration, interrupted quieting, timed-window boundaries, frame accounting, endpoint buff capture and the corrected JSON summary writer.",
      "Reviewed the wasp attack admission and pose correlation, projected-menu fixture and Spider Summoner integration, plus the guarded compatibility staging and restoration paths."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The discarded entry records the session ID and the summary-writing failure only. Its launch duration, transaction completion, registry restoration and installation/save integrity results are absent. The six later timing receipts and the separate 35-session extract do not include this session.",
      "basis": {
        "consequence": "The owner cannot verify that the failed measurement completed its own restoration or reconcile the full validation history. Later successful transactions cannot supply that missing receipt.",
        "evidence": "The discarded object at lines 692\u2013695 has only session and why. Invoke-LoaderCompatSession.ps1 lines 467\u2013500 records ownership, registry restoration, owner integrity and transaction outcome independently of the scenario verdict.",
        "kind": "required_evidence",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 3 authorized the matched timing work. This additional failed DATA transaction first appears in the resulting evidence, and the mission's failure and restoration reporting requirements remain applicable.",
        "reference": "mission,amendment:3,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires reporting durations, restoration receipts and failures. Discarding measurements does not remove the restoration obligation for a game process that ran.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Every executed DATA transaction, including a failed benchmark attempt, has an attributable result, duration and restoration record, with any uncertainty disclosed.",
      "id": "R14-F1",
      "location": {
        "file": "evidence/tabletop-performance/timing-bt-fix-328-20261231.json",
        "line": 692
      },
      "priority": "P1",
      "requested_correction": "Add the sanitized completion and duration information from the existing 122838Z session records, identifying its original harness. Keep the failed measurement excluded from the comparison. If any outcome cannot be recovered, report its actual unknown status and the applicable recovery evidence.",
      "requested_evidence": "The 20261231T122838Z runner summary or an attributable extract showing launch duration, transaction outcome, registry verification, owner installation and save integrity, and any retained recovery or cleanup failure.",
      "title": "The discarded timing launch lacks its restoration receipt",
      "trigger": "The first v0.0.222 walk completed gameplay and then failed while serializing its summary."
    },
    {
      "acceptance_ids": [
        "T13"
      ],
      "actual": "The verdict and failure explanation say the short sting hits and its damage counts. The retained sting records contain command identity, start times and geometry. The observer accepts resolved stings regardless of attack-roll success, and the supplied checks do not establish damage for those events.",
      "basis": {
        "consequence": "An animation observation is presented to the owner as verification of combat resolution. A missed sting can produce the same recorded geometry without establishing either a hit or damage.",
        "evidence": "SummonSameTurnActivationScenario.cs lines 1879\u20131906 admits stings independently of IsHit. The separate hit diagnostic is absent from the committed sting extracts. For example, bt-fix-328-open-cases-20261231.json lines 1526\u20131550 records the 0.723 m gap without a hit or damage result. The mission explicitly notes that missed attacks count for animation measurement.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The newly added round 14 verdict and native failure explanation introduce affirmative mechanical claims that the earlier handoff did not make.",
        "reference": "file:docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "The required handoff must accurately distinguish the observed visual failure and baseline comparison from mechanical outcomes that remain unverified.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The handoff reports the measured pose gap and matched baseline result, and attributes mechanical hit or damage outcomes only to correlated native observations.",
      "id": "R14-F2",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 639
      },
      "priority": "P2",
      "requested_correction": "Narrow the statements at lines 16 and 638\u2013640 to the observed contact results. Alternatively, retain the existing correlated hit and damage observations supporting those statements. Qualify the precise impact separation if only command-start times are available.",
      "requested_evidence": "A corrected handoff separating animation from combat resolution, or existing native records matching the relevant second sting to its attack roll, damage outcome and any claimed impact timing.",
      "title": "The wasp contact measurements do not establish hits or damage",
      "trigger": "A second real-time sting resolves with a measured visual gap, including when the underlying attack misses."
    },
    {
      "acceptance_ids": [
        "T15",
        "T16"
      ],
      "actual": "The timing section says machine load caused the earlier ownership slowdown. The matched walk compares v0.0.222 with bt-fix-328 and does not exercise the bt-fix-327 versus bt-fix-328 ownership workload. The menu explanation also treats the 181901Z run as isolating Races Unleashed, although TweakOrTreat was staged but absent from its active-mod list.",
      "basis": {
        "consequence": "The handoff closes two causal questions more confidently than the comparisons permit. This can obscure a workload-specific performance problem or misdirect a subsequent compatibility investigation.",
        "evidence": "The ownership observations at lines 585\u2013587 concern 81 versus 298 frames and a materials pass of 4.2 versus 1.1 ms. The timing recipe measures a firearm party walking. The open-case extract lists both providers active in the failing projected menu at lines 1387\u20131400, while lines 2818\u20132851 show TweakOrTreat staged but absent from the passing launch, alongside the removed Races Unleashed provider. The released-build menu control independently supports the baseline failure classification.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The new timing conclusion and explanation of the isolation run were added in this round's handoff and evidence. The earlier ownership observation was explicitly tentative.",
        "reference": "file:docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "The performance handoff is a required deliverable. Its new causal conclusions need to reflect the workloads and providers actually compared. The valid timing and baseline observations can be preserved without additional launches.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The report limits conclusions to the measured workload, distinguishes plausible explanations from demonstrated causes and identifies material differences in active providers.",
      "id": "R14-F3",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 678
      },
      "priority": "P2",
      "requested_correction": "Keep the measured walking result and describe machine contention as a possible explanation for the ownership slowdown. At lines 641\u2013642 and in the 181901Z note, disclose the second active-provider difference and distinguish the Spider Summoner explanation supported by source inspection from what the comparison alone establishes. Also clarify that the frozen mod source stayed unchanged while the timing harness and recipes subsequently changed.",
      "requested_evidence": "A corrected handoff and matching evidence annotations that preserve the observed timing figures and baseline failures while accurately identifying the comparison limits. Existing direct observations may support stronger conclusions if available.",
      "title": "The handoff overstates what the timing and menu controls isolate",
      "trigger": "The matched walking benchmark is used to explain an earlier materials and command workload, and a passing projected-menu launch changes two active providers."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r14-127b1c",
  "round": 14,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The frozen merged mod retains the reviewed gameplay corrections. The recorded DATA walks show three pauses per released-build launch and two per candidate launch, with overlapping median frame times. The additional native records retain failures and reproduce the recurring wasp contact gap and several menu and presentation failures on v0.0.222. I found no new supported gameplay regression in the reviewed implementation.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of the wasp, crab, brachiosaurus, giants, coats and rim lighting.",
      "Whether to pursue the older real-time wasp contact issue and baseline test-fixture problems separately.",
      "Disposition of the disclosed historical validation exceptions and any eventual merge or release."
    ],
    "scope_reviewed": "Reviewed the complete feature diff under the three owner amendments, with particular attention to the new timing writer, release baseline, disposable session recipes, native failure controls and handoff. Adjacent paths included weapon payment and suppression, nested tentacle damage and mounted movement, prepared-spell slots, visual resource release, summon attack correlation, projected-menu filtering, gamepad selection, runtime isolation and transaction restoration.",
    "unresolved_questions": [
      "What did the failed 122838Z timing transaction report for restoration and duration?",
      "Do existing native records establish mechanical hits and damage for the measured short stings?",
      "The cause of the earlier ownership slowdown remains unconfirmed by the matched walking benchmark."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
