<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r02-review part=1/2 sha256=b2f4c2482f4add9c2b8dd9acd5a343570e9d4824ad200b1235ed304dcce10505 -->
_Part 1 of 2._

### Codex GPT-6.2 Astra — review — round 2 — candidate `3d0eba8c9a`

**Decision:** `changes_required` — The target-loader run demonstrates four shots and two mid-sequence reloads from an eight-level Gunslinger. The candidate still permits a deed to use the wrong pistol, discards legal attacks when a planned reload goes unused, and can commit ammunition before an interrupting reaction resolves. Several required native observations also remain open.

Continuation for Claude

Trace an ordinary desktop attack click with Reload Firearm on auto-use, then follow the selected item, ammunition plan and order through delivery. Exercise the scarce-cartridge and post-recovery cases in the findings. Resolve provoking handling before committing its reload, including on the first shot. Check the Amateur's starting pool at character creation.

Retain the successful level-up, provider migration, arithmetic and loader observations with their original producers. Complete the missing manual cycle, respec, feint, per-item, lifecycle and presentation cases with the smallest guarded scenarios that distinguish the expected outcomes. Correct the ledger where it overstates coverage. Use the repository's focused gate and authorized disposable fixtures. The enrolled early-pistol and general Quick Draw scope, installation and save protections, owner art decisions, and draft-PR boundary continue to apply.

#### Findings

**R2-F1** · P1 · defect · blocks readiness — The desktop auto-use branch drops dual-pistol commands
- Location: `src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs:134`; acceptance: 9, 14, 21
- Trigger: Click an enemy while holding two early pistols with Reload Firearm on auto-use and an eligible empty chamber.
- Expected: The attack click reaches a legal dual-pistol attack or reload sequence and preserves its target and action cost.
- Actual: The patched desktop cast branch calls CreateAutoUse. For Reload Firearm it requires Resolve, which calls the single-firearm resolver and rejects two marked pistols. The adapter returns null and Submit ignores a null command. The route and order probes call CreateAttack directly, bypassing this branch.
- Why it blocks / does not: A normal player input path can discard the order precisely when an empty pistol makes auto-use available.
- Requested correction: Handle two supported pistols on the desktop auto-use branch, preserving the existing single-firearm input behavior.
- Requested evidence: Invoke the native ClickUnitHandler on an enemy with auto-use available. Record the command retained, target, firing items, rounds and action expenditure with one empty pistol and with both empty.

**R1-F1** · P1 · defect · blocks readiness — Several deeds lose the selected pistol before their effect resolves
- Location: `src/KingmakerGunslinger/Deeds/StunningShotAttackHandler.cs:37`; acceptance: 15, 17, 21, 23, 27
- Trigger: Arm Stunning Shot for the off-hand pistol before a main-hand shot, or change the selected gun while Quick Clear or Lightning Reload is queued.
- Expected: The pistol chosen for the action remains its target through commitment. A change that invalidates the choice is handled before applying the effect or spending its resources.
- Actual: Ordinary Reload Firearm now binds an item. Quick Clear and explicit Lightning Reload still select again at delivery. Stunning Shot and Death's Shot check the selected gun when arming, then store a caster buff whose attack handler accepts any exact firearm. Quick Clear's unavailable text still tells the player to equip exactly one Broken firearm.
- Why it blocks / does not: The main hand can consume a deed armed for the off hand. A queued maintenance deed can also spend grit or its round allowance on a different gun.
- Requested correction: Carry the selected instance through queued and armed deeds, and make the unavailable reason accurate for two pistols.
- Requested evidence: Arm an off-hand deed and fire the main hand first. Also change the toggle or replace the selected item during a queued maintenance deed. Record both item identities, the affected target, costs and marker consumption. Include an actual selected-gun repair.

**R1-F2** · P1 · defect · blocks readiness — A predicted reload can consume another hand's place in the schedule
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackPlanPolicy.cs:132`; acceptance: 9, 10, 11, 12, 14, 16, 21, 22
- Trigger: An earlier slot loses its ability to reload after planning, or the unit's grit changes before a later slot.
- Expected: Each scheduled slot keeps its hand and penalty. A reload that never happened leaves its cartridge available to a later legal slot. A single attack uses a gun that can fire now.
- Actual: PlanFullAttack spends shared ammunition on predicted reloads and permanently removes later slots. With both guns loaded, Improved TWF and one spare cartridge, it reserves the spare for the next primary attack and removes the second off-hand attack. If the primary then misfires, its reservation goes unused and the off-hand slot is already gone. Single-attack selection also treats regainable grit as available now. It can choose an empty primary at zero grit despite a loaded secondary. Conversely, future Lightning Reload eligibility is evaluated only at current grit.
- Why it blocks / does not: A healthy pistol loses an attack that its own schedule, the remaining ammunition and live grit allow.
- Requested correction: Distinguish present single-shot feasibility from possible later reloads. Preserve enough of the native schedule to use unspent ammunition or newly regained grit at the correct slot.
- Requested evidence: Record the scarce-cartridge misfire sequence, an empty-primary/loaded-secondary single attack at zero grit, and a later Lightning Reload enabled by an earlier qualifying hit. Show the original schedule, rolls, penalties and actual inventory deltas.

**R1-F4** · P1 · defect · blocks readiness — Successful recovery makes an old dual order usable again
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:254`; acceptance: 16, 19, 27
- Trigger: A dual order captured before a misfire executes after the same pistol has been recovered and reloaded.
- Expected: Recovery permits fresh work on the item. A command captured before its degradation remains stale for that item after recovery.
- Actual: Authorizes detects the epoch mismatch, but Held rejects an unauthorized item only while IsSuppressed or RequiresOrder is true. Committed recovery clears both flags while retaining the newer epoch. The pre-break dual order can consequently use the recovered gun. The submitted stale-order case stops while suppression is still set.
- Why it blocks / does not: A command issued before degradation can fire the recovered pistol without a fresh decision. This breaks the repository's committed-recovery contract.
- Requested correction: Enforce the captured item and epoch independently of the current suppression flags. Include the dual order in cancellation and native force-finish handling.
- Requested evidence: Queue an order, degrade its pistol, complete Quick Clear or repair, reload, and exercise the old order before a fresh order. Include a cancelled or turn-based force-finished order and record which item can discharge.

**R1-F6** · P1 · defect · blocks readiness — Handling can commit while its reactions are still outstanding
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:505`; acceptance: 14, 19, 20, 21, 27
- Trigger: The first shot needs a free reload, a later reaction outlasts its timeout, or a Gun Twirling holster enables explicit Lightning Reload.
- Expected: Each provoking action resolves against the enemy's applicable budget before its dependent action commits. An incapacitating holster reaction can stop loading, including when the reload itself is nonprovoking.
- Actual: The first attack commits its inline reload immediately. Later attacks proceed after a three-second deadline even with an unresolved ticket, and explicit reload delivery calls Finish after its six-second timeout. Explicit Lightning Reload enqueues the holster reaction and then commits the marker and ammunition. The queue checks the enemy's count at reservation, but records no originating round and calls ForceAttackOfOpportunity against the live budget later.
- Why it blocks / does not: An actor can load or fire before an incapacitating reaction. A delayed reaction can compete with firing or consume an opportunity after the enemy's budget refreshes.
- Requested correction: Resolve or definitively decline the actual reactions before committing dependent handling. Preserve the originating budget through delays and treat holstering, reloading and firing in their actual order.
- Requested evidence: Trace the first and a later shot, explicit Lightning Reload, a delayed or round-crossing reaction, and a foe that incapacitates during the holster. Record the provoking source, enemy budget, reaction outcome, marker, chamber and inventory in order.

**R2-F2** · P1 · defect · blocks readiness — A delayed reload can change ammunition and action cost after the command is priced
- Location: `src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs:171`; acceptance: 13, 14, 15, 19, 20
- Trigger: Change Use Paper Cartridges or lose a reload-speed capability while Reload Firearm waits for a reaction.
- Expected: The ammunition profile, action and item paid for by the command still match when the transaction commits.
- Actual: Begin checks ReloadQueuedPlanBinding before yielding for reactions. Finish reevaluates the same item and commits the new plan after checking only IsAvailable. Switching away from paper during the wait can load loose ammunition under the already selected free action.
- Why it blocks / does not: The player can receive a slower reload at the price of a faster one and consume ammunition different from the queued choice.
- Requested correction: Validate the bound plan at final commitment after any yield. If its cost or ammunition changed, cancel or obtain a new correctly priced command.
- Requested evidence: Begin a free paper reload beside a threatening enemy, change ammunition mode while its reaction is outstanding, and record action cost, both inventory profiles and the chamber. Include an unchanged-mode control.

**R1-F5** · P1 · evidence_gap · blocks readiness — Cancellation and transition recovery remain unverified
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:59`; acceptance: 14, 16, 17, 22, 27, 28
- Trigger: The player moves or cancels, the actor becomes unable to act, or the area or combat mode changes during a sequence.
- Expected: An effective cancellation or transition has a known commitment boundary, preserves both items and permits the next ordinary action.
- Actual: Later starts now check the exact pistol. The target-death and off-hand-removal cases preserved the remaining round. In the cancellation case both shots still fired. The stunned case ended with commandFinished=false and actorCommandsIdle=false. Movement, actor death during the sequence, area change and combat-mode transition lack a completed observation.
- Why it blocks / does not: Acceptance 27 and 28 require evidence that an interrupted sequence releases its command and handling state and leaves the next action usable.
- Requested correction: Exercise the remaining interruption boundaries, including a later attack or reload already in progress. Correct any stale commitment or command discovered.
- Requested evidence: Record effective cancellation, movement, incapacity or death and area or combat-mode change with exact items, chamber and inventory deltas, command termination and the next action.

