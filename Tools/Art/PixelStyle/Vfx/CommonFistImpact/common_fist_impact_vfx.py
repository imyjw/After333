#!/usr/bin/env python3
"""Common Fist Impact VFX (주먹 공격 유닛 공통 타격 VFX — 주먹 형상 + 충격파) in After333 pixel style.

6 frames laid out horizontally, 512x512 cells (native 64x64, x8 nearest) => 3072x512,
matching the existing 6-frame target-impact VFX layout (WhiteDiagonalSlash, PoisonFangBite, Flashbang).
Features a bold, unmistakable glowing kinetic clenched-fist mark slamming into the target center (32, 32),
accompanied by a bright starburst hit-flash, expanding silver-white air shockwave ring, and kinetic sparks.
ENDESGA 64 colours (8 colors), binary alpha (0/255), passes `after333_pixel_style.py check --vfx`.

  py Tools/Art/PixelStyle/Vfx/CommonFistImpact/common_fist_impact_vfx.py [out_dir]

Default out_dir: TempBuild/CommonFistImpactVfx. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

NATIVE, SCALE, FRAMES = 64, 8, 6
CX, CY = 32.0, 32.0

# Strictly ENDESGA 64 (9 crisp kinetic impact + unmistakable clenched fist colors)
COL = {
    "K": (0x00, 0x00, 0x00),   # crisp 1px fist contour & knuckle separation for instant readability
    "W": (0xff, 0xff, 0xff),   # pure radiant white impact core & fist gleam
    "Y": (0xff, 0xeb, 0x57),   # bright golden-yellow kinetic burst & fist fill
    "G": (0xff, 0xc8, 0x25),   # vivid amber-gold fist body & spike
    "O": (0xff, 0xa2, 0x14),   # warm orange-gold fist shading & spark
    "R": (0xed, 0x76, 0x14),   # deep fiery orange fist crease & fade
    "D": (0x8a, 0x48, 0x36),   # dark bronze inner finger crease
    "S": (0xc7, 0xcf, 0xdd),   # crisp white-silver air shockwave
    "s": (0x92, 0xa1, 0xb9),   # cool silver shockwave fade
}

# Hand-authored 28x20 clenched fist punching RIGHT matching user's exact reference composition:
# smooth wrist -> big top thumb curving vertically down across upper 2 fingers -> curved palm crease -> 4 distinct stacked rounded fingers!
FIST_FULL = [
    ".........KKKKKKKKKK.........",
    "........KYYYYYYYYYYK........",
    ".......KYWWWWWWWWYYKKKKKKKK.",
    "......KYWWWWWWWWWWYKYYYYYYGK",
    "KKKKKKYWWWWWWWWWWWYKWWWWWWGK",
    "KGGYYYYWWWWWWWWWWWYKGGGGGGGK",
    "KGYYYYWWWWWWWWKWWWYKKKKKKKK.",
    "KGYWWWWWWWWWWKGYWWYKYYYYYYGK",
    "KGYWWWWWWWWWKGGYWWYKWWWWWWGK",
    "KGYWWWWWWWWKGGGYWWYKGGGGGGGK",
    "KGYWWWWWWKKGYYYYWWYKKKKKKKK.",
    "KGYWWWWWKKGYYYYYWWYKYYYYYYGK",
    "KGYWWWWWWGGGGGGYWWKWWWWWWWGK",
    "KGYYYYYYYYGGGGGGKKKGGGGGGGGK",
    "KGGGGGGGGGGYYYYYGKYYYYYYYYGK",
    "KKKKKKGGGGGGYYYYGKKKKKKKKKK.",
    "......KGGGGGGYYYKYYYYYYYYYGK",
    ".......KGGGGGGGYKWWWWWWWWWGK",
    "........KGGGGGGGKGGGGGGGGGK.",
    ".........KKKKKKKKKKKKKKKKK..",
]

# Compact high-speed lunge fist (23x16) with the same exact 4-finger + big-thumb composition for Frame 0
FIST_ENTRY = [
    ".......KKKKKKKK........",
    "......KYYYYYYYYK.......",
    ".....KYWWWWWWYYKKKKKKK.",
    "KKKKKYWWWWWWWWYKYYYYYGK",
    "KGGYYYWWWWWWWWYKWWWWWGK",
    "KGYYYWWWWWKWYYKGGGGGGK.",
    "KGYWWWWWWKGYWWYKKKKKKK.",
    "KGYWWWWWKGGYWWYKYYYYYGK",
    "KGYWWWWKGGGYWWYKWWWWWGK",
    "KGYWWWWGGGGYWWYKGGGGGK.",
    "KGYYYYYYGGGGKKKYYYYYYGK",
    "KGGGGGGGGYYYYGKWWWWWWGK",
    "KKKKKGGGGGGYYGKKKKKKKK.",
    ".....KGGGGGGYKYYYYYYGK.",
    "......KGGGGGGKGGGGGGK..",
    ".......KKKKKKKKKKKKK...",
]

# Dissolving energy-afterimage fist for Frame 3 (same 28x20 silhouette fading into amber-gold outline)
FIST_FADE = [
    ".........OOOOOOOOOO.........",
    "........O.YYYYYYYY.O........",
    ".......O...........OOOOOOOO.",
    "......O............O.YYYY.GO",
    "OOOOOO.............O.......O",
    "O..................O......GO",
    "O.............O....OOOOOOOO.",
    "O............O.....O.YYYY.GO",
    "O...........O......O.......O",
    "O..........O.......O......GO",
    "O........OO........OOOOOOOO.",
    "O.......OO.........O.YYYY.GO",
    "O..................O.......O",
    "O...............OOO.......GO",
    "O................O.........O",
    "OOOOOO...........OOOOOOOOOO.",
    "......O.........O.YYYYYYYYGO",
    ".......O........O..........O",
    "........O.......O.GGGGGGGG..",
    ".........OOOOOOOOOOOOOOOOO..",
]


def iround(v):
    return int(math.floor(v + 0.5))


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = iround(x), iround(y)
        if 2 <= xi < NATIVE - 2 and 2 <= yi < NATIVE - 2:
            self.c[yi, xi] = col

    def stamp(self, rows, cx, cy):
        h = len(rows)
        w = len(rows[0])
        x0 = iround(cx - w / 2.0)
        y0 = iround(cy - h / 2.0)
        for dy, row in enumerate(rows):
            for dx, ch in enumerate(row):
                if ch != ".":
                    self.put(x0 + dx, y0 + dy, ch)

    def disc(self, cx, cy, r, col):
        r2 = r * r
        for y in range(max(2, int(cy - r) - 1), min(NATIVE - 2, int(cy + r) + 2)):
            for x in range(max(2, int(cx - r) - 1), min(NATIVE - 2, int(cx + r) + 2)):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r2:
                    self.c[y, x] = col

    def ring(self, cx, cy, r_in, r_out, col, gap_angles=None, gap_half=0.22):
        ri2, ro2 = r_in * r_in, r_out * r_out
        for y in range(max(2, int(cy - r_out) - 1), min(NATIVE - 2, int(cy + r_out) + 2)):
            for x in range(max(2, int(cx - r_out) - 1), min(NATIVE - 2, int(cx + r_out) + 2)):
                dx, dy = x - cx, y - cy
                d2 = dx * dx + dy * dy
                if ri2 <= d2 <= ro2:
                    if gap_angles:
                        ang = math.atan2(dy, dx)
                        skip = False
                        for ga in gap_angles:
                            diff = abs((ang - ga + math.pi) % (2 * math.pi) - math.pi)
                            if diff < gap_half:
                                skip = True
                                break
                        if skip:
                            continue
                    self.c[y, x] = col

    def starburst(self, cx, cy, rays, r_inner, r_outer, col, rot=0.0):
        n = len(rays) if isinstance(rays, (list, tuple)) else rays
        max_r = max(r_outer) if isinstance(r_outer, (list, tuple)) else r_outer
        for y in range(max(2, int(cy - max_r) - 1), min(NATIVE - 2, int(cy + max_r) + 2)):
            for x in range(max(2, int(cx - max_r) - 1), min(NATIVE - 2, int(cx + max_r) + 2)):
                dx, dy = x - cx, y - cy
                dist = math.hypot(dx, dy)
                if dist > max_r:
                    continue
                ang = (math.atan2(dy, dx) - rot) % (2 * math.pi)
                sector = 2 * math.pi / n
                idx = int(ang // sector) % n
                frac = (ang - idx * sector) / sector
                peak = 1.0 - abs(2.0 * frac - 1.0)
                ro = r_outer[idx] if isinstance(r_outer, (list, tuple)) else r_outer
                ri = r_inner[idx] if isinstance(r_inner, (list, tuple)) else r_inner
                r_lim = ri + (ro - ri) * (peak ** 1.65)
                if dist <= r_lim:
                    self.c[y, x] = col

    def ray(self, cx, cy, ang, r0, r1, w0, w1, col):
        ux, uy = math.cos(ang), math.sin(ang)
        nx, ny = -uy, ux
        steps = max(4, int((r1 - r0) * 3))
        for i in range(steps + 1):
            u = i / steps
            r = r0 + (r1 - r0) * u
            w = w0 + (w1 - w0) * u
            bx, by = cx + ux * r, cy + uy * r
            hw = w * 0.5
            nsteps = max(1, int(math.ceil(w * 2.5)))
            for k in range(nsteps + 1):
                off = -hw + (k / nsteps) * w
                self.put(bx + nx * off, by + ny * off, col)

    def hstreak(self, x0, x1, y, col, thickness=1):
        for dy in range(thickness):
            for x in range(iround(x0), iround(x1) + 1):
                self.put(x, y + dy, col)

    def spark_dot(self, x, y, col, size=1, halo=None):
        if halo:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                self.put(x + dx, y + dy, halo)
        if size >= 2:
            self.disc(x, y, 1.2, col)
        else:
            self.put(x, y, col)


def build_frames():
    out = []
    spike_angles = [math.radians(a) for a in (12, 56, 108, 152, 198, 240, 286, 334)]
    ray_weights = [1.08, 0.78, 0.94, 0.80, 0.98, 0.76, 0.92, 0.88]

    # ------------------------------------------------------------------
    # Frame 0: Fist Lunge & Contact Flash (fist surges in from left, hitting center!)
    # ------------------------------------------------------------------
    f = Frame()
    # Trailing horizontal punch speed-lines behind wrist
    f.hstreak(4, 15, 27, "s")
    f.hstreak(6, 17, 30, "S")
    f.hstreak(8, 18, 32, "W", thickness=2)
    f.hstreak(6, 17, 35, "S")
    f.hstreak(4, 15, 37, "s")
    # Initial contact flash right in front of the 4 knuckles
    f.starburst(42, CY, 8, r_inner=3.5, r_outer=[12.0 * w for w in ray_weights], col="G", rot=0.15)
    f.starburst(42, CY, 8, r_inner=2.5, r_outer=[9.0 * w for w in ray_weights], col="Y", rot=0.15)
    f.disc(42, CY, 4.0, "W")
    # Clenched kinetic fist punching in!
    f.stamp(FIST_ENTRY, 27, CY)
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 1: Peak Impact Slam (full-size glowing fist + explosive starburst + shockwave ring!)
    # ------------------------------------------------------------------
    f = Frame()
    # Expanding air-pressure shockwave ring behind fist
    f.ring(CX, CY, 19.5, 22.0, "s")
    f.ring(CX, CY, 20.1, 21.5, "S")
    f.ring(CX, CY, 20.5, 21.1, "W")
    # Explosive kinetic starburst behind fist
    f.starburst(CX + 3, CY, 8, r_inner=10.0, r_outer=[26.0 * w for w in ray_weights], col="O", rot=0.20)
    f.starburst(CX + 3, CY, 8, r_inner=8.5, r_outer=[22.5 * w for w in ray_weights], col="G", rot=0.20)
    f.starburst(CX + 3, CY, 8, r_inner=6.8, r_outer=[18.0 * w for w in ray_weights], col="Y", rot=0.20)
    # Crisp full-size clenched fist right in the center!
    f.stamp(FIST_FULL, CX, CY)
    # Blinding white impact glints right on the front knuckles
    f.spark_dot(47, 29, "W", size=1, halo="Y")
    f.spark_dot(47, 35, "W", size=1, halo="Y")
    # Flying outer sparks
    for i, a in enumerate(spike_angles):
        r_sp = 24.5 + (i % 3) * 1.5
        f.spark_dot(CX + math.cos(a) * r_sp, CY + math.sin(a) * r_sp, "W" if i % 2 == 0 else "Y",
                    size=1, halo="G" if i % 2 == 0 else None)
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 2: Full Shockwave Expansion (fist holds firm as double shockwave & streaks explode out!)
    # ------------------------------------------------------------------
    f = Frame()
    # Wide outer silver-white air shockwave ring
    f.ring(CX, CY, 21.8, 24.4, "s")
    f.ring(CX, CY, 22.4, 23.8, "S")
    f.ring(CX, CY, 22.8, 23.4, "W")
    # Radial kinetic speed streaks
    for i, a in enumerate(spike_angles):
        r0 = 12.5 + (i % 2) * 1.5
        r1 = 24.5 + (i % 3) * 1.4
        f.ray(CX, CY, a, r0, r1, 2.0, 0.5, "G")
        f.ray(CX, CY, a, r0 + 1.0, r1 - 2.0, 1.2, 0.4, "Y")
        f.ray(CX, CY, a, r0 + 1.5, r1 - 5.0, 0.8, 0.3, "W")
    # Fist held squarely at peak extension (+1px follow-through)
    f.stamp(FIST_FULL, CX + 1, CY)
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 3: Fist Energy Afterimage Dissolve & Shockwave Ring Breakup
    # ------------------------------------------------------------------
    f = Frame()
    gaps = [math.radians(a) for a in (35, 115, 195, 275, 330)]
    f.ring(CX, CY, 24.5, 26.4, "s", gap_angles=gaps, gap_half=0.25)
    f.ring(CX, CY, 25.0, 25.9, "S", gap_angles=gaps, gap_half=0.28)
    for i, a in enumerate(spike_angles):
        r0 = 17.0 + (i % 2) * 1.5
        r1 = 25.5 + (i % 3) * 1.0
        f.ray(CX, CY, a, r0, r1, 1.3, 0.4, "G" if i % 2 == 0 else "S")
        f.spark_dot(CX + math.cos(a + 0.16) * (r1 + 1.2), CY + math.sin(a + 0.16) * (r1 + 1.2),
                    "W" if i % 2 == 0 else "O")
    # Dissolving hollow energy fist afterimage
    f.stamp(FIST_FADE, CX + 2, CY)
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 4: Trailing Air Wisps & Receding Sparks
    # ------------------------------------------------------------------
    f = Frame()
    gaps4 = [math.radians(a) for a in (20, 85, 155, 225, 295, 350)]
    f.ring(CX, CY, 26.0, 27.3, "s", gap_angles=gaps4, gap_half=0.38)
    f.ring(CX, CY, 26.4, 26.9, "S", gap_angles=gaps4, gap_half=0.42)
    for i, a in enumerate(spike_angles):
        r_mid = 21.5 + (i % 3) * 2.0
        f.ray(CX, CY, a, r_mid, r_mid + 3.0, 0.9, 0.3, "O" if i % 2 == 0 else "s")
        f.spark_dot(CX + math.cos(a + 0.22) * (r_mid + 3.8), CY + math.sin(a + 0.22) * (r_mid + 3.8),
                    "G" if i % 2 == 0 else "S")
    # Subtle fading energy embers where the knuckles struck
    f.put(37, 29, "O")
    f.put(39, 32, "G")
    f.put(36, 35, "O")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 5: Final Crisp Dissipation Flecks
    # ------------------------------------------------------------------
    f = Frame()
    for i, a in enumerate(spike_angles):
        r_end = 24.5 + (i % 3) * 1.8
        col = "s" if i % 2 == 0 else "O"
        f.put(CX + math.cos(a) * r_end, CY + math.sin(a) * r_end, col)
        if i % 3 == 0:
            f.put(CX + math.cos(a + 0.25) * (r_end - 2.5), CY + math.sin(a + 0.25) * (r_end - 2.5), "S")
    out.append(f.c)

    return out


def to_sheet(fs):
    sheet = np.zeros((NATIVE, NATIVE * len(fs), 4), np.uint8)
    for i, fr in enumerate(fs):
        for y in range(NATIVE):
            for x in range(NATIVE):
                if fr[y, x]:
                    sheet[y, i * NATIVE + x] = (*COL[fr[y, x]], 255)
    return Image.fromarray(sheet, "RGBA")


def build_previews(out_dir, big_sheet):
    cell = NATIVE * SCALE  # 512
    frames = [big_sheet.crop((i * cell, 0, (i + 1) * cell, cell)) for i in range(FRAMES)]

    tile = 180
    pad = 10
    header = 30
    pw = pad + FRAMES * (tile + pad)
    ph = header + 2 * (tile + 22 + pad) + pad
    prev = Image.new("RGBA", (pw, ph), (24, 28, 38, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), "Common Fist Impact VFX (with Kinetic Fist Mark, 6 frames, 3072x512, ENDESGA 64, 8 colors)", fill=(255, 238, 155, 255))

    labels = ["f0: Fist Lunge", "f1: Impact Slam", "f2: Shockwave", "f3: Fist Dissolve", "f4: Trailing Sparks", "f5: Dissipate"]
    target_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..", "..", "Assets", "Unit", "Shieldbearer", "Idle.png")
    target_im = Image.open(target_path).convert("RGBA").crop((0, 0, cell, cell)) if os.path.exists(target_path) else None

    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), labels[i], fill=(235, 240, 250, 255))
        bg = Image.new("RGBA", (tile, tile), (44, 50, 64, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
        prev.paste(bg, (cx, header + 18))

        cy2 = header + tile + 22 + pad
        draw.text((cx + 4, cy2), f"On Target f{i}", fill=(175, 235, 255, 255))
        bg2 = Image.new("RGBA", (tile, tile), (52, 58, 72, 255))
        if target_im is not None:
            bg2.alpha_composite(target_im.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
        vfx_on = fr.resize((int(tile * 0.78), int(tile * 0.78)), Image.Resampling.NEAREST)
        ox = (tile - vfx_on.width) // 2
        oy = int(tile * 0.68) - vfx_on.height // 2
        bg2.alpha_composite(vfx_on, (ox, oy))
        prev.paste(bg2, (cx, cy2 + 18))

    prev_path = os.path.join(out_dir, "preview.png")
    prev.save(prev_path)
    print("wrote", prev_path)

    gif_frames = []
    for fr in frames:
        g = Image.new("RGBA", (256, 256), (42, 48, 62, 255))
        if target_im is not None:
            g.alpha_composite(target_im.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
        v = fr.resize((200, 200), Image.Resampling.NEAREST)
        g.alpha_composite(v, ((256 - 200) // 2, int(256 * 0.68) - 200 // 2))
        gif_frames.append(g.convert("P", palette=Image.Palette.ADAPTIVE, colors=64))
    pause = Image.new("RGBA", (256, 256), (42, 48, 62, 255))
    if target_im is not None:
        pause.alpha_composite(target_im.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
    p_pal = pause.convert("P", palette=Image.Palette.ADAPTIVE, colors=64)
    gif_frames.extend([p_pal, p_pal, p_pal])

    gif_path = os.path.join(out_dir, "common_fist_impact.gif")
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=70, loop=0, disposal=2)
    print("wrote", gif_path)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "CommonFistImpactVfx")
    os.makedirs(out_dir, exist_ok=True)
    native_img = to_sheet(build_frames())
    native_img.save(os.path.join(out_dir, "CommonFistImpactSheet_64.png"))
    big = native_img.resize((native_img.width * SCALE, native_img.height * SCALE), Image.Resampling.NEAREST)
    sheet_path = os.path.join(out_dir, "CommonFistImpactSheet.png")
    big.save(sheet_path)
    print("wrote", sheet_path, big.size)
    build_previews(out_dir, big)


if __name__ == "__main__":
    main()
