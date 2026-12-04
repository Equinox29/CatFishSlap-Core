"""Render the CatFishSlap V2 UI sprites with Pillow at 4x resolution."""

from math import cos, pi, sin
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw


SCALE = 4
OUT = Path(__file__).resolve().parents[2] / "Assets" / "Art" / "UI" / "V2"
CLEAR = (0, 0, 0, 0)
DEEP = "#0b2536"
NAVY = "#123a52"
WOOD = "#8a4a22"
DARK = "#4a2410"
LIGHT = "#b9733a"
AMBER = "#e29a3c"
GOLD = "#f6cf75"
TEAL = "#26c9c2"
CORAL = "#d9573f"
CREAM = "#fff0c4"


def inset(box, amount):
    left, top, right, bottom = box
    return left + amount, top + amount, right - amount, bottom - amount


def shaded(base, tint, opacity):
    return tuple(round(channel * (1 - opacity) + tint * opacity)
                 for channel in ImageColor.getrgb(base))


def pixels(box):
    left, top, right, bottom = (round(value * SCALE) for value in box)
    return left, top, right - 1, bottom - 1


def rectangle(draw, box, color):
    draw.rectangle(pixels(box), fill=color)


def rounded(draw, box, radius, color):
    draw.rounded_rectangle(pixels(box), round(radius * SCALE), fill=color)


def ellipse(draw, box, color):
    draw.ellipse(pixels(box), fill=color)


def polygon(draw, points, color):
    draw.polygon([(round(x * SCALE), round(y * SCALE)) for x, y in points], fill=color)


def clipped(draw, box, cut, color):
    left, top, right, bottom = box
    r, b = right - 1 / SCALE, bottom - 1 / SCALE
    polygon(draw, [(left + cut, top), (r - cut, top), (r, top + cut), (r, b - cut),
                   (r - cut, b), (left + cut, b), (left, b - cut), (left, top + cut)], color)


def nail(draw, x, y, radius=5):
    box = x - radius, y - radius, x + radius, y + radius
    ellipse(draw, box, DARK)
    ellipse(draw, inset(box, 1.5), AMBER)
    ellipse(draw, (x - radius + 2, y - radius + 2, x + radius - 2, y), GOLD)


def corner_nails(draw, box, radius):
    left, top, right, bottom = box
    for x in (left, right):
        for y in (top, bottom):
            nail(draw, x, y, radius)


def plank(draw, box, cut):
    left, top, right, bottom = box
    clipped(draw, box, cut, DARK)
    clipped(draw, inset(box, 3), cut - 1, WOOD)
    rectangle(draw, (left + cut, top + 3, right - cut, top + 7), LIGHT)


def lined_inset(draw, box, cut, trim):
    left, top, right, bottom = box
    clipped(draw, box, cut, DARK)
    clipped(draw, inset(box, 2), cut - 1, trim)
    well = inset(box, 5)
    clipped(draw, well, max(1, cut - 3), DEEP)
    clipped(draw, (left + 7, top + 10, right - 7, bottom - 7), max(1, cut - 5), NAVY)


