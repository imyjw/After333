"""화산파 1대제자 시안 v2: 큰 매화(13x12)가 들어가도록 상체를 키운 문자 격자 명세 생성."""
import sys
sys.path.insert(0, 'Tools/Art/PixelStyle/Characters/HuashanDisciple')
from plum_blossom import PAL as PLUM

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
W, H = 23, 27
g = [['.'] * W for _ in range(H)]
def put(x, y, ch):
    g[y][x] = ch
# 머리: 몸통 중앙 위
hx = 4
for y, row in enumerate(HEAD):
    for x, ch in enumerate(row):
        if ch != '.':
            put(hx + x, y, ch)
# 몸통: x 1..15 (외곽선 포함), y 11..22
tx0, tx1, ty0, ty1 = 2, 16, 11, 22
for y in range(ty0, ty1 + 1):
    for x in range(tx0, tx1 + 1):
        if x in (tx0, tx1):
            ch = 'K'
        elif x == tx0 + 1:
            ch = 'd'
        elif y == ty0:
            ch = 'e'
        else:
            ch = 'f'
        if g[y][x] == '.' or y > 10:
            put(x, y, ch)
# 어깨 둥글게
put(tx0, ty0, '.'); put(tx1, ty0, '.'); put(tx0 + 1, ty0, 'K'); put(tx1 - 1, ty0, 'K')
# 매화: 몸통 안쪽 13칸에 그대로
for y, row in enumerate(PLUM_BIG):
    for x, ch in enumerate(row):
        if ch != '.':
            put(tx0 + 1 + x, ty0 + y if y else ty0 + 0, ch) if False else put(tx0 + 1 + x, ty0 + y, ch)
# 허리띠, 하의, 발
for x in range(tx0, tx1 + 1):
    put(x, 23, 'K' if x in (tx0, tx1) else 'd')
for y in (24, 25):
    for x in range(tx0 + 1, tx1):
        put(x, y, 'K' if x in (tx0 + 1, tx1 - 1) else ('e' if x == tx0 + 2 else 'f'))
    put(9, y, 'K') if y == 25 else None
for x in range(tx0 + 1, tx1):
    put(x, 26, 'K' if x != 9 else '.')
# 뒷손 (몸통 왼쪽 바깥)
for y, row in ((18, "KK"), (19, "KB"), (20, "KA"), (21, ".K")):
    for i, ch in enumerate(row):
        if ch != '.':
            put(i, y, ch)
# 앞소매 + 주먹 + 검 (오른쪽)
for y, row in ((17, "KYYYK"), (18, "KBBBK"), (19, "KAAAK"), (20, ".KNK."), (21, "..K..")):
    for i, ch in enumerate(row):
        if ch != '.':
            put(17 + i, y, ch)
put(16, 18, 'e')
put(19, 3, 'K')
for y in range(4, 17):
    put(18, y, 'K'); put(19, y, 'g' if y < 10 else 'G'); put(20, y, 'K')
out = sys.argv[1]
lines = ["# After333: 화산파 1대제자 시안 v2 (큰 매화, 1 frame, facing right)",
         "K=#000000", "H=#3d3d3d", "h=#5d5d5d", "A=#e69c69", "B=#f6ca9f", "C=#ffffff",
         "d=#1b1b1b", "e=#5d5d5d", "f=#3d3d3d", "Y=#ffc825", "g=#c7cfdd", "G=#92a1b9", "N=#8a4836"]
for k in 'orRPyc':
    lines.append(f"{k}={PLUM[k]}")
lines.append("--- frame 0")
lines += [''.join(r) for r in g]
open(out, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
print('\n'.join(''.join(r) for r in g))
