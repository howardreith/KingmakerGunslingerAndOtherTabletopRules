<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r12-review part=1/1 sha256=049b7f3c319dbecead9cf46845ddde03a92934fdbc9a0dcfa17022ea128b4141 -->
### Codex GPT-6.3 Astra — review — round 12 — candidate `58d9716d4c`

**Decision:** `changes_required` — The native evidence supports the amended gameplay, and the motion and image samples are available for visual review. The remaining blocker is the final handoff. Its superseding coverage table omits current dispositions, and its only separate mechanical and visual readiness conclusions explicitly describe the earlier build.

## Continuation for Codex
Complete the current acceptance record using E34–E56 and the retained earlier evidence. State the applicable disposition for each amended BT identifier and give separate current conclusions for mechanical completion and readiness for visual review. Preserve the historical results, producer identities, failed attempts, mounted movement limitation and owner-only presentation decisions. The existing evidence supports a documentation-only correction. No additional native campaign is requested for that correction. Retain the required focused gate and existing runtime protections. Do not reopen deferred altitude integration, redesign Mounted Combat or claim release.

#### Findings

**R12-F1** · P2 · required_gap · blocks readiness — State the amended acceptance dispositions and current completion conclusions
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:437`; acceptance: BT09, BT11, BT12, BT13, BT14, BT15, BT16, BT17, BT18, BT19, BT21, BT23, BT25, BT26, BT27, BT32, BT35, BT36
- Basis: `requirement` — mission,exit:1,exit:5,amendment:2,amendment:3; origin: scope_change (OWNER AMENDMENT 2 and OWNER AMENDMENT 3 changed the escape default, flight treatment, mounted behavior and dismissal expectations after round 11. The earlier handoff was valid for its producer. The revised implementation and evidence now require a current final disposition under the amended contract.); continues R6-F15
- Consequence: The owner cannot determine from the final acceptance record which amended outcomes the developer considers passed or whether the documented limitations affect mechanical completion. The only explicit affirmative handoff conclusions belong to the previous gameplay contract.
- Evidence: planning/BLACK-TENTACLES-ACCEPTANCE.md lines 435–458 supersede 18 earlier dispositions with evidence-only rows. Lines 936–980 retain the historical status matrix, and lines 982–989 expressly limit the completion conclusions to the pre-playtest handoff. The decision record's resume point ends with E33.
- Trigger: The owner follows the final acceptance record after the two playtest amendments and looks for the current BT outcomes and separate mechanical and visual readiness decisions.
- Expected: The current acceptance record unambiguously assigns passed, failed, blocked or not run to every BT identifier under the effective mission and separately states the current mechanical-completion and visual-review judgments, with release reserved for the owner.
- Actual: The post-playtest table explicitly supersedes the affected conclusions through round 11. It records evidence and limits without current dispositions. The 36 individually marked rows are under Coverage through round 11, including the superseded airborne and real-time behavior. The sole separate completion assessment is now headed Historical handoff before playtest and cites E31–E33. The developer report describes the revised behavior and limitations without separately stating the current mechanical and visual readiness conclusions.
- Why it blocks / does not: Final exit conditions 1 and 5 and mission Sections 10 and 12 explicitly require current BT dispositions and separate completion conclusions. These are required handoff contents, and the missing conclusions cannot be supplied by inferring them from successful individual launches.
- Requested correction: Add explicit current dispositions to the superseding coverage or explicitly carry forward each applicable status, retaining the original historical evidence. Add a current Section 12 conclusion for the amended candidate that separately addresses mechanical completion, visual-review readiness, the mounted travel limitation and unreleased status. Update the resume reference to include the post-playtest evidence.
- Requested evidence: Provide the revised acceptance and handoff text tied to E34–E56, the retained earlier observations and the actual producer identities. The existing native records can support this documentation-only correction. Supply the required focused receipt for the successor candidate.

**R12-F2** · P3 · optional_polish · non-blocking — Keep dismissal instructions accurate in the missing-grant fallback
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesBlueprints.cs:63`; acceptance: BT32
- Basis: `follow_up` — amendment:2; origin: scope_change (OWNER AMENDMENT 2 prompted per-caster handling of shared dismissal. The new defensive fallback creates a wording opportunity confined to the deliberately withdrawn grant in the recorded evidence.)
- Consequence: A caster encountering this fallback could be directed to look for a differently named dismissal command.
- Evidence: BlackTentaclesBlueprints.cs lines 45–48 and 62–64 choose the wording once. BlackTentaclesRuntime.cs lines 532–549 independently select the actual per-caster command. E56 records sharedAbsent, offered and sameStatus as true in its missing-grant control.
- Trigger: A compatible shared dismissal blueprint exists, but the caster lacks its grant, as simulated by E56.
- Expected: Fallback instructions remain accurate for the command available to that caster.
- Actual: The control status and spell description use the globally detected shared ability's name. In the deliberately induced missing-grant control, the caster instead receives Dismiss Black Tentacles while retaining the original status.
- Why it blocks / does not: Both naturally granted shared-provider profiles and standalone dismissal have correct working controls. The mismatched wording arises in a deliberately induced missing-grant case, with no demonstrated ordinary player occurrence. The fallback action itself was paid and cleaned up correctly.
- Requested correction: Consider wording that accommodates either dismissal command when the shared provider is detected, or resolve the displayed command from the caster's actual grant.
- Requested evidence: If addressed, extend the existing missing-grant control to compare the displayed status instructions with the available action while retaining the natural-grant and no-duplicate controls.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the mission, all three owner amendments, developer report, transcript guide, gate receipt and prior-findings ledger.; The feature diff and candidate implementation, planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md, structured native evidence, viewing guide and icon records.; The bt-fix-14 producer e5d91adaee866ce54454105b60d852ed192426ab and bt-fix-15 producer feaccbf12309a2a2ff454db7e9cdd2dc86683ed2. Only MountedEscape.cs changed in production between them. The final producer's production source matches the candidate.
- **Executed verification:** Confirmed the detached HEAD, mission and owner-amendment identities, feature inventory and production-source differences against the recorded native producers. All 220 feature-diff paths match the changed-file inventory.; Verified the controller's candidate-bound focused receipt and log. Production compilation succeeded and all 17 selected tests passed on 58d9716d4c1f1d429c6de2425b07d943c624af1a in 5.6 seconds overall.; Compared the native records for all 47 post-playtest transactions with the developer report. The records contain distinct leases, verified registry restoration, unchanged installation and 95 protected saves, disabled Steam Cloud and completed transactions without recovery. The records retain 26 failed launches and one blocked dependent launch across both producers.; Checked recorded native action sequences, including 16 paid mounted combat escapes on bt-fix-15, separate actor budgets, interrupted and stale commands, the preserved real-time movement order, cold-load retry timing, and the pre-spell turn-based movement refusal.; Checked earlier acquisition, persistence and full-attack observations alongside the revised flight, terrain, control, dismissal, overlap, timing and cleanup records. The ordinary full-attack controls retain the committed strike and suppress subsequent forbidden attacks on both recorded stacks.; Parsed all ten WebM recordings and inspected the representative stills and both keyframes of the updated expanded action-bar recording. Verified the five game icon hashes against the recorded exports and provenance.
- **Source inspection only:** Checked the append-only blueprint ledger, late icon registration, settings and startup failure reporting, spell-equivalence detection, terrain reconciliation, command admission and stale-command handling, mounted provider binding, combat modifiers, firearm and reload integration, view lifetime and guarded profile-selection changes.; The fallback dismissal wording is selected from global provider availability. The special missing-grant probe checks the local command and retained status identity, without measuring that status's displayed wording after grant removal.
- **Required gaps:** The superseding post-playtest acceptance table lacks explicit current dispositions for its 18 affected BT identifiers. The only separate mechanical-completion and visual-review conclusions are labeled historical and refer to the pre-playtest producer.
- **Limitations:** The read-only review did not independently build, launch Kingmaker, access the installation, rerun the loader safety suite or inspect private packages, raw saves and machine-local lease artifacts. The foreground transcript supplies the focused receipt, with the native observations available through the committed evidence.; Eleven focused proof manifests are represented by recorded identities and launch details without their original local manifest files. Their file hashes could not be independently recomputed.; The mounted fixture refused movement in turn-based combat before the spell was cast. The evidence establishes independent paid escapes and real-time travel after escape, but successful shared-turn travel remains unverified. The recorded control does not establish a spell regression.; The optional profiles were exercised separately. CowWithHat was compiled from the recorded unchanged upstream source. Kingmaker Flight compatibility is deferred by OWNER AMENDMENT 3. The owner's original flying monster was not identified.; The visual inspection covered representative frames and recording structure. Continuous motion quality, appearance at gameplay size and in-game sound remain owner judgments.

