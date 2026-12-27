<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-mounted-0230-20261226151449-1540 key=r01-review part=1/1 sha256=debf56bf0ea12a9d67a3aab896d1a426c381db357ed574a892ef2f77abcfd9dc -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `a01df4d1be`

**Decision:** `changes_required` — The repair stops the observed held-rider movement on DATA, and the recorded 4 m walk reaches native Success. However, a refused movement request still cancels an existing attack, the arrival fixture starts combat in real time, and several acceptance checks can produce misleading results. Required validation evidence is also incomplete.

Continuation for Claude

Address the destructive cancellation path and establish the required turn-based start. Isolate the held movement attempts, observe the complete restraint interval, and make positive travel verdicts require the original order, requested destination, correct payment and continuous shared activation. Correct the acceptance record and supply the missing loader and binding evidence. Preserve the existing failures and successful observations under their original identities. Run affected checks with the guarded DATA workflow, retaining the public KMC binary, exact version pins, minimum observer and restoration safeguards. If KMG cannot safely intercept a confirmed route, document the precise missing KMC capability as the mission directs. No broader qualification or release is requested.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — A refused ground order still cancels the pair's attack
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/MountedEscape.cs:170`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The candidate and its native records expose this failure directly.)
- Consequence: A player loses a valid existing attack to a movement request the held pair cannot obey.
- Evidence: 20261226T194530Z-mounted-held.json lines 1167–1208 records survivedTheClick=false and CommandCancelled with feedback that the native move request replaced stock attack intent. BlackTentaclesMountedTravelProbe.cs lines 263–279 reissues the attack. The earlier 181323Z run retained the original failure.
- Trigger: Order a legal in-place attack while only the rider is held, then request ground movement before the attack acts.
- Expected: A movement request refused because either attached actor is held must be checked before it destroys an existing valid order. Ordinary accepted replacement orders must retain their normal behavior.
- Actual: KeepRefusedOrder protects CancelPairCommands, but the other KMC movement-request path still cancels an ordered attack. The revised probe issues another attack when the first one is lost and accepts the replacement strike.
- Why it blocks / does not: The mission requires admission to be checked before destructive cancellation. Documenting the cancellation and issuing a replacement does not satisfy that requirement.
- Requested correction: Cover the earlier cancellation path for the exact held pair, preserving the existing attack without replay. Keep the stationary attack control separate from the cancellation regression. If the adapter cannot safely cover the route, identify the exact missing KMC capability under the mission's companion-change provision.
- Requested evidence: A guarded DATA observation showing an existing pending attack survives the refused ground request by identity and strikes without a second attack order, alongside the escape-preservation and ordinary free-pair controls.

**R1-F2** · P1 · required_gap · blocks readiness — The same-turn arrival fixture switches into turns after combat begins
- Location: `tools/LoaderCompatHarness/BlackTentaclesMountedProbe.cs:324`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The new arrival scene uses the existing real-time entry branch.)
- Consequence: The 4 m observation demonstrates a walk after adoption of a real-time encounter. It leaves the specifically required native turn-based combat start unverified.
- Evidence: BlackTentaclesMountedProbe.cs lines 221–222, 274–296 and 301–324, together with BlackTentaclesCombatProbe.cs lines 251–272. The acceptance record at line 193 claims the opposite setup.
- Trigger: Run the new mounted-arrival launch with the current fixture setup.
- Expected: Start the separate paid-escape arrival encounter in turn-based mode before combat begins, with no Delay, injected incapacity or mode switch.
- Actual: The fixture disables turns at line 221. Only mounted-delay enables them before the hostile spawns. mounted-arrival reaches JoinTentacleFight with alreadyInTurns=false, which joins combat, updates the party combat flag and then enables turns.
- Why it blocks / does not: The owner expressly excludes a mode switch from the decisive same-turn arrival case. The end-of-probe turnBasedCombat flag cannot prove the starting mode.
- Requested correction: Give mounted-arrival a genuine turn-based combat start and assert the setup before hostile admission. Keep its subsequent failure, retry, unspent rider, fresh movement request and renewal independent of the delayed fixture. Correct the existing evidence description.
- Requested evidence: A new DATA arrival record showing the mode before combat admission and throughout the encounter, followed by the two paid horse attempts, original walk to Success in the same grant and normal next-turn renewal.

**R1-F3** · P1 · required_gap · blocks readiness — The baseline movement attempts inherit state from earlier failures
- Location: `tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs:234`; acceptance: —
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (The supplied reproduction demonstrates actual cross-attempt contamination.)
- Consequence: The recorded mount-selection and free-step comparisons do not establish those restrained routes. The pointer comparison also starts with movement already spent. A failed early check can invalidate subsequent controls.
- Evidence: 20261226T193724Z-mounted-held.json lines 721–744, 834–968, 1055–1165 and 1618–1631 explicitly show these conditions. Its real-time launch then terminates with a NullReferenceException before the remaining controls. BLACK-TENTACLES-ACCEPTANCE.md lines 160–169 describes every order as independent and unspent.
- Trigger: The uncorrected helper moves the pair, and the subsequent edge walk releases the rider before mount selection and step testing.
- Expected: Each compared order starts from the intended live grip, clean command state, unspent legal budget and verified selection. The free-step attempt exercises the mount's actual step allocation.
- Actual: MountedHeldWalks chains the helper, pointer, edge, mount-selection and step orders on one activation. A failed check only adds a finding, so later orders inherit the movement, spent budget, changed grip and active command. In the uncorrected run, the mount-selected attempt starts with both grips absent. The supposed free step increases MoveUsed from 2.8654 to 3.2988 with TimeStepped remaining zero and partnerStep false.
- Why it blocks / does not: Matched independent attempts, a fresh player-equivalent comparison and a genuine free-step check are explicit acceptance requirements.
- Requested correction: Isolate or re-establish the preconditions for each attempt without writing action budgets or replaying orders. Check both step contexts before dispatch and demonstrate a matched free control that actually uses step time. Keep independent controls runnable after a failure. Preserve the old run and correct its classifications and distances in the acceptance notes.
- Requested evidence: Matched uncorrected and corrected DATA observations for the affected routes, including initial grips, no pending order, selection, available movement, step flags and actual MoveUsed/TimeStepped changes. Include the fresh helper and pointer comparison and independent mount-selection attempt.

**R1-F4** · P1 · required_gap · blocks readiness — Held-travel checks miss parts of the hold and some movement charges
- Location: `tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs:439`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The changed observers leave observable gaps in the required restraint interval.)
- Consequence: Early movement after capture, movement followed by return, late movement while awaiting escape, or a debit without displacement can escape the verdict.
- Evidence: BlackTentaclesMountedProbe.cs lines 1099–1136 and BlackTentaclesMountedTravelProbe.cs lines 114–143, 256–279 and 434–471. In 194530Z the rider's edge reading changes from -6.086 at grab to -5.963 at release while the later horse-only window reports zero. That difference alone cannot identify its cause or exclude early transport.
- Trigger: A walk is already active when the rider is grabbed, or a held command moves or incurs a cost between the probe's sampled endpoints.
- Expected: Observe both bodies from the actual grip or order boundary through refusal, completion or release, with independent travel and movement-payment verdicts for walks, charges and stationary attacks.
- Actual: HeldTravel still samples final positions after 25 frames for each order without asserting unchanged movement budgets. The stationary strike uses only the horse's final displacement. MountedHeldRealTime waits for the grip and two more frames before establishing its origin, samples only the horse for two seconds, and stops monitoring before release. StaysPut similarly observes a fixed window with endpoint budget and grip checks.
- Why it blocks / does not: The mission explicitly requires no material travel throughout the hold and no movement debit, including movement already under way when grabbed.
- Requested correction: Capture the starting positions at the grip event for an existing walk. Track both actors, attachment, grip identity and applicable movement accounting through the complete interval. Apply equivalent independent checks to HeldTravel and stationary attacks while allowing their legitimate attack costs.
- Requested evidence: Affected DATA traces showing the first and last held ticks, maximum displacement of both bodies, original command identity and movement-account changes for the underway walk, fresh held orders, both release orders, charge and stationary strike.

**R1-F5** · P1 · required_gap · blocks readiness — Positive travel verdicts can accept the wrong command or a refusal
- Location: `tools/LoaderCompatHarness/BlackTentaclesMountedProbe.cs:849`; acceptance: —
- Basis: `requirement` — mission,exit:1; origin: first_review (The modified arrival logic retains the old refusal path and introduces a replacement-command fallback.)
- Consequence: A refusal, replacement command, changed destination, wrong movement charge or later activation can satisfy a positive control. The current delayed records show a successful 2 m finish, but the observer cannot establish the full original-order contract.
- Evidence: BlackTentaclesMountedProbe.cs lines 826–863 and 1081–1083. BlackTentaclesMountedTravelProbe.cs lines 147–197. The 195835Z delayed record contains a successful final result but no original walk identity or continuous grant comparison.
- Trigger: The original delayed walk is refused or replaced before the 0.6 m observation, or a walk receives an incorrect positive movement charge.
- Expected: Positive turn-based controls require the original horse UnitMoveTo to succeed at the immutable requested goal on the same principal turn and grant, continuously attached, with the correct horse-only movement payment and no Standard refund.
- Actual: FreeTravel still treats UnpreparedRefusal as an acceptable branch and can switch to real time. After 0.6 m it prefers the current Move slot over the captured original, measures the remaining distance to that command's Target and does not check the original activation or both Move budgets. Arrives checks for a positive cooldown and positive TimeMoved but never compares the payment with allowed movement time, and captures the turn and sequence only at click time.
- Why it blocks / does not: The mission explicitly rejects refusal, replacement, wrong payer and next-turn completion as positive travel evidence.
- Requested correction: Use the order captured at dispatch and the original goal throughout. Fail required positive controls on refusal or replacement, keeping any historical refusal diagnostics separate. Bind the arrival to the paid activation and verify movement-time accounting against the native allowance and both actors' budgets. Retain the relevant identities and observations in the evidence.
- Requested evidence: DATA records for the normal and delayed arrivals and free controls showing the original order, requested and final positions, terminal result, activation and pair continuity, and reconciled native movement time and cooldown deltas. Demonstrate that the verdict rejects the prohibited outcomes.

**R1-F6** · P2 · evidence_gap · blocks readiness — Verification of the new mounted binding is incomplete
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/MountedEscape.cs:90`; acceptance: —
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The candidate adds mandatory private bindings and movement hooks beyond the previously qualified escape contract.)
- Consequence: The review cannot verify the complete loaded binding, whether the new mandatory private members preserve all five recognized releases, or the required generation guarantee on movement admission and execution.
- Evidence: MountedEscape.cs lines 88–107, 147–181 and 230–238. Explicit generation matching appears in the existing escape-attempt path at lines 268–274. The new run records expose mounted.mvid and adapter but no product MVID or active hook evidence. LoaderIdentity.cs captures module IDs that could be retained in sanitized form.
- Trigger: The adapter now depends on GroundOrderFacts and private controller fields before setting Installed for any recognized release.
- Expected: Establish the loaded product and provider module identities, relevant active hooks, exact live pair generation semantics and compatibility of the new mandatory reflection surface with the recognized releases.
- Actual: The supplied records retain the KMC MVID and adapter Installed flag, but omit the product module ID and active hook details. The new ground-order reflection contract is mandatory before any escape hooks install, while the offline tests exercise recognition strings only. The new travel hooks use Owner without showing how pair generation is validated for their decisions.
- Why it blocks / does not: The mission requires module and active-hook verification, validation of the exact pair generation and preservation of all five recognized releases.
- Requested correction: Retain the relevant sanitized admission and loaded identities and active-hook observations. Show how the exact-pair contract validates generation at the movement boundaries, or add the missing validation. Supply focused offline contract evidence for the new required members on the other pinned releases without broadening their pins.
- Requested evidence: Matching admitted and loaded KMG and KMC identities, applicable hook ownership or equivalent direct observations on DATA, and generation-bound movement observations or verified provider contract evidence. Offline member checks are sufficient for the unrun releases, including 0.3.0.

