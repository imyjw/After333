"""전투순양함(Battlecruiser) 픽셀아트 스프라이트 & 애니메이션 생성기 (슬림 대형 순양함 실루엣).

규격:
- 64x64 네이티브 캔버스 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- ENDESGA 64 팔레트 + 순수 검정 외곽선(#000000), 이진 알파(0/255)
- 과학문명(A-111/A-212/A-301) 메탈릭 스틸·화이트 장갑 + 시안 플라즈마 추진기 + 야마토 포구 화염
- 출력: Battlecruiser.png (단일 512x512), Idle.png (4f), Attack.png (6f), BeAttacked.png (2f), Death.png (5f)

사용:
  py Tools/Art/PixelStyle/Characters/Battlecruiser/battlecruiser_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/BattlecruiserPixel
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'BattlecruiserPixel')

NATIVE = 64
SCALE = 8
CELL = 512
BASE_OY = 5  # balanced hovering height matching A-301 / BlueDragon tile framing

# Strictly ENDESGA 64 + pure black (#000000) outline
C = {
    'K': (0x00, 0x00, 0x00),  # crisp 1px outline
    # Metallic hull steel ramp (matches A-111 / A-301 sci-fi steel)
    'W': (0xff, 0xff, 0xff),  # specular white highlight & energy core center
    'S1': (0xc7, 0xcf, 0xdd), # bright silver-white top plating
    'S2': (0x92, 0xa1, 0xb9), # light steel mid-hull
    'S3': (0x65, 0x73, 0x92), # mid gunmetal armor
    'S4': (0x42, 0x4c, 0x6e), # shaded slate steel
    'S5': (0x2a, 0x2f, 0x4e), # deep hull shadow / underside
    'S6': (0x1a, 0x19, 0x32), # recessed gun port / dark panel seam
    # Glowing cyan plasma thrusters & bridge viewports
    'C1': (0x94, 0xfd, 0xff), # bright cyan-white glow
    'C2': (0x0c, 0xf1, 0xff), # vivid cyan plasma
    'C3': (0x00, 0x98, 0xdc), # mid sci-fi blue energy
    'C4': (0x00, 0x69, 0xaa), # deep thruster blue
    'C5': (0x00, 0x39, 0x6d), # dark blue trim / faction panel
    # Yamato cannon / amber warning trim / explosion fire
    'Y1': (0xff, 0xeb, 0x57), # hot yellow-white plasma
    'Y2': (0xff, 0xc8, 0x25), # golden trim / charge glow
    'O1': (0xff, 0xa2, 0x14), # bright orange plasma
    'O2': (0xed, 0x76, 0x14), # deep orange fire
    'R1': (0xea, 0x32, 0x3c), # red warning light / crimson stripe
    'R2': (0x89, 0x1e, 0x2b), # dark crimson stripe shadow
    'G1': (0x3d, 0x3d, 0x3d), # dark smoke / scorched metal
    'G2': (0x5d, 0x5d, 0x5d), # mid smoke
    'G3': (0x85, 0x85, 0x85), # light smoke
}


def new_grid():
    return [[None for _ in range(NATIVE)] for _ in range(NATIVE)]


def pset(g, x, y, col):
    if 0 <= x < NATIVE and 0 <= y < NATIVE:
        g[y][x] = col


def fill_rect(g, x0, y0, x1, y1, col):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            pset(g, x, y, col)


def fill_poly(g, pts, col):
    """Rasterize a simple integer polygon onto the 64x64 pixel grid."""
    ys = [p[1] for p in pts]
    ymin, ymax = max(0, min(ys)), min(NATIVE - 1, max(ys))
    n = len(pts)
    for y in range(ymin, ymax + 1):
        xs = []
        for i in range(n):
            x1, y1 = pts[i]
            x2, y2 = pts[(i + 1) % n]
            if y1 == y2:
                continue
            if (y1 <= y < y2) or (y2 <= y < y1):
                ix = x1 + (y - y1) * (x2 - x1) / float(y2 - y1)
                xs.append(ix)
        xs.sort()
        for k in range(0, len(xs) - 1, 2):
            xa = int(round(xs[k]))
            xb = int(round(xs[k + 1]))
            for x in range(xa, xb + 1):
                pset(g, x, y, col)


def fill_circle(g, cx, cy, r, col):
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r + 0.15:
                pset(g, x, y, col)


def add_outline(g, skip_cols=()):
    """Add crisp 1px #000000 outline around all non-empty pixels."""
    to_outline = []
    for y in range(NATIVE):
        for x in range(NATIVE):
            if g[y][x] is not None:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < NATIVE and 0 <= ny < NATIVE:
                    nc = g[ny][nx]
                    if nc is not None and nc != 'K' and nc not in skip_cols:
                        to_outline.append((x, y))
                        break
    for x, y in to_outline:
        g[y][x] = 'K'


