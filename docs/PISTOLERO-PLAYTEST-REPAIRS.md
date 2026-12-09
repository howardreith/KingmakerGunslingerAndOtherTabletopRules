# Pistolero playtest repairs

Status: **development checkpoint for owner review; not merged, not released.** Branch
`codex/pistolero-playtest-repairs`, based on master `7180aaff2` (v0.0.205, PR #267 merged at `d72fe7d37`).
The owner's playtest log identifies `0.0.205-dual-pistols`. The mission brief, the owner's eleven stills and the
original Unity log stay in the lab, not in the repository. This record cites what each still shows.

Native evidence: guarded loader-compat sessions in the disposable game copy (Kingmaker 2.1.7b) on a byte copy of the
owner's UMM 0.33.0 profile. The sessions run the mod alone; the `-provider` sessions add Call of the Wild and
Proper Flanking 2. Development candidates are built by `Build-Local -DevelopmentPurpose`. Identities are listed in
"Candidates and sessions". Raw evidence (logs, frames, saves) stays under `runtime-evidence/loader-compat/` in
the lab.

## Sprint 1: Amateur Gunslinger retired; firing needs the grit class feature

**Reproduced.** In the owner's two character-creation stills (00:33:57, 00:34:27), a new Human Pistolero's first
level shows an "Amateur Gunslinger Trade" row. It is blank with Show Unavailable off, and shows two red options
(Keep, Trade for Extra Grit) with it on. The row came from `GritFeatsModule` inserting the exchange selection into
the Gunslinger's first level.

**Changed.**
- Amateur Gunslinger, Keep Amateur Gunslinger, the Amateur Gunslinger Trade selection and the Trade option are no
  longer offered: they are not published in any feat selection and not inserted into the Gunslinger's first level.
  Their four released identities stay registered and hidden, with unchanged GUIDs, so older saves deserialize.
- `AmateurRetirement` runs at the native end-of-unit-load seam (`UnitEntityData.PostLoad`) and removes only what is
  attributable to Amateur Gunslinger:
  - the Amateur fact;
  - the deed chosen through it, when Amateur was that deed's sole source (the reviewed source and class-level rule);
  - the keep marker and the trade selection;
  - the grit pool, when no class grit feature owns it.

  It keeps:
  - class deeds;
  - every Extra Grit rank (a completed trade keeps the Extra Grit it gave, through the retained trade fact);
  - other feats;
  - the class pool.

  A deed whose origin cannot be decided this way is kept and logged. Each retirement logs one line,
  `[grit-feats][amateur.retired]`.
- Grit ownership is one identity, `GritOwnership.HasClassGrit`: the Gunslinger's Grit or the Mysterious Stranger's
  alternate grit, owned even at zero points. It now governs:
  - the Extra Grit and Gun Twirling prerequisites;
  - firearm grit recovery;
  - Gun Twirling's free holster;
  - grit regain during a firing sequence.

  A leftover pool or a feat alone grants nothing.
- Player firearm use (owner rule): a party character without the grit class feature cannot fire this mod's
  firearms. These orders are refused before any action, round or resource is spent:
  - attack construction (clicks, controller and automatic attacks);
  - the desktop auto-use click;
  - automatic Reload Firearm commands from the brain.

  The refusal shows the warning "*Name* cannot fire *firearm*: firing a firearm requires the grit class feature
  (a Gunslinger level)." Separately, the discharge seam misses without consuming a round, as a backstop.
  Carrying, equipping, trading and reloading stay available. Characters outside the party are not restricted.
- The `amateur-gunslinger` icon concept, its production record and its packaged export are retired. Its four
  consumers are recorded as hidden internal identities. Extra Grit keeps the `extra-grit` icon. Historical approval
  records are unchanged.

**Native observation.**
- *Legacy saves* (`pistolero-legacy-setup`, built from the released v0.0.205 product source with the new harness):
  the fixture main character was rebuilt by the native respec and native level-ups into four released builds and
  saved:
  - Amateur-only;
  - a kept deed overlapping a class grant;
  - a completed trade with Extra Grit 2;
  - a Mysterious Stranger keep.

  Copies were loaded on the candidate (`pistolero-legacy-check`):

  | Build | After load (candidate) | Second load of the candidate's own save | Ordinary native respec |
  |---|---|---|---|
  | Amateur-only (Fighter 1) | Amateur, its Quick Clear and the Amateur pool removed; firing refused | identical; no retirement line | Amateur not listed; no trade selection |
  | Keep (Fighter 1, Gunslinger 1) | Amateur and keep marker removed; Quick Clear kept (class); class pool kept | identical | Amateur not listed |
  | Trade (Fighter 3, Gunslinger 1) | Extra Grit rank 2 kept; trade fact kept (hidden); class pool 5/5 | identical | Amateur not listed |
  | Mysterious Stranger keep | Amateur removed; Quick Clear removed (the archetype does not grant it); Mysterious Stranger grit kept | identical | Amateur not listed |

- *Firing rule*, measured on a fixture main character: Fighter 1, no grit class feature, given Exotic Weapon
  Proficiency (Firearms), holding a borrowed loaded mundane pistol. The same results were measured with Proper
  Flanking 2. In every case the round was not consumed, ammunition was unchanged and the cooldown was untouched:
  - native click: refused, warning shown, no command;
  - two pistols: refused;
  - auto-use reload click with an empty pistol: refused, no reload;
  - automatic construction: none;
  - the character's own brain: no command (its automatic reloads were refused);
  - the discharge backstop: auto-miss.

  Controls: a level-1 Pistolero and a level-1 Mysterious Stranger at **zero grit** each fired and hit by an
  accepted order.
- *Quick Draw control* (no grit class feature), drawing a longsword in combat, observed with the native charge:
  - with Quick Draw: free (move cooldown 0). With Proper Flanking 2 installed, the feat is Proper Flanking 2's
    Quick Draw.
  - without Quick Draw: the native move action is charged (3 s).

## Sprint 2: Up Close and Deadly

**Reproduced.**
- The Soldier still (00:42:59) shows the order: 6 damage, "Kobold Soldier dies!", then the pistol attack line "Hit"
  and 2 damage.
- The native ranged attack applies its weapon damage when the projectile lands: `RuleAttackWithWeapon` launches a
  projectile that carries a `RuleAttackWithWeaponResolve`, which triggers the prepared `RuleDealDamage` only on a hit.
  This is from the decompiled 2.1.7b IL.
- The deed's packet was dealt in the attack's `OnEventDidTrigger`, which is at launch. So it landed before the
  weapon damage, and the killing-blow check read only the weapon packet, in the state after damage.

**Changed.**
- The attack roll still decides the deed and consumes the armed state. The 1 grit is paid, and the packet dealt, in
  the resolve postfix, after the weapon damage. A miss resolves too, so a graze is delivered there.
- The packet carries no weapon and names Up Close and Deadly as its reason, so the native damage tooltip names the
  source. A hit's dice are marked precision. A graze carries the pre-rolled deed dice, halved natively (rounded
  down). A graze whose half rounds down to 0 (a 1 on 1d6) is an explicit zero packet, because native halving keeps a
  minimum of 1.
