using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261210-02: account panel → profile window (nickname, player code + copy icon, current
    // run), and the unused 140MB TMP font asset kept out of Resources.
    public sealed class GameStartProfileTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private const string ProfileJson =
            "{\"Nickname\":\"용사A1\",\"NicknameRequired\":false,\"PlayerCode\":\"ABCD2345\",\"NicknameChangeAvailableAtUtc\":\"\"}";
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();
        private readonly List<Object> _created = new List<Object>();
        private GameStartSceneController _start;
        private string _clipboard;

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
            _clipboard = GUIUtility.systemCopyBuffer;
            AccountCredentialStore.SetStoreForTests(new MemoryStore());
            AccountSessionState.ClearSavedSession();
            TutorialRuntimeIsolation.CancelEntry();
            GameStartSceneController.ResetNicknameSessionCache();
        }

        [TearDown]
        public void TearDown()
        {
            if (_start != null)
            {
                if (_start.AccountProfileView != null) Object.DestroyImmediate(_start.AccountProfileView.gameObject);
                _start.GetType().GetMethod("OnDisable", Hidden).Invoke(_start, null);
            }

            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            AccountCredentialStore.ResetStoreForTests();
            foreach (var item in _savedSession) item.Key.SetValue(null, item.Value);
            _savedSession.Clear();
            typeof(AccountSessionState).GetField("_playerCode", HiddenStatic).SetValue(null, string.Empty);
            typeof(AccountSessionState).GetField("_playerCodeAccountId", HiddenStatic).SetValue(null, string.Empty);
            GameStartSceneController.ResetNicknameSessionCache();
            GUIUtility.systemCopyBuffer = _clipboard;
        }

        [Test]
        public void AccountPanelTap_OpensProfile_AndCopyIconCopiesThePlayerCode()
        {
            CreateStart();
            SignIn();
            _start.ApplyNicknameProfile(JsonUtility.FromJson<AccountProfileResponse>(ProfileJson));
            SetSession("ActiveRunId", "run-1");
            _start.EnsureAccountProfileTapTarget();
            Invoke(_start, "RefreshUi");

            var panelButton = Field<RectTransform>(_start, "_accountInfoPanel").GetComponent<Button>();
            Assert.That(panelButton, Is.Not.Null, "The account panel is tappable.");
            Assert.That(panelButton.interactable, Is.True);
            panelButton.onClick.Invoke();

            var profile = _start.AccountProfileView;
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.IsOpen, Is.True);
            Assert.That(profile.GetComponent<Canvas>().sortingOrder, Is.EqualTo(AccountProfileView.SortingOrder));
            Assert.That(profile.NicknameText, Is.EqualTo("용사A1"));
            Assert.That(profile.PlayerCodeText, Is.EqualTo("#ABCD2345"));
            Assert.That(profile.RunText, Is.Not.Empty);
            Assert.That(profile.FeedbackText, Is.EqualTo(AccountProfileView.HintMessage));

            var copy = profile.CopyButton;
            Assert.That(copy.gameObject.activeSelf, Is.True);
            Assert.That(copy.transform.Find("CopyIcon").GetComponent<Image>().sprite, Is.Not.Null, "Copy icon is drawn.");
            var codeRect = (RectTransform)profile.PanelRect.Find("PlayerCodeValue");
            var copyRect = (RectTransform)copy.transform;
            Assert.That(copyRect.anchoredPosition.x, Is.GreaterThan(codeRect.anchoredPosition.x), "The icon sits right of the code.");
            Assert.That(copyRect.anchoredPosition.y, Is.EqualTo(codeRect.anchoredPosition.y).Within(0.01f), "Same row as the code.");
            Assert.That(copyRect.anchoredPosition.x + copyRect.sizeDelta.x, Is.LessThanOrEqualTo(profile.PanelRect.sizeDelta.x * 0.5f),
                "The icon stays inside the panel.");

            GUIUtility.systemCopyBuffer = "something else";
            copy.onClick.Invoke();
            Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo("#ABCD2345"));
            Assert.That(profile.FeedbackText, Is.EqualTo(AccountProfileView.CopiedMessage));

            Invoke(_start, "RefreshUi");
            Assert.That(profile.FeedbackText, Is.EqualTo(AccountProfileView.CopiedMessage), "A UI refresh keeps the copy notice.");
        }

        [Test]
        public void Profile_IsUnavailableUntilSetupIsDone_AndClosesOnLogout()
        {
            CreateStart();
            _start.EnsureAccountProfileTapTarget();
            Invoke(_start, "RefreshUi");
            var panelButton = Field<RectTransform>(_start, "_accountInfoPanel").GetComponent<Button>();
            Assert.That(panelButton.interactable, Is.False, "Signed out: nothing to show.");

            SignIn();
            Set(_start, "_nicknameRequired", true);
            Invoke(_start, "RefreshUi");
            Assert.That(panelButton.interactable, Is.False, "The nickname window comes first.");
            _start.OpenAccountProfileFromUi();
            Assert.That(_start.IsAccountProfileOpen, Is.False);

            Set(_start, "_nicknameRequired", false);
            Invoke(_start, "RefreshUi");
            _start.OpenAccountProfileFromUi();
            Assert.That(_start.IsAccountProfileOpen, Is.True);
            Assert.That(_start.AccountProfileView.PlayerCodeText, Is.EqualTo(AccountProfileView.MissingCodeText));
            Assert.That(_start.AccountProfileView.CopyButton.gameObject.activeSelf, Is.False, "No code yet: no copy icon.");

            AccountSessionState.ClearSavedSession();
            Invoke(_start, "RefreshUi");
            Assert.That(_start.IsAccountProfileOpen, Is.False, "Logging out closes the profile.");
        }

        [Test]
        public void Profile_ClosesWithXOrBackdrop()
        {
            CreateStart();
            SignIn();
            _start.ApplyNicknameProfile(JsonUtility.FromJson<AccountProfileResponse>(ProfileJson));
            _start.OpenAccountProfileFromUi();
            var profile = _start.AccountProfileView;
            profile.PanelRect.Find("CloseButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(profile.IsOpen, Is.False);

            _start.OpenAccountProfileFromUi();
            profile.transform.Find("Backdrop").GetComponent<Button>().onClick.Invoke();
            Assert.That(profile.IsOpen, Is.False);
        }

        [Test]
        public void ActualStartScene_BackKeyClosesProfileBeforeOpeningTheMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            GameStartSceneController start = null;
            try
            {
                var menu = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
                start = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true)).Single();
                menu.EnsureEditableHierarchy();
                Set(menu, "_sceneName", "GameStart_VSlice");
                Set(start, "_useServerAccount", true);
                SignIn();
                start.ApplyNicknameProfile(JsonUtility.FromJson<AccountProfileResponse>(ProfileJson));
                start.OpenAccountProfileFromUi();
                Assert.That(start.IsAccountProfileOpen, Is.True);
                Assert.That(start.AccountProfileView.gameObject.scene, Is.EqualTo(scene), "The window lives in the start scene.");

                Invoke(menu, "HandleSceneBackNavigation");
                Assert.That(start.IsAccountProfileOpen, Is.False);
                Assert.That(Field<RectTransform>(menu, "_modalRoot").gameObject.activeSelf, Is.False, "The game menu waits for the next back press.");
            }
            finally
            {
                if (start != null && start.AccountProfileView != null) Object.DestroyImmediate(start.AccountProfileView.gameObject);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Resources_HoldNoOversizedFontAtlas()
        {
            Assert.That(File.Exists("Assets/Project333/Resources/Project333/UI/NeoDunggeunmoPro-Regular.asset"), Is.False,
                "The unused 140MB TMP font asset must stay outside Resources (every Resources file ships in the build).");
            Assert.That(File.Exists("Assets/Project333/Art/Fonts/NeoDunggeunmoPro-Regular.asset"), Is.True, "Moved, not deleted.");
            var oversized = Directory.GetFiles("Assets/Project333/Resources", "*.asset", SearchOption.AllDirectories)
                .Where(path => new FileInfo(path).Length > 20L * 1024 * 1024)
                .ToArray();
            Assert.That(oversized, Is.Empty);
            Assert.That(NoticeTheme.Font, Is.Not.Null, "The pixel UI font (.ttf) still loads from Resources.");
        }

        private void CreateStart()
        {
            var owner = Track(new GameObject("ProfileStart"));
            _start = owner.AddComponent<GameStartSceneController>();
            var gate = new GameObject("AccountLoginGateCanvas", typeof(RectTransform));
            gate.transform.SetParent(owner.transform, false);
            var gateView = gate.AddComponent<AccountLoginGateView>();
            gateView.EnsureEditableHierarchy();
            Set(_start, "_accountLoginGate", gateView);
            var panel = new GameObject("AccountInfoPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(owner.transform, false);
            var info = new GameObject("AccountInfoText", typeof(RectTransform), typeof(Text));
            info.transform.SetParent(panel.transform, false);
            Set(_start, "_accountInfoPanel", panel.GetComponent<RectTransform>());
            Set(_start, "_accountInfoText", info.GetComponent<Text>());
            Set(_start, "_hasLoadedSavedAccountCredentials", true);
            Set(_start, "_useServerAccount", true);
            Set(_start, "_showDevelopmentSmokePanel", false);
            Set(_start, "_ticketCost", 3);
        }

        private void SignIn()
        {
            SetSession("SessionToken", "profile-session");
            SetSession("AccountId", "profile-account");
            SetSession("Tickets", 5);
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

        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);
        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Hidden).SetValue(owner, value);
        private static object Invoke(object owner, string name) => owner.GetType().GetMethod(name, Hidden).Invoke(owner, null);

        private sealed class MemoryStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "Profile test";
            public bool IsSecure => false;
            public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
            public bool TrySetString(string key, string value) { _values[key] = value; return true; }
            public bool TryDeleteKey(string key) { _values.Remove(key); return true; }
            public void Flush() { }
        }
    }
}
