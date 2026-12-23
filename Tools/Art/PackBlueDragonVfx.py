#!/usr/bin/env python3
"""
Extract clean transparent RGBA from pure-black-background generated VFX sheets
and pack exact Unity-ready BlueDragon VFX atlases:
  1) WaterAtlas.png (1448x1086, 4x3 grid of 362x362: 4 projectiles + 8 splashes)
  2) BlueDragonIceBreathVfx.png (5376x224, 6x1 horizontal strip of 896x224)
"""
import os
from PIL import Image


def black_to_transparent(im: Image.Image, floor: int = 12, solid_at: int = 150) -> Image.Image:
    """Convert pure-black-background glowing VFX to clean un-premultiplied transparent RGBA."""
    rgb = im.convert("RGB")
    w, h = rgb.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    src = rgb.load()
    dst = out.load()

    span = float(max(1, solid_at - floor))
    for y in range(h):
        for x in range(w):
            r, g, b = src[x, y]
            mx = max(r, g, b)
            if mx <= floor:
                continue
            # Smooth alpha ramp from floor..solid_at -> 0..1
            t = (mx - floor) / span
            if t > 1.0:
                t = 1.0
            # Slight gamma curve keeps core crisp and outer glow silky without dark halo
            alpha_f = t ** 0.85
            a = int(round(alpha_f * 255))
            if a <= 0:
                continue
            # Un-premultiply color gently so translucent glow keeps vivid azure/cyan hue
            inv = 1.0 / max(alpha_f, 0.22)
            nr = min(255, int(round(r * inv)))
            ng = min(255, int(round(g * inv)))
            nb = min(255, int(round(b * inv)))
            # Suppress any JPEG chroma artifact specks (warm/magenta dots) inside icy-blue VFX
            if nr > nb:
                nr = min(nr, ng, nb)
            if ng > nb + 24:
                ng = min(255, nb + 24)
            dst[x, y] = (nr, ng, nb, a)
    return out


def crop_tight(im: Image.Image, alpha_thresh: int = 18):
    px = im.load()
    w, h = im.size
    x0, y0, x1, y1 = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] >= alpha_thresh:
                if x < x0: x0 = x
                if y < y0: y0 = y
                if x > x1: x1 = x
                if y > y1: y1 = y
    if x1 < 0:
        return None, None
    return im.crop((x0, y0, x1 + 1, y1 + 1)), (x0, y0, x1 + 1, y1 + 1)


def pack_water_atlas(src_path: str, out_path: str):
    raw = Image.open(src_path)
    rgba = black_to_transparent(raw, floor=14, solid_at=145)
    w, h = rgba.size
    cw, ch = w / 4.0, h / 3.0

    # Target atlas: 1448x1086 -> 362x362 per cell
    cell = 362
    atlas = Image.new("RGBA", (cell * 4, cell * 3), (0, 0, 0, 0))

    # Row 0: 4 projectiles (pivot at (0.88, 0.5) -> front head near x = 0.92 * cell, centered Y)
    proj_crops = []
    for col in range(4):
        sub = rgba.crop((int(round(col * cw)), 0, int(round((col + 1) * cw)), int(round(ch))))
        tight, _ = crop_tight(sub)
        proj_crops.append(tight)

    max_pw = max(c.width for c in proj_crops)
    max_ph = max(c.height for c in proj_crops)
    proj_scale = min((cell * 0.88) / max_pw, (cell * 0.72) / max_ph)

    for col, c in enumerate(proj_crops):
        nw = max(1, int(round(c.width * proj_scale)))
        nh = max(1, int(round(c.height * proj_scale)))
        resized = c.resize((nw, nh), Image.Resampling.LANCZOS)
        # Align right front edge consistently near x = 340 (94% of 362) so pivot (0.88, 0.5) sits right inside the glowing head
        dx = col * cell + int(round(cell * 0.94 - nw))
        dy = (cell - nh) // 2
        atlas.alpha_composite(resized, (max(col * cell + 4, dx), max(4, dy)))

    # Rows 1-2: 8 impact splash frames with uniform scale and common ground ripple baseline
    splash_cells = []
    for row in (1, 2):
        for col in range(4):
            y0 = int(round(row * ch))
            y1 = int(round((row + 1) * ch))
            x0 = int(round(col * cw))
            x1 = int(round((col + 1) * cw))
            sub = rgba.crop((x0, y0, x1, y1))
            tight, bbox = crop_tight(sub)
            splash_cells.append((row, col, tight, bbox, x1 - x0, y1 - y0))

    max_sw = max(item[2].width for item in splash_cells)
    max_sh = max(item[2].height for item in splash_cells)
    splash_scale = min((cell * 0.88) / max_sw, (cell * 0.84) / max_sh)

    # Common ground baseline inside cell: y = 84% of cell height (304px)
    baseline_y = int(round(cell * 0.84))
    for row, col, c, _, _, _ in splash_cells:
        nw = max(1, int(round(c.width * splash_scale)))
        nh = max(1, int(round(c.height * splash_scale)))
        resized = c.resize((nw, nh), Image.Resampling.LANCZOS)
        dx = col * cell + (cell - nw) // 2
        dy = row * cell + baseline_y - nh
        dy = max(row * cell + 6, min((row + 1) * cell - nh - 6, dy))
        atlas.alpha_composite(resized, (dx, dy))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    atlas.save(out_path, "PNG")
    print(f"Packed WaterAtlas -> {out_path} ({atlas.size})")
    return atlas


