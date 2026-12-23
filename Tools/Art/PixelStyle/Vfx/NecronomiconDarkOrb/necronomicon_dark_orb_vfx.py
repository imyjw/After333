#!/usr/bin/env python3
"""
Generates ENDESGA 64 8x8 pixel-art VFX sheets (binary alpha 0/255) for Necronomicon's
ranged Dark Energy Orb attack:
  - DarkOrbSheet.png   (4 frames x 512x512 = 2048x512): swirling void-purple & eldritch-green energy orb with dark comet tail
  - DarkBurstSheet.png (6 frames x 512x512 = 3072x512): abyssal dark-violet & cursed-green impact burst

Verified via:
  py -3 Tools/Art/PixelStyle/after333_pixel_style.py check --vfx <paths>
"""

from __future__ import annotations

import math
from pathlib import Path
from typing import Dict, List, Tuple

from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[5]
OUT_DIR = REPO_ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "Presentation" / "Necronomicon"
PREVIEW_DIR = Path("C:/Users/youndonghyeok/.gemini/antigravity/brain/9e08cd53-73e3-4a0b-9d52-c12bf920bec6/scratch")

GRID = 64
SCALE = 8
CELL = GRID * SCALE  # 512

# Strictly ENDESGA 64 palette colors matching Necronomicon's void-purple + eldritch-green theme:
PALETTE: Dict[str, Tuple[int, int, int, int]] = {
    "N": (0x0E, 0x07, 0x1B, 0xFF),  # deep void black-purple core (#0e071b)
    "P": (0x3B, 0x14, 0x43, 0xFF),  # deep abyssal purple (#3b1443)
    "D": (0x62, 0x24, 0x61, 0xFF),  # dark void violet (#622461)
    "U": (0x93, 0x38, 0x8F, 0xFF),  # rich eldritch violet (#93388f)
    "M": (0xCA, 0x52, 0xC9, 0xFF),  # blazing arcane violet (#ca52c9)
    "E": (0x33, 0x98, 0x4B, 0xFF),  # eldritch emerald green (#33984b)
    "G": (0x5A, 0xC5, 0x4F, 0xFF),  # cursed bright green (#5ac54f)
    "L": (0x99, 0xE6, 0x5F, 0xFF),  # luminous lime-green highlight (#99e65f)
    "W": (0xFF, 0xFF, 0xFF, 0xFF),  # crisp white spark core (#ffffff)
}


def make_grid() -> List[List[str]]:
    return [["." for _ in range(GRID)] for _ in range(GRID)]


def put(g: List[List[str]], x: int, y: int, key: str) -> None:
    if 2 <= x < GRID - 2 and 2 <= y < GRID - 2:
        g[y][x] = key


def grid_to_cell(g: List[List[str]]) -> Image.Image:
    im = Image.new("RGBA", (GRID, GRID), (0, 0, 0, 0))
    px = im.load()
    for y in range(GRID):
        for x in range(GRID):
            ch = g[y][x]
            if ch != ".":
                px[x, y] = PALETTE[ch]
    return im.resize((CELL, CELL), Image.NEAREST)


