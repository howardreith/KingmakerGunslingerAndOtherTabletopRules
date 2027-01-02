# Craft Magic Items compatibility: evidence

Mission: [CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md](missions/CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md).
Base: `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222). v0.0.223 (`2b7528ee5`) is merged in; it changes nothing in the crafting support.

Status, 2027-01-02: **open**. The findings of review round 2 (candidate `7032d1185`) are repaired; the sessions with the repaired code are not all done.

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
  that pass and the crafting mod logs it. The test records it and no longer calls it a failure. This was written down as happening for a
  player's click too, which is wrong: it comes only when the press is reported during the painting pass, as this test did (see `craftedMenuClicks`).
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

### After review round 2, written before the sessions that first ran them

Product changed after round 2 (`3cdfd01da`, `9bf786055`), so the sessions below and the affected older ones run on a new candidate. New
sessions: `supplement-saved` and `crafted-saved`.

| Rows | Check | Expected |
| --- | --- | --- |
| C16 | `craftedRestoreFailures` | Paid work fails and putting the source back fails too, for a gun in hand and for a bonded gun, also after the result was already in the bag. The message says where the source is now, or that it could not be put back. The price is returned or the project is kept. If nobody can say which item counts, nothing is returned and the message says so. Gold, slot, bond, project and index are read before, after the failure and after a retry or a cancellation; at the button the player presses again. |
| C10, C12 | `craftedEligibility` | Direct construction of a new named weapon, Advanced Rifle or Advanced Revolver delivers nothing and changes no gold, bag, slot or project, at once and by finished work. A new pistol and the upgrade of an owned Advanced Rifle still work. With a module off, its weapons are neither offered nor made (S: each module; O: Eastern Weapons). |
| C05, C18 | `craftedIdentities` | A valid generated ID of a named weapon, also with the crafting mod's own Impact quality, keeps its ability and counts as owned. Damaged IDs (numbers, qualities, unrelated root) get neither, and a worn weapon with such an ID does not attach the ability. Where the crafting mod's own pattern hangs on the ID, the test makes the worn weapon itself. |
| C04, C16 | `craftedMissingMembers` | With one member of the crafting mod missing or present twice, paid gun projects are not finished wrongly and can be cancelled for the price, new gun orders are refused before payment, and an ordinary longsword is still made. The same when the party arrives in the capital, the other event that gives time. |
| C10, C11 | `craftedMenuClicks` (sessions `supplement-clicks`, `crafted-clicks`) | With real mouse-down and mouse-up events: ammunition, a timed order, and back to ordinary recipes. Each order costs its price once and arrives once, the pricing settings are as before after success, cancellation and failure. Pressing during the painting pass, as the earlier checks did, makes the recorded layout error also with an ordinary longsword; clicking does not. |
| C15, C18 | `craftedNamedGuns` | A named weapon reforged into a pistol, a musket and a blunderbuss in the Supplement's window costs the previewed price once, is delivered once, keeps its name, note and ability, fires and reloads, and counts as owned. Reforging into a named weapon is refused without any change. |
| C13, C17, C24 | `craftedPairSaveSetup`, `craftedPairSaveCheck` | Both loads are recorded immediately before the save: Flare in the main hand and lead in the off hand, and a second pair the other way round that nobody works on. They are the same after the restart and after the order finishes in the off hand. |
| C17, C25, C26 | `craftedKeptSaveSetup`, `craftedKeptSaveCheck` | Three infusions that the Gun Chemist pays for in one round, without getting uses back in between, count against the uses. One of them is fired in that round and takes the round's one infused shot. The record of the others keeps every field, its deadline and the uses through a change of wielder and gear, an upgrade, a save and a restart. The chemist fires one gun, a Gunslinger who paid for nothing the other, each once and with the dice and bonuses that were paid for; a second shot delivers nothing. The order for one of two identical changed katanas finishes once, with the item that waited in it. |
| C08, C17 | `craftedKeptSaveCheck` | The saved Mountain-Sunder itself reaches three neighbors with Cleave and deals one packet of force damage a round. |
| C14, C17 | `craftedKeptSaveSetup`, `craftedKeptSaveCheck` (S) | The slot of the saved pistol and of the saved katana in the open inventory shows the donor's picture before the save and after the restart. |
| C23 | `craftedNextTurn` | In turn-based mode Boughkeeper's bonus lasts through the turns of others and is gone when the wielder's own turn in the next round starts, for the original and its copies alike, and always as long as an effect of 6 s of the game itself. Both orders are played: the target after the wielders, and before them. (Corrected after laptop run 53293618070: the first version took the wielder's first turn after the hit, and failed when the target happened to act first.) |
| C09 | `craftedNamedWeapons` (forms) | The bonus of each copy is present before a form that puts the weapon away, 0 in it, and present again after it. |
| C27 | `fighterFirearmOrdnance` with changed guns | Trained and untrained damage of a modified gun with an infusion, a Flare or Dragon's Breath cartridge or both differ as they do for an ordinary gun, also for an upgraded pistol that is Flaming. |

Added after an independent check of the code and of this record, before the sessions that first run it (`8e38c5991`):

| Rows | Check | Expected |
| --- | --- | --- |
| C05-C08, C12, C15, C18, C23 | `craftedFurtherChanges`, named weapons (sessions `supplement-operations`, `crafted-operations`) | In the crafting mod's own windows each of the five named weapons gets a quality, a new look, a new type (once Pistol, once Longsword) and one more quality. After every step it still counts as its original, and at the end it grants its ability once and keeps its text. Without the Supplement: two qualities one after the other. |
| C16 | `craftedFurtherChanges`, bonded pistol in a chest | The upgrade is refused before payment and nothing changes. A look or type change called directly leaves everything as it was and returns the price. |
| C16, C24 | `craftedFurtherChanges`, ritual | A ritual for another bonded pistol ends while the upgrade of the former one waits: the crafting mod cancels and refunds that upgrade once, and it does not come back. Another waiting upgrade stays. |
| C15, C16 | `craftedFurtherChanges`, off hand (S) | A pistol in the off hand becomes a musket in the main hand, as when a player puts a musket into the off hand. If the handover fails before or after the musket arrives, both pistols are back in their hands and the price is returned. |
| C16 | `craftedFurtherChanges`, unclear end (S) | With the question "is the bond clear" answered no by force, only the warning appears, nothing is returned and no success is reported. |
| C04 | `craftedFurtherChanges`, panel | After an earlier order the ammunition panel does not count that order as its own. |
| C24 | `craftedMissingMembers`, two rests at one hour | A waiting project is announced once. |

Changed after laptop 53162223485 (`crafted-saved`, `9bf786055`, 1 of 2) and 53172562331 and 53182093803 (`crafted-failures`, `fe2e47635` and
`f061d2a3b`, 2 and 4 of 5), before the next ones. All are mistakes in the tests:

- The sibling of the ordered katana was compared with a description that contains the number of items in the bag.
- A weapon that was just made has no list of qualities yet, and the check read that list.
- The crafting mod finishes one project in a day of work. The check had expected several.

Changed after `20270101T195204Z` and `20270101T202738Z` (DATA, `supplement-saved`, both FAIL), before the next one:

- C14: all pistols share one picture, so a pistol with a new look is told from an ordinary one by its model. The katana now takes a look
  that has a picture of its own.
- C05, C18: six of the damaged IDs are read by this mod only. The crafting mod's own pattern practically never ends on them: outside the game, both
  versions ran into a limit of three seconds on each of the six. In the game the first launch hung on one. The crafting mod does not write such IDs itself.
- C18: the ownership report names one item in the bag twice, for a canonical named weapon as well. The checks compare with the original instead of one.

Changed after `20270101T203745Z` (DATA, `supplement-operations`, FAIL, 5 of 6), before the next one:

- C10, C11: `craftedMenuClicks` stopped before its first click, on a mistake in how it saved the window's earlier choices. It now has the short
  sessions `supplement-clicks` and `crafted-clicks`. The other checks of that session passed and did not change.

Changed after `20270101T212108Z` (DATA, `supplement-clicks`, FAIL), before the next one:

- C10, C11, C16, product: an ammunition order that failed inside the crafting mod was refunded, but this mod then took its own panel for broken and removed
  all its crafting entries until the next start. Paid projects stayed protected. A failed order now leaves the panel as it is.
- The rest were mistakes in the test: it picked the item before the weapon class, expected the newer name of Unity's mouse event, compared the label of a
  grid instead of what it offers, and did not expect the crafting mod to log the failed order.

Changed after `20270101T212430Z` (DATA, `supplement-saved`, FAIL 2 of 3), before the next one:

- C23: at the start of its next turn the unmodified Boughkeeper still gave its bonus; the two crafted copies did not. The same check had passed in the two
  sessions before. The check changes a running fight to turns. Units that still had to wait keep that wait, so their turns in a round start at different
  moments, while the game ends an effect of 6 seconds by the clock. This explanation comes from the game's code; the failed run did not record the times.
- The check now lets all units start the first round at the same moment, as in a fight that begins in turns. It records the start of every turn and the end
  of the bonus, and gives each wielder an effect of the game itself for the same 6 seconds as a control.

Changed after `20270101T231219Z` (DATA, `supplement-neighbors`, FAIL 5 of 6), before the next one:

- C25, C27: the two new shots with a Flare Cartridge compared two Fighters on one target. The first shot blinds the target, so the second Fighter got +2 to
  hit that the first did not have. Now everything that a shot left on the target is taken off and written down before the next one. The failed launch has a
  session of its own, `supplement-fighter`. The other five launches passed and did not change.

Changed after `20270101T235231Z` (DATA, `supplement-fighter`, FAIL 0 of 1), before the next one:

- C25, C27: the infused pair now agreed. The other pair did not: the cartridge also dazzles other creatures within 20 feet, as its description says, and the
  second Fighter waits inside that distance. What the first shot left on the second shooter is now taken off and written down as well.

## Results

Product code: `8e38c5991`. Later commits change tests, sessions and records only. Earlier sessions tested code that the reviews changed. They are
listed under "Failed and replaced runs" and are not results here.

Three kinds of evidence, kept apart: **N** is the running game (the sessions below), **D** is the domain suite and the gates, which never
start the game, and **A** is reading the code of the two crafting mods. In `*-clicks` a mouse-down and a mouse-up event are given to Unity, and its
own buttons decide what they report; nobody held a mouse. In `*-operations` and `supplement-weapons` orders go through the crafting mod's own window
and its own buttons, with the click itself replaced. Other checks call the crafting mod's own methods.

Extracts of the sessions, made by [`extract.py`](evidence/cmi-supplement/extract.py) from the lab's own records, are in
[`docs/evidence/cmi-supplement/`](evidence/cmi-supplement/).

### Sessions on DATA

Game 2.1.7b in the isolated game copy, Unity Mod Manager 0.31.1, Harmony 2.3.1.1.

| Ref | Session record | Mods | Result |
| --- | --- | --- | --- |
| T1 | `no-crafting-mod` | T | waiting |
| S1 | `supplement-weapons` | S | waiting |
| S2 | `supplement-menu` | S | waiting |
| O7 | `crafted-weapons-cotw` | O with Call of the Wild | waiting |
| S3 | `supplement-switch`, with the save that O7 wrote | S | waiting |
| S4 | `supplement-operations` | S | waiting |
| S5 | `supplement-failures` | S | waiting |
| S6 | `supplement-neighbors` | S | waiting |
| S7 | `supplement-modules` | S | waiting |
| S8 | `supplement-saved` | S | waiting |
| S9 | `supplement-clicks` | S | waiting |
| OW | `20270101T063739Z-umm-0.31.1-older-release-write`: released v0.0.222 writes a save | O with Call of the Wild | FAIL as expected: v0.0.222 dropped the paid infusion. The save is the input of OR and SR |
| OR | `older-release-read`: this version reads that save | O with Call of the Wild | waiting |
| SR | `older-release-read-supplement`: this version reads that save | S | waiting |
| O6 | `cmi-bugfixes` | O with Kingmaker Bugfixes 1.3.3 | waiting |

### Sessions on the laptop

HOWARD-LAPTOP, its own build of the named commit, whose product code is the same. The results are those of `kmtest`.

| Ref | Run | Commit | Mods | kmtest |
| --- | --- | --- | --- | --- |
| O1 | 53240735983 `crafted-operations` | `f494b4a9a` | O with Call of the Wild | pass, 6 of 6 launches, 1,180 s |
| O2 | 53287015937 `crafted-failures` | `47551c7f5` | O with Call of the Wild | pass, 5 of 5 launches, 765 s |
| O3 | 53269988286 `crafted-weapons-neighbors` | `f494b4a9a` | O with Call of the Wild | pass, 5 of 5 launches, 1,003 s |
| O4 | 53265684940 `crafted-weapons` | `f494b4a9a` | O alone | pass, 2 of 2 launches, 361 s |
| O8 | `crafted-saved` | | O with Call of the Wild | waiting |
| O9 | 53255616427 `crafted-clicks` | `f494b4a9a` | O with Call of the Wild | pass, 1 of 1 launches, 161 s |
| T2 | 53278725248 `alone` | `f494b4a9a` | T | test-failed, 9 of 11 launches, 942 s |

### Released v0.0.222 with the Supplement

`20270101T063023Z-umm-0.31.1-supplement-baseline` (DATA) ran the unchanged v0.0.222 package (SHA-256
`8c575edd92e46fd3c73a6b17d6257ddc8626543d790ee054c343402e03401468`) with Supplement 2.0. All 4 launches FAIL, as a baseline should:

- v0.0.222 reports the crafting mod as `NotInstalled`, with 0 item types, 0 bases and 0 recipes, also after switching it off and on.
- The crafting mod has no firearm recipes. The menu launch stopped on that, before it opened the window: the test looked for the
  entry `CraftMundaneKMGFirearms` in the crafting mod's recipe data and it was not there. So this run shows missing data, not a screen.
- The game and the Supplement themselves start and run normally.

This is the request for compatibility, reproduced on the unchanged release: with the Supplement, none of this mod's crafting was there. It was
run after the repair, on the same fixture, not before it.

The Supplement's discussion page was **not read**. The site refused the automated request (HTTP 403) and no browser was connected. No log or
steps from a player were supplied, and the mission says that the available reports establish no specific failure. So the mission's own short
test was used. Whether a player described something else there is not known.

### Environment of each run

"Restored" means: the owner's mods, settings and saves were put back and compared, and the runtime lease was completed. Hashes are shortened; the
extracts have them in full, with the sources' own hashes. The order is the order in which Unity Mod Manager loaded the mods.

| Session | Result | Loader | Mods in load order | TRE DLL | Test harness | Afterwards |
| --- | --- | --- | --- | --- | --- | --- |
| `20270102T040508Z-umm-0.32.4-crafted-operations` | PASS, 6 of 6 | UMM 0.32.4, Harmony 2.3.6 | CallOfTheWild > CraftMagicItems > KingmakerGunslinger > ZFavoredClass | `5646eea33f22` | `6b1194f8ff8f` | restored, verified, lease completed |
| `20270102T113916Z-umm-0.32.4-crafted-failures` | PASS, 5 of 5 | UMM 0.32.4, Harmony 2.3.6 | CallOfTheWild > CraftMagicItems > KingmakerGunslinger > ZFavoredClass; then CallOfTheWild > CraftMagicItems (off) > KingmakerGunslinger > ZFavoredClass | `440f8ae2cb17` | `7359f208fed7` | restored, verified, lease completed |
| `20270102T084241Z-umm-0.32.4-crafted-weapons-neighbors` | PASS, 5 of 5 | UMM 0.32.4, Harmony 2.3.6 | CallOfTheWild > CraftMagicItems > KingmakerGunslinger > ZFavoredClass | `5646eea33f22` | `6b1194f8ff8f` | restored, verified, lease completed |
| `20270102T075845Z-umm-0.32.4-crafted-weapons` | PASS, 2 of 2 | UMM 0.32.4, Harmony 2.3.6 | CraftMagicItems > KingmakerGunslinger | `5646eea33f22` | `6b1194f8ff8f` | restored, verified, lease completed |
| `20270102T062020Z-umm-0.32.4-crafted-clicks` | PASS, 1 of 1 | UMM 0.32.4, Harmony 2.3.6 | CallOfTheWild > CraftMagicItems > KingmakerGunslinger > ZFavoredClass | `5646eea33f22` | `6b1194f8ff8f` | restored, verified, lease completed |
| `20270102T100610Z-umm-0.32.4-alone` | FAIL, 9 of 11 | UMM 0.32.4, Harmony 2.3.6 | KingmakerGunslinger | `5646eea33f22` | `6b1194f8ff8f` | restored, verified, lease completed |
| `20270101T063739Z-umm-0.31.1-older-release-write` | FAIL, 0 of 1 | UMM 0.31.1, Harmony 2.3.1.1 | CallOfTheWild > CraftMagicItems > KingmakerGunslinger > ZFavoredClass | `eaae583afab2` | `3a6861802e2f` | restored, verified, lease completed |
| `20270101T063023Z-umm-0.31.1-supplement-baseline` | FAIL, 0 of 4 | UMM 0.31.1, Harmony 2.3.1.1 | CallOfTheWild > CraftMagicItemsSupplement > KingmakerGunslinger > ZFavoredClass | `eaae583afab2` | `3a6861802e2f` | restored, verified, lease completed |

### Identities

- DATA candidate `8e38c5991`: package `db16384c97b78d4b1fde4f01dcb50854839780744e56f4e5d94f0feffe644bf6`, DLL `9112b26234f1c57e7599650d24d7917157f4c20c80f0e87608ebdb7264f8fe98`. After the build, and before any session, a mistaken command of the developer overwrote the package file. It was assembled again with the repository's package tool from the build's own staged files; its SHA-256 equals the one in the build's receipt.
- Test harness on DATA: .
- The laptop built the product itself for each run; its package and DLL hashes are in the extracts.
- Supplement 2.0: archive `3d1343ffa8d3cea653fdb8f8f2a4992141514e3f348621400910826f171abdb9` (167,830 bytes), DLL `9e11c57215ea2cd027b6983e00ff6506b4f135b8699f1e08a548f2e110f01d9f`, module version ID `5d7629a9-8a07-4052-8201-4144da35dd0c`.
- Craft Magic Items 2.1.0: on DATA `f7c06f32f18932e67bd8e36fa380bf593ec1e88a262c9f9ddb0812bc1d8b209a`, module version ID `7037fb10-06b7-47b8-8334-2127f6eccdb0`. The laptop has another build of 2.1.0, `4ae2da61470350b31beef162717a604c9ccd322f66193917944ea4a9596e392d`, module version ID `0044a45b-3bca-439e-86c5-a6aa4d42855e`.
- CallOfTheWild 1.14.4c-2.1 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`, ZFavoredClass 1.3.1 `dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c`.

