<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r03-review part=1/2 sha256=14fd6c0f22e650fd62b1994598dc89d7c055df4884b0bd71be93adfa3f40e1c5 -->
_Part 1 of 2._

### Codex GPT-6.2 Astra — review — round 3 — candidate `f2cb19f728`

**Decision:** `changes_required` — The normally built Gunslinger 8 fired four correctly allocated shots, and the focused gate passed at the submitted commit. The final checkpoint still has gameplay defects. A queued deed can validate the wrong pistol, a lost pistol can leave its deed permanently armed, and some reloads can spend ammunition or an enemy opportunity at the wrong point. Required native evidence also remains incomplete.

## Continuation for Claude

Start with the command and reaction boundaries in the findings. Exercise different chamber states when changing the selected pistol, replacing an armed pistol and repricing Lightning Reload. Trace the actual enemy budget reset and the single-pistol iterative reload. Preserve the successful desktop click, selected repair, character creation and four-shot controls.

Use the remaining native sessions for cases that distinguish the competing outcomes. These include an abandoned cartridge reservation, a completed trade across load and respec, an area transition, a full move before attacking, overlapping speed effects, and the missing feint and presentation cases. Correct the ledger against each observation's producer and scope. Use the repository's guarded disposable fixtures and focused gate. The enrolled mission has no owner amendment or later checkpoint. The owner's listening and visual judgments are separate from the outstanding mechanical evidence.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Queued deeds still validate a different pistol from the one they arm
- Location: `src/KingmakerGunslinger/Deeds/StunningShotAbilityLogic.cs:49`; acceptance: 15, 17, 21, 23, 27
- Trigger: Queue Stunning Shot or Death's Shot for the loaded off hand, then select the empty main hand before delivery.
- Expected: Eligibility and delivery use the exact pistol belonging to the individual command, including when a saved action slot is used.
- Actual: Stunning Shot and Death's Shot call IsAvailableFor before reading BoundTo. Availability resolves the current toggle, then delivery checks only whether the bound item is held. The two-loaded-pistol fixture hides this mismatch. The constructor binding is also overwritten by a second command using the same AbilityData and skipped for the saved Overhaul repair alias.
- Why it blocks / does not: A valid queued deed can fail because the other pistol is empty. The reverse change can authorize arming a pistol that became ineligible.
- Requested correction: Use the owning command's bound item for eligibility and delivery. Cover reused ability data, cancellation, return to one firearm and the supported repair alias.
- Requested evidence: Queue each armed deed for a loaded off hand with an empty main hand, then switch the toggle. Repeat with the bound pistol becoming ineligible. Exercise repeated commands from the same action slot and record the item, marker and cost.

**R1-F6** · P1 · defect · blocks readiness — Opportunity reservations can still cross an undetected budget reset
- Location: `src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs:90`; acceptance: 14, 19, 20, 21, 27
- Trigger: A handling reaction is pending when the foe begins a new turn with the same remaining opportunity count.
- Expected: A reservation expires with its originating native budget. A dependent action proceeds after the reaction is taken or definitively declined.
- Actual: Observe increments the generation only when a sampled remaining count rises. The recorded simulated refresh deliberately exposes 5 → 4 → 5. A real reset from five remaining to five remaining, or a spend and refill between samples, leaves the generation unchanged. Dispatch can then charge the new budget. An undispatched entry can also become Done solely by age, which its waiter reads as resolved.
- Why it blocks / does not: A previous turn's stow can take the foe's first opportunity of the new turn. An elapsed deadline can also let dependent handling proceed without an observed reaction decision.
- Requested correction: Track the actual budget reset or turn boundary and distinguish an unresolved timeout from a native refusal. Preserve the verified holster-before-load ordering.
- Requested evidence: Carry an undispatched reservation across a native refresh with the same observed count on both sides. Record its disposition and the first legitimate reaction under the new budget. Also delay a still-eligible reaction beyond the waiting deadline.

**R3-F1** · P1 · defect · blocks readiness — An armed deed can become unusable after its pistol is lost
- Location: `src/KingmakerGunslinger/Actions/DualPistolActionBinding.cs:64`; acceptance: 15, 23, 27, 28
- Trigger: Replace the chosen pistol after arming and dispose of it, or encounter a failed Stunning Shot effect after its marker has been removed.
- Expected: A player can safely cancel or recover a deed whose pistol is gone. A marker restored after a failed effect retains its original item.
- Actual: Both s4r replacement-after-arm cases finish with armed=true after both replacement-loadout shots. The marker has unlimited duration, both guns fail ArmedAllows, and an existing marker prevents rearming. In the opposite failure path, StunningShotAttackHandler recreates a rolled-back marker without restoring its pistol reference.
- Why it blocks / does not: Losing or selling the original pistol can disable the deed for subsequent weapons. A rolled-back Stunning Shot can instead become consumable by the wrong gun.
- Requested correction: Provide a safe end or rearm path for an orphaned marker and preserve the item binding when restoring a marker after failure.
- Requested evidence: Replace and relinquish the armed pistol, then arm and use the deed with the replacement through ordinary controls. For Stunning Shot, record the binding and grit following a rolled-back effect.

**R3-F2** · P1 · defect · blocks readiness — Explicit Lightning Reload can commit a Swift reload at its earlier Free price
- Location: `src/KingmakerGunslinger/Deeds/LightningReloadAbilityLogic.cs:72`; acceptance: 13, 15, 19, 20, 21
- Trigger: Change paper-cartridge mode while an explicit Lightning Reload waits for its holster reaction.
- Expected: Explicit Lightning Reload commits the ammunition profile and action for which the command was priced, or refuses before spending its allowance.
- Actual: The Lightning Reload constructor prices the current plan. After waiting for the holster, Deliver calls Execute with the item alone. Execute reevaluates the ammunition and checks availability without comparing the new action or profile with the original price.
- Why it blocks / does not: A character without matching Rapid Reload can load loose ammunition under a Free command when that Lightning Reload costs a Swift action.
- Requested correction: Bind and revalidate the explicit deed's price and ammunition along with its item before applying the round marker or consuming inventory.
- Requested evidence: Queue a Free paper Lightning Reload without Rapid Reload, switch to loose ammunition during the holster reaction and compare with an unchanged control. Record the command cost, marker, chamber and both ammunition counts.

**R3-F3** · P1 · defect · blocks readiness — Another character's ammunition toggle cancels a valid reload
- Location: `src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs:202`; acceptance: 13, 15, 19, 27
- Trigger: Character B changes Use Paper Cartridges during character A's reload.
- Expected: A reload remains valid when its own caster, item, profile, price and supply remain valid.
- Actual: Finish checks ReloadQueuedPlanBinding.IsCurrent against one static PaperModeRevision. Every character's paper-toggle setter increments that revision, including calls that leave the setting at the same value.
- Why it blocks / does not: An unrelated party member can cause an already priced reload to finish empty after the reloader has spent the action or provoked an enemy.
- Requested correction: Scope delivery invalidation to the relevant caster and actual mode change while retaining the same-caster repricing protection.
- Requested evidence: While A waits for a reaction, toggle B's paper mode and show A loading once at the original price. Repeat with A changing mode and show the intended refusal.

**R3-F4** · P1 · defect · blocks readiness — Gun Twirling treats species names as humanoid classification
- Location: `src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs:180`; acceptance: 24, 25
- Trigger: Use Gun Twirling against an intelligent humanoid whose native blueprint type is named Goblin.
- Expected: The nonhumanoid modifier follows the creature's actual rules classification.
- Actual: IsHumanoid returns immediately from a type-name prefix test whenever Blueprint.Type has a name. The native type inventory includes Goblin. That name fails the prefix test, so an intelligent goblin receives the nonhumanoid +4 DC adjustment. The race fallback is never consulted for that target.
- Why it blocks / does not: The wrong defense changes whether a performed, grit-paid feint succeeds against ordinary humanoid enemies.
- Requested correction: Use verified native creature-type facts or an equivalent rules mapping for humanoids. The repository's native person-targeting contract provides a comparison.
- Requested evidence: Feint a native goblin and a verified intelligent nonhumanoid with recorded BAB, Wisdom, Perception and creature facts. Show the expected four-point difference after accounting for their defenses.

