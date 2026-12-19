# Owned card collection screen

Current behavior updated 2026-10-01. Dated validation sections below describe checks performed for the corresponding change, not a new app/device run.

## Player flow

- Direct card copy purchase (2026-12-13, CC-20261213-03): the detail window shows `카드 구매 · 장당 골드 N` under the copy bar for reward-eligible cards (not in the tutorial). It opens a purchase window with the remaining copies needed for Lv.3, a `[−] N장 [+] [최대]` quantity, the total and current gold, and `구매`/`취소`. `최대` is the smaller of the remaining need and what the gold can pay for. A card that already has every copy shows `Lv.3 카드 모두 모음` (disabled). Prices and costs come from the server economy config; the server decides the result.
- Collection screen (2026-12-02): the left area shows 4×2 cards per page (8) with civilization tabs `전체 / 판타지 / 무림 / 과학문명 / 중립`, an owned count `보유 N / M종` for the current tab, a filter popup and page dots with `판타지 2 / 5`; the right panel shows the current run deck (read-only). See "Collection screen rework (2026-12-02)".
- Existing catalog ordering and visibility are preserved, including cards not yet owned. Each card keeps its level/copy progress and the green border for upgrade readiness.
- Selecting a card opens a centered detail window. The initial collection load, account refresh, and background operation recovery never open this window automatically.
- The window uses the landscape layout described in "Landscape card window (2026-12-02)" below: rarity-colored background, two-tier triangle with the Idle animation or spell image, level, affiliation/race, owned-copy bar, type-specific stat cells, scrollable card rules and the Level Up button.
- Close, the dimmed area outside the window, or Escape/Android Back dismisses the window. A subsequent Back returns to the start screen through the existing navigation handler. Card/window contents intercept input; the gallery and header cannot be selected behind the window.
- Closing the window does not cancel an upgrade request. Its originally selected card ID remains fixed. Account/collection updates continue to arrive and update the gallery and any currently viewed card. Hidden detail windows remain hidden.

## Implementation

`OwnedCardsSceneController.Layout.cs` shares the gallery/modal layout between runtime scene entry and the existing editor materialization path. Existing serialized detail/card/upgrade references are retained; the detail panel is reparented under `CardDetailModal` rather than destroyed. Runtime activation converts the existing scene without a manual scene-rebuild step.

The existing teal/cream/gold styling, embedded Korean fonts, card artwork and safe-area/scaler setup are reused. `OwnedCardsResponsiveGrid` fits exactly 6 by 2 cells. The centered detail window is bounded to 1360 by 920 reference units and shrinks to the available safe area. Long effect descriptions use a masked vertical ScrollRect.

The global settings controller owns Escape/Android Back ordering, so a single input closes the detail window without also leaving the scene. The editor visual builder applies the shared layout last and does not automatically overwrite an already authored collection layout.

Upgrade prices, eligibility, per-card schedules, server authority, request IDs, atomic transactions and silent recovery remain governed by `meta_rules.md` and `account_operation_retries.md`. The current shared cost rule (max Lv.3, 2026-12-01) displays 3/33/333 copies and the same account Resource Gold for target Lv.1/2/3; the affordability border and Upgrade button use that same requirement.

## Initial modal validation (2026-09-26)

Final runtime compilation passed. An isolated Unity 6000.3.12f1 project compiled the actual runtime sources and loaded a copy of the actual OwnedCards scene, catalog and artwork. All 11 tests passed (10 EditMode cases plus a native PlayMode rendering/interaction case). Checked 1920x1080 and 2400x1080: twelve cards within the grid, real pointer opening/close/backdrop, modal input shielding, wheel/drag scrolling, final Korean rules text, and Back closing the detail without scene navigation. Upgrade-unavailable states, in-flight request preservation, background responses remaining hidden, and scroll continuity also passed.

