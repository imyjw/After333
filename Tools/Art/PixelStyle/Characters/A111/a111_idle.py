#!/usr/bin/env python3
"""A-111 전투 로봇 Idle 애니메이션(4컷, 2048x512) — A-212 디자인 계보 통일 재제작 생성기.

A-212(전기톱 전투 로봇)의 디자인 언어·실루엣·체격(~288px)·어두운 브러시드 강철 색감·
분절형 흉갑/복부·원형 어깨 관절·넓은 전투 기마 자세를 적극 계승하면서,
A-111 고유의 정체성(속공 격투형 로봇: 청록색 듀얼 광학 눈·가슴 코어·양손 유압식 구리/강철 파워 건틀릿)을
After333 표준 픽셀 규격(64x64 네이티브 x8 = 512x512 셀, ENDESGA 64 팔레트, 1px #000000 외곽선,
알파 0/255, 바닥 여백 16px y_max=496)으로 제작한다.

사용:
  py Tools/Art/PixelStyle/Characters/A111/a111_idle.py [출력폴더]
기본 출력: TempBuild/A111Pixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'A111Pixel')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')

N = 64
SCALE = 8
CELL = 512
GROUND = 60  # bottom fill row; outline sits on row 61 => y_max = 62*8 = 496 (exact 16px bottom margin)


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


# Original A-111 color palette mapped strictly to ENDESGA 64 + #000000 outline (18 colors total):
# Crisp white-silver outer titanium plates + dark gunmetal inner chassis + gleaming gold-brass gauntlets + vivid cyan optics
COL = {
    'K': (0, 0, 0),          # crisp 1px outline & heavy mechanical seams
    # Crisp white-silver cool outer titanium armor (helmet crown, shoulders, upper chestplate, kneecaps, boots)
    'W': hx('ffffff'),       # pure titanium specular highlight
    'S': hx('c7cfdd'),       # bright cool silver-white outer armor plate (original A-111 signature!)
    'L': hx('92a1b9'),       # cool light steel-blue bevel
    'M': hx('657392'),       # cool medium slate-steel armor
    # High-contrast dark gunmetal inner chassis (abs, visor recess, inner arms, shins)
    'm': hx('5d5d5d'),       # mid dark gunmetal highlight
    'd': hx('3d3d3d'),       # dominant dark steel frame
    'D': hx('272727'),       # deep dark chassis shadow
    'v': hx('1b1b1b'),       # near-black visor interior & deep mechanical recess
    # Gleaming metallic gold-brass power gauntlets + subtle knee/toe brass accents (original A-111 fists!)
    'P': hx('f9e6cf'),       # bright champagne-gold specular gleam
    'F': hx('f6ca9f'),       # warm light gold metallic reflection
    'Y': hx('edab50'),       # rich antique brass-gold main gauntlet armor
    'g': hx('bf6f4a'),       # warm bronze mid-shadow
    'b': hx('8a4836'),       # shaded dark bronze
    'B': hx('391f21'),       # deepest dark umber bronze crevice
    # Piercing cyan optical eyes, chest core, & shin indicator accents
    'I': hx('94fdff'),       # bright cyan glow core
    'C': hx('0cf1ff'),       # vivid cyan optical eye / chest core / shin LED
    'c': hx('0098dc'),       # cool cyan visor glow rim
}


class Canvas:
    def __init__(self, w=N, h=N):
        self.w = w
        self.h = h
        self.g = [['.' for _ in range(w)] for _ in range(h)]

    def put(self, x, y, ch):
        if 1 <= x < self.w - 1 and 1 <= y < self.h - 1 and ch != '.':
            self.g[y][x] = ch

    def stamp_part(self, rows, ox, oy, outline=True):
        """Stamp a hand-authored pixel part with crisp 1px #000000 outline around its non-empty cells."""
        pts = set()
        for dy, row in enumerate(rows):
            for dx, ch in enumerate(row):
                if ch != '.':
                    pts.add((ox + dx, oy + dy))
        if outline:
            for x, y in list(pts):
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if (nx, ny) not in pts:
                        self.put(nx, ny, 'K')
        for dy, row in enumerate(rows):
            for dx, ch in enumerate(row):
                if ch != '.':
                    self.put(ox + dx, oy + dy, ch)

    def to_image(self):
        arr = np.zeros((self.h, self.w, 4), dtype=np.uint8)
        for y in range(self.h):
            for x in range(self.w):
                ch = self.g[y][x]
                if ch != '.':
                    r, g, b = COL[ch]
                    arr[y, x] = (r, g, b, 255)
        return Image.fromarray(arr, mode='RGBA').resize((self.w * SCALE, self.h * SCALE), Image.Resampling.NEAREST)


