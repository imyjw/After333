#!/usr/bin/env python3
"""수비 특화 소환물 공통 피격 수비 VFX (반투명 하늘색 방패 / DefenseGuardSheet) 생성기.

규격:
- 64x64 네이티브 픽셀 격자 -> x8 Nearest-Neighbor 업스케일 -> 512x512 셀
- 6프레임 가로 시트 (3072x512), ENDESGA 64 하늘색-화이트 팔레트
- 노란색 원·스파크 없이 순수 반투명 하늘색 방패(출현 -> 유리 광택 훑고 지나감 -> 부드러운 소멸)만 깔끔하게 구성

사용:
  py Tools/Art/PixelStyle/Vfx/DefenseGuard/defense_guard_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/DefenseGuardVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'DefenseGuardVfx')

NATIVE = 64
SCALE = 8
CELL = 512
FRAMES = 6
CX, CY = 32, 33

# Pure crystal sky-blue / silver-white ENDESGA 64 palette (no yellow circle or sparks)
RGB = {
    'W':  (0xff, 0xff, 0xff),  # crisp specular white rim & glass sheen
    'C1': (0x94, 0xfd, 0xff),  # bright crystal sky-blue rim glow
    'C2': (0x0c, 0xf1, 0xff),  # vivid sky-cyan outer halo
    'C3': (0x00, 0xcd, 0xf9),  # translucent sky-blue shield tint
    'C4': (0x00, 0x98, 0xdc),  # deeper translucent sky-blue lower shade
    'S1': (0xc7, 0xcf, 0xdd),  # subtle silver-white upper glass highlight
}


def shield_sdf(dx, dy, scale=1.0):
    """Clean normalized distance for a heroic kite-heater shield centered at (0, 0).

    Returns <= 1.0 inside the shield, ~1.0 on the exact rim, > 1.0 outside (zero stray whiskers).
    """
    x = abs(dx) / (19.0 * scale)
    y = dy / (22.5 * scale)
    xc = min(1.2, x)
    top_arch = -0.94 + 0.14 * (xc * xc)

    if y <= 0.0:
        half_w = 1.0 - 0.05 * max(0.0, (-0.70 - y) * 1.5)
    elif y < 1.0:
        t = y
        half_w = math.sqrt(max(0.0, 1.0 - (t ** 1.85)))
    else:
        half_w = 0.0

    d_top = 1.0 + (top_arch - y) * 5.2
    d_bot = 1.0 + (y - 1.0) * 5.2
    if half_w > 0.001:
        d_side = x / half_w
    else:
        d_side = 1.0 + math.hypot(x, max(0.0, y - 1.0)) * 5.2

    if d_top > 1.0 and d_side > 1.0:
        return 1.0 + math.hypot(d_top - 1.0, d_side - 1.0)
    if d_bot > 1.0 and d_side > 1.0:
        return 1.0 + math.hypot(d_bot - 1.0, d_side - 1.0)
    return max(d_side, d_top, d_bot)


def blend_pixel(arr, x, y, rgb, alpha):
    """Alpha-over blend onto 64x64 RGBA array with safe 2px border margin."""
    ix, iy = int(round(x)), int(round(y))
    if not (2 <= ix < NATIVE - 2 and 2 <= iy < NATIVE - 2):
        return
    a = max(0, min(255, int(round(alpha))))
    if a == 0:
        return
    dst_r, dst_g, dst_b, dst_a = [int(v) for v in arr[iy, ix]]
    src_a = a / 255.0
    inv_a = 1.0 - src_a
    out_a = src_a + (dst_a / 255.0) * inv_a
    if out_a <= 1e-6:
        return
    out_r = (rgb[0] * src_a + dst_r * (dst_a / 255.0) * inv_a) / out_a
    out_g = (rgb[1] * src_a + dst_g * (dst_a / 255.0) * inv_a) / out_a
    out_b = (rgb[2] * src_a + dst_b * (dst_a / 255.0) * inv_a) / out_a
    arr[iy, ix] = (int(round(out_r)), int(round(out_g)), int(round(out_b)), int(round(out_a * 255.0)))


def build_frame(idx):
    arr = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)

    # Pure translucent sky-blue shield lifecycle: materialize -> full glass gleam sweep -> dissolve
    specs = [
        # f0: Crisp pop-in materialize (bright crystal rim)
        dict(scale=0.84, fill_a=84,  rim_a=240, crest_a=155, sheen=-16.0, dissolve=0.0),
        # f1: Full translucent sky-blue shield + sheen enters upper-left
        dict(scale=1.00, fill_a=98,  rim_a=250, crest_a=175, sheen=-6.0,  dissolve=0.0),
        # f2: Bright glass sheen sweeps across center of shield
        dict(scale=1.02, fill_a=92,  rim_a=235, crest_a=160, sheen=4.0,   dissolve=0.0),
        # f3: Sheen exits lower-right, steady translucent hold
        dict(scale=1.01, fill_a=78,  rim_a=210, crest_a=135, sheen=14.0,  dissolve=0.0),
        # f4: Smooth translucent dissolve & rim arc break
        dict(scale=1.05, fill_a=42,  rim_a=145, crest_a=72,  sheen=24.0,  dissolve=0.45),
        # f5: Delicate fading sky-blue rim wisps
        dict(scale=1.09, fill_a=0,   rim_a=85,  crest_a=0,   sheen=34.0,  dissolve=0.78),
    ]
    sp = specs[idx]
    sc = sp['scale']

    for y in range(2, NATIVE - 2):
        for x in range(2, NATIVE - 2):
            dx = x - CX
            dy = y - CY
            d = shield_sdf(dx, dy, scale=sc)
            if d > 1.07:
                continue

            if sp['dissolve'] > 0.0:
                ang = math.atan2(dy, dx)
                wave = 0.5 + 0.5 * math.sin(ang * 6.0 + idx * 0.9)
                if d > 0.88 and wave < sp['dissolve']:
                    continue
                if d <= 0.88 and sp['fill_a'] <= 0:
                    continue

            # Crisp crystal sky-blue / white outer rim
            if d >= 0.98:
                blend_pixel(arr, x, y, RGB['C2'], sp['rim_a'] * 0.65)
            elif d >= 0.88:
                is_lit = (dx - dy * 0.6) < 4
                col = RGB['W'] if is_lit else RGB['C1']
                blend_pixel(arr, x, y, col, sp['rim_a'])
            elif d >= 0.80:
                blend_pixel(arr, x, y, RGB['C3'], sp['rim_a'] * 0.50)
            else:
                if sp['fill_a'] > 0:
                    grad = max(0.0, min(1.0, 0.55 - (dx * 0.015 + dy * 0.018)))
                    base_col = RGB['S1'] if grad > 0.60 else (RGB['C3'] if grad > 0.34 else RGB['C4'])
                    # Slight Fresnel boost near rim so center stays extra transparent over the unit
                    fresnel = 0.72 + 0.45 * (d * d)
                    blend_pixel(arr, x, y, base_col, sp['fill_a'] * fresnel)

                    # Subtle translucent heraldic cross rib inside the shield
                    if sp['crest_a'] > 0:
                        on_v = abs(dx) <= 1 and -15 * sc <= dy <= 16 * sc
                        on_h = abs(dy + 3 * sc) <= 1 and abs(dx) <= 13 * sc
                        if on_v or on_h:
                            crest_col = RGB['W'] if (abs(dx) == 0 or abs(dy + 3 * sc) == 0) else RGB['C1']
                            blend_pixel(arr, x, y, crest_col, sp['crest_a'] * 0.58)

                    # Clean diagonal white glass sheen gliding across the translucent shield
                    diag = (dx + dy * 0.85) - sp['sheen']
                    if abs(diag) <= 2.4:
                        sheen_a = 128 if abs(diag) <= 1.1 else 60
                        blend_pixel(arr, x, y, RGB['W'], sheen_a * (sp['fill_a'] / 98.0))

    # Subtle sky-blue light motes on dissolve frames only (no yellow)
    if idx == 4:
        for mx, my, col in [
            (CX - 17, CY - 16, 'W'), (CX + 18, CY - 14, 'C1'),
            (CX - 19, CY + 4, 'C1'), (CX + 19, CY + 6, 'C1'),
            (CX - 9, CY + 19, 'C2'), (CX + 10, CY + 18, 'W'),
        ]:
            blend_pixel(arr, mx, my, RGB[col], 150)
    elif idx == 5:
        for mx, my, col in [
            (CX - 19, CY - 19, 'C1'), (CX + 20, CY - 17, 'W'),
            (CX - 21, CY + 7, 'C2'), (CX + 20, CY + 9, 'C1'),
            (CX, CY + 23, 'C1'),
        ]:
            blend_pixel(arr, mx, my, RGB[col], 95)

    return Image.fromarray(arr, mode='RGBA').resize((CELL, CELL), Image.Resampling.NEAREST)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_frame(i) for i in range(FRAMES)]

    # 1) Save 6-frame horizontal sprite sheet (3072x512)
    sheet = Image.new('RGBA', (CELL * FRAMES, CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet_path = os.path.join(dst_dir, 'DefenseGuardSheet.png')
    sheet.save(sheet_path)
    print('wrote', sheet_path, sheet.size)

    # 2) Save 2-row preview: Row 1 on dark bg, Row 2 overlaid on Shieldbearer
    sb_path = os.path.join(ROOT, 'Assets', 'Unit', 'Shieldbearer', 'Idle.png')
    sb_im = Image.open(sb_path).convert('RGBA').crop((0, 0, CELL, CELL)) if os.path.exists(sb_path) else None

    tile = 172
    pad = 8
    header = 28
    label_w = 136
    pw = label_w + FRAMES * (tile + pad) + pad
    ph = header + 2 * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (26, 30, 40, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 6), 'Defense Guard VFX (Translucent Sky-Blue Shield Only) - 6 Frames (512x512 cells, 64x64 native x8)', fill=(210, 245, 255, 255))

    draw.text((10, header + tile // 2 - 6), 'VFX Only (6f)', fill=(180, 235, 255, 255))
    for i, fr in enumerate(frames):
        cx = label_w + i * (tile + pad) + pad
        bg = Image.new('RGBA', (tile, tile), (36, 42, 56, 255))
        bg.alpha_composite(fr.resize((tile, tile), Image.Resampling.NEAREST))
        prev.paste(bg, (cx, header + pad))

    cy2 = header + tile + 2 * pad
    draw.text((10, cy2 + tile // 2 - 6), 'On Shieldbearer', fill=(210, 240, 255, 255))
    for i, fr in enumerate(frames):
        cx = label_w + i * (tile + pad) + pad
        bg = Image.new('RGBA', (tile, tile), (44, 50, 66, 255))
        if sb_im is not None:
            bg.alpha_composite(sb_im.resize((tile, tile), Image.Resampling.NEAREST))
        vfx_sz = int(tile * 0.72)
        vfx_r = fr.resize((vfx_sz, vfx_sz), Image.Resampling.NEAREST)
        bg.alpha_composite(vfx_r, ((tile - vfx_sz) // 2 + 8, tile - vfx_sz - 6))
        prev.paste(bg, (cx, cy2))

    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 3) Save dark-bg standalone GIF
    dark_gif = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (30, 36, 48, 255))
        bg.alpha_composite(fr.resize((256, 256), Image.Resampling.NEAREST))
        dark_gif.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=96))
    blank = Image.new('RGBA', (256, 256), (30, 36, 48, 255)).convert('P', palette=Image.Palette.ADAPTIVE, colors=96)
    dark_gif.extend([blank, blank])
    dark_path = os.path.join(dst_dir, 'defense_guard_dark.gif')
    dark_gif[0].save(dark_path, save_all=True, append_images=dark_gif[1:],
                     duration=[75, 85, 85, 90, 85, 85, 160, 160], loop=0, disposal=2)
    print('wrote', dark_path)

    # 4) Save 3-unit showcase GIF (Shieldbearer, Golem, ShaolinElder)
    unit_names = ['Shieldbearer', 'Golem', 'ShaolinElder']
    unit_imgs = []
    for u in unit_names:
        p = os.path.join(ROOT, 'Assets', 'Unit', u, 'Idle.png')
        im = Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL)) if os.path.exists(p) else None
        unit_imgs.append((u, im))

    uw = 180
    uh = 204
    gw = pad + len(unit_imgs) * (uw + pad)
    gh = 24 + uh + pad
    unit_gif = []
    for t in range(8):
        canvas = Image.new('RGBA', (gw, gh), (26, 30, 42, 255))
        cd = ImageDraw.Draw(canvas)
        for idx_u, (uname, uim) in enumerate(unit_imgs):
            x0 = pad + idx_u * (uw + pad)
            cd.text((x0 + 6, 6), uname, fill=(220, 235, 250, 255))
            box = Image.new('RGBA', (uw, uh), (46, 54, 70, 255))
            if uim is not None:
                box.alpha_composite(uim.resize((uw, uw), Image.Resampling.NEAREST), (0, uh - uw))
            if t < FRAMES:
                vsz = int(uw * 0.72)
                vr = frames[t].resize((vsz, vsz), Image.Resampling.NEAREST)
                box.alpha_composite(vr, ((uw - vsz) // 2 + 8, uh - vsz - 6))
            canvas.paste(box, (x0, 24))
        unit_gif.append(canvas.convert('P', palette=Image.Palette.ADAPTIVE, colors=128))
    units_gif_path = os.path.join(dst_dir, 'defense_guard_units.gif')
    unit_gif[0].save(units_gif_path, save_all=True, append_images=unit_gif[1:],
                     duration=[75, 85, 85, 90, 85, 85, 180, 180], loop=0, disposal=2)
    print('wrote', units_gif_path)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
