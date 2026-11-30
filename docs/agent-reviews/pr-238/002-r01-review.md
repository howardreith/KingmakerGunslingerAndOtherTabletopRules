<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c key=r01-review part=1/1 sha256=188bef84e7c480589e141b1e2b63d37dcad4e746ca690109f494ab34df318913 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `8246589503`

**Decision:** `changes_required` — The native records support the reported attack ranges, activation debits and visible projectile flights. The owner packet omits the released intent to hide the firearm bolt and the observed difference in availability while armed. The combined receipt also falls short of its exact-instance claim. Two observer checks can pass with incomplete evidence, and an interrupted projectile probe can report restoration while leaving the camera displaced.

## Continuation for Codex

Correct the packet and register using the existing projectile, recipient and ability records. Check the frozen combined buff events for an uninterrupted lifecycle from each activation through the attributed roll. If those events cannot establish both identities, collect that observation on the affected combined route. Make the observer verdicts distinguish complete coverage from missing range bands or flight evidence, and restore the camera through the probe's termination path. Exercise the affected failure paths, bind any changed native observer to its guarded run, and run the required focused gate on the corrected commit. Keep product changes, assets, pricing decisions and release work outside this packet.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — NEW-09 omits the intended hidden-projectile behavior
- Location: `docs/TABLETOP-S2-FIREARM-DECISIONS.md:71`; acceptance: C4, C6
- Trigger: The owner follows the pistol-first recommendation after seeing the detached bolt in the first flight panel.
- Expected: Distinguish the measured origin offset from the visible cloned bolt, and present the option of restoring the intended hidden firearm projectile while preserving native delivery and the crossbow control.
- Actual: The choices are to keep the palm origin or move the visible projectile to the muzzle. FirearmProjectileVisualPatch.cs disables the stable clone's renderers, an intent also recorded in GUNSLINGER-NAMED-PISTOL-MUZZLE.md. The new receipt shows Arrow and Trail enabled and active throughout the sampled firearm flights.
- Why it blocks / does not: Moving the visible bolt to the muzzle would still leave a crossbow bolt visible on a firearm. Omitting the existing presentation intent can send the owner's correction toward the wrong behavior.
- Requested correction: Update NEW-09 in the packet and register. Compare restoring firearm-only renderer suppression with retaining or deliberately showing a muzzle-aligned projectile. State which effect each choice addresses and leave the cause of the live renderer state open.
- Requested evidence: Cite the released patch and the existing firearm renderer samples, native crossbow control and contact sheet. These records support the decision correction without a product change.

**R1-F2** · P1 · evidence_gap · blocks readiness — The combined receipt does not identify both consumed instances
- Location: `tools/LoaderCompatHarness/CombinedFirearmDeedsProbe.cs:148`; acceptance: C3, C7
- Trigger: Steady Aim is captured before Deadeye activation, and the packet later identifies both original instances as present at roll start.
- Expected: Connect each independently armed instance to the start and consumption of the same attributable attack roll.
- Actual: The roll-boundary checks use Any on each buff blueprint. The exact-reference checks run after the command, when both return false. An instance replaced before the roll and its replacement consumed during the roll would produce the same published fields.
- Why it blocks / does not: The data establishes that both blueprint states disappear during the roll. The stronger claim that the roll consumed both original activation instances is material to the proposed retention policy.
- Requested correction: Publish the per-instance lifecycle for the three combined bands. Use the frozen raw events if they establish a unique addition, uninterrupted presence and matching removal for each actor and buff. Otherwise track the two native references at the roll boundaries in the scoped observer.
- Requested evidence: For each combined shot, show which Steady Aim and Deadeye instances were armed, how each is tied to that command's roll, and when each was removed. Preserve the existing AC and grit observations.