def draw_battlecruiser_hull(g, ox=0, oy=0, yamato_level=0, thruster_phase=0, blink_on=True, damage_stage=0):
    """Draw a sleek, low-profile StarCraft-style Battlecruiser facing right on 64x64 native grid.

    Sleek battleship proportions (~52px wide x ~17px hull height, ~3:1 capital cruiser profile):
      - Rear swept engine pods & main reactor block: x=9..23, y=26..42 (17px tall)
      - Long slender armored mid-hull neck + low-slung command bridge: x=22..44, y=25..38 (neck is 8px tall!)
      - Iconic flat-armored Hammerhead Prow + central Yamato Cannon slot: x=43..59, y=27..41 (15px tall)
    """
    def s(x, y, col):
        pset(g, x + ox, y + oy, col)

    def rect(x0, y0, x1, y1, col):
        fill_rect(g, x0 + ox, y0 + oy, x1 + ox, y1 + oy, col)

    def poly(pts, col):
        fill_poly(g, [(x + ox, y + oy) for x, y in pts], col)

    # ------------------------------------------------------------------
    # 1) SLEEK SWEPT REAR ENGINE NACELLES (upper y=26..29, lower y=39..42)
    # ------------------------------------------------------------------
    # Upper engine pod
    poly([(10, 29), (14, 26), (22, 26), (24, 28), (22, 29)], 'S3')
    rect(14, 26, 22, 26, 'S1')
    rect(12, 27, 22, 28, 'S2')
    rect(15, 27, 20, 27, 'C4')
    rect(15, 28, 20, 28, 'C5')
    rect(9, 27, 10, 28, 'S5')  # pod nozzle housing
    s(23, 27, 'S1')  # forward pod fin

    # Lower engine pod
    poly([(10, 39), (22, 39), (24, 40), (22, 42), (14, 42)], 'S4')
    rect(12, 40, 22, 40, 'S3')
    rect(14, 41, 22, 42, 'S5')
    rect(15, 40, 20, 41, 'C5')
    rect(9, 40, 10, 41, 'S5')

    # ------------------------------------------------------------------
    # 2) COMPACT ARMORED REAR ENGINE CORE (x=9..23, y=30..38)
    # ------------------------------------------------------------------
    rect(10, 30, 22, 38, 'S3')
    rect(11, 30, 22, 31, 'S1')  # lit top deck
    rect(11, 32, 22, 33, 'S2')
    rect(11, 36, 22, 36, 'S4')
    rect(10, 37, 22, 38, 'S5')  # underside shadow
    # Vertical reactor ribs
    for rx in (14, 18, 21):
        rect(rx, 30, rx, 38, 'S5')
        s(rx + 1, 31, 'S1')
    # Glowing cyan fusion conduit along center line (y=34)
    rect(11, 34, 20, 34, 'S6')
    rect(12, 34, 19, 34, 'C3')
    for cx in (13, 15, 17, 19):
        s(cx, 34, 'C2' if (thruster_phase % 2 == 0) else 'C1')
    # Rear twin main thruster housings (y=31..33 and y=35..37)
    rect(8, 30, 10, 38, 'S5')
    rect(8, 31, 9, 33, 'S6')
    rect(8, 35, 9, 37, 'S6')
    s(9, 30, 'S3')
    s(9, 34, 'S3')

    # ------------------------------------------------------------------
    # 3) LONG SLEEK CENTRAL NECK SPINE & LOW-PROFILE BRIDGE (x=22..44)
    # ------------------------------------------------------------------
    # Slender armored spine (only 8px tall: y=31..38!)
    rect(22, 31, 43, 38, 'S3')
    rect(22, 31, 43, 31, 'W')   # crisp razor-bright top hull line
    rect(22, 32, 43, 33, 'S1')
    rect(22, 34, 43, 34, 'S2')
    rect(22, 36, 43, 36, 'S4')
    rect(22, 37, 43, 38, 'S5')
    # Blue Terran stripe & golden laser battery ports along neck
    rect(24, 33, 41, 33, 'C5')
    rect(24, 35, 41, 35, 'S4')
    for bx in (26, 30, 34, 38):
        rect(bx, 35, bx + 1, 35, 'S6')
        s(bx + 1, 35, 'Y2')

    # Low-slung armored Command Bridge Superstructure (x=27..36, y=26..30)
    poly([(26, 30), (28, 26), (35, 26), (37, 29), (37, 30)], 'S3')
    rect(28, 26, 35, 26, 'S1')
    rect(28, 27, 35, 28, 'S2')
    rect(27, 29, 36, 30, 'S4')
    # Glowing cyan panoramic bridge slit
    rect(31, 27, 35, 28, 'S6')
    rect(32, 27, 35, 27, 'C2')
    s(33, 27, 'C1')
    s(35, 27, 'C1')
    # Sleek dorsal antenna mast (y=23..25)
    rect(30, 23, 30, 25, 'S3')
    s(30, 23, 'R1' if blink_on else 'R2')
    rect(29, 24, 32, 24, 'S2')

    # Compact ventral laser keel under neck (y=39..40)
    rect(29, 39, 36, 39, 'S4')
    rect(30, 40, 35, 40, 'S5')
    rect(36, 39, 40, 39, 'S2')  # ventral laser barrel

    # ------------------------------------------------------------------
    # 4) SLEEK ICONIC HAMMERHEAD PROW & YAMATO CANNON (x=43..59, y=27..41)
    # ------------------------------------------------------------------
    # Upper armored hammerhead bow (y=27..32)
    poly([(43, 31), (45, 27), (55, 27), (59, 30), (59, 32), (43, 32)], 'S3')
    poly([(45, 27), (55, 27), (58, 29), (44, 29)], 'S1')
    rect(46, 27, 54, 27, 'W')  # gleaming top bevel
    rect(44, 30, 58, 31, 'S2')
    rect(44, 32, 58, 32, 'S4')
    # Blue tactical stripe + golden nose marking + blinking nav light
    rect(47, 28, 53, 29, 'C5')
    rect(48, 28, 52, 28, 'C4')
    rect(54, 30, 56, 30, 'Y2')
    s(55, 30, 'Y1')
    s(57, 29, 'R1' if blink_on else 'R2')

    # Lower armored hammerhead jaw (y=36..41)
    poly([(43, 36), (59, 36), (59, 38), (55, 41), (45, 41), (43, 37)], 'S4')
    rect(44, 37, 58, 38, 'S3')
    poly([(45, 39), (57, 39), (55, 41), (45, 41)], 'S5')
    rect(47, 39, 53, 40, 'C5')
    rect(54, 38, 56, 38, 'O1')

    # Heavy vertical collar rib joining neck to hammerhead (x=43..44)
    rect(43, 29, 44, 39, 'S4')
    rect(43, 29, 43, 33, 'S2')
    rect(44, 30, 44, 38, 'S5')

    # CENTRAL RECESSED YAMATO PLASMA CANNON SLOT (x=46..59, y=33..35)
    rect(45, 33, 59, 35, 'S6')
    for cx in (48, 52, 56):
        rect(cx, 33, cx, 35, 'S4')
    if yamato_level == 0:
        rect(49, 34, 56, 34, 'O2')
        rect(50, 34, 55, 34, 'O1')
        rect(52, 34, 54, 34, 'Y2')
        s(54, 34, 'Y1' if (thruster_phase % 2 == 0) else 'Y2')
    elif yamato_level == 1:
        rect(48, 33, 58, 35, 'O2')
        rect(50, 34, 57, 34, 'Y1')
        rect(54, 34, 57, 34, 'W')
    elif yamato_level == 2:
        rect(47, 33, 59, 35, 'O1')
        fill_circle(g, 57 + ox, 34 + oy, 2.8, 'O1')
        fill_circle(g, 57 + ox, 34 + oy, 1.9, 'Y1')
        fill_circle(g, 57 + ox, 34 + oy, 1.0, 'W')
    elif yamato_level == 3:
        rect(46, 33, 59, 35, 'Y2')
        rect(48, 34, 59, 34, 'W')

    # Optional battle damage scorch marks (Death frames)
    if damage_stage >= 1:
        rect(20, 32, 23, 35, 'G1')
        rect(47, 29, 50, 31, 'G1')
        s(21, 33, 'O2')
        s(48, 30, 'O1')
    if damage_stage >= 2:
        rect(16, 31, 24, 37, 'G1')
        rect(45, 31, 52, 37, 'G1')


