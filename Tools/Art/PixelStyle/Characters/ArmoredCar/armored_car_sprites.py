#!/usr/bin/env python3
"""Armoured personnel carrier (장갑차) sheets in the After333 paid-pack pixel style.

A wheeled APC seen from the side, facing right (battle flipping is done in code): boxy green hull with a sloped
glacis, driver's vision block, side hatch and rivets, a heavy steel ram plate on the nose, a small remote gun
turret on the roof, whip antenna and four big wheels. Same palette family as the tank. Native 64px canvas,
8x -> 512px cells, ENDESGA 64 + #000000 outline, alpha 0/255, 2 art px bottom margin.

  Attack.png  5 frames @12 fps (melee: the battle code moves the unit up to its target first):
              brace (squats back, exhaust revs) -> charge (lunges forward, wheels spin, dust and speed lines) ->
              IMPACT (ram plate slams the target: burst, flying debris, hull compresses) -> rebound (rolls back,
              debris falls, dust cloud) -> settle.

  Idle.png    4 frames @12 fps: idling engine — hull shudders 1 px, exhaust puffs, antenna sways.
  Run.png     4 frames @12 fps (loop): wheels spin, hull bounces, dust behind the wheels, speed lines.
  Death.png   6 frames @12 fps, no loop: hit sparks -> internal blast pops the turret -> fireball, turret
              flying -> charred hull on flat tyres (turret gone) -> burning wreck -> smouldering wreck.
  (Attack.png: user hand-edited to 6 frames on 2026-11-24; kept unless --overwrite-attack.)

  py Tools/Art/PixelStyle/Characters/ArmoredCar/armored_car_sprites.py [out_dir] [--overwrite-attack]

Default out_dir: TempBuild/ArmoredCarPixel. Never writes into Assets/.
"""
import math
import os
import random
import sys

from PIL import Image

N, G = 64, 8
GROUND = 60                     # wheel bottom row; its outline is row 61, rows 62-63 = 2 px bottom margin


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


COL = {
    "K": (0, 0, 0),
    "k": hx("1b1b1b"),          # tyre
    "j": hx("272727"),          # tyre side
    "a": hx("3d3d3d"),          # dark metal
    "b": hx("5d5d5d"),          # metal
    "c": hx("858585"),          # metal light / rivets
    "d": hx("b4b4b4"),          # shine / headlight
    "g": hx("134c4c"),          # armour shadow
    "G": hx("1e6f50"),          # armour
    "h": hx("33984b"),          # armour lit edge
    "L": hx("0c2e44"),          # vision glass
    "I": hx("0098dc"),          # glass glint
    "y": hx("ffc825"),          # marking
}
WHITE, YEL, ORA, RED_O = hx("ffffff"), hx("ffeb57"), hx("ffa214"), hx("ed7614")
DUST = [hx("e69c69"), hx("bf6f4a"), hx("8a4836")]
SMOKE = [hx("5d5d5d"), hx("3d3d3d")]
SPEED = hx("c7cfdd")

W_HULL, H_HULL = 40, 12


def hull_grid():
    """40x12 boxy hull: flat roof, sloped upper glacis, vertical nose, chamfered belly"""
    rows = []
    for y in range(H_HULL):
        front = W_HULL - 1 - (max(0, 5 - y) * 2 if y < 6 else max(0, y - 9))
        rear = 1 if y in (0, H_HULL - 1) else 0
        row = []
        for x in range(W_HULL):
            if x < rear or x > front:
                row.append(".")
                continue
            if y == 0 or (y < 6 and x >= front - 1):
                ch = "h"                                    # roof edge and glacis catch the light
            elif y == 6:
                ch = "g"                                    # fender belt line
            elif y == H_HULL - 1:
                ch = "g"
            else:
                ch = "G"
            # side hatch outline and rivets
            if 7 <= x <= 13 and 2 <= y <= 9 and (x in (7, 13) or y in (2, 9)) and y != 6:
                ch = "g"
            if y == 8 and x % 5 == 2 and not 7 <= x <= 13:
                ch = "c"
            if y == 3 and x in (3, 4):
                ch = "y"                                    # unit marking
            row.append(ch)
        rows.append("".join(row))
    # driver's vision block on the glacis
    r3 = list(rows[3])
    r4 = list(rows[4])
    for x in range(W_HULL - 9, W_HULL - 5):
        r3[x] = "L"
        r4[x] = "L"
    r3[W_HULL - 6] = "I"
    rows[3], rows[4] = "".join(r3), "".join(r4)
    return rows


