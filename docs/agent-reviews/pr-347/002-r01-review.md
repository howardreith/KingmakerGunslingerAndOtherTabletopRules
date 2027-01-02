<!-- agent-review:v1 enrollment=kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0 key=r01-review part=1/1 sha256=fa349127ec36d2b1a573879b493c8831aba3631636171eaa9e6895ea340813e3 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `5b50da75ae`

**Decision:** `changes_required` — The candidate demonstrates a real targeting failure and a successful repair in the surveyed hall. The required native creation route and complete restoration evidence remain missing. The ground resolver also has uncovered failure paths and changes Black Tentacles gameplay outside S10-D.

Continuation for Claude

Complete the native Oread creation and lifecycle proof, preserve the demonstrated Aasimar controls, and address the ground-resolution and probe-cleanup defects in the findings. Keep Black Tentacles eligibility unchanged within this mission. Correct the survey comparison using the actual observations. Establish what restoration evidence exists for the guarded laptop runs before selecting further native work. Use only a route that protects every required part of the installation and user state. Retain earlier failures and report any irrecoverable evidence gap explicitly. Run the focused gate on the resulting committed candidate and repeat affected native checks after product, observer or fixture changes. Keep the draft at owner review without merging, releasing or changing versions.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The initial Oread is obtained by respec, leaving native creation unverified
- Location: `tools/LoaderCompatHarness/OreadTreacherousProbe.cs:186`; acceptance: S10-D
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial submission supplies respec evidence for the required creation step.)
- Consequence: A failure to offer or commit Treacherous Earth when creating a new Oread could remain undetected while this session reports success.
- Evidence: OreadTreacherousProbe.cs lines 178–190, DualPistolRespecProbe.cs lines 237–263 and evidence lines 1867–1994. ElementalCharacterCreationBaselineScenario.cs lines 449–484 distinguishes initial CharGen from native respec. The release notes identify creation and respec as separate qualification gaps.
- Trigger: A player creates a new Oread with Treacherous Earth through the character creator.
- Expected: Create an Oread through the native player character-creation path, select Treacherous Earth from its offered replacement choices, then perform the save, restart and retraining checks on that character.
- Actual: The setup loads an existing fighter, retrains that character into an Aasimar and then retrains it into an Oread. RespecInto requires CharBuildMode.Respec, unsubscribes the character-build screen and commits through FcbRespecHandler. Both initial builds and both later retrainings are recorded as Respec.
- Why it blocks / does not: Creation in the native player flow is an explicit S10-D verification requirement. The later successful retrainings cannot establish that the initial creator works.
- Requested correction: Add a bounded native creator case using the existing player creation infrastructure and carry its committed Oread through the required lifecycle. Keep the real Aasimar comparison. Until that route is observed, separate the verified respec behavior from the outstanding creation claim.
- Requested evidence: Record the native creation mode, offered and selected race and replacement choices, successful commit, resulting actor identity, replacement facts and resource counts, followed by the same actor's use, cold load, retrain-out, retrain-back and rest observations.

**R1-F2** · P1 · evidence_gap · blocks readiness — Guarded laptop runs lack the required restoration evidence
- Location: `evidence/known-issues/s10-d-treacherous-earth.json:6051`; acceptance: S10-D
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The initial evidence explicitly identifies missing protected-state observations.)
- Consequence: The review cannot establish that protected user state survived these launches, including the failed launches. A later successful game-copy session cannot establish the earlier intake or restoration.
- Evidence: The restoration records at evidence lines 3731–3747, 4186–4202, 4647–4663, 5108–5124, 5569–5585 and 6036–6052 all contain the omissions. The handoff confirms them at lines 83–84. The repository's OwnerConfiguration.Common.ps1 also explains why a Mods transaction alone does not cover game settings.
- Trigger: A guarded laptop launch changes game settings or save state independently of the staged mod folder, including during a failing scenario.
- Expected: Each relevant native transaction protects and verifies the current installation, Mods, saves, settings, resolution, registry state and Params.xml, or supplies evidence of isolation that accounts for those protections.
- Actual: Every guarded laptop record explicitly says that unchanged saves were not recorded and registry and resolution were not recorded by the runner. The mod-folder hashes and loader restoration are present. The developer report nevertheless gives an overall restored_confirmed result and the handoff marks S10-D FIXED.
- Why it blocks / does not: Execution contract 5 requires intake snapshots and exact restoration even after failures. The FIXED disposition expressly requires verified restoration. No actual damage is inferred from the missing records.
- Requested correction: Look for contemporaneous transaction receipts covering the omitted state. If they do not exist, retain the historical limitation and correct the overall restoration and disposition claims. Establish a fully protected authorized route for any replacement or subsequent native evidence. Do not infer historical restoration from a new snapshot or reuse a runner that cannot provide the required protection.
- Requested evidence: Supply run-correlated intake and final comparisons or equivalent verified isolation records for the missing protected state, including failed transactions. Identify the machine, runner and artifact. Explicitly identify any historical observation that cannot be recovered.

