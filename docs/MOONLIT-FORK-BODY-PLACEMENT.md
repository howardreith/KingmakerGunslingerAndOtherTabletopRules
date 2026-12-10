# Moonlit Fork: Hodag Lair body placement

Owner request of 2026-12-10. In the Hodag Lair, the Moonlit Fork was in the same
treasure pile as the greatclub lying beside the dead adventurer's hand. The body
itself is a separate pile. A spear in the club's own pile made no sense. The Fork
now lies on the body.

## Native evidence (installed 2.1.7b, offline)

The installed `Kingmaker_Data` was read without launching the game.

| Scene object (`level280`, `MonsterLairHodag_Mechanics`) | Position | Loot table | Native rows |
|---|---|---|---|
| `LootPoor/TH_GreatclubBarbarianMagic` (entity `cea2e12b-eda3-415d-8d2d-18d0f65c0497`) | (3.53, -0.90, -6.30) | `2aa7aa5c2df96b143bd2fc62a8547c9c` `Forest_TH_GreatclubBarbarianMagic` | Greatclub +2 |
| `LootBox/BanditCorpse_4` (the body) | (2.06, -0.92, -6.81), 1.5 m from the club | `165aba6b1a058c4419cf97d4cd6e1cee` `Forest_LootBox#2` | Shield of Faith potion ×2, Heavy Shield, Chainmail, Gold Ring, 172 gold |

- **Other tables of the area.** The other `MonsterLairHodag` loot tables are `Forest_LootPoor`, a box by the broken cart about 10 m away, and the hidden fey branch, herbs, moss and the cooking box. None of them is the body.
- **Unused variants.** `Forest_LootBox` and `Forest_LootBox#1` are variants that carry an extra mace. No scene object references them.
- **Reader check.** The reader reproduces the club pile's row from the archived 2.1.4 contract exactly (`GreatclubPlus2:1`).

## Change

- **Active placement.** `ElvenBranchedSpearCampaignBlueprints` publishes the Fork on `Forest_LootBox#2`, in the same area.
- **Former pile.** The greatclub pile joins `CleanupLoot`.
- **Old-save record.** `RelocatedSources` records the former pile and its scene entity, for older saves.
- **Contracts and routes.** The runtime native-reference contract and the weapon route map now name the body. The body's native rows were read from the installed 2.1.7b game, not from the 2.1.4 archive, and are marked so.
- **Unchanged.** Item identity, economy, effects and every other placement stay as they were.

## Older saves

Native `LootPersistentData.UpdateLoot` runs on every area load and compares each container's saved known-item counts with the current blueprint. It removes withdrawn rows by blueprint and adds new rows. A plain move would therefore cause two problems in a save that already generated the lair:

- The Fork the player put back in the pile would be deleted.
- A second Fork would appear on the body after the player had already taken the first.

`RelocatedLootReconciliationPatch` (a prefix on `LootComponent.OnDataSetted`, with the same IL pins as `RetiredLootReconciliationPatch`) applies `RelocatedLootReconciliationPolicy`:

| Save state | Result |
|---|---|
| Lair first generated under this version | The Fork is on the body only. |
| Lair generated earlier, Fork still in the club pile | The Fork stays in the pile; the body gets none. |
| Lair generated earlier, Fork already taken | No second Fork appears anywhere. |
| Lair generated before the Fork was placed in Hodag Lair (pile never issued it) | The engine adds one Fork to the body. |
| No saved history (pre-history save) | Unchanged; the engine skips reconciliation. |
| Former pile's history unreadable | No Fork is added (no duplicate); the failure is logged. |

The new target decides by reading the former pile's saved history from the loaded area state, using the pile's stable scene entity id, so either load order gives the same result. Every decision is idempotent.

## Verification

- **Focused gate.** `scripts/Invoke-KmgGate.ps1 -Filter 'relocated-loot;retired-loot;model-d.RegionalSpearsAndNamedLootUnchanged;elven-branched-spear.campaign-publication;elven-branched-spear.btsl-publication;acquisition.'`:
  - production compilation PASS (53.9 s);
  - 26 selected tests PASS, including six new `relocated-loot.*` cases. They model the native diff in both container orders, with control cases showing the unprotected native duplicate and deletion.
- **Full domain suite.** Run unfiltered from the built test executable: 3,360 tests, 0 failures, 1 not applicable (no bound production DLL).
- **Hash pin.** `ModelDVendorTests.RegionalSpearsAndNamedLootUnchanged` pins this file's hash; it was refreshed for this owner-requested change.

## Deferred (not claimed)

No game was launched. These native checks remain open:

1. Fresh lair, observed natively: the Fork is on the body, the club pile holds only Greatclub +2, and the Fork can be picked up, survives a revisit and a reload.
2. The reconciliation, observed natively on a save that already generated the lair, for three states: the Fork untouched in the pile, the Fork taken, and a pre-placement history.

The v0.0.143 runtime qualification record (`validation/weapon-findability-runtime-qualification.json`) is historical. It still describes the former pile and is not rewritten. Its PASS gates do not apply to the new target.
