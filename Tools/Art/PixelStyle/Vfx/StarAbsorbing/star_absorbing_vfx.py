#!/usr/bin/env python3
"""비급:흡성대법 (StarAbsorbingTome) cast cue on the target: pixel-art sheet in the After333 style.

The spell grants 흡혈 (life steal). The cue reads as "absorbing": a dark violet ground sigil forms at the target's
feet, three violet->crimson qi streams spiral inward from the cell edges into the body, a crimson implosion
flash, then a crimson ring pulses outward around the body while two blood drops rise and fade.
Energy only: no black outline, alpha 0/255, ENDESGA 64 colours. 64x64 native cells laid over the unit's 64 px
cell (same grain and feet line as unit sprites; body centre assumed at (32, 47), feet on row 60).
10 frames at 12 fps.

  py Tools/Art/PixelStyle/Vfx/StarAbsorbing/star_absorbing_vfx.py [out_dir]

Default out_dir: TempBuild/StarAbsorbingVfx (Absorb.png 2560x1024 = 5x2 cells of 512, Absorb_64.png, preview).
Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

N, G = 64, 8
FRAMES = 10
COLS, ROWS = 5, 2            # 2560x1024 sheet (frame i at column i % 5, row i // 5 from the top)
CX, CY = 32.0, 47.0            # body centre of a standard unit in the 64 px cell
FEET_Y = 60
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", "..", ".."))


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


VIOLET = [hx("3b1443"), hx("622461"), hx("93388f"), hx("ca52c9")]
CRIMSON = [hx("571c27"), hx("891e2b"), hx("c42430"), hx("ea323c"), hx("f5555d")]
PINK, WHITE = hx("fdd2ed"), hx("ffffff")


def put(px, x, y, c):
    x, y = int(round(x)), int(round(y))
    if 0 <= x < N and 0 <= y < N:
        px[(x, y)] = c


def ground_sigil(px, f):
    """rotating double ellipse with four tick marks at the feet (frames 0..5)"""
    if f > 5:
        return
    grow = min(1.0, (f + 1) / 3)
    for ring, (rx, ry, col) in enumerate(((16 * grow, 4.0 * grow, VIOLET[2]), (12 * grow, 2.6 * grow, VIOLET[1]))):
        steps = 72
        for s_ in range(steps):
            ang = s_ / steps * math.tau + f * (.35 if ring == 0 else -.5)
            if (s_ + f) % 6 == 5:
                continue
            put(px, CX + rx * math.cos(ang), FEET_Y - 2 + ry * math.sin(ang), col if s_ % 9 < 6 else VIOLET[3])
    if grow >= 1:
        for k in range(4):
            ang = k * math.pi / 2 + f * .35
            x, y = CX + 18 * math.cos(ang), FEET_Y - 2 + 3.5 * math.sin(ang)
            put(px, x, y, VIOLET[3])
            put(px, x, y - 1, PINK)


def streams(px, f):
    """four spiral arms of motes converging into the body (frames 0..6)"""
    if f > 6:
        return
    for arm in range(4):
        base = arm * math.tau / 4 + .4
        for trail in range(9):
            t = (f - trail * .32) / 6.0                     # 0 = edge of the cell, 1 = body centre
            if t < 0 or t > 1:
                continue
            r = 28 * (1 - t) ** 1.1
            ang = base + t * 4.0
            x = CX + r * math.cos(ang)
            y = CY + r * math.sin(ang) * .52
            if trail == 0:
                c = VIOLET[3] if t < .3 else CRIMSON[4]
            elif trail < 3:
                c = VIOLET[3] if t < .4 else CRIMSON[3]
            elif trail < 6:
                c = VIOLET[2] if t < .55 else CRIMSON[2]
            else:
                c = VIOLET[1]
            put(px, x, y, c)
            if trail < 3:                                    # thick, bright stream head
                put(px, x + math.cos(ang + 1.57), y + math.sin(ang + 1.57) * .62, c)
            if trail == 0:
                put(px, x - math.cos(ang), y - math.sin(ang) * .62, PINK if t > .5 else VIOLET[3])


def implosion(px, f):
    if f == 6:
        for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            put(px, CX + dx, CY + dy, WHITE)
        for k in range(8):
            ang = k * math.pi / 4
            for i in range(2, 7 if k % 2 == 0 else 5):
                put(px, CX + i * math.cos(ang), CY + i * math.sin(ang), PINK if i < 4 else CRIMSON[3])
        for k in range(20):
            ang = k * math.tau / 20
            put(px, CX + 7 * math.cos(ang), CY + 7 * math.sin(ang), CRIMSON[2])
    if f == 7:
        for k in range(16):
            ang = k * math.tau / 16
            put(px, CX + 4 * math.cos(ang), CY + 4 * math.sin(ang), CRIMSON[4])


def pulse_ring(px, f):
    """crimson ring around the body expanding and thinning out (frames 7..9)"""
    if f < 7:
        return
    age = f - 7                                              # 0..2
    for layer in range(2 if age < 2 else 1):
        rx, ry = 11 + age * 3 + layer, 15 + age * 2.5 + layer
        steps = 80
        for s_ in range(steps):
            if age == 2 and s_ % 3 == 0:
                continue
            if age == 1 and s_ % 7 == 0:
                continue
            ang = s_ / steps * math.tau
            y = CY - 1 + ry * math.sin(ang)
            if y > FEET_Y - 1:
                continue
            c = [CRIMSON[3], CRIMSON[2], CRIMSON[1]][age] if layer == 0 else [CRIMSON[1], CRIMSON[0], CRIMSON[0]][age]
            put(px, CX + rx * math.cos(ang), y, c)


DROP = [  # teardrop pointing up: r = rim, R = core, p = highlight
    ".r.",
    ".R.",
    "rRr",
    "RpR",
    "rRr",
    ".r.",
]


def blood_drops(px, f):
    """two drops rising from the body top (frames 7..9) — the 흡혈 sign"""
    if f < 7:
        return
    age = f - 7
    cols = {"r": CRIMSON[2], "R": CRIMSON[3], "p": CRIMSON[4] if age < 2 else CRIMSON[3]}
    for k, (ox, start) in enumerate(((-5, 28), (4, 30))):
        if age == 2 and k == 1:
            continue
        x0, y0 = CX + ox - 1, start - age * 2
        for j, row in enumerate(DROP):
            for i, ch in enumerate(row):
                if ch != ".":
                    put(px, x0 + i, y0 + j, cols[ch])


def frame(f):
    px = {}
    ground_sigil(px, f)
    streams(px, f)
    pulse_ring(px, f)
    implosion(px, f)
    blood_drops(px, f)
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (x, y), c in px.items():
        img.putpixel((x, y), c + (255,))
    return img


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "TempBuild", "StarAbsorbingVfx")
    os.makedirs(dst, exist_ok=True)
    frames = [frame(f) for f in range(FRAMES)]
    native = Image.new("RGBA", (N * COLS, N * ROWS), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        native.alpha_composite(im, (N * (i % COLS), N * (i // COLS)))
    native.save(os.path.join(dst, "Absorb_64.png"))
    native.resize((N * COLS * G, N * ROWS * G), Image.NEAREST).save(os.path.join(dst, "Absorb.png"))
    # review strip over a sample unit (Goblin Idle frame 0)
    unit = Image.open(os.path.join(ROOT, "Assets", "Unit", "Goblin", "Idle.png")).convert("RGBA").crop((0, 0, 512, 512))
    unit = unit.resize((N, N), Image.NEAREST)
    strip = Image.new("RGBA", (N * FRAMES, N), (58, 66, 78, 255))
    for i, im in enumerate(frames):
        strip.alpha_composite(unit, (N * i, 0))
        strip.alpha_composite(im, (N * i, 0))
    strip.resize((strip.width * 4, N * 4), Image.NEAREST).save(os.path.join(dst, "preview_over_unit.png"))
    print("wrote", dst, [im.getbbox() for im in frames])


if __name__ == "__main__":
    main()
