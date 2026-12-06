#!/usr/bin/env python3
"""마법 증폭진(MagicAmplificationCircle) 중심 코어 일렁임 Idle 6컷 애니메이션 생성기 v2.

특징:
- 사용자 제공 512x512 마법 증폭진 원화(magic_circle_source.png)에서
  **외곽 룬 띠와 육망성(rad >= 0.42)은 픽셀 그대로 완전히 고정**하고,
  **중심 코어 영역(rad < 0.41)만 일렁일렁거리도록** 6컷(3072x512) 완전 루프 애니메이션을 생성한다.
- 중심 코어 일렁임 연출 (알파 0/255 유지):
  1) 중심 어두운 코어 내부(rad < 0.32)에 동심원 마력 수면 파동(어두운 남색 -> 파랑 -> 시안/보라 아지랑이)이 안쪽에서 바깥으로 일렁이며 퍼짐
  2) 코어 테두리 시안 이중 고리(0.26 <= rad < 0.41)가 수면처럼 부드럽게 일렁이고(rad >= 0.42는 0px 완전 고정) 밝기가 호흡하듯 맥동
  3) 중심 코어 바로 위에서만 시안·보라 도트 마력 아지랑이가 일렁이며 피어오름

사용:
  py Tools/Art/PixelStyle/Buildings/MagicAmplificationCircle/magic_amplification_circle_idle.py [출력폴더]
기본 출력 폴더: TempBuild/MagicAmplificationCirclePixel (Assets/는 수정하지 않음)
"""
import os
import sys
import math
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'MagicAmplificationCirclePixel')
SRC_PNG = os.path.join(HERE, 'magic_circle_source.png')

CELL = 512
FRAMES = 6


