<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r06-review part=1/1 sha256=38c30a72b6eb49fddec13b9e4bb947883045bd0213d5c38a8de493edbcdecd65 -->
### Codex GPT-6.3 Astra — review — round 6 — candidate `506538f2ac`

**Decision:** `changes_required` — R4-F1 remains open. The normal child-process path preserves the caller's process checks, but PowerShell can bind a separate Boolean argument to the new worker parameter and run the fixture inside the caller. The resulting global substitute can hide a running game from subsequent guards.

Continuation for Claude
Keep the process substitute confined even when PowerShell binds an unexpected positional argument. Exercise the shared-host case with a separate Boolean after the failure switch and verify that the next guard still detects the controlled game. Preserve the existing normal and failure controls. Limit the correction to fixture isolation, its regression checks and the corresponding record. The previous DATA block exceeded its ceiling. This review does not authorize further native runs or another validation block.

#### Findings

**R4-F1** · P1 · defect · blocks readiness — A positional Boolean can bypass fixture isolation and leave Get-Process overridden globally
- Location: `scripts/compatibility/Test-OwnerConfigurationProtection.ps1:9`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1; origin: repair_regression (This repair introduces the positional worker parameter and removes restoration of the global substitute. The previous parameter list rejected an extra Boolean. The new binding makes a routine switch-passing mistake sufficient to recreate the process-observation leak covered by R4-F1.)
- Consequence: The next deployment, admission or restoration guard in that host can treat a running Kingmaker process as absent, compromising installation protection.
- Evidence: Test-OwnerConfigurationProtection.ps1 lines 9–22 select the worker for any nonzero integer other than the current PID. Lines 42–46 install the global substitute and lines 241–248 leave it in place. The cleanup test uses the colon form at line 18 and tests only the exact current PID at line 38. In an isolated PowerShell 5.1 model, the controlled observer returned PID 900001 before each invocation. The colon form retained it, while both separate-Boolean forms left zero observations. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 use unqualified Get-Process.
- Trigger: An offline wrapper in a retained PowerShell session passes its Boolean failure flag as `& $fixture -InjectFailure $fail` with `$fail` true, or passes the Boolean positionally. A guarded operation subsequently runs in that session.
- Expected: The fixture must leave the caller's process observation intact on every exit. Unexpected positional arguments must be refused safely or remain confined to an isolated execution scope.
- Actual: FixtureOf is an implicitly positional integer. PowerShell 5.1 binds the Boolean in `& $fixture -InjectFailure $true` to FixtureOf=1 while also enabling InjectFailure. A bare positional `$true` likewise binds FixtureOf=1 with injection disabled. Both bypass child startup and the same-PID refusal. The fixture then installs global:Get-Process in the shared host, and its finally block no longer removes that function.
- Why it blocks / does not: The failure occurs through an accepted PowerShell invocation without deliberately supplying the internal worker parameter. Its effect can persist beyond the offline test and disable a production safety check.
- Requested correction: Prevent positional arguments from selecting the internal worker path and ensure the substitute cannot escape into a shared host even if worker mode is entered directly. A scope-local substitute or an independently isolated worker entry point would address the underlying risk.
- Requested evidence: In one offline PowerShell host, retain the clean, global-observer and caller-local controls. Exercise `& $fixture -InjectFailure $true` and `& $fixture $true` as well as the intended switch syntax. Verify safe refusal or isolated execution, followed by resolution of the original command and detection of the controlled running game after the calling scope exits.

#### Prior finding assessments

- **R4-F1** — `fix_rejected` — The child-process design fixes the previous caller-local promotion for ordinary invocation and the intended switch syntax. The new worker parameter also accepts an incidental positional Boolean, which runs the global substitution in the caller. The isolated PowerShell 5.1 reproduction preserved the controlled PID on the intended path and lost it on both separate-Boolean paths. The same process-observation obligation therefore remains unresolved.

#### Evidence assessment

