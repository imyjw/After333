import os, math
from PIL import Image, ImageDraw

ROOT = r'C:\Project_333'
OUT_DIR = os.path.join(ROOT, 'TempBuild', 'AcidSlimePixel')
ART_DIR = r'C:\Users\youndonghyeok\.gemini\antigravity\brain\6b2011a5-46d1-4390-918a-0a7e6a97c5c0'
os.makedirs(OUT_DIR, exist_ok=True)

SCALE = 8
N = 64

# Strictly ENDESGA 64 Toxic Acid Slime Palette (10 colors incl. outline, eye glint, hit red)
PAL = {
    'K': (0x00, 0x00, 0x00, 255),  # crisp 1px black outline & eyes
    'T': (0x13, 0x4c, 0x4c, 255),  # deep toxic teal-green bottom shadow
    'D': (0x1e, 0x6f, 0x50, 255),  # dark emerald acid shadow
    'G': (0x33, 0x98, 0x4b, 255),  # rich green slime body
    'L': (0x5a, 0xc5, 0x4f, 255),  # vibrant toxic green main body
    'Y': (0x99, 0xe6, 0x5f, 255),  # bright chartreuse acid glow
    'N': (0xd3, 0xfc, 0x7e, 255),  # neon acid-yellow core & fizzing bubbles
    'E': (0xff, 0xeb, 0x57, 255),  # glowing acid-yellow eye glint (matches Goblin style!)
    'W': (0xff, 0xff, 0xff, 255),  # glossy jelly specular highlight
    'R': (0xea, 0x32, 0x3c, 255),  # hit-flash red
}


def new_grid():
    return [[None for _ in range(N)] for _ in range(N)]


def pset(g, x, y, c):
    ix, iy = int(round(x)), int(round(y))
    if 1 <= ix < N - 1 and 1 <= iy < N - 2:
        g[iy][ix] = c


def add_outline(g):
    out = [row[:] for row in g]
    for y in range(1, N - 2):
        for x in range(1, N - 1):
            if g[y][x] is not None:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nb = g[y + dy][x + dx]
                if nb is not None and nb != 'K':
                    out[y][x] = 'K'
                    break
    return out


