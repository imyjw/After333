#!/usr/bin/env python3
"""과학문명 기가 팩토리(GigaFactory) 건물 Idle 4컷 애니메이션 스프라이트 생성기 (아이소메트릭 업그레이드판).

디자인 핵심:
- 사용자 제공 투명 아이소메트릭 도트 원화(giga_factory_source.png, 네이티브 90x66 픽셀)를
  1:1 네이티브 픽셀 격자로 추출해 ENDESGA 64 + #000000 팔레트(<=24색, 0/255 알파)로 정리.
- 128x128 네이티브 격자 -> 4배 최근접 확대 512x512 셀 (4컷 = 2048x512), 바닥 여백 16px(y_max=496), border=0.
  (90x66 원화의 1px 검정 외곽선·체크 태양광 지붕·하단 파이프 LED·메가팩 번개 디테일을 손실 없이 유지하기 위해 4배 격자 사용)
- 4컷 Idle 움직임:
  1) 상단 쌍둥이 굴뚝 연기: 4컷 동안 위-오른쪽으로 피어오르는 은빛/청회색 도트 연기
  2) 지붕 노란 안전 경광등 2곳: 4컷 점멸 + 피크 컷 반짝임
  3) 태양광 패널 지붕: 대각선 광택 웨이브가 천천히 지나감
  4) 전면 황금 번개 전력 디스플레이: 4단계 발광 맥동
  5) 좌측 붉은 로봇 조립팔 & 시안 유리 베이: 로봇팔 관절 하이라이트/동작 + 베이 내부 용접 스파크 & 시안 에너지 펄스
  6) 우측 메가팩 배터리 2기 시안 번개 아이콘: 교차/동기 충전 발광 맥동
  7) 하단 3개 배관/컨베이어 상태 LED: 4컷 교차 점멸

사용:
  py Tools/Art/PixelStyle/Buildings/GigaFactory/giga_factory_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/GigaFactoryPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BLD_DIR = os.path.join(ROOT, 'Assets', 'Building')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'GigaFactoryPixel')
SOURCE_PNG = os.path.join(HERE, 'giga_factory_source.png')

CELL = 512
SCALE = 4
N = CELL // SCALE  # 128x128 native art-pixel grid -> 512x512
GROUND_ROW = 123   # row 123 inclusive -> y_max = 124 * 4 = 496 (exact 16px bottom margin)
SRC_W, SRC_H = 90, 66

# Curated 20-color subset of ENDESGA 64 + #000000 (keeps total <= 22 colors including highlights)
CURATED_HEX = [
    '#000000',  # 0: pure black outline
    '#ffffff',  # 1: bright white specular / peak flash
    '#c7cfdd',  # 2: pearl-white bright wall
    '#92a1b9',  # 3: cool silver-gray wall & smoke
    '#657392',  # 4: slate-steel mid shadow & smoke
    '#424c6e',  # 5: dark steel-blue solar tile
    '#2a2f4e',  # 6: deep navy solar panel
    '#1a1932',  # 7: darkest navy recess
    '#b4b4b4',  # 8: neutral light gray metal
    '#858585',  # 9: neutral mid gray metal
    '#5d5d5d',  # 10: neutral dark gray metal
    '#3d3d3d',  # 11: charcoal mechanical shadow
    '#ffeb57',  # 12: bright yellow peak
    '#ffc825',  # 13: vivid golden lightning / beacon
    '#ffa214',  # 14: amber-orange shade
    '#ed7614',  # 15: bright orange robotic arm
    '#c64524',  # 16: industrial red-orange robotic arm
    '#ea323c',  # 17: crimson LED / arm accent
    '#94fdff',  # 18: ice-cyan peak glow
    '#0cf1ff',  # 19: electric cyan bay / megapack
    '#0098dc',  # 20: deep cyan / blue LED
]


def hex_rgb(hx):
    return np.array([int(hx[i:i + 2], 16) for i in (1, 3, 5)], dtype=np.uint8)


CURATED_RGB = np.array([hex_rgb(h) for h in CURATED_HEX], dtype=np.int32)
COL = {h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for h in CURATED_HEX}


def quantize_curated(rgb_arr):
    """Nearest-color weighted RGB quantization strictly onto CURATED_HEX (ENDESGA 64 + #000000)."""
    flat = rgb_arr.reshape(-1, 3).astype(np.int32)
    c = flat[:, None, :]
    p = CURATED_RGB[None, :, :]
    rmean = (c[..., 0] + p[..., 0]) // 2
    dr = c[..., 0] - p[..., 0]
    dg = c[..., 1] - p[..., 1]
    db = c[..., 2] - p[..., 2]
    dist = (((512 + rmean) * dr * dr) >> 8) + 4 * dg * dg + (((767 - rmean) * db * db) >> 8)
    idx = np.argmin(dist, axis=1)
    return CURATED_RGB[idx].astype(np.uint8).reshape(rgb_arr.shape)


def extract_base_grid(src_path):
    """Extract the exact 90x66 native art-pixel grid from the uploaded cutout."""
    im = Image.open(src_path).convert('RGBA')
    arr = np.array(im)
    H, W = arr.shape[:2]
    xs = np.linspace(0, W, SRC_W + 1)
    ys = np.linspace(0, H, SRC_H + 1)
    raw = np.zeros((SRC_H, SRC_W, 4), dtype=np.uint8)
    for j in range(SRC_H):
        yc = int((ys[j] + ys[j + 1]) * 0.5)
        y0, y1 = max(0, yc - 1), min(H, yc + 2)
        for i in range(SRC_W):
            xc = int((xs[i] + xs[i + 1]) * 0.5)
            x0, x1 = max(0, xc - 1), min(W, xc + 2)
            patch = arr[y0:y1, x0:x1]
            if np.median(patch[..., 3]) >= 128:
                rgb = np.median(patch[..., :3], axis=(0, 1))
                raw[j, i] = (int(round(rgb[0])), int(round(rgb[1])), int(round(rgb[2])), 255)
    q = quantize_curated(raw[..., :3])
    grid = np.zeros_like(raw)
    mask = raw[..., 3] > 0
    grid[mask, :3] = q[mask]
    grid[mask, 3] = 255
    return grid


def rgb_eq(arr, hx):
    r, g, b = int(hx[1:3], 16), int(hx[3:5], 16), int(hx[5:7], 16)
    return (arr[..., 3] > 0) & (arr[..., 0] == r) & (arr[..., 1] == g) & (arr[..., 2] == b)


def build_frame(base_90x66, phase):
    """Build one 512x512 frame (128x128 native x4) with lively 4-frame Idle animation."""
    canvas = np.zeros((N, N, 4), dtype=np.uint8)
    # Place 90x66 building centered horizontally, bottom touching GROUND_ROW = 123 (y_max = 496)
    ox = (N - SRC_W) // 2       # 19 -> x in [19..108]
    oy = GROUND_ROW - SRC_H + 1  # 58 -> y in [58..123]

    # Work on a copy of the 90x66 base
    g = base_90x66.copy()
    Y, X = np.indices((SRC_H, SRC_W))

    # 1) Clear static chimney smoke above the twin stacks (x >= 49, y <= 9, blue-gray smoke pixels)
    smoke_clear = (Y <= 9) & (X >= 49) & (
        rgb_eq(g, '#92a1b9') | rgb_eq(g, '#657392') | rgb_eq(g, '#c7cfdd') | rgb_eq(g, '#424c6e')
    )
    g[smoke_clear] = (0, 0, 0, 0)

    # 2) Subtle diagonal solar panel glint sweeping across the checkered roof
    roof_box = (X >= 25) & (X <= 66) & (Y >= 14) & (Y <= 36)
    roof_tile = roof_box & (rgb_eq(g, '#424c6e') | rgb_eq(g, '#657392'))
    glint_band = roof_tile & (((X + Y + phase * 4) % 16) <= 1)
    g[glint_band] = COL['#92a1b9']

    # 3) Top & left yellow roof safety beacons blinking
    top_beacon = (X >= 41) & (X <= 44) & (Y >= 7) & (Y <= 12) & (
        rgb_eq(g, '#ffc825') | rgb_eq(g, '#ffeb57') | rgb_eq(g, '#ffa214')
    )
    left_beacon = (X >= 21) & (X <= 24) & (Y >= 18) & (Y <= 22) & (
        rgb_eq(g, '#ffc825') | rgb_eq(g, '#ffeb57') | rgb_eq(g, '#ffa214')
    )
    if phase == 0:
        g[top_beacon] = COL['#ffc825']
        g[left_beacon] = COL['#ffa214']
    elif phase == 1:
        g[top_beacon] = COL['#ffeb57']
        g[left_beacon] = COL['#ffc825']
    elif phase == 2:
        g[top_beacon] = COL['#ffffff']
        g[left_beacon] = COL['#ffeb57']
    else:
        g[top_beacon] = COL['#ffa214']
        g[left_beacon] = COL['#ffc825']

    # 4) Front golden lightning bolt pulsing brightness
    front_bolt = (X >= 26) & (X <= 32) & (Y >= 36) & (Y <= 46) & (
        rgb_eq(g, '#ffc825') | rgb_eq(g, '#ffeb57') | rgb_eq(g, '#ffa214')
    )
    if phase == 0:
        g[front_bolt] = COL['#ffc825']
    elif phase == 1:
        g[front_bolt] = COL['#ffeb57']
    elif phase == 2:
        # Bright white-hot core in upper-mid bolt
        g[front_bolt] = COL['#ffeb57']
        g[front_bolt & (Y >= 38) & (Y <= 42)] = COL['#ffffff']
    else:
        g[front_bolt] = COL['#ffc825']
        g[front_bolt & (Y >= 42)] = COL['#ffa214']

    # 5) Left cyan assembly bay glow + robotic arm activity pulse + welding spark
    cyan_bay = (X >= 8) & (X <= 18) & (Y >= 24) & (Y <= 36) & (
        rgb_eq(g, '#0cf1ff') | rgb_eq(g, '#94fdff') | rgb_eq(g, '#0098dc') | rgb_eq(g, '#ffffff')
    )
    if phase == 1:
        g[cyan_bay & rgb_eq(g, '#0cf1ff')] = COL['#94fdff']
    elif phase == 2:
        g[cyan_bay & (rgb_eq(g, '#0cf1ff') | rgb_eq(g, '#94fdff'))] = COL['#ffffff']
    elif phase == 3:
        g[cyan_bay & rgb_eq(g, '#94fdff')] = COL['#0cf1ff']

    # Subtle robotic arm articulation highlight shift along the red-orange arm
    arm_mask = (X >= 2) & (X <= 13) & (Y >= 27) & (Y <= 42) & (
        rgb_eq(g, '#c64524') | rgb_eq(g, '#ed7614') | rgb_eq(g, '#ea323c') | rgb_eq(g, '#ffa214')
    )
    if phase in (1, 2):
        # Highlight upper arm / wrist joints as arm activates
        g[arm_mask & (Y <= 33)] = COL['#ed7614']
        g[arm_mask & (Y <= 30) & (X >= 6)] = COL['#ffa214']
    elif phase == 3:
        g[arm_mask & (Y >= 36)] = COL['#ea323c']

    # 6) Right twin Megapack batteries: animated glowing cyan lightning icons
    mp1 = (X >= 75) & (X <= 78) & (Y >= 37) & (Y <= 44) & (
        rgb_eq(g, '#0cf1ff') | rgb_eq(g, '#94fdff') | rgb_eq(g, '#0098dc')
    )
    mp2 = (X >= 81) & (X <= 86) & (Y >= 40) & (Y <= 47) & (
        rgb_eq(g, '#0cf1ff') | rgb_eq(g, '#94fdff') | rgb_eq(g, '#0098dc')
    )
    mp_cycle = [
        ('#0cf1ff', '#94fdff'),
        ('#94fdff', '#ffffff'),
        ('#ffffff', '#0cf1ff'),
        ('#0098dc', '#0cf1ff'),
    ]
    c1, c2 = mp_cycle[phase]
    g[mp1] = COL[c1]
    g[mp2] = COL[c2]

    # 7) Bottom 3 industrial pipe/conveyor LEDs alternating status blink
    bot_zone = (Y >= 49) & (Y <= 64)
    bot_red = bot_zone & (rgb_eq(g, '#c64524') | rgb_eq(g, '#ea323c') | rgb_eq(g, '#ed7614'))
    bot_yel = bot_zone & (rgb_eq(g, '#ffc825') | rgb_eq(g, '#ffeb57') | rgb_eq(g, '#ffa214'))
    bot_blu = bot_zone & (rgb_eq(g, '#0098dc') | rgb_eq(g, '#0cf1ff'))
    if phase % 2 == 0:
        g[bot_red] = COL['#ea323c']
        g[bot_yel] = COL['#ffeb57']
        g[bot_blu] = COL['#0cf1ff']
    else:
        g[bot_red] = COL['#ed7614']
        g[bot_yel] = COL['#ffa214']
        g[bot_blu] = COL['#94fdff']

    # Composite 90x66 onto 128x128 canvas
    canvas[oy:oy + SRC_H, ox:ox + SRC_W] = g

    def put_c(cx, cy, hx):
        if 1 <= cx < N - 1 and 1 <= cy <= GROUND_ROW:
            canvas[cy, cx] = COL[hx]

    def puff(cx, cy, r_x, r_y, hx_hi, hx_lo):
        # Chunky isometric pixel-art smoke puff (matches original cutout's blocky pixel smoke)
        for dy in range(-r_y, r_y + 1):
            for dx in range(-r_x, r_x + 1):
                if abs(dx) == r_x and abs(dy) == r_y and (r_x >= 2 and r_y >= 2):
                    continue
                put_c(cx + dx, cy + dy, hx_hi if dy <= 0 else hx_lo)

    # 8) Animated rising steam/smoke clouds above the twin chimneys!
    # Left chimney mouth is around (ox + 51, oy + 10) = (70, 68)
    # Right chimney mouth is around (ox + 60, oy + 12) = (79, 70)
    smoke_frames = [
        # phase 0
        [
            (72, 65, 2, 1, '#c7cfdd', '#92a1b9'),
            (75, 62, 2, 1, '#92a1b9', '#657392'),
            (80, 67, 2, 1, '#c7cfdd', '#92a1b9'),
            (83, 63, 2, 2, '#92a1b9', '#657392'),
            (87, 59, 1, 1, '#657392', '#657392'),
        ],
        # phase 1
        [
            (73, 64, 2, 1, '#c7cfdd', '#92a1b9'),
            (77, 60, 2, 2, '#92a1b9', '#657392'),
            (80, 56, 1, 1, '#657392', '#657392'),
            (81, 66, 2, 1, '#c7cfdd', '#92a1b9'),
            (85, 62, 2, 2, '#92a1b9', '#657392'),
            (89, 58, 1, 1, '#657392', '#657392'),
        ],
        # phase 2
        [
            (71, 66, 2, 1, '#c7cfdd', '#92a1b9'),
            (75, 62, 2, 2, '#c7cfdd', '#92a1b9'),
            (79, 58, 2, 1, '#92a1b9', '#657392'),
            (80, 67, 2, 1, '#c7cfdd', '#92a1b9'),
            (84, 63, 2, 2, '#c7cfdd', '#92a1b9'),
            (88, 59, 2, 1, '#92a1b9', '#657392'),
        ],
        # phase 3
        [
            (72, 65, 2, 1, '#c7cfdd', '#92a1b9'),
            (76, 61, 2, 2, '#92a1b9', '#657392'),
            (81, 66, 2, 1, '#c7cfdd', '#92a1b9'),
            (85, 61, 2, 2, '#92a1b9', '#657392'),
            (89, 57, 1, 1, '#657392', '#657392'),
        ],
    ]
    for cx, cy, rx, ry, hi, lo in smoke_frames[phase]:
        puff(cx, cy, rx, ry, hi, lo)

    # 9) Tiny beacon peak flare above top yellow beacon on phase 2
    if phase == 2:
        put_c(ox + 42, oy + 6, '#ffeb57')
        put_c(ox + 43, oy + 6, '#ffffff')

    # 10) Crisp welding/assembly spark inside the left cyan bay at robotic arm tip on phases 1-2
    if phase == 1:
        put_c(ox + 10, oy + 31, '#ffffff')
        put_c(ox + 11, oy + 30, '#ffeb57')
        put_c(ox + 11, oy + 32, '#94fdff')
    elif phase == 2:
        put_c(ox + 10, oy + 30, '#ffeb57')
        put_c(ox + 11, oy + 31, '#ffffff')
        put_c(ox + 12, oy + 30, '#ffffff')
        put_c(ox + 10, oy + 32, '#94fdff')

    native = Image.fromarray(canvas, 'RGBA')
    return native.resize((CELL, CELL), Image.Resampling.NEAREST)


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
    blocks = arr.reshape(h // SCALE, SCALE, w // SCALE, SCALE, 4)
    bad_blocks = int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
    ymaxs, widths, heights = [], [], []
    border = 0
    for fi in range(nf):
        cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
        ys, xs = np.where(cell[..., 3] > 0)
        ymaxs.append(int(ys.max()) + 1)
        widths.append(int(xs.max() - xs.min() + 1))
        heights.append(int(ys.max() - ys.min() + 1))
        if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
            border += 1
    status = 'PASS' if (partial == 0 and not off and bad_blocks == 0 and border == 0 and len(colors) <= 24 and all(y == 496 for y in ymaxs)) else 'FAIL'
    print(f'[{status}] {os.path.basename(path)} ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad{SCALE}x{SCALE}={bad_blocks} ymax={ymaxs} w={widths} h={heights} border={border}')
    if off:
        print('  off-palette:', off)
    return status == 'PASS'


def save_previews(dst_dir, frames):
    pad = 12
    tile = 224
    header = 34
    items = [(f'GigaFactory[{i}]', fr) for i, fr in enumerate(frames)]
    for label, rel in [('PowerPlant (Ref)', 'PowerPlant/Idle.png'), ('Nuclear (Ref)', 'NuclearPowerPlant/Idle.png')]:
        p = os.path.join(BLD_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            items.append((label, im.crop((0, 0, CELL, CELL))))

    cw = pad + len(items) * (tile + pad)
    ch = header + tile + 22 + pad
    prev = Image.new('RGBA', (cw, ch), (24, 30, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((12, 10), 'GigaFactory Idle v2 (4f, 512x512, 90x66 native x4, ENDESGA 64, y_max=496) vs PowerPlant / Nuclear', fill=(155, 240, 255, 255))
    for i, (name, fr) in enumerate(items):
        cx = pad + i * (tile + pad)
        is_new = i < 4
        draw.text((cx + 4, header), name, fill=(140, 245, 255, 255) if is_new else (210, 220, 238, 255))
        bg = Image.new('RGBA', (tile, tile), (36, 44, 58, 255) if is_new else (46, 48, 60, 255))
        crop = fr.crop((48, 176, 464, 512))  # 416x336
        cr = crop.resize((tile, int(tile * 336 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((496 - 176) * cr.height / 336)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 170))
        prev.paste(bg, (cx, header + 18))
    prev_path = os.path.join(dst_dir, 'giga_factory_idle_preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (36, 44, 58, 255))
        crop = fr.crop((48, 176, 464, 512))
        cr = crop.resize((256, int(256 * 336 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - cr.height))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'giga_factory_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=165, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    if not os.path.exists(SOURCE_PNG):
        raise FileNotFoundError(f'Missing source cutout: {SOURCE_PNG}')
    os.makedirs(dst_dir, exist_ok=True)
    base = extract_base_grid(SOURCE_PNG)
    frames = [build_frame(base, i) for i in range(4)]
    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_p = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_p)
    print('wrote', out_p, sheet.size)

    save_previews(dst_dir, frames)
    if not verify_sheet(out_p):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
