<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a key=r02-review part=1/1 sha256=ae71b711e8c84278dc226595e7406ba0bbeea1d81fb51aa0e5311f080d96b4f9 -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `12ec49d0ad`

**Decision:** `changes_required` — The six round-1 findings are fixed for their reported triggers. Three E3 paths remain. A failed first-area admission can reset an unverified world, the shared infernal phase can start work in a replacement world, and a second caller of the Kyton body review can still delete a foreign effect.

## Continuation for Codex

Carry the request’s world identity through first-area admission, deferred fixture setup, and subsequent shared-phase updates. Exercise refusal before admission and between admission and setup, including observation of native reset and entity-creation calls. Complete the drain audit for the `summon-overhaul-motion` caller with a bounded owned/foreign effect check. Keep validation within the authorized child-specific fixture and budget. Preserve the original visual producers, intentional fixture failures, and separate protected-host restoration receipts.

#### Findings

**R2-F1** · P1 · defect · blocks readiness — A failed first-area admission can reset an unverified world
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs:402`; acceptance: E3
- Trigger: An unexpected populated area is current when the Kyton profile first evaluates the result of its asynchronous world load.
- Expected: Reset a populated world only after identifying it as the request’s own. Preserve a foreign world, release request-owned resources, and record the admission failure.
- Actual: `ReadyForMechanics` can throw at line 239 before `_kytonProfileWorldCurrent` is assigned. The stage-1 catch calls `BeginSummoningProfileReset`, and line 402 permits reset when the predicate is null. A world using the expected area blueprint can also pass the initial presence checks with a different party anchor. The predicate then captures that anchor without checking it against the request’s private actor blueprint.
- Why it blocks / does not: Failure to establish ownership can lead directly to `Game.ResetToMainMenu()` on a populated foreign world.
- Requested correction: Distinguish a Kyton request awaiting world identification from a phase with no Kyton guard. Establish ownership from the request’s preset and actor before granting reset authority, while retaining cleanup for an identifiable partial load.
- Requested evidence: Exercise a refused first-area admission in the bounded fixture. Show zero native reset calls while the foreign world is current, preservation of its pending entity, and successful cleanup for an identified original world.

**R2-F2** · P1 · defect · blocks readiness — The shared infernal phase can acquire a replacement world as its fixture
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs:131`; acceptance: E3
- Trigger: The world changes between stage-1 admission and the first stage-4 poll, or the loaded area changes between shared-phase updates while the player reference survives.
- Expected: Recheck the admitted profile world before creating the shared fixture and before advancing its clock or iterator across frames.
- Actual: `sprint34-infernal-bodies` records `_kytonProfileWorldCurrent`, then defers setup to stage 4. `CaptureKytonComparisonMode` returns null for this phase, so line 131 calls `beginFixture()` directly. The constructor takes a new snapshot, spawns a caster, and ticks the native entity creator before the quiet-anchor check. Later polls also take the unguarded `Pulse` and `MoveNext` path at lines 146–147.
- Why it blocks / does not: The shared review can register its caster and process unrelated pending creations in the replacement world. Refusing the eventual reset cannot undo those effects.
- Requested correction: Use the enclosing profile’s admitted world for shared-phase setup and advancement. Propagate ownership loss before any caster creation, entity tick, or resumed observer work.
- Requested evidence: At the shared phase’s deferred setup boundary, substitute a world with a distinguishable pending creation. Show that the creation stays pending, no fixture caster is spawned, and the review fails. Check that a later area change also stops the next shared-phase update.

