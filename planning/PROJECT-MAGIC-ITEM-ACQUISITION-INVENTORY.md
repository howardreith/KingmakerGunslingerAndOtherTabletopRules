# Project Magic Item Acquisition Inventory

## Current findability contract (0.0.143, Thornstep retired 2026-11-11, regional melee stock withdrawn 2026-11-12)

This is the active location inventory. It supersedes the 0.0.105 and 0.0.87
directions below. It contains **28 named world-loot weapons**: five firearms,
18 Eastern weapons and five Elven Branched Spears. Cord of Stubborn Resolve is
the separate twenty-ninth item. Roadwarden and Dead Reckoning are merchant-only.

**Regional melee stock withdrawn, 2026-11-12 (branch `codex/regional-vendor-melee-withdrawal`,
not yet released).** The owner judged these regional merchants inappropriate sellers for the added weapon
families.
- **Retired rows.** The Dire Narlmarches village trader (`DireNarlmarchesVillageVendorTable` /
  `f072a8f6889b5f345b7f4e7c74cb3e4c`) and the Pitax trader (`PitaxTownVendorTable` /
  `e5ab1fccf37c55f41a20a80c6ba6a460`) no longer stock this mod's weapons. Each table loses 18 count-one rows,
  36 in total:
  - 12 Eastern rows: Wakizashi, Masterwork Wakizashi, Cold Iron Wakizashi, +1 Wakizashi, and the same four
    for the Katana and the Nodachi;
  - 6 spear rows: Elven Branched Spear, Masterwork, Cold Iron, Masterwork Cold Iron, +1, and +1 Cold Iron.

  No firearm publisher supplied either table.
- **What did not change.** Both tables stay in the Eastern and spear publication paths with empty desired
  stock. Exact GUID/name validation, stale-row cleanup, rollback and idempotence are therefore unchanged.
  - Every item blueprint, GUID, enchantment, price, model and compatibility registration is unchanged.
  - Nothing was moved to another merchant, and Better Vendors ranks are unchanged.
  - Players can still sell any weapon to these merchants as ordinary trade.
- **Resulting availability of the generic melee weapons.**
  - Ordinary and masterwork Wakizashi, Katana, Nodachi and Elven Branched Spear: Oleg (Act I).
  - Cold iron and +1 variants: BTSL Honest Guy only, so they require that DLC. No base-campaign merchant
    sells them any more. Since 2026-12-13 (owner request) the campaign Tenebrous Depths Honest Guy
    (`DLC3_VendorFirstTable`) sells only the +1 cold iron Elven Branched Spear of these; the standalone
    Beneath the Stolen Lands Honest Guy (`RogueLike_NPCVendorTable`) still sells all of them.
  - +1 to +5 at the capital: only through the optional Better Vendors integration's progression catalog.
    The capital's baseline fixed stock is the three +1 firearms, ammunition and the Gunsmith's Kit. It has no
    Eastern or spear rows.
  - Named loot, controlled recovery, starting firearms, the Skeletal Salesman (Roadwarden, Dead Reckoning),
    Xelliren and crafting routes are unchanged. Thornstep stays retired.
- **Existing saves.** Read from the decompiled installed 2.1.7b `SharedVendorTables.GetTable`, as for Oleg
  below. On the first access to each table per loaded game, it compares the saved `KnownItems` with the
  current fixed rows. It decrements the saved blueprint/count entries by blueprint, never below zero, and
  never adds for a removal. Then it stores the current fixed rows as `KnownItems`. No new code is involved.
  - **Untouched stocked copy:** removed.
  - **Purchased copy:** nothing to remove. The player's copy is never part of this path.
  - **Bought, then a matching weapon sold back:** that sold copy is removed (1 → 0). Shared stock keeps no
    provenance. Copies beyond the stocked one survive (3 → 2).
  - **Repeat:** once saved, `KnownItems` is current, so reopening trade, reloading or republishing subtracts
    nothing more. Reloading an older unsaved save repeats the same single subtraction.
  - **Missing known-item history:** native code skips the comparison, so the copy is kept.
  - Player inventory, equipment, party storage, companions and the stash are never touched. Future sales
    to these merchants work as before.
- **Evidence boundary.** Source-derived conclusions and focused offline checks only. The
  `observe-model-d-vendors` observer was extended for both tables (zero rows, stale-row cleanup, repeat
  publication, and the native reconciliation statics), but it has **not been run natively**. No merchant UI or
  saved stock has been observed.

**Owner playtest repair, 2026-11-11 (branch `codex/gunslinger-playtest-repairs`,
not yet released).**
- **Thornstep is retired from campaign acquisition.** The owner considers it redundant with Boughkeeper,
  so two obscure unique spears no longer sit so close together. No replacement reward was added.
  Its item (`676faa5f811d851c9f14204bf864e1ec`), enchantment, buffs and `NamedSpearKind.Thornstep = 1`
  stay registered, so owned, equipped, companion and stashed copies keep loading. It has no active loot,
  vendor or recovery route. Its exact former source, `3322c56f38031eb4983b6f87c95081b7` /
  `Forest_GoodLoot01` / `NorthNarlmarchesRegionLair01` (Riverine Rise), is a project cleanup target.
  Boughkeeper's Old Mesa placement is unchanged.
- **Oleg stocks no cold iron branched spears.** `C11_OlegVendorTable` now publishes only the ordinary and
  masterwork Elven Branched Spear. Both cold iron variants remain registered items and stay in standalone
  BTSL Honest Guy stock; the campaign Honest Guy keeps only the +1 cold iron spear (2026-12-13). Their Dire Narlmarches and Pitax rows were withdrawn on 2026-11-12 (above).
- **Existing saves.** Both removals rely on the native known-item reconciliation of Kingmaker 2.1.7b,
  inspected in the installed `Assembly-CSharp`:
  - **Oleg.** `SharedVendorTables.GetTable` subtracts the removed fixed rows from Oleg's persisted
    blueprint/count entries. A purchased copy is never replenished.
    - Shared tables keep no per-item provenance. So a cold iron spear the player sold to Oleg after buying the
      stocked copy is decremented as well.
  - **Thornstep.** A mod prefix on the former source's `LootComponent.OnDataSetted` runs before native
    `LootPersistentData.UpdateLoot`.
    - It removes only an untouched generated Thornstep, by exact reference. The persisted `ItemEntity.Time` is
      still zero because the party never held it.
    - It retains any copy the party has held, including one claimed and put back.
    - It retires the known-item row, so the engine never decrements by blueprint.
  - Both are idempotent, scoped to the one table/container, and never touch player inventories.
  - A save whose persisted known-item history is absent keeps its copy.
  - **No native observation of either path has been made on this branch.** See
    `planning/gunslinger-playtest-repairs/STATUS.md`.

