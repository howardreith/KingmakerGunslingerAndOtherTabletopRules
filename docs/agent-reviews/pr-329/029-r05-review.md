<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r05-review part=1/1 sha256=3a4dcc54175431c82acde2eb465489d2283767401149f6a5bd620b0d70cc8864 -->
### Codex GPT-6.3 Astra — review — round 5 — candidate `40e3715ee6`

**Decision:** `changes_required` — Three repairs are verified. R4-F1 remains open because the fixture can promote a caller-local Get-Process substitute into global scope and leave subsequent safety checks unable to see Kingmaker.

Continuation for Claude

Confine the process substitute to the fixture or preserve the actual global command independently of any caller-local definition. Extend the shared-host check to cover a temporary caller-local substitute, then verify command resolution and controlled game detection after that caller returns, on both normal and exceptional exits. Keep the existing clean-host and global-command controls. This is an offline fixture correction. Preserve the historical DATA evidence and exhausted validation budget. No additional game launch, installation change, package build or timing campaign is authorized by this review.

#### Findings

**R4-F1** · P1 · defect · blocks readiness — Fixture cleanup can leave a caller-local process substitute installed globally
- Location: `scripts/compatibility/Test-OwnerConfigurationProtection.ps1:229`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1; origin: repair_regression (The repair introduces the unqualified function capture and global write-back. It fixes removal in a clean host but leaves the same process-observation safety obligation unresolved when the calling script supplies a scoped function.)
- Consequence: A temporary offline test substitute that reports no Kingmaker process can persist into subsequent deployment, admission or restoration work in the same host. Those guards can consequently treat a running game as absent.
- Evidence: Test-OwnerConfigurationProtection.ps1 lines 29-34 and 229-230 read and write different scopes. Test-OwnerConfigurationFixtureCleanup.ps1 lines 22-36 exercise only the cmdlet and a global function. The isolated PowerShell 5.1 reproduction retained the controlled PID in both global-only controls but returned zero observations after the caller-local substitute went out of scope on both exits. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 resolve Get-Process without qualification.
- Trigger: A shared validation host invokes Test-OwnerConfigurationProtection.ps1 through a script or function that temporarily defines its own Get-Process substitute for offline testing. After the wrapper returns, a guarded operation runs in the same host.
- Expected: The fixture confines its substitute to its own execution. Once a temporary calling scope exits, the original host command resolves exactly as it did before that scope was entered.
- Actual: The fixture saves the nearest visible Get-Process function at line 29, installs a global substitute at line 30, then writes the saved function into global scope at line 229. When the caller's substitute was local to a script or function, cleanup promotes it into global scope. It remains after the caller returns. The new cleanup test covers a clean host and a pre-existing global function only.
- Why it blocks / does not: The demonstrated scope leak can disable the running-game guard beyond the lifetime of the offline test. This is the installation-protection risk already identified in R4-F1.
- Requested correction: Keep the fixture's process substitute local to an isolated execution scope, or independently preserve and restore the true global definition without promoting an inherited caller-local function. Preserve cleanup on every exit.
- Requested evidence: In one offline PowerShell host, exercise ordinary completion and injected failure from a function or script with a local Get-Process substitute that reports no game. After that calling scope returns, verify that the original cmdlet or global observer resolves and that the next guard detects a controlled running game. Retain the existing clean-host and global-observer checks.

#### Prior finding assessments

- **R3-F1** — `fix_verified` — The runner now compares every supplied scenario against the declared names with case-sensitive membership before loading helpers or entering a profile. The protection predicate also accepts case variants defensively. The isolated admission checks and fixture source cover mixed-case Bodyguard, its disabled control, Nereid and a mixed batch. Canonical protection and disabled-module controls remain present.
- **R4-F1** — `fix_rejected` — The corrected removal path and global-command restoration address the two cases covered by the new test. The repair still captures a caller-local function and writes it globally. An isolated PowerShell 5.1 reproduction showed the caller's substitute surviving its scope and hiding the controlled game after both normal completion and failure.
- **R4-F2** — `fix_verified` — The public wrapper now enforces the same normalized coordination root as Enter-KingmakerCompatibilityProfile.ps1 before candidate build, configuration intake, lease acquisition or staging. The fixture includes a foreign root with an occupied canonical lock and checks the unchanged lock, configuration, Mods tree, absent backups and zero launches.
- **R4-F3** — `fix_verified` — The handoff explicitly identifies the frozen d11cb3c0e runner as unprotected and leaves all four deferred runs pending a compatible protected package and another approved block. It identifies the three selections still needing protection. Git tree inspection and the wrapper's commit and source-fingerprint checks support that guidance.

