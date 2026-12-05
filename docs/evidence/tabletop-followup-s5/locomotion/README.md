# Tabletop follow-up Sprint 5, PR1 (VIS-07): Salamander, Viper and Constrictor locomotion

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis07-locomotion`.

## What changed

### Salamander (product)

The coil now follows the path its waist lays in the world (`SalamanderTailTrail`, driven
from `SalamanderHumanVisualAttachment.LateUpdate`).

- **Path:** laid path vertices never move. The eleven tail bones sit at their authored
  arc lengths along that path, with a fixed serpentine offset.
- **Turns:** turning in place does not swing the coil.
- **Ground:** each bone's height is its rest height plus the floor change under it. The
  floor ray ignores the unit's own colliders, uses no allocations, and is re-asked only
  after a point moves 4 cm in plan.
- **Bone rotation:** each bone turns about the vertical, then pitches in the vertical
  plane. The cross-section never rolls, and the turn stays well defined even at opposite
  headings.
- **Folds:** every placed segment keeps at least 0.6 of its authored length, so a fold
  (the waist retracing its path) bulges instead of pinching. A sharp right-angle corner
  keeps about 0.71 and is untouched.
- **Size:** all lengths scale with the view (for example under Enlarge Person), and a
  scale change re-lays the coil.
- **Paused relocation:** a view moved while paused is re-laid on resume.
- **Slap:** the native tail slap blends in from the current trail pose over 0.4 s, and
  blends back out from the last slap frame shown into the re-laid coil.
  `SalamanderTailAction.Stop` resamples the clip's rest frame before `LateUpdate`, so the
  blend-out keeps its own copy of the last shown pose.
- **Review toggle:** the released VIS-029 wave remains only as a review toggle
  (`LegacyGaitForReview`), for the matched comparison.

### Viper and Constrictor

No product change (see the dispositions below).

### Harness

Guarded phase `tabletop-s5-locomotion`, run in the outdoor Default fixture with a grouped
quiet anchor and no pause on engagement.

- **Cast:** each creature is cast through its published spell (caster level 20).
- **Windows:** idle; a 4 m move; a 100° turn; the return; an attack (`UnitAttack` on a
  100 000 HP private hostile); and death (`GameHelper.KillUnit`). Each window has a fixed
  camera.
- **Samples, every Unity frame:**
  - the tail as the driver's last `LateUpdate` posed it, with the floor under each bone;
  - the pelvis;
  - the coil vertices skinned by the driver's own tail bones;
  - the smallest clearance over all of them, each against the floor directly under it.
- **Checks:**
  - arrival within 0.75 m;
  - full samples in every frame;
  - a blended-in, completed and blended-out slap in the trail state, with the driver
    never stopping;
  - the admitted context rechecked per window;
  - stray summons censused;
  - restoration read back.

## Native run (the source of every number below)

| Item | Identity |
|---|---|
| Source / producer commit | `c2c36bbe946f5fffb409a7ee1ee239445caec394` |
| Session | `20261205T043419Z-umm-0.31.1-s5-locomotion-1`, verdict **PASS**, 179.3 s |
| Package / DLL | `e662e2df…bce336d5` / `62d68740…437ee76d` (development 0.0.201, MVID `1aef13f2-…`) |
| Harness | `4f6dbf3e…13fc3c` |
| Restoration | read back: hostile live at home with its hit points and no damage, caster home, no owned summon left, no stray. Transaction, registry, owner saves and owner install verified unchanged; isolated copy removed. |
| Raw samples | `tabletop-s5-locomotion.json`, 26.2 MB, SHA-256 `c891c5af…a7f3f46b` (lab only) |
| Clips | 23 WebM at 15 fps = normal speed (30 fps capture, every second frame); hashes in `lab-clips.json` (lab only) |

Build 296 s, copy 37 s, whole child 8 min 42 s. Every move and return arrived within
0.19 m.

### Earlier rounds, all corrected before this one

| Round | Source | What happened |
|---|---|---|
| 1 | `299e43cd7` | Did not run: the game paused on engagement and the summon cast never ran. |
| 2 | `33bee6b9d` | Ran. The independent review then found: segment pinch on retrace; scale distortion; paused-relocation loss; per-frame allocation; wrong coil vertices; weak checks; samples taken before the driver's pose. |
| 4 | `3039f56f0` | Clearance on the corrected vertices appeared to float 9–12 cm. |
| 5 | `715f973c6` | Same reading with the no-roll rotation. Offline analysis showed it was the metric: the lowest-in-world-height vertex sits downhill on a slope. The true per-vertex minimum stayed 2.3–4.6 cm. |
| 6 | `26747fa3c` | Per-vertex clearance confirmed that, but the applied-pose observer exposed a 3.97 m tip snap at the end of the slap. |
| 7 | `024e962b4` | The first blend-out started from the already-reset pose, so the snap remained. |

## Results

### Salamander: trail ("after") against the released wave ("before"), same live view

**Tractor metric** (`analyze_tractor.py`): does each tail bone past the waist ramp (index
4 and up) pass where the bone ahead of it already went?

- **Path deviation:** planar distance to that bone's dense earlier trajectory, matched
  monotonically.
- **Lag:** how far back along the leader's path the match lies, in bone spacings.
- **Travel ratio:** follower travel over leader travel.

| Window | path deviation median / p90 | lag median (p10–p90) | travel ratio min |
|---|---|---|---|
| move, before | 0.446 / 0.688 m | 0.23 (0.02–1.10) | 0.98 |
| move, after | **0.003 / 0.023 m** | **1.10 (0.97–1.23)** | **0.995** |
| turn, before | 0.288 / 0.604 m | 1.30 (0.04–5.68) | 0.78 |
| turn, after | **0.007 / 0.030 m** | **1.16 (1.05–1.34)** | **0.995** |
| return, before | 0.308 / 0.668 m | 0.59 (0.02–5.59) | 0.83 |
| return, after | **0.003 / 0.028 m** | **1.15 (1.03–1.29)** | **0.992** |

**Ground contact:** the smallest clearance over the coil vertices, each against the floor
under it, every frame (`window-metrics.json`).

| Window | before: min / median | frames below ground | after: min / median | frames below ground |
|---|---|---|---|---|
| idle | −0.158 / −0.154 m | 40 / 40 | **+0.025 / +0.025 m** | **0** |
| move | −0.158 / −0.065 m | 85 / 85 | **+0.026 / +0.035 m** | **0** |
| turn | −0.041 / +0.049 m | 2 / 61 | **+0.033 / +0.035 m** | **0** |
| return | +0.029 / +0.036 m | 0 / 96 | **+0.031 / +0.043 m** | **0** |
| attack | −0.098 / −0.092 m | 177 / 184 | **−0.065 / +0.045 m** | **8 / 183** (the whip) |
| death | — | — | **+0.038 / +0.039 m** | **0** |

The released wave holds the coil in the body's frame, so on this sloped ground it sinks up
to 16 cm into the terrain. The trail follows the terrain under each bone.

**Single-frame tail jumps** (largest per window, sample index):

- **Before:** 2.4–2.7 m at sample 2 of the turn and return, as motion starts and the wave
  re-poses; 3.98 m at sample 163 of the attack, when the slap ends and the clip resets.
- **After:** at most 0.16 m outside the attack. In the attack the largest is 0.74 m
  during the authored whip (samples 151–155), with no slap-end snap.

**Sliding along the path:** on the move, bones past the waist run at about 1.4 times the
waist's straight-line speed. The waist travels straight while the tail keeps its arc
lengths on a serpentine about 1.45 times longer per metre. The path deviation and lag show
the bones stay on that path.

**Attack clips:** both states play the native two-handed spear attacks, and the trail
state blends into the slap, completes it and blends out. **Death:**
`Human_FreeHands_death_falling` plays and the coil stays on the ground.

**Mechanics** are identical before and after: speed 20 ft, corpulence 0.5, size Medium,
weapon `KMG_Summoning_Special_Salamander_Spear`, reach 2 ft. Floor rays: 2 110 over
1 191 driven frames.

`window-metrics.json` also lists chord-based cross-slip; read the tractor table instead.
With eleven bones over 4 m on a serpentine, the chords cut the curve.

### Viper and Constrictor (current product)

- **Rigid coil:** coil rigidity in the unit frame is ≤ 0.0002 m in every window. The coil
  is carried as one rigid piece because its vertices are weighted 100% to `Hips_Joints`.
- **Native clips play:** `BiteAttack01_Long_8m` for the attack and `DyingStart` for death.
- **Ground contact:** neither follows the terrain.
  - Viper: −0.7 to −2.9 cm, below ground in most frames.
  - Constrictor: −0.7 to −4.0 cm, below ground in every attack and death frame.
- **Mechanics:** speed 20 ft, corpulence 0.6, size Medium, `KMG_Summoning_Natural_Bite1d4`,
  reach 2 ft. Unchanged; no product code touches them.

## Dispositions

| Creature | Recommendation |
|---|---|
| Salamander | **improved**. The coil follows its own path (3–7 mm median deviation, tight lag, travel ratio about 1, against 0.29–0.45 m for the released wave) and rests on the ground (2.5–4.8 cm clearance, against up to 16 cm sunk). It turns without swinging, folds without pinching, scales with size, and blends into and out of the slap without the released 4 m snap. Mechanics are unchanged. Aesthetic approval is the owner's. |
| Viper | **owner decision required**. Trailing motion and terrain contact need new trailing bones and a reweighted coil (a re-rig onto Salamander-style owned bones). The smallest decision: approve that re-rig, or retain the rigid carried coil, which sits up to 3 cm into the ground. |
| Constrictor | **owner decision required**. The same constraint and decision as the Viper. Its rigid coil sits up to 4 cm into the ground in the attack and death. |

## Stills (lab frames, unchanged JPEG)

- `s5-salamander-{before,after}-{idle,move,turn,return,attack}-*.jpg`: matched frame
  numbers in matched windows, same camera.
- `s5-salamander-after-death-0040.jpg`
- `s5-viper-current-move-0021.jpg`
- `s5-constrictor-snake-current-attack-0029.jpg`

## Checks

- Focused gate on the source: 51/51
  (`salamander-tail;sprint17-salamander;sprint32-native-admission;sprint7-visual.vis02`),
  including:
  - retrace without pinch;
  - 1.5× scale exactness;
  - `Fill` parity;
  - the no-roll heading turn;
  - the trim bound;
  - the slap blend-in and blend-out structure.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

Images are presentation evidence. The metrics are offline computations over raw native
samples. Neither grants aesthetic approval. Motion is commanded with the brain inactive.
The shared capture helper (`R6Clip`) renders from the runner's `Update`, before
`LateUpdate`, so a clip frame can show the previous frame's tail pose. The numbers come
from the applied pose. The helper predates this PR.
