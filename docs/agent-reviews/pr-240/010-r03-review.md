<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01 key=r03-review part=1/1 sha256=e6c1dcd437bab925c92c8ead81aaf5220d010a0b9e96726a0265aeb028dde493 -->
### Codex GPT-6.2 Astra — review — round 3 — candidate `e07423107c`

**Decision:** `changes_required` — The submitted native pair supports the Suggestion effect and removal claims. Two launch paths still lack required admission checks, and the reported offline safety run lacks an inspectable receipt.

Continuation for Codex

Require the declared profile whenever a session requests the RISK-07 probe, including the earlier checked-in recipe. For the two selected recipes, verify the harness manifest and DLL that establish save isolation before launch. Exercise the legacy recipe and mismatched harness manifest with offline controls, and supply the dated safety-check output. Preserve the native observations under their recorded identities. The donor comparison supports the existing gameplay behavior.

#### Findings

**R3-F1** · P1 · defect · blocks readiness — The earlier Suggestion recipe still reaches generic admission
- Location: `scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1:109`; acceptance: C1, C2, C3
- Trigger: An operator reuses the session from b132eabc0 with an otherwise admissible local candidate and omits the optional Suggestion arguments.
- Expected: A request that executes the dedicated RISK-07 probe must enter the declared profile or stop before runtime acquisition.
- Actual: Resolve-LcSuggestionIntake returns null when both compatibilityProfile and ReferenceRoot are absent. The earlier recipe has the same session name, harness steps and product request as the current one. It also omits requiredHarnessObservation. The runner can therefore acquire the lease and evaluate that RISK-07 launch through its generic verdict, skipping the pinned recipe, provider checks and mandatory FX result.
- Why it blocks / does not: A previously distributed form of this exact session can exercise Suggestion and return PASS without establishing the package/profile binding or the required observation.
- Requested correction: Recognize the dedicated Suggestion operation even when its optional profile fields are missing, and require the repository-owned recipe and reference admission before acquiring the lease. Scope the check to RISK-07.
- Requested evidence: An offline entry-point check refuses the earlier present and absent recipes before acquisition, accepts both canonical recipes with their prerequisites, and preserves the generic path for an unrelated loader session.

**R3-F2** · P1 · defect · blocks readiness — The harness that isolates saves is admitted by filename alone
- Location: `scripts/compatibility/loader-compat/LoaderCompat.Transaction.ps1:107`; acceptance: C1, C3
- Trigger: The documented harness build produces its DLL in a directory containing a stale Info.json that names a different assembly or entry point.
- Expected: The selected sessions admit the isolation-capable harness and its loader manifest before acquisition and verify that staging preserves them before starting Kingmaker.
- Actual: Assert-LcSessionInputs checks that two filenames exist. Staging copies both and records the DLL hash, but never validates the harness manifest's assembly selection or entry point. The runner starts Kingmaker with the product request independently. HarnessMain.Load is what redirects the save and area-cache paths, and the runner checks for its evidence after process exit.
- Why it blocks / does not: A mismatched manifest can start the game on its ordinary user-data paths before the verdict detects the missing harness. The submitted pair records successful isolation, but its reproduction path does not guard this input.
- Requested correction: For the Suggestion sessions, bind the supplied DLL and repository-owned harness manifest to the admitted build. Verify the manifest selects the expected assembly and entry point and that both staged files match the admission.
- Requested evidence: With the correct DLL in place, a mismatched harness Info.json must refuse before acquisition. Show that the matching pair admits and that a staging mismatch prevents launch. These controls can run offline.

