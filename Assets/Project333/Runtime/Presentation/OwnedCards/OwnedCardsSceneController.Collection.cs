using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Collection screen (Stages 2-4):
    // - Text-only civilization tabs (gold selected / dark teal idle), search bar (Korean choseong + EN), quick green Upgradeable toggle
    // - Responsive filter popup with icons, rarity colors, cost 0-6/7+ synced with Free, unit-race auto-disable, 0-result empty state
    // - 5x2 grid with swipe paging + tap/drag dot scrubber (elongated gold active pill)
    // - Right panel: active run deck (tap detail + long-press preview) OR No-Run C+A (empty deck + Start Game + Upgradeable cards list)
    public sealed partial class OwnedCardsSceneController
    {
        private static readonly Color CollectionTabSelected = new Color(.80f, .63f, .22f, .96f);
        private static readonly Color CollectionTabSelectedText = new Color(.12f, .08f, .01f, 1f);
        private static readonly Color CollectionTabIdle = new Color(.045f, .112f, .132f, .86f);
        private static readonly Color CollectionTabIdleRim = new Color(.34f, .52f, .54f, .45f);
        private static readonly Color CollectionQuickUpgradeOn = new Color(.14f, .56f, .30f, .96f);
        private static readonly Color CollectionQuickUpgradeRim = new Color(.38f, .92f, .56f, .92f);
        private static readonly Color CollectionDotActive = new Color(.95f, .78f, .30f, 1f);
        private static readonly Color CollectionDotIdle = new Color(.63f, .77f, .76f, .38f);
        private const int MaxPageDots = 16;

        private readonly OwnedCardCollectionFilter _collectionFilter = new OwnedCardCollectionFilter();
        private readonly List<OwnedCardCollectionItem> _collectionItems = new List<OwnedCardCollectionItem>();
        private readonly List<CollectionTabView> _collectionTabs = new List<CollectionTabView>();
        private readonly List<CollectionChipView> _filterChips = new List<CollectionChipView>();
        private readonly List<FilterGridSectionLayout> _filterGridSections = new List<FilterGridSectionLayout>();
        private readonly List<Action> _collectionLocalizedRefreshers = new List<Action>();
        private readonly List<Image> _pageDots = new List<Image>();
        private readonly List<LayoutElement> _pageDotLayouts = new List<LayoutElement>();
        private readonly List<string> _activeRunDeckIds = new List<string>();
        private RunSummaryDto _activeRun;
        private Button _collectionFilterButton;
        private Text _collectionFilterLabel;
        private Button _headerSearchButton;
        private Image _headerSearchBg;
        private Image _headerSearchRim;
        private Image _headerSearchIcon;
        private bool _searchBarOpen;
        private bool _headerSearchOverlapsWallet;
        private RectTransform _collectionToolbar;
        private InputField _searchInput;
        private Text _searchPlaceholderText;
        private Button _searchClearButton;
        private CollectionChipView _quickUpgradeToggle;
        private RectTransform _emptyFilterResultPanel;
        private Text _emptyFilterMessageText;
        private Text _emptyFilterResetLabel;
        private RectTransform _collectionPageDots;
        private RectTransform _filterPopupRoot;
        private RectTransform _filterPopupPanel;
        private RectTransform _runDeckPanel;
        private Text _runDeckTitleText;
        private Text _runDeckSummaryText;
        private RectTransform _runDeckListRoot;
        private RectTransform _runDeckViewport;
        private Text _runDeckEmptyText;
        private RectTransform _runDeckEmptyIllustration;
        private Button _runDeckStartGameButton;
        private Text _runDeckStartGameLabel;
        private RectTransform _runDeckContent;
        private OwnedCardsScrollCueController _runDeckScrollCue;
        private RectTransform _upgradeableSectionRoot;
        private Text _upgradeableHeaderText;
        private RectTransform _upgradeableContent;
        private Text _upgradeableEmptyText;
        private OwnedCardsScrollCueController _upgradeableScrollCue;
        private bool _runDeckDirty = true;
        private const int RunDeckRowFontSize = 24;
        private static readonly Color RunDeckUpgradeReadyColor = new Color(.36f, .9f, .48f, 1f);
        private Coroutine _gridPageSlide;
        private Vector2 _gridRestPosition;
        private bool _gridRestPositionKnown;

        private static readonly string CombatLogIconFolder = "Project333/UI/CombatLog/";

        // ---- Artwork (CC-20261219-05) ---------------------------------------------------------------------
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
            var isEn = After333Localization.IsEnglish;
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
                var localizedName = After333Localization.ResolveUiCardName(asset.CardId, fallbackDisplayName);
                ResolveSearchableEffectTexts(asset, definition, record, level, isEn, out var searchEffect, out var searchSpecial);

                _collectionItems.Add(new OwnedCardCollectionItem(
                    asset.CardId,
                    localizedName,
                    record?.Affiliation ?? asset.Affiliation,
                    record?.Rarity ?? asset.Rarity,
                    kind,
                    cost?.Mana ?? 0, cost?.Qi ?? 0, cost?.Power ?? 0, cost?.Gold ?? 0,
                    (definition as UnitCardDefinition)?.Races,
                    copies, level,
                    definition != null && CardUpgradeRules.IsCardUpgradeable(definition),
                    IsGridCardUpgradeReady(copies, level, asset),
                    searchEffect,
                    searchSpecial,
                    record?.IncludeInRewards ?? true));
            }

            // Copies, gold, stardust, or language changed: refresh right panel (run deck / upgradeable list).
            _runDeckDirty = true;
        }

        private static void ResolveSearchableEffectTexts(
            CardDefinitionAsset asset,
            CardDefinition definition,
            JsonCardDefinitionRecord record,
            int level,
            bool isEnglish,
            out string effectText,
            out string specialEffectText)
        {
            if (isEnglish && OwnedCardDetailModel.TryGetEnglishEffect(definition, asset.CardId, level, out var enPlain))
            {
                effectText = enPlain ?? string.Empty;
                specialEffectText = string.Empty;
                return;
            }

            var rawEffect = record?.EffectText ?? asset.EffectText ?? string.Empty;
            var rawSpecial = record?.SpecialEffectText ?? asset.SpecialEffectText ?? string.Empty;
            effectText = definition != null ? CardStatDisplay.GetEffectText(definition, rawEffect, level) : rawEffect;
            specialEffectText = definition != null ? CardStatDisplay.GetEffectText(definition, rawSpecial, level) : rawSpecial;
        }

        // Fills the page entries from the tab + search + filter; returns false when no catalog is available.
        private bool RebuildCollectionEntries()
        {
            RebuildCollectionItems();
            return RebuildFilteredEntriesFromCachedItems();
        }

        // 60fps-friendly: filters already-cached _collectionItems without re-parsing cards.json.
        private bool RebuildFilteredEntriesFromCachedItems()
        {
            _cardGridEntries.Clear();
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
            if (!RebuildFilteredEntriesFromCachedItems()) RebuildCardGridEntries();
            else EnsureGridArtworkLoaded();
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

            SetChildActive(collection, "CollectionOwnedCount", false);

            var header = root.Find("HeaderPanel") as RectTransform;
            var chromeParent = header != null ? header : collection;
            MoveCollectionChild(collection, chromeParent, "CivilizationTabs");
            MoveCollectionChild(collection, chromeParent, "QuickUpgradeableToggle");
            MoveCollectionChild(collection, chromeParent, "FilterButton");
            MoveCollectionChild(collection, chromeParent, "SearchButton");
            // Clean up any legacy collection-hosted toolbar/toggle when re-materializing an older scene.
            var legacyToolbar = collection.Find("CollectionToolbar");
            if (legacyToolbar != null)
            {
                var oldToggle = legacyToolbar.Find("QuickUpgradeableToggle");
                if (oldToggle != null)
                {
                    if (chromeParent.Find("QuickUpgradeableToggle") == null)
                        oldToggle.SetParent(chromeParent, false);
                    else
                        oldToggle.gameObject.SetActive(false);
                }

                if (chromeParent != collection)
                {
                    if (chromeParent.Find("CollectionToolbar") == null)
                        legacyToolbar.SetParent(chromeParent, false);
                    else
                        legacyToolbar.gameObject.SetActive(false);
                }
            }

            // Stage 2: Text-only civilization tabs (no pixel icons); gold selected, dark teal idle.
            var tabStrip = GalleryRect(chromeParent, "CivilizationTabs");
            if (header != null) Region(tabStrip, .185f, .18f, .510f, .82f);
            else Region(tabStrip, .15f, .912f, .64f, .985f);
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
                var view = CollectionChip(tabStrip, spec.Name, spec.Label(), x0 + .005f, 0f, x0 + 1f / tabSpecs.Length - .005f, 1f, isTab: true);
                RegisterLocalizedLabel(view.Label, spec.Label);
                var value = spec.Value;
                view.Button.onClick.RemoveAllListeners();
                view.Button.onClick.AddListener(() => SelectCollectionTabFromUi(value));
                _collectionTabs.Add(new CollectionTabView(view, value));
            }

            // Upgradeable-only toggle sits directly LEFT of FilterButton in HeaderPanel with the exact civilization tab design (text-only).
            var oldUpgradeChipIcon = chromeParent.Find("QuickUpgradeableToggle/ChipIcon");
            if (oldUpgradeChipIcon != null) oldUpgradeChipIcon.gameObject.SetActive(false);
            _quickUpgradeToggle = CollectionChip(chromeParent, "QuickUpgradeableToggle",
                After333Localization.T("collection.quick_upgradeable"),
                header != null ? .515f : .65f, header != null ? .18f : .912f,
                header != null ? .592f : .77f, header != null ? .82f : .985f,
                isTab: true);
            _quickUpgradeToggle.Background.gameObject.SetActive(!tutorial);
            RegisterLocalizedLabel(_quickUpgradeToggle.Label, () => After333Localization.T("collection.quick_upgradeable"));
            _quickUpgradeToggle.Button.onClick.RemoveAllListeners();
            _quickUpgradeToggle.Button.onClick.AddListener(ToggleQuickUpgradeReadyFromUi);
            _quickUpgradeToggle.IsOn = () => _collectionFilter.UpgradeReadyOnly;

            var filter = GalleryRect(chromeParent, "FilterButton");
            if (header != null) Region(filter, .597f, .18f, .664f, .82f);
            else Region(filter, .78f, .912f, .90f, .985f);
            filter.gameObject.SetActive(!tutorial);
            PaintCollectionPanel(filter, CollectionTabIdle);
            RoundCorners(filter, 12);
            DetailFrame(filter, "FilterRim", 0f, 12, 2).color = CollectionBronze;
            _collectionFilterButton = GalleryComponent<Button>(filter);
            _collectionFilterButton.targetGraphic = filter.GetComponent<Image>();
            _collectionFilterButton.onClick.RemoveAllListeners();
            _collectionFilterButton.onClick.AddListener(ToggleCollectionFilterPopupFromUi);
            _collectionFilterLabel = CollectionLabel(filter, "Label", After333Localization.T("collection.filter"), 22, CollectionCream, TextAnchor.MiddleCenter);
            _collectionFilterLabel.resizeTextForBestFit = true;
            _collectionFilterLabel.resizeTextMinSize = 14;
            _collectionFilterLabel.resizeTextMaxSize = 22;
            StretchFull(_collectionFilterLabel.rectTransform, 4f);

            // Icon-only magnifying glass search button directly RIGHT of FilterButton in HeaderPanel (no text).
            var searchBtnRect = GalleryRect(chromeParent, "SearchButton");
            if (header != null) Region(searchBtnRect, .669f, .18f, .710f, .82f);
            else Region(searchBtnRect, .91f, .912f, .985f, .985f);
            searchBtnRect.gameObject.SetActive(!tutorial);
            PaintCollectionPanel(searchBtnRect, CollectionTabIdle);
            RoundCorners(searchBtnRect, 12);
            _headerSearchBg = searchBtnRect.GetComponent<Image>();
            _headerSearchRim = DetailFrame(searchBtnRect, "SearchRim", 0f, 12, 2);
            _headerSearchRim.color = CollectionBronze;
            _headerSearchButton = GalleryComponent<Button>(searchBtnRect);
            _headerSearchButton.targetGraphic = _headerSearchBg;
            _headerSearchButton.onClick.RemoveAllListeners();
            _headerSearchButton.onClick.AddListener(ToggleSearchBarFromUi);
            var searchIconRect = GalleryRect(searchBtnRect, "SearchIcon");
            searchIconRect.anchorMin = searchIconRect.anchorMax = new Vector2(.5f, .5f);
            searchIconRect.pivot = new Vector2(.5f, .5f);
            searchIconRect.sizeDelta = new Vector2(30f, 30f);
            searchIconRect.anchoredPosition = Vector2.zero;
            _headerSearchIcon = GalleryComponent<Image>(searchIconRect);
            _headerSearchIcon.sprite = OwnedCardsPixelIcons.MagnifyingGlass();
            _headerSearchIcon.preserveAspect = true;
            _headerSearchIcon.color = CollectionCream;
            _headerSearchIcon.raycastTarget = false;

            // Collapsible Search Bar placed directly to the right of Header SearchButton (never inside the card grid).
            BuildCollectionToolbar(chromeParent, header != null, tutorial);

            // Stage 3: Dedicated 0-result empty state (outside inactive legacy Scroll View).
            BuildEmptyFilterResultPanel(collection);

            // Stage 4: Horizontal swipe paging directly on OwnedCardsPanel background (slots also forward swipes).
            var panelSwipe = GalleryComponent<OwnedCardsSwipeHandler>(collection);
            panelSwipe.Configure(CanSwipeCollectionGrid, ShowNextPageFromUi, ShowPreviousPageFromUi);

            // Stage 4: Dot pagination (circular dots + elongated gold active pill, tap & drag scrubbing).
            _collectionPageDots = GalleryRect(collection, "PageDots");
            Region(_collectionPageDots, .30f, .006f, .70f, .052f);
            PaintCollectionPanel(_collectionPageDots, Color.clear, true);
            var dotScrubber = GalleryComponent<OwnedCardsPageDotsScrubber>(_collectionPageDots);
            dotScrubber.Configure(CalculatePageCount, JumpToPageFromUi);
            var dotRow = GalleryComponent<HorizontalLayoutGroup>(_collectionPageDots);
            dotRow.spacing = 8f;
            dotRow.childAlignment = TextAnchor.MiddleCenter;
            dotRow.childControlWidth = dotRow.childControlHeight = true;
            dotRow.childForceExpandWidth = dotRow.childForceExpandHeight = false;
            _pageDots.Clear();
            _pageDotLayouts.Clear();
            for (var i = 0; i < MaxPageDots; i++)
            {
                var dot = GalleryRect(_collectionPageDots, "Dot" + i);
                var image = GalleryComponent<Image>(dot);
                OwnedCardRoundedSprites.ApplySliced(image, OwnedCardRoundedSprites.Filled(6));
                image.raycastTarget = false;
                var layout = GalleryComponent<LayoutElement>(dot);
                layout.preferredWidth = layout.preferredHeight = 12f;
                _pageDots.Add(image);
                _pageDotLayouts.Add(layout);
            }

            BuildRunDeckPanel(root);
            BuildCollectionFilterPopup(root);
            RefreshCollectionChrome();
            RefreshEmptyFilterResultState();
        }

        private void BuildCollectionToolbar(RectTransform parent, bool inHeader, bool tutorial)
        {
            _collectionToolbar = GalleryRect(parent, "CollectionToolbar");
            if (inHeader) Region(_collectionToolbar, .716f, .18f, .932f, .82f);
            else Region(_collectionToolbar, .032f, .916f, .968f, .984f);
            _collectionToolbar.SetAsLastSibling();
            _collectionToolbar.gameObject.SetActive(!tutorial && _searchBarOpen);

            // Header-aligned search input bar immediately right of SearchButton.
            var searchBox = GalleryRect(_collectionToolbar, "SearchBar");
            Region(searchBox, 0f, 0f, 1f, 1f);
            PaintCollectionPanel(searchBox, new Color(.020f, .054f, .068f, .96f), true);
            RoundCorners(searchBox, 12);
            DetailFrame(searchBox, "SearchRim", 0f, 12, 2).color = new Color(.90f, .76f, .38f, .90f);

            // Hide any legacy inner SearchIcon since the header magnifying-glass button sits directly on the left.
            var legacyMag = searchBox.Find("SearchIcon");
            if (legacyMag != null) legacyMag.gameObject.SetActive(false);

            var existingInput = searchBox.GetComponent<InputField>();
            var existingTextRect = searchBox.Find("Text") as RectTransform;
            var inputText = existingTextRect != null
                ? GalleryComponent<Text>(existingTextRect)
                : CollectionLabel(searchBox, "Text", _collectionFilter.SearchQuery ?? string.Empty, 20, CollectionCream, TextAnchor.MiddleLeft);
            if (existingTextRect != null)
            {
                ApplyDetailFont(inputText);
                GalleryText(inputText, 20, CollectionCream, TextAnchor.MiddleLeft);
            }
            inputText.supportRichText = false;
            inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            inputText.verticalOverflow = VerticalWrapMode.Overflow;
            inputText.rectTransform.anchorMin = Vector2.zero;
            inputText.rectTransform.anchorMax = Vector2.one;
            inputText.rectTransform.offsetMin = new Vector2(14f, 4f);
            inputText.rectTransform.offsetMax = new Vector2(-46f, -4f);

            _searchPlaceholderText = CollectionLabel(searchBox, "Placeholder", After333Localization.T("collection.search_placeholder"),
                19, new Color(.66f, .78f, .78f, .68f), TextAnchor.MiddleLeft);
            _searchPlaceholderText.resizeTextForBestFit = true;
            _searchPlaceholderText.resizeTextMinSize = 13;
            _searchPlaceholderText.resizeTextMaxSize = 19;
            _searchPlaceholderText.rectTransform.anchorMin = Vector2.zero;
            _searchPlaceholderText.rectTransform.anchorMax = Vector2.one;
            _searchPlaceholderText.rectTransform.offsetMin = new Vector2(14f, 4f);
            _searchPlaceholderText.rectTransform.offsetMax = new Vector2(-46f, -4f);
            RegisterLocalizedLabel(_searchPlaceholderText, () => After333Localization.T("collection.search_placeholder"));

            _searchInput = existingInput != null ? existingInput : GalleryComponent<InputField>(searchBox);
            if (_searchInput.textComponent != inputText) _searchInput.textComponent = inputText;
            if (_searchInput.placeholder != _searchPlaceholderText) _searchInput.placeholder = _searchPlaceholderText;
            if (_searchInput.lineType != InputField.LineType.SingleLine) _searchInput.lineType = InputField.LineType.SingleLine;
            _searchInput.shouldHideMobileInput = false;
            _searchInput.caretColor = CollectionGold;
            _searchInput.selectionColor = new Color(.32f, .68f, .72f, .35f);
            _searchInput.onValueChanged.RemoveListener(SetSearchQueryFromUi);
            _searchInput.onValueChanged.AddListener(SetSearchQueryFromUi);

            var clearRect = GalleryRect(searchBox, "ClearSearchButton");
            clearRect.anchorMin = clearRect.anchorMax = new Vector2(1f, .5f);
            clearRect.pivot = new Vector2(1f, .5f);
            clearRect.sizeDelta = new Vector2(36f, 36f);
            clearRect.anchoredPosition = new Vector2(-8f, 0f);
            PaintCollectionPanel(clearRect, new Color(.14f, .24f, .28f, .85f), true);
            RoundCorners(clearRect, 10);
            var clearIcon = GalleryRect(clearRect, "Icon");
            StretchFull(clearIcon, 10f);
            var clearImg = GalleryComponent<Image>(clearIcon);
            clearImg.sprite = OwnedCardsPixelIcons.ClearCross();
            clearImg.preserveAspect = true;
            clearImg.color = CollectionCream;
            clearImg.raycastTarget = false;
            _searchClearButton = GalleryComponent<Button>(clearRect);
            _searchClearButton.targetGraphic = clearRect.GetComponent<Image>();
            _searchClearButton.onClick.RemoveAllListeners();
            _searchClearButton.onClick.AddListener(ClearSearchQueryFromUi);
            clearRect.gameObject.SetActive(!string.IsNullOrEmpty(_collectionFilter.SearchQuery));
        }

        private void BuildEmptyFilterResultPanel(RectTransform collection)
        {
            _emptyFilterResultPanel = GalleryRect(collection, "EmptyFilterResultPanel");
            Region(_emptyFilterResultPanel, .14f, .22f, .86f, .78f);
            PaintCollectionPanel(_emptyFilterResultPanel, new Color(.026f, .068f, .084f, .86f), false);
            RoundCorners(_emptyFilterResultPanel, 20);
            DetailFrame(_emptyFilterResultPanel, "Rim", 0f, 20, 2).color = new Color(.48f, .64f, .64f, .52f);

            var iconRect = GalleryRect(_emptyFilterResultPanel, "MagnifierIcon");
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, .72f);
            iconRect.pivot = new Vector2(.5f, .5f);
            iconRect.sizeDelta = new Vector2(64f, 64f);
            iconRect.anchoredPosition = Vector2.zero;
            var iconImg = GalleryComponent<Image>(iconRect);
            iconImg.sprite = OwnedCardsPixelIcons.MagnifyingGlass();
            iconImg.preserveAspect = true;
            iconImg.color = new Color(.74f, .86f, .84f, .88f);
            iconImg.raycastTarget = false;

            _emptyFilterMessageText = CollectionLabel(_emptyFilterResultPanel, "Message",
                After333Localization.T("collection.empty_filter_message"), 28, CollectionCream, TextAnchor.MiddleCenter);
            Region(_emptyFilterMessageText.rectTransform, .08f, .38f, .92f, .58f);
            _emptyFilterMessageText.resizeTextForBestFit = true;
            _emptyFilterMessageText.resizeTextMinSize = 18;
            _emptyFilterMessageText.resizeTextMaxSize = 28;
            RegisterLocalizedLabel(_emptyFilterMessageText, () => After333Localization.T("collection.empty_filter_message"));

            var resetRect = GalleryRect(_emptyFilterResultPanel, "ResetAllFiltersButton");
            Region(resetRect, .30f, .14f, .70f, .31f);
            PaintCollectionPanel(resetRect, new Color(.12f, .46f, .48f, .96f), true);
            RoundCorners(resetRect, 14);
            DetailFrame(resetRect, "Rim", 0f, 14, 2).color = CollectionBronze;
            var resetBtn = GalleryComponent<Button>(resetRect);
            resetBtn.targetGraphic = resetRect.GetComponent<Image>();
            resetBtn.onClick.RemoveAllListeners();
            resetBtn.onClick.AddListener(ResetAllCollectionFiltersFromUi);
            _emptyFilterResetLabel = CollectionLabel(resetRect, "Label",
                After333Localization.T("collection.empty_filter_reset"), 24, CollectionCream, TextAnchor.MiddleCenter);
            StretchFull(_emptyFilterResetLabel.rectTransform, 6f);
            RegisterLocalizedLabel(_emptyFilterResetLabel, () => After333Localization.T("collection.empty_filter_reset"));

            _emptyFilterResultPanel.gameObject.SetActive(false);
        }

        private void RefreshEmptyFilterResultState()
        {
            if (_emptyFilterResultPanel == null) return;
            var showEmptyFilter = !_loadFailed && !_isRefreshing && !IsTutorialCollectionMode &&
                                  _collectionItems.Count > 0 && _cardGridEntries.Count == 0;
            _emptyFilterResultPanel.gameObject.SetActive(showEmptyFilter);
            if (showEmptyFilter) _emptyFilterResultPanel.SetAsLastSibling();
        }

        private void BuildRunDeckPanel(RectTransform root)
        {
            _runDeckPanel = GalleryRect(root, "RunDeckPanel");
            Region(_runDeckPanel, .748f, CollectionPanelBottom, .978f, .872f);
            StyleStonePanel(_runDeckPanel, CollectionPanel, CollectionPanelCornerRadius, CollectionBronze);
            _runDeckPanel.gameObject.SetActive(!IsTutorialCollectionMode);

            _runDeckTitleText = CollectionLabel(_runDeckPanel, "Title", After333Localization.T("collection.run_deck_title"), 25, CollectionCream, TextAnchor.MiddleCenter);
            RegisterLocalizedLabel(_runDeckTitleText, () => After333Localization.T("collection.run_deck_title"));
            Region(_runDeckTitleText.rectTransform, .04f, .932f, .96f, .988f);
            _runDeckSummaryText = CollectionLabel(_runDeckPanel, "Summary", string.Empty, 19, CollectionMuted, TextAnchor.MiddleCenter);
            Region(_runDeckSummaryText.rectTransform, .04f, .885f, .96f, .932f);

            // Top/full container: DeckList (holds active run rows OR No-Run C section: illustration + message + [Start Game])
            _runDeckListRoot = GalleryRect(_runDeckPanel, "DeckList");
            Region(_runDeckListRoot, .04f, .02f, .96f, .875f);
            PaintCollectionPanel(_runDeckListRoot, CollectionInk);
            RoundCorners(_runDeckListRoot, 12);

            _runDeckViewport = GalleryRect(_runDeckListRoot, "Viewport");
            _runDeckViewport.anchorMin = Vector2.zero;
            _runDeckViewport.anchorMax = Vector2.one;
            _runDeckViewport.offsetMin = new Vector2(6f, 6f);
            _runDeckViewport.offsetMax = new Vector2(-12f, -6f);
            PaintCollectionPanel(_runDeckViewport, Color.clear);
            if (_runDeckViewport.GetComponent<RectMask2D>() == null) _runDeckViewport.gameObject.AddComponent<RectMask2D>();
            _runDeckContent = GalleryRect(_runDeckViewport, "Content");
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
            var scroll = GalleryComponent<ScrollRect>(_runDeckListRoot);
            scroll.viewport = _runDeckViewport;
            scroll.content = _runDeckContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            var deckScrollbar = BuildSlimScrollbar(_runDeckListRoot, "DeckScrollbar");
            scroll.verticalScrollbar = deckScrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            var deckBottomFade = BuildBottomFadeOverlay(_runDeckListRoot, "DeckBottomFade");
            _runDeckScrollCue = GalleryComponent<OwnedCardsScrollCueController>(_runDeckListRoot);
            _runDeckScrollCue.Bind(scroll, deckScrollbar, deckBottomFade);

            // Stage 4 #19 (C section — visible when no active run): empty deck illustration + "진행 중인 런이 없습니다." + [게임 시작]
            _runDeckEmptyIllustration = GalleryRect(_runDeckListRoot, "EmptyDeckIllustration");
            _runDeckEmptyIllustration.anchorMin = _runDeckEmptyIllustration.anchorMax = new Vector2(.5f, .76f);
            _runDeckEmptyIllustration.pivot = new Vector2(.5f, .5f);
            _runDeckEmptyIllustration.sizeDelta = new Vector2(88f, 74f);
            _runDeckEmptyIllustration.anchoredPosition = Vector2.zero;
            var emptyDeckImg = GalleryComponent<Image>(_runDeckEmptyIllustration);
            emptyDeckImg.sprite = OwnedCardsPixelIcons.EmptyDeckIllustration();
            emptyDeckImg.preserveAspect = true;
            emptyDeckImg.color = Color.white;
            emptyDeckImg.raycastTarget = false;

            _runDeckEmptyText = CollectionLabel(_runDeckListRoot, "EmptyText", After333Localization.T("collection.run_deck_empty"), 20, CollectionCream, TextAnchor.MiddleCenter);
            RegisterLocalizedLabel(_runDeckEmptyText, () => After333Localization.T("collection.run_deck_empty"));
            Region(_runDeckEmptyText.rectTransform, .06f, .36f, .94f, .56f);
            _runDeckEmptyText.resizeTextForBestFit = true;
            _runDeckEmptyText.resizeTextMinSize = 14;
            _runDeckEmptyText.resizeTextMaxSize = 20;

            var startBtnRect = GalleryRect(_runDeckListRoot, "StartGameButton");
            Region(startBtnRect, .14f, .09f, .86f, .31f);
            PaintCollectionPanel(startBtnRect, new Color(.14f, .46f, .44f, .96f), true);
            RoundCorners(startBtnRect, 12);
            DetailFrame(startBtnRect, "Rim", 0f, 12, 2).color = CollectionBronze;
            _runDeckStartGameButton = GalleryComponent<Button>(startBtnRect);
            _runDeckStartGameButton.targetGraphic = startBtnRect.GetComponent<Image>();
            _runDeckStartGameButton.onClick.RemoveAllListeners();
            _runDeckStartGameButton.onClick.AddListener(StartGameFromCollectionUi);
            _runDeckStartGameLabel = CollectionLabel(startBtnRect, "Label", After333Localization.T("collection.start_game"), 22, CollectionCream, TextAnchor.MiddleCenter);
            StretchFull(_runDeckStartGameLabel.rectTransform, 4f);
            RegisterLocalizedLabel(_runDeckStartGameLabel, () => After333Localization.T("collection.start_game"));

            // Stage 4 #19 (A section — immediately below C when no active run): Upgradeable Cards list
            _upgradeableSectionRoot = GalleryRect(_runDeckPanel, "UpgradeableSection");
            Region(_upgradeableSectionRoot, .04f, .02f, .96f, .58f);

            var divider = GalleryRect(_upgradeableSectionRoot, "Divider");
            Region(divider, .04f, .985f, .96f, .995f);
            PaintCollectionPanel(divider, new Color(.64f, .50f, .30f, .45f), false);

            _upgradeableHeaderText = CollectionLabel(_upgradeableSectionRoot, "UpgradeableTitle",
                After333Localization.T("collection.upgradeable_list_title"), 21, RunDeckUpgradeReadyColor, TextAnchor.MiddleCenter);
            Region(_upgradeableHeaderText.rectTransform, .02f, .875f, .98f, .975f);
            _upgradeableHeaderText.resizeTextForBestFit = true;
            _upgradeableHeaderText.resizeTextMinSize = 15;
            _upgradeableHeaderText.resizeTextMaxSize = 21;

            var upgList = GalleryRect(_upgradeableSectionRoot, "UpgradeableList");
            Region(upgList, 0f, 0f, 1f, .865f);
            PaintCollectionPanel(upgList, CollectionInk);
            RoundCorners(upgList, 12);

            var upgViewport = GalleryRect(upgList, "Viewport");
            upgViewport.anchorMin = Vector2.zero;
            upgViewport.anchorMax = Vector2.one;
            upgViewport.offsetMin = new Vector2(6f, 6f);
            upgViewport.offsetMax = new Vector2(-12f, -6f);
            PaintCollectionPanel(upgViewport, Color.clear);
            if (upgViewport.GetComponent<RectMask2D>() == null) upgViewport.gameObject.AddComponent<RectMask2D>();
            _upgradeableContent = GalleryRect(upgViewport, "Content");
            _upgradeableContent.anchorMin = new Vector2(0f, 1f);
            _upgradeableContent.anchorMax = new Vector2(1f, 1f);
            _upgradeableContent.pivot = new Vector2(.5f, 1f);
            _upgradeableContent.anchoredPosition = Vector2.zero;
            _upgradeableContent.sizeDelta = new Vector2(0f, _upgradeableContent.sizeDelta.y);
            var upgCol = GalleryComponent<VerticalLayoutGroup>(_upgradeableContent);
            upgCol.spacing = 4f;
            upgCol.childControlWidth = upgCol.childControlHeight = true;
            upgCol.childForceExpandWidth = true;
            upgCol.childForceExpandHeight = false;
            var upgFitter = GalleryComponent<ContentSizeFitter>(_upgradeableContent);
            upgFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var upgScroll = GalleryComponent<ScrollRect>(upgList);
            upgScroll.viewport = upgViewport;
            upgScroll.content = _upgradeableContent;
            upgScroll.horizontal = false;
            upgScroll.vertical = true;
            upgScroll.movementType = ScrollRect.MovementType.Clamped;
            upgScroll.scrollSensitivity = 36f;

            var upgScrollbar = BuildSlimScrollbar(upgList, "UpgradeableScrollbar");
            upgScroll.verticalScrollbar = upgScrollbar;
            upgScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            var upgBottomFade = BuildBottomFadeOverlay(upgList, "UpgradeableBottomFade");
            _upgradeableScrollCue = GalleryComponent<OwnedCardsScrollCueController>(upgList);
            _upgradeableScrollCue.Bind(upgScroll, upgScrollbar, upgBottomFade);

            _upgradeableEmptyText = CollectionLabel(upgList, "UpgradeableEmptyText",
                After333Localization.T("collection.upgradeable_empty"), 19, CollectionMuted, TextAnchor.MiddleCenter);
            RegisterLocalizedLabel(_upgradeableEmptyText, () => After333Localization.T("collection.upgradeable_empty"));
            StretchFull(_upgradeableEmptyText.rectTransform, 12f);

            _runDeckDirty = true;
        }

        private Scrollbar BuildSlimScrollbar(RectTransform parent, string name)
        {
            var barRect = GalleryRect(parent, name);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(1f, .5f);
            barRect.offsetMin = new Vector2(-8f, 8f);
            barRect.offsetMax = new Vector2(-2f, -8f);
            PaintCollectionPanel(barRect, new Color(1f, 1f, 1f, .08f), false);
            RoundCorners(barRect, 3);

            var slideArea = GalleryRect(barRect, "SlidingArea");
            StretchFull(slideArea);
            var handleRect = GalleryRect(slideArea, "Handle");
            StretchFull(handleRect);
            var handleImg = GalleryComponent<Image>(handleRect);
            handleImg.color = new Color(.64f, .54f, .34f, .72f);
            handleImg.raycastTarget = true;
            OwnedCardRoundedSprites.ApplySliced(handleImg, OwnedCardRoundedSprites.Filled(3));

            var scrollbar = GalleryComponent<Scrollbar>(barRect);
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImg;
            barRect.gameObject.SetActive(false);
            return scrollbar;
        }

        private GameObject BuildBottomFadeOverlay(RectTransform parent, string name)
        {
            var fadeRect = GalleryRect(parent, name);
            Region(fadeRect, 0f, 0f, 1f, .14f);
            fadeRect.SetAsLastSibling();
            var img = GalleryComponent<Image>(fadeRect);
            img.sprite = OwnedCardRoundedSprites.BottomFadeGradient();
            img.type = Image.Type.Simple;
            img.color = new Color(.014f, .038f, .048f, .88f);
            img.raycastTarget = false;
            fadeRect.gameObject.SetActive(false);
            return fadeRect.gameObject;
        }

        private void BuildCollectionFilterPopup(RectTransform root)
        {
            _filterPopupRoot = GalleryRect(root, "CollectionFilterPopup");
            StretchFull(_filterPopupRoot);
            var backdrop = GalleryRect(_filterPopupRoot, "Backdrop");
            StretchFull(backdrop);
            PaintCollectionPanel(backdrop, new Color(.005f, .012f, .018f, .78f));
            var backdropButton = GalleryComponent<Button>(backdrop);
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.targetGraphic = backdrop.GetComponent<Image>();
            backdropButton.onClick.RemoveAllListeners();
            backdropButton.onClick.AddListener(CloseCollectionFilterPopupFromUi);
            backdrop.SetAsFirstSibling();

            _filterPopupPanel = GalleryRect(_filterPopupRoot, "Panel");
            _filterPopupPanel.anchorMin = _filterPopupPanel.anchorMax = _filterPopupPanel.pivot = new Vector2(.5f, .5f);
            _filterPopupPanel.anchoredPosition = Vector2.zero;
            _filterPopupPanel.sizeDelta = new Vector2(1260f, 920f);
            StyleStonePanel(_filterPopupPanel, CollectionPopupPanel, 24, CollectionBronze);

            var title = CollectionLabel(_filterPopupPanel, "Title", After333Localization.T("collection.filter"), 30, CollectionCream, TextAnchor.MiddleLeft);
            RegisterLocalizedLabel(title, () => After333Localization.T("collection.filter"));
            Region(title.rectTransform, .04f, .915f, .5f, .98f);

            _filterChips.Clear();
            _filterGridSections.Clear();

            // 1. Card Kinds (Unit / Building / Spell) with clear icons
            FilterSection(_filterPopupPanel, "Kinds", () => After333Localization.T("collection.filter_kinds"), .825f, .895f, 3, 46f, new[]
            {
                ChipSpec(() => After333Localization.T("collection.filter_kind_unit"),
                    () => _collectionFilter.ToggleKind(OwnedCardDetailKind.Unit),
                    () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Unit),
                    sprite: LoadUiSprite(CombatLogIconFolder + "CrossedSwords")),
                ChipSpec(() => After333Localization.T("collection.filter_kind_building"),
                    () => _collectionFilter.ToggleKind(OwnedCardDetailKind.Building),
                    () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Building),
                    sprite: LoadUiSprite(CombatLogIconFolder + "IconBuild")),
                ChipSpec(() => After333Localization.T("collection.filter_kind_spell"),
                    () => _collectionFilter.ToggleKind(OwnedCardDetailKind.Spell),
                    () => _collectionFilter.Kinds.Contains(OwnedCardDetailKind.Spell),
                    sprite: LoadUiSprite(CombatLogIconFolder + "IconSpell"))
            });

            // 2. Rarities with rarity-coded colors
            var rarities = new[] { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare, CardRarity.Unique, CardRarity.Legendary };
            var rarityChips = new FilterChipSpec[rarities.Length];
            for (var i = 0; i < rarities.Length; i++)
            {
                var rarity = rarities[i];
                var rarityColor = ResolveRarityColor(rarity);
                rarityChips[i] = ChipSpec(
                    () => OwnedCardDetailModel.FormatRarityLabel(rarity),
                    () => Toggle(_collectionFilter.Rarities, rarity),
                    () => _collectionFilter.Rarities.Contains(rarity),
                    rarityColor: rarityColor);
            }
            FilterSection(_filterPopupPanel, "Rarities", () => After333Localization.T("collection.filter_rarities"), .740f, .810f, 5, 46f, rarityChips);

            // 3. Cost Resources with resource icons (Mana / Qi / Power / Gold / Free synced with 0)
            FilterSection(_filterPopupPanel, "Costs", () => After333Localization.T("collection.filter_costs"), .655f, .725f, 5, 46f, new[]
            {
                ChipSpec(() => After333Localization.T("collection.filter_cost_mana"),
                    () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Mana),
                    () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Mana),
                    texture: LoadCostIcon(OwnedCardCostResource.Mana)),
                ChipSpec(() => After333Localization.T("collection.filter_cost_qi"),
                    () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Qi),
                    () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Qi),
                    texture: LoadCostIcon(OwnedCardCostResource.Qi)),
                ChipSpec(() => After333Localization.T("collection.filter_cost_power"),
                    () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Power),
                    () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Power),
                    texture: LoadCostIcon(OwnedCardCostResource.Power)),
                ChipSpec(() => After333Localization.T("collection.filter_cost_gold"),
                    () => Toggle(_collectionFilter.CostResources, OwnedCardCostResource.Gold),
                    () => _collectionFilter.CostResources.Contains(OwnedCardCostResource.Gold),
                    texture: LoadCostIcon(OwnedCardCostResource.Gold)),
                ChipSpec(() => After333Localization.T("collection.filter_cost_free"),
                    () => _collectionFilter.ToggleFreeCost(),
                    () => _collectionFilter.IsCostZeroSelected,
                    sprite: OwnedCardsPixelIcons.FreeZero(),
                    iconTint: CollectionMuted)
            });

            // 4. Stage 3: Combined Cost Value buckets (0..6 and 7+), synced with Free for bucket 0
            var costBucketSpecs = new FilterChipSpec[8];
            for (var c = 0; c < 8; c++)
            {
                var bucket = c;
                var labelText = bucket == OwnedCardCollectionFilter.CostSevenPlusBucket ? "7+" : bucket.ToString();
                costBucketSpecs[c] = ChipSpec(
                    () => labelText,
                    () => _collectionFilter.ToggleCostBucket(bucket),
                    () => bucket == 0 ? _collectionFilter.IsCostZeroSelected : _collectionFilter.CostValues.Contains(bucket));
            }
            FilterSection(_filterPopupPanel, "CostValues", () => After333Localization.T("collection.filter_cost_value"), .570f, .640f, 8, 44f, costBucketSpecs);

            // 5. Ownership (selecting Unowned clears UpgradeReadyOnly)
            FilterSection(_filterPopupPanel, "Ownership", () => After333Localization.T("collection.filter_ownership"), .485f, .555f, 3, 46f, new[]
            {
                ChipSpec(() => After333Localization.T("collection.tab_all"),
                    () => _collectionFilter.SetOwnership(OwnedCardOwnershipFilter.All),
                    () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.All),
                ChipSpec(() => After333Localization.T("collection.filter_owned"),
                    () => _collectionFilter.SetOwnership(OwnedCardOwnershipFilter.Owned),
                    () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.Owned),
                ChipSpec(() => After333Localization.T("collection.filter_unowned"),
                    () => _collectionFilter.SetOwnership(OwnedCardOwnershipFilter.Unowned),
                    () => _collectionFilter.Ownership == OwnedCardOwnershipFilter.Unowned)
            });

            // 6. Upgrade Ready (synced with quick toggle; turning ON while Unowned switches to Owned)
            FilterSection(_filterPopupPanel, "Upgrade", () => After333Localization.T("collection.filter_upgrade"), .400f, .470f, 3, 46f, new[]
            {
                ChipSpec(() => After333Localization.T("collection.filter_upgrade_ready"),
                    () => _collectionFilter.SetUpgradeReadyOnly(!_collectionFilter.UpgradeReadyOnly),
                    () => _collectionFilter.UpgradeReadyOnly,
                    sprite: OwnedCardsPixelIcons.UpArrow(),
                    iconTint: RunDeckUpgradeReadyColor,
                    isQuickUpgrade: true)
            });

            // 7. Races (auto-cleared & disabled when Unit kind is excluded)
            var races = new[] { UnitRace.Human, UnitRace.Elf, UnitRace.Orc, UnitRace.Goblin, UnitRace.Undead, UnitRace.Vampire, UnitRace.Dragon, UnitRace.Beast, UnitRace.Elemental, UnitRace.Robot };
            var raceChips = new FilterChipSpec[races.Length];
            for (var i = 0; i < races.Length; i++)
            {
                var race = races[i];
                raceChips[i] = ChipSpec(
                    () => OwnedCardDetailModel.FormatUnitRaces(new[] { race }),
                    () => { if (!_collectionFilter.IsRaceFilterDisabled) Toggle(_collectionFilter.Races, race); },
                    () => !_collectionFilter.IsRaceFilterDisabled && _collectionFilter.Races.Contains(race),
                    isDisabled: () => _collectionFilter.IsRaceFilterDisabled);
            }
            FilterSection(_filterPopupPanel, "Races", () => After333Localization.T("collection.filter_races"), .200f, .385f, 5, 46f, raceChips);

            var reset = CollectionChip(_filterPopupPanel, "ResetButton", After333Localization.T("collection.filter_reset"), .52f, .045f, .72f, .135f);
            RegisterLocalizedLabel(reset.Label, () => After333Localization.T("collection.filter_reset"));
            reset.Button.onClick.RemoveAllListeners();
            reset.Button.onClick.AddListener(() => { _collectionFilter.ResetPopupSections(); ApplyCollectionFilterFromUi(); });
            var close = CollectionChip(_filterPopupPanel, "CloseButton", After333Localization.T("common.close"), .75f, .045f, .95f, .135f);
            RegisterLocalizedLabel(close.Label, () => After333Localization.T("common.close"));
            close.Button.onClick.RemoveAllListeners();
            close.Button.onClick.AddListener(CloseCollectionFilterPopupFromUi);

            if (_detailModalRoot != null) _detailModalRoot.SetAsLastSibling();
            if (!_filterPopupOpen) _filterPopupRoot.gameObject.SetActive(false);
        }

        private void ResizeFilterPopupLayout(Vector2 rootSize)
        {
            if (_filterPopupPanel == null) return;
            var panelWidth = Mathf.Min(1260f, rootSize.x * 0.90f);
            var panelHeight = Mathf.Min(920f, rootSize.y * 0.88f);
            _filterPopupPanel.sizeDelta = new Vector2(panelWidth, panelHeight);
            var areaWidth = panelWidth * 0.74f; // chips live in [0.22..0.96]

            for (var i = 0; i < _filterGridSections.Count; i++)
            {
                var section = _filterGridSections[i];
                if (section.Grid == null) continue;
                var cols = Mathf.Max(1, section.Columns);
                var spacingX = cols >= 8 ? 6f : 10f;
                var cellWidth = Mathf.Floor((areaWidth - (cols - 1) * spacingX) / cols);
                section.Grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                section.Grid.constraintCount = cols;
                section.Grid.cellSize = new Vector2(Mathf.Max(42f, cellWidth), section.RowHeight);
                section.Grid.spacing = new Vector2(spacingX, 8f);
            }
        }

        private bool _filterPopupOpen;

        private struct FilterChipSpec
        {
            public Func<string> Label;
            public Action Toggle;
            public Func<bool> IsOn;
            public Func<bool> IsDisabled;
            public Sprite IconSprite;
            public Texture2D IconTexture;
            public Color IconTint;
            public Color? RarityColor;
            public bool IsQuickUpgrade;
        }

        private static FilterChipSpec ChipSpec(Func<string> label, Action toggle, Func<bool> isOn,
            Sprite sprite = null, Texture2D texture = null, Color? iconTint = null,
            Color? rarityColor = null, Func<bool> isDisabled = null, bool isQuickUpgrade = false)
        {
            return new FilterChipSpec
            {
                Label = label,
                Toggle = toggle,
                IsOn = isOn,
                IsDisabled = isDisabled,
                IconSprite = sprite,
                IconTexture = texture,
                IconTint = iconTint ?? Color.white,
                RarityColor = rarityColor,
                IsQuickUpgrade = isQuickUpgrade
            };
        }

        private void FilterSection(RectTransform panel, string name, Func<string> label, float y0, float y1,
            int columns, float rowHeight, FilterChipSpec[] chips)
        {
            var caption = CollectionLabel(panel, name + "Label", label(), 22, CollectionMuted, TextAnchor.MiddleLeft);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 15;
            caption.resizeTextMaxSize = 22;
            RegisterLocalizedLabel(caption, label);
            Region(caption.rectTransform, .035f, y0, .205f, y1);
            var area = GalleryRect(panel, name + "Chips");
            Region(area, .22f, y0, .96f, y1);
            var grid = GalleryComponent<GridLayoutGroup>(area);
            grid.cellSize = new Vector2(150f, rowHeight);
            grid.spacing = new Vector2(columns >= 8 ? 6f : 10f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperLeft;
            _filterGridSections.Add(new FilterGridSectionLayout(grid, columns, rowHeight));

            for (var i = 0; i < chips.Length; i++)
            {
                var spec = chips[i];
                var view = CollectionChip(area, name + "_" + i, spec.Label(), 0f, 0f, 1f, 1f,
                    isQuickUpgrade: spec.IsQuickUpgrade,
                    iconSprite: spec.IconSprite,
                    iconTexture: spec.IconTexture,
                    iconTint: spec.IconTint,
                    rarityColor: spec.RarityColor);
                RegisterLocalizedLabel(view.Label, spec.Label);
                view.Button.onClick.RemoveAllListeners();
                view.Button.onClick.AddListener(() => { spec.Toggle(); ApplyCollectionFilterFromUi(); });
                view.IsOn = spec.IsOn;
                view.IsDisabled = spec.IsDisabled;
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

        private CollectionChipView CollectionChip(RectTransform parent, string name, string label, float x0, float y0, float x1, float y1,
            bool isTab = false, bool isQuickUpgrade = false, Sprite iconSprite = null, Texture2D iconTexture = null,
            Color? iconTint = null, Color? rarityColor = null)
        {
            var rect = GalleryRect(parent, name);
            if (parent.GetComponent<LayoutGroup>() == null) Region(rect, x0, y0, x1, y1);
            PaintCollectionPanel(rect, isTab ? CollectionTabIdle : CollectionInk);
            RoundCorners(rect, 12);
            var rim = DetailFrame(rect, "Rim", 0f, 12, 2);
            rim.color = rarityColor.HasValue ? rarityColor.Value : (isTab ? CollectionTabIdleRim : new Color(.30f, .44f, .46f, .40f));
            var button = GalleryComponent<Button>(rect);
            button.targetGraphic = rect.GetComponent<Image>();

            var hasIcon = iconSprite != null || iconTexture != null || rarityColor.HasValue;
            Image spriteIconImg = null;
            RawImage texIconImg = null;
            if (hasIcon)
            {
                var iconRect = GalleryRect(rect, "ChipIcon");
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, .5f);
                iconRect.pivot = new Vector2(0f, .5f);
                var iconSz = rarityColor.HasValue ? 14f : 22f;
                iconRect.sizeDelta = new Vector2(iconSz, iconSz);
                iconRect.anchoredPosition = new Vector2(10f, 0f);
                if (iconTexture != null)
                {
                    texIconImg = GalleryComponent<RawImage>(iconRect);
                    texIconImg.texture = iconTexture;
                    texIconImg.color = iconTint ?? Color.white;
                    texIconImg.raycastTarget = false;
                }
                else
                {
                    spriteIconImg = GalleryComponent<Image>(iconRect);
                    spriteIconImg.sprite = rarityColor.HasValue ? OwnedCardsPixelIcons.DamageDot() : iconSprite;
                    spriteIconImg.preserveAspect = true;
                    spriteIconImg.color = rarityColor ?? (iconTint ?? Color.white);
                    spriteIconImg.raycastTarget = false;
                }
            }

            var text = CollectionLabel(rect, "Label", label, isTab ? 22 : 20, CollectionCream, TextAnchor.MiddleCenter);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 13;
            text.resizeTextMaxSize = isTab ? 22 : 20;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(hasIcon ? (rarityColor.HasValue ? 28f : 36f) : 4f, 2f);
            text.rectTransform.offsetMax = new Vector2(-4f, -2f);

            return new CollectionChipView(rect.GetComponent<Image>(), rim, button, text, spriteIconImg, texIconImg,
                isTab, isQuickUpgrade, rarityColor);
        }

        private static Sprite LoadUiSprite(string path)
        {
            var s = Resources.Load<Sprite>(path);
            if (s != null) return s;
            var t = Resources.Load<Texture2D>(path);
            if (t == null) return null;
            return Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(.5f, .5f), 100f);
        }

        private Text CollectionLabel(RectTransform parent, string name, string value, int size, Color color, TextAnchor alignment)
        {
            var label = GalleryLabel(parent, name, value, size, color, alignment);
            ApplyDetailFont(label);
            return label;
        }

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
            var showSearchBar = !tutorial && _searchBarOpen;
            if (_collectionToolbar != null)
            {
                _collectionToolbar.gameObject.SetActive(showSearchBar);
                if (showSearchBar) _collectionToolbar.SetAsLastSibling();
            }
            if (_cardGridRoot != null && Mathf.Abs(_cardGridRoot.anchorMax.y - 1f) > 0.001f)
            {
                _cardGridRoot.anchorMax = new Vector2(_cardGridRoot.anchorMax.x, 1f);
                _gridRestPositionKnown = false;
            }
            RefreshHeaderWalletVisibilityForSearch();
            if (_searchClearButton != null) _searchClearButton.gameObject.SetActive(!string.IsNullOrEmpty(_collectionFilter.SearchQuery));
            if (_quickUpgradeToggle != null)
            {
                if (_quickUpgradeToggle.Background != null) _quickUpgradeToggle.Background.gameObject.SetActive(!tutorial);
                _quickUpgradeToggle.Paint(_collectionFilter.UpgradeReadyOnly, false);
            }
            if (_headerSearchButton != null)
            {
                _headerSearchButton.gameObject.SetActive(!tutorial);
                var searchHighlighted = _searchBarOpen || !string.IsNullOrEmpty(_collectionFilter.SearchQuery);
                if (_headerSearchBg != null) _headerSearchBg.color = searchHighlighted ? CollectionTabSelected : CollectionTabIdle;
                if (_headerSearchRim != null) _headerSearchRim.color = searchHighlighted ? new Color(.98f, .84f, .42f, .95f) : CollectionBronze;
                if (_headerSearchIcon != null) _headerSearchIcon.color = searchHighlighted ? CollectionTabSelectedText : CollectionCream;
            }

            foreach (var tab in _collectionTabs)
                tab.View.Paint(Nullable.Equals(tab.Value, _collectionFilter.Affiliation), false);
            foreach (var chip in _filterChips)
            {
                var disabled = chip.IsDisabled != null && chip.IsDisabled();
                chip.Paint(!disabled && chip.IsOn != null && chip.IsOn(), disabled);
            }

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
                    if (!visible) continue;
                    var activeDot = i == _currentPageIndex;
                    _pageDots[i].color = activeDot ? CollectionDotActive : CollectionDotIdle;
                    // Stage 4: circular idle dots (12x12) + elongated gold active pill (28x12).
                    if (i < _pageDotLayouts.Count && _pageDotLayouts[i] != null)
                    {
                        _pageDotLayouts[i].preferredWidth = activeDot ? 28f : 12f;
                        _pageDotLayouts[i].preferredHeight = 12f;
                    }
                }
            }

            if (_runDeckPanel != null)
            {
                _runDeckPanel.gameObject.SetActive(!tutorial);
                if (_runDeckDirty && !tutorial) RenderRunDeckPanel();
            }
        }

        private void RefreshHeaderWalletVisibilityForSearch()
        {
            if (_accountText == null) return;
            var hideWallet = !IsTutorialCollectionMode && _searchBarOpen && !_isCardDetailOpen && _headerSearchOverlapsWallet;
            var group = _accountText.GetComponent<CanvasGroup>();
            if (hideWallet)
            {
                if (group == null) group = _accountText.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            else if (group != null)
            {
                group.alpha = 1f;
                group.blocksRaycasts = true;
                group.interactable = true;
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
                return byCost != 0 ? byCost : string.CompareOrdinal(left.CardId, right.CardId);
            });

            var hasDeck = order.Count > 0;

            // Toggle between Active Run Deck mode and No-Run C+A mode (Stage 4 #19)
            if (_runDeckListRoot != null)
            {
                Region(_runDeckListRoot, .04f, hasDeck ? .02f : .595f, .96f, hasDeck ? .875f : .918f);
            }
            if (_runDeckViewport != null) _runDeckViewport.gameObject.SetActive(hasDeck);
            if (_runDeckEmptyText != null) _runDeckEmptyText.gameObject.SetActive(!hasDeck);
            if (_runDeckEmptyIllustration != null) _runDeckEmptyIllustration.gameObject.SetActive(!hasDeck);
            if (_runDeckStartGameButton != null)
            {
                _runDeckStartGameButton.gameObject.SetActive(!hasDeck);
                RefreshRunDeckStartButton();
            }
            if (_upgradeableSectionRoot != null) _upgradeableSectionRoot.gameObject.SetActive(!hasDeck);

            if (_runDeckSummaryText != null)
            {
                _runDeckSummaryText.text = !hasDeck
                    ? string.Empty
                    : _activeRun != null
                        ? After333Localization.Tf("collection.run_deck_summary_record", _activeRunDeckIds.Count, _activeRun.ResolvedWins, _activeRun.ResolvedLosses)
                        : After333Localization.Tf("collection.run_deck_summary", _activeRunDeckIds.Count);
            }

            if (hasDeck)
            {
                for (var i = 0; i < Mathf.Max(order.Count, _runDeckContent.childCount); i++)
                {
                    var row = GalleryRect(_runDeckContent, "Row" + i);
                    var visible = i < order.Count;
                    row.gameObject.SetActive(visible);
                    if (!visible) continue;
                    var item = order[i];
                    ConfigureRightPanelRow(row, item, "×" + counts[item.CardId], item.IsUpgradeReady, isUpgradeableList: false);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(_runDeckContent);
                _runDeckScrollCue?.Refresh();
            }
            else
            {
                for (var i = 0; i < _runDeckContent.childCount; i++)
                    _runDeckContent.GetChild(i).gameObject.SetActive(false);
                _runDeckScrollCue?.Refresh();
                RenderUpgradeableCardsList();
            }
        }

        private void RenderUpgradeableCardsList()
        {
            if (_upgradeableContent == null) return;
            var readyItems = new List<OwnedCardCollectionItem>();
            for (var i = 0; i < _collectionItems.Count; i++)
            {
                if (_collectionItems[i].IsUpgradeReady) readyItems.Add(_collectionItems[i]);
            }
            readyItems.Sort(OwnedCardCollectionQuery.Compare);

            if (_upgradeableHeaderText != null)
            {
                _upgradeableHeaderText.text = readyItems.Count > 0
                    ? After333Localization.Tf("collection.upgradeable_list_title_count", readyItems.Count)
                    : After333Localization.T("collection.upgradeable_list_title");
            }
            if (_upgradeableEmptyText != null) _upgradeableEmptyText.gameObject.SetActive(readyItems.Count == 0);

            for (var i = 0; i < Mathf.Max(readyItems.Count, _upgradeableContent.childCount); i++)
            {
                var row = GalleryRect(_upgradeableContent, "UpgradeRow" + i);
                var visible = i < readyItems.Count;
                row.gameObject.SetActive(visible);
                if (!visible) continue;
                var item = readyItems[i];
                var stars = GridStars(item.UpgradeLevel);
                var rightCaption = EconomyConfigState.TryGetNextUpgradeCost(item.UpgradeLevel, out var cost)
                    ? $"{stars} {item.CopyCount}/{cost.RequiredCopyCount}"
                    : stars;
                ConfigureRightPanelRow(row, item, rightCaption, true, isUpgradeableList: true);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_upgradeableContent);
            _upgradeableScrollCue?.Refresh();
        }

        private void ConfigureRightPanelRow(RectTransform row, OwnedCardCollectionItem item, string rightText,
            bool showUpgradeReady, bool isUpgradeableList)
        {
            PaintCollectionPanel(row, new Color(1f, 1f, 1f, .06f));
            RoundCorners(row, 8);
            GalleryComponent<LayoutElement>(row).preferredHeight = 50f;
            var cardId = item.CardId;

            // Long-press opens existing shared preview (Stage 4 #21)
            var hold = GalleryComponent<CardHoldPreview>(row);
            hold.Configure(
                () => !IsTutorialCollectionMode ? cardId : null,
                owner => ShowGridHoldPreview(owner, cardId));

            var button = GalleryComponent<Button>(row);
            button.targetGraphic = row.GetComponent<Image>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                if (hold != null && hold.SuppressClick) return;
                OpenCardDetailFromRunDeck(cardId);
            });

            var strip = GalleryRect(row, "Rarity");
            Region(strip, .015f, .15f, .045f, .85f);
            PaintCollectionPanel(strip, ResolveRarityColor(item.Rarity), false);

            var name = CollectionLabel(row, "Name", item.DisplayName, isUpgradeableList ? 21 : RunDeckRowFontSize, Color.white, TextAnchor.MiddleLeft);
            Region(name.rectTransform, .068f, 0f, isUpgradeableList ? .58f : .78f, 1f);
            name.horizontalOverflow = isUpgradeableList ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            name.resizeTextForBestFit = isUpgradeableList;
            name.resizeTextMinSize = 14;
            name.resizeTextMaxSize = isUpgradeableList ? 21 : RunDeckRowFontSize;

            var countText = CollectionLabel(row, "Count", rightText, isUpgradeableList ? 18 : RunDeckRowFontSize,
                isUpgradeableList ? RunDeckUpgradeReadyColor : Color.white, TextAnchor.MiddleRight);
            countText.supportRichText = isUpgradeableList;
            Region(countText.rectTransform, isUpgradeableList ? .56f : .78f, 0f, isUpgradeableList ? .87f : .96f, 1f);
            countText.resizeTextForBestFit = isUpgradeableList;
            countText.resizeTextMinSize = 13;
            countText.resizeTextMaxSize = isUpgradeableList ? 18 : RunDeckRowFontSize;

            var frame = DetailFrame(row, "UpgradeFrame", 0f, 8, 2);
            frame.color = RunDeckUpgradeReadyColor;
            frame.gameObject.SetActive(showUpgradeReady);

            var arrow = GalleryRect(row, "UpgradeArrow");
            Region(arrow, isUpgradeableList ? .89f : .79f, .2f, isUpgradeableList ? .97f : .85f, .8f);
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
            arrow.gameObject.SetActive(showUpgradeReady);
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

        public bool IsSearchBarOpen => _searchBarOpen;

        public void ToggleSearchBarFromUi()
        {
            if (IsTutorialCollectionMode) return;
            SetSearchBarOpen(!_searchBarOpen);
        }

        public void OpenSearchBarFromUi()
        {
            if (IsTutorialCollectionMode) return;
            SetSearchBarOpen(true);
        }

        public void CloseSearchBarFromUi()
        {
            SetSearchBarOpen(false);
        }

        private void SetSearchBarOpen(bool open)
        {
            var next = open && !IsTutorialCollectionMode;
            _searchBarOpen = next;
            RefreshCollectionChrome();
            if (_searchBarOpen && _searchInput != null && UnityEngine.Application.isPlaying)
            {
                _searchInput.ActivateInputField();
                _searchInput.MoveTextEnd(false);
            }
        }

        public void SetSearchQueryFromUi(string query)
        {
            if (IsTutorialCollectionMode) return;
            var normalized = query ?? string.Empty;
            if (_searchInput != null && !string.Equals(_searchInput.text, normalized, StringComparison.Ordinal))
                SyncSearchInputWithoutNotify(normalized);
            if (_searchClearButton != null) _searchClearButton.gameObject.SetActive(!string.IsNullOrEmpty(normalized));
            if (string.Equals(_collectionFilter.SearchQuery, normalized, StringComparison.Ordinal)) return;
            _collectionFilter.SearchQuery = normalized;
            ApplyCollectionFilterFromUi();
        }

        public void ClearSearchQueryFromUi()
        {
            if (IsTutorialCollectionMode) return;
            _collectionFilter.SearchQuery = string.Empty;
            SyncSearchInputWithoutNotify(string.Empty);
            ApplyCollectionFilterFromUi();
        }

        private void SyncSearchInputWithoutNotify(string value)
        {
            var safe = value ?? string.Empty;
            if (_searchInput != null)
            {
                _searchInput.SetTextWithoutNotify(safe);
                if (_searchInput.textComponent != null) _searchInput.textComponent.text = safe;
                _searchInput.ForceLabelUpdate();
            }
            if (_searchClearButton != null) _searchClearButton.gameObject.SetActive(!string.IsNullOrEmpty(safe));
        }

        public void ToggleQuickUpgradeReadyFromUi()
        {
            if (IsTutorialCollectionMode) return;
            _collectionFilter.SetUpgradeReadyOnly(!_collectionFilter.UpgradeReadyOnly);
            ApplyCollectionFilterFromUi();
        }

        public void ResetAllCollectionFiltersFromUi()
        {
            if (IsTutorialCollectionMode) return;
            _collectionFilter.ResetAll();
            _searchBarOpen = false;
            SyncSearchInputWithoutNotify(string.Empty);
            ApplyCollectionFilterFromUi();
        }

        private void RefreshRunDeckStartButton()
        {
            if (_runDeckStartGameButton != null)
                _runDeckStartGameButton.interactable = !RequestBusy && !_loadFailed && !IsTutorialCollectionMode;
        }

        public void StartGameFromCollectionUi()
        {
            // Existing route to Start scene; never triggers automatic payment or ticket deduction here.
            if (IsTutorialCollectionMode || RequestBusy || _loadFailed || IsCopyPurchasePopupOpen) return;
            ReturnToStartSceneFromUi();
        }

        public void SelectCollectionTabFromUi(CardAffiliation? affiliation)
        {
            if (IsTutorialCollectionMode) return;
            _collectionFilter.Affiliation = affiliation;
            ApplyCollectionFilterFromUi();
        }

        public void JumpToPageFromUi(int pageIndex)
        {
            if (!CanSwipeCollectionGrid()) return;
            var pageCount = CalculatePageCount();
            var target = Mathf.Clamp(pageIndex, 0, pageCount - 1);
            if (target == _currentPageIndex) return;
            var dir = target > _currentPageIndex ? 1 : -1;
            _currentPageIndex = target;
            RenderCurrentPage();
            PlayGridPageSlide(dir);
        }

        private bool CanSwipeCollectionGrid()
        {
            return !IsTutorialCollectionMode && !_isCardDetailOpen && !IsCopyPurchasePopupOpen &&
                   !_filterPopupOpen && !_loadFailed && !_isRefreshing && CalculatePageCount() > 1;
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
                if (transform is RectTransform rt) ResizeFilterPopupLayout(rt.rect.size.x > 100f ? rt.rect.size : new Vector2(1920f, 1080f));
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

        // The new page slides in from the arrow's / swipe's side.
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

        private sealed class FilterGridSectionLayout
        {
            public FilterGridSectionLayout(GridLayoutGroup grid, int columns, float rowHeight)
            {
                Grid = grid;
                Columns = columns;
                RowHeight = rowHeight;
            }

            public GridLayoutGroup Grid { get; }
            public int Columns { get; }
            public float RowHeight { get; }
        }

        private sealed class CollectionChipView
        {
            private readonly bool _isTab;
            private readonly bool _isQuickUpgrade;
            private readonly Color? _rarityColor;
            private readonly Image _rim;
            private readonly Image _spriteIcon;
            private readonly RawImage _texIcon;

            public CollectionChipView(Image background, Image rim, Button button, Text label,
                Image spriteIcon, RawImage texIcon, bool isTab, bool isQuickUpgrade, Color? rarityColor)
            {
                Background = background;
                _rim = rim;
                Button = button;
                Label = label;
                _spriteIcon = spriteIcon;
                _texIcon = texIcon;
                _isTab = isTab;
                _isQuickUpgrade = isQuickUpgrade;
                _rarityColor = rarityColor;
            }

            public Image Background { get; }
            public Button Button { get; }
            public Text Label { get; }
            public Func<bool> IsOn { get; set; }
            public Func<bool> IsDisabled { get; set; }

            public void Paint(bool selected, bool disabled)
            {
                if (Button != null) Button.interactable = !disabled;
                if (disabled)
                {
                    if (Background != null) Background.color = new Color(.03f, .05f, .06f, .42f);
                    if (_rim != null) _rim.color = new Color(.28f, .34f, .36f, .24f);
                    if (Label != null) Label.color = new Color(.55f, .62f, .64f, .46f);
                    if (_spriteIcon != null) _spriteIcon.color = new Color(.55f, .62f, .64f, .40f);
                    if (_texIcon != null) _texIcon.color = new Color(.55f, .62f, .64f, .40f);
                    return;
                }

                if (_isQuickUpgrade)
                {
                    if (Background != null) Background.color = selected ? CollectionQuickUpgradeOn : CollectionTabIdle;
                    if (_rim != null) _rim.color = selected ? CollectionQuickUpgradeRim : new Color(.28f, .58f, .38f, .62f);
                    if (Label != null) Label.color = selected ? Color.white : new Color(.74f, .96f, .80f, 1f);
                    if (_spriteIcon != null) _spriteIcon.color = selected ? Color.white : RunDeckUpgradeReadyColor;
                    return;
                }

                if (_rarityColor.HasValue)
                {
                    var rc = _rarityColor.Value;
                    if (Background != null)
                        Background.color = selected ? new Color(rc.r, rc.g, rc.b, .92f) : new Color(rc.r * .22f, rc.g * .22f, rc.b * .22f, .86f);
                    if (_rim != null)
                        _rim.color = selected ? Color.Lerp(rc, Color.white, .45f) : new Color(rc.r, rc.g, rc.b, .78f);
                    if (Label != null)
                        Label.color = selected ? new Color(.09f, .07f, .02f, 1f) : CollectionCream;
                    if (_spriteIcon != null)
                        _spriteIcon.color = selected ? Color.white : rc;
                    return;
                }

                if (Background != null)
                    Background.color = selected ? CollectionTabSelected : (_isTab ? CollectionTabIdle : CollectionInk);
                if (_rim != null)
                    _rim.color = selected ? new Color(.98f, .84f, .42f, .95f) : (_isTab ? CollectionTabIdleRim : new Color(.32f, .48f, .50f, .42f));
                if (Label != null)
                    Label.color = selected ? CollectionTabSelectedText : CollectionCream;
                if (_spriteIcon != null)
                    _spriteIcon.color = selected ? CollectionTabSelectedText : Color.white;
                if (_texIcon != null)
                    _texIcon.color = Color.white;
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
