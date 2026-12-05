# Tabletop follow-up Sprint 5, PR2 (VIS-08): Vrock wings, Kyton chains and selected flyers

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis08-flyers`.

## Selection

Eight subjects, one per wing or chain construction in the summon roster:

| Construction | Subjects run | Rig facts | Not run |
|---|---|---|---|
| Chest wings on the theropod donor | **Vrock** (named), **Nalfeshnee** | The policy-recorded rigs carry no wing bones; the wings are owned geometry weighted to `Torso_Upper` (`VrockVisualPolicy37`, `NalfeshneeVisualPolicy39`). | Bone Devil and Shadow Demon share the construction. |
| Palm-owned chains | **Kyton** (named) | Four palm-owned chain tables; the chains are owned per-frame geometry (Sprint 4 evidence). | — |
| Native eagle rig | **Pteranodon**, **Dire Bat**, **Stirge** | Six feather bones and a palm per wing (the Stirge: palms only), native clips. | Eagle, Giant Wasp |
| Griffon rig | **Griffon** | `wing01`–`wing03` and `wingD2` per side (`GriffonVisualPolicy`). | — |
| Insect wing drivers | **Fire Beetle** | `L/R_Leg3_Upper/Lower` wing drivers (`Sprint14BonePolicy`). | The Giant Ant Drone uses the same drivers. |

The tips are the farthest vertex weighted wholly to each named bone, per side. Every
Unity frame records each tip in three frames, by rotation and translation only (world
metres, so view scale does not change the numbers):

- **root:** body travel and turning removed;
- **anchor:** relative to a body anchor bone (`Torso_Lower` for the chest-wing family,
  `Torso_Upper` for the Kyton and Griffon, `UpperTorso` for the eagle and insect rigs).
  This is the appendage's own articulation;
- **own bone:** zero unless the mesh itself deforms per frame.

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `67f4a8376f22f709edfb0587d8ad5ca2cdc68703` |
| Session | `20261205T041100Z-umm-0.31.1-s5-flyers-1`, verdict **PASS**, 245.1 s |
| Package / DLL | `34b3ad63…29ec0ac9` / `9d9d5205…28ba401c` (development 0.0.201, MVID `4eaf2527-…`) |
| Harness | `4f6dbf3e…13fc3c` |
| Restoration | read back: hostile live at home with its hit points and no damage, caster home, every owned summon destroyed. No stray of any subject's blueprint after any cell. Transaction, registry, owner saves and owner install verified unchanged; isolated copy removed. |
| Raw samples | `tabletop-s5-flyers.json`, 7.1 MB, SHA-256 `70b10728…a29baa9a` (lab only) |
| Clips | 40 WebM at 15 fps = normal speed; hashes in `lab-clips.json` (lab only) |

Each subject is cast through its own registered summon execution ability (caster level 20),
the one its summon spell runs, in the outdoor Default fixture under the grouped quiet anchor
with no pause on engagement. The Stirge is withheld from every public summon route, so its
cast here shows the creature's presentation, not player access. The admitted context is
rechecked before and during every window, and losing it stops the phase. Every frame of
all five windows carries every tip in all three frames.

- **Windows:** idle (60 frames), a 5 m move, a 100° turn, the return, and an attack on a
  100 000 HP private hostile.
- **Arrival:** every move and return arrived within 0.30 m of its destination.
- **Attacks:** every attack acted. Results were Success, except the Vrock's `Interrupt`.
  All three of its clips (bite and two claws) were observed; whether the last ran to its
  follow-through is not established.

Earlier rounds:

| Round | Source | What happened |
|---|---|---|
| 1 | `f7e9cc1e7` | Did not run: the outdoor phase had to join the grouped setup. |
| 2 | `8d020cb5f` | Ran, but measured tips only relative to the unit root (body bob and lunge included, view scale dropped). The independent review found that could not separate appendage articulation from body motion. |
| 4 | `f4c5a2343` | PASS with the anchor and own-bone frames. The second review then required per-cell retirement of strays (the subject's own blueprint only), stopping on lost admission, per-frame completeness and a restoration readback. The numbers below match that run to the millimetre. |

## Results (`analyze_flyers.py` → `articulation-metrics.json`)

Max tip span, in metres, relative to the body **anchor** (own-bone span in brackets where
it is not zero):

| Subject | idle | move | turn | return | attack | attack clips |
|---|---|---|---|---|---|---|
| Vrock | 0.15 | 0.76 | 0.84 | 0.80 | 1.90 | Bite_Attack, Attack_01_1/2 |
| Nalfeshnee | 0.28 | 0.89 | 1.03 | 0.94 | 1.86 | Bite_Attack, Attack_01_1/2 |
| Kyton | 0.26 | 1.01 | 1.19 | 1.05 | 3.32 [own 4.12] | Attack_01_1/2 |
| Pteranodon | 0.02 | 0.20 | 0.20 | 0.20 | 2.26 | BiteAttack |
| Dire Bat | 0.02 | 0.21 | 0.24 | 0.21 | 2.86 | BiteAttack |
| Stirge | 0.01 | 0.15 | 0.14 | 0.16 | 0.05 | none recorded |
| Griffon | 0.38 | 0.58 | 0.65 | 0.58 | 2.54 | attackBite, attackClaw_Right/Left |
| Fire Beetle | 0.14 | 0.38 | 0.39 | 0.38 | 0.69 | Spider_anim_Bite attack |

- **Vrock and Nalfeshnee:** the tips never move relative to their own bone (0.0) because
  they are rigid on the chest. Their anchor spans are the chest moving against the pelvis
  (sway, then the attack lunge), not wing articulation. Nothing in either rig can fold or
  beat the wings.
- **Kyton:** four points are sampled, two per palm. In the attack, one point on each
  palm moves relative to its own palm bone (4.12 m left, 3.85 m right). That is owned
  per-frame chain extension, consistent with Sprint 4's chain presentation into the
  follow-through. The other sampled point on each palm never moves relative to its palm;
  whether it lies on a second chain or on the hand is not established by this sampling.
  At idle and in travel every sampled point has own-bone span 0: what is sampled swings
  rigidly with the arms (about 1 m) and has no motion of its own.
- **Pteranodon and Dire Bat:** relative to the body the wings are folded and still at
  idle, articulate in travel and turns (about 0.2 m), and sweep 2.3–2.9 m in the native
  attack.
- **Stirge:** the wings articulate in travel (0.15 m at its 0.25 view scale). Its attack
  recorded no clip, and its tips barely move relative to the body (0.05 m) while the body
  moves (root span 0.41 m). The attack reads as a body motion, not a wing beat.
- **Griffon:** the native wing bones articulate at idle, in travel and in the attack
  (2.5 m).
- **Fire Beetle:** the wing drivers move at idle (0.14 m) and more in travel (0.38 m).
- **Capture throughput:** 26.5–32.1 ms per sample inside the capture loop. That covers
  sampling, mesh reads, shots and JPEG writes, so it is not game frame time. This PR
  changes no product behaviour, so there are no lingering objects or frame-time
  regression to test.

## Dispositions

| Subject | Recommendation |
|---|---|
| Vrock | **owner decision required**. Articulated wings need wing bones (a re-rig of the owned mesh onto an extended skeleton) or a new procedural wing driver. The smallest decision: approve a wing driver for the chest-wing family, or retain rigid chest wings. |
| Nalfeshnee (and the chest-wing family: Bone Devil, Shadow Demon) | **owner decision required**. The same constraint and decision as the Vrock. |
| Kyton chains | **retained with evidence**. The owned chain extension in the attack (one sampled chain tip per palm) and the rigid arm-borne swing in travel are consistent with Sprint 4. Idle or travel chain sway would need a new secondary-motion driver (an owner decision if wanted). The Kyton face stays in its Sprint 4 packet. |
| Pteranodon | **retained with evidence**. Native wing articulation in travel and the attack; folded at idle. |
| Dire Bat | **retained with evidence**. As the Pteranodon. |
| Stirge | **retained with evidence**. Wings articulate in travel. The attack is a body motion with no wing beat; recorded, not changed. |
| Griffon | **retained with evidence**. Native wing bones articulate in every window. |
| Fire Beetle (and the Giant Ant Drone's shared drivers) | **retained with evidence**. The wing drivers move at idle and in travel. |

## Stills (lab frames, unchanged JPEG)

`s5f-<subject>-<window>-<frame>.jpg`: the middle frame of a window, fixed camera, normal
speed. Selected for the claims above: chest-wing travel, Kyton travel and attack,
Pteranodon idle, travel and attack, Dire Bat attack, Stirge travel, Griffon travel and
attack, Fire Beetle travel.

## Checks

- Focused gate: 3/3 (`sprint32-native-admission;sprint37-original-model;sprint34-original-models`), run on the
  branch head, whose `src` and `tests` are identical to the producer `67f4a8376` (only docs follow it). Summary lines
  and SHA-256 for every committed file are in `evidence-manifest.json`.
  These cases cover phase admission and the original models, not VIS-08 itself. VIS-08
  is a native observation; this run is its check.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

Images are presentation evidence. The metrics are offline computations over raw native
samples, from tips chosen as the farthest wholly weighted vertex per bone. They describe
those sampled points, not every vertex of a wing or chain. Neither grants aesthetic
approval. The shared capture helper (`R6Clip`) writes `frames.json` before releasing its
textures; a disk-full failure there would leak them. That helper predates this PR and is
noted, not changed.
