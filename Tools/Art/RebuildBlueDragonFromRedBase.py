#!/usr/bin/env python3
"""
Rebuild BlueDragon Idle (4f), Attack (6f), and Death (7f) sprite sheets
from the clean RedDragon 512x512 base sheets using region-aware color mapping
matching CardArtwork/BlueDragon.png (azure scales, cool silver belly/wings/horns,
magenta eyes, and icy-cyan water/ice breath).
"""
import argparse
import colorsys
import os
from PIL import Image


# Per-frame eye ROIs (x0, y0, x1, y1) inside each 512x512 cell of RedDragon sheets.
EYE_ROIS = {
    "Idle": {
        0: (336, 265, 390, 292),
        1: (336, 256, 388, 285),
        2: (345, 259, 396, 287),
        3: (335, 267, 390, 291),
    },
    "Attack": {
        0: (376, 347, 428, 370),
        1: (332, 225, 362, 248),
        2: (363, 261, 390, 283),
        3: (426, 283, 456, 303),
        4: (405, 308, 444, 328),
        5: (341, 271, 394, 296),
    },
    "Death": {
        0: (346, 242, 395, 266),
        1: (370, 304, 416, 325),
        2: (392, 376, 415, 397),
    },
}

# Per-frame mouth fire -> icy-cyan breath ROIs on RedDragon/Attack.png.
MOUTH_ROIS = {
    "Attack": {
        2: (362, 288, 415, 340),
        3: (420, 304, 476, 346),
        4: (416, 327, 464, 360),
    },
}


