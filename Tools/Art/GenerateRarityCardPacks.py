#!/usr/bin/env python3
"""Generate 5 bright, vibrant rarity-themed 3-cell foil booster pack atlases matching CardPackStates.png.

Reads Assets/Project333/Resources/Project333/UI/Shop/CardPackStates.png (2172x724,
3 square cells of 724x724: CardPackClosed, CardPackOpen, CardPackTornTop) and
produces 5 rarity atlases with identical geometry, baseline, crimp seals, and
jagged tear alignment:
  - CardPack_rarity_common_5.png     (Bright Silver-Gray foil + warm champagne-gold trim)
  - CardPack_rarity_uncommon_5.png   (Vibrant Emerald Green foil + warm gold trim)
  - CardPack_rarity_rare_5.png       (Bright Sapphire-Sky Blue foil + light gold-silver trim)
  - CardPack_rarity_unique_5.png     (Vivid Ruby-Crimson Red foil + radiant gold trim)
  - CardPack_rarity_legendary_5.png  (Radiant Sunlit Gold/Yellow foil + brilliant white-gold trim)

General pack (general_5) continues using the untouched CardPackStates.png.
Also writes a 6-pack visual contact sheet to TempBuild/CardPackArtPreview/all_6_packs_preview.png.
"""
import os
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SHOP_UI_DIR = os.path.join(ROOT, "Assets", "Project333", "Resources", "Project333", "UI", "Shop")
SOURCE_PATH = os.path.join(SHOP_UI_DIR, "CardPackStates.png")
PREVIEW_DIR = os.path.join(ROOT, "TempBuild", "CardPackArtPreview")
CELL = 724


def ramp_color(t, stops):
    """Interpolate RGB color along stops [(pos, (r,g,b)), ...]."""
    t = np.clip(t, 0.0, 1.0)
    out = np.zeros(t.shape + (3,), dtype=np.float32)
    for i in range(len(stops) - 1):
        p0, c0 = stops[i]
        p1, c1 = stops[i + 1]
        c0 = np.array(c0, dtype=np.float32) / 255.0
        c1 = np.array(c1, dtype=np.float32) / 255.0
        frac = np.clip((t - p0) / max(p1 - p0, 1e-6), 0.0, 1.0)
        mask = (t >= p0) & (t <= p1 if i == len(stops) - 2 else t < p1)
        out[mask] = c0 + (c1 - c0) * frac[mask, None]
    return out


# Note: CardPackStates.png navy body has measured luminance p10=0.047, p50=0.146, p75=0.218, p90=0.317.
# recolor_sheet maps that real body range onto t ~ [0.09 .. 0.56] (p50~0.29, p75~0.42) so the metallic foil
# matches the rich depth and contrast of the original General (Navy) pack without being either washed-out or crushed black.
THEMES = {
    # Common: sleek medium steel-gray foil body (balanced depth, NOT black-and-white and NOT overly bright) + champagne-gold trim
    "CardPack_rarity_common_5.png": {
        "label": "Common (Gray)",
        "body_stops": [
            (0.00, (32, 36, 44)),
            (0.22, (74, 80, 90)),
            (0.46, (112, 118, 128)),
            (0.74, (164, 170, 180)),
            (1.00, (232, 236, 244)),
        ],
        "trim_stops": [
            (0.00, (62, 48, 26)),
            (0.28, (148, 118, 62)),
            (0.62, (216, 186, 116)),
            (0.86, (246, 228, 172)),
            (1.00, (255, 248, 228)),
        ],
        "glow_tint": (222, 228, 238),
    },
    # Uncommon: rich emerald green foil + warm classic gold trim
    "CardPack_rarity_uncommon_5.png": {
        "label": "Uncommon (Green)",
        "body_stops": [
            (0.00, (8, 36, 22)),
            (0.22, (18, 84, 46)),
            (0.46, (36, 134, 72)),
            (0.74, (92, 188, 114)),
            (1.00, (218, 248, 222)),
        ],
        "trim_stops": [
            (0.00, (68, 46, 14)),
            (0.28, (162, 120, 36)),
            (0.62, (232, 192, 84)),
            (0.86, (252, 230, 152)),
            (1.00, (255, 250, 224)),
        ],
        "glow_tint": (144, 242, 174),
    },
    # Rare: rich sapphire royal blue foil (vivid and distinct from General dark navy) + warm gold trim
    "CardPack_rarity_rare_5.png": {
        "label": "Rare (Blue)",
        "body_stops": [
            (0.00, (10, 34, 88)),
            (0.22, (20, 76, 162)),
            (0.46, (42, 120, 212)),
            (0.74, (106, 178, 242)),
            (1.00, (226, 244, 255)),
        ],
        "trim_stops": [
            (0.00, (66, 50, 20)),
            (0.28, (160, 126, 54)),
            (0.62, (230, 198, 114)),
            (0.86, (250, 234, 176)),
            (1.00, (255, 250, 232)),
        ],
        "glow_tint": (136, 208, 252),
    },
    # Unique: rich ruby-crimson red foil + classic warm gold trim
    "CardPack_rarity_unique_5.png": {
        "label": "Unique (Red)",
        "body_stops": [
            (0.00, (54, 8, 16)),
            (0.22, (114, 18, 32)),
            (0.46, (176, 34, 46)),
            (0.74, (232, 90, 88)),
            (1.00, (252, 224, 218)),
        ],
        "trim_stops": [
            (0.00, (76, 44, 12)),
            (0.28, (176, 124, 34)),
            (0.62, (238, 196, 78)),
            (0.86, (252, 232, 150)),
            (1.00, (255, 250, 226)),
        ],
        "glow_tint": (248, 130, 120),
    },
    # Legendary: rich 24K royal gold foil + luminous ivory-gold trim for crisp emblem contrast
    "CardPack_rarity_legendary_5.png": {
        "label": "Legendary (Gold)",
        "body_stops": [
            (0.00, (68, 40, 6)),
            (0.22, (138, 90, 14)),
            (0.46, (198, 146, 28)),
            (0.74, (242, 198, 76)),
            (1.00, (255, 246, 202)),
        ],
        "trim_stops": [
            (0.00, (92, 60, 12)),
            (0.28, (194, 148, 46)),
            (0.62, (248, 222, 126)),
            (0.86, (255, 244, 196)),
            (1.00, (255, 254, 242)),
        ],
        "glow_tint": (255, 234, 138),
    },
}