**R1-F3** · P2 · required_gap · blocks readiness — DEF-01 leaves out availability while each deed is already armed
- Location: `docs/TABLETOP-S2-FIREARM-DECISIONS.md:78`; acceptance: C5, C6
- Trigger: A player with positive grit sees the Steady Aim count while the deed is already armed.
- Expected: Compare the two funded, already-armed availability readings, their debit behavior and the role of each indicator. Distinguish an availability readback from an executed repeat.
- Actual: DEF-01 gives the debits and zero-grit refusals. It omits B's availableWhileArmed=false with five grit, alongside A's available and delivered Deadeye repeat with four. The prior recipient record also identifies Deadeye's own displaying and spending resource component and Steady Aim's shared counter with a no-op Spend.
- Why it blocks / does not: The owner needs to know why a funded Steady Aim button can be unavailable while a funded Deadeye repeat can spend another grit. The current comparison leaves out that required armed-state distinction.
- Requested correction: Add the funded armed-state comparison and identify what each count represents. Bound the combined value example to its observed five-to-four grit sequence, since Steady Aim checks for remaining grit again when the shot resolves.
- Requested evidence: Use B's armed readback, A's actual second command, the accepted recipient table and the existing Steady Aim grit-loss observation. Keep the latter's evidence separate from the combined run.

**R1-F4** · P2 · defect · blocks readiness — Interrupted projectile capture can leave the fixture camera displaced
- Location: `tools/LoaderCompatHarness/FirearmProjectileOriginProbe.cs:69`; acceptance: C7
- Trigger: The projectile step times out after scrolling, or screenshot capture throws before the reader's try block starts.
- Expected: Once the probe moves the camera, every exit restores its prior position or records a cleanup failure that stops continuation.
- Actual: The probe scrolls the camera before two yields and before constructing the reader. Restoration is inside a later iterator finally. ProbeSlot termination calls Release without disposing that iterator, and Release registers only the reader for cleanup. A timeout or capture exception can leave the camera at the firing lane while isolationRestored is true.
- Why it blocks / does not: A later observation in the same process can inherit the displaced camera under a successful isolation receipt.
- Requested correction: Register camera restoration before scrolling and make it reachable from the owned probe's termination path independently of reader cleanup.
- Requested evidence: Exercise an interruption after the scroll and before normal iterator completion. Show restoration of the prior camera position and release of any attached reader, or an unrestored verdict if cleanup fails.

**R1-F5** · P2 · defect · blocks readiness — The projectile observer accepts a creation-frame-only trace
- Location: `tools/LoaderCompatHarness/FirearmProjectileOriginProbe.cs:97`; acceptance: C4, C7
- Trigger: A view exists at CreateView but disappears, or the sampling window elapses before the next poll.
- Expected: A usable moving-view sequence or a demonstrated visible launch supports a presentation classification. An incomplete capture must be reported as inconclusive.
- Actual: ReadLaunch calls SampleFlight immediately. A single frame at sinceLaunchFrames=0 satisfies Frames.Count > 0. MissingScreenshots checks only the files requested, so a ready image and launch-frame image can pass even if all subsequent flight samples are missed.
- Why it blocks / does not: The reproduction can return PASS without enough visual evidence to classify the shot. The current contact sheet does contain later frames.
- Requested correction: Check that the promised flight exhibit has the necessary distinct samples and corresponding captures. Preserve a valid classification for an observed hidden projectile and retain visual inspection for the player-visible judgment.
- Requested evidence: Demonstrate that a trace containing only the creation-frame sample cannot pass as a completed flight exhibit, and that the recorded multi-frame routes meet the revised check.

