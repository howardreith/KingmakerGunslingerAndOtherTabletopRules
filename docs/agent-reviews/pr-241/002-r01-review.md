<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2 key=r01-review part=1/1 sha256=4fb19fe991518fe274fdc55a3f864e179ad5d3d2a32568e575164a9cf0e3991f -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `f2941bb48c`

**Decision:** `changes_required` — The native record establishes all three retained wrapper identities and four successful spell commands on prepared fixtures. It leaves three gameplay questions open: whether a character can complete the observed level-ups, whether each constituent grants its features exactly once, and what Powerful Change does with the Unlettered replacement book. The NEW-10 session can also pass without checking the loaded providers against the required versions and hashes.

## Continuation for Codex

Use the guarded disposable fixture to complete representative level-ups for all three wrappers. Record the chosen features, the engine's completion decision, and the resulting grants. Exercise Powerful Change on the distinct Unlettered casting route and compare the result with the approved Arcanist-slot rule. Bind the qualification to the loaded provider identities and effective progression profile. Reuse immutable receipts where they contain the needed observations and rerun the affected native case when the observer changes. Preserve the existing combinations, identities, startup order and balance. A product repair requires a demonstrated violation of an approved contract. Leave any new replacement-book policy for the owner.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The probe applies levels while required choices can still be open
- Location: `tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs:145`; acceptance: B3, B4
- Trigger: At level one the triple combination exposes both a familiar selection and a signature-spell selection. The current probe can advance even if one of those choices cannot be completed.
- Expected: A representative legal set of choices completes the engine's level-up gate for each retained wrapper and produces the recorded character state.
- Actual: The probe counts selection states, then calls the private ApplyLevelup method without choosing a familiar or signature spell or checking State.IsComplete(). The receipt's selectedOptions rows contain state counts, with no chosen option. All three preparation books subsequently read caster level zero at class level nine. The fixture raises them to nine and adds the test spell as known before casting.
- Why it blocks / does not: A wrapper with an unusable mandatory choice could produce the same 27 level rows and the same funded casts. This leaves the mission's real selection and progression requirement unverified.
- Requested correction: Resolve representative choices through the native controller, require its completion check before applying the level, and observe the chosen facts and book state on the resulting unit. Keep any further casting-fixture preparation explicit.
- Requested evidence: For each wrapper, provide a guarded receipt with the chosen option IDs, successful completion check, applied class level and resulting facts. Show the preparation and casting books before fixture adjustment, including how a representative spell becomes available.

**R1-F2** · P1 · evidence_gap · blocks readiness — Powerful Change is skipped on the book that changes its eligibility
- Location: `tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs:235`; acceptance: B3, B5
- Trigger: An Unlettered Brown-Fur character receives Powerful Change at level three and casts from replacement book 7c83e4d8c1db4d21b6b32c9540f25128.
- Expected: The qualification establishes how Powerful Change treats a supported ability-score Transmutation cast using the Unlettered Arcanist's own slots, and identifies whether that outcome follows the approved contract.
- Actual: The standardBook condition skips Powerful Change entirely for both Unlettered combinations. Both receipts contain powerfulChange = null. BrownFurCastIntentRuntime compares the casting blueprint with the canonical Arcanist book, so the replacement book fails the product check regardless of whether Bull's Strength is listed. The successful Share casts exercise a different eligibility rule.
- Why it blocks / does not: The skipped route is where combining the archetypes changes eligibility for a granted Brown-Fur feature. Its behavior and any resulting owner decision are material to NEW-10.
- Requested correction: Check the expected book identity for each combination and characterize the replacement-book route with a naturally listed stat-bonus spell. If eligibility of this class-granted book requires a new gameplay choice, record the measured behavior and the precise owner question.
- Requested evidence: Provide the book and spell IDs, armed score, ordinary and armed modifier, slot and reservoir deltas, and final toggle state for a representative Unlettered cast. If the selected level range offers no suitable spell, provide the checked list intersection and document the product's book restriction.

