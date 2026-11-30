<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r08-review part=1/1 sha256=ec82cee97dacea0a05ac6c768e57f45e535f7c573180e90cde476c2e57e3ea1c -->
### Codex GPT-6.2 Astra — review — round 8 — candidate `831e436b07`

**Decision:** `changes_required` — The focused gate passed, and the native records support the gameplay, persistence and icon observations. Two failure paths still produce incorrect cleanup evidence.

## Continuation for Codex

When a launch ends with final-reload still active, include the cold observer’s disposal result in the recorded probe termination. Also tighten the two negative controls so an unexpected cleanup failure cannot earn a session PASS. Exercise the active-reload abort path and replay the retained control records against the corrected verdict checks. Preserve the accepted gameplay, classification and presentation evidence. Keep verification within the affected guarded cold-load scenario and the required focused gate.

#### Findings

**R7-F1** · P2 · defect · blocks readiness — A launch abort can still record restored isolation for an active reload before observer disposal
- Location: `tools/LoaderCompatHarness/HarnessRunner.cs:1119`; acceptance: TU-25, TU-36
- Trigger: The request-wide deadline expires while final-reload is polling, and disposal of the pre-load Rulebook subscription throws.
- Expected: An active reload’s termination includes both its abort reason and its cold-observer cleanup result before the runner records it.
- Actual: The launch deadline calls Finish directly. Finish abandons the probe and calls RecordProbe(left) before ReleaseTurnColdLoad. If ordinary probe cleanup succeeds and cold disposal throws, the saved reload termination says isolationRestored=true with no cleanup failure. The launch correctly records failed isolation and stops.
- Why it blocks / does not: OWNER AMENDMENT 2 requires the definitive reload result to account for disposal on timeout or exception. A reader of this step’s termination can still conclude that isolation was restored while the subscription remains owned.
- Requested correction: Compose cold-observer disposal with the abandoned final-reload outcome before recording it. Preserve launch-level cleanup for failures during preparation and preserve any failed step verdict across a retry.
- Requested evidence: Exercise a launch abort while final-reload is polling with the existing fail-once disposal control. Show the abort reason, disposal error and failed isolation in the reload termination, alongside the final launch outcome.

**R8-F1** · P2 · defect · blocks readiness — The cold-load session accepts unexpected cleanup failures as expected outcomes
- Location: `scripts/compatibility/loader-compat/sessions/turn-undead-cold-load-coverage.json:57`; acceptance: TU-36
- Trigger: The timed-out observer also fails to unsubscribe, or the disposal-failure control’s launch-end retry fails.
- Expected: The timeout control qualifies only with successful release and observed continuation. The disposal control qualifies only with the expected failures, refused continuation and the recorded successful retry.
- Actual: The timeout recipe requires only the timeout text. The disposal recipe requires three text fragments and the absence of a completed forbidden step. The session reader at Invoke-LoaderCompatSession.ps1 line 306 accepts additional failure text. It does not require the timeout sentinel to run or the launch-end retry to succeed.
- Why it blocks / does not: A guarded session can report PASS when it observes the opposite of a required cleanup outcome. The detailed 150823Z observations themselves remain valid.
- Requested correction: Grade these two controls against their structured termination, ownership, continuation and retry records. Preserve independent failures in the session verdict.
- Requested evidence: Replay the retained 150823Z rows and copies with a missing timeout sentinel, an additional cleanup error or a failed retry. The original controls should qualify and each altered outcome should fail.

#### Prior finding assessments

- **R5-F8** — `fix_verified` — Both concepts, all ten consumer entries and runtimeMapping now distinguish the rendered cleric surfaces from shared binding evidence. The fixture contains 139 unique identities, 29 mindless and 110 intelligent. Its seven retained cyclops reasons agree with the census, implementation summary and TU-04. TU-35 and TU-36 identify the supporting observations and preserve pending owner judgment.
- **R7-F1** — `fix_rejected` — 150823Z verifies all three requested step-boundary controls. The separate Finish path still records an active reload’s termination before disposing its observer when the entire launch times out. The remaining defect concerns the accuracy of that per-step record. The launch itself stops.
- **R7-F2** — `fix_verified` — FeatureModuleUi now labels ActiveTurnUndead as the startup setting and displays TurnUndeadModule.Status separately. Pending or failed publication therefore has its own status beside the configured choice.

