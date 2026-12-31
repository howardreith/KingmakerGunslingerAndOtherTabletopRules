<!-- agent-review:v1 enrollment=kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a key=r01-review part=1/1 sha256=d4801db04b2dfa862202948191764b88eb21b3fdf237a1b3d576051031bb5b9a -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `9a3671e5d5`

**Decision:** `changes_required` — The candidate changes the current projected-menu test for the same discrepancy documented by #329, despite the mission's explicit exclusion. It also omits the detailed result of the portrait-build laptop failure. The passing focused gate and DATA measurement do not resolve either issue.

Continuation for Claude

Restore the current projected-menu fixture to the base version and remove the added game-copy session in a new commit. Preserve the observations already obtained, identify the overlap with #329 at 4ac9ac9a1 as EXCLUDED, and state the condition for reopening it. Inspect the archived OLD LAPTOP result for portrait build 730a325e7, run 51632177013, alongside release run 51640276261. Record the actual failing observations and any distinct historical content difference. If the archive is unavailable or insufficient, document the exact missing evidence and appropriate disposition. Only a demonstrated independent difference justifies isolating an affected choice and its unaffected neighbor. Keep current projected-menu qualification with #329, preserve the frozen records and history, and run the required focused gate with a relevant named filter on the corrected candidate.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — Respect the explicit exclusion for the matching #329 menu failure
- Location: `src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningProjectedMenuFixture.cs:186`; acceptance: S06-C
- Basis: `requirement` — mission,exit:1; origin: first_review (The original candidate implements the matching case despite the enrolled scope boundary.)
- Consequence: The branch takes ownership of explicitly excluded current testing and changes the meaning of its passing result without establishing the independent historical case required for this assignment.
- Evidence: Mission lines 11, 15 and 28 require behavioral matching and exclusion. The candidate handoff lines 12–15 acknowledge the overlap. At #329 head 4ac9ac9a1, docs/TABLETOP-PERFORMANCE-HANDOFF.md lines 641–642 and 789 and the 185902Z control evidence record the same Hedwirg subject and all six 116/120 and 106/110 shortfalls. The suggestion of separate work carries no owner reassignment.
- Trigger: Comparing the archived release failure with the open PR's two v0.0.222 control launches produces the same subject, assertion and six slot-count failures.
- Expected: Record the matching issue as EXCLUDED with #329's head, overlap and reopening trigger. Limit implementation to a demonstrated independent historical discrepancy.
- Actual: The handoff acknowledges the same failure in #329, then treats its suggestion of a separate change as authority to modify BuildProjectedEntries and Passes, add a current game-copy session and declare TEST_FIXED. No distinct historical content discrepancy is demonstrated.
- Why it blocks / does not: The mission expressly reserves current projected-menu testing for #329 and requires exclusion when the discrepancy matches. An unchanged count target and successful execution cannot override that boundary.
- Requested correction: Restore the fixture and remove scripts/compatibility/loader-compat/sessions/projected-summon-menus.json from this change. Preserve the obtained evidence with its actual scope and correct the handoff disposition. Keep any independently demonstrated historical issue isolated from #329's current testing.
- Requested evidence: A corrected diff and handoff showing the exclusion at the inspected PR head, the historical comparison and the reopening condition, plus a focused gate receipt for the corrected commit.

**R1-F2** · P1 · evidence_gap · blocks readiness — Account for the missing portrait-build laptop failure
- Location: `evidence/known-issues/s06-c-projected-menus.json:5`; acceptance: S06-C
- Basis: `required_evidence` — mission,exit:1,exit:3; origin: first_review (The first submission omits one of the two archived observations explicitly named by the mission.)
- Consequence: A distinct portrait-build failure can go undetected, and TEST_FIXED closes a historical case whose second required observation remains unknown.
- Evidence: docs/SUMMON-PORTRAITS-HANDOFF.md lines 173–180 identifies both laptop runs. The candidate evidence has only runs.before and runs.corrected. ExpandedSummoningProjectedMenuFixture.Passes combines slot counts, rendering, navigation, layout, timing and growth into one assertion. The same failed assertion name cannot identify which condition failed. The current DATA run repeats 116 and 107 offered variants to reach 120 and 110 slots, so those projected totals cannot establish historical content identity.
- Trigger: Reviewing the two required historical runs reveals that the candidate substitutes the later DATA measurement for the portrait-build observation.
- Expected: Assess both archived failures separately, compare their actual failure reasons against #329, and establish whether an independent mismatch exists by identity, provider, route, quantity or level. State unavailable observations explicitly.
- Actual: The evidence contains release run 51640276261 and a later DATA run, with no entry for portrait run 51632177013. The original portrait handoff supplies only the shared assertion name and failure count. The DATA result names eight filtered rows from the current menus, without identifying the omitted rows in either historical launch.
- Why it blocks / does not: Comparing both historical failures is the core S06-C deliverable. Neither identical fixture source nor a later passing projection establishes the missing historical observation.
- Requested correction: Add the archived portrait result and compare it with the release result using the observations each archive actually contains. Distinguish historical observations from deductions based on the current generated spider rows. If the portrait result cannot be obtained or lacks the discriminating data, record the specific missing input, disposition and next check instead of closing the parent as TEST_FIXED.
- Requested evidence: The original failure details or a traceable sanitized extract for OLD LAPTOP run 51632177013 at 730a325e7, alongside run 51640276261, with the comparison and supported disposition. If unavailable, provide the documented retrieval limitation and exact resumption trigger.

