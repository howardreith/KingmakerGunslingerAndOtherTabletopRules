# Tabletop follow-up Sprint 5: final owner packet (Better Movement and Readability)

Scope: register rows VIS-07, VIS-08 and VIS-10, from v0.0.201 (`6b0613e52`). Four draft PRs
are review checkpoints. Merge, publication, live deployment and Sprint 6 broad
qualification remain owner actions; none was performed.

## Owner decisions (2026-12-05)

The owner accepted Sprint 5 at #262 head `7dcdf720e` and authorized integration and the
v0.0.203 release; live installation stays outside that authorization.

- **Salamander:** trail and fold accepted, including the documented whip and long-strike
  clipping.
- **Viper and Constrictor:** existing rigs retained.
- **Chest-wing family:** existing presentation retained.
- **Babau:** gain of 1.6 accepted.
- **Crowd hover:** current behavior retained.

The visual-decision table below records the questions as they were put to the owner.

This revision carries the owner's correction request: the Salamander's cadence-sensitive
fold, summon attribution, the crowd survey's exact selection release, and the packet and PR
wording. Each correction went through independent read-only reviews (two full rounds in
this correction pass, after the two before it, then two confirmation passes) and fresh
guarded native runs. The last confirmation pass's findings were fixed and verified natively
in round 15, the last native round; they were not reviewed again.

## Four reviewed sources

