#!/usr/bin/env python3
"""A-112 광선검 옵티머스(Tesla Optimus + Right-Arm Lightsaber) 스프라이트 시트 생성기.

디자인 핵심:
- A-111과 동일한 테슬라 옵티머스 SD 치비 본체(펄-화이트 외장 쉘 + 유광 옵시디언 블랙 곡면 바이저 +
  매트 블랙 복부/관절 + 아이스 시안 가슴 코어 LED)
- 캐릭터의 오른팔(오른쪽을 보는 스프라이트 상 왼쪽 팔) 끝의 금속 에미터에서 시안 플라즈마 광선검이 전개됨
- 사용자 A-111 확대 규격(120%, 본체 높이 ~230px, y_max=495~496, 순수 최근접 보간 알파 0/255)에 1:1 일치
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 소멸 흰 실루엣(#ffffff)
- 동작 구성: Idle(2f), Run(4f), Attack(4f), Death(5f), BeAttacked(2f)

사용:
  py Tools/Art/PixelStyle/Characters/A112/a112_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/A112Pixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BASE_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'A112Pixel')

# Import Optimus base styling so A-112 shares the exact same Optimus body as A-111
sys.path.insert(0, os.path.join(ROOT, 'Tools', 'Art', 'PixelStyle', 'Characters', 'Optimus'))
import optimus_sprites as opt

S = opt.S          # 12px base art pixel before 120% uniform nearest-neighbor scale
OX = opt.OX        # 4
OY = opt.OY        # 4
CELL = opt.CELL    # 512
SCALE_PCT = 1.20   # matches user's 120% resized A-111 Optimus exactly!

PAL = dict(opt.PAL)

# Upright / slightly angled cyan plasma lightsaber projecting from the tip of the character's right arm
# (viewer-left arm of the sprite!). Anchor (0, 0) = right-arm wrist emitter cuff.
SABER_UP_A = {
    -11: "..C..",
    -10: ".CI..",
    -9:  ".CWI.",
    -8:  ".CWI.",
    -7:  ".IWC.",
    -6:  ".CWI.",
    -5:  ".CWI.",
    -4:  ".IWC.",
    -3:  ".CWI.",
    -2:  ".CWI.",
    -1:  ".cIc.",
    0:   "KMMCK",
    1:   "KdddK",
    2:   ".KKK.",
}

SABER_UP_B = {
    -11: "..I..",
    -10: ".IC..",
    -9:  ".IWC.",
    -8:  ".CWI.",
    -7:  ".CWI.",
    -6:  ".IWC.",
    -5:  ".CWI.",
    -4:  ".CWI.",
    -3:  ".IWC.",
    -2:  ".CWI.",
    -1:  ".cWc.",
    0:   "KCMMK",
    1:   "KdddK",
    2:   ".KKK.",
}

# Charging/flaring saber during Attack[1] windup (sleek blazing tapered beam!)
SABER_WINDUP = {
    -12: "..W..",
    -11: ".IWI.",
    -10: ".IWI.",
    -9:  ".CWC.",
    -8:  ".IWI.",
    -7:  ".CWC.",
    -6:  ".IWI.",
    -5:  ".CWC.",
    -4:  ".IWI.",
    -3:  ".CWC.",
    -2:  ".IWI.",
    -1:  ".cWc.",
    0:   "KCMMK",
    1:   "KdddK",
    2:   ".KKK.",
}

# Forward horizontal plasma lightsaber projecting straight out of the extended right arm on Attack[2] & [3]
# Anchor (0, 0) = right-arm extended wrist emitter tip
SABER_STRIKE = {
    -2: ".KK.cCcCc.",
    -1: "KMMcIWWWWWI",
    0:  "KddcIWWWWWI",
    1:  ".KK.cCcCc.",
}

SABER_FOLLOW = {
    -2: ".KK..cCcC.",
    -1: "KMMcIWWWWI",
    0:  "KddcIWWWWC",
    1:  ".KK..cCcC.",
}

# Sweeping bright electric-cyan & white plasma slash arc on Attack[2] (cleanly inside ground y<=40 & cell margin)
SABER_SLASH_ARC = {
    -6: (6,  "ccIIW"),
    -5: (4,  "ccIWWWWWW"),
    -4: (4,  "cIWWWWWWWW"),
    -3: (6,  "cIWWWWWWWWI"),
    -2: (8,  "IWWWWWWWWI"),
    -1: (9,  "IWWWWWWWWII"),
    0:  (10, "IWWWWWWWWC"),
    1:  (10, "IWWWWWWWWC"),
    2:  (10, "IWWWWWWWWC"),
    3:  (9,  "IWWWWWWWC"),
    4:  (8,  "cIWWWWWWc"),
    5:  (7,  "ccIWWWWcc"),
}

# Subtle dissipating cyan plasma sparks on Attack[3]
SABER_SPARKS = {
    -4: (13, ".I"),
    -2: (15, "C."),
    2:  (14, "c."),
}

# Flickering shorting saber on Death[0] and retracting dying blade on Death[1]
SABER_SHORT = {
    -7: "..c..",
    -6: ".cI..",
    -5: "..W..",
    -4: ".cIc.",
    -3: ".CWI.",
    -2: ".cIc.",
    -1: ".cCc.",
    0:  "KMMdK",
    1:  "KdddK",
    2:  ".KKK.",
}

SABER_RETRACT = {
    -3: "..c..",
    -2: ".cIc.",
    -1: ".cCc.",
    0:  "KMMdK",
    1:  "KdddK",
    2:  ".KKK.",
}

FRAMES = {
    'Idle': [
        dict(pose='stand', led='C', visor_glint=True, saber=('up_a', -1, 11)),
        dict(pose='squash', led='I', visor_glint=True, saber=('up_b', -1, 11)),
    ],
    'Run': [
        dict(pose='stand', led='C', visor_glint=True, saber=('up_a', -1, 11)),
        dict(pose='stride_wide', led='I', visor_glint=True, saber=('up_b', -2, 10)),
        dict(pose='stand', led='C', visor_glint=True, saber=('up_a', -1, 11)),
        dict(pose='stride_tuck', led='I', visor_glint=True, saber=('up_b', 0, 10)),
    ],
    'Attack': [
        dict(pose='stand', led='C', visor_glint=True, saber=('up_a', -1, 11)),
        dict(pose='windup', led='I', visor_glint=True, saber=('windup', -2, 10)),
        dict(pose='strike', led='W', visor_glint=True, saber=('strike', 8, 10), arc=True),
        dict(pose='follow', led='I', visor_glint=True, saber=('follow', 7, 11), sparks=True),
    ],
    'Death': [
        dict(pose='stand', led='c', visor_glint=True, saber=('short', -1, 11)),
        dict(pose='kneel', led='d', visor_glint=False, saber=('retract', -1, 8)),
        dict(pose='fallen', led='z', visor_glint=False, saber=None),
        'white',
        'white',
    ],
}


def stamp_dict(canvas, piece, x0, gx, gy, behind=False):
    for dy, s in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + x0 + i, gy + dy)
                if not behind or pos not in canvas:
                    canvas[pos] = ch


def stamp_arc(canvas, piece, gx, gy):
    for dy, (dx, s) in piece.items():
        if gy + dy > 40:
            continue
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + dx + i, gy + dy)
                if pos not in canvas:
                    canvas[pos] = ch


def scale_cell_120(frame, anchor_x=256, anchor_y=496):
    """Uniform nearest-neighbor 120% scale anchored to (256, 496) so A-112 matches
    user's 120%-resized A-111 exactly in height (~230px), ground line, and binary alpha!"""
    nw = int(round(CELL * SCALE_PCT))  # 614
    nh = int(round(CELL * SCALE_PCT))  # 614
    big = frame.resize((nw, nh), Image.Resampling.NEAREST)
    # Map (anchor_x, anchor_y) in 512x512 -> (anchor_x*1.2, anchor_y*1.2) in 614x614,
    # then crop back to 512x512 keeping (anchor_x, anchor_y) pinned!
    sx = int(round(anchor_x * SCALE_PCT)) - anchor_x
    sy = int(round(anchor_y * SCALE_PCT)) - anchor_y
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    crop = big.crop((sx, sy, sx + CELL, sy + CELL))
    out.paste(crop, (0, 0))
    return out