RAM = [  # 4x9 steel ram plate bolted to the nose
    "cb..",
    "cbb.",
    "dcbb",
    "cbba",
    "cbba",
    "cbba",
    "dcba",
    "cbb.",
    "cb..",
]
TURRET = [  # 8x4 remote weapon station
    ".hhhh...",
    "hGGGGh..",
    "GGLIGG..",
    "gggggg..",
]
MG = ["bbbbbbk"]                # 7x1 machine-gun barrel
HEADLIGHT = ["d"]
EXHAUST = ["ab", "aa"]
ANTENNA = ["c", "c", "c", "c", "c", "b"]
WHEELS = [  # 7x7 tyre with hub, two spin phases
    [".kjjjk.", "kjjbjjk", "jjbcbjj", "jbcacbj", "jjbcbjj", "kjjbjjk", ".kjjjk."],
    [".kjjjk.", "kjbjbjk", "jjjcjjj", "jbcacbj", "jjjcjjj", "kjbjbjk", ".kjjjk."],
]


class Canvas:
    def __init__(self):
        self.px = {}

    def part(self, grid, x0, y0, outline=True):
        pts = {}
        for j, row in enumerate(grid):
            for i, ch in enumerate(row):
                if ch != ".":
                    pts[(x0 + i, y0 + j)] = COL[ch]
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


def blob(px, cx, cy, r, colours, seed=0, over=False):
    rnd = random.Random(seed)
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            d = math.hypot(x + .5 - cx, (y + .5 - cy) * 1.15)
            if d <= r - rnd.random() * .7 and (over or (x, y) not in px):
                lit = ((x + .5 - cx) + (y + .5 - cy)) / max(r, 1)
                px[(x, y)] = colours[0 if lit < -.4 else 1 if lit < .5 else min(2, len(colours) - 1)]


def burst(px, cx, cy, size, seed):
    """impact star at the ram plate (no outline)"""
    rnd = random.Random(seed)
    for (dx, dy) in ((0, 0), (1, 0), (0, 1), (0, -1), (-1, 0)):
        px[(cx + dx, cy + dy)] = WHITE
    for k in range(10):
        a = k * math.tau / 10 + rnd.uniform(-.15, .15)
        ln = size * (1.0 if k % 2 == 0 else .55)
        for i in range(2, int(ln) + 1):
            x, y = int(round(cx + i * math.cos(a))), int(round(cy + i * math.sin(a) * .85))
            px[(x, y)] = YEL if i < ln * .5 else (ORA if i < ln * .8 else RED_O)


def debris(px, pieces):
    """small outlined metal chunks"""
    for (x, y, big) in pieces:
        shape = [(0, 0), (1, 0), (0, 1)] if big else [(0, 0)]
        for dx, dy in shape:
            for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + dx + ox, y + dy + oy)
                if q not in [(x + sx, y + sy) for sx, sy in shape]:
                    px.setdefault(q, COL["K"])
        for dx, dy in shape:
            px[(x + dx, y + dy)] = COL["c"] if (dx, dy) == (0, 0) else COL["b"]


def recolor(grid, mapping):
    return ["".join(mapping.get(ch, ch) for ch in row) for row in grid]


BURNT = {"h": "g", "G": "a", "g": "j", "c": "b", "d": "c", "y": "a", "L": "k", "I": "a"}