**R3-F3** · P2 · evidence_gap · blocks readiness — The reported offline safety run has no inspectable receipt
- Location: `docs/TABLETOP-S3-SUGGESTION-EFFECTS.md:77`; acceptance: C1, C3
- Trigger: An independent reviewer checks the claimed safety run against the runner used for the final native pair.
- Expected: A retained execution record identifies the safety-check source, command, timing and outcome for the guards used by the native pair.
- Actual: The developer report claims 119 passes and 61 of 61 required scenarios and refers to an offline safety receipt. The supplied transcript and evidence directory provide the focused compilation/domain gate only. The curated altered-provider refusal identifies an earlier runner and does not establish execution of the new manifest, recipe and observer controls.
- Why it blocks / does not: The validation policy requires focused positive and negative checks before live use of changed safety guards. The available records establish the successful native pair but do not establish when the reported offline controls ran or what they printed.
- Requested correction: Surface the existing sanitized safety-run receipt or captured output. If that record is unavailable, identify the historical limitation and supply captured results for the corrected guards before further live use.
- Requested evidence: Provide the invocation, source commit or matching script hashes, timestamps or duration, exit status and actual check counts. Identify its timing relative to the guarded launches.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — The current present declaration requires matching view, prefab and native recipient fields on ordered start and removal rows with the same caster, target and instance. The round-one rows lack those fields. Both attributed records contain them. R3-F1 concerns a legacy declaration that skips this predicate entirely.
- **R2-F2** — `fix_verified` — The pristine and staged manifests must now match the resolved reference digest, ID, version, assembly selection and entry point. The selected DLL is hashed at both stages. The native pair records matching loaded CotW and CowWithHat cache files and DLL hashes.
- **R2-F3** — `fix_verified` — The declared recipes require strict development admission from launch commit 5adab601. The resolver receives the admitted private copy and compares its measured digest with admission. Both native records carry the same admitted and resolved ZIP digest.
- **R2-F4** — `fix_verified` — For the declared profile, parsing and receipt hashing use one byte buffer, and the canonical recipe digest covers every executable step. Both checked-in files reproduce their pins. The original changed-step and later-file-edit triggers are addressed. R3-F1 concerns dispatch before this check.
- **R2-F5** — `fix_verified` — The readback for product report 89a13301 matches the earlier FX caster and target to the 16-damage event on instance -171616256. The final pair independently matches its 15-damage event to instance -1352718080.

#### Evidence assessment

- **Inspected:** The enrolled C1–C4 mission, repository validation policy, review workflow, developer report, transcript guide and five pending findings.; The correction from 3e0ac616 to e0742310, the candidate admission and staging helpers, both session declarations, the FX observer, profile isolation and the product's Suggestion terminal scenario.; All three committed Suggestion evidence projections, the controller's focused gate receipt and log, and the earlier session declarations at b132eabc0.
- **Executed verification:** The controller receipt and matching log confirm production compilation and 2 of 2 selected tests passed at e07423107cab in 2.6 seconds. I recomputed the log SHA-256 as 036ba4100d02e6b3ab869a7d6c7badc5a55dd5bce45c02b525307f783336889b.; I verified the snapshot HEAD and merge base, checked the repair diff, and confirmed that only documentation and the curated record changed after runner commit 526bb53fc707. The harness source matches the recorded build source at 3fa7d26dfcc7.; Read-only comparisons reproduced both recipe hashes and the harness manifest hash. The 90-second absent and 534-second present records agree on the package, product DLL, CotW, loader and harness. Each recorded intake precedes its lease, and each session records restored registry and harness isolation plus matching owner-installation and save checks for all 95 saves.; I compared the donor, private buff, FX rows and product actor records. The final 15-damage event and earlier 16-damage event each match their own cast source, target and observed buff instance. I also compared the earlier and current recipe JSON and confirmed identical present-session harness steps and product requests.
- **Source inspection only:** The generic-session fallback and the harness preflight behavior were traced through the runner to process launch. No game process was started during review.; The offline safety source contains recipe, package, provider-manifest, cache-name and observer controls. The reported 119-check execution appears only in the developer report.
- **Required gaps:** R3-F1 requires pre-lease refusal when the dedicated probe is requested without its declared profile.; R3-F2 requires admission of the harness executable and loader manifest responsible for profile isolation.; R3-F3 requires an inspectable execution record for the changed safety controls.
- **Limitations:** The native assessment uses sanitized structured observations bound to their original report hashes. The private binaries and raw lab reports were outside the snapshot.; The review shell's execution policy prevented direct loading of the PowerShell predicates. The read-only comparisons checked their inputs and recorded outputs. The complete offline suite creates temporary fixtures.

#### Summary