**R1-F3** · P1 · defect · blocks readiness — The grant check can accept the duplicate it is meant to detect
- Location: `tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs:161`; acceptance: B2, B3
- Trigger: At level one Unlettered removes and re-adds Consume Spells. A surviving base grant can be hidden if both grants share a fact object. A selection contributed twice can likewise agree with the probe's computed expectation.
- Expected: The observer distinguishes an authorized replacement and re-addition from two surviving grants, and identifies which constituent accounts for each selected change.
- Actual: The expected grants come from the same live addition and removal arrays being checked. UnionWith reduces automatic grants to presence, and the observer counts fact objects without checking their rank or grant source. For selections, two contributions in the live arrays make two observed states an accepted result.
- Why it blocks / does not: B3 explicitly requires detecting competing or duplicate grants. The current check can accept a duplicated selection or a duplicate grant represented by one ranked fact.
- Requested correction: Compare the observed state with independent per-constituent expectations for the selected boundaries. Preserve contribution counts and check native ranks, grant sources or matched constituent controls where a fact count is ambiguous.
- Requested evidence: Show the level-one Consume Spells replacement and representative exploit/signature boundaries with expected source, observed count and rank where applicable. Demonstrate that a duplicate or competing contribution makes the check fail.

**R1-F4** · P2 · defect · blocks readiness — The session verdict is not bound to the required provider inputs
- Location: `scripts/compatibility/loader-compat/sessions/tabletop-s3-brown-fur-combinations.json:15`; acceptance: B1, B4
- Trigger: A compatible-looking Favored Class build keeps the ZFavoredClass ID, or the same CotW DLL uses the normal 3/9 replacement schedule instead of the observed 4/10 schedule.
- Expected: A NEW-10 verdict is credited only to the admitted provider version and byte pairs, with the effective progression profile bound to the receipt.
- Actual: The recorded staging values match the required versions and hashes. The session's expectMods step checks active, loaded IDs only. The runner checks in-process loader and product DLLs, while the provider hashes in stagedMods are read from the pristine source directories. The recorded profile digest identifies the session JSON, which carries no CotW balance setting.
- Why it blocks / does not: The named qualification can return PASS for an excluded provider version. The same session and provider DLL hashes can also describe two different replacement schedules.
- Requested correction: Add a NEW-10-specific admission or receipt check against the recorded in-process provider identities. Include the effective CotW balance profile and its settings fingerprint in the qualification record.
- Requested evidence: Project the matching provider entries from the run's loader identity and the effective CotW fingerprint. Show that an offline version or digest mismatch is refused. This needs no launch with an unapproved provider.

**R1-F5** · P3 · optional_polish · non-blocking — Pin the three published wrapper GUIDs in the stability check
- Location: `tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs:74`; acceptance: B2
- Trigger: A constituent retains its internal name but changes GUID, and Favored Class regenerates the wrapper from the changed constituent.
- Expected: A stability check also compares the selected wrapper to its owner-retained GUID.
- Actual: expectedGuid is computed solely from the currently loaded constituents. A consistently rekeyed constituent and wrapper can agree with that calculation.
- Why it blocks / does not: The three recorded GUIDs at H match the earlier publication table. This affects future regression detection.
- Requested correction: Compare each combination key with the existing historical GUID as well as checking the provider's XOR construction.
- Requested evidence: An offline comparison accepts the three recorded GUIDs and rejects a self-consistent replacement GUID.

#### Evidence assessment

- **Inspected:** The enrolled B1–B5 mission, repository validation and review instructions, developer report, transcript guide, controller gate receipt and empty prior-findings ledger.; All six changed files from the launch base to H, including the native evidence, session definition, harness implementation and NEW-10 status update.; The prior Brown-Fur publication identities, product cast and progression policies, level-up completion helpers, loader identity capture, staging and restoration paths.
- **Executed verification:** The controller receipt confirms production compilation and 100 focused brown-fur tests with zero failures on f2941bb48c59a459da6bcd35e41127a3722236a4 in 22.4 seconds. The reported 7f7a8e1a… digest identifies the gate log. The supplied receipt file hashes to 48acf3ebdd3181f704f66705b08a2a22ba535f050ddd29ef0512362943c6fce1.; The committed projection of native session 20261130T190340Z-umm-0.31.1-tabletop-s3-brown-fur-combinations records 112 seconds, three completed Share commands and one completed Powerful Change command. Each spent one slot and one reservoir point. Each Share recipient had one caster-owned effect, and the Powerful Change recipient had one +6 Strength enhancement.; I checked all 27 recorded level rows against the constituent IDs and all three wrapper GUIDs against the earlier owner-retained table. The GUIDs also match the constituent XORs. Git confirms that the native harness and session definition at 084563fdf844720cac1f49de2743dd62e5e28026 are unchanged at H.; The final native record reports successful transaction and registry restoration, harness isolation restoration, an unchanged owner installation and 95 unchanged owner saves. Three earlier failed observer sessions are identified separately.
- **Source inspection only:** The product checks Powerful Change eligibility by reference equality with the canonical CotW casting book. Share has a different spellbook rule.; The candidate counts open selection states and invokes ApplyLevelup directly. The repository's existing level-up helper checks LevelUpState.IsComplete before applying a confirmable visit.; The recorded profileSha256 matches the NEW-10 session JSON. CotW separately fingerprints its settings and recognizes different exploit replacement levels for its normal and balance-fixes profiles.
- **Required gaps:** A confirmable representative build for each wrapper and evidence of its chosen grants.; Grant attribution that detects competing sources or duplicate ranks.; The Powerful Change outcome on the Unlettered replacement book and its disposition under the approved contract.; A NEW-10 qualification check bound to the loaded provider versions, DLLs and effective progression profile.
- **Limitations:** This was a read-only review. The native observations come from the committed projection. The private binaries, fixture and original machine-local run files were outside the supplied snapshot.; The run used UMM 0.31.1, detached units and levels 1–9. Later levels, the capstone, other loader profiles and save/load behavior remain outside its native conclusions.

