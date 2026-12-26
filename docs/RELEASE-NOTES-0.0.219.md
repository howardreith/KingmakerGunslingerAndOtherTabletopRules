# Tabletop Added Rules v0.0.219

## Toxicant / Gun Chemist

With both **Call of the Wild** and **Favored Class** installed, Alchemists can now take **Toxicant / Gun Chemist**, two archetypes on one character. It is the last entry in the archetype list, both for a new character and when retraining.

- You infuse ammunition and make a toxin. Each has its own daily uses.
- You have no bombs, Mutagen, Throw Anything, Poison Resistance, Poison Immunity or Persistent Mutagen.
- At level 6 you choose Repeat Fire, a discovery and a poison improvement.
- The toxin follows Call of the Wild's own rules. A coated firearm uses its coating on the next shot, hit or miss.

Toxicant is the only partner. Every other Alchemist archetype in the supported mods trades away something the Gun Chemist also trades, and Favored Class does not allow that.

Without either mod nothing changes, and the plain Gun Chemist works as before. This needs Favored Class 1.3.1, the version this mod already supports.

**Before you choose it:** a character with this combination needs both mods from then on. Removing Call of the Wild or Favored Class can stop that save from loading, as with Favored Class's own combinations.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,033 existing blueprint identities are kept, and one is added.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,525 tests).
- **In the game.** Scripted sessions on development builds of the same source, without the version change, covered the archetype list with and without each mod, levels 1 to 20, ammunition and poison together, saving and loading, multiclassing with Gunslinger, and retraining at level 1. Details are in the [verification record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.219/docs/evidence/gun-chemist/TOXICANT-STACKING.md).
- **Not checked in the game.** Retraining above level 1, loading such a save after removing either mod, and Favored Class's dwarf bonus that depends on Mutagen. The release ZIP itself has automated validation and has not been run in the game.