# ----------------------------------------------------------------------------
# A-212-Family Proportions & Silhouette + Original A-111 Color Scheme
# (height ~280px, white-silver outer titanium plates over dark gunmetal chassis,
# gleaming champagne-gold/brass power-fists, vivid cyan optics/core/shin LEDs)
# ----------------------------------------------------------------------------

# Forged A-series combat helm with original A-111 bright white-silver crown/cheeks,
# dark recessed visor, glowing cyan dual optics + glow rim, and silver chin guard
def make_head(eye_l='C', eye_r='C', eye_hi='I'):
    return [
        ".WSSdSSL.",
        "WSSSLSSLM",
        "SSLdMdSLd",
        "SLmDvDvLd",
        "Ldv" + eye_hi + eye_l + "v" + eye_hi + eye_r + "v",
        "LdvcCvCcv",
        "MdDvDvDdD",
        ".dLSSSLd.",
        "..dDMdd..",
    ]


# Heroic V-tapered armored torso: bright white-silver upper chestplate & cyan reactor core,
# high-contrast dark gunmetal segmented abs, and silver center pelvis plate
def make_torso(core_l='C', core_r='I'):
    return [
        ".WSSSLdLSSLM.",
        "WSSSLvDvLSSLM",
        "SSLMKc" + core_l + core_r + "KMLSd",
        ".MLmKKKKKmMd.",
        "..dmmMMMmdD..",
        "...DvDDDvv...",
        "...dmmLmmD...",
        "...DDDDDDD...",
        "...dmmLmmD...",
        "...DDDDDDD...",
        "..dMdLSLdMD..",
        "..dDmLSLmDD..",
        "..DDDdddDDD..",
    ]


# Bright white-silver articulated titanium shoulder pauldrons
LEFT_SHOULDER = [
    ".WSS.",
    "WSSLm",
    "SSLmd",
    ".MdD.",
]

RIGHT_SHOULDER = [
    ".SSL.",
    "SSLMd",
    "SLMdD",
    ".mdD.",
]

# Wide planted armored mechanical legs: cool steel thighs, white-silver kneecaps with brass joint accent,
# dark gunmetal shins with cyan indicator LED, white-silver boots with brass toe trim at GROUND=60
LEFT_LEG_STAND = [
    "....SLMd.",
    "...SLMmd.",
    "..SLMdD..",
    ".WSMdD...",
    ".WSgD....",
    ".LMdD....",
    ".mmdD....",
    ".CmdD....",
    ".mDdD....",
    ".mDdD....",
    "YSLmD....",
    "gDDdD....",
]

LEFT_LEG_BEND = [
    "...SLMmd.",
    "..SLMdD..",
    ".WSMdD...",
    ".WSgD....",
    ".LMdD....",
    ".mmdD....",
    ".CmdD....",
    ".mDdD....",
    ".mDdD....",
    "YSLmD....",
    "gDDdD....",
]

RIGHT_LEG_STAND = [
    ".dMLS....",
    ".dmMLS...",
    "..DdMLS..",
    "...DdMSW.",
    "....DgSW.",
    "....DdML.",
    "....Ddmm.",
    "....DdmC.",
    "....DdDm.",
    "....DdDm.",
    "....DmLSY",
    "....DdDDg",
]

RIGHT_LEG_BEND = [
    ".dmMLS...",
    "..DdMLS..",
    "...DdMSW.",
    "....DgSW.",
    "....DdML.",
    "....Ddmm.",
    "....DdmC.",
    "....DdDm.",
    "....DdDm.",
    "....DmLSY",
    "....DdDDg",
]

# Left (rear) hydraulic arm: dark gunmetal upper arm, white-silver forearm cuff,
# gleaming metallic champagne-gold & antique brass power-fist
LEFT_ARM_FIST = [
    "........mmd.",
    ".......mmdD.",
    "......mddD..",
    ".....mddD...",
    "....LMdD....",
    "...SLMd.....",
    "..WSLM......",
    ".PFYYg......",
    "PFYgYbD.....",
    "FYYggbD.....",
    ".YggbbD.....",
    "..bBBB......",
]

