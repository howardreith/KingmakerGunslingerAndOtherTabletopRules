# Weapon Training (Firearms)

**Status:** in review, not released. Mission: [missions/FIGHTER-FIREARMS-TRAINING-MISSION.md](missions/FIGHTER-FIREARMS-TRAINING-MISSION.md).

## For players

A Fighter can choose Firearms wherever the game offers a new weapon group: at levels 5, 9, 13 and 17. From level 9 on, the
game also lets the Fighter raise one group already known by 1, and that can be Firearms.

- **Bonus:** +1 attack and +1 weapon damage per rank with pistols, muskets and blunderbusses, named and magical ones included.
- **Gloves of Dueling:** +2 more, as with any other group. If you choose a *new* group while wearing them, take them off and put
  them on again to get the +2 for it. The game does the same with Crossbows. Raising a group you already have needs no such step.
- **Gun Training** is a separate Gunslinger feature: Dexterity to damage with one kind of firearm. A character with both gets
  both.
- **Not included:** proficiency and permission to fire. Firing still needs class grit or Alchemical Ordnance. A Gun Chemist
  may fire ordinary rounds with no ordnance left, as before.
- **Weapon Focus and similar feats** still belong to one kind of firearm. Crossbow Training still gives firearms nothing.
- **Extra damage** from infused rounds, splash, poison and cartridges does not grow. A gun swung as a club is not a firearm
  attack and gets nothing from this group.
- **Existing characters** keep the groups they have. Take Firearms at the next choice, or retrain.
- **Bombardier's Utility Belt** is unchanged: it adds bombs, not Alchemical Ordnance.
- **Saves:** a character who has taken the group needs this mod, as with every other choice from it. With the Gunslinger module
  off, the choice is no longer offered, and characters who have it keep it.

**The tabletop rule differs.** On the tabletop, every group you already have goes up by 1 at levels 9, 13 and 17. In
Kingmaker only the one you pick does. Firearms follows Kingmaker, like the other groups.

With Call of the Wild, its Advanced Weapon Training choices ask for one of the game's own groups. Firearms alone does not
count for them, and no new options were added.

## How it works

`Feats/FighterFirearmTraining.cs` registers one feature (`f47b94d0eb924f21a4c536e584739edf`) in the native weapon training
feature group. The two native selections (`b8cecf4e5e464ad41b79d5b42b76b399` and `5f3cc7b9a46b880448275763fe70c0b0`) offer and
advance it, and the gloves raise its rank, with no schedule or glove rule of our own.

- **Which weapons:** the game's list of groups is fixed, and "none" is not a group for firearms. The weapon's own firearm marker
  decides: exactly one marker, one of the three kinds, a ranged weapon, and not the club form. The Test Musket, a tool of
  development that players never get, is left out by its identity.
- **Bonus:** one component adds the rank once to the attack bonus and once to weapon damage, in the way the native group
  components do.
- **Rank query:** a late postfix on `UnitPartWeaponTraining.GetWeaponRank` answers for firearms, with or without Call of the
  Wild. The separate Call of the Wild postfix gives the same answer from the same function, so their order does not matter.
  A two-handed firearm swung as a club keeps Call of the Wild's two-handed training.
- **Publication:** once, on the first update, after every mod's library work. Both selections change or neither does. If it
  fails, the log names the failure and the rest of the mod goes on.

## Before and after

Real numbers from the game for one test Fighter: attack bonus / flat weapon damage.

| Choice | Pistol, musket, blunderbuss | Light and heavy crossbow |
| --- | --- | --- |
| No training | 14 / 0 | 14 / 0 |
| Crossbows 1 (0.0.221 and now) | 14 / 0 | 15 / 1 |
| Firearms 1 (new) | 15 / 1 | 14 / 0 |
| Firearms 3, Crossbows 1 | 17 / 3 | 15 / 1 |
| Firearms 1, Crossbows 3 | 15 / 1 | 17 / 3 |

A nodachi keeps its numbers in every row, and so does the Test Musket. Gun Training (Pistol) alone gives the pistol +4 damage
(Dexterity 18) and the musket nothing; with Firearms 1 the pistol has +1 attack and +5 damage, the musket +1 and +1.

Gloves of Dueling on a Fighter who levels up normally. Each number is the gain on attack and damage over the same Fighter with
Bows; a Fighter with Crossbows and a crossbow has the same numbers in every row.

