<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r04-review part=1/1 sha256=81b077a53fb56ad642410560da7fdcd86621654c513c9bef82f10f47fa3bbc76 -->
### Codex GPT-6.2 Astra — review — round 4 — candidate `fbfa47c251`

**Decision:** `changes_required` — The native records establish the Suggestion effect outcome for the tested pair. Three defects remain in its reproduction path. Admission can accept an unusable harness or provider entry point, and a staged-file refusal can discard the disposable copy’s previous Mods directory.

## Continuation for Codex

Bind harness admission to the qualified isolation build and provider admission to independently verified loader metadata. Keep the previous Mods directory recoverable until all Suggestion staging checks pass. Exercise these cases offline through the affected admission and staging paths, then run the required focused gate on the corrected commit. Preserve the existing native records under their original identities. The observed donor and private effect links agree, so the evidence calls for no gameplay repair or broader provider qualification.

#### Findings

**R4-F1** · P1 · defect · blocks readiness — A matching local receipt can qualify a DLL that cannot isolate the game
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:82`; acceptance: C1, C3
- Trigger: The same harness source is built against a different loader reference directory, or a supplied DLL and its receipt consistently identify the wrong bytes.
- Expected: Before taking the lease, the runner establishes that the supplied DLL is the isolation-capable build selected for these recipes.
- Actual: The builder records whichever references it receives. The reader checks the Git subtree and repository manifest, ignores the receipt’s references, and compares the DLL only with the digest supplied beside it. The passing safety case at Test-LoaderCompatSafety.ps1 lines 120–126 admits a plain-text file as the harness DLL with no reference list.
- Why it blocks / does not: If UMM cannot load the admitted DLL, HarnessMain.Load cannot redirect saves and the area cache. Kingmaker still receives the independent product request, and the runner detects the missing harness only after launch.
- Requested correction: For the two Suggestion recipes, validate the DLL against an independent qualified build identity. The recorded native DLL digest is available for this exact reader. An alternative build-validation path must establish the actual assembly and its pinned build inputs.
- Requested evidence: Show the recorded f1e6bad3… harness admitting and the existing non-assembly fixture refusing before lease acquisition despite its matching local digest. Include a different-reference build control if admission permits rebuilt binaries.

**R4-F2** · P2 · defect · blocks readiness — Staged-file verification runs after the rollback copy is deleted
- Location: `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:205`; acceptance: C1, C3
- Trigger: The harness output or pristine provider files change between pre-lease admission and copying into the disposable game.
- Expected: A failed Suggestion staging check leaves the previous Mods directory intact or restores it before releasing the transaction.
- Actual: Set-LcGameCopyMods swaps in the prepared tree and deletes the previous directory at LoaderCompat.Common.ps1 line 328. The runner checks the staged harness and providers only after that function returns. A mismatch stops launch, but ownership completion cannot restore the deleted tree.
- Why it blocks / does not: A failed destination check leaves the rejected files installed in the disposable copy and loses its previous Mods contents. This breaks the rollback behavior exercised for other staging failures by Test-CandidateAdmission.ps1.
- Requested correction: Run the harness and provider staging checks inside the existing transactional swap while the previous tree can still be restored.
- Requested evidence: Use the offline staging path with a sentinel in the previous Mods directory. Show that a staged mismatch prevents launch, preserves the sentinel and previous contents, and cleans the failed staging tree. Retain the matching success case.

**R4-F3** · P2 · defect · blocks readiness — Matching provider manifests can both name an incorrect entry point
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:209`; acceptance: C1
- Trigger: A reference folder contains the pinned CowWithHat DLL and a stale Info.json, and that folder is copied into the pristine intake as documented.
- Expected: Admission verifies the loader entry point against the legitimate provider identity before acquiring the runtime.
- Actual: The expected entryMethod and referenceManifestSha256 both come from the supplied reference manifest. The profile independently pins the provider ID, version, assembly name and DLL hash. It supplies no independent check of the entry point. Matching reference and pristine manifests therefore pass even when UMM cannot invoke the named method.
- Why it blocks / does not: The guard can declare an unusable provider runtime-capable and acquire the lease. The in-process active/loaded check detects the error after the point at which C1 requires admission to finish.
- Requested correction: Validate the selected providers’ loader metadata against independently verified release metadata or the known manifest digests, then retain the existing pristine, staged and loaded comparisons.
- Requested evidence: With the pinned DLL unchanged, show that the same incorrect entry point in both the reference and pristine copies refuses before acquisition. Show that the original provider manifests continue to admit the two canonical modes.

