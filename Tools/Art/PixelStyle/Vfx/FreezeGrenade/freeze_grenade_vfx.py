#!/usr/bin/env python3
"""빙결 수류탄(Freeze Grenade) 폭발 & 냉기 확산 VFX 스프라이트 시트 생성기.

규격:
- 64x64 네이티브 픽셀 격자 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- 8프레임 가로 시트 (4096x512), ENDESGA 64 팔레트 RGB 사용
- 수류탄 본체·얼음 결정·눈꽃은 불투명(255) 선명 픽셀로, 퍼져나가는 냉기(찬 공기 안개) 구름은
  부드러운 다단계 알파(55~220)로 처리해 주변 소환물 위로 차가운 냉기가 자연스럽게 덮이도록 연출

사용:
  py Tools/Art/PixelStyle/Vfx/FreezeGrenade/freeze_grenade_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/FreezeGrenadeVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'FreezeGrenadeVfx')

NATIVE = 64
SCALE = 8
CELL = 512
FRAMES = 8
CX, CY = 32, 32

# Strictly ENDESGA 64 RGB colors + pure black (#000000) outline
RGB = {
    'K':  (0x00, 0x00, 0x00),  # 1px outline on grenade body
    # Sub-zero ice, frost, & cold-mist ramp
    'W':  (0xff, 0xff, 0xff),  # pure frost white / snow glint / cold mist core
    'I1': (0x94, 0xfd, 0xff),  # bright glacial ice-cyan
    'I2': (0xc7, 0xcf, 0xdd),  # pale frosty mist / rime silver-blue
    'I3': (0x0c, 0xf1, 0xff),  # crisp cryo-cyan crystal highlight
    'I4': (0x00, 0xcd, 0xf9),  # arctic sky-blue ice midtone
    'I5': (0x00, 0x98, 0xdc),  # deep glacier blue
    'I6': (0x00, 0x69, 0xaa),  # deep sub-zero shadow blue
    # Tactical cryo-grenade metallic casing
    'S1': (0x92, 0xa1, 0xb9),  # light steel lever/cap highlight
    'S2': (0x65, 0x73, 0x92),  # mid gunmetal steel
    'S3': (0x42, 0x4c, 0x6e),  # dark slate steel casing
    'S4': (0x2a, 0x2f, 0x4e),  # deep casing shadow
}


def put_opaque(arr, x, y, col_key, margin=2):
    """Write an opaque pixel at integer grid (x, y) within safe border margin."""
    if margin <= x < NATIVE - margin and margin <= y < NATIVE - margin:
        r, g, b = RGB[col_key]
        arr[y, x] = (r, g, b, 255)


def blend_at(arr, x, y, col_key, alpha=255, margin=2):
    """Alpha-over blend at exact integer grid (x, y) within safe border margin."""
    if not (margin <= x < NATIVE - margin and margin <= y < NATIVE - margin):
        return
    a = max(0, min(255, int(alpha + 0.5)))
    if a == 0:
        return
    rgb = RGB[col_key]
    if a == 255:
        arr[y, x] = (rgb[0], rgb[1], rgb[2], 255)
        return
    dst_r, dst_g, dst_b, dst_a = [int(v) for v in arr[y, x]]
    if dst_a == 0:
        arr[y, x] = (rgb[0], rgb[1], rgb[2], a)
        return
    sa = a / 255.0
    da = dst_a / 255.0
    oa = sa + da * (1.0 - sa)
    if oa <= 1e-6:
        return
    or_ = (rgb[0] * sa + dst_r * da * (1.0 - sa)) / oa
    og_ = (rgb[1] * sa + dst_g * da * (1.0 - sa)) / oa
    ob_ = (rgb[2] * sa + dst_b * da * (1.0 - sa)) / oa
    arr[y, x] = (int(or_ + 0.5), int(og_ + 0.5), int(ob_ + 0.5), int(oa * 255.0 + 0.5))


def render_cold_cloud_field(arr, lobes, peak_alpha=195, margin=2):
    """Render an organic billowing cold-air cloud bank on the exact 64x64 integer grid.

    Each lobe in `lobes` is `(lx, ly, radius, weight)`.
    Evaluating a continuous metaball / soft-max field per integer pixel avoids any rounding
    stripes or bead-necklace artifacts and gives multi-puff scalloped pixel-art frost clouds
    with crisp stepped alpha & top-inner bright frost highlights.
    """
    for y in range(margin, NATIVE - margin):
        for x in range(margin, NATIVE - margin):
            # Combine soft metaball contributions + strongest single puff
            field = 0.0
            best_ny = 0.0
            best_w = 0.0
            for lx, ly, rad, w in lobes:
                dx = x - lx
                dy = y - ly
                d2 = dx * dx + dy * dy
                r2 = rad * rad
                if d2 < r2 * 1.35:
                    q = max(0.0, 1.0 - d2 / r2)
                    contrib = w * (q * q)
                    field += contrib
                    if contrib > best_w:
                        best_w = contrib
                        best_ny = dy / max(1.0, rad)  # < 0 means upper lit crest of puff

            if field <= 0.08:
                continue

            # Quantize into clean pixel-art vapor density bands (no noisy gradients)
            # Also subtly favor upper/inner cloud crests for crisp white-cyan frost highlights
            lit = field - best_ny * 0.14
            if field >= 0.90:
                col = 'W' if lit >= 0.96 else 'I1'
                alpha = peak_alpha
            elif field >= 0.56:
                col = 'I1' if lit >= 0.64 else 'I4'
                alpha = int(peak_alpha * 0.80)
            elif field >= 0.28:
                col = 'I4' if lit >= 0.34 else 'I5'
                alpha = int(peak_alpha * 0.54)
            else:
                col = 'I5'
                alpha = int(peak_alpha * 0.30)

            blend_at(arr, x, y, col, alpha, margin=margin)


def make_swirling_cloud_ring(cx, cy, r_main, n_clusters, puff_r, swirl_deg=0.0, inner_fill=0.0):
    """Build asymmetric multi-puff cloud clusters arranged in an expanding cold-air wave."""
    lobes = []
    if inner_fill > 0.0:
        lobes.append((cx, cy, r_main * 0.68, inner_fill))
    for k in range(n_clusters):
        base_deg = swirl_deg + k * (360.0 / n_clusters)
        # Slight deterministic radius/angle variation so clouds feel organic, not mechanical
        ang_off = 5.0 * math.sin(k * 2.1 + 0.7)
        rad_mul = 1.0 + 0.07 * math.cos(k * 1.7 + 0.4)
        a = math.radians(base_deg + ang_off)
        r0 = r_main * rad_mul
        px = cx + math.cos(a) * r0
        py = cy + math.sin(a) * r0
        # Main cloud billow + two flanking sub-puffs curling tangentially
        lobes.append((px, py, puff_r, 0.92))
        a_left = a - 0.24
        a_right = a + 0.22
        lobes.append((cx + math.cos(a_left) * (r0 * 0.94), cy + math.sin(a_left) * (r0 * 0.94), puff_r * 0.78, 0.66))
        lobes.append((cx + math.cos(a_right) * (r0 * 1.04), cy + math.sin(a_right) * (r0 * 1.04), puff_r * 0.70, 0.58))
    return lobes


def draw_ice_spike(arr, cx, cy, deg, r0, r1, base_hw, tip_key='W', body_key='I1', edge_key='I4', margin=2):
    """Draw a crisp faceted opaque ice-crystal spike on the integer grid using exact SDF."""
    rad = math.radians(deg)
    ca, sa = math.cos(rad), math.sin(rad)
    length = max(0.5, r1 - r0)
    min_x = max(margin, int(math.floor(min(cx + ca * r0, cx + ca * r1) - base_hw - 2)))
    max_x = min(NATIVE - margin - 1, int(math.ceil(max(cx + ca * r0, cx + ca * r1) + base_hw + 2)))
    min_y = max(margin, int(math.floor(min(cy + sa * r0, cy + sa * r1) - base_hw - 2)))
    max_y = min(NATIVE - margin - 1, int(math.ceil(max(cy + sa * r0, cy + sa * r1) + base_hw + 2)))

    for y in range(min_y, max_y + 1):
        for x in range(min_x, max_x + 1):
            dx, dy = x - cx, y - cy
            along = dx * ca + dy * sa
            if along < r0 or along > r1:
                continue
            perp = abs(-dx * sa + dy * ca)
            t = (along - r0) / length
            # Faceted diamond crystal taper
            profile = (t / 0.24) * 0.38 + 0.62 if t < 0.24 else (1.0 - (t - 0.24) / 0.76)
            hw = base_hw * max(0.0, profile)
            if perp <= hw + 0.15:
                af = perp / max(0.25, hw)
                col = tip_key if (af < 0.36 or t > 0.76) else (body_key if af < 0.74 else edge_key)
                put_opaque(arr, x, y, col, margin=margin)


def draw_snowflake(arr, cx, cy, size=2, alpha=255):
    """Draw a crisp pixel snowflake / frost crystal glint."""
    icx, icy = int(math.floor(cx + 0.5)), int(math.floor(cy + 0.5))
    blend_at(arr, icx, icy, 'W', alpha)
    for d in range(1, size + 1):
        k = 'W' if d == 1 else 'I1'
        a = alpha if d == 1 else int(alpha * 0.88)
        blend_at(arr, icx + d, icy, k, a)
        blend_at(arr, icx - d, icy, k, a)
        blend_at(arr, icx, icy + d, k, a)
        blend_at(arr, icx, icy - d, k, a)
    if size >= 2:
        da = int(alpha * 0.78)
        for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
            blend_at(arr, icx + dx, icy + dy, 'I3', da)


def draw_ice_shard(arr, cx, cy, deg, size=3.2):
    """Draw a flying faceted diamond ice crystal shard."""
    draw_ice_spike(arr, cx, cy, deg, -size * 0.55, size, size * 0.46, 'W', 'I1', 'I5')


def draw_cryo_grenade(arr, cx=32, cy=32, primed=False):
    """Draw a compact tactical Cryo-Grenade (gunmetal end-caps + safety lever + glowing frost-blue core)."""
    g = [[None for _ in range(NATIVE)] for _ in range(NATIVE)]

    def p(x, y, k):
        if 2 <= x < NATIVE - 2 and 2 <= y < NATIVE - 2:
            g[y][x] = k

    # Top fuse neck & pull-pin ring + kicking safety spoon lever
    lever_shift = -1 if primed else 0
    for x in range(cx - 2, cx + 3):
        p(x, cy - 9, 'S1' if x <= cx else 'S2')
        p(x, cy - 8, 'S2' if x <= cx else 'S3')
    # Pin pull-ring on left
    p(cx - 4 + lever_shift, cy - 9 + lever_shift, 'S1')
    p(cx - 5 + lever_shift, cy - 8 + lever_shift, 'S1')
    p(cx - 4 + lever_shift, cy - 7 + lever_shift, 'S2')
    # Safety spoon lever down right side
    for dy in range(-8, 2):
        lx = cx + 5 + (1 if (primed and dy > -4) else 0)
        p(lx, cy + dy, 'S1' if dy < -3 else 'S2')

    # Upper armored cap (y = cy-7..cy-4)
    for y in range(cy - 7, cy - 3):
        w = 4 if y == cy - 7 else 5
        for x in range(cx - w, cx + w + 1):
            p(x, y, 'S1' if x < cx - 2 else ('S2' if x <= cx + 1 else ('S3' if x <= cx + 3 else 'S4')))

    # Central glowing cryo-glass chamber (y = cy-3..cy+3)
    for y in range(cy - 3, cy + 4):
        for x in range(cx - 5, cx + 6):
            if primed:
                col = 'W' if abs(x - (cx - 1)) <= 2 else ('I1' if x <= cx + 3 else 'I3')
            else:
                if x == cx - 5 or x == cx + 5:
                    col = 'S3'
                elif x <= cx - 2:
                    col = 'W' if y in (cy - 1, cy) else 'I1'
                elif x <= cx + 2:
                    col = 'I3' if abs(y - cy) <= 1 else 'I4'
                else:
                    col = 'I5'
            p(x, y, col)
    if not primed:
        for y in range(cy - 3, cy + 4):
            p(cx + 2, y, 'S3')

    # Lower armored cap (y = cy+4..cy+7)
    for y in range(cy + 4, cy + 8):
        w = 4 if y == cy + 7 else 5
        for x in range(cx - w, cx + w + 1):
            p(x, y, 'S2' if x < cx - 1 else ('S3' if x <= cx + 2 else 'S4'))

    # Add crisp 1px #000000 outline around the grenade body
    out_pts = []
    for y in range(2, NATIVE - 2):
        for x in range(2, NATIVE - 2):
            if g[y][x] is not None:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                if g[y + dy][x + dx] is not None:
                    out_pts.append((x, y))
                    break
    for x, y in out_pts:
        g[y][x] = 'K'

    for y in range(NATIVE):
        for x in range(NATIVE):
            if g[y][x] is not None:
                put_opaque(arr, x, y, g[y][x])


def build_frame(idx):
    arr = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)

    if idx == 0:
        # f0: Cryo-grenade lands; ground frost mist puddle + cold vapor hissing from top valve
        ground_lobes = [
            (CX, CY + 8, 8.8, 0.72),
            (CX - 6, CY + 9, 6.2, 0.52),
            (CX + 6, CY + 9, 6.2, 0.52),
            # Cold vapor hiss escaping top fuse
            (CX - 3, CY - 13, 4.2, 0.90),
            (CX + 3, CY - 14, 3.6, 0.76),
            (CX - 1, CY - 16, 3.0, 0.55),
        ]
        render_cold_cloud_field(arr, ground_lobes, peak_alpha=155)
        draw_cryo_grenade(arr, CX, CY, primed=False)
        draw_snowflake(arr, CX - 10, CY - 5, size=1, alpha=235)
        draw_snowflake(arr, CX + 10, CY + 2, size=1, alpha=215)

    elif idx == 1:
        # f1: Overpressure! Swelling cold mist + 6 sharp frost spikes piercing out of the canister
        swell_lobes = make_swirling_cloud_ring(CX, CY + 1, 9.5, 6, 6.2, swirl_deg=15.0, inner_fill=0.65)
        render_cold_cloud_field(arr, swell_lobes, peak_alpha=175)
        for k in range(6):
            ang = k * 60.0 - 90.0
            draw_ice_spike(arr, CX, CY, ang, 4.0, 16.0, 2.2, 'W', 'I1', 'I4')
        draw_cryo_grenade(arr, CX, CY, primed=True)
        draw_snowflake(arr, CX - 13, CY - 10, size=2, alpha=245)
        draw_snowflake(arr, CX + 13, CY - 9, size=2, alpha=245)

    elif idx == 2:
        # f2: SHATTER DETONATION! Blinding hexagonal cryo-starburst + dense billowing cold-air cloud!
        burst_lobes = make_swirling_cloud_ring(CX, CY, 12.8, 7, 7.6, swirl_deg=10.0, inner_fill=0.95)
        render_cold_cloud_field(arr, burst_lobes, peak_alpha=210)
        # Crisp 6-pointed hexagonal major ice spikes + 6 minor crystal spikes!
        for k in range(6):
            ang = k * 60.0 - 90.0
            draw_ice_spike(arr, CX, CY, ang, 1.5, 25.5, 3.0, 'W', 'I1', 'I5')
            draw_ice_spike(arr, CX, CY, ang + 30.0, 2.5, 17.5, 1.9, 'W', 'I3', 'I4')
        # Brilliant frozen core flash
        for dy in range(-6, 7):
            for dx in range(-6, 7):
                d = math.hypot(dx, dy)
                if d <= 4.2:
                    put_opaque(arr, CX + dx, CY + dy, 'W')
                elif d <= 6.2:
                    blend_at(arr, CX + dx, CY + dy, 'I1', 235)

    elif idx == 3:
        # f3: Billowing ring of sub-zero cold-air clouds surging outward (r ~ 16.5) + flying ice shards!
        wave_lobes = make_swirling_cloud_ring(CX, CY, 16.2, 7, 7.8, swirl_deg=24.0, inner_fill=0.46)
        render_cold_cloud_field(arr, wave_lobes, peak_alpha=195)
        # 6 flying diamond ice shards riding the shockwave + crisp snowflakes!
        for k in range(6):
            deg = k * 60.0 - 90.0
            rad = math.radians(deg)
            draw_ice_shard(arr, CX + math.cos(rad) * 21.0, CY + math.sin(rad) * 21.0, deg, size=3.3)
            rad2 = math.radians(deg + 30.0)
            draw_snowflake(arr, CX + math.cos(rad2) * 14.5, CY + math.sin(rad2) * 14.5, size=2, alpha=250)

    elif idx == 4:
        # f4: PEAK COLD-AIR SPREAD! Wide scalloped frost-fog bank blanketing surroundings (r ~ 20.5)!
        wide_lobes = make_swirling_cloud_ring(CX, CY, 19.8, 8, 7.4, swirl_deg=38.0, inner_fill=0.22)
        # Add swirling inner cold-vapor tendrils so center isn't an empty geometric hole
        for k in range(4):
            a = math.radians(k * 90.0 + 20.0)
            wide_lobes.append((CX + math.cos(a) * 9.5, CY + math.sin(a) * 9.5, 5.8, 0.52))
        render_cold_cloud_field(arr, wide_lobes, peak_alpha=178)
        # Sparkling snowflakes & frost crystals across the spreading cold air
        for k in range(6):
            rad = math.radians(k * 60.0 - 72.0)
            draw_snowflake(arr, CX + math.cos(rad) * 23.0, CY + math.sin(rad) * 23.0, size=2, alpha=245)
            rad_in = math.radians(k * 60.0 - 38.0)
            draw_snowflake(arr, CX + math.cos(rad_in) * 12.0, CY + math.sin(rad_in) * 12.0, size=1, alpha=230)

    elif idx == 5:
        # f5: Cold air separates into 6 multi-puff curling frost clouds (r ~ 22) + twinkling snowflakes!
        curl_lobes = []
        for k in range(6):
            base = math.radians(k * 60.0 + 18.0 + 5.0 * math.sin(k * 1.9))
            r0 = 21.2 + 1.0 * math.cos(k * 2.3)
            px, py = CX + math.cos(base) * r0, CY + math.sin(base) * r0
            curl_lobes.append((px, py, 6.4, 0.88))
            curl_lobes.append((CX + math.cos(base + 0.24) * (r0 - 1.5), CY + math.sin(base + 0.24) * (r0 - 1.5), 5.2, 0.68))
            curl_lobes.append((CX + math.cos(base - 0.20) * (r0 + 1.0), CY + math.sin(base - 0.20) * (r0 + 1.0), 4.4, 0.52))
        for k in range(3):
            a = math.radians(k * 120.0 + 45.0)
            curl_lobes.append((CX + math.cos(a) * 10.5, CY + math.sin(a) * 10.5, 5.2, 0.50))
        render_cold_cloud_field(arr, curl_lobes, peak_alpha=150)
        for sx, sy, sz in [
            (CX, CY - 24, 2), (CX + 22, CY - 10, 2), (CX + 19, CY + 15, 2),
            (CX - 21, CY - 11, 2), (CX - 18, CY + 16, 2), (CX + 2, CY + 24, 2),
            (CX - 8, CY - 7, 1), (CX + 9, CY + 6, 1), (CX + 7, CY - 9, 1), (CX - 9, CY + 8, 1),
        ]:
            draw_snowflake(arr, sx, sy, size=sz, alpha=235)

    elif idx == 6:
        # f6: Thinning cold vapor cloud wisps drifting outward/upward + glinting frost crystals
        wisp_lobes = []
        for k in range(5):
            base = math.radians(k * 72.0 + 28.0)
            r0 = 22.0 + (k % 2) * 1.2
            px, py = CX + math.cos(base) * r0, CY + math.sin(base) * r0 - 1.0
            wisp_lobes.append((px, py, 5.2, 0.80))
            wisp_lobes.append((px + math.cos(base + 1.2) * 3.6, py + math.sin(base + 1.2) * 2.6, 4.1, 0.60))
        for k in range(2):
            a = math.radians(k * 180.0 + 35.0)
            wisp_lobes.append((CX + math.cos(a) * 11.0, CY + math.sin(a) * 11.0 - 1.0, 4.2, 0.48))
        render_cold_cloud_field(arr, wisp_lobes, peak_alpha=110)
        for sx, sy, sz in [
            (CX - 19, CY - 16, 1), (CX + 21, CY - 14, 1),
            (CX - 22, CY + 12, 1), (CX + 20, CY + 14, 1),
            (CX - 4, CY - 23, 2), (CX + 5, CY + 22, 1),
            (CX - 11, CY + 2, 1), (CX + 12, CY - 3, 1),
        ]:
            draw_snowflake(arr, sx, sy, size=sz, alpha=195)

    elif idx == 7:
        # f7: Final delicate cold breath traces & frost motes (clean seamless fade)
        fade_lobes = []
        for k in range(4):
            base = math.radians(k * 90.0 + 42.0)
            px, py = CX + math.cos(base) * 22.5, CY + math.sin(base) * 22.5 - 1.5
            fade_lobes.append((px, py, 4.0, 0.72))
            fade_lobes.append((px + 2.5, py - 1.0, 3.2, 0.50))
        render_cold_cloud_field(arr, fade_lobes, peak_alpha=68)
        for sx, sy in [
            (CX - 21, CY - 15), (CX + 22, CY - 13), (CX - 20, CY + 15), (CX + 19, CY + 16),
            (CX - 3, CY - 24), (CX + 4, CY + 23), (CX - 10, CY - 4), (CX + 11, CY + 3),
        ]:
            blend_at(arr, sx, sy, 'W', 150)
            blend_at(arr, sx + 1, sy, 'I1', 95)

    return Image.fromarray(arr, mode='RGBA').resize((CELL, CELL), Image.Resampling.NEAREST)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_frame(i) for i in range(FRAMES)]

    # 1) Save 8-frame horizontal VFX sprite sheet (4096x512)
    sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet_path = os.path.join(dst_dir, 'FreezeGrenadeSheet.png')
    sheet.save(sheet_path)
    print('wrote', sheet_path, sheet.size)

    # 2) Save 2x4 labeled contact sheet preview
    tile = 200
    pad = 8
    header = 28
    pw = pad + 4 * (tile + pad)
    ph = header + 2 * (tile + 20 + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (22, 26, 36, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'Freeze Grenade VFX (Explosion & Spreading Cold Air) - 8 Frames (512x512 cells, 64x64 x8)', fill=(180, 245, 255, 255))
    labels = [
        'f0: Drop & Cold Hiss',
        'f1: Frost Spike Crack',
        'f2: Cryo Detonation!',
        'f3: Cold Wave Surge',
        'f4: Wide Cold Mist',
        'f5: Frost Fog & Snow',
        'f6: Drifting Cold Mist',
        'f7: Frost Mote Fade',
    ]
    for i, fr in enumerate(frames):
        r, c = divmod(i, 4)
        cx = pad + c * (tile + pad)
        cy = header + r * (tile + 20 + pad)
        draw.text((cx + 4, cy), labels[i], fill=(210, 235, 250, 255))
        bg = Image.new('RGBA', (tile, tile), (34, 40, 54, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, cy + 16))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 3) Standalone dark-bg GIF
    dark_gif = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (28, 34, 46, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST))
        dark_gif.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=96))
    blank = Image.new('RGBA', (256, 256), (28, 34, 46, 255)).convert('P', palette=Image.Palette.ADAPTIVE, colors=96)
    dark_gif.extend([blank, blank])
    dark_gif_path = os.path.join(dst_dir, 'freeze_grenade_dark.gif')
    dark_gif[0].save(dark_gif_path, save_all=True, append_images=dark_gif[1:],
                     duration=[95, 95, 85, 85, 90, 90, 90, 90, 160, 160], loop=0, disposal=2)
    print('wrote', dark_gif_path)

    # 4) Battlefield nearby-summons demo GIF (shows grenade exploding & cold mist washing over surrounding summons!)
    bw, bh = 380, 230
    orc_p = os.path.join(ROOT, 'Assets', 'Unit', 'OrcWarrior', 'Idle.png')
    gob_p = os.path.join(ROOT, 'Assets', 'Unit', 'Goblin', 'Idle.png')
    skel_p = os.path.join(ROOT, 'Assets', 'Unit', 'Skeleton', 'Idle.png')
    ice_p = os.path.join(ROOT, 'Assets', 'Project333', 'Resources', 'Project333', 'StatusEffects', 'Freeze', 'IceCrystal.png')

    def load_u(p, sz):
        if not os.path.exists(p):
            return None
        return Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL)).resize((sz, sz), Image.Resampling.NEAREST)

    u_orc = load_u(orc_p, 118)
    u_gob = load_u(gob_p, 118)
    u_skel = load_u(skel_p, 118)
    ice_ov = Image.open(ice_p).convert('RGBA').resize((56, 56), Image.Resampling.BILINEAR) if os.path.exists(ice_p) else None

    board_gif = []
    for t in range(10):
        im = Image.new('RGBA', (bw, bh), (32, 38, 50, 255))
        d = ImageDraw.Draw(im)
        tw, th, gap = 66, 66, 6
        gx0 = (bw - (5 * tw + 4 * gap)) // 2
        gy0 = (bh - (2 * th + gap)) // 2 + 12
        for row in range(2):
            for col in range(5):
                x0 = gx0 + col * (tw + gap)
                y0 = gy0 + row * (th + gap)
                chilled = (t >= 3) and (1 <= col <= 3)
                fill = (54, 78, 102, 255) if chilled else ((50, 58, 74, 255) if (row + col) % 2 == 0 else (44, 52, 66, 255))
                outline = (110, 185, 225, 255) if chilled else (78, 90, 112, 255)
                d.rectangle([x0, y0, x0 + tw, y0 + th], fill=fill, outline=outline)

        # Place 3 nearby summons around the blast center (cols 1, 2, 3)
        placements = [(1, 0, u_gob), (2, 0, u_orc), (3, 1, u_skel)]
        for col, row, uim in placements:
            if uim is not None:
                ux = gx0 + col * (tw + gap) + (tw - 118) // 2
                uy = gy0 + row * (th + gap) + th - 114
                im.alpha_composite(uim, (ux, uy))
                if t >= 4 and ice_ov is not None:
                    im.alpha_composite(ice_ov, (ux + 31, uy + 52))

        if t < FRAMES:
            vfx_sz = 236
            vfx = frames[t].resize((vfx_sz, vfx_sz), Image.Resampling.NEAREST)
            cx_b = gx0 + 2 * (tw + gap) + tw // 2
            cy_b = gy0 + th + gap // 2 - 6
            im.alpha_composite(vfx, (cx_b - vfx_sz // 2, cy_b - vfx_sz // 2))

        board_gif.append(im.convert('P', palette=Image.Palette.ADAPTIVE, colors=128))

    board_gif_path = os.path.join(dst_dir, 'freeze_grenade_board.gif')
    board_gif[0].save(board_gif_path, save_all=True, append_images=board_gif[1:],
                      duration=[95, 95, 85, 85, 90, 90, 90, 90, 180, 180], loop=0, disposal=2)
    print('wrote', board_gif_path)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
