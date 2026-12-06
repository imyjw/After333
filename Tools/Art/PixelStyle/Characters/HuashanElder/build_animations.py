"""화산파 장로 애니메이션 시트 생성.

기준: 사용자가 손본 장로 시안(TempBuild/HuashanPixel/HuashanElder_Concept.png)과
      사용자가 손본 화산파 1대제자 시트(TempBuild/HuashanPixel/anim/*.png). 장로는 1대제자 Idle 첫 컷에서 만들었으므로
      1대제자 각 프레임에 같은 변경을 적용한다.
  1) 1대제자 검을 지우고 장로 검(사용자 ElderSword, 시안에서 픽셀 그대로 잘라냄)을 붙인다.
     - 세워 든 검(Idle/Run/Attack 0–1/Death 0–1): 1대제자 금 코등이 위치만큼 옮긴다.
     - 찌르기(Attack 2–3): 장로 검을 시계 방향 90도 돌려 주먹을 1대제자 주먹 자리에 맞춘다.
     - 쓰러짐(Death 2): 돌린 검을 바닥에 눕혀 몸 뒤에 놓는다.
  2) 머리: 회색 머리(#5d5d5d→#b4b4b4, #3d3d3d→#858585), 흰자 없앰, 옅은 눈썹, 흰 턱수염(눈 위치 기준 규칙).
  3) 시안에서 사용자가 직접 고친 픽셀(규칙 결과와 다른 픽셀)을 눈 위치 기준으로 옮겨 적용한다.
     밑바탕(1대제자 픽셀)이 Idle 첫 컷과 같을 때만 적용해 다른 자세에서 엉뚱한 곳에 찍히지 않게 한다.
  4) BeAttacked = Idle 첫 컷 빨강 실루엣 2컷, Death 3–4 = Death 2 흰 실루엣 (1대제자 시트와 같은 방식).

사용: py Tools/Art/PixelStyle/Characters/HuashanElder/build_animations.py TempBuild/HuashanPixel TempBuild/HuashanPixel/elder_anim
"""
import os
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
S, OX, OY, CELL = 12, 4, 4, 512            # 격자: 칸 (c, r)의 왼쪽 위 = (4 + 12c, 4 + 12r)
SWORD = os.path.join(HERE, 'ElderSword.png')
SWORD_C0, SWORD_R0 = 13, 23                 # 시안에서 장로 검 6x16칸의 왼쪽 위 칸
IDLE_GUARD = (14, 35)                       # 1대제자 Idle 첫 컷 금 코등이(3칸) 왼쪽 칸
IDLE_EYE = (20, 31)                         # 1대제자 Idle 첫 컷 앞쪽 눈동자 윗칸

BLACK = (0, 0, 0, 255)
SKIN = (0xf6, 0xca, 0x9f, 255)
WHITE = (255, 255, 255, 255)
BROW = (0xc7, 0xcf, 0xdd, 255)
GOLD = (0xff, 0xc8, 0x25, 255)
HAIR = {(0x5d, 0x5d, 0x5d, 255): (0xb4, 0xb4, 0xb4, 255), (0x3d, 0x3d, 0x3d, 255): (0x85, 0x85, 0x85, 255)}
SWORD_COLORS = {BLACK, GOLD, (0xc7, 0xcf, 0xdd, 255), (0x92, 0xa1, 0xb9, 255), SKIN, (0xe6, 0x9c, 0x69, 255),
                (0x8a, 0x48, 0x36, 255)}

# eye=(앞 눈동자 칸), closed=눈 감음(한 줄), sword: 'up'(코등이 자동 탐지) / ('thrust', 주먹 왼쪽 위 칸) / ('lying',)
FRAMES = {
    'Idle': [dict(eye=(20, 31)), dict(eye=(20, 32))],
    # Run 3은 머리가 좁아 장로 검(1대제자 검보다 오른쪽으로 1칸 넓음)이 앞 눈을 가리므로 검을 1칸 왼쪽으로
    'Run': [dict(eye=(21, 31)), dict(eye=(21, 32)), dict(eye=(20, 31)), dict(eye=(20, 32), sword_dx=-1)],
    'Attack': [dict(eye=(20, 31)), dict(eye=(20, 31)),
               dict(eye=(21, 31), sword=('thrust', 25, 35)), dict(eye=(22, 32), sword=('thrust', 24, 37))],
    'Death': [dict(eye=(20, 31)), dict(eye=(21, 35), closed=True),
              dict(eye=(25, 37), closed=True, sword=('lying',), hair_c0=21), 'white', 'white'],   # 열 18–20은 몸통 무복
}


