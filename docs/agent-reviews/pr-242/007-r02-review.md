<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d key=r02-review part=1/1 sha256=c06c510fef772a6aaeb9d023cc16d125a6926124a97592b6c8bf68ec2e2ac0de -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `7a067884e5`

**Decision:** `changes_required` — The native record establishes a completed save with the exact swallow payload and independent control preserved. The ordinary-play claim still lacks evidence that the Wizard could legally prepare Quicken. The probe can also pass a reversed combat sequence or an inactive payload, and the Standard-lane cleanup test bypasses the repaired path.

## Continuation for Codex

Establish the observed Wizard’s access to Quicken through a caster-bound observation or a pinned engine contract. If that prerequisite cannot be established, use the bounded D5 outcome and retain the observed cast and save. Make the verdict enforce combat exit before promotion and active payload preservation. Exercise the Standard lane’s actual cleanup path for temporary and pre-existing abilities. Apply the focused gate and the affected guarded scenario to changed inputs. Keep the earlier attempts, the unexplained victim-buff loss, and the accepted C2a/C3a evidence attributed to their original runs.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — Establish the Wizard’s access to Quicken
- Location: `tools/LoaderCompatHarness/SwallowProbes.cs:1757`; acceptance: D3
- Trigger: The disposable Wizard receives a manually constructed metamagic preparation before the timing-sensitive cast.
- Expected: The identified Wizard can legally prepare and issue Quickened Dominate Person under the installed rules.
- Actual: The caster was directly controllable and spent the slot. PrepareQuickenedDomination checks the spell’s metamagic mask, supplies Quicken and its cost, then sets slot.Available to true. The receipt records availability after those writes and contains no caster-owned Quicken feature or equivalent entitlement.
- Why it blocks / does not: The Swift action is what makes delivery possible before the victim becomes untargetable. Its legal availability to this caster is therefore material to ordinary reachability.
- Requested correction: Establish the caster’s legal source of Quicken and readiness of the resulting preparation, or record the missing prerequisite under D5.
- Requested evidence: Tie the caster ID to an owned Quicken grant or a pinned engine check that guarantees eligibility on the exercised path. For a changed fixture, bind the available preparation and observed slot debit to its guarded D2 run.

**R1-F3** · P2 · defect · blocks readiness — Make the route verdict enforce combat exit before swallow
- Location: `tools/LoaderCompatHarness/SwallowProbes.cs:1603`; acceptance: D3, D4
- Trigger: The worm promotes the target while combat is active, and the party leaves combat before the save-admission check.
- Expected: The Quickened route qualifies only when combat has ended before the identified worm promotes the victim.
- Actual: The code checks that both edges exist, then records their order as text. A swallow followed by combat exit can still pass. Taking the first exit also overlooks combat re-entry before promotion.
- Why it blocks / does not: A successful save after both events can certify a different route from the one selected at intake.
- Requested correction: Use the ordered combat transitions at the matched swallow to decide the route verdict. Preserve any subsequent save observations separately when the order fails.
- Requested evidence: Show that the recorded 59→66 sequence qualifies and that a swallow before exit, or after combat re-entry, fails the selected-route check.

**R1-F5** · P2 · evidence_gap · blocks readiness — Exercise the Standard lane’s actual cleanup path
- Location: `tests/KingmakerGunslinger.DomainTests/SwallowD2ObserverTests.cs:27`; acceptance: D4, D5
- Trigger: The Standard lane exits after acquiring a temporary grant, or restores an ability whose parameters it temporarily replaced.
- Expected: A focused check exercises the Standard lane’s owned restoration on an early exit and with a pre-existing ability.
- Actual: The test creates its own cleanup list and callbacks, then invokes them directly. It would pass if SwallowProbe stopped registering or releasing the spell. The correction-round native run uses the Quickened lane, which skips the Standard grant.
- Why it blocks / does not: Source inspection supports the repair, but the requested check has yet to demonstrate that the main character’s spell state is restored on the affected exit.
- Requested correction: Exercise the same registration and teardown used by the Standard probe, through a focused behavioral check or a bounded diagnostic.
- Requested evidence: Show that an early no-hold exit removes the temporary grant and that teardown preserves a pre-existing ability with its exact prior OverrideParams object.

