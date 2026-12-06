#!/usr/bin/env python3
"""Cerberus (케르베로스) motion sheets in the After333 paid-pack pixel style.

Red three-headed hound with flame manes and an iron collar (same identity as the old
generated sprite, redrawn natively). Native 64px canvas, ENDESGA 64 colours, 1px black
outline, binary alpha, x8 nearest upscale, 2 art px bottom margin.

Parts are hand-authored character grids. Each frame is composed back-to-front; every
part is outlined on its own before compositing, so a front part's outline separates it
from what is behind (heads, legs, body).

  py Tools/Art/PixelStyle/Characters/Cerberus/cerberus_sprites.py [out_dir] [--concept]

Default out_dir: TempBuild/CerberusPixel. Never writes into Assets/.
"""
import os
import sys

from PIL import Image

NATIVE, SCALE, MARGIN = 64, 8, 2
CW, CH = 42, 27                      # composition canvas (art px); bottom row = ground
COL = {
    "K": (0x00, 0x00, 0x00),
    "d": (0x57, 0x1c, 0x27),         # deepest red (far side)
    "s": (0x89, 0x1e, 0x2b),         # shadow red
    "b": (0xc4, 0x24, 0x30),         # base red
    "l": (0xea, 0x32, 0x3c),         # light red
    "h": (0xf5, 0x55, 0x5d),         # highlight
    "o": (0xed, 0x76, 0x14),         # flame
    "a": (0xff, 0xa2, 0x14),         # flame light
    "y": (0xff, 0xc8, 0x25),         # flame core
    "e": (0xff, 0xeb, 0x57),         # glowing eye
    "w": (0xc7, 0xcf, 0xdd),         # teeth / claws
    "m": (0x39, 0x1f, 0x21),         # mouth inside
    "c": (0x65, 0x73, 0x92),         # collar iron
    "C": (0x92, 0xa1, 0xb9),         # collar light
}
DARKER = {"h": "l", "l": "b", "b": "s", "s": "d", "d": "d"}

HEAD = [  # facing right, mouth closed (12x8)
    ".s..s.......",
    "sbs.sbs.....",
    "sbbbbbbb....",
    "sbbbbbllb...",
    "sbbbbKebbbb.",
    "sbbbbbbbbbbK",
    ".sbbbbbbwbw.",
    "..sssssss...",
]
HEAD_OPEN = [  # biting: jaw dropped, teeth shown (12x9)
    ".s..s.......",
    "sbs.sbs.....",
    "sbbbbbbb....",
    "sbbbbbllb...",
    "sbbbbKebbbbK",
    "sbbbbbbbwbw.",
    ".sbbbmmmm...",
    ".sbbbbbwbw..",
    "..sssssss...",
]
HEAD_DEAD = [  # eyes shut, jaw slack
    ".s..s.......",
    "sbs.sbs.....",
    "sbbbbbbb....",
    "sbbbbbbbb...",
    "sbbbbKKbbbb.",
    "sbbbbbbbbbbK",
    ".sbbbbbbbbw.",
    "..sssssss...",
]
MANE = [  # flame tuft on the back of each head (pokes out over the neck)
    "..y.",
    ".yao",
    "yaoo",
    "aoo.",
    ".oo.",
]
MANE_FLICK = [
    ".y..",
    "..ya",
    ".yao",
    "yaoo",
    ".oo.",
]
TORSO = [  # 14x8
    "...hllllll....",
    ".llbbbbbbbbl..",
    "lbbbbbbbbbbbb.",
    "bbbbbbbbbbbbbb",
    "bbbbbbbbbbbbbb",
    "sbbbbbbbbbbbbs",
    "ssbbbbbbbbbbss",
    ".ssssssssssss.",
]
NECK = [
    "..bbbb",
    ".bbbbb",
    "bbbbbb",
    "bbbbbs",
    "sbbbs.",
]
COLLAR = [
    "cCcC",
    "CcCc",
]
LEG = {  # 4 rows: straight / forward / back (near-side colours)
    "up": [
        "lbs",
        "bbs",
        "bbs",
        "bbsw",
    ],
    "fwd": [
        "lbs.",
        ".bbs",
        ".bbs",
        ".bbsw",
    ],
    "back": [
        ".lbs",
        "bbs.",
        "bbs.",
        "bbsw",
    ],
    "tuck": [
        "lbs.",
        "bbbs",
        "....",
        "....",
    ],
}
TAIL = [
    ".ya",
    "yoa",
    "ao.",
    "bb.",
    "bs.",
    "bs.",
    ".bs",
]


def darker(grid, steps=1):
    out = []
    for row in grid:
        r = row
        for _ in range(steps):
            r = "".join(DARKER.get(ch, ch) for ch in r)
        out.append(r)
    return out


