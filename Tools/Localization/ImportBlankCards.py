#!/usr/bin/env python3
"""
Batch-import text-free blank card artwork from Tools/Localization/Inbox/ into
Assets/Project333/Resources/Project333/CardArtwork/<CanonicalCardId>.png.

Usage:
    py Tools/Localization/ImportBlankCards.py            # import Inbox + show progress report
    py Tools/Localization/ImportBlankCards.py --status   # report only (no file changes)
    py Tools/Localization/ImportBlankCards.py --clean-inbox  # remove matched files from Inbox after import
"""

from __future__ import annotations

import argparse
import json
import os
import re
import sys
import uuid
from collections import defaultdict
from pathlib import Path
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[2]
CARDS_JSON = REPO_ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "Data" / "cards.json"
ARTWORK_DIR = REPO_ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "CardArtwork"
LOC_DIR = REPO_ROOT / "Assets" / "Project333" / "Resources" / "Project333" / "Localization"
INBOX_DIR = REPO_ROOT / "Tools" / "Localization" / "Inbox"
TEMPLATE_META = ARTWORK_DIR / "Cerberus.png.meta"
SPECIAL_NON_CARD_ART = {"OpponentCardBack", "OpponentCardBack2", "TrapHidden"}

TARGET_SIZE = (768, 1024)
SUPPORTED_EXTS = {".png", ".jpg", ".jpeg", ".webp"}


def normalize_key(text: str) -> str:
    return re.sub(r"[\s_\-:]+", "", text.strip().lower())


def load_cards():
    with open(CARDS_JSON, "r", encoding="utf-8") as f:
        data = json.load(f)
    cards = data.get("Cards", data.get("cards", data)) if isinstance(data, dict) else data
    active = []
    lookup: dict[str, dict] = {}
    for c in cards:
        cid = c["id"].strip()
        # Exclude inactive non-draft/non-reward cards that also have no artwork
        has_orig_art = any(
            p.stem.lower() == cid.lower() for p in ARTWORK_DIR.glob("*.png")
        )
        is_active = (
            c.get("includeInDraft") is not False
            or c.get("includeInRewards") is not False
            or has_orig_art
        )
        if is_active:
            active.append(c)
        lookup[cid.lower()] = c
        lookup[normalize_key(cid)] = c
        dn = c.get("displayName", "")
        if dn:
            lookup[dn.strip().lower()] = c
            lookup[normalize_key(dn)] = c

    # Register Master special card artwork so Inbox/Master.png maps cleanly.
    master_card = {"id": "Master", "displayName": "마스터", "affiliation": "Neutral"}
    lookup["master"] = master_card
    lookup["마스터"] = master_card
    return active, lookup


def ensure_sprite_meta(png_path: Path, template_text: str) -> bool:
    meta_path = Path(str(png_path) + ".meta")
    if meta_path.exists():
        return False
    lines = template_text.splitlines()
    lines[1] = f"guid: {uuid.uuid4().hex}"
    meta_path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    return True


def import_inbox(lookup: dict[str, dict], clean_inbox: bool) -> tuple[int, list[str]]:
    INBOX_DIR.mkdir(parents=True, exist_ok=True)
    ARTWORK_DIR.mkdir(parents=True, exist_ok=True)
    template_text = TEMPLATE_META.read_text(encoding="utf-8")

    imported = 0
    unmatched: list[str] = []

    files = sorted(
        p for p in INBOX_DIR.iterdir()
        if p.is_file() and p.suffix.lower() in SUPPORTED_EXTS
    )
    for src in files:
        stem = src.stem
        card = lookup.get(stem.lower()) or lookup.get(normalize_key(stem))
        if card is None:
            unmatched.append(src.name)
            continue

        canonical_id = card["id"].strip()
        im = Image.open(src).convert("RGBA")
        w, h = im.size
        aspect = w / h
        if abs(aspect - 0.75) > 0.03:
            print(f"[WARN] {src.name} -> {canonical_id}: unexpected aspect {w}x{h} ({aspect:.3f}, expected 0.750)")
        if (w, h) != TARGET_SIZE:
            im = im.resize(TARGET_SIZE, Image.LANCZOS)

        dst = ARTWORK_DIR / f"{canonical_id}.png"
        # On Windows case-insensitive FS, two-step rename mismatched-case file + .meta first.
        if dst.exists():
            actual = next((p for p in ARTWORK_DIR.iterdir() if p.name.lower() == dst.name.lower()), None)
            if actual is not None and actual.name != dst.name:
                tmp = ARTWORK_DIR / (actual.name + ".__casetmp")
                actual.rename(tmp)
                tmp.rename(dst)
                actual_meta = Path(str(actual) + ".meta")
                if actual_meta.exists():
                    tmp_meta = Path(str(actual_meta) + ".__casetmp")
                    actual_meta.rename(tmp_meta)
                    tmp_meta.rename(Path(str(dst) + ".meta"))

        im.save(dst, format="PNG", optimize=True)
        meta_created = ensure_sprite_meta(dst, template_text)
        status_note = "new .meta" if meta_created else "kept .meta"
        print(f"[OK] {src.name} -> CardArtwork/{canonical_id}.png ({TARGET_SIZE[0]}x{TARGET_SIZE[1]}, {status_note})")
        imported += 1

        if clean_inbox:
            src.unlink()

    return imported, unmatched


