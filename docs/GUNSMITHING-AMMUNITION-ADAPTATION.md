# Gunsmithing ammunition adaptation

`Craft Basic Firearm Ammunition` is granted by Gunsmithing. A conscious, able
character outside combat may use it once per rest while the shared inventory
contains a non-consumable Gunsmith's Kit. It is a free, instantaneous action
(the implementation in `GunsmithingCraftingBlueprints`; an earlier revision of
this note described one uninterrupted minute, which the code does not do).

Successful completion atomically spends 22 gp—10% of the ordinary combined
purchase value rounded conservatively—and grants 20 Black Powder Charges and
20 Lead Balls. Failed gold or inventory completion rolls back the transaction.
The persisted entitlement is cleared by native rest application. Basic project
ammunition has zero resale value, preventing conversion of crafted batches into
profit.

`Craft Paper Cartridges` uses the same shared entitlement. It atomically spends
24 gp (10% of the 240 gp retail value) for 20 Paper Cartridges. Native
Gunsmithing and the scoped CMI route use this same positive, discounted rule;
insufficient gold leaves money, inventory, and the entitlement unchanged.

## Alchemical cartridges (Gun Chemist mission)

Gunsmithing also grants `Craft Flare Cartridges` (20 gp for 20 Flare
Cartridges, reference value 10 gp each) and `Craft Dragon's Breath Cartridges`
(80 gp for 20, reference value 40 gp each), with the same rule: free,
instantaneous, outside combat, with the shared Gunsmith's Kit, and the same one
batch per crafter per rest across all four recipes (`KMG.Gunsmithing.CraftedThisRest`).
A second party crafter has a separate allowance; rest restores only the
allowance. Execution also requires a conscious, able, player-controlled party
member, so neither an NPC nor the AI can invoke it.

These two cartridges are craft-only. No vendor, restock, shared table, capital
shop, Beneath the Stolen Lands vendor, loot, reward or starting grant contains
them, and they cannot be sold, so no merchant row or buyback is ever created.
They weigh nothing and have no resale value. Craft Magic Items registration is
not extended for them.

No firearm crafting system is introduced by these recipes.
