#!/usr/bin/env python3
"""EMP 폭발(EMP Explosion) VFX 애니메이션 스프라이트 시트 생성기.

참고 기준:
- Assets/Project333/Resources/Project333/CardArtwork/EMP.png
  (구리 코일이 감긴 둥근 돔형 강철 EMP 발생기 + 시안·블루·화이트 전자기 충격파 링 + 톱니 번개 아크)
- 64x64 네이티브 캔버스 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- 8프레임 가로 시트 (4096x512), ENDESGA 64 팔레트, 이진 알파(0/255), 셀 경계 여백 확보

사용:
  py Tools/Art/PixelStyle/Vfx/Emp/emp_explosion_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/EmpVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'EmpVfx')

NATIVE = 64
SCALE = 8
CELL = 512
FRAMES = 8
CX, CY = 32, 32

# Strictly ENDESGA 64 + #000000 outline (16 colors total)
COL = {
    'K': (0x00, 0x00, 0x00),  # crisp 1px canister outline
    # Electric EMP cyan-blue-white ramp
    'W': (0xff, 0xff, 0xff),  # blinding white core / lightning center
    'C1': (0x94, 0xfd, 0xff), # bright ice-cyan plasma
    'C2': (0x0c, 0xf1, 0xff), # vivid electric cyan
    'C3': (0x00, 0xcd, 0xf9), # bright electric blue-cyan
    'C4': (0x00, 0x98, 0xdc), # mid sci-fi blue
    'C5': (0x00, 0x69, 0xaa), # deep EMP wave blue
    'C6': (0x00, 0x39, 0x6d), # outer dark electric blue
    # EMP Canister steel hull (matches CardArtwork/EMP.png)
    'S1': (0xc7, 0xcf, 0xdd), # steel highlight
    'S2': (0x92, 0xa1, 0xb9), # steel light
    'S3': (0x65, 0x73, 0x92), # steel mid
    'S4': (0x42, 0x4c, 0x6e), # steel shadow
    'S5': (0x2a, 0x2f, 0x4e), # steel deep shadow
    # Wrapped copper/bronze induction coils (matches CardArtwork/EMP.png)
    'B1': (0xf6, 0xca, 0x9f), # bright copper specular
    'B2': (0xed, 0xab, 0x50), # gold-copper highlight
    'B3': (0xe0, 0x74, 0x38), # mid copper coil
    'B4': (0x8a, 0x48, 0x36), # dark bronze coil shadow
}


def new_grid():
    return [[None for _ in range(NATIVE)] for _ in range(NATIVE)]


def pset(g, x, y, col):
    ix, iy = int(round(x)), int(round(y))
    if 2 <= ix < NATIVE - 2 and 2 <= iy < NATIVE - 2:
        g[iy][ix] = col


def pset_raw(g, x, y, col):
    ix, iy = int(round(x)), int(round(y))
    if 1 <= ix < NATIVE - 1 and 1 <= iy < NATIVE - 1:
        g[iy][ix] = col


def fill_rect(g, x0, y0, x1, y1, col):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            pset(g, x, y, col)


def draw_ring(g, cx, cy, r_inner, r_outer, col, aspect_y=1.0, gap_fn=None):
    """Draw a crisp pixel ring (circle or elliptical perspective shockwave)."""
    rx_max = int(math.ceil(r_outer)) + 1
    ry_max = int(math.ceil(r_outer * aspect_y)) + 1
    for dy in range(-ry_max, ry_max + 1):
        for dx in range(-rx_max, rx_max + 1):
            ny = dy / aspect_y if aspect_y != 0 else dy
            dist = math.hypot(dx, ny)
            if r_inner <= dist <= r_outer:
                if gap_fn is not None:
                    ang = math.atan2(ny, dx)
                    if not gap_fn(ang, dist):
                        continue
                pset(g, cx + dx, cy + dy, col)


def fill_disc(g, cx, cy, r, col, aspect_y=1.0):
    rx_max = int(math.ceil(r)) + 1
    ry_max = int(math.ceil(r * aspect_y)) + 1
    for dy in range(-ry_max, ry_max + 1):
        for dx in range(-rx_max, rx_max + 1):
            ny = dy / aspect_y if aspect_y != 0 else dy
            if dx * dx + ny * ny <= r * r + 0.2:
                pset(g, cx + dx, cy + dy, col)


def draw_bolt(g, pts, col_outer, col_core=None):
    """Draw a crisp jagged pixel lightning bolt along polyline points."""
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        steps = max(abs(x1 - x0), abs(y1 - y0), 1)
        for s in range(steps + 1):
            t = s / float(steps)
            x = int(round(x0 + (x1 - x0) * t))
            y = int(round(y0 + (y1 - y0) * t))
            if col_outer:
                for ox, oy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                    if ox == 0 or oy == 0:
                        if (ox == 0 and oy == 0) or (col_core is not None):
                            pset(g, x + ox, y + oy, col_outer)
            if col_core:
                pset(g, x, y, col_core)
            else:
                pset(g, x, y, col_outer)


def add_outline(g, target_cols):
    """Add crisp 1px #000000 outline ONLY around canister pixels in target_cols."""
    to_outline = []
    for y in range(2, NATIVE - 2):
        for x in range(2, NATIVE - 2):
            if g[y][x] is not None:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                if g[y + dy][x + dx] in target_cols:
                    to_outline.append((x, y))
                    break
    for x, y in to_outline:
        g[y][x] = 'K'


