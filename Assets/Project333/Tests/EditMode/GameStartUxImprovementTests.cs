using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261208-07: start-screen UX fixes (saved login kept on outages, Korean
    // error text, connection overlay, player account card, cover background,
    // wallet shortcut, back key and editor dirty churn).
    public sealed class GameStartUxImprovementTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<string, string> _preferences = new Dictionary<string, string>();
        private readonly List<Object> _created = new List<Object>();
        private GameObject _owner;
        private GameStartSceneController _start;
        private AccountLoginGateView _gate;

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(DailyDungeonSessionState).GetFields(HiddenStatic).Where(f => !f.IsInitOnly && !f.IsLiteral))
                _savedSession[field] = field.GetValue(null);
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
            foreach (var raw in new[] { Project333ServerEndpointSettings.HttpUrlPlayerPrefsKey,
                         Project333ServerEndpointSettings.BattleWebSocketUrlPlayerPrefsKey, "Project333.AccountKind" })
            {
                var key = Project333ClientProfile.ToScopedPlayerPrefsKey(raw);
                _preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }

            Project333ServerEndpointSettings.ClearOverrides();
            AccountCredentialStore.SetStoreForTests(new MemoryStore());
            AccountSessionState.ClearSavedSession();
            AccountSessionState.SetAutomaticGoogleSignInSuppressed(true);
            TutorialRuntimeIsolation.CancelEntry();
        }

        [TearDown]
        public void TearDown()
        {
            if (_start != null) _start.GetType().GetMethod("OnDisable", Hidden).Invoke(_start, null);
            if (_owner != null) Object.DestroyImmediate(_owner);
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            AccountCredentialStore.ResetStoreForTests();
            foreach (var item in _savedSession) item.Key.SetValue(null, item.Value);
            _savedSession.Clear();
            foreach (var item in _preferences)
                if (item.Value == null) PlayerPrefs.DeleteKey(item.Key); else PlayerPrefs.SetString(item.Key, item.Value);
            _preferences.Clear();
            PlayerPrefs.Save();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [Test]
        public void RequestFailure_SeparatesTemporaryOutagesFromRejectedCredentials()
        {
            Assert.That(AccountRequestFailure.IsTransient(new AccountHttpException("x", 0, "")), Is.True);
            Assert.That(AccountRequestFailure.IsTransient(new AccountHttpException("x", 503, "db_not_configured")), Is.True);
            Assert.That(AccountRequestFailure.IsTransient(new TimeoutException()), Is.True);
            Assert.That(AccountRequestFailure.IsTransient(new AggregateException(new TimeoutException())), Is.True);
            Assert.That(AccountRequestFailure.IsTransient(new AccountHttpException("x", 401, "invalid_refresh_token")), Is.False);
            Assert.That(AccountRequestFailure.IsTransient(new AccountHttpException("x", 400, "invalid_game_id")), Is.False);
            Assert.That(AccountRequestFailure.IsTransient(new InvalidOperationException("Refresh response did not include a complete token pair.")), Is.False);
            Assert.That(AccountRequestFailure.Classify(new AccountHttpException("x", 401, "")),
                Is.EqualTo(AccountRequestFailureKind.CredentialRejected));
            Assert.That(AccountHttpException.TryReadErrorCode("{\"Error\":{\"Code\":\"game_id_taken\",\"Message\":\"m\"}}"),
                Is.EqualTo("game_id_taken"));
            Assert.That(AccountHttpException.TryReadErrorCode("not json"), Is.Empty);
        }

        [Test]
        public void ErrorMessages_ArePlayerFacingKorean_WithoutRawHttpText()
        {
            var raw = "HTTP request failed: 409 HTTP/1.1 409 Conflict {\"Error\":{\"Code\":\"google_identity_taken\"}}";
            var taken = AccountErrorMessages.Describe(
                new AccountHttpException(raw, 409, "google_identity_taken"), AccountErrorContext.Google);
            Assert.That(taken, Is.EqualTo("이 Google 계정은 이미 다른 계정에 연결되어 있습니다."));
            Assert.That(AccountErrorMessages.Describe(new AccountHttpException(raw, 0, ""), AccountErrorContext.Google),
                Is.EqualTo(AccountErrorMessages.ServerUnreachable));
            Assert.That(AccountErrorMessages.Describe(new TimeoutException("t"), AccountErrorContext.RunStart),
                Is.EqualTo(AccountErrorMessages.ServerTimeout));
            Assert.That(AccountErrorMessages.Describe(new AccountHttpException(raw, 401, "invalid_refresh_token"), AccountErrorContext.Restore),
                Is.EqualTo(AccountErrorMessages.SessionExpired));
            foreach (var context in (AccountErrorContext[])Enum.GetValues(typeof(AccountErrorContext)))
            {
                var unknown = AccountErrorMessages.Describe(new InvalidOperationException(raw), context);
                Assert.That(unknown, Does.Not.Contain("HTTP").And.Not.Contain("{"), context.ToString());
                Assert.That(unknown, Is.Not.Empty);
            }
        }

        [UnityTest]
        public IEnumerator Restore_SavedSession_ReadsSuccessfulStatusOnlyOnce()
        {
            using var server = new RouteServer();
            server.Route("GET /server/status", () => (200, "{\"Status\":\"Ok\"}"));
            server.Route("GET /me", () => (200, "{\"Account\":{\"Id\":\"restore-fixture\"}}"));
            server.Route("GET /account/consent", () => (200, "{\"IsCurrent\":false}"));
            server.Route("GET /account/profile", () => (200, "{\"NicknameRequired\":true}"));
            server.Route("GET /account/onboarding", () => (200, "{\"Status\":\"NotStarted\"}"));
            CreateStart();
            Configure(server.Url);
            SetSession("SessionToken", "local-fixture");
            SetSession("AccountId", "restore-fixture");
            Invoke(_start, "StartAccountRestoreIfNeeded");
            yield return WaitFor(() => !(bool)Get(_start, "_isAuthenticating"), 10f);

            Assert.That(Get(_start, "_isAuthenticating"), Is.False);
            CollectionAssert.AreEquivalent(new[] { "GET /server/status", "GET /me", "GET /account/consent",
                "GET /account/profile", "GET /account/onboarding" }, server.Requests);
            Assert.That(_gate.IsConsentOnlyMode, Is.True);
            Assert.That(Get(_start, "_nicknameRequired"), Is.True);
        }

        [UnityTest]
        public IEnumerator Restore_WhenServerUnreachable_KeepsRefreshTokenAndShowsConnectionOverlay()
        {
            CreateStart();
            Configure(ClosedLoopbackUrl());
            SetSession("RefreshToken", "saved-refresh-token");
            Invoke(_start, "EnsureStartConnectionOverlay");
            Invoke(_start, "StartAccountRestoreIfNeeded");
            yield return WaitFor(() => !(bool)Get(_start, "_isAuthenticating"), 25f);

            Assert.That(AccountSessionState.RefreshToken, Is.EqualTo("saved-refresh-token"),
                "A connection failure must not delete the saved login.");
            Assert.That(_start.IsServerUnreachable, Is.True);
            Assert.That(Get(_start, "_authFailed"), Is.False);
            Assert.That(_gate.gameObject.activeSelf, Is.False, "The overlay, not the login gate, covers a saved login.");
            var overlay = (StartConnectionOverlay)Get(_start, "_connectionOverlay");
            Assert.That(overlay.IsRequested, Is.True);
            Assert.That(overlay.TitleText, Is.EqualTo("서버에 연결할 수 없습니다"));
            Assert.That(overlay.DetailText, Does.Contain("자동으로 다시 연결"));
            Assert.That((float)Get(_start, "_nextServerRetryRealtime"), Is.GreaterThan(Time.unscaledTime));
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.False);
        }

        [UnityTest]
        public IEnumerator Restore_WhenServerRejectsRefreshToken_ClearsSavedLogin()
        {
            using var server = new RouteServer();
            server.Route("GET /server/status", () => (200, "{\"Status\":\"Ok\"}"));
            server.Route("POST /auth/refresh", () => (401, "{\"Error\":{\"Code\":\"invalid_refresh_token\",\"Message\":\"x\"}}"));
            CreateStart();
            Configure(server.Url);
            SetSession("RefreshToken", "rejected-refresh-token");
            Invoke(_start, "EnsureStartConnectionOverlay");
            Invoke(_start, "StartAccountRestoreIfNeeded");
            yield return WaitFor(() => !(bool)Get(_start, "_isAuthenticating"), 25f);

            Assert.That(server.Requests, Does.Contain("POST /auth/refresh"));
            Assert.That(AccountSessionState.RefreshToken, Is.Empty);
            Assert.That(_start.IsServerUnreachable, Is.False);
            Assert.That(_gate.gameObject.activeSelf, Is.True);
            Assert.That(((StartConnectionOverlay)Get(_start, "_connectionOverlay")).IsRequested, Is.False);
        }

        [UnityTest]
        public IEnumerator NoSavedLogin_ServerDown_ExplainsOnGateAndRecoversByItself()
        {
            var available = false;
            using var server = new RouteServer();
            server.Route("GET /server/status", () => available ? (200, "{\"Status\":\"Ok\"}") : (503, "{\"Error\":{\"Code\":\"db_not_configured\"}}"));
            CreateStart();
            Configure(server.Url);
            Invoke(_start, "EnsureStartConnectionOverlay");
            Invoke(_start, "StartAccountRestoreIfNeeded");
            yield return WaitFor(() => !(bool)Get(_start, "_isAuthenticating"), 25f);

            Assert.That(_start.IsServerUnreachable, Is.True);
            Assert.That(_gate.gameObject.activeSelf, Is.True, "Without a saved login the gate stays usable.");
            Assert.That(Get(_start, "_accountLoginGateStatus"), Is.EqualTo(AccountErrorMessages.ServerUnavailable));
            Assert.That(((Text)Get(_gate, "_googleButtonLabel")).text, Is.EqualTo("서버 연결 대기 중"));
            Assert.That(((StartConnectionOverlay)Get(_start, "_connectionOverlay")).IsRequested, Is.False);

            available = true;
            Set(_start, "_nextServerRetryRealtime", 0f);
            Invoke(_start, "UpdateServerReconnect");
            yield return WaitFor(() => !_start.IsServerUnreachable, 25f);
            Assert.That(_start.IsServerUnreachable, Is.False);
            Assert.That(Get(_start, "_accountLoginGateStatus"), Does.Contain("로그인해주세요"));
            Assert.That(server.Requests.Count(r => r == "GET /server/status"), Is.GreaterThanOrEqualTo(2));
            Assert.That(server.Requests.Any(r => r.StartsWith("POST", StringComparison.Ordinal)), Is.False,
                "A gate-only retry never restores tokens or signs in.");
        }

        [Test]
        public void OrdinaryAccountCheck_ShowsNoConnectingDialog_AndKeepsKnownCard()
        {
            // User decision 2026-12-08: no "connecting" dialog on start or when returning from a scene.
            CreateStart();
            SetSession("SessionToken", "returning-session");
            SetSession("AccountId", "returning-account");
            SetSession("DisplayName", "테스터");
            Invoke(_start, "EnsureStartConnectionOverlay");
            Set(_start, "_isAuthenticating", true);
            Invoke(_start, "RefreshUi");

            Assert.That(((StartConnectionOverlay)Get(_start, "_connectionOverlay")).IsRequested, Is.False);
            Assert.That((string)Invoke(_start, "BuildAccountInfoText"), Does.StartWith("테스터\n"));
            Set(_start, "_isAuthenticating", false);
        }

        [Test]
        public void AccountCard_ShowsNameAndRunProgress_NotServerDiagnostics()
        {
            CreateStart();
            SetSession("SessionToken", "card-session");
            SetSession("DisplayName", "테스터");
            SetSession("ActiveRunId", Guid.NewGuid().ToString("D"));
            SetSession("ActiveRunStatus", "ready");
            SetSession("ActiveDeckId", Guid.NewGuid().ToString("D"));
            SetSession("ActiveRunWins", 12);
            SetSession("ActiveRunLosses", 1);

            var text = (string)Invoke(_start, "BuildAccountInfoText");
            Assert.That(text, Is.EqualTo("테스터"));
            Assert.That(text, Does.Not.Contain("진행 중인 런").And.Not.Contain("Server").And.Not.Contain("Active Run"));
            Assert.That((string)Invoke(_start, "BuildRunSummaryText"), Is.EqualTo("진행 중인 런 · 12승 1패"),
                "Profile modal summary remains intact.");

            Set(_start, "_showDevelopmentSmokePanel", true);
            Assert.That((string)Invoke(_start, "BuildAccountInfoText"), Does.Contain("Server:"),
                "Diagnostics remain available behind the development switch.");
        }

        [Test]
        public void CoverCrop_KeepsBackgroundAspectOnWideAndTallScreens()
        {
            var wide = CoverImageMeshEffect.CalculateCoverCrop(new Vector2(2400f, 1080f), new Vector2(2752f, 1536f));
            Assert.That(wide.width, Is.EqualTo(1f));
            Assert.That(wide.height, Is.EqualTo((2752f / 1536f) / (2400f / 1080f)).Within(0.0001f));
            Assert.That(wide.yMax, Is.EqualTo(1f).Within(0.0001f), "The top of the art is never cropped.");
            Assert.That(wide.yMin, Is.GreaterThan(0f), "Only the bottom is cut on a wide screen.");
            var tablet = CoverImageMeshEffect.CalculateCoverCrop(new Vector2(2048f, 1536f), new Vector2(2752f, 1536f));
            Assert.That(tablet.height, Is.EqualTo(1f));
            Assert.That(tablet.width, Is.EqualTo((2048f / 1536f) / (2752f / 1536f)).Within(0.0001f));
            Assert.That(tablet.center.x, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void CoverEffect_CropsUvsInsteadOfStretching()
        {
            var texture = Track(new Texture2D(20, 10));
            var sprite = Track(Sprite.Create(texture, new Rect(0f, 0f, 20f, 10f), new Vector2(0.5f, 0.5f), 100f));
            var go = Track(new GameObject("CoverImage", typeof(RectTransform), typeof(Image)));
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(40f, 10f); // 4:1 target, 2:1 source → top half of the art is shown
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            var effect = go.AddComponent<CoverImageMeshEffect>();
            using var vh = new VertexHelper();
            var r = rect.rect;
            foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) })
                vh.AddVert(new Vector3(p.x, p.y), Color.white, Vector4.zero);
            effect.ModifyMesh(vh);
            var vertex = new UIVertex();
            vh.PopulateUIVertex(ref vertex, 0);
            Assert.That(vertex.uv0.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(vertex.uv0.y, Is.EqualTo(0.5f).Within(0.0001f));
            vh.PopulateUIVertex(ref vertex, 2);
            Assert.That(vertex.uv0.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(vertex.uv0.y, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void WalletShortcut_TapOpensShop_HoldShowsNamesWithoutTap()
        {
            var wallet = Track(new GameObject("WalletPanel", typeof(RectTransform), typeof(Image)));
            var taps = 0;
            var shortcut = WalletShortcut.Attach((RectTransform)wallet.transform, () => "게임 티켓 3장 · 골드 1,234", () => taps++);
            Assert.That(wallet.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(wallet.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            var data = new PointerEventData(null);

            shortcut.OnPointerDown(data);
            shortcut.OnPointerUp(data);
            shortcut.OnPointerClick(data);
            Assert.That(taps, Is.EqualTo(1));
            Assert.That(shortcut.IsTooltipVisible, Is.False);

            shortcut.OnPointerDown(data);
            shortcut.ShowTooltip(); // what a 0.4 s hold does
            Assert.That(shortcut.IsTooltipVisible, Is.True);
            Assert.That(shortcut.TooltipLabel, Is.EqualTo("게임 티켓 3장 · 골드 1,234"));
            shortcut.OnPointerUp(data);
            shortcut.OnPointerClick(data);
            Assert.That(taps, Is.EqualTo(1), "Releasing a hold is not a tap.");
            Assert.That(shortcut.IsTooltipVisible, Is.False);
        }

        [Test]
        public void ActualStartScene_BackClosesGiftInboxBeforeOpeningMenu_AndValidationDoesNotDirty()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var start = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true)).Single();
                // The first pass may migrate an older saved scene (e.g. remove the Game ID login
                // controls, 2026-12-09). Validating again must change nothing.
                var materialize = start.GetType().GetMethod("MaterializeMissingStartUiObjects", Hidden);
                materialize.Invoke(start, null);
                var changeField = typeof(GameStartSceneController).GetField("_editorAuthoringChangeCount", HiddenStatic);
                var changes = (int)changeField.GetValue(null);
                var components = start.GetComponentsInChildren<Component>(true).Length;
                materialize.Invoke(start, null);
                Assert.That((int)changeField.GetValue(null), Is.EqualTo(changes), "Re-validating must not report a change.");
                Assert.That(start.GetComponentsInChildren<Component>(true).Length, Is.EqualTo(components));

                var gift = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GiftInboxController>(true)).Single();
                var menu = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
                Set(menu, "_sceneName", "GameStart_VSlice");
                var menuRoot = (RectTransform)Get(menu, "_modalRoot");
                menuRoot.gameObject.SetActive(false);
                ((RectTransform)Get(gift, "_modalRoot")).gameObject.SetActive(true);
                Assert.That(gift.IsOpen, Is.True);

                Invoke(menu, "HandleSceneBackNavigation");
                Assert.That(gift.IsOpen, Is.False);
                Assert.That(menuRoot.gameObject.activeSelf, Is.False, "The first back press only closes the inbox.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(1920, 1)]
        [TestCase(1440, 0)]
        [TestCase(2340, 2)]
        public void MenuDetails_TracksSessionWithoutSpendingTickets(int width, int tickets)
        {
            var originalLanguage = After333Localization.CurrentLanguage;
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            var run = Guid.NewGuid().ToString("D");
            var account = "menu-fixture";
            var endpoint = string.Empty;
            try
            {
                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                SetSession("AccountId", account);
                SetSession("SessionToken", "offline-fixture");
                SetSession("DisplayName", "별빛기사");
                SetSession("Tickets", tickets);
                SetSession("ResourceGold", 12345L);
                DailyDungeonSessionState.EnsureAccountScope(account);
                var daily = new DailyDungeonStatusResponse
                {
                    RewardKind = DailyDungeonClient.RewardStardust, AttemptLimit = 3, RemainingAttempts = 2
                };
                DailyDungeonSessionState.ApplyStatus(daily);
                AccountSessionState.ApplyPackInventory(new[] { new PackInventoryItemDto { PackId = "general_5", Quantity = 5 } });
                var scripts = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var start = scripts.OfType<GameStartSceneController>().Single();
                var settings = scripts.OfType<GlobalSettingsMenuController>().Single();
                var gifts = scripts.OfType<GiftInboxController>().Single();
                Set(settings, "_sceneName", scene.name);
                settings.EnsureEditableHierarchy();
                settings.CloseMenu();
                Invoke(settings, "StyleStartGear");
                gifts.EnsureEditableHierarchy();
                gifts.Close();
                Invoke(gifts, "StyleStartGift");
                Set(start, "_hasLoadedSavedAccountCredentials", true);
                Invoke(start, "InitializeStartUi");
                start.EnsureAccountProfileTapTarget();
                start.RefreshUiFromExternalState();
                endpoint = (string)typeof(GameStartSceneController).GetProperty("AccountServerUrl", Hidden).GetValue(start);
                var logo = start.GetComponentInChildren<StartTitleLogo>(true);
                logo.EnableAmbience();
                logo.EnableAmbience();
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Assert.That(logo.LogoImage.material.shader.name, Is.EqualTo("Project333/UI/TitleEmbers"));
                Assert.That(logo.LogoRect.childCount, Is.EqualTo(4));
                var main = (Button)Get(start, "_startGameButton");
                var animator = main.GetComponent<StartIconButtonAnimator>();
                Assert.That(main.interactable, Is.True);
                Assert.That((bool)Invoke(start, "CanStartGame"), Is.False);
                Assert.That(animator.NormalSprite.name, Is.EqualTo("StartIcon_StartGame_Normal"));
                Assert.That(((Text)Get(start, "_cardPacksButtonLabel")).text, Is.EqualTo("카드팩"));
                Assert.That(((Text)Get(start, "_cardPacksCountBadgeLabel")).text, Is.EqualTo("5"));
                Assert.That(((Text)Get(start, "_dailyDungeonButtonLabel")).text, Is.EqualTo("요일 던전\n별의 조각 · 2/3"));
                Assert.That(start.transform.Find("TutorialEntryCanvas/TutorialButton/Book").GetComponent<Image>().sprite, Is.Not.Null);
                var plus = settings.transform.Find("SafeAreaRoot/WalletPanel/ShopPlus");
                Assert.That(plus.GetComponent<Image>().raycastTarget, Is.False);
                var wallet = plus.parent.GetComponent<WalletShortcut>();
                wallet.OnPointerDown(new PointerEventData(null));
                Assert.That(plus.localScale.x, Is.LessThan(1f));
                wallet.OnPointerUp(new PointerEventData(null));
                Assert.That(plus.localScale, Is.EqualTo(Vector3.one));

                start.StartGameFromUi();
                Assert.That(start.IsTicketDialogOpen, Is.True);
                Assert.That(((Text)Get(start, "_ticketTitle")).text, Is.EqualTo("게임 티켓이 부족합니다."));
                Assert.That(((Text)Get(start, "_ticketBalance")).text, Is.EqualTo($"보유 티켓 {tickets}장 / 필요 티켓 3장"));
                Assert.That(((Text)Get(start, "_ticketHint")).text, Is.EqualTo("상점에서 티켓을 구매하거나\n요일 던전에 도전할 수 있습니다"));
                var dialog = (RectTransform)Get(start, "_ticketDialog");
                CollectionAssert.AreEqual(new[] { "상점으로", "요일 던전", "닫기" },
                    dialog.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text));
                CaptureMenu(scene, logo, width, "tickets");
                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(((Text)Get(start, "_ticketTitle")).text, Is.EqualTo("Not enough game tickets."));
                dialog.Find("Panel/Close").GetComponent<Button>().onClick.Invoke();
                Assert.That(start.IsTicketDialogOpen, Is.False);
                start.StartGameFromUi();
                Invoke(settings, "HandleSceneBackNavigation");
                Assert.That(start.IsTicketDialogOpen, Is.False);
                // Exercise both callbacks without loading a new scene into the EditMode test runner.
                foreach (var route in new[] { ("Shop", "_shopSceneName"), ("Daily", "_draftSceneName") })
                {
                    start.StartGameFromUi();
                    var destination = (string)Get(start, route.Item2);
                    Assert.That(UnityEngine.Application.CanStreamedLevelBeLoaded(destination), Is.True, destination);
                    Set(start, route.Item2, "MissingSceneForMenuTest");
                    dialog.Find("Panel/" + route.Item1).GetComponent<Button>().onClick.Invoke();
                    Set(start, route.Item2, destination);
                    Assert.That(start.IsTicketDialogOpen, Is.False);
                }
                Assert.That(AccountSessionState.Tickets, Is.EqualTo(tickets));
                start.StartGameFromUi();
                Set(start, "_isAuthenticating", true);
                start.RefreshUiFromExternalState();
                Assert.That(start.IsTicketDialogOpen, Is.False);
                Assert.That(main.interactable, Is.False);
                Set(start, "_isAuthenticating", false);
                SetSession("Tickets", 3);
                start.RefreshUiFromExternalState();
                Assert.That((bool)Invoke(start, "CanStartGame"), Is.True);
                CaptureMenu(scene, logo, width, "ready");

                SetSession("Tickets", 0);
                SetSession("ActiveRunId", run);
                SetSession("ActiveRunStatus", "drafting");
                start.RefreshUiFromExternalState();
                Assert.That(animator.NormalSprite.name, Is.EqualTo("StartIcon_Draft_Normal"));
                Assert.That(((Text)Get(start, "_accountInfoText")).text, Does.Contain("0/33"));
                Assert.That((bool)Invoke(start, "CanStartGame"), Is.True);
                CaptureMenu(scene, logo, width, "draft");
                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                SetSession("ActiveRunStatus", "ready");
                SetSession("ActiveDeckId", "deck");
                SetSession("ActiveRunWins", 12);
                SetSession("ActiveRunLosses", 1);
                SetSession("ActiveRunOutcomeHistory", "WWLWWWWWWWWWW");
                daily.RemainingAttempts = 0;
                start.RefreshUiFromExternalState();
                Assert.That(animator.NormalSprite.name, Is.EqualTo("StartIcon_Continue_Normal"));
                var accountPanel = (RectTransform)Get(start, "_accountInfoPanel");
                Assert.That(accountPanel.Find("RunProgress"), Is.Null, "Progress bar and 3 loss pips are removed.");
                var historyRoot = (RectTransform)Get(start, "_runHistoryRoot");
                Assert.That(historyRoot.gameObject.activeSelf, Is.True);
                Assert.That(((Text)Get(start, "_accountInfoText")).text, Does.Not.Contain("진행 중인 런"));
                var r0 = historyRoot.Find("Result0").GetComponent<Image>();
                var r1 = historyRoot.Find("Result1").GetComponent<Image>();
                var r2 = historyRoot.Find("Result2").GetComponent<Image>();
                var r12 = historyRoot.Find("Result12").GetComponent<Image>();
                Assert.That(r0.sprite, Is.SameAs(r1.sprite), "1st and 2nd are wins (green star).");
                Assert.That(r0.sprite, Is.Not.SameAs(r2.sprite), "3rd is loss (red X).");
                Assert.That(r2.rectTransform.anchoredPosition.x, Is.GreaterThan(r1.rectTransform.anchoredPosition.x));
                Assert.That(r12.gameObject.activeSelf, Is.True);
                var panelWidth = accountPanel.rect.width > 1f ? accountPanel.rect.width : 560f;
                var expectedContentCenterX = 101f + (panelWidth - 101f - 55f) * 0.5f;
                var rowMidX = (r0.rectTransform.anchoredPosition.x + r12.rectTransform.anchoredPosition.x) * 0.5f;
                Assert.That(rowMidX, Is.EqualTo(expectedContentCenterX).Within(0.5f),
                    "Run history markers must be horizontally centered inside the account panel content area.");
                Assert.That(r0.rectTransform.anchoredPosition.x - r0.rectTransform.sizeDelta.x * 0.5f, Is.GreaterThanOrEqualTo(101f),
                    "Centered markers must stay clear of the left profile icon.");
                Assert.That(r12.rectTransform.anchoredPosition.x + r12.rectTransform.sizeDelta.x * 0.5f, Is.LessThanOrEqualTo(panelWidth - 55f),
                    "Centered markers must stay clear of the right chevron.");
                Assert.That(((Image)Get(start, "_dailyDoneMark")).gameObject.activeSelf, Is.True);
                Assert.That(start.DailyDungeonButton.interactable, Is.True);
                Assert.That(((Text)Get(start, "_dailyDungeonButtonLabel")).text, Does.Contain("오늘 도전 완료"));
                CaptureMenu(scene, logo, width, "continue");

                // Also verify centering for a short history (2 markers) and a 2-row history (20 markers).
                SetSession("ActiveRunWins", 1);
                SetSession("ActiveRunLosses", 1);
                SetSession("ActiveRunOutcomeHistory", "WL");
                start.RefreshUiFromExternalState();
                var shortMidX = (historyRoot.Find("Result0").GetComponent<RectTransform>().anchoredPosition.x +
                                 historyRoot.Find("Result1").GetComponent<RectTransform>().anchoredPosition.x) * 0.5f;
                Assert.That(shortMidX, Is.EqualTo(expectedContentCenterX).Within(0.5f));

                SetSession("ActiveRunWins", 18);
                SetSession("ActiveRunLosses", 2);
                SetSession("ActiveRunOutcomeHistory", new string('W', 18) + "LL");
                start.RefreshUiFromExternalState();
                var row0MidX = (historyRoot.Find("Result0").GetComponent<RectTransform>().anchoredPosition.x +
                                historyRoot.Find("Result17").GetComponent<RectTransform>().anchoredPosition.x) * 0.5f;
                var row1MidX = (historyRoot.Find("Result18").GetComponent<RectTransform>().anchoredPosition.x +
                                historyRoot.Find("Result19").GetComponent<RectTransform>().anchoredPosition.x) * 0.5f;
                Assert.That(row0MidX, Is.EqualTo(expectedContentCenterX).Within(0.5f));
                Assert.That(row1MidX, Is.EqualTo(expectedContentCenterX).Within(0.5f));
                Assert.That(historyRoot.Find("Result18").GetComponent<RectTransform>().anchoredPosition.y,
                    Is.LessThan(historyRoot.Find("Result0").GetComponent<RectTransform>().anchoredPosition.y));

                SetSession("ActiveRunId", string.Empty);
                SetSession("LatestRunId", run);
                SetSession("LatestRunStatus", "completed");
                SetSession("LatestRunRewardClaimedAt", string.Empty);
                AccountSessionState.ApplyPackInventory(null);
                start.RefreshUiFromExternalState();
                Assert.That(animator.NormalSprite.name, Is.EqualTo("RewardChestClosed"));
                Assert.That(((RectTransform)Get(start, "_cardPacksCountBadge")).gameObject.activeSelf, Is.False);
                CaptureMenu(scene, logo, width, "claim");
                PendingRunRewardPresentation.Remember(endpoint, account, run);
                SetSession("LatestRunRewardClaimedAt", "2026-12-23T12:00:00Z");
                start.RefreshUiFromExternalState();
                Assert.That(animator.NormalSprite.name, Is.EqualTo("RewardChestOpen"));
                Assert.That((bool)Invoke(start, "CanStartGame"), Is.True);
                CaptureMenu(scene, logo, width, "review");
            }
            finally
            {
                if (!string.IsNullOrEmpty(endpoint)) PendingRunRewardPresentation.Clear(endpoint, account, run);
                EditorSceneManager.CloseScene(scene, true);
                After333Localization.SetLanguage(originalLanguage, persist: false);
                DailyDungeonSessionState.EnsureAccountScope(string.Empty);
                AccountSessionState.ApplyPackInventory(null);
            }
        }

        [Test]
        public void SettingsGearButton_UsesCustomSettingsSpriteAndStartFrameAcrossAllSupportedScenes()
        {
            var scenePaths = new[]
            {
                "Assets/GameStart_VSlice.unity",
                "Assets/Draft_VSlice.unity",
                "Assets/DeckBuilding_VSlice.unity",
                "Assets/Battle_VSlice.unity",
                "Assets/OwnedCards_VSlice.unity",
                "Assets/Shop_VSlice.unity",
                "Assets/CardPackOpening_VSlice.unity"
            };

            foreach (var scenePath in scenePaths)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    var settings = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<GlobalSettingsMenuController>(true))
                        .Single();
                    Set(settings, "_sceneName", scene.name);
                    Set(settings, "_tutorialPracticeLoaded", scenePath.EndsWith("Shop_VSlice.unity", StringComparison.Ordinal));
                    settings.EnsureEditableHierarchy();
                    Invoke(settings, "StyleStartGear");
                    Invoke(settings, "StyleStartGear");

                    var gearButton = (Button)Get(settings, "_gearButton");
                    var gearIcon = (Image)Get(settings, "_gearIcon");
                    Assert.IsNotNull(gearButton, scenePath);
                    Assert.IsNotNull(gearIcon, scenePath);

                    Assert.IsNotNull(gearIcon.sprite, scenePath);
                    Assert.That(gearIcon.sprite.name, Is.EqualTo("Settings"), scenePath);
                    Assert.That(gearIcon.sprite.texture.width, Is.GreaterThanOrEqualTo(256), scenePath);
                    Assert.That(gearIcon.sprite.texture.height, Is.GreaterThanOrEqualTo(256), scenePath);
                    Assert.That(gearIcon.preserveAspect, Is.True, scenePath);
                    Assert.That(gearIcon.raycastTarget, Is.False, scenePath);
                    Assert.That(gearIcon.color, Is.EqualTo(Color.white), scenePath);
                    Assert.That(gearIcon.rectTransform.offsetMin, Is.EqualTo(new Vector2(14f, 14f)), scenePath);
                    Assert.That(gearIcon.rectTransform.offsetMax, Is.EqualTo(new Vector2(-14f, -14f)), scenePath);

                    var plate = gearButton.image;
                    Assert.IsNotNull(plate, scenePath);
                    Assert.That(plate.sprite, Is.EqualTo(Project333.Runtime.Presentation.PackOpening.CardPackRoundedUiSprites.RoundedRect), scenePath);
                    Assert.That(plate.type, Is.EqualTo(Image.Type.Sliced), scenePath);
                    Assert.That((Color32)plate.color, Is.EqualTo(new Color32(23, 32, 51, 223)), scenePath);

                    var rimCount = 0;
                    Transform rimTransform = null;
                    for (var i = 0; i < gearButton.transform.childCount; i++)
                    {
                        var child = gearButton.transform.GetChild(i);
                        if (string.Equals(child.name, "StartRim", StringComparison.Ordinal))
                        {
                            rimCount++;
                            rimTransform = child;
                        }
                    }

                    Assert.That(rimCount, Is.EqualTo(1), scenePath);
                    Assert.IsNotNull(rimTransform, scenePath);
                    var rimImage = rimTransform.GetComponent<Image>();
                    Assert.IsNotNull(rimImage, scenePath);
                    Assert.That(rimImage.sprite, Is.EqualTo(Project333.Runtime.Presentation.PackOpening.CardPackRoundedUiSprites.RoundedBorder), scenePath);
                    Assert.That(rimImage.type, Is.EqualTo(Image.Type.Sliced), scenePath);
                    Assert.That(rimImage.raycastTarget, Is.False, scenePath);
                    Assert.That(rimTransform.GetSiblingIndex(), Is.EqualTo(0), scenePath);
                    Assert.That(gearIcon.transform.GetSiblingIndex(), Is.GreaterThan(rimTransform.GetSiblingIndex()), scenePath);

                    Assert.That(gearButton.transition, Is.EqualTo(Selectable.Transition.ColorTint), scenePath);
                    Assert.That(gearButton.colors.pressedColor, Is.EqualTo(new Color(.6f, .72f, .9f)), scenePath);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void CaptureMenu(UnityEngine.SceneManagement.Scene scene, StartTitleLogo logo, int width, string state)
        {
            var directory = Environment.GetEnvironmentVariable("AFTER333_MENU_CAPTURE_DIR");
            if (string.IsNullOrEmpty(directory)) return;
            System.IO.Directory.CreateDirectory(directory);
            const int height = 1080;
            var camera = new GameObject("StartMenuCamera").AddComponent<Camera>();
            var target = new RenderTexture(width, height, 24);
            var previous = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                camera.transform.position = new Vector3(0, 0, -1000);
                camera.orthographic = true;
                camera.orthographicSize = height / 2f;
                camera.farClipPlane = 2000;
                camera.targetTexture = target;
                foreach (var canvas in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>(true)))
                {
                    if (canvas.isRootCanvas)
                    {
                        if (canvas.TryGetComponent<CanvasScaler>(out var scaler)) scaler.enabled = false;
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.planeDistance = 100;
                        var rect = (RectTransform)canvas.transform;
                        rect.localScale = Vector3.one;
                        rect.sizeDelta = new Vector2(width, height);
                        rect.anchoredPosition3D = Vector3.zero;
                    }
                    canvas.worldCamera = camera;
                }
                Canvas.ForceUpdateCanvases();
                logo.Layout();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, $"{state}-{width}.png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(target);
            }
        }

        private void CreateStart()
        {
            _owner = new GameObject("UxImprovementStart");
            _start = _owner.AddComponent<GameStartSceneController>();
            var gate = new GameObject("AccountLoginGateCanvas", typeof(RectTransform));
            gate.transform.SetParent(_owner.transform, false);
            _gate = gate.AddComponent<AccountLoginGateView>();
            _gate.EnsureEditableHierarchy();
            Set(_start, "_accountLoginGate", _gate);
            Set(_start, "_hasLoadedSavedAccountCredentials", true);
            Set(_start, "_useServerAccount", true);
            Set(_start, "_showDevelopmentSmokePanel", false);
        }

        private void Configure(string url)
        {
            Set(_start, "_accountServerUrl", url);
            Project333ServerEndpointSettings.SaveHttpUrlOverride(url);
            AccountSessionState.BindServerEndpoint(url);
        }

        private static string ClosedLoopbackUrl()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }

        private void SetSession(string property, object value)
        {
            var field = typeof(AccountSessionState).GetField("<" + property + ">k__BackingField", HiddenStatic);
            Assert.IsNotNull(field, property);
            field.SetValue(null, value);
        }

        private T Track<T>(T item) where T : Object
        {
            _created.Add(item);
            return item;
        }

        private static IEnumerator WaitFor(Func<bool> ready, float seconds)
        {
            var limit = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < limit) yield return null;
        }

        private static void Set(object owner, string name, object value) =>
            owner.GetType().GetField(name, Hidden).SetValue(owner, value);
        private static object Get(object owner, string name) => owner.GetType().GetField(name, Hidden).GetValue(owner);
        private static object Invoke(object owner, string name) => owner.GetType().GetMethod(name, Hidden).Invoke(owner, null);

        private sealed class MemoryStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "Start UX test";
            public bool IsSecure => false;
            public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
            public bool TrySetString(string key, string value) { _values[key] = value; return true; }
            public bool TryDeleteKey(string key) { _values.Remove(key); return true; }
            public void Flush() { }
        }

        // Minimal loopback HTTP server: reads the whole request (headers + body) before
        // answering so the client never sees a reset instead of the intended status.
        private sealed class RouteServer : IDisposable
        {
            private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Dictionary<string, Func<(int Code, string Body)>> _routes =
                new Dictionary<string, Func<(int, string)>>();
            private readonly List<string> _requests = new List<string>();
            public string Url { get; }
            public IReadOnlyList<string> Requests { get { lock (_requests) return _requests.ToArray(); } }

            public RouteServer()
            {
                _listener.Start();
                Url = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        while (true) { var client = await _listener.AcceptTcpClientAsync(); _ = Serve(client); }
                    }
                    catch (ObjectDisposedException) { }
                    catch (SocketException) { }
                    catch (InvalidOperationException) { }
                });
            }

            public void Route(string key, Func<(int Code, string Body)> handler) => _routes[key] = handler;

            private async Task Serve(TcpClient client)
            {
                try
                {
                    using (client)
                    using (var stream = client.GetStream())
                    {
                        var buffer = new byte[16384];
                        var total = 0;
                        var headerEnd = -1;
                        var contentLength = 0;
                        while (true)
                        {
                            var read = await stream.ReadAsync(buffer, total, buffer.Length - total);
                            if (read <= 0) break;
                            total += read;
                            var text = Encoding.ASCII.GetString(buffer, 0, total);
                            if (headerEnd < 0)
                            {
                                headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                                if (headerEnd >= 0)
                                {
                                    foreach (var line in text.Substring(0, headerEnd).Split('\n'))
                                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                            int.TryParse(line.Substring(15).Trim(), out contentLength);
                                }
                            }

                            if (headerEnd >= 0 && total >= headerEnd + 4 + contentLength) break;
                        }

                        var firstLine = Encoding.ASCII.GetString(buffer, 0, total).Split('\n')[0].Trim();
                        var parts = firstLine.Split(' ');
                        var key = parts.Length >= 2 ? parts[0] + " " + parts[1] : firstLine;
                        lock (_requests) _requests.Add(key);
                        var (code, body) = _routes.TryGetValue(key, out var handler) ? handler() : (404, "{}");
                        var payload = Encoding.UTF8.GetBytes(body);
                        var reason = code == 200 ? "OK" : code == 401 ? "Unauthorized" : code == 503 ? "Service Unavailable" : "Error";
                        var header = Encoding.ASCII.GetBytes($"HTTP/1.1 {code} {reason}\r\nContent-Type: application/json\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
                        await stream.WriteAsync(header, 0, header.Length);
                        await stream.WriteAsync(payload, 0, payload.Length);
                        await stream.FlushAsync();
                    }
                }
                catch (ObjectDisposedException) { }
                catch (SocketException) { }
                catch (System.IO.IOException) { }
            }

            public void Dispose() => _listener.Stop();
        }
    }
}
