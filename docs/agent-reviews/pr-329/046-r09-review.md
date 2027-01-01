<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r09-review part=1/1 sha256=cedec66ce025aa0edd3bb816900178b9d8b29bfb85984b1361d91724419ce113 -->
### Codex GPT-6.3 Astra — review — round 9 — candidate `1f9f58f8ff`

**Decision:** `changes_required` — All three round 8 repairs are verified. Two additional defects affect installation protection. A competing receipt can appear before profile staging, and the new registry receipt can misrepresent or prevent exact recovery.

Continuation for Claude
Address R9-F1 by checking pending obligations under the compatibility lock before moving the installed Mods tree. Preserve the continuous ownership established by this repair. Address R9-F2 by making the recorded intake, recovered values and actual readback use consistent, exact representations. Demonstrate both corrections with redirected offline fixtures, including an intervening receipt, Unicode settings and an empty key. Retain the existing failed-entry, independent cleanup and recovery controls. Respect the owner's authorization, validation limits and any stop instructions. This review grants no additional validation budget or authority for live settings changes, game launches, packaging or release.

#### Findings

**R9-F1** · P1 · defect · blocks readiness — A competing receipt can appear after admission and still permit installation staging
- Location: `scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:424`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1; origin: repair_regression (At 81f0376b3 the protected profile reserved the shared UMM receipt before entering the profile. Moving that reservation past deployment fixes the stale configuration intake but removes the exclusion that previously prevented this overlap. The new unlocked precheck does not replace it.); continues R8-F1, R8-F2
- Consequence: An adjacent guarded wrapper can fingerprint or back up a temporarily staged mod as the owner's intake. Its later restoration can then replace the actual owner installation with that staged copy. Even when no backup overlaps, the protected profile has already mutated the installation despite a pending obligation.
- Evidence: Invoke-KingmakerCompatibilityProfile.ps1 lines 424-433 and 559-566 bracket profile entry and deployment. CompatibilityProfile.Common.ps1 lines 452 and 493-499 acquire the lock and replace Mods before OwnerConfiguration.Common.ps1 line 99 repeats admission. Invoke-ExpandedSummoningRuntimeScenario.ps1 lines 159-181 publish a UMM receipt under a short lease, release it and fingerprint and copy the live mod. Lines 641-655 use that snapshot for restoration. The new entry tests exercise an occupied lock, but omit a receipt published by a lease that has already ended.
- Trigger: A protected profile passes its initial check. Before it obtains the compatibility lock, the Expanded Summoning wrapper takes its short backup lease, publishes its pending UMM receipt and releases the lease. The profile acquires the now-free lock while the other wrapper is taking its live installation snapshot.
- Expected: Once the compatibility lock is acquired, the protected request establishes that no competing configuration receipt is pending before any installation staging. Its ownership then remains continuous through configuration intake and completion.
- Actual: The initial pending-receipt check runs without ownership. The second check under the profile lease runs only after profile staging and Deploy-Local. A receipt published in between therefore prevents launch but still allows the protected runner to replace the installed Mods tree.
- Why it blocks / does not: The protected routes must refuse outstanding restoration obligations before staging. The repository contains a real adjacent caller that releases its short coordination lease while retaining precisely this receipt and taking its installation snapshot.
- Requested correction: Make the pending-receipt decision under the actual compatibility ownership before the first installation mutation. Keep the prelaunch intake under continuous ownership and preserve the competing receipt without completing or replacing it.
- Requested evidence: Extend the redirected entry fixture to create a real competing UMM backup under a short lease after the initial check, then release that lease while leaving its receipt pending. Demonstrate refusal before Mods replacement or deployment, zero launches, unchanged competing receipt and unchanged owner configuration. Include the equivalent intervening registry obligation and retain normal entry controls.