CANISTER_COLS = {'S1', 'S2', 'S3', 'S4', 'S5', 'B1', 'B2', 'B3', 'B4'}


def draw_emp_canister(g, cx=32, cy=33, charge=0):
    """Draw the iconic EMP cylinder with dome cap, 3 cyan LEDs, and 2 copper coils (matches CardArtwork/EMP.png).

    charge=0: normal armed canister
    charge=1: glowing coils & LEDs overcharging
    charge=2: blinding cyan-white silhouette flash during detonation
    """
    cg = new_grid()
    # Dimensions: 14px wide (cx-7..cx+6), 22px tall (cy-11..cy+10)
    # 1) Rounded steel dome top (y = cy-11..cy-7)
    fill_rect(cg, cx - 3, cy - 11, cx + 2, cy - 11, 'S2')
    fill_rect(cg, cx - 5, cy - 10, cx + 4, cy - 9, 'S3')
    fill_rect(cg, cx - 4, cy - 10, cx + 1, cy - 9, 'S2')
    fill_rect(cg, cx - 2, cy - 10, cx, cy - 10, 'S1')
    fill_rect(cg, cx - 5, cy - 8, cx + 4, cy - 8, 'S4')

    # 2) Upper cylindrical body & 3 glowing cyan LED slits (y = cy-7..cy-2)
    for y in range(cy - 7, cy - 1):
        fill_rect(cg, cx - 6, y, cx + 5, y, 'S4')
        fill_rect(cg, cx - 5, y, cx + 3, y, 'S3')
        fill_rect(cg, cx - 4, y, cx + 1, y, 'S2')
        pset(cg, cx - 2, y, 'S1')
        pset(cg, cx + 4, y, 'S5')
        pset(cg, cx + 5, y, 'S5')
    # Dark panel seam & 3 cyan LEDs at y = cy-5
    fill_rect(cg, cx - 6, cy - 6, cx + 5, cy - 6, 'S5')
    led_col = 'W' if charge >= 1 else 'C2'
    pset(cg, cx - 2, cy - 4, led_col)
    pset(cg, cx, cy - 4, 'W' if charge >= 1 else 'C1')
    pset(cg, cx + 2, cy - 4, led_col)

    # 3) Lower cylindrical core (y = cy-1..cy+9)
    for y in range(cy - 1, cy + 10):
        fill_rect(cg, cx - 6, y, cx + 5, y, 'S4')
        fill_rect(cg, cx - 5, y, cx + 3, y, 'S3')
        fill_rect(cg, cx - 4, y, cx + 1, y, 'S2')
        pset(cg, cx - 2, y, 'S1')
        pset(cg, cx + 4, y, 'S5')
        pset(cg, cx + 5, y, 'S5')
    # Bottom beveled rim
    fill_rect(cg, cx - 5, cy + 9, cx + 4, cy + 9, 'S4')
    fill_rect(cg, cx - 4, cy + 10, cx + 3, cy + 10, 'S5')

    # 4) TWO WRAPPED COPPER/BRONZE INDUCTION COILS (y = cy-1..cy+1 and y = cy+3..cy+5)
    for coil_y in (cy, cy + 4):
        fill_rect(cg, cx - 7, coil_y, cx + 6, coil_y + 1, 'B3')
        fill_rect(cg, cx - 6, coil_y, cx + 3, coil_y, 'B2')
        fill_rect(cg, cx - 3, coil_y, cx, coil_y, 'B1' if charge == 0 else 'W')
        fill_rect(cg, cx - 7, coil_y + 1, cx + 6, coil_y + 1, 'B4')
        fill_rect(cg, cx - 5, coil_y + 1, cx + 2, coil_y + 1, 'B3')
        if charge >= 1:
            # Electric cyan energy arcing along coils
            pset(cg, cx - 7, coil_y, 'C1')
            pset(cg, cx + 6, coil_y, 'C1')
            pset(cg, cx - 1, coil_y, 'W')

    # Add crisp 1px black outline to canister before compositing onto VFX grid
    add_outline(cg, CANISTER_COLS | {'C1', 'C2', 'W'})

    # Composite onto main grid
    for y in range(NATIVE):
        for x in range(NATIVE):
            val = cg[y][x]
            if val is not None:
                if charge == 2:
                    # Bright cyan-white silhouette flash during peak detonation
                    g[y][x] = 'C2' if val == 'K' else ('W' if val in ('S1', 'S2', 'B1', 'B2', 'C1', 'C2', 'W') else 'C1')
                else:
                    g[y][x] = val