def draw_thrusters(g, ox=0, oy=0, phase=0, boost=False):
    """Draw crisp twin main cyan plasma thruster plumes + slim nacelle flames (strictly x >= 2)."""
    base_len = 5 if boost else 4
    delta = (0, 1, 1, 0)[phase % 4]
    L = base_len + delta

    for cy in (32, 36):
        for dx in range(1, L + 1):
            x = 8 - dx + ox
            if x < 2:
                continue
            half = 1 if dx <= L - 1 else 0
            for dy in range(-half, half + 1):
                col = 'C4' if dx >= L - 1 else ('C3' if abs(dy) == half and dx > 1 else 'C2')
                pset(g, x, cy + dy + oy, col)
        for dx in range(1, max(2, L - 1)):
            x = 8 - dx + ox
            if x < 2:
                continue
            pset(g, x, cy + oy, 'W' if dx <= 2 else 'C1')

    sub_len = 2 + (phase % 2)
    for cy in (27, 41):
        for dx in range(1, sub_len + 1):
            x = 9 - dx + ox
            if x < 2:
                continue
            pset(g, x, cy + oy, 'C1' if dx == 1 else ('C2' if dx == 2 else 'C3'))


def draw_yamato_fx(g, ox=0, oy=0, stage=0):
    """Draw crisp pixel Yamato plasma charge sparks and beam burst (strictly x <= 61)."""
    if stage == 1:
        for sx, sy, col in [
            (60, 31, 'Y1'), (61, 34, 'O1'), (60, 37, 'Y1'),
            (58, 30, 'O1'), (58, 38, 'O1'), (59, 32, 'W'), (59, 36, 'W'),
        ]:
            pset(g, min(61, sx + ox), sy + oy, col)
    elif stage == 2:
        for dx in range(-3, 5):
            pset(g, min(61, 57 + dx + ox), 34 + oy, 'Y1' if abs(dx) > 2 else 'W')
        for dy in range(-4, 5):
            pset(g, min(61, 57 + ox), 34 + dy + oy, 'O1' if abs(dy) > 2 else 'Y1')
        fill_circle(g, 57 + ox, 34 + oy, 2.6, 'O1')
        fill_circle(g, 57 + ox, 34 + oy, 1.8, 'Y1')
        fill_circle(g, 57 + ox, 34 + oy, 0.9, 'W')
    elif stage == 3:
        fill_circle(g, 56 + ox, 34 + oy, 3.6, 'O2')
        fill_circle(g, 57 + ox, 34 + oy, 2.8, 'O1')
        fill_circle(g, 57 + ox, 34 + oy, 1.9, 'Y1')
        fill_rect(g, 56 + ox, 31 + oy, 61, 37 + oy, 'O2')
        fill_rect(g, 56 + ox, 32 + oy, 61, 36 + oy, 'O1')
        fill_rect(g, 56 + ox, 33 + oy, 61, 35 + oy, 'Y1')
        fill_rect(g, 57 + ox, 34 + oy, 61, 34 + oy, 'W')
        # Ventral laser mini-bolt
        fill_rect(g, 41 + ox, 39 + oy, 48 + ox, 39 + oy, 'C2')
        fill_rect(g, 44 + ox, 39 + oy, 47 + ox, 39 + oy, 'W')
    elif stage == 4:
        fill_circle(g, 56 + ox, 34 + oy, 3.0, 'O2')
        fill_circle(g, 57 + ox, 34 + oy, 2.0, 'Y1')
        fill_rect(g, 56 + ox, 32 + oy, 61, 36 + oy, 'O2')
        fill_rect(g, 56 + ox, 33 + oy, 61, 35 + oy, 'O1')
        fill_rect(g, 57 + ox, 34 + oy, 61, 34 + oy, 'W')
        for sx, sy, col in [(59, 30, 'Y1'), (60, 38, 'O1')]:
            pset(g, min(61, sx + ox), sy + oy, col)
    elif stage == 5:
        fill_rect(g, 57 + ox, 33 + oy, 61, 35 + oy, 'O2')
        fill_rect(g, 57 + ox, 34 + oy, 61, 34 + oy, 'Y1')
        for sx, sy, col in [(59, 31, 'O1'), (60, 37, 'Y2')]:
            pset(g, min(61, sx + ox), sy + oy, col)


