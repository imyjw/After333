import math, os
import numpy as np
from PIL import Image, ImageDraw

ROOT = r'C:\Project_333'
OUT_DIR = os.path.join(ROOT, 'TempBuild', 'DemonicSwordSlashVfx')
ART_DIR = r'C:\Users\youndonghyeok\.gemini\antigravity\brain\6b2011a5-46d1-4390-918a-0a7e6a97c5c0'
os.makedirs(OUT_DIR, exist_ok=True)

NATIVE, SCALE, FRAMES = 64, 8, 6

# Strictly ENDESGA 64 — deep ominous black-red / dark crimson palette (5 colors, no bright pink/white)
COL = {
    "K": (0x13, 0x13, 0x13),  # deep void black outer shadow
    "V": (0x39, 0x1f, 0x21),  # dark charcoal-maroon shadow
    "D": (0x57, 0x1c, 0x27),  # deep dried-blood dark crimson
    "B": (0x89, 0x1e, 0x2b),  # rich dark blood-red main body
    "R": (0xc4, 0x24, 0x30),  # crisp crimson razor core (darkest-bright peak)
}

P0 = (55.0, 9.0)
P1 = (26.0, 26.0)
P2 = (9.0, 55.0)

E0 = (51.0, 6.0)
E1 = (19.0, 19.0)
E2 = (6.0, 49.0)


def iround(v):
    return int(math.floor(v + 0.5))


def bezier(t, p0, p1, p2):
    u = 1.0 - t
    return (
        u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
        u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1],
    )


def bezier_normal(t, p0, p1, p2):
    dx = 2 * (1 - t) * (p1[0] - p0[0]) + 2 * t * (p2[0] - p1[0])
    dy = 2 * (1 - t) * (p1[1] - p0[1]) + 2 * t * (p2[1] - p1[1])
    length = math.hypot(dx, dy) or 1.0
    return -dy / length, dx / length


class Frame:
    def __init__(self):
        self.c = np.full((NATIVE, NATIVE), "", dtype=object)

    def put(self, x, y, col):
        xi, yi = iround(x), iround(y)
        if 2 <= xi < NATIVE - 2 and 2 <= yi < NATIVE - 2:
            self.c[yi, xi] = col

    def draw_arc(self, t0, t1, max_w, layers, p0=P0, p1=P1, p2=P2, peak_pos=0.58, front_bias=-0.28, steps=160):
        for width_scale, col in layers:
            if not col:
                continue
            for i in range(steps + 1):
                u = i / steps
                t = t0 + (t1 - t0) * u
                if u <= peak_pos:
                    env = math.sin((u / max(1e-6, peak_pos)) * math.pi * 0.5) ** 1.1
                else:
                    env = math.sin(((1.0 - u) / max(1e-6, 1.0 - peak_pos)) * math.pi * 0.5) ** 1.35
                w = max_w * env * width_scale
                if w < 0.25:
                    continue
                bx, by = bezier(t, p0, p1, p2)
                nx, ny = bezier_normal(t, p0, p1, p2)
                front = front_bias * max_w * env
                samples = max(1, int(math.ceil(w * 3.0)))
                for k in range(samples + 1):
                    off = front + (k / samples) * w
                    self.put(bx + nx * off, by + ny * off, col)

    def wisp(self, x, y, col="D"):
        """Tiny 1-2px dark shadow fleck (no glowing star!)."""
        self.put(x, y, col)