- **Inspected:** AGENTS.md, both governing workflow documents, the enrolled mission, developer report, transcript guide and prior findings ledger.; The complete 40e3715ee..506538f2a repair across the two PowerShell tests and TABLETOP-PERFORMANCE-HANDOFF.md.; Process observation and restoration paths in CompatibilityProfile.Common.ps1, RuntimeHarness.Common.ps1, RuntimeCoordination.Common.ps1, OwnerConfiguration.Common.ps1 and Invoke-KingmakerCompatibilityProfile.ps1.; Historical DATA transaction receipts, provider identities, time ledger and the handoff's deferred-work boundaries.
- **Executed verification:** Confirmed the detached HEAD, mission SHA-256, repair diff and clean git diff --check result. The production source tree matches d11cb3c0e.; Verified the controller's candidate-bound focused receipt and log SHA-256. Production compilation succeeded and all 16 selected loader-compat tests passed out of 3,611 registered. The gate took 5.9 seconds.; Ran a read-only PowerShell 5.1 binding and scope reproduction with a simulated PID 900001 and the running-game guard. The cleanup test's switch syntax preserved detection. A separate true Boolean selected the same-host body and subsequent detection returned no game.; Parsed both committed bt-fix-327 evidence extracts. Their build identities match. The records contain the four shot/payment pairs, resolved nested sword attack, hand-edit controls, 33 paused observations, 20 passing Acadamae assertions, mounted observations, nine cartridge cases and 27 Spellstrike trials. Checked the recorded step and cleanup outcomes and counted 27 handoff rows.
- **Source inspection only:** The normal wrapper launches powershell.exe and returns before defining global:Get-Process. The cleanup test covers clean, global-observer and caller-local scopes on both intended exits.; The complete fixture's temporary registry, filesystem, transaction and fault-injection behavior was inspected from source. The focused gate does not execute these PowerShell scripts.
- **Required gaps:** R4-F1 still requires safe process observation after an accepted invocation that binds a Boolean positionally to FixtureOf.
- **Limitations:** The foreground developer transcript was withheld. The controller supplied the focused gate receipt, but separate execution logs for the reported 49 protection checks and 12 cleanup checks were unavailable.; The PowerShell reproduction modeled parameter binding, dispatch and command lookup in memory. It omitted child startup, filesystem and registry operations, and process exit. The full fixture was not executed in the read-only review sandbox.; The five native results belong to DATA and bt-fix-327 at d11cb3c0e with harness ab736eee. Private raw records were unavailable. No game or installation workflow was run during review.; The historical DATA block took 1,836 seconds, including approximately seven seconds of restoration after the limit. The handoff estimates approximately 2,200 seconds including subsequent validation.

#### Summary

