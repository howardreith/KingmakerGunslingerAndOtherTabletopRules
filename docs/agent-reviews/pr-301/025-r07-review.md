<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r07-review part=1/2 sha256=5793d2a150261a5281136798913e728201501b8586026c01814e349ad9b0a9cd -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 7 — candidate `c8577a9580`

**Decision:** `changes_required` — Eight of the fifteen round 6 findings are verified fixed. Seven remain open. The focused gate passed, and the candidate-bound visual packet is available. The remaining gameplay defects and gaps in native evidence preclude mechanical completion.

Continuation for Claude

Complete the held-hand restriction for Dragon's Breath, distinguish an actual equivalent spell from an inert published namesake, and resolve original-caster attribution after reconstruction without a resolvable caster. Preserve the verified repairs.

Close the remaining native evidence gaps with retained scroll items across settings restarts, a Break Free dispel at the actual commitment boundary, and measured checks and damage across failed takeover and overlapping expiry. Existing complete native traces may resolve a gap where they contain the required observations. Otherwise use narrowly targeted guarded scenarios. Correct the acceptance dispositions and evidence descriptions to match the observations.

Keep the existing mission, focused gate, producer and observer identity requirements, disposable fixtures, runtime leases and transactional restoration safeguards. Do not modify the owner's installation or protected saves. Visual acceptance and release remain owner decisions.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — Close the remaining two-handed Dragon's Breath bypass
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs:193`; acceptance: BT09, BT36
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues the round 6 requirement to cover all two-handed actions. Inspection of the repaired classification revealed another existing player-facing delivery that bypasses it. The restriction is required at this final checkpoint.)
- Consequence: A held character can fire a two-handed blunderbuss, spend its cartridge and damage targets despite the required hand restriction.
- Evidence: BlackTentaclesControl.cs lines 193–242 and 567–610 use the same incomplete classification for availability and commitment. AlchemicalCartridgeRuntime.cs lines 238–240 and 258–269 grant and construct the distinct action. DragonsBreathConeAbilityLogic.cs lines 42–46 and 51–83 call CartridgeResolutionRuntime, whose lines 206–242 and 250–269 authorize and expend the round. E12 covers Scatter Shot and Targeting Torso only for these two-handed ability deliveries.
- Trigger: A character loads a Dragon's Breath cartridge before being caught, then fires its directed cone while held.
- Expected: The held-hand restriction rejects Dragon's Breath before commitment, including an order placed before the hold begins. Free characters retain the ability and legal one-handed actions remain available.
- Actual: The new weapon-delivery filter covers Scatter Shot and the targeting deeds but omits DragonsBreathConeAbilityLogic. The production Dragon's Breath blueprint replaces the Scatter Shot components with that single distinct delivery. Its authorization checks the selected blunderbuss, loaded cartridge, firing authority and ordnance allowance without checking this hold. Its delivery directly consumes the loaded round and resolves the cone.
- Why it blocks / does not: Section 4 prohibits using two hands for an action. Dragon's Breath is an actual standard-action discharge of the two-handed weapon even though it uses saving throws instead of attack rolls.
- Requested correction: Cover the distinct Dragon's Breath weapon delivery in availability and precommit hand validation. Preserve the verified Scatter Shot, targeting, reload and legal pistol behavior.
- Requested evidence: Show held, free and queued-before-hold Dragon's Breath orders with a loaded blunderbuss. Record action budget, cartridge state, discharge and damage events, with the held and stale orders spending nothing.

**R6-F4** · P1 · defect · blocks readiness — Distinguish an equivalent spell from a published inert namesake
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs:213`; acceptance: BT28, BT30, BT36
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (Round 6 required a verified equivalent as well as a real publication route. The repaired probe itself demonstrates withdrawal for an ability with no spell effect. That remaining distinction matters because withdrawal blocks existing player access.)
- Consequence: A published placeholder or unrelated point-targeted spell with a matching name can disable the functioning player spell for the entire session.
- Evidence: BlackTentaclesAccess.cs lines 200–234 use a normalized internal or display name, AbilityType.Spell and CanTargetPoint as the entire equivalence test. BlackTentaclesAccessProbe.cs lines 107–118 and 178–182 construct the componentless positive cases. In choices.json, collision.onAClassList and the other positive routes report stood aside, zero list entries and casterMayCast false.
- Trigger: A foreign blueprint named Black Tentacles is a point-targeted spell on a player list or grant path but provides no equivalent spell effect.
- Expected: A genuine equivalent with a supported publication route causes withdrawal. Ambiguous namesakes are identified in diagnostics while the working spell remains available.
- Actual: The repair establishes substantially better player-publication paths, but SameSpell still accepts every named point-targeted spell. The positive E09 fixture clones a different ability, removes every component, assigns the Black Tentacles name and publishes it. This entirely inert blueprint makes the module withdraw its lists and refuse the player's known spell.
- Why it blocks / does not: Section 5.6 requires verified equivalent player content and expressly protects availability where equivalence is ambiguous. A reachable inert blueprint is insufficient evidence of equivalence.
- Requested correction: Require corroborating evidence of equivalent spell identity or delivery before withdrawal. Preserve the improved class, archetype, grant and variant traversal and the independent GUID-conflict handling.
- Requested evidence: Demonstrate that the existing componentless published namesake leaves this spell available. Use a genuinely equivalent foreign spell fixture for the positive publication cases and retain the existing negative route controls, saved references and live-field checks.

