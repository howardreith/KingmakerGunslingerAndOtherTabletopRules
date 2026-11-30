<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r05-review part=1/1 sha256=9978d77ab93e511fef217c99225236e3face3c892cd341a3e547967b112e2475 -->
### Codex GPT-6.2 Astra — review — round 5 — candidate `d063ae3bf5`

**Decision:** `changes_required` — All three round 4 fixes are verified. One profile-binding defect remains. The runner can resolve one CotW directory and launch another with different settings while reporting the same provider identity. That leaves C1 admission and the C2 matched control incomplete.

## Continuation for Codex

Bind the selected provider directories to the file manifests already produced by the compatibility resolver. Check the pristine inputs before acquiring the lease and retain that identity through the existing transactional swap. An offline control that changes only CotW settings can demonstrate the refusal. Record a comparable CotW content digest for both canonical recipes. Keep the correction within the two save-free Suggestion sessions and preserve the native observations under their original runner and artifact identities.

#### Findings

**R5-F1** · P2 · defect · blocks readiness — CotW settings can differ between the resolved profile and the launched copy
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:233`; acceptance: C1, C2
- Trigger: A disposable copy retains CotW settings from an earlier configuration while its DLL and Info.json match the legitimate reference.
- Expected: The provider files selected for launch match the resolved reference profile before lease acquisition and after staging. Both sessions can establish that they used the same CotW inputs.
- Actual: Resolve-LcSuggestionIntake retains Info.json and assembly identities from the resolver. Set-LcGameCopyMods recursively copies the provider from .lab-pristine, and Verify-LcSuggestionModSet rechecks only Info.json and the selected DLL. A different CallOfTheWild/settings.json therefore reaches the game and produces the same recorded provider identity.
- Why it blocks / does not: A dependency setting can vary alongside CowWithHat presence while both sessions still qualify as a matched comparison. This affects the pre-lease profile contract and the reproducibility of the control. The recorded FX observations themselves show no demonstrated gameplay error.
- Requested correction: Carry the resolved provider directory's content identity into the pristine, prepared and placed checks. Retain a compact digest that lets the absent and present records compare their common CotW input.
- Requested evidence: Keep the admitted CotW DLL and Info.json unchanged and vary only settings.json in an offline pristine fixture. Show refusal before the lease, admission of both matching canonical inputs, and rollback if the same difference appears during staging.

#### Prior finding assessments

- **R4-F1** — `fix_verified` — The pre-lease reader independently requires the f1e6bad3… harness digest and hashes the supplied DLL. Both native sessions identify those exact bytes. The offline checks reject a non-assembly with a self-consistent local receipt and admit the qualified build.
- **R4-F2** — `fix_verified` — The prepared and placed checks now run while the previous Mods tree is recoverable. The offline test changes the placed harness manifest, verifies restoration of the complete previous file manifest and sentinel, and checks cleanup. The matching case commits successfully.
- **R4-F3** — `fix_verified` — The reference, pristine and staged checks use independent release manifest digests for CotW and CowWithHat. The recorded control keeps the CotW DLL unchanged, substitutes the same wrong entry point in both manifests and receives a pre-lease refusal. Both original manifests admit.

#### Evidence assessment

- **Inspected:** The enrolled C1–C4 mission, applicable repository instructions, developer report, pending findings and repair diff from fbfa47c2 to d063ae3b.; The compatibility profile resolver, Suggestion intake, transactional Mods swap, offline safety cases and dated admission receipts.; Both canonical recipes and the pinned native record, including provider identities, final effect links, cast and damage actors, expiry observations and restoration.
- **Executed verification:** The controller recorded production compilation and 2 of 2 selected Suggestion tests passing at d063ae3b in 2.4 seconds.; The dated offline receipt at b832ce5f records 134 checks passing, zero failures and all 76 required scenarios executed in 6.38 seconds. I verified the safety script's SHA-256 against the receipt. Only documentation and evidence changed between that commit and H.; The guarded native records from runner 526bb53f report separate absent and present sessions of 90 and 534 seconds. Both record the same product ZIP, harness DLL and CotW DLL. Both record verified registry and harness restoration, an unchanged owner installation and 95 unchanged owner saves.
- **Source inspection only:** Traced the harness and provider pins through pre-lease admission and both verification calls inside the rollback scope.; Compared the Suggestion route with the existing compatibility transaction. The resolver computes a whole-directory sourceManifest. The standard transaction compares the copied directory against it. The Suggestion route drops that field before checking its separate pristine copy.
- **Required gaps:** The Suggestion admission and staging records lack a comparison between each resolved provider directory and the directory used to launch. The retained pair identifies the common CotW assembly and loader manifest but supplies no comparable identity for its settings and other files.
- **Limitations:** The independent review was read-only. The native pair predates the guard repairs. Git comparison confirms that the native observer and session recipes stayed unchanged.; The developer report labels 9c283295… as the focused receipt digest. The controller identifies it as the gate log digest. The supplied JSON receipt hashes to 3f46191c….

#### Summary

- **Delivered behavior:** The native absent control recorded two empty private effect links. With CowWithHat present, the donor and private buff shared the Daze start link and an empty removal link. The first real cast spawned Daze on the recorded recipient. A 15-damage hit removed that same buff instance without a removal prefab. The sibling instance expired at its deadline with zero recipient damage events. The empty removal link agrees with the donor contract.
- **Scope reviewed:** Final RISK-07 acceptance C1–C4 for the declared CowWithHat 1.4.5 and CotW 1.14.4c-2.1 profile, its absent control and the round 4 guard repairs.
- **Pending later-phase work:** none
- **Unresolved questions:** Do retained records from the native pair contain provider directory manifests that can establish the common CotW configuration retrospectively?
- **Remaining owner review:** After the profile-binding correction, judge acceptance of the scoped RISK-07 evidence and the disposition of draft PR #240.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22e31-d7a0-7ab0-9810-298274f6145c`, duration 534.0s, response sha256 `f9814bdc3aee329f98bb67914d291cc91973549f53b8c4208528bfab203403fe`, request `kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r05-57eef6`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "d063ae3bf573f9d7655c56298f30e0140375746a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "All three round 4 fixes are verified. One profile-binding defect remains. The runner can resolve one CotW directory and launch another with different settings while reporting the same provider identity. That leaves C1 admission and the C2 matched control incomplete.\n\n## Continuation for Codex\n\nBind the selected provider directories to the file manifests already produced by the compatibility resolver. Check the pristine inputs before acquiring the lease and retain that identity through the existing transactional swap. An offline control that changes only CotW settings can demonstrate the refusal. Record a comparable CotW content digest for both canonical recipes. Keep the correction within the two save-free Suggestion sessions and preserve the native observations under their original runner and artifact identities.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller recorded production compilation and 2 of 2 selected Suggestion tests passing at d063ae3b in 2.4 seconds.",
      "The dated offline receipt at b832ce5f records 134 checks passing, zero failures and all 76 required scenarios executed in 6.38 seconds. I verified the safety script's SHA-256 against the receipt. Only documentation and evidence changed between that commit and H.",
      "The guarded native records from runner 526bb53f report separate absent and present sessions of 90 and 534 seconds. Both record the same product ZIP, harness DLL and CotW DLL. Both record verified registry and harness restoration, an unchanged owner installation and 95 unchanged owner saves."
    ],
    "inspected": [
      "The enrolled C1\u2013C4 mission, applicable repository instructions, developer report, pending findings and repair diff from fbfa47c2 to d063ae3b.",
      "The compatibility profile resolver, Suggestion intake, transactional Mods swap, offline safety cases and dated admission receipts.",
      "Both canonical recipes and the pinned native record, including provider identities, final effect links, cast and damage actors, expiry observations and restoration."
    ],
    "limitations": [
      "The independent review was read-only. The native pair predates the guard repairs. Git comparison confirms that the native observer and session recipes stayed unchanged.",
      "The developer report labels 9c283295\u2026 as the focused receipt digest. The controller identifies it as the gate log digest. The supplied JSON receipt hashes to 3f46191c\u2026."
    ],
    "required_gaps": [
      "The Suggestion admission and staging records lack a comparison between each resolved provider directory and the directory used to launch. The retained pair identifies the common CotW assembly and loader manifest but supplies no comparable identity for its settings and other files."
    ],
    "source_inspection_only": [
      "Traced the harness and provider pins through pre-lease admission and both verification calls inside the rollback scope.",
      "Compared the Suggestion route with the existing compatibility transaction. The resolver computes a whole-directory sourceManifest. The standard transaction compares the copied directory against it. The Suggestion route drops that field before checking its separate pristine copy."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C1",
        "C2"
      ],
      "actual": "Resolve-LcSuggestionIntake retains Info.json and assembly identities from the resolver. Set-LcGameCopyMods recursively copies the provider from .lab-pristine, and Verify-LcSuggestionModSet rechecks only Info.json and the selected DLL. A different CallOfTheWild/settings.json therefore reaches the game and produces the same recorded provider identity.",
      "blocking_rationale": "A dependency setting can vary alongside CowWithHat presence while both sessions still qualify as a matched comparison. This affects the pre-lease profile contract and the reproducibility of the control. The recorded FX observations themselves show no demonstrated gameplay error.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The provider files selected for launch match the resolved reference profile before lease acquisition and after staging. Both sessions can establish that they used the same CotW inputs.",
      "id": "R5-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 233
      },
      "priority": "P2",
      "requested_correction": "Carry the resolved provider directory's content identity into the pristine, prepared and placed checks. Retain a compact digest that lets the absent and present records compare their common CotW input.",
      "requested_evidence": "Keep the admitted CotW DLL and Info.json unchanged and vary only settings.json in an offline pristine fixture. Show refusal before the lease, admission of both matching canonical inputs, and rollback if the same difference appears during staging.",
      "title": "CotW settings can differ between the resolved profile and the launched copy",
      "trigger": "A disposable copy retains CotW settings from an earlier configuration while its DLL and Info.json match the legitimate reference."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "The pre-lease reader independently requires the f1e6bad3\u2026 harness digest and hashes the supplied DLL. Both native sessions identify those exact bytes. The offline checks reject a non-assembly with a self-consistent local receipt and admit the qualified build."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F2",
      "rationale": "The prepared and placed checks now run while the previous Mods tree is recoverable. The offline test changes the placed harness manifest, verifies restoration of the complete previous file manifest and sentinel, and checks cleanup. The matching case commits successfully."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F3",
      "rationale": "The reference, pristine and staged checks use independent release manifest digests for CotW and CowWithHat. The recorded control keeps the CotW DLL unchanged, substitutes the same wrong entry point in both manifests and receives a pre-lease refusal. Both original manifests admit."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r05-57eef6",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The native absent control recorded two empty private effect links. With CowWithHat present, the donor and private buff shared the Daze start link and an empty removal link. The first real cast spawned Daze on the recorded recipient. A 15-damage hit removed that same buff instance without a removal prefab. The sibling instance expired at its deadline with zero recipient damage events. The empty removal link agrees with the donor contract.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "After the profile-binding correction, judge acceptance of the scoped RISK-07 evidence and the disposition of draft PR #240."
    ],
    "scope_reviewed": "Final RISK-07 acceptance C1\u2013C4 for the declared CowWithHat 1.4.5 and CotW 1.14.4c-2.1 profile, its absent control and the round 4 guard repairs.",
    "unresolved_questions": [
      "Do retained records from the native pair contain provider directory manifests that can establish the common CotW configuration retrospectively?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