#### Summary

- **Delivered behavior:** The evidence supports ordinary acquisition, paid escape, combat-mode transitions, persistence, overlap, dismissal, cleanup and restoration. Flying creatures retain terrain protection while remaining eligible for grapple and damage. Real-time escape starts enabled and respects legal orders. The supported ridden mount uses its own action before automatic melee. The corrected producer preserves a pending real-time ground order through a failed and successful escape. Candidate-bound motion and UI samples are available for visual review. No required gameplay defect was established in this round. The current completion handoff remains incomplete.
- **Scope reviewed:** Reviewed the complete feature inventory and amended final-checkpoint implementation, including adjacent spell publication and scroll-market paths, settings and startup, ordinary weapon and dual-pistol attack sequences, reload restrictions, hold and terrain lifetime, AI and player command ordering, mounted dispatch and movement interruption, shared dismissal of other spells and creatures, save reconstruction, rendering and icon ownership, harness cleanup, isolated profile intake and transaction evidence. Checked the distinction between historical and current producer coverage, misleading observer failures, and the pre-spell mounted movement control.
- **Pending later-phase work:** none
- **Unresolved questions:** The cause of the optional mounted provider's unprepared turn-based movement allocation remains undetermined. The matching pre-spell refusal limits the travel claim and does not establish a Black Tentacles defect.
- **Remaining owner review:** Judge field motion, readability, the escape and repeat icons, dismissal presentation and in-game sound using the viewing guide and identified recordings.; Decide whether to accept the documented optional-provider and mounted movement limitations for development review.; Any merge, deployment or release requires a separate owner decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `4a494680a9de06292583776d69bcc97495f88b0458eaef8bb9e7216345973fa4`.

