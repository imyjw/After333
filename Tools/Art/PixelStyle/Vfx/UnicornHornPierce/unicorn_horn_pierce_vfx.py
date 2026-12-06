#!/usr/bin/env python3
"""유니콘(Unicorn) 뿔 형상 파란 에너지 일직선 관통 VFX 생성기.

규격 (BlueDragonIceBreathVfx / FlameOptimusPierceVfx 동일 직선 관통 규격):
- 6컷 가로 시트: 5376 x 224 (셀 896 x 224 = 네이티브 112 x 28 아트 픽셀 x 8배 최근접 확대)
- 팔레트: ENDESGA 64 (6색 순백·빙하 시안·하늘·파랑, 알파 0/255, 외곽선 없는 순수 에너지 VFX)
- 연출 구성 (왼쪽 뿔 발사 지점 -> 오른쪽 일직선 관통):
  - 컷 0: 뿔 끝에서 푸른 나선형 뿔 에너지 창끝이 압축·폭발하며 발사 (기점 충격파 링)
  - 컷 1: 나선형 유니콘 뿔 형상의 파란 에너지가 고속으로 전방 절반까지 돌진
  - 컷 2: 거대한 뿔 형상 파란 에너지가 일직선 전체를 가로지르며 상대를 관통 (관통 충격파 링)
  - 컷 3: 관통 절정 — 뿔 형상 선두가 끝까지 뚫고 지나가며 강렬한 백청 직선 코어와 나선 리본 잔광
  - 컷 4: 에너지가 직선 광선과 파편으로 갈라지며 소멸 시작
  - 컷 5: 푸른 에너지 잔사와 섬광 입자가 깔끔하게 사라짐

사용:
  py Tools/Art/PixelStyle/Vfx/UnicornHornPierce/unicorn_horn_pierce_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/UnicornHornPierceVfx (Assets/는 수정하지 않음)
"""
import os
import sys
import math
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'UnicornHornPierceVfx')

SCALE = 8
NW, NH = 112, 28
CELL_W, CELL_H = NW * SCALE, NH * SCALE  # 896 x 224 -> 6f = 5376 x 224
CY = NH // 2  # 14

