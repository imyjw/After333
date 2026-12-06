#!/usr/bin/env python3
"""Energy-blade combat robot: high-resolution illustration (user decision 2026-11-24: this robot is drawn in
high-res graphics, not the 8x pixel style).

Painted procedurally with Pillow + numpy at 2048 px and downsampled (Lanczos) for smooth edges. Every armour
part is a polygon with a top-left-lit gradient plus a defined core-shadow band, a rim light, panel lines, a dark
navy outline and a soft contact shadow on what lies beneath it. Cyan accent strips, the visor, chest core and
the energy blade/slash trail are additive glows. Pose: lunging slash facing right, the blade extended from
the front forearm emitter.

  py Tools/Art/HighRes/BladeRobot/blade_robot_hd.py [out_dir]

Outputs (default TempBuild/BladeRobotHD): BladeRobot_Attack.png (1024x1024, transparent) and
BladeRobot_Attack_preview.png (same on a dark backdrop). Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

S = 2048
K = S / 1000.0
LIGHT_DIR = np.array([-0.55, -0.83])          # light from the top-left


def hx(h):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32)


ARMOUR = (hx("ffffff"), hx("d3dbe8"), hx("5c6a85"))      # light, base, shadow
ARMOUR_FAR = (hx("b9c3d4"), hx("8a95ab"), hx("39425a"))
SUIT = (hx("545d76"), hx("2f364b"), hx("12151f"))
SUIT_FAR = (hx("3a4157"), hx("232839"), hx("0c0e16"))
METAL = (hx("c2ccd9"), hx("6e7b91"), hx("262c3a"))
METAL_FAR = (hx("8a95a8"), hx("4d566a"), hx("1a1e29"))
OUTLINE = hx("080b15")
CYAN = hx("00e1ff")
CYAN_HI = hx("c4fcff")
WHITE = np.array([255, 255, 255], np.float32)


def P(*pts):
    return [(x * K, y * K) for x, y in pts]


def B(x0, y0, x1, y1):
    return (x0 * K, y0 * K, x1 * K, y1 * K)


class Painter:
    def __init__(self):
        self.rgb = np.zeros((S, S, 3), np.float32)      # premultiplied colour
        self.alpha = np.zeros((S, S), np.float32)
        yy, xx = np.mgrid[0:S, 0:S]
        self.xx, self.yy = xx.astype(np.float32), yy.astype(np.float32)

    @staticmethod
    def mask(poly):
        m = Image.new("L", (S, S), 0)
        ImageDraw.Draw(m).polygon(poly, fill=255)
        return m

    def _blend(self, a, colour):
        a = a[..., None] if a.ndim == 2 else a
        col = colour if np.ndim(colour) == 3 else np.broadcast_to(colour, (S, S, 3))
        self.rgb = self.rgb * (1 - a) + col * a
        self.alpha = self.alpha * (1 - a[..., 0]) + a[..., 0]

    def contact_shadow(self, mask_img, strength=.45):
        """soft shadow cast down-right onto what is already painted (ambient occlusion feel)"""
        sh = ImageChops.offset(mask_img, int(10 * K / 2), int(16 * K / 2)).filter(ImageFilter.GaussianBlur(12 * K / 2))
        a = np.asarray(sh, np.float32) / 255.0 * strength
        self.rgb *= (1 - a[..., None])

    def put(self, mask_img, colour_field, outline=True, rim=True, lines=(), shadow=True):
        m = np.asarray(mask_img, np.float32) / 255.0
        if shadow:
            self.contact_shadow(mask_img)
        if outline:
            grown = np.asarray(mask_img.filter(ImageFilter.MaxFilter(7)), np.float32) / 255.0
            self._blend(np.clip(grown - m, 0, 1), OUTLINE)
        self._blend(m, colour_field)
        if rim:
            shifted = ImageChops.offset(mask_img, int(6 * K / 2), int(8 * K / 2))
            edge = np.clip(m - np.asarray(shifted, np.float32) / 255.0, 0, 1)
            self._blend(edge * .7, WHITE)
        for line in lines:
            self.line(line, OUTLINE, 3)

    def gradient(self, poly, palette):
        xs = [p[0] for p in poly]
        ys = [p[1] for p in poly]
        cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        ext = max(max(xs) - min(xs), max(ys) - min(ys)) / 2 + 1
        t = ((self.xx - cx) * -LIGHT_DIR[0] + (self.yy - cy) * -LIGHT_DIR[1]) / ext   # -1 lit .. +1 shadow
        t = np.clip(t, -1, 1)[..., None]
        light, base, shadow = palette
        lit = base + (light - base) * np.clip((-.1 - t) / .9, 0, 1) ** .8
        dark = base + (shadow - base) * (.55 + .45 * np.clip((t - .3) / .7, 0, 1))
        # smooth light -> flat base, then a crisp core-shadow terminator (polished game-art look)
        return np.where(t > .3, dark, lit)

    def part(self, poly, palette, lines=(), rim=True, shadow=True):
        self.put(self.mask(poly), self.gradient(poly, palette), rim=rim, lines=lines, shadow=shadow)

    def ellipse(self, box, palette, rim=True):
        m = Image.new("L", (S, S), 0)
        ImageDraw.Draw(m).ellipse(box, fill=255)
        self.put(m, self.gradient([(box[0], box[1]), (box[2], box[3])], palette), rim=rim)

    def line(self, pts, colour, width):
        m = Image.new("L", (S, S), 0)
        ImageDraw.Draw(m).line(pts, fill=255, width=max(1, int(width * K / 2)), joint="curve")
        self._blend(np.asarray(m, np.float32) / 255.0, colour)

    def glow(self, draw_fn, colour, radii=(60, 26, 10), gains=(.55, .8, 1.0), core=None):
        """additive light (premultiplied): blurred copies of a shape, then an optional white-hot core"""
        m = Image.new("L", (S, S), 0)
        draw_fn(ImageDraw.Draw(m))
        for r, g in zip(radii, gains):
            b = np.asarray(m.filter(ImageFilter.GaussianBlur(r * K / 2)), np.float32) / 255.0 * g
            self.rgb = self.rgb + b[..., None] * colour
            self.alpha = np.clip(self.alpha + b * (1 - self.alpha), 0, 1)
        if core is not None:
            c = np.asarray(m.filter(ImageFilter.GaussianBlur(1.5 * K / 2)), np.float32) / 255.0
            self._blend(c, core)

    def strip(self, pts, width=5):
        """thin glowing accent line"""
        self.glow(lambda d: d.line(P(*pts), fill=255, width=int(width * K / 2)), CYAN, radii=(14, 5), gains=(.7, 1.0),
                  core=CYAN_HI)

    def image(self, size):
        a = np.clip(self.alpha, 0, 1)
        rgb = np.where(a[..., None] > 1e-4, self.rgb / np.maximum(a[..., None], 1e-4), 0)
        out = np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)
        return Image.fromarray(out, "RGBA").resize((size, size), Image.LANCZOS)


def limb(a, b, w0, w1):
    """tapered quad from joint a (half-width w0) to joint b (half-width w1), in 1000-space"""
    (ax, ay), (bx, by) = a, b
    dx, dy = bx - ax, by - ay
    ln = math.hypot(dx, dy)
    nx, ny = -dy / ln, dx / ln
    return P((ax + nx * w0, ay + ny * w0), (bx + nx * w1, by + ny * w1),
             (bx - nx * w1, by - ny * w1), (ax - nx * w0, ay - ny * w0))


def plate(a, b, w0, w1, bevel=.18):
    """armour plate along a->b with chamfered corners (8-gon), in 1000-space"""
    (ax, ay), (bx, by) = a, b
    dx, dy = bx - ax, by - ay
    ln = math.hypot(dx, dy)
    ux, uy = dx / ln, dy / ln
    nx, ny = -uy, ux
    c0, c1 = w0 * bevel * 2, w1 * bevel * 2
    pts = [
        (ax + ux * c0 + nx * w0, ay + uy * c0 + ny * w0), (bx - ux * c1 + nx * w1, by - uy * c1 + ny * w1),
        (bx + nx * (w1 - c1), by + ny * (w1 - c1)), (bx - nx * (w1 - c1), by - ny * (w1 - c1)),
        (bx - ux * c1 - nx * w1, by - uy * c1 - ny * w1), (ax + ux * c0 - nx * w0, ay + uy * c0 - ny * w0),
        (ax - nx * (w0 - c0), ay - ny * (w0 - c0)), (ax + nx * (w0 - c0), ay + ny * (w0 - c0)),
    ]
    return P(*pts)


def lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def paint():
    pt = Painter()
    # ---------------- skeleton (1000-space, facing right, lunging slash); shifted left so the blade fits
    far_sh, far_el, far_wr = (355, 345), (290, 440), (262, 515)
    back_hip, back_kn, back_an = (360, 580), (280, 728), (195, 878)
    front_hip, front_kn, front_an = (440, 580), (552, 700), (540, 885)
    near_sh, near_el, near_wr = (500, 352), (602, 402), (700, 388)

    # ground shadow
    sh = Image.new("L", (S, S), 0)
    ImageDraw.Draw(sh).ellipse(B(130, 905, 680, 950), fill=150)
    sh = np.asarray(sh.filter(ImageFilter.GaussianBlur(14 * K)), np.float32) / 255.0
    pt.rgb = pt.rgb * (1 - sh[..., None])
    pt.alpha = np.maximum(pt.alpha, sh * .85)

    # ---------------- far arm swung back
    pt.part(limb(far_sh, far_el, 22, 18), SUIT_FAR, shadow=False)
    pt.part(plate(lerp(far_sh, far_el, .15), lerp(far_sh, far_el, .85), 30, 26), ARMOUR_FAR)
    pt.part(limb(far_el, far_wr, 20, 18), SUIT_FAR)
    pt.part(plate(lerp(far_el, far_wr, .2), far_wr, 32, 28), ARMOUR_FAR)
    pt.ellipse(B(far_el[0] - 22, far_el[1] - 22, far_el[0] + 22, far_el[1] + 22), METAL_FAR)
    pt.ellipse(B(far_wr[0] - 28, far_wr[1] - 6, far_wr[0] + 22, far_wr[1] + 42), METAL_FAR)          # fist

    # ---------------- back leg pushing off
    pt.part(limb(back_hip, back_kn, 30, 24), SUIT_FAR)
    pt.part(plate(lerp(back_hip, back_kn, .1), lerp(back_hip, back_kn, .9), 42, 32), ARMOUR_FAR,
            lines=[P(lerp(back_hip, back_kn, .5), lerp(back_hip, back_kn, .9))])
    pt.part(limb(back_kn, back_an, 22, 18), SUIT_FAR)
    pt.part(plate(lerp(back_kn, back_an, .15), back_an, 34, 22), ARMOUR_FAR)
    pt.ellipse(B(back_kn[0] - 30, back_kn[1] - 28, back_kn[0] + 28, back_kn[1] + 30), METAL_FAR)
    pt.part(P((back_an[0] - 52, back_an[1] + 4), (back_an[0] - 10, back_an[1] - 16), (back_an[0] + 40, back_an[1] - 4),
              (back_an[0] + 62, 912), (back_an[0] + 62, 930), (back_an[0] - 62, 930)), ARMOUR_FAR)

    # ---------------- slash trail (behind the body, in front of the far side)
    def trail(d):
        cx, cy, r = 660, 420, 330
        outer, inner = [], []
        for i in range(61):
            u = i / 60
            a = math.radians(112 - 88 * u)
            w = 3 + 46 * u ** 1.8
            outer.append(((cx + r * math.cos(a)) * K, (cy - r * math.sin(a)) * K))
            inner.append(((cx + (r - w) * math.cos(a)) * K, (cy - (r - w) * math.sin(a)) * K))
        d.polygon(outer + inner[::-1], fill=255)
    pt.glow(trail, CYAN * .5, radii=(36, 12, 4), gains=(.45, .7, .9))

    # ---------------- pelvis, abdomen, chest
    pt.part(P((330, 545), (455, 538), (478, 600), (430, 632), (360, 632), (322, 598)), ARMOUR,
            lines=[P((395, 545), (395, 628))])
    pt.part(P((355, 470), (455, 462), (462, 548), (352, 552)), SUIT,
            lines=[P((358, 492), (458, 486)), P((356, 516), (460, 510)), P((354, 538), (461, 533))])
    pt.line(P((372, 470), (380, 552)), METAL[1], 5)                                       # cables
    pt.line(P((440, 466), (446, 548)), METAL[1], 5)
    pt.part(P((340, 338), (480, 322), (528, 362), (515, 452), (458, 488), (372, 484), (330, 430)), ARMOUR,
            lines=[P((432, 332), (462, 474))])
    for i in range(3):                                                                       # chest vents
        y = 405 + i * 18
        pt.part(P((350, y), (408, y - 4), (410, y + 8), (352, y + 12)), SUIT, rim=False, shadow=False)
    pt.glow(lambda d: d.polygon(P((462, 388), (494, 380), (500, 414), (468, 422)), fill=255), CYAN,
            radii=(28, 10), gains=(.8, 1.0), core=CYAN_HI)
    pt.strip([(338, 440), (370, 478)], 4)
    pt.part(P((410, 296), (462, 292), (468, 330), (414, 334)), SUIT)                        # neck

    # ---------------- head: angular helmet, crest, cheek plate, visor facing right
    pt.part(P((382, 232), (415, 192), (492, 182), (535, 212), (548, 258), (528, 300), (450, 312), (392, 288)),
            ARMOUR, lines=[P((436, 190), (426, 300))])
    pt.part(P((350, 160), (440, 185), (425, 210), (382, 214)), ARMOUR)                       # crest fin
    pt.part(P((392, 248), (440, 246), (446, 300), (398, 292)), METAL)                        # ear / cheek plate
    pt.glow(lambda d: d.ellipse(B(407, 262, 427, 282), fill=255), CYAN, radii=(10,), gains=(.9,), core=CYAN_HI)
    pt.part(P((470, 230), (546, 224), (552, 258), (476, 266)), SUIT, rim=False)
    pt.glow(lambda d: d.polygon(P((480, 236), (540, 230), (544, 248), (484, 256)), fill=255), CYAN,
            radii=(34, 12), gains=(.7, 1.0), core=CYAN_HI)

    # ---------------- front leg (stepped forward, knee over the toes)
    pt.part(limb(front_hip, front_kn, 32, 26), SUIT)
    pt.part(plate(lerp(front_hip, front_kn, .08), lerp(front_hip, front_kn, .9), 44, 34), ARMOUR,
            lines=[P(lerp(front_hip, front_kn, .45), lerp(front_hip, front_kn, .88))])
    pt.strip([lerp(front_hip, front_kn, .25), lerp(front_hip, front_kn, .7)], 4)
    pt.part(limb(front_kn, front_an, 24, 19), SUIT)
    pt.line(P(lerp(front_kn, front_an, .2), lerp(front_kn, front_an, .8)), METAL[0], 6)       # piston
    pt.part(plate((front_kn[0] + 10, front_kn[1] + 30), front_an, 36, 22), ARMOUR)
    pt.ellipse(B(front_kn[0] - 32, front_kn[1] - 30, front_kn[0] + 32, front_kn[1] + 32), METAL)
    pt.part(P((front_an[0] - 46, front_an[1] - 6), (front_an[0] + 10, front_an[1] - 22), (front_an[0] + 62, front_an[1] - 4),
              (front_an[0] + 104, 910), (front_an[0] + 108, 930), (front_an[0] - 54, 930)), ARMOUR,
            lines=[P((front_an[0] + 40, front_an[1] + 4), (front_an[0] + 44, 928))])

    # ---------------- near arm reaching forward, blade emitter housing on the forearm
    pt.part(limb(near_sh, near_el, 24, 20), SUIT)
    pt.part(plate(lerp(near_sh, near_el, .3), lerp(near_sh, near_el, .9), 28, 24), ARMOUR)
    pt.ellipse(B(near_el[0] - 26, near_el[1] - 26, near_el[0] + 26, near_el[1] + 26), METAL)
    pt.part(plate(near_el, near_wr, 34, 30), ARMOUR,
            lines=[P(lerp(near_el, near_wr, .45), (lerp(near_el, near_wr, .45)[0] + 4, lerp(near_el, near_wr, .45)[1] + 30))])
    pt.strip([lerp(near_el, near_wr, .55), lerp(near_el, near_wr, .95)], 4)
    pt.ellipse(B(near_wr[0] + 4, near_wr[1] + 2, near_wr[0] + 54, near_wr[1] + 50), METAL)          # fist under the emitter
    pt.part(P((near_wr[0] - 8, near_wr[1] - 44), (near_wr[0] + 50, near_wr[1] - 46), (near_wr[0] + 62, near_wr[1] - 14),
              (near_wr[0] + 48, near_wr[1] + 6), (near_wr[0] - 4, near_wr[1] + 4)), METAL)          # emitter housing
    # pauldron (two layered plates)
    pt.part(P((440, 300), (548, 300), (582, 352), (560, 402), (468, 395), (432, 348)), ARMOUR,
            lines=[P((452, 330), (560, 330))])
    pt.part(P((470, 360), (562, 362), (575, 395), (548, 418), (482, 410)), ARMOUR)
    pt.strip([(450, 312), (540, 312)], 4)

    # ---------------- energy blade from the emitter
    ex, ey = near_wr[0] + 58, near_wr[1] - 22
    ang = math.radians(22)
    L = 220
    ux, uy = math.cos(ang), -math.sin(ang)
    nx, ny = -uy, ux
    tip = (ex + L * ux, ey + L * uy)

    def blade(d, w):
        back = 18
        d.polygon(P((ex + nx * w, ey + ny * w), (tip[0] - ux * back + nx * w, tip[1] - uy * back + ny * w), tip,
                    (tip[0] - ux * back - nx * w, tip[1] - uy * back - ny * w), (ex - nx * w, ey - ny * w)), fill=255)
    pt.glow(lambda d: blade(d, 24), CYAN, radii=(90, 38, 14), gains=(.6, .9, 1.0))
    pt.glow(lambda d: blade(d, 11), CYAN_HI, radii=(7,), gains=(1.0,), core=WHITE)
    pt.glow(lambda d: d.ellipse(B(ex - 20, ey - 20, ex + 20, ey + 20), fill=255), CYAN, radii=(46, 14), gains=(.9, 1.0),
            core=CYAN_HI)
    return pt


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "BladeRobotHD")
    os.makedirs(dst, exist_ok=True)
    img = paint().image(1024)
    img.save(os.path.join(dst, "BladeRobot_Attack.png"))
    bg = Image.new("RGBA", img.size, (24, 28, 40, 255))
    bg.alpha_composite(img)
    bg.save(os.path.join(dst, "BladeRobot_Attack_preview.png"))
    print("wrote", dst, img.getbbox())


if __name__ == "__main__":
    main()
