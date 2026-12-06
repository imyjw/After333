#!/usr/bin/env python3
"""Military robot dog Attack / Death sheets and the bullet-burst VFX (After333 pixel style).

Reuses the parts of robot_dog_idle.py (same origin, same grids) so every motion lines up with
Idle. Native 64px cells, 8x -> 512px, ENDESGA 64 + #000000 outline, alpha 0/255.

  Attack.png   5 frames @12 fps: brace (body dips 1 px) -> fire A (big muzzle flash, rifle recoils
               1 px, casing ejects) -> fire B (small flash, second casing) -> fire A -> recover
               (muzzle smoke). Bullets are VFX, not part of the sprite.
  BeAttacked.png 2 frames @12 fps: knocked back 1 px with sparks, then sinks 1 px.
  Death.png    6 frames @12 fps, no loop (user hand-edited; kept unless --overwrite-death): sparks + LED dies -> legs buckle (crouch) -> legs splay,
               hull drops onto them, rifle mount breaks and the barrel droops, smoke rises ->
               smoke thins -> wreck with a last wisp.
  Bullet.png   2 cells of 16 native px (128 px): tracer round pointing right (flicker pair).
  Impact.png   5 cells of 16 native px (128 px): white hit spark -> sparks -> dust.
  burst_preview.gif  attacker + dummy target: the whole burst at game speed (review only).

Muzzle (Attack frames 1/3, recoiled): native (46, 37) in the 64 cell = normalized (0.727, 0.414)
from the cell's bottom-left. Suggested timing: shots on Attack frames 1-3, two per frame
(every 1/24 s, 6 rounds), each round flying ~0.12 s, impact sheet at 20 fps.

  py Tools/Art/PixelStyle/Characters/RobotDog/robot_dog_sprites.py [out_dir]

Default out_dir: TempBuild/RobotDogPixel. Never writes into Assets/.
"""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from robot_dog_idle import (AMMO, ANTENNA, BODY, COL, GROUND, GUN, HANDLE, HIP, LEG, LEG_HIP_COL,  # noqa: E402
                            MOUNT, SENSOR, N, G, Canvas, darker)


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


WHITE, YEL, ORA, RED_O = hx("ffffff"), hx("ffeb57"), hx("ffa214"), hx("ed7614")
SMOKE = [hx("b4b4b4"), hx("858585"), hx("5d5d5d"), hx("3d3d3d")]
BRASS = hx("edab50")

LEG_CROUCH = [  # 9x11 buckling leg, hip centre (col 6, row 1)
    ".....cdcb",
    "...ccdcb.",
    ".ccdcb...",
    "cdcbb....",
    "cKba.....",
    ".bbaa....",
    "...bbaa..",
    ".....ba..",
    ".....ba..",
    ".....kkk.",
    ".....kkk.",
]
LEG_SPLAY = [  # 10x4 collapsed leg folded along the ground, hip centre (col 6, row 0)
    ".....cdcb.",
    "..ccdcb...",
    "cdcbbaaa..",
    "cKbaaaabkk",
]
LEGS = {"stand": LEG, "crouch": LEG_CROUCH, "splay": LEG_SPLAY}
HIP_ROW = {"stand": 1, "crouch": 1, "splay": 0}

FLASH_A = [  # big muzzle flash, centre row 2 sits on the barrel's top row
    "...O...",
    ".OYYO.O",
    "OYWWWYY",
    ".OYYO.O",
    "...O...",
]
FLASH_B = [
    "OY.",
    "YWY",
    "OY.",
]
FLASH_COL = {"W": WHITE, "Y": YEL, "O": ORA}


def droop(grid, start_col, every):
    """lower every column >= start_col by 1 px per `every` columns (barrel hanging down)"""
    extra = (len(grid[0]) - start_col) // every + 1
    rows = [["."] * len(grid[0]) for _ in range(len(grid) + extra)]
    for j, row in enumerate(grid):
        for i, ch in enumerate(row):
            off = 0 if i < start_col else (i - start_col) // every + 1
            rows[j + off][i] = ch
    return ["".join(r) for r in rows]


