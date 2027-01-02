# Dual pistols

For the rules of all firearms, start with the [Gunslinger player guide](GUNSLINGER-PLAYER-GUIDE.md).

Released in v0.0.205. The Pistolero playtest repairs released in v0.0.206 change who can fire a firearm and retire
Amateur Gunslinger; this guide describes the repaired behavior. It covers how fighting with an early pistol in each hand
works, which feats support it, and what Kingmaker cannot represent. Native verification status is in
[DUAL-PISTOLS-ACCEPTANCE-LEDGER.md](DUAL-PISTOLS-ACCEPTANCE-LEDGER.md).

## What counts as a pistol here

Any weapon whose firearm definition is an early pistol: the mundane pistol, Pistol +1 to +5, Reliable Pistol +1 to +5,
Duelist's Rebuttal, The Last Word and Dead Reckoning. On the Gunslinger expansion's review branch the double-barreled pistol counts as
well, with two rounds of its own. Revolvers, muskets, blunderbusses and rifles are not part of this
feature and keep their existing behavior.

## Who can fire

Firing any of this mod's firearms requires one of two class features:

- **Grit**: at least one Gunslinger level, in any archetype. The Mysterious Stranger's alternate grit counts.
- **Alchemical Ordnance**: a [Gun Chemist](GUN-CHEMIST-PLAYER-GUIDE.md).

Owning the feature is enough with no grit or ordnance left; a deed or feat that spends grit still needs a point. A character with neither
(for example a fighter with Exotic Weapon Proficiency (Firearms)) can carry, equip, trade and reload a firearm, but cannot fire it. The warning
names the two features.

The rule restricts the shot, not the character's other attacks:

- With nothing but a firearm to attack with (one pistol, or two), the attack order is refused before it spends an
  action, a round or a resource. This covers attacks, off-hand shots and automatic (auto-use) reloading toward a shot.
- With another weapon in the other hand (a longsword beside a pistol), the character attacks with that weapon as usual.
  Each pistol shot in the same attack sequence is left out: its round stays loaded and no ammunition is spent. When the
  shot left out was the only off-hand attack, the other attacks do not pay the two-weapon penalty for it.

Characters outside the party are not restricted. Two-Weapon Fighting and Quick Draw keep their usual rules for other
weapons.

## Two pistols without any special feat

- A character who can fire (see above) can hold and fire two loaded pistols. No feat is needed to do so.
- A single attack (a standard attack, or an attack of opportunity) has no two-weapon penalty just because you hold a
  second pistol.
- A full attack makes your main-hand iterative attacks plus one off-hand attack. Without Two-Weapon Fighting the
  penalties are −6 (main hand) and −10 (off hand); with it, −4 and −4. Pistols are not light weapons.
- Improved and Greater Two-Weapon Fighting add the second and third off-hand attacks at −5 and −10. Rapid Shot and
  haste each add one attack overall, never one per pistol. Manyshot remains bow-only.
- Each pistol fires its own loaded round. A pistol that cannot fire (empty with no legal free reload, Wrecked, or held
  back after a misfire) loses its own scheduled attacks; they never move to the other pistol, and it is not animated
  firing. If only the main-hand pistol can fire, the full attack claims no off-hand attack and takes no two-weapon
  penalty. If only the off-hand pistol can fire, it makes only its own off-hand attacks, at the off-hand penalty; the
  main-hand attacks are lost.
- With one empty pistol, a single attack fires the loaded one.

## Reloading

| Ammunition and capability | Reload action |
|---|---|
| Loose powder and ball | Standard |
| Loose powder and ball, matching Rapid Reload | Move |
| Paper cartridge | Move |
| Paper cartridge, matching Rapid Reload | Free |

- Loading a pistol needs a free hand. With a pistol in each hand, Reload Firearm is unavailable and says so: put one
  weapon away first (a buckler hand counts as free). A faster reload never creates a hand.
