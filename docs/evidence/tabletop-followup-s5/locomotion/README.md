# Tabletop follow-up Sprint 5, PR1 (VIS-07): Salamander, Viper and Constrictor locomotion

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis07-locomotion`.

## What changed

- **Salamander (product):** the coil now follows the path its waist lays in the world
  (`SalamanderTailTrail`, driven from `SalamanderHumanVisualAttachment.LateUpdate`).
  Laid path vertices never move. The eleven tail bones sit at their authored arc lengths
  along that path, offset by a fixed serpentine. Each bone's height is its rest height plus
  the floor change under it, using a floor ray that ignores the unit's own colliders.
  - Turning in place does not swing the coil.
  - The native tail slap blends in from the current trail pose over 0.4 s, and the coil is
    re-laid from rest when the slap ends.
  - The released VIS-029 wave stays available only as a review toggle
    (`LegacyGaitForReview`), for the matched comparison.
- **Viper and Constrictor:** no product change (see the dispositions below).
- **Harness:** guarded phase `tabletop-s5-locomotion` (outdoor Default fixture, grouped
  quiet anchor, no pause on engagement). It films each creature through its published spell
  (caster level 20) in fixed-camera windows: idle, move, turn (100 degrees), return, attack
  (`UnitAttack` on a 100 000 HP private hostile) and death (`GameHelper.KillUnit`). Every
  Unity frame records the root, yaw, speed, tail bones, the floor under each bone, the pelvis
  and tracked coil vertices.

## Native run (the source of every number below)

| Item | Identity |
|---|---|
| Source / producer commit | `33bee6b9dca7b39c33a9022daba51fe0ebb777a5` |
| Session | `20261205T015350Z-umm-0.31.1-s5-locomotion-1`, verdict **PASS**, 191.4 s |
| Package / DLL | `ee2b39ab…94602` / `b3da1cb0…c0195` (development 0.0.201, MVID `2c46ec0c-…`) |
| Harness / runner | `4f6dbf3e…13fc3c` / `a8c2eaf3…656c4` |
| Loader | UMM 0.31.1, isolated copy `loader-compat-tabletop-s5-locomotion` (removed after verified restoration) |
| Restoration | transaction, registry, owner saves and owner install all verified unchanged (`session-receipt.json`) |
| Raw samples | `tabletop-s5-locomotion.json`, 26.4 MB, SHA-256 `989eb598…249a2a` (lab only) |
| Clips | 23 WebM at 15 fps = normal speed (30 fps capture, every second frame); hashes in `lab-clips.json` (lab only) |

Build 318 s, copy 41 s, whole child 9 min 21 s (`timing.json`).

Round 1 (`299e43cd7`) refused before any capture. The private hostile engaged the caster,
the game paused on engagement, and the summon cast never ran (`result=None`, `spawned=0`).
Commit `33bee6b9d` puts the phase in the grouped outdoor setup that the Sprint 7 phases
already use.

## Results

### Salamander: trail ("after") against the released wave ("before"), same live view

The tractor metric (`analyze_tractor.py`) asks whether each tail bone past the waist ramp
(index 4 and up) passes where the bone ahead of it already went. It is the planar distance
to that bone's dense earlier trajectory, so it is free of chord artifacts. Height spread is
the per-bone range of (bone height − floor height) over the window.

| Window | path deviation median / p90 / max | height spread max |
|---|---|---|
| move, before | 0.386 / 0.677 / 0.721 m | 0.386 m (dips 3 cm below floor) |
| move, after | **0.003 / 0.024 / 0.084 m** | **0.009 m** |
| turn, before | 0.291 / 0.605 / 0.695 m | 0.180 m |
| turn, after | **0.007 / 0.030 / 0.066 m** | **0.005 m** |
| return, before | 0.308 / 0.669 / 0.723 m | 0.168 m |
| return, after | **0.003 / 0.028 / 0.097 m** | **0.008 m** |

- Largest single-frame tail jump outside the attack: 2.4–3.2 m before, 0.12–0.17 m after.
  The before jump is always frame 2 of the window, as motion starts: the wave re-poses.
  The after peaks are steady sliding along the path. On the move, bones past the waist run
  at a median of 1.38–1.40 times the waist's straight-line speed (p90 up to 1.62). The
  waist travels straight while the tail keeps its authored arc lengths on a serpentine
  about 1.45 times longer per metre, so it slides along that path faster. The path-deviation
  column shows the bones stay on it.
- Attack: both states play the native `Human_2H_spear_attack_02` with the authored tail
  whip (0.5–0.75 m per frame for about 8 frames).
  - Before: the whip ends in a 3.98 m snap.
  - After: the slap blends in (`slapsBlended=1`) and the re-lay at its end is continuous,
    with no snap.
- Death: `Human_FreeHands_death_falling` plays, and the coil keeps its floor contact.
- Mechanics are identical before and after: speed 20 ft, corpulence 0.5, size Medium,
  weapon `KMG_Summoning_Special_Salamander_Spear`, reach 2 ft.

`window-metrics.json` (`analyze_locomotion.py`) also lists chord-based cross-slip,
6.5 → 2.5 per metre on the move. Read the tractor table instead: with eleven bones over
4 m on a serpentine, chords cut the curve by centimetres every frame. Its Salamander
"clearance" is not meaningful either: the tracked vertices sit at the pelvis seam, not
along the coil. The tractor height columns measure floor contact directly.

### Viper and Constrictor (current product)

- Coil rigidity in the unit frame is 0.0002 m across every window. The coil is carried as
  one rigid piece because all its vertices are weighted 100% to `Hips_Joints`.
- Native clips play: `BiteAttack01_Long_8m` for the attack and `DyingStart` for death.
- Floor contact: the Viper stays within ±1 cm. The Constrictor sinks 1.0 cm on the return,
  3.5 cm through the attack and 4.0 cm in death.
- Mechanics: speed 20 ft, corpulence 0.6, size Medium, `KMG_Summoning_Natural_Bite1d4`,
  reach 2 ft. Unchanged; no product code touches them.

## Dispositions

| Creature | Recommendation |
|---|---|
| Salamander | **improved**. The coil follows its own path (about 3–7 mm median deviation against 0.3–0.4 m), keeps a steady floor height, turns without swinging, and blends the slap. Mechanics are unchanged. Aesthetic approval is the owner's. |
| Viper | **owner decision required**. Trailing motion needs new trailing bones and a reweighted coil, i.e. a re-rig (Salamander-style owned bones). The smallest decision: approve a re-rig of the serpent coil onto owned trailing bones, or retain the rigid carried coil. |
| Constrictor | **owner decision required**. The same rig constraint as the Viper. The small floor sink in the attack and death (≤ 4 cm) is recorded, not changed. |

## Stills (lab frames, unchanged JPEG)

- `s5-salamander-{before,after}-{move,turn,return}-*.jpg`: matched frame numbers in
  matched windows, same camera.
- `s5-salamander-after-attack-0052.jpg`
- `s5-viper-current-move-0021.jpg`, `s5-constrictor-snake-current-{move,attack}-*.jpg`

## Checks

- Focused gate on the source: 47/47
  (`salamander-tail;sprint17-salamander;sprint32-native-admission;sprint7-visual.vis02`).
- The strict development package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition before handoff.

## Limits

Images are presentation evidence. The metrics are offline computations over raw native
samples. Neither grants aesthetic approval. Motion is commanded with the brain inactive.