class Canvas:
    def __init__(self):
        self.px = [[None] * CW for _ in range(CH)]

    def part(self, grid, x0, y0, outline=True):
        cells = [(x0 + x, y0 + y, ch) for y, row in enumerate(grid) for x, ch in enumerate(row) if ch != "."]
        mask = {(x, y) for x, y, _ in cells}
        if outline:
            ring = {(x + dx, y + dy) for x, y in mask for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - mask
            for x, y in ring:
                if 0 <= x < CW and 0 <= y < CH:
                    self.px[y][x] = "K"
        for x, y, ch in cells:
            if 0 <= x < CW and 0 <= y < CH:
                self.px[y][x] = ch

    def image(self, dy=0):
        native = Image.new("RGBA", (NATIVE, NATIVE), (0, 0, 0, 0))
        ox, oy = (NATIVE - CW) // 2, NATIVE - MARGIN - CH + dy
        for y, row in enumerate(self.px):
            for x, ch in enumerate(row):
                if ch:
                    native.putpixel((ox + x, oy + y), COL[ch] + (255,))
        return native


def compose(body_dy=0, head_dy=(0, 0, 0), legs=("up", "up", "up", "up"), open_heads=(), head_dx=(0, 0, 0),
            flick=False, tail_dy=0, heads=True, dead=False):
    """legs = (far back, far front, near back, near front). Heads: 0 back (top), 1 middle, 2 front."""
    c = Canvas()
    by = 15 + body_dy
    c.part(darker(LEG[legs[0]], 1), 7, 23)
    c.part(darker(LEG[legs[1]], 1), 16, 23)
    c.part(TAIL, 3, 8 + body_dy + tail_dy)
    c.part(TORSO, 4, by)
    c.part(LEG[legs[2]], 5, 23)
    c.part(LEG[legs[3]], 14, 23)
    c.part(NECK, 14, by - 3)
    if heads:
        spots = [(16, 0), (19, 6), (22, 12)]      # stacked 6 rows apart: every eye and snout stays visible
        pos = [(hx + head_dx[i], hy + head_dy[i] + body_dy) for i, (hx, hy) in enumerate(spots)]
        for i, (hx, hy) in enumerate(pos):            # flame tufts first, all behind the heads
            c.part(MANE_FLICK if (flick ^ (i == 1)) else MANE, hx - 3, hy)
        for i, (hx, hy) in enumerate(pos):            # heads back to front
            grid = HEAD_DEAD if dead else (HEAD_OPEN if i in open_heads else HEAD)
            c.part(darker(grid, 1 if i == 0 else 0), hx, hy)
        c.part(COLLAR, 18, by + 2)
    return c


def upscale(native):
    return native.resize((NATIVE * SCALE, NATIVE * SCALE), Image.NEAREST)


def sheet(frames):
    out = Image.new("RGBA", (512 * len(frames), 512), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        out.alpha_composite(upscale(f), (512 * i, 0))
    return out


def silhouette(native, color, dx=0):
    out = Image.new("RGBA", native.size, (0, 0, 0, 0))
    out.paste(Image.new("RGBA", native.size, color), (dx, 0), native.split()[3])
    return out


def motions():
    idle0 = compose().image()
    lying = compose(body_dy=3, legs=("tuck",) * 4, head_dy=(6, 4, 2), dead=True, tail_dy=2).image()
    return {
        # Idle: feet fixed, heads and tail bob 1px, flames flicker
        "Idle": [idle0, compose(head_dy=(1, 1, 1), tail_dy=1, flick=True).image()],
        # Run: diagonal leg pairs alternate; passing frames lift one pair and squash the body 1px
        "Run": [compose(legs=("back", "fwd", "fwd", "back")).image(),
                compose(body_dy=1, legs=("up", "tuck", "tuck", "up"), flick=True).image(),
                compose(legs=("fwd", "back", "back", "fwd")).image(),
                compose(body_dy=1, legs=("tuck", "up", "up", "tuck"), flick=True).image()],
        # Attack (Triple Attack): wind-up, then back / middle / front head bite in turn, recover
        "Attack": [compose(head_dx=(-1, -1, -1), head_dy=(1, 1, 1), legs=("up", "back", "up", "back")).image(),
                   compose(head_dx=(3, 0, 0), open_heads=(0,), legs=("back", "fwd", "back", "fwd"), flick=True).image(),
                   compose(head_dx=(1, 3, 0), open_heads=(1,), legs=("back", "fwd", "back", "fwd")).image(),
                   compose(head_dx=(0, 1, 3), open_heads=(2,), legs=("back", "fwd", "back", "fwd"), flick=True).image(),
                   idle0],
        # BeAttacked: red silhouette knocked back 1px, then in place (same as the old Cerberus sheet)
        "BeAttacked": [silhouette(idle0, (255, 0, 0, 255), -1), silhouette(idle0, (255, 0, 0, 255))],
        # Death: heads droop, collapse flat, then two white silhouettes
        "Death": [compose(head_dy=(1, 2, 3), dead=True, legs=("back", "fwd", "back", "fwd")).image(),
                  compose(body_dy=2, legs=("tuck", "up", "tuck", "up"), head_dy=(4, 4, 3), dead=True, tail_dy=1).image(),
                  lying,
                  silhouette(lying, (255, 255, 255, 255)),
                  silhouette(lying, (255, 255, 255, 255))],
    }


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dst = args[0] if args else os.path.join("TempBuild", "CerberusPixel")
    os.makedirs(dst, exist_ok=True)
    sheet([compose().image()]).save(os.path.join(dst, "Cerberus_Concept.png"))
    for name, frames in motions().items():
        path = os.path.join(dst, name + ".png")
        sheet(frames).save(path)
        print("wrote", path, len(frames))


if __name__ == "__main__":
    main()
