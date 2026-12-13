# Elven Branched Spear placement manifest

## Regional stock withdrawn, 2026-11-12 (unreleased, branch `codex/regional-vendor-melee-withdrawal`)

The Dire Narlmarches village trader (`DireNarlmarchesVillageVendorTable` / `f072a8f6889b5f345b7f4e7c74cb3e4c`)
and the Pitax trader (`PitaxTownVendorTable` / `e5ab1fccf37c55f41a20a80c6ba6a460`) no longer stock any generic
spear. Each loses six rows: ordinary, masterwork, cold iron, masterwork cold iron, +1 and +1 cold iron. Both
tables stay publication targets with empty desired stock, so stale project-owned rows are still removed.
Current generic spear stock:
- Oleg: ordinary and masterwork.
- The installed standalone (roguelike) BTSL Honest Guy table: all six.
- The campaign Tenebrous Depths Honest Guy: the +1 cold iron spear only (since 2026-12-13).
- The capital, the two regional traders and Xelliren: none.

Generic cold iron and +1 spears therefore have no base-campaign merchant. The +1 to +5 capital progression
exists only through the optional Better Vendors integration. Existing saves rely on native
`SharedVendorTables.GetTable` reconciliation, with the same limits as for Oleg. See the
[acquisition inventory](../planning/PROJECT-MAGIC-ITEM-ACQUISITION-INVENTORY.md). Not observed natively.

## Owner playtest repair, 2026-11-11 (unreleased, branch `codex/gunslinger-playtest-repairs`)

**Five active named placements.** Thornstep's Riverine Rise placement is retired, with no replacement, because
the owner considers it redundant with Boughkeeper. Its identities stay registered for owned copies.
`Forest_GoodLoot01` / `3322c56f38031eb4983b6f87c95081b7` (`NorthNarlmarchesRegionLair01`) is now an exact
project cleanup target. Boughkeeper and the other four placements are unchanged.

**Oleg stocks only the mundane and masterwork spears.** The two cold iron variants leave
`C11_OlegVendorTable`, which both `OTP_Oleg` and `OTP_Oleg_FirstVisit` reference. Every other vendor row is
unchanged. Generic cold iron was then first purchasable from the Dire Narlmarches village trader, Pitax
or BTSL Honest Guy, not in Act I. Since 2026-11-12 only BTSL Honest Guy remains (above).

**Existing saves.**
- **Oleg.** The native 2.1.7b known-item reconciliation (`SharedVendorTables.GetTable`) removes Oleg's
  already generated, unsold stocked copies. It never replenishes stock. A copy sold back after the stocked one
  was bought is also decremented.
- **Thornstep.** `RetiredLootReconciliationPatch` removes only an untouched generated Thornstep from its exact
  former container (persisted `ItemEntity.Time` still zero). It retains any copy the party has held, and the
  native blueprint decrement is suppressed.

Neither path touches player inventories. This was not natively
observed on this branch. The 0.0.143 text below describes the former six-placement contract.

## Current 0.0.143 contract

The six named spear assignments remain unchanged from 0.0.142. See the complete
[player location table and exact native targets](../planning/PROJECT-MAGIC-ITEM-ACQUISITION-INVENTORY.md):
Boughkeeper in Old Mesa (Act II), Thornstep in Riverine Rise (Act II), Moonlit Fork
in Hodag Lair, Viper's Reach in Saint Galvan's Gullet (Act IV), Briar-Crowned Spear
in Blakemoor's Hideout (Act V), and Spear of the First Branch in the Ravaged Capital
central passage (Final chapter). There is one intended container per spear.

Optional map discovery is allowed and documented separately from concealment
of a container. Blakemoor's Middle of Nowhere route is demanding: references
describe Perception 45 map discovery or Blutmond's optional inn lead, plus a
door/key route. The chest has Charlatan's Locket, Robe of False Death and Bindings
of the Prince. `NotHidden` in its blueprint name is not scene/route proof.
Its actual 2.1.7b exterior approach, offered Trickery 35 check and native
success-cue transfer passed, followed by interior walking, chest lock, pickup,
revisit and fresh-process reload. Optional map discovery and the Blutmond lead
remain reference evidence. The other spear gates are recorded individually in
the qualification report; no name or loot-table resolution implies a route PASS.

