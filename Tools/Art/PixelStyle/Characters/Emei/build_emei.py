"""아미파 1대제자·장로 애니메이션 시트: 소림 1대제자·장로 시트에서 성별만 여성으로 바꾼다.

소림(남자 승려) 그림의 머리(민머리)·승복·염주·지팡이·동작·컷 수·바닥 정렬은 그대로 두고,
얼굴에만 여성 표현을 넣는다(외곽 실루엣 불변이므로 BeAttacked·Death 실루엣 컷은 원본 그대로 복사).
  - 속눈썹: 눈(흰자+눈동자 2칸 높이) 바로 위 눈동자 칸을 검정으로 (눈이 위로 길어 보임)
  - 볼 홍조: 흰자 아래 칸을 분홍(#f68187)으로
  - 승복: 갈색 3단(#5d2c28/#8a4836/#bf6f4a) -> 흰색 3단(#92a1b9/#c7cfdd/#ffffff). 장로 지팡이도 같은 갈색이라
    밝은 갈색(#bf6f4a)이 들어 있거나 염주(붉은·검붉은 잡색 픽셀)에 맞닿은 연결 영역만 승복으로 보고 바꾼다
    (지팡이는 어두운 두 색뿐이고 검정 외곽선 칸으로 염주와 떨어져 있어 그대로).
감은 눈(Death 1–2): 눈 선 아래 홍조만.
격자: 1대제자 12px(원점 4,4), 장로 15px(원점 1,2).
사용: py Tools/Art/PixelStyle/Characters/Emei/build_emei.py <out_dir>
"""
import os
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
UNITS = {  # 출력 이름: (소림 폴더, 칸 크기, 원점 x, 원점 y)
    'Emei_1st_Disciple': ('Shaolin_1st_Disciple', 12, 4, 4),
    'EmeiElder': ('ShaolinElder', 15, 1, 2),
}
MOTIONS = ['Idle', 'Run', 'Attack', 'BeAttacked', 'Death']
BLACK = (0, 0, 0, 255)
WHITE = (255, 255, 255, 255)
SKIN = {(0xe6, 0x9c, 0x69, 255), (0xf6, 0xca, 0x9f, 255)}
LIGHT_SKIN = (0xf6, 0xca, 0x9f, 255)
BLUSH = (0xf6, 0x81, 0x87, 255)
ROBE = {(0x5d, 0x2c, 0x28, 255): (0x92, 0xa1, 0xb9, 255),
        (0x8a, 0x48, 0x36, 255): (0xc7, 0xcf, 0xdd, 255),
        (0xbf, 0x6f, 0x4a, 255): (0xff, 0xff, 0xff, 255)}
ROBE_LIGHT = (0xbf, 0x6f, 0x4a, 255)


class Grid:
    def __init__(self, img, s, ox, oy):
        self.img, self.s, self.ox, self.oy = img, s, ox, oy

    def get(self, c, r):
        x, y = self.ox + c * self.s + self.s // 2, self.oy + r * self.s + self.s // 2
        if not (0 <= x < self.img.width and 0 <= y < self.img.height):
            return (0, 0, 0, 0)
        return self.img.getpixel((x, y))

    def put(self, c, r, color):
        x0, y0 = self.ox + c * self.s, self.oy + r * self.s
        self.img.paste(color, (max(x0, 0), max(y0, 0), min(x0 + self.s, self.img.width), min(y0 + self.s, self.img.height)))


def find_open_eyes(g):
    """흰자 칸(왼쪽은 피부 또는 지팡이 외곽선, 오른쪽은 눈동자 K, 아래 칸도 같은 모양) 목록: (흰자 열, 윗행)."""
    eyes = []
    for r in range(0, 40):
        for c in range(1, 40):
            if (g.get(c, r) == WHITE and g.get(c + 1, r) == BLACK and (g.get(c - 1, r) in SKIN or g.get(c - 1, r) == BLACK) and
                    g.get(c, r + 1) == WHITE and g.get(c + 1, r + 1) == BLACK and g.get(c, r - 1) != WHITE):
                eyes.append((c, r))
    return eyes


def find_closed_eyes(g):
    """감은 눈: 피부 줄 사이의 가로 K 2칸(위·아래가 피부)."""
    eyes = []
    for r in range(0, 40):
        for c in range(1, 40):
            if (g.get(c, r) == BLACK and g.get(c + 1, r) == BLACK and g.get(c - 1, r) in SKIN and
                    g.get(c, r - 1) in SKIN and g.get(c + 1, r - 1) in SKIN and
                    g.get(c, r + 1) in SKIN and g.get(c + 1, r + 1) in SKIN):
                eyes.append((c, r))
    return eyes


def feminize(frame, s, ox, oy):
    g = Grid(frame.copy(), s, ox, oy)
    eyes = find_open_eyes(g)
    for c, r in eyes:
        lash = [(c + 1, r - 1)]
        for lc, lr in lash:
            if g.get(lc, lr) in SKIN:
                g.put(lc, lr, BLACK)
        if g.get(c, r + 2) in SKIN:
            g.put(c, r + 2, BLUSH)
    closed = [] if eyes else find_closed_eyes(g)
    for c, r in closed:
        if g.get(c, r + 1) in SKIN:
            g.put(c, r + 1, BLUSH)
    whiten_robe(g.img)
    return g.img, len(eyes), len(closed)


def is_bead(p):
    """장로 염주의 잡색 픽셀: 붉은색 계열 또는 순검정이 아닌 검붉은색."""
    if p[3] == 0:
        return False
    r, g, b = p[:3]
    return (r >= 150 and g <= 80 and b <= 80) or (0 < r + g + b <= 48)


def whiten_robe(img):
    """갈색 픽셀의 4방향 연결 영역 중 밝은 갈색이 있거나 염주에 닿은 영역(승복)만 흰색 3단으로."""
    w, h = img.size
    px = img.load()
    seen = set()
    for y0 in range(h):
        for x0 in range(w):
            if (x0, y0) in seen or px[x0, y0] not in ROBE:
                continue
            stack, comp, light = [(x0, y0)], [], False
            seen.add((x0, y0))
            while stack:
                x, y = stack.pop()
                comp.append((x, y))
                light |= px[x, y] == ROBE_LIGHT
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < w and 0 <= ny < h:
                        light |= is_bead(px[nx, ny])
                        if (nx, ny) not in seen and px[nx, ny] in ROBE:
                            seen.add((nx, ny))
                            stack.append((nx, ny))
            if light:
                for x, y in comp:
                    px[x, y] = ROBE[px[x, y]]


def main(dst):
    for name, (src, s, ox, oy) in UNITS.items():
        os.makedirs(os.path.join(dst, name), exist_ok=True)
        for motion in MOTIONS:
            sheet = Image.open(os.path.join(ROOT, 'Assets', 'Unit', src, motion + '.png')).convert('RGBA')
            cell = sheet.height
            out = sheet.copy()
            info = []
            if motion != 'BeAttacked':
                for i in range(sheet.width // cell):
                    frame = sheet.crop((i * cell, 0, i * cell + cell, cell))
                    fem, n_open, n_closed = feminize(frame, s, ox, oy)
                    out.paste(fem, (i * cell, 0))
                    info.append((n_open, n_closed))
            path = os.path.join(dst, name, motion + '.png')
            out.save(path)
            print(path, out.size, info)


if __name__ == '__main__':
    main(sys.argv[1])