**R3-F5** · P1 · defect · blocks readiness — A single-pistol iterative reload still commits before its reaction
- Location: `src/KingmakerGunslinger/Firing/FreeActionFullAttackReloadPatch.cs:190`; acceptance: 13, 19, 20, 27, 29
- Trigger: A shooter makes a second attack with the same early pistol and needs a free ordinary reload while threatened.
- Expected: An ordinary provoking early-pistol reload resolves its reactions before the next shot, including when the other hand is already free.
- Actual: The single-firearm iterative path calls ReloadTestMusketRuntime.Execute. That method queues ProvokeHandling and immediately commits the reload. The caller then returns to the native attack. The new waiting path applies to the dual-pistol command.
- Why it blocks / does not: A single-pistol shooter can expend the cartridge and make the iterative attack before an incapacitating reload reaction resolves.
- Requested correction: Apply the same reaction-before-commit boundary to the supported single-pistol iterative path.
- Requested evidence: Use one pistol and a free hand for a two-shot sequence beside a threatening foe. Record the second reload, its reaction, chamber, inventory and second roll for an incapacitated shooter and a surviving control.

**R3-F6** · P1 · defect · blocks readiness — Desktop auto-use can misclassify a fresh attack after a misfire
- Location: `src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs:140`; acceptance: 9, 14, 16, 27
- Trigger: The only immediately fireable pistol is loaded and still requires a new player order after breaking.
- Expected: A fresh enemy click evaluates the attack with the authorization that this player order can supply. A preview or stale order cannot release the hold.
- Actual: CreateAutoUse calls MayConstructAttack before CreateAttack installs the new player-order context. ConstructionAuthorizes consequently returns false for the held-back pistol. When the partner cannot fire immediately, the click takes the reload branch even though the fresh attack order could use the loaded pistol.
- Why it blocks / does not: An explicit enemy click can spend an ammunition unit and a reload action on the partner instead of firing the loaded Broken pistol.
- Requested correction: Make the desktop attack-versus-reload decision using the proposed order's exact items and epochs, with hold release still conditional on actual submission.
- Requested evidence: Manually reload a Broken pistol after a misfire, leave its partner empty with only a paid reload available, then click an enemy with Reload Firearm on auto-use. Compare the retained command, shot and costs with a preview.

**R3-F7** · P2 · defect · blocks readiness — Filtering two unusable pistols also removes an independent native attack
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackPlanPolicy.cs:172`; acceptance: 12, 16, 29
- Trigger: A character with an existing bite attack is in melee reach and both held pistols are empty or Wrecked.
- Expected: An existing native attack that uses neither pistol keeps its place when the firearms cannot fire.
- Actual: PlanFullAttack first retains Other slots, then excludes Other when calculating anyAffordable and clears the whole list if neither pistol has a round. MayConstructAttack likewise considers only the two pistols. The existing other-limb test gives both pistols a loaded round.
- Why it blocks / does not: The pistol planner can cancel a legal independent melee attack already scheduled by the engine.
- Requested correction: Preserve independently legal native slots through both construction and filtering. This requires no new limb or reload capability.
- Requested evidence: Use a native schedule containing a bite and two unavailable pistols against a target in melee reach. Show only the independent attack, with both chambers and inventory preserved.

**R3-F8** · P2 · defect · blocks readiness — Party-bag membership does not identify a voluntary stow
- Location: `src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs:191`; acceptance: 4, 20, 29
- Trigger: A non-party combatant stows a weapon through an active slot into its own inventory.
- Expected: An actual voluntary active-hand stow provokes once for the unit performing it. A forced removal does not spend a foe's opportunity.
- Actual: The active-slot hook waits a frame and recognizes a stow only if Game.Player.Inventory contains the departed item. A non-party unit can put a weapon in its own inventory. Conversely, the destination alone cannot distinguish a forced transfer into the party bag. The new fixture explicitly adds or removes the sword from that bag.
- Why it blocks / does not: The general sheathing rule can miss a voluntary stow or charge a reaction for an involuntary departure.
- Requested correction: Identify the actual equipment operation and the unit's inventory when classifying a stow. Preserve the working set-switch and draw behavior.
- Requested evidence: Trace an active-slot stow into the actor's own inventory and an actual forced removal. Record the operation, item, destination and reactions.

**R3-F9** · P1 · defect · blocks readiness — A reload that became impossible can still provoke its loading reaction
- Location: `src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs:109`; acceptance: 14, 19, 20, 27
- Trigger: The shared cartridge supply runs out while the actor survives the holster reaction.
- Expected: After a holster reaction, the loading step provokes only if the bound reload is still legal and can begin.
- Actual: After the holster wait, ordinary Reload Firearm checks the actor and passes the availability captured before the wait straight to ProvokeReload. The exact item, inventory and price are evaluated again only in Finish, after the second reaction.
- Why it blocks / does not: A foe can lose a second opportunity, or incapacitate the actor, for a loading step that could never start.
- Requested correction: Revalidate the bound item and priced plan before offering the loading reaction, then revalidate at commitment.
- Requested evidence: Have another actor consume the last matching cartridge during the holster reaction. Show one holster reaction, an empty chamber and the foe's remaining opportunity. Retain the two-reaction control with ammunition available.

**R1-F2** · P1 · evidence_gap · blocks readiness — The scarce-cartridge test spends the reservation it was meant to leave unused
- Location: `tools/LoaderCompatHarness/DualPistolRound5Probe.cs:192`; acceptance: 9, 11, 14, 16, 21, 22
- Trigger: An early misfire makes the primary's predicted reload unnecessary during an alternating full attack.
- Expected: A later scheduled attack can use an unspent shared cartridge at its own penalty. Single-shot selection uses current grit, and a later Lightning Reload may use newly regained grit.
- Actual: The planner now retains contingent slots and distinguishes present from regainable grit. The s4r scarce-cartridge fixture starts both guns empty, plans only primary and spends the sole cartridge before the misfire. The recorded critical-regain case uses an ordinary free paper reload.
- Why it blocks / does not: Neither observation exercises the scheduling failure that motivated the repair: a predicted reload going unused while the other hand still has a legal slot.
- Requested correction: Exercise the original two-loaded-pistol case and the distinct present-versus-future grit branches.
- Requested evidence: With Improved TWF, two loaded pistols and one spare, make the primary misfire before its predicted reload and show the later off-hand reload and roll. Also show the loaded-secondary single attack at zero grit and a later Lightning-only reload after a qualifying regain.

**R1-F5** · P1 · evidence_gap · blocks readiness — Area change and unaided mode-transition recovery remain open
- Location: `tools/LoaderCompatHarness/DualPistolCancelProbe.cs:162`; acceptance: 14, 16, 17, 27, 28
- Trigger: Change combat mode or area while a two-pistol sequence is in progress.
- Expected: A mode or area transition preserves both items and reaches a natural completion or cancellation boundary from which the next ordinary action works.
- Actual: Movement, death, target loss and replacement now have useful observations. The mode-switch case ends with commandFinished=false and actorCommandsIdle=false. Before the next shot the probe leaves combat, calls InterruptAll and sets the primary loaded. An area transition was never exercised.
- Why it blocks / does not: The follow-up shot cannot establish that the transition itself released the command or preserved a usable loadout.
- Requested correction: Observe recovery before fixture cleanup and use an authorized fixture with a reachable area transition.
- Requested evidence: Track the old command, both item references, chambers and inventory through each transition. Issue the next ordinary action without an intervening forced interrupt or chamber write.

**R1-F9** · P1 · evidence_gap · blocks readiness — The Amateur exchange has no post-trade persistence or respec result
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:36`; acceptance: 8, 28
- Trigger: Reload or respec a character who exchanged Amateur Gunslinger for an additional Extra Grit rank.
- Expected: Saved and respecced characters retain exactly the deed sources, Extra Grit ranks and pool appropriate to the final build.
- Actual: The standard and Mysterious Stranger trades, prior Extra Grit rank, cancelled preview and Keep choice are now distinguished. The completed exchange has no cold-load or native respec observation. The daily pool control directly invokes resource restoration and a rest notification.
- Why it blocks / does not: A trade that appears correct at Commit can still restore an Amateur-only deed, duplicate a rank or leave stale grit ownership when the unit is rebuilt.
- Requested correction: Continue the successful trade fixture through save/load and a real respec. Distinguish the normal Amateur regain and rest paths from the direct notification control.
- Requested evidence: Record Amateur, Quick Clear, Extra Grit ranks, current grit and cap after reload and respec. On the Amateur route show a qualifying regain and ordinary successful rest.

