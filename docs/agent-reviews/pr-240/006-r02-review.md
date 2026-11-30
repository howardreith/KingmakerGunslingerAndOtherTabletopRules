<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r02-review part=1/1 sha256=7f399560b17289066c550aa90f4b4cac3a37a4143c853db3a7b07bcc46711fe5 -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `3e0ac616ef`

**Decision:** `changes_required` — The attributed run records a Daze start effect on the first cast target and an empty removal effect on the same buff. The launcher nevertheless accepts the earlier observer result that lacks recipient attribution. Its admission checks also leave gaps in the identities of the product, providers and save-free request.

## Continuation for Codex

Use the two existing native records as a positive and negative control for the attributed verdict. Bind the launch to the intended product, the providers UMM will load and the exact save-free request. Recover the cast source and first-damage actor IDs from the hashed product report so the lifecycle can be checked across both observers. Keep corrections within the declared Suggestion pair. Use the focused gate and repeat the affected native scenario if its observer or fixture changes.

#### Findings

**R2-F1** · P1 · defect · blocks readiness — The attributed session accepts the round-one harness result
- Location: `scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:359`; acceptance: C3
- Trigger: The operator supplies the previously built Suggestion harness directory with the round-two session declaration.
- Expected: A provider-present PASS requires an observer and result that establish the actual recipient view and resolved prefab for start and removal.
- Actual: The preflight checks that the two harness files exist. Staging records the harness DLL hash, while the verdict checks the result name, status and cleanup. Replaying the committed round-one result from harness a6998002… returned true for the current required observation even though its rows have only viewObserved. The attributed result from f1e6bad3… also returned true.
- Why it blocks / does not: The documented reproduction can certify exact FX attribution with the very observer that could accept a call on another unit.
- Requested correction: Bind the selected session to an admitted harness that provides the attributed observation, or give that observation a distinct contract and validate it. Preserve the earlier run under its narrower claim.
- Requested evidence: Show that the ordinary Suggestion verdict accepts suggestion-effects-attributed.json and rejects the corresponding provider-present result from suggestion-effects.json. If using harness identity for admission, show the earlier DLL is refused before launch.

**R2-F2** · P1 · defect · blocks readiness — Admission hashes a filename without checking which DLL UMM selects
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:42`; acceptance: C1
- Trigger: The disposable copy retains the pinned DLL alongside an Info.json from a different staging operation.
- Expected: Before acquisition, the ID, version and DLL selected by the actual pristine UMM manifest agree with the admitted provider. Staging preserves that identity.
- Actual: The intake takes the ID and version from the separate reference tree and hashes an inferred filename in the pristine tree. The post-stage check hashes that same filename. Neither check validates the pristine or staged Info.json that selects UMM's assembly. The in-process identity check compares the product DLL and loader assemblies, but does not compare either provider entry with its admission.
- Why it blocks / does not: A stale provider manifest can pass pre-lease admission while declaring another version or assembly. The canonical DLL can remain present with the expected hash throughout.
- Requested correction: Validate the actual pristine and staged loader metadata and the assembly it selects against the resolved provider. The existing in-process mod entries can corroborate which provider bytes loaded.
- Requested evidence: Keep the pinned DLL in place and show that a differing CotW manifest version or assembly selection refuses before acquisition. Show the matching declared and loaded identities for the admitted pair.

**R2-F3** · P1 · defect · blocks readiness — Bind sibling-package reuse and profile resolution to the selected product
- Location: `scripts/compatibility/loader-compat/Invoke-LcCandidateAdmission.ps1:36`; acceptance: C1
- Trigger: A same-version sibling has a valid build for the same development purpose but different Suggestion code, or the producer ZIP is replaced after its private copy is admitted.
- Expected: Sibling reuse establishes that the admitted artifact is the product selected for this observation. Profile resolution and staging use that same artifact.
- Actual: With ProducerRoot, the common Git directory is the only comparison between reader and producer. RequireCurrentMaterialInputs then runs entirely against the producer checkout. Separately, SuggestionProfile.Intake.ps1 passes the original package path to the resolver and discards its measured package digest. Staging uses the admitted private copy.
- Why it blocks / does not: A valid receipt in a sibling worktree can qualify different gameplay source for this reader. Replacing the original ZIP after admission can also make profile resolution inspect different bytes from those staged.
- Requested correction: Bind sibling reuse to the intended product source or package identity while allowing reader-only changes. Resolve the profile against the admitted private copy and retain its matching digest.
- Requested evidence: Accept the launch-master product with the revised reader, refuse a sibling with different product inputs for that selection, and show that changing the public ZIP path after admission cannot change the resolved artifact.

**R2-F4** · P2 · defect · blocks readiness — The save-free admission check omits executable harness steps
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:16`; acceptance: C1
- Trigger: A session copied from an existing loader fixture retains a saveGame step while its top-level save fields are empty.
- Expected: The admitted RISK-07 request contains the authorized save-free operations, and its digest identifies the bytes parsed for execution.
- Actual: The guard checks fixtureSaves and harness.save. It accepts the harness step list without inspecting it and treats every harness-only launch as mod-load-smoke. The harness implements saveGame and loadLastSave. The runner also parses SessionFile before candidate admission and hashes the path later, so the recorded digest can describe a different revision from the one executed.
- Why it blocks / does not: A request can enter the named save-free profile with a save operation, or produce a receipt attributed to different launch instructions.
- Requested correction: Bind these two modes to their repository-owned save-free recipes, or validate their effective operations. Compute the digest from the same bytes used to parse the request.
- Requested evidence: Accept both submitted recipes and refuse a recipe carrying a save or reload step before acquisition. Show that a later edit to the session file cannot relabel the parsed request.