#### Prior finding assessments

- **R3-F1** — `fix_verified` — Both ancestor recipes contain kmgSuggestionEffects. The runner now selects that operation before package or lease admission and requires the declared profile, reference root and pinned recipe. The dated receipt records both ancestor refusals and both canonical admissions. The safety suite also covers an unrelated generic session.
- **R3-F2** — `fix_verified` — The reported stale-manifest trigger is fixed. The reader compares Info.json with the repository manifest and checks its assembly and entry point before acquisition. A staged mismatch prevents launch. R4-F1 concerns which DLL builds can receive admission, and R4-F2 concerns rollback after a staged refusal.
- **R3-F3** — `fix_verified` — The new receipt supplies the command, source commit, matching script digest, UTC start and end, duration, zero exit and captured 129/129 result with 71/71 required scenarios. It explicitly dates the run after the native pair, satisfying the requested fallback for the missing historical record.

#### Evidence assessment

- **Inspected:** The enrolled C1–C4 mission, repository instructions, developer report, transcript pointer, controller gate receipt and prior findings ledger.; The repair diff from e07423107 to fbfa47c25, the ancestor and current recipes, and the new build-receipt, routing and staging checks.; The provider resolver, transactional Mods swap, ownership completion, existing staging rollback tests and native evidence projections. These establish what supplies each expected identity and what survives a staging refusal.
- **Executed verification:** The controller receipt for fbfa47c251995da33f8322ade91a6d0925fe0dc9 records successful production compilation and 2 of 2 selected Suggestion tests, exit 0 in 3.7 seconds.; The dated offline receipt for 590ecda45 records 129 passes, zero failures and 71 of 71 required scenarios in 6.5075733 seconds. Its safety-script SHA-256 matches the reviewed file. Only documentation and evidence changed between that commit and H.; The native receipts under runner 526bb53fc record separate 90-second absent and 534-second present launches. Both profile verification times precede lease acquisition. The admitted and resolved package hashes match across the pair, and the loaded provider hashes match their staged assemblies.; I cross-checked the recorded actors and buff instance. The first successful cast, 15-damage hit and native FX rows identify the same caster and recipient. Instance -1352718080 spawned Daze00_Cycle(Clone) at start and produced no removal prefab. The sibling persisted through the hit and expired across its recorded deadline with zero recipient damage events.; Both native sessions record completed transactions, restored registry and harness isolation, an unchanged owner installation and 95 unchanged owner saves. I also verified the repository manifest and recipe hashes and the common harness Git tree across the native and corrected sources.
- **Source inspection only:** Traced the harness build and reader, including the passing fixture that supplies plain text as the DLL, and checked how the provider resolver derives the expected manifest and entry point.; Traced the staged checks past deletion of the previous Mods directory. The supplied mismatch tests call the file assertion directly and do not exercise that rollback path.
- **Required gaps:** Demonstrate pre-lease refusal of a harness with a matching local receipt that lacks the qualified binary or build identity.; Demonstrate pre-lease refusal when the reference and pristine provider manifests agree on an incorrect entry point.; Demonstrate through the actual staging path that a harness or provider mismatch preserves the disposable copy’s previous Mods tree.
- **Limitations:** The native observations come from the retained structured records. The read-only review did not rerun Kingmaker, compile assemblies or inspect the private binaries.; The corrected offline checks followed the native pair. They establish the later guard results. The historical 119-check run still lacks a dated pre-launch receipt.; The constrained review shell prevented an independent routing-function replay. The legacy verdicts are supported by the dated receipt and inspection of the actual ancestor recipes and current dispatch.

#### Summary

