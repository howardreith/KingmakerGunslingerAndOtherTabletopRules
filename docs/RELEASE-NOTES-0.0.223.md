# Tabletop Added Rules v0.0.223

## Fewer pauses

The mod now does less work in the background during ordinary play.

On one PC, a two-minute walk produced two brief pauses in each of three runs, down from three per run in v0.0.222. Each pause still lasted about 0.2 seconds. Typical frame times stayed about the same.

The walk used six firearm users with eight buffs and no other gameplay mods. Crowded fights, large parties and heavily modded games were not compared this way, so your result may differ.

## Small corrections

- With a gamepad, choosing a teleport spell under an open dialog no longer closes the destination window.
- A coloured rim light on a summoned creature no longer passes to another creature that gets the same effect later.
- Black Tentacles checks a creature only once a round, even if the damage to another creature sets off a new pass of the spell, and leaves alone a creature that has left the field by then. Nothing in the game or in this mod is known to do that.

No other rule or spell is meant to change.

## Known fault, not new

In real-time play, a giant wasp's second sting can stop short of its target on the screen. v0.0.222 does the same. It will be looked at separately.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,035 existing blueprint identities are kept, and none is added.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,630 tests; one more cannot run on this PC).
- **In the game.** A development build of the same source, without the version change, ran through scripted checks of the changed features on one PC. Some launches failed. Those failures also occur in v0.0.222 or did not come back when the launch was repeated. No fault was found that this version causes. Details are in the [performance record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.223/docs/TABLETOP-PERFORMANCE-HANDOFF.md).
- **Not checked.** A few rare cases were only tested outside the game, and menus only at 1920x1080. The [follow-up list](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.223/docs/TABLETOP-PERFORMANCE-FOLLOW-UPS.md) names them. The release ZIP itself has automated validation and has not been run in the game.
