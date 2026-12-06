#!/usr/bin/env python3
"""백마(White Horse) Run / Idle / Death 스프라이트에 주황색 뿔만 달아 유니콘으로 변환하는 스크립트.

규칙:
- 사용자가 제공한 백마 3종 시트(Idle 4컷, Run 6컷, Death 7컷)의 기존 픽셀을 그대로 보존한다.
- 각 컷을 표준 512x512 셀로 최근접(NEAREST) 복원한 뒤, 백마의 픽셀 크기(12px)와 동일한 도트 크기 및
  1px 순수 검정(#000000) 외곽선으로 이마 위치에 주황색 뿔(#ffa214, #ed7614, #c64524)만 자연스럽게 부착한다.
- Death 마지막 흰색 섬광 컷(f5, f6)에는 같은 위치의 뿔을 순백(#ffffff)으로 맞춰 일체감을 유지한다.
- 출력 폴더: TempBuild/UnicornHorsePixel (Assets/는 수정하지 않음).
"""
import os
import sys
import shutil
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'UnicornHorsePixel')
SRC_DIR = os.path.join(HERE, 'WhiteHorseSource')

CELL = 512
P = 12  # exact art-pixel block size in 512x512 matching the uploaded white horse sheets

# ENDESGA 64 Orange horn colors + Blue-Cyan horn-energy glow (Attack) + pure black outline + white flash
C_K = (0, 0, 0, 255)
C_O = (255, 162, 20, 255)   # #ffa214 bright amber-orange
C_E = (237, 118, 20, 255)   # #ed7614 vivid orange
C_R = (198, 69, 36, 255)    # #c64524 deep burnt-orange shade
C_W = (255, 255, 255, 255)  # #ffffff
C_I = (148, 253, 255, 255)  # #94fdff ice-cyan horn glow
C_C = (12, 241, 255, 255)   # #0cf1ff electric sky-blue horn energy
C_A = (0, 152, 220, 255)    # #0098dc azure blue outer energy


def shift_cell(cell_arr, dx_px, dy_px):
    out = np.zeros_like(cell_arr)
    h, w = cell_arr.shape[:2]
    src_x0 = max(0, -dx_px); src_x1 = min(w, w - dx_px)
    src_y0 = max(0, -dy_px); src_y1 = min(h, h - dy_px)
    dst_x0 = max(0, dx_px);  dst_x1 = dst_x0 + (src_x1 - src_x0)
    dst_y0 = max(0, dy_px);  dst_y1 = dst_y0 + (src_y1 - src_y0)
    if src_x1 > src_x0 and src_y1 > src_y0:
        out[dst_y0:dst_y1, dst_x0:dst_x1] = cell_arr[src_y0:src_y1, src_x0:src_x1]
    return out