# Right (lead) hydraulic arm angled forward into a gleaming gold-brass power-fist
RIGHT_ARM_FIST = [
    ".mmd........",
    "..mmdD......",
    "...mddD.....",
    "....mddD....",
    ".....MdML...",
    "......dMLS..",
    ".......MLSW.",
    "......gYYFP.",
    ".....DbYgYFP",
    ".....DbggYYF",
    ".....DbbggY.",
    "......BBBb..",
]


def build_idle_frame(idx):
    """4-frame heavy industrial mecha idle (menacing A-212-style wide stance, hydraulic torso breath & fist flex)."""
    cv = Canvas()

    if idx == 0:
        bob = 0
        head_dy = 0
        l_arm_dx, l_arm_dy = 0, 0
        r_arm_dx, r_arm_dy = 0, 0
        eye_l, eye_r, eye_hi = 'C', 'C', 'I'
        core_l, core_r = 'C', 'I'
        bent = False
    elif idx == 1:
        bob = 1
        head_dy = 1
        l_arm_dx, l_arm_dy = 0, 1
        r_arm_dx, r_arm_dy = 0, 1
        eye_l, eye_r, eye_hi = 'C', 'C', 'I'
        core_l, core_r = 'c', 'C'
        bent = True
    elif idx == 2:
        bob = 1
        head_dy = 1
        l_arm_dx, l_arm_dy = -1, 1
        r_arm_dx, r_arm_dy = 1, 1
        eye_l, eye_r, eye_hi = 'I', 'I', 'W'  # optical eye & reactor surge!
        core_l, core_r = 'I', 'W'
        bent = True
    else:  # idx == 3
        bob = 0
        head_dy = 0
        l_arm_dx, l_arm_dy = 0, 0
        r_arm_dx, r_arm_dy = 1, 0
        eye_l, eye_r, eye_hi = 'C', 'C', 'I'
        core_l, core_r = 'C', 'I'
        bent = False

    # 1) Articulated hydraulic arms & power-gauntlets (wide open silhouette, just like A-212!)
    cv.stamp_part(LEFT_ARM_FIST, 14 + l_arm_dx, 40 + l_arm_dy)
    cv.stamp_part(RIGHT_ARM_FIST, 38 + r_arm_dx, 41 + r_arm_dy)

    # 2) Wide planted A-series armored mechanical legs (strictly pinned to GROUND=60)
    l_leg = LEFT_LEG_BEND if bent else LEFT_LEG_STAND
    r_leg = RIGHT_LEG_BEND if bent else RIGHT_LEG_STAND
    cv.stamp_part(l_leg, 21, GROUND - len(l_leg) + 1)
    cv.stamp_part(r_leg, 34, GROUND - len(r_leg) + 1)

    # 3) Heroic V-tapered segmented A-series torso with cyan reactor core
    cv.stamp_part(make_torso(core_l, core_r), 25, 37 + bob)

    # 4) Rounded steel ball shoulder pauldrons
    cv.stamp_part(LEFT_SHOULDER, 22, 37 + bob)
    cv.stamp_part(RIGHT_SHOULDER, 37, 37 + bob)

    # 5) Forged A-series combat helm with piercing cyan eyes
    cv.stamp_part(make_head(eye_l, eye_r, eye_hi), 27, 27 + head_dy)

    return cv.to_image()