- With two pistols you get the **Use Off-Hand Pistol** toggle (it costs no action). While it is on, Reload Firearm,
  Quick Clear, Repair Firearm, Lightning Reload and the firearm deeds that make one shot use your off-hand pistol.
  While it is off they use your main-hand pistol; reloading, clearing and repairing use the off-hand pistol when only it
  needs it. A reload the game issues by itself (clicking an enemy with Reload Firearm on auto-use, or a party member's
  automatic attacks) loads whichever pistol needs it, so a loaded pistol never blocks the empty one; during an attack,
  automatic reloading uses whichever pistol needs a legal reload for its next shot. With the toggle off and both pistols
  Broken, two Quick Clears clear the main-hand pistol and then the off-hand pistol. When no chosen pistol is Broken,
  Quick Clear says "The firearm to clear must be broken." The action's description names the pistol. A queued reload whose pistol was swapped for another, even an
  identical one, is cancelled with "Reload setup changed. Try again." Each order keeps the pistol it was given for, even
  when you change the toggle or give a second order from the same action button before the first one acts; this covers
  Reload Firearm and every deed that acts with one pistol (Dead Shot, Pistol-Whip, Startling Shot, Stop Bleeding, the
  Targeting deeds, Menacing Shot, Stunning Shot and Death's Shot), and an order given while you hold one pistol keeps
  that pistol if you draw a second. If the chosen pistol (or, for an order given with another single firearm such as a
  musket, that firearm) is no longer in your hand when the order is about to act, the order is cancelled before it acts:
  no action is spent and nothing is fired or used.
- Stunning Shot and Death's Shot stay armed for the pistol you chose. If that pistol is no longer in your hands, the
  armed deed cannot be used (deeds spend their grit on the shot, so nothing was spent), and arming the deed again
  replaces it.
- Reactions to handling resolve before the reload completes, in order: holstering the other pistol first, then
  loading. If an attack of opportunity leaves you unable to act, the reload does not happen and no ammunition is spent.
  This includes the free reload before a full attack's first shot: that attack waits for the reactions, and is not made
  if you can no longer act. The same holds for a single pistol's free reload between iterative attacks. After the
  holster's reactions, the loading step only provokes if the reload can still begin (the same pistol, ammunition still
  in the shared inventory, the same ammunition and action); otherwise the foe keeps that attack of opportunity. If a
  weapon is drawn into the loading hand while the reload waits for its reactions, the reload does not happen and no
  ammunition is spent. The same holds if the pistol a free holster put away is replaced by another while the reload
  waits, for Reload Firearm and for Lightning Reload (its round's use is not spent). A
  reaction is offered against the foe's attacks of opportunity for the current round or turn only: if its round or turn
  ends first, the reaction lapses rather than using the next one.
- A queued Reload Firearm is not cancelled by another character's Use Paper Cartridges toggle, only by a change to its
  own pistol, ammunition or action. An explicit Lightning Reload is cancelled, with nothing spent, if its action or
  ammunition changed after you gave the order (for example, turning Use Paper Cartridges off makes it a swift reload).
  If the change comes before it starts, it is cancelled before it holsters a pistol, so no foe gets an attack of
  opportunity; if the change comes while a foe is taking the attack of opportunity for its holster, the reload does not
  happen. A queued Reload Firearm or Lightning Reload whose ammunition or price changed before it acts is cancelled
  before it acts, so its action is not spent.
- Reloading and holstering an early pistol provoke attacks of opportunity; drawing does not. Each holstered pistol is
  its own provoking action, including putting pistols away by switching weapon sets in combat, and a free holster still
  provokes. A foe with several attacks of opportunity (Combat Reflexes) can use one per action. Lightning Reload's
  reload does not provoke.
- Voluntarily putting away any weapon from your hands during combat, melee weapons included (switching weapon sets,
  or unequipping it into your inventory from the inventory screen by double-clicking or dragging it), provokes attacks
  of opportunity once per weapon, whatever it costs, when the weapon ends up in your own inventory (the party's shared
  inventory for a party member). Drawing does not, and neither do a dropped weapon, a weapon taken
  or removed by anything other than your own inventory action, shields, natural weapons, changes to a weapon set you
  are not using, or the inventory screen's preview.
- During a full attack, an empty pistol is reloaded only when the reload is genuinely free and the Reload Firearm
  auto-use setting is on, and only with a legal hand: with two pistols that means Gun Twirling's free holster and Quick
  Draw's free draw. Lightning Reload (once per round, shared by both pistols) can supply one free reload. A Lightning
  Reload waiting for a foe's reaction to its holster uses the ammunition it started with: if you switch Use Paper
  Cartridges meanwhile and that makes the ordinary reload free, the ordinary reload is made instead (Lightning Reload stays
  unused); otherwise it is not made. Reconsidering a reload this way does not put the pistol away again, so the foe does
  not get a second reaction to the same holster.

## Quick Draw

- One general Quick Draw (combat feat, base attack bonus +1). Drawing a weapon is free. Putting a weapon away, donning a
  shield and other retrieval keep their normal cost.
- Kingmaker charges one move action (or the standard action if the move is spent) for any in-combat change of an
  active hand. With Quick Draw alone such a change is free only when it puts nothing away; switching to a set while
  holding weapons still costs the move action, unless another ability (such as Gun Twirling's free holster) makes that
  holster free.
- **With Proper Flanking 2** its Quick Draw is the canonical feat; this mod does not add a second one. Proper Flanking
  2 made every weapon-set switch free, including putting weapons away; that one behavior is narrowed to the rule
  above (only its three equipment-change patches are replaced), and its feat keeps its name and art but shows the same
  description as this mod's feat: "Drawing any weapon is a free action. A weapon-set change still costs a move action if
  it puts away a weapon, unless another ability makes that holster free." A character who took this mod's Quick Draw before
  Proper Flanking 2 was installed keeps a working Quick Draw: the old feat grants Proper Flanking 2's Quick Draw
  automatically, which also satisfies its prerequisites, and that feat is not offered again.
- **Without Proper Flanking 2** this mod's Quick Draw is offered in the general and combat feat selections.
- Kingmaker has no hidden weapons, and thrown weapons need no drawing, so those parts of Quick Draw have nothing to
  change.

## Gun Twirling (grit feat)

Prerequisites: Dazzling Display, Weapon Focus, and the grit class feature. Taken as a general feat
or a Gunslinger bonus feat.

- **Feint:** spend 1 grit to feint as a standard action using a one-handed firearm you have Weapon Focus in, against a
  creature within 30 feet that can see you. "Can see you" uses the game's own sight rules: the target is conscious and
  not blind, has line of sight to you, you are not hidden from it in stealth, and if you are invisible it needs See
  Invisibility or True Seeing. Bluff (Kingmaker's Bluff check) against 10 + its base attack bonus + Wisdom modifier, or,
  only if it is trained (has ranks) in Perception, which includes Sense Motive, 10 + its Perception if higher. The DC is
  4 higher against a nonhumanoid and 8 higher against a creature of animal Intelligence (1-2). Humanoid follows the
  creature's rules type as Kingmaker's person spells read it (a goblin, for example, is humanoid), not its bestiary group.
- **Who can be feinted:** not a mindless creature. Kingmaker gives many mindless creatures a positive Intelligence, so
  undead follow the project's reviewed intelligent/mindless undead classification (skeletons and zombies are mindless;
  zombie lords, skeletal champions, ghosts and other intelligent undead are not), creatures with vermin racial Hit Dice
  are mindless, and any other creature is mindless only with no Intelligence. An invalid target (mindless, or unable to
  see you) spends nothing; you move within 30 feet of a farther target before feinting. The grit is spent even if the
  check fails. The feint fires no shot and needs no loaded pistol.
- **Benefit (strict):** the target is denied its Dexterity bonus against your next melee attack made before the end of
  your next turn; that attack uses the feint up. Feinting with a firearm does not extend this to ranged attacks; Call of
  the Wild's Ranged Feint does, its Greater Feint adds its own effect (denied Dexterity until the start of your next
  turn), and its Improved Feint makes the feint a move action. Each character's feint on a target is separate: a second
  character's feint does not replace yours, and only your own attack uses yours up; feinting the same target again
  refreshes your own.
- **Duration:** turn-based, through the end of your next turn. Real time: the rest of your current round plus one round
  (12 seconds after a standard-action feint; with Improved Feint, the remaining standard-action cooldown plus 6
  seconds).
- **Free holster:** while you have Quick Draw and at least 1 grit, holstering a one-handed firearm is free (it still
  provokes). It spends no grit and does not make reloading faster.

## Extra Grit

- **Extra Grit** (grit class feature): +2 starting and maximum grit per rank. Only a character with Gunslinger levels
  can take it again, as often as it has feat choices for it.
- Gun Twirling and Extra Grit are offered only while the Gunslinger module is on. They stay registered when it is off,
  so characters who already have them load normally.

## Amateur Gunslinger (retired)

Amateur Gunslinger and its keep/trade choice at the first Gunslinger level are no longer offered: firing needs a class
feature (see "Who can fire"). A new Gunslinger's first level has no trade row and loses no feat choice.
When a save made with v0.0.205 loads, the mod removes only what Amateur Gunslinger granted:

- the Amateur Gunslinger feat, the deed chosen through it when nothing else grants that deed (a class deed stays), and
  the hidden keep/trade records;
- the grit pool, only for a character without the grit class feature.

Everything else stays: class deeds, every Extra Grit rank (a completed trade keeps the Extra Grit it gave), other feats
and the class grit pool. A feat choice spent on Amateur Gunslinger, and anything taken through it (Extra Grit or Gun
Twirling on a character without class grit, which then has no effect), can be chosen again through the normal respec.

## Presentation

The inherited crossbow bolt of firearm shots is hidden (the mechanical projectile, its hit or miss and its impact are
unchanged). A short muzzle burst appears at the muzzle of the pistol that fired. Animation of off-hand shots is still
under review.
