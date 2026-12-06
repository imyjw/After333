"""Generate pixel-art dark-crimson attack VFX sheets for OrcShaman (오크 주술사).

Produces 3 sprite sheets (8x integer pixel grain, 0/255 alpha, ENDESGA 64 palette):
  1. StaffAura.png  (4 frames x 192x192, native 24x24): dark-crimson aura swirling at staff tip.
  2. DarkOrb.png    (4 frames x 192x192, native 24x24): dark-crimson energy orb with trailing wisps.
  3. DarkBurst.png  (6 frames x 256x256, native 32x32): dark-crimson impact burst & shards.
"""

from pathlib import Path
import hashlib
import math
from PIL import Image

ROOT = Path(r"C:\Project_333")
OUT_DIR = ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "Units" / "OrcShaman"
UNITS_DIR = ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "Units"

SCALE = 8

# ENDESGA 64 dark-crimson palette (RGBA, 0/255 alpha only)
VOID = (24, 20, 37, 255)      # #181425 blackish-purple shadow
DARK = (58, 22, 31, 255)      # #3a161f deep dried blood (near #5d2c28)
BROWN_RED = (93, 44, 40, 255) # #5d2c28 dark crimson-brown
CRIMSON = (137, 30, 43, 255)  # #891e2b dark crimson
RED = (196, 36, 48, 255)      # #c42430 vivid crimson
BRIGHT = (234, 50, 60, 255)   # #ea323c bright red core
CORE = (249, 230, 207, 255)   # #f9e6cf tiny hot glint

def det_guid(seed: str) -> str:
    return hashlib.md5(("After333::OrcShamanVfx::" + seed).encode("utf-8")).hexdigest()

def put(img: Image.Image, x: int, y: int, col):
    w, h = img.size
    if 0 <= x < w and 0 <= y < h:
        img.putpixel((x, y), col)

def fill_circle(img: Image.Image, cx: float, cy: float, r: float, col):
    w, h = img.size
    r2 = r * r
    for y in range(max(0, int(cy - r - 1)), min(h, int(cy + r + 2))):
        for x in range(max(0, int(cx - r - 1)), min(w, int(cx + r + 2))):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r2:
                img.putpixel((x, y), col)

def draw_ring(img: Image.Image, cx: float, cy: float, r_in: float, r_out: float, col, gap_mod=0, phase=0.0):
    w, h = img.size
    for y in range(max(0, int(cy - r_out - 1)), min(h, int(cy + r_out + 2))):
        for x in range(max(0, int(cx - r_out - 1)), min(w, int(cx + r_out + 2))):
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            if r_in <= d <= r_out:
                if gap_mod > 0:
                    ang = (math.atan2(dy, dx) + phase) % (2 * math.pi)
                    if int(ang / (2 * math.pi / gap_mod)) % 2 == 1:
                        continue
                img.putpixel((x, y), col)

def make_staff_aura() -> Image.Image:
    # 4 frames, native 24x24 -> 192x192 each
    n = 24
    frames = 4
    sheet = Image.new("RGBA", (n * frames, n), (0, 0, 0, 0))
    cx = cy = 11.5
    for f in range(frames):
        cell = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        if f == 0:
            # Dark crimson wisps gathering inward
            for k in range(6):
                ang = k * math.pi / 3.0 + 0.25
                for step, col in [(9.0, VOID), (8.0, CRIMSON), (6.8, RED)]:
                    put(cell, int(round(cx + math.cos(ang) * step)), int(round(cy + math.sin(ang) * step)), col)
            fill_circle(cell, cx, cy, 3.0, VOID)
            fill_circle(cell, cx, cy, 2.1, CRIMSON)
            fill_circle(cell, cx, cy, 1.1, RED)
        elif f == 1:
            # Swirling vortex tightening
            for k in range(8):
                ang = k * math.pi / 4.0 + 0.65
                for step, col in [(7.5, VOID), (6.5, CRIMSON), (5.5, RED)]:
                    put(cell, int(round(cx + math.cos(ang) * step)), int(round(cy + math.sin(ang) * step)), col)
                    put(cell, int(round(cx + math.cos(ang + 0.22) * (step - 0.8))), int(round(cy + math.sin(ang + 0.22) * (step - 0.8))), VOID)
            fill_circle(cell, cx, cy, 4.5, VOID)
            fill_circle(cell, cx, cy, 3.4, CRIMSON)
            fill_circle(cell, cx, cy, 2.2, RED)
            fill_circle(cell, cx, cy, 1.1, BRIGHT)
        elif f == 2:
            # Peak dark-crimson flare right before launch
            fill_circle(cell, cx, cy, 6.2, VOID)
            fill_circle(cell, cx, cy, 5.0, CRIMSON)
            fill_circle(cell, cx, cy, 3.6, RED)
            fill_circle(cell, cx, cy, 2.0, BRIGHT)
            put(cell, 11, 11, CORE)
            put(cell, 12, 11, CORE)
            # 4 diagonal + 4 cardinal spikes
            for k in range(8):
                ang = k * math.pi / 4.0
                r_max = 9.8 if k % 2 == 0 else 8.2
                for step in [6.5, 7.5, r_max]:
                    col = RED if step < 7.0 else (CRIMSON if step < 8.5 else VOID)
                    put(cell, int(round(cx + math.cos(ang) * step)), int(round(cy + math.sin(ang) * step)), col)
        else:
            # Post-launch residual dark-red ring & sparks
            draw_ring(cell, cx, cy, 4.8, 6.4, VOID)
            draw_ring(cell, cx, cy, 5.2, 6.0, CRIMSON, gap_mod=8, phase=0.3)
            for k in range(5):
                ang = k * 2 * math.pi / 5.0 + 0.5
                put(cell, int(round(cx + math.cos(ang) * 8.5)), int(round(cy + math.sin(ang) * 8.5)), RED)
                put(cell, int(round(cx + math.cos(ang) * 9.5)), int(round(cy + math.sin(ang) * 9.5)), VOID)
        sheet.paste(cell, (f * n, 0))
    return sheet.resize((sheet.width * SCALE, sheet.height * SCALE), Image.NEAREST)

