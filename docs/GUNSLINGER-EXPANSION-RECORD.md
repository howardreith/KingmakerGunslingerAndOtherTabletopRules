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

## GS04: two gun families, and the Gun Training choice older characters missed

Branch `codex/gs04-double-barrel-families`, on top of GS03. Both firearms are complete as weapons, but nothing sells, crafts or drops them until GS05.

| | Double-barreled pistol | Double-barreled musket |
| --- | --- | --- |
| Hands | one | two |
| Damage, Small / Medium | 1d6 / 1d8 | 1d10 / 1d12 |
| Critical, range, misfire | ×4, 20 ft, 1-2 | ×4, 40 ft, 1-3 |
| Weight, price | 5 lb, 1,750 gp | 11 lb, 2,500 gp |

- **Exact kinds.** Each has its own kind (6 and 7), item, weapon type, Gun Training, Weapon Focus value and Rapid Reload. They join the released lists
  by kind. The positional lists of three are not widened, so the Rifle and the Revolver of old saves still appear in no new choice.
- **Shared by family.** Pistol Training, Musket Training, Twin Shot Knockdown, Steady Aim, Fast Musket, proficiency and the Fighter's firearms
  training go by hand or family and cover the new firearms. Weapon Focus and the feats after it, Rapid Reload and Gun Training need the exact type.
- **Gun Training.** Five types for four choices. A character who reached the last choice with all three older types trained got nothing. Such a character
  now has the ability Missed Gun Training until it is used: outside combat, one of the two new types, after a confirmation. The choice is written at the
  level that lost it, as a level-up would write it. If the record does not add up exactly, nothing is offered and nothing is changed.
- **Models.** Both are built by this project's own script, with two barrels, two locks and a muzzle point for each barrel. Smoke and flash come from
  the barrel that fired. Hold, hands and animations are those of the single-barreled firearms.
- **Icons.** Two item icons rendered from the same models, and an emblem for Switch Barrel. Missed Gun Training uses the Gun Training icon.
- The families register with the barrel states of GS03. If that fails, they are not offered and everything else works.
- 13 new permanent identities.

**For the owner.**

- The look of the two models and the three icons has not been reviewed.
- `ModelDVendorTests` pins `ProductionFirearmBlueprints.cs`. It was refreshed for one added method and one added description (24 lines, none removed).
- `Test-IconPolishRound2Assets.ps1` pins `FirearmKind.cs`. It was refreshed in GS03 for the two new kinds.
- Two optional integrations have no entry for the new types yet: the Martial Performance choice of Call of the Wild, and the favored class bonus that
  lowers the misfire value of one type. Added in GS12.

| Case | State | Evidence |
| --- | --- | --- |
| GS04-A to GS04-E | Implemented | Domain checks. The in-game session `gs04-double`, for GS03 and GS04, is written and has not run yet. |

## GS05: Fire Both Barrels, and the shops

Branch `codex/gs05-fire-both-and-shops`, on top of GS04. GS03 to GS05 are one delivery: players can get these firearms only with this part.

- **One action.** Fire Both Barrels is a standard action on the selected firearm with two loaded barrels. Permission, both rounds and the condition are
  checked before anything is spent. Then both rounds leave in one change of the item, and two attacks at −4 are rolled at the one target.
- **Each shot is an ordinary shot** for hits, critical hits, damage, cartridges, infusions and the prevention of its own misfire. Both use the condition
  the firearm had before the action. The remaining misfires change the firearm once, after both shots: a sound one breaks, a broken one explodes.
- **Nothing is added to it.** Haste, Rapid Shot, iterative attacks, the other pistol and the other deeds do not apply to it, and it adds no attack to them.
- **After a misfire** the firearm waits for an order of the player, as before. Automatic use of Fire Both is held in the same way.
- **Infusions.** One infused shot a round is the released limit. Two infused rounds are refused before anything is spent. In a full attack, a second
  infused round ends the remaining attacks of that firearm. The round and its infusion stay.
