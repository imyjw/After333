#!/usr/bin/env python3
"""Tank Attack / Death sheets and the shell VFX (After333 pixel style).

Reuses tank_idle.py parts and its frame() composer (same origin), so every motion lines up with Idle.
Native 64px cells, 8x -> 512px, ENDESGA 64 + #000000 outline, alpha 0/255.

  Attack.png     5 frames @12 fps: brace (hull dips 1 px) -> FIRE (gun recoils 2 px, turret rocks back 1 px,
                 big muzzle blast with brake side-jets, dust kicked up at the front of the tracks) -> recoil
                 held, smoke ring -> gun runs out, smoke drifts -> recover, last wisp.
                 The shell is VFX: it leaves the muzzle on frame 1.
  Death.png      6 frames @12 fps, no loop: hit sparks + deck fire -> turret-ring blast lifts the turret ->
                 turret thrown up in a fireball -> turret crashes back crooked, gun drooping, hull charred ->
                 burning wreck with black smoke -> smouldering wreck.
  BeAttacked.png 2 frames @12 fps: armour sparks, tank rocks back 1 px, then settles.
                 (Death.png: user hand-edited to 8 frames on 2026-11-24; kept unless --overwrite-death.)
  Shell.png      2 cells of 16 native px (128 px): tracer shell pointing right (flicker pair).
  Explosion.png  7 cells of 32 native px (256 px): flash -> fireball -> smoke.
  shell_preview.gif  attacker + dummy target two cells right, at game speed (review only).

Muzzle exit on Attack frame 1 (recoiled): native (54, 45.5) = normalized (0.844, 0.289) from the cell's
bottom-left; Idle muzzle exit native (57, 44.5).

  py Tools/Art/PixelStyle/Characters/Tank/tank_sprites.py [out_dir]

Default out_dir: TempBuild/TankPixel. Never writes into Assets/.
"""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tank_idle import BARREL, EVACUATOR, MUZZLE, N, G, Canvas, frame  # noqa: E402


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


WHITE, YEL, GOLD, ORA, RED_O, RED = hx("ffffff"), hx("ffeb57"), hx("ffc825"), hx("ffa214"), hx("ed7614"), hx("c64524")
SMOKE_L = [hx("b4b4b4"), hx("858585"), hx("5d5d5d")]
SMOKE_D = [hx("5d5d5d"), hx("3d3d3d"), hx("272727")]
DUST = [hx("e69c69"), hx("bf6f4a"), hx("8a4836")]
FIRE = [WHITE, YEL, GOLD, ORA, RED_O, RED]
BURNT = {"h": "g", "G": "a", "g": "j", "c": "b", "d": "c", "y": "a", "b": "a"}

FLASH_BIG = [
    "....O....",
    "..OYY.O..",
    ".OYWWYYO.",
    "YWWWWWWYO",
    ".OYWWYYO.",
    "..OYY.O..",
    "....O....",
]
FLASH_SMALL = [
    ".OY..",
    "YWWYO",
    ".OY..",
]
FLASH_COL = {"W": WHITE, "Y": YEL, "O": ORA}


def gun_grid():
    """barrel + fume extractor + muzzle brake as one 17x4 grid (origin = gun x + 21, turret row + 2)"""
    rows = [["."] * 17 for _ in range(4)]
    for j, row in enumerate(BARREL):
        for i, ch in enumerate(row):
            rows[j + 1][i] = ch
    for j, row in enumerate(EVACUATOR):
        for i, ch in enumerate(row):
            rows[j][5 + i] = ch
    for j, row in enumerate(MUZZLE):
        for i, ch in enumerate(row):
            rows[j][14 + i] = ch
    return ["".join(r) for r in rows]


def droop(grid, offsets):
    """lower whole column groups (offsets[i] px for column i) so sleeves and the brake stay intact"""
    rows = [["."] * len(grid[0]) for _ in range(len(grid) + max(offsets))]
    for j, row in enumerate(grid):
        for i, ch in enumerate(row):
            rows[j + offsets[i]][i] = ch
    return ["".join(r) for r in rows]


# barrel root 0, fume extractor + middle 1, muzzle brake 2 (17 columns)
DROOP = [0] * 5 + [1] * 9 + [2] * 3


def stamp(px, grid, x0, y0, colours):
    for j, row in enumerate(grid):
        for i, ch in enumerate(row):
            if ch != ".":
                px[(x0 + i, y0 + j)] = colours[ch]