def draw_slime(
    cx=32, base_y=60,
    rx=9.0, ry=14.0,
    lean=0.0,
    wobble_phase=0.0,
    eye_dy=0, eye_dx=0,
    mouth_open=0,
    bubbles=(),
    float_drops=(),
    splash_len=0,
    puddle=False,
    squint=False,
    no_face=False,
):
    g = new_grid()

    top_y = int(math.floor(base_y - ry))
    for y in range(max(2, top_y - 1), base_y + 1):
        v = (base_y - y) / max(1.0, float(ry))
        if v < 0.0 or v > 1.02:
            continue
        if puddle:
            half_w = rx * math.sqrt(max(0.0, 1.0 - (v ** 1.65)))
        else:
            dome = math.sqrt(max(0.0, 1.0 - (v ** 2.1)))
            # Organic oozing skirt flare near bottom + gentle jelly wobble
            flare = 1.0 + 0.18 * (max(0.0, 1.0 - v) ** 2.8)
            wob = 0.06 * math.sin(v * 5.2 + wobble_phase)
            half_w = rx * dome * (flare + wob)
        shift_x = lean * (v ** 1.25)
        # Organic asymmetric ooze puddle edge on left/back
        left_extra = (1.6 * (max(0.0, 1.0 - v) ** 3.2)) if not puddle else 0.0
        x_min = int(math.floor(cx + shift_x - half_w - left_extra))
        x_max = int(math.ceil(cx + shift_x + half_w))

        for x in range(x_min, x_max + 1):
            nx = (x - (cx + shift_x)) / max(0.8, half_w)
            core_dist = math.hypot((nx - 0.10) * 1.05, (v - 0.52) * 1.30)
            if v < 0.14:
                col = 'T' if nx < 0.30 else 'D'
            elif v < 0.30:
                col = 'D' if nx < -0.10 else ('G' if nx < 0.55 else 'L')
            elif nx < -0.60:
                col = 'D' if v < 0.55 else 'G'
            elif v > 0.78 and nx > -0.22:
                col = 'N' if (v > 0.85 and -0.05 <= nx <= 0.55) else 'Y'
            elif core_dist < 0.38 and not puddle:
                col = 'Y'
            elif nx > 0.32 or v > 0.55:
                col = 'L'
            else:
                col = 'G'
            pset(g, x, y, col)

    # Subtle translucent glow ridge inside back-top dome
    if not puddle and ry >= 10:
        bx_crest = int(round(cx + lean * 0.6 - rx * 0.32))
        by_crest = int(round(base_y - ry * 0.72))
        pset(g, bx_crest, by_crest, 'Y')
        pset(g, bx_crest + 1, by_crest, 'N')

    # Glossy jelly specular highlight on upper-right dome
    if not puddle and ry >= 7:
        hx = cx + lean * 0.75 + rx * 0.30
        hy = base_y - ry * 0.76
        pset(g, hx, hy, 'W')
        pset(g, hx + 1, hy, 'W')
        pset(g, hx + 2, hy + 1, 'N')
        pset(g, hx - 1, hy + 1, 'N')

    # Internal floating neon-acid bubbles
    for bx, by, r_b in bubbles:
        if r_b <= 1:
            pset(g, bx, by, 'N')
            pset(g, bx, by + 1, 'Y')
        else:
            pset(g, bx, by, 'W')
            pset(g, bx + 1, by, 'N')
            pset(g, bx, by + 1, 'N')
            pset(g, bx + 1, by + 1, 'Y')

    # Expressive Acid Slime face (right-facing, matching Goblin/Mimic boldness!)
    if not no_face and not puddle:
        ex1 = int(round(cx + lean * 0.45 + eye_dx))
        ex2 = ex1 + 4
        ey = int(round(base_y - ry * 0.56 + eye_dy))
        if squint:
            pset(g, ex1, ey, 'K'); pset(g, ex1 + 1, ey, 'K')
            pset(g, ex2, ey, 'K'); pset(g, ex2 + 1, ey, 'K')
        else:
            # Bold 2x2 eyes: crisp black pupil + toxic yellow glowing eye glint (like Goblin!)
            pset(g, ex1, ey, 'K');     pset(g, ex1 + 1, ey, 'K')
            pset(g, ex1, ey + 1, 'E'); pset(g, ex1 + 1, ey + 1, 'K')
            pset(g, ex2, ey, 'K');     pset(g, ex2 + 1, ey, 'K')
            pset(g, ex2, ey + 1, 'E'); pset(g, ex2 + 1, ey + 1, 'K')

        # Organic wavy slime mouth / open acid maw
        my = ey + 3
        if mouth_open == 1:
            pset(g, ex1 + 1, my, 'T'); pset(g, ex1 + 2, my + 1, 'T'); pset(g, ex1 + 3, my, 'T')
        elif mouth_open >= 2:
            # Rounded gaping acid maw glowing neon-lime inside!
            for dx in range(1, 5):
                pset(g, ex1 + dx, my - 1, 'K')
                pset(g, ex1 + dx, my + 2, 'K')
            pset(g, ex1, my, 'K'); pset(g, ex1, my + 1, 'K')
            pset(g, ex1 + 5, my, 'K'); pset(g, ex1 + 5, my + 1, 'K')
            for dx in range(1, 5):
                pset(g, ex1 + dx, my, 'T' if dx == 1 else 'N')
                pset(g, ex1 + dx, my + 1, 'Y' if dx in (1, 4) else 'W')

    # Crisp 1px #000000 body outline
    g = add_outline(g)

    # Attack sizzling acid-glob splash shooting forward-right (kept neatly inside 64x64!)
    if splash_len > 0:
        sx0 = cx + lean * 0.45 + rx - 1
        sy0 = base_y - ry * 0.40
        sp = new_grid()
        for t_i in range(splash_len):
            u = t_i / float(max(1, splash_len - 1))
            px = sx0 + t_i
            r_glob = 1.1 + 2.1 * (u ** 1.35)
            py = sy0 + math.sin(u * math.pi) * (-2.0) + u * 1.4
            ri = int(math.ceil(r_glob))
            for dy in range(-ri, ri + 1):
                for dx in range(-ri, ri + 1):
                    if dx*dx + dy*dy <= r_glob*r_glob:
                        col = 'W' if (u > 0.72 and dx == 0 and dy == 0) else ('N' if (abs(dy) <= 1 and u > 0.30) else ('Y' if dy <= 0 else 'L'))
                        pset(sp, px + dx, py + dy, col)
        sp = add_outline(sp)
        for y in range(N):
            for x in range(N):
                if sp[y][x] is not None:
                    g[y][x] = sp[y][x]

    # Floating popping acid bubbles & tiny sizzling drops
    for fx, fy, kind in float_drops:
        if kind == 'pop':
            pset(g, fx, fy, 'N'); pset(g, fx + 1, fy, 'W')
            pset(g, fx, fy + 1, 'Y'); pset(g, fx + 1, fy + 1, 'L')
            for ox, oy in ((-1, 0), (-1, 1), (2, 0), (2, 1), (0, -1), (1, -1), (0, 2), (1, 2)):
                if 1 <= int(fx + ox) < N - 1 and 1 <= int(fy + oy) < N - 2 and g[int(fy + oy)][int(fx + ox)] is None:
                    g[int(fy + oy)][int(fx + ox)] = 'K'
        elif kind == 'dot':
            pset(g, fx, fy, 'N')
            pset(g, fx, fy + 1, 'K')

    return g


