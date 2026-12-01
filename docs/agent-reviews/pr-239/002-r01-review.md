<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 key=r01-review part=1/1 sha256=a6586ded8d9ea0304c2742e71b581eaa637de17840da30218538df40b8917058 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `a8a3419660`

**Decision:** `changes_required` — A valid schema-13 file can still activate all modules when an unknown field exceeds the installed JSON reader’s integer range. The focused gate passed, but its future-schema cases do not exercise that path. The recovery command and documentation references also need correction.

## Continuation for Codex

Reproduce R1-F1 through the real settings store in a temporary directory. Ensure the newer schema takes precedence over an unreadable value in an unknown field, preserve the existing malformed-file and migration behavior, and rerun the focused `feature-settings` gate on the corrected commit. Make the recovery command target the intended file across Windows drives. Link the current POL-03 claims to the implementation and tests that establish them, and qualify the README guidance for older builds. These corrections fit within the existing store, test harness and documentation scope.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — Refuse a newer schema before decoding unknown settings
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs:29`; acceptance: A1, A2, A3
- Trigger: Load a writable FeatureModules.json containing `{"schemaVersion":13,"gunslinger":false,"futureFlags":18446744073709551615}`. The unknown field holds a valid unsigned 64-bit integer.
- Expected: The store refuses schema 13, gives the actionable diagnostic and preserves the original bytes and directory entries.
- Actual: JObject.Parse reads every field before ReadSchema sees 13. The pinned JsonTextReader rejects integers above Int64, as documented in §9.1 of docs/GUNSLINGER-SPRINT6-A2-BROWN-FUR-PERSISTENCE.md. The generic catch then copies the file to `.malformed.*` and returns all-enabled defaults. A later settings save can replace the active file.
- Why it blocks / does not: A newer file with an ordinary schema number can enable a module the player explicitly disabled, without the required refusal or manual recovery step.
- Requested correction: Classify an unambiguous newer schema without requiring the installed reader to decode every unknown setting. Preserve the existing handling of supported schemas and genuinely malformed files.
- Requested evidence: Add the trigger to the existing temporary-directory store case. Verify the diagnostic, unchanged bytes and entries, and defaults only after explicit backup. Include the corrected candidate’s focused gate receipt.

**R1-F2** · P2 · defect · blocks readiness — Target the installed settings file in the recovery command
- Location: `README.md:742`; acceptance: A5
- Trigger: A player opens Command Prompt on C: and follows the example for a Kingmaker installation on D:.
- Expected: The example renames the exact installed file to an unused backup name regardless of the starting drive.
- Actual: Command Prompt’s `cd` without `/D` leaves the original drive active. The following relative `move` can fail or rename a different FeatureModules.json in the starting directory.
- Why it blocks / does not: Following the documented recovery procedure can leave the installed mod refusing to load and can change an unrelated settings file.
- Requested correction: Use a quoted absolute source path for the rename, or make the rename conditional on successfully changing both drive and directory.
- Requested evidence: Check the revised example against Command Prompt semantics for a Steam library on a different drive and an existing backup name.

**R1-F3** · P2 · required_gap · blocks readiness — Tie the diagnostic and its evidence to builds that contain it
- Location: `planning/GUNSLINGER-REMEDIATION-STATUS.md:46`; acceptance: A5
- Trigger: An owner follows the current POL-03 evidence links, or a player consults the README after rolling back to v0.0.198.
- Expected: Current claims point to the implementing store and preservation test. The guidance identifies which builds provide the detailed diagnostic and keeps the manual recovery steps usable on older releases.
- Actual: The row’s Settings store and Settings tests links resolve to da200b9e3. That store reports only the found schema, and that test deletes the original file. README.md line 734 also promises the detailed log without qualifying the installed version. Both v0.0.186 and v0.0.198 emit the shorter message.
- Why it blocks / does not: The current disposition cites historical code as evidence of the new diagnostic and backup test. A player on an already released rollback target can also be directed to look for details that build never logs.
- Requested correction: Link the current POL-03 claims to the changed store, bootstrap failure path and preservation test. Keep PR #135 and v0.0.186 attributed to the migration-write repair, and qualify the README’s log description for builds containing the diagnostic.
- Requested evidence: Resolve the revised links at their stated revisions and compare the README wording with the tagged v0.0.198 refusal.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository instructions, complete four-file diff, developer report, transcript guide and controller gate receipt.; The entry point in Info.json, Main.Load, ModContext.Create, ModLogger.Failure, FeatureModuleUi, the settings store and its real-file tests.; The README recovery example, Command Prompt’s built-in CD and MOVE help, the POL-03 evidence links and the repository’s record of the pinned JSON reader’s integer limit.
- **Executed verification:** The controller receipt records `Invoke-KmgGate.ps1 -Filter feature-settings` at the exact candidate with an unchanged worktree. Production compiled and all 14 selected tests passed in a 42.7-second gate run.; Read-only `git diff --check` passed for M..H. `git show` confirmed the contents of the register’s linked revision and the shorter refusal at tags v0.0.186 and v0.0.198.
- **Source inspection only:** For a recognized future schema, Main.Load receives the store exception before the settings panel attaches. ModLogger.Failure includes the exception message in `[bootstrap][load.failed]`, and Main.Load returns false.; A JSON reader exception thrown before ReadSchema reaches the generic recovery handler, which attempts a `.malformed.*` copy and returns all-enabled defaults.
- **Required gaps:** Establish refusal and file preservation for the schema-13 input in R1-F1.; Correct the cross-drive recovery example and the revision attribution in the POL-03 guidance.
- **Limitations:** The submitted gate exercised schema values 13 and 2147483648 with a Boolean module setting. The settings-specific overflow finding follows from source inspection and the recorded reader behavior.; Bootstrap logging and panel attachment were traced in source. Native UMM presentation and release qualification were outside this checkpoint.

#### Summary

- **Delivered behavior:** For the two tested future schemas, the store reports the found and supported versions, absolute path and backup instructions. The real-file tests verify byte preservation, unchanged directory entries and ordinary defaults after an explicit rename. Current-schema and successful and failed migration controls passed.
- **Scope reviewed:** Final POL-03 child checkpoint for draft PR #239, covering A1–A5.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Owner acceptance of the player-facing refusal and recovery guidance after correction.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22da7-0f79-7b73-95e4-90e612ae394b`, duration 438.8s, response sha256 `c9afb03fb47c07c1af3e8bbdb14723245ae13dfb0e8e6041509c3e007a69a8fa`, request `kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r01-b159af`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "a8a3419660b2c278f2ad52d6d866f2f26031284f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "A valid schema-13 file can still activate all modules when an unknown field exceeds the installed JSON reader\u2019s integer range. The focused gate passed, but its future-schema cases do not exercise that path. The recovery command and documentation references also need correction.\n\n## Continuation for Codex\n\nReproduce R1-F1 through the real settings store in a temporary directory. Ensure the newer schema takes precedence over an unreadable value in an unknown field, preserve the existing malformed-file and migration behavior, and rerun the focused `feature-settings` gate on the corrected commit. Make the recovery command target the intended file across Windows drives. Link the current POL-03 claims to the implementation and tests that establish them, and qualify the README guidance for older builds. These corrections fit within the existing store, test harness and documentation scope.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt records `Invoke-KmgGate.ps1 -Filter feature-settings` at the exact candidate with an unchanged worktree. Production compiled and all 14 selected tests passed in a 42.7-second gate run.",
      "Read-only `git diff --check` passed for M..H. `git show` confirmed the contents of the register\u2019s linked revision and the shorter refusal at tags v0.0.186 and v0.0.198."
    ],
    "inspected": [
      "The enrolled mission, repository instructions, complete four-file diff, developer report, transcript guide and controller gate receipt.",
      "The entry point in Info.json, Main.Load, ModContext.Create, ModLogger.Failure, FeatureModuleUi, the settings store and its real-file tests.",
      "The README recovery example, Command Prompt\u2019s built-in CD and MOVE help, the POL-03 evidence links and the repository\u2019s record of the pinned JSON reader\u2019s integer limit."
    ],
    "limitations": [
      "The submitted gate exercised schema values 13 and 2147483648 with a Boolean module setting. The settings-specific overflow finding follows from source inspection and the recorded reader behavior.",
      "Bootstrap logging and panel attachment were traced in source. Native UMM presentation and release qualification were outside this checkpoint."
    ],
    "required_gaps": [
      "Establish refusal and file preservation for the schema-13 input in R1-F1.",
      "Correct the cross-drive recovery example and the revision attribution in the POL-03 guidance."
    ],
    "source_inspection_only": [
      "For a recognized future schema, Main.Load receives the store exception before the settings panel attaches. ModLogger.Failure includes the exception message in `[bootstrap][load.failed]`, and Main.Load returns false.",
      "A JSON reader exception thrown before ReadSchema reaches the generic recovery handler, which attempts a `.malformed.*` copy and returns all-enabled defaults."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3"
      ],
      "actual": "JObject.Parse reads every field before ReadSchema sees 13. The pinned JsonTextReader rejects integers above Int64, as documented in \u00a79.1 of docs/GUNSLINGER-SPRINT6-A2-BROWN-FUR-PERSISTENCE.md. The generic catch then copies the file to `.malformed.*` and returns all-enabled defaults. A later settings save can replace the active file.",
      "blocking_rationale": "A newer file with an ordinary schema number can enable a module the player explicitly disabled, without the required refusal or manual recovery step.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The store refuses schema 13, gives the actionable diagnostic and preserves the original bytes and directory entries.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs",
        "line": 29
      },
      "priority": "P2",
      "requested_correction": "Classify an unambiguous newer schema without requiring the installed reader to decode every unknown setting. Preserve the existing handling of supported schemas and genuinely malformed files.",
      "requested_evidence": "Add the trigger to the existing temporary-directory store case. Verify the diagnostic, unchanged bytes and entries, and defaults only after explicit backup. Include the corrected candidate\u2019s focused gate receipt.",
      "title": "Refuse a newer schema before decoding unknown settings",
      "trigger": "Load a writable FeatureModules.json containing `{\"schemaVersion\":13,\"gunslinger\":false,\"futureFlags\":18446744073709551615}`. The unknown field holds a valid unsigned 64-bit integer."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "Command Prompt\u2019s `cd` without `/D` leaves the original drive active. The following relative `move` can fail or rename a different FeatureModules.json in the starting directory.",
      "blocking_rationale": "Following the documented recovery procedure can leave the installed mod refusing to load and can change an unrelated settings file.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The example renames the exact installed file to an unused backup name regardless of the starting drive.",
      "id": "R1-F2",
      "location": {
        "file": "README.md",
        "line": 742
      },
      "priority": "P2",
      "requested_correction": "Use a quoted absolute source path for the rename, or make the rename conditional on successfully changing both drive and directory.",
      "requested_evidence": "Check the revised example against Command Prompt semantics for a Steam library on a different drive and an existing backup name.",
      "title": "Target the installed settings file in the recovery command",
      "trigger": "A player opens Command Prompt on C: and follows the example for a Kingmaker installation on D:."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "The row\u2019s Settings store and Settings tests links resolve to da200b9e3. That store reports only the found schema, and that test deletes the original file. README.md line 734 also promises the detailed log without qualifying the installed version. Both v0.0.186 and v0.0.198 emit the shorter message.",
      "blocking_rationale": "The current disposition cites historical code as evidence of the new diagnostic and backup test. A player on an already released rollback target can also be directed to look for details that build never logs.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Current claims point to the implementing store and preservation test. The guidance identifies which builds provide the detailed diagnostic and keeps the manual recovery steps usable on older releases.",
      "id": "R1-F3",
      "location": {
        "file": "planning/GUNSLINGER-REMEDIATION-STATUS.md",
        "line": 46
      },
      "priority": "P2",
      "requested_correction": "Link the current POL-03 claims to the changed store, bootstrap failure path and preservation test. Keep PR #135 and v0.0.186 attributed to the migration-write repair, and qualify the README\u2019s log description for builds containing the diagnostic.",
      "requested_evidence": "Resolve the revised links at their stated revisions and compare the README wording with the tagged v0.0.198 refusal.",
      "title": "Tie the diagnostic and its evidence to builds that contain it",
      "trigger": "An owner follows the current POL-03 evidence links, or a player consults the README after rolling back to v0.0.198."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r01-b159af",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "For the two tested future schemas, the store reports the found and supported versions, absolute path and backup instructions. The real-file tests verify byte preservation, unchanged directory entries and ordinary defaults after an explicit rename. Current-schema and successful and failed migration controls passed.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner acceptance of the player-facing refusal and recovery guidance after correction."
    ],
    "scope_reviewed": "Final POL-03 child checkpoint for draft PR #239, covering A1\u2013A5.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
