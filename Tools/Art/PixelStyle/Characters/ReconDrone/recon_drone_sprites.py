#!/usr/bin/env python3
"""과학문명 정찰 드론(Recon Drone) Idle 애니메이션 스프라이트 생성기.

디자인 핵심:
- A-111 / R-320과 동일한 과학문명 12px SD 치비 픽셀 밀도 x 120% 확대 (512x512 셀)
- 공중 부양(호버링) 쿼드콥터 정찰 드론:
  1) 본체: 매끈한 펄-화이트/실버 유선형 드론 동체 + 다크 매트 블랙 하부 코어
  2) 전면 정찰 카메라(광학 렌즈): 옵시디언 블랙 전면 렌즈 하우징 + 4단계로 빛나며 스캔하는 아이스-시안(#94fdff/#0cf1ff/#0098dc) 정찰 눈
  3) 상단 로터(프로펠러): 좌·우 로터 암 위의 고속 회전 프로펠러 블레이드(4컷 회전 연출)
  4) 정찰 안테나 & 하부 짐벌 카메라: 뒤쪽 소형 통신 안테나(점멸 LED) + 아래쪽 소형 관측 짐벌
  5) 호버링: 바닥 기준선(y=496) 위 공중에 떠서 1아트픽셀씩 부드럽게 상하 부유
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000), 알파 0/255 전용

사용:
  py Tools/Art/PixelStyle/Characters/ReconDrone/recon_drone_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/ReconDronePixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'ReconDronePixel')

S = 12
CELL = 512
SCALE_PCT = 1.20
GROUND_Y = 496

# Strictly ENDESGA 64 + #000000 outline (Science Civilization white/black/cyan recon palette)
PAL = {
    'K': '#000000',  # pure black 1px outline & mechanical crevice
    'W': '#ffffff',  # glossy white armor highlight / rotor glint / lens specular
    'S': '#c7cfdd',  # sleek pearl-white drone chassis / rotor blur
    'L': '#92a1b9',  # cool light silver-gray curved hull shade
    'M': '#657392',  # metallic slate-steel trim / rotor shaft
    'v': '#131313',  # deepest obsidian optical lens housing
    'z': '#1b1b1b',  # matte black mechanical core / rotor hub / gimbal
    'd': '#272727',  # dark charcoal actuator detail
    'g': '#3d3d3d',  # dark gray vent / shadow seam
    # Recon optical scanner & telemetry LED (ice-cyan / emerald-cyan)
    'I': '#94fdff',  # bright ice-cyan lens core / telemetry flash
    'C': '#0cf1ff',  # vivid electric-cyan recon eye
    'c': '#0098dc',  # deep cyan optical ring
    'b': '#0069aa',  # dark arctic blue lens depth
    # Subtle rear telemetry beacon accent
    'R': '#ea323c',  # tiny crimson recon beacon blink
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def build_idle_grid(bob_down=False, rotor_phase=0, scan_phase=0):
    """Build 20x15 art-pixel grid for Recon Drone Idle (hovering above ground).

    - Width: 20 cols (0..19), centered at col 9.5
    - Height: 15 rows (0..14), bob_down shifts drone down 1 art-px inside the 15-row grid
    """
    # Rotor blade patterns (4-phase crisp pixel spinning animation!)
    # Left rotor hub at col 3, Right rotor hub at col 16
    rotors_left = [
        "WSWWSW",  # 0: wide horizontal spin
        ".LWWL.",  # 1: narrow fast cross
        "WWSWSW",  # 2: wide reverse glint
        "..SS..",  # 3: edge-on flash
    ]
    rotors_right = [
        "WWSWSW",  # 0: wide horizontal spin (slightly offset from left)
        "..SS..",  # 1: edge-on flash
        "WSWWSW",  # 2: wide reverse glint
        ".LWWL.",  # 3: narrow fast cross
    ]
    rl = rotors_left[rotor_phase % 4]
    rr = rotors_right[rotor_phase % 4]

    # Optical recon eye scan animation (front-right circular visor lens!)
    # 4 phases: bright center -> scan slightly up-right -> peak cyan pulse -> calm
    if scan_phase == 0:
        eye_top = "vCc"
        eye_mid = "CIW"
        eye_bot = "vcC"
        ant_led = 'C'
    elif scan_phase == 1:
        eye_top = "vCI"
        eye_mid = "CIW"
        eye_bot = "vbc"
        ant_led = 'I'
    elif scan_phase == 2:
        eye_top = "vIc"
        eye_mid = "IWW"
        eye_bot = "vCI"
        ant_led = 'R'
    else:
        eye_top = "vbc"
        eye_mid = "cCI"
        eye_bot = "vbv"
        ant_led = 'C'

    # 12-row drone sprite (rows 0..11) + 1px hover bob padding
    drone = [
        f"......K{ant_led}K...........",  # row 0: rear telemetry antenna tip (blinking LED)
        f"{rl}KzK...{rr}..",            # row 1: spinning left & right rotor blades + antenna mast
        "KKzKKKKzKKKKKKzKK...",        # row 2: rotor hubs + top outline
        ".KMK.KLSWWWWK.KMK...",        # row 3: rotor mounts + sleek curved white top shell
        ".KKKKSWSSWWWSKKKK...",        # row 4: rotor arms + upper hull
        "..KdzLSWvvvvvSKdK...",        # row 5: dark arm struts + front obsidian visor top
        "...KKLSL" + eye_top + "vvWK...",  # row 6: hull mid + recon optical lens upper
        "....KMLv" + eye_mid + "vvWK...",  # row 7: hull lower + recon optical lens center (glowing!)
        "....Kdzv" + eye_bot + "vvSK...",  # row 8: dark underbelly + recon optical lens lower
        ".....KKzggggzKK.....",        # row 9: matte-black mechanical underbelly core
        ".......KKdKzK.......",        # row 10: compact under-slung micro camera gimbal
        ".........KKK........",        # row 11: gimbal bottom outline
    ]

    W = 20
    pad_row = "." * W
    if not bob_down:
        rows = [pad_row] + drone + [pad_row, pad_row]
    else:
        rows = [pad_row, pad_row] + drone + [pad_row]

    return [list(r.ljust(W, '.'))[:W] for r in rows]


def render_grid_to_cell(grid):
    """Render at S=12 and scale uniformly by 1.20x, hovering cleanly above GROUND_Y (496)."""
    H = len(grid)
    W = len(grid[0])

    raw = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
    px = raw.load()
    rgba_map = {k: hex_rgba(v) for k, v in PAL.items()}
    for ry in range(H):
        for rx in range(W):
            ch = grid[ry][rx]
            if ch == '.':
                continue
            col = rgba_map[ch]
            x0, y0 = rx * S, ry * S
            for dy in range(S):
                for dx in range(S):
                    px[x0 + dx, y0 + dy] = col

    sw = int(round(raw.width * SCALE_PCT))
    sh = int(round(raw.height * SCALE_PCT))
    scaled = raw.resize((sw, sh), Image.Resampling.NEAREST)

    # Center horizontally around body center (col 9.0 -> x=256), hovering ~96px above ground line y=496!
    center_x = int(round(9.0 * S * SCALE_PCT))
    dst_x = 256 - center_x
    hover_clearance = 76  # clean mid-air hover height matching flying units
    dst_y = (GROUND_Y - hover_clearance) - sh

    cell = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    cell.alpha_composite(scaled, (dst_x, dst_y))
    return cell


def build_idle_frames():
    specs = [
        dict(bob_down=False, rotor_phase=0, scan_phase=0),
        dict(bob_down=False, rotor_phase=1, scan_phase=1),
        dict(bob_down=True,  rotor_phase=2, scan_phase=2),
        dict(bob_down=True,  rotor_phase=3, scan_phase=3),
    ]
    return [render_grid_to_cell(build_idle_grid(**sp)) for sp in specs]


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
    ymaxs, heights, widths = [], [], []
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        ymaxs.append(int(ys.max()) + 1)
        heights.append(int(ys.max() - ys.min() + 1))
        widths.append(int(xs.max() - xs.min() + 1))
        if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
            border += 1
    status = 'PASS' if (partial == 0 and not off and border == 0) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} heights={heights} widths={widths} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def build_previews(dst_dir, frames):
    pad = 12
    tile = 210
    header = 34

    comp_items = [(f'ReconDrone[{i}]', fr) for i, fr in enumerate(frames)]
    for label, rel in [('A-111 (Ref)', 'A-111/Idle.png'), ('R-320 (Ref)', 'R-320/Idle.png')]:
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            comp_items.append((label, im.crop((0, 0, CELL, CELL))))

    cw = pad + len(comp_items) * (tile + pad)
    ch = header + tile + 24 + pad
    prev = Image.new('RGBA', (cw, ch), (24, 30, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'Recon Drone Idle (4f, 512x512, 120% scale, Hovering) vs A-111 / R-320', fill=(150, 245, 255, 255))
    for i, (name, fr) in enumerate(comp_items):
        cx = pad + i * (tile + pad)
        is_new = i < 4
        draw.text((cx + 4, header), name, fill=(140, 245, 255, 255) if is_new else (210, 220, 238, 255))
        bg = Image.new('RGBA', (tile, tile), (40, 50, 66, 255) if is_new else (50, 50, 64, 255))
        crop = fr.crop((56, 152, 456, 512))  # 400x360
        cr = crop.resize((tile, int(tile * 360 / 400)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((GROUND_Y - 152) * cr.height / 360)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 170))
        prev.paste(bg, (cx, header + 18))

    prev_path = os.path.join(dst_dir, 'recon_drone_idle_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (40, 50, 66, 255))
        crop = fr.crop((56, 152, 456, 512))
        cr = crop.resize((256, int(256 * 360 / 400)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - cr.height))
        by = 256 - cr.height + int((GROUND_Y - 152) * cr.height / 360)
        ImageDraw.Draw(bg).line([(0, by), (255, by)], fill=(120, 220, 120, 110))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'recon_drone_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=115, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = build_idle_frames()
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    build_previews(dst_dir, frames)
    if not verify_sheet(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
