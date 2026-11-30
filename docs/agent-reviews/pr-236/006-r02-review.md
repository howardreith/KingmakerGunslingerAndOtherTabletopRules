<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-deadeye-20261130074838-a5e9 key=r02-review part=1/1 sha256=63ead49796ef13a2626ffb255e02da0ac771b7f20db156c677efb9cec0b896be -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `318d045c0e`

**Decision:** `changes_required` — The retained native session supports the reported one-grit rearm. The observer can also label a fresh activation after natural expiry as a replacement, and the focused regression misses the terminal interruption from round 1.

## Continuation for Codex

Require evidence that the first armed instance was still live when the second delivery replaced it. Preserve an inconclusive result when expiry falls between the order and delivery and the event order cannot establish replacement. Add focused cases for that timing boundary and for a finished command with no delivery process and a native result of `Interrupt` or `Success`. Run the focused gate on the corrected candidate. If the in-game observer changes, repeat the affected guarded Deadeye session and retain the existing receipts. Keep the correction within Child A’s observer, tests and handoff. Child C and the owner retain the rearming policy decision.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — A delayed second activation can count as replacing an already-expired buff
- Location: `tools/LoaderCompatHarness/DeadeyeRearmingProbe.cs:141`; acceptance: A2, A4
- Trigger: The second use is ordered with five seconds left on instance 1. The engine delivers it after instance 1 expires, spends one grit and creates instance 2. The subsequent shot consumes instance 2 normally.
- Expected: A replacement verdict establishes that the old instance was live when the second delivery applied the new one. An ambiguous expiry boundary leaves that conclusion unresolved.
- Actual: The probe checks the original instance and its remaining time before issuing the order. After waiting for completion, it labels a sole different instance `replaced`. The wait allows up to 30 real seconds, and the verdict never compares the removal or application time with the original deadline. In the retained run the remove/add events occurred at game second 43232.25, safely before the original deadline of 43237.343.
- Why it blocks / does not: A passing observation can tell Child C that Deadeye replaced a live instance when the actor actually armed from an expired state. This affects the central distinction Child A was assigned to measure.
- Requested correction: Tie the replacement verdict to the original instance’s lifetime at delivery. The existing deadline and buff-event times can establish the order when they are clearly separated. Preserve uncertainty when they cannot.
- Requested evidence: Cover both a replacement before the original deadline and a queued use that applies after natural expiry. The latter must fail to qualify as an already-armed replacement. Retain the affected guarded observation if the observer changes.

**R1-F1** · P2 · evidence_gap · blocks readiness — The interruption regression misses the finished command from round 1
- Location: `tests/KingmakerGunslinger.DomainTests/DeadeyeRearmObservationTests.cs:27`; acceptance: A4
- Trigger: A command finishes with `Interrupt` and no execution process. This is a terminal observation that the native wait can return normally.
- Expected: A focused case exercises a finished `Interrupt` with no delivery process and expects `Inconclusive`. A finished `Success` without a process also remains inconclusive.
- Actual: The interruption test supplies `finished=false` and `result=None`, which returns at the first guard. The `Success` test supplies an existing, unfinished process. A classifier that treated every finished command without a process as `Refused` would still pass the suite.
- Why it blocks / does not: Round 1 explicitly requested focused evidence for the finished interruption that could previously pass as a refusal. Source inspection confirms the repair, but the regression would allow that failure to return.
- Requested correction: Add the terminal no-process cases alongside the existing genuine `Fail` refusal and completed `Success` delivery.
- Requested evidence: The candidate’s focused gate should pass assertions for `(true, "Interrupt", false, false)` and `(true, "Success", false, false)` returning `Inconclusive`.

