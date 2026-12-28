# Black Tentacles

A 4th-level conjuration for Wizards, Sorcerers and Magi. With Call of the Wild it is also on the Arcanist, Bloodrager, Psychic,
Spiritualist, Summoner and Witch lists.

## What it does

Black tentacles fill a 20-foot radius at medium range for one round per caster level. They grab **everyone** inside, including your own
party and you. Nobody gets a saving throw, and spell resistance does not help.

- **When they attack:** when you cast the spell, at the start of each of your turns, and whenever a creature enters.
- **The roll:** one d20 + your caster level + 5 for the whole field, against each creature's Combat Maneuver Defense. Against a creature
  they already hold they get another +5. A natural 1 always fails and a natural 20 always succeeds.
- **A success** deals 1d6 + 4 damage and holds the creature. Damage reduction does not help.
- **The ground** is difficult terrain for as long as the field lasts.

Your Strength, feats and spell DC do not matter. Only your caster level does.

## If you are held

You can't move, use two-handed weapons, reload a firearm, fight with two weapons or make attacks of opportunity. You take -4 Dexterity
and -2 on attack rolls. You can still attack with a one-handed weapon. You can also cast, with a concentration check against 15 + the tentacles' caster
level + the spell's level; if you fail, you lose the spell. Abilities that fire or swing a two-handed weapon, such as Scatter Shot or Dragon's Breath with a
blunderbuss, can't be used either. You can fire a loaded pistol, but you can't reload any gun, because loading takes a second hand.

If the tentacles catch you during a full attack, a swing or shot already under way finishes. While the hold lasts, you skip later
two-handed swings and strikes with a second weapon. You can still make the remaining one-handed attacks on schedule.
If you fire your main pistol and get caught before your other pistol starts to fire, the other pistol stays loaded.
On your next full attack, you can fire that pistol if your main pistol is empty. The usual off-hand penalty applies.
If you can't fire your main pistol at all, you can still swing a sword in your other hand without a two-weapon penalty.

- **Escape Grapple** appears on the action bar each time you are grabbed. It costs a standard action and provokes nothing. You need at least 15 + the caster level on a grapple or Mobility check.
  The tooltip shows the number you need right now. The game uses whichever gives you the better chance. If you stay in the field, the next round can grab you again.
- **Escape Grapple (Auto)** starts on with each new hold. In real time you try again when you have a standard action, after any
  legal attack or spell you ordered. Switch it off to save that action. In turn-based play you choose every attempt yourself.
- Outside combat you get one try every six seconds, even if another field takes hold of you in between.

Enemies that are held and have nothing better to do try to break free too.

## While riding

With **Kingmaker Mounted Combat** (0.2.22 or later), a caught mount
automatically spends its own standard action trying to escape each turn, even with an enemy in reach.
In real time it tries as soon as that action is available.
You can leave the rider idle. You can also attack, cast or try to escape with the rider's own action.
Turning off the rider's **Escape Grapple (Auto)** leaves the mount's attempts alone.

If both of you are caught, each has to escape separately. If only the rider is caught, the mount can still attack
in place. Dismounting leaves a caught horse in the tentacles.
An unmounted companion takes its ordinary turn.

You and your mount must both be free before you can ride away. While the tentacles hold either of you, the pair stays
where it is: no walk, no free step, no charge, and no approach to a distant enemy. In turns a refused move costs
nothing, and an attack or an escape you have already ordered goes on. The ground remains difficult terrain.
In real time a move ordered while one of you is held waits, and the mount sets off once both are free.
In turns, escaping costs the horse's standard action and gives the pair no extra movement.

Mounted Combat 0.2.22, 0.2.23 and 0.2.30 can refuse every move a mounted pair is given in turn-based combat, with or without
this spell. That is a fault in Mounted Combat, not in the tentacles. Version 0.3.1 repairs it.
By its source 0.3.0 still has the fault. We have not run that version.
With 0.3.1 a mount that has escaped can still ride on with its own move action in the same turn.

Mounted Combat is optional. If you have it installed, look for `mounted.ready` in the startup log
to check that it was found. No particular version is needed. If an update of Mounted Combat removes something this
spell uses, automatic mounted escape stays off and `mounted.unavailable` in the log names what is missing.

## Who is safe

- Swarms, incorporeal creatures and anything immune to grapples or combat maneuvers.
- Anyone with **Freedom of Movement**. If you get it while you are held, your next Escape Grapple can't fail, and the tentacles let go by
  themselves at the next round.

Flying creatures can still be caught. **Wings of Air** lets you cross the field at normal speed until a tentacle grabs you.
Gaining or losing flight while you stay in the same place changes the terrain penalty. It never breaks a hold or gives the
tentacles an extra attack. **Feather Step** also protects your movement.

The combat log shows the grapple roll against CMD. A message about difficult terrain applies only to movement.
An immunity to the grapple gets its own message.

## Ending it

Dismissing a field costs a standard action. Point at the field you want gone. It lights up and shows how long it would still last.

- **With Call of the Wild**, use **Dismiss Spell**. This includes CowWithHat's extension for releasing dominated creatures.
  If your caster lacks that command, use **Dismiss Black Tentacles** instead.
  Point at unoccupied ground to dismiss an area. Where several of your spells overlap, the one that lights up will end.
  Aim at a spot only one covers to choose another.
- **Two of your fields on the same spot** share the ground around their center. Move the pointer around the center and each lights up in turn,
  marked "1 of 2 here".
- **Without a compatible Dismiss Spell**, **Dismiss Black Tentacles** appears while one of your fields is out, with the same icon. Where several overlap,
  the one whose center is nearest goes first. You must be able to speak.

Dispel Magic cast on the area can end a field as well.

The field does not need you. It stays if you fall unconscious, die or leave the fight.

## Several fields at once

A creature standing in more than one field is attacked by only one: the one with the highest caster level, or the newest if they are
equal. The others leave it alone until that one ends, and then act at their own next round.

## The scroll

Caster level 7, 700 gp before the supplier's prices. The arcane scroll supplier has five. In a game that was already under way they arrive
the next time you trade there, once. The scroll can be copied into a spellbook.

Put it in a belt slot to read it. *Use* in the inventory plays the error sound and costs nothing, because the game can't aim a spell from
there. That is true of every scroll that needs a target area. If the open character can't read the scroll but a companion can, the companion
reads it on the open character, again as with every such scroll. So don't press *Use* there by accident.

## Turning it off

"Black Tentacles spell" in this mod's settings. The change applies after a restart. Turned off, nobody can learn or cast it. A field that is
already out in a saved game still runs its course.

If another mod already gives player characters its own Black Tentacles spell with a field that grabs creatures, this one is not offered. Something
that only has the name changes nothing. If Black Tentacles fails to load, the settings panel points you to the mod log.
