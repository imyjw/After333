#!/usr/bin/env python3
"""알라의 요술봉(RPG) 카드용 RPG-7 발사 VFX 스프라이트 생성기.

사용자 제공 RPG-7 카드 그림(올리브색 탄두, 회청색 발사관과 나팔형 후미, 주황 갈색 목제 방열판,
상단 조준기의 초록 렌즈, 앞 가늠쇠, 목제 권총 손잡이 2개)을 기준으로, 오른쪽을 향한 RPG-7을
64px 네이티브 격자에서 직접 다시 그린다. 결과물 3종:

1) RpgLauncherSheet.png   1024x512 x 4컷 = 4096x512 (네이티브 128x64, x8)
   f0 장전 대기 / f1 발사(탄두 이탈, 총구 화염 + 후폭풍) / f2 후폭풍 연기 / f3 연기 소멸
   발사관 중심선 y=32, 나팔 후미 왼쪽 끝 x=26, 총구 끝 x=93.
2) RpgRocketSheet.png     512x512 x 4컷 = 2048x512 (네이티브 64x64, x8) 비행 루프
   탄두 시작 x=31(=발사기 셀의 x=94), 탄두 끝 x=58, 중심선 y=32.
   발사기 셀 원점 + (63, 0) 네이티브(= +504 px)에 로켓 셀을 두면 장전 탄두와 정확히 겹친다.
3) RpgExplosionSheet.png  512x512 x 8컷 = 4096x512 (네이티브 64x64, x8) 착탄 폭발, 중심 (32, 32)

모든 그림은 ENDESGA 64 팔레트 + #000000 외곽선, 0/255 알파, 8x8 균일 블록이며 셀 외곽에 닿지 않는다.
화염·연기 같은 에너지 효과에는 외곽선을 쓰지 않는다. Assets/는 수정하지 않는다.

  py Tools/Art/PixelStyle/Vfx/RpgLauncher/rpg_launcher_vfx.py [out_dir]
기본 출력: TempBuild/RpgLauncherVfx
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'TempBuild', 'RpgLauncherVfx')

SCALE = 8
CY = 32
LAUNCH_OX = 26          # bell rim x in the launcher cell
ROCKET_OFFSET_X = 63    # rocket cell origin relative to launcher cell origin (native px)

HEX = {
    'K': '000000',
    # gunmetal (tube / bell)
    'T1': '92a1b9', 'T2': '657392', 'T3': '424c6e', 'T4': '2a2f4e', 'T5': '1a1932',
    # wood heat shield / grips
    'W1': 'e69c69', 'W2': 'bf6f4a', 'W3': '8a4836', 'W4': '5d2c28',
    # military green warhead
    'G1': '5ac54f', 'G2': '33984b', 'G3': '1e6f50', 'G4': '134c4c',
    # silver tip, sight lens
    'S': 'c7cfdd', 'L': 'd3fc7e',
    # fire
    'F0': 'ffffff', 'F1': 'ffeb57', 'F2': 'ffc825', 'F3': 'ffa214', 'F4': 'ff5000', 'F5': 'c64524', 'F6': '8e251d',
    # smoke
    'M1': 'c7cfdd', 'M2': 'b4b4b4', 'M3': '858585', 'M4': '5d5d5d', 'M5': '3d3d3d', 'M6': '272727',
}
RGB = {k: tuple(int(v[i:i + 2], 16) for i in (0, 2, 4)) for k, v in HEX.items()}


class Canvas:
    def __init__(self, w, h, margin=1):
        self.w, self.h, self.margin = w, h, margin
        self.c = np.full((h, w), '', dtype=object)

    def put(self, x, y, k):
        x, y = int(math.floor(x + 0.5)), int(math.floor(y + 0.5))
        m = self.margin
        if m <= x < self.w - m and m <= y < self.h - m:
            self.c[y, x] = k

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.c[y, x]
        return ''

    def paste(self, other, ox=0, oy=0):
        for y in range(other.h):
            for x in range(other.w):
                if other.c[y, x]:
                    self.put(x + ox, y + oy, other.c[y, x])

    def outline(self):
        pts = []
        for y in range(self.h):
            for x in range(self.w):
                if self.c[y, x]:
                    continue
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    if self.get(x + dx, y + dy) not in ('', 'K'):
                        pts.append((x, y))
                        break
        for x, y in pts:
            self.put(x, y, 'K')

    def image(self):
        a = np.zeros((self.h, self.w, 4), dtype=np.uint8)
        for y in range(self.h):
            for x in range(self.w):
                k = self.c[y, x]
                if k:
                    a[y, x] = (*RGB[k], 255)
        return Image.fromarray(a, 'RGBA').resize((self.w * SCALE, self.h * SCALE), Image.Resampling.NEAREST)


def shade(dy, h, ramp):
    """Pick a ramp colour from top (highlight) to bottom (deep shadow) of a cylinder of half-height h."""
    t = (dy + h + 0.5) / (2 * h + 1)
    if t < 0.22:
        return ramp[0]
    if t < 0.55:
        return ramp[1]
    if t < 0.84:
        return ramp[2]
    return ramp[3] if len(ramp) > 3 else ramp[2]


def column(cv, x, cy, h, ramp):
    hi = int(math.floor(h + 0.5))
    for dy in range(-hi, hi + 1):
        cv.put(x, cy + dy, shade(dy, hi, ramp))


TUBE = ('T1', 'T2', 'T3', 'T4')
BELL = ('T2', 'T3', 'T4', 'T5')
WOOD = ('W1', 'W2', 'W3', 'W4')
GREEN = ('G2', 'G2', 'G3', 'G4')


def draw_warhead(cv, x0, cy):
    """PG-7 style warhead: short neck cone, bulbous ogive body, silver fuze tip. x0 = base (rear) x."""
    for i in range(28):
        x = x0 + i
        if i < 3:
            h = 2 + i * 0.4
        elif i < 10:
            h = 3 + (i - 3) * 0.36
        elif i < 15:
            h = 5.5
        else:
            h = max(1.0, 5.5 - (i - 15) * 0.42)
        if i >= 25:
            column(cv, x, cy, 1, ('F0', 'S', 'S', 'T2'))
            continue
        column(cv, x, cy, h, GREEN)
    # band seams on the warhead body
    for sx in (x0 + 3, x0 + 15):
        hh = 3 if sx == x0 + 3 else 5
        for dy in range(-hh + 1, hh):
            cv.put(sx, cy + dy, 'G3')
    cv.put(x0 + 3, cy - 2, 'G2')
    # specular glint
    for i in (8, 9, 10, 11, 12):
        cv.put(x0 + i, cy - 4, 'G1')


def draw_launcher(cv, ox, cy, loaded=True):
    # flared exhaust bell
    for i in range(14):
        x = ox + i
        if i < 2:
            column(cv, x, cy, 6.5, ('T2', 'T3', 'T4', 'T5'))
        else:
            column(cv, x, cy, 6 - (i - 2) * 0.27, BELL)
    for dy in range(-5, 6):
        cv.put(ox + 1, cy + dy, 'T4' if dy > 1 else 'T3')
    # collar rings
    for x in (ox + 14, ox + 15, ox + 38, ox + 39):
        column(cv, x, cy, 4, TUBE)
    # wooden heat shield, slightly barrel-shaped with seams
    for i in range(16, 38):
        h = 5 if 19 <= i <= 34 else 4
        column(cv, ox + i, cy, h, WOOD)
    for sx in (ox + 23, ox + 30):
        for dy in range(-4, 5):
            cv.put(sx, cy + dy, 'W4' if dy > -3 else 'W3')
    # main tube
    for i in range(40, 66):
        column(cv, ox + i, cy, 3, TUBE)
    for x in (ox + 66, ox + 67):
        column(cv, x, cy, 3.5, TUBE)
    # optical sight block on top, green lens facing forward
    for x in range(ox + 38, ox + 46):
        for y in range(cy - 8, cy - 3):
            cv.put(x, y, 'T3' if y > cy - 7 else 'T2')
    for x in range(ox + 39, ox + 44):
        cv.put(x, cy - 8, 'T1')
    cv.put(ox + 45, cy - 7, 'L')
    cv.put(ox + 45, cy - 6, 'G1')
    for y in range(cy - 10, cy - 7):
        cv.put(ox + 40, y, 'T3')
        cv.put(ox + 41, y, 'T2')
    # front sight post
    for y in range(cy - 7, cy - 3):
        cv.put(ox + 61, y, 'T2')
        cv.put(ox + 62, y, 'T3')
    cv.put(ox + 60, cy - 7, 'T2')
    # rear wooden grip (raked back)
    for j in range(0, 8):
        bx = ox + 41 - j // 3
        cv.put(bx, cy + 4 + j, 'W2')
        cv.put(bx + 1, cy + 4 + j, 'W2' if j < 6 else 'W3')
        cv.put(bx + 2, cy + 4 + j, 'W3')
    # trigger housing + guard
    for x in range(ox + 48, ox + 56):
        for y in range(cy + 4, cy + 7):
            cv.put(x, y, 'T3' if y > cy + 4 else 'T2')
    for y in range(cy + 7, cy + 9):
        cv.put(ox + 49, y, 'T3')
    cv.put(ox + 50, cy + 9, 'T3')
    cv.put(ox + 51, cy + 9, 'T3')
    cv.put(ox + 51, cy + 7, 'T1')
    # front pistol grip (wood)
    for j in range(0, 8):
        bx = ox + 53 - j // 3
        cv.put(bx, cy + 7 + j, 'W2')
        cv.put(bx + 1, cy + 7 + j, 'W2' if j < 5 else 'W3')
        cv.put(bx + 2, cy + 7 + j, 'W3')
    if loaded:
        draw_warhead(cv, ox + 68, cy)
    else:
        # dark open muzzle
        for dy in range(-2, 3):
            cv.put(ox + 67, cy + dy, 'T5')
    cv.outline()


# ------------------------------------------------------------------ fire & smoke helpers
def jag(theta, phase, a=0.14, b=0.08):
    return 1.0 + a * math.sin(5 * theta + phase) + b * math.sin(9 * theta + 2.1 * phase)


def fire_disc(cv, cx, cy, r, phase=0.0, ramp=('F0', 'F1', 'F3', 'F4', 'F5'), cut=(0.32, 0.55, 0.76, 0.92)):
    ir = int(r * 1.3) + 2
    for dy in range(-ir, ir + 1):
        for dx in range(-ir, ir + 1):
            d = math.hypot(dx, dy)
            re = r * jag(math.atan2(dy, dx), phase)
            if d > re:
                continue
            u = d / re
            k = ramp[-1]
            for i, c in enumerate(cut):
                if u < c:
                    k = ramp[i]
                    break
            cv.put(cx + dx, cy + dy, k)


def smoke_puff(cv, cx, cy, r, ramp=('M2', 'M3', 'M4'), keep=1.0, seed=0):
    """Shaded smoke puff (light top-left), optional ordered-dither dissolve via `keep`."""
    ir = int(r) + 1
    bayer = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))
    for dy in range(-ir, ir + 1):
        for dx in range(-ir, ir + 1):
            if dx * dx + dy * dy > r * r:
                continue
            x, y = int(cx + dx), int(cy + dy)
            if keep < 1.0 and (bayer[(y + seed) % 4][(x + seed) % 4] + 0.5) / 16.0 > keep:
                continue
            lt = (dx + dy) / max(1.0, r)
            k = ramp[0] if lt < -0.45 else (ramp[1] if lt < 0.35 else ramp[2])
            cv.put(x, y, k)


def cone_flame(cv, x0, cy, length, half_w, direction, phase=0.0):
    """Horizontal flame cone starting at x0 extending `length` px toward `direction` (+1 right / -1 left)."""
    for i in range(int(length) + 1):
        t = i / max(1.0, length)
        w = half_w * (0.35 + 0.65 * math.sin(min(1.0, t * 1.25) * math.pi * 0.5)) * (1.0 - 0.75 * max(0.0, t - 0.55) / 0.45)
        w *= 1.0 + 0.12 * math.sin(i * 1.7 + phase)
        x = x0 + direction * i
        iw = int(math.ceil(w))
        for dy in range(-iw, iw + 1):
            if abs(dy) > w:
                continue
            n = abs(dy) / max(0.6, w)
            if t < 0.25 and n < 0.55:
                k = 'F0'
            elif t < 0.5 and n < 0.7:
                k = 'F1'
            elif t < 0.72:
                k = 'F3' if n < 0.75 else 'F4'
            else:
                k = 'F4' if n < 0.5 else 'F5'
            cv.put(x, cy + dy, k)


# ------------------------------------------------------------------ launcher frames
def launcher_frame(idx):
    cv = Canvas(128, 64)
    ox = LAUNCH_OX
    if idx == 0:
        w = Canvas(128, 64)
        draw_launcher(w, ox, CY, loaded=True)
        cv.paste(w)
    elif idx == 1:
        # backblast: smoke behind, roaring flame cone from the bell, muzzle flash in front
        for (sx, sy, r) in ((8, CY - 7, 4.5), (6, CY + 7, 4.5), (4, CY, 3.5)):
            smoke_puff(cv, sx, sy, r, ('M2', 'M3', 'M4'))
        cone_flame(cv, ox - 1, CY, 22, 7.5, -1, phase=0.6)
        w = Canvas(128, 64)
        draw_launcher(w, ox - 1, CY, loaded=False)
        cv.paste(w)
        # muzzle flash star
        mx = ox - 1 + 68
        cone_flame(cv, mx, CY, 13, 4.2, +1, phase=1.4)
        for dx, dy, k in ((3, -5, 'F1'), (4, -6, 'F3'), (3, 5, 'F1'), (4, 6, 'F3'), (1, -4, 'F0'), (1, 4, 'F0')):
            cv.put(mx + dx, CY + dy, k)
    elif idx == 2:
        for (sx, sy, r, ramp) in (
            (13, CY - 8, 5.5, ('M1', 'M2', 'M3')), (9, CY + 6, 6.0, ('M2', 'M3', 'M4')),
            (5, CY - 2, 4.5, ('M2', 'M3', 'M4')), (19, CY + 9, 4.0, ('M2', 'M3', 'M4')),
            (18, CY - 3, 4.5, ('M1', 'M2', 'M3')),
        ):
            smoke_puff(cv, sx, sy, r, ramp)
        for ex, ey in ((7, CY - 12), (3, CY + 9), (15, CY + 14), (11, CY - 1)):
            cv.put(ex, ey, 'F3')
        fire_disc(cv, ox - 2, CY, 3.2, 0.3, ('F1', 'F3', 'F4', 'F5'), (0.4, 0.7, 0.9))
        w = Canvas(128, 64)
        draw_launcher(w, ox, CY, loaded=False)
        cv.paste(w)
        # thin muzzle smoke
        mx = ox + 68
        for (sx, sy, r) in ((mx + 3, CY - 1, 2.5), (mx + 7, CY - 3, 2.0)):
            smoke_puff(cv, sx, sy, r, ('M1', 'M2', 'M3'))
    elif idx == 3:
        for (sx, sy, r, keep) in (
            (12, CY - 11, 6.0, 0.55), (7, CY + 4, 6.5, 0.5), (3, CY - 4, 3.5, 0.4),
            (19, CY + 10, 4.5, 0.45), (20, CY - 6, 4.5, 0.55),
        ):
            smoke_puff(cv, sx, sy, r, ('M2', 'M3', 'M4'), keep=keep, seed=1)
        for ex, ey in ((5, CY - 15), (17, CY + 15)):
            cv.put(ex, ey, 'F4')
        w = Canvas(128, 64)
        draw_launcher(w, ox, CY, loaded=False)
        cv.paste(w)
        mx = ox + 68
        smoke_puff(cv, mx + 6, CY - 4, 2.5, ('M1', 'M2', 'M3'), keep=0.5, seed=2)
    return cv.image()


# ------------------------------------------------------------------ rocket frames
def rocket_frame(idx):
    cv = Canvas(64, 64)
    phase = idx * 1.7
    # smoke trail (behind the flame)
    for j, (sx, r) in enumerate(((4 + (idx % 2), 2.5), (8 - (idx % 2), 3.0))):
        smoke_puff(cv, sx, CY + (1 if (j + idx) % 2 else -1), r, ('M1', 'M2', 'M3'), keep=0.55 + 0.2 * j, seed=idx)
    flame_len = (10, 12, 9, 11)[idx]
    cone_flame(cv, 21, CY, flame_len, 2.6 + 0.4 * (idx % 2), -1, phase=phase)
    w = Canvas(64, 64)
    # sustainer motor body + deployed tail fins
    for x in range(22, 31):
        column(w, x, CY, 1.4, TUBE)
    for x in range(22, 27):
        d = 27 - x
        w.put(x, CY - 1 - min(3, d // 1), 'T2')
        w.put(x, CY + 1 + min(3, d // 1), 'T3')
    w.put(21, CY, 'T4')
    draw_warhead(w, 31, CY)
    w.outline()
    cv.paste(w)
    return cv.image()


# ------------------------------------------------------------------ explosion frames
def explosion_frame(idx):
    cv = Canvas(64, 64, margin=2)
    c = 32
    rng = np.random.default_rng(7 + idx)
    if idx == 0:
        fire_disc(cv, c, c, 6.5, 0.0, ('F0', 'F0', 'F1', 'F2'), (0.5, 0.7, 0.88))
        for a in range(8):
            th = math.radians(a * 45 + 22.5)
            for r in range(6, 13 if a % 2 == 0 else 10):
                cv.put(c + math.cos(th) * r, c + math.sin(th) * r, 'F0' if r < 9 else 'F1')
    elif idx == 1:
        for a in range(10):
            th = math.radians(a * 36 + 10)
            for r in range(10, 21):
                cv.put(c + math.cos(th) * r, c + math.sin(th) * r, 'F1' if r < 16 else 'F3')
        fire_disc(cv, c, c, 12.5, 0.4, ('F0', 'F1', 'F2', 'F3', 'F4'), (0.34, 0.56, 0.76, 0.92))
    elif idx == 2:
        for (sx, sy, r) in ((c - 9, c - 13, 5), (c + 10, c - 12, 5), (c, c - 16, 5)):
            smoke_puff(cv, sx, sy, r, ('M3', 'M4', 'M5'))
        fire_disc(cv, c, c, 16.5, 1.1, ('F0', 'F1', 'F3', 'F4', 'F5'), (0.22, 0.48, 0.72, 0.9))
        for _ in range(10):
            th = rng.uniform(0, 2 * math.pi)
            r = rng.uniform(19, 25)
            cv.put(c + math.cos(th) * r, c + math.sin(th) * r, 'F2')
            cv.put(c + math.cos(th) * (r - 1), c + math.sin(th) * (r - 1), 'F4')
    elif idx == 3:
        for (sx, sy, r) in ((c - 12, c - 12, 7), (c + 12, c - 11, 7), (c, c - 17, 7), (c - 15, c + 4, 6), (c + 15, c + 5, 6)):
            smoke_puff(cv, sx, sy, r, ('M3', 'M4', 'M5'))
        fire_disc(cv, c, c + 1, 17.5, 2.0, ('F1', 'F2', 'F3', 'F4', 'F5', 'F6'), (0.18, 0.36, 0.6, 0.8, 0.93))
        for _ in range(12):
            th = rng.uniform(0, 2 * math.pi)
            r = rng.uniform(22, 28)
            cv.put(c + math.cos(th) * r, c + math.sin(th) * r, 'F3')
    elif idx == 4:
        puffs = ((c - 11, c - 10, 9), (c + 11, c - 10, 9), (c, c - 15, 9), (c - 14, c + 6, 8), (c + 14, c + 6, 8), (c, c + 6, 9))
        for (sx, sy, r) in puffs:
            smoke_puff(cv, sx, sy, r, ('M3', 'M4', 'M5'))
        fire_disc(cv, c, c - 1, 10.5, 2.7, ('F1', 'F3', 'F4', 'F5', 'F6'), (0.2, 0.45, 0.7, 0.88))
        for (fx, fy) in ((c - 12, c + 7), (c + 12, c + 6), (c - 4, c - 14), (c + 6, c - 12)):
            fire_disc(cv, fx, fy, 3.2, fx * 0.3, ('F3', 'F4', 'F5'), (0.45, 0.8))
        for _ in range(10):
            th = rng.uniform(0, 2 * math.pi)
            r = rng.uniform(22, 28)
            cv.put(c + math.cos(th) * r, c + math.sin(th) * r, 'F4')
    elif idx == 5:
        puffs = ((c - 12, c - 13, 9), (c + 12, c - 13, 9), (c, c - 18, 9), (c - 15, c + 3, 8), (c + 15, c + 3, 8), (c, c + 2, 9))
        for (sx, sy, r) in puffs:
            smoke_puff(cv, sx, sy, r, ('M3', 'M4', 'M5'))
        fire_disc(cv, c, c - 2, 5.5, 3.3, ('F3', 'F4', 'F5', 'F6'), (0.35, 0.65, 0.88))
        for (ex, ey) in ((c - 20, c + 12), (c + 21, c + 10), (c - 6, c + 16), (c + 8, c - 26)):
            cv.put(ex, ey, 'F3')
    elif idx == 6:
        puffs = ((c - 13, c - 16, 9), (c + 13, c - 16, 9), (c, c - 21, 8), (c - 16, c, 8), (c + 16, c, 8), (c, c - 2, 8))
        for i, (sx, sy, r) in enumerate(puffs):
            smoke_puff(cv, sx, sy, r, ('M3', 'M4', 'M5'), keep=0.62, seed=i)
        for (ex, ey) in ((c - 18, c + 10), (c + 19, c + 8), (c + 3, c + 12)):
            cv.put(ex, ey, 'F4')
    elif idx == 7:
        puffs = ((c - 14, c - 19, 8), (c + 14, c - 19, 8), (c, c - 24, 6), (c - 17, c - 3, 7), (c + 17, c - 3, 7))
        for i, (sx, sy, r) in enumerate(puffs):
            smoke_puff(cv, sx, sy, r, ('M4', 'M4', 'M5'), keep=0.28, seed=i + 2)
        cv.put(c - 17, c + 8, 'F5')
        cv.put(c + 18, c + 6, 'F5')
    return cv.image()


def sheet(frames):
    w = sum(f.width for f in frames)
    s = Image.new('RGBA', (w, frames[0].height), (0, 0, 0, 0))
    x = 0
    for f in frames:
        s.alpha_composite(f, (x, 0))
        x += f.width
    return s


def main(dst):
    os.makedirs(dst, exist_ok=True)
    lf = [launcher_frame(i) for i in range(4)]
    rf = [rocket_frame(i) for i in range(4)]
    ef = [explosion_frame(i) for i in range(8)]
    for name, fr in (('RpgLauncherSheet.png', lf), ('RpgRocketSheet.png', rf), ('RpgExplosionSheet.png', ef)):
        p = os.path.join(dst, name)
        sheet(fr).save(p)
        print('wrote', p, sheet(fr).size)

    # ---------------- contact preview
    bgc = (34, 38, 50, 255)
    pv = Image.new('RGBA', (1072, 600), (22, 24, 32, 255))
    d = ImageDraw.Draw(pv)
    d.text((10, 6), "Allah's Wand (RPG) VFX - Launcher 4 / Rocket 4 / Explosion 8 frames (native 64px grid x8)", fill=(255, 235, 160, 255))
    labels_l = ['L0: Loaded', 'L1: Fire + Backblast', 'L2: Backblast Smoke', 'L3: Smoke Fade']
    for i, f in enumerate(lf):
        x, y = 8 + i * 266, 26
        d.text((x + 2, y), labels_l[i], fill=(245, 230, 205, 255))
        t = Image.new('RGBA', (256, 128), bgc)
        t.alpha_composite(f.resize((256, 128), Image.Resampling.NEAREST))
        pv.paste(t, (x, y + 14))
    for i, f in enumerate(rf):
        x, y = 8 + i * 134, 180
        d.text((x + 2, y), f'R{i}: Rocket', fill=(245, 230, 205, 255))
        t = Image.new('RGBA', (128, 128), bgc)
        t.alpha_composite(f.resize((128, 128), Image.Resampling.NEAREST))
        pv.paste(t, (x, y + 14))
    for i, f in enumerate(ef):
        x, y = 8 + i * 132, 340 + (0 if i < 8 else 0)
        d.text((x + 2, y), f'E{i}', fill=(245, 230, 205, 255))
        t = Image.new('RGBA', (124, 124), bgc)
        t.alpha_composite(f.resize((124, 124), Image.Resampling.NEAREST))
        pv.paste(t, (x, y + 14))
    # big launcher hero
    hero = Image.new('RGBA', (512, 128), bgc)
    hero.alpha_composite(lf[0].resize((256, 128), Image.Resampling.NEAREST).crop((0, 0, 256, 128)).resize((512, 256), Image.Resampling.NEAREST).crop((0, 64, 512, 192)))
    pv.paste(hero, (552, 196))
    d.text((554, 182), 'Loaded launcher x2', fill=(245, 230, 205, 255))
    pv.save(os.path.join(dst, 'preview.png'))
    print('wrote preview')

    # ---------------- battlefield demo GIF (target right, then target left)
    W, H = 960, 360
    tile = 64
    lb_x, rb_x, top = 40, W - 40 - 2 * tile, 20
    # One board tile = 64 screen px = one 512 cell. Suggested runtime display scale: launcher/rocket x2 (= 1024 px
    # per 128-native launcher cell -> about 3 tiles wide), explosion x2 (about 2 tiles).
    ds = 2
    small = lambda im: im.resize((im.width // SCALE * ds, im.height // SCALE * ds), Image.Resampling.NEAREST)
    L = [small(f) for f in lf]
    R = [small(f) for f in rf]
    E = [small(f) for f in ef]
    unit_p = os.path.join(ROOT, 'Assets', 'Unit', 'Goblin', 'Idle.png')
    unit = Image.open(unit_p).convert('RGBA').crop((0, 0, 512, 512)).resize((64, 64), Image.Resampling.NEAREST) if os.path.exists(unit_p) else None

    def board(target):
        im = Image.new('RGBA', (W, H), (30, 34, 44, 255))
        dd = ImageDraw.Draw(im)
        for bx in (lb_x, rb_x):
            for col in range(2):
                for row in range(5):
                    x0, y0 = bx + col * tile, top + row * tile
                    dd.rectangle([x0, y0, x0 + tile - 1, y0 + tile - 1],
                                 fill=(48, 54, 68, 255) if (row + col) % 2 else (42, 48, 60, 255), outline=(74, 84, 104, 255))
        if unit is not None and target:
            u = unit if target[0] > W // 2 else unit.transpose(Image.FLIP_LEFT_RIGHT)
            im.alpha_composite(u, (target[0] - 32, target[1] - 36))
        return im

    frames, durs = [], []
    for side in (+1, -1):
        tx = rb_x + tile + tile // 2 if side > 0 else lb_x + tile // 2
        ty = top + (3 if side > 0 else 1) * tile + tile // 2
        flip = (lambda im: im) if side > 0 else (lambda im: im.transpose(Image.FLIP_LEFT_RIGHT))
        lw, lh = 128 * ds, 64 * ds
        lx = W // 2 - lw // 2  # launcher cell centred on screen centre, same y as the target
        ly = ty - lh // 2
        rocket_x0 = lx + (ROCKET_OFFSET_X * ds if side > 0 else lw - ROCKET_OFFSET_X * ds - 64 * ds)
        nose = 58 * ds if side > 0 else (64 - 58) * ds
        seq = []
        # appear (fade), hold, fire
        for a in (0.35, 0.7, 1.0, 1.0, 1.0):
            seq.append(('L', 0, a, None, None, 90))
        seq.append(('L', 1, 1.0, rocket_x0, 0, 60))
        # straight flight until the nose reaches the target centre
        dist = (tx - nose) - rocket_x0
        steps = 6
        for s in range(1, steps + 1):
            li = 2 if s < 3 else 3
            la = 1.0 if s < 4 else max(0.0, 1.0 - (s - 3) * 0.33)
            seq.append(('L', li, la, rocket_x0 + int(dist * s / steps), s % 4, 50))
        for e in range(8):
            seq.append(('E', e, 0.0, None, None, 70))
        seq.append(('N', 0, 0, None, None, 300))
        for kind, li, la, rx, ri, dur in seq:
            im = board((tx, ty))
            if kind == 'L' and la > 0:
                spr = flip(L[li]).copy()
                if la < 1.0:
                    al = np.array(spr)
                    al[..., 3] = (al[..., 3] * la).astype(np.uint8)
                    spr = Image.fromarray(al, 'RGBA')
                im.alpha_composite(spr, (lx, ly))
            if rx is not None:
                im.alpha_composite(flip(R[ri]), (rx, ty - 32 * ds))
            if kind == 'E':
                im.alpha_composite(E[li], (tx - 32 * ds, ty - 32 * ds))
            frames.append(im.convert('RGB').quantize(colors=200, method=Image.Quantize.MEDIANCUT))
            durs.append(dur)
    gp = os.path.join(dst, 'rpg_board.gif')
    frames[0].save(gp, save_all=True, append_images=frames[1:], duration=durs, loop=0, disposal=2)
    print('wrote', gp)


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT)
