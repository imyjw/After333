"""After333 화산파 매화 문양 시안: 크기별 5엽 매화를 아트 픽셀로 그려 512px 시트로 출력."""
import math, sys
from PIL import Image

PAL = {'o': '#891e2b', 'r': '#c42430', 'R': '#ea323c', 'P': '#f68187',
       'Y': '#ffc825', 'y': '#ffeb57', 'c': '#ed7614'}

def flower(n, pr, pd, cr):
    c = (n - 1) / 2
    petals = [(c + pd * math.cos(math.radians(90 + 72 * k)), c - pd * math.sin(math.radians(90 + 72 * k))) for k in range(5)]
    own = [[-1] * n for _ in range(n)]
    for y in range(n):
        for x in range(n):
            if math.hypot(x - c, y - c) <= cr:
                own[y][x] = 9; continue
            d, i = min((math.hypot(x - px, y - py), i) for i, (px, py) in enumerate(petals))
            if d <= pr:
                own[y][x] = i
    g = [['.'] * n for _ in range(n)]
    for y in range(n):
        for x in range(n):
            o = own[y][x]
            if o < 0:
                continue
            if o == 9:
                g[y][x] = 'y'; continue
            edge = any(not (0 <= x + dx < n and 0 <= y + dy < n) or own[y + dy][x + dx] not in (o, 9)
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                g[y][x] = 'o'; continue
            px, py = petals[o]
            rel = math.hypot(x - c, y - c) / (pd + pr)
            lit = (x - px) * -0.6 + (y - py) * -0.8  # 왼쪽 위 빛
            g[y][x] = 'r' if rel < 0.42 else ('P' if lit > 0.9 else 'R')
    ci = int(round(c))
    # 꽃술: 중심 주황, 둘레 노랑 꽃밥이 꽃잎 위로 퍼짐
    g[ci][ci] = 'c'
    for k in range(5):
        a = math.radians(90 + 72 * k)
        x, y = int(round(c + (cr + 1.2) * math.cos(a))), int(round(c - (cr + 1.2) * math.sin(a)))
        if g[y][x] not in '.o':
            g[y][x] = 'Y'
    return g

def blit(img, g, ox, oy, s=8):
    for y, row in enumerate(g):
        for x, ch in enumerate(row):
            if ch in PAL:
                col = tuple(int(PAL[ch][i:i + 2], 16) for i in (1, 3, 5)) + (255,)
                for yy in range(s):
                    for xx in range(s):
                        img.putpixel((ox + x * s + xx, oy + y * s + yy), col)

if __name__ == '__main__':
    out = sys.argv[1]
    big = [list(r) for r in [
        ".....ooo.....",
        "....oPPRo....",
        "...oPPRRRo...",
        ".ooooRRRoooo.",
        "oPPRoorooRRRo",
        "oPRRRrYrRRRRo",
        ".oRRrYcYrRRo.",
        "..oorrYrroo..",
        ".oPRRoroRRRo.",
        ".oPRRRoRRRRo.",
        ".oRRRo.oRRRo.",
        "..ooo...ooo..",
    ]]
    mid = [list(r) for r in [
        "...ooo...",
        "..oPRRo..",
        "ooo.r.ooo",
        "oPRrYrRRo",
        ".oRYcYRo.",
        "..orYro..",
        ".oPRoRRo.",
        ".oRRoRRo.",
        "..oo.oo..",
    ]]
    small = [list(r) for r in ['.oRo.', 'oPRRo', 'RRcRR', 'oRoRo', '.o.o.']]
    for name, g in (('big', big), ('9', mid), ('5', small)):
        print(name); [print(''.join(r)) for r in g]
    sheet = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    blit(sheet, big, 40, 136)
    blit(sheet, mid, 296, 136)
    blit(sheet, small, 336, 296)
    sheet.save(out)
