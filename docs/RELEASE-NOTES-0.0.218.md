# Tabletop Added Rules v0.0.218

## Summon portraits

- A summoned **Movanic Deva** now shows its own portrait in the turn order. It used to show a helmet.
- A summoned **Axiomite** now shows its own portrait. It used to show a Mite.
- **27 creatures have new paintings** that are easier to recognise at turn-order size: Ape, Dire Ape, Dire Crocodile, the Dust, Ice, Magma, Ooze, Salt and Steam Mephits, Fire Beetle, the Giant Ant drone, soldier and worker, Giant Crab, Giant Flytrap, Giant Scorpion, Giant Stag Beetle, Girallon, Glabrezu, Nalfeshnee, Owlbear, Purple Worm, Shadow Mastiff, Shambling Mound, Tiger, Vrock and Xill. Their summoning spells use the new paintings as icons too.
- **Six more are reframed** so that the turn order shows more of the creature: Bulette, Crocodile, Deinonychus, Dire Rat, Monitor Lizard and Pteranodon.

Only pictures change. Summons keep their statistics, abilities and durations, and the game's own Movanic Deva and Axiomite summons look as they did before.

**Known issue:** if a summoned Movanic Deva or Axiomite is still in the turn order after its summon has ended, the old picture can appear until it leaves.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,033 existing blueprint identities are kept, and none are added. The portraits also apply to creatures already summoned in a save.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,518 tests).
- **In the game.** Scripted sessions on development builds of the same source, without the version change, summoned the Movanic Deva, the Axiomite and all 33 repainted or reframed creatures and read each picture in the turn order. They also checked dismissal, saving and loading, and switching Expanded Summoning off. Details are in the [summon portraits record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.218/docs/SUMMON-PORTRAITS-HANDOFF.md).
- **Not checked in the game.** Summons that run out of time by themselves, and most of the class versions of the Movanic Deva and Axiomite summons. The release ZIP itself has automated validation and has not been run in the game.
