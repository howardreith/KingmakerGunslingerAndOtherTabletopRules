<!-- agent-review:v1 enrollment=kmg-codex-tabletop-performance-20261229103430-76d3 key=r04-review part=1/1 sha256=c39b2f974b32b1117935203d2dad085918357c137822980d76eabd2b8192aa65 -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `debc65f1e1`

**Decision:** `changes_required` — The repair protects the five canonical scenario names, but accepted mixed-case inputs can still launch without protection. The correction also introduces two ownership problems and gives unsafe guidance for reusing the frozen build.

Continuation for Claude

Keep the working restoration paths and correct the remaining admission, lease and fixture issues. Reject noncanonical scenario names before staging or normalize them consistently through dispatch. Validate the public coordination root before acquiring any configuration lease. Ensure the offline fixture cannot leave its process substitute active in the caller. Correct the handoff so a future Nereid run cannot rely on protection absent from d11cb3c0e. Provide isolated checks of these paths and retain the existing positive and failure cases. Keep the corrections within the authorized scope and validation limits. No further game launch, historical settings import, package rebuild or laptop work is requested.

#### Findings

**R3-F1** · P1 · defect · blocks readiness — Mixed-case profile selections still bypass owner configuration protection
- Location: `scripts/compatibility/OwnerConfiguration.Common.ps1:23`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/OwnerConfiguration.Common.ps1; origin: repair_regression (The repair introduces a protection predicate whose case semantics differ from the existing public binder. This leaves an accepted route to the original R3-F1 failure.)
- Consequence: A failed request can still start the installed game with a reduced mod profile and leave changed UMM entries or display settings after Mods restoration.
- Evidence: Invoke-KingmakerCompatibilityProfile.ps1 lines 21–139, 405 and 547–628 pass the supplied spelling through. OwnerConfiguration.Common.ps1 line 23 uses -cin. RuntimeAutomation.Common.ps1 lines 6, 2223–2228 and 2957 use a case-insensitive ordered map and preserve the request spelling. Invoke-KingmakerRuntimeTest.ps1 line 429 launches the game. RuntimeTestScenarioCatalog.cs line 934 and RuntimeTestRequest.cs line 361 enforce ordinal admission inside the game. The read-only binding model reproduced the mismatch for all five names.
- Trigger: Supply a valid candidate and -ProfileId gunslinger-only -Scenario Disposable-Bodyguard-Feats, or another accepted case variant of a protected name.
- Expected: Every accepted spelling of a protected selection receives the same configuration protection and scenario-specific controls, or is rejected before staging.
- Actual: The public ValidateSet accepts mixed-case scenario names and preserves their spelling. Test-KmgOwnerConfigurationProtected uses -cin, so these accepted variants skip both backups. The runtime metadata lookup accepts the spelling and the launcher starts Steam before the native ordinal scenario allowlist can reject it.
- Why it blocks / does not: R3-F1 requires protection or refusal before staging for every newly admitted selection. Native rejection after startup cannot protect the owner's configuration.
- Requested correction: Make scenario admission consistent with protection and native dispatch. Reject noncanonical spellings before mutation or canonicalize once before all scenario-specific checks, including the disabled Bodyguard control.
- Requested evidence: Extend the isolated runner fixture with mixed-case Bodyguard and Nereid selections and a mixed batch. Show either refusal before staging and launch, or canonical dispatch with exact restoration on success and failure. Retain the existing canonical controls.

