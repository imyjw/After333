"""회색 녹색 후드 망토를 푹 뒤집어쓴 용사(Hero) & 빛나는 성검 애니메이션 스프라이트 시트 생성기.

참고 기준:
- Assets/Unit/Master, Shieldbearer, GoldMiner, ElfLongbowScout, Goblin (판타지 12px 치비 규격)
- 사용자 첨부 레퍼런스 + 지시사항:
  1) 푹 뒤집어쓴 회색 녹색(차분한 세이지/다크 그린-그레이) 후드와 길게 내려오는 망토 + 붉은 목 걸쇠
  2) 후드 안쪽 얼굴은 깊은 그림자로 어둡게 가려 눈이 전혀 보이지 않게 표현
  3) 망토 안쪽은 어두운 차콜색 튜닉, 앞가슴 끈 장식, 은빛 버클 벨트
  4) 어두운 복장과 강렬하게 대비되는 눈부시게 빛나는 성검(백색·금빛·청백 성광 오라 및 참격 궤적)
- 512x512 셀, 아트 1px = 12px(S=12), 셀 격자 원점 (OX=4, OY=4), 바닥 여백 16px(y_max=496)
- ENDESGA 64 팔레트 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 흰 실루엣/잔상(#ffffff)
- 동작 구성: Idle(2f), Run(4f), Attack(4f), Death(5f), BeAttacked(2f)

사용:
  py Tools/Art/PixelStyle/Characters/Hero/hero_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/HeroPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BASE_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'HeroPixel')

S = 12          # screen pixels per art pixel (matches Master / Shieldbearer / GoldMiner 12px grid)
OX = 4          # x origin inside 512x512 cell
OY = 4          # y origin inside 512x512 cell (4 + 41*12 = 496 => exact 16px bottom margin)
CELL = 512

SRC_PAL = {
    '#000000': 'K',
    '#e69c69': 'A',
    '#f6ca9f': 'B',
    '#ffffff': 'W',
    '#5d2c28': 'D',
    '#8a4836': 'E',
    '#bf6f4a': 'F',
}

# Hooded Ranger-Hero & Glowing Holy Sword palette (strictly ENDESGA 64 + #000000 outline; 19 colors)
PAL = {
    'K': '#000000',  # crisp 1px outline & deepest hood face void
    # Pitch-dark shadowed face inside deep hood (NO eyes!) & dark charcoal inner tunic
    'v': '#131313',  # deep hood face shadow
    'z': '#272727',  # dark charcoal tunic base
    'd': '#3d3d3d',  # charcoal tunic fold & cloak shadow blend
    'm': '#5d5d5d',  # weathered gray-green cloak mid-gray
    'l': '#858585',  # cloak gray highlight & tunic chest lacing
    # Muted Gray-Green Ranger Hood & Cloak (회색 녹색 후드 망토)
    'h': '#134c4c',  # deep slate-green cloak fold
    'e': '#1e6f50',  # muted forest gray-green hood & cloak
    'E': '#33984b',  # subtle moss-green edge highlight
    # Subtle dark-crimson cloak throat clasp (from reference)
    'R': '#891e2b',  # dark crimson clasp
    'r': '#c42430',  # clasp highlight
    # Silver belt buckle
    's': '#c7cfdd',  # silver buckle & metallic glint
    # Skin (hands gripping hilt)
    'B': '#f6ca9f',  # lit hand
    'A': '#e69c69',  # shaded hand
    # Blazing Glowing Holy Sword (빛나는 성검!)
    'W': '#ffffff',  # pure radiant white blade core & glint
    'y': '#ffeb57',  # bright golden-yellow holy sword glow aura
    'G': '#ffc825',  # golden winged crossguard & holy flare
    'g': '#ffa214',  # warm gold crossguard shade
    'a': '#94fdff',  # radiant celestial-cyan blade shimmer
}

# Upright Blazing Holy Sword (빛나는 성검) — glowing golden-white & cyan aura around crisp blade!
SWORD_UP = {
    -12: "..y..",
    -11: ".yKy.",
    -10: "yKWKy",
    -9:  "aKWaK",
    -8:  "yKWKy",
    -7:  "yKWKy",
    -6:  "aKWaK",
    -5:  "yKWKy",
    -4:  "yKWKy",
    -3:  "aKWaK",
    -2:  "KKKKK",
    -1:  "KGWGK",
    0:   "KBBBK",
    1:   "KAAAK",
    2:   ".KgK.",
    3:   ".KGa.",
    4:   "..K..",
}
SWORD_UP_X0 = -2

# Forward Blazing Holy Sword Slash (Attack[2] & Attack[3])
SWORD_STRIKE = {
    -3: "..KK...y...a..",
    -2: ".KGGKKKKKKKKy.",
    -1: "KBGgWWWWWaWWWy",
    0:  "KAAgWWWWWWaWWy",
    1:  ".KGGKKKKKKKKy.",
    2:  "..KK...a...y..",
}
SWORD_STRIKE_X0 = 0

# Dazzling Radiant Golden-White + Cyan Holy Slash Arc on Attack[2]
HOLY_SLASH_ARC = {
    -6: (6,  "yyWWW"),
    -5: (4,  "yyWWWWWWWW"),
    -4: (4,  "yWWWWWWWWWW"),
    -3: (7,  "yWWWWWWWWWa"),
    -2: (9,  "WWWWWWWWWa"),
    -1: (11, "WWWWWWWWaa"),
    0:  (12, "WWWWWWWWa"),
    1:  (12, "WWWWWWWWa"),
    2:  (12, "WWWWWWWWWa"),
    3:  (12, "WWWWWWWWWa"),
    4:  (11, "WWWWWWWWy"),
    5:  (10, "yWWWWWWWy"),
    6:  (9,  "yyWWWWWyy"),
    7:  (8,  "yyyWWWyy"),
}

# Dropped Glowing Holy Sword lying flush on ground in Death[2]
SWORD_LYING = {
    -2: "..KK...y....",
    -1: ".KGGKKKKKKK.",
    0:  "KGgGWWaWWyWK",
    1:  ".KGGKKKKKKK.",
    2:  "..KK........",
}

# Deeply pulled-down pointed gray-green ranger hood (푹 뒤집어쓴 회색 녹색 후드)
HOOD_CROWN = {
    -3: "...KKKKK...",
    -2: "..KmmemhK..",
    -1: ".KmmeehhhK.",
    0:  "KmmmeehhhhK",
}

# Long sweeping gray-green cloak draping behind back-left down to ground
CLOAK_IDLE = {
    0: "...KmK",
    1: "..KmeK",
    2: ".KmehK",
    3: ".KmehK",
    4: "KmdhhK",
    5: "KmdhhK",
    6: "KdhKK.",
    7: ".KK...",
}

CLOAK_FLUTTER = {
    0: "....KmK",
    1: "..KKmeK",
    2: ".KmmehK",
    3: "KmdehhK",
    4: "KdhhhK.",
    5: ".KKKK..",
}

FRAMES = {
    'Idle': [
        dict(left=(1, 11), belt=True, cloak='idle', pose='stand'),
        dict(left=(1, 11), belt=True, cloak='flutter', pose='squash'),
    ],
    'Run': [
        dict(left=(1, 11), belt=True, cloak='idle', pose='stand'),
        dict(left=(1, 10), belt=True, cloak='flutter', pose='stride_wide'),
        dict(left=(1, 11), belt=True, cloak='idle', pose='stand'),
        dict(left=(2, 10), belt=True, cloak='flutter', pose='stride_tuck'),
    ],
    'Attack': [
        dict(left=(1, 11), belt=True, cloak='idle', pose='stand'),
        dict(left=(1, 10), belt=True, cloak='flutter', pose='windup'),
        dict(sword=('strike', 9, 10), arc=True, belt=True, cloak='flutter', pose='strike'),
        dict(sword=('strike', 8, 11), arc=False, belt=True, cloak='idle', pose='follow'),
    ],
    'Death': [
        dict(left=(1, 11), belt=True, cloak='idle', pose='stand'),
        dict(left=(1, 8), belt=True, cloak='idle', pose='kneel'),
        dict(sword=('lying', 13, 7), belt=False, cloak=None, pose='fallen'),
        'white',
        'white',
    ],
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def read_base_frame(img, frame_idx):
    """Read a base 12px chibi frame into a 12px art-pixel grid."""
    f = img.crop((frame_idx * CELL, 0, (frame_idx + 1) * CELL, CELL))
    bb = f.getbbox()
    gx0 = (bb[0] - OX) // S
    gy0 = (bb[1] - OY) // S
    gx1 = (bb[2] - OX + S - 1) // S
    gy1 = (bb[3] - OY + S - 1) // S
    grid = []
    for gy in range(gy0, gy1):
        row = []
        for gx in range(gx0, gx1):
            px = OX + gx * S + S // 2
            py = OY + gy * S + S // 2
            p = f.getpixel((px, py))
            if p[3] < 128:
                row.append('.')
            else:
                hx = '#%02x%02x%02x' % p[:3]
                row.append(SRC_PAL[hx])
        grid.append(row)
    return grid, gx0, gy0


def style_body(grid, spec):
    """Transform base chibi body into the Hooded Ranger-Hero: deep gray-green hood shrouding face completely in shadow (no eyes!) + dark laced tunic & cloak."""
    # Map base robe D/E/F -> dark charcoal tunic z/d/m
    recolor = {'D': 'z', 'E': 'd', 'F': 'z'}
    g = [[recolor.get(ch, ch) for ch in row] for row in grid]
    top = g[0]
    head_l = top.index('K')
    pose = spec.get('pose', 'stand')

    # 1) Deep gray-green hood covering crown, back & sides + COMPLETELY SHADOWED EYELESS FACE!
    face_end = 7 if pose == 'fallen' else 8
    for ry in range(1, min(face_end + 1, len(g))):
        row = g[ry]
        # Locate interior head pixels between left/right K borders
        inner_xs = [x for x in range(max(head_l - 2, 1), len(row)) if row[x] in ('A', 'B', 'W')]
        if not inner_xs:
            # Also catch black eye-pupil pixels sitting inside the head region
            pass
        # Find left & right K bounding the head on this row
        ks = [x for x in range(max(head_l - 2, 0), len(row)) if row[x] == 'K']
        if len(ks) < 2:
            continue
        left_k = ks[0]
        right_k = ks[-1]
        span = right_k - left_k - 1
        if span <= 0:
            continue

        for x in range(left_k + 1, right_k):
            dx = x - left_k
            if ry <= 3:
                # Top/brow of deeply pulled-down gray-green hood overhanging forehead!
                if ry == 1:
                    row[x] = 'l' if dx == 1 else ('m' if dx <= 3 else ('e' if dx <= span - 2 else 'h'))
                elif ry == 2:
                    row[x] = 'm' if dx <= 2 else ('e' if dx <= span - 2 else 'h')
                else:  # ry == 3: deep overhanging hood brim casting shadow over eyes!
                    row[x] = 'm' if dx <= 2 else ('h' if dx <= 4 else 'd')
            else:
                # Rows 4..8: Left side = draped gray-green hood cloth; right face cavity = PITCH SHADOW (NO EYES!)
                if dx <= 2:
                    row[x] = 'm' if dx == 1 else 'e'
                elif dx == 3:
                    row[x] = 'h'  # inner hood shadow rim
                elif dx == span and ry >= 5:
                    row[x] = 'h'  # right hood cheek fold framing the dark face void
                else:
                    # Completely dark shadowed face — zero eyes visible!
                    row[x] = 'K' if ry in (4, 5) else ('v' if ry == 6 else 'z')

    # 2) Weathered Gray-Green Cloak framing Dark Charcoal Laced Tunic + Red Cloak Clasp + Silver-Buckled Belt!
    if pose != 'fallen':
        torso_start = 8 if pose == 'kneel' else 9

        # Gray-green cloak shoulders + subtle crimson throat clasp (from reference photo!)
        if torso_start < len(g):
            r_top = g[torso_start]
            cloth_xs = [x for x in range(len(r_top)) if r_top[x] in ('z', 'd', 'm')]
            if len(cloth_xs) >= 4:
                r_top[cloth_xs[0]] = 'm'
                r_top[cloth_xs[1]] = 'e'
                r_top[cloth_xs[2]] = 'R'  # crimson throat clasp
                if len(cloth_xs) >= 5:
                    r_top[cloth_xs[3]] = 'r'
                r_top[cloth_xs[-1]] = 'h'

        # Open gray-green cloak edges flanking dark charcoal laced tunic (rows +1..+2)
        for dy in (1, 2):
            ry = torso_start + dy
            if ry < len(g) - 1:
                row = g[ry]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('z', 'd', 'm')]
                if len(cloth_xs) >= 5:
                    row[cloth_xs[0]] = 'm' if dy == 1 else 'e'  # left gray-green cloak drape
                    row[cloth_xs[1]] = 'h'
                    row[cloth_xs[2]] = 'z'                       # dark charcoal tunic
                    row[cloth_xs[3]] = 'l' if dy == 1 else 'd'  # subtle chest lacing
                    row[cloth_xs[-1]] = 'e'                      # right gray-green cloak edge
                elif len(cloth_xs) >= 4:
                    row[cloth_xs[0]] = 'e'
                    row[cloth_xs[1]] = 'z'
                    row[cloth_xs[2]] = 'l' if dy == 1 else 'd'
                    row[cloth_xs[-1]] = 'h'

        # Dark leather belt with bright silver buckle (matching reference photo!)
        if spec.get('belt'):
            belt_row = torso_start + 3 if pose in ('stand', 'windup', 'strike') else torso_start + 2
            if pose == 'kneel':
                belt_row = torso_start + 1
            if belt_row < len(g) - 1:
                row = g[belt_row]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('z', 'd', 'm', 'e', 'h', 'l', 'R', 'r')]
                for idx, x in enumerate(cloth_xs):
                    if idx == 0:
                        row[x] = 'e'  # outer cloak drape stays over left side
                    elif idx == len(cloth_xs) // 2 + 1:
                        row[x] = 's'  # silver belt buckle!
                    elif idx == len(cloth_xs) - 1:
                        row[x] = 'h'  # right cloak edge
                    else:
                        row[x] = 'v'  # dark belt strap

        # Lower tunic & cloak hem
        hem_y = len(g) - 2
        if hem_y > torso_start + 2:
            row = g[hem_y]
            cloth_xs = [x for x in range(len(row)) if row[x] in ('z', 'd', 'm')]
            if len(cloth_xs) >= 4:
                row[cloth_xs[0]] = 'e'
                row[cloth_xs[1]] = 'h'
                row[cloth_xs[2]] = 'z'
                row[cloth_xs[-1]] = 'e'
    else:
        # Fallen pose (Death[2]): gray-green cloak & dark tunic on collapsed body
        for ry in range(4, min(9, len(g))):
            row = g[ry]
            for x in range(min(6, len(row))):
                if row[x] in ('z', 'd', 'm'):
                    row[x] = 'e' if (ry + x) % 2 == 0 else 'h'

    return g, head_l


def stamp(canvas, piece, x0, gx, gy, behind=False):
    for dy, s in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + x0 + i, gy + dy)
                if not behind or pos not in canvas:
                    canvas[pos] = ch


def build_frame(img, frame_idx, spec):
    grid, gx0, gy0 = read_base_frame(img, frame_idx)
    g, head_l = style_body(grid, spec)
    pose = spec.get('pose', 'stand')

    sword_spec = spec.get('sword')
    if 'left' in spec:
        hx, hy = spec['left']
        for y in (hy, hy + 1):
            if y < len(g) and hx + 3 < len(g[y]):
                g[y][hx + 2] = g[y][hx + 3]
        sword_spec = ('up', hx - 2, hy)

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Stamp pointed gray-green hood crown
    if pose != 'fallen':
        stamp(canvas, HOOD_CROWN, -1, gx0 + head_l, gy0)
    else:
        fallen_hood = {
            -2: "..KKKK.",
            -1: ".KmehhK",
            0:  "KmeehhK",
        }
        stamp(canvas, fallen_hood, 0, gx0 + head_l, gy0)

    # Stamp long sweeping gray-green cloak behind back-left
    cloak_kind = spec.get('cloak')
    if cloak_kind == 'idle':
        cloak_y = gy0 + 7
        piece = dict(CLOAK_IDLE)
        for dy in list(piece.keys()):
            if cloak_y + dy > 40:
                del piece[dy]
        stamp(canvas, piece, -6, gx0 + head_l, cloak_y, behind=True)
    elif cloak_kind == 'flutter':
        cloak_y = gy0 + 7
        piece = dict(CLOAK_FLUTTER)
        for dy in list(piece.keys()):
            if cloak_y + dy > 40:
                del piece[dy]
        stamp(canvas, piece, -7, gx0 + head_l, cloak_y, behind=True)

    # Stamp radiant golden-white & cyan Holy Slash Arc on Attack[2]
    if spec.get('arc'):
        for dy, (dx, s) in HOLY_SLASH_ARC.items():
            for i, ch in enumerate(s):
                pos = (gx0 + dx + i, gy0 + dy)
                if pos not in canvas:
                    canvas[pos] = ch

    # Stamp Blazing Holy Sword (빛나는 성검)
    if sword_spec is not None:
        kind, fx, fy = sword_spec
        if kind == 'up':
            piece = dict(SWORD_UP)
            for dy in list(piece.keys()):
                if gy0 + fy + dy > 40:
                    del piece[dy]
            stamp(canvas, piece, SWORD_UP_X0, gx0 + fx, gy0 + fy)
        elif kind == 'strike':
            stamp(canvas, SWORD_STRIKE, SWORD_STRIKE_X0, gx0 + fx, gy0 + fy)
        elif kind == 'lying':
            stamp(canvas, SWORD_LYING, 0, gx0 + fx, gy0 + fy)

    # Render onto 512x512 cell using exact 12x12 blocks anchored at (OX=4, OY=4)
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    for (gx, gy), ch in canvas.items():
        if ch not in PAL:
            raise ValueError(f'Unknown palette key {ch!r}')
        c = hex_rgba(PAL[ch])
        x0 = OX + gx * S
        y0 = OY + gy * S
        x1 = x0 + S
        y1 = y0 + S
        if x0 < 0 or y0 < 0 or x1 > CELL or y1 > CELL:
            raise ValueError(f'Art pixel ({gx},{gy}) clips 512x512 cell: {(x0, y0, x1, y1)}')
        out.paste(c, (x0, y0, x1, y1))
    return out


def silhouette(frame, color, dx=0):
    a = frame.split()[3]
    solid = Image.new('RGBA', frame.size, color)
    out = Image.new('RGBA', frame.size, (0, 0, 0, 0))
    out.paste(solid, (dx, 0), a)
    return out


def build_comparison_sheet(dst_dir, sheets):
    """Build visual preview & side-by-side comparison with existing Fantasy units."""
    refs = [
        'Master',
        'Shieldbearer',
        'GoldMiner',
        'ElfLongbowScout',
        'Goblin',
    ]
    rows = [('Hero (NEW)', sheets)]
    for u in refs:
        u_dir = os.path.join(UNIT_DIR, u)
        if not os.path.isdir(u_dir):
            continue
        u_sheets = {}
        ok = True
        for m in ('Idle', 'Run', 'Attack', 'Death', 'BeAttacked'):
            p = os.path.join(u_dir, f'{m}.png')
            if not os.path.exists(p):
                ok = False
                break
            im = Image.open(p).convert('RGBA')
            nf = im.width // CELL
            u_sheets[m] = [im.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(nf)]
        if ok:
            rows.append((u, u_sheets))

    # Preview 1: Hero all 5 motions in labeled rows
    tile = 180
    pad = 8
    label_w = 136
    header = 28
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (34, 38, 46, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'Hooded Hero (Gray-Green Cloak, Shadowed Face & Glowing Holy Sword) - 512x512', fill=(255, 240, 175, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(225, 240, 235, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (62, 68, 82, 255))
            crop = fr.crop((72, 168, 504, 512))
            cr = crop.resize((tile, int(tile * 344 / 432)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 168) * cr.height / 344)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Preview 2: Side-by-side comparison with Fantasy units
    cols = [
        ('Idle[0]', 'Idle', 0),
        ('Idle[1]', 'Idle', 1),
        ('Run[1]', 'Run', 1),
        ('Run[3]', 'Run', 3),
        ('Attack[2]', 'Attack', 2),
        ('Attack[3]', 'Attack', 3),
        ('Death[1]', 'Death', 1),
        ('Death[2]', 'Death', 2),
    ]
    ctile = 152
    clabel = 176
    cw = clabel + len(cols) * (ctile + pad) + pad
    ch = header + len(rows) * (ctile + pad) + pad
    comp = Image.new('RGBA', (cw, ch), (34, 38, 46, 255))
    cdraw = ImageDraw.Draw(comp)
    for ci, (cname, _, _) in enumerate(cols):
        cdraw.text((clabel + ci * (ctile + pad) + pad + 4, 6), cname, fill=(235, 235, 235, 255))
    for ri, (uname, ush) in enumerate(rows):
        cy = header + ri * (ctile + pad) + pad
        col_txt = (255, 235, 140, 255) if ri == 0 else (230, 230, 230, 255)
        cdraw.text((8, cy + ctile // 2 - 6), uname, fill=col_txt)
        for ci, (_, m, fi) in enumerate(cols):
            cx = clabel + ci * (ctile + pad) + pad
            bg_col = (66, 76, 74, 255) if ri == 0 else (62, 68, 80, 255)
            bg = Image.new('RGBA', (ctile, ctile), bg_col)
            fr = ush[m][min(fi, len(ush[m]) - 1)]
            crop = fr.crop((72, 168, 504, 512))
            cr = crop.resize((ctile, int(ctile * 344 / 432)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, ctile - cr.height))
            by = ctile - cr.height + int((496 - 168) * cr.height / 344)
            ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
            comp.paste(bg, (cx, cy))
    comp_path = os.path.join(dst_dir, 'comparison_fantasy.png')
    comp.save(comp_path)
    print('wrote', comp_path)


def save_gifs(dst_dir, sheets):
    """Save animated preview GIFs for visual review."""
    durations = {
        'Idle': 320,
        'Run': 140,
        'Attack': 130,
        'Death': 180,
        'BeAttacked': 140,
    }
    for m, frames in sheets.items():
        gif_frames = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (56, 62, 74, 255))
            crop = fr.crop((72, 176, 504, 512))
            cr = crop.resize((256, 199), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 199))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'hero_{m}.gif')
        gif_frames[0].save(
            out_gif,
            save_all=True,
            append_images=gif_frames[1:],
            duration=durations[m],
            loop=0,
            disposal=2,
        )
        print('wrote', out_gif)


def verify_sheets(dst_dir):
    """Verify exact 12x12 grid alignment, binary alpha, y_max=496, ENDESGA 64 compliance."""
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    allowed = PALETTE_SET | {(255, 0, 0)}  # red flash in BeAttacked
    ok = True
    for m in ('Idle', 'Run', 'Attack', 'Death', 'BeAttacked'):
        p = os.path.join(dst_dir, f'{m}.png')
        im = Image.open(p).convert('RGBA')
        arr = np.array(im)
        h, w = arr.shape[:2]
        nf = w // CELL
        assert h == CELL and w % CELL == 0, f'{m}: bad size {w}x{h}'
        alpha = arr[..., 3]
        partial = int(((alpha > 0) & (alpha < 255)).sum())
        opaque = alpha > 0
        colors = {tuple(c) for c in np.unique(arr[..., :3][opaque], axis=0).tolist()}
        off = colors - allowed
        bad_blocks = 0
        ymax_list = []
        border_touch = 0
        for fi in range(nf):
            cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
            mask = cell[..., 3] > 0
            ys, xs = np.where(mask)
            ymax = int(ys.max()) + 1
            ymax_list.append(ymax)
            if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
                border_touch += 1
            if m != 'BeAttacked' or fi == 1:
                sub = cell[OY:OY + 42 * S, OX:OX + 42 * S, :]
                blocks = sub.reshape(42, S, 42, S, 4)
                first = blocks[:, :1, :, :1, :]
                bad_blocks += int((blocks != first).any(axis=(1, 3, 4)).sum())
        status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border_touch == 0 and all(y == 496 for y in ymax_list)) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad12={bad_blocks} ymax={ymax_list} border={border_touch}')
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets = {}
    for motion, specs in FRAMES.items():
        src_img = Image.open(os.path.join(BASE_DIR, motion + '.png')).convert('RGBA')
        frames = []
        for i, spec in enumerate(specs):
            if spec == 'white':
                frames.append(silhouette(frames[2], (255, 255, 255, 255)))
            else:
                frames.append(build_frame(src_img, i, spec))
        sheets[motion] = frames

    idle0 = sheets['Idle'][0]
    sheets['BeAttacked'] = [
        silhouette(idle0, (255, 0, 0, 255), -S),
        silhouette(idle0, (255, 0, 0, 255), 0),
    ]

    for motion, frames in sheets.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i * CELL, 0))
        path = os.path.join(dst_dir, motion + '.png')
        sheet.save(path)
        print('wrote', path, sheet.size)

    build_comparison_sheet(dst_dir, sheets)
    save_gifs(dst_dir, sheets)

    sys.path.insert(0, ROOT)
    ok = verify_sheets(dst_dir)
    if not ok:
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
