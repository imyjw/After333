#!/usr/bin/env python3
"""백린 수류탄(White Phosphorus Grenade) 폭발 · 팔방 직선 백린 연기 & 대형 화염 VFX 생성기.

규격:
- 64x64 네이티브 픽셀 격자 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- 8프레임 가로 시트 (4096x512), 순수 ENDESGA 64 팔레트 RGB만 사용
- 실제 백린탄 폭발처럼 중심 파열운에서 팔방(다방향 방사형)으로 하얀색 직선 백린 연기 줄기가
  날카롭고 풍성하게 뻗어나가고, 중심과 각 직선 연기 줄기 끝·중간에서 큼직한 백린 화염(불꽃)이
  거세게 타오르도록 연출

사용:
  py Tools/Art/PixelStyle/Vfx/WhitePhosphorusGrenade/white_phosphorus_grenade_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/WhitePhosphorusGrenadeVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'WhitePhosphorusGrenadeVfx')

NATIVE = 64
SCALE = 8
CELL = 512
FRAMES = 8
CX, CY = 32, 34  # slight +2px vertical offset gives tall top flames full headroom inside 64x64

# Strictly ENDESGA 64 RGB colors + pure black (#000000) outline
RGB = {
    'K':  (0x00, 0x00, 0x00),  # 1px outline on grenade body
    # Luminous White Phosphorus straight smoke ramp
    'W':  (0xff, 0xff, 0xff),  # pure dense white phosphorus smoke line / white-hot core
    'IV': (0xf9, 0xe6, 0xcf),  # warm fire-lit ivory white smoke sheath
    'S1': (0xc7, 0xcf, 0xdd),  # soft pale white-grey outer smoke haze
    # White-Hot Phosphorus & Incendiary Flame ramp (화상 불꽃)
    'Y1': (0xff, 0xeb, 0x57),  # incandescent yellow-white flame
    'Y2': (0xff, 0xc8, 0x25),  # bright golden flame
    'O1': (0xff, 0xa2, 0x14),  # rich amber-orange fire
    'O2': (0xff, 0x50, 0x00),  # vivid burning phosphorus orange-red
    'R1': (0xea, 0x32, 0x3c),  # hot crimson flame tip / ember
    # Tactical M34-style WP Canister
    'M1': (0x92, 0xa1, 0xb9),  # light steel lever / fuse highlight
    'M2': (0x65, 0x73, 0x92),  # mid steel lever
    'G1': (0x85, 0x85, 0x85),  # canister highlight
    'G2': (0x5d, 0x5d, 0x5d),  # canister mid body
    'G3': (0x3d, 0x3d, 0x3d),  # canister rib groove / shadow
    'G4': (0x27, 0x27, 0x27),  # deep canister shadow
}

# 8 primary directions (팔방) with natural asymmetric reach so it feels explosive, not mechanical
# (angle_deg, reach_px, phase)
PRIMARY_RAYS = [
    (-90.0,  21.5, 0.4),   # N  (leaves ample room above tip for big upward roaring flame!)
    (-45.0,  24.5, 1.3),   # NE
    (0.0,    25.5, 2.1),   # E
    (45.0,   24.5, 0.8),   # SE
    (90.0,   23.5, 2.7),   # S
    (135.0,  25.0, 1.7),   # SW
    (180.0,  25.5, 0.2),   # W
    (-135.0, 24.0, 2.4),   # NW
]

# 10 secondary straight white smoke streaks at varied angles/lengths for authentic multi-streak WP burst!
SECONDARY_RAYS = [
    (-68.0,  19.5, 0.9),
    (-24.0,  22.0, 1.8),
    (22.0,   21.5, 2.6),
    (66.0,   19.5, 0.5),
    (114.0,  20.5, 1.4),
    (158.0,  22.0, 2.2),
    (-158.0, 21.5, 0.7),
    (-112.0, 19.0, 1.9),
    (-34.0,  15.5, 2.9),
    (146.0,  16.0, 1.1),
]


def put_px(arr, x, y, col_key, alpha=255, margin=2):
    """Write exact ENDESGA 64 RGB + alpha at integer grid (x, y) within safe border margin."""
    ix, iy = int(math.floor(x + 0.5)), int(math.floor(y + 0.5))
    if not (margin <= ix < NATIVE - margin and margin <= iy < NATIVE - margin):
        return
    a = max(0, min(255, int(alpha + 0.5)))
    if a == 0:
        return
    r, g, b = RGB[col_key]
    if a == 255 or arr[iy, ix, 3] == 0:
        arr[iy, ix] = (r, g, b, a)
        return
    dst_a = int(arr[iy, ix, 3])
    sa = a / 255.0
    da = dst_a / 255.0
    oa = int((sa + da * (1.0 - sa)) * 255.0 + 0.5)
    if a >= dst_a or col_key == 'W':
        arr[iy, ix] = (r, g, b, min(255, oa))
    else:
        arr[iy, ix, 3] = min(255, oa)


def draw_origin_puff(arr, cx, cy, r_puff, peak_alpha=215, warm_core=True):
    """Draw the compact central white-phosphorus burst cloud puff at detonation vertex."""
    ir = int(math.ceil(r_puff)) + 2
    for dy in range(-ir, ir + 1):
        for dx in range(-ir, ir + 1):
            ang = math.atan2(dy, dx)
            r_eff = r_puff * (1.0 + 0.14 * math.cos(3.0 * ang + 0.5) + 0.09 * math.sin(5.0 * ang))
            d = math.hypot(dx, dy)
            if d > r_eff:
                continue
            u = d / max(0.2, r_eff)
            if u < 0.48:
                col = 'W'
                a = peak_alpha
            elif u < 0.78:
                col = 'IV' if warm_core else 'W'
                a = int(peak_alpha * 0.80)
            else:
                col = 'S1'
                a = int(peak_alpha * 0.44)
            put_px(arr, cx + dx, cy + dy, col, a)


def draw_straight_wp_smoke_ray(
    arr,
    cx,
    cy,
    deg,
    r_start,
    r_end,
    phase=0.0,
    core_alpha=250,
    halo_alpha=135,
    hot_head=True,
    head_size=2.4,
    margin=2,
):
    """Draw a crisp straight radial White Phosphorus smoke trail with realistic wispy smoke texture.

    - Straight radial trajectory `(cos deg, sin deg)` from `r_start` to `r_end`.
    - Subtle wispy smoke puffiness modulated along the straight axis so it reads unmistakably as
      dense white phosphorus smoke (`하얀색 직선 연기`) rather than a thin wire.
    """
    if r_end <= r_start + 0.5:
        return
    rad = math.radians(deg)
    ca, sa = math.cos(rad), math.sin(rad)
    length = r_end - r_start

    x0, y0 = cx + ca * r_start, cy + sa * r_start
    x1, y1 = cx + ca * r_end, cy + sa * r_end
    pad = 3
    min_x = max(margin, int(math.floor(min(x0, x1))) - pad)
    max_x = min(NATIVE - margin - 1, int(math.ceil(max(x0, x1))) + pad)
    min_y = max(margin, int(math.floor(min(y0, y1))) - pad)
    max_y = min(NATIVE - margin - 1, int(math.ceil(max(y0, y1))) + pad)

    # Pass 1: Wispy white-ivory smoke sheath hugging the straight line
    if halo_alpha > 0:
        for y in range(min_y, max_y + 1):
            for x in range(min_x, max_x + 1):
                dx, dy = x - cx, y - cy
                along = dx * ca + dy * sa
                if along < r_start or along > r_end:
                    continue
                perp = abs(-dx * sa + dy * ca)
                t = (along - r_start) / length
                taper = 0.48 + 0.52 * (t ** 0.7)
                # Gentle wispy smoke width ripple along the straight line
                w_sheath = 1.25 + 0.42 * (0.5 + 0.5 * math.sin(along * 1.25 + phase))
                if perp <= 0.68:
                    put_px(arr, x, y, 'W', int(core_alpha * taper), margin=margin)
                elif perp <= w_sheath:
                    col = 'W' if perp <= 0.98 else ('IV' if t > 0.55 else 'S1')
                    put_px(arr, x, y, col, int(halo_alpha * taper * (1.15 - 0.35 * (perp / w_sheath))), margin=margin)

    # Pass 2: Guaranteed unbroken straight 1px pure-white (#ffffff) smoke spine
    steps = max(4, int(math.ceil(length * 3.0)))
    for s in range(steps + 1):
        t = s / float(steps)
        r = r_start + length * t
        px = cx + ca * r
        py = cy + sa * r
        taper = 0.55 + 0.45 * (t ** 0.65)
        put_px(arr, px, py, 'W', int(core_alpha * taper), margin=margin)

    # Pass 3: Large blazing burning phosphorus fireball head at tip!
    if hot_head:
        hx, hy = x1, y1
        ir = int(math.ceil(head_size)) + 1
        for dy in range(-ir, ir + 1):
            for dx in range(-ir, ir + 1):
                d = math.hypot(dx, dy)
                if d <= head_size * 0.44:
                    put_px(arr, hx + dx, hy + dy, 'W', 255, margin=margin)
                elif d <= head_size * 0.74:
                    put_px(arr, hx + dx, hy + dy, 'Y1', 255, margin=margin)
                elif d <= head_size:
                    put_px(arr, hx + dx, hy + dy, 'O1' if d <= head_size * 0.88 else 'O2', 255, margin=margin)
        # Fiery trailing wake along the ray behind the head
        for back, ck in ((1.6, 'Y1'), (2.8, 'O1'), (3.8, 'O2')):
            if r_end - back > r_start:
                put_px(arr, cx + ca * (r_end - back), cy + sa * (r_end - back), ck, 255, margin=margin)


def _single_flame_lobe(arr, bx, by, height, half_w, lean=0.4):
    """Render a single bold pixel-art flame tongue (white-hot base -> yellow -> orange -> crimson tip)."""
    ibx, iby = int(math.floor(bx + 0.5)), int(math.floor(by + 0.5))
    h = max(3, int(round(height)))
    for dy_up in range(-2, h + 1):
        t = max(0.0, dy_up / float(h))
        y = iby - dy_up
        x_center = ibx + lean * (t ** 1.25) + 0.55 * math.sin(t * math.pi * 1.6)
        if dy_up < 0:
            w = half_w * (0.88 if dy_up == -1 else 0.58)
        elif t < 0.30:
            w = half_w * (0.86 + 0.14 * (t / 0.30))
        else:
            w = half_w * max(0.0, 1.0 - ((t - 0.30) / 0.70) ** 0.88)

        xmin = int(math.floor(x_center - w - 0.5))
        xmax = int(math.ceil(x_center + w + 0.5))
        for x in range(xmin, xmax + 1):
            dist = abs(x - x_center)
            if dist > w + 0.20:
                continue
            nd = dist / max(0.35, w)
            if t < 0.30 and nd < 0.46:
                col = 'W'
            elif t < 0.56 and nd < 0.62:
                col = 'Y1'
            elif t < 0.74 and nd < 0.76:
                col = 'Y2' if t < 0.48 else 'O1'
            elif t < 0.89:
                col = 'O1' if nd < 0.48 else 'O2'
            else:
                col = 'O2' if nd < 0.52 else 'R1'
            put_px(arr, x, y, col, 255)


def draw_big_blaze(arr, bx, by, scale=1.0, lean=0.5, ember_top=True):
    """Draw a large, roaring multi-tongued incendiary blaze (큼직한 백린 불꽃 클러스터).

    Combines two flanking secondary flame tongues + a tall central roaring flame tongue
    so the fire has unmistakable volume, silhouette, and white-hot phosphorus core!
    """
    main_h = max(4.0, 9.5 * scale)
    main_hw = max(1.6, 3.3 * scale)
    if scale >= 0.62:
        # Left & right flanking flame tongues painted first, then central tall tongue
        side_off = max(1.5, 2.2 * scale)
        _single_flame_lobe(arr, bx - side_off, by + 0.5, main_h * 0.64, main_hw * 0.66, lean=lean - 0.7)
        _single_flame_lobe(arr, bx + side_off, by + 0.5, main_h * 0.68, main_hw * 0.66, lean=lean + 0.7)
    _single_flame_lobe(arr, bx, by, main_h, main_hw, lean=lean)

    if ember_top and main_h >= 6.0:
        tx = int(math.floor(bx + lean + 0.5))
        ty = int(math.floor(by - main_h - 1.5))
        put_px(arr, tx, ty, 'Y1', 255)
        put_px(arr, tx + (1 if lean >= 0 else -1), ty - 1, 'O2', 255)


def draw_spark(arr, x, y, hot=True):
    """Draw an incandescent 2x2 / 3px phosphorus spark."""
    ix, iy = int(math.floor(x + 0.5)), int(math.floor(y + 0.5))
    put_px(arr, ix, iy, 'W' if hot else 'Y1', 255)
    put_px(arr, ix + 1, iy, 'Y1' if hot else 'O1', 255)
    put_px(arr, ix, iy + 1, 'O1' if hot else 'O2', 255)


def draw_wp_grenade(arr, cx=32, cy=34, primed=False):
    """Draw a stout M34-style ribbed White Phosphorus grenade canister (1px #000000 outline + yellow/amber WP band)."""
    g = [[None for _ in range(NATIVE)] for _ in range(NATIVE)]

    def p(x, y, k):
        if 2 <= x < NATIVE - 2 and 2 <= y < NATIVE - 2:
            g[y][x] = k

    lever_shift = -1 if primed else 0
    for x in range(cx - 2, cx + 3):
        p(x, cy - 9, 'M1' if x <= cx else 'M2')
        p(x, cy - 8, 'M2' if x <= cx else 'G3')
    p(cx - 4 + lever_shift, cy - 9 + lever_shift, 'M1')
    p(cx - 5 + lever_shift, cy - 8 + lever_shift, 'M1')
    p(cx - 4 + lever_shift, cy - 7 + lever_shift, 'M2')
    for dy in range(-8, 3):
        lx = cx + 6 + (1 if (primed and dy > -4) else 0)
        p(lx, cy + dy, 'M1' if dy < -3 else 'M2')

    for y in range(cy - 7, cy + 8):
        if y in (cy - 7, cy + 7):
            w = 4
        elif y in (cy - 3, cy + 3):
            w = 5
        else:
            w = 6
        for x in range(cx - w, cx + w + 1):
            if cy - 2 <= y <= cy + 1:
                if primed:
                    col = 'W' if abs(x - (cx - 1)) <= 2 else ('Y1' if x <= cx + 3 else 'O1')
                else:
                    col = 'Y1' if x < cx - 2 else ('Y2' if x <= cx + 2 else 'O1')
            elif y in (cy - 3, cy + 3):
                col = ('Y1' if abs(x - cx) <= 2 else 'O2') if primed else ('G3' if x <= cx + 2 else 'G4')
            else:
                col = 'G1' if x < cx - 2 else ('G2' if x <= cx + 2 else ('G3' if x <= cx + 4 else 'G4'))
            p(x, y, col)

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
                put_px(arr, x, y, g[y][x], 255)


def build_frame(idx):
    arr = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)

    if idx == 0:
        # f0: WP Grenade lands; straight white smoke jet + fuse ignition flame!
        draw_origin_puff(arr, CX, CY + 8, 5.8, peak_alpha=125, warm_core=False)
        draw_straight_wp_smoke_ray(
            arr, CX, CY - 8, -90.0, 1.0, 13.5, phase=0.3, core_alpha=240, halo_alpha=120, hot_head=False
        )
        draw_straight_wp_smoke_ray(
            arr, CX, CY - 8, -62.0, 1.5, 9.5, phase=1.2, core_alpha=205, halo_alpha=95, hot_head=False
        )
        draw_wp_grenade(arr, CX, CY, primed=False)
        # Bright fuse ignition flame right on top of fuse!
        draw_big_blaze(arr, CX, CY - 9, scale=0.58, lean=0.3, ember_top=True)
        draw_spark(arr, CX - 6, CY - 13, hot=True)
        draw_spark(arr, CX + 6, CY - 12, hot=False)

    elif idx == 1:
        # f1: Canister ruptures! 8 straight white smoke rays shoot out + roaring fiery rupture jets!
        draw_origin_puff(arr, CX, CY, 8.2, peak_alpha=195, warm_core=True)
        for deg, r_max, ph in PRIMARY_RAYS:
            r1 = r_max * 0.68
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 4.0, r1, phase=ph, core_alpha=250, halo_alpha=130, hot_head=True, head_size=2.3
            )
        draw_wp_grenade(arr, CX, CY, primed=True)
        # Roaring flames bursting out of top/sides of the cracking grenade!
        draw_big_blaze(arr, CX, CY - 6, scale=0.72, lean=-0.3, ember_top=True)
        draw_big_blaze(arr, CX - 6, CY + 1, scale=0.58, lean=-0.8, ember_top=False)
        draw_big_blaze(arr, CX + 6, CY + 1, scale=0.58, lean=0.8, ember_top=False)

    elif idx == 2:
        # f2: OMNIDIRECTIONAL STRAIGHT WP BURST! 18 straight white smoke streaks + BIG central fireball & blazing heads!
        draw_origin_puff(arr, CX, CY, 8.5, peak_alpha=240, warm_core=True)
        for deg, r_max, ph in SECONDARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 2.5, r_max * 0.80, phase=ph, core_alpha=235, halo_alpha=115, hot_head=True, head_size=2.1
            )
        for deg, r_max, ph in PRIMARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 2.0, r_max * 0.88, phase=ph, core_alpha=255, halo_alpha=145, hot_head=True, head_size=2.8
            )
        # Big roaring central phosphorus fireball at the burst vertex!
        draw_big_blaze(arr, CX, CY + 3, scale=1.05, lean=0.2, ember_top=True)

    elif idx == 3:
        # f3: FULL-SPAN STRAIGHT WHITE SMOKE RAYS + LARGE ROARING FLAMES!
        draw_origin_puff(arr, CX, CY, 6.8, peak_alpha=220, warm_core=True)
        for k, (deg, r_max, ph) in enumerate(SECONDARY_RAYS):
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 2.8, r_max * 0.96, phase=ph, core_alpha=230, halo_alpha=115, hot_head=True, head_size=2.0
            )
        for deg, r_max, ph in PRIMARY_RAYS:
            r_end = r_max * 0.98
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 2.2, r_end, phase=ph, core_alpha=255, halo_alpha=145, hot_head=False
            )
            rad = math.radians(deg)
            fx = CX + math.cos(rad) * (r_end - 1.2)
            fy = CY + math.sin(rad) * (r_end - 1.2) + 1.5
            lean = -0.7 if math.cos(rad) < -0.2 else (0.7 if math.cos(rad) > 0.2 else 0.2)
            draw_big_blaze(arr, fx, fy, scale=0.88, lean=lean, ember_top=True)
        # Central roaring phosphorus fire still blazing at burst center!
        draw_big_blaze(arr, CX, CY + 2, scale=0.82, lean=-0.3, ember_top=False)

    elif idx == 4:
        # f4: PEAK STRAIGHT WHITE SMOKE WEB & MASSIVE ROARING FLAMES AROUND ALL 8 DIRECTIONS!
        draw_origin_puff(arr, CX, CY, 5.6, peak_alpha=190, warm_core=True)
        for k, (deg, r_max, ph) in enumerate(SECONDARY_RAYS):
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 3.8, r_max, phase=ph, core_alpha=210, halo_alpha=100, hot_head=False
            )
            rad = math.radians(deg)
            if k % 2 == 0:
                # Mid-ring secondary flames along interleaved straight rays!
                mx = CX + math.cos(rad) * (r_max * 0.68)
                my = CY + math.sin(rad) * (r_max * 0.68) + 1.2
                draw_big_blaze(arr, mx, my, scale=0.66, lean=0.4, ember_top=False)
            else:
                draw_spark(arr, CX + math.cos(rad) * r_max, CY + math.sin(rad) * r_max, hot=True)

        for deg, r_max, ph in PRIMARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 3.0, r_max, phase=ph, core_alpha=245, halo_alpha=135, hot_head=False
            )
            rad = math.radians(deg)
            fx = CX + math.cos(rad) * (r_max - 1.5)
            fy = CY + math.sin(rad) * (r_max - 1.5) + 1.8
            lean = -0.8 if math.cos(rad) < -0.2 else (0.8 if math.cos(rad) > 0.2 else 0.3)
            # HUGE roaring multi-tongued phosphorus blaze at every primary ray impact!
            sc = 0.92 if deg == -90.0 else 1.06
            draw_big_blaze(arr, fx, fy, scale=sc, lean=lean, ember_top=True)

    elif idx == 5:
        # f5: Straight white smoke streaks linger & thin from center while LARGE FLAMES keep roaring!
        draw_origin_puff(arr, CX, CY, 4.0, peak_alpha=135, warm_core=False)
        for k, (deg, r_max, ph) in enumerate(SECONDARY_RAYS):
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 7.5, r_max, phase=ph, core_alpha=160, halo_alpha=72, hot_head=False
            )
            if k in (1, 5):
                rad = math.radians(deg)
                draw_big_blaze(
                    arr, CX + math.cos(rad) * (r_max * 0.72), CY + math.sin(rad) * (r_max * 0.72) + 1.2,
                    scale=0.58, lean=-0.4, ember_top=False,
                )

        for deg, r_max, ph in PRIMARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 6.0, r_max, phase=ph, core_alpha=205, halo_alpha=98, hot_head=False
            )
            rad = math.radians(deg)
            fx = CX + math.cos(rad) * (r_max - 1.5)
            fy = CY + math.sin(rad) * (r_max - 1.5) + 1.8
            lean = -0.6 if math.cos(rad) < -0.2 else (0.6 if math.cos(rad) > 0.2 else -0.3)
            sc = 0.84 if deg == -90.0 else 0.92
            draw_big_blaze(arr, fx, fy, scale=sc, lean=lean, ember_top=True)

    elif idx == 6:
        # f6: Thinning straight radial white smoke traces + medium flickering flames & rising sparks
        for deg, r_max, ph in SECONDARY_RAYS[::2]:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 12.5, r_max, phase=ph, core_alpha=105, halo_alpha=45, hot_head=False
            )
        for deg, r_max, ph in PRIMARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 10.5, r_max, phase=ph, core_alpha=145, halo_alpha=64, hot_head=False
            )
            rad = math.radians(deg)
            fx = CX + math.cos(rad) * (r_max - 1.5)
            fy = CY + math.sin(rad) * (r_max - 1.5) + 1.4
            lean = -0.5 if math.cos(rad) < -0.2 else 0.5
            draw_big_blaze(arr, fx, fy, scale=0.66, lean=lean, ember_top=True)

    elif idx == 7:
        # f7: Faint linear white smoke remnants & dying residual flame licks + embers
        for deg, r_max, ph in PRIMARY_RAYS:
            draw_straight_wp_smoke_ray(
                arr, CX, CY, deg, 15.5, r_max - 0.8, phase=ph, core_alpha=80, halo_alpha=30, hot_head=False
            )
            rad = math.radians(deg)
            fx = CX + math.cos(rad) * (r_max - 1.5)
            fy = CY + math.sin(rad) * (r_max - 1.5) + 1.0
            _single_flame_lobe(arr, fx, fy, height=4, half_w=1.5, lean=0.3)

    return Image.fromarray(arr, mode='RGBA').resize((CELL, CELL), Image.Resampling.NEAREST)