The seven specified moves and two scene-backed source corrections preserve canonical item GUIDs, weapon families,
effects, prices, crafting identities and module ownership. Publication normalizes
only mod-owned rows on exact active/retired definitions, retaining original game
treasure and foreign rows. There is one intended target per weapon. Complete
registry counts, including Cord, are **29 distinct containers and 27 exact areas** (30 and 28
before Thornstep's retirement).
The normalized House group has three weapons: both +5 firearms on its first
floor and Heaven's Measure on its second floor. This House exception does not
relax other area limits or Cord's contract.

**Evidence boundary:** ordered native contents and GUID/name/area match the
SHA-256-bound 2.1.4 reference. A resolving loot blueprint is not a physical
availability result. Scene, normal approach, pickup, revisit and save/reload
results are recorded separately in the
[current qualification report](../docs/WEAPON-FINDABILITY-QUALIFICATION.md).
Until those measured results pass, the locations below are intended locations,
with room/route uncertainty shown explicitly. The 2.1.7b runtime is the authority.

## Player location guide: all 28 named world-loot weapons

Native treasure helps distinguish the intended object from similarly named
containers. Normal combat, story progression, ordinary locks/traps and documented
optional-map discovery remain. Map discovery alone does not relocate a spear.

| Weapon | Current family | Player map | Room/object and recognizable native treasure | Access conditions and remaining evidence |
|---|---|---|---|---|
| Duelist's Rebuttal | Pistol | Varnhold Stockade | Second-floor Agai encounter chest; Crimson Counselor, Owlbear Omelet recipe, Tuskwater Oysters and Fallen Warrior's Boot | Varnhold Vanishing; ordinary stockade entrance, western first-floor room doors, native bear-button shortcut and upstairs transition. Agai combat and the offered surrender response to let him go were tested. Walking, chest pickup, revisit and disk reload passed; other Agai outcomes were not individually exercised. |
| The River King's Measure | Musket | Pitax Royal Palace | Western palace chest containing a Wooden Spoon, Grinding Stone and 16 gold; exact room name remains unverified | War of the River Kings. Native walking through the atrium and barracks doors, pickup, revisit and disk reload passed. The former 632-gold definition has no installed scene reference; exact room name remains unverified. |
| Irovetti's Ovation | Blunderbuss | Pitax Royal Palace | Conservatory chest with Arbiter's Robe and Charoite Wyvern | War of the River Kings; ordinary palace exploration through the native conservatory dialogue and doors. Walking, pickup, revisit and disk reload passed. |
| The Last Word | Pistol | House at the Edge of Time | First floor, companion phase: ordinary chest northwest of Nyrissa's neglected throne in the Horned Hunter/Linzi room. Jade ×2, Bless scroll, Turquoise ×4, Stinking Cloud scrolls ×2, Medicinal Herb Petals ×3, 1,044 gold | Before leaving the House. Native flag 1, HouseAtTheEdgeOfTime01_Mechanics / Loot_SideA; lantern active. Normal entrance walk, ordinary door, pickup, revisit and disk reload passed. Separate from secret-door treasure. |
| Watch at the World's End | Musket | House at the Edge of Time | First floor, companion phase: north corner of the central mirror hub, southeast of Valerie's room, beside the throne-room corridor. Resist Fire potions ×3, gems, Special Hops, Simmering Pollen ×2, Inflict Serious Wounds scrolls ×2, 299 gold | Before leaving the House. Native flag 1, HouseAtTheEdgeOfTime01_Mechanics / Loot_SideA; lantern active. Walking, pickup, revisit and reload passed while Mirror Memories and the Third Key objective remained None. |
| Paper Lantern | Wakizashi | The Stag Lord's Fort | Large Glaive +1 chest behind movable crates at the northwest end of the house east of the bandit campfire | Late Stolen Land. Native Athletics wall approach and movable-crate check passed (actual DCs 20 and 19), followed by pickup, revisit and reload. The ordinary fort entrance and time-spending crate fallback remain reference alternatives. Separate from the locked Cloak of Resistance +1 chest. |
| Wayfarer's Oath | Katana | Troll Wilderness | Easternmost tower chest beside the rock-throwing troll: Fireball scroll, Dart +1 and 13 gold | Troll Trouble; ordinary front-gate and tower introduction, native chest lock (guide DC 18). Walking, pickup, revisit and disk reload passed. Wall climbing is an alternative. |
| Border Sentinel | Nodachi | Abandoned Hut | Chest by the north fork after the father/son ghost scene, with Masterwork Dwarven Urgrosh and Masterwork Earth Breaker | Stolen Land; native chest lock (guide DC 21). Walking, pickup, revisit and reload passed. Separate from the hidden herb/note stash. |
| Quiet Current | Wakizashi | Troll Lair Depths | Old dwarf chest: Frost/Shock Heavy Mace +1, Cure Moderate Wounds potions ×2 and Soot-Blackened Hammer (internal AntiqueDwarvenHammer) | Troll Trouble; ordinary native dungeon doors and Iron Dwarven Key prerequisite (supplied only to the disposable fixture). The native chest restriction is Trickery 32 or Old Dwarven Chest Key (FatLootChestKey), separately from that corridor key. Walking, pickup, revisit and reload passed; organic boss/key progression is separate. |
| Winter Reed | Katana | Empty Skull Rock | Northeastern end of the eastern cave: static bone pile containing Cloak of Resistance +1 | World-map Perception discovery remains (native 2.1.4 location reference: DC 20); trollhound combat. The native 2.1.7b bone pile is visible and persistent, with no Perception component and no creature-death origin. Ordinary pickup, revisit and disk reload passed; organic map discovery was not tested. |
| Cloud-Cleaver | Nodachi | Candlemere Tower | Locked Noble Hammer chest past the cave entrance, near the middle of the western side | Optional tower exploration and combat; native lock (guide DC 28). Normal walking, pickup, revisit and reload passed. |
| Falling Petal | Wakizashi | Womb of Lamashtu | Decapitator chest northwest of the spider-ambush cavern | Season of Bloom; Womb of Lamashtu story cave and native Kesten encounter. Native lock (guide DC 27). Normal walking, pickup, revisit and disk reload passed. |
| Drawn Horizon | Katana | Lake Silverstep Village | Travel pack beside the corpse on the southeastern shore, after the Tatzlwyrm/Nixie encounter: Talon of the Wise and 121 gold | Walking approach from the west passed, followed by pickup, revisit and reload. Mobility DC 21 cliff descent is optional. Native persistent pack preserves Talon of the Wise and 121 gold. |
| Storm Over Stone | Nodachi | Varnhold | Southeastern warehouse by the river, among spoiled grain: Frost Scythe +2, Bear's Endurance potion, rice ×3, flour ×3 and onion | Varnhold Vanishing; ordinary exterior/warehouse approach. Native walking, pickup, revisit and reload passed. |
| Foxfire Whisper | Wakizashi | City of Hollow Eyes | Static human corpse in the northeastern ruins after the cyclopes: Headband of Vast Intelligence +4 and Fallen Warrior's Sheath (internal CyclopsSheath) | Varnhold Vanishing region; optional discovery and cyclops combat. Native persistent body, walking, pickup, revisit and reload passed. |
| Thunder at the Gate | Katana | Armag's Tomb | Supply crate outside the tomb: Chainmail ×2, Longspears ×3, Shining Scale, Heavy Crossbow and 189 gold | Twice-Born Warlord; outside tomb approach. Normal entrance dialogue, walking, pickup, revisit and reload passed. Separate from locked 589-gold chest and concealed stones. |
| Mountain-Sunder | Nodachi | Kellid Barbarian Camp | Camp chest: Tian Xia Ink ×2 (internal Investigator's Notebook), Protection from Law potion, Beetle in Amber and 71 gold | Varnhold Vanishing / Along the Cold Trail. The camp introduction and offered native book/dialogue choices passed, followed by walking, pickup, revisit and disk reload. Separate from the hidden camp stash. |
| Empty Sleeve | Wakizashi | Pitax | Locked chest with Amulet of Natural Armor +3 | War of the River Kings; Pitax square, chest lock (guide DC 45). Normal walking, native interaction, pickup, revisit and reload passed. |
| Moonlit Crossing | Katana | Littletown | Barrel beside the piers outside the tavern: four pearls (two native rows of two), Masterwork Orc Double Axe, Light Crossbow, Silver Rings ×2 and 85 gold | War of the River Kings unlock. Exterior walking, barrel pickup, revisit and reload passed without tavern entry or NPC outcome preparation. Native pearl rows remain two rows of two. |
| Unfixed Form | Nodachi | Whiterose Abbey | Northeastern wall of the first main section, after the second enemy group and before the northwest hallway: Blur potion, Masterwork Elven Curve Blade, Heavy Crossbow, Carved Beads, 8 gold and Eternal Sunshine. A Pilgrim's Journal | The Path of the Dreams/War of the River Kings reveal; combat and floor traps remain. Normal walking, ordinary chest pickup, revisit and reload passed; separate from hidden, locked and submerged treasure. Organic quest reveal is reference evidence, not fabricated-fixture proof. |
| Night Without Moon | Wakizashi | Castle of Knives | Northeastern tower chest containing Chainshirt +5 | Late campaign; native northeastern tower Athletics 30 approach, walking, pickup, revisit and disk reload passed. The linked native trap has reveal and disable DC 46; the container has no Perception component. A successful trap disarm is not asserted. |
| Heaven's Measure | Katana | House at the Edge of Time | Second floor, room behind Nyrissa's encounter room: cabinet containing Headband of Mental Perfection +6 | Native flag 2, HouseAtTheEdgeOfTime_2ndFloor02_Mechanics / Loot_SideB; behind Nyrissa's encounter room. The normal route requires the Horned Hunter corridor key and Wriggling Man, Knurly Witch and Third Nyrissa keys (supplied only as disposable story prerequisites). Native fog/gate route, cabinet pickup, revisit and reload passed; organic key/puzzle progression remains separate. Guide phase numbers are not native flags. |
| World-Tree Severer | Nodachi | Ravaged Capital — Entrance | Southwestern ruined house, chest with Greatsword +5 after its Wild Hunt ambush | Final chapter; native rubble/stair approach and ordinary vine interaction, followed by walking, pickup, revisit and disk reload. No placement change. |
| Boughkeeper | Elven Branched Spear | Old Mesa | Static body at the northern werewolf camp: Reduce Person potion, Silver Inkpot, Garnet Ring (Amethyst) and 10 gold | Optional map discovery (guide Perception 15) and werewolf combat. Native body, walking, pickup, revisit and reload passed. |
| Moonlit Fork | Elven Branched Spear | Hodag Lair | The slain adventurer's body after the hodag (scene `LootBox/BanditCorpse_4`): Shield of Faith potions ×2, Heavy Shield, Chainmail, Gold Ring and 172 gold. Moved on 2026-12-10 from the separate Greatclub +2 pile beside the body's hand | Optional discovery (guide Perception 40 or Dalton's lead) and hodag combat. The former pile's native walking, pickup, revisit and reload passed (v0.0.143); body pickup is not yet observed natively. Saves that already generated the lair keep the Fork where it was issued ([record](../docs/MOONLIT-FORK-BODY-PLACEMENT.md)). |
| Viper's Reach | Elven Branched Spear | Saint Galvan's Gullet | Static body with Trident +3, Crumpled Sheet of Paper (internal ExpeditionEstimateList) and 940 gold | Optional discovery (guide Perception 30) and Greater Cyclops combat. Native body, walking, pickup, revisit and reload passed; pillar skill checks concern separate treasure. |
| Briar-Crowned Spear | Elven Branched Spear | Blakemoor's Hideout | Blakemoor's Hideout (Middle of Nowhere): chest with Charlatan's Locket, Robe of False Death and Bindings of the Prince | War of the River Kings optional map. Exterior native door and real Trickery 35 dialogue check, entrance transfer, interior walking/lock, pickup, revisit and reload passed. Optional Perception 45 discovery/Blutmond lead remains reference evidence. |
| Spear of the First Branch | Elven Branched Spear | Ravaged Capital — Central Passage | Central-passage container with Amulet of Natural Armor +5 and Fey Bane Cold Iron Tongi +4 | Final chapter; central passage. Scene presence passed; native approach and pickup remain unverified. |

## Exact active identities

The literal `#1` suffixes and punctuation are part of the identity check.
The complete ordered native rows, including both two-pearl rows in Littletown,
are in [the native comparison registry](../validation/weapon-findability-native-reference.json).
These identities are derived from the production catalog and publication tables.
All 29 passed the current installed blueprint/source audit and scene census.
Individual route/pickup/persistence gates are listed in the qualification report.

| Weapon | Canonical item GUID | Loot GUID / exact native name | Exact owning area |
|---|---|---|---|
| Duelist's Rebuttal | `bae89c3abc3240578a6bff69044d2c1b` | `1f0bef6b8e540d644962171dc8810459` / `Forest_Container_7_good` | `VarnholdStockade` |
| The River King's Measure | `a27c86b0d87c423d9ba8a05227bbf1e6` | `77ad78d755a49af45abee46d86191b16` / `PoorHuman_IrovettiChambers_ChestHuge_Outline (3)#1` | `IrovettiPalace` |
| Irovetti's Ovation | `caf23b7555cd4524a7622eaa25266ea1` | `c5adf784c614e4b4c8dc220111f64a54` / `RichHuman_ConservatoryLoot` | `IrovettiPalace` |
| The Last Word | `0d31f794ba294c1e834af44f918f6721` | `b54aad6aa2844fa4c87f46088cde018b` / `FirstWorld_PoorLoot01#1` | `HouseAtTheEdgeOfTime` |
| Watch at the World's End | `87c7baaaad504b7f8742f2dfcd79d067` | `e113fb75d9461924ab64df78c019991a` / `FirstWorld_PoorLoot02#1` | `HouseAtTheEdgeOfTime` |
| Paper Lantern | `fbb319cb67ae5657820548791a7a3733` | `5cce787544ae5964c8ac43ab7cf768ca` / `Forest_BarrikadedChest1#2` | `StagLordFort` |
| Wayfarer's Oath | `9ac64342cca85f72b0fe81cb6b9c53c0` | `020246502ff864f4aab19e2fc00e63ee` / `Forest_chest_close` | `TrollLair_Exterior` |
| Border Sentinel | `c1c7a6746916504ebfdcb2b650a7145b` | `e72cdc1e01c1eb144b6c29084dd111fb` / `Forest_ChestWithMasterworkWeapons` | `StagLordOldCamp` |
| Quiet Current | `be05a24b1b145e1ea008a4bf42b04c32` | `a2d14c56093720947a6ca4978c6a5985` / `Forest_OldDwarfChest` | `TrollLair_SecondLevel` |
| Winter Reed | `060f933d8912594cbc3da731c4dae7a3` | `4dc53495b10c62f4a90d4ae094d232c3` / `Forest_TrollhoundLairLoot01` | `TrollhoundLair` |
| Cloud-Cleaver | `bb863dabbf655059af768723cf6226ba` | `2bffac36ed3499f4f9a1e6456e96a0f6` / `Forest_LockedLoot01` | `CandlemereTower` |
| Falling Petal | `c56dd11c12355a83b1cd9d833b2e5321` | `df9ac89a7d8533a4e999bd267ae52b65` / `Forest_UnhiddenLocked01` | `SilverstepGrotto_Cave` |
| Drawn Horizon | `d3f2a227bd335087805eb7225721dc83` | `d03682992a98a614c9d149fca2bab853` / `Forest_Backpack` | `SilverstepLake_Outdoor` |
| Storm Over Stone | `a7559dde16945f90aada81ecf9adb97a` | `2d95232e6fc0b594bb6e13e3d3ea0dc3` / `Forest_Loot01` | `Varnhold` |
| Foxfire Whisper | `c7fc72c801e9506bb0c87e84eee8d313` | `a9bb1f714425c564aadee3cc712fb96a` / `Forest_CyclopLootRoot` | `DunswardOutdoor` |
| Thunder at the Gate | `d5c7922d57a95025a977dd1ee59cb098` | `dd50c5c9d07eaaf49869308ce8720aec` / `Barbarians_PoorLootRoot (1)` | `ArmagsTomb` |
| Mountain-Sunder | `5867c9be30e15d3a8a22e0f442959d03` | `462bf0e4476e8c7498b2462219d46d25` / `Hills_chest_closed` | `BarbarianMainCamp` |
| Empty Sleeve | `a576839afc71574eb77203bf390fdf30` | `c0f1626bb1a0b3b47ad452ce75c7f0e2` / `RichHuman_GoodLoot_Locked#1` | `PitaxTown` |
| Moonlit Crossing | `457e6f3694405f27999cf46047fafa52` | `732080f3aa72fd14cb520902e4b4db89` / `PoorHuman_PoorLoot#1` | `Littletown` |
| Unfixed Form | `f4bed29f193e57f6826dc83a684e65db` | `3172f82c9f21b8a439a6552850b39b4c` / `PoorHuman_PoorLoot` | `WhiteRoseAbbey` |
| Night Without Moon | `dc660fcebcc855bfb046336fc78a93ae` | `b3344268950f27f4b840f216959f150e` / `FirstWorld_GoodLoot_Trapped_1` | `CastleOfKnives` |
| Heaven's Measure | `dc086bdf8af25bceb569c8f5c627f560` | `e3703cd9a6de2f24c80c1505e3c9784f` / `FirstWorld_2ndFloorGoodLoot05` | `HouseAtTheEdgeOfTime_2ndFloor` |
| World-Tree Severer | `e6e5cf56d3a259debd2f16a300bff115` | `7e6448d1d8a7e4f4d9cc340b8f15e732` / `RichHuman_Loot_1` | `FinalDungeon` |
| Boughkeeper | `4a084b0226e077b58d79e33184018002` | `40db074f21260344b95d0e9919c8e682` / `Forest_PoorLoot01` | `CapitalRegionLair01` |
| Moonlit Fork | `403d62f6d3bb415c86939430176e55c0` | `165aba6b1a058c4419cf97d4cd6e1cee` / `Forest_LootBox#2` | `MonsterLairHodag` |
| Viper's Reach | `1cfe40563a9b816931bb35e69677ac27` | `8a850f7758cb77b498621a307445bb1e` / `Forest_GoodLoot_withWeaponOrArmor` | `LoneCyclopCave` |
| Briar-Crowned Spear | `ee580f43f50a0f0afefaedb3ce7133f3` | `decb6060ab534294eb6d35510e45d317` / `RichHuman_NotHiddenLockedGood` | `BlakemoorHideout` |
| Spear of the First Branch | `85c18b96ebee3fdc87eb33da93c8fdf6` | `13e98ebc52714d34eb8e53f1099110fd` / `RichHuman_Loot_5_2lvl` | `FinalDungeon2` |

### Retired placement (no active acquisition)

| Weapon | Item | Former source (now a cleanup target) | Area | Historical evidence |
|---|---|---|---|---|
| Thornstep | `676faa5f811d851c9f14204bf864e1ec` | `3322c56f38031eb4983b6f87c95081b7` / `Forest_GoodLoot01` | `NorthNarlmarchesRegionLair01` (Riverine Rise) | Before retirement: static body northwest of the uphill/northeastern Water Elemental encounter (Lesser Restoration potions ×2, Remove Blindness scrolls ×3, 43 gold). Native body, walking, pickup, revisit and reload passed. That evidence belongs to the former placement. |

## House and Blakemoor route evidence

Guide labels such as “World State 0” or “Phase 1” are not native flag values.
The House phase observer records flag `db94ef898ad95944788d3da6b22a5e31`, its
unlock/value state, first-entry flag `c553d372960fbad4090ac4f4e55df412`, the
actual loaded mechanics scenes and each container's persistent entity identity.
Both first-floor firearm chests passed native Phase 1 / Loot_SideA walking,
pickup, revisit and reload with Mirror Memories and Third Key objectives None.
Heaven's Measure retains the second-floor Headband of Mental Perfection +6
cabinet behind Nyrissa's room, in native Phase 2 / Loot_SideB. Its measured route
starts at the ordinary first-floor entrance, changes phase through G03, follows
the throne-room corridor and ordinary L2G stairs, then uses second-floor F01
(2 to 1), the native three-key trigger, F04 (1 to 2) and the ordinary Nyrissa-room
door. Lantern switches and native phase/teleport events were recorded. The
Horned Hunter corridor key and Wriggling Man, Knurly Witch and Third Nyrissa
keys were supplied only as disposable story prerequisites. Organic key/puzzle
and Nyrissa progression remain unverified. Cabinet walking, pickup, revisit
and reload passed.

Briar-Crowned Spear retains Blakemoor's Hideout, the map also called Middle of
Nowhere. Walkthroughs describe difficult optional discovery (Perception 45), or
Blutmond's Pitax-inn lead involving checks/payment, followed by a door approach
(reported Trickery 35/Athletics 40 or a key). Native exterior object
`6f67ed9a-2c32-4ef9-a531-12da90889e73` in
`BlakemoorHideoutEntrance_Mechanics` was approached normally. Its own actions
opened the door dialogue; the offered Trickery 35 answer and native success cue
loaded `BlakemoorHideout_Enter`. Interior walking, the chest lock, pickup,
revisit and fresh-process reload passed. Optional map discovery, Blutmond's
lead and the Athletics/key alternatives remain reference evidence. The chest's `NotHidden` name proves neither map
discovery nor the door route. Native mechanics and a normal approach must be
recorded; no relocation is authorized solely by this map's discovery check.
[Route reference](https://gamefaqs.gamespot.com/ps4/252382-pathfinder-kingmaker-definitive-edition/faqs/79613/miscellaneous-locations).

House chest descriptions:
[exploration guide](https://www.gamerguides.com/pathfinder-kingmaker/guide/walkthrough/chapter-6-sound-of-a-thousand-screams/sound-of-a-thousand-screams-exploring-the-house-at-the-edge-of-time).
Whiterose chest route:
[walkthrough](https://www.gamerguides.com/pathfinder-kingmaker/guide/walkthrough/chapter-5-war-of-the-river-kings/war-of-the-river-kings-whiterose-abbey).
Empty Skull Rock and Lake Silverstep approaches:
[eastern cave](https://www.gamerguides.com/pathfinder-kingmaker/guide/exploration/kamelands/empty-skull-rock),
[southeastern shore](https://www.gamerguides.com/pathfinder-kingmaker/guide/exploration/silverstep/lake-silverstep-village).
Littletown and Armag native treasure:
[Littletown](https://pathfinderkingmaker.fandom.com/wiki/Littletown),
[Armag's Tomb](https://pathfinderkingmaker.fandom.com/wiki/Armag%27s_Tomb).

## Cord and merchant/crafting routes

Cord of Stubborn Resolve remains count one in the capital tavern/inn chest:
`9572baf3952095f41abda1fb25055cce`, `RichHuman_treasure_chest_04 (1)`,
`CapitalTavern_Indoor`. It is not a weapon or a recovery selection.

Roadwarden (Pistol +3 Reliable) and Dead Reckoning (Musket +3 Reliable) remain
merchant-only midgame firearms. See the exact regional stock and purchase
acceptance in [the firearm manual](../docs/RARE-FIREARMS-MANUAL-ACCEPTANCE.md).
Model D generic stock remains Oleg's mundane firearms/ammunition, the capital's
+1 firearms/ammunition/Gunsmith's Kit, and Bokken's ammunition. Generic Eastern
and spear stock is Oleg's ordinary/masterwork rows plus the standalone BTSL Honest
Guy table; the campaign Tenebrous Depths Honest Guy keeps only the +1 cold iron spear
and the +1 Blunderbuss of the mod's weapons since 2026-12-13, and the Dire Narlmarches
and Pitax traders stock none since 2026-11-12. Better Vendors
progression is an optional integration with its own qualification; its absence
does not fail base-mod publication. Fixed stock can deplete and is not promised
to regenerate.

Craft Magic Items retains mundane/masterwork creation bases and supported
enhancement of an already owned named weapon. Named campaign weapons are not
new-item crafting bases. This repair adds no new crafting, merchant or balance
route and does not normalize serialized merchant inventories.

## Existing campaigns and controlled recovery

Changed loot definitions do **not** promise to repair already-generated old
campaign inventories. Existing valid weapons/upgrades, stash and native loot
are retained. The explicitly selected recovery path checks known ownership,
progress and loaded/cached container state before granting one weapon. It is
restricted to 27 historically relocated named weapons, including earlier
relocations; it excludes World-Tree Severer, retired Thornstep, Cord,
merchant-only firearms and generic stock.

See [the exact invocation and limits](../docs/WEAPON-FINDABILITY-RECOVERY.md).
No grant runs on load. No whole-container refill or general spawning interface
is added. Absence from known ownership does not establish that a weapon was
never acquired, sold or left elsewhere. The per-save ledger prevents repeated
recovery grants after a normal save/reload; it cannot establish that no older
copy exists in an unloaded area.

## Historical 0.0.105 and 0.0.87 records

The retained records below document earlier publication decisions. Their active
directions, family labels and physical-access claims are superseded by the
current tables. Those audits established blueprint/source identity and counts;
their assertions about base-campaign reachability, visibility and ordinary
interaction were not scene qualification and are withdrawn.

### Historical 0.0.105 publication contract

- Scope: 30 stable item identities: five rare firearms, eighteen named Eastern weapons, six named Elven Branched Spears, and Cord of Stubborn Resolve.
- Result: 30 distinct, deterministic base-campaign `BlueprintLoot` targets across 29 exact areas and zero recurring-vendor rows.
- Transactions remove only stale or duplicate project-owned references, append the intended exact reference once, preserve native and foreign entries and order, validate count one, and restore the exact snapshot if later bootstrap fails.
- The development action `Print all project magic-item location audits` reports item GUID, target GUID, target and area names, current count, all live loot locations, and all live vendor locations without granting or moving items.
- Static blueprint publication affects new campaigns and loot objects not yet materialized from the blueprint. It does not delete, move, or refresh items already instantiated in a save, including owned, stashed, dropped, sold, or previously opened-container items.

### Historical 0.0.105 blueprint audit

Earlier claims of ordinary interaction and campaign accessibility were inferred from blueprint metadata. They were not measured scene/route results. The corrected audit keeps identity/count evidence and withdraws those physical claims. `Retained` means the prior target survived
the audit; `moved` means the old target is now an explicit cleanup target.

| Stage | Item | Exact fixed target GUID and name | Exact area | Audit result |
|---|---|---|---|---|
| Late Act I | Border Sentinel | `e72cdc1e01c1eb144b6c29084dd111fb` `Forest_ChestWithMasterworkWeapons` | `StagLordOldCamp` | moved from the crowded Stag Lord fort to an ordinary weapon chest |
| Late Act I | Paper Lantern | `59cb0ac65b4093440ad341b9a2f372cf` `Forest_BarrikadedChest1` | `StagLordFort` | retained; suitable early named weapon |
| Act II | Boughkeeper | `40db074f21260344b95d0e9919c8e682` `Forest_PoorLoot01` | `CapitalRegionLair01` | moved from a treasure stone to an ordinary regional-lair container |
| Act II | Wayfarer's Oath | `020246502ff864f4aab19e2fc00e63ee` `Forest_chest_close` | `TrollLair_Exterior` | retained; visible Troll Trouble loot |
| Act II | Quiet Current | `a2d14c56093720947a6ca4978c6a5985` `Forest_OldDwarfChest` | `TrollLair_SecondLevel` | moved out of a hidden-room chest |
| Act II | Winter Reed | `7208dc79fd87ca849babf696e62d4e93` `Forest_TrollhoundLairLoot02` | `TrollhoundLair` | moved out of a hidden poor box |
| Act II | Cloud-Cleaver | `2bffac36ed3499f4f9a1e6456e96a0f6` `Forest_LockedLoot01` | `CandlemereTower` | retained; ordinary fixed tower chest |
| Act II | Thornstep | `3322c56f38031eb4983b6f87c95081b7` `Forest_GoodLoot01` | `NorthNarlmarchesRegionLair01` | moved out of a generic cache and the Lonely Barrow cluster |
| Act II | Cord of Stubborn Resolve | `9572baf3952095f41abda1fb25055cce` `RichHuman_treasure_chest_04 (1)` | `CapitalTavern_Indoor` | moved from a temporary square variant to the persistent capital inn |
| Act III | Falling Petal | `df9ac89a7d8533a4e999bd267ae52b65` `Forest_UnhiddenLocked01` | `SilverstepGrotto_Cave` | moved out of a hidden chest |
| Act III | Drawn Horizon | `5e302038ce8b06f418a327d4eeadb51d` `Forest_loot_box_02` | `SilverstepLake_Outdoor` | moved out of a temporary First World area |
| Act III | Moonlit Fork | `165aba6b1a058c4419cf97d4cd6e1cee` `Forest_LootBox#2` | `MonsterLairHodag` | moved from the Candlemere cluster to ordinary monster-lair loot; on 2026-12-10 from the greatclub pile to the body beside it |
| Act IV | Storm Over Stone | `2d95232e6fc0b594bb6e13e3d3ea0dc3` `Forest_Loot01` | `Varnhold` | retained; ordinary fixed Varnhold loot |
| Act IV | Duelist's Rebuttal | `1f0bef6b8e540d644962171dc8810459` `Forest_Container_7_good` | `VarnholdStockade` | retained; separate stockade container |
| Act IV | Foxfire Whisper | `a9bb1f714425c564aadee3cc712fb96a` `Forest_CyclopLootRoot` | `DunswardOutdoor` | moved from an obscure Vordakai cache |
| Act IV | Viper's Reach | `8a850f7758cb77b498621a307445bb1e` `Forest_GoodLoot_withWeaponOrArmor` | `LoneCyclopCave` | moved from an obscure Vordakai cache |
| Act IV | Thunder at the Gate | `399410bf927fb3349bad940394fd9abe` `Barbarians_LootRoot` | `ArmagsTomb` | retained; thematic ordinary loot |
| Act IV | Mountain-Sunder | `462bf0e4476e8c7498b2462219d46d25` `Hills_chest_closed` | `BarbarianMainCamp` | moved off the second Armag's Tomb floor |
| Act V | Empty Sleeve | `c0f1626bb1a0b3b47ad452ce75c7f0e2` `RichHuman_GoodLoot_Locked#1` | `PitaxTown` | moved out of the temporary Rushlight Festival camp |
| Act V | Moonlit Crossing | `b4183a776ad4c0b44acbc04837630a2e` `RichHuman_treasure_chest_02` | `Brineheart` | retained; ordinary fixed Brineheart chest |
| Act V | Unfixed Form | `2e5e8c271f5b1ff4ca42dea4f8d8fb37` `Plains_good_loot_1` | `GlenebonPlains` | moved out of a temporary Pitax horde area |
| Act V | Briar-Crowned Spear | `decb6060ab534294eb6d35510e45d317` `RichHuman_NotHiddenLockedGood` | `BlakemoorHideout` | retained; explicitly non-hidden fixed loot |
| Act V | River King's Measure | `b34367a637010f743815aed5875152bd` `PoorHuman_IrovettiChambers_ChestHuge_Outline (3)` | `IrovettiPalace` | retained; ordinary palace chest |
| Act V | Irovetti's Ovation | `c5adf784c614e4b4c8dc220111f64a54` `RichHuman_ConservatoryLoot` | `IrovettiPalace` | moved from a temporary First World palace variant to a separate ordinary palace chest |
| Late | Night Without Moon | `b3344268950f27f4b840f216959f150e` `FirstWorld_GoodLoot_Trapped_1` | `CastleOfKnives` | retained; independent late-game cache |
| Late | Heaven's Measure | `e3703cd9a6de2f24c80c1505e3c9784f` `FirstWorld_2ndFloorGoodLoot05` | `HouseAtTheEdgeOfTime_2ndFloor` | moved out of a hidden locked chest |
| Late | Watch at World's End | `2df91222314044b4da37b7ee83841873` `FirstWorld_GoodLoot02` | `HouseAtTheEdgeOfTime` | moved out of a very-good hidden chest |
| Final | World-Tree Severer | `7e6448d1d8a7e4f4d9cc340b8f15e732` `RichHuman_Loot_1` | `FinalDungeon` | retained; capstone on the first final-dungeon floor |
| Final | Spear of the First Branch | `13e98ebc52714d34eb8e53f1099110fd` `RichHuman_Loot_5_2lvl` | `FinalDungeon2` | retained; capstone on the second final-dungeon floor |
| Final | The Last Word | `559739642f21aaf40847f4ddcbe3db79` `RichHuman_Loot_2_3lvl` | `FinalDungeon3` | moved away from quest-coupled Castle of Knives loot to the third final-dungeon floor |

The audit moved 18 items and retained 12. Exact-target density is one item per
target. Exact-area density is one except for the two separate Irovetti Palace
chests. Normalized final-sequence density is permitted at three only because the
three capstones are split across `FinalDungeon`, `FinalDungeon2`, and
`FinalDungeon3`. No named item was moved to a vendor or centralized in the
capital.

### Historical 0.0.87 acquisition inventory

All targets below are installed Kingmaker 2.1.7b `Kingmaker.Blueprints.Loot.BlueprintLoot` objects in the base campaign. `Fixed/unique` means an exact area-owned target rather than a random table, artisan reward, dialogue grant, DLC target, broad area hook, or shared generic table. Prices are blueprint gold-piece costs; power is the effective enhancement profile used for chapter placement.

| Item | Item GUID | Type / power / price | Previous deliberate source | Final fixed target GUID and name | Act / area | Target evidence and native contents | Status |
|---|---|---|---|---|---|---|---|
| Paper Lantern | `fbb319cb67ae5657820548791a7a3733` | Katana, +1 flaming, 10,370 | Shared Stag Lord chest with Wayfarer's Oath | `59cb0ac65b4093440ad341b9a2f372cf` `Forest_BarrikadedChest1` | Late Act I, Stag Lord Fort | Fixed/unique base-campaign barricaded chest; native/foreign order retained | moved alone |
| Wayfarer's Oath | `9ac64342cca85f72b0fe81cb6b9c53c0` | Nodachi, +1 cold iron/bespoke, 6,400 | Stag Lord Fort cluster | `020246502ff864f4aab19e2fc00e63ee` `Forest_chest_close` | Act II, Troll Lair exterior | Scroll of Fireball, Dart +1, gold | moved to ordinary fixed Troll Trouble loot |
| Border Sentinel | `c1c7a6746916504ebfdcb2b650a7145b` | Naginata, +1 cold iron, 4,420 | Oleg before Issue 7 | `c8b8159fb695be64883b609a7e77e75d` `PoorHuman_treasure_chest_03` | Late Act I, Stag Lord Fort | Rusty Horseshoe, 12 gold; Issue 7 exact target preserved | unchanged from Issue 7 |
| Quiet Current | `be05a24b1b145e1ea008a4bf42b04c32` | Katana, +2 agile, 18,335 | Questionable Capital backpack | `6abcbbc0a161aa54380808655de92197` `Forest_HiddenRoomChest3` | Act II, Troll Lair second level | Shock Light Crossbow +1, gold | moved to exact hidden fixed chest |
| Winter Reed | `060f933d8912594cbc3da731c4dae7a3` | Nodachi, +2 frost, 18,350 | Capital cluster | `27b9b282c32996842bde77e360b72107` `Forest_HiddenPoor_Box` | Act II, Shrine of Lamashtu | Frost Falchion +1, scrolls and potions | moved to thematic fixed Season of Bloom loot |
| Cloud-Cleaver | `bb863dabbf655059af768723cf6226ba` | Naginata, +2 keen, 18,360 | Lonely Barrow pair | `2bffac36ed3499f4f9a1e6456e96a0f6` `Forest_LockedLoot01` | Act II, Candlemere Tower | Noble Hammer | moved to fixed tower loot |
| Falling Petal | `c56dd11c12355a83b1cd9d833b2e5321` | Katana, +2 agile keen plus premium, 36,335 | Goblin cluster | `5b8346d4fc947624e9f8728fe7a12535` `Forest_HiddenLocked02` | Act III, Silverstep Grotto cave | Graceful End | moved to exact hidden fixed chest |
| Drawn Horizon | `d3f2a227bd335087805eb7225721dc83` | Nodachi, +3 keen, 32,350 | Same Goblin cluster | `040bad335c144784798a580e41b5410f` `Forest_Good_GuardedChest` | Act III, Silverstep Grotto First World | Belt of Physical Perfection +2, cold-iron longsword +1, banded armor | moved alone |
| Storm Over Stone | `a7559dde16945f90aada81ecf9adb97a` | Naginata, +3 shock/thundering, 50,360 | Vordakai six-item cluster | `2d95232e6fc0b594bb6e13e3d3ea0dc3` `Forest_Loot01` | Act IV, Varnhold | Frost Scythe +2 and provisions | moved to fixed Varnhold loot |
| Foxfire Whisper | `c7fc72c801e9506bb0c87e84eee8d313` | Katana, +3 agile ghost touch, 50,335 | Vordakai chest shared with two Eastern weapons, Viper's Reach, and Duelist's Rebuttal | `8caed33ddd19e9447b852672e4b795f5` `Forest_cache` | Act IV, Vordakai Tomb Level 1 | Scroll of Raise Dead, 1,212 gold | moved alone |
| Thunder at the Gate | `d5c7922d57a95025a977dd1ee59cb098` | Nodachi, +3 shock/thundering, 50,350 | Vordakai six-item cluster | `399410bf927fb3349bad940394fd9abe` `Barbarians_LootRoot` | Act IV, Armag's Tomb | Longsword +3 | moved to exact barbarian fixed loot |
| Mountain-Sunder | `5867c9be30e15d3a8a22e0f442959d03` | Naginata, +3 keen plus premium, 52,360 | Vordakai six-item cluster | `1946bfd560469984788d4523e0d2786a` `Barbarians_GoodLootRoot` | Act IV, Armag's Tomb level 2 | Human-bane Morningstar +2 | moved to exact barbarian fixed loot |
| Empty Sleeve | `a576839afc71574eb77203bf390fdf30` | Katana, +4 agile keen, 72,335 | Pitax cluster | `3160ffda16f855747ac22738f55a5c67` `RichHuman_Box10` | Act V, Rushlight Festival camp | Daggers +1 and poison wand | moved to exact fixed festival loot |
| Moonlit Crossing | `457e6f3694405f27999cf46047fafa52` | Nodachi, +4 keen holy plus premium, 106,350 | Pitax cluster | `b4183a776ad4c0b44acbc04837630a2e` `RichHuman_treasure_chest_02` | Act V, Brineheart | Lesser Ring of Balance | moved to exact fixed Brineheart loot |
| Unfixed Form | `f4bed29f193e57f6826dc83a684e65db` | Naginata, +4 keen plus premium, 62,360 | Recurring project merchant row | `db0e9ac023132cf46b49cd034dabf283` `RichHuman_GoodLoot_Locked` | Act V, Pitax Horde | Unbound Blade | moved to fixed loot |
| Night Without Moon | `dc660fcebcc855bfb046336fc78a93ae` | Katana, +5 agile keen speed, 200,335 | Final Dungeon chest shared with two Eastern weapons and First Branch | `b3344268950f27f4b840f216959f150e` `FirstWorld_GoodLoot_Trapped_1` | Late game, Castle of Knives | Chainshirt +5 | moved alone |
| Heaven's Measure | `dc086bdf8af25bceb569c8f5c627f560` | Nodachi, +5 keen brilliant energy, 200,350 | Same Final Dungeon cluster | `2252283386d5fb84b9e41d0187ed6dbc` `FirstWorld_2ndFloorGoodHiddenLockedLoot08` | Late game, House at the Edge of Time 2nd Floor | Speed/Ghost Touch Quarterstaff +4 | moved alone |
| World-Tree Severer | `e6e5cf56d3a259debd2f16a300bff115` | Naginata, +5 holy speed, 200,360 | Same Final Dungeon cluster | `7e6448d1d8a7e4f4d9cc340b8f15e732` `RichHuman_Loot_1` | Final act, Final Dungeon | Greatsword +5 | retained alone |
| Boughkeeper | `4a084b0226e077b58d79e33184018002` | Branched spear, +1, 5,320 | Existing distinct fixed loot | `19c1920cf93076249b5c4f29488851f9` `Forest_PriestGhost_TreasureStoneLoot` | Act II, Big Narlmarches | Phylactery of Positive Channeling | retained alone |
| Thornstep | `676faa5f811d851c9f14204bf864e1ec` | Branched spear, +1, 14,320 | Big Narlmarches pair | `364711342543d814eb95aa98a4c65e58` `Forest_cache_1` | Act II, Lonely Barrow | Lesser Gloves of Dueling | moved to exact fixed cache |
| Moonlit Fork | `403d62f6d3bb415c86939430176e55c0` | Branched spear, +2, 18,340 | Lonely Barrow pair | `8a07f25d4083eb84c943bf95684f8e16` `Forest_Loot01` | Act II, Candlemere Tower | Full Plate +2 | moved to exact tower loot |
| Viper's Reach | `1cfe40563a9b816931bb35e69677ac27` | Branched spear, +3, 70,320 | Vordakai cluster | `53d54ca50fccb8c4d9242904eba04d14` `Forest_cache_1561` | Act IV, Vordakai Tomb Level 2 | Gold, agates, potions, Invisibility, Silver Ring, Jade | moved alone |
| Briar-Crowned Spear | `ee580f43f50a0f0afefaedb3ce7133f3` | Branched spear, +4, 72,320 | Weak Irovetti armory mismatch | `decb6060ab534294eb6d35510e45d317` `RichHuman_NotHiddenLockedGood` | Act V, Blakemoor Hideout | Three strong native magic items | moved to power-appropriate fixed loot |
| Spear of the First Branch | `85c18b96ebee3fdc87eb33da93c8fdf6` | Branched spear, +5, 202,340 | Final Dungeon cluster | `13e98ebc52714d34eb8e53f1099110fd` `RichHuman_Loot_5_2lvl` | Final act, Final Dungeon Level 2 | Amulet of Natural Armor +5, fey-bane cold-iron tongi +4 | moved alone |
| Cord of Stubborn Resolve | `c4b804d9ebf941b4842b0a461a2b6b6d` | Belt, fatigue conversion, 15,000 | Capital Smith recurring vendor stock | `e2add2e7254305b40aa1b9ae60ed2be0` `RichHuman_treasure_chest_2` | Act II, Capital Square Village | Belt of Constitution +2; thematic belt cache | moved to fixed loot |
| Duelist's Rebuttal | `bae89c3abc3240578a6bff69044d2c1b` | Pistol, equivalent +3, 19,300 | Vordakai cluster | `1f0bef6b8e540d644962171dc8810459` `Forest_Container_7_good` | Act IV, Varnhold Stockade | Crimson Counselor, antique cyclops boot, food | moved to fixed Varnhold loot |
| River King's Measure | `a27c86b0d87c423d9ba8a05227bbf1e6` | Musket, equivalent +5, 51,800 | Distinct Pitax fixed loot | `b34367a637010f743815aed5875152bd` `PoorHuman_IrovettiChambers_ChestHuge_Outline (3)` | Act V, Irovetti Palace | Gems, medallion, standard weapons, 632 gold | unchanged |
| Irovetti's Ovation | `caf23b7555cd4524a7622eaa25266ea1` | Blunderbuss, equivalent +5, 52,300 | Puzzle-wrapper uncertainty | `aeba7802ade083841935daf88d4652d3` `RichHuman_GoodLoot` | Act V, Irovetti Palace First World | Calistria Rapier | moved to ordinary fixed loot |
| The Last Word | `0d31f794ba294c1e834af44f918f6721` | Pistol, equivalent +7, 99,300 | Coupled to The End quest item | `3bc451b100283774a9e23699dd869f1a` `FirstWorld_GoodLoot_Locked_2` | Late game, Castle of Knives | Greater Empower metamagic rod | moved to independent fixed capstone cache |
| Watch at World's End | `87c7baaaad504b7f8742f2dfcd79d067` | Musket (historical row formerly mislabeled Rifle), equivalent +7, 99,800 | Distinct late fixed loot | `5a9b9e4b884ae064fa7caa5a13eab065` `FirstWorld_VeryGoodHiddenLoot02` | Late game, House at the Edge of Time | Forewarning Shield | superseded placement; family corrected |

## Qualification evidence

### Historical 0.0.105 qualification (superseded physical claims)

- Immutable guarded-runtime artifact: source-state SHA-256
  `250ED285247113C33B39855609F6125C68652C7C744F06B967DD0EC7CD0981E7`,
  package SHA-256
  `6B6A85BD7642715841A4820B6DB9A443A69C4D9EB578E3C56A6FBC5912BCE8CE`,
  DLL SHA-256
  `2A06D93880E3716E29B30153A7E5B48FC53F6C363D1C1D53A0CB29819FBB457C`,
  MVID `61589b34-b11d-43a2-9d06-f9fac46fcdf3`.
- Complete campaign audit: evidence directory
  `20260828T0237409495792Z-observe-rare-firearm-acquisition`, run ID
  `20260828T0237409652002Z-da91ee23bd11461cb090f401c03dcde3`, PASS,
  25/25 assertions. The live graph contains 30 items on 30 distinct targets
  across 29 exact areas, one active row per item, no vendor rows, and no stale
  copies. The shared discoverability policy returned PASS.
- Focused Cord audit: evidence directory
  `20260828T0240171423403Z-observe-capital-cord-vendor`, run ID
  `20260828T0240171580108Z-c3515522e0db41bfbb6dfe7a482d8271`, PASS,
  4/4 assertions. It proves the exact persistent capital-inn target, count one,
  zero vendor rows, and zero retired Capital Square Village rows.
- Automated gates: repository validation PASS; 1,315/1,315 dependency-free
  domain/reflection tests PASS; clean Release build PASS; build-output,
  SoundBank, and strict standalone package validation PASS.

### Superseded 0.0.88 qualification history

- Pre-change read-only catalog run: `20260820T0827266290275Z-observe-rare-firearm-acquisition`, PASS. It enumerated 436 fixed candidates and established exact area/type/reference evidence before mutation.
- First repaired-candidate run: `20260820T0851451113499Z-5a2a08d9fdc6420d9c8dcef6ed5978eb`, FAIL only because a legacy Smith-table assertion retained its pre-distribution total. Its new `projectMagicDistribution` evidence already showed 30 items, 30 targets, one target row each, and zero vendor rows.
- Qualified campaign audit: evidence directory `20260820T0855347791407Z-observe-rare-firearm-acquisition`, PASS, 25/25 assertions. Exact package SHA-256 `72B2E2CDBA163DB127A1ED9B6F6728EBD7AE9DFE5FCA9E674CBF0BFE7D4A81FD`; DLL SHA-256 `3A76F00E2752DB6A7682BC406DEF59FD4E8CDB65410DE3A81AA84831897B6DD9`.
- Qualified Cord audit: evidence directory `20260820T0859287762363Z-observe-capital-cord-vendor`, PASS. It proves the exact Capital Square Village target, count one, and zero Smith/vendor publication.
- Automated gates: repository validation PASS; 1,160/1,160 dependency-free domain/reflection tests PASS; clean Release build PASS; build-output validation PASS; SoundBank validation PASS; strict standalone package validation PASS.

The runtime graph proves blueprint publication and exact target ownership. Final organic pacing and discoverability remain a consolidated human acceptance judgment; no claim is made that an already materialized merchant or opened container refreshes in an existing save.
