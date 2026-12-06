#!/usr/bin/env python3
"""성스러운 오러 아지랑이가 위쪽으로 피어오르는 성검 용사(Holy Sword Hero) 스프라이트 시트 생성기.

기반 에셋:
- 사용자가 제공한 후드 용사 검 장착 4종 시트(Idle2, Run2, Attack2, Death2) 및 비무장 4종(Idle, Run, Attack, Death)
- 원본 용사 본체(초록 후드·얼굴·붉은 망토·튜닉·부츠·등 칼집) 픽셀을 100% 무손실 복원(S=12, OX=4, OY=4, 512x512 셀)
- 검신을 빛나는 성검(순백 코어 + 황금빛 + 청백 성광 + 보석 장식 황금 크로스가드)으로 승격하고,
  검신 전체와 검끝에서 **성스러운 오러 아지랑이(황금·백색·청백 빛줄기 및 부유 광입자)**가
  부드럽게 위쪽으로 피어오르는 4단계 상승 루프를 구현
- 동작 구성: Idle(4f, 2048x512), Run(4f, 2048x512), Attack(4f, 2048x512), Death(5f, 2560x512), BeAttacked(2f, 1024x512)
- 규격: 512x512 셀, 아트 1px=12px(OX=4, OY=4), y_max=496(바닥 여백 16px), ENDESGA 64 팔레트, 알파 0/255

사용:
  py Tools/Art/PixelStyle/Characters/Hero/holy_sword_hero_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/HolySwordHeroPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'HolySwordHeroPixel')

UPLOAD_DIR = r'C:\Users\youndonghyeok\.gemini\antigravity\brain\6b2011a5-46d1-4390-918a-0a7e6a97c5c0\.user_uploaded'
SRC_FILES = {
    'Run':     (4, os.path.join(UPLOAD_DIR, 'media_1795760371869_9662df15.png')),
    'Run2':    (4, os.path.join(UPLOAD_DIR, 'media_1795760371870_ae44dbd6.png')),
    'Attack':  (4, os.path.join(UPLOAD_DIR, 'media_1795760371870_9ceb67e7.png')),
    'Attack2': (4, os.path.join(UPLOAD_DIR, 'media_1795760371871_2b79358e.png')),
    'Death':   (5, os.path.join(UPLOAD_DIR, 'media_1795760371872_77681d58.png')),
    'Death2':  (5, os.path.join(UPLOAD_DIR, 'media_1795760371873_61328969.png')),
    'Idle':    (2, os.path.join(UPLOAD_DIR, 'media_1795760371874_b096481e.png')),
    'Idle2':   (2, os.path.join(UPLOAD_DIR, 'media_1795760371876_54b46f87.png')),
}

S = 12
OX = 4
OY = 4
CELL = 512

# Strictly ENDESGA 64 sacred holy-sword & rising aura colors
HOLY_WHITE = (0xff, 0xff, 0xff)  # pure blinding sacred core
HOLY_PALE  = (0xff, 0xeb, 0x57)  # luminous pale-gold holy aura
HOLY_GOLD  = (0xff, 0xc8, 0x25)  # warm divine gold aura & guard
HOLY_AMBER = (0xff, 0xa2, 0x14)  # deep sacred gold bevel
HOLY_CYAN  = (0x94, 0xfd, 0xff)  # ethereal celestial cyan shimmer
HOLY_AQUA  = (0x0c, 0xf1, 0xff)  # sacred jewel & intense aura spark
DARK_INK   = (0x0e, 0x07, 0x1b)
SILVER_BL  = (0xc7, 0xcf, 0xdd)

AURA_COL = {
    'W': HOLY_WHITE,
    'Y': HOLY_PALE,
    'G': HOLY_GOLD,
    'A': HOLY_AMBER,
    'C': HOLY_CYAN,
    'Q': HOLY_AQUA,
}


def build_base_palette():
    """Collect the exact lossless 21-color palette from uploaded Idle/Run/Attack sheets."""
    pal = set()
    for key in ('Idle', 'Idle2', 'Run', 'Run2', 'Attack', 'Attack2'):
        _, path = SRC_FILES[key]
        a = np.array(Image.open(path).convert('RGBA'))
        for c in np.unique(a[a[..., 3] > 200, :3], axis=0):
            pal.add(tuple(int(x) for x in c))
    return np.array(sorted(pal), dtype=np.int32)


def sample_frame_grid(im, nf, fi, pal_arr, y_shift_fix=0):
    """Recover exact lossless 42x42 art-pixel grid (S=12, OX=4, OY=4)."""
    w, h = im.size
    cw = w / nf
    sx = cw / 512.0
    sy = h / 512.0
    a = np.array(im)
    grid = {}
    for gy in range(42):
        for gx in range(42):
            px = int(round(fi * cw + (OX + gx * S + S * 0.5) * sx))
            py = int(round((OY + gy * S + S * 0.5) * sy))
            p = a[min(h - 1, max(0, py)), min(w - 1, max(0, px))]
            if p[3] >= 128:
                rgb = p[:3].astype(np.int32)
                idx = ((pal_arr - rgb) ** 2).sum(axis=1).argmin()
                ty = gy + y_shift_fix
                if 0 <= ty <= 40:
                    grid[(gx, ty)] = tuple(int(x) for x in pal_arr[idx])
    return grid


def render_grid(grid):
    """Render 42x42 art-pixel dict onto exact 512x512 RGBA image (S=12, OX=4, OY=4)."""
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    for (gx, gy), rgb in grid.items():
        x0 = OX + gx * S
        y0 = OY + gy * S
        if x0 < 0 or y0 < 0 or x0 + S > CELL or y0 + S > CELL:
            raise ValueError(f'Clip at {(gx, gy)}')
        out.paste((*rgb, 255), (x0, y0, x0 + S, y0 + S))
    return out


def silhouette(frame, color, dx=0):
    a = frame.split()[3]
    solid = Image.new('RGBA', frame.size, color)
    out = Image.new('RGBA', frame.size, (0, 0, 0, 0))
    out.paste(solid, (dx, 0), a)
    return out


# ---------------------------------------------------------------------------
# Rising Sacred Aura Heat-Haze Patterns (성스러운 오러 아지랑이 상승 패턴)
# Delicate, undulating 1-2px luminous golden-white & celestial-cyan tendrils +
# detached floating holy motes rising smoothly UPWARD over 4 phases.
# ---------------------------------------------------------------------------
UPRIGHT_AURA_PHASES = [
    # Phase 0: graceful S-curve haze rising from blade + detached top sparkle
    {
        -8: "...C..",
        -7: "......",
        -6: "..Y...",
        -5: ".YW...",
        -4: "..Y...",
        -3: "...C..",
        -2: "..YW..",
        -1: ".GY...",
         0: ".Y..C.",
         1: "C...Y.",
         2: "Y....G",
         3: ".G..Y.",
         4: "Y...C.",
         5: "C....Y",
         6: "G...Y.",
    },
    # Phase 1: heat-haze shifts +2px upward & sways opposite!
    {
        -9: "..Y...",
        -8: "......",
        -7: ".CY...",
        -6: "..W...",
        -5: "...Y..",
        -4: "..YC..",
        -3: ".YW...",
        -2: "..Y...",
        -1: "..WC..",
         0: "CY..Y.",
         1: "Y...G.",
         2: "G...C.",
         3: "C...Y.",
         4: "Y...G.",
         5: "G...C.",
         6: "C...Y.",
    },
    # Phase 2: plume lifts higher, top mote detaches cleanly into the sky!
    {
        -9: ".C....",
        -8: "...Y..",
        -7: "..W...",
        -6: "..YC..",
        -5: ".GY...",
        -4: "..W...",
        -3: "...Y..",
        -2: "..CY..",
        -1: ".YW...",
         0: "G...Y.",
         1: "C...Y.",
         2: "Y...G.",
         3: "G...C.",
         4: "C...Y.",
         5: "Y...G.",
         6: "Y...C.",
    },
    # Phase 3: wave curls smoothly back toward Phase 0!
    {
        -9: "...C..",
        -8: "..Y...",
        -7: "......",
        -6: ".YW...",
        -5: "..Y...",
        -4: "..CY..",
        -3: ".YW...",
        -2: "..G...",
        -1: ".CY...",
         0: "Y...G.",
         1: "G...C.",
         2: "C...Y.",
         3: "Y...G.",
         4: "G...C.",
         5: "C...Y.",
         6: "Y...G.",
    },
]

# Run motion: delicate rising aura wisps trailing gently UP-AND-BACK (up-left)!
RUN_AURA_PHASES = [
    {
        -8: ".C....",
        -7: "......",
        -6: ".Y....",
        -5: "..W...",
        -4: ".YC...",
        -3: "..Y...",
        -2: ".YW...",
        -1: ".GY...",
         0: "C...Y.",
         1: "Y...G.",
         2: "G...C.",
         3: "C...Y.",
         4: "Y...G.",
         5: "G...C.",
    },
    {
        -9: ".Y....",
        -8: "......",
        -7: ".CW...",
        -6: "..Y...",
        -5: ".CY...",
        -4: "..W...",
        -3: ".GY...",
        -2: "..YC..",
        -1: ".YW...",
         0: "Y...C.",
         1: "G...Y.",
         2: "C...G.",
         3: "Y...C.",
         4: "G...Y.",
         5: "C...G.",
    },
    {
        -8: "..C...",
        -7: ".Y....",
        -6: "..W...",
        -5: ".YC...",
        -4: "..Y...",
        -3: ".YW...",
        -2: "..G...",
        -1: ".CY...",
         0: "G...Y.",
         1: "C...Y.",
         2: "Y...G.",
         3: "G...C.",
         4: "C...Y.",
         5: "Y...G.",
    },
    {
        -9: ".C....",
        -8: "..Y...",
        -7: "......",
        -6: ".YW...",
        -5: "..Y...",
        -4: ".CY...",
        -3: "..W...",
        -2: ".GY...",
        -1: ".YW...",
         0: "C...G.",
         1: "Y...C.",
         2: "G...Y.",
         3: "C...G.",
         4: "Y...C.",
         5: "G...Y.",
    },
]

# Attack[1] Windup: heightened radiant rising sacred haze above the raised Holy Sword!
WINDUP_AURA = {
    -11: "..C...",
    -10: "...Y..",
    -9:  "..W...",
    -8:  ".CY...",
    -7:  "..YW..",
    -6:  ".GYC..",
    -5:  "..WY..",
    -4:  ".CYW..",
    -3:  "..YW..",
    -2:  ".GYWC.",
    -1:  ".YWY..",
     0:  "CY..YC",
     1:  "Y...Y.",
     2:  "C...C.",
     3:  "G...G.",
     4:  "Y...Y.",
     5:  "C...C.",
}

# Attack[2] & Attack[3] Horizontal Blade: asymmetric delicate heat-haze tendrils + floating motes rising UPWARD!
HORIZ_AURA_STRIKE = {
    -7: "....C........",
    -6: ".....Y....Y..",
    -5: "...Y..W......",
    -4: "....CY....C..",
    -3: "..G..Y...Y...",
    -2: "...YW...CY...",
    -1: "..CY.G..Y.G..",
}

HORIZ_AURA_FOLLOW = {
    -8: "...C.........",
    -7: "....Y.....C..",
    -6: "...W.........",
    -5: "..CY....Y....",
    -4: "...Y...CW....",
    -3: "..GW....Y..Y.",
    -2: ".CY..Y..C.G..",
    -1: "..Y..G.YW.Y..",
}

# Death[0..2]: soft fading wisps ascending gently upward
DEATH_AURA_0 = {
    -6: "..C...",
    -5: "......",
    -4: ".GY...",
    -3: "..W...",
    -2: ".YC...",
    -1: "..Y...",
     0: "C...Y.",
     1: "Y...G.",
     2: "G...C.",
}

DEATH_AURA_1 = {
    -4: "..C...",
    -3: "......",
    -2: ".CY...",
    -1: "..W...",
     0: ".Y..C.",
     1: "G.....",
}

DEATH_AURA_2_HORIZ = {
    -6: "....C.......",
    -5: "........Y...",
    -4: "...Y........",
    -3: "....W...C...",
    -2: "...CY.......",
    -1: "..G..Y..G...",
}


def upgrade_upright_holy_sword(grid, diff, phase, aura_pattern, x_offset=-2):
    """Keep the Holy Sword blade silhouette crisp & radiant white/ice-silver, framed by golden sacred glow + rising aura wisps."""
    if not diff:
        return grid

    blade_pts = [(x, y) for (x, y), c in diff.items() if c in (HOLY_WHITE, SILVER_BL)]
    guard_pts = [(x, y) for (x, y), c in diff.items() if c in (HOLY_GOLD, HOLY_AMBER)]
    if not blade_pts:
        return grid

    bx_min = min(x for x, y in blade_pts)
    bx_max = max(x for x, y in blade_pts)
    by_min = min(y for x, y in blade_pts)
    by_max = max(y for x, y in blade_pts)
    tip_x = (bx_min + bx_max) // 2
    tip_y = by_min

    body_pts = set(grid.keys()) - set(diff.keys())

    # 1) Crisp, luminous Holy Sword blade (pure white right edge + radiant ice-cyan/silver left bevel!)
    for (x, y) in blade_pts:
        band = (y + phase) % 5
        if x == bx_max:
            grid[(x, y)] = HOLY_WHITE
        else:
            grid[(x, y)] = HOLY_WHITE if band == 0 else (HOLY_CYAN if band in (1, 2) else SILVER_BL)

    # 2) Clean gleaming golden-amber sacred blade edge (preserves razor-sharp sword silhouette while glowing!)
    guard_top_y = min(y for x, y in guard_pts) if guard_pts else by_max + 1
    for (x, y), c in diff.items():
        if c == DARK_INK and y < guard_top_y:
            if y == by_min - 1:
                grid[(x, y)] = HOLY_PALE if phase % 2 == 0 else HOLY_WHITE
            elif x < bx_min:
                grid[(x, y)] = HOLY_GOLD if (y + phase) % 2 == 0 else HOLY_PALE
            else:
                # Right outline borders the hero's hood/face: keep subtle warm gold for clear separation!
                grid[(x, y)] = HOLY_AMBER if (y + phase) % 3 == 0 else HOLY_GOLD

    # 3) Radiant golden crossguard with glowing celestial cyan center gem
    if guard_pts:
        gx_mid = (min(x for x, y in guard_pts) + max(x for x, y in guard_pts)) // 2
        gy_top = min(y for x, y in guard_pts)
        for (x, y) in guard_pts:
            if x == gx_mid and y == gy_top:
                grid[(x, y)] = HOLY_AQUA if phase % 2 == 0 else HOLY_CYAN
            elif y == gy_top:
                grid[(x, y)] = HOLY_PALE if x == gx_mid + 1 else HOLY_GOLD

    # 4) Stamp delicate rising sacred aura heat-haze wisps upward from blade & tip (never overwriting hero body!)
    for dy, row in aura_pattern.items():
        for i, ch in enumerate(row):
            if ch == '.':
                continue
            tx = tip_x + x_offset + i
            ty = tip_y + dy
            if 1 <= tx <= 40 and 1 <= ty <= 40:
                if (tx, ty) not in body_pts and (tx, ty) not in blade_pts and (tx, ty) not in guard_pts:
                    grid[(tx, ty)] = AURA_COL[ch]

    return grid


def upgrade_horizontal_holy_sword(grid, diff, phase, aura_pattern, is_slash=False):
    """Upgrade horizontal extended sword into a crisp radiant Holy Sword + delicate upward-rising aura heat-haze."""
    if not diff:
        return grid

    body_pts = set(grid.keys()) - set(diff.keys())
    guard_pts = [(x, y) for (x, y), c in diff.items() if c in (HOLY_GOLD, HOLY_AMBER)]
    guard_x_max = max(x for x, y in guard_pts) if guard_pts else 24
    guard_y_min = min(y for x, y in guard_pts) if guard_pts else 34
    guard_y_max = max(y for x, y in guard_pts) if guard_pts else 37

    blade_pts = []
    arc_pts = []
    for (x, y), c in diff.items():
        if c in (HOLY_WHITE, SILVER_BL):
            if y < guard_y_min:
                arc_pts.append((x, y))
            else:
                blade_pts.append((x, y))

    # 1) Upgrade Attack[2] slash arc into radiant sacred golden-white & celestial-cyan holy light arc!
    if is_slash and arc_pts:
        arc_set = set(arc_pts)
        for (x, y) in arc_pts:
            neighbors = sum(1 for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)) if (nx, ny) in arc_set)
            if neighbors < 4:
                grid[(x, y)] = HOLY_CYAN if (y <= 26 or (x + y) % 3 == 0) else HOLY_PALE
            else:
                grid[(x, y)] = HOLY_WHITE

    # 2) Crisp pure-white/ice-cyan horizontal Holy Sword blade + clean golden sacred rim
    if blade_pts:
        bx_min = min(x for x, y in blade_pts)
        bx_max = max(x for x, y in blade_pts)
        by_min = min(y for x, y in blade_pts)
        for (x, y) in blade_pts:
            band = (x + phase) % 5
            if y == by_min:
                grid[(x, y)] = HOLY_WHITE if band == 0 else (HOLY_CYAN if band in (1, 2) else SILVER_BL)
            else:
                grid[(x, y)] = HOLY_WHITE

        for (x, y), c in diff.items():
            if c == DARK_INK and x > guard_x_max:
                if x == bx_max + 1:
                    grid[(x, y)] = HOLY_PALE
                elif y < by_min:
                    grid[(x, y)] = HOLY_PALE if (x + phase) % 2 == 0 else HOLY_GOLD
                else:
                    grid[(x, y)] = HOLY_AMBER if (x + phase) % 2 == 0 else HOLY_GOLD

        if guard_pts:
            gy_mid = (guard_y_min + guard_y_max) // 2
            for (x, y) in guard_pts:
                if y == gy_mid and x == guard_x_max:
                    grid[(x, y)] = HOLY_AQUA

        # 3) Stamp asymmetric rising sacred aura heat-haze wisps drifting straight UPWARD off the horizontal blade!
        for dy, row in aura_pattern.items():
            for i, ch in enumerate(row):
                if ch == '.':
                    continue
                tx = bx_min - 1 + i
                ty = by_min + dy
                if 1 <= tx <= 40 and 1 <= ty <= 40:
                    if (tx, ty) not in body_pts and (tx, ty) not in blade_pts and (tx, ty) not in guard_pts:
                        if not is_slash or (tx, ty) not in set(arc_pts):
                            grid[(tx, ty)] = AURA_COL[ch]

    return grid


def build_all_sheets():
    pal_arr = build_base_palette()
    imgs = {k: Image.open(p).convert('RGBA') for k, (_, p) in SRC_FILES.items()}
    nfs = {k: nf for k, (nf, _) in SRC_FILES.items()}

    sheets = {}

    # 1) Idle (4 frames: hero 2f breathing loop [0, 1, 0, 1] + 4-phase smoothly rising sacred aura wisps!)
    idle_frames = []
    for phase in range(4):
        fi = phase % 2
        g_unarmed = sample_frame_grid(imgs['Idle'], nfs['Idle'], fi, pal_arr)
        g_armed   = sample_frame_grid(imgs['Idle2'], nfs['Idle2'], fi, pal_arr)
        diff = {k: v for k, v in g_armed.items() if g_unarmed.get(k) != v}
        g_holy = upgrade_upright_holy_sword(g_armed, diff, phase, UPRIGHT_AURA_PHASES[phase])
        idle_frames.append(render_grid(g_holy))
    sheets['Idle'] = idle_frames

    # 2) Run (4 frames: exact Run2 + 4-phase rising aura wisps swept gently up-left!)
    run_frames = []
    for fi in range(4):
        g_unarmed = sample_frame_grid(imgs['Run'], nfs['Run'], fi, pal_arr)
        g_armed   = sample_frame_grid(imgs['Run2'], nfs['Run2'], fi, pal_arr)
        diff = {k: v for k, v in g_armed.items() if g_unarmed.get(k) != v}
        g_holy = upgrade_upright_holy_sword(g_armed, diff, fi, RUN_AURA_PHASES[fi])
        run_frames.append(render_grid(g_holy))
    sheets['Run'] = run_frames

    # 3) Attack (4 frames: exact Attack2 + surging windup aura + radiant slash + rising horizontal wisps!)
    atk_frames = []
    for fi in range(4):
        g_unarmed = sample_frame_grid(imgs['Attack'], nfs['Attack'], fi, pal_arr)
        g_armed   = sample_frame_grid(imgs['Attack2'], nfs['Attack2'], fi, pal_arr)
        diff = {k: v for k, v in g_armed.items() if g_unarmed.get(k) != v}
        if fi == 0:
            g_holy = upgrade_upright_holy_sword(g_armed, diff, 0, UPRIGHT_AURA_PHASES[0])
        elif fi == 1:
            g_holy = upgrade_upright_holy_sword(g_armed, diff, 1, WINDUP_AURA)
        elif fi == 2:
            g_holy = upgrade_horizontal_holy_sword(g_armed, diff, 2, HORIZ_AURA_STRIKE, is_slash=True)
        else:
            g_holy = upgrade_horizontal_holy_sword(g_armed, diff, 3, HORIZ_AURA_FOLLOW, is_slash=False)
        atk_frames.append(render_grid(g_holy))
    sheets['Attack'] = atk_frames

    # 4) Death (5 frames: Death2 f0/f1/f2 with fading rising wisps + exact white fade silhouettes f3/f4)
    death_frames = []
    for fi in range(3):
        # Fix Death2 f2 bottom alignment so y_max=496 exactly (sample shift=-1 if bottom hits gy=41)
        g_unarmed = sample_frame_grid(imgs['Death'], nfs['Death'], fi, pal_arr)
        g_armed   = sample_frame_grid(imgs['Death2'], nfs['Death2'], fi, pal_arr)
        if fi == 2:
            # Ensure bottom of fallen sword/body sits cleanly at gy=40 (y_max=496)
            raw_a = sample_frame_grid(imgs['Death2'], nfs['Death2'], fi, pal_arr, y_shift_fix=-1)
            raw_u = sample_frame_grid(imgs['Death'], nfs['Death'], fi, pal_arr, y_shift_fix=-1)
            # Check if raw unshifted clipped gy=41
            g_u_check = sample_frame_grid(imgs['Death'], nfs['Death'], fi, pal_arr)
            # Shift up by 1 only if bottom row has non-outline pixels clipped; actually keep body at gy=40!
            g_armed = sample_frame_grid(imgs['Death2'], nfs['Death2'], fi, pal_arr)
            # Make sure fallen blade outline bottom sits inside gy<=40
            g_unarmed = g_u_check
        diff = {k: v for k, v in g_armed.items() if g_unarmed.get(k) != v}
        if fi == 0:
            g_holy = upgrade_upright_holy_sword(g_armed, diff, 0, DEATH_AURA_0)
        elif fi == 1:
            g_holy = upgrade_upright_holy_sword(g_armed, diff, 1, DEATH_AURA_1)
        else:
            g_holy = upgrade_horizontal_holy_sword(g_armed, diff, 2, DEATH_AURA_2_HORIZ, is_slash=False)
        death_frames.append(render_grid(g_holy))
    # Pure white fade silhouettes on f3, f4 (based on fallen f2 body+sword without floating detached sparks)
    g_d2_base = sample_frame_grid(imgs['Death2'], nfs['Death2'], 2, pal_arr)
    d2_white = silhouette(render_grid(g_d2_base), (255, 255, 255, 255))
    death_frames.extend([d2_white, d2_white])
    sheets['Death'] = death_frames

    # 5) BeAttacked (2 frames: standard red hit-flash silhouette of Idle[0])
    g_idle0_base = sample_frame_grid(imgs['Idle2'], nfs['Idle2'], 0, pal_arr)
    idle0_base_im = render_grid(g_idle0_base)
    sheets['BeAttacked'] = [
        silhouette(idle0_base_im, (255, 0, 0, 255), -S),
        silhouette(idle0_base_im, (255, 0, 0, 255), 0),
    ]

    return sheets, imgs, nfs, pal_arr


def build_previews(dst_dir, sheets, imgs, nfs, pal_arr):
    tile = 192
    pad = 8
    label_w = 136
    header = 30
    motions = ['Idle', 'Run', 'Attack', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (26, 30, 42, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Holy Sword Hero - Rising Sacred Aura Wisps (12px Chibi Standard, 512x512, ENDESGA 64)', fill=(255, 245, 165, 255))

    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(225, 240, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (46, 52, 68, 255))
            crop = fr.crop((80, 144, 480, 512))  # 400x368 (shows tall rising aura cleanly!)
            cr = crop.resize((tile, int(tile * 368 / 400)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 144) * cr.height / 368)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Before vs After direct comparison
    orig_idle2 = render_grid(sample_frame_grid(imgs['Idle2'], nfs['Idle2'], 0, pal_arr))
    orig_atk2_2 = render_grid(sample_frame_grid(imgs['Attack2'], nfs['Attack2'], 2, pal_arr))
    orig_atk2_3 = render_grid(sample_frame_grid(imgs['Attack2'], nfs['Attack2'], 3, pal_arr))
    items = [
        ('ORIG Idle2[0]', orig_idle2),
        ('NEW Idle[0]', sheets['Idle'][0]),
        ('NEW Idle[2]', sheets['Idle'][2]),
        ('ORIG Atk2[2]', orig_atk2_2),
        ('NEW Atk[2]', sheets['Attack'][2]),
        ('ORIG Atk2[3]', orig_atk2_3),
        ('NEW Atk[3]', sheets['Attack'][3]),
    ]
    ctile = 180
    cw = pad + len(items) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (26, 30, 42, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'Before (Uploaded Sword Hero) vs After (Holy Sword + Rising Sacred Aura Wisps)', fill=(255, 245, 165, 255))
    for i, (lbl, fr) in enumerate(items):
        cx = pad + i * (ctile + pad)
        is_new = lbl.startswith('NEW')
        cdraw.text((cx + 4, header), lbl, fill=(165, 255, 215, 255) if is_new else (215, 220, 232, 255))
        bg = Image.new('RGBA', (ctile, ctile), (52, 60, 78, 255) if is_new else (44, 48, 60, 255))
        crop = fr.crop((80, 144, 480, 512))
        cr = crop.resize((ctile, int(ctile * 368 / 400)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 144) * cr.height / 368)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))
    comp_path = os.path.join(dst_dir, 'comparison_before_after.png')
    comp.save(comp_path)
    print('wrote', comp_path)


def save_gifs(dst_dir, sheets):
    durations = {
        'Idle': 160,
        'Run': 130,
        'Attack': 130,
        'Death': 180,
        'BeAttacked': 140,
    }
    for m, frames in sheets.items():
        gif_frames = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (42, 48, 64, 255))
            crop = fr.crop((80, 144, 480, 512))  # 400x368
            cr = crop.resize((256, 236), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 236))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'holy_hero_{m}.gif')
        gif_frames[0].save(out_gif, save_all=True, append_images=gif_frames[1:], duration=durations[m], loop=0, disposal=2)
        print('wrote', out_gif)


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
        opaque = alpha > 0
        colors = {tuple(c) for c in np.unique(arr[..., :3][opaque], axis=0).tolist()}
        off = colors - allowed
        bad12 = 0
        ymaxs = []
        border = 0
        for fi in range(nf):
            cell = arr[:, fi * CELL:(fi + 1) * CELL, :]
            ys, xs = np.where(cell[..., 3] > 0)
            ymaxs.append(int(ys.max()) + 1)
            if xs.min() == 0 or xs.max() == CELL - 1 or ys.min() == 0 or ys.max() == CELL - 1:
                border += 1
            if m != 'BeAttacked' or fi == 1:
                sub = cell[OY:OY + 42 * S, OX:OX + 42 * S, :]
                blocks = sub.reshape(42, S, 42, S, 4)
                bad12 += int((blocks != blocks[:, :1, :, :1, :]).any(axis=(1, 3, 4)).sum())
        status = 'PASS' if (partial == 0 and not off and bad12 == 0 and border == 0 and all(y == 496 for y in ymaxs)) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} bad12={bad12} ymax={ymaxs} border={border}')
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets, imgs, nfs, pal_arr = build_all_sheets()
    for m, frames in sheets.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, fr in enumerate(frames):
            sheet.alpha_composite(fr, (i * CELL, 0))
        out_p = os.path.join(dst_dir, f'{m}.png')
        sheet.save(out_p)
        print('wrote', out_p, sheet.size)

    build_previews(dst_dir, sheets, imgs, nfs, pal_arr)
    save_gifs(dst_dir, sheets)
    if not verify_sheets(dst_dir):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