#### Summary

- **Delivered behavior:** The candidate adds a guarded observer and a native record for all three retained combinations. It records nine class-mechanics observations per wrapper, Share delivery from both casting-book types, and one Powerful Change enhancement from the standard Arcanist book. The production source matches the launch base.
- **Scope reviewed:** Final NEW-10 child checkpoint B1–B5 on the fixed PR #241 candidate, including the complete feature diff and its affected harness, progression, spellbook and loader paths.
- **Pending later-phase work:** none
- **Unresolved questions:** Can each combination complete representative level-ups with legal constituent choices, and what preparation-book state follows those completed visits?; Does the approved Powerful Change rule encompass the casting book supplied by the Unlettered Arcanist archetype?
- **Remaining owner review:** If the existing Arcanist-slot contract leaves replacement-book eligibility open, decide how Powerful Change should treat the Unlettered book after its behavior is documented.; Review the final bounded NEW-10 qualification after the required observations are available.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22dde-97bf-7220-95ec-7b5a2b9d3b1f`, duration 646.7s, response sha256 `cea9ff5a1a5d517c17f3f43e813d24251298676afb189b2a792f5e8a4959b169`, request `kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2-r01-08d50f`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f2941bb48c59a459da6bcd35e41127a3722236a4",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native record establishes all three retained wrapper identities and four successful spell commands on prepared fixtures. It leaves three gameplay questions open: whether a character can complete the observed level-ups, whether each constituent grants its features exactly once, and what Powerful Change does with the Unlettered replacement book. The NEW-10 session can also pass without checking the loaded providers against the required versions and hashes.\n\n## Continuation for Codex\n\nUse the guarded disposable fixture to complete representative level-ups for all three wrappers. Record the chosen features, the engine's completion decision, and the resulting grants. Exercise Powerful Change on the distinct Unlettered casting route and compare the result with the approved Arcanist-slot rule. Bind the qualification to the loaded provider identities and effective progression profile. Reuse immutable receipts where they contain the needed observations and rerun the affected native case when the observer changes. Preserve the existing combinations, identities, startup order and balance. A product repair requires a demonstrated violation of an approved contract. Leave any new replacement-book policy for the owner.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt confirms production compilation and 100 focused brown-fur tests with zero failures on f2941bb48c59a459da6bcd35e41127a3722236a4 in 22.4 seconds. The reported 7f7a8e1a\u2026 digest identifies the gate log. The supplied receipt file hashes to 48acf3ebdd3181f704f66705b08a2a22ba535f050ddd29ef0512362943c6fce1.",
      "The committed projection of native session 20261130T190340Z-umm-0.31.1-tabletop-s3-brown-fur-combinations records 112 seconds, three completed Share commands and one completed Powerful Change command. Each spent one slot and one reservoir point. Each Share recipient had one caster-owned effect, and the Powerful Change recipient had one +6 Strength enhancement.",
      "I checked all 27 recorded level rows against the constituent IDs and all three wrapper GUIDs against the earlier owner-retained table. The GUIDs also match the constituent XORs. Git confirms that the native harness and session definition at 084563fdf844720cac1f49de2743dd62e5e28026 are unchanged at H.",
      "The final native record reports successful transaction and registry restoration, harness isolation restoration, an unchanged owner installation and 95 unchanged owner saves. Three earlier failed observer sessions are identified separately."
    ],
    "inspected": [
      "The enrolled B1\u2013B5 mission, repository validation and review instructions, developer report, transcript guide, controller gate receipt and empty prior-findings ledger.",
      "All six changed files from the launch base to H, including the native evidence, session definition, harness implementation and NEW-10 status update.",
      "The prior Brown-Fur publication identities, product cast and progression policies, level-up completion helpers, loader identity capture, staging and restoration paths."
    ],
    "limitations": [
      "This was a read-only review. The native observations come from the committed projection. The private binaries, fixture and original machine-local run files were outside the supplied snapshot.",
      "The run used UMM 0.31.1, detached units and levels 1\u20139. Later levels, the capstone, other loader profiles and save/load behavior remain outside its native conclusions."
    ],
    "required_gaps": [
      "A confirmable representative build for each wrapper and evidence of its chosen grants.",
      "Grant attribution that detects competing sources or duplicate ranks.",
      "The Powerful Change outcome on the Unlettered replacement book and its disposition under the approved contract.",
      "A NEW-10 qualification check bound to the loaded provider versions, DLLs and effective progression profile."
    ],
    "source_inspection_only": [
      "The product checks Powerful Change eligibility by reference equality with the canonical CotW casting book. Share has a different spellbook rule.",
      "The candidate counts open selection states and invokes ApplyLevelup directly. The repository's existing level-up helper checks LevelUpState.IsComplete before applying a confirmable visit.",
      "The recorded profileSha256 matches the NEW-10 session JSON. CotW separately fingerprints its settings and recognizes different exploit replacement levels for its normal and balance-fixes profiles."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B3",
        "B4"
      ],
      "actual": "The probe counts selection states, then calls the private ApplyLevelup method without choosing a familiar or signature spell or checking State.IsComplete(). The receipt's selectedOptions rows contain state counts, with no chosen option. All three preparation books subsequently read caster level zero at class level nine. The fixture raises them to nine and adds the test spell as known before casting.",
      "blocking_rationale": "A wrapper with an unusable mandatory choice could produce the same 27 level rows and the same funded casts. This leaves the mission's real selection and progression requirement unverified.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A representative legal set of choices completes the engine's level-up gate for each retained wrapper and produces the recorded character state.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs",
        "line": 145
      },
      "priority": "P1",
      "requested_correction": "Resolve representative choices through the native controller, require its completion check before applying the level, and observe the chosen facts and book state on the resulting unit. Keep any further casting-fixture preparation explicit.",
      "requested_evidence": "For each wrapper, provide a guarded receipt with the chosen option IDs, successful completion check, applied class level and resulting facts. Show the preparation and casting books before fixture adjustment, including how a representative spell becomes available.",
      "title": "The probe applies levels while required choices can still be open",
      "trigger": "At level one the triple combination exposes both a familiar selection and a signature-spell selection. The current probe can advance even if one of those choices cannot be completed."
    },
    {
      "acceptance_ids": [
        "B3",
        "B5"
      ],
      "actual": "The standardBook condition skips Powerful Change entirely for both Unlettered combinations. Both receipts contain powerfulChange = null. BrownFurCastIntentRuntime compares the casting blueprint with the canonical Arcanist book, so the replacement book fails the product check regardless of whether Bull's Strength is listed. The successful Share casts exercise a different eligibility rule.",
      "blocking_rationale": "The skipped route is where combining the archetypes changes eligibility for a granted Brown-Fur feature. Its behavior and any resulting owner decision are material to NEW-10.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The qualification establishes how Powerful Change treats a supported ability-score Transmutation cast using the Unlettered Arcanist's own slots, and identifies whether that outcome follows the approved contract.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs",
        "line": 235
      },
      "priority": "P1",
      "requested_correction": "Check the expected book identity for each combination and characterize the replacement-book route with a naturally listed stat-bonus spell. If eligibility of this class-granted book requires a new gameplay choice, record the measured behavior and the precise owner question.",
      "requested_evidence": "Provide the book and spell IDs, armed score, ordinary and armed modifier, slot and reservoir deltas, and final toggle state for a representative Unlettered cast. If the selected level range offers no suitable spell, provide the checked list intersection and document the product's book restriction.",
      "title": "Powerful Change is skipped on the book that changes its eligibility",
      "trigger": "An Unlettered Brown-Fur character receives Powerful Change at level three and casts from replacement book 7c83e4d8c1db4d21b6b32c9540f25128."
    },
    {
      "acceptance_ids": [
        "B2",
        "B3"
      ],
      "actual": "The expected grants come from the same live addition and removal arrays being checked. UnionWith reduces automatic grants to presence, and the observer counts fact objects without checking their rank or grant source. For selections, two contributions in the live arrays make two observed states an accepted result.",
      "blocking_rationale": "B3 explicitly requires detecting competing or duplicate grants. The current check can accept a duplicated selection or a duplicate grant represented by one ranked fact.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The observer distinguishes an authorized replacement and re-addition from two surviving grants, and identifies which constituent accounts for each selected change.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs",
        "line": 161
      },
      "priority": "P1",
      "requested_correction": "Compare the observed state with independent per-constituent expectations for the selected boundaries. Preserve contribution counts and check native ranks, grant sources or matched constituent controls where a fact count is ambiguous.",
      "requested_evidence": "Show the level-one Consume Spells replacement and representative exploit/signature boundaries with expected source, observed count and rank where applicable. Demonstrate that a duplicate or competing contribution makes the check fail.",
      "title": "The grant check can accept the duplicate it is meant to detect",
      "trigger": "At level one Unlettered removes and re-adds Consume Spells. A surviving base grant can be hidden if both grants share a fact object. A selection contributed twice can likewise agree with the probe's computed expectation."
    },
    {
      "acceptance_ids": [
        "B1",
        "B4"
      ],
      "actual": "The recorded staging values match the required versions and hashes. The session's expectMods step checks active, loaded IDs only. The runner checks in-process loader and product DLLs, while the provider hashes in stagedMods are read from the pristine source directories. The recorded profile digest identifies the session JSON, which carries no CotW balance setting.",
      "blocking_rationale": "The named qualification can return PASS for an excluded provider version. The same session and provider DLL hashes can also describe two different replacement schedules.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A NEW-10 verdict is credited only to the admitted provider version and byte pairs, with the effective progression profile bound to the receipt.",
      "id": "R1-F4",
      "location": {
        "file": "scripts/compatibility/loader-compat/sessions/tabletop-s3-brown-fur-combinations.json",
        "line": 15
      },
      "priority": "P2",
      "requested_correction": "Add a NEW-10-specific admission or receipt check against the recorded in-process provider identities. Include the effective CotW balance profile and its settings fingerprint in the qualification record.",
      "requested_evidence": "Project the matching provider entries from the run's loader identity and the effective CotW fingerprint. Show that an offline version or digest mismatch is refused. This needs no launch with an unapproved provider.",
      "title": "The session verdict is not bound to the required provider inputs",
      "trigger": "A compatible-looking Favored Class build keeps the ZFavoredClass ID, or the same CotW DLL uses the normal 3/9 replacement schedule instead of the observed 4/10 schedule."
    },
    {
      "acceptance_ids": [
        "B2"
      ],
      "actual": "expectedGuid is computed solely from the currently loaded constituents. A consistently rekeyed constituent and wrapper can agree with that calculation.",
      "blocking_rationale": "The three recorded GUIDs at H match the earlier publication table. This affects future regression detection.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "A stability check also compares the selected wrapper to its owner-retained GUID.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/BrownFurFavoredClassCombinations.cs",
        "line": 74
      },
      "priority": "P3",
      "requested_correction": "Compare each combination key with the existing historical GUID as well as checking the provider's XOR construction.",
      "requested_evidence": "An offline comparison accepts the three recorded GUIDs and rejects a self-consistent replacement GUID.",
      "title": "Pin the three published wrapper GUIDs in the stability check",
      "trigger": "A constituent retains its internal name but changes GUID, and Favored Class regenerates the wrapper from the changed constituent."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s3-new10-brown-fur-20261130140918-35e2-r01-08d50f",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds a guarded observer and a native record for all three retained combinations. It records nine class-mechanics observations per wrapper, Share delivery from both casting-book types, and one Powerful Change enhancement from the standard Arcanist book. The production source matches the launch base.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "If the existing Arcanist-slot contract leaves replacement-book eligibility open, decide how Powerful Change should treat the Unlettered book after its behavior is documented.",
      "Review the final bounded NEW-10 qualification after the required observations are available."
    ],
    "scope_reviewed": "Final NEW-10 child checkpoint B1\u2013B5 on the fixed PR #241 candidate, including the complete feature diff and its affected harness, progression, spellbook and loader paths.",
    "unresolved_questions": [
      "Can each combination complete representative level-ups with legal constituent choices, and what preparation-book state follows those completed visits?",
      "Does the approved Powerful Change rule encompass the casting book supplied by the Unlettered Arcanist archetype?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