**R2-F1** · P2 · defect · blocks readiness — Reject an inactive swallow payload after saving
- Location: `tools/LoaderCompatHarness/SwallowProbes.cs:1634`; acceptance: D4
- Trigger: The save leaves the same payload object in the victim’s facts and preserves the native swallow parts, but the payload is inactive.
- Expected: The same active, worm-owned payload is present on the same victim before and after the completed save.
- Actual: PayloadOf reads RawFacts, and originalPayloadRetained compares references. ExpectSwallowed checks the caster and native constraints. Only the independent marker’s Active flag participates in the final verdict. The selected run recorded the payload active on both sides.
- Why it blocks / does not: A retained buff object can satisfy the check even when its effect has failed to resume after save suspension. That would certify preservation of a live payload incorrectly.
- Requested correction: Include the owned payload’s active state in the preservation verdict alongside its identity and ownership.
- Requested evidence: Show that the terminal rejects a retained but inactive payload while accepting the recorded active one. This check fits within the paused save terminal.

**R2-F2** · P3 · optional_polish · non-blocking — Attribute the target size to the correct run
- Location: `docs/TABLETOP-S3-SWALLOW-D2.md:16`; acceptance: D3
- Trigger: Reading the handoff as a description of the 19:37 guarded session.
- Expected: The observed sequence describes the effective target size in the cited run.
- Actual: The handoff says Medium. The completed receipt records Small. The earlier successful run recorded Medium for the same blueprint name.
- Why it blocks / does not: Both victims satisfied native swallow eligibility. The discrepancy affects the description of the selected fixture.
- Requested correction: Use the completed run’s effective size or distinguish the Medium blueprint filter from the spawned unit’s Small size.
- Requested evidence: Cross-check the description against selectedObservation.hostile.size in swallow-d2-completed.json.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The caster ID, direct control, command availability and debit are verified. The repair leaves the caster’s access to the metamagic used to construct the preparation unverified.
- **R1-F2** — `fix_verified` — The same victim-owned Impatience instance was active before control setup and immediately before dispatch, and absent after completion. The handoff and register retain the unknown cause and limit preservation to the observed payload and independent control.
- **R1-F3** — `fix_rejected` — The missing observation is supplied. Combat exit at frame 4344 preceded the same pair’s native swallow at frame 4433 by 2.967 game seconds. The requested verdict change is incomplete because the opposite order still qualifies.
- **R1-F4** — `fix_verified` — The wait and verdict use the full completion predicate. Focused cases reject a missing callback and each pending flag. The native receipt records the callback with both flags clear.
- **R1-F5** — `fix_rejected` — The repair captures the prior parameters and registers cleanup before target selection. Its test supplies a separate cleanup list, leaving the requested early-exit and pre-existing-ability verification open.
- **R1-F6** — `fix_verified` — The guarded record identifies harness SHA-256 708577c912c8c49c03019831c0375de7e6d022551bbbc2c94203d524f7293098 at 9fb55aa38. Its complete harness tree matches H. The subsequent commit changes only documentation, evidence and the register.
- **R1-F7** — `fix_verified` — Both caster-labelled setup distances now use caster.Position. The handoff identifies the main-character origin of the earlier measurements.

#### Evidence assessment

