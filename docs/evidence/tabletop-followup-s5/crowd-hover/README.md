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
  plus a 49-point hostile-alone baseline.
- **At each point:**
  - **Bodies on the ray:** every probe body the ray passes through, nearest first, using
    baked copies of each unit's skinned body on an isolated layer. The first is what is
    drawn. A hostile later on the same ray is a hostile proven hidden behind the demon.
  - **Hover:** the engine's own `PointerController.SelectClickObject` in the native
    Default pointer mode.
  - **Targeting:** the same call with Magic Missile selected (Ability mode), plus
    `AbilityData.CanTarget` on the unit it resolves.
  - **Cursor colliders:** every native collider the cursor ray hits, by unit, marked core
    or soft (`SecondarySelection`).

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `fe5dc98479d7c20dbbbf3bc43835127e6c63deb0` |
| Session | `20261205T034430Z-umm-0.31.1-s5-hover-1`, verdict **PASS**, 123.7 s |
| Package / DLL | `ab2d8bfe…79bb0ed` / `741fc054…a17b668a` (development 0.0.201, MVID `f00ad52b-…`) |
| Restoration | read back: no ability selected (only the phase's own Magic Missile is ever dropped), pointer mode and party camera at their intake values, grant removed, hostile and caster home, no strays, every probe collider and mesh destroyed. Transaction, registry, owner saves and owner install verified unchanged. |
| Survey | `crowd-hover-survey.json` (full per-point record; product file SHA-256 `4923b37c…2175c135`) |

Earlier rounds, each corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `b01d74106` | Did not run: the outdoor phase had to join the grouped setup. |
| 2 | `13575e671` | `DropAbility` left the pointer in Ability mode, so plain-hover queries resolved nothing. |
| 3 | `bab27bc84` | Counted a hostile as hidden wherever the demon covered its screen box. The independent review showed that was bounding-box overlap, not occlusion, and that the cause of the pass-through was unrecorded. |

## Results (all eight placements)

| Placement | visible hostile points | intercepted by the demon | hostile proven hidden | hidden hostile reached through the demon |
|---|---|---|---|---|
| Nalfeshnee beside / front-near / front / behind | 6 / 1 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 6 / 6 / 0 | 0 / 6 / 6 / 0 |
| Glabrezu beside / front-near / front / behind | 6 / 2 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 4 / 6 / 0 | 0 / 4 / 6 / 0 |

- **Baseline:** with the hostile alone, all 6 points on its visible body resolve it in
  both modes, and Magic Missile may target it.
- **No interception:** at all 27 points where the hostile's body is visible beside a
  demon, the plain hover and Magic Missile both resolve the hostile, legally targetable.
  The demon takes none of them.
- **The demon stays selectable:** 92 of the 174 points where only the demon is visible
  resolve to the demon, in both modes. Magic Missile correctly refuses it as an allied
  target.
- **Pass-through:** at all 22 points where the hostile is proven hidden behind the demon,
  the cursor reaches the hostile, with Magic Missile legal. The colliders the ray hit at
  those points:
  - 19: only soft selection colliders (the demon's and the hostile's). This is consistent
    with the engine's soft priority, which falls with screen distance from each unit's own
    core point; the cursor lies over the hostile, near its core point.
  - 2: the hostile's core collider against the demon's soft one. The core takes priority.
  - 1: both units' core colliders.

  The occluded hostile therefore stays targetable through the demon, and clicks there do
  not select the demon. Camera-oriented bounds recorded: soft capsule radius 1.17 m and
  height 2.4 m before view scale; core mesh about 1.5 units tall on screen, against the
  soft capsule's 5.5–5.8.

## Disposition

| Case | Recommendation |
|---|---|
| Nalfeshnee beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. No hover or targeting interception; proven occlusion recorded. |
| Glabrezu beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. Same as the Nalfeshnee. |

The hover is not changed. The pass-through is the engine's native collider priority. It
is listed for owner awareness only, because changing it would mean resizing selection
colliders, a gameplay-surface change.

## Stills (lossless recompression of the native PNG captures)

`s5-crowd-<demon>-<placement>.png`, from the held party camera: Nalfeshnee front and
front-near, Glabrezu front and beside. All eight are in the lab product directory.

## Checks

- Focused gate on the source: 16/16.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The survey uses the engine's own cursor resolution and ability legality at fixed input
positions. It does not replay mouse events through the UI. Visibility rays use baked mesh
copies (no transparency or particles). Images are presentation evidence.
