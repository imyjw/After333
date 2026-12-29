using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Ads;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Ads;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Shop;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class ShopCardPackIntegrationTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private Scene _scene;
        private ShopSceneController _shop;
        private string _owner, _url, _requestId;
        private string _previousOwner, _previousToken;
        private long _previousGold;
        private int _previousTickets;

        [SetUp]
        public void SetUp()
        {
            _previousOwner = AccountSessionState.AccountId;
            _previousToken = AccountSessionState.SessionToken;
            _previousGold = AccountSessionState.ResourceGold;
            _previousTickets = AccountSessionState.Tickets;
            _owner = Guid.NewGuid().ToString("D");
            _requestId = Guid.NewGuid().ToString("D");
            _url = Project333ServerEndpointSettings.ResolveHttpUrl(Project333ServerEndpointSettings.LocalHttpUrl);
            Session("AccountId", _owner);
            Session("SessionToken", "ShopIntegrationToken");
            Session("ResourceGold", 66L);
            Session("Tickets", 7);
            _scene = EditorSceneManager.OpenPreviewScene("Assets/Shop_VSlice.unity");
            _shop = _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ShopSceneController>(true)).Single();
            Call("EnsureShopProducts");
            Call("LoadCardDisplayData");
            Call("CaptureDisplayContext");
            Call("RefreshUi");
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            if (_shop != null) Call("OnDisable");
            PendingCardPackPresentation.Clear(_url, _owner, PendingCardPackPresentation.GetRequestId(_url, _owner));
            if (PendingAccountOperation.HasPending(_url, ServerShopClient.OperationType))
            {
                using var operation = PendingAccountOperation.Begin(_url, ServerShopClient.OperationType);
                operation.Complete(operation.RequestId, _owner);
            }
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            Session("AccountId", _previousOwner);
            Session("SessionToken", _previousToken);
            Session("ResourceGold", _previousGold);
            Session("Tickets", _previousTickets);
        }

        [TestCase(32, false)]
        [TestCase(33, true)]
        public void PurchaseButton_UsesThirtyThreeGoldBoundary_WhileTicketProductKeepsItsCost(long gold, bool expected)
        {
            Session("ResourceGold", gold);
            Call("RefreshUi");
            Assert.That(Field<Button>("_purchaseCardPackButton").interactable, Is.EqualTo(expected));
            Assert.That(Field<Button>("_purchaseTicketButton").interactable, Is.True);
            Assert.That(Field<Text>("_cardPackButtonLabel").text, Is.EqualTo("카드팩 구매"));
            if (!expected)
            {
                _shop.PurchaseCardPackFromUi();
                Assert.That(Field<Text>("_statusText").text, Does.Contain("33"));
                Assert.That(PendingAccountOperation.HasPending(_url, ServerShopClient.OperationType), Is.False);
                Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.Empty);
                Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(gold));
            }
        }

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2400, 1080)]
        [TestCase(1440, 1080)]
        public void MaterializedShop_ProductButtonsStayInsidePanels_AndAdSectionsNeverOverlap(int width, int height)
        {
            // PreviewScene does not render ScreenSpaceOverlay canvases; give them real layout bounds.
            foreach (var canvas in _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Canvas>(true)).Where(x => x.isRootCanvas))
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.scaleFactor = 1;
                var canvasRect = (RectTransform)canvas.transform;
                canvasRect.sizeDelta = new Vector2(width, height);
                canvasRect.ForceUpdateRectTransforms();
            }
            Canvas.ForceUpdateCanvases();
            // Validate the actual scene after product materialization across aspect ratios.
            var root = (RectTransform)_shop.transform;
            var products = new[]
            {
                (Panel: "TicketProductPanel", Button: "PurchaseTicketButton"),
                (Panel: "CardPackProductPanel", Button: "PurchaseCardPackButton"),
                (Panel: "StardustProductPanel", Button: "PurchaseStardustButton"),
                (Panel: "RewardedTicketProductPanel", Button: "WatchRewardedAdButton")
            };
            Rect? firstButtonRect = null;
            foreach (var product in products)
            {
                var panel = (RectTransform)root.Find(product.Panel);
                var button = (RectTransform)panel.Find(product.Button);
                var buttonBounds = WorldRect(button);
                AssertInside(WorldRect(panel), buttonBounds, product.Button);
                if (firstButtonRect.HasValue)
                {
                    Assert.That(buttonBounds.yMin, Is.EqualTo(firstButtonRect.Value.yMin).Within(1f), product.Button + " baseline");
                    Assert.That(buttonBounds.yMax, Is.EqualTo(firstButtonRect.Value.yMax).Within(1f), product.Button + " baseline");
                }
                else
                {
                    firstButtonRect = buttonBounds;
                }
            }

            var adPanel = (RectTransform)root.Find("RewardedTicketProductPanel");
            Assert.That(adPanel.Find("AdPriceText"), Is.Null, "Ad reward must not show a price row.");
            var sections = new[]
            {
                "RewardedProductTitleText",
                "TicketIllustration",
                "RewardedProductDescriptionText",
                "RewardedRemainingText",
                "WatchRewardedAdButton",
                "RewardedAdStatusText"
            };
            var bounds = sections.Select(x => WorldRect((RectTransform)adPanel.Find(x))).ToArray();
            for (var i = 0; i < bounds.Length; i++)
            {
                AssertInside(WorldRect(adPanel), bounds[i], sections[i]);
                for (var j = i + 1; j < bounds.Length; j++)
                {
                    var overlapWidth = Mathf.Min(bounds[i].xMax, bounds[j].xMax) - Mathf.Max(bounds[i].xMin, bounds[j].xMin);
                    var overlapHeight = Mathf.Min(bounds[i].yMax, bounds[j].yMax) - Mathf.Max(bounds[i].yMin, bounds[j].yMin);
                    Assert.That(overlapWidth > .01f && overlapHeight > .01f, Is.False,
                        $"{sections[i]} {bounds[i]} overlaps {sections[j]} {bounds[j]} at {width}x{height}");
                }
            }
        }

        [Test]
        public void Step4ProductInfo_ShowsDynamicServerPricesOddsAdRemainingAndNeverResurrectsRemovedTexts()
        {
            var previousLanguage = After333Localization.CurrentLanguage;
            try
            {
                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Call("ResetShopStatus");
                Call("RefreshUi");

                var remaining = Field<Text>("_rewardedRemainingText");
                Assert.That(remaining, Is.Not.Null);
                Assert.That(remaining.text, Is.EqualTo("오늘 남은 횟수 –/–"));
                Assert.That(Field<Text>("_ticketDescriptionText").text, Is.EqualTo("게임 시작에 3장 필요"));
                Assert.That(Field<Text>("_cardPackDescriptionText").text, Is.EqualTo("랜덤 카드 5장 · 보관함 지급"));
                Assert.That(Field<Text>("_cardPackOddsLine1Text").text, Does.Contain("커먼 40%").And.Contain("언커먼 30%").And.Contain("레어 18%"));
                Assert.That(Field<Text>("_cardPackOddsLine2Text").text, Does.Contain("유니크 9%").And.Contain("레전더리 3%"));
                Assert.That(Field<Text>("_stardustDescriptionText").text, Is.EqualTo("카드 강화에 사용되는 재료"));
                Assert.That(Field<Text>("_rewardedDescriptionText").text, Is.EqualTo("게임 티켓 +1 무료 획득"));
                Assert.That(Field<Text>("_statusText").text, Is.Empty);
                Assert.That(_shop.transform.Find("ShopHeading"), Is.Null);
                Assert.That(_shop.transform.Find("ShopStatusBar").gameObject.activeSelf, Is.False);

                // Server status: 7/10 remaining.
                Call("ApplyShopStatus", new ShopStatusDto { DailyLimit = 10, RemainingDailyRewards = 7, SecondsUntilReset = 600 });
                Call("RefreshUi");
                Assert.That(remaining.text, Is.EqualTo("오늘 남은 횟수 7/10"));

                // Language switch KO -> EN must not resurrect removed texts.
                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(remaining.text, Is.EqualTo("Remaining today: 7/10"));
                Assert.That(Field<Text>("_ticketDescriptionText").text, Is.EqualTo("3 tickets needed to start"));
                Assert.That(Field<Text>("_stardustDescriptionText").text, Is.EqualTo("Material used to upgrade cards"));
                Assert.That(Field<Text>("_rewardedDescriptionText").text, Is.EqualTo("Get +1 Game Ticket free"));
                Assert.That(Field<Text>("_statusText").text, Is.Empty);
                Assert.That(_shop.transform.Find("ShopHeading"), Is.Null);

                // 0/10 remaining keeps done button label and disables ad button.
                var ads = Field<RewardedTicketController>("_rewardedTicketController");
                AdField(ads, "_shopSceneController", _shop);
                AdField(ads, "_levelPlayAppKey", "IntegrationApp");
                AdField(ads, "_rewardedAdUnitId", "IntegrationUnit");
                AdField(ads, "_adService", new ReadyAd());
                Call("ApplyShopStatus", new ShopStatusDto { DailyLimit = 10, RemainingDailyRewards = 0, SecondsUntilReset = 600 });
                Call("RefreshUi");
                Assert.That(remaining.text, Is.EqualTo("Remaining today: 0/10"));
                Assert.That(AdField<Button>(ads, "_watchAdButton").interactable, Is.False);
                Assert.That(AdField<Text>(ads, "_watchAdButtonLabel").text, Is.EqualTo("Daily limit reached"));

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(remaining.text, Is.EqualTo("오늘 남은 횟수 0/10"));
                Assert.That(AdField<Text>(ads, "_watchAdButtonLabel").text, Is.EqualTo("오늘 보상 완료"));

                // Dynamic server economy config changes must update displayed unit prices and pack count.
                EconomyConfigState.Apply(new EconomyConfigDto
                {
                    Version = 1,
                    TicketGoldCost = 7,
                    CardPackGoldCost = 44,
                    CardPackCardCount = 6,
                    StardustGoldCost = 88
                });
                Call("RefreshUi");
                Assert.That(Field<Text>("_ticketPriceText").text, Is.EqualTo("7"));
                Assert.That(Field<Text>("_cardPackPriceText").text, Is.EqualTo("44"));
                Assert.That(Field<Text>("_stardustPriceText").text, Is.EqualTo("88"));
                Assert.That(Field<Text>("_cardPackDescriptionText").text, Is.EqualTo("랜덤 카드 6장 · 보관함 지급"));
            }
            finally
            {
                EconomyConfigState.Reset();
                After333Localization.SetLanguage(previousLanguage, persist: false);
            }
        }

        [Test]
        public void UncertainPackPurchase_BlocksBothEconomicButtons_AndParticipatesInRecoveryWork()
        {
            using var operation = PendingAccountOperation.Begin(_url, ServerShopClient.OperationType);
            Call("RefreshUi");
            Assert.That(PendingAccountOperation.HasAnyPending(_url), Is.True);
            Assert.That(Field<Button>("_openCardPacksButton").interactable, Is.False,
                "The header control must reflect the same recovery lock as its click handler.");
            Assert.That(Field<Button>("_purchaseStardustButton").interactable, Is.False);
            Assert.That(PendingAccountOperation.PendingWork(_url).Any(x => x.Operation == ServerShopClient.OperationType && x.CardId == null), Is.True);
            Assert.That(Field<Button>("_purchaseCardPackButton").interactable, Is.False);
            Assert.That(Field<Button>("_purchaseTicketButton").interactable, Is.False);
            _shop.PurchaseCardPackFromUi();
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.Empty);
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
            operation.Complete(operation.RequestId, _owner);
            Call("RefreshUi");
            Assert.That(Field<Button>("_openCardPacksButton").interactable, Is.True);
        }

        [Test]
        public void PurchaseNotice_SwitchesLanguageWithoutLosingAmounts()
        {
            var saved = After333Localization.CurrentLanguage;
            try
            {
                After333Localization.SetLanguage(GameLanguage.Korean, false);
                Call("SetStatus", After333Localization.Tf("shop.ticket_bought", 12, 4));
                After333Localization.SetLanguage(GameLanguage.English, false);
                var status = Field<Text>("_statusText");
                Assert.That(status.text, Is.EqualTo(After333Localization.Tf("shop.ticket_bought", 12, 4)));
                After333Localization.SetLanguage(GameLanguage.Korean, false);
                Assert.That(status.text, Is.EqualTo(After333Localization.Tf("shop.ticket_bought", 12, 4)));
            }
            finally { After333Localization.SetLanguage(saved, false); }
        }

        [Test]
        public void UnreadReceipt_BlocksNewPackBeforeRestoration_CannotReplaceItsIdentity()
        {
            PendingCardPackPresentation.Remember(_url, _owner, _requestId);
            Call("RefreshUi");
            Assert.That(Field<Button>("_purchaseCardPackButton").interactable, Is.False);
            _shop.PurchaseCardPackFromUi();
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.EqualTo(_requestId));
            Assert.That(PendingAccountOperation.HasAnyPending(_url), Is.False);
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
        }

        [Test]
        public void AlreadyPaidModal_PreservesOriginalTenIncludingDuplicates_WithoutWalletOrCollectionMutation()
        {
            var beforeCards = AccountSessionState.OwnedCardIds.OrderBy(x => x).ToArray();
            var receipt = PaidReceipt();
            Present(receipt);
            var view = Field<ShopCardPackRevealView>("_cardPackReveal");
            var overlay = Field<RectTransform>("_revealHost").GetComponent<Canvas>();
            var settings = _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Canvas>(true)).Single(x => x.name == "GlobalSettingsMenuCanvas");
            Assert.That(overlay.sortingOrder, Is.GreaterThan(settings.sortingOrder));
            Assert.That(overlay.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            Assert.That(view.Phase, Is.EqualTo(ShopCardPackRevealPhase.Sealed));
            Assert.That(Field<Button>("_purchaseTicketButton").interactable, Is.False);
            Assert.That(Field<Button>("_purchaseCardPackButton").interactable, Is.False);
            Assert.That(Field<Button>("_backButton").interactable, Is.False);
            view.GetComponentsInChildren<Button>(true).Single(x => x.name == "CardPack").onClick.Invoke();
            Advance(view, 2); Advance(view, 1);
            var items = (ShopCardPackRevealItem[])typeof(ShopCardPackRevealView).GetField("_items", Hidden).GetValue(view);
            Assert.That(items.Select(x => x.CardId), Is.EqualTo(receipt.CardIds));
            Assert.That(items[0].CardId, Is.EqualTo(items[1].CardId));
            Assert.That(view.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "TenCards").childCount, Is.EqualTo(10));
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
            Assert.That(AccountSessionState.Tickets, Is.EqualTo(7));
            Assert.That(AccountSessionState.OwnedCardIds.OrderBy(x => x).ToArray(), Is.EqualTo(beforeCards));
        }

        [Test]
        public void DisablingShop_HidesOutsideCanvasModal_AndRetainsUnreadReceipt()
        {
            Present(PaidReceipt());
            var host = Field<RectTransform>("_revealHost");
            var view = Field<ShopCardPackRevealView>("_cardPackReveal");
            Assert.That(host.gameObject.activeSelf, Is.True);
            Call("OnDisable");
            Assert.That(host.gameObject.activeSelf, Is.False);
            Assert.That(view.IsShowing, Is.False);
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.EqualTo(_requestId));
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExplicitResultDismissal_ClearsOnlyTheShownReceipt(bool newerMarker)
        {
            Present(PaidReceipt());
            var retained = newerMarker ? Guid.NewGuid().ToString("D") : _requestId;
            if (newerMarker) PendingCardPackPresentation.Remember(_url, _owner, retained);
            var view = Field<ShopCardPackRevealView>("_cardPackReveal");
            view.GetComponentsInChildren<Button>(true).Single(x => x.name == "CardPack").onClick.Invoke();
            Advance(view, 2); Advance(view, 1);
            view.GetComponentsInChildren<Button>(true).Single(x => x.name == "DimmedBackground").onClick.Invoke();
            Assert.That(view.IsShowing, Is.False);
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.EqualTo(newerMarker ? retained : ""));
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
        }

        [Test]
        public void LateOldRequestFinally_CannotCancelOrUnlockNewRequest()
        {
            var old = (CancellationTokenSource)Call("BeginRequest");
            var current = (CancellationTokenSource)Call("BeginRequest");
            Call("EndRequest", old);
            Assert.That(Field<CancellationTokenSource>("_requestCancellation"), Is.SameAs(current));
            Assert.That(Field<bool>("_isBusy"), Is.True);
            Assert.That(current.IsCancellationRequested, Is.False);
            Call("EndRequest", current);
            Assert.That(Field<bool>("_isBusy"), Is.False);
        }

        [Test]
        public void PackPurchaseInFlight_BlocksReadyAdButtonAndDirectHandler()
        {
            var ads = Field<RewardedTicketController>("_rewardedTicketController");
            AdField(ads, "_shopSceneController", _shop);
            AdField(ads, "_levelPlayAppKey", "IntegrationApp");
            AdField(ads, "_rewardedAdUnitId", "IntegrationUnit");
            AdField(ads, "_adService", new ReadyAd());
            AdField(ads, "_isRequestingAttempt", false);
            ads.RefreshUi();
            Assert.That(AdField<Button>(ads, "_watchAdButton").interactable, Is.True);
            var request = (CancellationTokenSource)Call("BeginRequest");
            ads.RefreshUi();
            Assert.That(_shop.IsInteractionLocked, Is.True);
            Assert.That(AdField<Button>(ads, "_watchAdButton").interactable, Is.False);
            ads.WatchRewardedAdFromUi();
            Assert.That(ads.IsRewardInteractionActive, Is.False);
            Assert.That(Field<CancellationTokenSource>("_requestCancellation"), Is.SameAs(request));
            Call("EndRequest", request);
        }

        [Test]
        public void ActiveAd_DefersPackRestorationAndBlocksNewEconomicActions()
        {
            var ads = Field<RewardedTicketController>("_rewardedTicketController");
            AdField(ads, "_adService", new ReadyAd { IsShowing = true });
            PendingCardPackPresentation.Remember(_url, _owner, _requestId);
            Call("RefreshUi");
            Assert.That(ads.IsRewardInteractionActive, Is.True);
            Assert.That(Field<Button>("_purchaseCardPackButton").interactable, Is.False);
            Assert.That(Field<Button>("_purchaseTicketButton").interactable, Is.False);
            Call("RestoreCardPackAsync");
            _shop.PurchaseCardPackFromUi();
            _shop.PurchaseTicketFromUi();
            Assert.That(Field<CancellationTokenSource>("_requestCancellation"), Is.Null);
            Assert.That(Field<bool>("_isBusy"), Is.False);
            Assert.That(PendingAccountOperation.HasAnyPending(_url), Is.False);
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.EqualTo(_requestId));
        }

        [Test]
        public void RequestContext_RejectsAccountTokenEndpointAndDisabledOwnerChanges()
        {
            var current = (CancellationTokenSource)Call("BeginRequest");
            Assert.That((bool)Call("IsCurrentRequest", current, _owner, AccountSessionState.SessionToken, _url), Is.True);
            Assert.That((bool)Call("IsCurrentRequest", current, Guid.NewGuid().ToString("D"), AccountSessionState.SessionToken, _url), Is.False);
            Assert.That((bool)Call("IsCurrentRequest", current, _owner, "old-token", _url), Is.False);
            Assert.That((bool)Call("IsCurrentRequest", current, _owner, AccountSessionState.SessionToken, _url + "/other"), Is.False);
            _shop.enabled = false;
            Assert.That((bool)Call("IsCurrentRequest", current, _owner, AccountSessionState.SessionToken, _url), Is.False);
            _shop.enabled = true;
            Call("CancelRequest");
        }

        [Test]
        public void EditorDestroy_CleansExternalRevealHost_AndKeepsServerPaidResultMarker()
        {
            Present(PaidReceipt());
            var host = Field<RectTransform>("_revealHost");
            Call("OnDestroy");
            Assert.That(host == null, Is.True);
            Assert.That(PendingCardPackPresentation.GetRequestId(_url, _owner), Is.EqualTo(_requestId));
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(66));
        }

        [Test]
        public void OrderDialog_NoChargeBeforeConfirmation_CapsAndRechecksBalance()
        {
            Call("ApplyShopStatus", new ShopStatusDto { DailyLimit=10, RemainingDailyRewards=7, SecondsUntilReset=60, MaxPackPurchaseCount=100 });
            _shop.PurchaseCardPackFromUi();
            Assert.That(_shop.IsPurchaseDialogOpen && _shop.IsInteractionLocked, Is.True);
            Assert.That(Field<Button>("_less").interactable, Is.False);
            Field<Button>("_maximum").onClick.Invoke();
            Assert.That(Field<int>("_quantity"), Is.EqualTo(2));
            Assert.That(Field<Text>("_orderCost").text, Does.Contain("66"));
            Assert.That(Field<Button>("_more").interactable, Is.False);
            Session("ResourceGold", 33L);
            Field<Button>("_confirm").onClick.Invoke();
            Assert.That(_shop.IsPurchaseDialogOpen, Is.False);
            Assert.That(Field<Text>("_statusText").text, Is.EqualTo(After333Localization.T("shop.order_changed")));
            _shop.PurchaseTicketFromUi();
            Assert.That(Field<int>("_quantity"), Is.EqualTo(1));
            Field<Button>("_cancel").onClick.Invoke();
            Session("ResourceGold", 100L);
            _shop.PurchaseStardustFromUi();
            Field<Button>("_more").onClick.Invoke();
            Assert.That(Field<Text>("_orderCost").text, Does.Contain("100"));
            _shop.ClosePurchaseDialog();
            Assert.That(PendingAccountOperation.HasAnyPending(_url), Is.False);
            Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(100));
            Assert.That(_shop.transform.Cast<Transform>().Count(x=>x.name=="PurchaseDialog"), Is.EqualTo(1));
        }

        [Test]
        public void GeneralPackWalletExcludesRarityPacksButBadgeIncludesThem()
        {
            var original = AccountSessionState.GetUnopenedPackInventorySnapshot()
                .Select(x=>new PackInventoryItemDto {PackId=x.Key,Quantity=x.Value}).ToArray();
            try
            {
                AccountSessionState.ApplyPackInventory(new[] {
                    new PackInventoryItemDto { PackId="general_5", Quantity=7 },
                    new PackInventoryItemDto { PackId="rarity_rare_5", Quantity=2 } });
                Call("RefreshUi");
                var wallet = Field<Text>("_accountText").transform;
                Assert.That(wallet.Find("GeneralPackValue").GetComponent<Text>().text, Is.EqualTo("7"));
                Assert.That(wallet.Find("GeneralPackIcon").GetComponent<Image>().sprite, Is.Not.Null);
                Assert.That(Field<Text>("_packBadge").text, Is.EqualTo("9"));
                AccountSessionState.ApplyPackInventory(Array.Empty<PackInventoryItemDto>());
                Call("RefreshUi");
                Assert.That(Field<Text>("_packBadge").transform.parent.gameObject.activeSelf, Is.False);
                Assert.That(wallet.Find("GeneralPackValue").GetComponent<Text>().text, Is.EqualTo("0"));
            }
            finally { AccountSessionState.ApplyPackInventory(original); }
        }

        [Test]
        public void QuantityQuotes_CapBalanceAndRejectStaleOrdersAndUnsupportedBatchPacks()
        {
            Session("ResourceGold", 165L);
            var pack = ShopSceneController.Product.CardPack;
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(1), "Old server ignores PackCount");
            var me = JsonUtility.FromJson<MeResponse>(
                "{\"ShopStatus\":{\"DailyLimit\":10,\"RemainingDailyRewards\":7,\"SecondsUntilReset\":35,\"MaxPackPurchaseCount\":100}}");
            Call("ApplyShopStatus", me.ResolvedShopStatus);
            var quote = _shop.GetPurchaseQuote(pack);
            Assert.That(_shop.RemainingDailyRewards, Is.EqualTo(7));
            Assert.That(quote.Maximum, Is.EqualTo(5));
            Assert.That(quote.TryCalculate(5, out var cost, out var left), Is.True);
            Assert.That((cost, left), Is.EqualTo((165L, 0L)));
            Assert.That(quote.TryCalculate(0, out _, out _), Is.False);
            Assert.That(quote.TryCalculate(6, out _, out _), Is.False);
            Assert.That(_shop.GetPurchaseQuote(ShopSceneController.Product.Stardust).Maximum, Is.EqualTo(3));
            Session("ResourceGold", long.MaxValue);
            Assert.That(_shop.TryPurchase(quote, 2), Is.False);
            foreach (ShopSceneController.Product product in Enum.GetValues(typeof(ShopSceneController.Product)))
            {
                var large = _shop.GetPurchaseQuote(product);
                Assert.That(large.Maximum, Is.EqualTo(100));
                Assert.That(large.TryCalculate(101, out _, out _), Is.False);
                Assert.That(large.TryCalculate(100, out cost, out left), Is.True);
                Assert.That(left, Is.EqualTo(long.MaxValue - large.UnitGold * 100));
            }
            Call("ResetShopStatus");
            Assert.That(_shop.RemainingDailyRewards, Is.Null);
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(1));
        }

        [Test]
        public void Resume_QueuesServerRefreshWithoutGrantingOrResettingLocally()
        {
            Call("ApplyShopStatus", new ShopStatusDto { DailyLimit = 10, RemainingDailyRewards = 0, SecondsUntilReset = 60 });
            Call("OnApplicationPause", false);
            Assert.That(Field<double>("_nextQuotaRefresh"), Is.GreaterThan(0));
            Call("OnApplicationPause", true);
            Call("OnApplicationPause", false);
            Assert.That(Field<double>("_nextQuotaRefresh"), Is.Zero);
            Assert.That(_shop.RemainingDailyRewards, Is.Zero);
        }

        [Test]
        public void RefusedAd_UnlocksAllProductsAndPacks_QuotaZeroBlocksOnlyAds()
        {
            Session("ResourceGold", 150L);
            var ads = Field<RewardedTicketController>("_rewardedTicketController");
            AdField(ads, "_shopSceneController", _shop);
            AdField(ads, "_levelPlayAppKey", "IntegrationApp");
            AdField(ads, "_rewardedAdUnitId", "IntegrationUnit");
            AdField(ads, "_adService", new ReadyAd());
            AdField(ads, "_isRequestingAttempt", true);
            var products = new[] { "_purchaseTicketButton", "_purchaseCardPackButton",
                "_purchaseStardustButton", "_openCardPacksButton" }.Select(Field<Button>).ToArray();
            var me = JsonUtility.FromJson<MeResponse>(
                "{\"shopStatus\":{\"dailyLimit\":10,\"remainingDailyRewards\":0,\"secondsUntilReset\":5}}");
            Call("ApplyShopStatus", me.ResolvedShopStatus);
            Call("RefreshUi");
            Assert.That(products.All(b => !b.interactable), Is.True);
            typeof(RewardedTicketController).GetMethod("FinishAdRequest", Hidden).Invoke(ads, null);
            Assert.That(products.All(b => b.interactable), Is.True);
            var watch = AdField<Button>(ads, "_watchAdButton");
            Assert.That(watch.interactable, Is.False);
            ads.WatchRewardedAdFromUi();
            Assert.That(ads.IsRewardInteractionActive, Is.False);
            Call("ApplyShopStatus", new ShopStatusDto { DailyLimit = 10, RemainingDailyRewards = 10, SecondsUntilReset = 86400 });
            Call("RefreshUi");
            Assert.That(watch.interactable, Is.True);
            Call("ApplyAdRemaining", 9);
            Assert.That(_shop.RemainingDailyRewards, Is.EqualTo(9));
        }

        [Test]
        public void ShopCoinSound_DoesNotPlayOnMainButtonsOrCancelOrStale_AndDialogButtonsHaveExpectedSounds()
        {
            // Saved Shop_VSlice.unity must not attach GoldSound to main-screen purchase buttons.
            var mainButtons = new[]
            {
                Field<Button>("_purchaseTicketButton"),
                Field<Button>("_purchaseCardPackButton"),
                Field<Button>("_purchaseStardustButton")
            };
            foreach (var button in mainButtons)
            {
                Assert.That(button, Is.Not.Null);
                Assert.That(button.GetComponent<GoldSound>(), Is.Null, button.name + " must not have GoldSound in scene.");
            }

            // Even if a stray GoldSound existed, BindButtons() removes it and ensures ButtonTouchSound on all three.
            mainButtons[0].gameObject.AddComponent<GoldSound>();
            mainButtons[1].gameObject.AddComponent<GoldSound>();
            mainButtons[2].gameObject.AddComponent<GoldSound>();
            Call("BindButtons");
            foreach (var button in mainButtons)
            {
                Assert.That(button.GetComponent<GoldSound>(), Is.Null, button.name + " stray GoldSound must be stripped.");
                Assert.That(button.GetComponent<ButtonTouchSound>(), Is.Not.Null, button.name + " should have ButtonTouchSound.");
            }

            var goldSoundPlays = 0;
            Action onPlayed = () => goldSoundPlays++;
            GoldSound.Played += onPlayed;
            try
            {
                Session("ResourceGold", 200L);
                Call("ApplyShopStatus", new ShopStatusDto { DailyLimit = 10, RemainingDailyRewards = 7, SecondsUntilReset = 60, MaxPackPurchaseCount = 100 });
                Call("RefreshUi");

                // Clicking each main-screen purchase button opens the order dialog without playing GoldSound.
                foreach (var button in mainButtons)
                {
                    button.onClick.Invoke();
                    Assert.That(_shop.IsPurchaseDialogOpen, Is.True, button.name);
                    Assert.That(goldSoundPlays, Is.Zero, button.name + " opening dialog must not play GoldSound.");

                    // Adjusting quantity and cancelling must not play GoldSound.
                    Field<Button>("_more").onClick.Invoke();
                    Field<Button>("_less").onClick.Invoke();
                    Field<Button>("_maximum").onClick.Invoke();
                    Field<Button>("_cancel").onClick.Invoke();
                    Assert.That(_shop.IsPurchaseDialogOpen, Is.False);
                    Assert.That(goldSoundPlays, Is.Zero, button.name + " adjust/cancel must not play GoldSound.");
                }

                // Dialog auxiliary buttons use ButtonTouchSound; Confirm uses explicit GoldSound.Play() only on accepted TryPurchase.
                Assert.That(Field<Button>("_less").GetComponent<ButtonTouchSound>(), Is.Not.Null);
                Assert.That(Field<Button>("_more").GetComponent<ButtonTouchSound>(), Is.Not.Null);
                Assert.That(Field<Button>("_maximum").GetComponent<ButtonTouchSound>(), Is.Not.Null);
                Assert.That(Field<Button>("_cancel").GetComponent<ButtonTouchSound>(), Is.Not.Null);
                Assert.That(Field<Button>("_confirm").GetComponent<GoldSound>(), Is.Null);
                Assert.That(Field<Button>("_confirm").GetComponent<ButtonTouchSound>(), Is.Null);

                // Stale order rejected on Confirm must NOT play GoldSound.
                _shop.PurchaseCardPackFromUi();
                Field<Button>("_maximum").onClick.Invoke();
                Assert.That(Field<int>("_quantity"), Is.GreaterThan(1));
                Session("ResourceGold", 33L);
                Field<Button>("_confirm").onClick.Invoke();
                Assert.That(_shop.IsPurchaseDialogOpen, Is.False);
                Assert.That(Field<Text>("_statusText").text, Is.EqualTo(After333Localization.T("shop.order_changed")));
                Assert.That(goldSoundPlays, Is.Zero, "Rejected stale order must not play GoldSound.");
            }
            finally
            {
                GoldSound.Played -= onPlayed;
            }
        }

        [Test]
        public void ShopStatus_AppliesPackLimitIndependentlyOfAdQuota_WhileOldServerStillCapsAtOne()
        {
            Session("ResourceGold", 165L);
            var pack = ShopSceneController.Product.CardPack;

            // Even if ad quota fields are 0/missing, MaxPackPurchaseCount still unlocks CardPack batch quantity.
            var packOnlyPascal = JsonUtility.FromJson<MeResponse>("{\"ShopStatus\":{\"MaxPackPurchaseCount\":100}}");
            Call("ApplyShopStatus", packOnlyPascal.ResolvedShopStatus);
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(5));
            Assert.That(_shop.RemainingDailyRewards, Is.Null);

            Call("ResetShopStatus");
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(1));

            var packOnlyCamel = JsonUtility.FromJson<MeResponse>("{\"shopStatus\":{\"maxPackPurchaseCount\":100}}");
            Call("ApplyShopStatus", packOnlyCamel.ResolvedShopStatus);
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(5));

            // Old server omitting ShopStatus keeps the 1-pack safety cap.
            var legacyMe = JsonUtility.FromJson<MeResponse>("{\"Wallet\":{\"ResourceGold\":165}}");
            Call("ApplyShopStatus", legacyMe.ResolvedShopStatus);
            Assert.That(_shop.GetPurchaseQuote(pack).Maximum, Is.EqualTo(1));
        }

        private CardPackPurchaseResponse PaidReceipt() => new CardPackPurchaseResponse
        {
            RequestId = _requestId,
            Account = new AuthAccountDto { Id = _owner },
            ResourceGoldCost = 33,
            Wallet = new WalletDto { ResourceGold = 33, Tickets = 7 },
            CardIds = new[] { "Skeleton", "Skeleton", "FireSpear", "RedDragon", "OrcBerserker", "ElfElder", "GaebangChief", "ManaCannon", "Meteor", "TrapReturn" }
        };

        private void Present(CardPackPurchaseResponse receipt)
        {
            PendingCardPackPresentation.Remember(_url, _owner, receipt.RequestId);
            Call("ShowPaidCardPack", receipt, _owner, _url);
            Call("RefreshUi");
        }
        private static void Session(string name, object value) => typeof(AccountSessionState).GetProperty(name).GetSetMethod(true).Invoke(null, new[] { value });
        private object Call(string name, params object[] arguments) => typeof(ShopSceneController).GetMethod(name, Hidden).Invoke(_shop, arguments);
        private T Field<T>(string name) => (T)typeof(ShopSceneController).GetField(name, Hidden).GetValue(_shop);
        private static void Advance(ShopCardPackRevealView view, float delta) => typeof(ShopCardPackRevealView).GetMethod("Advance", Hidden).Invoke(view, new object[] { delta });
        private static void AdField(RewardedTicketController ads, string name, object value) => typeof(RewardedTicketController).GetField(name, Hidden).SetValue(ads, value);
        private static T AdField<T>(RewardedTicketController ads, string name) => (T)typeof(RewardedTicketController).GetField(name, Hidden).GetValue(ads);
        private static Rect WorldRect(RectTransform rect)
        {
            Assert.That(rect, Is.Not.Null);
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(x => x.x), corners.Min(x => x.y), corners.Max(x => x.x), corners.Max(x => x.y));
        }
        private static void AssertInside(Rect container, Rect item, string name)
        {
            Assert.That(item.width, Is.GreaterThan(0), name);
            Assert.That(item.height, Is.GreaterThan(0), name);
            Assert.That(item.xMin, Is.GreaterThanOrEqualTo(container.xMin - .01f), name);
            Assert.That(item.xMax, Is.LessThanOrEqualTo(container.xMax + .01f), name);
            Assert.That(item.yMin, Is.GreaterThanOrEqualTo(container.yMin - .01f), name);
            Assert.That(item.yMax, Is.LessThanOrEqualTo(container.yMax + .01f), name);
        }
        private sealed class ReadyAd : IRewardedAdService
        {
            public event Action StateChanged { add { } remove { } }
            public event Action Rewarded { add { } remove { } }
            public event Action Closed { add { } remove { } }
            public bool IsReady => true;
            public bool IsShowing { get; set; }
            public string StatusMessage => "";
            public void Initialize(string appKey, string providerUserId, string rewardedAdUnitId) { }
            public bool TryShow(string placementName, string dynamicUserId, out string errorMessage) { errorMessage = ""; return true; }
        }
    }
}