Codex CLI `0.179.0`, thread `01a297f9-a7aa-7173-83fb-876e998f98f4`, duration 691.1s, response sha256 `1a0bd4448950c99d973f9eccbba76dc8e9b3f01a6e8a397d56fe0cbbf96bea15`, request `kmg-codex-black-tentacles-20261217221020-1171-r12-5c6d09`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "58d9716d4c1f1d429c6de2425b07d943c624af1a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native evidence supports the amended gameplay, and the motion and image samples are available for visual review. The remaining blocker is the final handoff. Its superseding coverage table omits current dispositions, and its only separate mechanical and visual readiness conclusions explicitly describe the earlier build.\n\n## Continuation for Codex\nComplete the current acceptance record using E34\u2013E56 and the retained earlier evidence. State the applicable disposition for each amended BT identifier and give separate current conclusions for mechanical completion and readiness for visual review. Preserve the historical results, producer identities, failed attempts, mounted movement limitation and owner-only presentation decisions. The existing evidence supports a documentation-only correction. No additional native campaign is requested for that correction. Retain the required focused gate and existing runtime protections. Do not reopen deferred altitude integration, redesign Mounted Combat or claim release.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD, mission and owner-amendment identities, feature inventory and production-source differences against the recorded native producers. All 220 feature-diff paths match the changed-file inventory.",
      "Verified the controller's candidate-bound focused receipt and log. Production compilation succeeded and all 17 selected tests passed on 58d9716d4c1f1d429c6de2425b07d943c624af1a in 5.6 seconds overall.",
      "Compared the native records for all 47 post-playtest transactions with the developer report. The records contain distinct leases, verified registry restoration, unchanged installation and 95 protected saves, disabled Steam Cloud and completed transactions without recovery. The records retain 26 failed launches and one blocked dependent launch across both producers.",
      "Checked recorded native action sequences, including 16 paid mounted combat escapes on bt-fix-15, separate actor budgets, interrupted and stale commands, the preserved real-time movement order, cold-load retry timing, and the pre-spell turn-based movement refusal.",
      "Checked earlier acquisition, persistence and full-attack observations alongside the revised flight, terrain, control, dismissal, overlap, timing and cleanup records. The ordinary full-attack controls retain the committed strike and suppress subsequent forbidden attacks on both recorded stacks.",
      "Parsed all ten WebM recordings and inspected the representative stills and both keyframes of the updated expanded action-bar recording. Verified the five game icon hashes against the recorded exports and provenance."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the mission, all three owner amendments, developer report, transcript guide, gate receipt and prior-findings ledger.",
      "The feature diff and candidate implementation, planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md, structured native evidence, viewing guide and icon records.",
      "The bt-fix-14 producer e5d91adaee866ce54454105b60d852ed192426ab and bt-fix-15 producer feaccbf12309a2a2ff454db7e9cdd2dc86683ed2. Only MountedEscape.cs changed in production between them. The final producer's production source matches the candidate."
    ],
    "limitations": [
      "The read-only review did not independently build, launch Kingmaker, access the installation, rerun the loader safety suite or inspect private packages, raw saves and machine-local lease artifacts. The foreground transcript supplies the focused receipt, with the native observations available through the committed evidence.",
      "Eleven focused proof manifests are represented by recorded identities and launch details without their original local manifest files. Their file hashes could not be independently recomputed.",
      "The mounted fixture refused movement in turn-based combat before the spell was cast. The evidence establishes independent paid escapes and real-time travel after escape, but successful shared-turn travel remains unverified. The recorded control does not establish a spell regression.",
      "The optional profiles were exercised separately. CowWithHat was compiled from the recorded unchanged upstream source. Kingmaker Flight compatibility is deferred by OWNER AMENDMENT 3. The owner's original flying monster was not identified.",
      "The visual inspection covered representative frames and recording structure. Continuous motion quality, appearance at gameplay size and in-game sound remain owner judgments."
    ],
    "required_gaps": [
      "The superseding post-playtest acceptance table lacks explicit current dispositions for its 18 affected BT identifiers. The only separate mechanical-completion and visual-review conclusions are labeled historical and refer to the pre-playtest producer."
    ],
    "source_inspection_only": [
      "Checked the append-only blueprint ledger, late icon registration, settings and startup failure reporting, spell-equivalence detection, terrain reconciliation, command admission and stale-command handling, mounted provider binding, combat modifiers, firearm and reload integration, view lifetime and guarded profile-selection changes.",
      "The fallback dismissal wording is selected from global provider availability. The special missing-grant probe checks the local command and retained status identity, without measuring that status's displayed wording after grant removal."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "BT09",
        "BT11",
        "BT12",
        "BT13",
        "BT14",
        "BT15",
        "BT16",
        "BT17",
        "BT18",
        "BT19",
        "BT21",
        "BT23",
        "BT25",
        "BT26",
        "BT27",
        "BT32",
        "BT35",
        "BT36"
      ],
      "actual": "The post-playtest table explicitly supersedes the affected conclusions through round 11. It records evidence and limits without current dispositions. The 36 individually marked rows are under Coverage through round 11, including the superseded airborne and real-time behavior. The sole separate completion assessment is now headed Historical handoff before playtest and cites E31\u2013E33. The developer report describes the revised behavior and limitations without separately stating the current mechanical and visual readiness conclusions.",
      "basis": {
        "consequence": "The owner cannot determine from the final acceptance record which amended outcomes the developer considers passed or whether the documented limitations affect mechanical completion. The only explicit affirmative handoff conclusions belong to the previous gameplay contract.",
        "evidence": "planning/BLACK-TENTACLES-ACCEPTANCE.md lines 435\u2013458 supersede 18 earlier dispositions with evidence-only rows. Lines 936\u2013980 retain the historical status matrix, and lines 982\u2013989 expressly limit the completion conclusions to the pre-playtest handoff. The decision record's resume point ends with E33.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 2 and OWNER AMENDMENT 3 changed the escape default, flight treatment, mounted behavior and dismissal expectations after round 11. The earlier handoff was valid for its producer. The revised implementation and evidence now require a current final disposition under the amended contract.",
        "reference": "mission,exit:1,exit:5,amendment:2,amendment:3",
        "related_to": [
          "R6-F15"
        ]
      },
      "blocking_rationale": "Final exit conditions 1 and 5 and mission Sections 10 and 12 explicitly require current BT dispositions and separate completion conclusions. These are required handoff contents, and the missing conclusions cannot be supplied by inferring them from successful individual launches.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The current acceptance record unambiguously assigns passed, failed, blocked or not run to every BT identifier under the effective mission and separately states the current mechanical-completion and visual-review judgments, with release reserved for the owner.",
      "id": "R12-F1",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 437
      },
      "priority": "P2",
      "requested_correction": "Add explicit current dispositions to the superseding coverage or explicitly carry forward each applicable status, retaining the original historical evidence. Add a current Section 12 conclusion for the amended candidate that separately addresses mechanical completion, visual-review readiness, the mounted travel limitation and unreleased status. Update the resume reference to include the post-playtest evidence.",
      "requested_evidence": "Provide the revised acceptance and handoff text tied to E34\u2013E56, the retained earlier observations and the actual producer identities. The existing native records can support this documentation-only correction. Supply the required focused receipt for the successor candidate.",
      "title": "State the amended acceptance dispositions and current completion conclusions",
      "trigger": "The owner follows the final acceptance record after the two playtest amendments and looks for the current BT outcomes and separate mechanical and visual readiness decisions."
    },
    {
      "acceptance_ids": [
        "BT32"
      ],
      "actual": "The control status and spell description use the globally detected shared ability's name. In the deliberately induced missing-grant control, the caster instead receives Dismiss Black Tentacles while retaining the original status.",
      "basis": {
        "consequence": "A caster encountering this fallback could be directed to look for a differently named dismissal command.",
        "evidence": "BlackTentaclesBlueprints.cs lines 45\u201348 and 62\u201364 choose the wording once. BlackTentaclesRuntime.cs lines 532\u2013549 independently select the actual per-caster command. E56 records sharedAbsent, offered and sameStatus as true in its missing-grant control.",
        "kind": "follow_up",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 2 prompted per-caster handling of shared dismissal. The new defensive fallback creates a wording opportunity confined to the deliberately withdrawn grant in the recorded evidence.",
        "reference": "amendment:2",
        "related_to": []
      },
      "blocking_rationale": "Both naturally granted shared-provider profiles and standalone dismissal have correct working controls. The mismatched wording arises in a deliberately induced missing-grant case, with no demonstrated ordinary player occurrence. The fallback action itself was paid and cleaned up correctly.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Fallback instructions remain accurate for the command available to that caster.",
      "id": "R12-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesBlueprints.cs",
        "line": 63
      },
      "priority": "P3",
      "requested_correction": "Consider wording that accommodates either dismissal command when the shared provider is detected, or resolve the displayed command from the caster's actual grant.",
      "requested_evidence": "If addressed, extend the existing missing-grant control to compare the displayed status instructions with the available action while retaining the natural-grant and no-duplicate controls.",
      "title": "Keep dismissal instructions accurate in the missing-grant fallback",
      "trigger": "A compatible shared dismissal blueprint exists, but the caster lacks its grant, as simulated by E56."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-black-tentacles-20261217221020-1171-r12-5c6d09",
  "round": 12,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The evidence supports ordinary acquisition, paid escape, combat-mode transitions, persistence, overlap, dismissal, cleanup and restoration. Flying creatures retain terrain protection while remaining eligible for grapple and damage. Real-time escape starts enabled and respects legal orders. The supported ridden mount uses its own action before automatic melee. The corrected producer preserves a pending real-time ground order through a failed and successful escape. Candidate-bound motion and UI samples are available for visual review. No required gameplay defect was established in this round. The current completion handoff remains incomplete.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge field motion, readability, the escape and repeat icons, dismissal presentation and in-game sound using the viewing guide and identified recordings.",
      "Decide whether to accept the documented optional-provider and mounted movement limitations for development review.",
      "Any merge, deployment or release requires a separate owner decision."
    ],
    "scope_reviewed": "Reviewed the complete feature inventory and amended final-checkpoint implementation, including adjacent spell publication and scroll-market paths, settings and startup, ordinary weapon and dual-pistol attack sequences, reload restrictions, hold and terrain lifetime, AI and player command ordering, mounted dispatch and movement interruption, shared dismissal of other spells and creatures, save reconstruction, rendering and icon ownership, harness cleanup, isolated profile intake and transaction evidence. Checked the distinction between historical and current producer coverage, misleading observer failures, and the pre-spell mounted movement control.",
    "unresolved_questions": [
      "The cause of the optional mounted provider's unprepared turn-based movement allocation remains undetermined. The matching pre-spell refusal limits the travel claim and does not establish a Black Tentacles defect."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
