<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r03-review part=1/1 sha256=9ec30157bc1be985cdf41ff8860595e097767935488bb5573e639ddf5039ed72 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `16d159e65a`

**Decision:** `ready_for_owner_review` — All eight pending findings are resolved. The production changes, candidate-bound focused gate and retained DATA observations support the nine repairs under the amended mission. The matched baseline establishes both presentation faults, and the new reaction cases establish the previously missing refusal and interruption behavior. The unexplained forced-end walk also fails on the baseline and is documented separately. One optional improvement would make the saved-game evidence easier to audit. No blocking requirement remains.

#### Findings

**R3-F1** · P3 · optional_polish · non-blocking — Freeze the cold-load save observations when each shot is judged
- Location: `tools/LoaderCompatHarness/ReporterRepairsProbe.cs:1329`; acceptance: —
- Basis: `follow_up` — amendment:1; origin: scope_change (OWNER AMENDMENT 1 brought the ring save comparison into the effective mission. Reviewing its fresh-process evidence exposed this existing observer bookkeeping issue.)
- Consequence: A reader replaying the saved JSON can see more matching saves than the assertion actually evaluated, which makes the isolated attack window harder to audit.
- Evidence: In DATA 20261226T213630Z-ring-candidate.json, lines 3925–3933, the Force shot's target has Reflex entries at DC 29 and DC 13. ReporterRepairsProbe.cs lines 1322–1333 retain the mutable array and evaluate the count before the next switch.
- Trigger: A saving throw occurs after the Force shot's assertion and before the observer is cleared for the next weapon set.
- Expected: The retained per-shot save list should represent the same observation window used by the assertion.
- Actual: ReporterSaveCheck assigns the live repairWatch.Saves array to the completed shot. The next weapon switch can yield for 2.5 seconds before Clear replaces that array, allowing later events to enter the previous shot's retained evidence.
- Why it blocks / does not: The assertion evaluates the isolated target and type before the next yield. Independent ring comparisons, persisted DC records and the transferred shot corroborate the required behavior. The issue affects the retained observation's clarity.
- Requested correction: Snapshot the save array when the shot is judged and retain the checked target identity, including the splash recipient. Keep subsequent unrelated events outside that shot's record.
- Requested evidence: In a subsequent save comparison, confirm that the retained target-specific rows reproduce the asserted count and DC after later equipment changes.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The dispatch path now records the last valid threat position and requires actual displacement for a disengagement reaction. DATA 014257Z shows stationary sight loss ending engagement with no roll, no debit and the loaded round retained. The matched bow fires, both real walk-away controls fire once, and initial obstruction refuses the firearm. The handoff explicitly describes the provider difference.
- **R1-F12** — `fix_verified` — DATA 012406Z and 014257Z cover the active and loaded-disabled provider paths, with the absent-provider control retained. The drawn-card observations identify text locations and occurrences for all three firearms, actual crossbows and Eastern controls in English and Chinese. The hand-use and custom-map results support the narrowed claims, and the untested renamed feat-list presentation is disclosed.
- **R1-F13** — `fix_verified` — DATA 010137Z and 022014Z reproduce the reported set ordering with blades and the changed third set. The stored pistol falls from five enabled renderers on the baseline to zero on the candidate, while the drawn world pistol retains five. The frame observations, matching views, reopen and cold-load checks also preserve the blade, dual-pistol and long-gun controls.
- **R1-F14** — `fix_verified` — The matched baseline records the self-targeted reload prediction, natural combat exit, empty command and queue, and a visible self-line through idle and roughly three metres of movement. The candidate suppresses that line while retaining legitimate targeting controls. The separate forced transition is identified, with the failed combined walk reproduced on the baseline and the standalone candidate walk measured successfully.
- **R1-F16** — `fix_verified` — The revised handoff, Unreleased notes and unsent reply distinguish initial refusals from interrupted committed reactions, describe the stationary sight-loss failure and repair, narrow the card claims and explain the second decal's native clearing. They preserve the failed runs, separate the verified build identities and report the gate counts accurately. The belt and independent grouping decisions remain explicit.
- **R1-F5** — `fix_verified` — ExtraDiscovery now requires the active Tweak or Treat provider and the selection's own expected AssetGuid before admitting it to registration and filtering. DATA 014257Z shows unchanged lists and excluded filter membership for disabled and wrong-identity parents, with translated, repeated-registration and invalid-prerequisite controls. The active provider's actual feat selections and converted round after cold load are supported by 012406Z.
- **R1-F7** — `fix_verified` — DATA 014257Z exercises class-authority loss before dispatch and after ordering with Focus and Snap Shot retained, alongside a successful authorized zero-grit control. Target loss during the pending reload answer prevents payment and firing. Loss after loading preserves the paid round without firing. The limited Lightning Reload cases record Swift state and refusal behavior, and the retained opposed-user controls account for each completed shot and payment.
- **R2-F1** — `fix_verified` — OWNER AMENDMENT 1 expressly authorizes the additional Ring of Circumstances repair in PR #320, removing the earlier requirement to exclude this otherwise unamended gameplay change. The repair is isolated in commit 30943a008. The active, unsuppressed verified buff contributes once at infusion through the existing serialized DC. Matched native saves establish the intended bonus, stacking, toggle directions, splash, transfer and fresh-load behavior, including the v0.0.219 Toxicant/Gun Chemist trial.

