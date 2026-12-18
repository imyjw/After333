#!/usr/bin/env python3
"""
Extract clean 256x256 transparent RGBA Start Menu icon pairs (Normal + Pressed)
from the user's 7 white-background pixel-art 2-panel (Left=Normal, Right=Pressed) images
(AG-20261214-03).

Features:
- Exterior BFS white-background removal + un-premultiplied glow matting:
  recovers warm golden & cyan outer glow rays with smooth alpha and zero white halo,
  while keeping enclosed white interior details (shop awning stripes, sword shine,
  ticket cream, stardust core) 100% opaque.
- Pairwise solid-core alignment so Normal and Pressed sprites stay rock-solid in place
  when clicked/held.
- Preserves existing Unity .meta GUIDs when overwriting existing icon PNGs.
"""

import collections
import os
import uuid
import numpy as np
from PIL import Image


UPLOAD_DIR = r"C:\Users\youndonghyeok\.gemini\antigravity\brain\9e08cd53-73e3-4a0b-9d52-c12bf920bec6\.user_uploaded"
OUT_DIR = r"C:\Project_333\Assets\Project333\Resources\Project333\StartScene\Icons"
PREVIEW_PATH = r"C:\Users\youndonghyeok\.gemini\antigravity\brain\9e08cd53-73e3-4a0b-9d52-c12bf920bec6\scratch\start_icons_preview.png"

TARGET_SIZE = 256

# (source_filename, list of target base names)
# Note: CardPack image is shared by both CardPacksButton and DailyDungeon(CardPack).
USER_ICON_SOURCES = [
    ("media_1797230183618_4223e69f.jpg", ["StartIcon_StartGame"]),
    ("media_1797230183631_eabb87a8.jpg", ["StartIcon_DailyGold"]),
    ("media_1797230183583_42cbe27f.jpg", ["StartIcon_DailyStardust"]),
    ("media_1797230183571_6be2ee75.jpg", ["StartIcon_CardPacks", "StartIcon_DailyCardPack"]),
    ("media_1797230183528_16a431af.jpg", ["StartIcon_DailyTicket"]),
    ("media_1797230183603_ef3159f6.jpg", ["StartIcon_Shop"]),
    ("media_1797230183555_ecfc851c.jpg", ["StartIcon_OwnedCards"]),
]


