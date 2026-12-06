#!/usr/bin/env python3
"""Refine the existing Cerberus sheets (Assets/Unit/Cerberus) toward the Sangun look.

The original sheets are 2px-grain art with blur, soft/semi-transparent edges, low
contrast, a light fringe and no bottom margin. Sangun (Assets/Unit/Sangun) is crisp,
higher-contrast, dark-outlined and larger. Per frame, keeping every pose and frame count:
  1. snap to the 2px grain (dominant colour per 2x2 block) and binarise alpha;
  2. recolour the pale flame blobs to a fire ramp (#ffeb57/#ffa214/#ed7614), then quantise
     the rest to one shared palette (crisp, consistent pixels);
  3. stretch value contrast / brighten toward Sangun's levels (warm red kept, slightly desaturated);
  4. replace the soft rim with a 1 native-px dark maroon outline and light the top edge;
  5. scale x1.25 (native x2.5) about the bottom centre, ground at y=495 (16px margin).
BeAttacked = red silhouettes and the last two Death frames = white silhouettes are rebuilt
from the refined frames the same way the old sheets did.

  py Tools/Art/PixelStyle/Characters/Cerberus/cerberus_refine.py [out_dir]

Default out_dir: TempBuild/CerberusRefined. Never writes into Assets/.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Unit", "Cerberus")
CELL, GRAIN, SCALE, GROUND = 512, 2, 1.25, 495
OUTLINE = (0x2b, 0x0e, 0x13)
COLORS = 96


def native(frame):
    """2px-grain frame -> 256px native with binary alpha (dominant colour per block)."""
    a = np.array(frame)
    n = CELL // GRAIN
    out = np.zeros((n, n, 4), np.uint8)
    for y in range(n):
        for x in range(n):
            blk = a[y * 2:y * 2 + 2, x * 2:x * 2 + 2].reshape(-1, 4)
            op = blk[blk[:, 3] >= 128]
            if len(op) >= 2:
                vals, cnt = np.unique(op[:, :3], axis=0, return_counts=True)
                out[y, x, :3] = vals[cnt.argmax()]
                out[y, x, 3] = 255
    return Image.fromarray(out, "RGBA")


FIRE = [(0xff, 0xeb, 0x57), (0xff, 0xa2, 0x14), (0xed, 0x76, 0x14)]   # core, mid, outer


def recolor_flames(img):
    """The old flames are pale pink-white blobs; give them a real fire ramp.

    Candidates: bright (V>=200), warm (hue <=45 or >=235 of 255), slightly tinted (6<=S<=185;
    the pure-white bite marks have S<6). Only 8-connected blobs of 12+ native px count, so
    tiny teeth/eye glints stay. Returns (image, flame mask)."""
    a = np.array(img)
    hsv = np.array(img.convert("RGB").convert("HSV")).astype(int)
    h, sat, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    cand = (a[..., 3] > 0) & (v >= 200) & (sat >= 6) & (sat <= 185) & ((h <= 45) | (h >= 235))
    mask = np.zeros_like(cand)
    seen = np.zeros_like(cand)
    H, W = cand.shape
    for y0, x0 in zip(*np.nonzero(cand)):
        if seen[y0, x0]:
            continue
        stack, comp = [(y0, x0)], []
        seen[y0, x0] = True
        while stack:
            y, x = stack.pop()
            comp.append((y, x))
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    ny, nx = y + dy, x + dx
                    if 0 <= ny < H and 0 <= nx < W and cand[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
        if len(comp) >= 12:
            for y, x in comp:
                mask[y, x] = True
                a[y, x, :3] = FIRE[0] if sat[y, x] < 60 else FIRE[1] if sat[y, x] < 130 else FIRE[2]
    return Image.fromarray(a, "RGBA"), mask


def grade(img, keep):
    rgb = img.convert("RGB")
    rgb = ImageEnhance.Brightness(rgb).enhance(1.12)
    rgb = ImageEnhance.Contrast(rgb).enhance(1.25)
    rgb = ImageEnhance.Color(rgb).enhance(0.9)
    out = np.array(rgb.convert("RGBA"))
    out[..., 3] = np.array(img)[..., 3]
    out[keep] = np.array(img)[keep]                       # fire colours stay exact
    return Image.fromarray(out, "RGBA")


def outline(img, keep):
    a = np.array(img)
    m = a[..., 3] > 0
    inner = m & np.roll(m, 1, 0) & np.roll(m, -1, 0) & np.roll(m, 1, 1) & np.roll(m, -1, 1)
    rim = m & ~inner
    # keep bright details on the rim (teeth, flame tips, VFX) but darken the soft red/grey fringe
    lum = a[..., :3].astype(int) @ np.array([30, 59, 11]) // 100
    sat = a[..., :3].max(-1).astype(int) - a[..., :3].min(-1)
    vfx = (lum > 200) & (sat < 40)
    a[rim & ~vfx & ~keep, :3] = OUTLINE                 # flame tongues stay unoutlined like fire
    # light from above: pixels just under the top outline get a soft highlight (Sangun-like lit back)
    top = inner & ~np.roll(inner, 1, 0) & ~keep
    lit = a[top, :3].astype(int)
    a[top, :3] = np.clip(lit + (255 - lit) * 0.28, 0, 255).astype(np.uint8)
    return Image.fromarray(a, "RGBA")


def place(nat, src_bottom):
    """native 256 -> 512 cell, x1.25 about the bottom centre."""
    s = GRAIN * SCALE
    big = nat.resize((round(nat.width * s), round(nat.height * s)), Image.NEAREST)
    out = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    cx = CELL // 2
    # native x = 128 maps to cell centre; native bottom row maps to GROUND
    ox = round(cx - 128 * s)
    oy = round(GROUND + 1 - (src_bottom + 1) * s)
    box = (max(0, ox), max(0, oy))
    crop = big.crop((box[0] - ox, box[1] - oy, min(big.width, CELL - ox), min(big.height, CELL - oy)))
    out.alpha_composite(crop, box)
    return out


def silhouette(frame, color, dx=0):
    out = Image.new("RGBA", frame.size, (0, 0, 0, 0))
    out.paste(Image.new("RGBA", frame.size, color), (dx, 0), frame.split()[3])
    return out


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "CerberusRefined")
    os.makedirs(dst, exist_ok=True)
    motions = ["Idle", "Run", "Attack", "Death"]
    sheets = {m: Image.open(os.path.join(SRC, m + ".png")).convert("RGBA") for m in motions}
    nats = {m: [native(s.crop((i * CELL, 0, i * CELL + CELL, CELL))) for i in range(s.width // CELL)]
            for m, s in sheets.items()}
    nats["Death"] = nats["Death"][:5]                     # last two are rebuilt as white silhouettes
    fired = {m: [recolor_flames(f) for f in frames] for m, frames in nats.items()}
    graded = {m: [(grade(f, k), k) for f, k in frames] for m, frames in fired.items()}
    # one shared palette for every frame (fire pixels excluded so they cannot steal entries)
    strip = Image.new("RGB", (256 * sum(len(v) for v in graded.values()), 256), (0, 0, 0))
    k = 0
    for frames in graded.values():
        for g, _ in frames:
            strip.paste(g.convert("RGB"), (256 * k, 0))
            k += 1
    pal = strip.quantize(COLORS, method=Image.Quantize.MEDIANCUT)
    src_bottom = CELL // GRAIN - 1                         # original feet touch the cell bottom
    out = {}
    for m, frames in graded.items():
        res = []
        for g, keep in frames:
            q = np.array(g.convert("RGB").quantize(palette=pal, dither=Image.Dither.NONE).convert("RGBA"))
            q[..., 3] = np.array(g)[..., 3]
            q[keep] = np.array(g)[keep]
            res.append(place(outline(Image.fromarray(q, "RGBA"), keep), src_bottom))
        out[m] = res
    out["Death"] += [silhouette(out["Death"][4], (255, 255, 255, 255))] * 2
    out["BeAttacked"] = [silhouette(out["Idle"][0], (255, 0, 0, 255), -10), silhouette(out["Idle"][0], (255, 0, 0, 255))]
    for m, frames in out.items():
        sheet = Image.new("RGBA", (CELL * len(frames), CELL), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i * CELL, 0))
        sheet.save(os.path.join(dst, m + ".png"))
        print("wrote", m, len(frames), [f.getbbox() for f in frames])


if __name__ == "__main__":
    main()
