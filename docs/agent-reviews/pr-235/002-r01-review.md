<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390 key=r01-review part=1/1 sha256=f58e3b103b860e242f854e52f493fc29ccdf4b906d45c2b33b2fa89ead4855da -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `8d5fc0dc27`

**Decision:** `changes_required` — Four registered tests bypass IL setup when selected individually and fail even with valid prepared files. The missing-receipt regression exercises a different failure, and the supplied execution evidence confirms only the 15-case Whiteout gate.

## Continuation for Codex

Declare the four omitted dependencies, update the documented selection, and verify each case in isolation so another case cannot load the IL for it. Exercise receipt removal with every other input valid. Provide review-accessible execution records for preparation, the boundary checks, affected consumers and wrapper regressions. Run the required focused gate and the unfiltered domain suite on the final corrected candidate. Keep the correction within child B’s offline tooling, documentation and INT-06 register row, preserving the existing loader binding and target-side archive.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Four focused IL consumers bypass prerequisite admission
- Location: `tests/KingmakerGunslinger.DomainTests/Program.cs:250`; acceptance: B2, B3, B5, B7
- Trigger: Start a fresh runner with KMG_TEST_FILTER=aerial-foundation.ActiveAndPassivePaths, or select any of the other three omitted cases alone.
- Expected: Each IL consumer triggers admission before any selected body runs, then executes its existing assertion when the IL is valid.
- Actual: Program.cs registers aerial-foundation.ActiveAndPassivePaths, aerial-foundation.PassiveRawConsumers, aerial-foundation.NativeSuppressionLifecycle and whiteout-native-foundation.NarrowNativePatchAndCoverage with ordinary Case entries at lines 250, 255, 257 and 314. All four call FieryGlareFoundationTests.Native. Selecting any one alone skips TryLoad, so NativeContractIl.Text throws inside the test and the runner returns 1. The documented consumer list and focused command also omit these cases.
- Why it blocks / does not: A supported focused selection fails with valid prerequisites. With missing prerequisites, it executes a test body and misclassifies the failure.
- Requested correction: Declare the four dependencies and correct the consumer inventory and focused procedure. Preserve ordinary registration for their assembly-independent neighbors.
- Requested evidence: Show each of the four selected individually passing with real prepared IL and returning setup exit 3 before test output when the receipt is missing. Include an assembly-independent neighbor that passes without IL.

**R1-F2** · P2 · defect · blocks readiness — The missing-receipt test stops at a missing recipe
- Location: `scripts/Test-NativeContractIl.ps1:74`; acceptance: B2, B4
- Trigger: Run the fixture’s “missing receipt stops all selected tests” check in its newly created directory.
- Expected: The regression isolates a missing prepared.txt and observes the resulting prerequisite refusal.
- Actual: The fixture calls Assert-SetupFailure at line 74 and writes native-contract-il.pins at line 110. TryLoad reads the recipe first, so it fails before opening the receipt. The assertion accepts this because every setup diagnostic includes prepared.txt in its prefix.
- Why it blocks / does not: The reported missing-receipt check can pass even if the runner mishandles the missing admission marker in a valid worktree.
- Requested correction: Run this check with a valid recipe, source, generator and output. Remove only the receipt and verify that its absence causes the refusal.
- Requested evidence: Capture the mixed selection returning 3 with empty stdout and one diagnostic identifying the missing receipt and recovery command. Restore the receipt and show that admission succeeds.

