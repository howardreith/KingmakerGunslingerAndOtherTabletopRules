<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r06-review part=1/2 sha256=71e3f0025cb01e97e65e8eb1ecb8cd15149029243f00fdeb68dd422973c86f5f -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 6 — candidate `d183b12395`

**Decision:** `changes_required` — The focused gate passed and the candidate delivers substantial native evidence, including paid escapes, both combat modes and successful restoration. Several required gameplay paths remain incorrect, and the acceptance record marks required observations passed without sufficient evidence. Mechanical completion is not established. The submitted motion and image samples are available for visual review.

Continuation for Claude

Address the gameplay defects in R6-F1 through R6-F9, particularly two-handed ability attacks, coincident field selection, purchase memory, equivalent-spell detection and floor-hazard eligibility. Complete the missing native observations in R6-F10 through R6-F14 and correct the acceptance record and handoff in R6-F15. Preserve the successful controls already demonstrated. Use the existing focused workflow, guarded disposable fixtures, leases and transactional restoration. Keep the baseline and normal installation protected. Batch related corrections, identify changed product and observer bytes, and repeat affected native scenarios on the appropriate producer. Preserve the existing optional-mod boundaries and avoid general grapple, flight or pathfinding rewrites. No release work is requested.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — Prevent two-handed attacks delivered through abilities
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs:358`; acceptance: BT09, BT36
- Basis: `requirement` — mission,exit:1; origin: first_review (This is the first final review of the completed restriction and its interaction with existing player abilities.)
- Consequence: A held character can perform a two-handed attack despite the spell's restriction. The action can consume ammunition or grit and damage targets.
- Evidence: BlackTentaclesControl.cs lines 131-157 and 348-384 cover UnitAttack and the optional second-hand grip. ScatterShotAbilityLogic.cs line 124 calls ScatterShotRuntime.ExecuteFromAbility. ScatterShotRuntime.cs lines 41-64, 155-163 and 178-195 authorize, discharge and trigger attacks directly. ProductionFirearmCatalog.cs lines 42-55 make the blunderbuss two-handed. TargetingTorsoRuntime.cs lines 23-38 and 68-86 have the same bypass. E05 exercises ordinary weapon commands.
- Trigger: A held gunslinger uses Scatter Shot with a loaded blunderbuss or a targeting deed with a two-handed firearm.
- Expected: All actions requiring two hands are refused while held, including ability-delivered attacks. Legal one-handed actions remain available.
- Actual: The restriction filters UnitAttack attack lists. Ability-based weapon attacks bypass those lists. Scatter Shot can authorize and discharge a loaded two-handed blunderbuss through ScatterShotRuntime, and Targeting Torso can spend grit and trigger RuleAttackWithWeapon directly with a selected musket. Neither route checks the tentacle hold.
- Why it blocks / does not: Section 4 expressly prohibits using two hands for an action. The affected abilities are existing player-facing actions in this mod.
- Requested correction: Apply the held-hand restriction to relevant ability authorization and precommit validation as well as ordinary attacks. Cover queued actions whose eligibility changes before commitment. Keep the restriction scoped to this hold and preserve legal actions.
- Requested evidence: Show native held and free controls for a loaded blunderbuss Scatter Shot and a two-handed targeting deed, including attack events, action budget, ammunition and grit. Include a legal one-handed control.

**R6-F2** · P1 · defect · blocks readiness — Allow either coincident owned field to be dismissed first
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRules.cs:107`; acceptance: BT21, BT25, BT32
- Basis: `requirement` — mission,exit:2; origin: first_review (The earlier design review explicitly left actual coincident-field selection for final proof. The implemented selection now shows the unresolved gameplay limitation.)
- Consequence: A caster cannot choose which coincident field to preserve. This matters when a stronger, longer-lived cast should end while an earlier field remains.
- Evidence: BlackTentaclesRules.cs lines 95-108, BlackTentaclesControl.cs lines 225-231 and 253-266, and BlackTentaclesTests.cs line 410. E07's overlapping casts are 0.4 m apart, but BlackTentaclesFieldProbe.cs line 85 calls high.ForceEnd(). E05 and E10 demonstrate selectable fields with distinct centers. The decision record's claim that aiming again reaches the next field has no corresponding selection state.
- Trigger: The same caster creates two fields at the same point and wants to end the later-expiring one first.
- Expected: The caster can unambiguously choose either coincident owned field before committing, with the other field preserved.
- Actual: ChooseDismissal always selects the earliest-ending field among centers within 0.5 m of the nearest center. With coincident centers, aiming again cannot select the other field while the first survives. The shared dismissal path likewise selects the first covering timed area. The corresponding domain test explicitly expects the earlier field even when the later field is nearer.
- Why it blocks / does not: Section 5.3 requires a choice of one owned field, including overlapping fields. Highlighting a predetermined choice does not provide that choice.
- Requested correction: Provide a player-operable way to distinguish and select coincident casts. Preserve the shared Dismiss Spell integration where installed, ownership checks, stale-command cancellation and the stated action cost. Correct the tooltip and decision record to describe the actual selection.
- Requested evidence: Using the actual dismissal command, show each of two coincident owned fields being chosen first in separate controls, with the intended identity highlighted, the other surviving, one standard action spent and no additional spell resource. Exercise the supported shared-command stack as well.

**R6-F3** · P1 · defect · blocks readiness — Preserve finite scroll purchases when the first visit occurs while closed
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs:312`; acceptance: BT28, BT30
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (Finite purchase memory and restart migration are final product obligations.)
- Consequence: The finite supplier can refill across an OFF-to-ON restart. The current evidence cannot distinguish a real depleted market from a legacy market needing migration.
- Evidence: BlackTentaclesAccess.cs lines 78-93 and 307-322 define stock in every setting but mark it only while open. BlackTentaclesAcquisitionProbe.cs lines 158-177 materialize five scrolls, call goods.Remove twice and never perform a purchase or reload. play.json describes buying through the game's controls despite that implementation.
- Trigger: A supplier first generates its stock while Black Tentacles is off, the player buys the batch, and the same market is visited after re-enabling.
- Expected: A delivered batch remains delivered even if a supplier is first visited while the feature is closed. A genuinely old market receives its one migration only when enabled.
- Actual: DefineStock runs before the setting and conflict checks, but SupplySavedMarket returns immediately when Open is false. A newly materialized supplier therefore has its canonical batch while closed without recording delivery. If that batch is bought out before re-enabling, the next open visit sees neither goods nor a grant marker and adds five more. The vendor probe simulates depletion by removing items directly in a single open session.
- Why it blocks / does not: Sections 5.6 and 8 explicitly require retaining purchases and prohibit refills on reopen, reload or a settings cycle.
- Requested correction: Preserve delivery and depletion information independently of permission to migrate an old market. Keep the canonical definition, avoid granting a new batch while closed, and distinguish pre-feature stock from previously delivered stock. Correct the evidence description.
- Requested evidence: Use the guarded supplier transaction on a disposable save. Show actual partial and complete purchases, reopen and fresh reload, a first visit while OFF followed by ON, and an older ungranted market. Record stock, purchase memory and unrelated goods at each boundary.

**R6-F4** · P1 · defect · blocks readiness — Require real player publication before suppressing Black Tentacles
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs:213`; acceptance: BT28, BT30, BT36
- Basis: `requirement` — mission,exit:1; origin: first_review (The final compatibility implementation and its imitation probe are newly due at this checkpoint.)
- Consequence: An unrelated, unreachable or NPC ability can withdraw the entire player spell for a session. A genuine direct grant can also escape detection.
- Evidence: BlackTentaclesAccess.cs lines 195-257. BlackTentaclesAccessProbe.cs lines 105-119 and 143-153 clone Dimension Door, change the internal name and create a variant case by setting only foreign.Parent and listing the parent. No parent variant offering is established. choices.json lines 161-171 records that case as stood aside with zero list entries.
- Trigger: Another mod contains a Black Tentacles-named helper or variant whose parent is listed but which the player cannot actually select.
- Expected: Withdrawal requires evidence of a genuine equivalent and a real player-access route. Ambiguous names and non-grant references are logged without withdrawing the spell.
- Actual: Equivalents treats a name substring plus a reference as proof of an equivalent player spell. It accepts a Parent pointer without verifying that the parent actually offers the child, treats every class, progression and selection as reachable, and treats any matching component field as a grant. Direct archetype feature grants are not traversed as such.
- Why it blocks / does not: Section 5.6 requires verified equivalent player content and actual publication paths. It expressly protects availability when equivalence is ambiguous.
- Requested correction: Verify class and archetype reachability, actual variant membership, and grant or teaching semantics using the live blueprint graph. Distinguish a matching name from a verified equivalent. Preserve the independent GUID-collision handling.
- Requested evidence: Show positive list, genuine offered variant and direct-grant cases. Include negative controls for an unoffered child with a parent pointer, a non-grant reference, an NPC-only route and an unrelated similarly named ability. Observe publication, saved references and the live field in each case.