def extract_white_bg_rgba(img_rgb: np.ndarray, remove_inner_white_holes: bool = False) -> np.ndarray:
    """
    Remove pure white (#FFFFFF) background and un-premultiply soft outer glow rays
    against white without touching enclosed white/cream highlights inside dark outlines.
    """
    h, w, _ = img_rgb.shape
    rgb = img_rgb.astype(np.float32) / 255.0
    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]

    min_c = np.minimum(np.minimum(r, g), b)
    max_c = np.maximum(np.maximum(r, g), b)
    sat = max_c - min_c
    luma = 0.299 * r + 0.587 * g + 0.114 * b

    # 1) Exterior BFS through white background + soft outer glow haze (warm gold/cyan halo over white).
    # Solid outlines have low max_c (<0.55) and solid bright pixels like opaque gold sparkles have low min_c (<0.48),
    # so BFS stops cleanly at solid outlines and solid pixel-art sparkles!
    is_ext_candidate = ((min_c > 0.86) & (sat < 0.14)) | ((max_c > 0.92) & (min_c > 0.58))
    visited = np.zeros((h, w), dtype=bool)
    q = collections.deque()

    for x in range(w):
        for y in (0, h - 1):
            if is_ext_candidate[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if is_ext_candidate[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))

    while q:
        cy, cx = q.popleft()
        if cy > 0 and not visited[cy - 1, cx] and is_ext_candidate[cy - 1, cx]:
            visited[cy - 1, cx] = True
            q.append((cy - 1, cx))
        if cy + 1 < h and not visited[cy + 1, cx] and is_ext_candidate[cy + 1, cx]:
            visited[cy + 1, cx] = True
            q.append((cy + 1, cx))
        if cx > 0 and not visited[cy, cx - 1] and is_ext_candidate[cy, cx - 1]:
            visited[cy, cx - 1] = True
            q.append((cy, cx - 1))
        if cx + 1 < w and not visited[cy, cx + 1] and is_ext_candidate[cy, cx + 1]:
            visited[cy, cx + 1] = True
            q.append((cy, cx + 1))

    # Optional: catch enclosed pure-white background holes (like between shop pillars/counter or sword hilts)
    if remove_inner_white_holes:
        pure_hole = (min_c > 0.965) & (sat < 0.03) & (~visited)
        hq = collections.deque()
        ys, xs = np.where(pure_hole)
        for y, x in zip(ys, xs):
            visited[y, x] = True
            hq.append((int(y), int(x)))
        while hq:
            cy, cx = hq.popleft()
            for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and (min_c[ny, nx] > 0.88) and (sat[ny, nx] < 0.12):
                    visited[ny, nx] = True
                    hq.append((ny, nx))

    # 2) Catch 1px neutral gray JPEG anti-aliasing fringe directly adjacent to pure-white exterior background
    pure_white_ext = visited & (min_c > 0.94) & (sat < 0.06)
    near_white = pure_white_ext.copy()
    near_white[1:, :] |= pure_white_ext[:-1, :]
    near_white[:-1, :] |= pure_white_ext[1:, :]
    near_white[:, 1:] |= pure_white_ext[:, :-1]
    near_white[:, :-1] |= pure_white_ext[:, 1:]
    # Only soften neutral gray / light outline-edge pixels touching pure white bg
    aa_edge = near_white & (~visited) & (luma > 0.35) & (sat < 0.18)

    out_r = r.copy()
    out_g = g.copy()
    out_b = b.copy()
    out_a = np.ones((h, w), dtype=np.float32)

    # 3) Solve foreground color & alpha against white (1,1,1) for visited exterior/glow pixels:
    # Obs = a * F + (1 - a) * 1  =>  1 - Obs = a * (1 - F)
    # Using dist_from_white = 1 - min(R, G, B):
    # - Pure white bg: dist = 0 => a = 0
    # - Warm gold glow (1.0, 0.82, 0.15) at alpha a: dist = 0.85 * a
    # - Cyan glow (0.30, 0.85, 1.0) at alpha a: dist = 0.70 * a
    dist = 1.0 - min_c
    alpha_ext = np.clip(dist / 0.78, 0.0, 1.0)
    # Kill JPEG compression noise in pure white background
    alpha_ext = np.where((min_c > 0.955) & (sat < 0.045), 0.0, alpha_ext)
    alpha_ext = np.where(alpha_ext < 0.04, 0.0, alpha_ext)

    safe_a = np.maximum(alpha_ext, 1e-4)
    rec_r = np.clip((r - (1.0 - alpha_ext)) / safe_a, 0.0, 1.0)
    rec_g = np.clip((g - (1.0 - alpha_ext)) / safe_a, 0.0, 1.0)
    rec_b = np.clip((b - (1.0 - alpha_ext)) / safe_a, 0.0, 1.0)

    # Slightly lift soft outer glow alpha so golden/cyan starburst stays luminous on dark UI plates
    alpha_ext = np.where(alpha_ext > 0.04, np.power(alpha_ext, 0.85), alpha_ext)

    out_r = np.where(visited, rec_r, out_r)
    out_g = np.where(visited, rec_g, out_g)
    out_b = np.where(visited, rec_b, out_b)
    out_a = np.where(visited, alpha_ext, out_a)

    # Un-premultiply 1px neutral AA edge touching white bg
    aa_alpha = np.clip((1.0 - luma) / 0.85, 0.0, 1.0)
    safe_aa = np.maximum(aa_alpha, 1e-4)
    out_r = np.where(aa_edge, np.clip((r - (1.0 - aa_alpha)) / safe_aa, 0.0, 1.0), out_r)
    out_g = np.where(aa_edge, np.clip((g - (1.0 - aa_alpha)) / safe_aa, 0.0, 1.0), out_g)
    out_b = np.where(aa_edge, np.clip((b - (1.0 - aa_alpha)) / safe_aa, 0.0, 1.0), out_b)
    out_a = np.where(aa_edge, aa_alpha, out_a)

    # Zero RGB where alpha == 0
    zero_mask = out_a <= 0.0
    out_r = np.where(zero_mask, 0.0, out_r)
    out_g = np.where(zero_mask, 0.0, out_g)
    out_b = np.where(zero_mask, 0.0, out_b)

    rgba = np.stack([out_r, out_g, out_b, out_a], axis=-1)
    return np.clip(np.round(rgba * 255.0), 0, 255).astype(np.uint8)


