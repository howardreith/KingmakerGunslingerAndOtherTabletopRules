# Dual-pistols owner pack r1: production integration

Status: integrated as an unapproved candidate revision (HumanReview: NOT_PERFORMED_NONBLOCKING). **Owner pixel approval
of the final exports is requested**, because the project exporter does not reproduce the supplied previews byte for
byte. Native UI capture is still pending.

## What was done

- The five 512 px sources from `owner-pack-r1/sources/512/` were copied byte-for-byte into the production authority,
  `assets-source/original-icons/icon-overhaul-v2/production/sources/`. Each key has its own brief in `production/briefs/`.
- Only these five keys were exported, with the project's Windows exporter (`tools/icon-art/Export-IconProduction.ps1`:
  GDI+ HighQualityBicubic, TileFlipXY, SourceCopy ARGB32). The other 105 production records were verified unchanged.
- The exports were copied to `assets/game/icons/<key>.png`. Packaging installs them as `assets/icons/<key>.png`, and
  `ProjectAssetIcons` caches them by key.
- `OwnedIconAssignments` binds the ten exact consumers listed in `owner-pack-r1/lineage.json`. They are registered on
  the first UMM update, so the late bindings are applied by the modules that register them (`ApplyLate`), after those
  modules configure them, and replace the native donor sprites.
- Proper Flanking 2's own Quick Draw (ca0ac042…) keeps its art. The deed choices under Amateur Gunslinger and
  provider-owned feint effects keep their icons. The hidden selection marker (04433c73…) has no sprite.
- `icon-catalog.json` now has five combat-emblem-64 concepts (review group `dual-pistols`), ten consumers, the art
  source `dual-pistols-owner-pack-r1`, and a runtime mapping (additional emblem concepts 5 → 10, consumers 11 → 21).
  `tools/validate_icon_catalog.py` and `tools/test_icon_catalog.py` (40 tests) pass.
- The old generator `tools/icon-art/New-DualPistolEmblems.ps1` now refuses to write into the production authority, the
  owner pack, `assets/game/icons` or any non-empty directory. It cannot regenerate over this revision. The earlier
  candidate sheet in `../candidates/` is kept for comparison.

## Exact hashes (SHA-256)

| Key | Source (= owner `sources/512`) | Owner preview `exports/64` | Final export (= installed `assets/game/icons`) |
|---|---|---|---|
| `amateur-gunslinger` | `733cb3de4c0bb8a00cb1f4496102d7f0707fbef139249ea3bc9623dd67f95ed8` | `12c8b58a34540f14dc1781cf011bc26b0869e4cc19a198f1b2fb5984fdd88499` | `a26502aa9bd8b52f78ac346842f70396178775d6bab20c8193f7e1fe11b9d051` |
| `extra-grit` | `d88dcaed0dd3ce668bcd945354c2eaafeb3e3f989bd3193e24027e02a7a01ed8` | `016a3857849000b04bced24bb0535d34a6bc17c24b42f711b10917c7a6b2b129` | `fe4624e280f7b0afbe594b51506be5dc5fddffbfb64a2acd4255ae8bce9f105a` |
| `gun-twirling` | `6a1eeea31821d22dd3d0629cf099ffb5ab574fbe008a661207835a7dbe66569f` | `1396573fbe12f73dabbcd78d76893312d5afcbcc591e7fd2ad341ceb48cad168` | `ff22322b045439de5dc10940ebdc4056f3732770555628b703005fea69840d0f` |
| `quick-draw` | `c6fbff82f1e214bdcb86c958ff25949dfc514c8be5abebb14f7fb378012b5dda` | `c15fe04ac14ace3a4cb3beefc78e645c0111d8e5f06b70da09f938068b77f893` | `3c98c43a44a664e3461597b98fa07f1a8fe8049550badb8861e6b5d29931520e` |
| `use-off-hand-pistol` | `a384cc229ac838ce3fc7da69e7e72fcb346fc99db7ff9f10e51bd85b3d58827b` | `3b0f34766c2c0bd2325c586f0da087714689059580fd63564a02a77a394338aa` | `cb860f69a13e665f80c5652ad49518fb11a194441985fd4c21ad71a097498bcc` |

## Final export compared with the owner preview (64 × 64, decoded pixels)

`exporter-vs-preview-64.png` shows each preview and each final export on parchment and on the dark UI color, plus the
alpha difference ×4, all at 2×.

| Key | Max alpha difference | Mean alpha difference | Pixels differing by more than 16 alpha | Max RGB difference (both alphas > 32) |
|---|---|---|---|---|
| `gun-twirling` | 9 | 0.60 | 0 | 29 |
| `quick-draw` | 9 | 0.53 | 0 | 25 |
| `amateur-gunslinger` | 8 | 0.56 | 0 | 26 |
| `extra-grit` | 7 | 0.63 | 0 | 28 |
| `use-off-hand-pistol` | 7 | 0.59 | 0 | 28 |

The differences are confined to the antialiased edges: bicubic versus Lanczos resampling. Silhouettes, ring geometry
and ink are unchanged at this size. This is a measurement, not a visual approval.

## Native check (s4o, owner UMM 0.33.0, disposable game copy)

Sessions `dual-pistols-icons` (no provider) and `dual-pistols-icons-provider` (Call of the Wild and Proper Flanking 2),
candidate commit 40c656a76:

- Installed `assets/icons/<key>.png` bytes equal the five final export hashes above in both sessions.
- All ten consumers carry `KMG_Icon_<key>` (64 x 64); the hidden marker has no sprite.
- The native feat list (Show All) draws the new icons on Gun Twirling, Extra Grit, Amateur Gunslinger and, without the
  provider, the KMG Quick Draw (Quick Draw mode FallbackPublished). With the provider (mode ProviderCanonical) the KMG
  fallback is not offered and Proper Flanking 2's Quick Draw keeps its own art: it has no sprite, so the game draws its
  placeholder.
- The Amateur Gunslinger Trade selection at Gunslinger 1 draws Keep Amateur Gunslinger and Trade for Extra Grit with
  their icons.
- The abilities palette draws Use Off-Hand Pistol (off and on) and Gun Twirling Feint; the toggle's tooltip renders;
  the Feinted effect shows on the portrait.

Stills: `evidence/dual-pistols/icons-r1/`.

## Still open

- Owner pixel approval of the five final exports listed above (HumanReview: NOT_PERFORMED_NONBLOCKING).
- The Amateur Gunslinger Trade parent's own row icon is set (sprite verified on the blueprint), but the level-up screen
  shows the parent as a selection header without a separate row; the character sheet was not captured.