**R6-F5** · P1 · defect · blocks readiness — Honor the project's established active mechanical flight state
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesFlight.cs:27`; acceptance: BT07, BT18
- Basis: `requirement` — mission,exit:1; origin: first_review (The final floor-hazard adaptation must account for the existing mechanical flight precedent specifically named by the mission.)
- Consequence: A creature with the project's established mechanical flight can be grabbed and damaged by the floor hazard. Losing that flight without horizontal movement cannot produce the required landing entry.
- Evidence: BlackTentaclesFlight.cs lines 20-34, BlackTentaclesRuntime.cs lines 147-152 and 338-349, and BlackTentaclesBlueprints.cs lines 50-52 and 65-73. docs/research/AERIAL-OBSERVER-FLIGHT-CONTRACT.md explicitly accepts the exact active, nonsuppressed Wings of Air buff. AerialObserverMechanics.cs lines 47-72 implements the canonical identity check. The decision record cites the absence of a general native carrier while omitting this accepted project carrier.
- Trigger: A qualifying Wings of Air user enters the field without Kingmaker Flight installed.
- Expected: Recognize the exact active mechanical flight state separately from visual wings, feature ownership and terrain immunity. Reconcile true landing once.
- Actual: Airborne queries only the optional Kingmaker Flight provider. Without it, every unit is treated as grounded. The project's exact active Wings of Air carrier is ignored. Its Ground immunity can reject the terrain buff, but the separate held buff lacks that descriptor and CannotBeHeld does not recognize the flight state.
- Why it blocks / does not: Section 5.4 puts established airborne creatures outside the field and requires grounded controls. The accepted carrier is available in this project independently of the absent optional mod.
- Requested correction: Honor the canonical active and nonsuppressed Wings of Air carrier alongside the guarded optional altitude query. Keep independent Ground and difficult-terrain immunity handling. Update the documented adaptation.
- Requested evidence: Show the canonical active buff outside the field's reach, a legal loss of that state inside producing exactly one entry, and grounded controls for inactive or suppressed wings and Feather Step. Verify grab, damage and movement independently.

**R6-F6** · P1 · defect · blocks readiness — Keep initial targeting and the actual floor hazard consistent
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesComponents.cs:39`; acceptance: BT06, BT18, BT32
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The finished targeting and geometry paths are required in the final checkpoint.)
- Consequence: An unreachable unit is reported to native hostility and stealth observers as targeted by the spell. The player can also receive an inaccurate representation of the actual footprint without the current probes detecting it.
- Evidence: BlackTentaclesComponents.cs lines 35-45 versus BlackTentaclesRuntime.cs lines 338-349. BlackTentaclesGround.cs documents the 100 m cylinder. BlackTentaclesPresence.cs lines 35-38 disables decal height validation. BlackTentaclesRemainderProbe.cs lines 70-116 uses the blueprint size and one obstructed pair. The BT18 record expressly identifies stacked floors as source-only.
- Trigger: A unit is inside the native cylinder at cast time but is on a different storey, behind sealed geometry or otherwise outside the hazard's reach.
- Expected: Initial native targeting notifications agree with actual reachable membership. The preview and field footprint are compared on the required geometry.
- Actual: The spawn action sends OnTryToApplyAbilityEffect to every living unit in the native cylinder before the membership checks for obstruction, storey, flight and untargetability. The later encounter excludes those units. E08 moves its subject behind a wall after casting and measures the edge from the area's own size. It does not compare the aiming preview with actual outcomes on a corner or stacked floors.
- Why it blocks / does not: Sections 5.4 and 7 require consistent targeting, preview and actual reach, including explicit geometry controls.
- Requested correction: Use consistent reach and eligibility checks for initial targeting notifications and field membership, while preserving notices for eligible creatures even when their catch fails. Verify and document supported preview differences.
- Requested evidence: Provide a native comparison of aimed preview, body-radius edge, initial targeting events, holds and terrain on open ground, a bendable corner, a sealed wall and stacked floors. Include a creature already behind the obstruction when the cast resolves.

**R6-F7** · P1 · defect · blocks readiness — Keep visible grips synchronized with every live hold
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs:195`; acceptance: BT26, BT27, BT33, BT34, BT35
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (The final view implementation must remain truthful under busy encounters, removal and reconstruction.)
- Consequence: A held victim can have no visible wrap, or a released or removed victim can continue to appear bound. Slots occupied by stale or sinking grips can also hide subsequent catches.
- Evidence: BlackTentaclesView.cs lines 17, 189-212 and 284-292, TentacleEncounter.cs lines 68-85, and BlackTentaclesRuntime.cs lines 286-293. The domain removal case at BlackTentaclesTests.cs lines 489-491 verifies only the hold flag. The acceptance record notes removed bystanders without release events. E08's busy measurements record only two and four actual holds.
- Trigger: More than 16 creatures are caught, a new catch occurs while slots are still sinking, or a held creature disappears without the normal release callback.
- Expected: Every current hold has a visible representation, and ended holds cease to look bound even when removal bypasses the ordinary release callback.
- Actual: A view allocates exactly 16 grip slots. Close silently returns when all are occupied, and Squeeze cannot create a missing grip. The view also depends on a Release callback to clear Holding. An externally removed hold calls field.EndHold directly, and a unit absent from both world collections is no longer visited. LateUpdate can keep drawing the closed grip at its last position.
- Why it blocks / does not: The mission requires players to see exactly who is held, with visible release and no misleading wraps. This is a state-consistency defect independent of aesthetic approval.
- Requested correction: Reconcile the view against current authoritative holds, including lost units and externally removed buffs. Provide bounded rendering capacity that still represents all held victims. Ensure a restored view shows its settled grips on its first visible paused frame.
- Requested evidence: Compare current hold identities with visible grip identities during a busy encounter exceeding the present capacity, external removal, departure, view recreation and teardown. Include a paused reconstruction and resource counts after repeated removal.

**R6-F8** · P1 · defect · blocks readiness — Preserve attribution when the original caster cannot resolve
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs:139`; acceptance: BT06, BT08, BT20
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The final lifetime and attribution implementation must preserve the caster identity beyond loss of a resolvable live actor.)
- Consequence: Subsequent attacks and damage can be attributed to a different entity, affecting source-sensitive rule handlers and combat attribution.
- Evidence: BlackTentaclesRuntime.cs lines 136-139, 167, 410-413 and 430-431. BlackTentaclesDefenceProbe.cs lines 233-254 demonstrates unconsciousness and death while the caster object remains available. It does not exercise the explicit substitution branch.
- Trigger: An active area outlives a caster that leaves the scene or is removed from the engine's resolvable unit set.
- Expected: The field continues on its original schedule with the original source identity and without crediting another unit as caster.
- Actual: Attacker substitutes Game.Instance.DefaultUnit when the original caster reference no longer resolves. The substitute becomes the initiator of RuleCalculateCMD and RuleDealDamage. Restoring the caster reference on an attached buff does not change those rule initiators.
- Why it blocks / does not: BT20 expressly requires no substitute caster. Section 6 requires original attribution when the initiative anchor or caster disappears.
- Requested correction: Preserve original attribution through the unavailable-caster path using a supported engine representation. Establish any actual engine limitation explicitly before claiming compliance. Do not create a substitute combatant.
- Requested evidence: Exercise legitimate caster disappearance or reconstruction where the live reference cannot resolve. Record original cast identity, rule initiators, damage attribution, checks and unchanged deadline through subsequent pulses.

**R6-F9** · P2 · required_gap · blocks readiness — Show the actual escape defense before the player pays
- Location: `src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesBlueprints.cs:138`; acceptance: BT11, BT32
- Basis: `requirement` — mission,exit:1; origin: first_review (Final player information is due with the completed Break Free UI.)
- Consequence: A player deciding whether to spend the standard action cannot see the actual target number, especially after an enemy cast or overlap takeover.
- Evidence: BlackTentaclesBlueprints.cs lines 65-69 and 137-140 contain static text. BlackTentaclesRuntime.cs lines 191-224 obtains the live defense at resolution. The E08 text sample contains the formula, while E09 reads the numeric defense from the completed attempt.
- Trigger: A player inspects Break Free while held by a field of unknown caster level.
- Expected: Before committing, the player can see the current numeric escape defense and how the check is selected.
- Actual: Break Free displays the formula 15 plus the spell's caster level. The held status omits the current defense, and the numeric defense is emitted only after the paid resolution. The trapped player has no displayed value identifying the current governing cast's actual difficulty.
- Why it blocks / does not: Section 5.1 explicitly asks the command to show the actual defense in addition to the cost and method.
- Requested correction: Expose the captured governing field's numeric escape defense in the temporary action or associated held-status UI and refresh it when ownership changes.
- Requested evidence: Show the precommit player UI at CL 7 and CL 9, including a takeover, with defenses 22 and 24 matching the subsequent native result.

