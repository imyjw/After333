#!/usr/bin/env python3
"""Tank Idle sheet in the After333 paid-pack pixel style (large unit).

A modern main battle tank seen from the side, facing right (battle flipping is done in code):
green hull with side skirts over a track run of road wheels, sprocket and idler, a sloped turret
with commander's cupola, vision slit, stowage box and whip antenna, a long gun with mantlet and
muzzle brake. Native 64px canvas, 8x -> 512px cells, ENDESGA 64 + #000000 outline, alpha 0/255,
2 art px bottom margin.

Idle = 4 frames at 12 fps (engine idling): the tracks stay on the ground while hull, turret and gun
shudder down 1 px, the antenna tip sways, and exhaust puffs rise from the rear deck.

Parts are hand-authored or generated character grids composed back-to-front; every part gets its
own 1px outline so front parts separate from what is behind them.

  py Tools/Art/PixelStyle/Characters/Tank/tank_idle.py [out_dir]

Default out_dir: TempBuild/TankPixel. Never writes into Assets/.
"""
import os
import sys

from PIL import Image

N, G = 64, 8
GROUND = 60                     # track bottom row; its outline is row 61, rows 62-63 = 2 px bottom margin


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


COL = {
    "K": (0, 0, 0),
    "k": hx("1b1b1b"),          # track links (dark)
    "j": hx("272727"),          # track body
    "a": hx("3d3d3d"),          # wheel shadow / hub
    "b": hx("5d5d5d"),          # wheel / metal
    "c": hx("858585"),          # wheel rim / metal light
    "d": hx("b4b4b4"),          # metal shine
    "g": hx("134c4c"),          # armour shadow
    "G": hx("1e6f50"),          # armour
    "h": hx("33984b"),          # armour lit edge
    "H": hx("5ac54f"),          # armour glint
    "y": hx("ffc825"),          # tactical marking
    "s": hx("b4b4b4"),          # exhaust smoke light
    "S": hx("858585"),          # exhaust smoke
}

TURRET = [  # 19x7 sloped turret, front to the right
    "....hhhhhhhhhhh....",
    "..hhGGGGGGGGGGGhh..",
    ".hGGGGGGGGGGGGGGGh.",
    "hGGGGGGGKKKKGGGGGGh",
    "GGGyyGGGGGGGGGGGGGG",
    "gGGGGGGGGGGGGGGGGGg",
    ".ggggggggggggggggg.",
]
CUPOLA = [  # 6x3 commander's cupola with periscope
    "..cd..",
    ".hGGh.",
    "hGGGGh",
]
STOWAGE = [  # 4x4 rear turret stowage box
    "bccb",
    "bbbb",
    "abba",
    "aaaa",
]
MANTLET = [  # 3x5 gun mantlet
    "hG.",
    "GGg",
    "GGg",
    "GGg",
    "gg.",
]
BARREL = [  # 14x2 gun tube, fume extractor and muzzle brake drawn over it
    "hhhhhhhhhhhhhh",
    "GGGGGGGGGGGGGG",
]
EVACUATOR = [  # 4x4 fume extractor sleeve two thirds down the tube
    "hhhh",
    "GGGG",
    "GGGG",
    "gggg",
]
MUZZLE = [  # 3x4 muzzle brake
    "bcb",
    "abb",
    "abb",
    "aaa",
]
ANTENNA = ["c", "c", "c", "c", "c", "c", "b"]
EXHAUST = ["ab", "aa"]


def hull_grid():
    """40x6 hull: flat rear plate, sloped front glacis, side skirts with bolts over the upper track"""
    W, H = 40, 7
    rows = []
    for y in range(H):
        row = []
        for x in range(W):
            front_edge = W - 1 - max(0, 4 - y)          # glacis slopes back toward the top
            rear_edge = 1 if y < 2 else 0
            if x < rear_edge or x > front_edge:
                row.append(".")
                continue
            if y == 0:
                ch = "h"                                  # lit deck edge
            elif y < 3:
                ch = "G"
            elif y == 3:
                ch = "g"                                  # skirt top seam
            else:
                ch = "G" if y < H - 1 else "g"            # side skirt
                if y == 5 and x % 6 == 3:
                    ch = "c"                              # skirt bolts
            row.append(ch)
        rows.append("".join(row))
    return rows


def track_grid():
    """40x8 track run: rounded ends, link texture on the top and bottom runs"""
    W, H = 40, 8
    rows = []
    for y in range(H):
        inset = [3, 1, 0, 0, 0, 0, 1, 3][y]
        row = []
        for x in range(W):
            if x < inset or x >= W - inset:
                row.append(".")
            elif y in (0, H - 1) or x in (inset, W - 1 - inset):
                row.append("k" if (x + y) % 2 else "a")
            else:
                row.append("j")
        rows.append("".join(row))
    return rows