def frame(dx=0, bob=0, spin=0, nose=0, extra=None, ant=0, turret=(0, 0), antenna=True, burnt=False,
          wheels=True, tyre_sag=0):
    """dx: forward shift; bob: hull drop (px); nose: extra drop of the front half (lean); spin: wheel phase;
    ant: antenna tip sway (px, + = back); turret: (dx, dy) offset of the roof turret, None = gone;
    burnt: charred palette; tyre_sag: flattened tyres (rows cut off the wheel tops, hull sits lower)"""
    rc = (lambda g: recolor(g, BURNT)) if burnt else (lambda g: g)
    cv = Canvas()
    x0 = 6 + dx
    hull_y = GROUND - 3 - H_HULL + 1 + bob + tyre_sag   # wheel centres sit on the hull's bottom rows
    cv.part(rc(EXHAUST), x0 + 1, hull_y - 2)
    if antenna:
        cv.part(rc(ANTENNA), x0 + 4, hull_y - 6)
        if ant:
            cv.px.pop((x0 + 4, hull_y - 6), None)
            cv.px[(x0 + 4 - ant, hull_y - 6)] = COL["c"]
    if turret is not None:
        tdx, tdy = turret
        cv.part(rc(TURRET), x0 + 18 + tdx, hull_y - 4 + tdy)
        cv.part(rc(MG), x0 + 24 + tdx, hull_y - 2 + tdy)
    hull = rc(hull_grid())
    if nose:
        # lean forward: the front 16 columns drop `nose` px
        rows = [["."] * W_HULL for _ in range(H_HULL + nose)]
        for j, row in enumerate(hull):
            for i, ch in enumerate(row):
                rows[j + (nose if i >= W_HULL - 16 else 0)][i] = ch
        hull = ["".join(r) for r in rows]
    cv.part(hull, x0, hull_y)
    cv.part(rc(RAM), x0 + W_HULL - 1, hull_y + 3 + nose)
    if not burnt:
        cv.px[(x0 + W_HULL - 2, hull_y + 7 + nose)] = COL["d"]      # headlight
    if wheels:
        for i, wx in enumerate((3, 12, 24, 33)):
            grid = rc(WHEELS[(spin + i) % 2])[tyre_sag:]
            cv.part(grid, x0 + wx, GROUND - 6 + tyre_sag)
    if extra:
        extra(cv.px, x0, hull_y)
    return cv.image()


def attack_frames():
    out = []

    def rev(px, x0, hull_y):
        blob(px, x0 + 1, hull_y - 4, 1.5, SMOKE, 1)
        blob(px, x0 - 1, hull_y - 6, 1.2, SMOKE, 2)
    out.append(frame(dx=-1, bob=1, extra=rev))                                   # brace: squat back, rev

    def charge(px, x0, hull_y):
        for k, (y, ln) in enumerate(((hull_y + 1, 4), (hull_y + 5, 6), (hull_y + 9, 3))):    # speed lines
            for i in range(ln):
                px.setdefault((x0 - 2 - i - k % 2, y), SPEED)
        for k, wx in enumerate((3, 24)):                                           # dust kicked by the wheels
            blob(px, x0 + wx - 2, GROUND - 1, 2.0, DUST, 10 + k)
    out.append(frame(dx=3, spin=1, nose=1, extra=charge))                        # charge

    def impact(px, x0, hull_y):
        fx = x0 + W_HULL + 3
        burst(px, fx, hull_y + 7, 7, 20)
        debris(px, [(fx + 3, hull_y - 1, True), (fx + 6, hull_y + 3, False), (fx, hull_y - 3, False),
                    (fx + 5, hull_y + 11, True)])
        blob(px, x0 + 1, GROUND - 1, 1.6, DUST, 21)
    out.append(frame(dx=5, bob=1, spin=0, extra=impact))                         # IMPACT

    def rebound(px, x0, hull_y):
        fx = x0 + W_HULL + 3
        blob(px, fx + 1, GROUND - 2, 2.6, DUST, 30)
        blob(px, fx + 4, GROUND - 4, 1.8, DUST, 31)
        debris(px, [(fx + 4, hull_y + 6, True), (fx + 7, hull_y + 9, False), (fx + 2, hull_y + 2, False)])
    out.append(frame(dx=2, spin=1, extra=rebound))                               # rebound

    def settle(px, x0, hull_y):
        blob(px, x0 + W_HULL + 6, GROUND - 2, 2.0, DUST[1:], 40)
        px[(x0 + W_HULL + 8, GROUND)] = COL["b"]                                  # debris on the ground
    out.append(frame(dx=0, extra=settle))                                        # settle
    return out


def idle_frames():
    """4 frames @12 fps: engine idling — hull shudders 1 px on its suspension, exhaust puffs, antenna sways"""
    puffs = [[(1, -4, 1.3)], [(0, -6, 1.6), (2, -3, .9)], [(0, -8, 1.3), (1, -4, 1.3)], [(-1, -10, .9), (0, -6, 1.6)]]
    out = []
    for f in range(4):
        def smoke(px, x0, hull_y, f=f):
            for k, (dx, dy, r) in enumerate(puffs[f]):
                blob(px, x0 + 1 + dx, hull_y + dy, r, SMOKE, 100 + f * 3 + k)
        out.append(frame(bob=[0, 0, 1, 1][f], ant=[0, 1, 0, -1][f], extra=smoke))
    return out


