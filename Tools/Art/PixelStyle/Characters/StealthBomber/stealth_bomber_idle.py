#!/usr/bin/env python3
"""Stealth bomber Idle sheet in the After333 unit pixel style.

A flying-wing bomber seen from slightly above, nose to the right (battle flipping is done in code),
floating like SkyBattleship: native 64px grid, 8x -> 512px cells, ENDESGA 64 + #000000 outline,
alpha 0/255. Idle = 4 frames at 12 fps: the airframe bobs 1 px, the hidden exhaust flickers, and the
near-wingtip navigation light blinks.

  py Tools/Art/PixelStyle/Characters/StealthBomber/stealth_bomber_idle.py [out_dir]

Default out_dir: TempBuild/StealthBomberPixel. Never writes into Assets/.
"""
import os
import sys

from PIL import Image

N, G = 64, 8
K = (0, 0, 0)


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


DEEP = hx("2a2f4e")      # trailing panels, intakes
DARK = hx("424c6e")      # main skin
MID = hx("657392")       # centre body
LIGHT = hx("92a1b9")     # leading edge / ridge
SHINE = hx("c7cfdd")     # highlights near the nose
GLASS = hx("0c2e44")
GLASS_HI = hx("0098dc")
GLASS_SHINE = hx("94fdff")
UNDER = hx("1a1932")     # underside strip below the near leading edge
EXH = [hx("0069aa"), hx("00cdf9"), hx("94fdff")]
NAV_ON = hx("ea323c")
NAV_OFF = hx("891e2b")

# Planform in plane units: x forward (nose = 1), y lateral (+ = near wing, toward the viewer).
HALF = [(1.0, 0.0), (0.82, 0.10), (-0.08, 1.0), (-0.30, 0.76), (-0.10, 0.52), (-0.34, 0.27), (-0.20, 0.0)]
PLANFORM = HALF + [(x, -y) for x, y in reversed(HALF[1:-1])]

# Projection to native screen pixels (y down): nose right, near wing down-left, far wing up-left.
LEN, SPAN = 34.0, 44.0
AX = (LEN, 0.0)                    # +x (forward)
AY = (-0.10 * SPAN, 0.28 * SPAN)   # +y (near wing)
ORIGIN = (22.0, 44.0)              # plane origin on the 64px canvas (user lowered it 4 px, 2026-11-23)


def project(x, y):
    return ORIGIN[0] + x * AX[0] + y * AY[0], ORIGIN[1] + x * AX[1] + y * AY[1]


def unproject(sx, sy):
    dx, dy = sx - ORIGIN[0], sy - ORIGIN[1]
    det = AX[0] * AY[1] - AY[0] * AX[1]
    return (dx * AY[1] - dy * AY[0]) / det, (AX[0] * dy - AX[1] * dx) / det


def inside(poly, px, py):
    hit = False
    j = len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]
        xj, yj = poly[j]
        if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi) + xi:
            hit = not hit
        j = i
    return hit


def leading_edge_distance(x, y):
    """plane-space distance behind the leading edge (nose -> wingtip line), per side"""
    ay = abs(y)
    if ay <= 0.10:
        edge_x = 1.0 - (1.0 - 0.82) * ay / 0.10
    else:
        edge_x = 0.82 + (-0.08 - 0.82) * (ay - 0.10) / 0.90
    return edge_x - x


def body(bob):
    screen_poly = [project(x, y) for x, y in PLANFORM]
    screen_poly = [(sx, sy + bob) for sx, sy in screen_poly]
    px = {}
    for sy in range(N):
        for sx in range(N):
            if not inside(screen_poly, sx + .5, sy + .5):
                continue
            x, y = unproject(sx + .5, sy + .5 - bob)
            d = leading_edge_distance(x, y)
            ay = abs(y)
            c = MID if y < -0.24 else DARK                # far wing catches the light
            if ay < 0.24 and x > -0.15:
                c = MID                                   # raised centre body
                if ay < 0.05 and x < 0.62:
                    c = LIGHT                             # spine ridge
            if d < 0.09:
                c = LIGHT if y < 0.15 else DARK          # lit leading edge (far side and nose)
                if x > 0.55 and y < 0.1:
                    c = SHINE
            elif x < -0.02 and ay > 0.12:
                c = DEEP if (x < -0.1 or ay > 0.7) else c  # trailing control surfaces
            # cockpit glazing just behind the nose
            if 0.56 < x < 0.78 and -0.12 < y < 0.08:
                c = GLASS
                if x > 0.68 and y < -0.02:
                    c = GLASS_HI
            # dorsal intakes
            if 0.12 < x < 0.34 and 0.16 < ay < 0.30:
                c = K if x < 0.2 else DEEP
            px[(sx, sy)] = c
    # windscreen glint
    gx, gy = project(0.74, -0.08)
    px[(int(gx), int(gy + bob))] = GLASS_SHINE
    # underside strip: one pixel below the near leading edge (thickness)
    for (sx, sy), c in list(px.items()):
        if (sx, sy + 1) in px:
            continue
        x, y = unproject(sx + .5, sy + .5 - bob)
        if y > 0.05 and leading_edge_distance(x, y) < 0.25:
            px[(sx, sy + 1)] = UNDER
    return px


def outline(px):
    out = dict(px)
    for (x, y) in px:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if q not in px:
                out[q] = K
    return out


def frame(f):
    bob = [0, 0, -1, -1][f]
    px = outline(body(bob))
    # navigation light on the near wingtip (blinks)
    tx, ty = project(-0.06, 0.95)
    px[(int(tx), int(ty + bob))] = NAV_ON if f < 2 else NAV_OFF
    # hidden exhaust shimmer just behind the trailing edge notches (energy: no outline)
    for side in (1, -1):
        ex, ey = project(-0.38, 0.27 * side)
        ex, ey = int(ex), int(ey + bob)
        flick = [(EXH[1], EXH[0]), (EXH[2], EXH[1]), (EXH[1], EXH[0]), (EXH[2], EXH[1])][f]
        if (ex, ey) not in px or px[(ex, ey)] == K:
            px[(ex, ey)] = flick[0]
        px[(ex - 1, ey)] = flick[1]
        if f % 2:
            px[(ex - 2, ey)] = EXH[0]
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < N and 0 <= y < N:
            img.putpixel((x, y), c + (255,))
    return img


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "StealthBomberPixel")
    os.makedirs(dst, exist_ok=True)
    frames = [frame(f) for f in range(4)]
    native = Image.new("RGBA", (N * 4, N), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        native.alpha_composite(f, (N * i, 0))
    native.save(os.path.join(dst, "Idle_64.png"))
    native.resize((N * 4 * G, N * G), Image.NEAREST).save(os.path.join(dst, "Idle.png"))
    print("wrote", dst, frames[0].getbbox())


if __name__ == "__main__":
    main()