WHEEL = [  # 5x5 road wheel
    ".ccc.",
    "cbbbc",
    "cbaba",
    "cbbba",
    ".aaa.",
]
SPROCKET = [  # 4x4 drive sprocket / idler (raised ends)
    ".cc.",
    "cbab",
    "cabb",
    ".bb.",
]


class Canvas:
    def __init__(self):
        self.px = {}

    def part(self, grid, x0, y0, extra=None, outline=True):
        pts = {}
        for j, row in enumerate(grid):
            for i, ch in enumerate(row):
                if ch != ".":
                    pts[(x0 + i, y0 + j)] = (extra or {}).get(ch) or COL[ch]
        if outline:
            for (x, y) in list(pts):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (x + dx, y + dy)
                    if q not in pts:
                        self.px[q] = COL["K"]
        self.px.update(pts)

    def image(self):
        img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            if 0 <= x < N and 0 <= y < N:
                img.putpixel((x, y), c + (255,))
        return img


def smoke(px, x, y, size):
    """exhaust puff without outline (light smoke over a darker core)"""
    shapes = {
        1: [(0, 0)],
        2: [(0, 0), (1, 0), (0, -1)],
        3: [(0, 0), (1, 0), (-1, 0), (0, -1), (1, -1), (0, 1)],
    }
    for i, (dx, dy) in enumerate(shapes[size]):
        px[(x + dx, y + dy)] = COL["s"] if dy < 0 or i == 0 else COL["S"]


def recolor_grid(grid, mapping):
    return ["".join(mapping.get(ch, ch) for ch in row) for row in grid]


def frame(f, bob=None, ant=None, puffs=None, extra=None, gun_dx=0, turret_dx=0, turret_dy=0,
          gun_grid=None, recolor=None, antenna=True, cupola=True, stowage=True):
    """Compose one frame. The keyword pose options default to the Idle look (used by tank_sprites.py)."""
    bob = [0, 0, 1, 1][f] if bob is None else bob
    rc = (lambda g: recolor_grid(g, recolor)) if recolor else (lambda g: g)
    cv = Canvas()
    x0 = 10                                   # track/hull left edge
    track_y = GROUND - 7
    hull_y = track_y - 4 + bob
    turret_y = hull_y - 7 + turret_dy
    # track run, wheels on top of it
    cv.part(rc(track_grid()), x0, track_y)
    cv.part(rc(SPROCKET), x0 + 1, track_y + 1)
    cv.part(rc(SPROCKET), x0 + 35, track_y + 1)
    for i in range(6):
        cv.part(rc(WHEEL), x0 + 5 + i * 5, track_y + 2)
    # hull with side skirts over the top of the track
    cv.part(rc(hull_grid()), x0, hull_y)
    cv.part(rc(EXHAUST), x0 + 2, hull_y - 2)
    if not recolor:
        cv.px[(x0 + 37, hull_y + 2)] = COL["d"]                   # headlight
        cv.px[(x0 + 38, hull_y + 2)] = COL["c"]
    # turret group
    tx = x0 + 9 + turret_dx
    if antenna:
        sway = [0, 1, 0, -1][f] if ant is None else ant
        cv.part(rc(ANTENNA), tx + 1, turret_y - len(ANTENNA))
        if sway:
            cv.px.pop((tx + 1, turret_y - len(ANTENNA)), None)
            cv.px[(tx + 1 - sway, turret_y - len(ANTENNA))] = COL["c"]
    if stowage:
        cv.part(rc(STOWAGE), tx - 3, turret_y + 2)
    cv.part(rc(TURRET), tx, turret_y)
    if cupola:
        cv.part(rc(CUPOLA), tx + 5, turret_y - 3)
    gx = tx + gun_dx
    if gun_grid is not None:
        cv.part(rc(gun_grid), gx + 21, turret_y + 2)
    else:
        cv.part(rc(BARREL), gx + 21, turret_y + 3)
        cv.part(rc(EVACUATOR), gx + 26, turret_y + 2)
        cv.part(rc(MUZZLE), gx + 35, turret_y + 2)
    cv.part(rc(MANTLET), tx + 18, turret_y + 2)
    # exhaust puffs rising from the rear deck
    for (dx, dy, size) in (puffs if puffs is not None else [[(1, -4, 2)], [(0, -6, 3), (2, -3, 1)],
                                                            [(1, -8, 2), (1, -4, 2)], [(0, -10, 1), (0, -6, 3)]][f]):
        smoke(cv.px, x0 + 2 + dx, hull_y + dy, size)
    if extra:
        extra(cv.px, x0, hull_y, turret_y, gx)
    return cv.image()


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "TankPixel")
    os.makedirs(dst, exist_ok=True)
    frames = [frame(f) for f in range(4)]
    native = Image.new("RGBA", (N * 4, N), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        native.alpha_composite(im, (N * i, 0))
    native.save(os.path.join(dst, "Idle_64.png"))
    native.resize((N * 4 * G, N * G), Image.NEAREST).save(os.path.join(dst, "Idle.png"))
    print("wrote", dst, [im.getbbox() for im in frames])


if __name__ == "__main__":
    main()