def build_orb_frame(idx: int) -> Image.Image:
    g = make_grid()
    cx, cy = 38.0, 32.0
    phase = idx * (math.pi * 0.5)

    # 1. Swirling dark-violet & eldritch-green comet tail trailing left (x = 12..36)
    for y in range(14, 51):
        for x in range(10, 42):
            if x < cx:
                dx = cx - x
                wave = math.sin(dx * 0.38 - phase) * (1.8 + dx * 0.06)
                dy = abs((y - cy) - wave)
                width = max(0.0, 7.2 - dx * 0.28)
                if dy < width:
                    t = dy / max(width, 0.1)
                    if dx > 16:
                        if ((x + y + idx) % 3) != 0:
                            put(g, x, y, "P" if t > 0.45 else "D")
                    elif t > 0.72:
                        put(g, x, y, "P")
                    elif t > 0.36:
                        put(g, x, y, "D")
                    else:
                        put(g, x, y, "M" if (dx + idx) % 4 != 0 else "G")

    # 2. Main spherical dark energy orb centered at (38, 32)
    radius = 10.6 + (0.5 if idx % 2 == 1 else 0.0)
    for y in range(16, 49):
        for x in range(22, 55):
            dx = x - cx
            dy = y - cy
            r = math.hypot(dx, dy)
            ang = math.atan2(dy, dx)
            swirl = math.sin(ang * 3.0 + phase - r * 0.35)
            if r <= radius + swirl * 0.9:
                if r < 4.8:
                    put(g, x, y, "N")
                elif r < 6.8:
                    put(g, x, y, "D" if swirl < 0.25 else "M")
                elif r < 8.8:
                    put(g, x, y, "M" if swirl > -0.15 else "G")
                else:
                    put(g, x, y, "P" if swirl < 0.35 else "E")

    # 3. Pulsing eldritch green inner eye/core glint inside the void sphere
    core_pts = [
        (38, 32, "W" if idx % 2 == 0 else "L"),
        (39, 32, "G"), (37, 32, "G"),
        (38, 31, "E"), (38, 33, "E"),
    ]
    for x, y, k in core_pts:
        put(g, x, y, k)

    # 4. Orbiting eldritch green & violet sparks
    for s in range(6):
        a = phase + s * (math.pi / 3.0)
        sx = int(round(cx + math.cos(a) * (13.0 + (s % 2) * 2.0) - 2.0))
        sy = int(round(cy + math.sin(a) * (11.5 + (s % 2) * 1.5)))
        put(g, sx, sy, "L" if s % 2 == 0 else "M")
        put(g, sx - 1, sy, "E" if s % 2 == 0 else "D")

    return grid_to_cell(g)


