<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r10-review part=1/1 sha256=10976a5ba6f773acee8fe7a837e141de9815bd79466a19b7e973609bb6fdd211 -->
### Codex GPT-6.3 Astra — review — round 10 — candidate `7f790efa31`

**Decision:** `ready_for_owner_review` — Both pending findings are resolved. Protected profiles check competing receipts under the shared lock before staging, and registry restoration now verifies the actual readback using a consistent representation. The candidate-bound focused gate passed. The historical DATA evidence remains correctly attributed, with the validation overrun and restoration exceptions disclosed. No blocking finding remains.

#### Findings

None.

#### Prior finding assessments

- **R9-F1** — `fix_verified` — The runner passes the protected configuration locations to profile entry. CompatibilityProfile.Common.ps1 lines 455–460 invoke admission after acquiring the shared lock and before transaction-directory creation, backup, Mods replacement or deployment. Refusal releases the owned lock. The runtime lease subsequently preserves ownership through intake and both restoration attempts. The fixture creates real competing UMM and settings obligations under a short lease and checks zero staging, deployment and launches, unchanged receipts and configuration, and lock release. Normal entry controls remain intact.
- **R9-F2** — `fix_verified` — OwnerConfiguration.Common.ps1 now uses ordinal name ordering and retention, validates registry kind and value shapes, normalizes empty snapshots to [], and reads the UTF-8 intake through the recovery reader before launch. Restoration hashes the observed values, records that digest and keeps the receipt pending on failure. Recovery refuses unreadable or newer state without explicit override. The fixture independently compares settings by encoded data and covers composed and decomposed text, non-ASCII recovery, empty keys and persistent write denial. Reduced PowerShell 5.1 checks corroborated the serialization and comparison behavior.

#### Evidence assessment

- **Inspected:** The enrolled mission, controller request, pending findings ledger, developer report, transcript guide and applicable repository instructions.; All eight files in the round 9 to round 10 repair diff.; The historical bt-fix-327 gameplay and restoration extracts, provider identities, timing ledger and updated handoff.
- **Executed verification:** Verified the detached HEAD, mission SHA-256, controller gate receipt and matching log SHA-256 on DATA.; The controller recorded production compilation and 16 of 3,611 domain tests passing with filter loader-compat at the exact candidate in 6.1 seconds.; Ran read-only Windows PowerShell 5.1 models of admission callback binding, empty collections, Unicode comparisons, registry-type serialization and recovery conversion. The modeled protected admission refused a pending obligation, and the serialization cases preserved ordinal distinctions and empty arrays.; Checked the repair diff with git diff --check and confirmed identical product source tree hashes at d11cb3c0e and the candidate.; Parsed the committed DATA extracts and cross-checked the four disposable transaction receipts, eight harness cleanup records, 20 Acadamae assertions, nine cartridge cases, 27 Spellstrike trials and 27-case handoff table.
- **Source inspection only:** Shared-lock acquisition, admission callback ordering, refusal cleanup, configuration intake, retry and lease release.; Ordinal registry enumeration and deletion, strict UTF-8 serialization, typed recovery, actual readback hashing and pending-receipt handling.; The redirected fixture's competing-receipt, denied-write, Unicode, empty-key, unsupported-value and caller-scope regression cases.
- **Required gaps:** none
- **Limitations:** The foreground developer transcript was withheld. The reported 101 protection checks, 49 cleanup checks and adjacent script-test executions could not be independently confirmed from execution logs.; The read-only review did not run builds, registry fixtures, installation transactions or Kingmaker. The independent PowerShell models exercised language behavior only.; The native results belong to bt-fix-327 on DATA at d11cb3c0e. The later harness and configuration-protection changes have offline evidence only. Private original runtime records were unavailable.; The historical DATA block exceeded its 1,800-second allowance by 36 seconds. The installed Acadamae run left two Unity session values and the UMM log changed. These exceptions are documented.

#### Summary

