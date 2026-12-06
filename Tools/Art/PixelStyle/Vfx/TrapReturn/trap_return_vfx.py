#!/usr/bin/env python3
"""트랩: 리턴(TrapReturn) teleport VFX sheets in the After333 pixel style.

The returned attacker is wrapped in sky-blue mana, then blinks away like a teleport.
Authored on the unit grid (native 64px, ground y=61, centre x=32, x8 -> 512px cells) so it
overlays the unit cell 1:1. ENDESGA 64 cyan/blue, alpha 0/255, no outline (energy effect).

  Surround.png  6 frames  mana ring orbits the feet, streaks and sparks rise around the body
  Vanish.png    6 frames  light pillar narrows to a line, flashes, sparkles fly up and fade

  py Tools/Art/PixelStyle/Vfx/TrapReturn/trap_return_vfx.py [out_dir]

Default out_dir: TempBuild/TrapReturnVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

N, SCALE, GROUND, CX = 64, 8, 61, 32
DEEP = (0x00, 0x69, 0xaa)
BLUE = (0x00, 0x98, 0xdc)
CYAN = (0x00, 0xcd, 0xf9)
SKY = (0x0c, 0xf1, 0xff)
PALE = (0x94, 0xfd, 0xff)
WHITE = (0xff, 0xff, 0xff)


class Canvas:
    def __init__(self):
        self.px = {}

    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < N and 0 <= y < N:
            self.px[(x, y)] = c

    def spark(self, x, y, big=False):
        self.put(x, y, WHITE)
        if big:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                self.put(x + dx, y + dy, SKY)

    def image(self):
        img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            img.putpixel((x, y), c + (255,))
        return img.resize((N * SCALE, N * SCALE), Image.NEAREST)


def ring(c, cy, rx, ry, phase, front_only=False, thick=1):
    """Elliptical mana ring; the front half is brighter, a bright arc travels with the phase."""
    steps = int(rx * 8)
    for k in range(steps):
        a = 2 * math.pi * k / steps
        front = math.sin(a) > 0
        if front_only and not front:
            continue
        x, y = CX + rx * math.cos(a), cy + ry * math.sin(a)
        lead = (a / (2 * math.pi) - phase) % 1.0
        col = WHITE if lead < .06 else PALE if lead < .16 else (SKY if front else BLUE)
        for t in range(thick):
            c.put(x, y - t, col)


def streak(c, x, y0, length, col):
    for i in range(length):
        c.put(x, y0 - i, col if i > 0 else WHITE)


def surround_frame(f, frames=6):
    c = Canvas()
    p = f / frames
    grow = min(1.0, (f + 1) / 3)                       # ring opens over the first frames
    ring(c, GROUND - 2, 13 * grow + 2, 3.5 * grow + 1, p, thick=2)
    ring(c, GROUND - 12 - 2 * math.sin(2 * math.pi * p), 11 * grow + 1, 2.5 * grow + .5, (p + .5) % 1)
    for k in range(6):                                 # rising streaks around the body
        q = (p + k / 6) % 1.0
        side = -1 if k % 2 else 1
        x = CX + side * (8 + (k * 3) % 5)
        y = GROUND - 4 - 26 * q
        streak(c, x, y, 3 + int(3 * (1 - q)), SKY if q < .6 else CYAN)
    for k in range(5):                                 # sparks drifting up
        q = (p * 1.3 + k / 5) % 1.0
        c.spark(CX + 13 * math.sin(k * 2.1 + q * 4), GROUND - 8 - 30 * q, big=(k + f) % 3 == 0)
    return c.image()


def vanish_frame(f):
    c = Canvas()
    # pillar half-width shrinks to a line, then a flash and sparkles
    widths = [9, 6, 3, 1, 0, 0]
    w = widths[f]
    if w > 0:
        top = 22
        for y in range(top, GROUND + 1):
            wy = w if y >= top + 6 else max(0, round(w * (y - top + 1) / 7))   # tapered top
            for x in range(CX - wy, CX + wy + 1):
                r = abs(x - CX) / max(wy, 1)
                col = WHITE if r < .35 else PALE if r < .7 else SKY
                c.put(x, y, col)
        ring(c, GROUND - 1, w + 5, 2.5, f / 6, thick=1)
    if f == 3:                                         # line + cross flash
        for y in range(18, GROUND + 1):
            c.put(CX, y, WHITE)
        for d in range(1, 9):
            c.put(CX + d, 36, PALE if d < 6 else SKY)
            c.put(CX - d, 36, PALE if d < 6 else SKY)
    if f >= 3:                                         # sparkles burst upward and fade
        n = (10, 10, 7)[f - 3]
        spread = (6, 12, 16)[f - 3]
        for k in range(n):
            a = math.pi * (1.1 + .8 * k / max(1, n - 1))
            x = CX + math.cos(a) * spread * 1.2
            y = 36 + math.sin(a) * spread - (f - 3) * 4
            c.spark(x, y, big=(f < 5 and k % 3 == 0))
    if f == 0:
        ring(c, GROUND - 12, 12, 2.5, .2)
    return c.image()


def sheet(frames):
    img = Image.new("RGBA", (512 * len(frames), 512), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        img.alpha_composite(f, (512 * i, 0))
    return img


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "TrapReturnVfx")
    os.makedirs(dst, exist_ok=True)
    for name, frames in (("Surround", [surround_frame(f) for f in range(6)]),
                         ("Vanish", [vanish_frame(f) for f in range(6)])):
        path = os.path.join(dst, name + ".png")
        sheet(frames).save(path)
        print("wrote", path, len(frames))


if __name__ == "__main__":
    main()
