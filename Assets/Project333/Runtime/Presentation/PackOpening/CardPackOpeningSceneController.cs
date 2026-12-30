using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.PackOpening
{
    /// <summary>
    /// Dedicated Hearthstone-style Card Pack Opening scene (AG-20261213-02).
    /// Left shelf shows ONLY owned pack kinds (quantity &gt; 0) as their dedicated 6-kind pack art with counts.
    /// Click or drag a pack onto the right altar to stage it large with a perforated top tear line, drag left-to-right
    /// to tear open (server draw occurs only when tear completes), or use "이 종류 모두 열기" for batch opening.
    /// </summary>
    public sealed partial class CardPackOpeningSceneController : MonoBehaviour
    {
        private sealed class ShelfPackDragHandler : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public CardPackOpeningSceneController Owner;
            public string PackId;
            public ScrollRect ParentScroll;
            private bool _draggingToAltar;
            private bool _forwardedToScroll;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData != null && eventData.dragging) return;
                Owner?.OnShelfPackClicked(PackId);
            }

            public void OnBeginDrag(PointerEventData eventData)
            {
                _draggingToAltar = false;
                _forwardedToScroll = false;
                if (Owner == null || !Owner.CanInteractWithShelf)
                {
                    if (ParentScroll != null) { _forwardedToScroll = true; ParentScroll.OnBeginDrag(eventData); }
                    return;
                }

                // Vertical swipe scrolls the shelf; horizontal/general drag picks up the pack toward the altar.
                var delta = eventData != null ? eventData.delta : Vector2.zero;
                if (ParentScroll != null && Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 1.15f && Mathf.Abs(delta.y) > 3f)
                {
                    _forwardedToScroll = true;
                    ParentScroll.OnBeginDrag(eventData);
                    return;
                }

                _draggingToAltar = true;
                Owner.BeginShelfPackDrag(PackId, eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (_forwardedToScroll) { ParentScroll?.OnDrag(eventData); return; }
                if (_draggingToAltar) Owner?.UpdateShelfPackDrag(eventData);
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                if (_forwardedToScroll) { ParentScroll?.OnEndDrag(eventData); _forwardedToScroll = false; return; }
                if (_draggingToAltar)
                {
                    _draggingToAltar = false;
                    Owner?.EndShelfPackDrag(PackId, eventData);
                }
            }
        }

        private sealed class ShelfRowView
        {
            public string PackId;
            public GameObject Root;
            public RectTransform Rect;
            public Image SelectionFill;
            public Image SelectionBorder;
            public Image StackShadow;
            public Image PackImage;
            public Text CountText;
        }

        [SerializeField] private string _accountServerUrl = Project333ServerEndpointSettings.LocalHttpUrl;
        [SerializeField] private string _shopSceneName = "Shop_VSlice";
        [SerializeField] private string _startSceneName = "GameStart_VSlice";

        private readonly Dictionary<string, JsonCardDefinitionRecord> _cards =
            new Dictionary<string, JsonCardDefinitionRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _inventory =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<ShelfRowView> _shelfRows = new List<ShelfRowView>();

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private Text _titleText;
        private Text _totalPackBadgeText;
        private Text _walletHostText;
        private Button _backButton;
        private RectTransform _shelfViewport;
        private RectTransform _shelfContent;
        private GridLayoutGroup _shelfGrid;
        private ScrollRect _shelfScroll;
        private Vector2 _lastShelfViewportSize;
        private RectTransform _shelfPanel;
        private CardPackTearAltarView _altarView;
        private CardPackSoundPlayer _sound;
        private Text _statusText;
        private Text _surplusRunningText;
        private Button _massOpenButton;
        private Text _massOpenButtonLabel;
        private Button _flipAllButton;
        private Text _flipAllButtonLabel;
        private Button _confirmButton;
        private Text _confirmButtonLabel;
        private Image _dragGhostImage;
        private RectTransform _dragGhostRect;
        private bool _subscribedLanguageChanged;

        private CancellationTokenSource _requestCancellation;
        private Sprite _backdropSprite;
        private Texture2D _backdropTexture;
        private bool _uiBuilt;
        private bool _isBusy;
        private bool _loadingInventory;
        private string _displayOwner;
        private string _displayToken;
        private string _displayUrl;
        private long _runningSurplusGold;
        private Rect _lastSafeArea;
        private Vector2 _lastCanvasSize;
        private Func<string, int, CancellationToken, Task<OpenCardPackResponse>> _customOpenerForTests;

        private string AccountServerUrl => Project333ServerEndpointSettings.ResolveHttpUrl(_accountServerUrl);
        private bool CanInteractWithShelf =>
            !InputBlocked && _altarView != null && !_altarView.IsBusy && !_altarView.IsRevealing &&
            _altarView.Phase != CardPackAltarPhase.BatchSummary;

        public CardPackTearAltarView AltarView => _altarView;
        public int OwnedPackKindCount => _shelfRows.Count;
        public string StagedPackId => _altarView != null ? _altarView.StagedPackId : string.Empty;
        public bool IsMassOpenButtonVisible => _massOpenButton != null && _massOpenButton.gameObject.activeSelf;
        public bool IsFlipAllButtonVisible => _flipAllButton != null && _flipAllButton.gameObject.activeSelf;
        public bool IsConfirmButtonVisible => _confirmButton != null && _confirmButton.gameObject.activeSelf;
        public string CurrentStatusText => _statusText != null ? _statusText.text : string.Empty;

        private void Awake()
        {
            EnsureUiBuilt();
            LoadCardDisplayData();
        }

        private void OnEnable()
        {
            EnsureUiBuilt();
            LoadCardDisplayData();
            SubscribeLanguageChanged();
            if (TryInitializeTutorialPackOpening()) return;

            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Register(this);
            AccountOperationRecovery.Resolved += OnOperationResolved;
            GlobalSettingsMenuController.EnsureForScene(gameObject.scene);
            After333BackgroundMusic.EnsureForScene(gameObject.scene);

            if (!AccountSessionState.IsAuthenticated)
            {
                if (UnityEngine.Application.isPlaying) ReturnFromUi();
                return;
            }

            CaptureDisplayContext();
            ResetResultChrome();
            SyncInventoryFromSession();
            RebuildShelfAndAutoStage(CardPackOpeningNavigation.ConsumePreferredPackId());
            RefreshChromeUi();
            if (UnityEngine.Application.isPlaying) RefreshInventoryFromServerAsync();
        }

        private void OnDisable()
        {
            DismissDialog();
            UnsubscribeLanguageChanged();
            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Unregister(this);
            AccountOperationRecovery.Resolved -= OnOperationResolved;
            CancelRequest();
            HideDragGhost();
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
            CancelRequest();
            if (_backdropSprite != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_backdropSprite);
                else DestroyImmediate(_backdropSprite);
                _backdropSprite = null;
            }
            if (_backdropTexture != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_backdropTexture);
                else DestroyImmediate(_backdropTexture);
                _backdropTexture = null;
            }
        }

        private void SubscribeLanguageChanged()
        {
            if (_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _subscribedLanguageChanged = true;
        }

        private void UnsubscribeLanguageChanged()
        {
            if (!_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _subscribedLanguageChanged = false;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            SetStatus(After333Localization.Relocalize(CurrentStatusText, "pack.", "error."));
            RefreshDialog();
            RefreshChromeUi();
            UpdateSurplusRunningText();
        }

        private void RefreshLocalizedStaticLabels()
        {
            if (_titleText != null) _titleText.text = After333Localization.T("pack.title");
            if (_flipAllButtonLabel != null) _flipAllButtonLabel.text = After333Localization.T("pack.flip_all");
            if (_confirmButtonLabel != null) _confirmButtonLabel.text = After333Localization.T("common.ok");
        }

        private void Update()
        {
            UpdateSafeArea();
            UpdateShelfGridCellSize();
            if (IsTutorialPackOpeningMode) return;

            if (_displayOwner != AccountSessionState.AccountId ||
                _displayToken != AccountSessionState.SessionToken ||
                _displayUrl != AccountServerUrl)
            {
                CancelRequest();
                DismissDialog();
                ResetResultChrome();
                HideDragGhost();
                CaptureDisplayContext();
                if (AccountSessionState.IsAuthenticated)
                {
                    SyncInventoryFromSession();
                    RebuildShelfAndAutoStage(null);
                    RefreshChromeUi();
                    if (UnityEngine.Application.isPlaying) RefreshInventoryFromServerAsync();
                }
                else if (UnityEngine.Application.isPlaying)
                {
                    _inventory.Clear();
                    RebuildShelfAndAutoStage(null);
                    ReturnFromUi();
                }
                return;
            }

            // Refresh dynamic bottom buttons once burst finishes transitioning into Revealing.
            if (_lastPhase != _altarView.Phase || _lastFlipped != _altarView.IsAllFlipped)
                RefreshBottomActionButtons();
            if (_dialog != null) return;

            if (UnityEngine.Application.isPlaying && Input.GetKeyDown(KeyCode.Space))
            {
                if (_altarView != null && _altarView.IsRevealing)
                {
                    if (!_altarView.IsAllFlipped) OnFlipAllClicked();
                    else OnConfirmRevealClicked();
                }
                else if (_altarView != null && _altarView.Phase == CardPackAltarPhase.BatchSummary)
                {
                    OnConfirmRevealClicked();
                }
            }
        }

        /// <summary>
        /// Deterministic EditMode test entry point for setting owned packs and optional mock server opener.
        /// </summary>
        public void InitializeForTest(
            IReadOnlyDictionary<string, int> initialPacks,
            Func<string, int, CancellationToken, Task<OpenCardPackResponse>> customOpener = null)
        {
            EnsureUiBuilt();
            LoadCardDisplayData();
            _customOpenerForTests = customOpener;
            _inventory.Clear();
            if (initialPacks != null)
            {
                foreach (var pair in initialPacks)
                    if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value > 0)
                        _inventory[pair.Key.Trim()] = pair.Value;
            }
            RebuildShelfAndAutoStage(null);
            RefreshChromeUi();
        }

        public void ReturnFromUi()
        {
            if (_dialog != null) { DismissDialog(); return; }
            if (IsTutorialPackOpeningMode) return;
            if (_isBusy || (_altarView != null && _altarView.IsBusy)) return;
            var target = CardPackOpeningNavigation.ReturnSceneName;
            if (string.IsNullOrWhiteSpace(target) || !UnityEngine.Application.CanStreamedLevelBeLoaded(target))
                target = string.IsNullOrWhiteSpace(_startSceneName) ? "GameStart_VSlice" : _startSceneName;
            SceneManager.LoadScene(target);
        }

        public void GoToShopFromUi()
        {
            if (IsTutorialPackOpeningMode) return;
            if (_isBusy || (_altarView != null && _altarView.IsBusy)) return;
            var target = string.IsNullOrWhiteSpace(_shopSceneName) ? "Shop_VSlice" : _shopSceneName;
            if (UnityEngine.Application.CanStreamedLevelBeLoaded(target))
                SceneManager.LoadScene(target);
        }

        public void SelectPackFromShelf(string packId)
        {
            OnShelfPackClicked(packId);
        }

        public void MassOpenCurrentPackFromUi()
        {
            if (CanInteractWithShelf && !IsTutorialPackOpeningMode && GetOwnedCount(StagedPackId) >= 2)
                ShowDialog(true);
        }

        public void OnFlipAllClicked()
        {
            if (_altarView == null || !_altarView.IsRevealing) return;
            if (IsTutorialPackOpeningMode && !IsTutorialActionAllowed(Project333.Runtime.Application.Tutorial.TutorialAction.RevealPracticePackCards))
                return;
            _altarView.FlipAllRemaining();
            RefreshBottomActionButtons();
        }

        public void OnConfirmRevealClicked()
        {
            if (IsTutorialPackOpeningMode) return;
            if (_altarView == null) return;
            if (_altarView.Phase != CardPackAltarPhase.BatchSummary && !_altarView.IsAllFlipped) return;

            var preferred = _altarView.StagedPackId;
            _runningSurplusGold = 0;
            UpdateSurplusRunningText();
            RebuildShelfAndAutoStage(preferred);
            SetStatus(string.Empty);
            RefreshChromeUi();
        }

        private void OnShelfPackClicked(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId)) return;
            if (IsTutorialPackOpeningMode)
            {
                HandleTutorialShelfPackSelected(packId);
                return;
            }
            if (!CanInteractWithShelf) return;
            if (GetOwnedCount(packId) <= 0) return;

            _altarView.StagePack(packId, playSound: true);
            UpdateShelfSelectionHighlights();
            SetStatus(string.Empty);
            RefreshChromeUi();
        }

        private void BeginShelfPackDrag(string packId, PointerEventData eventData)
        {
            if (string.IsNullOrWhiteSpace(packId) || GetOwnedCount(packId) <= 0) return;
            if (IsTutorialPackOpeningMode &&
                !IsTutorialActionAllowed(Project333.Runtime.Application.Tutorial.TutorialAction.SelectPracticePack))
                return;

            var sprites = CardPackVisualCatalog.LoadSprites(packId);
            if (_dragGhostImage != null)
            {
                _dragGhostImage.sprite = sprites.CroppedClosed;
                _dragGhostImage.color = new Color(1f, 1f, 1f, 0.92f);
                _dragGhostImage.gameObject.SetActive(true);
            }
            _altarView?.SetDropTargetHighlighted(true);
            UpdateShelfPackDrag(eventData);
        }

        private void UpdateShelfPackDrag(PointerEventData eventData)
        {
            if (_dragGhostRect == null || eventData == null || _canvas == null) return;
            var canvasRt = _canvas.transform as RectTransform;
            if (canvasRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRt, eventData.position, eventData.pressEventCamera, out var localPos))
            {
                _dragGhostRect.anchoredPosition = localPos;
            }
        }

        private void EndShelfPackDrag(string packId, PointerEventData eventData)
        {
            HideDragGhost();
            _altarView?.SetDropTargetHighlighted(false);
            if (eventData == null || _altarView == null) return;

            var droppedOnAltar = _altarView.AltarDropRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    _altarView.AltarDropRect, eventData.position, eventData.pressEventCamera);
            if (droppedOnAltar)
            {
                OnShelfPackClicked(packId);
            }
        }

        private void HideDragGhost()
        {
            if (_dragGhostImage != null) _dragGhostImage.gameObject.SetActive(false);
        }

        private async void HandleAltarTearCompleted(string packId)
        {
            if (IsTutorialPackOpeningMode)
            {
                HandleTutorialTearCompleted(packId);
                return;
            }
            await ExecuteAuthoritativeOpenAsync(packId, 1, isBatch: false);
        }

        private void HandleSurplusGoldRevealed(long gold)
        {
            if (gold <= 0) return;
            _runningSurplusGold += gold;
            UpdateSurplusRunningText();
        }

        private void HandleAllCardsRevealed()
        {
            if (IsTutorialPackOpeningMode)
            {
                HandleTutorialAllCardsRevealed();
                return;
            }
            RefreshBottomActionButtons();
            SetStatus(After333Localization.T("pack.status_all_revealed"));
        }

        private async Task ExecuteAuthoritativeOpenAsync(string packId, int count, bool isBatch)
        {
            if (InputBlocked || HasUnresolvedOpening())
            {
                _altarView?.CancelCommitAndRestoreStaged();
                RefreshChromeUi();
                return;
            }
            var refreshAfterFailure = false;
            var owner = AccountSessionState.AccountId;
            var token = AccountSessionState.SessionToken;
            var url = AccountServerUrl;
            var useTestHook = _customOpenerForTests != null;

            if (!useTestHook && (!AccountSessionState.IsAuthenticated || _displayOwner != owner || _displayToken != token || _displayUrl != url))
            {
                _altarView?.CancelCommitAndRestoreStaged();
                if (!AccountSessionState.IsAuthenticated && UnityEngine.Application.isPlaying) ReturnFromUi();
                return;
            }

            var request = BeginRequest();
            _runningSurplusGold = 0;
            UpdateSurplusRunningText();
            SetStatus(isBatch
                ? After333Localization.Tf("pack.opening_batch", count)
                : After333Localization.T("pack.opening_single"));
            RefreshChromeUi();

            try
            {
                OpenCardPackResponse response;
                if (useTestHook)
                {
                    response = await _customOpenerForTests(packId, count, request.Token);
                }
                else
                {
                    response = await new ServerPackOpeningClient(url).OpenPackAsync(token, packId, count, request.Token);
                }

                if (!useTestHook && !IsCurrentRequest(request, owner, token, url)) return;
                if (response == null) throw new InvalidOperationException(After333Localization.T("pack.status_verify_failed"));

                ApplyInventoryDto(response.ResolvedPackInventory);
                RebuildShelfVisualsOnly();

                var displayItems = BuildDisplayItems(response);
                var surplusGold = response.ResolvedSurplusGold;
                var surplusCopies = CardCopyConversionDto.TotalCopies(response.ResolvedSurplusConversions);

                if (isBatch)
                {
                    _altarView.PresentBatchResults(packId, response.ResolvedOpenedCount, displayItems, surplusGold, surplusCopies);
                    SetStatus(string.Empty);
                }
                else
                {
                    _altarView.PresentSinglePackResults(displayItems);
                    SetStatus(After333Localization.T("pack.status_flip_hint"));
                }
            }
            catch (OperationCanceledException)
            {
                if (this != null && ReferenceEquals(_requestCancellation, request) && _altarView != null && _altarView.Phase == CardPackAltarPhase.Committing)
                    _altarView.CancelCommitAndRestoreStaged();
            }
            catch (Exception ex)
            {
                if (this != null && ReferenceEquals(_requestCancellation, request) && (useTestHook || IsCurrentRequest(request, owner, token, url)))
                {
                    var pending = !useTestHook && PendingAccountOperation.HasPending(url, ServerPackOpeningClient.OperationType);
                    SetStatus(pending ? After333Localization.T("pack.status_pending") : ex.Message);
                    _altarView?.CancelCommitAndRestoreStaged();
                    refreshAfterFailure = !pending && !useTestHook && UnityEngine.Application.isPlaying;
                }
            }
            finally
            {
                EndRequest(request);
                if (refreshAfterFailure) RefreshInventoryFromServerAsync(keepStatus: true);
            }
        }

        private List<CardPackOpenedDisplayItem> BuildDisplayItems(OpenCardPackResponse response)
        {
            var items = new List<CardPackOpenedDisplayItem>();
            var packs = response.ResolvedPacks;
            if (packs != null && packs.Count > 0)
            {
                for (var p = 0; p < packs.Count; p++)
                {
                    var cards = packs[p]?.ResolvedCards;
                    if (cards == null) continue;
                    for (var c = 0; c < cards.Count; c++)
                    {
                        var entry = cards[c];
                        if (entry == null) continue;
                        var id = entry.ResolvedCardId;
                        _cards.TryGetValue(id, out var def);
                        CardArtworkLibrary.TryGetArtwork(id, out var art);
                        items.Add(new CardPackOpenedDisplayItem(
                            id,
                            After333Localization.ResolveUiCardName(id, def?.DisplayName),
                            def?.Rarity ?? CardRarity.Common,
                            art,
                            entry.ResolvedIsNew,
                            entry.ResolvedCopyCountBefore,
                            entry.ResolvedConvertedToGold,
                            entry.ResolvedConversionGold,
                            entry.ResolvedUpgradeLevelBefore,
                            IsCardUpgradeableRecord(def)));
                    }
                }
            }

            if (items.Count == 0 && response.ResolvedCardIds != null)
            {
                var seenCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < response.ResolvedCardIds.Count; i++)
                {
                    var id = response.ResolvedCardIds[i];
                    _cards.TryGetValue(id, out var def);
                    CardArtworkLibrary.TryGetArtwork(id, out var art);
                    seenCounts.TryGetValue(id, out var seen);
                    seenCounts[id] = seen + 1;
                    items.Add(new CardPackOpenedDisplayItem(
                        id,
                        After333Localization.ResolveUiCardName(id, def?.DisplayName),
                        def?.Rarity ?? CardRarity.Common,
                        art,
                        false,
                        seen,
                        false,
                        0,
                        AccountSessionState.GetOwnedCardUpgradeLevel(id),
                        IsCardUpgradeableRecord(def)));
                }
            }

            return items;
        }

        private static bool IsCardUpgradeableRecord(JsonCardDefinitionRecord record)
        {
            if (record == null) return true;
            try
            {
                return CardUpgradeRules.IsCardUpgradeable(record.ToDefinition());
            }
            catch
            {
                return true;
            }
        }

        private async void RefreshInventoryFromServerAsync(bool keepStatus = false)
        {
            if (IsTutorialPackOpeningMode || _isBusy || !AccountSessionState.IsAuthenticated) return;
            var owner = AccountSessionState.AccountId;
            var token = AccountSessionState.SessionToken;
            var url = AccountServerUrl;
            var request = BeginRequest();
            _loadingInventory = true;
            if (!keepStatus) SetStatus(After333Localization.T("pack.status_loading"));
            RefreshChromeUi();

            try
            {
                var response = await new ServerPackOpeningClient(url).GetInventoryAsync(token, request.Token);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                ApplyInventoryDto(response.ResolvedPacks);
                var currentStaged = _altarView != null ? _altarView.StagedPackId : null;
                if (_altarView == null || _altarView.Phase == CardPackAltarPhase.Empty || _altarView.Phase == CardPackAltarPhase.Staged)
                    RebuildShelfAndAutoStage(currentStaged);
                else
                    RebuildShelfVisualsOnly();

                if (!keepStatus) SetStatus(string.Empty);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!keepStatus && IsCurrentRequest(request, owner, token, url))
                    SetStatus(After333Localization.Tf("pack.status_load_failed", ex.Message));
            }
            finally
            {
                EndRequest(request);
            }
        }

        private void OnOperationResolved(string operation, string card, bool completed, MeResponse me)
        {
            if (IsTutorialPackOpeningMode) return;
            // Recovery has just applied /me. A prior inventory GET must not replace that snapshot.
            if (operation == ServerPackOpeningClient.OperationType && _loadingInventory) CancelRequest();
            DismissDialog();
            SyncInventoryFromSession();
            if (_altarView == null || _altarView.Phase == CardPackAltarPhase.Empty || _altarView.Phase == CardPackAltarPhase.Staged)
                RebuildShelfAndAutoStage(_altarView?.StagedPackId);
            else
                RebuildShelfVisualsOnly();
            if (operation == ServerPackOpeningClient.OperationType)
                SetStatus(After333Localization.T(completed ? "pack.status_sync_done" : "pack.status_sync_cancel"));
            RefreshChromeUi();
        }

        private void SyncInventoryFromSession()
        {
            _inventory.Clear();
            var snapshot = AccountSessionState.GetUnopenedPackInventorySnapshot();
            for (var i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i].Value > 0 && !string.IsNullOrWhiteSpace(snapshot[i].Key))
                    _inventory[snapshot[i].Key] = snapshot[i].Value;
            }
        }

        private void ApplyInventoryDto(IReadOnlyList<PackInventoryItemDto> packs)
        {
            _inventory.Clear();
            if (packs == null) return;
            for (var i = 0; i < packs.Count; i++)
            {
                var item = packs[i];
                if (item == null) continue;
                var id = item.ResolvedPackId?.Trim();
                var qty = item.ResolvedQuantity;
                if (!string.IsNullOrWhiteSpace(id) && qty > 0)
                    _inventory[id] = qty;
            }
        }

        private int GetOwnedCount(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId)) return 0;
            return _inventory.TryGetValue(packId.Trim(), out var qty) ? Math.Max(0, qty) : 0;
        }

        private int TotalOwnedPacks()
        {
            var sum = 0;
            foreach (var pair in _inventory) if (pair.Value > 0) sum += pair.Value;
            return sum;
        }

        private List<KeyValuePair<string, int>> GetOrderedOwnedPacks()
        {
            var list = new List<KeyValuePair<string, int>>();
            foreach (var pair in _inventory)
                if (pair.Value > 0) list.Add(pair);
            list.Sort((a, b) =>
            {
                var order = CardPackVisualCatalog.OrderIndex(a.Key).CompareTo(CardPackVisualCatalog.OrderIndex(b.Key));
                return order != 0 ? order : string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        private void RebuildShelfAndAutoStage(string preferredPackId)
        {
            RebuildShelfVisualsOnly();
            var owned = GetOrderedOwnedPacks();
            if (owned.Count == 0)
            {
                _altarView?.ShowEmpty(After333Localization.T("pack.empty_cta"), !IsTutorialPackOpeningMode);
                UpdateShelfSelectionHighlights();
                return;
            }

            var targetPackId = !string.IsNullOrWhiteSpace(preferredPackId) && GetOwnedCount(preferredPackId) > 0
                ? preferredPackId
                : owned[0].Key;
            _altarView?.StagePack(targetPackId, playSound: false);
            UpdateShelfSelectionHighlights();
        }

        private void RebuildShelfVisualsOnly()
        {
            for (var i = 0; i < _shelfRows.Count; i++)
            {
                var go = _shelfRows[i].Root;
                if (go == null) continue;
                go.SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _shelfRows.Clear();

            var owned = GetOrderedOwnedPacks();
            _shelfPanel.gameObject.SetActive(owned.Count > 0);

            for (var i = 0; i < owned.Count; i++)
            {
                var row = BuildShelfRow(owned[i].Key, owned[i].Value);
                _shelfRows.Add(row);
            }
            UpdateShelfGridCellSize(force: true);
            UpdateShelfSelectionHighlights();
            if (_shelfContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_shelfContent);
        }

        private void UpdateShelfGridCellSize(bool force = false)
        {
            if (_shelfGrid == null || _shelfViewport == null) return;
            var size = _shelfViewport.rect.size;
            if (size.x < 40f || size.y < 40f)
                size = new Vector2(520f, 780f);
            if (!force && Vector2.SqrMagnitude(size - _lastShelfViewportSize) < 1f) return;
            _lastShelfViewportSize = size;

            var pad = _shelfGrid.padding;
            var spacing = _shelfGrid.spacing;
            var cellW = Mathf.Max(110f, (size.x - pad.left - pad.right - spacing.x) * 0.5f);
            var cellH = Mathf.Max(136f, (size.y - pad.top - pad.bottom - spacing.y * 2f) / 3f);
            _shelfGrid.cellSize = new Vector2(cellW, cellH);
        }

        private ShelfRowView BuildShelfRow(string packId, int quantity)
        {
            var spec = CardPackVisualCatalog.Resolve(packId);
            var sprites = CardPackVisualCatalog.LoadSprites(packId);

            var rowGo = new GameObject("ShelfPack_" + spec.PackId, typeof(RectTransform));
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.SetParent(_shelfContent, false);

            // Crisp 9-Slice rounded cell background (warm bronze softly tinted with pack rarity)
            var bg = rowGo.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("Project333/UI/PackWorkshop/Cubby");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            // Subtle resting rounded border
            CardPackRoundedUiSprites.EnsureRoundedBorder(rowRt, "RestingBorder",
                Color.Lerp(new Color(0.76f, 0.62f, 0.44f, 0.34f), spec.AccentColor, 0.25f));

            // Selection highlight: soft rounded interior glow + bright rounded outer border
            var selFill = CreateRect("SelectionFill", rowRt, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            CardPackRoundedUiSprites.ApplyRoundedFill(selFill,
                new Color(spec.AccentColor.r, spec.AccentColor.g, spec.AccentColor.b, 0.24f));
            selFill.raycastTarget = false;
            selFill.gameObject.SetActive(false);

            var selBorder = CardPackRoundedUiSprites.EnsureRoundedBorder(rowRt, "SelectionBorder",
                Color.Lerp(spec.AccentColor, new Color(1f, 0.96f, 0.84f, 1f), 0.35f));
            selBorder.gameObject.SetActive(false);

            // Stacked shadow pack behind main art when quantity >= 2 (Hearthstone stack feel)
            var shadowImg = CreateRect("StackShadow", rowRt, new Vector2(0.10f, 0.09f), new Vector2(0.90f, 0.93f)).gameObject.AddComponent<Image>();
            shadowImg.sprite = sprites.CroppedClosed;
            shadowImg.preserveAspect = true;
            shadowImg.color = new Color(0.76f, 0.72f, 0.66f, 0.58f);
            shadowImg.raycastTarget = false;
            shadowImg.rectTransform.anchoredPosition = new Vector2(-10f, 5f);
            shadowImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, 5.5f);
            shadowImg.gameObject.SetActive(quantity >= 2);

            // Pack artwork only (clean, large, centered — no redundant text label)
            var packImg = CreateRect("PackArt", rowRt, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.94f)).gameObject.AddComponent<Image>();
            packImg.sprite = sprites.CroppedClosed;
            packImg.preserveAspect = true;
            packImg.color = Color.white;
            packImg.raycastTarget = false;

            // Bottom-right compact rounded pill count badge icon ('X5' style, tucked in right gutter clear of centered pack art)
            var badgeRt = CreateRect("CountBadge", rowRt, new Vector2(quantity >= 1000 ? .46f : quantity >= 100 ? .57f : .66f, .016f), new Vector2(.985f, .19f));
            var badgeBg = badgeRt.gameObject.AddComponent<Image>();
            CardPackRoundedUiSprites.ApplyRoundedFill(badgeBg,
                new Color(.055f,.035f,.032f,.96f),
                pill: true);
            badgeBg.raycastTarget = false;

            var countText = CreateText("CountText", badgeRt, "×" + quantity.ToString("N0", CultureInfo.InvariantCulture),
                18, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Color.white);
            countText.resizeTextForBestFit = true;
            countText.resizeTextMinSize = 14;
            countText.resizeTextMaxSize = 26;
            var countShadow = countText.gameObject.AddComponent<Shadow>();
            countShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            countShadow.effectDistance = new Vector2(1f, -1f);

            var handler = rowGo.AddComponent<ShelfPackDragHandler>();
            handler.Owner = this;
            handler.PackId = spec.PackId;
            handler.ParentScroll = _shelfScroll;

            return new ShelfRowView
            {
                PackId = spec.PackId,
                Root = rowGo,
                Rect = rowRt,
                SelectionFill = selFill,
                SelectionBorder = selBorder,
                StackShadow = shadowImg,
                PackImage = packImg,
                CountText = countText
            };
        }

        private void UpdateShelfSelectionHighlights()
        {
            var staged = _altarView != null ? _altarView.StagedPackId : string.Empty;
            for (var i = 0; i < _shelfRows.Count; i++)
            {
                var selected = !string.IsNullOrEmpty(staged) &&
                    string.Equals(_shelfRows[i].PackId, staged, StringComparison.OrdinalIgnoreCase);
                if (_shelfRows[i].SelectionFill != null)
                    _shelfRows[i].SelectionFill.gameObject.SetActive(selected);
                if (_shelfRows[i].SelectionBorder != null)
                    _shelfRows[i].SelectionBorder.gameObject.SetActive(selected);
                if (_shelfRows[i].PackImage != null)
                    _shelfRows[i].PackImage.rectTransform.localScale = selected ? new Vector3(1.05f, 1.05f, 1f) : Vector3.one;
            }
        }

        private void RefreshChromeUi()
        {
            if (_totalPackBadgeText != null)
            {
                var total = TotalOwnedPacks();
                _totalPackBadgeText.text = total > 0
                    ? After333Localization.Tf("pack.owned_count", total.ToString("N0", CultureInfo.InvariantCulture))
                    : After333Localization.T("pack.owned_none");
            }

            if (_walletHostText != null)
            {
                if (IsTutorialPackOpeningMode)
                    AccountWalletView.Attach(_walletHostText, false, true)?.Render(true, 3, 0, After333Localization.T("common.tutorial_only"));
                else
                    AccountWalletView.ShowSession(_walletHostText, showStardust: false);
            }

            _pendingOpening = HasUnresolvedOpening();
            if (_pendingOpening && !_isBusy) SetStatus(After333Localization.T("pack.status_pending"));

            RefreshLocalizedStaticLabels();
            RefreshBottomActionButtons();
        }

        private void RefreshBottomActionButtons()
        {
            if (_altarView == null) return;
            var phase = _lastPhase = _altarView.Phase;
            _lastFlipped = _altarView.IsAllFlipped;
            _backButton.interactable = !IsTutorialPackOpeningMode && !_isBusy && !_altarView.IsBusy;
            _altarView.SetOpeningInputEnabled(!InputBlocked);
            _altarView.SetOwnedCount(IsTutorialPackOpeningMode ? 0 : GetOwnedCount(StagedPackId));
            _oddsButton.gameObject.SetActive(!IsTutorialPackOpeningMode && phase == CardPackAltarPhase.Staged && StagedPackId == CardPackVisualCatalog.GeneralPackId);
            _oddsButton.interactable = !InputBlocked;

            var stagedQty = phase == CardPackAltarPhase.Staged ? GetOwnedCount(_altarView.StagedPackId) : 0;
            var showMassOpen = !IsTutorialPackOpeningMode && !InputBlocked && phase == CardPackAltarPhase.Staged && stagedQty >= 2;
            if (_massOpenButton != null)
            {
                _massOpenButton.gameObject.SetActive(showMassOpen);
                _massOpenButton.interactable = showMassOpen;
            }
            if (showMassOpen && _massOpenButtonLabel != null)
            {
                _massOpenButtonLabel.text = After333Localization.T("pack.mass_open_default");
            }

            var showFlipAll = phase == CardPackAltarPhase.Revealing && !_altarView.IsAllFlipped;
            if (_flipAllButton != null)
            {
                _flipAllButton.gameObject.SetActive(showFlipAll);
                _flipAllButton.interactable = showFlipAll &&
                    (!IsTutorialPackOpeningMode || IsTutorialActionAllowed(Project333.Runtime.Application.Tutorial.TutorialAction.RevealPracticePackCards));
            }

            var showConfirm = !IsTutorialPackOpeningMode &&
                (phase == CardPackAltarPhase.BatchSummary || (phase == CardPackAltarPhase.Revealing && _altarView.IsAllFlipped));
            if (_confirmButton != null)
            {
                _confirmButton.gameObject.SetActive(showConfirm);
                _confirmButton.interactable = showConfirm && !_isBusy;
            }
        }

        private void UpdateSurplusRunningText()
        {
            if (_surplusRunningText == null) return;
            _surplusRunningText.gameObject.SetActive(_runningSurplusGold > 0);
            if (_runningSurplusGold > 0)
                _surplusRunningText.text = After333Localization.Tf("pack.surplus_running", _runningSurplusGold.ToString("N0", CultureInfo.InvariantCulture));
        }

        private void LoadCardDisplayData()
        {
            if (_cards.Count > 0) return;
            var json = Resources.Load<TextAsset>("Project333/Data/cards");
            if (json == null) return;
            foreach (var card in JsonCardDefinitionDatabase.FromJson(json.text).Cards)
                if (card != null && !string.IsNullOrWhiteSpace(card.Id)) _cards[card.Id] = card;
        }

        private void EnsureUiBuilt()
        {
            if (_uiBuilt) return;
            _uiBuilt = true;

            _sound = new CardPackSoundPlayer(gameObject);

            var canvasGo = new GameObject("CardPackOpeningCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Keep the artwork full bleed with preserved 16:9 pixel proportions across 4:3, 16:9, and 20:9 screens.
            var bgContainer = CreateRect("BackdropContainer", canvasGo.transform, Vector2.zero, Vector2.one);
            var bgFallback = bgContainer.gameObject.AddComponent<Image>();
            bgFallback.color = new Color32(0x16, 0x0E, 0x09, 0xFF);
            bgFallback.raycastTarget = false;
            bgContainer.gameObject.AddComponent<RectMask2D>();

            var bg = CreateRect("Backdrop", bgContainer, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("Project333/UI/PackWorkshop/Workshop");
            if (bg.sprite == null) bg.sprite = CreateStudioBackdropSprite();
            bg.color = Color.white;
            bg.raycastTarget = false;
            var bgAspect = bg.gameObject.AddComponent<AspectRatioFitter>();
            bgAspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgAspect.aspectRatio = 16f / 9f;

            _safeRoot = CreateRect("SafeAreaRoot", canvasGo.transform, Vector2.zero, Vector2.one);

            // Top bar (spans 0.008..0.992 so unified top-left BackButton and top-right GearButton sit symmetrically inside it)
            var topBar = CreateRect("TopBar", _safeRoot, new Vector2(0.008f, 0.895f), new Vector2(0.992f, 0.985f));
            var topBg = topBar.gameObject.AddComponent<Image>();
            StyleBrightPanel(topBg, interactive: false, alpha: 0.90f);

            var backRt = CreateRect("BackButton", _safeRoot, new Vector2(0f, 1f), new Vector2(0f, 1f));
            backRt.gameObject.AddComponent<Image>();
            _backButton = backRt.gameObject.AddComponent<Button>();
            CommonBackButtonPresenter.Apply(_backButton, _safeRoot);
            _backButton.onClick.AddListener(ReturnFromUi);

            _titleText = CreateText("Title", topBar, After333Localization.T("pack.title"), 40, TextAnchor.MiddleLeft,
                new Vector2(0.087f, 0.10f), new Vector2(0.32f, 0.90f), new Color(1f, 0.86f, 0.52f, 1f));
            _totalPackBadgeText = CreateText("TotalPackBadge", topBar, string.Empty, 26, TextAnchor.MiddleLeft,
                new Vector2(0.325f, 0.15f), new Vector2(0.54f, 0.85f), new Color(0.95f, 0.88f, 0.76f, 1f));

            // Wallet host on top-right (leaves ~6.5% gap on far right for GlobalSettingsMenuController gear icon)
            var walletRt = CreateRect("AccountWallet", topBar, new Vector2(0.58f, 0.12f), new Vector2(0.92f, 0.88f));
            _walletHostText = walletRt.gameObject.AddComponent<Text>();
            NoticeTheme.Text(_walletHostText, 24);
            _walletHostText.supportRichText = false;

            // Left shelf panel (29% width) — vertically scrollable 2xN rounded pack grid (3 rows visible without scroll, 7+ packs scroll down)
            var shelfPanel = CreateRect("OwnedPackShelfPanel", _safeRoot, new Vector2(0.018f, 0.112f), new Vector2(0.304f, 0.880f));
            StyleBrightPanel(shelfPanel.gameObject.AddComponent<Image>(), interactive: true, alpha: 0.88f);

            var scrollRt = CreateRect("ShelfScroll", shelfPanel, new Vector2(0.025f, 0.02f), new Vector2(0.975f, 0.98f));
            _shelfScroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            _shelfScroll.horizontal = false;
            _shelfScroll.vertical = true;
            _shelfScroll.movementType = ScrollRect.MovementType.Clamped;
            _shelfScroll.scrollSensitivity = 42f;

            _shelfViewport = CreateRect("Viewport", scrollRt, Vector2.zero, Vector2.one);
            _shelfViewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = _shelfViewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
            _shelfScroll.viewport = _shelfViewport;

            _shelfContent = CreateRect("Content", _shelfViewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
            _shelfContent.pivot = new Vector2(0.5f, 1f);
            _shelfGrid = _shelfContent.gameObject.AddComponent<GridLayoutGroup>();
            _shelfGrid.padding = new RectOffset(8, 8, 8, 8);
            _shelfGrid.spacing = new Vector2(12f, 12f);
            _shelfGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _shelfGrid.constraintCount = 2;
            _shelfGrid.childAlignment = TextAnchor.UpperLeft;
            _shelfGrid.cellSize = new Vector2(240f, 240f);
            var csf = _shelfContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _shelfScroll.content = _shelfContent;

            _shelfPanel = shelfPanel;

            // Right altar panel (67% width) — open luminous stage rather than a dark opaque box
            var altarPanel = CreateRect("PackAltarPanel", _safeRoot, new Vector2(0.318f, 0.112f), new Vector2(0.982f, 0.880f));
            altarPanel.gameObject.AddComponent<Image>().color = new Color(.08f, .03f, .02f, .08f);
            _altarView = CardPackTearAltarView.Create(altarPanel, _sound);
            _altarView.BuildAtmosphere(bg.rectTransform);
            _altarView.TearCompleted += HandleAltarTearCompleted;
            _altarView.SurplusGoldRevealed += HandleSurplusGoldRevealed;
            _altarView.AllCardsRevealed += HandleAllCardsRevealed;
            _altarView.EmptyGoToShopClicked += GoToShopFromUi;

            _surplusRunningText = CreateText("RunningSurplusText", altarPanel, string.Empty, 24, TextAnchor.MiddleRight,
                new Vector2(0.55f, 0.91f), new Vector2(0.97f, 0.98f), new Color(1f, 0.86f, 0.30f, 1f));
            _surplusRunningText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            _surplusRunningText.gameObject.SetActive(false);

            // Bottom bar
            var bottomBar = CreateRect("BottomBar", _safeRoot, new Vector2(0.018f, 0.015f), new Vector2(0.982f, 0.100f));
            StyleBrightPanel(bottomBar.gameObject.AddComponent<Image>(), interactive: false, alpha: 0.90f);

            _statusText = CreateText("StatusText", bottomBar, string.Empty, 24, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.10f), new Vector2(0.64f, 0.90f), new Color(0.95f, 0.90f, 0.82f, 1f));
            _statusText.resizeTextForBestFit = true;
            _statusText.resizeTextMinSize = 16;
            _statusText.resizeTextMaxSize = 24;

            var massRt = CreateRect("MassOpenButton", bottomBar, new Vector2(0.66f, 0.14f), new Vector2(0.98f, 0.86f));
            massRt.gameObject.AddComponent<Image>();
            _massOpenButton = massRt.gameObject.AddComponent<Button>();
            _massOpenButtonLabel = CreateText("Label", massRt, After333Localization.T("pack.mass_open_default"), 26, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
            CardPackRoundedUiSprites.StyleWarmRoundedButton(_massOpenButton, 26);
            _massOpenButton.onClick.AddListener(MassOpenCurrentPackFromUi);
            _massOpenButton.gameObject.SetActive(false);

            var flipAllRt = CreateRect("FlipAllButton", bottomBar, new Vector2(0.72f, 0.14f), new Vector2(0.98f, 0.86f));
            flipAllRt.gameObject.AddComponent<Image>();
            _flipAllButton = flipAllRt.gameObject.AddComponent<Button>();
            _flipAllButtonLabel = CreateText("Label", flipAllRt, After333Localization.T("pack.flip_all"), 28, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
            CardPackRoundedUiSprites.StyleWarmRoundedButton(_flipAllButton, 28);
            _flipAllButton.onClick.AddListener(OnFlipAllClicked);
            _flipAllButton.gameObject.SetActive(false);

            var confirmRt = CreateRect("ConfirmRevealButton", bottomBar, new Vector2(0.74f, 0.14f), new Vector2(0.98f, 0.86f));
            confirmRt.gameObject.AddComponent<Image>();
            _confirmButton = confirmRt.gameObject.AddComponent<Button>();
            _confirmButtonLabel = CreateText("Label", confirmRt, After333Localization.T("common.ok"), 30, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
            CardPackRoundedUiSprites.StyleWarmRoundedButton(_confirmButton, 30);
            _confirmButton.onClick.AddListener(OnConfirmRevealClicked);
            _confirmButton.gameObject.SetActive(false);
            BuildWorkshop(altarPanel);

            SubscribeLanguageChanged();

            // Drag ghost pack overlay on root canvas (exact booster aspect ratio)
            _dragGhostRect = new GameObject("DragGhostPack", typeof(RectTransform)).GetComponent<RectTransform>();
            _dragGhostRect.SetParent(canvasGo.transform, false);
            _dragGhostRect.anchorMin = _dragGhostRect.anchorMax = new Vector2(0.5f, 0.5f);
            _dragGhostRect.sizeDelta = new Vector2(126f, 210f);
            _dragGhostImage = _dragGhostRect.gameObject.AddComponent<Image>();
            _dragGhostImage.preserveAspect = true;
            _dragGhostImage.raycastTarget = false;
            _dragGhostImage.gameObject.SetActive(false);
        }

        private void UpdateSafeArea()
        {
            if (_safeRoot == null || _canvas == null) return;
            var canvasRt = _canvas.transform as RectTransform;
            var size = canvasRt != null ? canvasRt.rect.size : Vector2.zero;
            if (Screen.safeArea == _lastSafeArea && size == _lastCanvasSize) return;
            _lastSafeArea = Screen.safeArea;
            _lastCanvasSize = size;
            if (Screen.width > 0 && Screen.height > 0 && Screen.safeArea.width > 0 && Screen.safeArea.height > 0)
            {
                _safeRoot.anchorMin = new Vector2(Screen.safeArea.xMin / Screen.width, Screen.safeArea.yMin / Screen.height);
                _safeRoot.anchorMax = new Vector2(Screen.safeArea.xMax / Screen.width, Screen.safeArea.yMax / Screen.height);
            }
        }

        private void SetStatus(string message)
        {
            if (_statusText != null) _statusText.text = message ?? string.Empty;
        }

        private void CaptureDisplayContext()
        {
            _displayOwner = AccountSessionState.AccountId;
            _displayToken = AccountSessionState.SessionToken;
            _displayUrl = AccountServerUrl;
        }

        private CancellationTokenSource BeginRequest()
        {
            CancelRequest();
            _requestCancellation = new CancellationTokenSource();
            _isBusy = true;
            _altarView?.SetOpeningInputEnabled(false);
            return _requestCancellation;
        }

        private bool IsCurrentRequest(CancellationTokenSource request, string owner, string token, string url) =>
            this != null && isActiveAndEnabled && ReferenceEquals(_requestCancellation, request) &&
            !request.IsCancellationRequested && AccountSessionState.IsAuthenticated &&
            AccountSessionState.AccountId == owner && AccountSessionState.SessionToken == token && AccountServerUrl == url;

        private void EndRequest(CancellationTokenSource request)
        {
            if (!ReferenceEquals(_requestCancellation, request)) return;
            _requestCancellation = null;
            request.Dispose();
            _isBusy = false;
            _loadingInventory = false;
            if (this != null && (isActiveAndEnabled || _customOpenerForTests != null)) RefreshChromeUi();
        }

        private void CancelRequest()
        {
            var prev = _requestCancellation;
            _requestCancellation = null;
            _isBusy = false;
            _loadingInventory = false;
            if (prev == null) return;
            prev.Cancel();
            prev.Dispose();
        }

        private static void StyleBrightPanel(Image image, bool interactive, float alpha)
        {
            if (image == null) return;
            // Warm Tavern Wood & Bronze rounded panel palette (2026-12-14: Option 1 + high-res 9-Slice rounded corners)
            CardPackRoundedUiSprites.ApplyRoundedFill(image, new Color(0.157f, 0.110f, 0.082f, alpha));
            image.raycastTarget = interactive;
            var legacyOutline = image.GetComponent<Outline>();
            if (legacyOutline != null) legacyOutline.enabled = false;
            CardPackRoundedUiSprites.EnsureRoundedBorder(image.rectTransform, "RoundedPanelBorder",
                new Color(0.804f, 0.659f, 0.447f, 0.58f));
        }

        private Sprite CreateStudioBackdropSprite()
        {
            if (_backdropSprite != null) return _backdropSprite;
            const int w = 128;
            const int h = 72;
            _backdropTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _backdropTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            // Warm Tavern Wood & Bronze radial studio gradient (no blue clash with General/Rare packs)
            var outer = new Color(0.133f, 0.086f, 0.063f, 1f);
            var mid = new Color(0.227f, 0.153f, 0.106f, 1f);
            var center = new Color(0.384f, 0.267f, 0.165f, 1f);
            // Bright studio spotlight centered slightly right (over the pack opening altar)
            var focus = new Vector2(0.64f, 0.54f);
            for (var y = 0; y < h; y++)
            {
                var ny = y / (float)(h - 1);
                for (var x = 0; x < w; x++)
                {
                    var nx = x / (float)(w - 1);
                    var dx = (nx - focus.x) * 1.15f;
                    var dy = (ny - focus.y) * 1.10f;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var spot = Mathf.Exp(-dist * dist * 2.4f);
                    var topWarm = Mathf.Clamp01(ny) * 0.14f;
                    var col = Color.Lerp(outer, mid, Mathf.Clamp01(spot * 1.35f + topWarm));
                    col = Color.Lerp(col, center, Mathf.Pow(spot, 1.5f));
                    pixels[y * w + x] = col;
                }
            }
            _backdropTexture.SetPixels(pixels);
            _backdropTexture.Apply(false, true);
            _backdropSprite = Sprite.Create(_backdropTexture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _backdropSprite;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment,
            Vector2 aMin, Vector2 aMax, Color color)
        {
            var rt = CreateRect(name, parent, aMin, aMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = value;
            t.fontSize = fontSize;
            t.alignment = alignment;
            t.color = color;
            t.supportRichText = false;
            t.raycastTarget = false;
            if (NoticeTheme.Font != null) t.font = NoticeTheme.Font;
            return t;
        }
    }
}
