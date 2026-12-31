# Craft Magic Items compatibility: evidence

Mission: [CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md](missions/CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md).
Base: `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222).

Profiles: **S** Supplement 2.0 with Call of the Wild. **O** original Craft Magic
Items 2.1.0. **T** neither. **X** Supplement 1.2.1 Test Copy.

The Supplement 2.0 archive (Nexus mod 374, file 2984, 167830 bytes, SHA-256
`3d1343ffa8d3cea653fdb8f8f2a4992141514e3f348621400910826f171abdb9`) is the one the
mission names. It holds 20 files. Its mod ID is `CraftMagicItemsSupplement` and its own
version number is 1.2.0. X was not available.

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
- The one-handed katana penalty is read from the attack roll with a shield in the other hand. The old check held a dagger there and measured the two-weapon penalty instead, also in N1 and N2. Its expected number, 4, stays.

A balance point for the owner: the Supplement lets a gun become any other weapon and back for
the plain price of the new type. This change keeps that rule.

## Results

The tested product code is `910f85a18`; later commits change records only.
All native sessions ran on DATA in the isolated game copy with game 2.1.7b and Unity Mod Manager 0.31.1.
Each one put the owner's files and settings back and verified them.

| Ref | Session record | Commit | Result |
| --- | --- | --- | --- |
| N1 | `20261231T091533Z-umm-0.31.1-crafted-weapons` (O) | `910f85a18` | PASS, 2 launches, 247 s |
| N2 | `20261231T091956Z-umm-0.31.1-crafted-weapons-cotw` (O with Call of the Wild) | `910f85a18` | PASS, 2 launches, 312 s |
| N3 | `20261231T092525Z-umm-0.31.1-cmi-bugfixes` (O with Kingmaker Bugfixes) | `910f85a18` | PASS, 4 launches, 289 s |
| N4 | `20261231T065822Z-umm-0.31.1-alone` (T) | `f7d8e4e9e` | FAIL, 9 of 11 launches passed |
| N5 | `20261231T071401Z-umm-0.31.1-alone-two-released` (T, released v0.0.222) | `bfa1090a6` | FAIL, both launches, same observations as N4 |

The two N4 failures are `gunslinger-creation-commit` (`actionFactsExact=False`) and `paper-cartridge-full-attack`
(`attempted=2;succeeded=0`). N5 shows that the released v0.0.222 fails them in the same way, so this change did not cause them.
They are not repaired here.

Identities:

- N1 to N3 candidate: package `2e62b91f8c1a6b5c298e9108b05aac2f97eff10687fbb63946b7c7fab73b8c01`, DLL `1951406764c5d3b06abb76eab8bcb5f2183a4f12805de77092234d461163b580`, test harness `095b9248a130b08c9c12ea0c10265e0b11444909e3b1c5b9d9a665a194c327c5`.
- N4 candidate: package `024ca8f7e44b91d40bf9122ab9101db59f34914ea8026a867a727c4231778797`, DLL `921c7b566cd4a34e350a917d9f943ee896641ccd9c5f643b9d99704e6f985ec5`. The only product change after it is inside the guard that runs with a crafting mod, so T was not repeated.
- CraftMagicItems 2.1.0 `f7c06f32f18932e67bd8e36fa380bf593ec1e88a262c9f9ddb0812bc1d8b209a`. This is not the source build `4ae2da61...` of the older report.
- CallOfTheWild 1.14.4c-2.1 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`, ZFavoredClass 1.3.1 `dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c`.

"D" is the domain suite: 3,563 registered, 3,562 passed, 0 failed, 1 not applicable at `910f85a18` (91 s). The sealed v0.0.222 source
check refuses any unreleased branch, so the suite ran without it; the candidate build passed its development form. There the focused gate passed for
`craft-magic-items` (20), `eastern-weapons` (18), `elven-branched-spear` (30), `gun-chemist` (92) and `fighter-firearms` (5).

Native here means the running game. N1 and N2 call the crafting mod's own methods; N3 draws its real panels. No session clicked
its buttons with a mouse.

**Every S cell is BLOCKED on the Supplement 2.0 archive.** The status column is for O and T.

