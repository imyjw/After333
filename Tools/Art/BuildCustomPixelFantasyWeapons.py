#!/usr/bin/env python3
"""
Builds custom PixelFantasy-compatible (576x928, 64x64 cells, binary alpha 0/255) weapon sprite sheets
that follow the exact hand-anchor coordinates, silhouette proportions, and pixel-art shading conventions
of Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Sprites/Weapon/.

Output sheets are saved under Tools/Art/CustomWeapons/<Name>.png and are automatically discovered
by Tools/Art/BuildMasterWeaponSprites.py (--weapon <Name>).
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path
from typing import Dict, List, Tuple

from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[2]
CUSTOM_WEAPONS_DIR = REPO_ROOT / "Tools" / "Art" / "CustomWeapons"

SHEET_WIDTH = 576
SHEET_HEIGHT = 928
CELL_SIZE = 64

RGBA = Tuple[int, int, int, int]

# Exact cell positions matched from PixelFantasy Weapon/Longsword.png & Master hand coords (6x17 upright / 17x6 horizontal).
UPRIGHT_PLACEMENTS: Tuple[Tuple[int, int, int, int], ...] = (
    (1, 0, 25, 6),
    (1, 1, 26, 6),
    (2, 0, 25, 6),
    (2, 1, 25, 7),
    (3, 0, 25, 6),
    (3, 1, 24, 6),
    (3, 2, 25, 6),
    (3, 3, 27, 6),
    (4, 0, 26, 7),
    (5, 0, 29, 11),
    (5, 1, 29, 11),
    (6, 0, 24, 7),
    (6, 1, 23, 2),
    (6, 2, 23, 3),
    (7, 0, 25, 6),
    (7, 1, 25, 7),
    (7, 2, 25, 7),
    (9, 0, 25, 6),
    (9, 1, 25, 5),
    (12, 0, 25, 6),
    (12, 1, 25, 7),
    (13, 0, 25, 6),
    (13, 1, 26, 7),
)

# Horizontal poses: (row, col, origin_x, origin_y, show_pommel_end)
HORIZONTAL_PLACEMENTS: Tuple[Tuple[int, int, int, int, bool], ...] = (
    (4, 1, 28, 19, True),
    (4, 2, 30, 18, True),
    (4, 3, 30, 19, True),
    (8, 0, 26, 16, True),
    (8, 1, 32, 16, False),
    (8, 2, 33, 17, False),
    (9, 3, 33, 18, False),
    (13, 2, 28, 19, True),
)

# Lightsaber vertical pixel grid (6 wide x 17 tall):
# - 10px plasma blade (rows 0..9): vibrant energy glow edge (G) + pure white hot plasma core (W) + emitter flare (C).
# - 3px sleek cylindrical metallic emitter & collar (rows 10..12): clearly visible even in horizontal attack poses!
# - Rows 13..14: 2px transparent hand slot ('.') where Master's fist wraps the grip (filled with ribbed grip 'R' in icon).
# - Rows 15..16: metallic pommel cap.
LIGHTSABER_UPRIGHT_GRID: Tuple[str, ...] = (
    "..GG..",  # y+0: rounded energy tip
    ".GWWG.",  # y+1: plasma blade
    ".GWWG.",  # y+2
    ".GWWG.",  # y+3
    ".GWWG.",  # y+4
    ".GWWG.",  # y+5
    ".GWWG.",  # y+6
    ".GWWG.",  # y+7
    ".GWWG.",  # y+8
    ".GCCG.",  # y+9: bright emitter plasma flare
    ".KLLK.",  # y+10: bright chrome emitter nozzle lip
    ".KEEK.",  # y+11: sleek metallic emitter barrel
    ".KDBK.",  # y+12: dark collar + iconic activation button
    ".K..K.",  # y+13: grip held by Master's hand
    ".K..K.",  # y+14: grip held by Master's hand
    ".KSMK.",  # y+15: metallic hilt pommel
    "..KK..",  # y+16: pommel bottom cap
)

# PixelFantasy Slash arc mask at (9, 2) origin (35, 5), 16 wide x 12 tall (x=35..50, y=5..16):
# Joins seamlessly onto the 17px horizontal lightsaber blade tip at x=50!
LIGHTSABER_SLASH_ARC_GRID: Tuple[str, ...] = (
    "OOOTW...........",  # y=5
    "..OOTWW.........",  # y=6
    "...OOTWWW.......",  # y=7
    "....OTWWWWW.....",  # y=8
    "....OTWWWWWW....",  # y=9
    ".....TWWWWWWWO..",  # y=10
    ".....TWWWWWWWWO.",  # y=11
    "......TWWWWWWWWO",  # y=12
    "......TWWWWWWWWO",  # y=13
    "......TWWWWWWWWO",  # y=14
    "......TWWWWWWWWO",  # y=15
    "......TWWWWWWWWO",  # y=16
)

LIGHTSABER_PALETTES: Dict[str, Dict[str, RGBA]] = {
    "LightsaberBlue": {
        "G": (0, 148, 245, 255),      # electric Jedi blue outer glow
        "C": (132, 242, 255, 255),    # bright cyan emitter plasma flare
        "T": (96, 224, 255, 255),     # cyan slash mid-band
        "O": (0, 148, 245, 255),      # blue slash outer rim
        "W": (255, 255, 255, 255),    # pure white hot plasma core
        "K": (0, 0, 0, 255),          # crisp PixelFantasy hilt outline
        "L": (224, 232, 242, 255),    # bright chrome highlight
        "E": (162, 174, 194, 255),    # emitter silver
        "D": (76, 84, 102, 255),      # dark gunmetal collar
        "B": (236, 56, 56, 255),      # iconic red activation stud
        "S": (110, 122, 144, 255),    # pommel mid steel
        "M": (188, 198, 214, 255),    # pommel highlight
        "R": (64, 70, 84, 255),       # ribbed black-steel grip (icon only)
    },
    "LightsaberRed": {
        "G": (235, 32, 48, 255),      # vivid Sith crimson outer glow
        "C": (255, 142, 148, 255),    # hot pink-red emitter flare
        "T": (255, 118, 128, 255),    # crimson-pink slash mid-band
        "O": (235, 32, 48, 255),      # crimson slash outer rim
        "W": (255, 246, 246, 255),    # blazing white-hot core
        "K": (0, 0, 0, 255),
        "L": (184, 192, 206, 255),    # darker Vader-style chrome
        "E": (108, 114, 128, 255),    # dark steel emitter
        "D": (52, 56, 68, 255),       # black-steel shroud
        "B": (255, 196, 48, 255),     # gold activation switch
        "S": (78, 84, 98, 255),
        "M": (148, 156, 172, 255),
        "R": (44, 48, 58, 255),
    },
    "LightsaberGreen": {
        "G": (24, 206, 72, 255),      # Luke ROTJ / Yoda emerald glow
        "C": (152, 255, 170, 255),    # mint-white emitter flare
        "T": (118, 250, 142, 255),    # neon green slash mid-band
        "O": (24, 206, 72, 255),      # emerald slash outer rim
        "W": (248, 255, 248, 255),    # pure white-mint core
        "K": (0, 0, 0, 255),
        "L": (224, 232, 242, 255),
        "E": (162, 174, 194, 255),
        "D": (196, 148, 42, 255),     # Luke's iconic copper/gold thin-neck accent!
        "B": (236, 56, 56, 255),
        "S": (110, 122, 144, 255),
        "M": (188, 198, 214, 255),
        "R": (64, 70, 84, 255),
    },
    "LightsaberPurple": {
        "G": (176, 46, 245, 255),     # Mace Windu amethyst glow
        "C": (228, 166, 255, 255),    # bright lavender emitter flare
        "T": (214, 134, 255, 255),    # violet slash mid-band
        "O": (176, 46, 245, 255),     # purple slash outer rim
        "W": (253, 248, 255, 255),    # white-hot violet core
        "K": (0, 0, 0, 255),
        "L": (238, 204, 108, 255),    # Windu's iconic gold-trim hilt!
        "E": (172, 180, 198, 255),
        "D": (76, 84, 102, 255),
        "B": (245, 196, 54, 255),
        "S": (126, 114, 148, 255),
        "M": (232, 194, 96, 255),
        "R": (60, 56, 74, 255),
    },
}

# 8x18 Fantasy Unique Weapon grids (offset by (-1, -1) upright and (0, -1) horizontal so grip stays at exact Master hand coords):
# Grid x=3..4 -> Master hand X (27..28 in Idle); Grid y=14..15 -> Master hand Y (19..20 in Idle).
DEMONIC_SWORD_UPRIGHT_GRID: Tuple[str, ...] = (
    "...KK...",  # y+0: wicked sharp tip
    "..KDDK..",  # y+1: obsidian tip
    "..KVRK..",  # y+2: crimson rune core
    ".KDPK...",  # y+3: wicked serrated notch on right, jagged fang on left
    "..KVRK..",  # y+4: blood-crimson center rune
    ".KDCRK..",  # y+5: dark obsidian + violet steel + glowing blood vein
    "..KVRK..",  # y+6: serrated notch
    ".KDCRK..",  # y+7: dark blade body
    ".KDRPK..",  # y+8: blood rune flare
    ".KDCRK..",  # y+9: lower blade
    ".KDVRK..",  # y+10: dark blade root
    "K.KDRK.K",  # y+11: upward-curving horned crossguard tips
    "KGHEEHGK",  # y+12: horned dark-iron guard + centered glowing crimson demonic eye
    ".KKGGKK.",  # y+13: guard bottom collar
    "..K..K..",  # y+14: grip held by Master's hand
    "..K..K..",  # y+15: grip held by Master's hand
    "..KPGK..",  # y+16: spiked dark pommel with ruby glint
    "...KK...",  # y+17: pommel bottom
)

# 8x18 Sacred Excalibur-style Holy Sword (성검):
HOLY_SWORD_UPRIGHT_GRID: Tuple[str, ...] = (
    "...KK...",  # y+0: noble pointed tip
    "..KWWK..",  # y+1: gleaming silver-white point
    "..KWLK..",  # y+2: bright silver edge + white light core
    "..KWGK..",  # y+3: celestial silver + golden radiance
    "..KWLK..",  # y+4
    "..KWGK..",  # y+5: radiant blade body
    "..KWLK..",  # y+6
    "..KWGK..",  # y+7
    "..KWLK..",  # y+8
    "..KWGK..",  # y+9
    "..KWLK..",  # y+10: blade base
    "K.KWGK.K",  # y+11: golden angel-wing crossguard tips curving up
    "KYYBBYYK",  # y+12: ornate gold winged crossguard + centered sky-blue holy gem
    ".KKYYKK.",  # y+13: gold guard collar
    "..K..K..",  # y+14: royal blue grip held by Master's hand
    "..K..K..",  # y+15: royal blue grip held by Master's hand
    "..KYYK..",  # y+16: golden sunburst pommel
    "...KK...",  # y+17: pommel bottom
)

FANTASY_SWORD_SPECS: Dict[str, Tuple[Tuple[str, ...], Dict[str, RGBA]]] = {
    "DemonicSword": (
        DEMONIC_SWORD_UPRIGHT_GRID,
        {
            "K": (0, 0, 0, 255),          # crisp PixelFantasy outline
            "D": (34, 24, 46, 255),       # cursed obsidian dark-violet steel
            "V": (68, 42, 86, 255),       # deep demonic purple bevel
            "P": (118, 54, 134, 255),     # violet edge glint
            "C": (168, 22, 46, 255),      # dark blood-crimson rune
            "R": (244, 44, 68, 255),      # blazing blood-red core/vein
            "G": (78, 66, 88, 255),       # dark cursed iron crossguard
            "H": (124, 108, 136, 255),    # dark steel guard highlight
            "E": (255, 58, 72, 255),      # glowing demonic ruby eye
            "R_GRIP": (128, 24, 42, 255), # dark crimson leather grip (icon)
            # Slash arc colors (O=outer, T=mid, W=inner hot edge)
            "O": (132, 18, 56, 255),      # dark blood-magenta outer slash
            "T": (235, 36, 68, 255),      # vivid crimson slash mid-band
            "W": (255, 198, 206, 255),    # blazing crimson-white slash core
        },
    ),
    "HolySword": (
        HOLY_SWORD_UPRIGHT_GRID,
        {
            "K": (0, 0, 0, 255),          # crisp PixelFantasy outline
            "W": (248, 252, 255, 255),    # pure radiant white-silver highlight
            "L": (196, 214, 236, 255),    # polished celestial silver blade
            "G": (255, 234, 136, 255),    # sacred pale-gold light fuller
            "Y": (242, 192, 48, 255),     # ornate royal gold crossguard & pommel
            "B": (88, 212, 255, 255),     # luminous sky-blue holy jewel
            "R_GRIP": (44, 86, 178, 255), # royal sapphire-blue grip (icon)
            # Slash arc colors (O=outer, T=mid, W=inner hot edge)
            "O": (232, 176, 36, 255),     # warm sacred gold outer rim
            "T": (255, 238, 142, 255),    # radiant pale-gold mid-band
        },
    ),
}


def render_grid(
    grid: Tuple[str, ...],
    palette: Dict[str, RGBA],
    fill_grip: bool = False,
    grip_rows: Tuple[int, int] = (13, 14),
    grip_cols: Tuple[int, int] = (2, 3),
    grip_key: str = "R",
) -> Image.Image:
    h = len(grid)
    w = len(grid[0])
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, row in enumerate(grid):
        for x, ch in enumerate(row):
            if fill_grip and y in grip_rows and x in grip_cols:
                im.putpixel((x, y), palette[grip_key])
            elif ch in palette:
                im.putpixel((x, y), palette[ch])
    return im


def rotate_cw_90(im: Image.Image) -> Image.Image:
    # Upright tip at top (y=0) -> horizontal tip pointing right (x=w-1), hilt on left (x=0).
    return im.transpose(Image.ROTATE_270)


def build_fantasy_sword_sheet(variant_name: str) -> Image.Image:
    grid, palette = FANTASY_SWORD_SPECS[variant_name]
    sheet = Image.new("RGBA", (SHEET_WIDTH, SHEET_HEIGHT), (0, 0, 0, 0))

    upright_hand = render_grid(grid, palette, fill_grip=False, grip_rows=(14, 15), grip_cols=(3, 4), grip_key="R_GRIP")
    upright_icon = render_grid(grid, palette, fill_grip=True, grip_rows=(14, 15), grip_cols=(3, 4), grip_key="R_GRIP")
    horiz_full = rotate_cw_90(upright_hand)

    horiz_in_fist = horiz_full.copy()
    for y in range(horiz_in_fist.height):
        for x in range(2):
            horiz_in_fist.putpixel((x, y), (0, 0, 0, 0))

    # (0, 0) Icon preview (centered in 32x32 icon box)
    sheet.alpha_composite(upright_icon, (12, 6))

    # All upright in-hand cells (offset -1, -1 relative to 6x17 placements so hand grip stays at exact Master hand)
    for row, col, ox, oy in UPRIGHT_PLACEMENTS:
        sheet.alpha_composite(upright_hand, (col * CELL_SIZE + ox - 1, row * CELL_SIZE + oy - 1))

    # All horizontal cells (offset 0, -1 so rotated 18x8 grip stays at exact Master hand)
    for row, col, ox, oy, show_pommel in HORIZONTAL_PLACEMENTS:
        sprite = horiz_full if show_pommel else horiz_in_fist
        sheet.alpha_composite(sprite, (col * CELL_SIZE + ox, row * CELL_SIZE + oy - 1))

    # (9, 2) Slash impact frame: colored energy crescent arc + horizontal blade underneath
    slash_arc = render_grid(LIGHTSABER_SLASH_ARC_GRID, palette)
    cell_x = 2 * CELL_SIZE
    cell_y = 9 * CELL_SIZE
    sheet.alpha_composite(slash_arc, (cell_x + 35, cell_y + 5))
    sheet.alpha_composite(horiz_in_fist, (cell_x + 34, cell_y + 15))

    return sheet


HERO_UNIT_DIR = REPO_ROOT / "Assets" / "Unit" / "Hero"

# Exact glowing Holy Sword palette from Assets/Unit/Hero/*.png (100% disjoint from Hero's body/hood/cape/scabbard).
HERO_HOLY_SWORD_COLORS = frozenset({
    (255, 255, 255),  # pure white core / slash
    (255, 235, 87),   # radiant pale-gold aura
    (255, 200, 37),   # rich gold aura / guard
    (255, 162, 20),   # deep amber-gold aura
    (148, 253, 255),  # celestial cyan-white shimmer
    (12, 241, 255),   # electric sky-cyan shimmer
})


def _extract_hero_sword_cell(sheet: Image.Image, frame_idx: int, ox: int = -128, oy: int = 208) -> Image.Image:
    """Downsamples one 512x512 Hero frame by exact 12x back to a 64x64 cell and keeps only the glowing Holy Sword pixels."""
    crop = sheet.crop((frame_idx * 512, 0, (frame_idx + 1) * 512, 512)).convert("RGBA")
    out = Image.new("RGBA", (CELL_SIZE, CELL_SIZE), (0, 0, 0, 0))
    px_in = crop.load()
    px_out = out.load()
    for gy in range(CELL_SIZE):
        sy = oy + gy * 12 + 6
        if 0 <= sy < 512:
            for gx in range(CELL_SIZE):
                sx = ox + gx * 12 + 6
                if 0 <= sx < 512:
                    r, g, b, a = px_in[sx, sy]
                    if a > 0 and (r, g, b) in HERO_HOLY_SWORD_COLORS:
                        px_out[gx, gy] = (r, g, b, 255)
    return out


def build_hero_holy_sword_sheet() -> Image.Image:
    """Builds the 576x928 HolySword Master weapon sheet directly from Hero's exact glowing sword & sparkle frames."""
    idle_src = Image.open(HERO_UNIT_DIR / "Idle.png").convert("RGBA")
    atk_src = Image.open(HERO_UNIT_DIR / "Attack.png").convert("RGBA")
    run_src = Image.open(HERO_UNIT_DIR / "Run.png").convert("RGBA")
    death_src = Image.open(HERO_UNIT_DIR / "Death.png").convert("RGBA")

    idle_f0 = _extract_hero_sword_cell(idle_src, 0)
    idle_f1 = _extract_hero_sword_cell(idle_src, 1)
    atk_frames = [_extract_hero_sword_cell(atk_src, i) for i in range(4)]
    run_frames = [_extract_hero_sword_cell(run_src, i) for i in range(4)]
    death_frames = [_extract_hero_sword_cell(death_src, i) for i in range(3)]

    sheet = Image.new("RGBA", (SHEET_WIDTH, SHEET_HEIGHT), (0, 0, 0, 0))

    # (0, 0) Icon preview: Hero's radiant upright sword centered in the 32x32 icon slot
    bbox = idle_f0.getbbox()
    if bbox:
        icon_crop = idle_f0.crop(bbox)
        sheet.alpha_composite(icon_crop, (16 - icon_crop.width // 2, 16 - icon_crop.height // 2))

    # Idle (row 1, cols 0..1)
    sheet.alpha_composite(idle_f0, (0 * CELL_SIZE, 1 * CELL_SIZE))
    sheet.alpha_composite(idle_f1, (1 * CELL_SIZE, 1 * CELL_SIZE))

    # Run (row 3, cols 0..3)
    for col, cell in enumerate(run_frames):
        sheet.alpha_composite(cell, (col * CELL_SIZE, 3 * CELL_SIZE))

    # Attack / Slash (row 9, cols 0..3): exact Hero charge -> radiant pillar -> crescent slash -> sparkling follow-through!
    for col, cell in enumerate(atk_frames):
        sheet.alpha_composite(cell, (col * CELL_SIZE, 9 * CELL_SIZE))

    # Death (row 13, cols 0..2): exact Hero death sword frames
    for col, cell in enumerate(death_frames):
        sheet.alpha_composite(cell, (col * CELL_SIZE, 13 * CELL_SIZE))

    return sheet


# Necronomicon (네크로노미콘) — floating open eldritch grimoire in front of Master's body.
# Idle/Run: hovers open in midair with cohesive dark-purple aura wisps, cover eye CLOSED.
# Attack (row 10, auto-detected 'shot' casting pose): cover eye SNAPS OPEN (neon-green iris + black vertical slit + purple glow),
# dark eldritch light radiates from the open pages, and a dark energy orb condenses and fires forward toward the enemy!
NECRONOMICON_PALETTE: Dict[str, RGBA] = {
    "K": (0, 0, 0, 255),          # crisp PixelFantasy outline / vertical slit pupil
    "d": (58, 28, 22, 255),       # deep shadow stitched leather / closed eyelid crease
    "B": (118, 64, 44, 255),      # weathered Necronomicon brown leather cover
    "L": (166, 102, 70, 255),     # worn leather highlight / brow ridge
    "M": (164, 174, 192, 255),    # tarnished iron corner clasp highlight
    "m": (84, 92, 108, 255),      # dark iron clasp shadow
    "R": (188, 36, 48, 255),      # crimson tattered bookmark ribbon
    "P": (244, 232, 196, 255),    # bright aged parchment open pages
    "p": (198, 176, 136, 255),    # shaded parchment page fold
    "s": (122, 102, 78, 255),     # inner page spine crease
    "N": (14, 4, 24, 255),        # pitch-void dark energy orb core
    "V": (48, 14, 78, 255),       # deep shadowy void-purple dark aura / energy shell
    "U": (106, 30, 162, 255),     # dark violet shadow wisp / arcane swirl
    "F": (196, 66, 244, 255),     # blazing magenta-violet eye rim / orb glow
    "E": (52, 196, 74, 255),      # eldritch emerald-green outer iris / glow
    "G": (158, 255, 96, 255),     # blazing neon-green iris & open-page light
    "W": (238, 255, 226, 255),    # pale eldritch white-green hot highlight
}

# 14x12 diagonal-reclined open Necronomicon matching user's exact reference composition:
# - Thick white/parchment open pages along top-left -> top arch -> V-cleft -> open right wing!
# - Large 45-deg tilted diamond weathered brown leather front cover with iron clasps & CLOSED EYE centered!
# - Diagonal spine & angled dark-brown back cover on bottom-right!
NECRONOMICON_OPEN_IDLE_GRID: Tuple[str, ...] = (
    "....KKK.......",
    "...KPPPKK.....",
    "..KPPpPPPKK...",
    ".KPPKBBLPPPKKK",
    "KPPKMBLLBPPKPK",
    "KpKBBLdBBKPPPK",
    "KKBBLdKKdBKBBK",
    ".KBBdKKdBBKBBK",
    "..KMBBddBKBBK.",
    "...KKBBBBKBBK.",
    ".....KKKKBBK..",
    ".......KKKK...",
)

# 14x12 Attack Frame 0: cover eye awakens (slit opens neon-green + purple rim), open V-pages start glowing dark-violet/green
NECRONOMICON_OPEN_AWAKEN_GRID: Tuple[str, ...] = (
    "....KKK.......",
    "...KPPGK......",
    "..KPPpGGPKK...",
    ".KPPKBBLUGPKKK",
    "KPPKMBLLBGGKPK",
    "KpKBBFUFBKGGPK",
    "KKBBFGKGFBKBBK",
    ".KBBdFUFBKBBK.",
    "..KMBBBdBKBBK.",
    "...KKBBBBKBBK.",
    ".....KKKKBBK..",
    ".......KKKK...",
)

# 14x12 Attack Frame 1 & 2: cover eye BLAZES WIDE OPEN (neon-green iris + black vertical slit + purple rim),
# while brown leather diamond cover, iron clasps, and back cover remain crisp;
# open V-pages & top-right spread erupt with blazing dark-purple & eldritch-green light!
NECRONOMICON_OPEN_CAST_GRID: Tuple[str, ...] = (
    "....KKK.......",
    "...KPGWKK.....",
    "..KPPGWFGKK...",
    ".KPPKBBFUVGKKK",
    "KPPKMFFFBWGKPK",
    "KpKBFEGEFKNWGK",
    "KKBBFGKGFBKBBK",
    ".KBBFEGEFBKBBK",
    "..KMBFFFBKBBK.",
    "...KKBBBBKBBK.",
    ".....KKKKBBK..",
    ".......KKKK...",
)

# 14x12 Attack Frame 3: recoil & afterglow — eye narrowing softly before closing back into Idle
NECRONOMICON_OPEN_AFTERGLOW_GRID: Tuple[str, ...] = (
    "....KKK.......",
    "...KPPPKK.....",
    "..KPPpUPPKK...",
    ".KPPKBBLUPPKKK",
    "KPPKMBLLBUPKPK",
    "KpKBBUUUBKUPPK",
    "KKBBFGKGFBKBBK",
    ".KBBBUUUBKBBK.",
    "..KMBBBdBKBBK.",
    "...KKBBBBKBBK.",
    ".....KKKKBBK..",
    ".......KKKK...",
)

# 8x6 closed/fallen rectangular Necronomicon resting on ground for Death frame (13, 2)
NECRONOMICON_FALLEN_GRID: Tuple[str, ...] = (
    ".KKKKKK.",
    "KMBLBBBK",
    "KBdKKdBK",
    "KMBLBBPK",
    ".KKKKPPK",
    "....KKK.",
)


def _draw_pixels(sheet: Image.Image, cell_row: int, cell_col: int, pixels: List[Tuple[int, int, str]]) -> None:
    ox = cell_col * CELL_SIZE
    oy = cell_row * CELL_SIZE
    for x, y, key in pixels:
        if 0 <= x < CELL_SIZE and 0 <= y < CELL_SIZE and key in NECRONOMICON_PALETTE:
            sheet.putpixel((ox + x, oy + y), NECRONOMICON_PALETTE[key])


def build_necronomicon_sheet() -> Image.Image:
    sheet = Image.new("RGBA", (SHEET_WIDTH, SHEET_HEIGHT), (0, 0, 0, 0))

    book_idle = render_grid(NECRONOMICON_OPEN_IDLE_GRID, NECRONOMICON_PALETTE)
    book_awaken = render_grid(NECRONOMICON_OPEN_AWAKEN_GRID, NECRONOMICON_PALETTE)
    book_cast = render_grid(NECRONOMICON_OPEN_CAST_GRID, NECRONOMICON_PALETTE)
    book_afterglow = render_grid(NECRONOMICON_OPEN_AFTERGLOW_GRID, NECRONOMICON_PALETTE)
    book_fallen = render_grid(NECRONOMICON_FALLEN_GRID, NECRONOMICON_PALETTE)

    # (0, 0) Icon preview: awakened diagonal open Necronomicon centered in 32x32 icon box with dark wisps
    sheet.alpha_composite(book_cast, (9, 10))
    _draw_pixels(sheet, 0, 0, [
        (13, 8, "U"), (14, 7, "V"), (15, 7, "V"),
        (19, 9, "F"), (20, 8, "U"), (21, 8, "V"),
        (23, 13, "F"), (24, 14, "U"), (24, 15, "V"),
        (9, 18, "V"), (10, 19, "U"), (12, 22, "V"), (13, 22, "U"),
        (20, 21, "V"), (21, 20, "U"),
    ])

    # Cohesive flowing dark-purple shadow aura wisps around the diagonal open book (strictly outside Master's silhouette, y <= 23!)
    idle_aura_a = [
        # Rising dark shadow curl above top-left / top arch
        (41, 7, "V"), (42, 6, "U"), (43, 6, "V"), (44, 5, "V"),
        # Rising dark shadow curl above open V-cleft
        (47, 8, "U"), (48, 7, "V"), (49, 6, "U"), (50, 6, "V"),
        # Trailing wisp to the right of open right wing
        (52, 12, "V"), (52, 13, "U"), (51, 16, "V"),
        # Under-book dark levitation mist beneath tilted cover & spine
        (39, 18, "V"), (40, 19, "U"), (41, 20, "V"),
        (47, 20, "U"), (48, 19, "V"), (49, 18, "V"),
    ]
    idle_aura_b = [
        # Shifted smoothly upward/right to animate flowing dark aura!
        (42, 7, "U"), (43, 6, "V"), (44, 6, "U"), (45, 5, "V"),
        (48, 8, "V"), (49, 7, "U"), (50, 6, "V"), (51, 5, "V"),
        (52, 11, "U"), (52, 14, "V"), (51, 17, "U"),
        (39, 19, "V"), (40, 20, "U"), (41, 21, "V"),
        (46, 21, "V"), (47, 20, "U"), (48, 19, "V"),
    ]

    # Idle frames: (1, 0) at (38, 8) and (2, 1) at (38, 9) — ZERO overlap with Master's crown (x<=38, y<=11) & face (x<=37)!
    sheet.alpha_composite(book_idle, (0 * CELL_SIZE + 38, 1 * CELL_SIZE + 8))
    _draw_pixels(sheet, 1, 0, idle_aura_a)

    sheet.alpha_composite(book_idle, (1 * CELL_SIZE + 38, 1 * CELL_SIZE + 9))
    _draw_pixels(sheet, 1, 1, idle_aura_b)

    sheet.alpha_composite(book_idle, (0 * CELL_SIZE + 38, 2 * CELL_SIZE + 8))
    _draw_pixels(sheet, 2, 0, idle_aura_a)

    sheet.alpha_composite(book_idle, (1 * CELL_SIZE + 38, 2 * CELL_SIZE + 9))
    _draw_pixels(sheet, 2, 1, idle_aura_b)

    # Run frames: (3, 0..3) — hovers smoothly reclined in front of Master (x=38..51, y=8..20)
    run_y = (8, 9, 8, 9)
    run_auras = (
        idle_aura_a,
        idle_aura_b,
        [(41, 7, "U"), (42, 6, "V"), (48, 7, "V"), (49, 7, "U"), (52, 12, "V"), (52, 13, "U"), (40, 19, "V"), (48, 19, "U")],
        [(42, 8, "V"), (43, 7, "U"), (49, 8, "U"), (50, 7, "V"), (52, 11, "U"), (51, 16, "V"), (39, 20, "U"), (47, 20, "V")],
    )
    for col in range(4):
        sheet.alpha_composite(book_idle, (col * CELL_SIZE + 38, 3 * CELL_SIZE + run_y[col]))
        _draw_pixels(sheet, 3, col, run_auras[col])

    # Attack frames (row 10, auto-detected 'shot' casting pose):
    # Master's outstretched hand is at x=39..41, y=18..19 — sits cleanly under the bottom-left tilted cover of the grimoire at (38, 7)!
    # Open V-cleft faces UP-RIGHT (x=45..51, y=7..12), so dark light surges out of the open pages into a Dark Energy Orb firing right!

    # Frame 0 (10, 0): Book lifts to y=7, cover eye snaps open, dark purple/green tendrils surge from the open V-pages!
    sheet.alpha_composite(book_awaken, (0 * CELL_SIZE + 38, 10 * CELL_SIZE + 7))
    _draw_pixels(sheet, 10, 0, [
        (42, 6, "V"), (43, 5, "U"), (44, 5, "F"), (45, 4, "V"),
        (47, 7, "U"), (48, 6, "G"), (49, 6, "F"), (50, 7, "U"),
        (52, 10, "U"), (52, 11, "G"), (52, 12, "F"),
        (40, 18, "V"), (41, 19, "U"), (47, 19, "U"), (48, 18, "V"),
    ])

    # Frame 1 (10, 1): Master extends hand beneath grimoire; eye blazes wide open; dark light surges up-right out of the open pages
    # and condenses a swirling Dark Energy Orb right above/in front of the open V-cleft (x=47..51, y=4..8)!
    sheet.alpha_composite(book_cast, (1 * CELL_SIZE + 38, 10 * CELL_SIZE + 7))
    _draw_pixels(sheet, 10, 1, [
        # Dark arcane wisps rising off top-left & spine
        (41, 6, "V"), (42, 5, "U"), (43, 4, "F"),
        (47, 19, "U"), (48, 18, "V"),
        # Dark energy stream rising from open V-pages (x=46..49, y=8..10) into condensing Dark Energy Orb (x=47..51, y=4..8)!
        (46, 9, "F"), (47, 9, "W"), (48, 9, "G"), (49, 9, "F"),
        (48, 4, "U"), (49, 4, "F"), (50, 4, "G"),
        (47, 5, "F"), (48, 5, "V"), (49, 5, "N"), (50, 5, "V"), (51, 5, "F"),
        (47, 6, "W"), (48, 6, "N"), (49, 6, "N"), (50, 6, "N"), (51, 6, "U"),
        (47, 7, "F"), (48, 7, "V"), (49, 7, "N"), (50, 7, "V"), (51, 7, "F"),
        (48, 8, "G"), (49, 8, "W"), (50, 8, "F"),
        # Inward energy draw-in sparks
        (46, 3, "U"), (51, 3, "G"), (52, 6, "U"), (52, 9, "E"),
    ])

    # Frame 2 (10, 2): Full cast! Blazing eye + dark light burst from open pages launching larger Dark Energy Orb rightward!
    sheet.alpha_composite(book_cast, (2 * CELL_SIZE + 37, 10 * CELL_SIZE + 7))
    _draw_pixels(sheet, 10, 2, [
        # Eldritch wisps off top-left cover (x >= 40 so zero crown overlap!)
        (40, 6, "U"), (41, 5, "F"), (42, 4, "U"),
        (46, 19, "F"), (47, 18, "U"),
        # Blazing dark-energy emission cone surging out of the open V-pages (x=44..47, y=7..10)
        (44, 8, "G"), (45, 8, "W"), (46, 8, "F"), (47, 8, "V"),
        (45, 9, "F"), (46, 9, "W"), (47, 9, "N"),
        (46, 10, "G"), (47, 10, "V"),
        # Launching Dark Energy Orb firing right-forward at front edge (x=47..52, y=4..10)!
        (49, 4, "V"), (50, 4, "F"), (51, 4, "G"),
        (48, 5, "F"), (49, 5, "V"), (50, 5, "V"), (51, 5, "F"), (52, 5, "G"),
        (47, 6, "U"), (48, 6, "V"), (49, 6, "N"), (50, 6, "N"), (51, 6, "N"), (52, 6, "F"),
        (47, 7, "F"), (48, 7, "V"), (49, 7, "N"), (50, 7, "G"), (51, 7, "N"), (52, 7, "W"),
        (47, 8, "U"), (48, 8, "V"), (49, 8, "N"), (50, 8, "N"), (51, 8, "N"), (52, 8, "F"),
        (48, 9, "F"), (49, 9, "V"), (50, 9, "V"), (51, 9, "F"), (52, 9, "U"),
        (49, 10, "G"), (50, 10, "F"), (51, 10, "V"),
        # Trailing dark arcane sparks
        (48, 3, "U"), (52, 3, "V"), (52, 11, "U"), (48, 11, "V"),
    ])

    # Frame 3 (10, 3): Recoil & afterglow — diagonal book settles to y=8, eye softens before closing, dark trail dissipates rightward
    sheet.alpha_composite(book_afterglow, (3 * CELL_SIZE + 38, 10 * CELL_SIZE + 8))
    _draw_pixels(sheet, 10, 3, [
        (41, 7, "V"), (42, 6, "U"),
        # Cohesive dissipating dark energy wake out of open V-pages
        (49, 6, "V"), (50, 6, "U"), (51, 6, "G"), (52, 6, "V"),
        (49, 7, "U"), (50, 7, "F"), (51, 7, "V"), (52, 7, "U"),
        (50, 8, "V"), (51, 8, "U"), (52, 9, "V"),
        (48, 19, "V"),
    ])

    # Death frames (row 13, cols 0..2): floating diagonal -> dropping as dark aura fades -> fallen shut on ground (y <= 23!)
    sheet.alpha_composite(book_idle, (0 * CELL_SIZE + 38, 13 * CELL_SIZE + 8))
    _draw_pixels(sheet, 13, 0, idle_aura_a)

    sheet.alpha_composite(book_idle, (1 * CELL_SIZE + 38, 13 * CELL_SIZE + 11))
    _draw_pixels(sheet, 13, 1, [(42, 10, "V"), (43, 9, "U"), (48, 11, "V")])

    sheet.alpha_composite(book_fallen, (2 * CELL_SIZE + 44, 13 * CELL_SIZE + 18))

    return sheet


def build_weapon_sheet(variant_name: str) -> Image.Image:
    if variant_name in LIGHTSABER_PALETTES:
        return build_lightsaber_sheet(variant_name)
    if variant_name == "HolySword":
        return build_hero_holy_sword_sheet()
    if variant_name == "Necronomicon":
        return build_necronomicon_sheet()
    if variant_name in FANTASY_SWORD_SPECS:
        return build_fantasy_sword_sheet(variant_name)
    all_choices = sorted(list(LIGHTSABER_PALETTES.keys()) + list(FANTASY_SWORD_SPECS.keys()) + ["Necronomicon"])
    raise ValueError(f"Unknown custom weapon variant '{variant_name}'. Choices: {all_choices}")


def build_lightsaber_sheet(variant_name: str) -> Image.Image:
    if variant_name not in LIGHTSABER_PALETTES:
        raise ValueError(f"Unknown lightsaber variant '{variant_name}'. Choices: {sorted(LIGHTSABER_PALETTES)}")

    palette = LIGHTSABER_PALETTES[variant_name]
    sheet = Image.new("RGBA", (SHEET_WIDTH, SHEET_HEIGHT), (0, 0, 0, 0))

    upright_hand = render_grid(LIGHTSABER_UPRIGHT_GRID, palette, fill_grip=False)
    upright_icon = render_grid(LIGHTSABER_UPRIGHT_GRID, palette, fill_grip=True)
    horiz_full = rotate_cw_90(upright_hand)

    # In active thrust/slash poses (8,1), (8,2), (9,3), Master's hand covers the pommel cap (leftmost 2px).
    horiz_in_fist = horiz_full.copy()
    for y in range(horiz_in_fist.height):
        for x in range(2):
            horiz_in_fist.putpixel((x, y), (0, 0, 0, 0))

    # (0, 0) Icon preview
    sheet.alpha_composite(upright_icon, (13, 7))

    # All upright in-hand cells
    for row, col, ox, oy in UPRIGHT_PLACEMENTS:
        sheet.alpha_composite(upright_hand, (col * CELL_SIZE + ox, row * CELL_SIZE + oy))

    # All horizontal cells
    for row, col, ox, oy, show_pommel in HORIZONTAL_PLACEMENTS:
        sprite = horiz_full if show_pommel else horiz_in_fist
        sheet.alpha_composite(sprite, (col * CELL_SIZE + ox, row * CELL_SIZE + oy))

    # (9, 2) Slash impact frame: glowing lightsaber crescent arc + horizontal glowing blade underneath!
    slash_arc = render_grid(LIGHTSABER_SLASH_ARC_GRID, palette)
    cell_x = 2 * CELL_SIZE
    cell_y = 9 * CELL_SIZE
    sheet.alpha_composite(slash_arc, (cell_x + 35, cell_y + 5))
    sheet.alpha_composite(horiz_in_fist, (cell_x + 34, cell_y + 16))

    return sheet


def build_comparison_preview(variants: List[str], preview_path: Path) -> None:
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import BuildMasterWeaponSprites as b

    base = b.composite_master_base()
    # Show: Icon closeup, Idle, Attack Windup, Attack Slash, Attack Follow-through, Run f1, Death f2
    poses = [
        ("icon", 0, 0, 10, 4, 24, 24, False),
        ("idle", 1, 0, 20, 2, 34, 26, True),
        ("windup", 9, 1, 20, 2, 34, 26, True),
        ("slash", 9, 2, 20, 2, 34, 26, True),
        ("follow", 9, 3, 20, 2, 34, 26, True),
        ("run", 3, 1, 20, 2, 34, 26, True),
        ("death", 13, 2, 20, 2, 34, 26, True),
    ]
    zoom = 6
    pad = 10
    col_widths = [w * zoom for _, _, _, _, _, w, _, _ in poses]
    row_h = 26 * zoom
    total_w = sum(col_widths) + pad * (len(poses) + 1)
    total_h = len(variants) * (row_h + pad) + pad
    canvas = Image.new("RGBA", (total_w, total_h), (24, 28, 40, 255))

    for ri, name in enumerate(variants):
        w_sheet = build_weapon_sheet(name)
        comp = base.copy()
        comp.alpha_composite(w_sheet)
        y = pad + ri * (row_h + pad)
        x = pad
        for _, r, c, cx, cy, cw, ch, on_master in poses:
            src = comp if on_master else w_sheet
            crop = src.crop((c * 64 + cx, r * 64 + cy, c * 64 + cx + cw, r * 64 + cy + ch))
            big = crop.resize((cw * zoom, ch * zoom), Image.NEAREST)
            bg_h = row_h
            bg = Image.new("RGBA", (cw * zoom, bg_h), (38, 44, 62, 255))
            canvas.paste(bg, (x, y))
            canvas.alpha_composite(big, (x, y + (bg_h - ch * zoom) // 2))
            x += cw * zoom + pad

    preview_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(preview_path)


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate custom PixelFantasy-compatible weapon sprite sheets.")
    parser.add_argument(
        "--variant",
        type=str,
        default="all",
        help="Variant name (Lightsaber*, DemonicSword, HolySword), comma-separated list, or 'all'.",
    )
    parser.add_argument("--preview", type=str, help="Optional path to save a zoomed comparison preview PNG.")
    args = parser.parse_args()

    all_variants = list(LIGHTSABER_PALETTES.keys()) + list(FANTASY_SWORD_SPECS.keys()) + ["Necronomicon"]
    variants = all_variants if args.variant == "all" else [v.strip() for v in args.variant.split(",") if v.strip()]
    CUSTOM_WEAPONS_DIR.mkdir(parents=True, exist_ok=True)
    for name in variants:
        sheet = build_weapon_sheet(name)
        out_path = CUSTOM_WEAPONS_DIR / f"{name}.png"
        sheet.save(out_path)
        print(f"Saved custom PixelFantasy weapon sheet: {out_path}")

    if args.preview:
        build_comparison_preview(variants, Path(args.preview))
        print(f"Saved preview: {args.preview}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