def build_burst_frame(idx: int) -> Image.Image:
    g = make_grid()
    cx, cy = 32.0, 32.0

    if idx == 0:
        # Sharp eldritch impact flash + compact void-purple core
        for y in range(12, 53):
            for x in range(12, 53):
                r = math.hypot(x - cx, y - cy)
                ang = math.atan2(y - cy, x - cx)
                spike = abs(math.cos(ang * 4.0)) * 5.0
                if r < 5.5:
                    put(g, x, y, "W")
                elif r < 9.0 + spike * 0.4:
                    put(g, x, y, "L" if r < 7.5 else "G")
                elif r < 13.5 + spike:
                    put(g, x, y, "M" if r < 12.0 else "D")
    elif idx == 1:
        # Expanding dark-violet & eldritch-green shockwave with jagged rays
        for y in range(6, 59):
            for x in range(6, 59):
                r = math.hypot(x - cx, y - cy)
                ang = math.atan2(y - cy, x - cx)
                rays = math.sin(ang * 6.0 + 0.4) * 3.8 + math.cos(ang * 3.0) * 1.8
                if r < 6.2:
                    put(g, x, y, "N")
                elif r < 10.5:
                    put(g, x, y, "G" if r < 8.5 else "L")
                elif r < 16.5 + rays:
                    put(g, x, y, "M" if r < 14.0 + rays * 0.5 else "D")
                elif r < 19.5 + rays:
                    put(g, x, y, "P")
    elif idx == 2:
        # Full swirling abyssal ring + bright cursed green lightning arcs
        for y in range(4, 61):
            for x in range(4, 61):
                r = math.hypot(x - cx, y - cy)
                ang = math.atan2(y - cy, x - cx)
                wobble = math.sin(ang * 5.0 + 1.1) * 2.5
                if 7.5 <= r <= 12.0 + wobble * 0.4:
                    put(g, x, y, "N" if r < 9.5 else "P")
                elif 12.0 + wobble * 0.4 < r <= 18.0 + wobble:
                    put(g, x, y, "D" if r < 15.0 else "M")
                elif 18.0 + wobble < r <= 22.0 + wobble:
                    put(g, x, y, "G" if (int(ang * 4) + int(r)) % 2 == 0 else "P")
        for s in range(8):
            a = s * (math.pi / 4.0) + 0.25
            for d in range(10, 24, 3):
                put(g, int(round(cx + math.cos(a) * d)), int(round(cy + math.sin(a) * d)), "L" if d < 18 else "G")
    elif idx == 3:
        # Breaking dark smoke ring + scattering eldritch embers
        for y in range(4, 61):
            for x in range(4, 61):
                r = math.hypot(x - cx, y - cy)
                ang = math.atan2(y - cy, x - cx)
                gap = math.sin(ang * 6.0 + 0.8)
                if gap > -0.15 and 14.5 <= r <= 22.5 + gap * 2.5:
                    if r < 17.5:
                        put(g, x, y, "P")
                    elif r < 20.5:
                        put(g, x, y, "D")
                    else:
                        put(g, x, y, "M" if gap > 0.45 else "E")
        for s in range(10):
            a = s * (math.pi / 5.0) + 0.15
            sx = int(round(cx + math.cos(a) * (23.0 + (s % 2) * 3.0)))
            sy = int(round(cy + math.sin(a) * (23.0 + (s % 2) * 3.0)))
            put(g, sx, sy, "L" if s % 2 == 0 else "M")
    elif idx == 4:
        # Fragmented void puffs & green sparks
        for s in range(8):
            a = s * (math.pi / 4.0) + 0.35
            r0 = 20.0 + (s % 2) * 3.5
            px0 = int(round(cx + math.cos(a) * r0))
            py0 = int(round(cy + math.sin(a) * r0))
            for dy in range(-2, 3):
                for dx in range(-2, 3):
                    if abs(dx) + abs(dy) <= 2:
                        put(g, px0 + dx, py0 + dy, "P" if abs(dx) + abs(dy) == 2 else ("D" if s % 2 == 0 else "E"))
            put(g, px0, py0, "M" if s % 2 == 0 else "G")
    else:
        # Final fading dark-purple & green wisps
        for s in range(6):
            a = s * (math.pi / 3.0) + 0.6
            r0 = 23.0 + (s % 2) * 2.0
            px0 = int(round(cx + math.cos(a) * r0))
            py0 = int(round(cy + math.sin(a) * r0))
            put(g, px0, py0, "P" if s % 2 == 0 else "E")
            put(g, px0 + 1, py0, "D" if s % 2 == 0 else "G")

    return grid_to_cell(g)


def pack(frames: List[Image.Image]) -> Image.Image:
    out = Image.new("RGBA", (CELL * len(frames), CELL), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        out.alpha_composite(fr, (i * CELL, 0))
    return out


def main() -> int:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)

    orb_frames = [build_orb_frame(i) for i in range(4)]
    burst_frames = [build_burst_frame(i) for i in range(6)]

    orb_sheet = pack(orb_frames)
    burst_sheet = pack(burst_frames)

    orb_path = OUT_DIR / "DarkOrbSheet.png"
    burst_path = OUT_DIR / "DarkBurstSheet.png"
    orb_sheet.save(orb_path)
    burst_sheet.save(burst_path)

    # Save dark-background preview contact sheet for visual verification
    thumb = 160
    pad = 8
    canvas = Image.new("RGBA", (6 * (thumb + pad) + pad, 2 * (thumb + pad) + pad), (20, 22, 32, 255))
    for ri, frames in enumerate((orb_frames, burst_frames)):
        for ci, fr in enumerate(frames):
            x = pad + ci * (thumb + pad)
            y = pad + ri * (thumb + pad)
            bg = Image.new("RGBA", (thumb, thumb), (34, 38, 54, 255))
            canvas.paste(bg, (x, y))
            canvas.alpha_composite(fr.resize((thumb, thumb), Image.NEAREST), (x, y))
    preview_path = PREVIEW_DIR / "necronomicon_dark_orb_vfx_preview.png"
    canvas.save(preview_path)
    print(f"Saved: {orb_path} ({orb_sheet.size})")
    print(f"Saved: {burst_path} ({burst_sheet.size})")
    print(f"Saved preview: {preview_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