**R9-F2** · P2 · defect · blocks readiness — Registry receipt verification and recovery use inconsistent representations
- Location: `scripts/compatibility/OwnerConfiguration.Common.ps1:139`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/OwnerConfiguration.Common.ps1; origin: repair_regression (The repair introduces the durable receipt, its recovery reader and the transition to restored that records a purported observed digest. Although the earlier in-memory comparison also used -cne, this change makes it responsible for clearing the persistent recovery obligation and adds a new encoding-dependent recovery path.); continues R8-F2
- Consequence: A linguistically equivalent but different stored string can clear the pending receipt and produce a false exact-restoration verdict. Conversely, a valid non-ASCII intake can fail its digest check during recovery, and an empty key can remain perpetually pending even after its values have been restored.
- Evidence: OwnerConfiguration.Common.ps1 lines 46-56, 102-111, 135-149, 184-197 and 212-218 use these inconsistent representations. On Windows PowerShell 5.1, serialized caf plus U+00E9 and cafe plus U+0301 compared equal with -ceq despite ordinal inequality. The default reader decoded UTF-8 C2 B7 as two characters, while explicit UTF-8 produced one. The empty-row pipeline produced [] at intake and [null] at verification. The repository's Test-LoaderCompatSafety.ps1 lines 664-673 and 743-747 already identify distinct Unicode registry spellings as unequal. The new fixture uses ASCII values and -ceq for its settings assertions.
- Trigger: A protected run encounters a registry string with non-ASCII data, an ordinally different Unicode spelling during readback, or an existing flat key with no values. Recovery follows a failed restoration, or completion attempts to certify the current values.
- Expected: Intake, disk recovery and live readback preserve identical registry names, types and value data, including Unicode and empty collections. A receipt becomes restored only when the actual readback matches the original intake exactly.
- Actual: The new receipt trusts PowerShell linguistic comparisons to establish exact restoration and assigns the intake hash to lastObservedSha256 without hashing the successful readback. The recovery reader also uses the Windows PowerShell default encoding for BOM-less UTF-8 files. Empty live snapshots are passed as a scalar null during verification, although the intake was recorded as an empty array.
- Why it blocks / does not: Clearing the recovery obligation requires an exact readback, and a valid recorded intake must remain recoverable. The new state transition can assert equality that the recorded digest would disprove, or prevent legitimate recovery indefinitely.
- Requested correction: Use explicit UTF-8 for the receipt and intake readers, preserve array shape consistently for live snapshots, and verify actual readback using ordinal equality or its independently computed canonical digest. Record the observed digest. Ensure unsupported intake shapes are refused safely before launch.
- Requested evidence: Use the temporary registry fixture on Windows PowerShell 5.1 to recover an intake containing non-ASCII string data after persistent write denial, distinguish composed and decomposed readbacks with an ordinal or byte-based oracle, and cover an existing empty key. Show that mismatched readback stays pending and verified recovery permits subsequent admission.

#### Prior finding assessments

- **R8-F1** — `fix_verified` — The authoritative registry and Params.xml copies now occur under the profile lease after successful entry. Failed entry has no configuration copy to restore, an intake failure releases the settings obligation without rewriting owner values, and both completion attempts precede lease disposal. Mixed selections with a separate summoning snapshot are refused. The redirected fixture covers successful and failed entry with intervening edits. R9-F1 concerns the distinct loss of pre-staging exclusion for competing receipts.
- **R8-F2** — `fix_verified` — A pending settings receipt linked to the intake and digest is written before launch. Persistent registry write failure retains that obligation through both attempts while UMM and Mods cleanup proceed independently. The fixture exercises readable denied-write state, subsequent refusal after permissions return, competing ownership, later edits and verified recovery. The original failed-write baseline adoption is closed. R9-F2 concerns additional representation errors in the new recovery mechanism.
- **R8-F3** — `fix_verified` — Handoff lines 244-245 now accurately distinguish production compilation and filtered domain tests containing selected linked helpers from the separate complete harness build and the PowerShell fixtures. The candidate-bound gate log and project inputs agree.

#### Evidence assessment

- **Inspected:** The enrolled mission, controller request, developer report, prior ledger, repository instructions, six-file repair diff and candidate-bound gate artifacts.; The bt-fix-327 observations, transaction receipts, provider identities, time ledger and revised performance handoff.; The owner configuration and UMM protection helpers, profile runner, recovery command, redirected fixtures, compatibility transaction, deployment and adjacent Expanded Summoning backup and restoration paths.
- **Executed verification:** The controller's focused gate receipt and matching log SHA-256 confirm production compilation and 16 passing loader-compat domain tests out of 3,611 registered at 1f9f58f8ff57b150e2995422b2762cb9a71b34b5. Exit code was 0, duration was 3.5 seconds and the worktree remained unchanged.; Read-only Git checks confirmed the candidate identity, a clean repair diff check, identical product source trees at d11cb3c0e and H, and different harness trees.; Read-only checks of the committed DATA records confirmed the matching bt-fix-327 build identities, 27 case rows, nine cartridge cases, 27 Spellstrike trials and four disposable-copy receipts with matching registry backup and readback hashes.; Read-only Windows PowerShell 5.1 models reproduced the default Windows-1252 decoding of BOM-less UTF-8, linguistic equality of ordinally different serialized settings, and the empty-key discrepancy between [] and [null].
- **Source inspection only:** Traced profile entry, pending receipt admission, backup creation, both restoration attempts, independent cleanup, recovery and the mixed summoning selection refusal.; Inspected the new failure injection and denied-write fixture assertions, including recovery under competing ownership and refusal after a later settings edit.; Compared the gate script, linked domain project inputs and separate loader harness build with the corrected handoff.
- **Required gaps:** none
- **Limitations:** The foreground session transcript is withheld. The reported 82 protection checks, 49 fixture cleanup checks and other PowerShell and domain runs lack independently inspectable execution logs in this round.; The sandbox permitted source inspection and read-only models. I did not run the fixtures, build software, access the registry or installation, launch Kingmaker or inspect private DATA records.; The five historical native results belong to d11cb3c0e and harness ab736eee8e3e. They precede the current protection scripts and harness repairs.