**R2-F3** · P1 · defect · blocks readiness — The newly created Amateur starts at the grit cap
- Location: `docs/evidence/dual-pistols/native-runs.json:11698`; acceptance: 8
- Trigger: Create a Fighter with Amateur Gunslinger, Wisdom sufficient for a cap above one, and no Extra Grit.
- Expected: An Amateur with no Extra Grit starts with one point and can regain points up to the Wisdom-based cap.
- Actual: The owner-0.33.0 route records Fighter 1 with Quick Clear, grit 4 and maximum 4 immediately after Commit. The separate directly granted feat fixture records 1 of 4, and its rest notification produces the intended daily amount. OnFactActivate and the rest handler do not establish the intended result after normal character creation.
- Why it blocks / does not: The submitted normal route starts an Amateur with three additional spendable grit before any qualifying regain.
- Requested correction: Preserve the published starting amount across native character creation while retaining the higher cap and later earned grit. If the extra points came from fixture setup, identify the grant and demonstrate the ordinary result.
- Requested evidence: Record grit immediately after an ordinary Amateur's creation, after a qualifying regain and after a real rest, with the cap and Extra Grit rank visible.

**R1-F9** · P1 · evidence_gap · blocks readiness — The source-sensitive Amateur exchange has only a positive class-grant control
- Location: `src/KingmakerGunslinger/GritFeats/GritFeatComponents.cs:115`; acceptance: 8, 28
- Trigger: Trade Amateur after choosing a deed the new archetype removes, or after already taking Extra Grit.
- Expected: The trade surrenders only Amateur-sourced benefits, preserves independent grants and adds one rank to any existing Extra Grit.
- Actual: The standard Gunslinger trade removed Amateur and retained class-granted Quick Clear. The decisive alternative depends on the runtime values of owned.Source, amateur.Source and the archetype-adjusted level entries. The offline tests supply those answers as booleans. The native route started with zero Extra Grit ranks and did not cancel, reload or respec the exchange.
- Why it blocks / does not: The evidence cannot distinguish correct source-aware removal from a trade that keeps an excluded deed or fails to add the next Extra Grit rank.
- Requested correction: Verify keep and trade through the archetype and existing-rank cases, including the normal preview and persistence lifecycle.
- Requested evidence: Use an Amateur with Quick Clear and an Extra Grit rank entering Mysterious Stranger. Record sources, deed ownership, rank and pool after preview cancellation, commitment, save/load and respec.

**R1-F11** · P1 · evidence_gap · blocks readiness — The native feint cases do not distinguish the repaired creature and defense rules
- Location: `src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs:139`; acceptance: 24, 25
- Trigger: Feint a mindless or animal target, a target with a high untrained Perception modifier, or a target that cannot see the performer.
- Expected: A feint uses the mapped defense and creature modifiers, and an invalid target spends no grit.
- Actual: The source now uses LOS, stealth, the undead classification, vermin levels and Perception ranks. The native cases show an ordinary visible target, blindness, a near/far comparison and grit spent on a failed roll. They do not observe the creature classification, trained defense, hidden performer or payment boundary on an invalid cast.
- Why it blocks / does not: The supplied helper inputs cannot establish how native creature, sight and skill data affect the performed ability.
- Requested correction: Complete the distinguishing native eligibility and defense cases from the prior finding.
- Requested evidence: Record a positive-Intelligence mindless target, an animal, a trained versus untrained defense and a hidden performer. Show the distance at the 30-foot boundary, DC, roll when performed, and grit before and after.

**R1-F12** · P1 · evidence_gap · blocks readiness — Per-performer feints and provider improvements lack native qualification
- Location: `src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs:157`; acceptance: 7, 24, 25
- Trigger: Two performers feint one target, a turn ends, or the performer owns a compatible feint improvement.
- Expected: Each performer retains its own effect through the correct turn. Provider feats change only their owner's applicable action or follow-up.
- Actual: The effect now stacks by caster, uses turn callbacks, and measures shot events. The native follow-ups use one performer immediately. The recorded feat session resolved none of Improved, Greater or Ranged Feint. The cold provider test exercised Quick Draw.
- Why it blocks / does not: Actual buff stacking, next-turn expiry and the effects of separately owned provider feats are required behaviors with no distinguishing native result.
- Requested correction: Exercise independent feints and actual provider-owned improvements across their native turn boundaries.
- Requested evidence: Have two performers feint one target before either attacks. Record independent consumption and expiry. Under the provider profile record Improved's action cost and Greater's and Ranged Feint's affected attacks with ownership controls.

**R1-F13** · P1 · evidence_gap · blocks readiness — The level-up choices are complete, but the route still uses undocumented fixture assistance
- Location: `tools/LoaderCompatHarness/DualPistolLevelUpRouteProbe.cs:60`; acceptance: 7, 8, 10, 14, 18, 28
- Trigger: Use the route probe as proof that a player can reproduce the reported character and sequence.
- Expected: The qualifying route has reproducible legal attributes and uses the normal budget for the granted controls, with any fixture assistance identified.
- Actual: All eight levels passed IsComplete and Commit, and the attack used the granted controls and fired four times. The probe also writes base attributes including Dexterity 19 before native point buy, without recording the resulting ability scores or establishing that chargen replaced those values. Both preparatory reloads call Use, which calls IgnoreCooldown(null), despite the receipt's description of no cooldown bypass.
- Why it blocks / does not: The observed route proves selectable choices and sustained fire. Its setup does not yet establish the claimed ordinary character and action budget end to end.
- Requested correction: Use ordinary chargen attributes or demonstrate that the preparatory writes are discarded. Use normal cooldown handling for the qualifying sequence and correct the fixture description.
- Requested evidence: Retain the completed selections and four-roll trace. Add final attributes and their sources, attack-bonus breakdown, and before/after action or timing observations for preparation and the submitted attack.

