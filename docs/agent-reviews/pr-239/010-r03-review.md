<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 key=r03-review part=1/1 sha256=6b3a23e20e9f51af93238dc3c7097a459ffe0a6ed813393ad0d950b12d1ce45d -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `5c9045b1c9`

**Decision:** `changes_required` — All three pending findings are fixed for their reported triggers. A separate date-conversion defect can still send a valid schema-13 file through malformed recovery, enabling modules the player disabled.

## Continuation for Codex

Exercise R3-F1 through the existing temporary-directory settings test. Check the date string on its own and after an oversized integer so both reader paths are covered. Preserve the refusal diagnostic, original bytes and directory entries in both cases. Retain the malformed and migration controls and run the required feature-settings focused gate on the correction. An observation showing that the pinned store already refuses both fixtures would also resolve the finding.

#### Findings

**R3-F1** · P2 · defect · blocks readiness — Prevent date conversion in an unknown field from bypassing newer-schema refusal
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs:210`; acceptance: A1, A2, A3
- Trigger: Load {"schemaVersion":13,"gunslinger":false,"futureDate":"\/Date(253402300800000)\/"}. Adding an earlier futureFlags value of 18446744073709551615 exercises the second reader with the same string.
- Expected: Refuse schema 13 with the supported schema, exact path and manual backup instructions. Leave the original bytes and directory entries intact.
- Actual: JObject.Parse enables automatic Microsoft-date parsing. The unknown string converts to 3155378976000000000 ticks, one above the CLR maximum. The resulting ArgumentOutOfRangeException bypasses the JsonReaderException handler and reaches Load's general catch, which copies the file to .malformed.* and returns all-enabled defaults. If an oversized integer occurs first, the normalized JsonTextReader at line 232 also enables date conversion.
- Why it blocks / does not: A valid newer file can start the mod with an explicit OFF choice turned on. A later settings save can replace the active file before the player chooses a backup.
- Requested correction: Keep unknown JSON strings opaque when deciding whether to refuse a newer schema. Cover both the initial object read and the normalized recovery read.
- Requested evidence: Drive both variants through FeatureModuleSettingsStore.Load with the pinned Newtonsoft.Json reference. Assert the diagnostic, unchanged bytes and entries, then normal missing-file defaults and intact backup bytes after an explicit rename.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The real-store case passed with the escaped schema key, numeric __type member, 40 nested arrays and oversized unsigned integer. It checks the diagnostic, bytes, directory entries and backup after rename. R3-F1 has a separate cause and also applies without an oversized integer.
- **R2-F1** — `fix_verified` — The recovery scan cannot consume the incomplete exponent in 1e. The exact input now passes the malformed-recovery assertion, alongside the byte-preserving refusal control for a valid oversized integer.
- **R2-F2** — `fix_verified` — The README puts preservation before the first legacy launch and conditions the shorter refusal on successful parsing of both file and schema. That matches both tagged v0.0.198 paths.

#### Evidence assessment

- **Inspected:** The mission, repository instructions, prior findings ledger, developer report, transcript pointer, gate receipt and gate log.; The round 2 repair diff and the full four-file feature diff, including the settings store, real-store test, README recovery instructions and current POL-03 row.; ModContext.Create, Main.Load, ModLogger.Failure, the repository's documented Newtonsoft.Json 8 date handling, and the tagged v0.0.186 and v0.0.198 settings stores.
- **Executed verification:** The controller receipt binds the focused feature-settings gate to the candidate with an unchanged worktree and exit code 0. Production compilation took 24.3 seconds. All 14 selected tests passed, including future-schema refusal, malformed recovery and failed migration-write preservation. Total gate duration was 63.7 seconds.; Verified the gate log SHA-256 as 9352ee9b4168b82a823887b70a646f77b223a462868f4ad2d9841a4bdf5ddf32 and the mission hash against the request. The base-to-candidate git diff --check passed.; A read-only check confirmed that the R3-F1 fixture is valid JSON and that its timestamp converts to exactly one tick beyond DateTime.MaxValue. Windows PowerShell 5.1's separate JSON parser raised ArgumentOutOfRangeException on the escaped date literal.
- **Source inspection only:** ModContext.Create loads settings before publishing the context. On refusal, Main.Load clears the GUI callbacks, reports the exception through ModLogger.Failure under [bootstrap][load.failed], and returns false.; The tagged v0.0.198 store emits the shorter refusal for schema 13. Its Int32 conversion sends schema 2147483648 through malformed recovery. The v0.0.186 migration-write repair remains separately attributed.
- **Required gaps:** Demonstrate byte-preserving refusal through the pinned settings store for R3-F1 on both the ordinary read and the numeric recovery read.
- **Limitations:** The date-range result for the candidate is a source trace. The PowerShell comparison used a different parser, and the supplied gate did not exercise that fixture.; Native UMM presentation was unobserved. The foreground evidence packet contained the focused gate receipt and log. The separate red-run and earlier rename-command logs were unavailable for independent inspection.

#### Summary

- **Delivered behavior:** The tested newer files produce one actionable refusal and remain intact until explicitly renamed. The focused gate confirms current settings and migration-write behavior. The downgrade guidance now describes when a legacy build can continue with defaults.
- **Scope reviewed:** Final POL-03 child checkpoint for draft PR #239, acceptance IDs A1 through A5.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Player-facing recovery wording and the eventual merge and release decisions after the remaining refusal case is resolved.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22dcb-b3ed-7c80-8866-5ce793dd4483`, duration 656.3s, response sha256 `6befd35c91bf6fd4968cb6d65b8fd24706c469b0a59e84d08ffebac93c48eebf`, request `kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r03-a3b463`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "5c9045b1c99eafc79b4bf9870bb07d911ce2b77c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "All three pending findings are fixed for their reported triggers. A separate date-conversion defect can still send a valid schema-13 file through malformed recovery, enabling modules the player disabled.\n\n## Continuation for Codex\n\nExercise R3-F1 through the existing temporary-directory settings test. Check the date string on its own and after an oversized integer so both reader paths are covered. Preserve the refusal diagnostic, original bytes and directory entries in both cases. Retain the malformed and migration controls and run the required feature-settings focused gate on the correction. An observation showing that the pinned store already refuses both fixtures would also resolve the finding.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt binds the focused feature-settings gate to the candidate with an unchanged worktree and exit code 0. Production compilation took 24.3 seconds. All 14 selected tests passed, including future-schema refusal, malformed recovery and failed migration-write preservation. Total gate duration was 63.7 seconds.",
      "Verified the gate log SHA-256 as 9352ee9b4168b82a823887b70a646f77b223a462868f4ad2d9841a4bdf5ddf32 and the mission hash against the request. The base-to-candidate git diff --check passed.",
      "A read-only check confirmed that the R3-F1 fixture is valid JSON and that its timestamp converts to exactly one tick beyond DateTime.MaxValue. Windows PowerShell 5.1's separate JSON parser raised ArgumentOutOfRangeException on the escaped date literal."
    ],
    "inspected": [
      "The mission, repository instructions, prior findings ledger, developer report, transcript pointer, gate receipt and gate log.",
      "The round 2 repair diff and the full four-file feature diff, including the settings store, real-store test, README recovery instructions and current POL-03 row.",
      "ModContext.Create, Main.Load, ModLogger.Failure, the repository's documented Newtonsoft.Json 8 date handling, and the tagged v0.0.186 and v0.0.198 settings stores."
    ],
    "limitations": [
      "The date-range result for the candidate is a source trace. The PowerShell comparison used a different parser, and the supplied gate did not exercise that fixture.",
      "Native UMM presentation was unobserved. The foreground evidence packet contained the focused gate receipt and log. The separate red-run and earlier rename-command logs were unavailable for independent inspection."
    ],
    "required_gaps": [
      "Demonstrate byte-preserving refusal through the pinned settings store for R3-F1 on both the ordinary read and the numeric recovery read."
    ],
    "source_inspection_only": [
      "ModContext.Create loads settings before publishing the context. On refusal, Main.Load clears the GUI callbacks, reports the exception through ModLogger.Failure under [bootstrap][load.failed], and returns false.",
      "The tagged v0.0.198 store emits the shorter refusal for schema 13. Its Int32 conversion sends schema 2147483648 through malformed recovery. The v0.0.186 migration-write repair remains separately attributed."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3"
      ],
      "actual": "JObject.Parse enables automatic Microsoft-date parsing. The unknown string converts to 3155378976000000000 ticks, one above the CLR maximum. The resulting ArgumentOutOfRangeException bypasses the JsonReaderException handler and reaches Load's general catch, which copies the file to .malformed.* and returns all-enabled defaults. If an oversized integer occurs first, the normalized JsonTextReader at line 232 also enables date conversion.",
      "blocking_rationale": "A valid newer file can start the mod with an explicit OFF choice turned on. A later settings save can replace the active file before the player chooses a backup.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Refuse schema 13 with the supported schema, exact path and manual backup instructions. Leave the original bytes and directory entries intact.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs",
        "line": 210
      },
      "priority": "P2",
      "requested_correction": "Keep unknown JSON strings opaque when deciding whether to refuse a newer schema. Cover both the initial object read and the normalized recovery read.",
      "requested_evidence": "Drive both variants through FeatureModuleSettingsStore.Load with the pinned Newtonsoft.Json reference. Assert the diagnostic, unchanged bytes and entries, then normal missing-file defaults and intact backup bytes after an explicit rename.",
      "title": "Prevent date conversion in an unknown field from bypassing newer-schema refusal",
      "trigger": "Load {\"schemaVersion\":13,\"gunslinger\":false,\"futureDate\":\"\\/Date(253402300800000)\\/\"}. Adding an earlier futureFlags value of 18446744073709551615 exercises the second reader with the same string."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The real-store case passed with the escaped schema key, numeric __type member, 40 nested arrays and oversized unsigned integer. It checks the diagnostic, bytes, directory entries and backup after rename. R3-F1 has a separate cause and also applies without an oversized integer."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The recovery scan cannot consume the incomplete exponent in 1e. The exact input now passes the malformed-recovery assertion, alongside the byte-preserving refusal control for a valid oversized integer."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The README puts preservation before the first legacy launch and conditions the shorter refusal on successful parsing of both file and schema. That matches both tagged v0.0.198 paths."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r03-a3b463",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The tested newer files produce one actionable refusal and remain intact until explicitly renamed. The focused gate confirms current settings and migration-write behavior. The downgrade guidance now describes when a legacy build can continue with defaults.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Player-facing recovery wording and the eventual merge and release decisions after the remaining refusal case is resolved."
    ],
    "scope_reviewed": "Final POL-03 child checkpoint for draft PR #239, acceptance IDs A1 through A5.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
