#!/usr/bin/env python3
"""천살성(KillingStar) 버서커 부여 전용 VFX 8컷 시트 생성기.

KillingStarSheet.png (8프레임, 512x512 셀 => 4096x512, 네이티브 64x64 x8):
- 카드 일러스트(CardArtwork/KillingStar.png)의 검붉은 혈기·살기 오러와 천살성(붉은 별) 모티브 반영:
  - 0컷: 유닛 머리 위에 붉은 천살성(4각/8각 별) 점등 + 발밑 암적색 살기 집결
  - 1컷: 천살성이 붉은 빛기둥을 그리며 유닛 중심을 향해 수직 강하
  - 2컷: 유닛 중심에서 선명한 8각 붉은 별 폭발 + 바닥 혈기 충격파 확산
  - 3~4컷: 일러스트와 같은 검붉은 S자 혈기 화염 오러가 유닛 좌우를 감싸며 하늘로 폭주
  - 5~6컷: 혈기 화염이 유닛 몸 안으로 휘감겨 스며들며 버서커 각성 완료
  - 7컷: 붉은 불티와 잔광이 흩어지며 깔끔하게 소멸

규격: ENDESGA 64 암적·혈기 9색, 알파 0/255, 최근접 보간 8배(균일 8x8 블록), 외곽선 없음(에너지/오러 VFX).

사용:
  py Tools/Art/PixelStyle/Vfx/KillingStar/killing_star_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/KillingStarVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'KillingStarVfx')

CELL = 512
SCALE = 8
N = CELL // SCALE  # 64x64 native grid
FRAMES = 8

# Strictly ENDESGA 64 blood-crimson & dark-shadow killing-star palette (9 colors)
WHITE    = (0xff, 0xff, 0xff)  # blinding star core flash
PINK     = (0xf6, 0x81, 0x87)  # hot scarlet-pink inner glint
CORAL    = (0xf5, 0x55, 0x5d)  # bright blazing scarlet
NEON     = (0xff, 0x00, 0x40)  # vivid killing-star crimson-magenta
CRIMSON  = (0xea, 0x32, 0x3c)  # intense berserker crimson flame
BLOOD    = (0xc4, 0x24, 0x30)  # rich blood-red swirling aura
DARK_RED = (0x89, 0x1e, 0x2b)  # deep murderous shadow-red
MAROON   = (0x57, 0x1c, 0x27)  # dark demonic mist rim
VOID     = (0x1c, 0x12, 0x1c)  # obsidian-plum shadow tendril

ORDER = [WHITE, PINK, CORAL, NEON, CRIMSON, BLOOD, DARK_RED, MAROON, VOID]
RANK = {c: i for i, c in enumerate(ORDER)}


def put(px, x, y, col, overwrite=False):
    if 1 <= x < N - 1 and 1 <= y < N - 1:
        if overwrite or (x, y) not in px or RANK[col] < RANK[px[(x, y)]]:
            px[(x, y)] = col


def ramp_flame(r):
    if r < 0.18:
        return PINK
    if r < 0.34:
        return CORAL
    if r < 0.52:
        return CRIMSON
    if r < 0.72:
        return BLOOD
    if r < 0.88:
        return DARK_RED
    return MAROON


def draw_killing_star(px, cx, cy, arm_len, diag_len, core_r, phase=0.0):
    """Draw a sharp 8-point crimson Killing Star (천살성) with blinding white/pink core."""
    # Outer dark-red/crimson halo
    for y in range(max(1, int(cy - arm_len - 2)), min(N - 1, int(cy + arm_len + 3))):
        for x in range(max(1, int(cx - arm_len - 2)), min(N - 1, int(cx + arm_len + 3))):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            d = math.hypot(dx, dy)
            if d <= core_r + 1.5:
                if d <= core_r * 0.45:
                    put(px, x, y, WHITE)
                elif d <= core_r * 0.80:
                    put(px, x, y, PINK)
                elif d <= core_r * 1.15:
                    put(px, x, y, NEON)
                else:
                    put(px, x, y, BLOOD)

    # 4 cardinal razor rays
    for d in range(1, int(arm_len) + 1):
        t = d / max(1.0, arm_len)
        col = WHITE if t < 0.25 else (PINK if t < 0.45 else (NEON if t < 0.72 else CRIMSON))
        for sgn in (-1, 1):
            put(px, int(round(cx + sgn * d)), int(round(cy)), col)
            put(px, int(round(cx)), int(round(cy + sgn * d)), col)
            if t < 0.55:
                edge = CRIMSON if t < 0.30 else DARK_RED
                put(px, int(round(cx + sgn * d)), int(round(cy + 1)), edge)
                put(px, int(round(cx + sgn * d)), int(round(cy - 1)), edge)
                put(px, int(round(cx + 1)), int(round(cy + sgn * d)), edge)
                put(px, int(round(cx - 1)), int(round(cy + sgn * d)), edge)

    # 4 diagonal secondary rays
    for d in range(1, int(diag_len) + 1):
        t = d / max(1.0, diag_len)
        col = PINK if t < 0.30 else (CORAL if t < 0.55 else (CRIMSON if t < 0.80 else DARK_RED))
        for sx in (-1, 1):
            for sy in (-1, 1):
                put(px, int(round(cx + sx * d)), int(round(cy + sy * d)), col)


def draw_ground_ring(px, cx, cy, rx, ry, thickness, inner_col, outer_col):
    """Draw a perspective blood-aura ground ring around the unit's feet."""
    for y in range(max(1, int(cy - ry - 3)), min(N - 1, int(cy + ry + 4))):
        for x in range(max(1, int(cx - rx - 3)), min(N - 1, int(cx + rx + 4))):
            nx = (x + 0.5 - cx) / max(1.0, rx)
            ny = (y + 0.5 - cy) / max(1.0, ry)
            d = math.hypot(nx, ny)
            if abs(d - 1.0) <= thickness:
                t = abs(d - 1.0) / max(0.01, thickness)
                col = inner_col if t < 0.45 else outer_col
                put(px, x, y, col)