def build_frame(idx):
    g = new_grid()

    if idx == 0:
        # Frame 0: EMP canister drops/lands at center, tiny cyan charge sparks appear
        draw_ring(g, CX, CY + 9, 6.5, 9.5, 'C5', aspect_y=0.45)
        draw_ring(g, CX, CY + 9, 7.5, 8.8, 'C3', aspect_y=0.45)
        draw_emp_canister(g, CX, CY, charge=0)
        # Initial electric arcs near dome & coils
        draw_bolt(g, [(CX - 8, CY - 2), (CX - 11, CY - 5), (CX - 9, CY - 9)], 'C2', 'W')
        draw_bolt(g, [(CX + 7, CY + 2), (CX + 11, CY), (CX + 10, CY - 4)], 'C2', 'C1')
        for sx, sy, col in [(CX - 5, CY - 14, 'C1'), (CX + 6, CY - 13, 'C2'), (CX - 12, CY + 6, 'C2'), (CX + 12, CY + 5, 'C1')]:
            pset(g, sx, sy, col)

    elif idx == 1:
        # Frame 1: Overcharge! Upper electric halo ring + pulsing base ring + crackling coils
        # Upper vertical electric halo (directly echoes CardArtwork/EMP.png!)
        draw_ring(g, CX, CY - 8, 8.5, 11.2, 'C4')
        draw_ring(g, CX, CY - 8, 9.2, 10.6, 'C2')
        draw_ring(g, CX, CY - 8, 9.6, 10.1, 'W')
        # Ground electromagnetic charge ring
        draw_ring(g, CX, CY + 7, 10.0, 15.5, 'C5', aspect_y=0.52)
        draw_ring(g, CX, CY + 7, 11.2, 14.4, 'C2', aspect_y=0.52)
        draw_ring(g, CX, CY + 7, 12.2, 13.4, 'C1', aspect_y=0.52)
        draw_emp_canister(g, CX, CY, charge=1)
        # Crackling lightning branches shooting off the halo & base
        draw_bolt(g, [(CX - 9, CY - 14), (CX - 14, CY - 17), (CX - 17, CY - 14)], 'C2', 'W')
        draw_bolt(g, [(CX + 9, CY - 14), (CX + 14, CY - 18), (CX + 18, CY - 15)], 'C2', 'W')
        draw_bolt(g, [(CX - 11, CY + 2), (CX - 16, CY - 1), (CX - 19, CY + 3)], 'C3', 'C1')
        draw_bolt(g, [(CX + 10, CY + 1), (CX + 16, CY - 2), (CX + 19, CY + 2)], 'C3', 'C1')

    elif idx == 2:
        # Frame 2: DETONATION! Blinding electric cyan-white blast + explosive radial lightning!
        fill_disc(g, CX, CY, 18.0, 'C5')
        fill_disc(g, CX, CY, 15.0, 'C3')
        fill_disc(g, CX, CY, 12.0, 'C2')
        fill_disc(g, CX, CY, 9.0, 'C1')
        fill_disc(g, CX, CY, 6.2, 'W')
        # Razor outer EMP blast ring breaking out
        draw_ring(g, CX, CY, 16.5, 20.0, 'C4')
        draw_ring(g, CX, CY, 17.5, 19.2, 'C1')
        draw_ring(g, CX, CY, 18.0, 18.7, 'W')
        # Overcharged canister silhouette flash in the heart of the blast
        draw_emp_canister(g, CX, CY, charge=2)
        # 8 jagged radial lightning arcs lashing outward!
        bolts = [
            [(CX, CY - 10), (CX - 2, CY - 17), (CX + 2, CY - 23), (CX, CY - 27)],
            [(CX, CY + 10), (CX + 3, CY + 17), (CX - 2, CY + 22), (CX + 1, CY + 27)],
            [(CX - 10, CY), (CX - 17, CY - 3), (CX - 23, CY + 2), (CX - 28, CY - 1)],
            [(CX + 10, CY), (CX + 17, CY + 2), (CX + 23, CY - 2), (CX + 28, CY + 1)],
            [(CX - 8, CY - 8), (CX - 15, CY - 13), (CX - 19, CY - 19), (CX - 23, CY - 22)],
            [(CX + 8, CY - 8), (CX + 14, CY - 14), (CX + 20, CY - 17), (CX + 23, CY - 22)],
            [(CX - 8, CY + 8), (CX - 14, CY + 14), (CX - 20, CY + 16), (CX - 23, CY + 22)],
            [(CX + 8, CY + 8), (CX + 15, CY + 12), (CX + 19, CY + 19), (CX + 23, CY + 22)],
        ]
        for pts in bolts:
            draw_bolt(g, pts, 'C2', 'W')

    elif idx == 3:
        # Frame 3: Massive concentric EMP shockwave expanding rapidly (r=18..25) + secondary inner pulse!
        # Outer main EMP wave ring
        draw_ring(g, CX, CY, 17.5, 25.0, 'C6')
        draw_ring(g, CX, CY, 18.5, 24.0, 'C4')
        draw_ring(g, CX, CY, 19.6, 23.0, 'C2')
        draw_ring(g, CX, CY, 20.6, 22.1, 'C1')
        draw_ring(g, CX, CY, 21.0, 21.7, 'W')
        # Secondary inner ripple ring
        draw_ring(g, CX, CY, 9.5, 13.0, 'C4')
        draw_ring(g, CX, CY, 10.5, 12.1, 'C1')
        draw_ring(g, CX, CY, 11.0, 11.6, 'W')
        # Center flash core
        fill_disc(g, CX, CY, 5.2, 'C2')
        fill_disc(g, CX, CY, 3.2, 'C1')
        fill_disc(g, CX, CY, 1.8, 'W')
        # Jagged EMP lightning arcs bridging inner & outer rings
        arcs = [
            [(CX - 10, CY - 4), (CX - 16, CY - 7), (CX - 21, CY - 4), (CX - 27, CY - 8)],
            [(CX + 10, CY + 3), (CX + 16, CY + 7), (CX + 22, CY + 4), (CX + 27, CY + 9)],
            [(CX - 3, CY - 10), (CX + 2, CY - 16), (CX - 3, CY - 22), (CX + 2, CY - 28)],
            [(CX + 4, CY + 10), (CX - 2, CY + 16), (CX + 3, CY + 22), (CX - 2, CY + 28)],
            [(CX - 8, CY + 8), (CX - 13, CY + 14), (CX - 18, CY + 13), (CX - 22, CY + 19)],
            [(CX + 8, CY - 8), (CX + 14, CY - 12), (CX + 17, CY - 18), (CX + 22, CY - 20)],
        ]
        for pts in arcs:
            draw_bolt(g, pts, 'C2', 'W')

    elif idx == 4:
        # Frame 4: Full battlefield EMP pulse wave (r=23..29) + crackling inner echo ring (r=14..17)!
        draw_ring(g, CX, CY, 23.0, 29.0, 'C6')
        draw_ring(g, CX, CY, 24.0, 28.2, 'C5')
        draw_ring(g, CX, CY, 24.8, 27.4, 'C3')
        draw_ring(g, CX, CY, 25.5, 26.8, 'C2')
        draw_ring(g, CX, CY, 25.9, 26.4, 'W')
        # Inner echo wave
        draw_ring(g, CX, CY, 13.5, 16.5, 'C5')
        draw_ring(g, CX, CY, 14.3, 15.8, 'C2')
        draw_ring(g, CX, CY, 14.8, 15.3, 'C1')
        # Crackling central electric discharge star (smooth continuity from f3 core -> f5 bolt!)
        fill_disc(g, CX, CY, 3.4, 'C3')
        fill_disc(g, CX, CY, 2.0, 'C1')
        draw_bolt(g, [(CX - 7, CY - 3), (CX - 2, CY - 1), (CX + 2, CY + 2), (CX + 8, CY + 4)], 'C2', 'W')
        draw_bolt(g, [(CX - 3, CY + 7), (CX - 1, CY + 2), (CX + 2, CY - 2), (CX + 4, CY - 8)], 'C2', 'W')
        # Electric arcs snapping along the outer shockwave
        arcs = [
            [(CX - 24, CY - 10), (CX - 27, CY - 3), (CX - 25, CY + 5), (CX - 28, CY + 11)],
            [(CX + 24, CY - 11), (CX + 27, CY - 2), (CX + 25, CY + 6), (CX + 27, CY + 12)],
            [(CX - 12, CY - 24), (CX - 3, CY - 27), (CX + 5, CY - 25), (CX + 12, CY - 27)],
            [(CX - 11, CY + 24), (CX - 2, CY + 27), (CX + 6, CY + 25), (CX + 13, CY + 26)],
            [(CX - 14, CY - 10), (CX - 19, CY - 15), (CX - 22, CY - 14)],
            [(CX + 14, CY + 9), (CX + 19, CY + 15), (CX + 22, CY + 13)],
        ]
        for pts in arcs:
            draw_bolt(g, pts, 'C3', 'W')

    elif idx == 5:
        # Frame 5: Outer EMP ring fracturing into electric arc segments + violent static discharge
        def arc_gaps(ang, dist):
            return math.sin(ang * 5.0 + 0.4) > -0.15
        draw_ring(g, CX, CY, 25.5, 29.2, 'C5', gap_fn=arc_gaps)
        draw_ring(g, CX, CY, 26.4, 28.4, 'C2', gap_fn=arc_gaps)
        draw_ring(g, CX, CY, 27.0, 27.8, 'C1', gap_fn=arc_gaps)

        def inner_gaps(ang, dist):
            return math.cos(ang * 4.0 - 0.5) > 0.1
        draw_ring(g, CX, CY, 17.0, 19.5, 'C4', gap_fn=inner_gaps)
        draw_ring(g, CX, CY, 17.8, 18.8, 'C1', gap_fn=inner_gaps)

        # Residual crackling lightning zaps
        zaps = [
            [(CX - 19, CY - 16), (CX - 13, CY - 13), (CX - 15, CY - 8)],
            [(CX + 18, CY - 17), (CX + 14, CY - 11), (CX + 19, CY - 7)],
            [(CX - 20, CY + 14), (CX - 14, CY + 11), (CX - 12, CY + 17)],
            [(CX + 16, CY + 18), (CX + 12, CY + 13), (CX + 17, CY + 9)],
            [(CX - 5, CY - 6), (CX + 1, CY - 2), (CX - 2, CY + 4), (CX + 5, CY + 6)],
        ]
        for pts in zaps:
            draw_bolt(g, pts, 'C2', 'W')

    elif idx == 6:
        # Frame 6: Dissipating electric static sparks & fractured blue plasma wisps
        def sparse_gaps(ang, dist):
            return math.sin(ang * 7.0 + 1.2) > 0.45
        draw_ring(g, CX, CY, 27.0, 29.0, 'C5', gap_fn=sparse_gaps)
        draw_ring(g, CX, CY, 27.6, 28.4, 'C2', gap_fn=sparse_gaps)

        zaps = [
            [(CX - 14, CY - 11), (CX - 10, CY - 9), (CX - 12, CY - 6)],
            [(CX + 12, CY + 9), (CX + 16, CY + 11), (CX + 14, CY + 15)],
            [(CX + 9, CY - 14), (CX + 12, CY - 11)],
            [(CX - 11, CY + 13), (CX - 8, CY + 10)],
        ]
        for pts in zaps:
            draw_bolt(g, pts, 'C3', 'C1')
        # Static spark clusters
        for sx, sy, col in [
            (CX - 22, CY - 5, 'C2'), (CX + 23, CY - 4, 'C1'),
            (CX - 4, CY - 23, 'W'), (CX + 6, CY + 22, 'C2'),
            (CX - 18, CY + 18, 'C3'), (CX + 19, CY - 17, 'C2'),
            (CX, CY, 'C1'), (CX + 2, CY - 3, 'C2'), (CX - 3, CY + 2, 'C3'),
        ]:
            pset(g, sx, sy, col)

    elif idx == 7:
        # Frame 7: Final fading static embers (clean seamless dissipation)
        sparks = [
            (CX - 24, CY - 9, 'C4'), (CX - 23, CY - 9, 'C2'),
            (CX + 24, CY + 8, 'C4'), (CX + 24, CY + 9, 'C2'),
            (CX - 9, CY - 24, 'C3'), (CX + 10, CY + 23, 'C3'),
            (CX - 16, CY + 14, 'C4'), (CX + 15, CY - 15, 'C4'),
            (CX - 5, CY - 6, 'C2'), (CX + 6, CY + 5, 'C2'),
            (CX + 1, CY - 1, 'C1'), (CX - 1, CY + 2, 'C4'),
        ]
        for sx, sy, col in sparks:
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


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [grid_to_cell(build_frame(i)) for i in range(FRAMES)]

    # 1) Save 8-frame horizontal VFX sprite sheet (4096x512)
    sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet_path = os.path.join(dst_dir, 'EmpExplosionSheet.png')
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
    draw.text((10, 6), 'EMP Explosion VFX - 8 Frames (512x512 cells, 64x64 native x8, ENDESGA 64)', fill=(160, 240, 255, 255))
    labels = [
        'f0: Drop / Arm',
        'f1: Overcharge',
        'f2: Detonation Flash',
        'f3: Primary EMP Wave',
        'f4: Full Pulse Wave',
        'f5: Arc Fracture',
        'f6: Residual Static',
        'f7: Fade Out',
    ]
    for i, fr in enumerate(frames):
        r, c = divmod(i, 4)
        cx = pad + c * (tile + pad)
        cy = header + r * (tile + 20 + pad)
        draw.text((cx + 4, cy), labels[i], fill=(210, 230, 245, 255))
        bg = Image.new('RGBA', (tile, tile), (32, 38, 52, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, cy + 16))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 3) Save animated GIF on dark background (12fps = 83ms per frame, brief pause after f7)
    dark_gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (26, 30, 42, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST))
        dark_gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    # Add 2 blank pause frames so loop is easy to read
    blank = Image.new('RGBA', (256, 256), (26, 30, 42, 255)).convert('P', palette=Image.Palette.ADAPTIVE, colors=64)
    dark_gif_frames.extend([blank, blank])
    dark_gif_path = os.path.join(dst_dir, 'emp_explosion_dark.gif')
    dark_gif_frames[0].save(
        dark_gif_path,
        save_all=True,
        append_images=dark_gif_frames[1:],
        duration=[95, 95, 85, 85, 85, 85, 85, 85, 160, 160],
        loop=0,
        disposal=2,
    )
    print('wrote', dark_gif_path)

    # 4) Save battlefield-context GIF (exploding in the center of a 5x2 opponent board mockup!)
    board_gif_frames = []
    bw, bh = 380, 220
    def make_board_bg():
        im = Image.new('RGBA', (bw, bh), (34, 40, 52, 255))
        d = ImageDraw.Draw(im)
        # Draw 5x2 enemy tile grid centered
        tw, th, gap = 64, 64, 6
        gx0 = (bw - (5 * tw + 4 * gap)) // 2
        gy0 = (bh - (2 * th + gap)) // 2
        for row in range(2):
            for col in range(5):
                x0 = gx0 + col * (tw + gap)
                y0 = gy0 + row * (th + gap)
                fill = (52, 60, 76, 255) if (row + col) % 2 == 0 else (46, 54, 68, 255)
                d.rectangle([x0, y0, x0 + tw, y0 + th], fill=fill, outline=(80, 92, 114, 255))
        return im

    board_bg = make_board_bg()
    for fr in frames:
        im = board_bg.copy()
        vfx = fr.resize((220, 220), Image.Resampling.NEAREST)
        im.alpha_composite(vfx, ((bw - 220) // 2, (bh - 220) // 2))
        board_gif_frames.append(im.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    blank_b = board_bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64)
    board_gif_frames.extend([blank_b, blank_b])
    board_gif_path = os.path.join(dst_dir, 'emp_explosion_board.gif')
    board_gif_frames[0].save(
        board_gif_path,
        save_all=True,
        append_images=board_gif_frames[1:],
        duration=[95, 95, 85, 85, 85, 85, 85, 85, 160, 160],
        loop=0,
        disposal=2,
    )
    print('wrote', board_gif_path)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
