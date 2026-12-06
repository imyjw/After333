#!/usr/bin/env python3
"""판타지 유니콘(Unicorn) Idle 4컷 애니메이션 스프라이트 생성기 v8 (사용자 첨부 33x33 픽셀 원화 기반).

디자인 핵심 (docs/pixel_art_style_guide.md 기준):
- 사용자 첨부 픽셀 원화(unicorn_pixel_source.png, 네이티브 33x33 아트 픽셀)를 1:1 격자로 추출해
  ENDESGA 64 + #000000 팔레트(<=12색, 알파 0/255)로 선명하게 정리.
- 64x64 네이티브 아트 픽셀 -> 8배 최근접 확대 512x512 셀 (4컷 = 2048x512), 바닥 여백 16px(y_max=496), border=0.
- 4컷 Idle 움직임 (유료 픽셀 팩 표준 방식):
  - 4개 다리와 발굽은 접지선(y_max=496)에 단단히 고정
  - 컷 1~2에서 상체·목·머리·뿔이 호흡에 맞춰 1 아트px 내려오며(몸통 1줄 압축) 안정적인 호흡감 표현
  - 컷 2~3에서 풍성한 꼬리가 바람에 따라 1 아트px 살랑이며 자연스러운 4컷 루프 완성

사용:
  py Tools/Art/PixelStyle/Characters/Unicorn/unicorn_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/UnicornPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'UnicornPixel')
SRC_PNG = os.path.join(HERE, 'unicorn_pixel_source.png')

CELL = 512
SCALE = 8
N = CELL // SCALE  # 64x64 native art-pixel grid -> 512x512
GROUND_ROW = 61    # row 61 inclusive -> y_max = 62 * 8 = 496 (exact 16px bottom margin)
SRC_N = 33         # exact native art-pixel dimensions of unicorn_pixel_source.png

# Curated ENDESGA 64 + #000000 subset preserving the crisp pure-white / cool-silver coat & golden horn
CURATED_HEX = [
    '#000000',  # pure black 1px outline, eye & nostril
    '#ffffff',  # bright pure-white coat highlight
    '#c7cfdd',  # cool pearl-white coat
    '#92a1b9',  # cool moonlight silver-gray shade
    '#657392',  # deep silver-slate shadow & hooves
    '#b4b4b4',  # soft neutral light-gray blend
    '#858585',  # mid neutral gray shadow
    '#5d5d5d',  # dark charcoal shadow
    '#ffeb57',  # bright golden horn highlight
    '#ffc825',  # golden horn mid
    '#ffa214',  # warm amber-gold horn shade
    '#bf6f4a',  # dark bronze-gold horn base shadow
]

CURATED_RGB = np.array(
    [[int(h[i:i + 2], 16) for i in (1, 3, 5)] for h in CURATED_HEX],
    dtype=np.int32,
)


def quantize_curated(rgb_arr):
    """Nearest-color weighted RGB quantization strictly onto CURATED_HEX (ENDESGA 64 + #000000)."""
    flat = rgb_arr.reshape(-1, 3).astype(np.int32)
    c = flat[:, None, :]
    p = CURATED_RGB[None, :, :]
    rmean = (c[..., 0] + p[..., 0]) // 2
    dr = c[..., 0] - p[..., 0]
    dg = c[..., 1] - p[..., 1]
    db = c[..., 2] - p[..., 2]
    dist = (((512 + rmean) * dr * dr) >> 8) + 4 * dg * dg + (((767 - rmean) * db * db) >> 8)
    idx = np.argmin(dist, axis=1)
    return CURATED_RGB[idx].astype(np.uint8).reshape(rgb_arr.shape)


def extract_base_33x33(src_path):
    """Extract the exact 33x33 native art-pixel grid from the uploaded Unicorn sprite."""
    im = Image.open(src_path).convert('RGBA')
    arr = np.array(im)
    H, W = arr.shape[:2]
    xs = np.linspace(0, W, SRC_N + 1)
    ys = np.linspace(0, H, SRC_N + 1)
    raw = np.zeros((SRC_N, SRC_N, 4), dtype=np.uint8)
    for j in range(SRC_N):
        yc = int((ys[j] + ys[j + 1]) * 0.5)
        y0, y1 = max(0, yc - 2), min(H, yc + 3)
        for i in range(SRC_N):
            xc = int((xs[i] + xs[i + 1]) * 0.5)
            x0, x1 = max(0, xc - 2), min(W, xc + 3)
            patch = arr[y0:y1, x0:x1]
            if np.median(patch[..., 3]) >= 128:
                rgb = np.median(patch[..., :3], axis=(0, 1))
                raw[j, i] = (int(round(rgb[0])), int(round(rgb[1])), int(round(rgb[2])), 255)
    q = quantize_curated(raw[..., :3])
    grid = np.zeros_like(raw)
    mask = raw[..., 3] > 0
    grid[mask, :3] = q[mask]
    grid[mask, 3] = 255
    return grid


def build_frame(base, phase):
    """Build one 512x512 frame (64x64 native x8) with clean 4-frame Idle breathing & tail sway."""
    canvas = np.zeros((N, N, 4), dtype=np.uint8)
    # Place 33x33 sprite horizontally centered, bottom row touching GROUND_ROW = 61 (y_max = 496)
    ox = (N - SRC_N) // 2 + 1     # 16 -> x in [16..48]
    oy = GROUND_ROW - SRC_N + 1   # 29 -> y in [29..61]

    # Separate legs (rows >= 21, x >= 7) vs upper body (rows <= 20) vs sweeping tail (x <= 7, rows 13..28)
    # Frame 0: exact base pose
    # Frame 1: upper body breathes down 1 art-px (legs planted), tail stays
    # Frame 2: upper body breathes down 1 art-px (legs planted), tail swishes 1 art-px left
    # Frame 3: upper body returns up, lower tail tip trails 1 art-px left
    body_dy = 1 if phase in (1, 2) else 0
    tail_dx_full = -1 if phase == 2 else 0
    tail_dx_tip = -1 if phase == 3 else 0

    # 1) Draw grounded legs first (rows 20..32, x >= 7) so they stay 100% locked to y_max = 496
    for j in range(20, SRC_N):
        for i in range(7, SRC_N):
            if base[j, i, 3] > 0:
                canvas[oy + j, ox + i] = base[j, i]

    # 2) Draw upper body, neck, head, mane, horn (rows 0..20, x >= 7) shifted by body_dy
    for j in range(0, 21):
        for i in range(7, SRC_N):
            if base[j, i, 3] > 0:
                canvas[oy + j + body_dy, ox + i] = base[j, i]

    # 3) Draw flowing tail (x in 0..7, rows 12..29) with gentle breeze sway
    for j in range(12, 30):
        for i in range(0, 8):
            if base[j, i, 3] > 0:
                dx = tail_dx_full if j >= 15 else 0
                if tail_dx_tip != 0 and j >= 21:
                    dx = tail_dx_tip
                dy = body_dy if j <= 20 else 0
                tx = ox + i + dx
                ty = oy + j + dy
                if 1 <= tx < N - 1 and 1 <= ty <= GROUND_ROW:
                    # Do not overwrite near-hind-leg interior when tail stays attached at x=7
                    if i == 7 and canvas[ty, tx, 3] > 0 and dx == 0:
                        continue
                    canvas[ty, tx] = base[j, i]

    # When tail shifts left by 1px on phase 2, bridge the 1px attachment column at x = ox + 7 so tail stays seamlessly connected to rump
    if tail_dx_full == -1:
        for j in range(15, 21):
            if base[j, 7, 3] > 0 and canvas[oy + j + body_dy, ox + 7, 3] == 0:
                canvas[oy + j + body_dy, ox + 7] = base[j, 7]

    # Re-ensure clean 1px black outline around any newly exposed tail edge without adding stray pixels
    # (already outlined in base 33x33, just guard continuity on tip shift)
    if tail_dx_tip == -1:
        for j in range(20, 23):
            if base[j, 6, 3] > 0 and canvas[oy + j, ox + 6, 3] == 0:
                canvas[oy + j, ox + 6] = base[j, 6]

    native = Image.fromarray(canvas, 'RGBA')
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
    status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border == 0 and len(colors) <= 24 and all(y == 496 for y in ymaxs)) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad8x8={bad_blocks} ymax={ymaxs} w={widths} h={heights} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    pad = 12
    tile = 216
    header = 34
    items = [(f'Unicorn v8[{i}]', fr) for i, fr in enumerate(frames)]
    for label, rel in [('ElfScout (Ref)', 'ElfLongbowScout/Idle.png'), ('Goblin (Ref)', 'Goblin/Idle.png')]:
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            items.append((label, im.crop((0, 0, CELL, CELL))))

    cw = pad + len(items) * (tile + pad)
    ch = header + tile + 22 + pad
    prev = Image.new('RGBA', (cw, ch), (22, 26, 38, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'Unicorn Idle v8 (Exact 33x33 Pixel Art x8, 4f, 512x512, ENDESGA 64, y_max=496) vs ElfScout / Goblin', fill=(180, 245, 255, 255))
    for i, (name, fr) in enumerate(items):
        cx = pad + i * (tile + pad)
        is_new = i < 4
        draw.text((cx + 4, header), name, fill=(165, 245, 255, 255) if is_new else (210, 220, 238, 255))
        bg = Image.new('RGBA', (tile, tile), (34, 38, 54, 255) if is_new else (46, 48, 60, 255))
        crop = fr.crop((80, 184, 432, 512))  # 352x328
        cr = crop.resize((tile, int(tile * 328 / 352)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((496 - 184) * cr.height / 328)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 170))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'unicorn_idle_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (34, 38, 54, 255))
        crop = fr.crop((80, 184, 432, 512))
        cr = crop.resize((256, int(256 * 328 / 352)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - cr.height))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'unicorn_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=165, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    if not os.path.exists(SRC_PNG):
        raise FileNotFoundError(f'Missing pixel source: {SRC_PNG}')
    os.makedirs(dst_dir, exist_ok=True)
    base = extract_base_33x33(SRC_PNG)
    frames = [build_frame(base, i) for i in range(4)]
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    save_previews(dst_dir, frames)
    if not verify_sheet(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
