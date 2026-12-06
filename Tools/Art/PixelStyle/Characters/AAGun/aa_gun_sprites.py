#!/usr/bin/env python3
"""Large-calibre AA gun Attack sheet and the flak-shell VFX (After333 pixel style).

Reuses aa_gun_idle.py (same origin, parts and composer) and the tank's fire/smoke helpers so effects match.
Native 64px cells, 8x -> 512px, ENDESGA 64 + #000000 outline, alpha 0/255.

  Attack.png     5 frames @12 fps: brace (barrel lifts to 43 deg, lamp on) -> FIRE (barrel recoils 3 px along its
                 axis, muzzle blast cone, brake side-jets, platform dust) -> recoil held (smoke ring, brass case
                 ejected from the breech) -> run-out (barrel slides forward, smoke drifts up) -> recover.
                 The shell is VFX: it leaves the muzzle on frame 1.
  Shell.png      2 cells of 16 native px (128 px): glowing shell pointing right (flicker pair).
  FlakBurst.png  7 cells of 32 native px (256 px): an airburst above the target — white flash -> fiery core
                 inside black flak smoke with shrapnel streaks -> black smoke ball -> drifting puffs.
  flak_preview.gif  attacker + dummy target two cells right: the shell lobs up and bursts over the target.
  Death.png      6 frames @12 fps, no loop: hit sparks + fire at the ready rack -> rack cooks off -> fire spreads,
                 barrel sags -> barrel blown off, the stub slumps, gun charred -> burning wreck -> smouldering wreck.
                 (Attack/Shell/FlakBurst are kept once they exist; pass --overwrite-attack to rebuild them.)

Muzzle exit on Attack frame 1 (recoiled): see MUZZLE printed by main(); suggested timing: launch at 1/12 s,
lobbed flight ~0.38 s (quadratic arc peaking above both cells), burst 7 frames at 16 fps centred ~0.2 cell
above the target's impact point.

  py Tools/Art/PixelStyle/Characters/AAGun/aa_gun_sprites.py [out_dir]

Default out_dir: TempBuild/AAGunPixel. Never writes into Assets/.
"""
import math
import os
import random
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "Tank"))
from aa_gun_idle import N, G, GROUND, COL, Canvas, frame  # noqa: E402
from tank_sprites import SMOKE_D, SMOKE_L, DUST, blob, fireball, sparks  # noqa: E402


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


WHITE, YEL, ORA, RED_O, RED = hx("ffffff"), hx("ffeb57"), hx("ffa214"), hx("ed7614"), hx("c64524")
BRASS = hx("edab50")
X0 = 10                                   # aa_gun_idle frame() constants
PLAT_Y = GROUND - 3


def axis(angle):
    a = math.radians(angle)
    return math.cos(a), -math.sin(a)


def muzzle_exit(pivot, angle, recoil):
    ux, uy = axis(angle)
    t = 39.0 - recoil
    return pivot[0] + ux * t, pivot[1] + uy * t


def cone(px, origin, angle, length, width):
    """muzzle blast along the barrel axis: white core, yellow, orange rim (no outline)"""
    ux, uy = axis(angle)
    nx, ny = -uy, ux
    for i in range(int(length * 3)):
        t = i / 3
        half = width * (1 - (t / length) ** 1.4) + .4
        for k in range(-8, 9):
            o = k * .5
            if abs(o) > half:
                continue
            x = int(round(origin[0] + ux * t + nx * o))
            y = int(round(origin[1] + uy * t + ny * o))
            rel = abs(o) / max(half, .01)
            c = WHITE if (rel < .35 and t < length * .6) else YEL if rel < .7 else ORA
            if px.get((x, y)) == WHITE and c != WHITE:
                continue
            px[(x, y)] = c


def side_jets(px, origin, angle, back):
    ux, uy = axis(angle)
    nx, ny = -uy, ux
    bx, by = origin[0] - ux * back, origin[1] - uy * back
    for s in (1, -1):
        for i in range(2, 5):
            px[(int(round(bx + nx * i * s)), int(round(by + ny * i * s)))] = YEL if i < 4 else ORA


