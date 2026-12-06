#!/usr/bin/env python3
"""Stealth bomber Attack / Death sheets and the missile VFX sheets (After333 unit pixel style).

Uses the Idle airframe from stealth_bomber_idle.py (same origin as the user-lowered Idle, so all motions
share one placement). Native 64px grid, 8x -> 512px cells, ENDESGA 64 + #000000 outline, alpha 0/255.

  Attack.png   5 frames @12fps: bomb-bay doors open under the fuselage -> missile lowers on its rack ->
               missile released (falls 3 px, airframe kicks up 1 px) -> doors close (the missile is now VFX).
  Death.png    6 frames @12fps: hit flash -> nose-down tilt with fire -> falls trailing smoke ->
               breaks in two -> crashes on the ground line -> smoking wreck.
  Missile.png  3 frames, 24px native cells (192px): 0-1 missile with flickering rocket flame (nose right),
               2 = trail smoke puff. Same pixel size as the unit when drawn at cell*24/64.
  Explosion.png 8 frames, 48px native cells (384px): flash -> fireball -> smoke; drawn at cell*48/64.

  py Tools/Art/PixelStyle/Characters/StealthBomber/stealth_bomber_sprites.py [out_dir]

Default out_dir: TempBuild/StealthBomberPixel. Never writes into Assets/. Prints the missile release
point (normalized cell coords) that StealthBomberPresentationAssets uses.
"""
import math
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import stealth_bomber_idle as idle  # noqa: E402

N, G = 64, 8
K = (0, 0, 0)
hx = idle.hx

M_LIGHT, M_MID, M_DARK = hx("c7cfdd"), hx("92a1b9"), hx("424c6e")
M_RED, M_RED_DARK = hx("ea323c"), hx("891e2b")
FLAME = [hx("ffeb57"), hx("ffa214"), hx("ed7614")]
SMOKE = [hx("b4b4b4"), hx("858585"), hx("5d5d5d"), hx("3d3d3d")]
FIRE = [hx("ffffff"), hx("ffeb57"), hx("ffc825"), hx("ffa214"), hx("ed7614"), hx("c64524"), hx("8e251d")]
BAY = hx("0e071b")
DOOR = hx("2a2f4e")

BAY_X = 36          # fuselage column the bomb bay sits under (native)


def missile_pixels(ox, oy, lit=None):
    """missile body (nose right) with its top-left body pixel at (ox, oy); returns {(x, y): colour}"""
    px = {}
    for x in range(10):
        px[(ox + x, oy)] = M_LIGHT if x > 0 else M_MID
        px[(ox + x, oy + 1)] = M_MID
        px[(ox + x, oy + 2)] = M_DARK
    for y in range(3):                # red warhead, tapering to a point
        px[(ox + 10, oy + y)] = M_RED if y < 2 else M_RED_DARK
    px[(ox + 11, oy + 1)] = M_RED
    px[(ox + 11, oy)] = M_RED
    px[(ox + 12, oy + 1)] = M_RED_DARK
    for x in (ox + 4, ox + 5):        # yellow warning band
        px[(x, oy + 1)] = FLAME[0]
    for fy in (oy - 1, oy - 2, oy + 3, oy + 4):   # tail fins
        px[(ox, fy)] = M_DARK
        if fy in (oy - 1, oy + 3):
            px[(ox + 1, fy)] = M_DARK
    px = idle.outline(px)
    if lit is not None:               # rocket flame behind the tail (energy: no outline)
        a, b = FLAME[lit], FLAME[(lit + 1) % 2 + 1]
        for y in (oy, oy + 1, oy + 2):
            px[(ox - 2, y)] = a
            px[(ox - 3, y)] = b if y != oy + 1 else a
        px[(ox - 4, oy + 1)] = b
        if lit == 0:
            px[(ox - 5, oy + 1)] = FLAME[2]
    return px


def bottom_edge(px, x):
    ys = [y for (xx, y) in px if xx == x]
    return max(ys) if ys else None


def to_image(px):
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < N and 0 <= y < N:
            img.putpixel((x, y), c + (255,))
    return img