def blob(px, cx, cy, r, colours, seed=0, over=True):
    rnd = random.Random(seed)
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            d = math.hypot(x + .5 - cx, (y + .5 - cy) * 1.1)
            if d <= r - rnd.random() * .7 and (over or (x, y) not in px):
                lit = ((x + .5 - cx) + (y + .5 - cy)) / max(r, 1)
                k = 0 if lit < -.4 else 1 if lit < .5 else 2
                px[(x, y)] = colours[min(k, len(colours) - 1)]


def fireball(px, cx, cy, r, seed, hot=0):
    """layered fire: white/yellow core, orange body, red rim"""
    blob(px, cx, cy, r, FIRE[min(hot + 3, 5):] + [RED], seed)
    blob(px, cx, cy - .3, r * .72, FIRE[min(hot + 2, 4):], seed + 1)
    blob(px, cx, cy - .5, r * .42, FIRE[hot:hot + 2], seed + 2)


def sparks(px, cx, cy, n, spread, seed):
    rnd = random.Random(seed)
    for _ in range(n):
        a = rnd.random() * math.tau
        d = rnd.random() * spread
        px[(int(cx + d * math.cos(a)), int(cy + d * math.sin(a) * .7))] = rnd.choice((WHITE, YEL, YEL, ORA))


def muzzle_exit(gx, turret_y):
    """first column past the muzzle brake and the barrel's top row"""
    return gx + 38, turret_y + 3


# --------------------------------------------------------------------------- Attack
def attack_frames():
    out = []
    out.append(frame(0, bob=1, ant=0))                                               # brace

    def fire(px, x0, hull_y, turret_y, gx):
        mx, my = muzzle_exit(gx, turret_y)
        stamp(px, FLASH_BIG, mx, my - 3, FLASH_COL)
        for dy in (-2, -3):                                                            # brake side jets
            px[(mx - 2, turret_y + 2 + dy)] = YEL if dy == -2 else ORA
            px[(mx - 2, turret_y + 7 - dy)] = YEL if dy == -2 else ORA
        for k, (dx, r) in enumerate(((36, 1.8), (39, 1.4), (33, 1.2))):               # dust at the tracks
            blob(px, x0 + dx, 59.5, r, DUST, 30 + k, over=False)
    out.append(frame(1, bob=0, ant=-1, turret_dx=-1, gun_dx=-2, extra=fire))         # FIRE

    def ring(px, x0, hull_y, turret_y, gx):
        mx, my = muzzle_exit(gx, turret_y)
        stamp(px, FLASH_SMALL, mx, my - 1, FLASH_COL)
        blob(px, mx + 3, my - 3, 2.4, SMOKE_L, 40)
        blob(px, mx + 1, my - 5, 1.6, SMOKE_L, 41)
        blob(px, x0 + 38, 58.5, 2.2, DUST, 42, over=False)
    out.append(frame(2, bob=1, ant=1, turret_dx=-1, gun_dx=-2, extra=ring))

    def drift(px, x0, hull_y, turret_y, gx):
        mx, my = muzzle_exit(gx, turret_y)
        blob(px, mx + 3, my - 5, 2.8, SMOKE_L, 50)
        blob(px, mx, my - 8, 1.8, SMOKE_L[1:], 51)
    out.append(frame(3, bob=1, ant=0, gun_dx=-1, extra=drift))

    def wisp(px, x0, hull_y, turret_y, gx):
        mx, my = muzzle_exit(gx, turret_y)
        blob(px, mx + 1, my - 9, 1.8, SMOKE_L[1:], 60)
        px[(mx, my - 2)] = SMOKE_L[1]
    out.append(frame(0, bob=0, ant=0, extra=wisp))                                    # recover
    return out


