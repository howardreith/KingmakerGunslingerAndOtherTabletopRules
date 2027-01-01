# Craft Magic Items compatibility: evidence

Mission: [CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md](missions/CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md).
Base: `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222). v0.0.223 (`2b7528ee5`) is merged in; it changes nothing in the crafting support.

Status, 2026-12-31: **open**. Independent review round 1 (candidate `1ffe92869`) requires changes in the product, the tests, this record
and the player guidance: findings R1-F1 to R1-F17. The results below belong to `f562201c1` and are not a qualification.

Profiles: **S** Supplement 2.0 with Call of the Wild. **O** original Craft Magic
Items 2.1.0. **T** neither. **X** Supplement 1.2.1 Test Copy.

The Supplement 2.0 archive (Nexus mod 374, file 2984, 167830 bytes, SHA-256
`3d1343ffa8d3cea653fdb8f8f2a4992141514e3f348621400910826f171abdb9`) is the one the
mission names. It holds 20 files. Its mod ID is `CraftMagicItemsSupplement` and its own
version number is 1.2.0. X was not available.

## The six operations in both crafting mods

Read from decompiled private copies of both mods (source analysis, not gameplay). `CraftItem`, which hands over
every result, is the same in O and S. Work over time follows the same steps in both.

| Operation | Selected item | Result | Kept from the source | Generated ID | Payment | Project | Replacement | Saved as |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Create (O, S) | None | New entity | Nothing | New type and qualities, or the plain base item | Gold and spell materials, before the result is built | None at once; otherwise one creation project | Added to the inventory | The generated ID on the item |
| Upgrade (O, S) | The chosen entity. An item already under upgrade is listed as its pending result. | New entity of a copied blueprint | Nothing by itself; this mod carries the round, condition, origin and live infusion | Same root, new quality list, earlier fields kept | As above, before `CraftItem` or the project | Held by entity in the crafter's timer component and in the mod's own index | Source removed from inventory or stash; result put in the same slot, or in the same place in the bag | ID on the item; timer component on the crafter with source, result, progress and paid gold |
| Transmute Appearance (S) | The chosen entity | New entity of a copied blueprint | Charges and count; the rest as for an upgrade | Source ID with a `visual` field for the donor | None | None, always at once | `CraftItem`, as for an upgrade | ID on the item |
| Reforge (S) | The chosen entity | New entity of the target type | Name, description, abilities and the qualities passed on; no charges or count | Target root with the qualities passed on | After the blueprint is built, before the entity is created | None, always at once | `CraftItem`, as for an upgrade | ID on the item |
| Timed completion (O, S) | The project's source. If it is in neither bag nor stash, the first item of the same blueprint, stash first. | The result built when the project was paid | As for an upgrade | Set when the project was paid | Nothing more | Removed after `CraftItem` returns, whether or not it delivered | `CraftItem` | Project gone, ID on the item |
| Cancellation (O, S) | The project | None | The source was never taken | None | Paid gold and materials returned | Removed from the component and the index; a project that upgrades its result is cancelled too | None | Project gone |

What follows from it: payment comes before delivery, a project is dropped after a call that returns nothing, and a
missing source is replaced by blueprint. These are the three points this mod guards, in both crafting mods.

## Expected results, written before the native runs

Sessions `crafted-weapons` (O) and `crafted-weapons-cotw` (O with Call of the
Wild and Favored Class), under `scripts/compatibility/loader-compat/sessions/`.
Each makes its copies with the crafting mod's own blueprint builder, `CraftItem`
and `WorkOnProjects`. Neither presses the crafting mod's menu buttons.

| Rows | Expected |
| --- | --- |
| C05, C07 | The copy gives the same bonus as the original. The Moonlit Crossing armor bonus stops in two hands; its damage bonus is +2 in two hands only. |
| C06, C23 | An ordinary hit gives nothing. A confirmed critical hit (Falling Petal) or an opportunity hit (Boughkeeper) with the copy gives +1 AC. |
| C08 | Cleave against four neighbors hurts two with a greatsword and three with Mountain-Sunder or its copy. Force damage applies once per round, only with Power Attack. |
| C10, C12 | Pistol: create and upgrade. Advanced Rifle: upgrade only. Advanced Revolver: neither. |
| C13, C26 | Round, condition token and live infusion move with the same deadline. An expired infusion is dropped and its round kept. |
| C16 | A refused transfer keeps the firearm and the project; cancelling returns the exact price. A failed instant craft returns the exact price. |
| C17 | After a fresh process the copies still work, and a project for the second of two identical stashed pistols finishes with that pistol. |
| C24 | With the original away, its twin stays untouched, the project is kept and no waiting days are owed. It finishes once the original returns. |
| C09 | A sheathed copy and an upgraded look-alike of the same type give nothing. The original and its copy together give the bonus once. The bonus is right after each kind of polymorph form. |
| C18 | A copy upgraded once or twice counts as owned in the bag, the stash and a weapon set. An unrelated copy does not. |
| C27 | Fighter firearm training gives +1 attack to a pistol and its copy and nothing to an upgraded crossbow. |

Added later, before the session that first ran them (script `craftedLifecycle`):

| Rows | Expected |
| --- | --- |
| C13 | A battered pistol keeps its owner and its fixed scrap price through two upgrades; a sound copy sells for more. A natural 1 breaks the copy. Upgrading it while Broken leaves it Broken. The reload ability loads it for one powder and one ball, and it fires. Out of combat, the repair ability returns a Broken copy to Normal, as it does an ordinary pistol (script `craftedRepair`); after a fresh load the copy is still repaired and keeps its added quality. |
| C12 | A natural 1 does not break a Reliable copy. Against Blur, a forced low concealment roll stops a plain copy and not a Seeking one. |
| C06, C23 | The bonus earned with the copy is gone seven seconds later, with the copy still held. |
| C25 | A pistol with a Flare cartridge and a blunderbuss with a Dragon's Breath cartridge keep that cartridge and a paid infusion through an upgrade. |
| C27 | The training also gives +1 damage to the pistol and its copy. The katana copy has the attack and damage of the original in both grips, 4 lower attack in one hand for a Fighter. |
| C19 | A longsword, a mail shirt, a shield, a Black Tentacles scroll and a Magic Missile scroll are made as the crafting mod makes them. |

### Supplement 2.0, written before its first native run

Sessions `supplement-weapons`, `supplement-menu` and `supplement-switch`. The first repeats
every check above with the Supplement and Call of the Wild. The expectations above apply
unchanged. New looks and new types are ordered in the Supplement's own window: the test picks
the entries and presses the button on real drawing passes; only the mouse is replaced.

| Rows | Expected |
| --- | --- |
| C01 | The staged folder is the complete recorded distribution. One active provider with the recorded file, module ID and folder. The original mod is not present. |
| C02 | The bridge accepts the provider, publishes the same catalog as with O and completes the crafting menu. |
| C14 | A gun is offered only looks of its own type, and a crossbow none of a gun. The new look is free, uses the donor's model and picture, and changes nothing else: type, price, name, enchantments, round, infusion, condition and owner. Held and in an attack, exactly one weapon is drawn, with the new look; also after a restart. |
| C15 | Reforging costs the plain price of the new type and follows that type. Gun to gun keeps round, infusion, condition and owner. Declined before payment: a cartridge the new gun cannot fire; a loaded, damaged or battered gun into another kind of weapon. An empty, sound gun may become another weapon. A new gun is empty and sound. Reliable is left off anything but a gun and Seeking off a melee weapon, and the preview says so. No named weapon, Advanced Rifle or Advanced Revolver is offered as a new type. |
| C05-C08, C23 | Each named weapon keeps its ability after upgrade and new look, and after upgrade, new look, new type and another upgrade. A Moonlit Crossing longsword has no one-handed katana penalty. |
| C16 | A reforge that fails after payment returns the price, keeps the source and reports no success. |
| C17 | A reforged katana in a weapon set, a new look in the stash, a loaded pistol with a new look and an unfinished upgrade of a reforged katana survive a restart, and the upgrade finishes. |
| C18 | Every such copy counts as owned in bag, stash and weapon set. A recorded recovery stays recorded. |
| C20 | Bulk removal: what it pays and removes is recorded, not judged. Items it did not make stay, and the recovery record stays. A save from O is read with S and its weapons and project are checked. |

Changed after the first run (`20261231T140635Z`, FAIL), before the next one:

- The elven branched spear's own rule is left off, and the new text no longer claims it. The first run showed a Boughkeeper longspear that still promised Weapon Finesse and the +2.
- A crossbow is not offered the look of the hidden pistol-whip item. The first run listed it as "Pistol".
- The one-handed katana penalty is read from the attack roll with a shield in the other hand. The old check held a dagger there and measured the two-weapon penalty instead, also in the O sessions of `910f85a18`. Its expected number, 4, stays.

Added before the sessions that first ran them:

| Rows | Expected |
| --- | --- |
| C02, C04 | Switched off in a running game, the crafting mod loses this mod's entries. Switched on again, it has all of them, twice in a row, and an owned katana can be upgraded. |
| C17 | A save written by released v0.0.222 with O, read by this version with O and with S: the copies are present and give their bonuses, the project of the second stashed pistol finishes with that pistol, and the repaired pistol is still repaired. One expected finding: v0.0.222 dropped the paid infusion during the upgrade, so it is missing. |

### After review round 1, written before the sessions that first ran them

Sessions `crafted-failures` and `supplement-failures` make paid work fail. `crafted-operations` and `supplement-operations`
work the crafting mod's own window from the first choice to delivery. `supplement-neighbors`, `supplement-modules` and
`no-crafting-mod` are the controls. Every other session above is repeated for the corrected product.

| Rows | Expected |
| --- | --- |
| C16 | When a firearm's paid craft, upgrade or conversion fails before delivery, gold and materials are back exactly, the source is as it was and in its place, and no success is reported. When only something after delivery fails, the delivered item stays, is paid for once and is reported once. An ordinary longsword keeps the crafting mod's own behavior. |
| C16, C24 | A project whose firearm is out of reach, or whose record is unclear, waits without owed days, names the reason and can be cancelled for the exact price. Another project of the same crafter goes on. |
| C17 | Changed: a project that v0.0.222 saved for a firearm in the stash now waits, with the exact price refundable, and finishes once that firearm is back in the party's inventory. |
| C04 | A provider that is switched off before the start, or whose contents or window changed, gets no half-finished support. What this mod did not add is not taken out. |
| C10, C11, C12, C16 | From the window: a pistol, a batch of ammunition, Reliable and another quality, each at once and by rest, cost what the window says and arrive once. Scrolls and a wand of this mod's spells can be made. The Supplement also offers its own Archery Expertise. |
| C13, C24 | Of two pistols, only the chosen one is replaced, in the right place, also when hands or the off-hand choice change between order and delivery. The other keeps its round and its condition. Each then fires and reloads by itself. A battered copy counts one condition worse in other hands. The same after a restart. |
| C25, C26 | An infusion that a level 12 Gun Chemist paid for, in each gun, with Flare, lead and Dragon's Breath, with and without Blinding Bomb and a bomb ring, is the same record with the same deadline after an upgrade at once, by work, a new look and a new type. A hit, a miss and a misfire each spend it once, with the same outcome as the untouched gun. A record of the oldest format is kept. An infusion that runs out first or meanwhile is gone and its round stays. No recipe or resale for the two cartridges. |
| C05-C08, C23 | Original, copy and a second copy each earn the bonus alone, with a wielder of their own. A miss and an ordinary hit earn nothing. Gone with another weapon or weapon set, back with the weapon, over after its round. Moonlit Crossing: +2 damage in two hands from its own feature, 0 in one; +1 AC also beside a wakizashi. Cleave with Greater Cleave still reaches every neighbor and no more. Force damage is one packet of 1 to 6, once a round and again in the next. |
| C09 | Definitions and an untouched twin do not change. The bonus is off while a form puts the weapon away and back after it, also for a new look and a reforged copy. Unfixed Form, the Heirloom traits and an upgraded longspear behave like their originals. |
| C14, C17 | After a restart the saved pistol and katana have exactly the donor's model and picture in the bag, in the hand and in an attack, one model at a time, and their own dice, critical range and qualities. |
| C15, C27 | A converted weapon has the damage, reach, hands, critical range, proficiency and firing rights of a weapon that was always of that type, and its attack works the same. A gun made from a blade is empty. Fighter training follows the new type. |
| C18, C20 | Moonlit Fork, taken, upgraded and lost, kept or put back, is never placed a second time in either Hodag Lair chest, and a copy put back stays. After bulk removal, what still points at a removed item is recorded. |
| C12, C25 | The tooltip shows none of the three internal marks and every real quality. |
| C03, C19 | T: the named weapons work and no crafting support exists. S: with Gunslinger, Eastern Weapons or Elven Branched Spears off, only that module's new items are missing. |

Changed after the first run of these sessions (candidate `2f49abfd6`, all FAIL), before the next one:

- C16, product: if putting the source back fails as well, for example because the bag refuses it, the source is now put back
  directly. The first run showed the message "unchanged" while the source was gone. The attempt to put it back no longer writes "received" lines to the combat log.
- C13, C24: a pistol in a hand that is locked when its paid work ends is replaced in that hand. The test had expected the
  project to wait. The crafting mod never checks locks at delivery, and the copy arrived in the right hand with the right condition.
- C25: one infused shot a round is this mod's own rule, so the test now lets a round pass between two infused shots.
- C10-C12: when an order adds a project, the crafting mod's window draws one more line in the middle of a pass. Unity stops
  that pass and the crafting mod logs it, for a player's click too. The test records it and no longer calls it a failure.
- C27 with reforged guns: guns that the crafting mod made are counted with the gun they copy.
- C08 without a crafting mod: the shape-change check left enemies without a body behind, and Cleave failed on them. They are now removed completely.
- Gun Chemist, paired bombs: the target may fail or make its save, so the message may name the flash or the save.

A balance point for the owner: the Supplement lets a gun become any other weapon and back for
the plain price of the new type. This change keeps that rule.

Changed after `53086957849` (laptop, `crafted-operations`, test-failed, 4 of 5) and `20270101T044012Z` (DATA, `supplement-operations`,
FAIL, 5 of 6), both candidate `7af94fca6`, before the next ones:

- The paid infusion check fires Dragon's Breath as its cone. It had ordered an attack, which a gun with that round never makes, so the
  untouched gun did not fire either.
- The target fails every save. A Flare round dazzled it beside one gun and blinded it beside the other only because of the save.
- The new look is asked for pistols only. The Supplement answers that a musket and a blunderbuss have no other appearance.

Changed after `20270101T050154Z` (DATA, `supplement-failures`, FAIL, 3 of 5, candidate `7af94fca6`), before the next one:

- The other owner of a battered pistol is a unit made for the check. The save has only one party member, so that row had not run.
- The foreign entry that must survive a failed registration is prepared before the crafting mod is switched on. The old code looked
  for the crafting mod in the middle of that and failed itself, so the conflict never took place.

Changed after `20270101T051201Z` (DATA, `crafted-weapons-cotw`, FAIL, 1 of 2, candidate `7af94fca6`), before the next one:

- A named copy in a weapon set must add exactly one equipment line to the ownership report. The check had expected one line in all.
  The report also lists an item in hand as inventory, so it gave three, as in the earlier sessions that passed.

Changed after `20270101T064009Z` (DATA, `older-release-read`, FAIL, candidate `7af94fca6`), before the next one:

- C17: the check still expected a project from v0.0.222 to find its stashed pistol. It now expects what the table above says: the
  project waits, takes neither pistol, and pays back its price when it is cancelled.
- C17, correction of the table: such a project does not finish when the pistol goes back to the bag, because the save does not say
  which pistol it was. Cancel it and start it again, as the changelog says.

Changed after `20270101T064610Z` (DATA, `supplement-weapons`, FAIL, 2 of 3, candidate `7af94fca6`), before the next one:

- C14, C17: the saved katana must have its own qualities and Frost. It was upgraded with Frost before it got its look, and the check
  had compared it with a katana without Frost.
- C20: bulk removal is also run with a crafted weapon in hand, one in another weapon set and a project for the one in hand. In the
  saved game above nothing crafted was equipped any more. What is left in the slots, the projects and the index is recorded.
- C10-C12, correction of the table: scrolls of two of this mod's spells are made. A wand was not tried.

## Results

Final product code: `f562201c1`; later commits change records only. "D" is the domain suite and the named gates.

Sessions on **DATA** ran in the isolated game copy with game 2.1.7b and Unity Mod Manager 0.31.1.
Each one put the owner's files and settings back and verified them.

| Ref | Session record | Mods | Result |
| --- | --- | --- | --- |
| S1 | `20261231T173522Z-umm-0.31.1-supplement-weapons` | S | PASS, 3 launches, 656 s |
| S2 | `20261231T174647Z-umm-0.31.1-supplement-menu` | S | PASS, 3 launches, 384 s |
| S3 | `20261231T180046Z-umm-0.31.1-supplement-switch`, a save written by O1 | S | PASS, 1 launch, 131 s |
| O1 | `20261231T175411Z-umm-0.31.1-crafted-weapons-cotw` | O with Call of the Wild | PASS, 2 launches, 369 s |
| O2 | `20261231T180333Z-umm-0.31.1-cmi-bugfixes` | O with Kingmaker Bugfixes | PASS, 4 launches, 392 s |
| OW | `20261231T190319Z-umm-0.31.1-older-release-write`: released v0.0.222 writes a save | O with Call of the Wild | FAIL as expected: v0.0.222 dropped the paid infusion |
| OR | `20261231T190627Z-umm-0.31.1-older-release-read`: the candidate reads that save | O with Call of the Wild | FAIL on the one expected finding, the infusion missing from the save |
| SR | `20261231T190930Z-umm-0.31.1-supplement-switch`: the candidate reads that save | S | FAIL on the same one expected finding |
| S4 | `20261231T191248Z-umm-0.31.1-new-look-pictures`: pictures from four sides | S | PASS, 1 launch, 188 s |

OW, OR, SR and S4 used session files that are not in the repository. S4 also used a test harness that differs from the committed one only by
turning the unit and taking eight more pictures of each weapon (harness `5913ce441e4a175e3d54efce38de792dfc5c3c3e88a28b14c86c4ca800c96629`).

Sessions on the **laptop** (HOWARD-LAPTOP, Unity Mod Manager 0.32.4) used its own build of the same commit. `kmtest` reports
all of them as `unknown`, because the results did not reach GitHub. The verdicts are those it recovered from the laptop.

| Ref | Run | Mods | kmtest / recovered |
| --- | --- | --- | --- |
| L1 | 52991496951 `crafted-weapons-neighbors` | O with Call of the Wild | unknown / PASS, 4 launches |
| L2 | 53002563031 `alone` | T | unknown / FAIL, 9 of 11 launches passed |
| L3 | 53009816626 `crafted-weapons` | O | unknown / PASS, 2 launches |

The two L2 failures are `gunslinger-creation-commit` (`actionFactsExact=False`) and `paper-cartridge-full-attack`
(`attempted=2;succeeded=0`). Released v0.0.222 fails both with the same recorded values
(`20261231T071401Z-umm-0.31.1-alone-two-released`, DATA), so this change did not cause them. They are not repaired here.

Identities:

- DATA candidate: package `a7efe48a693e527859f91cfe4ad51e1845b0298e175db6d80b52734cfbab2ea3`, DLL `4536af892627b75f7a41d36f169a1e478c1d63be00f315a76011762602d29027`, test harness `c978f828c00b173e291ec564e06e3e83ed73c269e4ed331556dce9a6edbec0dd`.
- Laptop candidate: package `9ba84a68167898194bc49dd081a635b2323ff7b614e582dd8e2dc36192f1b9ab`, DLL `aec90d0d2aba52143ff9b743a77797c36f6baaad908197ae9c2bd7f045724f68`.
- Supplement 2.0: DLL `9e11c57215ea2cd027b6983e00ff6506b4f135b8699f1e08a548f2e110f01d9f`, module version ID `5d7629a9-8a07-4052-8201-4144da35dd0c`.
- Craft Magic Items 2.1.0: on DATA `f7c06f32f18932e67bd8e36fa380bf593ec1e88a262c9f9ddb0812bc1d8b209a`, module version ID `7037fb10-06b7-47b8-8334-2127f6eccdb0`. The laptop has another build of 2.1.0, `4ae2da61470350b31beef162717a604c9ccd322f66193917944ea4a9596e392d`.
- CallOfTheWild 1.14.4c-2.1 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`, ZFavoredClass 1.3.1 `dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c`.