**R1-F6** · P2 · defect · blocks readiness — The combined observer can pass after losing its extended-band comparison
- Location: `tools/LoaderCompatHarness/CombinedFirearmDeedsProbe.cs:153`; acceptance: C2, C3, C7
- Trigger: Movement between order and attack shifts a Medium comparison across the 40 ft threshold.
- Expected: Verify each required comparison using the measured geometry at resolution, including the baselines and matched controls.
- Actual: The observer computes resolvedCenterBand for every roll but checks it only for the Colossal cases. A 42 ft order that closes inside 40 ft can pass as both-in-extended, leaving a successful session with no combined shot in the extended band.
- Why it blocks / does not: The native command can move its shooter. Requested positions alone cannot establish the three-band coverage required for the consumption comparison.
- Requested correction: Make the session verdict detect a missing or misplaced base, extended or beyond-extended comparison from the actual rolls. Keep the bounded no-roll control distinct.
- Requested evidence: Show that a 42 ft requested row resolving inside the base increment is reported as missing extended coverage. The frozen passing receipt supplies positive examples in all three bands.

**R1-F7** · P3 · optional_polish · non-blocking — Connect the recommended distance convention to deed value
- Location: `docs/TABLETOP-S2-FIREARM-DECISIONS.md:34`; acceptance: C2, C6
- Trigger: The owner considers adopting NEW-07's edge convention together with NEW-08's consumption recommendation.
- Expected: Connect the proposed edge convention to the value of the two deeds in the owner's existing examples.
- Actual: The packet says the 51.5 ft shot could qualify using edge distance. Its measured 39.09 ft edge is already inside the unmodified 40 ft increment, so under that option neither deed would be needed for touch AC on that shot.
- Why it blocks / does not: The measured inputs and convention choices are already present. An explicit connection would make their interaction easier to judge.
- Requested correction: Explain that Steady Aim adds range at roll resolution and that retaining command movement while switching penetration to edge distance would make both the 42 ft and 51.5 ft examples qualify on base range alone.
- Requested evidence: Use the existing ordered and resolved geometry, and label the edge-based AC outcome as a policy projection.

#### Evidence assessment

- **Inspected:** The governing C1–C8 mission, repository instructions, validation policy, review workflow, developer report, transcript pointer and empty prior-findings ledger.; The full 12-file candidate diff, both session definitions, shared command and cleanup paths, new observers, focused test and owner-facing documents.; Immutable evidence at 60c1eabf2c247746d420a092252eeb506d693930, fa4b14f5d84c10e7f22cfc80656ded28aa927e50 and c8a4d09bf60de252ff20030b3f9a5778e159638b, including earlier run dispositions.
- **Executed verification:** Confirmed HEAD and merge base, ran git diff --check, and verified that all 84 register IDs remain unique and in their original order. All 13 Sprint 2 evidence references resolve to five distinct Git blobs.; Verified the controller gate receipt and its log digest. At the exact candidate, production compilation passed and archetype-steady-aim passed 4 of 4 selected tests in a 23.6-second gate.; Inspected A's delivered Deadeye repeat, 4-to-3 debit, replacement deadline and zero-grit refusal. Inspected B's rifle and direct-blunderbuss records, funded armed-availability readings and zero-grit refusal.; The combined native receipt records seven command-attributed musket rolls and one bounded 54 ft order without a roll. At 51.5 ft, Steady Aim alone selected ordinary AC 10 and the combined shot selected touch AC 2.; The projectile receipt binds one pistol, musket and native heavy-crossbow projectile to each command's roll. Verified the published contact sheet's SHA-256 and inspected its ready and flight panels. The detached pistol bolt is visible.; The guarded receipts record completed leases, verified registry restoration and unchanged owner saves and installation. B's admission record includes the wrong-purpose refusal before acquisition and 102 passing offline safety checks covering all 44 required scenarios.
- **Source inspection only:** Traced the projectile camera and Harmony reader through normal completion, ProbeSlot termination and DeedLifecycleProbe.Release. The interrupted-camera path was assessed from code.; Inspected the predicates that admit a launch-only projectile sample and Medium shots that resolve in the wrong range band.; Verified that FirearmProjectileVisualPatch targets the stable firearm clone's renderers and that Steady Aim checks grit again at shot resolution. The cause of the visible cloned renderers remains undetermined.
- **Required gaps:** R1-F1 and R1-F3 cover missing information needed for the projectile and grit decisions.; R1-F2 covers attribution of each combined armed instance to its removal.; R1-F4, R1-F5 and R1-F6 cover interrupted cleanup and observer verdicts that can accept incomplete evidence.
- **Limitations:** Reviewer execution was confined to read-only source, Git object, receipt and image checks. Native results come from the archived observations. The machine-local raw logs and original full frames are identified by digest.; The combined run used observer 1422e4c02 and the projectile run used 713e41e53. Only the separate projectile probe changed between those sources. Only documentation changed between the projectile run and the candidate.; The visual judgment covers the three recorded shots, their poses and the captured game-camera angle. Owner visual acceptance remains open.