**R1-F7** · P2 · evidence_gap · blocks readiness — The required loader safety run has no inspectable receipt
- Location: `scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:54`; acceptance: —
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The mission explicitly requires affected loader safety checks.)
- Consequence: The changed admission and negative identity checks cannot be independently confirmed as executed.
- Evidence: The controller evidence directory contains only the focused receipt and log. That log covers production compilation and 18 domain tests. Test-LoaderCompatSafety.ps1 contains the new route and identity cases, but their execution is supported only by the developer report.
- Trigger: Reviewing the changed loader selection, producer admission and negative provider checks for final acceptance.
- Expected: Provide verifiable execution evidence for the affected offline loader safety suite against the reviewed material inputs.
- Actual: The developer report claims 268 successful loader safety assertions and 126 required scenarios on bec133b98. The supplied transcript is a guide to the focused receipt only, and no loader safety execution output is present in the candidate or controller evidence.
- Why it blocks / does not: Source inspection and the developer's success summary cannot establish execution of a separately required safety check.
- Requested correction: Supply the original captured safety output with its source identity and duration, or rerun the focused offline suite and retain a sanitized receipt. The evidence-only commit after bec133b98 does not itself require another product build.
- Requested evidence: Captured command, commit or matching script identities, duration, exit status, assertion and required-scenario counts, including the held recipe and five provider identity checks.