# Strictly ENDESGA 64 luminous white -> ice-cyan -> electric-cyan -> azure -> royal-blue -> deep-navy (6 colors)
PAL = {
    'W': '#ffffff',  # blazing white piercing core
    'I': '#94fdff',  # ice-cyan spiral ridge & ring flash
    'C': '#0cf1ff',  # vivid electric sky-blue horn energy
    'c': '#0098dc',  # clear azure blue energy body
    'B': '#0069aa',  # royal blue outer aura & trail
    'D': '#00396d',  # deep blue trailing shadow edge
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def build_frame(phase):
    """Build one 112x28 native art-pixel frame -> 896x224 nearest x8."""
    g = [[None for _ in range(NW)] for _ in range(NH)]

    def put(x, y, ch):
        ix, iy = int(round(x)), int(round(y))
        if 1 <= ix < NW - 1 and 1 <= iy < NH - 1:
            g[iy][ix] = ch

    def draw_horn_lance(x_base, x_tip, half_h, spiral_shift=0, core_bright=True):
        """Draw a sculpted conical UNICORN-HORN shaped blue energy lance pointing right!"""
        length = max(1, x_tip - x_base)
        for x in range(int(x_base), int(x_tip) + 1):
            t = (x - x_base) / float(length)  # 0 at wide base, 1 at razor-sharp horn tip
            # Conical unicorn-horn profile: wide rounded base tapering sharply to a piercing point
            r = half_h * ((1.0 - t) ** 0.82)
            r_int = int(round(r))
            for dy in range(-r_int, r_int + 1):
                y = CY + dy
                dist = abs(dy) / max(0.5, r) if r > 0.4 else 0.0
                # Diagonal spiral unicorn-horn ridges wrapping around the cone!
                spiral = ((x + dy * 2 + spiral_shift) % 6)
                if core_bright and (dist <= 0.28 or t >= 0.88):
                    col = 'W'
                elif spiral in (0, 1) and dist <= 0.82:
                    col = 'W' if dist <= 0.48 else 'I'
                elif dist <= 0.58:
                    col = 'I' if core_bright else 'C'
                elif dist <= 0.80:
                    col = 'C'
                elif dist <= 0.94:
                    col = 'c'
                else:
                    col = 'B'
                put(x, y, col)

    def draw_ring(cx, rx, ry, col_in, col_out):
        """Draw a vertical piercing shockwave ring."""
        for deg in range(0, 360, 6):
            rad = math.radians(deg)
            x = cx + rx * math.cos(rad)
            y = CY + ry * math.sin(rad)
            put(x, y, col_in if abs(math.cos(rad)) < 0.55 else col_out)

    def draw_beam_trail(x0, x1, half_h, phase_s):
        """Draw straight-line piercing energy core + speed streaks behind the horn head."""
        for x in range(int(x0), int(x1) + 1):
            for dy in range(-half_h, half_h + 1):
                ad = abs(dy)
                if ad == 0:
                    put(x, CY, 'W')
                elif ad <= max(1, half_h // 3):
                    put(x, CY + dy, 'I' if (x + phase_s) % 3 != 0 else 'W')
                elif ad <= (half_h * 2) // 3:
                    put(x, CY + dy, 'C' if (x + dy + phase_s) % 2 == 0 else 'c')
                else:
                    if (x + dy * 2 + phase_s) % 3 != 0:
                        put(x, CY + dy, 'B' if ad < half_h else 'D')

    if phase == 0:
        # Frame 0: Launch eruption from unicorn horn tip on left (x=6..46)
        draw_ring(10, 3, 9, 'I', 'C')
        draw_horn_lance(8, 46, half_h=7.5, spiral_shift=0, core_bright=True)
        # Launch flash spikes
        for dx, dy, ch in [(4, 0, 'W'), (5, 0, 'W'), (6, -3, 'I'), (6, 3, 'I'), (12, -9, 'C'), (12, 9, 'C'), (48, 0, 'I')]:
            put(dx, CY + dy, ch)

    elif phase == 1:
        # Frame 1: High-speed surge halfway across (beam 6..42, giant spiraled horn head 34..78)
        draw_beam_trail(6, 44, half_h=3, phase_s=1)
        draw_ring(14, 3, 10, 'C', 'B')
        draw_horn_lance(32, 78, half_h=8.5, spiral_shift=2, core_bright=True)
        # Speed streaks flanking the surging horn
        for sx in range(18, 62, 6):
            put(sx, CY - 8, 'I' if sx % 12 == 0 else 'C')
            put(sx + 1, CY - 8, 'c')
            put(sx + 2, CY + 8, 'I' if sx % 12 == 0 else 'C')
            put(sx + 3, CY + 8, 'c')

    elif phase == 2:
        # Frame 2: FULL-LINE PIERCING IMPACT! Massive horn-shaped lance piercing straight across (x=6..106)
        draw_beam_trail(6, 62, half_h=4, phase_s=2)
        draw_ring(54, 4, 12, 'W', 'I')
        draw_ring(26, 3, 9, 'I', 'C')
        draw_horn_lance(48, 106, half_h=10.0, spiral_shift=4, core_bright=True)
        # Dramatic piercing speed lines & burst shards
        for sx in range(12, 94, 7):
            put(sx, CY - 10, 'C'); put(sx + 1, CY - 10, 'I'); put(sx + 2, CY - 10, 'c')
            put(sx + 3, CY + 10, 'C'); put(sx + 4, CY + 10, 'I'); put(sx + 5, CY + 10, 'c')
        put(107, CY, 'W'); put(108, CY, 'I')

    elif phase == 3:
        # Frame 3: Pierce-through peak! Horn tip punches to far right (x=62..109) with blazing full-length core
        draw_beam_trail(10, 72, half_h=4, phase_s=3)
        draw_ring(76, 4, 12, 'W', 'C')
        draw_ring(46, 3, 10, 'C', 'B')
        draw_horn_lance(62, 109, half_h=9.0, spiral_shift=1, core_bright=True)
        # Spiraling outer energy ribbons wrapping the beam
        for x in range(14, 96):
            ry = int(round(math.sin((x + 6) * 0.25) * 7.5))
            put(x, CY + ry, 'I' if x % 3 == 0 else 'C')
            put(x, CY - ry, 'c' if x % 2 == 0 else 'B')

    elif phase == 4:
        # Frame 4: Shearing afterglow — beam narrows into sharp streaks & horn silhouette dissipates at right
        draw_beam_trail(22, 86, half_h=2, phase_s=4)
        draw_horn_lance(74, 108, half_h=5.5, spiral_shift=3, core_bright=False)
        draw_ring(84, 3, 10, 'C', 'B')
        for sx in range(16, 102, 5):
            dy = -6 if (sx % 10 == 0) else 6
            put(sx, CY + dy, 'I' if sx % 15 == 0 else 'c')
            put(sx + 1, CY + dy, 'B')

    else:
        # Frame 5: Clean dissipation — fading cyan/azure energy wisps & sparks
        for sx in range(32, 106, 4):
            if sx % 8 == 0:
                put(sx, CY, 'I'); put(sx + 1, CY, 'C'); put(sx + 2, CY, 'c')
            else:
                put(sx, CY - 2, 'c'); put(sx + 1, CY + 2, 'B')
        for sx, sy, ch in [(68, -7, 'C'), (78, 7, 'c'), (88, -5, 'I'), (96, 5, 'C'), (102, 0, 'I'), (105, -2, 'B')]:
            put(sx, CY + sy, ch)

    native = Image.new('RGBA', (NW, NH), (0, 0, 0, 0))
    px = native.load()
    rgba = {k: hex_rgba(v) for k, v in PAL.items()}
    for y in range(NH):
        for x in range(NW):
            ch = g[y][x]
            if ch is not None:
                px[x, y] = rgba[ch]
    return native.resize((CELL_W, CELL_H), Image.Resampling.NEAREST)


def verify_vfx(path):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    nf = w // CELL_W
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad8 = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL_W:(fi + 1) * CELL_W, :]
        ys, xs = np.where(cell[..., 3] > 0)
        if xs.min() == 0 or xs.max() == CELL_W - 1 or ys.min() == 0 or ys.max() == CELL_H - 1:
            border += 1
    status = 'PASS' if (partial == 0 and not off and bad8 == 0 and border == 0 and len(colors) <= 24) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad8x8={bad8} border={border}')
    return status == 'PASS'


def save_previews(dst_dir, frames):
    pad = 10
    tw, th = 448, 112
    header = 34
    cw = pad * 2 + tw + 74
    ch = header + len(frames) * (th + pad) + pad
    prev = Image.new('RGBA', (cw, ch), (18, 22, 34, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'UnicornHornPierceVfx (6f, 5376x224 = 6x 896x224, 8x pixel grid, ENDESGA 64)', fill=(155, 240, 255, 255))
    for i, fr in enumerate(frames):
        ry = header + i * (th + pad)
        draw.text((12, ry + th // 2 - 6), f'Frame {i}', fill=(165, 245, 255, 255))
        bg = Image.new('RGBA', (tw, th), (26, 32, 48, 255))
        # Center reference line
        ImageDraw.Draw(bg).line([(0, th // 2), (tw - 1, th // 2)], fill=(60, 75, 105, 110))
        cr = fr.resize((tw, th), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 0))
        prev.paste(bg, (74, ry))
    prev_path = os.path.join(dst_dir, 'unicorn_horn_pierce_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (448, 112), (22, 28, 42, 255))
        bg.alpha_composite(fr.resize((448, 112), Image.Resampling.NEAREST), (0, 0))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'unicorn_horn_pierce.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=95, loop=0, disposal=2)
    print('wrote', gif_path)


def build_single_frame(phase):
    """Build one 64x24 native art-pixel single-target horn energy frame -> 512x192 nearest x8 (6f = 3072x192)."""
    snw, snh = 64, 24
    scy = snh // 2  # 12
    g = [[None for _ in range(snw)] for _ in range(snh)]

    def put(x, y, ch):
        ix, iy = int(round(x)), int(round(y))
        if 1 <= ix < snw - 1 and 1 <= iy < snh - 1:
            g[iy][ix] = ch

    def draw_horn(x_base, x_tip, half_h, spiral_shift=0, core_bright=True):
        length = max(1, x_tip - x_base)
        for x in range(int(x_base), int(x_tip) + 1):
            t = (x - x_base) / float(length)
            r = half_h * ((1.0 - t) ** 0.80)
            r_int = int(round(r))
            for dy in range(-r_int, r_int + 1):
                y = scy + dy
                dist = abs(dy) / max(0.5, r) if r > 0.4 else 0.0
                spiral = (x + dy * 2 + spiral_shift) % 5
                if core_bright and (dist <= 0.30 or t >= 0.86):
                    col = 'W'
                elif spiral in (0, 1) and dist <= 0.82:
                    col = 'W' if dist <= 0.48 else 'I'
                elif dist <= 0.58:
                    col = 'I' if core_bright else 'C'
                elif dist <= 0.80:
                    col = 'C'
                elif dist <= 0.94:
                    col = 'c'
                else:
                    col = 'B'
                put(x, y, col)

    def draw_ring(cx, rx, ry, col_in, col_out):
        for deg in range(0, 360, 8):
            rad = math.radians(deg)
            put(cx + rx * math.cos(rad), scy + ry * math.sin(rad), col_in if abs(math.cos(rad)) < 0.55 else col_out)

    def draw_impact_burst(cx, rad_max):
        for deg in range(0, 360, 30):
            rad = math.radians(deg)
            for rr in range(2, rad_max + 1):
                col = 'W' if rr <= 3 else ('I' if rr <= rad_max - 2 else 'C')
                put(cx + rr * math.cos(rad), scy + rr * math.sin(rad), col)

    if phase == 0:
        draw_ring(6, 2, 7, 'I', 'C')
        draw_horn(4, 30, half_h=6.0, spiral_shift=0, core_bright=True)
    elif phase == 1:
        draw_ring(8, 2, 8, 'C', 'B')
        draw_horn(4, 48, half_h=7.0, spiral_shift=2, core_bright=True)
        for sx in range(10, 38, 6):
            put(sx, scy - 7, 'I'); put(sx + 1, scy + 7, 'C')
    elif phase == 2:
        draw_horn(4, 56, half_h=7.8, spiral_shift=4, core_bright=True)
        draw_ring(52, 3, 9, 'W', 'I')
        draw_impact_burst(55, 7)
    elif phase == 3:
        draw_horn(10, 56, half_h=6.8, spiral_shift=1, core_bright=True)
        draw_ring(54, 3, 10, 'I', 'C')
        draw_impact_burst(56, 8)
    elif phase == 4:
        draw_horn(18, 55, half_h=4.2, spiral_shift=3, core_bright=False)
        draw_ring(54, 2, 8, 'C', 'B')
        for sx in range(14, 52, 6):
            put(sx, scy - 5, 'c'); put(sx + 2, scy + 5, 'B')
    else:
        for sx, sy, ch in [(28, 0, 'I'), (36, -2, 'C'), (42, 2, 'c'), (48, -5, 'I'), (52, 5, 'C'), (56, 0, 'I'), (58, -3, 'B'), (58, 3, 'B')]:
            put(sx, scy + sy, ch)

    native = Image.new('RGBA', (snw, snh), (0, 0, 0, 0))
    px = native.load()
    rgba = {k: hex_rgba(v) for k, v in PAL.items()}
    for y in range(snh):
        for x in range(snw):
            ch = g[y][x]
            if ch is not None:
                px[x, y] = rgba[ch]
    return native.resize((snw * SCALE, snh * SCALE), Image.Resampling.NEAREST)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_frame(i) for i in range(6)]
    sheet = Image.new('RGBA', (CELL_W * len(frames), CELL_H), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL_W, 0))
    out_p = os.path.join(dst_dir, 'UnicornHornPierceVfx.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    s_frames = [build_single_frame(i) for i in range(6)]
    sw, sh = s_frames[0].size
    s_sheet = Image.new('RGBA', (sw * len(s_frames), sh), (0, 0, 0, 0))
    for i, fr in enumerate(s_frames):
        s_sheet.alpha_composite(fr, (i * sw, 0))
    out_s = os.path.join(dst_dir, 'UnicornHornSingleVfx.png')
    s_sheet.save(out_s)
    print('wrote', out_s, s_sheet.size)

    save_previews(dst_dir, frames)
    if not verify_vfx(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