def build_frame(img, frame_idx, spec):
    grid, gx0, gy0 = opt.read_base_frame(img, frame_idx)
    g = opt.style_optimus(grid, spec)
    pose = spec.get('pose', 'stand')

    # On strike pose, give the extended right arm a clean white-silver armored sleeve leading into the saber emitter
    if pose == 'strike' and len(g) > 12:
        for ry in (10, 11):
            row = g[ry]
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            if len(non_k) >= 3:
                # Replace fist tip with emitter connection on right end of extended arm
                row[non_k[-1]] = 'M'
                row[non_k[-2]] = 'S'

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Stamp sweeping cyan plasma slash arc BEHIND the saber blade (and outside body) on Attack[2]
    if spec.get('arc'):
        stamp_arc(canvas, SABER_SLASH_ARC, gx0, gy0 + 10)
    if spec.get('sparks'):
        stamp_arc(canvas, SABER_SPARKS, gx0, gy0 + 10)

    # Stamp right-arm (viewer-left arm) emitter & glowing cyan lightsaber blade!
    saber = spec.get('saber')
    if saber is not None:
        kind, fx, fy = saber
        if kind == 'up_a':
            piece = {dy: s for dy, s in SABER_UP_A.items() if gy0 + fy + dy <= 40}
            stamp_dict(canvas, piece, -2, gx0 + fx, gy0 + fy)
        elif kind == 'up_b':
            piece = {dy: s for dy, s in SABER_UP_B.items() if gy0 + fy + dy <= 40}
            stamp_dict(canvas, piece, -2, gx0 + fx, gy0 + fy)
        elif kind == 'windup':
            piece = {dy: s for dy, s in SABER_WINDUP.items() if gy0 + fy + dy <= 40}
            stamp_dict(canvas, piece, -2, gx0 + fx, gy0 + fy)
        elif kind == 'strike':
            stamp_dict(canvas, SABER_STRIKE, 0, gx0 + fx, gy0 + fy)
        elif kind == 'follow':
            stamp_dict(canvas, SABER_FOLLOW, 0, gx0 + fx, gy0 + fy)
        elif kind == 'short':
            piece = {dy: s for dy, s in SABER_SHORT.items() if gy0 + fy + dy <= 40}
            stamp_dict(canvas, piece, -2, gx0 + fx, gy0 + fy)
        elif kind == 'retract':
            piece = {dy: s for dy, s in SABER_RETRACT.items() if gy0 + fy + dy <= 40}
            stamp_dict(canvas, piece, -2, gx0 + fx, gy0 + fy)

    # Render base 12px cell first, then uniformly scale 120% around (256, 496) to match A-111!
    base = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    for (gx, gy), ch in canvas.items():
        if ch not in PAL:
            raise ValueError(f'Unknown palette key {ch!r}')
        c = opt.hex_rgba(PAL[ch])
        x0 = OX + gx * S
        y0 = OY + gy * S
        x1 = x0 + S
        y1 = y0 + S
        if x0 < 0 or y0 < 0 or x1 > CELL or y1 > CELL:
            raise ValueError(f'Art pixel ({gx},{gy}) clips 512x512 cell: {(x0, y0, x1, y1)}')
        base.paste(c, (x0, y0, x1, y1))

    return scale_cell_120(base)


