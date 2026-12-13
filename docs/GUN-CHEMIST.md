# Gun Chemist: mission record

Contract: [docs/missions/GUN-CHEMIST-MISSION.md](missions/GUN-CHEMIST-MISSION.md) (verbatim owner mission of
2026-12-13; [feasibility note](missions/GUN-CHEMIST-FEASIBILITY.md) kept for traceability). Workflow: in-thread
development, one draft PR per effort, owner and Pro review. The agent-review controller is not used (owner
instruction, 2026-12-13). Merging, release, deployment and visual approval stay with the owner.

## Status by effort

| Effort | Scope | State |
|---|---|---|
| E1 | Intake, ordnance domain layer, level-1 archetype, firing authority, item-owned infusion, infused reload, single-attack delivery, first proof | Draft PR #279; first proof PASS in game (c4) |
| E2 | Flare and Dragon's Breath supplies: items, recipes, shared crafting allowance, store exclusion, ammunition profiles, loaded tokens, cartridge selector | Not started |
| E3 | Flare and Dragon's Breath resolutions, Cartridge Savant | Not started |
| E4 | Remaining progression: Savant ranks and Poison Resistance/Immunity replacement, Repeat Fire, Gunsmith (Clear Misfire), starter, discoveries and conversions, Fast Ordnance, transfer, scatter, Dead Shot, swarms | Not started |
| E5 | Art binding and exports, presentation and localization pass, player guide, native acceptance (GC01-GC12) | Not started |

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

## Proposed Kingmaker defaults (no owner approval implied)

1. Lifetime lower bound "end of the creator's following turn" = two full rounds (12 s) of game time after the
   infused reload. It never ends early and overshoots by under one round. Game time is the engine's clock, so pause
   stops it and travel and rest advance it.
2. "One live infused discharge per round" = a hidden 6-second marker on the wielder (the mod's existing per-round
   marker convention), surviving save/load.
3. An armed intent with no uses left reloads ordinarily and switches off with one explanation, rather than refusing
   the reload.
4. A negative Intelligence modifier can reduce the direct packet's total to zero; no packet is dealt then.

## Validation ledger

| When | Scope | Command | Result |
|---|---|---|---|
| E1 domain | ordnance formulas, codec, lifetime, intent, discharge, two-identical-items (fake carrier), transaction atomicity | `Invoke-KmgGate.ps1 -Filter 'gun-chemist.;paper-cartridge'` | 19/19 PASS, production compiled (24 s) |
| E1 adapters | the above plus reload-transaction neighbours and the firing rule | `-Filter 'gun-chemist.;pistolero-repairs.firearm-use;paper-reload.'` | 26/26 PASS |
| E1 manifest | one complete domain run to find manifest guards (shared dependency); 17 ledger/route guards failed as expected, then were updated | test exe, unfiltered | 3381 run, 17 FAIL before the update |
| E1 guards | gun-chemist, the 17 updated guards' suites, firing, reload | focused filter (486 selected) | 486/486 PASS |
| E1 native c1–c3 | first proof | `gun-chemist-first-proof`, owner-0.33.0 | c1 FAIL (pool 0), c2 FAIL (creator lookup), c3 PASS but rejected on inspection (ordinary shot never fired); each fixed, see [evidence](evidence/gun-chemist/E1-FIRST-PROOF.md) |
| E1 native c4 | first proof: real level-1 Gun Chemist, two same-blueprint pistols, set switches, save, fresh process, ordinary then infused shot | session 20261213T214426Z, pkg `74180821…` | **PASS**: per-item layer survives the fresh process; ordinary shot 0 deliveries; infused shot exactly 1 (`1d6+5` → 8 fire); layer and round consumed |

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