**R1-F11** · P1 · evidence_gap · blocks readiness — Neither animal feint reached the check
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:62`; acceptance: 24, 25
- Trigger: Use the feat against a visible, reachable creature with Intelligence 1 or 2.
- Expected: A valid animal-intelligence target receives the applicable defense adjustment and a performed attempt spends one grit.
- Actual: The trained and untrained defenses, invisible performer, range bracket and mindless zombie produced distinguishing observations. The bear and dire-wolf attempts ended before the command started. The bear row has Intelligence 2, no Bluff check and no grit change.
- Why it blocks / does not: The performed ability's animal-Intelligence modifier remains unverified.
- Requested correction: Isolate a native animal encounter in which the command reaches delivery.
- Requested evidence: Record the target's Intelligence, defense inputs, delivered DC, roll, grit delta and effect alongside a reachable control.

**R1-F12** · P1 · evidence_gap · blocks readiness — Feint expiry, independent consumption and Improved Feint cost are unqualified
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:63`; acceptance: 7, 24, 25
- Trigger: Two performers feint one enemy, or a provider feat changes the action or subsequent attack.
- Expected: Each performer's effect is consumed or expires independently. Owned improvements change their specific action or attack.
- Actual: Two caster-owned buffs coexist. The provider session shows the Greater Feint buff and ranged consumption with an ownership control. The two-performer case stops before consumption or expiry, and the Improved Feint command bypasses cooldowns. Greater's affected attack is also unobserved.
- Why it blocks / does not: Buff presence cannot establish who receives the benefit, when it ends, or which action Improved Feint spends.
- Requested correction: Carry the two-performer fixture through actual turns and exercise the provider improvements under ordinary action costs.
- Requested evidence: Consume one performer's effect, observe the other's expiry, compare standard and Improved Feint budgets, and record an eligible follow-up under Greater Feint.