def draw_swirling_tendril(px, base_x, base_y, height, side, phase, width_scale=1.0, dark_shadow=True):
    """Draw S-curved swirling crimson-and-shadow demonic aura flame rising around the unit
    (inspired directly by CardArtwork/KillingStar.png)."""
    steps = max(8, int(height * 2.2))
    for i in range(steps + 1):
        t = i / float(steps)  # 0=bottom -> 1=flame tip
        # Sweeps outward at bottom, curls inward and whips up at top
        swirl = side * (6.5 * math.sin(t * math.pi * 1.35 + phase) + 4.5 * (1.0 - t))
        tx = base_x + swirl
        ty = base_y - t * height
        rad = (3.0 * width_scale) * ((1.0 - t) ** 0.65) + 0.55
        for oy in range(-int(rad) - 2, int(rad) + 3):
            for ox in range(-int(rad) - 2, int(rad) + 3):
                d = math.hypot(ox, oy)
                if d <= rad:
                    r = d / max(rad, 0.01)
                    # Hotter near base/core, darker crimson & void tips at outer edge
                    col = ramp_flame(min(0.99, r * 0.85 + t * 0.30))
                    put(px, int(round(tx + ox)), int(round(ty + oy)), col)
                elif dark_shadow and d <= rad + 1.05 and oy >= 0:
                    # Subtle dark shadow aura woven into the outer edge
                    put(px, int(round(tx + ox)), int(round(ty + oy)), VOID if t > 0.35 else MAROON)


def draw_embers(px, cx, cy, count, spread_x, spread_y, phase, seed_off=0):
    for k in range(count):
        ang = phase * 4.5 + (k + seed_off) * 2.39996
        dist = 0.38 + 0.62 * (((k * 29 + seed_off * 11) % 10) / 9.0)
        ex = int(round(cx + math.cos(ang) * spread_x * dist))
        ey = int(round(cy + math.sin(ang) * spread_y * dist - phase * 6.0))
        col = PINK if k % 5 == 0 else (CRIMSON if k % 2 == 0 else BLOOD)
        put(px, ex, ey, col)


