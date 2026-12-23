import math, os
import numpy as np
from PIL import Image, ImageDraw

ROOT = r'C:\Project_333'
OUT_DIR = os.path.join(ROOT, 'TempBuild', 'LightsaberSlashVfx')
ART_DIR = r'C:\Users\youndonghyeok\.gemini\antigravity\brain\6b2011a5-46d1-4390-918a-0a7e6a97c5c0'
os.makedirs(OUT_DIR, exist_ok=True)

NATIVE, SCALE, FRAMES = 64, 8, 6

# Strictly ENDESGA 64 — blazing white-core red plasma lightsaber palette (6 colors)
COL = {
    "W": (0xff, 0xff, 0xff),  # blinding pure-white laser core (matches Lightsaber blade!)
    "P": (0xf6, 0x81, 0x87),  # hot rose-white plasma inner glow
    "L": (0xff, 0x00, 0x40),  # vivid neon crimson-red plasma aura
    "R": (0xea, 0x32, 0x3c),  # intense laser scarlet glow
    "C": (0xc4, 0x24, 0x30),  # deep plasma crimson outer rim
    "D": (0x89, 0x1e, 0x2b),  # cooling laser sear fade
}

# Sleek high-speed plasma slash arc (sweeping top-right -> bottom-left with laser precision)
P0 = (56.0, 8.0)
P1 = (24.0, 24.0)
P2 = (8.0, 56.0)

# Tight inner plasma sear line (leaves a sizzling laser cut scar)
S0 = (52.0, 12.0)
S1 = (30.0, 30.0)
S2 = (12.0, 52.0)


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

    def draw_arc(self, t0, t1, max_w, layers, p0=P0, p1=P1, p2=P2, peak_pos=0.55, front_bias=-0.35, steps=180):
        for width_scale, col in layers:
            if not col:
                continue
            for i in range(steps + 1):
                u = i / steps
                t = t0 + (t1 - t0) * u
                if u <= peak_pos:
                    env = math.sin((u / max(1e-6, peak_pos)) * math.pi * 0.5) ** 0.9
                else:
                    env = math.sin(((1.0 - u) / max(1e-6, 1.0 - peak_pos)) * math.pi * 0.5) ** 1.15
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

    def draw_streak(self, x0, y0, x1, y1, col_head="W", col_tail="R"):
        """Crisp sci-fi plasma spark streak spraying off the laser cut."""
        steps = max(2, int(math.hypot(x1 - x0, y1 - y0) * 2))
        for i in range(steps + 1):
            t = i / float(steps)
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t
            self.put(x, y, col_head if t > 0.55 else col_tail)

    def draw_sear_line(self, t0, t1, width, core_col, glow_col, steps=100):
        """Straight sizzling laser burn cut left behind after the swing."""
        for w_sc, col in [(1.0, glow_col), (0.45, core_col)]:
            if not col: continue
            for i in range(steps + 1):
                t = t0 + (t1 - t0) * (i / steps)
                bx, by = bezier(t, S0, S1, S2)
                nx, ny = bezier_normal(t, S0, S1, S2)
                half = width * w_sc * 0.5
                s = max(1, int(math.ceil(half * 4)))
                for k in range(-s, s + 1):
                    off = (k / float(s)) * half
                    self.put(bx + nx * off, by + ny * off, col)