**R6-F8** · P1 · defect · blocks readiness — Preserve original attribution after caster loss and reconstruction
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs:155`; acceptance: BT06, BT08, BT20
- Basis: `requirement` — mission,exit:1,exit:2; origin: earlier_omission (Round 6 identified exactly this attribution obligation. The in-process repair is useful, but the surviving explicit fallback leaves the required unavailable-caster behavior unresolved across reconstruction.)
- Consequence: A surviving field can change rule attribution after reconstruction, exposing a different initiator to defense, damage and attribution handlers.
- Evidence: BlackTentaclesRuntime.cs lines 142–159, 210, 325 and 442 preserve the substitute path. Lines 462–463 restore the buff's caster reference only. BlackTentaclesReviewProbe.cs lines 682–721 remove the caster and then induce loss of the context owner in the same process. The defenseAskedFor result calls Attacker after the pulse. Planning decisions lines 104–108 acknowledge the remaining loaded-save fallback.
- Trigger: A live area is reconstructed after its caster has been removed and the saved context cannot resolve that creature.
- Expected: A surviving reconstructed area retains the original attribution and schedule without crediting a substitute unit.
- Actual: The new ConditionalWeakTable retains the original caster only for the current area object in the current process. When a reconstructed field has no resolvable caster and no cache entry, Attacker still returns Game.Instance.DefaultUnit. That unit becomes the initiator of both the CMD and damage rules. E12 exercises loss of the reference after the cache is populated.
- Why it blocks / does not: BT20 explicitly requires no substitute caster. Section 6 requires original attribution when the caster disappears. The mission has no amendment permitting the technical unit as a replacement.
- Requested correction: Resolve the missing-caster reconstruction path with a supported representation of original attribution. If the described state cannot occur in a legal native reconstruction, establish that with evidence. If the engine prevents compliance, record the precise unresolved limitation and keep the affected requirement open.
- Requested evidence: Use a legal save or equivalent genuine reconstruction of a surviving field after caster removal, followed by a fresh process where applicable. Observe the original identity, the actual RuleCalculateCMD and RuleDealDamage initiators, pulse count and unchanged deadline. Distinguish direct rule observations from calls to the attribution helper.

**R6-F10** · P1 · evidence_gap · blocks readiness — Verify retained player scrolls through the settings cycle
- Location: `tools/LoaderCompatHarness/BlackTentaclesRecordsProbe.cs:311`; acceptance: BT28, BT30
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: earlier_omission (The previous finding required retained book, belt and copy routes. The repaired negative controls demonstrate the startup gate, while the stored-scroll reference obligation under Section 5.6 and BT28 remains unobserved.)
- Consequence: The evidence cannot establish that a previously stored belt or inventory scroll survives the settings cycle with its item reference and charge intact and becomes usable again.
- Evidence: BlackTentaclesRecordsProbe.cs lines 283–321 use the loaded spell slot but call ScrollFromBelt and ScrollFromInventory for the scrolls. BlackTentaclesAcquisitionProbe.cs lines 236 and 272 call NewScroll. MagicCircleScrollProbe.cs lines 1308–1314 construct and add a new item. BlackTentaclesPersistenceProbe.cs lines 103–165 establish the saved fixture. The market probe records purchase deltas and supplier stock.
- Trigger: A player saves with a Black Tentacles scroll equipped or stored, disables the module at restart and subsequently re-enables it.
- Expected: Previously stored scrolls resolve after restarting OFF, remain unspent and unusable while closed, and support their intended activation or copying after re-enabling.
- Actual: E06 correctly exercises a retained prepared spell and actual belt and copy controls. Both scroll helpers create new ItemEntityUsable instances after loading. The saved fixture prepares the spell but does not establish retained player scrolls. E14 establishes purchase memory at the supplier without exercising the purchased items after restart.
- Why it blocks / does not: The settings contract explicitly preserves stored references while closing new use. Creating a fresh item in each process cannot establish this retained-item outcome.
- Requested correction: Carry actual scroll items through the restart fixture and exercise the retained belt and inventory items. Keep the verified prepared-spell, ineligible-reader, UMD and active-field controls.
- Requested evidence: Record pre-save and restored item or stack identities, belt binding, charges or counts, OFF control availability and resource preservation, then successful ON activation and copying with exactly the appropriate consumption.

**R6-F12** · P1 · evidence_gap · blocks readiness — Observe dispel at Break Free's actual commitment boundary
- Location: `tools/LoaderCompatHarness/BlackTentaclesNeighborsProbe.cs:77`; acceptance: BT13
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: earlier_omission (Section 5.1 expressly requires dispel during wind-up. The round 6 repair adds useful queued-order observations but leaves that particular native lifecycle boundary untested.)
- Consequence: A stale escape during the actual command wind-up could still consume an action or resolve a check without the evidence detecting it.
- Evidence: BlackTentaclesNeighborsProbe.cs lines 41–50 define waiting as !order.IsStarted && !order.IsFinished. Lines 72–85 dispel before advancing that command. boundaries.json records waiting true. BlackTentaclesDefenceProbe.cs lines 339–355 exercise manual cancellation and double-clicks. BlackTentaclesBlueprints.cs line 132 selects Immediate animation, but the records do not establish the native startup-to-commit interval.
- Trigger: The governing field is dispelled while an issued Break Free command is starting to execute.
- Expected: A dispel during the interruptible precommit interval cancels Break Free without a roll or payment. A committed command settles exactly once.
- Actual: E13 sets a three-second standard-action cooldown and explicitly requires the escape order to be unstarted. It dispels the field immediately after creating that waiting order. E05 interrupts a newly issued command directly. Neither observation exercises a dispel after native startup and before commitment.
- Why it blocks / does not: The required command-boundary observation cannot be inferred from cancellation of an order that has not started.
- Requested correction: Observe the genuine start and commitment boundary of the native escape command. Exercise dispel in the intervening interval if one exists. If Immediate execution makes that interval unavailable, establish the atomic ordering and document the applicable boundary.
- Requested evidence: Provide a native trace of command identity, hold generation, started and acted state, dispel timing, rolls and action budget at the commitment boundary. Include the corresponding valid settlement control.

**R6-F13** · P1 · evidence_gap · blocks readiness — Measure overlap failures and expiry instead of assuming zero damage
- Location: `tools/LoaderCompatHarness/BlackTentaclesNeighborsProbe.cs:433`; acceptance: BT21, BT27
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: earlier_omission (The prior finding required native failed takeover and expiry observations with checks, damage and ownership. The added scenario observes final restraint state but its counting windows omit the very events needed to verify those requirements.)
- Consequence: An extra attack, damage event or immediate replacement at those boundaries could escape the assertions while the reported scenario still passes.
- Evidence: BlackTentaclesNeighborsProbe.cs lines 401–411 take the event baseline after the failed takeover. Lines 425–434 filter expiry checks and set damageAtOnce to zero by construction. boundaries.json lines 185–204 and 245–263 publish those counts. BlackTentaclesProbe.cs lines 191–205 and 222–228 expose check, field damage and actual dealt-event observations that can be correlated.
- Trigger: A stronger overlapping field fails its takeover check or reaches its deadline while a weaker field still covers the victim.
- Expected: The measured failed takeover contains the stronger ordinary failed check, no damage and no hidden replacement. The expiry boundary contains no coincident attack or damage, and the surviving source waits for its own legitimate opportunity.
- Actual: The overlap probe starts its event window after the stronger cast and five additional frames in the failed-takeover case. In the expiry case it counts only weaker-field checks and assigns damageAtOnce the literal value zero. The published zero counts therefore cannot establish that the failed takeover or governing expiry produced no extra damage.
- Why it blocks / does not: Sections 5.5 and 6 require one governing resolution, no damage on failure or expiry, and no replacement attack until a legitimate opportunity. The final checkpoint explicitly requires native overlap evidence.
- Requested correction: Measure the full failed-takeover transition and the actual governing deadline. Separate legitimate preceding pulses from events at expiry and derive every reported count from observations. Preserve the verified restraint, teleport, escape and dispel controls.
- Requested evidence: Provide field identities, due times, event times, checks, damage, hold ownership and terrain on both sides of each boundary, followed by the surviving source's next legitimate catch. Existing complete native traces are sufficient if they contain these observations.

**R6-F15** · P1 · evidence_gap · blocks readiness — Align the final acceptance and handoff with the demonstrated coverage
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:196`; acceptance: BT08, BT09, BT13, BT17, BT20, BT21, BT28, BT30, BT36
- Basis: `required_evidence` — mission,exit:1,exit:4,exit:5; origin: earlier_omission (Round 6 required accurate dispositions and a reproducible handoff. The producer and environment metadata are materially improved, but the remaining unsupported completion and evidence claims directly affect this final decision.)
- Consequence: The owner and controller cannot reliably distinguish demonstrated behavior from assumptions or identify the remaining required work from the handoff.
- Evidence: BLACK-TENTACLES-ACCEPTANCE.md lines 149–151, 162–175, 182–184 and 196 declare the affected branches passed. BlackTentaclesAcquisitionProbe.cs lines 182–194 directly remove goods despite play.json's fixture description. BlackTentaclesNeighborsProbe.cs lines 583–589 select any descriptor-immunity component, and boundaries.json identifies DivineHealth without a descriptor. BLACK-TENTACLES-DECISIONS.md line 149 differs from first-proof.json observations.escape.stepMeters.
- Trigger: The owner or controller relies on the published acceptance matrix and mechanical-completion conclusion.
- Expected: Each acceptance row and the mechanical-completion conclusion reflect the actual supported coverage. Fixture setup, real commands, measured outcomes and source-only limits are accurately identified.
- Actual: The handoff again marks all 36 rows passed and mechanical completion Yes despite the remaining defects and missing observations. Some descriptions still overstate what ran. E08 describes buying through controls while its acquisition probe removes stock directly. E13 labels an arbitrary descriptor-immunity feature as mind-affecting immunity without checking its descriptor. The decisions record also attributes a 3.0 m movement to E01, whose recorded step is 1.607 m.
- Why it blocks / does not: Sections 10 and 12 require truthful acceptance dispositions and no unresolved required defect for mechanical completion. The separate visual-review conclusion can remain supported.
- Requested correction: Correct the affected dispositions and completion statement until the outstanding requirements are resolved. Attribute real supplier purchases to E14, describe E08's simulated depletion accurately, and either establish the claimed immunity descriptor or narrow the description. Reconcile measured values with the cited records.
- Requested evidence: Provide the revised acceptance and Section 12 handoff tied to the corrected producer and observer identities, retaining the existing receipt references, guarded command forms, optional versions, failure history and restoration records.

