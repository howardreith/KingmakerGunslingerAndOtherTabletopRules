<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r01-review part=1/1 sha256=fb6eed9444a0609b5efed475c213b7c4059c2923d66cdd1774426844bd1d3033 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `b132eabc0a`

**Decision:** `changes_required` — The recorded donor and private buff agree on both effect links, and the focused gate passed. C1 still lacks evidence that the exact profile was verified before runtime acquisition. The provider-present session can also report success with an FX call on the wrong recipient or with its required observer result missing.

## Continuation for Codex

Recover the original pre-lease admission record if available. Bind the observed FX prefab and recipient to the selected buff, and require the named observer result alongside the product result. Use the retained records for reader-only checks. A changed native observer needs the affected guarded session again, with restoration verified. Keep the correction within the save-free RISK-07 scope. The observed empty removal link agrees with the provider contract.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — Establish that profile admission preceded the runtime lease
- Location: `docs/evidence/tabletop-followup-s3/suggestion-effects.json:4`; acceptance: C1
- Trigger: A same-version provider DLL with different bytes is placed in the disposable copy before the provider-present session starts.
- Expected: Before acquiring the runtime, verify the exact package, declared save-free profile and provider DLL hashes together against the intake selected for the session.
- Actual: The two profile SHA-256 values reproduce the session JSON files. The loader runner admits the product at line 158, acquires the lease at line 167, and passes ownerMods to staging at line 185. Staging records provider hashes from the pristine folders. Those values match the declaration, but the supplied evidence contains no pre-lease resolver result tying those inputs to the launch.
- Why it blocks / does not: C1 explicitly requires verification before acquisition. Matching hashes in the completed session establish the recorded identities without establishing when they were checked.
- Requested correction: Surface the original pre-lease check and its connection to the recorded session. If that evidence is unavailable, make the documented launch path perform and record the comparison before acquisition and identify the new run separately.
- Requested evidence: A sanitized admission record showing the package digest, profile and scenario, expected and observed provider hashes, and its ordering relative to the corresponding lease. If the admission path changes, show that a mismatched digest stops before acquisition.

**R1-F2** · P1 · defect · blocks readiness — Verify the recipient and prefab passed to the native FX helper
- Location: `tools/LoaderCompatHarness/SuggestionEffectsProbe.cs:138`; acceptance: C3
- Trigger: SpawnFxOnUnit receives a different non-null unit view or prefab during the tracked buff call.
- Expected: The native helper arguments identify the tracked recipient’s view and the prefab resolved from the selected link. The empty removal link yields a null prefab and no spawned object on that recipient.
- Actual: The probe fills target from buff.Owner before the helper runs. RecordNativeSpawn reduces the helper’s actual view to a non-null boolean. The verdict compares link presence with whether any object was returned. The receipt records Daze00_Cycle by name, but a call on the caster’s view would carry the same recorded recipient ID and pass.
- Why it blocks / does not: The start and removal rows identify one buff instance. They do not establish that the selected effect was dispatched to that buff’s recipient, which is material to C3 lifecycle attribution.
- Requested correction: Compare the helper’s actual view with the tracked buff owner’s view and its prefab argument with the resolved effect link. Require those comparisons in the verdict and retain them in the evidence.
- Requested evidence: A provider-present observation joining the actual FX recipient and prefab to the same buff’s start and removal, the product cast source and target, and the first damage event. Show that a wrong non-null view or prefab fails the attribution check.

**R1-F3** · P2 · defect · blocks readiness — Require the FX observer result when the product owns process exit
- Location: `scripts/compatibility/loader-compat/sessions/tabletop-s3-suggestion-present.json:16`; acceptance: C2, C3
- Trigger: The product completes successfully after loader identity and isolation were recorded, but the harness fails to write its final result.
- Expected: This combined session requires a successful kmgSuggestionEffects result as well as a successful product terminal scenario and verified restoration.
- Actual: Adding a product to this launch selects the runner fallback at Invoke-LoaderCompatSession.ps1 line 319. When harness-result.json is missing, the fallback accepts the isolation marker. The session’s required log strings cover initialization and provider activation, so the wrapper can return PASS without either final-link readback or FX observation. The submitted run does contain an observer result.
- Why it blocks / does not: The new session is the reproduction path for C2 and C3. Its verdict can certify those observations when they are missing.
- Requested correction: Make the verdict for this session require the completed, successful named FX probe. Scope the requirement to launches that request the observation.
- Requested evidence: A focused verdict check accepts the complete recorded result and rejects the same successful product result with the harness result omitted.

#### Evidence assessment

