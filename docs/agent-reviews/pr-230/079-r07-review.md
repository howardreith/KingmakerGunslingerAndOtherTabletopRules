<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r07-review part=1/1 sha256=b7201e4dda95aeb8e754e3b058d8a7c5539ce33cd808a25bf06904d1ec335d31 -->
### Codex GPT-6.2 Astra — review — round 7 — candidate `b8fc5f9258`

**Decision:** `changes_required` — The evidence verifies the six amended classifications, the displayed tooltip fields, and the absence of an extra initial save on cold load. Two issues block the handoff. An interrupted reload can leave its Rulebook observer active while the harness reports restored isolation, and the current art and classification records contradict the final acceptance index.

### Continuation for Codex

Account for the pre-load observer in the reload step’s cleanup verdict before the harness decides whether another step may start. Exercise a timeout and a disposal failure at that boundary. Reconcile the icon catalog and classification summary with the retained captures, the 29/110 fixture counts, and the owner’s policy for the seven regular cyclopes. Preserve the historical receipts and their producing commits. Reuse the accepted gameplay and UI observations, run the affected guarded cold-load scenario if its observer changes, and obtain the required focused gate on the submitted commit. Keep PR #230 draft.

#### Findings

**R7-F1** · P2 · defect · blocks readiness — A failed reload can leave the pre-load observer active after the step reports restored isolation
- Location: `tools/LoaderCompatHarness/HarnessRunner.cs:570`; acceptance: TU-25, TU-36
- Trigger: The final-reload step times out while polling, or the pre-load Rulebook subscription throws during disposal.
- Expected: Before grading the reload step or continuing, the harness releases its pre-load observer or records the cleanup failure and prevents reuse.
- Actual: HarnessRunner releases the pre-load observer after probes.Poll returns a completed outcome. A timeout skips that release. If disposal throws, the ordinary probe outcome has already been recorded. EndStepProbes returns only probes.IsolationRestored, so the step can report restored isolation while the runner still holds the global subscription. A step with continueOnFailure can then advance. Finish attempts release at launch end.
- Why it blocks / does not: The step’s isolation result controls process reuse. A later step can run with an observer left over from the failed reload. The retained successful cold load and its outer transaction restoration remain valid.
- Requested correction: Include the pre-load subscription in teardown on every exit from final-reload. Carry any disposal error and retained handle into the isolation verdict used for continuation. Keep launch-level cleanup for failures before the reload step begins.
- Requested evidence: Exercise a timed-out reload and a controlled disposal failure through the step boundary. Show that a successful unsubscribe clears the handle and an unsuccessful one records failed isolation and refuses the next step even with continueOnFailure enabled.

**R5-F8** · P2 · required_gap · blocks readiness — The current art and classification records still contradict the acceptance index
- Location: `assets-source/original-icons/icon-catalog.json:4652`; acceptance: TU-04, TU-35, TU-36
- Trigger: The owner follows the final index to the canonical icon catalog or the reviewed classification fixture.
- Expected: The canonical catalog and current implementation record distinguish completed native observations, current policy expectations, historical counts, and pending owner visual judgment.
- Actual: Both Turn icon concepts, their consumer entries and the catalog’s turnUndeadStatus still say native qualification is pending. TU-35 and the capture records document the completed rendering checks. The implementation record at line 142 still describes the linked fixture as having 35 mindless entries. The seven retained cyclops fixture rows also cite “Bestiary Int -” where the census correctly identifies an owner-retained game adaptation.
- Why it blocks / does not: The owner encounters conflicting answers about which art was verified and what evidence governs the current classifications. Accurate qualification and provenance are required parts of the final handoff.
- Requested correction: Update the Turn-specific catalog statuses to identify the observed surfaces in 062054Z and 061302Z. Keep owner visual approval pending. Give the linked fixture its current 29 mindless and 110 intelligent counts, and describe the seven retained cyclopes consistently with the census. Keep historical observations under their original producers.
- Requested evidence: A read-only comparison of the catalog, fixture, census and TU-04/TU-35/TU-36 handoff entries should yield one consistent account. The existing capture references and native receipts suffice.