**R2-F5** · P2 · evidence_gap · blocks readiness — Retain the actor IDs linking the first damage event to the FX removal
- Location: `docs/evidence/tabletop-followup-s3/suggestion-effects-attributed.json:303`; acceptance: C3
- Trigger: A reviewer checks whether the product's first damaging hit belongs to the caster and recipient identified by the independent FX observer.
- Expected: The recorded product cast source and first damage event can be compared directly with the caster and recipient on the tracked buff's start and removal.
- Actual: The first cast target matches both native FX recipient IDs. The caster ID appears only on the harness side. The product projection retains firstDamage as 16 and the disposal booleans, while dropping the cast source and the first damage event's initiator and target. The product writer records all three in the original report.
- Why it blocks / does not: An independent reader can verify the target and buff within the FX record, but cannot verify the claimed source and damage-event match across the product and harness records.
- Requested correction: Project the existing cast source and firstSubsequentDamage actor fields from the identified product report and show their equality with the FX rows.
- Requested evidence: A sanitized readback from product report 89a13301… showing the cast source, first target, damage initiator, damage target and amount alongside the existing buff instance and recipient. The immutable report can supply this without another launch.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — Both recorded intakes now include the package, session digest and expected and measured provider DLL hashes. Their verification times precede acquisition, and the runner calls the resolver before entering the lease. This establishes the previously missing ordering for the recorded pair.
- **R1-F2** — `fix_verified` — The revised hook compares the helper's actual view and prefab by reference. Both phases record the first cast target as their native recipient and the same buff instance. The focused test exercised wrong non-null view and prefab controls.
- **R1-F3** — `fix_verified` — Both checked-in sessions require their named observation. The candidate predicate rejected a missing file, missing named result, wrong termination name and failed cleanup. The product-exit fallback now adds a launch problem when the required result is missing. R2-F1 concerns an older result that is present and passes under the same name.

#### Evidence assessment

