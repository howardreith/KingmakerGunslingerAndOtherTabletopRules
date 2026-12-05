# Tabletop follow-up Sprint 5, PR2 (VIS-08): Vrock wings, Kyton chains and selected flyers

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis08-flyers`.

## Selection

Six subjects, chosen to cover each wing and chain construction the summon roster uses:

| Family | Subjects | Construction | Why selected |
|---|---|---|---|
| Chest-wing outsiders | **Vrock** (named), **Nalfeshnee** | Owned meshes on the lizardfolk theropod donor. The wings are skinned to `Torso_Upper`; the donor has no wing bones. | The Vrock is named in the register row. The Nalfeshnee shares the construction (as do the Bone Devil and Shadow Demon) and is the Huge case. |
| Palm-owned chains | **Kyton** (named) | Four palm-owned chain tables on the theropod donor (Sprint 4 evidence) | Named in the register row. Sprint 4 covered the face and the attack-time chains; this adds idle, travel and turns. |
| Native eagle-rig flyers | **Pteranodon**, **Dire Bat**, **Stirge** | Owned meshes on the native eagle rig: six feather bones and a palm per wing, native clips | The strongest earlier flyer complaints, and the only family with real wing bones. The Stirge is the small extreme (512-vertex body). |

The tips are the farthest vertex wholly weighted to each named bone, per side: the chest
for the chest-wing family, the palms for the Kyton, and the feathers and palms for the
eagle rig. They are recorded every Unity frame in the unit's own frame, so body travel and
turning are removed.

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `8d020cb5f6fddaf300dfe33ba09bcae859b7f907` |
| Session | `20261205T022050Z-umm-0.31.1-s5-flyers-1`, verdict **PASS**, 208.6 s |
| Package / DLL | `1fcafede…d18912` / `a2624fab…f62d74` (development 0.0.201, MVID `95f2d88c-…`) |
| Harness | `4f6dbf3e…13fc3c` |
| Restoration | transaction, registry, owner saves and owner install verified unchanged; isolated copy removed |
| Raw samples | `tabletop-s5-flyers.json`, 2.1 MB, SHA-256 `0e97fab3…41adfd1` (lab only) |
| Clips | 30 WebM at 15 fps = normal speed; hashes in `lab-clips.json` (lab only) |

Each subject is cast through its published spell (caster level 20) in the outdoor Default
fixture, under the grouped quiet-anchor setup with no pause on engagement. Windows: idle
(60 frames), move, turn (100 degrees), return and attack against a 100 000 HP private
hostile. Each window has a fixed camera; motion is commanded with the brain inactive.

## Results (`analyze_flyers.py` → `articulation-metrics.json`)

Max tip span is the largest distance of any tip from its window mean, in metres.

| Subject | idle | move | turn | return | attack | attack clips |
|---|---|---|---|---|---|---|
| Vrock | 0.09 | 0.32 | 0.32 | 0.30 | 2.06 | Bite_Attack, Attack_01_1/2 |
| Nalfeshnee | 0.16 | 0.29 | 0.32 | 0.28 | 1.84 | Bite_Attack, Attack_01_1/2 |
| Kyton | 0.18 | 0.99 | 1.15 | 1.03 | 3.02 | Attack_01_1/2 |
| Pteranodon | 0.06 | 0.42 | 0.45 | 0.41 | 2.97 | BiteAttack |
| Dire Bat | 0.05 | 0.41 | 0.48 | 0.41 | 3.07 | BiteAttack |
| Stirge | 0.06 | 0.68 | 0.67 | 0.70 | 1.63 | none recorded (attack acted, Success) |

- **Vrock and Nalfeshnee:** the wing tips move only with the chest (torso sway in travel,
  the torso lunge in the attack). Frames show the wings held rigidly out from the shoulders
  while walking. Nothing in the rig can fold or beat them.
- **Kyton:** the palm-anchored chains swing with the arms in travel (about 1 m) and extend
  in the attack (3 m). That matches Sprint 4's verified chain presentation into the
  follow-through. The chains have no secondary motion of their own (sway or drag).
- **Eagle rig:** the wings fold at idle (tips nearly still), articulate in travel and turns,
  and sweep about 3 m in the native `BiteAttack`. This is the game's own eagle articulation
  on owned meshes. The Stirge's attack recorded no animation clip, yet its tips move
  1.63 m. The table reports this; it is not interpreted further.
- **Frame time:** a steady 27–31 ms per frame across every subject and window. This PR
  changes no product behaviour, so there are no lingering objects or frame-time regression
  to test.

## Dispositions

| Subject | Recommendation |
|---|---|
| Vrock | **owner decision required**. Articulated wings need wing bones (a re-rig of the owned mesh onto an extended skeleton) or a new procedural wing driver. The smallest decision: approve a wing driver for the chest-wing family, or retain rigid chest wings. |
| Nalfeshnee (and the chest-wing family: Bone Devil, Shadow Demon) | **owner decision required**. The same constraint and decision as the Vrock. |
| Kyton chains | **retained with evidence**. Attack extension and travel swing are present and match Sprint 4. Chain sway at idle and in travel would need a new physics/secondary-motion driver, an owner decision if wanted. The Kyton face stays in its Sprint 4 packet. |
| Pteranodon | **retained with evidence**. Native eagle wing articulation in every window. |
| Dire Bat | **retained with evidence**. Same as the Pteranodon. |
| Stirge | **retained with evidence**. Native articulation at its small scale. |

## Stills (lab frames, unchanged JPEG)

`s5f-<subject>-<window>-<frame>.jpg`: the middle frame of each window, from the fixed
camera at normal speed.

## Checks

- Focused gate on the source: 13/13.
- The strict development package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

Round 1 (`f7e9cc1e7`) did not run: the outdoor phase first had to join the grouped setup
(`8d020cb5f`), after the locomotion phase showed the summon cast blocked by a pause on
engagement.

## Limits

Images are presentation evidence. The metrics are offline computations over raw native
samples. Neither grants aesthetic approval.
