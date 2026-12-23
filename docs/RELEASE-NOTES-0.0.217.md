# Tabletop Added Rules v0.0.217

## Heirloom weapons and katanas

- With Favored Class traits on, **Heirloom Weapon** now offers the Katana to everyone and the Elven Branched Spear to Elves. The katana's proficiency choice covers wielding it in two hands.
- Characters with martial weapon proficiency can equip a katana without Weapon Proficiency (Katana). Wielding it in one hand still takes the -4 penalty.
- The Heirloom Weapon choices now also appear with a translated Favored Class.
- A katana held with a wakizashi now uses its one-handed grip.

## Bonuses return after a polymorph

Some polymorphs left bonuses that depend on the weapon in hand switched off after the form ended. They now return at once. This covers the combat maneuver bonus of heirloom Nodachi, Katanas and Elven Branched Spears, and the bonuses of Wayfarer's Oath, Falling Petal, Moonlit Crossing and Boughkeeper. These bonuses also no longer stay on in forms without attacks. Use Off-Hand Pistol keeps your setting when a form ends.

**Known issue:** if you load a save made during a form, the weapon counts as an empty hand when that form ends. Switch to another weapon set and back, then switch Use Off-Hand Pistol on again. The evidence points to the game's own handling of weapon slots; see [Known issues](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.217/KNOWN-ISSUES.md).

## Firearms

- With **Deadeye** armed, an early firearm can fire from up to two range increments away without walking in first: 40 ft with a pistol, 80 ft with a musket and 20 ft with a blunderbuss's direct shot. A shot that needs this longer reach takes -2 to hit, and the order fires a single shot. [More about the range](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.217/docs/DEADEYE-ARMED-RANGE.md)
- **Ranged Spellstrike** with an empty firearm now reloads first, then casts the spell once on the first loaded shot. If the gun can't be reloaded, you keep the spell slot.
- Firearms no longer benefit from Crossbow Training or from crossbow versions of Weapon Focus and similar feats. Point-Blank Master and Weapon Mastery taken for a crossbow therefore no longer cover firearms.
- Gun Chemists can take **Ability Focus (Bombs)**, and items that improve bombs apply where they make sense. [See the list](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.217/docs/GUN-CHEMIST-BOMB-GEAR.md)

## Other mods and teleport

- With Arms and Armor, wielding a katana, wakizashi or elven branched spear without proficiency no longer applies the -4 penalty twice.
- With Weapon Focus Plus, Elven Branched Spear joins Spears, Wakizashi joins Light Blades, and Katana and Nodachi join Heavy Blades.
- The button on the arrival window at a settlement now reads Settlement Teleport even when no teleport spells are listed.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,023 existing blueprint identities are kept, and ten are added for the new Heirloom Weapon choices.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,513 tests).
- **In the game, all changes together.** A development build of the same source, without the version change, passed three scripted checks: Deadeye's longer range, saving and loading during a form with Call of the Wild and Favored Class, and Ranged Spellstrike with an empty firearm. Scripts drove these checks; nobody played through them by hand.
- **In the game, on earlier builds.** The other firearm, katana and mod compatibility changes were checked before everything was combined. Details are in the [reporter repairs record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.217/docs/REPORTER-REPAIRS-HANDOFF.md).
- **Not checked in the game.** The Settlement Teleport label, forms that end by expiry, dispelling, death or rest, and shields after loading a save made during a form. The release ZIP itself has automated validation and has not been run in the game.
