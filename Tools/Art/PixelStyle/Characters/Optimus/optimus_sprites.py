#!/usr/bin/env python3
"""테슬라 옵티머스(Tesla Optimus Gen 2/3) 모티브 휴머노이드 로봇 스프라이트 시트 생성기.

참고 기준:
- Assets/Unit/Master, Shieldbearer, GoldMiner, ElfLongbowScout, Shaolin_1st_Disciple (12px SD 치비 규격)
- 디자인 핵심 (Tesla Optimus):
  1) 매끈한 펄-화이트(#ffffff / #c7cfdd / #92a1b9) 외장 쉘 (두부 돔, 상단 흉갑, 어깨, 전완, 다리 외장)
  2) 전면 전체를 감싸는 유광 옵시디언 블랙(#131313 / #1b1b1b) 곡면 바이저 + 사선 유리 반사광
  3) 매트 블랙(#1b1b1b / #272727 / #3d3d3d) 관절부·복부 액추에이터·손의 선명한 화이트/블랙 대비
  4) 미니멀한 가슴 상태 LED(아이스 시안) + 공격 시 고속 서보 스트레이트 펀치 & 시안/백색 충격파
- 규격: 512x512 셀, 아트 1px = 12px(S=12), 격자 원점 (OX=4, OY=4), 바닥 여백 16px(y_max=496)
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 소멸 흰 실루엣(#ffffff)
- 동작 구성: Idle(2f), Run(4f), Attack(4f), Death(5f), BeAttacked(2f)

사용:
  py Tools/Art/PixelStyle/Characters/Optimus/optimus_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/OptimusPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BASE_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'OptimusPixel')

S = 12          # screen pixels per art pixel (matches Master / Shieldbearer / Hero / Murim 12px chibi grid)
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

# Sleek Tesla Optimus palette (strictly ENDESGA 64 + #000000 outline; 14 colors)
PAL = {
    'K': '#000000',  # crisp 1px outline & deepest mechanical crevice
    # Glossy Pearl-White outer robotic shells (head dome, chestplate, shoulders, forearms, legs)
    'W': '#ffffff',  # pure glossy white specular highlight
    'S': '#c7cfdd',  # sleek pearl-white outer shell
    'L': '#92a1b9',  # cool light silver-gray curved shell shade
    'M': '#657392',  # metallic cool slate-steel bezel & ear cap
    # Glossy Pitch-Black curved face visor & matte black actuator skeleton (waist, neck, hands, joints)
    'v': '#131313',  # deep glossy obsidian face visor screen
    'z': '#1b1b1b',  # matte black robotic inner frame / hands / joints
    'd': '#272727',  # dark charcoal actuator highlight
    'g': '#3d3d3d',  # subtle dark-gray mechanical seam / visor glass edge
    'h': '#5d5d5d',  # crisp gray glass reflection secondary tone
    # Subtle warm champagne-titanium micro-accent (Tesla Optimus Gen 2.5/3 actuator joint hint)
    't': '#edab50',  # warm gold-titanium micro actuator joint pin
    # Minimalist futuristic ice-cyan power LED & kinetic punch shockwave
    'I': '#94fdff',  # bright ice-cyan LED / shockwave highlight
    'C': '#0cf1ff',  # vivid electric-cyan LED / kinetic arc
    'c': '#0098dc',  # deep cyan kinetic trail
}

# High-speed Servo Straight Punch Kinetic Shockwave Arc on Attack[2]
KINETIC_WAVE = {
    -4: (10, ".cC"),
    -3: (11, "cCW"),
    -2: (12, "CIWW"),
    -1: (13, "CIWW"),
    0:  (13, "CIWW"),
    1:  (13, "CIWW"),
    2:  (12, "CIWW"),
    3:  (11, "cCW"),
    4:  (10, ".cC"),
}

# Subtle dissipating kinetic energy sparks on Attack[3]
KINETIC_TRAIL = {
    -2: (12, ".I"),
    0:  (13, "C."),
    2:  (11, "c."),
}

FRAMES = {
    'Idle': [
        dict(pose='stand', led='C', visor_glint=True),
        dict(pose='squash', led='I', visor_glint=True),
    ],
    'Run': [
        dict(pose='stand', led='C', visor_glint=True),
        dict(pose='stride_wide', led='I', visor_glint=True),
        dict(pose='stand', led='C', visor_glint=True),
        dict(pose='stride_tuck', led='I', visor_glint=True),
    ],
    'Attack': [
        dict(pose='stand', led='C', visor_glint=True),
        dict(pose='windup', led='I', visor_glint=True),
        dict(pose='strike', led='W', visor_glint=True, wave=True),
        dict(pose='follow', led='I', visor_glint=True, trail=True),
    ],
    'Death': [
        dict(pose='stand', led='c', visor_glint=True),
        dict(pose='kneel', led='d', visor_glint=False),
        dict(pose='fallen', led='z', visor_glint=False),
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


def style_optimus(grid, spec):
    """Transform base 12px chibi silhouette into Tesla Optimus:
    - Sleek pearl-white smooth head dome + glossy pitch-black curved face visor with diagonal reflection
    - Sculpted pearl-white upper chestplate + matte-black articulated midsection/waist/joints
    - Pearl-white forearm shells & black mechanical hands + white leg shells over black joints
    """
    g = [list(row) for row in grid]
    pose = spec.get('pose', 'stand')
    led = spec.get('led', 'C')
    glint = spec.get('visor_glint', True)

    # First pass: locate head bounds across rows 0..8 (or 0..6 for fallen)
    face_end = 6 if pose == 'fallen' else 8

    # 1) HEAD: Smooth Pearl-White Outer Dome + Glossy Pitch-Black Full-Face Curved Visor
    for ry in range(1, min(face_end + 1, len(g))):
        row = g[ry]
        ks = [x for x in range(len(row)) if row[x] == 'K']
        if len(ks) < 2:
            continue
        left_k = ks[0]
        right_k = ks[-1]
        span = right_k - left_k - 1
        if span <= 0:
            continue

        for x in range(left_k + 1, right_k):
            dx = x - left_k  # 1..span
            if pose == 'fallen':
                # Collapsed head lying forward: white dome top/left, dark powered-off visor front
                if ry <= 2:
                    row[x] = 'L' if dx <= 2 else ('S' if dx <= span - 2 else 'W')
                elif dx <= 3:
                    row[x] = 'L' if dx == 1 else 'S'
                else:
                    row[x] = 'v' if ry < face_end else 'z'
                continue

            if ry == 1:
                # Smooth top curve of pearl-white head dome
                row[x] = 'L' if dx == 1 else ('S' if dx <= 3 else 'W')
            elif ry == 2:
                # Upper white helmet crown curving over forehead
                row[x] = 'L' if dx <= 2 else ('S' if dx <= 4 else 'W')
            elif ry == 3:
                # Sleek white brow line just above the glossy black visor
                if dx <= 2:
                    row[x] = 'L'
                elif dx <= 4:
                    row[x] = 'S'
                elif dx <= span - 1:
                    row[x] = 'W'
                else:
                    row[x] = 'S'
            elif ry in (4, 5, 6, 7):
                # Left side (dx=1..3): smooth curved pearl-white side/ear shell!
                # Right side (dx=4..span): glossy obsidian-black full-face curved visor screen!
                if dx == 1:
                    row[x] = 'L'
                elif dx == 2:
                    # Subtle circular metallic ear-cap actuator detail at ry=5,6
                    row[x] = 'M' if ry in (5, 6) else 'S'
                elif dx == 3:
                    row[x] = 'S' if ry in (4, 7) else 'L'
                else:
                    # Glossy pitch-black curved glass visor screen (clean dark rim + crisp diagonal glass sheen inside!)
                    vx = dx - 4  # 0 .. span-4 (typically 0..5)
                    if glint and ry == 5 and vx == span - 5:
                        row[x] = 'S'  # crisp glossy glass reflection highlight inside dark screen!
                    elif glint and ry == 5 and vx == span - 6:
                        row[x] = 'M'  # soft cool-silver reflection edge
                    elif glint and ry == 6 and vx == span - 6:
                        row[x] = 'g'  # diagonal glass sheen tail
                    elif ry == 4 and vx == 0:
                        row[x] = 'z'  # subtle dark visor bezel
                    elif ry == 7 and vx in (0, span - 4):
                        row[x] = 'z'
                    else:
                        row[x] = 'v'  # deep glossy obsidian visor
            else:  # ry == 8: sleek chin / jawline curve
                if dx <= 2:
                    row[x] = 'L'
                elif dx == 3:
                    row[x] = 'S'
                else:
                    row[x] = 'z' if dx >= span - 1 else 'v'

    # 2) TORSO, ARMS, & LEGS
    if pose != 'fallen':
        torso_start = 8 if pose == 'kneel' else 9
        body_end = len(g) - 1  # bottom row is solid black feet outline

        for ry in range(torso_start, body_end):
            row = g[ry]
            rel = ry - torso_start  # 0=collar/shoulders, 1=chest, 2=upper waist/arms, 3=waist/hands, 4=hips/thighs, 5=shins/feet

            # Find all non-outline body pixels on this row
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            if not non_k:
                continue

            if pose == 'strike' and rel in (0, 1, 2, 3):
                # Attack[2] lunging straight punch: extended white forearm shell + matte black robotic fist on right!
                left_x = non_k[0]
                right_x = non_k[-1]
                for x in non_k:
                    if rel == 0:
                        # White shoulder & upper collar
                        row[x] = 'L' if x == left_x else ('S' if x <= left_x + 2 else 'W')
                    elif rel == 1:
                        # Extended right punching arm + white chest shell
                        if x >= right_x - 1:
                            row[x] = 'z' if x == right_x else 'd'  # matte-black clenched robotic fist!
                        elif x >= right_x - 4:
                            row[x] = 'W' if x == right_x - 2 else 'S'  # pearl-white extended forearm shell!
                        elif x == left_x:
                            row[x] = 'L'
                        elif x == left_x + 3:
                            row[x] = led  # chest power LED surging!
                        else:
                            row[x] = 'S' if x <= left_x + 2 else 'W'
                    elif rel == 2:
                        # Lower extended punching arm + matte black torso midsection
                        if x >= right_x - 1:
                            row[x] = 'z'  # bottom of black robotic fist
                        elif x >= right_x - 4:
                            row[x] = 'L' if x == right_x - 4 else 'S'  # shaded underside of white forearm
                        elif x <= left_x + 1:
                            row[x] = 'z'
                        else:
                            row[x] = 'd' if (x - left_x) % 2 == 0 else 'z'
                    else:  # rel == 3: waist / mechanical hip actuator
                        row[x] = 'z' if x in (left_x, right_x) else 'd'
                continue

            # Standard / Run / Windup / Follow / Kneel body coloring:
            # Distinguish outer arms (A/B in source) vs core torso/legs (D/E/F in source)
            for idx_i, x in enumerate(non_k):
                orig = grid[ry][x]

                if rel == 0:
                    # Collar & sleek sculpted pearl-white shoulder yoke over black neck core
                    if idx_i == 0:
                        row[x] = 'L'
                    elif idx_i == len(non_k) - 1:
                        row[x] = 'W'
                    elif idx_i == len(non_k) // 2:
                        row[x] = 'z'  # clean black mechanical neck seam
                    else:
                        row[x] = 'S' if idx_i < len(non_k) // 2 else 'W'

                elif rel == 1:
                    # Upper chest shell (iconic bright pearl-white Tesla Optimus torso!)
                    if idx_i == 0:
                        row[x] = 'L'  # rear white shoulder curve
                    elif idx_i == 1:
                        row[x] = 'S'
                    elif idx_i == len(non_k) - 1:
                        row[x] = 'W'  # front white shoulder cap
                    elif idx_i == len(non_k) - 3:
                        row[x] = led  # minimalist glowing ice-cyan Tesla power LED on upper chest!
                    elif idx_i == 2:
                        row[x] = 'z'  # clean black shoulder-armpit joint seam
                    else:
                        row[x] = 'W' if idx_i > len(non_k) // 2 else 'S'

                elif rel == 2:
                    # Arms + Matte-Black Articulated Midsection!
                    if orig in ('A', 'B'):
                        # Sleek white forearm shell (outer) + warm titanium wrist actuator hint
                        row[x] = 'W' if orig == 'B' else 'S'
                    else:
                        # High-contrast matte black robotic abs/torso actuator core!
                        if idx_i == len(non_k) // 2:
                            row[x] = 'g'  # subtle center abdominal actuator ridge
                        else:
                            row[x] = 'z' if (x % 2 == 0) else 'd'

                elif rel == 3:
                    # Lower waist & articulated black hands (Tesla Optimus iconic black hands!)
                    if orig in ('A', 'B'):
                        row[x] = 'd' if orig == 'B' else 'z'  # matte-black articulated robotic hands!
                    else:
                        # Matte-black waist actuator with subtle silver pelvic rim
                        row[x] = 'z' if orig == 'D' else 'd'

                elif rel == 4:
                    # Hips & upper thighs: sleek white outer thigh armor shells over dark hip joint
                    if idx_i == 0:
                        row[x] = 'L'
                    elif idx_i == len(non_k) - 1:
                        row[x] = 'W'
                    elif idx_i == len(non_k) // 2:
                        row[x] = 'z'  # matte-black inner leg gap / hip joint
                    else:
                        row[x] = 'S'

                else:
                    # Shins & sleek pearl-white futuristic feet (with subtle dark ankle joint)
                    if idx_i == 0:
                        row[x] = 'L'
                    elif idx_i == len(non_k) - 1:
                        row[x] = 'W'
                    elif idx_i == len(non_k) // 2:
                        row[x] = 'z'  # dark gap between white feet
                    else:
                        row[x] = 'W' if idx_i > len(non_k) // 2 else 'S'

        # Windup pose (Attack[1]): brighten rear hand readiness & lean glint
        if pose == 'windup' and torso_start + 2 < len(g):
            row = g[torso_start + 2]
            for x in range(len(row)):
                if grid[torso_start + 2][x] == 'B':
                    row[x] = 'W'
    else:
        # Fallen shutdown chassis (Death[2]): clean flat-shaded white outer shells over matte-black frame
        for ry in range(face_end, len(g) - 1):
            row = g[ry]
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            for idx_i, x in enumerate(non_k):
                if idx_i < len(non_k) // 3:
                    row[x] = 'S' if ry <= face_end + 1 else 'L'
                elif idx_i > (2 * len(non_k)) // 3:
                    row[x] = 'W' if ry <= face_end + 1 else 'S'
                else:
                    row[x] = 'd' if ry == face_end else 'z'

    return g


def stamp(canvas, piece, gx, gy, behind=False):
    for dy, (dx, s) in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + dx + i, gy + dy)
                if not behind or pos not in canvas:
                    canvas[pos] = ch


def build_frame(img, frame_idx, spec):
    grid, gx0, gy0 = read_base_frame(img, frame_idx)
    g = style_optimus(grid, spec)

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Stamp crisp white-cyan kinetic punch shockwave on Attack[2]
    if spec.get('wave'):
        stamp(canvas, KINETIC_WAVE, gx0, gy0 + 10)
    if spec.get('trail'):
        stamp(canvas, KINETIC_TRAIL, gx0, gy0 + 10)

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


def build_previews(dst_dir, sheets):
    # Preview 1: All 5 motions of Optimus in clean labeled rows
    tile = 180
    pad = 8
    label_w = 136
    header = 30
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (28, 32, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Tesla Optimus-Inspired Humanoid Robot (12px Chibi Standard, 512x512, ENDESGA 64)', fill=(205, 242, 255, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(225, 240, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (56, 62, 76, 255))
            crop = fr.crop((80, 200, 448, 512))  # 368x312
            cr = crop.resize((tile, int(tile * 312 / 368)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 200) * cr.height / 312)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Preview 2: Side-by-side roster comparison (Optimus + Standard Chibi + Science Units!)
    refs = [('Optimus (NEW)', sheets['Idle'][0])]
    for uname in ('Shieldbearer', 'Master', 'MurimGrandStrategist', 'A-212', 'A-413', 'A-111'):
        p = os.path.join(UNIT_DIR, uname, 'Idle.png')
        if os.path.exists(p):
            refs.append((uname, Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL))))

    ctile = 176
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (28, 32, 42, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'After333 Roster Consistency Comparison (Idle[0], same scale & ground line y=496)', fill=(235, 242, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (150, 255, 225, 255) if i == 0 else (230, 235, 245, 255)
        cdraw.text((cx + 4, header), name, fill=col)
        bg_c = (60, 74, 82, 255) if i == 0 else (52, 58, 72, 255)
        bg = Image.new('RGBA', (ctile, ctile), bg_c)
        crop = fr.crop((32, 176, 480, 512))  # 448x336
        cr = crop.resize((ctile, int(ctile * 336 / 448)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 176) * cr.height / 336)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))

    comp_path = os.path.join(dst_dir, 'comparison_roster.png')
    comp.save(comp_path)
    print('wrote', comp_path)


def save_gifs(dst_dir, sheets):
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
            bg = Image.new('RGBA', (256, 256), (52, 58, 72, 255))
            crop = fr.crop((80, 200, 448, 512))  # 368x312
            cr = crop.resize((256, 217), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 217))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'optimus_{m}.gif')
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
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    allowed = PALETTE_SET | {(255, 0, 0)}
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

    build_previews(dst_dir, sheets)
    save_gifs(dst_dir, sheets)

    sys.path.insert(0, ROOT)
    ok = verify_sheets(dst_dir)
    if not ok:
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