### Offline checks (DATA)

- Complete domain suite on the product code of `8e38c5991`: 3,645 registered, 0 failed, 1 not applicable (symbolic link), 134.2 s. The sealed v0.0.222 source check refuses any unreleased branch, so the suite ran without it; the candidate build passed its development form.
- Focused gates, each exit 0: `craft-magic-items` (29), `gun-chemist` (92), `eastern-weapons` (18), `elven-branched-spear` (30), `fighter-firearms` (5).
- Loader safety tests: 339 passed, 0 failed.

### Status of each row

| ID | Observed | Evidence | S | O / T | Limits |
| --- | --- | --- | --- | --- | --- |
| C01 | One active, error-free provider: folder, version, file hash, module version ID and the entry method that ran. The staged Supplement is the complete recorded distribution | N: all S and O sessions | OPEN | OPEN | |
| C02 | Provider accepted; same catalog as with O; support returns after the mod is switched off and on, twice. v0.0.222 had none of it | N: S2, baseline | OPEN | not applicable | |
| C03 | O crafts, saves and reloads. T: named weapons work, no crafting support exists and nothing of it is logged | N: O1-O4, O6-O9, T1, T2 | not applicable | OPEN | Two older failures of T, below |
| C04 | One graph after repeated finalization. A foreign entry under one of this mod's weapon types stops the support, stays, and nothing of this mod is left behind; without it the next attempt is complete. A provider off at the start, reported as failed, or with a changed window. If a member that the guard needs is missing or there twice, only the operations that need it stop, and the reason is shown | N: S2, S5, O2; D | OPEN | OPEN | The crafting mod itself is not altered: this mod's lookup is made not to find the member. Two members were tried as present twice. Four were not tried at all (`IsPlayerInCapital`, `LastUpdated`, `LastMessage`, `GetBondedItemComponentForCaster`) |
| C05 | +2 initiative for original, copy and second copy, each with its own wielder; after a restart, a new look and as a longsword | N: S1, S3, T1, O3, O4, O7 | OPEN | OPEN | |
| C06 | Nothing from a miss or an ordinary hit; +1 AC after a critical hit; over after its round; the same with a new look and as a longsword | N: S1, S3, T1, O3, O4, O7 | OPEN | OPEN | |
| C07 | +1 AC in one hand, gone in two; +2 damage in two hands from its own feature, 0 in one; also beside a wakizashi. A longsword has no one-handed katana penalty | N: S1, S3, T1, O3, O4, O7 | OPEN | OPEN | |
| C08 | Cleave reaches one more neighbor with original and copy; with Greater Cleave every neighbor and no more. Force damage is one packet of 1 to 6, once a round. A Mountain-Sunder finished before a save does both after the restart | N: S1, S8, T1, O3, O4, O7, O8 | OPEN | OPEN | |
| C09 | Definitions and an untouched twin do not change. Bonus off in another weapon set and while a form puts the weapon away, back after it. Unfixed Form, the Heirloom traits and an upgraded longspear behave like their originals. Valid IDs of crafted copies count as the named weapon, damaged ones do not, and the ability of a worn weapon follows that | N: S1, S8, T1, O3, O4, O7, O8 | OPEN | OPEN | For six damaged IDs the worn weapon is made by the test, because the crafting mod's own pattern hangs on them |
| C10 | The window lists Pistol, Musket and Blunderbuss as new firearms. A Pistol was ordered there, worked on by ordinary days and rests, and delivered for the shown price. A new Musket or Blunderbuss was only listed, not ordered. An owned Advanced Rifle can be upgraded, neither it nor the Advanced Revolver made. Named weapons can only be upgraded. Made without the menu, a named or advanced weapon is refused at the handover and nothing changes | N: S2, S4, S5, S7, S9, O1, O2, O3, O6, O9; D | OPEN | OPEN | |
| C11 | Ammunition batches from the window, at once and timed; a cancelled one refunded; an older project moved to target 5 once. Ordered with real clicks; an order that fails returns its price and the next one works | N: S2, S4, S9, O1, O6, O9; D | OPEN | OPEN | |
| C12 | Reliable costs what the window says, and a natural 1 does not break the copy. Refused on a non-firearm. None of the three internal marks in the tooltip | N: S1, S4, O1, O6 | OPEN | OPEN | |
| C13 | Battered owner and scrap price kept through two upgrades; one condition worse in other hands. Misfire breaks the copy, an upgrade leaves it Broken, reload and repair work, it fires | N: S1, S4, O1, O3, O4, O7 | OPEN | OPEN | |
| C14 | A gun is offered only its own type's looks. Free; round, infusion, condition, owner and qualities unchanged; after a restart the donor's exact model and picture in the bag, in the hand and in an attack, one model at a time. A saved pistol and katana were opened in the inventory before the save and after the restart | N: S1, S4, S8 | OPEN | not applicable | Two pairs made in the same way: inventory pictures of the pair of S8, hand and attack of the pair of S1. [Pictures](evidence/cmi-supplement/new-looks.jpg) of the same test on the code of the last review (`20270101T070518Z`), pistol above, katana below: ordinary look, new look, attack, then turned. They support the presentation only |
| C15 | Gun to gun keeps round, infusion, condition and owner. Refused before payment: a cartridge that does not fit, and a loaded, broken or battered gun into another kind of weapon. Reliable and Seeking left off and named in the preview. Converted weapons fight like weapons that were always of that type. Wayfarer's Oath became a Pistol, a Musket and a Blunderbuss and kept its name, note and ability. Every named weapon stayed upgradeable after a new look and a new type. A pistol in the off hand becomes a musket in the main hand | N: S1, S4, S8 | OPEN | not applicable | The price of changing families is the owner's decision |
| C16 | Errors thrown at each point inside the crafting mod's own paid button, conversion window and timed work: before delivery everything is back exactly and no success is reported; after delivery the item stays, paid and reported once. If putting the original back fails as well, item, slot, bond, gold and project are as the message says, also after another try or a cancellation. An unclear record, and a bonded weapon out of reach, are refused before payment | N: S4, S5, O1, O2; D | OPEN | OPEN | With a failed undo the sessions end only in "put back" and "in the inventory". "Could not be replaced cleanly" is reached with a forced answer, "could not be put back" only in the domain test |
| C17 | Copies, looks, a reforged katana, a paid infusion, a repaired pistol and waiting projects are right in a fresh process. From a v0.0.222 save the copies give their bonuses; its project for a stashed pistol waits, takes no other pistol, and pays back its price | N: S1, S3, S4, S5, S8, OR, SR, O1-O4, O7, O8 | OPEN | OPEN | |
| C18 | Every copy counts as owned in bag, stash and weapon set; an unrelated one does not; the recorded recovery still refuses. An upgraded Moonlit Fork taken, lost, kept or put back is never placed a second time in either Hodag Lair chest | N: S1, S4, S8, O1, O3, O4, O7; D | OPEN | OPEN | |
| C19 | Longsword, armor, shield, and scrolls of two of this mod's spells made normally. With Gunslinger, Eastern Weapons or Elven Branched Spears off, only that module's new items are missing, also after a restart | N: S1, S4, S7, O1, O3, O4, O7; D | OPEN | OPEN | With O only Eastern Weapons was switched off |
| C20 | A save from O works with S. On a disposable fixture the Supplement's bulk removal takes only what it made, also from the hand and from another weapon set, ends and refunds the project of the weapon in hand, and leaves nothing pointing at a removed item. Other items and the recorded recovery stay | N: S1, S3, SR | OPEN | not applicable | X (1.2.1 Test Copy) was not available: NOT RUN |
| C21 | Gates, suite and sessions above | D, N | PARTIAL | PARTIAL | Independent review |
| C22 | Every session restored and verified | N: all | PARTIAL | PARTIAL | Review and remote handoff |
| C23 | Nothing from an ordinary hit; +1 AC after an opportunity hit; it lasts through the turns of others and ends when the wielder's own turn in the next round starts, like an effect of 6 s of the game itself, in both turn orders; also as a longspear. With a new look it is there 4 s after the hit and gone after 7 s | N: S1, S3, S8, T1, O3, O4, O7, O8 | OPEN | OPEN | Won in real time just before the fight changes to turns, or in a round before the wielder's own turn, the bonus lasts one turn longer than its description says, also with the unmodified weapon |
| C24 | Of two pistols, both loaded, only the chosen one is replaced, in its place, also when hands or the off-hand choice change between order and delivery, or when it was broken. The other keeps its round and condition. Both loads are the same before the save, after the restart and after the work, like those of a pair that nobody touches. Each then fires and reloads by itself. A project whose pistol is missing waits without owed days | N: S4, S5, O1, O2 | OPEN | OPEN | |
| C25 | Lead and Flare stay loaded through every operation and are fired from upgraded, restyled and reforged guns. Dragon's Breath stays loaded through an upgrade at once and by work, and is fired as a cone. No recipe and no resale for the two cartridges | N: S4, S6, O1, O3 | OPEN | OPEN | The Supplement has no other look for a musket or a blunderbuss |
| C26 | An infusion that a level 12 Gun Chemist paid for, with and without Blinding Bomb and a bomb ring, is the same record with the same deadline after each operation, and a hit, a miss and a misfire spend it once like the untouched gun. Three paid in one round count against the uses, and a shot takes that round's one infused shot. The oldest record format is kept. One that runs out is gone and its round stays. Paid for by one character, then upgraded, saved and loaded, it is fired once by another with the dice, bonus and gear that were paid for | N: S4, S8, O1, O8 | OPEN | OPEN | With Blinding Bomb only a hit was compared, and with reforged guns only that the round is spent once |
| C27 | Fighter training, Gloves of Dueling, Gun Training and Snap Shot work with upgraded and reforged guns; nothing of it on a crossbow. A weapon made from a gun follows its new type. A trained and an untrained Fighter with the same infusion and cartridge differ only in the weapon's own attack and damage | N: S4, S6, O3, O4, O7 | OPEN | OPEN | |