def largest_solid_bbox(rgba: np.ndarray, alpha_thresh: int = 230):
    """Find bounding box of the solid main icon body (excluding detached sparkles/glow)."""
    # Also exclude very bright pale-yellow glow pixels from core body measurement
    r = rgba[:, :, 0].astype(np.float32)
    g = rgba[:, :, 1].astype(np.float32)
    b = rgba[:, :, 2].astype(np.float32)
    a = rgba[:, :, 3]
    mask = a >= alpha_thresh
    h, w = mask.shape
    visited = np.zeros((h, w), dtype=bool)
    comps = []
    for y in range(h):
        for x in range(w):
            if mask[y, x] and not visited[y, x]:
                q = collections.deque([(y, x)])
                visited[y, x] = True
                count = 0
                min_y = max_y = y
                min_x = max_x = x
                while q:
                    cy, cx = q.popleft()
                    count += 1
                    if cy < min_y: min_y = cy
                    if cy > max_y: max_y = cy
                    if cx < min_x: min_x = cx
                    if cx > max_x: max_x = cx
                    for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not visited[ny, nx]:
                            visited[ny, nx] = True
                            q.append((ny, nx))
                comps.append((count, min_x, min_y, max_x, max_y))
    if not comps:
        return (0, 0, w - 1, h - 1)
    comps.sort(reverse=True)
    # Largest connected solid component (the icon itself!)
    _, min_x, min_y, max_x, max_y = comps[0]
    return (min_x, min_y, max_x, max_y)


def full_visible_bbox(rgba: np.ndarray, alpha_thresh: int = 40):
    ys, xs = np.where(rgba[:, :, 3] >= alpha_thresh)
    if len(xs) == 0:
        return (0, 0, rgba.shape[1] - 1, rgba.shape[0] - 1)
    return (int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max()))


def fit_pair_to_canvas(normal_rgba: np.ndarray, pressed_rgba: np.ndarray, target_size: int = TARGET_SIZE):
    """
    Keep Normal and Pressed at the EXACT SAME pixel scale (1:1 relative scale since both panels
    in the user's sheet already share identical pixel-grid scale!) and lock their solid core
    bottom-center / center together so pressing never shifts or shrinks the icon!
    """
    nb = largest_solid_bbox(normal_rgba)
    pb = largest_solid_bbox(pressed_rgba)
    nv = full_visible_bbox(normal_rgba)
    pv = full_visible_bbox(pressed_rgba)

    # Align horizontally by solid core center, vertically by solid core bottom edge
    # (bottom edge stays rock-steady even when card pack opens upward or coins burst upward!)
    n_ref_x = 0.5 * (nb[0] + nb[2])
    n_ref_y = float(nb[3])
    p_ref_x = 0.5 * (pb[0] + pb[2])
    p_ref_y = float(pb[3])

    # Because both left & right images come from the same 1024x576 sheet at identical pixel grid size,
    # keep rel_scale = 1.0 so pixel art blocks match 1:1 between Idle and Pressed!
    left_ext = max(n_ref_x - nv[0], p_ref_x - pv[0])
    right_ext = max(nv[2] - n_ref_x, pv[2] - p_ref_x)
    top_ext = max(n_ref_y - nv[1], p_ref_y - pv[1])
    bot_ext = max(nv[3] - n_ref_y, pv[3] - p_ref_y)

    total_w = left_ext + right_ext + 1.0
    total_h = top_ext + bot_ext + 1.0

    usable = target_size * 0.96
    scale = min(usable / total_w, usable / total_h)

    out_cx = (target_size * 0.5) + (left_ext - right_ext) * 0.5 * scale
    out_ref_y = (target_size * 0.5) + (top_ext - bot_ext) * 0.5 * scale

    def render_one(rgba_arr, ref_x, ref_y):
        im = Image.fromarray(rgba_arr, mode="RGBA")
        new_w = max(1, int(round(im.width * scale)))
        new_h = max(1, int(round(im.height * scale)))
        # Premultiply alpha before Lanczos resize to prevent white/dark fringing
        arr = np.asarray(im, dtype=np.float32)
        a = arr[:, :, 3:4] / 255.0
        arr[:, :, :3] *= a
        premul = Image.fromarray(np.clip(np.round(arr), 0, 255).astype(np.uint8), mode="RGBA")
        resized = premul.resize((new_w, new_h), Image.Resampling.LANCZOS)
        r_arr = np.asarray(resized, dtype=np.float32)
        ra = r_arr[:, :, 3:4] / 255.0
        safe_ra = np.maximum(ra, 1e-4)
        r_arr[:, :, :3] = np.where(ra > 0.004, np.clip(r_arr[:, :, :3] / safe_ra, 0.0, 255.0), 0.0)
        r_arr[:, :, 3] = np.where(r_arr[:, :, 3] < 2.0, 0.0, r_arr[:, :, 3])
        clean_resized = Image.fromarray(np.clip(np.round(r_arr), 0, 255).astype(np.uint8), mode="RGBA")

        canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
        paste_x = int(round(out_cx - ref_x * scale))
        paste_y = int(round(out_ref_y - ref_y * scale))
        canvas.paste(clean_resized, (paste_x, paste_y), clean_resized)
        return canvas

    return render_one(normal_rgba, n_ref_x, n_ref_y), render_one(pressed_rgba, p_ref_x, p_ref_y)


