using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Collection screen rework (user 2026-12-02, structure inspired by a collection-book layout, After333 style):
    // civilization tabs, filter popup, 5x2 pages with dots and a slide, grid long-press preview,
    // and a read-only panel with the current run deck. Nothing here changes account data.
    public sealed partial class OwnedCardsSceneController
    {
        private static readonly Color CollectionTabSelected = new Color(.79f, .64f, .16f, 1f);
        private static readonly Color CollectionTabSelectedText = new Color(.16f, .11f, 0f, 1f);
        private static readonly Color CollectionDotActive = new Color(.95f, .78f, .3f, 1f);
        private static readonly Color CollectionDotIdle = new Color(.63f, .77f, .76f, .35f);
        private const int MaxPageDots = 16;

        private readonly OwnedCardCollectionFilter _collectionFilter = new OwnedCardCollectionFilter();
        private readonly List<OwnedCardCollectionItem> _collectionItems = new List<OwnedCardCollectionItem>();
        private readonly List<CollectionTabView> _collectionTabs = new List<CollectionTabView>();
        private readonly List<CollectionChipView> _filterChips = new List<CollectionChipView>();
        private readonly List<Action> _collectionLocalizedRefreshers = new List<Action>();
        private readonly List<Image> _pageDots = new List<Image>();
        private readonly List<string> _activeRunDeckIds = new List<string>();
        private RunSummaryDto _activeRun;
        private Button _collectionFilterButton;
        private Text _collectionFilterLabel;
        private RectTransform _collectionPageDots;
        private RectTransform _filterPopupRoot;
        private RectTransform _runDeckPanel;
        private Text _runDeckSummaryText;
        private Text _runDeckEmptyText;
        private RectTransform _runDeckContent;
        private bool _runDeckDirty = true;
        private const int RunDeckRowFontSize = 24;
        private static readonly Color RunDeckUpgradeReadyColor = new Color(.36f, .9f, .48f, 1f);
        private Coroutine _gridPageSlide;
        private Vector2 _gridRestPosition;
        private bool _gridRestPositionKnown;

        // ---- Artwork (CC-20261219-05) ---------------------------------------------------------------------
        // Page-by-page loading (CC-20261219-02) made page turns stutter, so every grid card's artwork is ready
        // before the first page shows again, as originally. The start screen's background warmup
        // (CardArtworkWarmup) usually has them all cached already; only the ones it has not reached yet load here.
        private void EnsureGridArtworkLoaded()
        {
            foreach (var entry in _cardGridEntries) _ = entry.Artwork;
        }

        // ---- Data ----------------------------------------------------------------------------------------

        private void RebuildCollectionItems()
        {
            _collectionItems.Clear();
            if (_cardCatalogAsset?.Cards == null) return;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var asset in _cardCatalogAsset.Cards)
            {
                if (asset == null || IsMasterCard(asset) || string.IsNullOrWhiteSpace(asset.CardId) || !seen.Add(asset.CardId)) continue;
                CardDefinition definition = null;
                try { definition = ResolveCurrentDefinition(asset); }
                catch (Exception) { definition = null; }
                var record = ResolveCurrentRecord(asset.CardId);
                _ownedCardLookup.TryGetValue(asset.CardId, out var owned);
                var copies = owned?.ResolvedCopyCount ?? 0;
                var level = owned?.ResolvedUpgradeLevel ?? 0;
                var kind = definition is UnitCardDefinition ? OwnedCardDetailKind.Unit
                    : definition is BuildingCardDefinition ? OwnedCardDetailKind.Building
                    : OwnedCardDetailKind.Spell;
                var cost = definition?.Cost;
                var fallbackDisplayName = string.IsNullOrWhiteSpace(asset.DisplayName) ? null : asset.DisplayName;
                _collectionItems.Add(new OwnedCardCollectionItem(
                    asset.CardId,
                    After333Localization.ResolveUiCardName(asset.CardId, fallbackDisplayName),
                    record?.Affiliation ?? asset.Affiliation,
                    record?.Rarity ?? asset.Rarity,
                    kind,
                    cost?.Mana ?? 0, cost?.Qi ?? 0, cost?.Power ?? 0, cost?.Gold ?? 0,
                    (definition as UnitCardDefinition)?.Races,
                    copies, level,
                    definition != null && CardUpgradeRules.IsCardUpgradeable(definition),
                    IsGridCardUpgradeReady(copies, level, asset)));
            }

            // Copies or gold changed (load, upgrade): refresh the run deck's upgrade-ready marks.
            _runDeckDirty = true;
        }

        // Fills the page entries from the tab + filter; returns false when no catalog is available.
        private bool RebuildCollectionEntries()
        {
            RebuildCollectionItems();
            if (_collectionItems.Count == 0) return false;
            foreach (var item in OwnedCardCollectionQuery.Apply(_collectionItems, _collectionFilter))
            {
                var asset = ResolveCardAsset(item.CardId);
                _cardGridEntries.Add(new CardGridEntry(item.CardId, item.DisplayName, asset));
            }

            return true;
        }

        private bool HasCollectionItem(string cardId)
        {
            foreach (var item in _collectionItems)
                if (string.Equals(item.CardId, cardId, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void ApplyCollectionFilterFromUi()
        {
            RebuildCardGridEntries();
            _currentPageIndex = 0;
            RenderCurrentPage();
        }

        private void SetActiveRunDeck(MeResponse response)
        {
            _activeRunDeckIds.Clear();
            if (response != null)
            {
                foreach (var id in response.ResolvedActiveDeckCardIds)
                    if (!string.IsNullOrWhiteSpace(id)) _activeRunDeckIds.Add(id);
                _activeRun = response.ResolvedActiveRun;
            }
            else
            {
                _activeRun = null;
            }

            _runDeckDirty = true;
        }

        // ---- Layout --------------------------------------------------------------------------------------

        private void BuildCollectionChrome(RectTransform root, RectTransform collection)
        {
            var tutorial = IsTutorialCollectionMode;
            _collectionLocalizedRefreshers.Clear();

            // No owned-card count (user 2026-12-02); hide a copy left by an earlier materialize.
            SetChildActive(collection, "CollectionOwnedCount", false);

            // Tabs and the filter button live in the header between the title and the wallet (user 2026-12-02).
            var header = root.Find("HeaderPanel") as RectTransform;
            var chromeParent = header != null ? header : collection;
            MoveCollectionChild(collection, chromeParent, "CivilizationTabs");
            MoveCollectionChild(collection, chromeParent, "FilterButton");
            var tabStrip = GalleryRect(chromeParent, "CivilizationTabs");
            if (header != null) Region(tabStrip, .185f, .2f, .555f, .8f);
            else Region(tabStrip, .2f, .912f, .78f, .985f);
            tabStrip.gameObject.SetActive(!tutorial);
            var tabSpecs = new (string Name, Func<string> Label, CardAffiliation? Value)[]
            {
                ("Tab_All", () => After333Localization.T("collection.tab_all"), null),
                ("Tab_Fantasy", () => After333Localization.T("collection.tab_fantasy"), CardAffiliation.Fantasy),
                ("Tab_Murim", () => After333Localization.T("collection.tab_murim"), CardAffiliation.Murim),
                ("Tab_Science", () => After333Localization.T("collection.tab_science"), CardAffiliation.ScienceCivilization),
                ("Tab_Neutral", () => After333Localization.T("collection.tab_neutral"), CardAffiliation.Neutral)
            };
            _collectionTabs.Clear();
            for (var i = 0; i < tabSpecs.Length; i++)
            {
                var spec = tabSpecs[i];
                var x0 = i / (float)tabSpecs.Length;
                var view = CollectionChip(tabStrip, spec.Name, spec.Label(), x0 + .006f, 0f, x0 + 1f / tabSpecs.Length - .006f, 1f);
                RegisterLocalizedLabel(view.Label, spec.Label);
                var value = spec.Value;
                view.Button.onClick.RemoveAllListeners();
                view.Button.onClick.AddListener(() => SelectCollectionTabFromUi(value));
                _collectionTabs.Add(new CollectionTabView(view, value));
            }

            var filter = GalleryRect(chromeParent, "FilterButton");
            if (header != null) Region(filter, .565f, .2f, .645f, .8f);
            else Region(filter, .8f, .912f, .985f, .985f);
            filter.gameObject.SetActive(!tutorial);
            PaintCollectionPanel(filter, CollectionInk);
            RoundCorners(filter, 14);
            _collectionFilterButton = GalleryComponent<Button>(filter);
            _collectionFilterButton.targetGraphic = filter.GetComponent<Image>();
            _collectionFilterButton.onClick.RemoveAllListeners();
            _collectionFilterButton.onClick.AddListener(ToggleCollectionFilterPopupFromUi);
            _collectionFilterLabel = CollectionLabel(filter, "Label", After333Localization.T("collection.filter"), 22, CollectionCream, TextAnchor.MiddleCenter);
            StretchFull(_collectionFilterLabel.rectTransform);

            _collectionPageDots = GalleryRect(collection, "PageDots");
            Region(_collectionPageDots, .38f, .014f, .62f, .044f);
            var dotRow = GalleryComponent<HorizontalLayoutGroup>(_collectionPageDots);
            dotRow.spacing = 8f;
            dotRow.childAlignment = TextAnchor.MiddleCenter;
            dotRow.childControlWidth = dotRow.childControlHeight = true;
            dotRow.childForceExpandWidth = dotRow.childForceExpandHeight = false;
            _pageDots.Clear();
            for (var i = 0; i < MaxPageDots; i++)
            {
                var dot = GalleryRect(_collectionPageDots, "Dot" + i);
                var image = GalleryComponent<Image>(dot);
                OwnedCardRoundedSprites.ApplySliced(image, OwnedCardRoundedSprites.Filled(6));
                image.raycastTarget = false;
                var layout = GalleryComponent<LayoutElement>(dot);
                layout.preferredWidth = layout.preferredHeight = 12f;
                _pageDots.Add(image);
            }

            BuildRunDeckPanel(root);
            BuildCollectionFilterPopup(root);
            RefreshCollectionChrome();
        }

        private void BuildRunDeckPanel(RectTransform root)
        {
            _runDeckPanel = GalleryRect(root, "RunDeckPanel");
            Region(_runDeckPanel, .755f, CollectionPanelBottom, .975f, .855f);
            PaintCollectionPanel(_runDeckPanel, CollectionPanel);
            RoundCorners(_runDeckPanel, 18);
            _runDeckPanel.gameObject.SetActive(!IsTutorialCollectionMode);

            var title = CollectionLabel(_runDeckPanel, "Title", After333Localization.T("collection.run_deck_title"), 26, CollectionCream, TextAnchor.MiddleCenter);
            RegisterLocalizedLabel(title, () => After333Localization.T("collection.run_deck_title"));
            Region(title.rectTransform, .04f, .925f, .96f, .985f);
            _runDeckSummaryText = CollectionLabel(_runDeckPanel, "Summary", string.Empty, 20, CollectionMuted, TextAnchor.MiddleCenter);
            Region(_runDeckSummaryText.rectTransform, .04f, .875f, .96f, .925f);

            var list = GalleryRect(_runDeckPanel, "DeckList");
            Region(list, .04f, .02f, .96f, .865f);
            PaintCollectionPanel(list, CollectionInk);
            RoundCorners(list, 12);
            var viewport = GalleryRect(list, "Viewport");
            StretchFull(viewport, 6f);
            PaintCollectionPanel(viewport, Color.clear);
            if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            _runDeckContent = GalleryRect(viewport, "Content");
            _runDeckContent.anchorMin = new Vector2(0f, 1f);
            _runDeckContent.anchorMax = new Vector2(1f, 1f);
            _runDeckContent.pivot = new Vector2(.5f, 1f);
            _runDeckContent.anchoredPosition = Vector2.zero;
            _runDeckContent.sizeDelta = new Vector2(0f, _runDeckContent.sizeDelta.y);
            var column = GalleryComponent<VerticalLayoutGroup>(_runDeckContent);
            column.spacing = 4f;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fitter = GalleryComponent<ContentSizeFitter>(_runDeckContent);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = GalleryComponent<ScrollRect>(list);
            scroll.viewport = viewport;
            scroll.content = _runDeckContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            _runDeckEmptyText = CollectionLabel(list, "EmptyText", After333Localization.T("collection.run_deck_empty"), 20, CollectionMuted, TextAnchor.MiddleCenter);
            RegisterLocalizedLabel(_runDeckEmptyText, () => After333Localization.T("collection.run_deck_empty"));
            StretchFull(_runDeckEmptyText.rectTransform, 12f);
            _runDeckDirty = true;
        }

        private void BuildCollectionFilterPopup(RectTransform root)
        {
            _filterPopupRoot = GalleryRect(root, "CollectionFilterPopup");
            StretchFull(_filterPopupRoot);
            var backdrop = GalleryRect(_filterPopupRoot, "Backdrop");
            StretchFull(backdrop);
            PaintCollectionPanel(backdrop, new Color(.005f, .012f, .018f, .7f));
            var backdropButton = GalleryComponent<Button>(backdrop);
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.targetGraphic = backdrop.GetComponent<Image>();
            backdropButton.onClick.RemoveAllListeners();
            backdropButton.onClick.AddListener(CloseCollectionFilterPopupFromUi);
            backdrop.SetAsFirstSibling();

            var panel = GalleryRect(_filterPopupRoot, "Panel");
            Region(panel, .17f, .1f, .83f, .9f);
            PaintCollectionPanel(panel, CollectionPanel);
            RoundCorners(panel, 24);
            var title = CollectionLabel(panel, "Title", After333Localization.T("collection.filter"), 30, CollectionCream, TextAnchor.MiddleLeft);
            RegisterLocalizedLabel(title, () => After333Localization.T("collection.filter"));
            Region(title.rectTransform, .04f, .9f, .5f, .97f);

            _filterChips.Clear();
            FilterSection(panel, "Kinds", () => After333Localization.T("collection.filter_kinds"), .79f, .865f, new (Func<string>, Action, Func<bool>)[]
            {
                (() => After333Localization.T("collection.filter_kind_unit"), () => Toggle(_collectionFilter.Kinds, OwnedCardDetailKind.Unit), () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Unit)),
                (() => After333Localization.T("collection.filter_kind_building"), () => Toggle(_collectionFilter.Kinds, OwnedCardDetailKind.Building), () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Building)),
                (() => After333Localization.T("collection.filter_kind_spell"), () => Toggle(_collectionFilter.Kinds, OwnedCardDetailKind.Spell), () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Spell))
            });
            var rarities = new[] { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare, CardRarity.Unique, CardRarity.Legendary };
            var rarityChips = new (Func<string>, Action, Func<bool>)[rarities.Length];
            for (var i = 0; i < rarities.Length; i++)
            {
                var rarity = rarities[i];
                rarityChips[i] = (() => OwnedCardDetailModel.FormatRarityLabel(rarity), () => Toggle(_collectionFilter.Rarities, rarity), () => _collectionFilter.Rarities.Contains(rarity));
            }
            FilterSection(panel, "Rarities", () => After333Localization.T("collection.filter_rarities"), .7f, .775f, rarityChips);
            FilterSection(panel, "Costs", () => After333Localization.T("collection.filter_costs"), .61f, .685f, new (Func<string>, Action, Func<bool>)[]
            {
                (() => After333Localization.T("collection.filter_cost_mana"), () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Mana), () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Mana)),
                (() => After333Localization.T("collection.filter_cost_qi"), () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Qi), () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Qi)),
                (() => After333Localization.T("collection.filter_cost_power"), () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Power), () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Power)),
                (() => After333Localization.T("collection.filter_cost_gold"), () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Gold), () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Gold)),
                (() => After333Localization.T("collection.filter_cost_free"), () => _collectionFilter.FreeCost = !_collectionFilter.FreeCost, () => _collectionFilter.FreeCost)
            });
            FilterSection(panel, "Ownership", () => After333Localization.T("collection.filter_ownership"), .52f, .595f, new (Func<string>, Action, Func<bool>)[]
            {
                (() => After333Localization.T("collection.tab_all"), () => _collectionFilter.Ownership = OwnedCardOwnershipFilter.All, () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.All),
                (() => After333Localization.T("collection.filter_owned"), () => _collectionFilter.Ownership = OwnedCardOwnershipFilter.Owned, () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.Owned),
                (() => After333Localization.T("collection.filter_unowned"), () => _collectionFilter.Ownership = OwnedCardOwnershipFilter.Unowned, () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.Unowned)
            });
            FilterSection(panel, "Upgrade", () => After333Localization.T("collection.filter_upgrade"), .43f, .505f, new (Func<string>, Action, Func<bool>)[]
            {
                (() => After333Localization.T("collection.filter_upgrade_ready"), () => _collectionFilter.UpgradeReadyOnly = !_collectionFilter.UpgradeReadyOnly, () => _collectionFilter.UpgradeReadyOnly)
            });
            var races = new[] { UnitRace.Human, UnitRace.Elf, UnitRace.Orc, UnitRace.Goblin, UnitRace.Undead, UnitRace.Vampire, UnitRace.Dragon, UnitRace.Beast, UnitRace.Elemental, UnitRace.Robot };
            var raceChips = new (Func<string>, Action, Func<bool>)[races.Length];
            for (var i = 0; i < races.Length; i++)
            {
                var race = races[i];
                raceChips[i] = (() => OwnedCardDetailModel.FormatUnitRaces(new[] { race }), () => Toggle(_collectionFilter.Races, race), () => _collectionFilter.Races.Contains(race));
            }
            FilterSection(panel, "Races", () => After333Localization.T("collection.filter_races"), .25f, .415f, raceChips);

            var reset = CollectionChip(panel, "ResetButton", After333Localization.T("collection.filter_reset"), .52f, .05f, .72f, .14f);
            RegisterLocalizedLabel(reset.Label, () => After333Localization.T("collection.filter_reset"));
            reset.Button.onClick.RemoveAllListeners();
            reset.Button.onClick.AddListener(() => { _collectionFilter.ResetPopupSections(); ApplyCollectionFilterFromUi(); });
            var close = CollectionChip(panel, "CloseButton", After333Localization.T("common.close"), .75f, .05f, .95f, .14f);
            RegisterLocalizedLabel(close.Label, () => After333Localization.T("common.close"));
            close.Button.onClick.RemoveAllListeners();
            close.Button.onClick.AddListener(CloseCollectionFilterPopupFromUi);

            if (_detailModalRoot != null) _detailModalRoot.SetAsLastSibling();
            if (!_filterPopupOpen) _filterPopupRoot.gameObject.SetActive(false);
        }

        private bool _filterPopupOpen;

        private void FilterSection(RectTransform panel, string name, Func<string> label, float y0, float y1, (Func<string> Label, Action Toggle, Func<bool> IsOn)[] chips)
        {
            var caption = CollectionLabel(panel, name + "Label", label(), 24, CollectionMuted, TextAnchor.MiddleLeft);
            RegisterLocalizedLabel(caption, label);
            Region(caption.rectTransform, .04f, y0, .2f, y1);
            var area = GalleryRect(panel, name + "Chips");
            Region(area, .21f, y0, .96f, y1);
            var grid = GalleryComponent<GridLayoutGroup>(area);
            grid.cellSize = new Vector2(150f, 48f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperLeft;
            for (var i = 0; i < chips.Length; i++)
            {
                var spec = chips[i];
                var view = CollectionChip(area, name + "_" + i, spec.Label(), 0f, 0f, 1f, 1f);
                RegisterLocalizedLabel(view.Label, spec.Label);
                view.Button.onClick.RemoveAllListeners();
                view.Button.onClick.AddListener(() => { spec.Toggle(); ApplyCollectionFilterFromUi(); });
                view.IsOn = spec.IsOn;
                _filterChips.Add(view);
            }
        }

        private void RegisterLocalizedLabel(Text label, Func<string> resolver)
        {
            if (label == null || resolver == null) return;
            _collectionLocalizedRefreshers.Add(() =>
            {
                if (label != null) label.text = resolver();
            });
        }

        private void RefreshLocalizedCollectionChrome()
        {
            if (_titleText != null) _titleText.text = After333Localization.T("collection.title");
            if (_backButtonLabel != null) _backButtonLabel.text = After333Localization.T("collection.back_to_start");
            if (_detailCloseButtonLabel != null) _detailCloseButtonLabel.text = After333Localization.T("common.close");
            for (var i = 0; i < _collectionLocalizedRefreshers.Count; i++)
            {
                _collectionLocalizedRefreshers[i]?.Invoke();
            }
            RefreshCollectionChrome();
        }

        private CollectionChipView CollectionChip(RectTransform parent, string name, string label, float x0, float y0, float x1, float y1)
        {
            var rect = GalleryRect(parent, name);
            if (parent.GetComponent<LayoutGroup>() == null) Region(rect, x0, y0, x1, y1);
            PaintCollectionPanel(rect, CollectionInk);
            RoundCorners(rect, 14);
            var button = GalleryComponent<Button>(rect);
            button.targetGraphic = rect.GetComponent<Image>();
            var text = CollectionLabel(rect, "Label", label, 22, CollectionCream, TextAnchor.MiddleCenter);
            StretchFull(text.rectTransform, 2f);
            return new CollectionChipView(rect.GetComponent<Image>(), button, text);
        }

        // Labels made by the editor materialize step get Unity's default font; use the game's pixel font.
        private Text CollectionLabel(RectTransform parent, string name, string value, int size, Color color, TextAnchor alignment)
        {
            var label = GalleryLabel(parent, name, value, size, color, alignment);
            ApplyDetailFont(label);
            return label;
        }

        // Objects saved under the collection panel by an earlier layout are reparented, not duplicated.
        private static void MoveCollectionChild(RectTransform from, RectTransform to, string name)
        {
            if (from == null || to == null || from == to) return;
            var child = from.Find(name);
            if (child != null && to.Find(name) == null) child.SetParent(to, false);
        }

        private static void Toggle<T>(HashSet<T> set, T value)
        {
            if (!set.Remove(value)) set.Add(value);
        }

        // ---- Refresh -------------------------------------------------------------------------------------

        private void RefreshCollectionChrome()
        {
            var tutorial = IsTutorialCollectionMode;
            foreach (var tab in _collectionTabs)
                tab.View.Paint(Nullable.Equals(tab.Value, _collectionFilter.Affiliation));
            foreach (var chip in _filterChips)
                chip.Paint(chip.IsOn != null && chip.IsOn());

            if (_collectionFilterLabel != null)
            {
                var active = _collectionFilter.ActiveSectionCount;
                _collectionFilterLabel.text = active > 0
                    ? After333Localization.Tf("collection.filter_active", active)
                    : After333Localization.T("collection.filter");
            }

            var pageCount = CalculatePageCount();
            if (_collectionPageDots != null)
            {
                var showDots = pageCount > 1 && pageCount <= MaxPageDots;
                _collectionPageDots.gameObject.SetActive(showDots);
                for (var i = 0; i < _pageDots.Count; i++)
                {
                    var visible = showDots && i < pageCount;
                    _pageDots[i].gameObject.SetActive(visible);
                    if (visible) _pageDots[i].color = i == _currentPageIndex ? CollectionDotActive : CollectionDotIdle;
                }
            }

            if (_runDeckPanel != null)
            {
                _runDeckPanel.gameObject.SetActive(!tutorial);
                if (_runDeckDirty && !tutorial) RenderRunDeckPanel();
            }
        }

        private string CollectionTabName()
        {
            return _collectionFilter.Affiliation.HasValue
                ? OwnedCardDetailModel.FormatAffiliation(_collectionFilter.Affiliation.Value)
                : After333Localization.T("collection.tab_all");
        }

        private void RenderRunDeckPanel()
        {
            _runDeckDirty = false;
            if (_runDeckContent == null) return;
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var order = new List<OwnedCardCollectionItem>();
            foreach (var id in _activeRunDeckIds)
            {
                if (counts.TryGetValue(id, out var count)) { counts[id] = count + 1; continue; }
                counts[id] = 1;
                var item = FindCollectionItem(id);
                order.Add(item ?? new OwnedCardCollectionItem(id, ResolveDisplayName(id), CardAffiliation.Neutral, CardRarity.Common,
                    OwnedCardDetailKind.Spell, 0, 0, 0, 0, null, 0, 0, false, false));
            }

            order.Sort((left, right) =>
            {
                var byCost = left.CostTotal.CompareTo(right.CostTotal);
                // Same language-independent tie-break as the collection grid (card ID, CC-20261219-01).
                return byCost != 0 ? byCost : string.CompareOrdinal(left.CardId, right.CardId);
            });

            var hasDeck = order.Count > 0;
            if (_runDeckEmptyText != null) _runDeckEmptyText.gameObject.SetActive(!hasDeck);
            if (_runDeckSummaryText != null)
            {
                _runDeckSummaryText.text = !hasDeck
                    ? string.Empty
                    : _activeRun != null
                        ? After333Localization.Tf("collection.run_deck_summary_record", _activeRunDeckIds.Count, _activeRun.ResolvedWins, _activeRun.ResolvedLosses)
                        : After333Localization.Tf("collection.run_deck_summary", _activeRunDeckIds.Count);
            }

            for (var i = 0; i < Mathf.Max(order.Count, _runDeckContent.childCount); i++)
            {
                var row = GalleryRect(_runDeckContent, "Row" + i);
                var visible = i < order.Count;
                row.gameObject.SetActive(visible);
                if (!visible) continue;
                var item = order[i];
                PaintCollectionPanel(row, new Color(1f, 1f, 1f, .06f));
                RoundCorners(row, 8);
                GalleryComponent<LayoutElement>(row).preferredHeight = 50f; // taller for 24 px text (user 2026-12-02)
                var button = GalleryComponent<Button>(row);
                button.targetGraphic = row.GetComponent<Image>();
                button.onClick.RemoveAllListeners();
                var cardId = item.CardId;
                button.onClick.AddListener(() => OpenCardDetailFromRunDeck(cardId));
                var strip = GalleryRect(row, "Rarity");
                Region(strip, .015f, .15f, .045f, .85f);
                PaintCollectionPanel(strip, ResolveRarityColor(item.Rarity), false);
                // Larger white name and count (user 2026-12-02; was 20, cream).
                var name = CollectionLabel(row, "Name", item.DisplayName, RunDeckRowFontSize, Color.white, TextAnchor.MiddleLeft);
                Region(name.rectTransform, .07f, 0f, .8f, 1f);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                // White copy count (user 2026-12-02; was gold).
                var countText = CollectionLabel(row, "Count", "×" + counts[cardId], RunDeckRowFontSize, Color.white, TextAnchor.MiddleRight);
                Region(countText.rectTransform, .78f, 0f, .96f, 1f);

                // Upgradeable now (same rule as the grid's green border): green up arrow + green border (user 2026-12-02).
                var ready = item.IsUpgradeReady;
                var frame = DetailFrame(row, "UpgradeFrame", 0f, 8, 2);
                frame.color = RunDeckUpgradeReadyColor;
                frame.gameObject.SetActive(ready);
                var arrow = GalleryRect(row, "UpgradeArrow");
                Region(arrow, .79f, .2f, .85f, .8f);
                // Animated (user 2026-12-02): the arrow bobs while a faint copy rises and fades behind it.
                var echo = GalleryRect(arrow, "Echo");
                StretchFull(echo);
                echo.SetAsFirstSibling();
                BuildRunDeckArrowShape(echo);
                var echoGroup = GalleryComponent<CanvasGroup>(echo);
                echoGroup.blocksRaycasts = false;
                echoGroup.interactable = false;
                var motion = GalleryRect(arrow, "Motion");
                StretchFull(motion);
                BuildRunDeckArrowShape(motion);
                GalleryComponent<OwnedCardUpgradeArrowMotion>(arrow).Bind(motion, echo, echoGroup);
                arrow.gameObject.SetActive(ready);
            }
        }

        private void BuildRunDeckArrowShape(RectTransform parent)
        {
            var head = Triangle(parent, "Head", 0f, .45f, 1f, 1f);
            head.color = RunDeckUpgradeReadyColor;
            var stem = GalleryRect(parent, "Stem");
            Region(stem, .32f, 0f, .68f, .47f);
            PaintCollectionPanel(stem, RunDeckUpgradeReadyColor, false);
        }

        private OwnedCardCollectionItem FindCollectionItem(string cardId)
        {
            foreach (var item in _collectionItems)
                if (string.Equals(item.CardId, cardId, StringComparison.OrdinalIgnoreCase)) return item;
            return null;
        }

        // ---- Interaction ---------------------------------------------------------------------------------

        public void SelectCollectionTabFromUi(CardAffiliation? affiliation)
        {
            if (IsTutorialCollectionMode) return;
            _collectionFilter.Affiliation = affiliation;
            ApplyCollectionFilterFromUi();
        }

        public void ToggleCollectionFilterPopupFromUi()
        {
            if (IsTutorialCollectionMode || _filterPopupRoot == null) return;
            _filterPopupOpen = !_filterPopupOpen;
            _filterPopupRoot.gameObject.SetActive(_filterPopupOpen);
            if (_filterPopupOpen)
            {
                _filterPopupRoot.SetAsLastSibling();
                if (_detailModalRoot != null && _isCardDetailOpen) _detailModalRoot.SetAsLastSibling();
                RefreshCollectionChrome();
            }
        }

        public void CloseCollectionFilterPopupFromUi()
        {
            _filterPopupOpen = false;
            if (_filterPopupRoot != null) _filterPopupRoot.gameObject.SetActive(false);
        }

        public bool IsCollectionFilterPopupOpen => _filterPopupOpen;

        private void OpenCardDetailFromRunDeck(string cardId)
        {
            if (IsTutorialCollectionMode || string.IsNullOrWhiteSpace(cardId)) return;
            SelectCardFromGrid(cardId);
        }

        private void ShowGridHoldPreview(Component owner, string cardId)
        {
            var asset = ResolveCardAsset(cardId);
            if (asset == null) return;
            CardDefinition definition;
            try { definition = ResolveCurrentDefinition(asset); }
            catch (Exception) { definition = null; }
            _ownedCardLookup.TryGetValue(cardId, out var owned);
            DeckCardPreviewOverlay.ShowFor(owner, cardId, asset, _titleText != null ? _titleText.font : ResolveRuntimeFont(),
                definition: definition, upgradeLevelOverride: Mathf.Max(0, owned?.ResolvedUpgradeLevel ?? 0));
        }

        // The new page slides in from the arrow's side.
        private void PlayGridPageSlide(int direction)
        {
            if (_cardGridRoot == null) return;
            if (_gridPageSlide != null) StopCoroutine(_gridPageSlide);
            _gridPageSlide = null;
            if (!_gridRestPositionKnown) { _gridRestPosition = _cardGridRoot.anchoredPosition; _gridRestPositionKnown = true; }
            _cardGridRoot.anchoredPosition = _gridRestPosition;
            var group = GalleryComponent<CanvasGroup>(_cardGridRoot);
            group.alpha = 1f;
            if (!UnityEngine.Application.isPlaying || !gameObject.activeInHierarchy) return;
            _gridPageSlide = StartCoroutine(AnimateGridPageSlide(direction * 90f, group));
        }

        private IEnumerator AnimateGridPageSlide(float fromOffset, CanvasGroup group)
        {
            const float duration = .18f;
            var start = Time.unscaledTime;
            while (true)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                var eased = 1f - (1f - t) * (1f - t) * (1f - t);
                _cardGridRoot.anchoredPosition = _gridRestPosition + new Vector2(Mathf.Lerp(fromOffset, 0f, eased), 0f);
                group.alpha = Mathf.Lerp(.3f, 1f, eased);
                if (t >= 1f) break;
                yield return null;
            }

            _cardGridRoot.anchoredPosition = _gridRestPosition;
            group.alpha = 1f;
            _gridPageSlide = null;
        }

        private sealed class CollectionChipView
        {
            public CollectionChipView(Image background, Button button, Text label)
            {
                Background = background;
                Button = button;
                Label = label;
            }

            public Image Background { get; }
            public Button Button { get; }
            public Text Label { get; }
            public Func<bool> IsOn { get; set; }

            public void Paint(bool selected)
            {
                if (Background != null) Background.color = selected ? CollectionTabSelected : CollectionInk;
                if (Label != null) Label.color = selected ? CollectionTabSelectedText : CollectionCream;
            }
        }

        private sealed class CollectionTabView
        {
            public CollectionTabView(CollectionChipView view, CardAffiliation? value)
            {
                View = view;
                Value = value;
            }

            public CollectionChipView View { get; }
            public CardAffiliation? Value { get; }
        }
    }
}