#### Evidence assessment

- **Inspected:** Controller mission, OWNER AMENDMENT 1, developer report, transcript notice, prior findings ledger, applicable repository instructions, feature diff and changed-file inventory.; Production changes and affected callers for firearm identification, feat selection and effects, optional-provider registration, discovery filtering, ordnance capture and display, model visibility, reaction dispatch and reload handling, and targeting-line ownership.; Changed domain tests, loader harness probes, session definitions, retained native observations, visual evidence, changelog, gear documentation and consolidated handoff.; Production differences between the tested development packages and the candidate, and the recorded v0.0.219 trial merge ancestry.
- **Executed verification:** Verified the controller receipt and log for the focused gate at 16d159e65a029de2eafc4e44749a276daf6146e3. Production compilation passed. Of 3,531 registered tests, 3,527 were selected, 3,526 passed, one symbolic-link test was inapplicable and none failed. Four tests require explicit selection. Duration was 73 seconds.; Compared the retained DATA sessions against their package identities, launch outcomes, measurements and restoration records. The current production source matches followup-7 at ba3e3a259, package SHA-256 a62f4a3657b1dc7c12dee4e4b2f50fc451f00fb12602af4c26104d84262b1f2c, DLL SHA-256 37c455e2e8d0cb7465e95013507580234b2dc7bbe1c7e148541732e2d76d9991.; DATA 20261227T012406Z, 014257Z and 013511Z establish the provider, discovery, reaction, Point-Blank Master, rendered-card and damage-display results on followup-7. Inspected the failed predecessor runs and their corrected controls.; DATA 20261227T010137Z and 022014Z provide matched baseline and candidate observations of the stored pistol and self-targeted reload line. Inspected the matching visual comparison and the separate failed walk records 021510Z and 021735Z.; DATA 20261226T214317Z, 213630Z, 215021Z and 214607Z establish the ring baseline, corrected target saves, fresh-process persistence, modded comparison and Toxicant/Gun Chemist trial merge. The active option changes Force and splash DC from 18 to 19, stacked DC from 22 to 23 and Intelligence-option DC from 19 to 20.; Inspected earlier DATA regression records including 140229Z, 140909Z, 141248Z, 162117Z, 163914Z and 164736Z for opposed reactions, turn-based play, persistence, spellstrike, bomb gear, weapon controls, Deadeye and the controlled damage baseline.; Checked the retained DATA restoration summaries, including failed sessions. The records report restoration of the disposable copy, settings and protected owner files. No passing conclusion relies on the failed OLD LAPTOP run.
- **Source inspection only:** Reviewed the shared stored-DC consumers for converted riders, old-record compatibility and exclusion of Toxicant's own toxin. Each individual poison or rider saving throw was not independently exercised.; Reviewed optional-provider refusal and rollback paths beyond the measured substitutions, including preservation of unrelated selections and existing firearm identity rules.; Reviewed the narrow reload prediction-line guard and the separation of firearm reaction, normal attack, handling provocation and resource-commit paths. Native results establish the exercised cases only.
- **Required gaps:** none
- **Limitations:** This was a read-only independent review. I did not build or launch Kingmaker. The foreground developer transcript was withheld, so execution confirmation rests on the controller gate receipt and retained native records.; Native testing used DATA's disposable Kingmaker 2.1.7b copy with UMM 0.32.4. The reporter's private configuration and translated provider builds were unavailable. Weapon Focus Plus and Arms and Armor were source builds.; The branch remains based on v0.0.218. Only the ring comparison ran on the local v0.0.219 trial merge. The handoff identifies the changelog conflict.; The sight-transition fixture substitutes the engine's obstacle answer. The combined forced-end walk remains unexplained on both builds. The naturally ended combat comparison and standalone line-state session supply the relevant successful movement controls.; The cold-load Force record retains a later DC 13 event alongside its judged DC 29 event. The isolated target-save assertions, stored records and transferred-round control support the result. R3-F1 records the evidence-quality improvement.; The controlled damage baseline retained in the evidence shows 7d4 = 29. I could not independently locate the separate 7d4 = 27 example mentioned in the handoff.

