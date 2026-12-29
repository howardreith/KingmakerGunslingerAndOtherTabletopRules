<!-- agent-review:v1 enrollment=kmg-codex-kmg-fighter-firearms-20261228121500-3658 key=r03-review part=1/1 sha256=c3680f0c0375dfb750fc48f422a87aea6bb4a6b5b59908facd205da57d2238c7 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `aab3318a8a`

**Decision:** `ready_for_owner_review` — The candidate meets the mission and OWNER AMENDMENT 1. The corrected DATA sessions demonstrate that a Fighter whose only group is Firearms can advance it at level 9 with the module disabled, complete leveling, and retain the correct ranks after restarting with the module enabled. Both provider profiles pass, and untrained controls cannot acquire Firearms while disabled. The prior dice documentation finding is fixed. The remaining documentation clarification is nonblocking.

#### Findings

**R3-F1** · P3 · optional_polish · non-blocking — Clarify which Weapon Focus checks ran on the corrected build
- Location: `docs/FIGHTER-FIREARMS-TRAINING.md:127`; acceptance: B09
- Basis: `follow_up` — file:docs/FIGHTER-FIREARMS-TRAINING.md; origin: repair_regression (The correction introduced this build-coverage summary while retaining the standalone Focus test in the core session.)
- Consequence: The guide understates the standalone regression coverage and makes the provenance of the two provider profiles less clear.
- Evidence: fighter-firearms-core.json lines 91–102 schedule reporterModifiers. ReporterRepairsProbe.cs lines 741–765 exercise the Focus comparisons. sessions.json lines 777–788 record the corrected core session as PASS.
- Trigger: A reader uses the build notes to identify B09 coverage on the corrected product.
- Expected: The build notes distinguish the repeated standalone Weapon Focus checks from the earlier WFP-enabled comparison.
- Actual: The updated build notes say Weapon Focus was not run again. The corrected standalone core session includes reporterModifiers, which exercises the five-weapon Focus comparisons without Weapon Focus Plus. The WFP-enabled comparison retains its earlier evidence.
- Why it blocks / does not: The wording conservatively understates executed coverage. Both provider states already have supporting evidence, and the correction does not change Focus behavior.
- Requested correction: Clarify that the standalone core session included Weapon Focus and that the full WFP-enabled comparison was not repeated.
- Requested evidence: The existing session definition, probe and recorded core result are sufficient. No native rerun is needed.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — The guide at lines 82–86 now identifies the dual-pistol exception, reports the trained rolls of 20 critical and 10 versus control rolls of 18 and 9, and limits the comparison to attack bonuses and flat damage per hand. These details agree with the recorded attacks and the comparison code. This also satisfies the documentation correction in OWNER AMENDMENT 1.

#### Evidence assessment

- **Inspected:** The complete 38-file feature change, correction diff, effective mission, prior ledger, developer report, controller evidence and applicable repository instructions.; Blueprint registration, native selection publication and rollback, module settings, training rank resolution, firearm membership, attack and damage handlers, and compatibility patches.; Native level-up, cancellation, respec, save and reload probes, combat comparisons, session definitions, evidence extraction and guarded harness verdict handling.
- **Executed verification:** Verified the controller receipt and matching log SHA-256 for the focused gate on aab3318a8a285f7513346b97b65970acbf746987. Production compilation passed. The 145.1-second gate selected 3,539 tests, with 3,538 PASS, zero failures and one unrelated symbolic-link test marked not applicable. All five fighter-firearms cases passed.; Inspected the recorded DATA sessions for the original module-off failure, the subsequent observer correction and the successful five-launch sequences beginning 20261229T033940Z and 20261229T034731Z, respectively without other mods and with official Call of the Wild 1.14.4c-2.1.; Independently compared the saved and loaded training records. Both corrected profiles preserve Firearms 1 at level 8, offer Firearms advancement before choosing Bows, commit Firearms 2 and Bows 1 at level 9, preserve those ranks after restart, and advance Firearms to 3 at level 13. The Crossbows control follows the corresponding native progression.; Recomputed all 21 paired successful-hit comparisons from the supplied attack extracts. Attack and physical weapon damage deltas, feature attribution, crossbow controls and separate damage packets agree. Only the two-pistol volley has differing natural rolls.; Checked the corrected-build persistence, core and CotW session results, product and harness identities, recorded launch durations, and restoration fields. Every recorded game session with launches reports completed ownership, restored registry and unchanged owner installation and saves.; Verified the merge base, mission and amendment hashes, blueprint catalog digest and clean feature-diff whitespace check. Product source is unchanged between the packaged correction 06eb58681eb6754f716a4d6122edb2410627aedb and the reviewed commit.
- **Source inspection only:** Reviewed the OnlyRankUp guard, module-off visibility flag, stable feature registration, publication failure cleanup and repeated initialization handling.; Reviewed the trusted firearm resolver, melee surrogate exclusion, donor isolation, shared CotW rank function, Nodachi handling, firing authorization and independent Gun Training.; Reviewed the native selection and commit calls, prevention of misleading automatic advancement, written-save routing, fresh-process launch guards, failure retention and restoration verdicts.
- **Required gaps:** none
- **Limitations:** This was a read-only review. I ran no builds or game sessions. The foreground developer transcript was withheld, so native execution was assessed through the committed structured extracts and corresponding harness code. All reported native runs were on DATA.; Native correction evidence belongs to product commit 06eb58681eb6754f716a4d6122edb2410627aedb, DLL a621a597004d26409dd21d65d516873f6959fd067c544b35ff6cebc389aca3cd and ZIP d6abef269d0989a6015ad6b994f9305c208aa0ede6f6781b628d105fcc596bba. The final module-level sessions used harness e26f8029e6b2708673f10d5f7546367c4d0e0326e7d2cd8c5e135907db6337eb.; The WFP-enabled comparison, reaction shots, belt, Spellstrike and released-save migration retain earlier evidence. The correction changes module-dependent selection publication. Individual training comparisons for Spellstrike, poison and special cartridges remain outside the recorded native trials.; The native controller exercised level-up mechanically. In-game visual acceptance and full release qualification remain outstanding.

