# Gun Chemist • Implementation mission

**Mr. Bard’s Tabletop Rules Expansion · Pathfinder: Kingmaker 2.1.7b · December 13, 2026**

Implement a selectable Alchemist archetype with working alchemical ordnance, its discoveries, and **exactly two new craft-only consumables, Flare Cartridge and Dragon’s Breath Cartridge**. Deliver a reviewable implementation on the mod’s development branch with tests, icon integration, player documentation and honest evidence of what ran.

**Owner constraint.** Players manufacture both new items. No merchant may offer either one, including Bokken. No loot, rewards, starting supplies, free samples, automatic rest grants or other routes around crafting. Preserve existing supply availability. Both items belong in this mission. The older feasibility note is background and its suggestion to stage Dragon’s Breath for later is superseded.

**Baseline.** [Repository at inspection](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/tree/0784fcd76f609503ec6f47939047362eb8388e83) · master · 0.0.208. Record actual intake and differences before work. Retain subsequent fixes, including packaging and symlink handling. The attachment is an implementation brief and an art source package. It contains no mod binary or gameplay test results.

## 1. How to start

1. Read the checkout’s `AGENTS.md`, `docs/VALIDATION-POLICY.md` and `docs/AGENT-REVIEW-WORKFLOW.md`. Also read `docs/ICON-ART-GUIDE.md`, its reference index and the canonical catalog before touching art. Preserve the current work of other developers and any active runtime transaction. Use the existing controller enrollment if present. Otherwise use the current project workflow, a dedicated `codex/*` worktree based on the current target, and a draft PR for owner review. Keep a durable copy of this contract under `docs/missions/` and record progress by checkpoint.
2. Inspect installed 2.1.7b references, actual runtime state, the native Alchemist progression and the final discovery graph with and without Call of the Wild (CotW). Inventory the published mod item types and their loaded-state routes. Identify direct calls to class-grit checks and separate ordinary firing permission from actual grit benefits. Reconcile concrete discrepancies in the mission record before shipping behavior.
3. Start with the **two-identical-items test** in §4. Build the smallest path through a real level-1 Gun Chemist, a successful infused reload and one ordinary attack. Establish which item owns the infusion and which attack owns its delivery. Add automated regression coverage before broadening the menus. If a guarded live check is unavailable, proceed with independent work and label persistence unproven.
4. Add recipes and durable ammunition identities, the two distinct resolutions, Savant, discovery conversions, class choices and compatibility. Integrate the art as each consumer exists. Verify the whole player journey. A prototype or a Flare-only implementation is incomplete.

### Authority and assumptions

