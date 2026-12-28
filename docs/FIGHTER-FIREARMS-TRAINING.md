# Weapon Training (Firearms)

**Status:** in review, not released. Mission: [missions/FIGHTER-FIREARMS-TRAINING-MISSION.md](missions/FIGHTER-FIREARMS-TRAINING-MISSION.md).

## For players

A Fighter can choose Firearms wherever the game offers a new weapon group: at levels 5, 9, 13 and 17. From level 9 on, the
game also lets the Fighter raise one group already known by 1, and that can be Firearms.

- **Bonus:** +1 attack and +1 weapon damage per rank with pistols, muskets and blunderbusses, named and magical ones included.
- **Gloves of Dueling:** +2 more, as with any other group. As with the other groups, take the gloves off and put them on again
  if you choose a new group while wearing them.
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
  decides: exactly one marker, one of the three kinds, a ranged weapon, and not the club form.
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
| Both 1, Gloves of Dueling put on | 17 / 3 | 17 / 3 |
| Both 1, gloves taken off | 15 / 1 | 15 / 1 |
| Both 1, taken while the gloves are worn | 15 / 1 until they are put on again | the same |

A nodachi and a two-handed firearm swung as a club keep their numbers in every row. Gun Training (Pistol) alone gives the pistol
+4 damage (Dexterity 18); with Firearms 1 it has +1 attack and +5 damage.

## Evidence

All game checks ran on DATA in the disposable copy of the game, none on the laptop.

| Case | Result | What was seen |
| --- | --- | --- |
| B01 Choice | PASS | 0.0.221 offers no Firearms. The new build offers it at 5, 9, 13 and 17. Two-Handed Fighter, Tower Shield Specialist and Call of the Wild's Drill Sergeant have no such choice, as before |
| B02 Order | PASS | Firearms first: rank 1, 2, 3, 4 at 5, 9, 13, 17. First taken at 9: 1, 2, 3. No missing or double choice |
| B03 Bonuses | PASS | The table above, with equal and unequal ranks |
| B04 Gloves | PASS | +2 once, gone when taken off. Training taken while the gloves are worn counts only after they are put on again; a trained crossbow behaves the same |
| B05 Real shots | PASS | Pistol, musket, blunderbuss and a Reliable Pistol +1, on a normal hit and a critical: +1/+1 each time. A light crossbow gets nothing. A blunderbuss volley: +1/+1 on each of two targets. A full attack with a pistol in each hand: +1/+1 on each shot |
| B06 Other classes | PASS | It adds to Gun Training once. A Gun Chemist with no ordnance can fire no more than before |
| B07 Other damage | PASS | An infused shot: +1 on the weapon's damage only, the ordnance keeps its 4d6+4. Nodachi and club unchanged |
| B08 Call of the Wild | PASS | The same numbers with and without it, and the club keeps its two-handed training |
| B09 Weapon Focus Plus | PASS | Weapon Focus stays per kind with and without it. Point-Blank Master and Snap Shot still ask for the right kind |
| B10 Saves | PASS | Load, Gunslinger module off and on again, retraining away and back. A Crossbow Fighter saved by the released 0.0.221 loads unchanged and can take Firearms at 13 |
| B11 Publication | PASS, offline | Repeated publication, a conflicting identity and a failure halfway, in the domain suite |
| B12 Belt | PASS | Bombs 8 to 12, ordnance 8 to 8 |

- **Builds.** The new build is the candidate of commit `cf88c2b33`. The test code for the attack sessions and the released save
  was finished after that candidate and is committed after it; no product file changed.
- **One rerun.** The first Point-Blank Master and Snap Shot run failed because its single control shot with a bow rolled a
  natural 1. The second run passed.
- **Not shown:** the level-up screen was driven by the test code, not by hand, and nobody has judged the icon and text in the game.

## Draft update for the reporter (not sent)

> Fighters will be able to choose Weapon Training (Firearms) in a coming version, like any other weapon group. It covers
> pistols, muskets and blunderbusses, and Gloves of Dueling improve it. It adds to Gun Training. You still need grit or
> Alchemical Ordnance to fire.
>
> Characters who already have their weapon groups keep them. Take Firearms at the next choice, or retrain. Weapon Focus stays
> separate for each kind of firearm, and the Bombardier's Utility Belt adds bombs but no Alchemical Ordnance. Both are intended.
