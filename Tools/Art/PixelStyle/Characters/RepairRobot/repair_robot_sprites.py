#!/usr/bin/env python3
"""보스턴 다이내믹스 아틀라스(Atlas) 전신 모티브 수리 로봇 5종 애니메이션 스프라이트 생성기.

디자인 핵심:
- A-111(테슬라 옵티머스)과 완전히 동일한 유료 팩 12px SD 치비 베이스 실루엣 x 120% 확대(본체 키 ~230px, y_max=496)
- 전신 보스턴 다이내믹스 아틀라스 모티브:
  1) 두부: 순백(#ffffff) 고정 발광 링 라이트 + 프레임마다 명도·색감이 미세하게 변하는 매트 블랙 원형 페이스 & 수평 센서 바
  2) 몸통·다리: 펄-화이트 세로 흉갑 + 다크 매트 블랙 원형 어깨 관절·복부 액추에이터 + 중앙 분리 화이트/블랙 기계 다리
  3) 양팔 집게 손 + 한 손 스패너:
     - 앞쪽 팔(오른쪽): 2갈래 기계식 집게 손
     - 도구 팔(왼쪽): 기계식 집게 손으로 C자형 오픈 스틸 스패너 파지
- 동작 구성:
  - Idle (4f, 2048x512): 2컷 호흡 x 4단계 매트 블랙 페이스 색감 변화 + 앞쪽 집게 손 미세 개폐
  - Run (4f, 2048x512): 4컷 보행 루프 + 보폭에 맞춘 스패너·집게 손 흔들림
  - Attack (4f, 2048x512): 대기 -> 스패너 들어 올리기(예비) -> 전방 스패너 강타 + 금속 궤적 -> 회수
  - Death (5f, 2560x512): 경직 -> 무릎 꿇기(전원 약화) -> 전원 차단 쓰러짐 + 바닥 스패너 -> 흰 실루엣 소멸 x2
  - BeAttacked (2f, 1024x512): 표준 피격 붉은 플래시
- 팔레트: ENDESGA 64 + 순수 검정 외곽선(#000000) + 피격 빨강(#ff0000) + 소멸 흰 실루엣(#ffffff)

사용:
  py Tools/Art/PixelStyle/Characters/RepairRobot/repair_robot_sprites.py [출력폴더]
기본 출력 폴더: TempBuild/RepairRobotPixel (Assets/는 수정하지 않음)
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BASE_DIR = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
UNIT_DIR = os.path.join(ROOT, 'Assets', 'Unit')
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'RepairRobotPixel')

sys.path.insert(0, os.path.join(ROOT, 'Tools', 'Art', 'PixelStyle', 'Characters', 'Optimus'))
import optimus_sprites as opt

S = opt.S          # 12px base art pixel
OX = opt.OX        # 4
OY = opt.OY        # 4
CELL = opt.CELL    # 512
SCALE_PCT = 1.20   # exact 1:1 height & proportion match to A-111 / A-112 / A-113

# Strictly ENDESGA 64 + #000000 outline (sleek Boston Dynamics Atlas palette + red welding laser & sparks)
PAL = {
    'K': '#000000',  # pure black 1px outline & deepest mechanical crevice
    'W': '#ffffff',  # pure white Atlas ring light / glossy armor & steel highlight / hot spark core
    'S': '#c7cfdd',  # sleek pearl-white outer shell & steel spanner/pincer body
    'L': '#92a1b9',  # cool light silver-gray curved shell shade
    'M': '#657392',  # metallic cool slate-steel shadow / spanner & pincer bevel
    'v': '#131313',  # deepest matte black Atlas faceplate
    'z': '#1b1b1b',  # matte black rotary joints / waist actuator / inner skeleton
    'd': '#272727',  # dark charcoal actuator highlight / sensor bar
    'g': '#3d3d3d',  # medium-dark gray sensor strip / abdominal grille
    'h': '#5d5d5d',  # subtle specular rim / active sensor peak
    # Red welding laser & sparks (strictly ENDESGA 64)
    'R': '#ea323c',  # vivid crimson welding laser beam
    'r': '#c42430',  # deep red laser rim / emitter glow
    'F': '#ff5000',  # blazing orange-red laser core / welding flare
    'O': '#ffa214',  # bright orange welding spark
    'Y': '#ffc825',  # warm golden spark / secondary tool handle accent
    'y': '#ffeb57',  # hot yellow-white welding flash core
}


def hex_rgba(hx):
    return tuple(int(hx[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def style_atlas_body(grid, face_phase=0, pose='stand', powered=True):
    """Style A-111's exact 12px chibi base silhouette as Boston Dynamics Atlas.

    - When powered=True: face ring light stays pure white ('W' #ffffff) on every frame;
      matte-black circular faceplate & horizontal sensor bar shift tone per frame (face_phase 0..3).
    - When powered=False (Death kneel/fallen): ring dims to silver-gray ('S'/'L') and face powers down.
    """
    g = [list(row) for row in grid]

    face_tones = [
        # (base_face, upper_bar, mid_bar_edge, mid_bar_core)
        ('v', 'v', 'd', 'g'),  # 0: deep matte black, calm sensor bar
        ('v', 'd', 'g', 'h'),  # 1: subtle optical activation
        ('z', 'd', 'g', 'h'),  # 2: slightly brighter active matte faceplate & sensor peak
        ('z', 'v', 'd', 'g'),  # 3: gently dimming back toward frame 0
    ]
    if powered:
        ring_col = 'W'
        f_base, f_up, f_edge, f_core = face_tones[face_phase % 4]
    else:
        ring_col = 'S' if pose == 'kneel' else 'L'
        f_base, f_up, f_edge, f_core = ('v', 'v', 'v', 'z')

    face_end = 6 if pose == 'fallen' else 8

    # 1) HEAD (rows 1..face_end, exact A-111 head silhouette!)
    for ry in range(1, min(face_end + 1, len(g))):
        row = g[ry]
        ks = [x for x in range(len(row)) if row[x] == 'K']
        if len(ks) < 2:
            continue
        left_k, right_k = ks[0], ks[-1]
        span = right_k - left_k - 1
        if span <= 0:
            continue

        for x in range(left_k + 1, right_k):
            dx = x - left_k
            if pose == 'fallen':
                if ry <= 2:
                    row[x] = 'L' if dx <= 2 else ('S' if dx <= 3 else ring_col)
                elif dx <= 2:
                    row[x] = 'M' if dx == 1 else 'L'
                elif dx == 3 or dx == span or ry == face_end:
                    row[x] = ring_col
                else:
                    row[x] = 'v'
                continue

            if ry == 1:
                row[x] = 'L' if dx == 1 else ('S' if dx == 2 else ring_col)
            elif ry == 2:
                if dx == 1:
                    row[x] = 'L'
                elif dx == 2:
                    row[x] = 'S'
                else:
                    row[x] = ring_col
            elif ry in (3, 4, 5, 6, 7):
                if dx == 1:
                    row[x] = 'L' if ry <= 5 else 'M'
                elif dx == 2:
                    row[x] = 'S' if ry <= 4 else 'L'
                elif dx == 3 or dx == span:
                    row[x] = ring_col
                else:
                    if ry == 3:
                        row[x] = f_base
                    elif ry == 4:
                        row[x] = f_up if (dx == 5 or dx == span - 2) else f_base
                    elif ry == 5:
                        row[x] = f_core if (dx == 5 or dx == span - 2) else f_edge
                    elif ry == 7:
                        row[x] = f_base if (4 < dx < span - 1) else ring_col
                    else:
                        row[x] = f_base
            else:  # ry == 8
                if dx == 1:
                    row[x] = 'M'
                elif dx == 2:
                    row[x] = 'L'
                else:
                    row[x] = ring_col

    # 2) TORSO, ROTARY SHOULDERS, WAIST & LEGS
    if pose != 'fallen':
        torso_start = 8 if pose == 'kneel' else 9
        body_end = len(g) - 1
        for ry in range(torso_start, body_end):
            row = g[ry]
            rel = ry - torso_start
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            if not non_k:
                continue
            left_x, right_x = non_k[0], non_k[-1]

            for x in non_k:
                if rel == 0:
                    if x <= left_x + 1 or x >= right_x - 1:
                        row[x] = 'z' if (x == left_x or x == right_x) else 'd'
                    elif x == left_x + 2:
                        row[x] = 'S'
                    else:
                        row[x] = 'W'
                elif rel == 1:
                    if x == left_x or x == right_x:
                        row[x] = 'd'
                    elif x == left_x + 1 or x == right_x - 1:
                        row[x] = 'S'
                    elif x == left_x + 2:
                        row[x] = 'L'
                    else:
                        row[x] = 'W'
                elif rel == 2:
                    if x <= left_x + 1 or x >= right_x - 1:
                        row[x] = 'z'
                    elif x == left_x + 2 or x == right_x - 2:
                        row[x] = 'd'
                    else:
                        row[x] = 'S'
                elif rel == 3:
                    if x == left_x or x == right_x:
                        row[x] = 'z'
                    elif (left_x + right_x) // 2 - 1 <= x <= (left_x + right_x) // 2 + 1:
                        row[x] = 'g'
                    else:
                        row[x] = 'd'
                elif rel == 4:
                    mid_x = (left_x + right_x) // 2
                    if x == mid_x and (right_x - left_x) >= 3:
                        row[x] = 'K'
                    elif x == left_x:
                        row[x] = 'L'
                    elif x == right_x:
                        row[x] = 'W'
                    else:
                        row[x] = 'S'
                else:
                    mid_x = (left_x + right_x) // 2
                    if x == mid_x and (right_x - left_x) >= 3:
                        row[x] = 'K'
                    elif x == left_x or x == right_x - 1:
                        row[x] = 'z'
                    else:
                        row[x] = 'S'
    else:
        # Fallen torso/legs lying flat
        for ry in range(face_end + 1, len(g) - 1):
            row = g[ry]
            non_k = [x for x in range(len(row)) if row[x] not in ('.', 'K')]
            for idx, x in enumerate(non_k):
                row[x] = 'z' if idx % 3 == 0 else ('L' if idx == 1 else 'S')

    return g


# Upright Steel Spanner (C-head open wrench) held by viewer-left pincer hand
SPANNER_UP = {
    -9: ".KK.KK.",
    -8: "KWSKWSK",
    -7: "KSL.SLK",
    -6: "KSLWSLK",
    -5: ".KMSMK.",
    -4: "..KWSK.",
    -3: "..KSLK.",
    -2: "..KWSK.",
    -1: ".KzdSK.",  # viewer-left pincer claw gripping the spanner handle
     0: ".KWSdK.",  # lower pincer prong + wrist joint
     1: "..KKK..",
}

# Attack[1] Windup: Spanner lifted higher & tilted slightly back ready to swing!
SPANNER_WINDUP = {
    -11: "KK.KK..",
    -10: "KWSKWSK",
     -9: "KSL.SLK",
     -8: "KSLWSLK",
     -7: ".KMSMK.",
     -6: "..KWSK.",
     -5: "..KSLK.",
     -4: "..KWSK.",
     -3: ".KzdSK.",
     -2: ".KWSdK.",
     -1: "..KKK..",
}

# Attack[2] Strike: Horizontal extended forward Steel Spanner Smash + crisp metallic motion arc!
SPANNER_STRIKE = {
    -4: ".....WSS...",
    -3: ".......WWK.",
    -2: "......KWSWK",
    -1: ".KKKKKKSL.K",
     0: "KdWSWSWWL.K",
     1: ".KKKKKKSL.K",
     2: "......KMLSK",
     3: ".......KKK.",
}

# Attack[3] Follow-through: Lowered forward spanner recovering after smash
SPANNER_FOLLOW = {
    -1: ".KKKKK.....",
     0: "KdWSWK.KK..",
     1: ".KKKKWSWKK.",
     2: "....KSL.SLK",
     3: ".....KMLSK.",
     4: "......KKK..",
}

# Death[1] Kneel: Lowered spanner resting near knee
SPANNER_KNEEL = {
    -6: ".KK.KK.",
    -5: "KWSKWSK",
    -4: "KSL.SLK",
    -3: "KSLWSLK",
    -2: ".KMSMK.",
    -1: ".KzdSK.",
     0: ".KWSdK.",
     1: "..KKK..",
}

# Death[2] Fallen: Spanner dropped cleanly on the ground to the left of collapsed robot (inside cell!)
SPANNER_FALLEN = {
    -2: ".KK.......",
    -1: "KWSWKKKKK.",
     0: "K.LWSWSWSK",
     1: "KMLSKKKKK.",
     2: ".KK.......",
}

# Compact forward mechanical Pincer Claw Hand (viewer-right hand)
PINCER_RIGHT_OPEN = {
    -1: ".KKK.",
     0: "KdWSK",
     1: "Kz.KK",
     2: "KdSLK",
     3: ".KKK.",
}

PINCER_RIGHT_PINCH = {
    -1: ".KKK.",
     0: "KdWSK",
     1: "KzdK.",
     2: "KdSLK",
     3: ".KKK.",
}

# Viewer-left empty pincer claw (shown during Attack[2..3] when right hand swings the spanner forward!)
PINCER_LEFT_OPEN = {
    -1: ".KKK.",
     0: "KWSdK",
     1: "KK.zK",
     2: "KSLdK",
     3: ".KKK.",
}

# --- REPAIR ANIMATION TOOLS (Dual Pincer Hands working forward with Spanner + Precision Screwdriver/Torch) ---
# Lower/front pincer holding Spanner turning/ratcheting forward (3 angles: up-tilt, flat, down-tilt)
REPAIR_SPANNER_UP = {
    -3: "......KK..",
    -2: "....KKWSK.",
    -1: "..KKWSWL.K",
     0: "KdWSWSML.K",
     1: ".KKKK.KMK.",
     2: ".......KK.",
}

REPAIR_SPANNER_FLAT = {
    -2: "......KK..",
    -1: ".KKKKKWSWK",
     0: "KdWSWSWL.K",
     1: ".KKKKKMLSK",
     2: "......KK..",
}

REPAIR_SPANNER_DOWN = {
    -1: ".KKKK.....",
     0: "KdWSWKK...",
     1: "..KKWSWKK.",
     2: "....KSL.SK",
     3: ".....KMLK.",
     4: "......KK..",
}

# Upper/secondary pincer holding a sleek precision repair driver / micro-caliper angled toward the weld point
REPAIR_DRIVER_A = {
    -1: ".KKKKK...",
     0: "KdYOKWSWK",
     1: ".KKKKKKK.",
}

REPAIR_DRIVER_B = {
    -1: "..KKKKK..",
     0: ".KdYOKWSK",
     1: "..KKKKKK.",
}


def draw_red_welding_laser(canvas, sx, sy, ex, ey, phase):
    """Draw a crisp pixel red welding laser from exact center of Atlas matte-black faceplate (sx, sy)
    to the welding work spot (ex, ey), with animated welding sparks!"""
    # Emitter lens glow right at the exact center of the matte-black circular face
    if phase == 0:
        # Aiming / charge-up red dot at center of face
        canvas[(sx, sy)] = 'R'
        canvas[(sx + 1, sy)] = 'r'
        return
    if phase == 5:
        # Cool-down: tiny residual red dot + 2 drifting cooling embers
        canvas[(sx, sy)] = 'r'
        for dx, dy, ch in ((0, -2, 'O'), (1, 1, 'R')):
            xx, yy = ex + dx, ey + dy
            if 1 <= xx <= 37 and 1 <= yy <= 39:
                canvas[(xx, yy)] = ch
        return

    # Active laser beam (phases 1..4) via crisp Bresenham-style pixel line
    steps = max(abs(ex - sx), abs(ey - sy))
    beam_core = 'F' if (phase % 2 == 1) else 'R'
    for i in range(steps + 1):
        t = i / float(steps) if steps > 0 else 0.0
        bx = int(round(sx + (ex - sx) * t))
        by = int(round(sy + (ey - sy) * t))
        if not (1 <= bx <= 37 and 1 <= by <= 39):
            continue
        if i == 0:
            # Bright red-hot laser origin at exact center of black faceplate
            canvas[(bx, by)] = 'y' if (phase % 2 == 0) else 'W'
            if 1 <= bx - 1:
                canvas[(bx - 1, by)] = 'R'
            canvas[(bx, by - 1)] = 'r'
            canvas[(bx, by + 1)] = 'r'
        elif i == steps:
            canvas[(bx, by)] = 'W'
        else:
            canvas[(bx, by)] = beam_core if (i % 2 == 0) else 'R'
            # Subtle 1px crimson glow below/above alternating along beam for vivid readability
            if phase in (2, 3) and i % 3 == 1 and by + 1 <= 39:
                if (bx, by + 1) not in canvas:
                    canvas[(bx, by + 1)] = 'r'

    # Lively animated welding spark bursts right at the weld point (ex, ey) (no black outline per VFX guide!)
    spark_patterns = {
        1: [
            (0, 0, 'W'), (-1, 0, 'y'), (1, 0, 'y'), (0, -1, 'y'), (0, 1, 'O'),
            (1, -2, 'O'), (-1, 2, 'R'), (2, 1, 'O'), (2, -1, 'R'),
        ],
        2: [
            (0, 0, 'W'), (-1, 0, 'W'), (1, 0, 'y'), (0, -1, 'y'), (0, 1, 'y'),
            (1, -1, 'O'), (-1, -2, 'y'), (2, -2, 'R'), (2, 0, 'O'), (1, 2, 'O'), (-2, 1, 'R'),
        ],
        3: [
            (0, 0, 'W'), (0, -1, 'W'), (1, 0, 'y'), (-1, 0, 'O'), (0, 1, 'y'),
            (-1, -1, 'O'), (2, -1, 'y'), (1, -3, 'R'), (2, 2, 'R'), (-1, 2, 'O'),
        ],
        4: [
            (0, 0, 'y'), (-1, 0, 'O'), (1, 0, 'O'), (0, -1, 'O'), (0, 1, 'R'),
            (1, -2, 'R'), (2, 1, 'y'), (-2, -1, 'R'),
        ],
    }
    for dx, dy, ch in spark_patterns.get(phase, []):
        xx, yy = ex + dx, ey + dy
        if 1 <= xx <= 37 and 1 <= yy <= 39:
            canvas[(xx, yy)] = ch


def scale_cell_120(frame, anchor_x=256, anchor_y=496):
    nw = int(round(CELL * SCALE_PCT))
    nh = int(round(CELL * SCALE_PCT))
    big = frame.resize((nw, nh), Image.Resampling.NEAREST)
    sx = int(round(anchor_x * SCALE_PCT)) - anchor_x
    sy = int(round(anchor_y * SCALE_PCT)) - anchor_y
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    out.paste(big.crop((sx, sy, sx + CELL, sy + CELL)), (0, 0))
    return out


def render_canvas_120(canvas):
    base = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    px = base.load()
    rgba_map = {k: hex_rgba(v) for k, v in PAL.items()}
    for (gx, gy), ch in canvas.items():
        if gy > 40:
            continue
        col = rgba_map[ch]
        x0 = OX + gx * S
        y0 = OY + gy * S
        for dy in range(S):
            for dx in range(S):
                xx, yy = x0 + dx, y0 + dy
                if 0 <= xx < CELL and 0 <= yy < CELL:
                    px[xx, yy] = col
    return scale_cell_120(base)


def stamp(canvas, art_dict, ax, ay, clamp_y=40):
    for dy, pat in art_dict.items():
        yy = ay + dy
        if yy > clamp_y or yy < 1:
            continue
        for dx, ch in enumerate(pat):
            if ch != '.':
                xx = ax + dx
                if 1 <= xx <= 40:
                    canvas[(xx, yy)] = ch


def build_frame(src_img, src_fi, spec):
    grid, gx0, gy0 = opt.read_base_frame(src_img, src_fi)
    pose = spec.get('pose', 'stand')
    face_phase = spec.get('face_phase', 0)
    powered = spec.get('powered', True)

    styled = style_atlas_body(grid, face_phase=face_phase, pose=pose, powered=powered)

    canvas = {}
    for ry, row in enumerate(styled):
        for rx, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + rx, gy0 + ry)] = ch

    # Find torso/hand edges cleanly
    hand_ry = min(11, len(styled) - 2)
    row_xs = [rx for rx, ch in enumerate(styled[hand_ry]) if ch != '.']
    left_hand_gx = gx0 + (min(row_xs) if row_xs else 0)
    right_hand_gx = gx0 + (max(row_xs) if row_xs else 11)

    mode = spec.get('hands', 'idle')
    claw_pinch = spec.get('claw_pinch', False)
    ldx = spec.get('ldx', 0)
    ldy = spec.get('ldy', 0)
    rdx = spec.get('rdx', 0)
    rdy = spec.get('rdy', 0)

    if mode == 'idle':
        stamp(canvas, SPANNER_UP, left_hand_gx - 4 + ldx, gy0 + 11 + ldy)
        canvas[(left_hand_gx, gy0 + 10 + ldy)] = 'z'
        canvas[(left_hand_gx - 1, gy0 + 10 + ldy)] = 'S'
        canvas[(left_hand_gx - 1, gy0 + 11 + ldy)] = 'd'
        stamp(canvas, PINCER_RIGHT_PINCH if claw_pinch else PINCER_RIGHT_OPEN, right_hand_gx - 1 + rdx, gy0 + 10 + rdy)

    elif mode == 'windup':
        stamp(canvas, SPANNER_WINDUP, left_hand_gx - 5, gy0 + 11)
        canvas[(left_hand_gx, gy0 + 9)] = 'z'
        canvas[(left_hand_gx - 1, gy0 + 9)] = 'S'
        canvas[(left_hand_gx - 1, gy0 + 10)] = 'd'
        stamp(canvas, PINCER_RIGHT_PINCH, right_hand_gx - 1, gy0 + 9)

    elif mode == 'strike':
        # Left empty pincer balances behind, right pincer smashes the spanner forward!
        stamp(canvas, PINCER_LEFT_OPEN, left_hand_gx - 3, gy0 + 10)
        stamp(canvas, SPANNER_STRIKE, right_hand_gx - 3, gy0 + 10)

    elif mode == 'follow':
        stamp(canvas, PINCER_LEFT_OPEN, left_hand_gx - 3, gy0 + 10)
        stamp(canvas, SPANNER_FOLLOW, right_hand_gx - 3, gy0 + 11)

    elif mode == 'kneel':
        stamp(canvas, SPANNER_KNEEL, left_hand_gx - 4, gy0 + 9)
        stamp(canvas, PINCER_RIGHT_OPEN, right_hand_gx - 1, gy0 + 8)

    elif mode == 'fallen':
        # Dropped spanner lying on ground to the left of fallen body (cleanly inside 512x512 cell)
        stamp(canvas, SPANNER_FALLEN, left_hand_gx - 6, 39)

    elif mode == 'repair':
        # Both pincer hands working forward on the repair target while red welding laser fires from exact center of face!
        rphase = spec.get('repair_phase', 0)
        # 1) Secondary (upper/back) pincer hand reaching forward with precision screwdriver/caliper
        driver = REPAIR_DRIVER_B if (rphase in (2, 4)) else REPAIR_DRIVER_A
        stamp(canvas, driver, right_hand_gx - 1, gy0 + 8)
        # Clean shoulder/arm link for upper tool
        canvas[(right_hand_gx - 1, gy0 + 8)] = 'z'
        # 2) Main (lower/front) pincer hand ratcheting the C-head Steel Spanner back and forth!
        if rphase in (0, 1):
            sp_art = REPAIR_SPANNER_UP
        elif rphase in (2, 4):
            sp_art = REPAIR_SPANNER_FLAT
        elif rphase == 3:
            sp_art = REPAIR_SPANNER_DOWN
        else:
            sp_art = REPAIR_SPANNER_FLAT
        stamp(canvas, sp_art, right_hand_gx - 2, gy0 + 11)
        # 3) Exact center of matte-black circular faceplate -> red welding laser to weld spot in front of tools!
        head_row = styled[5]
        head_ks = [rx for rx, ch in enumerate(head_row) if ch == 'K']
        if len(head_ks) >= 2:
            # Matte-black face spans dx=4..span-1 inside (left_k+1 .. right_k-1)
            face_cx = gx0 + head_ks[0] + 4 + (head_ks[-1] - head_ks[0] - 5) // 2
        else:
            face_cx = gx0 + 7
        face_cy = gy0 + 5
        weld_x = min(35, right_hand_gx + 7)
        weld_y = gy0 + 10 + (1 if rphase in (2, 3) else 0)
        draw_red_welding_laser(canvas, face_cx, face_cy, weld_x, weld_y, rphase)

    return render_canvas_120(canvas)


def build_all_sheets():
    sheets = {}

    # 1) Idle (4 frames: exact user-approved pure-white ring + 4-phase matte-black faceplate tone + right pincer micro-pinch)
    idle_src = Image.open(os.path.join(BASE_DIR, 'Idle.png')).convert('RGBA')
    idle_specs = [
        dict(fi=0, pose='stand',  face_phase=0, hands='idle', claw_pinch=False),
        dict(fi=0, pose='stand',  face_phase=1, hands='idle', claw_pinch=False),
        dict(fi=1, pose='squash', face_phase=2, hands='idle', claw_pinch=True),
        dict(fi=1, pose='squash', face_phase=3, hands='idle', claw_pinch=False),
    ]
    sheets['Idle'] = [build_frame(idle_src, sp['fi'], sp) for sp in idle_specs]

    # 2) Run (4 frames: athletic stride + spanner & pincer swing)
    run_src = Image.open(os.path.join(BASE_DIR, 'Run.png')).convert('RGBA')
    run_specs = [
        dict(pose='stand',       face_phase=0, hands='idle', ldx=0,  ldy=0,  rdx=0,  rdy=0,  claw_pinch=False),
        dict(pose='stride_wide', face_phase=1, hands='idle', ldx=-1, ldy=-1, rdx=1,  rdy=-1, claw_pinch=True),
        dict(pose='stand',       face_phase=2, hands='idle', ldx=0,  ldy=0,  rdx=0,  rdy=0,  claw_pinch=False),
        dict(pose='stride_tuck', face_phase=3, hands='idle', ldx=-1, ldy=-1, rdx=0,  rdy=0,  claw_pinch=False),
    ]
    sheets['Run'] = [build_frame(run_src, i, sp) for i, sp in enumerate(run_specs)]

    # 3) Attack (4 frames: ready -> lift spanner windup -> horizontal spanner smash -> follow-through)
    atk_src = Image.open(os.path.join(BASE_DIR, 'Attack.png')).convert('RGBA')
    atk_specs = [
        dict(pose='stand',  face_phase=0, hands='idle',   claw_pinch=False),
        dict(pose='windup', face_phase=1, hands='windup', claw_pinch=True),
        dict(pose='strike', face_phase=2, hands='strike', claw_pinch=True),
        dict(pose='follow', face_phase=3, hands='follow', claw_pinch=False),
    ]
    sheets['Attack'] = [build_frame(atk_src, i, sp) for i, sp in enumerate(atk_specs)]

    # 4) Death (5 frames: stagger -> kneel power-down -> fallen + dropped spanner -> white dissolve x2)
    death_src = Image.open(os.path.join(BASE_DIR, 'Death.png')).convert('RGBA')
    death_specs = [
        dict(pose='stand',  face_phase=0, hands='idle',   powered=True),
        dict(pose='kneel',  face_phase=0, hands='kneel',  powered=False),
        dict(pose='fallen', face_phase=0, hands='fallen', powered=False),
    ]
    death_frames = [build_frame(death_src, i, sp) for i, sp in enumerate(death_specs)]
    white_fallen = opt.silhouette(death_frames[2], (255, 255, 255, 255))
    death_frames.extend([white_fallen, white_fallen])
    sheets['Death'] = death_frames

    # 5) BeAttacked (2 frames: standard red hit-flash silhouette)
    idle0 = sheets['Idle'][0]
    shift = int(round(S * SCALE_PCT))
    sheets['BeAttacked'] = [
        opt.silhouette(idle0, (255, 0, 0, 255), -shift),
        opt.silhouette(idle0, (255, 0, 0, 255), 0),
    ]

    # 6) Repair (6 frames: focus/aim -> active red faceplate welding laser + dual-pincer spanner/driver repair x4 -> finish)
    repair_specs = [
        dict(fi=0, pose='stand',  face_phase=1, hands='repair', repair_phase=0),
        dict(fi=0, pose='stand',  face_phase=2, hands='repair', repair_phase=1),
        dict(fi=1, pose='squash', face_phase=2, hands='repair', repair_phase=2),
        dict(fi=1, pose='squash', face_phase=2, hands='repair', repair_phase=3),
        dict(fi=0, pose='stand',  face_phase=2, hands='repair', repair_phase=4),
        dict(fi=0, pose='stand',  face_phase=0, hands='repair', repair_phase=5),
    ]
    sheets['Repair'] = [build_frame(idle_src, sp['fi'], sp) for sp in repair_specs]

    return sheets


def build_previews(dst_dir, sheets):
    tile = 188
    pad = 8
    label_w = 136
    header = 30
    motions = ['Idle', 'Run', 'Attack', 'Repair', 'Death', 'BeAttacked']
    max_cols = max(len(sheets[m]) for m in motions)
    pw = label_w + max_cols * (tile + pad) + pad
    ph = header + len(motions) * (tile + pad) + pad
    prev = Image.new('RGBA', (pw, ph), (26, 30, 40, 255))
    draw = ImageDraw.Draw(prev)
    draw.text((10, 8), 'Atlas Repair Robot - All 6 Motions incl. Repair Laser Welding (A-111 120% scale, 512x512, ENDESGA 64)', fill=(160, 240, 200, 255))

    for r, m in enumerate(motions):
        cy = header + r * (tile + pad) + pad
        draw.text((10, cy + tile // 2 - 6), f'{m} ({len(sheets[m])}f)', fill=(230, 238, 248, 255))
        for i, fr in enumerate(sheets[m]):
            cx = label_w + i * (tile + pad) + pad
            bg = Image.new('RGBA', (tile, tile), (46, 52, 66, 255))
            crop = fr.crop((32, 136, 496, 512))  # 464x376
            cr = crop.resize((tile, int(tile * 376 / 464)), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, tile - cr.height))
            by = tile - cr.height + int((496 - 136) * cr.height / 376)
            ImageDraw.Draw(bg).line([(0, by), (tile - 1, by)], fill=(120, 220, 120, 160))
            prev.paste(bg, (cx, cy))
    prev_path = os.path.join(dst_dir, 'preview.png')
    prev.save(prev_path)
    print('wrote', prev_path)

    # Series comparison: RepairBot Idle & Attack vs A-111 / A-112 / A-113
    refs = [
        ('RepairBot Idle', sheets['Idle'][0]),
        ('RepairBot Atk',  sheets['Attack'][2]),
    ]
    for label, rel, fi in (
        ('A-111 Idle', os.path.join('A-111', 'Idle.png'), 0),
        ('A-111 Atk',  os.path.join('A-111', 'Attack.png'), 2),
        ('A-113 Idle', os.path.join('A-113', 'Idle.png'), 0),
    ):
        p = os.path.join(UNIT_DIR, rel)
        if os.path.exists(p):
            im = Image.open(p).convert('RGBA')
            refs.append((label, im.crop((fi * CELL, 0, (fi + 1) * CELL, CELL))))

    ctile = 180
    cw = pad + len(refs) * (ctile + pad)
    ch = header + ctile + 24 + pad
    comp = Image.new('RGBA', (cw, ch), (26, 30, 40, 255))
    cdraw = ImageDraw.Draw(comp)
    cdraw.text((10, 8), 'Robot Series Comparison: Atlas Repair Robot vs A-111 / A-113 (same 120% scale & ground y=496)', fill=(235, 240, 250, 255))
    for i, (name, fr) in enumerate(refs):
        cx = pad + i * (ctile + pad)
        col = (140, 245, 190, 255) if i < 2 else (225, 235, 248, 255)
        cdraw.text((cx + 4, header), name, fill=col)
        bg = Image.new('RGBA', (ctile, ctile), (46, 56, 66, 255) if i < 2 else (48, 54, 68, 255))
        crop = fr.crop((32, 136, 496, 512))
        cr = crop.resize((ctile, int(ctile * 376 / 464)), Image.Resampling.NEAREST)
        bg.alpha_composite(cr, (0, ctile - cr.height))
        by = ctile - cr.height + int((496 - 136) * cr.height / 376)
        ImageDraw.Draw(bg).line([(0, by), (ctile - 1, by)], fill=(120, 220, 120, 160))
        comp.paste(bg, (cx, header + 18))
    comp_path = os.path.join(dst_dir, 'comparison_series.png')
    comp.save(comp_path)
    print('wrote', comp_path)


def save_gifs(dst_dir, sheets):
    durations = {
        'Idle': 170,
        'Run': 135,
        'Attack': 135,
        'Repair': 140,
        'Death': 185,
        'BeAttacked': 140,
    }
    for m, frames in sheets.items():
        gif_frames = []
        for fr in frames:
            bg = Image.new('RGBA', (256, 256), (46, 52, 66, 255))
            crop = fr.crop((32, 136, 496, 512))  # 464x376
            cr = crop.resize((256, 207), Image.Resampling.NEAREST)
            bg.alpha_composite(cr, (0, 256 - 207))
            gif_frames.append(bg.convert('P', palette=Image.Palette.ADAPTIVE, colors=64))
        out_gif = os.path.join(dst_dir, f'repair_robot_{m}.gif')
        gif_frames[0].save(out_gif, save_all=True, append_images=gif_frames[1:], duration=durations[m], loop=0, disposal=2)
        print('wrote', out_gif)


def verify_sheets(dst_dir):
    sys.path.insert(0, ROOT)
    from Tools.Art.PixelStyle.after333_pixel_style import PALETTE_SET
    allowed = PALETTE_SET | {(255, 0, 0)}
    ok = True
    for m in ('Idle', 'Run', 'Attack', 'Repair', 'Death', 'BeAttacked'):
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
        status = 'PASS' if (partial == 0 and not off and border == 0 and all(494 <= y <= 497 for y in ymaxs)) else 'FAIL'
        if status != 'PASS':
            ok = False
        print(f'[{status}] {m}.png ({nf}f, {w}x{h}) colors={len(colors)} off={len(off)} partial={partial} ymax={ymaxs} border={border}')
        if off:
            print('  off-palette:', off)
    return ok


def main(dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    sheets = build_all_sheets()
    for m, frames in sheets.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, fr in enumerate(frames):
            sheet.alpha_composite(fr, (i * CELL, 0))
        out_p = os.path.join(dst_dir, f'{m}.png')
        sheet.save(out_p)
        print('wrote', out_p, sheet.size)

    build_previews(dst_dir, sheets)
    save_gifs(dst_dir, sheets)
    if not verify_sheets(dst_dir):
        sys.exit(1)


if __name__ == '__main__':
    dst = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    main(dst)
