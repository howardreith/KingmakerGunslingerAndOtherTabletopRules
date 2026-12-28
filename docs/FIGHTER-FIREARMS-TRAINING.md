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

