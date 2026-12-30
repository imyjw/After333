using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Ads;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Ads;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Shop;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    /// <summary>
    /// Shop Step 6 (AG-20261227-05) repeatable tests:
    /// ambient lantern/candle flicker, server-confirmed reward flight animations (single/multi/max/ad),
    /// strict deduplication & lifecycle cleanup, MerchantPanel/Buy/Ad preservation, and steady-state zero-alloc checks.
    /// </summary>
    public sealed class ShopStep6AnimationTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string AccountA = "shop-step6-account-a";
        private const string AccountB = "shop-step6-account-b";
        private const string TokenA = "shop-step6-token-a";
        private const string TokenB = "shop-step6-token-b";

        private readonly Dictionary<string, object> _savedSessionState = new Dictionary<string, object>();
        private string _httpOverrideKey;
        private bool _hadHttpOverride;
        private string _savedHttpOverride;
        private GameLanguage _savedLanguage;

        [SetUp]
        public void SetUp()
        {
            foreach (var property in typeof(AccountSessionState).GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (property.SetMethod != null)
                {
                    _savedSessionState[property.Name] = property.GetValue(null);
                }
            }

            _httpOverrideKey = Project333ClientProfile.ToScopedPlayerPrefsKey(
                Project333ServerEndpointSettings.HttpUrlPlayerPrefsKey);
            _hadHttpOverride = PlayerPrefs.HasKey(_httpOverrideKey);
            _savedHttpOverride = PlayerPrefs.GetString(_httpOverrideKey, string.Empty);
            _savedLanguage = After333Localization.CurrentLanguage;
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            AccountCredentialStore.SetStoreForTests(new InMemoryCredentialStore());
            EconomyConfigState.Reset();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [TearDown]
        public void TearDown()
        {
            TutorialRuntimeIsolation.CancelEntry();
            After333Localization.SetLanguage(_savedLanguage, persist: false);
            EconomyConfigState.Reset();

            foreach (var item in _savedSessionState)
            {
                typeof(AccountSessionState).GetProperty(item.Key)?.SetValue(null, item.Value);
            }

            _savedSessionState.Clear();
            AccountSessionState.ApplyPackInventory(Array.Empty<PackInventoryItemDto>());
            AccountCredentialStore.ResetStoreForTests();

            if (_hadHttpOverride) PlayerPrefs.SetString(_httpOverrideKey, _savedHttpOverride);
            else PlayerPrefs.DeleteKey(_httpOverrideKey);
            PlayerPrefs.Save();
        }

        // ---- 1. Ambient lights: 5 independent flicker zones, static background, missing art safe ----

        [Test]
        public void AmbientLights_FiveIndependentZonesFlickerWithoutMutatingDesign_AndMissingArtIsSafe()
        {
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                BindAccount("http://127.0.0.1:1", AccountA, TokenA, gold: 5000);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "RefreshUi");

                Assert.That(shop.BackgroundLightsImage, Is.Not.Null);
                var bgArt = shop.transform.Find("Background/ShopBackgroundArt")?.GetComponent<Image>();
                var originalBgColor = bgArt != null ? bgArt.color : Color.white;

                StepAnimations(shop, 0.016f);
                Assert.That(shop.AmbientLightZoneCount, Is.EqualTo(5),
                    "ShopBackgroundLights should animate 5 independent lantern/candle zones.");

                var views = (RawImage[])Get(shop, "_ambientLightViews");
                var alphasT1 = views.Select(v => v.color.a).ToArray();
                Assert.That(views.All(v => !v.raycastTarget), Is.True);
                Assert.That(alphasT1.Distinct().Count(), Is.GreaterThanOrEqualTo(3),
                    "Zones must use distinct phases/speeds rather than blinking in unison.");

                StepAnimations(shop, 0.35f);
                var alphasT2 = views.Select(v => v.color.a).ToArray();
                Assert.That(alphasT2.SequenceEqual(alphasT1), Is.False, "Ambient light alpha should animate over time.");
                Assert.That(alphasT2.All(a => a >= 0.72f && a <= 1.0f), Is.True, "Flicker amplitude must stay subtle.");
                if (bgArt != null) Assert.That(bgArt.color, Is.EqualTo(originalBgColor), "Background picture stays fixed.");

                // Missing lights sprite must never throw or block shop functionality.
                ResetAnimations(shop, true);
                shop.BackgroundLightsImage.sprite = null;
                Assert.DoesNotThrow(() => StepAnimations(shop, 0.05f));
                Assert.That(shop.AmbientLightZoneCount, Is.EqualTo(0));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 2. Confirmed single, multi (5), and max (100) purchases fly to exact wallet centers & pulse ----

        [UnityTest]
        public IEnumerator ConfirmedPurchases_SingleMultiAndMaxQuantity_FlyToExactWalletTargetsAndPulse()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 20000);
            AccountSessionState.ApplyPackInventory(new[] { new PackInventoryItemDto { PackId = "general_5", Quantity = 1 } });

            server.On("/wallet/purchase-ticket", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-ticket-1"),
                Replayed = false,
                TicketCount = 1,
                ResourceGoldCost = 3,
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 19997, Tickets = 4, Stardust = 2 }
            }));
            server.On("/shop/purchase-card-pack", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-pack-5"),
                Replayed = false,
                ResourceGoldCost = 165,
                PackId = "general_5",
                PackCount = 5,
                CardIds = Array.Empty<string>(),
                PackInventory = new[] { new { PackId = "general_5", Quantity = 6 } },
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 19832, Tickets = 4, Stardust = 2 }
            }));
            server.On("/me", _ => MockHttpResponse.Json(200, new
            {
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 19832, Tickets = 4, Stardust = 2 },
                CollectionSummary = new { OwnedCardKinds = 1, OwnedCards = Array.Empty<object>() },
                PackInventory = new[] { new { PackId = "general_5", Quantity = 6 } }
            }));
            server.On("/wallet/purchase-stardust", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-stardust-100"),
                Replayed = false,
                StardustCount = 100,
                ResourceGoldCost = 5000,
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 14832, Tickets = 4, Stardust = 102 }
            }));

            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                ConfigureShopForServer(shop, server.Url);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "CaptureDisplayContext");
                PrepareWorldSpaceCanvas(scene);
                Invoke(shop, "RefreshUi");
                // Allow batch packs (as /me?shop=1 would report).
                Set(shop, "_maxPackCount", 100);

                var wallet = Get<Text>(shop, "_accountText").GetComponent<AccountWalletView>();
                Assert.That(wallet.TicketIcon, Is.Not.Null);
                Assert.That(wallet.GeneralPackIcon, Is.Not.Null);
                Assert.That(wallet.StardustIcon, Is.Not.Null);

                // A) Single Ticket purchase (1 icon, +1 label, lands on TicketIcon).
                Invoke(shop, "PurchaseTickets", 1);
                yield return WaitUntil(() => !(bool)Get(shop, "_isBusy"));
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(1));
                Assert.That(shop.ActiveRewardLabelCount, Is.EqualTo(1));
                Assert.That(GetActiveLabelText(shop), Is.EqualTo("+1"));
                Assert.That(shop.IsRewardAnimationLayerBelowPurchaseDialog, Is.True);
                AssertAllAnimGraphicsNonRaycast(shop);

                // Step to arrival -> triggers pulse on TicketIcon, then completes & restores scale to Vector3.one.
                StepTotal(shop, 0.62f, 0.02f);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(wallet.TicketIcon.rectTransform.localScale.x, Is.GreaterThan(1.0f),
                    "TicketIcon should briefly pulse on arrival.");
                StepTotal(shop, 0.30f, 0.02f);
                Assert.That(wallet.TicketIcon.rectTransform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(shop.ActiveTargetPulseCount, Is.EqualTo(0));

                // B) Multi General Pack purchase (qty=5 -> max 3 icons, single +5 label, targets GeneralPackIcon).
                Invoke(shop, "PurchasePacks", 5);
                yield return WaitUntil(() => !(bool)Get(shop, "_isBusy"));
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(3), "Multi purchase caps flying icons at 3.");
                Assert.That(shop.ActiveRewardLabelCount, Is.EqualTo(1), "Actual quantity +N is shown only once.");
                Assert.That(GetActiveLabelText(shop), Is.EqualTo("+5"));
                Assert.That(AccountSessionState.GetUnopenedPackCount("general_5"), Is.EqualTo(6));

                StepTotal(shop, 0.72f, 0.02f);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(wallet.GeneralPackIcon.rectTransform.localScale.x, Is.GreaterThan(1.0f),
                    "GeneralPackIcon (not OpenPacksButton) should pulse on arrival.");
                StepTotal(shop, 0.30f, 0.02f);
                Assert.That(wallet.GeneralPackIcon.rectTransform.localScale, Is.EqualTo(Vector3.one));

                // C) Max Stardust purchase (qty=100 -> max 3 icons, single +100 label, targets StardustIcon).
                Invoke(shop, "PurchaseStardust", 100);
                yield return WaitUntil(() => !(bool)Get(shop, "_isBusy"));
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(3));
                Assert.That(shop.ActiveRewardLabelCount, Is.EqualTo(1));
                Assert.That(GetActiveLabelText(shop), Is.EqualTo("+100"));

                StepTotal(shop, 0.72f, 0.02f);
                Assert.That(wallet.StardustIcon.rectTransform.localScale.x, Is.GreaterThan(1.0f));
                StepTotal(shop, 0.30f, 0.02f);
                Assert.That(wallet.StardustIcon.rectTransform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                ClearPendingOperations(server.Url, AccountA);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 3. Non-confirmed, legacy instant-open, failed, recovery, language change & tutorial NEVER animate ----

        [UnityTest]
        public IEnumerator UnconfirmedLegacyFailedRecoveryRefreshAndTutorial_NeverPlayFlightAnimation()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 5000);

            var holdTicket = new ManualResetEventSlim(false);
            var ticketReceived = new ManualResetEventSlim(false);
            server.On("/wallet/purchase-ticket", _ =>
            {
                ticketReceived.Set();
                holdTicket.Wait(TimeSpan.FromSeconds(5));
                return MockHttpResponse.Json(409, new { error = new { code = "insufficient_resource_gold", message = "refused" } });
            });
            server.On("/shop/purchase-card-pack", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-legacy-open"),
                Replayed = false,
                ResourceGoldCost = 33,
                PackId = "",
                PackCount = 0,
                CardIds = new[] { "Goblin", "Goblin", "firebolt", "A-301", "Meteor" },
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 4967, Tickets = 3, Stardust = 2 }
            }));
            server.On("/me", _ => MockHttpResponse.Json(200, new
            {
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 4967, Tickets = 3, Stardust = 2 },
                CollectionSummary = new { OwnedCardKinds = 1, OwnedCards = Array.Empty<object>() },
                PackInventory = Array.Empty<object>()
            }));

            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                ConfigureShopForServer(shop, server.Url);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "CaptureDisplayContext");
                PrepareWorldSpaceCanvas(scene);
                Invoke(shop, "RefreshUi");

                // 1) ConfirmOrder / TryPurchase while HTTP is still in flight -> 0 animations before server confirms!
                shop.PurchaseTicketFromUi();
                Invoke(shop, "ConfirmOrder");
                var deadline = Time.realtimeSinceStartup + 5f;
                while (!ticketReceived.IsSet && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(ticketReceived.IsSet, Is.True);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "ConfirmOrder/TryPurchase must NEVER start flight before server confirmation.");

                // Server refuses with 409 -> still 0 animations!
                holdTicket.Set();
                yield return WaitUntil(() => !(bool)Get(shop, "_isBusy"));
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(shop.ActiveRewardLabelCount, Is.EqualTo(0));

                // 2) Legacy instant-open card pack receipt (IsInventoryPurchase == false) -> 0 inventory flights!
                Invoke(shop, "PurchasePacks", 1);
                yield return WaitUntil(() => !(bool)Get(shop, "_isBusy"));
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "Legacy instant-open card pack receipt must NOT trigger inventory flight.");
                Invoke(shop, "HideCardPack");

                // 3) Background operation recovery callback -> 0 flights!
                Invoke(shop, "OnOperationResolved", "ticket_purchase", "", true, null);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));

                // 4) Language switch & UI refresh -> 0 flights!
                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Invoke(shop, "RefreshUi");
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));

                // 5) Tutorial mode -> 0 flights even if TryPlayShopRewardGrantAnimation is invoked directly!
                TutorialRuntimeIsolation.RequestEntry(4);
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Ticket, "tut-1", 1, AccountA, TokenA, server.Url), Is.False);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                TutorialRuntimeIsolation.CancelEntry();
            }
            finally
            {
                holdTicket.Set();
                ClearPendingOperations(server.Url, AccountA);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 4. Duplicate requestId, rapid consecutive bursts, account switch, OnDisable cleanup ----

        [Test]
        public void DuplicateId_RapidBursts_AccountSwitchAndDisable_NeverDuplicateOrLeakState()
        {
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                const string url = "http://127.0.0.1:7333";
                ConfigureShopForServer(shop, url);
                BindAccount(url, AccountA, TokenA, gold: 5000);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "CaptureDisplayContext");
                PrepareWorldSpaceCanvas(scene);
                Invoke(shop, "RefreshUi");

                var wallet = Get<Text>(shop, "_accountText").GetComponent<AccountWalletView>();

                // Duplicate requestId plays only ONCE.
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Ticket, "dup-req-1", 2, AccountA, TokenA, url), Is.True);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(2));
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Ticket, "dup-req-1", 2, AccountA, TokenA, url), Is.False);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(2));

                // Rapid consecutive purchase with a new ID runs concurrently without compounding pulse scale.
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Ticket, "dup-req-2", 1, AccountA, TokenA, url), Is.True);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(3));
                StepTotal(shop, 0.65f, 0.02f);
                Assert.That(wallet.TicketIcon.rectTransform.localScale.x, Is.LessThanOrEqualTo(1.23f),
                    "Rapid arrivals must refresh pulse cleanly without compounding scale.");

                // Account switch in Update() immediately clears active animations and restores scale to Vector3.one.
                BindAccount(url, AccountB, TokenB, gold: 100);
                Invoke(shop, "Update");
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(shop.ActiveRewardLabelCount, Is.EqualTo(0));
                Assert.That(shop.ActiveTargetPulseCount, Is.EqualTo(0));
                Assert.That(wallet.TicketIcon.rectTransform.localScale, Is.EqualTo(Vector3.one));

                // Stale Account A grant cannot play while Account B is signed in.
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Stardust, "stale-a-1", 3, AccountA, TokenA, url), Is.False);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));

                // OnDisable cleans up mid-air flights and restores pulsed target scales.
                Assert.That(TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Stardust, "acct-b-1", 1, AccountB, TokenB, url), Is.True);
                StepTotal(shop, 0.60f, 0.02f);
                Invoke(shop, "OnDisable");
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(shop.ActiveTargetPulseCount, Is.EqualTo(0));
                Assert.That(wallet.StardustIcon.rectTransform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 5. Rewarded Ad: current visit granted plays once; rejected/failed/recovery/mismatch never play ----

        [UnityTest]
        public IEnumerator RewardedAd_CurrentVisitGrantedPlaysOnce_RejectedFailedAndPreviousRecoveryNeverPlay()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 100);
            var attemptCounter = 0;

            var attemptIds = new[]
            {
                "00000000-0000-4000-8000-000000000001",
                "00000000-0000-4000-8000-000000000002",
                "00000000-0000-4000-8000-000000000003",
                "00000000-0000-4000-8000-000000000004",
                "00000000-0000-4000-8000-000000000005"
            };
            server.On("/ads/rewarded-ticket/attempt", _ =>
            {
                var idx = Interlocked.Increment(ref attemptCounter);
                return MockHttpResponse.Json(200, new
                {
                    CanShow = true,
                    AttemptId = attemptIds[idx - 1],
                    DynamicUserId = "dyn-" + idx,
                    Placement = "shop_ticket",
                    RemainingDailyRewards = 9
                });
            });

            var mockAdService = new MockRewardedAdService();
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                ConfigureShopForServer(shop, server.Url);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "CaptureDisplayContext");
                PrepareWorldSpaceCanvas(scene);
                Invoke(shop, "RefreshUi");

                var adCtrl = shop.GetComponent<RewardedTicketController>();
                Set(adCtrl, "_shopSceneController", shop);
                Set(adCtrl, "_accountServerUrl", server.Url);
                Set(adCtrl, "_levelPlayAppKey", "test-app-key");
                Set(adCtrl, "_rewardedAdUnitId", "test-unit-id");
                Set(adCtrl, "_adService", mockAdService);
                Set(adCtrl, "_cancellation", new CancellationTokenSource());
                Set(adCtrl, "_providerUserId", "provider-test");

                // A) Previous visit recovery (attempt ID NOT shown during this shop visit) -> 0 flights!
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, new RewardedAdAttemptDto
                {
                    AttemptId = "00000000-0000-4000-8000-000000000099",
                    Status = "granted",
                    RewardTicketCount = 1,
                    RemainingDailyRewards = 9
                });
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "Recovered ad from a previous visit must only sync balance, never play flight animation.");

                // B) Display failure (TryShow returns false) -> clears tracked ID -> 0 flights!
                mockAdService.AllowShow = false;
                adCtrl.WatchRewardedAdFromUi();
                yield return WaitUntil(() => !(bool)Get(adCtrl, "_isRequestingAttempt"));
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, new RewardedAdAttemptDto
                {
                    AttemptId = attemptIds[0],
                    Status = "granted",
                    RewardTicketCount = 1,
                    RemainingDailyRewards = 9
                });
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "Failed TryShow must clear tracked attempt and never play flight.");

                // C) Shown in THIS shop visit -> server rejects -> 0 flights!
                mockAdService.AllowShow = true;
                adCtrl.WatchRewardedAdFromUi();
                yield return WaitUntil(() => !(bool)Get(adCtrl, "_isRequestingAttempt"));
                ClearPendingAd(server.Url, AccountA, attemptIds[1]);
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, new RewardedAdAttemptDto
                {
                    AttemptId = attemptIds[1],
                    Status = "rejected",
                    RewardTicketCount = 0,
                    RemainingDailyRewards = 9
                });
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));

                // D) Shown in THIS shop visit -> SDK Rewarded callback alone must NOT play flight!
                adCtrl.WatchRewardedAdFromUi();
                yield return WaitUntil(() => !(bool)Get(adCtrl, "_isRequestingAttempt"));
                // The first periodic UI tick may run after the user has already started an ad.
                Set(adCtrl, "_nextUiRefresh", 0f);
                Invoke(adCtrl, "Update");
                mockAdService.TriggerRewarded();
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "SDK Rewarded callback alone must NEVER start flight before server confirms granted.");
                ClearPendingAd(server.Url, AccountA, attemptIds[2]);
                var grantedDto = new RewardedAdAttemptDto
                {
                    AttemptId = attemptIds[2],
                    Status = "granted",
                    RewardTicketCount = 1,
                    RemainingDailyRewards = 8
                };
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, grantedDto);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(1),
                    "Current shop visit server-granted ad must play ticket flight.");
                Assert.That(GetActiveLabelText(shop), Is.EqualTo("+1"));

                // Duplicate callback for same attemptId -> 0 additional flights!
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, grantedDto);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(1),
                    "Duplicate HandleAdResolved callback must not replay flight.");

                StepTotal(shop, 0.90f, 0.02f);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0));
                Assert.That(shop.ActiveTargetPulseCount, Is.EqualTo(0));

                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, new RewardedAdAttemptDto
                {
                    AttemptId = "empty-reward", Status = "granted", RewardTicketCount = 0, RemainingDailyRewards = 8
                });
                Assert.That(shop.ActiveRewardFlightCount, Is.Zero);
                Assert.That(Get<string>(adCtrl, "_lastStatusMessage"), Is.EqualTo(After333Localization.T("ad.reward_not_granted")));
                After333Localization.SetLanguage(GameLanguage.English, false);
                Invoke(adCtrl, "HandleLanguageChanged", GameLanguage.English);
                Assert.That(Get<string>(adCtrl, "_lastStatusMessage"), Is.EqualTo(After333Localization.T("ad.reward_not_granted")));
                After333Localization.SetLanguage(GameLanguage.Korean, false);

                // E) Shown in THIS shop visit -> account changes before server confirms -> 0 flights!
                adCtrl.WatchRewardedAdFromUi();
                yield return WaitUntil(() => !(bool)Get(adCtrl, "_isRequestingAttempt"));
                ClearPendingAd(server.Url, AccountA, attemptIds[3]);
                BindAccount(server.Url, AccountB, TokenB, gold: 100);
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountB, new RewardedAdAttemptDto
                {
                    AttemptId = attemptIds[3],
                    Status = "granted",
                    RewardTicketCount = 1,
                    RemainingDailyRewards = 8
                });
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "Account switch before grant confirmation must never play flight for the new account.");

                // F) Legacy start-screen host (_shopSceneController == null) -> never plays shop flight!
                BindAccount(server.Url, AccountA, TokenA, gold: 100);
                var savedHost = Get(adCtrl, "_shopSceneController");
                Set(adCtrl, "_shopSceneController", null);
                adCtrl.WatchRewardedAdFromUi();
                yield return WaitUntil(() => !(bool)Get(adCtrl, "_isRequestingAttempt"));
                ClearPendingAd(server.Url, AccountA, attemptIds[4]);
                Invoke(adCtrl, "HandleAdResolved", server.Url, AccountA, new RewardedAdAttemptDto
                {
                    AttemptId = attemptIds[4],
                    Status = "granted",
                    RewardTicketCount = 1,
                    RemainingDailyRewards = 7
                });
                Set(adCtrl, "_shopSceneController", savedHost);
                Assert.That(shop.ActiveRewardFlightCount, Is.EqualTo(0),
                    "Non-shop host must never trigger shop reward flight.");
            }
            finally
            {
                foreach (var id in attemptIds) ClearPendingAd(server.Url, AccountA, id);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [UnityTest]
        public IEnumerator QuotaRefresh_AfterLoadFailure_ClearsOnlyTheObsoleteNotice()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 100);
            var calls = 0;
            server.On("/me", _ =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                    return MockHttpResponse.Json(503, new { error = new { code = "temporary_unavailable" } });
                return MockHttpResponse.Json(200, new
                {
                    Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                    Wallet = new { ResourceGold = 97, Tickets = 4, Stardust = 2 },
                    CollectionSummary = new { OwnedCardKinds = 1, OwnedCards = Array.Empty<object>() },
                    ShopStatus = new { DailyLimit = 10, RemainingDailyRewards = 7, SecondsUntilReset = 720, MaxPackPurchaseCount = 100 }
                });
            });
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                ConfigureShopForServer(shop, server.Url);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "CaptureDisplayContext");
                typeof(ShopSceneController).GetMethod("RefreshAccountFromServerAsync",
                    BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(shop, null);
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));
                var status = Get<Text>(shop, "_statusText");
                Assert.That(status.text, Is.EqualTo(After333Localization.T("shop.load_failed")));
                Set(shop, "_nextQuotaRefresh", 0d);
                Invoke(shop, "RefreshExpiredQuota");
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));
                Assert.That(shop.RemainingDailyRewards, Is.EqualTo(7));
                Assert.That(status.text, Is.Empty);

                var notice = After333Localization.Tf("shop.ticket_bought", 3, 1);
                Invoke(shop, "SetStatus", notice);
                Set(shop, "_nextQuotaRefresh", 0d);
                Invoke(shop, "RefreshExpiredQuota");
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));
                Assert.That(calls, Is.EqualTo(3));
                Assert.That(status.text, Is.EqualTo(notice));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [UnityTest]
        public IEnumerator OrderDialogConfirm_PlaysGoldSoundOncePerConfirmedProduct_AndMeShop1UnlocksCardPackQuantity()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 500);
            server.On("/me", _ => MockHttpResponse.Json(200, new
            {
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 500, Tickets = 3, Stardust = 1 },
                CollectionSummary = new { OwnedCardKinds = 1, OwnedCards = Array.Empty<object>() },
                PackInventory = new[] { new { PackId = "general_5", Quantity = 1 } },
                ShopStatus = new { DailyLimit = 10, RemainingDailyRewards = 8, SecondsUntilReset = 720, MaxPackPurchaseCount = 100 }
            }));
            server.On("/wallet/purchase-ticket", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-ticket-2"),
                Replayed = false,
                TicketCount = 2,
                ResourceGoldCost = 6,
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 494, Tickets = 5, Stardust = 1 }
            }));
            server.On("/shop/purchase-card-pack", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-pack-2"),
                Replayed = false,
                ResourceGoldCost = 66,
                PackId = "general_5",
                PackCount = 2,
                CardIds = Array.Empty<string>(),
                PackInventory = new[] { new { PackId = "general_5", Quantity = 3 } },
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 428, Tickets = 5, Stardust = 1 }
            }));
            server.On("/wallet/purchase-stardust", body => MockHttpResponse.Json(200, new
            {
                RequestId = ExtractRequestId(body, "req-stardust-2"),
                Replayed = false,
                StardustCount = 2,
                ResourceGoldCost = 100,
                Account = new { Id = AccountA, AccountKind = "registered", DisplayName = AccountA },
                Wallet = new { ResourceGold = 328, Tickets = 5, Stardust = 3 }
            }));

            var goldSoundPlays = 0;
            Action onPlayed = () => goldSoundPlays++;
            GoldSound.Played += onPlayed;
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                ConfigureShopForServer(shop, server.Url);
                Invoke(shop, "EnsureShopProducts");
                Invoke(shop, "BindButtons");
                Invoke(shop, "CaptureDisplayContext");
                PrepareWorldSpaceCanvas(scene);

                // Refresh /me?shop=1 from server -> unlocks CardPack batch quantity adjustment.
                typeof(ShopSceneController).GetMethod("RefreshAccountFromServerAsync",
                    BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(shop, null);
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));

                // 1) Ticket: main button plays 0, adjust +1 -> Confirm plays 1.
                shop.PurchaseTicketButton.onClick.Invoke();
                Assert.That(shop.IsPurchaseDialogOpen, Is.True);
                Assert.That(goldSoundPlays, Is.EqualTo(0));
                Get<Button>(shop, "_more").onClick.Invoke();
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(2));
                var menu = Project333.Runtime.Presentation.Settings.GlobalSettingsMenuController.EnsureForScene(scene);
                menu.EnsureEditableHierarchy();
                menu.OpenMenu();
                menu.CloseMenu();
                Assert.That(shop.IsPurchaseDialogOpen, Is.True, "Settings must preserve the open order.");
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(2), "Settings must preserve the selected quantity.");
                Assert.That(goldSoundPlays, Is.EqualTo(0));
                Get<Button>(shop, "_confirm").onClick.Invoke();
                Assert.That(goldSoundPlays, Is.EqualTo(1));
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));

                // 2) CardPack: /me?shop=1 unlocked quantity adjustment (-, +, Max); main/adjust plays 0 -> Confirm plays 1.
                shop.PurchaseCardPackButton.onClick.Invoke();
                Assert.That(shop.IsPurchaseDialogOpen, Is.True);
                Assert.That(Get<Button>(shop, "_more").interactable, Is.True, "CardPack + button must be enabled after /me?shop=1.");
                Assert.That(Get<Button>(shop, "_maximum").interactable, Is.True, "CardPack Max button must be enabled after /me?shop=1.");
                Get<Button>(shop, "_more").onClick.Invoke();
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(2));
                Get<Button>(shop, "_more").onClick.Invoke();
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(3));
                Get<Button>(shop, "_less").onClick.Invoke();
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(2));
                Assert.That(goldSoundPlays, Is.EqualTo(1));
                Get<Button>(shop, "_confirm").onClick.Invoke();
                Assert.That(goldSoundPlays, Is.EqualTo(2));
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));

                // 3) Stardust: main button plays 0, adjust +1 -> Confirm plays 1.
                shop.PurchaseStardustButton.onClick.Invoke();
                Assert.That(shop.IsPurchaseDialogOpen, Is.True);
                Get<Button>(shop, "_more").onClick.Invoke();
                Assert.That(Get<int>(shop, "_quantity"), Is.EqualTo(2));
                Assert.That(goldSoundPlays, Is.EqualTo(2));
                Get<Button>(shop, "_confirm").onClick.Invoke();
                Assert.That(goldSoundPlays, Is.EqualTo(3));
                yield return WaitUntil(() => !Get<bool>(shop, "_isBusy"));
            }
            finally
            {
                GoldSound.Played -= onPlayed;
                ClearPendingOperations(server.Url, AccountA);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 6. Merchant design preserved & steady-state StepShopAnimations allocates 0 managed bytes ----

        [Test]
        public void MerchantDesignPreserved_AndSteadyStateAnimationsAllocateZeroBytes()
        {
            var scene = OpenIsolatedScene("Assets/Shop_VSlice.unity");
            try
            {
                var shop = FindShop(scene);
                BindAccount("http://127.0.0.1:1", AccountA, TokenA, gold: 5000);
                Invoke(shop, "EnsureShopProducts");
                PrepareWorldSpaceCanvas(scene);
                Invoke(shop, "RefreshUi");

                // Verify CDX-20261227-02 MerchantPanel / MerchantBuy / MerchantAd sprites are preserved intact.
                var ticketPanel = shop.transform.Find("TicketProductPanel")?.GetComponent<Image>();
                var packPanel = shop.transform.Find("CardPackProductPanel")?.GetComponent<Image>();
                var stardustPanel = shop.transform.Find("StardustProductPanel")?.GetComponent<Image>();
                var adPanel = shop.transform.Find("RewardedTicketProductPanel")?.GetComponent<Image>();
                Assert.That(ticketPanel?.sprite?.name, Is.EqualTo("MerchantPanel"));
                Assert.That(packPanel?.sprite?.name, Is.EqualTo("MerchantPanel"));
                Assert.That(stardustPanel?.sprite?.name, Is.EqualTo("MerchantPanel"));
                Assert.That(adPanel?.sprite?.name, Is.EqualTo("MerchantPanel"));
                Assert.That(shop.PurchaseTicketButton?.image?.sprite?.name, Is.EqualTo("MerchantBuy"));
                Assert.That(shop.PurchaseCardPackButton?.image?.sprite?.name, Is.EqualTo("MerchantBuy"));
                Assert.That(shop.PurchaseStardustButton?.image?.sprite?.name, Is.EqualTo("MerchantBuy"));
                Assert.That(shop.WatchRewardedAdButton?.image?.sprite?.name, Is.EqualTo("MerchantAd"));

                // Warm up ambient zones & flight pools once.
                StepAnimations(shop, 0.016f);
                TryPlayGrant(shop,
                    ShopSceneController.ShopRewardGrantKind.Ticket, "warmup-1", 3, AccountA, TokenA, shop.GetType()
                        .GetProperty("AccountServerUrl", PrivateInstance).GetValue(shop).ToString());
                StepAnimations(shop, 0.016f);

                // Measure 60 steady frames of ambient lights + active 3-icon flight + label update -> 0 GC bytes.
                var stepDelegate = (Action<float>)Delegate.CreateDelegate(
                    typeof(Action<float>), shop,
                    typeof(ShopSceneController).GetMethod("StepShopAnimations", PrivateInstance));
                GC.Collect();
                var beforeBytes = GC.GetTotalMemory(false);
                for (var f = 0; f < 60; f++)
                {
                    stepDelegate(0.016f);
                }
                var allocated = GC.GetTotalMemory(false) - beforeBytes;
                Assert.That(allocated, Is.EqualTo(0L),
                    "Steady-state ambient lights and pooled reward flights must avoid per-frame allocations.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- Helpers ----

        private static Scene OpenIsolatedScene(string assetPath)
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (string.Equals(SceneManager.GetSceneAt(i).path, assetPath, StringComparison.OrdinalIgnoreCase))
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    break;
                }
            }

            return EditorSceneManager.OpenScene(assetPath, OpenSceneMode.Additive);
        }

        private static ShopSceneController FindShop(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ShopSceneController>(true)).Single();

        private static void PrepareWorldSpaceCanvas(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (!canvas.isRootCanvas) continue;
                    canvas.renderMode = RenderMode.WorldSpace;
                    var rt = (RectTransform)canvas.transform;
                    rt.localScale = Vector3.one;
                    rt.sizeDelta = new Vector2(1920f, 1080f);
                    rt.ForceUpdateRectTransforms();
                }
            }
            Canvas.ForceUpdateCanvases();
        }

        private static void ConfigureShopForServer(ShopSceneController shop, string serverUrl)
        {
            Project333ServerEndpointSettings.SaveHttpUrlOverride(serverUrl);
            Set(shop, "_accountServerUrl", serverUrl);
        }

        private static void BindAccount(string serverUrl, string accountId, string token, long gold)
        {
            AccountSessionState.BindServerEndpoint(serverUrl);
            AccountSessionState.ApplyGoogleAuthResponse(new GoogleAuthResponse
            {
                SessionToken = token,
                RefreshToken = token + "-refresh",
                Account = new AuthAccountDto { Id = accountId, AccountKind = "registered", DisplayName = accountId },
                Wallet = new WalletDto { ResourceGold = gold, Tickets = 3, Stardust = 2 }
            });
        }

        private static void StepAnimations(ShopSceneController shop, float dt) =>
            Invoke(shop, "StepShopAnimations", dt);

        private static void ResetAnimations(ShopSceneController shop, bool clearHistory) =>
            Invoke(shop, "ResetShopAnimations", clearHistory);

        private static bool TryPlayGrant(
            ShopSceneController shop,
            ShopSceneController.ShopRewardGrantKind kind,
            string grantId,
            int amount,
            string owner,
            string token,
            string url) =>
            (bool)Invoke(shop, "TryPlayShopRewardGrantAnimation", kind, grantId, amount, owner, token, url);

        private static void ClearPendingAd(string url, string owner, string attemptId)
        {
            var pendingType = typeof(AccountSessionState).Assembly.GetType(
                "Project333.Runtime.Application.Accounts.PendingRewardedAd");
            pendingType?.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?.Invoke(null, new object[] { url, owner, attemptId });
        }

        private static void ClearPendingOperations(string url, string owner)
        {
            PendingCardPackPresentation.Clear(url, owner, PendingCardPackPresentation.GetRequestId(url, owner));
            foreach (var opType in new[] { "ticket_purchase", "stardust_purchase", ServerShopClient.OperationType })
            {
                if (PendingAccountOperation.HasPending(url, opType))
                {
                    using var op = PendingAccountOperation.Begin(url, opType);
                    op.Complete(op.RequestId, owner);
                }
            }
        }

        private static string ExtractRequestId(string jsonBody, string fallback)
        {
            if (string.IsNullOrWhiteSpace(jsonBody)) return fallback;
            try
            {
                var parsed = JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonBody);
                if (parsed != null)
                {
                    if (parsed.TryGetValue("RequestId", out var pascal) && pascal != null && !string.IsNullOrWhiteSpace(pascal.ToString()))
                        return pascal.ToString();
                    if (parsed.TryGetValue("requestId", out var camel) && camel != null && !string.IsNullOrWhiteSpace(camel.ToString()))
                        return camel.ToString();
                }
            }
            catch { }
            return fallback;
        }

        private static void StepTotal(ShopSceneController shop, float seconds, float step)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                StepAnimations(shop, step);
                elapsed += step;
            }
        }

        private static string GetActiveLabelText(ShopSceneController shop)
        {
            if (shop.RewardAnimationLayer == null) return string.Empty;
            foreach (var text in shop.RewardAnimationLayer.GetComponentsInChildren<Text>(false))
            {
                if (text.gameObject.activeSelf && !string.IsNullOrEmpty(text.text)) return text.text;
            }
            return string.Empty;
        }

        private static void AssertAllAnimGraphicsNonRaycast(ShopSceneController shop)
        {
            if (shop.RewardAnimationLayer == null) return;
            foreach (var graphic in shop.RewardAnimationLayer.GetComponentsInChildren<Graphic>(true))
            {
                Assert.That(graphic.raycastTarget, Is.False, $"Animation graphic {graphic.name} must not block input.");
            }
        }

        private static IEnumerator WaitUntil(Func<bool> predicate, float timeoutSeconds = 10f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Timed out waiting for async shop operation.");
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, PrivateInstance).SetValue(target, value);

        private static object Get(object target, string field) =>
            target.GetType().GetField(field, PrivateInstance).GetValue(target);

        private static T Get<T>(object target, string field) => (T)Get(target, field);

        private static object Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, PrivateInstance).Invoke(target, args);

        private sealed class MockRewardedAdService : IRewardedAdService
        {
            public bool AllowShow = true;
            public bool IsReady => true;
            public bool IsShowing => false;
            public string StatusMessage => string.Empty;
            public event Action StateChanged;
            public event Action Rewarded;
            public event Action Closed;
            public void Initialize(string appKey, string userId, string adUnitId) { }
            public void TriggerRewarded() { Rewarded?.Invoke(); Closed?.Invoke(); }
            public bool TryShow(string placementName, string dynamicUserId, out string errorMessage)
            {
                if (AllowShow) { errorMessage = string.Empty; StateChanged?.Invoke(); return true; }
                errorMessage = "ad_not_ready";
                return false;
            }
        }

        private sealed class InMemoryCredentialStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "ShopStep6MemoryStore";
            public bool IsSecure => false;
            public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
            public bool TrySetString(string key, string value) { _values[key] = value; return true; }
            public bool TryDeleteKey(string key) { _values.Remove(key); return true; }
            public void Flush() { }
        }

        private sealed class MockHttpResponse
        {
            public int StatusCode;
            public string Body;
            public static MockHttpResponse Json(int code, object payload) =>
                new MockHttpResponse { StatusCode = code, Body = JsonConvert.SerializeObject(payload) };
        }

        private sealed class MockHttpServer : IDisposable
        {
            private readonly TcpListener _listener;
            private readonly ConcurrentDictionary<string, Func<string, MockHttpResponse>> _routes =
                new ConcurrentDictionary<string, Func<string, MockHttpResponse>>(StringComparer.OrdinalIgnoreCase);
            private readonly CancellationTokenSource _cts = new CancellationTokenSource();

            public string Url { get; }

            public MockHttpServer()
            {
                _listener = new TcpListener(IPAddress.Loopback, 0);
                _listener.Start();
                Url = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port;
                _ = Task.Run(AcceptLoopAsync);
            }

            public void On(string path, Func<string, MockHttpResponse> handler) => _routes[path] = handler;

            private async Task AcceptLoopAsync()
            {
                while (!_cts.IsCancellationRequested)
                {
                    TcpClient client;
                    try { client = await _listener.AcceptTcpClientAsync(); }
                    catch { break; }
                    _ = Task.Run(() => HandleClientAsync(client));
                }
            }

            private async Task HandleClientAsync(TcpClient client)
            {
                using (client)
                {
                    try
                    {
                        using var stream = client.GetStream();
                        var raw = new List<byte>(2048);
                        var buffer = new byte[2048];
                        var headerEnd = -1;
                        var contentLength = 0;

                        while (headerEnd < 0)
                        {
                            var read = await stream.ReadAsync(buffer, 0, buffer.Length);
                            if (read <= 0) return;
                            for (var i = 0; i < read; i++) raw.Add(buffer[i]);
                            headerEnd = FindHeaderEnd(raw);
                        }

                        var headerText = Encoding.ASCII.GetString(raw.ToArray(), 0, headerEnd);
                        var lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                        var firstParts = lines[0].Split(' ');
                        var path = firstParts.Length > 1 ? firstParts[1] : "/";
                        var queryIdx = path.IndexOf('?');
                        if (queryIdx >= 0) path = path.Substring(0, queryIdx);

                        foreach (var line in lines)
                        {
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) &&
                                int.TryParse(line.Substring("Content-Length:".Length).Trim(), out var parsed))
                                contentLength = parsed;
                        }

                        var bodyStart = headerEnd + 4;
                        while (raw.Count - bodyStart < contentLength)
                        {
                            var read = await stream.ReadAsync(buffer, 0, buffer.Length);
                            if (read <= 0) break;
                            for (var i = 0; i < read; i++) raw.Add(buffer[i]);
                        }

                        var body = contentLength > 0 && raw.Count >= bodyStart + contentLength
                            ? Encoding.UTF8.GetString(raw.ToArray(), bodyStart, contentLength)
                            : string.Empty;

                        var response = _routes.TryGetValue(path, out var handler)
                            ? handler(body)
                            : MockHttpResponse.Json(404, new { error = new { code = "route_not_mocked" } });

                        var payload = Encoding.UTF8.GetBytes(response.Body ?? string.Empty);
                        var header = Encoding.ASCII.GetBytes(
                            "HTTP/1.1 " + response.StatusCode + " Mock\r\n" +
                            "Content-Type: application/json\r\n" +
                            "Content-Length: " + payload.Length + "\r\n" +
                            "Connection: close\r\n\r\n");
                        await stream.WriteAsync(header, 0, header.Length);
                        if (payload.Length > 0) await stream.WriteAsync(payload, 0, payload.Length);
                    }
                    catch { }
                }
            }

            private static int FindHeaderEnd(List<byte> bytes)
            {
                for (var i = 0; i <= bytes.Count - 4; i++)
                {
                    if (bytes[i] == 13 && bytes[i + 1] == 10 && bytes[i + 2] == 13 && bytes[i + 3] == 10) return i;
                }
                return -1;
            }

            public void Dispose()
            {
                _cts.Cancel();
                try { _listener.Stop(); } catch { }
                _cts.Dispose();
            }
        }
    }
}