def attack_frames():
    out = []
    out.append(frame(0, angle=43, wheel=1, lamp=True))                              # brace: barrel lifts

    def fire(px, x0, plat_y, pivot, angle):
        m = muzzle_exit(pivot, angle, 3)
        cone(px, m, angle, 8, 2.6)
        side_jets(px, m, angle, 2)
        for k, dx in enumerate((4, 30)):                                             # dust kicked off the deck
            blob(px, x0 + dx, GROUND - 1, 1.6, DUST, 40 + k, over=False)
    out.append(frame(1, angle=43, recoil=3, lamp=True, extra=fire))                 # FIRE

    def ring(px, x0, plat_y, pivot, angle):
        m = muzzle_exit(pivot, angle, 3)
        ux, uy = axis(angle)
        cone(px, m, angle, 3, 1.4)
        blob(px, m[0] + ux * 3 - 1, m[1] + uy * 3, 2.6, SMOKE_L, 50)
        blob(px, m[0] - 2, m[1] - 2, 1.6, SMOKE_L, 51)
        bx, by = pivot[0] - ux * 11, pivot[1] - uy * 11                              # brass case out of the breech
        px[(int(bx) - 2, int(by) + 1)] = BRASS
        px[(int(bx) - 3, int(by) + 1)] = BRASS
    out.append(frame(2, angle=43, recoil=3, wheel=1, lamp=True, extra=ring))

    def drift(px, x0, plat_y, pivot, angle):
        m = muzzle_exit(pivot, angle, 1)
        blob(px, m[0] + 1, m[1] - 4, 3.0, SMOKE_L, 60)
        blob(px, m[0] - 3, m[1] - 1, 1.8, SMOKE_L[1:], 61)
        ux, uy = axis(angle)
        bx, by = pivot[0] - ux * 11, pivot[1] - uy * 11
        px[(int(bx) - 4, int(by) + 4)] = BRASS                                         # case falling
    out.append(frame(3, angle=42, recoil=1, lamp=False, extra=drift))               # run-out

    def wisp(px, x0, plat_y, pivot, angle):
        m = muzzle_exit(pivot, angle, 0)
        blob(px, m[0] - 1, m[1] - 7, 1.8, SMOKE_L[1:], 70)
        px[(int(m[0]), int(m[1]) - 2)] = SMOKE_L[1]
    out.append(frame(0, angle=40, lamp=False, extra=wisp))                           # recover
    return out


def cell_image(px, S):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < S and 0 <= y < S:
            img.putpixel((x, y), c + (255,))
    return img


def shell_cells():
    S = 16
    cells = []
    for v in range(2):
        px = {}
        for i, c in enumerate([RED, RED_O, ORA, ORA, YEL, YEL, WHITE, WHITE][v:]):
            px[(4 + i + v, 8)] = c
        for i, c in enumerate([ORA, YEL, YEL, WHITE, WHITE]):
            px[(7 + i, 7)] = c
            px[(7 + i, 9)] = c if v == 0 else YEL
        px[(12, 8)] = WHITE
        px[(12, 7)] = YEL
        px[(12, 9)] = YEL
        cells.append(cell_image(px, S))
    return cells


def flak_cells():
    S = 32
    c = S / 2 - .5
    cells = []
    rnd = random.Random(88)
    streaks = [(rnd.random() * math.tau, rnd.uniform(.8, 1.2)) for _ in range(9)]
    for f in range(7):
        px = {}
        if f == 0:
            blob(px, c, c, 2.6, [WHITE, YEL, YEL])
            for k in range(8):
                a = k * math.pi / 4
                for i in range(3, 6 if k % 2 == 0 else 4):
                    px[(int(round(c + i * math.cos(a))), int(round(c + i * math.sin(a))))] = YEL if i < 4 else ORA
        elif f <= 3:
            r_smoke = [0, 6.0, 8.5, 9.8][f]
            blob(px, c, c, r_smoke, SMOKE_D, 10 + f)                               # black flak smoke
            if f < 3:
                fireball(px, c, c, [0, 4.2, 4.0][f], 20 + f, hot=f - 1)
            else:
                fireball(px, c, c + 1, 1.8, 23, hot=3)
            for a, sp in streaks:                                                   # shrapnel streaks
                d0 = (r_smoke + 1) * sp + (f - 1) * 1.5
                for i in range(2 if f < 3 else 1):
                    x, y = int(round(c + (d0 + i) * math.cos(a))), int(round(c + (d0 + i) * math.sin(a)))
                    px[(x, y)] = SMOKE_D[2] if f > 1 else ORA
        else:
            age = f - 4
            for k in range(6):
                a = k * math.tau / 6 + age * .5
                d = 4 + age * 3
                blob(px, c + d * math.cos(a), c + d * math.sin(a) * .8 - age * 1.5, 4.4 - age * 1.2,
                     SMOKE_D if age == 0 else SMOKE_L[1:], 30 + k + f)
        cells.append(cell_image(px, S))
    return cells


