#!/usr/bin/env python3
"""Resource Slot Machine (자원 슬롯머신: 기/마나/전력) in After333 paid-pack pixel style.

Native 64x64 art canvas per frame, ENDESGA 64 colours, 1px #000000 outline,
binary alpha, x8 nearest upscale -> 512px cells (docs/pixel_art_style_guide.md).

Motions:
  - Idle.png      (6 frames): 3-reel resource symbols (Qi / Mana / Power) scrolling continuously
  - Win_Qi.png    (6 frames): lever pull -> reels lock 1-2-3 on Qi (기) in a row -> green flash
  - Win_Mana.png  (6 frames): lever pull -> reels lock 1-2-3 on Mana (마나) in a row -> cyan flash
  - Win_Power.png (6 frames): lever pull -> reels lock 1-2-3 on Power (전력) in a row -> yellow flash
  - BeAttacked.png (2 frames) & Death.png (5 frames) for full building readiness

  py Tools/Art/PixelStyle/Buildings/SlotMachine/slot_machine.py [out_dir]

Default out_dir: TempBuild/SlotMachinePixel. Never writes into Assets/.
"""
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE = 64, 8
GROUND = 61  # 2 art px bottom margin (16 screen px)

COL = {
    "K": (0, 0, 0),
    "w": (0xff, 0xff, 0xff),   # bright highlight / reel paper / death flash
    "p": (0xf9, 0xe6, 0xcf),   # reel paper shade
    # Cabinet red, gold, steel
    "r": (0xea, 0x32, 0x3c),   # cabinet bright red / lever knob
    "R": (0xc4, 0x24, 0x30),   # cabinet red
    "D": (0x89, 0x1e, 0x2b),   # cabinet dark red
    "y": (0xff, 0xeb, 0x57),   # bright gold / power bolt
    "Y": (0xff, 0xc8, 0x25),   # gold trim / power
    "O": (0xff, 0xa2, 0x14),   # gold shade / qi tree trunk
    "o": (0xff, 0x50, 0x00),   # fiery orange power glow
    "s": (0xc7, 0xcf, 0xdd),   # steel light
    "S": (0x92, 0xa1, 0xb9),   # steel mid
    "d": (0x65, 0x73, 0x92),   # steel dark
    "z": (0x3d, 0x3d, 0x3d),   # dark grey tray / shadow
    "b": (0x1b, 0x1b, 0x1b),   # deep shadow / power hex bg
    # Qi (green jade orb with golden tree swirl)
    "l": (0xd3, 0xfc, 0x7e),
    "g": (0x5a, 0xc5, 0x4f),
    "G": (0x33, 0x98, 0x4b),
    "e": (0x1e, 0x6f, 0x50),
    # Mana (faceted blue-cyan crystal with bright swirl)
    "c": (0x94, 0xfd, 0xff),
    "C": (0x00, 0xcd, 0xf9),
    "B": (0x00, 0x98, 0xdc),
    "M": (0x00, 0x69, 0xaa),
}

# 7x7 icons matching the 3 uploaded resource images (Qi, Mana, Power)
ICON_QI = [
    "..eee..",
    ".ewlgG.",
    "elgOgGe",
    "egGOgge",
    "eGGOGGe",
    ".eGGeG.",
    "..eee..",
]

ICON_MANA = [
    "...c...",
    "..cwB..",
    ".ccCBM.",
    "cCwcCBM",
    ".CCBBM.",
    "..BMM..",
    "...M...",
]

ICON_POWER = [
    "..YYY..",
    ".bbbyb.",
    "bbbyyob",
    "bbyYobb",
    "bbboYob",
    ".bbybb.",
    "..YYY..",
]

ICONS = [ICON_QI, ICON_MANA, ICON_POWER]  # 0=Qi, 1=Mana, 2=Power
RES_INDEX = {"Qi": 0, "Mana": 1, "Power": 2}
RES_GLOW = {"Qi": ("l", "g"), "Mana": ("c", "C"), "Power": ("y", "Y")}

# Build a seamless 27px-tall vertical reel strip: [Qi(7), pad(2), Mana(7), pad(2), Power(7), pad(2)]
STRIP = []
for icon in ICONS:
    STRIP.extend(icon)
    STRIP.append(".......")
    STRIP.append(".......")
