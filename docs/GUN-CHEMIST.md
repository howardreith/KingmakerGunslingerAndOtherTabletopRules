# Gun Chemist: mission record

Contract: [docs/missions/GUN-CHEMIST-MISSION.md](missions/GUN-CHEMIST-MISSION.md) (verbatim owner mission of
2026-12-13; [feasibility note](missions/GUN-CHEMIST-FEASIBILITY.md) kept for traceability). Workflow: in-thread
development, one draft PR per effort, owner and Pro review. The agent-review controller is not used (owner
instruction, 2026-12-13). Merging, release, deployment and visual approval stay with the owner.

## Status by effort

| Effort | Scope | State |
|---|---|---|
| E1 | Intake, ordnance domain layer, level-1 archetype, firing authority, item-owned infusion, infused reload, single-attack delivery, first proof | Draft PR #279; first proof PASS in game (c4) |
| E2 | Flare and Dragon's Breath supplies: items, recipes, shared crafting allowance, store exclusion, ammunition profiles, loaded tokens, cartridge selector | In progress (stacked on E1) |
| E3 | Flare and Dragon's Breath resolutions, Cartridge Savant | In progress (stacked on E2) |
| E4 | Class features and unique discoveries: Gunsmith (Clear Misfire) and the shared starter, Repeat Fire, transfer misfire rules, scatter and Dead Shot ordnance, order-level allowance, Chemical Stability, Exploding Bullet | In progress (stacked on E3) |
| E5 | Fast Ordnance and Infuse Full Attack, the eleven discovery conversions, Fast Bombs replacement, Breath Weapon Bomb and Ifrit favored-class exclusions, swarms | Not started |
| E6 | Art binding and exports, presentation and localization pass, player guide, native acceptance (GC01-GC12) | Not started |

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
damage is d6 by the archetype's rules and is not a bomb ability. CotW's Bomb-descriptor DC bonuses do not reach
ordnance, which carries no Bomb descriptor.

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
- **Intent.** Infuse Next Reload is a native toggle, off by default, switchable on only with a use left. A committed
  infused reload switches it off. An armed intent with no use left gives an ordinary reload, switches off and
  explains once. A reload that loads nothing keeps it armed.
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
  immutable snapshot, and the wielder's one-round marker is set. A second live shot in the same round is withheld
  before it fires: forced miss, nothing consumed, the item keeps its round and layer. An expired or invalid layer is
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
6. Until the owner's paintings are bound (E5), the cartridges, recipes and selectors use interim native item icons:
   Wand of Flare for Flare, Alchemist's Fire for Dragon's Breath.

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
| E4 complete suite | every registered domain test (the E4 PR first ran a focused gate only) | test exe, unfiltered | 3401/3401 PASS after one fix: the model-D baseline pin on `GunslingerStartingFirearmGrantTransaction.cs` failed because the shared starter edits that file; the pin was refreshed with an attributed note, **pending owner acceptance** |
| E4 review F5/F6/F8/F10/F11 native | class features again (F10 exact overload); starter transaction on real party companions (fresh creation, first-time 0-to-8 respec, receipts with the starter absent and transferred, both multiclass orders); Clear Misfire orders (selector change keeps the bound pistol; identical replacement cancelled, not acted, nothing spent); transferred explosion contribution once per creature (Dead Shot 4/4, Scatter 12/12 over the exact 12-target plan, Dragon's Breath 8/8; uninfused and non-explosive controls 0) | sessions 20261214T032052Z (e4-c2, pkg `0af8b3a7…`) and 20261214T035137Z (e4-c3, pkg `6dffea9a…`) | **PASS** after observer fixes; complete suite 3402/3402; see [evidence](evidence/gun-chemist/E4-CLASS-FEATURES.md) |
| E4 review F14 re-evaluation | retained e4-c3 explosion rows under the revised assertions (no execution error; every row discharged; uninfused control Wrecked with 4 targets and 0 contributions; non-explosive control Broken, infusion consumed, no explosion) | immutable rows of session 20261214T035137Z, pkg `6dffea9a00eccdfc297a74be8a8f8efe714fdb0509f2d4323f1b51e14d40cd8e` | original PASS, revised **PASS** (no rerun) |

## Deferred and open

- Native E1 coverage is the first proof only. Reverse order, transfer, partial and expired lifetime, a withheld second
  live shot, and turn-based mode are covered by domain tests and scheduled natively with GC04/GC07.
- The combat-log line names the fixture witness "-unit name not set-" (an unnamed default-character spawn); real
  characters carry names.
- Scatter Shot and Dead Shot bypass the ordinary discharge. Until E4, an infused load fired through them spends the
  infusion without delivering it (the leftover layer is dropped at the next reload).
- Starter grant, Gunsmith (Clear Misfire), Cartridge Savant, Poison Resistance/Immunity replacement, Repeat Fire,
  discoveries, Fast Ordnance, transfer misfire rules and swarms: E4.
- Art: the ordnance feature and toggle use an interim native donor icon (BombStandart) until the owner's
  `alchemical-ordnance` painting is bound in E5. Visual status stays pending owner review.