**R1-F3** · P1 · evidence_gap · blocks readiness — Required runs beyond the Whiteout gate lack reviewable output
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:72`; acceptance: B1, B4, B5, B6, B7
- Trigger: Follow the INT-06 register’s reference to the child B review evidence.
- Expected: The review handoff provides inspectable command output or receipts tying each required execution to its source and inputs.
- Actual: The supplied gate log records 15 of 3,218 cases and explicitly defers the complete suite within that invocation. The separate 3,218-case run, fresh preparation, fixture checks, affected-group run and wrapper regressions appear only in the developer report. Its cited validation.json and named logs are absent from the review inputs.
- Why it blocks / does not: The final contract requires demonstrated generation and refusal behavior, affected regressions and a complete-suite run at the final candidate. The report’s counts and hashes alone cannot establish those executions.
- Requested correction: Supply the captures through the supported review handoff and align the INT-06 evidence statement with the available records. Attribute reused captures to their original inputs.
- Requested evidence: Provide the fresh preparation command and input/output hashes, boundary-check outcomes, affected selection results, Test-KmgGate and Test-LoaderCaseSelection results. For the final unfiltered test-domain.ps1 run, show the candidate, production DLL digest, pinned-loader case result, completed and registered counts, failures and exit status.

**R1-F4** · P3 · optional_polish · non-blocking — The usage example clears the caller’s focused filter
- Location: `docs/NATIVE-CONTRACT-IL.md:37`; acceptance: B7
- Trigger: Paste the documented commands into a PowerShell session that already has KMG_TEST_FILTER set.
- Expected: The example scopes its filter changes to the two documented runs.
- Actual: The example overwrites KMG_TEST_FILTER and removes it in finally. A developer who already had a focused filter leaves the example with an unfiltered shell.
- Why it blocks / does not: The documented selections themselves remain reproducible. This affects subsequent commands in the caller’s session.
- Requested correction: Preserve and restore the caller’s original filter around both commands, using the existing filter-scope helper or an isolated shell.
- Requested evidence: With an existing filter set, the first command uses the documented selection, the second runs unfiltered, and the original value is restored afterward.

#### Evidence assessment

- **Inspected:** The governing B1–B7 mission, repository instructions, developer report, transcript guide, prior ledger and complete 11-file feature diff.; The preparation script, pin recipe, admission code, fixture setup, runner selection, direct and indirect IL readers, suite wrapper, loader regressions and INT-06 row.; Git history confirms H is based on the reviewed PR A source. The changes from M to target tip B consist of PR A’s review archive.
- **Executed verification:** The controller receipt binds the whiteout-native-contract focused gate to H. Production compilation succeeded and all 15 selected tests passed, including 13 IL consumers. The gate exited 0 in 25.0 seconds. I verified the log SHA-256 against the receipt.; Read-only comparison confirmed that all 3,218 registration names and delegates retain their order from M. Git diff --check passed.
- **Source inspection only:** The preparer checks source and generator hashes, normalizes the image-base comment, verifies the output digest and publishes the receipt last. The runner hashes and reads the same output stream before executing marked selections.; Tracing the readers identified 23 registered consumers. Only 19 declare the dependency. The complete selection loads shared IL for all of them, which masks the four omissions.; The feature diff preserves the production-DLL binding and loader pins and changes only INT-06 in the register.
- **Required gaps:** Correct and demonstrate isolated admission for all four omitted consumers.; Demonstrate the missing-receipt failure with a readable recipe and otherwise valid inputs.; Supply candidate-attributed execution evidence for fresh generation, prerequisite fixtures, affected selections, wrapper regressions and the final complete suite.
- **Limitations:** The read-only snapshot contains the focused receipt and log. The foreground transcript is withheld and the cited local validation directory is absent.; The observed gate covers offline assembly assertions and domain behavior. Native gameplay qualification is outside this child contract.

#### Summary

- **Delivered behavior:** The candidate adds repository-owned IL preparation, pinned provenance and pre-test admission for 19 declared cases. The controller-confirmed Whiteout gate passes. Four additional consumers still depend on another selected case to load the IL.
- **Scope reviewed:** Final child B checkpoint for INT-06, covering B1–B7 at the fixed candidate and its dependency on PR A’s reviewed register.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** After correction and independent verification, Howie retains the decision on accepting the INT-06 disposition and merging draft PR #235.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22a8e-ed60-7ff1-82b2-b7c8124db5c3`, duration 616.5s, response sha256 `ed1578c24c06cc10a990983eb7fb9dabcca59aeb2fb8073ae20893a3101666a3`, request `kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390-r01-47ecc5`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "8d5fc0dc27ee2ebc39a7beead7bd1f7b1454dd7a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Four registered tests bypass IL setup when selected individually and fail even with valid prepared files. The missing-receipt regression exercises a different failure, and the supplied execution evidence confirms only the 15-case Whiteout gate.\n\n## Continuation for Codex\n\nDeclare the four omitted dependencies, update the documented selection, and verify each case in isolation so another case cannot load the IL for it. Exercise receipt removal with every other input valid. Provide review-accessible execution records for preparation, the boundary checks, affected consumers and wrapper regressions. Run the required focused gate and the unfiltered domain suite on the final corrected candidate. Keep the correction within child B\u2019s offline tooling, documentation and INT-06 register row, preserving the existing loader binding and target-side archive.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt binds the whiteout-native-contract focused gate to H. Production compilation succeeded and all 15 selected tests passed, including 13 IL consumers. The gate exited 0 in 25.0 seconds. I verified the log SHA-256 against the receipt.",
      "Read-only comparison confirmed that all 3,218 registration names and delegates retain their order from M. Git diff --check passed."
    ],
    "inspected": [
      "The governing B1\u2013B7 mission, repository instructions, developer report, transcript guide, prior ledger and complete 11-file feature diff.",
      "The preparation script, pin recipe, admission code, fixture setup, runner selection, direct and indirect IL readers, suite wrapper, loader regressions and INT-06 row.",
      "Git history confirms H is based on the reviewed PR A source. The changes from M to target tip B consist of PR A\u2019s review archive."
    ],
    "limitations": [
      "The read-only snapshot contains the focused receipt and log. The foreground transcript is withheld and the cited local validation directory is absent.",
      "The observed gate covers offline assembly assertions and domain behavior. Native gameplay qualification is outside this child contract."
    ],
    "required_gaps": [
      "Correct and demonstrate isolated admission for all four omitted consumers.",
      "Demonstrate the missing-receipt failure with a readable recipe and otherwise valid inputs.",
      "Supply candidate-attributed execution evidence for fresh generation, prerequisite fixtures, affected selections, wrapper regressions and the final complete suite."
    ],
    "source_inspection_only": [
      "The preparer checks source and generator hashes, normalizes the image-base comment, verifies the output digest and publishes the receipt last. The runner hashes and reads the same output stream before executing marked selections.",
      "Tracing the readers identified 23 registered consumers. Only 19 declare the dependency. The complete selection loads shared IL for all of them, which masks the four omissions.",
      "The feature diff preserves the production-DLL binding and loader pins and changes only INT-06 in the register."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B2",
        "B3",
        "B5",
        "B7"
      ],
      "actual": "Program.cs registers aerial-foundation.ActiveAndPassivePaths, aerial-foundation.PassiveRawConsumers, aerial-foundation.NativeSuppressionLifecycle and whiteout-native-foundation.NarrowNativePatchAndCoverage with ordinary Case entries at lines 250, 255, 257 and 314. All four call FieryGlareFoundationTests.Native. Selecting any one alone skips TryLoad, so NativeContractIl.Text throws inside the test and the runner returns 1. The documented consumer list and focused command also omit these cases.",
      "blocking_rationale": "A supported focused selection fails with valid prerequisites. With missing prerequisites, it executes a test body and misclassifies the failure.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each IL consumer triggers admission before any selected body runs, then executes its existing assertion when the IL is valid.",
      "id": "R1-F1",
      "location": {
        "file": "tests/KingmakerGunslinger.DomainTests/Program.cs",
        "line": 250
      },
      "priority": "P1",
      "requested_correction": "Declare the four dependencies and correct the consumer inventory and focused procedure. Preserve ordinary registration for their assembly-independent neighbors.",
      "requested_evidence": "Show each of the four selected individually passing with real prepared IL and returning setup exit 3 before test output when the receipt is missing. Include an assembly-independent neighbor that passes without IL.",
      "title": "Four focused IL consumers bypass prerequisite admission",
      "trigger": "Start a fresh runner with KMG_TEST_FILTER=aerial-foundation.ActiveAndPassivePaths, or select any of the other three omitted cases alone."
    },
    {
      "acceptance_ids": [
        "B2",
        "B4"
      ],
      "actual": "The fixture calls Assert-SetupFailure at line 74 and writes native-contract-il.pins at line 110. TryLoad reads the recipe first, so it fails before opening the receipt. The assertion accepts this because every setup diagnostic includes prepared.txt in its prefix.",
      "blocking_rationale": "The reported missing-receipt check can pass even if the runner mishandles the missing admission marker in a valid worktree.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The regression isolates a missing prepared.txt and observes the resulting prerequisite refusal.",
      "id": "R1-F2",
      "location": {
        "file": "scripts/Test-NativeContractIl.ps1",
        "line": 74
      },
      "priority": "P2",
      "requested_correction": "Run this check with a valid recipe, source, generator and output. Remove only the receipt and verify that its absence causes the refusal.",
      "requested_evidence": "Capture the mixed selection returning 3 with empty stdout and one diagnostic identifying the missing receipt and recovery command. Restore the receipt and show that admission succeeds.",
      "title": "The missing-receipt test stops at a missing recipe",
      "trigger": "Run the fixture\u2019s \u201cmissing receipt stops all selected tests\u201d check in its newly created directory."
    },
    {
      "acceptance_ids": [
        "B1",
        "B4",
        "B5",
        "B6",
        "B7"
      ],
      "actual": "The supplied gate log records 15 of 3,218 cases and explicitly defers the complete suite within that invocation. The separate 3,218-case run, fresh preparation, fixture checks, affected-group run and wrapper regressions appear only in the developer report. Its cited validation.json and named logs are absent from the review inputs.",
      "blocking_rationale": "The final contract requires demonstrated generation and refusal behavior, affected regressions and a complete-suite run at the final candidate. The report\u2019s counts and hashes alone cannot establish those executions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The review handoff provides inspectable command output or receipts tying each required execution to its source and inputs.",
      "id": "R1-F3",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 72
      },
      "priority": "P1",
      "requested_correction": "Supply the captures through the supported review handoff and align the INT-06 evidence statement with the available records. Attribute reused captures to their original inputs.",
      "requested_evidence": "Provide the fresh preparation command and input/output hashes, boundary-check outcomes, affected selection results, Test-KmgGate and Test-LoaderCaseSelection results. For the final unfiltered test-domain.ps1 run, show the candidate, production DLL digest, pinned-loader case result, completed and registered counts, failures and exit status.",
      "title": "Required runs beyond the Whiteout gate lack reviewable output",
      "trigger": "Follow the INT-06 register\u2019s reference to the child B review evidence."
    },
    {
      "acceptance_ids": [
        "B7"
      ],
      "actual": "The example overwrites KMG_TEST_FILTER and removes it in finally. A developer who already had a focused filter leaves the example with an unfiltered shell.",
      "blocking_rationale": "The documented selections themselves remain reproducible. This affects subsequent commands in the caller\u2019s session.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The example scopes its filter changes to the two documented runs.",
      "id": "R1-F4",
      "location": {
        "file": "docs/NATIVE-CONTRACT-IL.md",
        "line": 37
      },
      "priority": "P3",
      "requested_correction": "Preserve and restore the caller\u2019s original filter around both commands, using the existing filter-scope helper or an isolated shell.",
      "requested_evidence": "With an existing filter set, the first command uses the documented selection, the second runs unfiltered, and the original value is restored afterward.",
      "title": "The usage example clears the caller\u2019s focused filter",
      "trigger": "Paste the documented commands into a PowerShell session that already has KMG_TEST_FILTER set."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s1-native-prerequisites-20261129224036-a390-r01-47ecc5",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds repository-owned IL preparation, pinned provenance and pre-test admission for 19 declared cases. The controller-confirmed Whiteout gate passes. Four additional consumers still depend on another selected case to load the IL.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "After correction and independent verification, Howie retains the decision on accepting the INT-06 disposition and merging draft PR #235."
    ],
    "scope_reviewed": "Final child B checkpoint for INT-06, covering B1\u2013B7 at the fixed candidate and its dependency on PR A\u2019s reviewed register.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