#### Summary

- **Delivered behavior:** The DATA evidence supports the five historical bt-fix-327 gameplay scenarios, including the exact pistol payments, nested sword attack, four hand edits, paid controls, 33 paused observations, prepared casting and slot spending, and held-rider movement controls. The current repair corrects the original lease gap, persists registry recovery obligations and accurately describes the focused gate. Two additional installation-protection defects remain.
- **Scope reviewed:** Reviewed the complete round 8 repair against the enrolled mission and historical acceptance records. Adjacent inspections included profile resolution and lock acquisition, Mods staging and rollback, Deploy-Local, the runtime launcher, UMM recovery, the Expanded Summoning live-mod snapshot and restore sequence, registry serialization, fixture isolation, and gate and harness compilation inputs. Wider inspection was necessary because the repair moved the shared UMM reservation past installation staging.
- **Pending later-phase work:** none
- **Unresolved questions:** The current live installation state and the identity of whoever restored the earlier bt-fix-326 display and UMM changes remain unverified. The historical records disclose this limitation.
- **Remaining owner review:** Disposition of the historical 36-second native block overrun, subsequent validation costs, and the disclosed installed Acadamae log and engine-counter changes.; Authorization for any further validation or native block, including deferred scenarios and timing on frozen bytes.; Human visual acceptance, integration with current master, merge and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c37a-eeaf-7b12-9602-4914e0ad5900`, duration 570.6s, response sha256 `57345dedd23df7f69ad58444b46a24b1405d533e9916957e3121e6740a997fb3`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r09-5ece37`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1f9f58f8ff57b150e2995422b2762cb9a71b34b5",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "All three round 8 repairs are verified. Two additional defects affect installation protection. A competing receipt can appear before profile staging, and the new registry receipt can misrepresent or prevent exact recovery.\n\nContinuation for Claude\nAddress R9-F1 by checking pending obligations under the compatibility lock before moving the installed Mods tree. Preserve the continuous ownership established by this repair. Address R9-F2 by making the recorded intake, recovered values and actual readback use consistent, exact representations. Demonstrate both corrections with redirected offline fixtures, including an intervening receipt, Unicode settings and an empty key. Retain the existing failed-entry, independent cleanup and recovery controls. Respect the owner's authorization, validation limits and any stop instructions. This review grants no additional validation budget or authority for live settings changes, game launches, packaging or release.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller's focused gate receipt and matching log SHA-256 confirm production compilation and 16 passing loader-compat domain tests out of 3,611 registered at 1f9f58f8ff57b150e2995422b2762cb9a71b34b5. Exit code was 0, duration was 3.5 seconds and the worktree remained unchanged.",
      "Read-only Git checks confirmed the candidate identity, a clean repair diff check, identical product source trees at d11cb3c0e and H, and different harness trees.",
      "Read-only checks of the committed DATA records confirmed the matching bt-fix-327 build identities, 27 case rows, nine cartridge cases, 27 Spellstrike trials and four disposable-copy receipts with matching registry backup and readback hashes.",
      "Read-only Windows PowerShell 5.1 models reproduced the default Windows-1252 decoding of BOM-less UTF-8, linguistic equality of ordinally different serialized settings, and the empty-key discrepancy between [] and [null]."
    ],
    "inspected": [
      "The enrolled mission, controller request, developer report, prior ledger, repository instructions, six-file repair diff and candidate-bound gate artifacts.",
      "The bt-fix-327 observations, transaction receipts, provider identities, time ledger and revised performance handoff.",
      "The owner configuration and UMM protection helpers, profile runner, recovery command, redirected fixtures, compatibility transaction, deployment and adjacent Expanded Summoning backup and restoration paths."
    ],
    "limitations": [
      "The foreground session transcript is withheld. The reported 82 protection checks, 49 fixture cleanup checks and other PowerShell and domain runs lack independently inspectable execution logs in this round.",
      "The sandbox permitted source inspection and read-only models. I did not run the fixtures, build software, access the registry or installation, launch Kingmaker or inspect private DATA records.",
      "The five historical native results belong to d11cb3c0e and harness ab736eee8e3e. They precede the current protection scripts and harness repairs."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Traced profile entry, pending receipt admission, backup creation, both restoration attempts, independent cleanup, recovery and the mixed summoning selection refusal.",
      "Inspected the new failure injection and denied-write fixture assertions, including recovery under competing ownership and refusal after a later settings edit.",
      "Compared the gate script, linked domain project inputs and separate loader harness build with the corrected handoff."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The initial pending-receipt check runs without ownership. The second check under the profile lease runs only after profile staging and Deploy-Local. A receipt published in between therefore prevents launch but still allows the protected runner to replace the installed Mods tree.",
      "basis": {
        "consequence": "An adjacent guarded wrapper can fingerprint or back up a temporarily staged mod as the owner's intake. Its later restoration can then replace the actual owner installation with that staged copy. Even when no backup overlaps, the protected profile has already mutated the installation despite a pending obligation.",
        "evidence": "Invoke-KingmakerCompatibilityProfile.ps1 lines 424-433 and 559-566 bracket profile entry and deployment. CompatibilityProfile.Common.ps1 lines 452 and 493-499 acquire the lock and replace Mods before OwnerConfiguration.Common.ps1 line 99 repeats admission. Invoke-ExpandedSummoningRuntimeScenario.ps1 lines 159-181 publish a UMM receipt under a short lease, release it and fingerprint and copy the live mod. Lines 641-655 use that snapshot for restoration. The new entry tests exercise an occupied lock, but omit a receipt published by a lease that has already ended.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "At 81f0376b3 the protected profile reserved the shared UMM receipt before entering the profile. Moving that reservation past deployment fixes the stale configuration intake but removes the exclusion that previously prevented this overlap. The new unlocked precheck does not replace it.",
        "reference": "file:scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "related_to": [
          "R8-F1",
          "R8-F2"
        ]
      },
      "blocking_rationale": "The protected routes must refuse outstanding restoration obligations before staging. The repository contains a real adjacent caller that releases its short coordination lease while retaining precisely this receipt and taking its installation snapshot.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the compatibility lock is acquired, the protected request establishes that no competing configuration receipt is pending before any installation staging. Its ownership then remains continuous through configuration intake and completion.",
      "id": "R9-F1",
      "location": {
        "file": "scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "line": 424
      },
      "priority": "P1",
      "requested_correction": "Make the pending-receipt decision under the actual compatibility ownership before the first installation mutation. Keep the prelaunch intake under continuous ownership and preserve the competing receipt without completing or replacing it.",
      "requested_evidence": "Extend the redirected entry fixture to create a real competing UMM backup under a short lease after the initial check, then release that lease while leaving its receipt pending. Demonstrate refusal before Mods replacement or deployment, zero launches, unchanged competing receipt and unchanged owner configuration. Include the equivalent intervening registry obligation and retain normal entry controls.",
      "title": "A competing receipt can appear after admission and still permit installation staging",
      "trigger": "A protected profile passes its initial check. Before it obtains the compatibility lock, the Expanded Summoning wrapper takes its short backup lease, publishes its pending UMM receipt and releases the lease. The profile acquires the now-free lock while the other wrapper is taking its live installation snapshot."
    },
    {
      "acceptance_ids": [],
      "actual": "The new receipt trusts PowerShell linguistic comparisons to establish exact restoration and assigns the intake hash to lastObservedSha256 without hashing the successful readback. The recovery reader also uses the Windows PowerShell default encoding for BOM-less UTF-8 files. Empty live snapshots are passed as a scalar null during verification, although the intake was recorded as an empty array.",
      "basis": {
        "consequence": "A linguistically equivalent but different stored string can clear the pending receipt and produce a false exact-restoration verdict. Conversely, a valid non-ASCII intake can fail its digest check during recovery, and an empty key can remain perpetually pending even after its values have been restored.",
        "evidence": "OwnerConfiguration.Common.ps1 lines 46-56, 102-111, 135-149, 184-197 and 212-218 use these inconsistent representations. On Windows PowerShell 5.1, serialized caf plus U+00E9 and cafe plus U+0301 compared equal with -ceq despite ordinal inequality. The default reader decoded UTF-8 C2 B7 as two characters, while explicit UTF-8 produced one. The empty-row pipeline produced [] at intake and [null] at verification. The repository's Test-LoaderCompatSafety.ps1 lines 664-673 and 743-747 already identify distinct Unicode registry spellings as unequal. The new fixture uses ASCII values and -ceq for its settings assertions.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduces the durable receipt, its recovery reader and the transition to restored that records a purported observed digest. Although the earlier in-memory comparison also used -cne, this change makes it responsible for clearing the persistent recovery obligation and adds a new encoding-dependent recovery path.",
        "reference": "file:scripts/compatibility/OwnerConfiguration.Common.ps1",
        "related_to": [
          "R8-F2"
        ]
      },
      "blocking_rationale": "Clearing the recovery obligation requires an exact readback, and a valid recorded intake must remain recoverable. The new state transition can assert equality that the recorded digest would disprove, or prevent legitimate recovery indefinitely.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Intake, disk recovery and live readback preserve identical registry names, types and value data, including Unicode and empty collections. A receipt becomes restored only when the actual readback matches the original intake exactly.",
      "id": "R9-F2",
      "location": {
        "file": "scripts/compatibility/OwnerConfiguration.Common.ps1",
        "line": 139
      },
      "priority": "P2",
      "requested_correction": "Use explicit UTF-8 for the receipt and intake readers, preserve array shape consistently for live snapshots, and verify actual readback using ordinal equality or its independently computed canonical digest. Record the observed digest. Ensure unsupported intake shapes are refused safely before launch.",
      "requested_evidence": "Use the temporary registry fixture on Windows PowerShell 5.1 to recover an intake containing non-ASCII string data after persistent write denial, distinguish composed and decomposed readbacks with an ordinal or byte-based oracle, and cover an existing empty key. Show that mismatched readback stays pending and verified recovery permits subsequent admission.",
      "title": "Registry receipt verification and recovery use inconsistent representations",
      "trigger": "A protected run encounters a registry string with non-ASCII data, an ordinally different Unicode spelling during readback, or an existing flat key with no values. Recovery follows a failed restoration, or completion attempts to certify the current values."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "The authoritative registry and Params.xml copies now occur under the profile lease after successful entry. Failed entry has no configuration copy to restore, an intake failure releases the settings obligation without rewriting owner values, and both completion attempts precede lease disposal. Mixed selections with a separate summoning snapshot are refused. The redirected fixture covers successful and failed entry with intervening edits. R9-F1 concerns the distinct loss of pre-staging exclusion for competing receipts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F2",
      "rationale": "A pending settings receipt linked to the intake and digest is written before launch. Persistent registry write failure retains that obligation through both attempts while UMM and Mods cleanup proceed independently. The fixture exercises readable denied-write state, subsequent refusal after permissions return, competing ownership, later edits and verified recovery. The original failed-write baseline adoption is closed. R9-F2 concerns additional representation errors in the new recovery mechanism."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F3",
      "rationale": "Handoff lines 244-245 now accurately distinguish production compilation and filtered domain tests containing selected linked helpers from the separate complete harness build and the PowerShell fixtures. The candidate-bound gate log and project inputs agree."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r09-5ece37",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The DATA evidence supports the five historical bt-fix-327 gameplay scenarios, including the exact pistol payments, nested sword attack, four hand edits, paid controls, 33 paused observations, prepared casting and slot spending, and held-rider movement controls. The current repair corrects the original lease gap, persists registry recovery obligations and accurately describes the focused gate. Two additional installation-protection defects remain.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Disposition of the historical 36-second native block overrun, subsequent validation costs, and the disclosed installed Acadamae log and engine-counter changes.",
      "Authorization for any further validation or native block, including deferred scenarios and timing on frozen bytes.",
      "Human visual acceptance, integration with current master, merge and release decisions."
    ],
    "scope_reviewed": "Reviewed the complete round 8 repair against the enrolled mission and historical acceptance records. Adjacent inspections included profile resolution and lock acquisition, Mods staging and rollback, Deploy-Local, the runtime launcher, UMM recovery, the Expanded Summoning live-mod snapshot and restore sequence, registry serialization, fixture isolation, and gate and harness compilation inputs. Wider inspection was necessary because the repair moved the shared UMM reservation past installation staging.",
    "unresolved_questions": [
      "The current live installation state and the identity of whoever restored the earlier bt-fix-326 display and UMM changes remain unverified. The historical records disclose this limitation."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