def make_dark_orb() -> Image.Image:
    # 4 frames, native 24x24 -> 192x192 each; pointing right (+X)
    n = 24
    frames = 4
    sheet = Image.new("RGBA", (n * frames, n), (0, 0, 0, 0))
    cx, cy = 15.0, 11.5
    for f in range(frames):
        cell = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        pulse = 0.45 if f % 2 == 1 else 0.0
        # Trailing dark-crimson tail to the left (-X)
        for tx in range(2, 15):
            t = (tx - 2) / 13.0  # 0 at tip of tail, 1 near orb
            wobble = math.sin(tx * 0.75 + f * 1.6) * (1.4 - t * 0.6)
            half_h = 0.6 + t * 3.4
            for dy in range(-5, 6):
                y = int(round(cy + wobble + dy))
                dist = abs(dy)
                if dist <= half_h:
                    if dist >= half_h - 0.9:
                        col = VOID
                    elif dist >= half_h - 1.8:
                        col = CRIMSON
                    else:
                        col = RED if t > 0.45 else CRIMSON
                    put(cell, tx, y, col)
        # Floating trailing embers
        for e in range(3):
            ex = 3 + ((f * 3 + e * 4) % 9)
            ey = int(round(cy + math.sin(f * 1.4 + e * 2.3) * 4.5))
            put(cell, ex, ey, RED if e % 2 == 0 else VOID)
        # Main orb: blackish-purple outer aura -> crimson -> vivid red -> tiny bright core
        fill_circle(cell, cx, cy, 5.4 + pulse, VOID)
        fill_circle(cell, cx, cy, 4.3 + pulse * 0.7, CRIMSON)
        fill_circle(cell, cx, cy, 3.1 + pulse * 0.4, RED)
        fill_circle(cell, cx + 0.5, cy - 0.3, 1.8, BRIGHT)
        put(cell, int(round(cx + 0.8)), int(round(cy - 0.5)), CORE)
        # Orbiting dark-crimson flame notches around orb
        for k in range(4):
            ang = k * math.pi / 2.0 + f * 0.8
            ox = int(round(cx + math.cos(ang) * 6.0))
            oy = int(round(cy + math.sin(ang) * 6.0))
            put(cell, ox, oy, VOID)
            put(cell, int(round(cx + math.cos(ang) * 5.0)), int(round(cy + math.sin(ang) * 5.0)), CRIMSON)
        sheet.paste(cell, (f * n, 0))
    return sheet.resize((sheet.width * SCALE, sheet.height * SCALE), Image.NEAREST)