### The two older failures of T

Session `alone` (T2, laptop): 9 of 11 launches passed. `gunslinger-creation-commit` (`actionFactsExact=False`) and
`paper-cartridge-full-attack` (`attempted=2;succeeded=0`) failed. Released v0.0.222 fails both
(`20261231T071401Z-umm-0.31.1-alone-two-released`, DATA). The result records were compared field by field: only version, commit, paths and
times differ. So this change did not cause them. They are not repaired here.

### Failed and replaced runs

Nothing here is a result for the final code. The records stay in the evidence folder, and extracts of the runs on `7af94fca6` and later are in
[`docs/evidence/cmi-supplement/`](evidence/cmi-supplement/).

| Record | Code | What failed |
| --- | --- | --- |
| `20261231T140635Z-umm-0.31.1-supplement-weapons` | `f8c0bbc5a` | Three defects in the product, repaired: a reforged Boughkeeper promised rules it no longer had, a crossbow was offered the hidden pistol-whip look, and the preview named a rule "(unnamed)" |
| `20261231T144846Z-umm-0.31.1-supplement-weapons` | `099c51c77` | Two mistakes in the test |
| `20261231T145949Z-umm-0.31.1-supplement-menu` | `099c51c77` | Two mistakes in the test |
| Laptop 52972955437 `crafted-weapons-neighbors` (kmtest `unknown`, recovered FAIL) | `f8c0bbc5a` | A defect in the product, repaired: crafting support stayed off after the crafting mod was switched off and on in a running game |
| Laptop 52983470909 `crafted-weapons-neighbors` (kmtest `unknown`, recovered FAIL) | `099c51c77` | The wrong katana in the test |
| Laptop 52912987311, 52910416620 (both kmtest `unknown`) | older | Turn-based mode was on; the build was refused |
| Ten sessions of 31 December on DATA and laptop runs 52991496951, 53002563031, 53009816626 | `f562201c1` | Passed, or failed as written down at the time. Replaced, because review round 1 changed the product |
| `20261231T223955Z-umm-0.31.1-supplement-failures` | `2f49abfd6` | One defect in the product, repaired: when putting the original back failed as well, it was gone although the message said "unchanged". The rest were mistakes in the test |
| `20261231T225047Z-umm-0.31.1-supplement-operations`, `20261231T230745Z-umm-0.31.1-no-crafting-mod`, `20261231T230957Z-umm-0.31.1-supplement-neighbors`, `20261231T233353Z-umm-0.31.1-supplement-modules` | `2f49abfd6` | Mistakes in the tests, listed above |
| Laptop 53044149081 `crafted-failures`, 53049064447 `no-crafting-mod` (both kmtest `unknown`, recovered FAIL) | `2f49abfd6` | The same mistakes. In the second, game time did not advance on the laptop; on DATA the session passes |
| Laptop 53125636442 `cmi-bugfixes` (kmtest `infrastructure-failed`) | `6250669e5` | Nothing was started, 0 of 4 launches: the laptop's game copy does not have Kingmaker Bugfixes. It ran on DATA instead (O6) |
| Laptop 53086957849 `crafted-operations` (kmtest `test-failed`) | `7af94fca6` | Mistakes in the infusion test, 4 of 5 passed |
| `20270101T044012Z-umm-0.31.1-supplement-operations` | `7af94fca6` | The same and one more, 5 of 6 passed |
| `20270101T050154Z-umm-0.31.1-supplement-failures` | `7af94fca6` | Two mistakes in the test, 3 of 5 passed |
| `20270101T051201Z-umm-0.31.1-crafted-weapons-cotw` | `7af94fca6` | A wrong count in the test, 1 of 2 passed |
| `20270101T064009Z-umm-0.31.1-older-release-read`, `20270101T064307Z-umm-0.31.1-supplement-switch` with the v0.0.222 save | `7af94fca6` | The test expected a stashed project of the older save to finish |
| `20270101T064610Z-umm-0.31.1-supplement-weapons` | `7af94fca6` | A wrong comparison in the test, 2 of 3 passed |
| `20270101T043747Z` to `20270101T072122Z` (T1, S1 to S7, OR, SR of the last review), `20270101T143531Z` (O6) and laptop 53092822600, 53103103705, 53109534059, 53118044536, 53122105035 (O1 to O5) | `7af94fca6` | Passed. Replaced, because review round 2 changed the product. Two observations in them were wrong: the empty pistols (R1-F10) and the delivered new named and advanced weapons (R1-F4) |
| Laptop 53162223485 `crafted-saved` (kmtest `test-failed`, 1 of 2) | `9bf786055` | A mistake in the test |
| Laptop 53172562331 (2 of 5) and 53182093803 (4 of 5) `crafted-failures` (both kmtest `test-failed`) | `fe2e47635`, `f061d2a3b` | Mistakes in the test |
| Laptop 53194184016 `crafted-operations` (kmtest `test-failed`, 4 of 5), `20270101T203745Z-umm-0.31.1-supplement-operations` (5 of 6) | `f061d2a3b`, `3e5641c3b` | The click test failed by itself before the first click |
| `20270101T195204Z-umm-0.31.1-supplement-saved` (0 of 3), `20270101T202738Z-umm-0.31.1-supplement-saved` (2 of 3) | `3e5641c3b` | Mistakes in the test. In the first, the game hung on a damaged ID inside the crafting mod |
| `20270101T201350Z-umm-0.31.1-supplement-failures` | `3e5641c3b` | Passed. Replaced, because the next row changed the product |
| `20270101T212108Z-umm-0.31.1-supplement-clicks` (0 of 1) | `3e5641c3b` | A defect in the product, repaired: a failed ammunition order removed this mod's entries. The rest were mistakes in the test |
| `20270101T212430Z-umm-0.31.1-supplement-saved` (2 of 3) | `3e5641c3b` | The turns of the next-turn check started at different moments |
| `20270101T231219Z-umm-0.31.1-supplement-neighbors` (S6, 5 of 6) | `edcae03f4` | One launch, `reforged-guns-fighter`: a mistake in the test |
| `20270101T233824Z-umm-0.31.1-supplement-menu` (2 of 3) | `edcae03f4` | The third launch ended after 13 s, before any mod was loaded: Windows could not load the game's own `steam_api64.dll` at that moment. No check had run. The session was repeated |
| `20270101T235231Z-umm-0.31.1-supplement-fighter` (0 of 1) | `edcae03f4` | The same mistake again in a second place: the cartridge had also dazzled the waiting shooter |
| `20270101T215414Z` to `20270102T002603Z` (S1 to S5, S7 to S9, T1, O6, O7, OR, SR and the repeated menu, switch and fighter sessions) and laptop 53205322507 (`crafted-clicks`), 53214898968 (`crafted-saved`) | `edcae03f4` | Passed. Replaced, because the independent check before round 3 found the defects repaired in `8e38c5991`. None of these sessions had shown them |
| Laptop 53129641477 `alone` (kmtest `test-failed`, 9 of 11) | `6250669e5` | The two older failures, as above. Repeated on the final code as T2 |
| Laptop 53220910598 `crafted-weapons-neighbors` (kmtest `test-failed`, 4 of 5) | `7fe9c77dd` | `upgraded-guns-fighter`: turn-based mode is on by default on the laptop, and the test runner switched it off for other tests only. The game then stood still in its menu mode. That a tutorial window opened it is a conclusion from the code; the log does not say so |
| Laptop 53232694689 `crafted-operations` (kmtest `test-failed`, 5 of 6) | `4b8525987` | `further-changes`: the test ordered the bonding ritual with a caster level that the crafting mod does not use, so the ritual never ended |
| Laptop 53248079469 `crafted-failures` (kmtest `test-failed`, 4 of 5) | `f494b4a9a` | `changed-provider`: the test expected one line a rest where two paid pistol projects wait with the same words |
| Laptop 53261529811 `crafted-saved` (kmtest `test-failed`, 0 of 2) | `f494b4a9a` | The test fired a shot before saving and took only the shooter and the target out of the fight; the game does not save while another party member is still in it. Nothing was saved, so the second launch did not start |
| Laptop 53293618070 `crafted-saved` (kmtest `test-failed`, 1 of 2) | `47551c7f5` | `craftedNextTurn`: the target happened to act before the wielders, and the test took their turn in the same round for the turn in which the bonus must end. Original, copy and the game's own effect of 6 s behaved alike. Both turn orders are now played |
| Laptop 53300156284 `crafted-saved` (kmtest `test-failed`, 1 of 2) | `6dbd65f6b` | `craftedNextTurn`: the order of the first round follows the waiting times and not the initiative that the test had set, and a second fight right after the first one stopped after one turn. Both orders are now parts of one fight |

