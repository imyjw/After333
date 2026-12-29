using System;
using System.Collections.Generic;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Ads;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.PackOpening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Shop
{
    [RequireComponent(typeof(RewardedTicketController))]
    public sealed partial class ShopSceneController : MonoBehaviour
    {
        public const int CurrentShopVisualVersion = 4;
        [SerializeField, HideInInspector] private int _shopVisualVersion;
        public int ShopVisualVersion => _shopVisualVersion;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _accountText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _purchaseTicketButton;
        [SerializeField] private Text _purchaseTicketButtonLabel;
        [SerializeField] private Text _ticketPriceText;
        [SerializeField] private Button _backButton;
        [SerializeField] private Text _backButtonLabel;
        [SerializeField] private RewardedTicketController _rewardedTicketController;
        [SerializeField] private string _accountServerUrl = Project333ServerEndpointSettings.LocalHttpUrl;
        [SerializeField] private string _startSceneName = "GameStart_VSlice";
        [SerializeField] private int _ticketPurchaseGoldCost = 3;
        // CC-20261213-02: the server economy config is the price source; the serialized value is only the fallback.
        private long TicketGoldCost => EconomyConfigState.HasServerConfig ? EconomyConfigState.TicketGoldCost : _ticketPurchaseGoldCost;
        private Text _cardPackTitleText;
        private Text _cardPackDescriptionText;
        private Text _cardPackPriceText;
        private Text _ticketTitleText;
        private Text _ticketDescriptionText;
        private Text _rewardedTitleText;
        private Text _rewardedDescriptionText;
        private bool _refreshAfterPurchaseError;
        private bool _showingLoadFailure;
        private bool _subscribedLanguageChanged;

        private CancellationTokenSource _requestCancellation;
        private bool _isBusy;
        private Button _purchaseCardPackButton;
        private Text _cardPackButtonLabel;
        private Button _openCardPacksButton;
        private Text _openCardPacksButtonLabel;
        private ShopCardPackRevealView _cardPackReveal;
        private RectTransform _revealHost;
        private string _shownPackId, _shownPackOwner, _shownPackUrl;
        private string _displayOwner, _displayToken, _displayUrl;
        private float _nextPackRestore;
        private readonly Dictionary<string, JsonCardDefinitionRecord> _cards = new Dictionary<string, JsonCardDefinitionRecord>(StringComparer.OrdinalIgnoreCase);
        private string AccountServerUrl => Project333ServerEndpointSettings.ResolveHttpUrl(_accountServerUrl);
        private bool HasPendingPurchase => PendingAccountOperation.HasPending(AccountServerUrl, "ticket_purchase");
        private string UnreadPackId => PendingCardPackPresentation.GetRequestId(AccountServerUrl, AccountSessionState.AccountId);
        private bool PackIsShowing => _cardPackReveal != null && _cardPackReveal.IsShowing;
        public bool IsInteractionLocked => IsPurchaseDialogOpen || _isBusy || PackIsShowing || PendingAccountOperation.HasAnyPending(AccountServerUrl);
        private bool RewardedAdIsActive => _rewardedTicketController != null && _rewardedTicketController.IsRewardInteractionActive;

        public enum Product { Ticket, CardPack, Stardust }

        // A quote binds the dialog to the session and unit price which the user saw.
        public readonly struct PurchaseQuote
        {
            public Product Item { get; }
            public long UnitGold { get; }
            public long Balance { get; }
            public int Maximum { get; }
            private readonly string _owner, _session, _url;

            internal PurchaseQuote(Product item, long unitGold, long balance, int cap, string url)
            {
                Item = item;
                UnitGold = unitGold;
                Balance = balance;
                Maximum = unitGold <= 0 ? 0 : (int)Math.Min(cap, Math.Max(0L, balance) / unitGold);
                _owner = AccountSessionState.AccountId;
                _session = AccountSessionState.SessionToken;
                _url = url;
            }

            public bool TryCalculate(int quantity, out long total, out long balanceAfter)
            {
                total = 0;
                balanceAfter = Balance;
                if (quantity <= 0 || quantity > Maximum) return false;
                total = checked(UnitGold * quantity);
                balanceAfter -= total;
                return true;
            }

            internal bool IsCurrent(PurchaseQuote current) =>
                _owner == current._owner && _session == current._session && _url == current._url &&
                Balance == current.Balance && UnitGold == current.UnitGold;
        }

        public PurchaseQuote GetPurchaseQuote(Product item)
        {
            var unitGold = item switch
            {
                Product.Ticket => TicketGoldCost,
                Product.CardPack => EconomyConfigState.CardPackGoldCost,
                Product.Stardust => StardustPurchaseGoldCost,
                _ => throw new ArgumentOutOfRangeException(nameof(item))
            };
            // Older servers ignore PackCount. Do not offer batches without a capability response.
            var cap = item == Product.CardPack ? _maxPackCount : 100;
            return new PurchaseQuote(item, unitGold, AccountSessionState.ResourceGold, cap, AccountServerUrl);
        }

        public bool TryPurchase(PurchaseQuote quote, int quantity)
        {
            if (IsTutorialShopMode || !isActiveAndEnabled || !AccountSessionState.IsAuthenticated ||
                IsInteractionLocked || RewardedAdIsActive || !quote.TryCalculate(quantity, out _, out _)) return false;
            var current = GetPurchaseQuote(quote.Item);
            if (!quote.IsCurrent(current) || quantity > current.Maximum) return false;
            switch (quote.Item)
            {
                case Product.Ticket: PurchaseTickets(quantity); break;
                case Product.CardPack:
                    if (!string.IsNullOrEmpty(UnreadPackId)) return false;
                    PurchasePacks(quantity);
                    break;
                case Product.Stardust: PurchaseStardust(quantity); break;
                default: return false;
            }
            return true; // Accepted for submission. Only the server receipt confirms success.
        }

        public int? RemainingDailyRewards { get; private set; }
        public int DailyRewardLimit { get; private set; }
        private double _nextQuotaRefresh = double.PositiveInfinity;
        private int _maxPackCount = 1;

        private void ResetShopStatus()
        {
            RemainingDailyRewards = null;
            DailyRewardLimit = 0;
            _maxPackCount = 1;
            _nextQuotaRefresh = double.PositiveInfinity;
        }

        private void ApplyShopStatus(ShopStatusDto status)
        {
            if (status == null)
            {
                ResetShopStatus();
                return;
            }
            _maxPackCount = status.PackLimit > 0 ? Mathf.Clamp(status.PackLimit, 1, 100) : 1;
            if (status.Limit > 0 && status.ResetSeconds > 0)
            {
                DailyRewardLimit = status.Limit;
                RemainingDailyRewards = Mathf.Clamp(status.Remaining, 0, DailyRewardLimit);
                _nextQuotaRefresh = Time.realtimeSinceStartupAsDouble + status.ResetSeconds;
            }
            else
            {
                RemainingDailyRewards = null;
                DailyRewardLimit = 0;
                _nextQuotaRefresh = double.PositiveInfinity;
            }
        }

        internal void ApplyAdRemaining(int remaining)
        {
            if (DailyRewardLimit > 0) RemainingDailyRewards = Mathf.Clamp(remaining, 0, DailyRewardLimit);
        }

        private bool _pausedInShop;

        private void OnApplicationPause(bool paused)
        {
            if (IsTutorialShopMode) return;
            // Unity also calls this with false at startup. Only queue a real resume.
            if (!paused && _pausedInShop) _nextQuotaRefresh = 0;
            _pausedInShop = paused;
        }

        private void RefreshExpiredQuota()
        {
            if (_pausedInShop || Time.realtimeSinceStartupAsDouble < _nextQuotaRefresh || IsInteractionLocked ||
                RewardedAdIsActive || !AccountSessionState.IsAuthenticated ||
                PendingRewardedAd.IsBlocking(AccountServerUrl, AccountSessionState.AccountId)) return;
            // Midnight or app resume. Retry on transient failures without granting locally.
            _nextQuotaRefresh = Time.realtimeSinceStartupAsDouble + 30;
            _rewardedTicketController?.ClearDailyLimitNotice();
            RefreshAccountFromServerAsync(keepStatus: true);
        }

        private void Awake()
        {
            EnsureShopProducts();
            LoadCardDisplayData();
            BindButtons();
            SubscribeLanguageChanged();
            RefreshUi();
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            if (TryInitializeTutorialShop()) return;
            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Register(this);
            AccountOperationRecovery.Resolved += OnOperationResolved;
            if (!AccountSessionState.IsAuthenticated) { ReturnToStartSceneFromUi(); return; }
            _pausedInShop = false;
            ResetShopStatus();
            CaptureDisplayContext();
            EnsureShopProducts();
            BindButtons();
            RefreshAccountFromServerAsync();
        }

        private void OnDisable()
        {
            HideOrder();
            UnsubscribeLanguageChanged();
            Project333.Runtime.Presentation.Online.BattleAutoReturnCoordinator.Unregister(this);
            AccountOperationRecovery.Resolved -= OnOperationResolved;
            CancelRequest();
            HideCardPack();
            ResetShopAnimations(clearHistory: true);
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
            CancelRequest();
            CleanupShopAnimations();
            if (_revealHost != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_revealHost.gameObject);
                else DestroyImmediate(_revealHost.gameObject);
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
            if (this == null)
            {
                UnsubscribeLanguageChanged();
                return;
            }

            if (_statusText != null)
                _statusText.text = After333Localization.Relocalize(_statusText.text, "shop.", "error.", "start.");
            RefreshUi();
        }

        private void Update()
        {
            if (IsTutorialShopMode) return;
            if (_displayOwner != AccountSessionState.AccountId || _displayToken != AccountSessionState.SessionToken || _displayUrl != AccountServerUrl)
            {
                CancelRequest();
                HideCardPack();
                HideOrder();
                ResetShopAnimations(clearHistory: true);
                ResetShopStatus();
                CaptureDisplayContext();
                if (AccountSessionState.IsAuthenticated) RefreshAccountFromServerAsync();
                else RefreshUi();
            }
            StepShopAnimations(Time.unscaledDeltaTime);
            RefreshExpiredQuota();
            if (!_isBusy && !PackIsShowing && Time.unscaledTime >= _nextPackRestore)
            {
                _nextPackRestore = Time.unscaledTime + 5f;
                if (!string.IsNullOrEmpty(UnreadPackId)) RestoreCardPackAsync();
            }
        }

        public void PurchaseTicketFromUi() => OpenOrder(Product.Ticket);

        private async void PurchaseTickets(int quantity)
        {
            if (IsTutorialShopMode) return;
            if (IsInteractionLocked || RewardedAdIsActive) return;
            if (!AccountSessionState.IsAuthenticated) { ReturnToStartSceneFromUi(); return; }
            if (AccountSessionState.ResourceGold < checked(TicketGoldCost * quantity))
            {
                SetStatus(After333Localization.Tf("shop.ticket_no_gold", TicketGoldCost));
                RefreshUi(); return;
            }
            var request = BeginRequest();
            var owner = AccountSessionState.AccountId; var token = AccountSessionState.SessionToken; var url = AccountServerUrl;
            SetStatus(After333Localization.T("shop.ticket_buying")); RefreshUi();
            string confirmedRequestId = null;
            var confirmedTicketCount = 0;
            try
            {
                var response = await new ServerRunClient(url).PurchaseTicketAsync(token, TicketGoldCost, request.Token, quantity);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                AccountSessionState.ApplyPurchaseTicketResponse(response);
                var goldCost = response.ResolvedResourceGoldCost > 0 ? response.ResolvedResourceGoldCost : TicketGoldCost;
                var ticketCount = response.ResolvedTicketCount > 0 ? response.ResolvedTicketCount : 1;
                SetStatus(After333Localization.Tf("shop.ticket_bought", goldCost, ticketCount));
                confirmedRequestId = response.ResolvedRequestId;
                confirmedTicketCount = response.ResolvedTicketCount;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (IsCurrentRequest(request, owner, token, url)) SetStatus(HasPendingPurchase ? string.Empty : ex.Message);
                _refreshAfterPurchaseError = true;
            }
            finally
            {
                EndRequest(request);
                if (confirmedTicketCount > 0)
                    TryPlayShopRewardGrantAnimation(ShopRewardGrantKind.Ticket, confirmedRequestId, confirmedTicketCount, owner, token, url);
                RefreshPricesAfterPurchaseError();
            }
        }

        public void PurchaseCardPackFromUi() => OpenOrder(Product.CardPack);

        private async void PurchasePacks(int quantity)
        {
            if (IsTutorialShopMode) { HandleTutorialCardPackPurchase(); return; }
            // The next pack cannot overwrite an unread receipt or an uncertain economic operation.
            if (IsInteractionLocked || RewardedAdIsActive || !string.IsNullOrEmpty(UnreadPackId)) return;
            if (!AccountSessionState.IsAuthenticated) { ReturnToStartSceneFromUi(); return; }
            if (AccountSessionState.ResourceGold < checked(EconomyConfigState.CardPackGoldCost * quantity))
            {
                SetStatus(After333Localization.Tf("shop.pack_no_gold", EconomyConfigState.CardPackGoldCost)); RefreshUi(); return;
            }
            var request = BeginRequest();
            var owner = AccountSessionState.AccountId; var token = AccountSessionState.SessionToken; var url = AccountServerUrl;
            SetStatus(After333Localization.T("shop.pack_buying")); RefreshUi();
            string confirmedRequestId = null;
            var confirmedPackCount = 0;
            try
            {
                var receipt = await new ServerShopClient(url).PurchaseCardPackAsync(token, request.Token, quantity);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                if (receipt.IsInventoryPurchase)
                {
                    var added = receipt.ResolvedPackCount > 0 ? receipt.ResolvedPackCount : 1;
                    var owned = AccountSessionState.GetUnopenedPackCount(CardPackVisualCatalog.GeneralPackId);
                    SetStatus(After333Localization.Tf("shop.pack_bought_inventory", added, owned));
                    confirmedRequestId = receipt.ResolvedRequestId;
                    confirmedPackCount = receipt.ResolvedPackCount;
                }
                else
                {
                    ShowPaidCardPack(receipt, owner, url);
                    var spareNote = After333Localization.FormatSurplusConversionNote(
                        CardCopyConversionDto.TotalCopies(receipt.ResolvedSurplusConversions),
                        receipt.ResolvedSurplusGold);
                    SetStatus(string.IsNullOrEmpty(spareNote)
                        ? After333Localization.Tf("shop.pack_added_cards", receipt.ResolvedCardIds.Count)
                        : After333Localization.Tf("shop.pack_opened_surplus", receipt.ResolvedCardIds.Count, spareNote));
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (IsCurrentRequest(request, owner, token, url))
                    SetStatus(PendingAccountOperation.HasPending(url, ServerShopClient.OperationType) ? string.Empty : ex.Message);
                _refreshAfterPurchaseError = true;
            }
            finally
            {
                EndRequest(request);
                if (confirmedPackCount > 0)
                    TryPlayShopRewardGrantAnimation(ShopRewardGrantKind.GeneralPack, confirmedRequestId, confirmedPackCount, owner, token, url);
                RefreshPricesAfterPurchaseError();
            }
        }

        public void OpenCardPackOpeningFromUi()
        {
            if (IsTutorialShopMode) return;
            if (IsInteractionLocked || RewardedAdIsActive || !AccountSessionState.IsAuthenticated) return;
            var sceneName = CardPackOpeningNavigation.SceneName;
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SetStatus(After333Localization.T("start.scene_missing_card_packs"));
                RefreshUi();
                return;
            }
            CardPackOpeningNavigation.PrepareEntry("Shop_VSlice", CardPackVisualCatalog.GeneralPackId);
            SceneManager.LoadScene(sceneName);
        }

        public void ReturnToStartSceneFromUi()
        {
            if (IsTutorialShopMode) return;
            if (IsPurchaseDialogOpen) { ClosePurchaseDialog(); return; }
            if (PackIsShowing) return;
            SceneManager.LoadScene(string.IsNullOrWhiteSpace(_startSceneName) ? "GameStart_VSlice" : _startSceneName);
        }

        private void RefreshAccountFromServerAsync() => RefreshAccountFromServerAsync(keepStatus: false);

        // keepStatus: reload prices after a refused purchase without hiding the refusal message.
        private async void RefreshAccountFromServerAsync(bool keepStatus)
        {
            if (IsTutorialShopMode) return;
            if (_isBusy || !AccountSessionState.IsAuthenticated) return;
            var request = BeginRequest();
            var owner = AccountSessionState.AccountId; var token = AccountSessionState.SessionToken; var url = AccountServerUrl;
            if (!keepStatus) SetStatus(After333Localization.T("shop.loading"));
            RefreshUi();
            try
            {
                var response = await new GuestAuthClient(url).GetMeAsync(token, request.Token, includeShop: true);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                if (response?.ResolvedAccount == null || !string.Equals(response.ResolvedAccount.ResolvedId, owner, StringComparison.OrdinalIgnoreCase) ||
                    response.ResolvedWallet == null || response.ResolvedCollectionSummary == null)
                    throw new InvalidOperationException(After333Localization.T("shop.verify_account_failed"));
                AccountSessionState.ApplyMeResponse(response);
                ApplyShopStatus(response.ResolvedShopStatus);
                if (!keepStatus || _showingLoadFailure) SetStatus(string.Empty);
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                if (IsCurrentRequest(request, owner, token, url))
                {
                    if (!keepStatus)
                    {
                        SetStatus(After333Localization.T("shop.load_failed"));
                        _showingLoadFailure = true;
                    }
                    if (!RemainingDailyRewards.HasValue)
                        _nextQuotaRefresh = Time.realtimeSinceStartupAsDouble + 30;
                }
            }
            finally { EndRequest(request); RefreshUi(); }
        }

        private async void RestoreCardPackAsync()
        {
            if (IsTutorialShopMode) return;
            _nextPackRestore = Time.unscaledTime + 5f;
            if (IsPurchaseDialogOpen || _isBusy || PackIsShowing || RewardedAdIsActive || !AccountSessionState.IsAuthenticated || PendingAccountOperation.HasPending(AccountServerUrl, ServerShopClient.OperationType)) return;
            var id = UnreadPackId;
            if (string.IsNullOrEmpty(id)) return;
            var request = BeginRequest();
            var owner = AccountSessionState.AccountId; var token = AccountSessionState.SessionToken; var url = AccountServerUrl;
            RefreshUi();
            try
            {
                // Read-only receipt lookup. Recovery never resends the purchase or rerolls the cards.
                var receipt = await new ServerShopClient(url).GetCardPackPurchaseAsync(token, id, request.Token);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                if (receipt.IsInventoryPurchase)
                {
                    PendingCardPackPresentation.Clear(url, owner, id);
                    SetStatus(After333Localization.T("shop.pack_restored_inventory"));
                }
                else
                {
                    ShowPaidCardPack(receipt, owner, url);
                    SetStatus(After333Localization.Tf("shop.pack_prev_granted", receipt.ResolvedCardIds.Count));
                }
            }
            catch (CardPackReceiptException ex)
            {
                if (!IsCurrentRequest(request, owner, token, url)) return;
                if (ex.Code == "card_pack_purchase_not_found" || ex.Code == "operation_cancelled")
                    PendingCardPackPresentation.Clear(url, owner, id);
                else SetStatus(ex.Message);
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                if (IsCurrentRequest(request, owner, token, url)) SetStatus(After333Localization.T("shop.pack_checking_receipt"));
            }
            finally { EndRequest(request); }
        }

        private void ShowPaidCardPack(CardPackPurchaseResponse receipt, string owner, string url)
        {
            EnsureCardPackReveal();
            if (_cardPackReveal == null) throw new InvalidOperationException("카드팩을 표시할 화면을 찾지 못했습니다.");
            // Show the receipt's own cards: earlier purchases had 10, new ones have 5.
            var items = new ShopCardPackRevealItem[receipt.ResolvedCardIds.Count];
            for (var i = 0; i < items.Length; i++)
            {
                var id = receipt.ResolvedCardIds[i];
                _cards.TryGetValue(id, out var card);
                CardArtworkLibrary.TryGetArtwork(id, out var artwork);
                items[i] = new ShopCardPackRevealItem(id, After333Localization.ResolveUiCardName(id, card?.DisplayName), card?.Rarity ?? CardRarity.Common, artwork);
            }
            _shownPackId = receipt.ResolvedRequestId; _shownPackOwner = owner; _shownPackUrl = url;
            _revealHost.gameObject.SetActive(true);
            _cardPackReveal.ShowPack(
                items,
                After333Localization.FormatSurplusConversionNote(
                    CardCopyConversionDto.TotalCopies(receipt.ResolvedSurplusConversions),
                    receipt.ResolvedSurplusGold));
        }

        private void DismissCardPack()
        {
            if (_shownPackOwner == AccountSessionState.AccountId && _shownPackUrl == AccountServerUrl)
                PendingCardPackPresentation.Clear(_shownPackUrl, _shownPackOwner, _shownPackId);
            HideCardPack();
            SetStatus(After333Localization.T("shop.pack_check_owned"));
            RefreshUi();
        }

        private void HideCardPack()
        {
            if (_cardPackReveal != null) _cardPackReveal.Hide();
            if (_revealHost != null) _revealHost.gameObject.SetActive(false);
            _shownPackId = _shownPackOwner = _shownPackUrl = null;
        }

        private void EnsureCardPackReveal()
        {
            if (_cardPackReveal != null) return;
            var canvas = GetComponentInParent<Canvas>();
            var parent = canvas != null ? canvas.rootCanvas.transform as RectTransform : transform as RectTransform;
            if (parent == null) return;
            _revealHost = Rect("CardPackOverlay", parent, Vector2.zero, Vector2.one);
            var overlayCanvas = _revealHost.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true; overlayCanvas.sortingOrder = 31000;
            _revealHost.gameObject.AddComponent<GraphicRaycaster>();
            _cardPackReveal = ShopCardPackRevealView.Create(_revealHost, DismissCardPack);
            _revealHost.gameObject.SetActive(false);
        }

        private void LoadCardDisplayData()
        {
            var json = Resources.Load<TextAsset>("Project333/Data/cards");
            if (json == null) return;
            foreach (var card in JsonCardDefinitionDatabase.FromJson(json.text).Cards)
                if (card != null && !string.IsNullOrWhiteSpace(card.Id)) _cards[card.Id] = card;
        }

        private void OnOperationResolved(string operation, string card, bool completed, MeResponse me)
        {
            if (operation == "ticket_purchase") SetStatus(After333Localization.T(completed ? "shop.op_ticket_done" : "shop.op_ticket_cancel"));
            else if (operation == StardustPurchaseOperation) SetStatus(After333Localization.T(completed ? "shop.op_stardust_done" : "shop.op_stardust_cancel"));
            else if (operation == ServerShopClient.OperationType)
            {
                SetStatus(After333Localization.T(completed ? "shop.op_pack_done" : "shop.op_pack_cancel"));
                _nextPackRestore = 0;
            }
            RefreshUi();
        }

        private void BindButtons()
        {
            if (_purchaseTicketButton != null)
            {
                _purchaseTicketButton.onClick.RemoveListener(PurchaseTicketFromUi);
                _purchaseTicketButton.onClick.AddListener(PurchaseTicketFromUi);
                ConfigureProductPurchaseButtonSound(_purchaseTicketButton);
            }
            if (_purchaseCardPackButton != null)
            {
                _purchaseCardPackButton.onClick.RemoveListener(PurchaseCardPackFromUi);
                _purchaseCardPackButton.onClick.AddListener(PurchaseCardPackFromUi);
                ConfigureProductPurchaseButtonSound(_purchaseCardPackButton);
            }
            if (_openCardPacksButton != null) { _openCardPacksButton.onClick.RemoveListener(OpenCardPackOpeningFromUi); _openCardPacksButton.onClick.AddListener(OpenCardPackOpeningFromUi); }
            BindStardustButton();
            ConfigureProductPurchaseButtonSound(_purchaseStardustButton);
            if (_backButton != null) { _backButton.onClick.RemoveListener(ReturnToStartSceneFromUi); _backButton.onClick.AddListener(ReturnToStartSceneFromUi); }
        }

        private static void ConfigureProductPurchaseButtonSound(Button button)
        {
            if (button == null) return;
            var goldSounds = button.GetComponents<GoldSound>();
            for (var i = 0; i < goldSounds.Length; i++)
            {
                if (goldSounds[i] == null) continue;
                goldSounds[i].enabled = false;
                if (UnityEngine.Application.isPlaying) Destroy(goldSounds[i]);
                else DestroyImmediate(goldSounds[i]);
            }
            if (button.GetComponent<ButtonTouchSound>() == null)
                button.gameObject.AddComponent<ButtonTouchSound>();
        }

        private void RefreshUi()
        {
            SubscribeLanguageChanged();
            RefreshLocalizedProductLabels();
            if (IsTutorialShopMode) { RefreshTutorialShopUi(); return; }
            RenderOrder();
            if (_accountText != null)
            {
                var wallet = AccountWalletView.ShowSession(_accountText, showStardust: true);
                wallet?.ShowGeneralPacks(CardPackArtworkImage?.sprite, AccountSessionState.GetUnopenedPackCount(CardPackVisualCatalog.GeneralPackId));
            }
            var canBuy = !IsInteractionLocked && !RewardedAdIsActive && AccountSessionState.IsAuthenticated;
            if (_purchaseTicketButton != null) _purchaseTicketButton.interactable = canBuy && AccountSessionState.ResourceGold >= TicketGoldCost;
            if (_purchaseTicketButtonLabel != null) _purchaseTicketButtonLabel.text = After333Localization.T("shop.buy_ticket");
            SyncButtonLabelColor(_purchaseTicketButton, _purchaseTicketButtonLabel);
            SetNumericPriceText(_ticketPriceText, TicketGoldCost);
            if (_purchaseCardPackButton != null) _purchaseCardPackButton.interactable = canBuy && string.IsNullOrEmpty(UnreadPackId) && AccountSessionState.ResourceGold >= EconomyConfigState.CardPackGoldCost;
            if (_cardPackButtonLabel != null) _cardPackButtonLabel.text = After333Localization.T("shop.buy_pack");
            SyncButtonLabelColor(_purchaseCardPackButton, _cardPackButtonLabel);
            if (_cardPackDescriptionText != null) _cardPackDescriptionText.text = CardPackDescription();
            SetNumericPriceText(_cardPackPriceText, EconomyConfigState.CardPackGoldCost);
            RefreshStardustProductUi(canBuy);
            if (_openCardPacksButton != null)
            {
                _openCardPacksButton.gameObject.SetActive(AccountSessionState.IsAuthenticated);
                _openCardPacksButton.interactable = canBuy;
                if (_openCardPacksButtonLabel != null)
                {
                    var owned = AccountSessionState.TotalUnopenedPackCount;
                    var nextLabel = After333Localization.T("shop.open_packs");
                    if (_openCardPacksButtonLabel.text != nextLabel)
                    {
                        _openCardPacksButtonLabel.text = nextLabel;
                        if (_openCardPacksButton.transform is RectTransform openBtnRect)
                            LayoutRebuilder.MarkLayoutForRebuild(openBtnRect);
                    }
                    RefreshPackBadge(owned);
                }
                SyncOpenCardPacksButtonVisualState();
                if (_accountText != null && _accountText.TryGetComponent<AccountWalletHeaderLayout>(out var headerLayout))
                {
                    headerLayout.SetExtraRightButton(_openCardPacksButton.GetComponent<RectTransform>(), 600f);
                }
            }
            if (_backButton != null) _backButton.interactable = !_isBusy && !PackIsShowing;
            if (_backButtonLabel != null && _shopVisualVersion == 0) _backButtonLabel.text = After333Localization.T("shop.back_to_start");
            _rewardedTicketController?.RefreshUi();
            PositionStatusBarForCurrentMode();
            SyncStatusBarVisibility();
        }

        private void RefreshLocalizedProductLabels()
        {
            if (_titleText != null && (_shopVisualVersion == 0 || After333Localization.IsEnglish || _titleText.text == "상점" || _titleText.text == "Shop"))
                _titleText.text = After333Localization.T("shop.title");
            if (_ticketTitleText != null) _ticketTitleText.text = After333Localization.T("shop.product_ticket_title");
            if (_ticketDescriptionText != null) _ticketDescriptionText.text = After333Localization.T("shop.product_ticket_desc");
            if (_cardPackTitleText != null) _cardPackTitleText.text = After333Localization.T("shop.product_pack_title");
            RefreshCardPackOddsUi();
            if (_stardustTitleText != null) _stardustTitleText.text = After333Localization.T("shop.product_stardust_title");
            if (_stardustDescriptionText != null) _stardustDescriptionText.text = After333Localization.T("shop.product_stardust_desc");
            if (_rewardedTitleText != null) _rewardedTitleText.text = After333Localization.T("shop.product_ad_title");
            if (_rewardedDescriptionText != null) _rewardedDescriptionText.text = After333Localization.T("shop.product_ad_desc_server");
            RefreshRewardedRemainingUi();
            ClearLegacyIdleStatusText();
            SyncStatusBarVisibility();
        }

        public void RefreshUiFromExternalState() => RefreshUi();

        private static string CardPackDescription() => CardPackDescription(EconomyConfigState.CardPackCardCount);

        private static string CardPackDescription(int cardCount) =>
            After333Localization.Tf("shop.product_pack_desc", cardCount);

        // A refused purchase (for example a changed price) reloads the server prices so the shop shows them.
        private void RefreshPricesAfterPurchaseError()
        {
            if (!_refreshAfterPurchaseError) return;
            _refreshAfterPurchaseError = false;
            // Any uncertain purchase (ticket, card pack, Stardust) is left to the automatic recovery first.
            if (AccountSessionState.IsAuthenticated && !PendingAccountOperation.HasAnyPending(AccountServerUrl)) RefreshAccountFromServerAsync(keepStatus: true);
        }

        // Editor preparation builds presentation only. Do not call Awake/OnEnable:
        // those paths also restore purchases, initialize ads and contact the server.
        [ContextMenu("Prepare Editable Shop Products")]
        public void EnsureEditableHierarchy() => EnsureShopProducts();

        private void EnsureShopProducts()
        {
            var root = transform as RectTransform;
            if (root == null) return;
            var hasAuthoredProducts = _shopVisualVersion >= CurrentShopVisualVersion &&
                root.Find("TicketProductPanel") != null &&
                root.Find("CardPackProductPanel/PurchaseCardPackButton") != null &&
                root.Find("StardustProductPanel/PurchaseStardustButton") != null &&
                root.Find("RewardedTicketProductPanel") != null;
            var rewardedPanel = EnsureRewardedProductPanel();
            _rewardedTicketController ??= GetComponent<RewardedTicketController>();
            if (_rewardedTicketController == null) _rewardedTicketController = gameObject.AddComponent<RewardedTicketController>();
            _rewardedTicketController.EnsureEditableHierarchy();
            _rewardedTicketController.ConfigureShopUi(rewardedPanel);
            var cardPackPanel = EnsureCardPackProductPanel(root);
            EnsureStardustProductPanel(root, out var stardustPanel);
            EnsureOpenCardPacksButton();
            var ticketPanel = root.Find("TicketProductPanel") as RectTransform;
            // Rebind existing controls, but retain the scene's Inspector-authored
            // positions, fonts, artwork and attached button components in Play.
            if (hasAuthoredProducts)
            {
                BindV4VisualReferences(root, ticketPanel, cardPackPanel, stardustPanel, rewardedPanel);
                ClearLegacyIdleStatusText();
                SyncStatusBarVisibility();
                return;
            }
            ApplyV4ShopPresentation(root, ticketPanel, cardPackPanel, stardustPanel, rewardedPanel);
        }

        private RectTransform EnsureCardPackProductPanel(RectTransform root)
        {
            if (root.Find("CardPackProductPanel") is RectTransform existing)
            {
                _cardPackTitleText = existing.Find("CardPackTitle")?.GetComponent<Text>();
                _purchaseCardPackButton = existing.Find("PurchaseCardPackButton")?.GetComponent<Button>();
                _cardPackButtonLabel = _purchaseCardPackButton?.GetComponentInChildren<Text>(true);
                _cardPackDescriptionText = existing.Find("CardPackDescription")?.GetComponent<Text>();
                _cardPackPriceText = FindPriceText(existing, "CardPackPrice");
                return existing;
            }
            var panel = Rect("CardPackProductPanel", root, Vector2.zero, Vector2.one);
            ApplyFlatPanelStyle(panel);
            _cardPackTitleText = ProductText("CardPackTitle", panel, After333Localization.T("shop.product_pack_title"), 34, new Vector2(.06f, .855f), new Vector2(.94f, .955f), ShopTitleColor);
            var art = Rect("CardPackArtwork", panel, new Vector2(.14f, .515f), new Vector2(.86f, .815f)).gameObject.AddComponent<Image>();
            art.sprite = LoadShopSprite(CardPackProductArtResourcePath);
            art.preserveAspect = true; art.raycastTarget = false;
            _cardPackDescriptionText = ProductText("CardPackDescription", panel, CardPackDescription(), 21, new Vector2(.05f, .415f), new Vector2(.95f, .495f), ShopBodyColor);
            _cardPackPriceText = EnsurePriceRow(panel, "CardPackPrice", null, EconomyConfigState.CardPackGoldCost);
            var buttonRect = Rect("PurchaseCardPackButton", panel, new Vector2(.09f, .085f), new Vector2(.91f, .195f));
            buttonRect.gameObject.AddComponent<Image>();
            _purchaseCardPackButton = buttonRect.gameObject.AddComponent<Button>();
            _cardPackButtonLabel = ProductText("Label", buttonRect, After333Localization.T("shop.buy_pack"), 25, Vector2.zero, Vector2.one, ShopButtonLabelEnabledColor);
            ApplyFlatButtonStyle(_purchaseCardPackButton, ShopPaidButtonNormalColor, ShopPaidButtonHighlightedColor, ShopPaidButtonPressedColor);
            return panel;
        }

        private void EnsureOpenCardPacksButton()
        {
            if (_backButton == null || _backButton.transform.parent == null) return;
            var parent = _backButton.transform.parent as RectTransform;
            if (parent == null) return;
            if (_openCardPacksButton == null && parent.Find("OpenCardPacksButton") is Transform existing)
                _openCardPacksButton = existing.GetComponent<Button>();
            if (_openCardPacksButton == null)
            {
                var clone = Instantiate(_backButton.gameObject, parent, false);
                clone.name = "OpenCardPacksButton";
                var inheritedBackPresenter = clone.GetComponent<CommonBackButtonPresenter>();
                if (inheritedBackPresenter != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(inheritedBackPresenter);
                    else DestroyImmediate(inheritedBackPresenter);
                }
                for (var i = 0; i < clone.transform.childCount; i++)
                    clone.transform.GetChild(i).gameObject.SetActive(true);
                _openCardPacksButton = clone.GetComponent<Button>();
                _openCardPacksButton.onClick = new Button.ButtonClickedEvent();
                ApplyFlatButtonStyle(_openCardPacksButton, ShopHeaderButtonNormalColor,
                    ShopHeaderButtonHighlightedColor, ShopHeaderButtonPressedColor);
            }

            // Place OpenCardPacksButton cleanly on the right side of the header (next to GearButton at -24..-110)
            // now that BackButton sits at the unified top-left slot.
            var packBtnRect = _openCardPacksButton.GetComponent<RectTransform>();
            if (packBtnRect != null)
            {
                packBtnRect.anchorMin = new Vector2(1f, 0.5f);
                packBtnRect.anchorMax = new Vector2(1f, 0.5f);
                packBtnRect.pivot = new Vector2(1f, 0.5f);
                packBtnRect.sizeDelta = new Vector2(196f, 65f);
                packBtnRect.anchoredPosition = new Vector2(-130f, 0f);
            }

            // Unified top-left 3-D Back button (AG-20261214-04) + shift Shop title right of it.
            CommonBackButtonPresenter.Apply(_backButton, parent);
            CommonBackButtonPresenter.ShiftHeaderTitleRightOfBackButton(_titleText, 0.30f);

            if (_accountText != null && packBtnRect != null && _accountText.transform.parent == parent)
            {
                if (_accountText.TryGetComponent<AccountWalletHeaderLayout>(out var headerLayout))
                {
                    // AccountWalletHeaderLayout updates AccountText every frame;
                    // register OpenCardPacksButton as an extra right obstacle so the wallet stays cleanly to its left.
                    headerLayout.SetExtraRightButton(packBtnRect, 600f);
                }
                else
                {
                    // Fallback when a synthetic scene has no AccountWalletHeaderLayout component.
                    var accountRect = _accountText.rectTransform;
                    accountRect.anchorMin = new Vector2(1f, 0.5f);
                    accountRect.anchorMax = new Vector2(1f, 0.5f);
                    accountRect.pivot = new Vector2(1f, 0.5f);
                    accountRect.sizeDelta = new Vector2(Mathf.Max(600f, accountRect.sizeDelta.x), accountRect.sizeDelta.y);
                    accountRect.anchoredPosition = new Vector2(
                        packBtnRect.anchoredPosition.x - packBtnRect.sizeDelta.x - 24f,
                        packBtnRect.anchoredPosition.y);
                }
            }
            _openCardPacksButtonLabel = FindOpenCardPacksLabel();
            if (_openCardPacksButtonLabel != null)
            {
                _openCardPacksButtonLabel.text = After333Localization.T("shop.open_packs");
                _openCardPacksButtonLabel.supportRichText = false;
            }
            StyleOpenCardPacksButton();
        }

        private static void SetProductRegion(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private RectTransform EnsureRewardedProductPanel()
        {
            var root = transform as RectTransform;
            if (root == null) return null;
            if (root.Find("RewardedTicketProductPanel") is RectTransform existing) return existing;
            var panel = Rect("RewardedTicketProductPanel", root, new Vector2(.52f, .18f), new Vector2(.93f, .7f));
            NoticeTheme.Panel(panel.gameObject.AddComponent<Image>(), false);
            ProductText("RewardedProductTitleText", panel, After333Localization.T("shop.product_ad_title"), 42, new Vector2(.08f, .72f), new Vector2(.92f, .94f), new Color(1f, .9f, .56f));
            ProductText("RewardedProductDescriptionText", panel, After333Localization.T("shop.product_ad_desc"), 28, new Vector2(.08f, .5f), new Vector2(.92f, .7f), Color.white);
            return panel;
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Text ProductText(string name, RectTransform parent, string value, int size, Vector2 min, Vector2 max, Color color)
        {
            var text = Rect(name, parent, min, max).gameObject.AddComponent<Text>();
            text.font = NoticeTheme.Font ?? (_titleText != null && _titleText.font != null ? _titleText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            NoticeTheme.Text(text, size); text.text = value; text.color = color; text.supportRichText = false;
            return text;
        }

        private void SetStatus(string status)
        {
            _showingLoadFailure = false;
            if (_statusText != null) _statusText.text = status ?? string.Empty;
            SyncStatusBarVisibility();
        }
        private void CaptureDisplayContext()
        {
            _displayOwner = AccountSessionState.AccountId; _displayToken = AccountSessionState.SessionToken; _displayUrl = AccountServerUrl;
            _nextPackRestore = 0;
        }
        private CancellationTokenSource BeginRequest()
        {
            CancelRequest(); _requestCancellation = new CancellationTokenSource(); _isBusy = true;
            return _requestCancellation;
        }
        private bool IsCurrentRequest(CancellationTokenSource request, string owner, string token, string url) =>
            this != null && isActiveAndEnabled && ReferenceEquals(_requestCancellation, request) &&
            !request.IsCancellationRequested && AccountSessionState.IsAuthenticated &&
            AccountSessionState.AccountId == owner && AccountSessionState.SessionToken == token && AccountServerUrl == url;
        private void EndRequest(CancellationTokenSource request)
        {
            if (!ReferenceEquals(_requestCancellation, request)) return;
            _requestCancellation = null; request.Dispose(); _isBusy = false;
            if (this != null && isActiveAndEnabled) RefreshUi();
        }
        private void CancelRequest()
        {
            var previous = _requestCancellation; _requestCancellation = null; _isBusy = false;
            if (previous == null) return;
            previous.Cancel(); previous.Dispose();
        }
    }
}
