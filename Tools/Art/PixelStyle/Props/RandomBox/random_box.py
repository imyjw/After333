#!/usr/bin/env python3
"""Random Box (랜덤박스: 마나/기/전력 중 1종 +3) in the After333 paid-pack pixel style.

Native 64x64 art canvas per frame, ENDESGA 64 colours, 1px #000000 outline,
binary alpha, x8 nearest upscale -> 512px cells (docs/pixel_art_style_guide.md).

Outputs:
  - RandomBox.png   (512x512, 1 frame closed iconic box)
  - Idle.png        (1024x512, 2 frames gentle mystery bounce + tri-resource glints)
  - Open.png        (2048x512, 4 frames shake -> crack glow -> lid pops -> tri-energy burst)
  - Open_Mana.png   (1024x512, 2 frames open box with Mana crystal +3 glow)
  - Open_Qi.png     (1024x512, 2 frames open box with Qi orb +3 glow)
  - Open_Power.png  (1024x512, 2 frames open box with Power lightning +3 glow)

  py Tools/Art/PixelStyle/Props/RandomBox/random_box.py [out_dir]

Default out_dir: TempBuild/RandomBoxPixel. Never writes into Assets/.
"""
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE = 64, 8
GROUND = 61  # 2 art px bottom margin (16 screen px)

COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # bright highlight
    # Box wood / metal body (rich mystery purple-brown + gold trim)
    "W": (0x8a, 0x48, 0x36),   # wood light
    "b": (0x5d, 0x2c, 0x28),   # wood dark
    "v": (0x62, 0x24, 0x61),   # mystery purple panel
    "V": (0x3b, 0x14, 0x43),   # mystery purple dark
    "u": (0x93, 0x38, 0x8f),   # mystery purple highlight
    "y": (0xff, 0xeb, 0x57),   # gold / power highlight
    "Y": (0xff, 0xc8, 0x25),   # gold trim / power
    "O": (0xff, 0xa2, 0x14),   # gold shade / power mid
    "o": (0xed, 0x76, 0x14),   # gold deep / power dark
    # Mana (blue-cyan)
    "c": (0x94, 0xfd, 0xff),
    "C": (0x00, 0xcd, 0xf9),
    "B": (0x00, 0x98, 0xdc),
    "d": (0x00, 0x69, 0xaa),
    # Qi (emerald-lime)
    "l": (0xd3, 0xfc, 0x7e),
    "g": (0x5a, 0xc5, 0x4f),
    "G": (0x33, 0x98, 0x4b),
    "e": (0x1e, 0x6f, 0x50),
    # Power accent
    "r": (0xff, 0x50, 0x00),
}

# Closed 26x23 mystery chest with gold rim, purple panels, tri-resource gems on lid, and bold '?' on front
BOX_CLOSED = [
    "....KKKKKKKKKKKKKKKKKK....",
    "...KYYYYYYYYYYYYYYYYYYK...",
    "..KYuuuvvvvvvvvvvvvvVYYK..",
    "..KYuvKCCKvvKggKvvKyyKYK..",
    "..KYuvKBBKvvKGGKvvKOOKYK..",
    "..KYvvKKKKvvKKKKvvKKKKYK..",
    ".KKYYYYYYYYYYYYYYYYYYYYKK.",
    ".KYYOYYYYYYYYYYYYYYYYOYYK.",
    ".KKKKKKKKKKKYYKKKKKKKKKKK.",
    ".KYVVvuuuuuKYYKuuuuuvVVYK.",
    ".KYVvvvvvKKKKKKvvvvvvVVYK.",
    ".KYVvvvvKyyyyyyKvvvvvVVYK.",
    ".KYVvvvvKyyKKyyKvvvvvVVYK.",
    ".KYVvvvvKKvvKyyKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVVvvvvvvvvvvvvvvvVVVYK.",
    ".KYYOYYYYYYYYYYYYYYYYOYYK.",
    "..KOOOOOOOOOOOOOOOOOOOOK..",
    "...KKKKKKKKKKKKKKKKKKKK...",
]

# Frame 1 of Open: lid cracked open 2px with blazing white-gold glow peeking out
BOX_CRACK = [
    "....KKKKKKKKKKKKKKKKKK....",
    "...KYYYYYYYYYYYYYYYYYYK...",
    "..KYuuuvvvvvvvvvvvvvVYYK..",
    "..KYuvKCCKvvKggKvvKyyKYK..",
    "..KYuvKBBKvvKGGKvvKOOKYK..",
    "..KYvvKKKKvvKKKKvvKKKKYK..",
    ".KKYYYYYYYYYYYYYYYYYYYYKK.",
    ".KyywwwwwwwwwwwwwwwwwwyyK.",
    ".KwwwwwwwwwwwwwwwwwwwwwwK.",
    ".KKKKKKKKKKKYYKKKKKKKKKKK.",
    ".KYVVvuuuuuKYYKuuuuuvVVYK.",
    ".KYVvvvvvKKKKKKvvvvvvVVYK.",
    ".KYVvvvvKyyyyyyKvvvvvVVYK.",
    ".KYVvvvvKyyKKyyKvvvvvVVYK.",
    ".KYVvvvvKKvvKyyKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVVvvvvvvvvvvvvvvvVVVYK.",
    ".KYYOYYYYYYYYYYYYYYYYOYYK.",
    "..KOOOOOOOOOOOOOOOOOOOOK..",
    "...KKKKKKKKKKKKKKKKKKKK...",
]

