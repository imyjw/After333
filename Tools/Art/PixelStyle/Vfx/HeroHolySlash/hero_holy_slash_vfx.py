#!/usr/bin/env python3
"""Hero Exclusive Holy Slash VFX (용사 전용 하얀색·노란색 화려한 검기 VFX) in After333 pixel style.

Upgrades the common WhiteDiagonalSlash (3072x512, 6 frames, 64x64 native x8) into a
dazzling heroic white-and-golden-yellow sacred slash featuring:
- Wide, razor-sharp primary diagonal crescent (top-right -> bottom-left) with pure white core & golden aura
- Graceful secondary parallel golden-white echo ribbon
- Radiant 4-point holy star flare cleaving the center on peak impact frames
- Cascading golden-white diamond twinkles & trailing starlight flecks
ENDESGA 64 colours (6 colors), binary alpha (0/255), passes `after333_pixel_style.py check --vfx`.

  py Tools/Art/PixelStyle/Vfx/HeroHolySlash/hero_holy_slash_vfx.py [out_dir]

Default out_dir: TempBuild/HeroHolySlashVfx. Never writes into Assets/.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

NATIVE, SCALE, FRAMES = 64, 8, 6

# Strictly ENDESGA 64 — radiant white & golden-yellow heroic slash palette (6 colors)
COL = {
    "W": (0xff, 0xff, 0xff),   # blinding pure white core & star center
    "P": (0xf9, 0xe6, 0xcf),   # luminous warm white-cream inner glow
    "Y": (0xff, 0xeb, 0x57),   # dazzling bright golden-yellow aura
    "G": (0xff, 0xc8, 0x25),   # rich heroic gold slash ribbon
    "O": (0xff, 0xa2, 0x14),   # warm amber-gold trailing spark edge
    "S": (0xc7, 0xcf, 0xdd),   # crisp white-silver outer shimmer
}

# Primary diagonal slash curve (top-right -> bottom-left, matching WhiteDiagonalSlash direction!)
P0 = (55.0, 9.0)
P1 = (26.0, 26.0)
P2 = (9.0, 55.0)

# Secondary echo ribbon slightly behind/upper-left of main crescent
E0 = (51.0, 6.0)
E1 = (19.0, 19.0)
E2 = (6.0, 49.0)


def iround(v):
    return int(math.floor(v + 0.5))


def bezier(t, p0, p1, p2):
    u = 1.0 - t
    x = u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0]
    y = u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]
    return x, y


def bezier_normal(t, p0, p1, p2):
    dx = 2 * (1 - t) * (p1[0] - p0[0]) + 2 * t * (p2[0] - p1[0])
    dy = 2 * (1 - t) * (p1[1] - p0[1]) + 2 * t * (p2[1] - p1[1])
    length = math.hypot(dx, dy) or 1.0
    return -dy / length, dx / length


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = iround(x), iround(y)
        if 2 <= xi < NATIVE - 2 and 2 <= yi < NATIVE - 2:
            self.c[yi, xi] = col

    def draw_arc(self, t0, t1, max_w, layers, p0=P0, p1=P1, p2=P2, peak_pos=0.58, front_bias=-0.28, steps=160):
        """Draw multi-layered tapered crescent along bezier[t0..t1].
        layers: list of (width_scale, col) painted back-to-front (outer -> core).
        """
        for width_scale, col in layers:
            if not col:
                continue
            for i in range(steps + 1):
                u = i / steps
                t = t0 + (t1 - t0) * u
                if u <= peak_pos:
                    env = math.sin((u / max(1e-6, peak_pos)) * math.pi * 0.5) ** 1.1
                else:
                    env = math.sin(((1.0 - u) / max(1e-6, 1.0 - peak_pos)) * math.pi * 0.5) ** 1.35
                w = max_w * env * width_scale
                if w < 0.25:
                    continue
                bx, by = bezier(t, p0, p1, p2)
                nx, ny = bezier_normal(t, p0, p1, p2)
                front = front_bias * max_w * env
                samples = max(1, int(math.ceil(w * 3.0)))
                for k in range(samples + 1):
                    off = front + (k / samples) * w
                    self.put(bx + nx * off, by + ny * off, col)

    def star4(self, cx, cy, arm_len, core_col="W", mid_col="Y", tip_col="G", diag_len=0):
        """Crisp radiant 4-point pixel star (optional small diagonal rays)."""
        # Diagonal subtle glint rays
        for d in range(1, diag_len + 1):
            c = mid_col if d == 1 else tip_col
            for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                self.put(cx + sx * d, cy + sy * d, c)
        # Cardinal arms
        for d in range(1, arm_len + 1):
            if d <= max(1, arm_len // 3):
                c = core_col
            elif d <= max(2, (2 * arm_len) // 3):
                c = mid_col
            else:
                c = tip_col
            for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                self.put(cx + dx, cy + dy, c)
        # Center core
        self.put(cx, cy, core_col)
        if arm_len >= 5:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                self.put(cx + dx, cy + dy, core_col)

    def twinkle(self, x, y, col="W", halo=None):
        if halo:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                self.put(x + dx, y + dy, halo)
        self.put(x, y, col)


def build_frames():
    out = []

    # ------------------------------------------------------------------
    # Frame 0: Blazing Golden-White Entry Streak from Top-Right
    # ------------------------------------------------------------------
    f = Frame()
    f.draw_arc(
        0.00, 0.46, max_w=4.8, peak_pos=0.72,
        layers=[(1.00, "G"), (0.80, "Y"), (0.55, "W")],
    )
    f.draw_arc(
        0.02, 0.34, max_w=2.0, peak_pos=0.65, p0=E0, p1=E1, p2=E2,
        layers=[(1.00, "O"), (0.62, "Y")],
    )
    f.star4(49, 13, arm_len=4, core_col="W", mid_col="Y", tip_col="G")
    f.twinkle(41, 17, "W", "Y")
    f.twinkle(53, 18, "Y")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 1: High-Speed Sweep Across Center + Twin Golden Ribbon + Flare Ignition
    # ------------------------------------------------------------------
    f = Frame()
    # Secondary golden echo ribbon sweeping parallel behind
    f.draw_arc(
        0.02, 0.72, max_w=3.2, peak_pos=0.66, p0=E0, p1=E1, p2=E2,
        layers=[(1.00, "O"), (0.76, "G"), (0.48, "Y")],
    )
    # Primary bold heroic white-and-yellow crescent
    f.draw_arc(
        0.02, 0.84, max_w=8.4, peak_pos=0.66,
        layers=[(1.00, "O"), (0.88, "G"), (0.72, "Y"), (0.48, "W")],
    )
    # Center star flare igniting as blade cleaves through (31, 31)
    f.star4(30, 30, arm_len=6, core_col="W", mid_col="Y", tip_col="G", diag_len=2)
    f.star4(45, 14, arm_len=3, core_col="W", mid_col="Y", tip_col="G")
    f.twinkle(21, 39, "W", "Y")
    f.twinkle(38, 13, "Y")
    f.twinkle(26, 20, "W")
    f.twinkle(44, 24, "G")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 2: PEAK HEROIC HOLY SLASH (Dazzling Double Crescent + Center Starburst + Spark Shower!)
    # ------------------------------------------------------------------
    f = Frame()
    # Secondary sweeping golden-white echo ribbon
    f.draw_arc(
        0.06, 0.96, max_w=4.0, peak_pos=0.56, p0=E0, p1=E1, p2=E2,
        layers=[(1.00, "O"), (0.78, "G"), (0.55, "Y"), (0.32, "W")],
    )
    # Primary massive radiant white-and-yellow sacred crescent
    f.draw_arc(
        0.04, 1.00, max_w=10.6, peak_pos=0.56,
        layers=[(1.00, "O"), (0.90, "G"), (0.76, "Y"), (0.58, "P"), (0.46, "W")],
    )
    # Dazzling 4-point holy cross-star right on the slash cleavage center!
    f.star4(29, 29, arm_len=9, core_col="W", mid_col="Y", tip_col="G", diag_len=3)
    # Secondary gleaming diamond stars along the diagonal wake
    f.star4(46, 15, arm_len=4, core_col="W", mid_col="Y", tip_col="G")
    f.star4(15, 47, arm_len=4, core_col="W", mid_col="Y", tip_col="G")
    f.twinkle(36, 15, "W", "Y")
    f.twinkle(20, 26, "W", "G")
    f.twinkle(39, 34, "Y", "O")
    f.twinkle(24, 45, "W", "Y")
    f.twinkle(49, 24, "Y")
    f.twinkle(12, 37, "G")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 3: Razor-Sharp White-Gold Scar + Expanding Starlight Twinkles
    # ------------------------------------------------------------------
    f = Frame()
    f.draw_arc(
        0.22, 0.92, max_w=2.3, peak_pos=0.50, p0=E0, p1=E1, p2=E2,
        layers=[(1.00, "O"), (0.65, "Y")],
    )
    f.draw_arc(
        0.16, 1.00, max_w=6.2, peak_pos=0.52,
        layers=[(1.00, "O"), (0.82, "G"), (0.62, "Y"), (0.38, "W")],
    )
    f.star4(26, 33, arm_len=5, core_col="W", mid_col="Y", tip_col="G", diag_len=1)
    f.star4(43, 18, arm_len=3, core_col="W", mid_col="Y", tip_col="O")
    f.star4(15, 48, arm_len=3, core_col="W", mid_col="Y", tip_col="G")
    f.twinkle(34, 18, "Y", "O")
    f.twinkle(18, 29, "W", "Y")
    f.twinkle(37, 36, "G")
    f.twinkle(22, 49, "Y")
    f.twinkle(48, 27, "O")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 4: Breaking Golden-White Light Slivers & Dancing Holy Stars
    # ------------------------------------------------------------------
    f = Frame()
    f.draw_arc(
        0.26, 0.56, max_w=2.8, peak_pos=0.50,
        layers=[(1.00, "O"), (0.72, "G"), (0.45, "Y")],
    )
    f.draw_arc(
        0.60, 0.98, max_w=3.2, peak_pos=0.52,
        layers=[(1.00, "G"), (0.72, "Y"), (0.42, "W")],
    )
    f.draw_arc(
        0.48, 0.78, max_w=1.4, peak_pos=0.50, p0=E0, p1=E1, p2=E2,
        layers=[(1.00, "O"), (0.55, "Y")],
    )
    f.star4(38, 22, arm_len=3, core_col="W", mid_col="Y", tip_col="O")
    f.star4(22, 39, arm_len=3, core_col="W", mid_col="Y", tip_col="G")
    f.twinkle(46, 15, "Y")
    f.twinkle(13, 51, "W", "G")
    f.twinkle(31, 27, "W")
    f.twinkle(27, 45, "O")
    f.twinkle(17, 32, "Y")
    out.append(f.c)

    # ------------------------------------------------------------------
    # Frame 5: Graceful Dissipating Starlight Flecks
    # ------------------------------------------------------------------
    f = Frame()
    f.draw_arc(0.42, 0.58, max_w=1.3, peak_pos=0.50, layers=[(1.00, "O"), (0.55, "Y")])
    f.draw_arc(0.74, 0.94, max_w=1.5, peak_pos=0.50, layers=[(1.00, "G"), (0.55, "W")])
    f.twinkle(39, 20, "Y")
    f.twinkle(25, 36, "W", "Y")
    f.twinkle(16, 47, "G")
    f.twinkle(11, 53, "O")
    f.twinkle(44, 16, "S")
    f.twinkle(29, 28, "Y")
    f.twinkle(19, 34, "O")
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

    root = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..", ".."))
    common_slash_path = os.path.join(root, "Assets", "Project333", "Resources", "Project333", "Presentation", "Common", "WhiteDiagonalSlashSheet.png")
    common_im = Image.open(common_slash_path).convert("RGBA") if os.path.exists(common_slash_path) else None
    target_path = os.path.join(root, "Assets", "Unit", "Shieldbearer", "Idle.png")
    target_im = Image.open(target_path).convert("RGBA").crop((0, 0, cell, cell)) if os.path.exists(target_path) else None

    tile = 180
    pad = 10
    header = 30
    rows = 3 if common_im is not None else 2
    pw = pad + FRAMES * (tile + pad)
    ph = header + rows * (tile + 22 + pad) + pad
    prev = Image.new("RGBA", (pw, ph), (22, 26, 36, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), "Hero Holy Slash VFX (White & Golden-Yellow Upgrade, 6 frames, 3072x512, ENDESGA 64, 6 colors)", fill=(255, 240, 145, 255))

    labels = ["f0: Entry Streak", "f1: Twin Sweep", "f2: Peak Holy Slash", "f3: Radiant Scar", "f4: Golden Slivers", "f5: Starlight Fade"]
    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        # Row 1: New Hero Holy Slash on dark slate
        draw.text((cx + 4, header), f"NEW {labels[i]}", fill=(255, 240, 150, 255))
        bg = Image.new("RGBA", (tile, tile), (38, 44, 58, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
        prev.paste(bg, (cx, header + 18))

        # Row 2: Overlaid on target
        cy2 = header + (tile + 22 + pad)
        draw.text((cx + 4, cy2), f"On Target f{i}", fill=(175, 238, 255, 255))
        bg2 = Image.new("RGBA", (tile, tile), (46, 52, 66, 255))
        if target_im is not None:
            bg2.alpha_composite(target_im.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
        v = fr.resize((int(tile * 0.78), int(tile * 0.78)), Image.Resampling.NEAREST)
        bg2.alpha_composite(v, ((tile - v.width) // 2, int(tile * 0.66) - v.height // 2))
        prev.paste(bg2, (cx, cy2 + 18))

        # Row 3: Original Common WhiteDiagonalSlash for direct comparison
        if common_im is not None:
            cy3 = header + 2 * (tile + 22 + pad)
            draw.text((cx + 4, cy3), f"ORIG Common f{i}", fill=(195, 202, 216, 255))
            bg3 = Image.new("RGBA", (tile, tile), (38, 44, 58, 255))
            cfr = common_im.crop((i * cell, 0, (i + 1) * cell, cell))
            bg3.alpha_composite(cfr.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
            prev.paste(bg3, (cx, cy3 + 18))

    prev_path = os.path.join(out_dir, "preview.png")
    prev.save(prev_path)
    print("wrote", prev_path)

    # Animated GIF on target
    gif_frames = []
    for fr in frames:
        g = Image.new("RGBA", (256, 256), (38, 44, 58, 255))
        if target_im is not None:
            g.alpha_composite(target_im.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
        v = fr.resize((200, 200), Image.Resampling.NEAREST)
        g.alpha_composite(v, ((256 - 200) // 2, int(256 * 0.66) - 200 // 2))
        gif_frames.append(g.convert("P", palette=Image.Palette.ADAPTIVE, colors=64))
    pause = Image.new("RGBA", (256, 256), (38, 44, 58, 255))
    if target_im is not None:
        pause.alpha_composite(target_im.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
    p_pal = pause.convert("P", palette=Image.Palette.ADAPTIVE, colors=64)
    gif_frames.extend([p_pal, p_pal, p_pal])

    gif_path = os.path.join(out_dir, "hero_holy_slash.gif")
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=65, loop=0, disposal=2)
    print("wrote", gif_path)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "HeroHolySlashVfx")
    os.makedirs(out_dir, exist_ok=True)
    native_img = to_sheet(build_frames())
    native_img.save(os.path.join(out_dir, "HeroHolySlashSheet_64.png"))
    big = native_img.resize((native_img.width * SCALE, native_img.height * SCALE), Image.Resampling.NEAREST)
    sheet_path = os.path.join(out_dir, "HeroHolySlashSheet.png")
    big.save(sheet_path)
    print("wrote", sheet_path, big.size)
    build_previews(out_dir, big)


if __name__ == "__main__":
    main()
