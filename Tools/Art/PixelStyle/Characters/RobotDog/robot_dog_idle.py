#!/usr/bin/env python3
"""Military robot dog Idle sheet in the After333 paid-pack pixel style.

Modelled on current military quadruped robots (user reference photos, 2026-11-23): no face,
a long boxy charcoal body with a front sensor block (camera lenses), carry handles, round hip
actuators, and four identical legs whose knees bend backward (thigh down-back, shin
down-forward to a rubber ball foot). A rifle sits low on the back on a short mount, fed from
an ammo can. Seen from the side, facing right (battle flipping is done in code).
Native 64px canvas, 8x -> 512px cells, ENDESGA 64 + #000000 outline, alpha 0/255,
2 art px bottom margin.

Idle = 4 frames at 12 fps: legs stay planted while the body, hip actuators and rifle sink 1 px, the status LED and antenna tip blink, and the lens glint moves.

All parts (body, sensor, rifle, legs) are hand-authored character grids. Every part is outlined on its own and composed
back-to-front.

  py Tools/Art/PixelStyle/Characters/RobotDog/robot_dog_idle.py [out_dir]

Default out_dir: TempBuild/RobotDogPixel. Never writes into Assets/.
"""
import os
import sys

from PIL import Image

N, G = 64, 8
GROUND = 60                     # foot row; its outline is row 61, rows 62-63 = 2 px bottom margin


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


COL = {
    "K": (0, 0, 0),
    "k": hx("1b1b1b"),          # rubber feet, deepest seams
    "j": hx("272727"),          # far-side shadow
    "a": hx("3d3d3d"),          # body side
    "b": hx("5d5d5d"),          # body top / lit side
    "c": hx("858585"),          # edges, handles
    "d": hx("b4b4b4"),          # highlights
    "L": hx("0c2e44"),          # sensor glass
    "B": hx("0098dc"),          # lens
    "I": hx("94fdff"),          # lens glint
    "r": hx("ea323c"),          # status LED on
    "R": hx("891e2b"),          # status LED off
    "n": hx("2a2f4e"),          # gun metal dark
    "m": hx("424c6e"),          # gun metal
    "M": hx("657392"),          # gun metal light
    "W": hx("92a1b9"),          # gun shine
    "o": hx("8a4836"),          # ammo can
    "O": hx("5d2c28"),          # ammo can shadow
    "q": hx("edab50"),          # brass rounds
}
DARKER = {"d": "c", "c": "b", "b": "a", "a": "j", "j": "k", "k": "k"}

BODY = [  # 28x6 long armoured box: lit top edge, panel seams, status LED, vent, belly shadow
    "..dccccccccccccccccccccccd..",
    ".cbbbbbbbbbbbbbbbbbbbbbbbbc.",
    "cbbaaaaaaKaaaaaaaaKaaaaaabbc",
    "cbaaa{L}aaKaaKKKKaaKaaaaaaabc",
    "baaaaaaaaKaaaaaaaaKaaaaaaaab",
    ".kkkkkkkkkkkkkkkkkkkkkkkkkk.",
]
SENSOR = [  # 4x6 front sensor block (no face): glass panel with two lenses
    "cbb.",
    "bL{G}",
    "bLLa",
    "bL{G}",
    "aLLa",
    "aaa.",
]
HIP = [  # 5x5 round hip actuator
    ".cbb.",
    "cdcba",
    "bcKba",
    "bbbaa",
    ".aaa.",
]
HANDLE = ["cccc", "c..c"]
MOUNT = ["cbba", "bbaa"]
GUN = [  # 20x5 rifle: scope, receiver, barrel, muzzle brake to the right
    "...nmmn.............",
    ".WMMMMMMMW.........k",
    "MmmmmmmmmmMWWWWWWWkk",
    "nmmmKKmmmmnmmmmmmmkk",
    ".nnnnnnnnn.........k",
]
AMMO = [  # 5x4 ammo can with brass rounds at the lid
    ".qqq.",
    "ooooo",
    "oOOOo",
    "OOOOO",
]
ANTENNA = ["T", "c", "c", "b"]
LEG = [  # 9x16, identical for all four legs: thick thigh down-back, knee pin, thin shin
    ".....cdcb",  # down-forward, rubber ball foot. Hip centre = (col 6, row 1); last row = ground.
    "....cdcb.",
    "...cdcb..",
    "..cdcb...",
    ".cdcb....",
    "cdcb.....",
    "cdba.....",
    "cKba.....",
    ".bba.....",
    "..ba.....",
    "...ba....",
    "....ba...",
    ".....ba..",
    ".....ba..",
    ".....kkk.",
    ".....kkk.",
]
LEG_HIP_COL = 6


def darker(grid):
    return ["".join(DARKER.get(ch, ch) for ch in row) for row in grid]


class Canvas:
    def __init__(self):
        self.px = {}

    def _put(self, pts):
        for (x, y) in list(pts):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + dx, y + dy)
                if q not in pts:
                    self.px[q] = COL["K"]
        self.px.update(pts)

    def part(self, grid, x0, y0, extra=None):
        pts = {}
        for j, row in enumerate(grid):
            for i, ch in enumerate(row):
                if ch != ".":
                    pts[(x0 + i, y0 + j)] = (extra or {}).get(ch) or COL[ch]
        self._put(pts)

    def image(self):
        img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            if 0 <= x < N and 0 <= y < N:
                img.putpixel((x, y), c + (255,))
        return img


def frame(f):
    bob = [0, 0, 1, 1][f]
    cv = Canvas()
    bx, by = 16, 42 + bob
    hip_y = GROUND - len(LEG) + 2        # legs never move; the body sinks over the thigh tops
    rear, front = bx + 5, bx + 21
    # far legs first (darker, 5 px forward so both pairs read)
    for x in (rear + 5, front + 5):
        cv.part(darker(LEG), x - LEG_HIP_COL, hip_y - 1)
    cv.part(ANTENNA, bx + 1, by - 5, {"T": COL["r"] if f < 2 else COL["R"]})
    cv.part(HANDLE, bx + 20, by - 2)
    led = "rR" if f % 2 == 0 else "Rr"
    cv.part([row.replace("{L}", led) for row in BODY], bx, by)
    glint = ["IB", "BB", "BI", "BB"][f]
    sensor = [row.replace("{G}", glint[0] + "a") if i == 1 else row.replace("{G}", glint[1] + "a")
              for i, row in enumerate(SENSOR)]
    cv.part(sensor, bx + 27, by)
    cv.part(AMMO, bx + 3, by - 4)
    cv.part(MOUNT, bx + 13, by - 2)
    cv.part(GUN, bx + 10, by - 7)
    # near legs, then their hip actuators on top
    for x in (rear, front):
        cv.part(LEG, x - LEG_HIP_COL, hip_y - 1)
    for x in (rear, front):
        cv.part(HIP, x - 2, hip_y - 2 + bob)
    return cv.image()


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "RobotDogPixel")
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