def draw_explosion(g, cx, cy, r, frame_type='fire'):
    if frame_type == 'fire':
        fill_circle(g, cx, cy, r, 'R1')
        fill_circle(g, cx, cy, max(1.0, r * 0.78), 'O2')
        fill_circle(g, cx, cy, max(0.8, r * 0.56), 'O1')
        fill_circle(g, cx, cy, max(0.5, r * 0.34), 'Y1')
        if r >= 4:
            fill_circle(g, cx, cy, r * 0.18, 'W')
    else:
        fill_circle(g, cx, cy, r, 'G1')
        fill_circle(g, cx - 1, cy - 1, max(0.8, r * 0.65), 'G2')
        fill_circle(g, cx - 1, cy - 1, max(0.5, r * 0.35), 'G3')


def grid_to_cell(g):
    arr = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)
    for y in range(NATIVE):
        row = g[y]
        for x in range(NATIVE):
            k = row[x]
            if k is not None:
                r, gr, b = C[k]
                arr[y, x] = (r, gr, b, 255)
    im = Image.fromarray(arr, mode='RGBA')
    return im.resize((CELL, CELL), Image.Resampling.NEAREST)


def build_idle_frames():
    frames = []
    specs = [
        (0, BASE_OY, 0, True),
        (0, BASE_OY - 1, 1, True),
        (0, BASE_OY, 2, False),
        (0, BASE_OY + 1, 3, False),
    ]
    for ox, oy, phase, blink in specs:
        g = new_grid()
        draw_battlecruiser_hull(g, ox=ox, oy=oy, yamato_level=0, thruster_phase=phase, blink_on=blink)
        add_outline(g)
        draw_thrusters(g, ox=ox, oy=oy, phase=phase, boost=False)
        frames.append(grid_to_cell(g))
    return frames