#### Evidence assessment

- **Inspected:** Controller inputs, effective mission and both amendments, prior findings, acceptance matrix, feature diff, repository instructions and exact-head gate receipt.; Production blueprint registration, source and classification policies, fleeing state, CotW integration, settings, icon bindings and package intake.; HarnessRunner, probe lifecycle, cold-load recipe, session verdict reader, native observations, capture references and final acceptance index.
- **Executed verification:** The controller receipt for 831e436b075df3ffb1dc0015b452e5f08bd194ec records successful production compilation and 25/25 turn-undead tests in 22.1 seconds. Its SHA-256 matches 354a9f34c8428b9894dacaebfaa09a4bf280eb43a295367c3cf5a02f5df4e808.; Guarded run 150823Z used producer cf23c04009ae9dbb0b977972e6d67670846fccb5. Normal completion and the 0.25-second step timeout both released the observer before the next step began. The combined probe and disposal failure retained ownership, recorded both errors and stopped before the next step. Launch-end retry released the handle and preserved failed isolation.; The same run observed zero new initial saves, one owned intelligent Will save at DC 12 at game time 43241.23 against a scheduled 43241.21, and zero mindless recoveries. Transaction 12843c2a00a349fc8bf97f51e36764cc recorded registry restoration and unchanged owner installation and saves.; Retained native records cover all four source costs and DCs, the optional paladin payment route, allied and hostile targets, flight in both combat modes, expiry, resistance, protection and menu use. Run 124325Z records successful DC 15 recovery for both amended cyclops representatives, no skeleton repeats and a channel pool of 7, then 6, then 6.; A read-only check of the recipe’s matching predicates accepted a timeout record with an added disposal error and no following step. It also accepted the disposal-failure record with an added launch-end retry failure.
- **Source inspection only:** The active-reload launch-abort finding follows from Tick, Finish and RecordProbe. The 150823Z timeout exercised the step deadline.; The settings label uses the startup value independently of publication status. The gate compiled that expression.
- **Required gaps:** An accurate per-reload termination record when a launch aborts during the active probe and cold-observer disposal fails.; A cold-load session verdict that rejects unexpected cleanup failures and missing required continuation evidence.
- **Limitations:** This was a read-only review. Native results come from the retained producer-bound records. The final commit changes evidence and documentation after the 150823Z producer.; The lab screenshot files were outside the snapshot. I checked their recorded hashes, rendered sprite identities and artifact paths. Owner aesthetic approval remains pending.

#### Summary

- **Delivered behavior:** Turn Undead uses the selected positive-channel source, applies native flight after a failed Will save, and preserves intelligent-only recovery through save/load. The supplied 64-pixel feat emblem and 128-pixel action painting match their production exports and intended bindings.
- **Scope reviewed:** Final Turn Undead checkpoint, TU-01 through TU-36, including the three pending findings and OWNER AMENDMENTS 1 and 2.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge the artwork in the recorded game views. [Feat selection](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/03-native-feat-rows/harness/turn-undead-feat.png) · [Vanilla hotbar and tooltip](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/04-native-palette-and-sheet/harness/turn-undead-hotbar-tooltip.png) · [CotW channel submenu](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T061302Z-umm-0.31.1-turn-undead-final-cotw-controls/02-native-palette-and-pin/harness/turn-undead-palette.png); Final acceptance of draft PR #230 follows correction, independent review and controller finalization.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 2, sha256 `e2794ae0a7999a1a655edf8b3b5255f0749a079b03de5624fec7a544ce996823`.

