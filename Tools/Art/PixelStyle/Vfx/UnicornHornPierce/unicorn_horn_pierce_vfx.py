#!/usr/bin/env python3
"""유니콘(Unicorn) 원뿔형 파란 빛 관통 VFX 생성기 (v3 확정본).

규격 (UnicornHornVfx.cs 호환):
- 관통 시트 (`UnicornHornPierceVfx.png`): 6컷 가로 시트 5376 x 224 (셀 896 x 224 = 네이티브 112 x 28 x 8배)
- 단일 시트 (`UnicornHornSingleVfx.png`): 6컷 가로 시트 3072 x 192 (셀 512 x 192 = 네이티브 64 x 24 x 8배)
- 팔레트: ENDESGA 64 푸른 빛 6색 (순백·빙하 시안·시안·하늘·코발트·딥사파이어), 알파 0/255, 외곽선 없음
- 연출 구성 (왼쪽 빛나는 뿔 끝 -> 오른쪽 원뿔 형태로 날렵하게 퍼지며 관통):
  - 컷 0: 뿔 끝 성광 섬광 + 날렵한 푸른 빛 원뿔이 전방으로 분출 시작
  - 컷 1: 푸른 빛 원뿔이 전열 대상을 뚫고 지나가며 후방 충격 호·성광 발생
  - 컷 2: 절정 — 뿔 끝에서 후열 끝까지 날렵한 푸른 빛 원뿔이 일직선 관통
  - 컷 3: 관통 잔류 — 강한 중심 광선과 후열 관통 성광·빛줄기
  - 컷 4: 원뿔이 가느다란 푸른 빛줄기와 성광으로 수축하며 소멸 시작
  - 컷 5: 푸른 성진과 잔광이 깔끔하게 흩어지며 종료

사용:
  py Tools/Art/PixelStyle/Vfx/UnicornHornPierce/unicorn_horn_pierce_vfx.py [출력폴더]
기본 출력 폴더: TempBuild/UnicornHornPierceVfx (Assets/는 수정하지 않음)
"""
import math
import os
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'UnicornHornPierceVfx')

SCALE = 8
PAL = {
    'W': (0xff, 0xff, 0xff, 255),
    'I': (0x94, 0xfd, 0xff, 255),
    'C': (0x0c, 0xf1, 0xff, 255),
    'c': (0x00, 0x98, 0xdc, 255),
    'B': (0x00, 0x69, 0xaa, 255),
    'D': (0x00, 0x39, 0x6d, 255),
}
PRIORITY = {'D': 1, 'B': 2, 'c': 3, 'C': 4, 'I': 5, 'W': 6}


def make_grid(nw, nh):
    return [[None for _ in range(nw)] for _ in range(nh)]


def put(g, x, y, ch, nw, nh, override=False):
    ix, iy = int(round(x)), int(round(y))
    if 1 <= ix < nw - 1 and 1 <= iy < nh - 1:
        cur = g[iy][ix]
        if override or cur is None or PRIORITY[ch] >= PRIORITY[cur]:
            g[iy][ix] = ch


