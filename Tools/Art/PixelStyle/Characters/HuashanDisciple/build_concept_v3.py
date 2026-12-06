"""화산파 1대제자 시안 v3: 소림 1대제자 비율을 1.5배(머리·몸 모두)로 키우고 큰 매화(13x12)를 가슴에 넣은 문자 격자 명세."""
import sys
sys.path.insert(0, 'Tools/Art/PixelStyle/Characters/HuashanDisciple')
from plum_blossom import PAL as PLUM

HEAD = [
    "......KKK......",
    ".....KhHHK.....",
    "....KKKKKKK....",
    "..KKhhHHHHHKK..",
    ".KhhHHHHHHHHHK.",
    ".KhHHHHHHHHHHHK",
    "KhHHHHHHBBBBBBK",
    "KHHHHHBBBBBBBBK",
    "KHHHHABBBBBBBBK",
    "KHHHABBBBBBBBBK",
    "KHHAABBCKBBBCKK",
    "KHHAABBCKBBBCKK",
    "KHHAABBCKBBBCKK",
    ".KHABBBBBBBBBK.",
    "..KAABBBBBBBK..",
]
PLUM_BIG = [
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
]
W, H = 24, 31
g = [['.'] * W for _ in range(H)]
def put(x, y, ch):
    g[y][x] = ch
hx = 2
for y, row in enumerate(HEAD):
    for x, ch in enumerate(row):
        if ch != '.':
            put(hx + x, y, ch)
top = len(HEAD)            # 몸통 시작 줄
tx0, tx1 = 1, 17           # 몸통 외곽선 x
belt = top + 11
for y in range(top, belt):
    for x in range(tx0, tx1 + 1):
        put(x, y, 'K' if x in (tx0, tx1) else ('d' if x == tx0 + 1 else ('e' if y == top else 'f')))
put(tx0, top, '.'); put(tx0 + 1, top, 'K'); put(tx1, top, '.'); put(tx1 - 1, top, 'K')
# 큰 매화: 심장 쪽(앞가슴), 맨 아래 줄은 허리띠 뒤로 숨김
px0 = tx0 + 2
for y, row in enumerate(PLUM_BIG[:11]):
    for x, ch in enumerate(row):
        if ch != '.':
            put(px0 + x, top + y, ch)
for x in range(tx0, tx1 + 1):
    put(x, belt, 'K' if x in (tx0, tx1) else 'd')
for y in (belt + 1,):
    for x in range(tx0 + 1, tx1):
        put(x, y, 'K' if x in (tx0 + 1, tx1 - 1) else ('e' if x == tx0 + 2 else 'f'))
put(9, belt + 1, 'K'); put(9, belt + 2, '.')
for x in range(tx0 + 1, tx1):
    if x != 9:
        put(x, belt + 2, 'K')
# 뒷손
hy = top + 6
for dy, row in enumerate(("KK.", "KBB", "KAA", ".KK")):
    for i, ch in enumerate(row):
        if ch != '.' and g[hy + dy][i] in '.K':
            put(i, hy + dy, ch)
# 앞손 + 검
fy = top + 5
for dy, row in enumerate(("KYYYYK", "KBBBBK", "KBBBBK", "KAAAAK", ".KNNK.", ".KNNK.", "..KK..")):
    for i, ch in enumerate(row):
        if ch != '.':
            put(tx1 + i, fy + dy, ch)
for dy in (1, 2, 3):
    put(tx1, fy + dy, 'e')
put(19, 1, 'K'); put(20, 1, 'K')
for y in range(2, fy):
    put(18, y, 'K'); put(19, y, 'g' if y < 9 else 'G'); put(20, y, 'g' if y < 4 else ('G' if y < 12 else 'G')); put(21, y, 'K')
for y in range(2, fy):
    put(20, y, 'G')
out = sys.argv[1]
lines = ["# After333: 화산파 1대제자 시안 v3 (소림 비율 1.5배 + 큰 매화, 1 frame, facing right)",
         "K=#000000", "H=#3d3d3d", "h=#5d5d5d", "A=#e69c69", "B=#f6ca9f", "C=#ffffff",
         "d=#1b1b1b", "e=#5d5d5d", "f=#3d3d3d", "Y=#ffc825", "g=#c7cfdd", "G=#92a1b9", "N=#8a4836"]
lines += [f"{k}={PLUM[k]}" for k in 'orRPyc']
lines.append("--- frame 0")
lines += [''.join(r) for r in g]
open(out, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
print('\n'.join(''.join(r) for r in g))
