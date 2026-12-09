# Tabletop Added Rules v0.0.206

## Pistolero playtest repairs

This release repairs what the owner's v0.0.205 playtest found. The full record, with what was observed in the game,
is in [PISTOLERO-PLAYTEST-REPAIRS.md](PISTOLERO-PLAYTEST-REPAIRS.md); the player guide is
[DUAL-PISTOLS.md](DUAL-PISTOLS.md).

- **Firing a firearm needs the grit class feature.** A character fires this mod's firearms only with at least one
  Gunslinger level (any archetype; the Mysterious Stranger's grit counts, and zero grit points is enough). A character
  without it can still carry, equip, trade and reload a firearm.
  - With nothing but a firearm to attack with, the attack is refused before it spends an action, a round or
    ammunition, with the warning "*Name* cannot fire *firearm*: firing a firearm requires the grit class feature (a
    Gunslinger level)." This holds for mouse, controller and automatic attacks.
  - With another weapon (a sword beside a pistol, or a bite beside two pistols), the character attacks with that weapon
    as usual and the pistol shots are left out. A Wrecked pistol in the other hand does not stop the sword.
  - A character left with only a firearm under automatic play stands idle and is told why once.
- **Amateur Gunslinger is retired.** The feat and its first-level trade row are no longer offered. A new Gunslinger's
  first level has its normal feat choices.
- **Up Close and Deadly (Pistolero).**
  - The extra damage is dealt when the shot lands, after the pistol's own damage, and the damage tooltip names Up
    Close and Deadly as its source.
  - The combat log says what the deed did, for example "Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for
    +2d6 = 7 precision (grit 2 to 1)." A miss shows the graze roll and its half.
  - Regaining grit is announced, for example "Valerie regains 1 grit: killing blow on Kobold Soldier (grit 0 to 1 of
    3)." A killing blow is judged once per shot, whichever part of the damage drops the target.
  - The ability text is the owner's wording.
- **Off-hand pistol.** A pistol or revolver held in the off hand now points forward with the grip in the palm, in the
  world and on the inventory doll. A pistol fired from the off hand without a second pistol now aims at its target.
  Stowed pistols are still not drawn in the world.
- **Reloading with two pistols.** A reload the game issues by itself (clicking an enemy with Reload Firearm on
  auto-use, or the character's own automatic play) loads the pistol that needs it, whatever Use Off-Hand Pistol is set
  to. The toggle's tooltip says so.
- **Quick Clear.** When neither pistol is broken, the banner reads "The firearm to clear must be broken."

## Saves made with v0.0.205

Saves load. On load the mod removes only what Amateur Gunslinger granted:

- the Amateur Gunslinger feat, the deed chosen through it when nothing else grants that deed, and its hidden keep and
  trade records;
- the grit pool, only for a character without the grit class feature.

Class deeds, every Extra Grit rank (a completed trade keeps the Extra Grit it gave) and other feats stay. A feat
choice that was spent on Amateur Gunslinger can be chosen again through the normal respec. A character who had only
Amateur Gunslinger can no longer fire a firearm.

No blueprint identity was added, removed or reordered: all 7,957 released identities are preserved.

## Known issues

- A character **with** the grit class feature holding a melee weapon and a Wrecked pistol can still have the melee
  attack cancelled (issue #270). This is unchanged from v0.0.205.
- Automatic play of a Gunslinger whose pistol is empty with auto-use reloading off has not been examined (issue #271).

## Verification

Development candidates c7 to c14 were run in a disposable game copy with the owner's Unity Mod Manager 0.33.0
profile; the final product source is candidate c14. The record lists every session. The owner's live installation and
saves were not touched.
