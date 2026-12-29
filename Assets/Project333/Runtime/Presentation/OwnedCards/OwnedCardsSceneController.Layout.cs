using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Shared by the existing scene, runtime materialization, and the editor builder.
    public sealed partial class OwnedCardsSceneController
    {
        private static readonly Color CollectionInk = new Color(.022f, .052f, .064f, .90f);
        private static readonly Color CollectionPanel = new Color(.035f, .086f, .104f, .80f);
        private static readonly Color CollectionPopupPanel = new Color(.042f, .096f, .118f, .96f);
        private static readonly Color CollectionBronze = new Color(.64f, .50f, .30f, .90f);
        private static readonly Color CollectionGold = new Color(.78f, .59f, .29f, 1f);
        private static readonly Color CollectionCream = new Color(.96f, .89f, .72f, 1f);
        private static readonly Color CollectionMuted = new Color(.63f, .77f, .76f, 1f);
        private static readonly Color CollectionSlotTint = new Color(.024f, .058f, .072f, .76f);
        private static readonly Color CollectionInnerShadowTint = new Color(0f, .01f, .016f, .38f);
        private RectTransform _detailModalRoot;
        private Text _detailStatusText;
        private Button _detailCloseButton;
        private ScrollRect _detailScroll;
        private CanvasGroup _galleryInteraction;
        private CanvasGroup _headerInteraction;
        private OwnedCardsGalleryAtmosphere _galleryAtmosphere;
        private bool _galleryWasInteractable;
        private bool _headerWasInteractable;
        private bool _isCardDetailOpen;
        private GameObject _selectionBeforeDetail;
        private Vector2 _lastModalAvailableSize;
        private Vector2 _lastResponsiveRootSize;
        private const int DetailModalWalletSortingOrder = 50;

        public bool IsCardDetailOpen => _isCardDetailOpen;

        private void OpenCardDetail()
        {
            if (_detailModalRoot == null) return;
            var opening = !_isCardDetailOpen;
            if (opening)
            {
                _selectionBeforeDetail = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                _galleryWasInteractable = _galleryInteraction == null || _galleryInteraction.interactable;
                _headerWasInteractable = _headerInteraction == null || _headerInteraction.interactable;
                // Older status messages are not replayed when the window opens.
                _detailStatusVisibleUntil = 0f;
            }
            _isCardDetailOpen = true;
            if (_galleryInteraction != null) _galleryInteraction.interactable = false;
            if (_headerInteraction != null) _headerInteraction.interactable = false;
            _detailModalRoot.gameObject.SetActive(true);
            _detailModalRoot.SetAsLastSibling();
            SetWalletAboveDetailBackdrop(true);
            ResizeCardDetailWindow();
            Canvas.ForceUpdateCanvases();
            if (_detailScroll != null)
            {
                _detailScroll.StopMovement();
                _detailScroll.verticalNormalizedPosition = 1f;
            }
            RefreshDetailEffectScrollHint();
            if (EventSystem.current != null && _detailCloseButton != null)
                EventSystem.current.SetSelectedGameObject(_detailCloseButton.gameObject);
            RefreshDetailStatusVisibility();
            // Short scale-and-fade entrance (user 2026-12-02); a refresh of an open window does not replay it.
            if (opening) PlayDetailPanelEntrance(.92f, 0f, 0f);
        }

        public void CloseCardDetailFromUi()
        {
            if (IsCopyPurchasePopupOpen) { CloseCopyPurchaseFromUi(); return; }
            if (IsTutorialCollectionMode && isActiveAndEnabled && !_tutorialCollectionAllowDismiss) return;
            if (!_isCardDetailOpen) return;
            _isCardDetailOpen = false;
            StopDetailPanelAnimation();
            StopUpgradeCelebration();
            StopCopyPurchaseSuccessVfx();
            SetWalletAboveDetailBackdrop(false);
            if (_detailModalRoot != null) _detailModalRoot.gameObject.SetActive(false);
            if (_galleryInteraction != null) _galleryInteraction.interactable = _galleryWasInteractable;
            if (_headerInteraction != null) _headerInteraction.interactable = _headerWasInteractable;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_selectionBeforeDetail != null && _selectionBeforeDetail.activeInHierarchy
                    ? _selectionBeforeDetail : null);
            _selectionBeforeDetail = null;
            // Only dismiss presentation: an in-flight server upgrade keeps its original request ID.
        }

        private void ApplyCollectionGalleryLayout()
        {
            if (_cardGridRoot == null || !(transform is RectTransform root)) return;
            _collectionVisualVersion = 2;
            _gridSlotColor = CollectionSlotTint;
            _gridSlotEmptyArtworkColor = new Color(.065f, .135f, .155f, .85f);
            _ownedCountTextColor = CollectionCream;
            _upgradeReadyGlowColor = new Color(.39f, .88f, .56f, .90f);
            _upgradeReadyGlowDistance = new Vector2(2f, -2f);
            _detailPanelColor = CollectionPanel;
            _detailAccentColor = CollectionCream;
            _arrowButtonColor = CollectionInk;
            _upgradeButtonColor = Color.white;
            _upgradeButtonUnavailableColor = Color.white;

            var backgroundRect = root.Find("Background") as RectTransform;
            if (backgroundRect != null)
            {
                var bgImage = backgroundRect.GetComponent<Image>();
                if (bgImage != null)
                {
                    bgImage.color = new Color(.016f, .038f, .048f, 1f);
                    bgImage.raycastTarget = false;
                }
                _galleryAtmosphere = GalleryComponent<OwnedCardsGalleryAtmosphere>(backgroundRect);
                _galleryAtmosphere.EnsureBuilt(backgroundRect);
            }

            var header = root.Find("HeaderPanel") as RectTransform;
            if (header != null)
            {
                Region(header, 0f, .885f, 1f, 1f);
                _headerInteraction = GalleryComponent<CanvasGroup>(header);
                // Subtle translucent dark teal header backdrop so header typography pops over the bright ruins ceiling.
                var headerBg = GalleryRect(header, "HeaderBackdrop");
                StretchFull(headerBg);
                headerBg.SetAsFirstSibling();
                PaintCollectionPanel(headerBg, new Color(.018f, .048f, .062f, .64f), false);
            }
            if (_titleText != null)
            {
                _titleText.text = After333Localization.T("collection.title");
                GalleryText(_titleText, 38, CollectionCream, TextAnchor.MiddleLeft);
                _titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
                _titleText.resizeTextForBestFit = true;
                _titleText.resizeTextMinSize = 22;
                _titleText.resizeTextMaxSize = 38;
                AddTextShadow(_titleText);
                if (header != null)
                    CommonBackButtonPresenter.ShiftHeaderTitleRightOfBackButton(_titleText, 0.21f);
            }
            if (_backButtonLabel != null) _backButtonLabel.text = After333Localization.T("collection.back_to_start");
            if (_backButton != null)
                CommonBackButtonPresenter.Apply(_backButton, header != null ? header : _backButton.transform.parent as RectTransform);
            if (_accountText != null && _accountText.TryGetComponent<AccountWalletHeaderLayout>(out var walletHeaderLayout))
                walletHeaderLayout.ApplyLayout();

            var collection = (RectTransform)_cardGridRoot.parent;
            // The right side holds the current run deck / upgradeable C+A panel.
            // Panels reach the bottom of the screen (user 2026-12-02: no empty strip below).
            Region(collection, .022f, CollectionPanelBottom, .736f, .872f);
            StyleStonePanel(collection, CollectionPanel, CollectionPanelCornerRadius, CollectionBronze);
            _galleryInteraction = GalleryComponent<CanvasGroup>(collection);
            var oldScroll = collection.Find("Scroll View");
            if (oldScroll != null) oldScroll.gameObject.SetActive(false);
            SetChildActive(collection, "CollectionHeading", false);
            SetChildActive(collection, "CollectionHint", false);

            // Card grid always fills the full collection panel height (search bar opens in HeaderPanel right of SearchButton).
            Region(_cardGridRoot, 0f, 0f, 1f, 1f);
            _cardGridRoot.offsetMin = new Vector2(GridSideInset, GridBottomInset);
            _cardGridRoot.offsetMax = new Vector2(-GridSideInset, -GridTopInset);
            var grid = _cardGridRoot.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = GridColumnCount;
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.padding = new RectOffset();
            var responsive = _cardGridRoot.GetComponent<OwnedCardsResponsiveGrid>();
            if (responsive == null) responsive = _cardGridRoot.gameObject.AddComponent<OwnedCardsResponsiveGrid>();
            responsive.Configure(GridColumnCount, GridRowCount, new Vector2(300f, 476f), new Vector2(GridColumnGap, 18f));
            for (var i = 0; i < _gridSlots.Count; i++)
            {
                var slot = _gridSlots[i].Root;
                if (slot == null) continue;
                RoundCorners((RectTransform)slot, GridSlotCornerRadius);
                var artwork = slot.Find("Artwork") as RectTransform;
                if (artwork == null) continue;
                // Match 3:4 card artwork aspect ratio tightly so preserveAspect adds <1px vertical letterboxing at the top.
                Region(artwork, 0f, .172f, 1f, 1f);
                artwork.offsetMin = new Vector2(4f, 0f);
                artwork.offsetMax = new Vector2(-4f, -3f);
                var count = slot.Find("CountLevelText")?.GetComponent<Text>();
                if (count != null)
                {
                    Region(count.rectTransform, .02f, .052f, .98f, .162f, 1f);
                    GalleryText(count, 22, CollectionCream, TextAnchor.MiddleCenter);
                    count.supportRichText = true;
                    count.resizeTextForBestFit = true;
                    count.resizeTextMinSize = 14;
                    count.resizeTextMaxSize = 22;
                    AddTextShadow(count);
                }

                // Copy progress toward the next level under the caption.
                var bar = GalleryRect(slot, "CopyBar");
                Region(bar, .12f, .012f, .88f, .046f);
                PaintCollectionPanel(bar, GridCopyBarTrackColor, false);
                RoundCorners(bar, 4);
                var fill = GalleryRect(bar, "Fill");
                Region(fill, 0f, 0f, 0f, 1f, 1f);
                PaintCollectionPanel(fill, new Color(1f, .83f, .3f, 1f), false);
                RoundCorners(fill, 4);

                // Smooth upward bobbing green arrow placed directly right of CopyBar (50% compact size, no echo, 25% lower bob rise).
                var arrow = GalleryRect(slot, "UpgradeReadyArrow");
                Region(arrow, .895f, .006f, .960f, .0625f);
                var legacyEcho = arrow.Find("Echo");
                if (legacyEcho != null) legacyEcho.gameObject.SetActive(false);
                var arrowMotion = GalleryRect(arrow, "Motion");
                StretchFull(arrowMotion);
                var motionImg = GalleryComponent<Image>(arrowMotion);
                motionImg.sprite = OwnedCardsPixelIcons.UpArrow();
                motionImg.preserveAspect = true;
                motionImg.color = new Color(.36f, .95f, .52f, 1f);
                motionImg.raycastTarget = false;
                GalleryComponent<OwnedCardUpgradeArrowMotion>(arrow).Bind(arrowMotion, null, null, OwnedCardUpgradeArrowMotion.GridBobAmplitude);
                arrow.gameObject.SetActive(false);

                _gridSlots[i].BindCopyBar(bar, fill);
                _gridSlots[i].BindUpgradeArrow(arrow);
            }
            GalleryPageArrow(_previousPageButton, false);
            GalleryPageArrow(_nextPageButton, true);
            // Page dots alone show the page (user 2026-12-02); never revive numeric page text.
            if (_pageText != null) _pageText.gameObject.SetActive(false);
            SetChildActive(collection, "UpgradeLegend", false);
            SetChildActive(collection, "CollectionTotal", false);
            if (_statusText != null)
            {
                if (_statusText.transform.parent != collection) _statusText.transform.SetParent(collection, false);
                Region(_statusText.rectTransform, .018f, .008f, .34f, .050f);
                GalleryText(_statusText, 19, CollectionMuted, TextAnchor.MiddleLeft);
                _statusText.resizeTextForBestFit = true;
                _statusText.resizeTextMinSize = 13;
                _statusText.resizeTextMaxSize = 19;
            }

            BuildCollectionChrome(root, collection);
            _lastResponsiveRootSize = Vector2.zero;
            RefreshResponsiveSceneLayout();
        }

        private void StyleStonePanel(RectTransform panel, Color fill, int cornerRadius, Color borderColor)
        {
            PaintCollectionPanel(panel, fill);
            RoundCorners(panel, cornerRadius);
            var squareOutline = panel.GetComponent<Outline>();
            if (squareOutline != null) squareOutline.enabled = false;
            GalleryComponent<OwnedCardVerticalGradient>(panel).Configure(.06f, .15f);
            var innerShadow = GalleryRect(panel, "PanelInnerShadow");
            StretchFull(innerShadow, 2f);
            innerShadow.SetAsFirstSibling();
            var shadowImg = GalleryComponent<Image>(innerShadow);
            shadowImg.raycastTarget = false;
            shadowImg.color = CollectionInnerShadowTint;
            OwnedCardRoundedSprites.ApplySliced(shadowImg, OwnedCardRoundedSprites.InnerShadow(Mathf.Max(4, cornerRadius - 2), 26));
            var frame = DetailFrame(panel, "PanelFrame", 0f, cornerRadius, 2);
            frame.color = borderColor;
        }

        private void RefreshResponsiveSceneLayout()
        {
            if (_cardGridRoot == null || !(transform is RectTransform root)) return;
            var size = root.rect.size;
            if (size.x < 100f || size.y < 100f) size = new Vector2(1920f, 1080f);
            if ((size - _lastResponsiveRootSize).sqrMagnitude < 0.25f) return;
            _lastResponsiveRootSize = size;

            var width = size.x;
            var isNarrow = width < 1620f; // 4:3 (~1440px)
            var isUltraWide = width > 2100f; // 20:9 (~2340-2400px)

            // 1. Frame the main collection + right panel cleanly without 20:9 dead interior margin or 4:3 crowding.
            var sideMarginPx = isUltraWide
                ? Mathf.Max(40f, (width - 1900f) * 0.5f)
                : (isNarrow ? 24f : 40f);
            var bodyLeft = sideMarginPx / width;
            var bodyRight = 1f - sideMarginPx / width;
            var bodySpan = Mathf.Max(0.4f, bodyRight - bodyLeft);
            var gapFrac = (isNarrow ? 16f : 22f) / width;
            // Right panel ~24.5% of body span (min 340px on 4:3, max 480px on 20:9)
            var rightPanelWidthPx = Mathf.Clamp(bodySpan * width * 0.25f, 344f, 476f);
            var rightPanelFrac = rightPanelWidthPx / width;
            var collectionRight = Mathf.Min(0.752f, bodyRight - rightPanelFrac - gapFrac);
            var runDeckLeft = collectionRight + gapFrac;

            var collection = (RectTransform)_cardGridRoot.parent;
            if (collection != null)
            {
                Region(collection, bodyLeft, CollectionPanelBottom, collectionRight, .872f);
                var sideInset = isNarrow ? 44f : GridSideInset;
                _cardGridRoot.offsetMin = new Vector2(sideInset, GridBottomInset);
                _cardGridRoot.offsetMax = new Vector2(-sideInset, -GridTopInset);
            }
            if (_runDeckPanel != null)
            {
                Region(_runDeckPanel, runDeckLeft, CollectionPanelBottom, bodyRight, .872f);
            }

            // 2. Responsive Header: prevent 4:3 title wrap & keep Back / Title / Tabs / Upgradeable / Filter / Search / Wallet / Gear separated.
            var header = root.Find("HeaderPanel") as RectTransform;
            if (header != null)
            {
                var titleLeftPx = CommonBackButtonPresenter.HeaderTitleLeftInset; // 132px
                var titleWidthPx = isNarrow ? 162f : 204f;
                var titleRightFrac = Mathf.Clamp((titleLeftPx + titleWidthPx) / width, 0.14f, 0.24f);
                if (_titleText != null)
                {
                    _titleText.fontSize = isNarrow ? 30 : 38;
                    _titleText.resizeTextMaxSize = isNarrow ? 32 : 38;
                    CommonBackButtonPresenter.ShiftHeaderTitleRightOfBackButton(_titleText, titleRightFrac);
                }

                // Wallet sits at [width - 130 - 360 .. width - 130]. Reserve 14px buffer left of wallet.
                var walletReserveLeftPx = width - 130f - 360f - 14f;
                var chromeStartPx = titleLeftPx + titleWidthPx + (isNarrow ? 10f : 16f);
                var availableChromePx = Mathf.Max(420f, walletReserveLeftPx - chromeStartPx);
                var maxChromePx = isUltraWide ? 1140f : 1044f;
                var usedChromePx = Mathf.Min(availableChromePx, maxChromePx);
                var gapPx = isNarrow ? 6f : (isUltraWide ? 12f : 10f);
                var searchWidthPx = isNarrow ? 64f : (isUltraWide ? 80f : 78f);
                var filterWidthPx = isNarrow ? 82f : (isUltraWide ? 136f : 128f);
                var upgradeWidthPx = isNarrow ? 116f : (isUltraWide ? 156f : 148f);
                var tabsWidthPx = Mathf.Max(220f, usedChromePx - upgradeWidthPx - filterWidthPx - searchWidthPx - gapPx * 3f);

                var headerTabMaxFont = isNarrow ? 18 : 22;
                for (var i = 0; i < _collectionTabs.Count; i++)
                {
                    if (_collectionTabs[i].View.Label != null)
                        _collectionTabs[i].View.Label.resizeTextMaxSize = headerTabMaxFont;
                }
                if (_quickUpgradeToggle?.Label != null)
                    _quickUpgradeToggle.Label.resizeTextMaxSize = headerTabMaxFont;
                if (_collectionFilterLabel != null)
                    _collectionFilterLabel.resizeTextMaxSize = headerTabMaxFont;

                var cursorPx = chromeStartPx;
                var tabStrip = header.Find("CivilizationTabs") as RectTransform;
                if (tabStrip != null)
                {
                    Region(tabStrip, cursorPx / width, .18f, (cursorPx + tabsWidthPx) / width, .82f);
                }
                cursorPx += tabsWidthPx + gapPx;

                var upgradeBtn = header.Find("QuickUpgradeableToggle") as RectTransform;
                if (upgradeBtn != null)
                {
                    Region(upgradeBtn, cursorPx / width, .18f, (cursorPx + upgradeWidthPx) / width, .82f);
                }
                cursorPx += upgradeWidthPx + gapPx;

                var filterBtn = header.Find("FilterButton") as RectTransform;
                if (filterBtn != null)
                {
                    Region(filterBtn, cursorPx / width, .18f, (cursorPx + filterWidthPx) / width, .82f);
                }
                cursorPx += filterWidthPx + gapPx;

                var searchBtn = header.Find("SearchButton") as RectTransform;
                if (searchBtn != null)
                {
                    Region(searchBtn, cursorPx / width, .18f, (cursorPx + searchWidthPx) / width, .82f);
                }
                var searchRightPx = cursorPx + searchWidthPx;

                // Header search bar opens immediately to the right of SearchButton (never inside the card grid panel).
                // On 20:9 ultrawide it fits cleanly between SearchButton and the wallet; on 16:9 and 4:3 it expands
                // up to the settings gear margin and temporarily hides the wallet while open (restoring it for detail modals).
                var searchBarLeftPx = searchRightPx + gapPx;
                var walletLeftPx = width - 130f - 360f;
                var settingsLeftPx = width - 130f;
                var spaceBeforeWalletPx = walletLeftPx - 14f - searchBarLeftPx;
                float searchBarRightPx;
                if (spaceBeforeWalletPx >= 300f)
                {
                    _headerSearchOverlapsWallet = false;
                    searchBarRightPx = Mathf.Min(walletLeftPx - 14f, searchBarLeftPx + 420f);
                }
                else
                {
                    _headerSearchOverlapsWallet = true;
                    searchBarRightPx = Mathf.Max(searchBarLeftPx + 180f, settingsLeftPx);
                }

                if (_collectionToolbar != null && _collectionToolbar.parent == header)
                {
                    Region(_collectionToolbar, searchBarLeftPx / width, .18f, searchBarRightPx / width, .82f);
                    _collectionToolbar.SetAsLastSibling();
                }

                if (_accountText != null && _accountText.TryGetComponent<AccountWalletHeaderLayout>(out var walletLayout))
                    walletLayout.ApplyLayout();
                RefreshHeaderWalletVisibilityForSearch();
            }

            // 3. Responsive Filter Popup: guarantee 0px overflow on 4:3, 16:9, and 20:9.
            ResizeFilterPopupLayout(size);
        }

        internal const float CollectionPanelBottom = .02f;
        internal const int CollectionPanelCornerRadius = 18;
        internal const float GridTopInset = 8f;
        internal const float GridBottomInset = 50f;
        internal const float GridSideInset = 54f;
        internal const float GridColumnGap = 6f;
        internal const int GridSlotCornerRadius = 12;
        internal static readonly Color GridCopyBarTrackColor = new Color(.22f, .26f, .30f, 1f);

        private void ApplyCardDetailModalLayout()
        {
            if (_detailPanelRoot == null || !(transform is RectTransform root)) return;
            if (_detailModalRoot == null)
                _detailModalRoot = GalleryRect(root, "CardDetailModal");
            StretchFull(_detailModalRoot);
            _detailModalRoot.SetAsLastSibling();
            var backdrop = GalleryRect(_detailModalRoot, "Backdrop");
            StretchFull(backdrop);
            PaintCollectionPanel(backdrop, new Color(.005f, .012f, .018f, .84f));
            var backdropButton = GalleryComponent<Button>(backdrop);
            backdropButton.targetGraphic = backdrop.GetComponent<Image>();
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.navigation = new Navigation { mode = Navigation.Mode.None };
            backdropButton.onClick.RemoveListener(CloseCardDetailFromUi);
            backdropButton.onClick.AddListener(CloseCardDetailFromUi);
            backdrop.SetAsFirstSibling();
            if (_detailPanelRoot.parent != _detailModalRoot) _detailPanelRoot.SetParent(_detailModalRoot, false);
            _detailPanelRoot.SetAsLastSibling();
            _detailPanelRoot.anchorMin = _detailPanelRoot.anchorMax = _detailPanelRoot.pivot = new Vector2(.5f, .5f);
            _detailPanelRoot.anchoredPosition = Vector2.zero;
            PaintCollectionPanel(_detailPanelRoot, CollectionPanel);
            _lastModalAvailableSize = Vector2.zero;
            ResizeCardDetailWindow();
            BuildDetailWindowLayout();
            _detailModalRoot.gameObject.SetActive(_isCardDetailOpen);
        }

        private void ResizeCardDetailWindow()
        {
            if (_detailModalRoot == null || _detailPanelRoot == null) return;
            var available = ((RectTransform)transform).rect.size;
            var tutorialPosition = new Vector2(0, available.y * .055f);
            if (available == _lastModalAvailableSize && (!IsTutorialCollectionMode || _detailPanelRoot.anchoredPosition == tutorialPosition)) return;
            _lastModalAvailableSize = available;
            // Keep top clear of HeaderPanel/AccountText (-107px on 1080p) while remaining centered at Vector2.zero
            // so the account wallet shines brightly above the dimmed backdrop without touching the detail card window.
            _detailPanelRoot.sizeDelta = new Vector2(Mathf.Min(1360f, available.x * .90f), Mathf.Min(856f, available.y * (IsTutorialCollectionMode ? .68f : .79f)));
            _detailPanelRoot.anchoredPosition = IsTutorialCollectionMode ? new Vector2(0, available.y * .055f) : Vector2.zero;
            Canvas.ForceUpdateCanvases();
            RefreshDetailEffectScrollHint();
        }

        private void SetWalletAboveDetailBackdrop(bool above)
        {
            if (_accountText == null) return;
            var walletCanvas = _accountText.GetComponent<Canvas>();
            if (above)
            {
                if (walletCanvas == null) walletCanvas = _accountText.gameObject.AddComponent<Canvas>();
                walletCanvas.overrideSorting = true;
                walletCanvas.sortingOrder = DetailModalWalletSortingOrder;
            }
            else if (walletCanvas != null)
            {
                walletCanvas.overrideSorting = false;
            }
            RefreshHeaderWalletVisibilityForSearch();
        }

        private void GalleryPageArrow(Button button, bool right)
        {
            if (button == null) return;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1f : 0f, .46f);
            rect.sizeDelta = new Vector2(42f, 102f);
            rect.anchoredPosition = new Vector2(right ? -6f : 6f, 0f);
            PaintCollectionPanel(rect, CollectionInk);
            RoundCorners(rect, 12);
            GalleryText(button.GetComponentInChildren<Text>(true), 36, CollectionCream, TextAnchor.MiddleCenter);
        }

        private RectTransform GalleryRect(RectTransform parent, string name)
        {
            if (parent.Find(name) is RectTransform existing) return existing;
            var obj = new GameObject(name, typeof(RectTransform));
            RegisterEditorCreatedObject(obj);
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private Text GalleryLabel(RectTransform parent, string name, string value, int size, Color color, TextAnchor alignment)
        {
            var rect = GalleryRect(parent, name);
            var text = GalleryComponent<Text>(rect);
            if (text.font == null) text.font = _titleText != null && _titleText.font != null ? _titleText.font : ResolveRuntimeFont();
            text.text = value;
            GalleryText(text, size, color, alignment);
            return text;
        }

        private static void GalleryText(Text text, int size, Color color, TextAnchor alignment)
        {
            if (text == null) return;
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
        }

        private static void Region(RectTransform rect, float x0, float y0, float x1, float y1, float inset = 0f)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static T GalleryComponent<T>(RectTransform rect) where T : Component
        {
            var component = rect.GetComponent<T>();
            // Unity's missing native objects must use Unity null equality, not CLR coalescing.
            if (component == null) component = rect.gameObject.AddComponent<T>();
            return component;
        }
        private static void PaintCollectionPanel(RectTransform rect, Color color, bool blocksInput = true)
        {
            var image = GalleryComponent<Image>(rect);
            image.color = color;
            image.raycastTarget = blocksInput;
        }
    }
}
