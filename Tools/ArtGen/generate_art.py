#!/usr/bin/env python3
"""Prismbloom art generator.

Every sprite in the game is drawn here from a fixed palette with Pillow.
No external assets are used. Run from the repository root:

    python Tools/ArtGen/generate_art.py

Outputs PNGs into Assets/Resources/Art (or --out DIR).
"""
from __future__ import annotations

import argparse
import math
import os
import random
from PIL import Image, ImageDraw

# ---------------------------------------------------------------- palette
INK = (22, 12, 38, 255)
DEEP = (38, 21, 74, 255)
PURPLE = (66, 38, 118, 255)
LILAC = (112, 66, 166, 255)
PINK = (255, 79, 216, 255)
CYAN = (79, 240, 255, 255)
GOLD = (255, 209, 102, 255)
MINT = (125, 255, 178, 255)
ROSE = (255, 93, 122, 255)
BLUE = (109, 139, 255, 255)
CREAM = (255, 246, 232, 255)
STONE_D = (40, 29, 62, 255)
STONE_M = (78, 60, 108, 255)
STONE_L = (122, 98, 155, 255)
STONE_XL = (170, 142, 196, 255)

W = H = 32
PIVOT_Y = 16  # diamond centre row in every 32x32 tile


def canvas(w=W, h=H):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def diamond_half(y: int, cy: int = 16) -> int:
    dy = abs((y - cy + 0.5) / 8.0)
    if dy > 1:
        return 0
    return int(round(16 * (1 - dy)))


def diamond_pixels(cy: int = 16):
    for y in range(cy - 8, cy + 8):
        half = diamond_half(y, cy)
        for x in range(16 - half, 16 + half):
            yield x, y


def diamond_outline(cy: int = 16):
    pts = []
    for y in range(cy - 8, cy + 8):
        half = diamond_half(y, cy)
        if half:
            pts.append((16 - half, y))
            pts.append((16 + half - 1, y))
    return pts


def put(img, x, y, col):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), col)


def blend(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(4))


def checker(x, y):
    return (x + y) & 1 == 0


def diamond_base(img, top=DEEP, mid=PURPLE, bottom=INK, accent=LILAC, ring=True):
    for y in range(8, 24):
        half = diamond_half(y)
        for x in range(16 - half, 16 + half):
            if y < 12:
                col = blend(top, mid, (y - 8) / 4)
            elif y < 20:
                col = mid
            else:
                col = blend(mid, bottom, (y - 20) / 4)
            if 11 <= y <= 12 or 19 <= y <= 20:
                if checker(x, y):
                    col = blend(col, top if y < 16 else bottom, 0.45)
            put(img, x, y, col)
    if ring:
        for x, y in diamond_outline():
            put(img, x, y, accent)
    # inner rune dot
    put(img, 16, 16, accent)
    put(img, 15, 16, accent)
    put(img, 16, 15, blend(accent, CREAM, 0.5))


