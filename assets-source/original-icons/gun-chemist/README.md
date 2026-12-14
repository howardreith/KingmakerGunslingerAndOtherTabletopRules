# Gun Chemist mission art

The originals the owner supplied with the Gun Chemist mission (`Gun-Chemist-Claude.zip`, `Art/`), integrated in effort
E7. Visual status: **HumanReview: NOT_PERFORMED_NONBLOCKING**. No owner approval is implied, and every key still awaits
the owner's production review.

## Contents

- `originals/`: the eleven untouched 1254 x 1254 image-generator originals, byte-preserved (hashes in `SHA256SUMS`).
- `lineage.json`: the mission's own handoff map, byte-preserved. It holds the three generations of hashes and the
  proposed paths and consumers; the canonical catalog supersedes its consumer labels.
- `review/`: the mission's preview sheets (128 px overview and thumbnail study), for reference only. They are never
  cropped for assets and never shipped.

## Integration decisions

- **Production sources.** As the mission's `Art/INTEGRATION.md` directs, the ten bound keys use the mission's prepared
  640 x 640 transparent masters as production sources (`icon-overhaul-v2/production/sources/<key>.png`), byte-exact.
  The 1254 px originals stay here. The masters were made with ImageMagick 7.1.1-43: Lanczos to 564 px, centred on a
  640 px transparent canvas, stripped, 8-bit RGBA. There was no other edit.
- **Exports.** The repository's Windows exporter (`tools/icon-art/Export-IconProduction.ps1`, GDI+) produced the
  canonical 128 px exports, run twice with identical hashes. They are copied byte-exact to `assets/game/icons/<key>.png`.
  - The exporter refused any scoped run while the retired `amateur-gunslinger` brief existed without a production record
    (a pre-existing state since `f9c81abd2`). For the two original export runs, that one brief was moved aside and
    restored unchanged. Following the owner's Pro review, its brief, source and approved export are now archived under
    `assets-source/original-icons/retired/amateur-gunslinger/`. A plain scoped export then reproduced the same hashes.
  - The exporter rewrites the production manifest in PowerShell's JSON layout. The manifest was re-serialized to its
    committed two-space layout, and the change is semantically the ten added records only.
- **`gun-chemist` portrait.** The native archetype row is text-only (`CharBuildSelectorItem.Init(BlueprintArchetype)`
  sets no icon), so the portrait is archived here without a catalog entry or runtime binding, as the mission directs.
  Whether the archetype tooltip shows an icon is a native check still to make.
- **Discovery conversions** keep the native discoveries' own icons. Hidden markers and buffs get no painting.

## Hashes (original, production source, canonical export, runtime asset)

| Key | Original | Source (640) | Export (128) | Runtime | Binding |
|---|---|---|---|---|---|
| `gun-chemist` | `2d00bbaba86d…` | — | — | — | archived only (no archetype icon surface) |
| `alchemical-ordnance` | `4925b41cccc9…` | `b9a073ffef81…` | `74be9c765c8d…` | `74be9c765c8d…` | bound |
| `ordnance-clear` | `34d3f80c4d4a…` | `2a652a29feb8…` | `6f8b4a8ce845…` | `6f8b4a8ce845…` | bound |
| `cartridge-savant` | `361204626d0c…` | `c9d70887f6f4…` | `2293fb3628de…` | `2293fb3628de…` | bound |
| `repeat-fire` | `9c32f9fd11b8…` | `77a20d470c0a…` | `676e83d17dff…` | `676e83d17dff…` | bound |
| `chemical-stability` | `6dd65235b6d8…` | `949e601280c3…` | `03eef1f3a1a3…` | `03eef1f3a1a3…` | bound |
| `exploding-bullet` | `b4d5bb659d2b…` | `be230aeed72d…` | `80f65b98ac46…` | `80f65b98ac46…` | bound |
| `fast-ordnance` | `c4385acf4c73…` | `f8a041ce8e19…` | `a8da492d3d65…` | `a8da492d3d65…` | bound |
| `flare-cartridge` | `761f6f5979b0…` | `db55b6f08616…` | `f764ae9a60a9…` | `f764ae9a60a9…` | bound |
| `dragons-breath-cartridge` | `11302a7a92e3…` | `d77fa56a2143…` | `1ffcfb8077f4…` | `1ffcfb8077f4…` | bound |
| `dragons-breath-cone` | `2b7dbd394b77…` | `1ef2ad8f09b2…` | `aa580368295c…` | `aa580368295c…` | bound |