- **Ordinary fire.** The reload plan of a full attack now counts the second loaded round, so it pays for no reload it does not need.
- **Shops.** The rows are published before a save can load. A merchant that an older save already stocked gets them once, by the game's own comparison
  of known items; a bought firearm does not come back. With the Gunslinger module off the rows are taken out. If one table is not the expected one,
  all tables keep their old stock.

| Shop | Plain pistol and musket | +1 of each | Higher and Reliable |
| --- | --- | --- | --- |
| Oleg | 1 and 1 | none | none |
| Capital blacksmith | 1 and 1 | 1 and 1 | with Better Vendors |
| Honest Guy, standalone Beneath the Stolen Lands | 1 and 1 | 1 and 1 | none |
| Honest Guy, campaign | none | none | none |

- The campaign's Honest Guy keeps the short list the owner chose on 13 December 2026.
- **Magic tiers.** +1 to +5 and Reliable +1 to +5 of both firearms, priced by the released formula on 1,750 and 2,500 gp. They are a list of their own beside
  the 50 released entries of the Better Vendors catalog, which did not change.
- **Crafting.** Craft Magic Items knows both plain firearms as bases and their +1 as targets.
- **Correction to GS04.** The Gun Chemist registers after these firearms, so its Repeat Fire did not offer them. It does now.
- 21 new permanent identities: Fire Both Barrels and 20 magic firearms.

**For the owner.**

- The Fire Both Barrels icon has not been reviewed.
- `icon-catalog.json` records the new hash of the identity ledger after the 21 added entries.

| Case | State | Evidence |
| --- | --- | --- |
| GS05-A to GS05-F | Implemented | Domain checks. The in-game sessions `gs05-fire-both` and `gs05-provider` are written and have not run yet. Firearm shots in reaction need Call of the Wild; that check is open. |

## GS06 and GS07: five range increments, and Deadeye paid at the shot

Branch `codex/gs06-range-increments`, on top of GS05. The two sprints are one delivery.

**Range (GS06).**

- **One measurement.** `FirearmRangeBandPolicy` turns the gap between the two units' edges into an increment, a penalty and a defense. The shot is measured
  once, when its attack roll begins. The preview, the path, the click, the attack roll, the armor class, the combat log and automatic attacks use the
  same rule. An exact boundary belongs to the nearer increment; the tolerance is 0.1 mm.
- **Correction.** Armor class was decided by the distance from center to center until now. Two medium units 23 ft apart between centers are 19.7 ft
  apart between edges, and a pistol now targets touch AC there. The epic asks for edge distance.
- **Where the reach applies.** Only the start distance of an ordinary attack is longer. The weapon's own range stays one increment, so threat, charges,
  scatter, spells and the deeds that read it are unchanged. Sight and hiding are the game's own.
- **Full attacks** keep the attacks that reach the target. A sword in the other hand doesn't make the order a full attack when only the pistol reaches.
- **The old longer reach of Deadeye** ([record](DEADEYE-ARMED-RANGE.md)) is replaced: every shot has it now.
- **Item descriptions** state the longest range and the penalty.

**Deadeye (GS07).**

- **Armed for nothing, paid at the shot.** The price is the increment minus one, less True Grit. Steady Aim settles the increment first, from the grit before the payment.
- **Refused before anything is spent.** An order whose shot can't be paid for is stopped before a reload, a round or an action. It is priced again on the
  way and just before the shot, because a target can move. An automatic attack doesn't try the same shot again and again.
- **A second use** while it is armed changes nothing: no second state, no longer time.
- **Cancel Deadeye** is a free action that exists only while Deadeye is armed.
- **Old saves.** The released armed state keeps its identity and means "1 grit was paid". It keeps its two increments and is never charged again. The new
  state is a separate one, so a save tells them apart.