def draw_glow_horn_on_cell(cell_arr, root_x, root_y, mode='charge1'):
    """Draw blue-cyan glowing horn for Attack frames (charge1, charge2, thrust1, thrust2, recover)."""
    out = cell_arr.copy()

    def fill_block(dx, dy, col, only_transparent=False):
        x0 = int(round(root_x + dx * P))
        y0 = int(round(root_y + dy * P))
        x1 = min(CELL, x0 + P)
        y1 = min(CELL, y0 + P)
        x0 = max(0, x0)
        y0 = max(0, y0)
        if x1 <= x0 or y1 <= y0:
            return
        if only_transparent:
            region = out[y0:y1, x0:x1]
            mask = region[..., 3] == 0
            region[mask] = col
            out[y0:y1, x0:x1] = region
        else:
            out[y0:y1, x0:x1] = col

    if mode in ('charge1', 'charge2', 'recover'):
        # Diagonal up-right horn glowing with blue-cyan energy
        if mode == 'charge1':
            body = [
                (0, 0, C_O), (1, 0, C_R),
                (1, -1, C_C), (2, -1, C_O),
                (2, -2, C_I), (3, -2, C_C),
                (3, -3, C_I),
                (4, -4, C_W),
                (5, -5, C_I),
            ]
        elif mode == 'charge2':
            body = [
                (0, 0, C_C), (1, 0, C_A),
                (1, -1, C_I), (2, -1, C_C),
                (2, -2, C_W), (3, -2, C_I),
                (3, -3, C_W),
                (4, -4, C_W),
                (5, -5, C_W),
            ]
        else:  # recover
            body = [
                (0, 0, C_O), (1, 0, C_R),
                (1, -1, C_E), (2, -1, C_R),
                (2, -2, C_O), (3, -2, C_E),
                (3, -3, C_O),
                (4, -4, C_I),
                (5, -5, C_C),
            ]
        body_set = {(dx, dy) for dx, dy, _ in body}
        outline_set = set()
        for dx, dy in body_set:
            for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nb = (dx + ox, dy + oy)
                if nb not in body_set:
                    outline_set.add(nb)
        # Black outline on recover/charge1, glowing cyan aura on charge2!
        outline_col = C_C if mode == 'charge2' else C_K
        for dx, dy in outline_set:
            fill_block(dx, dy, outline_col, only_transparent=True)
        for dx, dy, col in body:
            fill_block(dx, dy, col, only_transparent=False)
        if mode == 'charge1':
            # Subtle cyan charge sparks around tip
            fill_block(6, -5, C_C, only_transparent=True)
            fill_block(5, -6, C_I, only_transparent=True)
        elif mode == 'charge2':
            # Bright charge star-flare at tip (ready to fire Horn Pierce VFX!)
            for dx, dy, col in [(6, -5, C_I), (7, -5, C_C), (5, -6, C_I), (5, -7, C_C), (6, -6, C_W), (4, -6, C_A), (6, -4, C_A)]:
                fill_block(dx, dy, col, only_transparent=True)
        return out

    # HORIZONTAL PIERCING THRUST (mode == 'thrust1' or 'thrust2') — aligns straight with UnicornHornPierceVfx!
    horn_len = 7 if mode == 'thrust1' else 6
    # Base ring flare at forehead
    for dy in (-2, -1, 1, 2):
        fill_block(0, dy, C_C if abs(dy) == 1 else C_A, only_transparent=True)
    # Horizontal blazing spiraled blue-cyan horn lance pointing straight right
    for k in range(horn_len):
        fill_block(k, 0, C_W if (k % 2 == 0 or k >= horn_len - 2) else C_I, only_transparent=False)
        if k < horn_len - 2:
            fill_block(k, -1, C_I if k < 3 else C_C, only_transparent=False)
            fill_block(k, 1, C_C if k < 4 else C_A, only_transparent=False)
        elif k == horn_len - 2:
            fill_block(k, -1, C_C, only_transparent=False)
        # Trailing blue energy wisps
        if mode == 'thrust1' and k in (2, 4, 6):
            fill_block(k, -2, C_A, only_transparent=True)
            fill_block(k, 2, C_A, only_transparent=True)
    if mode == 'thrust1':
        fill_block(horn_len, 0, C_I, only_transparent=True)
    return out


def build_attack_frames():
    """5-frame Attack using the white horse's own paid-pack poses:
    f0: Idle[1] slight coil + horn starts glowing blue
    f1: Death[0] rearing coil + peak blazing blue horn charge (2-frame windup matches UnicornHornVfx!)
    f2: Run[0] full forward lunge + horizontal blazing blue horn thrust (VFX fires here!)
    f3: Run[1] lunge follow-through hold + horizontal horn energy trail
    f4: Idle[3] smooth recovery + fading cyan tip glint
    """
    def load_frame(name, nf, fi):
        im = Image.open(os.path.join(SRC_DIR, f'{name}.png')).convert('RGBA')
        arr = np.array(im)
        cw = arr.shape[1] / float(nf)
        x0, x1 = int(round(fi * cw)), int(round((fi + 1) * cw))
        return np.array(Image.fromarray(arr[:, x0:x1, :]).resize((CELL, CELL), Image.Resampling.NEAREST))

    # f0: Idle[1] shifted -12px (slight pullback), horn charging
    f0 = shift_cell(load_frame('Idle', 4, 1), -12, 0)
    f0 = draw_glow_horn_on_cell(f0, 376 - 12, 232, mode='charge1')

    # f1: Death[0] (rearing forelegs!) shifted -12px, peak blue-white horn charge
    f1 = shift_cell(load_frame('Death', 7, 0), -12, 0)
    f1 = draw_glow_horn_on_cell(f1, 364 - 12, 218, mode='charge2')

    # f2: Run[0] (full forward lunge!) at x+0px so blazing horizontal horn stays 100% inside 512px cell (border=0)!
    f2 = load_frame('Run', 6, 0)
    f2 = draw_glow_horn_on_cell(f2, 410, 290, mode='thrust1')

    # f3: Run[1] (lunge hold) at x+0px, horizontal blue horn follow-through
    f3 = load_frame('Run', 6, 1)
    f3 = draw_glow_horn_on_cell(f3, 400, 290, mode='thrust2')

    # f4: Idle[3] shifted +6px, smooth recovery with faint cyan tip shimmer
    f4 = shift_cell(load_frame('Idle', 4, 3), 6, 0)
    f4 = draw_glow_horn_on_cell(f4, 376 + 6, 244, mode='recover')

    return [Image.fromarray(f, 'RGBA') for f in (f0, f1, f2, f3, f4)]


