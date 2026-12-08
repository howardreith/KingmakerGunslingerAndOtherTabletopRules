<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r01-review part=1/2 sha256=3426e0ca25b30523141023321ce360eae2633c386d5567d863a65a81603f00d7 -->
_Part 1 of 2._

### Codex GPT-6.2 Astra — review — round 1 — candidate `5f47095250`

**Decision:** `changes_required` — Two loaded pistols can fire independently, and the focused gate passed. The final checkpoint still has player-visible defects in gun selection, attack scheduling, handling costs, and feat behavior. The submitted evidence also falls short of the required normal character build, target runtime, provider transition, and audiovisual coverage.

## Continuation for Claude

Make the selected physical pistol and the accepted player order survive through execution. Preserve each scheduled attack while rechecking ammunition, grit, the shared Lightning Reload allowance, and opportunities at the action that uses them. Correct the feat exchange, publication, feint, and Broken-condition behavior described in the findings. Then demonstrate the repaired paths with a normally completed build and risk-based native observations on Kingmaker 2.1.7b with UMM 0.33.0. Complete the provider save transition and pair the presentation footage with hand-attributed projectile and audio evidence. Update the acceptance ledger with the actual observations and remaining limits. Use the repository’s guarded disposable fixtures and focused gate, preserve existing identities and excluded-weapon behavior, and keep the work at draft-PR scope.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Maintenance and deed commands do not preserve the player’s chosen pistol
- Location: `src/KingmakerGunslinger/Actions/ExactEquippedFirearmResolver.cs:155`; acceptance: 15, 17, 21, 23, 27
- Trigger: Both pistols need loading or maintenance, a gun changes before delivery, or a character uses a qualifying firearm deed while holding two pistols.
- Expected: Explicit actions expose the eligible pistol and bind the chosen instance through commitment. A change that invalidates that choice cancels or revalidates it. Existing single-gun actions and eligible deeds remain usable.
- Actual: TryResolveActionTarget chooses primary whenever both pistols qualify. Reload makes the same choice and resolves again on delivery. Its queued binding stores ammunition profile, action, and mode revision without the item. RepairTestMusketRuntime still rejects two held firearms. Dead Shot, Targeting Head, Startling Shot, and Pistol-Whip also still call the one-firearm resolver.
- Why it blocks / does not: A player cannot choose which eligible gun to maintain, a queued reload can affect a replacement, and equipping the second pistol disables existing deeds.
- Requested correction: Carry the chosen item from the player control into reload, clear, repair, Lightning Reload, and relevant deed execution. Show the hand, cost, and reason for unavailability. Preserve the simple one-gun path.
- Requested evidence: With two identical pistols, select each in turn for applicable actions. Record the item, chamber, condition, ammunition, grit, and action cost. Queue a reload and replace its target with a same-profile pistol. Demonstrate cancellation or explicit revalidation and a selected-gun attack deed.

**R1-F2** · P1 · defect · blocks readiness — The full-attack filter discards recoverable attacks and overcounts shared ammunition
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:245`; acceptance: 9, 10, 11, 12, 14, 16, 22
- Trigger: A loaded shot restores grit needed for a later reload, both pistols depend on the last cartridge, or only scheduled off-hand attacks remain.
- Expected: A declared full attack retains the native hand, item, and penalties of eligible scheduled attacks. Later slots can use grit regained in the sequence. An ordinary single attack remains available independently.
- Actual: AfterCreateFullAttack permanently removes slots using capacity at construction. HandFireCapacity treats one affordable free reload as unlimited for each hand against the same inventory. The off-hand-only branch also discards all but its first attack and clears the two-weapon claim.
- Why it blocks / does not: A qualifying first shot cannot recover a discarded iterative. Conversely, one shared cartridge can cause a two-hand plan and its penalties to be selected when only one shot is affordable.
- Requested correction: Separate the choice of single versus full attack from execution of its scheduled slots. Account for finite shared ammunition and reevaluate later slots when their turn arrives.
- Requested evidence: Record the native schedule, exact bonuses, action spent, and actual rolls for a multi-iterative character who regains grit on an early loaded shot, two empty pistols sharing one cartridge, and a full attack whose primary becomes unusable. Include an ordinary off-hand single-shot control.

**R1-F3** · P1 · defect · blocks readiness — Lightning Reload can be ignored or allocated to the wrong pistol
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:193`; acceptance: 9, 13, 14, 16, 20, 21
- Trigger: Ordinary reloading costs a move action and the unused Lightning Reload allowance is the only way to fire an empty pistol now.
- Expected: A currently legal free Lightning Reload can enable one attack with the appropriate pistol. Its allowance is shared and used once. Its reload exception leaves any holster opportunity intact.
- Actual: MayConstructAttack and AfterCreateSingleAttack call Capacity without a Lightning Reload target. Full-attack planning calls FreeLightningTarget with assumeEmpty for both guns, which prefers the primary even when the next gun needing the deed is the secondary.
- Why it blocks / does not: A legal attack can be refused before construction or lose its off-hand slot while the shared deed remains available.
- Requested correction: Include the deed in factory and single-attack feasibility and select the exact pistol when its scheduled slot needs the shared reload.
- Requested evidence: Use a deed holder with legal handling, auto-use enabled, loose ammunition, and matching Rapid Reload. Exercise both empty pistols and a loaded primary with an empty secondary. Record the selected item, action, ammunition, opportunity, and refusal of a second Lightning Reload that round.