**R6-F10** · P1 · evidence_gap · blocks readiness — Exercise real restart and ineligible-reader access controls
- Location: `tools/LoaderCompatHarness/BlackTentaclesPersistenceProbe.cs:168`; acceptance: BT28, BT29, BT30
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The final checkpoint requires ordinary acquisition and restart behavior to be demonstrated through native access paths.)
- Consequence: The tests can pass while retained spell or scroll routes remain usable, or an ineligible reader can activate a scroll. The reported refusal can result solely from the probe declining to act.
- Evidence: BlackTentaclesPersistenceProbe.cs lines 165-170, BlackTentaclesAccessProbe.cs lines 54-56, and BlackTentaclesAcquisitionProbe.cs lines 150-151 and 223-234. play.json lines 157-163 records offered=true for the fighter. E06 records the setting state, field progression and static list checks. BT28 and BT30 claim actual refusals.
- Trigger: A previously learned or prepared spell and stored scroll survive an OFF restart, or a fighter without UMD tries to activate the scroll.
- Expected: Native controls show the correct refusal and resource preservation while closed and for an ineligible reader, with the same valid references usable after re-enabling.
- Actual: The OFF restart assertion accepts either IsAvailableForCast result because it ends with || !open. The following check invokes the module checker directly. E06 never tries a retained prepared cast, scroll activation or scribing while closed. The ineligible fighter's inventory test passes refused=true, which suppresses the click even when offered. No ineligible belt attempt is exercised.
- Why it blocks / does not: These are required negative access controls under Sections 5.6 and 8. A checker invocation and a deliberately skipped action do not establish them.
- Requested correction: Replace the vacuous assertion with observations of actual retained book, belt and copy routes. Exercise a genuinely ineligible selected reader without suppressing an offered action. Verify active-cast servicing while OFF and avoid describing SetAbility plus a ground click as an action-bar click unless that control is exercised.
- Requested evidence: Record native availability, issued commands or disabled controls, cast and copy events, slots, charges and known spells across ON, OFF and ON. Include the ineligible reader's belt result and continued paid escape, dismissal or dispel of a saved field while OFF.

**R6-F11** · P1 · evidence_gap · blocks readiness — Complete the written-save and pre-advance persistence proof
- Location: `tools/LoaderCompatHarness/BlackTentaclesPersistenceProbe.cs:159`; acceptance: BT23, BT24, BT28
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (Section 6 explicitly makes written-state inspection and fresh-process comparison before ordinary advancement final acceptance requirements.)
- Consequence: The current result cannot exclude reconstruction side effects before observation, loss of action state, omission of the empty area's saved clock or revival of a dispelled field.
- Evidence: BlackTentaclesPersistenceProbe.cs lines 53-81, 139-185 and 199-248. HarnessRunner.cs lines 1147-1152 checks only the loaded filename for expectLoadedFrom. persistence.json lines 175-177, 533-535 and 589-591 report elapsed time. The session definition uses a single written save and journeys before and after expiry.
- Trigger: A player saves with held and escaped residents or an empty field, then loads in a fresh process or revisits an area after dispelling the field.
- Expected: The legal save, written representation and fresh load agree on cast identity, clock, next pulse, die, held and escaped residents, HP, actions and relevant unrelated state before ordinary time advances.
- Actual: The persistence record compares live objects before and after saving and observations made after fresh loads. It contains no approved-reader inspection of the written field. WithoutClock removes the game clock, and the reported loads are observed 1.888, 1.855 and 1.863 game seconds after saving. The trace is installed at the later observation. The saved state lacks action-budget observations, and the scenario never saves an empty field or returns after a permanent dispel.
- Why it blocks / does not: The observed retained die, hold and subsequent pulse are valuable evidence, but they leave specified persistence boundaries unobserved.
- Requested correction: Capture a sanitized approved-reader comparison of the written state and arrange the first loaded observation before normal advancement. Include empty-area storage and an unload/return after permanent dispel. Retain the existing post-save, entry and next-pulse controls.
- Requested evidence: Provide candidate-bound structured comparisons for the live save, written bytes and paused fresh load, including action budgets and unrelated state. Show an empty field retaining its die and deadline, and an ended field staying absent after return. Keep raw saves private.

**R6-F12** · P1 · evidence_gap · blocks readiness — Verify Break Free at the required commitment and automation boundaries
- Location: `tools/LoaderCompatHarness/BlackTentaclesDefenceProbe.cs:339`; acceptance: BT12, BT13, BT14, BT15
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The complete paid-command and automation contract is newly due at the final checkpoint.)
- Consequence: The evidence cannot show that a stale or automatic order loses authorization before payment, cannot affect a new hold, and yields to explicit player control under the required races.
- Evidence: BlackTentaclesDefenceProbe.cs lines 339-355 and BlackTentaclesCombatProbe.cs lines 376-396. BlackTentaclesComponents.cs lines 81-101 checks for a current hold, while BlackTentaclesRuntime.cs lines 181-190 checks the granted fact in the resolution action. Automatic issuance occurs in BlackTentaclesControl.cs lines 168-199. No native scenario observes the required intervening transitions.
- Trigger: An escape is queued or winding up when the field ends, a new hold replaces it, the mode changes or the player orders a legal spell.
- Expected: A stale or canceled escape rolls and spends nothing. A committed attempt settles once. Turn-based control and explicit legal orders take precedence over automatic retries.
- Actual: E05 covers a manually interrupted escape, two quick clicks and an attack already ordered when the repeat switch is enabled. The stale-command case concerns dismissal. There is no observed Break Free order spanning a dispel, replacement hold or mode transition, and no explicit spell order racing an automatic escape. The exact check-choice tie remains domain-only.
- Why it blocks / does not: Section 5.1 explicitly requires mode switches, racing explicit orders and dispel during wind-up. These outcomes depend on the native command lifecycle.
- Requested correction: Exercise genuine pending Break Free commands across dispel, release and recatch or takeover, a combat-mode transition and a racing explicit spell order. Verify refusal with an unavailable action and preservation of unrelated autocast. Include a live equal-chance check selection.
- Requested evidence: Record command identity, hold generation, mode, action budget, dice and resulting hold before and after each transition. Show zero payment and rolls for stale orders, exactly one settlement for a valid order, and a CMB tie win with only the selected check rolling.

**R6-F13** · P1 · evidence_gap · blocks readiness — Complete native restraint, teleport and overlapping cleanup controls
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:118`; acceptance: BT21, BT22, BT26, BT36
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The final checkpoint requires native overlap, removal and neighboring restraint compatibility, including the existing summon-reset policy.)
- Consequence: The candidate lacks evidence that native grapple cleanup, legal teleport delivery and competing field termination preserve unrelated restraints and avoid hidden or immediate replacement holds.
- Evidence: Acceptance rows BT21, BT22 and BT26 at lines 117-122. BlackTentaclesDefenceProbe.cs lines 131-142 covers Web. BlackTentaclesFieldProbe.cs lines 73-98 uses position changes and ForceEnd. BlackTentaclesRemainderProbe.cs lines 242-261 invokes DismissalAt for the two-caster case. ExpandedSummoningSpecialCombatComponents.cs lines 2327-2358 performs specific native and multi-link summon cleanup.
- Trigger: A held actor is also grappled by a monster, teleports out, or loses the governing field while standing in another field.
- Expected: Both restraint systems release independently, permitted teleport cleans only the departing actor, and overlap changes retain exactly the intended hold, terrain and next opportunity.
- Actual: The native other-restraint scenario uses Web only. Monster holds are marked covered by construction. Relocation uses scripted movement or position edits without a permitted teleport command. The overlap probe forces the stronger field to end directly, while takeover failure and ties are domain-only. It does not demonstrate an actual escape, dispel and expiry under overlapping ownership.
- Why it blocks / does not: Sections 5.5 and 6 and BT22/BT26 explicitly require these interactions. Separate data structures do not establish the engine's behavior.
- Requested correction: Extend the bounded native scenarios to cover actual monster-grapple coexistence and the summon-only reset, legal teleport delivery, and the missing overlap transitions. Preserve the existing summon policy unchanged.
- Requested evidence: Show both release directions for a native monster hold, a fresh-load reset that preserves Black Tentacles, an issued permitted teleport with another victim remaining held, and native overlap escape, failed takeover, dispel and expiry with source IDs, checks, damage, hold counts and terrain.

**R6-F14** · P2 · evidence_gap · blocks readiness — Demonstrate the independent native defense and maneuver effects
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:103`; acceptance: BT07, BT09, BT17
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The final defense and restriction rows require actual native effects and discriminating controls.)
- Consequence: Incorrect maneuver penalties, unintended donor immunities or extra native defenses can pass the current checks while the matrix reports the rules verified.
- Evidence: BlackTentaclesProbe.cs lines 91-106 and 861-868 show the hooks and recorded victim state. combat.json lines 333-371 place ColdImmunity, TripImmune and UndeadImmunities on the same Incorporeal subject. The BT07 row acknowledges no separate provocation observation. Freedom of Movement combines several protections and does not isolate general maneuver immunity.
- Trigger: A target has an unrelated immunity, makes an exempt or nonexempt maneuver while held, or could ordinarily resist or provoke an attack.
- Expected: Observe the actual maneuver penalty and grapple exemption, isolated applicable and unrelated immunities, and absence of save, SR and tentacle-provoked attacks.
- Actual: E01 records Dexterity, AdditionalAttackBonus and a no-opportunity-attacks condition, but does not compare actual non-grapple maneuver penalties with exempt grapple checks. Its trace has no saving-throw, spell-resistance or opportunity-attack observation. E05's unrelated-immunity example is the same incorporeal giant that must already be refused, so it cannot show that unrelated immunity alone leaves a target eligible.
- Why it blocks / does not: BT07, BT09 and BT17 specify observable engine behavior. A combined immune target and configured stat modifiers cannot establish those independent outcomes.
- Requested correction: Add distinguishing native controls for the missing effects. Keep the already useful swarm, incorporeal, large-target, Freedom of Movement and DR observations.
- Requested evidence: Compare free and held native maneuver results with fixed relevant modifiers, including grapple and a different maneuver. Use a target with unrelated immunity alone and one with actual maneuver immunity. Observe saving-throw, resistance and opportunity-attack events with applicable positive controls.

