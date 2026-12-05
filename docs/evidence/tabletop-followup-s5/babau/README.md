# Tabletop follow-up Sprint 5, PR3 (VIS-10): Babau readability

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis10-babau`.

## Change

The Babau's own decoded albedo is multiplied once, at load, by one uniform gain of
**1.6** on its colour channels (`BabauReadabilityPolicy`, applied in
`PteranodonAssetRuntime.ConfigureInfernalVisual36`), and its mip chain is rebuilt.

- **Palette:** every channel of every texel keeps its ratio, so the palette and painted
  pattern are unchanged.
- **Clipping:** the painted albedo's brightest channel is 109 of 255 (`albedo_clip.py` on
  the shipped PNG), so 1.6 clips no texel. The live texture reads a maximum channel of
  174 = round(109 × 1.6).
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

## Native runs (both PASS on `f34a9479261ffea0d04e8d2c858307d1db559457`)

| Scene | Session | Fixture | Camera |
|---|---|---|---|
| Dim interior (reproduction) | `20261205T030530Z-umm-0.31.1-s5-babau-1`, 107.7 s | Jamandi's mansion throne room, save-free static interior | native party camera after `ScrollToImmediately`, held |
| Bright control | `20261205T030718Z-umm-0.31.1-s5-babau-2`, 96.3 s | Oleg's trading post, outdoor Default fixture | the same |

- **Identities:** package `e9822a98…`, DLL `8ac160bd…` (MVID `42b4242d-…`), harness
  `4f6dbf3e…`.
- **Restoration:** transaction, registry, owner saves and owner install verified
  unchanged. The isolated copy was removed. Build 312 s, whole child 9 min 23 s.
- **Gain states:** in each scene one live Babau is cast through its published spell
  (caster level 20) and shown at four gains:
  - 1.0 (native) and 1.3: temporary albedo copies scaled from the shipped texels;
  - **1.6:** the shipped product texture itself;
  - 2.0: a temporary copy.

  Afterwards the shipped albedo is restored and the copies destroyed.
- **Lighting:** ambient and fog are unchanged, and every light present before and after
  keeps its type and colour. The diffs record a pooled zero-intensity hit light added by
  the summon, and in the bright scene a fireplace light the engine culled after the
  camera moved.
- **Measurement:**
  - Rec. 709 luma over the 8-bit frame, depth of field off, the body's own cast shadow off.
  - The body mask is the body renderer alone, drawn by a clean copy of the camera on an
    isolated layer against a key colour (about 1 220 pixels per state, in frame).
  - The background is the unmasked ring in the body's box grown by a quarter.

Earlier rounds, each stopped and corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `8f1193aa4` | The observer found no body: the visual was not attached. |
| 2 | `e3c7033d3` | Revealed the attach failure caused by the `_Color` tint (product defect, fixed in `8068e50e2`). |
| 3 | `8068e50e2` | The Babau attached, but the dim mask (hide the body and difference two renders) caught 45–70k pixels: animated candles changed between renders. Fixed in `f34a94792`. |

## Results (`babau-dim.json`, `babau-bright.json`)

| Scene | gain | body mean luma | P10 | P90 | feature spread | near-black px (< 16) | background | silhouette contrast |
|---|---|---|---|---|---|---|---|---|
| dim | 1.0 | 24.5 | 18.1 | 35.6 | 8.4 | 28 | 57.2 | 32.8 |
| dim | 1.3 | 29.8 | 22.2 | 43.2 | 10.2 | 8 | 57.3 | 27.5 |
| dim | **1.6** | **35.2** | **26.0** | **51.5** | **12.0** | **0** | 57.4 | **22.2** |
| dim | 2.0 | 42.6 | 31.4 | 62.8 | 14.8 | 0 | 57.5 | 14.9 |
| bright | 1.0 | 36.5 | 20.8 | 63.9 | 19.7 | 21 | 139.7 | 103.2 |
| bright | **1.6** | **57.6** | **38.0** | **94.7** | **22.3** | **0** | 140.6 | **83.0** |
| bright | 2.0 | 70.8 | 48.6 | 109.0 | 25.3 | 0 | 140.8 | 70.0 |

**Reproduction:** in the dim interior at native gain, the Babau is a dark figure.
Interior detail is crushed: the darkest tenth sits at luma 18, 28 pixels are near black,
and the spread inside the body is 8.4.

**At 1.6:** no body pixel is near black, interior spread rises 44% (8.4 → 12.0), and the
darkest tenth lifts from 18 to 26. In this room the body is darker than the floor around
it, so lifting it narrows the silhouette contrast (32.8 → 22.2). The body stays clearly
separated from the floor (35 against 57). At 2.0 it begins to close on the background
(contrast 14.9). The bright control shows the same lift with contrast still large (83).

## Disposition

| Creature | Recommendation |
|---|---|
| Babau | **improved**. Interior features and near-black areas recover in the reproduced dim interior with the palette preserved; the bright control stays well separated; global lighting is untouched. Aesthetic approval of the 1.6 strength is the owner's. The 1.3 and 2.0 alternates are measured beside it. |

## Stills

- `s5-babau-{dim,bright}-gain-{1.0,1.3,1.6,2.0}.jpg`: the full native party-camera frame
  (1280 × 720) for each state, same camera, same live view.
- `*-zoom.png`: the same frames cropped to 120 × 120 around the Babau and enlarged 4×
  (nearest neighbour) for the comparison.

## Checks

- Focused gate on the source: 13/13 (`babau-readability;sprint32-native-admission;sna-naming-scale;sprint36-`).
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The luma statistics describe these two fixtures at the party camera; they support, and
do not replace, the owner's visual judgment.
