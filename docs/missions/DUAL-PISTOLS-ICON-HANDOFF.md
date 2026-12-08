# Icon handoff for PR 267

Five original combat emblems for the dual-pistols mission. The drawing, game-size PNG and source artwork for each concept are separate files. Start with `review/review-sheet.png`. `review/game-size-checks.png` displays the same art at 64, 48 and 32 pixels against parchment and dark UI colors, in color and grayscale.

## Artwork and assignments

| Icon key | Visual cue | Assign to |
|---|---|---|
| `gun-twirling` | A turning pistol and one curved sweep | Gun Twirling feat, its feint action and its visible Feinted effect |
| `quick-draw` | A sword leaving a scabbard | KMG fallback Quick Draw, for all eligible weapons |
| `amateur-gunslinger` | A single pistol and one grit spark | Amateur Gunslinger selection and Keep Amateur Gunslinger |
| `extra-grit` | A clenched fist and two grit sparks | Extra Grit feat, Amateur Gunslinger Trade parent selection and the exchange-for-Extra-Grit option |
| `use-off-hand-pistol` | A larger left-facing pistol above a small right-facing one | Use Off-Hand Pistol toggle |

`lineage.json` lists the ten exact blueprint symbols and GUIDs, the generating prompts, provider identity and hidden marker. Proper Flanking 2 keeps its canonical Quick Draw artwork. Existing deed choices and provider-owned feint effects keep their respective icons. The toggle's hidden selection marker has no sprite. The UI supplies the square frames and toggle state.

## Production files

- `originals/` holds the five independently generated transparent image masters.
- `sources/512/` holds the five 512 × 512 composed source PNGs. Each uses the approved Rapid Reload ring geometry and ink. The interiors are original. No reference pixels were sampled into these files.
- `exports/64/` holds the five transparent RGBA game-size candidate PNGs shown in the review sheets. These are local Lanczos exports. `SHA256SUMS` identifies the exact bytes in this package.
- `build.py` reproduces the normalized single-ink images and review sheets from the masters. From the extracted folder run `python build.py --input originals --output rebuilt` with Pillow, NumPy and SciPy. These are offline art tools. The mod needs no new runtime dependency.

## Claude integration

Use the PR's existing foreground worktree. Bring these in as a new candidate revision, keeping the prior unapproved sheet available for comparison. Follow `docs/ICON-ART-GUIDE.md` and the established `combat-emblem-64` path. Stage the five 512 px sources and their briefs under the existing production authority, export just these keys with the project's Windows exporter, and compare those five outputs with the supplied previews at actual size. Record the exact source and final export hashes. If the exporter changes the pixels, present the final exports for the owner's pixel approval.

Wire the accepted images to the ten consumers, follow the repository's existing `assets/game/icons` to installed `assets/icons` packaging and sprite cache, and verify the resulting installed bytes on the disposable build. Verify the player-facing feat list, Amateur trade parent and child choices, visible buff, feat tooltip and action bar. Check Quick Draw with the provider present and absent, and the off-hand toggle on and off. Capture native screenshots and run the focused catalog and package checks. The old candidate generator must never regenerate over this revision.

Source family and references used: the approved Rapid Reload pilot source and runtime export for color and ring weight, the negative Rapid Reload sample for the overly heavy arc, and the existing painted Quick Clear/Focused Aim actions to distinguish their art family. The branch's old five-candidate sheet provided the consumer and concept inventory. [Icon guide](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/49a65b3436cf4562213714dce7d97358d811354a/docs/ICON-ART-GUIDE.md) · [Reference index](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/49a65b3436cf4562213714dce7d97358d811354a/docs/art/ICON-REFERENCE-INDEX.md) · [Approved pilot](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/49a65b3436cf4562213714dce7d97358d811354a/reports/icon-overhaul/PILOT-APPROVAL.md)

Artwork status at handoff: offline candidate. Native UI review and owner approval of exact exports are pending. `CLAUDE-REVIEW.md` contains the gameplay review and instructions for continuing before round 3.
