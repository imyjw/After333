#!/usr/bin/env python3
"""
Auto-generates 512x512 Master weapon animation sheets directly from the PixelFantasy
PixelHeroes sprite layers so Master's weapon can be swapped with 0% quality loss
(exact 12x NEAREST integer scale, 16px bottom margin, pixel-identical to Assets/Unit/Master/).

Usage examples:
  py -3 Tools/Art/BuildMasterWeaponSprites.py --list-weapons
  py -3 Tools/Art/BuildMasterWeaponSprites.py --verify-master
  py -3 Tools/Art/BuildMasterWeaponSprites.py --weapon IronSword --card-id IronSword
  py -3 Tools/Art/BuildMasterWeaponSprites.py --weapon Bow --card-id HuntingBow --attack-mode shot --preview TempBuild/bow_preview.png
  py -3 Tools/Art/BuildMasterWeaponSprites.py --weapon ArchStaff --card-id ArchStaff --attack-mode jab
"""

from __future__ import annotations

import argparse
import os
import sys
from pathlib import Path
from typing import Dict, List, Optional, Tuple

from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[2]
PIXEL_HEROES_SPRITES_DIR = (
    REPO_ROOT
    / "Assets"
    / "PixelFantasy"
    / "PixelHeroes"
    / "FantasyHeroes"
    / "Sprites"
)
MASTER_UNIT_DIR = REPO_ROOT / "Assets" / "Unit" / "Master"
MASTER_WEAPONS_ROOT = MASTER_UNIT_DIR / "Weapons"
CUSTOM_WEAPONS_DIR = REPO_ROOT / "Tools" / "Art" / "CustomWeapons"

# Exact composite order from PixelFantasy SpriteCollection.asset for the current Master character.
MASTER_BASE_LAYERS: Tuple[str, ...] = (
    "Body/Human.png",
    "Armor/King.png",
    "Head/Human.png",
    "Eyes/Human.png",
    "Helmet/King.png",
    "Arms/Human.png",
    "Bracers/King.png",
)

SHEET_WIDTH = 576
SHEET_HEIGHT = 928
CELL_SIZE = 64
SCALE_FACTOR = 12  # 64 * 12 = 768; placed at (-128, 208) -> center x=256, foot y=496 (16px bottom margin)
FRAME_SIZE = 512
DEFAULT_OFFSET_X = -128
DEFAULT_OFFSET_Y = 208
TARGET_FOOT_Y = 496  # 512 - 16px bottom margin


def normalize_weapon_lookup_key(name: str) -> str:
    # Handles the Cyrillic capital 'С' in PixelFantasy's "Сrossbow.png" cleanly.
    cleaned = name.strip()
    if cleaned.lower().endswith(".png"):
        cleaned = cleaned[:-4]
    cleaned = cleaned.replace("\u0421", "C").replace("\u0441", "c")
    return cleaned.lower()


def discover_weapons() -> Dict[str, Tuple[str, Path]]:
    weapons: Dict[str, Tuple[str, Path]] = {}
    for folder in ("Weapon", "Firearm"):
        folder_path = PIXEL_HEROES_SPRITES_DIR / folder
        if not folder_path.is_dir():
            continue
        for entry in sorted(folder_path.iterdir()):
            if entry.suffix.lower() != ".png":
                continue
            key = normalize_weapon_lookup_key(entry.stem)
            weapons[key] = (f"{folder}/{entry.name}", entry)
    if CUSTOM_WEAPONS_DIR.is_dir():
        for entry in sorted(CUSTOM_WEAPONS_DIR.iterdir()):
            if entry.suffix.lower() != ".png":
                continue
            key = normalize_weapon_lookup_key(entry.stem)
            weapons[key] = (f"CustomWeapons/{entry.name}", entry)
    return weapons


