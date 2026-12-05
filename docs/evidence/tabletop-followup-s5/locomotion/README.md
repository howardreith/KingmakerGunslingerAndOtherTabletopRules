# Tabletop follow-up Sprint 5, PR1 (VIS-07): Salamander, Viper and Constrictor locomotion

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis07-locomotion`.

## What changed

### Salamander (product)

The coil now follows the path its waist lays in the world (`SalamanderTailTrail`, driven
from `SalamanderHumanVisualAttachment.LateUpdate`).

- **Path:** the eleven tail bones sit at their authored arc lengths along the laid path,
  with a serpentine offset. Laid vertices are held in preallocated arrays: a measured
  5 000 fills allocate nothing.
- **Turns:** turning in place does not swing the coil.
- **Ground:** each bone's height is its rest height plus the floor change under it. A
  bone keeps its neighbour's floor when its own is another storey (a step over 0.6 m per
  segment, scaled), so a point clearing a bridge or ledge edge does not drop to the
  ground below. The floor ray ignores the unit's own colliders and uses no allocations.
  It is re-asked only after a point moves 4 cm in plan or 25 cm in height, and every new
  lay forgets the cached floors.
- **Bone rotation:** each bone turns about the vertical, then pitches in the vertical
  plane. The cross-section never rolls.
- **Reversals and sharp corners:** see the next section.
- **Size:** all lengths scale with the view (for example under Enlarge Person), and a
  scale change re-lays the coil.
- **Paused relocation:** any real move seen on the first frame after a pause re-lays the
  coil (nothing walks while paused), however short.
- **Slap:** the native tail slap blends in from the current trail pose over 0.4 s, and
  blends back out from the last slap frame shown into the re-laid coil.
  `SalamanderTailAction.Stop` resamples the clip's rest frame before `LateUpdate`, so the
  blend-out keeps its own copy of the last shown pose. A slap is counted as seen through
  only if that one slap blended in, reached its contact time, ended and finished blending
  out, with no other slap between.
- **Review toggle:** the released VIS-029 wave remains only as a review toggle
  (`LegacyGaitForReview`), for the matched comparison.

#### Reversals and sharp corners

A reversal (the waist heading back over its own trail) would lay the return path on top
of the outbound one. A hairpin of no width puts the points that straddle the turnaround
almost on top of each other.

- **Fold:** at a reversal the old leg near the apex moves sideways, away from the side the
  new leg leaves on, into a rounded U (apex 0.15 m, old leg 0.30 m, tapering to nothing
  over 1.5 m). It ramps in over the first 0.2 m of return travel and is then kept in the
  laid vertices. Distances along the old leg are measured on its undisplaced vertices,
  so the same travel always gives the same shape: a waist that stops mid-fold leaves the
  coil still.
- **Waves:** the serpentine wave would otherwise cross the two legs at some points of the
  wave. Each laid vertex therefore keeps a wave weight: the new leg fades its wave in from
  the turn, and the old leg's wave tapers out towards the apex over the same ramp. The U
  is two plain legs.
- **Corners:** a corner sharper than 90° is the same event, with the sideways opening
  scaled by how far past 90° it turns. A corner the update cadence splits across vertices
  is found by comparing the headings either side of a 0.1 m gap.
- **Unchanged:** gradual curves are not events, and straight and gently curved walking
  are laid exactly as before. The replay of a straight 12 m walk and a 1.5 m radius
  quarter turn is identical to the previous code at every cadence.

Why this replaced the earlier fold: the owner asked for the 9 m out-and-back at three
cadences. The earlier per-update correction pinched a segment to 0.28, 0.07 and 0.005 of
its length at 10, 5 and 2.5 cm per update. A travel-based fold fixed that one retrace.
But the native reversal then measured 0.25 compression and a 0.435 m one-frame point move,
and the C# trail replayed on the native waist path reproduced it. A sweep followed: the
turnaround at eight points of a serpentine wavelength, back-to-back 4 m reversals, and
corners from 90° to 165° to either side. It showed the earlier fold pinching segments to
0.01–0.07 and swinging the rendered tip up to 0.58 m in one update. Corners from 90° to
135° did the same (0.05–0.09, tip about 0.5 m) in both earlier trail versions replayed,
those of rounds 10 and 11.

**The C# fixture at 10, 5 and 2.5 cm of travel per update** (`SalamanderTailTrailTests`,
printed by the focused gate; worst segment = shortest plan chord over its authored plan
length; jump = largest one-update plan move of any tail point; rendered tip = the tip as
the bones draw it, point 9 plus the authored last segment):

| Case | 10 cm | 5 cm | 2.5 cm | Bound |
|---|---|---|---|---|
| Straight 9 m out-and-back: worst segment | 0.490 | 0.458 | 0.433 | ≥ 0.35 |
| Straight 9 m out-and-back: largest point jump | 0.240 m (0.24 per 10 cm) | 0.148 m (0.30 per 10 cm) | 0.080 m (0.32 per 10 cm) | — |
| Straight 9 m out-and-back: rendered tip jump | 0.227 m | 0.138 m | 0.078 m | — |
| Phase sweep (16 cases each): worst segment | 0.431 | 0.380 | 0.372 | ≥ 0.35, spread ≤ 0.1 |
| Phase sweep: largest jump per 10 cm of waist travel | 0.354 | 0.476 | 0.477 | ≤ 0.5 |
| Phase sweep: rendered tip jump | 0.237 m | 0.156 m | 0.099 m | ≤ 0.3 m |
| Corner sweep (36 cases each): worst segment | 0.450 | 0.412 | 0.354 | ≥ 0.35 |
| Corner sweep: largest jump per 10 cm | 0.330 | 0.444 | 0.445 | ≤ 0.5 |
| Corner sweep: rendered tip jump | 0.245 m | 0.208 m | 0.161 m | ≤ 0.3 m |

A plain straight walk reads 0.15 m per 10 cm at every cadence (points move with the
waist). In a reversal, points move up to about three times faster than the waist for a
few frames while the coil swings round the U. Thirty stationary updates mid-fold move no
point (a test).

### Viper and Constrictor

No product change (see the dispositions below).

### Harness

Guarded phase `tabletop-s5-locomotion`, run in the outdoor Default fixture with a grouped
quiet anchor and no pause on engagement.

- **Cast:** each creature is cast through its published spell (caster level 20). The
  subject is the one unit of the fixture caster's own cast, identified by its native
  summoner record (`UnitPartSummonedMonster.Summoner`), never by blueprint alone. An
  unfinished cast is stopped (command interrupted, execution process detached) before
  the census, so it cannot deliver later. The native appearance must be seen running
  and then end on its own.
- **Windows:** idle; a 4 m move; a 100° turn; the return; in the trail state, a straight
  reversal (out to the target and, the moment it arrives, straight back home, in one
  window at normal speed); an attack (`UnitAttack` on a 100 000 HP private hostile); and
  death (`GameHelper.KillUnit`). Each window has a fixed camera, and the admitted context
  is checked before every command.
- **Samples, every Unity frame:**
  - the tail as the driver's last `LateUpdate` posed it, with the floor under each bone;
  - the pelvis;
  - the coil vertices skinned by the driver's own tail bones;
  - the smallest clearance over all of them, each against the floor directly under it.
- **Checks:**
  - arrival within 0.75 m;
  - full samples in every frame;
  - a fresh applied pose and a floor under every tail point and every tracked vertex in
    every frame;
  - one slap seen through in order (a new playback handle closes the previous slap), with
    the driver never stopping;
  - real travel (each move and return at least 3 m), an appearance seen running and gone
    within 0.25 s of the buff's own end time (timing consistent with expiry; an early
    removal inside that window is not distinguished), a material dissolve value settled on a
    drawn body, and a drawn
    body (renderer enabled and active) in every sample;
  - the reversal returns within 0.75 m of its outbound path, folds the laid trail after
    the commanded turnaround, and
    keeps every applied segment ≥ 0.3 of its authored plan length, with no tail point
    moving more than 0.3 m in one frame; the trail state's move, turn and return windows
    meet the same two bounds;
  - restoration read back.
- **Admission and world:** before every command, placement and cast, the native Default
  context, no narrative overlay, no desktop modal and no selected ability. Cleanup,
  including each cast's own, touches nothing if the loaded world changed (another area,
  or the same map reloaded). The subjects are not registered in the shared fixture's
  teardown list, so only this phase's settlement can retire them.
- **Summon attribution:** after every creature and at the end, every unit (in play or not,
  and the creation queue, read without advancing it) is settled by its summoner record.
  Retirement goes only through this settlement:
  - its own summons, and any summon of the fixture's caster that was never registered
    (a cast that produced a unit and then failed), are retired;
  - another summoner's same-blueprint summon is preserved;
  - a summon with no summoner record is recorded as ambiguous, fails restoration, and is
    never deleted.
- **Attribution control (`s5-summon-attribution-control`):** the phase runs the
  mixed-owner case through that same settlement:
  - the hostile casts a Viper (foreign, preserved);
  - the fixture's caster casts one the phase does not register (attributable, retired);
  - a same-blueprint unit is spawned with no summoner (ambiguous, recorded and kept).

  The control then retires its own units explicitly.
- **Hostile:** buffs and ability damage the bites add are removed after every creature and
  read back at once (alive, no damage, intake buffs, intake ability damage and drain); at
  the end it is also read back at home with its intake hit points.

## Native run (the source of every number below)

| Item | Identity |
|---|---|
| Source / producer commit | `4f6f1d134954fa0f2afef5c6ee642413094a3bc1` |
| Session | `20261205T100918Z-umm-0.31.1-s5-locomotion-1`, verdict **PASS**, 196.1 s |
| Package / DLL | `ac4a4840…39ca687e44` / `48609be5…7cfb987922` (development 0.0.201, MVID `c7055eac-…`) |
| Harness | `4f6dbf3e…13fc3c` |
| Restoration | read back in the world the phase started in: after every creature, the hostile alive with no damage, exactly its intake buffs (none added, none missing) and its intake ability damage and drain; at the end, also at home with its intake hit points; caster home; zero owned summons left. The summon ledger retired the three subjects and held (nothing attributable survives, nothing ambiguous; the control's units were its own and are gone, its casts cleaned up without error). The Viper's bite left `KMG_Summoning_Natural_Viper_Venom` and Constitution damage on the hostile; both were removed and read back before the Constrictor. Transaction, registry, owner saves and owner install verified unchanged; isolated copy removed. |
| Raw samples | `tabletop-s5-locomotion.json` (lab only; SHA-256 in `evidence-manifest.json`) |
| Clips | 24 WebM at 15 fps = normal speed (30 fps capture, every second frame); hashes in `lab-clips.json`. **The straight-reversal clip is committed here:** `s5-salamander-after-reversal.webm` (4.9 s, normal speed). |

Build 299 s, copy 38 s, whole child 9 min 3 s. Every move and return arrived within
0.19 m. Every frame of every window carried a complete sample from a drawn body. Every
cast's appearance was seen and gone 0.013 s after the buff's own end time, and every
dissolve settled on a drawn body.

### Earlier rounds, all corrected before this one

| Round | Source | What happened |
|---|---|---|
| 1 | `299e43cd7` | Did not run: the game paused on engagement and the summon cast never ran. |
| 2 | `33bee6b9d` | Ran. The independent review then found: segment pinch on retrace; scale distortion; paused-relocation loss; per-frame allocation; wrong coil vertices; weak checks; samples taken before the driver's pose. |
| 4 | `3039f56f0` | Clearance on the corrected vertices appeared to float 9–12 cm. |
| 5 | `715f973c6` | Same reading with the no-roll rotation. Offline analysis showed it was the metric: the lowest-in-world-height vertex sits downhill on a slope. The true per-vertex minimum stayed 2.3–4.6 cm. |
| 6 | `26747fa3c` | Per-vertex clearance confirmed that, but the applied-pose observer exposed a 3.97 m tip snap at the end of the slap. |
| 7 | `024e962b4` | The first blend-out started from the already-reset pose, so the snap remained. |
| 8 | `c2c36bbe9` | PASS with no slap-end snap. The second independent review then found: the hard minimum-chord push snapped points about 0.65 m on a straight retrace; the floor cache ignored height; laid vertices allocated; an interrupted slap counted as completed; strays, admission and sample freshness needed tightening; the tractor lag was measured from the segment start. |
| 9 | `43db9b3bc` | PASS with those. The owner's correction then required the cadence-independent fold, the native reversal, and summon attribution. |
| 10 | `0e4c0ccb6` | PASS with the travel-based fold, the ledger and the control. Its native reversal compressed a segment to 0.25 and moved a point 0.435 m in one frame, which led to the replay and the sweeps above. |
| 11 | `c4c1c4bff` | PASS with the wave-free U and the third independent review's fixes: the subject claimed by summoner; the hostile's venom and ability damage restored; one slap seen through; the reversal checked for retrace, fold and bounds; storeys; paused relocation; allocation measured. Its return window (a sharp corner below the reversal threshold, from the turn's end back home) pinched to 0.29 with a 0.46 m tip swing, and the round 10 and 11 trail code replayed on its waist path gave the same 0.29, which led to the corner events. |
| 12 | `644c987c7` | PASS with the corner events. The fourth independent review then required: full admission (desktop modal, foreign selection); world identity before any cleanup; retirement only through the ledger; a census of every unit without advancing the creation queue; isolated cast cleanup; the turnaround fold counted after the turn; real travel and a drawn body; the rest coil not treated as a reversal leg; counts cleared on re-lay; paused placement including storeys without re-laying one frame of walking; per-handle slaps; a corrected account of its second attack dip. |
| 13 | `d86793bcb` | PASS with those. A confirmation review then required: each cast's own cleanup inside the world guard; the subjects kept out of the shared fixture teardown; the control to require clean cast cleanup; admission before every placement; an appearance checked against the buff's own end time and a dissolve settled on a drawn body; the hostile read back after every creature; the tractor analyzer's first-sample edge; round 12's dip substantiated from committed samples. |
| 14 | `633e67f2e` | PASS with those. A last confirmation pass then found that round's Babau binding check could pass with no albedo slot (a regression, fixed), and asked for narrower claims (the per-creature hostile readback, the appearance timing, the material dissolve value, the long strike's cause), the control's brain restore inside the world guard, and the analyzer's travel ratio. |
| 15 | `4f6f1d134` | This run. |

## Results

### Salamander: trail ("after") against the released wave ("before"), same live view

**Straight reversal (the owner's retrace, native, normal speed).** The waist returned
within 0.027 m of its outbound path. Folds formed: 2, one as the window starts (just after
the return home) and one after the commanded turnaround, which is the one the check
requires.

| Metric (applied tail, every frame) | Round 10 (earlier fold) | Round 12 | Round 13 | Round 14 | **Round 15** | Bound |
|---|---|---|---|---|---|---|
| Worst segment (plan chord / authored plan length) | 0.25 | 0.395 | 0.400 | 0.404 | **0.397** | ≥ 0.3 |
| Largest one-frame plan move of any tail point | 0.435 m | 0.217 m | 0.217 m | 0.209 m | **0.219 m** | ≤ 0.3 m |
| Largest move per 10 cm of waist travel | 0.92 | 0.459 | 0.458 | 0.442 | **0.461** | — |

The trail state's other travel windows, measured the same way: move 0.680 / 0.130 m,
turn 0.583 / 0.108 m, return 0.543 / 0.152 m (worst segment / largest move).

**Tractor metric** (`analyze_tractor.py`): does each tail bone past the waist ramp (index
4 and up) pass where the bone ahead of it already went?

- **Path deviation:** planar distance to that bone's dense earlier trajectory, matched
  monotonically.
- **Lag:** how far back along the leader's path the match lies, in bone spacings. It is
  matched against the leader's history only (not where the leader is now), and measures
  along-path delay, not spatial agreement; path deviation is the spatial measure.
- **Travel ratio:** follower travel over leader travel.

| Window | path deviation median / p90 | lag median (p10–p90) | travel ratio min |
|---|---|---|---|
| move, before | 0.466 / 0.715 m | 0.18 (0.02–0.99) | 0.98 |
| move, after | **0.003 / 0.024 m** | **1.00 (0.94–1.08)** | **0.995** |
| turn, before | 0.362 / 0.668 m | 0.35 (0.03–1.39) | 0.78 |
| turn, after | **0.008 / 0.028 m** | **1.05 (0.99–1.15)** | **0.992** |
| return, before | 0.435 / 0.709 m | 0.21 (0.02–1.15) | 0.83 |
| return, after | **0.005 / 0.036 m** | **1.07 (1.00–1.16)** | **0.993** |
| reversal, after | **0.003 / 0.020 m** | **1.06 (0.99–1.30)** | **0.997** |

For the trail the lag centres on one bone spacing, as follow-the-leader should. For the
released wave its 10th percentile is near 0 while its path deviation is 0.36–0.47 m: the
coil swings as one piece instead of following.

**Ground contact:** the smallest clearance over the coil vertices, each against the floor
under it, every frame (`window-metrics.json`). The claim is scoped to these measured
windows in this fixture.

| Window | before: min / median | frames below ground (< −1 cm) | after: min / median | frames below ground (< −1 cm) |
|---|---|---|---|---|
| idle | −0.158 / −0.154 m | 40 / 40 | **+0.025 / +0.025 m** | **0 / 40** |
| move | −0.158 / −0.065 m | 85 / 85 | **+0.025 / +0.035 m** | **0 / 85** |
| turn | −0.041 / +0.049 m | 2 / 61 | **+0.033 / +0.035 m** | **0 / 61** |
| return | +0.029 / +0.036 m | 0 / 96 | **+0.032 / +0.043 m** | **0 / 96** |
| reversal | — | — | **+0.028 / +0.038 m** | **0 / 147** |
| attack | −0.099 / −0.091 m | 192 / 208 | −0.066 / +0.049 m | **8 / 184** (the whip; see below) |
| death | — | — | **+0.039 / +0.040 m** | **0 / 90** |

- **The authored whip:** the slap clip's strike drives the coil below ground for eight
  frames (samples 150–157 here, down to −6.6 cm), in every round. The trail does not pose
  the tail during the clip. In this run the trail state's attack played the short native
  action; the released-wave state ("before") played the long one.
- **The long strike (rounds 12 and 14):** the unit's attack action comes in two lengths.
  In rounds 9, 11 and 13 its recorded action time reached 0.57 s; in rounds 12 and 14 it
  reached 1.33 s. With the long one the lowest coil vertex dips again for 21 frames
  (samples 172–192, down to −9.3 cm, the same two vertices both times). It starts while
  the action runs (sample 172, action time 0.93 s) and recovers over the seven samples
  after it ends (186–192). Every tail bone stays at least 9.7 cm above the floor
  throughout; the sinking vertices are skinned partly to body bones and partly to tail
  bones, so the strike's body motion and the tail bones' rotation may both contribute; the
  samples do not separate the two. The round 12 samples are committed as
  `round12-attack-timeline.json` (raw SHA-256 recorded there). Owner-visible residual.

The released wave holds the coil in the body's frame, so on this sloped ground it sinks up
to 16 cm into the terrain. The trail follows the terrain under each bone.

**Single-frame tail jumps** (largest per window):

- **Before:** 2.4–2.7 m at sample 2 of the turn and return, as motion starts and the wave
  re-poses. In rounds 2, 6, 8 and 12–14 the released wave also snapped 3.98 m when its slap
  ended and the clip reset; in this run its attack's largest jump was 1.58 m, as motion
  started.
- **After:** at most 0.22 m outside the attack (the reversal). In the attack the largest
  is 0.68 m during the authored whip (sample 154). There is no slap-end snap.

**Sliding along the path:** on the move, bones past the waist run at about 1.4 times the
waist's straight-line speed. The waist travels straight while the tail keeps its arc
lengths on a serpentine about 1.45 times longer per metre. The path deviation and lag show
the bones stay on that path. `window-metrics.json` also lists cross-slip (distance to the
previous frame's tail, end segments extended); with eleven bones on a serpentine, chords
cut the curve, so read the tractor table instead.

**Attack clips:** the trail state plays the native two-handed spear attack and sees one
slap through in order (blended in, past contact, ended, blended out; interrupted 0).
**Death:** `Human_FreeHands_death_falling` plays and the coil stays on the ground.

**Mechanics** are identical before and after: speed 20 ft, corpulence 0.5, size Medium,
weapon `KMG_Summoning_Special_Salamander_Spear`, reach 2 ft. These are endpoint snapshots:
one taken before either state is filmed, one after the death window. Floor rays: 3 430
over 1 347 driven frames; storey holds 0.

### Viper and Constrictor (current product)

- **Rigid coil:** coil rigidity in the unit frame is ≤ 0.0002 m in every window. The coil
  is carried as one rigid piece because its vertices are weighted 100% to `Hips_Joints`.
- **Native clips play:** `BiteAttack01_Long_8m` for the attack and `DyingStart` for death.
- **Ground contact:** neither follows the terrain.
  - Viper: down to −2.9 cm, below ground in most frames.
  - Constrictor: down to −4.0 cm, below ground in every attack and death frame.
- **Mechanics:** speed 20 ft, corpulence 0.6, size Medium, `KMG_Summoning_Natural_Bite1d4`,
  reach 2 ft. Unchanged; no product code touches them.

## Dispositions

| Creature | Recommendation |
|---|---|
| Salamander | **improved**. The coil follows its own path (3–8 mm median deviation, lag about one spacing, travel ratio about 1, against 0.36–0.47 m for the released wave). It rests 2.5–4.9 cm above the ground in every measured window except the attack, where the authored whip goes below for eight frames, and the long variant of the native strike (two of five runs) pulls two body-weighted coil vertices down for 21 more while every tail bone stays above ground (owner-visible residual). It turns without swinging and scales with size. Reversals and sharp corners fold without pinching or snapping at any cadence (native reversal 0.397 / 0.219 m). It blends into and out of the slap without the released wave's 4 m snap. Mechanics are unchanged (endpoint snapshots). Aesthetic approval is the owner's. |
| Viper | **owner decision required**. Trailing motion and terrain contact need new trailing bones and a reweighted coil (a re-rig onto Salamander-style owned bones). The smallest decision: approve that re-rig, or retain the rigid carried coil, which sits up to 3 cm into the ground. |
| Constrictor | **owner decision required**. The same constraint and decision as the Viper. Its rigid coil sits up to 4 cm into the ground in the attack and death. |

## Stills and clip

- `s5-salamander-{before,after}-{idle,move,turn,return,attack}-*.jpg`: matched frame
  numbers in matched windows, same camera.
- `s5-salamander-after-reversal-0031.jpg` (the turnaround) and `-0055.jpg` (the return).
- `s5-salamander-after-reversal.webm`: the whole reversal window at normal speed.
- `round12-attack-timeline.json`: round 12's attack samples 140–199 (action time, lowest
  clearance, largest tail move).
- `s5-salamander-after-death-0040.jpg`
- `s5-viper-current-move-0021.jpg`
- `s5-constrictor-snake-current-attack-0029.jpg`

## Checks

- Focused gate on the producer commit `4f6f1d134` itself: 57/57
  (`salamander-tail;sprint17-salamander;sprint32-native-admission;sprint7-visual.vis02;tabletop-s5`).
  Summary lines and SHA-256 for every committed file are in `evidence-manifest.json`. The
  gate includes:
  - the straight retrace at three cadences, and the phase and corner sweeps with their
    bounds;
  - a fold stopped while still ramping in staying still;
  - leaving the rest coil forming no turn event, and a re-lay clearing its counts;
  - measured zero allocation in `Fill`;
  - paused relocation and storey policies;
  - 1.5× scale exactness, the no-roll heading turn, the trim bound;
  - the slap blend-in, blend-out and single-cycle structure;
  - the shared summon-ownership policy.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

Images and the clip are presentation evidence. The metrics are offline computations over
raw native samples. Neither grants aesthetic approval. Motion is commanded with the brain
inactive, in one outdoor fixture. The shared capture helper (`R6Clip`) renders from the
runner's `Update`, before `LateUpdate`, so a clip frame can show the previous frame's tail
pose. In each sample the tail comes from the applied pose of the previous `LateUpdate`.
The root, pelvis and coil vertices (and so the ground-contact column) come from the
current `Update`.