def build_previews(dst_dir, sheets):
    # Preview 1: All 5 motions of A-112 in labeled rows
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
    draw.text((10, 8), 'A-112 Lightsaber Optimus (120% scale matched to A-111, 512x512, ENDESGA 64)', fill=(170, 248, 255, 255))
    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(225, 240, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (54, 60, 74, 255))
            crop = fr.crop((32, 160, 496, 512))  # 464x352
            cr = crop.resize((tile, int(tile * 352 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 160) * cr.height / 352)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Preview 2: Side-by-side comparison directly with newly installed 120% A-111 & old A-112 & A-212 & Shieldbearer!
    refs = [
        ('A-112 (NEW Idle)', sheets['Idle'][0]),
        ('A-112 (NEW Atk)', sheets['Attack'][2]),
    ]
    for label, rel in (
        ('A-111 (NEW 120%)', os.path.join('A-111', 'Idle.png')),
        ('A-111 (NEW Atk)', os.path.join('A-111', 'Attack.png')),
        ('A-112 (OLD)', os.path.join('A-112', 'Idle.png')),
        ('A-212', os.path.join('A-212', 'Idle.png')),
        ('Shieldbearer', os.path.join('Shieldbearer', 'Idle.png')),
    ):
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            idx = 2 if 'Atk' in label and im.width >= 3 * CELL else 0
            refs.append((label, im.crop((idx * CELL, 0, (idx + 1) * CELL, CELL))))

    ctile = 176
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (28, 32, 42, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'A-112 (NEW) vs A-111 (NEW 120%) & Roster Consistency Comparison (same scale & ground y=496)', fill=(235, 242, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (140, 252, 255, 255) if i < 2 else ((165, 255, 195, 255) if i < 4 else (230, 235, 245, 255))
        cdraw.text((cx + 4, header), name, fill=col)
        bg_c = (58, 72, 84, 255) if i < 2 else (52, 58, 72, 255)
        bg = Image.new('RGBA', (ctile, ctile), bg_c)
        crop = fr.crop((32, 160, 496, 512))
        cr = crop.resize((ctile, int(ctile * 352 / 464)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 160) * cr.height / 352)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))

    comp_path = os.path.join(dst_dir, 'comparison_a111.png')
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
            bg = Image.new('RGBA', (256, 256), (50, 56, 70, 255))
            crop = fr.crop((32, 160, 496, 512))  # 464x352
            cr = crop.resize((256, 194), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 194))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'a112_{m}.gif')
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
    sys.path.insert(0, ROOT)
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
        ymax_list = []
        border_touch = 0
        for fi in range(nf):
            cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
            ys, xs = np.where(cell[..., 3] > 0)
            ymax_list.append(int(ys.max()) + 1)
            if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
                border_touch += 1
        status = 'PASS' if (partial == 0 and not off and border_touch == 0 and all(494 <= y <= 497 for y in ymax_list)) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymax_list} border={border_touch}')
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets = {}
    for motion, specs in FRAMES.items():
        src_img = Image.open(os.path.join(BASE_DIR, motion + '.png')).convert('RGBA')
        frames = []
        for i, spec in enumerate(specs):
            if spec == 'white':
                frames.append(opt.silhouette(frames[2], (255, 255, 255, 255)))
            else:
                frames.append(build_frame(src_img, i, spec))
        sheets[motion] = frames

    idle0 = sheets['Idle'][0]
    shift = int(round(S * SCALE_PCT))
    sheets['BeAttacked'] = [
        opt.silhouette(idle0, (255, 0, 0, 255), -shift),
        opt.silhouette(idle0, (255, 0, 0, 255), 0),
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

    ok = verify_sheets(dst_dir)
    if not ok:
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