def draw_star(g, cx, cy, arm_h, arm_v, diag, nw, nh, bright=True):
    c_core = 'W' if bright else 'I'
    c_mid = 'I' if bright else 'C'
    c_tip = 'C' if bright else 'c'
    c_far = 'c' if bright else 'B'
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            if abs(dx) + abs(dy) <= 1:
                put(g, cx + dx, cy + dy, c_core, nw, nh)
    for d in range(1, arm_h + 1):
        t = d / float(max(1, arm_h))
        col = c_core if t < 0.35 else (c_mid if t < 0.65 else (c_tip if t < 0.85 else c_far))
        put(g, cx + d, cy, col, nw, nh)
        put(g, cx - d, cy, col, nw, nh)
    for d in range(1, arm_v + 1):
        t = d / float(max(1, arm_v))
        col = c_core if t < 0.30 else (c_mid if t < 0.60 else (c_tip if t < 0.82 else c_far))
        put(g, cx, cy + d, col, nw, nh)
        put(g, cx, cy - d, col, nw, nh)
        if d <= max(1, arm_v // 3):
            put(g, cx + 1, cy + d, c_mid, nw, nh)
            put(g, cx - 1, cy + d, c_mid, nw, nh)
            put(g, cx + 1, cy - d, c_mid, nw, nh)
            put(g, cx - 1, cy - d, c_mid, nw, nh)
    for d in range(1, diag + 1):
        t = d / float(max(1, diag))
        col = c_core if (d == 1 and bright) else (c_mid if t < 0.48 else (c_tip if t < 0.80 else c_far))
        for sx in (-1, 1):
            for sy in (-1, 1):
                put(g, cx + sx * d, cy + sy * d, col, nw, nh)


def draw_spark(g, cx, cy, col_c, col_o, nw, nh, big=False):
    put(g, cx, cy, col_c, nw, nh)
    if big:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            put(g, cx + dx, cy + dy, col_o, nw, nh)


def draw_light_cone(g, nw, nh, cy, x0, x1, r0, r1, phase, core_ratio=0.22, intensity=1.0, rays=True):
    length = max(1.0, float(x1 - x0))
    x_max = min(nw - 2, int(math.ceil(x1 + 5)))
    for ix in range(int(math.floor(x0)), x_max + 1):
        u_raw = (ix - x0) / length
        if u_raw < 0.0:
            continue
        u = min(1.0, u_raw)
        cone_r = r0 + (r1 - r0) * (u ** 0.90)
        ripple = 0.28 * math.sin(ix * 0.48 - phase * 1.7) + 0.18 * math.cos(ix * 0.29 + phase * 1.2)
        eff_r = max(0.75, cone_r + ripple * (0.20 + 0.80 * u))
        max_dy = int(math.ceil(eff_r + 1.0))

        for dy in range(-max_dy, max_dy + 1):
            ad = abs(dy)
            dist = ad / max(0.55, eff_r)
            if dist > 1.04:
                continue

            ray_angle = dy / max(1.0, cone_r)
            streak_ext = 3.2 * (1.0 - 0.72 * (dist ** 1.3)) + 1.8 * math.sin(dy * 1.8 + phase * 1.9)
            front_x = x1 + streak_ext - 3.4 * (dist ** 1.55)
            if ix > front_x:
                continue

            tip_dist = front_x - ix
            local_int = intensity
            if tip_dist < 4.0:
                local_int *= max(0.32, 0.32 + 0.68 * (tip_dist / 4.0))

            fan_ray = math.sin(ray_angle * 9.0 + (1 if dy >= 0 else -1) * (ix * 0.11 - phase * 1.4))
            stream_pulse = math.sin(ix * 0.38 - phase * 2.2 + ad * 0.55)

            if dist > 0.88 and (ix + dy * 2 + phase) % 3 == 0 and fan_ray < 0.25:
                continue

            core_lim = core_ratio * (1.0 - 0.12 * u) * local_int
            if (dist <= core_lim or (ad == 0 and tip_dist > 2.2)) and local_int >= 0.65:
                col = 'W'
            elif dist <= core_lim + 0.18 * local_int or (rays and fan_ray > 0.72 and dist <= 0.60 and local_int >= 0.75):
                col = 'I'
            elif dist <= 0.58 * local_int + (0.08 if fan_ray > 0.25 else 0.0):
                col = 'I' if (stream_pulse > 0.58 and dist < 0.38 and local_int >= 0.8) else 'C'
            elif dist <= 0.78:
                col = 'C' if (fan_ray > 0.18 and local_int >= 0.75) else 'c'
            elif dist <= 0.92:
                col = 'B' if (stream_pulse > -0.25) else 'D'
            else:
                col = 'D'

            put(g, ix, cy + dy, col, nw, nh)


def draw_pierce_wave_arcs(g, cx, cy, r_y, nw, nh, bright=True):
    c1 = 'W' if bright else 'I'
    c2 = 'I' if bright else 'C'
    c3 = 'C' if bright else 'c'
    for dy in range(-r_y, r_y + 1):
        t = abs(dy) / float(max(1, r_y))
        dx = int(round(2.0 - 4.8 * (t ** 1.45)))
        col = c1 if t < 0.28 else (c2 if t < 0.65 else c3)
        put(g, cx + dx, cy + dy, col, nw, nh)
        if t < 0.65:
            put(g, cx + dx - 1, cy + dy, c2 if t < 0.35 else 'c', nw, nh)


def build_pierce_frame(phase):
    nw, nh, cy = 112, 28, 14
    g = make_grid(nw, nh)
    inlet = 6

    if phase == 0:
        draw_light_cone(g, nw, nh, cy, inlet, 46, r0=0.9, r1=3.8, phase=0, core_ratio=0.25, intensity=1.0)
        draw_star(g, inlet, cy, arm_h=4, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 42, cy, 5, nw, nh, bright=True)
        for sx, sy, big in [(22, cy - 4, False), (34, cy + 5, False), (51, cy, True), (45, cy - 6, False), (47, cy + 6, False)]:
            draw_spark(g, sx, sy, 'W' if big else 'I', 'C', nw, nh, big=big)
    elif phase == 1:
        draw_light_cone(g, nw, nh, cy, inlet, 80, r0=1.0, r1=5.0, phase=1, core_ratio=0.24, intensity=1.0)
        draw_star(g, inlet, cy, arm_h=4, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 54, cy, 7, nw, nh, bright=True)
        draw_star(g, 54, cy, arm_h=5, arm_v=5, diag=4, nw=nw, nh=nh, bright=True)
        for sx, sy, big in [(26, cy - 5, False), (40, cy + 5, False), (66, cy - 6, True), (72, cy + 6, False), (85, cy, True), (82, cy - 4, False), (82, cy + 4, False)]:
            draw_spark(g, sx, sy, 'I' if big else 'C', 'c', nw, nh, big=big)
    elif phase == 2:
        draw_light_cone(g, nw, nh, cy, inlet, 105, r0=1.1, r1=5.8, phase=2, core_ratio=0.23, intensity=1.05)
        draw_star(g, inlet, cy, arm_h=4, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 54, cy, 8, nw, nh, bright=True)
        draw_star(g, 54, cy, arm_h=5, arm_v=6, diag=4, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 100, cy, 8, nw, nh, bright=True)
        draw_star(g, 102, cy, arm_h=6, arm_v=7, diag=5, nw=nw, nh=nh, bright=True)
        for sx, sy, big in [(24, cy - 4, False), (38, cy + 5, True), (68, cy - 7, False), (78, cy + 7, True), (90, cy - 8, True), (94, cy + 7, False), (109, cy - 4, False), (109, cy + 4, False)]:
            draw_spark(g, sx, sy, 'W' if big else 'I', 'C', nw, nh, big=big)
    elif phase == 3:
        draw_light_cone(g, nw, nh, cy, inlet + 2, 106, r0=0.9, r1=5.2, phase=3, core_ratio=0.19, intensity=0.95)
        draw_star(g, inlet + 2, cy, arm_h=3, arm_v=3, diag=1, nw=nw, nh=nh, bright=False)
        draw_star(g, 55, cy, arm_h=4, arm_v=5, diag=3, nw=nw, nh=nh, bright=True)
        draw_star(g, 103, cy, arm_h=5, arm_v=6, diag=4, nw=nw, nh=nh, bright=True)
        for sx, sy, big in [(30, cy - 5, True), (46, cy + 6, False), (72, cy - 7, True), (84, cy + 8, False), (96, cy - 8, False), (108, cy - 5, True), (108, cy + 5, False)]:
            draw_spark(g, sx, sy, 'I', 'c', nw, nh, big=big)
    elif phase == 4:
        draw_light_cone(g, nw, nh, cy, inlet + 10, 104, r0=0.6, r1=3.0, phase=4, core_ratio=0.14, intensity=0.72, rays=True)
        draw_star(g, 55, cy, arm_h=3, arm_v=3, diag=2, nw=nw, nh=nh, bright=False)
        draw_star(g, 102, cy, arm_h=3, arm_v=4, diag=3, nw=nw, nh=nh, bright=False)
        for sx, sy, big in [(18, cy - 3, False), (32, cy + 4, True), (48, cy - 6, False), (66, cy + 6, True), (82, cy - 6, True), (94, cy + 6, False), (108, cy - 2, False)]:
            draw_spark(g, sx, sy, 'I' if big else 'C', 'B', nw, nh, big=big)
    else:
        for sx, sy, c1, c2, big in [
            (20, cy - 2, 'C', 'B', False), (32, cy + 3, 'I', 'c', True), (44, cy - 4, 'C', 'B', False),
            (56, cy + 1, 'I', 'C', True), (64, cy - 5, 'c', 'D', False), (74, cy + 5, 'I', 'c', True),
            (84, cy - 3, 'C', 'B', False), (94, cy + 4, 'c', 'D', False), (102, cy - 1, 'I', 'C', True),
            (106, cy + 5, 'C', 'B', False), (105, cy - 5, 'c', 'D', False), (26, cy + 1, 'B', 'D', False),
        ]:
            draw_spark(g, sx, sy, c1, c2, nw, nh, big=big)
        for x in (38, 60, 88):
            put(g, x, cy, 'c', nw, nh)
            put(g, x + 1, cy, 'B', nw, nh)
    return g


def build_single_frame(phase):
    nw, nh, cy = 64, 24, 12
    g = make_grid(nw, nh)
    inlet = 4

    if phase == 0:
        draw_light_cone(g, nw, nh, cy, inlet, 30, r0=0.85, r1=3.2, phase=0, core_ratio=0.25, intensity=1.0)
        draw_star(g, inlet, cy, arm_h=3, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 28, cy, 4, nw, nh, bright=True)
        draw_spark(g, 34, cy, 'W', 'I', nw, nh, big=True)
        draw_spark(g, 22, cy - 4, 'I', 'C', nw, nh, big=False)
        draw_spark(g, 26, cy + 4, 'C', 'c', nw, nh, big=False)
    elif phase == 1:
        draw_light_cone(g, nw, nh, cy, inlet, 48, r0=0.95, r1=4.4, phase=1, core_ratio=0.24, intensity=1.0)
        draw_star(g, inlet, cy, arm_h=3, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 46, cy, 6, nw, nh, bright=True)
        draw_spark(g, 52, cy, 'W', 'I', nw, nh, big=True)
        for sx, sy, big in [(24, cy - 4, False), (36, cy + 5, True), (46, cy - 6, False), (48, cy + 6, False)]:
            draw_spark(g, sx, sy, 'I', 'C', nw, nh, big=big)
    elif phase == 2:
        draw_light_cone(g, nw, nh, cy, inlet, 56, r0=1.05, r1=5.0, phase=2, core_ratio=0.23, intensity=1.05)
        draw_star(g, inlet, cy, arm_h=3, arm_v=4, diag=2, nw=nw, nh=nh, bright=True)
        draw_pierce_wave_arcs(g, 53, cy, 7, nw, nh, bright=True)
        draw_star(g, 55, cy, arm_h=5, arm_v=6, diag=5, nw=nw, nh=nh, bright=True)
        for sx, sy, big in [(22, cy - 4, False), (34, cy + 5, True), (44, cy - 6, True), (50, cy + 6, False), (60, cy - 3, False), (60, cy + 3, False)]:
            draw_spark(g, sx, sy, 'W' if big else 'I', 'C', nw, nh, big=big)
    elif phase == 3:
        draw_light_cone(g, nw, nh, cy, inlet + 2, 57, r0=0.85, r1=4.4, phase=3, core_ratio=0.19, intensity=0.95)
        draw_star(g, inlet + 2, cy, arm_h=3, arm_v=3, diag=1, nw=nw, nh=nh, bright=False)
        draw_star(g, 55, cy, arm_h=4, arm_v=5, diag=4, nw=nw, nh=nh, bright=True)
        for sx, sy, big in [(26, cy - 5, True), (38, cy + 5, False), (48, cy - 6, False), (59, cy - 4, True), (59, cy + 4, False)]:
            draw_spark(g, sx, sy, 'I', 'c', nw, nh, big=big)
    elif phase == 4:
        draw_light_cone(g, nw, nh, cy, inlet + 8, 56, r0=0.6, r1=2.6, phase=4, core_ratio=0.14, intensity=0.72, rays=True)
        draw_star(g, 55, cy, arm_h=3, arm_v=3, diag=2, nw=nw, nh=nh, bright=False)
        for sx, sy, big in [(16, cy - 3, False), (28, cy + 4, True), (42, cy - 5, True), (52, cy + 5, False), (60, cy - 2, False)]:
            draw_spark(g, sx, sy, 'I' if big else 'C', 'B', nw, nh, big=big)
    else:
        for sx, sy, c1, c2, big in [
            (16, cy - 2, 'C', 'B', False), (26, cy + 3, 'I', 'c', True), (36, cy - 4, 'C', 'B', False),
            (46, cy + 4, 'I', 'c', True), (54, cy - 1, 'I', 'C', True), (58, cy + 4, 'C', 'B', False),
            (56, cy - 5, 'c', 'D', False),
        ]:
            draw_spark(g, sx, sy, c1, c2, nw, nh, big=big)
        put(g, 32, cy, 'c', nw, nh)
        put(g, 33, cy, 'B', nw, nh)
    return g


def render_sheet(frames_grids, nw, nh):
    sheet = Image.new('RGBA', (nw * len(frames_grids) * SCALE, nh * SCALE), (0, 0, 0, 0))
    for i, g in enumerate(frames_grids):
        tiny = Image.new('RGBA', (nw, nh), (0, 0, 0, 0))
        px = tiny.load()
        for y in range(nh):
            for x in range(nw):
                ch = g[y][x]
                if ch is not None:
                    px[x, y] = PAL[ch]
        sheet.paste(tiny.resize((nw * SCALE, nh * SCALE), Image.NEAREST), (i * nw * SCALE, 0))
    return sheet


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    os.makedirs(out_dir, exist_ok=True)
    pierce = render_sheet([build_pierce_frame(i) for i in range(6)], 112, 28)
    single = render_sheet([build_single_frame(i) for i in range(6)], 64, 24)
    pierce.save(os.path.join(out_dir, 'UnicornHornPierceVfx.png'))
    single.save(os.path.join(out_dir, 'UnicornHornSingleVfx.png'))
    print('Generated Unicorn VFX v3 in', out_dir)


if __name__ == '__main__':
    main()
