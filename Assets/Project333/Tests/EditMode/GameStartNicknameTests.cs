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
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261210-01: required nickname window, menu blocking, server round trip, account panel
    // player code and the settings-menu nickname change (30-day cooldown).
    public sealed class GameStartNicknameTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private const string ProfileRequired =
            "{\"Nickname\":\"\",\"NicknameRequired\":true,\"PlayerCode\":\"ABCD2345\",\"NicknameChangeAvailableAtUtc\":\"\",\"NicknameChangeCooldownDays\":30,\"NicknameEnforced\":false}";
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<string, string> _preferences = new Dictionary<string, string>();
        private readonly List<Object> _created = new List<Object>();
        private GameStartSceneController _start;

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
            foreach (var key in new[]
                     {
                         Project333ClientProfile.ToScopedPlayerPrefsKey(Project333ServerEndpointSettings.HttpUrlPlayerPrefsKey),
                         Project333ClientProfile.ToScopedPlayerPrefsKey(Project333ServerEndpointSettings.BattleWebSocketUrlPlayerPrefsKey)
                     })
            {
                _preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }

            AccountCredentialStore.SetStoreForTests(new MemoryStore());
            AccountSessionState.ClearSavedSession();
            TutorialRuntimeIsolation.CancelEntry();
            GameStartSceneController.ResetNicknameSessionCache();
            typeof(GameStartSceneController).GetField("_consentVerifiedKey", HiddenStatic).SetValue(null, string.Empty);
        }

        [TearDown]
        public void TearDown()
        {
            if (_start != null) _start.GetType().GetMethod("OnDisable", Hidden).Invoke(_start, null);
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            AccountCredentialStore.ResetStoreForTests();
            foreach (var item in _savedSession) item.Key.SetValue(null, item.Value);
            _savedSession.Clear();
            typeof(AccountSessionState).GetField("_playerCode", HiddenStatic).SetValue(null, string.Empty);
            typeof(AccountSessionState).GetField("_playerCodeAccountId", HiddenStatic).SetValue(null, string.Empty);
            foreach (var item in _preferences)
                if (item.Value == null) PlayerPrefs.DeleteKey(item.Key); else PlayerPrefs.SetString(item.Key, item.Value);
            _preferences.Clear();
            PlayerPrefs.Save();
            GameStartSceneController.ResetNicknameSessionCache();
            typeof(GameStartSceneController).GetField("_consentVerifiedKey", HiddenStatic).SetValue(null, string.Empty);
        }

        [Test]
        public void View_ChecksRulesLocally_AndAsksOnceMoreBeforeSending()
        {
            var view = CreateView();
            var sent = new List<string>();
            var cancelled = 0;
            view.Bind(sent.Add, () => cancelled++);
            view.Open(false, string.Empty, string.Empty);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(Field<Text>(view, "_titleText").text, Is.EqualTo(NicknameSetupView.SetupTitle));
            Assert.That(Field<Button>(view, "_secondaryButton").gameObject.activeSelf, Is.False, "The required window has no cancel.");
            Assert.That(Field<InputField>(view, "_input").characterLimit, Is.EqualTo(NicknameRules.MaxLength));

            view.SetInputText("닉 네임");
            view.PressConfirm();
            Assert.That(view.IsAwaitingConfirmation, Is.False);
            Assert.That(view.StatusText, Does.Contain("한글, 영문, 숫자"));
            Assert.That(sent, Is.Empty);

            view.SetInputText("  용사A1 ");
            Assert.That(Field<Text>(view, "_counterText").text, Is.EqualTo("4/10"));
            view.PressConfirm();
            Assert.That(view.IsAwaitingConfirmation, Is.True);
            Assert.That(view.StatusText, Does.Contain("'용사A1'"));
            Assert.That(view.StatusText, Does.Contain("30일"));
            Assert.That(Field<Text>(view, "_confirmButtonLabel").text, Is.EqualTo(NicknameSetupView.FinalConfirmButtonText));
            Assert.That(Field<Text>(view, "_secondaryButtonLabel").text, Is.EqualTo(NicknameSetupView.RetryButtonText));
            view.PressSecondary();
            Assert.That(view.IsAwaitingConfirmation, Is.False, "다시 입력 returns to editing.");
            Assert.That(cancelled, Is.Zero);

            view.PressConfirm();
            view.SetInputText("용사A2");
            Assert.That(view.IsAwaitingConfirmation, Is.False, "Editing the text cancels the pending confirmation.");
            view.PressConfirm();
            view.PressConfirm();
            Assert.That(sent, Is.EqualTo(new[] { "용사A2" }));

            view.PressSuggest();
            Assert.That(NicknameRules.TryNormalize(view.InputText, out _, out _, out _), Is.True, "Suggestions follow the rules.");
        }

        [Test]
        public void View_ChangeMode_ShowsCurrentNicknameAndCode_RejectsSameName_AndCancels()
        {
            var view = CreateView();
            var cancelled = 0;
            view.Bind(_ => { }, () => cancelled++);
            view.Open(true, "용사A1", "ABCD2345");
            Assert.That(Field<Text>(view, "_titleText").text, Is.EqualTo(NicknameSetupView.ChangeTitle));
            Assert.That(Field<Text>(view, "_descriptionText").text, Does.Contain("용사A1").And.Contain("#ABCD2345"));
            Assert.That(Field<Button>(view, "_secondaryButton").gameObject.activeSelf, Is.True);
            Assert.That(Field<Text>(view, "_secondaryButtonLabel").text, Is.EqualTo(NicknameSetupView.CancelButtonText));

            view.SetInputText("용사A1");
            view.PressConfirm();
            Assert.That(view.StatusText, Is.EqualTo("현재 닉네임과 같습니다."));
            view.ShowError("서버 오류");
            view.Open(true, "용사A1", "ABCD2345");
            Assert.That(view.StatusText, Is.EqualTo("서버 오류"), "A UI refresh keeps the error on screen.");
            view.PressSecondary();
            Assert.That(cancelled, Is.EqualTo(1));
        }

        [Test]
        public void SignedInWithoutNickname_ShowsWindow_AfterConsent_AndBlocksTheMenu()
        {
            CreateStart();
            SignIn("nickname-account");
            Set(_start, "_nicknameRequired", true);
            Set(_start, "_consentRequired", true);
            Invoke(_start, "RefreshUi");
            Assert.That(_start.NicknameSetupView == null || !_start.NicknameSetupView.IsVisible, Is.True,
                "Consent comes first; the nickname window waits.");

            Set(_start, "_consentRequired", false);
            Invoke(_start, "RefreshUi");
            Assert.That(_start.NicknameSetupView, Is.Not.Null);
            Assert.That(_start.NicknameSetupView.IsVisible, Is.True);
            Assert.That(_start.NicknameSetupView.IsChangeMode, Is.False);
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.False);
            Assert.That(Invoke(_start, "BuildStatusText"), Is.EqualTo(GameStartSceneController.NicknameRequiredStatus));
            Assert.That(_start.IsNicknameChosen, Is.False, "No settings change button before the first nickname.");

            Set(_start, "_nicknameRequired", false);
            Invoke(_start, "RefreshUi");
            Assert.That(_start.NicknameSetupView.IsVisible, Is.False);
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.True);
        }

        [UnityTest]
        public IEnumerator ProfileRefresh_ThenSubmit_StoresNicknameAndShowsPlayerCode()
        {
            using var server = new RouteServer();
            server.Route("GET /account/profile", () => (200, ProfileRequired));
            server.Route("POST /account/nickname", () => (200,
                "{\"Nickname\":\"용사A1\",\"NicknameRequired\":false,\"PlayerCode\":\"ABCD2345\",\"NicknameChangeAvailableAtUtc\":\"2099-01-01T00:00:00.0000000+00:00\",\"NicknameChangeCooldownDays\":30,\"NicknameEnforced\":false}"));
            CreateStart();
            Configure(server.Url);
            SignIn("nickname-account");
            SetSession("DisplayName", NicknameRules.Placeholder);
            yield return SettleEditorRefresh();

            var refresh = (Task)typeof(GameStartSceneController).GetMethod("RefreshNicknameRequirementAsync", Hidden)
                .Invoke(_start, new object[] { new GuestAuthClient(server.Url), CancellationToken.None });
            yield return WaitFor(() => refresh.IsCompleted, 20f);
            Assert.That(refresh.IsFaulted, Is.False, refresh.Exception?.ToString());
            Assert.That(_start.IsNicknameRequired, Is.True);
            Assert.That(AccountSessionState.PlayerCode, Is.EqualTo("ABCD2345"));
            Invoke(_start, "RefreshUi");
            Assert.That(_start.NicknameSetupView.IsVisible, Is.True);
            Assert.That(Field<Text>(_start, "_accountInfoText").text, Does.StartWith("닉네임 미설정"));

            var submit = _start.SubmitNicknameAsync("용사A1");
            yield return WaitFor(() => submit.IsCompleted, 20f);
            Assert.That(server.Bodies.Any(body => body.Contains("용사A1")), Is.True, "The nickname is sent to the server.");
            Assert.That(_start.IsNicknameRequired, Is.False);
            Assert.That(AccountSessionState.DisplayName, Is.EqualTo("용사A1"));
            Assert.That(_start.NicknameSetupView.IsVisible, Is.False);
            var panel = Field<Text>(_start, "_accountInfoText");
            Assert.That(panel.text, Does.StartWith("용사A1 ").And.Contain("#ABCD2345"));
            Assert.That(panel.supportRichText, Is.True, "The player code is drawn smaller and dimmer.");
            Assert.That(_start.IsNicknameChosen, Is.True);

            // Back on the start screen later: the confirmed nickname is not fetched again.
            var requestsBefore = server.Requests.Count;
            var again = (Task)typeof(GameStartSceneController).GetMethod("RefreshNicknameRequirementAsync", Hidden)
                .Invoke(_start, new object[] { new GuestAuthClient(server.Url), CancellationToken.None });
            yield return WaitFor(() => again.IsCompleted, 20f);
            Assert.That(server.Requests.Count, Is.EqualTo(requestsBefore));
        }

        [UnityTest]
        public IEnumerator Submit_RejectedByServer_ShowsKoreanReason_AndStaysRequired()
        {
            using var server = new RouteServer();
            server.Route("POST /account/nickname", () => (400, "{\"Error\":{\"Code\":\"nickname_not_allowed\",\"Message\":\"x\"}}"));
            CreateStart();
            Configure(server.Url);
            yield return SettleEditorRefresh();
            SignIn("nickname-account");
            Set(_start, "_nicknameRequired", true);
            Invoke(_start, "RefreshUi");

            var submit = _start.SubmitNicknameAsync("괜찮은이름");
            yield return WaitFor(() => submit.IsCompleted, 20f);
            Assert.That(_start.IsNicknameRequired, Is.True);
            Assert.That(_start.NicknameSetupView.IsVisible, Is.True);
            Assert.That(_start.NicknameSetupView.StatusText, Is.EqualTo("사용할 수 없는 단어가 들어 있습니다. 다른 닉네임을 입력해주세요."));
            Assert.That(_start.NicknameSetupView.IsBusy, Is.False);
        }

        [Test]
        public void SettingsChange_RespectsCooldown_ThenOpensChangeMode()
        {
            CreateStart();
            SignIn("nickname-account");
            var profile = JsonUtility.FromJson<AccountProfileResponse>(
                "{\"Nickname\":\"용사A1\",\"NicknameRequired\":false,\"PlayerCode\":\"ABCD2345\",\"NicknameChangeAvailableAtUtc\":\"2099-01-01T00:00:00.0000000+00:00\",\"NicknameChangeCooldownDays\":30}");
            _start.ApplyNicknameProfile(profile);
            var blocked = _start.OpenNicknameChangeFromSettingsMenu();
            Assert.That(blocked, Does.Contain("2099-01-01").And.Contain("#ABCD2345").And.Contain("용사A1"));
            Assert.That(_start.IsNicknameChangeOpen, Is.False);

            profile.NicknameChangeAvailableAtUtc = string.Empty;
            _start.ApplyNicknameProfile(profile);
            Assert.That(_start.OpenNicknameChangeFromSettingsMenu(), Is.Empty);
            Assert.That(_start.IsNicknameChangeOpen, Is.True);
            Assert.That(_start.NicknameSetupView.IsVisible, Is.True);
            Assert.That(_start.NicknameSetupView.IsChangeMode, Is.True);
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.True, "Changing a nickname is optional; the menu is not locked.");

            _start.CancelNicknameChangeFromUi();
            Assert.That(_start.IsNicknameChangeOpen, Is.False);
            Assert.That(_start.NicknameSetupView.IsVisible, Is.False);
        }

        [Test]
        public void Logout_ForgetsTheNicknameState()
        {
            CreateStart();
            SignIn("nickname-account");
            Set(_start, "_nicknameRequired", true);
            Invoke(_start, "ResetNicknameState");
            Assert.That(_start.IsNicknameRequired, Is.False);
            Assert.That(typeof(GameStartSceneController).GetField("_nicknameVerifiedAccountId", HiddenStatic).GetValue(null), Is.EqualTo(string.Empty));
        }

        [Test]
        public void ActualStartScene_SettingsShowsNicknameChange_OnlyAfterTheNicknameIsChosen()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var menu = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
                var start = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true)).Single();
                menu.EnsureEditableHierarchy();
                Set(menu, "_sceneName", "GameStart_VSlice");
                var nickname = Field<Button>(menu, "_nicknameButton");
                var logout = Field<Button>(menu, "_logoutButton");
                Assert.That(nickname, Is.Not.Null);
                Assert.That(nickname.GetComponentInChildren<Text>(true).text, Is.EqualTo("닉네임 변경"));
                Assert.That(nickname.transform.GetSiblingIndex(), Is.EqualTo(logout.transform.GetSiblingIndex() - 1),
                    "닉네임 변경 sits right above 로그아웃.");

                Invoke(menu, "RefreshContextButtons");
                Assert.That(nickname.gameObject.activeSelf, Is.False, "Hidden while signed out.");
                SignIn("menu-account");
                Invoke(menu, "RefreshContextButtons");
                Invoke(menu, "BindUi");
                Field<Button>(menu, "_accountButton").onClick.Invoke();
                Assert.That(nickname.gameObject.activeSelf, Is.False, "Hidden until the profile shows a chosen nickname.");
                start.ApplyNicknameProfile(JsonUtility.FromJson<AccountProfileResponse>(
                    "{\"Nickname\":\"용사A1\",\"NicknameRequired\":false,\"PlayerCode\":\"ABCD2345\",\"NicknameChangeAvailableAtUtc\":\"\"}"));
                Invoke(menu, "RefreshContextButtons");
                Assert.That(nickname.gameObject.activeSelf, Is.True);
                var stack = (RectTransform)logout.transform.parent;
                var visible = Enumerable.Range(0, stack.childCount).Count(i => stack.GetChild(i).gameObject.activeSelf);
                Assert.That(visible, Is.EqualTo(4), "Nickname, logout, deletion and back.");
                var spacing = stack.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().spacing;
                Assert.That(spacing, Is.EqualTo(16f), "Account menu spacing must match the current settings layout.");
                Assert.That(stack.rect.height, Is.GreaterThanOrEqualTo(visible * 72 + (visible - 1) * spacing));
                Invoke(menu, "NavigateUp");
                Assert.That(nickname.gameObject.activeSelf, Is.False);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private NicknameSetupView CreateView()
        {
            var go = Track(new GameObject("NicknameSetupCanvas", typeof(RectTransform)));
            var view = go.AddComponent<NicknameSetupView>();
            view.EnsureEditableHierarchy();
            return view;
        }

        private void CreateStart()
        {
            var owner = Track(new GameObject("NicknameStart"));
            _start = owner.AddComponent<GameStartSceneController>();
            var gate = new GameObject("AccountLoginGateCanvas", typeof(RectTransform));
            gate.transform.SetParent(owner.transform, false);
            var gateView = gate.AddComponent<AccountLoginGateView>();
            gateView.EnsureEditableHierarchy();
            Set(_start, "_accountLoginGate", gateView);
            var info = new GameObject("AccountInfoText", typeof(RectTransform), typeof(Text));
            info.transform.SetParent(owner.transform, false);
            Set(_start, "_accountInfoText", info.GetComponent<Text>());
            Set(_start, "_hasLoadedSavedAccountCredentials", true);
            Set(_start, "_useServerAccount", true);
            Set(_start, "_showDevelopmentSmokePanel", false);
            Set(_start, "_ticketCost", 3);
            Invoke(_start, "ApplyAccountInfoVisual");
        }

        private void SignIn(string accountId)
        {
            SetSession("SessionToken", accountId + "-session");
            SetSession("AccountId", accountId);
            SetSession("Tickets", 5);
        }

        private void Configure(string url)
        {
            Set(_start, "_accountServerUrl", url);
            Project333ServerEndpointSettings.SaveHttpUrlOverride(url);
            AccountSessionState.BindServerEndpoint(url);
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

        // Adding the controller queues an edit-mode-only scene refresh (EditorApplication.delayCall) that
        // hides overlays as in a saved scene; let it run before a test drives the window. Not a Play-mode path.
        private static IEnumerator SettleEditorRefresh()
        {
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> ready, float seconds)
        {
            var limit = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < limit) yield return null;
        }

        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);
        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Hidden).SetValue(owner, value);
        private static object Invoke(object owner, string name) => owner.GetType().GetMethod(name, Hidden).Invoke(owner, null);

        private sealed class MemoryStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "Nickname test";
            public bool IsSecure => false;
            public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
            public bool TrySetString(string key, string value) { _values[key] = value; return true; }
            public bool TryDeleteKey(string key) { _values.Remove(key); return true; }
            public void Flush() { }
        }

        private sealed class RouteServer : IDisposable
        {
            private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Dictionary<string, Func<(int Code, string Body)>> _routes = new Dictionary<string, Func<(int, string)>>();
            private readonly List<string> _requests = new List<string>();
            private readonly List<string> _bodies = new List<string>();
            public string Url { get; }
            public IReadOnlyList<string> Requests { get { lock (_requests) return _requests.ToArray(); } }
            public IReadOnlyList<string> Bodies { get { lock (_requests) return _bodies.ToArray(); } }

            public RouteServer()
            {
                _listener.Start();
                Url = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port;
                _ = Task.Run(async () =>
                {
                    try { while (true) { var client = await _listener.AcceptTcpClientAsync(); _ = Serve(client); } }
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
                                    foreach (var line in text.Substring(0, headerEnd).Split('\n'))
                                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                            int.TryParse(line.Substring(15).Trim(), out contentLength);
                            }

                            if (headerEnd >= 0 && total >= headerEnd + 4 + contentLength) break;
                        }

                        var parts = Encoding.ASCII.GetString(buffer, 0, total).Split('\n')[0].Trim().Split(' ');
                        var key = parts.Length >= 2 ? parts[0] + " " + parts[1] : string.Empty;
                        var body = headerEnd >= 0 ? Encoding.UTF8.GetString(buffer, headerEnd + 4, Math.Max(0, total - headerEnd - 4)) : string.Empty;
                        lock (_requests)
                        {
                            _requests.Add(key);
                            _bodies.Add(body);
                        }

                        var (code, responseBody) = _routes.TryGetValue(key, out var handler) ? handler() : (404, "{}");
                        var payload = Encoding.UTF8.GetBytes(responseBody);
                        var header = Encoding.ASCII.GetBytes($"HTTP/1.1 {code} X\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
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