def draw_horn_on_cell(cell_arr, root_x, root_y, fallen=False, white_flash=False):
    """Draw a crisp 12px-block orange unicorn horn with 1-block black outline at (root_x, root_y)."""
    out = cell_arr.copy()

    # Relative art-pixel coordinates (dx, dy) from forehead root
    if not fallen:
        # Proud diagonal up-right horn (~45 deg, 6 art-px long, 2px base tapering to 1px tip)
        body = [
            (0, 0, C_O), (1, 0, C_R),
            (1, -1, C_E), (2, -1, C_R),
            (2, -2, C_O), (3, -2, C_E),
            (3, -3, C_E),
            (4, -4, C_O),
            (5, -5, C_O),
        ]
    else:
        # Fallen horse lying flat: horn angles gently forward-right (~25 deg)
        body = [
            (0, 0, C_O), (0, 1, C_R),
            (1, 0, C_E), (1, 1, C_R),
            (2, -1, C_O), (2, 0, C_E),
            (3, -1, C_E),
            (4, -2, C_O),
            (5, -2, C_O),
        ]

    body_set = {(dx, dy) for dx, dy, _ in body}

    # Compute 4-connected 1-art-px outline cells around the horn
    outline_set = set()
    for dx, dy in body_set:
        for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            nb = (dx + ox, dy + oy)
            if nb not in body_set:
                outline_set.add(nb)

    def fill_block(dx, dy, col, only_transparent=False):
        x0 = int(round(root_x + dx * P))
        y0 = int(round(root_y + dy * P))
        x1 = min(CELL, x0 + P)
        y1 = min(CELL, y0 + P)
        x0 = max(0, x0)
        y0 = max(0, y0)
        if x1 <= x0 or y1 <= y0:
            return
        if only_transparent:
            region = out[y0:y1, x0:x1]
            mask = region[..., 3] == 0
            region[mask] = col
            out[y0:y1, x0:x1] = region
        else:
            out[y0:y1, x0:x1] = col

    # 1) Draw black outline first (only onto transparent background or non-white-flash)
    if not white_flash:
        for dx, dy in outline_set:
            # Avoid stomping inside the horse's face at root (-1,0)/(0,1); only draw outline on transparent space
            fill_block(dx, dy, C_K, only_transparent=True)
    # 2) Draw orange horn body (or pure white on Death white-flash frames)
    for dx, dy, col in body:
        fill_block(dx, dy, C_W if white_flash else col, only_transparent=False)

    return out


def process_sheet(src_path, nf, anchors):
    """Split uploaded sheet into nf frames, scale each to 512x512 NEAREST, and attach orange horn."""
    im = Image.open(src_path).convert('RGBA')
    arr = np.array(im)
    H, W = arr.shape[:2]
    cw = W / float(nf)
    frames = []
    for fi in range(nf):
        x0 = int(round(fi * cw))
        x1 = int(round((fi + 1) * cw))
        cell = Image.fromarray(arr[:, x0:x1, :]).resize((CELL, CELL), Image.Resampling.NEAREST)
        c_arr = np.array(cell)
        rx, ry, fallen, wflash = anchors[fi]
        c_arr = draw_horn_on_cell(c_arr, rx, ry, fallen=fallen, white_flash=wflash)
        frames.append(Image.fromarray(c_arr, 'RGBA'))
    return frames


