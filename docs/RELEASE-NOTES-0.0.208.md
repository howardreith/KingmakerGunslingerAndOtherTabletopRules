# Tabletop Added Rules v0.0.208

## Moonlit Fork on the Hodag Lair body

In the Hodag Lair, a slain adventurer lies near the hodag with a greatclub beside the hand. The greatclub and the body
are two separate treasure piles, and the Moonlit Fork used to be in the greatclub's pile. A spear among the club's
loot made no sense, so the Fork now lies on the body itself, with the adventurer's chainmail, heavy shield, Shield of
Faith potions, gold ring and gold. The greatclub pile holds only the Greatclub +2 again. The full record is in
[MOONLIT-FORK-BODY-PLACEMENT.md](MOONLIT-FORK-BODY-PLACEMENT.md).

The Fork itself, its price, its effects and every other item placement are unchanged.

## Saves

Kingmaker compares each treasure pile with its definition every time an area loads. A plain move would therefore have
deleted a Fork that was put back in the greatclub pile, or added a second Fork to the body after the first had been
taken. This version prevents both:

- **Hodag Lair not yet visited:** the Fork is on the body only.
- **Hodag Lair already visited:** the Fork stays where it was, still in the greatclub pile or already taken. The body
  does not receive another.
- **Hodag Lair visited before the Fork was placed there** (older versions kept it elsewhere): the body receives
  exactly one Fork.

No blueprint identity was added, removed or reordered: all 7,957 released identities are preserved.

## Verification

- **Placement.** The body and the greatclub pile were identified offline from the installed Kingmaker 2.1.7b data:
  the treasure tables, the Hodag Lair scene objects and their positions.
- **Tests.** Production compiles. The complete domain suite passes, including six new cases for the save behavior
  above. They model the game's own reload comparison in both pile orders.
- **Not observed in the game.** The game was not launched for this change. Picking the Fork up from the body, and the
  handling of saves that already visited the lair, have not yet been watched in play.