STRIP_H = len(STRIP)  # 27 rows; symbol i is centered in a 9-row window when top_row = (i*9 - 1) % 27


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = int(round(x)), int(round(y))
        if 1 <= xi < NATIVE - 1 and 1 <= yi < NATIVE - 1:
            self.c[yi, xi] = col

    def rect(self, x0, y0, x1, y1, col):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, col)

    def outline_finish(self, flash=None):
        out = self.c.copy()
        h, w = out.shape
        solid = (self.c != "")
        for y in range(h):
            for x in range(w):
                if self.c[y, x] != "":
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and solid[ny, nx]:
                        out[y, x] = "K"
                        break
        if flash:
            out[out != ""] = flash
        return out


def draw_reel(f, rx, ry, scroll_y, locked_highlight=None):
    """Draw a 7x9 reel window using the seamless 27px resource symbol strip."""
    for dy in range(9):
        bg = "p" if dy in (0, 8) else "w"
        if locked_highlight and dy in (0, 8):
            bg = locked_highlight
        row = STRIP[(scroll_y + dy) % STRIP_H]
        for dx in range(7):
            ch = row[dx]
            f.put(rx + dx, ry + dy, bg if ch == "." else ch)


def draw_machine(reel_scrolls, lever="up", light_cols=("y", "Y"), dy=0, dx=0,
                 reel_highlight=None, jackpot_sparks=None, hit_sparks=False, squash=0):
    f = Frame()
    # Base coordinates (centered around x = 29, lever extends to x = 49)
    # Cabinet x: 15..43 (29px wide), y: 24..60 (37px tall)
    ox, oy = dx, dy + squash

    # 1. Top Jackpot Beacon Light (y = 21..25)
    c_hi, c_mid = light_cols
    f.rect(27 + ox, 22 + oy, 31 + ox, 24 + oy, c_mid)
    f.rect(28 + ox, 22 + oy, 30 + ox, 23 + oy, c_hi)
    f.put(28 + ox, 22 + oy, "w")
    f.rect(26 + ox, 25 + oy, 32 + ox, 25 + oy, "Y")

    # 2. Top Arch Marquee (y = 26..31)
    f.rect(18 + ox, 26 + oy, 40 + ox, 26 + oy, "Y")
    f.rect(16 + ox, 27 + oy, 42 + ox, 31 + oy, "R")
    f.rect(17 + ox, 27 + oy, 23 + ox, 28 + oy, "r")
    f.rect(39 + ox, 27 + oy, 42 + ox, 31 + oy, "D")
    # Decorative marquee lights
    for lx in (20, 24, 29, 34, 38):
        f.put(lx + ox, 29 + oy, c_hi if (lx == 29 or reel_highlight) else "Y")
    f.rect(15 + ox, 32 + oy, 43 + ox, 32 + oy, "Y")

    # 3. Main Cabinet Body around Reels (y = 33..47)
    f.rect(15 + ox, 33 + oy, 43 + ox, 47 + oy, "S")
    f.rect(15 + ox, 33 + oy, 16 + ox, 47 + oy, "s")
    f.rect(42 + ox, 33 + oy, 43 + ox, 47 + oy, "d")
    # Gold inner frame around the 3-reel screen
    f.rect(17 + ox, 34 + oy, 41 + ox, 45 + oy, "Y")
    # Dark interior border + dividers
    f.rect(18 + ox, 35 + oy, 40 + ox, 43 + oy, "K")

    # Draw the 3 reels (7x9 each at x=18, 26, 34; y=35..43)
    if squash < 10:
        for i, rx in enumerate((18, 26, 34)):
            hl = reel_highlight[i] if reel_highlight else None
            draw_reel(f, rx + ox, 35 + oy, reel_scrolls[i], locked_highlight=hl)
        # Keep crisp 1px black dividers between reels
        for y in range(35 + oy, 44 + oy):
            f.put(25 + ox, y, "K")
            f.put(33 + ox, y, "K")

    # 4. Control Deck / Buttons (y = 48..52)
    f.rect(14 + ox, 48 + oy, 44 + ox, 52 + oy, "R")
    f.rect(14 + ox, 48 + oy, 44 + ox, 48 + oy, "Y")
    f.rect(14 + ox, 49 + oy, 16 + ox, 52 + oy, "r")
    f.rect(41 + ox, 49 + oy, 44 + ox, 52 + oy, "D")
    # 3 colorful buttons (Qi green, Mana blue, Power yellow)
    f.rect(20 + ox, 50 + oy, 22 + ox, 51 + oy, "g")
    f.rect(28 + ox, 50 + oy, 30 + ox, 51 + oy, "C")
    f.rect(36 + ox, 50 + oy, 38 + ox, 51 + oy, "y")

    # 5. Lower Base & Coin Payout Tray (y = 53..60)
    bot = min(GROUND - 1, 60 + oy)
    if 53 + oy <= bot:
        f.rect(15 + ox, 53 + oy, 43 + ox, bot, "S")
        f.rect(15 + ox, 53 + oy, 17 + ox, bot, "s")
        f.rect(41 + ox, 53 + oy, 43 + ox, bot, "d")
        # Dark recessed coin tray
        if 55 + oy <= bot - 2:
            f.rect(21 + ox, 55 + oy, 37 + ox, bot - 2, "b")
            f.rect(22 + ox, 55 + oy, 36 + ox, 55 + oy, "z")
            if reel_highlight and all(reel_highlight):
                # Glowing reward gleam in tray
                f.rect(26 + ox, bot - 2, 32 + ox, bot - 2, c_hi)
        # Sturdy bottom gold-dark feet bar
        f.rect(14 + ox, bot, 44 + ox, bot, "z")
        f.rect(15 + ox, bot - 1, 43 + ox, bot - 1, "Y")

    # 6. Side Pull Lever (right side, x = 44..50)
    mount_y = 43 + oy
    f.rect(44 + ox, mount_y - 1, 45 + ox, mount_y + 2, "d")
    f.put(44 + ox, mount_y, "s")
    if lever == "up":
        f.rect(46 + ox, mount_y, 48 + ox, mount_y + 1, "S")
        f.rect(48 + ox, 32 + oy, 49 + ox, mount_y, "s")
        f.rect(49 + ox, 32 + oy, 49 + ox, mount_y, "S")
        # Red ball handle at top
        f.rect(47 + ox, 28 + oy, 50 + ox, 31 + oy, "R")
        f.rect(47 + ox, 28 + oy, 49 + ox, 29 + oy, "r")
        f.put(48 + ox, 28 + oy, "w")
    elif lever == "mid":
        f.rect(46 + ox, mount_y, 49 + ox, mount_y + 1, "s")
        f.rect(49 + ox, 38 + oy, 50 + ox, mount_y, "S")
        f.rect(48 + ox, 35 + oy, 51 + ox, 38 + oy, "R")
        f.rect(48 + ox, 35 + oy, 50 + ox, 36 + oy, "r")
        f.put(49 + ox, 35 + oy, "w")
    else:  # "down"
        f.rect(46 + ox, mount_y, 48 + ox, mount_y + 1, "S")
        f.rect(48 + ox, mount_y + 1, 49 + ox, min(GROUND - 3, 52 + oy), "s")
        ky = min(GROUND - 4, 52 + oy)
        f.rect(47 + ox, ky, 50 + ox, ky + 3, "R")
        f.rect(47 + ox, ky, 49 + ox, ky + 1, "r")
        f.put(48 + ox, ky, "w")

    out = f.outline_finish()

    # Optional loose pixel sparks (small accents, keeping outline % well above 85%)
    if jackpot_sparks:
        for sx, sy, col in jackpot_sparks:
            if 1 <= sx < NATIVE - 1 and 1 <= sy < NATIVE - 1 and out[sy, sx] == "":
                out[sy, sx] = col
    if hit_sparks:
        for sx, sy in [(46, 22), (48, 21), (47, 24)]:
            if out[sy, sx] == "":
                out[sy, sx] = "r"
    return out