def sheet(frames, cell):
    out = Image.new("RGBA", (cell * len(frames), cell), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        out.alpha_composite(im, (cell * i, 0))
    return out


def flak_preview(attack, idle, shells, burst, muzzle, path):
    W, H = 64 * 3, 64
    target = Canvas()
    target.part(["bbbbbb", "bcccca", "bcccca", "bcccca", "bcccca", "baaaaa"] + ["..ba.."] * 4, 29, 50)
    timg = target.image()
    hit = (64 * 2 + 31, 46)
    ctrl = ((muzzle[0] + hit[0]) / 2, 2)
    fps, frames = 30, []
    launch, flight = 1 / 12, .38
    total = 5 / 12 + flight + 7 / 16 + .25
    for k in range(int(total * fps)):
        t = k / fps
        canvas = Image.new("RGBA", (W, H), (58, 66, 78, 255))
        af = int(t * 12)
        canvas.alpha_composite(attack[af] if af < 5 else idle[(af - 5) % 4], (0, 0))
        canvas.alpha_composite(timg, (128, 0))
        u = (t - launch) / flight
        if 0 <= u < 1:
            x = (1 - u) ** 2 * muzzle[0] + 2 * (1 - u) * u * ctrl[0] + u * u * hit[0]
            y = (1 - u) ** 2 * muzzle[1] + 2 * (1 - u) * u * ctrl[1] + u * u * hit[1]
            dx = 2 * (1 - u) * (ctrl[0] - muzzle[0]) + 2 * u * (hit[0] - ctrl[0])
            dy = 2 * (1 - u) * (ctrl[1] - muzzle[1]) + 2 * u * (hit[1] - ctrl[1])
            ang = -math.degrees(math.atan2(dy, dx))
            canvas.alpha_composite(shells[int(t * 30) % 2].rotate(ang, resample=Image.NEAREST), (int(x) - 8, int(y) - 8))
        v = int((t - launch - flight) * 16)
        if 0 <= v < 7:
            canvas.alpha_composite(burst[v], (hit[0] - 16, hit[1] - 16))
        frames.append(canvas.resize((W * 4, H * 4), Image.NEAREST).convert("P", palette=Image.ADAPTIVE))
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=int(1000 / fps), loop=0)