def make_mini_burn_badge(sz=48):
    """Build a crisp pixel-art burning flame overlay for the battlefield demo GIF."""
    a = np.zeros((16, 16, 4), dtype=np.uint8)
    pts = [
        (7, 14, 'W'), (8, 14, 'W'), (7, 13, 'W'), (8, 13, 'W'), (6, 13, 'Y1'), (9, 13, 'Y1'),
        (5, 14, 'Y1'), (10, 14, 'Y1'), (5, 13, 'O1'), (10, 13, 'O1'),
        (6, 12, 'Y1'), (7, 12, 'W'), (8, 12, 'Y1'), (9, 12, 'Y2'),
        (4, 12, 'O2'), (5, 12, 'O1'), (10, 12, 'O1'), (11, 12, 'O2'),
        (5, 11, 'O1'), (6, 11, 'Y1'), (7, 11, 'Y1'), (8, 11, 'Y2'), (9, 11, 'O1'), (10, 11, 'O2'),
        (5, 10, 'O2'), (6, 10, 'Y2'), (7, 10, 'Y1'), (8, 10, 'O1'), (9, 10, 'O2'),
        (6, 9, 'O1'), (7, 9, 'Y2'), (8, 9, 'O1'), (9, 9, 'R1'),
        (6, 8, 'O2'), (7, 8, 'O1'), (8, 8, 'O2'), (4, 10, 'R1'),
        (7, 7, 'O2'), (8, 6, 'R1'), (7, 5, 'Y1'),
    ]
    for x, y, k in pts:
        r, g, b = RGB[k]
        a[y, x] = (r, g, b, 240)
    return Image.fromarray(a, mode='RGBA').resize((sz, sz), Image.Resampling.NEAREST)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_frame(i) for i in range(FRAMES)]

    # 1) Save 8-frame horizontal VFX sprite sheet (4096x512)
    sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet_path = os.path.join(dst_dir, 'WhitePhosphorusGrenadeSheet.png')
    sheet.save(sheet_path)
    print('wrote', sheet_path, sheet.size)

    # 2) Save 2x4 labeled contact sheet preview
    tile = 200
    pad = 8
    header = 28
    pw = pad + 4 * (tile + pad)
    ph = header + 2 * (tile + 20 + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (22, 24, 32, 255))
    draw = ImageDraw.Draw(prev)
    draw.text(
        (10, 6),
        'White Phosphorus Grenade VFX (Omnidirectional Straight White Smoke & Big Flames) - 8 Frames',
        fill=(255, 235, 160, 255),
    )
    labels = [
        'f0: Drop & Fuse Blaze',
        'f1: 8-Way Rupture',
        'f2: Straight WP Burst!',
        'f3: Smoke Rays & Blazes',
        'f4: Peak Rays & Big Fire',
        'f5: Roaring WP Flames',
        'f6: Thinning Rays & Fire',
        'f7: Ray & Flame Fade',
    ]
    for i, fr in enumerate(frames):
        r, c = divmod(i, 4)
        cx = pad + c * (tile + pad)
        cy = header + r * (tile + 20 + pad)
        draw.text((cx + 4, cy), labels[i], fill=(245, 230, 205, 255))
        bg = Image.new('RGBA', (tile, tile), (34, 38, 50, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, cy + 16))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 3) Standalone dark-bg GIF
    dark_gif = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (28, 32, 42, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST))
        dark_gif.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=96))
    blank = Image.new('RGBA', (256, 256), (28, 32, 42, 255)).convert('P', palette=Image.Palette.ADAPTIVE, colors=96)
    dark_gif.extend([blank, blank])
    dark_gif_path = os.path.join(dst_dir, 'wp_grenade_dark.gif')
    dark_gif[0].save(
        dark_gif_path,
        save_all=True,
        append_images=dark_gif[1:],
        duration=[95, 95, 80, 85, 90, 90, 90, 90, 160, 160],
        loop=0,
        disposal=2,
    )
    print('wrote', dark_gif_path)

    # 4) Battlefield nearby-summons demo GIF
    bw, bh = 380, 230
    orc_p = os.path.join(ROOT, 'Assets', 'Unit', 'OrcWarrior', 'Idle.png')
    gob_p = os.path.join(ROOT, 'Assets', 'Unit', 'Goblin', 'Idle.png')
    skel_p = os.path.join(ROOT, 'Assets', 'Unit', 'Skeleton', 'Idle.png')

    def load_u(p, sz):
        if not os.path.exists(p):
            return None
        return Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL)).resize((sz, sz), Image.Resampling.NEAREST)

    u_orc = load_u(orc_p, 118)
    u_gob = load_u(gob_p, 118)
    u_skel = load_u(skel_p, 118)
    burn_ov = make_mini_burn_badge(50)

    board_gif = []
    for t in range(10):
        im = Image.new('RGBA', (bw, bh), (32, 36, 46, 255))
        d = ImageDraw.Draw(im)
        tw, th, gap = 66, 66, 6
        gx0 = (bw - (5 * tw + 4 * gap)) // 2
        gy0 = (bh - (2 * th + gap)) // 2 + 12
        for row in range(2):
            for col in range(5):
                x0 = gx0 + col * (tw + gap)
                y0 = gy0 + row * (th + gap)
                scorched = (t >= 3) and (1 <= col <= 3)
                fill = (78, 56, 48, 255) if scorched else ((50, 56, 70, 255) if (row + col) % 2 == 0 else (44, 50, 62, 255))
                outline = (225, 135, 65, 255) if scorched else (78, 88, 108, 255)
                d.rectangle([x0, y0, x0 + tw, y0 + th], fill=fill, outline=outline)

        placements = [(1, 0, u_gob), (2, 0, u_orc), (3, 1, u_skel)]
        for col, row, uim in placements:
            if uim is not None:
                ux = gx0 + col * (tw + gap) + (tw - 118) // 2
                uy = gy0 + row * (th + gap) + th - 114
                im.alpha_composite(uim, (ux, uy))
                if t >= 4:
                    bob = -2 if (t % 2 == 0) else 0
                    im.alpha_composite(burn_ov, (ux + 34, uy + 56 + bob))

        if t < FRAMES:
            vfx_sz = 236
            vfx = frames[t].resize((vfx_sz, vfx_sz), Image.Resampling.NEAREST)
            cx_b = gx0 + 2 * (tw + gap) + tw // 2
            cy_b = gy0 + th + gap // 2 - 6
            im.alpha_composite(vfx, (cx_b - vfx_sz // 2, cy_b - vfx_sz // 2))

        board_gif.append(im.convert('P', palette=Image.Palette.ADAPTIVE, colors=128))

    board_gif_path = os.path.join(dst_dir, 'wp_grenade_board.gif')
    board_gif[0].save(
        board_gif_path,
        save_all=True,
        append_images=board_gif[1:],
        duration=[95, 95, 80, 85, 90, 90, 90, 90, 180, 180],
        loop=0,
        disposal=2,
    )
    print('wrote', board_gif_path)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