def load_registered_ids(lang: str) -> set[str]:
    path = LOC_DIR / f"cards_{lang}.json"
    if not path.exists():
        return set()
    data = json.loads(path.read_text(encoding="utf-8"))
    return {entry["id"].strip() for entry in data.get("cards", []) if entry.get("id")}


def print_status(active_cards: list[dict]) -> None:
    blank_exact = {p.stem for p in ARTWORK_DIR.glob("*.png") if p.stem not in SPECIAL_NON_CARD_ART}
    ko_ids = load_registered_ids("ko")
    en_ids = load_registered_ids("en")

    done_all = [c for c in active_cards if c["id"] in blank_exact and c["id"] in ko_ids and c["id"] in en_ids]
    missing_blank_by_aff: dict[str, list[str]] = defaultdict(list)
    missing_json: list[str] = []

    for c in active_cards:
        cid = c["id"]
        aff = c.get("affiliation", "Unknown")
        if cid not in blank_exact:
            missing_blank_by_aff[aff].append(f"{cid} ({c.get('displayName', '')})")
        elif cid not in ko_ids or cid not in en_ids:
            missing_json.append(f"{cid} (ko={'O' if cid in ko_ids else 'X'}, en={'O' if cid in en_ids else 'X'})")

    print("\n=== After333 Multilingual Card Progress ===")
    print(f"Active cards: {len(active_cards)}")
    print(f"Complete (Blank PNG + KO + EN): {len(done_all)} / {len(active_cards)}")
    print(f"Blank PNG present: {len(blank_exact)} / {len(active_cards)}")
    print(f"JSON entries: KO={len(ko_ids)}, EN={len(en_ids)}")

    if missing_json:
        print(f"\nBlank PNG ready, waiting for JSON ({len(missing_json)}):")
        for item in missing_json:
            print(f"  - {item}")

    order = ["Neutral", "Murim", "ScienceCivilization", "Fantasy"]
    total_missing = sum(len(v) for v in missing_blank_by_aff.values())
    print(f"\nRemaining Blank PNGs ({total_missing}):")
    for aff in order:
        items = missing_blank_by_aff.get(aff, [])
        print(f"  [{aff}] ({len(items)}): " + (", ".join(items[:8]) + (" ..." if len(items) > 8 else "") if items else "ALL DONE!"))


def main() -> int:
    parser = argparse.ArgumentParser(description="Import blank card artwork and report multilingual card progress.")
    parser.add_argument("--status", action="store_true", help="Print progress status without importing Inbox.")
    parser.add_argument("--clean-inbox", action="store_true", help="Delete matched source files from Inbox after import.")
    args = parser.parse_args()

    active_cards, lookup = load_cards()
    INBOX_DIR.mkdir(parents=True, exist_ok=True)

    if not args.status:
        imported, unmatched = import_inbox(lookup, clean_inbox=args.clean_inbox)
        print(f"\nImported {imported} blank card image(s) from {INBOX_DIR}.")
        if unmatched:
            print(f"[WARN] Unmatched files in Inbox ({len(unmatched)}):")
            for name in unmatched:
                print(f"  - {name}")

    print_status(active_cards)
    return 0


if __name__ == "__main__":
    sys.exit(main())