def render_frame(fi):
    px = {}
    cx = 32.0
    ground_y = 54.0

    if fi == 0:
        # 0: Omen — Crimson Killing Star ignites overhead + dark blood ring gathers at feet
        draw_ground_ring(px, cx, ground_y, 12.0, 3.5, 0.24, BLOOD, VOID)
        draw_killing_star(px, cx, 13.0, arm_len=9.0, diag_len=5.0, core_r=3.0)
        draw_embers(px, cx, 42.0, 8, 14.0, 12.0, 0.1, seed_off=1)

    elif fi == 1:
        # 1: Star Descent — Razor crimson star-beam plunges straight down into the unit!
        draw_ground_ring(px, cx, ground_y, 16.0, 4.5, 0.26, CRIMSON, DARK_RED)
        # Vertical descending crimson star beam (y=6..42)
        for y in range(6, 44):
            t = (y - 6) / 38.0
            half = 1.6 + 2.2 * t
            for x in range(int(cx - half - 1), int(cx + half + 2)):
                dx = abs(x + 0.5 - cx)
                if dx <= half:
                    r = dx / max(half, 0.01)
                    col = WHITE if r < 0.22 else (PINK if r < 0.45 else (NEON if r < 0.72 else BLOOD))
                    put(px, x, y, col)
        draw_killing_star(px, cx, 32.0, arm_len=11.0, diag_len=6.0, core_r=3.6)
        draw_embers(px, cx, 34.0, 10, 15.0, 18.0, 0.25, seed_off=2)

    elif fi == 2:
        # 2: Impact & Awakening — Huge crimson 8-point star burst + ground shockwave + rising base flames
        draw_ground_ring(px, cx, ground_y, 22.0, 6.0, 0.24, CORAL, BLOOD)
        draw_ground_ring(px, cx, ground_y, 14.0, 3.8, 0.28, PINK, CRIMSON)
        draw_swirling_tendril(px, cx - 10, ground_y, 22.0, -1, 0.2, width_scale=0.95)
        draw_swirling_tendril(px, cx + 10, ground_y, 22.0, +1, 0.5, width_scale=0.95)
        draw_killing_star(px, cx, 33.0, arm_len=19.0, diag_len=11.0, core_r=5.2)
        draw_embers(px, cx, 34.0, 14, 21.0, 18.0, 0.4, seed_off=3)

    elif fi == 3:
        # 3: Berserker Aura Surge — Swirling crimson & shadow flames roar upward around the unit!
        draw_ground_ring(px, cx, ground_y, 24.0, 6.5, 0.22, CRIMSON, MAROON)
        draw_swirling_tendril(px, cx - 12, ground_y, 35.0, -1, 0.4, width_scale=1.25)
        draw_swirling_tendril(px, cx + 12, ground_y, 35.0, +1, 0.9, width_scale=1.25)
        draw_swirling_tendril(px, cx - 5,  ground_y + 1, 28.0, -1, 1.5, width_scale=0.90)
        draw_swirling_tendril(px, cx + 5,  ground_y + 1, 28.0, +1, 2.0, width_scale=0.90)
        # Overhead Killing Star sigil pulsing brightly
        draw_killing_star(px, cx, 16.0, arm_len=10.0, diag_len=5.5, core_r=3.2)
        draw_embers(px, cx, 32.0, 16, 22.0, 20.0, 0.6, seed_off=4)

    elif fi == 4:
        # 4: Peak Berserker Fury — Maximum blood-flame vortex + blazing star sigil
        draw_ground_ring(px, cx, ground_y, 25.0, 6.8, 0.20, CORAL, DARK_RED)
        draw_swirling_tendril(px, cx - 13, ground_y, 41.0, -1, 1.0, width_scale=1.35)
        draw_swirling_tendril(px, cx + 13, ground_y, 41.0, +1, 1.5, width_scale=1.35)
        draw_swirling_tendril(px, cx - 6,  ground_y, 34.0, -1, 2.2, width_scale=1.00)
        draw_swirling_tendril(px, cx + 6,  ground_y, 34.0, +1, 2.7, width_scale=1.00)
        draw_killing_star(px, cx, 14.0, arm_len=12.0, diag_len=6.5, core_r=3.8)
        draw_embers(px, cx, 30.0, 18, 24.0, 22.0, 0.85, seed_off=5)

    elif fi == 5:
        # 5: Sustained Crimson Flame — Flames curl tighter inward, infusing Berserker rage!
        draw_ground_ring(px, cx, ground_y, 20.0, 5.2, 0.18, CRIMSON, MAROON)
        draw_swirling_tendril(px, cx - 10, ground_y - 1, 36.0, -1, 1.7, width_scale=1.05)
        draw_swirling_tendril(px, cx + 10, ground_y - 1, 36.0, +1, 2.2, width_scale=1.05)
        draw_swirling_tendril(px, cx - 4,  ground_y - 2, 26.0, -1, 2.8, width_scale=0.75)
        draw_swirling_tendril(px, cx + 4,  ground_y - 2, 26.0, +1, 3.2, width_scale=0.75)
        draw_killing_star(px, cx, 15.0, arm_len=8.0, diag_len=4.0, core_r=2.5)
        draw_embers(px, cx, 28.0, 14, 22.0, 20.0, 1.1, seed_off=6)

    elif fi == 6:
        # 6: Aura Absorption — Thin rising crimson wisps & sparks
        draw_ground_ring(px, cx, ground_y, 15.0, 3.8, 0.14, BLOOD, VOID)
        draw_swirling_tendril(px, cx - 9, ground_y - 3, 28.0, -1, 2.4, width_scale=0.70)
        draw_swirling_tendril(px, cx + 9, ground_y - 3, 28.0, +1, 2.9, width_scale=0.70)
        draw_killing_star(px, cx, 16.0, arm_len=5.0, diag_len=2.5, core_r=1.6)
        draw_embers(px, cx, 26.0, 14, 20.0, 18.0, 1.35, seed_off=7)

    else:
        # 7: Final Glint — Remaining crimson embers & fading tiny star spark vanish cleanly
        draw_killing_star(px, cx, 16.0, arm_len=2.5, diag_len=1.0, core_r=0.9)
        draw_embers(px, cx, 26.0, 12, 18.0, 16.0, 1.65, seed_off=8)

    native = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    npx = native.load()
    for (x, y), col in px.items():
        npx[x, y] = col + (255,)
    return native.resize((CELL, CELL), Image.Resampling.NEAREST)