- **Delivered behavior:** The candidate preserves the reviewed production source and the five documented DATA results. The normal protection fixture now runs in a child process, and its cleanup checks cover the previously missed caller-local scope. An accepted positional argument can still defeat that isolation.
- **Scope reviewed:** Round 6 correction of R4-F1, including the fixture launcher, parameter binding, failure propagation, shared-host cleanup, downstream process guards, configuration restoration callers, focused gate and historical mission evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Consider the disclosed validation overrun and historical installation differences, including the UMM log and Unity session counters.; Decide whether to authorize additional protected DATA scenarios and a separate frozen-build timing block.; Review visual presentation and retain control of merge and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c2b7-4890-7230-84d1-99942d29f5c5`, duration 361.2s, response sha256 `a2294a6cb34836afbf271b08ca11e824326c14145055bba688d0cd5b71ca06c6`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r06-bda7e6`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "506538f2ac00e47756465d6d8ade5d23b4cb506e",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "R4-F1 remains open. The normal child-process path preserves the caller's process checks, but PowerShell can bind a separate Boolean argument to the new worker parameter and run the fixture inside the caller. The resulting global substitute can hide a running game from subsequent guards.\n\nContinuation for Claude\nKeep the process substitute confined even when PowerShell binds an unexpected positional argument. Exercise the shared-host case with a separate Boolean after the failure switch and verify that the next guard still detects the controlled game. Preserve the existing normal and failure controls. Limit the correction to fixture isolation, its regression checks and the corresponding record. The previous DATA block exceeded its ceiling. This review does not authorize further native runs or another validation block.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD, mission SHA-256, repair diff and clean git diff --check result. The production source tree matches d11cb3c0e.",
      "Verified the controller's candidate-bound focused receipt and log SHA-256. Production compilation succeeded and all 16 selected loader-compat tests passed out of 3,611 registered. The gate took 5.9 seconds.",
      "Ran a read-only PowerShell 5.1 binding and scope reproduction with a simulated PID 900001 and the running-game guard. The cleanup test's switch syntax preserved detection. A separate true Boolean selected the same-host body and subsequent detection returned no game.",
      "Parsed both committed bt-fix-327 evidence extracts. Their build identities match. The records contain the four shot/payment pairs, resolved nested sword attack, hand-edit controls, 33 paused observations, 20 passing Acadamae assertions, mounted observations, nine cartridge cases and 27 Spellstrike trials. Checked the recorded step and cleanup outcomes and counted 27 handoff rows."
    ],
    "inspected": [
      "AGENTS.md, both governing workflow documents, the enrolled mission, developer report, transcript guide and prior findings ledger.",
      "The complete 40e3715ee..506538f2a repair across the two PowerShell tests and TABLETOP-PERFORMANCE-HANDOFF.md.",
      "Process observation and restoration paths in CompatibilityProfile.Common.ps1, RuntimeHarness.Common.ps1, RuntimeCoordination.Common.ps1, OwnerConfiguration.Common.ps1 and Invoke-KingmakerCompatibilityProfile.ps1.",
      "Historical DATA transaction receipts, provider identities, time ledger and the handoff's deferred-work boundaries."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The controller supplied the focused gate receipt, but separate execution logs for the reported 49 protection checks and 12 cleanup checks were unavailable.",
      "The PowerShell reproduction modeled parameter binding, dispatch and command lookup in memory. It omitted child startup, filesystem and registry operations, and process exit. The full fixture was not executed in the read-only review sandbox.",
      "The five native results belong to DATA and bt-fix-327 at d11cb3c0e with harness ab736eee. Private raw records were unavailable. No game or installation workflow was run during review.",
      "The historical DATA block took 1,836 seconds, including approximately seven seconds of restoration after the limit. The handoff estimates approximately 2,200 seconds including subsequent validation."
    ],
    "required_gaps": [
      "R4-F1 still requires safe process observation after an accepted invocation that binds a Boolean positionally to FixtureOf."
    ],
    "source_inspection_only": [
      "The normal wrapper launches powershell.exe and returns before defining global:Get-Process. The cleanup test covers clean, global-observer and caller-local scopes on both intended exits.",
      "The complete fixture's temporary registry, filesystem, transaction and fault-injection behavior was inspected from source. The focused gate does not execute these PowerShell scripts."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "FixtureOf is an implicitly positional integer. PowerShell 5.1 binds the Boolean in `& $fixture -InjectFailure $true` to FixtureOf=1 while also enabling InjectFailure. A bare positional `$true` likewise binds FixtureOf=1 with injection disabled. Both bypass child startup and the same-PID refusal. The fixture then installs global:Get-Process in the shared host, and its finally block no longer removes that function.",
      "basis": {
        "consequence": "The next deployment, admission or restoration guard in that host can treat a running Kingmaker process as absent, compromising installation protection.",
        "evidence": "Test-OwnerConfigurationProtection.ps1 lines 9\u201322 select the worker for any nonzero integer other than the current PID. Lines 42\u201346 install the global substitute and lines 241\u2013248 leave it in place. The cleanup test uses the colon form at line 18 and tests only the exact current PID at line 38. In an isolated PowerShell 5.1 model, the controlled observer returned PID 900001 before each invocation. The colon form retained it, while both separate-Boolean forms left zero observations. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 use unqualified Get-Process.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "This repair introduces the positional worker parameter and removes restoration of the global substitute. The previous parameter list rejected an extra Boolean. The new binding makes a routine switch-passing mistake sufficient to recreate the process-observation leak covered by R4-F1.",
        "reference": "file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "related_to": []
      },
      "blocking_rationale": "The failure occurs through an accepted PowerShell invocation without deliberately supplying the internal worker parameter. Its effect can persist beyond the offline test and disable a production safety check.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The fixture must leave the caller's process observation intact on every exit. Unexpected positional arguments must be refused safely or remain confined to an isolated execution scope.",
      "id": "R4-F1",
      "location": {
        "file": "scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "line": 9
      },
      "priority": "P1",
      "requested_correction": "Prevent positional arguments from selecting the internal worker path and ensure the substitute cannot escape into a shared host even if worker mode is entered directly. A scope-local substitute or an independently isolated worker entry point would address the underlying risk.",
      "requested_evidence": "In one offline PowerShell host, retain the clean, global-observer and caller-local controls. Exercise `& $fixture -InjectFailure $true` and `& $fixture $true` as well as the intended switch syntax. Verify safe refusal or isolated execution, followed by resolution of the original command and detection of the controlled running game after the calling scope exits.",
      "title": "A positional Boolean can bypass fixture isolation and leave Get-Process overridden globally",
      "trigger": "An offline wrapper in a retained PowerShell session passes its Boolean failure flag as `& $fixture -InjectFailure $fail` with `$fail` true, or passes the Boolean positionally. A guarded operation subsequently runs in that session."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F1",
      "rationale": "The child-process design fixes the previous caller-local promotion for ordinary invocation and the intended switch syntax. The new worker parameter also accepts an incidental positional Boolean, which runs the global substitution in the caller. The isolated PowerShell 5.1 reproduction preserved the controlled PID on the intended path and lost it on both separate-Boolean paths. The same process-observation obligation therefore remains unresolved."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r06-bda7e6",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the reviewed production source and the five documented DATA results. The normal protection fixture now runs in a child process, and its cleanup checks cover the previously missed caller-local scope. An accepted positional argument can still defeat that isolation.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Consider the disclosed validation overrun and historical installation differences, including the UMM log and Unity session counters.",
      "Decide whether to authorize additional protected DATA scenarios and a separate frozen-build timing block.",
      "Review visual presentation and retain control of merge and release decisions."
    ],
    "scope_reviewed": "Round 6 correction of R4-F1, including the fixture launcher, parameter binding, failure propagation, shared-host cleanup, downstream process guards, configuration restoration callers, focused gate and historical mission evidence.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
