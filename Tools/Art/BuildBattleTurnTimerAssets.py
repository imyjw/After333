#!/usr/bin/env python3
"""Builds the runtime assets for the Battle Scene turn timer (v9 user-confirmed):
  1. Assets/Project333/Resources/Project333/BattleScene/TurnTimerBorderMask.png (960x540 RGBA data mask)
  2. Assets/Project333/Resources/Project333/BattleScene/TurnTimerHourglassSheet.png (26 x 48x48 native ENDESGA 64 pixel hourglass in a 7x4 grid = 336x192)

Channels packed into TurnTimerBorderMask.png (linear space, matching BattleBackground.png 0..1 UV):
  R: seam_source (user-marked outermost carved stone groove modulated by real dark groove)
  G: blur(seam_source, 3.2)                    (tight inner crack glow)
  B: blur(seam_source, 13.0) * stone_relief    (medium light spilling across stone bevels)
  A: blur(seam_source, 30.0) * stone_relief    (wide atmospheric stone wash)
"""
import argparse
import os
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

REPO_ROOT = Path(__file__).resolve().parents[2]
BG_PATH = REPO_ROOT / "Assets/Project333/Resources/Project333/BattleScene/BattleBackground.png"
REF_MASK_PATH = REPO_ROOT / "Tools/Art/TurnTimerBorderSourceMask.png"
OUT_MASK_PATH = REPO_ROOT / "Assets/Project333/Resources/Project333/BattleScene/TurnTimerBorderMask.png"
OUT_HOURGLASS_PATH = REPO_ROOT / "Assets/Project333/Resources/Project333/BattleScene/TurnTimerHourglassSheet.png"

W, H = 1920, 1080
MASK_W, MASK_H = 960, 540


def blur_np(arr2d, radius):
    im = Image.fromarray((np.clip(arr2d, 0.0, 1.0) * 255.0).astype(np.uint8), "L")
    return np.array(im.filter(ImageFilter.GaussianBlur(radius=radius)), dtype=np.float32) / 255.0


def extract_reference_mask_from_blue_overlay(marked_path: Path):
    bg_clean = Image.open(BG_PATH).convert("RGB").resize((W, H), Image.BICUBIC)
    marked = Image.open(marked_path).convert("RGB").resize((W, H), Image.BICUBIC)
    m_arr = np.array(marked, dtype=np.float32)
    b_arr = np.array(bg_clean, dtype=np.float32)

    blue_score = m_arr[..., 2] - m_arr[..., 1]
    delta_b = m_arr[..., 2] - b_arr[..., 2]
    raw_blue = np.clip(np.minimum((blue_score - 55.0) / 80.0, (delta_b - 45.0) / 80.0), 0.0, 1.0)

    roi = np.zeros((H, W), dtype=np.float32)
    roi[250:840, 520:1400] = 1.0
    raw_blue *= roi

    ref_img = Image.fromarray((raw_blue * 255.0).astype(np.uint8), "L").resize((MASK_W, MASK_H), Image.BILINEAR)
    REF_MASK_PATH.parent.mkdir(parents=True, exist_ok=True)
    ref_img.save(REF_MASK_PATH)
    print(f"Saved reference mask: {REF_MASK_PATH} ({REF_MASK_PATH.stat().st_size // 1024} KB)")


