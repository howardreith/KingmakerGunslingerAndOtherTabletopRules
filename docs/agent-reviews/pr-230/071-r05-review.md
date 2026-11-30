<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261129123832-cc13 key=r05-review part=1/1 sha256=9292ef2a1a4440be3cf2bda261b269c95a97f19ab5b71c7ca10d41d2705781fe -->
### Codex GPT-6.2 Astra — review — round 5 — candidate `906fc208e3`

**Decision:** `changes_required` — The focused gate passed, and the native records establish the four source costs and DCs, real-time flight, and mid-effect save/load. Final readiness still depends on observing turn-based flight, resolving a failed fear-preservation case, and exercising the player-facing action route. The presentation fixture also reports restored isolation after changing the shared character.

## Continuation for Codex

Address the findings with the smallest affected fixtures. Start with the retained fear and creature records. Use the guarded game copy where the missing observation requires native execution. A single UI session can cover acquisition with a partly spent pool, the learned feat, menu eligibility, and pinning. Verify the presentation fixture’s cleanup or give its character changes a fresh-process boundary before relying on later steps. Preserve the original run verdicts and producer identities, then give each acceptance row an explicit status and evidence reference. Keep the existing four-source scope, the supported CotW paladin payment route, and the draft PR. The focused gate and protected-save and installation rules continue to apply.

#### Findings

**R5-F1** · P1 · evidence_gap · blocks readiness — The turn-based encounter ends before observing the target flee
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalEncounter.cs:132`; acceptance: TU-13, TU-17, TU-19
- Trigger: The turn-based zombie fails its initial save and retains the owned flight effect.
- Expected: A failed save produces observable native fleeing behavior during the affected unit’s turn. The opportunity-attack observation establishes that an opponent could threaten the caster.
- Actual: In 043955Z the cleric spent one use and six seconds of standard-action cooldown. The zombie failed two saves six game seconds apart. The observer ended the cleric’s turn and stopped at the recovery save. It recorded no target movement or action during the zombie’s turn. The zero opportunity attacks also have no recorded threatening opponent at activation.
- Why it blocks / does not: The turn-based check can pass while the target stands still for its entire turn. Actual flight in both combat modes is an explicit final requirement.
- Requested correction: Observe the affected turn with a visible enemy and a traversable route. For the opportunity-attack check, establish native threat at cast time or supply the applicable engine decision for a threatened caster.
- Requested evidence: Record the target identity, failed save, current actor, native movement or fleeing command, and change in distance from the threat. Retain the existing caster expenditure and recovery observations.

**R5-F2** · P1 · evidence_gap · blocks readiness — A retained vanilla run lost the pre-existing fear
- Location: `docs/evidence/turn-undead/final-native-observations.json:1317`; acceptance: TU-26
- Trigger: An already frightened undead saves against a new Turn, or an active Turn application ends while another fear is present.
- Expected: A successful new save preserves an existing fear. Removing the owned Turn effect preserves an independent fear that is still in force. Overlapping Turn applications follow the documented replacement rule.
- Actual: CotW run 040331Z retained the separate wizard fear. Vanilla run 040627Z recorded otherFearBefore=true, a successful Turn save at DC 16, otherFearFactRetained=false and Frightened=false. The later 041255Z case began without the separate fear. The final acceptance index cites the successful row and the stacking implementation.
- Why it blocks / does not: The vanilla loss has no established cause. The record also leaves open what happens to independent fear when an active Turn effect recovers, expires or is replaced.
- Requested correction: Determine why the original fact disappeared in 040627Z. Use retained events where sufficient, then exercise any unresolved overlap or removal case with distinguishable facts and casters.
- Requested evidence: Identify each fact, caster, save and removal or expiry time. Show an independent fear surviving owned recovery or expiry while its own lifetime remains, and show which caster and DC govern after two failed Turn applications.

**R5-F3** · P1 · evidence_gap · blocks readiness — Direct slot writes bypass the discovery, activation and pinning paths
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs:220`; acceptance: TU-21, TU-27, TU-28, TU-29
- Trigger: A player opens the abilities palette or channel submenu and pins or activates Turn Undead.
- Expected: A player can discover the vanilla action, see the CotW child only when eligible, activate it through the native menu, and pin an executable source-specific action that survives a fresh load.
- Actual: The probe opens the real CotW submenu and finds the child, then closes it and writes a constructed AbilityData directly into UISettings.SetSlot. The vanilla probe also injects its slot. Casts use UnitUseAbility directly. The fresh-load record covers the injected vanilla direct action. The tooltip record identifies the blueprint, while a retained multiclass example has a calculated preview of 16 and a rolled DC of 15.
- Why it blocks / does not: A missing vanilla palette entry, a child visible to an ineligible channeler, or a drag or click that loses the CotW source could all escape the current checks.
- Requested correction: Exercise the player-facing palette, menu activation and pinning handlers. Inspect the displayed tooltip in a case where preview and rolled DC differ, recording whether the view exposes a number or the source formula.
- Requested evidence: Show vanilla discovery, CotW child presence before and after feat eligibility, the source and debit from a UI-initiated cast, and the persisted identity and usability of a natively pinned CotW child after reload.