def write_sprite_meta_if_missing(png_path: str):
    meta_path = png_path + ".meta"
    if os.path.exists(meta_path):
        return
    guid = uuid.uuid4().hex
    meta = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 512
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 512
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {uuid.uuid4().hex}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(meta)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(os.path.dirname(PREVIEW_PATH), exist_ok=True)

    extracted_pairs = []

    for filename, target_names in USER_ICON_SOURCES:
        path = os.path.join(UPLOAD_DIR, filename)
        im = Image.open(path).convert("RGB")
        arr = np.asarray(im)
        h, w, _ = arr.shape
        mx = w // 2
        left_rgb = arr[:, :mx]
        right_rgb = arr[:, mx:]

        # Remove enclosed pure-white holes ONLY on Shop (open archway between pillars & counter);
        # keep StartGame's bright white clash core 100% solid!
        remove_holes = any(n == "StartIcon_Shop" for n in target_names)
        normal_rgba = extract_white_bg_rgba(left_rgb, remove_inner_white_holes=remove_holes)
        pressed_rgba = extract_white_bg_rgba(right_rgb, remove_inner_white_holes=remove_holes)
        normal_img, pressed_img = fit_pair_to_canvas(normal_rgba, pressed_rgba, TARGET_SIZE)

        for base_name in target_names:
            normal_path = os.path.join(OUT_DIR, f"{base_name}_Normal.png")
            pressed_path = os.path.join(OUT_DIR, f"{base_name}_Pressed.png")
            normal_img.save(normal_path, "PNG")
            pressed_img.save(pressed_path, "PNG")
            write_sprite_meta_if_missing(normal_path)
            write_sprite_meta_if_missing(pressed_path)
            print(f"Saved {base_name}_Normal.png & {base_name}_Pressed.png from {filename}")
            extracted_pairs.append((base_name, normal_img, pressed_img))

    # Build a dark medallion preview contact sheet (8 columns x 2 rows)
    pad = 16
    cell = 160
    pw = pad + len(extracted_pairs) * (cell + pad)
    ph = pad * 3 + cell * 2
    preview = Image.new("RGBA", (pw, ph), (22, 28, 42, 255))
    for i, (name, n_img, p_img) in enumerate(extracted_pairs):
        x = pad + i * (cell + pad)
        for row, img in ((0, n_img), (1, p_img)):
            y = pad + row * (cell + pad)
            bg_box = Image.new("RGBA", (cell, cell), (32, 40, 58, 255))
            preview.paste(bg_box, (x, y))
            thumb = img.resize((cell, cell), Image.Resampling.LANCZOS)
            preview.alpha_composite(thumb, (x, y))

    preview.save(PREVIEW_PATH, "PNG")
    print(f"Preview saved to {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