def build_frame(src_arr, frame_idx):
    """Build one 512x512 frame where outer rune band is 100% static and ONLY center core shimmers."""
    h, w = src_arr.shape[:2]
    assert h == CELL and w == CELL
    phase = 2.0 * math.pi * frame_idx / FRAMES

    ys_all, xs_all = np.where(src_arr[..., 3] > 0)
    cx = (xs_all.min() + xs_all.max()) * 0.5   # ~256
    cy = (ys_all.min() + ys_all.max()) * 0.5   # ~420
    rx = max(1.0, (xs_all.max() - xs_all.min()) * 0.5)  # ~194
    ry = max(1.0, (ys_all.max() - ys_all.min()) * 0.5)  # ~92

    yy, xx = np.indices((h, w), dtype=np.float32)
    nx = (xx - cx) / rx
    ny = (yy - cy) / ry
    rad = np.sqrt(nx * nx + ny * ny)
    ang = np.arctan2(ny, nx)

    # Start from exact unmodified source (outer rune ring + hexagram stay 100% pixel-identical!)
    out = src_arr.copy()

    # 1) Two-tier shimmer warp mask:
    #    - Center core (rad <= 0.31): full organic ripple (1.0)
    #    - Hexagram zone (0.31 < rad < 0.78): very subtle gentle shimmer (~0.32, tapering smoothly to 0.0 at rad=0.80)
    #    - Outer rune band (rad >= 0.81): 100% STATIC (0.0)
    core_part = np.clip((0.40 - rad) / 0.09, 0.0, 1.0)
    hex_part = 0.32 * np.clip((0.80 - rad) / 0.08, 0.0, 1.0)
    warp_weight = np.maximum(core_part, hex_part)
    in_warp_zone = warp_weight > 0.0

    wave_x = (
        2.4 * np.sin(yy * 0.14 - phase) +
        1.4 * np.cos(rad * 14.0 - phase) * np.cos(ang)
    ) * warp_weight
    wave_y = (
        1.8 * np.sin(xx * 0.09 + phase) +
        1.2 * np.sin(rad * 14.0 - phase)
    ) * warp_weight

    src_x = np.clip(np.round(xx - wave_x).astype(np.int32), 0, w - 1)
    src_y = np.clip(np.round(yy - wave_y).astype(np.int32), 0, h - 1)

    warped = src_arr[src_y, src_x]
    out[in_warp_zone] = warped[in_warp_zone]

    # 2) Luminous liquid-arcane ripple waves INSIDE the dark center core pool (rad < 0.31)
    rgb = out[..., :3].astype(np.float32)
    fg = out[..., 3] > 0
    lum = 0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]

    # Inner dark core well: rad < 0.31 and originally dark navy
    dark_well = fg & (rad < 0.31) & (lum < 68.0)
    # Quantize coordinates to 4x4 pixel-art blocks for crisp pixel-art arcane ripples inside the well!
    bx = (np.floor(xx / 4.0) * 4.0 + 2.0 - cx) / rx
    by = (np.floor(yy / 4.0) * 4.0 + 2.0 - cy) / ry
    brad = np.sqrt(bx * bx + by * by)
    bang = np.arctan2(by, bx)

    # Undulating concentric arcane ripple expanding outward from center + gentle organic wobble
    wobble = 0.035 * np.sin(bang * 3.0 + phase) + 0.025 * np.cos(bang * 2.0 - phase)
    ripple = np.sin((brad + wobble) * 26.0 - phase)
    ripple2 = np.cos((bx * 10.0 - by * 14.0) + phase)
    pool_energy = 0.68 * ripple + 0.32 * ripple2  # roughly [-1..1]

    # Paint crisp stepped pixel-art arcane ripples inside the dark center core!
    # Crest 1: vivid electric cyan-white shimmer highlights
    crest_hi = dark_well & (pool_energy > 0.68) & (brad < 0.28)
    # Crest 2: luminous azure-cyan undulating wave bands
    crest_mid = dark_well & (pool_energy > 0.32) & (~crest_hi)
    # Crest 3: subtle mystic violet-blue undertone
    crest_violet = dark_well & (pool_energy > 0.05) & (pool_energy <= 0.32) & (np.sin(bang * 2.0 - phase) > 0.2)

    rgb[crest_violet] = np.array([62.0, 38.0, 168.0], dtype=np.float32)
    rgb[crest_mid] = np.array([18.0, 128.0, 224.0], dtype=np.float32)
    rgb[crest_hi] = np.array([115.0, 238.0, 255.0], dtype=np.float32)

    # 3) Core border ring pulse (rad 0.24..0.40) + very subtle hexagram shimmer pulse (rad 0.40..0.78)
    core_ring = fg & (rad >= 0.24) & (rad < 0.40) & (lum >= 68.0)
    ring_pulse = 0.5 + 0.5 * np.sin(2.0 * ang - phase + rad * 12.0)
    ring_boost = (ring_pulse - 0.35) * 68.0
    rgb[core_ring, 0] = np.clip(rgb[core_ring, 0] + ring_boost[core_ring] * 0.70, 0, 255)
    rgb[core_ring, 1] = np.clip(rgb[core_ring, 1] + ring_boost[core_ring] * 0.95, 0, 255)
    rgb[core_ring, 2] = np.clip(rgb[core_ring, 2] + ring_boost[core_ring] * 1.05, 0, 255)

    hex_lines = fg & (rad >= 0.40) & (rad < 0.78) & (lum >= 68.0)
    hex_pulse = 0.5 + 0.5 * np.sin(rad * 8.0 - phase + ang)
    hex_boost = (hex_pulse - 0.45) * 32.0
    rgb[hex_lines, 0] = np.clip(rgb[hex_lines, 0] + hex_boost[hex_lines] * 0.65, 0, 255)
    rgb[hex_lines, 1] = np.clip(rgb[hex_lines, 1] + hex_boost[hex_lines] * 0.85, 0, 255)
    rgb[hex_lines, 2] = np.clip(rgb[hex_lines, 2] + hex_boost[hex_lines] * 0.95, 0, 255)

    out[..., :3] = rgb.astype(np.uint8)
    out[..., 3] = np.where(fg, 255, 0).astype(np.uint8)

    # 4) Subtle pixel-art mana wisps rising ONLY from the center core (rad <= 0.26)
    def put_block(px_x, px_y, rgba, size=4):
        x0 = int(round(px_x / size)) * size
        y0 = int(round(px_y / size)) * size
        if 4 <= x0 <= w - size - 4 and 4 <= y0 <= h - size - 4:
            # Never overwrite the static outer rune band (only draw above circle or inside core)
            nx_b = (x0 + size * 0.5 - cx) / rx
            ny_b = (y0 + size * 0.5 - cy) / ry
            r_b = math.hypot(nx_b, ny_b)
            if out[y0, x0, 3] == 0 or r_b < 0.34:
                out[y0:y0 + size, x0:x0 + size] = rgba

    C_W = (255, 255, 255, 255)
    C_I = (148, 253, 255, 255)
    C_C = (12, 241, 255, 255)
    C_B = (0, 152, 220, 255)
    C_M = (212, 102, 255, 255)
    C_P = (140, 68, 224, 255)

    core_wisps = [
        # (offset_x_frac, offset_y_frac, max_rise, col_hi, col_lo, phase_offset)
        (-0.18, -0.05, 76, C_I, C_C, 0),
        (-0.07, -0.10, 92, C_W, C_I, 2),
        (0.04,  -0.06, 86, C_C, C_B, 4),
        (0.16,  -0.04, 74, C_M, C_P, 1),
        (-0.12,  0.04, 80, C_C, C_B, 3),
        (0.10,   0.03, 82, C_I, C_C, 5),
    ]
    for ox_f, oy_f, max_rise, col_hi, col_lo, po in core_wisps:
        u = ((frame_idx + po) % FRAMES) / float(FRAMES)
        bx0 = cx + ox_f * rx
        by0 = cy + oy_f * ry
        sway = math.sin(u * 2.0 * math.pi + po * 1.1) * 7.0
        cur_x = bx0 + sway
        cur_y = by0 - 26.0 - u * max_rise
        if u < 0.72:
            put_block(cur_x, cur_y, col_hi, size=4)
            put_block(cur_x - sway * 0.25, cur_y + 4, col_lo, size=4)
            if 0.15 <= u <= 0.55:
                put_block(cur_x, cur_y - 4, C_W if col_hi == C_I else col_hi, size=4)
        else:
            put_block(cur_x, cur_y, col_lo, size=4)

    return Image.fromarray(out, 'RGBA')