def resolve_weapon_path(weapon_name: str) -> Tuple[str, Path]:
    explicit = Path(weapon_name)
    if explicit.is_file():
        return explicit.name, explicit
    weapons = discover_weapons()
    key = normalize_weapon_lookup_key(weapon_name)
    if key in weapons:
        return weapons[key]
    raise FileNotFoundError(
        f"Weapon '{weapon_name}' not found under {PIXEL_HEROES_SPRITES_DIR / 'Weapon'} or Firearm. "
        "Run with --list-weapons to inspect available names."
    )


def composite_master_base() -> Image.Image:
    sheet = Image.new("RGBA", (SHEET_WIDTH, SHEET_HEIGHT), (0, 0, 0, 0))
    for rel in MASTER_BASE_LAYERS:
        layer_path = PIXEL_HEROES_SPRITES_DIR / rel
        if not layer_path.is_file():
            raise FileNotFoundError(f"Missing Master base layer: {layer_path}")
        layer = Image.open(layer_path).convert("RGBA")
        sheet.alpha_composite(layer)
    return sheet


def composite_master_with_weapon(weapon_path: Path) -> Tuple[Image.Image, Image.Image]:
    base_sheet = composite_master_base()
    weapon_sheet = Image.open(weapon_path).convert("RGBA")
    if weapon_sheet.size != (SHEET_WIDTH, SHEET_HEIGHT):
        raise ValueError(
            f"Unexpected weapon sheet size {weapon_sheet.size} for {weapon_path}; expected {(SHEET_WIDTH, SHEET_HEIGHT)}."
        )
    combined = base_sheet.copy()
    combined.alpha_composite(weapon_sheet)
    return combined, weapon_sheet


def has_cell_pixels(sheet: Image.Image, row: int, col: int) -> bool:
    cell = sheet.crop((col * CELL_SIZE, row * CELL_SIZE, (col + 1) * CELL_SIZE, (row + 1) * CELL_SIZE))
    return cell.getbbox() is not None


def detect_attack_mode(weapon_sheet: Image.Image, weapon_label: str, requested_mode: str) -> str:
    if requested_mode != "auto":
        return requested_mode
    lower_label = weapon_label.lower()
    if has_cell_pixels(weapon_sheet, 10, 0) and has_cell_pixels(weapon_sheet, 10, 2):
        return "shot"
    if "firearm/" in lower_label and has_cell_pixels(weapon_sheet, 11, 0):
        return "fire"
    if any(token in lower_label for token in ("spear", "lance", "halberd", "trident", "pike", "staff", "wand")):
        if has_cell_pixels(weapon_sheet, 8, 2):
            return "jab"
    if has_cell_pixels(weapon_sheet, 9, 2):
        return "slash"
    if has_cell_pixels(weapon_sheet, 8, 2):
        return "jab"
    return "slash"


def render_cell_to_frame(
    sheet: Image.Image,
    row: int,
    col: int,
    offset_x: int = DEFAULT_OFFSET_X,
    offset_y: int = DEFAULT_OFFSET_Y,
    align_foot_y: Optional[int] = None,
    foot_reference_sheet: Optional[Image.Image] = None,
) -> Image.Image:
    cell = sheet.crop((col * CELL_SIZE, row * CELL_SIZE, (col + 1) * CELL_SIZE, (row + 1) * CELL_SIZE))
    resolved_oy = offset_y
    if align_foot_y is not None:
        ref_sheet = foot_reference_sheet if foot_reference_sheet is not None else sheet
        ref_cell = ref_sheet.crop((col * CELL_SIZE, row * CELL_SIZE, (col + 1) * CELL_SIZE, (row + 1) * CELL_SIZE))
        ref_bbox = ref_cell.getbbox()
        if ref_bbox is not None:
            resolved_oy = align_foot_y - ref_bbox[3] * SCALE_FACTOR

    scaled = cell.resize((CELL_SIZE * SCALE_FACTOR, CELL_SIZE * SCALE_FACTOR), Image.NEAREST)
    frame = Image.new("RGBA", (FRAME_SIZE, FRAME_SIZE), (0, 0, 0, 0))
    frame.alpha_composite(scaled, (offset_x, resolved_oy))
    return frame