- **Inspected:** The governing C1–C4 mission, repository validation and review instructions, developer report, transcript guide, prior findings and round-two repair diff.; Both pairs of sanitized native records, the session declarations, the compatibility profile, candidate admission, staging and launch verdict code.; The FX probe, its focused domain test, the product's Suggestion terminal scenario and the fields it writes for casts and damage.
- **Executed verification:** The controller receipt at the submitted commit records production compilation and 2 of 2 selected Suggestion tests passing in 4.2 seconds. I verified the captured log digest.; I recomputed both session-file digests and the harness Info.json digest. For both recorded runs, the intake timestamp precedes lease acquisition, and the reported pristine and staged DLL hashes match the profile pins.; I exercised the candidate's PowerShell verdict predicate in memory. It accepted both current named results and rejected a missing result, missing step, wrong termination name, failed probe and failed cleanup. It also accepted the earlier provider-present result without actual-recipient evidence.; Git comparison confirmed that the product source tree matches the launch master and that only documentation and evidence changed between the native reader at 3fa7d26df and the submitted commit.
- **Source inspection only:** The sibling-worktree freshness check, provider manifest selection, repeated reads of package and session paths, and admission of harness save operations were assessed from their call paths.; The product source checks the first positive weapon damage against its intended owner and target. The sanitized projection omits those two event identities.
- **Required gaps:** Reject the earlier harness as evidence of attributed FX.; Verify the product, loader-selected provider files and effective save-free request against the inputs actually used.; Expose the product-side cast and damage identities needed to corroborate the harness rows.
- **Limitations:** Native observations come from the committed sanitized records. The private raw session and product reports were outside the snapshot. I performed no game launch, installation operation or build.; The supplied controller evidence covers the focused gate. The separate 106-check safety-suite total and upstream archive download are developer-reported. The cited 71c8ee47… digest identifies the focused-gate log.

#### Summary

