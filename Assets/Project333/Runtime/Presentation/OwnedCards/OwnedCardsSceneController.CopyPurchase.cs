using System;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // CC-20261213-03 (docs/economy_design.md §5): buy copies of the selected card for account gold, by rarity, never
    // beyond what that card still needs for Lv.3. The server decides the price, the limit and the result; this
    // only shows the server's price (economy config) and sends the price it showed.
    public sealed partial class OwnedCardsSceneController
    {
        private Button _copyPurchaseButton;
        private Text _copyPurchaseButtonLabel;
        private RectTransform _copyPurchasePopup;
        private Text _copyPurchaseTitleText;
        private Text _copyPurchaseInfoText;
        private Text _copyPurchaseQuantityText;
        private Text _copyPurchaseTotalText;
        private Text _copyPurchaseMaxLabel;
        private Text _copyPurchaseConfirmLabel;
        private Text _copyPurchaseCancelLabel;
        private Button _copyPurchaseConfirmButton;
        private int _copyPurchaseQuantity = 1;
        private bool _isPurchasingCopies;
        private CancellationTokenSource _copyPurchaseCancellation;

        public bool IsCopyPurchasePopupOpen => _copyPurchasePopup != null && _copyPurchasePopup.gameObject.activeSelf;
        public int CopyPurchaseQuantity => _copyPurchaseQuantity;

        private void EnsureCopyPurchaseUi(RectTransform panel)
        {
            if (panel == null) return;
            var button = GalleryRect(panel, "CopyPurchaseButton");
            Region(button, .12f, .018f, .37f, .078f);
            PaintCollectionPanel(button, new Color(.16f, .42f, .62f, .95f));
            RoundCorners(button, 14);
            _copyPurchaseButton = GalleryComponent<Button>(button);
            _copyPurchaseButton.targetGraphic = button.GetComponent<Image>();
            _copyPurchaseButton.onClick.RemoveListener(OpenCopyPurchaseFromUi);
            _copyPurchaseButton.onClick.AddListener(OpenCopyPurchaseFromUi);
            _copyPurchaseButtonLabel = GalleryLabel(button, "Label", After333Localization.T("collection.buy_title"), 20, DetailTextColor, TextAnchor.MiddleCenter);
            StretchFull(_copyPurchaseButtonLabel.rectTransform, 2f);

            _copyPurchasePopup = GalleryRect(panel, "CopyPurchasePopup");
            StretchFull(_copyPurchasePopup);
            PaintCollectionPanel(_copyPurchasePopup, new Color(0f, 0f, 0f, .62f));
            var box = GalleryRect(_copyPurchasePopup, "Box");
            Region(box, .27f, .2f, .73f, .8f);
            PaintCollectionPanel(box, new Color(.09f, .13f, .2f, .98f));
            RoundCorners(box, 22);
            _copyPurchaseTitleText = GalleryLabel(box, "Title", After333Localization.T("collection.buy_title"), 32, DetailTextColor, TextAnchor.MiddleCenter);
            Region(_copyPurchaseTitleText.rectTransform, .05f, .83f, .95f, .97f);
            _copyPurchaseInfoText = GalleryLabel(box, "Info", string.Empty, 21, DetailMutedTextColor, TextAnchor.MiddleCenter);
            Region(_copyPurchaseInfoText.rectTransform, .05f, .6f, .95f, .82f);

            CopyPurchaseButton(box, "MinusButton", "−", .1f, .43f, .26f, .57f, () => ChangeCopyPurchaseQuantityFromUi(-1));
            _copyPurchaseQuantityText = GalleryLabel(box, "Quantity", After333Localization.Tf("collection.buy_qty", 1), 30, DetailTextColor, TextAnchor.MiddleCenter);
            Region(_copyPurchaseQuantityText.rectTransform, .27f, .43f, .55f, .57f);
            CopyPurchaseButton(box, "PlusButton", "+", .56f, .43f, .72f, .57f, () => ChangeCopyPurchaseQuantityFromUi(1));
            var maxBtn = CopyPurchaseButton(box, "MaxButton", After333Localization.T("collection.buy_max"), .74f, .43f, .9f, .57f, SetCopyPurchaseQuantityToMaxFromUi);
            _copyPurchaseMaxLabel = maxBtn.GetComponentInChildren<Text>(true);

            _copyPurchaseTotalText = GalleryLabel(box, "Total", string.Empty, 23, new Color(1f, .86f, .54f), TextAnchor.MiddleCenter);
            Region(_copyPurchaseTotalText.rectTransform, .05f, .24f, .95f, .4f);
            _copyPurchaseConfirmButton = CopyPurchaseButton(box, "ConfirmButton", After333Localization.T("collection.buy_confirm"), .1f, .05f, .48f, .2f, ConfirmCopyPurchaseFromUi);
            _copyPurchaseConfirmLabel = _copyPurchaseConfirmButton.GetComponentInChildren<Text>(true);
            var cancelBtn = CopyPurchaseButton(box, "CancelButton", After333Localization.T("common.cancel"), .52f, .05f, .9f, .2f, CloseCopyPurchaseFromUi);
            _copyPurchaseCancelLabel = cancelBtn.GetComponentInChildren<Text>(true);
            _copyPurchasePopup.SetAsLastSibling();
            if (!_isPurchasingCopies) _copyPurchasePopup.gameObject.SetActive(false);
            RefreshCopyPurchaseButton();
        }

        private void RefreshCopyPurchaseLocalizedLabels()
        {
            if (_copyPurchaseTitleText != null) _copyPurchaseTitleText.text = After333Localization.T("collection.buy_title");
            if (_copyPurchaseMaxLabel != null) _copyPurchaseMaxLabel.text = After333Localization.T("collection.buy_max");
            if (_copyPurchaseConfirmLabel != null) _copyPurchaseConfirmLabel.text = After333Localization.T("collection.buy_confirm");
            if (_copyPurchaseCancelLabel != null) _copyPurchaseCancelLabel.text = After333Localization.T("common.cancel");
            RefreshCopyPurchaseButton();
        }

        private Button CopyPurchaseButton(RectTransform parent, string name, string label, float x0, float y0, float x1, float y1,
            UnityEngine.Events.UnityAction onClick)
        {
            var rect = GalleryRect(parent, name);
            Region(rect, x0, y0, x1, y1);
            PaintCollectionPanel(rect, DetailBadgeColor);
            RoundCorners(rect, 14);
            var button = GalleryComponent<Button>(rect);
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
            var text = GalleryLabel(rect, "Label", label, 24, DetailTextColor, TextAnchor.MiddleCenter);
            StretchFull(text.rectTransform, 2f);
            return button;
        }

        // Same rule as the server's RewardCardEligibility: reward-enabled, upgradeable, not the Master card.
        private bool TryGetSelectedCopyPurchase(out int remaining, out long unitGold, out CardRarity rarity)
        {
            remaining = 0; unitGold = 0; rarity = CardRarity.Common;
            if (IsTutorialCollectionMode || string.IsNullOrWhiteSpace(_selectedCardId)) return false;
            var record = ResolveCurrentRecord(_selectedCardId);
            if (record == null || !record.IncludeInRewards ||
                string.Equals(record.Id, "Master", StringComparison.OrdinalIgnoreCase)) return false;
            try { if (!CardUpgradeRules.IsCardUpgradeable(record.ToDefinition())) return false; }
            catch (Exception) { return false; }
            rarity = record.Rarity;
            unitGold = EconomyConfigState.CopyGoldCost(rarity);
            if (unitGold <= 0) return false;
            _ownedCardLookup.TryGetValue(_selectedCardId, out var owned);
            remaining = EconomyConfigState.RemainingCopiesToMax(owned?.ResolvedUpgradeLevel ?? 0, owned?.ResolvedCopyCount ?? 0);
            return true;
        }

        private void RefreshCopyPurchaseButton()
        {
            if (_copyPurchaseButton == null) return;
            var purchasable = TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _);
            _copyPurchaseButton.gameObject.SetActive(purchasable);
            if (!purchasable) { CloseCopyPurchasePopup(); return; }
            var busy = _isRefreshing || _isUpgradingCard || _isPurchasingCopies || PendingAccountOperation.HasAnyPending(AccountServerUrl);
            _copyPurchaseButton.interactable = remaining > 0 && !busy;
            if (_copyPurchaseButtonLabel != null)
                _copyPurchaseButtonLabel.text = remaining > 0
                    ? After333Localization.Tf("collection.buy_button_price", unitGold)
                    : After333Localization.T("collection.buy_button_maxed");
            if (IsCopyPurchasePopupOpen) RefreshCopyPurchasePopup();
        }

        public void OpenCopyPurchaseFromUi()
        {
            if (_isPurchasingCopies || !TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _)) return;
            if (remaining <= 0)
            {
                SetStatus(After333Localization.T("collection.buy_maxed_status"));
                return;
            }

            _copyPurchaseQuantity = 1;
            if (_copyPurchasePopup == null) return;
            _copyPurchasePopup.gameObject.SetActive(true);
            _copyPurchasePopup.SetAsLastSibling();
            RefreshCopyPurchasePopup();
        }

        public void ChangeCopyPurchaseQuantityFromUi(int delta)
        {
            if (_isPurchasingCopies || !TryGetSelectedCopyPurchase(out var remaining, out _, out _) || remaining <= 0) return;
            _copyPurchaseQuantity = Mathf.Clamp(_copyPurchaseQuantity + delta, 1, remaining);
            RefreshCopyPurchasePopup();
        }

        // The most copies that are still needed and that the current gold can pay for (at least one).
        public void SetCopyPurchaseQuantityToMaxFromUi()
        {
            if (_isPurchasingCopies || !TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _) || remaining <= 0) return;
            var affordable = unitGold > 0 ? (int)Math.Min(remaining, AccountSessionState.ResourceGold / unitGold) : remaining;
            _copyPurchaseQuantity = Mathf.Clamp(affordable > 0 ? affordable : remaining, 1, remaining);
            RefreshCopyPurchasePopup();
        }

        public void CloseCopyPurchaseFromUi()
        {
            if (_isPurchasingCopies) return;
            CloseCopyPurchasePopup();
        }

        private void CloseCopyPurchasePopup()
        {
            if (_copyPurchasePopup != null) _copyPurchasePopup.gameObject.SetActive(false);
        }

        private void RefreshCopyPurchasePopup()
        {
            if (_copyPurchasePopup == null || !TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _)) return;
            _copyPurchaseQuantity = remaining > 0 ? Mathf.Clamp(_copyPurchaseQuantity, 1, remaining) : 1;
            var total = unitGold * _copyPurchaseQuantity;
            if (_copyPurchaseInfoText != null)
                _copyPurchaseInfoText.text = After333Localization.Tf("collection.buy_info", ResolveDisplayName(_selectedCardId), remaining, unitGold);
            if (_copyPurchaseQuantityText != null) _copyPurchaseQuantityText.text = After333Localization.Tf("collection.buy_qty", _copyPurchaseQuantity);
            if (_copyPurchaseTotalText != null)
                _copyPurchaseTotalText.text = After333Localization.Tf("collection.buy_total", total, AccountSessionState.ResourceGold);
            if (_copyPurchaseConfirmButton != null)
                _copyPurchaseConfirmButton.interactable = !_isPurchasingCopies && remaining > 0 &&
                    AccountSessionState.ResourceGold >= total && !PendingAccountOperation.HasAnyPending(AccountServerUrl);
        }

        public async void ConfirmCopyPurchaseFromUi()
        {
            if (_isPurchasingCopies || _isRefreshing || _isUpgradingCard || PendingAccountOperation.HasAnyPending(AccountServerUrl)) return;
            if (!AccountSessionState.IsAuthenticated)
            {
                SetStatus(After333Localization.T("collection.login_required"));
                ReturnToStartSceneFromUi();
                return;
            }

            if (!TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _) || remaining <= 0) return;
            var quantity = Mathf.Clamp(_copyPurchaseQuantity, 1, remaining);
            if (AccountSessionState.ResourceGold < unitGold * quantity)
            {
                SetStatus(After333Localization.Tf("collection.buy_no_gold", quantity, unitGold * quantity));
                RefreshCopyPurchasePopup();
                return;
            }

            var cardId = _selectedCardId;
            _copyPurchaseCancellation?.Cancel();
            _copyPurchaseCancellation = new CancellationTokenSource();
            _isPurchasingCopies = true;
            SetStatus(After333Localization.T("collection.buying"));
            SetBackButtonInteractable(false);
            RefreshCopyPurchasePopup();
            RefreshUpgradeButtonState();
            try
            {
                var response = await new ServerCardCollectionClient(AccountServerUrl).PurchaseCardCopiesAsync(
                    AccountSessionState.SessionToken, cardId, quantity, unitGold, _copyPurchaseCancellation.Token);
                if (this == null) return;
                AccountSessionState.ApplyPurchaseCardCopiesResponse(response);
                var card = response.ResolvedCard;
                if (card != null && !string.IsNullOrWhiteSpace(card.ResolvedCardId)) _ownedCardLookup[card.ResolvedCardId] = card;
                SetAccountTextFromSession();
                RebuildCardGridEntries();
                RenderCurrentPage();
                RenderSelectedCardDetail();
                CloseCopyPurchasePopup();
                SetStatus(After333Localization.Tf("collection.bought", ResolveDisplayName(cardId), response.ResolvedQuantity, response.ResolvedResourceGoldCost));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"After333 card copy purchase failed: {ex.Message}");
                if (this != null)
                    SetStatus(PendingAccountOperation.HasPending(AccountServerUrl, ServerCardCollectionClient.CopyPurchaseOperation)
                        ? string.Empty : After333Localization.Tf("collection.buy_failed", ex.Message));
            }
            finally
            {
                _isPurchasingCopies = false;
                _copyPurchaseCancellation?.Dispose();
                _copyPurchaseCancellation = null;
                if (this != null)
                {
                    SetBackButtonInteractable(true);
                    RefreshUpgradeButtonState();
                    if (IsCopyPurchasePopupOpen) RefreshCopyPurchasePopup();
                }
            }
        }
    }
}
