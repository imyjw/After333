#!/usr/bin/env python3
"""Large-calibre anti-aircraft gun (대구경 대공포) Idle sheet in the After333 paid-pack pixel style.

Modelled on WWII-era heavy flak / 90 mm AA guns (user reference photos, 2026-11-24): a cruciform firing platform
with outriggers and jack pads, a centre pedestal, a rotating carriage (trunnion housing, elevation and traverse
handwheels, gunner's seat), a long barrel raised toward the sky with a recoil cylinder above it, a breech block
behind the trunnions and a muzzle brake at the tip, plus a ready-round rack on the platform. Same green military
family as the tank and APC. Seen from the side, facing right (battle flipping is done in code).
Native 64px canvas, 8x -> 512px cells, ENDESGA 64 + #000000 outline, alpha 0/255, 2 art px bottom margin.

Idle = 4 frames at 12 fps: the barrel hunts the sky (elevation 39/40/41/40 degrees), the elevation handwheel
turns, and the ready lamp blinks.

  py Tools/Art/PixelStyle/Characters/AAGun/aa_gun_idle.py [out_dir]

Default out_dir: TempBuild/AAGunPixel. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

N, G = 64, 8
GROUND = 60


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


COL = {
    "K": (0, 0, 0),
    "k": hx("1b1b1b"),
    "j": hx("272727"),
    "a": hx("3d3d3d"),          # dark metal
    "b": hx("5d5d5d"),          # metal
    "c": hx("858585"),          # metal light
    "d": hx("b4b4b4"),          # shine
    "g": hx("134c4c"),          # armour shadow
    "G": hx("1e6f50"),          # armour
    "h": hx("33984b"),          # armour lit edge
    "o": hx("8a4836"),          # ammo crate
    "O": hx("5d2c28"),
    "q": hx("edab50"),          # brass shell cases
    "r": hx("ea323c"),          # ready lamp on
    "R": hx("891e2b"),          # ready lamp off
}

PLATFORM = [  # 38x4 cruciform platform seen from the side: deck with chamfered ends
    "..hhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhh..",
    ".hGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGh.",
    "gGGcGGGGGGGGGGGGGGGGGGGGGGGGGGGGGcGGGg",
    ".gggggggggggggggggggggggggggggggggggg.",
]
OUTRIGGER_L = [  # 7x3 outrigger arm with jack pad
    "...bcc.",
    ".bbba..",
    "aaab...",
]
OUTRIGGER_R = [row[::-1] for row in OUTRIGGER_L]
PEDESTAL = [  # 10x5 centre pedestal / traverse ring
    ".hGGGGGGh.",
    "hGgggggggG",
    "bcbcbcbcbc",
    ".GGGGGGGG.",
    ".gggggggg.",
]
CARRIAGE = [  # 16x12 tall cradle side plate with the trunnion boss (centre col 8, row 3), riveted ribs
    ".....hhhhhh.....",
    "....hGGGGGGh....",
    "...hGGcbbcGGh...",
    "..hGGcbaabcGGh..",
    "..GGGcbaabcGGGg.",
    ".hGGGGcbbcGGGGg.",
    ".GGGGGGGGGGGGGGg",
    "hGGcGGGGGGGGcGGg",
    "GGGGgGGGGGGgGGGg",
    "GGGGgGGGGGGgGGGg",
    "GGcGgGGGGGGgGcGg",
    "gggggggggggggggg",
]
SEAT = [  # 4x4 gunner's seat on a post
    "bbbb",
    "abba",
    ".a..",
    ".a..",
]
AMMO = [  # 6x5 ready-round rack with brass cases
    "qqqqq.",
    "oqoqoo",
    "ooooOo",
    "oOOOOo",
    "OOOOOO",
]
WHEEL = [  # 2 phases of a 3x3 handwheel
    ["cbc", "bab", "cbc"],
    ["bcb", "cac", "bcb"],
]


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

    def part(self, grid, x0, y0):
        pts = {}
        for j, row in enumerate(grid):
            for i, ch in enumerate(row):
                if ch != ".":
                    pts[(x0 + i, y0 + j)] = COL[ch]
        self._put(pts)

    def image(self):
        img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            if 0 <= x < N and 0 <= y < N:
                img.putpixel((x, y), c + (255,))
        return img


def tube(pts, p0, p1, w, shades):
    """filled tube from p0 to p1 (float art px), half-width w; lit side up-left"""
    light, base, shadow = [COL[s] for s in shades]
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dy)
    nx, ny = -dy / ln, dx / ln
    if nx * -.6 + ny * -.8 < 0:
        nx, ny = -nx, -ny
    xs = range(int(min(p0[0], p1[0]) - w - 1), int(max(p0[0], p1[0]) + w + 2))
    ys = range(int(min(p0[1], p1[1]) - w - 1), int(max(p0[1], p1[1]) + w + 2))
    for y in ys:
        for x in xs:
            px, py = x + .5 - p0[0], y + .5 - p0[1]
            t = (px * dx + py * dy) / (ln * ln)
            if t < 0 or t > 1:
                continue
            ox, oy = px - t * dx, py - t * dy
            side = ox * nx + oy * ny
            if abs(side) > w:
                continue
            pts[(x, y)] = light if side > w * .35 else shadow if side < -w * .35 else base


def gun_group(pivot, angle_deg, recoil=0.0, snapped=None):
    """barrel + recoil cylinder + breech + muzzle brake as one outlined part;
    recoil slides the barrel and breech back along the axis (the recoil cylinder stays put)"""
    a = math.radians(angle_deg)
    ux, uy = math.cos(a), -math.sin(a)
    nx, ny = -uy, ux                      # perpendicular (points down-right of the axis for this angle)
    px_, py_ = pivot

    def at(t, o=0.0):
        return (px_ + ux * t - nx * o, py_ + uy * t - ny * o)

    pts = {}
    r = recoil
    tube(pts, at(-8 - r), at(3 - r), 3.0, ("c", "b", "a"))     # breech block behind the trunnions
    if snapped is not None:                                    # barrel blown off: short jagged stub
        tube(pts, at(-2 - r), at(snapped), 1.9, ("h", "G", "g"))
        tube(pts, at(16, 1.0), at(19, 1.0), 2.6, ("h", "G", "g")) if snapped > 19 else None
        tip = at(snapped + .8, .9)
        pts[(int(tip[0]), int(tip[1]))] = COL["g"]
        tube(pts, at(-8 - r), at(3 - r), 3.0, ("c", "b", "a"))
        tube(pts, at(-4, 3.4), at(min(15, snapped - 1), 3.4), 1.5, ("d", "c", "b"))
        return pts
    tube(pts, at(-2 - r), at(34 - r), 1.9, ("h", "G", "g"))    # barrel
    tube(pts, at(-4, 3.4), at(15, 3.4), 1.5, ("d", "c", "b"))  # recoil / recuperator cylinder above (steel)
    tube(pts, at(16 - r, 1.0), at(19 - r, 1.0), 2.6, ("h", "G", "g"))  # barrel jacket collar
    tube(pts, at(34 - r), at(38 - r), 2.6, ("c", "b", "a"))    # muzzle brake
    return pts


BURNT = {"h": "g", "G": "a", "g": "j", "c": "b", "d": "c", "o": "a", "O": "j", "q": "a", "r": "R"}


def frame(f, angle=None, wheel=None, lamp=None, extra=None, recoil=0.0, burnt=False, ammo=True, snapped=None):
    """Compose one frame. Pose options (recoil, burnt palette, ammo rack) default to the Idle look."""
    angle = [39, 40, 41, 40][f] if angle is None else angle
    cv = Canvas()
    x0 = 10
    plat_y = GROUND - 3
    cv.part(OUTRIGGER_L, x0 - 4, GROUND - 2)
    cv.part(OUTRIGGER_R, x0 + 35, GROUND - 2)
    cv.part(PLATFORM, x0, plat_y)
    if ammo:
        cv.part(AMMO, x0 + 2, plat_y - 5)
    cv.part(PEDESTAL, x0 + 12, plat_y - 5)
    cv.part(SEAT, x0 + 7, plat_y - 12)
    cx0, cy0 = x0 + 10, plat_y - 15                          # carriage top-left
    pivot = (cx0 + 8.0, cy0 + 4.0)
    cv._put(gun_group(pivot, angle, recoil, snapped))
    # equilibrator struts from the carriage front up to the barrel's underside
    a = math.radians(angle)
    struts = {}
    for k, t in enumerate((9.0, 11.0)):
        top = (pivot[0] + math.cos(a) * t + math.sin(a) * 2.2, pivot[1] - math.sin(a) * t + math.cos(a) * 2.2)
        tube(struts, (cx0 + 12.5 + k, cy0 + 10.5), top, .9, ("c", "b", "a"))
    cv._put(struts)
    cv.part(CARRIAGE, cx0, cy0)
    cv.part(WHEEL[(f if wheel is None else wheel) % 2], cx0 + 2, cy0 + 7)
    lamp_on = (f < 2) if lamp is None else lamp
    cv.px[(cx0 + 13, cy0 + 5)] = COL["r" if lamp_on else "R"]
    if burnt:
        swap = {COL[k]: COL[v] for k, v in BURNT.items()}
        cv.px = {q: swap.get(c, c) for q, c in cv.px.items()}
    if extra:
        extra(cv.px, x0, plat_y, pivot, angle)
    return cv.image()


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "AAGunPixel")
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
