#!/usr/bin/env python3
"""Murim Gourd Banner (무림 술 호리병 큰 깃발) in the After333 paid-pack pixel style.

Native 64x64 art canvas per frame, ENDESGA 64 colours, 1px #000000 outline,
binary alpha, x8 nearest upscale -> 512px cells (docs/pixel_art_style_guide.md).

  py Tools/Art/PixelStyle/Buildings/MurimGourdBanner/murim_gourd_banner.py [out_dir]

Default out_dir: TempBuild/MurimGourdBannerPixel. Never writes into Assets/.
"""
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE = 64, 8
GROUND = 61  # 2 art px bottom margin (16 screen px)

COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # death flash
    "s": (0xc7, 0xcf, 0xdd),   # steel light (finial)
    "S": (0x92, 0xa1, 0xb9),   # steel mid
    "d": (0x65, 0x73, 0x92),   # steel dark
    "B": (0x8a, 0x48, 0x36),   # wood pole light
    "b": (0x5d, 0x2c, 0x28),   # wood pole dark
    "p": (0xf9, 0xe6, 0xcf),   # cloth highlight
    "P": (0xf6, 0xca, 0x9f),   # cloth base
    "Q": (0xe6, 0x9c, 0x69),   # cloth shadow
    "R": (0xc4, 0x24, 0x30),   # crimson trim / red hit
    "r": (0xea, 0x32, 0x3c),   # bright red tassel / hit
    "D": (0x89, 0x1e, 0x2b),   # crimson shadow
    "Y": (0xff, 0xc8, 0x25),   # gold trim
    "O": (0xff, 0xa2, 0x14),   # gourd light
    "o": (0xed, 0x76, 0x14),   # gourd base
    "z": (0x3d, 0x3d, 0x3d),   # stone base dark
    "Z": (0x5d, 0x5d, 0x5d),   # stone base light
}

# 15x16 gourd emblem drawn onto the cloth (smooth round lower bulb + red waist tassel)
GOURD = [
    ".....KKKKK.....",
    ".....KOOoK.....",
    "......KooK.....",
    ".....KOoBoK....",
    "....KOpOOoBK...",
    "....KOOOOoBK...",
    ".....KOOoBK....",
    "....KKrrrrKK...",
    "...KOpOrrOoBK..",
    "..KOpOOOrOoBBK.",
    "..KOOOOOrOoBBK.",
    "..KOOOOOoOBBBK.",
    "..KOOOOooBBrrK.",
    "...KooBBBB.KrK.",
    "....KKKKKK..KK.",
]


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)
        self.loose = set()

    def put(self, x, y, col, loose=False):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < NATIVE and 0 <= y < NATIVE:
            self.c[y, x] = col
            if loose:
                self.loose.add((x, y))

    def blit(self, rows, ox, oy):
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    self.put(ox + x, oy + y, ch)

    def finish(self, flash=None):
        out = self.c.copy()
        h, w = out.shape
        solid = (self.c != "")
        for x, y in self.loose:
            solid[y, x] = False
        for y in range(h):
            for x in range(w):
                if self.c[y, x] != "":
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and solid[ny, nx]:
                        out[y, x] = "K"
                        break
        if flash:
            out[out != ""] = flash
        return out


