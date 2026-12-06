#!/usr/bin/env python3
"""Poison fang bite VFX (독니 깨물기) in the After333 paid-pack pixel style.

6 frames laid out horizontally, 512x512 cells (native 64x64, x8 nearest), so the
sheet matches the existing horizontal 6-frame claw-slash VFX runner layout.
ENDESGA 64 colours, binary alpha, 1px #000000 outline on fangs and poison blobs.
The effect is centred in the cell (played over the target's impact point).

  py Tools/Art/PixelStyle/Vfx/PoisonFangBite/poison_fang_bite.py [out_dir]

Default out_dir: TempBuild/PoisonFangBiteVfx. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE, FRAMES = 64, 8, 6
C = 32  # bite centre
COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # tooth highlight / snap flash
    "t": (0xf9, 0xe6, 0xcf),   # tooth
    "v": (0xc7, 0xcf, 0xdd),   # tooth shade
    "m": (0x92, 0xa1, 0xb9),   # tooth deep shade
    "j": (0x89, 0x1e, 0x2b),   # jaw / gum dark
    "J": (0xc4, 0x24, 0x30),   # gum
    "L": (0xd3, 0xfc, 0x7e),   # poison highlight
    "l": (0x99, 0xe6, 0x5f),   # poison light
    "p": (0x5a, 0xc5, 0x4f),   # poison
    "P": (0x33, 0x98, 0x4b),   # poison dark
    "q": (0x1e, 0x6f, 0x50),   # poison deep
    "u": (0x93, 0x38, 0x8f),   # toxic purple accent
    "U": (0xca, 0x52, 0xc9),
}


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)
        self.loose = set()  # pixels that stay un-outlined (sparks)

    def put(self, x, y, col, loose=False):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < NATIVE and 0 <= y < NATIVE:
            self.c[y, x] = col
            if loose:
                self.loose.add((x, y))

    def finish(self):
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
        return out


def fang(fr, bx, base_y, length, half_w, down, poison_tip=True, lean=0.0):
    """Triangular tooth. down=True points downward (upper jaw)."""
    s = 1 if down else -1
    for k in range(int(length) + 1):
        t = k / max(1.0, length)
        hw = half_w * (1 - t) ** 0.9
        y = base_y + s * k
        cx = bx + lean * k
        for x in range(int(math.floor(cx - hw)), int(math.ceil(cx + hw)) + 1):
            if abs(x - cx) <= hw + 0.25:
                rel = (x - (cx - hw)) / max(0.5, 2 * hw)
                col = "t"
                if rel < 0.3:
                    col = "w" if t < 0.6 else "t"
                elif rel > 0.72:
                    col = "m" if rel > 0.88 else "v"
                if poison_tip and t > 0.7:
                    col = "l" if rel < 0.5 else "p"
                fr.put(x, y, col)


def jaw(fr, top, opening, alpha_scale=1.0, poison=True):
    """Upper jaw above C-opening, lower jaw below C+opening (opening in art px)."""
    up = C - opening
    lo = C + opening
    clamp = opening <= 4
    u_len = 8 if clamp else 9
    l_len = 6 if clamp else 7
    # lower gum arc + lower teeth
    for x in range(C - 13, C + 14):
        d = (x - C) / 13.0
        arc = int(round(3 * d * d))
        fr.put(x, lo + 1 - arc, "J")
        fr.put(x, lo + 2 - arc, "j")
    for bx, ln, hw, lean in [(C - 6, l_len, 2.1, 0.12), (C + 6, l_len, 2.1, -0.12)]:
        d = (bx - C) / 13.0
        fang(fr, bx, lo - int(round(3 * d * d)), ln, hw, False, poison, lean)
    for bx in (C - 10, C - 2, C + 2, C + 10):
        d = (bx - C) / 13.0
        fang(fr, bx, lo - int(round(3 * d * d)), 2, 1.2, False, False)
    # upper gum arc + upper teeth (drawn second so upper canines overlap lower gum cleanly)
    for x in range(C - 13, C + 14):
        d = (x - C) / 13.0
        arc = int(round(3 * d * d))
        fr.put(x, up - 1 + arc, "J")
        fr.put(x, up - 2 + arc, "j")
    for bx, ln, hw, lean in [(C - 9, u_len, 2.4, 0.15), (C + 9, u_len, 2.4, -0.15)]:
        d = (bx - C) / 13.0
        fang(fr, bx, up + int(round(3 * d * d)), ln, hw, True, poison, lean)
    for bx in (C - 4, C, C + 4):
        d = (bx - C) / 13.0
        fang(fr, bx, up + int(round(3 * d * d)), 3, 1.4, True, False)


def blob(fr, cx, cy, rx, ry, purple=False):
    base, hi, lo, deep = ("U", "w", "u", "u") if purple else ("p", "L", "P", "q")
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            nx, ny = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            if nx * nx + ny * ny <= 1.0:
                col = base
                if nx < -0.1 and ny < -0.2:
                    col = hi if (nx * nx + ny * ny) < 0.45 else ("l" if not purple else base)
                elif ny > 0.45:
                    col = deep if ny > 0.8 and not purple else lo
                fr.put(x, y, col)


def drop(fr, x, y, size=1, purple=False):
    if size <= 1:
        fr.put(x, y, "U" if purple else "l")
        fr.put(x, y + 1, "u" if purple else "P")
    else:
        blob(fr, x, y, size * 0.9, size, purple)


def splash_ring(fr, radius, count, size, fall=0.0, phase=0.0, purple_every=0):
    for i in range(count):
        a = phase + i * 2 * math.pi / count
        x = C + math.cos(a) * radius
        y = C + math.sin(a) * radius * 0.8 + fall
        purple = purple_every and i % purple_every == 0
        drop(fr, x, y, size, purple)


def snap_lines(fr, length):
    for a in range(0, 360, 45):
        if a in (90, 270):
            continue
        r = math.radians(a)
        for k in range(14, 14 + length):
            fr.put(C + math.cos(r) * k, C + math.sin(r) * k * 0.8, "w", loose=True)


def frames():
    out = []
    f = Frame()  # 0: jaws appear wide open
    jaw(f, 0, 16, poison=False)
    out.append(f.finish())
    f = Frame()  # 1: closing fast, poison beads on fang tips
    jaw(f, 0, 9)
    out.append(f.finish())
    f = Frame()  # 2: SNAP - teeth interlock, impact lines
    jaw(f, 0, 2)
    snap_lines(f, 4)
    out.append(f.finish())
    f = Frame()  # 3: venom bursts out of the bite
    blob(f, C, C, 7, 4.5)
    jaw(f, 0, 2)
    splash_ring(f, 13, 6, 2, phase=0.3, purple_every=3)
    snap_lines(f, 2)
    out.append(f.finish())
    f = Frame()  # 4: jaws gone, venom splat spreads and drips
    blob(f, C, C, 9, 5)
    blob(f, C - 6, C + 5, 3, 3)
    blob(f, C + 5, C + 6, 2.5, 3.5)
    splash_ring(f, 18, 8, 1.6, fall=2, phase=0.1, purple_every=4)
    out.append(f.finish())
    f = Frame()  # 5: dissipating droplets and bubbles
    blob(f, C - 3, C + 3, 4, 2.5)
    blob(f, C + 5, C + 7, 2, 2.5)
    splash_ring(f, 21, 6, 1, fall=6, phase=0.5, purple_every=3)
    for bx, by in [(C - 8, C - 6), (C + 9, C - 4), (C + 1, C - 9)]:  # bubbles
        for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
            f.put(bx + dx, by + dy, "l")
    out.append(f.finish())
    return out


def to_image(fs):
    sheet = np.zeros((NATIVE, NATIVE * len(fs), 4), np.uint8)
    for i, fr in enumerate(fs):
        for y in range(NATIVE):
            for x in range(NATIVE):
                if fr[y, x]:
                    sheet[y, i * NATIVE + x] = (*COL[fr[y, x]], 255)
    return Image.fromarray(sheet, "RGBA")


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "PoisonFangBiteVfx")
    os.makedirs(out, exist_ok=True)
    img = to_image(frames())
    img.save(os.path.join(out, "PoisonFangBiteSheet_64.png"))
    big = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    big.save(os.path.join(out, "PoisonFangBiteSheet.png"))
    print("wrote", os.path.join(out, "PoisonFangBiteSheet.png"), big.size)


if __name__ == "__main__":
    main()