**R1-F3** · P1 · defect · blocks readiness — Hovering creatures can pass targeting and fail terrain membership on the same floor
- Location: `src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:62`; acceptance: S10-D
- Basis: `requirement` — mission,exit:1; origin: first_review (The new floor projection handles the aimed point differently from the caster and terrain occupants.)
- Consequence: The game can accept a cast at a hovering creature's place and spend the daily use while excluding that creature from the resulting difficult terrain. A hovering caster can also lose all eligible targets on the same valid floor.
- Evidence: ElementalTreacherousGroundRuntime.cs lines 45–63 and 112–115, and ElementalTreacherousMechanics.cs lines 115–126. The recorded character was 0.452 m above its floor at evidence line 2032. The guarded fixture separately accepts navigation 0.6 m below the floor at line 6098. Together these produce a raw separation of 1.052 m, exceeding the 1 m limit although each individual offset is supported.
- Trigger: A creature hovers 0.452 m above a physical floor whose walkable triangles are 0.6 m below it.
- Expected: A grounded creature within the supported hover allowance should resolve to the same physical walkable surface for targeting, casting and area membership, while preserving the existing immunity and disconnected-floor rules.
- Actual: TryTarget resolves the aimed point to its physical floor before checking the navigation offset. It checks the caster at its raw position, and SamePatchGround also checks an occupant at its raw position. The permitted hover distance therefore consumes part of the separate navigation tolerance for those two paths.
- Why it blocks / does not: This affects the actual terrain effect and the targeting failure being repaired. The two positive controls currently exercise the offsets separately.
- Requested correction: Resolve Treacherous Earth caster and occupant ground consistently with the physical floor used for the target. Preserve touch distance, line of effect, actual floor separation and native immunity behavior. Align the probe's Refusals calculation with the production ordering as well.
- Requested evidence: Combine a lowered walkable plane with a hovering caster and a hovering non-immune subject in the guarded fixture. Show eligibility, patch position and actual difficult terrain on the intended floor, plus rejection or removal on a disconnected floor and preservation of flight immunity.

**R1-F4** · P2 · defect · blocks readiness — A nearer lateral triangle can hide the walkable surface directly overhead
- Location: `src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs:107`; acceptance: S10-D
- Basis: `requirement` — mission,exit:1; origin: first_review (The new retry algorithm does not implement the stated vertical walkable-surface rule for nearby competing triangles.)
- Consequence: Valid, connected floor points can still be refused near a platform edge or a triangle seam. A caster in such a strip can again lose every target.
- Evidence: The early break is at ElementalTreacherousGroundRuntime.cs line 107. The existing GroundQuad fixture has a platform ending at x=2 and a disconnected landing beginning at x=2.5. With only the landing's navigation raised 0.6 m, the physical landing point (2.55, 2, 1.25) is 0.55 m from the adjacent platform at the same height. That platform wins QueryClosest, fails ContainsPoint and immediately ends the search despite the landing's valid containing triangle 0.6 m overhead.
- Trigger: A valid point lies near another walkable platform whose nearest edge is closer in three dimensions than the point's own displaced navigation surface.
- Expected: Find eligible walkable triangles whose horizontal footprint contains the point, evaluate their actual vertical separation, and retain the existing connected-surface checks.
- Actual: TryGround asks for the nearest triangle in three dimensions. When that triangle is beside the point and its contact is already at the query height, the loop breaks without examining a triangle directly above or below the point. Repeating a nearest query at the returned height cannot reliably find the containing triangle.
- Why it blocks / does not: The repair promises to recognize real walkable floors with displaced navigation while rejecting points beside them. The current search can confuse those two cases on the same supported graph.
- Requested correction: Make the containing-surface lookup independent of an unrelated lateral nearest hit. Keep the distance cap and fail closed for gaps, unsupported geometry and nonwalkable surfaces.
- Requested evidence: Exercise the offset landing with the caster on that landing, a valid point near its edge, an actual gap point and a point across the disconnected gap. Include an offset sloped surface near a triangle seam.

