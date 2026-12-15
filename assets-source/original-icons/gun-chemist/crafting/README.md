# Crafting artwork · 15 December 2026

Howie's playtest packet supplies the four finished masters. The tool wallet and prompt here are shared by all four. The donor references are the unchanged gunsmith-kit and gunsmithing runtime images. No painting has owner approval through this integration.

The Basic and Paper briefs keep the matching donor images as references. The catalog requires other registered concept keys in confusedWith. The standalone lead and paper images are outside that list, so the comparisons there are the three other crafting actions.

The following is the original offline composition record (ImageMagick 7.1.1-43). For reconstruction use a disposable directory. Put this directory's craft-master.png and the existing assets/game/icons/lead-ball.png and paper-cartridge.png in Inputs. For the other two products use the production sources flare-cartridge.png and dragons-breath-cartridge.png from assets-source/original-icons/icon-overhaul-v2/production/sources with -640 appended to each stem. The final runtime bytes come from the repository's scoped production exporter, independently of this record.

```bash
#!/usr/bin/env bash
# Offline art assembly only. Use the game's production exporter for final installed PNGs.
# Proof build tested with ImageMagick 7.1.1-43 Q16. Run from any directory.
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p Masters Exports
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
magick Inputs/craft-master.png -filter Lanczos -resize 598x598 \
  -background none -gravity NorthWest -extent 640x640-16-28 +repage \
  -gravity NorthWest -strip "$scratch/kit.miff"
assemble_recipe() {
  local output=$1 source=$2 box=$3 scale=$4 x=$5 y=$6
  local input="Inputs/$source.png"
  if [[ "$source" == lead-ball ]]; then input="$scratch/lead.miff"; fi
  magick "$input" -crop "$box" +repage -filter Mitchell -resize "${scale}x${scale}" \
    -background none -gravity Center -extent "${scale}x${scale}" +repage "$scratch/badge.miff"
  magick "$scratch/kit.miff" -gravity NorthWest \
    \( "$scratch/badge.miff" -channel RGB -fill '#140b06' -colorize 100 +channel -channel A -blur 0x4 +channel \) \
    -geometry "+$((x-3))+$((y+6))" -compose Over -composite \
    "$scratch/badge.miff" -geometry "+$x+$y" -compose Over -composite \
    -depth 8 -strip -define png:exclude-chunks=date,time "PNG32:Masters/$output.png"
  magick "Masters/$output.png" -filter Catrom -resize 128x128 -depth 8 -strip \
    -define png:exclude-chunks=date,time "PNG32:Exports/$output.png"
}
# Remove the antique frame from the legacy lead pile. All other cuts remove transparent margins only.
# The legacy frame touches the tray. Clip just inside the tray lip to exclude its green matte.
magick Inputs/lead-ball.png \( -size 128x128 xc:none -fill white -draw \
  'polygon 12,62 36,42 37,18 92,18 94,47 115,62 115,91 99,101 76,115 52,111 44,111 29,102 12,92' \) \
  -compose DstIn -composite "$scratch/lead.miff"
assemble_recipe craft-basic-ammunition lead-ball 104x98+12+19 320 302 19
assemble_recipe craft-paper-cartridges paper-cartridge 111x87+8+19 337 286 4
assemble_recipe craft-flare-cartridges flare-cartridge-640 560x553+38+43 315 307 14
assemble_recipe craft-dragons-breath-cartridges dragons-breath-cartridge-640 564x564+38+38 306 314 20

```
