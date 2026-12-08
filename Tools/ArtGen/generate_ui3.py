#!/usr/bin/env python3
"""Prismbloom 3D-era UI kit.

Supersampled, anti-aliased 9-slice panels, buttons, icons and stars for the
modernized interface. Kept separate from the pixel-art generator so the legacy
2D presentation keeps its assets.

    python Tools/ArtGen/generate_ui3.py
"""
from __future__ import annotations

import argparse
import math
import os

from PIL import Image, ImageDraw

SS = 4  # supersampling factor

PLUM = (42, 27, 61, 235)
PLUM_LIGHT = (58, 38, 82, 240)
PLUM_DEEP = (26, 16, 38, 245)
BORDER = (132, 104, 160, 255)
BORDER_SOFT = (110, 86, 138, 200)
CREAM = (255, 246, 232, 255)
CORAL = (242, 139, 130, 255)
CORAL_DARK = (214, 112, 108, 255)
MINT = (143, 217, 196, 255)
GOLD = (245, 217, 139, 255)
PINK = (255, 121, 208, 255)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def down(img, w, h):
    return img.resize((w, h), Image.LANCZOS)


def panel(w=96, h=96, radius=26, fill=PLUM, border=BORDER, border_px=2, top_highlight=True):
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    r = radius * SS
    d.rounded_rectangle([0, 0, w * SS - 1, h * SS - 1], radius=r, fill=fill, outline=border, width=border_px * SS)
    if top_highlight:
        d.rounded_rectangle([border_px * SS, border_px * SS, w * SS - border_px * SS - 1, h * SS // 2],
                            radius=r - border_px * SS, outline=(255, 255, 255, 34), width=SS)
    return down(img, w, h)


def button(fill, border, pressed=False):
    w = h = 96
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    r = 24 * SS
    d.rounded_rectangle([0, 0, w * SS - 1, h * SS - 1], radius=r, fill=fill, outline=border, width=2 * SS)
    # soft top sheen
    sheen = (255, 255, 255, 26 if not pressed else 10)
    d.rounded_rectangle([3 * SS, 3 * SS, w * SS - 3 * SS, h * SS // 2], radius=r - 3 * SS, fill=sheen)
    return down(img, w, h)


def icon(name, size=32):
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = size / 2
    lw = 2 * SS
    col = CREAM

    def line(a, b, color=col, width=lw):
        d.line([a[0] * SS, a[1] * SS, b[0] * SS, b[1] * SS], fill=color, width=width)

    def circle(cx, cy, r, color=col, width=lw):
        d.ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], outline=color, width=width)

    if name == "pause":
        d.rounded_rectangle([10 * SS, 8 * SS, 13 * SS, 24 * SS], radius=SS, fill=col)
        d.rounded_rectangle([19 * SS, 8 * SS, 22 * SS, 24 * SS], radius=SS, fill=col)
    elif name == "play":
        d.polygon([(10 * SS, 7 * SS), (25 * SS, 16 * SS), (10 * SS, 25 * SS)], fill=col)
    elif name == "back":
        line((19, 8), (10, 16))
        line((10, 16), (19, 24))
    elif name == "next":
        line((13, 8), (22, 16))
        line((22, 16), (13, 24))
    elif name == "reset":
        d.arc([7 * SS, 7 * SS, 25 * SS, 25 * SS], 40, 320, fill=col, width=lw)
        d.polygon([(23 * SS, 5 * SS), (27 * SS, 12 * SS), (18 * SS, 12 * SS)], fill=col)
    elif name == "sound_on":
        d.polygon([(6 * SS, 13 * SS), (11 * SS, 13 * SS), (17 * SS, 7 * SS), (17 * SS, 25 * SS), (11 * SS, 19 * SS), (6 * SS, 19 * SS)], fill=col)
        d.arc([14 * SS, 9 * SS, 24 * SS, 23 * SS], -55, 55, fill=col, width=lw)
        d.arc([17 * SS, 5 * SS, 29 * SS, 27 * SS], -50, 50, fill=col, width=lw)
    elif name == "sound_off":
        d.polygon([(6 * SS, 13 * SS), (11 * SS, 13 * SS), (17 * SS, 7 * SS), (17 * SS, 25 * SS), (11 * SS, 19 * SS), (6 * SS, 19 * SS)], fill=col)
        line((20, 11), (27, 21), color=(255, 121, 208, 255))
        line((27, 11), (20, 21), color=(255, 121, 208, 255))
    elif name == "close":
        line((10, 10), (22, 22))
        line((22, 10), (10, 22))
    elif name == "filter":
        circle(c, c, 10)
        line((c - 7, c), (c + 7, c), color=MINT)
    return down(img, size, size)


def star(size=32, filled=True):
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = size / 2
    pts = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        r = (c - 1) if i % 2 == 0 else (c - 1) * 0.45
        pts.append(((c + math.cos(ang) * r) * SS, (c + math.sin(ang) * r) * SS))
    if filled:
        d.polygon(pts, fill=GOLD, outline=(150, 100, 40, 255))
        d.line([(c * SS, 4 * SS), (c * SS, (size - 4) * SS)], fill=(255, 250, 220, 255), width=SS)
    else:
        d.polygon(pts, outline=(120, 96, 150, 255), width=SS)
    return down(img, size, size)


def glow(size=64):
    img = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    c = (size * SS - 1) / 2
    for y in range(size * SS):
        for x in range(size * SS):
            dist = math.hypot(x - c, y - c) / c
            a = max(0, int(110 * (1 - dist) ** 2))
            if a:
                img.putpixel((x, y), (255, 210, 245, a))
    return down(img, size, size)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join("Assets", "Resources", "Art"))
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)

    sprites = {
        "ui3_panel": panel(96, 96, 26, PLUM, BORDER),
        "ui3_panel_soft": panel(96, 96, 26, (42, 27, 61, 190), BORDER_SOFT),
        "ui3_panel_deep": panel(96, 96, 26, PLUM_DEEP, BORDER_SOFT),
        "ui3_card": panel(96, 96, 22, PLUM_LIGHT, BORDER),
        "ui3_card_dim": panel(96, 96, 22, (38, 25, 54, 220), BORDER_SOFT),
        "ui3_button": button(CORAL, (255, 190, 180, 255)),
        "ui3_button_down": button(CORAL_DARK, (220, 150, 150, 255), True),
        "ui3_button_mint": button(MINT, (210, 255, 240, 255)),
        "ui3_button_ghost": panel(96, 96, 24, (0, 0, 0, 0), BORDER_SOFT, 2, False),
        "ui3_star_full": star(32, True),
        "ui3_star_empty": star(32, False),
        "ui3_icon_pause": icon("pause"),
        "ui3_icon_play": icon("play"),
        "ui3_icon_back": icon("back"),
        "ui3_icon_next": icon("next"),
        "ui3_icon_reset": icon("reset"),
        "ui3_icon_sound_on": icon("sound_on"),
        "ui3_icon_sound_off": icon("sound_off"),
        "ui3_icon_close": icon("close"),
        "ui3_glow": glow(64),
    }

    for name, img in sprites.items():
        img.save(os.path.join(args.out, name + ".png"))
    print("wrote %d UI sprites to %s" % (len(sprites), args.out))


if __name__ == "__main__":
    main()