def lock_pos(res_name):
    return (RES_INDEX[res_name] * 9 - 1) % STRIP_H


def make_win(res_name):
    target = lock_pos(res_name)
    c_hi, c_mid = RES_GLOW[res_name]
    sparks = [(22, 18, c_hi), (29, 17, "w"), (36, 18, c_hi), (12, 34, c_mid), (52, 36, c_mid)]
    return [
        # 0: Lever pulled DOWN, all 3 reels spinning fast
        draw_machine([(target + 7) % STRIP_H, (target + 14) % STRIP_H, (target + 21) % STRIP_H],
                     lever="down", light_cols=("y", "Y")),
        # 1: Lever springing mid, Reel 0 locks on target!
        draw_machine([target, (target + 18) % STRIP_H, (target + 11) % STRIP_H],
                     lever="mid", light_cols=(c_hi, c_mid), reel_highlight=[c_hi, None, None]),
        # 2: Lever up, Reels 0 & 1 locked on target!
        draw_machine([target, target, (target + 4) % STRIP_H],
                     lever="up", light_cols=(c_hi, c_mid), reel_highlight=[c_hi, c_hi, None]),
        # 3: All 3 reels LOCKED in a row! Jackpot pop (1px bounce up)
        draw_machine([target, target, target],
                     lever="up", light_cols=("w", c_hi), dy=-1,
                     reel_highlight=[c_hi, c_hi, c_hi], jackpot_sparks=sparks),
        # 4: Bright celebration flash on ground
        draw_machine([target, target, target],
                     lever="up", light_cols=(c_hi, c_mid), dy=0,
                     reel_highlight=[c_mid, c_mid, c_mid], jackpot_sparks=[(24, 16, c_hi), (34, 16, c_hi)]),
        # 5: Clean steady match hold
        draw_machine([target, target, target],
                     lever="up", light_cols=("w", c_hi), dy=0,
                     reel_highlight=[c_hi, c_hi, c_hi]),
    ]