def verify_sheet(path):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    nf = w // CELL
    assert h == CELL and w == CELL * FRAMES
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad_blocks = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        if len(ys) > 0 and (xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1):
            border += 1
    status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border == 0) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad8x8={bad_blocks} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    # Load a sample unit (Hero or A-111) to show realistic in-battle overlay preview!
    sample_unit = None
    for rel in ('Hero/Idle.png', 'A-111/Idle.png'):
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            sample_unit = Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL))
            break

    # 1) 8-frame preview strip (top row: VFX alone, bottom row: overlaid on a unit!)
    tile = 192
    pad = 8
    header = 32
    rows = 2 if sample_unit is not None else 1
    pw = pad + FRAMES * (tile + pad)
    ph = header + rows * (tile + 20 + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (20, 18, 28, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'KillingStar (천살성) Berserker VFX (8f, 512x512 cell -> 4096x512, ENDESGA 64)', fill=(255, 145, 160, 255))

    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        # Row 0: VFX standalone
        y0 = header
        draw.text((cx + 4, y0), f'F{i}', fill=(245, 180, 190, 255))
        bg0 = Image.new('RGBA', (tile, tile), (34, 30, 44, 255))
        bg0.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
        prev.paste(bg0, (cx, y0 + 16))

        # Row 1: Overlaid on unit
        if sample_unit is not None:
            y1 = header + tile + 20 + pad
            draw.text((cx + 4, y1), f'F{i} on Unit', fill=(210, 215, 230, 255))
            bg1 = Image.new('RGBA', (tile, tile), (38, 42, 54, 255))
            bg1.alpha_composite(sample_unit.resize((tile, tile), Image.Resampling.NEAREST), (0, 0))
            vfx_scaled = fr.resize((int(tile * 0.72), int(tile * 0.72)), Image.Resampling.NEAREST)
            bg1.alpha_composite(vfx_scaled, ((tile - vfx_scaled.width) // 2, tile - vfx_scaled.height - 6))
            prev.paste(bg1, (cx, y1 + 16))

    prev_path = os.path.join(dst_dir, 'killing_star_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 2) Animated GIF (overlaid on unit + standalone side-by-side!)
    gif_frames = []
    for fr in frames:
        w_gif = 512 if sample_unit is not None else 256
        bg = Image.new('RGBA', (w_gif, 256), (34, 30, 44, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
        if sample_unit is not None:
            bg.paste((38, 42, 54, 255), (256, 0, 512, 256))
            bg.alpha_composite(sample_unit.resize((256, 256), Image.Resampling.NEAREST), (256, 0))
            vfx_s = fr.resize((184, 184), Image.Resampling.NEAREST)
            bg.alpha_composite(vfx_s, (256 + (256 - 184) // 2, 256 - 184 - 8))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'killing_star.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=95, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [render_frame(i) for i in range(FRAMES)]
    sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'KillingStarSheet.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    save_previews(dst_dir, frames)
    if not verify_sheet(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