**R6-F15** · P1 · evidence_gap · blocks readiness — Make the final acceptance and producer handoff accurate and reproducible
- Location: `planning/BLACK-TENTACLES-ACCEPTANCE.md:138`; acceptance: BT28, BT29, BT30, BT32, BT36
- Basis: `required_evidence` — mission,exit:1,exit:4,exit:5; origin: first_review (The complete Section 12 handoff is an explicit exit condition of this final review.)
- Consequence: The owner cannot reproduce the precise tested environment or reliably distinguish demonstrated outcomes from assumptions. The current handoff overstates readiness.
- Evidence: BLACK-TENTACLES-ACCEPTANCE.md lines 11-32, 97-132 and 138. owner-stack.json lines 28-43 lists mod names only. The developer report supplies the purpose and package hash but no development-receipt identity. The foreground transcript supplies only the controller focused receipt. play.json describes buying through controls while the acquisition probe removes goods directly.
- Trigger: The owner or controller relies on the all-passed acceptance table and Section 12 completion statement.
- Expected: The acceptance record accurately distinguishes passed, failed, blocked and unrun branches, with reproducible source, binary, observer and environment identities.
- Actual: The final record marks all 36 rows passed and mechanical completion Yes despite the missing observations. It lists native session names and durations but provides no development-receipt reference or digest, exact private-reference identity, or versions for the other mods in E11. Several evidence descriptions claim controls that the probe bypasses.
- Why it blocks / does not: Sections 10 through 12 require truthful dispositions, actual commands and producer/receipt references, exercised optional-mod versions and separate completion conclusions.
- Requested correction: Correct the affected BT dispositions and mechanical conclusion until the required evidence exists. Supply the development-receipt reference, reference identity, actual guarded command forms, optional-mod versions and appropriate handoff links. Keep the controller-owned archive identity for the final workflow handoff and retain prior failures.
- Requested evidence: An updated evidence index and report tied to the reviewed producer and observer identities, with a verifiable receipt reference and accurate description of injected setup versus issued player actions. Keep private paths and raw artifacts out of the public record.

#### Evidence assessment

- **Inspected:** Controller inputs, pinned mission, prior findings ledger, developer report, foreground transcript notice, focused gate receipt and log, AGENTS.md, validation policy and review workflow.; The full feature change against 54e396dacf00e4b44f5467d3422986e95f9eebab, including production code, registration and identity changes, settings, icon catalog and provenance, domain tests, harness lifecycle, session definitions, player documentation, decisions and acceptance records.; Candidate-bound native evidence under docs/evidence/black-tentacles, including first-proof.json, interruption.json, mode-end.json, combat.json, persistence.json, fields.json, play.json, choices.json, cotw.json, owner-stack.json and restoration.json.; The development package identity 9b65f7bb8a012c2ab54d12380db5259f72e849fd2e1fb1419029a7cd785a9b88 and product DLL identity 2d2ff81fb3a94f97e7b7c2a30f9000c9c44d0c5a8711b8096be7ea743f013d18 as recorded for bt-final-4.
- **Executed verification:** Confirmed controller receipt focused#ab7802940e and its log on d183b12395d9fc1d9b330e8144efd502f7b83318. Production compilation passed in 1.8 seconds with pinned UMM 0.31.1.0 and Harmony12 1.2.0.1. All 16 selected black-tentacles tests passed out of 3,479 registered tests. The gate took approximately six seconds.; Compared the tested product commit ab2a0f6dbc291a6f619f83a3ce741b1a5a888b32 with H. Product sources are unchanged. The intervening compiled change is the harness cleanup wait at 115395e79. The evidence distinguishes the two harness DLLs.; Inspected the recorded E01, E02 and E04 native results. They support a shared die across mixed defenses, paid successful and unsuccessful escapes, remaining movement, the interrupted-probe cleanup drills and the final-round mode transition.; Inspected E05 through E11 native records against their probes. Supported observations include concentration, ordinary weapon commands, enemy-issued paid escapes, pause, Freedom of Movement, physical DR control, separate-field dismissal, fresh-process persistence, level-up acquisition, belt casting, UMD success and failure, metamagic and the recorded optional-stack scenarios.; Checked all 80 restoration entries, including 22 retained failures. All report matching registry readback, protected saves and installation unchanged, completed leases and successful transaction cleanup. The final package has ten successful sessions and two retained failed sessions.; Inspected the representative stills and four exported icons, checked their recorded identities, and verified the presence and WebM headers of all six motion samples.
- **Source inspection only:** Examined the Kingmaker integration paths for command creation and commitment, concentration, damage attribution, area lifetime, view reconstruction, scroll publication and migration. Source inspection establishes the identified control-flow problems without establishing unobserved engine outcomes.; Compared the new paths with existing firearm ability delivery, Magic Circle access and stock handling, summon grapple reset and ownership, outsider escape adjustment, elemental ground checks and the canonical active Wings of Air contract.; Reviewed domain coverage of timing windows, overlap ordering, takeover, escape probabilities and cleanup separately from native evidence.
- **Required gaps:** Two-handed ability attacks, coincident dismissal, finite stock across settings changes, equivalent-content discrimination, mechanical flight eligibility, initial targeting, visual hold synchronization, original attribution and the displayed escape defense require correction.; Required native observations remain incomplete for restart gating, negative scroll access, written save state, restoration before time advances, stale and racing escape orders, overlapping cleanup, monster holds, teleportation, defense effects and preview geometry.; The acceptance and handoff records overstate several results and omit required provenance details.
- **Limitations:** The sandbox permitted read-only review. I did not build, run the game, access the installation, inspect private saves or execute network operations.; The foreground developer transcript is withheld. The controller gate is independently documented. The broad domain run and development build are developer-reported, and the original development receipt and raw native session records were unavailable.; The motion files are present with identifiable media headers and associated stills. I could not decode and play them or assess the sounds in this environment.; Kingmaker Flight was represented by a stand-in. Mounted Combat was inspected in source only. Their absence from the installed stack is an appropriately disclosed optional-integration limitation.

#### Summary

