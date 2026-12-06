#!/usr/bin/env python3
"""백린 수류탄(White Phosphorus Grenade) 지속 효과 타일용 작은 불꽃 루프 VFX 생성기.

규격:
- 64x64 네이티브 픽셀 격자 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- 6프레임 심리스 루프 가로 시트 (3072x512), 순수 ENDESGA 64 팔레트 RGB + 0/255 알파만 사용
- 타일 중앙(유닛·건물 자리)을 비우고 네 모서리·앞쪽 바닥 가장자리에 작은 백린 불꽃 5개와
  미세한 흰 백린 연기·불티가 자연스럽게 타오르는 루프 애니메이션으로 제작

사용:
  py Tools/Art/PixelStyle/Vfx/WhitePhosphorusGrenade/white_phosphorus_tile_flame_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/WhitePhosphorusTileFlameVfx
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'WhitePhosphorusTileFlameVfx')

NATIVE = 64
SCALE = 8
CELL = 512
FRAMES = 6

# Pure ENDESGA 64 white-phosphorus fire & smoke palette
RGB = {
    'W':  (0xff, 0xff, 0xff),  # white-hot phosphorus core & bright smoke wisp
    'IV': (0xf9, 0xe6, 0xcf),  # warm ivory white smoke
    'S1': (0xc7, 0xcf, 0xdd),  # soft pale white-grey smoke
    'Y1': (0xff, 0xeb, 0x57),  # incandescent yellow-white inner flame
    'Y2': (0xff, 0xc8, 0x25),  # bright golden flame
    'O1': (0xff, 0xa2, 0x14),  # rich amber-orange fire
    'O2': (0xff, 0x50, 0x00),  # vivid burning phosphorus orange-red
    'R1': (0xea, 0x32, 0x3c),  # hot crimson flame rim / ember
}

# Small flame clusters placed around the tile perimeter so they stay clearly visible
# both on empty tiles and around the feet/edges of any unit or building on the tile.
# (base_x, base_y, width_px, height_px, phase_offset, smoke_strength)
FLAMES = [
    (12.0, 56.0, 8.8, 12.5, 0.0,  0.9),  # front-left primary small flame
    (51.5, 56.5, 8.4, 11.5, 2.1,  0.8),  # front-right primary small flame
    (11.0, 23.0, 6.8,  9.5, 4.2,  0.6),  # back-left secondary flame
    (52.5, 24.5, 6.8,  9.0, 1.1,  0.6),  # back-right secondary flame
    (32.0, 59.0, 6.4,  7.5, 3.2,  0.4),  # front-center low burning phosphorus tongue
]

# Tiny glowing ember / phosphorus flecks scattered near the flame bases
# (x, y, phase_offset, rise_px, drift_x)
SPARKS = [
    (15.5, 43.0, 0.0, 7.0,  1.2),
    (48.5, 44.0, 2.0, 6.5, -1.2),
    (13.0, 14.0, 4.0, 5.0,  0.8),
    (50.5, 15.5, 1.0, 5.0, -0.8),
    (22.5, 56.5, 3.0, 4.0,  0.6),
    (41.5, 57.0, 5.0, 4.0, -0.6),
]


def put(grid, x, y, color_key):
    ix = int(round(x))
    iy = int(round(y))
    if 1 <= ix < NATIVE - 1 and 1 <= iy < NATIVE - 1:
        grid[iy, ix] = RGB[color_key]


def draw_flame_lobe(grid, bx, by, w, h, phase, is_side_lick=False):
    """Draw one plump pixel-art flame lobe with white-hot core -> yellow -> orange -> red rim."""
    sway = math.sin(phase) * (1.25 if not is_side_lick else 0.9)
    h_mod = h * (0.88 + 0.16 * math.sin(phase + 0.8))
    w_mod = w * (0.94 + 0.08 * math.cos(phase))

    y_top = max(2, int(math.floor(by - h_mod)))
    y_bot = min(NATIVE - 2, int(math.ceil(by)))
    for iy in range(y_top, y_bot + 1):
        u = (by - iy) / max(1.0, h_mod)
        if u < 0.0 or u > 1.0:
            continue
        # Fuller campfire teardrop: broad rounded belly around u=0.2..0.4, crisp taper at tip
        belly = math.sin(min(1.0, (u + 0.12) / 1.12) * math.pi)
        taper = (1.0 - u) ** 0.55
        half_w = max(0.45, w_mod * 0.54 * (0.55 * belly + 0.45 * taper))
        cx = bx + sway * (u ** 1.3) + math.sin(phase * 2.0 - u * 3.5) * 0.45 * u

        x_min = max(1, int(math.floor(cx - half_w)))
        x_max = min(NATIVE - 2, int(math.ceil(cx + half_w)))
        for ix in range(x_min, x_max + 1):
            dx = abs(ix - cx) / max(0.5, half_w)
            if dx > 1.0:
                continue
            heat = (1.0 - u * 0.78) * (1.0 - dx * 0.62)
            if is_side_lick:
                heat *= 0.82
            if heat > 0.68 and u < 0.38:
                c = 'W'
            elif heat > 0.52 and u < 0.58:
                c = 'Y1'
            elif heat > 0.37:
                c = 'Y2'
            elif heat > 0.23:
                c = 'O1'
            elif heat > 0.12:
                c = 'O2'
            else:
                c = 'R1'
            put(grid, ix, iy, c)


def draw_small_flame(grid, bx, by, w, h, phase, smoke_strength):
    """Draw a chunky pixel-art white-phosphorus flame cluster + subtle rising white smoke."""
    sway = math.sin(phase) * 1.25
    h_mod = h * (0.88 + 0.16 * math.sin(phase + 0.8))

    # 1. Subtle white-phosphorus smoke wisp rising above the flame tip
    if smoke_strength > 0.0:
        smoke_steps = 4 if smoke_strength >= 0.8 else 3
        for s in range(smoke_steps):
            t = (s + 0.4) / smoke_steps
            sx = bx + sway * (0.9 + 0.7 * t) + math.sin(phase + t * 2.8) * 1.0
            sy = by - h_mod - 1.0 - t * (4.4 * smoke_strength)
            if sy < 2.0:
                continue
            c_key = 'W' if s == 0 else ('IV' if s == 1 else 'S1')
            put(grid, sx, sy, c_key)
            if s == 1 and smoke_strength >= 0.8:
                put(grid, sx + (1 if math.sin(phase) >= 0 else -1), sy, 'S1')

    # 2. Secondary smaller side flame licks (left & right shoulders) for lively silhouette
    side_sign = 1.0 if math.sin(phase) >= 0 else -1.0
    draw_flame_lobe(grid, bx - side_sign * (w * 0.24), by, w * 0.52, h * 0.62, phase + 1.6, is_side_lick=True)
    draw_flame_lobe(grid, bx + side_sign * (w * 0.22), by, w * 0.46, h * 0.52, phase + 3.4, is_side_lick=True)

    # 3. Main central flame lobe
    draw_flame_lobe(grid, bx, by, w, h, phase, is_side_lick=False)

    # 4. Warm burning ember base
    base_half = int(w * 0.46)
    for ox in range(-base_half, base_half + 1):
        ax = abs(ox)
        if ax <= 1:
            c = 'W'
        elif ax == 2:
            c = 'Y1'
        elif ax == 3:
            c = 'O1'
        else:
            c = 'R1'
        put(grid, bx + ox, by, c)


def render_frame(frame_idx):
    grid = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)
    rgb_buf = np.full((NATIVE, NATIVE, 3), -1, dtype=np.int16)

    def put_rgb(x, y, color_key):
        ix = int(round(x))
        iy = int(round(y))
        if 1 <= ix < NATIVE - 1 and 1 <= iy < NATIVE - 1:
            rgb_buf[iy, ix] = RGB[color_key]

    # Helper wrapper matching put(grid, ...)
    class GridProxy:
        def __setitem__(self, key, val):
            iy, ix = key
            rgb_buf[iy, ix] = val

    proxy = GridProxy()
    base_phase = (2.0 * math.pi * frame_idx) / FRAMES

    for bx, by, w, h, ph_off, smoke in FLAMES:
        draw_small_flame(proxy, bx, by, w, h, base_phase + ph_off, smoke)

    # Rising sparks / burning white-phosphorus flecks (seamless periodic wrap)
    for sx, sy, ph_off, rise_px, drift_x in SPARKS:
        frac = ((frame_idx + ph_off) % FRAMES) / FRAMES
        px = sx + drift_x * frac + math.sin((base_phase + ph_off) * 2.0) * 0.6
        py = sy - rise_px * frac
        if frac < 0.35:
            c = 'W'
        elif frac < 0.65:
            c = 'Y1'
        elif frac < 0.85:
            c = 'O1'
        else:
            c = 'R1'
        put_rgb(px, py, c)

    mask = rgb_buf[:, :, 0] >= 0
    grid[mask, :3] = rgb_buf[mask].astype(np.uint8)
    grid[mask, 3] = 255
    return Image.fromarray(grid, mode='RGBA')


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    os.makedirs(out_dir, exist_ok=True)

    native_sheet = Image.new('RGBA', (NATIVE * FRAMES, NATIVE), (0, 0, 0, 0))
    scaled_sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))

    for idx in range(FRAMES):
        frame_64 = render_frame(idx)
        native_sheet.paste(frame_64, (idx * NATIVE, 0))
        frame_512 = frame_64.resize((CELL, CELL), Image.NEAREST)
        scaled_sheet.paste(frame_512, (idx * CELL, 0))

    sheet_path = os.path.join(out_dir, 'WhitePhosphorusTileFlameSheet.png')
    native_path = os.path.join(out_dir, 'WhitePhosphorusTileFlameSheet_64.png')
    scaled_sheet.save(sheet_path)
    native_sheet.save(native_path)

    # Preview on dark battle-tile backdrop (6 frames in 3x2 grid)
    tile_sz = 256
    pad = 16
    prev = Image.new('RGBA', (3 * tile_sz + 4 * pad, 2 * tile_sz + 3 * pad), (18, 22, 28, 255))
    draw = ImageDraw.Draw(prev)
    for idx in range(FRAMES):
        col = idx % 3
        row = idx // 3
        ox = pad + col * (tile_sz + pad)
        oy = pad + row * (tile_sz + pad)
        draw.rectangle([ox, oy, ox + tile_sz - 1, oy + tile_sz - 1], fill=(32, 42, 54, 255), outline=(72, 86, 102, 255))
        cell = scaled_sheet.crop((idx * CELL, 0, (idx + 1) * CELL, CELL)).resize((tile_sz, tile_sz), Image.NEAREST)
        prev.alpha_composite(cell, (ox, oy))
    preview_path = os.path.join(out_dir, 'preview.png')
    prev.save(preview_path)
    print(f'Wrote {sheet_path} ({scaled_sheet.size}) and {preview_path}')


if __name__ == '__main__':
    main()