def build_frames():
    out = []

    # Frame 0: Dark-crimson entry streak from top-right (no star flares)
    f = Frame()
    f.draw_arc(0.00, 0.46, max_w=5.0, peak_pos=0.72, layers=[(1.00, "K"), (0.86, "V"), (0.68, "D"), (0.44, "B"), (0.20, "R")])
    f.draw_arc(0.02, 0.34, max_w=2.1, peak_pos=0.65, p0=E0, p1=E1, p2=E2, layers=[(1.00, "K"), (0.62, "D")])
    out.append(f.c)

    # Frame 1: High-speed dark-crimson sweep + echo ribbon
    f = Frame()
    f.draw_arc(0.02, 0.72, max_w=3.3, peak_pos=0.66, p0=E0, p1=E1, p2=E2, layers=[(1.00, "K"), (0.76, "V"), (0.48, "D")])
    f.draw_arc(0.02, 0.84, max_w=8.6, peak_pos=0.66, layers=[(1.00, "K"), (0.88, "V"), (0.72, "D"), (0.48, "B"), (0.24, "R")])
    out.append(f.c)

    # Frame 2: PEAK DARK-CRIMSON SLASH (Twin deep black-red crescents, crisp crimson inner edge, zero glints)
    f = Frame()
    f.draw_arc(0.06, 0.96, max_w=4.2, peak_pos=0.56, p0=E0, p1=E1, p2=E2, layers=[(1.00, "K"), (0.78, "V"), (0.54, "D"), (0.26, "B")])
    f.draw_arc(0.04, 1.00, max_w=10.8, peak_pos=0.56, layers=[(1.00, "K"), (0.90, "V"), (0.76, "D"), (0.54, "B"), (0.28, "R")])
    out.append(f.c)

    # Frame 3: Narrowing dark-crimson slash scar
    f = Frame()
    f.draw_arc(0.22, 0.92, max_w=2.4, peak_pos=0.50, p0=E0, p1=E1, p2=E2, layers=[(1.00, "K"), (0.60, "D")])
    f.draw_arc(0.16, 1.00, max_w=6.4, peak_pos=0.52, layers=[(1.00, "K"), (0.82, "V"), (0.60, "D"), (0.36, "B"), (0.16, "R")])
    out.append(f.c)

    # Frame 4: Breaking into dark-crimson slivers
    f = Frame()
    f.draw_arc(0.26, 0.56, max_w=2.8, peak_pos=0.50, layers=[(1.00, "K"), (0.72, "V"), (0.42, "D")])
    f.draw_arc(0.60, 0.98, max_w=3.2, peak_pos=0.52, layers=[(1.00, "K"), (0.72, "D"), (0.38, "B")])
    f.draw_arc(0.48, 0.78, max_w=1.4, peak_pos=0.50, p0=E0, p1=E1, p2=E2, layers=[(1.00, "K"), (0.55, "D")])
    out.append(f.c)

    # Frame 5: Fading dark-red wisps
    f = Frame()
    f.draw_arc(0.42, 0.58, max_w=1.3, peak_pos=0.50, layers=[(1.00, "K"), (0.55, "D")])
    f.draw_arc(0.74, 0.94, max_w=1.5, peak_pos=0.50, layers=[(1.00, "V"), (0.55, "B")])
    f.wisp(39, 20, "K"); f.wisp(25, 36, "D"); f.wisp(16, 47, "V"); f.wisp(11, 53, "K")
    out.append(f.c)

    return out


frames = build_frames()
sheet = Image.new("RGBA", (NATIVE * SCALE * FRAMES, NATIVE * SCALE), (0, 0, 0, 0))
for i, grid in enumerate(frames):
    rgba = np.zeros((NATIVE, NATIVE, 4), dtype=np.uint8)
    for key, rgb in COL.items():
        mask = (grid == key)
        rgba[mask] = (*rgb, 255)
    up = Image.fromarray(rgba, "RGBA").resize((NATIVE * SCALE, NATIVE * SCALE), Image.NEAREST)
    sheet.paste(up, (i * NATIVE * SCALE, 0))

sheet_path = os.path.join(OUT_DIR, "DemonicSwordSlashSheet.png")
sheet.save(sheet_path)
print("Saved v2:", sheet_path, sheet.size)

holy = Image.open(os.path.join(ROOT, "Assets", "Project333", "Resources", "Project333", "Presentation", "Hero", "HeroHolySlashSheet.png")).convert("RGBA")
cmp_w, cmp_h = 1536, 256
cmp_img = Image.new("RGBA", (cmp_w, cmp_h * 2 + 12), (46, 50, 64, 255))
cmp_img.alpha_composite(holy.resize((cmp_w, cmp_h), Image.NEAREST), (0, 0))
cmp_img.alpha_composite(sheet.resize((cmp_w, cmp_h), Image.NEAREST), (0, cmp_h + 12))
cmp_img.save(os.path.join(ART_DIR, "demonic_sword_slash_compare.png"))

atk = Image.open(os.path.join(ROOT, "Assets", "Unit", "Master", "Weapons", "DemonicSword", "Attack.png")).convert("RGBA")
idle = Image.open(os.path.join(ROOT, "Assets", "Unit", "Master", "Weapons", "DemonicSword", "Idle.png")).convert("RGBA")
gob = Image.open(os.path.join(ROOT, "Assets", "Unit", "Goblin", "Idle.png")).convert("RGBA").crop((0, 0, 512, 512))

W, H = 560, 280
gif_frames = []
for step in range(9):
    bg = Image.new("RGBA", (W, H), (44, 48, 62, 255))
    draw = ImageDraw.Draw(bg)
    draw.rectangle([0, 244, W, H], fill=(30, 34, 46, 255))
    bg.alpha_composite(gob.resize((224, 224), Image.NEAREST), (270, 28))
    if step < 4:
        m_fr = atk.crop((step * 512, 0, (step + 1) * 512, 512))
    else:
        m_fr = idle.crop(((step % 2) * 512, 0, ((step % 2) + 1) * 512, 512))
    bg.alpha_composite(m_fr.resize((224, 224), Image.NEAREST), (120, 28))
    vidx = step - 2
    if 0 <= vidx < 6:
        vf = sheet.crop((vidx * 512, 0, (vidx + 1) * 512, 512)).resize((176, 176), Image.NEAREST)
        bg.alpha_composite(vf, (295, 76))
    gif_frames.append(bg.convert("P", palette=Image.ADAPTIVE))

gif_frames[0].save(os.path.join(ART_DIR, "demonic_sword_slash.gif"), save_all=True, append_images=gif_frames[1:], duration=85, loop=0)
