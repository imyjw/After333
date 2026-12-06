#!/usr/bin/env python3
"""사용자 수정본 TempBuild/ReconDronePixel/Idle.png 기반 정찰 드론 나머지 4종 모션 생성기.

- 사용자의 Idle.png는 절대 덮어쓰지 않고 원본 그대로 읽어서 참조한다.
- 생성 출력 (TempBuild/ReconDronePixel/):
  - Run.png (4f, 2048x512): 전방으로 살짝 기운 고속 정찰 비행 + 후방 바람/추진 잔상
  - Attack.png (4f, 2048x512): 대기 -> 전면 광학 렌즈 차징 섬광 -> 고에너지 시안 광학 펄스 발사 -> 반동 복귀
  - Death.png (5f, 2560x512): 기체 고장·스파크 -> 추락(전원 약화) -> 바닥(y=496) 추락 정지 -> 흰 실루엣 소멸 x2
  - BeAttacked.png (2f, 1024x512): 표준 피격 붉은 플래시 실루엣
- 팔레트: ENDESGA 64 + 순수 검정(#000000) + 피격 빨강(#ff0000) + 소멸 흰 실루엣(#ffffff), 알파 0/255 전용.
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_DIR = os.path.join(ROOT, 'TempBuild', 'ReconDronePixel')

CELL = 512
GROUND_Y = 496
ART_PX = 14  # approximate 12px * 1.20 art-pixel block size

# Strictly ENDESGA 64 colors for effects
WHITE  = (0xff, 0xff, 0xff, 255)
FROST  = (0xc7, 0xcf, 0xdd, 255)
ICE    = (0x94, 0xfd, 0xff, 255)
CYAN   = (0x0c, 0xf1, 0xff, 255)
SKY    = (0x00, 0x98, 0xdc, 255)
BLUE   = (0x00, 0x69, 0xaa, 255)
YELLOW = (0xff, 0xeb, 0x57, 255)
ORANGE = (0xff, 0xa2, 0x14, 255)
RED    = (0xea, 0x32, 0x3c, 255)
DARK   = (0x1b, 0x1b, 0x1b, 255)
CHAR   = (0x27, 0x27, 0x27, 255)


def load_idle_frames(dst_dir):
    idle_path = os.path.join(dst_dir, 'Idle.png')
    im = Image.open(idle_path).convert('RGBA')
    nf = im.width // CELL
    return [im.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(nf)]


def draw_block(img, x, y, col, w=ART_PX, h=ART_PX):
    """Draw a crisp pixel-art block cleanly inside the 512x512 cell (border-safe)."""
    x0 = max(2, int(round(x)))
    y0 = max(2, int(round(y)))
    x1 = min(CELL - 2, x0 + int(round(w)))
    y1 = min(CELL - 2, y0 + int(round(h)))
    if x1 > x0 and y1 > y0:
        img.paste(col, (x0, y0, x1, y1))


def shift_frame(frame, dx=0, dy=0):
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    out.alpha_composite(frame, (int(dx), int(dy)))
    return out


def tilt_frame(frame, angle_deg, dx=0, dy=0):
    """Nearest-neighbor pitch tilt around the sprite's bounding-box center."""
    bb = frame.getbbox()
    if bb is None:
        return frame.copy()
    crop = frame.crop(bb)
    cx = (bb[0] + bb[2]) * 0.5
    cy = (bb[1] + bb[3]) * 0.5
    rot = crop.rotate(angle_deg, resample=Image.Resampling.NEAREST, expand=True)
    nx = int(round(cx - rot.width * 0.5 + dx))
    ny = int(round(cy - rot.height * 0.5 + dy))
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    out.alpha_composite(rot, (nx, ny))
    return out