### Found and repaired

- Named weapon effects compared the held blueprint with the original object, so an upgraded copy lost bonuses. They now follow the exact source that the copy carries, or the exact weapon it was reforged from.
- A timed upgrade could take an identical firearm when the original was missing. It now waits.
- An upgrade dropped a paid infusion. It now moves with its original expiry.
- An upgrade that failed after payment could lose the price or the project. Both are now kept or refunded. The self-review also found that an error in the middle of the guard could drop a waiting project; it is now registered first.
- Crafting support returns when the crafting mod is switched on again in a running game.
- With the Supplement: unsafe gun conversions are refused before payment, rules that cannot work are left off and named, and a gun gets only looks of its own type.

Found through review round 2 and repaired in `3cdfd01da`, `9bf786055` and `10c434f3d`:

- The two empty pistols of the pair test after a restart (R1-F10) came from a defect of this mod, not from the save. The game removes a round's record
  when a gun goes into a hand. This mod puts it back, but it read a list that the game renews once a frame. The old test loaded the pistols and put them in
  the hands in one frame, and read the same outdated list before the save. The crafting mod also makes a gun and puts it in the hand in one frame; that an
  upgraded gun in a hand lost its round that way follows from the code and was not observed before the repair. This mod now reads the live records.
- A new named weapon or advanced firearm that is made without the menu is refused at the handover (R1-F4). Before, only changes of an existing item were checked there.
- A named weapon may become a Pistol, Musket or Blunderbuss (R2-F1). Before, the finished gun was refused after the payment.
- A damaged generated ID no longer counts as a named weapon (R1-F5).
- If putting the original back fails, the message says what was reached, and the price or the project is settled to match (R1-F1).
- If the crafting mod lacks a member that the guard needs, paid firearm projects wait and can be cancelled (R1-F6).
- One failed ammunition order removed all of this mod's crafting entries until the next start (found by the new click check for R1-F9).