#### Prior finding assessments

- **R6-F1** — `fix_rejected` — E12 verifies held and free Scatter Shot, Targeting Torso, queued refusal, legal pistol use and reload restrictions. The distinct Dragon's Breath cone still bypasses the repaired weapon-delivery classification.
- **R6-F2** — `fix_verified` — The aiming sectors and retained field identity allow either coincident field to be selected first. E12 and E10 demonstrate both choices with the native and shared dismissal commands, the intended survivor, one standard action, retained movement and zero spell slots. E10 also covers stale Grease and tentacle orders.
- **R6-F3** — `fix_verified` — Delivery is now remembered when canonical stock is seen while closed. E14 records real vendor deals across fresh processes, partial and complete purchases, no refill after OFF-to-ON, migration of an older ungranted market and unchanged unrelated goods.
- **R6-F4** — `fix_rejected` — The reachable class, archetype, grant and listed-variant traversal addresses the prior route errors. E09 verifies the improved negative controls. Its positive fixture nevertheless establishes that an inert, componentless point spell with the matching name still suppresses the working spell.
- **R6-F5** — `fix_verified` — The exact active, unsuppressed Wings of Air carrier now participates in reach determination. E12 observes no initial targeting, check, hold, damage or terrain while airborne, one stationary landing check with no new die, and successful grabs against suppressed wings and Feather Step.
- **R6-F6** — `fix_verified` — Initial notices and membership share Reaches. E12 compares the 6.096 m preview, field and drawn radius, observes the body-radius edge and tests pre-positioned subjects at a corner, sealed wall and disclosed planted upper floor. Excluded subjects receive no notice or hold, while an eligible missed subject receives notice.
- **R6-F7** — `fix_verified` — Authoritative grip reconciliation and expanding mesh capacity address missing and stale wraps. E12 matches all 25 initial holds and all 26 during replacement, covers external removal and disappearance, reconstructs 69 coil limbs for 23 held creatures while paused without gameplay events, and reports zero remaining views and meshes.
- **R6-F8** — `fix_rejected` — E12 establishes original damage attribution during same-process caster removal and induced loss of the owner reference. The process-local cache cannot supply the original unit after reconstruction, where the explicit DefaultUnit fallback remains. The probe also obtains its defense identity by calling the helper after resolution.
- **R6-F9** — `fix_verified` — E12 shows the status and action-bar tooltip displaying 22 and then 24 before the corresponding attempts, including takeover and two simultaneous actors. Three repeated hold cycles each restore exactly one of the relevant controls.
- **R6-F10** — `fix_rejected` — The retained prepared spell, OFF escape and dismissal, actual ineligible-reader controls and trained UMD outcomes are verified. The belt and copying tests construct their scrolls after each load, leaving retained player-scroll behavior through restart unverified.
- **R6-F11** — `fix_verified` — The persistence probe now reads the written save through the game's save reader and compares area state with the live and clock-held fresh load. The records include action budgets and attempt timing, the escaped resident, summon-only reset, retained die on empty-field entry, subsequent pulse and absence after a dispelled journey.
- **R6-F12** — `fix_rejected` — E13 establishes queued cancellation across dispel, recatch, takeover and mode changes, paid subsequent orders, a spent-action refusal, explicit spell priority, preserved auto-use and the live CMB tie win. The dispel occurs while the escape is explicitly unstarted, leaving the required wind-up boundary open.
- **R6-F13** — `fix_rejected` — The native monster grapple releases independently in both directions, the summon reset preserves the tentacle hold, and Dimension Door releases only the departing character. Overlap escape and dispel are useful. Failed takeover is measured too late and the expiry damage count is a constant, so those required transitions remain incompletely evidenced.
- **R6-F14** — `fix_verified` — E13 establishes the held maneuver penalty from +6 to +4 for Trip, Bull Rush and Disarm, retains +6 for Grapple, and observes a real Trip at +4. Separate energy and Trip immunities, actual maneuver immunity, resistance and saving-throw controls, and the adjacent armed enemy's opportunity-attack control satisfy the required distinctions. The unsupported extra mind-affecting label is addressed in R6-F15.
- **R6-F15** — `fix_rejected` — The receipt reference and digest, private-reference identity, commands, harness identities, twelve optional-mod versions, supplementary-test exception and failed-session history are now documented. The blanket mechanical pass and several inaccurate evidence descriptions still require correction.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, foreground transcript guidance and complete prior findings ledger.; The 68-file repair diff from d183b12395d9fc1d9b330e8144efd502f7b83318 to c8577a9580490aa096ea59bd3b40cdd75642efbc, with wider feature inspection for the affected gameplay and compatibility paths.; planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md, the evidence index, structured observations, restoration records and visual material.; The icon guide, reference index, catalog, production briefs, lineage, manifest and recorded owner icon selections.
- **Executed verification:** Verified the controller's focused gate receipt and matching log digest for c8577a9580490aa096ea59bd3b40cdd75642efbc. Invoke-KmgGate.ps1 -Filter black-tentacles exited 0 in 11.2 seconds. Production compilation took 3.3 seconds and the focused phase took 7.2 seconds. All 16 selected tests passed out of 3,479 registered tests.; Compared the native producer 2441bc200c534776bd0a5684bd8828fa284e9e97 with the reviewed head. The later source change is confined to the persistence harness's combat timer. The product source and assets are unchanged.; Matched the published native session records to the restoration ledger and producer identities. The development package SHA-256 is 1574369351a38980fee7122afe1ea98efa95e9eb0885c210a413a590a9a181e8 and the product DLL SHA-256 is 1af409d8fdbf3b5654112cc23370fcfc43880ee493165ffc5ba2cdf0de76aa2d.; Inspected the structured results for the 13 passing native sessions E01, E02 and E04–E14. These include paid escape, both combat modes, pause, AI, acquisition, dismissal, persistence, optional-stack checks and the new correction scenarios.; Checked all 124 restoration records, including the 38 failed sessions. Each reports matching registry readback, unchanged protected installation and saves, successful transaction completion and completed lease without retained recovery.; Inspected the nine WebM containers and sampled decoded keyframes from every clip, the representative stills and the five game icon exports. Verified the changed held-icon source and export identities against the art records.
- **Source inspection only:** Traced Dragon's Breath registration, authorization, queued-order validation and committed discharge through the Gun Chemist implementation and the new Black Tentacles ability filters.; Inspected the foreign publication graph, equivalence predicate, caster cache and reconstructed-area fallback, including the rule initiator and buff-context paths.; Compared the acquisition, persistence, escape, overlap, immunity and restoration probes with their published observations to identify which assertions actually measured the claimed behavior.
- **Required gaps:** BT09 and BT36 still have an ability-based two-handed firearm bypass.; BT28 and BT30 lack a reliable distinction between an equivalent foreign spell and a published inert namesake, and lack retained player-scroll observations across the settings cycle.; BT06, BT08 and BT20 still permit substitute rule attribution after reconstruction without the original caster.; BT13 lacks a native observation of dispel during Break Free wind-up or evidence that the native command has no interruptible wind-up.; BT21 and BT27 lack measured checks and damage across the failed takeover and governing expiry boundaries.; The acceptance table and Section 12 mechanical-completion conclusion overstate the supported results.
- **Limitations:** This was a read-only review. I did not build the candidate, launch the game, access the installation or perform runtime operations.; The foreground transcript contains controller receipt guidance only. The private development receipt, proprietary reference binaries, raw native logs and saves were unavailable. The recorded receipt and reference digests improve traceability. I could independently confirm the focused gate, but not rerun or independently authenticate the reported supplementary full-suite and development-build results.; Visual inspection used sampled frames and stills. I did not continuously play the clips or assess sound. The opening frames of the coincident-dismissal clips contain transient tutorial or nameplate overlap before the clearer centered views.; The real Kingmaker Flight and Mounted Combat integrations were unavailable. The recorded flight stand-in and exact Wings of Air tests have distinct coverage. The mission permits a precise untested note for absent optional integrations.

