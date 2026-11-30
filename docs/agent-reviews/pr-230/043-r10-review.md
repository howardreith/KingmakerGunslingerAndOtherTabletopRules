<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r10-review part=1/1 sha256=26c88c0dba6dbb8cb02c5102c416e18db368e48ace46c1c7dc1c74edbcea2bdf -->
### Codex GPT-6.2 Astra — review — round 10 — candidate `45324e9999`

**Decision:** `changes_required` — The native cleric cast, flight, and resource debit meet the gameplay exit condition. Three harness defects still affect cleanup. A driver can record recovery while a unit survives, an awake-registration exception can skip later unit releases, and private registration can write a missing key into a live localization pack.

### Continuation for Claude

Keep the repair in the existing Turn Undead probes, their focused tests, and the implementation record. Use the driver's observed units to decide recovery, preserve per-unit failure handling throughout removal, and check the required localization keys before registration. Exercise the three failure inputs in the findings through the existing controls. Run the focused gate on the corrected commit and the affected guarded fixture steps with restoration receipts. Carry forward the accepted gameplay evidence under its original producer. The remaining gameplay and presentation cases belong to final review.

#### Findings

**R9-F2** · P2 · defect · blocks readiness — A driver can consume an injected failure while a reported unit still survives
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:777`; acceptance: TU-36
- Trigger: The abandon child reports a unit after its bounded wait, and that unit is still alive after the enclosing driver's wait.
- Expected: A unit still alive at the end of the wait makes recovery unverified. The held outcome retains the injected entry and the independent survivor failure.
- Actual: ReleaseUnits excludes already-reported units from handoff. The driver then checks its own pendingUnits and the count of new observations. In the completed injected case, its pending list can be empty while lastSpawned still contains the child's reported survivor. The driver can set recoveryVerified to true and consume the injected entry even as it records spawnedRemaining greater than zero. The independent survivor failure still reaches the outer report.
- Why it blocks / does not: The recovery verdict and the decision to consume a failure can contradict the driver's own liveness observation.
- Requested correction: Make both drivers use the liveness of the units they waited for when computing recovery. Keep duplicate-report suppression separate from that decision and preserve the existing hold across the wait.
- Requested evidence: Use the existing completed-injected case or a focused replay of its decision with one already-reported survivor. Show spawnedRemaining equal to one, recoveryVerified false, no consumed entry, and both failures reaching the outer slot. Retain the healthy one-frame control.

**R10-F1** · P2 · defect · blocks readiness — An awake-registration exception can abort the remaining unit releases
- Location: `tools/LoaderCompatHarness/TurnUndeadProbes.cs:211`; acceptance: TU-36
- Trigger: An owned awake registration survives the earlier cleanup step and its removal throws again while several spawned units still need release.
- Expected: Each unit receives an independent destruction attempt, and the report preserves each failure with its unit identity.
- Actual: RequestRemoval repeats awake deregistration outside the try around unit.Destroy(). An exception there exits the entire ReleaseUnits loop. Later units miss their destruction requests, and any unit failures already collected in the local list miss the final ledger.ReleaseFailures call.
- Why it blocks / does not: The enclosing cleanup step reports an exception, but later owned units receive no release attempt. This breaks the per-target cleanup requirement in OWNER AMENDMENT 3.
- Requested correction: Keep awake deregistration and destruction independently guarded for each unit. Preserve each failure as it occurs and continue through the remaining units while retaining pending-removal ownership.
- Requested evidence: Exercise the unit-removal path with two controlled targets and a throwing awake deregistration on the first. Show the first unit's identified failure in the cleanup report and a destruction attempt on the second.

**R10-F2** · P2 · defect · blocks readiness — A nonempty localization baseline can still permit a live write
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1117`; acceptance: TU-36
- Trigger: The Turn blueprints resolve and the localization pack contains some Turn keys, but lacks one that the private registration creates.
- Expected: Before private registration, the probe establishes that every required Turn key exists in each distinct writable pack the registration uses. A missing key stops the probe at entry.
- Actual: The entry guard accepts any positive count. For example, with KMG.TurnUndead.Duration missing from an otherwise complete pack, LocalizationService.Create adds that key during private registration. The comparison detects the change after the write, and fixture release leaves the key in the live pack. TurnTexts also reads only CurrentPack, while Create writes to CurrentPackFast when that field supplies a pack.
- Why it blocks / does not: The private fixture can change live localization inside the disposable process. A change confined to a distinct fast pack can escape the comparison entirely.
- Requested correction: Check required key identities in each applicable pack, accounting for aliased packs once. Route a missing key through the existing restoration-failure and entry-stop path.
- Requested evidence: Use a private baseline missing one named key from an otherwise populated pack. Show zero registrations, the missing key in the cleanup outcome, refused reuse, and unchanged live text. Keep the healthy 16-key control.