def draw_banner(wave=0, lean=0, squash=0):
    """Draw the tall Murim banner.
    wave: 0 or 1 for gentle wind ripple on the cloth.
    lean: horizontal shift at the top (for BeAttacked / Death tilt).
    squash: vertical compression from the top (for Death).
    """
    f = Frame()
    px = 31  # pole base x
    top_y = 11 + squash
    bot_y = GROUND - 3  # 58 (base occupies 58..61)

    def pole_x(y):
        t = (bot_y - y) / max(1.0, (bot_y - top_y))
        return int(round(px + lean * t))

    # 1. Spear finial & crossbeam at top
    tx = pole_x(top_y)
    # Spear tip (y = top_y-4 .. top_y)
    for dy, hw, c1, c2 in [(-4, 0, "s", "s"), (-3, 1, "s", "S"), (-2, 1, "s", "d"), (-1, 2, "S", "d")]:
        for x in range(tx - hw, tx + hw + 1):
            f.put(x, top_y + dy, c1 if x <= tx else c2)
    f.put(tx - 1, top_y, "Y")
    f.put(tx, top_y, "Y")
    f.put(tx + 1, top_y, "Y")

    # Crossbar
    bar_y = top_y + 3
    bx = pole_x(bar_y)
    for x in range(bx - 12, bx + 13):
        f.put(x, bar_y, "B")
        f.put(x, bar_y + 1, "b")
    for end_x in (bx - 13, bx + 13):
        f.put(end_x, bar_y, "Y")
        f.put(end_x, bar_y + 1, "Y")

    # Hanging loops over crossbar
    for lx in (bx - 9, bx - 4, bx + 4, bx + 9):
        f.put(lx, bar_y - 1, "P")
        f.put(lx, bar_y, "P")
        f.put(lx, bar_y + 1, "Q")
        f.put(lx, bar_y + 2, "P")

    # 2. Vertical wooden pole (drawn behind cloth where cloth hangs, visible below)
    for y in range(top_y + 1, GROUND):
        cx = pole_x(y)
        f.put(cx, y, "B")
        f.put(cx + 1, y, "b")

    # Stone/wood stand at bottom (y = 58..61)
    for x in range(px - 4, px + 6):
        f.put(x, GROUND - 2, "Z" if x < px + 2 else "z")
        f.put(x, GROUND - 1, "z")
    for x in range(px - 2, px + 4):
        f.put(x, GROUND - 3, "Z")

    # 3. Large vertical banner cloth (height ~33 art px, width 22 art px)
    cloth_top = bar_y + 2
    cloth_h = max(10, 33 - squash // 2)
    half_w = 10
    for dy in range(cloth_h):
        y = cloth_top + dy
        if y >= GROUND - 3:
            break
        t = dy / max(1, cloth_h - 1)
        # Gentle wind ripple shifting the cloth horizontally as it hangs down
        if wave == 0:
            shift = int(round(1.4 * np.sin(t * np.pi * 1.1)))
        else:
            shift = int(round(2.4 * np.sin(t * np.pi * 1.2 + 0.7)))
        cx = pole_x(y) + shift
        # Slightly forked/tapered bottom fringe
        for dx in range(-half_w, half_w + 1):
            if dy >= cloth_h - 2 and abs(dx) in (0, 5):
                continue  # notched bottom swallowtail edge
            is_outer = (abs(dx) == half_w or dy == 0 or dy >= cloth_h - 2)
            is_inner_trim = (abs(dx) == half_w - 1 or dy == 1 or dy == cloth_h - 3)
            if is_outer:
                col = "D" if (dx > 0 or dy >= cloth_h - 2) else "R"
            elif is_inner_trim:
                col = "Y"
            else:
                # Subtle cloth fold shading
                if (dx + wave) in (-5, -4, 4, 5) and dy > 6:
                    col = "Q"
                elif dx < -2 and dy < cloth_h - 6:
                    col = "p"
                else:
                    col = "P"
            f.put(cx + dx, y, col)

    # 4. Draw the Murim liquor gourd emblem centered on the cloth
    if cloth_h >= 22:
        gy = cloth_top + (cloth_h - len(GOURD)) // 2
        mid_shift = 1 if wave == 0 else 2
        gx = pole_x(gy + 7) + mid_shift - len(GOURD[0]) // 2
        f.blit(GOURD, gx, gy)

    return f


def motions():
    m = {}
    # Idle: 2 frames gentle wind flutter
    m["Idle"] = [
        draw_banner(wave=0).finish(),
        draw_banner(wave=1).finish(),
    ]
    # BeAttacked: 2 frames leaning back with hit sparks
    f0 = draw_banner(wave=1, lean=-3)
    f1 = draw_banner(wave=0, lean=-5)
    for sx, sy in [(45, 22), (46, 21), (47, 23), (44, 24)]:
        f1.put(sx, sy, "r", loose=True)
    m["BeAttacked"] = [f0.finish(), f1.finish()]

    # Death: 5 frames (hit -> tilting/collapsing -> fallen banner -> rubble -> white flash)
    rubble = Frame()
    rubble.blit([
        "......KKKKK......KKK....",
        "....KKbBBBBKKKKKKPPRKK..",
        "..KKzZZbBBKPPooPPPRYYPK.",
        ".KzzZZbBBKPoOorOPPRYYPPK",
        "KzzzzbBBKPPPooPPPRRDDDDK",
        "KKKKKKKKKKKKKKKKKKKKKKKK",
    ], 20, GROUND - 5)

    m["Death"] = [
        draw_banner(wave=0, lean=-4).finish(),
        draw_banner(wave=1, lean=-8, squash=6).finish(),
        draw_banner(wave=1, lean=-12, squash=16).finish(),
        rubble.finish(),
        rubble.finish(flash="w"),
    ]
    return m


def to_image(frames):
    sheet = np.zeros((NATIVE, NATIVE * len(frames), 4), np.uint8)
    for i, fr in enumerate(frames):
        for y in range(NATIVE):
            for x in range(NATIVE):
                c = fr[y, x]
                if c:
                    sheet[y, i * NATIVE + x] = (*COL[c], 255)
    return Image.fromarray(sheet, "RGBA")


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "MurimGourdBannerPixel")
    os.makedirs(out, exist_ok=True)
    for name, frames in motions().items():
        img = to_image(frames)
        img.save(os.path.join(out, f"{name}_64.png"))
        img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(os.path.join(out, f"{name}.png"))
        print(f"{name}: {len(frames)} frames")


if __name__ == "__main__":
    main()