def to_silhouette(g, col_key):
    out = new_grid()
    for y in range(N):
        for x in range(N):
            if g[y][x] is not None:
                out[y][x] = col_key
    return out


def render_sheet(frames):
    sheet = Image.new('RGBA', (N * len(frames) * SCALE, N * SCALE), (0, 0, 0, 0))
    for i, g in enumerate(frames):
        tiny = Image.new('RGBA', (N, N), (0, 0, 0, 0))
        px = tiny.load()
        for y in range(N):
            for x in range(N):
                if g[y][x] is not None:
                    px[x, y] = PAL[g[y][x]]
        sheet.paste(tiny.resize((N * SCALE, N * SCALE), Image.NEAREST), (i * N * SCALE, 0))
    return sheet


idle_frames = [
    draw_slime(cx=32, base_y=60, rx=9.0, ry=14.0, wobble_phase=0.0, bubbles=[(26, 55, 2), (29, 51, 1)], float_drops=[]),
    draw_slime(cx=32, base_y=60, rx=9.8, ry=12.4, wobble_phase=1.2, eye_dy=1, bubbles=[(25, 54, 2), (28, 50, 1)], float_drops=[(29, 44, 'pop')]),
    draw_slime(cx=32, base_y=60, rx=8.6, ry=14.8, wobble_phase=2.4, eye_dy=-1, bubbles=[(27, 53, 2), (30, 56, 1)], float_drops=[(30, 41, 'dot'), (26, 43, 'dot')]),
    draw_slime(cx=32, base_y=60, rx=9.2, ry=13.5, wobble_phase=3.6, bubbles=[(26, 56, 1), (29, 52, 2)], float_drops=[]),
]

run_frames = [
    draw_slime(cx=31, base_y=60, rx=10.4, ry=10.8, lean=-1.0, wobble_phase=0.4, eye_dy=1, bubbles=[(25, 55, 2)], float_drops=[(20, 58, 'dot')]),
    draw_slime(cx=33, base_y=55, rx=7.8, ry=15.2, lean=2.5, wobble_phase=1.6, eye_dy=-1, bubbles=[(28, 49, 2), (30, 52, 1)], float_drops=[(23, 57, 'pop'), (25, 59, 'dot')]),
    draw_slime(cx=35, base_y=52, rx=8.6, ry=13.8, lean=2.0, wobble_phase=2.8, bubbles=[(30, 46, 2)], float_drops=[(24, 53, 'pop'), (21, 56, 'dot')]),
    draw_slime(cx=33, base_y=60, rx=10.8, ry=10.6, lean=1.0, wobble_phase=4.0, eye_dy=1, bubbles=[(27, 55, 2), (36, 56, 1)], float_drops=[(20, 57, 'pop'), (46, 58, 'dot')]),
]

attack_frames = [
    draw_slime(cx=31, base_y=60, rx=10.0, ry=11.8, lean=-1.5, wobble_phase=0.5, eye_dy=1, mouth_open=1, bubbles=[(25, 55, 2), (29, 51, 2)], float_drops=[(27, 45, 'pop')]),
    draw_slime(cx=29, base_y=60, rx=8.8, ry=14.6, lean=-2.5, wobble_phase=1.5, eye_dy=-1, mouth_open=2, bubbles=[(24, 53, 2), (27, 49, 1)], float_drops=[(26, 42, 'pop'), (34, 43, 'dot')]),
    draw_slime(cx=33, base_y=60, rx=9.4, ry=13.4, lean=3.5, wobble_phase=2.5, eye_dx=1, mouth_open=2, bubbles=[(27, 54, 2)], splash_len=8, float_drops=[(49, 47, 'pop'), (45, 56, 'dot')]),
    draw_slime(cx=34, base_y=60, rx=9.6, ry=12.8, lean=4.0, wobble_phase=3.5, eye_dx=1, mouth_open=2, bubbles=[(28, 55, 1)], splash_len=11, float_drops=[(53, 46, 'pop'), (50, 56, 'pop'), (57, 51, 'dot')]),
    draw_slime(cx=32, base_y=60, rx=9.2, ry=13.5, lean=1.0, wobble_phase=4.5, mouth_open=1, bubbles=[(26, 55, 2)], float_drops=[(44, 53, 'dot'), (48, 57, 'dot')]),
]

