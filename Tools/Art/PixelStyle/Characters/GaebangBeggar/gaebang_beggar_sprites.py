"""개방 거지(Gaebang Beggar) 애니메이션 스프라이트 시트 생성기.

참고 기준:
- Assets/Unit/Shaolin_1st_Disciple, ShaolinElder, Huashan_1st_Disciple,
  HuashanElder, Assassin, MasterAssassin (무림 6종)
- 512x512 셀, 아트 1px = 12px(S=12), 셀 격자 원점 (OX=4, OY=4), 바닥 여백 16px(y_max=496)
- ENDESGA 64 팔레트 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 흰 실루엣/잔상(#ffffff)
- 동작 구성: Idle(2f), Run(4f), Attack(4f), Death(5f), BeAttacked(2f)

사용:
  py Tools/Art/PixelStyle/Characters/GaebangBeggar/gaebang_beggar_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/GaebangBeggarPixel
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SHAOLIN_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'GaebangBeggarPixel')

S = 12          # screen pixels per art pixel (matches Murim 12px grid)
OX = 4          # x origin inside 512x512 cell
OY = 4          # y origin inside 512x512 cell (4 + 41*12 = 496 => exact 16px bottom margin)
CELL = 512

# Shaolin_1st_Disciple source palette mapping
SRC_PAL = {
    '#000000': 'K',
    '#e69c69': 'A',
    '#f6ca9f': 'B',
    '#ffffff': 'W',
    '#5d2c28': 'D',
    '#8a4836': 'E',
    '#bf6f4a': 'F',
}

# Gaebang Beggar palette (strictly ENDESGA 64 + #000000 outline; 17 colors total)
PAL = {
    'K': '#000000',  # crisp 1px outline & eye pupils
    'W': '#ffffff',  # eye whites, attack motion arc, death white flash
    # Skin (identical to all 6 Murim references)
    'B': '#f6ca9f',  # lit skin
    'A': '#e69c69',  # shaded skin
    # Unkempt messy dark-brown beggar hair
    'H': '#391f21',  # dark hair base
    'h': '#5d2c28',  # mid brown hair & ragged dark trim
    'm': '#8a4836',  # warm brown hair highlight & brown patch shadow
    # Dusty weathered beggar robe (dirty earth-gray hemp rags; distinct from Shaolin brown & Huashan black)
    'c': '#3d3d3d',  # deep ragged fold shadow
    'd': '#5d5d5d',  # mid dusty hemp cloth
    'e': '#858585',  # lit dusty hemp cloth
    'f': '#b4b4b4',  # worn pale gray-hemp edge highlight
    # Muted dark-crimson waist sash (echoes GaebangChief without looking like a karate belt)
    's': '#571c27',  # deep sash shadow
    'R': '#891e2b',  # muted crimson sash
    'r': '#c42430',  # sash knot accent
    # Stitched beggar cloth patches (burlap brown & olive-green, echoes GaebangChief)
    'P': '#bf6f4a',  # warm burlap brown patch
    'G': '#1e6f50',  # dark green patch & bamboo node ring
    'g': '#33984b',  # olive-green patch & bamboo mid
    'u': '#5ac54f',  # bright bamboo shaft
    'y': '#99e65f',  # bamboo specular highlight & leaf tip
}

# Upright green bamboo staff (타구봉 / 죽봉) with dark node rings + tiny bamboo leaf near top
STAFF_UP = {
    -11: "..K..",
    -10: ".KyK.",
    -9:  "KKuK.",
    -8:  "KyuK.",
    -7:  "KKGK.",
    -6:  ".KuK.",
    -5:  ".KgK.",
    -4:  ".KGK.",
    -3:  ".KuK.",
    -2:  ".KgK.",
    -1:  ".KGK.",
    0:   "KBBBK",
    1:   "KAAAK",
    2:   ".KgK.",
    3:   ".KGK.",
    4:   "..K..",
}
STAFF_UP_X0 = -2

# Horizontal bamboo staff strike (Attack frames 2 & 3)
STAFF_STRIKE = {
    -2: "..........K..",
    -1: "KKKKKKKKKKyK.",
    0:  "BBGuugGuugyuK",
    1:  "AAGggGGggGKKK",
    2:  "KKKKKKKKKKK..",
}
STAFF_STRIKE_X0 = 0

# Overhead crescent motion smear arc on Attack[2] (matches Huashan/ShaolinElder/Assassin Murim arc)
SLASH_ARC = {
    -5: (7,  "WWWWW"),
    -4: (4,  "WWWWWWWWWW"),
    -3: (4,  "WWWWWWWWWW"),
    -2: (7,  "WWWWWWWWWW"),
    -1: (9,  "WWWWWWWWW"),
    0:  (11, "WWWWWWWW"),
    1:  (11, "WWWWWWWW"),
    2:  (11, "WWWWWWWW"),
    3:  (12, "WWWWWWWWW"),
    4:  (12, "WWWWWWWWW"),
    5:  (12, "WWWWWWWWW"),
    6:  (12, "WWWWWWWWW"),
    7:  (12, "WWWWWWWWW"),
    8:  (12, "WWWWWWWWW"),
}

# Dropped bamboo staff lying flat on ground in Death[2] (with tiny bamboo leaf at right tip)
STAFF_LYING = {
    -2: "........K..",
    -1: "KKKKKKKKyK.",
    0:  "KguGguGgyuK",
    1:  "KKKKKKKKKK.",
}

# Frame specifications matching Shaolin_1st_Disciple timing & poses
FRAMES = {
    'Idle': [
        dict(left=(1, 11), patch=True, sash=True, pose='stand'),
        dict(left=(1, 11), patch=True, sash=True, pose='squash'),
    ],
    'Run': [
        dict(left=(1, 11), patch=True, sash=True, pose='stand'),
        dict(left=(1, 10), patch=True, sash=True, pose='stride_wide'),
        dict(left=(1, 11), patch=True, sash=True, pose='stand'),
        dict(left=(2, 10), patch=True, sash=True, pose='stride_tuck'),
    ],
    'Attack': [
        dict(left=(1, 11), patch=True, sash=True, pose='stand'),
        dict(left=(1, 10), patch=True, sash=True, pose='windup'),
        dict(staff=('strike', 9, 10), arc=True, patch=False, sash=True, pose='strike'),
        dict(staff=('strike', 8, 11), arc=False, patch=False, sash=True, pose='follow'),
    ],
    'Death': [
        dict(left=(1, 11), patch=True, sash=True, pose='stand'),
        dict(left=(1, 8), patch=False, sash=True, pose='kneel'),
        dict(staff=('lying', 13, 8), patch=False, sash=False, pose='fallen'),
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
    """Transform Shaolin body pixels into Gaebang Beggar's wild messy hair and patched dusty beggar rags."""
    # Map Shaolin robe D/E/F -> dusty weathered hemp c/d/e
    recolor = {'D': 'c', 'E': 'd', 'F': 'e'}
    g = [[recolor.get(ch, ch) for ch in row] for row in grid]
    top = g[0]
    head_l = top.index('K')
    pose = spec.get('pose', 'stand')

    # 1) Wild unkempt dark-brown beggar hair (shaggy crown, sideburns, messy uneven bangs)
    hair_rule = {1: 99, 2: 99, 3: 4, 4: 2, 5: 2, 6: 1, 7: 1}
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
            row[x] = 'H'
            x += 1
        if k >= 4 and x < len(row) and row[x] == 'B':
            row[x] = 'A'

    # Shaggy uneven bangs dipping over forehead on rows 3 and 4
    if len(g) > 4:
        row3 = g[3]
        for dx, ch in ((3, 'H'), (4, 'h'), (6, 'h')):
            x = head_l + dx
            if x < len(row3) and row3[x] in ('A', 'B'):
                row3[x] = ch
        row4 = g[4]
        x = head_l + 4
        if x < len(row4) and row4[x] in ('A', 'B'):
            row4[x] = 'H'

    # Textured messy hair highlights (gives tousled volume instead of a flat helmet)
    for k, offsets in ((1, (1, 2, 4)), (2, (0, 2, 3, 5)), (3, (1, 2))):
        if k < len(g):
            row = g[k]
            j = next((x for x in range(len(row)) if row[x] == 'H'), None)
            if j is not None:
                for dx in offsets:
                    if j + dx < len(row) and row[j + dx] == 'H':
                        row[j + dx] = 'm' if (k == 1 and dx in (1, 2)) else 'h'

    # 2) Ragged patched beggar robe (dusty gray-hemp + muted crimson sash + green & brown stitched patches)
    if pose != 'fallen':
        torso_start = 8 if pose == 'kneel' else 9

        # Frayed burlap-brown shoulder/collar rag accent on upper-left chest
        if torso_start < len(g):
            r_top = g[torso_start]
            cloth_xs = [x for x in range(len(r_top)) if r_top[x] in ('c', 'd', 'e')]
            if len(cloth_xs) >= 4:
                r_top[cloth_xs[0]] = 'h'
                r_top[cloth_xs[1]] = 'm'
                r_top[cloth_xs[2]] = 'f'
                r_top[cloth_xs[-1]] = 'd'

        # Muted dark-crimson waist sash (echoes GaebangChief)
        if spec.get('sash'):
            sash_row = torso_start + 3 if pose in ('stand', 'windup', 'strike') else torso_start + 2
            if pose == 'kneel':
                sash_row = torso_start + 1
            if sash_row < len(g) - 1:
                row = g[sash_row]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('c', 'd', 'e')]
                for idx, x in enumerate(cloth_xs):
                    if idx == 0:
                        row[x] = 's'
                    elif idx == len(cloth_xs) // 2:
                        row[x] = 'r'
                    else:
                        row[x] = 'R'

        # Signature Beggar Patches:
        #   - Olive-green stitched patch on chest right (echoes GaebangChief)
        #   - Warm burlap-brown stitched patch on lower-left skirt hem
        #   - Weathered light-hemp highlight pixel for tattered cloth texture
        if spec.get('patch'):
            for dy, col_ch in ((1, ('G', 'g')), (2, ('g', 'G'))):
                ry = torso_start + dy
                if ry < len(g) - 1:
                    row = g[ry]
                    cloth_xs = [x for x in range(len(row)) if row[x] in ('c', 'd', 'e')]
                    if len(cloth_xs) >= 4:
                        if dy == 1:
                            row[cloth_xs[1]] = 'f'  # worn pale-hemp highlight fold
                        row[cloth_xs[-2]] = col_ch[0]
                        row[cloth_xs[-1]] = col_ch[1]

            hem_y = len(g) - 2
            if hem_y > torso_start + 2:
                row = g[hem_y]
                cloth_xs = [x for x in range(len(row)) if row[x] in ('c', 'd', 'e')]
                if len(cloth_xs) >= 4:
                    row[cloth_xs[0]] = 'm'
                    row[cloth_xs[1]] = 'P'
                    row[cloth_xs[2]] = 'f'
                    row[cloth_xs[-1]] = 'c'
    else:
        # Fallen pose (Death[2]): show burlap patch & muted crimson sash on collapsed torso
        for ry in range(4, min(9, len(g))):
            row = g[ry]
            for x in range(min(5, len(row))):
                if row[x] == 'e':
                    row[x] = 'P'
                elif row[x] == 'd' and ry == 5:
                    row[x] = 'R'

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

    staff_spec = spec.get('staff')
    if 'left' in spec:
        hx, hy = spec['left']
        for y in (hy, hy + 1):
            if y < len(g) and hx + 3 < len(g[y]):
                g[y][hx + 2] = g[y][hx + 3]
        staff_spec = ('up', hx - 2, hy)

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Consistent tousled beggar hair crown leaning slightly back-left (distinct from Huashan's centered topknot)
    tuft_piece = {
        -2: ".KKK...",
        -1: "KhmhhK.",
    }
    stamp(canvas, tuft_piece, -1, gx0 + head_l, gy0)

    # Stamp overhead white motion smear arc behind weapon on Attack[2]
    if spec.get('arc'):
        for dy, (dx, s) in SLASH_ARC.items():
            for i, ch in enumerate(s):
                pos = (gx0 + dx + i, gy0 + dy)
                if pos not in canvas:
                    canvas[pos] = ch

    # Stamp green bamboo staff (타구봉)
    if staff_spec is not None:
        kind, fx, fy = staff_spec
        if kind == 'up':
            piece = dict(STAFF_UP)
            for dy in list(piece.keys()):
                if gy0 + fy + dy > 40:
                    del piece[dy]
            stamp(canvas, piece, STAFF_UP_X0, gx0 + fx, gy0 + fy)
            if gy0 + fy + 3 == 40:
                canvas[(gx0 + fx + STAFF_UP_X0 + 2, 40)] = 'K'
        elif kind == 'strike':
            stamp(canvas, STAFF_STRIKE, STAFF_STRIKE_X0, gx0 + fx, gy0 + fy)
        elif kind == 'lying':
            stamp(canvas, STAFF_LYING, 0, gx0 + fx, gy0 + fy)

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
    """Build visual preview & side-by-side comparison with all 6 Murim references."""
    refs = [
        'Shaolin_1st_Disciple',
        'ShaolinElder',
        'Huashan_1st_Disciple',
        'HuashanElder',
        'Assassin',
        'MasterAssassin',
    ]
    rows = [('GaebangBeggar (NEW)', sheets)]
    for u in refs:
        u_sheets = {}
        for m in ('Idle', 'Run', 'Attack', 'Death', 'BeAttacked'):
            p = os.path.join(UNIT_DIR, u, f'{m}.png')
            im = Image.open(p).convert('RGBA')
            nf = im.width // CELL
            u_sheets[m] = [im.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(nf)]
        rows.append((u, u_sheets))

    # Preview 1: GaebangBeggar all 5 motions in clean labeled rows
    tile = 180
    pad = 8
    label_w = 136
    header = 28
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (36, 40, 48, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'GaebangBeggar - All Animations (512x512 cells, 12px Murim Grid, y_max=496)', fill=(240, 240, 240, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(220, 235, 220, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (64, 70, 82, 255))
            crop = fr.crop((80, 180, 504, 512))  # 424x332
            cr = crop.resize((tile, int(tile * 332 / 424)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 180) * cr.height / 332)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Preview 2: Side-by-side comparison with all 6 Murim units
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
        col_txt = (140, 255, 160, 255) if ri == 0 else (230, 230, 230, 255)
        cdraw.text((8, cy + ctile // 2 - 6), uname, fill=col_txt)
        for ci, (_, m, fi) in enumerate(cols):
            cx = clabel + ci * (ctile + pad) + pad
            bg_col = (72, 82, 74, 255) if ri == 0 else (62, 68, 80, 255)
            bg = Image.new('RGBA', (ctile, ctile), bg_col)
            fr = ush[m][fi]
            crop = fr.crop((80, 180, 504, 512))
            cr = crop.resize((ctile, int(ctile * 332 / 424)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, ctile - cr.height))
            by = ctile - cr.height + int((496 - 180) * cr.height / 332)
            ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
            comp.paste(bg, (cx, cy))
    comp_path = os.path.join(dst_dir, 'comparison_murim6.png')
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
            crop = fr.crop((80, 192, 504, 512))  # 424x320
            cr = crop.resize((256, 193), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 193))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'gaebang_beggar_{m}.gif')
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
