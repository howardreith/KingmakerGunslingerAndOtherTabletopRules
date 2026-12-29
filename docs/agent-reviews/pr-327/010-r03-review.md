<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r03-review part=1/1 sha256=90e8edaf0d9fd1811813881c6d39e15476b906431ae72f292ac15e4a5d96331d -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `3d1b5f2b8d`

**Decision:** `changes_required` — All six pending repairs are verified. One new defect remains in the elemental observer. An interrupted progression can produce a PASS assertion without any threshold observations. The submitted successful runs contain the required measurements and remain valid evidence.

Continuation for Claude
Correct the threshold assertion's handling of interrupted or incomplete progressions. A missing observation must never receive PASS, even when a separate assertion correctly fails the overall scenario. Demonstrate the interrupted setup path and retain the successful original and rebuilt threshold controls. Follow the validation policy for changes to a compiled observer. Keep the correction narrow. The six prior findings are resolved, the unavailable reporter binaries remain conditional, and Fighter training, integration, release and reporter contact remain outside this correction.

#### Findings

**R3-F1** · P2 · defect · blocks readiness — Interrupted elemental progression can report an unobserved threshold as PASS
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:199`; acceptance: A04
- Basis: `regression` — file:src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs; origin: repair_regression (The repair introduced a separate threshold assertion and its compact evidence extraction. Its success predicate newly permits a positive threshold verdict without an observation. This is distinct from the prior missing positive threshold evidence, which the submitted runs resolve.)
- Consequence: A failed native run can claim successful fractional reward verification despite never observing the threshold. The extractor preserves that individual PASS verdict, compromising the accuracy of the structured acceptance evidence.
- Evidence: RuntimeTestRunner.FavoredClassElemental.cs lines 162–176 assign the progression evidence only after the call returns and attribute escaping exceptions to mechanicsFailures. Lines 197–200 use only progressionFailures.Count for PASS. Lines 357–368 explicitly produce "not observed" for missing rows. Lines 381–386 dereference the potentially absent class selection before the local try block. FavoredClassPublication.cs permits an unscanned class to be skipped while other classes publish. RuntimeTestRunner.cs lines 37101–37115 assign PASS directly from the boolean, and extract.py lines 41–44 retain that verdict.
- Trigger: Run the elemental scenario with a published host that omitted the Monk class selection. BonusSelectionFor returns null and the setup dereferences selection.AssetGuid before entering the progression's local exception handler.
- Expected: The threshold assertion passes only after the required investments, menu eligibility, committed ranks and numerical results have actually been observed successfully. An interrupted setup must fail or omit the unexecuted assertion.
- Actual: The new fractional-threshold assertion passes whenever progressionFailures is empty. An exception before RunElementalProgressions returns leaves evidence["progressions"] unset and is recorded only in mechanicsFailures. ThresholdRows then returns "not observed" while the threshold assertion receives PASS. The overall scenario fails, but its independently recorded threshold verdict is incorrect.
- Why it blocks / does not: AGENTS.md requires ambiguous native evidence to remain failure or unknown. The mission also prohibits treating skipped observations as proof of gameplay. A failing aggregate result limits the impact but leaves the new individual PASS claim inaccurate.
- Requested correction: Require completed progression observations before the threshold assertion can pass. Attribute setup exceptions to the affected phase or otherwise ensure incomplete progression evidence cannot produce a successful assertion. Apply the same protection to the adjacent progression verdict where it shares this failure path.
- Requested evidence: Exercise an interrupted setup, such as an unavailable host class selection, and show that the threshold assertion cannot report PASS without measurements. Retain successful complete O/O and R/R threshold observations and follow the repository's affected-observer validation requirements.

#### Prior finding assessments

- **R1-F2** — `fix_verified` — LiveProvider now counts assembly owners across differently named entries. Pending startup survives the coordinator and stacking paths under bounded shared retry rules. The DATA startup cases show one publication and registration after late and staggered readiness, refusal for two owners, and no activation or remaining callbacks after timeout.
- **R1-F6** — `fix_verified` — Shared readiness verifies the completion object's expected GUID and live library ownership. Reward-specific reads and graph checks are contained, with malformed identities rejected before parsing. The controlled DATA cases establish shared refusal for substituted completion objects and independent race and stacking qualification during reward-only failures.
- **R1-F9** — `fix_verified` — The isolated ledger now records explicit sanitized root and candidate arguments, loaded identities, measured fixture shapes, verdicts and ownership observations. The independent shape reader establishes the same-length branch change, wrong receiver and two/four getter variants. Original and rebuilt success records include their actual MVIDs and conversion controls.
- **R1-F12** — `fix_verified` — Both DATA profiles retain complete per-investment observations. At investment two only the partial leaf is selectable, with one committed rank, grapple CMD +2 and no additional Stunning Fist use. At three only the full leaf is selectable, with one committed rank, CMD +3 and one additional use. This resolves the requested positive evidence. R3-F1 concerns a separate interrupted-run reporting path.
- **R2-F1** — `fix_verified` — The pending-install guard prevents duplicate callbacks and the callback rechecks installation state. Both Harmony12 profiles record one callback and one owned correction after two pending requests, three corrected reads, unchanged foreign ownership, successful eligible conversion without debit, bounded timeout and subsequent retry.
- **R2-F2** — `fix_verified` — The repair satisfies OWNER AMENDMENT 1's conflict sequence. Registration and effective repair are checked separately against live Harmony state. Original and rebuilt fixtures count one inactive and one recovery event per conflict cycle across viewer rebuilds, verify adapter and native-prefix removal, clear stale drift, retain one correction and recover the exact eligible conversion without spending a slot. The in-game zero-option and positive conversion observations remain distinct.

#### Evidence assessment

- **Inspected:** Mission, OWNER AMENDMENT 1, prior finding ledger, developer report, transcript guide, repository instructions, validation policy and review workflow.; Requested repair diff from f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a through the candidate, relevant surrounding feature changes and git diff --check.; Localized compatibility documentation, fixture declarations, extraction logic, cases.json, sessions.json, offline.json and candidate-bound focused gate evidence.
- **Executed verification:** Confirmed the controller's focused gate receipt and log digest for 3d1b5f2b8dbeb366942f9b09a8ceea0826d9f7ae. Production compiled and the filter selected 3,548 tests in 155.6 seconds, with 3,547 passes, zero failures and one unrelated Windows privilege-dependent test inapplicable.; Inspected the sanitized results of 24 isolated provider and Harmony12 probes. Both original and rebuilt full installer controls report 174 passing assertions, including delayed installation, conflict recovery, conversion identity and unchanged slot counts.; Inspected 15 successful guarded DATA sessions covering 44 launches on product commit f836cfb6801db18fd3239e511489bfafa39d8b70, with DLL SHA-256 48ec6dac49c104dc3a6061d933ffacbfcfe675e83099c4b087068bebd0701ca0. The candidate's subsequent changes are confined to documentation and evidence.; Checked the recorded restoration results for the successful sessions and the two superseded startup fixture failures. The records report restored registry state and unchanged owner installation and saves.; Checked the separately attributed DATA results from 539a3763d for unchanged persistence, combined-archetype gameplay and Rage-power coverage. No native tests were attributed to OLD LAPTOP.
- **Source inspection only:** Traced provider discovery, coordinator and stacking retry budgets, shared completion ownership, reward exception containment, independent ancestry qualification and live Harmony registration checks.; Traced the elemental observer's exception path through RuntimeTestRunner.Assertion and the evidence extractor. The interrupted progression defect is established by source inspection.
- **Required gaps:** none
- **Limitations:** The read-only review did not execute builds, isolated assemblies or native game workflows. The foreground developer transcript is withheld. Native and isolated observations were assessed through the committed sanitized records and their corresponding observer code.; A01 remains partial. The old implementation's decisions were traced in source and the identifier-only refusal order was reproduced separately.; A13 remains partial. Direct native slot observations and positive conversions are recorded, but guarded controller, mouse and keyboard interaction, page switching and party switching were unavailable.; A14 remains NOT RUN. The reported Chinese bundle is unverified. Controlled rebuilt providers and Chinese game-locale runs establish separate coverage.; Full release qualification remains deferred.

#### Summary

- **Delivered behavior:** The candidate supports independently qualified original and controlled rebuilt providers across rewards, stacking, Urban Barbarian status and spontaneous spell conversion. The six previous repairs are supported by the inspected implementation and evidence. The remaining defect concerns an inaccurate assertion status when elemental progression setup is interrupted.
- **Scope reviewed:** Round-three repair and affected paths through Main and optional provider startup, FavoredClassHostAdapter, host contracts, publication, ancestry bridge and coordinator, Toxicant stacking, Urban provider observation, Harmony hook ownership, spontaneous slot installation and conversions, elemental level-up and assertion handling, loader fixtures, persistence evidence and extraction. Reviewed PR #327 against the mission and OWNER AMENDMENT 1. Fighter training remains separate.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Decide on eventual integration with PR #328 and release qualification after the correction and independent review.; Decide whether to send the prepared reporter reply. No reporter contact is authorized by this review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f`.

