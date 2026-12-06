"""하얀 검기(초승달 모양 검풍) VFX 시트.

화산파 유닛과 같은 12px 아트 픽셀(512 셀 = 약 42칸). 셀 중심 (256,256)이 검기 중심/피격점.
오른쪽(진행 방향)으로 볼록한 초승달, 외곽선 없음(에너지 VFX 규칙), 알파 0/255만 사용.
  - Fly.png : 4컷 반복. 발사 후 날아가는 동안 재생, 위치 이동은 연출 코드가 담당(ManaCannonProjectile과 같은 방식).
  - Hit.png : 4컷. 대상에 닿으면 갈라지며 흩어짐.
  - Launch.png : 3컷. 검을 휘두른 자리에서 검기가 생겨나는 컷(선택).
사용: py Tools/Art/PixelStyle/Vfx/SwordQi/sword_qi_vfx.py TempBuild/SwordQiVfx
"""
import math
import os
import sys
from PIL import Image

S, O, CELL = 12, 10, 512      # 칸 k = 화면 10+12k .. ; 칸 20의 중심 = 256
C = 20
COL = {'W': (255, 255, 255, 255), 'w': (199, 207, 221, 255), 'b': (146, 161, 185, 255)}


def crescent(cx, cy, r, d, ry=None, mark=None):
    """오른쪽으로 볼록한 초승달: 원 A(cx,cy,r) 안이고 원 B(cx-d,cy,r) 밖인 칸. 본체는 흰색, 안쪽(오목한 쪽) 1칸은 옅은 청회색."""
    ry = ry or r
    g = mark if mark is not None else {}
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - r - d) - 1, int(cx + r) + 2):
            ya = (y - cy) / ry * r
            ina = (x + 0.5 - cx) ** 2 + ya ** 2 <= r * r - 0.6
            inb = (x + 0.5 - (cx - d)) ** 2 + ya ** 2 <= r * r
            if ina and not inb:
                inner = (x - 0.5 - (cx - d)) ** 2 + ya ** 2 <= r * r
                g[(x, y)] = 'w' if inner else 'W'
    return g


def streaks(g, rows, x0, length, ch='w'):
    for y, off in rows:
        for x in range(x0 + off, x0 + off + length):
            g.setdefault((x, y), ch)


def render(grids):
    sheet = Image.new('RGBA', (CELL * len(grids), CELL), (0, 0, 0, 0))
    for i, g in enumerate(grids):
        for (x, y), ch in g.items():
            px, py = i * CELL + O + x * S, O + y * S
            if 0 <= O + x * S and O + x * S + S <= CELL and 0 <= py and py + S <= CELL:
                sheet.paste(COL[ch], (px, py, px + S, py + S))
    return sheet


def fly_frames():
    frames = []
    trail = [[(C - 6, 0), (C - 1, 3), (C + 4, 1)], [(C - 5, 2), (C, 0), (C + 5, 3)],
             [(C - 7, 1), (C - 2, 2), (C + 3, 0)], [(C - 6, 3), (C + 1, 1), (C + 6, 2)]]
    for i in range(4):
        g = {}
        streaks(g, trail[i], C - 17, 5, 'b')                  # 뒤쪽 바람 줄기
        ghost = crescent(C - 5, C, 9, 1.6, 11.5)              # 잔상: 본체 뒤의 얇은 초승달
        for k in ghost:
            if (k[1] + i) % 4:
                g[k] = 'b'
        crescent(C + 2, C, 10, 4.4 + (0.5 if i % 2 else 0), 13, g)   # 본체 (두께가 살짝 흔들림)
        tips = [(C - 2, C - 13), (C - 3, C + 13)] if i % 2 == 0 else [(C - 3, C - 14), (C - 2, C + 14)]
        for t in tips:                                        # 끝부분 반짝임
            g[t] = 'W'
        frames.append(g)
    return frames


def launch_frames():
    frames = []
    for r, d, ry, cx in ((5, 2.0, 6.5, C - 2), (8, 3.2, 10, C), (10, 4.4, 13, C + 2)):
        frames.append(crescent(cx, C, r, d, ry))
    return frames


def hit_frames():
    frames = []
    g = crescent(C + 2, C, 9, 5.5, 12)                        # 0: 부딪혀 두꺼워지며 앞쪽에 십자 섬광
    for k in range(-3, 4):
        g[(C + 4 + k, C)] = 'W'
        g[(C + 4, C + k)] = 'W'
    frames.append(g)
    # 1: 초승달이 위·가운데·아래 세 조각으로 갈라져 바깥으로 밀려남
    g = {}
    base = crescent(C + 3, C, 10, 3.6, 13)
    for (x, y), ch in base.items():
        band = 0 if y < C - 4 else (2 if y > C + 4 else 1)
        if abs(y - (C - 4.5)) < 1 or abs(y - (C + 4.5)) < 1:
            continue
        dx, dy = ((1, -2), (2, 0), (1, 2))[band]
        g[(x + dx, y + dy)] = ch
    frames.append(g)
    # 2-3: 조각이 작은 파편이 되어 흩어지며 사라짐
    for step, chs in ((2, 'Ww'), (3, 'wb')):
        g = {}
        for k in range(9):
            a = math.radians(-80 + k * 20)
            dist = 7 + step * 3
            x, y = int(round(C + dist * math.cos(a))), int(round(C + dist * math.sin(a) * 1.25))
            g[(x, y)] = chs[0]
            if step == 2:
                g[(x - 1, y)] = chs[1]
        frames.append(g)
    return frames


def main(dst):
    os.makedirs(dst, exist_ok=True)
    out = {'Launch': launch_frames(), 'Fly': fly_frames(), 'Hit': hit_frames()}
    for name, grids in out.items():
        path = os.path.join(dst, name + '.png')
        render(grids).save(path)
        print('wrote', path)
    # 미리보기: 어두운 배경에서 Launch -> Fly(이동) -> Hit 흐름
    frames = []
    seq = [(out['Launch'][i], 0) for i in range(3)] + [(out['Fly'][i % 4], 60 * (i + 1)) for i in range(8)] \
        + [(out['Hit'][i], 540) for i in range(4)]
    for g, dx in seq:
        f = Image.new('RGBA', (1280, 512), (40, 44, 52, 255))
        f.alpha_composite(render([g]), (dx, 0))
        frames.append(f.convert('RGB').resize((640, 256), Image.NEAREST))
    frames[0].save(os.path.join(dst, '_preview.gif'), save_all=True, append_images=frames[1:], duration=83, loop=0)
    strip = Image.new('RGBA', (CELL * 4, CELL * 3), (40, 44, 52, 255))
    for row, name in enumerate(('Launch', 'Fly', 'Hit')):
        strip.alpha_composite(render(out[name]), (0, row * CELL))
    strip.resize((1024, 768), Image.NEAREST).save(os.path.join(dst, '_preview.png'))


if __name__ == '__main__':
    main(sys.argv[1])
