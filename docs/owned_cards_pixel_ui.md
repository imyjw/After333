# Owned Cards Pixel Layout

The collection uses the same teal/gold button artwork as GameStart. The pixel layout implementation preserved card rules, upgrade costs, account requests, pagination and the six-column/two-row list. Current upgrade prices were separately revised on 2026-10-01, with target Lv.2 adjusted from 5/5 to 6/6 on 2026-10-02; see the [target-level cost table](meta_rules.md#card-upgrade-costs). The list/detail requirements and green upgrade border use the shared cost rule.

## Apply

The editor applies layout version 1 once after compiling the new scripts.
If OwnedCards is open with unsaved edits, the scene is marked dirty rather than
silently saving those edits. Save the scene after inspecting the result.
To deliberately reset the design, use
`Tools > Project333 > Owned Cards > Apply Pixel Collection Layout`.
Do not use Create Owned Cards Scene to update an existing scene.

## Inspector Editing

- `OwnedCardsPanel`: collection position and overall size.
- `CardGridRoot > OwnedCardsResponsiveGrid`: maximum slot size and spacing.
  The component fits all 12 slots inside the available rectangle, both in edit
  mode and Play mode. GridLayoutGroup cell size is consequently driven by it.
- `CardSlot_00` through `CardSlot_07`: artwork, caption (stars/copies) and `CopyBar` (4×2 since 2026-12-02; saved `CardSlot_08..11` are hidden at runtime).
- `DetailPanel`: overall detail area.
- `DetailArtworkImage`: spell image inside `TriangleStage` (units/buildings use the sibling `IdleVisual`).
- `DetailOwnershipText`: owned-copy progress line above `CopyProgressBar`.
- `DetailInfoScroll/Viewport/DetailMetaText`: metadata/effect typography.
  Height follows the text's preferred height; scroll the viewport to read long text.
- `UpgradeButton`: remains outside the scrolling area.
- `HeaderPanel/BackButton`: uses the shared pixel menu sprite.

Typography is authored once. Account refreshes and entering Play mode do not
reset the collection's authored font or font size. Dynamic text (card stats,
wallet balance, upgrade availability) is still refreshed from game/account data.
The existing green upgrade-ready outline and gold selection background are kept.

## Current detail behavior (2026-12-02)

The gallery opens the landscape card window (rarity background, two-tier triangle with Idle animation or spell image, type-specific stat cells, scrollable rules, Level Up button and ‹ › card arrows). The former artwork flip table was retired on 2026-12-02. `DetailArtworkImage` now holds the spell image inside `TriangleStage`, and `DetailOwnershipText` shows the owned-copy progress line. See [owned_cards_ui.md](owned_cards_ui.md) for the current layout, input and data rules. Collection styling remains separate from the shared notice theme in [notice_ui.md](notice_ui.md).