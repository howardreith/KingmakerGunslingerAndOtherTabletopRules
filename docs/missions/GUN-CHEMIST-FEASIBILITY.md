# Gun Chemist for Mr. Bard’s Tabletop Rules Expansion

**Feasibility review · December 13, 2026 · [v0.0.208](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/tree/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972)**

**Recommendation — proceed with a playable prototype.** A Gun Chemist should be able to reuse the existing attack animations, inventory, equipment, automatic reloads and class progression. The central engineering question is whether Kingmaker can retain a temporary infusion on one particular item, then deliver it exactly once even when the next shot is already in flight. A faithful release also needs discovery conversions and special cartridge content.

This is a static review of the repository and published rules. The proposed behavior below has not been built or run in Kingmaker. The [tabletop archetype](https://aonprd.com/ArchetypeDisplay.aspx?FixedName=Alchemist%20Gun%20Chemist) and the [d20PFSRD entry](https://www.d20pfsrd.com/classes/base-classes/alchemist/archetypes/paizo-alchemist-archetypes/gun-chemist-alchemist-archetype/) agree on the relevant features.

## What the player would see

A Gun Chemist has the usual extracts, mutagen and discoveries. **Infuse Next Reload** arms one use. The player chooses the discovery before reloading, sees which item is infused and how long the effect lasts, and attacks normally. An already loaded ordinary round stays ordinary. This mirrors the mod’s [paper cartridge toggle][1]. Fast Ordnance could add **Infuse Full Attack** for the eligible reloads in one attack sequence. Both controls should default off so automatic combat cannot drain a day’s supply.

Ordnance starts at 1d6 fire damage plus the Intelligence modifier and gains another die at each odd Alchemist level after first. The save DC is 10 + half the Alchemist level (rounded down) + the Intelligence modifier. Only one infused shot is normally allowed per round. Ordinary shots can continue.

At Alchemist 8 with Intelligence 18 and no other modifiers, the character has **12 uses per day**. One ordinary infused hit adds **4d6 + 4** fire damage. Exploding Bullet splashes **8** on adjacent creatures with a DC 18 Reflex save for half. Fast Ordnance permits both base attacks at +6/+1 to carry ordnance if both can be made. If both hit, that is **8d6 + 8** extra damage for two uses, averaging 36 before resistances. A critical hit still gets just one normal infusion.

The [reload rules][2] make the [pistol][3] the natural starter. With matching Rapid Reload, paper cartridges, a free hand and Reload Firearm on auto-use, the current [full-attack code][4] can reload between attacks. A pure Gun Chemist’s musket or blunderbuss still needs a move action under those same bonuses. Two pistols remain subject to the [existing hand restrictions][5].

## Class and feature changes

| Area | Assessment and proposed implementation |
|---|---|
| Access | **Required design change.** Since [v0.0.206][6], proficiency alone cannot authorize party shots. Let [firing eligibility][7] accept genuine class grit or the Gun Chemist’s permanent class feature, including when ordnance is exhausted. Update the [AI cache][8], warning text and special actions together. Preserve grit prerequisites for every deed and feat. |
| Registration | Follow [Urban Barbarian][9] on the native Alchemist. Publish the choice when the [Gunslinger module][10] supplies its dependencies. No evident need for a new library or mandatory Call of the Wild dependency. |
| Level 1 | Keep simple weapons and light armor, grant [firearm proficiency][11] and [Gunsmithing][12]. Replace Throw Anything and every odd-level Bomb rank. Extend the [starter grant][13] and [item resolver][14], which currently expect a Gunslinger. Recommend one starter entitlement per character across both classes and respecs. |
| Gunsmith action | Reuse [Quick Clear’s exact-item checks][15]. Spend one ordnance use as a standard action to clear an actual misfire-induced Broken condition. Reject Wrecked items and a borrowed starter’s ownership penalty. Preserve ordinary maintenance. |
| Levels 2–10 | Exchange Poison Resistance at 2, 5 and 8 for Cartridge Savant. I would also remove the separate level-10 Poison Immunity entry because [the tabletop Alchemist](https://aonprd.com/ClassDisplay.aspx?ItemName=Alchemist) folds it into Poison Resistance. The [base game progression](https://pathfinderkingmaker.wiki/db/classes/alchemist-0937be) lists neither Brew Potion nor Swift Poisoning. Check the installed progression with and without mods before removing features. |
| Level 6 | Repeat Fire offers the existing [Rapid Reload type selection][16]. A character who already has Rapid Reload can instead choose a [qualified combat feat][17]. Preserve the normal level-6 discovery. |

## How to carry the infusion

1. **On a successful infused reload**, spend one use. The daily pool equals Alchemist level + Intelligence modifier. Treat inventory, item state, infusion and resource as one [transaction][18]. An interrupt or cancelled preview spends nothing. Cover [normal reloads][19] and the separate multiclass [Lightning Reload route][20].
2. **While loaded**, keep the base ammunition intact. Test a second, temporary enchantment on the exact item. The mod already stores [an owner on an enchantment][21], while [the persisted firearm state][22] lacks a stable item ID. Prove that creator, discovery, magnitude and remaining time survive a hand swap, transfer and fresh-process load. The infusion lasts a number of rounds equal to the Intelligence modifier and cannot expire before the end of the next turn. Expiry leaves an ordinary round with no refund.
3. **At discharge**, move the effect to the exact attack before a later reload can replace it. Track the one-per-round limit per character across both hands, separately from when the use was spent. A miss or misfire still consumes the shot. For a second pre-infused item, hold that shot until legal and preserve the infusion while it lasts. Fast Ordnance only relaxes the limit within a full attack. Test reactions, turn-based play and real-time with pause separately.
4. **On impact**, use the timing precedent from [Up Close and Deadly][23] and the [energy damage example][24]. Keep ordnance independent of critical and Vital Strike multiplication. Check that both base and extra damage work against swarms without bypassing unrelated defenses or giving ordinary attacks the same exception.
5. **Account for other routes.** [Ordinary discharge][25] skips [Scatter Shot][26] and multiclass [Dead Shot][27]. Scatter expends one round for the cone, applies minimum bonus damage and uses splash effects. Dead Shot’s multiple rolls represent one discharge. For another eligible wielder who lacks Gun Chemist, apply the printed +4 misfire adjustment and extra damage if that misfire triggers the game’s explosion. Keep the general firing restriction intact.

## Discovery coverage

Preserve the regular discovery schedule and Grand Discovery. Add **Chemical Stability** to the existing [misfire calculation][28] for live ordnance only. Ignore the cartridge penalty and reduce the threshold by one, down to zero. Offer **Exploding Bullet** from level 4 and **Fast Ordnance** from level 8. A normal infused hit has no splash. Exploding Bullet occupies the single [starred modifier](https://aonprd.com/AlchemistDiscoveries.aspx) choice, so a Force Bomb cannot also gain Exploding Bullet.

The [base game's Discovery list](https://pathfinderkingmaker.wiki/db/features/discovery-cd86c4) contains 12 bomb-related choices. These are proposed conversions. Confirm the actual prerequisites, saving throws and effects in the installed game. Never grant the original thrown-bomb action through an alternate selection.

| Existing choice | Recommended treatment for Gun Chemist |
|---|---|
| [Acid Bomb](https://pathfinderkingmaker.wiki/db/features/acid-bomb-1ee30f) | Convert bonus damage to acid. Apply the delayed extra die only to the direct target. |
| [Force Bombs](https://pathfinderkingmaker.wiki/db/features/force-bombs-bfbaa0) | Use d4 force dice. Only a direct hit can cause prone on a failed Reflex save. |
| [Holy Bombs](https://pathfinderkingmaker.wiki/db/features/holy-bombs-1747ee) | Apply alignment-dependent damage and the evil target’s direct-hit save to the alchemical effect. Preserve base weapon damage. |
| [Dispelling Bombs](https://pathfinderkingmaker.wiki/db/features/dispelling-bombs-92085b) | Exchange bonus damage for the targeted dispel. Preserve the underlying weapon hit. |
| [Blinding Bombs](https://pathfinderkingmaker.wiki/db/features/blinding-bombs-c3da68) | Separate direct blindness from the weaker splash dazzle. Scatter uses the latter. |
| [Tanglefoot Bombs](https://pathfinderkingmaker.wiki/db/features/tanglefoot-bombs-b3c99d) | Distinguish direct immobilization from splash entanglement. |
| [Choking Bomb](https://pathfinderkingmaker.wiki/db/features/choking-bomb-b3c6cb) | Replace the bonus damage with nausea, preserving its duration and repeat saves. |
| [Cursed Bomb](https://pathfinderkingmaker.wiki/db/features/cursed-bomb-bf8f80) | Carry the chosen curse through to the direct hit, with its Will save. |
| [Explosive Bombs](https://pathfinderkingmaker.wiki/db/features/explosive-bombs-1d0e81) | Retain direct burning. Its radius increase alone cannot create splash. Explain the incompatibility with Exploding Bullet in the tooltip. |
| [Precise bomb](https://pathfinderkingmaker.wiki/db/features/precise-bomb-5c3963) | Apply Kingmaker’s ally protection to eligible alchemical splash. Keep the underlying scatter attack’s targeting separate. |
| [Fast Bombs](https://pathfinderkingmaker.wiki/db/features/fast-bombs-128c5f) | Replace the selectable option with Fast Ordnance. The existing firearm full attack owns the sequence. |
| [Breath Weapon Bomb](https://pathfinderkingmaker.wiki/db/features/breath-weapon-bomb-c18676) | Defer pending an explicit ruling. This option replaces delivery altogether. A separate cone ability spending ordnance would be a design choice. |

Call of the Wild’s upstream code [changes Fast Bombs](https://github.com/Holic75/KingmakerRebalance/blob/1332fb0db844b7863f484ca978bea2349fe49769/CallOfTheWild/Rebalance.cs#L2326-L2368) and [adds discoveries](https://github.com/Holic75/KingmakerRebalance/blob/1332fb0db844b7863f484ca978bea2349fe49769/CallOfTheWild/Archetypes/Toxicant.cs#L115-L120). Inspect the final list after other mods load. Keep eligible non-bomb discoveries and filter unsupported bomb actions from all selection routes. The mod’s [Ifrit favored-class damage bonus][29] follows native bomb abilities. I would [exclude the archetype][30] from that choice because the printed equivalence covers discoveries only.

## What makes Cartridge Savant a separate work item

The [ammunition catalog][31] contains loose ammunition and paper cartridges. Neither has a saving throw or replaces weapon damage. Cartridge Savant would have no effect today. It should never increase an ordnance discovery’s DC or add Intelligence twice to ordinary infused hits.

For the first playable version of this feature, add the tabletop [Flare cartridge](https://www.d20pfsrd.com/equipment/weapons/weapon-descriptions/ammunition/alchemical-cartridges/flare-cartridge/). It exercises the DC increase on a single-target attack. [Dragon’s Breath](https://www.d20pfsrd.com/equipment/weapons/weapon-descriptions/ammunition/alchemical-cartridges/dragon-s-breath-cartridge/) would exercise both branches, but needs a save-based cone and its own misfire logic. The bonus to the cartridge’s save DC starts at +1 at level 2 and increases every three levels to +7 at 20, with a final DC cap of 22. The other benefit adds the Intelligence modifier to a cartridge’s replacement damage. Both items need acquisition, selection, [inventory accounting][32] and [persistent loaded states][33]. Full cartridge coverage should be budgeted as content development.

## First in-game tests

**The key test is two otherwise identical pistols.** Infuse only one, swap hands, save, restart and reload. Fire the uninfused pistol, then the infused one. Only the second should deliver the effect. Repeat with expiry and with a transfer to a Gunslinger. Verify ammunition counts, remaining uses, the two items’ state and the combat log. If the temporary marker fails to survive, resolve persistence before building the discovery menu.

| Stage | Evidence to collect |
|---|---|
| 1. Level 1 | Single-class character can fire with zero grit features, including after exhausting ordnance. A proficiency-only Fighter still cannot. Confirm one starter grant through creation, multiclassing and respec. Verify interrupted reload, normal hit, miss, critical hit, misfire and expiration. |
| 2. Levels 4–8 | Verify the level-8 example above, a swarm, fire resistance, allies in splash, a scatter cone with multiple targets, and a two-shot full attack before and after Fast Ordnance. Check that a spent first shot leaves later ordinary attacks legal. |
| 3. Release scope | Exercise all published discoveries, cartridge behavior, both combat modes, dual pistols, Gunslinger multiclass actions, existing saves, and base Alchemist, Grenadier and Vivisectionist regression controls with and without Call of the Wild. |

**Scope judgment.** The basic archetype is a manageable extension. The full tabletop version is a substantial feature spanning several systems. The strongest reason to start is that the first prototype can settle the main technical risk before the discovery and ammunition work begins.

[1]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/PaperCartridgeModeBlueprints.cs#L25-L31
[2]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Reloading/ReloadActionEconomy.cs#L30-L59
[3]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firearms/FirearmDefinitions.cs#L9-L46
[4]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firing/FreeActionFullAttackReloadPatch.cs#L118-L158
[5]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/docs/DUAL-PISTOLS.md#L50-L82
[6]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/CHANGELOG.md#L13-L17
[7]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firing/FirearmUseEligibility.cs#L34-L38
[8]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firing/AutomaticAttackAvailability.cs#L69-L92
[9]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/UrbanBarbarianBlueprints.cs#L361-L391
[10]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/FeatureModules/FeatureModulePublicationPlan.cs#L5-L13
[11]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/FirearmProficiencyBlueprints.cs#L38-L68
[12]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/GunsmithingBlueprints.cs#L18-L29
[13]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Gunsmithing/GunslingerStartingFirearmGrantTransaction.cs#L112-L154
[14]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Gunsmithing/GunslingerStartingFirearmResolver.cs#L42-L62
[15]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Deeds/QuickClearRuntime.cs#L28-L46
[16]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/FirearmFeatBlueprints.cs#L136-L140
[17]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/GunslingerClassBlueprints.cs#L206-L209
[18]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Reloading/FirearmReloadTransactionService.cs#L117-L166
[19]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Reloading/ReloadTestMusketRuntime.cs#L304-L349
[20]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Deeds/LightningReloadRuntime.cs#L118-L151
[21]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Gunsmithing/BatteredFirearmOriginRuntime.cs#L14-L54
[22]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firearms/FirearmRuntimeState.cs#L7-L12
[23]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Archetypes/UpCloseAndDeadlyDelivery.cs#L18-L29
[24]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/ElementalRaces/ElementalFeatRuleComponents.cs#L34-L73
[25]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firing/FirearmDischargeRuntime.cs#L37-L46
[26]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Scatter/ScatterShotRuntime.cs#L122-L176
[27]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Deeds/DeadShotRuntime.cs#L145-L159
[28]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Misfires/EffectiveFirearmMisfireValuePolicy.cs#L31-L49
[29]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/FavoredClass/FavoredClassBlueprints.cs#L692-L705
[30]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/FavoredClass/FavoredClassBlueprints.cs#L553-L562
[31]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Ammunition/ReloadAmmunitionProfileCatalog.cs#L12-L40
[32]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Ammunition/ReloadAmmunitionInventorySnapshot.cs#L8-L32
[33]: https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Firearms/FirearmStateTokenCatalog.cs#L116-L137