**R2-F3** · P2 · defect · blocks readiness — The overhaul motion caller still uses the destructive residual fallback
- Location: `src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningNativeProfilePolicy.cs:504`; acceptance: E3
- Trigger: An unrelated effect outlives its caster during the Kyton body review nested inside `summon-overhaul-motion`.
- Expected: Retire fixture-attributable residuals, preserve the unrelated effect, and include its exact reference in the enclosing failed restoration verdict.
- Actual: `ReviewSummonOverhaul` calls `ReviewInfernalBodies34(fixture)` at `RuntimeTestRunner.SummonOverhaulReview.cs:200`. `UsesKytonFixtureTeardown` excludes `Sprint39OverhaulMotionPhase`. This caller therefore reaches the generic drain at `RuntimeTestRunner.ExpandedSummoningCorrection.cs:338`, which can destroy an effect based on its caster being destroyed. Its enclosing fixture treats the scene comparison as successful without comparing the references.
- Why it blocks / does not: This direct caller of the repaired Kyton body iterator can erase the same foreign effect preserved by the two recorded residual controls and then report restoration.
- Requested correction: Cover the nested Kyton body caller in the R8-F2 drain audit, including its enclosing fixture cleanup.
- Requested evidence: Show that the `summon-overhaul-motion` route selects owner-aware cleanup. Use a bounded control to establish owned-effect retirement, survival of the exact foreign effect, and propagation of its ID into the failed scene verdict.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — After admission, ordinary completion and exception cleanup reach the retained world predicate. Both replacement controls observed reset refusal, zero native reset calls, and a preserved pending entity. The recovered original profile subsequently reset. R2-F1 covers the earlier admission boundary.
- **R1-F2** — `fix_verified` — The named `sprint34-infernal-bodies` entry now selects exact scene cleanup. Its native control retired the owned effect and reported the preserved foreign ID `f110d8da-b3be-4c32-9896-6067693337ba` in the failed fixture row. R2-F3 identifies a different caller of the same body iterator.
- **R1-F3** — `fix_verified` — The walking and hostile finalizers guard actor writes, and mode release runs in a finally block. The outdoor control retained one unfinished native move and target damage of 1 across disposal, with the motion observer and lease released.
- **R1-F4** — `fix_verified` — The daylight control established distinguishable brain and turn-based settings, verified that both stayed false during replacement, then read both back as true after restoring the original world. It separately verified the pre-control values and retained the interrupted fixture’s FAIL.
- **R1-F5** — `fix_verified` — The queued-target control retained the exact live view, blueprint, and faction. After withdrawal on frame 3898 it observed all three destroyed on frame 3899 before invoking reset. The receipt also retains the original setup error and the ordered independent queue controls.
- **R1-F6** — `fix_verified` — The installed Harmony prefix counted entries on the exact native destroyer. Both replacement windows recorded zero, both original-world recoveries recorded one, and removal of the temporary prefixes was verified. The separate same-world daylight iterator passed.

#### Evidence assessment

- **Inspected:** The enrolled E1–E3 mission, repository instructions, round-1 ledger, developer report, transcript guide, controller gate receipt, and repair diff from 15c7c8166 to the candidate.; The queued-target, residual-effect, walking, daylight, settings, and native reset code against the deciding rows in `native-teardown-round2.json`.; The original closer-lit daylight pair, later daylight pair, warm interior, and walking captures at native crop scale, along with their producer records and the shared-generator export checks.
- **Executed verification:** The controller’s focused gate compiled production and passed all 21 selected `expanded-summoning.sprint34` cases at the exact candidate in 21.8 seconds.; The six structured native records identify producer 796957bd61f8759a061fa9e198a11f571f0ea26c, package SHA-256 7676adff15c425931f71477c3a2550add2df5e8014b55d0cb99c6b608cde5bdb, product DLL SHA-256 387c0699a809f192d008660cf42ef02b2c28c3373b98eac7e00c0bfea891088f, and the pinned harness. Queued-target and same-world daylight passed. Each of the four negative scenarios recorded one failed fixture assertion and a passing outer restoration. All six transactions recorded registry restoration, unchanged owner saves and installation, and subsequent isolated-copy removal.; Read-only comparison confirmed that only documentation changed after the native producer. The runner hash matches the receipts. The four visual crops match their sidecar hashes.; I decoded the launch and candidate meshes. All 18,330 original vertex records, 35,796 triangle records, and four palm-chain tables are preserved. The 186 added vertices are weighted only to Head. Both Bearded Devil export blobs match the frozen Bearded Devil source.
- **Source inspection only:** I traced the stage-1 exception path, the deferred shared-phase setup and clock path, and the second direct caller of `ReviewInfernalBodies34`. The six supplied native controls do not exercise these three triggers.
- **Required gaps:** Prove safe refusal when first-area admission fails before a world has been identified as request-owned.; Bind shared infernal fixture construction and advancement to the world admitted by the enclosing profile.; Apply owner-aware residual cleanup and an exact scene verdict to the nested Kyton body review reached through `summon-overhaul-motion`.
- **Limitations:** The review used the read-only snapshot. Native results come from the retained structured observations. The foreground transcript independently supplies the focused gate receipt. It does not include separate round-2 stdout for the reported 31-case strict build, harness compilation, or six adjacent cases.; The visual captures retain their historical package and observer identities. The round-2 native runs qualify teardown on the save-free fixture.

#### Summary

