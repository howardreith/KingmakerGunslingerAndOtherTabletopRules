<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r06-review part=1/1 sha256=4235ebe4f65b638a0185147b7610a192d3267529f72c898599def1f08572cba8 -->
### Codex GPT-6.2 Astra — review — round 6 — candidate `74b5573b42`

**Decision:** `changes_required` — The native reader results support the production repair, and all three prior findings are fixed. One new harness defect blocks readiness. The interrupted-control fixture reports isolation restored while its late ally remains registered in the area with its view cleared. Two party-selection callbacks then throw.

## Continuation for Claude

Address R6-F1 in the interrupted-control fixture. Keep the late ally present through the buff comparison, give it one teardown path that removes it from the engine state, and verify its absence by identity. Reuse the verified mc-fix3 package for the affected guarded session. The corrected record should show the pending cast, the ally judged before removal, successful party selection after cleanup, and verified transaction restoration. R6-F2 is optional.

#### Findings

**R6-F1** · P2 · defect · blocks readiness — The interrupted-control fixture leaves its late ally registered after disposal
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:990`; acceptance: —
- Trigger: The control cast times out after the newly spawned ally enters the area, and the generic release disposes that ally before the residue step.
- Expected: After the ally has served as a surviving actor for the buff comparison, fixture teardown should remove it from its holding scene and unit registry before declaring isolation restored.
- Actual: SpawnFriendly puts the ally in LoadedAreaState.MainState. Generic release calls unit.Dispose() at DeedLifecycleProbes.cs line 508. In Kingmaker 2.1.7b that clears the view but leaves the holding-state entry. The residue scan at MagicCircleScrollProbe.cs line 662 filters on a custom name starting with 'Scroll ', which misses this unnamed ally. In session 20261210T182218Z, player-log.txt lines 5911 and 5921 record NullReferenceException in SelectionManager.MultiSelect via HandleCompanionRemoved and SelectAll, while the harness reports an empty probe-unit list and isolationRestored=true.
- Why it blocks / does not: The new fixture admits the next step with a disposed actor still registered in the live area. Party selection fails during that handoff. The verified restoration of files after process exit is a separate successful check.
- Requested correction: Give the late ally a single cleanup owner that handles both a queued spawn and an actor already in the scene. Record its engine identity and check that identity after teardown. The existing RemoveWitness helper illustrates the two lifecycle paths.
- Requested evidence: Repeat magic-circle-scroll-interrupted-control. Show the same ally ID present for the pending-cast comparison and absent from the area's AllEntityData and the game unit registry after cleanup. Confirm the companion-removal callbacks complete without the two selection exceptions and retain the restoration receipt.

**R6-F2** · P3 · optional_polish · non-blocking — The pending-control dispatch assertion can use the cast it already records
- Location: `tools/LoaderCompatHarness/MagicCircleScrollProbe.cs:701`; acceptance: —
- Trigger: A Use click reaches its button and the reader gains an unrelated self-sourced buff during the observation window.
- Expected: The dispatch assertion could use the recorded successful cast from the chosen control scroll and one of its expected buffs.
- Actual: holdReachedWithTheControlDispatched checks useClicked and whether the reader gained any self-cast buff. It does not consult the recorded item-sourced cast rule or match the gained buff to the control spell.
- Why it blocks / does not: The submitted native run contains the correct scroll-sourced rule and both expected buffs. Its dispatch is independently verifiable.
- Requested correction: Use the captured source item, reader and expected buff when deriving the pending-control dispatch verdict.
- Requested evidence: A focused verdict case could reject an unrelated self-buff with no matching scroll cast and accept the observations from the existing successful dispatch.

#### Prior finding assessments

- **R3-F1** — `fix_verified` — Release now reads the union of intake and pending-control actors and faults on a missing reading for a survivor. The late-actor test rejects replacement and expiry extension. The native interruption confirms the ally first seen before the click was judged. R6-F1 occurs afterward, during that test actor's disposal.
- **R5-F1** — `fix_verified` — Exact queue and destination comparison now occurs while paused. After resumption the verdict checks only whether a witness was held or started. The focused test accepts the actor's own move becoming active or completing and rejects a queued, active or started witness.
- **R5-F2** — `fix_verified` — The release comparator uses each earlier instance's recorded caster. The focused ownership test accepts removal of a probe-owned recipient, rejects loss or retiming of an ally-owned original, and rejects a leftover probe effect. The native pending-control run observed the fighter's recipient on both surviving actors before cleanup and reported no buff fault.

#### Evidence assessment

- **Inspected:** The enrolled mission, applicable repository instructions, full feature diff, correction since 71c9e2567, prior findings ledger, developer report and gate receipts.; Native session summaries, harness observations and player logs for the affected baseline, repaired reader cases, competing-spell controls and interrupted runs.; The repository-pinned Kingmaker 2.1.7b IL for entity disposal, scene removal, the destruction controller and party selection. Its SHA-256 matches the repository pin.
- **Executed verification:** Both controller gate receipts match the candidate and their log hashes. Production compiled. The magic-circle filter passed 22 tests in 3.1 seconds, and loader-compat-probe passed 6 in 3.8 seconds.; The 05:41:50 UTC baseline run reproduced duplicate.final-live for the two reported identities. The wizard's tooltip refused the Evil scroll, inventory nominated the rogue but reached no cast, and the belt was disabled. The same wizard read the native control scroll through both routes.; The 18:31:55 UTC owner-stack run showed the zero-UMD Wizard 5 learning only the grouped spell, casting prepared Evil, and reading Evil from inventory and belt without a roll. All four named circles reached their intended bearers at CL 5 with 2999.5–3000 seconds remaining, one scroll spent and spell slots intact. The Oracle qualified through its list. The rogue rolled 15 + 11 against DC 23 from inventory and succeeded from the belt after two failures that preserved the scroll. The fighter refusal, Paladin restrictions and grouped scribing checks passed.; The 18:22:18 UTC interruption reached a successful item-sourced control cast. Release read 27 actors and judged 26 survivors, including the late ally. The residue step passed, although the player log records the two exceptions in R6-F1.; All five latest session summaries identify the same mc-fix3 package and harness DLL and confirm completed transactions, registry restoration, and unchanged owner installation and saves.
- **Source inspection only:** Product sources match the mc-fix3 producer commit 6b80b5592, and harness sources match 6b2e484c6. The final commit changes the repair record.; Scroll identifiers, saved vendor stock handling and module-off gating have no production changes in this diff. Saved-stock and module-off behavior were not rerun natively.
- **Required gaps:** R6-F1 requires a corrected interrupted-control run showing that the late ally leaves its holding scene and unit registry and that deferred party selection completes successfully.
- **Limitations:** The reproduction used the two identified Waking Rune blueprint stand-ins in Jamandi's mansion, out of combat. The player's actual save and complete mod installation remain untested.; The probe dispatched Unity control events and read the game's tooltip function. Physical mouse hit-testing and console controls were outside the recorded runs.; An actor's own queued move progressing after resumption, and destructive changes to an ally's buff, were exercised by focused domain tests. The native interruption exercised the untouched-ally case.

#### Summary

- **Delivered behavior:** The startup reconciler recognizes the two Waking Rune encounter abilities by exact GUID and blueprint name. Magic Circle stays published alongside them, allowing normal class-list and UMD activation. Other named competitors still trigger withdrawal.
- **Scope reviewed:** Final checkpoint for the complete scroll-activation mission, including player controls, eligibility, effects, regression coverage and guarded lab restoration.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Merge and release remain owner decisions after the fixture correction is reviewed.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a2616b-c2ab-7a81-b140-a7a4e0f52aa6`, duration 630.9s, response sha256 `fab5c04a5f0d871499dc53347e2dce01983355ff156f623b108d8dc2e263957f`, request `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r06-5b1b2d`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "74b5573b42aea97e731e8c5657a55e74917f7fdf",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native reader results support the production repair, and all three prior findings are fixed. One new harness defect blocks readiness. The interrupted-control fixture reports isolation restored while its late ally remains registered in the area with its view cleared. Two party-selection callbacks then throw.\n\n## Continuation for Claude\n\nAddress R6-F1 in the interrupted-control fixture. Keep the late ally present through the buff comparison, give it one teardown path that removes it from the engine state, and verify its absence by identity. Reuse the verified mc-fix3 package for the affected guarded session. The corrected record should show the pending cast, the ally judged before removal, successful party selection after cleanup, and verified transaction restoration. R6-F2 is optional.",
  "evidence_assessment": {
    "executed_verification": [
      "Both controller gate receipts match the candidate and their log hashes. Production compiled. The magic-circle filter passed 22 tests in 3.1 seconds, and loader-compat-probe passed 6 in 3.8 seconds.",
      "The 05:41:50 UTC baseline run reproduced duplicate.final-live for the two reported identities. The wizard's tooltip refused the Evil scroll, inventory nominated the rogue but reached no cast, and the belt was disabled. The same wizard read the native control scroll through both routes.",
      "The 18:31:55 UTC owner-stack run showed the zero-UMD Wizard 5 learning only the grouped spell, casting prepared Evil, and reading Evil from inventory and belt without a roll. All four named circles reached their intended bearers at CL 5 with 2999.5\u20133000 seconds remaining, one scroll spent and spell slots intact. The Oracle qualified through its list. The rogue rolled 15 + 11 against DC 23 from inventory and succeeded from the belt after two failures that preserved the scroll. The fighter refusal, Paladin restrictions and grouped scribing checks passed.",
      "The 18:22:18 UTC interruption reached a successful item-sourced control cast. Release read 27 actors and judged 26 survivors, including the late ally. The residue step passed, although the player log records the two exceptions in R6-F1.",
      "All five latest session summaries identify the same mc-fix3 package and harness DLL and confirm completed transactions, registry restoration, and unchanged owner installation and saves."
    ],
    "inspected": [
      "The enrolled mission, applicable repository instructions, full feature diff, correction since 71c9e2567, prior findings ledger, developer report and gate receipts.",
      "Native session summaries, harness observations and player logs for the affected baseline, repaired reader cases, competing-spell controls and interrupted runs.",
      "The repository-pinned Kingmaker 2.1.7b IL for entity disposal, scene removal, the destruction controller and party selection. Its SHA-256 matches the repository pin."
    ],
    "limitations": [
      "The reproduction used the two identified Waking Rune blueprint stand-ins in Jamandi's mansion, out of combat. The player's actual save and complete mod installation remain untested.",
      "The probe dispatched Unity control events and read the game's tooltip function. Physical mouse hit-testing and console controls were outside the recorded runs.",
      "An actor's own queued move progressing after resumption, and destructive changes to an ally's buff, were exercised by focused domain tests. The native interruption exercised the untouched-ally case."
    ],
    "required_gaps": [
      "R6-F1 requires a corrected interrupted-control run showing that the late ally leaves its holding scene and unit registry and that deferred party selection completes successfully."
    ],
    "source_inspection_only": [
      "Product sources match the mc-fix3 producer commit 6b80b5592, and harness sources match 6b2e484c6. The final commit changes the repair record.",
      "Scroll identifiers, saved vendor stock handling and module-off gating have no production changes in this diff. Saved-stock and module-off behavior were not rerun natively."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "SpawnFriendly puts the ally in LoadedAreaState.MainState. Generic release calls unit.Dispose() at DeedLifecycleProbes.cs line 508. In Kingmaker 2.1.7b that clears the view but leaves the holding-state entry. The residue scan at MagicCircleScrollProbe.cs line 662 filters on a custom name starting with 'Scroll ', which misses this unnamed ally. In session 20261210T182218Z, player-log.txt lines 5911 and 5921 record NullReferenceException in SelectionManager.MultiSelect via HandleCompanionRemoved and SelectAll, while the harness reports an empty probe-unit list and isolationRestored=true.",
      "blocking_rationale": "The new fixture admits the next step with a disposed actor still registered in the live area. Party selection fails during that handoff. The verified restoration of files after process exit is a separate successful check.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "After the ally has served as a surviving actor for the buff comparison, fixture teardown should remove it from its holding scene and unit registry before declaring isolation restored.",
      "id": "R6-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 990
      },
      "priority": "P2",
      "requested_correction": "Give the late ally a single cleanup owner that handles both a queued spawn and an actor already in the scene. Record its engine identity and check that identity after teardown. The existing RemoveWitness helper illustrates the two lifecycle paths.",
      "requested_evidence": "Repeat magic-circle-scroll-interrupted-control. Show the same ally ID present for the pending-cast comparison and absent from the area's AllEntityData and the game unit registry after cleanup. Confirm the companion-removal callbacks complete without the two selection exceptions and retain the restoration receipt.",
      "title": "The interrupted-control fixture leaves its late ally registered after disposal",
      "trigger": "The control cast times out after the newly spawned ally enters the area, and the generic release disposes that ally before the residue step."
    },
    {
      "acceptance_ids": [],
      "actual": "holdReachedWithTheControlDispatched checks useClicked and whether the reader gained any self-cast buff. It does not consult the recorded item-sourced cast rule or match the gained buff to the control spell.",
      "blocking_rationale": "The submitted native run contains the correct scroll-sourced rule and both expected buffs. Its dispatch is independently verifiable.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The dispatch assertion could use the recorded successful cast from the chosen control scroll and one of its expected buffs.",
      "id": "R6-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/MagicCircleScrollProbe.cs",
        "line": 701
      },
      "priority": "P3",
      "requested_correction": "Use the captured source item, reader and expected buff when deriving the pending-control dispatch verdict.",
      "requested_evidence": "A focused verdict case could reject an unrelated self-buff with no matching scroll cast and accept the observations from the existing successful dispatch.",
      "title": "The pending-control dispatch assertion can use the cast it already records",
      "trigger": "A Use click reaches its button and the reader gains an unrelated self-sourced buff during the observation window."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "Release now reads the union of intake and pending-control actors and faults on a missing reading for a survivor. The late-actor test rejects replacement and expiry extension. The native interruption confirms the ally first seen before the click was judged. R6-F1 occurs afterward, during that test actor's disposal."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F1",
      "rationale": "Exact queue and destination comparison now occurs while paused. After resumption the verdict checks only whether a witness was held or started. The focused test accepts the actor's own move becoming active or completing and rejects a queued, active or started witness."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F2",
      "rationale": "The release comparator uses each earlier instance's recorded caster. The focused ownership test accepts removal of a probe-owned recipient, rejects loss or retiming of an ally-owned original, and rejects a leftover probe effect. The native pending-control run observed the fighter's recipient on both surviving actors before cleanup and reported no buff fault."
    }
  ],
  "request_id": "kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r06-5b1b2d",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The startup reconciler recognizes the two Waking Rune encounter abilities by exact GUID and blueprint name. Magic Circle stays published alongside them, allowing normal class-list and UMD activation. Other named competitors still trigger withdrawal.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Merge and release remain owner decisions after the fixture correction is reviewed."
    ],
    "scope_reviewed": "Final checkpoint for the complete scroll-activation mission, including player controls, eligibility, effects, regression coverage and guarded lab restoration.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