def compose(pose="stand", body_dy=0, gun_dx=0, gun_dy=0, gun_grid=None, led="rR", lens="I",
            antenna=True, ant_on=True, overlay=None, dx=0):
    cv = Canvas()
    bx = 16 + dx
    leg = LEGS[pose]
    hip_y = GROUND - len(leg) + 1 + HIP_ROW[pose]
    by = hip_y - 4 + body_dy
    rear, front = bx + 5, bx + 21
    def leg_at(x, near):
        g, col = leg, LEG_HIP_COL
        if pose == "splay" and x >= front:          # front legs collapse forward, rear legs back
            g, col = [row[::-1] for row in leg], len(leg[0]) - 1 - LEG_HIP_COL
        cv.part(g if near else darker(g), x - col, hip_y - HIP_ROW[pose])
    for x in (rear + 5, front + 5):
        leg_at(x, False)
    if antenna:
        cv.part(ANTENNA, bx + 1, by - 5, {"T": COL["r"] if ant_on else COL["R"]})
    cv.part(HANDLE, bx + 20, by - 2)
    cv.part([row.replace("{L}", led) for row in BODY], bx, by)
    g1, g2 = (lens + "a", "Ba") if lens != "L" else ("La", "La")
    cv.part([row.replace("{G}", g1 if i == 1 else g2) for i, row in enumerate(SENSOR)], bx + 27, by)
    cv.part(AMMO, bx + 3, by - 4)
    cv.part(MOUNT, bx + 13, by - 2)
    gx, gy = bx + 10 + gun_dx, by - 7 + gun_dy
    cv.part(gun_grid or GUN, gx, gy)
    for x in (rear, front):
        leg_at(x, True)
    if pose != "splay":                               # collapsed: hull covers the actuators
        for x in (rear, front):
            cv.part(HIP, x - 2, hip_y - 2 + body_dy)
    if overlay:
        overlay(cv.px, bx, by, gx, gy)
    return cv.image()


def stamp(px, grid, x0, y0, colours):
    for j, row in enumerate(grid):
        for i, ch in enumerate(row):
            if ch != ".":
                px[(x0 + i, y0 + j)] = colours[ch]


def blob(px, cx, cy, r, colours, seed=0):
    rnd = random.Random(seed)
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            d = math.hypot(x + .5 - cx, (y + .5 - cy) * 1.1)
            if d <= r - rnd.random() * .6:
                # solid puff: lit upper-left, darker toward the lower-right rim
                lit = ((x + .5 - cx) + (y + .5 - cy)) / max(r, 1)
                k = 0 if lit < -.4 else 1 if lit < .5 else 2
                px[(x, y)] = colours[min(k, len(colours) - 1)]


def sparks(px, cx, cy, n, spread, seed):
    rnd = random.Random(seed)
    for _ in range(n):
        a = rnd.random() * math.tau
        d = rnd.random() * spread
        x, y = int(cx + d * math.cos(a)), int(cy + d * math.sin(a) * .7)
        px[(x, y)] = rnd.choice((WHITE, YEL, YEL, ORA))


def attack_frames():
    out = []

    def fire(big, casings):
        def ov(px, bx, by, gx, gy):
            if big:
                stamp(px, FLASH_A, gx + 20, gy, FLASH_COL)
            else:
                stamp(px, FLASH_B, gx + 20, gy + 1, FLASH_COL)
            for (dx, dy) in casings:
                px[(gx + dx, gy + dy)] = BRASS
        return ov

    out.append(compose(body_dy=1))                                                       # brace
    out.append(compose(body_dy=1, gun_dx=-1, overlay=fire(True, [(4, 0)])))              # fire A
    out.append(compose(body_dy=1, overlay=fire(False, [(3, -2), (5, 0)])))               # fire B
    out.append(compose(body_dy=1, gun_dx=-1, overlay=fire(True, [(2, -3), (4, 0)])))     # fire A

    def smoke(px, bx, by, gx, gy):
        px[(gx + 21, gy + 1)] = SMOKE[1]
        px[(gx + 22, gy)] = SMOKE[0]
        px[(gx + 22, gy + 1)] = SMOKE[1]
        px[(gx + 23, gy - 1)] = SMOKE[2]
        px[(gx + 1, gy - 4)] = BRASS
    out.append(compose(overlay=smoke))                                                   # recover
    return out