Evidence: `TempBuild/OwnedCardsPresentation_20260926/unity-final.xml`, `unity-final.log`, `Captures/`. Test balances/copies are synthetic; no account requests or live economy changes occurred. Main Editor scenes were not opened or saved. Android hardware and client build/install were not tested; the user builds the app.
## Unit race display (2026-09-28)

Unit card details show 종족 immediately above 소속, using the card definition's races. Names are displayed in Korean, multiple races are comma-separated, and an empty race list displays 없음. Buildings and spells omit the row.

## Canonical card specifications (2026-09-28)

Collection detail values, stat badges and upgrade eligibility now resolve existing card IDs from the bundled battle cards.json. Costs, rarity, affiliation, footprint, races, stats and effect descriptions use that record. Assets retain artwork/controller references and localized keyword text; unknown custom IDs fall back to their asset. JSON edits invalidate the cached records. Corrected stale serialized values: Golem physical defense 1→3, BlueDragon mana 8→9, RedDragon mana 9→10, including the dragon asset generator costs.

Damage spells and damaging scripted spells display damage with the account upgrade applied. Effect prose is labeled as base values when an upgraded damage spell is selected, avoiding confusion with the leveled damage row. No battle balance, economy or server data is changed by this UI fix.
Additional audit correction: firebolt footprint OneByOne→None. Isolated Unity validation: 21/21 OwnedCardsPresentationTests passed; all 36 collection cards checked at Lv.0–13, stale asset values overridden, upgraded spell damage and previous modal behavior covered. Evidence: TempBuild/OwnedCardsPresentation_20260926/current-specs-final.xml. No client build/install or Android screen verification.

## Collection screen rework (2026-12-02, CC-20261202-06)