- **Delivered behavior:** The protected compatibility routes now refuse pending configuration obligations before staging and verify exact registry restoration using independently computed readback digests. The five historical DATA scenarios remain documented against their original build, with gameplay observations, provider attribution, cleanup and restoration limits preserved.
- **Scope reviewed:** Reviewed the complete correction diff and both pending findings. Traced protected and unprotected profile entry, compatibility and runtime leases, the adjacent Expanded Summoning backup and restoration route, UMM receipt handling, registry recovery, independent cleanup and retained-caller fixture behavior. Cross-checked the mission's historical native evidence and the 27-case handoff.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Review the disclosed validation overrun and historical installation-restoration exceptions.; Decide whether to authorize further protected DATA scenarios and a separate frozen-build timing block. No improvement in recurring pauses is established.; Evaluate the remaining visual and interaction checks, integration with current master, and any eventual merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c532-5a24-7a80-bc42-e8b26c2e042f`, duration 320.8s, response sha256 `3e6ce3415a6612c973605eb1815c6d6c8f6f0b07ffbb13b756be3978d55a3669`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r10-4f85f8`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "7f790efa318fcd380a7e2c91e5a2335096448ef3",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "Both pending findings are resolved. Protected profiles check competing receipts under the shared lock before staging, and registry restoration now verifies the actual readback using a consistent representation. The candidate-bound focused gate passed. The historical DATA evidence remains correctly attributed, with the validation overrun and restoration exceptions disclosed. No blocking finding remains.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD, mission SHA-256, controller gate receipt and matching log SHA-256 on DATA.",
      "The controller recorded production compilation and 16 of 3,611 domain tests passing with filter loader-compat at the exact candidate in 6.1 seconds.",
      "Ran read-only Windows PowerShell 5.1 models of admission callback binding, empty collections, Unicode comparisons, registry-type serialization and recovery conversion. The modeled protected admission refused a pending obligation, and the serialization cases preserved ordinal distinctions and empty arrays.",
      "Checked the repair diff with git diff --check and confirmed identical product source tree hashes at d11cb3c0e and the candidate.",
      "Parsed the committed DATA extracts and cross-checked the four disposable transaction receipts, eight harness cleanup records, 20 Acadamae assertions, nine cartridge cases, 27 Spellstrike trials and 27-case handoff table."
    ],
    "inspected": [
      "The enrolled mission, controller request, pending findings ledger, developer report, transcript guide and applicable repository instructions.",
      "All eight files in the round 9 to round 10 repair diff.",
      "The historical bt-fix-327 gameplay and restoration extracts, provider identities, timing ledger and updated handoff."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The reported 101 protection checks, 49 cleanup checks and adjacent script-test executions could not be independently confirmed from execution logs.",
      "The read-only review did not run builds, registry fixtures, installation transactions or Kingmaker. The independent PowerShell models exercised language behavior only.",
      "The native results belong to bt-fix-327 on DATA at d11cb3c0e. The later harness and configuration-protection changes have offline evidence only. Private original runtime records were unavailable.",
      "The historical DATA block exceeded its 1,800-second allowance by 36 seconds. The installed Acadamae run left two Unity session values and the UMM log changed. These exceptions are documented."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Shared-lock acquisition, admission callback ordering, refusal cleanup, configuration intake, retry and lease release.",
      "Ordinal registry enumeration and deletion, strict UTF-8 serialization, typed recovery, actual readback hashing and pending-receipt handling.",
      "The redirected fixture's competing-receipt, denied-write, Unicode, empty-key, unsupported-value and caller-scope regression cases."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F1",
      "rationale": "The runner passes the protected configuration locations to profile entry. CompatibilityProfile.Common.ps1 lines 455\u2013460 invoke admission after acquiring the shared lock and before transaction-directory creation, backup, Mods replacement or deployment. Refusal releases the owned lock. The runtime lease subsequently preserves ownership through intake and both restoration attempts. The fixture creates real competing UMM and settings obligations under a short lease and checks zero staging, deployment and launches, unchanged receipts and configuration, and lock release. Normal entry controls remain intact."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F2",
      "rationale": "OwnerConfiguration.Common.ps1 now uses ordinal name ordering and retention, validates registry kind and value shapes, normalizes empty snapshots to [], and reads the UTF-8 intake through the recovery reader before launch. Restoration hashes the observed values, records that digest and keeps the receipt pending on failure. Recovery refuses unreadable or newer state without explicit override. The fixture independently compares settings by encoded data and covers composed and decomposed text, non-ASCII recovery, empty keys and persistent write denial. Reduced PowerShell 5.1 checks corroborated the serialization and comparison behavior."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r10-4f85f8",
  "round": 10,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The protected compatibility routes now refuse pending configuration obligations before staging and verify exact registry restoration using independently computed readback digests. The five historical DATA scenarios remain documented against their original build, with gameplay observations, provider attribution, cleanup and restoration limits preserved.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the disclosed validation overrun and historical installation-restoration exceptions.",
      "Decide whether to authorize further protected DATA scenarios and a separate frozen-build timing block. No improvement in recurring pauses is established.",
      "Evaluate the remaining visual and interaction checks, integration with current master, and any eventual merge or release."
    ],
    "scope_reviewed": "Reviewed the complete correction diff and both pending findings. Traced protected and unprotected profile entry, compatibility and runtime leases, the adjacent Expanded Summoning backup and restoration route, UMM receipt handling, registry recovery, independent cleanup and retained-caller fixture behavior. Cross-checked the mission's historical native evidence and the 27-case handoff.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