| ID | Observed with O (or T) | Evidence | O / T | Still open |
| --- | --- | --- | --- | --- |
| C01 | One active provider, version 2.1.0, with the staged DLL above | N1-N3 | PASS | S; module MVID not recorded |
| C02 | Not applicable to O | none | S only: BLOCKED | The whole row |
| C03 | O crafts, saves and reloads. T: 9 of 11 pass, 2 fail as in v0.0.222 | N1-N5 | PARTIAL | The two older T failures |
| C04 | One graph after repeated finalization. Absent, rejected and disabled shapes | N3, D | PARTIAL | Late start and failed start in the running game |
| C05 | +2 initiative on original and copy, also after a fresh load | N1, N2 | PASS | S |
| C06 | Nothing from an ordinary hit; +1 AC after a critical hit with the copy; gone seven seconds later | N1, N2 | PASS | S |
| C07 | +1 AC in one hand, gone in two; damage in two hands as the original | N1, N2 | PASS | S |
| C08 | Cleave hurts 2 with a greatsword, 3 with original and copy. Force damage 0 without Power Attack, 1 with | N1, N2 | PASS | S |
| C09 | Sheathed copy and look-alike 0; two together count once; right after each of four kinds of form | N1, N2 | PASS | S |
| C10 | Create Pistol, Musket, Blunderbuss. Upgrade an owned Advanced Rifle. Advanced Revolver neither. Named weapons upgrade only | N1-N3, D | PASS | S |
| C11 | Batches of 20 for 20, 2 and 24 gp; a timed batch finished; a cancelled one refunded; an older project moved to target 5 once | N3, D | PASS | S |
| C12 | Reliable +1, caster level 8, 9,300 gp; a natural 1 does not break the copy. Seeking decides a blurred shot. Reliable refused on a non-firearm | N1-N3 | PASS | S recipes |
| C13 | Battered owner and 22 gp price kept through two upgrades (sound copy 825 gp). Misfire breaks the copy; a new upgrade leaves it Broken; reload and repair work; it fires | N1, N2 | PASS | S |
| C14 | O has no such operation: its DLL and data have no text for it | DLL inspection | S only: BLOCKED | The whole row |
| C15 | As C14 | DLL inspection | S only: BLOCKED | The whole row |
| C16 | Refused transfer keeps firearm and project; cancel returns the exact 100 gp; a failed instant craft returns its price | N1-N3 | PASS | S |
| C17 | Copies, infusion, repaired pistol and a stashed project are right in a fresh process | N1, N2 | PARTIAL | A save written by an older release |
| C18 | Once and twice upgraded copies count as owned in bag, stash and weapon set; an unrelated copy does not | N1, N2, D | PARTIAL | Ledger and Moonlit Fork history with a copy in the running game |
| C19 | Longsword, armor, shield, Black Tentacles scroll and Magic Missile scroll made normally | N1, N2, D | PARTIAL | A disabled module in the running game |
| C20 | Nothing run. X was not available | none | BLOCKED | O to S switching, refund, X |
| C21 | Gates above | D | Open until review | Independent review |
| C22 | Every session restored and verified | N1-N5 | Open until handoff | Review and remote handoff |
| C23 | Nothing from an ordinary hit; +1 AC after an opportunity hit with the copy; gone seven seconds later | N1, N2 | PASS | S |
| C24 | Twin untouched, project waits without owed days, finishes when the original returns. The second of two stashed twins is found after a fresh load | N1, N2, D | PARTIAL | Swapping hands between start and finish |
| C25 | Both cartridges and a paid infusion stay loaded through an upgrade. The recipe list has neither | N1-N3 | PARTIAL | Firing each from the upgraded gun |
| C26 | Same record and expiry on the copy; spent once by a real shot, as an ordinary pistol; an expired one dropped with the round kept | N1, N2, D | PARTIAL | An older record, and captured bomb gear, in the running game |
| C27 | Fighter training +1 attack and damage on pistol and copy, 0 on an upgraded crossbow. The katana copy equals the original in both grips | N1, N2 | PARTIAL | Snap Shot with Call of the Wild and an upgraded pistol |

### Found and repaired

- Named weapon effects compared the held blueprint with the original object, so an upgraded copy lost bonuses. They now follow the exact source that the copy carries.
- A timed upgrade could take an identical firearm when the original was missing. It now waits.
- An upgrade dropped a paid infusion. It now moves with its original expiry.
- An upgrade that failed after payment could lose the price or the project. Both are now kept or refunded. The self-review also found that an error in the middle of the guard could drop a waiting project; it is now registered first.

### Known limits

- A firearm that was dropped, saved, reloaded and picked up again may not be recognized by its project. Cancel the project for a refund.
- One laptop run (`4354490a7`, HOWARD-LAPTOP, manager 0.32.4) failed before the test turned off turn-based mode there. It was not repeated.
- Earlier development runs failed on mistakes in the test scripts and are kept in the evidence folder. The final scripts passed in full.