def recolor_sheet(src_rgba, theme):
    arr = src_rgba.astype(np.float32) / 255.0
    rgb = arr[..., :3]
    alpha = arr[..., 3]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]

    # Perceptual luminance of original navy+gold booster pack
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    # Smooth warmth-based gold mask (R - B > 0 for all gold/ornamental trim, <= 0 for navy body) — eliminates cyan/green edge fringe!
    warmth = r - b
    gold_weight = np.clip((warmth - 0.015) / 0.14, 0.0, 1.0)
    # Also include golden pixels whose green-blue diff is warm even on very bright gold highlights
    bright_warm = np.clip(((r + g) * 0.5 - b - 0.02) / 0.12, 0.0, 1.0) * np.clip((lum - 0.35) / 0.25, 0.0, 1.0)
    gold_weight = np.maximum(gold_weight, bright_warm)

    # Balanced metallic foil tonal curve (p10~0.09, p50~0.29, p75~0.42, p90~0.56) matching General Navy depth
    body_t = np.clip((lum - 0.022) / 0.68, 0.0, 1.0)
    body_t = np.power(body_t, 0.72)
    body_rgb = ramp_color(body_t, theme["body_stops"])

    # Pure warm-gold luminance ramp on ornamental trim (eliminates olive/green anti-alias edge pixels completely!)
    trim_t = np.clip(np.power(np.clip(lum, 0.0, 1.0), 0.88) * 1.04, 0.0, 1.0)
    gold_rgb = ramp_color(trim_t, theme["trim_stops"])

    out_rgb = body_rgb * (1.0 - gold_weight[..., None]) + gold_rgb * gold_weight[..., None]

    # Tint the translucent inner opening glow in Cell 2 (x in [CELL, 2*CELL), y < 165, partial alpha)
    h_img, w_img = alpha.shape
    yy, xx = np.mgrid[0:h_img, 0:w_img]
    in_open_glow = (xx >= CELL) & (xx < 2 * CELL) & (yy >= 55) & (yy <= 165) & (alpha > 0.01) & (alpha < 0.92) & (lum > 0.45)
    glow_color = np.array(theme["glow_tint"], dtype=np.float32) / 255.0
    out_rgb[in_open_glow] = out_rgb[in_open_glow] * 0.25 + glow_color * 0.75

    # Keep ONLY true 1px black pixel-art silhouette outlines crisp dark neutral (lum < 0.032)
    outline_keep = np.clip((lum - 0.016) / 0.030, 0.0, 1.0)
    dark_neutral = np.repeat(lum[..., None] * 0.55, 3, axis=-1)
    out_rgb = out_rgb * outline_keep[..., None] + dark_neutral * (1.0 - outline_keep[..., None])

    # Zero RGB on fully transparent pixels for clean Unity filtering
    out_rgb[alpha < (1.0 / 255.0)] = 0.0

    out = np.zeros_like(src_rgba, dtype=np.uint8)
    out[..., :3] = np.clip(np.round(out_rgb * 255.0), 0, 255).astype(np.uint8)
    out[..., 3] = src_rgba[..., 3]
    return Image.fromarray(out, mode="RGBA")


def main():
    src_img = Image.open(SOURCE_PATH).convert("RGBA")
    assert src_img.size == (CELL * 3, CELL), f"Unexpected source size: {src_img.size}"
    src_rgba = np.array(src_img)

    os.makedirs(PREVIEW_DIR, exist_ok=True)
    preview_thumbs = [("General (Navy)", src_img.crop((230, 44, 600, 662)))]

    for filename, theme in THEMES.items():
        recolored = recolor_sheet(src_rgba, theme)
        dst_path = os.path.join(SHOP_UI_DIR, filename)
        recolored.save(dst_path, "PNG")
        print(f"Wrote {dst_path} ({recolored.size[0]}x{recolored.size[1]})")
        preview_thumbs.append((theme["label"], recolored.crop((230, 44, 600, 662))))

    # Build a 6-pack side-by-side contact sheet on a bright studio slate background for visual inspection
    thumb_w, thumb_h = 200, 334
    pad = 16
    sheet = Image.new("RGBA", ((thumb_w + pad) * len(preview_thumbs) + pad, thumb_h + 52), (38, 52, 82, 255))
    draw = ImageDraw.Draw(sheet)
    for idx, (label, pack_crop) in enumerate(preview_thumbs):
        resized = pack_crop.resize((thumb_w, thumb_h), Image.Resampling.LANCZOS)
        x = pad + idx * (thumb_w + pad)
        sheet.alpha_composite(resized, (x, 10))
        draw.text((x + 14, thumb_h + 20), label, fill=(242, 246, 255, 255))
    preview_path = os.path.join(PREVIEW_DIR, "all_6_packs_preview.png")
    sheet.save(preview_path, "PNG")
    print(f"Preview contact sheet: {preview_path}")


if __name__ == "__main__":
    main()