- **Reactions** leave Deadeye armed. Before, a reaction with a firearm used it up.
- 2 new permanent identities: the unpaid armed state and Cancel Deadeye.

**For the owner.**

- **Decision:** Dead Shot and Targeting still reach one increment, as released. Should they reach farther? Nothing was changed.
- The Cancel Deadeye icon and the text beside the pointer have not been reviewed.
- `icon-catalog.json` records the new hash of the identity ledger after the 2 added entries.

| Case | State | Evidence |
| --- | --- | --- |
| GS06-A to GS06-E | Implemented | Domain checks. The in-game session `gs06-range` is written and has not run yet. Reactions of other mods and weapon spells are not in it yet. |
| GS07-A to GS07-F | Implemented | Domain checks. The in-game sessions `gs06-range` and `gs07-deadeye` are written and have not run yet. |

## GS08: Signature Deed

Branch `codex/gs08-signature-deed`, on top of GS06 and GS07.

- **The feat** is a selection with 14 deeds, offered among the basic and the combat feats with the same filter as the other grit feats. It needs class grit
  and 11 Gunslinger levels. A deed can be chosen only if the character has it, so archetype replacements decide themselves.
- **Once.** The game does not limit how often a selection is picked. A prerequisite of its own counts a deed already chosen and a second pick in the same visit.
- **The list** holds every deed that spends grit, not True Grit's list. The four Targeting variants are one choice, and so are the four Bleeding Wounds. Absent
  are deeds that only need grit to remain, the three whose text fixes the cost, and Gun Twirling's feint, which comes from a feat.
- **One price.** `TrueGritRuntime.Evaluate` gives every check, button and payment the same answer: the ordinary cost, less True Grit, less Signature Deed.
  Asking changes nothing. `GritPayment` takes the grit and records the use in one step, and gives both back if the deed then fails.
- **When.** Each deed is paid at the moment it was paid before. Deadeye, Bleeding Wound, Stunning Shot, Death's Shot and Expert Loading are paid by the shot.
- **Cheat Death** costs every grit point the character has. Each of the two feats leaves one point.
- **The round** is a visible state on the actor. It ends after six seconds of game time, or when the actor's own turn starts in turn-based combat, also if it was
  used in another's turn. The game saves it with its remaining time.
- **The log** says "Signature Deed, Quick Clear costs 0 grit instead of 1."
- **Correction.** With True Grit for Gunslinger's Dodge the price was 0, and the game divides by that number to fill in the button. The button now counts
  as if the use cost 1; the use itself stays free. `DodgeGritResourceLogic` replaces `DodgeGritCostCalculator` for this.
- 16 new permanent identities: the feat, its 14 deeds and the used state.

**For the owner.**

- The Signature Deed icon has not been reviewed. All 14 deeds and the used state share it.
- `icon-catalog.json` records the new icon and the new hash of the identity ledger after the 16 added entries.
- Two validators of old releases, `tools/validate_playtest67.py` and `tools/validate_gunslinger_remediation_release192.py`, name the replaced Dodge file. They
  check those releases only and were left alone.

| Case | State | Evidence |
| --- | --- | --- |
| GS08-A to GS08-E | Implemented | Domain checks. The in-game session `gs08-signature-deed` is written and has not run yet. |

## GS09: Snap Shot and Sword and Pistol

Branch `codex/gs09-sword-and-pistol`, on top of GS08. Two commits, so that each feat can be reviewed alone.

**One Snap Shot.**

- **With Call of the Wild** its own feat is the only one offered, and its reactions work as released in v0.0.220.
- **Without it** this mod offers the base feat only, with the requirements of the owner's brief. It uses the same reaction code: one shot, its real cost, no
  provocation of its own, and a refusal before the game counts anything.
- **The feat is always registered,** so a character who has it can always be loaded. If Call of the Wild appears later, the feat grants that mod's fact and does
  nothing itself. It goes with the feat. Removing Call of the Wild from a save is not promised.
