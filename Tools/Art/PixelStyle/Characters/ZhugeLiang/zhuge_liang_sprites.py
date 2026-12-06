"""제갈공명(Zhuge Liang) 모티브 캐릭터 애니메이션 스프라이트 시트 생성기.

참고 기준:
- Assets/Unit/Shaolin_1st_Disciple, ShaolinAbbot, Huashan_1st_Disciple,
  HuashanElder, GaebangBeggar, MasterAssassin (무림 규격)
- 사용자 첨부 제갈공명 복장 레퍼런스:
  1) 모자: 세로 금줄과 하단 금테, 뒤쪽 말린 형태가 있는 높은 청록색(틸블루) 제갈건
  2) 도포: 밝은 연미색·백색 넓은 도포에 짙은 청록색 무늬 깃·금테, 청록색+금줄 허리띠, 청록색 밑단
  3) 머리·수염: 뒤로 길게 흐르는 흑갈색 장발과 단정한 턱수염
  4) 백우선: 청록·금 태극 손잡이 장식과 흰 깃털·갈색 끝 깃털 부채
- 512x512 셀, 아트 1px = 12px(S=12), 셀 격자 원점 (OX=4, OY=4), 바닥 여백 16px(y_max=496)
- ENDESGA 64 팔레트 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 흰 실루엣/잔상(#ffffff)
- 동작 구성: Idle(2f), Run(4f), Attack(4f), Death(5f), BeAttacked(2f)

사용:
  py Tools/Art/PixelStyle/Characters/ZhugeLiang/zhuge_liang_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/ZhugeLiangPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SHAOLIN_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'ZhugeLiangPixel')

S = 12          # screen pixels per art pixel (matches Murim 12px grid)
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

# Zhuge Liang palette matching reference teal-blue cap & pale ivory/teal-trimmed robe (17 ENDESGA 64 colors)
PAL = {
    'K': '#000000',  # crisp 1px outline & eye pupils
    'W': '#ffffff',  # eye whites, bright pale robe highlight, white inner feathers, death flash
    # Skin (exact Murim match)
    'B': '#f6ca9f',  # lit skin
    'A': '#e69c69',  # shaded skin
    # Long dark hair & neat goatee
    'H': '#1c121c',  # deep black-charcoal long hair & goatee
    'h': '#391f21',  # dark brown hair highlight
    # Iconic Teal-Blue Cap, Lapel Bands, Waist Sash, & Hem Trim
    'C': '#0098dc',  # bright teal-blue cap & lapel highlight
    'c': '#0069aa',  # mid teal-blue cap, lapels, sash, hem
    'D': '#0c2e44',  # deep teal-navy cap back curl & lapel pattern shadow
    # Gold Cap Vertical Stripes, Brim Band, & Lapel/Sash Edging
    'G': '#ffc825',  # bright gold cap band & sash trim
    'g': '#edab50',  # warm gold vertical cap stripes & collar trim
    # Pale Cream-White Robe (도포) & Feather Shading
    'r': '#f9e6cf',  # warm pale cream-white lit robe
    's': '#c7cfdd',  # cool pale blue-white robe midtone & inner feather shade
    't': '#92a1b9',  # cool pale-gray robe fold shadow
    # Feather Fan Brown Outer Tips & Handle
    'p': '#bf6f4a',  # warm feather mid-brown & handle
    'w': '#8a4836',  # deep feather tip brown & handle shadow
    # Southeast-Wind (동남풍) Gale Accent on Attack[2]
    'a': '#94fdff',  # crisp glacial wind-cyan arc rim
}

# Upright Feather Fan (백우선): white inner feathers + warm brown outer tips + teal/gold Taiji guard
FAN_UP = {
    -9: "..KKKKK..",
    -8: ".KwpwpwK.",
    -7: "KwpWWWpwK",
    -6: "KpWWsWWpK",
    -5: "KWWsWsWWK",
    -4: ".KWGcGWK.",
    -3: "..KcDcK..",
    -2: "...KpK...",
    -1: "...KwK...",
    0:  "..KBBBK..",
    1:  "..KAAAK..",
    2:  "...KcK...",
    3:  "...KKK...",
}
FAN_UP_X0 = -4

# Forward-swept Feather Fan during Attack[2] & Attack[3]
FAN_SWEEP = {
    -4: "......KKKK...",
    -3: "....KKpwwpKK.",
    -2: "...KWWsWWwpwK",
    -1: "..KGWcWWsWWwK",
    0:  "BBKpDWWsWWpwK",
    1:  "AAKwKKWWsWKK.",
    2:  "KKKK..KKKK...",
}
FAN_SWEEP_X0 = 0

# Curved Southeast-Wind (동남풍) white + cyan gale arc on Attack[2]
WIND_ARC = {
    -6: (6,  "aaWWW"),
    -5: (4,  "aaWWWWWWWW"),
    -4: (4,  "aWWWWWWWWWW"),
    -3: (7,  "aWWWWWWWWWa"),
    -2: (9,  "WWWWWWWWWa"),
    -1: (11, "WWWWWWWWaa"),
    0:  (12, "WWWWWWWWa"),
    1:  (12, "WWWWWWWWa"),
    2:  (12, "WWWWWWWWWa"),
    3:  (12, "WWWWWWWWWa"),
    4:  (11, "WWWWWWWWa"),
    5:  (10, "aWWWWWWWa"),
    6:  (9,  "aaWWWWWaa"),
    7:  (8,  "aaaWWWaa"),
}

# Dropped Feather Fan lying flush on ground in Death[2]
FAN_LYING = {
    -2: "....KKKKK..",
    -1: "...KWWwpwK.",
    0:  "KKpGcWsWpwK",
    1:  ".KKwKWWwpK.",
    2:  "....KKKKK..",
}

# Tall Teal-Blue Pleated Scholar's Cap with vertical gold stripes, horizontal gold brim band & back-left spiral curl!
TEAL_CAP = {
    -5: "..KKKKKKKK.",
    -4: ".KDcgcCgcCK",
    -3: "KDDcgcCgcCK",
    -2: "KDccgcCgcCK",
    -1: ".KggggGGGGK",
    0:  "..KDDccccDK",
}

# Long flowing dark hair trailing behind back-left of head & shoulders
LONG_HAIR_BACK = {
    0: ".KH.",
    1: "KhH.",
    2: "KHH.",
    3: "KhH.",
    4: "KHK.",
    5: ".KK.",
}

FRAMES = {
    'Idle': [
        dict(left=(1, 11), sash=True, pose='stand'),
        dict(left=(1, 11), sash=True, pose='squash'),
    ],
    'Run': [
        dict(left=(1, 11), sash=True, pose='stand'),
        dict(left=(1, 10), sash=True, pose='stride_wide'),
        dict(left=(1, 11), sash=True, pose='stand'),
        dict(left=(2, 10), sash=True, pose='stride_tuck'),
    ],
    'Attack': [
        dict(left=(1, 11), sash=True, pose='stand'),
        dict(left=(1, 10), sash=True, pose='windup'),
        dict(fan=('sweep', 9, 10), arc=True, sash=True, pose='strike'),
        dict(fan=('sweep', 8, 11), arc=False, sash=True, pose='follow'),
    ],
    'Death': [
        dict(left=(1, 11), sash=True, pose='stand'),
        dict(left=(1, 8), sash=True, pose='kneel'),
        dict(fan=('lying', 13, 7), sash=False, pose='fallen'),
        'white',
        'white',
    ],
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def read_shaolin_frame(img, frame_idx):
    """Read a Shaolin_1st_Disciple frame into a 12px art-pixel grid."""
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
    """Style Murim base body to match reference: dark hairline/goatee + pale white robe with teal-blue & gold trim."""
    # Map Shaolin robe D/E/F -> bright pale cream/white robe t/s/r
    recolor = {'D': 's', 'E': 'r', 'F': 'W'}
    g = [[recolor.get(ch, ch) for ch in row] for row in grid]
    top = g[0]
    head_l = top.index('K')
    pose = spec.get('pose', 'stand')

    # 1) Clean dark hair under the teal cap brim + sleek sideburns
    hair_rule = {1: 99, 2: 99, 3: 3, 4: 2, 5: 1, 6: 1}
    for k, n in hair_rule.items():
        if k >= len(g):
            break
        row = g[k]
        j = next((x for x in range(max(head_l - 2, 1), len(row))
                  if row[x] in ('A', 'B') and row[x - 1] == 'K'), None)
        if j is None:
            continue
        lead = 0
        while j + lead < len(row) and row[j + lead] == 'A':
            lead += 1
        cnt = n if k <= 2 else max(n, lead)
        x = j
        while x < len(row) and row[x] in ('A', 'B') and (x - j) < cnt:
            row[x] = 'h' if (k == 1 and (x - j) % 2 == 1) else 'H'
            x += 1
        if k >= 4 and x < len(row) and row[x] == 'B':
            row[x] = 'A'

    # Cap lower dark-teal rim sits right along row 1 (above dark hairline on row 2)
    if len(g) > 1:
        row1 = g[1]
        for x in range(len(row1)):
            if row1[x] in ('H', 'h'):
                row1[x] = 'D' if x % 2 == 0 else 'c'

    # 2) Sleek pointed dark goatee under chin (rows 7-8, matching reference!)
    if pose != 'fallen' and len(g) > 8:
        eye_xs = [x for x in range(len(g[5])) if g[5][x] == 'W'] if len(g) > 5 else []
        chin_x = (sum(eye_xs) // len(eye_xs) + 1) if eye_xs else (head_l + 6)
        for ry, offsets in ((7, (-1, 0, 1)), (8, (0,))):
            if ry < len(g):
                for dx in offsets:
                    xx = chin_x + dx
                    if 0 <= xx < len(g[ry]) and g[ry][xx] in ('A', 'B', 's', 'r', 'W'):
                        g[ry][xx] = 'H'

    # 3) Pale Cream-White Robe (도포) with deep teal-blue patterned lapels, gold edging, teal+gold sash, teal hem!
    if pose != 'fallen':
        torso_start = 8 if pose == 'kneel' else 9

        # Crossed wide teal-blue collar lapels with gold inner edge on torso_start
        if torso_start < len(g):
            r_top = g[torso_start]
            cloth_xs = [x for x in range(len(r_top)) if r_top[x] in ('s', 'r', 'W')]
            if len(cloth_xs) >= 4:
                r_top[cloth_xs[0]] = 'D'
                r_top[cloth_xs[1]] = 'c'
                r_top[cloth_xs[2]] = 'g'
                r_top[cloth_xs[-2]] = 'C'
                r_top[cloth_xs[-1]] = 'D'

        # Wide vertical teal-blue front lapel bands flanking bright pale-white inner robe (rows +1, +2)
        for dy in (1, 2):
            ry = torso_start + dy
            if ry < len(g) - 1:
                row = g[ry]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('s', 'r', 'W')]
                if len(cloth_xs) >= 5:
                    row[cloth_xs[0]] = 'r'      # pale outer sleeve
                    row[cloth_xs[1]] = 'D'      # left teal lapel edge
                    row[cloth_xs[2]] = 'C' if dy == 1 else 'c'  # left teal lapel pattern
                    row[cloth_xs[3]] = 'W'      # crisp white inner robe
                    row[cloth_xs[-2]] = 'c'     # right teal lapel band
                    row[cloth_xs[-1]] = 'W'     # pale outer robe edge
                elif len(cloth_xs) >= 4:
                    row[cloth_xs[0]] = 'D'
                    row[cloth_xs[1]] = 'C'
                    row[cloth_xs[2]] = 'W'
                    row[cloth_xs[-1]] = 'c'

        # Iconic Teal-Blue Waist Sash bordered with Gold Trim (exact match to reference!)
        if spec.get('sash'):
            sash_row = torso_start + 3 if pose in ('stand', 'windup', 'strike') else torso_start + 2
            if pose == 'kneel':
                sash_row = torso_start + 1
            if sash_row < len(g) - 1:
                row = g[sash_row]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('s', 'r', 'W', 'c', 'C', 'D', 'g')]
                for idx, x in enumerate(cloth_xs):
                    if idx == 0:
                        row[x] = 'D'
                    elif idx in (1, len(cloth_xs) - 2):
                        row[x] = 'G'  # bright gold sash trim accents
                    else:
                        row[x] = 'C' if idx == len(cloth_xs) // 2 else 'c'

        # Lower robe hem: wide pale-white inner skirt flanked by deep teal-blue hem bands!
        hem_y = len(g) - 2
        if hem_y > torso_start + 2:
            row = g[hem_y]
            cloth_xs = [x for x in range(len(row)) if row[x] in ('s', 'r', 'W')]
            if len(cloth_xs) >= 4:
                row[cloth_xs[0]] = 'D'
                row[cloth_xs[1]] = 'c'
                row[cloth_xs[2]] = 's'
                if len(cloth_xs) >= 5:
                    row[cloth_xs[3]] = 'W'
                row[cloth_xs[-1]] = 'c'
    else:
        # Fallen pose (Death[2]): pale white robe + teal-blue lapel & gold sash accent
        for ry in range(4, min(9, len(g))):
            row = g[ry]
            for x in range(min(6, len(row))):
                if row[x] == 'W':
                    row[x] = 'W'
                elif row[x] == 'r' and ry == 5:
                    row[x] = 'C'
                elif row[x] == 's' and ry == 6:
                    row[x] = 'G'
                elif row[x] == 's' and ry == 7:
                    row[x] = 'c'

    return g, head_l


def stamp(canvas, piece, x0, gx, gy, behind=False):
    for dy, s in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + x0 + i, gy + dy)
                if not behind or pos not in canvas:
                    canvas[pos] = ch


def build_frame(img, frame_idx, spec):
    grid, gx0, gy0 = read_shaolin_frame(img, frame_idx)
    g, head_l = style_body(grid, spec)
    pose = spec.get('pose', 'stand')

    fan_spec = spec.get('fan')
    if 'left' in spec:
        hx, hy = spec['left']
        for y in (hy, hy + 1):
            if y < len(g) and hx + 3 < len(g[y]):
                g[y][hx + 2] = g[y][hx + 3]
        fan_spec = ('up', hx - 2, hy)

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Stamp Tall Teal-Blue Gold-Striped Cap & Long Dark Hair flowing down the back-left!
    if pose != 'fallen':
        stamp(canvas, TEAL_CAP, -2, gx0 + head_l, gy0)
        hair_y = gy0 + 4
        if hair_y + 5 <= 40:
            stamp(canvas, LONG_HAIR_BACK, -3, gx0 + head_l, hair_y, behind=True)
    else:
        fallen_cap = {
            -3: ".KKKKKK.",
            -2: "KDcgcCgK",
            -1: "KgggGGGK",
        }
        stamp(canvas, fallen_cap, -1, gx0 + head_l, gy0)

    # Stamp curved Southeast-Wind (동남풍) gale arc behind the fan sweep on Attack[2]
    if spec.get('arc'):
        for dy, (dx, s) in WIND_ARC.items():
            for i, ch in enumerate(s):
                pos = (gx0 + dx + i, gy0 + dy)
                if pos not in canvas:
                    canvas[pos] = ch

    # Stamp Feather Fan (백우선)
    if fan_spec is not None:
        kind, fx, fy = fan_spec
        if kind == 'up':
            piece = dict(FAN_UP)
            for dy in list(piece.keys()):
                if gy0 + fy + dy > 40:
                    del piece[dy]
            stamp(canvas, piece, FAN_UP_X0, gx0 + fx, gy0 + fy)
        elif kind == 'sweep':
            stamp(canvas, FAN_SWEEP, FAN_SWEEP_X0, gx0 + fx, gy0 + fy)
        elif kind == 'lying':
            stamp(canvas, FAN_LYING, 0, gx0 + fx, gy0 + fy)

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
    """Build visual preview & side-by-side comparison with existing Murim units."""
    refs = [
        'Shaolin_1st_Disciple',
        'ShaolinAbbot',
        'Huashan_1st_Disciple',
        'HuashanElder',
        'GaebangBeggar',
        'MasterAssassin',
    ]
    rows = [('ZhugeLiang (NEW)', sheets)]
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

    # Preview 1: ZhugeLiang all 5 motions in labeled rows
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
    draw.text((10, 6), 'ZhugeLiang (Teal Cap & Pale Robe) - All Animations (512x512 cells, 12px Murim Grid)', fill=(240, 240, 240, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(220, 240, 230, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (62, 68, 82, 255))
            crop = fr.crop((72, 156, 504, 512))  # 432x356
            cr = crop.resize((tile, int(tile * 356 / 432)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 156) * cr.height / 356)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Preview 2: Side-by-side comparison with existing Murim units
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
        col_txt = (140, 240, 255, 255) if ri == 0 else (230, 230, 230, 255)
        cdraw.text((8, cy + ctile // 2 - 6), uname, fill=col_txt)
        for ci, (_, m, fi) in enumerate(cols):
            cx = clabel + ci * (ctile + pad) + pad
            bg_col = (64, 78, 88, 255) if ri == 0 else (62, 68, 80, 255)
            bg = Image.new('RGBA', (ctile, ctile), bg_col)
            fr = ush[m][min(fi, len(ush[m]) - 1)]
            crop = fr.crop((72, 156, 504, 512))
            cr = crop.resize((ctile, int(ctile * 356 / 432)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, ctile - cr.height))
            by = ctile - cr.height + int((496 - 156) * cr.height / 356)
            ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
            comp.paste(bg, (cx, cy))
    comp_path = os.path.join(dst_dir, 'comparison_murim.png')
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
            crop = fr.crop((72, 164, 504, 512))  # 432x348
            cr = crop.resize((256, 206), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 206))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'zhuge_liang_{m}.gif')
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
    """Verify exact 12x12 Murim grid alignment, binary alpha, y_max=496, ENDESGA 64 compliance."""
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
        src_img = Image.open(os.path.join(SHAOLIN_DIR, motion + '.png')).convert('RGBA')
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