- **Inspected:** Mission D1–D5, repository instructions, validation policy, workflow, developer report, transcript guide, controller gate receipt and all seven prior findings.; The repair diff from d561106dd to H, the selected and historical session records, both session definitions, the VER-02 handoff and remediation register.; SwallowProbes.cs, HoldLifecycleProbes.cs, SwallowSaveTerminal.cs, probe ownership and cleanup, focused tests, and the accepted C2a/C3a save and reload contracts.
- **Executed verification:** The controller receipt at H records production compilation and five passing tests under the focused swallow filter in 4.5 seconds. The reported digest 370634928bded95fcbc9c39cf4584eecb050946231530f2eff4881b8c54038c9 identifies the gate log.; Guarded session 20261130T193708Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened records a 93-second launch on Kingmaker 2.1.7b. It records the native Swift cast and slot debit, combat exit at sequence 59, swallow at 66, the completed paused save, and restoration of the registry, owner installation and 95 owner saves.; Read-only checks confirmed that the session-file digest matches the intake, the recorded owner and victim match across both edges and the save, and the payload is active in both snapshots. The exercised harness and H share Git tree 8688b1e0337246a604fa1eaf14c2716c5dd7c526. The product source tree matches the launch base. The full feature diff passed git diff --check.
- **Source inspection only:** PrepareQuickenedDomination supplies metamagic data and writes slot availability. The repository’s comparable SpiderPrepareExtended fixture separately checks that the book owner holds the corresponding metamagic feat.; The reversed-order and inactive-payload verdicts follow from the probe’s predicates. The submitted native run exercised the positive cases.; The Standard lane registers restoration before the no-hold exit and invokes it from Release. The focused test exercises delegate selection using stand-ins.
- **Required gaps:** Establish legal Quickened preparation for the observed caster or qualify the reachability result under D5.; Make the selected route fail when combat is active at promotion or the owned payload is inactive after saving.; Demonstrate Standard-lane cleanup through the registration and release path used by the probe.
- **Limitations:** The review was read-only. Native execution is supported by the committed structured record. The foreground session log was withheld, and the reviewer did not rerun the game or build.; The selected observation covers one RTWP relationship and its continuing-session save. Fresh-load reset is supported by the earlier accepted evidence. The cause of the victim’s ImpatienceTickingBuff loss remains unknown.

#### Summary