- **If the other mod's feat is not the one this mod knows,** no Snap Shot of ours is offered beside it, and Sword and Pistol isn't offered either.

**Sword and Pistol.**

- **Covered** is a shot of a full attack with a firearm or crossbow in one hand and a real melee weapon in the other. That is the same condition under which the
  game applies its two-weapon penalties. Not covered are single shots, Fire Both Barrels, reactions, two pistols, bows, thrown weapons and weapons in both hands.
- **Foe by foe.** The game lets all foes that threaten the shooter answer a shot. For a covered shot, each of them is checked on its own: a foe that the melee
  weapon threatens at that moment is left out, by the game's own test of reach, sight and concealment for that hand. The others get their ordinary opportunity
  from the game.
- **A threat through Snap Shot** does not protect the shooter.
- **A shot that already provokes nobody** (Point-Blank Master or another effect) is not touched.
- **If the check fails,** the shot provokes as usual and the log says so.
- 2 new permanent identities: the two feats.

**Known limits.**

- Snap Shot works with the main hand. A pistol in the other hand makes no reactions.
- The preview of a move in turn-based combat does not show the threat of Snap Shot. Call of the Wild's feat has the same limit.
- With a sword in the main hand the game walks up to the target first. A pistol in the other hand makes one shot, so at a target that only the pistol reaches
  there is no full attack.

**For the owner.**

- The two icons have not been reviewed.
- `icon-catalog.json` records the 2 new icons and the new hash of the identity ledger.

| Case | State | Evidence |
| --- | --- | --- |
| GS09-A to GS09-E | Implemented | Domain checks. The in-game sessions `gs09-sword-and-pistol` (this mod alone) and `gs09-provider` (with Call of the Wild) are written and have not run yet. Whether the game has a crossbow for one hand is recorded there. |

## GS10 and GS11: Ghostbane Bullets and the Graveslinger

Branch `codex/gs10-graveslinger`, on top of GS09. One delivery: the bullets have no use without the archetype.

**The bullet.**

- **Its record** is its maker and the exact game time at which it ends. A stack carries it, and so does each barrel. It is saved in an enchantment without
  effect, as the infusions of the Gun Chemist are, so the saved form of a firearm's state is unchanged.
- **Stacks** of two makers or two preparations never merge. The parts of a divided stack keep the record, also in the stash and in a shop.
- **Preparing** asks first. It converts the bullets and uses the preparation together, or changes nothing. Then ten minutes of game time pass. The limit is counted
  from Gunslinger levels only, and the preparation comes back with the game's own rest.
- **Loading** is a supply of its own in the one reload transaction, so an interrupted or refused reload takes nothing. Only the maker can load from a stack.
- **The end** is checked by the exact time at every shot. About once a second, stacks past their time in the inventory and the stash become Lead Balls.
- **A shot** takes the record out of the barrel when it is fired and keeps it for that one attack. Fire Both Barrels notes each of its two rounds. Dead Shot notes
  the round for each of its rolls. A cone gets nothing.
- **Retraining** out of Ghostbane Shot turns the character's bullets back into Lead Balls. A used preparation stays used.

**The archetype.** It gives up exactly Deadeye, the bonus feat of level 4, Startling Shot, Bleeding Wound and Menacing Shot.

- **Ghost touch** is set on the damage of that one shot, and only against incorporeal undead.
- **Supernatural Awareness** puts the Graveslinger among those who act in the surprise round. That happens when it is rolled, they have at least 1 grit and an
  incorporeal undead creature began it. The game then gives them its ordinary turn of that round.
- **Ectoplasmic Anchor** is a state on the target for one round. While it is there, the game's own incorporeal defense steps back and the damage is settled as the
  rule says. The defense itself is never removed. Damage that is already ghost touch stays as it is, and resistances and other defenses still count.
