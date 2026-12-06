#!/usr/bin/env python3
"""유니콘(Unicorn) Run / Attack / Death 애니메이션 생성기 (사용자 수정 Idle.png 기반).

중요:
- 사용자가 수정한 TempBuild/UnicornPixel/Idle.png 는 절대 덮어쓰지 않는다!
- Idle.png의 0번 컷(34x33 네이티브 도트, x=92..418, y=180..496, ymax=496)을 그대로 추출해
  동일한 체급·픽셀 배율·색감·접지선(y_max=496)으로 Run(4컷), Attack(5컷), Death(5컷)을 생성한다.
- Attack(5컷): 뿔이 푸른 에너지로 빛나며 충전(컷 0~1) -> 목과 머리를 낮춰 뿔로 앞으로 강하게 찌름(컷 2~3) -> 복귀(컷 4).
- 출력 폴더: TempBuild/UnicornPixel (Assets/는 수정하지 않음).
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'UnicornPixel')

CELL = 512
GROUND_Y = 496  # exact y_max matching user's edited Idle.png

# Exact ENDESGA 64 colors for horn blue-cyan energy glow (Attack) & Death flash
C_BLACK = (0, 0, 0, 255)
C_WHITE = (255, 255, 255, 255)
C_PEARL = (199, 207, 221, 255)
C_ICE   = (148, 253, 255, 255)  # #94fdff
C_CYAN  = (12, 241, 255, 255)   # #0cf1ff
C_AZURE = (0, 152, 220, 255)    # #0098dc
C_BLUE  = (0, 105, 170, 255)    # #0069aa
C_GOLD  = (255, 235, 87, 255)   # #ffeb57
C_AMBER = (255, 162, 20, 255)   # #ffa214


def extract_user_idle_f0(idle_path):
    """Extract exact 34x33 native pixel grid and placement metrics from user's edited Idle.png."""
    im = Image.open(idle_path).convert('RGBA')
    arr = np.array(im)
    f0 = arr[:, :CELL, :]
    ys, xs = np.where(f0[..., 3] > 0)
    x0, x1 = int(xs.min()), int(xs.max()) + 1
    y0, y1 = int(ys.min()), int(ys.max()) + 1
    crop = f0[y0:y1, x0:x1]
    H, W = crop.shape[:2]
    nw, nh = 34, 33
    xs_g = np.linspace(0, W, nw + 1)
    ys_g = np.linspace(0, H, nh + 1)
    grid = np.zeros((nh, nw, 4), dtype=np.uint8)
    for j in range(nh):
        yc = int((ys_g[j] + ys_g[j + 1]) * 0.5)
        for i in range(nw):
            xc = int((xs_g[i] + xs_g[i + 1]) * 0.5)
            grid[j, i] = crop[yc, xc]
    pitch_x = W / float(nw)
    pitch_y = H / float(nh)
    return grid, (x0, y0, pitch_x, pitch_y), [Image.fromarray(arr[:, k * CELL:(k + 1) * CELL, :], 'RGBA') for k in range(arr.shape[1] // CELL)]


def is_horn_color(px):
    r, g, b, a = [int(v) for v in px]
    return a > 0 and r >= 180 and g >= 100 and b <= 110


def render_native_to_cell(canvas, x0_ref, y0_ref, pitch_x, pitch_y, pad_left, pad_top, align_bottom=True):
    """Scale native canvas at the exact pixel pitch of user's edited Idle.png into a 512x512 cell."""
    ch, cw = canvas.shape[:2]
    tw = int(round(cw * pitch_x))
    th = int(round(ch * pitch_y))
    scaled = Image.fromarray(canvas, 'RGBA').resize((tw, th), Image.Resampling.NEAREST)
    cell = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    px = int(round(x0_ref - pad_left * pitch_x))
    py = int(round(y0_ref - pad_top * pitch_y))
    if align_bottom:
        # Keep exact ground alignment at GROUND_Y = 496 when hooves are on baseline
        s_arr = np.array(scaled)
        ys, xs = np.where(s_arr[..., 3] > 0)
        if len(ys) > 0:
            cur_ymax = py + int(ys.max()) + 1
            if abs(cur_ymax - GROUND_Y) <= 4:
                py += (GROUND_Y - cur_ymax)
    cell.alpha_composite(scaled, (px, py))
    return cell


def add_outline(canvas, ignore_glow=False, max_y=None):
    """Ensure crisp 1px pure black outline around non-transparent silhouette."""
    h, w = canvas.shape[:2]
    y_limit = (h - 1) if max_y is None else min(h - 1, max_y + 1)
    out = canvas.copy()
    alpha = canvas[..., 3] > 0
    glow_cols = {C_ICE[:3], C_CYAN[:3], C_AZURE[:3], C_BLUE[:3]}
    for y in range(1, y_limit):
        for x in range(1, w - 1):
            if not alpha[y, x]:
                nbrs = [(y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)]
                has_body = False
                for ny, nx in nbrs:
                    if alpha[ny, nx]:
                        if ignore_glow and tuple(int(v) for v in canvas[ny, nx, :3]) in glow_cols:
                            continue
                        has_body = True
                        break
                if has_body:
                    out[y, x] = C_BLACK
    return out


def blit_region(dst, src, x_range, y_range, dx, dy, pad_l, pad_t, skip_black=False):
    sh, sw = src.shape[:2]
    dh, dw = dst.shape[:2]
    for j in y_range:
        if not (0 <= j < sh):
            continue
        for i in x_range:
            if not (0 <= i < sw):
                continue
            if src[j, i, 3] == 0:
                continue
            if skip_black and tuple(int(v) for v in src[j, i]) == C_BLACK:
                continue
            tx = pad_l + i + dx
            ty = pad_t + j + dy
            if 1 <= tx < dw - 1 and 1 <= ty < dh - 1:
                dst[ty, tx] = src[j, i]


def draw_leg_seg(dst, x0, y0, x1, y1, col_hi, col_lo, hoof_col):
    """Draw a crisp 2px-wide pixel-art horse leg segment with black outline + hoof."""
    steps = max(abs(x1 - x0), abs(y1 - y0), 1) * 2
    dh, dw = dst.shape[:2]
    pts = []
    for k in range(steps + 1):
        t = k / steps
        x = int(round(x0 + (x1 - x0) * t))
        y = int(round(y0 + (y1 - y0) * t))
        if (x, y) not in pts:
            pts.append((x, y))
    for idx, (x, y) in enumerate(pts):
        is_hoof = idx >= len(pts) - 2
        c1 = hoof_col if is_hoof else col_hi
        c2 = hoof_col if is_hoof else col_lo
        if 1 <= x < dw - 1 and 1 <= y < dh - 1:
            dst[y, x] = c1
        if 1 <= x + 1 < dw - 1 and 1 <= y < dh - 1:
            dst[y, x + 1] = c2


def build_run_frames(base, metrics):
    """4-frame dynamic gallop/trot cycle directly from user's edited Idle f0."""
    x0_ref, y0_ref, pitch_x, pitch_y = metrics
    pad_l, pad_t = 8, 6
    cw, ch = 34 + pad_l + 8, 33 + pad_t + 4
    frames = []

    # Leg templates (far_hind, near_hind, far_front, near_front) relative to (pad_l, pad_t)
    # In base 34x33: hind hips ~ (10..15, 22), front shoulders ~ (20..26, 22), ground row = 31 (outline 32)
    configs = [
        # Frame 0: Reaching stride (body -1, front legs extended forward, hind legs pushing back)
        dict(body_dy=-1, head_dx=1, tail_dx=-2, tail_dy=-1,
             legs=[
                 ((13, 21), (10, 30), C_PEARL, (101, 115, 146, 255)),  # far hind back
                 ((10, 21), (7, 30),  C_WHITE, (180, 180, 180, 255)),  # near hind far back
                 ((24, 21), (28, 30), C_PEARL, (101, 115, 146, 255)),  # far front reaching
                 ((21, 21), (25, 29), C_WHITE, (180, 180, 180, 255)),  # near front lifting forward
             ], align=True),
        # Frame 1: Mid-air suspension (body -2, legs gathered/tucked dynamically)
        dict(body_dy=-2, head_dx=2, tail_dx=-3, tail_dy=-2,
             legs=[
                 ((13, 20), (14, 28), C_PEARL, (101, 115, 146, 255)),  # far hind tucked forward
                 ((10, 20), (12, 29), C_WHITE, (180, 180, 180, 255)),  # near hind gathered
                 ((24, 20), (26, 28), C_PEARL, (101, 115, 146, 255)),  # far front tucked
                 ((21, 20), (23, 28), C_WHITE, (180, 180, 180, 255)),  # near front tucked
             ], align=False),
        # Frame 2: Front landing & hind drive forward (body 0, front planted, hind swinging under)
        dict(body_dy=0, head_dx=1, tail_dx=-1, tail_dy=0,
             legs=[
                 ((13, 22), (16, 30), C_PEARL, (101, 115, 146, 255)),  # far hind under
                 ((10, 22), (13, 31), C_WHITE, (180, 180, 180, 255)),  # near hind landing
                 ((24, 22), (25, 31), C_PEARL, (101, 115, 146, 255)),  # far front planted
                 ((21, 22), (22, 31), C_WHITE, (180, 180, 180, 255)),  # near front planted
             ], align=True),
        # Frame 3: Push-off (body -1, front pushing back, hind driving off)
        dict(body_dy=-1, head_dx=0, tail_dx=-2, tail_dy=-1,
             legs=[
                 ((13, 21), (11, 31), C_PEARL, (101, 115, 146, 255)),  # far hind pushing
                 ((10, 21), (9, 31),  C_WHITE, (180, 180, 180, 255)),  # near hind driving
                 ((24, 21), (22, 30), C_PEARL, (101, 115, 146, 255)),  # far front back
                 ((21, 21), (19, 30), C_WHITE, (180, 180, 180, 255)),  # near front back
             ], align=True),
    ]

    for cfg in configs:
        c = np.zeros((ch, cw, 4), dtype=np.uint8)
        bdy = cfg['body_dy']
        # 1) Draw dynamic legs first
        for (lx0, ly0), (lx1, ly1), chi, clo in cfg['legs']:
            draw_leg_seg(c, pad_l + lx0, pad_t + ly0, pad_l + lx1, pad_t + ly1, chi, clo, (101, 115, 146, 255))
        # 2) Blit flowing tail streaming behind
        blit_region(c, base, range(0, 9), range(12, 29), cfg['tail_dx'], bdy + cfg['tail_dy'], pad_l, pad_t)
        # 3) Blit torso (x=8..28, y=14..23)
        blit_region(c, base, range(8, 29), range(14, 24), 0, bdy, pad_l, pad_t)
        # 4) Blit neck, head, mane, horn leaning slightly forward into run (x=13..34, y=0..16)
        blit_region(c, base, range(13, 34), range(0, 17), cfg['head_dx'], bdy, pad_l, pad_t)
        # Clean outline
        c = add_outline(c)
        frames.append(render_native_to_cell(c, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=cfg['align']))
    return frames


def build_attack_frames(base, metrics):
    """5-frame Attack: (0-1) Horn glows blue/cyan -> (2-3) Lunge & thrust horn straight forward -> (4) Recover."""
    x0_ref, y0_ref, pitch_x, pitch_y = metrics
    pad_l, pad_t = 6, 6
    cw, ch = 34 + pad_l + 14, 33 + pad_t + 4
    frames = []

    # Helper to tint horn pixels to glowing blue-cyan energy
    def glow_horn_on_canvas(canvas, intensity):
        h, w = canvas.shape[:2]
        horn_pts = []
        for y in range(h):
            for x in range(w):
                if is_horn_color(canvas[y, x]):
                    horn_pts.append((x, y))
        for x, y in horn_pts:
            if intensity == 1:
                canvas[y, x] = C_ICE if (x + y) % 2 == 0 else C_CYAN
            elif intensity >= 2:
                canvas[y, x] = C_WHITE if (x + y) % 2 == 0 else C_ICE
        # Add crisp energy aura around the horn (no black outline on outer glow)
        if intensity >= 1 and horn_pts:
            aura_col = C_CYAN if intensity == 1 else C_ICE
            outer_col = C_AZURE if intensity == 1 else C_CYAN
            for x, y in horn_pts:
                for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    ny, nx = y + dy, x + dx
                    if 1 <= nx < w - 1 and 1 <= ny < h - 1 and canvas[ny, nx, 3] == 0:
                        canvas[ny, nx] = aura_col
            if intensity >= 2:
                # Tip flare cross
                tx, ty = max(horn_pts, key=lambda p: p[0] - p[1])
                for dy, dx, col in [(0, 1, C_WHITE), (0, 2, C_ICE), (-1, 1, C_CYAN), (1, 1, C_CYAN), (-1, 0, C_ICE), (0, -1, C_CYAN)]:
                    ny, nx = ty + dy, tx + dx
                    if 1 <= nx < w - 1 and 1 <= ny < h - 1:
                        canvas[ny, nx] = col

    # Frame 0: Horn begins glowing bright blue-cyan, slight coil back (-1)
    c0 = np.zeros((ch, cw, 4), dtype=np.uint8)
    blit_region(c0, base, range(0, 34), range(0, 33), -1, 0, pad_l, pad_t)
    glow_horn_on_canvas(c0, intensity=1)
    frames.append(render_native_to_cell(c0, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 1: Peak horn charge! Coiled back (-2), head lifted slightly (-1), blazing blue-white horn aura!
    c1 = np.zeros((ch, cw, 4), dtype=np.uint8)
    # Planted legs at -1..-2
    blit_region(c1, base, range(7, 30), range(20, 33), -1, 0, pad_l, pad_t)
    # Coiled torso & tail
    blit_region(c1, base, range(0, 29), range(13, 23), -2, 0, pad_l, pad_t)
    # Head & neck pulled back & slightly up (-2, -1)
    blit_region(c1, base, range(14, 34), range(0, 16), -2, -1, pad_l, pad_t)
    c1 = add_outline(c1, ignore_glow=True, max_y=pad_t + 32)
    glow_horn_on_canvas(c1, intensity=2)
    frames.append(render_native_to_cell(c1, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 2 & 3: HORIZONTAL HORN THRUST PIERCE!
    # Unicorn lunges sharply forward (+2 / +1), lowers head & aims blazing blue horn STRAIGHT HORIZONTALLY RIGHT!
    for f_idx, (lunge_x, horn_len) in enumerate([(2, 9), (1, 8)]):
        c = np.zeros((ch, cw, 4), dtype=np.uint8)
        # Dynamic lunging legs: hind legs braced far back, front legs lunging forward!
        legs = [
            ((13, 22), (10, 31), C_PEARL, (101, 115, 146, 255)),
            ((10, 22), (7, 31),  C_WHITE, (180, 180, 180, 255)),
            ((24 + lunge_x, 22), (28 + lunge_x, 31), C_PEARL, (101, 115, 146, 255)),
            ((21 + lunge_x, 22), (25 + lunge_x, 31), C_WHITE, (180, 180, 180, 255)),
        ]
        for (lx0, ly0), (lx1, ly1), chi, clo in legs:
            draw_leg_seg(c, pad_l + lx0, pad_t + ly0, pad_l + lx1, pad_t + ly1, chi, clo, (101, 115, 146, 255))
        # Tail streaming sharply back
        blit_region(c, base, range(0, 9), range(12, 29), -2, 0, pad_l, pad_t)
        # Torso lunging forward & lowered 1px for piercing power
        blit_region(c, base, range(8, 29), range(14, 24), lunge_x - 1, 1, pad_l, pad_t)
        # Lowered neck & head thrusting straight forward (exclude diagonal upward horn y < 7 & x > 26!)
        for j in range(5, 18):
            for i in range(15, 32):
                if base[j, i, 3] == 0:
                    continue
                if is_horn_color(base[j, i]) or (j <= 8 and i >= 27):
                    continue
                tx = pad_l + i + lunge_x + 1
                ty = pad_t + j + 4
                if 1 <= tx < cw - 1 and 1 <= ty < ch - 1:
                    c[ty, tx] = base[j, i]
        # Crisp black outline on lunging body before drawing blazing horizontal piercing horn
        c = add_outline(c, ignore_glow=True, max_y=pad_t + 32)

        # Draw HORIZONTAL blazing blue-cyan piercing horn thrusting straight right from forehead!
        hx0 = pad_l + 29 + lunge_x + 1
        hy0 = pad_t + 12
        for k in range(horn_len):
            hx = hx0 + k
            if hx >= cw - 1:
                break
            # Core horn beam (2px thick near base, tapering to razor 1px tip!)
            c[hy0, hx] = C_WHITE if (k % 2 == 0 or k >= horn_len - 2) else C_ICE
            if k < horn_len - 3:
                c[hy0 + 1, hx] = C_ICE if k % 2 == 0 else C_CYAN
                c[hy0 - 1, hx] = C_CYAN if k < 4 else C_AZURE
            elif k < horn_len - 1:
                c[hy0 + 1, hx] = C_CYAN
            # Outer energy wisps on thrust frame
            if f_idx == 0 and k in (2, 5, 8):
                c[hy0 - 2, hx] = C_AZURE
                c[hy0 + 2, hx] = C_AZURE
            if f_idx == 1 and k in (1, 4, 7):
                c[hy0 - 1, hx] = C_AZURE
        # Sharp energy burst right at the horn root (base ring)
        for dy_r in (-2, -1, 1, 2):
            if 1 <= hy0 + dy_r < ch - 1:
                c[hy0 + dy_r, hx0] = C_CYAN if abs(dy_r) == 1 else C_AZURE
        frames.append(render_native_to_cell(c, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 4: Smooth recovery back toward upright Idle (slight +1 forward, faint residual cyan glint on horn)
    c4 = np.zeros((ch, cw, 4), dtype=np.uint8)
    blit_region(c4, base, range(0, 34), range(0, 33), 1, 0, pad_l, pad_t)
    # Subtle residual cyan shimmer at horn tip
    for y in range(ch):
        for x in range(cw):
            if is_horn_color(c4[y, x]) and y <= pad_t + 4:
                c4[y, x] = C_ICE
    frames.append(render_native_to_cell(c4, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))
    return frames


def build_death_frames(base, metrics):
    """5-frame Death: stagger -> kneel -> slump low -> lie flat on y_max=496 -> white flash."""
    x0_ref, y0_ref, pitch_x, pitch_y = metrics
    pad_l, pad_t = 6, 6
    cw, ch = 34 + pad_l + 8, 33 + pad_t + 4
    frames = []

    # Frame 0: Stagger back (-1), head jolts slightly up-left
    c0 = np.zeros((ch, cw, 4), dtype=np.uint8)
    blit_region(c0, base, range(7, 30), range(20, 33), -1, 0, pad_l, pad_t)
    blit_region(c0, base, range(0, 29), range(13, 23), -2, 0, pad_l, pad_t)
    blit_region(c0, base, range(14, 34), range(0, 16), -3, -1, pad_l, pad_t)
    c0 = add_outline(c0, max_y=pad_t + 32)
    frames.append(render_native_to_cell(c0, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 1: Kneeling collapse (body drops +4, front legs buckled, head droops)
    c1 = np.zeros((ch, cw, 4), dtype=np.uint8)
    # Buckled legs near ground
    for (lx0, ly0), (lx1, ly1), chi, clo in [
        ((12, 26), (9, 31), C_PEARL, (101, 115, 146, 255)),
        ((22, 26), (25, 31), C_WHITE, (180, 180, 180, 255)),
    ]:
        draw_leg_seg(c1, pad_l + lx0, pad_t + ly0, pad_l + lx1, pad_t + ly1, chi, clo, (101, 115, 146, 255))
    blit_region(c1, base, range(0, 29), range(13, 24), -1, 5, pad_l, pad_t)
    blit_region(c1, base, range(14, 34), range(0, 16), 0, 6, pad_l, pad_t)
    c1 = add_outline(c1)
    frames.append(render_native_to_cell(c1, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 2: Collapsing low (body drops +8 onto ground, neck & head drooping low)
    c2 = np.zeros((ch, cw, 4), dtype=np.uint8)
    blit_region(c2, base, range(0, 29), range(14, 24), -1, 8, pad_l, pad_t)
    blit_region(c2, base, range(15, 34), range(2, 16), 2, 11, pad_l, pad_t)
    # Grounded tucked hooves
    for hx in (10, 14, 21, 25):
        c2[pad_t + 31, pad_l + hx] = (101, 115, 146, 255)
        c2[pad_t + 31, pad_l + hx + 1] = C_BLACK
    c2 = add_outline(c2)
    frames.append(render_native_to_cell(c2, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 3: Fallen flat silhouette along ground baseline (row 31, outline 32 -> y_max=496)
    c3 = np.zeros((ch, cw, 4), dtype=np.uint8)
    # Flattened torso (squash rows 14..23 by 2x vertically onto rows 26..31)
    for j in range(14, 24):
        ty = pad_t + 26 + (j - 14) // 2
        for i in range(2, 28):
            if base[j, i, 3] > 0:
                c3[ty, pad_l + i] = base[j, i]
    # Resting head & golden horn lying low to the right (rows 25..31)
    for j in range(4, 16):
        ty = pad_t + 24 + (j - 4) // 2
        for i in range(18, 34):
            if base[j, i, 3] > 0:
                tx = pad_l + i + 3
                if tx < cw - 1 and ty <= pad_t + 31:
                    c3[ty, tx] = base[j, i]
    c3 = add_outline(c3)
    frames.append(render_native_to_cell(c3, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))

    # Frame 4: Final pure white silhouette flash (After333 Death convention)
    c4 = c3.copy()
    mask = c4[..., 3] > 0
    is_blk = mask & (c4[..., 0] == 0) & (c4[..., 1] == 0) & (c4[..., 2] == 0)
    c4[mask] = C_WHITE
    c4[is_blk] = C_PEARL
    frames.append(render_native_to_cell(c4, x0_ref, y0_ref, pitch_x, pitch_y, pad_l, pad_t, align_bottom=True))
    return frames


def save_sheet(path, frames):
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet.save(path)
    print('wrote', path, sheet.size)


def verify_sheet(path):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    nf = w // CELL
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    ymaxs, border = [], 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        ymaxs.append(int(ys.max()) + 1)
        if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
            border += 1
    status = 'PASS' if (partial == 0 and not off and border == 0 and len(colors) <= 24) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}')
    return status == 'PASS'


def save_contact_and_gifs(dst_dir, motions):
    pad = 10
    tile = 176
    header = 32
    max_cols = max(len(frs) for _, frs in motions)
    cw = pad + max_cols * (tile + pad) + 90
    ch = header + len(motions) * (tile + 24 + pad) + pad
    prev = Image.new('RGBA', (cw, ch), (22, 26, 38, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 8), 'Unicorn Motions (User Idle + Run 4f + Attack 5f + Death 5f, y_max=496)', fill=(180, 245, 255, 255))

    for row, (name, frs) in enumerate(motions):
        ry = header + row * (tile + 24 + pad)
        draw.text((12, ry + tile // 2), name, fill=(165, 245, 255, 255))
        for col, fr in enumerate(frs):
            cx = 92 + col * (tile + pad)
            draw.text((cx + 4, ry), f'{name}[{col}]', fill=(210, 225, 242, 255))
            bg = Image.new('RGBA', (tile, tile), (34, 38, 54, 255))
            crop = fr.crop((32, 128, 496, 512))  # 464x384
            cr = crop.resize((tile, int(tile * 384 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 128) * cr.height / 384)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, ry + 18))

        # Individual animated GIF
        gif_frames = []
        for fr in frs:
            bg = Image.new('RGBA', (256, 256), (34, 38, 54, 255))
            crop = fr.crop((32, 128, 496, 512))
            cr = crop.resize((256, int(256 * 384 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - cr.height))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        dur = 135 if name in ('Run', 'Attack') else 165
        gif_path = os.path.join(dst_dir, f'unicorn_{name}.gif')
        gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=dur, loop=0, disposal=2)
        print('wrote', gif_path)

    prev_path = os.path.join(dst_dir, 'unicorn_motions_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)


def main(dst_dir):
    idle_path = os.path.join(dst_dir, 'Idle.png')
    if not os.path.exists(idle_path):
        raise FileNotFoundError(f'User-edited Idle.png not found: {idle_path}')

    base, metrics, idle_frames = extract_user_idle_f0(idle_path)
    run_frames = build_run_frames(base, metrics)
    attack_frames = build_attack_frames(base, metrics)
    death_frames = build_death_frames(base, metrics)

    # NEVER overwrite user's Idle.png — only write Run, Attack, Death!
    for name, frs in [('Run', run_frames), ('Attack', attack_frames), ('Death', death_frames)]:
        out_p = os.path.join(dst_dir, f'{name}.png')
        save_sheet(out_p, frs)
        if not verify_sheet(out_p):
            sys.exit(1)

    save_contact_and_gifs(dst_dir, [
        ('Idle', idle_frames),
        ('Run', run_frames),
        ('Attack', attack_frames),
        ('Death', death_frames),
    ])


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