def run_frames():
    """4 frames @12 fps (loop) while the battle code drives it to the target: wheels spin, the hull bounces,
    dust is kicked up behind the wheels, short speed lines, antenna swept back"""
    out = []
    for f in range(4):
        def dust(px, x0, hull_y, f=f):
            for k, wx in enumerate((4, 25)):
                blob(px, x0 + wx - 1 - (f % 2), GROUND - 1 - (f % 2), 1.5 + .4 * ((f + k) % 2), DUST, 200 + f * 2 + k)
            for k, (yo, ln) in enumerate(((1, 2), (5, 3))):
                for i in range(ln):
                    px.setdefault((x0 - 2 - i - (f + k) % 2, hull_y + yo), SPEED)
            blob(px, x0 + 1, hull_y - 4, 1.2, SMOKE, 220 + f)
        out.append(frame(bob=[0, 1, 0, 1][f], spin=f % 2, nose=[0, 0, 1, 0][f], ant=[1, 2, 1, 2][f], extra=dust))
    return out


def death_frames():
    """6 frames @12 fps, no loop: hit sparks -> internal blast blows the turret off -> fireball, turret flying ->
    hull drops on flat tyres, charred (turret gone) -> burning wreck, black smoke -> smouldering wreck"""
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Tank"))
    from tank_sprites import SMOKE_D, fireball, sparks          # same fire look as the tank
    out = []

    def hit(px, x0, hull_y):
        sparks(px, x0 + 26, hull_y + 3, 10, 7, 301)
        fireball(px, x0 + 12, hull_y - 1, 1.8, 302, hot=1)
    out.append(frame(extra=hit))

    def blast(px, x0, hull_y):
        fireball(px, x0 + 21, hull_y - 1, 4.8, 303)
        sparks(px, x0 + 20, hull_y - 4, 12, 12, 304)
    out.append(frame(bob=1, antenna=False, turret=(0, -4), extra=blast))

    def thrown(px, x0, hull_y):
        fireball(px, x0 + 20, hull_y - 2, 6.5, 305, hot=1)
        blob(px, x0 + 11, hull_y - 9, 2.8, SMOKE_D, 306)
        sparks(px, x0 + 22, hull_y - 6, 10, 13, 307)
    out.append(frame(bob=1, antenna=False, turret=(-6, -10), extra=thrown))

    def wreck_fire(big):
        def ov(px, x0, hull_y):
            fireball(px, x0 + 14, hull_y - 1, 3.0 if big else 2.2, 308, hot=2 if big else 3)
            fireball(px, x0 + 28, hull_y, 2.0 if big else 1.2, 309, hot=3)
            blob(px, x0 + 13, hull_y - 8, 3.4 if big else 2.8, SMOKE_D, 310, over=True)
            if not big:
                blob(px, x0 + 11, hull_y - 13, 2.2, SMOKE_D[:2], 311, over=True)
        return ov
    out.append(frame(antenna=False, turret=None, burnt=True, tyre_sag=2, extra=wreck_fire(True)))
    out.append(frame(antenna=False, turret=None, burnt=True, tyre_sag=2, extra=wreck_fire(False)))

    def smoulder(px, x0, hull_y):
        px[(x0 + 14, hull_y - 1)] = RED_O
        px[(x0 + 15, hull_y - 1)] = hx("c64524")
        blob(px, x0 + 13, hull_y - 6, 1.7, SMOKE_D[:2], 312, over=True)
        px[(x0 + 12, hull_y - 10)] = SMOKE_D[0]
    out.append(frame(antenna=False, turret=None, burnt=True, tyre_sag=2, extra=smoulder))
    return out                                                   # the turret is blown clear of the cell


def sheet(frames):
    out = Image.new("RGBA", (N * len(frames), N), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        out.alpha_composite(im, (N * i, 0))
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dst = args[0] if args else os.path.join("TempBuild", "ArmoredCarPixel")
    os.makedirs(dst, exist_ok=True)
    sheets = [("Idle", idle_frames()), ("Run", run_frames()), ("Death", death_frames())]
    # Attack.png was hand-edited by the user (2026-11-24, 6 frames); only regenerate it on request.
    if "--overwrite-attack" in sys.argv or not os.path.exists(os.path.join(dst, "Attack.png")):
        sheets.insert(0, ("Attack", attack_frames()))
    for name, frames in sheets:
        native = sheet(frames)
        native.save(os.path.join(dst, name + "_64.png"))
        native.resize((native.width * G, N * G), Image.NEAREST).save(os.path.join(dst, name + ".png"))
        print(name, [f.getbbox() for f in frames])


if __name__ == "__main__":
    main()