def sheet(frames, cell=N):
    out = Image.new("RGBA", (cell * len(frames), cell), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        out.alpha_composite(f, (cell * i, 0))
    return out.resize((out.width * G, out.height * G), Image.NEAREST)


# ---------------------------------------------------------------- Attack
def attack_frames():
    frames, release = [], None
    # (bob, doors 0 closed/1 half/2 open, missile drop below the belly or None)
    plan = [(0, 0, None), (0, 1, 0), (0, 2, 3), (-1, 2, 7), (0, 1, None)]
    for i, (bob, doors, drop) in enumerate(plan):
        px = idle.outline(idle.body(bob))
        belly = bottom_edge(px, BAY_X)                  # the outline row under the fuselage
        if doors:
            for x in range(BAY_X - 6, BAY_X + 7):       # open bay slot along the belly
                if (x, belly - 1) in px and px[(x, belly - 1)] != K:
                    px[(x, belly - 1)] = BAY
            door_cells = []
            for side in (-1, 1):                        # doors swing down at both ends of the slot
                for d in range(doors + 1):
                    door_cells.append((BAY_X + side * (7 + (d if doors == 2 else 0)), belly + d))
            for cell in door_cells:
                px[cell] = DOOR
            merge_outline(px, door_cells)
        if drop is not None:
            mx, my = BAY_X - 6, belly - 2 + drop
            if drop == 0:
                # still inside the bay: only the lower part peeks out of the slot
                for (x, y), c in missile_pixels(mx, my).items():
                    if y >= belly:
                        px[(x, y)] = c
            else:
                px.update(missile_pixels(mx, my))
                if i == 2:                              # rack arm holding it
                    px[(BAY_X, belly)] = M_DARK
            if i == 3:
                release = (mx + 5.5, my + 1.5)          # missile body centre (native) at release
        frames.append(to_image(px))
    return frames, release


def merge_outline(px, cells):
    for (x, y) in cells:
        for dx, dy in ((1, 0), (-1, 0), (0, 1)):
            q = (x + dx, y + dy)
            if q not in px:
                px[q] = K
    return px


# ---------------------------------------------------------------- Death
def rotate(px, deg, cx, cy):
    a = math.radians(deg)
    ca, sa = math.cos(a), math.sin(a)
    out = {}
    xs = [x for x, _ in px]
    ys = [y for _, y in px]
    for ty in range(min(ys) - 12, max(ys) + 13):
        for tx in range(min(xs) - 12, max(xs) + 13):
            dx, dy = tx + .5 - cx, ty + .5 - cy
            sx, sy = ca * dx + sa * dy + cx, -sa * dx + ca * dy + cy
            key = (int(math.floor(sx)), int(math.floor(sy)))
            if key in px:
                out[(tx, ty)] = px[key]
    return out


def shift(px, dx, dy):
    return {(x + dx, y + dy): c for (x, y), c in px.items()}


def blob(px, cx, cy, r, colours, seed=0, over=True):
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            wob = ((x * 7 + y * 13 + seed * 31) % 5) * .18
            d = math.hypot(x - cx, (y - cy) * 1.1)
            if d <= r - wob:
                t = d / max(r, .1)
                c = colours[min(len(colours) - 1, int(t * len(colours)))]
                if over or (x, y) not in px:
                    px[(x, y)] = c


def ground_shift(px, drop, ground=61):
    """move down by `drop` but never below the ground line"""
    lowest = max(y for _, y in px)
    return shift(px, 0, min(drop, ground - 1 - lowest))


def death_frames():
    base = idle.body(0)
    cx, cy = 31.0, 44.0
    frames = []
    # 0: hit flash - lighter skin, sparks
    px = idle.outline({k: (idle.SHINE if c in (idle.LIGHT, idle.MID) else idle.MID if c == idle.DARK else c)
                       for k, c in base.items()})
    for x, y in ((40, 40), (43, 38), (38, 37)):
        px[(x, y)] = FIRE[1]
    frames.append(to_image(px))
    # 1: nose dips, fire on the spine
    px = idle.outline(ground_shift(rotate(base, 8, cx, cy), 1))
    blob(px, 36, 44, 2.4, FIRE[1:5], 1)
    blob(px, 26, 41, 1.8, SMOKE[1:], 0, over=False)
    frames.append(to_image(px))
    # 2: steeper dive, bigger fire, smoke trail
    px = idle.outline(ground_shift(rotate(base, 16, cx, cy), 3))
    blob(px, 37, 47, 3.0, FIRE[1:6], 2)
    for i, (sx, sy, r) in enumerate(((26, 41, 2.8), (20, 37, 2.3), (15, 34, 1.7))):
        blob(px, sx, sy, r, SMOKE[1:], i, over=False)
    frames.append(to_image(px))
    # 3: nose hits the ground, airframe bursts into flame
    px = idle.outline(ground_shift(rotate(base, 24, cx, cy), 6))
    blob(px, 40, 54, 4.5, FIRE[0:7], 3)
    for i, (sx, sy, r) in enumerate(((27, 42, 3.2), (21, 37, 2.6), (16, 33, 2.0))):
        blob(px, sx, sy, r, SMOKE, i, over=False)
    frames.append(to_image(px))
    # 4: flattened burning wreck on the ground line
    wreck = flatten(base, 61)
    px = idle.outline(wreck)
    blob(px, 32, 56, 5.0, FIRE[0:7], 4)
    blob(px, 25, 50, 3.0, SMOKE[1:], 5, over=False)
    blob(px, 39, 49, 2.6, SMOKE[1:], 6, over=False)
    frames.append(to_image(px))
    # 5: smoking wreck
    px = idle.outline(wreck)
    blob(px, 32, 58, 2.0, FIRE[2:6], 7)
    for i, (sx, sy, r) in enumerate(((30, 53, 2.6), (34, 48, 2.2), (31, 44, 1.6))):
        blob(px, sx, sy, r, SMOKE[1:], 8 + i, over=False)
    frames.append(to_image(px))
    return frames


def flatten(px, ground):
    """squash the airframe to a third of its height and sit it on the ground line (wreck)"""
    xs = [x for x, _ in px]
    ys = [y for _, y in px]
    y0, y1 = min(ys), max(ys)
    out = {}
    for (x, y), c in px.items():
        ny = ground - 1 - int((y1 - y) / 3)
        nx = x
        if ((x * 5 + y * 3) % 7) == 0:
            c = idle.DEEP                               # scorch marks
        out[(nx, ny)] = c
    return out


# ---------------------------------------------------------------- VFX
def missile_vfx():
    cells = []
    for lit in (0, 1):
        img = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
        for (x, y), c in missile_pixels(7, 10, lit).items():  # body centre (12.5, 11.5) of the 24 cell
            if 0 <= x < 24 and 0 <= y < 24:
                img.putpixel((x, y), c + (255,))
        cells.append(img)
    puff = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    px = {}
    blob(px, 11.5, 11.5, 4.2, SMOKE[0:3], 0)
    for (x, y), c in px.items():
        puff.putpixel((x, y), c + (255,))
    cells.append(puff)
    out = Image.new("RGBA", (24 * 3, 24), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        out.alpha_composite(c, (24 * i, 0))
    return out.resize((out.width * G, out.height * G), Image.NEAREST)


def explosion_vfx():
    S = 48
    c = S / 2 - .5
    cells = []
    for f in range(8):
        px = {}
        if f == 0:
            blob(px, c, c, 4, FIRE[0:3], 0)
            for k in range(8):
                a = k * math.pi / 4
                for i in range(5, 9 if k % 2 == 0 else 7):
                    px[(int(round(c + i * math.cos(a))), int(round(c + i * math.sin(a))))] = FIRE[1 if i < 7 else 3]
        elif f <= 3:
            r = [0, 8, 11, 13][f]
            blob(px, c, c, r, FIRE[max(0, f - 1):7], f)
            if f == 3:
                for k, (dx, dy) in enumerate(((-8, -9), (7, -10), (0, -12))):
                    blob(px, c + dx, c + dy, 3.5, SMOKE[1:], k, over=False)
        else:
            age = f - 4                                  # 0..3
            for k in range(7):
                a = k * 2 * math.pi / 7 + age * .3
                d = 6 + age * 3.2
                r = 5.5 - age * 1.1
                if r <= .8:
                    continue
                blob(px, c + d * math.cos(a), c + d * math.sin(a) - age * 2.5, r,
                     SMOKE[min(3, age):] if age > 0 else SMOKE, k + f)
            if age < 2:
                blob(px, c, c, 7 - age * 3, FIRE[3:7] if age == 0 else FIRE[4:7], f)
            for k in range(6 - age):                     # embers
                a = k * 1.1 + age
                d = 12 + age * 4
                px[(int(c + d * math.cos(a)), int(c + d * math.sin(a)))] = FIRE[2 + min(age, 3)]
        img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        for (x, y), col in px.items():
            if 0 <= x < S and 0 <= y < S:
                img.putpixel((x, y), col + (255,))
        cells.append(img)
    out = Image.new("RGBA", (S * 8, S), (0, 0, 0, 0))
    for i, cimg in enumerate(cells):
        out.alpha_composite(cimg, (S * i, 0))
    return out.resize((out.width * G, out.height * G), Image.NEAREST)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "StealthBomberPixel")
    os.makedirs(dst, exist_ok=True)
    attack, release = attack_frames()
    sheet(attack).save(os.path.join(dst, "Attack.png"))
    sheet(death_frames()).save(os.path.join(dst, "Death.png"))
    missile_vfx().save(os.path.join(dst, "Missile.png"))
    explosion_vfx().save(os.path.join(dst, "Explosion.png"))
    rx, ry = release
    print("wrote", dst)
    print("release point (normalized, y up): (%.4f, %.4f)" % ((rx + .5) / N, 1 - (ry + .5) / N))


if __name__ == "__main__":
    main()
