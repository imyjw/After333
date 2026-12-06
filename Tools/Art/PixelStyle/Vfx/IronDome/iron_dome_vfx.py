#!/usr/bin/env python3
"""트랩: 아이언 돔(IronDome) interceptor missile + impact explosion in the After333 pixel style.

  MissileSheet.png  3 frames, native 32x32 (x8 -> 256px cells), missile points right:
                    frames 0-1 missile with flickering exhaust, frame 2 smoke puff for the trail.
  Explosion.png     16 frames, native 64x64 (x8 -> 512px cells) in a 4x4 grid (same layout as the
                    Timed Bomb sheet), centred on the hit point:
                    0-1 the missile's nose sticks in: contact spark and flash
                    2-4 fireball grows to its peak with a shock ring (frame 4 = peak, death starts)
                    5-9 fireball breaks into smoke and flying debris
                    10-15 smoke billows and dissolves, last embers
ENDESGA 64, alpha 0/255; the missile body has a 1px black outline, fire/smoke have none.

  py Tools/Art/PixelStyle/Vfx/IronDome/iron_dome_vfx.py [out_dir]

Default out_dir: TempBuild/IronDomeVfx. Never writes into Assets/.
"""
import math
import os
import random
import sys

from PIL import Image

SCALE = 8
K = (0x00, 0x00, 0x00)
WHITE = (0xff, 0xff, 0xff)
PALE = (0xc7, 0xcf, 0xdd)
STEEL = (0x92, 0xa1, 0xb9)
DARK_STEEL = (0x65, 0x73, 0x92)
NAVY = (0x42, 0x4c, 0x6e)
NOSE = (0xc4, 0x24, 0x30)
NOSE_LIT = (0xea, 0x32, 0x3c)
CORE = (0xff, 0xeb, 0x57)
YELLOW = (0xff, 0xc8, 0x25)
ORANGE = (0xff, 0xa2, 0x14)
DEEP = (0xed, 0x76, 0x14)
RED = (0xc6, 0x45, 0x24)
EMBER = (0x8e, 0x25, 0x1d)
SMOKE_LIT = (0xb4, 0xb4, 0xb4)
SMOKE = (0x85, 0x85, 0x85)
SMOKE_DARK = (0x5d, 0x5d, 0x5d)
SOOT = (0x3d, 0x3d, 0x3d)


def to_image(px, n):
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < n and 0 <= y < n:
            img.putpixel((x, y), c + (255,))
    return img.resize((n * SCALE, n * SCALE), Image.NEAREST)


# ---------------------------------------------------------------- missile
MISSILE = [  # 16x6, nose at the right; '.' empty
    "..KK............",
    ".KNK.KKKKKKKK...",
    "KNNKKpppppppPKK.",
    "KNNsssssssssPrrK",
    ".KNKdddddddddKK.",
    "..KK.KKKKKKKK...",
]
MISSILE_COL = {"K": K, "N": NAVY, "p": PALE, "P": WHITE, "s": STEEL, "d": DARK_STEEL, "r": NOSE}


def missile_frame(flick):
    px = {}
    ox, oy = 12, 13                                   # missile body placed right of centre
    for y, row in enumerate(MISSILE):
        for x, ch in enumerate(row):
            if ch != ".":
                px[(ox + x, oy + y)] = MISSILE_COL[ch]
    px[(ox + 14, oy + 3)] = NOSE_LIT
    # exhaust plume behind the tail (no outline), two flicker lengths
    length = 9 if flick else 6
    for i in range(length):
        half = 1.6 * (1 - i / length) + .3
        for dy in range(-2, 3):
            if abs(dy) <= half:
                t = i / length
                c = WHITE if t < .15 and dy == 0 else CORE if t < .35 else YELLOW if t < .6 else ORANGE if t < .85 else DEEP
                px[(ox - 1 - i, oy + 3 + dy - (1 if dy > 0 and i % 2 else 0) * 0)] = c
    return to_image(px, 32)


def smoke_puff():
    px = {}
    for y in range(32):
        for x in range(32):
            d = math.hypot(x + .5 - 16, y + .5 - 16)
            if d <= 5:
                px[(x, y)] = SMOKE_LIT if (x - 16) + (y - 16) < -3 else SMOKE if d < 4 else SMOKE_DARK
    return to_image(px, 32)


# ---------------------------------------------------------------- explosion
C = 32


def disc(px, cx, cy, r, colour_fn):
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            d = math.hypot(x + .5 - cx, y + .5 - cy)
            if d <= r:
                px[(x, y)] = colour_fn(d / max(r, .01), x, y)


def fire(t, x, y):
    return WHITE if t < .25 else CORE if t < .45 else YELLOW if t < .62 else ORANGE if t < .78 else DEEP if t < .9 else RED