#### Summary

- **Delivered behavior:** The candidate delivers an independently retrievable packet and register, with measured threshold positions, registered deed activations, attributable attacks and a common-lane projectile exhibit. C1 and the scoped NEW-06 citations are supported. The implementation is confined to documentation, tests and the observation harness.
- **Scope reviewed:** Final Child C checkpoint for C1–C8 at 82465895037a226506bcbe4c199aefa6c2cfefab, including the cited A and B evidence and the native observer failure paths.
- **Pending later-phase work:** none
- **Unresolved questions:** Can the frozen combined event stream establish both original buff lifecycles without another native run?; The native frames establish that the cloned bolt rendered. The lifecycle stage responsible for the ineffective suppression remains unknown.
- **Remaining owner review:** Choose Deadeye rearm eligibility, the distance convention, combined-deed consumption and the grit-indicator treatment after the packet corrections.; Judge the pistol and musket presentation and choose the desired firearm projectile appearance.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22c9f-3ef4-72a3-aaf8-3ff68fb77d14`, duration 1040.8s, response sha256 `3fb49f543d9762006e49f41e192cf2dd384f5959c09d110738def6b9aa9045cd`, request `kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c-r01-99ca80`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "82465895037a226506bcbe4c199aefa6c2cfefab",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native records support the reported attack ranges, activation debits and visible projectile flights. The owner packet omits the released intent to hide the firearm bolt and the observed difference in availability while armed. The combined receipt also falls short of its exact-instance claim. Two observer checks can pass with incomplete evidence, and an interrupted projectile probe can report restoration while leaving the camera displaced.\n\n## Continuation for Codex\n\nCorrect the packet and register using the existing projectile, recipient and ability records. Check the frozen combined buff events for an uninterrupted lifecycle from each activation through the attributed roll. If those events cannot establish both identities, collect that observation on the affected combined route. Make the observer verdicts distinguish complete coverage from missing range bands or flight evidence, and restore the camera through the probe's termination path. Exercise the affected failure paths, bind any changed native observer to its guarded run, and run the required focused gate on the corrected commit. Keep product changes, assets, pricing decisions and release work outside this packet.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD and merge base, ran git diff --check, and verified that all 84 register IDs remain unique and in their original order. All 13 Sprint 2 evidence references resolve to five distinct Git blobs.",
      "Verified the controller gate receipt and its log digest. At the exact candidate, production compilation passed and archetype-steady-aim passed 4 of 4 selected tests in a 23.6-second gate.",
      "Inspected A's delivered Deadeye repeat, 4-to-3 debit, replacement deadline and zero-grit refusal. Inspected B's rifle and direct-blunderbuss records, funded armed-availability readings and zero-grit refusal.",
      "The combined native receipt records seven command-attributed musket rolls and one bounded 54 ft order without a roll. At 51.5 ft, Steady Aim alone selected ordinary AC 10 and the combined shot selected touch AC 2.",
      "The projectile receipt binds one pistol, musket and native heavy-crossbow projectile to each command's roll. Verified the published contact sheet's SHA-256 and inspected its ready and flight panels. The detached pistol bolt is visible.",
      "The guarded receipts record completed leases, verified registry restoration and unchanged owner saves and installation. B's admission record includes the wrong-purpose refusal before acquisition and 102 passing offline safety checks covering all 44 required scenarios."
    ],
    "inspected": [
      "The governing C1\u2013C8 mission, repository instructions, validation policy, review workflow, developer report, transcript pointer and empty prior-findings ledger.",
      "The full 12-file candidate diff, both session definitions, shared command and cleanup paths, new observers, focused test and owner-facing documents.",
      "Immutable evidence at 60c1eabf2c247746d420a092252eeb506d693930, fa4b14f5d84c10e7f22cfc80656ded28aa927e50 and c8a4d09bf60de252ff20030b3f9a5778e159638b, including earlier run dispositions."
    ],
    "limitations": [
      "Reviewer execution was confined to read-only source, Git object, receipt and image checks. Native results come from the archived observations. The machine-local raw logs and original full frames are identified by digest.",
      "The combined run used observer 1422e4c02 and the projectile run used 713e41e53. Only the separate projectile probe changed between those sources. Only documentation changed between the projectile run and the candidate.",
      "The visual judgment covers the three recorded shots, their poses and the captured game-camera angle. Owner visual acceptance remains open."
    ],
    "required_gaps": [
      "R1-F1 and R1-F3 cover missing information needed for the projectile and grit decisions.",
      "R1-F2 covers attribution of each combined armed instance to its removal.",
      "R1-F4, R1-F5 and R1-F6 cover interrupted cleanup and observer verdicts that can accept incomplete evidence."
    ],
    "source_inspection_only": [
      "Traced the projectile camera and Harmony reader through normal completion, ProbeSlot termination and DeedLifecycleProbe.Release. The interrupted-camera path was assessed from code.",
      "Inspected the predicates that admit a launch-only projectile sample and Medium shots that resolve in the wrong range band.",
      "Verified that FirearmProjectileVisualPatch targets the stable firearm clone's renderers and that Steady Aim checks grit again at shot resolution. The cause of the visible cloned renderers remains undetermined."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C4",
        "C6"
      ],
      "actual": "The choices are to keep the palm origin or move the visible projectile to the muzzle. FirearmProjectileVisualPatch.cs disables the stable clone's renderers, an intent also recorded in GUNSLINGER-NAMED-PISTOL-MUZZLE.md. The new receipt shows Arrow and Trail enabled and active throughout the sampled firearm flights.",
      "blocking_rationale": "Moving the visible bolt to the muzzle would still leave a crossbow bolt visible on a firearm. Omitting the existing presentation intent can send the owner's correction toward the wrong behavior.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Distinguish the measured origin offset from the visible cloned bolt, and present the option of restoring the intended hidden firearm projectile while preserving native delivery and the crossbow control.",
      "id": "R1-F1",
      "location": {
        "file": "docs/TABLETOP-S2-FIREARM-DECISIONS.md",
        "line": 71
      },
      "priority": "P1",
      "requested_correction": "Update NEW-09 in the packet and register. Compare restoring firearm-only renderer suppression with retaining or deliberately showing a muzzle-aligned projectile. State which effect each choice addresses and leave the cause of the live renderer state open.",
      "requested_evidence": "Cite the released patch and the existing firearm renderer samples, native crossbow control and contact sheet. These records support the decision correction without a product change.",
      "title": "NEW-09 omits the intended hidden-projectile behavior",
      "trigger": "The owner follows the pistol-first recommendation after seeing the detached bolt in the first flight panel."
    },
    {
      "acceptance_ids": [
        "C3",
        "C7"
      ],
      "actual": "The roll-boundary checks use Any on each buff blueprint. The exact-reference checks run after the command, when both return false. An instance replaced before the roll and its replacement consumed during the roll would produce the same published fields.",
      "blocking_rationale": "The data establishes that both blueprint states disappear during the roll. The stronger claim that the roll consumed both original activation instances is material to the proposed retention policy.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Connect each independently armed instance to the start and consumption of the same attributable attack roll.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/CombinedFirearmDeedsProbe.cs",
        "line": 148
      },
      "priority": "P1",
      "requested_correction": "Publish the per-instance lifecycle for the three combined bands. Use the frozen raw events if they establish a unique addition, uninterrupted presence and matching removal for each actor and buff. Otherwise track the two native references at the roll boundaries in the scoped observer.",
      "requested_evidence": "For each combined shot, show which Steady Aim and Deadeye instances were armed, how each is tied to that command's roll, and when each was removed. Preserve the existing AC and grit observations.",
      "title": "The combined receipt does not identify both consumed instances",
      "trigger": "Steady Aim is captured before Deadeye activation, and the packet later identifies both original instances as present at roll start."
    },
    {
      "acceptance_ids": [
        "C5",
        "C6"
      ],
      "actual": "DEF-01 gives the debits and zero-grit refusals. It omits B's availableWhileArmed=false with five grit, alongside A's available and delivered Deadeye repeat with four. The prior recipient record also identifies Deadeye's own displaying and spending resource component and Steady Aim's shared counter with a no-op Spend.",
      "blocking_rationale": "The owner needs to know why a funded Steady Aim button can be unavailable while a funded Deadeye repeat can spend another grit. The current comparison leaves out that required armed-state distinction.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Compare the two funded, already-armed availability readings, their debit behavior and the role of each indicator. Distinguish an availability readback from an executed repeat.",
      "id": "R1-F3",
      "location": {
        "file": "docs/TABLETOP-S2-FIREARM-DECISIONS.md",
        "line": 78
      },
      "priority": "P2",
      "requested_correction": "Add the funded armed-state comparison and identify what each count represents. Bound the combined value example to its observed five-to-four grit sequence, since Steady Aim checks for remaining grit again when the shot resolves.",
      "requested_evidence": "Use B's armed readback, A's actual second command, the accepted recipient table and the existing Steady Aim grit-loss observation. Keep the latter's evidence separate from the combined run.",
      "title": "DEF-01 leaves out availability while each deed is already armed",
      "trigger": "A player with positive grit sees the Steady Aim count while the deed is already armed."
    },
    {
      "acceptance_ids": [
        "C7"
      ],
      "actual": "The probe scrolls the camera before two yields and before constructing the reader. Restoration is inside a later iterator finally. ProbeSlot termination calls Release without disposing that iterator, and Release registers only the reader for cleanup. A timeout or capture exception can leave the camera at the firing lane while isolationRestored is true.",
      "blocking_rationale": "A later observation in the same process can inherit the displaced camera under a successful isolation receipt.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the probe moves the camera, every exit restores its prior position or records a cleanup failure that stops continuation.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmProjectileOriginProbe.cs",
        "line": 69
      },
      "priority": "P2",
      "requested_correction": "Register camera restoration before scrolling and make it reachable from the owned probe's termination path independently of reader cleanup.",
      "requested_evidence": "Exercise an interruption after the scroll and before normal iterator completion. Show restoration of the prior camera position and release of any attached reader, or an unrestored verdict if cleanup fails.",
      "title": "Interrupted projectile capture can leave the fixture camera displaced",
      "trigger": "The projectile step times out after scrolling, or screenshot capture throws before the reader's try block starts."
    },
    {
      "acceptance_ids": [
        "C4",
        "C7"
      ],
      "actual": "ReadLaunch calls SampleFlight immediately. A single frame at sinceLaunchFrames=0 satisfies Frames.Count > 0. MissingScreenshots checks only the files requested, so a ready image and launch-frame image can pass even if all subsequent flight samples are missed.",
      "blocking_rationale": "The reproduction can return PASS without enough visual evidence to classify the shot. The current contact sheet does contain later frames.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A usable moving-view sequence or a demonstrated visible launch supports a presentation classification. An incomplete capture must be reported as inconclusive.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/FirearmProjectileOriginProbe.cs",
        "line": 97
      },
      "priority": "P2",
      "requested_correction": "Check that the promised flight exhibit has the necessary distinct samples and corresponding captures. Preserve a valid classification for an observed hidden projectile and retain visual inspection for the player-visible judgment.",
      "requested_evidence": "Demonstrate that a trace containing only the creation-frame sample cannot pass as a completed flight exhibit, and that the recorded multi-frame routes meet the revised check.",
      "title": "The projectile observer accepts a creation-frame-only trace",
      "trigger": "A view exists at CreateView but disappears, or the sampling window elapses before the next poll."
    },
    {
      "acceptance_ids": [
        "C2",
        "C3",
        "C7"
      ],
      "actual": "The observer computes resolvedCenterBand for every roll but checks it only for the Colossal cases. A 42 ft order that closes inside 40 ft can pass as both-in-extended, leaving a successful session with no combined shot in the extended band.",
      "blocking_rationale": "The native command can move its shooter. Requested positions alone cannot establish the three-band coverage required for the consumption comparison.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Verify each required comparison using the measured geometry at resolution, including the baselines and matched controls.",
      "id": "R1-F6",
      "location": {
        "file": "tools/LoaderCompatHarness/CombinedFirearmDeedsProbe.cs",
        "line": 153
      },
      "priority": "P2",
      "requested_correction": "Make the session verdict detect a missing or misplaced base, extended or beyond-extended comparison from the actual rolls. Keep the bounded no-roll control distinct.",
      "requested_evidence": "Show that a 42 ft requested row resolving inside the base increment is reported as missing extended coverage. The frozen passing receipt supplies positive examples in all three bands.",
      "title": "The combined observer can pass after losing its extended-band comparison",
      "trigger": "Movement between order and attack shifts a Medium comparison across the 40 ft threshold."
    },
    {
      "acceptance_ids": [
        "C2",
        "C6"
      ],
      "actual": "The packet says the 51.5 ft shot could qualify using edge distance. Its measured 39.09 ft edge is already inside the unmodified 40 ft increment, so under that option neither deed would be needed for touch AC on that shot.",
      "blocking_rationale": "The measured inputs and convention choices are already present. An explicit connection would make their interaction easier to judge.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Connect the proposed edge convention to the value of the two deeds in the owner's existing examples.",
      "id": "R1-F7",
      "location": {
        "file": "docs/TABLETOP-S2-FIREARM-DECISIONS.md",
        "line": 34
      },
      "priority": "P3",
      "requested_correction": "Explain that Steady Aim adds range at roll resolution and that retaining command movement while switching penetration to edge distance would make both the 42 ft and 51.5 ft examples qualify on base range alone.",
      "requested_evidence": "Use the existing ordered and resolved geometry, and label the edge-based AC outcome as a policy projection.",
      "title": "Connect the recommended distance convention to deed value",
      "trigger": "The owner considers adopting NEW-07's edge convention together with NEW-08's consumption recommendation."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s2-firearm-decisions-20261130082047-5b6c-r01-99ca80",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate delivers an independently retrievable packet and register, with measured threshold positions, registered deed activations, attributable attacks and a common-lane projectile exhibit. C1 and the scoped NEW-06 citations are supported. The implementation is confined to documentation, tests and the observation harness.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Choose Deadeye rearm eligibility, the distance convention, combined-deed consumption and the grit-indicator treatment after the packet corrections.",
      "Judge the pistol and musket presentation and choose the desired firearm projectile appearance."
    ],
    "scope_reviewed": "Final Child C checkpoint for C1\u2013C8 at 82465895037a226506bcbe4c199aefa6c2cfefab, including the cited A and B evidence and the native observer failure paths.",
    "unresolved_questions": [
      "Can the frozen combined event stream establish both original buff lifecycles without another native run?",
      "The native frames establish that the cloned bolt rendered. The lifecycle stage responsible for the ineffective suppression remains unknown."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
