<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r07-review part=1/1 sha256=324a58eb68cfb65660266d2aee24685c91620cebb294883f0a15a6f7f39bc193 -->
### Codex GPT-6.3 Astra — review — round 7 — candidate `3f65e5889f`

**Decision:** `changes_required` — R4-F1 remains open. The repair fixes the positional Boolean bypass and ordinary invocation. A supported PowerShell invocation that retains the caller's scope can still leave the process substitute active and hide a running game.

Continuation for Claude

Ensure the fixture creates its own isolation boundary even when its script block is invoked with Invoke-Command -NoNewScope. An explicit child scope around the substitute and its dependent calls is one possible correction. Preserve the existing controls and demonstrate that the original command and controlled game remain visible after ordinary completion and injected failure through the retained-scope invocation. Keep the correction within the offline fixture, its tests and reporting. Follow the existing gate and validation limits. This review authorizes no further game launch, installation change or laptop work.

#### Findings

**R4-F1** · P1 · defect · blocks readiness — A retained PowerShell scope can still keep the fixture's Get-Process substitute
- Location: `scripts/compatibility/Test-OwnerConfigurationProtection.ps1:31`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1; origin: repair_regression (Removing the previous default child process makes isolation depend on the caller supplying a new scope. The new dot-sourcing check covers one way of sharing that scope. The supported NoNewScope invocation reaches the replacement without selecting a worker or supplying a stray argument, continuing the same process-observation defect.)
- Consequence: A subsequent compatibility, deployment or restoration guard in the retained shell can treat a running Kingmaker process as absent and proceed against an active installation.
- Evidence: Test-OwnerConfigurationProtection.ps1 lines 11 and 31-35 rely on the invocation name and an unqualified function declaration. Lines 228-232 perform no process-command cleanup. In the DATA PowerShell 5.1 model the controlled guard refused PID 900001 before invocation and after ordinary and refused dot calls. Invoke-Command -NoNewScope produced an empty invocation name at the session level and left no PID visible after both success and injected failure. The file-backed control retained its function after the same invocation. CompatibilityProfile.Common.ps1 lines 382-384 and RuntimeHarness.Common.ps1 lines 7-11 resolve Get-Process without module qualification.
- Trigger: A diagnostic caller retains its PowerShell session and invokes Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock to inspect the fixture's state, then performs a guarded operation in that same scope.
- Expected: The fixture leaves the calling session's process observation intact after every supported invocation, including a request to run its script block in the current scope.
- Actual: The fixture defines Get-Process in whichever scope PowerShell supplied. Its refusal checks only whether InvocationName equals a literal dot. Invoke-Command -NoNewScope can execute the file's script block in the retained scope without that invocation name. The substitute then survives both return and exception. The cleanup suite exercises literal dot-sourcing and ordinary invocation but misses this supported scope-sharing form.
- Why it blocks / does not: The caller can reproduce the scope-sharing behavior without editing the fixture. Its persistent effect disables a production installation-safety check. The existing ordinary invocation and argument controls do not establish isolation for this path.
- Requested correction: Give the substitute and its dependent fixture calls an explicit execution scope owned by the fixture, or provide equivalent isolation independent of the caller's invocation syntax. Preserve safe argument refusal and the existing caller controls.
- Requested evidence: In an offline retained PowerShell host, exercise Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock with ordinary completion and an injected failure. Verify safe refusal or isolated execution, restoration of the original command and detection of controlled PID 900001 afterward. Retain the existing direct, caller-local, dot-source and positional-argument controls.

#### Prior finding assessments