**R2-F2** · P3 · optional_polish · non-blocking — The range regression can pass on the message check alone
- Location: `tests/KingmakerGunslinger.DomainTests/DeadeyeRearmObservationTests.cs:36`; acceptance: A4
- Trigger: A future change drops the bonus or removes the effective-range comparison while preserving the Deadeye message check.
- Expected: A focused test can detect loss of the effective-range comparison independently of the message check.
- Actual: The 43-foot shot with a 10-foot bonus also supplies the ordinary firearm message. Removing the distance comparison would leave all three assertions green.
- Why it blocks / does not: The current implementation checks both conditions, and the retained shot satisfies both. This affects future regression detection.
- Requested correction: Add an inside-effective-range case carrying the Deadeye message.
- Requested evidence: For a 43-foot shot with a 40-foot base and a 10-foot bonus, the predicate should return false even with the Deadeye message.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The three-way classifier corrects the runtime verdict, and the native rows show both delivered `Success` and `Fail` without a process. The requested finished-`Interrupt` regression remains outstanding. The test labelled as an interruption exercises an unfinished `None` result.
- **R1-F2** — `fix_verified` — The observer reads `Buff.EndTime.Ticks`, checks deadline availability, and passes focused equality and one-tick change cases in both directions. The refusal retained instance 3 at exactly 432411330000 ticks before and after the order.
- **R1-F3** — `fix_verified` — The verdict now requires distance beyond base plus bonus, the Deadeye-specific reason and numeric touch AC on the command’s matched roll. The frozen row records 43.28 feet, a 40-foot base, zero bonus and touch AC 10 against ordinary AC 18.
- **R1-F4** — `fix_verified` — Both corrected historical links resolve. POL-02 documents the registered activation, hit, miss, cancellation and expiry cases. NEW-02 explicitly records armed availability and identifies second execution as unmeasured in that run.
- **R1-F5** — `fix_verified` — The handoff and fixture record now disclose BAB 100, the controlled natural 19 and the target AC split. These agree with the probe assignment and the recorded attack bonus of 104.
- **R1-F6** — `fix_verified` — The handoff supplies the producer and observer commits, the disposable Managed directory, loader references, harness build arguments, candidate ZIP, fixture and session arguments. The cited record identifies the corresponding package and staged DLL hashes.
- **R1-F7** — `fix_verified` — The probe records the second-command snapshots and transition, then raises the explicit missing-state diagnostic before indexing the array for the shot.

#### Evidence assessment

- **Inspected:** The enrolled A1–A6 mission, repository validation and review instructions, developer report, transcript guide and seven prior findings.; The requested 428cfd104-to-318d045c0 repair diff, the full feature file list, the session definition and the shared ability, buff and attack observation code.; The POL-02 and NEW-02 historical sources, the corrected handoff, and both immutable evidence commits, including the earlier failed reader record.
- **Executed verification:** The controller receipt and matching log digest confirm production compilation and 17 selected tests with zero failures at the exact candidate. The `deadeye` gate took 4.9 seconds.; The immutable record at 60c1eabf2c247746d420a092252eeb506d693930 contains the native command, delivery, buff and attack rows for guarded session 20261130T130620Z-umm-0.31.1-tabletop-s2-deadeye-rearming. It identifies the admitted product, observer DLL, fixture and loader.; The session records completed transaction ownership, verified registry readback, 95 unchanged owner save files, unchanged owner installation and restored probe isolation.
- **Source inspection only:** The candidate and the admitted producer have identical production source trees. Only the handoff document differs between observer commit 1a86be7ab244cccb3a78368af251348d93b489ca and the candidate.; The registered ability is retrieved from the actor and run through `UnitUseAbility`. The shot uses `UnitAttack` and checks the observed roll against the command’s own `LastAttackRule.AttackRoll` by reference.; The command classifier currently returns `Inconclusive` for a finished `Interrupt`. The replacement classifier compares the identities on either side of an asynchronous command wait.
- **Required gaps:** The rearm verdict must distinguish replacement during delivery from natural expiry followed by a fresh activation.; The focused command regression must exercise terminal no-process outcomes, including the original finished `Interrupt` trigger.
- **Limitations:** Native verification used the frozen structured observations and recorded raw-file digests. The foreground transcript supplied the controller log for the focused gate.; The native result covers a detached level-one RTWP actor, cleared cooldowns, BAB 100, a controlled natural 19 and one production musket on UMM 0.31.1.

#### Summary

