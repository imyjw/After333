using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Shared by the existing scene, runtime materialization, and the editor builder.
    public sealed partial class OwnedCardsSceneController
    {
        private static readonly Color CollectionInk = new Color(.026f, .063f, .073f, 1f);
        private static readonly Color CollectionPanel = new Color(.045f, .105f, .115f, 1f);
        private static readonly Color CollectionGold = new Color(.78f, .59f, .29f, 1f);
        private static readonly Color CollectionCream = new Color(.96f, .89f, .72f, 1f);
        private static readonly Color CollectionMuted = new Color(.63f, .77f, .76f, 1f);
        private RectTransform _detailModalRoot;
        private Text _detailStatusText;
        private Button _detailCloseButton;
        private ScrollRect _detailScroll;
        private CanvasGroup _galleryInteraction;
        private CanvasGroup _headerInteraction;
        private bool _galleryWasInteractable;
        private bool _headerWasInteractable;
        private bool _isCardDetailOpen;
        private GameObject _selectionBeforeDetail;
        private Vector2 _lastModalAvailableSize;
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
            if (EventSystem.current != null && _detailCloseButton != null)
                EventSystem.current.SetSelectedGameObject(_detailCloseButton.gameObject);
            RefreshDetailStatusVisibility();
            // Short scale-and-fade entrance (user 2026-12-02); a refresh of an open window does not replay it.
            if (opening) PlayDetailPanelEntrance(.92f, 0f, 0f);
        }

        public void CloseCardDetailFromUi()
        {
            if (IsTutorialCollectionMode && isActiveAndEnabled && !_tutorialCollectionAllowDismiss) return;
            if (!_isCardDetailOpen) return;
            _isCardDetailOpen = false;
            StopDetailPanelAnimation();
            StopUpgradeCelebration();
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
            _gridSlotColor = CollectionInk;
            _gridSlotEmptyArtworkColor = new Color(.075f, .15f, .16f, 1f);
            _ownedCountTextColor = CollectionCream;
            _upgradeReadyGlowColor = new Color(.39f, .85f, .55f, .85f);
            _upgradeReadyGlowDistance = new Vector2(2f, -2f);
            _detailPanelColor = CollectionPanel;
            _detailAccentColor = CollectionCream;
            _arrowButtonColor = CollectionInk;
            _upgradeButtonColor = Color.white;
            _upgradeButtonUnavailableColor = Color.white;

            var background = root.Find("Background")?.GetComponent<Image>();
            if (background != null) background.color = CollectionInk;
            var header = root.Find("HeaderPanel") as RectTransform;
            if (header != null)
            {
                Region(header, 0f, .875f, 1f, 1f);
                _headerInteraction = GalleryComponent<CanvasGroup>(header);
            }
            if (_titleText != null)
            {
                _titleText.text = After333Localization.T("collection.title");
                GalleryText(_titleText, 42, CollectionCream, TextAnchor.MiddleLeft);
                if (header != null)
                    CommonBackButtonPresenter.ShiftHeaderTitleRightOfBackButton(_titleText, 0.18f);
            }
            if (_backButtonLabel != null) _backButtonLabel.text = After333Localization.T("collection.back_to_start");
            if (_backButton != null)
                CommonBackButtonPresenter.Apply(_backButton, header != null ? header : _backButton.transform.parent as RectTransform);
            if (_accountText != null && _accountText.TryGetComponent<AccountWalletHeaderLayout>(out var walletHeaderLayout))
                walletHeaderLayout.ApplyLayout();

            var collection = (RectTransform)_cardGridRoot.parent;
            // The right side holds the current run deck panel (user 2026-12-02).
            // The panel reaches the bottom of the screen (user 2026-12-02: no empty strip below it).
            Region(collection, .025f, CollectionPanelBottom, .745f, .855f);
            PaintCollectionPanel(collection, CollectionPanel);
            // Rounded corners like RunDeckPanel (user 2026-12-02); the gold border becomes a rounded ring.
            RoundCorners(collection, CollectionPanelCornerRadius);
            var squareOutline = collection.GetComponent<Outline>();
            if (squareOutline != null) squareOutline.enabled = false;
            DetailFrame(collection, "PanelFrame", 0f, CollectionPanelCornerRadius, 2).color = new Color(.78f, .59f, .29f, 1f);
            _galleryInteraction = GalleryComponent<CanvasGroup>(collection);
            var oldScroll = collection.Find("Scroll View");
            if (oldScroll != null) oldScroll.gameObject.SetActive(false);
            // Tabs and the filter live in the header and the owned count is gone, so the grid takes the top strip.
            SetChildActive(collection, "CollectionHeading", false);
            SetChildActive(collection, "CollectionHint", false);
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
            // Narrow side insets and column gaps let five columns reach the full panel height (user 2026-12-02).
            responsive.Configure(GridColumnCount, GridRowCount, new Vector2(300f, 494f), new Vector2(GridColumnGap, 24f));
            for (var i = 0; i < _gridSlots.Count; i++)
            {
                var slot = _gridSlots[i].Root;
                if (slot == null) continue;
                // Rounded slot corners like the panels (user 2026-12-02).
                RoundCorners((RectTransform)slot, GridSlotCornerRadius);
                var artwork = slot.Find("Artwork") as RectTransform;
                if (artwork == null) continue;
                Region(artwork, 0f, .16f, 1f, 1f, 5f);
                var count = slot.Find("CountLevelText")?.GetComponent<Text>();
                if (count != null)
                {
                    Region(count.rectTransform, 0f, .05f, 1f, .16f, 2f);
                    GalleryText(count, 22, CollectionCream, TextAnchor.MiddleCenter);
                    count.supportRichText = true;
                    count.resizeTextForBestFit = true;
                    count.resizeTextMinSize = 14;
                    count.resizeTextMaxSize = 22;
                }

                // Copy progress toward the next level under the caption.
                var bar = GalleryRect(slot, "CopyBar");
                Region(bar, .14f, .012f, .86f, .045f);
                // Dark gray track so the unfilled part shows against the panel (user 2026-12-02).
                PaintCollectionPanel(bar, GridCopyBarTrackColor, false);
                RoundCorners(bar, 4);
                var fill = GalleryRect(bar, "Fill");
                Region(fill, 0f, 0f, 0f, 1f, 1f);
                PaintCollectionPanel(fill, new Color(1f, .83f, .3f, 1f), false);
                RoundCorners(fill, 4);
                _gridSlots[i].BindCopyBar(bar, fill);
            }
            GalleryPageArrow(_previousPageButton, false);
            GalleryPageArrow(_nextPageButton, true);
            // Page dots alone show the page (user 2026-12-02); the page text is hidden.
            if (_pageText != null) _pageText.gameObject.SetActive(false);
            // The green-border legend text is removed (user 2026-12-02); the border itself stays.
            SetChildActive(collection, "UpgradeLegend", false);
            // The bottom total count is removed (user 2026-12-02); the top strip shows owned / total.
            SetChildActive(collection, "CollectionTotal", false);
            if (_statusText != null)
            {
                // Loading/upgrade/tutorial notices move into the panel's bottom-left, beside the page dots.
                if (_statusText.transform.parent != collection) _statusText.transform.SetParent(collection, false);
                Region(_statusText.rectTransform, .015f, .008f, .36f, .05f);
                GalleryText(_statusText, 20, CollectionMuted, TextAnchor.MiddleLeft);
                _statusText.resizeTextForBestFit = true;
                _statusText.resizeTextMinSize = 14;
                _statusText.resizeTextMaxSize = 20;
            }

            BuildCollectionChrome(root, collection);
        }

        internal const float CollectionPanelBottom = .02f;
        internal const int CollectionPanelCornerRadius = 18;
        internal const float GridTopInset = 16f;
        internal const float GridBottomInset = 48f;
        internal const float GridSideInset = 60f;
        internal const float GridColumnGap = 6f;
        internal const int GridSlotCornerRadius = 12;
        internal static readonly Color GridCopyBarTrackColor = new Color(.27f, .29f, .32f, 1f);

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
        }

        private void GalleryPageArrow(Button button, bool right)
        {
            if (button == null) return;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1f : 0f, .5f);
            rect.sizeDelta = new Vector2(44f, 104f);
            rect.anchoredPosition = new Vector2(right ? -8f : 8f, 0f);
            PaintCollectionPanel(rect, CollectionInk);
            GalleryText(button.GetComponentInChildren<Text>(true), 38, CollectionCream, TextAnchor.MiddleCenter);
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
