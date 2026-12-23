# Gun Chemist archetype stacking: feasibility

Assessment only. Nothing here is implemented, and no pairing is offered in the game.

## How stacking works today

Favored Class builds its combined archetypes once, in `StackingArchetypes.load()`. That runs before Gun Chemist
registers, so Gun Chemist is never considered. It also rejects any pair that removes the same feature at the same
level.

Gun Chemist removes:

- Throw Anything at level 1
- Bombs at every odd level from 1 to 19
- Poison Resistance at levels 2, 5 and 8
- Poison Immunity at level 10

## Pairings

| Alchemist archetype | Result | Shared removals |
|---|---|---|
| Mindchemist | Conflict | Poison Resistance at 2 |
| Grenadier | Conflict | Poison Resistance at 2, Poison Immunity at 10 |
| Chirurgeon | Conflict | Poison Resistance at 2, 5 and 8, Poison Immunity at 10 |
| Vivisectionist | Conflict | Bombs at every level |

Mindchemist also replaces Mutagen and every Discovery selection. Its copied discovery list would not contain the Gun
Chemist conversions, so removing the poison conflict alone would still leave a broken character.

## Recommendation

There is no valid pairing that a change of registration order alone would unlock. Offering any of them needs:

1. An owner decision on the rules, because each pairing trades away the same class feature twice.
2. An explicit combined archetype with its own permanent identifiers, so existing saves are not affected and the
   combination does not depend on load order or on Favored Class being installed.
3. For Mindchemist, a discovery list that includes the Gun Chemist conversions.

Mindchemist is the best first candidate: it overlaps at a single level.

## Heirloom weapons

The Katana and Elven Branched Spear additions were delivered separately in pull request #306.