# --------------------------------------------------------------------------- Death
def death_frames():
    drooped = droop(gun_grid(), DROOP)
    out = []

    def hit(px, x0, hull_y, turret_y, gx):
        sparks(px, x0 + 22, hull_y + 1, 10, 7, 1)
        fireball(px, x0 + 16, hull_y - 1, 1.8, 2, hot=1)
    out.append(frame(0, bob=0, ant=0, puffs=[], extra=hit))

    def ring_blast(px, x0, hull_y, turret_y, gx):
        fireball(px, x0 + 20, hull_y - 1, 4.5, 3)
        sparks(px, x0 + 20, hull_y - 3, 12, 11, 4)
    out.append(frame(1, bob=1, puffs=[], antenna=False, turret_dy=-3, extra=ring_blast))

    def thrown(px, x0, hull_y, turret_y, gx):
        fireball(px, x0 + 20, hull_y - 2, 6.5, 5, hot=1)
        blob(px, x0 + 14, hull_y - 9, 3.0, SMOKE_D, 6, over=False)
        sparks(px, x0 + 22, hull_y - 6, 10, 13, 7)
    out.append(frame(2, bob=1, puffs=[], antenna=False, cupola=False, turret_dy=-6, turret_dx=1,
                     recolor={"h": "G"}, extra=thrown))

    def crashed(px, x0, hull_y, turret_y, gx):
        fireball(px, x0 + 13, hull_y - 1, 3.0, 8, hot=2)
        fireball(px, x0 + 30, hull_y, 2.2, 9, hot=2)
        blob(px, x0 + 15, hull_y - 9, 3.6, SMOKE_D, 10)
    out.append(frame(3, bob=1, puffs=[], antenna=False, cupola=False, stowage=False, turret_dy=1, turret_dx=2,
                     gun_grid=drooped, recolor=BURNT, extra=crashed))

    def burning(px, x0, hull_y, turret_y, gx):
        fireball(px, x0 + 14, hull_y - 1, 2.2, 11, hot=3)
        blob(px, x0 + 14, hull_y - 8, 3.0, SMOKE_D, 12)
        blob(px, x0 + 12, hull_y - 14, 2.4, SMOKE_D[:2], 13)
    out.append(frame(3, bob=1, puffs=[], antenna=False, cupola=False, stowage=False, turret_dy=1, turret_dx=2,
                     gun_grid=drooped, recolor=BURNT, extra=burning))

    def smoulder(px, x0, hull_y, turret_y, gx):
        px[(x0 + 14, hull_y - 1)] = RED_O
        px[(x0 + 15, hull_y - 1)] = RED
        blob(px, x0 + 13, hull_y - 6, 1.8, SMOKE_D[:2], 14)
        px[(x0 + 12, hull_y - 10)] = SMOKE_D[0]
        px[(x0 + 13, hull_y - 12)] = SMOKE_D[0]
    out.append(frame(3, bob=1, puffs=[], antenna=False, cupola=False, stowage=False, turret_dy=1, turret_dx=2,
                     gun_grid=drooped, recolor=BURNT, extra=smoulder))
    return out


# --------------------------------------------------------------------------- VFX
def cell_image(px, S):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < S and 0 <= y < S:
            img.putpixel((x, y), c + (255,))
    return img


def shell_cells():
    S = 16
    a, b = {}, {}
    for i, c in enumerate([RED, RED_O, ORA, ORA, YEL, YEL, WHITE, WHITE, WHITE]):
        a[(3 + i, 8)] = c
    for i, c in enumerate([RED_O, ORA, YEL, YEL, WHITE, WHITE]):
        a[(6 + i, 7)] = c
    a[(12, 8)] = WHITE
    for i, c in enumerate([RED_O, ORA, ORA, YEL, YEL, WHITE, WHITE, WHITE]):
        b[(4 + i, 8)] = c
    for i, c in enumerate([ORA, YEL, YEL, WHITE, WHITE]):
        b[(7 + i, 7)] = c
    for i, c in enumerate([ORA, YEL, YEL]):
        b[(7 + i, 9)] = c
    b[(12, 8)] = WHITE
    return [cell_image(a, S), cell_image(b, S)]


def explosion_cells():
    S = 32
    c = S / 2 - .5
    cells = []
    for f in range(7):
        px = {}
        if f == 0:
            blob(px, c, c, 3.2, [WHITE, YEL, YEL])
            for k in range(8):
                ang = k * math.pi / 4
                for i in range(4, 7 if k % 2 == 0 else 5):
                    px[(int(round(c + i * math.cos(ang))), int(round(c + i * math.sin(ang))))] = YEL if i < 5 else ORA
        elif f <= 2:
            fireball(px, c, c, [0, 6.5, 9.0][f], f, hot=f - 1)
            sparks(px, c, c, 8, 13, 10 + f)
        elif f == 3:
            fireball(px, c, c + 1, 9.5, 3, hot=3)
            for k, (dx, dy) in enumerate(((-6, -7), (5, -8), (0, -10))):
                blob(px, c + dx, c + dy, 3.0, SMOKE_D, 20 + k, over=False)
        else:
            age = f - 4
            for k in range(6):
                ang = k * math.tau / 6 + age * .4
                d = 4 + age * 3
                blob(px, c + d * math.cos(ang), c + d * math.sin(ang) * .8 - age * 2, 4.2 - age * 1.1,
                     SMOKE_D if age == 0 else SMOKE_L[1:], 30 + k + f)
            if age == 0:
                fireball(px, c, c + 1, 4.0, 40, hot=3)
            for k in range(5 - age):
                ang = k * 1.3 + age
                px[(int(c + (10 + age * 3) * math.cos(ang)), int(c + (10 + age * 3) * math.sin(ang)))] = ORA if age < 2 else RED
        cells.append(cell_image(px, S))
    return cells