def save_sheet(path, frames):
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    sheet.save(path)
    print('wrote', path, sheet.size)


def save_previews(dst_dir, motions):
    pad = 8
    tile = 160
    header = 32
    max_cols = max(len(frs) for _, frs in motions)
    cw = pad + max_cols * (tile + pad) + 74
    ch = header + len(motions) * (tile + 22 + pad) + pad
    prev = Image.new('RGBA', (cw, ch), (22, 26, 38, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 8), 'White Horse -> Unicorn (Orange Horn Added Only: Idle 4f, Run 6f, Death 7f, 512x512/cell)', fill=(255, 200, 120, 255))

    for row, (name, frs) in enumerate(motions):
        ry = header + row * (tile + 22 + pad)
        draw.text((12, ry + tile // 2), name, fill=(255, 210, 130, 255))
        for col, fr in enumerate(frs):
            cx = 76 + col * (tile + pad)
            draw.text((cx + 4, ry), f'{name}[{col}]', fill=(210, 225, 242, 255))
            bg = Image.new('RGBA', (tile, tile), (36, 40, 56, 255))
            crop = fr.crop((48, 96, 496, 512))  # 448x416
            cr = crop.resize((tile, int(tile * 416 / 448)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            prev.paste(bg, (cx, ry + 16))

        gif_frames = []
        for fr in frs:
            bg = Image.new('RGBA', (256, 256), (36, 40, 56, 255))
            crop = fr.crop((48, 96, 496, 512))
            cr = crop.resize((256, int(256 * 416 / 448)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - cr.height))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        dur = 110 if name == 'Run' else 150
        gif_path = os.path.join(dst_dir, f'unicorn_horse_{name}.gif')
        gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=dur, loop=0, disposal=2)
        print('wrote', gif_path)

    prev_path = os.path.join(dst_dir, 'unicorn_horse_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)

    # Exact forehead anchor (root_x, root_y, fallen, white_flash) measured from each frame's ear/pink-snout
    idle_anchors = [
        (376, 244, False, False),  # f0: ear_top=(357,208)
        (376, 232, False, False),  # f1: ear_top=(357,196)
        (376, 232, False, False),  # f2: ear_top=(357,196)
        (376, 244, False, False),  # f3: ear_top=(357,208)
    ]
    run_anchors = [
        (410, 266, False, False),  # f0: ear_top=(393,229)
        (400, 266, False, False),  # f1: ear_top=(382,229)
        (386, 266, False, False),  # f2: ear_top=(369,229)
        (374, 242, False, False),  # f3: ear_top=(357,205)
        (374, 242, False, False),  # f4: ear_top=(357,205)
        (386, 254, False, False),  # f5: ear_top=(369,217)
    ]
    death_anchors = [
        (364, 218, False, False),  # f0: ear_top=(345,182)
        (350, 218, False, False),  # f1: ear_top=(332,182)
        (374, 268, False, False),  # f2: ear_top=(353,231)
        (426, 412, True,  False),  # f3: fallen pink=(434,467)
        (416, 408, True,  False),  # f4: fallen pink=(423,462)
        (416, 408, True,  True),   # f5: white flash fallen
        (416, 408, True,  True),   # f6: white flash fallen
    ]

    idle_f  = process_sheet(os.path.join(SRC_DIR, 'Idle.png'),  4, idle_anchors)
    run_f   = process_sheet(os.path.join(SRC_DIR, 'Run.png'),   6, run_anchors)
    death_f = process_sheet(os.path.join(SRC_DIR, 'Death.png'), 7, death_anchors)
    atk_f   = build_attack_frames()

    save_sheet(os.path.join(dst_dir, 'Idle.png'),   idle_f)
    save_sheet(os.path.join(dst_dir, 'Run.png'),    run_f)
    save_sheet(os.path.join(dst_dir, 'Death.png'),  death_f)
    save_sheet(os.path.join(dst_dir, 'Attack.png'), atk_f)
    save_previews(dst_dir, [('Idle', idle_f), ('Run', run_f), ('Attack', atk_f), ('Death', death_f)])


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