- **Delivered behavior:** The seated face and four palm-owned chain regions are preserved. Historical native records cover movement, contacts, and ordinary and controlled reach. The six new controls establish queued-target retirement, residual ownership on two routes, and guarded teardown after an admitted daylight or walking world is replaced.
- **Scope reviewed:** Final Kyton child criteria E1–E3, all six pending findings, the affected profile lifecycle, and the direct callers of the repaired infernal body teardown.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge whether the seated brow, nose, and mouth read clearly enough at ordinary gameplay scale in the daylight, warm-interior, and walking comparisons.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a23988-d527-7ee3-9891-9100f71f3f46`, duration 717.9s, response sha256 `05265514ec7f70079bf0194ce7e7a5d97b01c77dc358ae1f60ecf6ee54a1b3a6`, request `kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a-r02-ae54b9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "12ec49d0adee7f1144136bc6ad146c8462f1a891",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The six round-1 findings are fixed for their reported triggers. Three E3 paths remain. A failed first-area admission can reset an unverified world, the shared infernal phase can start work in a replacement world, and a second caller of the Kyton body review can still delete a foreign effect.\n\n## Continuation for Codex\n\nCarry the request\u2019s world identity through first-area admission, deferred fixture setup, and subsequent shared-phase updates. Exercise refusal before admission and between admission and setup, including observation of native reset and entity-creation calls. Complete the drain audit for the `summon-overhaul-motion` caller with a bounded owned/foreign effect check. Keep validation within the authorized child-specific fixture and budget. Preserve the original visual producers, intentional fixture failures, and separate protected-host restoration receipts.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller\u2019s focused gate compiled production and passed all 21 selected `expanded-summoning.sprint34` cases at the exact candidate in 21.8 seconds.",
      "The six structured native records identify producer 796957bd61f8759a061fa9e198a11f571f0ea26c, package SHA-256 7676adff15c425931f71477c3a2550add2df5e8014b55d0cb99c6b608cde5bdb, product DLL SHA-256 387c0699a809f192d008660cf42ef02b2c28c3373b98eac7e00c0bfea891088f, and the pinned harness. Queued-target and same-world daylight passed. Each of the four negative scenarios recorded one failed fixture assertion and a passing outer restoration. All six transactions recorded registry restoration, unchanged owner saves and installation, and subsequent isolated-copy removal.",
      "Read-only comparison confirmed that only documentation changed after the native producer. The runner hash matches the receipts. The four visual crops match their sidecar hashes.",
      "I decoded the launch and candidate meshes. All 18,330 original vertex records, 35,796 triangle records, and four palm-chain tables are preserved. The 186 added vertices are weighted only to Head. Both Bearded Devil export blobs match the frozen Bearded Devil source."
    ],
    "inspected": [
      "The enrolled E1\u2013E3 mission, repository instructions, round-1 ledger, developer report, transcript guide, controller gate receipt, and repair diff from 15c7c8166 to the candidate.",
      "The queued-target, residual-effect, walking, daylight, settings, and native reset code against the deciding rows in `native-teardown-round2.json`.",
      "The original closer-lit daylight pair, later daylight pair, warm interior, and walking captures at native crop scale, along with their producer records and the shared-generator export checks."
    ],
    "limitations": [
      "The review used the read-only snapshot. Native results come from the retained structured observations. The foreground transcript independently supplies the focused gate receipt. It does not include separate round-2 stdout for the reported 31-case strict build, harness compilation, or six adjacent cases.",
      "The visual captures retain their historical package and observer identities. The round-2 native runs qualify teardown on the save-free fixture."
    ],
    "required_gaps": [
      "Prove safe refusal when first-area admission fails before a world has been identified as request-owned.",
      "Bind shared infernal fixture construction and advancement to the world admitted by the enclosing profile.",
      "Apply owner-aware residual cleanup and an exact scene verdict to the nested Kyton body review reached through `summon-overhaul-motion`."
    ],
    "source_inspection_only": [
      "I traced the stage-1 exception path, the deferred shared-phase setup and clock path, and the second direct caller of `ReviewInfernalBodies34`. The six supplied native controls do not exercise these three triggers."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "`ReadyForMechanics` can throw at line 239 before `_kytonProfileWorldCurrent` is assigned. The stage-1 catch calls `BeginSummoningProfileReset`, and line 402 permits reset when the predicate is null. A world using the expected area blueprint can also pass the initial presence checks with a different party anchor. The predicate then captures that anchor without checking it against the request\u2019s private actor blueprint.",
      "blocking_rationale": "Failure to establish ownership can lead directly to `Game.ResetToMainMenu()` on a populated foreign world.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Reset a populated world only after identifying it as the request\u2019s own. Preserve a foreign world, release request-owned resources, and record the admission failure.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningNativeProfile.cs",
        "line": 402
      },
      "priority": "P1",
      "requested_correction": "Distinguish a Kyton request awaiting world identification from a phase with no Kyton guard. Establish ownership from the request\u2019s preset and actor before granting reset authority, while retaining cleanup for an identifiable partial load.",
      "requested_evidence": "Exercise a refused first-area admission in the bounded fixture. Show zero native reset calls while the foreign world is current, preservation of its pending entity, and successful cleanup for an identified original world.",
      "title": "A failed first-area admission can reset an unverified world",
      "trigger": "An unexpected populated area is current when the Kyton profile first evaluates the result of its asynchronous world load."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "`sprint34-infernal-bodies` records `_kytonProfileWorldCurrent`, then defers setup to stage 4. `CaptureKytonComparisonMode` returns null for this phase, so line 131 calls `beginFixture()` directly. The constructor takes a new snapshot, spawns a caster, and ticks the native entity creator before the quiet-anchor check. Later polls also take the unguarded `Pulse` and `MoveNext` path at lines 146\u2013147.",
      "blocking_rationale": "The shared review can register its caster and process unrelated pending creations in the replacement world. Refusing the eventual reset cannot undo those effects.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recheck the admitted profile world before creating the shared fixture and before advancing its clock or iterator across frames.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint25Review.cs",
        "line": 131
      },
      "priority": "P1",
      "requested_correction": "Use the enclosing profile\u2019s admitted world for shared-phase setup and advancement. Propagate ownership loss before any caster creation, entity tick, or resumed observer work.",
      "requested_evidence": "At the shared phase\u2019s deferred setup boundary, substitute a world with a distinguishable pending creation. Show that the creation stays pending, no fixture caster is spawned, and the review fails. Check that a later area change also stops the next shared-phase update.",
      "title": "The shared infernal phase can acquire a replacement world as its fixture",
      "trigger": "The world changes between stage-1 admission and the first stage-4 poll, or the loaded area changes between shared-phase updates while the player reference survives."
    },
    {
      "acceptance_ids": [
        "E3"
      ],
      "actual": "`ReviewSummonOverhaul` calls `ReviewInfernalBodies34(fixture)` at `RuntimeTestRunner.SummonOverhaulReview.cs:200`. `UsesKytonFixtureTeardown` excludes `Sprint39OverhaulMotionPhase`. This caller therefore reaches the generic drain at `RuntimeTestRunner.ExpandedSummoningCorrection.cs:338`, which can destroy an effect based on its caster being destroyed. Its enclosing fixture treats the scene comparison as successful without comparing the references.",
      "blocking_rationale": "This direct caller of the repaired Kyton body iterator can erase the same foreign effect preserved by the two recorded residual controls and then report restoration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Retire fixture-attributable residuals, preserve the unrelated effect, and include its exact reference in the enclosing failed restoration verdict.",
      "id": "R2-F3",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningNativeProfilePolicy.cs",
        "line": 504
      },
      "priority": "P2",
      "requested_correction": "Cover the nested Kyton body caller in the R8-F2 drain audit, including its enclosing fixture cleanup.",
      "requested_evidence": "Show that the `summon-overhaul-motion` route selects owner-aware cleanup. Use a bounded control to establish owned-effect retirement, survival of the exact foreign effect, and propagation of its ID into the failed scene verdict.",
      "title": "The overhaul motion caller still uses the destructive residual fallback",
      "trigger": "An unrelated effect outlives its caster during the Kyton body review nested inside `summon-overhaul-motion`."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "After admission, ordinary completion and exception cleanup reach the retained world predicate. Both replacement controls observed reset refusal, zero native reset calls, and a preserved pending entity. The recovered original profile subsequently reset. R2-F1 covers the earlier admission boundary."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The named `sprint34-infernal-bodies` entry now selects exact scene cleanup. Its native control retired the owned effect and reported the preserved foreign ID `f110d8da-b3be-4c32-9896-6067693337ba` in the failed fixture row. R2-F3 identifies a different caller of the same body iterator."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The walking and hostile finalizers guard actor writes, and mode release runs in a finally block. The outdoor control retained one unfinished native move and target damage of 1 across disposal, with the motion observer and lease released."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The daylight control established distinguishable brain and turn-based settings, verified that both stayed false during replacement, then read both back as true after restoring the original world. It separately verified the pre-control values and retained the interrupted fixture\u2019s FAIL."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The queued-target control retained the exact live view, blueprint, and faction. After withdrawal on frame 3898 it observed all three destroyed on frame 3899 before invoking reset. The receipt also retains the original setup error and the ordered independent queue controls."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The installed Harmony prefix counted entries on the exact native destroyer. Both replacement windows recorded zero, both original-world recoveries recorded one, and removal of the temporary prefixes was verified. The separate same-world daylight iterator passed."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s4-kyton-completion-20261202-20261202171802-ab5a-r02-ae54b9",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The seated face and four palm-owned chain regions are preserved. Historical native records cover movement, contacts, and ordinary and controlled reach. The six new controls establish queued-target retirement, residual ownership on two routes, and guarded teardown after an admitted daylight or walking world is replaced.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge whether the seated brow, nose, and mouth read clearly enough at ordinary gameplay scale in the daylight, warm-interior, and walking comparisons."
    ],
    "scope_reviewed": "Final Kyton child criteria E1\u2013E3, all six pending findings, the affected profile lifecycle, and the direct callers of the repaired infernal body teardown.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