- **Inspected:** The governing C1–C4 mission, repository instructions, validation policy, review workflow, developer report, transcript, gate receipt and empty prior-findings ledger.; All seven changed files, the declared compatibility profile, the package admission and loader-session paths, the Suggestion binding code and the existing suggestion-terminals fixture.
- **Executed verification:** The controller receipt confirms the focused suggestion gate on b132eabc0a73c195b3c710c862751381ca1c244d. Production compiled, protection-alignment.sprint32-suggestion passed 1/1, and the gate took 29.1 seconds.; Read-only checks reproduced both session-file SHA-256 values, matched the recorded provider versions and DLL digests to compatibility/profiles.json, and confirmed that only documentation and curated evidence changed after harness commit d8a1c4182174668fbb81169a85c7c5854c1a7e5c.; The committed extracts record separate absent and present launches of 97 and 537 seconds. Both report successful transaction completion, registry restoration, and unchanged owner installation and 95 saves. The present extract records a 31-damage hit and an undamaged sibling whose last-present and first-absent samples bracketed expiry by 0.033 game seconds.
- **Source inspection only:** The product fixture checks real Standard-command completion and slot expenditure, correlates positive weapon damage with the first target, and observes the second effect at its original deadline.; Tracing the loader runner and FX probe established the admission ordering and false-pass paths described in the findings.
- **Required gaps:** Evidence of package and provider-profile verification before lease acquisition.; Native attribution of the selected prefab to the actual recipient view.; A provider-present session verdict that requires the FX observer to finish successfully.
- **Limitations:** The native observations come from the committed extracts. The foreground transcript supplies the controller gate receipt, while the original machine-local native files are identified by digest. The reviewer performed no build or game launch.

#### Summary

