#!/usr/bin/env python3
"""Energy-blade combat robot in the A-111 / A-212 sprite look (user reference, 2026-11-24).

A-111 measured: ~6 screen px per art pixel (not the 8x pack grain), body ~28x40 art px, ~180 colours with very
high contrast (near-black crevices next to bright steel), black 1px outline, bulky mech silhouette, gold
gauntlets, cyan visor/core lights. To get that dense, painterly pixel look the robot is painted large with the
procedural painter of Tools/Art/HighRes/BladeRobot/blade_robot_hd.py (gradients, core shadows, contact shadows,
additive glow), reduced to the art-pixel grid (area average), posterized, given a texture jitter and a 1px black
outline, then scaled up x6 (nearest) into a 512x512 cell (2 art px bottom margin).

Pose: lunging slash facing right, the energy blade extended from the front forearm gauntlet.

  py Tools/Art/PixelStyle/Characters/BladeRobot/blade_robot_mech.py [out_dir]

Outputs (default TempBuild/BladeRobotMech): BladeRobot_Attack.png (512x512) and BladeRobot_Attack_x2.png
(preview next to A-111 at the same scale). Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "Art", "HighRes", "BladeRobot"))
from blade_robot_hd import B, OUTLINE, P, Painter, K, S, hx, lerp, limb, plate  # noqa: E402

GRAIN = 6                       # screen px per art pixel (A-111)
CELL = 512
NATIVE = CELL // GRAIN          # 85 art px
FIG = 54                        # the 1000-unit painting is reduced to FIG art px

STEEL = (hx("dfe7ec"), hx("7d8a95"), hx("1c2328"))
STEEL_FAR = (hx("97a3ad"), hx("4f5a64"), hx("12171b"))
GUN = (hx("5b6670"), hx("2d353c"), hx("0c1014"))           # dark gunmetal under-frame
GUN_FAR = (hx("3e474f"), hx("1d2328"), hx("07090b"))
GOLD = (hx("f2cf86"), hx("b07e3a"), hx("4a3014"))
GOLD_FAR = (hx("b9925a"), hx("7a5428"), hx("2c1c0b"))
CYAN = hx("00e1ff")
CYAN_HI = hx("c4fcff")
WHITE = np.array([255, 255, 255], np.float32)


class MechPainter(Painter):
    """Painter tuned for reduction to ~54 px: seams, rims and contact shadows sized in art pixels so they survive."""
    SEAM = 23            # MaxFilter size in painting px (~0.6 art px dark seam around every part)
    RIM = (22, 30)       # rim-light offset (~0.7 art px bright top-left edge)

    def put(self, mask_img, colour_field, outline=True, rim=True, lines=(), shadow=True):
        m = np.asarray(mask_img, np.float32) / 255.0
        if shadow:
            sh = ImageChops.offset(mask_img, 34, 50).filter(ImageFilter.GaussianBlur(26))
            a = np.asarray(sh, np.float32) / 255.0 * .6
            self.rgb *= (1 - a[..., None])
        if outline:
            grown = np.asarray(mask_img.filter(ImageFilter.MaxFilter(self.SEAM)), np.float32) / 255.0
            self._blend(np.clip(grown - m, 0, 1), OUTLINE)
        self._blend(m, colour_field)
        if rim:
            shifted = ImageChops.offset(mask_img, *self.RIM)
            edge = np.clip(m - np.asarray(shifted, np.float32) / 255.0, 0, 1)
            self._blend(edge * .55, np.array([235, 242, 246], np.float32))
        for line in lines:
            self.line(line, OUTLINE, 18)


def paint():
    pt = MechPainter()
    far_sh, far_el, far_wr = (360, 360), (300, 455), (270, 525)
    back_hip, back_kn, back_an = (370, 590), (292, 730), (215, 870)
    front_hip, front_kn, front_an = (470, 590), (575, 705), (560, 880)
    near_sh, near_el, near_wr = (530, 370), (630, 420), (725, 405)

    # ---------------- far arm (swung back) and back leg — darker set
    pt.part(limb(far_sh, far_el, 34, 30), GUN_FAR, shadow=False)
    pt.part(plate(lerp(far_sh, far_el, .2), lerp(far_sh, far_el, .85), 40, 34), STEEL_FAR)
    pt.part(plate(far_el, far_wr, 46, 44), GOLD_FAR)
    pt.ellipse(B(far_wr[0] - 46, far_wr[1] - 16, far_wr[0] + 34, far_wr[1] + 62), GUN_FAR)          # fist
    pt.part(limb(back_hip, back_kn, 46, 38), GUN_FAR)
    pt.part(plate(lerp(back_hip, back_kn, .08), lerp(back_hip, back_kn, .82), 58, 46), STEEL_FAR)
    pt.ellipse(B(back_kn[0] - 40, back_kn[1] - 38, back_kn[0] + 38, back_kn[1] + 40), GOLD_FAR)
    pt.part(limb(back_kn, back_an, 36, 30), GUN_FAR)
    pt.part(plate(lerp(back_kn, back_an, .25), back_an, 42, 32), STEEL_FAR)
    pt.part(P((back_an[0] - 75, back_an[1] + 6), (back_an[0] - 20, back_an[1] - 26), (back_an[0] + 50, back_an[1] - 12),
              (back_an[0] + 78, 910), (back_an[0] + 78, 935), (back_an[0] - 80, 935)), GUN_FAR)

    # ---------------- slash trail
    def trail(d):
        cx, cy, r = 670, 430, 330
        outer, inner = [], []
        for i in range(61):
            u = i / 60
            a = math.radians(66 - 40 * u)
            w = 10 + 40 * u ** 1.4
            outer.append(((cx + r * math.cos(a)) * K, (cy - r * math.sin(a)) * K))
            inner.append(((cx + (r - w) * math.cos(a)) * K, (cy - (r - w) * math.sin(a)) * K))
        d.polygon(outer + inner[::-1], fill=255)
    pt.glow(trail, CYAN * .4, radii=(8, 3), gains=(.45, .8))

    # ---------------- hips, waist, barrel chest
    pt.part(P((325, 555), (485, 545), (512, 615), (462, 655), (355, 655), (315, 612)), STEEL)
    pt.part(P((395, 565), (440, 562), (446, 650), (398, 652)), GUN, rim=False)                     # codpiece slot
    pt.part(P((350, 485), (470, 478), (478, 560), (345, 566)), GUN,
            lines=[P((350, 510), (474, 504)), P((348, 535), (476, 530))])
    pt.part(P((318, 360), (500, 335), (565, 385), (552, 480), (480, 515), (370, 512), (312, 455)), STEEL)
    pt.part(P((340, 410), (420, 404), (426, 470), (346, 476)), GUN, rim=False, shadow=False)        # chest recess
    pt.glow(lambda d: d.polygon(P((468, 412), (508, 402), (514, 446), (474, 456)), fill=255), CYAN,
            radii=(18, 6), gains=(.8, 1.0), core=CYAN_HI)
    pt.glow(lambda d: d.rectangle(B(352, 430, 410, 450), fill=255), CYAN * .8, radii=(8,), gains=(.9,), core=CYAN)

    # ---------------- head sunk between the shoulders, visor facing right
    pt.part(P((398, 275), (404, 203), (462, 167), (534, 177), (568, 225), (560, 285), (478, 311), (414, 305)), GUN)
    pt.part(P((404, 205), (460, 165), (534, 175), (548, 199), (480, 209), (430, 245)), STEEL)      # helmet crown
    pt.part(P((404, 217), (446, 225), (450, 291), (412, 297)), STEEL)                              # cheek plate
    pt.glow(lambda d: d.polygon(P((470, 225), (566, 217), (568, 255), (476, 265)), fill=255), CYAN,
            radii=(16, -39), gains=(.9, 1.0), core=CYAN_HI)

    # ---------------- front leg
    pt.part(limb(front_hip, front_kn, 48, 40), GUN)
    pt.part(plate(lerp(front_hip, front_kn, .06), lerp(front_hip, front_kn, .82), 60, 48), STEEL)
    pt.part(limb(front_kn, front_an, 38, 32), GUN)
    pt.part(plate(lerp(front_kn, front_an, .3), front_an, 44, 34), STEEL)
    pt.ellipse(B(front_kn[0] - 42, front_kn[1] - 40, front_kn[0] + 42, front_kn[1] + 44), GOLD)
    pt.glow(lambda d: d.line(P(lerp(front_kn, front_an, .45), lerp(front_kn, front_an, .8)), fill=255, width=int(12 * K)),
            CYAN * .9, radii=(6,), gains=(.9,), core=CYAN)
    pt.part(P((front_an[0] - 70, front_an[1] - 4), (front_an[0] + 10, front_an[1] - 34), (front_an[0] + 80, front_an[1] - 10),
              (front_an[0] + 128, 905), (front_an[0] + 130, 935), (front_an[0] - 76, 935)), GUN)
    pt.part(P((front_an[0] - 40, front_an[1] - 22), (front_an[0] + 50, front_an[1] - 26), (front_an[0] + 90, front_an[1] + 10),
              (front_an[0] - 30, front_an[1] + 14)), STEEL)                                             # foot plate

    # ---------------- near arm: gold gauntlet with blade emitter
    pt.part(limb(near_sh, near_el, 36, 32), GUN)
    pt.part(plate(near_el, near_wr, 52, 48), GOLD)
    pt.part(P((near_wr[0] - 20, near_wr[1] - 70), (near_wr[0] + 60, near_wr[1] - 72), (near_wr[0] + 80, near_wr[1] - 30),
              (near_wr[0] + 62, near_wr[1] - 4), (near_wr[0] - 14, near_wr[1] - 6)), GUN)              # emitter housing
    pt.ellipse(B(near_wr[0] - 6, near_wr[1] - 20, near_wr[0] + 78, near_wr[1] + 62), GUN)               # fist
    pt.part(P((452, 318), (556, 314), (600, 360), (586, 418), (488, 420), (444, 370)), STEEL)            # pauldron
    pt.part(P((476, 392), (584, 394), (596, 422), (566, 444), (486, 438)), STEEL)
    pt.part(P((316, 318), (392, 300), (420, 352), (380, 400), (320, 392), (300, 352)), STEEL_FAR)        # far pauldron rim

    # ---------------- energy blade from the gauntlet emitter
    ex, ey = near_wr[0] + 80, near_wr[1] - 38
    ang = math.radians(22)
    L = 180
    ux, uy = math.cos(ang), -math.sin(ang)
    nx, ny = -uy, ux
    tip = (ex + L * ux, ey + L * uy)

    def blade(d, w):
        back = 22
        d.polygon(P((ex + nx * w, ey + ny * w), (tip[0] - ux * back + nx * w, tip[1] - uy * back + ny * w), tip,
                    (tip[0] - ux * back - nx * w, tip[1] - uy * back - ny * w), (ex - nx * w, ey - ny * w)), fill=255)
    pt.glow(lambda d: blade(d, 40), CYAN, radii=(12, 4), gains=(.8, 1.0), core=CYAN)
    pt.glow(lambda d: blade(d, 18), CYAN_HI, radii=(3,), gains=(1.0,), core=WHITE)
    pt.glow(lambda d: d.ellipse(B(ex - 26, ey - 26, ex + 26, ey + 26), fill=255), CYAN, radii=(14,), gains=(1.0,),
            core=CYAN_HI)
    return pt


def to_pixel(painter):
    """reduce to the art grid, binary alpha, posterize, texture jitter, 1px black outline"""
    big = painter.image(1000)                                   # straight-alpha RGBA, 1000-space = 1000 px
    small = big.resize((FIG, FIG), Image.BOX)
    rgb_sharp = small.convert("RGB").filter(ImageFilter.UnsharpMask(radius=1.2, percent=110, threshold=2))
    a = np.array(small).astype(np.float32)
    a[..., :3] = np.array(rgb_sharp, np.float32)
    alpha = a[..., 3] > 110
    rgb = a[..., :3]
    # texture jitter (the reference is busy, not flat) — deterministic per pixel
    rng = np.random.default_rng(111)
    lum = rgb.mean(axis=2, keepdims=True)
    jitter = rng.normal(0, 7, size=lum.shape) * (lum > 40) * (lum < 230)
    rgb = np.clip(rgb + jitter, 0, 255)
    # contrast push toward the reference's crushed darks / bright highlights
    rgb = np.clip((rgb - 118) * 1.08 + 112, 0, 245)
    img = Image.fromarray(np.dstack([rgb, alpha * 255]).astype(np.uint8), "RGBA")
    q = img.convert("RGB").quantize(colors=56, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    out = np.dstack([np.array(q), alpha * 255]).astype(np.uint8)
    # 1px black outline outside the silhouette
    pad = np.pad(alpha, 1)
    ring = (~alpha) & (pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:])
    out[ring] = (0, 0, 0, 255)
    return Image.fromarray(out, "RGBA")


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "TempBuild", "BladeRobotMech")
    os.makedirs(dst, exist_ok=True)
    fig = to_pixel(paint())
    bbox = fig.getbbox()
    native = Image.new("RGBA", (NATIVE, NATIVE), (0, 0, 0, 0))
    # bottom-align with 2 art px margin, figure centred horizontally on its body (blade may extend right)
    ox = 18 - bbox[0]
    oy = NATIVE - 2 - bbox[3]
    native.alpha_composite(fig, (max(0, ox), oy))
    cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    up = native.resize((NATIVE * GRAIN, NATIVE * GRAIN), Image.NEAREST)
    cell.alpha_composite(up, (0, CELL - up.height))
    cell.save(os.path.join(dst, "BladeRobot_Attack.png"))
    ref = Image.open(os.path.join(ROOT, "Assets", "Unit", "A-111", "Idle.png")).convert("RGBA").crop((0, 0, 512, 512))
    cmp_img = Image.new("RGBA", (1024, 512), (196, 200, 208, 255))
    cmp_img.alpha_composite(ref, (0, 0))
    cmp_img.alpha_composite(cell, (512, 0))
    cmp_img.save(os.path.join(dst, "BladeRobot_Attack_x2.png"))
    a = np.array(cell)
    print("wrote", dst, "bbox", cell.getbbox(), "colours", len(np.unique(a[a[..., 3] > 0][:, :3], axis=0)))


if __name__ == "__main__":
    main()
