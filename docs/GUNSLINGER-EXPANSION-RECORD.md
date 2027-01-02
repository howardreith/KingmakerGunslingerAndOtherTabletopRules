# Gunslinger expansion: record

Work from the owner's brief of 1 January 2027 (12 sprints, 65 cases). One section per sprint. Older documents describe the version they were written
for and stay as they are; where this record changes a rule, it says so with a date.

States: **Implemented** (code and domain checks), **Verified** (the case's own evidence from the game exists for the named build), **Failed**,
**Blocked**, **Not run**.

## GS01: Broken penalties for every early firearm

Branch `codex/gs01-broken-early-firearms`, from `master` at `2b7528ee5` (v0.0.223).

**Decision, 1 January 2027 (owner's brief).** The Broken rule now covers the pistol, the musket and the blunderbuss. This settles the open question
S08-E of the known-issues epic ("which Broken firearms take −2?") and replaces the pistol-only scope recorded in `DUAL-PISTOLS-ACCEPTANCE-LEDGER.md`.
The two advanced firearms that exist only for old saves keep their behavior.

| | Before (v0.0.223) | Now |
| --- | --- | --- |
| Broken pistol | −2 attack, −2 damage, 20/×2 | unchanged |
| Broken musket, blunderbuss | only the higher misfire value | −2 attack, −2 damage, 20/×2 as well |
| Targeting (Torso) with a Broken gun | threatened on 19-20 | threatens on 20 |
| Number shown for another character's starter that is in nobody's hand | the gun's real condition | the condition it has for the character you look at |

- The rule asks one question, `OfficialFirearmSupport.IsSupportedEarly`, and reads the condition the gun has for the unit using it. No other pistol-only
  rule was widened.
- Misfire values, training reductions, recovery and the explosion were not changed.

| Case | State | Evidence |
| --- | --- | --- |
| GS01-A to GS01-E | Implemented | Domain checks. The in-game session `gs01-broken` is written and has not run yet. |

## GS02: choose a starting firearm once

Branch `codex/gs02-starting-gun-choice`, on top of GS01.

- **Choice.** A level 1 selection with three features. They state the intent; the existing starter transaction still makes the one grant, with its
  supplies, owner and receipt. Pistolero and Musket Master remove the selection, like their other level 1 replacements.
- **Once.** Each choice requires that the character has no receipt and no starter bound to it. The game leaves out a page on which nothing can be
  chosen, so nobody is blocked or asked twice. Loading a save asks nothing and grants nothing.
- **Delivery.** The game hands out the class's fixed list of starting items. A Gunslinger who chose another firearm gets a copy of that list with the
  chosen firearm in the pistol's place. The class's own list never changes, and no pistol is granted and taken away.
- **Failure.** If the grant fails, the firearm, supplies, receipt and the chosen feature are all taken back. The level itself stays, because the
  game has already applied it.
- **Automatic creation** makes no choice and keeps the default pistol.
- The choice registers after the main content, in a registry of its own. If that fails, new Gunslingers get the default firearm and the rest works.
- Four new permanent identities (`KMG.Classes.StartingFirearm...`). The icons are those of the three firearms and of Gunsmithing; no new art.

**For the owner's acceptance.** `ModelDVendorTests` pins the text of the starter transaction. It was refreshed for this sprint, with the reason beside
it: two read-only questions were added, and a failed grant takes the choice back.

| Case | State | Evidence |
| --- | --- | --- |
| GS02-A to GS02-E | Implemented | Domain checks. The in-game session `gs02-starter` is written and has not run yet. Graveslinger (GS02-C) waits for GS11. |

## GS03: two rounds on one firearm

Branch `codex/gs03-double-barrel-state`, on top of GS02. No double-barreled firearm exists for players yet; GS04 adds them.

- **Saved state.** Every state of two barrels has one token of its own: what each barrel holds (empty, powder and ball, paper, flare), which round
  fires next, and Normal or Broken. That is 48 new tokens. An empty double-barreled firearm uses the released forms (no token, Broken, Wrecked). The
  ten released tokens keep their identity and meaning.
- **Order.** The oldest round fires first. A reload fills the one empty barrel and leaves the other alone. Switch Barrel, a free action shown while
  such a firearm is held, makes the other loaded barrel fire next; no round moves.
- **Infusion.** The second barrel has an infusion enchantment of its own, with the same record as the first: creator, values, riders and expiry. A
  shot, an expiry or a respec touches only the layer of its own round. An explosion loses both rounds and both layers.
- **Reloading.** Each barrel costs what a single-barreled firearm of the same hand costs. The player may fill a half-empty firearm. Automatic reloads
  still wait until no round is left.
- **Unreadable records.** Two tokens, an unknown token or the record of the other kind of firearm make that one item unusable: it can be neither
  fired nor reloaded, the item text says so, the log gives the reason and the record is not changed.
- **Later ammunition** (Ghostbane, GS08) adds tokens of its own and changes none of these.
- The tokens register after the main content, before any save can load. If that fails, double-barreled firearms are not offered.

| Case | State | Evidence |
| --- | --- | --- |
| GS03-A to GS03-F | Implemented | Domain checks. In-game tests need the firearms of GS04. |
