# Gun Chemist: mission record

**[Charge on reload](evidence/gun-chemist/RELOADS.md) · 17 December, after 0.0.212.**
Infuse Reloads pays on the first successful reload of the round across both pistols.
With Fast Ordnance, Infuse Full Attack pays for every successful manual or selected automatic reload.
An existing paid round keeps its effect and deadline. Preparing a bullet grants no extra firing permission.
[The follow-up comparison](evidence/gun-chemist/PR296-VERIFICATION.md) covers single attacks with an
ordinary offhand, automatic orders and the current preference tooltips. A paid load can wait for
a legal shot. Only an accepted real-time order can retain its target across that wait. An autonomous
actor chooses a fresh action when it can fire again.

**[Third playtest verification](evidence/gun-chemist/PLAYTEST-3.md) · 17 December.** The owner superseded F18.
A legal replacement remains part of the running full attack. Individual reloads and shots still require the exact current target,
item and hand. The 0.0.212 limit on standalone Full purchases is historical. The clarification above supersedes it.
A withheld paid shot keeps its expiry and no longer sends a round-limit banner.

**[Second playtest](evidence/gun-chemist/PR290.md) · 16 December.** The selected Reload Firearm action now follows the current infusion
mode and discovery choices at each successful reload, including automatic preparation between encounters.
A completed load keeps its own effects. The former uninfused background control now requires one purchase
for a selected, armed automatic reload. Unrelated background activity cannot purchase an infusion.
The custom target-hover panel is retired. Native targeting and the Reload Firearm ability tooltip remain.
Gunsmithing grants one Craft Ammunition menu with the four existing recipes as pinnable variants.
The wallet is granted separately so adding it does not replace the four recipe facts that earlier action bars reference.
See the [original playtest record](evidence/gun-chemist/PLAYTEST-2.md) for the release reproduction and C1.
The [C3 final-hit and next-order comparison](evidence/gun-chemist/PR290-ORDERS.md) covers all twelve retained sequences and the real-time crossbow and pistol controls.
Previous qualification records below describe their original builds.

Stable release follow-up · [c28 corrections and test limits](evidence/gun-chemist/PR288-CLOSEOUT.md) · [Gun Chemist development results](evidence/gun-chemist/PR288-FINAL.md) · [41-row worksheet](evidence/gun-chemist/PR288-WORKSHEET.md). The accepted successor, real party rest, migrated slots and both five-provider class screens have native observations. Cursor and device evidence is tracked separately. [Earlier c22 and c23 results](evidence/gun-chemist/PR288-C22.md) retain the original timings and failures.

If the captured enemy dies after acceptance but before the automatic opener acts, the pending command stops before it charges Move. Manual reloads still pay their quoted price.

A reload can schedule a continuation only when the exact delivery commits and the command succeeds. A superseded command cannot interrupt its successor. If the original target is lost while a reaction is outstanding, the old demand loses authority and the replacement must wait for settlement.

A new player order after a misfire can resume its own automatic reload once. A scheduled off-hand attack carries the native two-weapon penalty even when the primary cannot fire. A valid replacement can receive the remaining paid or ordinary shots of the same full attack. A possible future grit recovery does not add guaranteed shots to the preview.

**15 December playtest follow-up.** The [player guide](GUN-CHEMIST-PLAYER-GUIDE.md) describes the revised
preferences, counter, attack availability and crafting actions. The [alpha notes](evidence/gun-chemist/FOLLOW-UP.md)
and [acceptance ledger](evidence/gun-chemist/ACCEPTANCE.md) retain their original source and evidence identities.
See [the playtest checkpoint](evidence/gun-chemist/PLAYTEST.md) for the new checks and limitations.
The adaptation proposals below still need Howie's decision. Both special cartridges remain player-manufactured only.

- Shared registration is reversible through publication. With the module disabled, saved identities remain resolvable
  while the archetype and its discoveries are withheld from new choices. Shared Gunsmithing stays available.
- The second infusion record format stores the fractional game tick within the starting second in the former
  redundant minimum slot. Both deadlines use that fraction. First-format records keep their original integer deadline.
  A shot already committed carries its delivery even if the deadline passes in flight.
- Firing authority is checked before Scatter Shot can spend anything. Dead Shot keeps the live item and allowance
  until the probes finish. A committed delivery spends its shot even on a miss.
- Each new attack step checks the current target. A lost target invalidates its pending step. A fresh valid step
  on the same full attack retains Fast Ordnance. A separate command must qualify independently.
  The ordinary reload remains available when an unrelated prior discharge prevents a fresh infusion.
- For dual weapons the brain checks feasibility on each availability request. The same equipped items can become
  usable when the marker expires or an ordinary load becomes available.

Contract: [docs/missions/GUN-CHEMIST-MISSION.md](missions/GUN-CHEMIST-MISSION.md) (verbatim owner mission of
2026-12-13; [feasibility note](missions/GUN-CHEMIST-FEASIBILITY.md) kept for traceability). Workflow: in-thread
development, one draft PR per effort, owner and Pro review. The agent-review controller is not used (owner
instruction, 2026-12-13). Howie subsequently requested integration and a playtest alpha. Stable release, deployment, adaptation and visual approval stay with the owner.

The [GC01–GC12 acceptance ledger](evidence/gun-chemist/ACCEPTANCE.md) records the integrated runs, exact binaries, known failures and owner playtest route.

**Toxicant / Gun Chemist (2026-12-25).** With Call of the Wild and Favored Class, the one compatible combination is
offered. It is a separate, optional registration after the archetype itself. See
[archetype stacking](GUN-CHEMIST-ARCHETYPE-STACKING.md) and its [evidence](evidence/gun-chemist/TOXICANT-STACKING.md).

## Status by effort

