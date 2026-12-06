#!/usr/bin/env python3
"""Balance Scale Banner Idle motion (양팔 저울 깃발 Idle) in After333 paid-pack style.

Native 64x64 art canvas per frame, ENDESGA 64 colours, 1px #000000 outline,
binary alpha, x8 nearest upscale -> 512px cells (docs/pixel_art_style_guide.md).

  py Tools/Art/PixelStyle/Buildings/BalanceScaleBanner/balance_scale_banner.py [out_dir]

Default out_dir: TempBuild/BalanceScaleBannerPixel. Never writes into Assets/.
"""
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE = 64, 8
GROUND = 61  # 2 art px bottom margin (16 screen px)

COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # silver ingot highlight
    "s": (0xc7, 0xcf, 0xdd),   # steel / silver light
    "S": (0x92, 0xa1, 0xb9),   # steel / silver mid
    "d": (0x65, 0x73, 0x92),   # steel dark
    "B": (0x8a, 0x48, 0x36),   # wood pole light / brass shadow
    "b": (0x5d, 0x2c, 0x28),   # wood pole dark
    "a": (0xbf, 0x6f, 0x4a),   # brass mid
    "A": (0xed, 0xab, 0x50),   # brass light
    "p": (0xf9, 0xe6, 0xcf),   # cloth highlight
    "P": (0xf6, 0xca, 0x9f),   # cloth base
    "Q": (0xe6, 0x9c, 0x69),   # cloth shadow
    "R": (0xc4, 0x24, 0x30),   # crimson trim
    "D": (0x89, 0x1e, 0x2b),   # crimson shadow
    "y": (0xff, 0xeb, 0x57),   # gold ingot highlight
    "Y": (0xff, 0xc8, 0x25),   # gold trim / gold ingot
    "O": (0xff, 0xa2, 0x14),   # gold ingot shade
    "z": (0x3d, 0x3d, 0x3d),   # stone base dark
    "Z": (0x5d, 0x5d, 0x5d),   # stone base light
}

# 21x16 balance scale emblem matching the attached reference:
# brass pillar & beam (right side slightly higher), left pan = gold ingots, right pan = silver ingots.
SCALE_EMBLEM = [
    ".........KKK.........",
    ".........KAK.........",
    ".........KaK...KKK...",
    "....KKK..KAKKKKaAK...",
    "...KaaKKKKAKaAKaKK...",
    "...KaKKaAKAK..K.K....",
    "....K..K.KaK.K.K.K...",
    "...K.K...KAK.KwwwK...",
    "..K.K.K..KaKKwwsswK..",
    "..KyYyK..KAKKssSSSK..",
    ".KyyYYyK.KaK.KKKKK...",
    ".KYYOOYK.KAK.........",
    "..KKKKK.KaAaK........",
    ".......KaaBaaK.......",
    ".......KKKKKKK.......",
]


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < NATIVE and 0 <= y < NATIVE:
            self.c[y, x] = col

    def blit(self, rows, ox, oy):
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    self.put(ox + x, oy + y, ch)

    def finish(self):
        out = self.c.copy()
        h, w = out.shape
        solid = (self.c != "")
        for y in range(h):
            for x in range(w):
                if self.c[y, x] != "":
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and solid[ny, nx]:
                        out[y, x] = "K"
                        break
        return out


def draw_banner(wave=0):
    f = Frame()
    px = 31
    top_y = 11
    bot_y = GROUND - 3

    # 1. Spear finial & crossbeam
    for dy, hw, c1, c2 in [(-4, 0, "s", "s"), (-3, 1, "s", "S"), (-2, 1, "s", "d"), (-1, 2, "S", "d")]:
        for x in range(px - hw, px + hw + 1):
            f.put(x, top_y + dy, c1 if x <= px else c2)
    f.put(px - 1, top_y, "Y")
    f.put(px, top_y, "Y")
    f.put(px + 1, top_y, "Y")

    bar_y = top_y + 3
    for x in range(px - 14, px + 15):
        f.put(x, bar_y, "B")
        f.put(x, bar_y + 1, "b")
    for end_x in (px - 15, px + 15):
        f.put(end_x, bar_y, "Y")
        f.put(end_x, bar_y + 1, "Y")

    for lx in (px - 11, px - 5, px + 5, px + 11):
        f.put(lx, bar_y - 1, "P")
        f.put(lx, bar_y, "P")
        f.put(lx, bar_y + 1, "Q")
        f.put(lx, bar_y + 2, "P")

    # 2. Pole & stone stand
    for y in range(top_y + 1, GROUND):
        f.put(px, y, "B")
        f.put(px + 1, y, "b")
    for x in range(px - 4, px + 6):
        f.put(x, GROUND - 2, "Z" if x < px + 2 else "z")
        f.put(x, GROUND - 1, "z")
    for x in range(px - 2, px + 4):
        f.put(x, GROUND - 3, "Z")

    # 3. Wide banner cloth (width 27 art px) so the 21x15 balance scale fits cleanly
    cloth_top = bar_y + 2
    cloth_h = 33
    half_w = 13
    for dy in range(cloth_h):
        y = cloth_top + dy
        t = dy / max(1, cloth_h - 1)
        if wave == 0:
            shift = int(round(1.3 * np.sin(t * np.pi * 1.1)))
        else:
            shift = int(round(2.3 * np.sin(t * np.pi * 1.2 + 0.7)))
        cx = px + shift
        for dx in range(-half_w, half_w + 1):
            if dy >= cloth_h - 2 and abs(dx) in (0, 6):
                continue
            is_outer = (abs(dx) == half_w or dy == 0 or dy >= cloth_h - 2)
            is_inner_trim = (abs(dx) == half_w - 1 or dy == 1 or dy == cloth_h - 3)
            if is_outer:
                col = "D" if (dx > 0 or dy >= cloth_h - 2) else "R"
            elif is_inner_trim:
                col = "Y"
            else:
                if (dx + wave) in (-7, -6, 6, 7) and dy > 6:
                    col = "Q"
                elif dx < -3 and dy < cloth_h - 6:
                    col = "p"
                else:
                    col = "P"
            f.put(cx + dx, y, col)

    # 4. Balance scale emblem centered on the banner
    ey = cloth_top + (cloth_h - len(SCALE_EMBLEM)) // 2
    mid_shift = 1 if wave == 0 else 2
    ex = px + mid_shift - len(SCALE_EMBLEM[0]) // 2
    f.blit(SCALE_EMBLEM, ex, ey)

    return f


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
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "BalanceScaleBannerPixel")
    os.makedirs(out, exist_ok=True)
    frames = [draw_banner(wave=0).finish(), draw_banner(wave=1).finish()]
    img = to_image(frames)
    img.save(os.path.join(out, "Idle_64.png"))
    img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(os.path.join(out, "Idle.png"))
    print("Idle:", len(frames), "frames")


if __name__ == "__main__":
    main()