- **Delivered behavior:** The absent control recorded two empty private links. With CowWithHat 1.4.5 and CotW 1.14.4c-2.1, the donor and private buff shared the Daze start asset and an empty removal link. The present run recorded a Daze clone, damage removal of one buff and independent expiry of the other. These observations support the decision to leave gameplay code intact.
- **Scope reviewed:** Final C1–C4 review of the save-free Suggestion sessions on Kingmaker 2.1.7b and UMM 0.31.1, using the Sprint 3 launch product.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether a contemporaneous pre-lease admission record exists for the reported runs.
- **Remaining owner review:** Owner acceptance of the RISK-07 result for the named profile after the admission and observation findings are resolved.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22dc9-94c0-7812-b39e-82d308d0bb10`, duration 518.1s, response sha256 `59aca68e45359e057f6e4de4a333b88c03f74a19b7191301801f2ec2c822c38e`, request `kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r01-14e1fb`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "b132eabc0a73c195b3c710c862751381ca1c244d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The recorded donor and private buff agree on both effect links, and the focused gate passed. C1 still lacks evidence that the exact profile was verified before runtime acquisition. The provider-present session can also report success with an FX call on the wrong recipient or with its required observer result missing.\n\n## Continuation for Codex\n\nRecover the original pre-lease admission record if available. Bind the observed FX prefab and recipient to the selected buff, and require the named observer result alongside the product result. Use the retained records for reader-only checks. A changed native observer needs the affected guarded session again, with restoration verified. Keep the correction within the save-free RISK-07 scope. The observed empty removal link agrees with the provider contract.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt confirms the focused suggestion gate on b132eabc0a73c195b3c710c862751381ca1c244d. Production compiled, protection-alignment.sprint32-suggestion passed 1/1, and the gate took 29.1 seconds.",
      "Read-only checks reproduced both session-file SHA-256 values, matched the recorded provider versions and DLL digests to compatibility/profiles.json, and confirmed that only documentation and curated evidence changed after harness commit d8a1c4182174668fbb81169a85c7c5854c1a7e5c.",
      "The committed extracts record separate absent and present launches of 97 and 537 seconds. Both report successful transaction completion, registry restoration, and unchanged owner installation and 95 saves. The present extract records a 31-damage hit and an undamaged sibling whose last-present and first-absent samples bracketed expiry by 0.033 game seconds."
    ],
    "inspected": [
      "The governing C1\u2013C4 mission, repository instructions, validation policy, review workflow, developer report, transcript, gate receipt and empty prior-findings ledger.",
      "All seven changed files, the declared compatibility profile, the package admission and loader-session paths, the Suggestion binding code and the existing suggestion-terminals fixture."
    ],
    "limitations": [
      "The native observations come from the committed extracts. The foreground transcript supplies the controller gate receipt, while the original machine-local native files are identified by digest. The reviewer performed no build or game launch."
    ],
    "required_gaps": [
      "Evidence of package and provider-profile verification before lease acquisition.",
      "Native attribution of the selected prefab to the actual recipient view.",
      "A provider-present session verdict that requires the FX observer to finish successfully."
    ],
    "source_inspection_only": [
      "The product fixture checks real Standard-command completion and slot expenditure, correlates positive weapon damage with the first target, and observes the second effect at its original deadline.",
      "Tracing the loader runner and FX probe established the admission ordering and false-pass paths described in the findings."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C1"
      ],
      "actual": "The two profile SHA-256 values reproduce the session JSON files. The loader runner admits the product at line 158, acquires the lease at line 167, and passes ownerMods to staging at line 185. Staging records provider hashes from the pristine folders. Those values match the declaration, but the supplied evidence contains no pre-lease resolver result tying those inputs to the launch.",
      "blocking_rationale": "C1 explicitly requires verification before acquisition. Matching hashes in the completed session establish the recorded identities without establishing when they were checked.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Before acquiring the runtime, verify the exact package, declared save-free profile and provider DLL hashes together against the intake selected for the session.",
      "id": "R1-F1",
      "location": {
        "file": "docs/evidence/tabletop-followup-s3/suggestion-effects.json",
        "line": 4
      },
      "priority": "P1",
      "requested_correction": "Surface the original pre-lease check and its connection to the recorded session. If that evidence is unavailable, make the documented launch path perform and record the comparison before acquisition and identify the new run separately.",
      "requested_evidence": "A sanitized admission record showing the package digest, profile and scenario, expected and observed provider hashes, and its ordering relative to the corresponding lease. If the admission path changes, show that a mismatched digest stops before acquisition.",
      "title": "Establish that profile admission preceded the runtime lease",
      "trigger": "A same-version provider DLL with different bytes is placed in the disposable copy before the provider-present session starts."
    },
    {
      "acceptance_ids": [
        "C3"
      ],
      "actual": "The probe fills target from buff.Owner before the helper runs. RecordNativeSpawn reduces the helper\u2019s actual view to a non-null boolean. The verdict compares link presence with whether any object was returned. The receipt records Daze00_Cycle by name, but a call on the caster\u2019s view would carry the same recorded recipient ID and pass.",
      "blocking_rationale": "The start and removal rows identify one buff instance. They do not establish that the selected effect was dispatched to that buff\u2019s recipient, which is material to C3 lifecycle attribution.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The native helper arguments identify the tracked recipient\u2019s view and the prefab resolved from the selected link. The empty removal link yields a null prefab and no spawned object on that recipient.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/SuggestionEffectsProbe.cs",
        "line": 138
      },
      "priority": "P1",
      "requested_correction": "Compare the helper\u2019s actual view with the tracked buff owner\u2019s view and its prefab argument with the resolved effect link. Require those comparisons in the verdict and retain them in the evidence.",
      "requested_evidence": "A provider-present observation joining the actual FX recipient and prefab to the same buff\u2019s start and removal, the product cast source and target, and the first damage event. Show that a wrong non-null view or prefab fails the attribution check.",
      "title": "Verify the recipient and prefab passed to the native FX helper",
      "trigger": "SpawnFxOnUnit receives a different non-null unit view or prefab during the tracked buff call."
    },
    {
      "acceptance_ids": [
        "C2",
        "C3"
      ],
      "actual": "Adding a product to this launch selects the runner fallback at Invoke-LoaderCompatSession.ps1 line 319. When harness-result.json is missing, the fallback accepts the isolation marker. The session\u2019s required log strings cover initialization and provider activation, so the wrapper can return PASS without either final-link readback or FX observation. The submitted run does contain an observer result.",
      "blocking_rationale": "The new session is the reproduction path for C2 and C3. Its verdict can certify those observations when they are missing.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "This combined session requires a successful kmgSuggestionEffects result as well as a successful product terminal scenario and verified restoration.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/compatibility/loader-compat/sessions/tabletop-s3-suggestion-present.json",
        "line": 16
      },
      "priority": "P2",
      "requested_correction": "Make the verdict for this session require the completed, successful named FX probe. Scope the requirement to launches that request the observation.",
      "requested_evidence": "A focused verdict check accepts the complete recorded result and rejects the same successful product result with the harness result omitted.",
      "title": "Require the FX observer result when the product owns process exit",
      "trigger": "The product completes successfully after loader identity and isolation were recorded, but the harness fails to write its final result."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r01-14e1fb",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The absent control recorded two empty private links. With CowWithHat 1.4.5 and CotW 1.14.4c-2.1, the donor and private buff shared the Daze start asset and an empty removal link. The present run recorded a Daze clone, damage removal of one buff and independent expiry of the other. These observations support the decision to leave gameplay code intact.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner acceptance of the RISK-07 result for the named profile after the admission and observation findings are resolved."
    ],
    "scope_reviewed": "Final C1\u2013C4 review of the save-free Suggestion sessions on Kingmaker 2.1.7b and UMM 0.31.1, using the Sprint 3 launch product.",
    "unresolved_questions": [
      "Whether a contemporaneous pre-lease admission record exists for the reported runs."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