def build_attack_frames():
    frames = []
    specs = [
        (0, BASE_OY, 1, 1, 0, False),
        (0, BASE_OY - 1, 2, 2, 1, True),
        (-2, BASE_OY, 3, 3, 2, True),
        (-2, BASE_OY, 3, 4, 3, True),
        (-1, BASE_OY, 1, 5, 0, False),
        (0, BASE_OY, 0, 0, 1, False),
    ]
    for ox, oy, ylvl, fx, phase, boost in specs:
        g = new_grid()
        draw_battlecruiser_hull(g, ox=ox, oy=oy, yamato_level=ylvl, thruster_phase=phase, blink_on=True)
        add_outline(g)
        draw_thrusters(g, ox=ox, oy=oy, phase=phase, boost=boost)
        if fx > 0:
            draw_yamato_fx(g, ox=ox, oy=oy, stage=fx)
        frames.append(grid_to_cell(g))
    return frames


def build_be_attacked_frames():
    frames = []
    g0 = new_grid()
    draw_battlecruiser_hull(g0, ox=-2, oy=BASE_OY + 1, yamato_level=0, thruster_phase=1, blink_on=False)
    add_outline(g0)
    for y in range(27 + BASE_OY + 1, 42 + BASE_OY + 1):
        for x in range(43, 60):
            if 0 <= y < NATIVE and g0[y][x] in ('S1', 'S2', 'S3'):
                g0[y][x] = 'C1' if (x + y) % 2 == 0 else 'C2'
    draw_thrusters(g0, ox=-2, oy=BASE_OY + 1, phase=1, boost=False)
    frames.append(grid_to_cell(g0))

    g1 = new_grid()
    draw_battlecruiser_hull(g1, ox=-1, oy=BASE_OY, yamato_level=0, thruster_phase=2, blink_on=False)
    add_outline(g1)
    draw_thrusters(g1, ox=-1, oy=BASE_OY, phase=2, boost=False)
    frames.append(grid_to_cell(g1))
    return frames