| Effort | Scope | State |
|---|---|---|
| E1 | Intake, ordnance domain layer, level-1 archetype, firing authority, item-owned infusion, infused reload, single-attack delivery, first proof | Draft PR #279; first proof PASS in game (c4) |
| E2 | Flare and Dragon's Breath supplies: items, recipes, shared crafting allowance, store exclusion, ammunition profiles, loaded tokens, cartridge selector | Draft PR #282. Both recipe and merchant controls passed. Integrated c8 preserved the spent crafting allowance through committed respec and cleared it on real rest |
| E3 | Flare and Dragon's Breath resolutions, Cartridge Savant | Draft PR #283; native PASS |
| E4 | Class features and unique discoveries: Gunsmith (Clear Misfire) and the shared starter, Repeat Fire, transfer misfire rules, scatter and Dead Shot ordnance, order-level allowance, Chemical Stability, Exploding Bullet | Draft PR #284; native PASS |
| E5 | The nine discovery conversions (starred modifiers and the unstarred Dispelling Bomb), Precise Bomb, swarms, native bomb-discovery, Breath Weapon Bomb, Extra Bombs and Ifrit exclusions | Draft PR #285. Default, CotW, CMI and combined native graphs passed, including the explicit native Dispelling guard and both Ifrit leaves |
| E6 | Fast Ordnance and Infuse Full Attack | Draft PR #286, including the F15–F18 observations and their qualifications |
| E7 | Art binding and exports, presentation and localization pass, player guide, native acceptance (GC01-GC12) | Draft PR #287. Frozen integrated c8 package, complete domain results, exact per-case native evidence and 21 c7 destination captures in the ledger. Owner visual review pending |

## Intake (2026-12-13)

**Baseline.** `origin/master` at `0784fcd76` (v0.0.208 plus the manifest-size fix #278), exactly the mission's
inspected commit. Worktree `worktrees/gun-chemist`, branch `codex/gun-chemist`. The archive's SHA256SUMS verified.

**Native Alchemist, read offline from the installed 2.1.7b `sharedassets1.assets`.**

| Level | Native entries (exact identities) |
|---|---|
| 1 | AlchemistProficiencies `a1a8971f…`, AlchemistBombsFeature `c59b2f25…`, MutagenFeature `cee8f654…`, ThrowAnything `65c538dc…` |
| 2 | DiscoverySelection `cd86c437…`, PoisonResistance `c9022272…` |
| 3, 7, 9, 11, 13, 15, 17, 19 | AlchemistBombsFeature |
| 4, 6, 12, 16, 18 | DiscoverySelection |
| 5, 8 | AlchemistBombsFeature (5 only), PoisonResistance; DiscoverySelection (8) |
| 10 | DiscoverySelection, PoisonImmunity `202af59b…` |
| 14 | DiscoverySelection, PersistantMutagen `75ba281f…` |
| 20 | GrandDiscoverySelection `2729af32…`, DiscoverySelection (listed twice in the data) |

- There is no Brew Potion, Swift Poisoning, Poison Use or Extra Discovery blueprint. The archetype removes only
  Throw Anything and the ten Bomb ranks; the mission's Brew Potion and Swift Poisoning replacements have no target.
  Repeat Fire (E4) is therefore an addition at level 6, not a replacement.
- Native archetypes: Grenadier `6af888a7…`, Vivisectionist `68cbcd9f…`, Chirurgeon `063440d5…`.
- DiscoverySelection has 26 members. Eleven bomb discoveries carry `PrerequisiteFeature(AlchemistBombsFeature)`, so
  removing every Bomb rank already hides them from a Gun Chemist. **Fast Bombs** `128c5fcc…` and **Precise Bomb**
  `5c396342…` have no Bomb prerequisite. Fast Bombs would grant the native bomb mode, so E1 appends one
  `PrerequisiteNoArchetype(Alchemist, Gun Chemist)`, as the game does for the Vivisectionist. Precise Bomb has no
  effect without bombs and is converted with the discovery graph in E4.

**Call of the Wild 1.14.4c (installed, read from its DLL).** It does not edit the Alchemist progression or the
native discovery list's bomb entries. It adds three Toxicant-only discoveries (Sticky, Celestial and Concentrate
Poison), the Toxicant, Beastmorph and Preservationist archetypes (all keep bombs), a second Fast Bombs mode
(`FastBombs2Ability`, granted to holders of the native feature, so the exclusion above also covers it), and, under
`balance_fixes`, shifts bomb damage dice from d6 to d8. That shift applies to native bomb abilities only; ordnance
damage is d6 by the archetype's rules and is not a bomb ability. Bomb save DC bonuses that use the game's own
component (Ability Focus (Bombs) and bomb gear among them) are read from the infusing character at the infused
reload; see [bomb feat and gear](GUN-CHEMIST-BOMB-GEAR.md).

**Firing permission.** Only `FirearmUseEligibility.MayFire` and the automatic-attack cache used class grit as
firing permission. Grit recovery, Amateur retirement and the grit feats are genuine grit benefits and keep reading
class grit alone.

## E1 design

- **Firing authority** = class grit OR the Gun Chemist's permanent Alchemical Ordnance (`FirearmUsePolicy.HasFiringAuthority`),
  used by firing eligibility, the AI cache and therefore every route that asks them (order construction, auto-use,
  AI reload, discharge backstop). No grit, deeds or grit-feat eligibility is granted.
- **Archetype.** Late registration after the core bootstrap (the DualPistolSelection pattern), so the pinned
  bootstrap is untouched and other mods' library patches have settled. Identities always register; the archetype is
  appended to the native Alchemist only while the Gunslinger module is on.
- **Pool.** Alchemist level + Intelligence modifier, floored at zero, through a native max-amount handler; restored
  by the normal daily mechanism. Because the native grant restores before that handler subscribes, a one-time initial
  restore at the first level-up reapplication fills it (the Grit initial-restore precedent, one hidden marker).
- **Preference.** Infuse Reloads and Infuse Full Attack use the original native identities. A per-character
  opt-in marker distinguishes persistent preferences from ambiguous legacy arms. Both resource components
  display the pool with Never spending. Only the reload transaction and successful Clear Misfire spend.
  A tentative last debit leaves the preference intact until settlement. Rest does not reactivate a cleared mode.