def save_previews(dst_dir, frames):
    pad = 10
    tile = 216
    header = 34
    cw = pad + len(frames) * (tile + pad)
    ch = header + tile + 22 + pad
    prev = Image.new('RGBA', (cw, ch), (16, 18, 30, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'MagicAmplificationCircle Idle v2 (6f, 3072x512, Static Outer Rune Ring + Shimmering Center Core)', fill=(155, 240, 255, 255))
    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), f'Frame {i}', fill=(165, 245, 255, 255))
        bg = Image.new('RGBA', (tile, tile), (24, 26, 42, 255))
        crop = fr.crop((32, 224, 480, 512))  # 448x288
        cr = crop.resize((tile, int(tile * 288 / 448)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'magic_circle_idle_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (288, 224), (20, 22, 36, 255))
        crop = fr.crop((32, 200, 480, 512))  # 448x312
        cr = crop.resize((288, int(288 * 312 / 448)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 224 - cr.height))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=128))
    gif_path = os.path.join(dst_dir, 'magic_circle_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=115, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    if not os.path.exists(SRC_PNG):
        raise FileNotFoundError(f'Missing source image: {SRC_PNG}')
    os.makedirs(dst_dir, exist_ok=True)
    src_arr = np.array(Image.open(SRC_PNG).convert('RGBA'))
    frames = [build_frame(src_arr, i) for i in range(FRAMES)]
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    # Verify outer rune band (rad >= 0.82) is 100% unchanged across all 6 frames!
    ys_all, xs_all = np.where(src_arr[..., 3] > 0)
    cx, cy = (xs_all.min() + xs_all.max()) * 0.5, (ys_all.min() + ys_all.max()) * 0.5
    rx, ry = (xs_all.max() - xs_all.min()) * 0.5, (ys_all.max() - ys_all.min()) * 0.5
    yy, xx = np.indices((CELL, CELL), dtype=np.float32)
    outer_mask = (np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2) >= 0.82) & (src_arr[..., 3] > 0)
    arr = np.array(sheet)
    partial = int(((arr[..., 3] > 0) & (arr[..., 3] < 255)).sum())
    outer_diffs = []
    for fi in range(FRAMES):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        outer_diffs.append(int((cell[outer_mask] != src_arr[outer_mask]).any(axis=-1).sum()))
    print(f'[CHECK] Idle.png ({FRAMES}f, {sheet.width}x{sheet.height}) partial_alpha={partial} outer_rune_diff_px={outer_diffs}')
    save_previews(dst_dir, frames)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
