using System;
using Project333.Runtime.Presentation.Hand;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Project333.Runtime.Presentation.OwnedCards
{
    public sealed partial class OwnedCardsSceneController : MonoBehaviour
    {
        [SerializeField, HideInInspector] private int _editableUiVersion;
        public int EditableUiVersion => _editableUiVersion;
        [SerializeField, HideInInspector] private int _collectionVisualVersion;
        public int CollectionVisualVersion => _collectionVisualVersion;

        // 5x2 pages (user 2026-12-02); the scene still holds the former 12 slots, extras are hidden.
        private const int GridColumnCount = 5; // 5x2 pages (user 2026-12-02)
        private const int GridRowCount = 2;
        private const int CardsPerPage = GridColumnCount * GridRowCount;

        [SerializeField] private CardDefinitionCatalogAsset _cardCatalogAsset;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _accountText;
        [SerializeField] private Text _ownedCardsText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _backButton;
        [SerializeField] private Text _backButtonLabel;
        [Header("Card Grid")]
        [SerializeField] private RectTransform _cardGridRoot;
        [SerializeField] private Button _previousPageButton;
        [SerializeField] private Button _nextPageButton;
        [SerializeField] private Text _previousPageButtonLabel;
        [SerializeField] private Text _nextPageButtonLabel;
        [SerializeField] private Text _pageText;
        [SerializeField] private Vector2 _gridAnchorMin = new Vector2(0.08f, 0.13f);
        [SerializeField] private Vector2 _gridAnchorMax = new Vector2(0.68f, 0.82f);
        [SerializeField] private Vector2 _gridCellSize = new Vector2(146f, 218f);
        [SerializeField] private Vector2 _gridCellSpacing = new Vector2(16f, 20f);
        [SerializeField] private Color _gridSlotColor = new Color(0.08f, 0.105f, 0.15f, 0.96f);
        [SerializeField] private Color _gridSlotEmptyArtworkColor = new Color(0.13f, 0.15f, 0.2f, 1f);
        [SerializeField] private Color _ownedCountTextColor = new Color(1f, 0.94f, 0.7f, 1f);
        [SerializeField] private Color _upgradeReadyGlowColor = new Color(0.24f, 1f, 0.36f, 0.95f);
        [SerializeField] private Vector2 _upgradeReadyGlowDistance = new Vector2(5f, -5f);
        [SerializeField] private Vector2 _arrowButtonSize = new Vector2(64f, 112f);
        [SerializeField] private Color _arrowButtonColor = new Color(0.16f, 0.2f, 0.32f, 0.88f);
        [Header("Detail Panel")]
        [SerializeField] private RectTransform _detailPanelRoot;
        [SerializeField] private Image _detailArtworkImage;
        [SerializeField] private Text _detailTitleText;
        [SerializeField] private Text _detailOwnershipText;
        [SerializeField] private Text _detailMetaText;
        [SerializeField] private Text _detailAttackValueText;
        [SerializeField] private Text _detailHpValueText;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private Text _upgradeButtonLabel;
        [SerializeField] private Vector2 _detailPanelAnchorMin = new Vector2(0.71f, 0.13f);
        [SerializeField] private Vector2 _detailPanelAnchorMax = new Vector2(0.96f, 0.82f);
        [SerializeField] private Color _detailPanelColor = new Color(0.045f, 0.06f, 0.095f, 0.96f);
        [SerializeField] private Color _detailAccentColor = new Color(1f, 0.86f, 0.48f, 1f);
        [SerializeField] private Color _upgradeButtonColor = new Color(0.18f, 0.36f, 0.2f, 0.96f);
        [SerializeField] private Color _upgradeButtonUnavailableColor = new Color(0.23f, 0.24f, 0.28f, 0.82f);
        [SerializeField] private string _accountServerUrl = "http://127.0.0.1:7333";
        [SerializeField] private string _startSceneName = "GameStart_VSlice";
        private const string DefaultEmptyCollectionTextKo = "보유 카드가 없습니다.\n런 보상을 받으면 이곳에 카드가 표시됩니다.";
        [SerializeField] private string _emptyCollectionText = DefaultEmptyCollectionTextKo;

        private CancellationTokenSource _refreshCancellation;
        private CancellationTokenSource _upgradeCancellation;
        private bool _isRefreshing;
        private bool _isUpgradingCard;
        private readonly List<CardGridEntry> _cardGridEntries = new List<CardGridEntry>();
        private readonly Dictionary<string, OwnedCardDto> _ownedCardLookup = new Dictionary<string, OwnedCardDto>(StringComparer.OrdinalIgnoreCase);
        private readonly List<CardGridSlot> _gridSlots = new List<CardGridSlot>(CardsPerPage);
        private int _currentPageIndex;
        private string _selectedCardId = string.Empty;
        private static readonly string[] KoreanFontCandidates =
        {
            "Malgun Gothic",
            "맑은 고딕",
            "Arial Unicode MS",
            "Noto Sans CJK KR",
            "Noto Sans KR"
        };

        private static Font s_runtimeKoreanFont;

        private string AccountServerUrl =>
            Project333.Runtime.Presentation.Project333ServerEndpointSettings.ResolveHttpUrl(_accountServerUrl);

        private void Awake()
        {
            Project333.Runtime.Presentation.Cards.CardCatalogResidency.Retain(_cardCatalogAsset);
            AutoAssignSceneReferences();
            EnsureCardGridUi();
            ApplyStaticVisuals();
            SetStatus(After333Localization.T("collection.preparing"));
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            if (TryInitializeTutorialCollection()) return;
            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Register(this);
            AccountOperationRecovery.Resolved += OnOperationResolved;
            AutoAssignSceneReferences();
            EnsureCardGridUi();
            ApplyStaticVisuals();
            StartCollectionSession();
        }

        private void SubscribeLanguageChanged()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
        }

        private void LateUpdate()
        {
            if (isActiveAndEnabled && !IsTutorialCollectionMode && AccountChanged)
            {
                StartCollectionSession();
                return;
            }
            RefreshResponsiveSceneLayout();
            ResizeCardDetailWindow();
            SyncDetailIdleSprite();
            RefreshDetailStatusVisibility();
        }

        private void OnDisable()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Unregister(this);
            StopCopyPurchaseSuccessVfx();
            CloseCopyPurchasePopup();
            CloseCardDetailFromUi();
            AccountOperationRecovery.Resolved -= OnOperationResolved;
            CancelCollectionRequests();
        }

        private void OnDestroy()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            StopCopyPurchaseSuccessVfx();
            CancelCollectionRequests();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (this == null)
            {
                After333Localization.LanguageChanged -= HandleLanguageChanged;
                return;
            }

            if (_statusText != null) SetStatus(After333Localization.Relocalize(_statusText.text, "collection.", "error."));
            RefreshLocalizedCollectionChrome();
            RefreshCopyPurchaseLocalizedLabels();
            RebuildCardGridEntries();
            _runDeckDirty = true;
            RenderCurrentPage();
            if (_detailPanelRoot != null && _detailPanelRoot.gameObject.activeSelf && !string.IsNullOrWhiteSpace(_selectedCardId))
            {
                RenderSelectedCardDetail();
            }
            else
            {
                RefreshUpgradeButtonState();
            }

            RefreshLoadFailure();
            if (IsTutorialCollectionMode)
            {
                RefreshTutorialCollectionWallet();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (UnityEngine.Application.isPlaying)
            {
                return;
            }

            EditorApplication.delayCall -= MaterializeOwnedCardsUiForEditor;
            EditorApplication.delayCall += MaterializeOwnedCardsUiForEditor;
        }

        [ContextMenu("Materialize Owned Cards UI")]
        public void MaterializeOwnedCardsUiForEditor()
        {
            if (this == null || UnityEngine.Application.isPlaying)
            {
                return;
            }

            AutoAssignSceneReferences();
            EnsureCardGridUi();
            ApplyStaticVisuals();
            EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif

        public async void RefreshOwnedCardsFromUi()
        {
            if (IsTutorialCollectionMode) { TryInitializeTutorialCollection(); return; }
            if (!isActiveAndEnabled || RequestBusy || IsCopyPurchasePopupOpen) return;
            if (!SessionMatches) { StartCollectionSession(); return; }

            var request = _refreshCancellation = new CancellationTokenSource();
            _isRefreshing = true;
            SetStatus(After333Localization.T("collection.loading"));
            RefreshRequestControls();
            try
            {
                var me = await new GuestAuthClient(_collectionUrl).GetMeAsync(_collectionToken, request.Token);
                if (!IsCurrent(request, _refreshCancellation)) return;
                if (me?.ResolvedCollectionSummary == null || me.ResolvedWallet == null ||
                    string.IsNullOrWhiteSpace(me.ResolvedAccount?.ResolvedId) ||
                    !string.Equals(me.ResolvedAccount.ResolvedId, _collectionOwner, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(After333Localization.T("error.collection_unverified"));

                AccountSessionState.ApplyMeResponse(me);
                SetLoadFailure(false);
                PresentOwnedCards(me);
                SetStatus(PendingAccountOperation.HasAnyPending(_collectionUrl)
                    ? After333Localization.T("collection.pending_result") : string.Empty);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception ex)
            {
                if (!IsCurrent(request, _refreshCancellation)) return;
                Debug.LogWarning($"After333 owned cards refresh failed: {ex.GetType().Name}");
                SetStatus(string.Empty);
                SetLoadFailure(true);
            }
            finally
            {
                EndRequest(request, ref _refreshCancellation, ref _isRefreshing);
            }
        }

        public void ReturnToStartSceneFromUi()
        {
            if (IsCopyPurchasePopupOpen) { CloseCopyPurchaseFromUi(); return; }
            if (IsTutorialCollectionMode) return;
            var sceneName = string.IsNullOrWhiteSpace(_startSceneName)
                ? "GameStart_VSlice"
                : _startSceneName;
            SceneManager.LoadScene(sceneName);
        }

        public void ShowPreviousPageFromUi()
        {
            if (_currentPageIndex <= 0)
            {
                return;
            }

            _currentPageIndex--;
            RenderCurrentPage();
            PlayGridPageSlide(-1);
        }

        public void ShowNextPageFromUi()
        {
            var pageCount = CalculatePageCount();
            if (_currentPageIndex >= pageCount - 1)
            {
                return;
            }

            _currentPageIndex++;
            RenderCurrentPage();
            PlayGridPageSlide(1);
        }

        public void SelectCardFromGrid(string cardId)
        {
            if (IsCopyPurchasePopupOpen || _loadFailed || _isRefreshing) return;
            if (IsTutorialCollectionMode && (cardId != TutorialUpgradePractice.CardId || !TutorialCollectionActionAllowed(TutorialAction.SelectUpgradeCard))) return;
            // Run-deck rows may open a card the current tab/filter hides.
            if (string.IsNullOrWhiteSpace(cardId) || !HasCardEntry(cardId) && (IsTutorialCollectionMode || !HasCollectionItem(cardId)))
            {
                return;
            }

            if (!string.Equals(_selectedCardId, cardId, StringComparison.OrdinalIgnoreCase))
            {
                StopUpgradeCelebration();
                StopCopyPurchaseSuccessVfx();
            }
            CloseCollectionFilterPopupFromUi();
            _selectedCardId = cardId;
            RenderCurrentPage();
            RenderSelectedCardDetail();
            OpenCardDetail();
            if (IsTutorialCollectionMode) _tutorialCollectionCompleted?.Invoke(TutorialAction.SelectUpgradeCard);
        }

        public async void UpgradeSelectedCardFromUi()
        {
            if (IsTutorialCollectionMode) { UpgradeTutorialCard(); return; }
            if (!_isCardDetailOpen || IsCopyPurchasePopupOpen || RequestBusy || _loadFailed || PendingAccountOperation.HasAnyPending(AccountServerUrl))
            {
                return;
            }

            if (!SessionMatches)
            {
                if (isActiveAndEnabled) StartCollectionSession();
                return;
            }

            if (!TryGetSelectedUpgradeCost(out _, out var blockedReason))
            {
                SetStatus(blockedReason);
                RefreshUpgradeButtonState();
                return;
            }

            var requestedCardId = _selectedCardId;
            var modelBeforeUpgrade = _detailModel;
            PlayLevelUpButtonPress();
            var request = _upgradeCancellation = new CancellationTokenSource();
            _isUpgradingCard = true;
            SetStatus(After333Localization.T("collection.upgrading"));
            RefreshRequestControls();

            try
            {
                var client = new ServerCardCollectionClient(_collectionUrl);
                var response = await client.UpgradeCardAsync(
                    _collectionToken,
                    requestedCardId,
                    request.Token);
                if (!IsCurrent(request, _upgradeCancellation)) return;
                AccountSessionState.ApplyUpgradeCardResponse(response);
                ApplyUpgradeResponseToOwnedCards(response);
                // Celebrate only the server-confirmed level, and only if that card is still on screen.
                if (_isCardDetailOpen && string.Equals(_selectedCardId, requestedCardId, StringComparison.OrdinalIgnoreCase))
                    PlayUpgradeCelebration(modelBeforeUpgrade, _detailModel);

                var upgradedCard = response.ResolvedUpgradedCard;
                var upgradedCardId = upgradedCard?.ResolvedCardId ?? requestedCardId;
                var upgradedLevel = upgradedCard?.ResolvedUpgradeLevel ?? 0;
                SetStatus(After333Localization.Tf("collection.upgrade_done", ResolveDisplayName(upgradedCardId), upgradedLevel));
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception ex)
            {
                if (!IsCurrent(request, _upgradeCancellation)) return;
                Debug.LogWarning($"After333 card upgrade failed: {ex.GetType().Name}");
                SetStatus(PendingAccountOperation.HasPending(AccountServerUrl, "card_upgrade", requestedCardId)
                    ? After333Localization.T("collection.pending_result") : After333Localization.Tf("collection.upgrade_failed", ex.Message));
            }
            finally
            {
                EndRequest(request, ref _upgradeCancellation, ref _isUpgradingCard);
            }
        }

        private void OnOperationResolved(string operation, string card, bool completed, MeResponse me)
        {
            if (!SessionMatches || !string.Equals(me?.ResolvedAccount?.ResolvedId, _collectionOwner, StringComparison.OrdinalIgnoreCase)) return;
            CancelRequest(ref _refreshCancellation);
            _isRefreshing = false;
            SetLoadFailure(false);
            if (operation == ServerCardCollectionClient.CopyPurchaseOperation) CloseCopyPurchasePopup();
            PresentOwnedCards(me);
            if (operation == "card_upgrade")
                SetStatus(After333Localization.Tf(completed ? "collection.op_upgrade_done" : "collection.op_upgrade_cancel", ResolveDisplayName(card)));
            else if (operation == ServerCardCollectionClient.CopyPurchaseOperation)
                SetStatus(After333Localization.T(completed ? "collection.op_buy_done" : "collection.op_buy_cancel"));
            else
                SetStatus(string.Empty);
            RefreshRequestControls();
        }

        private void PresentOwnedCards(MeResponse meResponse)
        {
            SetAccountTextFromSession();

            var collection = meResponse?.ResolvedCollectionSummary;
            var ownedCards = collection?.ResolvedOwnedCards ?? Array.Empty<OwnedCardDto>();
            RebuildOwnedCardLookup(ownedCards);
            SetActiveRunDeck(meResponse);
            RebuildCardGridEntries();
            RefreshSelectionAndPage();
        }

        private void ApplyUpgradeResponseToOwnedCards(UpgradeCardResponse response)
        {
            SetAccountTextFromSession();

            var collection = response?.ResolvedCollectionSummary;
            if (collection != null)
            {
                RebuildOwnedCardLookup(collection.ResolvedOwnedCards);
            }
            else if (response?.ResolvedUpgradedCard != null)
            {
                var upgradedCard = response.ResolvedUpgradedCard;
                var upgradedCardId = upgradedCard.ResolvedCardId;
                if (!string.IsNullOrWhiteSpace(upgradedCardId))
                {
                    _ownedCardLookup[upgradedCardId] = upgradedCard;
                }
            }

            RebuildCardGridEntries();
            RefreshSelectionAndPage();
        }

        private void RebuildOwnedCardLookup(IReadOnlyList<OwnedCardDto> ownedCards)
        {
            _ownedCardLookup.Clear();

            if (ownedCards == null)
            {
                return;
            }

            foreach (var ownedCard in ownedCards)
            {
                if (ownedCard == null ||
                    string.IsNullOrWhiteSpace(ownedCard.ResolvedCardId) ||
                    (ownedCard.ResolvedCopyCount <= 0 && ownedCard.ResolvedUpgradeLevel <= 0))
                {
                    continue;
                }

                _ownedCardLookup[ownedCard.ResolvedCardId] = ownedCard;
            }
        }

        private void RebuildCardGridEntries()
        {
            _cardGridEntries.Clear();
            if (IsTutorialCollectionMode) { RebuildTutorialCardEntries(); return; }
            // Civilization tab + filters, sorted by civilization → total cost → card ID (user 2026-12-02; ID since 2026-12-19).
            if (RebuildCollectionEntries())
            {
                EnsureGridArtworkLoaded();
                return;
            }

            if (_cardGridEntries.Count == 0)
            {
                foreach (var pair in _ownedCardLookup)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key) || IsMasterCardId(pair.Key))
                    {
                        continue;
                    }

                    _cardGridEntries.Add(new CardGridEntry(
                        pair.Key,
                        ResolveDisplayName(pair.Key),
                        null));
                }

                _cardGridEntries.Sort((left, right) =>
                    string.CompareOrdinal(left.CardId, right.CardId));
                EnsureGridArtworkLoaded();
            }
        }

        private void RenderCurrentPage()
        {
            EnsureCardGridUi();

            if (_cardGridEntries.Count == 0)
            {
                SetOwnedCardsText(ResolveEmptyCollectionText());
                for (var i = 0; i < _gridSlots.Count; i++)
                {
                    _gridSlots[i].SetEmpty(_gridSlotEmptyArtworkColor);
                }

                RefreshEmptyFilterResultState();
                RefreshPageControls();
                return;
            }

            SetOwnedCardsText(string.Empty);
            RefreshEmptyFilterResultState();
            var startIndex = _currentPageIndex * CardsPerPage;
            for (var slotIndex = 0; slotIndex < _gridSlots.Count; slotIndex++)
            {
                var entryIndex = startIndex + slotIndex;
                if (entryIndex >= _cardGridEntries.Count)
                {
                    _gridSlots[slotIndex].SetEmpty(_gridSlotEmptyArtworkColor);
                    continue;
                }

                var entry = _cardGridEntries[entryIndex];
                _ownedCardLookup.TryGetValue(entry.CardId, out var ownedCard);
                var copyCount = ownedCard?.ResolvedCopyCount ?? 0;
                var upgradeLevel = ownedCard?.ResolvedUpgradeLevel ?? 0;
                var cardAsset = ResolveCardAsset(entry.CardId);
                CardDefinition cardDefinition = null;
                try { cardDefinition = ResolveCurrentDefinition(cardAsset); }
                catch (Exception) { cardDefinition = null; }
                var statFont = ResolveCardStatOverlayFont();
                var slotState = BuildGridSlotState(copyCount, upgradeLevel, cardAsset);
                var isUpgradeReady = IsGridCardUpgradeReady(copyCount, upgradeLevel, cardAsset);
                _gridSlots[slotIndex].SetCard(
                    entry,
                    cardDefinition,
                    statFont,
                    copyCount,
                    upgradeLevel,
                    slotState,
                    isUpgradeReady,
                    _gridSlotColor,
                    _gridSlotEmptyArtworkColor,
                    _ownedCountTextColor,
                    _upgradeReadyGlowColor,
                    _upgradeReadyGlowDistance,
                    !string.IsNullOrEmpty(_selectedCardId) &&
                        string.Equals(entry.CardId, _selectedCardId, StringComparison.OrdinalIgnoreCase),
                    SelectCardFromGrid,
                    IsTutorialCollectionMode ? null : (Action<Component, string>)ShowGridHoldPreview,
                    CanSwipeCollectionGrid,
                    ShowNextPageFromUi,
                    ShowPreviousPageFromUi);
            }

            RefreshPageControls();
        }

        internal const string GridStarFilledHex = "#FFD84D";
        internal const string GridStarEmptyHex = "#627380";
        public const string GridCopiesReadyHex = "#5CE67A";
        public const string GridMaxHex = "#FFD84D";

        private string ResolveEmptyCollectionText()
        {
            return string.IsNullOrWhiteSpace(_emptyCollectionText) ||
                   string.Equals(_emptyCollectionText, DefaultEmptyCollectionTextKo, StringComparison.Ordinal)
                ? After333Localization.T("collection.empty_default")
                : _emptyCollectionText;
        }

        // Slot caption under each card (Stage 4):
        // - Draft-only non-obtainable / non-upgradeable cards: NOT dimmed as unowned; labeled "강화 불가" (or "강화 불가 · xN" if owned)
        // - Obtainable unowned cards: "미보유" + ~70% brightness
        // - Owned upgradeable: stars + copy count (green when copies >= required, gold MAX at Lv.3) + progress bar.
        private static GridSlotState BuildGridSlotState(int copyCount, int upgradeLevel, CardDefinitionAsset cardAsset)
        {
            var copies = Mathf.Max(0, copyCount);
            var level = Mathf.Max(0, upgradeLevel);
            var owned = copies > 0 || level > 0;
            if (!IsCardUpgradeable(cardAsset))
            {
                var label = copies > 0
                    ? After333Localization.Tf("collection.slot_not_upgradeable", copies)
                    : After333Localization.T("collection.not_upgradeable");
                return new GridSlotState(label, true, false, 0f, false);
            }
            if (!owned) return new GridSlotState(After333Localization.T("collection.slot_unowned"), false, false, 0f, false);
            var stars = GridStars(level);
            if (!EconomyConfigState.TryGetNextUpgradeCost(level, out var cost))
                return new GridSlotState($"{stars} <color={GridMaxHex}>MAX</color>", true, true, 1f, true);
            var fill = cost.RequiredCopyCount <= 0 ? 1f : Mathf.Clamp01(copies / (float)cost.RequiredCopyCount);
            var copiesReady = copies >= cost.RequiredCopyCount;
            var countPart = copiesReady
                ? $"<color={GridCopiesReadyHex}>{copies}/{cost.RequiredCopyCount}</color>"
                : $"{copies}/{cost.RequiredCopyCount}";
            return new GridSlotState($"{stars}  {countPart}", true, true, fill, copiesReady);
        }

        private static string GridStars(int level)
        {
            var filled = Mathf.Clamp(level, 0, CardUpgradeRules.MaxLevel);
            var builder = new StringBuilder();
            if (filled > 0) builder.Append("<color=").Append(GridStarFilledHex).Append('>').Append('★', filled).Append("</color>");
            if (filled < CardUpgradeRules.MaxLevel)
                builder.Append("<color=").Append(GridStarEmptyHex).Append('>').Append('★', CardUpgradeRules.MaxLevel - filled).Append("</color>");
            return builder.ToString();
        }

        private readonly struct GridSlotState
        {
            public GridSlotState(string text, bool isOwned, bool showBar, float barFill, bool barComplete)
            {
                Text = text;
                IsOwned = isOwned;
                ShowBar = showBar;
                BarFill = barFill;
                BarComplete = barComplete;
            }

            public string Text { get; }
            public bool IsOwned { get; }
            public bool ShowBar { get; }
            public float BarFill { get; }
            public bool BarComplete { get; }
        }

        private bool IsGridCardUpgradeReady(
            int copyCount,
            int upgradeLevel,
            CardDefinitionAsset cardAsset)
        {
            if (!IsCardUpgradeable(cardAsset))
            {
                return false;
            }

            var safeCopyCount = Mathf.Max(0, copyCount);
            var safeUpgradeLevel = Mathf.Max(0, upgradeLevel);
            return EconomyConfigState.TryGetNextUpgradeCost(safeUpgradeLevel, out var cost) &&
                   safeCopyCount >= cost.RequiredCopyCount &&
                   DisplayedCollectionGold >= cost.RequiredResourceGold &&
                   DisplayedCollectionStardust >= cost.RequiredStardust;
        }

        private bool HasCardEntry(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            for (var i = 0; i < _cardGridEntries.Count; i++)
            {
                if (string.Equals(_cardGridEntries[i].CardId, cardId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void RenderSelectedCardDetail()
        {
            EnsureDetailPanelUi();

            if (string.IsNullOrWhiteSpace(_selectedCardId))
            {
                RenderDetailWindow(OwnedCardDetailModel.Unavailable(After333Localization.T("collection.select_card"), string.Empty), null);
                RefreshUpgradeButtonState();
                return;
            }

            var cardAsset = ResolveCardAsset(_selectedCardId);
            var displayName = cardAsset != null && !string.IsNullOrWhiteSpace(cardAsset.DisplayName)
                ? cardAsset.DisplayName
                : _selectedCardId;
            _ownedCardLookup.TryGetValue(_selectedCardId, out var ownedCard);
            var copyCount = ownedCard?.ResolvedCopyCount ?? 0;
            var upgradeLevel = ownedCard?.ResolvedUpgradeLevel ?? 0;
            RenderDetailWindow(BuildDetailModel(cardAsset, displayName, copyCount, upgradeLevel), cardAsset);
            RefreshUpgradeButtonState();
        }

        private OwnedCardDetailModel BuildDetailModel(
            CardDefinitionAsset cardAsset,
            string displayName,
            int copyCount,
            int upgradeLevel)
        {
            if (cardAsset == null)
            {
                return OwnedCardDetailModel.Unavailable(displayName, After333Localization.T("collection.card_not_found"));
            }

            CardDefinition definition;
            try
            {
                definition = ResolveCurrentDefinition(cardAsset);
            }
            catch (Exception ex)
            {
                return OwnedCardDetailModel.Unavailable(displayName, After333Localization.Tf("collection.card_parse_failed", ex.Message));
            }

            var record = ResolveCurrentRecord(cardAsset.CardId);
            return OwnedCardDetailModel.Build(
                definition,
                displayName,
                record?.Rarity ?? cardAsset.Rarity,
                record?.Affiliation ?? cardAsset.Affiliation,
                record?.EffectText ?? cardAsset.EffectText,
                record?.SpecialEffectText ?? cardAsset.SpecialEffectText,
                copyCount,
                upgradeLevel,
                DisplayedCollectionGold,
                DisplayedCollectionStardust);
        }

        private static bool IsCardUpgradeable(CardDefinitionAsset cardAsset)
        {
            if (cardAsset == null)
            {
                return false;
            }

            try
            {
                return CardUpgradeRules.IsCardUpgradeable(ResolveCurrentDefinition(cardAsset));
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool TryGetSelectedUpgradeCost(out CardUpgradeCost cost, out string blockedReason)
        {
            cost = default;
            blockedReason = string.Empty;

            if (string.IsNullOrWhiteSpace(_selectedCardId))
            {
                blockedReason = After333Localization.T("collection.upgrade_select");
                return false;
            }

            if (!_ownedCardLookup.TryGetValue(_selectedCardId, out var ownedCard) || ownedCard == null)
            {
                blockedReason = After333Localization.T("collection.upgrade_unowned");
                return false;
            }

            if (!IsCardUpgradeable(ResolveCardAsset(_selectedCardId)))
            {
                blockedReason = After333Localization.T("collection.not_upgradeable");
                return false;
            }

            var copyCount = Mathf.Max(0, ownedCard.ResolvedCopyCount);
            var upgradeLevel = Mathf.Max(0, ownedCard.ResolvedUpgradeLevel);
            if (!EconomyConfigState.TryGetNextUpgradeCost(upgradeLevel, out cost))
            {
                blockedReason = After333Localization.Tf("collection.upgrade_max", CardUpgradeRules.MaxLevel);
                return false;
            }

            if (copyCount < cost.RequiredCopyCount)
            {
                blockedReason = After333Localization.Tf("collection.upgrade_need_cards", copyCount, cost.RequiredCopyCount);
                return false;
            }

            if (DisplayedCollectionGold < cost.RequiredResourceGold)
            {
                blockedReason = After333Localization.Tf("collection.upgrade_need_gold", DisplayedCollectionGold, cost.RequiredResourceGold);
                return false;
            }

            if (DisplayedCollectionStardust < cost.RequiredStardust)
            {
                blockedReason = After333Localization.Tf("collection.upgrade_need_stardust", DisplayedCollectionStardust, cost.RequiredStardust);
                return false;
            }

            blockedReason = After333Localization.Tf("collection.upgrade_ready", cost.LevelTo);
            return true;
        }

        private void RefreshUpgradeButtonState()
        {
            if (_upgradeButton == null)
            {
                return;
            }

            var canUpgrade = TryGetSelectedUpgradeCost(out _, out _);
            var isInteractable = !_loadFailed && !IsCopyPurchasePopupOpen && canUpgrade && (IsTutorialCollectionMode ? TutorialCollectionActionAllowed(TutorialAction.UpgradePracticeCard) : !PendingAccountOperation.HasAnyPending(AccountServerUrl)) && !_isRefreshing && !_isUpgradingCard && !_isPurchasingCopies;
            _upgradeButton.interactable = isInteractable;
            // Red with the arrow only when Level Up is possible; otherwise grey with the reason (user 2026-12-02).
            RefreshLevelUpButtonVisual(isInteractable);
            RefreshCopyPurchaseButton();
        }

        private CardDefinitionAsset ResolveCardAsset(string cardId)
        {
            if (!string.IsNullOrWhiteSpace(cardId) &&
                _cardCatalogAsset != null &&
                _cardCatalogAsset.TryGetCardAsset(cardId, out var cardAsset))
            {
                return cardAsset;
            }

            return null;
        }

        private static TextAsset s_ownedCardSource;
#if UNITY_EDITOR
        private static string s_ownedCardJson;
#endif
        private static Dictionary<string, JsonCardDefinitionRecord> s_ownedCardRecords;

        private static JsonCardDefinitionRecord ResolveCurrentRecord(string cardId)
        {
            var source = Resources.Load<TextAsset>("Project333/Data/cards");
            if (source == null || string.IsNullOrWhiteSpace(cardId)) return null;
            // CC-20261219-02: TextAsset.text builds a new ~140 KB string on every read, and this runs for every card
            // of the collection. Builds key the parsed records on the asset itself; only the Editor, where cards.json
            // can be reimported in place, still compares the text.
#if UNITY_EDITOR
            var stale = s_ownedCardRecords == null || !ReferenceEquals(s_ownedCardSource, source) ||
                !string.Equals(s_ownedCardJson, source.text, StringComparison.Ordinal);
#else
            var stale = s_ownedCardRecords == null || !ReferenceEquals(s_ownedCardSource, source);
#endif
            if (stale)
            {
                var records = new Dictionary<string, JsonCardDefinitionRecord>(StringComparer.Ordinal);
                foreach (var card in JsonCardDefinitionDatabase.FromJson(source.text).Cards)
                    if (card != null) records.Add(card.Id, card);
                s_ownedCardRecords = records;
                s_ownedCardSource = source;
#if UNITY_EDITOR
                s_ownedCardJson = source.text;
#endif
            }
            return s_ownedCardRecords.TryGetValue(cardId, out var record) ? record : null;
        }

        private static CardDefinition ResolveCurrentDefinition(CardDefinitionAsset asset)
        {
            // Assets still supply artwork/controllers and localized keyword text; gameplay values use the battle DB.
            return ResolveCurrentRecord(asset.CardId)?.ToDefinition() ?? asset.ToDefinition();
        }

        private int CalculatePageCount()
        {
            return Mathf.Max(1, Mathf.CeilToInt(_cardGridEntries.Count / (float)CardsPerPage));
        }

        private void RefreshPageControls()
        {
            var pageCount = CalculatePageCount();
            _currentPageIndex = Mathf.Clamp(_currentPageIndex, 0, pageCount - 1);

            if (_previousPageButton != null)
            {
                _previousPageButton.interactable = _currentPageIndex > 0;
            }

            if (_nextPageButton != null)
            {
                _nextPageButton.interactable = _currentPageIndex < pageCount - 1;
            }

            if (_pageText != null)
            {
                _pageText.text = IsTutorialCollectionMode
                    ? $"{_currentPageIndex + 1} / {pageCount}"
                    : $"{CollectionTabName()} {_currentPageIndex + 1} / {pageCount}";
            }

            RefreshCollectionChrome();
        }

        private static Sprite ResolveCardArtwork(string cardId, CardDefinitionAsset cardAsset)
        {
            if (CardArtworkLibrary.TryGetArtwork(cardId, out var artwork) && artwork != null)
            {
                return artwork;
            }

            return cardAsset != null ? cardAsset.BoardSprite : null;
        }

        private string ResolveDisplayName(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return "Unknown Card";
            }

            string fallback = null;
            if (_cardCatalogAsset != null &&
                _cardCatalogAsset.TryGetCardAsset(cardId, out var cardAsset) &&
                !string.IsNullOrWhiteSpace(cardAsset.DisplayName))
            {
                fallback = cardAsset.DisplayName;
            }

            return After333Localization.ResolveUiCardName(cardId, fallback);
        }

        private static bool IsMasterCard(CardDefinitionAsset cardAsset)
        {
            if (cardAsset == null)
            {
                return false;
            }

            return IsMasterCardId(cardAsset.CardId) ||
                   string.Equals(cardAsset.DisplayName, "Master", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardAsset.DisplayName, "마스터", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMasterCardId(string cardId)
        {
            return string.Equals(cardId, "Master", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(cardId, "MasterCard", StringComparison.OrdinalIgnoreCase);
        }

        private void SetAccountTextFromSession()
        {
            if (_accountText == null)
            {
                return;
            }

            if (IsTutorialCollectionMode) RefreshTutorialCollectionWallet();
            else AccountWalletView.ShowSession(_accountText, showStardust: true);
        }

        private void SetOwnedCardsText(string text)
        {
            if (_ownedCardsText != null)
            {
                _ownedCardsText.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));
                _ownedCardsText.text = text ?? string.Empty;
            }
        }

        private void SetStatus(string status)
        {
            if (_detailStatusText != null)
            {
                _detailStatusText.text = status ?? string.Empty;
                MarkDetailStatusShown();
            }
            if (_statusText != null)
            {
                _statusText.text = status ?? string.Empty;
                _statusText.gameObject.SetActive(!string.IsNullOrEmpty(status) && !IsTutorialCollectionMode);
            }
        }

        private void SetBackButtonInteractable(bool isInteractable)
        {
            if (_backButton != null)
            {
                _backButton.interactable = isInteractable;
            }
        }

        private void EnsureCardGridUi()
        {
            SubscribeLanguageChanged();
            var parent = ResolveOwnedCardsPanel();
            if (parent == null)
            {
                return;
            }

            if (_ownedCardsText != null)
            {
                _ownedCardsText.gameObject.SetActive(false);
            }

            var applyDefaultGridLayout = false;
            if (_cardGridRoot == null)
            {
                if (parent.Find("CardGridRoot") is RectTransform existingGridRoot)
                {
                    _cardGridRoot = existingGridRoot;
                }
                else
                {
                    var gridObject = new GameObject("CardGridRoot", typeof(RectTransform), typeof(GridLayoutGroup));
                    RegisterEditorCreatedObject(gridObject);
                    _cardGridRoot = gridObject.GetComponent<RectTransform>();
                    _cardGridRoot.SetParent(parent, false);
                    applyDefaultGridLayout = true;
                }
            }

            ConfigureCardGridRoot(applyDefaultGridLayout);
            EnsureCardGridSlots();
            EnsurePageButtonUi(parent);
            EnsureDetailPanelUi();
            ApplyCollectionGalleryLayout();
        }

        private void EnsureDetailPanelUi()
        {
            var parent = transform as RectTransform;
            if (parent == null)
            {
                return;
            }

            var applyDefaultPanelLayout = false;
            if (_detailPanelRoot == null)
            {
                if ((transform.Find("CardDetailModal/DetailPanel") ?? transform.Find("DetailPanel")) is RectTransform existingPanel)
                {
                    _detailPanelRoot = existingPanel;
                }
                else
                {
                    var panelObject = new GameObject("DetailPanel", typeof(RectTransform), typeof(Image));
                    RegisterEditorCreatedObject(panelObject);
                    _detailPanelRoot = panelObject.GetComponent<RectTransform>();
                    _detailPanelRoot.SetParent(parent, false);
                    applyDefaultPanelLayout = true;
                }
            }

            if (applyDefaultPanelLayout)
            {
                _detailPanelRoot.anchorMin = _detailPanelAnchorMin;
                _detailPanelRoot.anchorMax = _detailPanelAnchorMax;
                _detailPanelRoot.pivot = new Vector2(0.5f, 0.5f);
                _detailPanelRoot.offsetMin = Vector2.zero;
                _detailPanelRoot.offsetMax = Vector2.zero;
            }

            _detailPanelRoot.SetAsLastSibling();

            var panelImage = _detailPanelRoot.GetComponent<Image>();
            if (panelImage == null)
            {
                panelImage = _detailPanelRoot.gameObject.AddComponent<Image>();
            }

            if (panelImage != null)
            {
                panelImage.color = _detailPanelColor;
                panelImage.raycastTarget = false;
            }

            _detailTitleText = FindOrCreateText(
                _detailPanelRoot,
                "DetailTitleText",
                ref _detailTitleText,
                new Vector2(0f, 0.86f),
                new Vector2(1f, 1f),
                new Vector2(18f, 8f),
                new Vector2(-18f, -10f),
                25,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                applyDefaultPanelLayout);
            if (_detailTitleText != null)
            {
                _detailTitleText.color = _detailAccentColor;
                _detailTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
                _detailTitleText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            _detailArtworkImage = FindOrCreateImage(
                _detailPanelRoot,
                "DetailArtworkImage",
                ref _detailArtworkImage,
                new Vector2(0.12f, 0.54f),
                new Vector2(0.88f, 0.86f),
                Vector2.zero,
                Vector2.zero,
                applyDefaultPanelLayout);
            if (_detailArtworkImage != null)
            {
                _detailArtworkImage.preserveAspect = true;
                _detailArtworkImage.raycastTarget = false;
            }

            _detailOwnershipText = FindOrCreateText(
                _detailPanelRoot,
                "DetailOwnershipText",
                ref _detailOwnershipText,
                new Vector2(0f, 0.11f),
                new Vector2(1f, 0.47f),
                new Vector2(22f, 14f),
                new Vector2(-22f, -4f),
                18,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                applyDefaultPanelLayout);
            if (_detailOwnershipText != null)
            {
                _detailOwnershipText.color = _ownedCountTextColor;
            }

            _detailMetaText = FindOrCreateText(
                _detailPanelRoot,
                "DetailMetaText",
                ref _detailMetaText,
                new Vector2(0f, 0.47f),
                new Vector2(1f, 0.54f),
                new Vector2(18f, 0f),
                new Vector2(-18f, 0f),
                16,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                applyDefaultPanelLayout,
                preserveExistingStyle: true);
            if (_detailMetaText != null)
            {
                _detailMetaText.supportRichText = true;
            }

            _upgradeButton = FindOrCreateDetailButton(
                _detailPanelRoot,
                "UpgradeButton",
                ref _upgradeButton,
                ref _upgradeButtonLabel,
                applyDefaultPanelLayout);
            ConfigureUpgradeButton();
            ApplyCardDetailModalLayout();
            RefreshUpgradeButtonState();
        }

        private Button FindOrCreateDetailButton(
            RectTransform parent,
            string buttonName,
            ref Button cachedButton,
            ref Text cachedLabel,
            bool applyDefaultLayout)
        {
            var shouldApplyDefaultLayout = applyDefaultLayout;
            if (cachedButton == null)
            {
                if (parent.Find(buttonName) is RectTransform existingButtonTransform)
                {
                    cachedButton = existingButtonTransform.GetComponent<Button>();
                    if (cachedButton == null)
                    {
                        cachedButton = existingButtonTransform.gameObject.AddComponent<Button>();
                        shouldApplyDefaultLayout = true;
                    }

                    cachedLabel = cachedButton.GetComponentInChildren<Text>(true);
                    if (cachedLabel == null)
                    {
                        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                        RegisterEditorCreatedObject(labelObject);
                        var labelRect = labelObject.GetComponent<RectTransform>();
                        labelRect.SetParent(existingButtonTransform, false);
                        StretchFull(labelRect, 6f);
                        cachedLabel = labelObject.GetComponent<Text>();
                    }
                }
                else
                {
                    var buttonObject = new GameObject(buttonName, typeof(RectTransform), typeof(Image), typeof(Button));
                    RegisterEditorCreatedObject(buttonObject);
                    var buttonRect = buttonObject.GetComponent<RectTransform>();
                    buttonRect.SetParent(parent, false);
                    cachedButton = buttonObject.GetComponent<Button>();
                    shouldApplyDefaultLayout = true;

                    var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    RegisterEditorCreatedObject(labelObject);
                    var labelRect = labelObject.GetComponent<RectTransform>();
                    labelRect.SetParent(buttonRect, false);
                    StretchFull(labelRect, 6f);
                    cachedLabel = labelObject.GetComponent<Text>();
                }
            }

            if (cachedButton != null && cachedLabel == null)
            {
                cachedLabel = cachedButton.GetComponentInChildren<Text>(true);
                if (cachedLabel == null)
                {
                    var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    RegisterEditorCreatedObject(labelObject);
                    var labelRect = labelObject.GetComponent<RectTransform>();
                    labelRect.SetParent(cachedButton.transform, false);
                    StretchFull(labelRect, 6f);
                    cachedLabel = labelObject.GetComponent<Text>();
                }
            }

            if (cachedButton != null && shouldApplyDefaultLayout)
            {
                var rectTransform = cachedButton.GetComponent<RectTransform>();
                rectTransform.anchorMin = new Vector2(0.12f, 0.03f);
                rectTransform.anchorMax = new Vector2(0.88f, 0.105f);
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }

            return cachedButton;
        }

        private void ConfigureUpgradeButton()
        {
            if (_upgradeButton == null)
            {
                return;
            }

            var image = _upgradeButton.GetComponent<Image>();
            if (image == null)
            {
                image = _upgradeButton.gameObject.AddComponent<Image>();
            }

            if (image != null)
            {
                image.raycastTarget = true;
                _upgradeButton.targetGraphic = image;
            }

            var colors = _upgradeButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.96f);
            colors.pressedColor = new Color(0.74f, 0.92f, 0.74f, 0.96f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.55f);
            _upgradeButton.colors = colors;

            _upgradeButton.onClick.RemoveListener(UpgradeSelectedCardFromUi);
            _upgradeButton.onClick.AddListener(UpgradeSelectedCardFromUi);

            ConfigureText(_upgradeButtonLabel, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (_upgradeButtonLabel != null)
            {
                _upgradeButtonLabel.raycastTarget = false;
            }
        }

        private static Text FindOrCreateText(
            RectTransform parent,
            string objectName,
            ref Text cachedText,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            int fontSize,
            FontStyle fontStyle,
            TextAnchor alignment,
            bool applyDefaultLayout = false,
            bool preserveExistingStyle = false)
        {
            var shouldApplyDefaultLayout = applyDefaultLayout;
            var shouldApplyDefaultStyle = !preserveExistingStyle;
            if (cachedText == null)
            {
                if (parent.Find(objectName) is RectTransform existingText)
                {
                    cachedText = existingText.GetComponent<Text>();
                    if (cachedText == null)
                    {
                        cachedText = existingText.gameObject.AddComponent<Text>();
                        shouldApplyDefaultLayout = true;
                        shouldApplyDefaultStyle = true;
                    }
                }
                else
                {
                    var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
                    RegisterEditorCreatedObject(textObject);
                    var textRect = textObject.GetComponent<RectTransform>();
                    textRect.SetParent(parent, false);
                    cachedText = textObject.GetComponent<Text>();
                    shouldApplyDefaultLayout = true;
                    shouldApplyDefaultStyle = true;
                }
            }

            if (cachedText == null)
            {
                return null;
            }

            if (shouldApplyDefaultLayout)
            {
                var rectTransform = cachedText.rectTransform;
                rectTransform.anchorMin = anchorMin;
                rectTransform.anchorMax = anchorMax;
                rectTransform.offsetMin = offsetMin;
                rectTransform.offsetMax = offsetMax;
            }

            if (shouldApplyDefaultStyle)
            {
                ConfigureText(cachedText, fontSize, fontStyle, alignment);
            }

            cachedText.raycastTarget = false;
            return cachedText;
        }

        private static Image FindOrCreateImage(
            RectTransform parent,
            string objectName,
            ref Image cachedImage,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool applyDefaultLayout = false)
        {
            var shouldApplyDefaultLayout = applyDefaultLayout;
            if (cachedImage == null)
            {
                if (parent.Find(objectName) is RectTransform existingImage)
                {
                    cachedImage = existingImage.GetComponent<Image>();
                    if (cachedImage == null)
                    {
                        cachedImage = existingImage.gameObject.AddComponent<Image>();
                        shouldApplyDefaultLayout = true;
                    }
                }
                else
                {
                    var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
                    RegisterEditorCreatedObject(imageObject);
                    var imageRect = imageObject.GetComponent<RectTransform>();
                    imageRect.SetParent(parent, false);
                    cachedImage = imageObject.GetComponent<Image>();
                    shouldApplyDefaultLayout = true;
                }
            }

            if (cachedImage == null)
            {
                return null;
            }

            if (shouldApplyDefaultLayout)
            {
                var rectTransform = cachedImage.rectTransform;
                rectTransform.anchorMin = anchorMin;
                rectTransform.anchorMax = anchorMax;
                rectTransform.offsetMin = offsetMin;
                rectTransform.offsetMax = offsetMax;
            }

            return cachedImage;
        }

        private RectTransform ResolveOwnedCardsPanel()
        {
            if (transform.Find("OwnedCardsPanel") is RectTransform ownedCardsPanel)
            {
                return ownedCardsPanel;
            }

            return transform as RectTransform;
        }

        private void ConfigureCardGridRoot(bool applyDefaultLayout)
        {
            if (_cardGridRoot == null)
            {
                return;
            }

            if (applyDefaultLayout)
            {
                _cardGridRoot.anchorMin = _gridAnchorMin;
                _cardGridRoot.anchorMax = _gridAnchorMax;
                _cardGridRoot.pivot = new Vector2(0.5f, 0.5f);
                _cardGridRoot.offsetMin = Vector2.zero;
                _cardGridRoot.offsetMax = Vector2.zero;
            }

            var gridLayout = _cardGridRoot.GetComponent<GridLayoutGroup>();
            var addedGridLayout = false;
            if (gridLayout == null)
            {
                gridLayout = _cardGridRoot.gameObject.AddComponent<GridLayoutGroup>();
                addedGridLayout = true;
            }

            if (applyDefaultLayout || addedGridLayout)
            {
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = GridColumnCount;
                gridLayout.childAlignment = TextAnchor.MiddleCenter;
                gridLayout.cellSize = _gridCellSize;
                gridLayout.spacing = _gridCellSpacing;
                gridLayout.padding = new RectOffset(0, 0, 0, 0);
                gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
                gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            }
        }

        private void EnsureCardGridSlots()
        {
            if (_cardGridRoot == null)
            {
                return;
            }

            _gridSlots.Clear();
            for (var i = 0; i < CardsPerPage; i++)
            {
                var slotName = $"CardSlot_{i:00}";
                var slotTransform = _cardGridRoot.Find(slotName) as RectTransform;
                if (slotTransform == null)
                {
                    slotTransform = CreateCardSlot(slotName, _cardGridRoot);
                }

                _gridSlots.Add(new CardGridSlot(slotTransform));
            }

            // Slots saved for the former 6x2 page stay in the scene but are not used.
            for (var i = CardsPerPage; i < 32; i++)
            {
                var legacy = _cardGridRoot.Find($"CardSlot_{i:00}");
                if (legacy == null) break;
                if (legacy.gameObject.activeSelf) legacy.gameObject.SetActive(false);
            }
        }

        private RectTransform CreateCardSlot(string slotName, RectTransform parent)
        {
            var slotObject = new GameObject(slotName, typeof(RectTransform), typeof(Image), typeof(Button));
            RegisterEditorCreatedObject(slotObject);
            var slotRect = slotObject.GetComponent<RectTransform>();
            slotRect.SetParent(parent, false);

            var artworkObject = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
            RegisterEditorCreatedObject(artworkObject);
            var artworkRect = artworkObject.GetComponent<RectTransform>();
            artworkRect.SetParent(slotRect, false);
            artworkRect.anchorMin = new Vector2(0f, 0f);
            artworkRect.anchorMax = new Vector2(1f, 1f);
            artworkRect.offsetMin = new Vector2(8f, 42f);
            artworkRect.offsetMax = new Vector2(-8f, -8f);
            var artworkImage = artworkObject.GetComponent<Image>();
            artworkImage.preserveAspect = true;
            artworkImage.raycastTarget = false;

            var fallbackObject = new GameObject("FallbackNameText", typeof(RectTransform), typeof(Text));
            RegisterEditorCreatedObject(fallbackObject);
            var fallbackRect = fallbackObject.GetComponent<RectTransform>();
            fallbackRect.SetParent(artworkRect, false);
            StretchFull(fallbackRect, 8f);
            var fallbackText = fallbackObject.GetComponent<Text>();
            ConfigureText(fallbackText, 15, FontStyle.Bold, TextAnchor.MiddleCenter);

            var countObject = new GameObject("CountLevelText", typeof(RectTransform), typeof(Text));
            RegisterEditorCreatedObject(countObject);
            var countRect = countObject.GetComponent<RectTransform>();
            countRect.SetParent(slotRect, false);
            countRect.anchorMin = new Vector2(0f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(0.5f, 0f);
            countRect.offsetMin = new Vector2(8f, 6f);
            countRect.offsetMax = new Vector2(-8f, 38f);
            var countText = countObject.GetComponent<Text>();
            ConfigureText(countText, 17, FontStyle.Bold, TextAnchor.MiddleCenter);

            return slotRect;
        }

        private void EnsurePageButtonUi(RectTransform parent)
        {
            if (_previousPageButton == null)
            {
                _previousPageButton = FindOrCreatePageButton(
                    parent,
                    "PreviousPageButton",
                    new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f),
                    new Vector2(34f, 0f),
                    "<",
                    out _previousPageButtonLabel);
            }

            if (_nextPageButton == null)
            {
                _nextPageButton = FindOrCreatePageButton(
                    parent,
                    "NextPageButton",
                    new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f),
                    new Vector2(-34f, 0f),
                    ">",
                    out _nextPageButtonLabel);
            }

            if (_pageText == null)
            {
                if (parent.Find("PageText") is RectTransform existingPageText)
                {
                    _pageText = existingPageText.GetComponent<Text>();
                    if (_pageText == null)
                    {
                        _pageText = existingPageText.gameObject.AddComponent<Text>();
                    }
                }
                else
                {
                    var pageTextObject = new GameObject("PageText", typeof(RectTransform), typeof(Text));
                    RegisterEditorCreatedObject(pageTextObject);
                    var pageTextRect = pageTextObject.GetComponent<RectTransform>();
                    pageTextRect.SetParent(parent, false);
                    pageTextRect.anchorMin = new Vector2(0.36f, 0f);
                    pageTextRect.anchorMax = new Vector2(0.4f, 0f);
                    pageTextRect.pivot = new Vector2(0.5f, 0f);
                    pageTextRect.sizeDelta = new Vector2(160f, 36f);
                    pageTextRect.anchoredPosition = new Vector2(0f, 14f);
                    _pageText = pageTextObject.GetComponent<Text>();
                }
            }

            ConfigurePageButton(_previousPageButton, _previousPageButtonLabel, "<");
            ConfigurePageButton(_nextPageButton, _nextPageButtonLabel, ">");
            ConfigureText(_pageText, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (_pageText != null)
            {
                _pageText.color = _ownedCountTextColor;
            }
        }

        private Button FindOrCreatePageButton(
            RectTransform parent,
            string buttonName,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPosition,
            string label,
            out Text labelText)
        {
            Button button;
            var shouldApplyDefaultLayout = false;
            if (parent.Find(buttonName) is RectTransform existingButtonTransform)
            {
                button = existingButtonTransform.GetComponent<Button>();
                if (button == null)
                {
                    button = existingButtonTransform.gameObject.AddComponent<Button>();
                    shouldApplyDefaultLayout = true;
                }

                labelText = button.GetComponentInChildren<Text>(true);
                if (labelText == null)
                {
                    var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    RegisterEditorCreatedObject(labelObject);
                    var labelRect = labelObject.GetComponent<RectTransform>();
                    labelRect.SetParent(existingButtonTransform, false);
                    StretchFull(labelRect, 4f);
                    labelText = labelObject.GetComponent<Text>();
                }
            }
            else
            {
                var buttonObject = new GameObject(buttonName, typeof(RectTransform), typeof(Image), typeof(Button));
                RegisterEditorCreatedObject(buttonObject);
                var buttonRect = buttonObject.GetComponent<RectTransform>();
                buttonRect.SetParent(parent, false);
                button = buttonObject.GetComponent<Button>();
                shouldApplyDefaultLayout = true;

                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                RegisterEditorCreatedObject(labelObject);
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.SetParent(buttonRect, false);
                StretchFull(labelRect, 4f);
                labelText = labelObject.GetComponent<Text>();
            }

            var rectTransform = button.GetComponent<RectTransform>();
            if (shouldApplyDefaultLayout)
            {
                rectTransform.anchorMin = anchor;
                rectTransform.anchorMax = anchor;
                rectTransform.pivot = pivot;
                rectTransform.sizeDelta = _arrowButtonSize;
                rectTransform.anchoredPosition = anchoredPosition;
            }

            if (labelText != null)
            {
                labelText.text = label;
            }

            return button;
        }

        private void ConfigurePageButton(Button button, Text labelText, string label)
        {
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = _arrowButtonColor;
                image.raycastTarget = true;
                button.targetGraphic = image;
            }

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.75f, 0.84f, 1f, 0.88f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.38f, 0.52f);
            button.colors = colors;

            if (button == _previousPageButton)
            {
                button.onClick.RemoveListener(ShowPreviousPageFromUi);
                button.onClick.AddListener(ShowPreviousPageFromUi);
            }
            else if (button == _nextPageButton)
            {
                button.onClick.RemoveListener(ShowNextPageFromUi);
                button.onClick.AddListener(ShowNextPageFromUi);
            }

            ConfigureText(labelText, 42, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (labelText != null)
            {
                labelText.text = label;
                labelText.raycastTarget = false;
            }
        }

        private void AutoAssignSceneReferences()
        {
            if (_titleText == null && transform.Find("HeaderPanel/TitleText") is RectTransform titleTransform)
            {
                _titleText = titleTransform.GetComponent<Text>();
            }

            if (_accountText == null && transform.Find("HeaderPanel/AccountText") is RectTransform accountTransform)
            {
                _accountText = accountTransform.GetComponent<Text>();
            }

            if (_ownedCardsText == null && transform.Find("OwnedCardsPanel/Scroll View/Viewport/Content/OwnedCardsText") is RectTransform ownedCardsTransform)
            {
                _ownedCardsText = ownedCardsTransform.GetComponent<Text>();
            }

            if (_statusText == null && transform.Find("StatusText") is RectTransform statusTransform)
            {
                _statusText = statusTransform.GetComponent<Text>();
            }

            if (_backButton == null && transform.Find("HeaderPanel/BackButton") is RectTransform backButtonTransform)
            {
                _backButton = backButtonTransform.GetComponent<Button>();
            }

            if (_backButtonLabel == null && _backButton != null)
            {
                _backButtonLabel = _backButton.GetComponentInChildren<Text>(true);
            }

            if (_upgradeButton == null && (transform.Find("CardDetailModal/DetailPanel/UpgradeButton") ?? transform.Find("DetailPanel/UpgradeButton")) is RectTransform upgradeButtonTransform)
            {
                _upgradeButton = upgradeButtonTransform.GetComponent<Button>();
            }

            if (_upgradeButtonLabel == null && _upgradeButton != null)
            {
                _upgradeButtonLabel = _upgradeButton.GetComponentInChildren<Text>(true);
            }
        }

        private void ApplyStaticVisuals()
        {
            ConfigureText(_titleText, 44, FontStyle.Bold, TextAnchor.MiddleLeft);
            ConfigureText(_accountText, 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            ConfigureText(_ownedCardsText, 28, FontStyle.Normal, TextAnchor.UpperLeft);
            ConfigureText(_statusText, 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            ConfigureText(_backButtonLabel, 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            ConfigureText(_upgradeButtonLabel, 18, FontStyle.Bold, TextAnchor.MiddleCenter);

            if (_titleText != null && _collectionVisualVersion == 0)
            {
                _titleText.text = "Owned Cards";
            }

            if (_backButtonLabel != null && _collectionVisualVersion == 0)
            {
                _backButtonLabel.text = "Back To Start";
            }

            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(ReturnToStartSceneFromUi);
                _backButton.onClick.AddListener(ReturnToStartSceneFromUi);
            }

            ConfigurePageButton(_previousPageButton, _previousPageButtonLabel, "<");
            ConfigurePageButton(_nextPageButton, _nextPageButtonLabel, ">");
            ConfigureText(_pageText, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            ConfigureUpgradeButton();
            RefreshUpgradeButtonState();
            ApplyCollectionGalleryLayout();
            ApplyCardDetailModalLayout();
        }

        private static void RegisterEditorCreatedObject(GameObject gameObject)
        {
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying && gameObject != null)
            {
                Undo.RegisterCreatedObjectUndo(gameObject, "Create Owned Cards UI");
            }
#endif
        }

        private static void StretchFull(RectTransform rectTransform, float padding = 0f)
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.offsetMin = new Vector2(padding, padding);
            rectTransform.offsetMax = new Vector2(-padding, -padding);
        }

        private static void ConfigureText(Text text, int fontSize, FontStyle fontStyle, TextAnchor alignment)
        {
            if (text == null)
            {
                return;
            }

            // The authored collection layout owns typography; refresh only its data.
            var controller = text.GetComponentInParent<OwnedCardsSceneController>();
            if (controller != null && controller.CollectionVisualVersion > 0 && text.font != null)
            {
                return;
            }

            text.font = ResolveRuntimeFont();
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
        }

        private static Font ResolveRuntimeFont()
        {
            if (s_runtimeKoreanFont != null)
            {
                return s_runtimeKoreanFont;
            }

            try
            {
                s_runtimeKoreanFont = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates, 32);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Could not create runtime Korean font for owned-card scene: {ex.Message}");
                s_runtimeKoreanFont = null;
            }

            return s_runtimeKoreanFont != null
                ? s_runtimeKoreanFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // An entry resolves its artwork through CardArtworkLibrary's cache (a dictionary lookup once loaded).
        // EnsureGridArtworkLoaded loads every entry before the first page renders (CC-20261219-05).
        private readonly struct CardGridEntry
        {
            private readonly CardDefinitionAsset _asset;

            public CardGridEntry(string cardId, string displayName, CardDefinitionAsset asset)
            {
                CardId = cardId ?? string.Empty;
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? CardId : displayName;
                _asset = asset;
            }

            public string CardId { get; }

            public string DisplayName { get; }

            public Sprite Artwork => ResolveCardArtwork(CardId, _asset);
        }

        private sealed class CardGridSlot
        {
            private readonly RectTransform _root;
            public RectTransform Root => _root;
            private readonly Image _backgroundImage;
            private readonly Button _button;
            private readonly Outline _upgradeReadyOutline;
            private readonly Image _artworkImage;
            private readonly Text _fallbackNameText;
            private readonly Text _countLevelText;
            private readonly Project333.Runtime.Presentation.Draft.CardHoldPreview _hold;
            private readonly OwnedCardsSwipeHandler _swipe;
            private RectTransform _copyBar;
            private RectTransform _copyBarFill;
            private Image _copyBarFillImage;
            private RectTransform _upgradeArrow;

            public CardGridSlot(RectTransform root)
            {
                _hold = root != null
                    ? root.GetComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>() ??
                      root.gameObject.AddComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>()
                    : null;
                _swipe = root != null
                    ? root.GetComponent<OwnedCardsSwipeHandler>() ??
                      root.gameObject.AddComponent<OwnedCardsSwipeHandler>()
                    : null;
                _copyBar = root != null ? root.Find("CopyBar") as RectTransform : null;
                _copyBarFill = _copyBar != null ? _copyBar.Find("Fill") as RectTransform : null;
                _copyBarFillImage = _copyBarFill != null ? _copyBarFill.GetComponent<Image>() : null;
                _upgradeArrow = root != null ? root.Find("UpgradeReadyArrow") as RectTransform : null;
                _root = root;
                _backgroundImage = root != null ? root.GetComponent<Image>() : null;
                _button = root != null ? root.GetComponent<Button>() ?? root.gameObject.AddComponent<Button>() : null;
                _upgradeReadyOutline = root != null ? root.GetComponent<Outline>() ?? root.gameObject.AddComponent<Outline>() : null;
                _artworkImage = root != null ? root.Find("Artwork")?.GetComponent<Image>() : null;
                _fallbackNameText = root != null ? root.Find("Artwork/FallbackNameText")?.GetComponent<Text>() : null;
                _countLevelText = root != null ? root.Find("CountLevelText")?.GetComponent<Text>() : null;

                if (_upgradeReadyOutline != null)
                {
                    _upgradeReadyOutline.enabled = false;
                    _upgradeReadyOutline.useGraphicAlpha = false;
                }
            }

            public void SetEmpty(Color emptyArtworkColor)
            {
                if (_root != null)
                {
                    _root.gameObject.SetActive(true);
                }

                if (_backgroundImage != null)
                {
                    _backgroundImage.color = new Color(0f, 0f, 0f, 0f);
                    _backgroundImage.raycastTarget = false;
                }

                if (_button != null)
                {
                    _button.onClick.RemoveAllListeners();
                    _button.interactable = false;
                }

                if (_upgradeReadyOutline != null)
                {
                    _upgradeReadyOutline.enabled = false;
                }

                if (_artworkImage != null)
                {
                    CardLocalizedFaceOverlay.Clear(_artworkImage);
                    OwnedCardFaceStatOverlay.Clear(_artworkImage);
                    _artworkImage.sprite = null;
                    _artworkImage.color = new Color(emptyArtworkColor.r, emptyArtworkColor.g, emptyArtworkColor.b, 0f);
                    _artworkImage.enabled = false;
                }

                if (_fallbackNameText != null)
                {
                    _fallbackNameText.text = string.Empty;
                    _fallbackNameText.enabled = false;
                }

                if (_countLevelText != null)
                {
                    _countLevelText.text = string.Empty;
                    _countLevelText.enabled = false;
                }

                if (_copyBar != null) _copyBar.gameObject.SetActive(false);
                if (_upgradeArrow != null) _upgradeArrow.gameObject.SetActive(false);
                if (_hold != null)
                {
                    _hold.Configure(() => null, null);
                    _hold.CancelHold();
                }
                if (_swipe != null) _swipe.Configure(() => false, null, null);
            }

            // Created by the gallery layout (Layout.cs); the slot only paints it.
            public void BindCopyBar(RectTransform bar, RectTransform fill)
            {
                _copyBar = bar;
                _copyBarFill = fill;
                _copyBarFillImage = fill != null ? fill.GetComponent<Image>() : null;
            }

            public void BindUpgradeArrow(RectTransform arrow)
            {
                _upgradeArrow = arrow;
            }

            public void SetCard(
                CardGridEntry entry,
                CardDefinition cardDefinition,
                Font statFont,
                int copyCount,
                int upgradeLevel,
                GridSlotState slotState,
                bool isUpgradeReady,
                Color slotColor,
                Color emptyArtworkColor,
                Color countTextColor,
                Color upgradeReadyGlowColor,
                Vector2 upgradeReadyGlowDistance,
                bool isSelected,
                Action<string> clickHandler,
                Action<Component, string> showPreview,
                Func<bool> canSwipe,
                Action onSwipeNext,
                Action onSwipePrevious)
            {
                if (_root != null)
                {
                    _root.gameObject.SetActive(true);
                }

                if (_backgroundImage != null)
                {
                    _backgroundImage.color = isSelected
                        ? new Color(0.42f, 0.34f, 0.15f, 0.94f)
                        : slotColor;
                    _backgroundImage.raycastTarget = true;
                }

                if (_button != null)
                {
                    _button.onClick.RemoveAllListeners();
                    _button.interactable = true;
                    var selectedCardId = entry.CardId;
                    if (clickHandler != null)
                    {
                        // A completed long press or horizontal page swipe suppresses opening detail.
                        _button.onClick.AddListener(() =>
                        {
                            if ((_hold != null && _hold.SuppressClick) || (_swipe != null && _swipe.SuppressClick)) return;
                            clickHandler(selectedCardId);
                        });
                    }
                }

                if (_swipe != null)
                {
                    _swipe.Configure(canSwipe, onSwipeNext, onSwipePrevious, () => _hold?.CancelHold());
                }

                if (_upgradeReadyOutline != null)
                {
                    _upgradeReadyOutline.enabled = isUpgradeReady;
                    _upgradeReadyOutline.effectColor = upgradeReadyGlowColor;
                    _upgradeReadyOutline.effectDistance = upgradeReadyGlowDistance;
                    _upgradeReadyOutline.useGraphicAlpha = false;
                }

                if (_upgradeArrow != null)
                {
                    _upgradeArrow.gameObject.SetActive(isUpgradeReady);
                }

                var hasArtwork = entry.Artwork != null || After333Localization.IsPilotCard(entry.CardId);
                if (_artworkImage != null)
                {
                    _artworkImage.enabled = true;
                    // Unowned cards are dimmed (user 2026-12-02).
                    _artworkImage.color = !hasArtwork ? emptyArtworkColor
                        : slotState.IsOwned ? Color.white
                        : new Color(.7f, .7f, .74f, .95f); // lighter unowned dim (user 2026-12-02)
                    _artworkImage.preserveAspect = true;
                    _artworkImage.raycastTarget = false;
                    CardLocalizedFaceOverlay.Apply(_artworkImage, entry.CardId, entry.Artwork);
                    if (hasArtwork && cardDefinition != null)
                        OwnedCardFaceStatOverlay.Apply(_artworkImage, cardDefinition, upgradeLevel, statFont);
                    else
                        OwnedCardFaceStatOverlay.Clear(_artworkImage);
                }

                if (_hold != null)
                {
                    var previewCardId = entry.CardId;
                    _hold.Configure(() => showPreview != null ? previewCardId : null,
                        owner => showPreview?.Invoke(owner, previewCardId));
                }

                if (_copyBar != null)
                {
                    _copyBar.gameObject.SetActive(slotState.ShowBar);
                    if (slotState.ShowBar && _copyBarFill != null)
                    {
                        _copyBarFill.anchorMax = new Vector2(Mathf.Clamp01(slotState.BarFill), 1f);
                        _copyBarFill.gameObject.SetActive(slotState.BarFill > 0f);
                        if (_copyBarFillImage != null)
                            _copyBarFillImage.color = slotState.BarComplete ? new Color(.36f, .9f, .48f, 1f) : new Color(1f, .83f, .3f, 1f);
                    }
                }

                if (_fallbackNameText != null)
                {
                    _fallbackNameText.enabled = !hasArtwork;
                    _fallbackNameText.text = hasArtwork ? string.Empty : entry.DisplayName;
                    _fallbackNameText.color = Color.white;
                }

                if (_countLevelText != null)
                {
                    _countLevelText.enabled = true;
                    _countLevelText.supportRichText = true;
                    _countLevelText.text = string.IsNullOrWhiteSpace(slotState.Text)
                        ? $"Lv.{Mathf.Max(0, upgradeLevel)}"
                        : slotState.Text;
                    _countLevelText.color = slotState.IsOwned
                        ? countTextColor
                        : new Color(0.72f, 0.72f, 0.76f, 0.92f);
                    // Keep stars and owned/required count strictly centered like non-upgradeable cards.
                    var rt = _countLevelText.rectTransform;
                    rt.anchorMin = new Vector2(.02f, .052f);
                    rt.anchorMax = new Vector2(.98f, .162f);
                }
            }
        }
    }
}