- A combat-log line names the deed, actor, firearm, target, amount and grit, for example
  "Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 → 1)." or
  "...missed Kobold Sentry: graze 1d6 = 5, half = 2 (grit 1 → 0)."
- The killing blow is judged once per shot, over every packet of that shot. The target's hit points and eligibility
  (in combat, not helpless, level) are snapshotted in the resolve prefix, before the hit. An award adds the line
  "*Name* regains 1 grit: killing blow on *target* (grit 0 → 1 of 3)." No line is written when the pool is full.
- The ability and feature text are the owner's. The armed tooltip names the current turn and delivery on resolution.

**Native observation** (`pistolero-up-close-lethal`, level-5 Pistolero, 2d6; levelled hostiles):

| Case | Packets in order (target hit points) | Grit (before shot → after) | Award |
|---|---|---|---|
| Weapon damage kills, armed | pistol 1d8 (1 → −8), then deed 2d6 = 12 precision (−8 → −20) | 1 → 0 → 1 | once |
| Deed crosses (induced: target left at 1 HP after the pistol packet) | pistol 10 (400 → 390, then set to 1), deed 2d6 = 10 (1 → −9) | 1 → 0 → 1 | once |
| Graze kills, odd roll | deed graze 2d6 = 7, half 3 (1 → −2); no weapon damage | 1 → 0 → 1 | once |
| Unarmed shot kills | pistol only (1 → −7) | 1 → 2 | once |
| Survivor hit | pistol 7, deed 10 precision | 1 → 0 | none |
| Helpless target | pistol, deed | 1 → 0 | none (ineligible before the hit) |
| Below level threshold (target HD 1, shooter 5) | pistol, deed | 1 → 0 | none |
| Full pool, unarmed | pistol (1 → −9) | 3 → 3 | none (no line) |
| Sneak attack (helpless target) | pistol 1d8 + sneak 1d6 (precision, sneak) as one packet; deed 2d6 precision separate | 1 → 0 | none |
| Confirmed critical kills | pistol ×4 (1 → −27); deed 5, not multiplied | 1 → 0 → 1 (critical) → 2 (killing blow) | once each clause |
| Dual pistols, off-hand shot kills | off-hand pistol (1 → −9), deed 6 | 1 → 0 → 1 | once |

The earlier deed diagnostic (`pistolero-up-close-damage`, reusing the REP-02 controls) re-runs on the candidate. The
dice progression (1d6 at 1, 2d6 at 5, 3d6 at 10, 4d6 at 15, 5d6 at 20, with the 4/9/14/19 boundaries) is in the
domain policy checks.

The two identical "Firearm: Touch AC" rows in the stills are per armor-class calculation of one shot, not two
attacks: each case above has exactly one attack roll per shot.

