<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r03-review part=1/1 sha256=7027b4d3a50b26cf3eee6568782f721f2a39e429161984364bab2a8607d5505a -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `f0c9967c1c`

**Decision:** `changes_required` — Both pending evidence repairs are verified. The newly disclosed DATA records also establish a separate restoration defect in the installed-game scenarios added by this PR. The runner can report successful restoration while owner configuration changes persist.

## Continuation for Claude

Address R3-F1 within the existing mission and permissions. Prevent the newly admitted installed-game scenarios from proceeding without protection and verification of the current UMM Params.xml and native game settings. Refusing those selections before staging is an acceptable narrow alternative if the necessary protection cannot be provided within scope. Demonstrate the behavior with isolated positive and negative checks, including a simulated startup rewrite and a restoration failure. Preserve the historical evidence and both verified repairs. Do not apply historical settings to the live installation, initiate another game run, or assume a new validation allowance. The owner retains the decision about the existing DATA configuration differences.

#### Findings

**R3-F1** · P1 · defect · blocks readiness — New installed-game profile selections can leave owner configuration changed
- Location: `scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:80`; acceptance: —
- Basis: `protected_guarantee` — guarantee:unsafe_restoration,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md,evidence:source:evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:252; origin: new_evidence (Round 3 first supplies a before-and-after comparison establishing persistent owner configuration changes during the installed runs that included the PR's newly admitted scenarios. This makes the uncovered restoration path a demonstrated safety risk in the feature diff. It is distinct from R1-F2's request to reconcile and accurately report the Acadamae evidence.)
- Consequence: A newly supported validation run can leave the owner's display preferences or mod configuration changed while reporting successful restoration. A later run can then accept the altered state as its intake.
- Evidence: The new receipt at evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:252–282 and docs/TABLETOP-PERFORMANCE-HANDOFF.md:278–299 establish the persistent differences across the five installed starts. The feature diff adds Bodyguard, two Brown-Fur scenarios and Nereid to Invoke-KingmakerCompatibilityProfile.ps1:80–84. Its lines 392–401 and 719–750 restrict registry protection to other scenarios. CompatibilityProfile.Common.ps1:466–485 and 604–629 show the narrower intake and successful restoration verdict. The script blob is 88d8c7cd19c138073541a3420cda1b4bfa2476a7 at both 961d30a96 and H.
- Trigger: Run a newly admitted Bodyguard or Brown-Fur scenario with a reduced mod profile on an installation whose UMM configuration contains additional mods. Game startup can rewrite Params.xml to reflect the staged set and update native settings before the wrapper restores the original Mods directory.
- Expected: Every newly admitted installed-game scenario protects and verifies the current owner configuration before successful completion, or refuses entry before staging when those protections are unavailable.
- Actual: The PR adds four installed-profile selections at lines 80–84. These selections run against the human installation and fall outside the conditional native-settings restoration boundary. The compatibility transaction restores Mods and the managed sound bank, then records restorationVerified and releases ownership without checking the installed UMM Params.xml or these scenarios' native settings. The newly supplied bt-fix-326 comparison records a resolution change from 1920×1080 to 1920×1200 and a reduction of Params.xml from 3,243 to 845 bytes, losing 15 mod entries, despite verified transaction receipts. The current runner has the same bytes as that build.
- Why it blocks / does not: The repository requires protection of the human installation and exact restoration of current intake. The newly admitted scenarios expose a path that has already left persistent configuration differences. A handoff warning to keep a copy before future runs does not enforce that guarantee.
- Requested correction: Protect the current UMM Params.xml and native game settings for the installed-profile scenarios added by this PR, with independent cleanup and verification under the applicable transaction ownership. Alternatively, withdraw or refuse those new selections before mutation until a protected route is available. Keep historical owner configuration recovery separate and subject to owner direction.
- Requested evidence: Provide isolated fixture evidence for a newly admitted selection showing that simulated removal of unrelated UMM entries and a changed display setting are restored on normal and exceptional exits, and that a failed restoration cannot produce a successful verdict. If the selections are refused instead, demonstrate rejection before staging and preservation of existing supported selections. No live launch or historical settings import is requested.

#### Prior finding assessments

