"""Prepare Kingmaker combat-emblem sources, local PNG exports, and review sheets.

Run with Python 3, Pillow, NumPy and SciPy. Input artwork is never modified.
The 64px PNGs use Pillow Lanczos. The game repository's production exporter
can produce different bytes and remains authoritative for release packaging.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps
from scipy import ndimage


BASE = Path(__file__).resolve().parent
INK = (166, 83, 63)
SIZE = 512
CENTER = SIZE / 2
RADIUS = 208
STROKE = 24
LANCZOS = Image.Resampling.LANCZOS
BACKGROUND = (237, 226, 202)
DARK = (42, 35, 31)
TYPE = (60, 48, 39)
SUBTLE = (102, 83, 66)
LINE = (189, 168, 138)
FONT_DIR = Path("/usr/share/fonts/opentype/urw-base35")

# Name, display name, proportional scale, optical offsets in source-canvas pixels.
ICONS = [
    ("gun-twirling", "Gun Twirling", 1.00, 0, 0),
    ("quick-draw", "Quick Draw", 1.00, 0, 0),
    ("amateur-gunslinger", "Amateur Gunslinger", 1.00, 0, 0),
    ("extra-grit", "Extra Grit", 1.00, 0, 0),
    ("use-off-hand-pistol", "Use Off-Hand Pistol", 1.00, 0, 0),
]


def subject_alpha(path):
    with Image.open(path) as source:
        original = np.array(source.convert("RGBA").getchannel("A"), dtype=np.uint8)
    if np.mean(original < 16) < 0.05:
        raise ValueError(f"{path.name} needs a transparent surround before normalization")
    # Suppress antialias noise outside the deliberate shapes. Keep disconnected
    # accents such as sparks, motion marks and the off-hand indicator.
    alpha = np.clip((original.astype(np.float32) - 32) * (255 / 180), 0, 255)
    alpha = np.rint(alpha).astype(np.uint8)
    components, count = ndimage.label(alpha > 0, structure=np.ones((3, 3), dtype=bool))
    if not count:
        raise ValueError(f"{path.name} has no usable opacity")
    sizes = np.bincount(components.ravel())
    keep = sizes >= max(4, np.count_nonzero(alpha) * 0.00015)
    keep[0] = False
    alpha[~keep[components]] = 0
    mask = Image.fromarray(alpha)
    bounds = mask.getbbox()
    if bounds is None:
        raise ValueError(f"{path.name} has no usable subject")
    return mask.crop(bounds)


def transform_subject(mask, scale_factor, shift_x, shift_y):
    alpha = np.asarray(mask)
    ys, xs = np.nonzero(alpha >= 16)
    weights = alpha[ys, xs].astype(np.float64)
    # Pixel-center coordinates, blending the shape's bounds and optical mass.
    pivot_x = 0.82 * mask.width / 2 + 0.18 * np.average(xs + 0.5, weights=weights)
    pivot_y = 0.82 * mask.height / 2 + 0.18 * np.average(ys + 0.5, weights=weights)
    x = xs + 0.5 - pivot_x
    y = ys + 0.5 - pivot_y
    dist = np.hypot(x, y)
    # The intended contour reaches radius 182; the last 0.1% of accent or
    # antialias pixels can use the extra 7px. The ring's inner radius is 196.
    scale = scale_factor * 182 / np.quantile(dist, 0.999)
    # Find the largest scale that also keeps every visible pixel inside 189,
    # including off-center placement. For each point solve |scaled p + d| <= r.
    d2 = x * x + y * y
    dot = x * shift_x + y * shift_y
    clearance = 189 ** 2 - shift_x ** 2 - shift_y ** 2
    possible = d2 > 0
    limits = clearance / (np.sqrt(dot[possible] ** 2 + d2[possible] * clearance) + dot[possible])
    scale = min(scale, float(np.min(limits)))
    w, h = max(1, round(mask.width * scale)), max(1, round(mask.height * scale))
    glyph = mask.resize((w, h), LANCZOS)
    stamp = Image.new("L", (SIZE, SIZE), 0)
    offset = (round(CENTER + shift_x - pivot_x * w / mask.width),
              round(CENTER + shift_y - pivot_y * h / mask.height))
    stamp.paste(glyph, offset)
    return stamp


def ring_mask():
    # Integrate the geometric stroke about its published centerline. Keeping
    # the surround and counters transparent avoids donor pixels entirely.
    axis = (np.arange(SIZE * 4, dtype=np.float32) + 0.5) / 4 - CENTER
    squared = axis[None, :] ** 2 + axis[:, None] ** 2
    stroke = (squared >= (RADIUS - STROKE / 2) ** 2) & (squared <= (RADIUS + STROKE / 2) ** 2)
    return np.asarray(Image.fromarray(np.uint8(stroke) * 255).resize((SIZE, SIZE), Image.Resampling.BOX))


def colored(mask):
    result = Image.new("RGBA", mask.size, INK + (0,))
    result.putalpha(mask)
    return result


def typeface(size, serif=False):
    name = "P052-Roman.otf" if serif else "NimbusSans-Regular.otf"
    fallback = "DejaVuSerif.ttf" if serif else "DejaVuSans.ttf"
    try:
        return ImageFont.truetype(str(FONT_DIR / name), size)
    except OSError:
        return ImageFont.truetype(fallback, size)


def parchment(size):
    # A quiet, procedural paper field for the review page only.
    width, height = size
    rng = np.random.default_rng(7814)
    field = Image.fromarray(np.uint8(rng.uniform(0, 255, (7, 12)))).resize(size, Image.Resampling.BICUBIC)
    paper = (np.array(BACKGROUND) + (np.asarray(field).astype(float)[:, :, None] - 128) / 66
             + rng.normal(0, 0.72, (height, width, 1)))
    return Image.fromarray(np.uint8(np.clip(paper, 0, 255))).convert("RGBA")


def paste_center(canvas, icon, x, y):
    canvas.alpha_composite(icon, (round(x - icon.width / 2), round(y - icon.height / 2)))


def review_sheet(sources, exports, path):
    sheet = parchment((1500, 490))
    draw = ImageDraw.Draw(sheet)
    draw.text((52, 38), "Dual pistols", font=typeface(56, serif=True), fill=TYPE, anchor="lt")
    draw.text((1448, 64), "Kingmaker  /  Feat and action icons", font=typeface(23), fill=SUBTLE, anchor="rm")
    draw.line((52, 110, 1448, 110), fill=LINE, width=2)
    for index, (key, label, *_) in enumerate(ICONS):
        x = 176 + 287 * index
        paste_center(sheet, sources[key].resize((216, 216), LANCZOS), x, 236)
        draw.text((x, 359), label, font=typeface(26, serif=True), fill=TYPE, anchor="mm")
        paste_center(sheet, exports[key], x, 424)
    sheet.convert("RGB").save(path, optimize=True)


def diagnostic_sheet(exports, path):
    width, height = 1440, 574
    sheet = Image.new("RGBA", (width, height), BACKGROUND + (255,))
    draw = ImageDraw.Draw(sheet)
    draw.text((38, 28), "Game-size checks", font=typeface(40, serif=True), fill=TYPE, anchor="lt")
    draw.text((width - 38, 53), "64, 48 and 32 px", font=typeface(19), fill=SUBTLE, anchor="rm")
    xs = [368 + 225 * i for i in range(len(ICONS))]
    for x, (_, label, *_) in zip(xs, ICONS):
        draw.text((x, 110), label, font=typeface(20), fill=TYPE, anchor="mm")
    rows = [
        ("Parchment", BACKGROUND, False),
        ("Dark", DARK, False),
        ("Parchment · grayscale", BACKGROUND, True),
        ("Dark · grayscale", DARK, True),
    ]
    for row, (label, bg, grayscale) in enumerate(rows):
        top = 138 + 106 * row
        background = (round(0.299 * bg[0] + 0.587 * bg[1] + 0.114 * bg[2]),) * 3 if grayscale else bg
        draw.rectangle((0, top, width, top + 106), fill=background)
        color = (236, 224, 203) if bg == DARK else TYPE
        draw.text((38, top + 53), label, font=typeface(18), fill=color, anchor="lm")
        for x, (key, *_) in zip(xs, ICONS):
            for px, dx in ((64, -52), (48, 18), (32, 74)):
                icon = exports[key] if px == 64 else resize_colored(exports[key], px)
                if grayscale:
                    gray = ImageOps.grayscale(icon).convert("RGBA")
                    gray.putalpha(icon.getchannel("A"))
                    icon = gray
                paste_center(sheet, icon, x + dx, top + 53)
    sheet.convert("RGB").save(path, optimize=True)


def resize_colored(image, size):
    return colored(image.getchannel("A").resize((size, size), LANCZOS))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, default=BASE / "originals")
    parser.add_argument("--output", type=Path, default=BASE / "pack")
    args = parser.parse_args()
    if args.input.resolve() == args.output.resolve() or args.input.resolve() in args.output.resolve().parents:
        parser.error("use an output directory outside the input tree")
    files = {key: args.input / f"{key}.png" for key, *_ in ICONS}
    missing = [str(path) for path in files.values() if not path.is_file()]
    if missing:
        parser.error("missing input artwork: " + ", ".join(missing))
    sources, exports = {}, {}
    ring = ring_mask()
    for key, _, scale, dx, dy in ICONS:
        glyph = transform_subject(subject_alpha(files[key]), scale, dx, dy)
        alpha = Image.fromarray(np.maximum(ring, np.asarray(glyph)))
        sources[key] = colored(alpha)
        exports[key] = resize_colored(sources[key], 64)
    out_src, out_export, out_review = (args.output / "sources/512", args.output / "exports/64", args.output / "review")
    for dest in (out_src, out_export, out_review):
        dest.mkdir(parents=True, exist_ok=True)
    for key, *_ in ICONS:
        sources[key].save(out_src / f"{key}.png", optimize=True)
        exports[key].save(out_export / f"{key}.png", optimize=True)
    review_sheet(sources, exports, out_review / "review-sheet.png")
    diagnostic_sheet(exports, out_review / "game-size-checks.png")
    print(f"Wrote five sources, five local exports and two review sheets to {args.output}")


if __name__ == "__main__":
    main()
