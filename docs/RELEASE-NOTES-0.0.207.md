# Tabletop Added Rules v0.0.207

## Magic Circle beside Kingmaker Waking Rune

This release repairs a report from the owner's v0.0.205 playtest: a level-5 wizard whose spellbook showed Magic Circle
against Alignment held a Scroll of Magic Circle against Evil that read "Can't be used by this character", and neither
she, an Oracle nor a rogue trained in Use Magic Device could use it. The full record, with what was observed in the
game, is in [MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md](MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md).

- **What went wrong.** At startup this mod checks whether another mod already provides a spell named like Magic
  Circle, and switches its own Magic Circle off if one does, so that two versions of the spell are never offered side
  by side. Kingmaker Waking Rune contains two boss-encounter abilities with such names
  (`KWR_VandianaMagicCircleSpell` and `KWR_A4Prepared_MagicCircleAgainstGood`). No player can learn them, but the
  check counted them, and with Waking Rune installed this mod's Magic Circle was switched off:
  - the scrolls read "Can't be used by this character" for every reader, and their belt slots were disabled;
  - a prepared Magic Circle could not be cast ("Magic Circle spells are disabled in the current startup
    configuration.");
  - a character using Use Magic Device was refused before any roll was made;
  - the spell was no longer offered at level-up or for scribing.
- **The repair.** The check now passes over exactly those two Waking Rune abilities, recognised by their identity and
  blueprint name together. With them present Magic Circle stays on, and the log notes
  `[magic-circle][known-encounter-content.ignored]` in place of `[magic-circle][duplicate.final-live]`.
- **What works again with Waking Rune installed.**
  - A wizard who knows the grouped spell casts it from a prepared slot and reads the Evil, Good, Law and Chaos
    scrolls from the inventory (right-click, Use) and from the belt, with no Use Magic Device roll.
  - Clerics, Paladins (Evil and Chaos only), Call of the Wild's Oracle and the other classes whose lists carry the
    spell read the scrolls through their lists.
  - A character off the list uses the scroll with an ordinary Use Magic Device roll against DC 23. A failed roll
    keeps the scroll.
  - A character off the list with no Use Magic Device ranks is still refused, and nothing is spent.
  - Each scroll gives its named circle at caster level 5 for 50 minutes and spends one scroll.
- **What is unchanged.** Any other mod's ability named like Magic Circle still switches this mod's Magic Circle off, as
  before. Scroll items, saved vendor stock, scribing one grouped spell, the Paladin's restricted list and the module
  toggle are untouched.

## Saves

No save change is needed. A character who already knows Magic Circle against Alignment, and scrolls already carried,
work again as soon as the game is started with this version.

No blueprint identity was added, removed or reordered: all 7,957 released identities are preserved.

## Known limits

- The exception covers those two abilities of Kingmaker Waking Rune 0.12.4. If that mod renames one of them or adds
  another ability named like Magic Circle, this mod's Magic Circle is switched off again until the exception is
  extended.
- With a genuinely competing spell from another mod, this mod's scrolls stay visible and cannot be used, with the
  game's generic tooltip. That presentation is unchanged.

## Verification

The repair was run in a disposable game copy (Kingmaker 2.1.7b) with the owner's Unity Mod Manager 0.33.0 profile,
alone, with Call of the Wild and with the owner's twelve shared mods. Waking Rune itself was not installed there; the
runs used stand-ins with its two logged ability identities, and the v0.0.206 build reproduced the report with them.
The record lists every session. The owner's live installation and saves were not touched.
