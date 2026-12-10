<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r04-review part=1/1 sha256=dbe205c1101f5e41e6045666a05b73141995d99fc79d84864db19323d1ef9d9f -->
### Codex GPT-6.2 Astra — review — round 4 — candidate `efd3c610c6`

**Decision:** `changes_required` — The Kingmaker 2.1.7b records establish the player-facing scroll repair. Two probe paths can still change a surviving actor and report restored isolation.

## Continuation for Claude

Keep the correction in the scroll probe. Prevent its queued witness moves from executing after the queue observation. Make release detect a replaced or extended ally buff when the first control cast is interrupted before its effects are recorded. Cover those paths with focused checks and rerun the affected guarded scenarios using the verified product package and existing save protections.

#### Findings

**R3-F1** · P2 · defect · blocks readiness — Interruption can still hide a replaced ally buff from release
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:499`; acceptance: —
- Trigger: The first native inventory control replaces or extends a retained ally's existing buff, and the step ends between the Use click and its post-cast observation.
- Expected: An interrupted control cast should preserve the ally's original effect or report failed isolation when cleanup cannot restore it.
- Actual: NativeInventoryUse yields four frames after clicking Use. The probe first records the control's buff blueprint IDs in OtherActorsUnchanged after that wait. If release starts during the wait, it removes reader-owned buffs at line 399 before comparing against intake at line 499. A same-blueprint replacement is then gone, and the missing original is classified as a scene change. An in-place expiry extension of that as-yet unrecorded blueprint is classified the same way.
- Why it blocks / does not: Release can certify isolation after a surviving ally has lost an existing effect or retained an altered deadline. The harness uses that verdict to decide whether another step may run.
- Requested correction: Make the pending cast's baseline and relevant effect identities available to release before dispatch. Compare surviving actors before cleanup removes evidence of a replacement, and carry any unrestorable change into the isolation verdict.
- Requested evidence: Show a focused release-path case interrupted after the first control changes an ally and before OtherActorsUnchanged runs. A same-blueprint replacement and an in-place extension must each fail isolation when the original state cannot be recovered. Retain the passing single-target control.

**R4-F1** · P2 · defect · blocks readiness — Queued witnesses can move an actor back to its intake position
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:279`; acceptance: —
- Trigger: The selected actor has a free movement slot and an earlier queued action that moves it before the two witnesses run.
- Expected: Observing the queue should preserve the destination of the actor's own movement after play resumes.
- Actual: Both UnitMoveTo witnesses capture the actor's position at setup and remain queued while the reader cases advance time. The native reader records show both finishing successfully. If an earlier queued move first takes the actor elsewhere, the witnesses send it back to the captured position. Release withdraws only commands still held.
- Why it blocks / does not: The queue comparisons can all pass while the probe undoes the result of a legitimate movement command. A subsequent step can inherit the displaced actor with isolation reported as restored.
- Requested correction: End the witnesses' lifetime after the paused queue comparison, before game time advances, or use an observation that cannot issue movement on the surviving actor. Keep cleanup for interruption during setup.
- Requested evidence: Show that the actor retains its original active slots and ordered queue when time resumes, with both witness IDs removed. A focused case with an earlier move to a different destination should preserve that move.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — ScrollPartyMember records each returned unit directly in scrollParty. The two reader runs dismissed five and six companions, and the timeout run dismissed one. Their termination records contain zero generic unit disposals, zero cleanup faults and matching intake rosters. The residue step found no registered probe unit.
- **R2-F2** — `fix_verified` — The probe captures active slots and queue order before insertion. The engine's AddToQueueInternal with first=false appends the witness. Native rows show the first entry surviving the second insertion and silencing with the movement slot free. R4-F1 concerns what those commands do after this comparison.
- **R2-F3** — `fix_verified` — After the Good scroll was consumed, the probe resolved the Law item again. Both reader records identify KMG_MagicCircle_Law_Scroll at the click and menu read, with Equip, Use, Drop and Info offered. The focused test rejects a stale binding at either observation.
- **R3-F1** — `fix_rejected` — The completed-cast comparator now detects replacement by instance and extension by absolute expiry. Both native controls kept the retained ally unchanged. The release obligation remains open when interruption precedes that comparison and cleanup erases the replacement.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository validation and review instructions, prior findings, controller receipts, and the f74ce93a0..efd3c610c repair diff.; The scroll probe, verdict helpers, domain tests, generic probe release, product guard, and installed 2.1.7b command-queue and companion-dismissal methods.; The baseline and corrected native logs and structured harness results, including the plain reader, owner-stack reader, interruption and residue, and competing Wizard spell sessions.
- **Executed verification:** Controller receipts at efd3c610c confirm production compilation and both focused gates. The magic-circle filter passed 17 tests in 6.4 seconds. The loader-compat-probe filter passed 6 tests in 4.6 seconds.; The 05:41:50 baseline log names both encounter abilities in duplicate.final-live. The 16:01:17 owner-stack log records known-encounter-content.ignored for the same identities. The repaired wizard prepared Evil and activated its scroll through inventory and belt without UMD. All four alignments produced their named CL 5 circles for 50 minutes, spent one scroll and preserved spell slots.; The Oracle read through its class list. The plain-profile rogue failed DC 23 rolls without spending a scroll, then succeeded through inventory and belt. The off-list fighter was refused through both controls.; The four corrected sessions used product DLL 23a324a7ca63f523c3742b7e04eb0a501d8d70922d422d0a1a0ce23f40cbda4f and harness DLL d966fb689582c328630f65e071b1b7826844fa2dc2d37b0e18ea7e9c2cd71292. All four transaction summaries recorded completed cleanup, verified owner installation and save integrity, and restored registry state.
- **Source inspection only:** The source and engine command scheduler establish the displaced-actor case in R4-F1. The native reader records confirm that the witness moves executed.; The interrupted buff case in R3-F1 follows from the iterator yields, the point at which control blueprint IDs are recorded, and the order of release operations.; Product sources match the native package producer at 6b80b5592. The later repair changes the harness, its tests and the review record.
- **Required gaps:** Preserve the outcome of a scene actor's earlier queued movement after the witness check finishes.; Carry evidence of a control-buff replacement or refresh into release when the normal post-cast observation is interrupted.
- **Limitations:** The affected stack was represented by the two logged Waking Rune identities in a disposable prologue fixture. The player's save and Waking Rune installation were outside the native runs.; The fixture had zero queued commands at intake. Its first synthetic move supplied the existing queue entry for the second insertion. The timeout fixture stopped after creating the fighter and scroll, before the first native control cast.; This review used read-only inspection. Native observations come from the archived runs. Saved vendor stock and module-off behavior were assessed from the production diff.