def draw_line(img, x0, y0, x1, y1, col, width=1):
    n = max(abs(x1 - x0), abs(y1 - y0))
    for i in range(n + 1):
        t = i / max(1, n)
        x = round(x0 + (x1 - x0) * t)
        y = round(y0 + (y1 - y0) * t)
        for ox in range(width):
            for oy in range(width):
                put(img, x + ox - width // 2, y + oy - width // 2, col)


def poly(draw, pts, fill, outline=None):
    draw.polygon(pts, fill=fill)
    if outline:
        draw.line(pts + [pts[0]], fill=outline, width=1)


# ---------------------------------------------------------------- tiles
def make_floor():
    img = canvas()
    for y in range(8, 24):
        half = diamond_half(y)
        for x in range(16 - half, 16 + half):
            edge = min(abs(y - 8), abs(y - 23), abs(x - (16 - half)), abs(x - (16 + half - 1)))
            if edge <= 1:
                put(img, x, y, (74, 48, 112, 160))
            elif checker(x, y):
                put(img, x, y, (46, 28, 78, 90))
            else:
                put(img, x, y, (38, 23, 66, 72))
    for x, y in diamond_outline():
        put(img, x, y, (96, 62, 140, 190))
    return img


def make_block():
    img = canvas()
    draw = ImageDraw.Draw(img)
    top = [(16, 2), (31, 10), (16, 18), (1, 10)]
    left = [(1, 10), (16, 18), (16, 30), (1, 22)]
    right = [(31, 10), (16, 18), (16, 30), (31, 22)]
    poly(draw, left, STONE_M, INK)
    poly(draw, right, STONE_D, INK)
    poly(draw, top, STONE_L, INK)
    # top facet shading
    for y in range(3, 18):
        for x in range(1, 32):
            if draw.polygon  and (16 - (y - 2) * 1.5) <= x <= (16 + (y - 2) * 1.5):
                pass
    draw.line([(16, 2), (31, 10)], fill=STONE_XL)
    draw.line([(16, 3), (16, 18)], fill=STONE_L)
    # cracks
    draw.line([(7, 13), (11, 17), (9, 22)], fill=INK)
    draw.line([(24, 13), (21, 17), (23, 24)], fill=INK)
    draw.point([(12, 8), (20, 7)], fill=STONE_XL)
    return img


def make_mirror_base():
    img = canvas()
    diamond_base(img, accent=LILAC)
    draw_line(img, 8, 20, 24, 12, (58, 34, 92, 255), 6)
    return img


def make_mirror_glyph():
    img = canvas()
    p0, p1 = (6, 21), (25, 10)
    draw_line(img, p0[0], p0[1], p1[0], p1[1], INK, 6)
    draw_line(img, p0[0], p0[1], p1[0], p1[1], (198, 224, 255, 255), 4)
    draw_line(img, p0[0], p0[1], p1[0], p1[1], CREAM, 2)
    draw_line(img, p0[0] + 6, p0[1] - 3, p1[0] - 6, p1[1] + 3, CYAN, 1)
    put(img, 9, 19, CYAN)
    put(img, 22, 12, CYAN)
    return img


def make_prism_base():
    img = canvas()
    diamond_base(img, accent=PINK)
    return img


def make_prism_glyph():
    img = canvas()
    draw = ImageDraw.Draw(img)
    tri = [(16, 1), (26, 15), (6, 15)]
    poly(draw, tri, (58, 34, 92, 255), INK)
    left = [(16, 2), (16, 14), (7, 14)]
    right = [(16, 2), (25, 14), (16, 14)]
    c1, c2 = PINK, CYAN
    poly(draw, left, blend(c1, INK, 0.25))
    poly(draw, right, blend(c2, INK, 0.25))
    draw.line([(16, 2), (16, 14)], fill=CREAM)
    draw.line([(16, 2), (7, 14)], fill=blend(c1, CREAM, 0.5))
    draw.line([(16, 2), (25, 14)], fill=blend(c2, CREAM, 0.5))
    draw.line(tri + [tri[0]], fill=LILAC)
    put(img, 16, 0, CREAM)
    put(img, 15, 1, CREAM)
    return img


def make_emitter_base():
    img = canvas()
    diamond_base(img, accent=GOLD)
    draw = ImageDraw.Draw(img)
    # dark pedestal
    poly(draw, [(16, 8), (24, 12), (16, 16), (8, 12)], (28, 16, 44, 255), INK)
    draw.line([(16, 8), (24, 12), (16, 16), (8, 12), (16, 8)], fill=blend(GOLD, INK, 0.35))
    return img


def make_emitter_core():
    img = canvas()
    draw = ImageDraw.Draw(img)
    body = [(16, 0), (21, 7), (16, 16), (11, 7)]
    poly(draw, body, CREAM, (255, 255, 255, 255))
    poly(draw, [(16, 1), (16, 15), (12, 7)], (220, 235, 255, 255))
    draw.line([(16, 0), (21, 7), (16, 16), (11, 7), (16, 0)], fill=(255, 255, 255, 255))
    # inner glow core
    for y in range(4, 12):
        for x in range(13, 19):
            if abs(x - 16) + abs(y - 8) < 4:
                put(img, x, y, (255, 255, 255, 255))
    return img


def make_emitter_arrow(direction):
    img = canvas()
    if direction == "r":
        pts = [(21, 12), (27, 16), (21, 20)]
    elif direction == "l":
        pts = [(11, 12), (5, 16), (11, 20)]
    elif direction == "u":
        pts = [(12, 21), (16, 15), (20, 21)]
    else:
        pts = [(12, 11), (16, 17), (20, 11)]
    draw_line(img, pts[0][0], pts[0][1], pts[1][0], pts[1][1], CREAM, 2)
    draw_line(img, pts[1][0], pts[1][1], pts[2][0], pts[2][1], CREAM, 2)
    return img


def make_bud_base():
    img = canvas()
    diamond_base(img, accent=MINT)
    return img


def make_bud_crystal():
    img = canvas()
    draw = ImageDraw.Draw(img)
    # stem + gem flower
    draw.line([(16, 16), (16, 10)], fill=(235, 255, 245, 255), width=2)
    petals = [
        ([(16, 1), (22, 7), (16, 13), (10, 7)], 255),
        ([(9, 6), (14, 10), (9, 15), (4, 10)], 200),
        ([(23, 6), (28, 10), (23, 15), (18, 10)], 200),
    ]
    for pts, a in petals:
        poly(draw, pts, (255, 255, 255, a), (255, 255, 255, 255))
        draw.line(pts + [pts[0]], fill=(255, 255, 255, 255))
    draw.line([(16, 2), (16, 12)], fill=(255, 255, 255, 255))
    draw.point([(16, 7)], fill=(255, 255, 255, 255))
    return img


def make_glow(size=32):
    img = canvas(size, size)
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - c, y - c) / c
            a = max(0, int(150 * (1 - d) ** 2))
            if a:
                put(img, x, y, (255, 255, 255, a))
    return img


