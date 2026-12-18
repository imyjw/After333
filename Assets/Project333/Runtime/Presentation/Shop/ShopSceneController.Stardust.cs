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
                _stardustButtonLabel = _purchaseStardustButton?.GetComponentInChildren<Text>();
                _stardustPriceText = existing.Find("StardustPrice")?.GetComponent<Text>();
                return false;
            }

            panel = Rect(StardustPanelName, root, Vector2.zero, Vector2.one);
            NoticeTheme.Panel(panel.gameObject.AddComponent<Image>(), false);
            _stardustTitleText = ProductText("StardustTitle", panel, After333Localization.T("shop.product_stardust_title"), 42, new Vector2(.08f, .84f), new Vector2(.92f, .97f), new Color(1f, .86f, .54f));
            var art = Rect("StardustArtwork", panel, new Vector2(.25f, .5f), new Vector2(.75f, .82f)).gameObject.AddComponent<Image>();
            art.sprite = Resources.Load<Sprite>(AccountWalletView.StardustResourcePath);
            art.preserveAspect = true;
            art.raycastTarget = false;
            _stardustDescriptionText = ProductText("StardustDescription", panel, After333Localization.T("shop.product_stardust_desc"), 24,
                new Vector2(.04f, .33f), new Vector2(.96f, .48f), Color.white);
            _stardustPriceText = ProductText("StardustPrice", panel, After333Localization.Tf("common.gold_amount", StardustPurchaseGoldCost), 36,
                new Vector2(.08f, .23f), new Vector2(.92f, .32f), new Color(1f, .86f, .54f));
            var buttonRect = Rect("PurchaseStardustButton", panel, new Vector2(.08f, .075f), new Vector2(.92f, .21f));
            buttonRect.gameObject.AddComponent<Image>();
            _purchaseStardustButton = buttonRect.gameObject.AddComponent<Button>();
            _stardustButtonLabel = ProductText("Label", buttonRect, After333Localization.T("shop.buy_stardust"), 26, Vector2.zero, Vector2.one, Color.white);
            NoticeTheme.Button(_purchaseStardustButton);
            if (_purchaseCardPackButton != null) _purchaseStardustButton.colors = _purchaseCardPackButton.colors;
            foreach (var text in panel.GetComponentsInChildren<Text>(true))
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 16;
                text.resizeTextMaxSize = text.fontSize;
                text.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return true;
        }

        // Four products side by side: ticket, card pack, Stardust, rewarded ad.
        private static void FitFourProducts(RectTransform ticket, RectTransform cardPack, RectTransform stardust, RectTransform rewarded)
        {
            SetProductColumn(ticket, .03f, .25f);
            SetProductColumn(cardPack, .27f, .49f);
            SetProductColumn(stardust, .51f, .73f);
            SetProductColumn(rewarded, .75f, .97f);
        }

        private static void SetProductColumn(RectTransform panel, float left, float right)
        {
            if (panel == null) return;
            panel.anchorMin = new Vector2(left, panel.anchorMin.y);
            panel.anchorMax = new Vector2(right, panel.anchorMax.y);
            panel.offsetMin = new Vector2(0f, panel.offsetMin.y);
            panel.offsetMax = new Vector2(0f, panel.offsetMax.y);
        }

        public async void PurchaseStardustFromUi()
        {
            if (IsTutorialShopMode) return;
            if (IsInteractionLocked || RewardedAdIsActive) return;
            if (!AccountSessionState.IsAuthenticated) { ReturnToStartSceneFromUi(); return; }
            if (AccountSessionState.ResourceGold < StardustPurchaseGoldCost)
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
            try
            {
                var response = await new ServerRunClient(url).PurchaseStardustAsync(token, StardustPurchaseGoldCost, request.Token);
                if (!IsCurrentRequest(request, owner, token, url)) return;
                AccountSessionState.ApplyPurchaseStardustResponse(response);
                var goldCost = response.ResolvedResourceGoldCost > 0 ? response.ResolvedResourceGoldCost : StardustPurchaseGoldCost;
                var count = response.ResolvedStardustCount > 0 ? response.ResolvedStardustCount : 1;
                SetStatus(After333Localization.Tf("shop.stardust_bought", goldCost, count));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (IsCurrentRequest(request, owner, token, url))
                    SetStatus(PendingAccountOperation.HasPending(url, StardustPurchaseOperation) ? string.Empty : ex.Message);
                _refreshAfterPurchaseError = true;
            }
            finally { EndRequest(request); RefreshPricesAfterPurchaseError(); }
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
            if (_stardustPriceText != null) _stardustPriceText.text = After333Localization.Tf("common.gold_amount", StardustPurchaseGoldCost);
        }
    }
}