def plaque(draw, size, margin, band, cut, rivet):
    width, height = size
    outer = margin, margin, width - margin, height - margin
    plank(draw, outer, cut)
    lined_inset(draw, inset(outer, band), max(5, cut - band // 2), AMBER)
    offset = margin + band // 2 + 1
    corner_nails(draw, (offset, offset, width - offset, height - offset), rivet)


def stat_panel(draw, size):
    plaque(draw, size, margin=8, band=23, cut=15, rivet=5)


def direction_tile(draw, size):
    plaque(draw, size, margin=6, band=23, cut=13, rivet=4.5)


def settings_panel(draw, size):
    plaque(draw, size, margin=8, band=31, cut=19, rivet=6)


def portrait(draw, size):
    width, height = size
    box = 8, 8, width - 8, height - 8
    ellipse(draw, box, DARK)
    ellipse(draw, inset(box, 3), WOOD)
    ellipse(draw, (14, 12, width - 14, height - 20), LIGHT)
    ellipse(draw, inset(box, 16), DARK)
    ellipse(draw, inset(box, 19), AMBER)
    ellipse(draw, (29, 28, width - 29, height - 35), GOLD)
    ellipse(draw, inset(box, 24), DARK)
    ellipse(draw, inset(box, 27), CLEAR)
    for x, y in ((128, 17), (17, 128), (239, 128), (128, 239)):
        nail(draw, x, y, 4.5)


def bezier(start, control_a, control_b, end):
    for index in range(1, 25):
        t = index / 24
        s = 1 - t
        yield tuple(s**3 * a + 3 * s**2 * t * b + 3 * s * t**2 * c + t**3 * d
                    for a, b, c, d in zip(start, control_a, control_b, end))


def heart_shape(draw, box, color):
    start = (64, 28)
    left_half = [start, *bezier(start, (46, 3), (10, 9), (10, 39)),
                 *bezier((10, 39), (10, 63), (44, 96), (64, 111))]
    shape = left_half + [(128 - x, y) for x, y in reversed(left_half[1:-1])]
    left, top, right, bottom = box
    polygon(draw, [(left + x * (right - left) / 128, top + y * (bottom - top) / 128)
                   for x, y in shape], color)


def heart_full(draw, _size):
    heart_shape(draw, (0, 2, 128, 130), DARK)
    heart_shape(draw, (4, 5, 124, 129), CORAL)
    # A single two-tone shadow follows the point without outlining the lobes.
    point = [(23, 62), *bezier((23, 62), (41, 83), (55, 91), (64, 98)),
             *bezier((64, 98), (73, 91), (87, 83), (105, 62)),
             *bezier((105, 62), (94, 83), (78, 98), (64, 108)),
             *bezier((64, 108), (50, 98), (34, 83), (23, 62))]
    polygon(draw, point, shaded(CORAL, 0, 0.16))
    highlight = [(25, 36), *bezier((25, 36), (27, 26), (37, 22), (45, 26)),
                 *bezier((45, 26), (46, 28), (45, 30), (42, 30)),
                 *bezier((42, 30), (35, 31), (31, 34), (30, 39)),
                 *bezier((30, 39), (26, 42), (23, 40), (25, 36))]
    polygon(draw, highlight, CREAM)


def heart_empty(draw, _size):
    heart_shape(draw, (0, 2, 128, 130), DEEP)
    heart_shape(draw, (4, 5, 124, 129), NAVY)


def threshold(draw, size):
    width, height = size
    # The shoulders and all cap details live above the upper slice line.
    for offset, color in ((0, DARK), (3, WOOD)):
        left, right = 8 + offset, width - 8 - offset - 1 / SCALE
        shoulder = 10
        top, bottom = 8 + offset, height - 8 - offset - 1 / SCALE
        polygon(draw, [(left + 13, top), (right - 13, top), (right, top + 13),
                       (right, 65 - offset), (right - shoulder, 75 - offset),
                       (right - shoulder, bottom - 13), (right - shoulder - 13, bottom),
                       (left + shoulder + 13, bottom), (left + shoulder, bottom - 13),
                       (left + shoulder, 75 - offset), (left, 65 - offset),
                       (left, top + 13)], color)
    rectangle(draw, (22, 11, width - 22, 16), LIGHT)
    rectangle(draw, (12, 59, width - 12, 62), DARK)
    rectangle(draw, (12, 62, width - 12, 65), LIGHT)
    lined_inset(draw, (36, 28, width - 36, height - 28), 10, GOLD)
    # Short diagonal turns at the ends of the rope, clear of the stretch regions.
    for y in (44, 49, 54, height - 47, height - 42, height - 37):
        strand = [(38, y), (40.75, y + 1.75), (40.75, y + 3.5), (38, y + 1.75)]
        polygon(draw, strand, AMBER)
        polygon(draw, [(width - x - 1 / SCALE, py) for x, py in strand], AMBER)
    corner_nails(draw, (27, 32, width - 27, height - 20), 4.5)


def gauge(draw, size):
    width, height = size
    rounded(draw, (14, 25, width - 14, height - 25), 11, DARK)
    rectangle(draw, (17, 44, width - 17, height - 44), WOOD)
    rectangle(draw, (22, 48, width - 22, height - 48), AMBER)
    rectangle(draw, (25, 48, width - 25, height - 48), GOLD)
    rectangle(draw, (31, 48, width - 31, height - 48), DARK)
    for top in (7, height - 59):
        cap = 7, top, width - 7, top + 52
        rounded(draw, cap, 17, DARK)
        rounded(draw, inset(cap, 3), 14, AMBER)
        rounded(draw, (15, top + 8, width - 15, top + 15), 3.5, GOLD)
        rounded(draw, (14, top + 37, width - 14, top + 46), 4, LIGHT)
        nail(draw, 24, top + 25, 4)
        nail(draw, width - 24, top + 25, 4)
    window = 34, 59, width - 34, height - 59
    rectangle(draw, window, CLEAR)
    for fifth in range(1, 5):
        y = 59 + (height - 118) * fifth / 5
        rectangle(draw, (width - 48, y - 1.5, width - 30, y + 1.5), DARK)
        rectangle(draw, (width - 47, y - 1, width - 33, y + 1), GOLD)


def rope_wrap(draw, width, height, x, margin, turns, step):
    # The opposite end mirrors the slant of the rope.
    top, bottom = margin + 6, height - margin - 6
    for mirror in (False, True):
        for turn in range(turns):
            start = x + turn * step
            wrap_edge = [(start, top), (start + 4, top + 12),
                         (start + 4, bottom - 12), (start + 8, bottom)]
            wrap = wrap_edge + [(px + 7, py) for px, py in reversed(wrap_edge)]
            stripe_edge = [(start + 2, top + 2), (start + 5.5, top + 12),
                           (start + 5.5, bottom - 12), (start + 9, bottom - 2)]
            stripe = stripe_edge + [(px + 3, py) for px, py in reversed(stripe_edge)]
            for points, color in ((wrap, DARK), (stripe, GOLD)):
                polygon(draw, [(width - px if mirror else px, py) for px, py in points], color)


def banner(draw, size, *, margin, end, band, cut, turns):
    width, height = size
    plank(draw, (margin, margin, width - margin, height - margin), cut)
    lined_inset(draw, (end, margin + band, width - end, height - margin - band), cut, AMBER)
    rope_wrap(draw, width, height, end - 21 - (turns - 1) * 9, margin, turns, 9)
    corner_nails(draw, (end - 48 if turns == 3 else end - 39, margin + 24,
                        width - end + (48 if turns == 3 else 39), height - margin - 24), 4.5)


def notice_banner(draw, size):
    banner(draw, size, margin=8, end=80, band=20, cut=14, turns=3)


def notice_small(draw, size):
    banner(draw, size, margin=6, end=62, band=15, cut=11, turns=2)


def button(size, draw, face, lift):
    width, height = size
    outer = 8, 8, width - 8, height - 8
    rounded(draw, outer, 22, DARK)
    rounded(draw, inset(outer, 3), 19, WOOD)
    top_face = 11, 11, width - 11, height - 24
    rounded(draw, top_face, 19, DARK)
    surface = inset(top_face, 3)
    rounded(draw, surface, 16, face)
    left, top, right, bottom = surface
    rounded(draw, (left + 11, top + 5, right - 11, top + 10), 2.5, lift)
    # A straight end-grain line finishes the visible lower edge.
    rectangle(draw, (31, bottom + 10, width - 31, bottom + 13), LIGHT)


def action(draw, size):
    button(size, draw, TEAL, shaded(TEAL, 255, 0.26))


def danger(draw, size):
    button(size, draw, CORAL, shaded(CORAL, 255, 0.26))


def wood_button(draw, size):
    button(size, draw, WOOD, LIGHT)


def gear(draw, size):
    center = size[0] / 2
    profile = [(-22.5, 43), (-14, 43), (-10, 54), (10, 54), (14, 43), (22.5, 43)]
    points = []
    for tooth in range(8):
        for angle, radius in profile:
            direction = (tooth * 45 + angle) * pi / 180
            points.append((center + cos(direction) * radius, center + sin(direction) * radius))
    mask = Image.new("1", (size[0] * SCALE, size[1] * SCALE))
    polygon(ImageDraw.Draw(mask), points, 1)
    draw.bitmap((0, 0), mask, fill=CREAM)
    draw.bitmap((0, 75 * SCALE), mask.crop((0, 75 * SCALE, mask.width, mask.height)), fill=GOLD)
    draw.line([(round(x * SCALE), round(y * SCALE)) for x, y in points + points[:1]],
              fill=DARK, width=3 * SCALE, joint="curve")
    ellipse(draw, (45, 45, 83, 83), DARK)
    ellipse(draw, (48, 48, 80, 80), CLEAR)


def slider_track(draw, size):
    width, height = size
    rounded(draw, (4, 4, width - 4, height - 4), 20, DEEP)
    rounded(draw, (6, 6, width - 6, height - 6), 18, AMBER)
    rounded(draw, (9, 9, width - 9, height - 9), 15, DEEP)
    rounded(draw, (11, 14, width - 11, height - 11), 11.5, NAVY)


def slider_fill(draw, size):
    width, height = size
    rounded(draw, (9, 9, width - 9, height - 9), 15, DEEP)
    rounded(draw, (11, 11, width - 11, height - 11), 13, TEAL)
    rounded(draw, (19, 15, width - 19, 19), 2, shaded(TEAL, 255, 0.25))


def slider_knob(draw, _size):
    ellipse(draw, (7, 7, 89, 89), DARK)
    ellipse(draw, (10, 10, 86, 86), AMBER)
    ellipse(draw, (11, 10, 85, 78), GOLD)
    rounded(draw, (31, 21, 65, 26), 2.5, CREAM)


def card_rim(draw, size):
    width, height = size
    outer = 8, 8, width - 8, height - 8
    rounded(draw, outer, 22, "#969696")
    rounded(draw, inset(outer, 2), 20, "#b7b7b7")
    rounded(draw, (10, 10, width - 10, height - 15), 20, "#e0e0e0")
    rounded(draw, inset(outer, 6), 16, "#c9c9c9")
    rounded(draw, inset(outer, 12), 10, "#969696")
    rounded(draw, inset(outer, 14), 8, CLEAR)


# Borders are source pixels in Unity's left, bottom, right, top order.
ASSETS = (
    ("StatPanel", (960, 320), (52, 52, 52, 52), stat_panel),
    ("PortraitFrame", (256, 256), None, portrait),
    ("HeartFull", (128, 128), None, heart_full),
    ("HeartEmpty", (128, 128), None, heart_empty),
    ("ThresholdPanel", (512, 960), (58, 53, 58, 83), threshold),
    ("GaugeTube", (192, 768), (53, 69, 53, 69), gauge),
    ("NoticeBanner", (1024, 240), (107, 48, 107, 48), notice_banner),
    ("NoticeSmall", (640, 144), (83, 39, 83, 39), notice_small),
    ("ActionButton", (640, 200), (39, 48, 39, 31), action),
    ("DangerButton", (640, 200), (39, 48, 39, 31), danger),
    ("WoodButton", (640, 200), (39, 48, 39, 31), wood_button),
    ("DirectionTile", (256, 256), (46, 46, 46, 46), direction_tile),
    ("SettingsGear", (128, 128), None, gear),
    ("SettingsPanel", (800, 600), (62, 62, 62, 62), settings_panel),
    ("SliderTrack", (512, 48), (26, 0, 26, 0), slider_track),
    ("SliderFill", (512, 48), (26, 0, 26, 0), slider_fill),
    ("SliderKnob", (96, 96), None, slider_knob),
    ("CardRim", (256, 368), (36, 36, 36, 36), card_rim),
)


def render(size, paint):
    canvas = Image.new("RGBA", (size[0] * SCALE, size[1] * SCALE), CLEAR)
    paint(ImageDraw.Draw(canvas), size)
    return canvas.resize(size, Image.Resampling.BOX)


def verify(path, size, border):
    with Image.open(path) as sprite:
        if (sprite.format, sprite.mode, sprite.size) != ("PNG", "RGBA", size):
            raise ValueError(f"Unexpected format or size: {path.name}")
        width, height = size
        alpha = sprite.getchannel("A")
        left, top, right, bottom = alpha.getbbox()
        if not (left > 0 and top > 0 and right < width and bottom < height):
            raise ValueError(f"Missing transparent outer margin: {path.name}")
        if path.stem in {"PortraitFrame", "GaugeTube", "CardRim"}:
            cx, cy = width // 2, height // 2
            if alpha.crop((cx - 12, cy - 12, cx + 12, cy + 12)).getbbox():
                raise ValueError(f"Opaque pixels in centre opening: {path.name}")
        if border:
            left, bottom, right, top = border
            x1, y1 = width - right, height - bottom
            strip = sprite.crop((left, 0, x1, height))
            column = strip.crop((0, 0, 1, height))
            if strip.tobytes() != column.resize(strip.size, Image.Resampling.NEAREST).tobytes():
                raise ValueError(f"Artwork crosses the horizontal slice: {path.name}")
            if top and bottom and path.stem != "GaugeTube":
                strip = sprite.crop((0, top, width, y1))
                row = strip.crop((0, 0, width, 1))
                if strip.tobytes() != row.resize(strip.size, Image.Resampling.NEAREST).tobytes():
                    raise ValueError(f"Artwork crosses the vertical slice: {path.name}")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    entries = [
        "CatFishSlap V2 UI sprites",
        "",
        "All PNGs are RGBA. Borders are in Unity order (left, bottom, right, top),",
        "measured in source pixels from the texture edges, including transparent padding.",
        "Use a Full Rect sprite mesh for sliced images. A dash means no slicing.",
        "",
        f"{'File':<23} {'Size (px)':<13} Border (px)",
    ]
    for name, size, border, paint in ASSETS:
        path = OUT / f"{name}.png"
        render(size, paint).save(path, optimize=True)
        verify(path, size, border)
        width, height = size
        entries.append(f"{path.name:<23} {f'{width} x {height}':<13} {border or '-'}")
    entries.extend((
        "README.txt              -             -",
        "",
        "GaugeTube has four ticks at fifths of the source window. Vertical slicing",
        "scales the ticks with the side rail. CardRim's 14 px neutral ring can be tinted.",
    ))
    (OUT / "README.txt").write_text("\n".join(entries) + "\n", encoding="utf-8")
    print(f"Generated and verified {len(ASSETS)} RGBA sprites in {OUT}")


if __name__ == "__main__":
    main()
