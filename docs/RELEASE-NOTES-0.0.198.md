# Tabletop Added Rules v0.0.198

This stable release brings the Sprint 7 presentation and audio repairs for several Expanded Summoning creatures. It
changes no rules: no creature's statistics, attacks, saves, damage, conditions or actions differ from v0.0.197. Every
identity from v0.0.197 is unchanged and none is appended, so existing saves keep their references. Unity Mod Manager
0.31.1 or newer is still the minimum.

## Creature models

- **Nalfeshnee.** The wing roots had collapsed, zero-area triangles and inside-out membranes where the wings join the
  body. The model is rebuilt from its generator with every part facing outward and no degenerate triangles.
- **Salamander.** A few surface normals at a waist pleat and on the left-hand fingers pointed the wrong way, so those
  spots were lit wrongly. They are repaired from the original model input.

## Action windows

- **Trample and Overrun.** On summoned creatures that have them, the action's description window and its on-screen
  window read "Target point within 0 ft. feet." and listed the school as "None". They now read "Target point within twice this
  creature's speed." and show no school. What the actions do is unchanged.

## Sounds and effects

- **Ankylosaurus tail.** Each tail strike that hits now plays one impact sound on the creature it hit. Misses, and
  attacks interrupted before they resolve, play none.
- **Dust Mephit breath.** The breath used to show the Ice Mephit's frost cone. It now shows the same cone recoloured to
  dust. The colour change applies only to that breath and is undone afterwards; other cold cones are untouched.
- **Trumpet Archon.** The Trumpet Blast keeps its existing sound. It plays once per blast and none on a cancelled
  cast.

## Build

The mod is now compiled against the pinned Unity Mod Manager 0.31.1 files in every build route, not whichever loader is
installed on the build machine. The minimum loader version is unchanged.

## Existing saves

Nothing in this release changes, adds or removes any identity, and no rule changes. No save migration is needed.

## Disclosed open items

- **Tested in a disposable copy of the game.** Before release, a development build of exactly this source was tested in
  a disposable copy of the game, on Unity Mod Manager 0.33.0 with no other mods. That covered the Ankylosaurus sound,
  the Dust Mephit breath and the clean-up and lifetime of summoned Ghaeles. The appearance of the models and effects
  was checked on earlier development builds with the same models and the same recolour.
- **Controller mode.** The new Trample and Overrun text was checked in the desktop windows. The gamepad window uses the
  same text but was not displayed in testing.
- **Ghaele.** The Ghaele's looping coloured band is the game's own animation for that body; it removes no surface and does
  not shorten the summon. A report of a growing dissolve from October could not be traced to a cause.
- **Mephit breaths and allies.** Mephit breaths still roll a Reflex save for every creature in the cone, allies
  included. Allies take no damage and no condition, but the save appears in the combat log. This is unchanged.
- **Earlier items.** The disclosures in the v0.0.197 notes still stand, unchanged.