def power_down_colors(frame, dim_level=1):
    """Dim glowing cyan eye & antenna LED as drone loses power in Death."""
    arr = np.array(frame).copy()
    rgb = arr[..., :3]
    alpha = arr[..., 3] > 0
    cyan_targets = [
        (0x94, 0xfd, 0xff),
        (0x0c, 0xf1, 0xff),
        (0x00, 0x98, 0xdc),
    ]
    repl = (0x00, 0x69, 0xaa) if dim_level == 1 else (0x1b, 0x1b, 0x1b)
    for col in cyan_targets:
        mask = alpha & (rgb[..., 0] == col[0]) & (rgb[..., 1] == col[1]) & (rgb[..., 2] == col[2])
        arr[mask, 0] = repl[0]
        arr[mask, 1] = repl[1]
        arr[mask, 2] = repl[2]
    if dim_level >= 2:
        # Also dim pure white eye center dot (inside lower-right visor region x=260..320, y=300..360)
        h, w = arr.shape[:2]
        yy, xx = np.ogrid[:h, :w]
        eye_box = alpha & (xx >= 245) & (xx <= 330) & (yy >= 295) & (yy <= 375)
        white_eye = eye_box & (rgb[..., 0] == 255) & (rgb[..., 1] == 255) & (rgb[..., 2] == 255)
        arr[white_eye, 0] = 0x27
        arr[white_eye, 1] = 0x27
        arr[white_eye, 2] = 0x27
    return Image.fromarray(arr, 'RGBA')


def silhouette(frame, rgba, dx=0):
    arr = np.array(frame)
    out = np.zeros_like(arr)
    mask = arr[..., 3] > 0
    out[mask] = rgba
    im = Image.fromarray(out, 'RGBA')
    return shift_frame(im, dx=dx, dy=0) if dx else im


def find_eye_origin(idle0):
    """Locate the glowing cyan optical lens center on the user's Idle[0]."""
    arr = np.array(idle0)
    rgb = arr[..., :3]
    alpha = arr[..., 3] > 0
    # Cyan eye pixels (below antenna y > 260)
    mask = alpha & (np.arange(CELL)[:, None] > 260) & (rgb[..., 0] == 0x0c) & (rgb[..., 1] == 0xf1) & (rgb[..., 2] == 0xff)
    ys, xs = np.where(mask)
    if len(xs) == 0:
        return 300, 325
    return int(xs.max()) + 4, int(round(ys.mean()))


