<!-- agent-review:v1 enrollment=kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde key=r02-review part=1/1 sha256=8e0c189b436d7f1c4d8cb5d5c479d26617c0dcfc9e471a10a0d4ba3f9d477352 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `9b469f109b`

**Decision:** `ready_for_owner_review` — All three prior findings are resolved. The shared registration guard detects the missing key after one successful registration, and the new unreadable-pack control preserves cleanup reporting and refuses slot reuse. The paired DATA runs demonstrate that removing the guard breaks the control. Harness identities and catalog changes reconcile with the reviewed source. The remaining historical wording clarification is nonblocking.

#### Findings

**R2-F1** · P3 · optional_polish · non-blocking — Clarify the intermediate unreadable-pack failure in the handoff
- Location: `docs/KNOWN-ISSUE-S12-C-HANDOFF.md:23`; acceptance: S12-C
- Basis: `follow_up` — file:docs/KNOWN-ISSUE-S12-C-HANDOFF.md; origin: repair_regression (The historical description was added in the round-two handoff revision.)
- Consequence: The owner could misunderstand the history of the observer fault, although the corrected behavior and current evidence are clear.
- Evidence: The original registration loop at bfa1090a6 checked the live inputs before injection. At 9ce441578 the Single lookup and dictionary construction preceded the guard. The correction at 621a67207 handles the missing or null dictionary before copying.
- Trigger: The owner reads the cause table to determine what happened before the correction.
- Expected: The handoff distinguishes the original direct-validator weakness from the intermediate private-copy exception path.
- Actual: The Before column says a missing or unreadable pack could be mistaken for the removed key. The original base checked the live pack first. The first-round implementation could instead throw while preparing the private copy, bypassing the cleanup observation.
- Why it blocks / does not: This is a historical wording clarification. It does not affect the verified repair, artifact attribution or corrected catalog inventory.
- Requested correction: Clarify that the intermediate implementation could throw before recording the pack failure in cleanup.
- Requested evidence: A text comparison against the original and first-round registration loops is sufficient.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The private-copy preparation now uses a nullable lookup and only copies a readable dictionary. Missing and unreadable inputs reach the single shared guard. DATA run 20270101T022347Z records one registration, the distinct unreadable-pack cleanup observation, no Duration removal, refused slot reuse and successful enclosing cleanup. The ordinary missing-key control also passed.
- **R1-F2** — `fix_verified` — The four harness source records identify commits, matching Git subtrees, recorded and rebuilt DLL digests, and exact single-line mutations. The corrected 621a67207 harness subtree matches the final candidate. The paired 0.0.223 runs associate those identities with the expected pass and failure, separately from the product producer. The earlier verdicts remain intact.
- **R1-F3** — `fix_verified` — The revised handoff and developer disposition correctly identify nine renamed consumers, nine revised reasons and one sharing description. The field-level diff confirms all 19 edits, with unchanged artwork, GUIDs and game text.

#### Evidence assessment

- **Inspected:** The effective mission, repository instructions, validation policy, workflow, developer report, transcript guide, controller gate receipt and log, prior findings ledger, complete seven-file feature diff and three-file repair diff.; TurnUndeadCotwProbes.cs registration loop and negative controls, TurnUndeadProbes.cs cleanup forwarding, TurnUndeadObserverRules.cs exact fault consumption, ProbeLifecycle.cs slot termination and reuse, and the loader-compat session and build scripts.; The structured four-run evidence, implementation record, S12-C handoff, historical UI cleanup evidence, blueprint manifest, TurnUndeadBlueprints.cs, OwnedIconAssignments.cs, icon catalog and production asset manifest.; Relevant changes between the original 0.0.222 base and the supplied 0.0.223 master tip, including manifest loading, catalog additions and probe lifecycle changes.
- **Executed verification:** Confirmed the controller's focused gate receipt for 9b469f109badb7aba6a3c986f9d063d92b19b45f and independently matched its log SHA-256. Production compilation succeeded. The gate completed 3,554 selected tests with zero failures in 144.4 seconds overall, including 26 passing Turn Undead tests. One unrelated symbolic-link test was not applicable.; Inspected the recorded DATA Windows 10 disposable-copy session 20270101T022347Z with product 0.0.223, UMM 0.31.1 and Call of the Wild 1.14.4c-2.1. Both late controls recorded one registration, the expected localization failure, unrestored child isolation and refused reuse. The enclosing probe passed with clean final cleanup.; Inspected DATA session 20270101T022647Z with the shared check deliberately removed. The missing-key control recorded 24 registration starts, no expected cleanup observation and a failed verdict. The duplicate registration actually completed. The unreadable control was not reached.; Reconciled both retained 0.0.222 sessions with their earlier records. All four sessions report successful transactions, unchanged owner saves and installation, and matching registry hashes before and after restoration.; Verified the mission digest, Git harness subtree identities, exact mutation lines, recorded DLL digest associations, unchanged session recipe, catalog field counts and production icon source/export hashes using read-only checks. Git diff --check passed.
- **Source inspection only:** The absent CurrentPack path skips dictionary construction and reaches the shared guard's original-pack absence check.; The healthy registration assertions, live-state recheck, independent failure preservation and exact cleanup consumption were traced through the affected callers.; The nine catalog consumers retain their released GUIDs and shared artwork. The corrected names and pool descriptions agree with the ordinary product presentation path and existing UI cleanup record.
- **Required gaps:** none
- **Limitations:** The reviewer sandbox was read-only. No builds, catalog validator, native sessions or network operations were rerun. The foreground tool transcript contains the controller gate receipts only.; Native conclusions rely on the committed structured observations and recorded artifact digests. Raw lab sessions, DLLs and rebuild outputs were unavailable for independent replay.; An unreadable CurrentPack was exercised. The absent-pack case was checked through source inspection. The negative mutation stopped before the unreadable case and also exposed nine independent assertions in later registration cases, so its specific missing-key observations establish the regression sensitivity.; The developer-reported catalog validator execution and live open-PR inventory could not be independently confirmed from the supplied transcript.

