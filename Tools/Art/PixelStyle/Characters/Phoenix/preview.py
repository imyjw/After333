"""Preview: native sheets at x6 on white with a Goblin reference, for visual review."""
import os
import sys

from PIL import Image

src = sys.argv[1] if len(sys.argv) > 1 else "TempBuild/PhoenixPixel"
Z = 6
rows = []
ref = Image.open("Assets/Unit/Goblin/Idle.png").convert("RGBA")
ref = ref.resize((ref.width // 8, ref.height // 8), Image.NEAREST).crop((0, 0, 64, 64))
for name in ["Idle", "Run", "Attack", "BeAttacked", "Death"]:
    p = os.path.join(src, f"{name}_64.png")
    if os.path.exists(p):
        rows.append(Image.open(p).convert("RGBA"))
W = max(r.width for r in rows) + 64 + 8
H = sum(64 for _ in rows) + 2 * len(rows)
canvas = Image.new("RGBA", (W, H), (235, 235, 235, 255))
y = 0
for r in rows:
    canvas.paste(ref, (0, y), ref)
    for i in range(r.width // 64):
        cell = Image.new("RGBA", (64, 64), (255, 255, 255, 255))
        canvas.paste(cell, (72 + i * 64, y))
    canvas.paste(r, (72, y), r)
    y += 66
canvas = canvas.resize((W * Z, H * Z), Image.NEAREST)
canvas.save(os.path.join(src, "preview.png"))
print("preview", canvas.size)
