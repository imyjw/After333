#!/usr/bin/env python3
"""과학문명 태양열 발전 위성(SolarPowerSatellite) Idle 4컷 시안 v2 (우주 데이터센터 모티브 업그레이드).

디자인 핵심:
- 사용자 제공 우주 데이터센터(Space Data Center) 이미지를 모티브로 한 아이소메트릭 궤도 발전 위성:
  - 128x128 네이티브 아트 픽셀 -> 4배 최근접 확대 512x512 셀 (4컷 = 2048x512), 공중 부유(하단 여백 약 48~56px)
  - 팔레트: ENDESGA 64 + #000000 외곽선 (16색, 알파 0/255, bad4x4=0)
- 주요 구성:
  1) 거대 강철 직육면체 본체(다크 건메탈·실버 리브·기계 루프 데크) + 전면 6열 시안 발광 서버/전력 랙(4컷 동안 실시간 점멸)
  2) 상단 중앙 원통형 코어 타워(다층 링·수직 시안 광원 스파이어 맥동) & 우측 상단 파라볼라 안테나
  3) 좌우 초대형 2열 태양광 패널 날개(짙은 남색·코발트 격자 + 대각선 햇빛 광택 스윕)
  4) 하단 중앙 전력 전송 안테나(지면을 향한 파라볼라/송신 프로브 + 은은한 대기 충전 맥동 — 추후 전력 전송 애니메이션과 연결)

사용:
  py Tools/Art/PixelStyle/Buildings/SolarPowerSatellite/solar_power_satellite_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/SolarPowerSatellitePixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'SolarPowerSatellitePixel')

CELL = 512
SCALE = 4
N = CELL // SCALE  # 128x128 native art-pixel grid -> 512x512

# Strictly ENDESGA 64 + #000000 (17 colors — gunmetal steel + electric cyan + golden power-transmission arcs)
PAL = {
    'K': '#000000',  # pure black 1px outline
    # Industrial gunmetal & pearl-steel hull
    'W': '#ffffff',  # bright specular white & beam core
    'S': '#c7cfdd',  # bright silver-steel edge highlight
    'L': '#92a1b9',  # cool steel mid-light
    'M': '#657392',  # gunmetal steel main body
    'G': '#424c6e',  # dark steel shaded hull
    'd': '#272727',  # deep charcoal structural frame
    'z': '#1b1b1b',  # darkest mechanical recess
    # Cobalt & deep-navy solar panels + dark core recess
    'U': '#1a1932',  # darkest navy solar cell / rack cavity
    'N': '#2a2f4e',  # deep navy solar cell
    'D': '#00396d',  # deep sapphire blue
    'B': '#0069aa',  # royal cobalt blue solar & rack glow
    'c': '#0098dc',  # vivid azure blue data/power glow
    'C': '#0cf1ff',  # electric cyan server/reactor/emitter glow
    'I': '#94fdff',  # ice-cyan peak energy highlight
    # Golden electricity arcs for power transmission
    'y': '#ffeb57',  # bright yellow-gold power arc
    'Y': '#ffc825',  # vivid golden power spark
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def build_frame(phase, lit_columns=None):
    """Build one 128x128 native art-pixel frame of the Space Data-Center Solar Power Satellite.
    phase: 0..6 for 7-frame Idle (lit_columns defaults to phase -> 0/6..6/6 sequential left-to-right charging!).
    """
    g = [[None for _ in range(N)] for _ in range(N)]
    glow = [[None for _ in range(N)] for _ in range(N)]  # non-outlined crisp energy glow pixels

    def put(x, y, ch):
        ix, iy = int(round(x)), int(round(y))
        if 2 <= ix < N - 2 and 2 <= iy < N - 2:
            g[iy][ix] = ch

    def put_g(x, y, ch):
        ix, iy = int(round(x)), int(round(y))
        if 2 <= ix < N - 2 and 2 <= iy < N - 2:
            glow[iy][ix] = ch

    def fill_poly(pts, fill_fn):
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        min_x, max_x = max(2, int(min(xs))), min(N - 3, int(max(xs)))
        min_y, max_y = max(2, int(min(ys))), min(N - 3, int(max(ys)))
        n = len(pts)
        for y in range(min_y, max_y + 1):
            for x in range(min_x, max_x + 1):
                inside = False
                j = n - 1
                for i in range(n):
                    xi, yi = pts[i]
                    xj, yj = pts[j]
                    if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi):
                        inside = not inside
                    j = i
                if inside:
                    ch = fill_fn(x, y)
                    if ch is not None:
                        put(x, y, ch)

    def line(x0, y0, x1, y1, ch):
        steps = max(abs(x1 - x0), abs(y1 - y0), 1) * 2
        for i in range(steps + 1):
            t = i / steps
            put(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, ch)

    def rect(x0, y0, x1, y1, fill, border=None):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if border is not None and (x in (x0, x1) or y in (y0, y1)):
                    put(x, y, border)
                else:
                    put(x, y, fill)

    # Number of lit server/power rack columns (0..6, left-to-right sequential charging!)
    lit = phase if lit_columns is None else lit_columns
    # Smooth 7-frame orbital hover bob (returns cleanly to 0 at loop boundary)
    hover_curve = [0, -1, -2, -2, -2, -1, 0]
    by = hover_curve[phase % len(hover_curve)]
    # Normalized charge glow tier (0=dim, 1=mid, 2=peak) for 3 parabolic dish emitters
    charge_tier = 2 if lit >= 6 else (1 if lit >= 3 else 0)

    # --- 1) RIGHT-BACK SOLAR ARRAY WING (drawn behind main hull: x=86..123, angled slightly up-right!) ---
    # Docking truss boom (x=84..90, y=68..74 + by)
    rect(84, 68 + by, 91, 74 + by, 'G', 'd')
    for x in range(85, 91):
        put(x, 69 + by, 'L'); put(x, 71 + by, 'M')
    # Right wing parallelogram (two-panel-wide orbital solar wing!)
    rw_pts = [(88, 64 + by), (122, 54 + by), (124, 66 + by), (90, 76 + by)]
    def right_solar_fill(x, y):
        # Local wing coordinates along wing axis
        u = x - 88
        v = (y - (64 + by)) + int(u * 0.29)
        if v <= 1 or v >= 11 or u <= 1 or u >= 34:
            return 'S' if v <= 1 else 'M'
        if v in (5, 6):
            return 'L' if v == 5 else 'd'  # central spine dividing upper & lower solar sub-panels
        if u % 6 == 0:
            return 'M'
        # Sweeping diagonal sunlight reflection!
        diag = (u - v + phase * 6) % 20
        if diag == 0:
            return 'W'
        if diag == 1:
            return 'I'
        if diag == 2:
            return 'c'
        return 'B' if (u + v) % 2 == 0 else 'D'
    fill_poly(rw_pts, right_solar_fill)
    line(88, 64 + by, 122, 54 + by, 'S')
    line(90, 76 + by, 124, 66 + by, 'G')

    # --- 2) UNDERSIDE POWER-TRANSMISSION ANTENNA & EMITTER SPIRE (x=54..74, y=95..113 + by) ---
    # Heavy downward-facing power conduit & parabolic transmission dish mounted beneath the hull!
    # Conduit hub beneath hull (x=59..69, y=94..99 + by)
    rect(59, 94 + by, 69, 99 + by, 'G', 'd')
    for x in range(60, 69):
        put(x, 95 + by, 'L' if x <= 64 else 'M')
        if x in (62, 64, 66):
            put(x, 97 + by, 'C' if phase in (1, 2) else 'c')
    # Downward-facing wide parabolic power-transmission dish (x=52..76, y=100..106 + by)
    for x in range(55, 74):
        put(x, 100 + by, 'S' if x <= 62 else 'L')
    for x in range(53, 76):
        put(x, 101 + by, 'W' if x <= 58 else ('S' if x <= 65 else ('L' if x <= 71 else 'M')))
    for x in range(52, 77):
        put(x, 102 + by, 'S' if x <= 58 else ('L' if x <= 68 else 'M'))
    for x in range(53, 76):
        put(x, 103 + by, 'M' if x in (53, 54, 74, 75) else ('c' if (60 <= x <= 68 and phase in (1, 2)) else 'G'))
    for x in range(55, 74):
        put(x, 104 + by, 'd' if x < 58 or x > 70 else ('B' if phase in (1, 2) else 'z'))
    # Tripod emitter struts + central focal transmitter spire (x=62..66, y=104..112 + by)
    put(57, 105 + by, 'M'); put(58, 106 + by, 'G')
    put(71, 105 + by, 'M'); put(70, 106 + by, 'G')
    rect(62, 104 + by, 66, 108 + by, 'L', 'd')
    put(63, 105 + by, 'S'); put(64, 105 + by, 'W'); put(65, 105 + by, 'L')
    put(63, 109 + by, 'S'); put(64, 109 + by, 'W'); put(65, 109 + by, 'M')
    # Glowing cyan power-emitter node at antenna tip (calm standby pulse, ready for future transmit animation!)
    tip_c = 'W' if phase == 2 else ('I' if phase in (1, 3) else 'C')
    put(63, 110 + by, 'C'); put(64, 110 + by, tip_c); put(65, 110 + by, 'C')
    put(64, 111 + by, tip_c)

    # Subtle vertical standby energy hum directly beneath the emitter tip (no black outline)
    if phase == 1:
        put_g(64, 113 + by, 'C'); put_g(64, 114 + by, 'c')
    elif phase == 2:
        put_g(64, 113 + by, 'I'); put_g(64, 114 + by, 'C'); put_g(64, 115 + by, 'B')
        put_g(63, 113 + by, 'c'); put_g(65, 113 + by, 'c')
    elif phase == 3:
        put_g(64, 113 + by, 'c'); put_g(64, 114 + by, 'B')

    # --- 3) MAIN SPACE DATA-CENTER HULL (Isometric 3D Armored Box!) ---
    # Geometry:
    #   Left-front end face:  (36, 70)-(48, 76)-(48, 96)-(36, 90)  [+by]
    #   Main right-front wall (6 glowing server/power rack bays!): (48, 76)-(92, 62)-(92, 82)-(48, 96) [+by]
    #   Roof deck:            (36, 70)-(80, 56)-(92, 62)-(48, 76) [+by]
    left_face = [(36, 70 + by), (48, 76 + by), (48, 96 + by), (36, 90 + by)]
    front_wall = [(48, 76 + by), (92, 62 + by), (92, 82 + by), (48, 96 + by)]
    roof_deck = [(36, 70 + by), (80, 56 + by), (92, 62 + by), (48, 76 + by)]

    # 3a) Left-end armored bulkhead
    def left_face_fill(x, y):
        ry = y - (70 + by) - int((x - 36) * 0.5)
        if ry <= 1 or ry >= 18 or x <= 37 or x >= 47:
            return 'M' if ry <= 1 else 'd'
        if ry in (5, 13):
            return 'G'
        # Small glowing cyan status ports on left bulkhead
        if 40 <= x <= 44 and ry in (8, 9, 10):
            return 'C' if (x + phase) % 2 == 0 else 'B'
        return 'd' if (x + y) % 3 == 0 else 'G'
    fill_poly(left_face, left_face_fill)

    # 3b) Main front wall with 6 TALL GLOWING CYAN DATA-CENTER / POWER-CORE RACK BAYS!
    def front_wall_fill(x, y):
        # Local u along wall [0..44], local v down wall [0..20]
        u = x - 48
        y_top = (76 + by) - u * (14.0 / 44.0)
        v = int(round(y - y_top))
        if v <= 1:
            return 'S' if u < 24 else 'L'  # crisp bright metallic cornice rim
        if v >= 18:
            return 'd' if v == 19 else 'G'
        # Vertical armored structural pillars separating the 6 tall server/power racks (every 7px)
        if u % 7 in (0, 1) or u >= 42:
            return 'L' if u % 7 == 0 else 'd'
        # Inside each tall server/power rack bay (bay_idx 0..5 from left to right!)
        bay_idx = u // 7
        bx = u % 7  # 2..6 inside bay
        if v in (2, 17):
            return 'z'
        edge = (bx in (2, 6))
        if bay_idx < lit:
            # LIT / CHARGED COLUMN: bright electric cyan-white power cells!
            is_newest = (bay_idx == lit - 1) or (lit >= 6)
            if not edge and (v % 3 == 0 or (is_newest and bx == 4)):
                return 'W' if (bx == 4 and is_newest) else 'I'
            if not edge:
                return 'I' if (v + bx) % 2 == 0 else 'C'
            return 'C' if is_newest else 'c'
        else:
            # UNCHARGED / DARK COLUMN: deep powered-down navy/charcoal recess!
            if not edge and v % 4 == 0:
                return 'N'
            return 'U' if not edge else 'z'
    fill_poly(front_wall, front_wall_fill)

    # 3c) Roof deck packed with industrial gunmetal plating & cooling grates
    def roof_fill(x, y):
        if (x + y) % 4 == 0:
            return 'L'
        if (x - y) % 5 == 0:
            return 'G'
        return 'M'
    fill_poly(roof_deck, roof_fill)

    # Crisp isometric metallic edge highlights on hull
    line(36, 70 + by, 48, 76 + by, 'S')
    line(48, 76 + by, 92, 62 + by, 'W')
    line(36, 70 + by, 80, 56 + by, 'L')
    line(80, 56 + by, 92, 62 + by, 'S')
    line(48, 76 + by, 48, 96 + by, 'L')
    line(48, 96 + by, 92, 82 + by, 'G')
    line(36, 90 + by, 48, 96 + by, 'd')

    # --- 3d) UPPER-LEFT POWER-TRANSMISSION PARABOLIC DISH ANTENNA (Antenna #2, x=38..52, y=50..66 + by) ---
    # Armored mounting pedestal on left roof deck
    rect(45, 62 + by, 50, 66 + by, 'G', 'd')
    put(46, 63 + by, 'S'); put(47, 63 + by, 'L'); put(48, 63 + by, 'M')
    # Support arm rising up-left
    put(46, 60 + by, 'L'); put(47, 60 + by, 'M'); put(46, 61 + by, 'S'); put(47, 61 + by, 'G')
    # Sculpted metallic parabolic dish bowl facing up-left (matching bottom & upper-right dishes!)
    ldish_pts = [(37, 56 + by), (43, 50 + by), (51, 56 + by), (45, 62 + by)]
    def ldish_fill(x, y):
        if x - y <= -10 - by:
            return 'W' if y <= 55 + by else 'S'
        if x - y <= -7 - by:
            return 'L'
        if 42 <= x <= 46 and 54 + by <= y <= 57 + by:
            return 'c' if phase in (1, 2) else 'G'
        return 'M' if y <= 58 + by else 'G'
    fill_poly(ldish_pts, ldish_fill)
    line(37, 56 + by, 43, 50 + by, 'W')
    line(43, 50 + by, 51, 56 + by, 'S')
    # Central focal transmitter probe & glowing cyan emitter tip pointing up-left!
    put(42, 54 + by, 'S'); put(41, 53 + by, 'L')
    ltip_c = 'W' if phase == 2 else ('I' if phase in (1, 3) else 'C')
    put(40, 52 + by, ltip_c); put(39, 51 + by, 'C' if phase != 2 else 'I')
    if phase == 2:
        put_g(38, 50 + by, 'I')
    elif phase in (1, 3):
        put_g(38, 50 + by, 'c')

    # --- 4) SLEEK LOW-PROFILE ROOF COOLING VENT STRIP (central reactor tower removed per user request) ---
    # Clean flat industrial conduit strip connecting the upper-left and upper-right parabolic antennas
    for x in range(56, 72):
        y_r = int(round(65 + by - (x - 56) * 0.30))
        put(x, y_r, 'L' if x % 2 == 0 else 'M')
        put(x, y_r + 1, 'C' if (x + phase * 2) % 6 == 0 else 'd')
        put(x, y_r + 2, 'G')

    # --- 5) UPPER-RIGHT POWER-TRANSMISSION PARABOLIC DISH ANTENNA (Antenna #3, x=75..90, y=43..59 + by) ---
    # Armored mounting pedestal on right roof deck
    rect(78, 55 + by, 83, 59 + by, 'G', 'd')
    put(79, 56 + by, 'S'); put(80, 56 + by, 'L'); put(81, 56 + by, 'M')
    put(80, 54 + by, 'L'); put(81, 54 + by, 'G')
    # Sculpted metallic parabolic dish bowl facing up-right (matching bottom & upper-left dishes!)
    rdish_pts = [(75, 49 + by), (83, 43 + by), (90, 50 + by), (82, 56 + by)]
    def rdish_fill(x, y):
        if x + y <= 129 + by:
            return 'W' if x <= 81 else 'S'
        if x + y <= 133 + by:
            return 'L'
        if 81 <= x <= 85 and 48 + by <= y <= 51 + by:
            return 'c' if phase in (1, 2) else 'G'
        return 'M' if x <= 85 else 'G'
    fill_poly(rdish_pts, rdish_fill)
    line(75, 49 + by, 83, 43 + by, 'W')
    line(83, 43 + by, 90, 50 + by, 'S')
    # Central focal transmitter probe & glowing cyan emitter tip pointing up-right!
    put(84, 48 + by, 'S'); put(85, 47 + by, 'L')
    rtip_c = 'W' if phase == 2 else ('I' if phase in (1, 3) else 'C')
    put(86, 46 + by, rtip_c); put(87, 45 + by, 'C' if phase != 2 else 'I')
    if phase == 2:
        put_g(88, 44 + by, 'I')
    elif phase in (1, 3):
        put_g(88, 44 + by, 'c')

    # --- 6) LEFT-FRONT MASSIVE SOLAR ARRAY WING (drawn in foreground: x=5..40, angled down-left!) ---
    # Heavy armored docking truss (x=31..39, y=77..85 + by)
    rect(31, 77 + by, 39, 84 + by, 'G', 'd')
    for x in range(32, 39):
        put(x, 78 + by, 'S' if x > 34 else 'L')
        put(x, 80 + by, 'M'); put(x, 82 + by, 'd')
    # Left foreground 2-panel-wide giant solar wing parallelogram!
    lw_pts = [(5, 92 + by), (35, 81 + by), (39, 93 + by), (9, 104 + by)]
    def left_solar_fill(x, y):
        u = x - 5
        y_top = (92 + by) - u * (11.0 / 30.0)
        v = int(round(y - y_top))
        if v <= 1 or v >= 11 or u <= 1 or u >= 32:
            return 'W' if v <= 1 else ('S' if u <= 1 else 'M')
        if v in (5, 6):
            return 'S' if v == 5 else 'd'  # spine bar between twin panel rows
        if u % 6 == 0:
            return 'L'
        # Sweeping diagonal sunlight glint matching right wing!
        diag = (u - v + phase * 6) % 18
        if diag == 0:
            return 'W'
        if diag == 1:
            return 'I'
        if diag == 2:
            return 'c'
        return 'B' if (u + v) % 2 == 0 else 'D'
    fill_poly(lw_pts, left_solar_fill)
    line(5, 92 + by, 35, 81 + by, 'W')
    line(9, 104 + by, 39, 93 + by, 'M')
    line(5, 92 + by, 9, 104 + by, 'S')

    # --- 7) AUTOMATIC 1px PURE BLACK (#000000) SILHOUETTE OUTLINE ---
    out = [row[:] for row in g]
    for y in range(1, N - 1):
        for x in range(1, N - 1):
            if g[y][x] is None:
                if (g[y - 1][x] is not None or g[y + 1][x] is not None or
                        g[y][x - 1] is not None or g[y][x + 1] is not None):
                    out[y][x] = 'K'

    # Composite non-outlined energy spire & standby emitter hum on top of empty pixels
    for y in range(N):
        for x in range(N):
            if glow[y][x] is not None and out[y][x] is None:
                out[y][x] = glow[y][x]

    native = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    px = native.load()
    rgba_map = {k: hex_rgba(v) for k, v in PAL.items()}
    for y in range(N):
        for x in range(N):
            ch = out[y][x]
            if ch is not None:
                px[x, y] = rgba_map[ch]
    return native.resize((CELL, CELL), Image.Resampling.NEAREST)


def verify_sheet(path):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    nf = w // CELL
    assert h == CELL and w % CELL == 0
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad_blocks = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    ymaxs, widths, heights = [], [], []
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        ymaxs.append(int(ys.max()) + 1)
        widths.append(int(xs.max() - xs.min() + 1))
        heights.append(int(ys.max() - ys.min() + 1))
        if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
            border += 1
    status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border == 0 and len(colors) <= 24) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad{SCALE}x{SCALE}={bad_blocks} ymax={ymaxs} w={widths} h={heights} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    pad = 10
    tile = 176
    header = 34
    items = [(f'Idle[{i}] ({i}/6)', fr) for i, fr in enumerate(frames)]

    cw = pad + len(items) * (tile + pad)
    ch = header + tile + 22 + pad
    prev = Image.new('RGBA', (cw, ch), (16, 20, 32, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'SolarPowerSatellite Idle v5 (7f, 3584x512, 4x grid, 6-Rack Left-to-Right Power Charging 0/6 -> 6/6)', fill=(155, 240, 255, 255))
    for i, (name, fr) in enumerate(items):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), name, fill=(140, 245, 255, 255))
        bg = Image.new('RGBA', (tile, tile), (24, 30, 46, 255))
        crop = fr.crop((8, 128, 504, 512))  # 496x384
        cr = crop.resize((tile, int(tile * 384 / 496)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'solar_satellite_idle_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (22, 28, 44, 255))
        crop = fr.crop((8, 128, 504, 512))
        cr = crop.resize((256, int(256 * 384 / 496)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - cr.height))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'solar_satellite_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=180, loop=0, disposal=2)
    print('wrote', gif_path)


def build_transmit_frame(t_phase):
    """Build one 128x128 native frame (6f) of tri-antenna Power Transmission animation.
    t_phase:
      0: Solar wings & 6 racks surge bright, 3 parabolic dishes begin charging
      1: Peak charge at all 3 parabolic emitter tips (white-cyan-gold star flares)
      2: Tri-directional power-transmission beams erupt (downward main beam + upper-left & upper-right relay beams!)
      3: Full-power transmission peak (expanding wireless wave rings + golden electric arcs)
      4: Transmission beams narrow & taper with trailing wave rings
      5: Clean cool-down back into Idle[0] hover
    """
    import math
    # Reuse base satellite body with matching clean v5 rack style, discharging 6/6 -> 0/6 as power transmits!
    hover_map = [0, 2, 3, 3, 5, 0]
    lit_seq = [6, 5, 4, 2, 1, 0]
    base_im = build_frame(hover_map[t_phase], lit_columns=lit_seq[t_phase]).resize((N, N), Image.Resampling.NEAREST)
    arr = np.array(base_im)
    hover_curve = [0, -1, -2, -2, -2, -1, 0]
    by = hover_curve[hover_map[t_phase]]
    rgba = {k: hex_rgba(v) for k, v in PAL.items()}

    def put_e(x, y, ch):
        ix, iy = int(round(x)), int(round(y))
        if 2 <= ix < N - 2 and 2 <= iy < N - 2:
            arr[iy, ix] = rgba[ch]

    def draw_ring_h(cx, cy, rx, ry, ch):
        for deg in range(0, 360, 15):
            r = math.radians(deg)
            put_e(cx + rx * math.cos(r), cy + ry * math.sin(r), ch)

    def draw_diag_beam(x0, y0, dx_dir, dy_dir, length, half_w, core_ch, mid_ch, edge_ch, wave_offsets):
        """Draw a crisp diagonal power-transmission beam + wireless wave arcs from an upper parabolic dish."""
        px_n = -dy_dir
        py_n = dx_dir
        for s in range(0, length + 1):
            bx = x0 + dx_dir * s
            by_ = y0 + dy_dir * s
            for w_off in range(-half_w, half_w + 1):
                ad = abs(w_off)
                if ad == 0:
                    ch = core_ch
                elif ad <= max(1, half_w // 2):
                    ch = mid_ch
                else:
                    ch = edge_ch
                put_e(bx + px_n * w_off, by_ + py_n * w_off, ch)
        # Expanding wireless transmission wave arcs along the beam
        for wo, wr, wch in wave_offsets:
            if wo <= length + 4:
                cx_ = x0 + dx_dir * wo
                cy_ = y0 + dy_dir * wo
                for t in range(-wr, wr + 1):
                    # Slight forward bow on wave arc
                    bow = (wr - abs(t)) * 0.35
                    put_e(cx_ + px_n * t + dx_dir * bow, cy_ + py_n * t + dy_dir * bow, wch)

    # Exact 3 antenna emitter tip coordinates (matching v4 build_frame!)
    bot_x, bot_y = 64, 111 + by
    ul_x, ul_y = 39, 51 + by
    ur_x, ur_y = 87, 45 + by

    # Boost 6 front racks to blazing cyan-white during peak transmission (phases 1..3)
    if t_phase in (1, 2, 3):
        c_cyan = np.array(rgba['C'][:3])
        c_azure = np.array(rgba['c'][:3])
        mask_rack = (arr[..., 3] > 0) & (np.arange(N)[None, :] >= 49) & (np.arange(N)[None, :] <= 91) & (np.arange(N)[:, None] >= 62 + by) & (np.arange(N)[:, None] <= 94 + by)
        is_c = mask_rack & np.all(arr[..., :3] == c_cyan, axis=-1)
        is_az = mask_rack & np.all(arr[..., :3] == c_azure, axis=-1)
        arr[is_c] = rgba['W' if t_phase in (2, 3) else 'I']
        arr[is_az] = rgba['I' if t_phase in (2, 3) else 'C']

    if t_phase == 0:
        # Charge start: glowing cyan-gold halos around all 3 antenna emitter tips
        for ax, ay in ((bot_x, bot_y), (ul_x, ul_y), (ur_x, ur_y)):
            put_e(ax, ay, 'W')
            for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                put_e(ax + ox, ay + oy, 'I')
            for ox, oy in ((-2, 0), (2, 0), (0, -2), (0, 2)):
                put_e(ax + ox, ay + oy, 'C')
        draw_ring_h(bot_x, bot_y + 2, 6, 2, 'C')

    elif t_phase == 1:
        # Peak tri-antenna charge: blazing white-cyan-gold star flares at all 3 dishes!
        for ax, ay in ((bot_x, bot_y), (ul_x, ul_y), (ur_x, ur_y)):
            for ox in range(-2, 3):
                for oy in range(-2, 3):
                    if abs(ox) + abs(oy) <= 2:
                        put_e(ax + ox, ay + oy, 'W' if abs(ox) + abs(oy) <= 1 else 'I')
            for d in (3, 4):
                put_e(ax - d, ay, 'y' if d == 3 else 'C')
                put_e(ax + d, ay, 'y' if d == 3 else 'C')
                put_e(ax, ay - d, 'y' if d == 3 else 'C')
                put_e(ax, ay + d, 'y' if d == 3 else 'C')
        draw_ring_h(bot_x, bot_y + 3, 8, 2, 'I')
        draw_ring_h(bot_x, bot_y + 6, 5, 1, 'y')

    elif t_phase in (2, 3):
        # FULL TRI-DIRECTIONAL POWER TRANSMISSION!
        # 1) Main downward beam from underside center dish (y = bot_y .. 125)
        beam_end_y = 125
        bw = 3 if t_phase == 2 else 4
        for y in range(bot_y, beam_end_y + 1):
            for dx in range(-bw, bw + 1):
                ad = abs(dx)
                if ad <= 1:
                    put_e(bot_x + dx, y, 'W')
                elif ad == 2:
                    put_e(bot_x + dx, y, 'I' if (y + t_phase) % 2 == 0 else 'y')
                elif ad == 3:
                    put_e(bot_x + dx, y, 'C')
                else:
                    if (y + dx + t_phase) % 2 == 0:
                        put_e(bot_x + dx, y, 'c')
            # Golden electric power-transfer zigzag arcs spiraling down the main beam!
            arc_x = int(round(math.sin((y - bot_y) * 0.65 + t_phase * 2.1) * (bw + 1.5)))
            put_e(bot_x + arc_x, y, 'y' if y % 2 == 0 else 'Y')
        # Concentric transmission rings along downward beam
        if t_phase == 2:
            draw_ring_h(bot_x, bot_y + 4, 9, 2, 'I')
            draw_ring_h(bot_x, bot_y + 10, 7, 2, 'y')
        else:
            draw_ring_h(bot_x, bot_y + 3, 11, 2, 'W')
            draw_ring_h(bot_x, bot_y + 8, 9, 2, 'I')
            draw_ring_h(bot_x, bot_y + 13, 10, 2, 'y')

        # 2) Upper-left parabolic dish diagonal power-relay beam (up-left)
        ul_len = 22 if t_phase == 2 else 26
        ul_waves = [(7, 4, 'I'), (15, 5, 'y')] if t_phase == 2 else [(10, 5, 'W'), (19, 6, 'I'), (25, 4, 'y')]
        draw_diag_beam(ul_x, ul_y, -0.78, -0.62, ul_len, 2, 'W', 'I', 'C', ul_waves)

        # 3) Upper-right parabolic dish diagonal power-relay beam (up-right)
        ur_len = 22 if t_phase == 2 else 26
        ur_waves = [(7, 4, 'I'), (15, 5, 'y')] if t_phase == 2 else [(10, 5, 'W'), (19, 6, 'I'), (25, 4, 'y')]
        draw_diag_beam(ur_x, ur_y, 0.78, -0.62, ur_len, 2, 'W', 'I', 'C', ur_waves)

    elif t_phase == 4:
        # Taper: beams narrow into crisp electric cyan-gold filaments + expanding final rings
        for y in range(bot_y, 125):
            put_e(bot_x, y, 'I' if y % 2 == 0 else 'W')
            if y % 2 == 0:
                put_e(bot_x - 1, y, 'C'); put_e(bot_x + 1, y, 'C')
            if y % 3 == 0:
                put_e(bot_x + (2 if y % 6 == 0 else -2), y, 'y')
        draw_ring_h(bot_x, bot_y + 11, 11, 2, 'C')
        draw_diag_beam(ul_x, ul_y, -0.78, -0.62, 24, 1, 'I', 'C', 'c', [(16, 5, 'C'), (23, 4, 'y')])
        draw_diag_beam(ur_x, ur_y, 0.78, -0.62, 24, 1, 'I', 'C', 'c', [(16, 5, 'C'), (23, 4, 'y')])

    else:
        # Frame 5: Clean cool-down energy motes dissipating around all 3 antennas
        for ax, ay, dx_, dy_ in ((bot_x, bot_y, 0, 1), (ul_x, ul_y, -1, -1), (ur_x, ur_y, 1, -1)):
            put_e(ax, ay, 'I')
            put_e(ax + dx_ * 3, ay + dy_ * 3, 'C')
            put_e(ax + dx_ * 6, ay + dy_ * 6, 'y')
            put_e(ax + dx_ * 8 + (1 if dx_ == 0 else 0), ay + dy_ * 8, 'c')

    return Image.fromarray(arr, 'RGBA').resize((CELL, CELL), Image.Resampling.NEAREST)


def save_transmit_previews(dst_dir, t_frames):
    pad = 10
    tile = 200
    header = 34
    cw = pad + len(t_frames) * (tile + pad)
    ch = header + tile + 22 + pad
    prev = Image.new('RGBA', (cw, ch), (14, 18, 30, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'SolarPowerSatellite Transmit (6f, 3072x512, 4x grid, Tri-Antenna Power Transmission)', fill=(155, 240, 255, 255))
    for i, fr in enumerate(t_frames):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), f'Transmit[{i}]', fill=(140, 245, 255, 255))
        bg = Image.new('RGBA', (tile, tile), (22, 28, 44, 255))
        cr = fr.resize((tile, tile), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 0))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'solar_satellite_transmit_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in t_frames:
        bg = Image.new('RGBA', (256, 256), (20, 26, 42, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST), (0, 0))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'solar_satellite_transmit.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=115, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_frame(i) for i in range(7)]
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    t_frames = [build_transmit_frame(i) for i in range(6)]
    t_sheet = Image.new('RGBA', (CELL * len(t_frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(t_frames):
        t_sheet.alpha_composite(fr, (i * CELL, 0))
    out_t = os.path.join(dst_dir, 'Transmit.png')
    t_sheet.save(out_t)
    print('wrote', out_t, t_sheet.size)

    save_previews(dst_dir, frames)
    save_transmit_previews(dst_dir, t_frames)
    if not verify_sheet(out_p) or not verify_sheet(out_t):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