def fill_silhouette(frame: Image.Image, rgba: Tuple[int, int, int, int]) -> Image.Image:
    out = Image.new("RGBA", frame.size, (0, 0, 0, 0))
    alpha = frame.getchannel("A")
    solid = Image.new("RGBA", frame.size, rgba)
    out.paste(solid, (0, 0), alpha)
    return out


def pack_strip(frames: List[Image.Image]) -> Image.Image:
    strip = Image.new("RGBA", (FRAME_SIZE * len(frames), FRAME_SIZE), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        strip.alpha_composite(frame, (index * FRAME_SIZE, 0))
    return strip


def build_all_strips(
    combined_sheet: Image.Image,
    base_sheet: Image.Image,
    attack_mode: str,
) -> Dict[str, Image.Image]:
    # 1. Idle (2 frames): (1, 0), (2, 1)
    idle_frames = [
        render_cell_to_frame(combined_sheet, 1, 0),
        render_cell_to_frame(combined_sheet, 2, 1),
    ]

    # 2. Run (4 frames): (3, 0..3)
    run_frames = [render_cell_to_frame(combined_sheet, 3, col) for col in range(4)]

    # 3. Attack (4 frames): aligned to TARGET_FOOT_Y based on Master's body feet so grounded poses never bob downward.
    if attack_mode == "shot":
        attack_coords = [(10, 0), (10, 1), (10, 2), (10, 3)]
    elif attack_mode == "jab":
        attack_coords = [(1, 0), (8, 0), (8, 1), (8, 2)]
    elif attack_mode == "fire":
        attack_coords = [(1, 0), (11, 0), (11, 1), (1, 0)]
    else:  # slash (matches Assets/Unit/Master/Attack.png)
        attack_coords = [(1, 0), (9, 1), (9, 2), (9, 3)]

    attack_frames = [
        render_cell_to_frame(
            combined_sheet,
            row,
            col,
            align_foot_y=TARGET_FOOT_Y,
            foot_reference_sheet=combined_sheet,
        )
        for row, col in attack_coords
    ]

    # 4. BeAttacked (2 frames): red silhouette recoil matching Assets/Unit/Master/BeAttacked.png
    be_f0 = fill_silhouette(
        render_cell_to_frame(combined_sheet, 1, 0, offset_x=DEFAULT_OFFSET_X - 64, offset_y=DEFAULT_OFFSET_Y),
        (255, 0, 0, 255),
    )
    be_f1 = fill_silhouette(idle_frames[0], (255, 0, 0, 255))
    be_attacked_frames = [be_f0, be_f1]

    # 5. Death (5 frames): exact offsets + white fadeout frames matching Assets/Unit/Master/Death.png
    death_f0 = render_cell_to_frame(combined_sheet, 1, 0, offset_x=DEFAULT_OFFSET_X, offset_y=205)
    death_f1 = render_cell_to_frame(combined_sheet, 13, 1, offset_x=DEFAULT_OFFSET_X, offset_y=204)
    death_f2 = render_cell_to_frame(combined_sheet, 13, 2, offset_x=DEFAULT_OFFSET_X, offset_y=200)
    death_white = fill_silhouette(death_f2, (255, 255, 255, 255))
    death_frames = [death_f0, death_f1, death_f2, death_white, death_white.copy()]

    return {
        "Idle.png": pack_strip(idle_frames),
        "Attack.png": pack_strip(attack_frames),
        "Run.png": pack_strip(run_frames),
        "BeAttacked.png": pack_strip(be_attacked_frames),
        "Death.png": pack_strip(death_frames),
    }


def save_preview_contact_sheet(strips: Dict[str, Image.Image], preview_path: Path) -> None:
    order = ["Idle.png", "Attack.png", "Run.png", "BeAttacked.png", "Death.png"]
    thumb = 160
    pad = 12
    max_cols = max(strips[name].width // FRAME_SIZE for name in order)
    canvas = Image.new(
        "RGBA",
        (max_cols * (thumb + pad) + pad, len(order) * (thumb + pad) + pad),
        (28, 32, 44, 255),
    )
    for row_idx, name in enumerate(order):
        strip = strips[name]
        count = strip.width // FRAME_SIZE
        for col_idx in range(count):
            cell = strip.crop((col_idx * FRAME_SIZE, 0, (col_idx + 1) * FRAME_SIZE, FRAME_SIZE))
            cell_small = cell.resize((thumb, thumb), Image.NEAREST)
            x = pad + col_idx * (thumb + pad)
            y = pad + row_idx * (thumb + pad)
            bg = Image.new("RGBA", (thumb, thumb), (42, 48, 64, 255))
            canvas.paste(bg, (x, y))
            canvas.alpha_composite(cell_small, (x, y))
    preview_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(preview_path)


def verify_against_existing_master() -> int:
    master_full = Image.open(MASTER_UNIT_DIR / "Master.png").convert("RGBA")
    m1 = master_full.resize((SHEET_WIDTH, SHEET_HEIGHT), Image.NEAREST)
    base_sheet = composite_master_base()
    strips = build_all_strips(m1, base_sheet, attack_mode="slash")

    total_diff = 0
    for filename, generated in strips.items():
        existing_path = MASTER_UNIT_DIR / filename
        existing = Image.open(existing_path).convert("RGBA")
        if generated.size != existing.size:
            print(f"[FAIL] {filename}: size mismatch {generated.size} vs {existing.size}")
            return 1
        diff = sum(1 for a, b in zip(generated.getdata(), existing.getdata()) if a != b)
        total_diff += diff
        status = "PASS" if diff == 0 else "DIFF"
        print(f"[{status}] {filename}: size={generated.size}, diff_pixels={diff}")
    return 0 if total_diff == 0 else 1


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate PixelFantasy Master weapon animation sheets.")
    parser.add_argument("--list-weapons", action="store_true", help="List all available PixelFantasy weapon names.")
    parser.add_argument("--verify-master", action="store_true", help="Verify 0-pixel-diff reproduction of Assets/Unit/Master/*.png.")
    parser.add_argument("--weapon", type=str, help="PixelFantasy weapon name (e.g. IronSword, Bow, ArchStaff, Crossbow) or PNG path.")
    parser.add_argument("--card-id", type=str, help="Weapon card id / output folder name under Assets/Unit/Master/Weapons/<card-id>/.")
    parser.add_argument(
        "--attack-mode",
        choices=("auto", "slash", "jab", "shot", "fire"),
        default="auto",
        help="Animation row to use for Attack.png (default: auto-detected from weapon sheet).",
    )
    parser.add_argument("--out-dir", type=str, help="Custom output directory (overrides Assets/Unit/Master/Weapons/<card-id>).")
    parser.add_argument("--preview", type=str, help="Optional path to save a contact-sheet preview PNG.")
    args = parser.parse_args()

    if args.list_weapons:
        weapons = discover_weapons()
        for key, (label, _) in sorted(weapons.items()):
            print(f"{label[:-4]}")
        print(f"Total: {len(weapons)} weapons")
        return 0

    if args.verify_master:
        return verify_against_existing_master()

    if not args.weapon:
        parser.error("--weapon is required unless --list-weapons or --verify-master is specified.")

    weapon_label, weapon_path = resolve_weapon_path(args.weapon)
    card_id = args.card_id or weapon_path.stem.replace("\u0421", "C")
    out_dir = Path(args.out_dir) if args.out_dir else (MASTER_WEAPONS_ROOT / card_id)

    base_sheet = composite_master_base()
    combined_sheet, weapon_sheet = composite_master_with_weapon(weapon_path)
    attack_mode = detect_attack_mode(weapon_sheet, weapon_label, args.attack_mode)
    strips = build_all_strips(combined_sheet, base_sheet, attack_mode=attack_mode)

    out_dir.mkdir(parents=True, exist_ok=True)
    for filename, strip in strips.items():
        strip.save(out_dir / filename)

    if args.preview:
        save_preview_contact_sheet(strips, Path(args.preview))

    print(f"Generated Master weapon sheets for '{card_id}' using {weapon_label} (attack_mode={attack_mode}) -> {out_dir}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
