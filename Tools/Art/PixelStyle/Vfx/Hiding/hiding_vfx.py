#!/usr/bin/env python3
"""Hiding (은신) status VFX sheets in the After333 pixel style.

Dark grey-violet shadow smoke that hugs the feet of a hidden unit and sends thin
wisps up around its body. Native 64px canvas per frame, x8 nearest -> 512px cells,
ENDESGA 64 colours, alpha 0/255 only, no black outline (smoke/energy effect).
The unit's ground line is native y=61 (2 art px bottom margin) and its body centre x=32,
the same placement as standard unit sprites, so a full-cell overlay lines up.

  Loop.png    6 frames  loop while the unit stays hidden (12fps)
  Enter.png   5 frames  smoke rises and wraps the unit when Hiding starts
  Reveal.png  5 frames  smoke bursts outward and scatters when Hiding ends

  py Tools/Art/PixelStyle/Vfx/Hiding/hiding_vfx.py [out_dir]

Default out_dir: TempBuild/HidingVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

N, SCALE, GROUND, CX = 64, 8, 61, 32
SHADOW = (0x1a, 0x19, 0x32)    # deepest pool / strand roots
VIOLET = (0x3b, 0x14, 0x43)    # shadow body
PURPLE = (0x62, 0x24, 0x61)    # strand middle
MAUVE = (0x93, 0x38, 0x8f)     # strand tips
SPARK = (0xca, 0x52, 0xc9)     # drifting specks


class Canvas:
    def __init__(self):
        self.px = {}

    def put(self, x, y, color):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < N and 0 <= y <= GROUND:
            self.px[(x, y)] = color

    def image(self):
        img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            img.putpixel((x, y), c + (255,))
        return img.resize((N * SCALE, N * SCALE), Image.NEAREST)


def pool(c, half=12, phase=0.0, gap=0.0):
    """Flat shadow pool on the ground line: 3 rows, darker in the middle, wavy ends."""
    for dy, w, col in ((0, half, VIOLET), (-1, half - 2, VIOLET), (-2, half - 5, PURPLE)):
        wob = int(round(math.sin(2 * math.pi * (phase + dy * .3))))
        for x in range(CX - w + wob, CX + w + 1 + wob):
            if gap and (x * 13 + dy * 5 + int(phase * 7)) % 10 < gap * 10:
                continue
            c.put(x, GROUND + dy, col)
    for x in range(CX - half + 4, CX + half - 3):        # dark core under the unit
        c.put(x, GROUND, SHADOW)


def strand(c, base, height, phase, amp=1.2, period=9.0, top_cut=0.0):
    """Thin wavy shadow strand rising from the pool. top_cut hides its lower part (lifting off)."""
    if height <= 0:
        return
    for i in range(int(height)):
        t = i / max(1.0, height - 1)
        if t < top_cut:
            continue
        y = GROUND - 2 - i
        x = base + amp * math.sin(2 * math.pi * (i / period + phase))
        col = SHADOW if t < .2 else VIOLET if t < .5 else PURPLE if t < .82 else MAUVE
        c.put(x, y, col)
        if t < .3:                                       # thicker root
            c.put(x + (1 if base < CX else -1), y, VIOLET)


# strands on both sides of the body (face area x 27..37 stays clear)
STRANDS = [(20, 13, 0.00, -1), (24, 19, 0.35, 1), (40, 18, 0.60, -1), (44, 12, 0.15, 1)]


def specks(c, f, frames, n=4, height=30, spread=14):
    for k in range(n):
        p = (f / frames + k / n) % 1.0
        x = CX + spread * math.sin(k * 2.4 + p * 3) * (1 if k % 2 else -1)
        y = GROUND - 6 - height * p
        c.put(x, y, SPARK if p < .7 else MAUVE)


def loop_frame(f, frames=6):
    c = Canvas()
    ph = f / frames
    pool(c, phase=ph)
    for base, h, sp, side in STRANDS:
        h2 = h + round(1.5 * math.sin(2 * math.pi * (ph + sp)))
        strand(c, base, h2, ph + sp, amp=1.2 * side)
    specks(c, f, frames)
    return c.image()


def enter_frames():
    out = []
    # the pool spreads, strands shoot up past the head and wrap the body, then settle into the loop
    for f, (half, grow) in enumerate([(5, .0), (10, .6), (13, 1.5), (12, 1.2), (12, 1.0)]):
        c = Canvas()
        pool(c, half=half, phase=f / 5)
        for base, h, sp, side in STRANDS:
            strand(c, base, h * grow, f / 5 + sp, amp=(2.0 if f in (2, 3) else 1.2) * side)
        if f >= 3:
            specks(c, f, 5, n=2 + f - 3)
        out.append(c.image())
    return out


def reveal_frames():
    out = [loop_frame(0)]
    # strands lift off the ground and fly up and out as specks, the pool breaks up
    for f in range(1, 5):
        c = Canvas()
        if f <= 2:
            pool(c, half=12 - f * 3, phase=.5, gap=.3 * f)
        for base, h, sp, side in STRANDS:
            off = (base - CX) * .25 * f
            strand(c, base + off, h + 4 * f, sp + f * .2, amp=1.6 * side, top_cut=.25 * f)
        for k in range(6 + f):
            ang = math.pi * (1.1 + k / (5 + f) * .8)
            r = 8 + f * 5
            if (k + f) % 3 == 0 and f > 2:
                continue
            c.put(CX + math.cos(ang) * r * 1.3, GROUND - 10 + math.sin(ang) * r, SPARK if f < 3 else MAUVE)
        out.append(c.image())
    return out


def sheet(frames):
    img = Image.new("RGBA", (512 * len(frames), 512), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        img.alpha_composite(f, (512 * i, 0))
    return img


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "HidingVfx")
    os.makedirs(dst, exist_ok=True)
    for name, frames in (("Loop", [loop_frame(f) for f in range(6)]), ("Enter", enter_frames()),
                         ("Reveal", reveal_frames())):
        path = os.path.join(dst, name + ".png")
        sheet(frames).save(path)
        print("wrote", path, len(frames))


if __name__ == "__main__":
    main()