| Step | Firearms with a pistol |
| --- | --- |
| Level 4, gloves worn; then level 5 opened, Firearms picked, and cancelled | 0 / 0 |
| Level 5 taken with the gloves worn | 1 / 1 |
| Gloves off, on again, off | 1 / 1, 3 / 3, 1 / 1 |
| Level 9, Firearms raised with the gloves worn | 4 / 4 |
| Gloves off, on again | 2 / 2, 4 / 4 |

## Evidence

All game checks ran on DATA in the disposable copy of the game, none on the laptop. [evidence/fighter-firearms](evidence/fighter-firearms)
holds the extracts: `sessions.json` lists every session in order, failed ones too, with the exact files, times and whether the
machine was restored; `cases.json` holds the rows behind this table. `extract.py` copied them from the sessions' own records.

Shots were compared between two characters of the same build, one with Firearms and one with Bows, under the same dice. The
comparison looks at each attack roll, hand, target and damage packet. It fails if the bonus is missing, doubled or on another packet;
that was tried with altered records.

| Case | Result | What was seen |
| --- | --- | --- |
| B01 Choice | PASS | 0.0.221 offers no Firearms. The new build offers it at 5, 9, 13 and 17, once in each of the two lists. Two-Handed Fighter and Tower Shield Specialist have no such choice, as before |
| B02 Order | PASS | Firearms first: rank 1, 2, 3, 4 at 5, 9, 13, 17. First taken at 9: 1, 2, 3 |
| B03 Bonuses | PASS | The first table. 40 of 2,172 weapons in the game count, all of them released firearms. A battered musket counts, the Test Musket does not |
| B04 Gloves | PASS | The second table |
| B05 Real shots | PASS | Pistol, musket, blunderbuss, a named pistol, a musket +1, a battered and a flaming pistol: +1/+1, also on a critical. A light crossbow: 0. A pistol in each hand: +1/+1 on both shots. A cone on two targets: +1/+1 on each |
| B06 Other classes | PASS | Fighter 5 / Gunslinger 5 through normal level-ups: it adds to Gun Training once. The Fighter 5 before that has no proficiency and may not fire. A Fighter / Gun Chemist fires an ordinary round with 0 ordnance left and still has 0 |
| B07 Other damage | PASS | Infused shots, also with a flaming pistol and as a cone: +1 on the bullet only; ordnance 2d6+4, splash 6 and flaming 1d6 stay the same. A natural 1 breaks a trained and an untrained character's gun alike |
| B08 Call of the Wild | PASS | The same numbers in every table and shot. Both lists equal those of 0.0.221 plus Firearms. Its Advanced Weapon Training at 9 is open to a Crossbows Fighter, as in 0.0.221, and closed to a Fighter with Firearms only. A club keeps its two-handed training. Drill Sergeant has no such choice, as before |
| B09 Weapon Focus | PASS | Five weapons (three firearms, two crossbows), with and without Weapon Focus Plus: Weapon Focus (Pistol) helps the pistol only. Point-Blank Master and Snap Shot still ask for the right kind |
| B10 Saves | PASS | Load, Gunslinger module off and on again, retraining away and back; a cancelled choice leaves nothing. A Crossbow Fighter saved by the released 0.0.221 loads unchanged and can take Firearms at 13 |
| B11 Publication | PASS, offline | Repeated publication, a conflicting identity and a failure halfway, in the domain suite |
| B12 Belt | PASS | Daily maximum with the belt on: bombs 8 to 12, ordnance 8 to 8 |

- **Spellstrike, reaction shots, poison and special cartridges** were not measured one by one with the training. Their extra damage
  is a separate packet or a separate damage event, and the bonus goes to the weapon's own damage only, as the infused shots show.
  Reaction shots with the feats were run in the game without comparing the training.
- **Builds.** The new build is the candidate of commit `7d45a5084`. The domain tests ran in the focused gate with the filter
  that selects nearly all of them, not as the complete suite of a release.
- **Failed sessions** are in the list with their reasons. One fault was in the product: the first candidate had no icon. The others were faults of the
  tests, among them a natural 1 of a control shot and a companion who joined in with a fire blast.
- **Not shown:** the level-up screen was driven by the test code, not by hand, and nobody has judged the icon and text in the game.

## Draft update for the reporter (not sent)

> Fighters will be able to choose Weapon Training (Firearms) in a coming version, like any other weapon group. It covers
> pistols, muskets and blunderbusses, and Gloves of Dueling improve it. It adds to Gun Training. You still need grit or
> Alchemical Ordnance to fire.
>
> Characters who already have their weapon groups keep them. Take Firearms at the next choice, or retrain. Weapon Focus stays
> separate for each kind of firearm, and the Bombardier's Utility Belt adds bombs but no Alchemical Ordnance. Both are intended.