User decision after reviewing a collection-book layout (structure only; 33OR3's own teal/gold style, no copied art):

- **Page**: 4×2 cards (8) per page; the scene still holds the former 12 slots, `CardSlot_08..11` stay hidden at runtime (scene file not edited). `OwnedCardsResponsiveGrid` now fits `columns × rows` (set by the controller).
- **Sort**: civilization (판타지 → 무림 → 과학문명 → 중립) → total cost (mana+qi+power+gold) → name (가나다).
- **Header**: civilization tabs (전체/판타지/무림/과학문명/중립, selected tab gold) and the `필터` button (`필터 (n)` when n sections are active) sit in `HeaderPanel` between the `보유 카드` title and the wallet (user, CC-20261202-07). Older materialized copies under the collection panel are moved there.
- **No count or legend** (user, CC-20261202-08): no owned-card count anywhere (`CollectionOwnedCount` removed; the old heading/hint and bottom `전체 N종` total stay hidden), and the `UpgradeLegend` text (`초록 테두리 · 강화 가능`) is hidden at runtime and no longer created by the pixel layout tool; the green upgrade-ready border itself stays. The grid takes the freed top strip (insets top 16 / bottom 74), so the 4×2 cards are about 12% larger.
- **Page dots only, full-height panels** (user, CC-20261202-09): `PageText` (`전체 1 / 15`) is hidden; the page dots (also in the tutorial when there is more than one page) sit at the panel's bottom center. `OwnedCardsPanel` and `RunDeckPanel` reach y .02 (was .085); `StatusText` (loading/upgrade/tutorial notices) moved into the panel's bottom-left. Grid insets top 16 / bottom 48 and the cell cap is 300×494, so at 1920×1080 a card is about 248×410.
- **Rounded panel** (user, CC-20261202-10): `OwnedCardsPanel` uses the same 18 px rounded sprite as `RunDeckPanel`; the scene's square gold `Outline` is disabled at runtime and the gold border is redrawn as a 2 px rounded ring (`PanelFrame`, no input).
- **5×2 pages** (user, CC-20261202-11): 10 cards per page (`GridColumnCount` 5); the scene's `CardSlot_10..11` stay hidden. The panel width now limits the size, so at 1920×1080 a card is about 237×390 (All tab: 12 pages / dots). This replaces the 4×2 described in the Page bullet above.
- **Rounded slots, height-fit 5×2** (user, CC-20261202-12): `CardSlot_00..09` use a 12 px rounded sprite (the green upgrade-ready Outline stays). The card cell keeps its 300:494 ratio, so five columns at full height need about 1,260 px; side insets 72→60, page arrows 52→44 wide (8 px from the edge) and column gap 16→6 make that fit, so at 1920×1080 a card is again about 248×410 (height-limited).
- **Lighter unowned dim** (user, CC-20261202-13): unowned artwork tint (.4, .4, .44, .75) → (.7, .7, .74, .95); still darker than owned cards, with `미보유` below.
- **Copy bar track** (user, CC-20261202-14): the grid card's copy bar track is opaque dark gray (.27, .29, .32) instead of translucent black, so the unfilled part shows against the panel; the fill stays yellow (green when ready / MAX).
- **Run deck count color** (user, CC-20261202-16): the `×N` copy count in `현재 런 덱` rows is white (was gold).
- **Run deck row text** (user, CC-20261202-21): card name and `×N` are 24 px white (were 20 px; name was cream); rows are 50 px tall (were 44).
- **Run deck upgrade mark** (user, CC-20261202-17): a deck row whose card can be upgraded now (same rule as the grid's green border: next-level copies and account gold both enough, below Lv.3) shows a green up arrow left of `×N` (`UpgradeArrow`) and a 2 px green rounded border (`UpgradeFrame`, color #5CE67A). Marks refresh whenever copies or gold change (load, upgrade). Tapping the row still opens the detail window, where the upgrade happens.
- **Animated upgrade arrow** (user, CC-20261202-18): `OwnedCardUpgradeArrowMotion` on `UpgradeArrow` bobs the arrow (`Motion`) ±2 px and, behind it, a faint copy (`Echo`, alpha .55→0) rises 6 px (reduced from ±3 / 10 px, CC-20261202-20) (ease-out) once per 1.8 s cycle (slowed from 1.2 s, CC-20261202-19). All rows share the unscaled clock and move together; Play mode only (Edit Mode shows the arrow at rest, echo hidden).
- **Filter popup** (live, `초기화`/`닫기`, backdrop or Back closes it): 종류(유닛/건물/마법), 희귀도, 비용 자원(마나/기/전력/골드/무료), 보유(전체/보유/미보유), `강화 가능만`, 종족(10). Values within a section are OR, sections are AND; a race choice matches units only. Name search is deferred (phone keyboard).
- **Card caption**: owned upgradeable cards show level stars and copies toward the next level (`★★☆  12/33`) with a thin bar (green when ready / MAX); `★★★ MAX`; `강화 불가 · xN`; unowned cards are dimmed with `미보유`. The green upgrade-ready border stays.
- **Right panel**: `현재 런 덱` lists the active run's deck from `MeResponse.ActiveDeckCardIds` (rarity strip, name, `×N`, sorted by cost) with `N장 · W승 L패`; tapping a row opens that card's detail even if the tab/filter hides it. `진행 중인 런이 없습니다.` otherwise. Read-only: decks still cannot be edited.
- **Motion and input**: page arrows slide the new page in from that side; holding a grid card opens the shared long-press preview (short tap still opens the detail window). Detail ‹ › arrows walk the filtered order.
- **Tutorial**: tabs, filter, page dots and the run deck panel are hidden; the practice inventory behaves as before.
- Implementation: `OwnedCardCollectionQuery.cs` (pure filter/sort), `OwnedCardsSceneController.Collection.cs` (tabs, filter popup, run deck panel, dots, slide, grid preview), plus `OwnedCardsSceneController.cs` (4×2, slot caption/bar/dim, hold), `.Layout.cs`, `OwnedCardsResponsiveGrid.cs`, `GlobalSettingsMenuController.cs` (Back closes the popup).
## Landscape card window (2026-12-02, CC-20261202-01)

User decision: rework the detail window after a portrait upgrade-window reference, in landscape, with separate unit/building/spell content. Current behavior:

- **Background** by rarity: Common grey, Uncommon green, Rare blue, Unique red, Legendary yellow. The rarity badge at the top shows `Common`/`Uncommon`/`Rare`/`Unique`/`Legendary`, then the Korean card name.
- **Two-tier upward triangle** (lighter toward the center) behind the visual. Units and buildings play their board Idle animation there (same Animator→hidden SpriteRenderer→UI Image technique as the battlefield; Edit Mode shows the static board sprite). Spells show `Resources/Project333/SpellDetail/<CardId>` (sprite or texture, about 512×512) when present, otherwise the card artwork as a placeholder.
- Below: `Lv.N`, then affiliation (`중립 · 야수`; units append their races, buildings/spells show only the affiliation), then the owned-copy line and bar: `보유 카드 12 / 33` toward the next level, `보유 카드 N장 · MAX` at Lv.3, `보유 카드 N장` (no bar) when not upgradeable.
- **Stat cells** (translucent, two columns): units 8 = 공격력, 체력, 물리 방어력, 마법 방어력, 공격 방식, 피해 종류, 비용, 이동. Non-attacking buildings 6 = 체력, 물리 방어력, 마법 방어력, 비용, 이동(불가능), 공격(불가능); no attacking building exists yet, so no separate window was made. Spells: 비용 only, plus the effect value for the 19 upgradeable spells (`피해량 (마법)`, `회복량`, `공격력 증가`, `마스터 공격력 증가`, `최대 체력 증가`, `주문력 증가` …). Traps cost `0`; a trap with an activation cost (SummonTrap) adds `발동 비용`. Cost cells use the battle Mana/Qi/Power/Gold icons with amounts, e.g. Cerberus `마나 3 + 골드 3`. Values include the owned upgrade level.
- **Effect box**: scrollable `효과`/`특수효과` text (with `효과 (기본 수치)` when an upgraded damage spell's prose shows base numbers).
- **Level Up button**: line 1 title, line 2 next-level increase (`체력+3`, `공격력+3`, `피해량+3` …), line 3 server-gold icon and required gold. Uses 9-sliced Clean Soft Bevel PNG sprites (`Resources/Project333/OwnedCards/LevelUpButton_{Ready,Pressed,Disabled,Arrow}.png`, applied 2026-12-02) with `SpriteSwap` transition: red soft-bevel with gold up-arrow badge in the top-right only when the upgrade can be sent now; otherwise grey soft-bevel with `카드 부족` / `골드 부족` (increase and gold still shown), `MAX`, or `강화 불가` (single line). The server still authorizes every upgrade.
- **‹ › arrows** outside the window move to the previous/next card in gallery order (hidden at the ends and in the tutorial); the gallery page follows. Close, backdrop and Back behave as before.
- **Rounded window and bezel** (user, same day): the window has 40-unit rounded corners and a two-tone frame — an 8-unit band in a darker shade of the rarity color with a 3-unit light inner rim. Rarity badge, stat cells, effect box, close button, progress bar, ‹ › arrows and the Level Up button (with its own darker rim) are rounded to match. The sprites are generated in memory by `OwnedCardRoundedSprites` (anti-aliased, 9-sliced, never saved), so no art asset was added; the former square offset outline is disabled.
- **Polish (user, same day)**:
  - Upgraded values read `72(66+6)` with the gain in green (`#7CFF7C`): unit ATK/HP, building HP and the spell effect value; Lv.0 and non-levelled cells stay plain.
  - Units/buildings are auto-fitted: the union of their Idle frames' opaque bounds from `StatusEffects/BodyBounds` scales each body to about 60% of the triangle height (capped by width), standing on a ground line with a soft ellipse shadow. Cards without bounds keep the default box.
  - Background: top-lit vertical gradient (`OwnedCardVerticalGradient`) and an inset shadow inside the bezel.
  - Effect box: body 26, bold `효과`/`특수효과` headers 32 in pale gold, cyan battle keywords (non-bold; 속공, 비행, 은신, 치명타, N연타 …) and amber damage numbers at 29 (`OwnedCardEffectTextFormatter`).
  - Card type chip `유닛` / `건물` / `마법` (`마법 · 트랩` for traps) sits left of the rarity badge above the name.
  - Motion: the window scales/fades in over 0.16 s on open; ‹ › slides the next card in from that side. The Level Up button has a soft warm glow that breathes (`OwnedCardGlowPulse`) only while the upgrade can be sent. After a server-confirmed upgrade (or the tutorial practice): button press bounce, `Lv` pop, earned level star pop, rising golden rings/glow wave around the left unit (`UpgradeWaveRoot`), increased cells flash green with a rising `+N`, and `Audio/Common/AttackIncrease` plays through `After333SoundEffects`.
  - Additional polish (user, 2026-12-02):
    - **Lv.3 star markers** (`LevelStars`): 3 stars directly beneath `Lv.N` (filled warm gold up to the current level, dim otherwise; hidden for non-upgradeable cards).
    - **Completed copy-progress bar**: when owned copies meet the next level's requirement (`CopyProgress >= 1`), the bar turns bright green (`#5CE67A`) and sweeps a translucent highlight shimmer (`OwnedCardProgressShimmer`).
    - **Long effect scroll hint** (`ScrollHintOverlay`): shows a soft bottom fade + small `▼` arrow only when the effect text overflows its viewport and hides once scrolled to the bottom.
    - **Keyword long-press preview** (`OwnedCardKeywordHoldPreview`): holding on any highlighted battle keyword in the effect box for 0.4 s opens the shared `DeckCardPreviewOverlay` (dragging still scrolls the effect box normally; off in the tutorial).
  - The status line under the button appears while a request is in flight and otherwise fades out 3 s after a message; it is cleared when the window opens.
  - Long press: holding anywhere on the triangle stage (unit/building Idle or spell image included; a clear `HoldPreviewArea` covers the stage) opens the shared card long-press preview (`CardHoldPreview` + `DeckCardPreviewOverlay`, same timing as deck building) with the current card data and owned level. Disabled in the tutorial; moving the finger, closing or switching cards cancels it.
  - Short tap on the same stage plays the unit's `Attack` once, then returns to `Idle`; buildings, spells and missing states do nothing (user 2026-12-02).
  - Level Up button text (user 2026-12-02): line 1 title; line 2 combines the next-level gain and the gold cost (`체력+3  [gold] 33`) at 30 with a 40-unit gold icon (gains longer than 7 characters drop to 24); title 36 exactly centered, with the 30-unit up arrow 1 unit to its right on the same line (shown only when Level Up can be sent); the two line centers are 30% of the button height apart (title .45–.83, second line .17–.51) with about 12 units between gain and icon.
  - Stat-cell labels are 22. The owned-copy bar shows the full 100% track (darker fill + light outline) behind the yellow fill; a non-zero count always shows a small sliver.
  - Stat icons: the user will provide their own art (Claude drafts were rejected and removed, 2026-12-02).
- The level-by-level flip table was removed (user decision); the Level Up button shows the next increase instead. Former flip objects saved in `OwnedCards_VSlice.unity` (`UpgradeTableBack`, `ArtworkFlipHitArea`, artwork ATK/HP overlay texts) stay in the scene but are hidden at runtime; the scene file was not edited.
- Implementation: `OwnedCardDetailModel.cs` (content, no uGUI), `OwnedCardsSceneController.DetailWindow.cs` (layout/rendering/Idle/arrows), `OwnedCardTriangleGraphic.cs`; `OwnedCardsUpgradeTableData.cs` still supplies per-level increments.

## Artwork flip and exact upgrade increments (2026-10-01, retired 2026-12-02)

Superseded by the landscape window above; kept as history.

- Click the detail artwork to flip it into a black background with white text and grid lines. Click the same region again to restore the artwork. The transition takes 0.36 seconds using unscaled time and positive horizontal scale, so the printed table never appears mirrored.
- The table has one row for each Lv.1–13 and columns for level, HP, ATK and the applicable effect. Each row is that level's increase over the preceding level, not cumulative stats, owned-copy level or a battle buff. It is built from the resolved current definition and shared upgrade rules.
- PlasmaShield/ManaShield are non-upgradeable (2026-10-03): their detail table shows 강화 불가 with no upgrade rows; defense descriptions stay +10 even if the account retains an old level. Non-upgradeable cards display 강화 불가; missing definitions or unsupported schedules are reported instead of inventing gains.
- Opening another card, closing the modal or disabling the scene resets to the front and cancels an unfinished flip. A background refresh of the same card keeps the chosen face while updating its current data. Repeated clicks during a flip do not start overlapping transitions.
- Implementation: `Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.Flip.cs` and `OwnedCardsUpgradeTableData.cs`.
- Earlier dedicated validation: 201/201 isolated Unity checks in `TempBuild/OwnedCardsUpgradeFlip_20261001/final-verification.json`. The later Orc ATK change's 224/224 regression run also covered current detail/table data; neither was a device install or a production account test.

## Current specification examples

The native collection contains 51 cards; the shared database defines 58, including unreleased definitions. Current JSON values override stale serialized detail values. OrcWarrior and OrcBerserker have base ATK/HP 20/40 and 30/50, and Lv.3 base stats 23/46 and 33/56. Their table prints the standard schedule: HP+3 at Lv.1 and Lv.2, ATK+3 at Lv.3. Golem has Physical Defense 3 and ManaWeaver has ATK 1. The full current values and per-level schedules live in [card_details.md](card_details.md) and [meta_rules.md](meta_rules.md); battle-only bonuses are not printed as permanent account upgrades.


## Editable UI before Play (2026-10-23)

The shared editor coordinator now prepares the current saved UI before Play, preserving existing scene objects and attached button components. See [editable_scene_layouts.md](editable_scene_layouts.md) for the common menu, dirty-scene saving policy and the distinction between editable UI templates and live account/battle data.

## Artwork loading (2026-12-19, CC-20261219-02 → CC-20261219-05)

The start screen starts `CardArtworkWarmup` (once per app session): every card of `cards.json` loads in the background, one after another with `CardArtworkLibrary.PreloadAsync` (`Resources.LoadAsync`), and stays in `CardArtworkLibrary`'s cache. The grid makes sure every card of the current tab/filter has its artwork before the first page renders (`EnsureGridArtworkLoaded`); when the warmup has finished this is only cache lookups, otherwise just the missing ones load. Page turns load nothing. The page-by-page loading tried in CC-20261219-02 was dropped because page turns stuttered (user 2026-12-19). Builds key the parsed `cards.json` records on the TextAsset instead of copying its whole text per card. Ordering is civilization → total cost → card ID (CC-20261219-01), the same in every language.
## Spell card image in the detail window (2026-12-19, CC-20261219-03)

Units and buildings keep their Idle animation. Spells show the card art, which has been text-free since the localization work, so `CardLocalizedFaceOverlay` now draws the card face (cost, name, effect box) on it in the current language, the same as the grid slots. A dedicated image in `Resources/Project333/SpellDetail/<CardId>` would still replace it without the overlay. The spell image region is about 30% larger than before: `.11–.89 × 0–.82` of `TriangleStage` (was `.2–.8 × .05–.68`), moved up so it stays above the level text.