def make_filter_base():
    img = canvas()
    diamond_base(img, accent=CYAN)
    return img


def make_filter_ring():
    img = canvas()
    draw = ImageDraw.Draw(img)
    # lens ring
    for y in range(6, 18):
        for x in range(5, 27):
            dx = (x - 16) / 11
            dy = (y - 11.5) / 5
            d = dx * dx + dy * dy
            if 0.55 < d <= 1.0:
                a = 255 if d > 0.75 else 170
                put(img, x, y, (255, 255, 255, a))
    draw.line([(7, 14), (25, 9)], fill=(255, 255, 255, 255))
    draw.point([(8, 11)], fill=(255, 255, 255, 255))
    return img


# ---------------------------------------------------------------- beams / fx
def make_beam(width=64, height=8, soft=False):
    img = canvas(width, height)
    c = (height - 1) / 2
    for y in range(height):
        d = abs(y - c) / (c + 0.01)
        if soft:
            a = int(120 * (1 - d) ** 2)
        else:
            a = int(255 * max(0, 1 - d) ** 0.6)
        if a <= 0:
            continue
        for x in range(width):
            # fade the very ends slightly so segments blend
            edge = min(x, width - 1 - x) / 3.0
            aa = int(a * min(1.0, edge))
            if aa:
                put(img, x, y, (255, 255, 255, aa))
    return img


def make_particle(size=8):
    img = canvas(size, size)
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - c, y - c) / c
            a = max(0, int(255 * (1 - d) ** 2))
            if a:
                put(img, x, y, (255, 255, 255, a))
    return img


def make_star(size=16, filled=True):
    img = canvas(size, size)
    draw = ImageDraw.Draw(img)
    c = (size - 1) / 2
    pts = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        r = c - 0.5 if i % 2 == 0 else (c - 0.5) * 0.45
        pts.append((c + math.cos(ang) * r, c + math.sin(ang) * r))
    if filled:
        poly(draw, pts, GOLD, (90, 50, 20, 255))
        draw.line([(c, 2), (c, size - 3)], fill=(255, 246, 200, 255))
    else:
        draw.line(pts + [pts[0]], fill=(120, 96, 150, 255))
    return img


