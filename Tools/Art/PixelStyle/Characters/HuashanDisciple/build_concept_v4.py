"""화산파 1대제자 시안 v4: 사용자가 1.5배(아트 1px = 화면 12px)로 키운 소림 1대제자에 맞춘 버전.
소림 1대제자 격자(머리 10칸)를 유지하고 몸통을 약간 키워 중간 매화(7x6 아트 px, 화면 약 84px)를 넣는다.
출력: 512x512, 아트 1px = 12px, 하단 정렬은 현재 소림 1대제자 Idle과 같게(바닥 여백 0, 몸통 왼쪽 x=184)."""
import sys
from PIL import Image

PAL = {'K': '#000000', 'H': '#3d3d3d', 'h': '#5d5d5d', 'A': '#e69c69', 'B': '#f6ca9f', 'C': '#ffffff',
       'd': '#1b1b1b', 'e': '#5d5d5d', 'f': '#3d3d3d', 'Y': '#ffc825', 'g': '#c7cfdd', 'G': '#92a1b9',
       'N': '#8a4836', 'R': '#ea323c', 'r': '#c42430', 'P': '#f68187', 'y': '#ffeb57', 'c': '#ed7614'}
HEAD = [
    "....KKK.....",
    "...KhHHK....",
    "...KKKKKK...",
    "..KHhhHHHK..",
    ".KHhHHHHHHK.",
    ".KHHHBBBBBK.",
    ".KHHABBBBBK.",
    ".KHABBBBBBK.",
    ".KHACKBBCKK.",
    ".KHACKBBCKK.",
    "..KABBBBBBK.",
]
PLUM_MID = [
    "..PRR..",
    "PR.r.PR",
    "RRYcYRR",
    "..rYr..",
    ".PR.PR.",
    ".RR.RR.",
]
W, H = 18, 20
g = [['.'] * W for _ in range(H)]
def put(x, y, ch):
    g[y][x] = ch
for y, row in enumerate(HEAD):
    for x, ch in enumerate(row):
        if ch != '.':
            put(1 + x, y, ch)
top, tx0, tx1 = 11, 1, 11
belt = top + 6
for y in range(top, belt):
    for x in range(tx0, tx1 + 1):
        put(x, y, 'K' if x in (tx0, tx1) else ('d' if x == tx0 + 1 else ('e' if y == top else 'f')))
for y, row in enumerate(PLUM_MID):
    for x, ch in enumerate(row):
        if ch != '.':
            put(tx0 + 3 + x, top + y, ch)
for x in range(tx0, tx1 + 1):
    put(x, belt, 'K' if x in (tx0, tx1) else 'd')
for x, ch in enumerate("KeffffKfffK"):
    put(tx0 + x, belt + 1, ch)
for x in range(tx0, tx1 + 1):
    put(x, belt + 2, 'K')
# 뒷손
for y, row in ((top + 2, "KKK"), (top + 3, "KBB"), (top + 4, "KAA"), (top + 5, ".KK")):
    for x, ch in enumerate(row):
        if ch != '.':
            put(x, y, ch)
# 앞손 + 검
for y, row in ((top + 1, "KKYYYK"), (top + 2, "eeBBBK"), (top + 3, "eeAAAK"), (top + 4, "KKKNK"), (top + 5, "...K")):
    for x, ch in enumerate(row):
        if ch != '.':
            put(tx1 + x, y, ch)
put(14, 2, 'K')
for y in range(3, top + 1):
    put(13, y, 'K'); put(14, y, 'g' if y < 7 else 'G'); put(15, y, 'K')

if __name__ == '__main__':
    out = sys.argv[1]
    rows = [''.join(r) for r in g]
    print('\n'.join(rows))
    S = 12
    img = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    ox, oy = 184 - tx0 * S, 512 - H * S
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in PAL:
                c = tuple(int(PAL[ch][i:i + 2], 16) for i in (1, 3, 5)) + (255,)
                img.paste(c, (ox + x * S, oy + y * S, ox + x * S + S, oy + y * S + S))
    img.save(out)
    with open(out.rsplit('.', 1)[0] + '.txt', 'w', encoding='utf-8') as f:
        f.write('# 12px per art pixel\n' + '\n'.join(f'{k}={v}' for k, v in PAL.items()) + '\n--- frame 0\n' + '\n'.join(rows) + '\n')