- **R1-F2** — `fix_verified` — The comparison names both surrounding export hashes and accounts for all 66 values. Only Unity's session count and session identifier differ across bt-fix-327 Acadamae. The handoff now explicitly limits the installed transaction's verification, preserves the UMM log exception, identifies the counters as unrestored and separately discloses the earlier owner configuration changes. This resolves the requested evidence discrepancy.
- **R1-F3** — `fix_verified` — The Acadamae session now includes a source-identified launch-log extract showing Call of the Wild 1.14.4c-2.1 active, both mods successfully loaded, and two Call of the Wild postfixes on RequireFullRoundAction alongside the product hooks. The installed UMM 0.33.0 and Harmony hashes match the repository profile. The four disposable-copy sessions remain correctly attributed to UMM 0.31.1.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript guide, controller gate artifacts and prior findings ledger.; The complete f995c73bd..f0c9967c1 repair, both bt-fix-327 evidence files, the handoff's historical results, 27-case table, restoration disclosures and time ledger.; The feature diff for the installed compatibility-profile admissions, loader profiles, transaction and registry comparison code, profile restoration and recovery paths, runtime attribution collector, Acadamae patch audit and combat-log assertions.
- **Executed verification:** The controller receipt and matching log SHA-256 confirm the focused loader-compat gate at f0c9967c1c9e31789568b13572c3b6a41132b56e on DATA. Production compiled and 16 of 3,611 registered tests passed with zero failures in a 5.0-second gate.; Read-only checks confirmed the mission hash, candidate identity, clean repair diff checks, identical product source trees at d11cb3c0e and H, and identical compatibility-profile runner bytes at the bt-fix-326 source and H.; Cross-checked the committed JSON records. All four disposable-copy identities match the recorded package, DLL, harness and UMM 0.31.1 hashes. The installed loader and Harmony hashes match the repository's owner033 profile. The Acadamae result falls within the recorded transaction and contains 20 passing assertions.; The registry comparison references the preceding ownership readback and following mounted-session intake. All three subsequent sessions retain that intake digest. The four save manifests have one common digest.; The committed cumulative ledger plus the current controller gate totals approximately 1,909.6 seconds, about 110 seconds over the original allowance.
- **Source inspection only:** Traced the newly admitted profile selections through the exact installed-game restriction, staging, runtime invocation, conditional registry restoration and final restoration verdict.; Compared the profile runner with the repository's separate UMM protection helpers and inspected the existing compatibility transaction fixtures. Their successful restoration checks cover Mods and the managed sound bank without exercising the newly disclosed startup changes.; Verified that the Acadamae audit reports actual Harmony patch owners and that the save-free combat-log assertion measures publication attempts. The nine unavailable-view errors do not establish visible combat-log output.
- **Required gaps:** The newly admitted installed-game scenarios lack a demonstrated safe restoration boundary for UMM Params.xml and native game settings. The existing transaction can report restoration success despite changes to both.
- **Limitations:** The foreground developer transcript was withheld. The raw private DATA exports, installation manifests and launch logs were unavailable. Native conclusions rely on the source-identified sanitized extracts and their consistency with the repository code.; No build, game launch, network access, live installation inspection or restoration was performed by the reviewer. The current focused gate does not qualify the native profile runner.; The earlier DATA comparison identifies changes across five installed-game starts. It does not establish which individual start changed the resolution or why.; The five native results belong to bt-fix-327 at d11cb3c0e with harness ab736eee. The later harness corrections have offline coverage only.

#### Summary

