# Tabletop Added Rules v0.0.220

## Firearm feats

- **Point-Blank Master** can now be taken for a pistol, musket or blunderbuss once you have Weapon Specialization with that firearm. Firing it then provokes no attacks of opportunity. Reloading and holstering still do.
- With Call of the Wild, Weapon Focus with a firearm now qualifies for the Investigator's **Ranged Study**.
- With Call of the Wild, Weapon Focus with a firearm now qualifies for **Snap Shot** and **Improved Snap Shot**:
  - You threaten nearby enemies with the main-hand firearm while it is loaded.
  - While it is empty, you threaten only if Reload Firearm is on automatic use and you can reload as a free action. If that reload provokes attacks, they happen first.
  - If you choose other cartridges before the firearm is loaded, the reaction ends without a shot and nothing more provokes.
- Weapon Focus with a crossbow no longer makes a firearm threaten through Snap Shot.

## Gun Chemist

- With Tweak or Treat, **Extra Discovery** now offers a Gun Chemist's own discoveries at their usual levels, and leaves out the bombs that Alchemical Ordnance replaces.
- The Spell DC option of the **Ring of Circumstances** now raises the save DC of infused rounds by 1, as it already did for bombs. The option must be on when the round is infused.
- The combat log now shows the whole formula for infused rounds, such as "7d4+10 = 29". Damage has not changed.

## Black Tentacles with Kingmaker Mounted Combat

- With Mounted Combat 0.2.30, 0.3.0 and 0.3.1, a ridden mount held by the tentacles tries to escape with its own standard action again.
- A rider held by the tentacles is no longer carried off by a free mount. The pair stays in place until both are free. The mount can still attack where it stands.

## Display

- With Weapon Focus Plus, firearms are no longer labelled as crossbows, and katana, wakizashi, nodachi and elven branched spear show their group.
- A pistol stored in another weapon set no longer floats beside the character in the inventory.
- Pointing an empty firearm at an enemy with automatic reloading no longer leaves an upright dashed line on the character.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,034 existing blueprint identities are kept, and none are added.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,537 tests).
- **In the game, all changes together.** A development build of the same source, without the version change, passed two scripted checks: Snap Shot when the cartridge choice changes, and a held rider on a free mount with Mounted Combat 0.3.1. Scripts drove these checks; nobody played through them by hand.
- **In the game, on earlier builds.** The other changes were checked before everything was combined. Details are in the [firearm record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.220/docs/V217-FIREARM-FOLLOWUP-HANDOFF.md) and the [Black Tentacles record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.220/planning/BLACK-TENTACLES-ACCEPTANCE.md).
- **Not checked in the game.** Mounted Combat 0.3.0. The dashed line has one confirmed cause; another cause may exist. The release ZIP itself has automated validation and has not been run in the game.
