using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class IntroAccountTests
    {
        [TestCase("NotStarted", true, false)]
        [TestCase("InProgress", true, false)]
        [TestCase("Completed", false, true)]
        [TestCase("Skipped", false, true)]
        [TestCase("Unknown", false, false)]
        public void ServerStatesAreExplicit(string status, bool needsIntro, bool final)
        {
            var state = JsonUtility.FromJson<OnboardingResponse>(
                "{\"Status\":\"" + status + "\",\"GuideSeen\":false,\"HasUnclaimedGift\":true}");
            Assert.That(state.RequiresIntro, Is.EqualTo(needsIntro));
            Assert.That(state.IsFinal, Is.EqualTo(final));
            Assert.IsTrue(state.HasUnclaimedGift);
            Assert.IsFalse(state.GuideSeen);
        }

        [Test]
        public void RetryLedgerIsScopedToServerAndAccountAndOnlyClearsPersistedChanges()
        {
            var id = Guid.NewGuid().ToString();
            var scope = new OnboardingProgress("https://a.invalid", id);
            var retry = new OnboardingProgress("https://a.invalid", id);
            var others = new[] { new OnboardingProgress("https://b.invalid", id),
                new OnboardingProgress("https://a.invalid", id + "-b") };
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => scope.QueueResult("InProgress"));
                scope.QueueResult("Completed");
                scope.QueueGuide();
                Assert.That(retry.PendingResult, Is.EqualTo("Completed"));
                Assert.IsTrue(retry.GuidePending);
                foreach (var other in others)
                {
                    Assert.IsEmpty(other.PendingResult);
                    Assert.IsFalse(other.GuidePending);
                }
                retry.Acknowledge(new OnboardingResponse { Status = "InProgress" });
                Assert.That(scope.PendingResult, Is.EqualTo("Completed"));
                retry.Acknowledge(new OnboardingResponse { Status = "Completed" });
                Assert.IsEmpty(scope.PendingResult);
                Assert.IsTrue(scope.GuidePending);
                retry.Acknowledge(new OnboardingResponse { Status = "Completed", GuideSeen = true });
                Assert.IsFalse(scope.GuidePending);
            }
            finally { scope.Acknowledge(new OnboardingResponse { Status = "Skipped", GuideSeen = true }); }
        }

        [Test]
        public void FirstDeckGuideDoesNotLeakAcrossAccountSwitch()
        {
            var current = true;
            int callbacks = 0;
            try
            {
                FirstRealDeckBuildingGuideBridge.Configure(true, () => callbacks++, () => current);
                Assert.IsTrue(FirstRealDeckBuildingGuideBridge.ShouldShow);
                current = false;
                Assert.IsFalse(FirstRealDeckBuildingGuideBridge.ShouldShow);
                typeof(FirstRealDeckBuildingGuideBridge).GetMethod("MarkCompletedOnce",
                    BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                Assert.That(callbacks, Is.Zero);
            }
            finally { FirstRealDeckBuildingGuideBridge.Clear(); }
        }

        [Test]
        public void OnlyInterruptedAccountsGetTheTwoChoiceDialog()
        {
            var root = new GameObject("Start", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            try
            {
                var controller = root.AddComponent<GameStartSceneController>();
                var show = typeof(GameStartSceneController).GetMethod("SetIntroGate", BindingFlags.Instance | BindingFlags.NonPublic);
                show.Invoke(controller, new object[] { false });
                var gate = root.transform.Find("IntroEntryGate");
                Assert.IsFalse(gate.Find("ResumeIntro").gameObject.activeSelf);
                show.Invoke(controller, new object[] { true });
                Assert.IsTrue(gate.Find("ResumeIntro").gameObject.activeSelf);
                Assert.IsFalse(gate.Find("Waiting").gameObject.activeSelf);
                Assert.AreEqual("다시 시작", gate.Find("ResumeIntro/Restart/Label").GetComponent<Text>().text);
                Assert.AreEqual("스킵", gate.Find("ResumeIntro/Skip/Label").GetComponent<Text>().text);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator UnloadingAnUnfinishedIntroDoesNotPublishSkip()
        {
            yield return new EnterPlayMode();
            yield return Interrupt();
            yield return new ExitPlayMode();
        }

        private static IEnumerator Interrupt()
        {
            IntroTutorialEntry.ClearAllStateForTests();
            int callbackCount = 0;
            IntroTutorialEntry.RequestEntry(false, result => callbackCount++);
            var load = SceneManager.LoadSceneAsync(TutorialSceneController.SceneName, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            var intro = UnityEngine.Object.FindFirstObjectByType<IntroTutorialSceneController>();
            Assert.IsNotNull(intro);
            // EditMode coroutines can run many iterations before the next rendered frame.
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (!intro.IsPracticeSceneReady && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(intro.IsPracticeSceneReady);
            var exit = SceneManager.LoadSceneAsync(TutorialSceneController.ReturnSceneName, LoadSceneMode.Single);
            while (!exit.isDone) yield return null;
            yield return null;
            Assert.AreEqual(0, callbackCount);
            Assert.IsFalse(IntroTutorialEntry.TryConsumeResult(out _));
            Assert.IsFalse(TutorialRuntimeIsolation.IsActive);
        }
    }
}
