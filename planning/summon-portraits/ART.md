# Artwork and export instructions

**Development review only.** These are newly generated paintings in the existing creature family. Owner acceptance is pending. Each of the 27 files under `assets-source/original-icons/expanded-summoning/edits/<key>/` is an individual, original 1,254 × 1,254 RGB PNG. Read its EDIT.md for the exact prompt, provenance and prior hashes. Keep all old sources intact. The four spider backups remain outside the repository by default.

## 1 · Review the subjects

The external `reference/Summon-Portrait-Review.pdf` compares the old center crop, new painting, proposed framing and a small preview. Pages 1–5 show new work, page 6 shows crop-only adjustments and page 7 shows existing native choice art. The PDF uses reduced previews. Use the raw files under `edits/` for export. The project owns the production 128 px squares in `assets/game/icons/expanded-summoning/`. The external `reference/current/` directory holds the 145 original creature squares, including 11 native choices and withheld Stirge. Its images are for comparison.

| Review together | What should be recognizable at small size |
|---|---|
| Tiger, Owlbear, Ape, Dire Ape, Dire Crocodile, Girallon | Tiger has no saber teeth. Keep Smilodon (`dire-tiger`) intact. Distinguish the two apes and the white four-armed Girallon. Check the long jaw against the left edge. |
| Fire Beetle, Giant Stag Beetle, Giant Ant Worker, Soldier and Drone, Giant Crab, Giant Scorpion | Separate the ants by leaf, mandibles and wings. Check the arched tail and beetle shapes in grayscale. |
| Dust, Ice, Magma, Ooze, Salt and Steam Mephits | Compare the six new faces against the existing Air, Earth, Fire and Water paintings. Distinguish Ice, Steam and Salt by shape as well as color. |
| Shadow Mastiff, Xill, Vrock, Glabrezu, Nalfeshnee | Check the dark dog's eyes, the vulture beak and the multi-armed silhouettes. The Nalfeshnee bust shows two clear claws per hand where the prompt called for three. Check the full art and truncated limbs against the intended appearance. |
| Shambling Mound, Giant Flytrap, Purple Worm | Separate the mound's head and foliage, the flytrap's hinged jaws and the worm's circular mouth. |
| Optional Giant Crab Spider, Giant Black Widow, Ogre Spider, Giant Tarantula | These are spare paintings. Preserve the provider unless evidence supports an isolated repair. |

## 2 · Export the shared creature art

The proposed candidate updates the 27 procedural squares, so the initiative portrait and that creature's own choice icon stay consistent. Limit the menu impact to those creatures. Retain their quantities, symbols, parent icons and alignment behavior. Keep the original paintings, prompts, recipes and prior edit history. Do not edit packaged copies by hand.

- Check the 27 original `sources/<key>.png` hashes against `data/baseline.json` before export. A sparse checkout can omit the large archives. Materialize needed originals from the matching repository revision. Do not reconstruct a source from a 128 px export.
- Add the entries in `data/edited-sources.txt` inside the existing `$editedSources` table in `tools/New-ExpandedSummoningIcons.ps1`. Retain Dire Rat, Horse, Pony and Cyclops. Use its 128 × 128 RGBA export path and preserve provenance for both the original and the selected edit. Make the generator's description accurate.
- Fix Nalfeshnee coverage in the exporter or regenerate from current active symbols if the function already resolves them. Its old source manifest row has no consumers. It must include exactly `KMG.Summoning.Unit.Nalfeshnee` and `KMG.Summoning.Ability.SM.Tier9.Nalfeshnee.One` on this baseline. Repair the source of omissions. This defect alone does not prove a tracker failure.
- Check the actual power of the validation paths. At baseline, `-VerifyOnly` compares runtime count and SHA values, while `tools/validate_icon_catalog.py` can accept an empty symbol list by iterating what is present. Compare required versus actual consumers in both directions using the active ledger, while preserving explicit extra action and type consumers and excluding unrelated adapters. Reject absent, duplicated, stale and wrong-key rows. Keep the reusable check independent of the frozen packet.

Run from the assigned Windows worktree root in PowerShell, after the source and generator changes. Each command must succeed before relying on its output.

```powershell
$plan = 'planning/summon-portraits'
$keys = @(Import-Csv "$plan/data/creatures.csv" | Where-Object { $_.decision -eq 'repaint' } | ForEach-Object { $_.key })
if ($keys.Count -ne 27) { throw 'Inspect the repaint list before exporting' }
.\tools\New-ExpandedSummoningIcons.ps1 -OnlyKeys $keys
```

Inspect the output before updating any pins. Use real output bytes and the actual LF-serialized authoring manifest. Both `assets-source/original-icons/expanded-summoning/icon-manifest.json` and `assets/game/icons/expanded-summoning/icon-manifest.json` must retain 148 unique keys. Keep the other **121 production PNGs** byte-identical, including Remove Stirge, Trumpet Blast and Lullaby. Verify the selected export twice for stability on the same platform.

In `assets-source/original-icons/icon-catalog.json`, update the delegated authoring manifest SHA-256. The following 11 repaint keys also have protected production PNG hashes. Review these specific old/new pairs and update their hashes and descriptions for the proposed development revision only. Preserve every guard, assignment and unrelated pin. Record the previous hashes and pending owner acceptance. Do not automatically bless whatever changed on disk.

```text
dust-mephit   giant-flytrap   ice-mephit     magma-mephit
ooze-mephit   owlbear         purple-worm    salt-mephit
shambling-mound               steam-mephit   tiger
```

Validate from the same root. The exporter needs all source files for full verification. Document any missing prerequisites. The static packet checker is narrower and reports skipped archives. Check the development package's installed art paths and hashes separately.

```powershell
.\tools\New-ExpandedSummoningIcons.ps1 -VerifyOnly
python .\tools\validate_icon_catalog.py --root .
python .\planning\summon-portraits\check_portraits.py --repo . --phase candidate
```

## 3 · Frame the portrait independently of the square

Apply `suggested_x` in `creatures.csv` by stable creature key. For 128 px textures, use a 98 × 128 rectangle at y = 0 with default x = 15. Legal x is 0 through 30 inclusive. The six existing paintings below change framing only. Fourteen new paintings also have noncentral recommendations in the CSV. All other proposed positions are centered.

| Existing key | x | Feature to protect |
|---|---:|---|
| dire-rat | 28 | Nose on the right |
| crocodile | 4 | Jaw on the left |
| bulette | 25 | Jaw on the right |
| monitor-lizard | 3 | Tongue |
| pteranodon | 7 | Beak |
| deinonychus | 23 | Snout |

Keep the generic `CropRect(size)` aspect and validation contract. Add a tested per-key path and move calculation inside the creation loop. Preserve neutral behavior for unlisted keys and other sizes. Use the existing sprite pivot, scale, texture identity and consistent portrait slots. Retain one private portrait per owned key. Verify cache reuse cannot carry a previous key's framing or stale texture. Do not alter the square PNGs to achieve a crop.

Treat these x values as starting positions. Prefer visible eyes, snout and identifying anatomy in actual UI masks. Make justified refinements in the production policy and note deltas from the frozen proposal. Review actual RGBA exports at square size, at 98 × 128, at 49 × 64 and at the captured UI scale with overlays. Inspect in grayscale. Flag residual anatomy or composition issues individually. Keep an unresolved image out of an approved release and identify it expressly in the handoff.
