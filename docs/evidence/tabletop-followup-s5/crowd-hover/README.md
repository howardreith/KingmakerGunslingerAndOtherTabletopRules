# Tabletop follow-up Sprint 5, PR4 (VIS-10): crowd hover and targeting beside Huge demons

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis10-crowd-hover`.

## Question

Does a Huge Nalfeshnee or Glabrezu standing beside or in front of a smaller creature
take the hover or a legal targeting action that belongs to the smaller creature? If it
does, that is a targeting defect, and the hover would be changed. If the smaller
creature is only hidden from view, the occlusion is recorded and the hover is left alone.

## Fixture (held constant)

- Outdoor Default fixture with a grouped quiet anchor and no pause on engagement.
- The smaller creature is a Medium private hostile (soft capsule radius 0.65 m), fixed 6 m in
  front of the caster.
- The native party camera is settled on the hostile and held for every placement:
  position (44.69, 20.50, 47.90), rotation (43.0°, 225°), FOV 22, 1920×1080.
- Each demon is cast through its published spell (caster level 20) and placed relative to
  the camera, facing it:
  - **beside:** 2.6 m to the side;
  - **front-near:** 0.9 m to the side, 1.8 m toward the camera;
  - **front:** 2.4 m toward the camera;
  - **behind:** 0.4 m to the side, 2.2 m away from the camera.
- **Input positions:** a 7 × 7 grid over each unit's screen box (renderer bounds projected
  through the held camera), 98 points per placement. The hostile-alone baseline adds
  49 points.
- **At each point:**
  - **visible:** the first hit of a ray against baked copies of each unit's skinned body,
    on an isolated layer.
  - **hover:** the engine's own `PointerController.SelectClickObject` in the native
    Default pointer mode.
  - **targeting:** the same call with Magic Missile selected (Ability mode), plus
    `AbilityData.CanTarget` on the unit it resolves.

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `bab27bc84e68b51a154011b16d5676998a368595` |
| Session | `20261205T024439Z-umm-0.31.1-s5-hover-1`, verdict **PASS**, 129 s |
| Package / DLL | `33c03c9d…dd4eaf5` / `ee5ba645…a8d5b` (development 0.0.201, MVID `003bb2e8-…`) |
| Restoration | ability dropped, pointer mode back to its intake value, Magic Missile grant removed, probes destroyed. Transaction, registry, owner saves and owner install verified unchanged. |
| Survey | `crowd-hover-survey.json` (full per-point record; product file SHA-256 `3c6a2fff…7feecb5`) |

Two earlier rounds failed and were corrected before this run:

- **Round 1** (`b01d74106`) did not run: the outdoor phase first had to join the grouped
  setup.
- **Round 2** (`13575e671`) showed that `DropAbility` leaves the pointer in Ability mode.
  Every plain-hover query after the first point therefore skipped the Default-mode
  handlers and resolved nothing. `bab27bc84` reads the plain hover after
  `SetPointerMode(Default)` and records each query's mode. All 784 points here were read
  in their intended modes.

## Results

| | Nalfeshnee | Glabrezu |
|---|---|---|
| View scale / size | 2.1 / Huge | 2.2 / Huge |
| Core collider camera height vs rendered body | 1.48 vs 5.50 | 1.55 vs 5.76 |
| Hostile points hidden by the demon (front-near / front / behind / beside) | 26 / 46 / 2 / 0 | 25 / 41 / 1 / 0 |
| Visible-hostile points taken by the demon (hover or Magic Missile) | **0** | **0** |
| Demon-body points where the cursor reaches the hostile behind | 17 / 23 / 2 / 0 | 16 / 22 / 1 / 0 |

Across all eight placements:

- **Visible hostile:** at all 26 points where the hostile's body was visible, the plain
  hover and Magic Missile both resolved the hostile, and Magic Missile could legally
  target it.
- **No interception:** the demon took none of the visible hostile points.
- **The demon stays selectable:** 93 of the 178 points where only the demon was visible
  resolved to the demon, in both modes. Magic Missile correctly refuses it as a target
  (`CanTarget` false); it is an allied summon.
- **Pass-through:** at 81 points only the demon's body was drawn, yet the cursor reached
  the hostile behind it, with Magic Missile legal. The demon's core collider covers only
  the lower part of its scaled body, so the upper body does not catch the cursor. The
  hidden hostile therefore stays targetable through the demon, and clicks on the demon's
  upper body go to the hostile.

## Disposition

| Case | Recommendation |
|---|---|
| Nalfeshnee beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. No hover or targeting interception; occlusion recorded. |
| Glabrezu beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. Same as the Nalfeshnee. |

The hover is not changed. The pass-through on the demon's upper body is native collider
behaviour. A matching selection surface would need a collider resize, a gameplay-surface
change, so it is listed for owner awareness and not proposed here.

## Stills (lossless recompression of the native PNG captures)

`s5-crowd-<demon>-<placement>.png`: the held party camera at each placement.
Representative set: Nalfeshnee front and beside, Glabrezu front-near and behind. All
eight are in the lab product directory.

## Checks

- Focused gate on the source: 16/16.
- The strict development package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The survey uses the engine's own cursor resolution and ability legality at fixed input
positions. It does not replay mouse events through the UI. Images are presentation
evidence.