Domain suite at `f562201c1` (DATA): 3,566 registered, 0 failed, 1 not applicable (131 s). The sealed v0.0.222 source check refuses any
unreleased branch, so the suite ran without it; the candidate build passed its development form. The focused gate passed for
`craft-magic-items` (23), `eastern-weapons` (18), `elven-branched-spear` (30), `gun-chemist` (92) and `fighter-firearms` (5).

Native here means the running game. New looks and new types were ordered in the Supplement's own window by its own buttons, with only the
mouse replaced. The other crafting used the mod's own methods. Nobody clicked with a mouse.

The statuses below are **OPEN** since review round 1: the product changed, and the review found gaps in what these runs could show. The
"Observed" text describes `f562201c1`.

| ID | Observed | Evidence | S | O / T | Still open |
| --- | --- | --- | --- | --- | --- |
| C01 | One active provider with the recorded DLL, ID and version. The staged Supplement is the complete recorded distribution | S1-S3, O1, O2 | OPEN | OPEN | |
| C02 | Provider accepted, same catalog as with O, menu complete; crafting support returns after the mod is switched off and on, twice | S2 | OPEN | not applicable | |
| C03 | O crafts, saves and reloads. T: 9 of 11 launches pass, 2 fail as in v0.0.222 | O1, O2, L2 | not applicable | OPEN | The two older T failures |
| C04 | One graph after repeated finalization and after switching off and on. Absent, rejected, disabled and doubled providers | S2, O2, D | OPEN | OPEN | A failed start in the running game |
| C05 | +2 initiative on original and copy, after a fresh load, after a new look and as a longsword | S1, S3, O1 | OPEN | OPEN | |
| C06 | Nothing from an ordinary hit; +1 AC after a critical hit with the copy; gone seven seconds later; the same with a new look and as a longsword | S1, S3, O1 | OPEN | OPEN | |
| C07 | +1 AC in one hand, gone in two; damage as the original. A longsword has no one-handed katana penalty | S1, S3, O1 | OPEN | OPEN | |
| C08 | Cleave hurts 3 with original and copy, also with a new look and as a greatsword. Force damage 0 without Power Attack, 1 with | S1, O1 | OPEN | OPEN | |
| C09 | Sheathed copy and look-alike 0; two together count once; right after each of four kinds of form | S1, O1 | OPEN | OPEN | |
| C10 | Create Pistol, Musket, Blunderbuss. Upgrade an owned Advanced Rifle. Advanced Revolver neither. Named weapons upgrade only | S1, S2, O1, O2, D | OPEN | OPEN | |
| C11 | Batches of 20 for 20, 2 and 24 gp; a timed batch finished; a cancelled one refunded; an older project moved to target 5 once | S2, O2, D | OPEN | OPEN | |
| C12 | Reliable +1, caster level 8, 9,300 gp; a natural 1 does not break the copy. Seeking decides a blurred shot. Reliable refused on a non-firearm | S1, S2, O1, O2 | OPEN | OPEN | |
| C13 | Battered owner and scrap price kept through two upgrades. Misfire breaks the copy; a new upgrade leaves it Broken; reload and repair work; it fires | S1, O1 | OPEN | OPEN | |
| C14 | A gun is offered only its own type's looks, a crossbow none of a gun. Free; round, infusion, condition, owner and enchantments unchanged; the donor's model and picture; one weapon drawn, held and in an attack; kept after a restart. In the pictures the pistol and the katana are visibly changed and held correctly | S1, S4 | OPEN | not applicable |  |
| C15 | Gun to gun keeps round, infusion, Broken and owner for 1,000 to 2,000 gp. Refused before payment: Dragon's Breath into a Pistol; a loaded, broken or battered gun into another kind of weapon. Reliable and Seeking left off and named in the preview. All five named weapons reforged at the plain price | S1 | OPEN | not applicable | Owner's balance decision |
| C16 | Refused transfer keeps firearm and project; cancel returns the exact price; failed instant crafts and a failed reforge return theirs | S1, S2, O1, O2 | OPEN | OPEN | |
| C17 | Copies, a reforged katana, new looks, a paid infusion, a repaired pistol and waiting projects are right in a fresh process. In a save from v0.0.222 the copies now give their bonuses, the waiting project finishes with its own pistol and the repaired pistol stays repaired | S1, S3, O1, OW, OR, SR | OPEN | OPEN |  |
| C18 | Copies upgraded once and twice, with a new look or reforged, count as owned in bag, stash and weapon set. An unrelated copy does not. With none left the recorded recovery still refuses | S1, O1, D | OPEN | OPEN | Moonlit Fork history with a copy in the running game |
| C19 | Longsword, armor, shield, Black Tentacles scroll and Magic Missile scroll made normally. Eastern Weapons switched off, also after a restart | S1, O1, L1, D | OPEN | OPEN | The switched-off module was tried with O only |
| C20 | A save from O works with S. Bulk removal took 23 crafted items worth 1,742,329 gp, paid that plus 100 gp for a waiting project, and left original items and the recovery record | S1, S3 | OPEN | not applicable | X was not available and is untested |
| C21 | Gates and sessions above | D | OPEN | OPEN | Independent review |
| C22 | Every session restored and verified | all | OPEN | OPEN | Review and remote handoff |
| C23 | Nothing from an ordinary hit; +1 AC after an opportunity hit with the copy; gone seven seconds later; the same with a new look and as a longspear | S1, S3, O1 | OPEN | OPEN | |
| C24 | Twin untouched, project waits without owed days, finishes when the original returns. The second of two stashed twins is found after a fresh load | S1, S3, O1, D | OPEN | OPEN | Swapping hands between start and finish |
| C25 | Both cartridges and a paid infusion stay loaded through an upgrade and are fired from upgraded guns. The recipe list has neither | S1, S2, O1, O2, L1 | OPEN | OPEN | Firing was tried with O only |
| C26 | Same record and expiry on the copy; spent once by a real shot; an expired one dropped with the round kept | S1, O1, D | OPEN | OPEN | An older record, and captured bomb gear, in the running game |
| C27 | Fighter training +1 attack and damage on pistol and copy, 0 on an upgraded crossbow. The katana copy equals the original in both grips. Snap Shot works with upgraded guns | S1, O1, L1 | OPEN | OPEN | Snap Shot was tried with O only |

