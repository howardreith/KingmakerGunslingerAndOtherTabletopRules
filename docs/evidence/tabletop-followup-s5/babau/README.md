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

## Native runs (both PASS on `b3912c3744d0a9d98a52df3d3673252d74d7ecd8`)

| Scene | Session | Fixture |
|---|---|---|
| Dim interior (reproduction) | `20261205T070633Z-umm-0.31.1-s5-babau-1`, 108.0 s | Jamandi's mansion throne room, save-free static interior |
| Bright control | `20261205T070821Z-umm-0.31.1-s5-babau-2`, 96.4 s | Oleg's trading post, outdoor Default fixture |

- **Identities:** package `6eab0974…f6882824348`, DLL `553ad76a…f4961f2fa56d8d12` (MVID
  `03915f91-…`), harness `4f6dbf3e…`.
- **Summon:** the one unit of the fixture caster's own cast, identified by its native
  summoner record (`UnitPartSummonedMonster.Summoner`), never by blueprint alone. An
  unfinished cast would be stopped (command interrupted, execution process detached)
  before the census.
- **Restoration (read back):**
  - albedo restored and copies destroyed;
  - no owned summon left;
  - the summon ledger holds: nothing attributable to the fixture's caster survives,
    nothing is ambiguous, and another summoner's units are untouched (none appeared);
  - the party camera rig is at its intake target, position, rotation and local map area,
    and its camera at its intake local pose. A missing map-area field would fail.

  Transaction, registry, owner saves and owner install were verified unchanged, and the
  isolated copy was removed. Build 297 s, whole child 9 min 9 s.

What each run establishes:

- **The shipped texels are the policy's.** The harness decodes the shipped source PNG
  in-game. The live Babau albedo equals the policy gain applied to it, texel for texel:
  0 texels differ and 0 are clipped. Source maximum channel 109. The domain test counts
  call sites in the loader source only; this runtime proof is what shows the gain was
  applied exactly once.
- **Gain states:**
  - four distinct gains, the shipped one exactly once (checked);
  - 1.0 (native), 1.3 and 2.0: temporary copies of the source scaled exactly by their gain;
  - **1.6:** the shipped product texture itself.

  Each is put on the Babau's own driven materials on one live view; afterwards the shipped
  albedo is restored and the copies destroyed.
- **Matched captures:**
  - every state renders from the held party-camera pose, re-pinned in the same frame;
  - the body's materials carry that state's texture, and no renderer property block sets
    `_MainTex` over them;
  - every state sees the same enabled lights with the same type and colour, and every
    light's intensity, read before and after each state's renders, agrees within 1%
    (0% in both scenes);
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
  - A mask pixel counts only if it changes in the native frame when the body is hidden.
    That excludes scenery in front of the body and anything a global post-render callback
    (a candle halo) draws into the mask camera.
  - **Every gain is scored on the same pixels:** those visible in all four states (1 059
    in the dim room, 1 108 in the bright one). A gain that brightens a patch to the
    background's level therefore cannot drop it from its own sample. Each state's
    own-sample figures stay in the JSON as `ownSample_*`.
  - The background is the unmasked ring in the shared body box grown by a quarter.

Earlier rounds, each stopped and corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `8f1193aa4` | The observer found no body: the visual was not attached. |
| 2 | `e3c7033d3` | Revealed the attach failure caused by the `_Color` tint (product defect, fixed in `8068e50e2`). |
| 3 | `8068e50e2` | The difference mask failed in the dim interior (animated candles). |
| 4 | `f34a94792` | PASS. The independent review then required the texel proof, the occlusion guard, matched camera and lights, and exact alternates. |
| 5 | `977aa0604` | Every new proof held, but sub-millimetre camera drift failed the held-pose check (now pinned). |
| 6 | `576db6e79` | PASS. The second independent review then required: statistics over visible pixels only; Babau-only strays after a creation-queue flush; the live binding at capture; the camera map area; guarded rollbacks; fuller lighting; a single-gain test. |
| 8 | `aa7163702` | PASS with those. The owner's correction then required summon attribution by summoner (with the ledger and zero surviving owned summons). |
| 10 | `0da794870` | Not run: the build stopped when the shared files changed during it (a harness-side error, no game started). |
| 11 | `b3912c374` | PASS. Before it, the third independent review required: the summon claimed only by its native summoner record (stopping an unfinished cast); scoring every gain on one pixel set; the camera's local pose; intensities checked rather than only recorded; property-block overrides; distinct gains; and a narrower test claim. |