def build_previews(dst_dir, frames):
    old_path = os.path.join(UNIT_DIR, 'A-111', 'Idle.png')
    old_im = Image.open(old_path).convert('RGBA') if os.path.exists(old_path) else None
    a212_path = os.path.join(UNIT_DIR, 'A-212', 'Idle.png')
    a212_im = Image.open(a212_path).convert('RGBA') if os.path.exists(a212_path) else None

    tile = 210
    pad = 10
    header = 30
    pw = pad + 4 * (tile + pad)
    ph = header + 2 * (tile + 22 + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (28, 32, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'A-111 Idle (A-212 Form + Original A-111 Palette, 64x64 native x8 = 512x512, ENDESGA 64, 18 colors)', fill=(170, 245, 255, 255))

    labels = ['f0: Guard Stance', 'f1: Hydraulic Sink', 'f2: Core & Optic Pulse', 'f3: Guard Rise']
    for i, fr in enumerate(frames):
        cx = pad + i * (tile + pad)
        cy = header
        draw.text((cx + 4, cy), f'NEW {labels[i]}', fill=(150, 255, 185, 255))
        bg = Image.new('RGBA', (tile, tile), (52, 58, 72, 255))
        crop = fr.crop((48, 176, 464, 512))  # 416x336
        cr = crop.resize((tile, int(tile * 336 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((496 - 176) * cr.height / 336)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
        prev.paste(bg, (cx, cy + 18))

    # Row 2: A-212 f0 & f1 right next to OLD A-111 f0 & f1 for direct visual benchmarking
    cy2 = header + tile + 22 + pad
    row2 = [
        ('REF: A-212 f0', a212_im.crop((0, 0, CELL, CELL)) if a212_im else None, (255, 225, 140, 255)),
        ('REF: A-212 f1', a212_im.crop((CELL, 0, 2 * CELL, CELL)) if a212_im else None, (255, 225, 140, 255)),
        ('OLD: A-111 f0', old_im.crop((0, 0, CELL, CELL)) if old_im else None, (255, 180, 160, 255)),
        ('OLD: A-111 f1', old_im.crop((CELL, 0, 2 * CELL, CELL)) if old_im else None, (255, 180, 160, 255)),
    ]
    for i, (lbl, im, lcol) in enumerate(row2):
        if im is None:
            continue
        cx = pad + i * (tile + pad)
        draw.text((cx + 4, cy2), lbl, fill=lcol)
        bg = Image.new('RGBA', (tile, tile), (52, 58, 72, 255))
        crop = im.crop((48, 176, 464, 512))
        cr = crop.resize((tile, int(tile * 336 / 416)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, tile - cr.height))
        by = tile - cr.height + int((496 - 176) * cr.height / 336)
        ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
        prev.paste(bg, (cx, cy2 + 18))

    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Side-by-side Science & Game Units comparison
    refs = [
        ('A-111 (NEW)', frames[0]),
        ('A-212 (REF)', a212_im.crop((0, 0, CELL, CELL)) if a212_im else None),
        ('A-111 (OLD)', old_im.crop((0, 0, CELL, CELL)) if old_im else None),
    ]
    for uname in ('A-413', 'Tank', 'Golem', 'Shieldbearer'):
        p = os.path.join(UNIT_DIR, uname, 'Idle.png')
        if os.path.exists(p):
            refs.append((uname, Image.open(p).convert('RGBA').crop((0, 0, CELL, CELL))))

    refs = [(name, im) for name, im in refs if im is not None]
    ctile = 180
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (28, 32, 42, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'A-Series & Roster Consistency Comparison (Idle[0], same scale & ground line y=496)', fill=(235, 240, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (150, 255, 185, 255) if i == 0 else ((255, 225, 140, 255) if i == 1 else (230, 235, 245, 255))
        cdraw.text((cx + 4, header), name, fill=col)
        bg_c = (60, 74, 68, 255) if i == 0 else (52, 58, 72, 255)
        bg = Image.new('RGBA', (ctile, ctile), bg_c)
        crop = fr.crop((16, 176, 496, 512))  # 480x336 (shows A-212's wide saws cleanly too)
        cr = crop.resize((ctile, int(ctile * 336 / 480)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 176) * cr.height / 336)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))

    comp_path = os.path.join(dst_dir, 'comparison_units.png')
    comp.save(comp_path)
    print('wrote', comp_path)

    # Animated GIF
    gif_frames = []
    for fr in frames:
        bg = Image.new('RGBA', (256, 256), (48, 54, 68, 255))
        crop = fr.crop((64, 176, 448, 512))  # 384x336
        cr = crop.resize((256, 224), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, 256 - 224))
        gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
    gif_path = os.path.join(dst_dir, 'a111_idle.gif')
    gif_frames[0].save(gif_path, save_all=True, append_images=gif_frames[1:], duration=150, loop=0, disposal=2)
    print('wrote', gif_path)


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    frames = [build_idle_frame(i) for i in range(4)]

    sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * CELL, 0))
    out_path = os.path.join(dst_dir, 'Idle.png')
    sheet.save(out_path)
    print('wrote', out_path, sheet.size)

    build_previews(dst_dir, frames)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