- **Delivered behavior:** A real Purple Worm AI hold, native Swift cast and engine combat exit led to swallow promotion and a completed permitted save. The recorded session retained reciprocal ownership, the active payload instance and the independent control.
- **Scope reviewed:** Final VER-02 child checkpoint D1–D5, including all seven prior findings, the repaired observer and the source-bound RTWP record.
- **Pending later-phase work:** none
- **Unresolved questions:** What removed the victim’s self-owned ImpatienceTickingBuff during the paused save interval? The record establishes the interval but gives no product attribution.
- **Remaining owner review:** Acceptance of the bounded VER-02 outcome after the blocking findings are resolved, and any subsequent merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22dfd-b98f-7041-8110-ab54f11d3c13`, duration 661.8s, response sha256 `cf3fa10fcc640abb51a0f845d865bf387d54811f15f46ec40d4b3d38aaabf536`, request `kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d-r02-eacbc8`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "7a067884e58e48b042cde946c1bd4984fc18dc44",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native record establishes a completed save with the exact swallow payload and independent control preserved. The ordinary-play claim still lacks evidence that the Wizard could legally prepare Quicken. The probe can also pass a reversed combat sequence or an inactive payload, and the Standard-lane cleanup test bypasses the repaired path.\n\n## Continuation for Codex\n\nEstablish the observed Wizard\u2019s access to Quicken through a caster-bound observation or a pinned engine contract. If that prerequisite cannot be established, use the bounded D5 outcome and retain the observed cast and save. Make the verdict enforce combat exit before promotion and active payload preservation. Exercise the Standard lane\u2019s actual cleanup path for temporary and pre-existing abilities. Apply the focused gate and the affected guarded scenario to changed inputs. Keep the earlier attempts, the unexplained victim-buff loss, and the accepted C2a/C3a evidence attributed to their original runs.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at H records production compilation and five passing tests under the focused swallow filter in 4.5 seconds. The reported digest 370634928bded95fcbc9c39cf4584eecb050946231530f2eff4881b8c54038c9 identifies the gate log.",
      "Guarded session 20261130T193708Z-umm-0.31.1-tabletop-s3-swallow-d2-quickened records a 93-second launch on Kingmaker 2.1.7b. It records the native Swift cast and slot debit, combat exit at sequence 59, swallow at 66, the completed paused save, and restoration of the registry, owner installation and 95 owner saves.",
      "Read-only checks confirmed that the session-file digest matches the intake, the recorded owner and victim match across both edges and the save, and the payload is active in both snapshots. The exercised harness and H share Git tree 8688b1e0337246a604fa1eaf14c2716c5dd7c526. The product source tree matches the launch base. The full feature diff passed git diff --check."
    ],
    "inspected": [
      "Mission D1\u2013D5, repository instructions, validation policy, workflow, developer report, transcript guide, controller gate receipt and all seven prior findings.",
      "The repair diff from d561106dd to H, the selected and historical session records, both session definitions, the VER-02 handoff and remediation register.",
      "SwallowProbes.cs, HoldLifecycleProbes.cs, SwallowSaveTerminal.cs, probe ownership and cleanup, focused tests, and the accepted C2a/C3a save and reload contracts."
    ],
    "limitations": [
      "The review was read-only. Native execution is supported by the committed structured record. The foreground session log was withheld, and the reviewer did not rerun the game or build.",
      "The selected observation covers one RTWP relationship and its continuing-session save. Fresh-load reset is supported by the earlier accepted evidence. The cause of the victim\u2019s ImpatienceTickingBuff loss remains unknown."
    ],
    "required_gaps": [
      "Establish legal Quickened preparation for the observed caster or qualify the reachability result under D5.",
      "Make the selected route fail when combat is active at promotion or the owned payload is inactive after saving.",
      "Demonstrate Standard-lane cleanup through the registration and release path used by the probe."
    ],
    "source_inspection_only": [
      "PrepareQuickenedDomination supplies metamagic data and writes slot availability. The repository\u2019s comparable SpiderPrepareExtended fixture separately checks that the book owner holds the corresponding metamagic feat.",
      "The reversed-order and inactive-payload verdicts follow from the probe\u2019s predicates. The submitted native run exercised the positive cases.",
      "The Standard lane registers restoration before the no-hold exit and invokes it from Release. The focused test exercises delegate selection using stand-ins."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The caster was directly controllable and spent the slot. PrepareQuickenedDomination checks the spell\u2019s metamagic mask, supplies Quicken and its cost, then sets slot.Available to true. The receipt records availability after those writes and contains no caster-owned Quicken feature or equivalent entitlement.",
      "blocking_rationale": "The Swift action is what makes delivery possible before the victim becomes untargetable. Its legal availability to this caster is therefore material to ordinary reachability.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The identified Wizard can legally prepare and issue Quickened Dominate Person under the installed rules.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/SwallowProbes.cs",
        "line": 1757
      },
      "priority": "P1",
      "requested_correction": "Establish the caster\u2019s legal source of Quicken and readiness of the resulting preparation, or record the missing prerequisite under D5.",
      "requested_evidence": "Tie the caster ID to an owned Quicken grant or a pinned engine check that guarantees eligibility on the exercised path. For a changed fixture, bind the available preparation and observed slot debit to its guarded D2 run.",
      "title": "Establish the Wizard\u2019s access to Quicken",
      "trigger": "The disposable Wizard receives a manually constructed metamagic preparation before the timing-sensitive cast."
    },
    {
      "acceptance_ids": [
        "D3",
        "D4"
      ],
      "actual": "The code checks that both edges exist, then records their order as text. A swallow followed by combat exit can still pass. Taking the first exit also overlooks combat re-entry before promotion.",
      "blocking_rationale": "A successful save after both events can certify a different route from the one selected at intake.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The Quickened route qualifies only when combat has ended before the identified worm promotes the victim.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/SwallowProbes.cs",
        "line": 1603
      },
      "priority": "P2",
      "requested_correction": "Use the ordered combat transitions at the matched swallow to decide the route verdict. Preserve any subsequent save observations separately when the order fails.",
      "requested_evidence": "Show that the recorded 59\u219266 sequence qualifies and that a swallow before exit, or after combat re-entry, fails the selected-route check.",
      "title": "Make the route verdict enforce combat exit before swallow",
      "trigger": "The worm promotes the target while combat is active, and the party leaves combat before the save-admission check."
    },
    {
      "acceptance_ids": [
        "D4",
        "D5"
      ],
      "actual": "The test creates its own cleanup list and callbacks, then invokes them directly. It would pass if SwallowProbe stopped registering or releasing the spell. The correction-round native run uses the Quickened lane, which skips the Standard grant.",
      "blocking_rationale": "Source inspection supports the repair, but the requested check has yet to demonstrate that the main character\u2019s spell state is restored on the affected exit.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A focused check exercises the Standard lane\u2019s owned restoration on an early exit and with a pre-existing ability.",
      "id": "R1-F5",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/SwallowD2ObserverTests.cs",
        "line": 27
      },
      "priority": "P2",
      "requested_correction": "Exercise the same registration and teardown used by the Standard probe, through a focused behavioral check or a bounded diagnostic.",
      "requested_evidence": "Show that an early no-hold exit removes the temporary grant and that teardown preserves a pre-existing ability with its exact prior OverrideParams object.",
      "title": "Exercise the Standard lane\u2019s actual cleanup path",
      "trigger": "The Standard lane exits after acquiring a temporary grant, or restores an ability whose parameters it temporarily replaced."
    },
    {
      "acceptance_ids": [
        "D4"
      ],
      "actual": "PayloadOf reads RawFacts, and originalPayloadRetained compares references. ExpectSwallowed checks the caster and native constraints. Only the independent marker\u2019s Active flag participates in the final verdict. The selected run recorded the payload active on both sides.",
      "blocking_rationale": "A retained buff object can satisfy the check even when its effect has failed to resume after save suspension. That would certify preservation of a live payload incorrectly.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The same active, worm-owned payload is present on the same victim before and after the completed save.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/SwallowProbes.cs",
        "line": 1634
      },
      "priority": "P2",
      "requested_correction": "Include the owned payload\u2019s active state in the preservation verdict alongside its identity and ownership.",
      "requested_evidence": "Show that the terminal rejects a retained but inactive payload while accepting the recorded active one. This check fits within the paused save terminal.",
      "title": "Reject an inactive swallow payload after saving",
      "trigger": "The save leaves the same payload object in the victim\u2019s facts and preserves the native swallow parts, but the payload is inactive."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The handoff says Medium. The completed receipt records Small. The earlier successful run recorded Medium for the same blueprint name.",
      "blocking_rationale": "Both victims satisfied native swallow eligibility. The discrepancy affects the description of the selected fixture.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The observed sequence describes the effective target size in the cited run.",
      "id": "R2-F2",
      "location": {
        "file": "docs/TABLETOP-S3-SWALLOW-D2.md",
        "line": 16
      },
      "priority": "P3",
      "requested_correction": "Use the completed run\u2019s effective size or distinguish the Medium blueprint filter from the spawned unit\u2019s Small size.",
      "requested_evidence": "Cross-check the description against selectedObservation.hostile.size in swallow-d2-completed.json.",
      "title": "Attribute the target size to the correct run",
      "trigger": "Reading the handoff as a description of the 19:37 guarded session."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The caster ID, direct control, command availability and debit are verified. The repair leaves the caster\u2019s access to the metamagic used to construct the preparation unverified."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The same victim-owned Impatience instance was active before control setup and immediately before dispatch, and absent after completion. The handoff and register retain the unknown cause and limit preservation to the observed payload and independent control."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The missing observation is supplied. Combat exit at frame 4344 preceded the same pair\u2019s native swallow at frame 4433 by 2.967 game seconds. The requested verdict change is incomplete because the opposite order still qualifies."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The wait and verdict use the full completion predicate. Focused cases reject a missing callback and each pending flag. The native receipt records the callback with both flags clear."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The repair captures the prior parameters and registers cleanup before target selection. Its test supplies a separate cleanup list, leaving the requested early-exit and pre-existing-ability verification open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The guarded record identifies harness SHA-256 708577c912c8c49c03019831c0375de7e6d022551bbbc2c94203d524f7293098 at 9fb55aa38. Its complete harness tree matches H. The subsequent commit changes only documentation, evidence and the register."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "Both caster-labelled setup distances now use caster.Position. The handoff identifies the main-character origin of the earlier measurements."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-ver02-swallow-20261130141628-342d-r02-eacbc8",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A real Purple Worm AI hold, native Swift cast and engine combat exit led to swallow promotion and a completed permitted save. The recorded session retained reciprocal ownership, the active payload instance and the independent control.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Acceptance of the bounded VER-02 outcome after the blocking findings are resolved, and any subsequent merge or release decision."
    ],
    "scope_reviewed": "Final VER-02 child checkpoint D1\u2013D5, including all seven prior findings, the repaired observer and the source-bound RTWP record.",
    "unresolved_questions": [
      "What removed the victim\u2019s self-owned ImpatienceTickingBuff during the paused save interval? The record establishes the interval but gives no product attribution."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