## Sprint 3: the off-hand pistol's held pose

**Reproduced.**
- The owner's stills show the off-hand pistol alone pointing back past the hip (00:56:21, 01:00:20) and in the
  two-pistol still (01:04:57). The main-hand control points forward (01:00:31).
- Native survey (`pistolero-pose-survey`): the female Human custom-character rig and the Small (halfling) rig both
  show it. With no offset, the held off-hand pistol's barrel points backward (forward dot −0.90 on the female Human,
  −0.93 on the Small rig), while the main-hand barrel points forward (+0.90 to +0.94). The grip is in the palm in
  both hands (0.021 m on the female Human, 0.016 m on the Small rig).

**Changed.**
- The native hand attach (`UnitViewHandSlotData.AttachModel`) parents a held weapon to `R_WeaponBone` or
  `L_WeaponBone` at identity, then applies the prefab's own `EquipmentOffsets` for that hand. Native one-handed
  weapons carry off-hand rotations about half a turn from their main-hand ones; the census of the dagger, short
  sword, rapier, longsword, light hammer, kukri, handaxe, light mace and sickle prefabs shows this.
- The one-handed firearm meshes (pistols and revolvers, every variant) had none. They now carry native
  `EquipmentOffsets`:
  - main hand: identity, unchanged;
  - off hand: a half turn about the weapon bone's Z axis;
  - empty slot and race tables (both null-safe).

  Stored placements are unchanged. The fix is per hand and attachment, not a global asset rotation.

**Native observation (candidate):**

| Pose | Female Human off-hand barrel forward | Small rig off-hand barrel forward | Grip to palm |
|---|---|---|---|
| Off hand alone, idle | 0.84 to 0.88 (slightly splayed outward) | 0.84 to 0.87 | 0.021 m / 0.016 m |
| Two pistols, idle | 0.92 to 0.94 | 0.95 to 0.98 | same |
| At the off-hand pistol's own attack roll | 0.95 | 0.95 | same |
| Main hand (control, unchanged) | main 0.91 to 0.97 | main 0.91 to 0.97 | same |

- Stowed in the world, a pistol has no model. This is the existing Hidden holster policy, so nothing can stick
  through the torso. The inventory doll room shows the held pistols.
- Stills and the world clip are listed under "Presentation evidence". The Small-character muzzle flash, which the
  owner accepted, is unchanged and separate from this grip correction.

## Sprint 4: automatic reload, Quick Clear and attack modifiers

**Changed.**
- With two pistols, a Reload Firearm the game generates itself loads whichever pistol needs a reload when the
  off-hand choice would pick one that cannot take it. This covers the desktop auto-use click, auto-use availability
  and the automatic attack brain (`AutomaticReloadScope`). An explicit Reload Firearm keeps the player's choice.
- The Use Off-Hand Pistol description adds the owner's sentence, "During an attack, automatic reloading uses
  whichever pistol needs a legal reload for its next shot."
- Quick Clear's unavailable banner is exactly "The firearm to clear must be broken." Its checks are unchanged:
  Broken from a misfire, grit, the action, and Wrecked going to Repair Firearm.

**Native observation** (`pistolero-reload-matrix`):
- *Eligible dual full attack* (level-1 Gunslinger with paper cartridges and Rapid Reload, Gun Twirling's free
  holster with Quick Draw, auto-use on), each loadout with the selector off and on:
  - main empty / off loaded: one paper reload;
  - reversed: one paper reload;
  - both empty with two cartridges: both reloaded.

  Each scheduled shot reloads its own pistol, logged `dual.reload-before-attack hand=Primary` and
  `hand=Secondary`. Ammunition spent equals rounds fired.
- *One cartridge, both empty*: only the main-hand attack is planned and fired; one cartridge is used and the
  off-hand attack is skipped.
- *Auto-use off*: no reload is slipped in; the order does not fire.
- *One pistol, auto-use*: the reload is queued, then fired; one cartridge.
- *Quick Clear* (two pistols):
  - selector off, both Broken: the standard Quick Clear clears the main hand (0 grit), then the move Quick Clear
    clears the off hand (1 grit), with no toggle change;
  - selector off, only the off hand Broken: the off hand is cleared directly;
  - selector on, both Broken: the off hand is cleared.

  When unavailable, the native slot click shows the banner "The firearm to clear must be broken." (stills).
- *Two-weapon modifiers* (level-7 Gunslinger, Dexterity 18, two mundane pistols), native attack bonus without a
  target and each roll's bonus:

  | | Main | Off |
  |---|---|---|
  | Without Two-Weapon Fighting | +5 (−6) | +1 (−10) |
  | With Two-Weapon Fighting | +7 (−4) | +7 (−4) |

  This matches the expected −6/−10 and −4/−4. The owner's level-7 still (+8/+3, off hand +3, Pistol +1 main) fits
  −6/−10 with one further +1 on both hands. No discrepancy was demonstrated, so nothing was changed.

## Candidates and sessions

## Presentation evidence

## Not observed / deferred