**R1-F5** · P2 · defect · blocks readiness — The Oread repair changes Black Tentacles reach and visual placement
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesGround.cs:20`; acceptance: S10-D
- Basis: `regression` — file:src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs; origin: first_review (The changed shared ground resolver alters an existing caller outside the assigned Oread case.)
- Consequence: An unrelated spell can now reach, attack and slow creatures, and plant visual limbs, in places excluded by the released behavior.
- Evidence: BlackTentaclesGround.cs lines 17–20 calls SamePatchGround. BlackTentaclesRuntime.cs lines 219–228 gates gameplay on it, and BlackTentaclesView.cs lines 110–119 gates rendering. For a clear ramp with 1.7 m of elevation change over 3.4 m and navigation displaced 0.6 m vertically, the former 0.1 m contact test fails while the new containing-triangle test can succeed. The handoff discloses this at lines 92–93.
- Trigger: A Black Tentacles field and a creature within its horizontal radius differ in elevation by more than 1.5 m on displaced navigation.
- Expected: The Treacherous Earth repair preserves the released Black Tentacles surface eligibility behavior.
- Actual: The widened TryGround policy also changes BlackTentaclesGround.SameStorey for height differences over 1.5 m. Both the spell's Reaches method and its view construction consume that result. The handoff acknowledges the changed answer, but the supplied checks do not exercise this Black Tentacles boundary.
- Why it blocks / does not: The mission limits this branch to S10-D and requires testing actual affected neighbors. An unqualified expansion of another spell's gameplay is outside that repair.
- Requested correction: Separate the Treacherous Earth ground policy from the existing Black Tentacles eligibility policy so the latter retains its released behavior. Keep unrelated spell changes and performance work outside this mission.
- Requested evidence: Show a focused comparison of the shared caller's same-storey boundary before and after isolation, including a connected slope and a separate floor, alongside the corrected Treacherous Earth controls.

**R1-F6** · P2 · evidence_gap · blocks readiness — The handoff conflates mixed aim samples with a matched floor survey
- Location: `docs/KNOWN-ISSUE-S10-D-HANDOFF.md:40`; acceptance: S10-D
- Basis: `protected_guarantee` — guarantee:untruthful_evidence; origin: first_review (The initial handoff makes a matched-sample claim contradicted by the recorded sampling categories and probe history.)
- Consequence: The headline comparison overstates the coverage of the floor survey, and the ten misses can be mistaken for rejected floor samples. The changed sampling method obscures which inputs actually match across runs.
- Evidence: OreadTreacherousProbe.cs lines 148–169 maps body hits to unit positions before counting every hit as floor. Summing the seven evidence touched groups gives 144/144 caster hits, 39/49 other-creature hits and 311/311 non-unit hits. The probe history between 091196b71 and 814d3d0dd changes both body-hit handling and caster placement. Production lines 53–55 measure to floor.
- Trigger: A reader uses the reported 0/504 versus 494/504 comparison to assess the repaired floor-targeting coverage.
- Expected: Separate scenery hits, repeated creature-position queries and actual successful casts. Describe differences between the baseline and candidate observers and limit before/after comparisons to supported common observations.
- Actual: The handoff describes the before and after measurements as the same 504 floor points. The repaired survey actually contains 311 non-unit hits, 144 hits mapped to the caster's position and 49 mapped to other creatures' positions. All 311 non-unit hits passed. The earlier probe used collider hit points and different placement logic. The handoff also attributes reach and line of effect to the aimed point although production uses the resolved floor.
- Why it blocks / does not: The matched native comparison is the principal evidence for the FIXED disposition. Its input differences and actual sample populations must be reported accurately.
- Requested correction: Correct the survey table and narrative, including the distance and line-of-effect endpoint. Use the existing counts where sufficient and identify the comparable baseline observations. Distinguish the hall's recorded Standard action type from the action-channel debit measured by the separate guarded combat fixture.
- Requested evidence: Provide reconciled totals for each hit category and explain the baseline observer differences. If claiming an exact matched floor-point comparison, supply measurements with matching point selection and observer semantics.

**R1-F7** · P2 · defect · blocks readiness — Interrupted setup can leave units silenced and still proceed to save
- Location: `tools/LoaderCompatHarness/OreadTreacherousProbe.cs:197`; acceptance: S10-D
- Basis: `protected_guarantee` — guarantee:untruthful_evidence,guarantee:unsafe_restoration; origin: first_review (The newly introduced setup path does not register cleanup for the game state it temporarily suppresses.)
- Consequence: The harness can report restored isolation and save an altered disposable fixture after an interrupted probe, contaminating the following cold-load observations.
- Evidence: OreadTreacherousProbe.cs lines 197–198, 238–240 and 295–299. DeedLifecycleProbes.cs lines 644–669 disposes the iterator and releases registered resources. ProbeLifecycle.cs lines 64–69 cannot run an absent finally block. The session enables continueOnFailure at line 40 immediately before saveGame. FirearmIdentityProbe.cs lines 118–123 demonstrates the existing ownership mechanism.
- Trigger: An exception or step timeout occurs during the survey or ability command after SilenceOthers has completed.
- Expected: Interrupted or failed setup releases every temporary brain-state change, accurately reports cleanup failure and prevents a contaminated fixture from being used for persistence evidence.
- Actual: The setup silences the surrounding units and disables the main character's brain, then restores them only on the normal path or the explicit no-target exit. An exception or outer timeout after silencing bypasses both restores. The release handler has no registered ownership of this list, and the session permits continuation to saveGame after a failed setup.
- Why it blocks / does not: Failure-path isolation is part of the repository's guarded evidence contract. The issue concerns the disposable test state and accuracy of its cleanup verdict. There is no evidence of a modified human save.
- Requested correction: Register cleanup before suppressing the units, preserving the main character's original brain state. Ensure disposal and exceptions release it through the harness's tracked cleanup mechanism. Prevent saving when the setup or restoration did not establish the required fixture state.
- Requested evidence: Exercise interruption after silencing and before normal restoration. Show the original brain states restored and cleanup failures propagated, with no subsequent save from an invalid setup. Retain the successful two-launch control.

**R1-F8** · P3 · optional_polish · non-blocking — Strengthen the lifecycle verdict against misleading future passes
- Location: `tools/LoaderCompatHarness/OreadTreacherousProbe.cs:323`; acceptance: S10-D
- Basis: `follow_up` — Lifecycle regression assertions; origin: first_review (The recorded values support the present observations, while the automatic verdict could be more discriminating.)
- Consequence: A future regression could leave the session green despite violating a lifecycle or race prerequisite expectation currently verified by inspecting the recorded values.
- Evidence: OreadTreacherousProbe.cs lines 72–89, 192–195 and 320–327. The current evidence at lines 3533–3559 and 3632–3684 independently shows the intended resource and removal results.
- Trigger: A future change refunds the spent use during retraining or removes one of the race prerequisite components.
- Expected: The session verdict checks the exact observed pool transitions, removed areas and expected prerequisite rows.
- Actual: The recorded lifecycle values are correct in this run, but the verdict accepts a refilled or absent Treacherous Earth pool after retraining back. It also records Stone Fist uses and removed patch lists without checking their expected values. The race prerequisite loops succeed if the expected prerequisite rows disappear.
- Why it blocks / does not: The current structured observations establish these particular outcomes independently of the permissive assertions.
- Requested correction: Consider asserting zero spent uses after retraining back, absence of the replaced resource, the restored Stone Fist use, empty retired-area lists and the presence of both named race prerequisites.
- Requested evidence: A focused negative control should fail the verdict for an unintended refill or absent prerequisite while the normal recorded lifecycle continues to pass.

#### Evidence assessment

- **Inspected:** The complete 13-file feature diff, enrolled mission, developer report, prior ledger, controller receipt, gate log and committed evidence.; AGENTS.md, validation policy, agent-review workflow, applicable native testing procedures, released Treacherous Earth behavior and elemental race completion record.; Ground targeting and activation, area reconciliation, feature and resource ownership, respec handling, native creator fixtures, Black Tentacles reach and rendering, and loader-compat session isolation and cleanup.
- **Executed verification:** Verified the detached HEAD, mission SHA-256, feature history and changed files. The native producer 814d3d0ddba3da2b53716c656081d51cc683eaa0 differs from the candidate only by the handoff and evidence files. The recorded harness source tree matches both commits.; Verified the controller's focused receipt and log SHA-256 for 5b50da75aef1f774fa394769ba959ee09129496b. Production compiled and the filter '.' selected 3,627 tests. There were 3,626 PASS entries, one not applicable and zero failures in 173.6 seconds.; Recounted the committed native observations. The DATA baseline recorded zero accepted samples across seven surveys. OLD LAPTOP run 53184268806 recorded 494 accepted samples, a successful ability command, one spent use, difficult terrain inside the patch, the same saved patch ID and position after restart, Stone Fist after retraining out, and one spent Treacherous Earth grant after retraining back.; Checked the six guarded OLD LAPTOP assertion sets and restoration summaries. The released control had 65 passes and three failures. Run 53175286337 had 71 passes, including native action costs, movement speed, overlap, immunity, obstruction, stacked-floor and cleanup controls.
- **Source inspection only:** The combined hover and navigation-offset failure, the lateral triangle selection failure, and the changed Black Tentacles eligibility follow from the candidate's control flow and geometry. They were not reproduced in a game by the reviewer.; The probe interruption and misleading future PASS paths were identified by tracing iterator disposal, resource ownership, continuation and assertion logic.
- **Required gaps:** A native new-character Oread creation and the requested lifecycle starting from that creation.; Run-bound protection and exact restoration evidence for the saves, registry and resolution omitted from the guarded laptop records.; Combined hover and navigation-offset behavior, lateral nearest-triangle behavior, and preservation of the existing Black Tentacles boundary.; Accurate attribution of the survey observations and reliable cleanup when the setup probe fails.
- **Limitations:** This review was read-only. No builds, native launches, installation operations or network requests were performed by the reviewer.; The foreground developer transcript was withheld. Native claims were assessed from the committed structured extracts and source. The original private native logs, assemblies and complete survey rows were unavailable.; The authored-hall baseline used DATA with UMM 0.31.1 and an earlier probe. The repaired session used OLD LAPTOP with UMM 0.32.4. The guarded extracts report the game version as UNKNOWN.; The ownership inventory is recorded in the handoff. Live PR heads and the external laptop runner configuration could not be independently inspected.; No reviewer-created worktrees remain. The controller-owned snapshot was left untouched.

#### Summary

- **Delivered behavior:** The revised ability resolves a physical floor and checks nearby walkable triangles. The recorded OLD LAPTOP hall session demonstrates a successful cast, terrain application, spent-use persistence, replacement and reselection through native respec, and distinct race-blueprint prerequisites with shared Aasimar visuals. The guarded fixture also demonstrates native action costs and movement penalties. These results support the repair in the observed cases while leaving the identified gaps open.
- **Scope reviewed:** Reviewed the complete S10-D diff and evidence against the enrolled mission. Adjacent paths included elemental creator routing, native respec resource preservation, heritage provider reconciliation, ability commitment, owned-area membership and cleanup, Black Tentacles reach and view placement, loader-compat save/restart handling, probe disposal and runtime restoration protections.
- **Pending later-phase work:** none
- **Unresolved questions:** Do contemporaneous OLD LAPTOP transaction records exist for the protected state omitted from the six guarded scenario extracts?
- **Remaining owner review:** Howie retains merge and release authority.; If contemporaneous protection records cannot be recovered, Howie should receive the precise historical limitation and current safety status.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d2cf-376c-7b83-af7d-6be19dbe4405`, duration 598.5s, response sha256 `8075ba55492f2b99fc509e99fa37dac2fd504ae7534972e925784724a074113c`, request `kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0-r01-1f9b20`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "5b50da75aef1f774fa394769ba959ee09129496b",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate demonstrates a real targeting failure and a successful repair in the surveyed hall. The required native creation route and complete restoration evidence remain missing. The ground resolver also has uncovered failure paths and changes Black Tentacles gameplay outside S10-D.\n\nContinuation for Claude\n\nComplete the native Oread creation and lifecycle proof, preserve the demonstrated Aasimar controls, and address the ground-resolution and probe-cleanup defects in the findings. Keep Black Tentacles eligibility unchanged within this mission. Correct the survey comparison using the actual observations. Establish what restoration evidence exists for the guarded laptop runs before selecting further native work. Use only a route that protects every required part of the installation and user state. Retain earlier failures and report any irrecoverable evidence gap explicitly. Run the focused gate on the resulting committed candidate and repeat affected native checks after product, observer or fixture changes. Keep the draft at owner review without merging, releasing or changing versions.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD, mission SHA-256, feature history and changed files. The native producer 814d3d0ddba3da2b53716c656081d51cc683eaa0 differs from the candidate only by the handoff and evidence files. The recorded harness source tree matches both commits.",
      "Verified the controller's focused receipt and log SHA-256 for 5b50da75aef1f774fa394769ba959ee09129496b. Production compiled and the filter '.' selected 3,627 tests. There were 3,626 PASS entries, one not applicable and zero failures in 173.6 seconds.",
      "Recounted the committed native observations. The DATA baseline recorded zero accepted samples across seven surveys. OLD LAPTOP run 53184268806 recorded 494 accepted samples, a successful ability command, one spent use, difficult terrain inside the patch, the same saved patch ID and position after restart, Stone Fist after retraining out, and one spent Treacherous Earth grant after retraining back.",
      "Checked the six guarded OLD LAPTOP assertion sets and restoration summaries. The released control had 65 passes and three failures. Run 53175286337 had 71 passes, including native action costs, movement speed, overlap, immunity, obstruction, stacked-floor and cleanup controls."
    ],
    "inspected": [
      "The complete 13-file feature diff, enrolled mission, developer report, prior ledger, controller receipt, gate log and committed evidence.",
      "AGENTS.md, validation policy, agent-review workflow, applicable native testing procedures, released Treacherous Earth behavior and elemental race completion record.",
      "Ground targeting and activation, area reconciliation, feature and resource ownership, respec handling, native creator fixtures, Black Tentacles reach and rendering, and loader-compat session isolation and cleanup."
    ],
    "limitations": [
      "This review was read-only. No builds, native launches, installation operations or network requests were performed by the reviewer.",
      "The foreground developer transcript was withheld. Native claims were assessed from the committed structured extracts and source. The original private native logs, assemblies and complete survey rows were unavailable.",
      "The authored-hall baseline used DATA with UMM 0.31.1 and an earlier probe. The repaired session used OLD LAPTOP with UMM 0.32.4. The guarded extracts report the game version as UNKNOWN.",
      "The ownership inventory is recorded in the handoff. Live PR heads and the external laptop runner configuration could not be independently inspected.",
      "No reviewer-created worktrees remain. The controller-owned snapshot was left untouched."
    ],
    "required_gaps": [
      "A native new-character Oread creation and the requested lifecycle starting from that creation.",
      "Run-bound protection and exact restoration evidence for the saves, registry and resolution omitted from the guarded laptop records.",
      "Combined hover and navigation-offset behavior, lateral nearest-triangle behavior, and preservation of the existing Black Tentacles boundary.",
      "Accurate attribution of the survey observations and reliable cleanup when the setup probe fails."
    ],
    "source_inspection_only": [
      "The combined hover and navigation-offset failure, the lateral triangle selection failure, and the changed Black Tentacles eligibility follow from the candidate's control flow and geometry. They were not reproduced in a game by the reviewer.",
      "The probe interruption and misleading future PASS paths were identified by tracing iterator disposal, resource ownership, continuation and assertion logic."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "The setup loads an existing fighter, retrains that character into an Aasimar and then retrains it into an Oread. RespecInto requires CharBuildMode.Respec, unsubscribes the character-build screen and commits through FcbRespecHandler. Both initial builds and both later retrainings are recorded as Respec.",
      "basis": {
        "consequence": "A failure to offer or commit Treacherous Earth when creating a new Oread could remain undetected while this session reports success.",
        "evidence": "OreadTreacherousProbe.cs lines 178\u2013190, DualPistolRespecProbe.cs lines 237\u2013263 and evidence lines 1867\u20131994. ElementalCharacterCreationBaselineScenario.cs lines 449\u2013484 distinguishes initial CharGen from native respec. The release notes identify creation and respec as separate qualification gaps.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial submission supplies respec evidence for the required creation step.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Creation in the native player flow is an explicit S10-D verification requirement. The later successful retrainings cannot establish that the initial creator works.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Create an Oread through the native player character-creation path, select Treacherous Earth from its offered replacement choices, then perform the save, restart and retraining checks on that character.",
      "id": "R1-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/OreadTreacherousProbe.cs",
        "line": 186
      },
      "priority": "P1",
      "requested_correction": "Add a bounded native creator case using the existing player creation infrastructure and carry its committed Oread through the required lifecycle. Keep the real Aasimar comparison. Until that route is observed, separate the verified respec behavior from the outstanding creation claim.",
      "requested_evidence": "Record the native creation mode, offered and selected race and replacement choices, successful commit, resulting actor identity, replacement facts and resource counts, followed by the same actor's use, cold load, retrain-out, retrain-back and rest observations.",
      "title": "The initial Oread is obtained by respec, leaving native creation unverified",
      "trigger": "A player creates a new Oread with Treacherous Earth through the character creator."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "Every guarded laptop record explicitly says that unchanged saves were not recorded and registry and resolution were not recorded by the runner. The mod-folder hashes and loader restoration are present. The developer report nevertheless gives an overall restored_confirmed result and the handoff marks S10-D FIXED.",
      "basis": {
        "consequence": "The review cannot establish that protected user state survived these launches, including the failed launches. A later successful game-copy session cannot establish the earlier intake or restoration.",
        "evidence": "The restoration records at evidence lines 3731\u20133747, 4186\u20134202, 4647\u20134663, 5108\u20135124, 5569\u20135585 and 6036\u20136052 all contain the omissions. The handoff confirms them at lines 83\u201384. The repository's OwnerConfiguration.Common.ps1 also explains why a Mods transaction alone does not cover game settings.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial evidence explicitly identifies missing protected-state observations.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Execution contract 5 requires intake snapshots and exact restoration even after failures. The FIXED disposition expressly requires verified restoration. No actual damage is inferred from the missing records.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each relevant native transaction protects and verifies the current installation, Mods, saves, settings, resolution, registry state and Params.xml, or supplies evidence of isolation that accounts for those protections.",
      "id": "R1-F2",
      "location": {
        "file": "evidence/known-issues/s10-d-treacherous-earth.json",
        "line": 6051
      },
      "priority": "P1",
      "requested_correction": "Look for contemporaneous transaction receipts covering the omitted state. If they do not exist, retain the historical limitation and correct the overall restoration and disposition claims. Establish a fully protected authorized route for any replacement or subsequent native evidence. Do not infer historical restoration from a new snapshot or reuse a runner that cannot provide the required protection.",
      "requested_evidence": "Supply run-correlated intake and final comparisons or equivalent verified isolation records for the missing protected state, including failed transactions. Identify the machine, runner and artifact. Explicitly identify any historical observation that cannot be recovered.",
      "title": "Guarded laptop runs lack the required restoration evidence",
      "trigger": "A guarded laptop launch changes game settings or save state independently of the staged mod folder, including during a failing scenario."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "TryTarget resolves the aimed point to its physical floor before checking the navigation offset. It checks the caster at its raw position, and SamePatchGround also checks an occupant at its raw position. The permitted hover distance therefore consumes part of the separate navigation tolerance for those two paths.",
      "basis": {
        "consequence": "The game can accept a cast at a hovering creature's place and spend the daily use while excluding that creature from the resulting difficult terrain. A hovering caster can also lose all eligible targets on the same valid floor.",
        "evidence": "ElementalTreacherousGroundRuntime.cs lines 45\u201363 and 112\u2013115, and ElementalTreacherousMechanics.cs lines 115\u2013126. The recorded character was 0.452 m above its floor at evidence line 2032. The guarded fixture separately accepts navigation 0.6 m below the floor at line 6098. Together these produce a raw separation of 1.052 m, exceeding the 1 m limit although each individual offset is supported.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new floor projection handles the aimed point differently from the caster and terrain occupants.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "This affects the actual terrain effect and the targeting failure being repaired. The two positive controls currently exercise the offsets separately.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A grounded creature within the supported hover allowance should resolve to the same physical walkable surface for targeting, casting and area membership, while preserving the existing immunity and disconnected-floor rules.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs",
        "line": 62
      },
      "priority": "P1",
      "requested_correction": "Resolve Treacherous Earth caster and occupant ground consistently with the physical floor used for the target. Preserve touch distance, line of effect, actual floor separation and native immunity behavior. Align the probe's Refusals calculation with the production ordering as well.",
      "requested_evidence": "Combine a lowered walkable plane with a hovering caster and a hovering non-immune subject in the guarded fixture. Show eligibility, patch position and actual difficult terrain on the intended floor, plus rejection or removal on a disconnected floor and preservation of flight immunity.",
      "title": "Hovering creatures can pass targeting and fail terrain membership on the same floor",
      "trigger": "A creature hovers 0.452 m above a physical floor whose walkable triangles are 0.6 m below it."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "TryGround asks for the nearest triangle in three dimensions. When that triangle is beside the point and its contact is already at the query height, the loop breaks without examining a triangle directly above or below the point. Repeating a nearest query at the returned height cannot reliably find the containing triangle.",
      "basis": {
        "consequence": "Valid, connected floor points can still be refused near a platform edge or a triangle seam. A caster in such a strip can again lose every target.",
        "evidence": "The early break is at ElementalTreacherousGroundRuntime.cs line 107. The existing GroundQuad fixture has a platform ending at x=2 and a disconnected landing beginning at x=2.5. With only the landing's navigation raised 0.6 m, the physical landing point (2.55, 2, 1.25) is 0.55 m from the adjacent platform at the same height. That platform wins QueryClosest, fails ContainsPoint and immediately ends the search despite the landing's valid containing triangle 0.6 m overhead.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new retry algorithm does not implement the stated vertical walkable-surface rule for nearby competing triangles.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The repair promises to recognize real walkable floors with displaced navigation while rejecting points beside them. The current search can confuse those two cases on the same supported graph.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Find eligible walkable triangles whose horizontal footprint contains the point, evaluate their actual vertical separation, and retain the existing connected-surface checks.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs",
        "line": 107
      },
      "priority": "P2",
      "requested_correction": "Make the containing-surface lookup independent of an unrelated lateral nearest hit. Keep the distance cap and fail closed for gaps, unsupported geometry and nonwalkable surfaces.",
      "requested_evidence": "Exercise the offset landing with the caster on that landing, a valid point near its edge, an actual gap point and a point across the disconnected gap. Include an offset sloped surface near a triangle seam.",
      "title": "A nearer lateral triangle can hide the walkable surface directly overhead",
      "trigger": "A valid point lies near another walkable platform whose nearest edge is closer in three dimensions than the point's own displaced navigation surface."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "The widened TryGround policy also changes BlackTentaclesGround.SameStorey for height differences over 1.5 m. Both the spell's Reaches method and its view construction consume that result. The handoff acknowledges the changed answer, but the supplied checks do not exercise this Black Tentacles boundary.",
      "basis": {
        "consequence": "An unrelated spell can now reach, attack and slow creatures, and plant visual limbs, in places excluded by the released behavior.",
        "evidence": "BlackTentaclesGround.cs lines 17\u201320 calls SamePatchGround. BlackTentaclesRuntime.cs lines 219\u2013228 gates gameplay on it, and BlackTentaclesView.cs lines 110\u2013119 gates rendering. For a clear ramp with 1.7 m of elevation change over 3.4 m and navigation displaced 0.6 m vertically, the former 0.1 m contact test fails while the new containing-triangle test can succeed. The handoff discloses this at lines 92\u201393.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The changed shared ground resolver alters an existing caller outside the assigned Oread case.",
        "reference": "file:src/KingmakerGunslinger/ElementalRaces/ElementalTreacherousGroundRuntime.cs",
        "related_to": []
      },
      "blocking_rationale": "The mission limits this branch to S10-D and requires testing actual affected neighbors. An unqualified expansion of another spell's gameplay is outside that repair.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The Treacherous Earth repair preserves the released Black Tentacles surface eligibility behavior.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesGround.cs",
        "line": 20
      },
      "priority": "P2",
      "requested_correction": "Separate the Treacherous Earth ground policy from the existing Black Tentacles eligibility policy so the latter retains its released behavior. Keep unrelated spell changes and performance work outside this mission.",
      "requested_evidence": "Show a focused comparison of the shared caller's same-storey boundary before and after isolation, including a connected slope and a separate floor, alongside the corrected Treacherous Earth controls.",
      "title": "The Oread repair changes Black Tentacles reach and visual placement",
      "trigger": "A Black Tentacles field and a creature within its horizontal radius differ in elevation by more than 1.5 m on displaced navigation."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "The handoff describes the before and after measurements as the same 504 floor points. The repaired survey actually contains 311 non-unit hits, 144 hits mapped to the caster's position and 49 mapped to other creatures' positions. All 311 non-unit hits passed. The earlier probe used collider hit points and different placement logic. The handoff also attributes reach and line of effect to the aimed point although production uses the resolved floor.",
      "basis": {
        "consequence": "The headline comparison overstates the coverage of the floor survey, and the ten misses can be mistaken for rejected floor samples. The changed sampling method obscures which inputs actually match across runs.",
        "evidence": "OreadTreacherousProbe.cs lines 148\u2013169 maps body hits to unit positions before counting every hit as floor. Summing the seven evidence touched groups gives 144/144 caster hits, 39/49 other-creature hits and 311/311 non-unit hits. The probe history between 091196b71 and 814d3d0dd changes both body-hit handling and caster placement. Production lines 53\u201355 measure to floor.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The initial handoff makes a matched-sample claim contradicted by the recorded sampling categories and probe history.",
        "reference": "guarantee:untruthful_evidence",
        "related_to": []
      },
      "blocking_rationale": "The matched native comparison is the principal evidence for the FIXED disposition. Its input differences and actual sample populations must be reported accurately.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Separate scenery hits, repeated creature-position queries and actual successful casts. Describe differences between the baseline and candidate observers and limit before/after comparisons to supported common observations.",
      "id": "R1-F6",
      "location": {
        "file": "docs/KNOWN-ISSUE-S10-D-HANDOFF.md",
        "line": 40
      },
      "priority": "P2",
      "requested_correction": "Correct the survey table and narrative, including the distance and line-of-effect endpoint. Use the existing counts where sufficient and identify the comparable baseline observations. Distinguish the hall's recorded Standard action type from the action-channel debit measured by the separate guarded combat fixture.",
      "requested_evidence": "Provide reconciled totals for each hit category and explain the baseline observer differences. If claiming an exact matched floor-point comparison, supply measurements with matching point selection and observer semantics.",
      "title": "The handoff conflates mixed aim samples with a matched floor survey",
      "trigger": "A reader uses the reported 0/504 versus 494/504 comparison to assess the repaired floor-targeting coverage."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "The setup silences the surrounding units and disables the main character's brain, then restores them only on the normal path or the explicit no-target exit. An exception or outer timeout after silencing bypasses both restores. The release handler has no registered ownership of this list, and the session permits continuation to saveGame after a failed setup.",
      "basis": {
        "consequence": "The harness can report restored isolation and save an altered disposable fixture after an interrupted probe, contaminating the following cold-load observations.",
        "evidence": "OreadTreacherousProbe.cs lines 197\u2013198, 238\u2013240 and 295\u2013299. DeedLifecycleProbes.cs lines 644\u2013669 disposes the iterator and releases registered resources. ProbeLifecycle.cs lines 64\u201369 cannot run an absent finally block. The session enables continueOnFailure at line 40 immediately before saveGame. FirearmIdentityProbe.cs lines 118\u2013123 demonstrates the existing ownership mechanism.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The newly introduced setup path does not register cleanup for the game state it temporarily suppresses.",
        "reference": "guarantee:untruthful_evidence,guarantee:unsafe_restoration",
        "related_to": []
      },
      "blocking_rationale": "Failure-path isolation is part of the repository's guarded evidence contract. The issue concerns the disposable test state and accuracy of its cleanup verdict. There is no evidence of a modified human save.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Interrupted or failed setup releases every temporary brain-state change, accurately reports cleanup failure and prevents a contaminated fixture from being used for persistence evidence.",
      "id": "R1-F7",
      "location": {
        "file": "tools/LoaderCompatHarness/OreadTreacherousProbe.cs",
        "line": 197
      },
      "priority": "P2",
      "requested_correction": "Register cleanup before suppressing the units, preserving the main character's original brain state. Ensure disposal and exceptions release it through the harness's tracked cleanup mechanism. Prevent saving when the setup or restoration did not establish the required fixture state.",
      "requested_evidence": "Exercise interruption after silencing and before normal restoration. Show the original brain states restored and cleanup failures propagated, with no subsequent save from an invalid setup. Retain the successful two-launch control.",
      "title": "Interrupted setup can leave units silenced and still proceed to save",
      "trigger": "An exception or step timeout occurs during the survey or ability command after SilenceOthers has completed."
    },
    {
      "acceptance_ids": [
        "S10-D"
      ],
      "actual": "The recorded lifecycle values are correct in this run, but the verdict accepts a refilled or absent Treacherous Earth pool after retraining back. It also records Stone Fist uses and removed patch lists without checking their expected values. The race prerequisite loops succeed if the expected prerequisite rows disappear.",
      "basis": {
        "consequence": "A future regression could leave the session green despite violating a lifecycle or race prerequisite expectation currently verified by inspecting the recorded values.",
        "evidence": "OreadTreacherousProbe.cs lines 72\u201389, 192\u2013195 and 320\u2013327. The current evidence at lines 3533\u20133559 and 3632\u20133684 independently shows the intended resource and removal results.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The recorded values support the present observations, while the automatic verdict could be more discriminating.",
        "reference": "Lifecycle regression assertions",
        "related_to": []
      },
      "blocking_rationale": "The current structured observations establish these particular outcomes independently of the permissive assertions.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The session verdict checks the exact observed pool transitions, removed areas and expected prerequisite rows.",
      "id": "R1-F8",
      "location": {
        "file": "tools/LoaderCompatHarness/OreadTreacherousProbe.cs",
        "line": 323
      },
      "priority": "P3",
      "requested_correction": "Consider asserting zero spent uses after retraining back, absence of the replaced resource, the restored Stone Fist use, empty retired-area lists and the presence of both named race prerequisites.",
      "requested_evidence": "A focused negative control should fail the verdict for an unintended refill or absent prerequisite while the normal recorded lifecycle continues to pass.",
      "title": "Strengthen the lifecycle verdict against misleading future passes",
      "trigger": "A future change refunds the spent use during retraining or removes one of the race prerequisite components."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-ki-s10d-treacherous-earth-floors-20270101144800-5aa0-r01-1f9b20",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The revised ability resolves a physical floor and checks nearby walkable triangles. The recorded OLD LAPTOP hall session demonstrates a successful cast, terrain application, spent-use persistence, replacement and reselection through native respec, and distinct race-blueprint prerequisites with shared Aasimar visuals. The guarded fixture also demonstrates native action costs and movement penalties. These results support the repair in the observed cases while leaving the identified gaps open.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains merge and release authority.",
      "If contemporaneous protection records cannot be recovered, Howie should receive the precise historical limitation and current safety status."
    ],
    "scope_reviewed": "Reviewed the complete S10-D diff and evidence against the enrolled mission. Adjacent paths included elemental creator routing, native respec resource preservation, heritage provider reconciliation, ability commitment, owned-area membership and cleanup, Black Tentacles reach and view placement, loader-compat save/restart handling, probe disposal and runtime restoration protections.",
    "unresolved_questions": [
      "Do contemporaneous OLD LAPTOP transaction records exist for the protected state omitted from the six guarded scenario extracts?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