- **Delivered behavior:** The repair reconciles Acadamae's registry differences and verifies its Call of the Wild activation and loader identity. The five DATA gameplay results remain bound to bt-fix-327. The newly disclosed historical records also reveal an unresolved safety defect in the installed-profile selections added by the feature.
- **Scope reviewed:** Round 3 documentation and evidence changes, both pending findings, adjacent session and loader identities, the native registry comparison, Acadamae activation and combat-log paths, and the newly implicated installed-profile admissions, staging, restoration, recovery and offline fixtures. The new historical configuration evidence warranted the targeted inspection of the wider feature diff.
- **Pending later-phase work:** none
- **Unresolved questions:** The historical records do not establish why the installed game's resolution changed or whether the owner wants the former settings reinstated.
- **Remaining owner review:** Decide whether to recover the earlier DATA resolution and UMM Params.xml after checking the current owner state. No historical restoration was attempted.; Review the disclosed validation overrun and decide whether to approve any further DATA work, including deferred gameplay scenarios and frozen-build timing.; Human visual acceptance and any merge or release decision remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c28d-5d7c-7712-bd8d-bfb0aaa6bc71`, duration 341.1s, response sha256 `e783d89d9f391930043b8133d1d128fedf77cf9d80684ae6990b096b4b5e088e`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r03-fd34b2`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f0c9967c1c9e31789568b13572c3b6a41132b56e",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Both pending evidence repairs are verified. The newly disclosed DATA records also establish a separate restoration defect in the installed-game scenarios added by this PR. The runner can report successful restoration while owner configuration changes persist.\n\n## Continuation for Claude\n\nAddress R3-F1 within the existing mission and permissions. Prevent the newly admitted installed-game scenarios from proceeding without protection and verification of the current UMM Params.xml and native game settings. Refusing those selections before staging is an acceptable narrow alternative if the necessary protection cannot be provided within scope. Demonstrate the behavior with isolated positive and negative checks, including a simulated startup rewrite and a restoration failure. Preserve the historical evidence and both verified repairs. Do not apply historical settings to the live installation, initiate another game run, or assume a new validation allowance. The owner retains the decision about the existing DATA configuration differences.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log SHA-256 confirm the focused loader-compat gate at f0c9967c1c9e31789568b13572c3b6a41132b56e on DATA. Production compiled and 16 of 3,611 registered tests passed with zero failures in a 5.0-second gate.",
      "Read-only checks confirmed the mission hash, candidate identity, clean repair diff checks, identical product source trees at d11cb3c0e and H, and identical compatibility-profile runner bytes at the bt-fix-326 source and H.",
      "Cross-checked the committed JSON records. All four disposable-copy identities match the recorded package, DLL, harness and UMM 0.31.1 hashes. The installed loader and Harmony hashes match the repository's owner033 profile. The Acadamae result falls within the recorded transaction and contains 20 passing assertions.",
      "The registry comparison references the preceding ownership readback and following mounted-session intake. All three subsequent sessions retain that intake digest. The four save manifests have one common digest.",
      "The committed cumulative ledger plus the current controller gate totals approximately 1,909.6 seconds, about 110 seconds over the original allowance."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, transcript guide, controller gate artifacts and prior findings ledger.",
      "The complete f995c73bd..f0c9967c1 repair, both bt-fix-327 evidence files, the handoff's historical results, 27-case table, restoration disclosures and time ledger.",
      "The feature diff for the installed compatibility-profile admissions, loader profiles, transaction and registry comparison code, profile restoration and recovery paths, runtime attribution collector, Acadamae patch audit and combat-log assertions."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The raw private DATA exports, installation manifests and launch logs were unavailable. Native conclusions rely on the source-identified sanitized extracts and their consistency with the repository code.",
      "No build, game launch, network access, live installation inspection or restoration was performed by the reviewer. The current focused gate does not qualify the native profile runner.",
      "The earlier DATA comparison identifies changes across five installed-game starts. It does not establish which individual start changed the resolution or why.",
      "The five native results belong to bt-fix-327 at d11cb3c0e with harness ab736eee. The later harness corrections have offline coverage only."
    ],
    "required_gaps": [
      "The newly admitted installed-game scenarios lack a demonstrated safe restoration boundary for UMM Params.xml and native game settings. The existing transaction can report restoration success despite changes to both."
    ],
    "source_inspection_only": [
      "Traced the newly admitted profile selections through the exact installed-game restriction, staging, runtime invocation, conditional registry restoration and final restoration verdict.",
      "Compared the profile runner with the repository's separate UMM protection helpers and inspected the existing compatibility transaction fixtures. Their successful restoration checks cover Mods and the managed sound bank without exercising the newly disclosed startup changes.",
      "Verified that the Acadamae audit reports actual Harmony patch owners and that the save-free combat-log assertion measures publication attempts. The nine unavailable-view errors do not establish visible combat-log output."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The PR adds four installed-profile selections at lines 80\u201384. These selections run against the human installation and fall outside the conditional native-settings restoration boundary. The compatibility transaction restores Mods and the managed sound bank, then records restorationVerified and releases ownership without checking the installed UMM Params.xml or these scenarios' native settings. The newly supplied bt-fix-326 comparison records a resolution change from 1920\u00d71080 to 1920\u00d71200 and a reduction of Params.xml from 3,243 to 845 bytes, losing 15 mod entries, despite verified transaction receipts. The current runner has the same bytes as that build.",
      "basis": {
        "consequence": "A newly supported validation run can leave the owner's display preferences or mod configuration changed while reporting successful restoration. A later run can then accept the altered state as its intake.",
        "evidence": "The new receipt at evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:252\u2013282 and docs/TABLETOP-PERFORMANCE-HANDOFF.md:278\u2013299 establish the persistent differences across the five installed starts. The feature diff adds Bodyguard, two Brown-Fur scenarios and Nereid to Invoke-KingmakerCompatibilityProfile.ps1:80\u201384. Its lines 392\u2013401 and 719\u2013750 restrict registry protection to other scenarios. CompatibilityProfile.Common.ps1:466\u2013485 and 604\u2013629 show the narrower intake and successful restoration verdict. The script blob is 88d8c7cd19c138073541a3420cda1b4bfa2476a7 at both 961d30a96 and H.",
        "kind": "protected_guarantee",
        "origin": "new_evidence",
        "origin_rationale": "Round 3 first supplies a before-and-after comparison establishing persistent owner configuration changes during the installed runs that included the PR's newly admitted scenarios. This makes the uncovered restoration path a demonstrated safety risk in the feature diff. It is distinct from R1-F2's request to reconcile and accurately report the Acadamae evidence.",
        "reference": "guarantee:unsafe_restoration,instruction:AGENTS.md,instruction:docs/VALIDATION-POLICY.md,evidence:source:evidence/tabletop-performance/bt-fix-327-receipts-20261229.json:252",
        "related_to": []
      },
      "blocking_rationale": "The repository requires protection of the human installation and exact restoration of current intake. The newly admitted scenarios expose a path that has already left persistent configuration differences. A handoff warning to keep a copy before future runs does not enforce that guarantee.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every newly admitted installed-game scenario protects and verifies the current owner configuration before successful completion, or refuses entry before staging when those protections are unavailable.",
      "id": "R3-F1",
      "location": {
        "file": "scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "line": 80
      },
      "priority": "P1",
      "requested_correction": "Protect the current UMM Params.xml and native game settings for the installed-profile scenarios added by this PR, with independent cleanup and verification under the applicable transaction ownership. Alternatively, withdraw or refuse those new selections before mutation until a protected route is available. Keep historical owner configuration recovery separate and subject to owner direction.",
      "requested_evidence": "Provide isolated fixture evidence for a newly admitted selection showing that simulated removal of unrelated UMM entries and a changed display setting are restored on normal and exceptional exits, and that a failed restoration cannot produce a successful verdict. If the selections are refused instead, demonstrate rejection before staging and preservation of existing supported selections. No live launch or historical settings import is requested.",
      "title": "New installed-game profile selections can leave owner configuration changed",
      "trigger": "Run a newly admitted Bodyguard or Brown-Fur scenario with a reduced mod profile on an installation whose UMM configuration contains additional mods. Game startup can rewrite Params.xml to reflect the staged set and update native settings before the wrapper restores the original Mods directory."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The comparison names both surrounding export hashes and accounts for all 66 values. Only Unity's session count and session identifier differ across bt-fix-327 Acadamae. The handoff now explicitly limits the installed transaction's verification, preserves the UMM log exception, identifies the counters as unrestored and separately discloses the earlier owner configuration changes. This resolves the requested evidence discrepancy."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The Acadamae session now includes a source-identified launch-log extract showing Call of the Wild 1.14.4c-2.1 active, both mods successfully loaded, and two Call of the Wild postfixes on RequireFullRoundAction alongside the product hooks. The installed UMM 0.33.0 and Harmony hashes match the repository profile. The four disposable-copy sessions remain correctly attributed to UMM 0.31.1."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r03-fd34b2",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair reconciles Acadamae's registry differences and verifies its Call of the Wild activation and loader identity. The five DATA gameplay results remain bound to bt-fix-327. The newly disclosed historical records also reveal an unresolved safety defect in the installed-profile selections added by the feature.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether to recover the earlier DATA resolution and UMM Params.xml after checking the current owner state. No historical restoration was attempted.",
      "Review the disclosed validation overrun and decide whether to approve any further DATA work, including deferred gameplay scenarios and frozen-build timing.",
      "Human visual acceptance and any merge or release decision remain with the owner."
    ],
    "scope_reviewed": "Round 3 documentation and evidence changes, both pending findings, adjacent session and loader identities, the native registry comparison, Acadamae activation and combat-log paths, and the newly implicated installed-profile admissions, staging, restoration, recovery and offline fixtures. The new historical configuration evidence warranted the targeted inspection of the wider feature diff.",
    "unresolved_questions": [
      "The historical records do not establish why the installed game's resolution changed or whether the owner wants the former settings reinstated."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
