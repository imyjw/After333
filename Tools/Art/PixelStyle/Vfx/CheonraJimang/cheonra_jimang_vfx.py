#!/usr/bin/env python3
"""천라지망(CheonraJimang) net mark in the After333 pixel style.

A golden rope net dome thrown over the marked unit: diamond lattice, ribs running down to
iron weights on the ground, and a yellow talisman with a red seal hanging from the top knot.
Authored on the unit's own grid (native 64px, ground y=61, centre x=32, x8 -> 512px cells)
so the battle tile can lay it over the unit cell 1:1. ENDESGA 64, alpha 0/255, black outline
on the talisman and weights only (ropes are 1px lines).

  Loop.png  4 frames (6fps loop): a glint runs along the ropes, the talisman sways and
            the net pulls 1px tighter and back.

  py Tools/Art/PixelStyle/Vfx/CheonraJimang/cheonra_jimang_vfx.py [out_dir]

Default out_dir: TempBuild/CheonraJimangVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

N, SCALE, GROUND, CX = 64, 8, 61, 32
TOP = 31                         # dome apex (knot) row
SPACING = 7                      # lattice cell size (sparse so the unit stays readable)
K = (0x00, 0x00, 0x00)
ROPE_DARK = (0x8a, 0x48, 0x36)   # rope in shadow / rim underside
ROPE = (0xed, 0x76, 0x14)        # rope
ROPE_LIT = (0xff, 0xc8, 0x25)    # lit rope
GLINT = (0xff, 0xeb, 0x57)       # travelling glint / knots
IRON = (0x65, 0x73, 0x92)
IRON_LIT = (0x92, 0xa1, 0xb9)
PAPER = (0xff, 0xc8, 0x25)
PAPER_LIT = (0xff, 0xeb, 0x57)
SEAL = (0xc4, 0x24, 0x30)


def half_width(y, squeeze):
    """Bell-shaped dome: narrow at the apex, widest near the ground."""
    t = (y - TOP) / (GROUND - TOP)
    if t < 0:
        return -1
    return (2 + 12 * math.sin(min(1.0, t) * math.pi / 2) ** .8) - squeeze * t


def draw(frame):
    px = {}
    squeeze = (0, 1, 0, -0.5)[frame]

    def put(x, y, c, over=True):
        if 0 <= x < N and 0 <= y < N and (over or (x, y) not in px):
            px[(x, y)] = c

    def rope_colour(x, y):
        glint = (x + y - frame * 4) % 16 in (0, 1)
        if glint:
            return GLINT
        return ROPE_LIT if x < CX - 4 else ROPE if x < CX + 5 else ROPE_DARK

    # diamond lattice inside the dome
    for y in range(TOP + 2, GROUND):
        w = half_width(y, squeeze)
        for x in range(int(CX - w), int(CX + w) + 1):
            dx = x - CX
            if (dx + y) % SPACING == 0 or (dx - y) % SPACING == 0:
                put(x, y, rope_colour(x, y))
                if (dx + y) % SPACING == 0 and (dx - y) % SPACING == 0:
                    put(x, y, GLINT if (x + y + frame) % 3 == 0 else ROPE_LIT)   # knots
    # dome outline rope (2 tones: lit left, shadow right)
    for y in range(TOP, GROUND + 1):
        w = half_width(y, squeeze)
        for side in (-1, 1):
            x = int(round(CX + side * w))
            put(x, y, ROPE_LIT if side < 0 else ROPE_DARK)
            if y > TOP + 3:
                prev = int(round(CX + side * half_width(y - 1, squeeze)))
                for xx in range(min(prev, x), max(prev, x) + 1):        # close gaps on the curve
                    put(xx, y, ROPE_LIT if side < 0 else ROPE_DARK)
    # ribs from the apex to the weights
    ribs = (-12, 0, 12)
    for rx in ribs:
        if rx == 0:
            continue                      # centre weight only; no rope down the middle of the unit
        for y in range(TOP + 1, GROUND):
            t = (y - TOP) / (GROUND - TOP)
            x = int(round(CX + rx * math.sin(t * math.pi / 2) ** .8 * (1 - squeeze * .04)))
            put(x, y, ROPE_DARK if rx > 0 else ROPE)
    # ground rim
    w = half_width(GROUND, squeeze)
    for x in range(int(CX - w), int(CX + w) + 1):
        put(x, GROUND, ROPE_DARK)
    # iron weights where the ribs meet the ground
    for rx in ribs:
        x = int(round(CX + rx * (1 - squeeze * .04)))
        for (ox, oy), c in {(-1, -1): K, (0, -1): K, (1, -1): K, (-2, 0): K, (-1, 0): IRON_LIT, (0, 0): IRON,
                            (1, 0): IRON, (2, 0): K, (-1, 1): K, (0, 1): K, (1, 1): K}.items():
            put(x + ox, GROUND - 1 + oy, c)
    # apex knot
    for ox in (-1, 0, 1):
        put(CX + ox, TOP - 1, GLINT)
    put(CX, TOP - 2, ROPE_DARK)
    # talisman hanging from the knot, swaying 1px
    sway = (0, 1, 0, -1)[frame]
    tx, ty = CX - 3 + sway, TOP - 13                                         # 7x10 paper, 5x8 inside
    for y in range(ty, ty + 10):
        for x in range(tx, tx + 7):
            edge = y in (ty, ty + 9) or x in (tx, tx + 6)
            put(x, y, K if edge else (PAPER_LIT if x == tx + 1 else PAPER))
    glyph = ((1, 1), (2, 1), (3, 1),                                         # red seal glyph (天):
             (0, 3), (1, 3), (2, 3), (3, 3), (4, 3),                         # short bar, long bar,
             (2, 2), (2, 4),                                                 # stem,
             (1, 5), (3, 5), (0, 6), (4, 6))                                 # splayed legs
    for gx, gy in glyph:
        put(tx + 1 + gx, ty + 1 + gy, SEAL)
    for y in range(ty + 10, TOP - 2):                                         # string to the knot
        put(CX + (sway if y < TOP - 4 else 0), y, ROPE_DARK)
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (x, y), c in px.items():
        img.putpixel((x, y), c + (255,))
    return img.resize((N * SCALE, N * SCALE), Image.NEAREST)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "CheonraJimangVfx")
    os.makedirs(dst, exist_ok=True)
    frames = [draw(f) for f in range(4)]
    sheet = Image.new("RGBA", (512 * len(frames), 512), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (512 * i, 0))
    path = os.path.join(dst, "Loop.png")
    sheet.save(path)
    print("wrote", path, sheet.size)


if __name__ == "__main__":
    main()