**R7-F2** · P3 · optional_polish · non-blocking — The settings panel labels the configured choice as an actual feat offer
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleUi.cs:101`; acceptance: TU-30
- Trigger: A player opens the module settings while Turn Undead publication is pending or after publication fails.
- Expected: The settings panel distinguishes the configured startup choice from whether the feat is currently offered.
- Actual: The label uses _state.ActiveTurnUndead. An enabled configuration can therefore display “offered this process: True” beside a pending or failed publication status.
- Why it blocks / does not: This affects the diagnostic label. The module separately records publication status, and the observed enable, disable and saved-owner behavior is supported.
- Requested correction: Label the value as the startup setting, or use TurnUndeadModule.FeatPublished for the actual offer.
- Requested evidence: A focused label check with the setting enabled and publication absent is sufficient.

#### Prior finding assessments

- **R5-F3** — `fix_verified` — The retained full-tooltip inspection identifies the vanilla direct action and CotW child by capture hash. Both show “Will negates” and the source formula, with no resolved numeric DC displayed. Each bound native cast rolled at DC 15. The record separately identifies the internal preview of 16.
- **R5-F6** — `fix_verified` — OWNER AMENDMENT 1 settles exactly the six named martial identities. All six resolve through explicit intelligent exceptions, including the two outside the ordinary family. In 124325Z, two Fighters and two greater Barbarians failed fresh initial saves, then recovered on owned DC 15 saves and lost the effect. Two ordinary skeletons retained it without a repeat save. The pool went from 7 to 6 and stayed at 6.
- **R5-F8** — `fix_rejected` — The 36-row index now uses matrix statuses, the exact-candidate gate is traceable, and 040627Z retains its failed verdict and original producer. The canonical art entries still report native verification pending, and the current classification summary still gives the linked fixture’s superseded count.
- **R6-F1** — `fix_verified` — In 071252Z the subscription was armed before LoadZipSave and MainMenu.LoadGame. It recorded zero saves at load completion, zero new initial saves for the two saved identities, and one owned DC 12 intelligent recovery at game time 43241.31 against a scheduled 43241.28. The mindless target made none. The observer released on this run. R7-F1 concerns teardown on a failed step.
- **R6-F2** — `deferral_accepted` — The retained stack locates Hover(false) during native submenu population but identifies no affected row. Menu activation, drag/drop and cold-pin execution succeeded. OWNER AMENDMENT 1 explicitly permits the diagnostic to remain nonblocking on this evidence.

#### Evidence assessment

- **Inspected:** The fixed feature diff, effective mission and owner amendment, TU-01 through TU-36, prior findings ledger, repository validation policy, developer report, and controller gate evidence.; Production source binding, feat publication, CotW variants and modifiers, target selection, classification precedence, saved flight state, icon assignments, module settings, and package intake.; Native contract extracts and run records, census reconciliation, both new guarded recipes, observer ownership and step continuation, art catalog, and implementation record.
- **Executed verification:** The controller receipt and matching log confirm production compilation and 25 of 25 selected turn-undead tests passing on b8fc5f9258deb97d8dd6913ac15bc4b6f7ee7b6d in 22.9 seconds.; A read-only comparison found 139 distinct fixture identities and exactly the six authorized classification changes. The resulting counts are 29 mindless and 110 intelligent. Both supplied art masters match their production source copies, and the 64×64 and 128×128 RGBA runtime PNGs match the canonical exports.; Guarded run 124325Z used material producer 2b27d694d, package SHA-256 3049aca8fdc5d83f6b3c2209fa23fdc06a0670995455707655296f0a144d757e, and DLL SHA-256 a627742527b79f9240a6e83b97a18ad54846031b82e744e5ee3b6db6646a74f4. Only evidence files changed between that producer and the submitted commit. The receipt records restoration and unchanged protected saves and installation.; The retained source and encounter records cover the four native channel sources, both paladin payment routes, allied and hostile undead, Selective Channel, the range boundary, resistance and bypass, real-time expiry, and turn-based flight. In 062054Z the affected target moved from 2.06 m to 19.27 m on its own turn.; The vanilla and CotW presentation records bind the rendered feat, direct action, submenu child and pinned action to their sprites, native casts and capture hashes. The 071252Z cold-load record binds both saved targets to the pre-deserialization trace and its first scheduled recovery.
- **Source inspection only:** The interrupted reload and throwing-disposal paths were traced through HarnessRunner, ProbeSlot and ReleaseHandle. The successful 071252Z run exercised normal release.; The settings-panel discrepancy follows from the configured module flag and the separate feat publication result.
- **Required gaps:** R7-F1 requires a reliable cleanup verdict when the reload step times out or its pre-load observer cannot unsubscribe.; R5-F8 requires consistent current classification and art qualification records.
- **Limitations:** This review used the detached read-only snapshot. Native execution and restoration are established from the retained records under their original producers. The full screenshots and raw engine logs remain in the lab.; The controller owns remote status checks, publication of this review, and finalization.

#### Summary

- **Delivered behavior:** Turn Undead spends the selected positive-channel resource and applies native flight on a failed Will save. The observations support source-specific costs and DCs, intelligent-only recovery, mindless expiry, protections, persistence, and the distinct feat and execution artwork in vanilla and CotW.
- **Scope reviewed:** Final Turn Undead checkpoint for the four supported native channel sources, CotW integration, both supplied icons, the amended classification inventory, and the TU-01 through TU-36 evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** The retained CotW hover stack does not identify the recycled row. Its attribution remains optional under OWNER AMENDMENT 1.
- **Remaining owner review:** Judge the artwork in the retained game captures. The vanilla 062054Z session contains 03-native-feat-rows/harness/turn-undead-feat.png. The CotW 061302Z session contains 02-native-palette-and-pin/harness/turn-undead-palette.png. The full session names and capture hashes are in docs/evidence/turn-undead/final-review-controls.json.; Decide the disposition of draft PR #230 after the required corrections and controller finalization.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `e4e7f8a2ea2ac5cab42f8df48d221b3406f6228682f28a8d68a28fa96c2051b7`.

Codex CLI `0.172.0`, thread `01a22c7f-df99-7390-af1e-73f0d5a34760`, duration 1068.1s, response sha256 `ac9c063c89b8caa726f1289d63958d4db698c1df2446facd894aa4d70ff6097d`, request `kmg-codex-turn-undead-20261129123832-cc13-r07-a8e9f4`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "b8fc5f9258deb97d8dd6913ac15bc4b6f7ee7b6d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The evidence verifies the six amended classifications, the displayed tooltip fields, and the absence of an extra initial save on cold load. Two issues block the handoff. An interrupted reload can leave its Rulebook observer active while the harness reports restored isolation, and the current art and classification records contradict the final acceptance index.\n\n### Continuation for Codex\n\nAccount for the pre-load observer in the reload step\u2019s cleanup verdict before the harness decides whether another step may start. Exercise a timeout and a disposal failure at that boundary. Reconcile the icon catalog and classification summary with the retained captures, the 29/110 fixture counts, and the owner\u2019s policy for the seven regular cyclopes. Preserve the historical receipts and their producing commits. Reuse the accepted gameplay and UI observations, run the affected guarded cold-load scenario if its observer changes, and obtain the required focused gate on the submitted commit. Keep PR #230 draft.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log confirm production compilation and 25 of 25 selected turn-undead tests passing on b8fc5f9258deb97d8dd6913ac15bc4b6f7ee7b6d in 22.9 seconds.",
      "A read-only comparison found 139 distinct fixture identities and exactly the six authorized classification changes. The resulting counts are 29 mindless and 110 intelligent. Both supplied art masters match their production source copies, and the 64\u00d764 and 128\u00d7128 RGBA runtime PNGs match the canonical exports.",
      "Guarded run 124325Z used material producer 2b27d694d, package SHA-256 3049aca8fdc5d83f6b3c2209fa23fdc06a0670995455707655296f0a144d757e, and DLL SHA-256 a627742527b79f9240a6e83b97a18ad54846031b82e744e5ee3b6db6646a74f4. Only evidence files changed between that producer and the submitted commit. The receipt records restoration and unchanged protected saves and installation.",
      "The retained source and encounter records cover the four native channel sources, both paladin payment routes, allied and hostile undead, Selective Channel, the range boundary, resistance and bypass, real-time expiry, and turn-based flight. In 062054Z the affected target moved from 2.06 m to 19.27 m on its own turn.",
      "The vanilla and CotW presentation records bind the rendered feat, direct action, submenu child and pinned action to their sprites, native casts and capture hashes. The 071252Z cold-load record binds both saved targets to the pre-deserialization trace and its first scheduled recovery."
    ],
    "inspected": [
      "The fixed feature diff, effective mission and owner amendment, TU-01 through TU-36, prior findings ledger, repository validation policy, developer report, and controller gate evidence.",
      "Production source binding, feat publication, CotW variants and modifiers, target selection, classification precedence, saved flight state, icon assignments, module settings, and package intake.",
      "Native contract extracts and run records, census reconciliation, both new guarded recipes, observer ownership and step continuation, art catalog, and implementation record."
    ],
    "limitations": [
      "This review used the detached read-only snapshot. Native execution and restoration are established from the retained records under their original producers. The full screenshots and raw engine logs remain in the lab.",
      "The controller owns remote status checks, publication of this review, and finalization."
    ],
    "required_gaps": [
      "R7-F1 requires a reliable cleanup verdict when the reload step times out or its pre-load observer cannot unsubscribe.",
      "R5-F8 requires consistent current classification and art qualification records."
    ],
    "source_inspection_only": [
      "The interrupted reload and throwing-disposal paths were traced through HarnessRunner, ProbeSlot and ReleaseHandle. The successful 071252Z run exercised normal release.",
      "The settings-panel discrepancy follows from the configured module flag and the separate feat publication result."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-25",
        "TU-36"
      ],
      "actual": "HarnessRunner releases the pre-load observer after probes.Poll returns a completed outcome. A timeout skips that release. If disposal throws, the ordinary probe outcome has already been recorded. EndStepProbes returns only probes.IsolationRestored, so the step can report restored isolation while the runner still holds the global subscription. A step with continueOnFailure can then advance. Finish attempts release at launch end.",
      "blocking_rationale": "The step\u2019s isolation result controls process reuse. A later step can run with an observer left over from the failed reload. The retained successful cold load and its outer transaction restoration remain valid.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Before grading the reload step or continuing, the harness releases its pre-load observer or records the cleanup failure and prevents reuse.",
      "id": "R7-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/HarnessRunner.cs",
        "line": 570
      },
      "priority": "P2",
      "requested_correction": "Include the pre-load subscription in teardown on every exit from final-reload. Carry any disposal error and retained handle into the isolation verdict used for continuation. Keep launch-level cleanup for failures before the reload step begins.",
      "requested_evidence": "Exercise a timed-out reload and a controlled disposal failure through the step boundary. Show that a successful unsubscribe clears the handle and an unsuccessful one records failed isolation and refuses the next step even with continueOnFailure enabled.",
      "title": "A failed reload can leave the pre-load observer active after the step reports restored isolation",
      "trigger": "The final-reload step times out while polling, or the pre-load Rulebook subscription throws during disposal."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-35",
        "TU-36"
      ],
      "actual": "Both Turn icon concepts, their consumer entries and the catalog\u2019s turnUndeadStatus still say native qualification is pending. TU-35 and the capture records document the completed rendering checks. The implementation record at line 142 still describes the linked fixture as having 35 mindless entries. The seven retained cyclops fixture rows also cite \u201cBestiary Int -\u201d where the census correctly identifies an owner-retained game adaptation.",
      "blocking_rationale": "The owner encounters conflicting answers about which art was verified and what evidence governs the current classifications. Accurate qualification and provenance are required parts of the final handoff.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The canonical catalog and current implementation record distinguish completed native observations, current policy expectations, historical counts, and pending owner visual judgment.",
      "id": "R5-F8",
      "location": {
        "file": "assets-source/original-icons/icon-catalog.json",
        "line": 4652
      },
      "priority": "P2",
      "requested_correction": "Update the Turn-specific catalog statuses to identify the observed surfaces in 062054Z and 061302Z. Keep owner visual approval pending. Give the linked fixture its current 29 mindless and 110 intelligent counts, and describe the seven retained cyclopes consistently with the census. Keep historical observations under their original producers.",
      "requested_evidence": "A read-only comparison of the catalog, fixture, census and TU-04/TU-35/TU-36 handoff entries should yield one consistent account. The existing capture references and native receipts suffice.",
      "title": "The current art and classification records still contradict the acceptance index",
      "trigger": "The owner follows the final index to the canonical icon catalog or the reviewed classification fixture."
    },
    {
      "acceptance_ids": [
        "TU-30"
      ],
      "actual": "The label uses _state.ActiveTurnUndead. An enabled configuration can therefore display \u201coffered this process: True\u201d beside a pending or failed publication status.",
      "blocking_rationale": "This affects the diagnostic label. The module separately records publication status, and the observed enable, disable and saved-owner behavior is supported.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The settings panel distinguishes the configured startup choice from whether the feat is currently offered.",
      "id": "R7-F2",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleUi.cs",
        "line": 101
      },
      "priority": "P3",
      "requested_correction": "Label the value as the startup setting, or use TurnUndeadModule.FeatPublished for the actual offer.",
      "requested_evidence": "A focused label check with the setting enabled and publication absent is sufficient.",
      "title": "The settings panel labels the configured choice as an actual feat offer",
      "trigger": "A player opens the module settings while Turn Undead publication is pending or after publication fails."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F3",
      "rationale": "The retained full-tooltip inspection identifies the vanilla direct action and CotW child by capture hash. Both show \u201cWill negates\u201d and the source formula, with no resolved numeric DC displayed. Each bound native cast rolled at DC 15. The record separately identifies the internal preview of 16."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F6",
      "rationale": "OWNER AMENDMENT 1 settles exactly the six named martial identities. All six resolve through explicit intelligent exceptions, including the two outside the ordinary family. In 124325Z, two Fighters and two greater Barbarians failed fresh initial saves, then recovered on owned DC 15 saves and lost the effect. Two ordinary skeletons retained it without a repeat save. The pool went from 7 to 6 and stayed at 6."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R5-F8",
      "rationale": "The 36-row index now uses matrix statuses, the exact-candidate gate is traceable, and 040627Z retains its failed verdict and original producer. The canonical art entries still report native verification pending, and the current classification summary still gives the linked fixture\u2019s superseded count."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F1",
      "rationale": "In 071252Z the subscription was armed before LoadZipSave and MainMenu.LoadGame. It recorded zero saves at load completion, zero new initial saves for the two saved identities, and one owned DC 12 intelligent recovery at game time 43241.31 against a scheduled 43241.28. The mindless target made none. The observer released on this run. R7-F1 concerns teardown on a failed step."
    },
    {
      "assessment": "deferral_accepted",
      "finding_id": "R6-F2",
      "rationale": "The retained stack locates Hover(false) during native submenu population but identifies no affected row. Menu activation, drag/drop and cold-pin execution succeeded. OWNER AMENDMENT 1 explicitly permits the diagnostic to remain nonblocking on this evidence."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r07-a8e9f4",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Turn Undead spends the selected positive-channel resource and applies native flight on a failed Will save. The observations support source-specific costs and DCs, intelligent-only recovery, mindless expiry, protections, persistence, and the distinct feat and execution artwork in vanilla and CotW.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the artwork in the retained game captures. The vanilla 062054Z session contains 03-native-feat-rows/harness/turn-undead-feat.png. The CotW 061302Z session contains 02-native-palette-and-pin/harness/turn-undead-palette.png. The full session names and capture hashes are in docs/evidence/turn-undead/final-review-controls.json.",
      "Decide the disposition of draft PR #230 after the required corrections and controller finalization."
    ],
    "scope_reviewed": "Final Turn Undead checkpoint for the four supported native channel sources, CotW integration, both supplied icons, the amended classification inventory, and the TU-01 through TU-36 evidence.",
    "unresolved_questions": [
      "The retained CotW hover stack does not identify the recycled row. Its attribution remains optional under OWNER AMENDMENT 1."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