#### Evidence assessment

- **Inspected:** The mission, developer report, prior findings ledger, transcript guide, controller gate artifacts and applicable repository instructions.; The round-four repair diff, profile admission and dispatch, disabled Bodyguard control, configuration protection, shared transaction and lease handling, UMM backup and completion, installation restoration and process guards.; Both owner-configuration fixtures and the revised handoff, including package source binding and deferred scenario guidance.; The committed bt-fix-327 observations and restoration receipts, provider identities, time ledger and harness changes since the native build.
- **Executed verification:** Confirmed the detached candidate, mission SHA-256 and five-file repair diff. git diff --check passed.; Verified the controller receipt and matching log SHA-256 for the focused gate at 40e3715ee665934b4e0b335899541ed096240bf6. Production compilation passed and loader-compat selected 16 of 3,611 tests with zero failures in a 5.4-second gate.; On DATA, evaluated the case-sensitive admission expression against the 118 names extracted from the runner. All five protected canonical names were admitted and their mixed-case variants were refused. An isolated PowerShell binding model also rejected the mixed-case member of a batch.; On DATA, reproduced the process-command scope defect in an isolated PowerShell 5.1 in-memory model using a synthetic command and the repair's capture and restoration expressions. The global-only control retained simulated PID 900001. After a caller-local substitute went out of scope, the substitute remained globally visible and the observed game count was zero on both normal and injected-failure exits.; Confirmed identical product source and loader-session recipe Git trees at d11cb3c0e and the candidate. Confirmed that the frozen worktree lacks OwnerConfiguration.Common.ps1 and that the handoff contains 27 case rows.
- **Source inspection only:** The new mixed-case and foreign-StateRoot fixture assertions, canonical controls and restoration failure cases.; The shared-host cleanup test's clean-command and global-command branches.; The recorded native observations and restoration comparisons for bt-fix-327, including the explicitly disclosed installation and registry differences.
- **Required gaps:** R4-F1 requires reliable process-command isolation when the fixture is invoked from a caller with its own scoped function.
- **Limitations:** The foreground developer transcript is withheld. The reported 49 protection checks, seven cleanup checks, mutation checks and adjacent script runs have no independently inspectable execution logs in this snapshot.; The read-only review did not execute repository fixtures, builds, native scenarios or installation workflows. The PowerShell scope reproduction used a synthetic command in memory.; The sandbox's constrained PowerShell mode prevented direct external-script parameter reflection and AST parsing. The admission checks used source-extracted names and an isolated binding model.; Native conclusions rely on the committed sanitized DATA extracts. Private game logs, installation state and underlying receipts were unavailable. No native run used the revised configuration protection or subsequent harness corrections.

#### Summary