## Results (`babau-dim.json`, `babau-bright.json`)

On the pixels visible in all four states:

| Scene | gain | body mean luma | P10 | P90 | feature spread | near-black px (< 16) | background | silhouette contrast |
|---|---|---|---|---|---|---|---|---|
| dim | 1.0 | 23.6 | 18.1 | 33.4 | 7.4 | 19 | 57.0 | 33.4 |
| dim | 1.3 | 28.2 | 22.2 | 38.6 | 7.6 | 5 | 57.1 | 28.9 |
| dim | **1.6** | **33.2** | **26.2** | **44.1** | **8.8** | **0** | 57.2 | **24.0** |
| dim | 2.0 | 40.4 | 31.7 | 54.0 | 10.8 | 0 | 57.2 | 16.8 |
| bright | 1.0 | 34.4 | 20.8 | 57.3 | 17.1 | 15 | 140.5 | 106.1 |
| bright | 1.3 | 44.5 | 29.5 | 73.4 | 18.2 | 2 | 141.0 | 96.5 |
| bright | **1.6** | **55.2** | **37.8** | **89.3** | **20.4** | **0** | 141.1 | **85.8** |
| bright | 2.0 | 68.9 | 48.6 | 103.5 | 23.5 | 0 | 141.1 | 72.2 |

**Reproduction:** in the dim interior at native gain, the Babau is a dark figure.
Interior detail is crushed: the darkest tenth sits at luma 18, 19 pixels are near black,
and the spread inside the body is 7.4.

**At 1.6:** no body pixel is near black, and the darkest tenth lifts from 18 to 26.
Interior spread rises 19% on the shared pixels (7.4 → 8.8). Each state's own sample
showed a larger rise (8.3 → 11.7), because it also gained or lost pixels near the
background's level. In this room the body is darker than the floor around it, so
lifting it narrows the silhouette contrast (33.4 → 24.0). The body stays clearly
separated from the floor (33 against 57). At 2.0 it begins to close on the background
(contrast 16.8). The bright control shows the same lift with contrast still large (86).

## Disposition

| Creature | Recommendation |
|---|---|
| Babau | **improved**. Near-black areas disappear and the darkest tenth lifts in the reproduced dim interior with the palette preserved. Interior spread rises modestly (19% on matched pixels), and silhouette contrast narrows from 33 to 24 against a lighter floor. The bright control stays well separated, and global lighting is untouched. Aesthetic approval of the 1.6 strength is the owner's. The 1.3 and 2.0 alternates are measured beside it. |

## Stills

- `s5-babau-{dim,bright}-gain-{1.0,1.3,1.6,2.0}.jpg`: the full native party-camera frame
  (1280 × 720) for each state, same pinned camera, same live view. Saved before the metric
  renders (the body's own shadow on).
- `*-zoom.png`: the same frames cropped to 120 × 120 around the Babau and enlarged 4×
  (nearest neighbour) for the comparison.

## Checks

- Focused gate on the producer commit `b3912c374` itself: 16/16
  (`babau-readability;sprint32-native-admission;sna-naming-scale;sprint36-;tabletop-s5`).
  It includes:
  - the shipped-PNG no-clip proof;
  - the 255.5 rounding-boundary case;
  - the loader call-site check;
  - the shared summon-ownership policy (mixed owners, registration never overriding the
    summoner record).

  Summary lines and SHA-256 for every committed file are in `evidence-manifest.json`.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The luma statistics describe these two fixtures at the party camera; they support, and
do not replace, the owner's visual judgment.
