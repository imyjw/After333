using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Shop
{
    // 2026-12-12 (CC-20261212-07): the shop sells Stardust (upgrade material) for account gold.
    // CC-20261213-02: the price comes from the server economy config (50 gold).
    public sealed partial class ShopSceneController
    {
        public static long StardustPurchaseGoldCost => EconomyConfigState.StardustGoldCost;
        public const string StardustPurchaseOperation = "stardust_purchase";
        private const string StardustPanelName = "StardustProductPanel";

        private Button _purchaseStardustButton;
        private Text _stardustTitleText;
        private Text _stardustDescriptionText;
        private Text _stardustButtonLabel;
        private Text _stardustPriceText;

        public RectTransform TutorialStardustPanel => transform.Find(StardustPanelName) as RectTransform;

        // Returns true only when the panel had to be created, so the caller can make room for it once.
        private bool EnsureStardustProductPanel(RectTransform root, out RectTransform panel)
        {
            if (root.Find(StardustPanelName) is RectTransform existing)
            {
                panel = existing;
                _stardustTitleText = existing.Find("StardustTitle")?.GetComponent<Text>();
                _stardustDescriptionText = existing.Find("StardustDescription")?.GetComponent<Text>();
                _purchaseStardustButton = existing.Find("PurchaseStardustButton")?.GetComponent<Button>();
                _stardustButtonLabel = _purchaseStardustButton?.GetComponentInChildren<Text>(true);
                _stardustPriceText = FindPriceText(existing, "StardustPrice");
                return false;
            }

            panel = Rect(StardustPanelName, root, Vector2.zero, Vector2.one);
            ApplyFlatPanelStyle(panel);
            _stardustTitleText = ProductText("StardustTitle", panel, After333Localization.T("shop.product_stardust_title"), 34, new Vector2(.06f, .855f), new Vector2(.94f, .955f), ShopTitleColor);
            var art = Rect("StardustArtwork", panel, new Vector2(.14f, .515f), new Vector2(.86f, .815f)).gameObject.AddComponent<Image>();
            art.sprite = LoadShopSprite(StardustProductArtResourcePath) ?? Resources.Load<Sprite>(AccountWalletView.StardustResourcePath);
            art.preserveAspect = true;
            art.raycastTarget = false;
            _stardustDescriptionText = ProductText("StardustDescription", panel, After333Localization.T("shop.product_stardust_desc"), 21,
                new Vector2(.05f, .415f), new Vector2(.95f, .495f), ShopBodyColor);
            _stardustPriceText = EnsurePriceRow(panel, "StardustPrice", null, StardustPurchaseGoldCost);
            var buttonRect = Rect("PurchaseStardustButton", panel, new Vector2(.09f, .085f), new Vector2(.91f, .195f));
            buttonRect.gameObject.AddComponent<Image>();
            _purchaseStardustButton = buttonRect.gameObject.AddComponent<Button>();
            _stardustButtonLabel = ProductText("Label", buttonRect, After333Localization.T("shop.buy_stardust"), 25, Vector2.zero, Vector2.one, ShopButtonLabelEnabledColor);
            ApplyFlatButtonStyle(_purchaseStardustButton, ShopPaidButtonNormalColor, ShopPaidButtonHighlightedColor, ShopPaidButtonPressedColor);
            return true;
        }

        public void PurchaseStardustFromUi() => OpenOrder(Product.Stardust);

        private async void PurchaseStardust(int quantity)
        {
            if (IsTutorialShopMode) return;
            if (IsInteractionLocked || RewardedAdIsActive) return;
            if (!AccountSessionState.IsAuthenticated) { ReturnToStartSceneFromUi(); return; }
            if (AccountSessionState.ResourceGold < checked(StardustPurchaseGoldCost * quantity))
            {
                SetStatus(After333Localization.Tf("shop.stardust_no_gold", StardustPurchaseGoldCost));
                RefreshUi();
                return;
            }

            var request = BeginRequest();
            var owner = AccountSessionState.AccountId;
            var token = AccountSessionState.SessionToken;
            var url = AccountServerUrl;
            SetStatus(After333Localization.T("shop.stardust_buying"));
            RefreshUi();
            string confirmedRequestId = null;
            var confirmedStardustCount = 0;
            try
            {
                var response = await new ServerRunClient(url).PurchaseStardustAsync(token, StardustPurchaseGoldCost, request.Token, quantity);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                AccountSessionState.ApplyPurchaseStardustResponse(response);
                var goldCost = response.ResolvedResourceGoldCost > 0 ? response.ResolvedResourceGoldCost : StardustPurchaseGoldCost;
                var count = response.ResolvedStardustCount > 0 ? response.ResolvedStardustCount : 1;
                SetStatus(After333Localization.Tf("shop.stardust_bought", goldCost, count));
                confirmedRequestId = response.ResolvedRequestId;
                confirmedStardustCount = response.ResolvedStardustCount;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (IsCurrentRequest(request, owner, token, url))
                    SetStatus(PendingAccountOperation.HasPending(url, StardustPurchaseOperation) ? string.Empty : ex.Message);
                _refreshAfterPurchaseError = true;
            }
            finally
            {
                EndRequest(request);
                if (confirmedStardustCount > 0)
                    TryPlayShopRewardGrantAnimation(ShopRewardGrantKind.Stardust, confirmedRequestId, confirmedStardustCount, owner, token, url);
                RefreshPricesAfterPurchaseError();
            }
        }

        private void BindStardustButton()
        {
            if (_purchaseStardustButton == null) return;
            _purchaseStardustButton.onClick.RemoveListener(PurchaseStardustFromUi);
            _purchaseStardustButton.onClick.AddListener(PurchaseStardustFromUi);
        }

        private void RefreshStardustProductUi(bool canBuy)
        {
            if (_purchaseStardustButton != null)
                _purchaseStardustButton.interactable = canBuy && AccountSessionState.ResourceGold >= StardustPurchaseGoldCost;
            if (_stardustButtonLabel != null) _stardustButtonLabel.text = After333Localization.T("shop.buy_stardust");
            SyncButtonLabelColor(_purchaseStardustButton, _stardustButtonLabel);
            SetNumericPriceText(_stardustPriceText, StardustPurchaseGoldCost);
        }
    }
}