**R10-F3** · P3 · optional_polish · non-blocking — The registration control introduces trailing whitespace
- Location: `tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1495`; acceptance: —
- Trigger: Checking the round-10 correction diff.
- Expected: The blank line contains no spaces.
- Actual: git diff --check reports trailing whitespace at line 1495.
- Why it blocks / does not: This affects formatting only.
- Requested correction: Remove the spaces from the blank line.
- Requested evidence: A clean diff check for the file is sufficient.

#### Prior finding assessments

- **R9-F1** — `fix_verified` — In 021737Z the directly terminated slot identified the one live unit, reported isolationRestored false, and refused reuse. The waiting wrapper observed removal one frame later before consuming the entry. Normal first-turn cleanup also observed all seven spawned units removed after one frame.
- **R9-F2** — `fix_rejected` — The interrupted driver now forwards the held outcome unjudged, as 021737Z demonstrates with one unit pending. The completed-driver path still treats an empty handoff list as recovery when the child has already reported a surviving unit. The focused test supplies the recovery Boolean directly and misses that calculation.
- **R9-F3** — `fix_verified` — The private snapshot comparison guards further publication. In 021453Z the leftover Cleric.parent stopped the probe before drift or the rollback-complete signal. The fixture released all private objects and holders, and the healthy rollback and interruption controls passed.
- **R9-F4** — `fix_verified` — The zero-key branch now records a restoration failure and returns before the first plan call. The 021453Z control recorded zero registrations and refused reuse. The healthy probe read 16 keys and ran ten registrations. R10-F2 covers the distinct nonempty-baseline case.
- **R9-F5** — `fix_verified` — The implementation record now cites 20261129T021737Z for vanilla and 20261129T021453Z for CotW. Both match the corresponding contract extract and native session.

#### Evidence assessment

- **Inspected:** The fixed mission, acceptance matrix, owner amendments 1–3, repository directives, developer report, transcript notice, prior ledger, and feature diff.; The changes since 8d6c3c41d, including unit ownership, recovery decisions, rollback boundaries, registration controls, focused tests, and evidence extraction. Only the evidence, extractor, and implementation record changed between the native producer and the review commit.; The installed-engine contract extracts, four channel mappings, classification exceptions, native flight adaptation, menu publication, icon bindings, and recorded cleanup outcomes.
- **Executed verification:** The controller receipt at 45324e999 records production compilation and 18 of 18 selected turn-undead tests passing in 3.4 seconds.; Vanilla run 20261129T021737Z records a successful cleric cast, a channel debit from 6 to 5, and initial Will saves at DC 15. The failed-save skeleton moved from 2.30 to 18.91 metres during the 13-second sample and made zero repeat saves before expiry. The zombie lord ended its effect on a successful repeat save.; CotW run 20261129T021453Z records DC 16 for cleric 5 / Holy Vindicator 2 and DC 15 for cleric 5 / fighter 2. The paladin extra-channel action spent one extra use, and the ordinary action spent two Lay on Hands uses. Each preserved the other pool.; Both passing sessions identify producer 6fdeddc0a5d925db152ece03269ff1a8c355fe76, package 78e863ea01d515fa4da22167b686c6ca38d479e58fa9e372a048527630c73810, and harness c06d46402219b02aed386b37c7fcb4a6e3e1861181b955ff1c4e448df380e71c. The retained 021301Z attempt failed its requested dice coverage. All three records show completed transactions, verified registry restoration, and verified owner integrity.; Read-only comparisons confirmed that both contract extracts match their producing session records, both production art sources match the supplied originals, and both runtime icons match their exports. The round-10 diff check reported one whitespace issue.
- **Source inspection only:** The three blocking failure paths follow from the candidate's control flow. The retained native runs exercised successful unit removal, an empty text baseline, and a healthy 16-key baseline.; The focused recovery test supplies true or false to ConsumeAfterRecovery. Its assertions cover forwarding once the Boolean is supplied. The driver computes that Boolean separately.
- **Required gaps:** Demonstrate the recovery decision with an already-reported unit that is still alive when the driver's wait ends.; Demonstrate that an exception during one unit's awake deregistration preserves its failure and permits the remaining unit releases.; Demonstrate that a nonempty localization baseline missing a required key stops private registration before any live write.
- **Limitations:** Reviewer execution was limited to read-only Git, file, hash, and JSON checks. The controller withheld the mixed foreground transcript. Native conclusions use the committed structured observations and their source-record hashes.; The first-turn fixture grants the feat as a fact. Normal acquisition, persistence, and rendered icon presentation require their final-checkpoint observations.

