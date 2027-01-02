# Beneath the Stolen Lands vendor support

Version 0.0.66 publishes native `LootItemsPackFixed` entries to four exact,
runtime-observed tables. Missing DLC tables are optional and log
`SKIPPED_OPTIONAL_TABLE_ABSENT` without failing base-game bootstrap.

| Path | Vendor table | GUID |
|---|---|---|
| Standalone | `RogueLike_NPCVendorTable` | `a6bae621a7bd96b4fb3c1511cd2f9fac` |
| Standalone | `RogueLike_DragonVendorTable` | `08e090bb2038e3d47be56d8752d5dcaf` |
| Campaign | `DLC3_VendorFirstTable` | `45f027c06962df249b8c014a4b4e95e3` |
| Campaign | `DLC3_VendorSecondTable` | `420f1da6c2523f64eba810b9b484f60f` |

The standalone (roguelike) Honest Guy table receives one mundane and one +1
Pistol, Musket, and Blunderbuss plus module-enabled permanent Eastern weapons
and Elven Branched Spears. The campaign Tenebrous Depths Honest Guy table
receives only the +1 Blunderbuss and the module-enabled +1 cold iron Elven
Branched Spear (owner request, 2026-12-13: firearms and the other mod weapons
are out of place in the main campaign). Each Xelliren table receives 200 Black Powder, 200 Lead Balls, 200 Paper
Cartridges, and one reusable Gunsmith's Kit; the retired consumable Firearm
Repair Kit and Firearm Overhaul Kit are no longer offered, and previously
injected copies are removed. Wrong-owner
project rows are removed by exact item reference. Native and foreign rows retain
their relative order while project rows are inserted by stable item type/name;
publication is idempotent and rollback restores the exact original arrays.

The standalone Honest Guy table also receives one plain and one +1 of the
double-barreled pistol and musket. The campaign table does not.

Blueprint publication only fixes future stock generation. Inventories that an
earlier version already materialized into a saved merchant are swept separately:
`RetiredKitVendorStockCleanup` removes the two exact retired item identities
from a vendor's own inventory every time trading begins, idempotently, without
touching unrelated merchandise, replenishing purchased stock, or removing
player-owned legacy kits.

The split applies to static blueprint tables and therefore to new or
not-yet-materialized merchant stock. Already materialized old-save inventories
are not broadly mutated or claimed to refresh. For the 2026-12-13 campaign Honest
Guy reduction the owner chose native reconciliation: unlike the LIM-01 retired
tables, `DLC3_VendorFirstTable` is not protected by `RetiredVendorHistoryPatch`,
so on the first shop access after load the engine's known-item diff subtracts each
removed row's previously published quantity (one copy per item) from his saved
stock. One unsold copy disappears; if he holds three matching copies (for example
after the party sold two back), two remain. A table with no saved stock history is
not reconciled, so nothing is removed there. Items the party holds are never
touched.

Guarded table observation establishes blueprint publication only. Actual shop
visibility and purchase remain on the consolidated human checklist.