- **Delivered behavior:** The candidate implements a substantial working spell, shared area rolls, paid escape, AI attempts, controls, visuals, spellbook and scroll access, persistence and optional-stack integration. The recorded observations establish many ordinary cases. Mechanical completion remains unverified with required defects open. Candidate-bound films, stills and icons are available for visual review. Development readiness is withheld. Released remains No.
- **Scope reviewed:** Reviewed Phases 0-4 and the Section 12 handoff. I checked for misleading passes from injected state, skipped actions and self-confirming assertions, and credited native conventions and optional integration limits where the mission permits them. Adjacent paths included Main and BlueprintRegistry, feature settings, OwnedIconAssignments, Magic Circle reconciliation, scroll activation and vendor migration, Scatter Shot and targeting deed delivery, firearm authorization, summon maneuver and grapple reset components, OutsiderEscapeArtist, elemental ground and Aerial Observer flight handling, and harness lifecycle and save-load operations.
- **Pending later-phase work:** none
- **Unresolved questions:** The native representation that preserves original attribution after the caster becomes unresolvable needs evidence.; The supplied records do not establish the required behavior for coincident selection, closed-session stock depletion, negative access routes or the remaining native edge cases.
- **Remaining owner review:** Judge the actual motion, readability, terrain presentation, icons and native sounds.; Confirm the held-status use of the spell painting and the matching repeat emblem for Keep Breaking Free.; Decide whether to exercise the absent Kingmaker Flight and Mounted Combat integrations before any separate release qualification.; Retain ownership of final acceptance, merge and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a28a01-44e6-7991-9a38-84b64553f1ad`, duration 715.9s, response sha256 `7ef3d05028aeea6d7c1788ad2f97178ff7b1dc4a7846b22dd2dd41529d0f18ab`, request `kmg-codex-black-tentacles-20261217221020-1171-r06-c35270`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "d183b12395d9fc1d9b330e8144efd502f7b83318",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed and the candidate delivers substantial native evidence, including paid escapes, both combat modes and successful restoration. Several required gameplay paths remain incorrect, and the acceptance record marks required observations passed without sufficient evidence. Mechanical completion is not established. The submitted motion and image samples are available for visual review.\n\nContinuation for Claude\n\nAddress the gameplay defects in R6-F1 through R6-F9, particularly two-handed ability attacks, coincident field selection, purchase memory, equivalent-spell detection and floor-hazard eligibility. Complete the missing native observations in R6-F10 through R6-F14 and correct the acceptance record and handoff in R6-F15. Preserve the successful controls already demonstrated. Use the existing focused workflow, guarded disposable fixtures, leases and transactional restoration. Keep the baseline and normal installation protected. Batch related corrections, identify changed product and observer bytes, and repeat affected native scenarios on the appropriate producer. Preserve the existing optional-mod boundaries and avoid general grapple, flight or pathfinding rewrites. No release work is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed controller receipt focused#ab7802940e and its log on d183b12395d9fc1d9b330e8144efd502f7b83318. Production compilation passed in 1.8 seconds with pinned UMM 0.31.1.0 and Harmony12 1.2.0.1. All 16 selected black-tentacles tests passed out of 3,479 registered tests. The gate took approximately six seconds.",
      "Compared the tested product commit ab2a0f6dbc291a6f619f83a3ce741b1a5a888b32 with H. Product sources are unchanged. The intervening compiled change is the harness cleanup wait at 115395e79. The evidence distinguishes the two harness DLLs.",
      "Inspected the recorded E01, E02 and E04 native results. They support a shared die across mixed defenses, paid successful and unsuccessful escapes, remaining movement, the interrupted-probe cleanup drills and the final-round mode transition.",
      "Inspected E05 through E11 native records against their probes. Supported observations include concentration, ordinary weapon commands, enemy-issued paid escapes, pause, Freedom of Movement, physical DR control, separate-field dismissal, fresh-process persistence, level-up acquisition, belt casting, UMD success and failure, metamagic and the recorded optional-stack scenarios.",
      "Checked all 80 restoration entries, including 22 retained failures. All report matching registry readback, protected saves and installation unchanged, completed leases and successful transaction cleanup. The final package has ten successful sessions and two retained failed sessions.",
      "Inspected the representative stills and four exported icons, checked their recorded identities, and verified the presence and WebM headers of all six motion samples."
    ],
    "inspected": [
      "Controller inputs, pinned mission, prior findings ledger, developer report, foreground transcript notice, focused gate receipt and log, AGENTS.md, validation policy and review workflow.",
      "The full feature change against 54e396dacf00e4b44f5467d3422986e95f9eebab, including production code, registration and identity changes, settings, icon catalog and provenance, domain tests, harness lifecycle, session definitions, player documentation, decisions and acceptance records.",
      "Candidate-bound native evidence under docs/evidence/black-tentacles, including first-proof.json, interruption.json, mode-end.json, combat.json, persistence.json, fields.json, play.json, choices.json, cotw.json, owner-stack.json and restoration.json.",
      "The development package identity 9b65f7bb8a012c2ab54d12380db5259f72e849fd2e1fb1419029a7cd785a9b88 and product DLL identity 2d2ff81fb3a94f97e7b7c2a30f9000c9c44d0c5a8711b8096be7ea743f013d18 as recorded for bt-final-4."
    ],
    "limitations": [
      "The sandbox permitted read-only review. I did not build, run the game, access the installation, inspect private saves or execute network operations.",
      "The foreground developer transcript is withheld. The controller gate is independently documented. The broad domain run and development build are developer-reported, and the original development receipt and raw native session records were unavailable.",
      "The motion files are present with identifiable media headers and associated stills. I could not decode and play them or assess the sounds in this environment.",
      "Kingmaker Flight was represented by a stand-in. Mounted Combat was inspected in source only. Their absence from the installed stack is an appropriately disclosed optional-integration limitation."
    ],
    "required_gaps": [
      "Two-handed ability attacks, coincident dismissal, finite stock across settings changes, equivalent-content discrimination, mechanical flight eligibility, initial targeting, visual hold synchronization, original attribution and the displayed escape defense require correction.",
      "Required native observations remain incomplete for restart gating, negative scroll access, written save state, restoration before time advances, stale and racing escape orders, overlapping cleanup, monster holds, teleportation, defense effects and preview geometry.",
      "The acceptance and handoff records overstate several results and omit required provenance details."
    ],
    "source_inspection_only": [
      "Examined the Kingmaker integration paths for command creation and commitment, concentration, damage attribution, area lifetime, view reconstruction, scroll publication and migration. Source inspection establishes the identified control-flow problems without establishing unobserved engine outcomes.",
      "Compared the new paths with existing firearm ability delivery, Magic Circle access and stock handling, summon grapple reset and ownership, outsider escape adjustment, elemental ground checks and the canonical active Wings of Air contract.",
      "Reviewed domain coverage of timing windows, overlap ordering, takeover, escape probabilities and cleanup separately from native evidence."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "BT09",
        "BT36"
      ],
      "actual": "The restriction filters UnitAttack attack lists. Ability-based weapon attacks bypass those lists. Scatter Shot can authorize and discharge a loaded two-handed blunderbuss through ScatterShotRuntime, and Targeting Torso can spend grit and trigger RuleAttackWithWeapon directly with a selected musket. Neither route checks the tentacle hold.",
      "basis": {
        "consequence": "A held character can perform a two-handed attack despite the spell's restriction. The action can consume ammunition or grit and damage targets.",
        "evidence": "BlackTentaclesControl.cs lines 131-157 and 348-384 cover UnitAttack and the optional second-hand grip. ScatterShotAbilityLogic.cs line 124 calls ScatterShotRuntime.ExecuteFromAbility. ScatterShotRuntime.cs lines 41-64, 155-163 and 178-195 authorize, discharge and trigger attacks directly. ProductionFirearmCatalog.cs lines 42-55 make the blunderbuss two-handed. TargetingTorsoRuntime.cs lines 23-38 and 68-86 have the same bypass. E05 exercises ordinary weapon commands.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "This is the first final review of the completed restriction and its interaction with existing player abilities.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 4 expressly prohibits using two hands for an action. The affected abilities are existing player-facing actions in this mod.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "All actions requiring two hands are refused while held, including ability-delivered attacks. Legal one-handed actions remain available.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesControl.cs",
        "line": 358
      },
      "priority": "P1",
      "requested_correction": "Apply the held-hand restriction to relevant ability authorization and precommit validation as well as ordinary attacks. Cover queued actions whose eligibility changes before commitment. Keep the restriction scoped to this hold and preserve legal actions.",
      "requested_evidence": "Show native held and free controls for a loaded blunderbuss Scatter Shot and a two-handed targeting deed, including attack events, action budget, ammunition and grit. Include a legal one-handed control.",
      "title": "Prevent two-handed attacks delivered through abilities",
      "trigger": "A held gunslinger uses Scatter Shot with a loaded blunderbuss or a targeting deed with a two-handed firearm."
    },
    {
      "acceptance_ids": [
        "BT21",
        "BT25",
        "BT32"
      ],
      "actual": "ChooseDismissal always selects the earliest-ending field among centers within 0.5 m of the nearest center. With coincident centers, aiming again cannot select the other field while the first survives. The shared dismissal path likewise selects the first covering timed area. The corresponding domain test explicitly expects the earlier field even when the later field is nearer.",
      "basis": {
        "consequence": "A caster cannot choose which coincident field to preserve. This matters when a stronger, longer-lived cast should end while an earlier field remains.",
        "evidence": "BlackTentaclesRules.cs lines 95-108, BlackTentaclesControl.cs lines 225-231 and 253-266, and BlackTentaclesTests.cs line 410. E07's overlapping casts are 0.4 m apart, but BlackTentaclesFieldProbe.cs line 85 calls high.ForceEnd(). E05 and E10 demonstrate selectable fields with distinct centers. The decision record's claim that aiming again reaches the next field has no corresponding selection state.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The earlier design review explicitly left actual coincident-field selection for final proof. The implemented selection now shows the unresolved gameplay limitation.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Section 5.3 requires a choice of one owned field, including overlapping fields. Highlighting a predetermined choice does not provide that choice.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The caster can unambiguously choose either coincident owned field before committing, with the other field preserved.",
      "id": "R6-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRules.cs",
        "line": 107
      },
      "priority": "P1",
      "requested_correction": "Provide a player-operable way to distinguish and select coincident casts. Preserve the shared Dismiss Spell integration where installed, ownership checks, stale-command cancellation and the stated action cost. Correct the tooltip and decision record to describe the actual selection.",
      "requested_evidence": "Using the actual dismissal command, show each of two coincident owned fields being chosen first in separate controls, with the intended identity highlighted, the other surviving, one standard action spent and no additional spell resource. Exercise the supported shared-command stack as well.",
      "title": "Allow either coincident owned field to be dismissed first",
      "trigger": "The same caster creates two fields at the same point and wants to end the later-expiring one first."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT30"
      ],
      "actual": "DefineStock runs before the setting and conflict checks, but SupplySavedMarket returns immediately when Open is false. A newly materialized supplier therefore has its canonical batch while closed without recording delivery. If that batch is bought out before re-enabling, the next open visit sees neither goods nor a grant marker and adds five more. The vendor probe simulates depletion by removing items directly in a single open session.",
      "basis": {
        "consequence": "The finite supplier can refill across an OFF-to-ON restart. The current evidence cannot distinguish a real depleted market from a legacy market needing migration.",
        "evidence": "BlackTentaclesAccess.cs lines 78-93 and 307-322 define stock in every setting but mark it only while open. BlackTentaclesAcquisitionProbe.cs lines 158-177 materialize five scrolls, call goods.Remove twice and never perform a purchase or reload. play.json describes buying through the game's controls despite that implementation.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Finite purchase memory and restart migration are final product obligations.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Sections 5.6 and 8 explicitly require retaining purchases and prohibit refills on reopen, reload or a settings cycle.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A delivered batch remains delivered even if a supplier is first visited while the feature is closed. A genuinely old market receives its one migration only when enabled.",
      "id": "R6-F3",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs",
        "line": 312
      },
      "priority": "P1",
      "requested_correction": "Preserve delivery and depletion information independently of permission to migrate an old market. Keep the canonical definition, avoid granting a new batch while closed, and distinguish pre-feature stock from previously delivered stock. Correct the evidence description.",
      "requested_evidence": "Use the guarded supplier transaction on a disposable save. Show actual partial and complete purchases, reopen and fresh reload, a first visit while OFF followed by ON, and an older ungranted market. Record stock, purchase memory and unrelated goods at each boundary.",
      "title": "Preserve finite scroll purchases when the first visit occurs while closed",
      "trigger": "A supplier first generates its stock while Black Tentacles is off, the player buys the batch, and the same market is visited after re-enabling."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT30",
        "BT36"
      ],
      "actual": "Equivalents treats a name substring plus a reference as proof of an equivalent player spell. It accepts a Parent pointer without verifying that the parent actually offers the child, treats every class, progression and selection as reachable, and treats any matching component field as a grant. Direct archetype feature grants are not traversed as such.",
      "basis": {
        "consequence": "An unrelated, unreachable or NPC ability can withdraw the entire player spell for a session. A genuine direct grant can also escape detection.",
        "evidence": "BlackTentaclesAccess.cs lines 195-257. BlackTentaclesAccessProbe.cs lines 105-119 and 143-153 clone Dimension Door, change the internal name and create a variant case by setting only foreign.Parent and listing the parent. No parent variant offering is esta

---

<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r06-review part=2/2 sha256=7161785ba64f1ce8179f3783ba8100b831bdf6e6973275d14347b7a2fdf1166e -->
_Part 2 of 2._

blished. choices.json lines 161-171 records that case as stood aside with zero list entries.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final compatibility implementation and its imitation probe are newly due at this checkpoint.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 5.6 requires verified equivalent player content and actual publication paths. It expressly protects availability when equivalence is ambiguous.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Withdrawal requires evidence of a genuine equivalent and a real player-access route. Ambiguous names and non-grant references are logged without withdrawing the spell.",
      "id": "R6-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesAccess.cs",
        "line": 213
      },
      "priority": "P1",
      "requested_correction": "Verify class and archetype reachability, actual variant membership, and grant or teaching semantics using the live blueprint graph. Distinguish a matching name from a verified equivalent. Preserve the independent GUID-collision handling.",
      "requested_evidence": "Show positive list, genuine offered variant and direct-grant cases. Include negative controls for an unoffered child with a parent pointer, a non-grant reference, an NPC-only route and an unrelated similarly named ability. Observe publication, saved references and the live field in each case.",
      "title": "Require real player publication before suppressing Black Tentacles",
      "trigger": "Another mod contains a Black Tentacles-named helper or variant whose parent is listed but which the player cannot actually select."
    },
    {
      "acceptance_ids": [
        "BT07",
        "BT18"
      ],
      "actual": "Airborne queries only the optional Kingmaker Flight provider. Without it, every unit is treated as grounded. The project's exact active Wings of Air carrier is ignored. Its Ground immunity can reject the terrain buff, but the separate held buff lacks that descriptor and CannotBeHeld does not recognize the flight state.",
      "basis": {
        "consequence": "A creature with the project's established mechanical flight can be grabbed and damaged by the floor hazard. Losing that flight without horizontal movement cannot produce the required landing entry.",
        "evidence": "BlackTentaclesFlight.cs lines 20-34, BlackTentaclesRuntime.cs lines 147-152 and 338-349, and BlackTentaclesBlueprints.cs lines 50-52 and 65-73. docs/research/AERIAL-OBSERVER-FLIGHT-CONTRACT.md explicitly accepts the exact active, nonsuppressed Wings of Air buff. AerialObserverMechanics.cs lines 47-72 implements the canonical identity check. The decision record cites the absence of a general native carrier while omitting this accepted project carrier.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final floor-hazard adaptation must account for the existing mechanical flight precedent specifically named by the mission.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 5.4 puts established airborne creatures outside the field and requires grounded controls. The accepted carrier is available in this project independently of the absent optional mod.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recognize the exact active mechanical flight state separately from visual wings, feature ownership and terrain immunity. Reconcile true landing once.",
      "id": "R6-F5",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesFlight.cs",
        "line": 27
      },
      "priority": "P1",
      "requested_correction": "Honor the canonical active and nonsuppressed Wings of Air carrier alongside the guarded optional altitude query. Keep independent Ground and difficult-terrain immunity handling. Update the documented adaptation.",
      "requested_evidence": "Show the canonical active buff outside the field's reach, a legal loss of that state inside producing exactly one entry, and grounded controls for inactive or suppressed wings and Feather Step. Verify grab, damage and movement independently.",
      "title": "Honor the project's established active mechanical flight state",
      "trigger": "A qualifying Wings of Air user enters the field without Kingmaker Flight installed."
    },
    {
      "acceptance_ids": [
        "BT06",
        "BT18",
        "BT32"
      ],
      "actual": "The spawn action sends OnTryToApplyAbilityEffect to every living unit in the native cylinder before the membership checks for obstruction, storey, flight and untargetability. The later encounter excludes those units. E08 moves its subject behind a wall after casting and measures the edge from the area's own size. It does not compare the aiming preview with actual outcomes on a corner or stacked floors.",
      "basis": {
        "consequence": "An unreachable unit is reported to native hostility and stealth observers as targeted by the spell. The player can also receive an inaccurate representation of the actual footprint without the current probes detecting it.",
        "evidence": "BlackTentaclesComponents.cs lines 35-45 versus BlackTentaclesRuntime.cs lines 338-349. BlackTentaclesGround.cs documents the 100 m cylinder. BlackTentaclesPresence.cs lines 35-38 disables decal height validation. BlackTentaclesRemainderProbe.cs lines 70-116 uses the blueprint size and one obstructed pair. The BT18 record expressly identifies stacked floors as source-only.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The finished targeting and geometry paths are required in the final checkpoint.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Sections 5.4 and 7 require consistent targeting, preview and actual reach, including explicit geometry controls.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Initial native targeting notifications agree with actual reachable membership. The preview and field footprint are compared on the required geometry.",
      "id": "R6-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesComponents.cs",
        "line": 39
      },
      "priority": "P1",
      "requested_correction": "Use consistent reach and eligibility checks for initial targeting notifications and field membership, while preserving notices for eligible creatures even when their catch fails. Verify and document supported preview differences.",
      "requested_evidence": "Provide a native comparison of aimed preview, body-radius edge, initial targeting events, holds and terrain on open ground, a bendable corner, a sealed wall and stacked floors. Include a creature already behind the obstruction when the cast resolves.",
      "title": "Keep initial targeting and the actual floor hazard consistent",
      "trigger": "A unit is inside the native cylinder at cast time but is on a different storey, behind sealed geometry or otherwise outside the hazard's reach."
    },
    {
      "acceptance_ids": [
        "BT26",
        "BT27",
        "BT33",
        "BT34",
        "BT35"
      ],
      "actual": "A view allocates exactly 16 grip slots. Close silently returns when all are occupied, and Squeeze cannot create a missing grip. The view also depends on a Release callback to clear Holding. An externally removed hold calls field.EndHold directly, and a unit absent from both world collections is no longer visited. LateUpdate can keep drawing the closed grip at its last position.",
      "basis": {
        "consequence": "A held victim can have no visible wrap, or a released or removed victim can continue to appear bound. Slots occupied by stale or sinking grips can also hide subsequent catches.",
        "evidence": "BlackTentaclesView.cs lines 17, 189-212 and 284-292, TentacleEncounter.cs lines 68-85, and BlackTentaclesRuntime.cs lines 286-293. The domain removal case at BlackTentaclesTests.cs lines 489-491 verifies only the hold flag. The acceptance record notes removed bystanders without release events. E08's busy measurements record only two and four actual holds.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final view implementation must remain truthful under busy encounters, removal and reconstruction.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The mission requires players to see exactly who is held, with visible release and no misleading wraps. This is a state-consistency defect independent of aesthetic approval.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every current hold has a visible representation, and ended holds cease to look bound even when removal bypasses the ordinary release callback.",
      "id": "R6-F7",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesView.cs",
        "line": 195
      },
      "priority": "P1",
      "requested_correction": "Reconcile the view against current authoritative holds, including lost units and externally removed buffs. Provide bounded rendering capacity that still represents all held victims. Ensure a restored view shows its settled grips on its first visible paused frame.",
      "requested_evidence": "Compare current hold identities with visible grip identities during a busy encounter exceeding the present capacity, external removal, departure, view recreation and teardown. Include a paused reconstruction and resource counts after repeated removal.",
      "title": "Keep visible grips synchronized with every live hold",
      "trigger": "More than 16 creatures are caught, a new catch occurs while slots are still sinking, or a held creature disappears without the normal release callback."
    },
    {
      "acceptance_ids": [
        "BT06",
        "BT08",
        "BT20"
      ],
      "actual": "Attacker substitutes Game.Instance.DefaultUnit when the original caster reference no longer resolves. The substitute becomes the initiator of RuleCalculateCMD and RuleDealDamage. Restoring the caster reference on an attached buff does not change those rule initiators.",
      "basis": {
        "consequence": "Subsequent attacks and damage can be attributed to a different entity, affecting source-sensitive rule handlers and combat attribution.",
        "evidence": "BlackTentaclesRuntime.cs lines 136-139, 167, 410-413 and 430-431. BlackTentaclesDefenceProbe.cs lines 233-254 demonstrates unconsciousness and death while the caster object remains available. It does not exercise the explicit substitution branch.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final lifetime and attribution implementation must preserve the caster identity beyond loss of a resolvable live actor.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "BT20 expressly requires no substitute caster. Section 6 requires original attribution when the initiative anchor or caster disappears.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The field continues on its original schedule with the original source identity and without crediting another unit as caster.",
      "id": "R6-F8",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesRuntime.cs",
        "line": 139
      },
      "priority": "P1",
      "requested_correction": "Preserve original attribution through the unavailable-caster path using a supported engine representation. Establish any actual engine limitation explicitly before claiming compliance. Do not create a substitute combatant.",
      "requested_evidence": "Exercise legitimate caster disappearance or reconstruction where the live reference cannot resolve. Record original cast identity, rule initiators, damage attribution, checks and unchanged deadline through subsequent pulses.",
      "title": "Preserve attribution when the original caster cannot resolve",
      "trigger": "An active area outlives a caster that leaves the scene or is removed from the engine's resolvable unit set."
    },
    {
      "acceptance_ids": [
        "BT11",
        "BT32"
      ],
      "actual": "Break Free displays the formula 15 plus the spell's caster level. The held status omits the current defense, and the numeric defense is emitted only after the paid resolution. The trapped player has no displayed value identifying the current governing cast's actual difficulty.",
      "basis": {
        "consequence": "A player deciding whether to spend the standard action cannot see the actual target number, especially after an enemy cast or overlap takeover.",
        "evidence": "BlackTentaclesBlueprints.cs lines 65-69 and 137-140 contain static text. BlackTentaclesRuntime.cs lines 191-224 obtains the live defense at resolution. The E08 text sample contains the formula, while E09 reads the numeric defense from the completed attempt.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Final player information is due with the completed Break Free UI.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Section 5.1 explicitly asks the command to show the actual defense in addition to the cost and method.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Before committing, the player can see the current numeric escape defense and how the check is selected.",
      "id": "R6-F9",
      "location": {
        "file": "src/KingmakerGunslinger/Spells/BlackTentacles/BlackTentaclesBlueprints.cs",
        "line": 138
      },
      "priority": "P2",
      "requested_correction": "Expose the captured governing field's numeric escape defense in the temporary action or associated held-status UI and refresh it when ownership changes.",
      "requested_evidence": "Show the precommit player UI at CL 7 and CL 9, including a takeover, with defenses 22 and 24 matching the subsequent native result.",
      "title": "Show the actual escape defense before the player pays",
      "trigger": "A player inspects Break Free while held by a field of unknown caster level."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT29",
        "BT30"
      ],
      "actual": "The OFF restart assertion accepts either IsAvailableForCast result because it ends with || !open. The following check invokes the module checker directly. E06 never tries a retained prepared cast, scroll activation or scribing while closed. The ineligible fighter's inventory test passes refused=true, which suppresses the click even when offered. No ineligible belt attempt is exercised.",
      "basis": {
        "consequence": "The tests can pass while retained spell or scroll routes remain usable, or an ineligible reader can activate a scroll. The reported refusal can result solely from the probe declining to act.",
        "evidence": "BlackTentaclesPersistenceProbe.cs lines 165-170, BlackTentaclesAccessProbe.cs lines 54-56, and BlackTentaclesAcquisitionProbe.cs lines 150-151 and 223-234. play.json lines 157-163 records offered=true for the fighter. E06 records the setting state, field progression and static list checks. BT28 and BT30 claim actual refusals.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The final checkpoint requires ordinary acquisition and restart behavior to be demonstrated through native access paths.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "These are required negative access controls under Sections 5.6 and 8. A checker invocation and a deliberately skipped action do not establish them.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Native controls show the correct refusal and resource preservation while closed and for an ineligible reader, with the same valid references usable after re-enabling.",
      "id": "R6-F10",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesPersistenceProbe.cs",
        "line": 168
      },
      "priority": "P1",
      "requested_correction": "Replace the vacuous assertion with observations of actual retained book, belt and copy routes. Exercise a genuinely ineligible selected reader without suppressing an offered action. Verify active-cast servicing while OFF and avoid describing SetAbility plus a ground click as an action-bar click unless that control is exercised.",
      "requested_evidence": "Record native availability, issued commands or disabled controls, cast and copy events, slots, charges and known spells across ON, OFF and ON. Include the ineligible reader's belt result and continued paid escape, dismissal or dispel of a saved field while OFF.",
      "title": "Exercise real restart and ineligible-reader access controls",
      "trigger": "A previously learned or prepared spell and stored scroll survive an OFF restart, or a fighter without UMD tries to activate the scroll."
    },
    {
      "acceptance_ids": [
        "BT23",
        "BT24",
        "BT28"
      ],
      "actual": "The persistence record compares live objects before and after saving and observations made after fresh loads. It contains no approved-reader inspection of the written field. WithoutClock removes the game clock, and the reported loads are observed 1.888, 1.855 and 1.863 game seconds after saving. The trace is installed at the later observation. The saved state lacks action-budget observations, and the scenario never saves an empty field or returns after a permanent dispel.",
      "basis": {
        "consequence": "The current result cannot exclude reconstruction side effects before observation, loss of action state, omission of the empty area's saved clock or revival of a dispelled field.",
        "evidence": "BlackTentaclesPersistenceProbe.cs lines 53-81, 139-185 and 199-248. HarnessRunner.cs lines 1147-1152 checks only the loaded filename for expectLoadedFrom. persistence.json lines 175-177, 533-535 and 589-591 report elapsed time. The session definition uses a single written save and journeys before and after expiry.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Section 6 explicitly makes written-state inspection and fresh-process comparison before ordinary advancement final acceptance requirements.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The observed retained die, hold and subsequent pulse are valuable evidence, but they leave specified persistence boundaries unobserved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The legal save, written representation and fresh load agree on cast identity, clock, next pulse, die, held and escaped residents, HP, actions and relevant unrelated state before ordinary time advances.",
      "id": "R6-F11",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesPersistenceProbe.cs",
        "line": 159
      },
      "priority": "P1",
      "requested_correction": "Capture a sanitized approved-reader comparison of the written state and arrange the first loaded observation before normal advancement. Include empty-area storage and an unload/return after permanent dispel. Retain the existing post-save, entry and next-pulse controls.",
      "requested_evidence": "Provide candidate-bound structured comparisons for the live save, written bytes and paused fresh load, including action budgets and unrelated state. Show an empty field retaining its die and deadline, and an ended field staying absent after return. Keep raw saves private.",
      "title": "Complete the written-save and pre-advance persistence proof",
      "trigger": "A player saves with held and escaped residents or an empty field, then loads in a fresh process or revisits an area after dispelling the field."
    },
    {
      "acceptance_ids": [
        "BT12",
        "BT13",
        "BT14",
        "BT15"
      ],
      "actual": "E05 covers a manually interrupted escape, two quick clicks and an attack already ordered when the repeat switch is enabled. The stale-command case concerns dismissal. There is no observed Break Free order spanning a dispel, replacement hold or mode transition, and no explicit spell order racing an automatic escape. The exact check-choice tie remains domain-only.",
      "basis": {
        "consequence": "The evidence cannot show that a stale or automatic order loses authorization before payment, cannot affect a new hold, and yields to explicit player control under the required races.",
        "evidence": "BlackTentaclesDefenceProbe.cs lines 339-355 and BlackTentaclesCombatProbe.cs lines 376-396. BlackTentaclesComponents.cs lines 81-101 checks for a current hold, while BlackTentaclesRuntime.cs lines 181-190 checks the granted fact in the resolution action. Automatic issuance occurs in BlackTentaclesControl.cs lines 168-199. No native scenario observes the required intervening transitions.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The complete paid-command and automation contract is newly due at the final checkpoint.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Section 5.1 explicitly requires mode switches, racing explicit orders and dispel during wind-up. These outcomes depend on the native command lifecycle.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A stale or canceled escape rolls and spends nothing. A committed attempt settles once. Turn-based control and explicit legal orders take precedence over automatic retries.",
      "id": "R6-F12",
      "location": {
        "file": "tools/LoaderCompatHarness/BlackTentaclesDefenceProbe.cs",
        "line": 339
      },
      "priority": "P1",
      "requested_correction": "Exercise genuine pending Break Free commands across dispel, release and recatch or takeover, a combat-mode transition and a racing explicit spell order. Verify refusal with an unavailable action and preservation of unrelated autocast. Include a live equal-chance check selection.",
      "requested_evidence": "Record command identity, hold generation, mode, action budget, dice and resulting hold before and after each transition. Show zero payment and rolls for stale orders, exactly one settlement for a valid order, and a CMB tie win with only the selected check rolling.",
      "title": "Verify Break Free at the required commitment and automation boundaries",
      "trigger": "An escape is queued or winding up when the field ends, a new hold replaces it, the mode changes or the player orders a legal spell."
    },
    {
      "acceptance_ids": [
        "BT21",
        "BT22",
        "BT26",
        "BT36"
      ],
      "actual": "The native other-restraint scenario uses Web only. Monster holds are marked covered by construction. Relocation uses scripted movement or position edits without a permitted teleport command. The overlap probe forces the stronger field to end directly, while takeover failure and ties are domain-only. It does not demonstrate an actual escape, dispel and expiry under overlapping ownership.",
      "basis": {
        "consequence": "The candidate lacks evidence that native grapple cleanup, legal teleport delivery and competing field termination preserve unrelated restraints and avoid hidden or immediate replacement holds.",
        "evidence": "Acceptance rows BT21, BT22 and BT26 at lines 117-122. BlackTentaclesDefenceProbe.cs lines 131-142 covers Web. BlackTentaclesFieldProbe.cs lines 73-98 uses position changes and ForceEnd. BlackTentaclesRemainderProbe.cs lines 242-261 invokes DismissalAt for the two-caster case. ExpandedSummoningSpecialCombatComponents.cs lines 2327-2358 performs specific native and multi-link summon cleanup.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The final checkpoint requires native overlap, removal and neighboring restraint compatibility, including the existing summon-reset policy.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Sections 5.5 and 6 and BT22/BT26 explicitly require these interactions. Separate data structures do not establish the engine's behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both restraint systems release independently, permitted teleport cleans only the departing actor, and overlap changes retain exactly the intended hold, terrain and next opportunity.",
      "id": "R6-F13",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 118
      },
      "priority": "P1",
      "requested_correction": "Extend the bounded native scenarios to cover actual monster-grapple coexistence and the summon-only reset, legal teleport delivery, and the missing overlap transitions. Preserve the existing summon policy unchanged.",
      "requested_evidence": "Show both release directions for a native monster hold, a fresh-load reset that preserves Black Tentacles, an issued permitted teleport with another victim remaining held, and native overlap escape, failed takeover, dispel and expiry with source IDs, checks, damage, hold counts and terrain.",
      "title": "Complete native restraint, teleport and overlapping cleanup controls",
      "trigger": "A held actor is also grappled by a monster, teleports out, or loses the governing field while standing in another field."
    },
    {
      "acceptance_ids": [
        "BT07",
        "BT09",
        "BT17"
      ],
      "actual": "E01 records Dexterity, AdditionalAttackBonus and a no-opportunity-attacks condition, but does not compare actual non-grapple maneuver penalties with exempt grapple checks. Its trace has no saving-throw, spell-resistance or opportunity-attack observation. E05's unrelated-immunity example is the same incorporeal giant that must already be refused, so it cannot show that unrelated immunity alone leaves a target eligible.",
      "basis": {
        "consequence": "Incorrect maneuver penalties, unintended donor immunities or extra native defenses can pass the current checks while the matrix reports the rules verified.",
        "evidence": "BlackTentaclesProbe.cs lines 91-106 and 861-868 show the hooks and recorded victim state. combat.json lines 333-371 place ColdImmunity, TripImmune and UndeadImmunities on the same Incorporeal subject. The BT07 row acknowledges no separate provocation observation. Freedom of Movement combines several protections and does not isolate general maneuver immunity.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The final defense and restriction rows require actual native effects and discriminating controls.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "BT07, BT09 and BT17 specify observable engine behavior. A combined immune target and configured stat modifiers cannot establish those independent outcomes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Observe the actual maneuver penalty and grapple exemption, isolated applicable and unrelated immunities, and absence of save, SR and tentacle-provoked attacks.",
      "id": "R6-F14",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 103
      },
      "priority": "P2",
      "requested_correction": "Add distinguishing native controls for the missing effects. Keep the already useful swarm, incorporeal, large-target, Freedom of Movement and DR observations.",
      "requested_evidence": "Compare free and held native maneuver results with fixed relevant modifiers, including grapple and a different maneuver. Use a target with unrelated immunity alone and one with actual maneuver immunity. Observe saving-throw, resistance and opportunity-attack events with applicable positive controls.",
      "title": "Demonstrate the independent native defense and maneuver effects",
      "trigger": "A target has an unrelated immunity, makes an exempt or nonexempt maneuver while held, or could ordinarily resist or provoke an attack."
    },
    {
      "acceptance_ids": [
        "BT28",
        "BT29",
        "BT30",
        "BT32",
        "BT36"
      ],
      "actual": "The final record marks all 36 rows passed and mechanical completion Yes despite the missing observations. It lists native session names and durations but provides no development-receipt reference or digest, exact private-reference identity, or versions for the other mods in E11. Several evidence descriptions claim controls that the probe bypasses.",
      "basis": {
        "consequence": "The owner cannot reproduce the precise tested environment or reliably distinguish demonstrated outcomes from assumptions. The current handoff overstates readiness.",
        "evidence": "BLACK-TENTACLES-ACCEPTANCE.md lines 11-32, 97-132 and 138. owner-stack.json lines 28-43 lists mod names only. The developer report supplies the purpose and package hash but no development-receipt identity. The foreground transcript supplies only the controller focused receipt. play.json describes buying through controls while the acquisition probe removes goods directly.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The complete Section 12 handoff is an explicit exit condition of this final review.",
        "reference": "mission,exit:1,exit:4,exit:5",
        "related_to": []
      },
      "blocking_rationale": "Sections 10 through 12 require truthful dispositions, actual commands and producer/receipt references, exercised optional-mod versions and separate completion conclusions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The acceptance record accurately distinguishes passed, failed, blocked and unrun branches, with reproducible source, binary, observer and environment identities.",
      "id": "R6-F15",
      "location": {
        "file": "planning/BLACK-TENTACLES-ACCEPTANCE.md",
        "line": 138
      },
      "priority": "P1",
      "requested_correction": "Correct the affected BT dispositions and mechanical conclusion until the required evidence exists. Supply the development-receipt reference, reference identity, actual guarded command forms, optional-mod versions and appropriate handoff links. Keep the controller-owned archive identity for the final workflow handoff and retain prior failures.",
      "requested_evidence": "An updated evidence index and report tied to the reviewed producer and observer identities, with a verifiable receipt reference and accurate description of injected setup versus issued player actions. Keep private paths and raw artifacts out of the public record.",
      "title": "Make the final acceptance and producer handoff accurate and reproducible",
      "trigger": "The owner or controller relies on the all-passed acceptance table and Section 12 completion statement."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-black-tentacles-20261217221020-1171-r06-c35270",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements a substantial working spell, shared area rolls, paid escape, AI attempts, controls, visuals, spellbook and scroll access, persistence and optional-stack integration. The recorded observations establish many ordinary cases. Mechanical completion remains unverified with required defects open. Candidate-bound films, stills and icons are available for visual review. Development readiness is withheld. Released remains No.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the actual motion, readability, terrain presentation, icons and native sounds.",
      "Confirm the held-status use of the spell painting and the matching repeat emblem for Keep Breaking Free.",
      "Decide whether to exercise the absent Kingmaker Flight and Mounted Combat integrations before any separate release qualification.",
      "Retain ownership of final acceptance, merge and release decisions."
    ],
    "scope_reviewed": "Reviewed Phases 0-4 and the Section 12 handoff. I checked for misleading passes from injected state, skipped actions and self-confirming assertions, and credited native conventions and optional integration limits where the mission permits them. Adjacent paths included Main and BlueprintRegistry, feature settings, OwnedIconAssignments, Magic Circle reconciliation, scroll activation and vendor migration, Scatter Shot and targeting deed delivery, firearm authorization, summon maneuver and grapple reset components, OutsiderEscapeArtist, elemental ground and Aerial Observer flight handling, and harness lifecycle and save-load operations.",
    "unresolved_questions": [
      "The native representation that preserves original attribution after the caster becomes unresolvable needs evidence.",
      "The supplied records do not establish the required behavior for coincident selection, closed-session stock depletion, negative access routes or the remaining native edge cases."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
