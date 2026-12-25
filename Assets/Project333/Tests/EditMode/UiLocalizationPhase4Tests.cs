using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Online;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-01 phase 4: battle screen, combat log, shared rule reasons and client/server error texts.
    public sealed class UiLocalizationPhase4Tests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly string[] RuleKeyPrefixes = { "battle.rule_", "battle.", "match.", "error." };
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
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            _created.Clear();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [Test]
        public void UiCatalogs_IncludePhase4KeysWithZeroValidatorIssues()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            Project333CardLocalizationValidatorMenu.RunUiValidation(errors, warnings);
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            Assert.That(warnings, Is.Empty, string.Join("\n", warnings));
            var keys = After333Localization.GetRegisteredUiKeys();
            Assert.That(keys.Count(key => key.StartsWith("battle.", StringComparison.Ordinal)), Is.GreaterThan(200));
            Assert.That(keys.Count(key => key.StartsWith("error.", StringComparison.Ordinal)), Is.GreaterThan(80));
        }

        [Test]
        public void Phase4Sources_HaveNoKoreanLiteralsOutsideTheCatalog()
        {
            UiLocalizationSourceScan.AssertNoKoreanLiterals(
                new[]
                {
                    "Presentation/Battle/BattleBootstrapper.cs",
                    "Presentation/Battle/BattleBootstrapper.TutorialPractice.cs",
                    "Presentation/Battle/BattleMulliganOverlayPresenter.cs",
                    "Presentation/Battle/BattleMulliganOverlayPresenter.Design.cs",
                    "Presentation/Battle/BattleOutcomeBannerView.cs",
                    "Presentation/Battle/BattlePlayerInputController.cs",
                    "Presentation/Battle/BattleRichTextStyler.cs",
                    "Presentation/Battle/BattleStateSummaryFormatter.cs",
                    "Presentation/Battle/BattleUiFormatter.cs",
                    "Presentation/Battle/BattleCombatLogEntryFormatter.cs",
                    "Presentation/Battle/CombatLogCompactRowModel.cs",
                    "Presentation/Battle/CombatLogAttackPreview.cs",
                    "Presentation/Battle/CombatLogTextView.cs",
                    "Presentation/Battle/TileTextView.cs",
                    "Presentation/Hand/OpponentDeckPresenter.cs",
                    "Presentation/Hand/PlayerDeckPresenter.cs",
                    "Presentation/Online/BattleAutoReturn.cs",
                    "Presentation/Online/BattleAutoReturnCoordinator.cs",
                    "Presentation/Online/OnlineBattleConnectionTester.cs",
                    "Presentation/AccountSessionGuard.cs",
                    "Presentation/Development/SimpleNoticeToast.cs",
                    "Application/Accounts/AccountHttpTransport.cs",
                    "Application/Accounts/AccountSessionState.cs",
                    "Application/Accounts/AiChallengeClient.cs",
                    "Application/Accounts/GiftInboxClient.cs",
                    "Application/Accounts/GoogleAndroidCredentialIdTokenProvider.cs",
                    "Application/Accounts/GoogleIdTokenProvider.cs",
                    "Application/Accounts/GoogleIdTokenProviderFactory.cs",
                    "Application/Accounts/PendingAccountOperation.cs",
                    "Application/Accounts/ServerCardCollectionClient.cs",
                    "Application/Accounts/ServerPackOpeningClient.cs",
                    "Application/Accounts/ServerRunClient.cs",
                    "Application/Accounts/ServerShopClient.cs",
                },
                // Korean/English branches from the card localization work, and Korean keyword matching for log colours.
                "isEn ?", "IsEnglish ?", "ContainsAny(line,", "line.IndexOf(", "HasCharacter(", "ResolveUiCardName(\"Gu\"");
        }

        // The battle rules are also compiled into the server, so they keep throwing Korean text. Every reason they can
        // raise needs an English counterpart in ui_en.json ("battle.rule_*"); a new rule message fails here.
        [Test]
        public void EveryKoreanRuleReason_HasAnEnglishTranslation()
        {
            var reasons = new SortedSet<string>(StringComparer.Ordinal);
            var literal = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            foreach (var folder in new[] { "Application/Services", "Application/Gateways", "Domain" })
            foreach (var file in Directory.GetFiles(
                         Path.Combine(Application.dataPath, "Project333/Runtime", folder), "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                foreach (Match thrown in Regex.Matches(text, @"throw new \w*Exception\(([^;]*)\);"))
                foreach (Match value in literal.Matches(thrown.Groups[1].Value))
                    if (UiLocalizationSourceScan.ContainsHangul(value.Groups[1].Value)) reasons.Add(value.Groups[1].Value);
            }

            foreach (var returned in new[]
                     {
                         "자원이 부족합니다.", "은신한 유닛은 지정할 수 없습니다.", "봉인된 대상은 지정할 수 없습니다.",
                         "대상은 전열의 소환물에 의해 보호받고 있습니다.", "대상은 지정 불가 상태입니다.",
                         "이전 턴의 명령은 실행할 수 없습니다.",
                     })
                reasons.Add(returned);
            Assert.That(reasons.Count, Is.GreaterThan(45), "The scan found the rule messages.");

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var missing = reasons.Where(reason => UiLocalizationSourceScan.ContainsHangul(
                After333Localization.LocalizeKoreanMessage(reason, RuleKeyPrefixes))).ToArray();
            Assert.That(missing, Is.Empty, string.Join("\n", missing));
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            foreach (var reason in reasons)
                Assert.That(After333Localization.LocalizeKoreanMessage(reason, RuleKeyPrefixes), Is.EqualTo(reason));
        }

        [Test]
        public void CombatLogSentencesAndRows_AreFullyEnglishForEveryEntryType()
        {
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var entries = AllEntries().ToList();
            foreach (var entry in entries)
            {
                var line = BattleCombatLogEntryFormatter.Format(entry, EnglishName);
                var context = entry.EntryType + "/" + entry.SourceCardId + "/" + entry.ValueCause + ": " + line;
                if (entry.EntryType == BattleCombatLogEntryType.UpgradeApplied) { Assert.That(line, Is.Empty); continue; }
                Assert.That(line, Is.Not.Empty, context);
                Assert.That(UiLocalizationSourceScan.ContainsHangul(line), Is.False, context);
                Assert.That(line, Does.Not.Contain("battle.").And.Not.Contain("{"), context);
                Assert.That(line, Does.Not.Contain("Erasure").And.Not.Contain("Oblivion"), "침묵 is shown as Silence/Silenced (user 2026-12-20). " + context);

                var rows = CombatLogCompactRowModel.BuildRows(new[] { entry }, new[] { line }, EnglishName);
                foreach (var row in rows)
                {
                    var rowText = string.Join(" | ", new[] { row.PrimaryText, row.SecondaryText, row.BadgeText, row.SourceBadgeText, row.CollapsedSummaryText });
                    Assert.That(UiLocalizationSourceScan.ContainsHangul(rowText), Is.False, entry.EntryType + ": " + rowText);
                    Assert.That(rowText, Does.Not.Contain("battle.").And.Not.Contain("Erasure").And.Not.Contain("Oblivion"), entry.EntryType + ": " + rowText);
                }
            }

            Assert.That(BattleCombatLogEntryFormatter.Format(
                    entries.First(e => e.EntryType == BattleCombatLogEntryType.Attack), EnglishName),
                Is.EqualTo("Player's Goblin(10→7) hit Opponent's Golem(20→10) with a ranged physical attack [Countered]"));
            Assert.That(BattleCombatLogEntryFormatter.Format(
                    entries.First(e => e.EntryType == BattleCombatLogEntryType.ActiveEffectActivated && e.SourceCardId == "PowerPlant"), EnglishName),
                Is.EqualTo("Player's Power Plant(1,0) used its Active: spent 1 Gold, gained 2 Power"));
        }

        [Test]
        public void CombatLogAndToasts_FollowTheLanguageWhileTheBattleIsShown()
        {
            var bootstrapper = Bootstrapper();
            typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[]
            {
                new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto { EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.Player, TurnNumber = 3 },
                    new BattleCombatLogEntryDto { EntryType = BattleCombatLogEntryType.OccupantRemoved, TargetOwnerId = PlayerId.AI, TargetCardId = "Goblin" },
                }
            });
            Assert.That(bootstrapper.CombatLogLines, Is.EqualTo(new[] { "3턴 - 플레이어의 턴 시작", "상대방의 고블린이 처치됨" }));
            bootstrapper.ShowCommandErrorToast("자원이 부족합니다.");
            Assert.That(bootstrapper.LastInteractionStatus, Is.EqualTo("자원이 부족합니다."));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(bootstrapper.CombatLogLines, Is.EqualTo(new[] { "Turn 3 - Player's turn begins", "Opponent's Goblin was defeated" }));
            Assert.That(bootstrapper.CombatLogText, Does.StartWith("Turn 3"));
            Assert.That(bootstrapper.LastInteractionStatus, Is.EqualTo("Not enough resources."));
            bootstrapper.ShowCommandErrorToast("대상은 전열의 소환물에 의해 보호받고 있습니다.");
            Assert.That(bootstrapper.LastInteractionStatus, Is.EqualTo("The target is protected by a front-row summon."));

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(bootstrapper.CombatLogLines[1], Is.EqualTo("상대방의 고블린이 처치됨"));
            Assert.That(bootstrapper.LastInteractionStatus, Is.EqualTo("대상은 전열의 소환물에 의해 보호받고 있습니다."));
            typeof(BattleBootstrapper).GetMethod("ClearCombatLog", Hidden).Invoke(bootstrapper, null);
            Assert.That(bootstrapper.CombatLogText, Is.EqualTo("전투 기록이 없습니다."));
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(bootstrapper.CombatLogText, Is.EqualTo("No combat log yet."));
            Assert.That(bootstrapper.TrySurrenderPlayer(out var message), Is.False);
            Assert.That(message, Is.EqualTo("There is no battle in progress."));
        }

        [Test]
        public void MulliganOverlay_SwitchesEveryLabelLive()
        {
            var fixture = BattleMulliganDesignTestScene.Load();
            try
            {
                fixture.Presenter.Present(BattleMulliganDesignTestScene.State());
                var title = fixture.Text("TitleText");
                var instruction = fixture.Text("InstructionText");
                var holdHint = fixture.Text("HoldHintText");
                var status = fixture.Text("StatusText");
                var confirm = fixture.Confirm.GetComponentInChildren<Text>(true);
                var order = fixture.Text("TurnOrderBadge");
                Assert.That(title.text, Is.EqualTo("시작 핸드 카드"));
                Assert.That(confirm.text, Is.EqualTo("그대로 시작"));

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(title.text, Is.EqualTo("Opening Hand"));
                Assert.That(instruction.text, Is.EqualTo("Select cards to replace."));
                Assert.That(holdHint.text, Is.EqualTo("Hold a card to view its details."));
                Assert.That(confirm.text, Is.EqualTo("Keep Hand"));
                Assert.That(order.text, Is.EqualTo("Going First"));
                Assert.That(UiLocalizationSourceScan.ContainsHangul(status.text), Is.False, status.text);
                fixture.Presenter.ToggleCardFromUi(0);
                fixture.Presenter.ToggleCardFromUi(1);
                Assert.That(confirm.text, Is.EqualTo("Replace 2"));
                Assert.That(status.text, Is.EqualTo("Replacing 2 selected card(s).").Or.EqualTo("Drawing your opening hand..."));
                var replaceLabels = fixture.Presenter.GetComponentsInChildren<Text>(true).Where(t => t.name == "ReplaceLabel").ToArray();
                Assert.That(replaceLabels, Is.Not.Empty);
                Assert.That(replaceLabels.Select(t => t.text).Distinct(), Is.EqualTo(new[] { "Replace" }));
                Canvas.ForceUpdateCanvases();
                foreach (var label in new[] { title, instruction, holdHint, status, confirm, order }) UiLocalizationSourceScan.AssertFits(label);

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(title.text, Is.EqualTo("시작 핸드 카드"));
                Assert.That(instruction.text, Is.EqualTo("교체할 카드를 선택하세요."));
                Assert.That(holdHint.text, Is.EqualTo("카드를 길게 누르면 상세 정보를 확인할 수 있습니다."));
                Assert.That(confirm.text, Is.EqualTo("2장 교체"));
                Assert.That(order.text, Is.EqualTo("선공"));
                Canvas.ForceUpdateCanvases();
                foreach (var label in new[] { title, instruction, holdHint, status, confirm, order }) UiLocalizationSourceScan.AssertFits(label);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(BattleMulliganOverlayPresenter.BuildTurnOrderTitle(false, "Mulligan Result"), Is.EqualTo("Going Second\nMulligan Result"));
        }

        [Test]
        public void DeckTooltipTileSummaryAndAutoReturn_LocalizeInEnglish()
        {
            var go = new GameObject("Phase4Deck", typeof(RectTransform));
            _created.Add(go);
            var deck = go.AddComponent<PlayerDeckPresenter>();
            deck.PresentCount(17);
            FindButton(go, "DeckTouchTarget").onClick.Invoke();
            Assert.That(deck.TooltipMessage, Is.EqualTo("덱에 카드가 17장 남았습니다."));
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(deck.TooltipMessage, Is.EqualTo("17 card(s) left in your deck."));

            Assert.That(BattleAutoReturnRules.BuildNoticeDetail(BattleAutoReturnKind.Pvp),
                Is.EqualTo("Reconnecting to the battle you were disconnected from."));
            Assert.That(BattleAutoReturnRules.BuildNoticeDetail(BattleAutoReturnKind.ReservedAiChallenge),
                Is.EqualTo("Resuming the Bonus Dungeon battle you were entering."));
            Assert.That(BattleStateSummaryFormatter.Format(BattleMulliganDesignTestScene.State()),
                Does.Contain("Fallout stacks: my board 0 / opponent board 0"));
        }

        [Test]
        public void ServerAndClientErrors_LocalizeInEnglish()
        {
            var format = typeof(OnlineBattleConnectionTester).GetMethod("FormatUserFacingServerError", HiddenStatic);
            string Describe(string code, string fallback = null) => (string)format.Invoke(null, new object[] { code, fallback });
            Assert.That(Describe("match_full"), Is.EqualTo("매칭 방이 이미 가득 찼습니다.\n잠시 후 다시 시도해 주세요."));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            foreach (var code in new[]
                     {
                         "battle_reconnect_required", "already_in_pve_match", "already_in_pvp_match", "battle_deck_required",
                         "battle_deck_not_found", "invalid_battle_deck_size", "client_version_mismatch", "account_required",
                         "invalid_session", "db_not_configured", "match_full", "anything_else",
                     })
            {
                var text = Describe(code);
                Assert.That(text, Is.Not.Empty.And.Not.Contain("error."), code);
                Assert.That(UiLocalizationSourceScan.ContainsHangul(text), Is.False, code + ": " + text);
            }

            Assert.That(Describe("command_rejected", "이전 턴의 명령은 실행할 수 없습니다."), Is.EqualTo("A command from a previous turn cannot be used."));
            Assert.That(After333Localization.LocalizeKoreanMessage(
                    "카드 가격이 장당 골드 20(으)로 바뀌었습니다. 가격을 확인한 뒤 다시 시도해 주세요.", "error."),
                Is.EqualTo("The card price changed to 20 Gold each. Check the price and try again."));
            Assert.That(After333Localization.LocalizeKoreanMessage("티켓 가격이 골드 3(으)로 바뀌었습니다. 가격을 확인한 뒤 다시 시도해 주세요.", "error.", "start."),
                Does.Contain("changed to 3 Gold"));
            Assert.That(new AccountSessionReplacedException().Message, Is.EqualTo("Signed in on another device. Your session has ended."));
            Assert.That(GoogleIdTokenProviderFactory.GetPlatformDisplayName(GoogleIdTokenProviderKind.Unsupported), Is.EqualTo("Unsupported Platform"));
        }

        [Test]
        public void EnglishLogLines_KeepTheirColourGroups()
        {
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            string Style(string line) => BattleRichTextStyler.StyleCombatLog(line, string.Empty);
            Assert.That(Style("Player's Goblin was defeated"), Does.Contain("#FFB0B0"));
            Assert.That(Style("from Lifesteal Player's Goblin recovered HP (5→9)"), Does.Contain("#8FF7A7"));
            Assert.That(Style("Turn 3 - Player's turn begins"), Does.Contain("#BFE8FF"));
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(Style("상대방의 고블린이 처치됨"), Does.Contain("#FFB0B0"));
            Assert.That(Style("Player attacked"), Does.Contain("#DCE6F2"), "Korean mode keeps its previous colours.");
        }

        private BattleBootstrapper Bootstrapper()
        {
            var root = new GameObject("Phase4Bootstrapper", typeof(RectTransform));
            _created.Add(root);
            return root.AddComponent<BattleBootstrapper>();
        }

        private static Button FindButton(GameObject root, string name) =>
            root.GetComponentsInChildren<Button>(true).First(button => button.name == name);

        private static string EnglishName(string cardId) =>
            After333Localization.ResolveUiCardName(cardId, cardId);

        private static IEnumerable<BattleCombatLogEntryDto> AllEntries()
        {
            foreach (BattleCombatLogEntryType type in Enum.GetValues(typeof(BattleCombatLogEntryType)))
            {
                if (type == BattleCombatLogEntryType.Unknown) continue;
                yield return Entry(type, "Goblin", "Golem");
                if (type == BattleCombatLogEntryType.TrapTriggered)
                {
                    foreach (var trap in new[]
                             {
                                 TrapMirrorFieldCardRules.CardId, ReboundingQiCardRules.CardId,
                                 IllusionArrayCardRules.CardId, TrapReturnCardRules.CardId,
                             })
                        yield return Entry(type, trap, "Goblin");
                }
                else if (type == BattleCombatLogEntryType.ActiveEffectActivated)
                {
                    yield return Entry(type, "PowerPlant", null);
                    yield return Entry(type, "GigaFactory", null);
                }
                else if (type == BattleCombatLogEntryType.CardGenerated)
                {
                    yield return Entry(type, "GigaFactory", "Goblin");
                    yield return Entry(type, "GigaFactory", null);
                    yield return Entry(type, "Goblin", null);
                }
                else if (type == BattleCombatLogEntryType.SpellCast || type == BattleCombatLogEntryType.TrapInstalled)
                {
                    yield return Entry(type, "firebolt", null);
                    yield return Entry(type, null, null);
                }
                else if (type == BattleCombatLogEntryType.Damage || type == BattleCombatLogEntryType.Healing)
                {
                    foreach (BattleValueChangeCause cause in Enum.GetValues(typeof(BattleValueChangeCause)))
                    foreach (var source in new[] { "firebolt", NanoMachineRules.CardId, HPPotionRules.CardId, FastingPillRules.CardId, R320Rules.CardId })
                    {
                        var entry = Entry(type, source, "Goblin");
                        entry.ValueCause = cause;
                        entry.DamageType = DamageType.Magic;
                        yield return entry;
                    }
                }
                else if (type == BattleCombatLogEntryType.ResourceGained || type == BattleCombatLogEntryType.ResourceSpent)
                {
                    foreach (BattleCombatLogResourceType resource in Enum.GetValues(typeof(BattleCombatLogResourceType)))
                    {
                        var entry = Entry(type, "ManaPond", null);
                        entry.ResourceType = resource;
                        yield return entry;
                    }
                }
                else if (type == BattleCombatLogEntryType.BattleEnded)
                {
                    var draw = Entry(type, null, null);
                    draw.IsDraw = true;
                    yield return draw;
                    var loss = Entry(type, null, null);
                    loss.TargetOwnerId = PlayerId.AI;
                    yield return loss;
                }
                else if (type == BattleCombatLogEntryType.HeroGrowth)
                {
                    var hp = Entry(type, null, "Hero");
                    hp.AttackBonus = 0;
                    hp.HpBonus = 3;
                    yield return hp;
                }
            }
        }

        private static BattleCombatLogEntryDto Entry(BattleCombatLogEntryType type, string source, string target) =>
            new BattleCombatLogEntryDto
            {
                EntryType = type,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.AI,
                SourceCardId = source,
                TargetCardId = target,
                SourceCoord = new TileCoordDto { Column = 1, Row = 0 },
                TargetCoord = new TileCoordDto { Column = 2, Row = 1 },
                SourceHpHistory = new List<int> { 10, 7 },
                TargetHpHistory = new List<int> { 20, 10 },
                AttackType = AttackType.Ranged,
                DamageType = DamageType.Physical,
                HasCounterattack = true,
                Amount = 3,
                AttackBonus = 2,
                TurnNumber = 4,
            };
    }
}