- **Delivered behavior:** On the recorded provider-present pair, the private buff and CowWithHat donor share the Daze start asset and an empty removal link. The start spawned Daze00_Cycle(Clone) on the first cast recipient. Positive damage removed that buff, and the undamaged sibling expired at its own deadline. The absent control had two empty links. The donor comparison supports leaving gameplay as implemented.
- **Scope reviewed:** The final C1–C4 contract for the exact Sprint 3 product and the paired save-free Suggestion sessions, including the admission paths, native actor attribution, restoration evidence and round 2 corrections.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Acceptance of the scoped RISK-07 disposition and the draft PR after the blocking findings close.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22e0b-d421-72b3-af22-47073862d715`, duration 757.6s, response sha256 `a13dacf3e45b8ce29634343c044bff9c40b228fd9c007641b702d3eeca84733a`, request `kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r03-48ddbd`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e07423107cab45d4b5d618ce6f6e47f70288bae4",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The submitted native pair supports the Suggestion effect and removal claims. Two launch paths still lack required admission checks, and the reported offline safety run lacks an inspectable receipt.\n\nContinuation for Codex\n\nRequire the declared profile whenever a session requests the RISK-07 probe, including the earlier checked-in recipe. For the two selected recipes, verify the harness manifest and DLL that establish save isolation before launch. Exercise the legacy recipe and mismatched harness manifest with offline controls, and supply the dated safety-check output. Preserve the native observations under their recorded identities. The donor comparison supports the existing gameplay behavior.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt and matching log confirm production compilation and 2 of 2 selected tests passed at e07423107cab in 2.6 seconds. I recomputed the log SHA-256 as 036ba4100d02e6b3ab869a7d6c7badc5a55dd5bce45c02b525307f783336889b.",
      "I verified the snapshot HEAD and merge base, checked the repair diff, and confirmed that only documentation and the curated record changed after runner commit 526bb53fc707. The harness source matches the recorded build source at 3fa7d26dfcc7.",
      "Read-only comparisons reproduced both recipe hashes and the harness manifest hash. The 90-second absent and 534-second present records agree on the package, product DLL, CotW, loader and harness. Each recorded intake precedes its lease, and each session records restored registry and harness isolation plus matching owner-installation and save checks for all 95 saves.",
      "I compared the donor, private buff, FX rows and product actor records. The final 15-damage event and earlier 16-damage event each match their own cast source, target and observed buff instance. I also compared the earlier and current recipe JSON and confirmed identical present-session harness steps and product requests."
    ],
    "inspected": [
      "The enrolled C1\u2013C4 mission, repository validation policy, review workflow, developer report, transcript guide and five pending findings.",
      "The correction from 3e0ac616 to e0742310, the candidate admission and staging helpers, both session declarations, the FX observer, profile isolation and the product's Suggestion terminal scenario.",
      "All three committed Suggestion evidence projections, the controller's focused gate receipt and log, and the earlier session declarations at b132eabc0."
    ],
    "limitations": [
      "The native assessment uses sanitized structured observations bound to their original report hashes. The private binaries and raw lab reports were outside the snapshot.",
      "The review shell's execution policy prevented direct loading of the PowerShell predicates. The read-only comparisons checked their inputs and recorded outputs. The complete offline suite creates temporary fixtures."
    ],
    "required_gaps": [
      "R3-F1 requires pre-lease refusal when the dedicated probe is requested without its declared profile.",
      "R3-F2 requires admission of the harness executable and loader manifest responsible for profile isolation.",
      "R3-F3 requires an inspectable execution record for the changed safety controls."
    ],
    "source_inspection_only": [
      "The generic-session fallback and the harness preflight behavior were traced through the runner to process launch. No game process was started during review.",
      "The offline safety source contains recipe, package, provider-manifest, cache-name and observer controls. The reported 119-check execution appears only in the developer report."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C1",
        "C2",
        "C3"
      ],
      "actual": "Resolve-LcSuggestionIntake returns null when both compatibilityProfile and ReferenceRoot are absent. The earlier recipe has the same session name, harness steps and product request as the current one. It also omits requiredHarnessObservation. The runner can therefore acquire the lease and evaluate that RISK-07 launch through its generic verdict, skipping the pinned recipe, provider checks and mandatory FX result.",
      "blocking_rationale": "A previously distributed form of this exact session can exercise Suggestion and return PASS without establishing the package/profile binding or the required observation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A request that executes the dedicated RISK-07 probe must enter the declared profile or stop before runtime acquisition.",
      "id": "R3-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/SuggestionProfile.Intake.ps1",
        "line": 109
      },
      "priority": "P1",
      "requested_correction": "Recognize the dedicated Suggestion operation even when its optional profile fields are missing, and require the repository-owned recipe and reference admission before acquiring the lease. Scope the check to RISK-07.",
      "requested_evidence": "An offline entry-point check refuses the earlier present and absent recipes before acquisition, accepts both canonical recipes with their prerequisites, and preserves the generic path for an unrelated loader session.",
      "title": "The earlier Suggestion recipe still reaches generic admission",
      "trigger": "An operator reuses the session from b132eabc0 with an otherwise admissible local candidate and omits the optional Suggestion arguments."
    },
    {
      "acceptance_ids": [
        "C1",
        "C3"
      ],
      "actual": "Assert-LcSessionInputs checks that two filenames exist. Staging copies both and records the DLL hash, but never validates the harness manifest's assembly selection or entry point. The runner starts Kingmaker with the product request independently. HarnessMain.Load is what redirects the save and area-cache paths, and the runner checks for its evidence after process exit.",
      "blocking_rationale": "A mismatched manifest can start the game on its ordinary user-data paths before the verdict detects the missing harness. The submitted pair records successful isolation, but its reproduction path does not guard this input.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The selected sessions admit the isolation-capable harness and its loader manifest before acquisition and verify that staging preserves them before starting Kingmaker.",
      "id": "R3-F2",
      "location": {
        "file": "scripts/compatibility/loader-compat/LoaderCompat.Transaction.ps1",
        "line": 107
      },
      "priority": "P1",
      "requested_correction": "For the Suggestion sessions, bind the supplied DLL and repository-owned harness manifest to the admitted build. Verify the manifest selects the expected assembly and entry point and that both staged files match the admission.",
      "requested_evidence": "With the correct DLL in place, a mismatched harness Info.json must refuse before acquisition. Show that the matching pair admits and that a staging mismatch prevents launch. These controls can run offline.",
      "title": "The harness that isolates saves is admitted by filename alone",
      "trigger": "The documented harness build produces its DLL in a directory containing a stale Info.json that names a different assembly or entry point."
    },
    {
      "acceptance_ids": [
        "C1",
        "C3"
      ],
      "actual": "The developer report claims 119 passes and 61 of 61 required scenarios and refers to an offline safety receipt. The supplied transcript and evidence directory provide the focused compilation/domain gate only. The curated altered-provider refusal identifies an earlier runner and does not establish execution of the new manifest, recipe and observer controls.",
      "blocking_rationale": "The validation policy requires focused positive and negative checks before live use of changed safety guards. The available records establish the successful native pair but do not establish when the reported offline controls ran or what they printed.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A retained execution record identifies the safety-check source, command, timing and outcome for the guards used by the native pair.",
      "id": "R3-F3",
      "location": {
        "file": "docs/TABLETOP-S3-SUGGESTION-EFFECTS.md",
        "line": 77
      },
      "priority": "P2",
      "requested_correction": "Surface the existing sanitized safety-run receipt or captured output. If that record is unavailable, identify the historical limitation and supply captured results for the corrected guards before further live use.",
      "requested_evidence": "Provide the invocation, source commit or matching script hashes, timestamps or duration, exit status and actual check counts. Identify its timing relative to the guarded launches.",
      "title": "The reported offline safety run has no inspectable receipt",
      "trigger": "An independent reviewer checks the claimed safety run against the runner used for the final native pair."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The current present declaration requires matching view, prefab and native recipient fields on ordered start and removal rows with the same caster, target and instance. The round-one rows lack those fields. Both attributed records contain them. R3-F1 concerns a legacy declaration that skips this predicate entirely."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The pristine and staged manifests must now match the resolved reference digest, ID, version, assembly selection and entry point. The selected DLL is hashed at both stages. The native pair records matching loaded CotW and CowWithHat cache files and DLL hashes."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "The declared recipes require strict development admission from launch commit 5adab601. The resolver receives the admitted private copy and compares its measured digest with admission. Both native records carry the same admitted and resolved ZIP digest."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F4",
      "rationale": "For the declared profile, parsing and receipt hashing use one byte buffer, and the canonical recipe digest covers every executable step. Both checked-in files reproduce their pins. The original changed-step and later-file-edit triggers are addressed. R3-F1 concerns dispatch before this check."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F5",
      "rationale": "The readback for product report 89a13301 matches the earlier FX caster and target to the 16-damage event on instance -171616256. The final pair independently matches its 15-damage event to instance -1352718080."
    }
  ],
  "request_id": "kmg-codex-tabletop-followup-s3-risk07-suggestion-20261130134652-4c01-r03-48ddbd",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "On the recorded provider-present pair, the private buff and CowWithHat donor share the Daze start asset and an empty removal link. The start spawned Daze00_Cycle(Clone) on the first cast recipient. Positive damage removed that buff, and the undamaged sibling expired at its own deadline. The absent control had two empty links. The donor comparison supports leaving gameplay as implemented.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Acceptance of the scoped RISK-07 disposition and the draft PR after the blocking findings close."
    ],
    "scope_reviewed": "The final C1\u2013C4 contract for the exact Sprint 3 product and the paired save-free Suggestion sessions, including the admission paths, native actor attribution, restoration evidence and round 2 corrections.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
