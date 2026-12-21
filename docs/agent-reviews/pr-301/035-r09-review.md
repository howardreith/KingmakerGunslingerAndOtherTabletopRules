<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r09-review part=1/1 sha256=f44781174a9df38cad84c666f3564ca81e07e324cdbb565ebcbbfb928494138a -->
### Codex GPT-6.3 Astra — review — round 9 — candidate `eabd1bb4e0`

**Decision:** `changes_required` — Both round-eight findings are fixed. The amended sword controls, publication checks and startup diagnostics are supported by the submitted evidence. One BT09 defect remains. Dual-pistol preparation can select a fresh off-hand strike after the new live-hold check has already accepted a primary slot.

Continuation for Codex
Resolve R9-F1 on the existing draft. Ensure the hand ultimately selected for an unstarted attack satisfies the live hold restrictions, including when firearm preparation skips an unavailable shot. Preserve already committed swings, legal remaining attacks, their scheduling and the original payment. Obtain a focused native comparison of the four-shot dual-pistol sequence with and without a grab after the first shot. Record the command, hand changes, actual weapon events, ammunition, payment and continuous hold. If the engine already prevents this path, demonstrate the mechanism with those observations. Bind any production correction to fresh affected-path evidence and the required focused gate, retain the existing failure records and use the guarded disposable runtime and restoration procedures. Preserve the archived review and keep the PR in draft. Visual review can proceed independently.

#### Findings