**R1-F15** · P1 · evidence_gap · blocks readiness — The manual Quick Draw reload cycle and respec are still missing
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:27`; acceptance: 1, 2, 3, 4, 5, 6, 28
- Trigger: A Quick Draw holder manually frees a hand to reload or respecs after migration to Proper Flanking 2.
- Expected: Quick Draw preserves a real stow cost through manual set or inventory changes, and saved ownership follows preview, respec and reapplication.
- Actual: The cold transition established canonical ownership, prerequisite recognition, removal and reapplication. The turn-based row stops after a charged stow and a free draw. The other probes measure individual changes. No native respec or complete dual-to-free-hand-to-reload-to-dual cycle carries one action budget through the sequence.
- Why it blocks / does not: The migration and individual prices are supported. The specific manual cycle and respec required by the mission remain open.
- Requested correction: Complete the player equipment cycle and the ownership lifecycle using the existing provider and fallback fixtures.
- Requested evidence: Carry a native turn budget through stow, reload and redraw, and record real-time timing on the applicable path. On the migrated character check actual draw behavior and the provider prerequisite through preview and respec. Include representative shield or excluded-item and inventory-doll controls.

**R1-F16** · P1 · evidence_gap · blocks readiness — Positive BAB 11 counts do not cover the required attack-budget controls
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:37`; acceptance: 10, 11, 12, 13, 14, 21, 22
- Trigger: Move before attacking, combine speed effects, use Manyshot, or lose grit, auto-use or a handling feat during a planned sequence.
- Expected: Legal attack counts and bonuses survive the applicable mode, while movement, Manyshot, overlapping speed effects and loss of handling capability give no extra attacks or actions.
- Actual: The synthetic BAB 11 plans and the four reload command types are recorded. The attack helper forces a full attack and bypasses cooldowns. Haste was combined with Rapid Shot, without a competing speed effect. The receipt omits movement/Manyshot controls and mid-sequence loss of the required handling resources. Ledger row 10 labels the TWF penalty −2/−2 while the binding rule is −4/−4. Its total bonuses do not itemize that penalty.
- Why it blocks / does not: The positive plans cannot establish the movement, stacking, penalty and loss-of-capability boundaries in acceptance 10–14 and 22.
- Requested correction: Complete the missing risk-bearing controls and reconcile the reported one-handed pistol penalty with a matched ordinary attack or native modifier breakdown.
- Requested evidence: Record planned and actual hands, bonuses, budget and ammunition for the movement/standard, Manyshot, haste-plus-speed and capability-removal cases. Include spending the last grit during a sequence and a turn-based sustained sequence.

**R1-F17** · P1 · evidence_gap · blocks readiness — Selected-gun integration still lacks several required outcomes
- Location: `tools/LoaderCompatHarness/DualPistolPerItemProbe.cs:100`; acceptance: 7, 16, 17, 18, 19, 21, 23, 29
- Trigger: Use a pistol-dependent ability, change ammunition preference with a chamber loaded, or qualify Twin Shot with successive hits.
- Expected: Each feat, loaded round and deed follows the firing instance, including with the provider installed. The legacy revolver keeps its existing equipment restriction.
- Actual: The per-item probe records distinct enhancement and damage, Focus and Deadly Aim sources, a primary-hand touch-AC boundary, and a native bow shot. Precise Shot is granted alongside several feats without a distinguishing firing-into-melee comparison. The receipts omit provider-stack pistol Dazzling Display, loaded paper through a preference change/swap and misfire, and Twin Shot from one versus two guns. The revolver probe directly inserts items and inspects recognition.
- Why it blocks / does not: These are explicit feat, ammunition, deed and regression cases. Aggregate bonuses, resolver output and direct inventory insertion cannot establish their player-visible outcomes.
- Requested correction: Complete the missing per-item and provider scenarios. Distinguish the older identical-item persistence run from the s4i selection checks.
- Requested evidence: Show pistol-focused Dazzling Display on the provider stack, a loaded-paper misfire after mode change and swap, one- and two-pistol Twin Shot, matching and nonmatching feat controls, and the supported revolver equipment gate.

**R1-F18** · P1 · evidence_gap · blocks readiness — Accepted audio posts are counted, but cannot be matched to each hand's audible shot
- Location: `tools/LoaderCompatHarness/DualPistolFootageProbe.cs:206`; acceptance: 26
- Trigger: Review the two discharges in a dual-pistol clip at normal gameplay speed.
- Expected: The owner can hear each hand's discharge in context and correlate it with the corresponding shot and emitter.
- Actual: The sound path now receives the firing item and counts accepted Wwise posts. Each dual clip records two accepted posts but retains only the last emitter and playing ID. All six committed clips are video-only. The private listening manifest locates a whole-device mix within a footage-step window and explicitly records different video and audio clocks.
- Why it blocks / does not: The evidence cannot pair each audible discharge with the hand and frame that produced it, as acceptance 26 requires.
- Requested correction: Retain a per-shot emitter and accepted ID, and provide reviewable audio and video with a common or demonstrably aligned timeline.
- Requested evidence: For each hand show command, item, emitter, playing ID, frame and audible onset. Include a skipped shot as a control. The aligned media may remain in the authorized owner-private packet.

**R1-F19** · P1 · evidence_gap · blocks readiness — The new clips do not close rig, transition and projectile-flight coverage
- Location: `tools/make_dual_pistols_native_receipt.py:6`; acceptance: 26, 27, 29
- Trigger: Review a moving or turning character, change equipment, or trace either pistol's hidden projectile to impact.
- Expected: Supported model and rig coverage is identifiable, and each hand's visible cue follows a structured launch, flight and impact through representative actions.
- Actual: The Small Linzi rig and named-pair clips add coverage of the three pistol model families. Movement, target turns, transitions, inventory presentation and remaining supported body variants are open. Launch records identify hand, muzzle distance and roll result. The receipt generator drops flightFrames and damage streams, leaving no continuous per-shot renderer/trail and impact record. Older observations include disabled renderers and pooled-view restoration.
- Why it blocks / does not: The mission requires convincing presentation during ordinary play and proof that the hidden projectile stays hidden while the correct shot still produces its result and impact.
- Requested correction: Add the missing movement, equipment and rig views and retain a compact per-shot flight and impact summary in the reviewable receipt.
- Requested evidence: Pair gameplay-camera frames with exact-hand launch, renderer and trail state during flight, hit or miss, impact and pool restoration. Cover target turning, idle/draw/stow, inventory, repeated and refused shots, with the visible crossbow comparison.

**R1-F20** · P2 · required_gap · blocks readiness — The icon candidates have no installed player-visible consumers
- Location: `assets-source/original-icons/dual-pistols/candidates/README.md:5`; acceptance: 2, 7, 8
- Trigger: Open a new feat in level-up or use the off-hand toggle or feint on the action bar.
- Expected: The new visible concepts have completed consumer assignments and native UI evidence under the icon guide. Owner aesthetic approval remains a separate decision.
- Actual: Five original candidate exports, their hashes, a consumer map and a review sheet exist. The production blueprints still use Dazzling Display, Improved Initiative, grit/deed and Two-Weapon Fighting donors. The icon guide allows old art during development with an explicit incomplete status. No owner amendment withdrew the mission's icon deliverable.
- Why it blocks / does not: The owner can judge the proposed emblems, but players cannot see them on the required feat and action consumers in this candidate.
- Requested correction: Carry the candidates through the applicable owner art decision and authorized integration path. Preserve provider art and protected consumers.
- Requested evidence: Show the final catalog/cache assignments and export hashes, plus native feat-selection and action-bar views at normal size. Retain the owner's exact art disposition.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The toggle and identical-item queued reload rejection work. Quick Clear and explicit Lightning Reload reselect at delivery, and the armed attack handlers retain no chosen item.
- **R1-F2** — `fix_rejected` — The simple one-cartridge case and qualifying grit regain are evidenced. The planner still deletes later slots based on a cartridge another slot may never consume and applies future grit to present single-shot selection.
- **R1-F3** — `fix_verified` — Factory and single-shot feasibility now include exact-item Lightning Reload. Both original full-attack cases ran. A loaded primary left the allowance for the empty secondary, while two empty guns used it once for the primary. Subsequent same-round use was refused. Reaction timing and newly regained grit are covered separately.
- **R1-F4** — `fix_rejected` — A stale order was refused for the still-suppressed pistol, preview released nothing, and a fresh order fired. Once recovery clears the hold flags, the stale epoch no longer blocks that item.
- **R1-F5** — `fix_rejected` — The reload moved out of look-ahead and the exact pistol is checked at later starts. Effective cancellation and the requested movement, death and transition boundaries remain unobserved. The cancellation fixture fired both shots.
- **R1-F6** — `fix_rejected` — The standalone reload and Combat Reflexes cases improved. First-shot and explicit Lightning handling still commit before reactions, timed waits can expire unresolved, and the queue retains no originating-round budget.
- **R1-F7** — `fix_verified` — The general active-hand stow path now recognizes ordinary weapons and excludes natural, unarmed, shield and doll cases. A native shortsword set stow produced one reaction, two pistol stows respected the enemy budget, and drawing produced zero.
- **R1-F8** — `fix_verified` — Held-pistol penalties now use the wielder-aware effective condition. Native weapon statistics showed a Broken threat edge of 20, multiplier ×2 and damage penalty −2 alongside a sound ×4 pistol. The borrowed-battered branch was verified by source inspection only.
- **R1-F9** — `fix_rejected` — The normal class exchange and raised rank ceiling are supported. The standard class grants the chosen deed itself, so that run cannot verify removal of an Amateur-only deed or incrementing an already owned Extra Grit rank.
- **R1-F10** — `fix_verified` — Registration precedes publication. Both feat lists now follow GunslingerFeats, and the progression edit additionally follows GunslingerClass. The focused policy test passed and the enabled native offers were observed. A disabled native transition was not recorded.
- **R1-F11** — `fix_rejected` — The code distinguishes mindlessness, sight and trained Perception. The native evidence establishes the visible, blind and out-of-range controls but leaves the repaired creature and defense branches at policy-test coverage.
- **R1-F12** — `fix_rejected` — Caster-specific stacking and measured shot counts replace the earlier global replacement and literal zero. Independent native consumption, actual turn expiry and provider-owned improvements remain unverified.
- **R1-F13** — `fix_rejected` — Every mandatory selection was completed, and the four-roll combat result is genuine. Prewritten attributes remain unexplained and the two preparation commands use IgnoreCooldown despite the qualifying run's description.
- **R1-F14** — `fix_verified` — Twelve receipts identify the target UMM 0.33.0 profile, including real-time, turn-based and provider-transition observations, artifact hashes and restoration. Production inputs match H. The five s4i sessions on 0.31.1 retain their own identities.
- **R1-F15** — `fix_rejected` — The cold provider migration, real provider prerequisite, removal and reapplication are verified. The same-budget manual reload cycle and native respec were expressly left undone.
- **R1-F16** — `fix_rejected` — The native BAB 11 schedules and four ordinary reload command types are present. Movement, Manyshot, speed nonstacking, capability removal and sustained turn-based action expenditure remain unresolved.
- **R1-F17** — `fix_rejected` — The new per-item, touch-range and bow observations are substantive. Pistol Dazzling Display with the provider, loaded-paper misfire through a swap, Twin Shot comparators and the normal revolver equipment gate are still missing.
- **R1-F18** — `fix_rejected` — The implementation uses the firing weapon model and counts nonzero playing IDs. Aggregate counts, the last emitter and an unsynchronized device-mix window cannot identify both audible discharges.
- **R1-F19** — `fix_rejected` — The Small rig and named pair extend model coverage. The supported motion and equipment views and hand-attributed in-flight visibility through impact are still incomplete.
- **R1-F20** — `rebuttal_rejected` — The guide reserves aesthetic approval to the owner and permits explicitly incomplete donor art during development. That does not remove the final mission's consumer-assignment requirement. The candidates are available for the owner decision, with integration still open.