def build_border_glow_mask():
    if not REF_MASK_PATH.exists():
        raise FileNotFoundError(f"Missing reference mask: {REF_MASK_PATH}. Pass --extract-from <marked_image> first.")

    bg_clean = Image.open(BG_PATH).convert("RGB").resize((W, H), Image.BICUBIC)
    raw_blue = np.array(
        Image.open(REF_MASK_PATH).convert("L").resize((W, H), Image.BILINEAR),
        dtype=np.float32,
    ) / 255.0

    ys, xs = np.where(raw_blue > 0.35)
    cx = float(xs.min() + xs.max()) * 0.5
    cy = float(ys.min() + ys.max()) * 0.5
    rx = float(xs.max() - xs.min()) * 0.5
    ry = float(ys.max() - ys.min()) * 0.5
    top_mask = (np.abs(xs - cx) < 16) & (ys < cy)
    top_x = float(xs[top_mask].mean())
    top_y = float(ys[top_mask].mean())
    print(
        f"UV geometry (bottom-left origin): "
        f"center=({cx/W:.5f}, {1.0 - cy/H:.5f}), "
        f"half=({rx/W:.5f}, {ry/H:.5f}), "
        f"topMount=({top_x/W:.5f}, {1.0 - top_y/H:.5f})"
    )

    seam_core = np.clip(blur_np(raw_blue, 1.6) * 1.25, 0.0, 1.0)
    bg_gray = np.array(bg_clean.convert("L"), dtype=np.float32) / 255.0
    bg_blur = blur_np(bg_gray, 5.0)
    real_dark_groove = np.clip((bg_blur - bg_gray) * 6.5 + 0.55, 0.40, 1.15)
    stone_relief = np.clip(0.55 + bg_gray * 0.90, 0.45, 1.15)
    seam_source = np.clip(seam_core * real_dark_groove, 0.0, 1.0)

    r_ch = seam_source
    g_ch = blur_np(seam_source, 3.2)
    b_ch = np.clip(blur_np(seam_source, 13.0) * stone_relief, 0.0, 1.0)
    a_ch = np.clip(blur_np(seam_source, 30.0) * stone_relief, 0.0, 1.0)

    rgba = np.stack([r_ch, g_ch, b_ch, a_ch], axis=-1)
    out_img = Image.fromarray((np.clip(rgba, 0.0, 1.0) * 255.0).astype(np.uint8), "RGBA")
    out_img = out_img.resize((MASK_W, MASK_H), Image.LANCZOS)
    OUT_MASK_PATH.parent.mkdir(parents=True, exist_ok=True)
    out_img.save(OUT_MASK_PATH)
    print(f"Saved border mask: {OUT_MASK_PATH} ({OUT_MASK_PATH.stat().st_size // 1024} KB)")


