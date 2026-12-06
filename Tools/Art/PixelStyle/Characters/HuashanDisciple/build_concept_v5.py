"""화산파 1대제자 시안 v5: 소림 1대제자 격자(12px/아트 px)에 사용자가 크기를 정한 매화(PlumBlossom_28.png, 화면 28x28px)를 가슴 심장 쪽에 그대로 붙인다."""
import sys, os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
PAL = {'K': '#000000', 'H': '#3d3d3d', 'h': '#5d5d5d', 'A': '#e69c69', 'B': '#f6ca9f', 'C': '#ffffff',
       'd': '#1b1b1b', 'e': '#5d5d5d', 'f': '#3d3d3d', 'Y': '#ffc825', 'g': '#c7cfdd', 'G': '#92a1b9', 'N': '#8a4836'}
GRID = [
    "....KKK..........",
    "...KhHHK.........",
    "...KKKKKK....K...",
    "..KHhhHHHK..KgK..",
    ".KHhHHHHHHK.KgK..",
    ".KHHHBBBBBK.KgK..",
    ".KHHABBBBBK.KgK..",
    ".KHABBBBBBK.KGK..",
    ".KHACKBBCKK.KGK..",
    ".KHACKBBCKK.KGK..",
    "..KABBBBBBK.KGK..",
    ".KddeeeeeKKKYYYK.",
    "KdddfffffeeKBBBK.",
    "KBBKfffffKKKAAAK.",
    "KBBKdddddK..KNK..",
    ".KKefffdfKK..K...",
    "..KefffffK.......",
    "..KKKKKKKK.......",
]
S = 12
BODY_LEFT_COL = 0          # 몸통 왼쪽 외곽선 열
PLUM_COL, PLUM_ROW = 6, 11  # 매화를 놓을 가슴 칸(왼쪽 위): 화면 기준 몸통 오른쪽(사용자 지정 심장 쪽)
PLUM_DX, PLUM_DY = 8, 0    # 칸 안에서의 화면 px 보정

if __name__ == '__main__':
    out = sys.argv[1]
    img = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    ox, oy = 184 - BODY_LEFT_COL * S, 512 - len(GRID) * S
    for y, row in enumerate(GRID):
        for x, ch in enumerate(row):
            if ch in PAL:
                c = tuple(int(PAL[ch][i:i + 2], 16) for i in (1, 3, 5)) + (255,)
                img.paste(c, (ox + x * S, oy + y * S, ox + x * S + S, oy + y * S + S))
    plum = Image.open(os.path.join(HERE, 'PlumBlossom_28.png')).convert('RGBA')
    img.alpha_composite(plum, (ox + PLUM_COL * S + PLUM_DX, oy + PLUM_ROW * S + PLUM_DY))
    img.save(out)