#### Evidence assessment

- **Inspected:** Enrolled mission, developer report, transcript guide, empty prior-findings ledger, full feature diff and all three repository instruction files.; The original portrait handoff, published learning contract, console learning observer, projected-menu rubric and #329's handoff, control session, native evidence and relevant menu changes at 4ac9ac9a1.; Committed native extracts for OLD LAPTOP 51640276261 and DATA 20261231T220511Z, including six measurements per run, publication and version assertions, artifact identities and restoration records.
- **Executed verification:** Confirmed snapshot HEAD, mission SHA-256, the five-file feature diff and a clean git diff --check.; Verified the controller's focused gate receipt and log SHA-256 for 9a3671e5d5362a06f7f049c09975a34d94666b66. The Windows controller run took 163.1 seconds with exit code 0. Production compilation passed. Filter '.' selected 3554 of 3558 tests, with 3553 PASS, one not applicable and zero failures.; Compared the recorded subject and complete failure list from OLD LAPTOP run 51640276261 against both DATA control launches in #329's 185902Z record. They match exactly.; Confirmed that the projected-menu fixture and runner were identical across the release, portrait build, base and #329 head before this candidate's changes. Only documentation and evidence changed between native package producer c4d54582a and the reviewed head.
- **Source inspection only:** The fixture filters AbilityData.IsVisible before repeating variants to meet unchanged projected targets. WronglyHidden identifies ordinary rows through a synthetic control.; SpiderSummonerIntegration generates the tier-nine overlay rows and attaches a visibility condition for the Races Unleashed feature. The publication audit and popup navigation checks observe different properties.; The loader session stages disposable fixture copies and requests KMG_AUTOMATION_WORKING through the existing guarded product scenario.
- **Required gaps:** The matching #329 discrepancy lacks the required EXCLUDED disposition and remains implemented as a current projected-menu test change.; The portrait-build failure at OLD LAPTOP run 51632177013 has no detailed observation, historical comparison or missing-input disposition in the candidate.
- **Limitations:** The foreground developer transcript is withheld. The controller supplied the focused gate receipt and log. Native observations and restoration are assessed through committed extracts, without independent execution or access to the original runtime files.; The OLD LAPTOP release record lacks registry and resolution restoration evidence. The DATA extract reports verified registry restoration, 95 unchanged saves and an unchanged installation.; The DATA measurement used a different machine, loader profile and resolution from the archived release comparison. No Spider Summoner view was opened.; The initial commit ec283fc49 combined the mission and fixture edit despite the requested separation. The gate's '.' filter also selected nearly the whole domain suite.

#### Summary

