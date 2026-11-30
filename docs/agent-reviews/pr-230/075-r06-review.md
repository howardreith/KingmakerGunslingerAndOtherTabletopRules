<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r06-review part=1/1 sha256=97e2cf72554b8f5661d21ebc662a9c4b770509ff5283a5cb4af05568b628480c -->
### Codex GPT-6.2 Astra — review — round 6 — candidate `f2156fffcd`

**Decision:** `changes_required` — Eight of the eleven prior findings are verified fixed. Final readiness still depends on resolving the repeat-save rule for six martial dread zombie cyclopes, establishing what DC the player sees, covering the cold-load interval for extra initial saves, and correcting the acceptance record.

## Continuation for Codex

Use the existing census to resolve the six identified cyclopes against creature or encounter evidence. If that evidence leaves a rules choice, present the six identities to the owner and record the dependency. Preserve the seven identities already settled by the owner. Inspect the two retained hotbar-tooltip captures for every displayed saving-throw or DC field. For cold load, look first for an existing trace covering deserialization of the two saved targets. A focused guarded observation is sufficient wherever the retained evidence ends. Update the current acceptance rows and source summary to match the results, preserving historical producers and failed verdicts. Keep the work on Turn Undead in draft PR #230 under the existing runtime, restoration and controller rules.

#### Findings

**R5-F6** · P2 · evidence_gap · blocks readiness — The six martial dread zombie cyclopes still lack a supported repeat-save decision
- Location: `docs/evidence/turn-undead/census-reconciliation.json:960`; acceptance: TU-04, TU-18, TU-19
- Trigger: A CR10 or CR11 Dread Zombie Cyclop Fighter, a linked fighter variant, or the CR14 barbarian variant fails its initial Turn save.
- Expected: Each supported variant has a repeat-save rule justified by its creature or encounter evidence, or a specific owner ruling where the adaptation remains ambiguous.
- Actual: The reconciliation identifies six fighter or barbarian variants, records their retained martial progression, and calls them stronger candidates for the dread-zombie template. It then attributes their mindless classification to a previous owner decision. The incorporated owner decision settles seven named identities and expressly asks for individual reconsideration of other dread zombie cyclopes. These six fall outside its list.
- Why it blocks / does not: The classification changes gameplay. After a failed initial save, all six currently lose every opportunity to recover before the minute expires.
- Requested correction: Resolve the six listed identities on their own evidence. If it cannot distinguish an intelligent dread zombie from a mindless adaptation, record the open question for the owner and correct the PASS claim. Preserve the seven settled exceptions.
- Requested evidence: Give the six GUIDs a traceable rules rationale or owner decision. Shared template evidence can cover linked variants. Show that the resulting classifications select the intended repeat-save behavior.

