"""화산파 1대제자 애니메이션 시트 생성 (승인 시안 v5 기준).

소림 1대제자(Assets/Unit/Shaolin_1st_Disciple)의 각 프레임을 12px 격자로 읽어 동작·컷 수·바닥 정렬을 그대로 따르고,
  - 갈색 무복 -> 검정 무복(v5와 같은 색), 머리 -> 검은 머리 + 상투,
  - 왼손(소림 장로의 막대기처럼) -> 세워 든 검, 공격은 앞으로 찌르기, 사망은 바닥에 떨어진 검,
  - 가슴 심장 쪽(화면 기준 몸통 오른쪽)에 사용자 매화(PlumBlossom_28.png)
를 적용한다. BeAttacked(빨강 실루엣)와 Death 마지막 두 컷(흰 실루엣)은 소림 원본과 같은 방식이다.

사용: py Tools/Art/PixelStyle/Characters/HuashanDisciple/build_animations.py TempBuild/HuashanPixel/anim
"""
import os
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SRC = os.path.join(ROOT, 'Assets', 'Unit', 'Shaolin_1st_Disciple')
S, OX, OY, CELL = 12, 4, 8, 512           # 아트 1px = 12px, 셀 안 격자 원점(소림과 동일)

SRC_PAL = {'#000000': 'K', '#e69c69': 'A', '#f6ca9f': 'B', '#ffffff': 'C',
           '#5d2c28': 'D', '#8a4836': 'E', '#bf6f4a': 'F'}
RECOLOR = {'D': 'd', 'E': 'e', 'F': 'f'}
PAL = {'K': '#000000', 'H': '#3d3d3d', 'h': '#5d5d5d', 'A': '#e69c69', 'B': '#f6ca9f', 'C': '#ffffff',
       'd': '#1b1b1b', 'e': '#5d5d5d', 'f': '#3d3d3d', 'Y': '#ffc825', 'g': '#c7cfdd', 'G': '#92a1b9',
       'N': '#8a4836'}

# 검 조각: (주먹 왼쪽 위 기준 dx, dy) -> 문자열. '.'은 건드리지 않음.
SWORD_UP = {   # 세워 든 검: 주먹 3칸, 좌우 외곽선 포함
    -10: "..K..", -9: ".KgK.", -8: ".KgK.", -7: ".KgK.", -6: ".KgK.",
    -5: ".KGK.", -4: ".KGK.", -3: ".KGK.", -2: ".KGK.", -1: "KYYYK",
    0: "KBBBK", 1: "KAAAK", 2: ".KNK.", 3: "..K..",
}
SWORD_UP_X0 = -1
SWORD_THRUST = {   # 앞으로 찌르기: 소림 손(2칸) 위치에 주먹, 코등이, 검신 8칸
    -2: "..K.........", -1: "KKYKKKKKKKK.", 0: "BBYggggGGGGK", 1: "AAYKKKKKKKK.", 2: "KKK.........",
}
SWORD_THRUST_X0 = 0
SWORD_LYING = {    # 바닥에 떨어진 검
    -1: ".KKYKKKKK.", 0: "KNNYgggGGK", 1: ".KKYKKKKK.",
}

# 프레임별 편집. 검은 소림 장로의 막대기처럼 화면 왼쪽 손(뒷손)으로 잡는다.
# left=(hx, hy): 소림 프레임에서 왼손 2x2 칸의 왼쪽 위 지역 좌표. 주먹은 왼쪽으로 한 칸 넓혀 검 손잡이를 감싸고,
# 검신은 몸·머리 왼쪽 가장자리를 따라 세운다. 오른손은 소림 원본 그대로 둔다.
# thrust: 공격 찌르기 컷은 소림에서도 왼팔이 가슴을 가로질러 앞으로 나가므로 그 손에 검을 쥔다.
FRAMES = {
    'Idle': [dict(left=(1, 11), plum=True), dict(left=(1, 11), plum=True)],
    'Run': [dict(left=(1, 11), plum=True), dict(left=(1, 10), plum=True),
            dict(left=(1, 11), plum=True), dict(left=(2, 10), plum=True)],
    'Attack': [dict(left=(1, 11), plum=True), dict(left=(1, 10), plum=True),
               dict(sword=('thrust', 9, 10), plum=False), dict(sword=('thrust', 8, 11), plum=False)],
    'Death': [dict(left=(1, 11), plum=True), dict(left=(1, 8), plum=False),
              dict(sword=('lying', 14, 8), plum=False), 'white', 'white'],
}


