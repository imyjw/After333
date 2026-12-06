#!/usr/bin/env python3
"""화염포 장착 옵티머스(Flamethrower-Arm Optimus) Idle 애니메이션 생성기.

디자인 핵심:
- A-111 / A-112와 동일한 테슬라 옵티머스 SD 치비 본체 & 120% 크기(본체 높이 ~230px, y_max=496)
- A-112의 오른팔(스프라이트 상 왼쪽 팔) 광선검 대신, 팔 끝에 장착된 중화기 화염포(다크 건메탈 포신·
  붉은 연료 띠·확장형 금속 포구 노즐)와 포구 끝에서 살아 움직이며 타오르는 불꽃·불티를 구현
- Idle 4프레임(2048x512): 본체 2프레임 호흡([0,1,0,1]) x 4단계 불꽃 일렁임 & 상승 불티 루프
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000), 알파 0/255

사용:
  py Tools/Art/PixelStyle/Characters/FlameOptimus/flame_optimus_idle.py [출력폴더]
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

# Extend Optimus palette with fiery flamethrower & pilot-flame ENDESGA 64 colors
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

# Arm-mounted Flamethrower Cannon (화염포 포신 + 확장형 포구 노즐)
# Anchor (0, 0) = wrist mount on viewer-left arm (character's right arm), extending UPWARD cleanly!
FLAME_CANNON = {
    -6: "KMMMK",   # wide flared metallic muzzle nozzle
    -5: "KdgMK",   # nozzle heat-vent ring
    -4: ".KdM.",   # upper barrel neck
    -3: "KddMK",   # main gunmetal cannon barrel
    -2: "KrRKK",   # crimson fuel-tank warning stripe
    -1: "KddMK",   # lower barrel housing
     0: "KdzdK",   # wrist mount coupler
     1: ".KKK.",   # bottom cap
}

# 4-phase lively flickering pilot flame + rising embers coming straight out of the nozzle (above dy=-6)!
FLAME_PHASES = [
    # Phase 0: lean right, bright yellow-white core + rising ember
    {
        -13: "...F.",
        -12: "..R..",
        -11: "..FO.",
        -10: ".FOY.",
         -9: ".OYyF",
         -8: ".OYyO",
         -7: ".FYWF",
    },
    # Phase 1: flame surges taller & curls left + detached top ember!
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
    # Phase 2: flame widens & sways right with fiery tongue!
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
    # Phase 3: flame curls back smoothly into Phase 0!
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


def stamp_dict(canvas, piece, x0, gx, gy, behind=False):
    for dy, s in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                pos = (gx + x0 + i, gy + dy)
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


def build_idle_frame(src_img, phase):
    fi = phase % 2
    # Warm fiery orange-yellow chest core LED pulsing with the pilot flame!
    led = 'O' if phase % 2 == 0 else 'y'
    spec = dict(pose='stand' if fi == 0 else 'squash', led=led, visor_glint=True)
    grid, gx0, gy0 = opt.read_base_frame(src_img, fi)
    g = opt.style_optimus(grid, spec)

    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch

    # Anchor flamethrower cannon on the viewer-left arm (character's right arm), exact same slot as A-112!
    fx = gx0 - 1
    fy = gy0 + 11
    cannon_piece = {dy: s for dy, s in FLAME_CANNON.items() if fy + dy <= 40}
    stamp_dict(canvas, cannon_piece, -2, fx, fy)

    # Stamp lively flickering flame shooting straight out of the flared nozzle mouth!
    stamp_dict(canvas, FLAME_PHASES[phase], -2, fx, fy)

    # Subtle warm orange muzzle-glow pixel on the center top rim of nozzle
    canvas[(fx, fy - 6)] = 'e' if phase % 2 == 0 else 'O'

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


def build_previews(dst_dir, frames):
    tile = 200
    pad = 10
    header = 30
    pw = pad + len(frames) * (tile + pad)
    ph = header + tile + 24 + pad
    prev = Image.new('RGBA', (pw, ph), (26, 30, 40, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Flamethrower Optimus Idle (4 frames, 120% scale matched to A-111 & A-112, 512x512, ENDESGA 64)', fill=(255, 210, 130, 255))
    labels = ['f0: Flame Flicker 1', 'f1: Flame Surge', 'f2: Flame Sway', 'f3: Flame Curl']
    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), labels[i], fill=(255, 225, 165, 255))
        bg = Image.new('RGBA', (tile, tile), (48, 54, 68, 255))
        crop = fr.crop((48, 136, 464, 512))  # 416x376
        cr = crop.resize((tile, int(tile * 376 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((496 - 136) * cr.height / 376)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Side-by-side Optimus family comparison: FlameOptimus vs A-112 vs A-111 vs A-212!
    refs = [('FlameOptimus (NEW)', frames[0]), ('FlameOptimus (f1)', frames[1])]
    for uname in ('A-112', 'A-111', 'A-212', 'Shieldbearer'):
        p = os.path.join(UNIT_DIR, uname, 'Idle.png')
        if os.path.exists(p):
            refs.append((uname, Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL))))
    ctile = 180
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (26, 30, 40, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'Optimus Series Comparison: FlameOptimus (NEW) vs A-112 vs A-111 (same scale & ground y=496)', fill=(235, 240, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (255, 200, 120, 255) if i < 2 else (225, 235, 248, 255)
        cdraw.text((cx + 4, header), name, fill=col)
        bg = Image.new('RGBA', (ctile, ctile), (62, 56, 62, 255) if i < 2 else (48, 54, 68, 255))
        crop = fr.crop((48, 136, 464, 512))
        cr = crop.resize((ctile, int(ctile * 376 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 136) * cr.height / 376)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))
    comp_path = os.path.join(dst_dir, 'comparison_series.png')
    comp.save(comp_path)
    print('wrote', comp_path)

    # Animated GIF
    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (46, 52, 66, 255))
        crop = fr.crop((48, 136, 464, 512))
        cr = crop.resize((256, 231), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - 231))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'flame_optimus_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=150, loop=0, disposal=2)
    print('wrote', gif_path)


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
    ymaxs = []
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        ymaxs.append(int(ys.max()) + 1)
        if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
            border += 1
    ok = (partial == 0 and not off and border == 0 and all(494 <= y <= 497 for y in ymaxs))
    print(f"[{'PASS' if ok else 'FAIL'}] {path} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}")
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    src_img = Image.open(os.path.join(BASE_DIR, 'Idle.png')).convert('RGBA')
    frames = [build_idle_frame(src_img, p) for p in range(4)]

    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_path = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_path)
    print('wrote', out_path, sheet.size)

    build_previews(dst_dir, frames)
    if not verify_sheet(out_path):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