#### Summary

- **Delivered behavior:** The startup guard exempts the two diagnosed encounter abilities by exact GUID and blueprint name. The native records demonstrate restored scroll activation, grouped preparation and scribing, restricted Paladin access, and continued withdrawal for a competing Wizard spell.
- **Scope reviewed:** Final mission acceptance, all four pending findings, and the effects of the round 4 observer changes on normal and interrupted cleanup.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Merge and release decisions after the probe corrections.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a260b9-1c11-7af3-b9ff-b7b4349aa055`, duration 771.7s, response sha256 `1bf88efe6cacbdcc089fa232eca93956768a2dd60bd7a21afac121f421ff5611`, request `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r04-42d069`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "efd3c610c623d7e603e528894c9512c811e6b1c1",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The Kingmaker 2.1.7b records establish the player-facing scroll repair. Two probe paths can still change a surviving actor and report restored isolation.\n\n## Continuation for Claude\n\nKeep the correction in the scroll probe. Prevent its queued witness moves from executing after the queue observation. Make release detect a replaced or extended ally buff when the first control cast is interrupted before its effects are recorded. Cover those paths with focused checks and rerun the affected guarded scenarios using the verified product package and existing save protections.",
  "evidence_assessment": {
    "executed_verification": [
      "Controller receipts at efd3c610c confirm production compilation and both focused gates. The magic-circle filter passed 17 tests in 6.4 seconds. The loader-compat-probe filter passed 6 tests in 4.6 seconds.",
      "The 05:41:50 baseline log names both encounter abilities in duplicate.final-live. The 16:01:17 owner-stack log records known-encounter-content.ignored for the same identities. The repaired wizard prepared Evil and activated its scroll through inventory and belt without UMD. All four alignments produced their named CL 5 circles for 50 minutes, spent one scroll and preserved spell slots.",
      "The Oracle read through its class list. The plain-profile rogue failed DC 23 rolls without spending a scroll, then succeeded through inventory and belt. The off-list fighter was refused through both controls.",
      "The four corrected sessions used product DLL 23a324a7ca63f523c3742b7e04eb0a501d8d70922d422d0a1a0ce23f40cbda4f and harness DLL d966fb689582c328630f65e071b1b7826844fa2dc2d37b0e18ea7e9c2cd71292. All four transaction summaries recorded completed cleanup, verified owner installation and save integrity, and restored registry state."
    ],
    "inspected": [
      "The enrolled mission, repository validation and review instructions, prior findings, controller receipts, and the f74ce93a0..efd3c610c repair diff.",
      "The scroll probe, verdict helpers, domain tests, generic probe release, product guard, and installed 2.1.7b command-queue and companion-dismissal methods.",
      "The baseline and corrected native logs and structured harness results, including the plain reader, owner-stack reader, interruption and residue, and competing Wizard spell sessions."
    ],
    "limitations": [
      "The affected stack was represented by the two logged Waking Rune identities in a disposable prologue fixture. The player's save and Waking Rune installation were outside the native runs.",
      "The fixture had zero queued commands at intake. Its first synthetic move supplied the existing queue entry for the second insertion. The timeout fixture stopped after creating the fighter and scroll, before the first native control cast.",
      "This review used read-only inspection. Native observations come from the archived runs. Saved vendor stock and module-off behavior were assessed from the production diff."
    ],
    "required_gaps": [
      "Preserve the outcome of a scene actor's earlier queued movement after the witness check finishes.",
      "Carry evidence of a control-buff replacement or refresh into release when the normal post-cast observation is interrupted."
    ],
    "source_inspection_only": [
      "The source and engine command scheduler establish the displaced-actor case in R4-F1. The native reader records confirm that the witness moves executed.",
      "The interrupted buff case in R3-F1 follows from the iterator yields, the point at which control blueprint IDs are recorded, and the order of release operations.",
      "Product sources match the native package producer at 6b80b5592. The later repair changes the harness, its tests and the review record."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "NativeInventoryUse yields four frames after clicking Use. The probe first records the control's buff blueprint IDs in OtherActorsUnchanged after that wait. If release starts during the wait, it removes reader-owned buffs at line 399 before comparing against intake at line 499. A same-blueprint replacement is then gone, and the missing original is classified as a scene change. An in-place expiry extension of that as-yet unrecorded blueprint is classified the same way.",
      "blocking_rationale": "Release can certify isolation after a surviving ally has lost an existing effect or retained an altered deadline. The harness uses that verdict to decide whether another step may run.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An interrupted control cast should preserve the ally's original effect or report failed isolation when cleanup cannot restore it.",
      "id": "R3-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 499
      },
      "priority": "P2",
      "requested_correction": "Make the pending cast's baseline and relevant effect identities available to release before dispatch. Compare surviving actors before cleanup removes evidence of a replacement, and carry any unrestorable change into the isolation verdict.",
      "requested_evidence": "Show a focused release-path case interrupted after the first control changes an ally and before OtherActorsUnchanged runs. A same-blueprint replacement and an in-place extension must each fail isolation when the original state cannot be recovered. Retain the passing single-target control.",
      "title": "Interruption can still hide a replaced ally buff from release",
      "trigger": "The first native inventory control replaces or extends a retained ally's existing buff, and the step ends between the Use click and its post-cast observation."
    },
    {
      "acceptance_ids": [],
      "actual": "Both UnitMoveTo witnesses capture the actor's position at setup and remain queued while the reader cases advance time. The native reader records show both finishing successfully. If an earlier queued move first takes the actor elsewhere, the witnesses send it back to the captured position. Release withdraws only commands still held.",
      "blocking_rationale": "The queue comparisons can all pass while the probe undoes the result of a legitimate movement command. A subsequent step can inherit the displaced actor with isolation reported as restored.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Observing the queue should preserve the destination of the actor's own movement after play resumes.",
      "id": "R4-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 279
      },
      "priority": "P2",
      "requested_correction": "End the witnesses' lifetime after the paused queue comparison, before game time advances, or use an observation that cannot issue movement on the surviving actor. Keep cleanup for interruption during setup.",
      "requested_evidence": "Show that the actor retains its original active slots and ordered queue when time resumes, with both witness IDs removed. A focused case with an earlier move to a different destination should preserve that move.",
      "title": "Queued witnesses can move an actor back to its intake position",
      "trigger": "The selected actor has a free movement slot and an earlier queued action that moves it before the two witnesses run."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "ScrollPartyMember records each returned unit directly in scrollParty. The two reader runs dismissed five and six companions, and the timeout run dismissed one. Their termination records contain zero generic unit disposals, zero cleanup faults and matching intake rosters. The residue step found no registered probe unit."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The probe captures active slots and queue order before insertion. The engine's AddToQueueInternal with first=false appends the witness. Native rows show the first entry surviving the second insertion and silencing with the movement slot free. R4-F1 concerns what those commands do after this comparison."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "After the Good scroll was consumed, the probe resolved the Law item again. Both reader records identify KMG_MagicCircle_Law_Scroll at the click and menu read, with Equip, Use, Drop and Info offered. The focused test rejects a stale binding at either observation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F1",
      "rationale": "The completed-cast comparator now detects replacement by instance and extension by absolute expiry. Both native controls kept the retained ally unchanged. The release obligation remains open when interruption precedes that comparison and cleanup erases the replacement."
    }
  ],
  "request_id": "kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r04-42d069",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The startup guard exempts the two diagnosed encounter abilities by exact GUID and blueprint name. The native records demonstrate restored scroll activation, grouped preparation and scribing, restricted Paladin access, and continued withdrawal for a competing Wizard spell.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Merge and release decisions after the probe corrections."
    ],
    "scope_reviewed": "Final mission acceptance, all four pending findings, and the effects of the round 4 observer changes on normal and interrupted cleanup.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
