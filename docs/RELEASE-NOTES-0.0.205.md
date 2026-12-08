# Tabletop Added Rules v0.0.205

## Dual pistols

- **Two pistols, no special feat needed.** Any early pistol (the mundane pistol, Pistol +1 to +5, Reliable Pistol +1
  to +5, Duelist's Rebuttal, The Last Word and Dead Reckoning) can be held and fired in each hand. A full attack makes
  your main-hand iterative attacks plus off-hand attacks with the normal two-weapon penalties; Improved and Greater
  Two-Weapon Fighting add off-hand attacks. Rapid Shot and haste add one attack overall. Each pistol fires its own
  round, and a pistol that cannot fire loses only its own attacks. Revolvers, muskets, blunderbusses and rifles keep
  their existing behavior.
- **Reloading needs a free hand.** With a pistol in each hand, Reload Firearm explains that a hand must be freed first.
  Gun Twirling's free holster with Quick Draw supplies the hand. The new **Use Off-Hand Pistol** toggle (no action)
  chooses which pistol Reload Firearm, Quick Clear, Repair Firearm, Lightning Reload and the single-shot deeds use.
  Each order keeps the pistol it was given for. An order whose pistol is no longer in your hand is cancelled before it
  acts, so no action is spent.
- **Attacks of opportunity.** Reloading and holstering an early pistol provoke; drawing does not. A reaction resolves
  before the reload completes, and a reload interrupted by it spends no ammunition. During a full attack an empty
  pistol is reloaded only when the reload is genuinely free (auto-use on and a legal hand). Lightning Reload can supply
  one free reload per round. A Lightning Reload waiting for a reaction keeps the ammunition it started with. Switching
  Use Paper Cartridges meanwhile makes the ordinary free reload instead when that is now free. Reconsidering the reload
  does not give the foe a second reaction to the same holster.
- **New feats.**
  - **Quick Draw** (combat feat, base attack bonus +1): "Drawing any weapon is a free action. A weapon-set change still
    costs a move action if it puts away a weapon, unless another ability makes that holster free."
  - **Gun Twirling** (grit feat): spend 1 grit to feint with a one-handed firearm. With Quick Draw and at least 1 grit,
    holstering a one-handed firearm is free; it still provokes.
  - **Amateur Gunslinger:** grit and one deed for characters without a grit class. On taking a first Gunslinger level
    you keep it or trade it for **Extra Grit**.
- **New icons.** The five dual-pistols icons (Quick Draw, Gun Twirling, Amateur Gunslinger, Extra Grit and Use Off-Hand
  Pistol) come from the owner's icon pack, and the owner approved the exact exported images.

## Changes that reach players who do not use two pistols

- **Free hand for every one-handed firearm reload.** A character holding a shield or a melee weapon in the other hand
  can no longer reload a one-handed firearm until that hand is freed. A buckler hand counts as free. Existing saves
  load unchanged.
- **Putting a weapon away in combat provokes.** Voluntarily putting any weapon away from your hands in combat
  provokes attacks of opportunity once per weapon. This covers switching weapon sets and unequipping into the inventory
  from the inventory screen. Drawing, dropped weapons, shields, natural weapons and the inventory preview do not provoke.
- **Broken early pistols** take −2 on attack and damage. Other firearm families keep their previous Broken behavior.
- **Projectile presentation:** the firearm bolt is hidden in flight and a small muzzle burst plays at the firing pistol.
- **With Proper Flanking 2** its Quick Draw stays the only Quick Draw. Its free stowing is narrowed to the rule above,
  and its feat keeps its name and art but shows the shared description. A character who took this mod's Quick Draw
  earlier keeps a working Quick Draw.
- **Load order:** the mod now loads after Call of the Wild whenever both are installed.

## Owner decisions

- The owner accepted the dual-pistols work at the reviewed PR head `f83a3bfbe`
  ([pull request #267](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/267)) after ten
  independent review rounds.
- The five icon exports are approved. The Small-character muzzle flash is accepted as it is.
- The buckler rule follows the owner's ruling: a strapped buckler leaves an otherwise empty hand available to reload.
- Sheathing provokes only for voluntary stows (owner ruling).

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 previously released blueprint
  identities. It appends eleven new identities for the feats, the trade choices, the feint and the off-hand toggle.
- **Where the game evidence comes from:** guarded runs of development builds in a disposable copy of Kingmaker 2.1.7b,
  mostly on a byte copy of the owner's UMM 0.33.0 installation. Some runs added Call of the Wild and Proper Flanking 2,
  and one used the owner's full mod stack for an area change. The acceptance ledger
  ([docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md))
  lists each observation, and docs/evidence/dual-pistols/native-runs.json indexes the 163 sessions. Units are mostly
  synthetic fixtures. The runs were not repeated on this release package, and installation into a live game was not
  tested. The merged source passed the complete domain suite (3,331 of 3,331).
- **Known limits:** the Advanced Revolver stays unequippable because its six-round state cannot be saved. Kingmaker
  has no hidden weapons and no draw step for thrown weapons. After each pistol shot in melee, the tested foe made an
  extra attack of opportunity that no reload or holster provoked. This is consistent with Pathfinder's rule that a
  ranged attack while threatened provokes, but the exact Kingmaker trigger was not confirmed.
- The player guide is [docs/DUAL-PISTOLS.md](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/DUAL-PISTOLS.md).