def make_dark_burst() -> Image.Image:
    # 6 frames, native 32x32 -> 256x256 each
    n = 32
    frames = 6
    sheet = Image.new("RGBA", (n * frames, n), (0, 0, 0, 0))
    cx = cy = 15.5
    for f in range(frames):
        cell = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        if f == 0:
            fill_circle(cell, cx, cy, 6.5, VOID)
            fill_circle(cell, cx, cy, 5.0, CRIMSON)
            fill_circle(cell, cx, cy, 3.6, RED)
            fill_circle(cell, cx, cy, 2.2, BRIGHT)
            fill_circle(cell, cx, cy, 1.0, CORE)
        elif f == 1:
            fill_circle(cell, cx, cy, 9.5, VOID)
            fill_circle(cell, cx, cy, 7.8, CRIMSON)
            fill_circle(cell, cx, cy, 5.6, RED)
            fill_circle(cell, cx, cy, 3.0, BRIGHT)
            put(cell, 15, 15, CORE)
            put(cell, 16, 15, CORE)
            put(cell, 15, 16, CORE)
            for k in range(8):
                ang = k * math.pi / 4.0 + 0.2
                for r in [9.5, 10.5, 11.5]:
                    col = CRIMSON if r < 10.5 else VOID
                    put(cell, int(round(cx + math.cos(ang) * r)), int(round(cy + math.sin(ang) * r)), col)
        elif f == 2:
            # Expanding shockwave + jagged dark-red aura shards
            draw_ring(cell, cx, cy, 6.2, 11.2, VOID)
            draw_ring(cell, cx, cy, 7.2, 10.0, CRIMSON)
            draw_ring(cell, cx, cy, 8.0, 9.2, RED)
            fill_circle(cell, cx, cy, 4.2, VOID)
            fill_circle(cell, cx, cy, 2.4, CRIMSON)
            for k in range(8):
                ang = k * math.pi / 4.0 + 0.4
                for r in [11.5, 12.6, 13.5]:
                    col = RED if r < 12.2 else (CRIMSON if r < 13.0 else VOID)
                    put(cell, int(round(cx + math.cos(ang) * r)), int(round(cy + math.sin(ang) * r)), col)
        elif f == 3:
            draw_ring(cell, cx, cy, 8.8, 12.6, VOID, gap_mod=8, phase=0.1)
            draw_ring(cell, cx, cy, 9.6, 11.8, CRIMSON, gap_mod=8, phase=0.1)
            draw_ring(cell, cx, cy, 10.2, 11.0, RED, gap_mod=16, phase=0.1)
            for k in range(10):
                ang = k * 2 * math.pi / 10.0 + 0.3
                r = 13.2 if k % 2 == 0 else 6.0
                put(cell, int(round(cx + math.cos(ang) * r)), int(round(cy + math.sin(ang) * r)), RED if k % 2 == 0 else VOID)
        elif f == 4:
            draw_ring(cell, cx, cy, 10.8, 13.4, VOID, gap_mod=12, phase=0.4)
            draw_ring(cell, cx, cy, 11.4, 12.8, CRIMSON, gap_mod=12, phase=0.4)
            for k in range(8):
                ang = k * math.pi / 4.0 + 0.7
                put(cell, int(round(cx + math.cos(ang) * 14.0)), int(round(cy + math.sin(ang) * 14.0)), CRIMSON)
                put(cell, int(round(cx + math.cos(ang) * 8.5)), int(round(cy + math.sin(ang) * 8.5)), VOID)
        else:
            # Final dissipating dark-crimson embers
            for k in range(8):
                ang = k * math.pi / 4.0 + 0.9
                r = 12.5 + (k % 2) * 1.5
                put(cell, int(round(cx + math.cos(ang) * r)), int(round(cy + math.sin(ang) * r)), VOID)
                if k % 2 == 0:
                    put(cell, int(round(cx + math.cos(ang) * (r - 1.2))), int(round(cy + math.sin(ang) * (r - 1.2))), CRIMSON)
        sheet.paste(cell, (f * n, 0))
    return sheet.resize((sheet.width * SCALE, sheet.height * SCALE), Image.NEAREST)

def write_sheet_and_meta(name: str, img: Image.Image, frame_count: int):
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    # Ensure folder meta exists
    folder_meta = UNITS_DIR / "OrcShaman.meta"
    if not folder_meta.exists():
        folder_meta.write_text(
            f"fileFormatVersion: 2\nguid: {det_guid('folder::ResourcesOrcShaman')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
            encoding="utf-8",
            newline="\n",
        )
    png_path = OUT_DIR / f"{name}.png"
    img.save(png_path)
    cell_w = img.width // frame_count
    cell_h = img.height
    max_size = 2048 if img.width <= 2048 else 4096
    guid = det_guid(f"png::{name}")
    id_table = []
    sprites = []
    for i in range(frame_count):
        iid = 21300000 + i * 2
        sname = f"{name}_{i}"
        sid = det_guid(f"sprite::{name}::{i}")
        id_table.append(f"  - first:\n      213: {iid}\n    second: {sname}")
        sprites.append(
f"""    - serializedVersion: 2
      name: {sname}
      rect:
        serializedVersion: 2
        x: {i * cell_w}
        y: 0
        width: {cell_w}
        height: {cell_h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices: 
      edges: []
      weights: []"""
        )
    meta_yaml = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable:
{chr(10).join(id_table)}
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
  maxTextureSize: {max_size}
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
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
    maxTextureSize: {max_size}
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
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: {max_size}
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
  - serializedVersion: 4
    buildTarget: Android
    maxTextureSize: {max_size}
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
    sprites:
{chr(10).join(sprites)}
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {det_guid(f"sheet::{name}")}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    tags: []
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (OUT_DIR / f"{name}.png.meta").write_text(meta_yaml, encoding="utf-8", newline="\n")
    print(f"Wrote {png_path} ({img.width}x{img.height}, {frame_count} frames of {cell_w}x{cell_h})")

if __name__ == "__main__":
    write_sheet_and_meta("StaffAura", make_staff_aura(), 4)
    write_sheet_and_meta("DarkOrb", make_dark_orb(), 4)
    write_sheet_and_meta("DarkBurst", make_dark_burst(), 6)