#### Evidence assessment

- **Inspected:** The controller mission, developer report, foreground transcript, gate receipt, prior findings, AGENTS.md, validation policy and review workflow.; The repair from 5f47095250ed9e890339371f98102a2374181958 to H, including attack construction and execution, deed and reload targeting, opportunity handling, Quick Draw, Broken, grit, feint, sound and blueprint registration.; The native receipt extracts and their generator, the route, arithmetic, opportunity, lifecycle, transition, per-item and footage probes, the player guide, acceptance ledger, audio manifest, icon guide and candidate consumer map.
- **Executed verification:** The controller receipt for H records production compilation and 27 of 27 selected dual-pistols tests passing in 3.2 seconds. The build used the repository's pinned UMM 0.31.1 reference.; The structured native extracts identify 17 s4i sessions, 12 on owner-0.33.0 and five on umm-0.31.1. All record successful transactions and unchanged owner saves and installation. Their producer is c889bf785bc988b59f4b6f91ce89f769ec3d9953, package SHA-256 73487994eb31146b53082cfd1512594cf932ccdf2d442abd54e95317e2896530, DLL SHA-256 eda161ee41b562ae037f12735bc8ab82b98d170bf1e37eee2e0bec3629fff2c4. I verified that src, blueprints and assets/game have no changes from that producer to H.; On UMM 0.33.0 all eight Gunslinger levels recorded native completeness. The submitted attack finished successfully with main/off/main/off rolls of +15/+15/+10/+10, two cartridges consumed during the attack, and both chambers empty. The corrected grit-regain fixture on this loader recorded 0 to 1 grit and a third shot. The earlier fixture on each loader recorded two shots and zero grit regained.; The native extracts show selected off-hand loading and Quick Clear, refusal of a reload after an identical-item replacement, exact-slot Lightning Reload and refusal of a second use, Broken critical statistics, and one versus two handling reactions according to enemy budget. The provider transition shows a cold fallback save loading with Proper Flanking 2, satisfying its Aldori prerequisite, and losing and regaining the effective feature when the fallback was removed and reapplied.; I verified the snapshot HEAD, mission digest and five candidate icon export hashes. I inspected the icon sheet, the combat contact sheet and the track headers of all six committed WebMs. Each WebM has a single VP8 video track. The repair diff's whitespace check reported two trailing-whitespace lines, which are nonblocking.
- **Source inspection only:** The stale-order, desktop auto-use, discarded-slot, delayed reload-plan and armed-deed findings were traced through production entry points. Their specific triggers were absent from the submitted native cases.; The module publication branches and the wielder-aware Broken calculation were inspected. The disabled publication transition and borrowed battered case were not run natively.; The provider feint adapters, Amateur source comparison, and Twin Shot hit tracker were inspected. Their decisive provider, archetype and one-versus-two-pistol cases lack native observations.
- **Required gaps:** Ordinary desktop auto-use input, exact deed ownership through delivery, stale orders after recovery, scarce-ammunition continuation, and action and reaction ordering through reload commitment.; Normal starting grit, the source-sensitive Amateur exchange, an unassisted build and action-budget record, the complete manual Quick Draw cycle and respec.; Native creature and provider feint behavior, remaining attack and reload controls, selected-gun integrations, and interruption or transition recovery.; Per-hand audible footage, projectile flight-to-impact attribution, supported rig and transition coverage, and installed icon consumers.
- **Limitations:** This was a read-only review. The focused gate has a controller receipt. Native observations came from the committed structured extracts. The foreground shell transcript, raw runtime streams and owner-private audio packet were unavailable for independent replay.; The ledger's statement that every s4i session ran on UMM 0.33.0 overstates the receipt. The s4i grit-feats/fallback session ran on 0.31.1. The identical-pistol persistence session identifies s4d on 0.31.1. The s4i cold provider transition is a separate observation.; The earlier post-rest Amateur observation, disabled-module policy test and stored-Broken comparison have narrower scopes than normal character creation, a disabled-module native save transition and a borrowed battered pistol respectively.

#### Summary

