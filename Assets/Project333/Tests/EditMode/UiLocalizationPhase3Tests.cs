using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-01 phase 3: run flow — draft / deck building, Daily Dungeon, run rewards and matchmaking.
    public sealed class UiLocalizationPhase3Tests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
            After333Localization.ResetForTests();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            _created.Clear();
            foreach (var item in _savedSession) item.Key.SetValue(null, item.Value);
            _savedSession.Clear();
            DailyDungeonSessionState.EnsureAccountScope("phase3-reset");
            DailyDungeonSessionState.Exit();
            DraftRunSessionState.ResetForNewDraft();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [Test]
        public void UiCatalogs_IncludePhase3KeysWithZeroValidatorIssues()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            Project333CardLocalizationValidatorMenu.RunUiValidation(errors, warnings);
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            Assert.That(warnings, Is.Empty, string.Join("\n", warnings));
            var keys = After333Localization.GetRegisteredUiKeys();
            Assert.That(keys.Count, Is.GreaterThanOrEqualTo(630));
            foreach (var prefix in new[] { "draft.", "daily.", "reward.", "match." })
                Assert.That(keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal)), Is.True, prefix);
        }

        [Test]
        public void EnglishCatalog_ContainsNoKorean()
        {
            foreach (var key in After333Localization.GetRegisteredUiKeys())
            {
                Assert.That(After333Localization.TryGetUiString(key, GameLanguage.English, out var english), Is.True, key);
                Assert.That(UiLocalizationSourceScan.ContainsHangul(english), Is.False, key + ": " + english);
            }
        }

        [Test]
        public void Phase3Sources_HaveNoKoreanLiteralsOutsideTheCatalog()
        {
            UiLocalizationSourceScan.AssertNoKoreanLiterals(
                new[]
                {
                    "Presentation/Draft/DraftOverlayPresenter.cs",
                    "Presentation/Draft/DraftOverlayPresenter.DeckBuilding.cs",
                    "Presentation/Draft/DraftOverlayPresenter.Reroll.cs",
                    "Presentation/Draft/DraftPvpMatchmakingOverlayView.cs",
                    "Presentation/Draft/DraftRunSessionState.cs",
                    "Presentation/Draft/DraftSceneController.cs",
                    "Presentation/Draft/DraftSceneController.DailyDungeon.cs",
                    "Presentation/Draft/DraftSceneController.TutorialPractice.cs",
                    "Presentation/Draft/RunRewardDisplayContent.cs",
                    "Presentation/Draft/RunRewardRevealView.cs",
                    "Application/Accounts/DailyDungeonSessionState.cs",
                    "Application/Accounts/DailyDungeonClient.cs",
                    "Application/Accounts/EconomyConfigState.cs",
                });
        }

        [Test]
        public void Relocalize_SwitchesDisplayedTextBothWays_AndKeepsUnknownText()
        {
            var auto = After333Localization.Tf("draft.status_auto_return_seconds", 42);
            var nested = After333Localization.Tf("draft.status_abandon_failed", After333Localization.T("error.session_expired"));
            var ad = After333Localization.Tf("ad.err_cooldown", 5);
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.Relocalize(auto), Is.EqualTo("Returning to your battle in progress. (42s)"));
            Assert.That(After333Localization.Relocalize(nested),
                Is.EqualTo("Could not abandon the run. Your session has expired. Please sign in again."));
            Assert.That(After333Localization.Relocalize(ad), Is.EqualTo("Next ad reward available in 5s."));
            Assert.That(After333Localization.Relocalize("닉네임333"), Is.EqualTo("닉네임333"), "Player text is never translated.");
            Assert.That(After333Localization.Relocalize("Ready."), Is.EqualTo("Ready."));
            Assert.That(After333Localization.LocalizeKoreanMessage("매칭을 취소했습니다."), Is.EqualTo("Matchmaking canceled."));

            var english = After333Localization.Relocalize(auto);
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.Relocalize(english), Is.EqualTo(auto));
            Assert.That(After333Localization.LocalizeKoreanMessage("매칭을 취소했습니다."), Is.EqualTo("매칭을 취소했습니다."));
            Assert.That(After333Localization.LocalizeAuthored("내 맞춤 문구", "draft.claim_rewards"), Is.EqualTo("내 맞춤 문구"));
        }

        [Test]
        public void DeckBuildingScene_SwitchesOfferDeckSummaryAndErrorLive()
        {
            WithScene("Assets/DeckBuilding_VSlice.unity", scene =>
            {
                var presenter = Single<DraftOverlayPresenter>(scene);
                var host = new FakeHost();
                presenter.Bind(host);
                var card = host.Add(CreateCard("common_a"));
                presenter.ShowOffer(new DraftOffer(new[] { card, card, card }, 1, true), new List<string>());
                var deckTitle = Field<Text>(presenter, "_deckPanelTitleText");
                var deckList = Field<Text>(presenter, "_deckListText");
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.LegendaryOfferTitle));
                Assert.That(deckTitle.text, Is.EqualTo("현재 덱 (0/33)"));
                Assert.That(deckList.text, Is.EqualTo(DraftOverlayPresenter.EmptyDeckText));

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(presenter.TitleTextValue, Is.EqualTo("Choose 1 card to complete your deck."));
                Assert.That(presenter.StatusTextValue, Is.EqualTo("Hold a card to view its details."));
                Assert.That(deckTitle.text, Is.EqualTo("Current Deck (0/33)"));
                Assert.That(deckList.text, Is.EqualTo("No cards picked yet."));
                Assert.That(presenter.DeckSummaryTypeText, Is.EqualTo("Units 0 · Buildings 0 · Spells 0"));
                Assert.That(presenter.DeckSummaryCivilizationText, Is.EqualTo("Fantasy 0 · Murim 0 · Sci-Fi 0 · Neutral 0"));
                Assert.That(DraftOverlayPresenter.FormatRerollLabel(2, 3), Is.EqualTo("Reroll 2/3"));

                presenter.ShowOffer(new DraftOffer(new[] { card, card, card }, 2, false), new List<string> { "common_a" });
                Assert.That(presenter.TitleTextValue, Is.EqualTo("Choose 1 card to complete your deck."));
                Assert.That(deckTitle.text, Is.EqualTo("Current Deck (1/33)"));

                presenter.ShowValidationMessage(After333Localization.T("draft.run_already_ended"));
                Assert.That(presenter.TitleTextValue, Is.EqualTo("Deck Building Unavailable"));
                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.ErrorTitle));
                Assert.That(presenter.StatusTextValue, Is.EqualTo("이 런은 이미 끝났습니다. 시작 화면으로 돌아가주세요."));
            });
        }

        [Test]
        public void DraftScene_SwitchesHeadingsButtonsAndStatusLive()
        {
            WithScene("Assets/Draft_VSlice.unity", scene =>
            {
                var controller = Single<DraftSceneController>(scene);
                Invoke(controller, "RefreshStaticUi");
                var sceneTitle = LabelAt(controller, "HeaderPanel/SceneTitle");
                var runHeading = LabelAt(controller, "RunStatusPanel/RunStatusHeading");
                var battleHeading = LabelAt(controller, "ControlPanel/BattleModeHeading");
                var deckTitle = LabelAt(controller, "DeckPanel/DeckTitleText");
                var pve = Field<Text>(controller, "_startPveBattleButtonLabel");
                var pvp = Field<Text>(controller, "_startPvpBattleButtonLabel");
                var status = Field<Text>(controller, "_statusText");
                Assert.That(sceneTitle.text, Is.EqualTo("전투 준비"));
                Assert.That(runHeading.text, Is.EqualTo("이번 런"));
                Assert.That(battleHeading.text, Is.EqualTo("다음 전투"));
                Assert.That(deckTitle.text, Is.EqualTo("현재 덱"));
                Assert.That(pve.text, Is.EqualTo("보너스 던전 (0/33)"));
                Assert.That(pvp.text, Is.EqualTo("전투 (0/33)"));
                Invoke(controller, "SetStatus", After333Localization.T("match.cancelled"));

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(sceneTitle.text, Is.EqualTo("Battle Prep"));
                Assert.That(runHeading.text, Is.EqualTo("This Run"));
                Assert.That(battleHeading.text, Is.EqualTo("Next Battle"));
                Assert.That(deckTitle.text, Is.EqualTo("Current Deck"));
                Assert.That(pve.text, Is.EqualTo("Bonus Dungeon (0/33)"));
                Assert.That(pvp.text, Is.EqualTo("Battle (0/33)"));
                Assert.That(status.text, Is.EqualTo("Matchmaking canceled."));
                foreach (var label in new[] { sceneTitle, runHeading, battleHeading, deckTitle, pve, pvp })
                    UiLocalizationSourceScan.AssertFits(label);

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(sceneTitle.text, Is.EqualTo("전투 준비"));
                Assert.That(pve.text, Is.EqualTo("보너스 던전 (0/33)"));
                Assert.That(status.text, Is.EqualTo("매칭을 취소했습니다."));
            });
        }

        [Test]
        public void DraftScene_DailyDungeonMode_SwitchesLive()
        {
            WithScene("Assets/Draft_VSlice.unity", scene =>
            {
                var controller = Single<DraftSceneController>(scene);
                DailyDungeonSessionState.Enter("phase3-account");
                typeof(DraftSceneController).GetField("_dailyStatus", Hidden).SetValue(controller, new DailyDungeonStatusResponse
                {
                    DayOfWeek = "Wednesday", RewardKind = DailyDungeonClient.RewardStardust, RewardAmount = 1,
                    AttemptLimit = 3, RemainingAttempts = 2,
                    ServerNowUtc = DateTimeOffset.UtcNow, NextResetUtc = DateTimeOffset.UtcNow.AddHours(5),
                });
                Invoke(controller, "RefreshStaticUi");
                var dungeon = Field<Text>(controller, "_dungeon");
                var day = Field<Text>(controller, "_dayName");
                var reward = Field<Text>(controller, "_perWin");
                var count = Field<Text>(controller, "_challengeCount");
                var build = Field<Text>(controller, "_startPveBattleButtonLabel");
                var enter = Field<Text>(controller, "_startPvpBattleButtonLabel");
                var title = LabelAt(controller, "HeaderPanel/SceneTitle");
                var reset = LabelAt(controller, "HeaderPanel/Reset");
                Assert.That(title.text, Is.EqualTo("요일 던전"));
                Assert.That(day.text, Is.EqualTo("수요일"));
                Assert.That(dungeon.text, Is.EqualTo("별의 조각 던전"));
                Assert.That(reward.text, Is.EqualTo("승리 보상   +1"));
                Assert.That(reset.text, Does.StartWith("초기화까지 "));
                Assert.That(build.text, Is.EqualTo("덱 빌딩"));
                Assert.That(enter.text, Is.EqualTo("요일 던전 입장"));
                Assert.That(count.text, Does.EndWith("2/3"));
                Assert.That(Field<Image[]>(controller, "_weekIcons").Length, Is.EqualTo(7));

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(title.text, Is.EqualTo("Daily Dungeon"));
                Assert.That(day.text, Is.EqualTo("Wednesday"));
                Assert.That(dungeon.text, Is.EqualTo("Stardust Dungeon"));
                Assert.That(reward.text, Is.EqualTo("Per win   +1"));
                Assert.That(reset.text, Does.StartWith("Resets in "));
                Assert.That(build.text, Is.EqualTo("Build Deck"));
                Assert.That(enter.text, Is.EqualTo("Enter Daily Dungeon"));
                Assert.That(count.text, Does.EndWith("2/3"));
                Assert.That(Field<Text>(controller, "_emptyDetail").text, Does.Contain("33 cards"));
                foreach (var label in new[] { dungeon, day, reward, count, build, enter })
                    UiLocalizationSourceScan.AssertFits(label);

                typeof(DraftSceneController).GetField("_isDailyBusy", Hidden).SetValue(controller, true);
                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(enter.text, Is.EqualTo("요일 던전 입장"));
                Assert.That(Field<Button>(controller, "_startPvpBattleButton").interactable, Is.False);
            });
        }

        [Test]
        public void Lobby_BonusResult_UsesConfirmedGoldAndNeverLabelsLossWithGold()
        {
            WithScene("Assets/Draft_VSlice.unity", scene =>
            {
                var controller = Single<DraftSceneController>(scene);
                DraftRunSessionState.ApplyAuthoritativeBattleMode("ai_challenge", "bonus-ui");
                foreach (bool won in new[] { true, false })
                {
                    DraftRunSessionState.RecordAiChallengeOutcome(won, false);
                    DraftRunSessionState.ApplyAiChallengeReceipt(new AiChallengeAttemptResponse
                    {
                        AttemptId = "bonus-ui", Status = "completed", Won = won, RewardGold = won ? 10 : 0
                    });
                    Invoke(controller, "RefreshStaticUi");
                    var result = Field<Text>(controller, "_outcome");
                    Assert.That(result.text, Is.EqualTo(won ? "+10 GOLD" : string.Empty));
                    var badge = Field<Image>(controller, "_resultIcon");
                    Assert.That(badge.sprite, Is.SameAs(controller.transform.Find(
                        "RunStatusPanel/Score/" + (won ? "Win" : "Loss")).GetComponent<Image>().sprite));
                }
            });
        }

        [Test]
        public void Lobby_ThisRunPanel_OmitsProgressBarAndShowsTightIconOnlyLastBattle()
        {
            WithScene("Assets/Draft_VSlice.unity", scene =>
            {
                var controller = Single<DraftSceneController>(scene);
                DraftRunSessionState.SetLastBattleOutcome(DraftBattleOutcome.Defeat);
                Invoke(controller, "RefreshStaticUi");
                Canvas.ForceUpdateCanvases();

                var score = controller.transform.Find("RunStatusPanel/Score");
                Assert.That(score, Is.Not.Null);
                Assert.That(score.Find("Track"), Is.Null, "Progress bar must be removed from This Run panel.");
                Assert.That(score.Find("Goal"), Is.Null, "33-win countdown label must be removed from This Run panel.");

                var caption = score.Find("Last")?.GetComponent<Text>();
                var badge = Field<Image>(controller, "_resultIcon");
                var outcome = Field<Text>(controller, "_outcome");
                Assert.That(caption, Is.Not.Null);
                Assert.That(caption.text, Is.EqualTo("직전 전투:"));
                Assert.That(badge.enabled, Is.True);
                Assert.That(badge.sprite, Is.SameAs(score.Find("Loss").GetComponent<Image>().sprite));
                Assert.That(outcome.text, Is.Empty, "Loss must show icon only without '패배' text.");

                var captionRight = caption.rectTransform.anchoredPosition.x + Mathf.Ceil(caption.preferredWidth);
                var badgeLeft = badge.rectTransform.anchoredPosition.x - badge.rectTransform.sizeDelta.x * 0.5f;
                Assert.That(badgeLeft - captionRight, Is.InRange(6f, 16f),
                    "Last battle icon sits tightly right after '직전 전투:'.");

                DraftRunSessionState.SetLastBattleOutcome(DraftBattleOutcome.Victory);
                Invoke(controller, "RefreshStaticUi");
                Assert.That(badge.sprite, Is.SameAs(score.Find("Win").GetComponent<Image>().sprite));
                Assert.That(outcome.text, Is.Empty, "Normal win must show icon only without '승리' text.");

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(caption.text, Is.EqualTo("Last battle:"));
                Assert.That(outcome.text, Is.Empty);
                var enCaptionRight = caption.rectTransform.anchoredPosition.x + Mathf.Ceil(caption.preferredWidth);
                var enBadgeLeft = badge.rectTransform.anchoredPosition.x - badge.rectTransform.sizeDelta.x * 0.5f;
                Assert.That(enBadgeLeft - enCaptionRight, Is.InRange(6f, 16f),
                    "English 'Last battle:' keeps the same tight spacing.");

                DraftRunSessionState.SetLastBattleOutcome(DraftBattleOutcome.Draw);
                Invoke(controller, "RefreshStaticUi");
                Assert.That(badge.enabled, Is.True);
                Assert.That(outcome.text, Is.EqualTo("Draw"));
            });
        }

        [Test]
        public void Lobby_RunOutcomeHistory_RendersOrderedGreenStarsAndRedTrianglesRightOfLoss()
        {
            WithScene("Assets/Draft_VSlice.unity", scene =>
            {
                var controller = Single<DraftSceneController>(scene);
                DraftRunSessionState.ResetForNewDraft();
                Invoke(controller, "RefreshStaticUi");
                Canvas.ForceUpdateCanvases();

                var history = controller.transform.Find("RunStatusPanel/Score/History");
                Assert.That(history, Is.Not.Null);
                var activeAtStart = Enumerable.Range(0, history.childCount)
                    .Count(i => history.GetChild(i).gameObject.activeSelf);
                Assert.That(activeAtStart, Is.Zero, "Before any battle, no Win/Loss markers are shown.");

                // 1 win -> 1 loss -> 1 win ("WLW")
                DraftRunSessionState.ApplyServerRunRecord(2, 1, "WLW");
                Invoke(controller, "RefreshStaticUi");
                Canvas.ForceUpdateCanvases();

                var losses = Field<Text>(controller, "_losses").rectTransform;
                var lossesRight = losses.anchoredPosition.x + losses.sizeDelta.x;
                var m0 = history.Find("Result0").GetComponent<Image>();
                var m1 = history.Find("Result1").GetComponent<Image>();
                var m2 = history.Find("Result2").GetComponent<Image>();
                Assert.That(m0.gameObject.activeSelf && m1.gameObject.activeSelf && m2.gameObject.activeSelf, Is.True);
                Assert.That(m0.sprite, Is.Not.Null);
                Assert.That(m1.sprite, Is.Not.Null);
                Assert.That(m0.sprite, Is.SameAs(m2.sprite), "1st and 3rd results are both wins (green star).");
                Assert.That(m0.sprite, Is.Not.SameAs(m1.sprite), "2nd result is loss (red X).");

                var x0 = m0.rectTransform.anchoredPosition.x;
                var x1 = m1.rectTransform.anchoredPosition.x;
                var x2 = m2.rectTransform.anchoredPosition.x;
                Assert.That(x0 - m0.rectTransform.sizeDelta.x * 0.5f, Is.GreaterThan(lossesRight),
                    "Markers start strictly to the right of the Loss count.");
                Assert.That(x1, Is.GreaterThan(x0));
                Assert.That(x2, Is.GreaterThan(x1));
                Assert.That(m0.rectTransform.anchoredPosition.y, Is.EqualTo(m2.rectTransform.anchoredPosition.y).Within(0.01f));

                // Long run (35 battles: 33W + 2L) wraps cleanly within panel bounds without clipping.
                var longHistory = "WL" + new string('W', 15) + "L" + new string('W', 17);
                DraftRunSessionState.ApplyServerRunRecord(33, 2, longHistory);
                Invoke(controller, "RefreshStaticUi");
                Canvas.ForceUpdateCanvases();
                var panelWidth = ((RectTransform)controller.transform.Find("RunStatusPanel/Score")).rect.width;
                var lastMarker = history.Find("Result34").GetComponent<Image>();
                Assert.That(lastMarker.gameObject.activeSelf, Is.True);
                Assert.That(lastMarker.rectTransform.anchoredPosition.x + lastMarker.rectTransform.sizeDelta.x * 0.5f,
                    Is.LessThanOrEqualTo(panelWidth));
                Assert.That(lastMarker.rectTransform.anchoredPosition.y, Is.LessThan(m0.rectTransform.anchoredPosition.y),
                    "Long history wraps onto subsequent rows cleanly.");
            });
        }

        [Test]
        public void MatchmakingOverlay_SwitchesMessageAndButtonLive()
        {
            var overlay = DraftPvpMatchmakingOverlayView.GetOrCreate(SceneManager.GetActiveScene());
            _created.Add(overlay.gameObject);
            var message = Field<Text>(overlay, "_statusText");
            var button = Field<Text>(overlay, "_cancelButtonLabel");
            overlay.ShowWaiting(false);
            Assert.That(message.text, Is.EqualTo("상대를 찾는 중입니다..."));
            Assert.That(button.text, Is.EqualTo("매칭 취소"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(message.text, Is.EqualTo("Searching for an opponent..."));
            Assert.That(button.text, Is.EqualTo("Cancel search"));
            overlay.ShowCancelling();
            Assert.That(message.text, Is.EqualTo("Canceling matchmaking..."));
            overlay.ShowFailure(null);
            Assert.That(message.text, Is.EqualTo("Could not connect to the server. Please try again later."));
            UiLocalizationSourceScan.AssertFits(message);
            UiLocalizationSourceScan.AssertFits(button);
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(message.text, Is.EqualTo("서버 연결에 실패했습니다. 나중에 다시 시도해주세요."));
            Assert.That(button.text, Is.EqualTo("돌아가기"));
        }

        [Test]
        public void RunRewardReveal_SwitchesClosedChestAndSummaryLive()
        {
            var canvas = new GameObject("Phase3Reward", typeof(RectTransform), typeof(Canvas));
            _created.Add(canvas);
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            var view = RunRewardRevealView.Create((RectTransform)canvas.transform, () => { }, () => { }, () => { });
            view.ShowClosed(7, 3, true);
            Assert.That(Child<Text>(view, "Title").text, Is.EqualTo("런 종료"));
            Assert.That(Child<Text>(view, "FinalRecord").text, Is.EqualTo("7승  ·  3패"));
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(Child<Text>(view, "Title").text, Is.EqualTo("Run Over"));
            Assert.That(Child<Text>(view, "FinalRecord").text, Is.EqualTo("7W  ·  3L"));
            Assert.That(Child<Text>(view, "Hint").text, Is.EqualTo("Tap the chest to see your rewards"));
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);

            Assert.That(view.TryBeginOpening(), Is.True);
            view.SetReceipt(RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 70,
                StardustDelta = 2,
                PackRewardItems = new[]
                {
                    new RewardItemDto { Id = RunRewardDisplayContent.GeneralPackKind, Count = 4 },
                    new RewardItemDto { Id = RunRewardDisplayContent.RarePackKind, Count = 1 },
                },
            }, 7, 3, 1234));
            typeof(RunRewardRevealView).GetMethod("Advance", Hidden).Invoke(view, new object[] { 2f });
            Assert.That(view.Phase, Is.EqualTo(RunRewardRevealPhase.Rewards));
            Assert.That(Child<Text>(view, "RewardTitle").text, Is.EqualTo("보상 획득"));
            Assert.That(Child<Text>(view, "CardSummary").text, Is.EqualTo("카드팩 5개 보관함 지급 (일반 4 · 희귀도 1)"));
            typeof(RunRewardRevealView).GetMethod("Advance", Hidden).Invoke(view, new object[] { 1f });

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(view.Phase, Is.EqualTo(RunRewardRevealPhase.Rewards), "A language change never restarts the reveal.");
            Assert.That(Child<Button>(view, "Confirm").interactable, Is.True, "The confirm delay is not started again.");
            Assert.That(Child<Text>(view, "RewardTitle").text, Is.EqualTo("Rewards"));
            Assert.That(Child<Text>(view, "RewardRecord").text, Is.EqualTo("Final Record  7W · 3L"));
            Assert.That(Child<Text>(view, "GoldLabel").text, Is.EqualTo("Gold Earned"));
            Assert.That(Child<Text>(view, "StardustLabel").text, Is.EqualTo("Stardust Earned"));
            Assert.That(Child<Text>(view, "CardSummary").text, Is.EqualTo("5 Packs Added to Pack Box (4 Standard · 1 Rarity)"));
            Assert.That(Child<Text>(view, "Wallet").text, Is.EqualTo("Gold Owned  1,234"));
            Assert.That(Child<Text>(view, "OpenPacksLabel").text, Is.EqualTo("Open Packs (5)"));
            var rowNames = view.GetComponentsInChildren<Text>(false).Where(t => t.name == "Name").Select(t => t.text).ToArray();
            Assert.That(rowNames, Is.EqualTo(new[] { "Standard Pack", "Rare Pack" }));
            UiLocalizationSourceScan.AssertFits(Child<Text>(view, "OpenPacksLabel"));
        }

        [Test]
        public void DailyDungeonTexts_ErrorsAndOutcomes_LocalizeInEnglish()
        {
            DraftRunSessionState.RecordAiChallengeOutcome(won: true, draw: false);
            Assert.That(DraftRunSessionState.LastBattleOutcomeText, Is.EqualTo("보너스 던전 승리"));
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(DraftRunSessionState.LastBattleOutcomeText, Is.EqualTo("Bonus Dungeon Victory"), "Read after the switch.");
            Assert.That(DailyDungeonSessionState.DayName("Sunday"), Is.EqualTo("Sunday"));
            Assert.That(DailyDungeonSessionState.DungeonName("gold"), Is.EqualTo("Gold Dungeon"));
            Assert.That(DailyDungeonSessionState.RewardText("card_pack", 1), Is.EqualTo("1 Card Pack(s) (5 cards each)"));
            Assert.That(DailyDungeonClient.DescribeError("daily_dungeon_limit"),
                Is.EqualTo("You've used all of today's Daily Dungeon attempts."));
            Assert.That(DailyDungeonClient.DescribeError("unknown_code"), Is.Null);
            Assert.That(DraftSceneController.BuildDailyResultText(new AiChallengeAttemptResponse
            {
                Status = "completed", Won = true, Kind = "daily", DailyRewardKind = "card_pack", RewardPackId = "general_5",
            }), Is.EqualTo("Daily Dungeon Victory · 1 Standard Pack (Added to Pack Box · Open it in Open Packs)"));
            Assert.That(CardCopyConversionDto.Describe(
                new[] { new CardCopyConversionDto { CardId = "Goblin", Copies = 2, Gold = 6 } }, 6),
                Is.EqualTo("2 max-level card(s) → +6 Gold"));
        }

        private static void WithScene(string path, Action<Scene> action)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { action(scene); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        private static T Single<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<T>(true)).Single();

        private static Text LabelAt(Component root, string path)
        {
            var found = root.transform.Find(path);
            Assert.That(found, Is.Not.Null, path);
            return found.GetComponent<Text>();
        }

        private static T Child<T>(Component root, string name) where T : Component =>
            root.GetComponentsInChildren<T>(true).First(x => x.name == name);

        private static T Field<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, Hidden);
            Assert.That(field, Is.Not.Null, "Missing field " + name);
            return (T)field.GetValue(owner);
        }

        private static void Invoke(object owner, string name, params object[] arguments) =>
            owner.GetType().GetMethod(name, Hidden).Invoke(owner, arguments);

        private UnitCardDefinitionAsset CreateCard(string id)
        {
            var asset = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            _created.Add(asset);
            var type = typeof(CardDefinitionAsset);
            type.GetField("_cardId", Hidden).SetValue(asset, id);
            type.GetField("_displayName", Hidden).SetValue(asset, id);
            return asset;
        }

        private sealed class FakeHost : IDraftOverlayHost
        {
            private readonly Dictionary<string, CardDefinitionAsset> _cards = new Dictionary<string, CardDefinitionAsset>();

            public T Add<T>(T card) where T : CardDefinitionAsset
            {
                _cards[card.CardId] = card;
                return card;
            }

            public void SelectDraftCard(string cardId) { }
            public void ReturnFromDraftOverlay() { }

            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset) =>
                _cards.TryGetValue(cardId ?? string.Empty, out cardAsset);
        }
    }

    /// <summary>
    /// Shared checks for UiLocalizationPhase3Tests and UiLocalizationPhase4Tests: Korean UI wording must come from ui_ko.json, and an English
    /// label must fit the box the Korean one was laid out for.
    /// </summary>
    internal static class UiLocalizationSourceScan
    {
        private static readonly Regex HangulPattern = new Regex("[\uac00-\ud7a3\u3131-\u318e]", RegexOptions.Compiled);

        public static bool ContainsHangul(string text) => !string.IsNullOrEmpty(text) && HangulPattern.IsMatch(text);

        // Allowed: comments, the preserved public/private const originals, serialized Inspector defaults
        // (localized through LocalizeAuthored) and operating-system font names.
        public static void AssertNoKoreanLiterals(IEnumerable<string> runtimeRelativePaths, params string[] allowedFragments)
        {
            var offenders = new List<string>();
            foreach (var relativePath in runtimeRelativePaths)
            {
                var path = Path.Combine(Application.dataPath, "Project333/Runtime", relativePath);
                Assert.That(File.Exists(path), Is.True, path);
                var lines = File.ReadAllLines(path);
                for (var i = 0; i < lines.Length; i++)
                {
                    var code = StripLineComment(lines[i]);
                    if (!ContainsHangul(code) ||
                        code.Contains("const string") ||
                        code.Contains("[SerializeField]") ||
                        code.Contains("맑은 고딕") ||
                        allowedFragments.Any(fragment => code.Contains(fragment)))
                    {
                        continue;
                    }

                    offenders.Add(relativePath + ":" + (i + 1) + " " + code.Trim());
                }
            }

            Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
        }

        public static void AssertFits(Text text)
        {
            Canvas.ForceUpdateCanvases();
            var size = text.rectTransform.rect.size;
            Assert.That(size.x, Is.GreaterThan(1f), text.name + " has no laid out width.");
            var settings = text.GetGenerationSettings(new Vector2(text.horizontalOverflow == HorizontalWrapMode.Wrap ? size.x : 0f, 0f));
            settings.generateOutOfBounds = true;
            if (text.resizeTextForBestFit) settings.fontSize = Mathf.Max(1, text.resizeTextMinSize);
            settings.resizeTextForBestFit = false;
            var generator = new TextGenerator();
            var scale = text.pixelsPerUnit;
            var width = generator.GetPreferredWidth(text.text, settings) / scale;
            var height = generator.GetPreferredHeight(text.text, settings) / scale;
            if (text.horizontalOverflow != HorizontalWrapMode.Wrap)
                Assert.That(width, Is.LessThanOrEqualTo(size.x + 1f), $"'{text.text}' ({text.name}) is wider than its box.");
            Assert.That(height, Is.LessThanOrEqualTo(size.y * 1.15f + 1f), $"'{text.text}' ({text.name}) is taller than its box.");
        }

        private static string StripLineComment(string line)
        {
            var inString = false;
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] == '\\' && inString) { i++; continue; }
                if (line[i] == '"') inString = !inString;
                else if (!inString && line[i] == '/' && i + 1 < line.Length && line[i + 1] == '/') return line.Substring(0, i);
            }

            return line;
        }
    }
}