def build_death_frames():
    frames = []
    g0 = new_grid()
    draw_battlecruiser_hull(g0, ox=0, oy=BASE_OY + 1, yamato_level=0, thruster_phase=0, blink_on=False, damage_stage=1)
    add_outline(g0)
    draw_explosion(g0, 21, 34 + BASE_OY + 1, 3.8, 'fire')
    draw_explosion(g0, 49, 32 + BASE_OY + 1, 3.2, 'fire')
    frames.append(grid_to_cell(g0))

    g1 = new_grid()
    draw_battlecruiser_hull(g1, ox=-1, oy=BASE_OY + 3, yamato_level=0, thruster_phase=0, blink_on=False, damage_stage=2)
    add_outline(g1)
    draw_explosion(g1, 19, 34 + BASE_OY + 3, 5.2, 'fire')
    draw_explosion(g1, 35, 32 + BASE_OY + 3, 4.8, 'fire')
    draw_explosion(g1, 50, 35 + BASE_OY + 3, 4.4, 'fire')
    frames.append(grid_to_cell(g1))

    g2 = new_grid()
    draw_explosion(g2, 23, 35 + BASE_OY, 7.2, 'smoke')
    draw_explosion(g2, 44, 34 + BASE_OY, 6.5, 'smoke')
    draw_explosion(g2, 34, 34 + BASE_OY, 9.0, 'fire')
    draw_explosion(g2, 20, 33 + BASE_OY, 5.5, 'fire')
    draw_explosion(g2, 48, 35 + BASE_OY, 5.2, 'fire')
    for sx, sy in [(14, 24 + BASE_OY), (53, 25 + BASE_OY), (16, 44 + BASE_OY), (50, 45 + BASE_OY), (33, 21 + BASE_OY)]:
        pset(g2, sx, sy, 'S3')
        pset(g2, sx + 1, sy, 'S1')
    add_outline(g2, skip_cols=('W', 'Y1', 'Y2', 'O1', 'O2', 'R1'))
    frames.append(grid_to_cell(g2))

    g3 = new_grid()
    draw_explosion(g3, 24, 35 + BASE_OY, 6.5, 'smoke')
    draw_explosion(g3, 42, 33 + BASE_OY, 6.0, 'smoke')
    draw_explosion(g3, 34, 37 + BASE_OY, 5.5, 'smoke')
    draw_explosion(g3, 33, 34 + BASE_OY, 3.6, 'fire')
    for sx, sy in [(11, 21 + BASE_OY), (55, 22 + BASE_OY), (13, 47 + BASE_OY), (53, 47 + BASE_OY)]:
        pset(g3, sx, sy, 'S4')
    add_outline(g3, skip_cols=('Y1', 'O1', 'O2', 'R1'))
    frames.append(grid_to_cell(g3))

    g4 = new_grid()
    draw_explosion(g4, 24, 34 + BASE_OY, 3.8, 'smoke')
    draw_explosion(g4, 41, 33 + BASE_OY, 3.4, 'smoke')
    draw_explosion(g4, 34, 38 + BASE_OY, 2.8, 'smoke')
    add_outline(g4)
    frames.append(grid_to_cell(g4))
    return frames