### Failed runs

Kept in the evidence folder. None of them is a result for the final code.

| Record | Code | What failed |
| --- | --- | --- |
| `20261231T140635Z-umm-0.31.1-supplement-weapons` | `f8c0bbc5a` | Three defects in the product, repaired: a reforged Boughkeeper promised rules it no longer had, a crossbow was offered the hidden pistol-whip look, and the preview named a rule "(unnamed)" |
| `20261231T144846Z-umm-0.31.1-supplement-weapons` | `099c51c77` | Two mistakes in the test: which shields it looked for, and a pistol nobody had used compared as "not Normal" |
| `20261231T145949Z-umm-0.31.1-supplement-menu` | `099c51c77` | Two mistakes in the test: menu positions fixed to those of the original mod, and a wrong katana |
| Laptop 52972955437 `crafted-weapons-neighbors` (kmtest `unknown`) | `f8c0bbc5a` | A defect in the product, repaired: crafting support stayed off after the crafting mod was switched off and on in a running game |
| Laptop 52983470909 `crafted-weapons-neighbors` (kmtest `unknown`) | `099c51c77` | The wrong katana again |
| Laptop 52912987311 (kmtest `unknown`), 52910416620 (kmtest `unknown`) | older | Turn-based mode was on; the build was refused |

### Found and repaired

- Named weapon effects compared the held blueprint with the original object, so an upgraded copy lost bonuses. They now follow the exact source that the copy carries, or the exact weapon it was reforged from.
- A timed upgrade could take an identical firearm when the original was missing. It now waits.
- An upgrade dropped a paid infusion. It now moves with its original expiry.
- An upgrade that failed after payment could lose the price or the project. Both are now kept or refunded. The self-review also found that an error in the middle of the guard could drop a waiting project; it is now registered first.
- Crafting support returns when the crafting mod is switched on again in a running game.
- With the Supplement: unsafe gun conversions are refused before payment, rules that cannot work are left off and named, and a gun gets only looks of its own type.

### Known limits

- A firearm that was dropped, saved, reloaded and picked up again may not be recognized by its project. Cancel the project for a refund.
- The Supplement can turn a gun into any other weapon and back for the plain price of the new type. This change keeps that rule; it is the owner's decision.
- v0.0.222 itself dropped a paid infusion during an upgrade. This version cannot bring back one that is already gone.