def sheet(frames, cell):
    out = Image.new("RGBA", (cell * len(frames), cell), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        out.alpha_composite(im, (cell * i, 0))
    return out


def shell_preview(attack, idle, shells, explosion, path):
    W, H = 64 * 3, 64
    target = Canvas()
    target.part(["bbbbbb", "bcccca", "bcccca", "bcccca", "bcccca", "baaaaa"] + ["..ba.."] * 4, 29, 50)
    timg = target.image()
    muzzle, hit = (55, 45.5), (64 * 2 + 31, 53)
    fps, frames = 30, []
    launch, flight = 1 / 12, .16
    total = 5 / 12 + flight + 7 / 16 + .3
    ang = -math.degrees(math.atan2(hit[1] - muzzle[1], hit[0] - muzzle[0]))
    for k in range(int(total * fps)):
        t = k / fps
        canvas = Image.new("RGBA", (W, H), (58, 66, 78, 255))
        af = int(t * 12)
        canvas.alpha_composite(attack[af] if af < 5 else idle[(af - 5) % 4], (0, 0))
        canvas.alpha_composite(timg, (128, 0))
        u = (t - launch) / flight
        if 0 <= u < 1:
            x = muzzle[0] + (hit[0] - muzzle[0]) * u - 8
            y = muzzle[1] + (hit[1] - muzzle[1]) * u - 8
            canvas.alpha_composite(shells[int(t * 30) % 2].rotate(ang, resample=Image.NEAREST), (int(x), int(y)))
        v = int((t - launch - flight) * 16)
        if 0 <= v < 7:
            canvas.alpha_composite(explosion[v], (hit[0] - 16, hit[1] - 18))
        frames.append(canvas.resize((W * 4, H * 4), Image.NEAREST).convert("P", palette=Image.ADAPTIVE))
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=int(1000 / fps), loop=0)


def beattacked_frames():
    """2 frames @12 fps (loop): armour sparks and the tank rocks back (turret 1 px back, hull dips 1 px)"""
    def sparks_front(px, x0, hull_y, turret_y, gx):
        sparks(px, x0 + 33, hull_y + 1, 7, 4, 71)
        sparks(px, x0 + 26, turret_y + 2, 4, 3, 72)
    return [frame(0, bob=0, ant=1, turret_dx=-1, gun_dx=-1, puffs=[], extra=sparks_front),
            frame(2, bob=1, ant=0, puffs=[(1, -4, 2)])]


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dst = args[0] if args else os.path.join("TempBuild", "TankPixel")
    os.makedirs(dst, exist_ok=True)
    attack, death = attack_frames(), death_frames()
    sheets = [("Attack", attack), ("BeAttacked", beattacked_frames())]
    # Death.png was hand-edited by the user (2026-11-24, 8 frames); only regenerate it on request.
    if "--overwrite-death" in sys.argv or not os.path.exists(os.path.join(dst, "Death.png")):
        sheets.append(("Death", death))
    for name, frames in sheets:
        native = sheet(frames, N)
        native.save(os.path.join(dst, name + "_64.png"))
        native.resize((native.width * G, N * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
    shells, explosion = shell_cells(), explosion_cells()
    for name, cells, size in (("Shell", shells, 16), ("Explosion", explosion, 32)):
        s = sheet(cells, size)
        s.resize((s.width * G, size * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
    shell_preview(attack, [frame(f) for f in range(4)], shells, explosion, os.path.join(dst, "shell_preview.gif"))
    print("wrote", dst, "attack", [f.getbbox() for f in attack], "death", [f.getbbox() for f in death])


if __name__ == "__main__":
    main()
