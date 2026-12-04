<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-icons-completion-20261202-20261202171851-7f60 key=r01-review part=1/1 sha256=4898cbb7f5d5b41a538c7aa3be539304d727847a509c6b7254209b46c0b4e7d7 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `1995121a47`

**Decision:** `changes_required` — The six icon assignments and their native evidence are supported. One registered domain test now fails because it looks for the protected firearm icon names in the file that formerly owned the package list.

## Continuation for Codex

Update `firearm-feat-icons.semantic-publication` to verify the effective package inventory. Preserve coverage for the three supported firearm monograms and rejection of the two retired selectors. Run the controller’s focused gate on the corrected commit with a filter that includes this case. The correction can use the existing art, strict package measurements and native captures. Keep the shared copy and peer state intact.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — The package-list refactor breaks the firearm monogram protection test
- Location: `scripts/validate-package.ps1:352`; acceptance: A2, A3
- Trigger: Run `firearm-feat-icons.semantic-publication` against the candidate checkout, either by name or as part of the complete domain suite.
- Expected: The registered test passes for the valid package inventory and continues to detect loss of a supported monogram or inclusion of a retired selector.
- Actual: `Get-KmgPackageIconKeys` now owns the three supported names in `IconCatalog.Common.ps1`. `FirearmFeatIconTests.cs` line 177 still requires each quoted name to occur literally in `validate-package.ps1`. All three comparisons changed from true on the base to false on this candidate. The first failing assertion reports that the package validator does not require `firearm-monogram-pistol`.
- Why it blocks / does not: The package refactor deterministically breaks an existing check for protected icon exports. Any domain run that selects this case will fail even with the correct packaged files.
- Requested correction: Bring the test into agreement with the shared package-key authority. Check the effective inventory while retaining the three positive checks and both retired-selector exclusions.
- Requested evidence: Provide a focused controller receipt on the corrected commit showing production compilation and a PASS for `firearm-feat-icons.semantic-publication`.

#### Evidence assessment

- **Inspected:** Reviewed the full feature diff from target `832fdac4a3128a7b926ed1222acade78030f5a97`, including the catalog, briefs, exports, production assignments, package scripts, harness, evidence readers and remediation register.; Traced the six recipient GUIDs, the four separate Bleeding Wound arming markers, the hidden legacy Deadeye feature, and the Falling Petal item and enchantment through registration and publication.; Viewed the native portrait comparison and all six paired tooltip panels. Cross-checked the baseline and corrected admissions, loaded DLL and harness identities, UMM profile, fixture record, shared-copy reconciliation and isolated-copy cleanup.
- **Executed verification:** Verified the controller log SHA-256 against its receipt. At the exact candidate commit, production compiled and `eastern-weapons` passed 16 of 16 selected tests in a 28.8-second gate.; Independently ran the read-only catalog suite at the candidate. All 40 tests passed in 18.903 seconds. The offline NEW-04 evidence reader also passed against the corrected native and package records.; Compared the affected domain-test predicate against the base and candidate Git blobs. All three required monogram literals were present in the base package validator and absent from the candidate validator.; Verified that all 300 pre-existing files under `assets/game/icons` retained their Git blob IDs. Matched the six measured ZIP member lengths and hashes to the candidate files, and matched all seven comparison-panel digests and 24 screenshot references to their recorded inputs.; The retained strict development receipt records 56 passing tests at producer `8f50d5f81483d9e59c5c269a471da75e93f9982b`. Its three native launches recorded six visible slots, six text tooltips and six active facts recovered after a cold load with both modules OFF. Falling Petal shared the named weapon’s actual sprite in both module states.
- **Source inspection only:** Verified the normal action, hit, target-tick and confirmed-critical routes in source. The four Bleeding Wound arming markers are configured as visible on the gunslinger and remain separate from the four target effects.; Verified the domain case registration and its failure path in C# source. The reviewer executed the exact string-membership comparison against both revisions. The recorded focused gate did not select the C# case itself.
- **Required gaps:** R1-F1 requires a corrected package-protection assertion and a focused passing result for `firearm-feat-icons.semantic-publication`.
- **Limitations:** The native observations belong to the original development packages. Git comparison confirmed that the candidate retains the corrected producer’s product, art, harness and package-script bytes. The successor reports no runtime transaction, consistent with `runtime_restoration` being `not_applicable`.; For `20261201T061336Z`, `20261201T061601Z` and `20261201T065533Z`, the enrolled A4 exception records `exactOriginalSharedCopyRestoration: not-established`. The middle Lillend scenario failed while its protected installation, save and registry checks passed. The later isolated copy has its own removal receipt.; Direct buff application establishes presentation and the selected expiry and hydration observations. The earlier buff ledger supplies the separate combat-trigger and target-tick evidence.