#### Summary

- **Delivered behavior:** The private Turn action spends the cleric's existing channel resource and produces native Will saves and flight. The candidate records the four supported source contracts, the CotW paladin payment choice, explicit classification rules, and distinct feat and action icon bindings.
- **Scope reviewed:** Intermediate native-contract and first-turn checkpoint, with correction-round inspection concentrated on the five pending findings and the cleanup paths changed to address them.
- **Pending later-phase work:** Normal feat acquisition, remaining source and resource boundaries, the installed undead census, and native resistance and DC-modifier outcomes.; Turn-based execution, overlap, mid-effect save/load, module and hotbar persistence, and rendered submenu, tooltip, and icon evidence.; The authorized evidence-history cleanup at the idle boundary, preservation of producer identities and receipts, and final gates and review on the rewritten candidate.
- **Unresolved questions:** none
- **Remaining owner review:** Judge the feat emblem and execution artwork in their rendered game views.; Decide merge and release after final review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e`.

Codex CLI `0.170.0`, thread `01a2251c-7c61-7830-9c7f-6b8527f0ce14`, duration 586.4s, response sha256 `05fb5949bbcbc5efdee80b7b752d8b223ecfd1870da2284139c431536c183b29`, request `kmg-codex-turn-undead-20261127192607-f909-r10-8bc4b0`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "45324e9999d9f3fe4612c891fe394f3414c7bd2f",
  "checkpoint_id": "native-contract-and-first-turn",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The native cleric cast, flight, and resource debit meet the gameplay exit condition. Three harness defects still affect cleanup. A driver can record recovery while a unit survives, an awake-registration exception can skip later unit releases, and private registration can write a missing key into a live localization pack.\n\n### Continuation for Claude\n\nKeep the repair in the existing Turn Undead probes, their focused tests, and the implementation record. Use the driver's observed units to decide recovery, preserve per-unit failure handling throughout removal, and check the required localization keys before registration. Exercise the three failure inputs in the findings through the existing controls. Run the focused gate on the corrected commit and the affected guarded fixture steps with restoration receipts. Carry forward the accepted gameplay evidence under its original producer. The remaining gameplay and presentation cases belong to final review.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at 45324e999 records production compilation and 18 of 18 selected turn-undead tests passing in 3.4 seconds.",
      "Vanilla run 20261129T021737Z records a successful cleric cast, a channel debit from 6 to 5, and initial Will saves at DC 15. The failed-save skeleton moved from 2.30 to 18.91 metres during the 13-second sample and made zero repeat saves before expiry. The zombie lord ended its effect on a successful repeat save.",
      "CotW run 20261129T021453Z records DC 16 for cleric 5 / Holy Vindicator 2 and DC 15 for cleric 5 / fighter 2. The paladin extra-channel action spent one extra use, and the ordinary action spent two Lay on Hands uses. Each preserved the other pool.",
      "Both passing sessions identify producer 6fdeddc0a5d925db152ece03269ff1a8c355fe76, package 78e863ea01d515fa4da22167b686c6ca38d479e58fa9e372a048527630c73810, and harness c06d46402219b02aed386b37c7fcb4a6e3e1861181b955ff1c4e448df380e71c. The retained 021301Z attempt failed its requested dice coverage. All three records show completed transactions, verified registry restoration, and verified owner integrity.",
      "Read-only comparisons confirmed that both contract extracts match their producing session records, both production art sources match the supplied originals, and both runtime icons match their exports. The round-10 diff check reported one whitespace issue."
    ],
    "inspected": [
      "The fixed mission, acceptance matrix, owner amendments 1\u20133, repository directives, developer report, transcript notice, prior ledger, and feature diff.",
      "The changes since 8d6c3c41d, including unit ownership, recovery decisions, rollback boundaries, registration controls, focused tests, and evidence extraction. Only the evidence, extractor, and implementation record changed between the native producer and the review commit.",
      "The installed-engine contract extracts, four channel mappings, classification exceptions, native flight adaptation, menu publication, icon bindings, and recorded cleanup outcomes."
    ],
    "limitations": [
      "Reviewer execution was limited to read-only Git, file, hash, and JSON checks. The controller withheld the mixed foreground transcript. Native conclusions use the committed structured observations and their source-record hashes.",
      "The first-turn fixture grants the feat as a fact. Normal acquisition, persistence, and rendered icon presentation require their final-checkpoint observations."
    ],
    "required_gaps": [
      "Demonstrate the recovery decision with an already-reported unit that is still alive when the driver's wait ends.",
      "Demonstrate that an exception during one unit's awake deregistration preserves its failure and permits the remaining unit releases.",
      "Demonstrate that a nonempty localization baseline missing a required key stops private registration before any live write."
    ],
    "source_inspection_only": [
      "The three blocking failure paths follow from the candidate's control flow. The retained native runs exercised successful unit removal, an empty text baseline, and a healthy 16-key baseline.",
      "The focused recovery test supplies true or false to ConsumeAfterRecovery. Its assertions cover forwarding once the Boolean is supplied. The driver computes that Boolean separately."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "ReleaseUnits excludes already-reported units from handoff. The driver then checks its own pendingUnits and the count of new observations. In the completed injected case, its pending list can be empty while lastSpawned still contains the child's reported survivor. The driver can set recoveryVerified to true and consume the injected entry even as it records spawnedRemaining greater than zero. The independent survivor failure still reaches the outer report.",
      "blocking_rationale": "The recovery verdict and the decision to consume a failure can contradict the driver's own liveness observation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A unit still alive at the end of the wait makes recovery unverified. The held outcome retains the injected entry and the independent survivor failure.",
      "id": "R9-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 777
      },
      "priority": "P2",
      "requested_correction": "Make both drivers use the liveness of the units they waited for when computing recovery. Keep duplicate-report suppression separate from that decision and preserve the existing hold across the wait.",
      "requested_evidence": "Use the existing completed-injected case or a focused replay of its decision with one already-reported survivor. Show spawnedRemaining equal to one, recoveryVerified false, no consumed entry, and both failures reaching the outer slot. Retain the healthy one-frame control.",
      "title": "A driver can consume an injected failure while a reported unit still survives",
      "trigger": "The abandon child reports a unit after its bounded wait, and that unit is still alive after the enclosing driver's wait."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "RequestRemoval repeats awake deregistration outside the try around unit.Destroy(). An exception there exits the entire ReleaseUnits loop. Later units miss their destruction requests, and any unit failures already collected in the local list miss the final ledger.ReleaseFailures call.",
      "blocking_rationale": "The enclosing cleanup step reports an exception, but later owned units receive no release attempt. This breaks the per-target cleanup requirement in OWNER AMENDMENT 3.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each unit receives an independent destruction attempt, and the report preserves each failure with its unit identity.",
      "id": "R10-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadProbes.cs",
        "line": 211
      },
      "priority": "P2",
      "requested_correction": "Keep awake deregistration and destruction independently guarded for each unit. Preserve each failure as it occurs and continue through the remaining units while retaining pending-removal ownership.",
      "requested_evidence": "Exercise the unit-removal path with two controlled targets and a throwing awake deregistration on the first. Show the first unit's identified failure in the cleanup report and a destruction attempt on the second.",
      "title": "An awake-registration exception can abort the remaining unit releases",
      "trigger": "An owned awake registration survives the earlier cleanup step and its removal throws again while several spawned units still need release."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The entry guard accepts any positive count. For example, with KMG.TurnUndead.Duration missing from an otherwise complete pack, LocalizationService.Create adds that key during private registration. The comparison detects the change after the write, and fixture release leaves the key in the live pack. TurnTexts also reads only CurrentPack, while Create writes to CurrentPackFast when that field supplies a pack.",
      "blocking_rationale": "The private fixture can change live localization inside the disposable process. A change confined to a distinct fast pack can escape the comparison entirely.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Before private registration, the probe establishes that every required Turn key exists in each distinct writable pack the registration uses. A missing key stops the probe at entry.",
      "id": "R10-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1117
      },
      "priority": "P2",
      "requested_correction": "Check required key identities in each applicable pack, accounting for aliased packs once. Route a missing key through the existing restoration-failure and entry-stop path.",
      "requested_evidence": "Use a private baseline missing one named key from an otherwise populated pack. Show zero registrations, the missing key in the cleanup outcome, refused reuse, and unchanged live text. Keep the healthy 16-key control.",
      "title": "A nonempty localization baseline can still permit a live write",
      "trigger": "The Turn blueprints resolve and the localization pack contains some Turn keys, but lacks one that the private registration creates."
    },
    {
      "acceptance_ids": [],
      "actual": "git diff --check reports trailing whitespace at line 1495.",
      "blocking_rationale": "This affects formatting only.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The blank line contains no spaces.",
      "id": "R10-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs",
        "line": 1495
      },
      "priority": "P3",
      "requested_correction": "Remove the spaces from the blank line.",
      "requested_evidence": "A clean diff check for the file is sufficient.",
      "title": "The registration control introduces trailing whitespace",
      "trigger": "Checking the round-10 correction diff."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F1",
      "rationale": "In 021737Z the directly terminated slot identified the one live unit, reported isolationRestored false, and refused reuse. The waiting wrapper observed removal one frame later before consuming the entry. Normal first-turn cleanup also observed all seven spawned units removed after one frame."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R9-F2",
      "rationale": "The interrupted driver now forwards the held outcome unjudged, as 021737Z demonstrates with one unit pending. The completed-driver path still treats an empty handoff list as recovery when the child has already reported a surviving unit. The focused test supplies the recovery Boolean directly and misses that calculation."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F3",
      "rationale": "The private snapshot comparison guards further publication. In 021453Z the leftover Cleric.parent stopped the probe before drift or the rollback-complete signal. The fixture released all private objects and holders, and the healthy rollback and interruption controls passed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F4",
      "rationale": "The zero-key branch now records a restoration failure and returns before the first plan call. The 021453Z control recorded zero registrations and refused reuse. The healthy probe read 16 keys and ran ten registrations. R10-F2 covers the distinct nonempty-baseline case."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F5",
      "rationale": "The implementation record now cites 20261129T021737Z for vanilla and 20261129T021453Z for CotW. Both match the corresponding contract extract and native session."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261127192607-f909-r10-8bc4b0",
  "round": 10,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The private Turn action spends the cleric's existing channel resource and produces native Will saves and flight. The candidate records the four supported source contracts, the CotW paladin payment choice, explicit classification rules, and distinct feat and action icon bindings.",
    "pending_later_phase_work": [
      "Normal feat acquisition, remaining source and resource boundaries, the installed undead census, and native resistance and DC-modifier outcomes.",
      "Turn-based execution, overlap, mid-effect save/load, module and hotbar persistence, and rendered submenu, tooltip, and icon evidence.",
      "The authorized evidence-history cleanup at the idle boundary, preservation of producer identities and receipts, and final gates and review on the rewritten candidate."
    ],
    "remaining_owner_review": [
      "Judge the feat emblem and execution artwork in their rendered game views.",
      "Decide merge and release after final review."
    ],
    "scope_reviewed": "Intermediate native-contract and first-turn checkpoint, with correction-round inspection concentrated on the five pending findings and the cleanup paths changed to address them.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
