#!/usr/bin/env python3
"""폐관수련(ClosedDoorTraining) VFX sheets in the After333 pixel style.

  Meditate.png  2 frames (512 cells): the Master seated in meditation with closed eyes, built from
                the user's Assets/Unit/Master/Idle.png (12px grain, grid origin 4): the upper body is
                lowered 2 cells onto a wider crossed-leg lap with hands resting together in the middle,
                and the eye (white + pupil) becomes a closed line. Frame 1 comes from Idle frame 1
                (breathing). Re-run this script if the Master idle art changes.
  Aura.png      6 frames (512 cells, 8px grain, unit grid: ground y=61, centre x=32): green qi wisps
                waver and rise around the Master from a glowing ring at its feet; loops.
ENDESGA 64 greens for the aura (no outline, energy effect); alpha 0/255.

  py Tools/Art/PixelStyle/Vfx/ClosedDoorTraining/closed_door_training_vfx.py [out_dir]

Default out_dir: TempBuild/ClosedDoorTrainingVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
MASTER_IDLE = os.path.join(ROOT, "Assets", "Unit", "Master", "Idle.png")
S, O, CELL = 12, 4, 512

K = (0x00, 0x00, 0x00)
SKIN = (0xf6, 0xca, 0x9f)
ROBE = (0xea, 0x32, 0x3c)
ROBE_DARK = (0x89, 0x1e, 0x2b)
GOLD = (0xff, 0xc8, 0x25)
CAPE = (0x0e, 0x07, 0x1b)
STAFF = (0x3d, 0x3d, 0x3d)
LID = (0x8a, 0x48, 0x36)

# meditation lap (columns 16..27, rows 38..40 of the 12px grid)
LAP = {
    38: "KffffjjffffK",
    39: "KeeffddffeeK",
    40: "KKKKKKKKKKKK",
}
LAP_COL0 = 15
LAP_COLOURS = {"K": K, "f": ROBE, "e": ROBE_DARK, "d": GOLD, "j": SKIN}


def cell_box(c, r):
    return (O + c * S, O + r * S, O + c * S + S, O + r * S + S)


def meditate_frame(idle, frame, top_row, eye_row):
    src = idle.crop((frame * CELL, 0, frame * CELL + CELL, CELL))
    out = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    # upper body (crown .. first robe row) lowered by 2 cells
    for r in range(top_row, top_row + 14):
        for c in range(10, 32):
            out.paste(src.crop(cell_box(c, r)), cell_box(c, r + 2)[:2])
    # staff shaft continues to the ground beside the lap
    for r in range(38, 40):
        out.paste(CAPE + (255,), cell_box(LAP_COL0, r))
    out.paste(STAFF + (255,), cell_box(LAP_COL0, 38))
    for r, row in LAP.items():
        for i, ch in enumerate(row):
            out.paste(LAP_COLOURS[ch] + (255,), cell_box(LAP_COL0 + 1 + i, r))
    # closed eye: the open eye (white + pupil) becomes a 2-cell eyelid line in dark brown, so it
    # reads apart from the black hair band right above it
    for c in (23, 24):
        out.paste(LID + (255,), cell_box(c, eye_row + 2))
    return out


def aura_frame(f, frames=6):
    N = 64
    px = {}
    p = f / frames
    greens = [(0x13, 0x4c, 0x4c), (0x1e, 0x6f, 0x50), (0x33, 0x98, 0x4b), (0x5a, 0xc5, 0x4f), (0x99, 0xe6, 0x5f), (0xd3, 0xfc, 0x7e)]

    def put(x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < N and 0 <= y <= 61:
            px[(x, y)] = c

    # glowing ring at the feet
    steps = 120
    for k in range(steps):
        a = 2 * math.pi * k / steps
        x, y = 32 + 15 * math.cos(a), 60 + 2.6 * math.sin(a)
        lead = (a / (2 * math.pi) - p) % 1.0
        put(x, y, greens[5] if lead < .08 else greens[4] if lead < .25 else greens[3] if math.sin(a) > 0 else greens[2])
    # wavering flame tongues around (not over) the seated body: native x 23..42 stays clear
    wisps = [(16, 20, 0.0), (19, 27, .35), (45, 27, .2), (48, 20, .6)]
    for x0, h, ph in wisps:
        hh = h + 3 * math.sin(2 * math.pi * (p + ph))
        side = -1 if x0 < 32 else 1
        for i in range(int(hh)):
            t = i / max(hh - 1, 1)
            y = 59 - i
            x = x0 + 1.4 * math.sin(2 * math.pi * (i / 9.0 - p + ph)) * (0.3 + t)
            width = 2.6 * (1 - t) + .6                       # tapering tongue
            for dx in range(-int(width), int(width) + 1):
                if abs(dx) > width:
                    continue
                edge = abs(dx) >= width - 1
                col = greens[1] if edge and t < .5 else greens[2] if edge else                     greens[3] if t < .5 else greens[4] if t < .85 else greens[5]
                put(x + dx * 1.0, y, col)
    # rising motes
    for k in range(7):
        q = (p + k / 7) % 1.0
        x = 32 + (12 + 6 * abs(math.sin(k * 2.3))) * (1 if k % 2 else -1)
        put(x, 58 - 32 * q, greens[5] if q < .6 else greens[4])
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (x, y), c in px.items():
        img.putpixel((x, y), c + (255,))
    return img.resize((CELL, CELL), Image.NEAREST)


def save(frames, path):
    sheet = Image.new("RGBA", (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (CELL * i, 0))
    sheet.save(path)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "ClosedDoorTrainingVfx")
    os.makedirs(dst, exist_ok=True)
    idle = Image.open(MASTER_IDLE).convert("RGBA")
    # Idle frame 0: crown top row 22, eye row 32; frame 1 is the same art one row lower.
    save([meditate_frame(idle, 0, 22, 32), meditate_frame(idle, 1, 23, 33)], os.path.join(dst, "Meditate.png"))
    save([aura_frame(f) for f in range(6)], os.path.join(dst, "Aura.png"))
    print("wrote", dst)


if __name__ == "__main__":
    main()