def read_frame(img, i):
    f = img.crop((i * CELL, 0, i * CELL + CELL, CELL))
    bb = f.getbbox()
    gx0, gy0 = (bb[0] - OX) // S, (bb[1] - OY) // S
    gx1, gy1 = (bb[2] - OX + S - 1) // S, (bb[3] - OY + S - 1) // S
    grid = []
    for gy in range(gy0, gy1):
        row = []
        for gx in range(gx0, gx1):
            p = f.getpixel((OX + gx * S + S // 2, OY + gy * S + S // 2))
            row.append('.' if p[3] < 128 else SRC_PAL['#%02x%02x%02x' % p[:3]])
        grid.append(row)
    return grid, gx0, gy0


def to_huashan(grid):
    g = [[RECOLOR.get(c, c) for c in row] for row in grid]
    top = g[0]
    L = top.index('K')
    # 머리카락: 머리 윗줄부터 아래로, 줄마다 뒤통수 쪽 칸 수만큼 검은 머리로 바꾼다
    rule = {1: 99, 2: 99, 3: 3, 4: 2, 5: 1, 6: 1, 7: 1}
    for k, n in rule.items():
        if k >= len(g):
            break
        row = g[k]
        j = next((x for x in range(max(L - 2, 1), len(row)) if row[x] in 'AB' and row[x - 1] == 'K'), None)
        if j is None:
            continue
        lead = 0
        while j + lead < len(row) and row[j + lead] == 'A':
            lead += 1
        cnt = n if k <= 2 else max(n, lead - 1)
        x = j
        while x < len(row) and row[x] in 'AB' and x - j < cnt:
            row[x] = 'H'
            x += 1
        if k >= 4 and x < len(row) and row[x] == 'B':
            row[x] = 'A'
    # 윗머리 하이라이트 (v5와 같은 위치)
    for k, xs in ((1, (1, 2)), (2, (1,))):
        row = g[k]
        j = next((x for x in range(len(row)) if row[x] == 'H'), None)
        if j is not None:
            for d in xs:
                if j + d < len(row) and row[j + d] == 'H':
                    row[j + d] = 'h'
    return g, L


def stamp(canvas, piece, x0, gx, gy):
    for dy, s in piece.items():
        for i, ch in enumerate(s):
            if ch != '.':
                canvas[(gx + x0 + i, gy + dy)] = ch


def build_frame(img, i, spec):
    grid, gx0, gy0 = read_frame(img, i)
    g, L = to_huashan(grid)
    if 'left' in spec:
        hx, hy = spec['left']
        for y in (hy, hy + 1):          # 원래 손의 오른쪽 외곽선 자리는 뒤의 몸통 색으로
            g[y][hx + 2] = g[y][hx + 3]
        spec = dict(spec, sword=('up', hx - 2, hy))
    canvas = {}
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch != '.':
                canvas[(gx0 + x, gy0 + y)] = ch
    # 상투 (머리 윗줄 위 두 줄)
    stamp(canvas, {-2: ".KKK.", -1: "KhHHK"}, 0, gx0 + L, gy0)
    kind, fx, fy = spec['sword']
    piece, x0 = {'up': (SWORD_UP, SWORD_UP_X0), 'thrust': (SWORD_THRUST, SWORD_THRUST_X0),
                 'lying': (SWORD_LYING, 0)}[kind]
    stamp(canvas, piece, x0, gx0 + fx, gy0 + fy)
    out = Image.new('RGBA', (CELL, CELL), (0, 0, 0, 0))
    for (gx, gy), ch in canvas.items():
        c = tuple(int(PAL[ch][k:k + 2], 16) for k in (1, 3, 5)) + (255,)
        x, y = OX + gx * S, OY + gy * S
        box = (max(x, 0), max(y, 0), min(x + S, CELL), min(y + S, CELL))
        if box[0] < box[2] and box[1] < box[3]:
            out.paste(c, box)
    if spec['plum']:
        # 몸통 오른쪽 외곽선 바로 안쪽, 몸통 윗줄(머리 아래 첫 줄)에 맞춘다 (v5: x=264, y=428)
        torso_row = 9
        right = max(x for x, ch in enumerate(g[torso_row]) if ch == 'K' and x <= 10)
        plum = Image.open(os.path.join(HERE, 'PlumBlossom_28.png')).convert('RGBA')
        out.alpha_composite(plum, (OX + (gx0 + right) * S - 28, OY + (gy0 + torso_row) * S))
    return out


def silhouette(frame, color, dx=0):
    a = frame.split()[3]
    solid = Image.new('RGBA', frame.size, color)
    out = Image.new('RGBA', frame.size, (0, 0, 0, 0))
    out.paste(solid, (dx, 0), a)
    return out


def main(dst):
    os.makedirs(dst, exist_ok=True)
    sheets = {}
    for motion, specs in FRAMES.items():
        img = Image.open(os.path.join(SRC, motion + '.png')).convert('RGBA')
        frames = []
        for i, spec in enumerate(specs):
            if spec == 'white':
                frames.append(silhouette(frames[2], (255, 255, 255, 255)))
            else:
                frames.append(build_frame(img, i, spec))
        sheets[motion] = frames
    idle0 = sheets['Idle'][0]
    sheets['BeAttacked'] = [silhouette(idle0, (255, 0, 0, 255), -15), silhouette(idle0, (255, 0, 0, 255))]
    for motion, frames in sheets.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i * CELL, 0))
        path = os.path.join(dst, motion + '.png')
        sheet.save(path)
        print('wrote', path, sheet.size)


if __name__ == '__main__':
    main(sys.argv[1])
