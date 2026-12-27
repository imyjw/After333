using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Online;
using Project333.Runtime.Presentation.Startup;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    // Daily Dungeon client (요일 던전, CC-20261212-08): texts, battle binding and automatic return.
    public sealed class DailyDungeonClientTests
    {
        private const string Account = "daily-test-account";

        [SetUp]
        public void SetUp()
        {
            DailyDungeonSessionState.EnsureAccountScope("reset-" + Guid.NewGuid().ToString("N"));
            DailyDungeonSessionState.EnsureAccountScope(Account);
        }

        [TearDown]
        public void TearDown()
        {
            DailyDungeonSessionState.EnsureAccountScope(string.Empty);
            DailyDungeonSessionState.Exit();
        }

        [Test]
        public void StartButtonLabel_ShowsTodayKindAndClampedCount()
        {
            Assert.That(DailyDungeonSessionState.BuildStartButtonLabel(null), Is.EqualTo("요일 던전"));
            var status = new DailyDungeonStatusResponse { RewardKind = "gold", AttemptLimit = 3, RemainingAttempts = 3 };
            Assert.That(DailyDungeonSessionState.BuildStartButtonLabel(status), Is.EqualTo("요일 던전 · 골드 (3/3)"));
            status.RewardKind = "card_pack"; status.RemainingAttempts = 5;
            Assert.That(DailyDungeonSessionState.BuildStartButtonLabel(status), Is.EqualTo("요일 던전 · 카드 (3/3)"));
            status.RewardKind = "stardust"; status.RemainingAttempts = -1;
            Assert.That(DailyDungeonSessionState.BuildStartButtonLabel(status), Is.EqualTo("요일 던전 · 별의 조각 (0/3)"));
            status.RewardKind = "tickets"; status.RemainingAttempts = 2;
            Assert.That(DailyDungeonSessionState.BuildStartButtonLabel(status), Is.EqualTo("요일 던전 · 티켓 (2/3)"));
        }

        [TestCase("Monday", "월요일")]
        [TestCase("Thursday", "목요일")]
        [TestCase("Sunday", "일요일")]
        public void DayNames_AreKorean(string day, string expected)
        {
            Assert.That(DailyDungeonSessionState.DayName(day), Is.EqualTo(expected));
        }

        [Test]
        public void DungeonNamesRewardsAndTimer_FollowTheSchedule()
        {
            Assert.That(DailyDungeonSessionState.DungeonName("gold"), Is.EqualTo("골드 던전"));
            Assert.That(DailyDungeonSessionState.DungeonName("card_pack"), Is.EqualTo("카드 던전"));
            Assert.That(DailyDungeonSessionState.DungeonName("stardust"), Is.EqualTo("별의 조각 던전"));
            Assert.That(DailyDungeonSessionState.DungeonName("tickets"), Is.EqualTo("티켓 던전"));
            Assert.That(DailyDungeonSessionState.RewardText("gold", 33), Is.EqualTo("골드 33"));
            Assert.That(DailyDungeonSessionState.RewardText("card_pack", 1), Is.EqualTo("카드팩 1개 (카드 5장씩)"));
            Assert.That(DailyDungeonSessionState.RewardText("stardust", 1), Is.EqualTo("별의 조각 1개"));
            Assert.That(DailyDungeonSessionState.RewardText("tickets", 1), Is.EqualTo("게임 티켓 1개"));
            var reset = new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
            Assert.That(DailyDungeonSessionState.FormatTimeUntil(reset, reset.AddHours(-5).AddMinutes(-2).AddSeconds(-3)),
                Is.EqualTo("05:02:03"));
            Assert.That(DailyDungeonSessionState.FormatTimeUntil(reset, reset.AddSeconds(5)), Is.EqualTo("00:00:00"));
        }

        [Test]
        public void BattleBinding_OnlyMatchesItsOwnAttempt_AndClearsWithAccountChange()
        {
            DailyDungeonSessionState.Enter(Account);
            DailyDungeonSessionState.SetBattleBinding("attempt-1", "draft-1", "deck-1");
            Assert.That(DailyDungeonSessionState.IsActive, Is.True);
            Assert.That(DailyDungeonSessionState.TryGetBattleBinding("ATTEMPT-1", out var draft, out var deck), Is.True);
            Assert.That((draft, deck), Is.EqualTo(("draft-1", "deck-1")));
            Assert.That(DailyDungeonSessionState.TryGetBattleBinding("bonus-attempt", out _, out _), Is.False,
                "A Bonus Dungeon attempt keeps joining with the paid run.");
            Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("attempt-1"));
            DailyDungeonSessionState.EnsureAccountScope("someone-else");
            Assert.That(DailyDungeonSessionState.IsActive, Is.False);
            Assert.That(DailyDungeonSessionState.TryGetBattleBinding("attempt-1", out _, out _), Is.False);
            Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty);
        }

        [Test]
        public void ResultText_DescribesEachRewardKind()
        {
            AiChallengeAttemptResponse Win(string kind) => new AiChallengeAttemptResponse
            {
                Status = "completed", Won = true, Kind = "daily", DailyRewardKind = kind,
                RewardGold = 33, RewardStardust = 1, RewardTickets = 1,
                RewardCardIds = new[] { "Goblin", "Goblin", "firebolt", "A-301", "Meteor" }
            };
            Assert.That(DraftSceneController.BuildDailyResultText(Win("gold")), Is.EqualTo("요일 던전 승리 · 골드 +33"));
            Assert.That(DraftSceneController.BuildDailyResultText(Win("stardust")), Is.EqualTo("요일 던전 승리 · 별의 조각 +1"));
            Assert.That(DraftSceneController.BuildDailyResultText(Win("tickets")), Is.EqualTo("요일 던전 승리 · 게임 티켓 +1"));
            Assert.That(DraftSceneController.BuildDailyResultText(Win("card_pack")), Is.EqualTo("요일 던전 승리 · 카드팩 1개 (카드 5장)"));
            var spare = Win("card_pack");
            spare.SurplusGold = 20;
            spare.SurplusConversions = new[] { new CardCopyConversionDto { CardId = "RedDragon", Copies = 2, Gold = 20 } };
            Assert.That(DraftSceneController.BuildDailyResultText(spare), Is.EqualTo("요일 던전 승리 · 카드팩 1개 (카드 5장) · 완성 카드 2장 → 골드 +20"));
            var inventoryPackWin = new AiChallengeAttemptResponse
            {
                Status = "completed", Won = true, Kind = "daily", DailyRewardKind = "card_pack",
                RewardPackId = "general_5"
            };
            Assert.That(DraftSceneController.BuildDailyResultText(inventoryPackWin),
                Is.EqualTo("요일 던전 승리 · 일반 카드팩 1개 (보관함 지급 · 개봉 화면에서 열기)"));
            Assert.That(DraftSceneController.BuildDailyResultText(new AiChallengeAttemptResponse { Status = "completed", Won = false }),
                Is.EqualTo("요일 던전 종료 · 보상 없음"));
            Assert.That(DraftSceneController.BuildDailyResultText(new AiChallengeAttemptResponse { Status = "canceled" }),
                Does.Contain("취소"));
        }

        [Test]
        public void AutoReturn_ReservedDailyAttempt_LaunchesWithTheDailyDeckAndDailyReturn()
        {
            var daily = new DailyDungeonStatusResponse
            {
                PendingAttempt = new AiChallengeAttemptResponse
                {
                    AttemptId = "daily-attempt", MatchId = "challenge-1", RunId = "daily-draft", DeckId = "daily-deck",
                    Status = "reserved", Kind = "daily"
                }
            };
            Assert.That(BattleAutoReturnRules.TryResolveDailyReserved(Account, daily, out var target), Is.True);
            BattleAutoReturnRules.ApplyDailyDungeonBinding(target, daily.PendingAttempt);
            Assert.That(target.IsDailyDungeon, Is.True);
            Assert.That(target.Kind, Is.EqualTo(BattleAutoReturnKind.ReservedAiChallenge));
            Assert.That(BattleAutoReturnRules.BuildNoticeDetail(target), Is.EqualTo("입장하던 요일 던전 전투를 이어서 시작합니다."));
            try
            {
                BattleAutoReturnRules.QueueBattleLaunch(target);
                Assert.That(DailyDungeonSessionState.IsActive, Is.True, "The battle returns to the Daily Dungeon screen.");
                Assert.That(DailyDungeonSessionState.TryGetBattleBinding("daily-attempt", out var draft, out var deck), Is.True);
                Assert.That((draft, deck), Is.EqualTo(("daily-draft", "daily-deck")));
            }
            finally
            {
                DraftRunSessionState.TryConsumePendingBattleStart(out _);
            }

            Assert.That(BattleAutoReturnRules.TryResolveDailyReserved(Account,
                new DailyDungeonStatusResponse { PendingAttempt = new AiChallengeAttemptResponse { Status = "active",
                    AttemptId = "a", MatchId = "m", RunId = "r", DeckId = "d" } }, out _), Is.False,
                "Only a reserved (not yet joined) attempt is launched from the daily status.");
            Assert.That(BattleAutoReturnRules.TryResolveDailyReserved(Account, null, out _), Is.False);
        }

        [Test]
        public void AutoReturn_OtherBattles_LeaveDailyMode()
        {
            DailyDungeonSessionState.Enter(Account);
            var target = new BattleAutoReturnTarget
            {
                AccountId = Account, MatchId = "pvp-1", RemainingSeconds = 30, Kind = BattleAutoReturnKind.Pvp,
                Status = new PvpReconnectStatusResponse { HasReconnectableBattle = true, MatchId = "pvp-1", RemainingSeconds = 30 }
            };
            BattleAutoReturnRules.ApplyDailyDungeonBinding(target, new AiChallengeAttemptResponse { Kind = "bonus" });
            Assert.That(target.IsDailyDungeon, Is.False);
            try
            {
                BattleAutoReturnRules.QueueBattleLaunch(target);
                Assert.That(DailyDungeonSessionState.IsActive, Is.False, "A normal battle returns to the run screen.");
            }
            finally
            {
                DraftRunSessionState.TryConsumePendingBattleStart(out _);
            }
        }

        [Test]
        public void DailyRoom_UsesOrderedHistory_AndAllowsCarryOverEvenWithZeroAttempts()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Draft_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var view = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DraftSceneController>(true)).Single();
                DailyDungeonSessionState.Enter(Account);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                T Get<T>(string key) => (T)typeof(DraftSceneController).GetField(key,flags).GetValue(view);
                void Refresh() => typeof(DraftSceneController).GetMethod("RefreshStaticUi",flags).Invoke(view,null);
                var status = new DailyDungeonStatusResponse
                {
                    DayOfWeek = "Sunday", RewardKind = "tickets", RewardAmount = 1, RemainingAttempts = 1,
                    ServerNowUtc = DateTimeOffset.UtcNow, NextResetUtc = DateTimeOffset.UtcNow.AddHours(1),
                    Draft = new DailyDungeonDraftResponseDto { DeckId = "ready", Status = "ready" },
                    History = new[] {
                        new DailyOutcomeDto { Outcome = "win", RewardKind = "tickets", Amount = 1 },
                        new DailyOutcomeDto { Outcome = "draw", RewardKind = "tickets" }
                    }
                };
                typeof(DraftSceneController).GetField("_dailyStatus",flags).SetValue(view,status);
                Refresh();
                var slots = Get<Image[]>("_gates");
                Assert.That(slots.Length, Is.EqualTo(3));
                Assert.That(slots.Select(slot=>slot.sprite).Distinct().Count(), Is.EqualTo(3));
                Assert.That((slots[0].sprite.texture.width, slots[0].sprite.texture.height), Is.EqualTo((27, 13)));
                Assert.That((slots[1].sprite.texture.width, slots[1].sprite.texture.height), Is.EqualTo((27, 13)),
                    "Draw uses a 27x13 gray DRAW badge matching Win and Loss.");
                Assert.That(Get<Text>("_todayTotal").text, Does.EndWith("+1"));
                Assert.That(Get<Text>("_lastBattle").text, Is.Empty, "Today's outcomes are already shown in the 3 attempt slots.");
                Assert.That(Get<Text>("_lastAmount").text, Is.Empty);
                Assert.That(Get<Image>("_lastMark").enabled, Is.False);
                Assert.That(Get<Button>("_startPveBattleButton").gameObject.activeSelf, Is.False);

                status.RemainingAttempts = 0;
                status.History = status.History.Concat(new[]{new DailyOutcomeDto { Outcome = "loss" }}).ToArray();
                Refresh();
                Assert.That(Get<Text>("_todayTotal").text, Is.Empty);
                Assert.That(Get<Text>("_lastBattle").text, Is.Empty);
                Assert.That(Get<Image>("_lastMark").enabled, Is.False);
                Assert.That(Get<Text>("_tomorrow").text, Does.Contain("골드 던전"));
                Assert.That(Get<Button>("_dailyHome").gameObject.activeSelf, Is.True);

                status.PendingAttempt = new AiChallengeAttemptResponse { Kind = "daily", Status = "active",
                    AttemptId = "old", MatchId = "match", RunId = "draft", DeckId = "previous" };
                status.Draft = null;
                Refresh();
                Assert.That(Get<Button>("_dailyHome").gameObject.activeSelf, Is.False);
                Assert.That(Get<Button>("_startPvpBattleButton").interactable, Is.True);
                Assert.That(Get<Text>("_startPvpBattleButtonLabel").text, Is.EqualTo("전투 이어하기"));
                status.NextResetUtc = status.ServerNowUtc.AddSeconds(-1);
                Refresh();
                Assert.That(Get<Button>("_startPvpBattleButton").interactable, Is.False);
                Assert.That(Get<Button>("_startPveBattleButton").interactable, Is.False);
            }
            finally { EditorSceneManager.CloseScene(scene,true); }
        }

        [Test]
        public void YesterdayReceipt_ShowsActualGrantWithoutChangingTodaysScheduleOrAttempts()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Draft_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var view = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DraftSceneController>(true)).Single();
                DailyDungeonSessionState.Enter(Account);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                T Get<T>(string key) => (T)typeof(DraftSceneController).GetField(key,flags).GetValue(view);
                void Refresh() => typeof(DraftSceneController).GetMethod("RefreshStaticUi",flags).Invoke(view,null);
                var status = new DailyDungeonStatusResponse
                {
                    DayOfWeek = "Tuesday", DungeonDay = "2026-12-22", RewardKind = "card_pack", RewardAmount = 1,
                    RemainingAttempts = 3, History = Array.Empty<DailyOutcomeDto>(),
                    ServerNowUtc = DateTimeOffset.UtcNow, NextResetUtc = DateTimeOffset.UtcNow.AddHours(8)
                };
                typeof(DraftSceneController).GetField("_dailyStatus",flags).SetValue(view,status);
                var receipt = new AiChallengeAttemptResponse
                {
                    AttemptId = "yesterday", Status = "completed", Kind = "daily", Won = true,
                    DungeonDay = "2026-12-21", DailyRewardKind = "gold", RewardGold = 33
                };
                typeof(DraftSceneController).GetField("_lastDailyReceipt",flags).SetValue(view,receipt);
                Refresh();
                Assert.That(Get<Text>("_perWin").text, Does.EndWith("+1"));
                Assert.That(Get<Text>("_lastBattle").text, Does.Contain("전날"));
                Assert.That(Get<Text>("_lastAmount").text, Is.EqualTo("+33"));
                Assert.That(Get<Text>("_todayTotal").text, Is.Empty);
                Assert.That(Get<Text>("_challengeCount").text, Does.EndWith("3/3"));
                Assert.That(Get<Image[]>("_gates").Select(x=>x.sprite).Distinct().Count(), Is.EqualTo(1));
                Assert.That(Get<Image>("_flight"), Is.Null, "Rendering history must not play the award again.");
                DailyDungeonSessionState.SetBattleBinding("awaiting","draft","deck");
                Refresh();
                Assert.That(Get<Text>("_lastAmount").text, Is.Empty);
                Assert.That(Get<Button>("_startPveBattleButton").interactable, Is.False);
                DailyDungeonSessionState.ClearPendingResult("awaiting");
                DailyDungeonSessionState.ClearBattleBinding();
                Refresh();
                Assert.That(Get<Button>("_startPveBattleButton").interactable, Is.True);
                Assert.That(Get<Button>("_startPvpBattleButton").interactable, Is.False);
                Assert.That(Get<Button>("_dailyHome").gameObject.activeSelf, Is.False);
            }
            finally { EditorSceneManager.CloseScene(scene,true); }
        }

        [Test]
        public void ActualStartScene_AddsOneDailyDungeonButtonRightAfterStart()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var start = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true)).Single();
                var materialize = start.GetType().GetMethod("MaterializeMissingStartUiObjects", BindingFlags.Instance | BindingFlags.NonPublic);
                materialize.Invoke(start, null);
                materialize.Invoke(start, null);
                var button = start.DailyDungeonButton;
                Assert.That(button, Is.Not.Null);
                var siblings = button.transform.parent.Cast<Transform>().ToArray();
                Assert.That(siblings.Count(t => t.name == GameStartSceneController.DailyDungeonButtonName), Is.EqualTo(1));
                var startButton = siblings.First(t => t.name == "StartGameButton");
                var shopButton = siblings.First(t => t.name == "ShopButton");
                Assert.That(button.transform.GetSiblingIndex(), Is.EqualTo(startButton.GetSiblingIndex() + 1),
                    "User 2026-12-12: between 게임 시작 and 상점.");
                Assert.That(shopButton.GetSiblingIndex(), Is.GreaterThan(button.transform.GetSiblingIndex()));
                Assert.That(button.onClick.GetPersistentEventCount(), Is.Zero, "The copied shop click target is removed.");
                Assert.That(button.GetComponentInChildren<Text>(true).text, Does.StartWith("요일 던전"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
