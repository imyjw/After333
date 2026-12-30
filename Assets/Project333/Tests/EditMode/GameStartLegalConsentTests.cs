using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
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
    // CC-20261209-02: terms/privacy/age consent on the login gate, consent-only mode for a
    // signed-in account without a current agreement, and settings-menu account deletion.
    public sealed class GameStartLegalConsentTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<string, string> _preferences = new Dictionary<string, string>();
        private readonly List<Object> _created = new List<Object>();
        private static string SuppressKey => Project333ClientProfile.ToScopedPlayerPrefsKey("Project333.AutomaticGoogleSignInSuppressed");
        private GameStartSceneController _start;
        private AccountLoginGateView _gate;
        private bool _hadSuppressKey;
        private int _suppressValue;

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
            foreach (var key in new[] { LocalConsentStore.TermsPlayerPrefsKey, LocalConsentStore.PrivacyPlayerPrefsKey,
                         Project333ClientProfile.ToScopedPlayerPrefsKey(Project333ServerEndpointSettings.HttpUrlPlayerPrefsKey),
                         Project333ClientProfile.ToScopedPlayerPrefsKey(Project333ServerEndpointSettings.BattleWebSocketUrlPlayerPrefsKey) })
            {
                _preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }

            _hadSuppressKey = PlayerPrefs.HasKey(SuppressKey);
            _suppressValue = PlayerPrefs.GetInt(SuppressKey, 0);

            LocalConsentStore.Clear();
            LegalDocuments.ResetForTests();
            AccountCredentialStore.SetStoreForTests(new MemoryStore());
            AccountSessionState.ClearSavedSession();
            TutorialRuntimeIsolation.CancelEntry();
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
            LocalConsentStore.Clear();
            foreach (var item in _preferences)
                if (item.Value == null) PlayerPrefs.DeleteKey(item.Key); else PlayerPrefs.SetString(item.Key, item.Value);
            _preferences.Clear();
            if (_hadSuppressKey) PlayerPrefs.SetInt(SuppressKey, _suppressValue); else PlayerPrefs.DeleteKey(SuppressKey);
            PlayerPrefs.Save();
            LegalDocuments.ResetForTests();
            typeof(GameStartSceneController).GetField("_consentVerifiedKey", HiddenStatic).SetValue(null, string.Empty);
        }

        [Test]
        public void Gate_RequiresBothBoxes_RowsToggle_AndConsentOnlyModeSwapsTheButton()
        {
            var gate = CreateGate();
            Assert.That(gate.HasRequiredConsent, Is.False);
            var termsRow = (RectTransform)Field<RectTransform>(gate, "_panel").Find("TermsRow");
            var ageRow = (RectTransform)Field<RectTransform>(gate, "_panel").Find("AgeRow");
            Assert.That(termsRow.Find("TermsLink").GetComponent<Text>().text, Is.EqualTo("이용 약관"));
            Assert.That(termsRow.Find("PrivacyLink").GetComponent<Text>().text, Is.EqualTo("개인정보 처리방침"));
            Assert.That(termsRow.Find("TermsLink").GetComponent<Text>().raycastTarget, Is.True, "Link words are tappable.");
            Assert.That(termsRow.Find("TermsSuffix").GetComponent<Text>().raycastTarget, Is.False, "Plain words fall through to the row.");

            int links = 0;
            gate.Bind(null, null, () => links++, () => links++);
            termsRow.Find("TermsLink").GetComponent<Button>().onClick.Invoke();
            termsRow.Find("PrivacyLink").GetComponent<Button>().onClick.Invoke();
            Assert.That(links, Is.EqualTo(2));
            Assert.That(Field<Toggle>(gate, "_termsToggle").isOn, Is.False);
            Assert.That(termsRow.rect.height, Is.GreaterThanOrEqualTo(60));
            termsRow.GetComponent<Button>().onClick.Invoke();
            Assert.That(gate.HasRequiredConsent, Is.False, "Age confirmation is also required.");
            ageRow.GetComponent<Button>().onClick.Invoke();
            Assert.That(gate.HasRequiredConsent, Is.True);
            ageRow.GetComponent<Button>().onClick.Invoke();
            Assert.That(gate.HasRequiredConsent, Is.False, "Tapping the row again unticks it.");

            gate.SetConsentChecked(true, true);
            Assert.That(gate.HasRequiredConsent, Is.True);
            var google = Field<Button>(gate, "_googleButton");
            var continueButton = Field<Button>(gate, "_continueButton");
            Assert.That(google.gameObject.activeSelf, Is.True);
            Assert.That(continueButton.gameObject.activeSelf, Is.False);
            gate.SetConsentOnlyMode(true);
            Assert.That(google.gameObject.activeSelf, Is.False);
            Assert.That(continueButton.gameObject.activeSelf, Is.True);
            Assert.That(Field<Text>(gate, "_titleText").text, Is.EqualTo("약관 동의"));

            gate.SetState(false, "오류", true, true, null);
            var errorColor = Field<Text>(gate, "_statusText").color;
            gate.SetState(false, "안내", false, true, null);
            Assert.That(Field<Text>(gate, "_statusText").color, Is.Not.EqualTo(errorColor), "Errors are coloured differently.");
        }

        [Test]
        public void GoogleLogin_WithoutConsent_ExplainsInsteadOfStarting()
        {
            CreateStart();
            _start.LoginGoogleFromUi();
            Assert.That(Get(_start, "_isGoogleAuthBusy"), Is.False, "No Google account picker without consent.");
            Assert.That(Get(_start, "_accountLoginGateStatus"), Is.EqualTo(GameStartSceneController.ConsentMissingStatus));
            Assert.That(Get(_start, "_accountLoginGateStatusIsError"), Is.True);
        }

        [Test]
        public void SignedInAccountWithoutConsent_GetsConsentOnlyGate_AndMenuIsBlocked()
        {
            CreateStart();
            SetSession("SessionToken", "consent-session");
            SetSession("AccountId", "consent-account");
            SetSession("Tickets", 5);
            Set(_start, "_consentRequired", true);
            Invoke(_start, "RefreshUi");
            Assert.That(_gate.gameObject.activeSelf, Is.True, "The gate covers the menu until the account agrees.");
            Assert.That(_gate.IsConsentOnlyMode, Is.True);
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.False);

            Set(_start, "_consentRequired", false);
            Invoke(_start, "RefreshUi");
            Assert.That(_gate.gameObject.activeSelf, Is.False);
            Assert.That((bool)Invoke(_start, "CanStartGame"), Is.True);
        }

        [Test]
        public void LegalDocuments_UseServerValues_OnlyHttpsPages_AndLocalConsentFollowsVersions()
        {
            Assert.That(LegalDocuments.TermsUrl, Is.EqualTo(LegalDocuments.DefaultTermsUrl));
            var status = JsonUtility.FromJson<ServerStatusResponse>(
                "{\"Status\":\"Ok\",\"Legal\":{\"TermsVersion\":\"2027-01-01\",\"PrivacyVersion\":\"2027-01-02\",\"TermsUrl\":\"https://after333.com/terms-v2\",\"PrivacyUrl\":\"http://insecure.example/privacy\",\"AccountDeletionUrl\":\"https://after333.com/account-deletion\"}}");
            LocalConsentStore.RememberCurrent();
            Assert.That(LocalConsentStore.HasCurrentConsent, Is.True);
            LegalDocuments.ApplyServerStatus(status);
            Assert.That(LegalDocuments.TermsVersion, Is.EqualTo("2027-01-01"));
            Assert.That(LegalDocuments.TermsUrl, Is.EqualTo("https://after333.com/terms-v2"));
            Assert.That(LegalDocuments.PrivacyUrl, Is.EqualTo(LegalDocuments.DefaultPrivacyUrl), "A non-https page is never opened.");
            Assert.That(LocalConsentStore.HasCurrentConsent, Is.False, "A raised version asks this device again.");
            var consent = LegalDocuments.CreateCurrentConsent("1.2.3");
            var json = JsonUtility.ToJson(new GoogleAuthRequest { IdToken = "t", ClientVersion = "1.2.3", consent = consent });
            StringAssert.Contains("\"termsVersion\":\"2027-01-01\"", json);
            StringAssert.Contains("\"ageConfirmed\":true", json);
        }

        [UnityTest]
        public IEnumerator DeleteAccount_ClearsLocalLogin_AndSuppressesAutomaticGoogle()
        {
            using var server = new RouteServer();
            server.Route("POST /account/delete", () => (200, "{\"Deleted\":true}"));
            CreateStart();
            Configure(server.Url);
            SetSession("SessionToken", "delete-session");
            SetSession("RefreshToken", "delete-refresh");
            SetSession("AccountId", "delete-account");
            AccountSessionState.SetAutomaticGoogleSignInSuppressed(false);
            LocalConsentStore.RememberCurrent();

            var task = _start.DeleteAccountFromSettingsMenuAsync();
            yield return WaitFor(() => task.IsCompleted, 20f);
            Assert.That(task.Result, Does.Contain("계정이 삭제되었습니다"));
            Assert.That(server.Requests, Does.Contain("POST /account/delete"));
            Assert.That(AccountSessionState.IsAuthenticated, Is.False);
            Assert.That(AccountSessionState.RefreshToken, Is.Empty);
            Assert.That(AccountSessionState.IsAutomaticGoogleSignInSuppressed, Is.True,
                "The same Google account must not be signed straight back in as a new account.");
            Assert.That(LocalConsentStore.HasCurrentConsent, Is.False);
        }

        [UnityTest]
        public IEnumerator DeleteAccount_DuringBattle_KeepsTheAccountAndExplains()
        {
            using var server = new RouteServer();
            server.Route("POST /account/delete", () => (409, "{\"Error\":{\"Code\":\"battle_in_progress\",\"Message\":\"x\"}}"));
            CreateStart();
            Configure(server.Url);
            SetSession("SessionToken", "battle-session");
            SetSession("AccountId", "battle-account");

            var task = _start.DeleteAccountFromSettingsMenuAsync();
            yield return WaitFor(() => task.IsCompleted, 20f);
            Assert.That(task.Result, Is.EqualTo("진행 중인 전투가 끝난 뒤 다시 시도해주세요."));
            Assert.That(AccountSessionState.IsAuthenticated, Is.True);
        }

        [Test]
        public void ActualStartScene_SettingsShowsDeleteAccountOnlyWhenSignedIn()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var menu = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
                menu.EnsureEditableHierarchy();
                Set(menu, "_sceneName", "GameStart_VSlice");
                var delete = Field<Button>(menu, "_deleteAccountButton");
                Assert.That(delete, Is.Not.Null);
                Assert.That(delete.GetComponentInChildren<Text>(true).text, Is.EqualTo("계정 삭제"));

                Invoke(menu, "RefreshContextButtons");
                Assert.That(delete.gameObject.activeSelf, Is.False, "Hidden while signed out.");
                SetSession("SessionToken", "menu-session");
                Invoke(menu, "RefreshContextButtons");
                Assert.That(delete.gameObject.activeSelf, Is.False, "Hidden on the main page.");
                Invoke(menu, "BindUi");
                var account = Field<Button>(menu, "_accountButton");
                Assert.That(account.gameObject.activeSelf, Is.True);
                account.onClick.Invoke();
                Assert.That(delete.gameObject.activeSelf, Is.True);
                Invoke(menu, "NavigateUp");
                Assert.That(delete.gameObject.activeSelf, Is.False);
                Assert.That(account.gameObject.activeSelf, Is.True);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private AccountLoginGateView CreateGate()
        {
            var go = Track(new GameObject("AccountLoginGateCanvas", typeof(RectTransform)));
            var gate = go.AddComponent<AccountLoginGateView>();
            gate.EnsureEditableHierarchy();
            return gate;
        }

        private void CreateStart()
        {
            var owner = Track(new GameObject("LegalConsentStart"));
            _start = owner.AddComponent<GameStartSceneController>();
            var gate = new GameObject("AccountLoginGateCanvas", typeof(RectTransform));
            gate.transform.SetParent(owner.transform, false);
            _gate = gate.AddComponent<AccountLoginGateView>();
            _gate.EnsureEditableHierarchy();
            Set(_start, "_accountLoginGate", _gate);
            Set(_start, "_hasLoadedSavedAccountCredentials", true);
            Set(_start, "_useServerAccount", true);
            Set(_start, "_showDevelopmentSmokePanel", false);
            Set(_start, "_ticketCost", 3);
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

        private static IEnumerator WaitFor(Func<bool> ready, float seconds)
        {
            var limit = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < limit) yield return null;
        }

        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);
        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Hidden).SetValue(owner, value);
        private static object Get(object owner, string name) => owner.GetType().GetField(name, Hidden).GetValue(owner);
        private static object Invoke(object owner, string name) => owner.GetType().GetMethod(name, Hidden).Invoke(owner, null);

        private sealed class MemoryStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "Legal consent test";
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
            public string Url { get; }
            public IReadOnlyList<string> Requests { get { lock (_requests) return _requests.ToArray(); } }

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
                        lock (_requests) _requests.Add(key);
                        var (code, body) = _routes.TryGetValue(key, out var handler) ? handler() : (404, "{}");
                        var payload = Encoding.UTF8.GetBytes(body);
                        var header = Encoding.ASCII.GetBytes($"HTTP/1.1 {code} X\r\nContent-Type: application/json\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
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