#### Summary

- **Delivered behavior:** Fighters can choose Firearms through native weapon training progression. The group provides the expected firearm-only attack and weapon damage bonuses, follows native glove behavior, and stacks independently with Gun Training. Existing trained characters retain advancement when the Gunslinger module is disabled, while new acquisition remains unavailable.
- **Scope reviewed:** B01–B12, OWNER AMENDMENT 1 for PR #328, and R2-F1. Adjacent paths inspected include shared blueprint registration and rollback, module activation, native level-up and respec, save persistence, Crossbows and Nodachi ranks, CotW advanced training and Focused Weapon, Weapon Focus Plus, Point-Blank Master, Snap Shot, firing authority, Gun Training, dual pistols, scatter, infused damage and the utility belt control.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge the icon and explanatory text in the actual level-up interface.; Decide integration, merge and release timing. Combined integration checks with PR #327 and full release qualification remain separate from this draft checkpoint.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `dbf3a3d17716d4bc309d243b4386e463da92ea215f99c38d63a09fc7e41c004a`.

Codex CLI `0.179.0`, thread `01a2bff9-3a44-72b3-8c06-0529000896d3`, duration 301.7s, response sha256 `aaeb10ec8a7a5dcc0cf2c4fa77b53af59df07fc010d73e81c6fc2137f2f9501a`, request `kmg-codex-kmg-fighter-firearms-20261228121500-3658-r03-dc1aac`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "aab3318a8a285f7513346b97b65970acbf746987",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "The candidate meets the mission and OWNER AMENDMENT 1. The corrected DATA sessions demonstrate that a Fighter whose only group is Firearms can advance it at level 9 with the module disabled, complete leveling, and retain the correct ranks after restarting with the module enabled. Both provider profiles pass, and untrained controls cannot acquire Firearms while disabled. The prior dice documentation finding is fixed. The remaining documentation clarification is nonblocking.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller receipt and matching log SHA-256 for the focused gate on aab3318a8a285f7513346b97b65970acbf746987. Production compilation passed. The 145.1-second gate selected 3,539 tests, with 3,538 PASS, zero failures and one unrelated symbolic-link test marked not applicable. All five fighter-firearms cases passed.",
      "Inspected the recorded DATA sessions for the original module-off failure, the subsequent observer correction and the successful five-launch sequences beginning 20261229T033940Z and 20261229T034731Z, respectively without other mods and with official Call of the Wild 1.14.4c-2.1.",
      "Independently compared the saved and loaded training records. Both corrected profiles preserve Firearms 1 at level 8, offer Firearms advancement before choosing Bows, commit Firearms 2 and Bows 1 at level 9, preserve those ranks after restart, and advance Firearms to 3 at level 13. The Crossbows control follows the corresponding native progression.",
      "Recomputed all 21 paired successful-hit comparisons from the supplied attack extracts. Attack and physical weapon damage deltas, feature attribution, crossbow controls and separate damage packets agree. Only the two-pistol volley has differing natural rolls.",
      "Checked the corrected-build persistence, core and CotW session results, product and harness identities, recorded launch durations, and restoration fields. Every recorded game session with launches reports completed ownership, restored registry and unchanged owner installation and saves.",
      "Verified the merge base, mission and amendment hashes, blueprint catalog digest and clean feature-diff whitespace check. Product source is unchanged between the packaged correction 06eb58681eb6754f716a4d6122edb2410627aedb and the reviewed commit."
    ],
    "inspected": [
      "The complete 38-file feature change, correction diff, effective mission, prior ledger, developer report, controller evidence and applicable repository instructions.",
      "Blueprint registration, native selection publication and rollback, module settings, training rank resolution, firearm membership, attack and damage handlers, and compatibility patches.",
      "Native level-up, cancellation, respec, save and reload probes, combat comparisons, session definitions, evidence extraction and guarded harness verdict handling."
    ],
    "limitations": [
      "This was a read-only review. I ran no builds or game sessions. The foreground developer transcript was withheld, so native execution was assessed through the committed structured extracts and corresponding harness code. All reported native runs were on DATA.",
      "Native correction evidence belongs to product commit 06eb58681eb6754f716a4d6122edb2410627aedb, DLL a621a597004d26409dd21d65d516873f6959fd067c544b35ff6cebc389aca3cd and ZIP d6abef269d0989a6015ad6b994f9305c208aa0ede6f6781b628d105fcc596bba. The final module-level sessions used harness e26f8029e6b2708673f10d5f7546367c4d0e0326e7d2cd8c5e135907db6337eb.",
      "The WFP-enabled comparison, reaction shots, belt, Spellstrike and released-save migration retain earlier evidence. The correction changes module-dependent selection publication. Individual training comparisons for Spellstrike, poison and special cartridges remain outside the recorded native trials.",
      "The native controller exercised level-up mechanically. In-game visual acceptance and full release qualification remain outstanding."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Reviewed the OnlyRankUp guard, module-off visibility flag, stable feature registration, publication failure cleanup and repeated initialization handling.",
      "Reviewed the trusted firearm resolver, melee surrogate exclusion, donor isolation, shared CotW rank function, Nodachi handling, firing authorization and independent Gun Training.",
      "Reviewed the native selection and commit calls, prevention of misleading automatic advancement, written-save routing, fresh-process launch guards, failure retention and restoration verdicts."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B09"
      ],
      "actual": "The updated build notes say Weapon Focus was not run again. The corrected standalone core session includes reporterModifiers, which exercises the five-weapon Focus comparisons without Weapon Focus Plus. The WFP-enabled comparison retains its earlier evidence.",
      "basis": {
        "consequence": "The guide understates the standalone regression coverage and makes the provenance of the two provider profiles less clear.",
        "evidence": "fighter-firearms-core.json lines 91\u2013102 schedule reporterModifiers. ReporterRepairsProbe.cs lines 741\u2013765 exercise the Focus comparisons. sessions.json lines 777\u2013788 record the corrected core session as PASS.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The correction introduced this build-coverage summary while retaining the standalone Focus test in the core session.",
        "reference": "file:docs/FIGHTER-FIREARMS-TRAINING.md",
        "related_to": []
      },
      "blocking_rationale": "The wording conservatively understates executed coverage. Both provider states already have supporting evidence, and the correction does not change Focus behavior.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The build notes distinguish the repeated standalone Weapon Focus checks from the earlier WFP-enabled comparison.",
      "id": "R3-F1",
      "location": {
        "file": "docs/FIGHTER-FIREARMS-TRAINING.md",
        "line": 127
      },
      "priority": "P3",
      "requested_correction": "Clarify that the standalone core session included Weapon Focus and that the full WFP-enabled comparison was not repeated.",
      "requested_evidence": "The existing session definition, probe and recorded core result are sufficient. No native rerun is needed.",
      "title": "Clarify which Weapon Focus checks ran on the corrected build",
      "trigger": "A reader uses the build notes to identify B09 coverage on the corrected product."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The guide at lines 82\u201386 now identifies the dual-pistol exception, reports the trained rolls of 20 critical and 10 versus control rolls of 18 and 9, and limits the comparison to attack bonuses and flat damage per hand. These details agree with the recorded attacks and the comparison code. This also satisfies the documentation correction in OWNER AMENDMENT 1."
    }
  ],
  "request_id": "kmg-codex-kmg-fighter-firearms-20261228121500-3658-r03-dc1aac",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Fighters can choose Firearms through native weapon training progression. The group provides the expected firearm-only attack and weapon damage bonuses, follows native glove behavior, and stacks independently with Gun Training. Existing trained characters retain advancement when the Gunslinger module is disabled, while new acquisition remains unavailable.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the icon and explanatory text in the actual level-up interface.",
      "Decide integration, merge and release timing. Combined integration checks with PR #327 and full release qualification remain separate from this draft checkpoint."
    ],
    "scope_reviewed": "B01\u2013B12, OWNER AMENDMENT 1 for PR #328, and R2-F1. Adjacent paths inspected include shared blueprint registration and rollback, module activation, native level-up and respec, save persistence, Crossbows and Nodachi ranks, CotW advanced training and Focused Weapon, Weapon Focus Plus, Point-Blank Master, Snap Shot, firing authority, Gun Training, dual pistols, scatter, infused damage and the utility belt control.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