**R5-F4** · P2 · evidence_gap · blocks readiness — The learned feat and remaining required UI states lack rendered evidence
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs:139`; acceptance: TU-05, TU-06, TU-35
- Trigger: The player inspects an unavailable feat, opens the character sheet after learning it, or inspects a turned unit.
- Expected: The supplied feat art appears on the learned character-sheet fact, the unavailable selection state is observed, and any visible Turned status uses the intended native presentation.
- Actual: FinalFeatPresentation captures the eligible level-up row and cancels the screen. The negative controls read selection eligibility from the controller. The final view records cover the eligible row, submenu, tooltip and empty hotbar, with no rendered learned character-sheet fact, unavailable selection view or affected-unit status view.
- Why it blocks / does not: The art appendix explicitly requires these native presentation checks. The sprite on one consumer cannot establish what the other views render.
- Requested correction: Complete the native presentation observations for an ineligible character, a character who has learned the feat, and an affected unit. Keep the existing two supplied images and the intentional native status icon.
- Requested evidence: Identify the active view, bound fact and drawn sprite for each exposed consumer, with screenshot references. If the game hides a row or status entirely, record that observed behavior.

**R5-F5** · P2 · evidence_gap · blocks readiness — The resistance checks omit the installed bypass and provider-specific rule
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalEncounter.cs:179`; acceptance: TU-22, TU-23, TU-32
- Trigger: A qualifying caster turns resistant undead with a bypass feature, or the target carries a contextual CotW resistance.
- Expected: Initial and owned repeat saves apply the applicable resistance, and a legitimate caster bypass suppresses it only under its documented conditions.
- Actual: Both final resistance encounters grant ChannelResistance4 to the zombie and measure its +4. The installed extracts also identify SunDomainBaseFeature as a bypass and CotW components of type ContextSavingThrowBonusAgainstSpecificSpells. The records show membership for those paths without rolls exercising their conditional behavior.
- Why it blocks / does not: A repeat save could carry the ability identity yet lose the caster context required for a bypass or provider modifier. The existing +4 observations do not distinguish that failure.
- Requested correction: Exercise the installed Sun-domain bypass against a matched control and one applicable contextual resistance from the supported CotW profile.
- Requested evidence: For initial and repeat rolls, record the caster and source, save reason, pre-roll Will, die and total. Show the applicable modifier with the ordinary caster and its expected treatment with the bypass.

**R5-F6** · P2 · evidence_gap · blocks readiness — The installed census repeats the classification it is meant to verify
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalProbes.cs:359`; acceptance: TU-04, TU-18, TU-19
- Trigger: A supported undead receives its repeat-save policy solely from a broad family rule or the default-intelligent fallback.
- Expected: The supported inventory gives an independent basis for its family rules and exceptions, including the remaining ambiguous dread zombie cyclopes.
- Actual: FinalCensus records the result of invoking the product classifier. For CR10_DreadZombieCyclopFighter and CR11_DreadZombieCyclopFighter, both profiles report no identity markers and the existing mindless-family decision. Their fixture rationale repeats the generic family rule. The final record also counts 30 default-intelligent entries without resolving which supported identities have independent support for that result.
- Why it blocks / does not: Enumerating a classifier’s output cannot establish that it grants or suppresses repeat saves for the correct creatures. The enrolled mission specifically calls for re-examining the other identified dread zombie cyclopes.
- Requested correction: Reconcile the named cyclopes and ambiguous supported fallback entries with installed template, creature, ability or encounter evidence. Group identities that share a verified basis and keep the seven owner-settled decisions.
- Requested evidence: Provide a GUID-to-rationale inventory for the unresolved groups. Identify any genuine rule question explicitly. Existing installed records can supply this evidence without a cast for every creature.

**R5-F7** · P2 · defect · blocks readiness — The presentation probe certifies reuse after altering the shared character
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs:156`; acceptance: TU-36
- Trigger: The action UI step completes, or rejects its slot or selection precondition after preparing the main character.
- Expected: A reusable probe restores the character and pool it altered on every exit, or its non-restorable preparation ends at a declared fresh-process boundary.
- Actual: FinalPresentation adds four cleric levels to the existing main character, grants the channel and feat as needed, and fills the pool before checking the slot or installing cleanup. Cleanup fills the pool again and restores the slot. It leaves the character changes in place. CotW run 045002Z reports isolationRestored=true and then runs the encounter and wizard steps in that process.
- Why it blocks / does not: Subsequent probes can inherit an altered character after a reported clean boundary. The outer transaction did restore the installation and protected saves.
- Requested correction: Use an independently owned actor, restore and verify the original actor state, or run this preparation as a terminal step in its own process. Cover the early exits after preparation.
- Requested evidence: Show the character’s class, facts, pool and slot across a successful view and a rejected post-preparation check, or show that the next independent step starts in a fresh process from the intended fixture.

