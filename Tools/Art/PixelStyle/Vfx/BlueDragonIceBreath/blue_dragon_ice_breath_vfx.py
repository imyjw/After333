#!/usr/bin/env python3
"""블루드래곤 턴 종료 전용 일직선 아이스브레스 VFX 생성기.

BlueDragonIceBreathVfx.png (6프레임, 896x224 셀 => 5376x224, 네이티브 112x28 x8):
- 블루드래곤 입(x=3)에서 마주보는 상대 전열(x=52)과 후열(x=98)까지 일직선으로 관통해 얼려버리는
  극저온 아이스브레스 & 이중 빙결 결정 폭발 VFX.
- 화염과 구분되는 각진 얼음 결정 파편, 십자/다이아몬드 서리 반짝임, 빙결 결정 성게형 버스트 표현.

규격: ENDESGA 64 빙결 8색, 알파 0/255, 최근접 보간 8배(균일 8x8 블록), 외곽선 없음(에너지/빙결 VFX).

사용:
  py Tools/Art/PixelStyle/Vfx/BlueDragonIceBreath/blue_dragon_ice_breath_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/BlueDragonIceBreathVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'BlueDragonIceBreathVfx')

SCALE = 8
FRAMES = 6

# Strictly ENDESGA 64 sub-zero frost & ice crystal palette (8 colors)
WHITE   = (0xff, 0xff, 0xff)  # blinding ice-white core & crystal glint
FROST   = (0xc7, 0xcf, 0xdd)  # frosted silver-white ice facet
PALE    = (0x94, 0xfd, 0xff)  # luminous glacial pale-cyan
CYAN    = (0x0c, 0xf1, 0xff)  # vivid sub-zero electric cyan
BRIGHT  = (0x00, 0xcd, 0xf9)  # bright arctic sky-cyan
SKY     = (0x00, 0x98, 0xdc)  # freezing glacial blue body
BLUE    = (0x00, 0x69, 0xaa)  # deep frost blue edge
DEEP    = (0x00, 0x39, 0x6d)  # midnight sub-zero outer mist

ORDER = [WHITE, FROST, PALE, CYAN, BRIGHT, SKY, BLUE, DEEP]
RANK = {c: i for i, c in enumerate(ORDER)}


def ramp(r):
    """Normalized radial distance r (0=axis .. 1=outer frost edge) -> ENDESGA 64 ice color."""
    if r < 0.18:
        return WHITE
    if r < 0.34:
        return PALE
    if r < 0.50:
        return CYAN
    if r < 0.66:
        return BRIGHT
    if r < 0.80:
        return SKY
    if r < 0.92:
        return BLUE
    return DEEP


def put_brighter(px, x, y, col, w, h):
    if 1 <= x < w - 1 and 1 <= y < h - 1:
        if (x, y) not in px or RANK[col] < RANK[px[(x, y)]]:
            px[(x, y)] = col


def draw_crystal_burst(px, bx, by, radius, phase, w, h, stretch_x=1.12):
    """Draw a jagged crystalline 8-spike ice freeze burst (distinctly angular, not soft fire)."""
    if radius <= 0.2:
        return
    for y in range(max(1, int(by - radius - 4)), min(h - 1, int(by + radius + 5))):
        for x in range(max(1, int(bx - radius * stretch_x - 4)), min(w - 1, int(bx + radius * stretch_x + 5))):
            dx = (x + 0.5 - bx) / stretch_x
            dy = y + 0.5 - by
            d = math.hypot(dx, dy)
            ang = math.atan2(dy, dx)
            # Sharp 8-point crystalline star spikes!
            spike = abs(math.cos(ang * 4.0 + phase * 0.45)) ** 3.2
            lim = radius * (0.72 + 0.55 * spike)
            if d <= lim:
                r = d / max(lim, 0.01)
                col = WHITE if (r < 0.25 or (spike > 0.82 and r < 0.65)) else ramp(r * 0.96)
                put_brighter(px, x, y, col, w, h)


def draw_ice_shard(px, sx, sy, length, direction, col_core, col_edge, w, h):
    """Draw a sharp angled crystalline ice needle / icicle shard."""
    for i in range(length):
        xx = int(round(sx + i))
        yy = int(round(sy + direction * (i * 0.45)))
        put_brighter(px, xx, yy, col_core if i >= length // 2 else col_edge, w, h)
        if i < length - 1:
            put_brighter(px, xx, yy - direction, col_edge, w, h)


def draw_snowflake_glint(px, cx, cy, size, col_center, col_arm, w, h):
    """Draw a crisp pixel 4-point frost crystal sparkle."""
    put_brighter(px, cx, cy, col_center, w, h)
    for d in range(1, size + 1):
        put_brighter(px, cx + d, cy, col_arm, w, h)
        put_brighter(px, cx - d, cy, col_arm, w, h)
        put_brighter(px, cx, cy + d, col_arm, w, h)
        put_brighter(px, cx, cy - d, col_arm, w, h)


def draw_frost_motes(px, cx, cy, count, phase, spread_x, spread_y, w, h, seed_off=0):
    for k in range(count):
        ang = phase * 5.2 + (k + seed_off) * 2.39996
        dist = 0.40 + 0.60 * (((k * 31 + seed_off * 17) % 10) / 9.0)
        ex = int(round(cx + math.cos(ang) * spread_x * dist))
        ey = int(round(cy + math.sin(ang) * spread_y * dist))
        if k % 5 == 0:
            draw_snowflake_glint(px, ex, ey, 1, WHITE, PALE, w, h)
        else:
            col = WHITE if k % 3 == 0 else (PALE if k % 2 == 0 else BRIGHT)
            put_brighter(px, ex, ey, col, w, h)


def render_ice_frame(w, h, inlet, outlet, head, tail, bursts, phase, mote_groups, shard_count=0):
    cy_base = (h - 1) * 0.5
    px = {}

    # 1) Straight-line high-velocity sub-zero ice breath stream (inlet -> head)
    if head > tail:
        span = max(1.0, float(outlet - inlet))
        for x in range(max(1, int(tail)), min(w - 1, int(head) + 1)):
            t = max(0.0, (x - inlet) / span)
            # Crisp straight-line glacial beam with subtle angular crystalline serration
            half = 1.8 + 4.8 * (t ** 0.65)
            # Angular sawtooth-like crystalline ridge along outer edges
            ridge = 0.85 * abs(math.sin(math.pi * (x / 7.0 - phase * 1.35)))
            half += ridge

            if tail > inlet and (x - tail) < 6:
                half *= max(0.18, (x - tail + 1) / 7.0)
            if (head - x) < 6:
                # Sharp spear-tip ice cone at the leading edge!
                half *= max(0.15, (head - x + 1) / 6.5)

            # Straight beam with very slight sub-zero turbulence
            cy = cy_base + 0.35 * math.sin(2 * math.pi * (x / 18.0 - phase * 1.1))
            y0 = max(1, int(math.floor(cy - half - 1)))
            y1 = min(h - 2, int(math.ceil(cy + half + 1)))
            for y in range(y0, y1 + 1):
                dy = abs((y + 0.5) - cy)
                if dy <= half:
                    r = dy / max(half, 0.01)
                    # Crisp straight white-cyan core streak down the center axis
                    if dy <= 1.05 and (head - x) >= 2:
                        col = WHITE if ((x + int(phase * 6)) % 3 != 0) else PALE
                    elif dy <= 2.1 and r < 0.48:
                        col = PALE if ((x + y) % 2 == 0) else CYAN
                    else:
                        col = ramp(r)
                    put_brighter(px, x, y, col, w, h)

        # Sharp diagonal ice shards shearing off the straight beam
        if shard_count > 0:
            for k in range(shard_count):
                frac = 0.14 + 0.78 * (k / max(1.0, shard_count - 1))
                sx = int(round(tail + (head - tail) * frac))
                direction = -1 if (k % 2 == 0) else 1
                sy = int(round(cy_base + direction * (3.2 + 2.8 * frac)))
                if 3 <= sx <= w - 6:
                    draw_ice_shard(px, sx, sy, 4, direction, WHITE if k % 2 == 0 else PALE, BRIGHT, w, h)

    # 2) Crystalline 8-point freeze bursts at target positions (front & rear enemies!)
    for (bx, by, rad, stretch) in bursts:
        draw_crystal_burst(px, bx, by, rad, phase, w, h, stretch_x=stretch)

    # 3) Mouth frost flare when active
    if tail <= inlet + 1 and head > inlet + 5:
        draw_crystal_burst(px, inlet + 1.5, cy_base, 3.0, phase * 1.4, w, h, stretch_x=0.85)

    # 4) Sparkling frost motes & 4-point snowflakes
    for (cx, cy, cnt, sx, sy, seed) in mote_groups:
        draw_frost_motes(px, cx, cy, cnt, phase, sx, sy, w, h, seed_off=seed)

    # Render native grid -> nearest x8
    native = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    npx = native.load()
    for (x, y), col in px.items():
        npx[x, y] = col + (255,)
    return native.resize((w * SCALE, h * SCALE), Image.Resampling.NEAREST)


def build_ice_breath_sheet():
    """6-frame BlueDragon Straight-Line Ice Breath (896x224 per frame -> 5376x224).
    - Inlet (BlueDragon mouth): x=3
    - Front enemy freeze burst: x=52
    - Rear enemy freeze burst:  x=98
    """
    w, h = 112, 28
    cy = (h - 1) * 0.5
    inlet, front_x, rear_x = 3, 52, 98

    specs = [
        # 0: High-pressure icy spear erupts from mouth halfway to front target
        dict(head=46, tail=3, bursts=[(44, cy, 4.2, 1.25)], phase=0.0, shards=4,
             motes=[(26, cy, 8, 16, 7, 1), (46, cy, 8, 8, 7, 2)]),
        # 1: Pierces front target with crystalline starburst & surges toward rear target
        dict(head=96, tail=3, bursts=[(front_x, cy, 7.6, 1.15), (92, cy, 5.4, 1.20)], phase=0.22, shards=8,
             motes=[(front_x, cy, 12, 13, 10, 3), (84, cy, 10, 14, 9, 4)]),
        # 2: Peak full-column sub-zero ice breath freezing both front & rear simultaneously!
        dict(head=106, tail=3, bursts=[(front_x, cy, 8.8, 1.15), (rear_x, cy, 9.2, 1.12)], phase=0.45, shards=10,
             motes=[(front_x, cy, 14, 14, 11, 5), (rear_x, cy, 16, 12, 11, 6)]),
        # 3: Sustained blizzard lock with dense frost crystals on both tiles
        dict(head=105, tail=6, bursts=[(front_x, cy, 8.2, 1.12), (rear_x, cy, 8.6, 1.10)], phase=0.68, shards=9,
             motes=[(front_x, cy, 14, 14, 11, 7), (rear_x, cy, 15, 12, 11, 8)]),
        # 4: Breath detaches from mouth; sharp crystalline freeze bursts flash on both targets
        dict(head=103, tail=34, bursts=[(front_x, cy, 6.2, 1.05), (rear_x, cy, 6.8, 1.05)], phase=0.88, shards=5,
             motes=[(front_x, cy, 12, 13, 10, 9), (rear_x, cy, 14, 12, 10, 10)]),
        # 5: Beam fades into glittering frost sparkles & drifting snow motes
        dict(head=0, tail=0, bursts=[], phase=1.10, shards=0,
             motes=[(28, cy, 6, 16, 7, 11), (front_x, cy, 12, 13, 9, 12), (rear_x, cy, 14, 12, 9, 13)]),
    ]
    return [
        render_ice_frame(w, h, inlet, rear_x, s['head'], s['tail'], s['bursts'], s['phase'], s['motes'], s['shards'])
        for s in specs
    ]


def verify_sheet(path, cell_w, cell_h):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    nf = w // cell_w
    assert h == cell_h and w == cell_w * FRAMES
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    # Check 8x8 block uniformity
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad_blocks = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * cell_w:(fi + 1) * cell_w, :]
        ys, xs = np.where(cell[..., 3] > 0)
        if len(ys) > 0 and (xs.min() == 0 or xs.max() == cell_w - 1 or ys.min() == 0 or ys.max() == cell_h - 1):
            border += 1
    status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border == 0) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}, cell={cell_w}x{cell_h}) colors={len(colors)} off={len(off)} partial={partial} bad8x8={bad_blocks} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    # 1) 6-frame vertical preview sheet
    pad = 10
    header = 34
    cw, ch = frames[0].size
    pw = cw + pad * 2
    ph = header + FRAMES * (ch + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (18, 24, 38, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'BlueDragon End-Turn Straight-Line Ice Breath VFX (6f, 896x224 cell -> 5376x224, ENDESGA 64)', fill=(160, 245, 255, 255))
    for i, fr in enumerate(frames):
        y = header + i * (ch + pad)
        bg = Image.new('RGBA', (cw, ch), (26, 36, 56, 255))
        # Guide ticks: mouth (x=3*8=24), front target (x=52*8=416), rear target (x=98*8=784)
        bdraw = ImageDraw.Draw(bg)
        for gx, label in ((24, 'Mouth'), (416, 'Front'), (784, 'Rear')):
            bdraw.line([(gx, 0), (gx, ch - 1)], fill=(80, 120, 165, 90))
            bdraw.text((gx + 4, 4), f'F{i} {label}', fill=(160, 200, 230, 180))
        bg.alpha_composite(fr, (0, 0))
        prev.paste(bg, (pad, y))
    prev_path = os.path.join(dst_dir, 'blue_dragon_ice_breath_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # 2) Animated GIF
    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (cw, ch), (22, 32, 52, 255))
        bg.alpha_composite(fr, (0, 0))
        # Scale down 2x nearest for smooth chat preview (448x112)
        small = bg.resize((cw // 2, ch // 2), Image.Resampling.NEAREST)
        gif_frames.append(small.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'blue_dragon_ice_breath.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=105, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = build_ice_breath_sheet()
    cw, ch = frames[0].size
    sheet = Image.new('RGBA', (cw * FRAMES, ch), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * cw, 0))
    out_p = os.path.join(dst_dir, 'BlueDragonIceBreathVfx.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    save_previews(dst_dir, frames)
    if not verify_sheet(out_p, cw, ch):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