def box(c, r):
    return (OX + c * S, OY + r * S, OX + c * S + S, OY + r * S + S)


def cell(img, c, r):
    x, y = OX + c * S + S // 2, OY + r * S + S // 2
    if not (0 <= x < CELL and 0 <= y < CELL):
        return (0, 0, 0, 0)
    return img.getpixel((x, y))


def fill(img, c, r, color):
    img.paste(color, box(c, r))


def sword_cells():
    """사용자 검 그림(6x16칸)에서 칠해진 칸 목록 (검 격자 좌표)."""
    sw = Image.open(SWORD).convert('RGBA')
    xs = [round(i * sw.width / 6) for i in range(7)]
    ys = [round(i * sw.height / 16) for i in range(17)]
    return {(c, r) for r in range(16) for c in range(6)
            if sw.getpixel(((xs[c] + xs[c + 1]) // 2, (ys[r] + ys[r + 1]) // 2))[3] > 128}


def elder_sword_image(elder, cells):
    """시안에서 장로 검 픽셀만 잘라낸 72x192 그림."""
    out = Image.new('RGBA', (6 * S, 16 * S), (0, 0, 0, 0))
    for c, r in cells:
        out.paste(elder.crop(box(SWORD_C0 + c, SWORD_R0 + r)), (c * S, r * S))
    return out


def find_guard(img):
    for r in range(20, 42):
        for c in range(8, 20):
            if all(cell(img, c + k, r) == GOLD for k in range(3)) and cell(img, c - 1, r) == BLACK:
                return c, r
    raise ValueError('upright sword guard not found')


def apply_head(img, spec):
    ax, ay = spec['eye']
    closed = spec.get('closed', False)
    c0, c1 = spec.get('hair_c0', ax - 6), ax + 6
    for r in range(0, ay + 2):                       # 회색 머리
        for c in range(c0, c1 + 1):
            x0, y0, x1, y1 = box(c, r)
            for y in range(max(y0, 0), min(y1, CELL)):
                for x in range(max(x0, 0), min(x1, CELL)):
                    p = img.getpixel((x, y))
                    if p in HAIR:
                        img.putpixel((x, y), HAIR[p])
    for r in (ay, ay + 1):                           # 흰자 -> 피부
        for c in range(ax - 4, c1 + 1):
            if cell(img, c, r) == WHITE:
                fill(img, c, r, SKIN)
    for c in (ax - 1, ax, ax + 3, ax + 4):            # 눈썹
        if cell(img, c, ay - 1) == SKIN:
            fill(img, c, ay - 1, BROW)
    b = ay + (1 if closed else 2)                     # 턱수염 줄
    for c in range(ax - 1, ax + 4):
        if cell(img, c, b) == SKIN:
            fill(img, c, b, WHITE)
    for c, r in ((ax, b + 1), (ax + 1, b + 1), (ax, b + 2)):   # 가슴으로 늘어진 수염
        p = cell(img, c, r)
        if p[3] and p != BLACK:
            fill(img, c, r, WHITE)


def clear_cells(img, cells):
    for c, r in cells:
        fill(img, c, r, (0, 0, 0, 0))


def _paste_clipped(img, piece, x, y, behind):
    for py in range(piece.height):
        for px in range(piece.width):
            p = piece.getpixel((px, py))
            tx, ty = x + px, y + py
            if p[3] and 0 <= tx < CELL and 0 <= ty < CELL - 16:
                if not behind or img.getpixel((tx, ty))[3] == 0:
                    img.putpixel((tx, ty), p)


def build_frame(disc, spec, ctx, with_tweak=True):
    img = disc.copy()
    kind = spec.get('sword', ('up',))
    if kind[0] == 'up':
        gc, gr = find_guard(disc)
        dx, dy = gc - IDLE_GUARD[0], gr - IDLE_GUARD[1]
        clear_cells(img, [(c + dx, r + dy) for c, r in ctx['disc_sword']])
        dx += spec.get('sword_dx', 0)
    elif kind[0] == 'thrust':
        fx, fy = kind[1], kind[2]
        for r in range(fy - 2, fy + 4):
            for c in range(fx if r in (fy, fy + 1) else fx + 1, fx + 12):
                if cell(img, c, r) in SWORD_COLORS:
                    fill(img, c, r, (0, 0, 0, 0))
    else:   # lying: 1대제자 바닥 검 (열 31–40, 행 38–40)
        for r in range(38, 41):
            for c in range(31, 41):
                fill(img, c, r, (0, 0, 0, 0))
    apply_head(img, spec)
    if with_tweak:
        ex, ey = spec['eye'][0] - IDLE_EYE[0], spec['eye'][1] - IDLE_EYE[1]
        for (x, y), color in ctx['tweak'].items():
            tx, ty = x + ex * S, y + ey * S
            # 칸 전체가 Idle 첫 컷과 같은 밑바탕일 때만 (예: 가슴 매화가 그대로 보이는 컷)
            c, r = (x - OX) // S, (y - OY) // S
            src = ctx['idle0'].crop(box(c, r))
            dst_box = box(c + ex, r + ey)
            if 0 <= dst_box[0] and 0 <= dst_box[1] and dst_box[2] <= CELL and dst_box[3] <= CELL and                     disc.crop(dst_box).tobytes() == src.tobytes():
                img.putpixel((tx, ty), color)
    sword = ctx['sword_img']
    if kind[0] == 'up':
        _paste_clipped(img, sword, OX + (SWORD_C0 + dx) * S, OY + (SWORD_R0 + dy) * S, behind=False)
    else:
        rot = sword.transpose(Image.ROTATE_270)      # 시계 방향 90도: 칼끝이 오른쪽
        if kind[0] == 'thrust':
            _paste_clipped(img, rot, OX + (kind[1] - 2) * S, OY + (kind[2] - 2) * S, behind=False)
        else:
            _paste_clipped(img, rot, OX + 26 * S, OY + 36 * S, behind=True)
            if cell(img, 30, 40) == GOLD:            # 몸 아래로 삐져나온 가로 코등이 끝은 외곽선으로
                fill(img, 30, 40, BLACK)
    return img


def silhouette(frame, color):
    out = Image.new('RGBA', frame.size, (0, 0, 0, 0))
    out.paste(Image.new('RGBA', frame.size, color), (0, 0), frame.split()[3])
    return out


def main(src_dir, dst):
    elder = Image.open(os.path.join(src_dir, 'HuashanElder_Concept.png')).convert('RGBA')
    sheets = {m: Image.open(os.path.join(src_dir, 'anim', m + '.png')).convert('RGBA') for m in FRAMES}
    idle0 = sheets['Idle'].crop((0, 0, CELL, CELL))
    cells = sword_cells()
    ctx = {
        'idle0': idle0,
        'sword_img': elder_sword_image(elder, cells),
        # 1대제자 세운 검 칸: Idle 첫 컷의 열 13–16에 칠해진 칸
        'disc_sword': [(c, r) for c in range(13, 17) for r in range(20, 42) if cell(idle0, c, r)[3]],
        'tweak': {},
    }
    base = build_frame(idle0, FRAMES['Idle'][0], ctx, with_tweak=False)
    sword_px = {(x, y) for c, r in cells for (x0, y0, x1, y1) in [box(SWORD_C0 + c, SWORD_R0 + r)]
                for y in range(y0, y1) for x in range(x0, x1)}
    for y in range(CELL):
        for x in range(CELL):
            if (x, y) not in sword_px and base.getpixel((x, y)) != elder.getpixel((x, y)):
                ctx['tweak'][(x, y)] = elder.getpixel((x, y))
    print('user tweak pixels:', len(ctx['tweak']))

    os.makedirs(dst, exist_ok=True)
    out = {}
    for motion, specs in FRAMES.items():
        frames = []
        for i, spec in enumerate(specs):
            if spec == 'white':
                frames.append(silhouette(frames[2], WHITE))
            else:
                disc = sheets[motion].crop((i * CELL, 0, i * CELL + CELL, CELL))
                frames.append(build_frame(disc, spec, ctx))
        out[motion] = frames
    assert out['Idle'][0].tobytes() == elder.tobytes(), 'Idle frame 0 must equal the concept'
    red = silhouette(out['Idle'][0], (255, 0, 0, 255))
    out['BeAttacked'] = [red, red.copy()]
    for motion, frames in out.items():
        sheet = Image.new('RGBA', (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i * CELL, 0))
        path = os.path.join(dst, motion + '.png')
        sheet.save(path)
        print('wrote', path, sheet.size)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
