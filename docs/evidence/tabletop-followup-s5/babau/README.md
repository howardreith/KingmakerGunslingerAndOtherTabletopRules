# Tabletop follow-up Sprint 5, PR3 (VIS-10): Babau readability

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis10-babau`.

## Change

The Babau's own decoded albedo is multiplied once, at load, by one uniform gain of
**1.6** on its colour channels (`BabauReadabilityPolicy`, applied in
`PteranodonAssetRuntime.ConfigureInfernalVisual36`), and its mip chain is rebuilt.

- **Palette:** every channel of every texel takes the same gain, so channel ratios are
  kept up to 8-bit rounding and the palette and painted pattern are unchanged.
- **Clipping:** the painted albedo's brightest channel is 109 of 255. No texel clips at
  1.6 (109 × 1.6 = 174.4 → 174). A domain test decodes the shipped PNG and proves it.
- **Scope:**
  - That texture belongs to the mod and only the Babau reads it.
  - No material property, shared shader, global light, emission or other creature
    changes.
  - The shared view dressing is byte-identical to the base.
  - The game's hit tint and dissolves drive the material exactly as before.

Why not a material tint: the donor shader `PF/StandardDynamic` has no `_Color`, and the
game's material effects drive its `_TintColor`. The giant palette refuses a non-neutral
`_TintColor` for that reason. The first version of this PR set `_Color`, and the native
run caught it: the Babau's original visual failed to attach and fell back to the
lizardfolk donor (`donor-visual:attach-failed:InvalidOperationException`).

## Native runs (both PASS on `aa7163702300da7a35cc6dfca44eb35a2f0924db`)

| Scene | Session | Fixture |
|---|---|---|
| Dim interior (reproduction) | `20261205T044316Z-umm-0.31.1-s5-babau-1`, 108.0 s | Jamandi's mansion throne room, save-free static interior |
| Bright control | `20261205T044504Z-umm-0.31.1-s5-babau-2`, 97.6 s | Oleg's trading post, outdoor Default fixture |

- **Identities:** package `0755a297…eb02c2e7`, DLL `96123cf9…b11f9bca6` (MVID
  `93402e9c-…`), harness `4f6dbf3e…`.
- **Restoration:** read back: albedo restored, copies destroyed, no stray Babau after the
  creation queue was flushed, party camera at its intake target, position, rotation and
  local map area. Transaction, registry, owner saves and owner install verified
  unchanged; isolated copy removed. Build 310 s, whole child 9 min 23 s.

What each run establishes:

- **The shipped texels are the policy's.** The harness decodes the shipped source PNG
  in-game. The live Babau albedo equals the policy gain applied to it, texel for texel:
  0 texels differ and 0 are clipped. Source maximum channel 109.
- **Gain states:**
  - 1.0 (native), 1.3 and 2.0: temporary copies of the source scaled exactly by their gain;
  - **1.6:** the shipped product texture itself.

  Each is put on the Babau's own driven materials on one live view; afterwards the shipped
  albedo is restored and the copies destroyed.
- **Matched captures:**
  - every state renders from the held party-camera pose, re-pinned in the same frame;
  - the body renderer itself is verified to sample that state's texture at capture;
  - every state sees the same enabled lights with the same type, colour and, in these
    runs, identical intensity (0% change across the four states);
  - at least 95% of the Babau's mask is visible in the native frame in every state.
- **Lighting:**
  - ambient (mode, sky, equator and ground colours, intensity) and fog (on, colour, mode,
    density, start, end) are unchanged before and after, and no lit light was added (a
    pooled zero-intensity hit light appears with the summon);
  - in the bright scene the fireplace light is enabled before the phase and absent after.
    Its cause is not observed; it is constant across all four gain states.
- **Measurement:**
  - Rec. 709 luma over the 8-bit frame, depth of field off, the body's own cast shadow off.
  - The body mask is the body renderer alone, drawn by a clean copy of the camera on an
    isolated layer against a key colour.
  - Every body statistic uses only mask pixels that change in the native frame when the
    body is hidden. That excludes scenery in front of the body and anything a global
    post-render callback (a candle halo) draws into the mask camera.
  - The background is the unmasked ring in the body's box grown by a quarter.

Earlier rounds, each stopped and corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `8f1193aa4` | The observer found no body: the visual was not attached. |
| 2 | `e3c7033d3` | Revealed the attach failure caused by the `_Color` tint (product defect, fixed in `8068e50e2`). |
| 3 | `8068e50e2` | The difference mask failed in the dim interior (animated candles). |
| 4 | `f34a94792` | PASS. The independent review then required the texel proof, the occlusion guard, matched camera and lights, and exact alternates. |
| 5 | `977aa0604` | Every new proof held, but sub-millimetre camera drift failed the held-pose check (now pinned). |
| 6 | `576db6e79` | PASS. The second independent review then required: statistics over visible pixels only; Babau-only strays after a creation-queue flush; the live binding at capture; the camera map area; guarded rollbacks; fuller lighting; a single-gain test. |

## Results (`babau-dim.json`, `babau-bright.json`)

| Scene | gain | body mean luma | P10 | P90 | feature spread | near-black px (< 16) | background | silhouette contrast |
|---|---|---|---|---|---|---|---|---|
| dim | 1.0 | 24.5 | 18.4 | 35.9 | 8.0 | 23 | 57.4 | 32.9 |
| dim | 1.3 | 29.7 | 22.2 | 43.0 | 10.0 | 8 | 57.5 | 27.8 |
| dim | **1.6** | **35.3** | **26.2** | **50.6** | **12.4** | **1** | 57.4 | **22.1** |
| dim | 2.0 | 42.6 | 31.5 | 61.1 | 14.8 | 0 | 57.8 | 15.1 |
| bright | 1.0 | 36.2 | 20.9 | 63.2 | 18.9 | 16 | 140.2 | 103.9 |
| bright | 1.3 | 47.1 | 29.5 | 81.1 | 20.7 | 6 | 140.6 | 93.5 |
| bright | **1.6** | **57.3** | **37.9** | **93.3** | **22.1** | **0** | 140.7 | **83.4** |
| bright | 2.0 | 70.8 | 48.9 | 108.7 | 25.2 | 0 | 140.9 | 70.2 |

Statistics are over about 1 200 visible body pixels per state.

**Reproduction:** in the dim interior at native gain, the Babau is a dark figure.
Interior detail is crushed: the darkest tenth sits at luma 18, 23 pixels are near black,
and the spread inside the body is 8.0.

**At 1.6:** one body pixel is near black, interior spread rises 55% (8.0 → 12.4), and the
darkest tenth lifts from 18 to 26. In this room the body is darker than the floor around
it, so lifting it narrows the silhouette contrast (32.9 → 22.1). The body stays clearly
separated from the floor (35 against 57). At 2.0 it begins to close on the background
(contrast 15.1). The bright control shows the same lift with contrast still large (83).

## Disposition

| Creature | Recommendation |
|---|---|
| Babau | **improved**. Interior features and near-black areas recover in the reproduced dim interior with the palette preserved; the bright control stays well separated; global lighting is untouched. Aesthetic approval of the 1.6 strength is the owner's. The 1.3 and 2.0 alternates are measured beside it. |

## Stills

- `s5-babau-{dim,bright}-gain-{1.0,1.3,1.6,2.0}.jpg`: the full native party-camera frame
  (1280 × 720) for each state, same pinned camera, same live view. Saved before the metric
  renders (the body's own shadow on).
- `*-zoom.png`: the same frames cropped to 120 × 120 around the Babau and enlarged 4×
  (nearest neighbour) for the comparison.

## Checks

- Focused gate on the producer commit `aa7163702` itself: 14/14
  (`babau-readability;sprint32-native-admission;sna-naming-scale;sprint36-`). It includes:
  - the shipped-PNG no-clip proof;
  - the 255.5 rounding-boundary case;
  - the single-application check.

  Summary lines and SHA-256 for every committed file are in `evidence-manifest.json`.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The luma statistics describe these two fixtures at the party camera; they support, and
do not replace, the owner's visual judgment.