def death_frames():
    drooped = droop(GUN, 9, 3)
    out = []

    def hit(px, bx, by, gx, gy):
        sparks(px, bx + 14, by + 2, 10, 7, 1)
        sparks(px, bx + 28, by + 1, 4, 3, 2)
    out.append(compose(led="RR", lens="B", ant_on=False, overlay=hit))

    def buckle(px, bx, by, gx, gy):
        sparks(px, bx + 12, by + 1, 6, 6, 3)
        blob(px, bx + 18, by - 1, 2.2, SMOKE[1:], 4)
    out.append(compose("crouch", led="RR", lens="L", ant_on=False, gun_dy=1, overlay=buckle))

    def smoke(stage):
        def ov(px, bx, by, gx, gy):
            if stage == 0:
                blob(px, bx + 9, by - 6, 2.6, SMOKE[1:], 5)
                sparks(px, bx + 24, by + 2, 4, 3, 7)
            elif stage == 1:
                blob(px, bx + 9, by - 10, 3.4, SMOKE[0:3], 8)
                blob(px, bx + 10, by - 5, 1.8, SMOKE[1:], 9)
            elif stage == 2:
                blob(px, bx + 8, by - 14, 2.8, SMOKE[0:3], 10)
                blob(px, bx + 10, by - 8, 1.4, SMOKE[1:3], 11)
            else:
                px[(bx + 9, by - 6)] = SMOKE[1]
                px[(bx + 8, by - 8)] = SMOKE[0]
                px[(bx + 9, by - 10)] = SMOKE[1]
        return ov

    out.append(compose("splay", led="RR", lens="L", ant_on=False, gun_dy=0, gun_grid=drooped, overlay=smoke(0)))
    out.append(compose("splay", led="RR", lens="L", antenna=False, gun_dy=1, gun_grid=drooped, overlay=smoke(1)))
    out.append(compose("splay", led="RR", lens="L", antenna=False, gun_dy=1, gun_grid=drooped, overlay=smoke(2)))
    out.append(compose("splay", led="RR", lens="L", antenna=False, gun_dy=1, gun_grid=drooped, overlay=smoke(3)))
    return out


def cell_image(px, S):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < S and 0 <= y < S:
            img.putpixel((x, y), c + (255,))
    return img


def bullet_cells():
    S = 16
    a = {}
    for i, c in enumerate([RED_O, ORA, ORA, YEL, YEL, YEL, WHITE, WHITE]):
        a[(4 + i, 8)] = c
    a[(10, 7)], a[(11, 7)] = YEL, WHITE
    b = {}
    for i, c in enumerate([ORA, ORA, YEL, YEL, WHITE, WHITE]):
        b[(6 + i, 8)] = c
    b[(10, 7)], b[(11, 7)], b[(11, 9)] = YEL, WHITE, YEL
    return [cell_image(a, S), cell_image(b, S)]


def impact_cells():
    S, c = 16, 7.5
    cells = []
    for f in range(5):
        px = {}
        if f == 0:
            for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                px[(int(c) + dx, int(c) + dy)] = WHITE
            for (dx, dy) in ((2, 0), (-2, 0), (0, 2), (0, -2), (2, 2), (-2, -2), (2, -2), (-2, 2)):
                px[(int(c) + dx, int(c) + dy)] = YEL
        elif f == 1:
            px[(int(c), int(c))] = WHITE
            for k in range(8):
                ang = k * math.pi / 4 + .2
                for d in (2, 3):
                    px[(int(round(c + d * math.cos(ang))), int(round(c + d * math.sin(ang))))] = YEL if d == 2 else ORA
        elif f == 2:
            blob(px, c, c + 1, 2.0, SMOKE[0:2], 12)
            for k in range(6):
                ang = k * math.pi / 3 + .5
                px[(int(round(c + 5 * math.cos(ang))), int(round(c + 4 * math.sin(ang))))] = ORA
        elif f == 3:
            blob(px, c, c, 3.0, SMOKE[0:3], 13)
            for k in range(3):
                ang = k * 2.1 + 1
                px[(int(round(c + 6 * math.cos(ang))), int(round(c + 5 * math.sin(ang))))] = RED_O
        else:
            blob(px, c, c - 1, 2.2, SMOKE[1:3], 14)
        cells.append(cell_image(px, S))
    return cells