def build_frames():
    out = []

    # Frame 0: Laser blade ignites & snaps down from top-right
    f = Frame()
    f.draw_arc(0.00, 0.44, max_w=4.4, peak_pos=0.72, layers=[(1.00, "C"), (0.82, "L"), (0.62, "P"), (0.42, "W")])
    f.draw_streak(48, 12, 54, 7, "W", "L")
    f.draw_streak(43, 18, 49, 22, "P", "R")
    out.append(f.c)

    # Frame 1: High-velocity plasma arc cleaving through center with blazing white core
    f = Frame()
    f.draw_arc(0.02, 0.86, max_w=8.2, peak_pos=0.68, layers=[(1.00, "C"), (0.86, "L"), (0.68, "R"), (0.50, "P"), (0.34, "W")])
    # Plasma sparks spraying off impact zone
    f.draw_streak(32, 28, 42, 22, "W", "L")
    f.draw_streak(28, 32, 20, 24, "W", "R")
    f.draw_streak(36, 22, 43, 14, "P", "C")
    f.draw_streak(24, 38, 17, 43, "P", "L")
    out.append(f.c)

    # Frame 2: PEAK LIGHTSABER CLEAVE — blinding white-core neon red arc + sizzling plasma discharge
    f = Frame()
    f.draw_arc(0.04, 1.00, max_w=9.8, peak_pos=0.56, layers=[(1.00, "D"), (0.90, "C"), (0.76, "L"), (0.60, "R"), (0.46, "P"), (0.34, "W")])
    # Intense plasma sear cut right along the blade path
    f.draw_sear_line(0.10, 0.90, width=2.4, core_col="W", glow_col="L")
    # High-energy sparks & plasma droplets bursting outward perpendicular to the cut
    sparks = [
        (30, 30, 42, 24, "W", "L"),
        (30, 30, 18, 22, "W", "L"),
        (26, 35, 36, 43, "W", "R"),
        (35, 25, 27, 15, "P", "R"),
        (42, 18, 50, 13, "W", "L"),
        (19, 44, 12, 49, "W", "L"),
        (22, 39, 15, 34, "P", "C"),
        (38, 29, 46, 35, "P", "C"),
    ]
    for x0, y0, x1, y1, ch, ct in sparks:
        f.draw_streak(x0, y0, x1, y1, ch, ct)
    out.append(f.c)

    # Frame 3: Glowing white-red laser burn scar cooling + trailing plasma arc wisps
    f = Frame()
    f.draw_arc(0.18, 0.98, max_w=4.8, peak_pos=0.50, layers=[(1.00, "D"), (0.76, "C"), (0.50, "L"), (0.28, "P")])
    f.draw_sear_line(0.12, 0.88, width=2.0, core_col="W", glow_col="R")
    for x0, y0, x1, y1, ch, ct in [
        (38, 22, 46, 17, "P", "R"),
        (23, 38, 16, 44, "P", "R"),
        (32, 34, 40, 40, "R", "C"),
        (25, 26, 18, 19, "R", "C"),
    ]:
        f.draw_streak(x0, y0, x1, y1, ch, ct)
    out.append(f.c)

    # Frame 4: Cooling crimson sear line breaking into hot plasma sparks
    f = Frame()
    f.draw_sear_line(0.18, 0.48, width=1.4, core_col="P", glow_col="R")
    f.draw_sear_line(0.54, 0.86, width=1.4, core_col="P", glow_col="R")
    for px, py, col in [(45, 16, "L"), (49, 14, "C"), (15, 46, "L"), (12, 49, "C"), (38, 39, "R"), (20, 21, "R"), (32, 31, "P")]:
        f.put(px, py, col)
    out.append(f.c)

    # Frame 5: Fading red-hot embers
    f = Frame()
    f.draw_sear_line(0.28, 0.42, width=1.0, core_col="R", glow_col="D")
    f.draw_sear_line(0.62, 0.78, width=1.0, core_col="R", glow_col="D")
    for px, py, col in [(47, 15, "D"), (14, 48, "D"), (36, 37, "C"), (22, 23, "C"), (30, 32, "R")]:
        f.put(px, py, col)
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

sheet_path = os.path.join(OUT_DIR, "LightsaberSlashSheet.png")
sheet.save(sheet_path)
print("Saved:", sheet_path, sheet.size)

# 3-way weapon VFX comparison: HolySword / DemonicSword / Lightsaber!
holy = Image.open(os.path.join(ROOT, "Assets", "Project333", "Resources", "Project333", "Presentation", "Hero", "HeroHolySlashSheet.png")).convert("RGBA")
demon = Image.open(os.path.join(ROOT, "Assets", "Project333", "Resources", "Project333", "Presentation", "DemonicSword", "DemonicSwordSlashSheet.png")).convert("RGBA")
cw, ch = 1536, 256
cmp_img = Image.new("RGBA", (cw, ch * 3 + 20), (34, 38, 50, 255))
cmp_img.alpha_composite(holy.resize((cw, ch), Image.NEAREST), (0, 0))
cmp_img.alpha_composite(demon.resize((cw, ch), Image.NEAREST), (0, ch + 10))
cmp_img.alpha_composite(sheet.resize((cw, ch), Image.NEAREST), (0, ch * 2 + 20))
cmp_img.save(os.path.join(ART_DIR, "lightsaber_slash_compare.png"))

# In-context GIF: Master with Lightsaber Attack.png + LightsaberSlashSheet on enemy
atk = Image.open(os.path.join(ROOT, "Assets", "Unit", "Master", "Weapons", "Lightsaber", "Attack.png")).convert("RGBA")
idle = Image.open(os.path.join(ROOT, "Assets", "Unit", "Master", "Weapons", "Lightsaber", "Idle.png")).convert("RGBA")
gob = Image.open(os.path.join(ROOT, "Assets", "Unit", "Goblin", "Idle.png")).convert("RGBA").crop((0, 0, 512, 512))

W, H = 560, 280
gif_frames = []
for step in range(9):
    bg = Image.new("RGBA", (W, H), (36, 40, 54, 255))
    draw = ImageDraw.Draw(bg)
    draw.rectangle([0, 244, W, H], fill=(24, 28, 38, 255))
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

gif_frames[0].save(os.path.join(ART_DIR, "lightsaber_slash.gif"), save_all=True, append_images=gif_frames[1:], duration=80, loop=0)
print("Saved preview & GIF")
