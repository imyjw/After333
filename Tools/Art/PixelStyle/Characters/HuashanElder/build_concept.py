"""화산파 장로 시안 v2: 사용자가 수정한 화산파 1대제자 Idle 첫 컷(TempBuild/HuashanPixel/anim/Idle.png)과 같은 크기.
크기 조정은 사용자가 직접 한다. 1대제자 그림을 칸(12px) 단위로 고쳐서 만든다.
  - 머리·상투: 회색(#858585, 하이라이트 #b4b4b4), 눈썹: 옅은 흰색(#c7cfdd), 콧수염·턱수염: 흰색
  - 검: 사용자가 그린 ElderSword.png (흰·은 검신, 매화를 새긴 금 코등이, 비취색 폼멜)
사용: py Tools/Art/PixelStyle/Characters/HuashanElder/build_concept.py <src Idle.png> <out.png>
"""
import os
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SWORD = os.path.join(HERE, 'ElderSword.png')   # 사용자가 그린 장로 검 (2026-11-21)
S, X0, Y0 = 12, 160, 280          # 1대제자 Idle 첫 컷의 격자 원점(칸 0,0의 화면 좌표)
HEX = {'K': '#000000', 'Q': '#858585', 'q': '#b4b4b4', 'w': '#c7cfdd', 'W': '#ffffff',
       'D': '#f6ca9f', 'E': '#e69c69', 'g': '#c7cfdd', 'F': '#92a1b9',
       'J': '#ffc825', 'j': '#ffa214', 'R': '#ea323c'}
HAIR = {(0x5d, 0x5d, 0x5d): 'q', (0x3d, 0x3d, 0x3d): 'Q'}


def rgba(ch):
    h = HEX[ch]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def build(src):
    img = src.copy()

    def cell(c, r):
        return img.getpixel((X0 + c * S + S // 2, Y0 + r * S + S // 2))

    def put(c, r, ch):
        box = (X0 + c * S, Y0 + r * S, X0 + c * S + S, Y0 + r * S + S)
        if ch == '.':
            img.paste((0, 0, 0, 0), box)
        else:
            img.paste(rgba(ch), box)

    # 머리카락·상투 회색 (머리 영역: 행 0–10, 열 4–12)
    for r in range(0, 11):
        for c in range(4, 13):
            p = cell(c, r)
            if p[3] and p[:3] in HAIR:
                put(c, r, HAIR[p[:3]])
    # 눈썹 (눈 바로 위). 흰자를 없애 가는 눈으로 (흰 수염과 섞이지 않게)
    for c in (6, 7, 10, 11):
        put(c, 7, 'w')
    for r in (8, 9):
        for c in (6, 10):
            put(c, r, 'D')
    # 콧수염·턱수염: 턱 줄 전체, 가슴으로 늘어짐 (가슴 매화는 그대로 앞쪽 오른편에 남김)
    for c in range(6, 12):
        put(c, 10, 'W')
    put(6, 11, 'w'); put(7, 11, 'W'); put(8, 11, 'W')
    put(7, 12, 'W')
    # 검: 사용자가 그린 ElderSword.png(6x16칸, 약 10px 칸으로 축소된 그림)를 12px 칸으로 옮김.
    # 칸 색은 각 칸 가운데에서 읽고, 코등이의 매화는 원본 2px 점 그대로(18x18) 코등이 24x24 가운데에 붙인다.
    # 검 칸 (s, r) -> 장로 칸 (s, r): 주먹 행 12–13과 몸 왼쪽 외곽선 열 4를 그대로 맞춘다.
    sword = Image.open(SWORD).convert('RGBA')
    xs = [round(i * sword.width / 6) for i in range(7)]
    ys = [round(i * sword.height / 16) for i in range(17)]
    for r in range(0, 17):
        for c in range(0, 4):
            put(c, r, '.')
    for r in range(16):
        for c in range(6):
            q = sword.getpixel(((xs[c] + xs[c + 1]) // 2, (ys[r] + ys[r + 1]) // 2))
            if q[3] > 128:
                box = (X0 + c * S, Y0 + r * S, X0 + c * S + S, Y0 + r * S + S)
                img.paste(q[:3] + (255,), box)
    gx, gy = 2, 10                              # 코등이 안쪽 2x2칸 (검 열 2–3, 행 10–11)
    for c in (2, 3):                            # 매화 둘레 바탕: 윗줄 주황, 아랫줄(가로 코등이) 금색
        img.paste((0xed, 0x76, 0x14, 255), (X0 + c * S, Y0 + gy * S, X0 + c * S + S, Y0 + gy * S + S))
        img.paste((0xff, 0xc8, 0x25, 255), (X0 + c * S, Y0 + (gy + 1) * S, X0 + c * S + S, Y0 + (gy + 2) * S))
    sx, sy = xs[gx] + 2, ys[gy] + 2             # 원본 매화 18x18의 왼쪽 위
    for y in range(18):
        for x in range(18):
            q = sword.getpixel((sx + x, sy + y))
            if q[3] > 128:
                img.putpixel((X0 + gx * S + 3 + x, Y0 + gy * S + 3 + y), q[:3] + (255,))
    return img


if __name__ == '__main__':
    src = Image.open(sys.argv[1]).convert('RGBA').crop((0, 0, 512, 512))
    build(src).save(sys.argv[2])
