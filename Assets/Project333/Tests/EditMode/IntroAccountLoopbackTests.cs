using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Online;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // Uses an isolated profile and loopback only. The server-side counterpart runs in AccountNicknameChecks.
    public sealed class IntroAccountLoopbackTests
    {
        [UnityTest]
        public IEnumerator NicknameToIntroThenInterruptedRestartAndSkip()
        {
            RequireTestProfile();
            yield return new EnterPlayMode();
            yield return Run();
            yield return new ExitPlayMode();
        }

        private static void RequireTestProfile()
        {
            if (!Project333ClientProfile.ProfileId.StartsWith("IntroCheck", StringComparison.Ordinal) ||
                !Uri.TryCreate(Project333ClientProfile.GetServerUrlOverride(), UriKind.Absolute, out var url) ||
                url.Host != "127.0.0.1" || url.Scheme != "http" || url.Port < 1024 || url.AbsolutePath != "/" || !string.IsNullOrEmpty(url.Query) ||
                !string.IsNullOrEmpty(url.UserInfo) || !string.IsNullOrEmpty(url.Fragment))
                Assert.Ignore("Use a dedicated IntroCheck profile and a loopback server URL.");
        }

        private static IEnumerator Wait(Func<bool> condition, string label)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < 30f) yield return null;
            Assert.IsTrue(condition(), label + " in " + SceneManager.GetActiveScene().name);
        }

        private static IEnumerator Run()
        {
            RequireTestProfile();
            var endpoint = Project333ClientProfile.GetServerUrlOverride().TrimEnd('/');
            using var server = new TestAccountServer(endpoint);
            AccountSessionState.ClearSavedSession();
            try
            {
                AccountSessionState.ApplyGoogleAuthResponse(new GoogleAuthResponse
                {
                    SessionToken = "synthetic-intro-session",
                    Account = new AuthAccountDto { Id = "intro-fixture", AccountKind = "google" },
                    Wallet = new WalletDto { Tickets = 3 }
                });
                yield return SceneManager.LoadSceneAsync(TutorialSceneController.ReturnSceneName);
                yield return Wait(() => Object.FindFirstObjectByType<GameStartSceneController>()?.IsNicknameRequired == true,
                    "missing nickname gate");
                Assert.AreEqual(0, server.Starts);
                var start = Object.FindFirstObjectByType<GameStartSceneController>();
                // A headless Editor has no focused window. Simulate returning to the foreground
                // before the real reconnect coordinator performs its HTTP check.
                BattleAutoReturnCoordinator.Instance.SendMessage("OnApplicationFocus", true);
                start.SubmitNicknameFromUi("새마스터");
                yield return Wait(() => Object.FindFirstObjectByType<IntroTutorialSceneController>()?.IsPracticeSceneReady == true,
                    "missing automatic launch");
                Assert.GreaterOrEqual(server.ReconnectChecks, 1);
                Assert.AreEqual(1, server.Starts);
                Assert.IsTrue(Object.FindFirstObjectByType<IntroTutorialSceneController>().Session.HasUnclaimedGift);

                // No explicit exit: this must stay InProgress, not Skipped.
                var reload = SceneManager.LoadSceneAsync(TutorialSceneController.ReturnSceneName);
                while (!reload.isDone) yield return null;
                yield return null;
                BattleAutoReturnCoordinator.Instance.SendMessage("OnApplicationFocus", true);
                yield return Wait(() => GameObject.Find("IntroEntryGate/ResumeIntro/Restart") != null, "missing resume choice");
                Assert.AreEqual("InProgress", server.Status);
                GameObject.Find("IntroEntryGate/ResumeIntro/Restart").GetComponent<Button>().onClick.Invoke();
                yield return Wait(() => Object.FindFirstObjectByType<IntroTutorialSceneController>()?.IsPracticeSceneReady == true,
                    "restart failed");
                Assert.AreEqual(2, server.Starts);
                Object.FindFirstObjectByType<IntroTutorialSceneController>().SkipButton.onClick.Invoke();
                yield return Wait(() => server.Status == "Skipped", "skip not acknowledged after return");
                yield return Wait(() => !GameObject.Find("IntroEntryGate") && !TutorialRuntimeIsolation.IsActive,
                    "gate not released");
                Assert.AreEqual(2, server.Starts);
                Assert.AreEqual(3, AccountSessionState.Tickets);
            }
            finally { AccountSessionState.ClearSavedSession(); }
        }

        private sealed class TestAccountServer : IDisposable
        {
            private readonly HttpListener _server = new HttpListener();
            public volatile string Status = "NotStarted";
            public volatile int Starts;
            public volatile int ReconnectChecks;
            private bool _named;

            public TestAccountServer(string endpoint)
            {
                _server.Prefixes.Add(endpoint + "/");
                _server.Start();
                _ = Task.Run(Serve);
            }

            private volatile bool _disposed;
            public void Dispose() { _disposed = true; _server.Close(); }

            private async Task Serve()
            {
                try
                {
                    while (_server.IsListening)
                    {
                        var context = await _server.GetContextAsync();
                        var bytes = Encoding.UTF8.GetBytes(Respond(context.Request));
                        context.Response.ContentType = "application/json";
                        context.Response.ContentLength64 = bytes.Length;
                        context.Response.Close(bytes, false);
                    }
                }
                catch (Exception) when (_disposed) { }
            }

            private string Respond(HttpListenerRequest request)
            {
                switch (request.Url.AbsolutePath)
                {
                    case "/battle/reconnect-status": ReconnectChecks++; return "{}";
                    case "/me":
                        return "{\"Account\":{\"Id\":\"intro-fixture\",\"AccountKind\":\"google\"},\"Wallet\":{\"Tickets\":3}}";
                    case "/account/consent": return "{\"IsCurrent\":true}";
                    case "/account/nickname": _named = true; goto case "/account/profile";
                    case "/account/profile":
                        return _named ? "{\"Nickname\":\"새마스터\",\"PlayerCode\":\"ABCDEFGH\"}" :
                            "{\"NicknameRequired\":true,\"PlayerCode\":\"ABCDEFGH\"}";
                    case "/account/onboarding":
                        if (request.HttpMethod == "POST")
                        {
                            using var reader = new StreamReader(request.InputStream);
                            var body = reader.ReadToEnd();
                            if (body.Contains("\"Start\"")) { Starts++; Status = "InProgress"; }
                            if (body.Contains("\"Skipped\"")) Status = "Skipped";
                        }
                        return "{\"Status\":\"" + Status + "\",\"HasUnclaimedGift\":true}";
                    default: return "{}";
                }
            }
        }
    }
}