**R9-F1** · P2 · defect · blocks readiness — Recheck the held hand when dual-pistol preparation skips an empty primary
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs:534`; acceptance: BT09, BT36
- Basis: `requirement` — amendment:1,mission; origin: scope_change (OWNER AMENDMENT 1 explicitly requires live enforcement between strikes of an ordinary full attack, including refusal of fresh manufactured off-hand strikes alongside the primary. The new repair checks the initial selection but misses a subsequent selection by the existing firearm integration.)
- Consequence: A creature already caught after firing its primary weapon can start a fresh second-weapon attack while held, potentially consuming the secondary round and dealing prohibited damage.
- Evidence: BlackTentaclesControl.cs:173-179 and 525-546 validate the current slot and advance past forbidden ones. ModContext.cs:173-177 and DualFirearmAttackRuntime.cs:132-144 establish the additional start prefix. DualFirearmAttackRuntime.cs:787-800, 1024-1075 and 1176-1194 allow a skip and a different ready hand in one call. FirearmReloadHands.cs:20 blocks reloading while held. DualFirearmAttackRuntime.cs:288-307 and 939-969 contain no equivalent live-grapple hand check. The supported main/off/main/off plan is documented in docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:94. E19 and E20 use swords for the paired case, while E21 exercises separate firearm orders and reload controls.
- Trigger: Start a legal four-shot dual-pistol full attack with Improved Two-Weapon Fighting, loaded pistols and available free reloads. A second caster grabs the attacker after the first primary shot. The new patch skips the first secondary and waits for the next primary. That primary is now empty, the hold prevents reloading, and the second secondary is still loaded.
- Expected: Every newly started strike must satisfy the live hold restrictions after any selection or skip. A completed primary establishes the primary hand for the sequence. An already committed strike may finish, and remaining legal strikes retain their timing and cost.
- Actual: BlackTentaclesAttackStartPatch runs at Priority.First and accepts the pending primary slot. The later DualFirearmAttackRuntime.BeforeStartAttack prefix can advance m_AttackIndex again within that same invocation. When the primary pistol is empty and the hold forbids reloading, Prepare skips it and can return Ready for the still-loaded secondary pistol. The selected hand receives no further Black Tentacles check before native startup. The firearm HeldFor check concerns misfire and order suppression.
- Why it blocks / does not: This is a supported ordinary full-attack sequence in the same product. The remaining path violates the amended live restriction and makes the unconditional BT09 pass and mechanical-completion claim premature.
- Requested correction: Enforce the held-hand decision on the final pending strike, including any strike selected by dual-firearm preparation after skipping another slot. Preserve committed attacks, valid one-handed continuations and single payment. Update the acceptance and handoff claims to match the verified behavior.
- Requested evidence: Use a guarded real-time native control with two initially loaded pistols and a legal four-shot main/off/main/off plan. Catch the stationary attacker after the first nonmisfiring primary weapon event and before the first secondary starts. Record the same command, attack indices, hand and animation starts, actual RuleAttackWithWeapon events, continuous hold, target viability and reach, chamber and reload accounting, and action payment. Show that no fresh secondary starts or fires, its round remains loaded, and no extra payment occurs. Compare with the free control and retain affected sword and committed-windup coverage. Provide build identities, focused results and verified restoration.

#### Prior finding assessments

- **R8-F1** — `fix_verified` — BlackTentaclesControl.cs:188-190 now refers to the native free, held and queued firearm controls. The obsolete claim about an automatic classification test is gone. E17 and E21 contain the referenced controls.
- **R8-F2** — `fix_verified` — The BT35 row at planning/BLACK-TENTACLES-ACCEPTANCE.md:332 reports two cached textures and zero meshes, materials, objects and views after both three and eight casts. These figures match E08 play.json:423-436 and the reusable texture ownership in BlackTentaclesView.cs.

#### Evidence assessment

- **Inspected:** Controller mission, OWNER AMENDMENT 1, developer report, transcript guide, prior ledger, feature diff, changed-file inventory and applicable repository instructions.; Black Tentacles production implementation, adjacent firearm and feature-module callers, domain tests, native observer harness, guarded session manifests, planning records, player documentation and E01–E21 evidence.; Production source continuity from feb54c03fe741723e62e76c66cbe18da27073a62 to the candidate. The intervening changes are documentation, planning and evidence. E19–E21 identify package 0677d04bed6d91b21367d881094d4d558a4e91e2ace7b2b9bc94ff428f818276 and DLL ee63d867159692ea58baed6345ba6f65cafbce03d0c952cc762a60fa4d63beb6.; All 36 acceptance dispositions and the separate mechanical, visual-review and release conclusions in the handoff.
- **Executed verification:** Verified the controller-owned focused receipt and log SHA-256 57964046df84ddcb490d7565a205fd194faa62ca5cc6b31dd22a39efa4e93894 at eabd1bb4e0e61df993239c009fb1d28e53033243. Invoke-KmgGate.ps1 -Filter black-tentacles completed in 23.9 seconds with production compilation and 17/17 selected tests passing.; Checked the E15–E21 session records against their manifests, producer identities and restoration fields. All seven transactions report verified restoration and completed leases, including the retained E15 and E18 gameplay failures.; Inspected E19 and E20 native timelines for all eight attack cases on each configuration. The requested greatsword, paired-sword, longsword and committed-swing controls show matching commands, continuous holds, actual weapon events, corrected modifiers and single payment.; Checked E21 native publication, existing-hold, firearm, reload and turn-based observations. Removal-only and creature-fact controls retain publication. Applied restraint and reachable positive-grant controls suppress it. The recorded formatter checks also distinguish terminal startup failures from loading.; Checked the earlier structured observations covering acquisition, combat modes, pause, paid escape, persistence, overlap, dismissal, protection interactions, market purchases and cleanup. The restoration history contains 141 attempts, including 17 on the earlier bt-fix-8 producer.; Matched all nine committed WebM files to their Git blob identities and inspected their encoded frame blocks and durations. Inspected the ten-image stills sheet and checked the affected icon exports.
- **Source inspection only:** The dual-pistol attack-index change after BlackTentaclesAttackStartPatch is a supported source-level failure path. Its resulting in-game shot has not been observed in this candidate's submitted native evidence.; Inspected the live hand-selection rules, Harmony installation order, dual-firearm planning and continuation, reload-hand restrictions, shot withholding, committed-action checks and the adjacent two-weapon penalty patches.; Inspected the publication graph, restraint application traversal, module startup state and settings label wiring, plus the unchanged persistence and visual ownership paths.
- **Required gaps:** BT09 remains unresolved for an ordinary dual-pistol full attack whose pending primary shot becomes unavailable during a hold and whose preparation advances to a loaded secondary slot. The submitted sword and firearm controls do not exercise that transition.
- **Limitations:** The read-only review did not execute builds or Kingmaker, inspect the live installation, rehash private packages or independently inspect raw lease and registry captures. Native conclusions rely on the submitted structured observations.; The foreground session transcript is withheld. The controller receipt confirms the required gate. The additional reported firearm domain run lacks an independently available execution log.; The silent films belong to bt-fix-8 and cover unchanged presentation paths. I verified their containers, frame data and identities and inspected the stills without independently decoding the films.; The startup failure cases exercise the compiled formatter with supplied failure states. Actual Kingmaker Flight and Mounted Combat integrations and sound remain outside the demonstrated coverage.

#### Summary

- **Delivered behavior:** The candidate implements the spell, paid escape, persistence, overlap, dismissal, acquisition, settings and visual presentation. The amended sword scenarios pass on standalone and owner-stack builds, and the requested publication and startup corrections are supported. Mechanical completion remains open for the dual-pistol continuation. The identified media is ready for owner visual review. No release is claimed.
- **Scope reviewed:** Final Phases 0–4 and Section 12 handoff across BT01–BT36, including OWNER AMENDMENT 1 and both pending findings. Adjacent paths inspected include UnitAttack creation, start and action, dual-firearm planning and continuation, reload and shot withholding, two-weapon penalties with Call of the Wild, AI and queued commands, spell publication and settings, scroll and vendor access, save reconstruction, overlap, ground and flight eligibility, shared dismissal, visual ownership, native observers and restoration records.
- **Pending later-phase work:** none
- **Unresolved questions:** Does the native four-shot dual-pistol sequence expose the unchecked secondary selection identified in R9-F1, or is there an independently demonstrable engine safeguard?
- **Remaining owner review:** Judge the in-game motion, dark-scene contrast, action-bar repeat emblem and other presentation details at playing size.; Listen to the in-game sound cues.; Consider the disclosed optional-mod compatibility limits and make any eventual merge or release decision separately.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `8a280181af59a43751b9de700ca05d3728ffabff0ef470ea256f9ff433f8bd91`.

Codex CLI `0.179.0`, thread `01a29539-b3e5-7e21-b4bf-02ed5ac269c1`, duration 498.5s, response sha256 `d3e3e3cd99c6bf09f75c8c782e5d1646fdd20084030750e1d705ec63c052bafe`, request `kmg-codex-black-tentacles-20261217221020-1171-r09-032b34`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "eabd1bb4e0e61df993239c009fb1d28e53033243",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Both round-eight findings are fixed. The amended sword controls, publication checks and startup diagnostics are supported by the submitted evidence. One BT09 defect remains. Dual-pistol preparation can select a fresh off-hand strike after the new live-hold check has already accepted a primary slot.\n\nContinuation for Codex\nResolve R9-F1 on the existing draft. Ensure the hand ultimately selected for an unstarted attack satisfies the live hold restrictions, including when firearm preparation skips an unavailable shot. Preserve already committed swings, legal remaining attacks, their scheduling and the original payment. Obtain a focused native comparison of the four-shot dual-pistol sequence with and without a grab after the first shot. Record the command, hand changes, actual weapon events, ammunition, payment and continuous hold. If the engine already prevents this path, demonstrate the mechanism with those observations. Bind any production correction to fresh affected-path evidence and the required focused gate, retain the existing failure records and use the guarded disposable runtime and restoration procedures. Preserve the archived review and keep the PR in draft. Visual review can proceed independently.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller-owned focused receipt and log SHA-256 57964046df84ddcb490d7565a205fd194faa62ca5cc6b31dd22a39efa4e93894 at eabd1bb4e0e61df993239c009fb1d28e53033243. Invoke-KmgGate.ps1 -Filter black-tentacles completed in 23.9 seconds with production compilation and 17/17 selected tests passing.",
      "Checked the E15\u2013E21 session records against their manifests, producer identities and restoration fields. All seven transactions report verified restoration and completed leases, including the retained E15 and E18 gameplay failures.",
      "Inspected E19 and E20 native timelines for all eight attack cases on each configuration. The requested greatsword, paired-sword, longsword and committed-swing controls show matching commands, continuous holds, actual weapon events, corrected modifiers and single payment.",
      "Checked E21 native publication, existing-hold, firearm, reload and turn-based observations. Removal-only and creature-fact controls retain publication. Applied restraint and reachable positive-grant controls suppress it. The recorded formatter checks also distinguish terminal startup failures from loading.",
      "Checked the earlier structured observations covering acquisition, combat modes, pause, paid escape, persistence, overlap, dismissal, protection interactions, market purchases and cleanup. The restoration history contains 141 attempts, including 17 on the earlier bt-fix-8 producer.",
      "Matched all nine committed WebM files to their Git blob identities and inspected their encoded frame blocks and durations. Inspected the ten-image stills sheet and checked the affected icon exports."
    ],
    "inspected": [
      "Controller mission, OWNER AMENDMENT 1, developer report, transcript guide, prior ledger, feature diff, changed-file inventory and applicable repository instructions.",
      "Black Tentacles production implementation, adjacent firearm and feature-module callers, domain tests, native observer harness, guarded session manifests, planning records, player documentation and E01\u2013E21 evidence.",
      "Production source continuity from feb54c03fe741723e62e76c66cbe18da27073a62 to the candidate. The intervening changes are documentation, planning and evidence. E19\u2013E21 identify package 0677d04bed6d91b21367d881094d4d558a4e91e2ace7b2b9bc94ff428f818276 and DLL ee63d867159692ea58baed6345ba6f65cafbce03d0c952cc762a60fa4d63beb6.",
      "All 36 acceptance dispositions and the separate mechanical, visual-review and release conclusions in the handoff."
    ],
    "limitations": [
      "The read-only review did not execute builds or Kingmaker, inspect the live installation, rehash private packages or independently inspect raw lease and registry captures. Native conclusions rely on the submitted structured observations.",
      "The foreground session transcript is withheld. The controller receipt confirms the required gate. The additional reported firearm domain run lacks an independently available execution log.",
      "The silent films belong to bt-fix-8 and cover unchanged presentation paths. I verified their containers, frame data and identities and inspected the stills without independently decoding the films.",
      "The startup failure cases exercise the compiled formatter with supplied failure states. Actual Kingmaker Flight and Mounted Combat integrations and sound remain outside the demonstrated coverage."
    ],
    "required_gaps": [
      "BT09 remains unresolved for an ordinary dual-pistol full attack whose pending primary shot becomes unavailable during a hold and whose preparation advances to a loaded secondary slot. The submitted sword and firearm controls do not exercise that transition."
    ],
    "source_inspection_only": [
      "The dual-pistol attack-index change after BlackTentaclesAttackStartPatch is a supported source-level failure path. Its resulting in-game shot has not been observed in this candidate's submitted native evidence.",
      "Inspected the live hand-selection rules, Harmony installation order, dual-firearm planning and continuation, reload-hand restrictions, shot withholding, committed-action checks and the adjacent two-weapon penalty patches.",
      "Inspected the publication graph, restraint application traversal, module startup state and settings label wiring, plus the unchanged persistence and visual ownership paths."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "BT09",
        "BT36"
      ],
      "actual": "BlackTentaclesAttackStartPatch runs at Priority.First and accepts the pending primary slot. The later DualFirearmAttackRuntime.BeforeStartAttack prefix can advance m_AttackIndex again within that same invocation. When the primary pistol is empty and the hold forbids reloading, Prepare skips it and can return Ready for the still-loaded secondary pistol. The selected hand receives no further Black Tentacles check before native startup. The firearm HeldFor check concerns misfire and order suppression.",
      "basis": {
        "consequence": "A creature already caught after firing its primary weapon can start a fresh second-weapon attack while held, potentially consuming the secondary round and dealing prohibited damage.",
        "evidence": "BlackTentaclesControl.cs:173-179 and 525-546 validate the current slot and advance past forbidden ones. ModContext.cs:173-177 and DualFirearmAttackRuntime.cs:132-144 establish the additional start prefix. DualFirearmAttackRuntime.cs:787-800, 1024-1075 and 1176-1194 allow a skip and a different ready hand in one call. FirearmReloadHands.cs:20 blocks reloading while held. DualFirearmAttackRuntime.cs:288-307 and 939-969 contain no equivalent live-grapple hand check. The supported main/off/main/off plan is documented in docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:94. E19 and E20 use swords for the paired case, while E21 exercises separate firearm orders and reload controls.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 explicitly requires live enforcement between strikes of an ordinary full attack, including refusal of fresh manufactured off-hand strikes alongside the primary. The new repair checks the initial selection but misses a subsequent selection by the existing firearm integration.",
        "reference": "amendment:1,mission",
        "related_to": []
      },
      "blocking_rationale": "This is a supported ordinary full-attack sequence in the same product. The remaining path violates the amended live restriction and makes the unconditional BT09 pass and mechanical-completion claim premature.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every newly started strike must satisfy the live hold restrictions after any selection or skip. A completed primary establishes the primary hand for the sequence. An already committed strike may finish, and remaining legal strikes retain their timing and cost.",
      "id": "R9-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs",
        "line": 534
      },
      "priority": "P2",
      "requested_correction": "Enforce the held-hand decision on the final pending strike, including any strike selected by dual-firearm preparation after skipping another slot. Preserve committed attacks, valid one-handed continuations and single payment. Update the acceptance and handoff claims to match the verified behavior.",
      "requested_evidence": "Use a guarded real-time native control with two initially loaded pistols and a legal four-shot main/off/main/off plan. Catch the stationary attacker after the first nonmisfiring primary weapon event and before the first secondary starts. Record the same command, attack indices, hand and animation starts, actual RuleAttackWithWeapon events, continuous hold, target viability and reach, chamber and reload accounting, and action payment. Show that no fresh secondary starts or fires, its round remains loaded, and no extra payment occurs. Compare with the free control and retain affected sword and committed-windup coverage. Provide build identities, focused results and verified restoration.",
      "title": "Recheck the held hand when dual-pistol preparation skips an empty primary",
      "trigger": "Start a legal four-shot dual-pistol full attack with Improved Two-Weapon Fighting, loaded pistols and available free reloads. A second caster grabs the attacker after the first primary shot. The new patch skips the first secondary and waits for the next primary. That primary is now empty, the hold prevents reloading, and the second secondary is still loaded."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "BlackTentaclesControl.cs:188-190 now refers to the native free, held and queued firearm controls. The obsolete claim about an automatic classification test is gone. E17 and E21 contain the referenced controls."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F2",
      "rationale": "The BT35 row at planning/BLACK-TENTACLES-ACCEPTANCE.md:332 reports two cached textures and zero meshes, materials, objects and views after both three and eight casts. These figures match E08 play.json:423-436 and the reusable texture ownership in BlackTentaclesView.cs."
    }
  ],
  "request_id": "kmg-codex-black-tentacles-20261217221020-1171-r09-032b34",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements the spell, paid escape, persistence, overlap, dismissal, acquisition, settings and visual presentation. The amended sword scenarios pass on standalone and owner-stack builds, and the requested publication and startup corrections are supported. Mechanical completion remains open for the dual-pistol continuation. The identified media is ready for owner visual review. No release is claimed.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the in-game motion, dark-scene contrast, action-bar repeat emblem and other presentation details at playing size.",
      "Listen to the in-game sound cues.",
      "Consider the disclosed optional-mod compatibility limits and make any eventual merge or release decision separately."
    ],
    "scope_reviewed": "Final Phases 0\u20134 and Section 12 handoff across BT01\u2013BT36, including OWNER AMENDMENT 1 and both pending findings. Adjacent paths inspected include UnitAttack creation, start and action, dual-firearm planning and continuation, reload and shot withholding, two-weapon penalties with Call of the Wild, AI and queued commands, spell publication and settings, scroll and vendor access, save reconstruction, overlap, ground and flight eligibility, shared dismissal, visual ownership, native observers and restoration records.",
    "unresolved_questions": [
      "Does the native four-shot dual-pistol sequence expose the unchecked secondary selection identified in R9-F1, or is there an independently demonstrable engine safeguard?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
