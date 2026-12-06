#!/usr/bin/env python3
"""화염포 장착 옵티머스(Flamethrower-Arm Optimus) 5종 애니메이션 스프라이트 시트 생성기.

디자인 핵심:
- A-111 / A-112와 동일한 테슬라 옵티머스 SD 치비 본체 & 120% 크기(본체 높이 ~230px, y_max=496)
- 오른팔(스프라이트 상 왼쪽 팔) 끝의 다크 건메탈·붉은 연료 띠·확장형 포구 화염포와 불꽃
- 동작 구성:
  - Idle (4f, 2048x512): 본체 2컷 호흡 x 4단계 불꽃 일렁임 & 불티
  - Run (4f, 2048x512): 4컷 보행 루프 + 이동에 맞춰 뒤로 흐르는 불꽃
  - Attack (4f, 2048x512): 대기 -> 점화 예열 -> 전방 수평 화염포 화염 방사 -> 잔여 불꽃/불티 회수
  - Death (5f, 2560x512): 경직(불꽃 약화) -> 무릎 꿇기(불티 소멸) -> 전원 차단 쓰러짐 -> 흰 실루엣 소멸
  - BeAttacked (2f, 1024x512): 표준 피격 붉은 플래시
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 소멸 흰 실루엣(#ffffff)

사용:
  py Tools/Art/PixelStyle/Characters/FlameOptimus/flame_optimus_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/FlameOptimusPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BASE_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'FlameOptimusPixel')

sys.path.insert(0, os.path.join(ROOT, 'Tools', 'Art', 'PixelStyle', 'Characters', 'Optimus'))
import optimus_sprites as opt

S = opt.S          # 12px base art pixel before 120% uniform nearest-neighbor scale
OX = opt.OX        # 4
OY = opt.OY        # 4
CELL = opt.CELL    # 512
SCALE_PCT = 1.20   # exact 1:1 height match to A-111 & A-112 (~230px)

PAL = dict(opt.PAL)
PAL.update({
    'R': '#ea323c',  # bright crimson fuel band & outer flame tip
    'r': '#c42430',  # deep red fuel tank accent / dark flame edge
    'F': '#ff5000',  # blazing fiery red-orange flame
    'O': '#ffa214',  # vivid orange flame body
    'Y': '#ffc825',  # warm golden-yellow inner flame
    'y': '#ffeb57',  # bright yellow hot flame core
    'e': '#ed7614',  # glowing muzzle heat rim / ember spark
})

# Upright arm-mounted Flamethrower Cannon (Idle / Run / Attack[0..1] / Death[0..1])
FLAME_CANNON_UP = {
    -6: "KMMMK",
    -5: "KdgMK",
    -4: ".KdM.",
    -3: "KddMK",
    -2: "KrRKK",
    -1: "KddMK",
     0: "KdzdK",
     1: ".KKK.",
}

# 4-phase lively flickering pilot flame for Idle
FLAME_IDLE_PHASES = [
    {
        -13: "...F.",
        -12: "..R..",
        -11: "..FO.",
        -10: ".FOY.",
         -9: ".OYyF",
         -8: ".OYyO",
         -7: ".FYWF",
    },
    {
        -14: "..O..",
        -13: ".....",
        -12: ".RF..",
        -11: ".FO..",
        -10: ".OYF.",
         -9: "FOyYO",
         -8: ".OYWO",
         -7: ".FYWF",
    },
    {
        -14: "...R.",
        -13: "..F..",
        -12: "..OF.",
        -11: ".FOY.",
        -10: ".OYyF",
         -9: "FOyYO",
         -8: ".OYWO",
         -7: ".FYWF",
    },
    {
        -13: ".R...",
        -12: "..FO.",
        -11: ".FOY.",
        -10: ".OYy.",
         -9: ".OYWF",
         -8: "FOyYO",
         -7: ".FYWF",
    },
]

# Run motion: pilot flame swept gently back-upward (up-left) from running breeze!
FLAME_RUN_PHASES = [
    {
        -13: ".R...",
        -12: "..F..",
        -11: ".FO..",
        -10: ".OYF.",
         -9: "FOyYO",
         -8: ".OYWO",
         -7: ".FYWF",
    },
    {
        -13: "R....",
        -12: ".FO..",
        -11: ".OYF.",
        -10: "FOyY.",
         -9: ".OYWO",
         -8: "FOyYO",
         -7: ".FYWF",
    },
    {
        -13: "..R..",
        -12: ".OF..",
        -11: ".FOY.",
        -10: ".OYyF",
         -9: "FOyYO",
         -8: ".OYWO",
         -7: ".FYWF",
    },
    {
        -13: ".F...",
        -12: "..RO.",
        -11: ".FOY.",
        -10: "FOyY.",
         -9: ".OYWF",
         -8: ".OYyO",
         -7: ".FYWF",
    },
]

# Attack[1] Windup: surging high pressurized ignition flame!
FLAME_WINDUP = {
    -15: "..R..",
    -14: ".FO..",
    -13: ".OYF.",
    -12: "FOyYR",
    -11: "FOyYO",
    -10: "OYWyO",
     -9: "OYWWF",
     -8: "FYWYF",
     -7: "RFWFR",
}

# Attack[2] Horizontal Extended Flamethrower Cannon + Roaring Cone of Fire (cleanly inside cell border!)
# Anchor (0, 0) = extended right-arm wrist mount (x0 = gx0 + 6, y0 = gy0 + 10)
FLAME_CANNON_HORIZ_BLAST = {
    -5: "..........R.F..",
    -4: "........RFOOFR.",
    -3: "......RFOYYYOFR",
    -2: ".KKKK.FOYyWWYOF",
    -1: "KdRdKMOWWWWWYyO",
     0: "KdrdKMWWWWWWYyO",
     1: ".KKKK.FOYyWWYOF",
     2: "......RFOYYYOFR",
     3: "........RFOOFR.",
     4: "..........R..F.",
}

# Attack[3] Horizontal Cannon Follow-Through: cooling after-flame jet & drifting embers!
FLAME_CANNON_HORIZ_FOLLOW = {
    -3: ".........R...F.",
    -2: ".KKKK..RF.O....",
    -1: "KdRdKMOYWyOF.R.",
     0: "KdrdKMOYYyOFR..",
     1: ".KKKK..RFOF..O.",
     2: ".........R.....",
}

# Death[0]: sputtering weakened flame
FLAME_DEATH_0 = {
    -10: "..R..",
     -9: ".FO..",
     -8: ".OYF.",
     -7: ".FYe.",
}

# Death[1]: tiny dying ember puff as unit kneels
FLAME_DEATH_1 = {
    -8: "..r..",
    -7: ".eF..",
}


def stamp_dict(canvas, piece, x0, gx, gy, behind=False):
    for dy, s in piece.items():
        if gy + dy > 40:
            continue
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + x0 + i, gy + dy)
                if 1 <= pos[0] <= 40 and 1 <= pos[1] <= 40:
                    if not behind or pos not in canvas:
                        canvas[pos] = ch


def scale_cell_120(frame, anchor_x=256, anchor_y=496):
    nw = int(round(CELL * SCALE_PCT))
    nh = int(round(CELL * SCALE_PCT))
    big = frame.resize((nw, nh), Image.Resampling.NEAREST)
    sx = int(round(anchor_x * SCALE_PCT)) - anchor_x
    sy = int(round(anchor_y * SCALE_PCT)) - anchor_y
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    out.paste(big.crop((sx, sy, sx + CELL, sy + CELL)), (0, 0))
    return out


def render_canvas_120(canvas):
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


def build_frame(src_img, src_fi, spec):
    grid, gx0, gy0 = opt.read_base_frame(src_img, src_fi)
    g = opt.style_optimus(grid, spec)
    pose = spec.get('pose', 'stand')

    if pose == 'strike' and len(g) > 12:
        for ry in (10, 11):
            row = g[ry]
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            if len(non_k) >= 3:
                row[non_k[-1]] = 'M'
                row[non_k[-2]] = 'S'

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    weapon = spec.get('weapon')
    if weapon is not None:
        kind = weapon[0]
        if kind == 'up':
            _, dx, dy, flame_piece, muzzle_ch = weapon
            fx, fy = gx0 + dx, gy0 + dy
            stamp_dict(canvas, FLAME_CANNON_UP, -2, fx, fy)
            if flame_piece is not None:
                stamp_dict(canvas, flame_piece, -2, fx, fy)
            if muzzle_ch:
                canvas[(fx, fy - 6)] = muzzle_ch
        elif kind == 'blast':
            _, dx, dy = weapon
            stamp_dict(canvas, FLAME_CANNON_HORIZ_BLAST, 0, gx0 + dx, gy0 + dy)
        elif kind == 'follow':
            _, dx, dy = weapon
            stamp_dict(canvas, FLAME_CANNON_HORIZ_FOLLOW, 0, gx0 + dx, gy0 + dy)

    return render_canvas_120(canvas)


def build_all_sheets():
    sheets = {}

    # 1) Idle (4 frames: 2f breathing [0,1,0,1] x 4-phase flickering pilot flame)
    idle_src = Image.open(os.path.join(BASE_DIR, 'Idle.png')).convert('RGBA')
    idle_frames = []
    for p in range(4):
        fi = p % 2
        spec = dict(
            pose='stand' if fi == 0 else 'squash',
            led='O' if p % 2 == 0 else 'y',
            visor_glint=True,
            weapon=('up', -1, 11, FLAME_IDLE_PHASES[p], 'e' if p % 2 == 0 else 'O'),
        )
        idle_frames.append(build_frame(idle_src, fi, spec))
    sheets['Idle'] = idle_frames

    # 2) Run (4 frames: athletic stride + breeze-swept pilot flame)
    run_src = Image.open(os.path.join(BASE_DIR, 'Run.png')).convert('RGBA')
    run_specs = [
        dict(pose='stand',       led='O', visor_glint=True, weapon=('up', -1, 11, FLAME_RUN_PHASES[0], 'e')),
        dict(pose='stride_wide', led='y', visor_glint=True, weapon=('up', -2, 10, FLAME_RUN_PHASES[1], 'O')),
        dict(pose='stand',       led='O', visor_glint=True, weapon=('up', -1, 11, FLAME_RUN_PHASES[2], 'e')),
        dict(pose='stride_tuck', led='y', visor_glint=True, weapon=('up',  0, 10, FLAME_RUN_PHASES[3], 'O')),
    ]
    sheets['Run'] = [build_frame(run_src, i, sp) for i, sp in enumerate(run_specs)]

    # 3) Attack (4 frames: ready -> ignition flare -> roaring horizontal flamethrower blast -> cooling embers)
    atk_src = Image.open(os.path.join(BASE_DIR, 'Attack.png')).convert('RGBA')
    atk_specs = [
        dict(pose='stand',  led='O', visor_glint=True, weapon=('up', -1, 11, FLAME_IDLE_PHASES[0], 'e')),
        dict(pose='windup', led='y', visor_glint=True, weapon=('up', -2, 10, FLAME_WINDUP, 'y')),
        dict(pose='strike', led='W', visor_glint=True, weapon=('blast', 6, 10)),
        dict(pose='follow', led='O', visor_glint=True, weapon=('follow', 6, 11)),
    ]
    sheets['Attack'] = [build_frame(atk_src, i, sp) for i, sp in enumerate(atk_specs)]

    # 4) Death (5 frames: sputter -> kneel ember -> fallen extinguished -> white fade x2)
    death_src = Image.open(os.path.join(BASE_DIR, 'Death.png')).convert('RGBA')
    death_specs = [
        dict(pose='stand',  led='r', visor_glint=True,  weapon=('up', -1, 11, FLAME_DEATH_0, 'r')),
        dict(pose='kneel',  led='d', visor_glint=False, weapon=('up', -1,  8, FLAME_DEATH_1, 'd')),
        dict(pose='fallen', led='z', visor_glint=False, weapon=None),
    ]
    death_frames = [build_frame(death_src, i, sp) for i, sp in enumerate(death_specs)]
    white_fallen = opt.silhouette(death_frames[2], (255, 255, 255, 255))
    death_frames.extend([white_fallen, white_fallen])
    sheets['Death'] = death_frames

    # 5) BeAttacked (2 frames: standard red hit-flash silhouette)
    idle0 = sheets['Idle'][0]
    shift = int(round(S * SCALE_PCT))
    sheets['BeAttacked'] = [
        opt.silhouette(idle0, (255, 0, 0, 255), -shift),
        opt.silhouette(idle0, (255, 0, 0, 255), 0),
    ]

    return sheets


def build_previews(dst_dir, sheets):
    tile = 188
    pad = 8
    label_w = 136
    header = 30
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (26, 30, 40, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Flamethrower Optimus - All 5 Motions (120% scale matched to A-111 & A-112, 512x512, ENDESGA 64)', fill=(255, 210, 130, 255))

    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(230, 238, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (48, 54, 68, 255))
            crop = fr.crop((32, 136, 496, 512))  # 464x376
            cr = crop.resize((tile, int(tile * 376 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 136) * cr.height / 376)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Optimus series comparison (FlameOptimus Idle & Attack vs A-112 & A-111)
    refs = [
        ('FlameOpt Idle', sheets['Idle'][0]),
        ('FlameOpt Atk', sheets['Attack'][2]),
    ]
    for label, rel, fi in (
        ('A-112 Idle', os.path.join('A-112', 'Idle.png'), 0),
        ('A-112 Atk',  os.path.join('A-112', 'Attack.png'), 2),
        ('A-111 Idle', os.path.join('A-111', 'Idle.png'), 0),
        ('A-111 Atk',  os.path.join('A-111', 'Attack.png'), 2),
    ):
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            refs.append((label, im.crop((fi * CELL, 0, (fi + 1) * CELL, CELL))))

    ctile = 180
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (26, 30, 40, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'Optimus Series Comparison: FlameOptimus vs A-112 vs A-111 (same 120% scale & ground y=496)', fill=(235, 240, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (255, 200, 120, 255) if i < 2 else (225, 235, 248, 255)
        cdraw.text((cx + 4, header), name, fill=col)
        bg = Image.new('RGBA', (ctile, ctile), (62, 54, 60, 255) if i < 2 else (48, 54, 68, 255))
        crop = fr.crop((32, 136, 496, 512))
        cr = crop.resize((ctile, int(ctile * 376 / 464)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 136) * cr.height / 376)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))
    comp_path = os.path.join(dst_dir, 'comparison_series.png')
    comp.save(comp_path)
    print('wrote', comp_path)


def save_gifs(dst_dir, sheets):
    durations = {
        'Idle': 150,
        'Run': 135,
        'Attack': 130,
        'Death': 180,
        'BeAttacked': 140,
    }
    for m, frames in sheets.items():
        gif_frames = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (46, 52, 66, 255))
            crop = fr.crop((32, 136, 496, 512))  # 464x376
            cr = crop.resize((256, 207), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 207))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'flame_optimus_{m}.gif')
        gif_frames[0].save(out_gif, save_all=True, append_images=gif_frames[1:], duration=durations[m], loop=0, disposal=2)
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
        assert h == CELL and w % CELL == 0
        alpha = arr[..., 3]
        partial = int(((alpha > 0) & (alpha < 255)).sum())
        colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
        off = colors - allowed
        ymaxs = []
        border = 0
        for fi in range(nf):
            cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
            ys, xs = np.where(cell[..., 3] > 0)
            ymaxs.append(int(ys.max()) + 1)
            if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
                border += 1
        status = 'PASS' if (partial == 0 and not off and border == 0 and all(494 <= y <= 497 for y in ymaxs)) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}')
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets = build_all_sheets()
    for m, frames in sheets.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, fr in enumerate(frames):
            sheet.alpha_composite(fr, (i * CELL, 0))
        out_p = os.path.join(dst_dir, f'{m}.png')
        sheet.save(out_p)
        print('wrote', out_p, sheet.size)

    build_previews(dst_dir, sheets)
    save_gifs(dst_dir, sheets)
    if not verify_sheets(dst_dir):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
