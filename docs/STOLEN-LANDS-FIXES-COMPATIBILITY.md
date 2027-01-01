# Stolen Lands Fixes

**Status:** in review, not released. Mission: [missions/SLF-COMPATIBILITY-MISSION.md](missions/SLF-COMPATIBILITY-MISSION.md).
Every case, with its run: [evidence/slf-compat/ledger.csv](evidence/slf-compat/ledger.csv).

[Stolen Lands Fixes](https://www.nexusmods.com/pathfinderkingmaker/mods/512) repairs errors of the base game. It is optional. This mod
does not need it, contains none of its files, and changes none of its settings. Tested with version 1.0.0 from Nexus, all options at
their defaults, with either mod loading first.

## What was wrong up to 0.0.223

Both mods change or use Daze. Stolen Lands Fixes gives a target that fails its save against Daze one minute of immunity to it. This
mod's Lillend azata has its own Daze with its own minute of immunity.

- **Stolen Lands Fixes loading first: this mod did not start.** It copied the game's Daze and expected its original form.
- **This mod loading first:** both started, but each immunity stopped only its own spell. A wizard and a Lillend could daze the same
  target in turn.

## What happens now

- The Lillend's Daze is built from this mod's own parts. What another mod does to the game's Daze no longer matters for starting.
- With the Daze option of Stolen Lands Fixes on, a target has **one** minute of immunity to both spells, whoever cast first. The
  second spell cannot be aimed at it. If both casts are already under way, the later one has no effect. It does not extend, renew or
  replace the first immunity.
- With that option off, with Stolen Lands Fixes switched off, or without it, everything is as in 0.0.223.
- With this mod's Expanded Summoning switched off, the game's Daze is exactly as Stolen Lands Fixes leaves it.

The check looks at the finished spells in the game, not at a version number or a file. If a later version of Stolen Lands Fixes works
differently, its spell is left alone, the Lillend keeps its own immunity, and the log says once what did not fit. Code:
`Summoning/StolenLandsDaze.cs`, `Summoning/StolenLandsDazeContract.cs`, `Blueprints/ExpandedSummoningSpecialBuilder.Daze32.cs`.

## Effects together

- **Animate Dead in turn-based combat.** Stolen Lands Fixes makes it a summoning spell. This mod lets creatures from a
  standard-action summoning spell act right after their caster, in the round they appear. So the skeletons now always do that. With
  Stolen Lands Fixes alone, their initiative decides whether they still act in that round. They get one turn in each round and last
  as long as before. Jaethal's own Animate Dead is an ability, not a prepared spell, and is not affected.

## Errors in Stolen Lands Fixes itself

Both also happen without this mod, which does not repair them.

- **A save made while a creature has its one-minute Daze immunity does not load.** Wait a minute of game time after a Daze before
  saving, or switch off its Daze option before playing (this was not tested as a repair for a save that already fails).
- **Internal Fortitude of the Stalwart Defender:** with both the stance and a rage active, the first to end removes the immunity to
  sickened and nauseated for both.
