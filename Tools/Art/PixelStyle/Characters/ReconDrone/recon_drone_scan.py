#!/usr/bin/env python3
"""사용자 수정본 TempBuild/ReconDronePixel/Idle.png 기반 정찰 드론 지상 스캔(Scan) 6컷 애니메이션 생성기.

- 사용자의 Idle/Run/Attack/Death/BeAttacked 시트는 절대 덮어쓰지 않는다.
- 출력: TempBuild/ReconDronePixel/Scan.png (6f, 3072x512) + scan_preview.png + recon_drone_Scan.gif
- 연출 구성 (6컷):
  - 0컷: 하부 짐벌·광학 렌즈에서 지상으로 좁은 시안 스캔 광선 점등
  - 1컷: 스캔 부채꼴이 오른쪽 전방 지상으로 넓어지며 지상 스캔 라인 형성
  - 2컷: 전방 최대 각도 도달 + 지상 레이더 핑·그리드 점멸
  - 3컷: 중앙 지상으로 스캔 부채꼴이 되돌아오며 홀로그램 데이터 입자 상승
  - 4컷: 기체 하부/근거리 지상까지 훑으며 스캔 완료 직전
  - 5컷: 스캔 광선 수렴·종료 + 상단 안테나 완료 점멸 및 잔여 데이터 입자 소멸
- 규격: ENDESGA 64, 알파 0/255(반투명 없이 선명한 픽셀 스트라이프 광선), border=0, y_max<=496.
"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_DIR = os.path.join(ROOT, 'TempBuild', 'ReconDronePixel')

CELL = 512
GROUND_Y = 496
PX = 8  # crisp 8x8 pixel-art grain for scan beam & holographic ground effects

# Strictly ENDESGA 64 holographic scan palette
WHITE   = (0xff, 0xff, 0xff, 255)
ICE     = (0x94, 0xfd, 0xff, 255)
CYAN    = (0x0c, 0xf1, 0xff, 255)
BRIGHT  = (0x00, 0xcd, 0xf9, 255)
SKY     = (0x00, 0x98, 0xdc, 255)
BLUE    = (0x00, 0x69, 0xaa, 255)
EMERALD = (0x5a, 0xc5, 0x4f, 255)


def load_idle_frames(dst_dir):
    im = Image.open(os.path.join(dst_dir, 'Idle.png')).convert('RGBA')
    nf = im.width // CELL
    return [im.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(nf)]


def tilt_frame(frame, angle_deg, dx=0, dy=0):
    bb = frame.getbbox()
    crop = frame.crop(bb)
    cx = (bb[0] + bb[2]) * 0.5
    cy = (bb[1] + bb[3]) * 0.5
    rot = crop.rotate(angle_deg, resample=Image.Resampling.NEAREST, expand=True)
    nx = int(round(cx - rot.width * 0.5 + dx))
    ny = int(round(cy - rot.height * 0.5 + dy))
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    out.alpha_composite(rot, (nx, ny))
    return out


def put_px(img, gx, gy, col):
    x0, y0 = gx * PX, gy * PX
    if 8 <= x0 <= CELL - 16 and 8 <= y0 <= GROUND_Y - PX:
        img.paste(col, (x0, y0, x0 + PX, y0 + PX))


def draw_scan_cone(layer, ox, oy, x_left, x_right, ground_y, phase, active_ping=False):
    """Draw a crisp 8px-grid holographic ground-scan fan (binary alpha 0/255, stripe-textured)."""
    g_oy = oy // PX
    g_gy = ground_y // PX
    if g_gy <= g_oy:
        return

    # 1) Holographic triangular scan cone with crisp diagonal/horizontal pixel scan-lines (no semi-transparency!)
    for gy in range(g_oy, g_gy + 1):
        t = (gy - g_oy) / float(max(1, g_gy - g_oy))
        xl = int(round((ox + (x_left - ox) * t) / PX))
        xr = int(round((ox + (x_right - ox) * t) / PX))
        if xr < xl:
            xl, xr = xr, xl
        for gx in range(xl, xr + 1):
            is_edge = (gx == xl or gx == xr)
            is_ground = (gy == g_gy)
            is_scan_band = ((gy + phase) % 2 == 0)
            is_ray = ((gx - (ox // PX) + phase) % 3 == 0)

            if is_ground:
                # Crisp glowing laser contour right along the ground surface!
                if is_edge or abs(gx - (xl + xr) // 2) <= 1:
                    col = WHITE
                elif (gx + phase) % 2 == 0:
                    col = ICE
                else:
                    col = CYAN
                put_px(layer, gx, gy, col)
            elif is_edge:
                # Crisp bright outer boundary rays of the scan fan
                col = WHITE if t < 0.25 else (ICE if t < 0.60 else CYAN)
                put_px(layer, gx, gy, col)
            elif is_scan_band or is_ray:
                # Clean pixel-art holographic grid / beam interior (leaves transparent gaps so it looks translucent!)
                if t < 0.20:
                    col = ICE
                elif is_scan_band and is_ray:
                    col = CYAN
                elif is_scan_band:
                    col = BRIGHT
                else:
                    col = SKY if t < 0.75 else BLUE
                put_px(layer, gx, gy, col)

    # 2) Bright ground highlight & holographic upward scan-ticks along the scanned ground strip
    g_xl = int(round(x_left / PX))
    g_xr = int(round(x_right / PX))
    g_mid = (g_xl + g_xr) // 2
    if active_ping:
        # Radar lock reticle ticks & emerald/white ping right on the ground!
        for dx in (-2, -1, 0, 1, 2):
            put_px(layer, g_mid + dx, g_gy, WHITE if abs(dx) <= 1 else ICE)
        put_px(layer, g_mid, g_gy - 1, WHITE)
        put_px(layer, g_mid - 2, g_gy - 1, EMERALD)
        put_px(layer, g_mid + 2, g_gy - 1, EMERALD)
        put_px(layer, g_mid - 1, g_gy - 2, ICE)
        put_px(layer, g_mid + 1, g_gy - 2, ICE)

    # Floating holographic data motes rising from the scanned ground
    for k in range(4):
        mx = g_xl + 1 + ((k * 3 + phase * 2) % max(1, (g_xr - g_xl - 1)))
        my = g_gy - 1 - ((k + phase) % 3)
        put_px(layer, mx, my, WHITE if k == 0 else (ICE if k % 2 == 1 else CYAN))


def build_scan_frames(idle_frames):
    """Build 6-frame ground-scanning animation anchored to the user's lowered ReconDrone Idle.png."""
    # User's Idle[0]: x=[126..384], y=[275..447] -> bottom optical gimbal sits around (280, 416)
    configs = [
        # (idle_idx, tilt_deg, dx, dy, ox, oy, x_left, x_right, ping, confirm_ant)
        (0, -4,  0, -4, 286, 404, 264, 344, False, False),  # 0: Narrow initial beam straight down-right
        (1, -8,  4, -6, 294, 400, 296, 432, False, False),  # 1: Wide fan sweeping forward-right
        (2, -10, 6, -8, 298, 408, 336, 480, True,  False),  # 2: Peak far-right ground radar lock ping!
        (3, -6,  2, -6, 290, 412, 240, 396, True,  False),  # 3: Sweeping back across center ground
        (0, -2, -2, -4, 280, 404, 172, 320, False, False),  # 4: Sweeping close ground beneath drone
        (1,  0,  0, -2, 282, 404, 260, 312, False, True),   # 5: Beam retracting + telemetry confirmation blink
    ]

    frames = []
    for phase, (idx, ang, dx, dy, ox, oy, xl, xr, ping, confirm) in enumerate(configs):
        drone = tilt_frame(idle_frames[idx % len(idle_frames)], ang, dx=dx, dy=dy)

        # Draw scan cone BEHIND drone body so it emerges cleanly from the under-slung optical gimbal!
        cone_layer = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
        if phase < 5:
            draw_scan_cone(cone_layer, ox, oy, xl, xr, GROUND_Y - PX, phase, active_ping=ping)
        else:
            # Frame 5: retracting short pulse + rising data motes
            draw_scan_cone(cone_layer, ox, oy, xl, xr, GROUND_Y - PX * 2, phase, active_ping=False)
            for mx, my, col in ((34, 57, ICE), (38, 55, WHITE), (32, 54, EMERALD)):
                put_px(cone_layer, mx, my, col)

        out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
        out.alpha_composite(cone_layer, (0, 0))
        out.alpha_composite(drone, (0, 0))

        # Bright emitter flare right on the front/lower lens so the beam clearly originates from the drone!
        put_px(out, ox // PX, (oy // PX) - 1, WHITE if phase in (1, 2, 3) else ICE)
        if confirm:
            # Top antenna emerald/white confirmation blink on scan completion
            put_px(out, 250 // PX, 268 // PX, WHITE)
            put_px(out, 250 // PX, 260 // PX, EMERALD)

        frames.append(out)
    return frames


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
    status = 'PASS' if (partial == 0 and not off and border == 0 and all(y <= GROUND_Y + 1 for y in ymaxs)) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    tile = 210
    pad = 10
    header = 34
    pw = pad + len(frames) * (tile + pad)
    ph = header + tile + 22 + pad
    prev = Image.new('RGBA', (pw, ph), (22, 28, 40, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'Recon Drone Ground Scan Animation (6f, 512x512 -> 3072x512, Based on User-Adjusted Idle.png)', fill=(150, 245, 255, 255))
    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, header), f'Scan[{i}]', fill=(150, 245, 255, 255))
        bg = Image.new('RGBA', (tile, tile), (36, 46, 62, 255))
        crop = fr.crop((72, 192, 496, 512))  # 424x320
        cr = crop.resize((tile, int(tile * 320 / 424)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((GROUND_Y - 192) * cr.height / 320)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 170))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'scan_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (36, 46, 62, 255))
        crop = fr.crop((72, 192, 496, 512))
        cr = crop.resize((256, int(256 * 320 / 424)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - cr.height))
        by = 256 - cr.height + int((GROUND_Y - 192) * cr.height / 320)
        ImageDraw.Draw(bg).line([(0, by), (255, by)], fill=(120, 220, 120, 110))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'recon_drone_Scan.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=120, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    idle_frames = load_idle_frames(dst_dir)
    frames = build_scan_frames(idle_frames)
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Scan.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    save_previews(dst_dir, frames)
    if not verify_sheet(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_DIR
    main(dst)