**R1-F8** · P2 · defect · blocks readiness — The acceptance record points to the wrong queued-order session
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:207`; acceptance: —
- Basis: `requirement` — mission,exit:3; origin: first_review (The new acceptance summary conflicts with its own committed session records.)
- Consequence: Readers following the acceptance table reach the wrong native evidence and can mistake inferred historical behavior for executed coverage.
- Evidence: BLACK-TENTACLES-ACCEPTANCE.md lines 146–147, 205–207 and 218–219. The 200402Z record lines 929–1038 contains realMove, sameOrder=true, Success and 0.0484 m remaining. The 200823Z record lines 394–395 contains the Auto choice. BLACK-TENTACLES-DECISIONS.md lines 341–343 repeats the broad historical claim.
- Trigger: Following the case table to verify the real-time paid failure, retry and arrival or the historical version coverage.
- Expected: Each case should point to the session that actually exercised it, and historical native claims should be limited to observed versions.
- Actual: The acceptance table assigns the queued walk through failure and retry to 200823Z. That session exercises attacks and the rider's Auto choice. The queued walk is recorded in 200402Z. The new historical prose also says every earlier version refused movement despite identifying 0.3.0 as never run.
- Why it blocks / does not: The mission expressly requires reconciled case verdicts and offline-only treatment of unexecuted 0.3.0 coverage.
- Requested correction: Attribute the real-time queued walk to 200402Z and describe the attack and Auto controls under 200823Z. Distinguish source-based conclusions about 0.3.0 from observed movement on earlier tested releases. Reconcile the associated guide and decision notes with the corrected evidence.
- Requested evidence: A corrected case-to-session mapping and text check against the existing immutable records. No additional native run is needed solely for these attribution corrections.

#### Evidence assessment

- **Inspected:** Controller mission, report, transcript guide, gate receipts, prior ledger, AGENTS.md, validation policy, review workflow and applicable runtime safeguards.; Full feature diff, development history, player guide, changelog, acceptance and decision records, all added session records and the pinned held-session recipe.; MountedEscape installation, live relationship lookup, movement and cancellation hooks, command admission, escape grants, stale-command rejection and pending-order preservation.; BlackTentaclesRuntime.HoldOn, field membership and release, automatic escape scheduling, held ability checks, module installation and tooltip wording.; Mounted combat fixture setup, JoinTentacleFight, pointer dispatch, turn waiting, payment listeners, new travel probes, delayed and real-time controls, cleanup and loader identity/intake checks.
- **Executed verification:** Verified the controller receipt and matching log hash for focused#ab7802940e on a01df4d1bead6ddc53de85ba029a88296e7a3f61. Production compilation and 18 selected black-tentacles tests passed in 26.1 seconds.; Read-only Git inspection confirmed the fixed HEAD, mission digest, 35-file feature diff and unchanged production source since d50c0629a. The final observer source matches 7c8ee6e25. git diff --check passed.; Cross-checked all five product and loader module-ID/DLL-hash pairs and the mounted recipe hashes against the checked-in files.; Examined all 19 sanitized DATA session records covering 41 launches, including eight failed launches. The final 14 launches report PASS with the same product DLL and observer DLL. Every session reports verified settings restoration, unchanged owner installation and 95 unchanged owner saves. Every launch reports restored save isolation.; Compared the structured before/after observations for the direct walk, simulated pointer dispatch, field departure, approach, charge, real-time orders, paid escapes, movement costs and arrival. Confirmed the recorded 4 m arrival and the delayed 2 m completion, subject to the findings below.
- **Source inspection only:** The new CanMove postfix consults the live rider hold through the exact relationship and leaves existing false movement decisions unchanged. No second restraint, cooldown write or production order replay was added.; The loader selects exact release identities, retains the historical default, checks the pinned recipe and uses the existing guarded transaction and restoration paths.; Inspected the new offline safety assertions and domain tests. The controller confirms execution of the domain tests only.
- **Required gaps:** A refused ground order still destroys an existing attack.; The separate arrival scenario does not establish combat starting in turns without a mode switch.; The uncorrected movement attempts contaminate one another, and the reported free step is a paid walk.; The probes leave portions of held travel and payment unobserved and accept insufficient positive travel outcomes.; The supplied evidence lacks the affected loader safety execution receipt and sufficient binding and generation verification.; The acceptance record misattributes the queued-order test and overstates historical native coverage.
- **Limitations:** Review was confined to the read-only snapshot. No build, native launch, network access or installation inspection was performed by the reviewer.; The foreground developer transcript was withheld. The supplied controller evidence contains the focused gate only. Native observations and restoration results come from the committed sanitized DATA records.; The external KMC assemblies and source, raw loader identities, full native observer output and private transaction journals were unavailable for independent inspection.; KMC 0.3.0 remains offline-only. The repaired product was not run against 0.2.22, 0.2.23 or 0.2.30. Stock mounts, rider-only save persistence and additional mod combinations remain outside the reported native coverage.

#### Summary

- **Delivered behavior:** The candidate extends exact recognition to five KMC releases and adds a live held-rider movement check and a cancellation guard in KMG. Corrected DATA observations show stationary held walks, a refused charge, a cancelled distant approach, successful free controls, independent paid escapes and a 4 m completed walk after the second horse attempt. The remaining findings prevent final acceptance.
- **Scope reviewed:** Reviewed all 35 changed files and the adjacent relationship lookup, escape scheduling, field departure, command cancellation, turn initialization, attack dispatch, real-time retry, observer cleanup and guarded loader paths. Checked for misleading passes from prior orders, refusals, partial movement and replacement commands, and for misleading failures caused by terrain, spent actions, fixture placement or historical provider behavior.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the exact KMG adapter can preserve pending attack intent before KMC's separate move-request cancellation path requires confirmation.
- **Remaining owner review:** Final gameplay acceptance, merge and release remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b3ff-8ab3-7ef2-9b61-221dfd19507e`, duration 601.7s, response sha256 `f3e4dfb569ea8d2ec86147d7050e34cc03df4483401727c7bf0d4f86f0c8d3c2`, request `kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r01-baa3cc`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "a01df4d1bead6ddc53de85ba029a88296e7a3f61",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The repair stops the observed held-rider movement on DATA, and the recorded 4 m walk reaches native Success. However, a refused movement request still cancels an existing attack, the arrival fixture starts combat in real time, and several acceptance checks can produce misleading results. Required validation evidence is also incomplete.\n\nContinuation for Claude\n\nAddress the destructive cancellation path and establish the required turn-based start. Isolate the held movement attempts, observe the complete restraint interval, and make positive travel verdicts require the original order, requested destination, correct payment and continuous shared activation. Correct the acceptance record and supply the missing loader and binding evidence. Preserve the existing failures and successful observations under their original identities. Run affected checks with the guarded DATA workflow, retaining the public KMC binary, exact version pins, minimum observer and restoration safeguards. If KMG cannot safely intercept a confirmed route, document the precise missing KMC capability as the mission directs. No broader qualification or release is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller receipt and matching log hash for focused#ab7802940e on a01df4d1bead6ddc53de85ba029a88296e7a3f61. Production compilation and 18 selected black-tentacles tests passed in 26.1 seconds.",
      "Read-only Git inspection confirmed the fixed HEAD, mission digest, 35-file feature diff and unchanged production source since d50c0629a. The final observer source matches 7c8ee6e25. git diff --check passed.",
      "Cross-checked all five product and loader module-ID/DLL-hash pairs and the mounted recipe hashes against the checked-in files.",
      "Examined all 19 sanitized DATA session records covering 41 launches, including eight failed launches. The final 14 launches report PASS with the same product DLL and observer DLL. Every session reports verified settings restoration, unchanged owner installation and 95 unchanged owner saves. Every launch reports restored save isolation.",
      "Compared the structured before/after observations for the direct walk, simulated pointer dispatch, field departure, approach, charge, real-time orders, paid escapes, movement costs and arrival. Confirmed the recorded 4 m arrival and the delayed 2 m completion, subject to the findings below."
    ],
    "inspected": [
      "Controller mission, report, transcript guide, gate receipts, prior ledger, AGENTS.md, validation policy, review workflow and applicable runtime safeguards.",
      "Full feature diff, development history, player guide, changelog, acceptance and decision records, all added session records and the pinned held-session recipe.",
      "MountedEscape installation, live relationship lookup, movement and cancellation hooks, command admission, escape grants, stale-command rejection and pending-order preservation.",
      "BlackTentaclesRuntime.HoldOn, field membership and release, automatic escape scheduling, held ability checks, module installation and tooltip wording.",
      "Mounted combat fixture setup, JoinTentacleFight, pointer dispatch, turn waiting, payment listeners, new travel probes, delayed and real-time controls, cleanup and loader identity/intake checks."
    ],
    "limitations": [
      "Review was confined to the read-only snapshot. No build, native launch, network access or installation inspection was performed by the reviewer.",
      "The foreground developer transcript was withheld. The supplied controller evidence contains the focused gate only. Native observations and restoration results come from the committed sanitized DATA records.",
      "The external KMC assemblies and source, raw loader identities, full native observer output and private transaction journals were unavailable for independent inspection.",
      "KMC 0.3.0 remains offline-only. The repaired product was not run against 0.2.22, 0.2.23 or 0.2.30. Stock mounts, rider-only save persistence and additional mod combinations remain outside the reported native coverage."
    ],
    "required_gaps": [
      "A refused ground order still destroys an existing attack.",
      "The separate arrival scenario does not establish combat starting in turns without a mode switch.",
      "The uncorrected movement attempts contaminate one another, and the reported free step is a paid walk.",
      "The probes leave portions of held travel and payment unobserved and accept insufficient positive travel outcomes.",
      "The supplied evidence lacks the affected loader safety execution receipt and sufficient binding and generation verification.",
      "The acceptance record misattributes the queued-order test and overstates historical native coverage."
    ],
    "source_inspection_only": [
      "The new CanMove postfix consults the live rider hold through the exact relationship and leaves existing false movement decisions unchanged. No second restraint, cooldown write or production order replay was added.",
      "The loader selects exact release identities, retains the historical default, checks the pinned recipe and uses the existing guarded transaction and restoration paths.",
      "Inspected the new offline safety assertions and domain tests. The controller confirms execution of the domain tests only."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "KeepRefusedOrder protects CancelPairCommands, but the other KMC movement-request path still cancels an ordered attack. The revised probe issues another attack when the first one is lost and accepts the replacement strike.",
      "basis": {
        "consequence": "A player loses a valid existing attack to a movement request the held pair cannot obey.",
        "evidence": "20261226T194530Z-mounted-held.json lines 1167\u20131208 records survivedTheClick=false and CommandCancelled with feedback that the native move request replaced stock attack intent. BlackTentaclesMountedTravelProbe.cs lines 263\u2013279 reissues the attack. The earlier 181323Z run retained the original failure.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The candidate and its native records expose this failure directly.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires admission to be checked before destructive cancellation. Documenting the cancellation and issuing a replacement does not satisfy that requirement.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A movement request refused because either attached actor is held must be checked before it destroys an existing valid order. Ordinary accepted replacement orders must retain their normal behavior.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/MountedEscape.cs",
        "line": 170
      },
      "priority": "P1",
      "requested_correction": "Cover the earlier cancellation path for the exact held pair, preserving the existing attack without replay. Keep the stationary attack control separate from the cancellation regression. If the adapter cannot safely cover the route, identify the exact missing KMC capability under the mission's companion-change provision.",
      "requested_evidence": "A guarded DATA observation showing an existing pending attack survives the refused ground request by identity and strikes without a second attack order, alongside the escape-preservation and ordinary free-pair controls.",
      "title": "A refused ground order still cancels the pair's attack",
      "trigger": "Order a legal in-place attack while only the rider is held, then request ground movement before the attack acts."
    },
    {
      "acceptance_ids": [],
      "actual": "The fixture disables turns at line 221. Only mounted-delay enables them before the hostile spawns. mounted-arrival reaches JoinTentacleFight with alreadyInTurns=false, which joins combat, updates the party combat flag and then enables turns.",
      "basis": {
        "consequence": "The 4 m observation demonstrates a walk after adoption of a real-time encounter. It leaves the specifically required native turn-based combat start unverified.",
        "evidence": "BlackTentaclesMountedProbe.cs lines 221\u2013222, 274\u2013296 and 301\u2013324, together with BlackTentaclesCombatProbe.cs lines 251\u2013272. The acceptance record at line 193 claims the opposite setup.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new arrival scene uses the existing real-time entry branch.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The owner expressly excludes a mode switch from the decisive same-turn arrival case. The end-of-probe turnBasedCombat flag cannot prove the starting mode.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Start the separate paid-escape arrival encounter in turn-based mode before combat begins, with no Delay, injected incapacity or mode switch.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesMountedProbe.cs",
        "line": 324
      },
      "priority": "P1",
      "requested_correction": "Give mounted-arrival a genuine turn-based combat start and assert the setup before hostile admission. Keep its subsequent failure, retry, unspent rider, fresh movement request and renewal independent of the delayed fixture. Correct the existing evidence description.",
      "requested_evidence": "A new DATA arrival record showing the mode before combat admission and throughout the encounter, followed by the two paid horse attempts, original walk to Success in the same grant and normal next-turn renewal.",
      "title": "The same-turn arrival fixture switches into turns after combat begins",
      "trigger": "Run the new mounted-arrival launch with the current fixture setup."
    },
    {
      "acceptance_ids": [],
      "actual": "MountedHeldWalks chains the helper, pointer, edge, mount-selection and step orders on one activation. A failed check only adds a finding, so later orders inherit the movement, spent budget, changed grip and active command. In the uncorrected run, the mount-selected attempt starts with both grips absent. The supposed free step increases MoveUsed from 2.8654 to 3.2988 with TimeStepped remaining zero and partnerStep false.",
      "basis": {
        "consequence": "The recorded mount-selection and free-step comparisons do not establish those restrained routes. The pointer comparison also starts with movement already spent. A failed early check can invalidate subsequent controls.",
        "evidence": "20261226T193724Z-mounted-held.json lines 721\u2013744, 834\u2013968, 1055\u20131165 and 1618\u20131631 explicitly show these conditions. Its real-time launch then terminates with a NullReferenceException before the remaining controls. BLACK-TENTACLES-ACCEPTANCE.md lines 160\u2013169 describes every order as independent and unspent.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The supplied reproduction demonstrates actual cross-attempt contamination.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "Matched independent attempts, a fresh player-equivalent comparison and a genuine free-step check are explicit acceptance requirements.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Each compared order starts from the intended live grip, clean command state, unspent legal budget and verified selection. The free-step attempt exercises the mount's actual step allocation.",
      "id": "R1-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs",
        "line": 234
      },
      "priority": "P1",
      "requested_correction": "Isolate or re-establish the preconditions for each attempt without writing action budgets or replaying orders. Check both step contexts before dispatch and demonstrate a matched free control that actually uses step time. Keep independent controls runnable after a failure. Preserve the old run and correct its classifications and distances in the acceptance notes.",
      "requested_evidence": "Matched uncorrected and corrected DATA observations for the affected routes, including initial grips, no pending order, selection, available movement, step flags and actual MoveUsed/TimeStepped changes. Include the fresh helper and pointer comparison and independent mount-selection attempt.",
      "title": "The baseline movement attempts inherit state from earlier failures",
      "trigger": "The uncorrected helper moves the pair, and the subsequent edge walk releases the rider before mount selection and step testing."
    },
    {
      "acceptance_ids": [],
      "actual": "HeldTravel still samples final positions after 25 frames for each order without asserting unchanged movement budgets. The stationary strike uses only the horse's final displacement. MountedHeldRealTime waits for the grip and two more frames before establishing its origin, samples only the horse for two seconds, and stops monitoring before release. StaysPut similarly observes a fixed window with endpoint budget and grip checks.",
      "basis": {
        "consequence": "Early movement after capture, movement followed by return, late movement while awaiting escape, or a debit without displacement can escape the verdict.",
        "evidence": "BlackTentaclesMountedProbe.cs lines 1099\u20131136 and BlackTentaclesMountedTravelProbe.cs lines 114\u2013143, 256\u2013279 and 434\u2013471. In 194530Z the rider's edge reading changes from -6.086 at grab to -5.963 at release while the later horse-only window reports zero. That difference alone cannot identify its cause or exclude early transport.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The changed observers leave observable gaps in the required restraint interval.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires no material travel throughout the hold and no movement debit, including movement already under way when grabbed.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Observe both bodies from the actual grip or order boundary through refusal, completion or release, with independent travel and movement-payment verdicts for walks, charges and stationary attacks.",
      "id": "R1-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesMountedTravelProbe.cs",
        "line": 439
      },
      "priority": "P1",
      "requested_correction": "Capture the starting positions at the grip event for an existing walk. Track both actors, attachment, grip identity and applicable movement accounting through the complete interval. Apply equivalent independent checks to HeldTravel and stationary attacks while allowing their legitimate attack costs.",
      "requested_evidence": "Affected DATA traces showing the first and last held ticks, maximum displacement of both bodies, original command identity and movement-account changes for the underway walk, fresh held orders, both release orders, charge and stationary strike.",
      "title": "Held-travel checks miss parts of the hold and some movement charges",
      "trigger": "A walk is already active when the rider is grabbed, or a held command moves or incurs a cost between the probe's sampled endpoints."
    },
    {
      "acceptance_ids": [],
      "actual": "FreeTravel still treats UnpreparedRefusal as an acceptable branch and can switch to real time. After 0.6 m it prefers the current Move slot over the captured original, measures the remaining distance to that command's Target and does not check the original activation or both Move budgets. Arrives checks for a positive cooldown and positive TimeMoved but never compares the payment with allowed movement time, and captures the turn and sequence only at click time.",
      "basis": {
        "consequence": "A refusal, replacement command, changed destination, wrong movement charge or later activation can satisfy a positive control. The current delayed records show a successful 2 m finish, but the observer cannot establish the full original-order contract.",
        "evidence": "BlackTentaclesMountedProbe.cs lines 826\u2013863 and 1081\u20131083. BlackTentaclesMountedTravelProbe.cs lines 147\u2013197. The 195835Z delayed record contains a successful final result but no original walk identity or continuous grant comparison.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The modified arrival logic retains the old refusal path and introduces a replacement-command fallback.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly rejects refusal, replacement, wrong payer and next-turn completion as positive travel evidence.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Positive turn-based controls require the original horse UnitMoveTo to succeed at the immutable requested goal on the same principal turn and grant, continuously attached, with the correct horse-only movement payment and no Standard refund.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesMountedProbe.cs",
        "line": 849
      },
      "priority": "P1",
      "requested_correction": "Use the order captured at dispatch and the original goal throughout. Fail required positive controls on refusal or replacement, keeping any historical refusal diagnostics separate. Bind the arrival to the paid activation and verify movement-time accounting against the native allowance and both actors' budgets. Retain the relevant identities and observations in the evidence.",
      "requested_evidence": "DATA records for the normal and delayed arrivals and free controls showing the original order, requested and final positions, terminal result, activation and pair continuity, and reconciled native movement time and cooldown deltas. Demonstrate that the verdict rejects the prohibited outcomes.",
      "title": "Positive travel verdicts can accept the wrong command or a refusal",
      "trigger": "The original delayed walk is refused or replaced before the 0.6 m observation, or a walk receives an incorrect positive movement charge."
    },
    {
      "acceptance_ids": [],
      "actual": "The supplied records retain the KMC MVID and adapter Installed flag, but omit the product module ID and active hook details. The new ground-order reflection contract is mandatory before any escape hooks install, while the offline tests exercise recognition strings only. The new travel hooks use Owner without showing how pair generation is validated for their decisions.",
      "basis": {
        "consequence": "The review cannot verify the complete loaded binding, whether the new mandatory private members preserve all five recognized releases, or the required generation guarantee on movement admission and execution.",
        "evidence": "MountedEscape.cs lines 88\u2013107, 147\u2013181 and 230\u2013238. Explicit generation matching appears in the existing escape-attempt path at lines 268\u2013274. The new run records expose mounted.mvid and adapter but no product MVID or active hook evidence. LoaderIdentity.cs captures module IDs that could be retained in sanitized form.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The candidate adds mandatory private bindings and movement hooks beyond the previously qualified escape contract.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires module and active-hook verification, validation of the exact pair generation and preservation of all five recognized releases.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish the loaded product and provider module identities, relevant active hooks, exact live pair generation semantics and compatibility of the new mandatory reflection surface with the recognized releases.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/MountedEscape.cs",
        "line": 90
      },
      "priority": "P2",
      "requested_correction": "Retain the relevant sanitized admission and loaded identities and active-hook observations. Show how the exact-pair contract validates generation at the movement boundaries, or add the missing validation. Supply focused offline contract evidence for the new required members on the other pinned releases without broadening their pins.",
      "requested_evidence": "Matching admitted and loaded KMG and KMC identities, applicable hook ownership or equivalent direct observations on DATA, and generation-bound movement observations or verified provider contract evidence. Offline member checks are sufficient for the unrun releases, including 0.3.0.",
      "title": "Verification of the new mounted binding is incomplete",
      "trigger": "The adapter now depends on GroundOrderFacts and private controller fields before setting Installed for any recognized release."
    },
    {
      "acceptance_ids": [],
      "actual": "The developer report claims 268 successful loader safety assertions and 126 required scenarios on bec133b98. The supplied transcript is a guide to the focused receipt only, and no loader safety execution output is present in the candidate or controller evidence.",
      "basis": {
        "consequence": "The changed admission and negative identity checks cannot be independently confirmed as executed.",
        "evidence": "The controller evidence directory contains only the focused receipt and log. That log covers production compilation and 18 domain tests. Test-LoaderCompatSafety.ps1 contains the new route and identity cases, but their execution is supported only by the developer report.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The mission explicitly requires affected loader safety checks.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Source inspection and the developer's success summary cannot establish execution of a separately required safety check.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Provide verifiable execution evidence for the affected offline loader safety suite against the reviewed material inputs.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1",
        "line": 54
      },
      "priority": "P2",
      "requested_correction": "Supply the original captured safety output with its source identity and duration, or rerun the focused offline suite and retain a sanitized receipt. The evidence-only commit after bec133b98 does not itself require another product build.",
      "requested_evidence": "Captured command, commit or matching script identities, duration, exit status, assertion and required-scenario counts, including the held recipe and five provider identity checks.",
      "title": "The required loader safety run has no inspectable receipt",
      "trigger": "Reviewing the changed loader selection, producer admission and negative provider checks for final acceptance."
    },
    {
      "acceptance_ids": [],
      "actual": "The acceptance table assigns the queued walk through failure and retry to 200823Z. That session exercises attacks and the rider's Auto choice. The queued walk is recorded in 200402Z. The new historical prose also says every earlier version refused movement despite identifying 0.3.0 as never run.",
      "basis": {
        "consequence": "Readers following the acceptance table reach the wrong native evidence and can mistake inferred historical behavior for executed coverage.",
        "evidence": "BLACK-TENTACLES-ACCEPTANCE.md lines 146\u2013147, 205\u2013207 and 218\u2013219. The 200402Z record lines 929\u20131038 contains realMove, sameOrder=true, Success and 0.0484 m remaining. The 200823Z record lines 394\u2013395 contains the Auto choice. BLACK-TENTACLES-DECISIONS.md lines 341\u2013343 repeats the broad historical claim.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new acceptance summary conflicts with its own committed session records.",
        "reference": "mission,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires reconciled case verdicts and offline-only treatment of unexecuted 0.3.0 coverage.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each case should point to the session that actually exercised it, and historical native claims should be limited to observed versions.",
      "id": "R1-F8",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 207
      },
      "priority": "P2",
      "requested_correction": "Attribute the real-time queued walk to 200402Z and describe the attack and Auto controls under 200823Z. Distinguish source-based conclusions about 0.3.0 from observed movement on earlier tested releases. Reconcile the associated guide and decision notes with the corrected evidence.",
      "requested_evidence": "A corrected case-to-session mapping and text check against the existing immutable records. No additional native run is needed solely for these attribution corrections.",
      "title": "The acceptance record points to the wrong queued-order session",
      "trigger": "Following the case table to verify the real-time paid failure, retry and arrival or the historical version coverage."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-black-tentacles-mounted-0230-20261226151449-1540-r01-baa3cc",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate extends exact recognition to five KMC releases and adds a live held-rider movement check and a cancellation guard in KMG. Corrected DATA observations show stationary held walks, a refused charge, a cancelled distant approach, successful free controls, independent paid escapes and a 4 m completed walk after the second horse attempt. The remaining findings prevent final acceptance.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Final gameplay acceptance, merge and release remain with Howie."
    ],
    "scope_reviewed": "Reviewed all 35 changed files and the adjacent relationship lookup, escape scheduling, field departure, command cancellation, turn initialization, attack dispatch, real-time retry, observer cleanup and guarded loader paths. Checked for misleading passes from prior orders, refusals, partial movement and replacement commands, and for misleading failures caused by terrain, spent actions, fixture placement or historical provider behavior.",
    "unresolved_questions": [
      "Whether the exact KMG adapter can preserve pending attack intent before KMC's separate move-request cancellation path requires confirmation."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