**R5-F3** · P2 · evidence_gap · blocks readiness — The tooltip check can miss a displayed DC that disagrees with the roll
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs:355`; acceptance: TU-21, TU-29
- Trigger: A player opens the pinned level-five cleric Turn action, for which the preview calculation and actual save differ.
- Expected: The displayed tooltip identifies the source formula and any numeric DC it exposes agrees with the actual save.
- Actual: In both profiles the native action rolled DC 15 and CalculateParams returned 16. The observer verified the tooltip's ability identity, then searched every active TMP_Text in the scene and retained the first description containing the formula. It did not identify the tooltip's saving-throw row or record whether a separate numeric DC was also visible.
- Why it blocks / does not: The recorded PASS would also occur with the correct formula in the description and an incorrect DC 16 elsewhere in the same tooltip.
- Requested correction: Inspect the active tooltip's saving-throw and DC fields in the existing vanilla and CotW captures. If a numeric mismatch is visible, correct the affected Turn presentation and verify it.
- Requested evidence: Tie the displayed fields to the direct action and CotW child in 062054Z and 061302Z. Record the number shown or confirm that the view exposes only the formula, alongside the native DC 15 roll. The existing click and pin evidence already covers those operations.

**R6-F1** · P2 · evidence_gap · blocks readiness — The cold-load observer starts after the interval in which an extra initial save could occur
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPersistence.cs:139`; acceptance: TU-25
- Trigger: A fresh process loads the named mid-effect save with the skeleton and zombie lord already affected.
- Expected: Loading the mid-effect fixture preserves both effects and produces zero new initial Turn saves. The intelligent target's next scheduled roll has the owned buff as its reason.
- Actual: The recipe completes expectLoadedFrom before starting final-reload. FinalReload finds the two existing effects, adds their owners to the trace, and then records subsequent saves. The observed duration change from 57.18 to 57.13 seconds, unchanged pool and correctly timed intelligent recovery establish persistence. A saving throw emitted during deserialization falls outside that trace.
- Why it blocks / does not: TU-25 explicitly requires absence of an extra initial save on load. A roll that leaves the persisted state intact would escape both the snapshot comparison and the post-load event count.
- Requested correction: Use a retained load-time Rulebook trace if available. Otherwise observe the same isolated cold load with Turn save observation active before deserialization.
- Requested evidence: For the two saved unit identities, show coverage from load start through the first scheduled recovery, with zero initial Turn saves, one owned intelligent recovery at its expected time and zero mindless recoveries.

**R5-F8** · P2 · required_gap · blocks readiness — The current handoff still gives conflicting acceptance dispositions
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:988`; acceptance: TU-36
- Trigger: The owner or controller uses the final index and source summary to determine what is ready for review.
- Expected: The current handoff gives each ID its applicable matrix disposition, evidence and remaining prerequisite. Historical results stay identifiable under their original producers.
- Actual: The final index now lists all 36 IDs, but TU-36 uses PENDING REVIEW outside the matrix's allowed dispositions. TU-04, TU-21 and TU-25 claim PASS despite the evidence gaps above. The current source summary also still describes the installed census, native resistance and rendered menu as pending despite citing completed observations later in the same record.
- Why it blocks / does not: The handoff gives conflicting answers about completed observations and leaves required claims marked PASS beyond the evidence.
- Requested correction: Update the current index, source summary and affected art qualification entries. Use the matrix statuses for acceptance and describe controller or owner review separately. Distinguish the census that ran from the six classifications still requiring resolution.
- Requested evidence: A reader can trace TU-01 through TU-36 to the relevant receipt or precise gap, including the exact-head gate, the original failed 040627Z run and the narrower successful reruns.

**R6-F2** · P3 · question · non-blocking — The repeated CotW hover diagnostic has no attribution
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:933`; acceptance: TU-27, TU-29
- Trigger: The native CotW submenu recycles its action slots during the presentation fixture.
- Expected: The handoff can identify whether the diagnostic occurs on the ordinary provider menu, during observer teardown, or while a player interacts with the Turn child.
- Actual: The implementation record reports an ActionBarSlot.Hover null-reference diagnostic during submenu recycling in both 045002Z and 061302Z. Its timing relative to the Turn row is unspecified.
- Why it blocks / does not: Menu activation, drag/drop and cold-pin execution succeeded. The available record does not attribute the diagnostic to Turn or establish a player-visible failure.
- Requested correction: Check the retained stack and timing against the before-feat and after-feat menu observations, and record the attribution if available.
- Requested evidence: A compact event or stack reference locating the affected row and interaction is sufficient.

#### Prior finding assessments