def death_frames():
    """6 frames @12 fps, no loop: hit sparks + fire at the ready rack -> the rack cooks off in a fireball, brass
    flying -> fire spreads, barrel sags -> barrel slumps onto the platform, gun charred -> burning wreck under
    black smoke -> smouldering wreck"""
    rack = (X0 + 5, PLAT_Y - 3)
    out = []

    def hit(px, x0, plat_y, pivot, angle):
        sparks(px, x0 + 22, plat_y - 9, 10, 7, 401)
        fireball(px, rack[0], rack[1] - 2, 1.8, 402, hot=1)
    out.append(frame(0, angle=40, wheel=0, lamp=False, extra=hit))

    def cook_off(px, x0, plat_y, pivot, angle):
        fireball(px, rack[0] + 1, rack[1] - 3, 5.2, 403)
        sparks(px, rack[0] + 2, rack[1] - 6, 12, 11, 404)
        for (dx, dy) in ((-4, -9), (6, -11), (9, -6)):                              # brass cases thrown out
            px[(rack[0] + dx, rack[1] + dy)] = BRASS
    out.append(frame(1, angle=36, wheel=1, lamp=False, ammo=False, extra=cook_off))

    def spread(px, x0, plat_y, pivot, angle):
        fireball(px, rack[0] + 3, rack[1] - 5, 6.4, 405, hot=1)
        fireball(px, pivot[0] + 3, pivot[1] + 2, 3.0, 406, hot=1)
        blob(px, rack[0] - 1, rack[1] - 13, 2.6, SMOKE_D, 407, over=False)
        sparks(px, pivot[0], pivot[1] - 3, 8, 10, 408)
    out.append(frame(2, angle=33, wheel=0, lamp=False, ammo=False, extra=spread))

    def wreck(stage):
        def ov(px, x0, plat_y, pivot, angle):
            if stage == 0:
                fireball(px, rack[0] + 2, rack[1] - 2, 2.8, 409, hot=2)
                fireball(px, pivot[0] + 2, pivot[1] + 1, 2.2, 410, hot=2)
                blob(px, rack[0] + 1, rack[1] - 10, 3.4, SMOKE_D, 411)
            elif stage == 1:
                fireball(px, rack[0] + 2, rack[1] - 2, 1.8, 412, hot=3)
                blob(px, rack[0] + 1, rack[1] - 9, 2.8, SMOKE_D, 413)
                blob(px, rack[0] - 1, rack[1] - 15, 2.2, SMOKE_D[:2], 414)
            else:
                px[(rack[0] + 2, rack[1] - 1)] = RED_O
                px[(rack[0] + 3, rack[1] - 1)] = RED
                blob(px, rack[0] + 1, rack[1] - 7, 1.7, SMOKE_D[:2], 415)
                px[(rack[0], rack[1] - 11)] = SMOKE_D[0]
        return ov
    out.append(frame(3, angle=-4, wheel=1, lamp=False, ammo=False, burnt=True, snapped=21, extra=wreck(0)))   # barrel snapped, slumps
    out.append(frame(3, angle=-9, wheel=1, lamp=False, ammo=False, burnt=True, snapped=21, extra=wreck(1)))
    out.append(frame(3, angle=-9, wheel=1, lamp=False, ammo=False, burnt=True, snapped=21, extra=wreck(2)))
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dst = args[0] if args else os.path.join("TempBuild", "AAGunPixel")
    os.makedirs(dst, exist_ok=True)
    death = death_frames()
    dn = sheet(death, N)
    dn.save(os.path.join(dst, "Death_64.png"))
    dn.resize((dn.width * G, N * G), Image.NEAREST).save(os.path.join(dst, "Death.png"))
    print("death", [f.getbbox() for f in death])
    # Attack / VFX sheets already reviewed (2026-11-24): keep them (they may be hand-edited) unless asked.
    if "--overwrite-attack" not in sys.argv and os.path.exists(os.path.join(dst, "Attack.png")):
        return
    attack = attack_frames()
    native = sheet(attack, N)
    native.save(os.path.join(dst, "Attack_64.png"))
    native.resize((native.width * G, N * G), Image.NEAREST).save(os.path.join(dst, "Attack.png"))
    shells, burst = shell_cells(), flak_cells()
    for name, cells, size in (("Shell", shells, 16), ("FlakBurst", burst, 32)):
        s = sheet(cells, size)
        s.resize((s.width * G, size * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
    pivot = (X0 + 10 + 8.0, PLAT_Y - 15 + 4.0)
    muzzle = muzzle_exit(pivot, 43, 3)
    flak_preview(attack, [frame(f) for f in range(4)], shells, burst, muzzle, os.path.join(dst, "flak_preview.gif"))
    print("wrote", dst, "attack", [f.getbbox() for f in attack])
    print("MUZZLE native (%.1f, %.1f) normalized (%.3f, %.3f)" % (muzzle[0], muzzle[1], muzzle[0] / N, (N - muzzle[1]) / N))


if __name__ == "__main__":
    main()