- **Delivered behavior:** The matched absent control retained two empty private links. With CowWithHat 1.4.5 and CotW 1.14.4c-2.1, the donor and private buff shared the Daze start asset and an empty removal link. The real cast, damage removal and separate expiry support the recorded lifecycle. The empty removal link agrees with the provider contract.
- **Scope reviewed:** Final RISK-07 checkpoint, C1–C4, covering the three pending repairs, their admission and rollback behavior, and the evidence for the exact native pair.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** After the guard corrections, decide whether to accept the scoped RISK-07 result and how to dispose of draft PR #240.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22e22-2450-7f41-8c35-3c9663c8015a`, duration 606.0s, response sha256 `6d7d29fea19da20241539f1218f21792395738cdfc3b43f499d959b36cdb448f`, request `kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r04-f906fd`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "fbfa47c251995da33f8322ade91a6d0925fe0dc9",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native records establish the Suggestion effect outcome for the tested pair. Three defects remain in its reproduction path. Admission can accept an unusable harness or provider entry point, and a staged-file refusal can discard the disposable copy\u2019s previous Mods directory.\n\n## Continuation for Codex\n\nBind harness admission to the qualified isolation build and provider admission to independently verified loader metadata. Keep the previous Mods directory recoverable until all Suggestion staging checks pass. Exercise these cases offline through the affected admission and staging paths, then run the required focused gate on the corrected commit. Preserve the existing native records under their original identities. The observed donor and private effect links agree, so the evidence calls for no gameplay repair or broader provider qualification.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for fbfa47c251995da33f8322ade91a6d0925fe0dc9 records successful production compilation and 2 of 2 selected Suggestion tests, exit 0 in 3.7 seconds.",
      "The dated offline receipt for 590ecda45 records 129 passes, zero failures and 71 of 71 required scenarios in 6.5075733 seconds. Its safety-script SHA-256 matches the reviewed file. Only documentation and evidence changed between that commit and H.",
      "The native receipts under runner 526bb53fc record separate 90-second absent and 534-second present launches. Both profile verification times precede lease acquisition. The admitted and resolved package hashes match across the pair, and the loaded provider hashes match their staged assemblies.",
      "I cross-checked the recorded actors and buff instance. The first successful cast, 15-damage hit and native FX rows identify the same caster and recipient. Instance -1352718080 spawned Daze00_Cycle(Clone) at start and produced no removal prefab. The sibling persisted through the hit and expired across its recorded deadline with zero recipient damage events.",
      "Both native sessions record completed transactions, restored registry and harness isolation, an unchanged owner installation and 95 unchanged owner saves. I also verified the repository manifest and recipe hashes and the common harness Git tree across the native and corrected sources."
    ],
    "inspected": [
      "The enrolled C1\u2013C4 mission, repository instructions, developer report, transcript pointer, controller gate receipt and prior findings ledger.",
      "The repair diff from e07423107 to fbfa47c25, the ancestor and current recipes, and the new build-receipt, routing and staging checks.",
      "The provider resolver, transactional Mods swap, ownership completion, existing staging rollback tests and native evidence projections. These establish what supplies each expected identity and what survives a staging refusal."
    ],
    "limitations": [
      "The native observations come from the retained structured records. The read-only review did not rerun Kingmaker, compile assemblies or inspect the private binaries.",
      "The corrected offline checks followed the native pair. They establish the later guard results. The historical 119-check run still lacks a dated pre-launch receipt.",
      "The constrained review shell prevented an independent routing-function replay. The legacy verdicts are supported by the dated receipt and inspection of the actual ancestor recipes and current dispatch."
    ],
    "required_gaps": [
      "Demonstrate pre-lease refusal of a harness with a matching local receipt that lacks the qualified binary or build identity.",
      "Demonstrate pre-lease refusal when the reference and pristine provider manifests agree on an incorrect entry point.",
      "Demonstrate through the actual staging path that a harness or provider mismatch preserves the disposable copy\u2019s previous Mods tree."
    ],
    "source_inspection_only": [
      "Traced the harness build and reader, including the passing fixture that supplies plain text as the DLL, and checked how the provider resolver derives the expected manifest and entry point.",
      "Traced the staged checks past deletion of the previous Mods directory. The supplied mismatch tests call the file assertion directly and do not exercise that rollback path."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C1",
        "C3"
      ],
      "actual": "The builder records whichever references it receives. The reader checks the Git subtree and repository manifest, ignores the receipt\u2019s references, and compares the DLL only with the digest supplied beside it. The passing safety case at Test-LoaderCompatSafety.ps1 lines 120\u2013126 admits a plain-text file as the harness DLL with no reference list.",
      "blocking_rationale": "If UMM cannot load the admitted DLL, HarnessMain.Load cannot redirect saves and the area cache. Kingmaker still receives the independent product request, and the runner detects the missing harness only after launch.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Before taking the lease, the runner establishes that the supplied DLL is the isolation-capable build selected for these recipes.",
      "id": "R4-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 82
      },
      "priority": "P1",
      "requested_correction": "For the two Suggestion recipes, validate the DLL against an independent qualified build identity. The recorded native DLL digest is available for this exact reader. An alternative build-validation path must establish the actual assembly and its pinned build inputs.",
      "requested_evidence": "Show the recorded f1e6bad3\u2026 harness admitting and the existing non-assembly fixture refusing before lease acquisition despite its matching local digest. Include a different-reference build control if admission permits rebuilt binaries.",
      "title": "A matching local receipt can qualify a DLL that cannot isolate the game",
      "trigger": "The same harness source is built against a different loader reference directory, or a supplied DLL and its receipt consistently identify the wrong bytes."
    },
    {
      "acceptance_ids": [
        "C1",
        "C3"
      ],
      "actual": "Set-LcGameCopyMods swaps in the prepared tree and deletes the previous directory at LoaderCompat.Common.ps1 line 328. The runner checks the staged harness and providers only after that function returns. A mismatch stops launch, but ownership completion cannot restore the deleted tree.",
      "blocking_rationale": "A failed destination check leaves the rejected files installed in the disposable copy and loses its previous Mods contents. This breaks the rollback behavior exercised for other staging failures by Test-CandidateAdmission.ps1.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A failed Suggestion staging check leaves the previous Mods directory intact or restores it before releasing the transaction.",
      "id": "R4-F2",
      "location": {
        "file": "scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1",
        "line": 205
      },
      "priority": "P2",
      "requested_correction": "Run the harness and provider staging checks inside the existing transactional swap while the previous tree can still be restored.",
      "requested_evidence": "Use the offline staging path with a sentinel in the previous Mods directory. Show that a staged mismatch prevents launch, preserves the sentinel and previous contents, and cleans the failed staging tree. Retain the matching success case.",
      "title": "Staged-file verification runs after the rollback copy is deleted",
      "trigger": "The harness output or pristine provider files change between pre-lease admission and copying into the disposable game."
    },
    {
      "acceptance_ids": [
        "C1"
      ],
      "actual": "The expected entryMethod and referenceManifestSha256 both come from the supplied reference manifest. The profile independently pins the provider ID, version, assembly name and DLL hash. It supplies no independent check of the entry point. Matching reference and pristine manifests therefore pass even when UMM cannot invoke the named method.",
      "blocking_rationale": "The guard can declare an unusable provider runtime-capable and acquire the lease. The in-process active/loaded check detects the error after the point at which C1 requires admission to finish.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Admission verifies the loader entry point against the legitimate provider identity before acquiring the runtime.",
      "id": "R4-F3",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 209
      },
      "priority": "P2",
      "requested_correction": "Validate the selected providers\u2019 loader metadata against independently verified release metadata or the known manifest digests, then retain the existing pristine, staged and loaded comparisons.",
      "requested_evidence": "With the pinned DLL unchanged, show that the same incorrect entry point in both the reference and pristine copies refuses before acquisition. Show that the original provider manifests continue to admit the two canonical modes.",
      "title": "Matching provider manifests can both name an incorrect entry point",
      "trigger": "A reference folder contains the pinned CowWithHat DLL and a stale Info.json, and that folder is copied into the pristine intake as documented."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "Both ancestor recipes contain kmgSuggestionEffects. The runner now selects that operation before package or lease admission and requires the declared profile, reference root and pinned recipe. The dated receipt records both ancestor refusals and both canonical admissions. The safety suite also covers an unrelated generic session."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F2",
      "rationale": "The reported stale-manifest trigger is fixed. The reader compares Info.json with the repository manifest and checks its assembly and entry point before acquisition. A staged mismatch prevents launch. R4-F1 concerns which DLL builds can receive admission, and R4-F2 concerns rollback after a staged refusal."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F3",
      "rationale": "The new receipt supplies the command, source commit, matching script digest, UTC start and end, duration, zero exit and captured 129/129 result with 71/71 required scenarios. It explicitly dates the run after the native pair, satisfying the requested fallback for the missing historical record."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r04-f906fd",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The matched absent control retained two empty private links. With CowWithHat 1.4.5 and CotW 1.14.4c-2.1, the donor and private buff shared the Daze start asset and an empty removal link. The real cast, damage removal and separate expiry support the recorded lifecycle. The empty removal link agrees with the provider contract.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "After the guard corrections, decide whether to accept the scoped RISK-07 result and how to dispose of draft PR #240."
    ],
    "scope_reviewed": "Final RISK-07 checkpoint, C1\u2013C4, covering the three pending repairs, their admission and rollback behavior, and the evidence for the exact native pair.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