def motions():
    m = {}
    # Idle (6 frames): 3 reels spin smoothly down through Qi -> Mana -> Power at staggered offsets
    # Step 4-5 rows per frame over 27-row loop so 6 frames cover a full ~27-row cycle seamlessly!
    offsets = [0, 5, 9, 14, 18, 23]
    m["Idle"] = [
        draw_machine(
            [(o) % STRIP_H, (o + 9) % STRIP_H, (o + 18) % STRIP_H],
            lever="up",
            light_cols=("y", "Y") if i % 2 == 0 else ("Y", "O"),
        )
        for i, o in enumerate(offsets)
    ]

    m["Win_Qi"] = make_win("Qi")
    m["Win_Mana"] = make_win("Mana")
    m["Win_Power"] = make_win("Power")

    # BeAttacked (2 frames)
    m["BeAttacked"] = [
        draw_machine([0, 9, 18], lever="up", dx=-1),
        draw_machine([4, 13, 22], lever="mid", dx=-2, hit_sparks=True),
    ]

    # Death (5 frames): hit -> tilt/crush -> broken rubble -> white flash
    rubble_f = Frame()
    rubble_rows = [
        "....KKKKKKK....KKKKKK.....",
        "..KKRrrRRRKSSSSKYYYyKK....",
        ".KDRRRRRKKsSSssKYgCyYYK...",
        "KDDzzKKKssSSddSzzKYYOOzK..",
        "KzzzzzzzzzzzzzzzzzzzzzzK..",
        "KKKKKKKKKKKKKKKKKKKKKKKK..",
    ]
    for y, row in enumerate(rubble_rows):
        for x, ch in enumerate(row):
            if ch != ".":
                rubble_f.put(18 + x, GROUND - len(rubble_rows) + 1 + y, ch)
    m["Death"] = [
        draw_machine([0, 9, 18], lever="mid", dx=-2),
        draw_machine([5, 14, 23], lever="down", dx=-1, squash=5),
        draw_machine([9, 18, 0], lever="down", squash=12),
        rubble_f.outline_finish(),
        rubble_f.outline_finish(flash="w"),
    ]
    return m


def to_image(frames):
    sheet = np.zeros((NATIVE, NATIVE * len(frames), 4), np.uint8)
    for i, fr in enumerate(frames):
        for y in range(NATIVE):
            for x in range(NATIVE):
                c = fr[y, x]
                if c:
                    sheet[y, i * NATIVE + x] = (*COL[c], 255)
    return Image.fromarray(sheet, "RGBA")


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "SlotMachinePixel")
    os.makedirs(out, exist_ok=True)
    for name, frames in motions().items():
        img = to_image(frames)
        img.save(os.path.join(out, f"{name}_64.png"))
        img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(os.path.join(out, f"{name}.png"))
        print(f"{name}: {len(frames)} frames")


if __name__ == "__main__":
    main()