- **Undead Hunter** counts as the game's own bane does. A weapon whose own bane applies to the target adds nothing more, and neither does one that suppresses bane.
- **Staggering Shot** uses the game's own Staggered state.
- **With the Gunslinger module off** the archetype isn't offered to new characters. A character who has it keeps it, and it works.
- 19 new permanent identities. They are registered together after the main content. If one fails, none is offered and the rest of the mod goes on.

**No counterpart in Kingmaker.**

- There are no haunts.
- Real-time combat has no surprise round.
- Incorporeal creatures never pass through walls, so there is nothing for the anchor to prevent.

**For the owner.**

- The six new icons have not been reviewed: the bullet, preparing, and the features of levels 4, 7, 11 and 15.
- Preparing moves the game clock by ten minutes, as the rule says. The other crafting of this mod takes no time.
- `icon-catalog.json` records the 6 new icons and the new hash of the identity ledger.

| Case | State | Evidence |
| --- | --- | --- |
| GS10-A to GS10-E | Implemented | Domain checks. The in-game session `gs10-ghostbane` is written and has not run yet. |
| GS11-A to GS11-F | Implemented | Domain checks. The in-game sessions `gs11-graveslinger` (this mod alone) and `gs11-provider` (with Call of the Wild) are written and have not run yet. |

## GS12: the combined build and the player guide

Branch `codex/gs12-guide-and-integration`, on top of GS10 and GS11. It contains every step of the expansion.

- **Two lists of other mods** that GS04 left open now name both double-barreled firearms.
  - Martial Performance (Call of the Wild): one choice for each, and it helps only that type.
  - The favored class bonus to the misfire value (Favored Class): a counter of its own for each type, as for the three older types.
  - Each list is added on its own after everything else. If one can't be added, the log says so and the rest stays.
- 6 new permanent identities. The whole expansion adds 133 to the 8,035 of v0.0.223.
- **Guide.** [GUNSLINGER-PLAYER-GUIDE.md](GUNSLINGER-PLAYER-GUIDE.md) is the one place to start. The README and the older guides link to it. Two older texts said that only Gunslingers can
  fire; they now name the Gun Chemist as well. The live game texts were already right.
- **Draft texts** for a changelog, for updating and for Nexus are in [GUNSLINGER-EXPANSION-RELEASE-DRAFT.md](GUNSLINGER-EXPANSION-RELEASE-DRAFT.md). Nothing is published.

**Game sessions**, all written and compiled, none run yet:

| Session | What it does |
| --- | --- |
| `gs12-journey` | No other mods. One character chooses a blunderbuss, buys both double-barreled firearms at Oleg's, fires, breaks and repairs them, takes every new choice up to level 20, shoots at 130 feet with and without Deadeye, and is loaded in a new process |
| `gs12-older-setup`, then `gs12-older-check` | The first runs on the released v0.0.223 and saves: three trained types, a Broken starter with a round in it, a paid Deadeye, the named firearms, a shortcut, two visited shops. The second loads that save in the new build, twice |
| `gs12-optional-lists` | Both lists of other mods, and that each choice helps only its own firearm |
| The sessions of GS01 to GS11 | Run again on this build instead of on one build for each step |
| `reporter-repairs-spellstrike-candidate`, `firearm-followup-reactions-candidate`, `firearm-followup-snap-bounds-candidate` | Released behavior with Call of the Wild: spells through a firearm, and reactions |
| `work-cost` | The cost of an attack-heavy fight and a walk, on v0.0.223 and on this build |

**Limits of these sessions.** The test harness can't start a new campaign, so the "fresh" character is created by the game's own level-up inside an existing save.
Scripts give the orders through the game's own commands. They show that the rules work, not that a person finds every button.

| Case | State | Evidence |
| --- | --- | --- |
| GS12-A, B, D, E | Implemented | Domain checks. The sessions above have not run yet. |
| GS12-C | Implemented | The character with both classes is in `gs10-ghostbane` (`graveBesideOrdnance`), which has not run yet. |
| GS12-F | Open | Needs the results of the sessions. |
