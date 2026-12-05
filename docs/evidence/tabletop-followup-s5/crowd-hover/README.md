# Tabletop follow-up Sprint 5, PR4 (VIS-10): crowd hover and targeting beside Huge demons

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis10-crowd-hover`.

## Question

Does a Huge Nalfeshnee or Glabrezu standing beside or in front of a smaller creature
take the hover or a legal targeting action that belongs to the smaller creature? If it
does, that is a targeting defect, and the hover would be changed. If the smaller
creature is only hidden from view, the occlusion is recorded and the hover is left alone.

## Fixture (held constant)

- Outdoor Default fixture with a grouped quiet anchor and no pause on engagement.
- The smaller creature is a Medium private hostile, fixed 6 m in front of the caster.
- The native party camera is settled on the hostile and held for every placement:
  position (44.69, 20.50, 47.90), rotation (43.0°, 225°), FOV 22, 1920×1080. It was
  snapshotted at intake and restored afterwards.
- Each demon is cast through its published spell (caster level 20) and placed relative to
  the camera, facing it:
  - **beside:** 2.6 m to the side;
  - **front-near:** 0.9 m to the side, 1.8 m toward the camera;
  - **front:** 2.4 m toward the camera;
  - **behind:** 0.4 m to the side, 2.2 m away from the camera.
- **Input positions:** a 7 × 7 grid over each unit's screen box, 98 points per placement,
  plus a 49-point hostile-alone baseline. Points outside the viewport are skipped and
  counted (7 below the frame in the Glabrezu-behind placement); 826 points were read.
- **At each point:**
  - **Bodies on the ray:** every probe body the ray passes through, nearest first, using
    baked copies of each unit's skinned body on an isolated layer. The first is what is
    drawn. A hostile later on the same ray is a hostile proven hidden behind the demon.
  - **Hover:** the engine's own `PointerController.SelectClickObject` in the native
    Default pointer mode.
  - **Targeting:** the same call with Magic Missile selected (Ability mode), plus
    `AbilityData.CanTarget` on the unit it resolves. A selection the phase did not make is
    refused before every survey, and only the phase's own selection is ever dropped.
  - **Cursor colliders:** every native collider the cursor ray hits, by unit, marked core
    or soft (`SecondarySelection`).

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `8052812b564e5307a80b82b1db39d1747f2941d4` |
| Session | `20261205T045240Z-umm-0.31.1-s5-hover-1`, verdict **PASS**, 128.2 s |
| Package / DLL | `97c5522a…f918eb457e` / `8037417c…756da2c7ff` (development 0.0.201, MVID `31cc355e-…`) |
| Restoration | read back: no ability selected; pointer mode and party camera (target, position, rotation, local map area) at their intake values; Magic Missile grant removed; hostile and caster home; no owned summon left; no stray demon after the creation queue was flushed; every probe collider and mesh destroyed. Transaction, registry, owner saves and owner install verified unchanged. |
| Survey | `crowd-hover-survey.json` (full per-point record; product file SHA-256 `20fc3c5e…974697b08de3`) |

Earlier rounds, each corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `b01d74106` | Did not run: the outdoor phase had to join the grouped setup. |
| 2 | `13575e671` | `DropAbility` left the pointer in Ability mode, so plain-hover queries resolved nothing. |
| 3 | `bab27bc84` | Counted a hostile as hidden wherever the demon covered its screen box. The independent review showed that was bounding-box overlap, not occlusion, and that the cause of the pass-through was unrecorded. |
| 5 | `fe5dc9847` | PASS with proven occlusion and collider hits. The second review then required: own-cast strays only; per-survey selection refusal; a loss counted unless both modes resolve the hostile legally; viewport-only points; the camera map area; probe mesh ownership; a grant readback. |

## Results (all eight placements)

| Placement | visible hostile points | intercepted by the demon | hostile proven hidden | hidden hostile reached through the demon |
|---|---|---|---|---|
| Nalfeshnee beside / front-near / front / behind | 6 / 1 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 5 / 6 / 0 | 0 / 5 / 6 / 0 |
| Glabrezu beside / front-near / front / behind | 6 / 1 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 5 / 6 / 0 | 0 / 5 / 6 / 0 |

- **Baseline:** with the hostile alone, all 6 points on its visible body resolve it in
  both modes, and Magic Missile may target it.
- **No interception:** at all 26 points where the hostile's body is visible beside a
  demon, the plain hover and Magic Missile both resolve the hostile, legally targetable.
  A point counts as lost if either mode resolves anything else, or the spell may not
  target it. None was lost.
- **The demon stays selectable:** 93 of the 178 points where only the demon is visible
  resolve to the demon, in both modes. Magic Missile correctly refuses it as an allied
  target.
- **Pass-through:** at all 22 points where the hostile is proven hidden behind the demon,
  both the plain hover and Magic Missile resolve the hostile, with the spell legal. The
  colliders the ray hit at those points:
  - 19: only soft selection colliders (the demon's and the hostile's);
  - 2: the hostile's core collider and the demon's soft one;
  - 1: both units' core colliders.

  These record what the ray intersected, not why the hostile won. The engine combines
  collider priority with each click handler's own priority, and the Magic Missile handler
  can favour a legal target. The observed result: the occluded hostile stays targetable
  through the demon, and clicks there do not select the demon. Camera-oriented bounds recorded: soft capsule radius 1.17 m and
  height 2.4 m before view scale; core mesh about 1.5 units tall on screen, against the
  soft capsule's 5.5–5.8.

## Disposition

| Case | Recommendation |
|---|---|
| Nalfeshnee beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. No hover or targeting interception; proven occlusion recorded. |
| Glabrezu beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. Same as the Nalfeshnee. |

The hover is not changed. The pass-through is the engine's native cursor resolution. It
is listed for owner awareness only; any change to it would alter native selection
behaviour, a gameplay-surface decision for the owner.

## Stills (lossless recompression of the native PNG captures)

`s5-crowd-<demon>-<placement>.png`, from the held party camera: Nalfeshnee front and
front-near, Glabrezu front and beside. All eight are in the lab product directory.

## Checks

- Focused gate on the producer commit `8052812b5` itself: 16/16. These cases cover phase
  admission and the related summon rows, not the survey; this native run is its check.
  Summary lines and SHA-256 for every committed file are in `evidence-manifest.json`.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The survey uses the engine's own cursor resolution and ability legality at fixed input
positions. It does not replay mouse events through the UI. Visibility rays use baked mesh
copies (no transparency or particles). Images are presentation evidence.