- **Delivered behavior:** The development fixture now projects visible variants to unchanged target sizes and reports hidden ordinary rows. The DATA extract records three passing assertions and six full-size measurements. This demonstrates the revised projection for Hedwirg. The new session's claim about every published row exceeds what a repeated sample of the two largest menus establishes. Gameplay code is unchanged.
- **Scope reviewed:** Reviewed the complete S06-C diff and its historical attribution. Adjacent paths included scenario admission and dispatch, working-save subject selection and restoration, projected entry construction, popup filling and navigation, publication auditing, spider placement and feat visibility, cleric alignment filtering, loader isolation and transaction restoration, related domain tests, the separate console learning observation and #329's menu changes and controls.
- **Pending later-phase work:** none
- **Unresolved questions:** What did the portrait-build assertion actually report in OLD LAPTOP run 51632177013, and does it establish any difference independent of #329?
- **Remaining owner review:** Only Howie can reassign the excluded projected-menu work. Merge and release remain owner decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2ce34-130a-7a02-90bf-900321e8e0d3`, duration 347.1s, response sha256 `8beb55476e864aba31e7bdd44ae2eee172c29d11173120373e8d9a03ed046a49`, request `kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a-r01-d5cc00`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9a3671e5d5362a06f7f049c09975a34d94666b66",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate changes the current projected-menu test for the same discrepancy documented by #329, despite the mission's explicit exclusion. It also omits the detailed result of the portrait-build laptop failure. The passing focused gate and DATA measurement do not resolve either issue.\n\nContinuation for Claude\n\nRestore the current projected-menu fixture to the base version and remove the added game-copy session in a new commit. Preserve the observations already obtained, identify the overlap with #329 at 4ac9ac9a1 as EXCLUDED, and state the condition for reopening it. Inspect the archived OLD LAPTOP result for portrait build 730a325e7, run 51632177013, alongside release run 51640276261. Record the actual failing observations and any distinct historical content difference. If the archive is unavailable or insufficient, document the exact missing evidence and appropriate disposition. Only a demonstrated independent difference justifies isolating an affected choice and its unaffected neighbor. Keep current projected-menu qualification with #329, preserve the frozen records and history, and run the required focused gate with a relevant named filter on the corrected candidate.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed snapshot HEAD, mission SHA-256, the five-file feature diff and a clean git diff --check.",
      "Verified the controller's focused gate receipt and log SHA-256 for 9a3671e5d5362a06f7f049c09975a34d94666b66. The Windows controller run took 163.1 seconds with exit code 0. Production compilation passed. Filter '.' selected 3554 of 3558 tests, with 3553 PASS, one not applicable and zero failures.",
      "Compared the recorded subject and complete failure list from OLD LAPTOP run 51640276261 against both DATA control launches in #329's 185902Z record. They match exactly.",
      "Confirmed that the projected-menu fixture and runner were identical across the release, portrait build, base and #329 head before this candidate's changes. Only documentation and evidence changed between native package producer c4d54582a and the reviewed head."
    ],
    "inspected": [
      "Enrolled mission, developer report, transcript guide, empty prior-findings ledger, full feature diff and all three repository instruction files.",
      "The original portrait handoff, published learning contract, console learning observer, projected-menu rubric and #329's handoff, control session, native evidence and relevant menu changes at 4ac9ac9a1.",
      "Committed native extracts for OLD LAPTOP 51640276261 and DATA 20261231T220511Z, including six measurements per run, publication and version assertions, artifact identities and restoration records."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The controller supplied the focused gate receipt and log. Native observations and restoration are assessed through committed extracts, without independent execution or access to the original runtime files.",
      "The OLD LAPTOP release record lacks registry and resolution restoration evidence. The DATA extract reports verified registry restoration, 95 unchanged saves and an unchanged installation.",
      "The DATA measurement used a different machine, loader profile and resolution from the archived release comparison. No Spider Summoner view was opened.",
      "The initial commit ec283fc49 combined the mission and fixture edit despite the requested separation. The gate's '.' filter also selected nearly the whole domain suite."
    ],
    "required_gaps": [
      "The matching #329 discrepancy lacks the required EXCLUDED disposition and remains implemented as a current projected-menu test change.",
      "The portrait-build failure at OLD LAPTOP run 51632177013 has no detailed observation, historical comparison or missing-input disposition in the candidate."
    ],
    "source_inspection_only": [
      "The fixture filters AbilityData.IsVisible before repeating variants to meet unchanged projected targets. WronglyHidden identifies ordinary rows through a synthetic control.",
      "SpiderSummonerIntegration generates the tier-nine overlay rows and attaches a visibility condition for the Races Unleashed feature. The publication audit and popup navigation checks observe different properties.",
      "The loader session stages disposable fixture copies and requests KMG_AUTOMATION_WORKING through the existing guarded product scenario."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S06-C"
      ],
      "actual": "The handoff acknowledges the same failure in #329, then treats its suggestion of a separate change as authority to modify BuildProjectedEntries and Passes, add a current game-copy session and declare TEST_FIXED. No distinct historical content discrepancy is demonstrated.",
      "basis": {
        "consequence": "The branch takes ownership of explicitly excluded current testing and changes the meaning of its passing result without establishing the independent historical case required for this assignment.",
        "evidence": "Mission lines 11, 15 and 28 require behavioral matching and exclusion. The candidate handoff lines 12\u201315 acknowledge the overlap. At #329 head 4ac9ac9a1, docs/TABLETOP-PERFORMANCE-HANDOFF.md lines 641\u2013642 and 789 and the 185902Z control evidence record the same Hedwirg subject and all six 116/120 and 106/110 shortfalls. The suggestion of separate work carries no owner reassignment.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original candidate implements the matching case despite the enrolled scope boundary.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly reserves current projected-menu testing for #329 and requires exclusion when the discrepancy matches. An unchanged count target and successful execution cannot override that boundary.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Record the matching issue as EXCLUDED with #329's head, overlap and reopening trigger. Limit implementation to a demonstrated independent historical discrepancy.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningProjectedMenuFixture.cs",
        "line": 186
      },
      "priority": "P1",
      "requested_correction": "Restore the fixture and remove scripts/compatibility/loader-compat/sessions/projected-summon-menus.json from this change. Preserve the obtained evidence with its actual scope and correct the handoff disposition. Keep any independently demonstrated historical issue isolated from #329's current testing.",
      "requested_evidence": "A corrected diff and handoff showing the exclusion at the inspected PR head, the historical comparison and the reopening condition, plus a focused gate receipt for the corrected commit.",
      "title": "Respect the explicit exclusion for the matching #329 menu failure",
      "trigger": "Comparing the archived release failure with the open PR's two v0.0.222 control launches produces the same subject, assertion and six slot-count failures."
    },
    {
      "acceptance_ids": [
        "S06-C"
      ],
      "actual": "The evidence contains release run 51640276261 and a later DATA run, with no entry for portrait run 51632177013. The original portrait handoff supplies only the shared assertion name and failure count. The DATA result names eight filtered rows from the current menus, without identifying the omitted rows in either historical launch.",
      "basis": {
        "consequence": "A distinct portrait-build failure can go undetected, and TEST_FIXED closes a historical case whose second required observation remains unknown.",
        "evidence": "docs/SUMMON-PORTRAITS-HANDOFF.md lines 173\u2013180 identifies both laptop runs. The candidate evidence has only runs.before and runs.corrected. ExpandedSummoningProjectedMenuFixture.Passes combines slot counts, rendering, navigation, layout, timing and growth into one assertion. The same failed assertion name cannot identify which condition failed. The current DATA run repeats 116 and 107 offered variants to reach 120 and 110 slots, so those projected totals cannot establish historical content identity.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first submission omits one of the two archived observations explicitly named by the mission.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "Comparing both historical failures is the core S06-C deliverable. Neither identical fixture source nor a later passing projection establishes the missing historical observation.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Assess both archived failures separately, compare their actual failure reasons against #329, and establish whether an independent mismatch exists by identity, provider, route, quantity or level. State unavailable observations explicitly.",
      "id": "R1-F2",
      "location": {
        "file": "evidence/known-issues/s06-c-projected-menus.json",
        "line": 5
      },
      "priority": "P1",
      "requested_correction": "Add the archived portrait result and compare it with the release result using the observations each archive actually contains. Distinguish historical observations from deductions based on the current generated spider rows. If the portrait result cannot be obtained or lacks the discriminating data, record the specific missing input, disposition and next check instead of closing the parent as TEST_FIXED.",
      "requested_evidence": "The original failure details or a traceable sanitized extract for OLD LAPTOP run 51632177013 at 730a325e7, alongside run 51640276261, with the comparison and supported disposition. If unavailable, provide the documented retrieval limitation and exact resumption trigger.",
      "title": "Account for the missing portrait-build laptop failure",
      "trigger": "Reviewing the two required historical runs reveals that the candidate substitutes the later DATA measurement for the portrait-build observation."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a-r01-d5cc00",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The development fixture now projects visible variants to unchanged target sizes and reports hidden ordinary rows. The DATA extract records three passing assertions and six full-size measurements. This demonstrates the revised projection for Hedwirg. The new session's claim about every published row exceeds what a repeated sample of the two largest menus establishes. Gameplay code is unchanged.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Only Howie can reassign the excluded projected-menu work. Merge and release remain owner decisions."
    ],
    "scope_reviewed": "Reviewed the complete S06-C diff and its historical attribution. Adjacent paths included scenario admission and dispatch, working-save subject selection and restoration, projected entry construction, popup filling and navigation, publication auditing, spider placement and feat visibility, cleric alignment filtering, loader isolation and transaction restoration, related domain tests, the separate console learning observation and #329's menu changes and controls.",
    "unresolved_questions": [
      "What did the portrait-build assertion actually report in OLD LAPTOP run 51632177013, and does it establish any difference independent of #329?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
