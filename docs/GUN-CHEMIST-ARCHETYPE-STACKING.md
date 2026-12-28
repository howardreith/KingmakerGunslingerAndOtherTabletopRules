# Gun Chemist archetype stacking

One combination is offered, from v0.0.219: **Toxicant / Gun Chemist**. It needs both Call of the Wild (which adds the Toxicant) and
Favored Class (which lets one Alchemist hold two archetypes). Without either mod nothing changes: the Gun Chemist stays
a single archetype.

## Why this pair

Favored Class refuses two archetypes that trade away the same feature at the same level.

| | Trades away |
|---|---|
| Gun Chemist | Throw Anything at 1; Bombs at every odd level from 1 to 19; Poison Resistance at 2, 5 and 8; Poison Immunity at 10 |
| Toxicant | Mutagen at 1; Persistent Mutagen at 14 |

Nothing overlaps. Every other Alchemist archetype in the reviewed mods does overlap:

| Archetype | Shared trade in the installed game |
|---|---|
| Vivisectionist | Bombs at every level |
| Grenadier | Poison Resistance at 2, Poison Immunity at 10 |
| Chirurgeon | Poison Resistance at 2, 5 and 8, Poison Immunity at 10 |
| Beastmorph (Call of the Wild) | Poison Resistance at 5 and 8, Poison Immunity at 10 |
| Preservationist (Call of the Wild) | Poison Resistance at 5 and 8, Poison Immunity at 10 |
| Mindchemist (Tweak or Treat) | Poison Resistance at 2. It also replaces the discovery list with a copy that lacks the Gun Chemist conversions. |

The online [Archetype Crawler](https://cbrayton.github.io/Archetype-Crawler/) lists more partners for the Gun Chemist:
Chirurgeon, Vivisectionist, Preservationist and Mindchemist as well as Toxicant. It compares feature names, so it treats
"Bomb" and "Bombs", or "Poison Resistance" and "Poison Resistance +4", as different trades. It also cannot know that some
of these mods trade a different feature because the game lacks the original. The installed archetypes decide here.

## How it works

Favored Class builds its combinations while the game's library loads. The Gun Chemist registers later, on the first
update, so Favored Class never sees it. `ToxicantGunChemistStack` adds the one missing row afterwards, in the host's own
form: an empty archetype whose Favored Class marker names both members. Selecting it makes Favored Class add the two
real members to the class, which grant and remove their own features. No feature is copied into the row.

- **Order.** The standalone Gun Chemist registers and commits first. The pair is a separate transaction with its own
  rollback. A refusal or failure leaves every archetype and combination as it was.
- **Checks before anything is written.** The supported Favored Class build, or another build whose combination code is the same
  ([details](LOCALIZED-COMPATIBILITY.md)); its marker type,
  its combination list and its installed `AddArchetype` hook; every Alchemist combination it should have made, so one that
  stopped halfway is not trusted; both real members, the same objects the library holds; the exact trades above, still
  present in the class at those levels; the Toxicant's own grants, once each; and Favored Class's own compatibility rule,
  in both directions. The host's load and build methods are never called again.
- **A limit.** Favored Class leaves no sign that its pass also finished for the classes after the Alchemist. If it failed
  there, the pair is still offered. Its Alchemist rows and its hook do not depend on a later class.
- **Identity.** `31dd614828d00b851922618cbfb7c02d`, the XOR of the two member GUIDs, which is how Favored Class names
  its combinations. It is reserved in `blueprints/blueprints.json` and must not change.
- **Existing claims.** A complete row with the same members, order and name is used as it is. Anything partial, reversed,
  nested or foreign on that identity, name or member set is left alone, and the pair is withheld. The class's list,
  Favored Class's map and both library lists are checked.
- **Saves.** If both mods work but the pair may not be offered (the Gunslinger module is off, or a check on the trades or
  the combinations fails), only its identity is registered, so an existing character still loads. That needs a working
  Favored Class: without its hook, or without a single verified Alchemist combination, nothing is registered. If Favored Class or Call of the
  Wild is missing, the game cannot load such a save, as with any of their own combinations. The dependency warning names
  Favored Class.

The log has one line for the decision: `[gun-chemist][stacking.ready]`, `[stacking.withheld]` with the reason, or
`[stacking.failed]`.

## What a Toxicant / Gun Chemist has

- Alchemical Ordnance and Toxic Secretion, with separate daily pools. At level 8 with Intelligence 18 each has 12 uses.
- No bombs, Mutagen, Throw Anything, Poison Resistance, Poison Immunity or Persistent Mutagen.
- Level 6 has three choices: Repeat Fire, the ordinary discovery and a poison improvement.
- The poison follows Call of the Wild's own rules, including on firearms. See the evidence for what those are.

## Evidence

[Verification](evidence/gun-chemist/TOXICANT-STACKING.md). It replaces the earlier assessment on this page, which looked
at four archetypes, left out the three from Call of the Wild and concluded that no pairing existed.