- **Delivered behavior:** In the retained session, two registered uses took grit from 5 to 4 to 3 and replaced instance 1 with a fresh one-round instance 2. The commanded musket hit used Deadeye touch AC and consumed instance 2 with grit still at 3. At zero grit, the game refused the second order, preserved instance 3’s deadline and let it expire after 6.01 seconds without a refund.
- **Scope reviewed:** Final Child A checkpoint for A1–A6, covering the Deadeye portion of NEW-06 and the native inputs for NEW-05.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Decide through Child C’s NEW-05 packet whether an already-armed Gunslinger should be able to spend another grit for a fresh one-round window.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22c95-b517-7661-851f-5ee05879e142`, duration 657.0s, response sha256 `dea400a21582857f3e0adb7d4f346547838cdfdb12248038dcc2e3d803624dde`, request `kmg-codex-tabletop-followup-s2-deadeye-20261130074838-a5e9-r02-5b8e3a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "318d045c0e28cc60d106154668cb75b9d0c6dfe5",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The retained native session supports the reported one-grit rearm. The observer can also label a fresh activation after natural expiry as a replacement, and the focused regression misses the terminal interruption from round 1.\n\n## Continuation for Codex\n\nRequire evidence that the first armed instance was still live when the second delivery replaced it. Preserve an inconclusive result when expiry falls between the order and delivery and the event order cannot establish replacement. Add focused cases for that timing boundary and for a finished command with no delivery process and a native result of `Interrupt` or `Success`. Run the focused gate on the corrected candidate. If the in-game observer changes, repeat the affected guarded Deadeye session and retain the existing receipts. Keep the correction within Child A\u2019s observer, tests and handoff. Child C and the owner retain the rearming policy decision.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log digest confirm production compilation and 17 selected tests with zero failures at the exact candidate. The `deadeye` gate took 4.9 seconds.",
      "The immutable record at 60c1eabf2c247746d420a092252eeb506d693930 contains the native command, delivery, buff and attack rows for guarded session 20261130T130620Z-umm-0.31.1-tabletop-s2-deadeye-rearming. It identifies the admitted product, observer DLL, fixture and loader.",
      "The session records completed transaction ownership, verified registry readback, 95 unchanged owner save files, unchanged owner installation and restored probe isolation."
    ],
    "inspected": [
      "The enrolled A1\u2013A6 mission, repository validation and review instructions, developer report, transcript guide and seven prior findings.",
      "The requested 428cfd104-to-318d045c0 repair diff, the full feature file list, the session definition and the shared ability, buff and attack observation code.",
      "The POL-02 and NEW-02 historical sources, the corrected handoff, and both immutable evidence commits, including the earlier failed reader record."
    ],
    "limitations": [
      "Native verification used the frozen structured observations and recorded raw-file digests. The foreground transcript supplied the controller log for the focused gate.",
      "The native result covers a detached level-one RTWP actor, cleared cooldowns, BAB 100, a controlled natural 19 and one production musket on UMM 0.31.1."
    ],
    "required_gaps": [
      "The rearm verdict must distinguish replacement during delivery from natural expiry followed by a fresh activation.",
      "The focused command regression must exercise terminal no-process outcomes, including the original finished `Interrupt` trigger."
    ],
    "source_inspection_only": [
      "The candidate and the admitted producer have identical production source trees. Only the handoff document differs between observer commit 1a86be7ab244cccb3a78368af251348d93b489ca and the candidate.",
      "The registered ability is retrieved from the actor and run through `UnitUseAbility`. The shot uses `UnitAttack` and checks the observed roll against the command\u2019s own `LastAttackRule.AttackRoll` by reference.",
      "The command classifier currently returns `Inconclusive` for a finished `Interrupt`. The replacement classifier compares the identities on either side of an asynchronous command wait."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A2",
        "A4"
      ],
      "actual": "The probe checks the original instance and its remaining time before issuing the order. After waiting for completion, it labels a sole different instance `replaced`. The wait allows up to 30 real seconds, and the verdict never compares the removal or application time with the original deadline. In the retained run the remove/add events occurred at game second 43232.25, safely before the original deadline of 43237.343.",
      "blocking_rationale": "A passing observation can tell Child C that Deadeye replaced a live instance when the actor actually armed from an expired state. This affects the central distinction Child A was assigned to measure.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A replacement verdict establishes that the old instance was live when the second delivery applied the new one. An ambiguous expiry boundary leaves that conclusion unresolved.",
      "id": "R2-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/DeadeyeRearmingProbe.cs",
        "line": 141
      },
      "priority": "P2",
      "requested_correction": "Tie the replacement verdict to the original instance\u2019s lifetime at delivery. The existing deadline and buff-event times can establish the order when they are clearly separated. Preserve uncertainty when they cannot.",
      "requested_evidence": "Cover both a replacement before the original deadline and a queued use that applies after natural expiry. The latter must fail to qualify as an already-armed replacement. Retain the affected guarded observation if the observer changes.",
      "title": "A delayed second activation can count as replacing an already-expired buff",
      "trigger": "The second use is ordered with five seconds left on instance 1. The engine delivers it after instance 1 expires, spends one grit and creates instance 2. The subsequent shot consumes instance 2 normally."
    },
    {
      "acceptance_ids": [
        "A4"
      ],
      "actual": "The interruption test supplies `finished=false` and `result=None`, which returns at the first guard. The `Success` test supplies an existing, unfinished process. A classifier that treated every finished command without a process as `Refused` would still pass the suite.",
      "blocking_rationale": "Round 1 explicitly requested focused evidence for the finished interruption that could previously pass as a refusal. Source inspection confirms the repair, but the regression would allow that failure to return.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A focused case exercises a finished `Interrupt` with no delivery process and expects `Inconclusive`. A finished `Success` without a process also remains inconclusive.",
      "id": "R1-F1",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/DeadeyeRearmObservationTests.cs",
        "line": 27
      },
      "priority": "P2",
      "requested_correction": "Add the terminal no-process cases alongside the existing genuine `Fail` refusal and completed `Success` delivery.",
      "requested_evidence": "The candidate\u2019s focused gate should pass assertions for `(true, \"Interrupt\", false, false)` and `(true, \"Success\", false, false)` returning `Inconclusive`.",
      "title": "The interruption regression misses the finished command from round 1",
      "trigger": "A command finishes with `Interrupt` and no execution process. This is a terminal observation that the native wait can return normally."
    },
    {
      "acceptance_ids": [
        "A4"
      ],
      "actual": "The 43-foot shot with a 10-foot bonus also supplies the ordinary firearm message. Removing the distance comparison would leave all three assertions green.",
      "blocking_rationale": "The current implementation checks both conditions, and the retained shot satisfies both. This affects future regression detection.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "A focused test can detect loss of the effective-range comparison independently of the message check.",
      "id": "R2-F2",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/DeadeyeRearmObservationTests.cs",
        "line": 36
      },
      "priority": "P3",
      "requested_correction": "Add an inside-effective-range case carrying the Deadeye message.",
      "requested_evidence": "For a 43-foot shot with a 40-foot base and a 10-foot bonus, the predicate should return false even with the Deadeye message.",
      "title": "The range regression can pass on the message check alone",
      "trigger": "A future change drops the bonus or removes the effective-range comparison while preserving the Deadeye message check."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The three-way classifier corrects the runtime verdict, and the native rows show both delivered `Success` and `Fail` without a process. The requested finished-`Interrupt` regression remains outstanding. The test labelled as an interruption exercises an unfinished `None` result."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The observer reads `Buff.EndTime.Ticks`, checks deadline availability, and passes focused equality and one-tick change cases in both directions. The refusal retained instance 3 at exactly 432411330000 ticks before and after the order."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The verdict now requires distance beyond base plus bonus, the Deadeye-specific reason and numeric touch AC on the command\u2019s matched roll. The frozen row records 43.28 feet, a 40-foot base, zero bonus and touch AC 10 against ordinary AC 18."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Both corrected historical links resolve. POL-02 documents the registered activation, hit, miss, cancellation and expiry cases. NEW-02 explicitly records armed availability and identifies second execution as unmeasured in that run."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The handoff and fixture record now disclose BAB 100, the controlled natural 19 and the target AC split. These agree with the probe assignment and the recorded attack bonus of 104."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The handoff supplies the producer and observer commits, the disposable Managed directory, loader references, harness build arguments, candidate ZIP, fixture and session arguments. The cited record identifies the corresponding package and staged DLL hashes."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The probe records the second-command snapshots and transition, then raises the explicit missing-state diagnostic before indexing the array for the shot."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s2-deadeye-20261130074838-a5e9-r02-5b8e3a",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "In the retained session, two registered uses took grit from 5 to 4 to 3 and replaced instance 1 with a fresh one-round instance 2. The commanded musket hit used Deadeye touch AC and consumed instance 2 with grit still at 3. At zero grit, the game refused the second order, preserved instance 3\u2019s deadline and let it expire after 6.01 seconds without a refund.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide through Child C\u2019s NEW-05 packet whether an already-armed Gunslinger should be able to spend another grit for a fresh one-round window."
    ],
    "scope_reviewed": "Final Child A checkpoint for A1\u2013A6, covering the Deadeye portion of NEW-06 and the native inputs for NEW-05.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