def blob(px, cx, cy, r, colour_fn, seed, holes=0.0):
    """One solid cloud with a noisy edge (radius wobbles with angle); colour by relative radius."""
    s1, s2 = seed * 1.7, seed * 2.9
    for y in range(int(cy - r * 1.4) - 1, int(cy + r * 1.4) + 2):
        for x in range(int(cx - r * 1.4) - 1, int(cx + r * 1.4) + 2):
            dx, dy = x + .5 - cx, y + .5 - cy
            a = math.atan2(dy, dx)
            m = 1 + .08 * math.sin(3 * a + s1) + .07 * math.sin(7 * a + s2) + .05 * math.sin(11 * a + s1 * .5)
            t = math.hypot(dx, dy) / max(r * m, .01)
            if t > 1:
                continue
            if holes and ((x * 73 + y * 151 + seed * 37) % 100) / 100 < holes * (.4 + t):
                continue
            px[(x, y)] = colour_fn(t, x, y)


def spark(px, r, rays=4, long_=False):
    for k in range(rays):
        a = math.pi / 4 + 2 * math.pi * k / rays if rays == 4 else 2 * math.pi * k / rays
        for i in range(int(r * (1.6 if long_ else 1))):
            px[(int(C + math.cos(a) * i), int(C + math.sin(a) * i))] = WHITE if i < r * .6 else CORE
    disc(px, C, C, max(1, r * .35), lambda t, x, y: WHITE)


def debris(px, f, n=10):
    rnd = random.Random(7)
    for k in range(n):
        a = rnd.random() * 2 * math.pi
        speed = 3 + rnd.random() * 2.5
        d = 8 + speed * (f - 4)
        x = C + math.cos(a) * d
        y = C + math.sin(a) * d * .8 + (f - 4) ** 2 * .25          # falls a little
        c = YELLOW if f < 7 else DEEP if f < 10 else EMBER
        px[(int(x), int(y))] = c
        if f < 8:
            px[(int(x - math.cos(a)), int(y - math.sin(a) * .8))] = ORANGE


def smoke_colour(t, x, y):
    return SMOKE_LIT if t < .55 and (x - C) + (y - C) < -2 else SMOKE if t < .8 else SMOKE_DARK


def explosion_frame(f):
    px = {}
    if f == 0:
        spark(px, 3)
    elif f == 1:
        spark(px, 5, rays=8)
        disc(px, C, C, 2, lambda t, x, y: WHITE)
    elif f in (2, 3, 4, 5):
        r = (5, 9, 14, 15.5)[f - 2]
        blob(px, C, C, r, fire, seed=f)
        if f >= 4:                                                    # shock ring
            rr = r + 4 + (f - 4) * 3
            for k in range(int(rr * 7)):
                a = 2 * math.pi * k / int(rr * 7)
                px[(int(C + math.cos(a) * rr), int(C + math.sin(a) * rr * .85))] = PALE if f == 4 else STEEL
        if f >= 5:
            debris(px, f)
    elif 6 <= f <= 9:
        # smoke takes over from the outside while the core cools and shrinks
        r = 15.5 + (f - 6) * 1.2
        blob(px, C, C - (f - 6), r, smoke_colour, seed=f + 20)
        core = 11 - (f - 6) * 2.5
        if core > 0:
            blob(px, C, C - (f - 6) * .5, core, lambda t, x, y: fire(.3 + t * .65, x, y), seed=f + 40)
        debris(px, f)
    else:
        # 10-15: the cloud splits into solid puffs that drift apart, rise and shrink away
        k = f - 10
        for j in range(5):
            ang = 2 * math.pi * j / 5 + .6
            spread = 7 + k * 2.4
            cx = C + math.cos(ang) * spread
            cy = C - 4 - k * 2 + math.sin(ang) * spread * .6
            r = 9.5 - k * 1.5 - (j % 2) * .8
            if r > 1:
                blob(px, cx, cy, r, lambda t, x, y, cx=cx, cy=cy: SMOKE_LIT if t < .5 and (x - cx) + (y - cy) < 0
                     else SMOKE if t < .8 else SMOKE_DARK, seed=f * 5 + j)
        if f <= 12:
            rnd = random.Random(f)
            for j in range(5):
                px[(int(C + rnd.uniform(-12, 12)), int(C + rnd.uniform(-6, 10)))] = EMBER if j % 2 else DEEP
    return to_image(px, 64)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "IronDomeVfx")
    os.makedirs(dst, exist_ok=True)
    missile = [missile_frame(False), missile_frame(True), smoke_puff()]
    sheet = Image.new("RGBA", (256 * 3, 256), (0, 0, 0, 0))
    for i, m in enumerate(missile):
        sheet.alpha_composite(m, (256 * i, 0))
    sheet.save(os.path.join(dst, "MissileSheet.png"))
    grid = Image.new("RGBA", (2048, 2048), (0, 0, 0, 0))
    for i in range(16):
        grid.alpha_composite(explosion_frame(i), ((i % 4) * 512, (i // 4) * 512))
    grid.save(os.path.join(dst, "Explosion.png"))
    print("wrote", dst)


if __name__ == "__main__":
    main()