#### Summary

- **Delivered behavior:** Deadeye Armed shares the action icon. The four Bleeding Wound target effects have distinct emblems. Falling Petal follows its named weapon’s final sprite, including the native fallback with Eastern Weapons OFF. The six native portrait slots measured 19 × 19 pixels, and each tooltip displayed the effect name and description.
- **Scope reviewed:** Complete NEW-04 child contract A1–A5, including the stopped predecessor’s evidence, the three-episode A4 exception, prior-sprint records and the exact-source successor gate.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge whether the heart, arm, boot and rib cage distinguish the four bleeds at ordinary portrait scale, and whether the shared Deadeye and Falling Petal images communicate their effects. All six assignments remain provisional. [Native portrait comparison](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/1995121a47c5d1a8e55bf439933443d945f592ce/docs/evidence/tabletop-followup-s4/new04-native-panels/portrait-slots.png)

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a238da-d432-7ee2-8293-6e040846464c`, duration 702.7s, response sha256 `c0e9085580d3c2272ba920c14ad72d1029a5ef8a8b97d5fafc28cafe4e494504`, request `kmg-codex-tabletop-followup-s4-icons-completion-20261202-20261202171851-7f60-r01-359b01`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1995121a47c5d1a8e55bf439933443d945f592ce",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The six icon assignments and their native evidence are supported. One registered domain test now fails because it looks for the protected firearm icon names in the file that formerly owned the package list.\n\n## Continuation for Codex\n\nUpdate `firearm-feat-icons.semantic-publication` to verify the effective package inventory. Preserve coverage for the three supported firearm monograms and rejection of the two retired selectors. Run the controller\u2019s focused gate on the corrected commit with a filter that includes this case. The correction can use the existing art, strict package measurements and native captures. Keep the shared copy and peer state intact.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller log SHA-256 against its receipt. At the exact candidate commit, production compiled and `eastern-weapons` passed 16 of 16 selected tests in a 28.8-second gate.",
      "Independently ran the read-only catalog suite at the candidate. All 40 tests passed in 18.903 seconds. The offline NEW-04 evidence reader also passed against the corrected native and package records.",
      "Compared the affected domain-test predicate against the base and candidate Git blobs. All three required monogram literals were present in the base package validator and absent from the candidate validator.",
      "Verified that all 300 pre-existing files under `assets/game/icons` retained their Git blob IDs. Matched the six measured ZIP member lengths and hashes to the candidate files, and matched all seven comparison-panel digests and 24 screenshot references to their recorded inputs.",
      "The retained strict development receipt records 56 passing tests at producer `8f50d5f81483d9e59c5c269a471da75e93f9982b`. Its three native launches recorded six visible slots, six text tooltips and six active facts recovered after a cold load with both modules OFF. Falling Petal shared the named weapon\u2019s actual sprite in both module states."
    ],
    "inspected": [
      "Reviewed the full feature diff from target `832fdac4a3128a7b926ed1222acade78030f5a97`, including the catalog, briefs, exports, production assignments, package scripts, harness, evidence readers and remediation register.",
      "Traced the six recipient GUIDs, the four separate Bleeding Wound arming markers, the hidden legacy Deadeye feature, and the Falling Petal item and enchantment through registration and publication.",
      "Viewed the native portrait comparison and all six paired tooltip panels. Cross-checked the baseline and corrected admissions, loaded DLL and harness identities, UMM profile, fixture record, shared-copy reconciliation and isolated-copy cleanup."
    ],
    "limitations": [
      "The native observations belong to the original development packages. Git comparison confirmed that the candidate retains the corrected producer\u2019s product, art, harness and package-script bytes. The successor reports no runtime transaction, consistent with `runtime_restoration` being `not_applicable`.",
      "For `20261201T061336Z`, `20261201T061601Z` and `20261201T065533Z`, the enrolled A4 exception records `exactOriginalSharedCopyRestoration: not-established`. The middle Lillend scenario failed while its protected installation, save and registry checks passed. The later isolated copy has its own removal receipt.",
      "Direct buff application establishes presentation and the selected expiry and hydration observations. The earlier buff ledger supplies the separate combat-trigger and target-tick evidence."
    ],
    "required_gaps": [
      "R1-F1 requires a corrected package-protection assertion and a focused passing result for `firearm-feat-icons.semantic-publication`."
    ],
    "source_inspection_only": [
      "Verified the normal action, hit, target-tick and confirmed-critical routes in source. The four Bleeding Wound arming markers are configured as visible on the gunslinger and remain separate from the four target effects.",
      "Verified the domain case registration and its failure path in C# source. The reviewer executed the exact string-membership comparison against both revisions. The recorded focused gate did not select the C# case itself."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "`Get-KmgPackageIconKeys` now owns the three supported names in `IconCatalog.Common.ps1`. `FirearmFeatIconTests.cs` line 177 still requires each quoted name to occur literally in `validate-package.ps1`. All three comparisons changed from true on the base to false on this candidate. The first failing assertion reports that the package validator does not require `firearm-monogram-pistol`.",
      "blocking_rationale": "The package refactor deterministically breaks an existing check for protected icon exports. Any domain run that selects this case will fail even with the correct packaged files.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The registered test passes for the valid package inventory and continues to detect loss of a supported monogram or inclusion of a retired selector.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/validate-package.ps1",
        "line": 352
      },
      "priority": "P2",
      "requested_correction": "Bring the test into agreement with the shared package-key authority. Check the effective inventory while retaining the three positive checks and both retired-selector exclusions.",
      "requested_evidence": "Provide a focused controller receipt on the corrected commit showing production compilation and a PASS for `firearm-feat-icons.semantic-publication`.",
      "title": "The package-list refactor breaks the firearm monogram protection test",
      "trigger": "Run `firearm-feat-icons.semantic-publication` against the candidate checkout, either by name or as part of the complete domain suite."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s4-icons-completion-20261202-20261202171851-7f60-r01-359b01",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Deadeye Armed shares the action icon. The four Bleeding Wound target effects have distinct emblems. Falling Petal follows its named weapon\u2019s final sprite, including the native fallback with Eastern Weapons OFF. The six native portrait slots measured 19 \u00d7 19 pixels, and each tooltip displayed the effect name and description.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the heart, arm, boot and rib cage distinguish the four bleeds at ordinary portrait scale, and whether the shared Deadeye and Falling Petal images communicate their effects. All six assignments remain provisional. [Native portrait comparison](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/1995121a47c5d1a8e55bf439933443d945f592ce/docs/evidence/tabletop-followup-s4/new04-native-panels/portrait-slots.png)"
    ],
    "scope_reviewed": "Complete NEW-04 child contract A1\u2013A5, including the stopped predecessor\u2019s evidence, the three-episode A4 exception, prior-sprint records and the exact-source successor gate.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
