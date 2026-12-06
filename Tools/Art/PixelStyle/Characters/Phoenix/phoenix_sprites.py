#!/usr/bin/env python3
"""Phoenix (불사조) motion sheets in the After333 paid-pack pixel style.

Native 64x64 art canvas per frame, ENDESGA 64 colours, 1px #000000 outline,
binary alpha, x8 nearest upscale -> 512px cells (docs/pixel_art_style_guide.md).

  py Tools/Art/PixelStyle/Characters/Phoenix/phoenix_sprites.py [out_dir]

Default out_dir: TempBuild/PhoenixPixel. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

NATIVE, SCALE = 64, 8
GROUND = 61  # last opaque row (2 art px bottom margin)

COL = {
    "K": (0, 0, 0),
    "D": (0x89, 0x1e, 0x2b),
    "R": (0xc4, 0x24, 0x30),
    "r": (0xea, 0x32, 0x3c),
    "O": (0xed, 0x76, 0x14),
    "o": (0xff, 0xa2, 0x14),
    "Y": (0xff, 0xc8, 0x25),
    "y": (0xff, 0xeb, 0x57),
    "W": (0xf9, 0xe6, 0xcf),
    "M": (0x57, 0x1c, 0x27),   # deep maroon (far wing / ash)
    "A": (0x3d, 0x3d, 0x3d),   # ash
    "a": (0x5d, 0x5d, 0x5d),
    "w": (0xff, 0xff, 0xff),
}
DARKER = {"y": "Y", "Y": "o", "o": "O", "O": "R", "r": "R", "R": "D", "D": "M", "M": "M", "W": "y"}


class Canvas:
    def __init__(self):
        self.col = np.full((NATIVE, NATIVE), "", dtype=object)
        self.group = np.full((NATIVE, NATIVE), -1, dtype=int)
        self.part = np.full((NATIVE, NATIVE), -1, dtype=int)
        self.depth = np.full((NATIVE, NATIVE), -1.0)
        self._next_part = 0

    def new_part(self):
        self._next_part += 1
        return self._next_part

    def put(self, x, y, c, group, part, depth):
        x, y = int(x), int(y)
        if 0 <= x < NATIVE and 0 <= y < NATIVE and depth >= self.depth[y, x]:
            self.col[y, x] = c
            self.group[y, x] = group
            self.part[y, x] = part
            self.depth[y, x] = depth


class Xform:
    """Pose transform: rotate around pivot, then translate."""

    def __init__(self, dx=0.0, dy=0.0, rot=0.0, pivot=(32, 40), sy=1.0):
        self.dx, self.dy, self.rot, self.pivot, self.sy = dx, dy, math.radians(rot), pivot, sy

    def __call__(self, x, y):
        px, py = self.pivot
        x, y = x - px, (y - py) * self.sy
        c, s = math.cos(self.rot), math.sin(self.rot)
        return px + x * c - y * s + self.dx, py + x * s + y * c + self.dy


def ramp(t, colors):
    i = min(len(colors) - 1, int(t * len(colors)))
    return colors[i]


def stroke(cv, xf, p0, p1, p2, w0, w1, colors, group, depth, part=None):
    """Tapered quadratic bezier feather; colour ramps root -> tip."""
    part = part or cv.new_part()
    n = 60
    for k in range(n + 1):
        t = k / n
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
        x, y = xf(x, y)
        r = w0 + (w1 - w0) * t
        c = ramp(t, colors)
        for py in range(int(y - r - 1), int(y + r + 2)):
            for px in range(int(x - r - 1), int(x + r + 2)):
                if (px + 0.5 - x) ** 2 + (py + 0.5 - y) ** 2 <= max(r * r, 0.3):
                    cv.put(px, py, c, group, part, depth)
    return part


def polar(origin, deg, length, bend=0.0):
    a = math.radians(deg)
    tip = (origin[0] + math.cos(a) * length, origin[1] - math.sin(a) * length)
    mid = ((origin[0] + tip[0]) / 2, (origin[1] + tip[1]) / 2)
    nx, ny = -math.sin(a), -math.cos(a)  # perpendicular (screen space)
    ctrl = (mid[0] + nx * bend, mid[1] + ny * bend)
    return origin, ctrl, tip


def ellipse(cv, xf, cx, cy, rx, ry, shade, group, depth):
    part = cv.new_part()
    for yy in np.arange(cy - ry, cy + ry + 0.01, 0.35):
        for xx in np.arange(cx - rx, cx + rx + 0.01, 0.35):
            nx, ny = (xx - cx) / rx, (yy - cy) / ry
            if nx * nx + ny * ny <= 1.0:
                x, y = xf(xx, yy)
                cv.put(math.floor(x), math.floor(y), shade(nx, ny), group, part, depth)
    return part


# ----------------------------------------------------------------- the bird
WING_LEN = [14, 13, 11.5, 9.5, 7.5]
NEAR, BODY, TAIL, FAR, CREST = 4, 2, 1, 0, 3


def body_shade(nx, ny):
    if ny > 0.15 and nx > -0.35:
        return "Y" if (ny > 0.35 and nx > 0.05 and nx < 0.6) else "o"
    if nx < -0.6 or ny > 0.75:
        return "D"
    if ny < -0.45 and nx > -0.3:
        return "r"
    return "R"


def head_shade(nx, ny):
    if ny < -0.35 and nx > -0.2:
        return "r"
    if nx < -0.55 or ny > 0.65:
        return "D"
    return "R"


def wing(cv, xf, shoulder, base, spread, group, depth, far=False, bend=2.0):
    colors = ["D", "R", "O", "o"] if far else ["R", "O", "o", "Y", "y"]
    lens = [l * (0.85 if far else 1.0) for l in WING_LEN]
    for i, length in enumerate(lens):
        p0, p1, p2 = polar(shoulder, base + spread * i, length, bend)
        stroke(cv, xf, p0, p1, p2, 1.9 - 0.15 * i, 0.55, colors, group, depth + i * 0.01)


def phoenix(f):
    """f: dict pose parameters -> Canvas"""
    cv = Canvas()
    xf = Xform(f.get("dx", 0), f.get("dy", 0), f.get("rot", 0), sy=f.get("sy", 1.0))
    cx, cy = 33.0, 53.0  # body centre before transform
    shoulder = (cx - 1.0, cy - 2.5)

    # far wing (behind everything)
    wing(cv, xf, (shoulder[0] + 2.0, shoulder[1] - 0.5), f["far"], f.get("spread", 13), FAR, 0.0, far=True,
         bend=f.get("bend", 2.0))
    # tail: 4 flame plumes sweeping back-left, waving with phase
    root = (cx - 4.5, cy + 1.5)
    tail_base = f.get("tail", 196)
    for i, (ang, length) in enumerate([(-14, 13), (-4, 16), (7, 14), (17, 10)]):
        wave = math.sin(f.get("phase", 0) + i * 1.3) * 2.2
        p0, p1, p2 = polar(root, tail_base + ang, length, wave)
        stroke(cv, xf, p0, p1, p2, 1.8, 0.6, ["R", "O", "o", "Y", "y"], TAIL, 1.0 + i * 0.01)
    # talons
    part = cv.new_part()
    for tx, ty in [(cx + 1, cy + 4.6), (cx + 1, cy + 5.6), (cx + 3, cy + 4.6), (cx + 3, cy + 5.6), (cx + 4, cy + 5.6)]:
        x, y = xf(tx, ty)
        cv.put(math.floor(x), math.floor(y), "Y", BODY, part, 1.5)
    # body + neck + head
    ellipse(cv, xf, cx, cy, 6.2, 4.4, body_shade, BODY, 2.0)
    hx, hy = cx + 6.0 + f.get("head_dx", 0), cy - 5.5 + f.get("head_dy", 0)
    neck = cv.new_part()
    stroke(cv, xf, (cx + 2.5, cy - 1.5), (cx + 4.5, cy - 3.0), (hx - 0.5, hy + 1.0), 2.6, 2.2, ["R"], BODY, 2.05,
           part=neck)
    # crest flames from back of head (behind head)
    for ang, length in [(100, 5.5), (128, 7.0), (152, 6.0)]:
        p0, p1, p2 = polar((hx - 1.0, hy - 1.5), ang + f.get("crest", 0), length, -1.2)
        stroke(cv, xf, p0, p1, p2, 1.1, 0.5, ["o", "Y", "y"], CREST, 2.08)
    ellipse(cv, xf, hx, hy, 3.4, 3.1, head_shade, BODY, 2.1)
    # beak (open = attack)
    part = cv.new_part()
    if f.get("beak_open"):
        beak = [(hx + 3, hy - 0.5, "Y"), (hx + 4, hy - 0.5, "Y"), (hx + 5, hy - 1.5, "o"),
                (hx + 3, hy + 1.5, "o"), (hx + 4, hy + 2.0, "o")]
    else:
        beak = [(hx + 3, hy - 0.2, "Y"), (hx + 4, hy - 0.2, "Y"), (hx + 3, hy + 0.8, "o"), (hx + 4, hy + 0.8, "o"),
                (hx + 5, hy + 0.8, "o")]
    for bx, by, c in beak:
        x, y = xf(bx, by)
        cv.put(math.floor(x), math.floor(y), c, BODY, part, 2.2)
    cv.beak_tip = tuple(math.floor(v) for v in xf(hx + 5, hy))
    # eye: 1x2 black with a glint
    part = cv.new_part()
    for ex, ey, c in [(hx + 1.2, hy - 1.2, "K"), (hx + 1.2, hy - 0.2, "K"), (hx + 2.2, hy - 1.2, "W")]:
        x, y = xf(ex, ey)
        cv.put(math.floor(x), math.floor(y), c, BODY, part, 2.3)
    # near wing (front)
    wing(cv, xf, shoulder, f["near"], f.get("spread", 13), NEAR, 4.0, bend=f.get("bend", 2.0))
    return cv


# ------------------------------------------------------------ finishing
def finish(cv, sparks=(), flash=None):
    col = cv.col.copy()
    opaque = col != ""
    h, w = col.shape
    out = col.copy()
    for y in range(h):
        for x in range(w):
            if not opaque[y, x] or col[y, x] == "K":
                continue
            for ax, ay in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + ax, y + ay
                if not (0 <= nx < w and 0 <= ny < h) or not opaque[ny, nx]:
                    continue
                if cv.depth[ny, nx] > cv.depth[y, x] + 1e-6 and cv.part[ny, nx] != cv.part[y, x]:
                    if cv.group[ny, nx] != cv.group[y, x] and cv.group[ny, nx] in (NEAR, BODY):
                        out[y, x] = "K"  # outline of front part over back part
                    elif cv.group[ny, nx] == cv.group[y, x] and cv.group[y, x] != BODY:
                        out[y, x] = DARKER.get(col[y, x], col[y, x])  # feather separation
                    break
    # outer 1px outline
    final = out.copy()
    for y in range(h):
        for x in range(w):
            if opaque[y, x]:
                continue
            for ax, ay in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + ax, y + ay
                if 0 <= nx < w and 0 <= ny < h and opaque[ny, nx]:
                    final[y, x] = "K"
                    break
    if flash:
        final[(final != "")] = flash
    for sx, sy, c in sparks:  # loose ember pixels, no outline (VFX rule)
        if 0 <= sx < w and 0 <= sy < h and final[sy, sx] == "":
            final[sy, sx] = c
    return final


def ascii_frame(rows, ox, oy):
    final = np.full((NATIVE, NATIVE), "", dtype=object)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                final[oy + y, ox + x] = ch
    return final


def drop_to(final, bottom):
    """Shift a finished frame so its lowest opaque row is `bottom`."""
    ys = np.nonzero(final != "")[0]
    shift = bottom - ys.max()
    return np.roll(final, shift, axis=0)


def to_image(frames):
    sheet = np.zeros((NATIVE, NATIVE * len(frames), 4), np.uint8)
    for i, fr in enumerate(frames):
        for y in range(NATIVE):
            for x in range(NATIVE):
                c = fr[y, x]
                if c:
                    sheet[y, i * NATIVE + x] = (*COL[c], 255)
    return Image.fromarray(sheet, "RGBA")


# ---------------------------------------------------------------- motions
FIRE_A = [  # small breath puff (rel. to beak tip): flame core, no outline
    (2, 0, "y"), (3, 0, "W"), (3, -1, "Y"), (4, 0, "y"), (4, 1, "Y"), (3, 1, "o"), (5, -1, "o"), (5, 1, "O"),
]
FIRE_B = [  # full burst
    (2, 0, "y"), (3, 0, "W"), (4, 0, "W"), (3, -1, "y"), (4, -1, "Y"), (3, 1, "Y"), (4, 1, "y"), (5, 0, "y"),
    (5, -1, "Y"), (5, 1, "Y"), (6, 0, "Y"), (6, -2, "o"), (6, 2, "o"), (7, -1, "o"), (7, 1, "O"), (8, 0, "o"),
    (8, -2, "R"), (9, 1, "R"), (5, -2, "o"), (5, 2, "O"),
]


def breath(cv, pattern):
    bx, by = cv.beak_tip
    return [(bx + x, by + y, c) for x, y, c in pattern]


UP, MID, DOWN = 95, 165, 238
HOVER = -4  # idle body lift above the default centre


def _with(cv, pattern):
    return finish(cv, sparks=breath(cv, pattern))


def motions():
    m = {}
    m["Idle"] = [
        finish(phoenix(dict(near=UP + 10, far=UP + 20, dy=HOVER, phase=0.0))),
        finish(phoenix(dict(near=DOWN - 15, far=DOWN - 25, dy=HOVER + 1, phase=1.6, crest=6))),
    ]
    m["Run"] = [
        finish(phoenix(dict(near=UP, far=UP + 10, dy=HOVER - 1, dx=0, phase=0.0, tail=192))),
        finish(phoenix(dict(near=MID, far=MID + 10, dy=HOVER, dx=0, phase=1.5, tail=190))),
        finish(phoenix(dict(near=DOWN, far=DOWN - 10, dy=HOVER + 1, dx=0, phase=3.0, tail=188))),
        finish(phoenix(dict(near=MID, far=MID + 10, dy=HOVER, dx=0, phase=4.5, tail=190))),
    ]
    flame = [(48, 33, "y"), (49, 34, "Y"), (50, 32, "o")]
    m["Attack"] = [
        # wind-up: rear back, wings high
        finish(phoenix(dict(near=UP - 5, far=UP + 5, dy=HOVER - 1, dx=-3, rot=-8, phase=0.5, crest=10))),
        # lunge: dive forward, wings swept back, beak open
        _with(phoenix(dict(near=DOWN + 10, far=DOWN, dy=HOVER + 2, dx=6, rot=10, phase=2.0, beak_open=True,
                           tail=180)), FIRE_A),
        # hold with flame burst
        _with(phoenix(dict(near=MID + 25, far=MID + 15, dy=HOVER + 1, dx=5, rot=6, phase=3.2, beak_open=True,
                           tail=184)), FIRE_B),
        # recover
        finish(phoenix(dict(near=MID, far=MID + 10, dy=HOVER, dx=1, phase=4.4))),
    ]
    del flame
    m["BeAttacked"] = [
        finish(phoenix(dict(near=UP + 25, far=UP + 35, dy=HOVER - 1, dx=-2, rot=-10, phase=0.8, crest=15))),
        finish(phoenix(dict(near=UP + 35, far=UP + 45, dy=HOVER, dx=-3, rot=-14, phase=1.8, crest=20)),
               sparks=[(45, 37, "r"), (46, 36, "r"), (47, 38, "r"), (44, 35, "r")]),
    ]
    # Death: hit -> falling -> lying -> collapses into embers -> white flash pile (as the paid pack)
    lying = finish(phoenix(dict(near=MID + 30, far=MID + 40, rot=12, dy=0, phase=2.6, sy=0.8, tail=182,
                                spread=9, crest=30)))
    lying = drop_to(lying, GROUND)
    ember_pile = [
        "......KKKK.........",
        "....KKAaAaKK.......",
        "..KKAAoAaYAAKK.....",
        ".KAaAAAOAAoAaAK....",
        "KAAoAaAAAAAAAoAK...",
        "KKKKKKKKKKKKKKKK...",
    ]
    ash_pile = [
        ".....wwww.......",
        "...wwwwwwww.....",
        ".wwwwwwwwwwww...",
        "wwwwwwwwwwwwwww.",
    ]
    m["Death"] = [
        finish(phoenix(dict(near=UP + 30, far=UP + 40, dy=HOVER, dx=-2, rot=-12, phase=1.0, crest=20))),
        drop_to(finish(phoenix(dict(near=UP + 5, far=UP + 15, rot=25, dy=0, phase=2.0, crest=25, tail=170))),
                GROUND - 3),
        lying,
        ascii_frame(ember_pile, 24, GROUND - len(ember_pile) + 1),
        ascii_frame(ash_pile, 25, GROUND - len(ash_pile) + 1),
    ]
    return m


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "PhoenixPixel")
    os.makedirs(out, exist_ok=True)
    for name, frames in motions().items():
        img = to_image(frames)
        img.save(os.path.join(out, f"{name}_64.png"))
        img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(os.path.join(out, f"{name}.png"))
        print(f"{name}: {len(frames)} frames")


if __name__ == "__main__":
    main()