**R4-F1** · P1 · defect · blocks readiness — The offline fixture can leave Kingmaker invisible to later process checks
- Location: `scripts/compatibility/Test-OwnerConfigurationProtection.ps1:204`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1; origin: repair_regression (The new fixture reintroduces a documented process-observation leak in a shared validation session.)
- Consequence: Subsequent checks in the same PowerShell host can treat an active game as absent, undermining admission, exit and restoration guards.
- Evidence: Test-OwnerConfigurationProtection.ps1 lines 28–32 and 204 install and attempt to remove the substitute. Commit 92e53191ab660a483346d438c3be6ca57c32f44d corrected the same removal expression in Test-UmmParamsProtection.ps1 lines 483–486. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 depend on this command. The read-only function-provider check also distinguished the two path forms.
- Trigger: Invoke Test-OwnerConfigurationProtection.ps1 from a PowerShell session and subsequently run a guarded operation in that same session.
- Expected: The fixture's process substitute is confined to the fixture and the caller's original command resolution is restored on every exit.
- Actual: The fixture installs global:Get-Process and makes every literal Kingmaker lookup return nothing. Its finally block uses function:global:Get-Process, the ineffective removal path previously corrected in this repository. It has no assertion that the real command is visible again.
- Why it blocks / does not: A safety test must not disable the running-game guard for later work. This can expose the human installation to mutation while Kingmaker is active.
- Requested correction: Scope the substitute to the fixture or reliably restore the prior command in cleanup. Verify command resolution after cleanup, including when the fixture fails.
- Requested evidence: In a shared offline PowerShell host, demonstrate that the original Get-Process resolves after both normal completion and an injected fixture failure. Use a controlled process observation to show the next guard can detect a running game without launching Kingmaker.

**R4-F2** · P2 · defect · blocks readiness — Configuration protection begins before the shared coordination root is validated
- Location: `scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1:406`; acceptance: —
- Basis: `regression` — file:scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1; origin: repair_regression (Before this repair, the public profile entry validated StateRoot before taking any configuration lease. The new pre-entry helper moves privileged work ahead of that guard.); continues R3-F1
- Consequence: An invalid invocation can create durable state and a live UMM receipt without acquiring the actual shared installation lock. Configuration completion can then operate independently of the transaction that owns the real lock.
- Evidence: Invoke-KingmakerCompatibilityProfile.ps1 lines 405–413 and 725–729 surround the later admission check. OwnerConfiguration.Common.ps1 lines 49–60 and 72 accept the supplied root. RuntimeCoordination.Common.ps1 lines 50–69 create the lock and journal there. Enter-KingmakerCompatibilityProfile.ps1 lines 14–15 enforce the public root only afterward.
- Trigger: Call the public wrapper for a protected scenario with a valid candidate and a writable alternate -StateRoot, such as a per-worktree state directory.
- Expected: The public runner validates the exact coordination root before creating any lease, backup or restoration obligation for the installed game.
- Actual: The wrapper passes the caller's StateRoot to the new protection helper before Enter-KingmakerCompatibilityProfile.ps1 validates the exact public coordination root. The helper creates a lease and records live configuration under that authority. When profile admission subsequently refuses the root, the finally block can also attempt configuration completion through that alternate root.
- Why it blocks / does not: The installation and its configuration must be protected by the applicable shared transaction ownership. Acquiring an unrelated lock cannot establish that ownership.
- Requested correction: Enforce the existing public StateRoot restriction before entering owner protection. Keep the lower-level fixture facilities isolated from public installation authority.
- Requested evidence: Use the redirected fixture with a valid package, a foreign StateRoot and an occupied canonical lock. Verify refusal before any backup, journal, staging or launch, with the original lock and configuration unchanged. Retain the canonical-root success case.