def pack_ice_breath(part1_path: str, part2_path: str, out_path: str):
    p1 = black_to_transparent(Image.open(part1_path), floor=12, solid_at=140)
    p2 = black_to_transparent(Image.open(part2_path), floor=12, solid_at=140)

    # Extract 3 horizontal rows from each sheet
    raw_rows = []
    for sheet in (p1, p2):
        w, h = sheet.size
        rh = h / 3.0
        for r in range(3):
            sub = sheet.crop((0, int(round(r * rh)), w, int(round((r + 1) * rh))))
            tight, bbox = crop_tight(sub, alpha_thresh=14)
            raw_rows.append((tight, bbox, w, int(round(rh))))

    # Target: 6 frames of 896x224 -> 5376x224
    fw, fh = 896, 224
    sheet_out = Image.new("RGBA", (fw * 6, fh), (0, 0, 0, 0))

    # Inlet = 3/112 * 896 = 24px; usable width = 896 - 24 - 16 = 856px
    inlet_x = 24
    max_usable_w = fw - inlet_x - 16
    max_usable_h = fh - 16  # 8px top/bottom safety margin

    # Reference full width from Frame 2 (bottom row of Part 1, ~95% full span)
    ref_sheet_w = raw_rows[2][2]
    ref_crop_w = raw_rows[2][0].width
    # Also compute Part 2's scale so Frame 3 matches Frame 2's full width seamlessly
    p2_ref_w = raw_rows[3][0].width

    for i, (crop, bbox, sw, sh) in enumerate(raw_rows):
        # Preserve each sheet's natural relative length (F0 ~45%, F1 ~75%, F2 ~95%, F3 ~95%, F4 ~85%, F5 ~80%)
        if i < 3:
            scale_x = max_usable_w / float(ref_crop_w)
        else:
            scale_x = max_usable_w / float(p2_ref_w)

        # Cap vertical height so nothing ever clips top/bottom of 224px
        scale_y = min(scale_x, max_usable_h / float(crop.height))
        # Use uniform scale (scale_y) if height is tighter, or gentle aspect fit so full reach stays intact
        nw = max(1, min(max_usable_w, int(round(crop.width * scale_x))))
        nh = max(1, min(max_usable_h, int(round(crop.height * scale_y))))
        resized = crop.resize((nw, nh), Image.Resampling.BILINEAR)

        # Frames 0..3 start strictly at inlet_x (mouth); frames 4..5 drift slightly forward as breath dissipates
        x_in = inlet_x if i <= 3 else (inlet_x + (36 if i == 4 else 64))
        x_in = min(x_in, fw - nw - 8)
        y_in = (fh - nh) // 2
        sheet_out.alpha_composite(resized, (i * fw + x_in, y_in))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    sheet_out.save(out_path, "PNG")
    print(f"Packed BlueDragonIceBreathVfx -> {out_path} ({sheet_out.size})")
    return sheet_out


def main():
    brain = r"C:\Users\youndonghyeok\.gemini\antigravity\brain\9e08cd53-73e3-4a0b-9d52-c12bf920bec6"
    out_dir = r"TempBuild\BlueDragonVfx"
    pack_water_atlas(
        os.path.join(brain, "blue_dragon_water_ice_vfx_sheet_1797783258201.jpg"),
        os.path.join(out_dir, "WaterAtlas.png"),
    )
    pack_ice_breath(
        os.path.join(brain, "ice_breath_frames_1_2_3_1797783263520.jpg"),
        os.path.join(brain, "blue_dragon_ice_breath_frames_4_5_6_1797783261118.jpg"),
        os.path.join(out_dir, "BlueDragonIceBreathVfx.png"),
    )


if __name__ == "__main__":
    main()