def clamp01(v: float) -> float:
    return 0.0 if v < 0.0 else (1.0 if v > 1.0 else v)


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge1 == edge0:
        return 1.0 if x >= edge1 else 0.0
    t = clamp01((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def in_roi(x: int, y: int, roi) -> bool:
    if roi is None:
        return False
    return roi[0] <= x <= roi[2] and roi[1] <= y <= roi[3]


def recolor_pixel(r: int, g: int, b: int, a: int, x: int, y: int, eye_roi, mouth_roi, is_white_dissolve: bool):
    if a < 20:
        return (0, 0, 0, 0)
    out_a = 255 if a >= 235 else a

    if is_white_dissolve:
        # Clean white dissolve silhouette (Death frames 5-6)
        lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
        if lum > 0.72:
            return (245, 252, 255, out_a)
        return (220, 238, 255, out_a)

    h, s, v = colorsys.rgb_to_hsv(r / 255.0, g / 255.0, b / 255.0)
    hd = h * 360.0

    # 1. Eye region: warm yellow/gold/orange -> glowing magenta-purple
    if in_roi(x, y, eye_roi):
        if 22.0 <= hd <= 88.0 and s >= 0.28 and v >= 0.32:
            # Bright inner eye -> vivid pink-magenta; darker rim -> rich purple
            new_h = (306.0 - 10.0 * (1.0 - v)) / 360.0
            new_s = clamp01(s * 0.92 if v > 0.85 else max(s, 0.75))
            new_v = clamp01(v * 1.04)
            nr, ng, nb = colorsys.hsv_to_rgb(new_h, new_s, new_v)
            return (int(round(nr * 255)), int(round(ng * 255)), int(round(nb * 255)), out_a)

    # 2. Mouth fire region on Attack frames 2-4: fire -> icy cyan/white water-ice breath
    if in_roi(x, y, mouth_roi):
        # Fire core (bright white-yellow) or flame (orange-yellow)
        if (12.0 <= hd <= 80.0 and s >= 0.25 and v >= 0.45) or (v >= 0.82 and s < 0.30):
            # Brighter core -> near-white ice; outer flame -> vibrant cyan-blue
            new_h = (190.0 + 12.0 * (1.0 - v)) / 360.0
            new_s = clamp01(s * (0.35 if v > 0.92 else 0.78))
            new_v = clamp01(v * 1.05)
            nr, ng, nb = colorsys.hsv_to_rgb(new_h, new_s, new_v)
            return (int(round(nr * 255)), int(round(ng * 255)), int(round(nb * 255)), out_a)

    # 3. Body/scales (crimson/red/burgundy) vs warm belly/wing-membrane/horns/claws (tan/peach/ivory)
    # Compute smooth "redness" weight:
    # RedDragon scales live around H in [280..360] U [0..14] with high S.
    # Belly/wings/horns live around H in [15..60] with lower S or warmer hue.
    if hd >= 270.0 or hd <= 10.0:
        hue_red_w = 1.0
    elif hd < 22.0:
        hue_red_w = 1.0 - smoothstep(10.0, 22.0, hd)
    else:
        hue_red_w = 0.0

    # Also low-saturation pixels (white/ivory claws, teeth, highlights) stay cool silver-white
    sat_red_w = smoothstep(0.22, 0.48, s)
    # Warm peach wing membrane has H ~ 18-35, mid S, high V -> hue_red_w is already ~0
    # Warm brown belly has H ~ 14-28, mid S ~ 0.35-0.55 -> blend cleanly
    red_w = hue_red_w * sat_red_w

    # Target A: Azure/Royal Blue scales (smooth value-dependent hue, no neon blotches)
    # Dark shadows -> deep royal navy (223 deg), mid -> cobalt azure (209 deg), bright -> crisp cerulean (200 deg)
    blue_h = (224.0 - 24.0 * clamp01(v)) / 360.0
    # Keep saturation rich in dark/mid, slightly softer in top highlights so thighs/shoulders look sleek not blotchy
    blue_s = clamp01(s * (0.96 - 0.14 * smoothstep(0.70, 0.98, v)))
    # Slightly lift dark navy shadows so silhouette details stay readable on dark battle boards
    blue_v = clamp01(v * 0.98 + 0.02 * (1.0 - v) if v > 0.12 else v)
    br, bg, bb = colorsys.hsv_to_rgb(blue_h, blue_s, blue_v)

    # Target B: Cool icy-silver for wing membranes, belly plates, horns, claws, tail-tip
    silver_h = 215.0 / 360.0
    silver_s = clamp01(min(s * 0.36, 0.22))
    # Preserve original brightness closely; lift bright ivory wing membrane slightly for icy crispness
    silver_v = clamp01(v * 1.02 if v > 0.70 else v * 0.96)
    sr, sg, sb = colorsys.hsv_to_rgb(silver_h, silver_s, silver_v)

    fr = br * red_w + sr * (1.0 - red_w)
    fg = bg * red_w + sg * (1.0 - red_w)
    fb = bb * red_w + sb * (1.0 - red_w)

    return (
        int(round(clamp01(fr) * 255)),
        int(round(clamp01(fg) * 255)),
        int(round(clamp01(fb) * 255)),
        out_a,
    )


def process_sheet(motion_name: str, src_path: str, dst_path: str):
    src = Image.open(src_path).convert("RGBA")
    w, h = src.size
    assert h == 512 and w % 512 == 0, f"Unexpected size {w}x{h} for {src_path}"
    frames = w // 512
    dst = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    src_px = src.load()
    dst_px = dst.load()

    eye_map = EYE_ROIS.get(motion_name, {})
    mouth_map = MOUTH_ROIS.get(motion_name, {})

    for f in range(frames):
        x_off = f * 512
        eye_roi = eye_map.get(f)
        mouth_roi = mouth_map.get(f)
        is_white_dissolve = (motion_name == "Death" and f >= 5)
        for y in range(512):
            for x in range(512):
                r, g, b, a = src_px[x_off + x, y]
                if a == 0:
                    continue
                dst_px[x_off + x, y] = recolor_pixel(
                    r, g, b, a, x, y, eye_roi, mouth_roi, is_white_dissolve
                )

    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    dst.save(dst_path, "PNG")
    print(f"Generated {dst_path} ({w}x{h}, {frames} frames)")
    return dst


def build_comparison_sheet(out_dir: str, generated: dict):
    # Create a dark-background inspection sheet showing:
    # Row 0: New Idle (4f)
    # Row 1: New Attack (6f)
    # Row 2: New Death (7f)
    # Plus a close-up of Attack frames 1, 2, 3, 4 heads to verify eyes + icy breath!
    bg_color = (26, 30, 42, 255)
    for name, img in generated.items():
        comp = Image.new("RGBA", img.size, bg_color)
        comp.alpha_composite(img)
        comp.save(os.path.join(out_dir, f"Preview_{name}.png"))

    # Zoomed head/mouth inspection of Attack frames 0..5 (each 220x220 crop)
    atk = generated["Attack"]
    strip = Image.new("RGBA", (220 * 6, 220), bg_color)
    head_centers = [
        (375, 360),
        (345, 260),
        (380, 295),
        (430, 315),
        (420, 330),
        (365, 290),
    ]
    for f, (cx, cy) in enumerate(head_centers):
        x0 = max(0, min(512 - 220, cx - 110))
        y0 = max(0, min(512 - 220, cy - 110))
        crop = atk.crop((f * 512 + x0, y0, f * 512 + x0 + 220, y0 + 220))
        strip.alpha_composite(crop, (f * 220, 0))
    strip.save(os.path.join(out_dir, "Preview_Attack_Heads.png"))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--src-dir", default="Assets/Unit/RedDragon")
    parser.add_argument("--out-dir", default="TempBuild/BlueDragonRemake")
    args = parser.parse_args()

    generated = {}
    for motion in ("Idle", "Attack", "Death"):
        src_path = os.path.join(args.src_dir, f"{motion}.png")
        dst_path = os.path.join(args.out_dir, f"{motion}.png")
        generated[motion] = process_sheet(motion, src_path, dst_path)

    build_comparison_sheet(args.out_dir, generated)


if __name__ == "__main__":
    main()