- **R5-F1** — `fix_verified` — 062054Z follows the failed DC 12 target on its own turn. Its native UnitMoveTo increased separation from 2.06 to 19.27 metres. The caster spent one use and the standard action, the engine reported that the ability does not provoke, and the next owned roll used DC 12 six seconds later.
- **R5-F2** — `fix_verified` — The recorded 040627Z event identifies the wizard fear's own successful DC 11 save before the separate DC 16 Turn save. In 061302Z, two failed applications at DC 14 and 17 left one effect owned by the later caster. Successful DC 17 recovery removed that effect while the independent wizard fact and Frightened condition survived.
- **R5-F3** — `fix_rejected` — Vanilla discovery, CotW before-and-after eligibility, native activation, source debit, drag/drop and cold-pin execution are verified. The scene-wide formula match leaves the displayed numeric DC question open.
- **R5-F4** — `fix_verified` — The native records identify the available and unavailable feat rows, learned fact within the sheet viewport, and active affected-unit status. They bind the supplied 64-pixel feat sprite and intended native Fear status sprite to the respective views and screenshot hashes.
- **R5-F5** — `fix_verified` — 061302Z records ordinary channel resistance of +4 and contextual Resist Life of +2 on initial and repeat saves. Matched casters with the installed Sun Domain bypass received neither modifier on the corresponding rolls.
- **R5-F6** — `fix_rejected` — The new reconciliation supplies independent installed references for all 30 fallback records and 17 cyclopes. Its rationale for six martial variants relies on an owner ruling that covered other named identities. Their gameplay decision remains open.
- **R5-F7** — `fix_verified` — The character-mutating presentation step is terminal in its own launch. The CotW cold-pin check starts a fresh process with the named output save, and subsequent independent preparations start from the original fixture.
- **R5-F8** — `fix_rejected` — The 36-row index and historical failure explanation are present. The unsupported PASS entries, non-matrix TU-36 status and contradictory current summaries still prevent an accurate final handoff.
- **R5-F9** — `fix_verified` — The matched Turn and Toughness level-ups both retained 5 of 6 uses. Reopening the native palette retained 4 of 6 uses and one Turn row, and the cold CotW pin retained 3 of 6.
- **R5-F10** — `fix_verified` — The CotW mixed encounter records a mortal one-HP skeleton with immortality false. It failed the DC 22 save, acquired Turn, and remained alive at one HP with its allegiance preserved.
- **R5-F11** — `fix_verified` — The catalog now accounts for eleven stable identities, including the separately authorized optional paladin child. The description matches the blueprint manifest tail.

#### Evidence assessment

- **Inspected:** The enrolled mission and its incorporated owner decisions, acceptance matrix, art appendix, repository instructions, validation policy, workflow, feature diff, developer report, transcript and prior findings ledger.; The production source and blueprint registration for all four channel sources, the additional CotW paladin payment route, targeting, resistance, flight, repeat saves, persistence, publication, localization and icon consumers.; The installed contract extracts, census, guarded recipes, observer source, final native observations, historical failure records, final review controls and current acceptance index.
- **Executed verification:** The controller ran Invoke-KmgGate.ps1 with the turn-undead filter at the exact review commit. Production compilation passed and all 25 selected tests passed in a 4.2-second gate. I checked the receipt against its log.; Guarded vanilla session 062054Z and CotW session 061302Z recorded six and three passing launches respectively on Kingmaker 2.1.7b. Both used producer 9348636832360513b55dcebc7321ce2164aa48b3, package SHA-256 055d92dd2d8c04a7d6d82fee7d0179a8ce4f014336f24d65991cf027be3ff9cb and DLL SHA-256 c7a071613fdcaebdfa926cd7278271bf968be4b8ed5b009989c536e11a9ab880. The diff from that producer to H contains only the implementation record and the recorded observations. Both transactions report restored settings and unchanged protected saves and installation.; I compared the 139 vanilla and 140 CotW census entries with the reconciliation, checked the eleven appended blueprint identities, verified both supplied masters and packaged PNG hashes, and inspected the actual exports at 32, 48 and 64 pixels on dark and parchment backgrounds in color and grayscale.
- **Source inspection only:** The tooltip observer searches scene-wide text for a formula. The reload observer starts tracking the two units after the save has loaded. These findings identify limits of the observers.; The production round rule suppresses repeat saves for units classified as mindless. The reconciliation records all six martial cyclopes in that category.
- **Required gaps:** Determine whether either native hotbar tooltip displays a numeric DC and, if so, whether it agrees with the rolled DC.; Resolve or obtain an owner ruling for the six martial dread zombie cyclopes whose repeat saves are currently suppressed.; Establish the count of initial Turn saves during cold-load deserialization.; Bring the current acceptance index and source summary into agreement with the verified results and outstanding requirements.
- **Limitations:** This review used the detached read-only snapshot. Native results come from the recorded guarded sessions. The full foreground transcript, native screenshot pixels and unfiltered game logs remain in the lab. I inspected the packaged icon pixels directly.; The CotW evidence applies to the enrolled 1.14.4c-2.1 profile. Historical observations retain their original producer and verdict.

