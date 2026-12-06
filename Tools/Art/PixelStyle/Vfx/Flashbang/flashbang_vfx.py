#!/usr/bin/env python3
"""Flashbang explosion & blinding flash VFX (섬광탄 폭발 번쩍임) in After333 pixel style.

6 frames laid out horizontally, 512x512 cells (native 64x64, x8 nearest),
matching the existing 6-frame horizontal VFX sheet layout (3072x512).
ENDESGA 64 colours, binary alpha, 1px #000000 outline on the grenade body,
un-outlined bright light rays/sparkles for crisp additive-like flash readability.

  py Tools/Art/PixelStyle/Vfx/Flashbang/flashbang_vfx.py [out_dir]

Default out_dir: TempBuild/FlashbangVfx. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE, FRAMES = 64, 8, 6
C = 32  # effect centre

COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # blinding white flash core
    "C": (0x94, 0xfd, 0xff),   # cool cyan-white flash rim
    "y": (0xff, 0xeb, 0x57),   # bright yellow flash
    "Y": (0xff, 0xc8, 0x25),   # warm gold flash
    "o": (0xff, 0xa2, 0x14),   # amber spark
    "s": (0xc7, 0xcf, 0xdd),   # steel light (lever/ring)
    "S": (0x92, 0xa1, 0xb9),   # steel mid
    "d": (0x65, 0x73, 0x92),   # steel dark
    "g": (0x85, 0x85, 0x85),   # olive-grey highlight
    "G": (0x5d, 0x5d, 0x5d),   # canister mid
    "D": (0x3d, 0x3d, 0x3d),   # canister dark
    "b": (0x1b, 0x1b, 0x1b),   # canister deep shadow
}

# Hand-cleaned 19x24 native pixel art of the uploaded flashbang grenade.
GRENADE = [
    "......KKKKKK.......",
    ".....KsssSSdKK.....",
    "..KKKKssSSdsssK....",
    ".KsKKsSSdSKsddK....",
    ".KsKKsSSdKKddK.....",
    ".KKKKssSdKdddKK....",
    "...KsKSSdKddddKK...",
    "...KsKSSdKddgddK...",
    "...KsKSSdKgggggKK..",
    "...KsKSSdKGGGGDDK..",
    "...KsKSSdKGgGGGDK..",
    "...KsKSSdKGGGGDDK..",
    "...KsKSSdKDDDDDDK..",
    "...KsKSSdKyyyyyyK..",
    "...KsKSSdKywwwwyK..",
    "...KsKSSdKywwwwyK..",
    "...KsKSSdKyyyyyyK..",
    "...KKKKKKKGGGGDDK..",
    ".....KDDGGgGGGDDK..",
    ".....KDDGGGGGGDDK..",
    ".....KDDGGgGGGDDK..",
    ".....KbbDDDDDDbbK..",
    "......KDDDDDDDDK...",
    ".......KKKKKKKK....",
]

# Frame 1: lever pops slightly, glowing band flares bright white-yellow
GRENADE_PRIMED = [
    "......KKKKKK.......",
    ".....KwwwssSKK.....",
    ".KKKKKssSSdsssK....",
    "KsKKKsSSdSKsddK....",
    "KsKKKsSSdKKddK.....",
    ".KKKKssSdKdddKK....",
    "...KsKSSdKddddKK...",
    "...KsKSSdKddgddK...",
    "...KsKSSdKgggggKK..",
    "...KsKSSdKGGGGDDK..",
    "...KsKSSdKywwwwyK..",
    "...KsKSSdKwwwwwwK..",
    "...KsKSSdKwwwwwwK..",
    "...KsKSSdKwwwwwwK..",
    "...KsKSSdKwwwwwwK..",
    "...KsKSSdKwwwwwwK..",
    "...KsKSSdKwwwwwwK..",
    "...KKKKKKKywwwwyK..",
    ".....KDDGyyyyyyDK..",
    ".....KDDGGGGGGDDK..",
    ".....KDDGGgGGGDDK..",
    ".....KbbDDDDDDbbK..",
    "......KDDDDDDDDK...",
    ".......KKKKKKKK....",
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

    def disc(self, cx, cy, r, col):
        r2 = r * r
        for y in range(int(cy - r) - 1, int(cy + r) + 2):
            for x in range(int(cx - r) - 1, int(cx + r) + 2):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r2:
                    self.put(x, y, col)

    def ring(self, cx, cy, r, thickness, col):
        r_in = max(0.0, r - thickness) ** 2
        r_out = r ** 2
        for y in range(int(cy - r) - 1, int(cy + r) + 2):
            for x in range(int(cx - r) - 1, int(cx + r) + 2):
                d2 = (x - cx) ** 2 + (y - cy) ** 2
                if r_in <= d2 <= r_out:
                    self.put(x, y, col)

    def ray(self, cx, cy, deg, length, base_w, col):
        a = math.radians(deg)
        ca, sa = math.cos(a), math.sin(a)
        nx, ny = -sa, ca
        steps = int(length * 2) + 1
        for k in range(steps):
            t = k / max(1, steps - 1)
            hw = base_w * (1.0 - t)
            px, py = cx + ca * length * t, cy + sa * length * t
            for s in np.linspace(-hw, hw, max(1, int(hw * 4) + 1)):
                self.put(px + nx * s, py + ny * s, col)

    def star4(self, cx, cy, arm, col, core="w"):
        for d in range(1, arm + 1):
            c = core if d <= max(1, arm // 2) else col
            self.put(cx + d, cy, c)
            self.put(cx - d, cy, c)
            self.put(cx, cy + d, c)
            self.put(cx, cy - d, c)
        self.put(cx, cy, core)


def starburst(fr, cx, cy, main_len, diag_len, core_r, ring_r=0, rot_deg=0.0,
              rim="y", outer="Y", core="w", diag_col="C"):
    if ring_r > 0:
        fr.ring(cx, cy, ring_r, 1.3, outer)
    # Outer rim rays then bright white inner rays
    for a in (0, 90, 180, 270):
        fr.ray(cx, cy, a + rot_deg, main_len, 3.0, rim)
    for a in (45, 135, 225, 315):
        fr.ray(cx, cy, a + rot_deg, diag_len, 2.0, diag_col)
    fr.disc(cx, cy, core_r + 1.5, rim)
    for a in (0, 90, 180, 270):
        fr.ray(cx, cy, a + rot_deg, main_len * 0.78, 1.7, core)
    for a in (45, 135, 225, 315):
        fr.ray(cx, cy, a + rot_deg, diag_len * 0.72, 1.1, core)
    fr.disc(cx, cy, core_r, core)


def frames():
    out = []
    # 0: Flashbang appears, glowing yellow band & subtle glints
    f = Frame()
    f.blit(GRENADE, 22, 22)
    f.star4(18, 25, 2, "y")
    f.star4(45, 34, 2, "y")
    out.append(f.c)

    # 1: Primed & swelling flash inside, short initial light spikes
    f = Frame()
    f.blit(GRENADE_PRIMED, 22, 22)
    f.star4(34, 35, 7, "y", "w")
    f.star4(16, 23, 3, "y", "w")
    f.star4(47, 37, 3, "y", "w")
    out.append(f.c)

    # 2: BLINDING FLASH PEAK 1 (large cross + diagonal cyan-white rays + shockwave)
    f = Frame()
    starburst(f, C, C, main_len=27, diag_len=19, core_r=8.5, ring_r=20, rot_deg=0.0,
              rim="y", outer="Y", core="w", diag_col="C")
    for sx, sy, c in [(12, 14, "y"), (52, 16, "y"), (14, 50, "C"), (50, 49, "y")]:
        f.star4(sx, sy, 2, c)
    out.append(f.c)

    # 3: SECOND FLASH PULSE (rotated 22.5 deg + expanding outer shockwave ring)
    f = Frame()
    f.ring(C, C, 26, 1.3, "C")
    starburst(f, C, C, main_len=25, diag_len=18, core_r=6.5, ring_r=15, rot_deg=22.5,
              rim="Y", outer="y", core="w", diag_col="y")
    for sx, sy, c in [(10, 22, "w"), (54, 42, "w"), (22, 54, "y"), (42, 10, "y")]:
        f.star4(sx, sy, 3, c)
    out.append(f.c)

    # 4: Expanding light rings + twinkling star glints + small debris motes
    f = Frame()
    f.ring(C, C, 27, 1.1, "y")
    starburst(f, C, C, main_len=14, diag_len=9, core_r=3.5, ring_r=0, rot_deg=0.0,
              rim="y", outer="Y", core="w", diag_col="C")
    for sx, sy, arm, c in [
        (16, 18, 3, "y"), (48, 17, 3, "C"), (15, 45, 3, "C"), (49, 46, 3, "y"),
        (32, 10, 2, "w"), (32, 54, 2, "w"), (10, 32, 2, "y"), (54, 32, 2, "y"),
    ]:
        f.star4(sx, sy, arm, c)
    out.append(f.c)

    # 5: Dissipating sparkles & afterimage motes
    f = Frame()
    f.star4(C, C, 4, "y", "w")
    for sx, sy, arm, c in [
        (18, 19, 2, "y"), (46, 20, 2, "C"), (19, 44, 2, "C"), (45, 45, 2, "y"),
        (25, 13, 1, "w"), (40, 50, 1, "y"), (13, 35, 1, "w"), (51, 29, 1, "y"),
    ]:
        f.star4(sx, sy, arm, c)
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
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "FlashbangVfx")
    os.makedirs(out, exist_ok=True)
    img = to_image(frames())
    img.save(os.path.join(out, "FlashbangSheet_64.png"))
    big = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    big.save(os.path.join(out, "FlashbangSheet.png"))
    print("wrote", os.path.join(out, "FlashbangSheet.png"), big.size)


if __name__ == "__main__":
    main()