**R1-F4** · P1 · defect · blocks readiness — Dual attack orders can release a misfire hold after their authority has expired
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:216`; acceptance: 16, 19, 27
- Trigger: An already queued dual order reaches planning after a pistol misfires, or a constructed order is previewed or cancelled.
- Expected: Only a valid new order can authorize further use of the affected item. Pre-break work stays stale after recovery, and the other pistol retains its own eligibility.
- Actual: The dual path marks a command during construction. Begin later reads the current weapons and releases suppression on both solely from that marker. It lacks the item epochs, accepted submission, and preview/cancellation checks used by NativeFirearmAttackOrder for a single gun.
- Why it blocks / does not: An order queued before a misfire can release the affected pistol’s hold when its plan is constructed later. That violates the existing recovery contract for stale work.
- Requested correction: Bind dual orders to accepted player input, the target, the exact items, and their degradation epochs. Preserve preview, cancellation, and committed-recovery semantics at the ordinary player entry points.
- Requested evidence: Through player input, queue an order before a misfire, preview and cancel another order, then issue a fresh order. Record which gun can fire before and after exact-item recovery, with ammunition and target identity for each attempt.

**R1-F5** · P1 · defect · blocks readiness — Later shots have a gap between preparation and execution
- Location: `src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs:321`; acceptance: 14, 16, 17, 22, 27, 28
- Trigger: Equipment, actor state, or the command changes after the previous attack resolves and before the next animation starts.
- Expected: Each subsequent shot validates its bound gun at the point it can still be stopped. Completed effects remain committed once, and interrupted work ends cleanly.
- Actual: AfterAction prepares the following attack, including an inline reload. BeforeStartAttack calls Prepare only for the first attack. Later starts have no equivalent guard for an intervening item change or loss of eligibility. The recorded lifecycle cases cover target death, item removal at one boundary, and stun before starting. The recorded InterruptAll was ignored by the engine.
- Why it blocks / does not: A replacement or interruption between preparation and the next attack escapes the exact-item check. The receipts do not establish what happens to committed ammunition, queued work, or ownership at that boundary.
- Requested correction: Revalidate later attacks at their actual start and make the reload and shot commitment boundaries explicit. Preserve any reload that legitimately completed before a cancellation.
- Requested evidence: Intervene after a later shot has been prepared and before it starts. Cover an item swap, effective cancellation, actor incapacity or death, movement, and area or combat-mode transition. Record both item identities, rounds, inventory, command termination, and the next ordinary action.

**R1-F6** · P1 · defect · blocks readiness — Deferred opportunities can use the wrong budget or arrive after the reload commits
- Location: `src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs:77`; acceptance: 14, 19, 20, 21, 27
- Trigger: A threatened character fires and legally handles a pistol in the same tick, or a reaction is still pending when the foe’s opportunities refresh.
- Expected: Each real firing, holstering, or loading opportunity resolves against the enemy entitled to it and the budget available for that action. Interruption takes effect at the appropriate commitment point.
- Actual: Reload execution requests reactions and immediately commits the chamber and ammunition transaction. The first request enters the native per-tick set, which also handles ranged firing. Further requests can wait 0.25 to 8 seconds and use the foe’s budget at dispatch. Multiple ready entries for one foe can be dispatched together.
- Why it blocks / does not: A shot and the first handling action can coalesce. A later reaction can use a refreshed round’s budget, and an incapacitating reaction cannot interrupt a reload that has already committed.
- Requested correction: Coordinate native firing and handling opportunities with the action being resolved. Preserve the originating budget, action order, actual exceptions, and the consequences of a reaction.
- Requested evidence: Record source-attributed opportunities in a real fire/holster/reload sequence with one and multiple available reactions, a round boundary, an incapacitating reaction, and Lightning Reload. Compare reaction order with chamber and inventory commits.

**R1-F7** · P2 · defect · blocks readiness — Ordinary sheathing provokes only for early pistols
- Location: `src/KingmakerGunslinger/QuickDraw/QuickDrawEquipmentPatches.cs:238`; acceptance: 4, 5, 20
- Trigger: A threatened Quick Draw holder stows a sword or crossbow through a supported set or active-hand change.
- Expected: On the supported general draw/stow paths, drawing does not provoke and ordinary sheathing does. The action cost and the opportunity are independent.
- Actual: ProvokeStowedPistols explicitly gates the reaction on IsEarlyPistol. The ledger acknowledges that an ordinary stow of any other weapon keeps the native nonprovoking behavior.
- Why it blocks / does not: General Quick Draw permits a threatened character to put away a supported non-firearm without the ordinary sheathing opportunity required by the mission.
- Requested correction: Apply the required sheathing rule to actual weapon stows on the general equipment paths. Keep shield operations, item retrieval, and inventory-doll refreshes distinct.
- Requested evidence: With a threatening foe, draw and stow a melee weapon and a non-firearm ranged weapon. Record both the native action charge and the reaction, including a set change.

**R1-F8** · P1 · defect · blocks readiness — Broken penalties use the stored condition and omit critical-hit restrictions
- Location: `src/KingmakerGunslinger/Firing/FirearmBrokenConditionPatches.cs:19`; acceptance: 16, 18, 19
- Trigger: A character fires another character’s battered pistol, or scores a potential critical hit with a Broken early pistol.
- Expected: The firing item’s effective Broken condition governs attack, damage, misfire, and the Broken weapon’s natural-20/×2 critical rule. Its partner uses its own condition.
- Actual: The new attack and damage hook reads the stored Condition. A battered pistol held by someone other than its original owner can have stored Normal and effective Broken. The hooks also add only the numeric penalties, leaving the pistol’s normal critical threat and ×4 multiplier in place.
- Why it blocks / does not: The same gun can count as Broken for misfires and healthy for attack or damage. A genuinely Broken pistol can retain healthy critical damage.
- Requested correction: Use the existing wielder-aware effective condition and apply the complete Broken weapon rules to the exact early pistol.
- Requested evidence: Compare a healthy gun, a misfire-broken gun, and a borrowed battered gun. Record native attack, damage, threat, confirmation, multiplier, and misfire values per hand, including after repair or return to the original owner.

**R1-F9** · P1 · defect · blocks readiness — The Amateur exchange grants Extra Grit without surrendering the exchanged feat
- Location: `src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs:298`; acceptance: 8, 28
- Trigger: An Amateur with Quick Clear takes Mysterious Stranger and chooses the trade, or a Gunslinger repeatedly selects Extra Grit.
- Expected: Keeping Amateur and exchanging it have distinct ownership results. The exchange removes only the Amateur-sourced benefits and grants the correct Extra Grit rank. Other deed sources remain valid.
- Actual: The trade option uses AddFacts to grant Extra Grit and leaves Amateur Gunslinger and the selected deed owned. Its description assumes the class grants every first-level deed. Mysterious Stranger, for example, removes Quick Clear. Extra Grit also has a fixed ten-rank ceiling despite its published repeatability for Gunslingers.
- Why it blocks / does not: A character can trade Amateur for Extra Grit while retaining an archetype-excluded deed. The rank ceiling also rejects otherwise legal repeat selections.
- Requested correction: Implement a source-aware, reversible exchange and support the legally attainable Extra Grit ranks. Handle a character who already took Extra Grit as an Amateur.
- Requested evidence: Exercise keep and trade on a normal grit class and an archetype that replaces the chosen deed. Record facts and their sources, Extra Grit rank, daily start, cap, and regain before and after the exchange, cancelled preview, save/load, and respec.

**R1-F10** · P2 · defect · blocks readiness — New Gunslinger feats bypass the module’s publication setting
- Location: `src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs:361`; acceptance: 3, 7, 8, 28
- Trigger: The Gunslinger module is disabled when the late feat publisher initializes.
- Expected: New feat offers and progression edits honor the active module policy. Existing saved identities remain resolvable.
- Actual: GritFeatsModule publishes into basic and combat selections and appends the exchange to level one without checking the Gunslinger publication setting. The existing FeatureModulePublicationPlan explicitly gates GunslingerFeats, while core registration remains available for save compatibility.
- Why it blocks / does not: Players who disable the module are still offered new Gunslinger content, including Amateur Gunslinger on ordinary characters.
- Requested correction: Use the repository’s registration and publication distinction for the new Gunslinger feats and progression entry. Preserve Quick Draw’s general weapon applicability.
- Requested evidence: Inspect actual general and bonus choices and the level-one progression with the module enabled and disabled. Load an existing holder under the supported setting transition and verify identity preservation.

**R1-F11** · P1 · defect · blocks readiness — Feint eligibility and defense do not implement the native creature and visibility distinctions
- Location: `src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs:76`; acceptance: 24, 25
- Trigger: Gun Twirling is used against a mindless skeleton, an opponent unable to see the performer, or a target with substantial untrained Perception bonuses.
- Expected: Validate actual visibility and creature eligibility before payment. Apply the ordinary Bluff defense, including the trained Sense Motive alternative under the documented Perception mapping.
- Actual: The target checker tests positive modified Intelligence, Blindness, and two invisibility conditions. The repository documents native mindless creatures with positive Intelligence. The check does not establish that the particular target sees the performer. FeintDifficulty always compares the full Perception modifier, including for an untrained target.
- Why it blocks / does not: An invalid attempt can consume grit and affect a mindless or unaware target. An untrained target can also receive an inflated defense.
- Requested correction: Use the target’s actual ability to perceive the performer, distinguish mindlessness from animal Intelligence using established game representations, and apply the mapped skill defense only when eligible.
- Requested evidence: Record eligibility, distance at commitment, defense calculation, roll, and grit for a mindless target, an animal, trained and untrained targets, and a performer hidden from or visible to the target. Include the 30-foot boundary and a performed failure.

**R1-F12** · P1 · defect · blocks readiness — Feint successes overwrite one another and their next-turn behavior is unverified
- Location: `src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs:226`; acceptance: 7, 24, 25
- Trigger: Two actors feint the same target, the performer waits until their next turn to attack, or a provider feint improvement is owned.
- Expected: Each performer retains their own eligible follow-up through the specified expiry. Only the appropriate attack consumes it, and separately owned improvements have their documented effects.
- Actual: The target buff uses StackingType.Replace, so a second performer can overwrite the first performer’s unused success. Its duration is a fixed one-round timer. The recorded follow-ups are immediate and the recorded feint sessions resolved none of the three optional Call of the Wild feint features. The probe also writes attackRollsByFeint as a literal zero.
- Why it blocks / does not: A performer can lose a valid follow-up to someone else’s feint. The ordinary next-turn window and the claimed separately owned improvements lack native proof.
- Requested correction: Track the effect by performer and target, implement or establish the correct next-turn expiry, and verify the optional provider effects using actual ownership. Measure the feint’s shot count from events.
- Requested evidence: Have two performers feint one target before either follows up. Observe both independent consumptions and expiration across real turns. With the compatible provider present, exercise Improved, Greater, and Ranged Feint with and without ownership and record action, affected attacks, grit, and ammunition.

**R1-F13** · P1 · evidence_gap · blocks readiness — The submitted level-up route bypasses required choices
- Location: `tools/LoaderCompatHarness/DualPistolLevelUpRouteProbe.cs:179`; acceptance: 7, 8, 10, 14, 18, 28
- Trigger: The level-8 and Amateur probe runs are used to claim normal character-build acceptance.
- Expected: At least one character completes legal level-ups with all mandatory choices and uses normally granted abilities through the ordinary combat entry point.
- Actual: LevelWith records outstanding selectable choices and then invokes ApplyLevelup directly. The receipt shows KMG_GunTraining_Selection still open at Gunslinger 5 and FighterFeatSelection open on the Amateur route. The combat probe can add the paper toggle directly, seeds both chambers, adds 100 attack bonus, and ignores command cooldown. It recorded three rolls, one cartridge spent, and an Interrupt result.
- Why it blocks / does not: The probe demonstrates individual selections and firing mechanics, but it cannot establish the mission’s explicit completion condition of a normally built character firing and legally reloading.
- Requested correction: Complete and commit a valid build through the normal readiness checks. Use its granted controls to prepare and sustain the combat sequence. Label the existing assisted run as a mechanics fixture.
- Requested evidence: Show the completed choices and acquired facts, the paper-mode and reload grants, an accepted player attack, exact hand-by-hand rolls and reload expenditure, and the resulting command and action budget.

**R1-F14** · P1 · evidence_gap · blocks readiness — Native qualification used a different loader from the mission target
- Location: `docs/evidence/dual-pistols/native-runs.json:3`; acceptance: 1, 3, 6, 14, 20, 26, 28
- Trigger: The final checkpoint relies on the 24 development sessions as integrated runtime qualification.
- Expected: The integrated feature is exercised on Kingmaker 2.1.7b under the target loader using the authorized disposable copy.
- Actual: Every production native session identifies UMM 0.31.1. The focused build also uses the repository’s pinned 0.31.1.0 compile reference. There is no integrated runtime observation on UMM 0.33.0.
- Why it blocks / does not: The mission names UMM 0.33.0 as the target. The changes depend on runtime-sensitive Harmony hooks, native commands, provider initialization, and presentation.
- Requested correction: Qualify the affected paths on the guarded 0.33.0 profile and retain the 0.31.1 observations under their actual loader and producer.
- Requested evidence: Provide the target loader, candidate package and DLL identities, provider settings, representative turn-based and real-time results, and restoration receipt. A specific guarded prerequisite failure should remain recorded as unverified.

**R1-F15** · P1 · evidence_gap · blocks readiness — Quick Draw migration and the manual reload cycle lack end-to-end evidence
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:26`; acceptance: 1, 2, 3, 4, 5, 6, 28
- Trigger: A fallback owner installs Proper Flanking 2, rebuilds the character, or manually frees a hand and restores the original loadout.
- Expected: The provider transition preserves one effective general feat, live ownership, actual drawing, and prerequisite recognition. Manual cycling preserves the cost of obtaining a free hand.
- Actual: The provider test grants a fallback fact in an already initialized provider session. The cold save reload uses the fallback-only profile. Neither carries a saved fallback holder into a fresh provider process or through respec. The equipment probes measure individual changes, including resetting cooldowns between observations, without completing the required stow/reload/redraw cycle on one budget.
- Why it blocks / does not: A saved holder could lose provider prerequisite recognition, retain stale ownership, or gain a free manual reload cycle despite the isolated checks passing.
- Requested correction: Complete the cold provider transition, preview/removal/respec/reapplication, and the full manual cycle. Exercise the supported provider settings and initialization boundaries on the applicable equipment paths.
- Requested evidence: Record selectable identities, source facts and provider UnitPart, an actual provider prerequisite, turn-based budget and real-time timing. Carry the same budget through dual pistols, one free hand, reload, and redraw. Include representative melee, two-handed, shield/retrieval, and inventory-doll controls.

