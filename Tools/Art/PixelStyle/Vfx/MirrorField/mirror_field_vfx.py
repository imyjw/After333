#!/usr/bin/env python3
"""트랩-미러 필드(TrapMirrorField) VFX sheets in the After333 pixel style.

  Mirror.png  8 frames, unit grid (native 64, ground y=61, centre x=32, x8 -> 512 cells). A standing
              oval mirror appears IN FRONT of the unit (right side of the cell = the facing side;
              code mirrors the image when the attacker stands to the left):
              0 light line, 1 half-grown, 2 full with white flash, 3-4 shimmer, 5 reflection flash,
              6 cracked, 7 shards falling. Glass centre = native (50, 46).
  Beam.png    3 frames, native 48x8 (x8 -> 384x64 cells): blue beam strip, inlet at x=0, outlet at
              x=47; code stretches it between two points (incoming and reflected beam).
  Hit.png     4 frames, native 32x32 (x8 -> 256 cells): blue burst where the reflected beam lands.
ENDESGA 64, alpha 0/255; the mirror frame has a black outline, beams/bursts have none.

  py Tools/Art/PixelStyle/Vfx/MirrorField/mirror_field_vfx.py [out_dir]

Default out_dir: TempBuild/MirrorFieldVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

SCALE = 8
K = (0x00, 0x00, 0x00)
WHITE = (0xff, 0xff, 0xff)
FRAME_LIT = (0xc7, 0xcf, 0xdd)
FRAME = (0x92, 0xa1, 0xb9)
FRAME_DARK = (0x65, 0x73, 0x92)
GLASS_DEEP = (0x00, 0x69, 0xaa)
GLASS = (0x00, 0x98, 0xdc)
GLASS_LIT = (0x00, 0xcd, 0xf9)
SHINE = (0x94, 0xfd, 0xff)
SKY = (0x0c, 0xf1, 0xff)

MX, MY = 50, 46            # glass centre (in front of the unit, clear of held weapons)
GRX, GRY = 3.6, 8.6        # glass radii


def to_image(px, w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for (x, y), c in px.items():
        if 0 <= x < w and 0 <= y < h:
            img.putpixel((int(x), int(y)), c + (255,))
    return img.resize((w * SCALE, h * SCALE), Image.NEAREST)


def ellipse(px, cx, cy, rx, ry, fn):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            v = ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2
            if v <= 1:
                fn(x, y, v)


def mirror(px, sy=1.0, glass_mode="normal", shine_phase=0.0, cracked=False):
    ry_g = GRY * sy
    ry_f = ry_g + 1.6
    rx_f = GRX + 1.6
    ellipse(px, MX, MY, rx_f + 1, ry_f + 1, lambda x, y, v: px.__setitem__((x, y), K))           # outline
    ellipse(px, MX, MY, rx_f, ry_f, lambda x, y, v: px.__setitem__((x, y), FRAME_LIT if x < MX - 1 else FRAME if x < MX + 2 else FRAME_DARK))

    def glass(x, y, v):
        if glass_mode == "flash":
            c = WHITE if v < .6 else SHINE
        else:
            d = (x - MX) + (y - MY) * .5
            band = abs(d - (shine_phase * 14 - 7)) < 1.2
            c = SHINE if band else GLASS_LIT if x < MX - 1 else GLASS if v < .7 else GLASS_DEEP
        px[(x, y)] = c
    ellipse(px, MX, MY, GRX, ry_g, glass)
    if cracked:
        for (x0, y0, dx, dy, n) in ((MX, MY - 2, 1, 1, 6), (MX, MY - 2, -1, 1, 5), (MX, MY - 2, 0, -1, 6), (MX - 1, MY + 3, -1, 1, 4)):
            for i in range(n):
                px[(x0 + dx * i, y0 + dy * i)] = WHITE if i % 2 else K
    # stand down to the ground
    base_top = int(MY + ry_f + 1)
    if sy >= .99:
        for y in range(base_top, 61):
            px[(MX - 1, y)] = K; px[(MX, y)] = FRAME; px[(MX + 1, y)] = K
        for x in range(MX - 3, MX + 4):
            px[(x, 61)] = K if x in (MX - 3, MX + 3) else FRAME_DARK
            px[(x, 60)] = K if x in (MX - 3, MX + 3) else FRAME


def mirror_frame(f):
    px = {}
    if f == 0:
        for y in range(36, 61):
            px[(MX, y)] = WHITE if y % 3 else SHINE
    elif f == 1:
        mirror(px, sy=.5, glass_mode="flash")
    elif f == 2:
        mirror(px, glass_mode="flash")
    elif f in (3, 4):
        mirror(px, shine_phase=(f - 3) * .5 + .2)
    elif f == 5:
        mirror(px, glass_mode="flash")
    elif f == 6:
        mirror(px, shine_phase=.9, cracked=True)
    else:
        # shards falling: a few glass and frame chips drop toward the ground
        for k, (ox, oy, c) in enumerate(((-3, -6, GLASS_LIT), (2, -4, SHINE), (-1, 0, GLASS), (3, 2, FRAME),
                                         (-4, 4, GLASS_DEEP), (1, 6, SHINE), (4, -1, GLASS_LIT), (-2, 8, FRAME_LIT))):
            x, y = MX + ox + (1 if k % 2 else -1), MY + oy + 6
            px[(x, y)] = c
            px[(x + 1, y)] = c
            if k % 3 == 0:
                px[(x, y + 1)] = c
    return to_image(px, 64, 64)


def beam_frame(f):
    px = {}
    for x in range(48):
        wob = .6 * math.sin(2 * math.pi * (x / 9.0 + f / 3))
        half = 2.6 + wob
        for y in range(8):
            d = abs(y + .5 - 4)
            if d <= half:
                t = d / max(half, .01)
                px[(x, y)] = WHITE if t < .3 else SHINE if t < .55 else SKY if t < .8 else GLASS
        if (x + f * 4) % 11 == 0:                     # sparkles along the beam
            px[(x, 0 if f % 2 else 7)] = SHINE
    return to_image(px, 48, 8)


def hit_frame(f):
    px = {}
    c, r = 16, (3, 6, 9, 11)[f]
    if f <= 2:
        def fill(x, y, v):
            px[(x, y)] = WHITE if v < .2 else SHINE if v < .5 else SKY
        ellipse(px, c, c, r * (1 if f < 2 else .6), r * (1 if f < 2 else .6), fill)
    for k in range(6):                               # hexagonal shard rays
        a = 2 * math.pi * k / 6 + (.25 if f % 2 else 0)
        for i in range(int(r * .5), int(r * 1.3)):
            if f == 3 and i % 2:
                continue
            px[(int(c + math.cos(a) * i), int(c + math.sin(a) * i))] = SKY if f < 3 else GLASS
    if f >= 2:
        n = int(r * 7)
        for k in range(n):
            a = 2 * math.pi * k / n
            if f == 3 and k % 3 == 0:
                continue
            px[(int(c + math.cos(a) * r), int(c + math.sin(a) * r))] = SHINE if f == 2 else GLASS
    return to_image(px, 32, 32)


def save(frames, w, h, path):
    sheet = Image.new("RGBA", (w * len(frames), h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (w * i, 0))
    sheet.save(path)


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "MirrorFieldVfx")
    os.makedirs(dst, exist_ok=True)
    save([mirror_frame(f) for f in range(8)], 512, 512, os.path.join(dst, "Mirror.png"))
    save([beam_frame(f) for f in range(3)], 384, 64, os.path.join(dst, "Beam.png"))
    save([hit_frame(f) for f in range(4)], 256, 256, os.path.join(dst, "Hit.png"))
    print("wrote", dst)


if __name__ == "__main__":
    main()
