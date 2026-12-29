# Tabletop Added Rules v0.0.222

## Translated versions of Call of the Wild and Favored Class

Earlier versions accepted only one exact file of Call of the Wild 1.14.4c and of Favored Class 1.3.1 for the features below. A translated or rebuilt copy was refused even if only its text was different. The mod now checks the code that each feature depends on.

These features are now decided separately, so a problem with one no longer turns off the others:

- the favored class rewards
- the combined Toxicant / Gun Chemist archetype
- the Urban Barbarian status text (the archetype itself always works)
- the repair for Call of the Wild's action bar error with spontaneous spells

If something is refused, the log names the feature and the reason. A copy whose code really was changed can still be refused.

**We don't have the Chinese versions that a player reported, so we can't promise that they pass.** If a feature stays off with them, please report the line from the log.

## Fighter: Weapon Training (Firearms)

Fighters can now choose Firearms as a weapon group, at the same levels as the other groups (5, 9, 13 and 17).

- +1 attack and +1 weapon damage per rank with pistols, muskets and blunderbusses.
- Gloves of Dueling improve it by 2. If you choose the group while wearing them, take them off and put them on again. Other new groups need the same.
- It adds to the Gunslinger's Gun Training.
- It gives no proficiency, and firing still needs class grit or Alchemical Ordnance.
- Characters who already chose their groups keep them. Take Firearms at the next choice, or retrain.
- With the Gunslinger module off, nobody can newly choose it. Characters who have it keep it and can still raise it.
- With Call of the Wild, Firearms alone does not open its Advanced Weapon Training.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,034 existing blueprint identities are kept, and one is added for the new weapon group. A character who has taken Firearms needs this version or a later one.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,553 tests).
- **In the game, both changes together.** A development build of the same source, without the version change, passed scripted checks with rebuilt copies of both mods: the separate decisions, then the Fighter's levels, bonuses and shots. Nobody played through them by hand.
- **In the game, on earlier builds.** All four combinations of original and rebuilt copies, deliberately changed copies, late starts, saves, and the Fighter choice with and without Call of the Wild. Details are in the [compatibility record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/LOCALIZED-COMPATIBILITY.md) and the [Fighter record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.222/docs/FIGHTER-FIREARMS-TRAINING.md).
- **Not checked.** The reported Chinese files. The action bar with a controller or with mouse and keyboard. How the new choice looks on the level-up screen. The release ZIP itself has automated validation and has not been run in the game.
