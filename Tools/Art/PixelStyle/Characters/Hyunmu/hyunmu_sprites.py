#!/usr/bin/env python3
"""Hyunmu (현무, Black Tortoise) motion sheets in the After333 paid-pack pixel style.

A dark-shelled tortoise with a blue serpent coiled over its shell. Uses the shared
procedural helpers of the phoenix generator (native 64px, ENDESGA 64, 1px black
outline, binary alpha, x8 nearest upscale). See docs/pixel_art_style_guide.md.

  py Tools/Art/PixelStyle/Characters/Hyunmu/hyunmu_sprites.py [out_dir]

Default out_dir: TempBuild/HyunmuPixel. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Phoenix"))
import phoenix_sprites as px  # noqa: E402

px.COL.update({
    "n": (0x2a, 0x2f, 0x4e),  # shell plate seams
    "b": (0x42, 0x4c, 0x6e),  # shell base
    "c": (0x65, 0x73, 0x92),  # shell light
    "h": (0x92, 0xa1, 0xb9),  # shell highlight
    "g": (0xed, 0xab, 0x50),  # gold rim
    "G": (0xbf, 0x6f, 0x4a),  # gold rim shadow
    "s": (0x13, 0x4c, 0x4c),  # turtle skin dark
    "t": (0x1e, 0x6f, 0x50),  # turtle skin
    "u": (0x33, 0x98, 0x4b),  # turtle skin light
    "v": (0xc7, 0xcf, 0xdd),  # claws / teeth
    "e": (0x00, 0x39, 0x6d),  # serpent dark
    "f": (0x00, 0x69, 0xaa),  # serpent
    "i": (0x00, 0x98, 0xdc),  # serpent light
    "j": (0x00, 0xcd, 0xf9),  # serpent highlight / water
    "q": (0x94, 0xfd, 0xff),  # water foam
    "x": (0xff, 0xeb, 0x57),  # eyes
})
px.DARKER.update({"c": "b", "b": "n", "h": "c", "i": "f", "f": "e", "j": "i", "u": "t", "t": "s"})

FAR, TAIL, BODY, NEAR = px.FAR, px.TAIL, px.BODY, px.NEAR
CX, CY = 29.0, 52.0  # shell centre (dome y 43.5..56, feet end at y 60)


def shell_shade(nx, ny):
    if ny > 0.22:
        return "G" if nx < -0.45 else "g"
    seam = (abs(nx + 0.38) < 0.075 or abs(nx - 0.28) < 0.075) and ny > -0.82
    seam = seam or (abs(ny + 0.28) < 0.1 and abs(nx) < 0.82)
    if seam:
        return "n"
    if nx > 0.3 and ny < -0.62:
        return "h"
    if nx > 0.0 and ny < -0.35:
        return "c"
    if nx < -0.62 or ny > 0.05:
        return "n" if nx < -0.8 else "b"
    return "b"


def skin_shade(nx, ny):
    if ny < -0.35 and nx > -0.3:
        return "u"
    if ny > 0.45 or nx < -0.6:
        return "s"
    return "t"


def leg(cv, xf, x, top, dx, lift, group, depth, far=False):
    part = cv.new_part()
    width = 4 if far else 5
    for yy in range(int(top), 61 - lift):
        for xx in range(width):
            if far:
                c = "s"
            elif xx == 0:
                c = "s"
            elif xx in (2, 3) and yy < top + 3:
                c = "u"
            else:
                c = "t"
            X, Y = xf(x + dx + xx, yy)
            cv.put(math.floor(X), math.floor(Y), c, group, part, depth)
    # claws on the toe row
    for xx in (width - 2, width - 1):
        X, Y = xf(x + dx + xx + 1, 60 - lift)
        cv.put(math.floor(X), math.floor(Y), "s" if far else "v", group, part, depth)


def serpent(cv, xf, f):
    sh = f.get("sh", 0)
    part = cv.new_part()
    coil = [((CX - 13, 57 + sh), (CX - 9, 41 + sh), (CX + 3, 44 + sh))]
    hx, hy = f.get("snake", (CX + 1, 31))
    ctrl = f.get("snake_ctrl", (CX - 6, 36))
    neck = [((CX + 3, 44 + sh), (ctrl[0], ctrl[1] + 2 + sh), (hx - 1.5, hy + 2.5 + sh))]
    for seg in coil + neck:
        px.stroke(cv, xf, *seg, 1.55, 1.2 if seg in neck else 1.0, ["f"], NEAR, 4.0, part=part)
    for seg in coil + neck:  # dorsal highlight on the same part
        p0, p1, p2 = [(p[0], p[1] - 0.9) for p in seg]
        px.stroke(cv, xf, p0, p1, p2, 0.5, 0.4, ["i"], NEAR, 4.01, part=part)
    hy += sh + 2
    px_part = cv.new_part()

    def snake_shade(nx, ny):
        if ny < -0.3 and nx > -0.4:
            return "i"
        if ny > 0.45:
            return "e"
        return "f"
    px.ellipse(cv, xf, hx, hy, 2.6, 1.9, snake_shade, NEAR, 4.05)
    for X, Y, c in [(hx + 0.6, hy - 0.8, "x"), (hx + 1.6, hy - 0.8, "K")]:
        X, Y = xf(X, Y)
        cv.put(math.floor(X), math.floor(Y), c, NEAR, px_part, 4.1)
    if f.get("snake_open"):
        for X, Y, c in [(hx + 2.6, hy + 0.2, "K"), (hx + 1.6, hy + 0.2, "K"), (hx + 3.0, hy + 1.2, "v"),
                        (hx + 2.0, hy + 1.6, "f"), (hx + 3.0, hy + 2.0, "f")]:
            X, Y = xf(X, Y)
            cv.put(math.floor(X), math.floor(Y), c, NEAR, px_part, 4.1)
    cv.tongue = tuple(math.floor(v) for v in xf(hx + 3.6, hy + 0.2))


def hyunmu(f):
    cv = px.Canvas()
    xf = px.Xform(f.get("dx", 0), f.get("dy", 0), f.get("rot", 0), pivot=(CX, 60))
    sh = f.get("sh", 0)  # shell/torso vertical offset (feet stay planted)
    legs = f.get("legs", [(0, 0)] * 4)  # far-rear, far-front, near-rear, near-front: (dx, lift)
    if not f.get("withdrawn"):
        leg(cv, xf, CX - 5, 56 + sh, legs[0][0], legs[0][1], FAR, 0.0, far=True)
        leg(cv, xf, CX + 8, 56 + sh, legs[1][0], legs[1][1], FAR, 0.0, far=True)
    # tail stub and head/neck (group TAIL: outlined where the shell overlaps them)
    px.stroke(cv, xf, (CX - 9, 55 + sh), (CX - 12, 56 + sh), (CX - 14, 57 + sh), 1.2, 0.6, ["t"], TAIL, 1.0)
    hdx, hdy = f.get("head", (0, 0))
    if not f.get("withdrawn"):
        hx, hy = CX + 14 + hdx, 52 + sh + hdy
        px.stroke(cv, xf, (CX + 8, 54 + sh), (CX + 11 + hdx * 0.5, 53 + sh), (hx - 2, hy + 0.5), 2.0, 1.8, ["t"],
                  TAIL, 1.0)
        px.ellipse(cv, xf, hx, hy, 3.5, 2.7, skin_shade, TAIL, 1.1)
        part = cv.new_part()
        for X, Y, c in [(hx + 0.8, hy - 1.0, "K"), (hx + 1.8, hy - 1.0, "x"), (hx + 1.8, hy + 1.0, "s"),
                        (hx + 2.8, hy + 1.0, "s")]:
            X, Y = xf(X, Y)
            cv.put(math.floor(X), math.floor(Y), c, TAIL, part, 1.2)
    # shell dome (clipped flat underneath) + gold rim
    part = cv.new_part()
    rx, ry = 11.5, 8.5
    for yy10 in range(int((CY - ry) * 4), int((CY + ry * 0.45) * 4) + 1):
        yy = yy10 / 4
        for xx10 in range(int((CX - rx) * 4), int((CX + rx) * 4) + 1):
            xx = xx10 / 4
            nx, ny = (xx - CX) / rx, (yy - CY) / ry
            if nx * nx + ny * ny <= 1.0:
                X, Y = xf(xx, yy + sh)
                cv.put(math.floor(X), math.floor(Y), shell_shade(nx, ny), BODY, part, 2.0)
    if not f.get("withdrawn"):
        leg(cv, xf, CX - 10, 56 + sh, legs[2][0], legs[2][1], NEAR, 3.0)
        leg(cv, xf, CX + 3, 56 + sh, legs[3][0], legs[3][1], NEAR, 3.0)
    if f.get("snake_limp"):
        f = dict(f, snake=(CX + 13, 52 - f.get("sh", 0)), snake_ctrl=(CX + 9, 40))
    serpent(cv, xf, f)
    return cv


WATER_SMALL = [(0, 0, "q"), (1, -1, "j"), (1, 1, "j"), (2, 0, "q"), (3, -1, "i"), (3, 1, "j")]
WATER_BURST = [(0, 0, "q"), (1, 0, "w"), (1, -1, "q"), (1, 1, "q"), (2, 0, "q"), (2, -2, "j"), (2, 2, "j"),
               (3, -1, "q"), (3, 1, "j"), (4, 0, "j"), (4, -2, "i"), (4, 2, "i"), (5, -1, "i"), (5, 1, "j"),
               (6, 0, "i"), (3, -3, "j"), (3, 3, "i"), (6, -2, "f"), (6, 2, "f")]


def with_water(cv, pattern):
    tx, ty = cv.tongue
    return px.finish(cv, sparks=[(tx + x, ty + y, c) for x, y, c in pattern])


def with_tongue(cv):
    tx, ty = cv.tongue
    return px.finish(cv, sparks=[(tx, ty, "r"), (tx + 1, ty, "r"), (tx + 2, ty - 1, "r"), (tx + 2, ty + 1, "r")])


def motions():
    m = {}
    m["Idle"] = [
        with_tongue(hyunmu(dict())),
        px.finish(hyunmu(dict(sh=1, snake=(CX + 1, 32), snake_ctrl=(CX - 5, 37), head=(0, 1)))),
    ]
    step = [
        [(2, 1), (-1, 0), (-1, 0), (2, 1)],
        [(0, 0), (0, 0), (0, 0), (0, 0)],
        [(-1, 0), (2, 1), (2, 1), (-1, 0)],
        [(0, 0), (0, 0), (0, 0), (0, 0)],
    ]
    m["Run"] = [
        px.finish(hyunmu(dict(legs=step[0], sh=-1, snake=(CX + 2, 30)))),
        px.finish(hyunmu(dict(legs=step[1], sh=0, snake=(CX + 1, 31)))),
        px.finish(hyunmu(dict(legs=step[2], sh=-1, snake=(CX + 0, 30)))),
        px.finish(hyunmu(dict(legs=step[3], sh=0, snake=(CX + 1, 31)))),
    ]
    m["Attack"] = [
        # serpent coils back, tortoise braces
        px.finish(hyunmu(dict(dx=-1, snake=(CX - 3, 30), snake_ctrl=(CX - 8, 38), head=(-1, 0)))),
        # serpent strikes forward over the tortoise head, water bite
        with_water(hyunmu(dict(dx=2, snake=(CX + 17, 40), snake_ctrl=(CX + 6, 30), snake_open=True,
                               head=(1, 0))), WATER_SMALL),
        with_water(hyunmu(dict(dx=2, snake=(CX + 18, 41), snake_ctrl=(CX + 7, 31), snake_open=True,
                               head=(1, 0))), WATER_BURST),
        # recover
        px.finish(hyunmu(dict(dx=1, snake=(CX + 4, 32), snake_ctrl=(CX - 3, 35)))),
    ]
    m["BeAttacked"] = [
        px.finish(hyunmu(dict(dx=-1, head=(-3, 0), snake=(CX - 4, 32), snake_ctrl=(CX - 8, 37)))),
        px.finish(hyunmu(dict(dx=-2, head=(-4, 0), snake=(CX - 5, 33), snake_ctrl=(CX - 9, 38))),
                  sparks=[(int(CX) + 9, 43, "r"), (int(CX) + 10, 42, "r"), (int(CX) + 11, 44, "r"), (int(CX) + 8, 41, "r")]),
    ]
    withdrawn = hyunmu(dict(withdrawn=True, sh=3, snake_limp=True))
    m["Death"] = [
        px.finish(hyunmu(dict(dx=-2, head=(-3, 1), snake=(CX - 5, 33), snake_ctrl=(CX - 9, 38)))),
        px.finish(hyunmu(dict(sh=2, head=(-1, 3), snake=(CX + 8, 42), snake_ctrl=(CX + 2, 34)))),
        px.finish(hyunmu(dict(sh=3, head=(-2, 3), snake_limp=True))),
        px.finish(withdrawn),
        px.finish(hyunmu(dict(withdrawn=True, sh=3, snake_limp=True)), flash="w"),
    ]
    return m


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "HyunmuPixel")
    os.makedirs(out, exist_ok=True)
    for name, frames in motions().items():
        img = px.to_image(frames)
        img.save(os.path.join(out, f"{name}_64.png"))
        img.resize((img.width * px.SCALE, img.height * px.SCALE), Image.NEAREST).save(os.path.join(out, f"{name}.png"))
        print(f"{name}: {len(frames)} frames")


if __name__ == "__main__":
    main()