- **Delivered behavior:** The recorded DATA block on bt-fix-327 establishes the five requested scenario results, including the exact pistol payments, nested strike, four hand edits, 33 paused observations, prepared Acadamae slot behavior with Call of the Wild, mounted restraint in both modes, nine cartridge cases and 27 Spellstrike trials. The handoff preserves artifact attribution, restoration exceptions and the budget overrun. The repair closes mixed-case admission, early coordination-root validation and unsafe frozen-worktree guidance. Process-command isolation remains incomplete.
- **Scope reviewed:** Round-five repair against debc65f1e, all four pending findings, adjacent scenario admission and native dispatch, module configuration, shared lease and lock acquisition, UMM and registry restoration, running-game checks, fixture command scope, package identity and resume guidance. Rechecked the mission's committed DATA extracts and the distinction between the historical native harness and current source.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Review the disclosed 1,836-second DATA block, including the missed stop, and approximately 2,135 seconds of cumulative validation including this gate.; Review the historical UMM log and Unity session-value differences, and the earlier resolution and Params.xml changes subsequently observed as recovered.; Decide whether to authorize a later protected DATA block for the deferred elemental scenarios and a separate frozen-build timing campaign.; Judge outstanding gameplay presentation and visual acceptance, and retain control of any merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c2aa-ace4-7851-9a9a-a0c4fe1ff421`, duration 427.5s, response sha256 `4f4fff2d3034627a516ea7883a37baeac7f1d7b9cbf6b5eeb83b0e2f3ae394cf`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r05-302d5c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "40e3715ee665934b4e0b335899541ed096240bf6",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Three repairs are verified. R4-F1 remains open because the fixture can promote a caller-local Get-Process substitute into global scope and leave subsequent safety checks unable to see Kingmaker.\n\nContinuation for Claude\n\nConfine the process substitute to the fixture or preserve the actual global command independently of any caller-local definition. Extend the shared-host check to cover a temporary caller-local substitute, then verify command resolution and controlled game detection after that caller returns, on both normal and exceptional exits. Keep the existing clean-host and global-command controls. This is an offline fixture correction. Preserve the historical DATA evidence and exhausted validation budget. No additional game launch, installation change, package build or timing campaign is authorized by this review.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached candidate, mission SHA-256 and five-file repair diff. git diff --check passed.",
      "Verified the controller receipt and matching log SHA-256 for the focused gate at 40e3715ee665934b4e0b335899541ed096240bf6. Production compilation passed and loader-compat selected 16 of 3,611 tests with zero failures in a 5.4-second gate.",
      "On DATA, evaluated the case-sensitive admission expression against the 118 names extracted from the runner. All five protected canonical names were admitted and their mixed-case variants were refused. An isolated PowerShell binding model also rejected the mixed-case member of a batch.",
      "On DATA, reproduced the process-command scope defect in an isolated PowerShell 5.1 in-memory model using a synthetic command and the repair's capture and restoration expressions. The global-only control retained simulated PID 900001. After a caller-local substitute went out of scope, the substitute remained globally visible and the observed game count was zero on both normal and injected-failure exits.",
      "Confirmed identical product source and loader-session recipe Git trees at d11cb3c0e and the candidate. Confirmed that the frozen worktree lacks OwnerConfiguration.Common.ps1 and that the handoff contains 27 case rows."
    ],
    "inspected": [
      "The mission, developer report, prior findings ledger, transcript guide, controller gate artifacts and applicable repository instructions.",
      "The round-four repair diff, profile admission and dispatch, disabled Bodyguard control, configuration protection, shared transaction and lease handling, UMM backup and completion, installation restoration and process guards.",
      "Both owner-configuration fixtures and the revised handoff, including package source binding and deferred scenario guidance.",
      "The committed bt-fix-327 observations and restoration receipts, provider identities, time ledger and harness changes since the native build."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The reported 49 protection checks, seven cleanup checks, mutation checks and adjacent script runs have no independently inspectable execution logs in this snapshot.",
      "The read-only review did not execute repository fixtures, builds, native scenarios or installation workflows. The PowerShell scope reproduction used a synthetic command in memory.",
      "The sandbox's constrained PowerShell mode prevented direct external-script parameter reflection and AST parsing. The admission checks used source-extracted names and an isolated binding model.",
      "Native conclusions rely on the committed sanitized DATA extracts. Private game logs, installation state and underlying receipts were unavailable. No native run used the revised configuration protection or subsequent harness corrections."
    ],
    "required_gaps": [
      "R4-F1 requires reliable process-command isolation when the fixture is invoked from a caller with its own scoped function."
    ],
    "source_inspection_only": [
      "The new mixed-case and foreign-StateRoot fixture assertions, canonical controls and restoration failure cases.",
      "The shared-host cleanup test's clean-command and global-command branches.",
      "The recorded native observations and restoration comparisons for bt-fix-327, including the explicitly disclosed installation and registry differences."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The fixture saves the nearest visible Get-Process function at line 29, installs a global substitute at line 30, then writes the saved function into global scope at line 229. When the caller's substitute was local to a script or function, cleanup promotes it into global scope. It remains after the caller returns. The new cleanup test covers a clean host and a pre-existing global function only.",
      "basis": {
        "consequence": "A temporary offline test substitute that reports no Kingmaker process can persist into subsequent deployment, admission or restoration work in the same host. Those guards can consequently treat a running game as absent.",
        "evidence": "Test-OwnerConfigurationProtection.ps1 lines 29-34 and 229-230 read and write different scopes. Test-OwnerConfigurationFixtureCleanup.ps1 lines 22-36 exercise only the cmdlet and a global function. The isolated PowerShell 5.1 reproduction retained the controlled PID in both global-only controls but returned zero observations after the caller-local substitute went out of scope on both exits. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 resolve Get-Process without qualification.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduces the unqualified function capture and global write-back. It fixes removal in a clean host but leaves the same process-observation safety obligation unresolved when the calling script supplies a scoped function.",
        "reference": "file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "related_to": []
      },
      "blocking_rationale": "The demonstrated scope leak can disable the running-game guard beyond the lifetime of the offline test. This is the installation-protection risk already identified in R4-F1.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The fixture confines its substitute to its own execution. Once a temporary calling scope exits, the original host command resolves exactly as it did before that scope was entered.",
      "id": "R4-F1",
      "location": {
        "file": "scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "line": 229
      },
      "priority": "P1",
      "requested_correction": "Keep the fixture's process substitute local to an isolated execution scope, or independently preserve and restore the true global definition without promoting an inherited caller-local function. Preserve cleanup on every exit.",
      "requested_evidence": "In one offline PowerShell host, exercise ordinary completion and injected failure from a function or script with a local Get-Process substitute that reports no game. After that calling scope returns, verify that the original cmdlet or global observer resolves and that the next guard detects a controlled running game. Retain the existing clean-host and global-observer checks.",
      "title": "Fixture cleanup can leave a caller-local process substitute installed globally",
      "trigger": "A shared validation host invokes Test-OwnerConfigurationProtection.ps1 through a script or function that temporarily defines its own Get-Process substitute for offline testing. After the wrapper returns, a guarded operation runs in the same host."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "The runner now compares every supplied scenario against the declared names with case-sensitive membership before loading helpers or entering a profile. The protection predicate also accepts case variants defensively. The isolated admission checks and fixture source cover mixed-case Bodyguard, its disabled control, Nereid and a mixed batch. Canonical protection and disabled-module controls remain present."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F1",
      "rationale": "The corrected removal path and global-command restoration address the two cases covered by the new test. The repair still captures a caller-local function and writes it globally. An isolated PowerShell 5.1 reproduction showed the caller's substitute surviving its scope and hiding the controlled game after both normal completion and failure."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F2",
      "rationale": "The public wrapper now enforces the same normalized coordination root as Enter-KingmakerCompatibilityProfile.ps1 before candidate build, configuration intake, lease acquisition or staging. The fixture includes a foreign root with an occupied canonical lock and checks the unchanged lock, configuration, Mods tree, absent backups and zero launches."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F3",
      "rationale": "The handoff explicitly identifies the frozen d11cb3c0e runner as unprotected and leaves all four deferred runs pending a compatible protected package and another approved block. It identifies the three selections still needing protection. Git tree inspection and the wrapper's commit and source-fingerprint checks support that guidance."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r05-302d5c",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The recorded DATA block on bt-fix-327 establishes the five requested scenario results, including the exact pistol payments, nested strike, four hand edits, 33 paused observations, prepared Acadamae slot behavior with Call of the Wild, mounted restraint in both modes, nine cartridge cases and 27 Spellstrike trials. The handoff preserves artifact attribution, restoration exceptions and the budget overrun. The repair closes mixed-case admission, early coordination-root validation and unsafe frozen-worktree guidance. Process-command isolation remains incomplete.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the disclosed 1,836-second DATA block, including the missed stop, and approximately 2,135 seconds of cumulative validation including this gate.",
      "Review the historical UMM log and Unity session-value differences, and the earlier resolution and Params.xml changes subsequently observed as recovered.",
      "Decide whether to authorize a later protected DATA block for the deferred elemental scenarios and a separate frozen-build timing campaign.",
      "Judge outstanding gameplay presentation and visual acceptance, and retain control of any merge or release."
    ],
    "scope_reviewed": "Round-five repair against debc65f1e, all four pending findings, adjacent scenario admission and native dispatch, module configuration, shared lease and lock acquisition, UMM and registry restoration, running-game checks, fixture command scope, package identity and resume guidance. Rechecked the mission's committed DATA extracts and the distinction between the historical native harness and current source.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
