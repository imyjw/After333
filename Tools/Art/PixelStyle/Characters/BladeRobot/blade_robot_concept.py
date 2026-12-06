#!/usr/bin/env python3
"""Energy-blade combat robot: still poses in the After333 paid-pack pixel style.

A humanoid combat robot (white/steel armour, dark joints, cyan visor and chest core) facing right, with a blade
emitter housed on its front forearm. Frame 0 = ready stance, blade retracted (emitter glowing). Frame 1 = attack:
lunging slash, the energy blade extended from the forearm with a motion arc. Native 64px canvas, 8x -> 512px
cells, ENDESGA 64 + #000000 outline, alpha 0/255, 2 art px bottom margin. The blade and arc are energy (no
outline). These poses are the base for the unit's Idle/Attack sheets.

  py Tools/Art/PixelStyle/Characters/BladeRobot/blade_robot_concept.py [out_dir]

Default out_dir: TempBuild/BladeRobotPixel. Never writes into Assets/.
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
    "W": hx("c7cfdd"),   # armour light
    "w": hx("92a1b9"),   # armour
    "m": hx("657392"),   # armour shadow
    "n": hx("424c6e"),   # armour deep shadow
    "N": hx("2a2f4e"),   # joints / under-suit
    "k": hx("1a1932"),   # deepest joint
    "v": hx("0098dc"),   # visor / core
    "V": hx("94fdff"),   # visor glint
    "c": hx("00cdf9"),   # emitter glow
}
BLADE_CORE, BLADE_IN, BLADE_OUT = hx("ffffff"), hx("94fdff"), hx("00cdf9")
ARC_A, ARC_B = hx("0cf1ff"), hx("0098dc")

HEAD = [  # 8x8 helmet with a rear crest fin, visor on the front (right)
    "WW......",
    ".WWWWw..",
    ".WWWWwm.",
    "WWWWWwmn",
    "WWWvvVVn",
    "wWWvvvvn",
    ".mwwwwn.",
    "..mnnm..",
]
NECK = ["NN", "NN"]
TORSO = [  # 10x9 chest plate with core light, waist, hip plate
    "..wWWWWw..",
    ".wWWWWWWw.",
    "wWWWvVWWWm",
    "wWWWvvWWwm",
    ".wWWWWWwm.",
    "..mwwwwm..",
    "..NNNNNN..",
    ".mWwwwwwm.",
    ".nmmmmmmn.",
]
PAULDRON = [  # 5x4 shoulder plate
    ".WWw.",
    "WWWwm",
    "wWwmn",
    ".mmn.",
]
UPPER_ARM_DOWN = ["Wwm", "Wwm", "Wwm", "NN."]
FOREARM_DOWN = [  # 4x6 forearm with blade housing, emitter at the wrist (bottom)
    "Wwm.",
    "WWwm",
    "WWwm",
    "wwmn",
    "mcm.",
    "kkk.",
]
UPPER_ARM_FWD = [  # 4x3 upper arm reaching forward
    "WWwm",
    "wwmn",
    "mmn.",
]
FOREARM_FWD = [  # 8x4 forearm held forward, emitter at the front end
    ".WWWWwm.",
    "WWWWWwmc",
    "wwwwwmnc",
    ".mmmmn..",
]
LEG = [  # 5x12 thigh, knee cap, shin, foot (toe to the right)
    "Wwm..",
    "Wwm..",
    "Wwm..",
    "Wwm..",
    "WWm..",
    "Wwm..",
    "Wwm..",
    "Wwm..",
    "wwm..",
    "Wwmm.",
    "WWwwm",
    "nnnnn",
]


LEG_LUNGE = [  # 8x11 front leg stepped forward, knee bent over the toes
    "Wwm.....",
    ".Wwm....",
    "..Wwm...",
    "...WWm..",
    "...Wwm..",
    "...Wwm..",
    "...Wwm..",
    "...wwm..",
    "...Wwmm.",
    "...WWwwm",
    "...nnnnn",
]
LEG_BACK = [  # 6x12 back leg pushing off behind
    "...Wwm",
    "...Wwm",
    "..Wwm.",
    "..WWm.",
    ".Wwm..",
    ".Wwm..",
    "Wwm...",
    "Wwm...",
    "wwm...",
    "Wwmm..",
    "WWwwm.",
    "nnnnn.",
]


def darker(grid):
    m = {"W": "w", "w": "m", "m": "n", "n": "N", "N": "k", "V": "v", "c": "v"}
    return ["".join(m.get(ch, ch) for ch in row) for row in grid]


class Canvas:
    def __init__(self):
        self.px = {}

    def part(self, grid, x0, y0):
        pts = {}
        for j, row in enumerate(grid):
            for i, ch in enumerate(row):
                if ch != ".":
                    pts[(x0 + i, y0 + j)] = COL[ch]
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


def blade(px, x0, y0, angle_deg, length):
    """energy blade from the emitter: white core, cyan glow, tapered tip (no outline)"""
    a = math.radians(angle_deg)
    dx, dy = math.cos(a), -math.sin(a)
    nx, ny = -dy, dx
    for i in range(int(length * 3)):
        t = i / 3
        cx, cy = x0 + dx * t, y0 + dy * t
        half = 1.6 if t < length - 3 else 1.6 * (length - t) / 3
        for k in range(-3, 4):
            o = k * .5
            if abs(o) > half:
                continue
            x, y = int(round(cx + nx * o)), int(round(cy + ny * o))
            core = abs(o) <= .5
            c = BLADE_CORE if core else (BLADE_IN if abs(o) <= 1.0 else BLADE_OUT)
            if px.get((x, y)) in (BLADE_CORE,) and c != BLADE_CORE:
                continue
            px[(x, y)] = c


def arc(px, cx, cy, width, r1, a0, a1):
    """thin crescent slash trail swept by the blade tip from a0 down to a1 (degrees, energy, no outline):
    a broken dark hairline where the swing started, up to `width` px thick and bright at the blade"""
    steps = int(abs(a1 - a0) * r1 / 25)
    for s in range(steps + 1):
        u = s / steps
        if u < .35 and s % 2:
            continue                           # broken start of the trail
        a = math.radians(a0 + (a1 - a0) * u)
        inner = r1 - (.6 + width * u)          # crescent widens toward the blade
        r = inner
        while r <= r1:
            x, y = int(round(cx + r * math.cos(a))), int(round(cy - r * math.sin(a)))
            if (x, y) not in px:
                px[(x, y)] = ARC_A if (u > .5 and r > r1 - 1.2) else ARC_B
            r += .7


def ready():
    cv = Canvas()
    bx = 22                     # torso left
    leg_y = GROUND - len(LEG) + 1
    torso_y = leg_y - 8
    cv.part(darker(PAULDRON), bx - 2, torso_y - 1)            # far shoulder
    cv.part(darker(UPPER_ARM_DOWN), bx - 1, torso_y + 3)
    cv.part(darker(FOREARM_DOWN), bx - 2, torso_y + 6)
    cv.part(darker(LEG), bx + 1, leg_y)                       # far leg
    cv.part(LEG, bx + 5, leg_y)                               # near leg
    cv.part(TORSO, bx, torso_y)
    cv.part(NECK, bx + 4, torso_y - 2)
    cv.part(HEAD, bx + 2, torso_y - 9)
    cv.part(PAULDRON, bx + 6, torso_y - 1)                    # near shoulder
    cv.part(UPPER_ARM_DOWN, bx + 7, torso_y + 3)
    cv.part(FOREARM_DOWN, bx + 7, torso_y + 6)
    return cv.image()


def attack():
    cv = Canvas()
    bx = 22
    leg_y = GROUND - len(LEG) + 1
    torso_y = leg_y - 6                                       # lunging: body 2 px lower
    cv.part(darker(PAULDRON), bx - 2, torso_y - 1)
    cv.part(darker(UPPER_ARM_DOWN), bx - 2, torso_y + 3)      # far arm swung back
    cv.part(darker(FOREARM_DOWN), bx - 4, torso_y + 6)
    cv.part(darker(LEG_BACK), bx - 3, GROUND - len(LEG_BACK) + 1)   # back leg pushing off
    cv.part(LEG_LUNGE, bx + 5, GROUND - len(LEG_LUNGE) + 1)         # front leg stepped forward
    cv.part(TORSO, bx + 1, torso_y)
    cv.part(NECK, bx + 5, torso_y - 2)
    cv.part(HEAD, bx + 3, torso_y - 9)
    cv.part(PAULDRON, bx + 7, torso_y - 1)
    cv.part(UPPER_ARM_FWD, bx + 10, torso_y + 2)
    cv.part(FOREARM_FWD, bx + 13, torso_y + 2)
    ex, ey = bx + 21, torso_y + 3.5                            # emitter front
    arc(cv.px, ex - 4, ey + 1, 2.6, 19, 80, 24)
    blade(cv.px, ex, ey, 18, 19)
    return cv.image()


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "BladeRobotPixel")
    os.makedirs(dst, exist_ok=True)
    frames = [ready(), attack()]
    native = Image.new("RGBA", (N * 2, N), (0, 0, 0, 0))
    for i, im in enumerate(frames):
        native.alpha_composite(im, (N * i, 0))
    native.save(os.path.join(dst, "Concept_64.png"))
    native.resize((N * 2 * G, N * G), Image.NEAREST).save(os.path.join(dst, "Concept.png"))
    print("wrote", dst, [im.getbbox() for im in frames])


if __name__ == "__main__":
    main()