#### Summary

- **Delivered behavior:** The candidate supports firearm Point-Blank Master, CotW Ranged Study and Snap Shot, guarded Extra Discovery integration, corrected ordnance formulas and WFP presentation, hidden stored pistols, suppression of the demonstrated reload self-line, and the creator's Ring of Circumstances DC bonus at infusion. The measured controls preserve firearm isolation, independent reload costs, normal damage, existing save records and the separate ordnance pool.
- **Scope reviewed:** Reviewed the complete feature against the original mission and OWNER AMENDMENT 1, including all eight pending findings. Adjacent paths examined include native feat menus and persistence, crossbow isolation, melee priority, reaction interruption and handling, resource-limited reloads, opposed users, ordnance serialization and transfer, spellstrike, Deadeye action use, Eastern grips and group bonuses, inventory and world refresh, targeting disposal, optional-provider refusal and restoration evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** The reporter's exact intermittent dashed-line trigger remains unknown beyond the demonstrated self-reload sequence.; The second scene's forced-end walk fails on both builds when combined with the preceding scene. Its cause remains unexplained.; A renamed WFP group in the feat list and individual toxin or converted-rider saves remain outside the measured cases.
- **Remaining owner review:** Judge the inventory and localized presentation against the reporter's intended appearance.; Decide separately on future firearm fighter training, WFP feat sharing, the bomb belt, doubled feat names and any broader ability-DC integrations.; Decide on integration with current master, merge and release. This review grants no publication or release approval.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `232371f1648ed2e9f0f4140c4232d3ee41a1923c1cca84f413a52690e40ec6c9`.