Codex CLI `0.172.0`, thread `01a22d07-07d9-7c83-a76d-4e5b49b301cd`, duration 850.0s, response sha256 `7ba414d931650bd186f3854cd06917c801383b65d4fa0e2ea37f6abfc17727f2`, request `kmg-codex-turn-undead-20261129123832-cc13-r08-f37dfd`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "831e436b075df3ffb1dc0015b452e5f08bd194ec",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the native records support the gameplay, persistence and icon observations. Two failure paths still produce incorrect cleanup evidence.\n\n## Continuation for Codex\n\nWhen a launch ends with final-reload still active, include the cold observer\u2019s disposal result in the recorded probe termination. Also tighten the two negative controls so an unexpected cleanup failure cannot earn a session PASS. Exercise the active-reload abort path and replay the retained control records against the corrected verdict checks. Preserve the accepted gameplay, classification and presentation evidence. Keep verification within the affected guarded cold-load scenario and the required focused gate.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for 831e436b075df3ffb1dc0015b452e5f08bd194ec records successful production compilation and 25/25 turn-undead tests in 22.1 seconds. Its SHA-256 matches 354a9f34c8428b9894dacaebfaa09a4bf280eb43a295367c3cf5a02f5df4e808.",
      "Guarded run 150823Z used producer cf23c04009ae9dbb0b977972e6d67670846fccb5. Normal completion and the 0.25-second step timeout both released the observer before the next step began. The combined probe and disposal failure retained ownership, recorded both errors and stopped before the next step. Launch-end retry released the handle and preserved failed isolation.",
      "The same run observed zero new initial saves, one owned intelligent Will save at DC 12 at game time 43241.23 against a scheduled 43241.21, and zero mindless recoveries. Transaction 12843c2a00a349fc8bf97f51e36764cc recorded registry restoration and unchanged owner installation and saves.",
      "Retained native records cover all four source costs and DCs, the optional paladin payment route, allied and hostile targets, flight in both combat modes, expiry, resistance, protection and menu use. Run 124325Z records successful DC 15 recovery for both amended cyclops representatives, no skeleton repeats and a channel pool of 7, then 6, then 6.",
      "A read-only check of the recipe\u2019s matching predicates accepted a timeout record with an added disposal error and no following step. It also accepted the disposal-failure record with an added launch-end retry failure."
    ],
    "inspected": [
      "Controller inputs, effective mission and both amendments, prior findings, acceptance matrix, feature diff, repository instructions and exact-head gate receipt.",
      "Production blueprint registration, source and classification policies, fleeing state, CotW integration, settings, icon bindings and package intake.",
      "HarnessRunner, probe lifecycle, cold-load recipe, session verdict reader, native observations, capture references and final acceptance index."
    ],
    "limitations": [
      "This was a read-only review. Native results come from the retained producer-bound records. The final commit changes evidence and documentation after the 150823Z producer.",
      "The lab screenshot files were outside the snapshot. I checked their recorded hashes, rendered sprite identities and artifact paths. Owner aesthetic approval remains pending."
    ],
    "required_gaps": [
      "An accurate per-reload termination record when a launch aborts during the active probe and cold-observer disposal fails.",
      "A cold-load session verdict that rejects unexpected cleanup failures and missing required continuation evidence."
    ],
    "source_inspection_only": [
      "The active-reload launch-abort finding follows from Tick, Finish and RecordProbe. The 150823Z timeout exercised the step deadline.",
      "The settings label uses the startup value independently of publication status. The gate compiled that expression."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-25",
        "TU-36"
      ],
      "actual": "The launch deadline calls Finish directly. Finish abandons the probe and calls RecordProbe(left) before ReleaseTurnColdLoad. If ordinary probe cleanup succeeds and cold disposal throws, the saved reload termination says isolationRestored=true with no cleanup failure. The launch correctly records failed isolation and stops.",
      "blocking_rationale": "OWNER AMENDMENT 2 requires the definitive reload result to account for disposal on timeout or exception. A reader of this step\u2019s termination can still conclude that isolation was restored while the subscription remains owned.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An active reload\u2019s termination includes both its abort reason and its cold-observer cleanup result before the runner records it.",
      "id": "R7-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/HarnessRunner.cs",
        "line": 1119
      },
      "priority": "P2",
      "requested_correction": "Compose cold-observer disposal with the abandoned final-reload outcome before recording it. Preserve launch-level cleanup for failures during preparation and preserve any failed step verdict across a retry.",
      "requested_evidence": "Exercise a launch abort while final-reload is polling with the existing fail-once disposal control. Show the abort reason, disposal error and failed isolation in the reload termination, alongside the final launch outcome.",
      "title": "A launch abort can still record restored isolation for an active reload before observer disposal",
      "trigger": "The request-wide deadline expires while final-reload is polling, and disposal of the pre-load Rulebook subscription throws."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The timeout recipe requires only the timeout text. The disposal recipe requires three text fragments and the absence of a completed forbidden step. The session reader at Invoke-LoaderCompatSession.ps1 line 306 accepts additional failure text. It does not require the timeout sentinel to run or the launch-end retry to succeed.",
      "blocking_rationale": "A guarded session can report PASS when it observes the opposite of a required cleanup outcome. The detailed 150823Z observations themselves remain valid.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The timeout control qualifies only with successful release and observed continuation. The disposal control qualifies only with the expected failures, refused continuation and the recorded successful retry.",
      "id": "R8-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/sessions/turn-undead-cold-load-coverage.json",
        "line": 57
      },
      "priority": "P2",
      "requested_correction": "Grade these two controls against their structured termination, ownership, continuation and retry records. Preserve independent failures in the session verdict.",
      "requested_evidence": "Replay the retained 150823Z rows and copies with a missing timeout sentinel, an additional cleanup error or a failed retry. The original controls should qualify and each altered outcome should fail.",
      "title": "The cold-load session accepts unexpected cleanup failures as expected outcomes",
      "trigger": "The timed-out observer also fails to unsubscribe, or the disposal-failure control\u2019s launch-end retry fails."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F8",
      "rationale": "Both concepts, all ten consumer entries and runtimeMapping now distinguish the rendered cleric surfaces from shared binding evidence. The fixture contains 139 unique identities, 29 mindless and 110 intelligent. Its seven retained cyclops reasons agree with the census, implementation summary and TU-04. TU-35 and TU-36 identify the supporting observations and preserve pending owner judgment."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R7-F1",
      "rationale": "150823Z verifies all three requested step-boundary controls. The separate Finish path still records an active reload\u2019s termination before disposing its observer when the entire launch times out. The remaining defect concerns the accuracy of that per-step record. The launch itself stops."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F2",
      "rationale": "FeatureModuleUi now labels ActiveTurnUndead as the startup setting and displays TurnUndeadModule.Status separately. Pending or failed publication therefore has its own status beside the configured choice."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r08-f37dfd",
  "round": 8,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Turn Undead uses the selected positive-channel source, applies native flight after a failed Will save, and preserves intelligent-only recovery through save/load. The supplied 64-pixel feat emblem and 128-pixel action painting match their production exports and intended bindings.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the artwork in the recorded game views. [Feat selection](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/03-native-feat-rows/harness/turn-undead-feat.png) \u00b7 [Vanilla hotbar and tooltip](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T062054Z-umm-0.31.1-turn-undead-final-vanilla-controls-and-ui/04-native-palette-and-sheet/harness/turn-undead-hotbar-tooltip.png) \u00b7 [CotW channel submenu](C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261130T061302Z-umm-0.31.1-turn-undead-final-cotw-controls/02-native-palette-and-pin/harness/turn-undead-palette.png)",
      "Final acceptance of draft PR #230 follows correction, independent review and controller finalization."
    ],
    "scope_reviewed": "Final Turn Undead checkpoint, TU-01 through TU-36, including the three pending findings and OWNER AMENDMENTS 1 and 2.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