**R1-F16** · P1 · evidence_gap · blocks readiness — High-BAB attack arithmetic and all four reload costs lack native verification
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:36`; acceptance: 10, 11, 12, 13, 14, 21, 22
- Trigger: The character gains higher iteratives, adds an extra-attack source, changes ammunition, or loses part of the sustained-fire route.
- Expected: Native planning and actual rolls establish three primary and one, two, or three off-hand attacks at BAB +11. Native commands establish Standard/Move/Move/Free reloads and legal continuation in both modes.
- Actual: The highest evidenced route has BAB +8 and no Improved Two-Weapon Fighting. The BAB +11 test filters supplied slots. The four ordinary reload costs are marked offline, and the removal cases do not exercise the full set of ammunition, auto-use, feat, and live-grit boundaries.
- Why it blocks / does not: The decisive attack-count and action-economy claims are exactly where the new command filter and reload handling intervene.
- Requested correction: Complete the required native arithmetic and reload cases with labeled high-level fixtures. Exercise the risk-bearing combinations across turn-based and real-time combat.
- Requested evidence: Record planned and actual hand, per-roll bonus, action budget or timing, and inventory/chamber deltas. Cover TWF/Improved/Greater, Rapid Shot’s one attack and −2, haste/speed nonstacking, movement and Manyshot controls, the four reload costs, auto-use off, and removal of each required handling resource.

**R1-F17** · P1 · evidence_gap · blocks readiness — Selected-gun feat, ammunition, deed, and regression claims remain unverified
- Location: `docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md:43`; acceptance: 7, 10, 16, 17, 18, 19, 21, 23, 29
- Trigger: Different pistols, ammunition, training, ranges, or provider feat checks affect successive attacks.
- Expected: Existing class, feat, range, damage, and ammunition rules use the physical firing item. Dazzling Display works with the qualifying pistol. Shared paths preserve existing weapon behavior.
- Actual: The receipts establish an off-hand enhancement, some misfire isolation, a same-blueprint save/load, and single-pistol, musket, crossbow, and melee controls. They do not establish off-hand Gun Training damage, the touch-AC boundary, loaded paper identity through a preference change and misfire, or Twin Shot from one versus two guns. The inventory flags Call of the Wild’s category-based Dazzling Display check, but the route only selects the feat. Bow and legacy revolver regression observations are also missing.
- Why it blocks / does not: An attack can use the correct hand yet apply the other gun’s damage, an inherited crossbow category, or the wrong ammunition and deed effects.
- Requested correction: Complete the per-item integration and regression observations, including actual use of the relevant abilities and matching versus nonmatching firearm choices.
- Requested evidence: Show per-hand attack and damage breakdowns for proficiency, Focus and its dependents, Point-Blank/Precise Shot, Deadly Aim, Gun Training, and effective touch range. Exercise pistol Dazzling Display on the provider stack, loaded-paper misfire and consumption once through a swap, and Twin Shot using one and two pistols. Include an ordinary bow and the legacy revolver’s existing recognition and equipment restriction.

**R1-F18** · P1 · defect · blocks readiness — Discharge audio is actor-bound and the footage records attempts as successful posts
- Location: `src/KingmakerGunslinger/Audio/FirearmSoundRuntime.cs:162`; acceptance: 26
- Trigger: Either pistol fires, including when its audio emitter or Wwise post is unavailable.
- Expected: The firing pistol drives the discharge audio, with one successful post for the committed shot and audible evidence synchronized to each hand.
- Actual: TryPostCommittedDischarge uses the wielder’s root GameObject and receives no firing item or hand. The footage probe labels a change in _committedDischargeAttempts as firingSoundPosts, although that counter increments before emitter resolution or Wwise acceptance. All four submitted WebMs are video-only.
- Why it blocks / does not: The receipt can report a firing sound even when posting fails, and the submitted footage gives the owner no audio to assess.
- Requested correction: Carry the firing item or hand to the audio emitter, observe accepted native posts, and supply synchronized game audio with the footage.
- Requested evidence: For each hand, correlate the command, shot, item, emitter, successful playing ID, and audible discharge. Include a refused or skipped shot as a control.

**R1-F19** · P1 · evidence_gap · blocks readiness — The visual and projectile evidence covers only part of the required presentation
- Location: `tools/make_dual_pistols_native_receipt.py:6`; acceptance: 26, 27, 29
- Trigger: A supported named pistol or different body rig uses the dual animation, or a hidden projectile must be attributed through impact.
- Expected: Production gameplay demonstrates the supported early-pistol visuals and rig families, coherent handling transitions, and hand-attributed projectile behavior with a visible native control.
- Actual: The clips cover one synthetic rig and a limited weapon pairing. The ledger leaves small and other body rigs open. The receipt generator removes flightFrames and the raw attack/damage streams. Selected renderer and launch observations survive, but the supplied evidence does not trace each hand’s hidden renderer and trail through flight to its corresponding hit, miss, and impact.
- Why it blocks / does not: The owner cannot judge all required grip and motion cases or verify that hiding the inherited bolt preserved each shot’s mechanical result.
- Requested correction: Map supported items to their actual visual assets and cover those assets and relevant body variants. Retain a compact, reviewable per-shot record of launch, in-flight visibility, result, impact, and pool restoration.
- Requested evidence: Pair gameplay-camera footage with exact-hand observations for repeated shots, movement, target turns, idle, draw/put-away, equipment and inventory presentation, and a refused shot. Include relevant small/body rigs, named visuals, and the visible crossbow comparison.

**R1-F20** · P2 · required_gap · blocks readiness — Player-visible feat icons are still interim donor assignments
- Location: `src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs:184`; acceptance: 2, 7, 8
- Trigger: A player compares the new feats during level-up or finds Gun Twirling among the granted actions.
- Expected: New visible concepts have finished, identifiable icons with intentional sharing among equivalent feat, action, and effect consumers.
- Actual: Gun Twirling uses Dazzling Display’s icon, fallback Quick Draw uses Improved Initiative, and the other new feat concepts use grit/deed donors. The catalog and acceptance ledger expressly call these interim assignments.
- Why it blocks / does not: Sprint 3 requires finished icons. The repository art guide requires a recognizable identity for a new visible concept, and the current assignments conflate selectable feats.
- Requested correction: Complete the new concepts’ art and consumer assignments under the icon guide. Preserve the provider’s canonical art and existing protected assignments.
- Requested evidence: Provide the catalog mapping, affected export checks, and native feat-selection and action-bar views at normal size for owner visual review.

#### Evidence assessment

- **Inspected:** The enrolled mission, repository instructions and validation policy, developer report and transcript, controller gate receipt, empty prior-findings ledger, changed-file list, and feature diff from 92f3e0180050f8d7b08a844adff6865056444ff1 to the candidate.; Production attack planning and order handling, item resolution, reload and recovery commands, opportunities, feat publication and grit, provider adaptation, projectile and audio paths, blueprint identities, icon assignments, and the affected tests.; The acceptance ledger, baseline and production session extracts, receipt generator, level-up and combat probes, provider and persistence probes, footage capture code, and submitted presentation artifacts. A Git comparison confirmed that s4h through the candidate changed the ledger, receipt, generator, and session recipe only.
- **Executed verification:** The controller receipt binds the focused gate to 5f47095250ed9e890339371f98102a2374181958. Release production compilation passed against the pinned UMM 0.31.1.0 and Harmony12 1.2.0.1 references. The dual-pistols filter passed 19 of 19 selected tests out of 3,323 registered. Exit code was 0 and elapsed time was 3.0 seconds.; The native receipt contains 24 development sessions on s4a through s4h using Kingmaker 2.1.7b, UMM 0.31.1, and KMCS_AFTER_NORMAL_012_MODONLY.zks. It records 17 PASS and 7 FAIL results. The last s4h dedicated opportunity session passed. The s4h combined session failed while waiting for engagement. Its subsequently edited recipe has no passing rerun in the inputs.; Recorded native observations include two loaded shots at the expected untrained penalties, a single shot without the two-weapon penalty, and a level-8 fixture firing primary/off-hand/primary at adjusted bonuses +9/+9/+4 while consuming one paper cartridge. Separate observations cover turn-based action expenditure, a misfire affecting one pistol, target death, removal of the other pistol, and distinct same-blueprint states after a fresh-process load.; The provider session recorded Proper Flanking 2 1.2.3-2.1 with Call of the Wild 1.14.4c-2.1, one selectable Quick Draw, and removal of three provider equipment prefixes. Fallback and provider runs recorded charged pistol stows and free draws. Dedicated handling cases recorded one or two hostile attacks according to the foe’s available opportunities.; The historical baseline recorded the inherited projectile launching from Locator_PalmFX_Left for both hands and a visible native crossbow control. Its session failed on two missing screenshots. Production observations and the submitted contact sheet show separate muzzle bursts and sampled hidden bolt renderers. The four submitted WebMs contain VP8 video without an audio track.
- **Source inspection only:** The wrong-item, scheduling, order-lifetime, delayed-opportunity, feat-exchange, module-publication, Broken-condition, and feint findings below follow from the production paths. The triggering scenarios are identified separately from observed native failures.; The domain planner takes an already constructed hand list. Its passing cases do not establish the game’s BAB +11 schedule, native action costs, or the lifetime of a queued command.; The shared Lightning Reload marker, provider-equivalence AddFacts component, and optional feint adapters exist in source. Their presence does not establish their behavior through the missing player, save, and provider paths.
- **Required gaps:** Exact player-selected actions, live attack scheduling, order safety, opportunity accounting, feat semantics, and module-setting behavior require correction and observation.; Required native observations remain for a normally completed build, the 0.33.0 loader, provider migration and respec, BAB +11 arithmetic, reload costs, per-item feat and deed integration, interruption boundaries, and affected regression controls.; Presentation still needs successful hand-attributed audio, reviewable projectile evidence through impact, supported visual and rig coverage, and finished feat icons.
- **Limitations:** This was a read-only review. I did not rerun a build, launch the game, access the network, or alter the candidate.; The foreground transcript points to the controller gate receipt. It does not independently confirm the separately reported 250-test s4h invocation. The native records are extracts with producer and artifact hashes. Several raw event and per-frame streams are intentionally omitted.; Earlier development runs establish the behaviors they recorded on their respective producers. Only s4h has product source identical to the candidate. The focused gate appropriately deferred release packaging and the complete domain suite.

#### Summary

- **Delivered behavior:** The candidate adds a definition-based dual early-pistol attack path, per-item reload evaluation, a general Quick Draw fallback and Proper Flanking 2 adapter, grit feats and a firearm feint, dual-hand animation, and muzzle effects. Native records demonstrate independent loaded shots, a sustained three-shot fixture, several item-state and interruption cases, and parts of the provider and opportunity behavior.
- **Scope reviewed:** Final checkpoint for the full six-sprint dual-pistols mission and acceptance cases 1–29 on draft PR #267, from master 92f3e0180050f8d7b08a844adff6865056444ff1 to 5f47095250ed9e890339371f98102a2374181958. No owner amendment or prior finding applies.
- **Pending later-phase work:** none
- **Unresolved questions:** What existing supported rule establishes that a buckler leaves a hand available for manual firearm loading? The ledger identifies this as a developer interpretation.
- **Remaining owner review:** Judge the gameplay-camera pose, grip, muzzle burst and its lingering floor embers, synchronized audio, and final icon readability once the required presentation evidence is available.; Resolve the documented buckler interpretation if the existing supported rules do not settle it. The guarded fixture shows that the candidate permits the reload.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.174.0`, thread `01a24d78-8254-7280-9006-50f9b356cc00`, duration 1147.6s, response sha256 `82304d04e4761d4de6bad17955e6d5149b843f9671ea171a5ad37fb3c63ecb83`, request `kmg-codex-dual-pistols-20261206123209-ddec-r01-819294`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "5f47095250ed9e890339371f98102a2374181958",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Two loaded pistols can fire independently, and the focused gate passed. The final checkpoint still has player-visible defects in gun selection, attack scheduling, handling costs, and feat behavior. The submitted evidence also falls short of the required normal character build, target runtime, provider transition, and audiovisual coverage.\n\n## Continuation for Claude\n\nMake the selected physical pistol and the accepted player order survive through execution. Preserve each scheduled attack while rechecking ammunition, grit, the shared Lightning Reload allowance, and opportunities at the action that uses them. Correct the feat exchange, publication, feint, and Broken-condition behavior described in the findings. Then demonstrate the repaired paths with a normally completed build and risk-based native observations on Kingmaker 2.1.7b with UMM 0.33.0. Complete the provider save transition and pair the presentation footage with hand-attributed projectile and audio evidence. Update the acceptance ledger with the actual observations and remaining limits. Use the repository\u2019s guarded disposable fixtures and focused gate, preserve existing identities and excluded-weapon behavior, and keep the work at draft-PR scope.",
  "evidence_assessment": {
    "executed_verification": [
      "The controller receipt binds the focused gate to 5f47095250ed9e890339371f98102a2374181958. Release production compilation passed against the pinned UMM 0.31.1.0 and Harmony12 1.2.0.1 references. The dual-pistols filter passed 19 of 19 selected tests out of 3,323 registered. Exit code was 0 and elapsed time was 3.0 seconds.",
      "The native receipt contains 24 development sessions on s4a through s4h using Kingmaker 2.1.7b, UMM 0.31.1, and KMCS_AFTER_NORMAL_012_MODONLY.zks. It records 17 PASS and 7 FAIL results. The last s4h dedicated opportunity session passed. The s4h combined session failed while waiting for engagement. Its subsequently edited recipe has no passing rerun in the inputs.",
      "Recorded native observations include two loaded shots at the expected untrained penalties, a single shot without the two-weapon penalty, and a level-8 fixture firing primary/off-hand/primary at adjusted bonuses +9/+9/+4 while consuming one paper cartridge. Separate observations cover turn-based action expenditure, a misfire affecting one pistol, target death, removal of the other pistol, and distinct same-blueprint states after a fresh-process load.",
      "The provider session recorded Proper Flanking 2 1.2.3-2.1 with Call of the Wild 1.14.4c-2.1, one selectable Quick Draw, and removal of three provider equipment prefixes. Fallback and provider runs recorded charged pistol stows and free draws. Dedicated handling cases recorded one or two hostile attacks according to the foe\u2019s available opportunities.",
      "The historical baseline recorded the inherited projectile launching from Locator_PalmFX_Left for both hands and a visible native crossbow control. Its session failed on two missing screenshots. Production observations and the submitted contact sheet show separate muzzle bursts and sampled hidden bolt renderers. The four submitted WebMs contain VP8 video without an audio track."
    ],
    "inspected": [
      "The enrolled mission, repository instructions and validation policy, developer report and transcript, controller gate receipt, empty prior-findings ledger, changed-file list, and feature diff from 92f3e0180050f8d7b08a844adff6865056444ff1 to the candidate.",
      "Production attack planning and order handling, item resolution, reload and recovery commands, opportunities, feat publication and grit, provider adaptation, projectile and audio paths, blueprint identities, icon assignments, and the affected tests.",
      "The acceptance ledger, baseline and production session extracts, receipt generator, level-up and combat probes, provider and persistence probes, footage capture code, and submitted presentation artifacts. A Git comparison confirmed that s4h through the candidate changed the ledger, receipt, generator, and session recipe only."
    ],
    "limitations": [
      "This was a read-only review. I did not rerun a build, launch the game, access the network, or alter the candidate.",
      "The foreground transcript points to the controller gate receipt. It does not independently confirm the separately reported 250-test s4h invocation. The native records are extracts with producer and artifact hashes. Several raw event and per-frame streams are intentionally omitted.",
      "Earlier development runs establish the behaviors they recorded on their respective producers. Only s4h has product source identical to the candidate. The focused gate appropriately deferred release packaging and the complete domain suite."
    ],
    "required_gaps": [
      "Exact player-selected actions, live attack scheduling, order safety, opportunity accounting, feat semantics, and module-setting behavior require correction and observation.",
      "Required native observations remain for a normally completed build, the 0.33.0 loader, provider migration and respec, BAB +11 arithmetic, reload costs, per-item feat and deed integration, interruption boundaries, and affected regression controls.",
      "Presentation still needs successful hand-attributed audio, reviewable projectile evidence through impact, supported visual and rig coverage, and finished feat icons."
    ],
    "source_inspection_only": [
      "The wrong-item, scheduling, order-lifetime, delayed-opportunity, feat-exchange, module-publication, Broken-condition, and feint findings below follow from the production paths. The triggering scenarios are identified separately from observed native failures.",
      "The domain planner takes an already constructed hand list. Its passing cases do not establish the game\u2019s BAB +11 schedule, native action costs, or the lifetime of a queued command.",
      "The shared Lightning Reload marker, provider-equivalence AddFacts component, and optional feint adapters exist in source. Their presence does not establish their behavior through the missing player, save, and provider paths."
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
      "actual": "TryResolveActionTarget chooses primary whenever both pistols qualify. Reload makes the same choice and resolves again on delivery. Its queued binding stores ammunition profile, action, and mode revision without the item. RepairTestMusketRuntime still rejects two held firearms. Dead Shot, Targeting Head, Startling Shot, and Pistol-Whip also still call the one-firearm resolver.",
      "blocking_rationale": "A player cannot choose which eligible gun to maintain, a queued reload can affect a replacement, and equipping the second pistol disables existing deeds.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Explicit actions expose the eligible pistol and bind the chosen instance through commitment. A change that invalidates that choice cancels or revalidates it. Existing single-gun actions and eligible deeds remain usable.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Actions/ExactEquippedFirearmResolver.cs",
        "line": 155
      },
      "priority": "P1",
      "requested_correction": "Carry the chosen item from the player control into reload, clear, repair, Lightning Reload, and relevant deed execution. Show the hand, cost, and reason for unavailability. Preserve the simple one-gun path.",
      "requested_evidence": "With two identical pistols, select each in turn for applicable actions. Record the item, chamber, condition, ammunition, grit, and action cost. Queue a reload and replace its target with a same-profile pistol. Demonstrate cancellation or explicit revalidation and a selected-gun attack deed.",
      "title": "Maintenance and deed commands do not preserve the player\u2019s chosen pistol",
      "trigger": "Both pistols need loading or maintenance, a gun changes before delivery, or a character uses a qualifying firearm deed while holding two pistols."
    },
    {
      "acceptance_ids": [
        "9",
        "10",
        "11",
        "12",
        "14",
        "16",
        "22"
      ],
      "actual": "AfterCreateFullAttack permanently removes slots using capacity at construction. HandFireCapacity treats one affordable free reload as unlimited for each hand against the same inventory. The off-hand-only branch also discards all but its first attack and clears the two-weapon claim.",
      "blocking_rationale": "A qualifying first shot cannot recover a discarded iterative. Conversely, one shared cartridge can cause a two-hand plan and its penalties to be selected when only one shot is affordable.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A declared full attack retains the native hand, item, and penalties of eligible scheduled attacks. Later slots can use grit regained in the sequence. An ordinary single attack remains available independently.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 245
      },
      "priority": "P1",
      "requested_correction": "Separate the choice of single versus full attack from execution of its scheduled slots. Account for finite shared ammunition and reevaluate later slots when their turn arrives.",
      "requested_evidence": "Record the native schedule, exact bonuses, action spent, and actual rolls for a multi-iterative character who regains grit on an early loaded shot, two empty pistols sharing one cartridge, and a full attack whose primary becomes unusable. Include an ordinary off-hand single-shot control.",
      "title": "The full-attack filter discards recoverable attacks and overcounts shared ammunition",
      "trigger": "A loaded shot restores grit needed for a later reload, both pistols depend on the last cartridge, or only scheduled off-hand attacks remain."
    },
    {
      "acceptance_ids": [
        "9",
        "13",
        "14",
        "16",
        "20",
        "21"
      ],
      "actual": "MayConstructAttack and AfterCreateSingleAttack call Capacity without a Lightning Reload target. Full-attack planning calls FreeLightningTarget with assumeEmpty for both guns, which prefers the primary even when the next gun needing the deed is the secondary.",
      "blocking_rationale": "A legal attack can be refused before construction or lose its off-hand slot while the shared deed remains available.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A currently legal free Lightning Reload can enable one attack with the appropriate pistol. Its allowance is shared and used once. Its reload exception leaves any holster opportunity intact.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 193
      },
      "priority": "P1",
      "requested_correction": "Include the deed in factory and single-attack feasibility and select the exact pistol when its scheduled slot needs the shared reload.",
      "requested_evidence": "Use a deed holder with legal handling, auto-use enabled, loose ammunition, and matching Rapid Reload. Exercise both empty pistols and a loaded primary with an empty secondary. Record the selected item, action, ammunition, opportunity, and refusal of a second Lightning Reload that round.",
      "title": "Lightning Reload can be ignored or allocated to the wrong pistol",
      "trigger": "Ordinary reloading costs a move action and the unused Lightning Reload allowance is the only way to fire an empty pistol now."
    },
    {
      "acceptance_ids": [
        "16",
        "19",
        "27"
      ],
      "actual": "The dual path marks a command during construction. Begin later reads the current weapons and releases suppression on both solely from that marker. It lacks the item epochs, accepted submission, and preview/cancellation checks used by NativeFirearmAttackOrder for a single gun.",
      "blocking_rationale": "An order queued before a misfire can release the affected pistol\u2019s hold when its plan is constructed later. That violates the existing recovery contract for stale work.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only a valid new order can authorize further use of the affected item. Pre-break work stays stale after recovery, and the other pistol retains its own eligibility.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 216
      },
      "priority": "P1",
      "requested_correction": "Bind dual orders to accepted player input, the target, the exact items, and their degradation epochs. Preserve preview, cancellation, and committed-recovery semantics at the ordinary player entry points.",
      "requested_evidence": "Through player input, queue an order before a misfire, preview and cancel another order, then issue a fresh order. Record which gun can fire before and after exact-item recovery, with ammunition and target identity for each attempt.",
      "title": "Dual attack orders can release a misfire hold after their authority has expired",
      "trigger": "An already queued dual order reaches planning after a pistol misfires, or a constructed order is previewed or cancelled."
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
      "actual": "AfterAction prepares the following attack, including an inline reload. BeforeStartAttack calls Prepare only for the first attack. Later starts have no equivalent guard for an intervening item change or loss of eligibility. The recorded lifecycle cases cover target death, item removal at one boundary, and stun before starting. The recorded InterruptAll was ignored by the engine.",
      "blocking_rationale": "A replacement or interruption between preparation and the next attack escapes the exact-item check. The receipts do not establish what happens to committed ammunition, queued work, or ownership at that boundary.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each subsequent shot validates its bound gun at the point it can still be stopped. Completed effects remain committed once, and interrupted work ends cleanly.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs",
        "line": 321
      },
      "priority": "P1",
      "requested_correction": "Revalidate later attacks at their actual start and make the reload and shot commitment boundaries explicit. Preserve any reload that legitimately completed before a cancellation.",
      "requested_evidence": "Intervene after a later shot has been prepared and before it starts. Cover an item swap, effective cancellation, actor incapacity or death, movement, and area or combat-mode transition. Record both item identities, rounds, inventory, command termination, and the next ordinary action.",
      "title": "Later shots have a gap between preparation and execution",
      "trigger": "Equipment, actor state, or the command changes after the previous attack resolves and before the next animation starts."
    },
    {
      "acceptance_ids": [
        "14",
        "19",
        "20",
        "21",
        "27"
      ],
      "actual": "Reload execution requests reactions and immediately commits the chamber and ammunition transaction. The first request enters the native per-tick set, which also handles ranged firing. Further requests can wait 0.25 to 8 seconds and use the foe\u2019s budget at dispatch. Multiple ready entries for one foe can be dispatched together.",
      "blocking_rationale": "A shot and the first handling action can coalesce. A later reaction can use a refreshed round\u2019s budget, and an incapacitating reaction cannot interrupt a reload that has already committed.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each real firing, holstering, or loading opportunity resolves against the enemy entitled to it and the budget available for that action. Interruption takes effect at the appropriate commitment point.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/Reloading/FirearmHandlingProvocation.cs",
        "line": 77
      },
      "priority": "P1",
      "requested_correction": "Coordinate native firing and handling opportunities with the action being resolved. Preserve the originating budget, action order, actual exceptions, and the consequences of a reaction.",
      "requested_evidence": "Record source-attributed opportunities in a real fire/holster/reload sequence with one and multiple available reactions, a round boundary, an incapacitating reaction, and Lightning Reload. Compare reaction order with chamber and inventory commits.",
      "title": "Deferred opportunities can use the wrong budget or arrive after the reload commits",
      "trigger": "A threatened character fires and legally handles a pistol in the same tick, or a reaction is still pending when the foe\u2019s opportunities refresh."
    },
    {
      "acceptance_ids": [
        "4",
        "5",
        "20"
      ],
      "actual": "ProvokeStowedPistols explicitly gates the reaction on IsEarlyPistol. The ledger acknowledges that an ordinary stow of any other weapon keeps the native nonprovoking behavior.",
      "blocking_rationale": "General Quick Draw permits a threatened character to put away a supported non-firearm without the ordinary sheathing opportunity required by the mission.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "On the supported general draw/stow paths, drawing does not provoke and ordinary sheathing does. The action cost and the opportunity are independent.",
      "id": "R1-F7",
      "location": {
        "file": "src/KingmakerGunslinger/QuickDraw/QuickDrawEquipmentPatches.cs",
        "line": 238
      },
      "priority": "P2",
      "requested_correction": "Apply the required sheathing rule to actual weapon stows on the general equipment paths. Keep shield operations, item retrieval, and inventory-doll refreshes distinct.",
      "requested_evidence": "With a threatening foe, draw and stow a melee weapon and a non-firearm ranged weapon. Record both the native action charge and the reaction, including a set change.",
      "title": "Ordinary sheathing provokes only for early pistols",
      "trigger": "A threatened Quick Draw holder stows a sword or crossbow through a supported set or active-hand change."
    },
    {
      "acceptance_ids": [
        "16",
        "18",
        "19"
      ],
      "actual": "The new attack and damage hook reads the stored Condition. A battered pistol held by someone other than its original owner can have stored Normal and effective Broken. The hooks also add only the numeric penalties, leaving the pistol\u2019s normal critical threat and \u00d74 multiplier in place.",
      "blocking_rationale": "The same gun can count as Broken for misfires and healthy for attack or damage. A genuinely Broken pistol can retain healthy critical damage.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The firing item\u2019s effective Broken condition governs attack, damage, misfire, and the Broken weapon\u2019s natural-20/\u00d72 critical rule. Its partner uses its own condition.",
      "id": "R1-F8",
      "location": {
        "file": "src/KingmakerGunslinger/Firing/FirearmBrokenConditionPatches.cs",
        "line": 19
      },
      "priority": "P1",
      "requested_correction": "Use the existing wielder-aware effective condition and apply the complete Broken weapon rules to the exact early pistol.",
      "requested_evidence": "Compare a healthy gun, a misfire-broken gun, and a borrowed battered gun. Record native attack, damage, threat, confirmation, multiplier, and misfire values per hand, including after repair or return to the original owner.",
      "title": "Broken penalties use the stored condition and omit critical-hit restrictions",
      "trigger": "A character fires another character\u2019s battered pistol, or scores a potential critical hit with a Broken early pistol."
    },
    {
      "acceptance_ids": [
        "8",
        "28"
      ],
      "actual": "The trade option uses AddFacts to grant Extra Grit and leaves Amateur Gunslinger and the selected deed owned. Its description assumes the class grants every first-level deed. Mysterious Stranger, for example, removes Quick Clear. Extra Grit also has a fixed ten-rank ceiling despite its published repeatability for Gunslingers.",
      "blocking_rationale": "A character can trade Amateur for Extra Grit while retaining an archetyp

---

<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r01-review part=2/2 sha256=2284ba5c16f4714ac54b821e023f18f1cbc831b1aacd22e5a806a290809dec1c -->
_Part 2 of 2._

e-excluded deed. The rank ceiling also rejects otherwise legal repeat selections.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Keeping Amateur and exchanging it have distinct ownership results. The exchange removes only the Amateur-sourced benefits and grants the correct Extra Grit rank. Other deed sources remain valid.",
      "id": "R1-F9",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs",
        "line": 298
      },
      "priority": "P1",
      "requested_correction": "Implement a source-aware, reversible exchange and support the legally attainable Extra Grit ranks. Handle a character who already took Extra Grit as an Amateur.",
      "requested_evidence": "Exercise keep and trade on a normal grit class and an archetype that replaces the chosen deed. Record facts and their sources, Extra Grit rank, daily start, cap, and regain before and after the exchange, cancelled preview, save/load, and respec.",
      "title": "The Amateur exchange grants Extra Grit without surrendering the exchanged feat",
      "trigger": "An Amateur with Quick Clear takes Mysterious Stranger and chooses the trade, or a Gunslinger repeatedly selects Extra Grit."
    },
    {
      "acceptance_ids": [
        "3",
        "7",
        "8",
        "28"
      ],
      "actual": "GritFeatsModule publishes into basic and combat selections and appends the exchange to level one without checking the Gunslinger publication setting. The existing FeatureModulePublicationPlan explicitly gates GunslingerFeats, while core registration remains available for save compatibility.",
      "blocking_rationale": "Players who disable the module are still offered new Gunslinger content, including Amateur Gunslinger on ordinary characters.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "New feat offers and progression edits honor the active module policy. Existing saved identities remain resolvable.",
      "id": "R1-F10",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs",
        "line": 361
      },
      "priority": "P2",
      "requested_correction": "Use the repository\u2019s registration and publication distinction for the new Gunslinger feats and progression entry. Preserve Quick Draw\u2019s general weapon applicability.",
      "requested_evidence": "Inspect actual general and bonus choices and the level-one progression with the module enabled and disabled. Load an existing holder under the supported setting transition and verify identity preservation.",
      "title": "New Gunslinger feats bypass the module\u2019s publication setting",
      "trigger": "The Gunslinger module is disabled when the late feat publisher initializes."
    },
    {
      "acceptance_ids": [
        "24",
        "25"
      ],
      "actual": "The target checker tests positive modified Intelligence, Blindness, and two invisibility conditions. The repository documents native mindless creatures with positive Intelligence. The check does not establish that the particular target sees the performer. FeintDifficulty always compares the full Perception modifier, including for an untrained target.",
      "blocking_rationale": "An invalid attempt can consume grit and affect a mindless or unaware target. An untrained target can also receive an inflated defense.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Validate actual visibility and creature eligibility before payment. Apply the ordinary Bluff defense, including the trained Sense Motive alternative under the documented Perception mapping.",
      "id": "R1-F11",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GunTwirlingFeint.cs",
        "line": 76
      },
      "priority": "P1",
      "requested_correction": "Use the target\u2019s actual ability to perceive the performer, distinguish mindlessness from animal Intelligence using established game representations, and apply the mapped skill defense only when eligible.",
      "requested_evidence": "Record eligibility, distance at commitment, defense calculation, roll, and grit for a mindless target, an animal, trained and untrained targets, and a performer hidden from or visible to the target. Include the 30-foot boundary and a performed failure.",
      "title": "Feint eligibility and defense do not implement the native creature and visibility distinctions",
      "trigger": "Gun Twirling is used against a mindless skeleton, an opponent unable to see the performer, or a target with substantial untrained Perception bonuses."
    },
    {
      "acceptance_ids": [
        "7",
        "24",
        "25"
      ],
      "actual": "The target buff uses StackingType.Replace, so a second performer can overwrite the first performer\u2019s unused success. Its duration is a fixed one-round timer. The recorded follow-ups are immediate and the recorded feint sessions resolved none of the three optional Call of the Wild feint features. The probe also writes attackRollsByFeint as a literal zero.",
      "blocking_rationale": "A performer can lose a valid follow-up to someone else\u2019s feint. The ordinary next-turn window and the claimed separately owned improvements lack native proof.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each performer retains their own eligible follow-up through the specified expiry. Only the appropriate attack consumes it, and separately owned improvements have their documented effects.",
      "id": "R1-F12",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs",
        "line": 226
      },
      "priority": "P1",
      "requested_correction": "Track the effect by performer and target, implement or establish the correct next-turn expiry, and verify the optional provider effects using actual ownership. Measure the feint\u2019s shot count from events.",
      "requested_evidence": "Have two performers feint one target before either follows up. Observe both independent consumptions and expiration across real turns. With the compatible provider present, exercise Improved, Greater, and Ranged Feint with and without ownership and record action, affected attacks, grit, and ammunition.",
      "title": "Feint successes overwrite one another and their next-turn behavior is unverified",
      "trigger": "Two actors feint the same target, the performer waits until their next turn to attack, or a provider feint improvement is owned."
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
      "actual": "LevelWith records outstanding selectable choices and then invokes ApplyLevelup directly. The receipt shows KMG_GunTraining_Selection still open at Gunslinger 5 and FighterFeatSelection open on the Amateur route. The combat probe can add the paper toggle directly, seeds both chambers, adds 100 attack bonus, and ignores command cooldown. It recorded three rolls, one cartridge spent, and an Interrupt result.",
      "blocking_rationale": "The probe demonstrates individual selections and firing mechanics, but it cannot establish the mission\u2019s explicit completion condition of a normally built character firing and legally reloading.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "At least one character completes legal level-ups with all mandatory choices and uses normally granted abilities through the ordinary combat entry point.",
      "id": "R1-F13",
      "location": {
        "file": "tools/LoaderCompatHarness/DualPistolLevelUpRouteProbe.cs",
        "line": 179
      },
      "priority": "P1",
      "requested_correction": "Complete and commit a valid build through the normal readiness checks. Use its granted controls to prepare and sustain the combat sequence. Label the existing assisted run as a mechanics fixture.",
      "requested_evidence": "Show the completed choices and acquired facts, the paper-mode and reload grants, an accepted player attack, exact hand-by-hand rolls and reload expenditure, and the resulting command and action budget.",
      "title": "The submitted level-up route bypasses required choices",
      "trigger": "The level-8 and Amateur probe runs are used to claim normal character-build acceptance."
    },
    {
      "acceptance_ids": [
        "1",
        "3",
        "6",
        "14",
        "20",
        "26",
        "28"
      ],
      "actual": "Every production native session identifies UMM 0.31.1. The focused build also uses the repository\u2019s pinned 0.31.1.0 compile reference. There is no integrated runtime observation on UMM 0.33.0.",
      "blocking_rationale": "The mission names UMM 0.33.0 as the target. The changes depend on runtime-sensitive Harmony hooks, native commands, provider initialization, and presentation.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The integrated feature is exercised on Kingmaker 2.1.7b under the target loader using the authorized disposable copy.",
      "id": "R1-F14",
      "location": {
        "file": "docs/evidence/dual-pistols/native-runs.json",
        "line": 3
      },
      "priority": "P1",
      "requested_correction": "Qualify the affected paths on the guarded 0.33.0 profile and retain the 0.31.1 observations under their actual loader and producer.",
      "requested_evidence": "Provide the target loader, candidate package and DLL identities, provider settings, representative turn-based and real-time results, and restoration receipt. A specific guarded prerequisite failure should remain recorded as unverified.",
      "title": "Native qualification used a different loader from the mission target",
      "trigger": "The final checkpoint relies on the 24 development sessions as integrated runtime qualification."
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
      "actual": "The provider test grants a fallback fact in an already initialized provider session. The cold save reload uses the fallback-only profile. Neither carries a saved fallback holder into a fresh provider process or through respec. The equipment probes measure individual changes, including resetting cooldowns between observations, without completing the required stow/reload/redraw cycle on one budget.",
      "blocking_rationale": "A saved holder could lose provider prerequisite recognition, retain stale ownership, or gain a free manual reload cycle despite the isolated checks passing.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The provider transition preserves one effective general feat, live ownership, actual drawing, and prerequisite recognition. Manual cycling preserves the cost of obtaining a free hand.",
      "id": "R1-F15",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 26
      },
      "priority": "P1",
      "requested_correction": "Complete the cold provider transition, preview/removal/respec/reapplication, and the full manual cycle. Exercise the supported provider settings and initialization boundaries on the applicable equipment paths.",
      "requested_evidence": "Record selectable identities, source facts and provider UnitPart, an actual provider prerequisite, turn-based budget and real-time timing. Carry the same budget through dual pistols, one free hand, reload, and redraw. Include representative melee, two-handed, shield/retrieval, and inventory-doll controls.",
      "title": "Quick Draw migration and the manual reload cycle lack end-to-end evidence",
      "trigger": "A fallback owner installs Proper Flanking 2, rebuilds the character, or manually frees a hand and restores the original loadout."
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
      "actual": "The highest evidenced route has BAB +8 and no Improved Two-Weapon Fighting. The BAB +11 test filters supplied slots. The four ordinary reload costs are marked offline, and the removal cases do not exercise the full set of ammunition, auto-use, feat, and live-grit boundaries.",
      "blocking_rationale": "The decisive attack-count and action-economy claims are exactly where the new command filter and reload handling intervene.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Native planning and actual rolls establish three primary and one, two, or three off-hand attacks at BAB +11. Native commands establish Standard/Move/Move/Free reloads and legal continuation in both modes.",
      "id": "R1-F16",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 36
      },
      "priority": "P1",
      "requested_correction": "Complete the required native arithmetic and reload cases with labeled high-level fixtures. Exercise the risk-bearing combinations across turn-based and real-time combat.",
      "requested_evidence": "Record planned and actual hand, per-roll bonus, action budget or timing, and inventory/chamber deltas. Cover TWF/Improved/Greater, Rapid Shot\u2019s one attack and \u22122, haste/speed nonstacking, movement and Manyshot controls, the four reload costs, auto-use off, and removal of each required handling resource.",
      "title": "High-BAB attack arithmetic and all four reload costs lack native verification",
      "trigger": "The character gains higher iteratives, adds an extra-attack source, changes ammunition, or loses part of the sustained-fire route."
    },
    {
      "acceptance_ids": [
        "7",
        "10",
        "16",
        "17",
        "18",
        "19",
        "21",
        "23",
        "29"
      ],
      "actual": "The receipts establish an off-hand enhancement, some misfire isolation, a same-blueprint save/load, and single-pistol, musket, crossbow, and melee controls. They do not establish off-hand Gun Training damage, the touch-AC boundary, loaded paper identity through a preference change and misfire, or Twin Shot from one versus two guns. The inventory flags Call of the Wild\u2019s category-based Dazzling Display check, but the route only selects the feat. Bow and legacy revolver regression observations are also missing.",
      "blocking_rationale": "An attack can use the correct hand yet apply the other gun\u2019s damage, an inherited crossbow category, or the wrong ammunition and deed effects.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Existing class, feat, range, damage, and ammunition rules use the physical firing item. Dazzling Display works with the qualifying pistol. Shared paths preserve existing weapon behavior.",
      "id": "R1-F17",
      "location": {
        "file": "docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md",
        "line": 43
      },
      "priority": "P1",
      "requested_correction": "Complete the per-item integration and regression observations, including actual use of the relevant abilities and matching versus nonmatching firearm choices.",
      "requested_evidence": "Show per-hand attack and damage breakdowns for proficiency, Focus and its dependents, Point-Blank/Precise Shot, Deadly Aim, Gun Training, and effective touch range. Exercise pistol Dazzling Display on the provider stack, loaded-paper misfire and consumption once through a swap, and Twin Shot using one and two pistols. Include an ordinary bow and the legacy revolver\u2019s existing recognition and equipment restriction.",
      "title": "Selected-gun feat, ammunition, deed, and regression claims remain unverified",
      "trigger": "Different pistols, ammunition, training, ranges, or provider feat checks affect successive attacks."
    },
    {
      "acceptance_ids": [
        "26"
      ],
      "actual": "TryPostCommittedDischarge uses the wielder\u2019s root GameObject and receives no firing item or hand. The footage probe labels a change in _committedDischargeAttempts as firingSoundPosts, although that counter increments before emitter resolution or Wwise acceptance. All four submitted WebMs are video-only.",
      "blocking_rationale": "The receipt can report a firing sound even when posting fails, and the submitted footage gives the owner no audio to assess.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The firing pistol drives the discharge audio, with one successful post for the committed shot and audible evidence synchronized to each hand.",
      "id": "R1-F18",
      "location": {
        "file": "src/KingmakerGunslinger/Audio/FirearmSoundRuntime.cs",
        "line": 162
      },
      "priority": "P1",
      "requested_correction": "Carry the firing item or hand to the audio emitter, observe accepted native posts, and supply synchronized game audio with the footage.",
      "requested_evidence": "For each hand, correlate the command, shot, item, emitter, successful playing ID, and audible discharge. Include a refused or skipped shot as a control.",
      "title": "Discharge audio is actor-bound and the footage records attempts as successful posts",
      "trigger": "Either pistol fires, including when its audio emitter or Wwise post is unavailable."
    },
    {
      "acceptance_ids": [
        "26",
        "27",
        "29"
      ],
      "actual": "The clips cover one synthetic rig and a limited weapon pairing. The ledger leaves small and other body rigs open. The receipt generator removes flightFrames and the raw attack/damage streams. Selected renderer and launch observations survive, but the supplied evidence does not trace each hand\u2019s hidden renderer and trail through flight to its corresponding hit, miss, and impact.",
      "blocking_rationale": "The owner cannot judge all required grip and motion cases or verify that hiding the inherited bolt preserved each shot\u2019s mechanical result.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Production gameplay demonstrates the supported early-pistol visuals and rig families, coherent handling transitions, and hand-attributed projectile behavior with a visible native control.",
      "id": "R1-F19",
      "location": {
        "file": "tools/make_dual_pistols_native_receipt.py",
        "line": 6
      },
      "priority": "P1",
      "requested_correction": "Map supported items to their actual visual assets and cover those assets and relevant body variants. Retain a compact, reviewable per-shot record of launch, in-flight visibility, result, impact, and pool restoration.",
      "requested_evidence": "Pair gameplay-camera footage with exact-hand observations for repeated shots, movement, target turns, idle, draw/put-away, equipment and inventory presentation, and a refused shot. Include relevant small/body rigs, named visuals, and the visible crossbow comparison.",
      "title": "The visual and projectile evidence covers only part of the required presentation",
      "trigger": "A supported named pistol or different body rig uses the dual animation, or a hidden projectile must be attributed through impact."
    },
    {
      "acceptance_ids": [
        "2",
        "7",
        "8"
      ],
      "actual": "Gun Twirling uses Dazzling Display\u2019s icon, fallback Quick Draw uses Improved Initiative, and the other new feat concepts use grit/deed donors. The catalog and acceptance ledger expressly call these interim assignments.",
      "blocking_rationale": "Sprint 3 requires finished icons. The repository art guide requires a recognizable identity for a new visible concept, and the current assignments conflate selectable feats.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "New visible concepts have finished, identifiable icons with intentional sharing among equivalent feat, action, and effect consumers.",
      "id": "R1-F20",
      "location": {
        "file": "src/KingmakerGunslinger/GritFeats/GritFeatsModule.cs",
        "line": 184
      },
      "priority": "P2",
      "requested_correction": "Complete the new concepts\u2019 art and consumer assignments under the icon guide. Preserve the provider\u2019s canonical art and existing protected assignments.",
      "requested_evidence": "Provide the catalog mapping, affected export checks, and native feat-selection and action-bar views at normal size for owner visual review.",
      "title": "Player-visible feat icons are still interim donor assignments",
      "trigger": "A player compares the new feats during level-up or finds Gun Twirling among the granted actions."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-dual-pistols-20261206123209-ddec-r01-819294",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds a definition-based dual early-pistol attack path, per-item reload evaluation, a general Quick Draw fallback and Proper Flanking 2 adapter, grit feats and a firearm feint, dual-hand animation, and muzzle effects. Native records demonstrate independent loaded shots, a sustained three-shot fixture, several item-state and interruption cases, and parts of the provider and opportunity behavior.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the gameplay-camera pose, grip, muzzle burst and its lingering floor embers, synchronized audio, and final icon readability once the required presentation evidence is available.",
      "Resolve the documented buckler interpretation if the existing supported rules do not settle it. The guarded fixture shows that the candidate permits the reload."
    ],
    "scope_reviewed": "Final checkpoint for the full six-sprint dual-pistols mission and acceptance cases 1\u201329 on draft PR #267, from master 92f3e0180050f8d7b08a844adff6865056444ff1 to 5f47095250ed9e890339371f98102a2374181958. No owner amendment or prior finding applies.",
    "unresolved_questions": [
      "What existing supported rule establishes that a buckler leaves a hand available for manual firearm loading? The ledger identifies this as a developer interpretation."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