#### Summary

- **Delivered behavior:** The candidate integrates the feat and its two supplied icons with four channel sources and the supported CotW paladin payment option. Native records substantiate source spending, friendly and hostile targeting, real-time and turn-based flight, ordinary mindless persistence, intelligent recovery, expiry, resistance and bypass, and cold execution of a natively pinned CotW child.
- **Scope reviewed:** The complete Turn Undead final checkpoint on draft PR #230, including production behavior, supported CotW integration, icon provenance and presentation, persistence, guarded restoration, exact-candidate validation and all eleven pending findings.
- **Pending later-phase work:** none
- **Unresolved questions:** Which displayed DC fields accompany the pinned action's formula in vanilla and CotW?; What source or owner decision governs the six martial dread zombie cyclopes?; Does the retained native trace cover initial Turn saves during deserialization?; Which menu interaction generated the repeated CotW hover diagnostic?
- **Remaining owner review:** Judge the supplied feat emblem and execution painting in the actual game views. The pale sun has limited contrast on parchment at 32 pixels.; Decide the repeat-save treatment for the six identified martial cyclopes if the available creature evidence leaves the adaptation ambiguous.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22b27-19ba-7ab1-820b-bc02a7fec95d`, duration 1758.8s, response sha256 `70c40bd78c77076beb199227d5ac061f296da8c17d97f91b57c6d99db1f55a0f`, request `kmg-codex-turn-undead-20261129123832-cc13-r06-646a8c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f2156fffcdf102e3ed6ca9e74de77eeba7a16d3b",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Eight of the eleven prior findings are verified fixed. Final readiness still depends on resolving the repeat-save rule for six martial dread zombie cyclopes, establishing what DC the player sees, covering the cold-load interval for extra initial saves, and correcting the acceptance record.\n\n## Continuation for Codex\n\nUse the existing census to resolve the six identified cyclopes against creature or encounter evidence. If that evidence leaves a rules choice, present the six identities to the owner and record the dependency. Preserve the seven identities already settled by the owner. Inspect the two retained hotbar-tooltip captures for every displayed saving-throw or DC field. For cold load, look first for an existing trace covering deserialization of the two saved targets. A focused guarded observation is sufficient wherever the retained evidence ends. Update the current acceptance rows and source summary to match the results, preserving historical producers and failed verdicts. Keep the work on Turn Undead in draft PR #230 under the existing runtime, restoration and controller rules.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller ran Invoke-KmgGate.ps1 with the turn-undead filter at the exact review commit. Production compilation passed and all 25 selected tests passed in a 4.2-second gate. I checked the receipt against its log.",
      "Guarded vanilla session 062054Z and CotW session 061302Z recorded six and three passing launches respectively on Kingmaker 2.1.7b. Both used producer 9348636832360513b55dcebc7321ce2164aa48b3, package SHA-256 055d92dd2d8c04a7d6d82fee7d0179a8ce4f014336f24d65991cf027be3ff9cb and DLL SHA-256 c7a071613fdcaebdfa926cd7278271bf968be4b8ed5b009989c536e11a9ab880. The diff from that producer to H contains only the implementation record and the recorded observations. Both transactions report restored settings and unchanged protected saves and installation.",
      "I compared the 139 vanilla and 140 CotW census entries with the reconciliation, checked the eleven appended blueprint identities, verified both supplied masters and packaged PNG hashes, and inspected the actual exports at 32, 48 and 64 pixels on dark and parchment backgrounds in color and grayscale."
    ],
    "inspected": [
      "The enrolled mission and its incorporated owner decisions, acceptance matrix, art appendix, repository instructions, validation policy, workflow, feature diff, developer report, transcript and prior findings ledger.",
      "The production source and blueprint registration for all four channel sources, the additional CotW paladin payment route, targeting, resistance, flight, repeat saves, persistence, publication, localization and icon consumers.",
      "The installed contract extracts, census, guarded recipes, observer source, final native observations, historical failure records, final review controls and current acceptance index."
    ],
    "limitations": [
      "This review used the detached read-only snapshot. Native results come from the recorded guarded sessions. The full foreground transcript, native screenshot pixels and unfiltered game logs remain in the lab. I inspected the packaged icon pixels directly.",
      "The CotW evidence applies to the enrolled 1.14.4c-2.1 profile. Historical observations retain their original producer and verdict."
    ],
    "required_gaps": [
      "Determine whether either native hotbar tooltip displays a numeric DC and, if so, whether it agrees with the rolled DC.",
      "Resolve or obtain an owner ruling for the six martial dread zombie cyclopes whose repeat saves are currently suppressed.",
      "Establish the count of initial Turn saves during cold-load deserialization.",
      "Bring the current acceptance index and source summary into agreement with the verified results and outstanding requirements."
    ],
    "source_inspection_only": [
      "The tooltip observer searches scene-wide text for a formula. The reload observer starts tracking the two units after the save has loaded. These findings identify limits of the observers.",
      "The production round rule suppresses repeat saves for units classified as mindless. The reconciliation records all six martial cyclopes in that category."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-04",
        "TU-18",
        "TU-19"
      ],
      "actual": "The reconciliation identifies six fighter or barbarian variants, records their retained martial progression, and calls them stronger candidates for the dread-zombie template. It then attributes their mindless classification to a previous owner decision. The incorporated owner decision settles seven named identities and expressly asks for individual reconsideration of other dread zombie cyclopes. These six fall outside its list.",
      "blocking_rationale": "The classification changes gameplay. After a failed initial save, all six currently lose every opportunity to recover before the minute expires.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each supported variant has a repeat-save rule justified by its creature or encounter evidence, or a specific owner ruling where the adaptation remains ambiguous.",
      "id": "R5-F6",
      "location": {
        "file": "docs/evidence/turn-undead/census-reconciliation.json",
        "line": 960
      },
      "priority": "P2",
      "requested_correction": "Resolve the six listed identities on their own evidence. If it cannot distinguish an intelligent dread zombie from a mindless adaptation, record the open question for the owner and correct the PASS claim. Preserve the seven settled exceptions.",
      "requested_evidence": "Give the six GUIDs a traceable rules rationale or owner decision. Shared template evidence can cover linked variants. Show that the resulting classifications select the intended repeat-save behavior.",
      "title": "The six martial dread zombie cyclopes still lack a supported repeat-save decision",
      "trigger": "A CR10 or CR11 Dread Zombie Cyclop Fighter, a linked fighter variant, or the CR14 barbarian variant fails its initial Turn save."
    },
    {
      "acceptance_ids": [
        "TU-21",
        "TU-29"
      ],
      "actual": "In both profiles the native action rolled DC 15 and CalculateParams returned 16. The observer verified the tooltip's ability identity, then searched every active TMP_Text in the scene and retained the first description containing the formula. It did not identify the tooltip's saving-throw row or record whether a separate numeric DC was also visible.",
      "blocking_rationale": "The recorded PASS would also occur with the correct formula in the description and an incorrect DC 16 elsewhere in the same tooltip.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The displayed tooltip identifies the source formula and any numeric DC it exposes agrees with the actual save.",
      "id": "R5-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs",
        "line": 355
      },
      "priority": "P2",
      "requested_correction": "Inspect the active tooltip's saving-throw and DC fields in the existing vanilla and CotW captures. If a numeric mismatch is visible, correct the affected Turn presentation and verify it.",
      "requested_evidence": "Tie the displayed fields to the direct action and CotW child in 062054Z and 061302Z. Record the number shown or confirm that the view exposes only the formula, alongside the native DC 15 roll. The existing click and pin evidence already covers those operations.",
      "title": "The tooltip check can miss a displayed DC that disagrees with the roll",
      "trigger": "A player opens the pinned level-five cleric Turn action, for which the preview calculation and actual save differ."
    },
    {
      "acceptance_ids": [
        "TU-25"
      ],
      "actual": "The recipe completes expectLoadedFrom before starting final-reload. FinalReload finds the two existing effects, adds their owners to the trace, and then records subsequent saves. The observed duration change from 57.18 to 57.13 seconds, unchanged pool and correctly timed intelligent recovery establish persistence. A saving throw emitted during deserialization falls outside that trace.",
      "blocking_rationale": "TU-25 explicitly requires absence of an extra initial save on load. A roll that leaves the persisted state intact would escape both the snapshot comparison and the post-load event count.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Loading the mid-effect fixture preserves both effects and produces zero new initial Turn saves. The intelligent target's next scheduled roll has the owned buff as its reason.",
      "id": "R6-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPersistence.cs",
        "line": 139
      },
      "priority": "P2",
      "requested_correction": "Use a retained load-time Rulebook trace if available. Otherwise observe the same isolated cold load with Turn save observation active before deserialization.",
      "requested_evidence": "For the two saved unit identities, show coverage from load start through the first scheduled recovery, with zero initial Turn saves, one owned intelligent recovery at its expected time and zero mindless recoveries.",
      "title": "The cold-load observer starts after the interval in which an extra initial save could occur",
      "trigger": "A fresh process loads the named mid-effect save with the skeleton and zombie lord already affected."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The final index now lists all 36 IDs, but TU-36 uses PENDING REVIEW outside the matrix's allowed dispositions. TU-04, TU-21 and TU-25 claim PASS despite the evidence gaps above. The current source summary also still describes the installed census, native resistance and rendered menu as pending despite citing completed observations later in the same record.",
      "blocking_rationale": "The handoff gives conflicting answers about completed observations and leaves required claims marked PASS beyond the evidence.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The current handoff gives each ID its applicable matrix disposition, evidence and remaining prerequisite. Historical results stay identifiable under their original producers.",
      "id": "R5-F8",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 988
      },
      "priority": "P2",
      "requested_correction": "Update the current index, source summary and affected art qualification entries. Use the matrix statuses for acceptance and describe controller or owner review separately. Distinguish the census that ran from the six classifications still requiring resolution.",
      "requested_evidence": "A reader can trace TU-01 through TU-36 to the relevant receipt or precise gap, including the exact-head gate, the original failed 040627Z run and the narrower successful reruns.",
      "title": "The current handoff still gives conflicting acceptance dispositions",
      "trigger": "The owner or controller uses the final index and source summary to determine what is ready for review."
    },
    {
      "acceptance_ids": [
        "TU-27",
        "TU-29"
      ],
      "actual": "The implementation record reports an ActionBarSlot.Hover null-reference diagnostic during submenu recycling in both 045002Z and 061302Z. Its timing relative to the Turn row is unspecified.",
      "blocking_rationale": "Menu activation, drag/drop and cold-pin execution succeeded. The available record does not attribute the diagnostic to Turn or establish a player-visible failure.",
      "blocks_readiness": false,
      "category": "question",
      "expected": "The handoff can identify whether the diagnostic occurs on the ordinary provider menu, during observer teardown, or while a player interacts with the Turn child.",
      "id": "R6-F2",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 933
      },
      "priority": "P3",
      "requested_correction": "Check the retained stack and timing against the before-feat and after-feat menu observations, and record the attribution if available.",
      "requested_evidence": "A compact event or stack reference locating the affected row and interaction is sufficient.",
      "title": "The repeated CotW hover diagnostic has no attribution",
      "trigger": "The native CotW submenu recycles its action slots during the presentation fixture."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F1",
      "rationale": "062054Z follows the failed DC 12 target on its own turn. Its native UnitMoveTo increased separation from 2.06 to 19.27 metres. The caster spent one use and the standard action, the engine reported that the ability does not provoke, and the next owned roll used DC 12 six seconds later."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F2",
      "rationale": "The recorded 040627Z event identifies the wizard fear's own successful DC 11 save before the separate DC 16 Turn save. In 061302Z, two failed applications at DC 14 and 17 left one effect owned by the later caster. Successful DC 17 recovery removed that effect while the independent wizard fact and Frightened condition survived."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R5-F3",
      "rationale": "Vanilla discovery, CotW before-and-after eligibility, native activation, source debit, drag/drop and cold-pin execution are verified. The scene-wide formula match leaves the displayed numeric DC question open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F4",
      "rationale": "The native records identify the available and unavailable feat rows, learned fact within the sheet viewport, and active affected-unit status. They bind the supplied 64-pixel feat sprite and intended native Fear status sprite to the respective views and screenshot hashes."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F5",
      "rationale": "061302Z records ordinary channel resistance of +4 and contextual Resist Life of +2 on initial and repeat saves. Matched casters with the installed Sun Domain bypass received neither modifier on the corresponding rolls."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R5-F6",
      "rationale": "The new reconciliation supplies independent installed references for all 30 fallback records and 17 cyclopes. Its rationale for six martial variants relies on an owner ruling that covered other named identities. Their gameplay decision remains open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F7",
      "rationale": "The character-mutating presentation step is terminal in its own launch. The CotW cold-pin check starts a fresh process with the named output save, and subsequent independent preparations start from the original fixture."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R5-F8",
      "rationale": "The 36-row index and historical failure explanation are present. The unsupported PASS entries, non-matrix TU-36 status and contradictory current summaries still prevent an accurate final handoff."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F9",
      "rationale": "The matched Turn and Toughness level-ups both retained 5 of 6 uses. Reopening the native palette retained 4 of 6 uses and one Turn row, and the cold CotW pin retained 3 of 6."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F10",
      "rationale": "The CotW mixed encounter records a mortal one-HP skeleton with immortality false. It failed the DC 22 save, acquired Turn, and remained alive at one HP with its allegiance preserved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F11",
      "rationale": "The catalog now accounts for eleven stable identities, including the separately authorized optional paladin child. The description matches the blueprint manifest tail."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r06-646a8c",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate integrates the feat and its two supplied icons with four channel sources and the supported CotW paladin payment option. Native records substantiate source spending, friendly and hostile targeting, real-time and turn-based flight, ordinary mindless persistence, intelligent recovery, expiry, resistance and bypass, and cold execution of a natively pinned CotW child.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the supplied feat emblem and execution painting in the actual game views. The pale sun has limited contrast on parchment at 32 pixels.",
      "Decide the repeat-save treatment for the six identified martial cyclopes if the available creature evidence leaves the adaptation ambiguous."
    ],
    "scope_reviewed": "The complete Turn Undead final checkpoint on draft PR #230, including production behavior, supported CotW integration, icon provenance and presentation, persistence, guarded restoration, exact-candidate validation and all eleven pending findings.",
    "unresolved_questions": [
      "Which displayed DC fields accompany the pinned action's formula in vanilla and CotW?",
      "What source or owner decision governs the six martial dread zombie cyclopes?",
      "Does the retained native trace cover initial Turn saves during deserialization?",
      "Which menu interaction generated the repeated CotW hover diagnostic?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
