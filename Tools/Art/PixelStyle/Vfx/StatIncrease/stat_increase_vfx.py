#!/usr/bin/env python3
"""Stat-increase aura sheets (ATK red / max HP green / both yellow) in the After333 pixel style.

Each sheet is 10 frames in one row; a frame is 40x52 native pixels at 8x grain (320x416 cells).
The occupant body sits at native x 13..27 with its feet on y=44 (centre x=20); the runtime scales the
cell so that box matches the occupant's opaque body bounds. Timeline (normalized, 0.62s total):
ground burst ring for t < 0.66, rising elements from t >= 0.14, everything fades out by the end.

  Attack.png  red: spiked burst ring, flame tongues up both flanks, upward chevrons over the head.
  Health.png  green: soft double ring, spiralling leaf wisps up the flanks, rising plus crosses.
  Both.png    gold: star-burst ring, light pillars at the flanks, chevrons + crosses + twinkling stars.
  Revive.png  purple: arcane double ring, rising purple soul wisps & flames, upward soul stars & chevrons.

ENDESGA 64 colours only, alpha 0/255, no black outline (energy effect; darkest shade edges it).

  py Tools/Art/PixelStyle/Vfx/StatIncrease/stat_increase_vfx.py [out_dir]

Default out_dir: TempBuild/StatIncreaseVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

W, H, G = 40, 52, 8
CX, FY = 20, 44
FRAMES = 10
RING_END, RISE_START = 0.66, 0.14


def hexes(*hs):
    return [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in hs]


# dark -> light (strictly ENDESGA 64)
PALETTES = {
    "Attack": hexes("571c27", "891e2b", "c42430", "ea323c", "f5555d", "f68187"),
    "Health": hexes("134c4c", "1e6f50", "33984b", "5ac54f", "99e65f", "d3fc7e"),
    "Both": hexes("c64524", "ed7614", "ffa214", "ffc825", "ffeb57", "f9e6cf"),
    "Revive": hexes("3b1443", "622461", "93388f", "ca52c9", "db3ffd", "f389f5"),
}


class Canvas:
    def __init__(self):
        self.px = {}

    def put(self, x, y, c, over=True):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < W and 0 <= y < H and (over or (x, y) not in self.px):
            self.px[(x, y)] = c

    def image(self):
        img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            img.putpixel((x, y), c + (255,))
        return img.resize((W * G, H * G), Image.NEAREST)


def shade(pal, level):
    return pal[max(0, min(len(pal) - 1, int(round(level))))]


def fade_level(age):
    """age 0..1 -> palette offset (bright when fresh, darker as it dies)."""
    return 0 if age < .55 else -1 if age < .8 else -2


def ring(cv, pal, t, style):
    if t >= RING_END:
        return
    p = t / RING_END
    ease = 1 - (1 - p) ** 2
    rx = 7 + 10 * ease
    ry = max(1.5, rx * .28)
    off = fade_level(p)
    steps = 160
    for k in range(steps):
        a = 2 * math.pi * k / steps
        x, y = CX + rx * math.cos(a), FY + ry * math.sin(a)
        front = math.sin(a) > 0
        if not front and abs(x - CX) <= 7.5:              # back half passes behind the body
            continue
        if style == "Health" and p > .5 and k % 3 == 0:
            continue
        cv.put(x, y, shade(pal, (5 if front else 3) + off))
        if p < .45:                                        # thick fresh burst
            cv.put(x, y + (1 if front else -1), shade(pal, (3 if front else 2) + off), over=False)
    if style == "Attack" and p < .8:                        # outward spikes on the ring
        for k in range(8):
            a = 2 * math.pi * (k + .5) / 8
            for i in range(1, 4 if p < .5 else 3):
                x = CX + (rx + i) * math.cos(a)
                y = FY + (ry + i * .45) * math.sin(a)
                cv.put(x, y, shade(pal, 4 - i + off))
    if style == "Health" and .1 < p < .9:                   # soft inner echo ring
        r2 = rx * .62
        for k in range(110):
            if k % 2:
                continue
            a = 2 * math.pi * k / 110
            cv.put(CX + r2 * math.cos(a), FY + max(1, r2 * .28) * math.sin(a), shade(pal, 3 + off), over=False)
    if style == "Both" and p < .85:                         # star rays
        for k in range(4):
            a = 2 * math.pi * k / 4 + math.pi / 4
            for i in range(1, 3):
                cv.put(CX + (rx + i) * math.cos(a), FY + (ry + i * .4) * math.sin(a), shade(pal, 5 - i + off))
    if style == "Revive" and p < .85:                       # arcane inner echo + rising soul spikes
        r2 = rx * .66
        for k in range(110):
            if k % 2:
                continue
            a = 2 * math.pi * k / 110
            cv.put(CX + r2 * math.cos(a), FY + max(1, r2 * .28) * math.sin(a), shade(pal, 3 + off), over=False)
        for k in range(6):
            a = 2 * math.pi * k / 6 + math.pi / 6
            for i in range(1, 3):
                cv.put(CX + (rx + i) * math.cos(a), FY + (ry + i * .4) * math.sin(a) - i * .35, shade(pal, 5 - i + off))


def chevron(cv, pal, x, y, size, age):
    off = fade_level(age)
    for i in range(size + 1):
        for dx in (-i, i):
            cv.put(x + dx, y + i, shade(pal, 5 - i + off))
            cv.put(x + dx, y + i + 1, shade(pal, 2 + off), over=False)


def cross(cv, pal, x, y, arm, age):
    off = fade_level(age)
    for i in range(-arm, arm + 1):
        lvl = 5 if i == 0 else 4 if abs(i) < arm else 3
        cv.put(x + i, y, shade(pal, lvl + off))
        cv.put(x, y + i, shade(pal, lvl + off))
    for i in range(-arm, arm + 1):                         # dark rim
        for dx, dy in ((i, -1), (i, 1), (-1, i), (1, i)):
            if abs(dx) > arm or abs(dy) > arm:
                continue
            cv.put(x + dx, y + dy, shade(pal, 1 + off), over=False)


def star(cv, pal, x, y, size, age):
    off = fade_level(age)
    cv.put(x, y, shade(pal, 5 + off))
    for i in range(1, size + 1):
        for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            cv.put(x + dx, y + dy, shade(pal, 5 - i + off))


def flame(cv, pal, side, q, phase):
    """flame tongue climbing one flank, outside the body box"""
    x0 = CX + side * 10
    bottom = FY - 1 - q * 16
    length = 14 * (1 - q * .45)
    for i in range(int(length)):
        t = i / max(length - 1, 1)
        y = bottom - i
        x = x0 + side * 1.2 * math.sin(i * .55 - q * 9 + phase)
        width = 2.6 * (1 - t) + .4
        for dx in range(-int(width), int(width) + 1):
            if abs(dx) > width:
                continue
            edge = abs(dx) >= width - 1
            lvl = (1 if edge else 4 if t < .55 else 5) + fade_level(q)
            cv.put(x + dx, y, shade(pal, lvl))


def wisp(cv, pal, side, q, phase):
    """spiralling ribbon with leaf tips climbing one flank"""
    y_top = FY - 3 - q * 22
    y_bot = min(FY - 1, y_top + 14)
    for yy in range(int(y_top), int(y_bot) + 1):
        t = (yy - y_top) / max(y_bot - y_top, 1)          # 0 at the head of the ribbon
        x = CX + side * (10 + 2.2 * math.sin(yy * .45 + q * 7 + phase))
        lvl = (5 if t < .25 else 4 if t < .6 else 2) + fade_level(q)
        cv.put(x, yy, shade(pal, lvl))
        cv.put(x + side, yy, shade(pal, lvl - 2), over=False)
    # leaf at the head
    hx = CX + side * (10 + 2.2 * math.sin(y_top * .45 + q * 7 + phase))
    for dx, dy, l in ((0, -1, 5), (-1, 0, 4), (1, 0, 4), (0, -2, 3)):
        cv.put(hx + dx, y_top + dy, shade(pal, l + fade_level(q)))


def pillar(cv, pal, side, q):
    """column of light rising at one flank"""
    x0 = CX + side * 10
    top = FY - 2 - 26 * min(1, q * 1.6)
    bottom = FY - 1 - max(0, q - .45) * 40                 # bottom lifts off as it fades
    for y in range(int(top), int(bottom) + 1):
        t = (y - top) / max(bottom - top, 1)
        core = (5 if t < .3 else 4) + fade_level(q)
        cv.put(x0, y, shade(pal, core))
        cv.put(x0 - 1, y, shade(pal, core - 2))
        cv.put(x0 + 1, y, shade(pal, core - 2))
    cv.put(x0, top - 1, shade(pal, 5 + fade_level(q)))


def motes(cv, pal, q, seed, count=5):
    for k in range(count):
        mq = (q * 1.3 + k / count + seed) % 1.0
        side = 1 if k % 2 else -1
        x = CX + side * (13 + (k * 3) % 5)
        y = FY - 4 - mq * 24
        cv.put(x, y, shade(pal, (5 if mq < .6 else 3) + fade_level(q)))


def frame(kind, f):
    pal = PALETTES[kind]
    cv = Canvas()
    t = (f + .5) / FRAMES
    q = (t - RISE_START) / (1 - RISE_START) if t >= RISE_START else None
    ring(cv, pal, t, kind)
    if q is not None:
        if kind == "Attack":
            flame(cv, pal, -1, q, 0.0)
            flame(cv, pal, 1, q, 1.7)
            for k, (dx, start) in enumerate(((-5, 0.0), (5, .14), (0, .3))):
                age = (q - start) / (1 - start)
                if 0 <= age < 1:
                    chevron(cv, pal, CX + dx, FY - 16 - age * 18, 3 if age < .5 else 2, age)
            motes(cv, pal, q, .1, 4)
        elif kind == "Health":
            wisp(cv, pal, -1, q, 0.0)
            wisp(cv, pal, 1, q, 2.1)
            for dx, start in ((-12, 0.0), (12, .12), (-4, .26), (5, .38)):
                age = (q - start) / (1 - start)
                if 0 <= age < 1:
                    cross(cv, pal, CX + dx, FY - 12 - age * 20, 2 if age < .6 else 1, age)
            motes(cv, pal, q, .3, 4)
        elif kind == "Revive":
            flame(cv, pal, -1, q, 0.4)
            flame(cv, pal, 1, q, 2.3)
            wisp(cv, pal, -1, max(0, q - .05), 1.2)
            wisp(cv, pal, 1, max(0, q - .05), 3.1)
            for dx, start in ((-4, .04), (4, .18), (0, .32)):
                age = (q - start) / (1 - start)
                if 0 <= age < 1:
                    chevron(cv, pal, CX + dx, FY - 17 - age * 18, 2, age)
            for sx, sy, start in ((-13, 27, .02), (13, 23, .18), (-6, 13, .36), (7, 10, .50)):
                age = (q - start) / .38
                if 0 <= age < 1:
                    star(cv, pal, CX + sx, sy, 2 if .22 < age < .78 else 1, age)
            motes(cv, pal, q, .55, 6)
        else:
            pillar(cv, pal, -1, q)
            pillar(cv, pal, 1, max(0, q - .06))
            for k, (dx, start) in enumerate(((-4, .05), (4, .2))):
                age = (q - start) / (1 - start)
                if 0 <= age < 1:
                    if k == 0:
                        chevron(cv, pal, CX + dx, FY - 18 - age * 16, 2, age)
                    else:
                        cross(cv, pal, CX + dx, FY - 16 - age * 16, 2 if age < .6 else 1, age)
            for k, (sx, sy, start) in enumerate(((-14, 28, 0.0), (14, 22, .2), (-7, 12, .4), (9, 8, .55))):
                age = (q - start) / .35
                if 0 <= age < 1:
                    star(cv, pal, CX + sx, sy, 2 if .25 < age < .75 else 1, age)
    # late frames dissolve with a fixed hash dither instead of whole stripes
    d = max(0.0, (t - .72) / .28) * .75
    if d > 0:
        for (x, y) in list(cv.px):
            if ((x * 73856093) ^ (y * 19349663)) % 997 / 997.0 < d:
                del cv.px[(x, y)]
    return cv.image()


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "StatIncreaseVfx")
    os.makedirs(dst, exist_ok=True)
    for kind in PALETTES:
        sheet = Image.new("RGBA", (W * G * FRAMES, H * G), (0, 0, 0, 0))
        for f in range(FRAMES):
            sheet.alpha_composite(frame(kind, f), (W * G * f, 0))
        sheet.save(os.path.join(dst, kind + ".png"))
    print("wrote", dst)


if __name__ == "__main__":
    main()