- **Delivered behavior:** The candidate adds an off-hand action control, native dual attack planning, shared Lightning Reload, general stow provocation, wielder-aware Broken rules, module-aware feat publication and weapon-model audio posts. The target-loader records demonstrate a four-shot sequence with two legal mid-sequence paper reloads and a successful cold Quick Draw provider migration.
- **Scope reviewed:** Final correction review of draft PR #267 on codex/dual-pistols against the enrolled mission and master base 92f3e0180050f8d7b08a844adff6865056444ff1. All 20 pending findings were assessed. The unchanged single-firearm input and recovery paths were inspected where the new dual implementation calls them.
- **Pending later-phase work:** none
- **Unresolved questions:** The route receipt does not identify the final ability-score contributions or the source of the Amateur's post-creation refill.; The ledger attributes −2/−2 to the BAB 11 TWF fixture and the player guide says any one-usable-pistol full attack loses its TWF penalty. The off-hand-only native result retained its penalty. Both descriptions need reconciliation with the matched native cases.
- **Remaining owner review:** Judge the five proposed emblems and the final native feat and action-bar presentation.; Judge grip, aim, animation, discharge sound and the hidden-bolt presentation once the missing footage and audio are available.; Confirm the documented buckler-hand interpretation. Merge and release decisions remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a24de5-df94-7f91-a4e5-590ac4323e6b`, duration 1128.9s, response sha256 `edbbb505cce6a86a6afa33f078d5e6329ee98be97f3d8b0b7bdb6afbaef29410`, request `kmg-codex-dual-pistols-20261206123209-ddec-r02-7abbe2`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3d0eba8c9a49110b8b11cdaa6b99e36324b18443",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The target-loader run demonstrates four shots and two mid-sequence reloads from an eight-level Gunslinger. The candidate still permits a deed to use the wrong pistol, discards legal attacks when a planned reload goes unused, and can commit ammunition before an interrupting reaction resolves. Several required native observations also remain open.\n\nContinuation for Claude\n\nTrace an ordinary desktop attack click with Reload Firearm on auto-use, then follow the selected item, ammunition plan and order through delivery. Exercise the scarce-cartridge and post-recovery cases in the findings. Resolve provoking handling before committing its reload, including on the first shot. Check the Amateur's starting pool at character creation.\n\nRetain the successful level-up, provider migration, arithmetic and loader observations with their original producers. Complete the missing manual cycle, respec, feint, per-item, lifecycle and presentation cases with the smallest guarded scenarios that distinguish the expected outcomes. Correct the ledger where it overstates coverage. Use the repository's focused gate and authorized disposable fixtures. The enrolled early-pistol and general Quick Draw scope, installation and save protections, owner art decisions, and draft-PR boundary continue to apply.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt for H records production compilation and 27 of 27 selected dual-pistols tests passing in 3.2 seconds. The build used the repository's pinned UMM 0.31.1 reference.",
      "The structured native extracts identify 17 s4i sessions, 12 on owner-0.33.0 and five on umm-0.31.1. All record successful transactions and unchanged owner saves and installation. Their producer is c889bf785bc988b59f4b6f91ce89f769ec3d9953, package SHA-256 73487994eb31146b53082cfd1512594cf932ccdf2d442abd54e95317e2896530, DLL SHA-256 eda161ee41b562ae037f12735bc8ab82b98d170bf1e37eee2e0bec3629fff2c4. I verified that src, blueprints and assets/game have no changes from that producer to H.",
      "On UMM 0.33.0 all eight Gunslinger levels recorded native completeness. The submitted attack finished successfully with main/off/main/off rolls of +15/+15/+10/+10, two cartridges consumed during the attack, and both chambers empty. The corrected grit-regain fixture on this loader recorded 0 to 1 grit and a third shot. The earlier fixture on each loader recorded two shots and zero grit regained.",
      "The native extracts show selected off-hand loading and Quick Clear, refusal of a reload after an identical-item replacement, exact-slot Lightning Reload and refusal of a second use, Broken critical statistics, and one versus two handling reactions according to enemy budget. The provider transition shows a cold fallback save loading with Proper Flanking 2, satisfying its Aldori prerequisite, and losing and regaining the effective feature when the fallback was removed and reapplied.",
      "I verified the snapshot HEAD, mission digest and five candidate icon export hashes. I inspected the icon sheet, the combat contact sheet and the track headers of all six committed WebMs. Each WebM has a single VP8 video track. The repair diff's whitespace check reported two trailing-whitespace lines, which are nonblocking."
    ],
    "inspected": [
      "The controller mission, developer report, foreground transcript, gate receipt, prior findings, AGENTS.md, validation policy and review workflow.",
      "The repair from 5f47095250ed9e890339371f98102a2374181958 to H, including attack construction and execution, deed and reload targeting, opportunity handling, Quick Draw, Broken, grit, feint, sound and blueprint registration.",
      "The native receipt extracts and their generator, the route, arithmetic, opportunity, lifecycle, transition, per-item and footage probes, the player guide, acceptance ledger, audio manifest, icon guide and candidate consumer map."
    ],
    "limitations": [
      "This was a read-only review. The focused gate has a controller receipt. Native observations came from the committed structured extracts. The foreground shell transcript, raw runtime streams and owner-private audio packet were unavailable for independent replay.",
      "The ledger's statement that every s4i session ran on UMM 0.33.0 overstates the receipt. The s4i grit-feats/fallback session ran on 0.31.1. The identical-pistol persistence session identifies s4d on 0.31.1. The s4i cold provider transition is a separate observation.",
      "The earlier post-rest Amateur observation, disabled-module policy test and stored-Broken comparison have narrower scopes than normal character creation, a disabled-module native save transition and a borrowed battered pistol respectively."
    ],
    "required_gaps": [
      "Ordinary desktop auto-use input, exact deed ownership through delivery, stale orders after recovery, scarce-ammunition continuation, and action and reaction ordering through reload commitment.",
      "Normal starting grit, the source-sensitive Amateur exchange, an unassisted build and action-budget record, the complete manual Quick Draw cycle and respec.",
      "Native creature and provider feint behavior, remaining attack and reload controls, selected-gun integrations, and interruption or transition recovery.",
      "Per-hand audible footage, projectile flight-to-impact attribution, supported rig and transition coverage, and installed icon consumers."
    ],
    "source_inspection_only": [
      "The stale-order, desktop auto-use, discarded-slot, delayed reload-plan and armed-deed findings were traced through production entry points. Their specific triggers were absent from the submitted native cases.",
      "The module publication branches and the wielder-aware Broken calculation were inspected. The disabled publication transition and borrowed battered case were not run natively.",
      "The provider feint adapters, Amateur source comparison, and Twin Shot hit tracker were inspected. Their decisive provider, archetype and one-versus-two-pistol cases lack native observations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "9",
        "14",
        "21"
      ],
      "actual": "The patched desktop cast branch calls CreateAutoUse. For Reload Firearm it requires Resolve, which calls the single-firearm resolver and rejects two marked pistols. The adapter returns null and Submit ignores a null command. The route and order probes call CreateAttack directly, bypassing this branch.",
      "blocking_rationale": "A normal player input path can discard the order precisely when an empty pistol makes auto-use available.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The attack click reaches a legal dual-pistol attack or reload sequence and preserves its target and action cost.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs",
        "line": 134
      },
      "priority": "P1",
      "requested_correction": "Handle two supported pistols on the desktop auto-use branch, preserving the existing single-firearm input behavior.",
      "requested_evidence": "Invoke the native ClickUnitHandler on an enemy with auto-use available. Record the command retained, target, firing items, rounds and action expenditure with one empty pistol and with both empty.",
      "title": "The desktop auto-use branch drops dual-pistol commands",
      "trigger": "Click an enemy while holding two early pistols with Reload Firearm on auto-use and an eligible empty chamber."
    },
    {
      "acceptance_ids": [
        "15",
        "17",
        "21",
        "23",
        "27"
      ],
      "actual": "Ordinary Reload Firearm now binds an item. Quick Clear and explicit Lightning Reload still select again at delivery. Stunning Shot and Death's Shot check the selected gun when arming, then store a caster buff whose attack handler accepts any exact firearm. Quick Clear's unavailable text still tells the player to equip exactly one Broken firearm.",
      "blocking_rationale": "The main hand can consume a deed armed for the off hand. A queued maintenance deed can also spend grit or its round allowance on a different gun.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The pistol chosen for the action remains its target through commitment. A change that invalidates the choice is handled before applying the effect or spending its resources.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Deeds/StunningShotAttackHandler.cs",
        "line": 37
      },
      "priority": "P1",
      "requested_correction": "Carry the selected instance through queued and armed deeds, and make the unavailable reason accurate for two pistols.",
      "requested_evidence": "Arm an off-hand deed and fire the main hand first. Also change the toggle or replace the selected item during a queued maintenance deed. Record both item identities, the affected target, costs and marker consumption. Include an actual selected-gun repair.",
      "title": "Several deeds lose the selected pistol before their effect resolves",
      "trigger": "Arm Stunning Shot for the off-hand pistol before a main-hand shot, or change the selected gun while Quick Clear or Lightning Reload is queued."
    },
    {
      "acceptance_ids": [
        "9",
        "10",
        "11",
        "12",
        "14",
        "16",
        "21",
        "22"
      ],
      "actual": "PlanFullAttack spends shared ammunition on predicted reloads and permanently removes later slots. With both guns loaded, Improved TWF and one spare cartridge, it reserves the spare for the next primary attack and removes the second off-hand attack. If the primary then misfires, its reservation goes unused and the off-hand slot is already gone. Single-attack selection also treats regainable grit as available now. It can choose an empty primary at zero grit despite a loaded secondary. Conversely, future Lightning Reload eligibility is evaluated only at current grit.",
      "blocking_rationale": "A healthy pistol loses an attack that its own schedule, the remaining ammunition and live grit allow.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each scheduled slot keeps its hand and penalty. A reload that never happened leaves its cartridge available to a later legal slot. A single attack uses a gun that can fire now.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackPlanPolicy.cs",
        "line": 132
      },
      "priority": "P1",
      "requested_correction": "Distinguish present single-shot feasibility from possible later reloads. Preserve enough of the native schedule to use unspent ammunition or newly regained grit at the correct slot.",
      "requested_evidence": "Record the scarce-cartridge misfire sequence, an empty-primary/loaded-secondary single attack at zero grit, and a later Lightning Reload enabled by an earlier qualifying hit. Show the original schedule, rolls, penalties and actual inventory deltas.",
      "title": "A predicted reload can consume another hand's place in the schedule",
      "trigger": "An earlier slot loses its ability to reload after planning, or the unit's grit changes before a later slot."
    },
    {
      "acceptance_ids": [
        "16",
        "19",
        "27"
      ],
      "actual": "Authorizes detects the epoch mismatch, but Held rejects an unauthorized item only while IsSuppressed or RequiresOrder is true. Committed recovery clears both flags while retaining the newer epoch. The pre-break dual order can consequently use the recovered gun. The submitted stale-order case stops while suppression is still set.",
      "blocking_rationale": "A command issued before degradation can fire the recovered pistol without a fresh decision. This breaks the repository's committed-recovery contract.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recovery permits fresh work on the item. A command captured before its degradation remains stale for that item after recovery.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 254
      },
      "priority": "P1",
      "requested_correction": "Enforce the captured item and epoch independently of the current suppression flags. Include the dual order in cancellation and native force-finish handling.",
      "requested_evidence": "Queue an order, degrade its pistol, complete Quick Clear or repair, reload, and exercise the old order before a fresh order. Include a cancelled or turn-based force-finished order and record which item can discharge.",
      "title": "Successful recovery makes an old dual order usable again",
      "trigger": "A dual order captured before a misfire executes after the same pistol has been recovered and reloaded."
    },
    {
      "acceptance_ids": [
        "14",
        "19",
        "20",
        "21",
        "27"
      ],
      "actual": "The first attack commits its inline reload immediately. Later attacks proceed after a three-second deadline even with an unresolved ticket, and explicit reload delivery calls Finish after its six-second timeout. Explicit Lightning Reload enqueues the holster reaction and then commits the marker and ammunition. The queue checks the enemy's count at reservation, but records no originating round and calls ForceAttackOfOpportunity against the live budget later.",
      "blocking_rationale": "An actor can load or fire before an incapacitating reaction. A delayed reaction can compete with firing or consume an opportunity after the enemy's budget refreshes.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each provoking action resolves against the enemy's applicable budget before its dependent action commits. An incapacitating holster reaction can stop loading, including when the reload itself is nonprovoking.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 505
      },
      "priority": "P1",
      "requested_correction": "Resolve or definitively decline the actual reactions before committing dependent handling. Preserve the originating budget through delays and treat holstering, reloading and firing in their actual order.",
      "requested_evidence": "Trace the first and a later shot, explicit Lightning Reload, a delayed or round-crossing reaction, and a foe that incapacitates during the holster. Record the provoking source, enemy budget, reaction outcome, marker, chamber and inventory in order.",
      "title": "Handling can commit while its reactions are still outstanding",
      "trigger": "The first shot needs a free reload, a later reaction outlasts its timeout, or a Gun Twirling holster enables explicit Lightning Reload."
    },
    {
      "acceptance_ids": [
        "13",
        "14",
        "15",
        "19",
        "20"
      ],
      "actual": "Begin checks ReloadQueuedPlanBinding before yielding for reactions. Finish reevaluates the same item and commits the new plan after checking only IsAvailable. Switching away from paper during the wait can load loose ammunition under the already selected free action.",
      "blocking_rationale": "The player can receive a slower reload at the price of a faster one and consume ammunition different from the queued choice.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The ammunition profile, action and item paid for by the command still match when the transaction commits.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/ReloadTestMusketAbilityLogic.cs",
        "line": 171
      },
      "priority": "P1",
      "requested_correction": "Validate the bound plan at final commitment after any yield. If its cost or ammunition changed, cancel or obtain a new correctly priced command.",
      "requested_evidence": "Begin a free paper reload beside a threatening enemy, change ammunition mode while its reaction is outstanding, and record action cost, both inventory profiles and the chamber. Include an unchanged-mode control.",
      "title": "A delayed reload can change ammunition and action cost after the command is priced",
      "trigger": "Change Use Paper Cartridges or lose a reload-speed capability while Reload Firearm waits for a reaction."
    },
    {
      "acceptance_ids": [
        "14",
        "16",
        "17",
        "22",
        "27",
        "28"
      ],
      "actual": "Later starts now check the exact pistol. The target-death and off-hand-removal cases preserved the remaining round. In the cancellation case both shots still fired. The stunned case ended with commandFinished=false and actorCommandsIdle=false. Movement, actor death during the sequence, area change and combat-mode transition lack a completed observation.",
      "blocking_rationale": "Acceptance 27 and 28 require evidence that an interrupted sequence releases its command and handling state and leaves the next action usable.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "An effective cancellation or transition has a known commitment boundary, preserves both items and permits the next ordinary action.",
      "id": "R1-F5",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 59
      },
      "priority": "P1",
      "requested_correction": "Exercise the remaining interruption boundaries, including a later attack or reload already in progress. Correct any stale commitment or command discovered.",
      "requested_evidence": "Record effective cancellation, movement, incapacity or death and area or combat-mode change with exact items, chamber and inventory deltas, command termination and the next action.",
      "title": "Cancellation and transition recovery remain unverified",
      "trigger": "The player moves or cancels, the actor becomes unable to act, or the area or combat mode changes during a sequence."
    },
    {
      "acceptance_ids": [
        "8"
      ],
      "actual": "The owner-0.33.0 route records Fighter 1 with Quick Clear, grit 4 and maximum 4 immediately after Commit. The separate directly granted feat fixture records 1 of 4, and its rest notification produces the intended daily amount. OnFactActivate and the rest handler do not establish the intended result after normal character creation.",
      "blocking_rationale": "The submitted normal route starts an Amateur with three additional spendable grit before any qualifying regain.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An Amateur with no Extra Grit starts with one point and can regain points up to the Wisdom-based cap.",
      "id": "R2-F3",
      "location": {
        "file": "docs/evidence/dual-pistols/native-runs.json",
        "line": 11698
      },
      "priority": "P1",
      "requested_correction": "Preserve the published starting amount across native character creation while retaining the higher cap and later earned grit. If the extra points came from fixture setup, identify the grant and demonstrate the ordinary result.",
      "requested_evidence": "Record grit immediately after an ordinary Amateur's creation, after a qualifying regain and after a real rest, with the cap and Extra Grit rank visible.",
      "title": "The newly created Amateur starts at the grit cap",
      "trigger": "Create a Fighter with Amateur Gunslinger, Wisdom sufficient for a cap above one, and no Extra Grit."
    },
    {
      "acceptance_ids": [
        "8",
        "28"
      ],
      "actual": "The standard Gunslinger trade removed Amateur and retained class-granted Quick Clear. The decisive alternative depends on the runtime values of owne

---

<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r02-review part=2/2 sha256=5a0827356912f9a52159e0de52d3958de2624e983d5ccf33455d6759db9ab4db -->
_Part 2 of 2._

d.Source, amateur.Source and the archetype-adjusted level entries. The offline tests supply those answers as booleans. The native route started with zero Extra Grit ranks and did not cancel, reload or respec the exchange.",
      "blocking_rationale": "The evidence cannot distinguish correct source-aware removal from a trade that keeps an excluded deed or fails to add the next Extra Grit rank.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The trade surrenders only Amateur-sourced benefits, preserves independent grants and adds one rank to any existing Extra Grit.",
      "id": "R1-F9",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GritFeatComponents.cs",
        "line": 115
      },
      "priority": "P1",
      "requested_correction": "Verify keep and trade through the archetype and existing-rank cases, including the normal preview and persistence lifecycle.",
      "requested_evidence": "Use an Amateur with Quick Clear and an Extra Grit rank entering Mysterious Stranger. Record sources, deed ownership, rank and pool after preview cancellation, commitment, save/load and respec.",
      "title": "The source-sensitive Amateur exchange has only a positive class-grant control",
      "trigger": "Trade Amateur after choosing a deed the new archetype removes, or after already taking Extra Grit."
    },
    {
      "acceptance_ids": [
        "24",
        "25"
      ],
      "actual": "The source now uses LOS, stealth, the undead classification, vermin levels and Perception ranks. The native cases show an ordinary visible target, blindness, a near/far comparison and grit spent on a failed roll. They do not observe the creature classification, trained defense, hidden performer or payment boundary on an invalid cast.",
      "blocking_rationale": "The supplied helper inputs cannot establish how native creature, sight and skill data affect the performed ability.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A feint uses the mapped defense and creature modifiers, and an invalid target spends no grit.",
      "id": "R1-F11",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs",
        "line": 139
      },
      "priority": "P1",
      "requested_correction": "Complete the distinguishing native eligibility and defense cases from the prior finding.",
      "requested_evidence": "Record a positive-Intelligence mindless target, an animal, a trained versus untrained defense and a hidden performer. Show the distance at the 30-foot boundary, DC, roll when performed, and grit before and after.",
      "title": "The native feint cases do not distinguish the repaired creature and defense rules",
      "trigger": "Feint a mindless or animal target, a target with a high untrained Perception modifier, or a target that cannot see the performer."
    },
    {
      "acceptance_ids": [
        "7",
        "24",
        "25"
      ],
      "actual": "The effect now stacks by caster, uses turn callbacks, and measures shot events. The native follow-ups use one performer immediately. The recorded feat session resolved none of Improved, Greater or Ranged Feint. The cold provider test exercised Quick Draw.",
      "blocking_rationale": "Actual buff stacking, next-turn expiry and the effects of separately owned provider feats are required behaviors with no distinguishing native result.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each performer retains its own effect through the correct turn. Provider feats change only their owner's applicable action or follow-up.",
      "id": "R1-F12",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs",
        "line": 157
      },
      "priority": "P1",
      "requested_correction": "Exercise independent feints and actual provider-owned improvements across their native turn boundaries.",
      "requested_evidence": "Have two performers feint one target before either attacks. Record independent consumption and expiry. Under the provider profile record Improved's action cost and Greater's and Ranged Feint's affected attacks with ownership controls.",
      "title": "Per-performer feints and provider improvements lack native qualification",
      "trigger": "Two performers feint one target, a turn ends, or the performer owns a compatible feint improvement."
    },
    {
      "acceptance_ids": [
        "7",
        "8",
        "10",
        "14",
        "18",
        "28"
      ],
      "actual": "All eight levels passed IsComplete and Commit, and the attack used the granted controls and fired four times. The probe also writes base attributes including Dexterity 19 before native point buy, without recording the resulting ability scores or establishing that chargen replaced those values. Both preparatory reloads call Use, which calls IgnoreCooldown(null), despite the receipt's description of no cooldown bypass.",
      "blocking_rationale": "The observed route proves selectable choices and sustained fire. Its setup does not yet establish the claimed ordinary character and action budget end to end.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The qualifying route has reproducible legal attributes and uses the normal budget for the granted controls, with any fixture assistance identified.",
      "id": "R1-F13",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolLevelUpRouteProbe.cs",
        "line": 60
      },
      "priority": "P1",
      "requested_correction": "Use ordinary chargen attributes or demonstrate that the preparatory writes are discarded. Use normal cooldown handling for the qualifying sequence and correct the fixture description.",
      "requested_evidence": "Retain the completed selections and four-roll trace. Add final attributes and their sources, attack-bonus breakdown, and before/after action or timing observations for preparation and the submitted attack.",
      "title": "The level-up choices are complete, but the route still uses undocumented fixture assistance",
      "trigger": "Use the route probe as proof that a player can reproduce the reported character and sequence."
    },
    {
      "acceptance_ids": [
        "1",
        "2",
        "3",
        "4",
        "5",
        "6",
        "28"
      ],
      "actual": "The cold transition established canonical ownership, prerequisite recognition, removal and reapplication. The turn-based row stops after a charged stow and a free draw. The other probes measure individual changes. No native respec or complete dual-to-free-hand-to-reload-to-dual cycle carries one action budget through the sequence.",
      "blocking_rationale": "The migration and individual prices are supported. The specific manual cycle and respec required by the mission remain open.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Quick Draw preserves a real stow cost through manual set or inventory changes, and saved ownership follows preview, respec and reapplication.",
      "id": "R1-F15",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 27
      },
      "priority": "P1",
      "requested_correction": "Complete the player equipment cycle and the ownership lifecycle using the existing provider and fallback fixtures.",
      "requested_evidence": "Carry a native turn budget through stow, reload and redraw, and record real-time timing on the applicable path. On the migrated character check actual draw behavior and the provider prerequisite through preview and respec. Include representative shield or excluded-item and inventory-doll controls.",
      "title": "The manual Quick Draw reload cycle and respec are still missing",
      "trigger": "A Quick Draw holder manually frees a hand to reload or respecs after migration to Proper Flanking 2."
    },
    {
      "acceptance_ids": [
        "10",
        "11",
        "12",
        "13",
        "14",
        "21",
        "22"
      ],
      "actual": "The synthetic BAB 11 plans and the four reload command types are recorded. The attack helper forces a full attack and bypasses cooldowns. Haste was combined with Rapid Shot, without a competing speed effect. The receipt omits movement/Manyshot controls and mid-sequence loss of the required handling resources. Ledger row 10 labels the TWF penalty \u22122/\u22122 while the binding rule is \u22124/\u22124. Its total bonuses do not itemize that penalty.",
      "blocking_rationale": "The positive plans cannot establish the movement, stacking, penalty and loss-of-capability boundaries in acceptance 10\u201314 and 22.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Legal attack counts and bonuses survive the applicable mode, while movement, Manyshot, overlapping speed effects and loss of handling capability give no extra attacks or actions.",
      "id": "R1-F16",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 37
      },
      "priority": "P1",
      "requested_correction": "Complete the missing risk-bearing controls and reconcile the reported one-handed pistol penalty with a matched ordinary attack or native modifier breakdown.",
      "requested_evidence": "Record planned and actual hands, bonuses, budget and ammunition for the movement/standard, Manyshot, haste-plus-speed and capability-removal cases. Include spending the last grit during a sequence and a turn-based sustained sequence.",
      "title": "Positive BAB 11 counts do not cover the required attack-budget controls",
      "trigger": "Move before attacking, combine speed effects, use Manyshot, or lose grit, auto-use or a handling feat during a planned sequence."
    },
    {
      "acceptance_ids": [
        "7",
        "16",
        "17",
        "18",
        "19",
        "21",
        "23",
        "29"
      ],
      "actual": "The per-item probe records distinct enhancement and damage, Focus and Deadly Aim sources, a primary-hand touch-AC boundary, and a native bow shot. Precise Shot is granted alongside several feats without a distinguishing firing-into-melee comparison. The receipts omit provider-stack pistol Dazzling Display, loaded paper through a preference change/swap and misfire, and Twin Shot from one versus two guns. The revolver probe directly inserts items and inspects recognition.",
      "blocking_rationale": "These are explicit feat, ammunition, deed and regression cases. Aggregate bonuses, resolver output and direct inventory insertion cannot establish their player-visible outcomes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each feat, loaded round and deed follows the firing instance, including with the provider installed. The legacy revolver keeps its existing equipment restriction.",
      "id": "R1-F17",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolPerItemProbe.cs",
        "line": 100
      },
      "priority": "P1",
      "requested_correction": "Complete the missing per-item and provider scenarios. Distinguish the older identical-item persistence run from the s4i selection checks.",
      "requested_evidence": "Show pistol-focused Dazzling Display on the provider stack, a loaded-paper misfire after mode change and swap, one- and two-pistol Twin Shot, matching and nonmatching feat controls, and the supported revolver equipment gate.",
      "title": "Selected-gun integration still lacks several required outcomes",
      "trigger": "Use a pistol-dependent ability, change ammunition preference with a chamber loaded, or qualify Twin Shot with successive hits."
    },
    {
      "acceptance_ids": [
        "26"
      ],
      "actual": "The sound path now receives the firing item and counts accepted Wwise posts. Each dual clip records two accepted posts but retains only the last emitter and playing ID. All six committed clips are video-only. The private listening manifest locates a whole-device mix within a footage-step window and explicitly records different video and audio clocks.",
      "blocking_rationale": "The evidence cannot pair each audible discharge with the hand and frame that produced it, as acceptance 26 requires.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The owner can hear each hand's discharge in context and correlate it with the corresponding shot and emitter.",
      "id": "R1-F18",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolFootageProbe.cs",
        "line": 206
      },
      "priority": "P1",
      "requested_correction": "Retain a per-shot emitter and accepted ID, and provide reviewable audio and video with a common or demonstrably aligned timeline.",
      "requested_evidence": "For each hand show command, item, emitter, playing ID, frame and audible onset. Include a skipped shot as a control. The aligned media may remain in the authorized owner-private packet.",
      "title": "Accepted audio posts are counted, but cannot be matched to each hand's audible shot",
      "trigger": "Review the two discharges in a dual-pistol clip at normal gameplay speed."
    },
    {
      "acceptance_ids": [
        "26",
        "27",
        "29"
      ],
      "actual": "The Small Linzi rig and named-pair clips add coverage of the three pistol model families. Movement, target turns, transitions, inventory presentation and remaining supported body variants are open. Launch records identify hand, muzzle distance and roll result. The receipt generator drops flightFrames and damage streams, leaving no continuous per-shot renderer/trail and impact record. Older observations include disabled renderers and pooled-view restoration.",
      "blocking_rationale": "The mission requires convincing presentation during ordinary play and proof that the hidden projectile stays hidden while the correct shot still produces its result and impact.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Supported model and rig coverage is identifiable, and each hand's visible cue follows a structured launch, flight and impact through representative actions.",
      "id": "R1-F19",
      "location": {
        "file": "tools/make_dual_pistols_native_receipt.py",
        "line": 6
      },
      "priority": "P1",
      "requested_correction": "Add the missing movement, equipment and rig views and retain a compact per-shot flight and impact summary in the reviewable receipt.",
      "requested_evidence": "Pair gameplay-camera frames with exact-hand launch, renderer and trail state during flight, hit or miss, impact and pool restoration. Cover target turning, idle/draw/stow, inventory, repeated and refused shots, with the visible crossbow comparison.",
      "title": "The new clips do not close rig, transition and projectile-flight coverage",
      "trigger": "Review a moving or turning character, change equipment, or trace either pistol's hidden projectile to impact."
    },
    {
      "acceptance_ids": [
        "2",
        "7",
        "8"
      ],
      "actual": "Five original candidate exports, their hashes, a consumer map and a review sheet exist. The production blueprints still use Dazzling Display, Improved Initiative, grit/deed and Two-Weapon Fighting donors. The icon guide allows old art during development with an explicit incomplete status. No owner amendment withdrew the mission's icon deliverable.",
      "blocking_rationale": "The owner can judge the proposed emblems, but players cannot see them on the required feat and action consumers in this candidate.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The new visible concepts have completed consumer assignments and native UI evidence under the icon guide. Owner aesthetic approval remains a separate decision.",
      "id": "R1-F20",
      "location": {
        "file": "assets-source/original-icons/dual-pistols/candidates/README.md",
        "line": 5
      },
      "priority": "P2",
      "requested_correction": "Carry the candidates through the applicable owner art decision and authorized integration path. Preserve provider art and protected consumers.",
      "requested_evidence": "Show the final catalog/cache assignments and export hashes, plus native feat-selection and action-bar views at normal size. Retain the owner's exact art disposition.",
      "title": "The icon candidates have no installed player-visible consumers",
      "trigger": "Open a new feat in level-up or use the off-hand toggle or feint on the action bar."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The toggle and identical-item queued reload rejection work. Quick Clear and explicit Lightning Reload reselect at delivery, and the armed attack handlers retain no chosen item."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The simple one-cartridge case and qualifying grit regain are evidenced. The planner still deletes later slots based on a cartridge another slot may never consume and applies future grit to present single-shot selection."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "Factory and single-shot feasibility now include exact-item Lightning Reload. Both original full-attack cases ran. A loaded primary left the allowance for the empty secondary, while two empty guns used it once for the primary. Subsequent same-round use was refused. Reaction timing and newly regained grit are covered separately."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F4",
      "rationale": "A stale order was refused for the still-suppressed pistol, preview released nothing, and a fresh order fired. Once recovery clears the hold flags, the stale epoch no longer blocks that item."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The reload moved out of look-ahead and the exact pistol is checked at later starts. Effective cancellation and the requested movement, death and transition boundaries remain unobserved. The cancellation fixture fired both shots."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The standalone reload and Combat Reflexes cases improved. First-shot and explicit Lightning handling still commit before reactions, timed waits can expire unresolved, and the queue retains no originating-round budget."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The general active-hand stow path now recognizes ordinary weapons and excludes natural, unarmed, shield and doll cases. A native shortsword set stow produced one reaction, two pistol stows respected the enemy budget, and drawing produced zero."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "Held-pistol penalties now use the wielder-aware effective condition. Native weapon statistics showed a Broken threat edge of 20, multiplier \u00d72 and damage penalty \u22122 alongside a sound \u00d74 pistol. The borrowed-battered branch was verified by source inspection only."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The normal class exchange and raised rank ceiling are supported. The standard class grants the chosen deed itself, so that run cannot verify removal of an Amateur-only deed or incrementing an already owned Extra Grit rank."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "Registration precedes publication. Both feat lists now follow GunslingerFeats, and the progression edit additionally follows GunslingerClass. The focused policy test passed and the enabled native offers were observed. A disabled native transition was not recorded."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "The code distinguishes mindlessness, sight and trained Perception. The native evidence establishes the visible, blind and out-of-range controls but leaves the repaired creature and defense branches at policy-test coverage."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "Caster-specific stacking and measured shot counts replace the earlier global replacement and literal zero. Independent native consumption, actual turn expiry and provider-owned improvements remain unverified."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "Every mandatory selection was completed, and the four-roll combat result is genuine. Prewritten attributes remain unexplained and the two preparation commands use IgnoreCooldown despite the qualifying run's description."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F14",
      "rationale": "Twelve receipts identify the target UMM 0.33.0 profile, including real-time, turn-based and provider-transition observations, artifact hashes and restoration. Production inputs match H. The five s4i sessions on 0.31.1 retain their own identities."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F15",
      "rationale": "The cold provider migration, real provider prerequisite, removal and reapplication are verified. The same-budget manual reload cycle and native respec were expressly left undone."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F16",
      "rationale": "The native BAB 11 schedules and four ordinary reload command types are present. Movement, Manyshot, speed nonstacking, capability removal and sustained turn-based action expenditure remain unresolved."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F17",
      "rationale": "The new per-item, touch-range and bow observations are substantive. Pistol Dazzling Display with the provider, loaded-paper misfire through a swap, Twin Shot comparators and the normal revolver equipment gate are still missing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F18",
      "rationale": "The implementation uses the firing weapon model and counts nonzero playing IDs. Aggregate counts, the last emitter and an unsynchronized device-mix window cannot identify both audible discharges."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F19",
      "rationale": "The Small rig and named pair extend model coverage. The supported motion and equipment views and hand-attributed in-flight visibility through impact are still incomplete."
    },
    {
      "assessment": "rebuttal_rejected",
      "finding_id": "R1-F20",
      "rationale": "The guide reserves aesthetic approval to the owner and permits explicitly incomplete donor art during development. That does not remove the final mission's consumer-assignment requirement. The candidates are available for the owner decision, with integration still open."
    }
  ],
  "request_id": "kmg-codex-dual-pistols-20261206123209-ddec-r02-7abbe2",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds an off-hand action control, native dual attack planning, shared Lightning Reload, general stow provocation, wielder-aware Broken rules, module-aware feat publication and weapon-model audio posts. The target-loader records demonstrate a four-shot sequence with two legal mid-sequence paper reloads and a successful cold Quick Draw provider migration.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the five proposed emblems and the final native feat and action-bar presentation.",
      "Judge grip, aim, animation, discharge sound and the hidden-bolt presentation once the missing footage and audio are available.",
      "Confirm the documented buckler-hand interpretation. Merge and release decisions remain with the owner."
    ],
    "scope_reviewed": "Final correction review of draft PR #267 on codex/dual-pistols against the enrolled mission and master base 92f3e0180050f8d7b08a844adff6865056444ff1. All 20 pending findings were assessed. The unchanged single-firearm input and recovery paths were inspected where the new dual implementation calls them.",
    "unresolved_questions": [
      "The route receipt does not identify the final ability-score contributions or the source of the Amateur's post-creation refill.",
      "The ledger attributes \u22122/\u22122 to the BAB 11 TWF fixture and the player guide says any one-usable-pistol full attack loses its TWF penalty. The off-hand-only native result retained its penalty. Both descriptions need reconciliation with the matched native cases."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