Found by an independent check before review round 3 and repaired in `8e38c5991`:

- A named weapon that had been reforged could not be upgraded any further in the Supplement's window. The window writes no description for a further
  quality, and the key that names the original was lost with it. This mod hands the key on there (R2-F1).
- A bonded weapon that was neither in the inventory nor in the stash could be paid for and was then reported as lost. It is refused before payment.
- A project that a bonding ritual cancelled and refunded in the same pass came back. It stays cancelled.
- An off-hand pistol could never become a two-handed weapon, because the game puts that into the main hand. It now does, and the main weapon goes to the inventory.
- When nobody could say which of two items counts, the crafting mod still reported success. Now only the warning appears.
- A failure of the ammunition panel was overlooked after an earlier order in the same game. One waiting project was announced once for each character that rested.

### Known limits

- A damaged ID of a crafted item can hang the game inside the crafting mod's own pattern, in both mods, with or without this mod. Neither writes one itself.
- A firearm that was dropped, saved, reloaded and picked up again may not be recognized by its project. Cancel the project for a refund.
- The Supplement can turn a gun into any other weapon and back for the plain price of the new type. This change keeps that rule; it is the owner's decision.
- v0.0.222 itself dropped a paid infusion during an upgrade. This version cannot bring back one that is already gone.
- Boughkeeper's bonus ends by the game's clock. If it was won in real time just before the fight changed to turns, it may last one turn longer. Won in a round before the wielder's own turn, it also outlasts that turn, because all turns of a round start at the same moment of that clock. The unmodified weapon and the game's own effects of 6 s do the same; its description says "until the start of your next turn".
- If an upgrade fails and the original does not fit back into its slot, it is in the inventory, no longer equipped. If it cannot be put back at all, only a message says so.