beattacked_frames = [
    to_silhouette(draw_slime(cx=29, base_y=60, rx=9.8, ry=12.4, lean=-3.0, squint=True), 'R'),
    to_silhouette(draw_slime(cx=30, base_y=60, rx=9.4, ry=13.2, lean=-1.5, squint=True), 'R'),
]

d_puddle = draw_slime(cx=32, base_y=60, rx=13.8, ry=4.8, puddle=True, no_face=True, bubbles=[(28, 57, 1), (35, 58, 1)], float_drops=[(31, 51, 'pop'), (38, 54, 'dot')])
death_frames = [
    draw_slime(cx=31, base_y=60, rx=10.2, ry=11.8, lean=-2.0, squint=True, bubbles=[(25, 53, 2), (34, 52, 1)], float_drops=[(23, 46, 'pop'), (39, 47, 'dot')]),
    draw_slime(cx=32, base_y=60, rx=12.0, ry=8.2, squint=True, bubbles=[(26, 56, 2), (35, 55, 1)], float_drops=[(28, 49, 'pop'), (40, 52, 'pop')]),
    d_puddle,
    to_silhouette(d_puddle, 'W'),
    to_silhouette(d_puddle, 'W'),
]

sheets = {
    'Idle': idle_frames,
    'Run': run_frames,
    'Attack': attack_frames,
    'BeAttacked': beattacked_frames,
    'Death': death_frames,
}

for name, frs in sheets.items():
    sh = render_sheet(frs)
    sh.save(os.path.join(OUT_DIR, f'{name}.png'))

gob = Image.open(os.path.join(ROOT, 'Assets', 'Unit', 'Goblin', 'Idle.png')).convert('RGBA').crop((0,0,512,512))
mim = Image.open(os.path.join(ROOT, 'Assets', 'Unit', 'Mimic', 'Idle.png')).convert('RGBA').crop((0,0,512,512))
sli = Image.open(os.path.join(OUT_DIR, 'Idle.png')).convert('RGBA').crop((0,0,512,512))
cmp_img = Image.new('RGBA', (512 * 3, 512), (42, 46, 58, 255))
draw = ImageDraw.Draw(cmp_img)
draw.line([(0, 496), (512 * 3, 496)], fill=(110, 125, 150, 255), width=2)
cmp_img.alpha_composite(gob, (0, 0))
cmp_img.alpha_composite(sli, (512, 0))
cmp_img.alpha_composite(mim, (1024, 0))
cmp_img.crop((0, 240, 1536, 512)).save(os.path.join(ART_DIR, 'acid_slime_scale_compare.png'))

rows = []
for name in ['Idle', 'Run', 'Attack', 'BeAttacked', 'Death']:
    im = Image.open(os.path.join(OUT_DIR, f'{name}.png')).convert('RGBA')
    n = im.width // 512
    x0, y0, x1, y1 = 128, 288, 496, 512
    rw, rh = (x1 - x0) // 2, (y1 - y0) // 2
    st = Image.new('RGBA', (rw * n, rh), (40, 44, 56, 255))
    for i in range(n):
        fr = im.crop((i*512 + x0, y0, i*512 + x1, y1)).resize((rw, rh), Image.NEAREST)
        st.alpha_composite(fr, (i * rw, 0))
    rows.append(st)
mw = max(r.width for r in rows)
ov = Image.new('RGBA', (mw, sum(r.height + 6 for r in rows)), (24, 26, 34, 255))
y = 0
for r in rows:
    ov.alpha_composite(r, (0, y)); y += r.height + 6
ov.save(os.path.join(ART_DIR, 'acid_slime_all_motions.png'))

for name, dur in [('Idle', 170), ('Run', 110), ('Attack', 105), ('Death', 140)]:
    im = Image.open(os.path.join(OUT_DIR, f'{name}.png')).convert('RGBA')
    n = im.width // 512
    gfs = []
    for i in range(n):
        bg = Image.new('RGBA', (256, 200), (40, 44, 56, 255))
        fr = im.crop((i*512 + 128, 288, i*512 + 496, 512))
        bg.alpha_composite(fr.resize((256, 156), Image.NEAREST), (0, 28))
        gfs.append(bg.convert('P', palette=Image.ADAPTIVE))
    gfs[0].save(os.path.join(ART_DIR, f'acid_slime_{name}.gif'), save_all=True, append_images=gfs[1:], duration=dur, loop=0)
print('POLISHED AcidSlime OK')