- **Delivered behavior:** On the recorded pinned pair, the private buff matched the loaded donor's start link and empty removal link. The first target received Daze00_Cycle(Clone), and the same buff's removal passed a null prefab and spawned no object. The product recorded two successful casts, 16 damage on the first terminal and independent expiry on the second. The absent control retained two empty links. Both sessions recorded restoration of the registry, owner installation, all 95 owner saves and harness isolation.
- **Scope reviewed:** The final RISK-07 child contract C1–C4, including the round-two repair, its normal launch path and the attributed evidence. The product source matches the launch master, and the empty removal link agrees with the loaded donor.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Decide whether to accept the RISK-07 disposition for CowWithHat 1.4.5 with CotW 1.14.4c-2.1 after the required corrections are verified.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22de8-f6de-7641-b096-066ff28d9728`, duration 778.3s, response sha256 `b011a36a9ac4d335615cb38f0b8fbc07462bd47793803a533f97bf4e563e6a2e`, request `kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r02-c391d2`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3e0ac616ef7de54eaf4693f86203be75a2b4b95b",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The attributed run records a Daze start effect on the first cast target and an empty removal effect on the same buff. The launcher nevertheless accepts the earlier observer result that lacks recipient attribution. Its admission checks also leave gaps in the identities of the product, providers and save-free request.\n\n## Continuation for Codex\n\nUse the two existing native records as a positive and negative control for the attributed verdict. Bind the launch to the intended product, the providers UMM will load and the exact save-free request. Recover the cast source and first-damage actor IDs from the hashed product report so the lifecycle can be checked across both observers. Keep corrections within the declared Suggestion pair. Use the focused gate and repeat the affected native scenario if its observer or fixture changes.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt at the submitted commit records production compilation and 2 of 2 selected Suggestion tests passing in 4.2 seconds. I verified the captured log digest.",
      "I recomputed both session-file digests and the harness Info.json digest. For both recorded runs, the intake timestamp precedes lease acquisition, and the reported pristine and staged DLL hashes match the profile pins.",
      "I exercised the candidate's PowerShell verdict predicate in memory. It accepted both current named results and rejected a missing result, missing step, wrong termination name, failed probe and failed cleanup. It also accepted the earlier provider-present result without actual-recipient evidence.",
      "Git comparison confirmed that the product source tree matches the launch master and that only documentation and evidence changed between the native reader at 3fa7d26df and the submitted commit."
    ],
    "inspected": [
      "The governing C1\u2013C4 mission, repository validation and review instructions, developer report, transcript guide, prior findings and round-two repair diff.",
      "Both pairs of sanitized native records, the session declarations, the compatibility profile, candidate admission, staging and launch verdict code.",
      "The FX probe, its focused domain test, the product's Suggestion terminal scenario and the fields it writes for casts and damage."
    ],
    "limitations": [
      "Native observations come from the committed sanitized records. The private raw session and product reports were outside the snapshot. I performed no game launch, installation operation or build.",
      "The supplied controller evidence covers the focused gate. The separate 106-check safety-suite total and upstream archive download are developer-reported. The cited 71c8ee47\u2026 digest identifies the focused-gate log."
    ],
    "required_gaps": [
      "Reject the earlier harness as evidence of attributed FX.",
      "Verify the product, loader-selected provider files and effective save-free request against the inputs actually used.",
      "Expose the product-side cast and damage identities needed to corroborate the harness rows."
    ],
    "source_inspection_only": [
      "The sibling-worktree freshness check, provider manifest selection, repeated reads of package and session paths, and admission of harness save operations were assessed from their call paths.",
      "The product source checks the first positive weapon damage against its intended owner and target. The sanitized projection omits those two event identities."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C3"
      ],
      "actual": "The preflight checks that the two harness files exist. Staging records the harness DLL hash, while the verdict checks the result name, status and cleanup. Replaying the committed round-one result from harness a6998002\u2026 returned true for the current required observation even though its rows have only viewObserved. The attributed result from f1e6bad3\u2026 also returned true.",
      "blocking_rationale": "The documented reproduction can certify exact FX attribution with the very observer that could accept a call on another unit.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A provider-present PASS requires an observer and result that establish the actual recipient view and resolved prefab for start and removal.",
      "id": "R2-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/LoaderCompat.Common.ps1",
        "line": 359
      },
      "priority": "P1",
      "requested_correction": "Bind the selected session to an admitted harness that provides the attributed observation, or give that observation a distinct contract and validate it. Preserve the earlier run under its narrower claim.",
      "requested_evidence": "Show that the ordinary Suggestion verdict accepts suggestion-effects-attributed.json and rejects the corresponding provider-present result from suggestion-effects.json. If using harness identity for admission, show the earlier DLL is refused before launch.",
      "title": "The attributed session accepts the round-one harness result",
      "trigger": "The operator supplies the previously built Suggestion harness directory with the round-two session declaration."
    },
    {
      "acceptance_ids": [
        "C1"
      ],
      "actual": "The intake takes the ID and version from the separate reference tree and hashes an inferred filename in the pristine tree. The post-stage check hashes that same filename. Neither check validates the pristine or staged Info.json that selects UMM's assembly. The in-process identity check compares the product DLL and loader assemblies, but does not compare either provider entry with its admission.",
      "blocking_rationale": "A stale provider manifest can pass pre-lease admission while declaring another version or assembly. The canonical DLL can remain present with the expected hash throughout.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Before acquisition, the ID, version and DLL selected by the actual pristine UMM manifest agree with the admitted provider. Staging preserves that identity.",
      "id": "R2-F2",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 42
      },
      "priority": "P1",
      "requested_correction": "Validate the actual pristine and staged loader metadata and the assembly it selects against the resolved provider. The existing in-process mod entries can corroborate which provider bytes loaded.",
      "requested_evidence": "Keep the pinned DLL in place and show that a differing CotW manifest version or assembly selection refuses before acquisition. Show the matching declared and loaded identities for the admitted pair.",
      "title": "Admission hashes a filename without checking which DLL UMM selects",
      "trigger": "The disposable copy retains the pinned DLL alongside an Info.json from a different staging operation."
    },
    {
      "acceptance_ids": [
        "C1"
      ],
      "actual": "With ProducerRoot, the common Git directory is the only comparison between reader and producer. RequireCurrentMaterialInputs then runs entirely against the producer checkout. Separately, SuggestionProfile.Intake.ps1 passes the original package path to the resolver and discards its measured package digest. Staging uses the admitted private copy.",
      "blocking_rationale": "A valid receipt in a sibling worktree can qualify different gameplay source for this reader. Replacing the original ZIP after admission can also make profile resolution inspect different bytes from those staged.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Sibling reuse establishes that the admitted artifact is the product selected for this observation. Profile resolution and staging use that same artifact.",
      "id": "R2-F3",
      "location": {
        "file": "scripts/compatibility/loader-compat/Invoke-LcCandidateAdmission.ps1",
        "line": 36
      },
      "priority": "P1",
      "requested_correction": "Bind sibling reuse to the intended product source or package identity while allowing reader-only changes. Resolve the profile against the admitted private copy and retain its matching digest.",
      "requested_evidence": "Accept the launch-master product with the revised reader, refuse a sibling with different product inputs for that selection, and show that changing the public ZIP path after admission cannot change the resolved artifact.",
      "title": "Bind sibling-package reuse and profile resolution to the selected product",
      "trigger": "A same-version sibling has a valid build for the same development purpose but different Suggestion code, or the producer ZIP is replaced after its private copy is admitted."
    },
    {
      "acceptance_ids": [
        "C1"
      ],
      "actual": "The guard checks fixtureSaves and harness.save. It accepts the harness step list without inspecting it and treats every harness-only launch as mod-load-smoke. The harness implements saveGame and loadLastSave. The runner also parses SessionFile before candidate admission and hashes the path later, so the recorded digest can describe a different revision from the one executed.",
      "blocking_rationale": "A request can enter the named save-free profile with a save operation, or produce a receipt attributed to different launch instructions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The admitted RISK-07 request contains the authorized save-free operations, and its digest identifies the bytes parsed for execution.",
      "id": "R2-F4",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 16
      },
      "priority": "P2",
      "requested_correction": "Bind these two modes to their repository-owned save-free recipes, or validate their effective operations. Compute the digest from the same bytes used to parse the request.",
      "requested_evidence": "Accept both submitted recipes and refuse a recipe carrying a save or reload step before acquisition. Show that a later edit to the session file cannot relabel the parsed request.",
      "title": "The save-free admission check omits executable harness steps",
      "trigger": "A session copied from an existing loader fixture retains a saveGame step while its top-level save fields are empty."
    },
    {
      "acceptance_ids": [
        "C3"
      ],
      "actual": "The first cast target matches both native FX recipient IDs. The caster ID appears only on the harness side. The product projection retains firstDamage as 16 and the disposal booleans, while dropping the cast source and the first damage event's initiator and target. The product writer records all three in the original report.",
      "blocking_rationale": "An independent reader can verify the target and buff within the FX record, but cannot verify the claimed source and damage-event match across the product and harness records.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The recorded product cast source and first damage event can be compared directly with the caster and recipient on the tracked buff's start and removal.",
      "id": "R2-F5",
      "location": {
        "file": "docs/evidence/tabletop-followup-s3/suggestion-effects-attributed.json",
        "line": 303
      },
      "priority": "P2",
      "requested_correction": "Project the existing cast source and firstSubsequentDamage actor fields from the identified product report and show their equality with the FX rows.",
      "requested_evidence": "A sanitized readback from product report 89a13301\u2026 showing the cast source, first target, damage initiator, damage target and amount alongside the existing buff instance and recipient. The immutable report can supply this without another launch.",
      "title": "Retain the actor IDs linking the first damage event to the FX removal",
      "trigger": "A reviewer checks whether the product's first damaging hit belongs to the caster and recipient identified by the independent FX observer."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "Both recorded intakes now include the package, session digest and expected and measured provider DLL hashes. Their verification times precede acquisition, and the runner calls the resolver before entering the lease. This establishes the previously missing ordering for the recorded pair."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The revised hook compares the helper's actual view and prefab by reference. Both phases record the first cast target as their native recipient and the same buff instance. The focused test exercised wrong non-null view and prefab controls."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "Both checked-in sessions require their named observation. The candidate predicate rejected a missing file, missing named result, wrong termination name and failed cleanup. The product-exit fallback now adds a launch problem when the required result is missing. R2-F1 concerns an older result that is present and passes under the same name."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r02-c391d2",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "On the recorded pinned pair, the private buff matched the loaded donor's start link and empty removal link. The first target received Daze00_Cycle(Clone), and the same buff's removal passed a null prefab and spawned no object. The product recorded two successful casts, 16 damage on the first terminal and independent expiry on the second. The absent control retained two empty links. Both sessions recorded restoration of the registry, owner installation, all 95 owner saves and harness isolation.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether to accept the RISK-07 disposition for CowWithHat 1.4.5 with CotW 1.14.4c-2.1 after the required corrections are verified."
    ],
    "scope_reviewed": "The final RISK-07 child contract C1\u2013C4, including the round-two repair, its normal launch path and the attributed evidence. The product source matches the launch master, and the empty removal link agrees with the loaded donor.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