**R5-F8** · P2 · required_gap · blocks readiness — The final acceptance index omits the required per-item dispositions
- Location: `docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md:900`; acceptance: TU-36
- Trigger: The controller or owner uses the final implementation record to decide which required items passed.
- Expected: Each of TU-01 through TU-36 has a PASS, FAIL, BLOCKED or NOT RUN disposition, its precise candidate or run reference, and its limits. Rows may share evidence where it establishes the same result.
- Actual: The final index has only Rows and Coverage columns. Broad ranges describe coverage without the required explicit result and precise producer reference for each item or group. The opening source table still labels observed Hospitaler and Empyreal gameplay pending, while the final index presents other unresolved cases as covered.
- Why it blocks / does not: The handoff cannot reliably distinguish completed requirements from failed observations, partial evidence and work still due at this final checkpoint.
- Requested correction: Update the current acceptance index and source summary to reflect the actual results. Keep historical records and failed run verdicts identifiable under their original producers.
- Requested evidence: A reader can trace every acceptance ID to its status and supporting record, including the outcome of 040627Z and the narrower successful resistance reruns.

**R5-F9** · P2 · evidence_gap · blocks readiness — A full pool masks a refill during acquisition or menu rebuild
- Location: `tools/LoaderCompatHarness/TurnUndeadFinalProbes.cs:45`; acceptance: TU-11
- Trigger: A character spends a channel use before acquiring Turn Undead or rebuilding the action menu.
- Expected: Learning or relearning the feat and rebuilding its menu preserve an existing partly spent channel pool and yield one action per owned source.
- Actual: The acquisition check compares 6 uses before learning with 6 afterward on a full cleric pool. The menu fixture explicitly fills the pool before opening the menu. Either check could pass if acquiring the feat or rebuilding the menu refilled a partly spent pool. The separate save/load case does preserve a partly spent pool.
- Why it blocks / does not: The final index claims no acquisition refill, but the acquisition observation cannot detect one. A refill would grant additional daily channel uses.
- Requested correction: Use a partly spent pool across feat acquisition and a real menu rebuild. Account for ordinary level-up behavior if it independently changes the resource.
- Requested evidence: Record current and maximum uses before and after the transitions on the same source, along with the number of granted or displayed actions.

**R5-F10** · P2 · evidence_gap · blocks readiness — Immortality masks the destruction outcome in the mixed encounter
- Location: `tools/LoaderCompatHarness/TurnUndeadProbes.cs:463`; acceptance: TU-24
- Trigger: Turn affects a low-hit-point undead in the altered-HP fixture.
- Expected: A susceptible undead survives a Turn application without a destruction effect.
- Actual: Track retains Immortality on each spawned control. The final mixed encounter checks damage, healing and faction, but records no destruction request or mortality check independent of that protection.
- Why it blocks / does not: The native controls substantiate the HP and allegiance results. Their protection can mask the separate no-destruction requirement.
- Requested correction: Use a retained susceptible control if available, a disposable mortal undead isolated from unrelated attacks, or an observation that detects attempted destruction before fixture protection takes effect.
- Requested evidence: Identify the target, its susceptibility and failed Turn save, and its surviving native state immediately after application, or supply the equivalent destruction-event trace.

**R5-F11** · P3 · optional_polish · non-blocking — The art catalog understates the Turn identity count
- Location: `assets-source/original-icons/icon-catalog.json:10`; acceptance: TU-35
- Trigger: A maintainer uses the catalog to verify the extent of the Turn Undead registry addition.
- Expected: The catalog distinguishes the ten base identities from the authorized conditional CotW child.
- Actual: The catalog’s registryExtensionAuthorization says ten Turn identities were appended. Its own assignments, the blueprint manifest and the focused source-catalog test include eleven, with PaladinExtra.MenuChild as the conditional eleventh identity.
- Why it blocks / does not: The manifest and assignments agree on the actual identity. This discrepancy affects the explanatory metadata.
- Requested correction: Clarify the count and the later authorization for the optional paladin child in the catalog text.
- Requested evidence: The catalog description agrees with the eleven-symbol manifest tail.

#### Prior finding assessments