#### Summary

- **Delivered behavior:** S12-C qualifies as TEST_FIXED. The diagnostic exercises the ordinary shared registration guard after a healthy invocation and detects loss of that guard. The catalog now reflects the existing Turn Undead titles and payment descriptions. Production behavior, artwork and blueprint identities are unchanged.
- **Scope reviewed:** Complete S12-C feature and correction diffs, including registration invocation counting, late localization rereads, collision and baseline controls, restoration ledger and slot reuse, loader-compat session evidence, harness provenance, catalog consumers, blueprint keys, icon bindings and the relevant updated-master changes.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Howie can review the diagnostic and metadata corrections. Merge and release remain separate owner decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cf1a-b9ed-73a3-aa71-1cb7fc7063a9`, duration 302.5s, response sha256 `adb899d8782bf1d17c55f9c7d0aae53da26eb91613240cdb1e81aa4cde7fea6d`, request `kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r02-512d5e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9b469f109badb7aba6a3c986f9d063d92b19b45f",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All three prior findings are resolved. The shared registration guard detects the missing key after one successful registration, and the new unreadable-pack control preserves cleanup reporting and refuses slot reuse. The paired DATA runs demonstrate that removing the guard breaks the control. Harness identities and catalog changes reconcile with the reviewed source. The remaining historical wording clarification is nonblocking.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's focused gate receipt for 9b469f109badb7aba6a3c986f9d063d92b19b45f and independently matched its log SHA-256. Production compilation succeeded. The gate completed 3,554 selected tests with zero failures in 144.4 seconds overall, including 26 passing Turn Undead tests. One unrelated symbolic-link test was not applicable.",
      "Inspected the recorded DATA Windows 10 disposable-copy session 20270101T022347Z with product 0.0.223, UMM 0.31.1 and Call of the Wild 1.14.4c-2.1. Both late controls recorded one registration, the expected localization failure, unrestored child isolation and refused reuse. The enclosing probe passed with clean final cleanup.",
      "Inspected DATA session 20270101T022647Z with the shared check deliberately removed. The missing-key control recorded 24 registration starts, no expected cleanup observation and a failed verdict. The duplicate registration actually completed. The unreadable control was not reached.",
      "Reconciled both retained 0.0.222 sessions with their earlier records. All four sessions report successful transactions, unchanged owner saves and installation, and matching registry hashes before and after restoration.",
      "Verified the mission digest, Git harness subtree identities, exact mutation lines, recorded DLL digest associations, unchanged session recipe, catalog field counts and production icon source/export hashes using read-only checks. Git diff --check passed."
    ],
    "inspected": [
      "The effective mission, repository instructions, validation policy, workflow, developer report, transcript guide, controller gate receipt and log, prior findings ledger, complete seven-file feature diff and three-file repair diff.",
      "TurnUndeadCotwProbes.cs registration loop and negative controls, TurnUndeadProbes.cs cleanup forwarding, TurnUndeadObserverRules.cs exact fault consumption, ProbeLifecycle.cs slot termination and reuse, and the loader-compat session and build scripts.",
      "The structured four-run evidence, implementation record, S12-C handoff, historical UI cleanup evidence, blueprint manifest, TurnUndeadBlueprints.cs, OwnedIconAssignments.cs, icon catalog and production asset manifest.",
      "Relevant changes between the original 0.0.222 base and the supplied 0.0.223 master tip, including manifest loading, catalog additions and probe lifecycle changes."
    ],
    "limitations": [
      "The reviewer sandbox was read-only. No builds, catalog validator, native sessions or network operations were rerun. The foreground tool transcript contains the controller gate receipts only.",
      "Native conclusions rely on the committed structured observations and recorded artifact digests. Raw lab sessions, DLLs and rebuild outputs were unavailable for independent replay.",
      "An unreadable CurrentPack was exercised. The absent-pack case was checked through source inspection. The negative mutation stopped before the unreadable case and also exposed nine independent assertions in later registration cases, so its specific missing-key observations establish the regression sensitivity.",
      "The developer-reported catalog validator execution and live open-PR inventory could not be independently confirmed from the supplied transcript."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The absent CurrentPack path skips dictionary construction and reaches the shared guard's original-pack absence check.",
      "The healthy registration assertions, live-state recheck, independent failure preservation and exact cleanup consumption were traced through the affected callers.",
      "The nine catalog consumers retain their released GUIDs and shared artwork. The corrected names and pool descriptions agree with the ordinary product presentation path and existing UI cleanup record."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S12-C"
      ],
      "actual": "The Before column says a missing or unreadable pack could be mistaken for the removed key. The original base checked the live pack first. The first-round implementation could instead throw while preparing the private copy, bypassing the cleanup observation.",
      "basis": {
        "consequence": "The owner could misunderstand the history of the observer fault, although the corrected behavior and current evidence are clear.",
        "evidence": "The original registration loop at bfa1090a6 checked the live inputs before injection. At 9ce441578 the Single lookup and dictionary construction preceded the guard. The correction at 621a67207 handles the missing or null dictionary before copying.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The historical description was added in the round-two handoff revision.",
        "reference": "file:docs/KNOWN-ISSUE-S12-C-HANDOFF.md",
        "related_to": []
      },
      "blocking_rationale": "This is a historical wording clarification. It does not affect the verified repair, artifact attribution or corrected catalog inventory.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The handoff distinguishes the original direct-validator weakness from the intermediate private-copy exception path.",
      "id": "R2-F1",
      "location": {
        "file": "docs/KNOWN-ISSUE-S12-C-HANDOFF.md",
        "line": 23
      },
      "priority": "P3",
      "requested_correction": "Clarify that the intermediate implementation could throw before recording the pack failure in cleanup.",
      "requested_evidence": "A text comparison against the original and first-round registration loops is sufficient.",
      "title": "Clarify the intermediate unreadable-pack failure in the handoff",
      "trigger": "The owner reads the cause table to determine what happened before the correction."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The private-copy preparation now uses a nullable lookup and only copies a readable dictionary. Missing and unreadable inputs reach the single shared guard. DATA run 20270101T022347Z records one registration, the distinct unreadable-pack cleanup observation, no Duration removal, refused slot reuse and successful enclosing cleanup. The ordinary missing-key control also passed."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The four harness source records identify commits, matching Git subtrees, recorded and rebuilt DLL digests, and exact single-line mutations. The corrected 621a67207 harness subtree matches the final candidate. The paired 0.0.223 runs associate those identities with the expected pass and failure, separately from the product producer. The earlier verdicts remain intact."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The revised handoff and developer disposition correctly identify nine renamed consumers, nine revised reasons and one sharing description. The field-level diff confirms all 19 edits, with unchanged artwork, GUIDs and game text."
    }
  ],
  "request_id": "kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r02-512d5e",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "S12-C qualifies as TEST_FIXED. The diagnostic exercises the ordinary shared registration guard after a healthy invocation and detects loss of that guard. The catalog now reflects the existing Turn Undead titles and payment descriptions. Production behavior, artwork and blueprint identities are unchanged.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie can review the diagnostic and metadata corrections. Merge and release remain separate owner decisions."
    ],
    "scope_reviewed": "Complete S12-C feature and correction diffs, including registration invocation counting, late localization rereads, collision and baseline controls, restoration ledger and slot reuse, loader-compat session evidence, harness provenance, catalog consumers, blueprint keys, icon bindings and the relevant updated-master changes.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
