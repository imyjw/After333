using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Online;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Shop;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261212-05: no reconnect button; any menu screen returns to an interrupted battle by itself.
    public sealed class BattleAutoReturnTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        private sealed class FakeHost : IBattleAutoReturnHost
        {
            public bool CanLeave = true;
            public bool Reports;
            public bool CanLeaveForBattleAutoReturn => CanLeave;
            public bool ReportsBattleReconnectStatus => Reports;
        }

        [SetUp]
        public void SetUp()
        {
            DraftRunSessionState.ResetSessionState();
            BattleAutoReturnAttempts.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            DraftRunSessionState.ResetSessionState();
            BattleAutoReturnAttempts.Reset();
        }

        private static PvpReconnectStatusResponse LiveStatus(string battleMode, string gameMode = "run",
            string attemptId = "", int remainingSeconds = 42) => new PvpReconnectStatusResponse
        {
            HasReconnectableBattle = true,
            MatchId = "match-live",
            RemainingSeconds = remainingSeconds,
            BattleMode = battleMode,
            GameMode = gameMode,
            AiChallengeAttemptId = attemptId
        };

        private static AiChallengeStatusResponse ReservedChallenge(string runId, string attemptRunId = null,
            string status = "reserved") => new AiChallengeStatusResponse
        {
            RunId = runId,
            RemainingAttempts = 2,
            PendingAttempt = new AiChallengeAttemptResponse
            {
                AttemptId = "attempt-reserved",
                MatchId = "challenge-match",
                RunId = attemptRunId ?? runId,
                Status = status
            }
        };

        [TestCase("pvp", "run", "", BattleAutoReturnKind.Pvp)]
        [TestCase("pve", "run", "", BattleAutoReturnKind.ServerAi)]
        [TestCase("pve", "ai_challenge", "attempt-live", BattleAutoReturnKind.AiChallenge)]
        public void LiveServerBattle_ResolvesToTheOriginalMatch(
            string battleMode, string gameMode, string attemptId, BattleAutoReturnKind expected)
        {
            var status = LiveStatus(battleMode, gameMode, attemptId);
            Assert.That(BattleAutoReturnRules.TryResolve("account-a", "run-1", status, ReservedChallenge("run-1"),
                out var target), Is.True);
            Assert.That(target.Kind, Is.EqualTo(expected));
            Assert.That(target.AccountId, Is.EqualTo("account-a"));
            Assert.That(target.MatchId, Is.EqualTo("match-live"));
            Assert.That(target.RemainingSeconds, Is.EqualTo(42));
            Assert.That(target.AiChallengeAttemptId, Is.EqualTo(attemptId));
            Assert.That(target.Status, Is.SameAs(status), "A live battle wins over a reserved Gold Dungeon.");
        }

        [Test]
        public void ReservedGoldDungeon_ResolvesWhenNoLiveBattleExists()
        {
            Assert.That(BattleAutoReturnRules.TryResolve("account-a", "run-1",
                new PvpReconnectStatusResponse(), ReservedChallenge("run-1"), out var target), Is.True);
            Assert.That(target.Kind, Is.EqualTo(BattleAutoReturnKind.ReservedAiChallenge));
            Assert.That(target.MatchId, Is.EqualTo("challenge-match"));
            Assert.That(target.AiChallengeAttemptId, Is.EqualTo("attempt-reserved"));
            Assert.That(target.RemainingSeconds, Is.EqualTo(BattleAutoReturnRules.ReservedAiChallengeLaunchSeconds));
            Assert.That(target.Status.ResolvedIsAiChallenge, Is.True);
            Assert.That(target.Status.ResolvedIsServerAiBattle, Is.True);
        }

        [TestCase("", "run-1", true, "reserved", "run-1", 42, TestName = "NoAccount")]
        [TestCase("account-a", "run-1", false, "active", "run-1", 42, TestName = "StartedAttemptWithoutReservation")]
        [TestCase("account-a", "run-1", false, "completed", "run-1", 42, TestName = "FinishedAttempt")]
        [TestCase("account-a", "run-2", false, "reserved", "run-1", 42, TestName = "OtherRunsAttempt")]
        [TestCase("account-a", "", false, "reserved", "run-1", 42, TestName = "NoActiveRun")]
        [TestCase("account-a", "run-1", true, "reserved", "run-1", 0, TestName = "ExpiredReservation")]
        public void NothingToReturnTo_DoesNotResolve(string accountId, string activeRunId, bool live,
            string attemptStatus, string attemptRunId, int remainingSeconds)
        {
            var status = live ? LiveStatus("pvp", remainingSeconds: remainingSeconds) : new PvpReconnectStatusResponse();
            var challenge = ReservedChallenge(activeRunId == "run-2" ? "run-2" : "run-1", attemptRunId, attemptStatus);
            Assert.That(BattleAutoReturnRules.TryResolve(accountId, activeRunId, status, challenge, out var target),
                Is.False);
            Assert.That(target, Is.Null);
        }

        [Test]
        public void QueuedPvpReturn_RejoinsThroughTheServerWithoutALocalDeck()
        {
            Assert.That(BattleAutoReturnRules.TryResolve("account-a", "run-1", LiveStatus("pvp"), null, out var target));
            BattleAutoReturnRules.QueueBattleLaunch(target);
            Assert.That(DraftRunSessionState.PendingBattleStartIsPvpReconnect, Is.True);
            Assert.That(DraftRunSessionState.TryConsumePendingBattleStart(out var deck, out var mode), Is.True);
            Assert.That(deck, Is.Empty);
            Assert.That(mode, Is.EqualTo(DraftBattleLaunchMode.OnlineMatchmaking));
            Assert.That(DraftRunSessionState.ActiveBattleIsReconnect, Is.True);
            Assert.That(DraftRunSessionState.ConsumeLastBattleStartWasPvpReconnect(), Is.True);
        }

        [TestCase("run", "", DraftBattleLaunchMode.OnlineServerAi)]
        [TestCase("ai_challenge", "attempt-live", DraftBattleLaunchMode.OnlineAiChallenge)]
        public void QueuedServerAiReturn_ReconnectsToTheSameMatch(string gameMode, string attemptId,
            DraftBattleLaunchMode expected)
        {
            Assert.That(BattleAutoReturnRules.TryResolve("account-a", "run-1",
                LiveStatus("pve", gameMode, attemptId), null, out var target));
            BattleAutoReturnRules.QueueBattleLaunch(target);
            Assert.That(DraftRunSessionState.TryConsumePendingBattleStart(out _, out var mode), Is.True);
            Assert.That(mode, Is.EqualTo(expected));
            Assert.That(DraftRunSessionState.ActiveBattleIsReconnect, Is.True);
            Assert.That(DraftRunSessionState.ActiveBattleGameMode, Is.EqualTo(gameMode));
            Assert.That(DraftRunSessionState.ActiveAiChallengeAttemptId, Is.EqualTo(attemptId));
            Assert.That(DraftRunSessionState.TryConsumeLastPveReconnect(out var match, out var seconds), Is.True);
            Assert.That(match, Is.EqualTo("match-live"));
            Assert.That(seconds, Is.InRange(1, 42));
        }

        [Test]
        public void QueuedReservedGoldDungeon_StartsTheReservedAttemptInsteadOfAReconnect()
        {
            Assert.That(BattleAutoReturnRules.TryResolve("account-a", "run-1", null, ReservedChallenge("run-1"),
                out var target));
            BattleAutoReturnRules.QueueBattleLaunch(target);
            Assert.That(DraftRunSessionState.TryConsumePendingBattleStart(out _, out var mode), Is.True);
            Assert.That(mode, Is.EqualTo(DraftBattleLaunchMode.OnlineAiChallenge));
            Assert.That(DraftRunSessionState.ActiveBattleIsReconnect, Is.False);
            Assert.That(DraftRunSessionState.ActiveAiChallengeAttemptId, Is.EqualTo("attempt-reserved"));
            Assert.That(DraftRunSessionState.TryConsumeLastPveReconnect(out var match, out _), Is.True);
            Assert.That(match, Is.EqualTo("challenge-match"));
        }

        [Test]
        public void QueuedReturn_DropsAnotherAccountsLocalRunRecord()
        {
            DraftRunSessionState.EnsureAccountScope("account-a");
            DraftRunSessionState.ApplyServerRunRecord(5, 2);
            Assert.That(BattleAutoReturnRules.TryResolve("account-b", "run-b", LiveStatus("pvp"), null, out var target));
            BattleAutoReturnRules.QueueBattleLaunch(target);
            Assert.That(DraftRunSessionState.OwnerAccountId, Is.EqualTo("account-b"));
            Assert.That(DraftRunSessionState.Wins, Is.Zero);
            Assert.That(DraftRunSessionState.Losses, Is.Zero);
            Assert.That(DraftRunSessionState.HasPendingBattleStart, Is.True);
        }

        [Test]
        public void Attempts_CoolDownStopAfterThreeAndResetOnceTheBattleIsJoined()
        {
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 100d), Is.EqualTo(BattleAutoReturnDecision.Allowed));
            BattleAutoReturnAttempts.Record("a", "m", 100d);
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 105d), Is.EqualTo(BattleAutoReturnDecision.CoolingDown));
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 110d), Is.EqualTo(BattleAutoReturnDecision.Allowed));
            BattleAutoReturnAttempts.Record("a", "m", 110d);
            BattleAutoReturnAttempts.Record("a", "m", 120d);
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 500d), Is.EqualTo(BattleAutoReturnDecision.Exhausted));
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "other-match", 500d),
                Is.EqualTo(BattleAutoReturnDecision.Allowed));
            Assert.That(BattleAutoReturnAttempts.Evaluate("b", "m", 500d), Is.EqualTo(BattleAutoReturnDecision.Allowed));

            BattleAutoReturnAttempts.NotifyBattleJoined("a", "m");
            Assert.That(BattleAutoReturnAttempts.CountFor("a", "m"), Is.Zero);
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 500d), Is.EqualTo(BattleAutoReturnDecision.Allowed));
        }

        [Test]
        public void Attempts_ForgetOldTriesAndRejectMissingIds()
        {
            BattleAutoReturnAttempts.Record("a", "m", 0d);
            BattleAutoReturnAttempts.Record("a", "m", 20d);
            BattleAutoReturnAttempts.Record("a", "m", 40d);
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 100d), Is.EqualTo(BattleAutoReturnDecision.Exhausted));
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", "m", 40d + BattleAutoReturnAttempts.AttemptMemorySeconds),
                Is.EqualTo(BattleAutoReturnDecision.Allowed));
            Assert.That(BattleAutoReturnAttempts.Evaluate("", "m", 0d), Is.EqualTo(BattleAutoReturnDecision.Invalid));
            Assert.That(BattleAutoReturnAttempts.Evaluate("a", " ", 0d), Is.EqualTo(BattleAutoReturnDecision.Invalid));
        }

        [TestCase(true, true, false, false, false, 1, true, false, ExpectedResult = true)]
        [TestCase(false, true, false, false, false, 1, true, false, ExpectedResult = false, TestName = "SignedOut")]
        [TestCase(true, false, false, false, false, 1, true, false, ExpectedResult = false, TestName = "Background")]
        [TestCase(true, true, true, false, false, 1, true, false, ExpectedResult = false, TestName = "Tutorial")]
        [TestCase(true, true, false, true, false, 1, true, false, ExpectedResult = false, TestName = "CheckInFlight")]
        [TestCase(true, true, false, false, true, 1, true, false, ExpectedResult = false, TestName = "AlreadyReturning")]
        [TestCase(true, true, false, false, false, 0, true, false, ExpectedResult = false, TestName = "NoMenuScreen")]
        [TestCase(true, true, false, false, false, 1, false, false, ExpectedResult = false, TestName = "ScreenBusy")]
        [TestCase(true, true, false, false, false, 1, true, true, ExpectedResult = false, TestName = "ScreenPollsItself")]
        public bool Coordinator_PollsOnlyOnAnIdleMenuScreen(bool authenticated, bool foreground, bool tutorial,
            bool inFlight, bool launching, int hosts, bool allowLeaving, bool reportsStatus)
        {
            return BattleAutoReturnCoordinator.ShouldPoll(authenticated, foreground, tutorial, inFlight, launching,
                hosts, allowLeaving, reportsStatus);
        }

        [Test]
        public void Coordinator_ReadsEveryRegisteredScreenAndForgetsDestroyedOnes()
        {
            var idle = new FakeHost();
            var busy = new FakeHost { CanLeave = false, Reports = true };
            var go = new GameObject("DestroyedHost");
            go.SetActive(false);
            var destroyed = go.AddComponent<DraftSceneController>();
            try
            {
                BattleAutoReturnCoordinator.Register(idle);
                BattleAutoReturnCoordinator.Register(idle);
                BattleAutoReturnCoordinator.ReadHosts(out var count, out var allow, out var reports);
                Assert.That(count, Is.EqualTo(1), "A screen registers once.");
                Assert.That(allow, Is.True);
                Assert.That(reports, Is.False);

                BattleAutoReturnCoordinator.Register(busy);
                BattleAutoReturnCoordinator.Register(destroyed);
                Object.DestroyImmediate(go);
                BattleAutoReturnCoordinator.ReadHosts(out count, out allow, out reports);
                Assert.That(count, Is.EqualTo(2));
                Assert.That(allow, Is.False);
                Assert.That(reports, Is.True);
                Assert.That(BattleAutoReturnCoordinator.RegisteredHostCount, Is.EqualTo(2));
            }
            finally
            {
                BattleAutoReturnCoordinator.Unregister(idle);
                BattleAutoReturnCoordinator.Unregister(busy);
                if (go != null) Object.DestroyImmediate(go);
                BattleAutoReturnCoordinator.ReadHosts(out _, out _, out _);
            }

            Assert.That(BattleAutoReturnCoordinator.RegisteredHostCount, Is.Zero);
            Assert.That(BattleAutoReturnCoordinator.TryStart(null), Is.False);
        }

        [Test]
        public void Coordinator_NoticeCoversEveryMenuLayerAndBlocksInput()
        {
            var go = new GameObject("Coordinator");
            go.SetActive(false);
            try
            {
                var coordinator = go.AddComponent<BattleAutoReturnCoordinator>();
                typeof(BattleAutoReturnCoordinator).GetMethod("ShowOverlay", PrivateInstance)
                    .Invoke(coordinator, new object[] { BattleAutoReturnRules.BuildNoticeDetail(BattleAutoReturnKind.Pvp) });
                Assert.That(coordinator.IsOverlayVisible, Is.True);
                Assert.That(coordinator.OverlayTitleText, Is.EqualTo("진행 중인 전투로 복귀합니다"));
                Assert.That(coordinator.OverlayDetailText, Is.EqualTo("연결이 끊겼던 전투에 다시 접속합니다."));
                var canvas = go.GetComponentInChildren<Canvas>(true);
                Assert.That(canvas.name, Is.EqualTo(BattleAutoReturnCoordinator.OverlayObjectName));
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(canvas.sortingOrder, Is.GreaterThan(AccountLoginGateView.SortingOrder));
                Assert.That(canvas.sortingOrder, Is.GreaterThan(30000), "Above the settings gear.");
                var backdrop = go.GetComponentsInChildren<Image>(true).First(image => image.name == "Backdrop");
                Assert.That(backdrop.raycastTarget, Is.True);

                typeof(BattleAutoReturnCoordinator).GetMethod("HideOverlay", PrivateInstance).Invoke(coordinator, null);
                Assert.That(coordinator.IsOverlayVisible, Is.False);
            }
            finally { Object.DestroyImmediate(go); }

            Assert.That(BattleAutoReturnRules.BuildNoticeDetail(BattleAutoReturnKind.ReservedAiChallenge),
                Is.EqualTo("입장하던 골드 던전 전투를 이어서 시작합니다."));
        }

        [Test]
        public void StartScreen_RemovesTheSavedReconnectButtonAndKeepsTheMenu()
        {
            var root = new GameObject("StartRoot");
            root.SetActive(false);
            try
            {
                var controller = root.AddComponent<GameStartSceneController>();
                var layout = new GameObject("ButtonLayout", typeof(RectTransform), typeof(VerticalLayoutGroup));
                layout.transform.SetParent(new GameObject("CenterPanel", typeof(RectTransform)).transform, false);
                layout.transform.parent.SetParent(root.transform, false);
                var start = new GameObject("StartGameButton", typeof(RectTransform), typeof(Image), typeof(Button));
                start.transform.SetParent(layout.transform, false);
                var reconnect = new GameObject(GameStartSceneController.LegacyReconnectButtonName,
                    typeof(RectTransform), typeof(Image), typeof(Button));
                reconnect.transform.SetParent(layout.transform, false);
                new GameObject("ReconnectPvpButtonLabel", typeof(RectTransform), typeof(Text))
                    .transform.SetParent(reconnect.transform, false);
                var shop = new GameObject("ShopButton", typeof(RectTransform), typeof(Image), typeof(Button));
                shop.transform.SetParent(layout.transform, false);

                typeof(GameStartSceneController).GetMethod("RemoveLegacyReconnectButton", PrivateInstance)
                    .Invoke(controller, null);

                Assert.That(reconnect == null, Is.True);
                Assert.That(layout.transform.childCount, Is.EqualTo(2));
                Assert.That(layout.transform.GetChild(0).name, Is.EqualTo("StartGameButton"));
                Assert.That(layout.transform.GetChild(1).name, Is.EqualTo("ShopButton"));
                Assert.That(root.GetComponentsInChildren<Transform>(true)
                    .Any(t => t.name.Contains("Reconnect")), Is.False);

                Assert.That(controller.ReportsBattleReconnectStatus, Is.False);
                Assert.That(controller.CanLeaveForBattleAutoReturn, Is.EqualTo(AccountSessionState.IsAuthenticated),
                    "An idle start screen may be left only once signed in.");
                typeof(GameStartSceneController).GetField("_isStartingRun", PrivateInstance).SetValue(controller, true);
                Assert.That(controller.CanLeaveForBattleAutoReturn, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("_isLoadingBattleScene")]
        [TestCase("_isPreparingBattle")]
        [TestCase("_isPvpMatchmakingActive")]
        [TestCase("_isCancellingPvpMatchmaking")]
        [TestCase("_isSavingDraftPicks")]
        [TestCase("_isSavingCompletedDeck")]
        [TestCase("_isClaimingRewards")]
        [TestCase("_isAbandoningRun")]
        [TestCase("_isReturningToStartFromDeckBuilding")]
        public void DeckScreen_WaitsForItsOwnRequests(string busyField)
        {
            var go = new GameObject("DraftHost");
            go.SetActive(false);
            try
            {
                var controller = go.AddComponent<DraftSceneController>();
                Assert.That(controller.CanLeaveForBattleAutoReturn, Is.True);
                Assert.That(controller.ReportsBattleReconnectStatus, Is.True,
                    "The deck screen already polls the server every few seconds.");
                typeof(DraftSceneController).GetField(busyField, PrivateInstance).SetValue(controller, true);
                Assert.That(controller.CanLeaveForBattleAutoReturn, Is.False);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ShopAndCollection_WaitForPurchaseOrUpgrade()
        {
            var shopObject = new GameObject("ShopHost");
            var collectionObject = new GameObject("CollectionHost");
            shopObject.SetActive(false);
            collectionObject.SetActive(false);
            try
            {
                var shop = shopObject.AddComponent<ShopSceneController>();
                Assert.That(shop.CanLeaveForBattleAutoReturn, Is.True);
                Assert.That(shop.ReportsBattleReconnectStatus, Is.False);
                typeof(ShopSceneController).GetField("_isBusy", PrivateInstance).SetValue(shop, true);
                Assert.That(shop.CanLeaveForBattleAutoReturn, Is.False);

                var collection = collectionObject.AddComponent<OwnedCardsSceneController>();
                Assert.That(collection.CanLeaveForBattleAutoReturn, Is.True);
                Assert.That(collection.ReportsBattleReconnectStatus, Is.False);
                typeof(OwnedCardsSceneController).GetField("_isUpgradingCard", PrivateInstance).SetValue(collection, true);
                Assert.That(collection.CanLeaveForBattleAutoReturn, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(shopObject);
                Object.DestroyImmediate(collectionObject);
            }
        }

        [Test]
        public void TutorialReconnectLine_DescribesTheAutomaticReturn()
        {
            var steps = (TutorialStep[])typeof(TutorialSession)
                .GetField("Steps", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var reconnectLines = steps.Where(step => step.Cue == TutorialCue.Reconnect).ToArray();
            Assert.That(reconnectLines, Is.Not.Empty);
            Assert.That(reconnectLines[0].Dialogue, Does.Contain("70초"));
            Assert.That(reconnectLines[0].Dialogue, Does.Contain("자동"));
            foreach (var step in reconnectLines)
            {
                Assert.That(step.Dialogue, Does.Not.Contain("버튼"), step.Dialogue);
            }
        }
    }
}