**R4-F3** · P2 · defect · blocks readiness — The handoff recommends a frozen worktree that lacks the new protection
- Location: `docs/TABLETOP-PERFORMANCE-HANDOFF.md:480`; acceptance: T21
- Basis: `regression` — file:docs/TABLETOP-PERFORMANCE-HANDOFF.md; origin: repair_regression (The repair replaced the warning covering every installed run with a narrower warning that assumes the new scripts are present. The adjacent frozen-worktree instruction now contradicts that assurance.); continues R3-F1
- Consequence: Following the handoff during a later approved block can repeat the documented owner configuration loss while the operator believes the new protection is active.
- Evidence: TABLETOP-PERFORMANCE-HANDOFF.md lines 480–482 contain the combined guidance. Git identifies the runner at both d11cb3c0e and f0c9967c1 as blob 88d8c7cd19c138073541a3420cda1b4bfa2476a7. OwnerConfiguration.Common.ps1 was introduced later in 66d36ee08. The candidate checks the package commit and source fingerprint at Invoke-KingmakerCompatibilityProfile.ps1 lines 386–388.
- Trigger: A future operator follows the revised resume instructions for the deferred Nereid scenario using bt-fix-327 at d11cb3c0e.
- Expected: The resume instructions distinguish the frozen package and its original unprotected wrapper from the repaired script revision, and require a protected, source-compatible route before any future installed-profile run.
- Actual: The revised resume instructions exempt the branch's new selections from the backup warning and then recommend using bt-fix-327 from the frozen d11cb3c0e worktree for the deferred scenarios, including Nereid. That worktree contains the unprotected runner. The current wrapper's source-binding check also prevents simply substituting the older package into the current worktree.
- Why it blocks / does not: The active handoff directs future work toward a specifically identified unsafe version of the runner. The correction must preserve both installation protection and artifact identity.
- Requested correction: Correct the resume guidance to identify which worktree contains protection. Leave the deferred installed scenarios pending until a protected route compatible with the artifact binding is available. Preserve the historical results and the requirement for a separately approved block.
- Requested evidence: A documentation and source-identity check showing that the recommended future route has the stated protection and respects the package binding, or an explicit statement that the route remains pending. No launch is needed.

#### Prior finding assessments

- **R3-F1** — `fix_rejected` — The canonical paths now capture both configuration stores, attempt independent restoration and withhold the overall receipt on unresolved failures. The fixture source covers the requested ordinary and exceptional cases. However, the public binder accepts case variants that bypass the new predicate and reach startup. The original protection obligation therefore remains open.

#### Evidence assessment

- **Inspected:** The mission, repository instructions, developer report, transcript guide, gate receipt and log, prior findings ledger and all five files in the round 4 repair.; The DATA bt-fix-327 observation and restoration extracts, provider attribution, timing ledger and later configuration observation.; Profile admission, staging, deployment, launch, registry restoration, UMM backup and recovery, shared runtime leases, module generation and the offline protection fixture.
- **Executed verification:** The controller receipt for debc65f1e1f14c9f2968237df05b7df5050456ae records successful production compilation and 16 of 3,611 loader-compat tests passing in 8.2 seconds. The supplied log matches its recorded SHA-256 and the worktree was unchanged.; Read-only Windows PowerShell 5.1 checks on DATA reproduced acceptance of mixed-case spellings for all five selections, successful lookup in the ordered metadata map and failure of the new case-sensitive protection predicate. A canonical control matched.; Read-only PowerShell provider checks returned zero items for the global-qualified function path and one for the ordinary function-drive path using the existing prompt function.; Verified the mission digest, candidate HEAD, repair diff, historical runner blob identities, unchanged product source since d11cb3c0e, 27 handoff case rows and a clean git diff --check.
- **Source inspection only:** The canonical selections take registry and Params.xml intake before staging, attempt independent cleanup under the profile lease and withhold the overall profile receipt on unresolved restoration failures.; The disabled Bodyguard control uses the shared module generator. The ordinary module settings block matches the base implementation.; The supplied fixture models normal and exceptional completion, locked Params.xml, unexpected registry subkeys, failed Mods restoration and admission failures. Its execution was not part of the recorded focused gate.
- **Required gaps:** The isolated protection fixture covers canonical spellings but does not establish protection or pre-staging refusal for other spellings accepted by the public parameter binder.; The repair lacks demonstrated isolation of the process substitute after fixture completion and pre-intake refusal of a foreign coordination root.
- **Limitations:** The foreground transcript provides only the controller gate. The reported 36 PowerShell checks, six mutation trials, adjacent script checks and 142 additional domain tests have no independently inspectable execution log in the supplied inputs.; The historical native observations are sanitized extracts from DATA at d11cb3c0e. Private records and the physical installation were unavailable. No native run exercised the repaired scripts.; The reported later return of the resolution and UMM entries was not independently observed. The retained record distinguishes it from restoration performed by this work.; No builds, game workflows, installation access or writes were attempted during this review.