Generic vendor stock is now the ordinary and masterwork spear at Oleg (cold iron
removed 2026-11-11), zero mod-owned generic spear rows at the capital under
Model D and at the Dire Narlmarches village/Pitax traders (withdrawn 2026-11-12),
six generic versions on the installed standalone Honest Guy BTSL table, only the +1 cold iron spear on the campaign Honest
Guy table (since 2026-12-13), and none at Xelliren. Native replenishment is not guaranteed; no
named spear is sold in ordinary recurring stock or created from a crafting base.

Transactions append one mod-owned row after normalization while preserving
native and foreign entries. With module OFF commerce/loot additions are
suppressed but existing item identities remain registered. Earlier moves are
eligible for explicitly selected [old-save recovery](WEAPON-FINDABILITY-RECOVERY.md);
there is no automatic refill. Blueprint, scene, route, pickup, revisit and
save/reload results remain separate in [qualification](WEAPON-FINDABILITY-QUALIFICATION.md).

Earlier merchant directions and physical claims below are superseded history.

## Historical publication records (superseded directions)


This manifest records the exact base-game blueprint contracts used by the
default-on `elven-branched-spears` module. Publication appends one count-one
fixed entry per listed item after removing only stale entries owned by this
feature. It never replaces unrelated vendor or container contents. Repeated
cache initialization normalizes to one entry, and rollback restores the exact
pre-publication arrays if no foreign mutation intervened.

## Vendor stock

| Chapter | Vendor/table | Exact identity | Items | Quantity and replenishment | Reachability evidence |
|---|---|---|---|---|---|
| Act I | Oleg | `C11_OlegVendorTable` / `f720440559fc00949900bfa1575196ac` | mundane, masterwork (cold iron and masterwork cold iron removed 2026-11-11) | one fixed vendor-table entry each; native merchant restock semantics | guarded `observe-vendor-table-contracts` found direct refs from `OTP_Oleg` and `OTP_Oleg_FirstVisit` |
| Act II onward | Capital blacksmith | `SmithVendorTable` / `7de959347266092448d8a72089ef9778` | all six generic versions | one each; native restock semantics | guarded observer found direct refs from `CapitalOwlbearAttack_Blacksmith` and `VerdelBlacksmith` |
| later fallback | Dire Narlmarches village trader | `DireNarlmarchesVillageVendorTable` / `f072a8f6889b5f345b7f4e7c74cb3e4c` | none since 2026-11-12 (formerly all six generic versions) | exact project-owned stale spear cleanup; unrelated rows retained | guarded observer found direct ref from `DireNarlmarchesVillageTrader` |
| Act V | Pitax specialist trader | `PitaxTownVendorTable` / `e5ab1fccf37c55f41a20a80c6ba6a460` | none since 2026-11-12 (formerly all six generic versions) | exact project-owned stale spear cleanup; unrelated rows retained | guarded observer found direct ref from `PitaxTown_Trader` |
| BTSL standalone | Honest Guy weapons merchant | `RogueLike_NPCVendorTable` / `a6bae621a7bd96b4fb3c1511cd2f9fac` | all six generic versions | one fixed catalog entry each; native standalone vendor refresh semantics | installed table and `DungeonVendorItemsComponent` verified; guarded observer found six singular spear rows |
| BTSL standalone | Xelliren/Dragon support merchant | `RogueLike_DragonVendorTable` / `08e090bb2038e3d47be56d8752d5dcaf` | none | exact project-owned stale spear cleanup; unrelated rows retained | installed table and `DungeonVendorItemsComponent` verified |
| BTSL campaign | Honest Guy weapons merchant | `DLC3_VendorFirstTable` / `45f027c06962df249b8c014a4b4e95e3` | +1 cold iron only since 2026-12-13 (formerly all six generic versions) | one fixed catalog entry; other project-owned spear rows removed; existing saves left to native known-item reconciliation (owner decision) | exact installed campaign table verified; the six-row guarded observation predates the 2026-12-13 reduction |
| BTSL campaign | Xelliren support merchant | `DLC3_VendorSecondTable` / `420f1da6c2523f64eba810b9b484f60f` | none | exact project-owned stale spear cleanup; unrelated rows retained | exact installed campaign table verified |

