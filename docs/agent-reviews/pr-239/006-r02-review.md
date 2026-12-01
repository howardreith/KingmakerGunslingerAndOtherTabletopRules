<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 key=r02-review part=1/1 sha256=55f3d3c0af6bfa74c2d73edd1b93f7d1723bdeed1ee20648f9045bf5b10264b5 -->
### Codex GPT-6.2 Astra — review — round 2 — candidate `e57d345c87`

**Decision:** `changes_required` — The focused gate passed all 14 settings tests. The fallback reader still sends a valid newer file to all-enabled defaults and can turn a malformed file into a hard bootstrap refusal. The rollback guidance also overstates when v0.0.198 produces its refusal.

## Continuation for Codex

Correct the two classifications in the real settings store. Preserve the actionable refusal for a single newer schema across equivalent JSON spellings and valid unknown fields. Keep malformed-number inputs on the existing recovery path. Exercise both outcomes in the temporary-directory harness and run the focused feature-settings gate on the corrected commit. Update the README to explain when a legacy build can recover defaults and when the player should make the backup. The work remains within POL-03 and its existing migration guarantees.

#### Findings

**R1-F1** · P2 · defect · blocks readiness — Refuse equivalent newer files when an unknown number exceeds the reader range
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs:231`; acceptance: A1, A2, A3
- Trigger: Load {"schema\u0056ersion":13,"gunslinger":false,"futureFlags":18446744073709551615}. It represents the same JSON object as the passing round-one fixture.
- Expected: Refuse schema 13 with the supported schema, exact path and manual backup instructions. Preserve the original bytes and directory entries.
- Actual: The oversized integer triggers FindFutureSchema. The framework exposes the escaped member name through a mapped XML item element, which the LocalName and empty-namespace check skips. Load then copies the file to .malformed.* and returns all-enabled defaults. The same fallback also rejects valid unknown data containing an object whose first member is numeric __type, or a value nested beyond its default depth of 32.
- Why it blocks / does not: An equivalent spelling of the passing fixture can enable a module the player disabled. A later settings save can replace the active newer file before the player has chosen a backup.
- Requested correction: Identify the decoded top-level JSON member and preserve refusal across valid unknown values. Keep XML member mapping, reserved metadata names and the XML depth quota from deciding that a newer settings file is malformed.
- Requested evidence: Exercise the escaped-key case and the unknown-value variants in the existing store test. Verify the full diagnostic, unchanged bytes and entries, and normal defaults with the original bytes preserved after an explicit rename.

**R2-F1** · P2 · defect · blocks readiness — Preserve malformed recovery for an incomplete numeric value
- Location: `src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs:243`; acceptance: A1, A4
- Trigger: Load {"schemaVersion":13,"futureFlags":1e}.
- Expected: Preserve the established malformed-recovery outcome, including the warning, recovery copy, intact source and default settings.
- Actual: Json.NET rejects 1e. The fallback reader's ReadNumericalText consumes it up to the closing brace as text. FindFutureSchema checks the digits of the schema alone, returns 13, and causes bootstrap to abort with a downgrade diagnostic.
- Why it blocks / does not: A typo in a settings value now disables the mod and directs the player to rename the file. The existing malformed-file recovery previously handled this input.
- Requested correction: Distinguish a syntactically valid number outside the installed reader's range from an invalid numeric token before promoting a parse failure to a newer-schema refusal.
- Requested evidence: Add the incomplete-exponent input alongside the valid unsigned-integer case. Verify malformed recovery for the former and byte-preserving refusal for the latter through the real store.

**R2-F2** · P2 · required_gap · blocks readiness — Qualify the refusal guarantee for released rollback builds
- Location: `README.md:733`; acceptance: A5
- Trigger: A player rolls back to v0.0.198 with the candidate's {"schemaVersion":2147483648,"gunslinger":false} fixture.
- Expected: The downgrade guidance explains when a legacy build can emit the shorter refusal and places the backup step before relying on that build to read the newer file.
- Actual: The README says the mod refuses to load and describes v0.0.198's shorter refusal. At that tag, RequireInteger narrows the schema to Int32 before the refusal check. Overflow enters malformed recovery and the mod can continue with defaults.
- Why it blocks / does not: A player relying on the promised refusal can start the older build with disabled modules enabled and later save over the active settings path.
- Requested correction: Qualify the legacy refusal by the older build's ability to parse the file and schema. Tell players who need to preserve their choices to back up the newer file before the first legacy launch.
- Requested evidence: Check the revised wording against both tagged v0.0.198 paths, using schema 13 for the shorter refusal and schema 2147483648 for malformed recovery.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The exact unsigned-integer fixture and its reordered control pass. An equivalent escaped spelling of the top-level key still reaches the same malformed-recovery branch, so the required newer-file refusal remains incomplete.
- **R1-F2** — `fix_verified` — The quoted absolute source identifies the installed file regardless of the starting drive. REN takes a leaf destination in the source directory, and the README directs the player to choose an unused backup name.
- **R1-F3** — `fix_verified` — The store, bootstrap, test and guidance links resolve at the candidate. The README correctly distinguishes the detailed message from the shorter one v0.0.198 emits for a parseable schema 13. PR #135 and v0.0.186 remain attributed to the migration-write repair. R2-F2 concerns the separate legacy parse-failure path.

#### Evidence assessment

- **Inspected:** The enrolled A1–A5 mission, repository instructions, validation policy, workflow, developer report, transcript guide and prior findings ledger.; The repair diff from a8a3419660b2c278f2ad52d6d866f2f26031284f, the complete feature diff, both project references, the real-store tests, the README and the POL-03 register row.; The controller receipt and log, the v0.0.186 and v0.0.198 settings stores, and the PR #135 migration-write attribution.
- **Executed verification:** The controller ran scripts/Invoke-KmgGate.ps1 -Filter feature-settings on e57d345c87844682a6837c9bf0fb0a897e82f75f. Production compiled and 14 of 14 selected tests passed in a 103.1-second gate. The selection included future-schema refusal, failed and successful migration writes, and current-schema loading.; The supplied gate log matched its receipt SHA-256 b03d097d87a717b0dfeeb50f196c4302fbe53fd11efc5f217830848920bcfd43. The mission digest matched the request, and git diff --check passed for the repair.; An independent in-memory JSON syntax check decoded schema\u0056ersion to schemaVersion and rejected the incomplete exponent 1e.
- **Source inspection only:** ModContext.Create calls the store before publishing the context. On refusal, Main.Load clears the GUI callbacks, logs the exception through ModLogger.Failure under [bootstrap][load.failed] and returns false.; Read-only inspection of the Windows .NET Framework System.Runtime.Serialization IL established how XmlJsonReader maps escaped member names, handles __type, applies the depth quota and reads numeric text. Those observations support the untested counterexamples.; The revised register links resolve in the candidate. Command Prompt's REN syntax accepts the documented absolute source and leaf destination.
- **Required gaps:** Correct real-store outcomes for the valid newer-file variants in R1-F1 and the malformed numeric token in R2-F1, with a focused receipt for the corrected candidate.; Accurate legacy rollback guidance for files that v0.0.198 cannot parse or whose schema it cannot represent.
- **Limitations:** The additional store outcomes below are source and framework IL traces. The supplied gate exercised the fixtures present at the candidate.; The foreground transcript supplies the gate receipt. The separate pre-correction failure and rename-collision exercise are developer-reported only.; Native UMM presentation and release qualification remain unobserved.

#### Summary

- **Delivered behavior:** For the four tested newer files, the store reports both schemas, the exact path and the manual recovery step. The tests verify unchanged bytes and directory entries on refusal, then ordinary defaults and an intact backup after renaming. The selected migration controls pass.
- **Scope reviewed:** Final review of POL-03 A1–A5, including the round-two parser repair, affected settings paths, player guidance and candidate-bound validation.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Acceptance of the corrected player-facing diagnostic and rollback guidance. Merge and release decisions remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22db7-f296-7d62-90a2-9e6136589151`, duration 678.4s, response sha256 `6eaea6c8232a7c538bb4c893f16edfb4430e2f2560b990e57838029153f13e17`, request `kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r02-844d93`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e57d345c87844682a6837c9bf0fb0a897e82f75f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed all 14 settings tests. The fallback reader still sends a valid newer file to all-enabled defaults and can turn a malformed file into a hard bootstrap refusal. The rollback guidance also overstates when v0.0.198 produces its refusal.\n\n## Continuation for Codex\n\nCorrect the two classifications in the real settings store. Preserve the actionable refusal for a single newer schema across equivalent JSON spellings and valid unknown fields. Keep malformed-number inputs on the existing recovery path. Exercise both outcomes in the temporary-directory harness and run the focused feature-settings gate on the corrected commit. Update the README to explain when a legacy build can recover defaults and when the player should make the backup. The work remains within POL-03 and its existing migration guarantees.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller ran scripts/Invoke-KmgGate.ps1 -Filter feature-settings on e57d345c87844682a6837c9bf0fb0a897e82f75f. Production compiled and 14 of 14 selected tests passed in a 103.1-second gate. The selection included future-schema refusal, failed and successful migration writes, and current-schema loading.",
      "The supplied gate log matched its receipt SHA-256 b03d097d87a717b0dfeeb50f196c4302fbe53fd11efc5f217830848920bcfd43. The mission digest matched the request, and git diff --check passed for the repair.",
      "An independent in-memory JSON syntax check decoded schema\\u0056ersion to schemaVersion and rejected the incomplete exponent 1e."
    ],
    "inspected": [
      "The enrolled A1\u2013A5 mission, repository instructions, validation policy, workflow, developer report, transcript guide and prior findings ledger.",
      "The repair diff from a8a3419660b2c278f2ad52d6d866f2f26031284f, the complete feature diff, both project references, the real-store tests, the README and the POL-03 register row.",
      "The controller receipt and log, the v0.0.186 and v0.0.198 settings stores, and the PR #135 migration-write attribution."
    ],
    "limitations": [
      "The additional store outcomes below are source and framework IL traces. The supplied gate exercised the fixtures present at the candidate.",
      "The foreground transcript supplies the gate receipt. The separate pre-correction failure and rename-collision exercise are developer-reported only.",
      "Native UMM presentation and release qualification remain unobserved."
    ],
    "required_gaps": [
      "Correct real-store outcomes for the valid newer-file variants in R1-F1 and the malformed numeric token in R2-F1, with a focused receipt for the corrected candidate.",
      "Accurate legacy rollback guidance for files that v0.0.198 cannot parse or whose schema it cannot represent."
    ],
    "source_inspection_only": [
      "ModContext.Create calls the store before publishing the context. On refusal, Main.Load clears the GUI callbacks, logs the exception through ModLogger.Failure under [bootstrap][load.failed] and returns false.",
      "Read-only inspection of the Windows .NET Framework System.Runtime.Serialization IL established how XmlJsonReader maps escaped member names, handles __type, applies the depth quota and reads numeric text. Those observations support the untested counterexamples.",
      "The revised register links resolve in the candidate. Command Prompt's REN syntax accepts the documented absolute source and leaf destination."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3"
      ],
      "actual": "The oversized integer triggers FindFutureSchema. The framework exposes the escaped member name through a mapped XML item element, which the LocalName and empty-namespace check skips. Load then copies the file to .malformed.* and returns all-enabled defaults. The same fallback also rejects valid unknown data containing an object whose first member is numeric __type, or a value nested beyond its default depth of 32.",
      "blocking_rationale": "An equivalent spelling of the passing fixture can enable a module the player disabled. A later settings save can replace the active newer file before the player has chosen a backup.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Refuse schema 13 with the supported schema, exact path and manual backup instructions. Preserve the original bytes and directory entries.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs",
        "line": 231
      },
      "priority": "P2",
      "requested_correction": "Identify the decoded top-level JSON member and preserve refusal across valid unknown values. Keep XML member mapping, reserved metadata names and the XML depth quota from deciding that a newer settings file is malformed.",
      "requested_evidence": "Exercise the escaped-key case and the unknown-value variants in the existing store test. Verify the full diagnostic, unchanged bytes and entries, and normal defaults with the original bytes preserved after an explicit rename.",
      "title": "Refuse equivalent newer files when an unknown number exceeds the reader range",
      "trigger": "Load {\"schema\\u0056ersion\":13,\"gunslinger\":false,\"futureFlags\":18446744073709551615}. It represents the same JSON object as the passing round-one fixture."
    },
    {
      "acceptance_ids": [
        "A1",
        "A4"
      ],
      "actual": "Json.NET rejects 1e. The fallback reader's ReadNumericalText consumes it up to the closing brace as text. FindFutureSchema checks the digits of the schema alone, returns 13, and causes bootstrap to abort with a downgrade diagnostic.",
      "blocking_rationale": "A typo in a settings value now disables the mod and directs the player to rename the file. The existing malformed-file recovery previously handled this input.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Preserve the established malformed-recovery outcome, including the warning, recovery copy, intact source and default settings.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/FeatureModules/FeatureModuleSettingsStore.cs",
        "line": 243
      },
      "priority": "P2",
      "requested_correction": "Distinguish a syntactically valid number outside the installed reader's range from an invalid numeric token before promoting a parse failure to a newer-schema refusal.",
      "requested_evidence": "Add the incomplete-exponent input alongside the valid unsigned-integer case. Verify malformed recovery for the former and byte-preserving refusal for the latter through the real store.",
      "title": "Preserve malformed recovery for an incomplete numeric value",
      "trigger": "Load {\"schemaVersion\":13,\"futureFlags\":1e}."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "The README says the mod refuses to load and describes v0.0.198's shorter refusal. At that tag, RequireInteger narrows the schema to Int32 before the refusal check. Overflow enters malformed recovery and the mod can continue with defaults.",
      "blocking_rationale": "A player relying on the promised refusal can start the older build with disabled modules enabled and later save over the active settings path.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The downgrade guidance explains when a legacy build can emit the shorter refusal and places the backup step before relying on that build to read the newer file.",
      "id": "R2-F2",
      "location": {
        "file": "README.md",
        "line": 733
      },
      "priority": "P2",
      "requested_correction": "Qualify the legacy refusal by the older build's ability to parse the file and schema. Tell players who need to preserve their choices to back up the newer file before the first legacy launch.",
      "requested_evidence": "Check the revised wording against both tagged v0.0.198 paths, using schema 13 for the shorter refusal and schema 2147483648 for malformed recovery.",
      "title": "Qualify the refusal guarantee for released rollback builds",
      "trigger": "A player rolls back to v0.0.198 with the candidate's {\"schemaVersion\":2147483648,\"gunslinger\":false} fixture."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The exact unsigned-integer fixture and its reordered control pass. An equivalent escaped spelling of the top-level key still reaches the same malformed-recovery branch, so the required newer-file refusal remains incomplete."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The quoted absolute source identifies the installed file regardless of the starting drive. REN takes a leaf destination in the source directory, and the README directs the player to choose an unused backup name."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The store, bootstrap, test and guidance links resolve at the candidate. The README correctly distinguishes the detailed message from the shorter one v0.0.198 emits for a parseable schema 13. PR #135 and v0.0.186 remain attributed to the migration-write repair. R2-F2 concerns the separate legacy parse-failure path."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r02-844d93",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "For the four tested newer files, the store reports both schemas, the exact path and the manual recovery step. The tests verify unchanged bytes and directory entries on refusal, then ordinary defaults and an intact backup after renaming. The selected migration controls pass.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Acceptance of the corrected player-facing diagnostic and rollback guidance. Merge and release decisions remain with the owner."
    ],
    "scope_reviewed": "Final review of POL-03 A1\u2013A5, including the round-two parser repair, affected settings paths, player guidance and candidate-bound validation.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
