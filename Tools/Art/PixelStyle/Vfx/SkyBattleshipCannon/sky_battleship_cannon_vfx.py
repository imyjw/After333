#!/usr/bin/env python3
"""공중전함(SkyBattleship) 함포빔(야마토 플라즈마 캐논) VFX 스프라이트 시트 생성기.

SkyBattleship(Battlecruiser) Attack.png의 오렌지·골드·화이트 플라즈마 포구 색감과 100% 일치하는:
1) SkyBattleshipBeamSheet.png (2048x512, 4프레임 가로 시트):
   - 함포 포구에서 대상 소환물까지 이어지는 픽셀아트 플라즈마 빔 코어 (펄싱 에너지 마디·외곽 플라즈마 파동)
2) SkyBattleshipImpactSheet.png (3072x512, 6프레임 가로 시트):
   - 대상 소환물 명중 위치에서 터지는 황금-오렌지 야마토 플라즈마 폭발·충격파·불꽃 스파크

규격: 64x64 네이티브 x8 = 512x512 셀, ENDESGA 64 팔레트, 이진 알파(0/255).

사용:
  py Tools/Art/PixelStyle/Vfx/SkyBattleshipCannon/sky_battleship_cannon_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/SkyBattleshipVfx
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'SkyBattleshipVfx')

NATIVE = 64
SCALE = 8
CELL = 512
CX, CY = 32, 32

# Strictly ENDESGA 64 — exact match with Battlecruiser/SkyBattleship Yamato plasma colors
COL = {
    'W':  (0xff, 0xff, 0xff),  # blinding white plasma core
    'Y1': (0xff, 0xeb, 0x57),  # hot yellow plasma
    'Y2': (0xff, 0xc8, 0x25),  # rich golden plasma
    'O1': (0xff, 0xa2, 0x14),  # bright orange plasma
    'O2': (0xed, 0x76, 0x14),  # deep orange flame
    'O3': (0xff, 0x50, 0x00),  # fiery red-orange outer wave
    'R1': (0xea, 0x32, 0x3c),  # crimson blast rim
    'R2': (0x89, 0x1e, 0x2b),  # dark ember shadow
    'G1': (0x5d, 0x5d, 0x5d),  # hot smoke puff
    'G2': (0x3d, 0x3d, 0x3d),  # dark smoke shadow
}


def new_grid():
    return [[None for _ in range(NATIVE)] for _ in range(NATIVE)]


def pset(g, x, y, col, margin=2):
    ix, iy = int(round(x)), int(round(y))
    if margin <= ix < NATIVE - margin and margin <= iy < NATIVE - margin:
        g[iy][ix] = col


def fill_disc(g, cx, cy, r, col, margin=2):
    rr = int(math.ceil(r)) + 1
    for dy in range(-rr, rr + 1):
        for dx in range(-rr, rr + 1):
            if dx * dx + dy * dy <= r * r + 0.2:
                pset(g, cx + dx, cy + dy, col, margin=margin)


def draw_ring(g, cx, cy, r0, r1, col, gap_fn=None):
    rr = int(math.ceil(r1)) + 1
    for dy in range(-rr, rr + 1):
        for dx in range(-rr, rr + 1):
            d = math.hypot(dx, dy)
            if r0 <= d <= r1:
                if gap_fn is not None and not gap_fn(math.atan2(dy, dx), d):
                    continue
                pset(g, cx + dx, cy + dy, col)


def draw_ray(g, cx, cy, angle, r0, r1, col, thick=0):
    steps = max(int(math.ceil(r1 - r0)) * 2, 1)
    ca, sa = math.cos(angle), math.sin(angle)
    for i in range(steps + 1):
        r = r0 + (r1 - r0) * (i / float(steps))
        x = cx + ca * r
        y = cy + sa * r
        pset(g, x, y, col)
        if thick > 0:
            pset(g, x - sa * 0.8, y + ca * 0.8, col)
            pset(g, x + sa * 0.8, y - ca * 0.8, col)


def draw_beam_frame(idx):
    """Build 1 frame of a horizontal crackling Yamato plasma cannon beam (y centered at 32, full width x=0..63)."""
    g = new_grid()
    phase = idx * (math.pi * 0.5)
    for x in range(NATIVE):
        # Animated traveling energy wave along the beam axis
        w1 = math.sin(x * 0.36 - phase)
        w2 = math.cos(x * 0.72 - phase * 2.0)
        # Outer plasma envelope thickness pulses between 10 and 14 native px half-height
        outer_h = 11.0 + 2.2 * w1 + 1.1 * w2
        mid_h = 7.4 + 1.5 * w1
        gold_h = 4.6 + 0.9 * w2
        core_h = 2.2 + 0.5 * w1
        for y in range(6, NATIVE - 6):
            dy = abs(y - 31.5)
            if dy <= core_h:
                g[y][x] = 'W'
            elif dy <= gold_h:
                g[y][x] = 'Y1'
            elif dy <= mid_h:
                g[y][x] = 'Y2' if dy <= mid_h - 1.3 else 'O1'
            elif dy <= outer_h:
                # Crisp plasma edge stepping
                if dy <= outer_h - 1.5:
                    g[y][x] = 'O2'
                elif (x + y + idx) % 2 == 0:
                    g[y][x] = 'O3'
        # Traveling white-gold energy surges / plasma rings crossing the beam
        knot_x = (idx * 16 + 8) % NATIVE
        for kx in (knot_x, (knot_x + 32) % NATIVE):
            if abs(x - kx) <= 2:
                kh = 9 - abs(x - kx) * 2
                for dy in range(-kh, kh + 1):
                    yy = 32 + dy
                    if 6 <= yy < NATIVE - 6:
                        if abs(dy) <= 4:
                            g[yy][x] = 'W'
                        elif abs(dy) <= 7:
                            g[yy][x] = 'Y1'
        # Occasional detached crackling sparks along outer edges
        if (x + idx * 7) % 13 == 0:
            sy = 32 + (14 if (x + idx) % 2 == 0 else -14)
            if 4 <= sy < NATIVE - 4:
                g[sy][x] = 'Y1' if (x % 3 == 0) else 'O1'
    return g


def draw_impact_frame(idx):
    """Build 6-frame Yamato plasma cannon impact burst centered at (32, 32)."""
    g = new_grid()

    if idx == 0:
        # f0: Blinding contact starburst flash!
        fill_disc(g, CX, CY, 13.0, 'O2')
        fill_disc(g, CX, CY, 10.5, 'O1')
        fill_disc(g, CX, CY, 8.0, 'Y2')
        fill_disc(g, CX, CY, 5.8, 'Y1')
        fill_disc(g, CX, CY, 4.0, 'W')
        # Razor 8-point starburst rays
        for k in range(8):
            ang = k * (math.pi / 4.0)
            r_end = 24.0 if k % 2 == 0 else 17.0
            draw_ray(g, CX, CY, ang, 4, r_end, 'O1', thick=1 if k % 2 == 0 else 0)
            draw_ray(g, CX, CY, ang, 3, r_end * 0.72, 'Y1')
            draw_ray(g, CX, CY, ang, 0, r_end * 0.45, 'W')

    elif idx == 1:
        # f1: Massive plasma blast detonation + expanding fiery shock ring!
        draw_ring(g, CX, CY, 16.5, 22.5, 'R1')
        draw_ring(g, CX, CY, 17.5, 21.6, 'O2')
        draw_ring(g, CX, CY, 18.6, 20.6, 'Y1')
        draw_ring(g, CX, CY, 19.2, 20.0, 'W')
        fill_disc(g, CX, CY, 15.0, 'O3')
        fill_disc(g, CX, CY, 12.8, 'O1')
        fill_disc(g, CX, CY, 9.8, 'Y2')
        fill_disc(g, CX, CY, 7.0, 'Y1')
        fill_disc(g, CX, CY, 4.6, 'W')
        # Hot plasma jets punching through the ring
        for k in range(10):
            ang = k * (math.pi / 5.0) + 0.18
            draw_ray(g, CX, CY, ang, 10, 26.0, 'O1')
            draw_ray(g, CX, CY, ang, 8, 21.0, 'Y1')

    elif idx == 2:
        # f2: Full blazing Yamato plasma shockwave + roaring flame plumes!
        draw_ring(g, CX, CY, 22.0, 28.5, 'R1')
        draw_ring(g, CX, CY, 23.0, 27.6, 'O2')
        draw_ring(g, CX, CY, 24.0, 26.6, 'O1')
        draw_ring(g, CX, CY, 24.8, 25.9, 'Y1')
        # Multi-lobed plasma fireball in the center
        for ox, oy, r in [(-5, -4, 9.5), (6, -3, 8.8), (-4, 5, 8.5), (5, 5, 9.2), (0, 0, 11.5)]:
            fill_disc(g, CX + ox, CY + oy, r, 'O2')
        for ox, oy, r in [(-4, -3, 7.2), (5, -2, 6.8), (-3, 4, 6.5), (4, 4, 7.0), (0, 0, 9.2)]:
            fill_disc(g, CX + ox, CY + oy, r, 'O1')
        for ox, oy, r in [(-2, -2, 5.2), (3, 2, 5.0), (0, 0, 6.6)]:
            fill_disc(g, CX + ox, CY + oy, r, 'Y1')
        fill_disc(g, CX, CY, 3.8, 'W')
        # Ejected glowing spark streaks
        for k in range(8):
            ang = k * (math.pi / 4.0) + 0.35
            draw_ray(g, CX, CY, ang, 18, 29.0, 'Y1')

    elif idx == 3:
        # f3: Outer ring fractures into plasma arcs + secondary fireballs & hot smoke
        def arc_gap(ang, d):
            return math.sin(ang * 5.0 + 0.6) > -0.1
        draw_ring(g, CX, CY, 25.0, 29.0, 'R1', gap_fn=arc_gap)
        draw_ring(g, CX, CY, 25.8, 28.2, 'O1', gap_fn=arc_gap)
        draw_ring(g, CX, CY, 26.6, 27.4, 'Y1', gap_fn=arc_gap)
        # Smoke & fading fireball puffs
        for ox, oy, r in [(-7, -5, 7.5), (8, -4, 6.8), (-6, 6, 7.0), (7, 6, 6.5)]:
            fill_disc(g, CX + ox, CY + oy, r, 'G2')
            fill_disc(g, CX + ox - 1, CY + oy - 1, r * 0.65, 'G1')
        fill_disc(g, CX, CY, 9.2, 'R1')
        fill_disc(g, CX, CY, 7.2, 'O2')
        fill_disc(g, CX, CY, 5.0, 'O1')
        fill_disc(g, CX, CY, 2.8, 'Y1')
        for sx, sy, col in [
            (10, 12, 'Y1'), (53, 14, 'Y1'), (12, 51, 'O1'), (52, 50, 'Y1'),
            (32, 7, 'W'), (31, 56, 'O1'), (7, 31, 'Y1'), (56, 33, 'O1'),
        ]:
            pset(g, sx, sy, col)

    elif idx == 4:
        # f4: Expanding smoke clouds + scattered golden-orange embers
        for ox, oy, r in [(-10, -7, 5.5), (11, -6, 5.0), (-9, 8, 5.2), (10, 8, 4.8), (0, -2, 6.0)]:
            fill_disc(g, CX + ox, CY + oy, r, 'G2')
            fill_disc(g, CX + ox - 1, CY + oy - 1, r * 0.58, 'G1')
        fill_disc(g, CX, CY, 4.0, 'O2')
        fill_disc(g, CX, CY, 2.2, 'Y2')
        for sx, sy, col in [
            (7, 10, 'O1'), (56, 11, 'Y2'), (9, 54, 'O2'), (54, 53, 'O1'),
            (22, 6, 'Y1'), (44, 57, 'O1'), (6, 36, 'Y2'), (57, 27, 'O2'),
            (19, 22, 'Y1'), (45, 41, 'O1'), (26, 44, 'O2'), (40, 19, 'Y2'),
        ]:
            pset(g, sx, sy, col)
            pset(g, sx + 1, sy, 'R1' if col == 'O2' else 'O2')

    elif idx == 5:
        # f5: Final fading sparks & tiny heat wisps (seamless end)
        for ox, oy, r in [(-12, -8, 2.6), (13, -7, 2.4), (-11, 10, 2.4), (12, 10, 2.2)]:
            fill_disc(g, CX + ox, CY + oy, r, 'G2')
        for sx, sy, col in [
            (14, 16, 'O2'), (50, 18, 'O1'), (16, 48, 'R1'), (48, 46, 'O2'),
            (29, 12, 'Y2'), (36, 51, 'O2'), (11, 32, 'O2'), (52, 30, 'Y2'),
            (31, 31, 'O1'), (33, 33, 'R1'),
        ]:
            pset(g, sx, sy, col)

    return g


def grid_to_cell(g):
    arr = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)
    for y in range(NATIVE):
        row = g[y]
        for x in range(NATIVE):
            k = row[x]
            if k is not None:
                r, gr, b = COL[k]
                arr[y, x] = (r, gr, b, 255)
    return Image.fromarray(arr, mode='RGBA').resize((CELL, CELL), Image.Resampling.NEAREST)


def save_sheet(frames, path):
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet.save(path)
    print('wrote', path, sheet.size)


def make_demo_and_preview(dst_dir, beam_frames, impact_frames):
    # 1) Combined preview contact sheet (Row 1: 4 Beam frames, Row 2: 6 Impact frames)
    tile = 152
    pad = 8
    header = 28
    label_w = 120
    pw = label_w + 6 * (tile + pad) + pad
    ph = header + 2 * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (22, 26, 36, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'SkyBattleship Yamato Cannon VFX - Beam (4f) & Impact Explosion (6f) [ENDESGA 64, 512x512 cells]', fill=(255, 230, 140, 255))

    draw.text((10, header + tile // 2 - 6), 'Beam (4f)', fill=(255, 200, 100, 255))
    for i, fr in enumerate(beam_frames):
        cx = label_w + i * (tile + pad) + pad
        bg = Image.new('RGBA', (tile, tile), (34, 38, 52, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, header + pad))

    cy2 = header + tile + 2 * pad
    draw.text((10, cy2 + tile // 2 - 6), 'Impact (6f)', fill=(255, 160, 80, 255))
    for i, fr in enumerate(impact_frames):
        cx = label_w + i * (tile + pad) + pad
        bg = Image.new('RGBA', (tile, tile), (34, 38, 52, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, cy2))

    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 2) Mock Combat Demo GIF: SkyBattleship Attack[0..5] charging & firing Yamato Beam onto an enemy unit!
    ship_atk_path = os.path.join(ROOT, 'Assets', 'Unit', 'SkyBattleship', 'Attack.png')
    if not os.path.exists(ship_atk_path):
        ship_atk_path = os.path.join(ROOT, 'TempBuild', 'BattlecruiserPixel', 'Attack.png')
    ship_sheet = Image.open(ship_atk_path).convert('RGBA')
    ship_frames = [ship_sheet.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(6)]

    enemy_path = os.path.join(ROOT, 'Assets', 'Unit', 'OrcWarrior', 'Idle.png')
    enemy_frame = Image.open(enemy_path).convert('RGBA').crop((0, 0, CELL, CELL)) if os.path.exists(enemy_path) else None

    W, H = 480, 220
    demo_frames = []
    # Timeline: 10 ticks @ 85ms:
    # t0: ship Attack[0] + small charge orb
    # t1: ship Attack[1] + big bright charge orb
    # t2: ship Attack[2] + BEAM[0] + IMPACT[0]
    # t3: ship Attack[3] + BEAM[1] + IMPACT[1]
    # t4: ship Attack[3] + BEAM[2] + IMPACT[2]
    # t5: ship Attack[4] + BEAM[3] (thinning) + IMPACT[3]
    # t6: ship Attack[5] + IMPACT[4]
    # t7: ship Attack[5] + IMPACT[5]
    # t8..t9: ship Attack[5] idle settle
    ship_size = 180
    sx, sy = 18, 22
    ex, ey = 300, 32
    muzzle_x = sx + int(ship_size * (448.0 / 512.0))
    muzzle_y = sy + int(ship_size * (316.0 / 512.0))
    target_x = ex + int(160 * 0.50)
    target_y = ey + int(160 * 0.65)

    for t in range(10):
        bg = Image.new('RGBA', (W, H), (30, 36, 48, 255))
        d = ImageDraw.Draw(bg)
        # Subtle tile cards under attacker and defender
        d.rectangle([sx + 20, 140, sx + 150, 198], fill=(44, 52, 68, 255), outline=(72, 86, 110, 255))
        d.rectangle([ex + 16, 140, ex + 146, 198], fill=(56, 44, 52, 255), outline=(110, 74, 84, 255))

        s_idx = min(5, [0, 1, 2, 3, 3, 4, 5, 5, 5, 5][t])
        bg.alpha_composite(ship_frames[s_idx].resize((ship_size, ship_size), Image.Resampling.NEAREST), (sx, sy))
        if enemy_frame is not None:
            ef = enemy_frame.transpose(Image.FLIP_LEFT_RIGHT).resize((160, 160), Image.Resampling.NEAREST)
            bg.alpha_composite(ef, (ex, ey))

        if t in (0, 1):
            # Swelling charge orb at muzzle
            r = 8 if t == 0 else 15
            cx_c = sx + int(ship_size * (460.0 / 512.0))
            cy_c = sy + int(ship_size * (312.0 / 512.0))
            d.ellipse([cx_c - r, cy_c - r, cx_c + r, cy_c + r], fill=(255, 162, 20, 220))
            r2 = max(3, r // 2)
            d.ellipse([cx_c - r2, cy_c - r2, cx_c + r2, cy_c + r2], fill=(255, 255, 255, 255))

        if 2 <= t <= 5:
            # Draw angled Yamato pixel beam from muzzle to target!
            b_idx = t - 2
            dx = target_x - muzzle_x
            dy = target_y - muzzle_y
            dist = int(math.hypot(dx, dy))
            angle_deg = -math.degrees(math.atan2(dy, dx))
            beam_h = 56 if t in (2, 3) else (44 if t == 4 else 24)
            beam_strip = beam_frames[b_idx].resize((max(16, dist), beam_h), Image.Resampling.NEAREST)
            # Pad to rotate around left-center cleanly
            pad_sz = max(beam_strip.width, beam_strip.height) * 2 + 40
            tmp = Image.new('RGBA', (pad_sz, pad_sz), (0, 0, 0, 0))
            tmp.alpha_composite(beam_strip, (pad_sz // 2, pad_sz // 2 - beam_h // 2))
            rot = tmp.rotate(angle_deg, resample=Image.Resampling.NEAREST)
            bg.alpha_composite(rot, (muzzle_x - pad_sz // 2, muzzle_y - pad_sz // 2))

        if 2 <= t <= 7:
            imp_idx = t - 2
            imp_sz = 156
            imp = impact_frames[imp_idx].resize((imp_sz, imp_sz), Image.Resampling.NEAREST)
            bg.alpha_composite(imp, (target_x - imp_sz // 2, target_y - imp_sz // 2))

        demo_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=96))

    demo_gif = os.path.join(dst_dir, 'sky_battleship_cannon_demo.gif')
    demo_frames[0].save(
        demo_gif,
        save_all=True,
        append_images=demo_frames[1:],
        duration=[100, 100, 85, 85, 85, 85, 85, 85, 160, 160],
        loop=0,
        disposal=2,
    )
    print('wrote', demo_gif)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    beam_frames = [grid_to_cell(draw_beam_frame(i)) for i in range(4)]
    impact_frames = [grid_to_cell(draw_impact_frame(i)) for i in range(6)]
    save_sheet(beam_frames, os.path.join(dst_dir, 'SkyBattleshipBeamSheet.png'))
    save_sheet(impact_frames, os.path.join(dst_dir, 'SkyBattleshipImpactSheet.png'))
    make_demo_and_preview(dst_dir, beam_frames, impact_frames)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