# ---------------------------------------------------------------- sky
def make_sky(w=64, h=256):
    img = Image.new("RGBA", (w, h), DEEP)
    bands = [
        (8, 22, 48),
        (16, 14, 52),
        (30, 20, 74),
        (48, 24, 96),
        (68, 28, 104),
        (86, 34, 96),
        (104, 38, 92),
    ]
    stops = [0, 40, 80, 120, 160, 200, 240, 256]
    for y in range(h):
        seg = 0
        while seg < len(stops) - 2 and y >= stops[seg + 1]:
            seg += 1
        c0 = bands[seg]
        c1 = bands[min(seg + 1, len(bands) - 1)]
        t = (y - stops[seg]) / max(1, stops[seg + 1] - stops[seg])
        col = tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(3))
        # 2-step dithering between bands keeps the pixel feel
        for x in range(w):
            if checker(x, y) and t > 0.5:
                col2 = tuple(int(c0[i] + (c1[i] - c0[i]) * min(1, t + 0.25)) for i in range(3))
                img.putpixel((x, y), col2 + (255,))
            else:
                img.putpixel((x, y), col + (255,))
    # horizon glow
    for y in range(h):
        if y < 150:
            continue
        a = int(70 * (1 - abs(y - 205) / 60))
        if a <= 0:
            continue
        for x in range(w):
            if checker(x, y):
                r, g, b, _ = img.getpixel((x, y))
                img.putpixel((x, y), (min(255, r + a // 2), min(255, g + a // 4), min(255, b + a // 3), 255))
    rng = random.Random(7)
    for _ in range(70):
        x = rng.randrange(w)
        y = rng.randrange(0, 170)
        a = rng.choice([90, 140, 200, 255])
        img.putpixel((x, y), (230, 220, 255, a))
        if rng.random() < 0.25:
            img.putpixel((x + 1, y), (180, 170, 220, a // 2))
    return img


# ---------------------------------------------------------------- UI
def make_panel(fill, border, corner=6, size=32):
    img = canvas(size, size)
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle([0, 0, size - 1, size - 1], radius=corner, fill=fill, outline=border)
    draw.rounded_rectangle([1, 1, size - 2, size - 2], radius=max(1, corner - 1), outline=blend(border, CREAM, 0.25))
    return img


def make_button(pressed=False):
    img = make_panel((52, 30, 88, 255) if not pressed else (36, 20, 62, 255), PINK if not pressed else LILAC, 7)
    draw = ImageDraw.Draw(img)
    draw.line([(8, 1), (24, 1)], fill=blend(PINK, CREAM, 0.4) if not pressed else LILAC)
    return img


def make_icon_pause():
    img = canvas(16, 16)
    draw = ImageDraw.Draw(img)
    draw.rectangle([4, 3, 6, 12], fill=CREAM)
    draw.rectangle([9, 3, 11, 12], fill=CREAM)
    return img


def make_icon_play():
    img = canvas(16, 16)
    draw = ImageDraw.Draw(img)
    draw.polygon([(4, 2), (13, 8), (4, 14)], fill=CREAM)
    return img


def make_icon_back():
    img = canvas(16, 16)
    draw = ImageDraw.Draw(img)
    draw.line([(3, 8), (12, 3)], fill=CREAM, width=2)
    draw.line([(3, 8), (12, 13)], fill=CREAM, width=2)
    return img


def make_icon_reset():
    img = canvas(16, 16)
    draw = ImageDraw.Draw(img)
    draw.arc([2, 2, 13, 13], 30, 330, fill=CREAM, width=2)
    draw.polygon([(12, 1), (15, 6), (9, 6)], fill=CREAM)
    return img


def make_icon_sound(on=True):
    img = canvas(16, 16)
    draw = ImageDraw.Draw(img)
    draw.polygon([(2, 6), (5, 6), (9, 2), (9, 14), (5, 10), (2, 10)], fill=CREAM)
    if on:
        draw.arc([7, 3, 15, 13], -60, 60, fill=CREAM, width=1)
        draw.arc([9, 1, 17, 15], -55, 55, fill=CREAM, width=1)
    else:
        draw.line([(10, 5), (15, 11)], fill=ROSE, width=2)
        draw.line([(15, 5), (10, 11)], fill=ROSE, width=2)
    return img


# ---------------------------------------------------------------- output
def save(img, out, name):
    path = os.path.join(out, name + ".png")
    img.save(path)
    return path


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join("Assets", "Resources", "Art"))
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)

    sprites = {
        "tile_floor": make_floor(),
        "tile_block": make_block(),
        "tile_mirror_base": make_mirror_base(),
        "mirror_glyph": make_mirror_glyph(),
        "tile_prism_base": make_prism_base(),
        "prism_glyph": make_prism_glyph(),
        "emitter_base": make_emitter_base(),
        "emitter_core": make_emitter_core(),
        "emitter_arrow_u": make_emitter_arrow("u"),
        "emitter_arrow_r": make_emitter_arrow("r"),
        "emitter_arrow_d": make_emitter_arrow("d"),
        "emitter_arrow_l": make_emitter_arrow("l"),
        "bud_base": make_bud_base(),
        "bud_crystal": make_bud_crystal(),
        "filter_base": make_filter_base(),
        "filter_ring": make_filter_ring(),
        "beam_core": make_beam(64, 8, False),
        "beam_glow": make_beam(64, 16, True),
        "particle_dot": make_particle(8),
        "glow_soft": make_glow(32),
        "star_full": make_star(16, True),
        "star_empty": make_star(16, False),
        "sky": make_sky(),
        "ui_panel": make_panel((34, 20, 60, 235), (96, 62, 140, 255)),
        "ui_panel_light": make_panel((46, 26, 78, 240), (140, 90, 190, 255)),
        "ui_button": make_button(False),
        "ui_button_down": make_button(True),
        "icon_pause": make_icon_pause(),
        "icon_play": make_icon_play(),
        "icon_back": make_icon_back(),
        "icon_reset": make_icon_reset(),
        "icon_sound_on": make_icon_sound(True),
        "icon_sound_off": make_icon_sound(False),
    }

    for name, img in sprites.items():
        save(img, args.out, name)
    print("wrote %d sprites to %s" % (len(sprites), args.out))


if __name__ == "__main__":
    main()