# Open chest (lid thrown back, bright glowing interior)
BOX_OPEN = [
    "...KKKKKKKKKKKKKKKKKKKK...",
    "..KYYYYYYYYYYYYYYYYYYYYK..",
    ".KYbbWWWWWWWWWWWWWWWWbbYK.",
    ".KYbWbbbbbbbbbbbbbbbbWbYK.",
    ".KYbWbbbbbbbbbbbbbbbbWbYK.",
    ".KYYYYYYYYYYYYYYYYYYYYYYK.",
    ".KbbwwwwwwwwwwwwwwwwwwbbK.",
    ".KbwwyyyywwwwwwwwyyyywwbK.",
    ".KYYYYYYYYYYKKYYYYYYYYYYK.",
    ".KYVVvuuuuuKYYKuuuuuvVVYK.",
    ".KYVvvvvvKKKKKKvvvvvvVVYK.",
    ".KYVvvvvKyyyyyyKvvvvvVVYK.",
    ".KYVvvvvKyyKKyyKvvvvvVVYK.",
    ".KYVvvvvKKvvKyyKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKKvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVvvvvvvvKyyKvvvvvvVVYK.",
    ".KYVvvvvvvvvKKvvvvvvvVVYK.",
    ".KYVVvvvvvvvvvvvvvvvVVVYK.",
    ".KYYOYYYYYYYYYYYYYYYYOYYK.",
    "..KOOOOOOOOOOOOOOOOOOOOK..",
    "...KKKKKKKKKKKKKKKKKKKK...",
]

# 3 small floating resource emblems (9x9 each) for the open result sheets
ICON_MANA = [
    "....K....",
    "...KcK...",
    "..KcwCK..",
    ".KccCCBK.",
    ".KcCCBBK.",
    ".KCBBBBK.",
    "..KBBdK..",
    "...KdK...",
    "....K....",
]

ICON_QI = [
    "..KKKKK..",
    ".KllggGK.",
    "KlwlgGGGK",
    "KlgggGGeK",
    "KggGGeeeK",
    ".KGeeeeK.",
    "..KKKKK..",
]

ICON_POWER = [
    "....KKK..",
    "...KyyK..",
    "..KyYOK..",
    ".KyYYOrK.",
    "KyyYOrKK.",
    "KKKKYOK..",
    "...KyrK..",
    "..KyOK...",
    "..KKK....",
]


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = int(round(x)), int(round(y))
        if 1 <= xi < NATIVE - 1 and 1 <= yi < NATIVE - 1:
            self.c[yi, xi] = col

    def blit(self, rows, ox, oy):
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    self.put(ox + x, oy + y, ch)

    def star(self, cx, cy, col, core="w", arm=2):
        self.put(cx, cy, core)
        for d in range(1, arm + 1):
            c = core if d == 1 and arm >= 2 else col
            self.put(cx + d, cy, c)
            self.put(cx - d, cy, c)
            self.put(cx, cy + d, c)
            self.put(cx, cy - d, c)


def make_closed(dy=0, dx=0, sparkle_phase=-1):
    f = Frame()
    ox = (NATIVE - len(BOX_CLOSED[0])) // 2 + dx
    oy = GROUND - len(BOX_CLOSED) + 1 + dy
    f.blit(BOX_CLOSED, ox, oy)
    if sparkle_phase == 0:
        f.put(16, 40, "C")
        f.put(47, 36, "g")
    elif sparkle_phase == 1:
        f.put(17, 37, "C")
        f.put(46, 40, "y")
        f.put(32, 33, "g")
    return f.c