- **R4-F1** — `fix_rejected` — The worker parameter is gone, both separate-Boolean calls are refused, and the ordinary success, failure and caller-local paths preserve process observation. The literal dot check also works. The fixture still relies on PowerShell creating a new scope for it. The retained-scope invocation bypasses that assumption and reproduces the same loss of the controlled game after success and failure.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, mission, developer report, transcript guide and prior findings ledger.; The complete repair diff from 506538f2ac00e47756465d6d8ade5d23b4cb506e to 3f65e5889fe5be2c4036c5815614bf27d3c86931.; Test-OwnerConfigurationProtection.ps1, Test-OwnerConfigurationFixtureCleanup.ps1 and the adjacent process guards in CompatibilityProfile.Common.ps1, RuntimeHarness.Common.ps1, RuntimeCoordination.Common.ps1, OwnerConfiguration.Common.ps1 and Invoke-KingmakerCompatibilityProfile.ps1.; docs/TABLETOP-PERFORMANCE-HANDOFF.md and both committed bt-fix-327 evidence extracts.
- **Executed verification:** Confirmed the snapshot HEAD and mission SHA-256 against the controller inputs. The round 6 to round 7 diff contains only the two fixture scripts and the handoff. git diff --check passed.; Verified the controller's focused gate receipt and matching log SHA-256 on DATA at 3f65e5889fe5be2c4036c5815614bf27d3c86931. Production compilation passed and loader-compat selected 16 of 3,611 tests with zero failures. The controller recorded 11.2 seconds.; On DATA, an isolated Windows PowerShell 5.1 model reproduced the previous positional worker binding. All 36 modeled combinations of ordinary invocation, switches, stray arguments, dot-sourcing, original command, controlled observer and caller-local substitute passed with the repaired binding and scope.; On DATA, the same process-observation model using Invoke-Command -NoNewScope lost controlled PID 900001 after both normal completion and injected failure. An explicit inner invocation scope retained the PID in both controls.; Confirmed separately in Windows PowerShell 5.1 that Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock retained a function from the read-only FeatureModuleCatalog.ps1 in the calling session. A second file-backed scope control retained its function and resolved repository root after an exception.; Checked the historical DATA extracts against the recorded bt-fix-327 identity, five sessions, ownership observations, mounted grip records, Acadamae assertions and slot observations, firearm cases, restoration receipts and cumulative durations. Confirmed the handoff contains 27 case rows.
- **Source inspection only:** The complete redirected fixture's temporary registry, Mods transaction, leases, Params.xml protection and cleanup paths.; The new cleanup script's 31 assertions and the developer-reported mutation checks.; The current production guards' dependence on unqualified Get-Process resolution.
- **Required gaps:** R4-F1 requires isolation of the process substitute when the fixture executes in a retained PowerShell scope, with a controlled running game still detected after success and failure.
- **Limitations:** The foreground developer transcript was withheld. The reported 49 protection checks, 31 cleanup checks and mutation controls have no independent execution receipt in the supplied inputs.; The reviewer used read-only PowerShell models and file-backed scope controls on DATA. The complete protection fixture creates temporary files and registry entries and was not executed in the review sandbox. No build, native game, installation or laptop workflow was run by the reviewer.; The sandbox's constrained language mode required an equivalent parameter-presence check in the process-guard model. It also prevented direct confirmation of named-file startup behavior with -NoExit -File. The finding rests on the separately demonstrated Invoke-Command -NoNewScope path.; The unrelated read-only Sprint 88 source script used as a scope control failed its exact-origin-comparison assertion. Its script and inspected production file are unchanged from the merge base.; Historical native evidence is supplied as sanitized extracts. The private originals were unavailable. The native runs belong to d11cb3c0e and its recorded harness. Subsequent harness changes have offline coverage only.; The developer describes the current gate as under ten seconds. The authoritative controller duration is 11.2 seconds. The historical 1,836-second DATA block and subsequent offline validation overrun remain disclosed.

#### Summary