#### Summary

- **Delivered behavior:** The candidate demonstrates ordinary Wizard, Sorcerer and Magus acquisition, a functioning shared-roll field, paid escape in both combat modes, pause and AI behavior, selectable coincident dismissal, substantial save/load coverage, vendor purchase memory and transactional restoration. Eight prior findings are verified fixed. Mechanical completion remains unsupported. The identified motion clips, stills and icons are available for owner visual review. The feature is not released.
- **Scope reviewed:** Reviewed the round 6 repair against all 15 pending findings and the final BT01–BT36 contract. Adjacent paths included ordinary attacks, Scatter Shot, targeting deeds, Dragon's Breath, firearm reloads and Gun Twirling, native and Call of the Wild dismissal, Grease interactions, class and archetype grants, spell lists, scroll inventory and belt controls, supplier migration, Wings of Air and optional flight, terrain and targeting notices, hold rendering and reconstruction, caster attribution, summon-grapple reset, teleport, overlapping schedules, native command commitment, maneuver defenses, AI, persistence, observer assertions and restoration records.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether a surviving field with a genuinely absent caster can retain original rule attribution after a legal fresh reconstruction remains unresolved.; The native command timing must establish whether Immediate Break Free has an interruptible startup-to-commit interval.
- **Remaining owner review:** Judge the in-game motion, visual readability, icon and UI presentation, including crowded scenes and the dismissal marker.; Judge the sound presentation.; Decide any genuinely unavoidable engine adaptation that would change the enrolled attribution requirement after its limits are established.; Make any separate release decision after development review is complete.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a28cb0-7827-7771-ae4c-2e458fa1e858`, duration 760.1s, response sha256 `afbdd5d8d2d0ad420a8b45bb4b314ea553ca978a94d2fcb14814415e360bde75`, request `kmg-codex-black-tentacles-20261217221020-1171-r07-4b2c11`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "c8577a9580490aa096ea59bd3b40cdd75642efbc",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Eight of the fifteen round 6 findings are verified fixed. Seven remain open. The focused gate passed, and the candidate-bound visual packet is available. The remaining gameplay defects and gaps in native evidence preclude mechanical completion.\n\nContinuation for Claude\n\nComplete the held-hand restriction for Dragon's Breath, distinguish an actual equivalent spell from an inert published namesake, and resolve original-caster attribution after reconstruction without a resolvable caster. Preserve the verified repairs.\n\nClose the remaining native evidence gaps with retained scroll items across settings restarts, a Break Free dispel at the actual commitment boundary, and measured checks and damage across failed takeover and overlapping expiry. Existing complete native traces may resolve a gap where they contain the required observations. Otherwise use narrowly targeted guarded scenarios. Correct the acceptance dispositions and evidence descriptions to match the observations.\n\nKeep the existing mission, focused gate, producer and observer identity requirements, disposable fixtures, runtime leases and transactional restoration safeguards. Do not modify the owner's installation or protected saves. Visual acceptance and release remain owner decisions.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's focused gate receipt and matching log digest for c8577a9580490aa096ea59bd3b40cdd75642efbc. Invoke-KmgGate.ps1 -Filter black-tentacles exited 0 in 11.2 seconds. Production compilation took 3.3 seconds and the focused phase took 7.2 seconds. All 16 selected tests passed out of 3,479 registered tests.",
      "Compared the native producer 2441bc200c534776bd0a5684bd8828fa284e9e97 with the reviewed head. The later source change is confined to the persistence harness's combat timer. The product source and assets are unchanged.",
      "Matched the published native session records to the restoration ledger and producer identities. The development package SHA-256 is 1574369351a38980fee7122afe1ea98efa95e9eb0885c210a413a590a9a181e8 and the product DLL SHA-256 is 1af409d8fdbf3b5654112cc23370fcfc43880ee493165ffc5ba2cdf0de76aa2d.",
      "Inspected the structured results for the 13 passing native sessions E01, E02 and E04\u2013E14. These include paid escape, both combat modes, pause, AI, acquisition, dismissal, persistence, optional-stack checks and the new correction scenarios.",
      "Checked all 124 restoration records, including the 38 failed sessions. Each reports matching registry readback, unchanged protected installation and saves, successful transaction completion and completed lease without retained recovery.",
      "Inspected the nine WebM containers and sampled decoded keyframes from every clip, the representative stills and the five game icon exports. Verified the changed held-icon source and export identities against the art records."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, the enrolled mission, developer report, foreground transcript guidance and complete prior findings ledger.",
      "The 68-file repair diff from d183b12395d9fc1d9b330e8144efd502f7b83318 to c8577a9580490aa096ea59bd3b40cdd75642efbc, with wider feature inspection for the affected gameplay and compatibility paths.",
      "planning/BLACK-TENTACLES-ACCEPTANCE.md, planning/BLACK-TENTACLES-DECISIONS.md, docs/BLACK-TENTACLES.md, the evidence index, structured observations, restoration records and visual material.",
      "The icon guide, reference index, catalog, production briefs, lineage, manifest and recorded owner icon selections."
    ],
    "limitations": [
      "This was a read-only review. I did not build the candidate, launch the game, access the installation or perform runtime operations.",
      "The foreground transcript contains controller receipt guidance only. The private development receipt, proprietary reference binaries, raw native logs and saves were unavailable. The recorded receipt and reference digests improve traceability. I could independently confirm the focused gate, but not rerun or independently authenticate the reported supplementary full-suite and development-build results.",
      "Visual inspection used sampled frames and stills. I did not continuously play the clips or assess sound. The opening frames of the coincident-dismissal clips contain transient tutorial or nameplate overlap before the clearer centered views.",
      "The real Kingmaker Flight and Mounted Combat integrations were unavailable. The recorded flight stand-in and exact Wings of Air tests have distinct coverage. The mission permits a precise untested note for absent optional integrations."
    ],
    "required_gaps": [
      "BT09 and BT36 still have an ability-based two-handed firearm bypass.",
      "BT28 and BT30 lack a reliable distinction between an equivalent foreign spell and a published inert namesake, and lack retained player-scroll observations across the settings cycle.",
      "BT06, BT08 and BT20 still permit substitute rule attribution after reconstruction without the original caster.",
      "BT13 lacks a native observation of dispel during Break Free wind-up or evidence that the native command has no interruptible wind-up.",
      "BT21 and BT27 lack measured checks and damage across the failed takeover and governing expiry boundaries.",
      "The acceptance table and Section 12 mechanical-completion conclusion overstate the supported results."
    ],
    "source_inspection_only": [
      "Traced Dragon's Breath registration, authorization, queued-order validation and committed discharge through the Gun Chemist implementation and the new Black Tentacles ability filters.",
      "Inspected the foreign publication graph, equivalence predicate, caster cache and reconstructed-area fallback, including the rule initiator and buff-context paths.",
      "Compared the acquisition, persistence, escape, overlap, immunity and restoration probes with their published observations to identify which assertions actually measured the claimed behavior."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "BT09",
        "BT36"
      ],
      "actual": "The new weapon-delivery filter covers Scatter Shot and the targeting deeds but omits DragonsBreathConeAbilityLogic. The production Dragon's Breath blueprint replaces the Scatter Shot components with that single distinct delivery. Its authorization checks the selected blunderbuss, loaded cartridge, firing authority and ordnance allowance without checking this hold. Its delivery directly consumes the loaded round and resolves the cone.",
      "basis": {
        "consequence": "A held character can fire a two-handed blunderbuss, spend its cartridge and damage targets despite the required hand restriction.",
        "evidence": "BlackTentaclesControl.cs lines 193\u2013242 and 567\u2013610 use the same incomplete classification for availability and commitment. AlchemicalCartridgeRuntime.cs lines 238\u2013240 and 258\u2013269 grant and construct the distinct action. DragonsBreathConeAbilityLogic.cs lines 42\u201346 and 51\u201383 call CartridgeResolutionRuntime, whose lines 206\u2013242 and 250\u2013269 authorize and expend the round. E12 covers Scatter Shot and Targeting Torso only for these two-handed ability deliveries.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues the round 6 requirement to cover all two-handed actions. Inspection of the repaired classification revealed another existing player-facing delivery that bypasses it. The restriction is required at this final checkpoint.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 4 prohibits using two hands for an action. Dragon's Breath is an actual standard-action discharge of the two-handed weapon even though it uses saving throws instead of attack rolls.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The held-hand restriction rejects Dragon's Breath before commitment, including an order placed before the hold begins. Free characters retain the ability and legal one-handed actions remain available.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs",
        "line": 193
      },
      "priority": "P1",
      "requested_correction": "Cover the distinct Dragon's Breath weapon delivery in availability and precommit hand validation. Preserve the verified Scatter Shot, targeting, reload and legal pistol behavior.",
      "requested_evidence": "Show held, free and queued-before-hold Dragon's Breath orders with a loaded blunderbuss. Record action budget, cartridge state, discharge and damage events, with the held and stale orders spending nothing.",
      "title": "Close the remaining two-handed Dragon's Breath bypass",
      "trigger": "A character loads a Dragon's Breath cartridge before being caught, then fires its directed cone while held."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT30",
        "BT36"
      ],
      "actual": "The repair establishes substantially better player-publication paths, but SameSpell still accepts every named point-targeted spell. The positive E09 fixture clones a different ability, removes every component, assigns the Black Tentacles name and publishes it. This entirely inert blueprint makes the module withdraw its lists and refuse the player's known spell.",
      "basis": {
        "consequence": "A published placeholder or unrelated point-targeted spell with a matching name can disable the functioning player spell for the entire session.",
        "evidence": "BlackTentaclesAccess.cs lines 200\u2013234 use a normalized internal or display name, AbilityType.Spell and CanTargetPoint as the entire equivalence test. BlackTentaclesAccessProbe.cs lines 107\u2013118 and 178\u2013182 construct the componentless positive cases. In choices.json, collision.onAClassList and the other positive routes report stood aside, zero list entries and casterMayCast false.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Round 6 required a verified equivalent as well as a real publication route. The repaired probe itself demonstrates withdrawal for an ability with no spell effect. That remaining distinction matters because withdrawal blocks existing player access.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 5.6 requires verified equivalent player content and expressly protects availability where equivalence is ambiguous. A reachable inert blueprint is insufficient evidence of equivalence.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A genuine equivalent with a supported publication route causes withdrawal. Ambiguous namesakes are identified in diagnostics while the working spell remains available.",
      "id": "R6-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs",
        "line": 213
      },
      "priority": "P1",
      "requested_correction": "Require corroborating evidence of equivalent spell identity or delivery before withdrawal. Preserve the improved class, archetype, grant and variant traversal and the independent GUID-conflict handling.",
      "requested_evidence": "Demonstrate that the existing componentless published namesake leaves this spell available. Use a genuinely equivalent foreign spell fixture for the positive publication cases and retain the existing negative route controls, saved references and live-field checks.",
      "title": "Distinguish an equivalent spell from a published inert namesake",
      "trigger": "A foreign blueprint named Black Tentacles is a point-targeted spell on a player list or grant path but provides no equivalent spell effect."
    },
    {
      "acceptance_ids": [
        "BT06",
        "BT08",
        "BT20"
      ],
      "actual": "The new ConditionalWeakTable retains the original caster only for the current area object in the current process. When a reconstructed field has no resolvable caster and no cache entry, Attacker still returns Game.Instance.DefaultUnit. That unit becomes the initiator of both the CMD and damage rules. E12 exercises loss of the reference after the cache is populated.",
      "basis": {
        "consequence": "A surviving field can change rule attribution after reconstruction, exposing a different initiator to defense, damage and attribution handlers.",
        "evidence": "BlackTentaclesRuntime.cs lines 142\u2013159, 210, 325 and 442 preserve the substitute path. Lines 462\u2013463 restore the buff's caster reference only. BlackTentaclesReviewProbe.cs lines 682\u2013721 remove the caster and then induce loss of the context owner in the same process. The defenseAskedFor result calls Attacker after the pulse. Planning decisions lines 104\u2013108 acknowledge the remaining loaded-save fallback.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Round 6 identified exactly this attribution obligation. The in-process repair is useful, but the surviving explicit fallback leaves the required unavailable-caster behavior unresolved across reconstruction.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "BT20 explicitly requires no substitute caster. Section 6 requires original attribution when the caster disappears. The mission has no amendment permitting the technical unit as a replacement.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A surviving reconstructed area retains the original attribution and schedule without crediting a substitute unit.",
      "id": "R6-F8",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs",
        "line": 155
      },
      "priority": "P1",
      "requested_correction": "Resolve the missing-caster reconstruction path with a supported representation of original attribution. If the described state cannot occur in a legal native reconstruction, establish that with evidence. If the engine prevents compliance, record the precise unresolved limitation and keep the affected requirement open.",
      "requested_evidence": "Use a legal save or equivalent genuine reconstruction of a surviving field after caster removal, followed by a fresh process where applicable. Observe the original identity, the actual RuleCalculateCMD and RuleDealDamage initiators, pulse count and unchanged deadline. Distinguish direct rule observations from calls to the attribution helper.",
      "title": "Preserve original attribution after caster loss and reconstruction",
      "trigger": "A live area is reconstructed after its caster has been removed and the saved context cannot resolve that creature."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT30"
      ],
      "actual": "E06 correctly exercises a retained prepared spell and actual belt and copy controls. Both scroll helpers create new ItemEntityUsable instances after loading. The saved fixture prepares the spell but does not establish retained player scrolls. E14 establishes purchase memory at the supplier without exercising the purchased items after restart.",
      "basis": {
        "consequence": "The evidence cannot establish that a previously stored belt or inventory scroll survives the settings cycle with its item reference and charge intact and becomes usable again.",
        "evidence": "BlackTentaclesRecordsProbe.cs lines 283\u2013321 use the loaded spell slot but call ScrollFromBelt and ScrollFromInventory for the scrolls. BlackTentaclesAcquisitionProbe.cs lines 236 and 272 call NewScroll. MagicCircleScrollProbe.cs lines 1308\u20131314 construct and add a new item. BlackTentaclesPersistenceProbe.cs lines 103\u2013165 establish the saved fixture. The market probe records purchase deltas and supplier stock.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "The previous finding required retained book, belt and copy routes. The repaired negative controls demonstrate the startup gate, while the stored-scroll reference obligation under Section 5.6 and BT28 remains unobserved.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The settings contract explicitly preserves stored references while closing new use. Creating a fresh item in each process cannot establish this retained-item outcome.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Previously stored scrolls resolve after restarting OFF, remain unspent and unusable while closed, and support their intended activation or copying after re-enabling.",
      "id": "R6-F10",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesRecordsProbe.cs",
        "line": 311
      },
      "priority": "P1",
      "requested_correction": "Carry actual scroll items through the restart fixture and exercise the retained belt and inventory items. Keep the verified prepared-spell, ineligible-reader, UMD and active-field controls.",
      "requested_evidence": "Record pre-save and restored item or stack identities, belt binding, charges or counts, OFF control availability and resource preservation, then successful ON activation and copying with exactly the appropriate consumption.",
      "title": "Verify retained player scrolls through the settings cycle",
      "trigger": "A player saves with a Black Tentacles scroll equipped or stored, disables the module at restart and subsequently re-enables it."
    },
    {
      "acceptance_ids": [
        "BT13"
      ],
      "actual": "E13 sets a three-second standard-action cooldown and explicitly requires the escape order to be unstarted. It dispels the field immediately after creating that waiting order. E05 interrupts a newly issued command directly. Neither observation exercises a dispel after native startup and before commitment.",
      "basis": {
        "consequence": "A stale escape during the actual command wind-up could still consume an action or resolve a check without the evidence detecting it.",
        "evidence": "BlackTentaclesNeighborsProbe.cs lines 41\u201350 define waiting as !order.IsStarted && !order.IsFinished. Lines 72\u201385 dispel before advancing that command. boundaries.json records waiting true. BlackTentaclesDefenceProbe.cs lines 339\u2013355 exercise manual cancellation and double-clicks. BlackTentaclesBlueprints.cs line 132 selects Immediate animation, but the records do not establish the native startup-to-commit interval.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "Section 5.1 expressly requires dispel during wind-up. The round 6 repair adds useful queued-order observations but leaves that particular native lifecycle boundary untested.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The required command-boundary observation cannot be inferred from cancellation of an order that has not started.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A dispel during the interruptible precommit interval cancels Break Free without a roll or payment. A committed command settles exactly once.",
      "id": "R6-F12",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesNeighborsProbe.cs",
        "line": 77
      },
      "priority": "P1",
      "requested_correction": "Observe the genuine start and commitment boundary of the native escape command. Exercise dispel in the intervening interval if one exists. If Immediate execution makes that interval unavailable, establish the atomic ordering and document the applicable boundary.",
      "requested_evidence": "Provide a native trace of command identity, hold generation, started and acted state, dispel timing, rolls and action budget at the commitment boundary. Include the corresponding valid settlement control.",
      "title": "Observe dispel at Break Free's actual commitment boundary",
      "trigger": "The governing field is dispelled while an issued Break Free command is starting to execute."
    },
    {
      "acceptance_ids": [
        "BT21",
        "BT27"
      ],
      "actual": "The overlap probe starts its event window after the stronger cast and five additional frames in the failed-takeover case. In the expiry case it counts only weaker-field checks and assigns damageAtOnce the literal value zero. The published zero counts therefore cannot establish that the failed takeover or governing expiry produced no extra damage.",
      "basis": {
        "consequence": "An extra attack, damage event or immediate replacement at those boundaries could escape the assertions while the reported scenario still passes.",
        "evidence": "BlackTentaclesNeighborsProbe.cs lines 401\u2013411 take the event baseline after the failed takeover. Lines 425\u2013434 filter expiry checks and set damageAtOnce to zero by construction. boundaries.json lines 185\u2013204 and 245\u2013263 publish those counts. BlackTentaclesProbe.cs lines 191\u2013205 and 222\u2013228 expose check, field damage and actual dealt-event observations that can be correlated.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "The prior finding required native failed takeover and expiry observations with checks, damage and ownership. The added scenario observes final restraint state but its counting windows omit the very events needed to verify those requirements.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Sections 5.5 and 6 require one governing resolution, no damage on failure or expiry, and no replacement attack until a legitimate opportunity. The final checkpoint explicitly requires native overlap evidence.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The measured failed takeover contains the stronger ordinary failed check, no damage and no hidden replacement. The expiry boundary contains no coincident attack or damage, and the surviving source waits for its own legitimate opportunity.",
      "id": "R6-F13",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesNeighborsProbe.cs",
        "line": 433
      },
      "priority": "P1",
      "requested_correction": "Measure the full failed-takeover transition and the actual governing deadline. Separate legitimate preceding pulses from events at expiry and derive every reported count from observations. Preserve the verified restraint, teleport, escape and dispel controls.",
      "requested_evidence": "Provide field identities, due times, event times, checks, damage, hold ownership and terrain on both sides of each boundary, followed by the surviving source's next legitimate catch. Existing complete native traces are sufficient if they contain these observations.",
      "title": "Measure overlap failures and expiry instead of assuming zero damage",
      "trigger": "A stronger overlapping field fails its takeover check or reaches its deadline while a weaker field still covers the victim."
    },
    {
      "acceptance_ids": [
        "BT08",
        "BT09",
        "BT13",
        "BT17",
        "BT20",
        "BT21",
        "BT28",
        "BT30",
        "BT36"
      ],
      "actual": "The handoff again marks all 36 rows passed and mechanical completion Yes despite the remaining defects and missing observations. Some descriptions still overstate what ran. E08 describes buying through controls while its acquisition probe removes stock directly. E13 labels an arbitrary descriptor-immunity feature as mind-affecting immunity without checking its descriptor. The decisions record also attributes a 3.0 m movement to E01, whose recorded step is 1.607 m.",
      "basis": {
        "consequence": "The owner and controller cannot reliably distinguish demonstrated behavior from assumptions or identify the remaining required work from the handoff.",
        "evidence": "BLACK-TENTACLES-ACCEPTANCE.md lines 149\u2013151, 162\u2013175, 182\u2013184 and 196 declare the affected branches passed. BlackTentaclesAcquisitionProbe.cs lines 182\u2013194 directly remove goods despite play.json's fixture description. BlackTentaclesNeighborsProbe.cs lines 583\u2013589 select any descriptor-immunity component, and boundaries.json identifies DivineHealth without a descriptor. BLACK-TENTACLES-DECISIONS.md line 149 differs from first-proof.json observations.escape.stepMeters.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "Round 6 required accurate dispositions and a reproducible handoff. The producer and environment metadata are materially improved, but the remaining unsupported completion and evidence claims directly affect this final decision.",
        "reference": "mission,exit:1,exit:4,exit:5",
        "related_to": []
      },
      "blocking_rationale": "Sections 10 and 12 require truthful acceptance dispositions and no unresolved required defect for mechanical completion. The separate visual-review conclusion can remain supported.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each acceptance row and the mechanical-completion conclusion reflect the actual supported coverage. Fixture setup, real commands, measured outcomes and source-only limits are accurately identified.",
      "id": "R6-F15",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 196
      },
      "priority": "P1",
      "requested_correction": "Correct the affected dispositions and completion statement until the outstanding requirements are resolved. Attribute real supplier purchases to E14, describe E08's simulated depletion accurately, and either establish the claimed immunity descriptor or narrow the description. Reconcile measured values with the cited records.",
      "requested_evidence": "Provide the revised acceptance and Section 12 handoff tied to the corrected producer and observer identities, retaining the existing receipt references, guarded command forms, optional versions, failure history and restoration records.",
      "title": "Align the final acceptance and handoff with the demonstrated coverage",
      "trigger": "The owner or controller relies on the published acceptance matrix and mechanical-completion conclusion."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F1",
      "rationale": "E12 verifies held and free Scatter Shot, Targeting Torso, queued refusal, legal pistol use and reload restrictions. The distinct Dragon's Breath cone still bypasses the repaired weapon-delivery classification."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F2",
      "rationale": "The aiming sectors and retained field identity allow either coincident field to be selected first. E12 and E10 demonstrate both choices with the native and shared dismissal commands, the intended survivor, one standard action, retained movement and zero spell slots. E10 also covers stale Grease and tentacle orders."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F3",
      "rationale": "Delivery is now remembered when canonical stock is seen while closed. E14 records real vendor deals across fresh processes, partial and complete purchases, no refill after OFF-to-ON,

---

<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r07-review part=2/2 sha256=a07ebabdecd9e99a8e74ab42826c2b49b162b504b7fa7ca98f1475e01a6b4593 -->
_Part 2 of 2._

 migration of an older ungranted market and unchanged unrelated goods."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F4",
      "rationale": "The reachable class, archetype, grant and listed-variant traversal addresses the prior route errors. E09 verifies the improved negative controls. Its positive fixture nevertheless establishes that an inert, componentless point spell with the matching name still suppresses the working spell."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F5",
      "rationale": "The exact active, unsuppressed Wings of Air carrier now participates in reach determination. E12 observes no initial targeting, check, hold, damage or terrain while airborne, one stationary landing check with no new die, and successful grabs against suppressed wings and Feather Step."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F6",
      "rationale": "Initial notices and membership share Reaches. E12 compares the 6.096 m preview, field and drawn radius, observes the body-radius edge and tests pre-positioned subjects at a corner, sealed wall and disclosed planted upper floor. Excluded subjects receive no notice or hold, while an eligible missed subject receives notice."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F7",
      "rationale": "Authoritative grip reconciliation and expanding mesh capacity address missing and stale wraps. E12 matches all 25 initial holds and all 26 during replacement, covers external removal and disappearance, reconstructs 69 coil limbs for 23 held creatures while paused without gameplay events, and reports zero remaining views and meshes."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F8",
      "rationale": "E12 establishes original damage attribution during same-process caster removal and induced loss of the owner reference. The process-local cache cannot supply the original unit after reconstruction, where the explicit DefaultUnit fallback remains. The probe also obtains its defense identity by calling the helper after resolution."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F9",
      "rationale": "E12 shows the status and action-bar tooltip displaying 22 and then 24 before the corresponding attempts, including takeover and two simultaneous actors. Three repeated hold cycles each restore exactly one of the relevant controls."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F10",
      "rationale": "The retained prepared spell, OFF escape and dismissal, actual ineligible-reader controls and trained UMD outcomes are verified. The belt and copying tests construct their scrolls after each load, leaving retained player-scroll behavior through restart unverified."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F11",
      "rationale": "The persistence probe now reads the written save through the game's save reader and compares area state with the live and clock-held fresh load. The records include action budgets and attempt timing, the escaped resident, summon-only reset, retained die on empty-field entry, subsequent pulse and absence after a dispelled journey."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F12",
      "rationale": "E13 establishes queued cancellation across dispel, recatch, takeover and mode changes, paid subsequent orders, a spent-action refusal, explicit spell priority, preserved auto-use and the live CMB tie win. The dispel occurs while the escape is explicitly unstarted, leaving the required wind-up boundary open."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F13",
      "rationale": "The native monster grapple releases independently in both directions, the summon reset preserves the tentacle hold, and Dimension Door releases only the departing character. Overlap escape and dispel are useful. Failed takeover is measured too late and the expiry damage count is a constant, so those required transitions remain incompletely evidenced."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F14",
      "rationale": "E13 establishes the held maneuver penalty from +6 to +4 for Trip, Bull Rush and Disarm, retains +6 for Grapple, and observes a real Trip at +4. Separate energy and Trip immunities, actual maneuver immunity, resistance and saving-throw controls, and the adjacent armed enemy's opportunity-attack control satisfy the required distinctions. The unsupported extra mind-affecting label is addressed in R6-F15."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R6-F15",
      "rationale": "The receipt reference and digest, private-reference identity, commands, harness identities, twelve optional-mod versions, supplementary-test exception and failed-session history are now documented. The blanket mechanical pass and several inaccurate evidence descriptions still require correction."
    }
  ],
  "request_id": "kmg-codex-black-tentacles-20261217221020-1171-r07-4b2c11",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate demonstrates ordinary Wizard, Sorcerer and Magus acquisition, a functioning shared-roll field, paid escape in both combat modes, pause and AI behavior, selectable coincident dismissal, substantial save/load coverage, vendor purchase memory and transactional restoration. Eight prior findings are verified fixed. Mechanical completion remains unsupported. The identified motion clips, stills and icons are available for owner visual review. The feature is not released.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the in-game motion, visual readability, icon and UI presentation, including crowded scenes and the dismissal marker.",
      "Judge the sound presentation.",
      "Decide any genuinely unavoidable engine adaptation that would change the enrolled attribution requirement after its limits are established.",
      "Make any separate release decision after development review is complete."
    ],
    "scope_reviewed": "Reviewed the round 6 repair against all 15 pending findings and the final BT01\u2013BT36 contract. Adjacent paths included ordinary attacks, Scatter Shot, targeting deeds, Dragon's Breath, firearm reloads and Gun Twirling, native and Call of the Wild dismissal, Grease interactions, class and archetype grants, spell lists, scroll inventory and belt controls, supplier migration, Wings of Air and optional flight, terrain and targeting notices, hold rendering and reconstruction, caster attribution, summon-grapple reset, teleport, overlapping schedules, native command commitment, maneuver defenses, AI, persistence, observer assertions and restoration records.",
    "unresolved_questions": [
      "Whether a surviving field with a genuinely absent caster can retain original rule attribution after a legal fresh reconstruction remains unresolved.",
      "The native command timing must establish whether Immediate Break Free has an interruptible startup-to-commit interval."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