- **R4-F1** — `deferral_accepted` — The ordinary registration path still rereads the live packs immediately before invocation. In 025441Z the missing-Duration control completed one registration, stopped the next invocation and refused reuse. Its second, private-input validation could mask a future removal of the ordinary guard. That regression-coverage improvement remains optional and is accurately recorded.

#### Evidence assessment

- **Inspected:** Controller mission, applicable repository instructions, validation policy, review workflow, technical contract, acceptance matrix, art requirements, developer report, gate log and prior-findings ledger.; The feature diff and changed-file inventory, including registration, source grants, resource and DC construction, classification, saved flight state, CotW publication, manifests, art, focused tests, guarded recipes and native observers.; The 2.1.7b contract extracts, installed identity references, historical and final native records, evidence producers, final acceptance index, and supplied and exported artwork.
- **Executed verification:** Verified HEAD and the controller receipt and log hashes. The 4.3-second focused gate compiled production and passed 25 of 25 selected Turn Undead tests at the requested commit. The receipt SHA-256 is e57dc05a9dc84ffb7ebc2d649109bd3389c2e174705a771fd676a1dafd981c5b.; Traced the native records for the four source casts. The cleric, ordinary paladin, Hospitaler and Empyreal examples resolved DCs of 14, 15, 15 and 20 and spent 1, 2, 1 and 1 uses of their respective pools. Earlier accepted records cover the separate CotW paladin payment, allied undead, Selective Channel, real-time movement and minute expiry.; Verified the fresh-load observations in 043955Z. The named targets, caster, source, DC, partly spent pool and vanilla hotbar binding survived. Remaining effect time went from 57.16 to 57.11 seconds, and only the intelligent target made a subsequent owned save in the observed window.; Checked the corrected resistance observations in 045808Z and 045952Z and the retained natural-20 calculation from 043955Z. The two corrected runs used package SHA-256 4bcd9f4a3a7b12d2cef452270b528d998749728197d88a540565aac291d350ba. Only the implementation record and native evidence changed between that producer and the review commit.; All eleven final transaction records report registry restoration and unchanged owner installation and saves, including the failed runs. The rendered-view records identify the eligible 64-pixel feat sprite, the 128-pixel execution sprite, the eligible CotW submenu and the disabled empty hotbar slot.
- **Source inspection only:** The owned flight buff uses native Replace stacking and adds and removes Frightened. Source inspection establishes this design. The conflicting fear records leave its overlap behavior unresolved.; The installed resistance lists contain the Turn identities and the Sun-domain bypass. The final encounters exercised the ordinary +4 modifier in both profiles.; The two PNG exports match the supplied asset roles and expected dimensions. The checked-in code binds them to distinct feat and execution identities.
- **Required gaps:** Turn-based target movement, a meaningful opportunity-attack control, fear ownership across overlap and removal, and destruction evidence on a susceptible target.; Native menu discovery, eligibility, activation and pinning, the remaining rendered feat and status views, and acquisition or menu rebuild with a partly spent pool.; Conditional resistance bypass, the selected provider’s contextual resistance, and independent classification evidence for unresolved supported identities.; Accurate presentation-fixture isolation and an explicit final status and evidence reference for each acceptance item.
- **Limitations:** This was a read-only review. Build and game outcomes were assessed from the controller log and recorded native observations. The developer transcript points to the gate receipt.; The snapshot contains native view observations and screenshot hashes. The captured in-game screenshot files reside with the guarded lab receipts. Subjective visual acceptance remains with the owner.

#### Summary