def sheet(frames, cell):
    out = Image.new("RGBA", (cell * len(frames), cell), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        out.alpha_composite(im, (cell * i, 0))
    return out


def burst_preview(attack, idle, bullets, impacts, path):
    """attacker cell + dummy target two cells right; 30 fps; bullets fly in native px"""
    W, H = 64 * 3, 64
    target = Canvas()
    target.part(["bbbbbb", "bcccca", "bcccca", "bcccca", "bcccca", "baaaaa"] + ["..ba.."] * 4, 29, 50)
    timg = target.image()                                  # local 64 cell, composited 2 cells right
    muzzle = (46, 37)
    hit = (64 * 2 + 31, 52)
    fps, frames = 30, []
    shots = [1 / 12 + i / 24 for i in range(6)]
    flight = .12
    total = 5 / 12 + flight + 5 / 20 + .35
    for k in range(int(total * fps)):
        t = k / fps
        canvas = Image.new("RGBA", (W, H), (58, 66, 78, 255))
        af = int(t * 12)
        canvas.alpha_composite(attack[af] if af < 5 else idle[(af - 5) % 4], (0, 0))
        canvas.alpha_composite(timg, (64 * 2, 0))
        for i, s in enumerate(shots):
            u = (t - s) / flight
            jy = (i % 3 - 1)
            if 0 <= u < 1:
                x = muzzle[0] + (hit[0] - muzzle[0]) * u - 8
                y = muzzle[1] + (hit[1] + jy - muzzle[1]) * u - 8
                canvas.alpha_composite(bullets[i % 2].rotate(-math.degrees(math.atan2(hit[1] - muzzle[1], hit[0] - muzzle[0])),
                                                             resample=Image.NEAREST), (int(x), int(y)))
            v = int((t - s - flight) * 20)
            if 0 <= v < 5:
                canvas.alpha_composite(impacts[v], (hit[0] - 8 - i % 2, hit[1] + jy - 8))
        frames.append(canvas.resize((W * 4, H * 4), Image.NEAREST).convert("P", palette=Image.ADAPTIVE))
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=int(1000 / fps), loop=0)


def beattacked_frames():
    """2 frames @12 fps (loop): knocked back 1 px with sparks off the sensor, then sinks 1 px"""
    def sparks_front(px, bx, by, gx, gy):
        sparks(px, bx + 31, by + 2, 5, 3, 21)
    return [compose(dx=-1, led="RR", overlay=sparks_front),
            compose(dx=-1, body_dy=1, led="rR")]


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dst = args[0] if args else os.path.join("TempBuild", "RobotDogPixel")
    os.makedirs(dst, exist_ok=True)
    attack, death = attack_frames(), death_frames()
    sheets = [("Attack", attack), ("BeAttacked", beattacked_frames())]
    # Death.png was hand-edited by the user (2026-11-23); only regenerate it on request.
    if "--overwrite-death" in sys.argv or not os.path.exists(os.path.join(dst, "Death.png")):
        sheets.append(("Death", death))
    for name, frames in sheets:
        native = sheet(frames, N)
        native.save(os.path.join(dst, name + "_64.png"))
        native.resize((native.width * G, N * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
    bullets, impacts = bullet_cells(), impact_cells()
    for name, cells in (("Bullet", bullets), ("Impact", impacts)):
        s = sheet(cells, 16)
        s.resize((s.width * G, 16 * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
    from robot_dog_idle import frame as idle_frame
    burst_preview(attack, [idle_frame(f) for f in range(4)], bullets, impacts, os.path.join(dst, "burst_preview.gif"))
    print("wrote", dst, "attack", [f.getbbox() for f in attack], "death", [f.getbbox() for f in death])


if __name__ == "__main__":
    main()