- **Infused reload.** An `IFirearmReloadAttachment` joins the existing reload transaction in both funnels
  (`ReloadTestMusketRuntime.Commit`, which carries manual, automatic and full-attack reloads, and Lightning Reload).
  It is validated before any write and committed after the base load verifies: one use, one layer. Any failure
  rolls back the layer, the use, the item state and the ammunition together.
- **Carrier.** The layer is a hidden temporary `BlueprintWeaponEnchantment` on the exact item. Its native serialized
  `EndTime` is the expiry, which the engine's own item-enchantment controller removes. Its serialized parent context
  holds the creator (caster reference) and the versioned record in integer rank and shared-value slots. The base
  ammunition identity stays in the separate state token. Before any reload loads an empty item, a leftover layer is
  dropped, so an ordinary load can never inherit one.
- **Discharge.** At the attack roll, a live layer on the fired item moves to that exact `RuleAttackWithWeapon` as an
  immutable snapshot, and the wielder's one-round marker is set. Outside a continuing Fast Ordnance sequence,
  the wielder must wait before firing another live shot. Its gun keeps both the round and its infusion. An expired or invalid layer is
  dropped (logged once) and the base round fires ordinarily.
- **Delivery.** In the resolve postfix, after the weapon damage, one fire packet of `Nd6 + Int` (pre-rolled with the
  engine's dice, so resistance applies once). It carries no attack roll, so it is never multiplied by a critical or
  Vital Strike. A miss or misfire spends the infusion with no packet.

## E2 design (supplies)

- **Profiles and identities.** Two new ammunition profiles: `kmg.ammunition.flare-cartridge` (early pistol, musket or
  blunderbuss; misfire threshold +2, +1 on a blunderbuss, replacing the Paper modifier) and
  `kmg.ammunition.dragons-breath-cartridge` (early blunderbuss only; no threshold adjustment, because its misfire is
  its own two-die test in E3). Both carry the one-step cartridge reload benefit. They get distinct inventory
  components, snapshot fields, debit, rollback and delta verification, plus four loaded-state tokens (Normal and Broken
  for each). Existing loose and Paper identities and tokens are unchanged.
- **Tokens and the bootstrap total.** The tokens register with the existing token set, so the item-state codec stays
  complete when it is configured. The pinned bootstrap's registration total therefore gains exactly
  `TokenCount - 6` (= 4). It is recorded as one attributed `authorizedFeatureEdits` hunk on the bootstrap's icon-catalog
  record (mission section 2, "Update hard-coded counts ... bootstrap totals").
- **Items, recipes and selectors** are late-registered with the Gun Chemist.
  - Items: Flare (10 gp reference) and Dragon's Breath (40 gp); stackable, weight 0, no resale value.
  - Recipes: Craft Flare Cartridges (20 gp for 20) and Craft Dragon's Breath Cartridges (80 gp for 20). They are
    appended after Gunsmithing's three existing facts, which stay first and unchanged (five facts now, validated by
    the late registration). Native AddFacts restores missing facts, so existing Gunsmithing holders gain both recipes
    once, with no items and no marker change.
  - Selectors: Use Flare Cartridges goes on firearm proficiency and both scoped proficiencies, next to Use Paper
    Cartridges. Use Dragon's Breath Cartridges goes on the full and two-handed scope only.
  - Exclusion: switching one supply on switches the other two off. If more than one reads on, the reload refuses with
    "Choose one cartridge supply." rather than guessing. A missing cartridge never switches supply.
- **Crafting** reuses `FirearmCraftingTransactionService.Complete` (one debit, one batch, one marker, exact
  compensation) and the shared `KMG.Gunsmithing.CraftedThisRest` marker across all four recipes. Execution
  revalidates a conscious, able, player-controlled party member, so an NPC, the AI, or a call from outside the UI is
  refused.
- **No store route.** Neither item is placed in any vendor table, loot, reward or starting grant. A narrow prefix on
  `VendorLogic.AddForSell` keeps both out of the sell list; since the deal only moves sell-list items into store
  stock, no merchant row or buyback can be created. Their sell price is 0 as a backstop. Every other item and sale is
  untouched. Craft Magic Items registration is not extended. The retail icon mapping in `ProjectAssetIcons` is
  untouched. The distinct-supply-icon rule is extended to both cartridges in the late validation, because the pinned
  check runs before they exist.
