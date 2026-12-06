#!/usr/bin/env python3
"""After333 pixel-art style tool (reference: purchased 64x64 chibi sprite pack).

Usage (Python 3 + Pillow + numpy):
  py Tools/Art/PixelStyle/after333_pixel_style.py check <png> [<png> ...]
  py Tools/Art/PixelStyle/after333_pixel_style.py normalize <in.png> <out.png> --frames N [--height 18]
  py Tools/Art/PixelStyle/after333_pixel_style.py render <spec.txt> <out.png> [--native-out native.png]

`check` reports whether a 512px-cell motion sheet matches the style contract in
docs/pixel_art_style_guide.md. `normalize` converts a generated/painted draft
into a style-compliant sheet (native 64px grid, ENDESGA 64 palette, binary
alpha, 1px black outline, x8 nearest-neighbour upscale). It never writes into
Assets/ unless you pass such a path explicitly; prefer TempBuild/ outputs.
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image

# ENDESGA 64 palette (the purchased pack uses this palette) + pure black outline.
ENDESGA64 = [
    "ff0040", "131313", "1b1b1b", "272727", "3d3d3d", "5d5d5d", "858585", "b4b4b4",
    "ffffff", "c7cfdd", "92a1b9", "657392", "424c6e", "2a2f4e", "1a1932", "0e071b",
    "1c121c", "391f21", "5d2c28", "8a4836", "bf6f4a", "e69c69", "f6ca9f", "f9e6cf",
    "edab50", "e07438", "c64524", "8e251d", "ff5000", "ed7614", "ffa214", "ffc825",
    "ffeb57", "d3fc7e", "99e65f", "5ac54f", "33984b", "1e6f50", "134c4c", "0c2e44",
    "00396d", "0069aa", "0098dc", "00cdf9", "0cf1ff", "94fdff", "fdd2ed", "f389f5",
    "db3ffd", "7a09fa", "3003d9", "0c0293", "03193f", "3b1443", "622461", "93388f",
    "ca52c9", "c85086", "f68187", "f5555d", "ea323c", "c42430", "891e2b", "571c27",
]
OUTLINE = (0, 0, 0)
PALETTE = np.array([OUTLINE] + [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in ENDESGA64], dtype=np.int32)
PALETTE_SET = {tuple(c) for c in PALETTE.tolist()}

CELL = 512          # Unity frame size (docs/unit_animation_authoring.md)
SCALE = 8           # screen pixels per art pixel inside a 512 cell
NATIVE = CELL // SCALE  # 64x64 native canvas
BOTTOM_MARGIN_ART = 2   # 2 art px = 16 screen px


def nearest_palette(rgb):
    """rgb: (N,3) int array -> (N,) palette indices using redmean distance."""
    rgb = rgb.astype(np.int32)
    out = np.empty(len(rgb), dtype=np.int32)
    step = 65536
    for s in range(0, len(rgb), step):
        c = rgb[s:s + step, None, :]
        p = PALETTE[None, :, :]
        rmean = (c[..., 0] + p[..., 0]) // 2
        d = c - p
        dist = ((512 + rmean) * d[..., 0] ** 2 >> 8) + 4 * d[..., 1] ** 2 + ((767 - rmean) * d[..., 2] ** 2 >> 8)
        out[s:s + step] = dist.argmin(axis=1)
    return out


# --------------------------------------------------------------------------- check
def check_sheet(path, cell=CELL, scale=SCALE, max_colors=24, vfx=False):
    im = Image.open(path).convert("RGBA")
    a = np.array(im)
    h, w = a.shape[:2]
    issues, warns = [], []
    if h != cell or w % cell:
        issues.append(f"size {w}x{h} is not N x {cell}x{cell}")
    alpha = a[..., 3]
    partial = int(((alpha > 0) & (alpha < 255)).sum())
    if partial:
        issues.append(f"{partial} semi-transparent pixels (alpha must be 0 or 255)")
    opaque = alpha > 0
    rgb = a[..., :3][opaque]
    colors = {tuple(c) for c in np.unique(rgb, axis=0).tolist()} if len(rgb) else set()
    off = [c for c in colors if c not in PALETTE_SET]
    if off:
        code = (rgb[:, 0].astype(np.int64) << 16) | (rgb[:, 1].astype(np.int64) << 8) | rgb[:, 2]
        pal_code = (PALETTE[:, 0].astype(np.int64) << 16) | (PALETTE[:, 1] << 8) | PALETTE[:, 2]
        off_px = int((~np.isin(code, pal_code)).sum())
        (issues if len(off) > 2 else warns).append(
            f"{len(off)} off-palette colors ({off_px} px), e.g. " + ", ".join("#%02x%02x%02x" % c for c in off[:5]))
    if len(colors) > max_colors:
        issues.append(f"{len(colors)} colors in sheet (reference packs use 8-18)")
    # pixel grid: every scale x scale block aligned to the cell origin must be uniform
    if h % scale == 0 and w % scale == 0:
        blocks = a.reshape(h // scale, scale, w // scale, scale, 4)
        first = blocks[:, :1, :, :1, :]
        bad = int((blocks != first).any(axis=(1, 3, 4)).sum())
        if bad:
            issues.append(f"{bad} art-pixel blocks are not uniform {scale}x{scale} (mixed pixel grain / smoothing)")
    else:
        issues.append(f"size not divisible by pixel scale {scale}")
    # outline: opaque pixels touching transparency should be pure black
    pad = np.pad(opaque, 1)
    edge = opaque & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
    if not vfx and edge.any():
        black = (a[..., :3][edge] == 0).all(axis=1).mean()
        if black < 0.6:
            issues.append(f"only {black:.0%} of silhouette edge is #000000 outline")
        elif black < 0.85:
            warns.append(f"{black:.0%} of silhouette edge is #000000 (body should be fully outlined; "
                         "unoutlined edges are OK only on weapon tips/VFX)")
    frames = max(1, w // cell)
    for f in range(frames):
        fa = opaque[:, f * cell:(f + 1) * cell]
        if not fa.any():
            warns.append(f"frame {f}: empty")
            continue
        ys, xs = np.nonzero(fa)
        margin = cell - 1 - ys.max()
        if not vfx and f == 0 and margin < scale * 2:
            warns.append(f"frame {f}: bottom margin {margin}px < {scale * 2}px (new art keeps 2 art px; some paid originals use 0)")
        if xs.min() == 0 or xs.max() == cell - 1 or ys.min() == 0:
            issues.append(f"frame {f}: art touches the cell border (clipping risk)")
        if not vfx and f == 0 and margin > 40:
            warns.append(f"frame 0: bottom margin {margin}px (standard ~16px; OK for hovering/flying units)")
    status = "FAIL" if issues else ("WARN" if warns else "PASS")
    print(f"[{status}] {path}  ({frames} frames, {len(colors)} colors)")
    for m in issues:
        print("   x " + m)
    for m in warns:
        print("   ! " + m)
    return not issues


# ----------------------------------------------------------------------- normalize
def _remove_background(a, tol):
    """If the draft has no alpha, key out the flat background sampled from corners."""
    if (a[..., 3] < 255).any():
        return a
    corners = np.array([a[0, 0, :3], a[0, -1, :3], a[-1, 0, :3], a[-1, -1, :3]], dtype=np.int32)
    bg = np.median(corners, axis=0)
    dist = np.abs(a[..., :3].astype(np.int32) - bg).sum(axis=2)
    a = a.copy()
    a[dist <= tol, 3] = 0
    return a


def normalize(src, dst, frames, height, max_colors, outline, tol, native_out):
    a = np.array(Image.open(src).convert("RGBA"))
    a = _remove_background(a, tol)
    h, w = a.shape[:2]
    fw = w // frames
    cells = [a[:, i * fw:(i + 1) * fw] for i in range(frames)]
    # union bbox over all frames keeps motion (jumps, lunges) relative to each other
    mask = np.zeros((h, fw), bool)
    for c in cells:
        mask |= c[..., 3] >= 128
    if not mask.any():
        sys.exit("input has no opaque pixels")
    ys, xs = np.nonzero(mask)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    # target: the tallest content becomes `height` art px; same factor on every frame
    factor = (y1 - y0) / float(height)
    tw = max(1, int(round((x1 - x0) / factor)))
    th = height
    if tw > NATIVE - 2 or th > NATIVE - BOTTOM_MARGIN_ART - 1:
        sys.exit(f"native size {tw}x{th} does not fit the {NATIVE}x{NATIVE} cell; lower --height")
    natives = []
    for c in cells:
        crop = c[y0:y1, x0:x1]
        out = np.zeros((th, tw, 4), np.uint8)
        for ty in range(th):
            sy0, sy1 = int(ty * factor), max(int(ty * factor) + 1, int((ty + 1) * factor))
            for tx in range(tw):
                sx0, sx1 = int(tx * factor), max(int(tx * factor) + 1, int((tx + 1) * factor))
                block = crop[sy0:sy1, sx0:sx1].reshape(-1, 4)
                solid = block[block[:, 3] >= 128]
                if len(solid) * 2 < len(block):
                    continue
                idx = nearest_palette(solid[:, :3])
                out[ty, tx, :3] = PALETTE[np.bincount(idx).argmax()]
                out[ty, tx, 3] = 255
        natives.append(out)
    # restrict palette to the most used colors over the whole sheet (black always kept)
    stack = np.concatenate([n[n[..., 3] > 0][:, :3] for n in natives])
    idx = nearest_palette(stack)
    counts = np.bincount(idx, minlength=len(PALETTE))
    counts[0] = counts.max() + 1
    keep = np.argsort(-counts)[:max_colors]
    keep = keep[counts[keep] > 0]
    sub = PALETTE[keep]
    for n in natives:
        m = n[..., 3] > 0
        px = n[m][:, :3].astype(np.int32)
        d = ((px[:, None, :] - sub[None]) ** 2).sum(axis=2)
        n[..., :3][m] = sub[d.argmin(axis=1)]
        if outline:
            pad = np.pad(m, 1)
            edge = m & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
            n[edge, :3] = 0
    # place on 64x64 canvases: horizontally centred, 2 art px above the bottom
    ox = (NATIVE - tw) // 2
    oy = NATIVE - BOTTOM_MARGIN_ART - th
    sheet = np.zeros((NATIVE, NATIVE * frames, 4), np.uint8)
    for i, n in enumerate(natives):
        sheet[oy:oy + th, i * NATIVE + ox:i * NATIVE + ox + tw] = n
    img = Image.fromarray(sheet, "RGBA")
    os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
    if native_out:
        img.save(native_out)
    img.resize((sheet.shape[1] * SCALE, sheet.shape[0] * SCALE), Image.NEAREST).save(dst)
    print(f"wrote {dst} ({frames} frames, native {tw}x{th} art px, {len(sub)} colors)")
    check_sheet(dst)


def render(spec_path, dst, native_out):
    """Render a hand-authored text pixel spec into a style sheet.

    Spec format: `X=#rrggbb` legend lines ('.' is always transparent), frames
    separated by lines starting with `---`. All frames must share one size; they are
    placed horizontally centred with the 2 art px bottom margin (motion is kept
    because every frame uses the same origin). `#` starts a comment line.
    """
    legend, frames, cur = {".": None}, [], []
    for raw in open(spec_path, encoding="utf8").read().splitlines():
        line = raw.rstrip()
        if not line or line.startswith("#"):
            continue
        if line.startswith("---"):
            if cur:
                frames.append(cur)
            cur = []
        elif len(line) > 2 and line[1] == "=" and line[2] == "#" and not cur:
            legend[line[0]] = tuple(int(line[3 + i:5 + i], 16) for i in (0, 2, 4))
        else:
            cur.append(line)
    if cur:
        frames.append(cur)
    if not frames:
        sys.exit("spec has no frames")
    th = len(frames[0])
    tw = max(len(r) for f in frames for r in f)
    if any(len(f) != th for f in frames):
        sys.exit("all frames must have the same number of rows")
    if tw > NATIVE - 2 or th > NATIVE - BOTTOM_MARGIN_ART:
        sys.exit(f"frame {tw}x{th} does not fit the {NATIVE}px cell")
    off = [k for k, v in legend.items() if v is not None and v not in PALETTE_SET]
    if off:
        print("warning: off-palette legend colors: " + ", ".join(off))
    ox, oy = (NATIVE - tw) // 2, NATIVE - BOTTOM_MARGIN_ART - th
    sheet = np.zeros((NATIVE, NATIVE * len(frames), 4), np.uint8)
    for i, f in enumerate(frames):
        for y, row in enumerate(f):
            for x, ch in enumerate(row):
                if ch not in legend:
                    sys.exit(f"frame {i} row {y}: unknown symbol '{ch}'")
                if legend[ch] is not None:
                    sheet[oy + y, i * NATIVE + ox + x] = (*legend[ch], 255)
    img = Image.fromarray(sheet, "RGBA")
    os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
    if native_out:
        img.save(native_out)
    img.resize((sheet.shape[1] * SCALE, sheet.shape[0] * SCALE), Image.NEAREST).save(dst)
    print(f"wrote {dst} ({len(frames)} frames, {tw}x{th} art px)")
    check_sheet(dst)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sp = p.add_subparsers(dest="cmd", required=True)
    c = sp.add_parser("check")
    c.add_argument("paths", nargs="+")
    c.add_argument("--max-colors", type=int, default=24)
    c.add_argument("--scale", type=int, default=SCALE, help="screen px per art px (standard 8)")
    c.add_argument("--vfx", action="store_true", help="allow un-outlined light/energy VFX and centred placement")
    n = sp.add_parser("normalize")
    n.add_argument("src")
    n.add_argument("dst")
    n.add_argument("--frames", type=int, required=True, help="frames laid out horizontally in src")
    n.add_argument("--height", type=int, default=18, help="tallest content height in art px (normal unit 16-20)")
    n.add_argument("--max-colors", type=int, default=16)
    n.add_argument("--no-outline", action="store_true")
    n.add_argument("--bg-tolerance", type=int, default=30, help="corner-colour key tolerance for drafts without alpha")
    n.add_argument("--native-out", help="also save the 64px native sheet for hand editing")
    r = sp.add_parser("render")
    r.add_argument("spec")
    r.add_argument("dst")
    r.add_argument("--native-out")
    args = p.parse_args()
    if args.cmd == "render":
        render(args.spec, args.dst, args.native_out)
        return
    if args.cmd == "check":
        ok = all([check_sheet(x, scale=args.scale, max_colors=args.max_colors, vfx=args.vfx) for x in args.paths])
        sys.exit(0 if ok else 1)
    normalize(args.src, args.dst, args.frames, args.height, args.max_colors,
              not args.no_outline, args.bg_tolerance, args.native_out)


if __name__ == "__main__":
    main()