def save_sheet(frames, path):
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet.save(path)
    print('wrote', path, sheet.size)


def make_previews(dst_dir, sheets):
    hero_im = sheets['Idle'][0]
    hero_path = os.path.join(dst_dir, 'Battlecruiser.png')
    hero_im.save(hero_path)
    print('wrote', hero_path, hero_im.size)

    tile = 160
    pad = 8
    label_w = 126
    header = 28
    motions = ['Idle', 'Attack', 'BeAttacked', 'Death']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (28, 32, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'Battlecruiser (Slim) - Pixel Art Sheet (64x64 native x8 = 512x512, ENDESGA 64)', fill=(240, 245, 255, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(180, 235, 255, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (46, 52, 66, 255))
            fr_r = fr.resize((tile, tile), Image.Resampling.NEAREST)
            bg.alpha_composite(fr_r)
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    unit_dir = os.path.join(ROOT, 'Assets', 'Unit')
    refs = [('Battlecruiser (Slim)', hero_im)]
    for u in ('A-111', 'A-212', 'A-301', 'BlueDragon'):
        p = os.path.join(unit_dir, u, 'Idle.png')
        if os.path.exists(p):
            refs.append((u, Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL))))
    ctile = 192
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + pad
    comp = Image.new('RGBA', (cw, ch), (28, 32, 42, 255))
    cdraw = ImageDraw.Draw(comp)
    for i, (label, im) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        cdraw.text((cx + 4, 6), label, fill=(140, 240, 255, 255) if i == 0 else (230, 230, 230, 255))
        bg = Image.new('RGBA', (ctile, ctile), (42, 54, 68, 255) if i == 0 else (50, 56, 70, 255))
        bg.alpha_composite(im.resize((ctile, ctile), Image.Resampling.NEAREST))
        comp.paste(bg, (cx, header))
    comp_path = os.path.join(dst_dir, 'comparison_scifi.png')
    comp.save(comp_path)
    print('wrote', comp_path)

    durs = {'Idle': 160, 'Attack': 120, 'BeAttacked': 130, 'Death': 160}
    for m, frames in sheets.items():
        gframes = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (34, 40, 54, 255))
            bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST))
            gframes.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        gpath = os.path.join(dst_dir, f'battlecruiser_{m}.gif')
        gframes[0].save(gpath, save_all=True, append_images=gframes[1:], duration=durs[m], loop=0, disposal=2)
        print('wrote', gpath)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets = {
        'Idle': build_idle_frames(),
        'Attack': build_attack_frames(),
        'BeAttacked': build_be_attacked_frames(),
        'Death': build_death_frames(),
    }
    for m, frames in sheets.items():
        save_sheet(frames, os.path.join(dst_dir, f'{m}.png'))
    make_previews(dst_dir, sheets)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