The inexpensive weapon is therefore available in Act I. Since 2026-11-11 generic
cold iron is no longer an Act I Oleg purchase, and since 2026-11-12 it is no longer
at the regional traders either (BTSL Honest Guy only); previously it was available before the main fey escalation, and masterwork cold iron is available no
later than the capital, and the +1 cold-iron version has two continuing
purchase paths. Vendor rows are append/normalize operations, not replacements.

The BTSL tables expose fixed catalog rows rather than per-item depth fields, so
publication follows the installed merchant architecture instead of inventing a
custom tier system. The rows use each item blueprint's normal price. No generic
+2 spear exists, and no campaign-unique named spear is added to ordinary BTSL
stock. If the DLC tables are absent, they are skipped without failing the base
campaign; when installed, each table is validated by exact name and GUID.

## Fixed named loot

| Item | Chapter | Area/container | Exact blueprint identity | Quantity | Placement role |
|---|---|---|---|---|---|
| Boughkeeper | late Act I | `StagLordFort` / `Forest_BarrikadedChest1` | `59cb0ac65b4093440ad341b9a2f372cf` | 1 | main-path fort reward; append beside the native +1 glaive |
| Moonlit Fork | Act II | `CandlemereTower` / `Forest_Loot01` | `8a07f25d4083eb84c943bf95684f8e16` | 1 | fixed tower loot beside Full Plate +2 |
| Viper's Reach | Act IV | `VordakaiTombLevel2` / `Forest_cache_1561` | `53d54ca50fccb8c4d9242904eba04d14` | 1 | exact fixed tomb cache; no other project unique in the object |
| Spear of the First Branch | final act | `FinalDungeon` / `RichHuman_Loot_1` | `7e6448d1d8a7e4f4d9cc340b8f15e732` | 1 | early final-dungeon martial cache; append beside the native +5 greatsword |

The fixed rows are non-replenishing count-one additions. Thornstep and
Briar-Crowned are fixed loot, so the named progression is not
entirely missable or concentrated on one vendor.

## Module and save behavior

With the module ON, the four campaign vendor tables, both installed Honest Guy
tables, both Xelliren stale-row cleanup targets, and six containers are normalized.
With the module OFF, no vendor or fixed-loot publication occurs. All item and
effect blueprints remain registered under every module profile, so an existing
owner, selected feat, or saved item identity remains valid. Module settings are
immutable during a process; a change takes effect after restart.

## Evidence

The exact targets came from save-free guarded runtime observers. The expanded
campaign inventory passed at
`runtime-evidence/20260813T2305410957646Z-observe-elven-branched-spear-contracts`.
Vendor identities came from
`runtime-evidence/20260808T1739377557378Z-observe-vendor-table-contracts`.
These observations enumerate installed blueprint references and do not select,
load, or mutate a save.

The first-playtest BTSL publication passed guarded run
`runtime-evidence/20260814T0454174378820Z-observe-vendor-table-contracts`:
all four exact BTSL tables resolved, all 24 expected spear rows were singular,
all native rows remained, and the existing 48 firearm rows remained. Focused
module-ON and module-OFF runs
`20260814T0457017452463Z-observe-feature-module-settings` and
`20260814T0459247497589Z-observe-feature-module-settings` passed and restored
the settings file byte-for-byte (SHA-256
`dc76b429302838c52895d1901ac7488bc58e9d18a01b8e584968497cdb30c50c`).

## Issue 12 distribution supersession

The six named branched spears now use six distinct fixed base-campaign loot targets. Thornstep and Briar-Crowned Spear were removed from recurring merchant stock; generic branched-spear commerce and BTSL publication are unchanged. Old Goblin, Vordakai, and Final Dungeon clustered rows are removed by exact project-owned reference only. The authoritative inventory is `planning/PROJECT-MAGIC-ITEM-ACQUISITION-INVENTORY.md`.

Guarded runtime `20260820T0855347791407Z-observe-rare-firearm-acquisition` passed with all six named spears at one intended target and zero vendor/stale rows.