Codex CLI `0.179.0`, thread `01a2b559-0e56-7f92-abfd-f92f5a9ab869`, duration 574.5s, response sha256 `ac467d57ad7cb507274f818d1e73fa2e3a31c5091df4a6349f32e40e666dc12d`, request `kmg-codex-v217-firearm-followup-20261226012448-27bf-r03-80bff6`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "16d159e65a029de2eafc4e44749a276daf6146e3",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All eight pending findings are resolved. The production changes, candidate-bound focused gate and retained DATA observations support the nine repairs under the amended mission. The matched baseline establishes both presentation faults, and the new reaction cases establish the previously missing refusal and interruption behavior. The unexplained forced-end walk also fails on the baseline and is documented separately. One optional improvement would make the saved-game evidence easier to audit. No blocking requirement remains.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller receipt and log for the focused gate at 16d159e65a029de2eafc4e44749a276daf6146e3. Production compilation passed. Of 3,531 registered tests, 3,527 were selected, 3,526 passed, one symbolic-link test was inapplicable and none failed. Four tests require explicit selection. Duration was 73 seconds.",
      "Compared the retained DATA sessions against their package identities, launch outcomes, measurements and restoration records. The current production source matches followup-7 at ba3e3a259, package SHA-256 a62f4a3657b1dc7c12dee4e4b2f50fc451f00fb12602af4c26104d84262b1f2c, DLL SHA-256 37c455e2e8d0cb7465e95013507580234b2dc7bbe1c7e148541732e2d76d9991.",
      "DATA 20261227T012406Z, 014257Z and 013511Z establish the provider, discovery, reaction, Point-Blank Master, rendered-card and damage-display results on followup-7. Inspected the failed predecessor runs and their corrected controls.",
      "DATA 20261227T010137Z and 022014Z provide matched baseline and candidate observations of the stored pistol and self-targeted reload line. Inspected the matching visual comparison and the separate failed walk records 021510Z and 021735Z.",
      "DATA 20261226T214317Z, 213630Z, 215021Z and 214607Z establish the ring baseline, corrected target saves, fresh-process persistence, modded comparison and Toxicant/Gun Chemist trial merge. The active option changes Force and splash DC from 18 to 19, stacked DC from 22 to 23 and Intelligence-option DC from 19 to 20.",
      "Inspected earlier DATA regression records including 140229Z, 140909Z, 141248Z, 162117Z, 163914Z and 164736Z for opposed reactions, turn-based play, persistence, spellstrike, bomb gear, weapon controls, Deadeye and the controlled damage baseline.",
      "Checked the retained DATA restoration summaries, including failed sessions. The records report restoration of the disposable copy, settings and protected owner files. No passing conclusion relies on the failed OLD LAPTOP run."
    ],
    "inspected": [
      "Controller mission, OWNER AMENDMENT 1, developer report, transcript notice, prior findings ledger, applicable repository instructions, feature diff and changed-file inventory.",
      "Production changes and affected callers for firearm identification, feat selection and effects, optional-provider registration, discovery filtering, ordnance capture and display, model visibility, reaction dispatch and reload handling, and targeting-line ownership.",
      "Changed domain tests, loader harness probes, session definitions, retained native observations, visual evidence, changelog, gear documentation and consolidated handoff.",
      "Production differences between the tested development packages and the candidate, and the recorded v0.0.219 trial merge ancestry."
    ],
    "limitations": [
      "This was a read-only independent review. I did not build or launch Kingmaker. The foreground developer transcript was withheld, so execution confirmation rests on the controller gate receipt and retained native records.",
      "Native testing used DATA's disposable Kingmaker 2.1.7b copy with UMM 0.32.4. The reporter's private configuration and translated provider builds were unavailable. Weapon Focus Plus and Arms and Armor were source builds.",
      "The branch remains based on v0.0.218. Only the ring comparison ran on the local v0.0.219 trial merge. The handoff identifies the changelog conflict.",
      "The sight-transition fixture substitutes the engine's obstacle answer. The combined forced-end walk remains unexplained on both builds. The naturally ended combat comparison and standalone line-state session supply the relevant successful movement controls.",
      "The cold-load Force record retains a later DC 13 event alongside its judged DC 29 event. The isolated target-save assertions, stored records and transferred-round control support the result. R3-F1 records the evidence-quality improvement.",
      "The controlled damage baseline retained in the evidence shows 7d4 = 29. I could not independently locate the separate 7d4 = 27 example mentioned in the handoff."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Reviewed the shared stored-DC consumers for converted riders, old-record compatibility and exclusion of Toxicant's own toxin. Each individual poison or rider saving throw was not independently exercised.",
      "Reviewed optional-provider refusal and rollback paths beyond the measured substitutions, including preservation of unrelated selections and existing firearm identity rules.",
      "Reviewed the narrow reload prediction-line guard and the separation of firearm reaction, normal attack, handling provocation and resource-commit paths. Native results establish the exercised cases only."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "ReporterSaveCheck assigns the live repairWatch.Saves array to the completed shot. The next weapon switch can yield for 2.5 seconds before Clear replaces that array, allowing later events to enter the previous shot's retained evidence.",
      "basis": {
        "consequence": "A reader replaying the saved JSON can see more matching saves than the assertion actually evaluated, which makes the isolated attack window harder to audit.",
        "evidence": "In DATA 20261226T213630Z-ring-candidate.json, lines 3925\u20133933, the Force shot's target has Reflex entries at DC 29 and DC 13. ReporterRepairsProbe.cs lines 1322\u20131333 retain the mutable array and evaluate the count before the next switch.",
        "kind": "follow_up",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 brought the ring save comparison into the effective mission. Reviewing its fresh-process evidence exposed this existing observer bookkeeping issue.",
        "reference": "amendment:1",
        "related_to": []
      },
      "blocking_rationale": "The assertion evaluates the isolated target and type before the next yield. Independent ring comparisons, persisted DC records and the transferred shot corroborate the required behavior. The issue affects the retained observation's clarity.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The retained per-shot save list should represent the same observation window used by the assertion.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/ReporterRepairsProbe.cs",
        "line": 1329
      },
      "priority": "P3",
      "requested_correction": "Snapshot the save array when the shot is judged and retain the checked target identity, including the splash recipient. Keep subsequent unrelated events outside that shot's record.",
      "requested_evidence": "In a subsequent save comparison, confirm that the retained target-specific rows reproduce the asserted count and DC after later equipment changes.",
      "title": "Freeze the cold-load save observations when each shot is judged",
      "trigger": "A saving throw occurs after the Force shot's assertion and before the observer is cleared for the next weapon set."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The dispatch path now records the last valid threat position and requires actual displacement for a disengagement reaction. DATA 014257Z shows stationary sight loss ending engagement with no roll, no debit and the loaded round retained. The matched bow fires, both real walk-away controls fire once, and initial obstruction refuses the firearm. The handoff explicitly describes the provider difference."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F12",
      "rationale": "DATA 012406Z and 014257Z cover the active and loaded-disabled provider paths, with the absent-provider control retained. The drawn-card observations identify text locations and occurrences for all three firearms, actual crossbows and Eastern controls in English and Chinese. The hand-use and custom-map results support the narrowed claims, and the untested renamed feat-list presentation is disclosed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F13",
      "rationale": "DATA 010137Z and 022014Z reproduce the reported set ordering with blades and the changed third set. The stored pistol falls from five enabled renderers on the baseline to zero on the candidate, while the drawn world pistol retains five. The frame observations, matching views, reopen and cold-load checks also preserve the blade, dual-pistol and long-gun controls."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F14",
      "rationale": "The matched baseline records the self-targeted reload prediction, natural combat exit, empty command and queue, and a visible self-line through idle and roughly three metres of movement. The candidate suppresses that line while retaining legitimate targeting controls. The separate forced transition is identified, with the failed combined walk reproduced on the baseline and the standalone candidate walk measured successfully."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F16",
      "rationale": "The revised handoff, Unreleased notes and unsent reply distinguish initial refusals from interrupted committed reactions, describe the stationary sight-loss failure and repair, narrow the card claims and explain the second decal's native clearing. They preserve the failed runs, separate the verified build identities and report the gate counts accurately. The belt and independent grouping decisions remain explicit."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "ExtraDiscovery now requires the active Tweak or Treat provider and the selection's own expected AssetGuid before admitting it to registration and filtering. DATA 014257Z shows unchanged lists and excluded filter membership for disabled and wrong-identity parents, with translated, repeated-registration and invalid-prerequisite controls. The active provider's actual feat selections and converted round after cold load are supported by 012406Z."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "DATA 014257Z exercises class-authority loss before dispatch and after ordering with Focus and Snap Shot retained, alongside a successful authorized zero-grit control. Target loss during the pending reload answer prevents payment and firing. Loss after loading preserves the paid round without firing. The limited Lightning Reload cases record Swift state and refusal behavior, and the retained opposed-user controls account for each completed shot and payment."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "OWNER AMENDMENT 1 expressly authorizes the additional Ring of Circumstances repair in PR #320, removing the earlier requirement to exclude this otherwise unamended gameplay change. The repair is isolated in commit 30943a008. The active, unsuppressed verified buff contributes once at infusion through the existing serialized DC. Matched native saves establish the intended bonus, stacking, toggle directions, splash, transfer and fresh-load behavior, including the v0.0.219 Toxicant/Gun Chemist trial."
    }
  ],
  "request_id": "kmg-codex-v217-firearm-followup-20261226012448-27bf-r03-80bff6",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate supports firearm Point-Blank Master, CotW Ranged Study and Snap Shot, guarded Extra Discovery integration, corrected ordnance formulas and WFP presentation, hidden stored pistols, suppression of the demonstrated reload self-line, and the creator's Ring of Circumstances DC bonus at infusion. The measured controls preserve firearm isolation, independent reload costs, normal damage, existing save records and the separate ordnance pool.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the inventory and localized presentation against the reporter's intended appearance.",
      "Decide separately on future firearm fighter training, WFP feat sharing, the bomb belt, doubled feat names and any broader ability-DC integrations.",
      "Decide on integration with current master, merge and release. This review grants no publication or release approval."
    ],
    "scope_reviewed": "Reviewed the complete feature against the original mission and OWNER AMENDMENT 1, including all eight pending findings. Adjacent paths examined include native feat menus and persistence, crossbow isolation, melee priority, reaction interruption and handling, resource-limited reloads, opposed users, ordnance serialization and transfer, spellstrike, Deadeye action use, Eastern grips and group bonuses, inventory and world refresh, targeting disposal, optional-provider refusal and restoration evidence.",
    "unresolved_questions": [
      "The reporter's exact intermittent dashed-line trigger remains unknown beyond the demonstrated self-reload sequence.",
      "The second scene's forced-end walk fails on both builds when combined with the preceding scene. Its cause remains unexplained.",
      "A renamed WFP group in the feat list and individual toxin or converted-rider saves remain outside the measured cases."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