- **Delivered behavior:** The candidate implements a selectable Turn Undead feat with four native channel sources, separate resource accounting, intelligent-only recovery, a supported CotW submenu and two distinct supplied icons. Native records demonstrate real-time flight and expiry, source-specific casts, ordinary resistance, selective targeting, and persistence of owned effects through a fresh load.
- **Scope reviewed:** Final review of the complete Turn Undead feature, supported vanilla and CotW integrations, art, guarded native evidence, prior disposition and owner handoff at commit 906fc208e31a42acced56c37e1d54448aa399a08.
- **Pending later-phase work:** none
- **Unresolved questions:** What removed the independent wizard fear in vanilla run 040627Z?; Which installed creature or template evidence establishes the classifications of the remaining ambiguous supported undead?
- **Remaining owner review:** Judge the two supplied images in their completed in-game contexts and decide final acceptance of draft PR #230 after the technical findings are resolved.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a22ad6-5f0e-7bb0-8c6f-81e4bfe95b66`, duration 1280.2s, response sha256 `c1bc1f747a346df55ba1831c824cb20b56fcd0fabf746137a70c4b8573f91200`, request `kmg-codex-turn-undead-20261129123832-cc13-r05-815448`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "906fc208e31a42acced56c37e1d54448aa399a08",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the native records establish the four source costs and DCs, real-time flight, and mid-effect save/load. Final readiness still depends on observing turn-based flight, resolving a failed fear-preservation case, and exercising the player-facing action route. The presentation fixture also reports restored isolation after changing the shared character.\n\n## Continuation for Codex\n\nAddress the findings with the smallest affected fixtures. Start with the retained fear and creature records. Use the guarded game copy where the missing observation requires native execution. A single UI session can cover acquisition with a partly spent pool, the learned feat, menu eligibility, and pinning. Verify the presentation fixture\u2019s cleanup or give its character changes a fresh-process boundary before relying on later steps. Preserve the original run verdicts and producer identities, then give each acceptance row an explicit status and evidence reference. Keep the existing four-source scope, the supported CotW paladin payment route, and the draft PR. The focused gate and protected-save and installation rules continue to apply.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified HEAD and the controller receipt and log hashes. The 4.3-second focused gate compiled production and passed 25 of 25 selected Turn Undead tests at the requested commit. The receipt SHA-256 is e57dc05a9dc84ffb7ebc2d649109bd3389c2e174705a771fd676a1dafd981c5b.",
      "Traced the native records for the four source casts. The cleric, ordinary paladin, Hospitaler and Empyreal examples resolved DCs of 14, 15, 15 and 20 and spent 1, 2, 1 and 1 uses of their respective pools. Earlier accepted records cover the separate CotW paladin payment, allied undead, Selective Channel, real-time movement and minute expiry.",
      "Verified the fresh-load observations in 043955Z. The named targets, caster, source, DC, partly spent pool and vanilla hotbar binding survived. Remaining effect time went from 57.16 to 57.11 seconds, and only the intelligent target made a subsequent owned save in the observed window.",
      "Checked the corrected resistance observations in 045808Z and 045952Z and the retained natural-20 calculation from 043955Z. The two corrected runs used package SHA-256 4bcd9f4a3a7b12d2cef452270b528d998749728197d88a540565aac291d350ba. Only the implementation record and native evidence changed between that producer and the review commit.",
      "All eleven final transaction records report registry restoration and unchanged owner installation and saves, including the failed runs. The rendered-view records identify the eligible 64-pixel feat sprite, the 128-pixel execution sprite, the eligible CotW submenu and the disabled empty hotbar slot."
    ],
    "inspected": [
      "Controller mission, applicable repository instructions, validation policy, review workflow, technical contract, acceptance matrix, art requirements, developer report, gate log and prior-findings ledger.",
      "The feature diff and changed-file inventory, including registration, source grants, resource and DC construction, classification, saved flight state, CotW publication, manifests, art, focused tests, guarded recipes and native observers.",
      "The 2.1.7b contract extracts, installed identity references, historical and final native records, evidence producers, final acceptance index, and supplied and exported artwork."
    ],
    "limitations": [
      "This was a read-only review. Build and game outcomes were assessed from the controller log and recorded native observations. The developer transcript points to the gate receipt.",
      "The snapshot contains native view observations and screenshot hashes. The captured in-game screenshot files reside with the guarded lab receipts. Subjective visual acceptance remains with the owner."
    ],
    "required_gaps": [
      "Turn-based target movement, a meaningful opportunity-attack control, fear ownership across overlap and removal, and destruction evidence on a susceptible target.",
      "Native menu discovery, eligibility, activation and pinning, the remaining rendered feat and status views, and acquisition or menu rebuild with a partly spent pool.",
      "Conditional resistance bypass, the selected provider\u2019s contextual resistance, and independent classification evidence for unresolved supported identities.",
      "Accurate presentation-fixture isolation and an explicit final status and evidence reference for each acceptance item."
    ],
    "source_inspection_only": [
      "The owned flight buff uses native Replace stacking and adds and removes Frightened. Source inspection establishes this design. The conflicting fear records leave its overlap behavior unresolved.",
      "The installed resistance lists contain the Turn identities and the Sun-domain bypass. The final encounters exercised the ordinary +4 modifier in both profiles.",
      "The two PNG exports match the supplied asset roles and expected dimensions. The checked-in code binds them to distinct feat and execution identities."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "TU-13",
        "TU-17",
        "TU-19"
      ],
      "actual": "In 043955Z the cleric spent one use and six seconds of standard-action cooldown. The zombie failed two saves six game seconds apart. The observer ended the cleric\u2019s turn and stopped at the recovery save. It recorded no target movement or action during the zombie\u2019s turn. The zero opportunity attacks also have no recorded threatening opponent at activation.",
      "blocking_rationale": "The turn-based check can pass while the target stands still for its entire turn. Actual flight in both combat modes is an explicit final requirement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A failed save produces observable native fleeing behavior during the affected unit\u2019s turn. The opportunity-attack observation establishes that an opponent could threaten the caster.",
      "id": "R5-F1",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalEncounter.cs",
        "line": 132
      },
      "priority": "P1",
      "requested_correction": "Observe the affected turn with a visible enemy and a traversable route. For the opportunity-attack check, establish native threat at cast time or supply the applicable engine decision for a threatened caster.",
      "requested_evidence": "Record the target identity, failed save, current actor, native movement or fleeing command, and change in distance from the threat. Retain the existing caster expenditure and recovery observations.",
      "title": "The turn-based encounter ends before observing the target flee",
      "trigger": "The turn-based zombie fails its initial save and retains the owned flight effect."
    },
    {
      "acceptance_ids": [
        "TU-26"
      ],
      "actual": "CotW run 040331Z retained the separate wizard fear. Vanilla run 040627Z recorded otherFearBefore=true, a successful Turn save at DC 16, otherFearFactRetained=false and Frightened=false. The later 041255Z case began without the separate fear. The final acceptance index cites the successful row and the stacking implementation.",
      "blocking_rationale": "The vanilla loss has no established cause. The record also leaves open what happens to independent fear when an active Turn effect recovers, expires or is replaced.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A successful new save preserves an existing fear. Removing the owned Turn effect preserves an independent fear that is still in force. Overlapping Turn applications follow the documented replacement rule.",
      "id": "R5-F2",
      "location": {
        "file": "docs/evidence/turn-undead/final-native-observations.json",
        "line": 1317
      },
      "priority": "P1",
      "requested_correction": "Determine why the original fact disappeared in 040627Z. Use retained events where sufficient, then exercise any unresolved overlap or removal case with distinguishable facts and casters.",
      "requested_evidence": "Identify each fact, caster, save and removal or expiry time. Show an independent fear surviving owned recovery or expiry while its own lifetime remains, and show which caster and DC govern after two failed Turn applications.",
      "title": "A retained vanilla run lost the pre-existing fear",
      "trigger": "An already frightened undead saves against a new Turn, or an active Turn application ends while another fear is present."
    },
    {
      "acceptance_ids": [
        "TU-21",
        "TU-27",
        "TU-28",
        "TU-29"
      ],
      "actual": "The probe opens the real CotW submenu and finds the child, then closes it and writes a constructed AbilityData directly into UISettings.SetSlot. The vanilla probe also injects its slot. Casts use UnitUseAbility directly. The fresh-load record covers the injected vanilla direct action. The tooltip record identifies the blueprint, while a retained multiclass example has a calculated preview of 16 and a rolled DC of 15.",
      "blocking_rationale": "A missing vanilla palette entry, a child visible to an ineligible channeler, or a drag or click that loses the CotW source could all escape the current checks.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A player can discover the vanilla action, see the CotW child only when eligible, activate it through the native menu, and pin an executable source-specific action that survives a fresh load.",
      "id": "R5-F3",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs",
        "line": 220
      },
      "priority": "P1",
      "requested_correction": "Exercise the player-facing palette, menu activation and pinning handlers. Inspect the displayed tooltip in a case where preview and rolled DC differ, recording whether the view exposes a number or the source formula.",
      "requested_evidence": "Show vanilla discovery, CotW child presence before and after feat eligibility, the source and debit from a UI-initiated cast, and the persisted identity and usability of a natively pinned CotW child after reload.",
      "title": "Direct slot writes bypass the discovery, activation and pinning paths",
      "trigger": "A player opens the abilities palette or channel submenu and pins or activates Turn Undead."
    },
    {
      "acceptance_ids": [
        "TU-05",
        "TU-06",
        "TU-35"
      ],
      "actual": "FinalFeatPresentation captures the eligible level-up row and cancels the screen. The negative controls read selection eligibility from the controller. The final view records cover the eligible row, submenu, tooltip and empty hotbar, with no rendered learned character-sheet fact, unavailable selection view or affected-unit status view.",
      "blocking_rationale": "The art appendix explicitly requires these native presentation checks. The sprite on one consumer cannot establish what the other views render.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The supplied feat art appears on the learned character-sheet fact, the unavailable selection state is observed, and any visible Turned status uses the intended native presentation.",
      "id": "R5-F4",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs",
        "line": 139
      },
      "priority": "P2",
      "requested_correction": "Complete the native presentation observations for an ineligible character, a character who has learned the feat, and an affected unit. Keep the existing two supplied images and the intentional native status icon.",
      "requested_evidence": "Identify the active view, bound fact and drawn sprite for each exposed consumer, with screenshot references. If the game hides a row or status entirely, record that observed behavior.",
      "title": "The learned feat and remaining required UI states lack rendered evidence",
      "trigger": "The player inspects an unavailable feat, opens the character sheet after learning it, or inspects a turned unit."
    },
    {
      "acceptance_ids": [
        "TU-22",
        "TU-23",
        "TU-32"
      ],
      "actual": "Both final resistance encounters grant ChannelResistance4 to the zombie and measure its +4. The installed extracts also identify SunDomainBaseFeature as a bypass and CotW components of type ContextSavingThrowBonusAgainstSpecificSpells. The records show membership for those paths without rolls exercising their conditional behavior.",
      "blocking_rationale": "A repeat save could carry the ability identity yet lose the caster context required for a bypass or provider modifier. The existing +4 observations do not distinguish that failure.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Initial and owned repeat saves apply the applicable resistance, and a legitimate caster bypass suppresses it only under its documented conditions.",
      "id": "R5-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalEncounter.cs",
        "line": 179
      },
      "priority": "P2",
      "requested_correction": "Exercise the installed Sun-domain bypass against a matched control and one applicable contextual resistance from the supported CotW profile.",
      "requested_evidence": "For initial and repeat rolls, record the caster and source, save reason, pre-roll Will, die and total. Show the applicable modifier with the ordinary caster and its expected treatment with the bypass.",
      "title": "The resistance checks omit the installed bypass and provider-specific rule",
      "trigger": "A qualifying caster turns resistant undead with a bypass feature, or the target carries a contextual CotW resistance."
    },
    {
      "acceptance_ids": [
        "TU-04",
        "TU-18",
        "TU-19"
      ],
      "actual": "FinalCensus records the result of invoking the product classifier. For CR10_DreadZombieCyclopFighter and CR11_DreadZombieCyclopFighter, both profiles report no identity markers and the existing mindless-family decision. Their fixture rationale repeats the generic family rule. The final record also counts 30 default-intelligent entries without resolving which supported identities have independent support for that result.",
      "blocking_rationale": "Enumerating a classifier\u2019s output cannot establish that it grants or suppresses repeat saves for the correct creatures. The enrolled mission specifically calls for re-examining the other identified dread zombie cyclopes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The supported inventory gives an independent basis for its family rules and exceptions, including the remaining ambiguous dread zombie cyclopes.",
      "id": "R5-F6",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalProbes.cs",
        "line": 359
      },
      "priority": "P2",
      "requested_correction": "Reconcile the named cyclopes and ambiguous supported fallback entries with installed template, creature, ability or encounter evidence. Group identities that share a verified basis and keep the seven owner-settled decisions.",
      "requested_evidence": "Provide a GUID-to-rationale inventory for the unresolved groups. Identify any genuine rule question explicitly. Existing installed records can supply this evidence without a cast for every creature.",
      "title": "The installed census repeats the classification it is meant to verify",
      "trigger": "A supported undead receives its repeat-save policy solely from a broad family rule or the default-intelligent fallback."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "FinalPresentation adds four cleric levels to the existing main character, grants the channel and feat as needed, and fills the pool before checking the slot or installing cleanup. Cleanup fills the pool again and restores the slot. It leaves the character changes in place. CotW run 045002Z reports isolationRestored=true and then runs the encounter and wizard steps in that process.",
      "blocking_rationale": "Subsequent probes can inherit an altered character after a reported clean boundary. The outer transaction did restore the installation and protected saves.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A reusable probe restores the character and pool it altered on every exit, or its non-restorable preparation ends at a declared fresh-process boundary.",
      "id": "R5-F7",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalPresentation.cs",
        "line": 156
      },
      "priority": "P2",
      "requested_correction": "Use an independently owned actor, restore and verify the original actor state, or run this preparation as a terminal step in its own process. Cover the early exits after preparation.",
      "requested_evidence": "Show the character\u2019s class, facts, pool and slot across a successful view and a rejected post-preparation check, or show that the next independent step starts in a fresh process from the intended fixture.",
      "title": "The presentation probe certifies reuse after altering the shared character",
      "trigger": "The action UI step completes, or rejects its slot or selection precondition after preparing the main character."
    },
    {
      "acceptance_ids": [
        "TU-36"
      ],
      "actual": "The final index has only Rows and Coverage columns. Broad ranges describe coverage without the required explicit result and precise producer reference for each item or group. The opening source table still labels observed Hospitaler and Empyreal gameplay pending, while the final index presents other unresolved cases as covered.",
      "blocking_rationale": "The handoff cannot reliably distinguish completed requirements from failed observations, partial evidence and work still due at this final checkpoint.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Each of TU-01 through TU-36 has a PASS, FAIL, BLOCKED or NOT RUN disposition, its precise candidate or run reference, and its limits. Rows may share evidence where it establishes the same result.",
      "id": "R5-F8",
      "location": {
        "file": "docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md",
        "line": 900
      },
      "priority": "P2",
      "requested_correction": "Update the current acceptance index and source summary to reflect the actual results. Keep historical records and failed run verdicts identifiable under their original producers.",
      "requested_evidence": "A reader can trace every acceptance ID to its status and supporting record, including the outcome of 040627Z and the narrower successful resistance reruns.",
      "title": "The final acceptance index omits the required per-item dispositions",
      "trigger": "The controller or owner uses the final implementation record to decide which required items passed."
    },
    {
      "acceptance_ids": [
        "TU-11"
      ],
      "actual": "The acquisition check compares 6 uses before learning with 6 afterward on a full cleric pool. The menu fixture explicitly fills the pool before opening the menu. Either check could pass if acquiring the feat or rebuilding the menu refilled a partly spent pool. The separate save/load case does preserve a partly spent pool.",
      "blocking_rationale": "The final index claims no acquisition refill, but the acquisition observation cannot detect one. A refill would grant additional daily channel uses.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Learning or relearning the feat and rebuilding its menu preserve an existing partly spent channel pool and yield one action per owned source.",
      "id": "R5-F9",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadFinalProbes.cs",
        "line": 45
      },
      "priority": "P2",
      "requested_correction": "Use a partly spent pool across feat acquisition and a real menu rebuild. Account for ordinary level-up behavior if it independently changes the resource.",
      "requested_evidence": "Record current and maximum uses before and after the transitions on the same source, along with the number of granted or displayed actions.",
      "title": "A full pool masks a refill during acquisition or menu rebuild",
      "trigger": "A character spends a channel use before acquiring Turn Undead or rebuilding the action menu."
    },
    {
      "acceptance_ids": [
        "TU-24"
      ],
      "actual": "Track retains Immortality on each spawned control. The final mixed encounter checks damage, healing and faction, but records no destruction request or mortality check independent of that protection.",
      "blocking_rationale": "The native controls substantiate the HP and allegiance results. Their protection can mask the separate no-destruction requirement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A susceptible undead survives a Turn application without a destruction effect.",
      "id": "R5-F10",
      "location": {
        "file": "tools/LoaderCompatHarness/TurnUndeadProbes.cs",
        "line": 463
      },
      "priority": "P2",
      "requested_correction": "Use a retained susceptible control if available, a disposable mortal undead isolated from unrelated attacks, or an observation that detects attempted destruction before fixture protection takes effect.",
      "requested_evidence": "Identify the target, its susceptibility and failed Turn save, and its surviving native state immediately after application, or supply the equivalent destruction-event trace.",
      "title": "Immortality masks the destruction outcome in the mixed encounter",
      "trigger": "Turn affects a low-hit-point undead in the altered-HP fixture."
    },
    {
      "acceptance_ids": [
        "TU-35"
      ],
      "actual": "The catalog\u2019s registryExtensionAuthorization says ten Turn identities were appended. Its own assignments, the blueprint manifest and the focused source-catalog test include eleven, with PaladinExtra.MenuChild as the conditional eleventh identity.",
      "blocking_rationale": "The manifest and assignments agree on the actual identity. This discrepancy affects the explanatory metadata.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The catalog distinguishes the ten base identities from the authorized conditional CotW child.",
      "id": "R5-F11",
      "location": {
        "file": "assets-source/original-icons/icon-catalog.json",
        "line": 10
      },
      "priority": "P3",
      "requested_correction": "Clarify the count and the later authorization for the optional paladin child in the catalog text.",
      "requested_evidence": "The catalog description agrees with the eleven-symbol manifest tail.",
      "title": "The art catalog understates the Turn identity count",
      "trigger": "A maintainer uses the catalog to verify the extent of the Turn Undead registry addition."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "deferral_accepted",
      "finding_id": "R4-F1",
      "rationale": "The ordinary registration path still rereads the live packs immediately before invocation. In 025441Z the missing-Duration control completed one registration, stopped the next invocation and refused reuse. Its second, private-input validation could mask a future removal of the ordinary guard. That regression-coverage improvement remains optional and is accurately recorded."
    }
  ],
  "request_id": "kmg-codex-turn-undead-20261129123832-cc13-r05-815448",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements a selectable Turn Undead feat with four native channel sources, separate resource accounting, intelligent-only recovery, a supported CotW submenu and two distinct supplied icons. Native records demonstrate real-time flight and expiry, source-specific casts, ordinary resistance, selective targeting, and persistence of owned effects through a fresh load.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the two supplied images in their completed in-game contexts and decide final acceptance of draft PR #230 after the technical findings are resolved."
    ],
    "scope_reviewed": "Final review of the complete Turn Undead feature, supported vanilla and CotW integrations, art, guarded native evidence, prior disposition and owner handoff at commit 906fc208e31a42acced56c37e1d54448aa399a08.",
    "unresolved_questions": [
      "What removed the independent wizard fear in vanilla run 040627Z?",
      "Which installed creature or template evidence establishes the classifications of the remaining ambiguous supported undead?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
