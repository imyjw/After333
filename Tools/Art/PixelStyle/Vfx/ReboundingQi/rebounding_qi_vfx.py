#!/usr/bin/env python3
"""트랩-반탄강기(ReboundingQi) VFX sheets in the After333 pixel style.

  Shield.png  8 frames, unit grid (native 64, ground y=61, centre x=32, x8 -> 512 cells):
              0-2 a golden qi dome forms around the attacked unit, 3-4 it shimmers,
              5 it flashes as the palm blast leaves, 6-7 it shatters into flecks and fades.
  Palm.png    3 frames, native 24x24 (x8 -> 192 cells): a yellow palm-shaped qi blast flying
              right (fingers forward) with trailing streaks; loops while flying.
  Hit.png     4 frames, native 32x32 (x8 -> 256 cells): burst of qi where the palm lands.
ENDESGA 64 yellows/oranges, alpha 0/255, no outline (energy effect).

  py Tools/Art/PixelStyle/Vfx/ReboundingQi/rebounding_qi_vfx.py [out_dir]

Default out_dir: TempBuild/ReboundingQiVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

SCALE = 8
WHITE = (0xff, 0xff, 0xff)
CORE = (0xff, 0xeb, 0x57)
YELLOW = (0xff, 0xc8, 0x25)
ORANGE = (0xff, 0xa2, 0x14)
DEEP = (0xed, 0x76, 0x14)


def to_image(px, n):
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < n and 0 <= y < n:
            img.putpixel((int(x), int(y)), c + (255,))
    return img.resize((n * SCALE, n * SCALE), Image.NEAREST)


# ------------------------------------------------------------------ shield
CX, CY, RX, RY = 32, 46, 15, 17


def dome(px, scale, phase, broken=0.0, flash=False):
    rx, ry = RX * scale, RY * scale
    steps = int(rx * 9) + 8
    for k in range(steps):
        a = 2 * math.pi * k / steps
        if broken and ((k * 37) % 100) / 100 < broken:
            continue
        x, y = CX + rx * math.cos(a), CY + ry * math.sin(a)
        if y > 61:
            continue
        lead = (a / (2 * math.pi) - phase) % 1.0
        c = WHITE if flash or lead < .06 else CORE if lead < .25 else YELLOW
        px[(int(round(x)), int(round(y)))] = c
        if not broken:                                          # 2px rim: inner ring in a deeper tone
            ix, iy = CX + (rx - 1) * math.cos(a), CY + (ry - 1) * math.sin(a)
            if iy <= 61:
                px[(int(round(ix)), int(round(iy)))] = WHITE if flash else ORANGE if lead > .25 else CORE
    if broken:
        return
    # inner hex-like lattice of short dashes (keeps the unit readable)
    for y in range(int(CY - ry) + 3, 61, 5):
        off = 0 if ((y - int(CY - ry)) // 5) % 2 == 0 else 3
        for x in range(int(CX - rx) + 2 + off, int(CX + rx) - 1, 6):
            if ((x - CX) / rx) ** 2 + ((y - CY) / ry) ** 2 < .82:
                c = WHITE if flash else YELLOW if (x + y + int(phase * 12)) % 4 else CORE
                px[(x, y)] = c
                px[(x + 1, y)] = c
    # highlight arc upper-left
    for k in range(10):
        a = math.pi * (1.15 + k * .045)
        px[(int(CX + (rx - 2) * math.cos(a)), int(CY + (ry - 2) * math.sin(a)))] = WHITE
    # ground glow line
    for x in range(int(CX - rx * .9), int(CX + rx * .9) + 1):
        px[(x, 61)] = ORANGE if (x + int(phase * 10)) % 3 else YELLOW


def shield_frame(f):
    px = {}
    if f <= 2:
        dome(px, (.45, .75, 1.0)[f], f / 8)
    elif f <= 4:
        dome(px, 1.0 + (.03 if f == 4 else 0), f / 8)
    elif f == 5:
        dome(px, 1.04, .6, flash=True)
    else:
        k = f - 6
        dome(px, 1.08 + k * .08, .8, broken=.45 + k * .3)
        for j in range(10 + k * 4):                             # flecks flying off
            a = 2 * math.pi * j / (10 + k * 4) + k
            r = 18 + k * 5 + (j % 3)
            px[(int(CX + math.cos(a) * r), int(CY + math.sin(a) * r * 1.1))] = CORE if j % 2 else ORANGE
    return to_image(px, 64)


# ------------------------------------------------------------------ palm
PALM = [  # 14x12 open palm, fingers point right (thumb on top); W core, C qi, Y edge, K crease
    "...YYY........",
    "..YCCY........",
    ".YCCCY.YYYYYY.",
    "YCCCCYYCCCCCCY",
    "YCCWWCCKKKKKY.",
    "YCWWWCYCCCCCCY",
    "YCWWWCCKKKKKY.",
    "YCWWWCYCCCCCCY",
    "YCWWWCCKKKKY..",
    "YCCWWCYCCCCCY.",
    ".YCCCCCYYYYY..",
    "..YYYYYY......",
]


def palm_frame(f):
    px = {}
    ox, oy = 8, 6
    col = {"W": WHITE, "C": CORE, "Y": YELLOW, "K": ORANGE}
    for y, row in enumerate(PALM):
        for x, ch in enumerate(row):
            if ch != ".":
                px[(ox + x, oy + y)] = col[ch]
    # glowing rim flicker
    for y, row in enumerate(PALM):
        for x, ch in enumerate(row):
            if ch == "Y" and (x + y + f) % 3 == 0:
                px[(ox + x, oy + y)] = ORANGE
    # trailing speed streaks behind the palm
    for k, (sy, length) in enumerate(((oy + 3, 6), (oy + 6, 8), (oy + 9, 5))):
        shift = (f * 2 + k) % 3
        for i in range(length):
            x = ox - 1 - i - shift
            if 0 <= x:
                px[(x, sy)] = CORE if i < 2 else YELLOW if i < length - 2 else DEEP
    return to_image(px, 24)


# ------------------------------------------------------------------ hit
def hit_frame(f):
    px = {}
    c = 16
    r = (3, 6, 9, 11)[f]
    if f <= 2:
        for y in range(32):
            for x in range(32):
                d = math.hypot(x + .5 - c, y + .5 - c)
                if d <= r * (1 if f < 2 else .6):
                    t = d / max(r, 1)
                    px[(x, y)] = WHITE if t < .3 else CORE if t < .6 else YELLOW
    for k in range(8):                                           # radiating rays
        a = 2 * math.pi * k / 8 + (.2 if f % 2 else 0)
        for i in range(int(r * .6), int(r * 1.3)):
            if f == 3 and i % 2:
                continue
            px[(int(c + math.cos(a) * i), int(c + math.sin(a) * i))] = YELLOW if f < 3 else ORANGE
    if f >= 2:                                                   # shock ring
        for k in range(int(r * 7)):
            a = 2 * math.pi * k / int(r * 7)
            if f == 3 and k % 3 == 0:
                continue
            px[(int(c + math.cos(a) * r), int(c + math.sin(a) * r))] = CORE if f == 2 else DEEP
    return to_image(px, 32)


def save(frames, cell, path):
    sheet = Image.new("RGBA", (cell * len(frames), cell), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (cell * i, 0))
    sheet.save(path)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "ReboundingQiVfx")
    os.makedirs(dst, exist_ok=True)
    save([shield_frame(f) for f in range(8)], 512, os.path.join(dst, "Shield.png"))
    save([palm_frame(f) for f in range(3)], 192, os.path.join(dst, "Palm.png"))
    save([hit_frame(f) for f in range(4)], 256, os.path.join(dst, "Hit.png"))
    print("wrote", dst)


if __name__ == "__main__":
    main()
