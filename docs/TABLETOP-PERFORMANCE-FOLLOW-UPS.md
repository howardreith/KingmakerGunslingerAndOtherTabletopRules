# Tabletop performance: follow-ups

Points that PR #329 and its seventh review (2026-12-31) left open. The owner approved the merge and the release on 2026-12-31 and wants to come back to these later.
None of them is known to come from the performance work. Nothing here is started or assigned. Measurements are on DATA, in the disposable game copy, with `bt-fix-328` (the source of v0.0.223 without the version change)
and the released v0.0.222; see `TABLETOP-PERFORMANCE-HANDOFF.md` and `evidence/tabletop-performance/`.

## Fault in the mod

**PF-1. Giant wasp: the second sting stops short on the screen, in real time.**

- Seen for the second attack, an attack of opportunity, in four of four launches of `bt-fix-328` (0.71 to 0.84 m short) and three of four of v0.0.222 (0.60 to 0.72 m). 0.25 m is allowed. In turns it passes.
- At the same distance from tail to target, 1.978 m, the gap is 0.723 m in `bt-fix-328` and 0.722 m in v0.0.222.
- Look first at the distance: in every miss, the distance from tail to target minus the gap is 1.255 to 1.256 m. The picture of the wasp may move at most 0.25 m towards its target (`MaximumApproachMeters` in
  `src/KingmakerGunslinger/Summoning/GiantWaspVisualSting.cs`; the ankylosaurus has 3.0 m, the stirge 2.5 m), and beyond that the stinger cannot arrive. The time between the two stings was an earlier explanation and is not shown to be the cause.
- Not known: whether these attacks hit and what damage they did. Record the roll and the damage separately from the picture.
- A correction must leave combat reach, rules and action costs as they are.

## Tests that need repair

They fail or stop early in v0.0.222 in the same way, except PF-6 and PF-7.

| | Test | What is wrong | Not reached because of it |
| --- | --- | --- | --- |
| PF-2 | Summon menu, number of rows | finds 116 of 120 and 106 of 110 entries with the full set of mods. Probably it counts four spider rows of Races Unleashed that only its spider summoner sees. A proposed correction, not reviewed here: `ec283fc49` and `1ace9cf56` on `codex/ki-s06c-projected-menu-rows` (PR #337) | nothing |
| PF-3 | Elemental menu with a gamepad | looks for the word "exhausted", which was reworded on 2026-12-17 (`c3a2235bb`) | the steps after a refused spent spell |
| PF-4 | Converted summon rows | stops when the tooltip of the game's own Demoralize action is open | the rows after the horse of the Feral Hunter |
| PF-5 | Attack of the crab; bodies of the crab, stag beetle and brachiosaurus | the crab's meshes differ after an attack with the gesture switched off; crab and stag beetle did not walk, presumably for lack of room; the brachiosaurus record is incomplete | the attack check of the brachiosaurus, which has pictures only |
| PF-6 | Reach of the Hezrou | failed once and passed when repeated. Uneven ground is likely, not proven | nothing |
| PF-7 | Dual pistols | the first launch hung before any mod was loaded, the second passed. The cause is unknown | nothing |

## Not shown in the game

- **PF-8. Tested offline only:** leaving an area without another threat (T6); chains of spell conversions that never end (T7); leaving a tentacle field during its damage (T9); two wasp stings in one frame (T13); a failed Favored Class publication
  that is rolled back (T22); the idle services (T23), which have no scenario of their own.
- **PF-9. Menus** at an interface size other than 1920x1080. There is no test for it.
- **PF-10. Giants after they are dismissed.** Materials, textures and controllers are released, but no picture was taken afterwards.
- **PF-11. Performance elsewhere:** crowded fights, a larger or heavily modded party, and the ownership test that once drew fewer frames than before. A busy machine is the likely reason for that one, not a proven one.
- **PF-12. Protection of the installed game's settings** during guarded runs, tested offline only.
- **PF-13. The release ZIP** has not been run in the game.