- **Delivered behavior:** The five historical DATA scenarios remain attributed to bt-fix-327, with the 27-case table, provider identities and restoration exceptions preserved. The current focused gate passed. The correction resolves the prior positional-argument bypass and ordinary caller-scope cases. One retained-scope process-observation path remains open.
- **Scope reviewed:** Round 7 repair of R4-F1, including parameter binding, scope lifetime, exception propagation, the shared-host cleanup controls and adjacent admission, deployment, lease and restoration guards. Also checked the revised handoff, candidate gate and historical mission evidence. The wider gameplay implementation was unchanged by this repair.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Disposition of the historical validation overrun, including the missed Spellstrike stop and subsequent offline checks.; Review of the disclosed installation and engine-counter differences and the earlier owner-configuration incident.; Any separately authorized DATA block for deferred scenarios or frozen-byte performance timing, and human visual acceptance.; Draft PR disposition, merge and release remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c2c7-2eaa-74c1-a1ca-7b53e52b804c`, duration 786.4s, response sha256 `dd01911c88c66336175176a3f0d91e504ba3501b0961054868d98e92cfaee28e`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r07-002072`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3f65e5889fe5be2c4036c5815614bf27d3c86931",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "R4-F1 remains open. The repair fixes the positional Boolean bypass and ordinary invocation. A supported PowerShell invocation that retains the caller's scope can still leave the process substitute active and hide a running game.\n\nContinuation for Claude\n\nEnsure the fixture creates its own isolation boundary even when its script block is invoked with Invoke-Command -NoNewScope. An explicit child scope around the substitute and its dependent calls is one possible correction. Preserve the existing controls and demonstrate that the original command and controlled game remain visible after ordinary completion and injected failure through the retained-scope invocation. Keep the correction within the offline fixture, its tests and reporting. Follow the existing gate and validation limits. This review authorizes no further game launch, installation change or laptop work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the snapshot HEAD and mission SHA-256 against the controller inputs. The round 6 to round 7 diff contains only the two fixture scripts and the handoff. git diff --check passed.",
      "Verified the controller's focused gate receipt and matching log SHA-256 on DATA at 3f65e5889fe5be2c4036c5815614bf27d3c86931. Production compilation passed and loader-compat selected 16 of 3,611 tests with zero failures. The controller recorded 11.2 seconds.",
      "On DATA, an isolated Windows PowerShell 5.1 model reproduced the previous positional worker binding. All 36 modeled combinations of ordinary invocation, switches, stray arguments, dot-sourcing, original command, controlled observer and caller-local substitute passed with the repaired binding and scope.",
      "On DATA, the same process-observation model using Invoke-Command -NoNewScope lost controlled PID 900001 after both normal completion and injected failure. An explicit inner invocation scope retained the PID in both controls.",
      "Confirmed separately in Windows PowerShell 5.1 that Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock retained a function from the read-only FeatureModuleCatalog.ps1 in the calling session. A second file-backed scope control retained its function and resolved repository root after an exception.",
      "Checked the historical DATA extracts against the recorded bt-fix-327 identity, five sessions, ownership observations, mounted grip records, Acadamae assertions and slot observations, firearm cases, restoration receipts and cumulative durations. Confirmed the handoff contains 27 case rows."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, mission, developer report, transcript guide and prior findings ledger.",
      "The complete repair diff from 506538f2ac00e47756465d6d8ade5d23b4cb506e to 3f65e5889fe5be2c4036c5815614bf27d3c86931.",
      "Test-OwnerConfigurationProtection.ps1, Test-OwnerConfigurationFixtureCleanup.ps1 and the adjacent process guards in CompatibilityProfile.Common.ps1, RuntimeHarness.Common.ps1, RuntimeCoordination.Common.ps1, OwnerConfiguration.Common.ps1 and Invoke-KingmakerCompatibilityProfile.ps1.",
      "docs/TABLETOP-PERFORMANCE-HANDOFF.md and both committed bt-fix-327 evidence extracts."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The reported 49 protection checks, 31 cleanup checks and mutation controls have no independent execution receipt in the supplied inputs.",
      "The reviewer used read-only PowerShell models and file-backed scope controls on DATA. The complete protection fixture creates temporary files and registry entries and was not executed in the review sandbox. No build, native game, installation or laptop workflow was run by the reviewer.",
      "The sandbox's constrained language mode required an equivalent parameter-presence check in the process-guard model. It also prevented direct confirmation of named-file startup behavior with -NoExit -File. The finding rests on the separately demonstrated Invoke-Command -NoNewScope path.",
      "The unrelated read-only Sprint 88 source script used as a scope control failed its exact-origin-comparison assertion. Its script and inspected production file are unchanged from the merge base.",
      "Historical native evidence is supplied as sanitized extracts. The private originals were unavailable. The native runs belong to d11cb3c0e and its recorded harness. Subsequent harness changes have offline coverage only.",
      "The developer describes the current gate as under ten seconds. The authoritative controller duration is 11.2 seconds. The historical 1,836-second DATA block and subsequent offline validation overrun remain disclosed."
    ],
    "required_gaps": [
      "R4-F1 requires isolation of the process substitute when the fixture executes in a retained PowerShell scope, with a controlled running game still detected after success and failure."
    ],
    "source_inspection_only": [
      "The complete redirected fixture's temporary registry, Mods transaction, leases, Params.xml protection and cleanup paths.",
      "The new cleanup script's 31 assertions and the developer-reported mutation checks.",
      "The current production guards' dependence on unqualified Get-Process resolution."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The fixture defines Get-Process in whichever scope PowerShell supplied. Its refusal checks only whether InvocationName equals a literal dot. Invoke-Command -NoNewScope can execute the file's script block in the retained scope without that invocation name. The substitute then survives both return and exception. The cleanup suite exercises literal dot-sourcing and ordinary invocation but misses this supported scope-sharing form.",
      "basis": {
        "consequence": "A subsequent compatibility, deployment or restoration guard in the retained shell can treat a running Kingmaker process as absent and proceed against an active installation.",
        "evidence": "Test-OwnerConfigurationProtection.ps1 lines 11 and 31-35 rely on the invocation name and an unqualified function declaration. Lines 228-232 perform no process-command cleanup. In the DATA PowerShell 5.1 model the controlled guard refused PID 900001 before invocation and after ordinary and refused dot calls. Invoke-Command -NoNewScope produced an empty invocation name at the session level and left no PID visible after both success and injected failure. The file-backed control retained its function after the same invocation. CompatibilityProfile.Common.ps1 lines 382-384 and RuntimeHarness.Common.ps1 lines 7-11 resolve Get-Process without module qualification.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "Removing the previous default child process makes isolation depend on the caller supplying a new scope. The new dot-sourcing check covers one way of sharing that scope. The supported NoNewScope invocation reaches the replacement without selecting a worker or supplying a stray argument, continuing the same process-observation defect.",
        "reference": "file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "related_to": []
      },
      "blocking_rationale": "The caller can reproduce the scope-sharing behavior without editing the fixture. Its persistent effect disables a production installation-safety check. The existing ordinary invocation and argument controls do not establish isolation for this path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The fixture leaves the calling session's process observation intact after every supported invocation, including a request to run its script block in the current scope.",
      "id": "R4-F1",
      "location": {
        "file": "scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "line": 31
      },
      "priority": "P1",
      "requested_correction": "Give the substitute and its dependent fixture calls an explicit execution scope owned by the fixture, or provide equivalent isolation independent of the caller's invocation syntax. Preserve safe argument refusal and the existing caller controls.",
      "requested_evidence": "In an offline retained PowerShell host, exercise Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock with ordinary completion and an injected failure. Verify safe refusal or isolated execution, restoration of the original command and detection of controlled PID 900001 afterward. Retain the existing direct, caller-local, dot-source and positional-argument controls.",
      "title": "A retained PowerShell scope can still keep the fixture's Get-Process substitute",
      "trigger": "A diagnostic caller retains its PowerShell session and invokes Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock to inspect the fixture's state, then performs a guarded operation in that same scope."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F1",
      "rationale": "The worker parameter is gone, both separate-Boolean calls are refused, and the ordinary success, failure and caller-local paths preserve process observation. The literal dot check also works. The fixture still relies on PowerShell creating a new scope for it. The retained-scope invocation bypasses that assumption and reproduces the same loss of the controlled game after success and failure."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r07-002072",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The five historical DATA scenarios remain attributed to bt-fix-327, with the 27-case table, provider identities and restoration exceptions preserved. The current focused gate passed. The correction resolves the prior positional-argument bypass and ordinary caller-scope cases. One retained-scope process-observation path remains open.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Disposition of the historical validation overrun, including the missed Spellstrike stop and subsequent offline checks.",
      "Review of the disclosed installation and engine-counter differences and the earlier owner-configuration incident.",
      "Any separately authorized DATA block for deferred scenarios or frozen-byte performance timing, and human visual acceptance.",
      "Draft PR disposition, merge and release remain with the owner."
    ],
    "scope_reviewed": "Round 7 repair of R4-F1, including parameter binding, scope lifetime, exception propagation, the shared-host cleanup controls and adjacent admission, deployment, lease and restoration guards. Also checked the revised handoff, candidate gate and historical mission evidence. The wider gameplay implementation was unchanged by this repair.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