Codex CLI `0.179.0`, thread `01a2c205-b8e9-77c2-8c45-5115a1435df1`, duration 622.7s, response sha256 `3f1b4dc079ea3cd5345d79731ed36aa70a45077867437b14eeb18a80da9d4434`, request `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r03-045bca`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3d1b5f2b8dbeb366942f9b09a8ceea0826d9f7ae",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "All six pending repairs are verified. One new defect remains in the elemental observer. An interrupted progression can produce a PASS assertion without any threshold observations. The submitted successful runs contain the required measurements and remain valid evidence.\n\nContinuation for Claude\nCorrect the threshold assertion's handling of interrupted or incomplete progressions. A missing observation must never receive PASS, even when a separate assertion correctly fails the overall scenario. Demonstrate the interrupted setup path and retain the successful original and rebuilt threshold controls. Follow the validation policy for changes to a compiled observer. Keep the correction narrow. The six prior findings are resolved, the unavailable reporter binaries remain conditional, and Fighter training, integration, release and reporter contact remain outside this correction.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's focused gate receipt and log digest for 3d1b5f2b8dbeb366942f9b09a8ceea0826d9f7ae. Production compiled and the filter selected 3,548 tests in 155.6 seconds, with 3,547 passes, zero failures and one unrelated Windows privilege-dependent test inapplicable.",
      "Inspected the sanitized results of 24 isolated provider and Harmony12 probes. Both original and rebuilt full installer controls report 174 passing assertions, including delayed installation, conflict recovery, conversion identity and unchanged slot counts.",
      "Inspected 15 successful guarded DATA sessions covering 44 launches on product commit f836cfb6801db18fd3239e511489bfafa39d8b70, with DLL SHA-256 48ec6dac49c104dc3a6061d933ffacbfcfe675e83099c4b087068bebd0701ca0. The candidate's subsequent changes are confined to documentation and evidence.",
      "Checked the recorded restoration results for the successful sessions and the two superseded startup fixture failures. The records report restored registry state and unchanged owner installation and saves.",
      "Checked the separately attributed DATA results from 539a3763d for unchanged persistence, combined-archetype gameplay and Rage-power coverage. No native tests were attributed to OLD LAPTOP."
    ],
    "inspected": [
      "Mission, OWNER AMENDMENT 1, prior finding ledger, developer report, transcript guide, repository instructions, validation policy and review workflow.",
      "Requested repair diff from f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a through the candidate, relevant surrounding feature changes and git diff --check.",
      "Localized compatibility documentation, fixture declarations, extraction logic, cases.json, sessions.json, offline.json and candidate-bound focused gate evidence."
    ],
    "limitations": [
      "The read-only review did not execute builds, isolated assemblies or native game workflows. The foreground developer transcript is withheld. Native and isolated observations were assessed through the committed sanitized records and their corresponding observer code.",
      "A01 remains partial. The old implementation's decisions were traced in source and the identifier-only refusal order was reproduced separately.",
      "A13 remains partial. Direct native slot observations and positive conversions are recorded, but guarded controller, mouse and keyboard interaction, page switching and party switching were unavailable.",
      "A14 remains NOT RUN. The reported Chinese bundle is unverified. Controlled rebuilt providers and Chinese game-locale runs establish separate coverage.",
      "Full release qualification remains deferred."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Traced provider discovery, coordinator and stacking retry budgets, shared completion ownership, reward exception containment, independent ancestry qualification and live Harmony registration checks.",
      "Traced the elemental observer's exception path through RuntimeTestRunner.Assertion and the evidence extractor. The interrupted progression defect is established by source inspection."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A04"
      ],
      "actual": "The new fractional-threshold assertion passes whenever progressionFailures is empty. An exception before RunElementalProgressions returns leaves evidence[\"progressions\"] unset and is recorded only in mechanicsFailures. ThresholdRows then returns \"not observed\" while the threshold assertion receives PASS. The overall scenario fails, but its independently recorded threshold verdict is incorrect.",
      "basis": {
        "consequence": "A failed native run can claim successful fractional reward verification despite never observing the threshold. The extractor preserves that individual PASS verdict, compromising the accuracy of the structured acceptance evidence.",
        "evidence": "RuntimeTestRunner.FavoredClassElemental.cs lines 162\u2013176 assign the progression evidence only after the call returns and attribute escaping exceptions to mechanicsFailures. Lines 197\u2013200 use only progressionFailures.Count for PASS. Lines 357\u2013368 explicitly produce \"not observed\" for missing rows. Lines 381\u2013386 dereference the potentially absent class selection before the local try block. FavoredClassPublication.cs permits an unscanned class to be skipped while other classes publish. RuntimeTestRunner.cs lines 37101\u201337115 assign PASS directly from the boolean, and extract.py lines 41\u201344 retain that verdict.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced a separate threshold assertion and its compact evidence extraction. Its success predicate newly permits a positive threshold verdict without an observation. This is distinct from the prior missing positive threshold evidence, which the submitted runs resolve.",
        "reference": "file:src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs",
        "related_to": []
      },
      "blocking_rationale": "AGENTS.md requires ambiguous native evidence to remain failure or unknown. The mission also prohibits treating skipped observations as proof of gameplay. A failing aggregate result limits the impact but leaves the new individual PASS claim inaccurate.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The threshold assertion passes only after the required investments, menu eligibility, committed ranks and numerical results have actually been observed successfully. An interrupted setup must fail or omit the unexecuted assertion.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs",
        "line": 199
      },
      "priority": "P2",
      "requested_correction": "Require completed progression observations before the threshold assertion can pass. Attribute setup exceptions to the affected phase or otherwise ensure incomplete progression evidence cannot produce a successful assertion. Apply the same protection to the adjacent progression verdict where it shares this failure path.",
      "requested_evidence": "Exercise an interrupted setup, such as an unavailable host class selection, and show that the threshold assertion cannot report PASS without measurements. Retain successful complete O/O and R/R threshold observations and follow the repository's affected-observer validation requirements.",
      "title": "Interrupted elemental progression can report an unobserved threshold as PASS",
      "trigger": "Run the elemental scenario with a published host that omitted the Monk class selection. BonusSelectionFor returns null and the setup dereferences selection.AssetGuid before entering the progression's local exception handler."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "LiveProvider now counts assembly owners across differently named entries. Pending startup survives the coordinator and stacking paths under bounded shared retry rules. The DATA startup cases show one publication and registration after late and staggered readiness, refusal for two owners, and no activation or remaining callbacks after timeout."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "Shared readiness verifies the completion object's expected GUID and live library ownership. Reward-specific reads and graph checks are contained, with malformed identities rejected before parsing. The controlled DATA cases establish shared refusal for substituted completion objects and independent race and stacking qualification during reward-only failures."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F9",
      "rationale": "The isolated ledger now records explicit sanitized root and candidate arguments, loaded identities, measured fixture shapes, verdicts and ownership observations. The independent shape reader establishes the same-length branch change, wrong receiver and two/four getter variants. Original and rebuilt success records include their actual MVIDs and conversion controls."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F12",
      "rationale": "Both DATA profiles retain complete per-investment observations. At investment two only the partial leaf is selectable, with one committed rank, grapple CMD +2 and no additional Stunning Fist use. At three only the full leaf is selectable, with one committed rank, CMD +3 and one additional use. This resolves the requested positive evidence. R3-F1 concerns a separate interrupted-run reporting path."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The pending-install guard prevents duplicate callbacks and the callback rechecks installation state. Both Harmony12 profiles record one callback and one owned correction after two pending requests, three corrected reads, unchanged foreign ownership, successful eligible conversion without debit, bounded timeout and subsequent retry."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The repair satisfies OWNER AMENDMENT 1's conflict sequence. Registration and effective repair are checked separately against live Harmony state. Original and rebuilt fixtures count one inactive and one recovery event per conflict cycle across viewer rebuilds, verify adapter and native-prefix removal, clear stale drift, retain one correction and recover the exact eligible conversion without spending a slot. The in-game zero-option and positive conversion observations remain distinct."
    }
  ],
  "request_id": "kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r03-045bca",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate supports independently qualified original and controlled rebuilt providers across rewards, stacking, Urban Barbarian status and spontaneous spell conversion. The six previous repairs are supported by the inspected implementation and evidence. The remaining defect concerns an inaccurate assertion status when elemental progression setup is interrupted.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide on eventual integration with PR #328 and release qualification after the correction and independent review.",
      "Decide whether to send the prepared reporter reply. No reporter contact is authorized by this review."
    ],
    "scope_reviewed": "Round-three repair and affected paths through Main and optional provider startup, FavoredClassHostAdapter, host contracts, publication, ancestry bridge and coordinator, Toxicant stacking, Urban provider observation, Harmony hook ownership, spontaneous slot installation and conversions, elemental level-up and assertion handling, loader fixtures, persistence evidence and extraction. Reviewed PR #327 against the mission and OWNER AMENDMENT 1. Fighter training remains separate.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