def make_open_burst(stage):
    f = Frame()
    ox = (NATIVE - len(BOX_OPEN[0])) // 2
    if stage == 0:
        return make_closed(dy=0, dx=1, sparkle_phase=1)
    if stage == 1:
        oy = GROUND - len(BOX_CRACK) + 1
        f.blit(BOX_CRACK, ox, oy)
        f.put(17, 45, "y")
        f.put(47, 45, "y")
        f.star(32, 33, "y", arm=1)
        return f.c
    if stage == 2:
        oy = GROUND - len(BOX_OPEN) + 1
        f.blit(BOX_OPEN, ox, oy)
        # Rising outlined energy plume + tri-color sparkles
        for y in range(28, 43):
            f.put(25, y, "K")
            f.put(26, y, "C" if y % 2 else "c")
            f.put(27, y, "c" if y > 35 else "C")
            f.put(31, y - 2, "g")
            f.put(32, y - 2, "l" if y > 34 else "g")
            f.put(33, y - 2, "g")
            f.put(37, y, "y" if y > 35 else "Y")
            f.put(38, y, "Y" if y % 2 else "y")
            f.put(39, y, "K")
        for x in range(26, 39):
            for y in range(37, 43):
                f.put(x, y, "w" if y >= 39 else "y")
        f.put(26, 27, "K")
        f.put(32, 25, "K")
        f.put(38, 27, "K")
        f.star(21, 28, "C", arm=1)
        f.star(32, 20, "g", arm=1)
        f.star(43, 28, "y", arm=1)
        return f.c
    # stage == 3: Open chest with all three resource icons hovering above!
    oy = GROUND - len(BOX_OPEN) + 1
    f.blit(BOX_OPEN, ox, oy)
    f.blit(ICON_MANA, 15, 24)
    f.blit(ICON_QI, 28, 17)
    f.blit(ICON_POWER, 40, 24)
    f.star(32, 32, "y", arm=1)
    return f.c


def make_open_resource(kind, phase=0):
    f = Frame()
    ox = (NATIVE - len(BOX_OPEN[0])) // 2
    oy = GROUND - len(BOX_OPEN) + 1
    f.blit(BOX_OPEN, ox, oy)
    bob = -1 if phase == 1 else 0
    if kind == "Mana":
        # Replace interior glow to cyan-blue + 3 floating Mana crystals (for +3!)
        for y in range(oy + 6, oy + 8):
            for x in range(ox + 3, ox + 23):
                f.put(x, y, "w" if (oy + 6 == y and 7 <= x - ox <= 18) else "C")
        f.blit(ICON_MANA, 16, 26 + bob)
        f.blit(ICON_MANA, 27, 20 - bob)
        f.blit(ICON_MANA, 38, 26 + bob)
        f.star(22, 20, "C", arm=1 if phase else 2)
        f.star(43, 21, "c", arm=2 if phase else 1)
    elif kind == "Qi":
        for y in range(oy + 6, oy + 8):
            for x in range(ox + 3, ox + 23):
                f.put(x, y, "w" if (oy + 6 == y and 7 <= x - ox <= 18) else "g")
        f.blit(ICON_QI, 16, 27 + bob)
        f.blit(ICON_QI, 27, 21 - bob)
        f.blit(ICON_QI, 38, 27 + bob)
        f.star(22, 20, "g", arm=1 if phase else 2)
        f.star(43, 21, "l", arm=2 if phase else 1)
    else:  # Power
        for y in range(oy + 6, oy + 8):
            for x in range(ox + 3, ox + 23):
                f.put(x, y, "w" if (oy + 6 == y and 7 <= x - ox <= 18) else "y")
        f.blit(ICON_POWER, 16, 26 + bob)
        f.blit(ICON_POWER, 27, 20 - bob)
        f.blit(ICON_POWER, 38, 26 + bob)
        f.star(22, 20, "y", arm=1 if phase else 2)
        f.star(43, 21, "Y", arm=2 if phase else 1)
    return f.c


def to_image(fs):
    sheet = np.zeros((NATIVE, NATIVE * len(fs), 4), np.uint8)
    for i, fr in enumerate(fs):
        for y in range(NATIVE):
            for x in range(NATIVE):
                if fr[y, x]:
                    sheet[y, i * NATIVE + x] = (*COL[fr[y, x]], 255)
    return Image.fromarray(sheet, "RGBA")


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "RandomBoxPixel")
    os.makedirs(out, exist_ok=True)
    outputs = {
        "RandomBox": [make_closed(dy=0, sparkle_phase=-1)],
        "Idle": [make_closed(dy=0, sparkle_phase=0), make_closed(dy=-1, sparkle_phase=1)],
        "Open": [make_open_burst(0), make_open_burst(1), make_open_burst(2), make_open_burst(3)],
        "Open_Mana": [make_open_resource("Mana", 0), make_open_resource("Mana", 1)],
        "Open_Qi": [make_open_resource("Qi", 0), make_open_resource("Qi", 1)],
        "Open_Power": [make_open_resource("Power", 0), make_open_resource("Power", 1)],
    }
    for name, fs in outputs.items():
        img = to_image(fs)
        img.save(os.path.join(out, f"{name}_64.png"))
        img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(os.path.join(out, f"{name}.png"))
        print(f"{name}: {len(fs)} frames")


if __name__ == "__main__":
    main()