def build_run_frames(idle_frames):
    """4-frame forward-pitched quadcopter zip flight with trailing crisp speed streaks."""
    frames = []
    # Slight nose-down forward tilt (-8..-10 deg clockwise = negative in PIL rotate)
    configs = [
        (-8,  4, -2, [(74, 272, 34, ICE), (96, 320, 26, FROST)]),
        (-10, 8, -8, [(62, 260, 44, WHITE), (84, 304, 34, ICE), (74, 346, 22, FROST)]),
        (-9,  6,  2, [(70, 282, 38, ICE), (90, 330, 30, WHITE)]),
        (-7,  2,  6, [(80, 268, 30, FROST), (96, 316, 24, ICE)]),
    ]
    for i, (ang, dx, dy, streaks) in enumerate(configs):
        base = idle_frames[i % len(idle_frames)]
        fr = tilt_frame(base, ang, dx=dx, dy=dy)
        for sx, sy, sw, col in streaks:
            draw_block(fr, sx, sy, col, w=sw, h=ART_PX // 2)
        frames.append(fr)
    return frames


def build_attack_frames(idle_frames):
    """4-frame Recon Drone optical pulse shot:
    0: Ready hover
    1: Pull back slightly + bright cyan optical charge star at lens
    2: Forward snap + crisp high-energy cyan optical laser bolt from eye
    3: Recoil stabilization + dissipating cyan/white energy sparks
    """
    idle0 = idle_frames[0]
    idle1 = idle_frames[1 % len(idle_frames)]
    ex, ey = find_eye_origin(idle0)

    # Frame 0: Ready
    f0 = idle0.copy()

    # Frame 1: Charge-up pull-back + bright 4-point cyan/white glint at eye
    f1 = tilt_frame(idle1, 5, dx=-14, dy=-4)
    cx, cy = ex - 10, ey - 4
    draw_block(f1, cx - ART_PX, cy - ART_PX // 2, CYAN, ART_PX * 3, ART_PX)
    draw_block(f1, cx, cy - ART_PX * 1.5, CYAN, ART_PX, ART_PX * 3)
    draw_block(f1, cx, cy - ART_PX // 2, WHITE, ART_PX, ART_PX)
    draw_block(f1, cx + ART_PX * 2, cy - ART_PX // 2, ICE, ART_PX, ART_PX)

    # Frame 2: Optical Pulse Fire! Crisp horizontal cyan-white laser bolt shooting right (border-safe x <= 496)
    f2 = tilt_frame(idle0, -5, dx=8, dy=2)
    bx, by = ex + 6, ey + 2
    bolt_end = 492
    bolt_len = max(60, bolt_end - bx)
    # Outer cyan glow
    draw_block(f2, bx, by - ART_PX, SKY, bolt_len - ART_PX, ART_PX * 2)
    draw_block(f2, bx + ART_PX, by - int(ART_PX * 0.75), CYAN, bolt_len, int(ART_PX * 1.5))
    # Bright ice/white core
    draw_block(f2, bx, by - ART_PX // 2, ICE, bolt_len - ART_PX // 2, ART_PX)
    draw_block(f2, bx + ART_PX // 2, by - ART_PX // 3, WHITE, bolt_len - ART_PX * 2, int(ART_PX * 0.65))
    # Muzzle flash diamond at eye exit
    draw_block(f2, bx - ART_PX // 2, by - int(ART_PX * 1.5), CYAN, ART_PX * 2, ART_PX * 3)
    draw_block(f2, bx, by - ART_PX, WHITE, ART_PX, ART_PX * 2)
    # Leading spear tip & side sparks
    draw_block(f2, bolt_end - ART_PX, by - ART_PX // 2, WHITE, ART_PX, ART_PX)
    draw_block(f2, bx + bolt_len // 2, by - ART_PX * 2, ICE, ART_PX, ART_PX)
    draw_block(f2, bx + int(bolt_len * 0.72), by + ART_PX * 1.4, CYAN, ART_PX, ART_PX)

    # Frame 3: Recovery + dissipating cyan/white optical motes
    f3 = tilt_frame(idle1, 2, dx=-4, dy=4)
    for sx, sy, col in [
        (ex + 22, ey - 10, WHITE),
        (ex + 54, ey + 6, ICE),
        (ex + 86, ey - 14, CYAN),
        (ex + 114, ey + 10, SKY),
        (ex + 38, ey + 18, CYAN),
    ]:
        draw_block(f3, sx, sy, col, ART_PX, ART_PX)

    return [f0, f1, f2, f3]


def build_death_frames(idle_frames):
    """5-frame Drone Crash & Dissolve:
    0: Hit malfunction tilt + electric short-circuit sparks
    1: Power dimming & plummeting downward
    2: Crashed flat on ground (y_max=496), powered off
    3-4: Standard pure-white dissolve silhouette (y_max=496)
    """
    idle0 = idle_frames[0]

    # Frame 0: Malfunction tilt + crisp orange/yellow/red electrical sparks
    f0 = tilt_frame(idle0, 14, dx=-8, dy=12)
    for sx, sy, col in [
        (165, 224, YELLOW), (146, 240, ORANGE), (182, 210, RED),
        (338, 250, WHITE),  (358, 236, YELLOW), (348, 270, ORANGE),
        (250, 200, RED),
    ]:
        draw_block(f0, sx, sy, col, ART_PX, ART_PX)

    # Frame 1: Dimming power & plummeting downward
    dim1 = power_down_colors(idle0, dim_level=1)
    f1 = tilt_frame(dim1, -18, dx=6, dy=64)
    for sx, sy, col in [
        (190, 260, CHAR), (220, 242, ORANGE), (310, 274, YELLOW),
    ]:
        draw_block(f1, sx, sy, col, ART_PX, ART_PX)

    # Frame 2: Crashed on ground line (y_max = 496), powered off!
    dim2 = power_down_colors(idle0, dim_level=2)
    crashed_raw = tilt_frame(dim2, -22, dx=10, dy=0)
    bb = crashed_raw.getbbox()
    # Slightly squash vertically (0.86x) for weighty crashed-on-ground silhouette, anchored strictly at y_max=496!
    crop = crashed_raw.crop(bb)
    squashed = crop.resize((crop.width, int(round(crop.height * 0.86))), Image.Resampling.NEAREST)
    f2 = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    dst_x = int(round((bb[0] + bb[2]) * 0.5 - squashed.width * 0.5))
    dst_y = GROUND_Y - squashed.height
    f2.alpha_composite(squashed, (dst_x, dst_y))

    # Frames 3 & 4: Standard pure-white dissolve silhouette
    white_fallen = silhouette(f2, WHITE)
    return [f0, f1, f2, white_fallen, white_fallen.copy()]


def build_be_attacked_frames(idle_frames):
    """Standard 2-frame red hit-flash silhouette matching A-111/A-112/A-113/R-320."""
    idle0 = idle_frames[0]
    return [
        silhouette(idle0, (255, 0, 0, 255), dx=-ART_PX),
        silhouette(idle0, (255, 0, 0, 255), dx=0),
    ]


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
        ground_ok = True if m != 'Death' else all(494 <= y <= 497 for y in ymaxs[2:])
        status = 'PASS' if (partial == 0 and not off and border == 0 and ground_ok) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}')
        if off:
            print('  off-palette:', off)
    return ok


def save_previews_and_gifs(dst_dir, sheets):
    tile = 188
    pad = 8
    label_w = 136
    header = 30
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (24, 30, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Recon Drone - All 5 Motions (Based on User-Edited Idle.png, 512x512, ENDESGA 64)', fill=(150, 245, 255, 255))

    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(230, 238, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (40, 50, 66, 255))
            crop = fr.crop((32, 136, 496, 512))  # 464x376
            cr = crop.resize((tile, int(tile * 376 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((GROUND_Y - 136) * cr.height / 376)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    durations = {
        'Idle': 115,
        'Run': 110,
        'Attack': 125,
        'Death': 175,
        'BeAttacked': 140,
    }
    for m, frames in sheets.items():
        gif_frames = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (40, 50, 66, 255))
            crop = fr.crop((32, 136, 496, 512))
            cr = crop.resize((256, 207), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 207))
            by = 256 - 207 + int((GROUND_Y - 136) * 207 / 376)
            ImageDraw.Draw(bg).line([(0, by), (255, by)], fill=(120, 220, 120, 110))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'recon_drone_{m}.gif')
        gif_frames[0].save(out_gif, save_all=True, append_images=gif_frames[1:], duration=durations[m], loop=0, disposal=2)
        print('wrote', out_gif)


def main(dst_dir):
    idle_frames = load_idle_frames(dst_dir)
    sheets = {
        'Idle': idle_frames,  # preserved untouched!
        'Run': build_run_frames(idle_frames),
        'Attack': build_attack_frames(idle_frames),
        'Death': build_death_frames(idle_frames),
        'BeAttacked': build_be_attacked_frames(idle_frames),
    }

    # Write ONLY the 4 newly generated motions; NEVER overwrite user's Idle.png!
    for m in ('Run', 'Attack', 'Death', 'BeAttacked'):
        frames = sheets[m]
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, fr in enumerate(frames):
            sheet.alpha_composite(fr, (i * CELL, 0))
        out_p = os.path.join(dst_dir, f'{m}.png')
        sheet.save(out_p)
        print('wrote', out_p, sheet.size)

    save_previews_and_gifs(dst_dir, sheets)
    if not verify_sheets(dst_dir):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_DIR
    main(dst)
