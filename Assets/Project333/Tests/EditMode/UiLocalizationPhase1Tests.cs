using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Ads;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class UiLocalizationPhase1Tests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            After333Localization.ResetForTests();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }

            _created.Clear();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [Test]
        public void UiCatalogs_PassValidatorWithZeroErrorsAndWarnings()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var summary = Project333CardLocalizationValidatorMenu.RunUiValidation(errors, warnings);

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            Assert.That(warnings, Is.Empty, string.Join("\n", warnings));
            Assert.That(summary, Is.Not.Null.And.Not.Empty);
            Assert.That(After333Localization.GetRegisteredUiKeys().Count, Is.GreaterThanOrEqualTo(270));
        }

        [Test]
        public void LocalizationTAndTf_SwitchBetweenKoreanAndEnglishWithFallback()
        {
            Assert.That(After333Localization.T("settings.menu_title"), Is.EqualTo("게임 메뉴"));
            Assert.That(After333Localization.Tf("start.card_packs_count", 7), Is.EqualTo("카드팩 (7)"));
            Assert.That(After333Localization.T("unknown.missing.key", "fallback"), Is.EqualTo("fallback"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.T("settings.menu_title"), Is.EqualTo("Game Menu"));
            Assert.That(After333Localization.Tf("start.card_packs_count", 7), Is.EqualTo("Card Packs (7)"));
        }

        // 2026-12-18 (CC-20261218-03): the public game name is 33OR3; After333 stays only in code names and addresses.
        [TestCase("Project333/Localization/ui_ko", "33OR3으로 돌아가세요")]
        [TestCase("Project333/Localization/ui_en", "return to 33OR3.")]
        public void UiCatalog_UsesCurrentPublicGameName(string resourcePath, string expected)
        {
            var catalog = Resources.Load<TextAsset>(resourcePath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.text, Does.Contain(expected));
            Assert.That(catalog.text, Does.Not.Contain("After333"));
        }

        [Test]
        public void AccountErrorMessages_AndBuildInfo_LocalizeInEnglish()
        {
            var ex = new AccountHttpException("server text", 400, "insufficient_tickets");
            Assert.That(AccountErrorMessages.Describe(ex, AccountErrorContext.RunStart),
                Is.EqualTo("티켓이 부족해 새 게임을 시작할 수 없습니다."));

            var meta = new ClientBuildMetadata
            {
                ApplicationVersion = "1.0",
                BuildId = "20261215-000000-abcdef01",
                BuiltAtUtc = "2026-12-15T00:00:00.0000000+00:00"
            };
            Assert.That(Project333ClientBuildInfo.FormatDisplay(meta), Does.Contain("빌드 20261215-000000-abcdef01"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(AccountErrorMessages.Describe(ex, AccountErrorContext.RunStart),
                Is.EqualTo("Not enough tickets to start a new run."));
            Assert.That(Project333ClientBuildInfo.FormatDisplay(meta), Does.Contain("Build 20261215-000000-abcdef01"));
        }

        [Test]
        public void GlobalSettingsMenu_LiveSwitchesAllPanelLabelsOnLanguageToggle()
        {
            var root = Track(new GameObject("SettingsLocTest", typeof(RectTransform)));
            var controller = root.AddComponent<GlobalSettingsMenuController>();
            controller.EnsureEditableHierarchy();

            var mainPanel = root.transform.Find("SafeAreaRoot/ModalRoot/MainPanel");
            var audioPanel = root.transform.Find("SafeAreaRoot/ModalRoot/AudioPanel");
            Assert.That(mainPanel.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("게임 메뉴"));
            Assert.That(audioPanel.Find("LanguageLabel").GetComponent<Text>().text, Is.EqualTo("언어"));
            Assert.That(audioPanel.Find("CombatLogHiddenButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("숨김"));
            Assert.That(audioPanel.Find("BackButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("뒤로"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(mainPanel.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("Game Menu"));
            Assert.That(mainPanel.Find("MainButtonStack/SettingsButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("Settings"));
            Assert.That(audioPanel.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("Settings"));
            Assert.That(audioPanel.Find("MasterVolumeLabel").GetComponent<Text>().text, Is.EqualTo("Master Volume"));
            Assert.That(audioPanel.Find("LanguageLabel").GetComponent<Text>().text, Is.EqualTo("Language"));
            Assert.That(audioPanel.Find("CombatLogHiddenButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("Off"));
            Assert.That(audioPanel.Find("BackButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("Back"));
        }

        [Test]
        public void LoginGate_Profile_Nickname_NoticeBanner_SwitchLiveToEnglish()
        {
            var gateGo = Track(new GameObject("LoginGateLocTest", typeof(RectTransform)));
            var gate = gateGo.AddComponent<AccountLoginGateView>();
            gate.EnsureEditableHierarchy();
            var gatePanel = (RectTransform)gateGo.transform.Find("Panel");
            Assert.That(gatePanel.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("로그인"));
            Assert.That(gatePanel.Find("TermsRow/TermsLink").GetComponent<Text>().text, Is.EqualTo("이용 약관"));

            var profileGo = Track(new GameObject("ProfileLocTest", typeof(RectTransform)));
            var profile = profileGo.AddComponent<AccountProfileView>();
            profile.Show("Tester", "ABCD2345", "진행 중인 런 없음");
            Assert.That(profile.PanelRect.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("프로필"));
            Assert.That(profile.FeedbackText, Is.EqualTo(AccountProfileView.HintMessage));

            var nickGo = Track(new GameObject("NicknameLocTest", typeof(RectTransform)));
            var nick = nickGo.AddComponent<NicknameSetupView>();
            nick.EnsureEditableHierarchy();
            nick.Open(false, string.Empty, "ABCD2345");
            Assert.That(nickGo.transform.Find("Panel/TitleText").GetComponent<Text>().text, Is.EqualTo("닉네임 정하기"));

            var bannerHost = Track(new GameObject("BannerHostLocTest", typeof(RectTransform)));
            var banner = StartNoticeBanner.EnsureUnder(bannerHost.transform);
            banner.Show("Maintenance 02:00");
            Assert.That(banner.Label, Is.EqualTo("공지 · Maintenance 02:00"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);

            Assert.That(gatePanel.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("Sign In"));
            Assert.That(gatePanel.Find("TermsRow/TermsLink").GetComponent<Text>().text, Is.EqualTo("Terms of Service"));
            Assert.That(gatePanel.Find("AgeRow/AgeLabel").GetComponent<Text>().text, Is.EqualTo("I am at least 14 years old. (Required)"));
            Assert.That(gatePanel.Find("GoogleButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("Sign in with Google"));

            Assert.That(profile.PanelRect.Find("TitleText").GetComponent<Text>().text, Is.EqualTo("Profile"));
            Assert.That(profile.PanelRect.Find("PlayerCodeLabel").GetComponent<Text>().text, Is.EqualTo("Player Code"));
            Assert.That(profile.FeedbackText, Is.EqualTo("Share your Player Code when contacting support."));

            Assert.That(nickGo.transform.Find("Panel/TitleText").GetComponent<Text>().text, Is.EqualTo("Choose Nickname"));
            Assert.That(nickGo.transform.Find("Panel/SuggestButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("Random"));
            Assert.That(nickGo.transform.Find("Panel/ConfirmButton").GetComponentInChildren<Text>(true).text, Is.EqualTo("OK"));

            Assert.That(banner.Label, Is.EqualTo("Notice · Maintenance 02:00"));
        }

        [Test]
        public void GiftInbox_AndRewardedAds_LocalizeInEnglish()
        {
            var gift = new GiftInboxItemDto
            {
                Tickets = 2,
                ResourceGold = 100,
                Stardust = 5,
                CardPacks = new[]
                {
                    new PackInventoryItemDto { PackId = "general_5", Quantity = 1 },
                    new PackInventoryItemDto { PackId = "rarity_legendary_5", Quantity = 2 }
                }
            };

            Assert.That(GiftInboxController.BuildAttachmentText(gift),
                Is.EqualTo("게임 티켓 2장    ·    골드 100    ·    별의 조각 5개    ·    일반 카드팩 1개    ·    전설 카드팩 2개"));
            Assert.That(GiftInboxController.BuildDateText(gift), Is.EqualTo("수령 기한 없음"));

            var giftRoot = Track(new GameObject("GiftLocTest", typeof(RectTransform)));
            var giftController = giftRoot.AddComponent<GiftInboxController>();
            giftController.EnsureEditableHierarchy();
            Assert.That(giftRoot.transform.Find("SafeAreaRoot/GiftButton/Label").GetComponent<Text>().text, Is.EqualTo("선물함"));

            var adRoot = Track(new GameObject("AdLocTest", typeof(RectTransform)));
            var adController = adRoot.AddComponent<RewardedTicketController>();
            adController.EnsureEditableHierarchy();
            Assert.That(adRoot.transform.Find("WatchRewardedAdButton/WatchRewardedAdButtonLabel").GetComponent<Text>().text,
                Is.EqualTo("광고 설정 필요"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);

            Assert.That(GiftInboxController.BuildAttachmentText(gift),
                Is.EqualTo("2 Ticket(s)    ·    100 Gold    ·    5 Stardust    ·    Standard Pack x1    ·    Legendary Pack x2"));
            Assert.That(GiftInboxController.BuildDateText(gift), Is.EqualTo("No expiration"));
            Assert.That(giftRoot.transform.Find("SafeAreaRoot/GiftButton/Label").GetComponent<Text>().text, Is.EqualTo("Gifts"));
            Assert.That(giftRoot.transform.Find("SafeAreaRoot/GiftModal/Panel/Title").GetComponent<Text>().text, Is.EqualTo("Gift Inbox"));
            Assert.That(adRoot.transform.Find("WatchRewardedAdButton/WatchRewardedAdButtonLabel").GetComponent<Text>().text,
                Is.EqualTo("Ad Setup Required"));
        }

        [Test]
        public void GameStartController_DailyAndMenuLabels_SwitchToEnglish()
        {
            var dailyStatus = new DailyDungeonStatusResponse
            {
                RewardKind = DailyDungeonClient.RewardGold,
                AttemptLimit = 3,
                RemainingAttempts = 2
            };

            var method = typeof(GameStartSceneController).GetMethod(
                "BuildLocalizedDailyDungeonButtonLabel",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);

            Assert.That(method.Invoke(null, new object[] { dailyStatus }), Is.EqualTo("요일 던전\n골드 · 2/3"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(method.Invoke(null, new object[] { dailyStatus }), Is.EqualTo("Daily Dungeon\nGold · 2/3"));
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
