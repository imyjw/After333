#!/usr/bin/env python3
"""화염포 옵티머스 전용 화염포 VFX 2종 생성기 (단일 대상용 / 전열+후열 관통용).

1) FlameOptimusSingleVfx.png (6프레임, 512x192 셀 => 3072x192, 네이티브 64x24 x8):
   - 상대 전장에 소환물이 전열 또는 후열 1기만 있을 때 그 대상까지 방사하는 고압 화염포 스트림
   - 입구(포구) x=3, 대상 명중 중심 x=54

2) FlameOptimusPierceVfx.png (6프레임, 896x224 셀 => 5376x224, 네이티브 112x28 x8):
   - 상대 전장에 전열과 후열 소환물이 모두 있을 때, 전열을 관통해 후열까지 동시에 휩쓰는 긴 고압 화염포 스트림
   - 입구(포구) x=3, 전열 명중 중심 x=52, 후열 명중 중심 x=98 (이중 화염 폭발 블룸)

규격: ENDESGA 64 화염 8색, 알파 0/255, 최근접 보간 8배(균일 8x8 블록), 외곽선 없음(에너지/화염 VFX).

사용:
  py Tools/Art/PixelStyle/Vfx/FlameOptimusStream/flame_optimus_stream_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/FlameOptimusVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'FlameOptimusVfx')

SCALE = 8
FRAMES = 6

# Strictly ENDESGA 64 high-pressure flamethrower fire palette (8 colors)
WHITE  = (0xff, 0xff, 0xff)  # blinding white-hot pressurized core & shock diamonds
PALE   = (0xff, 0xeb, 0x57)  # intense bright yellow jet core
YELLOW = (0xff, 0xc8, 0x25)  # vivid golden flame
ORANGE = (0xff, 0xa2, 0x14)  # roaring orange flame body
DEEP   = (0xed, 0x76, 0x14)  # turbulent deep orange edge
RED    = (0xff, 0x50, 0x00)  # blazing red-orange outer flame
CRIMSON = (0xea, 0x32, 0x3c) # hot crimson outer flame tongue
EMBER  = (0xc6, 0x45, 0x24)  # flying dark-ember spark

ORDER = [WHITE, PALE, YELLOW, ORANGE, DEEP, RED, CRIMSON, EMBER]
RANK = {c: i for i, c in enumerate(ORDER)}


def ramp(r):
    """Normalized radial distance r (0=axis .. 1=outer flame tongue) -> ENDESGA 64 fire color."""
    if r < 0.20:
        return WHITE
    if r < 0.38:
        return PALE
    if r < 0.56:
        return YELLOW
    if r < 0.72:
        return ORANGE
    if r < 0.85:
        return DEEP
    if r < 0.94:
        return RED
    return CRIMSON


def put_hotter(px, x, y, col, w, h):
    if 1 <= x < w - 1 and 1 <= y < h - 1:
        if (x, y) not in px or RANK[col] < RANK[px[(x, y)]]:
            px[(x, y)] = col


def draw_bloom(px, bx, by, radius, phase, w, h, stretch_x=1.18):
    if radius <= 0.2:
        return
    for y in range(max(1, int(by - radius - 2)), min(h - 1, int(by + radius + 3))):
        for x in range(max(1, int(bx - radius * stretch_x - 2)), min(w - 1, int(bx + radius * stretch_x + 3))):
            dx = (x + 0.5 - bx) / stretch_x
            dy = y + 0.5 - by
            d = math.hypot(dx, dy)
            ang = math.atan2(dy, dx)
            wob = 0.95 * math.sin(ang * 5.0 + phase * 6.5) + 0.45 * math.cos(ang * 3.0 - phase * 4.0)
            lim = radius + wob
            if d <= lim:
                r = d / max(lim, 0.01)
                put_hotter(px, x, y, ramp(r * 0.96), w, h)


def draw_embers(px, cx, cy, count, phase, spread_x, spread_y, w, h, seed_off=0):
    for k in range(count):
        ang = phase * 7.5 + (k + seed_off) * 2.39996
        dist = 0.45 + 0.55 * (((k * 37 + seed_off * 13) % 10) / 9.0)
        ex = int(round(cx + math.cos(ang) * spread_x * dist))
        ey = int(round(cy + math.sin(ang) * spread_y * dist))
        col = YELLOW if k % 4 == 0 else (ORANGE if k % 2 == 0 else EMBER)
        put_hotter(px, ex, ey, col, w, h)


def render_stream_frame(w, h, inlet, outlet, head, tail, blooms, phase, ember_groups, pierce_mode=False):
    """Render one native pixel-art flamethrower frame and upscale x8 nearest."""
    cy_base = (h - 1) * 0.5
    px = {}

    # 1) High-pressure flamethrower stream body (inlet -> head)
    if head > tail:
        span = max(1.0, float(outlet - inlet))
        for x in range(max(1, int(tail)), min(w - 1, int(head) + 1)):
            t = max(0.0, (x - inlet) / span)
            # Tight nozzle jet expanding into roaring cone; piercing stream stays hotter & fuller along length
            if pierce_mode:
                half = 1.6 + 6.2 * (t ** 0.72)
                # Subtle pressurized Mach shock-diamond wave along the core
                half += 0.95 * math.sin(2 * math.pi * (x / 9.5 - phase * 1.4))
                half += 0.45 * math.cos(2 * math.pi * (x / 5.5 + phase * 2.0))
            else:
                half = 1.5 + 5.6 * (t ** 0.78)
                half += 0.90 * math.sin(2 * math.pi * (x / 7.5 - phase * 1.4))
                half += 0.40 * math.cos(2 * math.pi * (x / 4.8 + phase * 1.8))

            # Detached tail taper when nozzle closes
            if tail > inlet and (x - tail) < 5:
                half *= max(0.2, (x - tail + 1) / 6.0)
            # Rounded roaring front fireball head
            if (head - x) < 4:
                half *= max(0.35, (head - x + 1) / 5.0 + 0.25)

            cy = cy_base + 0.85 * math.sin(2 * math.pi * (x / 13.0 - phase * 0.9))
            for y in range(1, h - 1):
                r = abs((y + 0.5) - cy) / max(half, 0.01)
                if r <= 1.0:
                    # Extra white-hot pressurized jet center near nozzle & shock-diamond crests
                    c = ramp(r)
                    if r < 0.30 and t < 0.22:
                        c = WHITE
                    put_hotter(px, x, y, c, w, h)

    # 2) Muzzle flash ring right at inlet while firing
    if tail <= inlet + 1 and head > inlet + 4:
        draw_bloom(px, inlet + 1.5, cy_base, 2.8, phase, w, h, stretch_x=0.85)

    # 3) Target impact blooms (1 bloom for Single, 2 blooms for Front+Rear Piercing!)
    for bx, radius in blooms:
        draw_bloom(px, bx, cy_base, radius, phase, w, h, stretch_x=1.18)

    # 4) Flying embers & sparks around scorched target(s)
    for idx, (ex, ey_off, cnt, spx, spy) in enumerate(ember_groups):
        draw_embers(px, ex, cy_base + ey_off, cnt, phase, spx, spy, w, h, seed_off=idx * 7)

    native = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    for (x, y), c in px.items():
        native.putpixel((x, y), c + (255,))
    return native, native.resize((w * SCALE, h * SCALE), Image.Resampling.NEAREST)


def build_single_frames():
    """Single-target flamethrower (native 64x24 -> 512x192 per frame, inlet=3, target=54)."""
    w, h, inlet, outlet = 64, 24, 3, 54
    specs = [
        # f0: high-pressure burst from muzzle
        dict(head=19, tail=inlet, blooms=[], phase=0.0, embers=[]),
        # f1: stream shoots rapidly toward target
        dict(head=41, tail=inlet, blooms=[], phase=0.28, embers=[(38, 0, 3, 5, 5)]),
        # f2: connects with target -> fiery impact bloom!
        dict(head=56, tail=inlet, blooms=[(54, 6.4)], phase=0.56, embers=[(54, 0, 4, 8, 8)]),
        # f3: peak inferno roar on target
        dict(head=57, tail=inlet, blooms=[(54, 7.8)], phase=0.84, embers=[(54, 0, 6, 9, 9)]),
        # f4: nozzle shuts off, tail detaches while bloom peaks
        dict(head=56, tail=25,    blooms=[(54, 7.0)], phase=1.12, embers=[(48, 0, 6, 12, 9)]),
        # f5: lingering flame embers fade around target
        dict(head=52, tail=43,    blooms=[(54, 3.8)], phase=1.40, embers=[(53, 0, 10, 10, 9)]),
    ]
    return [render_stream_frame(w, h, inlet, outlet, s['head'], s['tail'], s['blooms'], s['phase'], s['embers'], False) for s in specs]


def build_pierce_frames():
    """Piercing long flamethrower (native 112x28 -> 896x224 per frame, inlet=3, front=52, rear=98)."""
    w, h, inlet, front_x, rear_x = 112, 28, 3, 52, 98
    specs = [
        # f0: intense pressurized ignition jet from muzzle
        dict(head=28,  tail=inlet, blooms=[], phase=0.0, embers=[]),
        # f1: blasts through front-row target (x=52) & surges toward rear row!
        dict(head=74,  tail=inlet, blooms=[(front_x, 6.2)], phase=0.28, embers=[(front_x, 0, 4, 8, 8)]),
        # f2: FULL PIERCING STREAM! Engulfs both front (x=52) & rear (x=98) targets!
        dict(head=101, tail=inlet, blooms=[(front_x, 7.2), (rear_x, 7.6)], phase=0.56, embers=[(front_x, 0, 4, 9, 9), (rear_x, 0, 5, 10, 10)]),
        # f3: PEAK DOUBLE-TARGET INFERNO! Maximum turbulence & twin blooms!
        dict(head=102, tail=inlet, blooms=[(front_x, 7.8), (rear_x, 9.0)], phase=0.84, embers=[(front_x, 0, 6, 10, 10), (rear_x, 0, 7, 11, 10)]),
        # f4: nozzle shuts off, tail detaches past front row while rear inferno peaks!
        dict(head=101, tail=36,    blooms=[(front_x, 5.2), (rear_x, 8.2)], phase=1.12, embers=[(front_x, 0, 6, 11, 10), (rear_x, 0, 8, 12, 11)]),
        # f5: lingering flame curls & hot embers fade around both front & rear targets!
        dict(head=96,  tail=80,    blooms=[(front_x, 2.8), (rear_x, 4.4)], phase=1.40, embers=[(front_x, 0, 7, 10, 9), (rear_x, 0, 10, 12, 11)]),
    ]
    return [render_stream_frame(w, h, inlet, rear_x, s['head'], s['tail'], s['blooms'], s['phase'], s['embers'], True) for s in specs]


def save_sheet(frames_big, path):
    cw, ch = frames_big[0].size
    sheet = Image.new('RGBA', (cw * len(frames_big), ch), (0, 0, 0, 0))
    for i, fr in enumerate(frames_big):
        sheet.alpha_composite(fr, (i * cw, 0))
    sheet.save(path)
    print('wrote', path, sheet.size)
    return sheet


def verify_sheet(path, cw, ch):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    assert h == ch and w == cw * FRAMES
    alpha = arr[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    colors = {tuple(c) for c in np.unique(arr[..., :3][alpha > 0], axis=0).tolist()}
    off = colors - PALETTE_SET
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad8 = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    border = 0
    for fi in range(FRAMES):
        cell = arr[:, fi * cw:(fi + 1) * cw, :]
        ys, xs = np.where(cell[..., 3] > 0)
        if len(xs) and (xs.min() == 0 or xs.max() == cw - 1 or ys.min() == 0 or ys.max() == ch - 1):
            border += 1
    ok = (partial == 0 and not off and bad8 == 0 and border == 0)
    print(f"[{'PASS' if ok else 'FAIL'}] {os.path.basename(path)} ({FRAMES}f, {w}x{h}, cell={cw}x{ch}) colors={len(colors)} off={len(off)} partial={partial} bad8={bad8} border={border}")
    return ok


def build_battle_mockups(dst_dir, single_big, pierce_big):
    """Build realistic battle-scene mockups & GIFs showing FlameOptimus firing BOTH modes!"""
    attacker_p = os.path.join(ROOT, 'TempBuild', 'FlameOptimusPixel', 'Attack.png')
    front_p = os.path.join(ROOT, 'Assets', 'Unit', 'Shieldbearer', 'Idle.png')
    rear_p = os.path.join(ROOT, 'Assets', 'Unit', 'Goblin', 'Idle.png')

    atk_sheet = Image.open(attacker_p).convert('RGBA') if os.path.exists(attacker_p) else None
    front_im = Image.open(front_p).convert('RGBA').crop((0, 0, 512, 512)) if os.path.exists(front_p) else None
    rear_im = Image.open(rear_p).convert('RGBA').crop((0, 0, 512, 512)) if os.path.exists(rear_p) else None

    # Helper to draw one battle mockup panel at 0.36x unit scale
    def compose_panel(pw, ph, mode, fi):
        bg = Image.new('RGBA', (pw, ph), (36, 42, 56, 255))
        draw = ImageDraw.Draw(bg)
        ground_y = ph - 16
        draw.line([(0, ground_y), (pw - 1, ground_y)], fill=(100, 195, 110, 140))

        u_sz = 144  # 512 -> 144 (ground line inside 144px is at 144 * 496/512 = 139.5)
        u_y = ground_y - int(round(u_sz * 496 / 512.0))

        # Place FlameOptimus on the left (using Attack[2] firing pose on f0..f3, Attack[3] on f4..f5)
        if atk_sheet is not None:
            af_idx = 2 if fi <= 3 else 3
            af = atk_sheet.crop((af_idx * 512, 0, (af_idx + 1) * 512, 512)).resize((u_sz, u_sz), Image.Resampling.NEAREST)
            bg.alpha_composite(af, (8, u_y))

        # Place target(s) on the right (flipped horizontally to face left toward attacker!)
        front_x = 185
        rear_x = 320
        if front_im is not None:
            f_rs = front_im.transpose(Image.Transpose.FLIP_LEFT_RIGHT).resize((u_sz, u_sz), Image.Resampling.NEAREST)
            bg.alpha_composite(f_rs, (front_x, u_y))
        if mode == 'pierce' and rear_im is not None:
            r_rs = rear_im.transpose(Image.Transpose.FLIP_LEFT_RIGHT).resize((u_sz, u_sz), Image.Resampling.NEAREST)
            bg.alpha_composite(r_rs, (rear_x, u_y))

        # Overlay the flamethrower VFX anchored from FlameOptimus's horizontal muzzle!
        muzzle_x = 104
        muzzle_y = ground_y - 26
        if mode == 'single':
            vfx = single_big[fi]
            vw = 196
            vh = int(round(vw * vfx.height / vfx.width))
            v_rs = vfx.resize((vw, vh), Image.Resampling.NEAREST)
            bg.alpha_composite(v_rs, (muzzle_x - int(vw * 3 / 64.0), muzzle_y - vh // 2))
        else:
            vfx = pierce_big[fi]
            vw = 336
            vh = int(round(vw * vfx.height / vfx.width))
            v_rs = vfx.resize((vw, vh), Image.Resampling.NEAREST)
            bg.alpha_composite(v_rs, (muzzle_x - int(vw * 3 / 112.0), muzzle_y - vh // 2))
        return bg

    # Preview 1: Piercing Long Flamethrower (2x3 grid of 6 frames, 460x170 each)
    pw_p, ph_p = 460, 170
    pad, header = 10, 30
    cols, rows = 3, 2
    img_p = Image.new('RGBA', (pad + cols * (pw_p + pad), header + rows * (ph_p + 20 + pad) + pad), (22, 26, 36, 255))
    dp = ImageDraw.Draw(img_p)
    dp.text((10, 8), '1. Piercing Long Flamethrower VFX (Front + Rear Targets, 6 frames, 896x224 cell, ENDESGA 64)', fill=(255, 210, 125, 255))
    for i in range(FRAMES):
        r, c = divmod(i, cols)
        cx = pad + c * (pw_p + pad)
        cy = header + r * (ph_p + 20 + pad)
        dp.text((cx + 4, cy), f'Pierce f{i}', fill=(255, 225, 165, 255))
        img_p.paste(compose_panel(pw_p, ph_p, 'pierce', i), (cx, cy + 18))
    p_path = os.path.join(dst_dir, 'preview_pierce.png')
    img_p.save(p_path)
    print('wrote', p_path)

    # Preview 2: Single-Target Flamethrower (2x3 grid of 6 frames, 340x170 each)
    pw_s, ph_s = 340, 170
    img_s = Image.new('RGBA', (pad + cols * (pw_s + pad), header + rows * (ph_s + 20 + pad) + pad), (22, 26, 36, 255))
    ds = ImageDraw.Draw(img_s)
    ds.text((10, 8), '2. Single-Target Flamethrower VFX (Front OR Rear Only, 6 frames, 512x192 cell, ENDESGA 64)', fill=(255, 210, 125, 255))
    for i in range(FRAMES):
        r, c = divmod(i, cols)
        cx = pad + c * (pw_s + pad)
        cy = header + r * (ph_s + 20 + pad)
        ds.text((cx + 4, cy), f'Single f{i}', fill=(255, 225, 165, 255))
        img_s.paste(compose_panel(pw_s, ph_s, 'single', i), (cx, cy + 18))
    s_path = os.path.join(dst_dir, 'preview_single.png')
    img_s.save(s_path)
    print('wrote', s_path)

    # Animated GIFs for both modes!
    for mode, pw, ph, fname in (
        ('pierce', 460, 170, 'flame_optimus_pierce.gif'),
        ('single', 340, 170, 'flame_optimus_single.gif'),
    ):
        gframes = [compose_panel(pw, ph, mode, i).convert('P', palette=Image.Palette.ADAPTIVE, colors=64) for i in range(FRAMES)]
        # Add 2 idle-pause frames so the firing burst loops crisply
        gpath = os.path.join(dst_dir, fname)
        gframes[0].save(gpath, save_all=True, append_images=gframes[1:] + [gframes[-1]], duration=85, loop=0, disposal=2)
        print('wrote', gpath)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    single_pairs = build_single_frames()
    pierce_pairs = build_pierce_frames()

    single_big = [b for _, b in single_pairs]
    pierce_big = [b for _, b in pierce_pairs]

    single_path = os.path.join(dst_dir, 'FlameOptimusSingleVfx.png')
    pierce_path = os.path.join(dst_dir, 'FlameOptimusPierceVfx.png')
    save_sheet(single_big, single_path)
    save_sheet(pierce_big, pierce_path)

    build_battle_mockups(dst_dir, single_big, pierce_big)

    ok1 = verify_sheet(single_path, 512, 192)
    ok2 = verify_sheet(pierce_path, 896, 224)
    if not (ok1 and ok2):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