#### Summary

- **Delivered behavior:** The five historical DATA runs remain attributed to bt-fix-327 at d11cb3c0e. The correction adds configuration backup, restoration and verification for canonical Bodyguard, Brown-Fur and Nereid selections and restores the existing module generator contract. No product source changed in this correction. The focused gate passed. Installation safety remains incomplete.
- **Scope reviewed:** Round 4 repair against f0c9967c1, R3-F1, the five modified files and the relevant feature diff. Adjacent paths inspected include public parameter binding, runtime scenario metadata and native admission, Steam launch ordering, compatibility transaction entry and restoration, inherited and standalone leases, UMM recovery, registry readback, feature-module generation, process-substitute cleanup, frozen package binding and the DATA receipts.
- **Pending later-phase work:** none
- **Unresolved questions:** The records do not establish what returned the installed resolution to 1920 × 1080 after the earlier runs.
- **Remaining owner review:** Disposition of the disclosed 30-minute validation overrun, including the later correction checks and final controller gate.; Review of the historical installation exceptions, including the UMM log and Unity session counters, and the later reported return of the display resolution and mod entries.; Authorization of any further DATA block, deferred gameplay checks or matched timing campaign.; Human visual acceptance, draft PR disposition and any eventual merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c29e-71a7-73f2-86e7-384e086ef2bf`, duration 523.1s, response sha256 `e1a6fecbec5894d310eb12ae7aa515dd427d034cf824a96ef794127208c5f421`, request `kmg-codex-tabletop-performance-20261229103430-76d3-r04-2519c4`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "debc65f1e1f14c9f2968237df05b7df5050456ae",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The repair protects the five canonical scenario names, but accepted mixed-case inputs can still launch without protection. The correction also introduces two ownership problems and gives unsafe guidance for reusing the frozen build.\n\nContinuation for Claude\n\nKeep the working restoration paths and correct the remaining admission, lease and fixture issues. Reject noncanonical scenario names before staging or normalize them consistently through dispatch. Validate the public coordination root before acquiring any configuration lease. Ensure the offline fixture cannot leave its process substitute active in the caller. Correct the handoff so a future Nereid run cannot rely on protection absent from d11cb3c0e. Provide isolated checks of these paths and retain the existing positive and failure cases. Keep the corrections within the authorized scope and validation limits. No further game launch, historical settings import, package rebuild or laptop work is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for debc65f1e1f14c9f2968237df05b7df5050456ae records successful production compilation and 16 of 3,611 loader-compat tests passing in 8.2 seconds. The supplied log matches its recorded SHA-256 and the worktree was unchanged.",
      "Read-only Windows PowerShell 5.1 checks on DATA reproduced acceptance of mixed-case spellings for all five selections, successful lookup in the ordered metadata map and failure of the new case-sensitive protection predicate. A canonical control matched.",
      "Read-only PowerShell provider checks returned zero items for the global-qualified function path and one for the ordinary function-drive path using the existing prompt function.",
      "Verified the mission digest, candidate HEAD, repair diff, historical runner blob identities, unchanged product source since d11cb3c0e, 27 handoff case rows and a clean git diff --check."
    ],
    "inspected": [
      "The mission, repository instructions, developer report, transcript guide, gate receipt and log, prior findings ledger and all five files in the round 4 repair.",
      "The DATA bt-fix-327 observation and restoration extracts, provider attribution, timing ledger and later configuration observation.",
      "Profile admission, staging, deployment, launch, registry restoration, UMM backup and recovery, shared runtime leases, module generation and the offline protection fixture."
    ],
    "limitations": [
      "The foreground transcript provides only the controller gate. The reported 36 PowerShell checks, six mutation trials, adjacent script checks and 142 additional domain tests have no independently inspectable execution log in the supplied inputs.",
      "The historical native observations are sanitized extracts from DATA at d11cb3c0e. Private records and the physical installation were unavailable. No native run exercised the repaired scripts.",
      "The reported later return of the resolution and UMM entries was not independently observed. The retained record distinguishes it from restoration performed by this work.",
      "No builds, game workflows, installation access or writes were attempted during this review."
    ],
    "required_gaps": [
      "The isolated protection fixture covers canonical spellings but does not establish protection or pre-staging refusal for other spellings accepted by the public parameter binder.",
      "The repair lacks demonstrated isolation of the process substitute after fixture completion and pre-intake refusal of a foreign coordination root."
    ],
    "source_inspection_only": [
      "The canonical selections take registry and Params.xml intake before staging, attempt independent cleanup under the profile lease and withhold the overall profile receipt on unresolved restoration failures.",
      "The disabled Bodyguard control uses the shared module generator. The ordinary module settings block matches the base implementation.",
      "The supplied fixture models normal and exceptional completion, locked Params.xml, unexpected registry subkeys, failed Mods restoration and admission failures. Its execution was not part of the recorded focused gate."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The public ValidateSet accepts mixed-case scenario names and preserves their spelling. Test-KmgOwnerConfigurationProtected uses -cin, so these accepted variants skip both backups. The runtime metadata lookup accepts the spelling and the launcher starts Steam before the native ordinal scenario allowlist can reject it.",
      "basis": {
        "consequence": "A failed request can still start the installed game with a reduced mod profile and leave changed UMM entries or display settings after Mods restoration.",
        "evidence": "Invoke-KingmakerCompatibilityProfile.ps1 lines 21\u2013139, 405 and 547\u2013628 pass the supplied spelling through. OwnerConfiguration.Common.ps1 line 23 uses -cin. RuntimeAutomation.Common.ps1 lines 6, 2223\u20132228 and 2957 use a case-insensitive ordered map and preserve the request spelling. Invoke-KingmakerRuntimeTest.ps1 line 429 launches the game. RuntimeTestScenarioCatalog.cs line 934 and RuntimeTestRequest.cs line 361 enforce ordinal admission inside the game. The read-only binding model reproduced the mismatch for all five names.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduces a protection predicate whose case semantics differ from the existing public binder. This leaves an accepted route to the original R3-F1 failure.",
        "reference": "file:scripts/compatibility/OwnerConfiguration.Common.ps1",
        "related_to": []
      },
      "blocking_rationale": "R3-F1 requires protection or refusal before staging for every newly admitted selection. Native rejection after startup cannot protect the owner's configuration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every accepted spelling of a protected selection receives the same configuration protection and scenario-specific controls, or is rejected before staging.",
      "id": "R3-F1",
      "location": {
        "file": "scripts/compatibility/OwnerConfiguration.Common.ps1",
        "line": 23
      },
      "priority": "P1",
      "requested_correction": "Make scenario admission consistent with protection and native dispatch. Reject noncanonical spellings before mutation or canonicalize once before all scenario-specific checks, including the disabled Bodyguard control.",
      "requested_evidence": "Extend the isolated runner fixture with mixed-case Bodyguard and Nereid selections and a mixed batch. Show either refusal before staging and launch, or canonical dispatch with exact restoration on success and failure. Retain the existing canonical controls.",
      "title": "Mixed-case profile selections still bypass owner configuration protection",
      "trigger": "Supply a valid candidate and -ProfileId gunslinger-only -Scenario Disposable-Bodyguard-Feats, or another accepted case variant of a protected name."
    },
    {
      "acceptance_ids": [],
      "actual": "The fixture installs global:Get-Process and makes every literal Kingmaker lookup return nothing. Its finally block uses function:global:Get-Process, the ineffective removal path previously corrected in this repository. It has no assertion that the real command is visible again.",
      "basis": {
        "consequence": "Subsequent checks in the same PowerShell host can treat an active game as absent, undermining admission, exit and restoration guards.",
        "evidence": "Test-OwnerConfigurationProtection.ps1 lines 28\u201332 and 204 install and attempt to remove the substitute. Commit 92e53191ab660a483346d438c3be6ca57c32f44d corrected the same removal expression in Test-UmmParamsProtection.ps1 lines 483\u2013486. RuntimeHarness.Common.ps1 line 8, CompatibilityProfile.Common.ps1 line 383 and RuntimeCoordination.Common.ps1 line 162 depend on this command. The read-only function-provider check also distinguished the two path forms.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The new fixture reintroduces a documented process-observation leak in a shared validation session.",
        "reference": "file:scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "related_to": []
      },
      "blocking_rationale": "A safety test must not disable the running-game guard for later work. This can expose the human installation to mutation while Kingmaker is active.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The fixture's process substitute is confined to the fixture and the caller's original command resolution is restored on every exit.",
      "id": "R4-F1",
      "location": {
        "file": "scripts/compatibility/Test-OwnerConfigurationProtection.ps1",
        "line": 204
      },
      "priority": "P1",
      "requested_correction": "Scope the substitute to the fixture or reliably restore the prior command in cleanup. Verify command resolution after cleanup, including when the fixture fails.",
      "requested_evidence": "In a shared offline PowerShell host, demonstrate that the original Get-Process resolves after both normal completion and an injected fixture failure. Use a controlled process observation to show the next guard can detect a running game without launching Kingmaker.",
      "title": "The offline fixture can leave Kingmaker invisible to later process checks",
      "trigger": "Invoke Test-OwnerConfigurationProtection.ps1 from a PowerShell session and subsequently run a guarded operation in that same session."
    },
    {
      "acceptance_ids": [],
      "actual": "The wrapper passes the caller's StateRoot to the new protection helper before Enter-KingmakerCompatibilityProfile.ps1 validates the exact public coordination root. The helper creates a lease and records live configuration under that authority. When profile admission subsequently refuses the root, the finally block can also attempt configuration completion through that alternate root.",
      "basis": {
        "consequence": "An invalid invocation can create durable state and a live UMM receipt without acquiring the actual shared installation lock. Configuration completion can then operate independently of the transaction that owns the real lock.",
        "evidence": "Invoke-KingmakerCompatibilityProfile.ps1 lines 405\u2013413 and 725\u2013729 surround the later admission check. OwnerConfiguration.Common.ps1 lines 49\u201360 and 72 accept the supplied root. RuntimeCoordination.Common.ps1 lines 50\u201369 create the lock and journal there. Enter-KingmakerCompatibilityProfile.ps1 lines 14\u201315 enforce the public root only afterward.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "Before this repair, the public profile entry validated StateRoot before taking any configuration lease. The new pre-entry helper moves privileged work ahead of that guard.",
        "reference": "file:scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "related_to": [
          "R3-F1"
        ]
      },
      "blocking_rationale": "The installation and its configuration must be protected by the applicable shared transaction ownership. Acquiring an unrelated lock cannot establish that ownership.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The public runner validates the exact coordination root before creating any lease, backup or restoration obligation for the installed game.",
      "id": "R4-F2",
      "location": {
        "file": "scripts/compatibility/Invoke-KingmakerCompatibilityProfile.ps1",
        "line": 406
      },
      "priority": "P2",
      "requested_correction": "Enforce the existing public StateRoot restriction before entering owner protection. Keep the lower-level fixture facilities isolated from public installation authority.",
      "requested_evidence": "Use the redirected fixture with a valid package, a foreign StateRoot and an occupied canonical lock. Verify refusal before any backup, journal, staging or launch, with the original lock and configuration unchanged. Retain the canonical-root success case.",
      "title": "Configuration protection begins before the shared coordination root is validated",
      "trigger": "Call the public wrapper for a protected scenario with a valid candidate and a writable alternate -StateRoot, such as a per-worktree state directory."
    },
    {
      "acceptance_ids": [
        "T21"
      ],
      "actual": "The revised resume instructions exempt the branch's new selections from the backup warning and then recommend using bt-fix-327 from the frozen d11cb3c0e worktree for the deferred scenarios, including Nereid. That worktree contains the unprotected runner. The current wrapper's source-binding check also prevents simply substituting the older package into the current worktree.",
      "basis": {
        "consequence": "Following the handoff during a later approved block can repeat the documented owner configuration loss while the operator believes the new protection is active.",
        "evidence": "TABLETOP-PERFORMANCE-HANDOFF.md lines 480\u2013482 contain the combined guidance. Git identifies the runner at both d11cb3c0e and f0c9967c1 as blob 88d8c7cd19c138073541a3420cda1b4bfa2476a7. OwnerConfiguration.Common.ps1 was introduced later in 66d36ee08. The candidate checks the package commit and source fingerprint at Invoke-KingmakerCompatibilityProfile.ps1 lines 386\u2013388.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair replaced the warning covering every installed run with a narrower warning that assumes the new scripts are present. The adjacent frozen-worktree instruction now contradicts that assurance.",
        "reference": "file:docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "related_to": [
          "R3-F1"
        ]
      },
      "blocking_rationale": "The active handoff directs future work toward a specifically identified unsafe version of the runner. The correction must preserve both installation protection and artifact identity.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The resume instructions distinguish the frozen package and its original unprotected wrapper from the repaired script revision, and require a protected, source-compatible route before any future installed-profile run.",
      "id": "R4-F3",
      "location": {
        "file": "docs/TABLETOP-PERFORMANCE-HANDOFF.md",
        "line": 480
      },
      "priority": "P2",
      "requested_correction": "Correct the resume guidance to identify which worktree contains protection. Leave the deferred installed scenarios pending until a protected route compatible with the artifact binding is available. Preserve the historical results and the requirement for a separately approved block.",
      "requested_evidence": "A documentation and source-identity check showing that the recommended future route has the stated protection and respects the package binding, or an explicit statement that the route remains pending. No launch is needed.",
      "title": "The handoff recommends a frozen worktree that lacks the new protection",
      "trigger": "A future operator follows the revised resume instructions for the deferred Nereid scenario using bt-fix-327 at d11cb3c0e."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F1",
      "rationale": "The canonical paths now capture both configuration stores, attempt independent restoration and withhold the overall receipt on unresolved failures. The fixture source covers the requested ordinary and exceptional cases. However, the public binder accepts case variants that bypass the new predicate and reach startup. The original protection obligation therefore remains open."
    }
  ],
  "request_id": "kmg-codex-tabletop-performance-20261229103430-76d3-r04-2519c4",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The five historical DATA runs remain attributed to bt-fix-327 at d11cb3c0e. The correction adds configuration backup, restoration and verification for canonical Bodyguard, Brown-Fur and Nereid selections and restores the existing module generator contract. No product source changed in this correction. The focused gate passed. Installation safety remains incomplete.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Disposition of the disclosed 30-minute validation overrun, including the later correction checks and final controller gate.",
      "Review of the historical installation exceptions, including the UMM log and Unity session counters, and the later reported return of the display resolution and mod entries.",
      "Authorization of any further DATA block, deferred gameplay checks or matched timing campaign.",
      "Human visual acceptance, draft PR disposition and any eventual merge or release."
    ],
    "scope_reviewed": "Round 4 repair against f0c9967c1, R3-F1, the five modified files and the relevant feature diff. Adjacent paths inspected include public parameter binding, runtime scenario metadata and native admission, Steam launch ordering, compatibility transaction entry and restoration, inherited and standalone leases, UMM recovery, registry readback, feature-module generation, process-substitute cleanup, frozen package binding and the DATA receipts.",
    "unresolved_questions": [
      "The records do not establish what returned the installed resolution to 1920 \u00d7 1080 after the earlier runs."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