**R1-F15** · P1 · evidence_gap · blocks readiness — Quick Draw's manual cycle is demonstrated, but its respec path remains open
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:34`; acceptance: 1, 2, 4, 5, 6, 28
- Trigger: Respec a saved fallback owner after installing Proper Flanking 2.
- Expected: After migration and respec, actual drawing and provider prerequisites follow the character's committed Quick Draw ownership.
- Actual: The s4x turn carries a charged stow, free paper reload, free redraw and one attack. The migrated character's provider prerequisite and fact removal/reapplication were observed. Its real respec and resulting draw behavior remain unobserved. Shield and excluded-item cost controls are still listed as offline.
- Why it blocks / does not: Direct fact removal does not exercise the preview and unit rebuild that can leave stale provider ownership or a free-draw entitlement.
- Requested correction: Complete the migrated character's actual equipment and respec checks. Reuse the successful manual-cycle observations.
- Requested evidence: Record preview, committed respec, provider prerequisite and an actual draw before and after removal or reapplication. Include representative shield or excluded-item costs and the inventory-doll path.

**R1-F16** · P1 · evidence_gap · blocks readiness — Speed stacking, full-move limits and Manyshot still lack distinguishing controls
- Location: `tools/LoaderCompatHarness/DualPistolRound5Probe.cs:218`; acceptance: 10, 11, 12, 13, 14, 22
- Trigger: Choose an attack after movement or combine a Speed pistol with haste.
- Expected: Speed effects add one eligible attack overall, normal movement constrains the available attack, and Manyshot adds its bow effect only where eligible.
- Actual: The TWF totals and mid-sequence handling-loss controls improved. The haste/Speed probe reports two planned attacks in all four configurations. The movement probe requests 1.5 m and then forces a full attack. The BAB 6 longbow Manyshot control records two ordinary attack rolls without an extra-projectile or damage observation.
- Why it blocks / does not: These controls cannot distinguish nonstacking from an unaffordable extra attack, or establish the action left after a full move. Roll count alone cannot identify Manyshot's additional arrow.
- Requested correction: Give the speed fixture enough legal reloads to expose an extra shot. Use ordinary attack selection after movement and observe Manyshot at its actual effect boundary.
- Requested evidence: Compare plain, haste, Speed and combined schedules and rolls. Record the budget after a move exceeding five feet, a sustained turn-based sequence, and matched pistol/bow Manyshot projectile or damage events.

**R1-F17** · P1 · evidence_gap · blocks readiness — Several per-item and provider claims exceed the observed actions
- Location: `tools/LoaderCompatHarness/DualPistolPerItemProbe.cs:128`; acceptance: 7, 18, 19, 23, 29
- Trigger: Fire the off hand across the first range increment, fire into melee, use provider Dazzling Display, or equip a revolver through inventory.
- Expected: The firing item receives the correct range and feat effects, a pistol-focused character can perform Dazzling Display on the supported stack, and the existing revolver equipment gate works.
- Actual: The paper swap/misfire and Twin Shot hit counts are demonstrated. Both recorded touch-range cases contain only a primary-hand roll. Precise Shot was added in a feat bundle. The provider probe grants Dazzling Display and casts Feint. The revolver probe inserts the second item directly and reports secondHeld=true.
- Why it blocks / does not: Those observations cannot establish off-hand touch AC, the firing-into-melee modifier, actual provider Dazzling Display or the player-facing revolver equipment restriction.
- Requested correction: Exercise the remaining effects individually and correct the ledger's per-hand attribution.
- Requested evidence: Record off-hand target AC inside and outside the increment, matched Precise Shot firing-into-melee rolls, a performed pistol-focused provider Dazzling Display and an ordinary inventory attempt at the revolver restriction.

**R1-F19** · P1 · evidence_gap · blocks readiness — The visual packet still ends at launch for required cases
- Location: `tools/make_dual_pistols_native_receipt.py:6`; acceptance: 26, 27, 29
- Trigger: Inspect an alternating pair of shots in motion or after a target turn or equipment change.
- Expected: Gameplay-camera footage follows each firing hand through visible discharge, hidden projectile flight and the corresponding hit or miss across supported presentation cases.
- Actual: The clips cover the three pistol model families and a Small rig. The receipt retains launch hand, muzzle distance and roll, but its generator drops flightFrames and damage streams. Remaining body variants, movement, target turns, equipment transitions and inventory presentation lack the required paired evidence.
- Why it blocks / does not: A launch record and stills cannot show that the inherited bolt stays hidden throughout flight or that the correct shot produces the impact during ordinary play.
- Requested correction: Retain a compact per-shot flight and impact record and capture the missing supported rigs and gameplay transitions.
- Requested evidence: Pair command, item, hand and muzzle cue with renderer/trail state through flight, impact and pool reuse. Include idle, movement, target turn, draw/stow, inventory, a refused shot and the visible crossbow control.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — Selected repair, Quick Clear and the two-loaded-gun armed-deed cases improved. Delivery still tests the live toggle before it validates the bound pistol, and the new binding is shared by commands that reuse AbilityData.
- **R1-F11** — `fix_rejected` — Native observations distinguish perception training, invisibility, range and the reviewed zombie. Both animal attempts stopped before delivery.
- **R1-F12** — `fix_rejected` — Two effects coexist and the provider ranged control distinguishes consumption. Independent expiry, Improved's action cost and Greater's actual follow-up remain open.
- **R1-F13** — `fix_verified` — The s4k route removed the initial Dexterity write, completed native point buy and all eight level commits, waited for ordinary cooldowns and submitted the four-roll attack. It records final attributes, attack bonuses and both preparation reloads.
- **R1-F15** — `fix_rejected` — The s4x one-turn manual cycle establishes the stow cost. The migrated character was tested by removing and reapplying facts, leaving native respec and actual post-respec drawing open.
- **R1-F16** — `fix_rejected` — The corrected −4/−4 totals and handling-loss observations stand. The speed comparison never exposes an extra attack, the move is only 1.5 m, and the bow roll count does not distinguish Manyshot.
- **R1-F17** — `fix_rejected` — The paper round and Twin Shot controls now distinguish the original cases. Per-hand touch range, Precise Shot, provider Dazzling Display and the normal revolver gate still lack the claimed outcomes.
- **R1-F18** — `fix_verified` — The s4k per-shot records identify each emitting model, playing ID and Unity frame. Packet r3 maps each post's UTC to a capture offset and video frame, so the owner can listen in context. The whole-device peak establishes timing only. The refused-shot presentation control remains in R1-F19.
- **R1-F19** — `fix_rejected` — The three model families, Small rig and hand-specific launches are represented. The required remaining rigs, transitions and continuous flight-to-impact observations are missing.
- **R1-F2** — `fix_rejected` — The source changes support contingent slots and current-grit single attacks. The s4r fixture spends its only cartridge before misfiring, so it cannot establish the abandoned-reservation behavior. The observed regain does not exercise Lightning Reload.
- **R1-F20** — `fix_verified` — The five installed hashes match the final exports, the ten exact consumers have late bindings, and the provider's Quick Draw retains its own assignment. Native selection and palette stills establish integration. Final pixel approval belongs to the owner.
- **R1-F4** — `fix_verified` — The epoch comparison survives release of the suppression flags. In staleAfterRecovery the old order fired only the partner and kept the recovered primary loaded. The fresh order fired both.
- **R1-F5** — `fix_rejected` — Movement, death, out-of-reach target and replacement now have interruption observations. The mode-change case needed fixture cleanup before the follow-up, and no area transition was observed.
- **R1-F6** — `fix_rejected` — First- and later-shot interruption and explicit Lightning holster interruption now have convincing native controls. Budget generation still depends on observing a numerical rise. The simulated refill exposed that rise and did not test an indistinguishable reset.
- **R1-F9** — `fix_rejected` — The standard and Mysterious Stranger results distinguish the deed sources and the rank change from one to two. Cancel and Keep also work in the observed preview. Persistence and respec of the committed trade remain open.
- **R2-F1** — `fix_verified` — The actual desktop ClickUnitHandler retained UnitAttack and fired the loaded main hand in the one-empty case. With both empty it retained a self-targeted UnitUseAbility, loaded the main hand and consumed one load. R3-F6 covers a different post-misfire branch.
- **R2-F2** — `fix_verified` — For ordinary Reload Firearm, changing away from paper during the wait left the chamber empty and all inventory counts at four. The unchanged control loaded once and reduced paper to three. R3-F2 and R3-F3 identify separate price and invalidation defects.
- **R2-F3** — `fix_verified` — The native Fighter 1 commit now leaves the new Amateur at one grit with a cap of four. ApplyPendingStart corrects the granting commit once. The broader regain, rest and trade lifecycle is tracked under R1-F9.

#### Evidence assessment

- **Inspected:** The enrolled mission, AGENTS.md, validation policy, review workflow, developer report, transcript guide, gate receipt and all 18 pending ledger entries.; The 119-file correction from 3d0eba8c9 to f2cb19f72, with particular attention to command ownership, attack planning, handling reactions, reload pricing, feint targeting, presentation and the probes producing the new evidence.; The acceptance ledger, player guide, native session extracts, audio timing manifest, icon catalog, production assignments, integration record and representative native stills.; The existing single-firearm iterative reload, repair alias and native creature-type integrations. The repair changes shared behavior at those boundaries.
- **Executed verification:** The controller receipt identifies H, an unchanged worktree, exit code 0 and 3.3 seconds for Invoke-KmgGate.ps1 -Filter dual-pistols. Production compilation passed and all 27 selected tests passed out of 3,331 registered tests.; The committed native receipt contains 82 development sessions. Of the 31 s4n–s4x sessions on owner UMM 0.33.0, 26 have PASS status and five have FAIL status. All 31 record successful transactions and unchanged owner installation and saves. Individual observations below retain their own outcomes.; The s4k route records native level-up completion, final Dexterity 22, four rolls at +11/+11/+6/+6, and paper cartridges going from six to four during preparation and four to two during the attack. The s4v records show selected repair, desktop auto-use, stale-order refusal and ordinary reload repricing.; The s4r–s4x extracts record exact-item deed behavior, trade variants, interruptions, feint attempts and the turn-based manual reload cycle. A completed session sometimes contains an interrupted or inconclusive case.; I checked the detached HEAD, enrolled mission hash and repair diff. I recomputed the five runtime icon hashes and matched them to both s4o installation receipts. The feat-list and ability-palette stills show the assigned art.
- **Source inspection only:** The equal-count reset, stale loading-step eligibility, single-firearm inline commitment, Lightning Reload repricing and cross-character paper-mode invalidation follow from the production control flow. The supplied sessions do not exercise those exact triggers.; The cached ability binding, armed-marker rollback, desktop post-misfire precheck, humanoid classification, independent natural attack filtering and party-inventory stow check were traced in source. The orphaned armed marker also has a direct native observation.; The catalog validator and its 40 tests are reported by the developer. The supplied controller receipt attests the focused production/domain gate. The icon hash comparison was independently performed during review.
- **Required gaps:** Native observations for an abandoned cartridge reservation, zero-grit single-shot choice, regained-grit Lightning Reload, meaningful haste/Speed and movement controls, and a sustained turn-based sequence.; Natural completion or cancellation across a combat-mode change, an area transition, native Quick Draw respec, and persistence of a completed Amateur trade.; A performed animal feint, performer-specific consumption and turn expiry, Improved Feint action cost, provider Dazzling Display with pistol focus, off-hand touch range, Precise Shot and the ordinary revolver equipment gate.; Gameplay footage for the outstanding rigs and transitions, paired with per-shot in-flight renderer, trail and impact observations and a refused-shot control.
- **Limitations:** This was a read-only review. The controller gate is the execution directly attested at H. Native observations come from the named development artifacts. Only the ledger and native receipt differ between the last s4x producer e8a44b2ee and H.; The foreground shell transcript was withheld. Native evidence available here consists of structured extracts, hashes and committed media. The owner-private audio packet and full raw event streams were outside the snapshot.; Earlier UMM 0.31.1 observations retain that loader identity. The five s4i sessions on 0.31.1 and twelve on 0.33.0 cannot all be attributed to the target loader.; Two ledger attributions need correction. The s4l package identifies producer 24746d4b5, and the unassisted qualifying route is s4k while row 14 still describes s4i as the normally built route. The icon integration README also retains an obsolete native-capture-pending sentence.; The read-only git diff --check reported trailing whitespace at DualPistolFeintProbe.cs line 183. This is nonblocking.

#### Summary

- **Delivered behavior:** A normally leveled Gunslinger can prepare two pistols and sustain the recorded four-shot sequence. The repair also demonstrates selected off-hand repair, a charged manual stow followed by free reload and redraw in turn-based play, ordinary reload repricing protection, per-shot sound-event attribution and installed feat/action icons.
- **Scope reviewed:** Final correction review of draft PR #267 at f2cb19f728495b990a61f378bf4b4216c72013b3 against the enrolled dual-pistols mission, with all 18 pending findings assessed. The repository continuation document supplied investigation context. The controller recorded no amendment to the mission.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge the discharge sound and presentation in context using the private r3 listening packet and the completed visual coverage.; Judge the five final icon exports, including their antialiased-edge differences from the supplied previews.; Determine the draft PR's eventual merge and release disposition.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a24f31-0f57-77c3-9991-099ae9845d64`, duration 1280.4s, response sha256 `813181a421c046fc95ee56ad85207c218c2dc0d933582fa0739d5d04d966261b`, request `kmg-codex-dual-pistols-20261206123209-ddec-r03-2d393f`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f2cb19f728495b990a61f378bf4b4216c72013b3",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The normally built Gunslinger 8 fired four correctly allocated shots, and the focused gate passed at the submitted commit. The final checkpoint still has gameplay defects. A queued deed can validate the wrong pistol, a lost pistol can leave its deed permanently armed, and some reloads can spend ammunition or an enemy opportunity at the wrong point. Required native evidence also remains incomplete.\n\n## Continuation for Claude\n\nStart with the command and reaction boundaries in the findings. Exercise different chamber states when changing the selected pistol, replacing an armed pistol and repricing Lightning Reload. Trace the actual enemy budget reset and the single-pistol iterative reload. Preserve the successful desktop click, selected repair, character creation and four-shot controls.\n\nUse the remaining native sessions for cases that distinguish the competing outcomes. These include an abandoned cartridge reservation, a completed trade across load and respec, an area transition, a full move before attacking, overlapping speed effects, and the missing feint and presentation cases. Correct the ledger against each observation's producer and scope. Use the repository's guarded disposable fixtures and focused gate. The enrolled mission has no owner amendment or later checkpoint. The owner's listening and visual judgments are separate from the outstanding mechanical evidence.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt identifies H, an unchanged worktree, exit code 0 and 3.3 seconds for Invoke-KmgGate.ps1 -Filter dual-pistols. Production compilation passed and all 27 selected tests passed out of 3,331 registered tests.",
      "The committed native receipt contains 82 development sessions. Of the 31 s4n\u2013s4x sessions on owner UMM 0.33.0, 26 have PASS status and five have FAIL status. All 31 record successful transactions and unchanged owner installation and saves. Individual observations below retain their own outcomes.",
      "The s4k route records native level-up completion, final Dexterity 22, four rolls at +11/+11/+6/+6, and paper cartridges going from six to four during preparation and four to two during the attack. The s4v records show selected repair, desktop auto-use, stale-order refusal and ordinary reload repricing.",
      "The s4r\u2013s4x extracts record exact-item deed behavior, trade variants, interruptions, feint attempts and the turn-based manual reload cycle. A completed session sometimes contains an interrupted or inconclusive case.",
      "I checked the detached HEAD, enrolled mission hash and repair diff. I recomputed the five runtime icon hashes and matched them to both s4o installation receipts. The feat-list and ability-palette stills show the assigned art."
    ],
    "inspected": [
      "The enrolled mission, AGENTS.md, validation policy, review workflow, developer report, transcript guide, gate receipt and all 18 pending ledger entries.",
      "The 119-file correction from 3d0eba8c9 to f2cb19f72, with particular attention to command ownership, attack planning, handling reactions, reload pricing, feint targeting, presentation and the probes producing the new evidence.",
      "The acceptance ledger, player guide, native session extracts, audio timing manifest, icon catalog, production assignments, integration record and representative native stills.",
      "The existing single-firearm iterative reload, repair alias and native creature-type integrations. The repair changes shared behavior at those boundaries."
    ],
    "limitations": [
      "This was a read-only review. The controller gate is the execution directly attested at H. Native observations come from the named development artifacts. Only the ledger and native receipt differ between the last s4x producer e8a44b2ee and H.",
      "The foreground shell transcript was withheld. Native evidence available here consists of structured extracts, hashes and committed media. The owner-private audio packet and full raw event streams were outside the snapshot.",
      "Earlier UMM 0.31.1 observations retain that loader identity. The five s4i sessions on 0.31.1 and twelve on 0.33.0 cannot all be attributed to the target loader.",
      "Two ledger attributions need correction. The s4l package identifies producer 24746d4b5, and the unassisted qualifying route is s4k while row 14 still describes s4i as the normally built route. The icon integration README also retains an obsolete native-capture-pending sentence.",
      "The read-only git diff --check reported trailing whitespace at DualPistolFeintProbe.cs line 183. This is nonblocking."
    ],
    "required_gaps": [
      "Native observations for an abandoned cartridge reservation, zero-grit single-shot choice, regained-grit Lightning Reload, meaningful haste/Speed and movement controls, and a sustained turn-based sequence.",
      "Natural completion or cancellation across a combat-mode change, an area transition, native Quick Draw respec, and persistence of a completed Amateur trade.",
      "A performed animal feint, performer-specific consumption and turn expiry, Improved Feint action cost, provider Dazzling Display with pistol focus, off-hand touch range, Precise Shot and the ordinary revolver equipment gate.",
      "Gameplay footage for the outstanding rigs and transitions, paired with per-shot in-flight renderer, trail and impact observations and a refused-shot control."
    ],
    "source_inspection_only": [
      "The equal-count reset, stale loading-step eligibility, single-firearm inline commitment, Lightning Reload repricing and cross-character paper-mode invalidation follow from the production control flow. The supplied sessions do not exercise those exact triggers.",
      "The cached ability binding, armed-marker rollback, desktop post-misfire precheck, humanoid classification, independent natural attack filtering and party-inventory stow check were traced in source. The orphaned armed marker also has a direct native observation.",
      "The catalog validator and its 40 tests are reported by the developer. The supplied controller receipt attests the focused production/domain gate. The icon hash comparison was independently performed during review."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "15",
        "17",
        "21",
        "23",
        "27"
      ],
      "actual": "Stunning Shot and Death's Shot call IsAvailableFor before reading BoundTo. Availability resolves the current toggle, then delivery checks only whether the bound item is held. The two-loaded-pistol fixture hides this mismatch. The constructor binding is also overwritten by a second command using the same AbilityData and skipped for the saved Overhaul repair alias.",
      "blocking_rationale": "A valid queued deed can fail because the other pistol is empty. The reverse change can authorize arming a pistol that became ineligible.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Eligibility and delivery use the exact pistol belonging to the individual command, including when a saved action slot is used.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Deeds/StunningShotAbilityLogic.cs",
        "line": 49
      },
      "priority": "P1",
      "requested_correction": "Use the owning command's bound item for eligibility and delivery. Cover reused ability data, cancellation, return to one firearm and the supported repair alias.",
      "requested_evidence": "Queue each armed deed for a loaded off hand with an empty main hand, then switch the toggle. Repeat with the bound pistol becoming ineligible. Exercise repeated commands from the same action slot and record the item, marker and cost.",
      "title": "Queued deeds still validate a different pistol from the one they arm",
      "trigger": "Queue Stunning Shot or Death's Shot for the loaded off hand, then select the empty main hand before delivery."
    },
    {
      "acceptance_ids": [
        "14",
        "19",
        "20",
        "21",
        "27"
      ],
      "actual": "Observe increments the generation only when a sampled remaining count rises. The recorded simulated refresh deliberately exposes 5 \u2192 4 \u2192 5. A real reset from five remaining to five remaining, or a spend and refill between samples, leaves the generation unchanged. Dispatch can then charge the new budget. An undispatched entry can also become Done solely by age, which its waiter reads as resolved.",
      "blocking_rationale": "A previous turn's stow can take the foe's first opportunity of the new turn. An elapsed deadline can also let dependent handling proceed without an observed reaction decision.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A reservation expires with its originating native budget. A dependent action proceeds after the reaction is taken or definitively declined.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs",
        "line": 90
      },
      "priority": "P1",
      "requested_correction": "Track the actual budget reset or turn boundary and distinguish an unresolved timeout from a native refusal. Preserve the verified holster-before-load ordering.",
      "requested_evidence": "Carry an undispatched reservation across a native refresh with the same observed count on both sides. Record its disposition and the first legitimate reaction under the new budget. Also delay a still-eligible reaction beyond the waiting deadline.",
      "title": "Opportunity reservations can still cross an undetected budget reset",
      "trigger": "A handling reaction is pending when the foe begins a new turn with the same remaining opportunity count."
    },
    {
      "acceptance_ids": [
        "15",
        "23",
        "27",
        "28"
      ],
      "actual": "Both s4r replacement-after-arm cases finish with armed=true after both replacement-loadout shots. The marker has unlimited duration, both guns fail ArmedAllows, and an existing marker prevents rearming. In the opposite failure path, StunningShotAttackHandler recreates a rolled-back marker without restoring its pistol reference.",
      "blocking_rationale": "Losing or selling the original pistol can disable the deed for subsequent weapons. A rolled-back Stunning Shot can instead become consumable by the wrong gun.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A player can safely cancel or recover a deed whose pistol is gone. A marker restored after a failed effect retains its original item.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Actions/DualPistolActionBinding.cs",
        "line": 64
      },
      "priority": "P1",
      "requested_correction": "Provide a safe end or rearm path for an orphaned marker and preserve the item binding when restoring a marker after failure.",
      "requested_evidence": "Replace and relinquish the armed pistol, then arm and use the deed with the replacement through ordinary controls. For Stunning Shot, record the binding and grit following a rolled-back effect.",
      "title": "An armed deed can become unusable after its pistol is lost",
      "trigger": "Replace the chosen pistol after arming and dispose of it, or encounter a failed Stunning Shot effect after its marker has been removed."
    },
    {
      "acceptance_ids": [
        "13",
        "15",
        "19",
        "20",
        "21"
      ],
      "actual": "The Lightning Reload constructor prices the current plan. After waiting for the holster, Deliver calls Execute with the item alone. Execute reevaluates the ammunition and checks availability without comparing the new action or profile with the original price.",
      "blocking_rationale": "A character without matching Rapid Reload can load loose ammunition under a Free command when that Lightning Reload costs a Swift action.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Explicit Lightning Reload commits the ammunition profile and action for which the command was priced, or refuses before spending its allowance.",
      "id": "R3-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Deeds/LightningReloadAbilityLogic.cs",
        "line": 72
      },
      "priority": "P1",
      "requested_correction": "Bind and revalidate the explicit deed's price and ammunition along with its item before applying the round marker or consuming inventory.",
      "requested_evidence": "Queue a Free paper Lightning Reload without Rapid Reload, switch to loose ammunition during the holster reaction and compare with an unchanged control. Record the command cost, marker, chamber and both ammunition counts.",
      "title": "Explicit Lightning Reload can commit a Swift reload at its earlier Free price",
      "trigger": "Change paper-cartridge mode while an explicit Lightning Reload waits for its holster reaction."
    },
    {
      "acceptance_ids": [
        "13",
        "15",
        "19",
        "27"
      ],
      "actual": "Finish checks ReloadQueuedPlanBinding.IsCurrent against one static PaperModeRevision. Every character's paper-toggle setter increments that revision, including calls that leave the setting at the same value.",
      "blocking_rationale": "An unrelated party member can cause an already priced reload to finish empty after the reloader has spent the action or provoked an enemy.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A reload remains valid when its own caster, item, profile, price and supply remain valid.",
      "id": "R3-F3",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs",
        "line": 202
      },
      "priority": "P1",
      "requested_correction": "Scope delivery invalidation to the relevant caster and actual mode change while retaining the same-caster repricing protection.",
      "requested_evidence": "While A waits for a reaction, toggle B's paper mode and show A loading once at the original price. Repeat with A changing mode and show the intended refusal.",
      "title": "Another character's ammunition toggle cancels a valid reload",
      "trigger": "Character B changes Use Paper Cartridges during character A's reload."
    },
    {
      "acceptance_ids": [
        "24",
        "25"
      ],
      "actual": "IsHumanoid returns immediately from a type-name prefix test whenever Blueprint.Type has a name. The native type inventory includes Goblin. That name fails the prefix test, so an intelligent goblin receives the nonhumanoid +4 DC adjustment. The race fallback is never consulted for that target.",
      "blocking_rationale": "The wrong defense changes whether a performed, grit-paid feint succeeds against ordinary humanoid enemies.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The nonhumanoid modifier follows the creature's actual rules classification.",
      "id": "R3-F4",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs",
        "line": 180
      },
      "priority": "P1",
      "requested_correction": "Use verified native creature-type facts or an equivalent rules mapping for humanoids. The repository's native person-targeting contract provides a comparison.",
      "requested_evidence": "Feint a native goblin and a verified intelligent nonhumanoid with recorded BAB, Wisdom, Perception and creature facts. Show the expected four-point difference after accounting for their defenses.",
      "title": "Gun Twirling treats species names as humanoid classification",
      "trigger": "Use Gun Twirling against an intelligent humanoid whose native blueprint type is named Goblin."
    },
    {
      "acceptance_ids": [
        "13",
        "19",
        "20",
        "27",
        "29"
      ],
      "actual": "The single-firearm iterative path calls ReloadTestMusketRuntime.Execute. That method queues ProvokeHandling and immediately commits the reload. The caller then returns to the native attack. The new waiting path applies to the dual-pistol command.",
      "blocking_rationale": "A single-pistol shooter can expend the cartridge and make the iterative attack before an incapacitating reload reaction resolves.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An ordinary provoking early-pistol reload resolves its reactions before the next shot, including when the other hand is already free.",
      "id": "R3-F5",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/FreeActionFullAttackReloadPatch.cs",
        "line": 190
      },
      "priority": "P1",
      "requested_correction": "Apply the same reaction-before-commit boundary to the supported single-pistol iterative path.",
      "requested_evidence": "Use one pistol and a free hand for a two-shot sequence beside a threatening foe. Record the second reload, its reaction, chamber, inventory and second roll for an incapacitated shooter and a surviving control.",
      "title": "A single-pistol iterative reload still commits before its reaction",
      "trigger": "A shooter makes a second attack with the same early pistol and needs a free ordinary reload while threatened."
    },
    {
      "acceptance_ids": [
        "9",
        "14",
        "16",
        "27"
      ],
      "actual": "CreateAutoUse calls MayConstructAttack before CreateAttack installs the new player-order context. ConstructionAuthorizes consequently returns false for the held-back pistol. When the partner cannot fire immediately, the click takes the reload branch even though the fresh attack order could use the loaded pistol.",
      "blocking_rationale": "An explicit enemy click can spend an ammunition unit and a reload action on the partner instead of firing the loaded Broken pistol.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A fresh enemy click evaluates the attack with the authorization that this player order can supply. A preview or stale order cannot release the hold.",
      "id": "R3-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs",
        "line": 140
      },
      "priority": "P1",
      "requested_correction": "Make the desktop attack-versus-reload decision using the proposed order's exact items and epochs, with hold release still conditional on actual submission.",
      "requested_evidence": "Manually reload a Broken pistol after a misfire, leave its partner empty with only a paid reload available, then click an enemy with Reload Firearm on auto-use. Compare the retained command, shot and costs with a preview.",
      "title": "Desktop auto-use can misclassify a fresh attack after a misfire",
      "trigger": "The only immediately fireable pistol is loaded and still requires a new player order after breaking."
    },
    {
      "acceptance_ids": [
        "12",
        "16",
        "29"
      ],
      "actual": "PlanFullAttack first retains Other slots, then excludes Other when calculating anyAffordable and clears the whole list if neither pistol has a round. MayConstructAttack likewise considers only the two pistols. The existing other-limb test gives both pistols a loaded round.",
      "blocking_rationale": "The pistol planner can cancel a legal independent melee attack already scheduled by the engine.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An existing native attack that uses neither pistol keeps its place when the firearms cannot fire.",
      "id": "R3-F7",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackPlanPolicy.cs",
        "line": 172
      },
      "priority": "P2",
      "requested_correction": "Preserve independently legal native slots through both construction and filtering. This requires no new limb or reload capability.",
      "requested_evidence": "Use a native schedule containing a bite and two unavailable pistols against a target in melee reach. Show only the independent attack, with both chambers and inventory preserved.",
      "title": "Filtering two unusable pistols also removes an independent native attack",
      "trigger": "A character with an existing bite attack is in melee reach and both held pistols are empty or Wrecked."
    },
    {
      "acceptance_ids": [
        "4",
        "20",
        "29"
      ],
      "actual": "The active-slot hook waits a frame and recognizes a stow only if Game.Player.Inventory contains the departed item. A non-party unit can put a weapon in its own inventory. Conversely, the destination alone cannot distinguish a forced transfer into the party bag. The new fixture explicitly adds or removes the sword from that bag.",
      "blocking_rationale": "The general sheathing rule can miss a volun

---

<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r03-review part=2/2 sha256=cca6401b71c40418e07ca4b01b62a62daa7ff7f3be260096a4adea4a38dfebd8 -->
_Part 2 of 2._

tary stow or charge a reaction for an involuntary departure.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An actual voluntary active-hand stow provokes once for the unit performing it. A forced removal does not spend a foe's opportunity.",
      "id": "R3-F8",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs",
        "line": 191
      },
      "priority": "P2",
      "requested_correction": "Identify the actual equipment operation and the unit's inventory when classifying a stow. Preserve the working set-switch and draw behavior.",
      "requested_evidence": "Trace an active-slot stow into the actor's own inventory and an actual forced removal. Record the operation, item, destination and reactions.",
      "title": "Party-bag membership does not identify a voluntary stow",
      "trigger": "A non-party combatant stows a weapon through an active slot into its own inventory."
    },
    {
      "acceptance_ids": [
        "14",
        "19",
        "20",
        "27"
      ],
      "actual": "After the holster wait, ordinary Reload Firearm checks the actor and passes the availability captured before the wait straight to ProvokeReload. The exact item, inventory and price are evaluated again only in Finish, after the second reaction.",
      "blocking_rationale": "A foe can lose a second opportunity, or incapacitate the actor, for a loading step that could never start.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "After a holster reaction, the loading step provokes only if the bound reload is still legal and can begin.",
      "id": "R3-F9",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs",
        "line": 109
      },
      "priority": "P1",
      "requested_correction": "Revalidate the bound item and priced plan before offering the loading reaction, then revalidate at commitment.",
      "requested_evidence": "Have another actor consume the last matching cartridge during the holster reaction. Show one holster reaction, an empty chamber and the foe's remaining opportunity. Retain the two-reaction control with ammunition available.",
      "title": "A reload that became impossible can still provoke its loading reaction",
      "trigger": "The shared cartridge supply runs out while the actor survives the holster reaction."
    },
    {
      "acceptance_ids": [
        "9",
        "11",
        "14",
        "16",
        "21",
        "22"
      ],
      "actual": "The planner now retains contingent slots and distinguishes present from regainable grit. The s4r scarce-cartridge fixture starts both guns empty, plans only primary and spends the sole cartridge before the misfire. The recorded critical-regain case uses an ordinary free paper reload.",
      "blocking_rationale": "Neither observation exercises the scheduling failure that motivated the repair: a predicted reload going unused while the other hand still has a legal slot.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A later scheduled attack can use an unspent shared cartridge at its own penalty. Single-shot selection uses current grit, and a later Lightning Reload may use newly regained grit.",
      "id": "R1-F2",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolRound5Probe.cs",
        "line": 192
      },
      "priority": "P1",
      "requested_correction": "Exercise the original two-loaded-pistol case and the distinct present-versus-future grit branches.",
      "requested_evidence": "With Improved TWF, two loaded pistols and one spare, make the primary misfire before its predicted reload and show the later off-hand reload and roll. Also show the loaded-secondary single attack at zero grit and a later Lightning-only reload after a qualifying regain.",
      "title": "The scarce-cartridge test spends the reservation it was meant to leave unused",
      "trigger": "An early misfire makes the primary's predicted reload unnecessary during an alternating full attack."
    },
    {
      "acceptance_ids": [
        "14",
        "16",
        "17",
        "27",
        "28"
      ],
      "actual": "Movement, death, target loss and replacement now have useful observations. The mode-switch case ends with commandFinished=false and actorCommandsIdle=false. Before the next shot the probe leaves combat, calls InterruptAll and sets the primary loaded. An area transition was never exercised.",
      "blocking_rationale": "The follow-up shot cannot establish that the transition itself released the command or preserved a usable loadout.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A mode or area transition preserves both items and reaches a natural completion or cancellation boundary from which the next ordinary action works.",
      "id": "R1-F5",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolCancelProbe.cs",
        "line": 162
      },
      "priority": "P1",
      "requested_correction": "Observe recovery before fixture cleanup and use an authorized fixture with a reachable area transition.",
      "requested_evidence": "Track the old command, both item references, chambers and inventory through each transition. Issue the next ordinary action without an intervening forced interrupt or chamber write.",
      "title": "Area change and unaided mode-transition recovery remain open",
      "trigger": "Change combat mode or area while a two-pistol sequence is in progress."
    },
    {
      "acceptance_ids": [
        "8",
        "28"
      ],
      "actual": "The standard and Mysterious Stranger trades, prior Extra Grit rank, cancelled preview and Keep choice are now distinguished. The completed exchange has no cold-load or native respec observation. The daily pool control directly invokes resource restoration and a rest notification.",
      "blocking_rationale": "A trade that appears correct at Commit can still restore an Amateur-only deed, duplicate a rank or leave stale grit ownership when the unit is rebuilt.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Saved and respecced characters retain exactly the deed sources, Extra Grit ranks and pool appropriate to the final build.",
      "id": "R1-F9",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 36
      },
      "priority": "P1",
      "requested_correction": "Continue the successful trade fixture through save/load and a real respec. Distinguish the normal Amateur regain and rest paths from the direct notification control.",
      "requested_evidence": "Record Amateur, Quick Clear, Extra Grit ranks, current grit and cap after reload and respec. On the Amateur route show a qualifying regain and ordinary successful rest.",
      "title": "The Amateur exchange has no post-trade persistence or respec result",
      "trigger": "Reload or respec a character who exchanged Amateur Gunslinger for an additional Extra Grit rank."
    },
    {
      "acceptance_ids": [
        "24",
        "25"
      ],
      "actual": "The trained and untrained defenses, invisible performer, range bracket and mindless zombie produced distinguishing observations. The bear and dire-wolf attempts ended before the command started. The bear row has Intelligence 2, no Bluff check and no grit change.",
      "blocking_rationale": "The performed ability's animal-Intelligence modifier remains unverified.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A valid animal-intelligence target receives the applicable defense adjustment and a performed attempt spends one grit.",
      "id": "R1-F11",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 62
      },
      "priority": "P1",
      "requested_correction": "Isolate a native animal encounter in which the command reaches delivery.",
      "requested_evidence": "Record the target's Intelligence, defense inputs, delivered DC, roll, grit delta and effect alongside a reachable control.",
      "title": "Neither animal feint reached the check",
      "trigger": "Use the feat against a visible, reachable creature with Intelligence 1 or 2."
    },
    {
      "acceptance_ids": [
        "7",
        "24",
        "25"
      ],
      "actual": "Two caster-owned buffs coexist. The provider session shows the Greater Feint buff and ranged consumption with an ownership control. The two-performer case stops before consumption or expiry, and the Improved Feint command bypasses cooldowns. Greater's affected attack is also unobserved.",
      "blocking_rationale": "Buff presence cannot establish who receives the benefit, when it ends, or which action Improved Feint spends.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each performer's effect is consumed or expires independently. Owned improvements change their specific action or attack.",
      "id": "R1-F12",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 63
      },
      "priority": "P1",
      "requested_correction": "Carry the two-performer fixture through actual turns and exercise the provider improvements under ordinary action costs.",
      "requested_evidence": "Consume one performer's effect, observe the other's expiry, compare standard and Improved Feint budgets, and record an eligible follow-up under Greater Feint.",
      "title": "Feint expiry, independent consumption and Improved Feint cost are unqualified",
      "trigger": "Two performers feint one enemy, or a provider feat changes the action or subsequent attack."
    },
    {
      "acceptance_ids": [
        "1",
        "2",
        "4",
        "5",
        "6",
        "28"
      ],
      "actual": "The s4x turn carries a charged stow, free paper reload, free redraw and one attack. The migrated character's provider prerequisite and fact removal/reapplication were observed. Its real respec and resulting draw behavior remain unobserved. Shield and excluded-item cost controls are still listed as offline.",
      "blocking_rationale": "Direct fact removal does not exercise the preview and unit rebuild that can leave stale provider ownership or a free-draw entitlement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "After migration and respec, actual drawing and provider prerequisites follow the character's committed Quick Draw ownership.",
      "id": "R1-F15",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 34
      },
      "priority": "P1",
      "requested_correction": "Complete the migrated character's actual equipment and respec checks. Reuse the successful manual-cycle observations.",
      "requested_evidence": "Record preview, committed respec, provider prerequisite and an actual draw before and after removal or reapplication. Include representative shield or excluded-item costs and the inventory-doll path.",
      "title": "Quick Draw's manual cycle is demonstrated, but its respec path remains open",
      "trigger": "Respec a saved fallback owner after installing Proper Flanking 2."
    },
    {
      "acceptance_ids": [
        "10",
        "11",
        "12",
        "13",
        "14",
        "22"
      ],
      "actual": "The TWF totals and mid-sequence handling-loss controls improved. The haste/Speed probe reports two planned attacks in all four configurations. The movement probe requests 1.5 m and then forces a full attack. The BAB 6 longbow Manyshot control records two ordinary attack rolls without an extra-projectile or damage observation.",
      "blocking_rationale": "These controls cannot distinguish nonstacking from an unaffordable extra attack, or establish the action left after a full move. Roll count alone cannot identify Manyshot's additional arrow.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Speed effects add one eligible attack overall, normal movement constrains the available attack, and Manyshot adds its bow effect only where eligible.",
      "id": "R1-F16",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolRound5Probe.cs",
        "line": 218
      },
      "priority": "P1",
      "requested_correction": "Give the speed fixture enough legal reloads to expose an extra shot. Use ordinary attack selection after movement and observe Manyshot at its actual effect boundary.",
      "requested_evidence": "Compare plain, haste, Speed and combined schedules and rolls. Record the budget after a move exceeding five feet, a sustained turn-based sequence, and matched pistol/bow Manyshot projectile or damage events.",
      "title": "Speed stacking, full-move limits and Manyshot still lack distinguishing controls",
      "trigger": "Choose an attack after movement or combine a Speed pistol with haste."
    },
    {
      "acceptance_ids": [
        "7",
        "18",
        "19",
        "23",
        "29"
      ],
      "actual": "The paper swap/misfire and Twin Shot hit counts are demonstrated. Both recorded touch-range cases contain only a primary-hand roll. Precise Shot was added in a feat bundle. The provider probe grants Dazzling Display and casts Feint. The revolver probe inserts the second item directly and reports secondHeld=true.",
      "blocking_rationale": "Those observations cannot establish off-hand touch AC, the firing-into-melee modifier, actual provider Dazzling Display or the player-facing revolver equipment restriction.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The firing item receives the correct range and feat effects, a pistol-focused character can perform Dazzling Display on the supported stack, and the existing revolver equipment gate works.",
      "id": "R1-F17",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolPerItemProbe.cs",
        "line": 128
      },
      "priority": "P1",
      "requested_correction": "Exercise the remaining effects individually and correct the ledger's per-hand attribution.",
      "requested_evidence": "Record off-hand target AC inside and outside the increment, matched Precise Shot firing-into-melee rolls, a performed pistol-focused provider Dazzling Display and an ordinary inventory attempt at the revolver restriction.",
      "title": "Several per-item and provider claims exceed the observed actions",
      "trigger": "Fire the off hand across the first range increment, fire into melee, use provider Dazzling Display, or equip a revolver through inventory."
    },
    {
      "acceptance_ids": [
        "26",
        "27",
        "29"
      ],
      "actual": "The clips cover the three pistol model families and a Small rig. The receipt retains launch hand, muzzle distance and roll, but its generator drops flightFrames and damage streams. Remaining body variants, movement, target turns, equipment transitions and inventory presentation lack the required paired evidence.",
      "blocking_rationale": "A launch record and stills cannot show that the inherited bolt stays hidden throughout flight or that the correct shot produces the impact during ordinary play.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Gameplay-camera footage follows each firing hand through visible discharge, hidden projectile flight and the corresponding hit or miss across supported presentation cases.",
      "id": "R1-F19",
      "location": {
        "file": "tools/make_dual_pistols_native_receipt.py",
        "line": 6
      },
      "priority": "P1",
      "requested_correction": "Retain a compact per-shot flight and impact record and capture the missing supported rigs and gameplay transitions.",
      "requested_evidence": "Pair command, item, hand and muzzle cue with renderer/trail state through flight, impact and pool reuse. Include idle, movement, target turn, draw/stow, inventory, a refused shot and the visible crossbow control.",
      "title": "The visual packet still ends at launch for required cases",
      "trigger": "Inspect an alternating pair of shots in motion or after a target turn or equipment change."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "Selected repair, Quick Clear and the two-loaded-gun armed-deed cases improved. Delivery still tests the live toggle before it validates the bound pistol, and the new binding is shared by commands that reuse AbilityData."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "Native observations distinguish perception training, invisibility, range and the reviewed zombie. Both animal attempts stopped before delivery."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "Two effects coexist and the provider ranged control distinguishes consumption. Independent expiry, Improved's action cost and Greater's actual follow-up remain open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F13",
      "rationale": "The s4k route removed the initial Dexterity write, completed native point buy and all eight level commits, waited for ordinary cooldowns and submitted the four-roll attack. It records final attributes, attack bonuses and both preparation reloads."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F15",
      "rationale": "The s4x one-turn manual cycle establishes the stow cost. The migrated character was tested by removing and reapplying facts, leaving native respec and actual post-respec drawing open."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F16",
      "rationale": "The corrected \u22124/\u22124 totals and handling-loss observations stand. The speed comparison never exposes an extra attack, the move is only 1.5 m, and the bow roll count does not distinguish Manyshot."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F17",
      "rationale": "The paper round and Twin Shot controls now distinguish the original cases. Per-hand touch range, Precise Shot, provider Dazzling Display and the normal revolver gate still lack the claimed outcomes."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F18",
      "rationale": "The s4k per-shot records identify each emitting model, playing ID and Unity frame. Packet r3 maps each post's UTC to a capture offset and video frame, so the owner can listen in context. The whole-device peak establishes timing only. The refused-shot presentation control remains in R1-F19."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F19",
      "rationale": "The three model families, Small rig and hand-specific launches are represented. The required remaining rigs, transitions and continuous flight-to-impact observations are missing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The source changes support contingent slots and current-grit single attacks. The s4r fixture spends its only cartridge before misfiring, so it cannot establish the abandoned-reservation behavior. The observed regain does not exercise Lightning Reload."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F20",
      "rationale": "The five installed hashes match the final exports, the ten exact consumers have late bindings, and the provider's Quick Draw retains its own assignment. Native selection and palette stills establish integration. Final pixel approval belongs to the owner."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The epoch comparison survives release of the suppression flags. In staleAfterRecovery the old order fired only the partner and kept the recovered primary loaded. The fresh order fired both."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "Movement, death, out-of-reach target and replacement now have interruption observations. The mode-change case needed fixture cleanup before the follow-up, and no area transition was observed."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "First- and later-shot interruption and explicit Lightning holster interruption now have convincing native controls. Budget generation still depends on observing a numerical rise. The simulated refill exposed that rise and did not test an indistinguishable reset."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The standard and Mysterious Stranger results distinguish the deed sources and the rank change from one to two. Cancel and Keep also work in the observed preview. Persistence and respec of the committed trade remain open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The actual desktop ClickUnitHandler retained UnitAttack and fired the loaded main hand in the one-empty case. With both empty it retained a self-targeted UnitUseAbility, loaded the main hand and consumed one load. R3-F6 covers a different post-misfire branch."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "For ordinary Reload Firearm, changing away from paper during the wait left the chamber empty and all inventory counts at four. The unchanged control loaded once and reduced paper to three. R3-F2 and R3-F3 identify separate price and invalidation defects."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "The native Fighter 1 commit now leaves the new Amateur at one grit with a cap of four. ApplyPendingStart corrects the granting commit once. The broader regain, rest and trade lifecycle is tracked under R1-F9."
    }
  ],
  "request_id": "kmg-codex-dual-pistols-20261206123209-ddec-r03-2d393f",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A normally leveled Gunslinger can prepare two pistols and sustain the recorded four-shot sequence. The repair also demonstrates selected off-hand repair, a charged manual stow followed by free reload and redraw in turn-based play, ordinary reload repricing protection, per-shot sound-event attribution and installed feat/action icons.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the discharge sound and presentation in context using the private r3 listening packet and the completed visual coverage.",
      "Judge the five final icon exports, including their antialiased-edge differences from the supplied previews.",
      "Determine the draft PR's eventual merge and release disposition."
    ],
    "scope_reviewed": "Final correction review of draft PR #267 at f2cb19f728495b990a61f378bf4b4216c72013b3 against the enrolled dual-pistols mission, with all 18 pending findings assessed. The repository continuation document supplied investigation context. The controller recorded no amendment to the mission.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