- **Reload selection** for every route (manual, automatic, full-attack, Lightning) comes from one resolver. A
  captured automatic attack resumes only under the same selected supply. Lightning Reload treats any cartridge
  (Paper, Flare, Dragon's Breath) as the free reload, as it already did for Paper.
- Crafting documentation (`docs/GUNSMITHING-AMMUNITION-ADAPTATION.md`) is reconciled with the code: free and
  instantaneous, not one minute.

## E3 design (cartridge resolution and Cartridge Savant)

- **Cartridge Savant** is one feature, gained at the archetype's levels 2, 5, 8, 11, 14, 17 and 20 (seven ranks). It
  replaces the exact native Poison Resistance at 2, 5 and 8, and Poison Immunity at 10 (proposed default: the
  immunity continues the resistance line). The cartridge DC is `OrdnanceRules.CartridgeDc`: 15, plus
  `1 + floor((level - 2) / 3)` from level 2, capped at 22. Savant never raises an ordnance DC.
- **Flare.**
  - The attack that discharged a Flare round owns its resolution: the shooter and the shooter's cartridge DC at the
    discharge.
  - In the resolve prefix, a hit's normal attack damage packets are halved once before they are dealt. A separate
    ordnance packet is never halved.
  - In the resolve postfix, the direct target makes one Fortitude save: blinded for 1 round on a failure, dazzled for
    1 round on a success. Every other creature within 20 feet of the impact makes one Fortitude save and is dazzled
    for 1 round on a failure.
  - The native `Blind` and `DazzledBuff` are applied from a plain caster source, so the buffs' own descriptors decide
    immunity.
  - A miss gets no condition and no burst.
  - Scatter Shot and Dead Shot are refused for a Flare load before commitment, and the load stays.
- **Dragon's Breath.**
  - A distinct "Dragon's Breath" ability reuses the Scatter Shot cone presentation, the native targeting and the
    standard-action cost. It is granted next to the Dragon's Breath selector, and is available only while the selected
    blunderbuss holds a Dragon's Breath load.
  - One commit expends the round. One shared pair of d6 is rolled; either raw 1 is one misfire, which goes through the
    existing condition pipeline once and the explosion pipeline at most once. A misfire produces no cone.
  - Otherwise each creature in the cone saves once (Reflex, cartridge DC) for half of the shared packet: both faces,
    plus Savant's positive Intelligence for a Gun Chemist of level 2 or higher. The fire is nonmagical, with no attack
    roll, critical, precision or weapon packet.
  - A live infusion on the item is committed once (round allowance) and adds its minimum damage to each creature as a
    separate packet.
  - An empty cone still expends the round.
  - Ordinary shots (orders, auto-use, AI) from a Dragon's Breath load are withheld like shots a character may not fire,
    with a discharge backstop that consumes nothing. Scatter Shot and Dead Shot are refused.
- **Proposed default:** the die misfire is handed to the shared condition pipeline as one ordinary misfire decision.
  The explosion pipeline correlates by attack roll, so one unfired attack roll naming the exact wielder and item is
  the correlation token. Chemical Stability and a transferred non-chemist's +4 do not change the raw-die test.

## E4 design (class features and unique discoveries)

- **Gunsmith** (level 1) grants **Clear Misfire**: a standard action that spends one ordnance use.
  - It re-resolves the exact item on execution with Quick Clear's rule: the chosen pistol, otherwise the item whose
    actual state is Broken. Only a misfire writes that token, so an ownership overlay is refused, and so are Normal and
    Wrecked items.
  - It repairs Broken to Normal and keeps the loaded round and identity. The infusion is a separate layer and is
    untouched.
  - Any failed write restores both the state and the use. Quick Clear and Repair Firearm are unchanged.
- **Starter.** The level-up and respec transition now grants on the first *qualifying* level, which is the Gunslinger
  level plus a Gun Chemist's Alchemist level. The existing per-character receipt keeps it to one starter across both
  classes, either multiclass order, and retraining. A Gun Chemist without Gunslinger levels gets the base Gunslinger's
  default battered pistol, 20 powder, 20 balls and one kit. The native class starting items stay Gunslinger-only.
- **Repeat Fire** (level 6, an addition: 2.1.7b has no Swift Poisoning) is a selection.
  - It offers the published Rapid Reload firearm-type choices.
  - It also offers a "Repeat Fire: Combat Feat" sub-selection, a copy of the native Fighter combat-feat list taken
    after other mods' late additions. The sub-selection is offered only to a character who already holds a Rapid
    Reload choice.
  - Native rules keep prerequisites, parameters and duplicate prevention. The regular discovery and every ordinary
    feat slot are kept.
- **Transfer.** A live infusion fired by a wielder who is not a Gun Chemist adds +4 to that shot's misfire threshold.
  This applies on ordinary shots, Scatter probes and Dead Shot probes. If that misfire explodes, each creature's
  explosion bundle gains one ordnance-sized fire packet. A second Gun Chemist avoids both.
- **Chemical Stability** (discovery). For a Gun Chemist with it firing live ordnance, the loaded cartridge's increase
  is removed and the threshold drops by 1, to a minimum of 0. The favored-class floor applies only to its own reduction
  and never raises a zero. This is one ordnance term in `EffectiveFirearmMisfireValuePolicy`, so the UI and execution
  read the same value.
- **Exploding Bullet\*** (discovery, level 4) grants an "Exploding Bullet" starred-modifier toggle, which is read when
  the infusion is committed (recorded as the record's modifier code). On a direct hit, each *other* creature within 5
  feet edge to edge of the target takes the minimum ordnance once, Reflex half at the ordnance DC. The edge distance is
  the corpulence-aware Crowd Control measure, so large footprints count. The primary target takes no extra splash and
  nothing chains. Both discoveries are appended once to the native Discovery selection, with Gun Chemist prerequisites.
- **Scatter Shot with a live infusion.** The infusion is committed once with the single discharge, using the round
  allowance. Unless every roll misfires, each distinct creature in the cone takes the minimum ordnance once (the
  splash branch), whether or not its own roll hit.
- **Dead Shot with a live infusion.** The infusion is committed once and delivered by Dead Shot's one delivery attack,
  and only if it hits.
- **One live shot per round, before any action.** The order and AI path (`FirearmUseEligibility.DeniesFiring`),
  Scatter Shot and Dead Shot refuse a second live infused discharge in the same round. The item stays loaded and
  infused, and other attacks stay available. The discharge backstop remains.

## E5 design (discovery conversions, Precise Bomb, swarms, exclusions)

Source data: an offline census of the installed 2.1.7b discovery features and bomb abilities, read-only from
`sharedassets1.assets` (full action trees, buffs, saves, durations, radius and Precise Bomb filter). The census is kept
with the lab evidence.

- **Identity.** Each native bomb discovery family gets one Gun Chemist discovery:
  - Acid, Force, Holy, Dispelling, Blinding, Tanglefoot, Choking, Cursed and Explosive Bomb. Dispelling is **not
    starred** (review F2): it is an independent toggle recorded as a rider flag.
  - It carries the native feature's own localized name and exact icon, its own description of the ordnance
    treatment, and the native level prerequisite (Force, Holy and Blinding 8; Dispelling 6; Cursed 12; the others
    none).
  - It needs Alchemical Ordnance and is hidden from characters that cannot take it (`HideNotAvailibleInUI`, the
    native flag the favored-class leaves already use).
  - It grants one starred toggle (Cursed Bomb grants four, one per curse), named and iconed like the native discovery
    or curse ability. The toggles share one hidden armed marker.
- **Native discoveries.** The native discoveries keep their Bomb prerequisite, which the Gun Chemist never has, so no
  native throw or bomb resource is ever granted. Every native bomb discovery, Breath Weapon Bomb and Extra Bombs also
  carry an explicit `PrerequisiteNoArchetype(Gun Chemist)`, the same exclusion the game applies to Vivisectionists
  for Fast Bombs. A compatibility patch that relaxes their prerequisites therefore still cannot re-grant them.
  Ordinary Alchemists keep every native choice.
- **Starred exclusivity.**
  - Switching one starred toggle on switches every other starred toggle off, Exploding Bullet included.
  - The armed code is captured with the infusion, so changing it later affects only the next infusion.
  - With all starred toggles off, the infusion is plain fire.
  - The record now rejects an unknown modifier code or rider flag as an invalid layer.
- **Delivery (direct hit).** The packet is the infusion's dice of the discovery's die (d4 for Force) plus the
  creator's Intelligence, rolled once and pre-rolled into one packet:
  - acid, force, holy (good-aligned divine: none to good creatures, all to evil ones, half to everyone else) or fire
  - none for Choking, or for any infusion carrying the Dispelling flag, which exchange the damage; the firearm's own
    damage still lands

  The direct rider uses the exact native buff:

  | Discovery | Direct rider |
  |---|---|
  | Acid | Delayed 1d6 acid (AcidBombBuff, 1 round) |
  | Force | Reflex save or prone |
  | Holy | Evil target only: Fortitude save or Staggered for 1 round |
  | Dispelling (flag, unstarred) | Targeted dispel with **one d20** for the hit (review F3): d20 + Alchemist level vs 11 + each eligible effect's caster level, highest caster level first; the first effect beaten **and actually removed** ends it (removal through the native rule's no-roll branch, the Nalfeshnee pattern). It coexists with Force, Holy, Blinding, Tanglefoot, Choking and the curses; Acid, Explosive and Exploding Bullet exclude it in both directions |
  | Blinding | Fortitude save or BlindnessBuff for 1 minute |
  | Tanglefoot | Reflex save or TanglefootBuff + TanglefootBombBuff for 1 minute (native break-free each round) |
  | Choking | Fortitude save or ChokingBombBuff for 1 round per die (native save each round) |
  | Cursed | Will save or the chosen permanent curse buff |
  | Explosive | ExplosiveBombBuff (native Reflex each round to end it, 1d6 fire) |

  Saves and buffs run under a context classified by the native bomb ability (its descriptors, so immunities and
  descriptor save bonuses match the thrown bomb), carrying the ordnance DC and the creator's Alchemist level as caster
  level. The damage packet itself carries no bomb identity, so bomb-only bonuses never apply to ordnance.
- **Splash branch.** Splash covers the Scatter Shot and Dragon's Breath ordnance minimum. Exploding Bullet is itself
  starred, so it always splashes plain fire.
  - Each creature takes the minimum in the discovery's damage kind, with Holy scaling, and no damage for Choking or a
    Dispelling infusion. Dragon's Breath's ordnance portion uses the same splash branch (review F1).
  - It also gets the discovery's splash rider with its native save: Blinding dazzles on a failed Reflex save,
    Tanglefoot entangles (no glue) on a failed Reflex save, and Choking nauseates on a failed Fortitude save.
  - Direct-only riders never reach splash recipients, and radius changes (Explosive) create no splash.
- **Precise Bomb** (native, which no prerequisite keeps from the Gun Chemist) is captured with the infusion as a rider
  flag. Non-enemies of the wielder are left out of the alchemical splash (Exploding Bullet's ring and the scatter or
  Dragon's Breath ordnance minimum). The cone's and the Flare burst's own targeting and cartridge damage are unchanged.
- **Swarms.** The base weapon damage of an attack carrying a live infusion is not reduced by the native
  `SwarmDamageResistance` (diminutive immunity, tiny half against non-bludgeoning). The ordnance packet carries no
  weapon and was never reduced. Uninfused and expired attacks are unchanged.
- **Ifrit favored class.** The mod's "+1 bomb damage" leaves (partial and full) exclude the Gun Chemist, as they
  exclude the Vivisectionist.
- **Start-up safety.**
  - Shared native lists (the Discovery selection, the native prerequisite exclusions) now change only after every
    Gun Chemist identity has validated.
  - The validator names each failed check instead of one generic message.
  - A missing native rider blueprint fails start closed.
- **Fast Ordnance and Infuse Full Attack** move to their own effort (E6). Art, guide and acceptance follow in E7.

## E6 design (Fast Ordnance and Infuse Full Attack)

- **Fast Ordnance** (discovery, Gun Chemist level 8, published in the native Discovery selection, hidden from other
  characters) replaces Fast Bombs, which stays excluded for the archetype (E1). It grants **Infuse Full Attack**.
- **Chain.**
  - The first live discharge of a genuine native full attack (`UnitAttack.IsFullAttack`) opens a chain bound to that
    exact command, but only when the wielder's round allowance was still unused. A prior unrelated infused shot in the
    same round therefore cannot start one.
  - Later live discharges of the same command continue the chain against each legal current target.
  - The chain closes with the command: completion, interruption, denial and cancellation all pass through the native
    `UnitCommand.OnEnded`, which `UnitAttack` does not override. A gap during native target selection authorizes no purchase.
  - It grants no extra attack, reload discount, free hand or second standard action, and each infused reload still
    costs one use.
- **Infuse Reloads** pays once per character on the first eligible reload, including a reload between shots.
  Only a settled purchase starts this window. An older discharge cannot consume it. Switching modes or
  hands does not clear it. Full purchases within the window leave its deadline unchanged.
- **Infuse Full Attack** with Fast Ordnance pays on every successful manual or selected automatic reload,
  including the first load after combat and preparations between orders. No target is needed to prepare.
  Inline reloads still require an exact live step. Unbound work, unrelated AI and cancelled orders cannot pay.
  Discharge retains the separate rule above. A held bullet keeps its original effect and deadline.
- **Availability.** The engine’s ordered hands are assessed against exact items and shared finite stock.
  A contingent later swing is excluded from the guaranteed attack count. A single loaded firearm with only one
  attainable swing can use the native standard attack. The actual command rechecks availability after reactions.
- **Allowance evaluation.** The ordinary discharge evaluation is chain-aware. Scatter Shot, Dead Shot and Dragon's
  Breath keep the one-per-round allowance (they are not full attacks).

## E7 design (art)

- The Gun Chemist review group now contains fourteen paintings.

  | Key | Consumers |
  |---|---|
  | `alchemical-ordnance` | class feature, Infuse Reloads |
  | `ordnance-clear` | Gunsmith, Clear Misfire |
  | `cartridge-savant` | all ranks |
  | `repeat-fire` | the parent choice and its combat-feat option |
  | `chemical-stability` | discovery |
  | `exploding-bullet` | discovery, starred toggle |
  | `fast-ordnance` | discovery, Infuse Full Attack |
  | `flare-cartridge` | item, selector |
  | `dragons-breath-cartridge` | item, selector |
  | `dragons-breath-cone` | the directed action |
  | Craft Basic, Paper, Flare and Dragon’s Breath | four individual tool wallet actions |

- The 21 exact consumers include two regular Gunsmithing bindings and 19 late bindings. The recipe costs,
  one batch per crafter per rest and player-only supply rules are unchanged.
- Converted discoveries keep native icons. Hidden markers and buffs get no painting. The `gun-chemist` portrait is
  archived (the archetype row is text-only).
- Player guide: `docs/GUN-CHEMIST-PLAYER-GUIDE.md` (first craft, first infusion, expiry).
- Provenance, decisions and hashes: `assets-source/original-icons/gun-chemist/README.md`. Family review sheet:
  `reports/icon-overhaul/production-gun-chemist-playtest.png`.
- Owner visual review remains open. The earlier 19-consumer result applies to its historical candidate only.

## Proposed Kingmaker defaults (no owner approval implied)

1. Lifetime lower bound "end of the creator's following turn" = two full rounds (12 s) of game time after the
   infused reload. It never ends early and overshoots by under one round. Game time is the engine's clock, so pause
   stops it and travel and rest advance it.
2. "One live infused discharge per round" = a hidden 6-second marker on the wielder (the mod's existing per-round
   marker convention), surviving save/load.
3. An armed intent with no uses left reloads ordinarily and switches off with one explanation, rather than refusing
   the reload.
4. A negative Intelligence modifier can reduce the direct packet's total to zero; no packet is dealt then.
5. Cartridge costs and values: 20 gp for 20 Flare (10 gp reference) and 80 gp for 20 Dragon's Breath (40 gp
   reference), per the mission's proposed table.
6. E7 replaced the interim cartridge, recipe and selector donor icons with the owner’s paintings. Their bindings and in-game captures are in the acceptance ledger.
7. In the Alchemist discovery selection, a Gun Chemist sees the ordnance versions under the native names and icons.
   The Gun Chemist view filters the exact replaced bomb options. Ordinary Alchemists keep their original selection.
   Unmet prerequisites and favored-class selections can still produce disabled rows.
8. Dispelling Bomb on ordnance is unstarred and ends at most one spell effect with one check (tabletop targeted
   dispel; review F2, F3); it succeeds automatically against the infusion creator's own spells (review F13). The native
   thrown bomb tries every spell buff with a fresh roll each. Its coexistence rule
   (rider discoveries yes; Acid, Explosive and Exploding Bullet no, because their effect is the alchemical damage that
   Dispelling exchanges) is a proposed adaptation.
9. The scatter and Dragon's Breath ordnance minimum stays without a damage save (E4 default). A discovery's splash
   rider keeps its own native save.
10. Choking Bomb on ordnance keeps the observed native prerequisite: no level requirement (installed 2.1.7b census).
11. Infuse Reloads and Infuse Full Attack are persistent, mutually exclusive preferences. Each eligible purchase
    spends one use from the same pool. The owner's December 17 clarification supersedes the 0.0.212
    preparation cap for Full and the ordinary automatic opener exception. Basic shares the first purchase
    across both hands. Neither mode grants an attack or makes a paid action free.
    The last use turns both off. The paid round keeps its own effect and deadline. Rest restores availability
    with both preferences off.

## Validation ledger

| When | Scope | Command | Result |
|---|---|---|---|
| E1 domain | ordnance formulas, codec, lifetime, intent, discharge, two-identical-items (fake carrier), transaction atomicity | `Invoke-KmgGate.ps1 -Filter 'gun-chemist.;paper-cartridge'` | 19/19 PASS, production compiled (24 s) |
| E1 adapters | the above plus reload-transaction neighbours and the firing rule | `-Filter 'gun-chemist.;pistolero-repairs.firearm-use;paper-reload.'` | 26/26 PASS |
| E1 manifest | one complete domain run to find manifest guards (shared dependency); 17 ledger/route guards failed as expected, then were updated | test exe, unfiltered | 3381 run, 17 FAIL before the update |
| E1 guards | gun-chemist, the 17 updated guards' suites, firing, reload | focused filter (486 selected) | 486/486 PASS |
| E1 native c1–c3 | first proof | `gun-chemist-first-proof`, owner-0.33.0 | c1 FAIL (pool 0), c2 FAIL (creator lookup), c3 PASS but rejected on inspection (ordinary shot never fired); each fixed, see [evidence](evidence/gun-chemist/E1-FIRST-PROOF.md) |
| E1 native c4 | first proof: real level-1 Gun Chemist, two same-blueprint pistols, set switches, save, fresh process, ordinary then infused shot | session 20261213T214426Z, pkg `74180821…` | **PASS**: per-item layer survives the fresh process; ordinary shot 0 deliveries; infused shot exactly 1 (`1d6+5` → 8 fire); layer and round consumed |
| E2 native | supplies: crafting economy and refusals, sale refusal, vendor/loot census, cartridge reloads and selectors, fresh-process persistence | session 20261214T001916Z, pkg `8ec32d6d…` | **PASS** after three fixed runs; see [evidence](evidence/gun-chemist/E2-SUPPLIES.md) |
| E2 review F9 native | crafter without Gunsmithing refused with money, inventory and allowance unchanged; supplies regression | session 20261214T024435Z, e2-c5 `822fb4b10`, pkg `c0c94864…` | **PASS**; complete suite 3391/3391 |
| E3 native | level-8 Savant DC 18; Flare halving, blind/dazzle and burst; Flare cone refused; Dragon's Breath shot refused; shared 2d6 3+5 = 10 at DC 18; 1+5 misfire to Broken | session 20261214T002754Z, pkg `c4e667f6…` | **PASS** after one fixed run; see [evidence](evidence/gun-chemist/E3-RESOLUTION.md) |
| E3 review F7/F12 native | real turn-based Dragon's Breath: refusal before the action charge (standard action, load, infusion kept); next turn one infused cone, standard action spent, damage taken = applied; resolution scenario with damage taken = applied for the controlled dummies | sessions 20261214T031315Z (e3-c4, pkg `ab016e9a…`) and 20261214T034422Z (e3-c5, pkg `50f0dc63…`) | **PASS** after observer fixes; complete suite 3396/3396 |
| E3 review F12 native (misfire recovery) | two seeded misfires (committed, counted, action spent, load and infusion consumed, Broken, no damage), then an infused cone on the third turn with damage taken = applied; every fresh reload attached an infusion | session 20261214T145452Z, e3-c6 `85ea1d2d5`, pkg `319aa7e3…` | **PASS**; the earlier 031315Z run covers only the first-attempt success path |
| E4 native | progression entries; Clear Misfire refuse/clear keeping round and layer; Exploding Bullet 16 direct + 8 per adjacent at DC 18; second live shot refused | session 20261214T003528Z, pkg `c4722189…` | **PASS**; see [evidence](evidence/gun-chemist/E4-CLASS-FEATURES.md) |
| E4 complete suite | every registered domain test (the E4 PR first ran a focused gate only) | test exe, unfiltered | 3401/3401 PASS after one fix: the model-D baseline pin on `GunslingerStartingFirearmGrantTransaction.cs` failed because the shared starter edits that file; the pin was refreshed with an attributed note (accepted in review) |
| E5 complete suite | every registered domain test | test exe, unfiltered | 3407/3407 PASS |
| E5 native | nine conversions published with native names and icons; toggles exclusive; acid 25 + delayed die, force 19 (d4) + prone, holy half on neutral, dispelling and choking no packet, blindness, entangle+glue, permanent curse and burning; Precise Bomb spares the shooter from Exploding Bullet | session 20261214T020316Z, pkg `e6060211…` | **PASS** after one product fix and one fixture fix; see [evidence](evidence/gun-chemist/E5-CONVERSIONS.md) |
| E4 review F5/F6/F8/F10/F11 native | class features again (F10 exact overload); starter transaction on real party companions (fresh creation, first-time 0-to-8 respec, receipts with the starter absent and transferred, both multiclass orders); Clear Misfire orders (selector change keeps the bound pistol; identical replacement cancelled, not acted, nothing spent); transferred explosion contribution once per creature (Dead Shot 4/4, Scatter 12/12 over the exact 12-target plan, Dragon's Breath 8/8; uninfused and non-explosive controls 0) | sessions 20261214T032052Z (e4-c2, pkg `0af8b3a7…`) and 20261214T035137Z (e4-c3, pkg `6dffea9a…`) | **PASS** after observer fixes; complete suite 3402/3402; see [evidence](evidence/gun-chemist/E4-CLASS-FEATURES.md) |
| E5 review F1-F4/F13 native | conversions with every rider shown applied (acid 24 + delayed acid, force 25 + prone, holy 24 + stagger on evil and 0 on good, three-effect single-roll dispel removing exactly the caster level 12 effect for d20 12, own effect at caster level 25 dispelled automatically below a kept foreign 26, Dispelling with Blinding, blindness, entangle and glue, nausea, curse, burning); Precise Bomb spares the shooter; Holy Dragon's Breath with Precise Bomb (evil 12 + 10 ordnance, good and ally cartridge only); complete suite 3409/3409 | session 20261214T041220Z, e5-c6, pkg `5f657eed…` | **PASS** after observer fixes; see [evidence](evidence/gun-chemist/E5-CONVERSIONS.md) |
| E4 review F14 re-evaluation | retained e4-c3 explosion rows under the revised assertions (no execution error; every row discharged; uninfused control Wrecked with 4 targets and 0 contributions; non-explosive control Broken, infusion consumed, no explosion) | immutable rows of session 20261214T035137Z, pkg `6dffea9a00eccdfc297a74be8a8f8efe714fdb0509f2d4323f1b51e14d40cd8e` | original PASS, revised **PASS** (no rerun) |
| E6 native | real full attacks: infused preload + Infuse Full Attack = two live shots in one chain (one full-attack infusion, one use, arm off after); ordinary first round stays ordinary and the infused reload opens the chain; after a prior infused shot both live discharges are withheld with round and infusion kept, no chain; without Fast Ordnance one live shot and an ordinary full-attack reload; complete suite 3412/3412 | session 20261214T153016Z, e6-c1 `05c74dece`, pkg `0abc93ca…` | **PASS**; see [evidence](evidence/gun-chemist/E6-FAST-ORDNANCE.md) |
| E6 review F15/F16 native | exclusive infusion modes both ways; armed full attack interrupted (player-style cancel) before its first reload ends the arm with no use spent; a later full attack without re-arming spends nothing; original scenarios held; complete suite 3413/3413 | session 20261214T190226Z, e6-c4 `d0c5739eb`, pkg `a5621c12…` | **PASS** after two observer fixes; see [evidence](evidence/gun-chemist/E6-FAST-ORDNANCE.md) |
| E7 art | ten mission paintings integrated (19 exact consumers); exporter twice with identical hashes; icon validator and catalog tests (40) PASS; complete suite 3412/3412 | `Export-IconProduction.ps1` (scoped), `validate_icon_catalog.py`, `test_icon_catalog.py` | PASS (technical); owner visual review pending |
| E7 native icons | all 19 consumers carry the exact cached 128 px project sprite; installed icon bytes equal the canonical exports | session 20261214T160319Z, e7-c1 `1277526d8`, pkg `45c7d514…` | **PASS**; see [evidence](evidence/gun-chemist/E7-ICONS.md) |
## Review corrections (owner and Pro, 2026-12-14)

The review of E5 head `2b11469da` and its E2–E4 dependencies. Each correction is committed in its owning effort and
merged up the stack.

| Finding | Owning effort | Disposition |
|---|---|---|
| Starter pin | E4 | The shared starter transaction is the intended architecture (mission section 3). The Model-D pin is refreshed to the corrected source with an owner-authorized note, supported by `gun-chemist.starter-shared-once` and `gun-chemist.starter-first-qualifying-transition` and the `gun-chemist-review-e4` starter step. |
| F1 | E5 | Dragon's Breath's ordnance portion uses the discovery-aware splash branch (the recorded modifier and rider flags, damage kind, Holy scaling, exchanged damage, splash riders, Precise Bomb). The cartridge's own save and targeting are unchanged. |
| F2 | E5 | Dispelling Bomb is unstarred: its own toggle, a persisted rider flag, exclusivity with Acid, Explosive and Exploding Bullet only, codec validation (an incompatible combination is an invalid layer), and descriptions. |
| F3 | E5 | Targeted dispel with one d20 through native dice, carried in descending caster-level order, stopping after one actual removal (pure policy `TargetedDispelPolicy.Resolve`, the Nalfeshnee contract). |
| F4 | E4 provenance, E5 swarm | Each scatter base attack carries the discharge's live-infusion provenance (no direct packet or direct-hit rider). The swarm exception reads that provenance. |
| F5 | E4 | The committed infusion's provenance survives Dead Shot's delivery, Scatter's last base attack and the Dragon's Breath misfire correlation, so a transferred non-chemist explosion contribution is added once per affected creature (counted). |
| F6 | E4 | Clear Misfire binds the exact item at the order (the established dual-pistol binding). Availability and execution use it, and an order whose item is gone is cancelled before it acts. |
| F7 | E3 | Dragon's Breath's round allowance is checked in availability and in the queued-order check before the action is charged or presentation runs. The execution backstop stays. |
| F8 | E4 | A finalized 0-to-N first qualifying transition (Gun Chemist involved) reaches the grant or receipt reconciliation. A pure level-1 Gun Chemist is observed on the committed-creation path without suppressing its class's native items. |
| F9 | E2 | Recipe execution rereads current Gunsmithing ownership; a refusal leaves money, inventory and the crafting allowance unchanged. |
| E5 observer | E5 | Force asserts actual prone. Holy uses evil and good targets (full damage plus stagger, and none). Dispelling uses three controlled spell effects (caster levels 12, 7 and 3) and checks exactly the one the reported d20 must remove, plus Dispelling with Blinding. Dragon's Breath is checked with Holy and Precise Bomb. |
| E3/E4 observers | E3, E4 | Damage taken (not padded hit-point deltas) is compared with applied amounts. Dragon's Breath has a real turn-based order test. Clear Misfire uses real queued orders. |
| F10 (second review) | E4 observer | The class-features observer selects `ClearMisfireRuntime.Execute(UnitDescriptor)` by its exact signature; the order overload had made the name-only lookup ambiguous. |
| F11 (second review) | E4 observer | The scatter-explosion case builds the runtime's own target plan (native cone resolver, same candidate construction, same plan service), records the planned identities, requires both witnesses and forces one roll per planned target. The identical-replacement Clear Misfire order must not have acted. |
| F12 (second review) | E3 observer | The turn-based Dragon's Breath positive case makes up to three genuine firing turns, each from a fresh infused load. A legitimate misfire (11/36) is recorded separately, and one successful infused cone with matching damage is required. The resolution scenario compares the applied total with the damage taken by every unit (the cone also reaches fixture companions). |
| F12 (third review) | E3 observer | The runtime counts a committed discharge before it rolls, so attempts are classified by the committed-discharge and misfire counter deltas plus the resolution. The fixture refills the pool (four infusions) and every fresh reload must attach an infusion. A harness-only prefix seeds two misfires, then a success; native PASS, session 20261214T145452Z. The earlier 031315Z PASS covers only the first-attempt success path. Scope: the fixture restores the Blunderbuss to Normal between attempts, so this is not evidence of the player's repair interaction. |
| F14 (third review) | E4 observer | Caught firing errors fail. The explosion controls must show they discharged: uninfused ends empty and Wrecked with targets and no contribution; non-explosive ends empty and Broken with its infusion consumed and no explosion. The retained e4-c3 rows were re-evaluated with no rerun; the original and revised verdicts are both PASS. |
| F15 (fourth review) | E6 | Infuse Full Attack was cleared at a full attack's end only after an infused reload, so an interruption before the first reload left it armed for a later full attack. The intent is now bound to the exact command when its sequence begins (`UnitAttack.InitAttacks` postfix) and cleared at that command's end regardless; only that command's reloads are infused. Native regression: interrupted before the first reload, then a second full attack without re-arming. |
| F16 (fourth review) | E6 | Infuse Next Reload and Infuse Full Attack are now exclusive, in both directions (the toggle-change handler); precedence remains only as a backstop. The descriptions explain the first-shot workflow. |
| F13 (second review) | E5 | Targeted dispel succeeds automatically against the dispeller's own eligible spell effects, keeping descending order, one shared roll and at most one actual removal. The dispeller is the infusion's creator (the Alchemist level of the check), also when another character fires a transferred infusion. Tested with an own case and an identical foreign control; the native observer adds an own effect at caster level 25 below a foreign one at 26. |

These early E4 observations used companion starter transactions. The integrated lifecycle subsequently committed native creation and respec, fired at an actual CR1 Spider Swarm, and inspected the loaded CotW discovery graph. The ledger identifies the binary, the exact path and each control.

## Current review scope

The [acceptance ledger](evidence/gun-chemist/ACCEPTANCE.md) supersedes the individual efforts’ scheduling notes. It records the transferred creator’s dispel, real swarm discharges, full-attack and mixed-hand controls, actor lifecycle, optional profiles and remaining limits. Historical runs keep their original verdicts and identities.

The owner provisionally retained greyed native bomb discovery rows during leveling. The strict exporter and archived Amateur Gunslinger art remain part of the approved art arrangement. Final visual judgment and the proposed Kingmaker defaults above remain with the owner.
