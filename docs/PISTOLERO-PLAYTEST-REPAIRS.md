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
- *Native new-character screen*: the free custom-character screen (`Player.CreateCustomCompanion`, which shows "New
  Mercenary"; it is the same native build screen as new-character creation). Choices: female, Human, Gunslinger,
  Pistolero, stats, then skills. The Abilities phase was opened by its own unlock flag because stats and skills set
  through the controller do not refresh the screen's phase unlocks. Its first level lists exactly two feat choices
  (the basic feat and the Human bonus feat) and no trade row, both with Show Unavailable off and on (stills). The
  level was committed through the native screen: the new character holds two feats, no Amateur Gunslinger and no
  trade facts, and owns class grit (pool 1/1).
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
  down). A graze whose half rounds down to 0 (a 1 on 1d6) deals no packet at all, because native damage keeps a
  minimum of 1 for every packet (an explicit zero packet was tried in an earlier candidate and dealt 1). The grit is
  still spent and the log line shows the roll and the 0 half.
- A combat-log line names the deed, actor, firearm, target, amount and grit, for example
  "Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 to 1)." or
  "...missed Kobold Sentry: graze 1d6 = 5, half = 2 (grit 1 to 0)." (The log font has no arrow glyph: a first
  candidate's "→" rendered as a blank.)
- The killing blow is judged once per shot, over every packet of that shot. The target's hit points and eligibility
  (in combat, not helpless, level) are snapshotted in the resolve prefix, before the hit. An award adds the line
  "*Name* regains 1 grit: killing blow on *target* (grit 0 to 1 of 3)." No line is written when the pool is full.
- The ability and feature text are the owner's. The armed tooltip names the current turn and delivery on resolution.

**Native observation** (`pistolero-up-close-lethal` on c8, 20261209T071542Z; a level-5 Pistolero, so 2d6; levelled
hostiles; the attack command with a requested natural roll):

| Case | Packets in order (target hit points) | Grit, in the order the callbacks ran | Award |
|---|---|---|---|
| Weapon damage kills, armed | pistol 1d8 = 7 (1 → −6), then deed 2d6 = 10 precision (−6 → −16) | 1 → 0 → 1 | once |
| Deed crosses (induced: target left at 1 HP after the pistol packet) | pistol 8 (400 → 392, then set to 1), deed 2d6 = 11 (1 → −10) | 1 → 0 → 1 | once |
| Graze kills, odd roll | deed graze 2d6 = 9, half 4 (1 → −3); no weapon damage | 1 → 0 → 1 | once |
| Unarmed shot kills | pistol only (1 → −7) | 1 → 2 | once |
| Survivor hit | pistol 8, deed 7 precision | 1 → 0 | none |
| Helpless target | pistol (1 → −10), deed | 1 → 0 | none (ineligible before the hit) |
| Below level threshold (target HD 1, shooter 5) | pistol (1 → −9), deed | 1 → 0 | none |
| Full pool, unarmed | pistol (1 → −6) | 3 → 3 | none (no line) |
| Sneak attack (helpless target) | pistol 1d8 = 11 + sneak 1d6 = 6 (precision, sneak) as one packet; deed 2d6 = 6 precision, separate | 1 → 0 | none |
| Confirmed critical kills | pistol ×4 = 41 (1 → −40); deed 6, not multiplied | 1 → 2 (critical, at the attack roll) → 1 (deed paid, when the shot lands) → 2 (killing blow) | once for each clause |
| Two pistols, off-hand shot kills | off-hand pistol 8 (1 → −7), deed 11 | 1 → 0 → 1 | once |

The combat log shows "Up Close and Deadly: …'s Pistol missed …: graze 2d6 = 8, half = 4 (grit 1 to 0)." and
"… regains 1 grit: killing blow on … (grit 0 to 1 of 3)." (still `up-close-grazeKills-1.jpg`). The harness's
unnamed test units show as "-unit name not set-"; real characters and creatures show their names.

**Up Close re-run** (`pistolero-up-close-damage` on c8, 20261209T071012Z, all four launches PASS): the REP-02 controls
re-run on the repaired delivery. Results:
- an ordinary hit adds 1d6 precision as rolled;
- a confirmed critical's deed is not multiplied;
- a miss grazes for the recorded roll halved and rounded down (2 → 1);
- a graze whose roll is 1 deals no packet while the grit is still spent (2 → 1);
- an unarmed shot has no deed component and spends nothing.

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
| Off hand alone, idle | 0.84 to 0.88 (splayed slightly outward, as the mirror of the main hand) | 0.87 to 0.88 | 0.021 m / 0.016 m |
| Two pistols, idle | 0.92 to 0.95 | 0.93 to 0.98 | same |
| Two pistols, at the off-hand pistol's own attack roll | 0.95 | 0.95 | same |
| Off hand alone, at its attack roll | 0.69 (outward) | 0.54 (outward) | same |
| Main hand (control, unchanged) | 0.92 to 0.97 | 0.91 to 0.97 | same |

Before the fix, all off-hand rows read −0.86 to −0.93: the barrel pointed back past the hip.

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

## Review follow-up (changes requested on PR #269 at `cef318c2e`)

**Status: implemented, covered by domain tests and observed in the game.** Candidates:

| Candidate | Commit | Package SHA-256 | Sessions (all PASS) |
|---|---|---|---|
| c9 | `94288ef8b` | `625ba50db889c906930594f487387595f9e7b0b12f0c154b583ab9e46971e079` | `pistolero-firing-pose` 20261209T145052Z, `pistolero-firing` 20261209T145351Z, `pistolero-up-close-lethal` 20261209T150059Z |
| c10 | `0ef226312` (c9 plus the attack-only clip and the one-hand penalty rule) | `2f884819187ea40202883a617d2da13bb52e2917d64717e64d79172527a540e1` | `pistolero-firing-pose` 20261209T152233Z, `pistolero-firing` 20261209T152519Z |
| c11 | `09c83abcf` (c10 plus the second review's two attack paths) | `858b54c46c8a36c3202471b24e1458a0d1eb13d3f3262624ebfcb294f98e5a3a` | `pistolero-firing` 20261209T163908Z, `pistolero-firing-pose` 20261209T164517Z, `pistolero-reload-matrix` 20261209T164826Z |
| c12 | `e64414726` (c11 plus the third review's controller and attack-list refusals) | `a83c23310b475ca78ab834baf2139f5b04aa1257c2f9bbd169300841c4655e8b` | `pistolero-firing` 20261209T182249Z, `pistolero-reload-matrix` 20261209T182743Z |
| c13 | `70892996d` (the c12 product source; harness commits only) | `d49d20a8165f711ccc58670a8e010c899cd763276635799b0e574d2e64091c10` | `pistolero-controller-routes` 20261209T192232Z, with the harness built from `52d16b1fa` |
| c14 | `b5ceab3bf` (c12 plus the fourth review's automatic-play availability and bounded logging; the current product) | `1b5edd6181de4cfc534243664e5e1cb167647a282a3b600fb9dea85ef0aaab66` | `pistolero-controller-routes` 20261209T201209Z (controller, raw and automatic-play cases), `pistolero-firing` 20261209T201456Z |

All six development suites passed (1,300 tests each). The Up Close and log-line code is the same in c9 and c10, so the c9
lethal session stands for it. A first attempt at the c9 sessions was refused by the launcher's own preflight (after a
Steam restart, Steam's cloud log no longer showed "Sync Disabled" for App ID 640820 among its last six entries). The
check was not bypassed; the sessions ran once another lab's ordinary Kingmaker exit had written that line again.

### 1. The class-grit rule restricts the shot, not the order

The earlier check refused the whole attack order when either hand held a firearm. Now:
- attack construction refuses an order only when it would consist of nothing but shots (one pistol, or two);
- an order with another attack is built natively, and each firearm shot is removed where the native command builds its
  attack list (`FirearmShotWithholding`, on the single and the full attack list), before any animation, roll or round.
  A single attack falls to the hand the native rule would use next;
- the two-weapon penalty is not charged when the attacks that remain all come from one hand;
- the attack-roll backstop that misses without consuming a round is unchanged.

Domain case `pistolero-repairs.firearm-shot-restricted-per-shot`. **Native observation** (c10, `pistolero-firing`; the
fixture main character, a party member without the grit class feature; a hostile in reach; the pistol loaded):

| Loadout and order | Attack rolls made | Pistol after | Ammunition | Warning |
|---|---|---|---|---|
| Longsword main, pistol off; single attack through native attack construction | longsword, main hand, +6 | still loaded, Normal | unchanged | none (no shot was planned) |
| Longsword main, pistol off; native click, full attack | longsword, main hand, +6 | still loaded | unchanged | "Hedwirg cannot fire Pistol: …" |
| Control: longsword alone, full attack | longsword +6 | | | none |
| Control: longsword main, dagger off, full attack | longsword +4, dagger +4 | | | none |
| Pistol main, longsword off; single attack | longsword, off hand, +6 | still loaded | unchanged | shown |
| Pistol main, longsword off; native click, full attack | longsword, off hand, +6 | still loaded | unchanged | shown |

The sword attacks with the same bonus as with no off-hand item (+6), so no two-weapon penalty is charged for the
withheld shot; with an ordinary off-hand weapon the native penalty still applies (+4/+4). On c9 the last row attacked
at +2 (the penalty stood for a withheld main-hand shot); c10 removed it. The earlier rows of the firing rule (one
pistol, two pistols, auto-use reload click, automatic construction, discharge backstop, brain) still refuse as before
(repeated on c11).

**Second review (at `32ddf7a4e`): the surviving attack must not depend on the unused pistol.** Two paths remained:

- *A Wrecked pistol could still cancel the sword.* The attack command was still bound to the held firearm's order
  (`NativeFirearmAttackOrder`), whose submission and execution checks refuse a Wrecked firearm. A character who may
  not fire now gets ordinary native attack commands: firearm resolution for an order, both attack constructors and
  command initialization ask `FirearmUsePolicy.BindsFirearmOrder` first. Characters who fire keep every protection
  (accepted order, held-back sequence after a misfire, the Wrecked checks).
- *Two held pistols suppressed a natural attack.* The other-attack search returned early for two pistols, before it
  looked at additional limbs. It now reaches the limbs whatever the hands hold, and the two-pistol planner stands
  aside for a character who may not fire.

**Native observation** (c11, `pistolero-firing`; every case below is checked by the probe itself, which fails the
session on a pistol attack roll, a changed pistol, changed ammunition, an unfinished command or a missing attack):

| Loadout and order | Attack rolls made | Pistols after | Ammunition |
|---|---|---|---|
| Longsword main, **Wrecked** pistol off; single attack through native attack construction | longsword, main hand, +6 | Wrecked, empty (unchanged) | unchanged |
| Longsword main, **Wrecked** pistol off; native click, full attack | longsword, main hand, +6 | unchanged | unchanged |
| Control: longsword main and a bite; full attack | longsword +6, bite +1 | | |
| **Two loaded pistols and a bite**; single attack | one bite, +1 | both still loaded, Normal | unchanged |
| **Two loaded pistols and a bite**; native click, full attack | one bite, +1 (the control's number and bonus) | both still loaded | unchanged |

The six sword-and-pistol rows above repeated their c10 results on c11. The bite is a native additional limb
(`UnitBody.AddAdditionalLimb`, Bite1d6). `pistolero-reload-matrix` was repeated on c11 as a control for characters
who fire (PASS).

**Third review (at `c87d60f9d`): the controller route.** The controller's interact (`InGameInputLayer.OnInteract`)
builds its attack itself (`new UnitAttack`), without native attack construction. For a character who may not fire,
`CreateControllerAttack` returned that raw command, so a firearm-only order was not refused before it started; only the
attack-roll backstop stopped the shot, after the action was committed. Changed:

- `CreateControllerAttack` asks the same question as every other route (`FirearmUseEligibility.RefusesOrder`) and
  refuses a firearm-only order before a command exists (route `controller-attack`, with the warning). With another
  attack it returns the ordinary native command, whose shots are withheld as on desktop.
- Defence in depth for any other way such a command is built: when the native attack list would hold nothing but
  withheld shots, the command is marked at its list and stopped by the native start of its first attack
  (`FirearmShotWithholding`, on `UnitAttack.TryStartNextAttack`): the native `OnStart` interrupts it before any
  animation, roll, round or action. The attack-roll backstop remains behind that.

**Native observation** (`pistolero-controller-routes` 20261209T192232Z on c13, whose product source is c12's). The
controller cases call the native `OnInteract` with the native console selection on the actor, the controller's cursor
mode off and the hostile as its chosen target. That route only attacks out of combat, so both units are out of combat
at the input (recorded per case; a case not in that state is a finding), and the rolled initiative wait of an attack
begun out of combat is removed by the fixture, as in its in-combat cases. Every case fails the session unless it shows
its expected refusal or attack.

| Route and loadout (no class grit unless stated) | Outcome | Attack rolls | Standard action | Pistols and ammunition |
|---|---|---|---|---|
| Controller, one loaded pistol | refused, no command, warning shown | none | not spent | unchanged |
| Controller, two loaded pistols | refused, no command, warning shown | none | not spent | unchanged |
| Controller, longsword and loaded pistol | attack command, Success | longsword +6 | spent | unchanged |
| Controller, two loaded pistols and a bite | attack command, Success | bite +1 | spent | unchanged |
| Controller, **Gunslinger** with a loaded pistol (control) | attack command, Success | pistol, hit | spent | round fired |
| Raw `new UnitAttack`, one loaded pistol | stopped at its attack list; command ended Interrupt | none | not spent | unchanged |
| Raw `new UnitAttack`, two loaded pistols | stopped at its attack list; command ended Interrupt | none | not spent | unchanged |
| Own brain, **loaded** pistol, in combat for 5 s | every automatic attack refused at construction (**222 refusals**: see the fourth review below) | none | not spent | unchanged |
| Own brain, longsword and loaded pistol | automatic attack made | longsword +6 | spent | unchanged |

The product log shows the two controller refusals as `route=controller-attack`. A first run of this session (c12,
20261209T182040Z) failed by its own validity rule: the hostile had joined combat before the input, so the controller
route was not used; a second (c13, 20261209T184238Z) reached the route and showed both refusals and the Gunslinger
control, but its two melee cases ran out their time waiting on initiative. `pistolero-firing` and
`pistolero-reload-matrix` were repeated on c12 (PASS).

**Fourth review (at `c24e3acda`): automatic play rebuilt the refused attack on every update.** The 222 refusals in
five seconds above were a defect, not a pass. The native brain (`AiBrainController.SelectAction`) sets its next-command
delay only after it has issued a command; a refused construction returns none, so the brain chose the attack again on
its next update, about 44 times a second, and every refusal wrote two log lines. Changed:

- **At the brain's own availability question.** The native attack action (`BlueprintAiAttack`) now answers "not
  available" (`BlueprintAiAction.IsAvailable`, asked before scoring and before any command is built) for a character
  whose attack order would be refused whole (`AutomaticAttackAvailability`). The brain no longer constructs the attack.
  The answer is remembered per character and recomputed only when what it depends on changes (the grit class feature,
  the items in either hand, the natural weapons, whether hands are enabled) or once a second
  (`AutomaticAttackPolicy`). A change of answer writes one log line and, when the action becomes unavailable, shows
  the usual warning once so the player knows why the character stands idle.
- **Bounded logging everywhere.** A refusal repeated for the same character on the same route within three seconds is
  counted, not logged; the next line carries `repeatsNotLogged`. The class-grit refusal at attack construction no
  longer writes a second `attack.command-rejected` line.

The brain still asks its question on every update, as it does for any character with nothing to do; the answer is now
a remembered boolean.

**Native observation** (`pistolero-controller-routes` 20261209T201209Z on c14; the fixture main character's own native
brain, in combat, hostile 3 m away). The session fails if a refusal phase exceeds 3 refusals, 3 refusal log lines or
8 availability decisions in five seconds, shows a roll or a spent action, or never told the brain the action is
unavailable.

| Case | Five seconds of automatic play | After the change |
|---|---|---|
| Loaded pistol, no class grit | no roll, standard action not spent, round kept; **1 refusal, 1 refusal log line, 5 decisions**; the brain asked 322 times and was answered from memory; warning shown once | |
| Longsword and loaded pistol, no class grit | longsword attack at +6; pistol unchanged | |
| Loaded pistol, then **gains the grit class feature** | as the first row | fires within about one second; round consumed |
| Loaded pistol, then **a longsword is put in the other hand** | as the first row | attacks with the longsword (+6) within about three seconds; pistol unchanged |
| Loaded pistol, grit class feature from the start (control) | fires; round consumed; nothing refused | |
| A spawned level-1 Gunslinger (informational) | fires; nothing refused | |

The product log for the whole session (thirteen cases) holds 13 `use.denied-no-grit` lines, 6 `automatic-attack`
lines (three "unavailable", three "available") and no `attack.command-rejected` line. The controller and raw-command
cases repeated their c13 results on c14, and `pistolero-firing` passed on c14.

**Open, tracked separately** (issue #270). A character **with** class grit holding a sword and a Wrecked off-hand
pistol still has its attack commands bound to the firearm as in v0.0.205, so the Wrecked checks can cancel the sword
attack. This predates the follow-up, is outside the class-grit restriction and was not changed or examined here.

Not examined: automatic play of a character **with** class grit whose pistol is empty with auto-use reloading off.
That order is also refused at construction without a command, so the same per-update rebuild may exist there; it
predates this work.

### 2. The off-hand-only firing pose

**Cause.** Two held pistols already use the native Fencing clips, whose off-hand attack extends the firing hand at the
target. A pistol held in the off hand without a second pistol kept the inherited one-handed clips, whose off-hand
attack swings the arm outward.

**Changed.** The attack of every early pistol held in the off hand now plays the Fencing off-hand clip
(`OffHandPistolAttackClipPatch` re-points the native attack handle when it is created). The stance of a lone off-hand
pistol keeps its style, so the held pose reviewed above is unchanged. A first candidate (c9) switched the weapon's
whole style; that also changed the idle stance (barrel raised), so c10 limits the change to the attack. Domain case
`pistolero-repairs.off-hand-pistol-attack-style`.

**Native observation** (c10, `pistolero-firing-pose`). Each shot is read at the frame the engine launches its
projectile, which is the frame the product spawns the muzzle flash at the Muzzle marker, turned along the line from the
muzzle to the projectile's target point. "Angle" is between the visible barrel (grip to muzzle) and that line. Target
5.2 m ahead; two shots per single-pistol case.

| Case | Clip playing | Female Human: angle (horizontal part) | Small: angle (horizontal part) | Muzzle beside the body (Human / Small) |
|---|---|---|---|---|
| Off hand alone, before (inherited clip forced back by the harness) | PiercingOneHanded | 51° to 55° (48° to 50°) | 38° to 44° (34° to 37°) | 0.81 to 0.83 m / 0.46 m to the left |
| Off hand alone, after (product) | Fencing | 17° to 21° (12° to 15°) | 19° to 24° (10° to 13°) | 0.27 to 0.28 m / 0.15 to 0.17 m |
| Control: main hand alone | PiercingOneHanded | 14° to 23° (11° to 20°) | 19° to 24° (13° to 16°) | 0.29 to 0.34 m to the right / 0.18 to 0.21 m |
| Control: two pistols, main shot | Fencing | 23° (3°) | 28° (0°) | |
| Control: two pistols, off shot | Fencing | 25° (18°) | 27° (16°) | |

- The lone off-hand shot now sits in the same range as the main-hand shot the owner already plays with. It is not
  exact: the remaining angle is mostly pitch (the barrel points 6° to 10° below level at the launch frame while the
  line to the target's body rises 5° to 10°), as it is for every held pistol.
- The stance before the attacks is the reviewed one (off-hand barrel forward 0.86 Human, 0.89 Small). The last frame
  of each clip shows the pistol back in it.
- The grip stays in the palm throughout (0.021 m / 0.016 m).
- The flash and the shot use the same line by construction; the projectile's own bolt model is hidden.

**Probe validity (second review).** The firing-pose cases now fail the session unless each attack command finished
with Success inside its time limit, each attack launched a projectile, the expected hand fired the expected number of
shots, every shot has its muzzle and grip markers, valid angle measurements and launch-frame stills, the expected
clip was playing (PiercingOneHanded for the before case and the main-hand control, Fencing otherwise), the launch
reader did not fault, and the clip recorded frames. A case that throws or never reaches its verdict also fails. This
is validity only; no pose tolerance was added. On c11 (`pistolero-firing-pose` 20261209T164517Z) all eight cases met
it, with the same picture as c10: off hand alone 49° to 59° before and 17° to 21° after on the Human rig, 48° to 55°
and 20° to 23° on the Small rig; main-hand control 16° to 17° and 16° to 24°; two pistols 23° to 25° and 27° to 29°.
The product's animation code is the same in c10 and c11, so the committed c10 stills stand.

Stills (`docs/evidence/pistolero-repairs/fire-<rig>-<case>-<shot>-<view>.jpg`, two frames after the launch frame so the
flash is visible): off hand alone before and after from above and from the left side (after also from the right), and
the main-hand and two-pistol controls from above. The normal-speed off-hand-only clips (168 frames each: stance, two
shots, return to stance) are in the lab at `runtime-evidence/loader-compat/20261209T152233Z-owner-0.33.0-pistolero-firing-
pose/01-pistolero-firing-pose/harness/pose/clip-fire-female-human-off-only.webm` and `clip-fire-small-rig-off-only.webm`.

The holster disposition is unchanged: stowed pistols are hidden in the world, and no belt model was added.

### 3. Display names in the new log lines

The Up Close and Deadly line and the grit award line are now published as authored wording plus display names
(`PlayerCombatLogLine`). The wording rules (internal words such as "trace", identities, structured diagnostics) apply to
the authored wording only; character, creature and item names are published as the game shows them. The line always
fits the log's 160 characters: the firearm's name is dropped first, then the longest names are shortened with "...".

Domain case `pistolero-repairs.combat-log-display-names` publishes through the real publication service into a
recording sink with "Trace" as both actor and target, and covers the long-name fallback for both lines.
**Native observation** (c9, `pistolero-up-close-lethal`): the first lethal case names both units Trace. Three lines
were published and none was refused; the combat log shows "Trace regains 1 grit: killing blow on Trace (grit 0 to 1 of
3)." (still `up-close-weaponKills-named-trace.jpg`). All eleven lethal cases repeat their earlier results.

Older log lines of the mod still pass names through the whole-message check; they were not changed here.

### 4. The launcher's Steam Cloud check (second review; a harness change, separate from the gameplay)

The loader-compat preflight proved "Steam Cloud is off for Kingmaker" by finding "Sync Disabled" among the app's last
six cloud-log entries. A Steam restart writes eight unrelated entries for the app, which pushed a valid entry out of
that window (the refusal recorded above); and an older entry inside the window could have satisfied the check after a
later contrary one. The check now needs three things to agree and refuses when any is missing, ambiguous or
contradictory (`LoaderCompat.Common.ps1`, `Resolve-LcSteamCloudState`):

1. exactly one Steam account is identified: the logged-in account, or the only (or most recent) account this Steam
   installation knows when Steam is offline;
2. that account's stored setting for the app reads `cloudenabled "0"` (`userdata/<account>/7/remote/sharedconfig.vdf`);
3. the most recent launch or exit sync entry for the app in Steam's cloud log (current log, then the previous one) says
   "Sync Disabled", and no later entry for the app reports an upload, a download or a conflict.

The evidence read is written to each session as `steam-cloud-preflight.json` and summarised in `session-summary.json`.
Fourteen offline checks were added to `Test-LoaderCompatSafety.ps1` (161 checks, all pass), including the restart
case, a later enabled entry, a later conflict, an enabled or unrecorded setting, an unknown or ambiguous account and
an empty log. On this machine the c11 sessions recorded: one account (offline, from `loginusers.vdf`), stored setting
"0" written 2026-11-18, and the latest exit entry "AC Exit,Sync Disabled". Not examined: what Steam writes for this
app with Cloud enabled and signed in; the check treats any launch or exit entry without "Sync Disabled" as a refusal.

### Report corrections

The zero-graze description no longer contradicts itself, and the critical-hit row shows the grit changes in the order
the callbacks ran.

## Candidates and sessions

Development candidates (`Build-Local -DevelopmentPurpose pistolero-<label>`, product version 0.0.205 development; the
UMM 0.33.0 profile `owner-0.33.0`; disposable game copy):

| Candidate | Commit | Package SHA-256 | Used for |
|---|---|---|---|
| legacy | `9e1f93a0f` (released v0.0.205 product source with the Sprint 1 harness only; a local build commit) | `cacd629b…` | `pistolero-legacy-setup` 20261209T023731Z |
| c7 | `cda4d9fac` | `5342f6bcc6a1ab31a3cf0c8089ddfda5ed628650f607448efd805e41e7ed030b` | all sessions 20261209T063119Z to 20261209T065942Z |
| c8 | `3f7a127d6` (c7 plus the zero-graze delivery; the current product) | `0d7ae005514ec830d2a86a38589245b4e9ad567d010bcb0af1b69e33eb60d1bc` | `pistolero-up-close-damage` 20261209T071012Z, `pistolero-up-close-lethal` 20261209T071542Z |

Sessions on c7 (all PASS except as noted):
- `pistolero-legacy-check` 20261209T063119Z: four legacy saves, a second load of each, and a respec of each.
- `pistolero-firing` 20261209T064200Z: firing rule and new-character screen.
- `pistolero-firing-provider` 20261209T064551Z: with Call of the Wild and Proper Flanking 2.
- `pistolero-up-close-lethal` 20261209T064851Z.
- `pistolero-up-close-damage` 20261209T065115Z: FAIL on one case, the zero graze dealing 1. Fixed in c8.
- `pistolero-pose-survey` 20261209T065702Z.
- `pistolero-reload-matrix` 20261209T065942Z.

Earlier candidates (c2 to c6) reproduced the defects recorded above (deed packet 0 applied, zero graze 1 applied,
the off-hand pose survey before the fix) and their sessions are retained in the lab. One c4 legacy launch stalled in
Unity start-up before the mod loaded; it was a launch timeout, and the same launch passed on c2, c3, c5 and c7.

Focused gates (Invoke-KmgGate, production compilation and filtered domain tests) pass at each commit for the
filters `pistolero-repairs`, `dual-pistols`, `firearm`, `grit`, `up-close`, `reload`, `quick-clear`, `native-rig`,
`eastern` and `playtest`. `tools/validate_icon_catalog.py` passes. `validate_repository.py` dispatches by the Info.json
version to the v0.0.205 release seal, which by design accepts only the release commit; it is not a development gate.

## Presentation evidence

Committed stills (`docs/evidence/pistolero-repairs/`), all from c7 unless noted:
- `pose-<rig>-<off-only|dual>-<before|after>-<front|left-side>.jpg`: the same live off-hand model at its released
  identity frame (before) and with the applied offset (after). Taken by a dedicated camera beside the character:
  front, and the left (off-hand) side. Rigs: female Human custom character and Small (Linzi, halfling).
- `pose-<rig>-main-only-control-right-side.jpg`: the main-hand control.
- `clip-<rig>-drawn-left-side.jpg` and `clip-<rig>-stowed-left-side.jpg`: the clip's drawn and stowed stages (stowed:
  no pistol model in the world).
- `inventory-female-human-<off-only|main-only|dual>-<before|after>.jpg`: the native inventory doll. Before is c2,
  without the offset; after is c7.
- `new-character-abilities-<hide|show>-unavailable.jpg`: the first-level Abilities page, filter off and on.
- `quick-clear-banner-<standard|move>.jpg`: the native banner and combat-log line.
- `up-close-<weaponKills|grazeKills-1|dualOffHandKill>.jpg`: the combat log after each case (c8).

The witnesses are unclothed doll units, so only the hands, grip and barrel are being judged.

World clips (kept in the lab, not committed): `runtime-evidence/loader-compat/20261209T065702Z-owner-0.33.0-pistolero-
pose-survey/01-pistolero-pose-survey/harness/pose/clip-<female-human|small-rig>/` hold JPEG frames at 30 frames per game
second from the dedicated camera. Each clip shows both pistols drawn into empty hands, a dual full attack (aim and
fire), an explicit Reload Firearm of the main pistol (Gun Twirling with Quick Draw puts the off-hand pistol away and
draws it again), and a switch to an empty weapon set (stow). They are encoded to WebM in the lab with the bundled
ffmpeg.

## Not observed / deferred

- The owner's live installation and saves were not touched. The legacy saves are fixtures made on the released
  product source in the disposable copy.
- Off hand alone at the attack roll: corrected and measured in "Review follow-up", item 2. The remaining angle between
  barrel and shot line (17° to 24°) matches the main-hand control and is the owner's visual call.
- Stowed pistols remain hidden in the world (the existing Hidden holster policy). No belt model was added.
- The Small-character muzzle flash, which the owner accepted, is unchanged and not part of this grip correction.
- Two revolvers, Beneficial Bandolier and Shadowshooting are outside this mission.
- Raw evidence, saves and the owner's original log stay in the lab.