def hx(h, a=255):
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def build_hourglass_sheet():
    """
    Generates 26 frames (13 sand fill levels x 2 falling-grain phases) at 48x48 native pixels packed in a 7x4 grid (336x192).
    Frame index = fill_step * 2 + grain_phase, where fill_step=0 is full top bulb and fill_step=12 is empty top bulb.
    Strictly ENDESGA 64 palette + pure black outline, binary alpha (0 or 255).
    """
    P_OUTLINE   = (0, 0, 0, 255)
    P_GOLD_HI   = hx("ffeb57")
    P_GOLD_MID  = hx("ffc825")
    P_GOLD_BASE = hx("edab50")
    P_GOLD_SHAD = hx("bf6f4a")
    P_GOLD_DARK = hx("8a4836")
    P_BRONZE_DK = hx("5d2c28")
    P_GLASS_HI  = hx("ffffff")
    P_GLASS_RIM = hx("c7cfdd")
    P_GLASS_MID = hx("92a1b9")
    P_GLASS_SHD = hx("424c6e")
    P_GLASS_BG  = hx("1a1932")
    P_GLASS_BG2 = hx("0e071b")

    SAND = {
        "core": hx("f9e6cf"),
        "hi":   hx("ffeb57"),
        "mid":  hx("ffc825"),
        "base": hx("edab50"),
        "shad": hx("e07438"),
        "dark": hx("bf6f4a"),
    }

    half_w = {
        -12: 7, -11: 7, -10: 7, -9: 7, -8: 6, -7: 6, -6: 5, -5: 4, -4: 3, -3: 2, -2: 1, -1: 1,
          0: 0,
          1: 1,   2: 1,   3: 2,  4: 3,  5: 4,  6: 5,  7: 6,  8: 6,  9: 7, 10: 7, 11: 7, 12: 7,
    }

    native = 48
    cell = native          # 48x48 pure native pixel art (rendered crisp with FilterMode.Point)
    levels = 13            # top_rows = 12 down to 0
    phases = 2
    cols = 7
    rows = 4
    sheet = Image.new("RGBA", (cell * cols, cell * rows), (0, 0, 0, 0))

    cx, cy = 24, 24

    for step in range(levels):
        top_rows = 12 - step  # 12 -> 0
        bot_rows = step       # 0 -> 12
        for phase in range(phases):
            buf = np.zeros((native, native, 4), dtype=np.uint8)

            def put(x, y, col):
                if 0 <= x < native and 0 <= y < native:
                    buf[y, x] = col

            def hline(x0, x1, y, col):
                for x in range(x0, x1 + 1):
                    put(x, y, col)

            # 1. Curved glass body
            for dy in range(-12, 13):
                hw = half_w[dy]
                y = cy + dy
                put(cx - hw - 2, y, P_OUTLINE)
                put(cx + hw + 2, y, P_OUTLINE)
                put(cx - hw - 1, y, P_GLASS_RIM if dy <= 0 else P_GLASS_MID)
                put(cx + hw + 1, y, P_GLASS_SHD)
                for dx in range(-hw, hw + 1):
                    put(cx + dx, y, P_GLASS_BG if dx <= 0 else P_GLASS_BG2)

            # 2. Top sand
            if top_rows > 0:
                top_start = -top_rows
                for dy in range(top_start, 0):
                    hw = half_w[dy]
                    y = cy + dy
                    for dx in range(-hw, hw + 1):
                        if dy == top_start:
                            if dx == 0 and top_rows >= 3:
                                continue
                            col = SAND["hi"] if dx <= 0 else SAND["mid"]
                        elif dx <= -hw + 1:
                            col = SAND["hi"]
                        elif dx >= hw - 1:
                            col = SAND["dark"]
                        elif dx >= hw - 2:
                            col = SAND["shad"]
                        else:
                            col = SAND["mid"] if ((dx + dy) % 2 == 0) else SAND["base"]
                        put(cx + dx, y, col)

            # 3. Bottom sand pyramid
            pile_top = 13 - bot_rows
            if bot_rows > 0:
                for dy in range(pile_top, 13):
                    hw = half_w[dy]
                    cone_hw = min(hw, (dy - pile_top) + 1)
                    y = cy + dy
                    for dx in range(-cone_hw, cone_hw + 1):
                        if dy == pile_top or dx == -cone_hw:
                            col = SAND["hi"]
                        elif dx == cone_hw:
                            col = SAND["dark"]
                        elif dx > 1:
                            col = SAND["shad"]
                        else:
                            col = SAND["mid"] if ((dx + dy) % 2 == 0) else SAND["base"]
                        put(cx + dx, y, col)

            # 4. Falling sand stream through the neck (while top bulb still has sand)
            if top_rows > 0:
                for dy in range(0, min(13, pile_top + 1)):
                    y = cy + dy
                    if dy == 0:
                        put(cx, y, SAND["core"])
                    elif (dy - phase) % 2 == 0:
                        put(cx, y, SAND["core"] if dy <= 2 else SAND["hi"])
                    else:
                        put(cx, y, SAND["mid"])

            # 5. Glass specular highlights
            for dy in (-10, -9, -8, -7, 7, 8, 9):
                hw = half_w[dy]
                put(cx - hw + 1, cy + dy, P_GLASS_HI)
            put(cx - half_w[-6] + 1, cy - 6, P_GLASS_RIM)

            # 6. Ornate twin bronze/gold side pillars
            for side in (-1, 1):
                px = cx + side * 10
                for dy in range(-13, 14):
                    y = cy + dy
                    put(px - 1, y, P_OUTLINE)
                    put(px + 1, y, P_OUTLINE)
                    put(
                        px,
                        y,
                        (P_GOLD_MID if abs(dy) <= 1 else P_GOLD_BASE)
                        if side == -1
                        else (P_GOLD_BASE if abs(dy) <= 1 else P_GOLD_SHAD),
                    )
                put(px - 1, cy, P_GOLD_HI if side == -1 else P_GOLD_BASE)
                put(px + 1, cy, P_GOLD_SHAD if side == -1 else P_GOLD_DARK)
                put(px - 2, cy, P_OUTLINE)
                put(px + 2, cy, P_OUTLINE)

            # 7. Ornate top & bottom gold caps + finials
            for cap_dir in (-1, 1):
                y_col = cy + cap_dir * 13
                y_p1  = cy + cap_dir * 14
                y_p2  = cy + cap_dir * 15
                y_p3  = cy + cap_dir * 16
                y_out = cy + cap_dir * 17
                put(cx - 12, y_col, P_OUTLINE)
                put(cx + 12, y_col, P_OUTLINE)
                hline(cx - 11, cx + 11, y_col, P_BRONZE_DK)
                hline(cx - 9,  cx + 9,  y_col, P_GOLD_DARK)
                for yy in (y_p1, y_p2):
                    put(cx - 13, yy, P_OUTLINE)
                    put(cx + 13, yy, P_OUTLINE)
                hline(cx - 12, cx + 12, y_p1, P_GOLD_BASE)
                hline(cx - 11, cx - 3,  y_p1, P_GOLD_MID)
                hline(cx + 6,  cx + 12, y_p1, P_GOLD_SHAD)
                hline(cx - 12, cx + 12, y_p2, P_GOLD_MID if cap_dir == -1 else P_GOLD_SHAD)
                hline(cx - 10, cx - 2,  y_p2, P_GOLD_HI if cap_dir == -1 else P_GOLD_BASE)
                put(cx - 12, y_p2, P_GOLD_HI)
                put(cx + 12, y_p2, P_GOLD_DARK)
                put(cx - 12, y_p3, P_OUTLINE)
                put(cx + 12, y_p3, P_OUTLINE)
                hline(cx - 11, cx + 11, y_p3, P_GOLD_DARK if cap_dir == 1 else P_GOLD_BASE)
                hline(cx - 9,  cx - 2,  y_p3, P_GOLD_MID if cap_dir == 1 else P_GOLD_HI)
                hline(cx - 11, cx + 11, y_out, P_OUTLINE)
                y_f1 = cy + cap_dir * 17
                y_f2 = cy + cap_dir * 18
                y_f3 = cy + cap_dir * 19
                hline(cx - 3, cx + 3, y_f1, P_GOLD_BASE)
                put(cx - 4, y_f1, P_OUTLINE)
                put(cx + 4, y_f1, P_OUTLINE)
                hline(cx - 1, cx + 1, y_f2, P_GOLD_HI if cap_dir == -1 else P_GOLD_SHAD)
                put(cx - 2, y_f2, P_OUTLINE)
                put(cx + 2, y_f2, P_OUTLINE)
                put(cx, y_f3, P_OUTLINE)
                put(cx, y_p1, P_GOLD_HI)
                put(cx, y_p2, P_GOLD_SHAD)
                put(cx - 1, y_p1, P_GOLD_DARK)
                put(cx + 1, y_p1, P_GOLD_DARK)
                put(cx - 1, y_p2, P_BRONZE_DK)
                put(cx + 1, y_p2, P_BRONZE_DK)

            frame_img = Image.fromarray(buf, "RGBA")
            frame_idx = step * phases + phase
            col = frame_idx % cols
            row = frame_idx // cols
            sheet.paste(frame_img, (col * cell, row * cell))

    OUT_HOURGLASS_PATH.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(OUT_HOURGLASS_PATH)
    print(f"Saved hourglass sheet: {OUT_HOURGLASS_PATH} ({sheet.size}, {OUT_HOURGLASS_PATH.stat().st_size // 1024} KB)")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--extract-from", type=str, default=None)
    args = parser.parse_args()
    if args.extract_from:
        extract_reference_mask_from_blue_overlay(Path(args.extract_from))
    build_border_glow_mask()
    build_hourglass_sheet()


if __name__ == "__main__":
    main()