| PR | Row | Outcome | Native producer (round 15) | Branch head | Focused gate on the producer |
|---|---|---|---|---|---|
| [#258](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/258) | VIS-07 | Salamander trailing coil (product), with the reversal and corner fold; Viper and Constrictor evidence | `4f6f1d134` | `645bd679d` | 57/57 |
| [#259](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/259) | VIS-08 | Wing and chain articulation evidence; no product change | `4389d76a1` | `cb98d905c` | 5/5 |
| [#261](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/261) | VIS-10 | Babau readability: palette-preserving albedo gain (product) | `dcd955278` | `5f862e9bc` | 16/16 |
| [#260](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/260) | VIS-10 | Crowd hover and targeting survey; no hover change | `0e3f43c01` | `3f5b40540` | 18/18 |

Each branch head after its producer changes only its evidence folder.

- **Run identity:** every final native run was a strict development package plus the
  complete loader-compat harness, in a fresh isolated game copy under UMM 0.31.1.
- **Restoration:** the transaction, registry, owner saves and owner install were each
  verified unchanged, and the copy was removed afterwards.
- **Evidence manifests:** each PR's `evidence-manifest.json` holds the SHA-256 of every
  committed evidence file, the hash of the lab raw-sample file and the focused-gate
  summary on the producer.

## What the corrections did

### 1. The Salamander's reversal (#258)

**The C# fixture, 9 m out and back, at 10, 5 and 2.5 cm of travel per update**
(`SalamanderTailTrailTests`). Worst segment = the shortest plan chord over its authored
plan length. Largest jump = the largest one-update plan move of any tail point.

| Cadence | Worst segment | Largest point jump | Jump per 10 cm of waist travel | Rendered tip jump |
|---|---|---|---|---|
| 10 cm | 0.490 | 0.240 m | 0.24 | 0.227 m |
| 5 cm | 0.458 | 0.148 m | 0.30 | 0.138 m |
| 2.5 cm | 0.433 | 0.080 m | 0.32 | 0.078 m |

The earlier per-update correction pinched that retrace to 0.28, 0.07 and 0.005. Fixing
that one retrace was not enough: the first travel-based fold still compressed the native
reversal to 0.25 and moved a point 0.435 m in one frame. The C# trail, replayed on the
native waist path, reproduced that. A sweep then showed the earlier fold pinching segments
to 0.01–0.07 and swinging the rendered tip up to 0.58 m in one update at some reversal
points. Sharp corners (90°–135°) did the same in every version replayed.

**The fix:**

- A reversal or sharp corner folds the old leg sideways, away from the side the new leg
  takes (0.15 m apex, 0.30 m leg, 0.2 m ramp).
- The serpentine wave fades out around the turn, so the legs cannot cross.
- The fold depends only on travel: a waist that stops mid-fold leaves the coil still.
- Straight and gently curved walking are unchanged.

**Bounds held at every cadence.** The phase sweep is the turnaround at eight points of a
serpentine wavelength plus back-to-back 4 m reversals. The corner sweep is 90°–165°, both
sides.

| Sweep | Worst segment | Jump per 10 cm | Rendered tip jump |
|---|---|---|---|
| Phase sweep | ≥ 0.372 | ≤ 0.48 | ≤ 0.24 m |
| Corner sweep | ≥ 0.354 | ≤ 0.45 | ≤ 0.25 m |

**Native straight reversal at normal game speed (round 15):**

- **Path:** out to the target and, the moment it arrives, straight back. The return stays
  within 0.027 m of the outbound path, and the fold forms after the commanded turnaround.
- **Worst segment:** 0.397 (round 10: 0.25).
- **Largest one-frame point move:** 0.219 m (round 10: 0.435 m).
- **Other trail-state windows:** move, turn and return hold 0.54–0.68 with moves of at most
  0.15 m.

**The playable clip** is committed in #258:
[`s5-salamander-after-reversal.webm`](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-reversal.webm)
([direct file](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/raw/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-reversal.webm)).
It runs 4.9 s at normal speed (15 fps from a 30 fps capture, every second frame).

### 2. Summon attribution (all four phases)

- **Whose summon:** a summon is the fixture's only if its native summoner record
  (`UnitPartSummonedMonster.Summoner`) is the fixture's caster.
- **Settlement:** after every cell and at the end, every unit is settled. That includes
  units out of play and units still queued for creation, read without advancing the native
  queue.
  - The phase's own summons are retired.
  - Units its caster summoned but never registered are retired too: a cast that produced a
    unit and then failed.
  - Another summoner's same-blueprint units are preserved.
  - A summon with no summoner record is recorded, fails the check and is never deleted.
- **Only through settlement:** retirement goes through this settlement alone. The summons
  are kept out of the shared fixture's teardown list, so nothing else can reach them.
  Cleanup touches nothing if the loaded world changed.
- **The mixed-owner case** runs natively through that same settlement
  (`s5-summon-attribution-control`, PASS in every round since 10):
  - the hostile casts a Viper, which is preserved;
  - the fixture's caster casts one the phase does not register, which is retired as
    attributable;
  - a same-blueprint unit spawned with no summoner is recorded as ambiguous and kept.
- **Restoration:** every phase requires zero surviving owned summons.

### 3. Exact selection release (#260)

The crowd survey records every selection object it installs and releases only those, by
identity. Its refusal control (PASS) selects a different Magic Missile `AbilityData` from
the same caster. That selection survives the phase's release routine, a survey start
refuses, and the control then removes its own selection.

## Combined verification

| Item | Identity or result |
|---|---|
| Composition on master `865000868` (v0.0.202) | commit `3ad1bf465977576f4738ceab140116195d6f6e78`, tree `280d6ac38b09936259cf18a0464b4f2fd499c2ec`, branch `codex/tabletop-followup-s5-integration`. The corrected heads were merged on top of the previous composition `6a0a52521` with no conflict. The shared Sprint 5 files are identical in all four branches and appear once. |
| Production compilation and combined focused gate | Passed: 86 of 86 selected from 3,299 registered, 0 failures. Log SHA-256 `922e3bd2…fb993c5a5` |
| Complete harness (UMM 0.31.1, Harmony12, game `Assembly-CSharp`) | Compiled (warnings only). DLL `25ff5bb0cb1882312e7809f16d6d80a32e08b35343c0f6136396302a50776205`, receipt source `3ad1bf465` |
| **Full domain suite** | **3,299 / 3,299 passed, 0 failures** (72 s). Log SHA-256 `209e6a98…efba8ef5f` |
| Package-body pins (`Test-Cleanup2PackageBodyPins.ps1`) | 129 checks, 0 failures; no native runtime |
| Loader-compat safety (`-SafetyTests`) | PASS 137, FAIL 0; 79 of 79 required scenarios; offline fixtures only |
| Repository validator | Refuses as expected. The version-keyed v0.0.202 release-sealing check allows only version files on top of its release base. The next version-bump PR updates it, as #253/#254 did for v0.0.201. |

## Recommendations per creature and family

| Creature / family | Recommendation | Basis |
|---|---|---|
| Salamander | **improved** | See below the table. |
| Viper | **owner decision required** | The coil is one rigid piece on `Hips_Joints` and sits up to 2.9 cm into the ground. The smallest decision: approve a re-rig onto owned trailing bones (as the Salamander has), or retain the rigid coil. |
| Constrictor | **owner decision required** | The same constraint and decision; up to 4.0 cm into the ground in the attack and death. |
| Vrock and Nalfeshnee (**observed natively**) | **owner decision required** | The wings are rigid on the chest (own-bone span 0) and the rigs carry no wing bones. Their motion against the pelvis is torso sway and lunge. The decision: approve a wing driver or re-rig, or retain rigid wings. |
| Bone Devil and Shadow Demon (**not observed; inferred**) | **owner decision required (inferred)** | They were not run. Their wings use the same owned-geometry construction on the same donor rig, so the same constraint and decision are inferred. A native run would confirm it. |
| Kyton chains | **retained with evidence** | One sampled chain point per palm moves against its palm in the attack. The largest distance from its window mean is 4.12 m (left) and 3.85 m (right); these are spans, not extensions from rest. This is consistent with Sprint 4. In travel the chains swing rigidly with the arms. Idle sway would need a new secondary-motion driver. |
| Pteranodon, Dire Bat, Stirge (eagle rig) | **retained with evidence** | Native wing articulation: folded at idle, about 0.2 m in travel, a 2.3–2.9 m sweep in the attack. The Stirge's attack is a body motion with no wing beat (recorded, not changed). |
| Griffon | **retained with evidence** | The native wing bones articulate in every window (2.5 m in the attack). |
| Fire Beetle (Giant Ant Drone shares its drivers) | **retained with evidence** | The wing drivers move at idle and in travel. |
| Babau | **improved** | See below the table. |
| Nalfeshnee or Glabrezu beside a smaller creature | **defect not reproduced in the specified fixture** | See below the table. |

**Salamander (improved).** Against the released wave:

- **Path:** the coil follows its own path, with 3–8 mm median deviation and lag about one
  bone spacing, against 0.36–0.47 m.
- **Turns:** reversals and sharp corners fold without pinching or snapping at any cadence
  (see section 1).
- **Ground, scoped to the measured windows in this fixture:**
  - idle, move, turn, return, reversal and death: the lowest coil vertex rests 2.5–4.9 cm
    above the ground in every frame;
  - the attack is the exception: the authored whip (the slap clip's strike) drives the coil
    below ground for **eight frames** (down to −6.6 cm), in every round;
  - the native attack action also comes in a long variant (1.33 s instead of 0.57 s; seen
    in rounds 12 and 14). With it, two coil vertices weighted partly to body bones dip again
    for 21 frames (down to −9.3 cm), while every tail bone stays at least 9.7 cm above the
    floor. Whether the body's strike or the tail bones' rotation drives it is not separated.
- **Slap:** it blends into and out of the slap with no slap-end snap (the released wave
  snapped 3.98 m).
- **Also:** it scales with size. Mechanics are unchanged (endpoint snapshots).

**Babau (improved).** In the reproduced dim interior, on the 1,080 pixels visible in all
four gain states (a statement about the measured pixels, not every body pixel):

- near-black pixels fall from 25 to 0 at 1.6;
- the darkest tenth lifts from luma 18 to 26;
- interior spread rises from 7.3 to 9.5;
- the silhouette narrows against the lighter floor (contrast 33.6 → 23.9) but stays
  separated (34 against 57).

The bright control keeps contrast 86. The live texels equal 1.6 × the source PNG exactly,
global lighting is unchanged, and the palette is preserved.

**Crowd hover (defect not reproduced), as cursor resolution and spell legality.** The
camera, fixture and input grid were held. The survey asks the engine's own cursor
resolution (`SelectClickObject`) at fixed points and checks Magic Missile's legality on
what it returns.

- **Beside a demon:** at all 26 points where the hostile's body is visible beside a demon,
  both the plain hover and Magic Missile resolve the hostile, and the spell is legal on it.
  None resolves the demon or anything else.
- **Behind a demon:** at all 22 points where the hostile's body is behind the demon's,
  both modes still resolve the hostile.
- **The demon stays selectable:** 92 of the 155 points where only the demon's body is hit
  resolve to the demon.

The hover is unchanged. No click was dispatched: what a real click does where UI may
consume it is outside this survey.

## Visual decisions for the owner

Aesthetic approval is the owner's. Stills are committed in each PR. The reversal clip is
committed in #258. Other clips stay in the lab, as WebM at 15 fps (normal game speed),
hashed in each PR's `lab-clips.json`.

| Target | Decision | Views |
|---|---|---|
| Salamander trail and reversal (#258) | Is the trailing serpentine, with its U-shaped fold on reversals and corners, the right look? | [Reversal clip](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-reversal.webm) · [Turnaround](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-reversal-0031.jpg) · [After move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-move-0021.jpg) · [Before move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-before-move-0021.jpg) |
| Salamander attack residual (#258) | Accept, or ask for body-vertex reweighting or ground clamping: the authored whip's eight below-ground frames, and the long strike's 21-frame dip of two body-weighted coil vertices? | [After attack](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-attack-0082.jpg) · `round12-attack-timeline.json` |
| Viper / Constrictor re-rig (#258) | Re-rig onto trailing bones, or keep the rigid coil? | [Viper](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-viper-current-move-0021.jpg) · [Constrictor](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/645bd679db71c3418c1ea94137974906699ed7fa/docs/evidence/tabletop-followup-s5/locomotion/s5-constrictor-snake-current-attack-0029.jpg) |
| Chest-wing driver (#259) | A wing driver or re-rig for the Vrock and Nalfeshnee (and, by inference, the Bone Devil and Shadow Demon), or keep rigid wings? | [Vrock move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/cb98d905c9420e8b774b8b33edea6915836c849d/docs/evidence/tabletop-followup-s5/flyers/s5f-vrock-move-0015.jpg) · [Nalfeshnee move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/cb98d905c9420e8b774b8b33edea6915836c849d/docs/evidence/tabletop-followup-s5/flyers/s5f-nalfeshnee-move-0016.jpg) |
| Babau gain strength (#261) | Is 1.6 right? The 1.3 and 2.0 alternates are measured beside it. | [Dim 1.0 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/5f862e9bc3dad501f17c9122e450bfd431bb0d5b/docs/evidence/tabletop-followup-s5/babau/s5-babau-dim-gain-1.0-zoom.png) · [Dim 1.6 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/5f862e9bc3dad501f17c9122e450bfd431bb0d5b/docs/evidence/tabletop-followup-s5/babau/s5-babau-dim-gain-1.6-zoom.png) · [Bright 1.6 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/5f862e9bc3dad501f17c9122e450bfd431bb0d5b/docs/evidence/tabletop-followup-s5/babau/s5-babau-bright-gain-1.6-zoom.png) |
| Crowd pass-through (#260) | Awareness only. Where a demon's body covers a hidden enemy, cursor resolution returns the enemy. Changing that would be a gameplay-surface decision. | [Nalfeshnee front](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3f5b40540270dcf1930097bf6318362b5ab4ea62/docs/evidence/tabletop-followup-s5/crowd-hover/s5-crowd-nalfeshnee-front.png) |

## Evidence limits and recorded residuals

- **Native observations:** every native claim rests on structured observations at the
  recorded producer, computed offline by the scripts committed with the evidence.
  Screenshots and the clip support presentation only.
- **Commanded motion:** motion is commanded with brains inactive, in two fixtures (Oleg's
  outdoors and Jamandi's mansion interior). The hover survey uses the engine's own cursor
  resolution at fixed points, not replayed mouse input.
- **Harness residuals, disclosed, not hiding a PASS:**
  - The shared fixture teardown, which every phase uses and which predates Sprint 5, still
    ticks the destroyer in its own path. The Sprint 5 summons are no longer in its list.
  - The shared summon disposal helper ticks the global destroyer, which completes
    destructions the engine already scheduled.
  - A desktop modal that opens mid-cast is caught at the next command, not during the cast.
  - The shared native-Default scope refuses to roll back while a foreign selection exists.
    That path can never pass, and it preserves the foreign input.
  - The enclosing Sprint 32 phase cleanup (shared, pre-existing) restores turn-based and
    pause settings without its own world check.
  - The appearance check establishes timing consistent with expiry (within 0.25 s of the
    buff's end time) and the material dissolve value; an early removal inside that window,
    or a renderer-level dissolve override, is not distinguished.
  - In the bright Babau scene a fireplace light is absent from all four captures; the
    lighting predicate lists it as removed without counting it as a change.
  - Very coarse update cadences (about 28 cm per update) can count one corner twice.
  - A paused relocation under 0.5 m is treated as travel.
  - The floor ray under a low bridge can choose the deck above. This predates Sprint 5.
- **Focused checks:** the combined checks are focused development gates, the full domain
  suite and offline guards. Release qualification (two identical builds, UMM package
  validation, the publisher's complete suite) belongs to the publisher at release.

## Release

Approved on 2026-12-05 and carried out as v0.0.203 (see the release notes). The plan as
written before approval: when the owner approves, the Sprint 5 sources integrate as composed above
(`3ad1bf465`; the packet commit on top changes only this file), followed by the standard release:

1. version bump and release source validator, which replaces the v0.0.202 seal;
2. changelog;
3. the publisher (complete suite, UMM package validation and two identical builds).

Sprint 5 adds no blueprint identities and changes no released key.