The owner has chosen both items and the acquisition restriction. The [archetype rules](https://www.d20pfsrd.com/classes/base-classes/alchemist/archetypes/paizo-alchemist-archetypes/gun-chemist-alchemist-archetype/) and [Archives of Nethys](https://aonprd.com/ArchetypeDisplay.aspx?FixedName=Alchemist%20Gun%20Chemist) establish the class features. The target game and existing mod govern action delivery, user interface and persistence. This mission specifies **proposed Kingmaker defaults** for seams the sources leave open. Keep each testable and disclose them together in the PR. They are design proposals for this implementation, without implied owner approval. Record any genuinely unresolved rule, isolate its effects and keep independent work moving. Do not invent additional balance changes.

## 2. Manufacturing and supply

Interpret “player” as a conscious, able, player-controlled party character with the existing Gunsmithing feature. That includes a qualifying companion or existing Gunslinger. Granting the recipes through Gunsmithing lets ordinary Gunslingers use them at their base values. Cartridge Savant remains exclusive to Gun Chemists.

| Native action | Output in shared inventory | Reference value each | Batch debit |
|---|---|---:|---:|
| Craft Flare Cartridges | 20 × Flare Cartridge | 10 gp | 20 gp |
| Craft Dragon’s Breath Cartridges | 20 × Dragon’s Breath Cartridge | 40 gp | 80 gp |

These are proposed costs using the [PF1 reference values](https://pathfinder.d20srd.org/ultimateEquipment/armsAndArmor/weapons.html) and `AmmunitionCraftingCostPolicy.ForBatch`, which rounds 10% of the batch value up. Reference values support calculation only. Both items stack, have zero weight, and have no resale proceeds. No price should make them purchasable.

- **Manual, free, instantaneous, outside combat.** Require the shared reusable Gunsmith’s Kit. No extra timer, bought ingredient, spell slot, grit or ordnance cost. Use the current `GunsmithingCraftingBlueprints` implementation. The older one-minute description in `docs/GUNSMITHING-AMMUNITION-ADAPTATION.md` needs reconciliation with code.
- **One batch per crafter per rest across all four choices.** Basic, Paper, Flare and Dragon’s Breath share `KMG.Gunsmithing.CraftedThisRest`. A second party crafter has a separate allowance. Rest resets the allowance and never creates stock. Preserve the marker through save/load and prevent replenishment from re-equipping, changing areas, regranting features or respec exploits.
- **Atomic delivery.** Validate player control and party membership on execution, including attempted calls outside the UI. Reuse `FirearmCraftingTransactionService.Complete`. Recheck entitlement, resources, kit and combat state before committing. Debit once, add exactly one batch, apply the existing marker once. Compensate only this transaction’s changes if debit, stack addition or marker application fails. A denied or cancelled craft leaves all balances, stacks and eligibility intact. Protect against repeat clicks. No NPC or AI invocation.
- **No store route.** Exclude both exact identities from every merchant, restock, shared table, capital shop, Beneath the Stolen Lands (BTSL) vendor, starting loadout, encounter and item-generation pool. Keep them out of auto-sell and merchant buyback, including after travel or a save. Use narrow item rules so existing supplies, kit availability and normal trades remain untouched. Prove no merchant row is created by a player selling a stack. Do not expand Craft Magic Items (CMI) registration for these two recipes. Keep the existing CMI paths working.
- **Validate the right thing.** `Blueprints/ProjectAssetIcons.cs` uses a retail mapping that requires capital and BTSL presence. Keep both new items out of that mapping. Require exact item, recipe output, selector, loaded identity and cached sprite matches separately. Extend `ValidateDistinctSupplyIcons`. Use the existing row-count pattern of `CountPublishedRows` to require zero actual stock rows for both in all applicable published tables. Check Bokken and other stores even if they never reference the mod’s tables.
- **Update hard-coded counts.** `GunsmithingBlueprints.Validate` currently expects three granted facts, including maintenance. Preserve these exact facts and append the two recipe actions. The crafting blueprint set separately counts two actions and one marker. Update each contract, bootstrap totals, registry, localized UI, save hydration and tests. Existing Gunsmithing holders should gain both recipes once when the module is enabled without receiving free items or resetting their marker.

## 3. Level-up contract

Use Kingmaker’s native Alchemist archetype route and the mod’s Gunslinger module. Follow the registration pattern of `UrbanBarbarianBlueprints` and the existing publication plan. Keep stable blueprint symbols, GUIDs, save keys and published options intact. With the module off, hide new creation and selection routes while resolving existing save identities according to the repository’s policy. Avoid a new mandatory dependency.

| Level | What changes |
|---|---|
| 1 | Retain simple weapons and light armor. Add firearm proficiency, Gunsmithing, a battered starter, the special Gunsmith action and Alchemical Ordnance. Replace Throw Anything, any actual Brew Potion grant and every native Bomb rank, including later odd levels. Preserve extracts, mutagen and unrelated class progression. |
| 2, 5, 8, 11, 14, 17, 20 | Cartridge Savant increases from +1 through +7. Replace Poison Resistance at 2, 5 and 8. Proposed default removes the level-10 Poison Immunity continuation as part of that line. Verify the final progression and document the result. |
| 2 onward | Keep the normal discovery schedule, prerequisites, selections, Grand Discovery and unaffected capstone choices. Offer the new discoveries in §6. |
| 6 | Repeat Fire replaces Swift Poisoning where it exists. Grant the existing Rapid Reload firearm-type choice. A character already holding Rapid Reload can choose an otherwise legal combat feat instead. Keep prerequisite checks, parameter identity, the regular level-6 discovery and all ordinary feat slots. Prevent duplicate grants or an empty selector. |

Use exact native identities for replacements. Some Kingmaker variants have no Brew Potion or Swift Poisoning entry. Never delete a neighboring feature simply because it appears at the same level. Inspect actual CotW additions before adapting those features.

**Who can fire.** Extend the common firing check to accept actual class grit or the permanent Gun Chemist class grant, independent of points left. Keep current NPC behavior. A proficiency-only Fighter retains existing equip and manual reload behavior but cannot shoot. Check UI previews, direct orders, AI, auto-use, both hands, special actions, reactions, warning text, cache invalidation and the final discharge guard. Preserve other eligible attacks in a mixed order. Give no synthetic grit, Gunslinger levels, deeds, Gunslinger bonus feats or grit-based feat eligibility. Respec must immediately remove authority if neither qualifying class feature remains.

**Starter.** Use the base Gunslinger’s default owner-bound battered pistol, 20 sets of ordinary basic ammunition and one reusable kit. Preserve existing ownership and restoration eligibility. No new starter picker is needed. Share one durable entitlement per character across Gunslinger, Gun Chemist, multiclass order, retraining, load and migration. Verify a legacy recipient with an absent, sold or transferred starter. An ordinary grant must never contain either new cartridge, even preloaded.

**Gunsmith — Clear Misfire.** Offer a standard-action class ability costing one ordnance use for one exact wielded item whose Broken state came from a misfire. Resolve the chosen hand again on execution. Reject an unrelated item, a normal item, a Wrecked item and an ownership penalty masquerading as Broken. Preserve an existing loaded identity and any unexpired infusion. Roll back the point on failed mutation. Keep Quick Clear, ordinary maintenance and their existing costs independent.

## 4. Ordnance from selection to impact

**First proof.** Take two indistinguishable instances of the same pistol blueprint. Load one normally and infuse only the other. Swap hands and sets, move through inventory, save, exit the process and load in a fresh process. Fire the ordinary one first. Only the infused one gets the bonus, exactly once. Repeat with the reverse order, a transferred item, a partially elapsed duration and an expired infusion. Record actual instance identity, creator, times, state, counts, attack identity, damage and combat log. A unit buff, the current slot, a blueprint GUID, or an in-memory dictionary alone cannot own this state.

### Four independent pieces of state

| State | Lifetime and evidence |
|---|---|
| Character’s intent | **Infuse Next Reload** is a reversible, initially off, one-use intent. Select the applicable discovery before committing. A separate **Infuse Full Attack** intent is available only after Fast Ordnance and expires with one declared sequence, including on interruption. Make the two modes exclusive. No persistent implicit spending by AI. |
| Loaded item | Store the underlying ammunition identity separately from a temporary record on the exact item. Capture creator identity, level, Intelligence modifier, DC, dice, applicable choices including subchoices, application time, minimum lifetime and expiry. Inspect the owner enchantment precedent in `BatteredFirearmOriginRuntime`. Prove it survives token rewrites and save serialization or choose a demonstrably durable alternative. |
| Character’s round | One live infused discharge per wielder per round across both hands and all routes by default. Check before spending an action or executing a forbidden discharge. Track it independently of when infusion was paid for. Preserve the limit over save/load. Ordinary attacks remain legal. |
| Resolved attack | At the actual discharge, attach a single immutable snapshot to that attack or cone. Clear the loaded record once. A later reload, changed toggle, swapped item, different owner or earlier projectile landing late must never reinterpret an in-flight effect. Release transient records on completion and cancellation without orphaned bonuses. |

**Reload.** Infusing costs no extra action. Treat the ammunition debit, item-state transition, resource spend and infusion attachment as one transaction. Validate exact item and intent at commit. Preview, cancellation, incompatible selection, failed state writes and interruptions before commit spend nothing. Preserve an explicitly armed next reload on recoverable failures, with clear feedback. A previously loaded ordinary item stays ordinary. No backfilling, implicit conversion or double spending. Cover manual reload, auto-use, free reloads within a full attack, off-hand routes and the distinct multiclass Lightning Reload path.

**Resources.** Daily uses equal Alchemist level plus Intelligence modifier, floored at zero. Recover by the normal daily resource mechanism. Use the engine’s stat-based resource handling and test Intelligence increases and losses without free refills. No ordnance is needed for ordinary shots or uninfused special ammunition. If resource exhaustion ends an opted-in multi-shot sequence, switch off its infusion preference, explain why once and permit remaining legal ordinary shots. Missing ammunition must never silently switch the selected ammunition type.

**Lifetime.** Count the creator’s Intelligence modifier in rounds, with a lower bound of the end of the creator’s following turn. Use the engine’s actual round, game time and turn boundaries. Account for zero or negative modifiers, pause, real-time with pause (RTwP), turn-based mode (TB), mode switch, travel, rest, unequip, transfer and save/load. Do not restart duration on any of them. Expiry drops only the alchemical layer with no refund. Honor a committed shot while its projectile travels. For invalid or lost metadata, preserve the valid base load, log once and prevent duplication. Invalidate stale effects when the creator is respecced out of the class. Distinguish that event from a temporarily absent party member.

**Discharge.** A miss or misfire consumes the paid infusion, the loaded round and the round allowance. It grants no ordinary hit benefits. If another live load would exceed the allowance, withhold that discharge without silently stripping the bonus. Keep the item loaded until legal or expired. Keep other eligible attacks available. Suppress AI retry loops. Dead Shot aggregates several rolls into a single discharge. Scatter and the new save-based cone each own exactly one discharge. Do not patch only the standard hit callback.

**Damage.** Use `floor((Alchemist level + 1) / 2)d6 + Intelligence modifier` as the extra fire packet, with normal defenses. Save DC is `10 + floor(Alchemist level / 2) + Intelligence modifier`. Keep the extra packet outside critical and Vital Strike multiplication. No default splash. Both the base and ordnance portions of a live infused attack deal full damage against swarms of any size under the swarm-specific rule. Preserve elemental resistance, immunity and unrelated protections. Avoid granting a global swarm exception to uninfused attacks.

**Scatter.** Preserve the existing cone geometry, targeting, base roll and misfire resolution. One successful discharge delivers minimum ordnance damage to each distinct creature in the area once. Use the splash branch of discoveries. The published wording covers creatures in the area, so the proposed default does not require each individual base roll to hit for this additional area effect. Log and test mixed base hits and misses separately. No second ring of adjacent splashes, overlapping repeated damage, or direct-only rider on each creature. On a total misfire use only the applicable misfire result.

**Transfer.** Keep creator values for the infusion and use the actual wielder for firing eligibility, Savant and the per-round limit. An otherwise eligible wielder without Gun Chemist incurs +4 to the normal misfire threshold on live ordnance. If that misfire triggers the mod’s explosion, add one ordnance-sized fire contribution to the existing explosion calculation, once per affected creature. No bonus on a routine miss or a non-explosive misfire. A second Gun Chemist avoids the non-chemist penalty. A transfer never grants firing permission.

## 5. The two cartridges

One character-level choice controls **future** reloads. Paper, Flare and Dragon’s Breath are mutually exclusive. All off means the existing loose supply. Use actual activatable state as the authority, following `PaperCartridgeModeRuntime`. Avoid a permanent marker overriding a toggle. Retain old Paper mode saves. The UI must show the selected supply, available quantity, actual loaded type per item, infusion state, remaining time and relevant restrictions. Switching supplies after a load cannot transmute the contents.

Use distinct stack and loaded IDs. Extend the profiles, inventory component and snapshot, debit and rollback paths, compatibility tests, normal and Broken loaded tokens, state validation and decoding. One successful reload consumes one compatible cartridge, with the existing one-step alchemical reload benefit. No additional loose or Paper debit. Preserve normal free-hand rules, type-specific Rapid Reload and existing action floors. Keep hidden legacy Rifle and Revolver support unchanged. Do not publish new firearm types.

### Flare Cartridge

- Follow the [Flare entry](https://www.d20pfsrd.com/equipment/weapons/weapon-descriptions/ammunition/alchemical-cartridges/flare-cartridge/). Allow single-target mode on the supported early pistol, musket or blunderbuss. Reject cone use before commitment. The cartridge’s threshold adjustment is +2, or +1 on a blunderbuss. It replaces the Paper modifier.
- On hit, halve the normal attack damage once. The direct target is blinded for one round, reduced to dazzled for one round by a Fortitude save. Other creatures in a 20-foot burst around the impact are dazzled for one round on a failed Fortitude save. Roll once per distinct creature. Base DC 15 for both. Respect existing immunities and do not double-process the primary target. No burst on a miss.
- Proposed interpretation for combined loads keeps the separate ordnance packet unhalved. Flare changes the base hit, so it never earns Savant’s replacement-damage bonus. No signal-flare subsystem.

### Dragon’s Breath Cartridge

- Follow the [Dragon’s Breath entry](https://www.d20pfsrd.com/equipment/weapons/weapon-descriptions/ammunition/alchemical-cartridges/dragon-s-breath-cartridge/). Only a supported scatter-capable item qualifies, currently the early blunderbuss family. Expose a clearly named **Dragon’s Breath** cone using the existing scatter targeting and action cost. Keep the cartridge selector separate. Block single-target, Dead Shot, ordinary scatter and any automatic route that could bypass the special resolution. Show an explicit reason on an incompatible order. Preserve the valid load.
- Commit once. Roll **one shared pair of d6** for the cone. Inspect the two unmodified faces before modifiers or saves. Either face showing 1 means one misfire, including double ones. Use the existing condition and explosion pipeline once and suppress the successful cone on that outcome. Otherwise apply nonmagical fire in place of the normal weapon hit. Resolve one Reflex save per creature, base DC 15 for half. No attack roll, confirmation, critical, precision rider, ordinary weapon packet or per-target reroll of the two dice.
- For an infused cone, the proposed default adds the minimum ordnance amount and eligible splash riders once per creature after successful discharge. Its own DC and save logic stay separate. The cartridge save halves only the cartridge packet. Resolve resistance using the normal engine damage grouping and show the components in the log.
- The special raw-die test has no numeric threshold. Proposed default keeps that test unchanged by Chemical Stability or a transferred non-chemist’s +4, while retaining the latter’s explosion consequence where applicable. Do not invent extra d20 rolls or probabilities. Document this interaction. A cancelled targeting preview consumes nothing. For a legally committed empty cone, resolve the shared roll and expend the load once with zero targets.

### Cartridge Savant

Both Savant benefits require the shooter to be a Gun Chemist of Alchemist level 2 or higher. Apply to the **shooter’s cartridge** even with no ordnance remaining. The DC bonus is zero before level 2, then `1 + floor((level - 2) / 3)`, up to +7. Cap final DC at 22. The replacement-damage option adds a positive Intelligence modifier once to the Dragon’s Breath roll before individual saves. No extra die and no bonus to a Flare hit, Paper, loose supply, ordinary weapon damage or ordnance DC. A live infusion with its own Intelligence term remains independent.

| Alchemist level | 1 | 2 | 5 | 8 | 11 | 14 | 17 | 20 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Savant bonus | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
| Cartridge DC | 15 | 16 | 17 | 18 | 19 | 20 | 21 | 22 |

**Discriminating check.** Level 8 with Intelligence 14 gives cartridge DC 18 and ordnance DC 16. With raw Dragon’s Breath dice 3 and 5, Savant produces 10 before a save or 5 after success. Infused minimum ordnance adds 6 separately, giving 16 or 11 before defenses. A 1 and 5 must misfire despite the bonus. Repeat at Intelligence 20. Cartridge DC stays 18, ordnance DC becomes 19, and 13 plus 9 or 6 plus 9 gives 22 or 15 before defenses.

## 6. Discoveries and compatibility

Select from the ordinary discovery schedule. Keep unaffected discoveries. Scope changes to this archetype and its own progression. A Gun Chemist can **learn** several starred choices but may **apply** at most one starred modifier to a given infusion. Determine star status from the individual source rules, separately from prerequisite and delivery rules. Permit compatible nonstarred choices. Changing an option after a reload only affects the next infusion. Offer an explicit unmodified state, preview the active combination, and explain exclusions before commitment.

| Unique discovery | Contract |
|---|---|
| Chemical Stability | Passive while a Gun Chemist with this discovery fires live ordnance. Remove the alchemical cartridge’s threshold increase and subtract one more, to a minimum of zero. Preserve the favored-class floor for its own reduction without raising an existing zero. Use the same result for UI and execution. Expired and ordinary shots remain unchanged. See §5 for the special raw-die case. |
| Exploding Bullet* | Level 4+. On a direct hit splash adjacent **other** creatures once for the minimum extra damage, Reflex half at the ordnance DC. Use native adjacency around impact and test large footprints. No additional direct hit, repeated splash, or chaining off splash recipients. Conflicts with Force and other starred choices. |
| Fast Ordnance | Level 8+. Allows repeated live discharges within a genuine full attack only. Each infused reload still costs one use. Use the native full-attack sequence, including a preloaded first item, and scope the repeat permission to that sequence. Close it on interruption, denial, end, target loss, mode change or cancellation. It grants no extra attacks, reload discounts, free hands, second standard action or out-of-sequence reaction. |

**Controls.** Infuse Full Attack may arm the initial eligible reload plus eligible reloads required by that one full attack. Accept an already infused first shot without charging again. An ordinary preloaded first round stays ordinary. Never pay for a speculative trailing reload. A prior unrelated infused shot in the same round cannot be used to start another chain. An interrupted chain leaves committed loads on their items and ends further automatic spending. Do not consume ordnance just because auto-use is enabled.

### Audit the discovery graph

The table is the baseline conversion checklist. Verify each installed prerequisite, rank, descriptor, immunity, save, duration, suboption and progression against the real blueprint and its tabletop effect. Apply only the alchemical part of replacements. A successful ordinary base hit survives a discovery that exchanges the bonus damage for a rider. Where there is no splash, a splash-only rider has no target. For scatter use the splash branch only. Preserve all source restrictions when technically applicable.

| Existing choice | Gun Chemist treatment and minimum evidence |
|---|---|
| Acid Bomb | Acid damage and the delayed die on the direct target only. Test ongoing damage and source attribution. |
| Force Bombs | d4 force dice. Direct-only prone check with Reflex. Test starred exclusion with Exploding Bullet. |
| Holy Bombs | Preserve the alignment-dependent effect and direct evil-target save. Do not alter the base attack against other alignments. |
| Dispelling Bombs | Exchange the alchemical damage for a targeted dispel. Prevent an extra damage packet or an area-wide direct dispel. |
| Blinding Bombs | Separate direct blindness and splash dazzle. Keep Flare saves and source attribution independent. |
| Tanglefoot Bombs | Distinguish direct immobilization from splash entanglement. Test duration and immunities. |
| Choking Bomb | Replace the alchemical damage with the appropriate nausea effect and respect repeat saves. |
| Cursed Bomb | Persist the selected curse suboption, then apply it to the correct direct target with the proper Will save. |
| Explosive Bombs | Retain direct burning. Radius changes alone cannot create splash. Explain the starred exclusion with Exploding Bullet. |
| Precise bomb | Protect allies from qualifying alchemical splash only. Preserve the underlying scatter, Flare and Dragon’s Breath area rules. |
| Fast Bombs | Replace the offered choice with Fast Ordnance. No second full-attack engine or native thrown-bomb shortcut. |
| Breath Weapon Bomb | Proposed scope excludes this alternate delivery for this archetype. Hide it across all paths. Dragon’s Breath is an independent inventory item. Leave the native discovery available to ordinary Alchemists. |

Inspect regular, bonus and extra discovery selections, granted facts, prerequisites, action variants and Grand Discovery routes after compatibility patches settle. Ensure each reachable choice works and that no route re-grants a native throw or bomb resource. Review CotW’s Fast Bombs changes, Toxicant and other additions. Preserve compatible non-bomb options. For an unsupported delivery, exclude it narrowly for this archetype, record its exact identity and rationale, and list anything deferred. Avoid broad display-name filtering or mutation of shared native facts. Keep the mod’s Ifrit native-bomb favored-class option unavailable to this archetype unless its effect is actually supported. Discovery equivalence by itself gives no universal bomb eligibility for feats, gear or other systems.

## 7. Art and presentation

Use the original art supplied with this mission. Read the accompanying **Art/INTEGRATION.md** first. The table maps new identity keys to intended consumers. Reconcile against real stable symbols, GUIDs and types. Use current exact native icons on existing discovery identities and matching effects, including the same discovery used as a modifier choice. Continue using existing art for Gunsmithing, Rapid Reload, type selectors, proficiency, standard status conditions, standard reloads and maintenance. Avoid duplicate selectable actions for the same effect. Invisible markers, ownership, counters and resources need no new painting.

| Key | Intended player-visible identity |
|---|---|
| `gun-chemist` | Archetype identity when an icon slot exists. Keep reserved if the native row is text-only. |
| `alchemical-ordnance` | Class feature, Infuse Next Reload and its armed or loaded status. |
| `ordnance-clear` | The new Gunsmith class action. Leave existing Quick Clear and Repair art intact. |
| `cartridge-savant` | All ranks of the passive class feature. |
| `repeat-fire` | Level-6 parent class choice. Child feats retain their icons and parameter labels. |
| `chemical-stability` | Passive discovery. |
| `exploding-bullet` | Discovery, selectable modifier and corresponding status. |
| `fast-ordnance` | Discovery, Infuse Full Attack and corresponding status. |
| `flare-cartridge` | Item, craft output/action and ammunition-mode selector, following Paper Cartridge. |
| `dragons-breath-cartridge` | Item, craft output/action and ammunition-mode selector. |
| `dragons-breath-cone` | The distinct directed Dragon’s Breath action. |

Keep UI frames, stack counts, active indicators and remaining uses out of the painting. Show accurate costs, limitations and reasons for disabled actions. Distinguish selected ammunition from already loaded ammunition and current infusion duration. Localize player-facing names, level-up summaries, descriptions, resource text, inventory tips, refusal reasons and combat log entries. Avoid repeated notification banners. Include a short player guide covering the first craft, the first infusion and what happens after expiry.

## 8. Repository map

Paths below are relative to `src/KingmakerGunslinger/` unless specified. These are inspection leads. Confirm every actual call site, including alternate and late-bound paths.

| Concern | Start here |
|---|---|
| Publication | `Blueprints/UrbanBarbarianBlueprints.cs`, `FeatureModules/FeatureModulePublicationPlan.cs`, `Blueprints/FirearmFeatBlueprints.cs`, `FavoredClass/FavoredClassBlueprints.cs` |
| Access and starter | `Firing/FirearmUseEligibility.cs`, `Firing/AutomaticAttackAvailability.cs`, `Gunsmithing/GunslingerStartingFirearmGrantTransaction.cs`, `Gunsmithing/GunslingerStartingFirearmResolver.cs`, `Deeds/QuickClearRuntime.cs` |
| Crafting | `Blueprints/BasicAmmunitionBlueprints.cs`, `Blueprints/GunsmithingCraftingBlueprints.cs`, `Blueprints/GunsmithingBlueprints.cs`, `Gunsmithing/FirearmCraftingTransactionService.cs`, `Gunsmithing/CraftingRestResetPatch.cs`, `Gunsmithing/BasicAmmunitionSaleValuePatch.cs`, `CraftMagicItemsCompatibility/CraftMagicItemsRegistrationCatalog.cs` |
| Loaded identity | `Ammunition/ReloadAmmunitionProfileCatalog.cs`, `Ammunition/ReloadAmmunitionInventorySnapshot.cs`, `Ammunition/ReloadAmmunitionTransactionService.cs`, `Firearms/FirearmStateTokenCatalog.cs`, `Gunsmithing/BatteredFirearmOriginRuntime.cs` |
| Reload | `Reloading/PaperCartridgeModeRuntime.cs`, `Reloading/FirearmReloadTransactionService.cs`, `Reloading/ReloadTestMusketRuntime.cs`, `Firing/FreeActionFullAttackReloadPatch.cs`, `Deeds/LightningReloadRuntime.cs` |
| Resolution | `Firing/FirearmDischargeRuntime.cs`, `Scatter/ScatterShotRuntime.cs`, `Deeds/DeadShotRuntime.cs`, `Misfires/EffectiveFirearmMisfireValuePolicy.cs`, `Archetypes/UpCloseAndDeadlyDelivery.cs`, `ElementalRaces/ElementalFeatRuleComponents.cs` |
| Visual registration | `Blueprints/ProjectAssetIcons.cs`, `Blueprints/OwnedIconAssignments.cs`, root `assets-source/original-icons/icon-catalog.json`, `tools/icon-art/Export-IconProduction.ps1`, `scripts/IconCatalog.Common.ps1` |

Preserve established domain policies, narrowly scoped runtime adapters and transaction services. Keep tests behavioral. Use real policy objects and existing fixtures with deterministic game rolls or the project’s fault injection facilities. Avoid new libraries or global Harmony patches where an existing scoped path can carry the change. Preserve explicit project compile entries, registry and packaging checks.

## 9. Acceptance and handoff

Use these as named scenarios. Keep a ledger with observed state before and after, test or probe names, binary identity where applicable, mode, mod set, result and outstanding evidence. Report separate outcomes for automated tests, native observations, visual review and owner playtest. Each scenario is a product target. Run focused neighbors during development and schedule expensive checks for an appropriate checkpoint.

| ID | Exercise | Acceptance evidence |
|---|---|---|
| GC01 | Fresh level 1, level-ups to 20, respec, both multiclass orders and an existing Gunslinger | Exact grants, no bomb leakage, one starter, both new recipes exactly once per Gunsmithing holder, no free special supplies, no false grit. Exhaust ordnance and show ordinary shots still work. Include proficiency-only, mixed-hand and no-grit controls. |
| GC02 | Each recipe, two eligible characters, combat, missing kit, invalid actor, insufficient gold, double click, partial stack add and failure after debit | Starting at 100 gp, Flare leaves 80 gp and 20 units. Same character’s next recipe is blocked. Second eligible crafter spends 80 gp for 20 Dragon’s Breath. Rest restores only availability. Save/load preserves exact balances and markers. Faults leave the preexisting stack and money intact. |
| GC03 | Merchant and supply audit with and without CMI | Zero entries for both across initial stock, restocks, sale, buyback, reload, loot, rewards and starter grants. Existing kit, basic and Paper acquisition and resale rules unchanged. Include Bokken, Oleg, capital and BTSL routes where available. |
| GC04 | Two same-blueprint items, infusion, transfer, save/restart and expiry | Prove §4 including per-item loaded type and duration. Test a normal and a Broken token for each new supply. Compare old loose/Paper saves and module-off hydration. Show no cross-item leakage or extra charges. |
| GC05 | Interrupt and retry manual, automatic, off-hand and Lightning reloads | Inventory, item and resource transactions agree after each path. Switching modes after loading preserves identity. Empty selected stacks, incompatible types and occupied hands produce no unauthorized fallback. |
| GC06 | Hit, miss, crit, Vital Strike, misfire, explosion, Gunsmith ability, swarm and fire immunity | Exactly one legal spend and packet. Test a second wielder, correct hand, regular maintenance, failed action rollback, ordinary control and no duplicate damage. Verify the natural zero threshold under Chemical Stability. |
| GC07 | TB and RTwP, both hands, simultaneous projectiles, full attack, reaction, target death, interrupted sequence and Dead Shot | Correct per-round and per-attack ownership. At level 8, Intelligence 18 and no other bonuses, pool 12, ordnance 4d6 + 4, DC 18. Legal +6/+1 full attack with two infused hits yields 8d6 + 8, average 36 before defenses. Without Fast Ordnance only one live infused shot may be fired that round, even if multiple items hold infusions. |
| GC08 | All discovery rows, starred conflicts, ally and enemy placement, multiple scatter targets and large footprints | Direct vs splash distinctions hold. At level 8 and Intelligence 18 Exploding Bullet gives adjacent targets 8, or 4 on Reflex success. Primary target receives no extra splash. No double dip in overlap. |
| GC09 | Flare, both save outcomes, immunity, overlapping targets, edge of burst, blunderbuss and an illegal cone | Base hit halved once, separate infusion, correct Fortitude outcomes, one save per creature, correct threshold and unchanged rejected load. |
| GC10 | Dragon’s Breath in a legal cone, miss-free resolution, failed and successful saves, either raw die 1, both 1, incompatible mode, empty cone | Verify §5 example with different DCs. One common roll, one expenditure, no hit callbacks, zero or one misfire and separate effects. Exercise every Savant breakpoint and the cap. |
| GC11 | Baseline Alchemist, Grenadier, Vivisectionist, Gunslinger archetypes, CotW, CMI and module toggles | Preserve existing offerings for unrelated characters. Gunsmithing holders gain the two intended recipes. Confirm late publication, original ability ownership, old saves and no permanent invalid choices. Record optional combinations unavailable to the lab. |
| GC12 | Asset and UI pass | Compare cache references, native UI, thumbnails, disabled controls and installed PNG hashes. No missing files or unintended replacement. Include the normal project package layout, `blueprints.json` and relevant install checks. |

### Validation discipline

- On each enrolled checkpoint use the current controller’s `kingmaker-gunslinger` project (`kmg`), the guarded push wrapper and `verify --gate focused -- -Filter <actual nonempty behavior filter>` on committed code. Check the executed test count. Follow current validation policy, including the ordinary 15-minute target and 30-minute ceiling except safe cleanup. Avoid automatically launching broad campaigns. Inspect the checkout’s current syntax before running commands.
- Use the existing domain tests and `tools/LoaderCompatHarness/` precedents, especially DualPistol per-item, persistence, projectile, turn-based and respec probes. For native evidence, record exact item, firing unit, round, attack or sequence, loaded type, resource and inventory deltas, die faces, save DC and outcome, targets and damage. Screenshots alone establish presentation only.
- Use only authorized, guarded, leased runtime procedures with a disposable fixture and exact restoration. Read the current runtime and save procedures. Preserve the immutable `KMG_AUTOMATION_BASELINE`, human saves, human installation and other labs. No unguarded launch, forced unlock, bypass, live deployment or alteration of unrelated protected work. If blocked, record the concrete limitation, finish independent checks and provide owner playtest steps. Treat unknown results as unverified.
- Update player docs, obsolete grit-only text, relevant crafting documentation, art catalog, review status and focused validation records. Keep generated packages, machine-local evidence, credentials and proprietary game data out of git. Follow the controller’s division of responsibility for PR posts and `docs/agent-reviews/`. Address findings and retest affected behavior until resolved or a specific unresolved item is documented. Preserve failing evidence.
- **Finish at owner review.** Report branch, draft PR, commits, scope completed, source and artifact identities, commands and outcomes, outstanding native checks, art approval status, material assumptions and exact manual reproduction steps. Distinguish review readiness from release readiness. No version bump, merge, tag, release, deployment or publication to a mod site.

### Quick owner playtest

Start with an eligible Gun Chemist and a kit. Confirm both recipes, craft one batch and see the other become unavailable until rest. Check stock at a shop and return after a refresh. Try the first infused hit and the identical-item restart test. With a level-8 character, compare ordinary and full-attack infusion, then try Flare on a cluster and Dragon’s Breath on a mixed group. Inspect tooltips, saves, stack changes, combat log and any unexpected notifications. Record what happened before reporting a pass.
