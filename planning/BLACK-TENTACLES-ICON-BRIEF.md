# Black Tentacles: icon production brief

**Status: open.** No approved painting tool or artist was available to the development session, and `docs/ICON-ART-GUIDE.md` does not allow
procedural art to replace a painting silently. Every Black Tentacles icon is still the game's Entangle icon. **The spell must not be
released with it.**

## What is needed

Six paintings, 1254 x 1254 or larger, square, RGB, no frame, no text and no counters. Each is exported to 128 x 128 (`project-painted-128`)
and must read at 64, 48 and 32 pixels and in grayscale. The game draws the frame and any active or disabled state.

| Key | Used by | Subject and silhouette | Must not be confused with |
|---|---|---|---|
| `black-tentacles` | The spell, and the caster's "still out" status | Three black tentacles rising from dark ground and hooking inward at different heights, the tallest in the middle. Seen low, from the front | Entangle (vines), Summon Monster, Web |
| `held-by-black-tentacles` | The status on a held creature | Two booted legs wrapped tightly by a thick coil, up to the thigh. No face | Entangled, Grappled, Paralyzed |
| `break-free` | The paid escape | A leg or fist tearing loose upward, a coil snapping open under it, one warm burst of light | Any attack, Haste, Expeditious Retreat |
| `keep-breaking-free` | The real-time switch | The same burst, held inside one circular arrow | `break-free` at 32 pixels: the circle must carry it |
| `dismiss-black-tentacles` | The caster's dismissal | Tentacle tips sinking into a dark round pit with a thin violet rim; everything moves down | The spell itself: here the pit leads, not the tentacles |
| `scroll-of-black-tentacles` | The scroll item | The approved spell painting inside the project's existing parchment shell (`tools/icon-art/Compose-MagicCircleScrollIcons.ps1` shows the method) | Other scrolls |

`Difficult Terrain` and the hidden marker of the switch may share the spell's and the switch's art; they are not choices of their own.

## Look

Near-black skin with a blue-violet sheen on the lit edges and one row of pale mauve suckers on the inside of the curl, as in the game's
footage (`docs/evidence/black-tentacles/first-proof.webm`). Painted, not rendered: visible brushwork, one key light, a darker and simpler
background than the subject. Violet belongs to the spell. Warm light belongs only to the two escape icons, so that escaping and being
caught differ even without color, by direction: the spell hooks inward, the hold closes around, the escape opens upward, the dismissal sinks.

Prompt for the first painting, to adapt for the others: *"Painted fantasy role-playing game spell icon, square. Three thick black octopus-like
tentacles burst from dark cracked ground and hook inward, the middle one tallest, pale mauve suckers on the inner curve, blue-violet rim
light on wet near-black skin, deep violet haze behind, strong simple silhouette, visible brushwork, dramatic single light from upper left. No
text, no border, no people."*

## Layout sketches

`docs/evidence/black-tentacles/icon-sketches/` holds four quick renders made from this project's own tentacle shape. They show placement and
direction only. They are **not** candidates: the figures are crude and the surfaces look like plastic. The first, `spell.png`, has the
silhouette to keep.

## After the paintings exist

1. The owner approves the exact images. Keep each original byte for byte with its prompt and tool.
2. Export with the production exporter, and add the concepts, consumers and hashes to `icon-catalog.json`.
3. Replace `StandInIconSpell` in `BlackTentaclesBlueprints.cs` with the exact owned keys.
4. Rebuild, then look at the action bar, spellbook, status bar, inventory and tooltips in the game.
