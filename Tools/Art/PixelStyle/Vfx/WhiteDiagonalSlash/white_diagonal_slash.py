#!/usr/bin/env python3
"""White Diagonal Sword Slash VFX (오른쪽 위 -> 왼쪽 아래 하얀 검흔) in After333 pixel style.

6 frames laid out horizontally, 512x512 cells (native 64x64, x8 nearest),
matching the existing 6-frame horizontal VFX runner layout (3072x512).
No sword is drawn — only the pure white/silver slash arc appearing along a
top-right to bottom-left diagonal trajectory and fading away.
ENDESGA 64 colours, binary alpha, no black outline (light/energy VFX).

  py Tools/Art/PixelStyle/Vfx/WhiteDiagonalSlash/white_diagonal_slash.py [out_dir]

Default out_dir: TempBuild/WhiteDiagonalSlashVfx. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE, FRAMES = 64, 8, 6

COL = {
    "w": (0xff, 0xff, 0xff),   # pure bright white core
    "s": (0xc7, 0xcf, 0xdd),   # cool white-silver edge
    "S": (0x92, 0xa1, 0xb9),   # faint silver fade
}

# Quadratic Bezier arc from top-right to bottom-left (slight natural sword-sweep curve)
P0 = (54.0, 10.0)   # top-right start
P1 = (27.0, 27.0)   # slight upper-left bow for dynamic downward-left cut
P2 = (10.0, 54.0)   # bottom-left end


def bezier(t):
    u = 1.0 - t
    x = u * u * P0[0] + 2 * u * t * P1[0] + t * t * P2[0]
    y = u * u * P0[1] + 2 * u * t * P1[1] + t * t * P2[1]
    return x, y


def bezier_normal(t):
    # Tangent derivative
    dx = 2 * (1 - t) * (P1[0] - P0[0]) + 2 * t * (P2[0] - P1[0])
    dy = 2 * (1 - t) * (P1[1] - P0[1]) + 2 * t * (P2[1] - P1[1])
    length = math.hypot(dx, dy) or 1.0
    # Unit normal pointing toward the trailing (upper-left / convex) side
    return -dy / length, dx / length


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = int(round(x)), int(round(y))
        if 1 <= xi < NATIVE - 1 and 1 <= yi < NATIVE - 1:
            self.c[yi, xi] = col

    def spark(self, x, y, col="w", cross=False):
        self.put(x, y, col)
        if cross:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                self.put(x + dx, y + dy, "s")

    def draw_slash_arc(self, t0, t1, max_w, core_ratio=0.58, peak_pos=0.62,
                       colors=("S", "s", "w"), steps=140):
        """Draw a tapered crescent slash along bezier[t0..t1].
        The leading (concave/lower-right) edge is razor sharp; width blooms toward
        the trailing (upper-left) side for a classic anime/pixel sword trail look.
        """
        c_outer, c_mid, c_core = colors
        # Paint outer -> mid -> core so brighter layers always sit cleanly on top
        layers = [
            (1.00, c_outer),
            (0.76, c_mid),
            (core_ratio, c_core),
        ]
        for width_scale, col in layers:
            if not col:
                continue
            for i in range(steps + 1):
                u = i / steps
                t = t0 + (t1 - t0) * u
                # Tapered profile: sharp at both ends, fullest at peak_pos
                if u <= peak_pos:
                    env = math.sin((u / max(1e-6, peak_pos)) * math.pi * 0.5) ** 1.15
                else:
                    env = math.sin(((1.0 - u) / max(1e-6, 1.0 - peak_pos)) * math.pi * 0.5) ** 1.4
                w = max_w * env * width_scale
                if w < 0.25:
                    continue
                bx, by = bezier(t)
                nx, ny = bezier_normal(t)
                # Offset slightly so the front (cutting) edge aligns across all layers
                # Front edge is at offset -0.35 * max_w * env; thickness extends in +normal direction
                front = -0.30 * max_w * env
                samples = max(1, int(math.ceil(w * 3)))
                for k in range(samples + 1):
                    off = front + (k / samples) * w
                    self.put(bx + nx * off, by + ny * off, col)


def frames():
    out = []

    # 0: Initial fast entry from top-right
    f = Frame()
    f.draw_slash_arc(0.00, 0.42, max_w=3.2, core_ratio=0.55, peak_pos=0.72,
                     colors=("", "s", "w"))
    f.spark(48, 12, "w")
    f.spark(41, 17, "s")
    out.append(f.c)

    # 1: Sweeping rapidly through center toward bottom-left
    f = Frame()
    f.draw_slash_arc(0.03, 0.80, max_w=6.2, core_ratio=0.60, peak_pos=0.68,
                     colors=("S", "s", "w"))
    f.spark(46, 13, "s")
    f.spark(26, 30, "w")
    f.spark(19, 41, "w")
    out.append(f.c)

    # 2: Full diagonal slash peak (top-right to bottom-left, crisp bright crescent)
    f = Frame()
    f.draw_slash_arc(0.06, 1.00, max_w=7.6, core_ratio=0.62, peak_pos=0.58,
                     colors=("S", "s", "w"))
    f.spark(44, 15, "w")
    f.spark(22, 34, "w")
    f.spark(14, 47, "s")
    out.append(f.c)

    # 3: Tail retracts from top-right, slash narrows into a razor-sharp white scar
    f = Frame()
    f.draw_slash_arc(0.20, 1.00, max_w=4.4, core_ratio=0.52, peak_pos=0.52,
                     colors=("S", "s", "w"))
    f.spark(43, 18, "s")
    f.spark(28, 35, "w")
    f.spark(16, 44, "w")
    out.append(f.c)

    # 4: Breaking apart into sleek fading slivers along the cut
    f = Frame()
    f.draw_slash_arc(0.30, 0.56, max_w=2.0, core_ratio=0.45, peak_pos=0.50,
                     colors=("", "S", "s"))
    f.draw_slash_arc(0.62, 0.96, max_w=2.4, core_ratio=0.48, peak_pos=0.50,
                     colors=("S", "s", "w"))
    f.spark(38, 22, "s")
    f.spark(25, 39, "w")
    f.spark(13, 50, "s")
    out.append(f.c)

    # 5: Faint afterimage flecks disappearing
    f = Frame()
    f.draw_slash_arc(0.45, 0.60, max_w=1.1, core_ratio=0.40, peak_pos=0.50,
                     colors=("", "", "S"))
    f.draw_slash_arc(0.76, 0.94, max_w=1.3, core_ratio=0.45, peak_pos=0.50,
                     colors=("", "S", "s"))
    f.spark(27, 34, "s")
    f.spark(17, 46, "w")
    f.spark(11, 52, "S")
    out.append(f.c)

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
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "WhiteDiagonalSlashVfx")
    os.makedirs(out, exist_ok=True)
    img = to_image(frames())
    img.save(os.path.join(out, "WhiteDiagonalSlashSheet_64.png"))
    big = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    big.save(os.path.join(out, "WhiteDiagonalSlashSheet.png"))
    print("wrote", os.path.join(out, "WhiteDiagonalSlashSheet.png"), big.size)


if __name__ == "__main__":
    main()
