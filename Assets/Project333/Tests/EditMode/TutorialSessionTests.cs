using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    public sealed class TutorialSessionTests
    {
        private const string RerollLine = "제시된 카드가 마음에 들지 않으면 '리롤'을 통해 새 카드 세 장을 받을 수 있네. 리롤은 3번까지 무료로 가능해. ‘리롤’ 버튼을 눌러보게.";
        private const string PowerLine = "과학 문명의 일부 소환물들은 강력한 대신 '전력 소모' 특성이 있어 내 턴이 시작될 때마다 전력을 내야 하네. 당연히 골드로 대신 내도 되지만, 그래도 못 내면 '방전'되어 무력화되고 쉽게 파괴되지.";
        private static readonly string[] LegendaryOffer = { "BlueDragon", "RedDragon", "Nuclear" };
        private static readonly string[] SecondOffer = { "Goblin", "ManaPond", "firebolt" };
        private static readonly string[] RerolledOffer = { "SkeletonArcher", "ManaCannon", "GaebangBranch" };

        [Test]
        public void FiveTopicsUseTheSelectionTitlesAndContiguousStepRanges()
        {
            Assert.That(TutorialSession.ChapterCount, Is.EqualTo(5));
            Assert.That(TutorialSession.ChapterTitles, Is.EqualTo(new[] { "카드·자원 시스템 설명", "덱 빌딩", "전투 1(전투 화면 설명, 소환, 자원생산)", "전투 2(공격과 이동, 마법 사용)", "상점과 카드 강화" }));
            var lesson = new TutorialSession();
            Assert.That(lesson.StepCount, Is.EqualTo(77));
            Assert.That(lesson.Chapter, Is.EqualTo(TutorialSession.CardChapter));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.Introduction));
            var firstStepOfChapter = new Dictionary<int, int>();
            RunToEnd(lesson, new[] { 0, 0 }, (step, chapter) => { if (!firstStepOfChapter.ContainsKey(chapter)) firstStepOfChapter[chapter] = step; });
            Assert.That(firstStepOfChapter[1], Is.EqualTo(TutorialSession.FirstChapterStep));
            Assert.That(firstStepOfChapter[2], Is.EqualTo(TutorialSession.SecondChapterStep));
            Assert.That(firstStepOfChapter[3], Is.EqualTo(TutorialSession.ThirdChapterStep));
            Assert.That(firstStepOfChapter[4], Is.EqualTo(TutorialSession.FourthChapterStep));
            Assert.That(firstStepOfChapter[5], Is.EqualTo(TutorialSession.FifthChapterStep));
            Assert.That(lesson.IsComplete, Is.True);
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.TutorialConclusion));
        }

        [Test]
        public void RetiredPracticesAreNeverRequiredAndTheUserSentencesAreUsedVerbatim()
        {
            var lesson = new TutorialSession();
            var actions = new List<TutorialAction>();
            var dialogue = new Dictionary<TutorialCue, string>();
            RunToEnd(lesson, new[] { 1, 2 }, (step, chapter) =>
            {
                if (lesson.CurrentStep.RequiredAction != TutorialAction.None) actions.Add(lesson.CurrentStep.RequiredAction);
                dialogue[lesson.CurrentStep.Cue] = lesson.CurrentStep.Dialogue;
            });
            foreach (var retired in new[] { TutorialAction.PreviewDeck, TutorialAction.StartBonusDungeon, TutorialAction.SelectUpgradeCard,
                         TutorialAction.UpgradePracticeCard, TutorialAction.PurchasePracticeCardPack, TutorialAction.SelectPracticePack,
                         TutorialAction.TearPracticePack, TutorialAction.RevealPracticePackCards })
                Assert.That(actions, Has.No.Member(retired), retired.ToString());
            Assert.That(actions.Count, Is.EqualTo(28));
            Assert.That(actions.Count(a => a == TutorialAction.PreviewPond), Is.EqualTo(1));
            Assert.That(actions.Count(a => a == TutorialAction.StartBattle), Is.EqualTo(1));
            Assert.That(actions.Count(a => a == TutorialAction.PickCard), Is.EqualTo(TutorialSession.ManualDraftPicks));
            Assert.That(actions.Count(a => a == TutorialAction.RerollOffer), Is.EqualTo(1));
            Assert.That(dialogue[TutorialCue.Reroll], Is.EqualTo(RerollLine));
            Assert.That(dialogue[TutorialCue.PowerConsumption], Is.EqualTo(PowerLine));
            foreach (var cue in new[] { TutorialCue.BonusDungeon, TutorialCue.BonusDungeonRules, TutorialCue.Reconnect,
                         TutorialCue.PackOpeningIntro, TutorialCue.UpgradePracticeResult, TutorialCue.LobbyDeckPreview })
                Assert.That(dialogue.ContainsKey(cue), Is.False, cue.ToString());
        }

        [Test]
        public void DetailedScriptIntroducesCostsAndKeywordsBeforeDrafting()
        {
            var lesson = new TutorialSession();
            var lines = new List<KeyValuePair<TutorialCue, string>>();
            RunToEnd(lesson, new[] { 0, 0 }, (step, chapter) =>
            {
                if (lines.Count == 0 || lines[lines.Count - 1].Value != lesson.CurrentStep.Dialogue)
                    lines.Add(new KeyValuePair<TutorialCue, string>(lesson.CurrentStep.Cue, lesson.CurrentStep.Dialogue));
            });
            Assert.That(lines.Count, Is.EqualTo(lesson.StepCount));
            foreach (var line in lines)
            {
                foreach (var retired in new[] { "레전더리", "핸드", "스펠", "스켈레톤 아처" })
                    Assert.That(line.Value, Does.Not.Contain(retired), line.Key.ToString());
                Assert.That(line.Value, Is.EqualTo(line.Value.Trim()), line.Key.ToString());
            }
            Assert.That(lines.Count(l => l.Value.Contains("속공")), Is.EqualTo(1), "Haste is explained once, at the start of topic 3.");
            Assert.That(lines.Single(l => l.Value.Contains("속공")).Key, Is.EqualTo(TutorialCue.CombatAttackLimit));
            var production = lines.FindIndex(l => l.Key == TutorialCue.ResourceProduction);
            Assert.That(lines[production].Value, Does.Contain("‘주문력’"), "Spell power is introduced with the Mana Pond.");
            Assert.That(lines.FindIndex(l => l.Value.Contains("주문력")), Is.EqualTo(9));
            Assert.That(lines[5].Value, Does.Contain("1마나+1골드"));
            Assert.That(lines[8].Value, Does.Contain("10 마법 데미지"));
            var mulligan = lines.FindIndex(l => l.Key == TutorialCue.MulliganConfirm);
            var hand = lines.FindIndex(l => l.Key == TutorialCue.HandExpand);
            Assert.That(hand - mulligan - 1, Is.EqualTo(7), "Seven explanation lines between the mulligan and the hand.");
            Assert.That(lines.Count(l => l.Value.Contains("선공") && l.Value.Contains("골드 3")), Is.EqualTo(1), "Opening gold is said once.");
        }

        [Test]
        public void PracticeCannotStartEarlyOrByAdvanceAndChargesOnlyOnce()
        {
            var lesson = new TutorialSession();
            Assert.That(lesson.PerformAction(TutorialAction.StartRun), Is.False);
            AdvanceToAction(lesson, TutorialAction.PreviewPond);
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(SecondOffer));
            Assert.That(lesson.PerformAction(TutorialAction.PreviewPond, 0), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 1), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewPond, 1), Is.True);
            Assert.That(lesson.DraftCardIds, Is.Empty);
            AdvanceToAction(lesson, TutorialAction.StartRun);
            Assert.That(lesson.Chapter, Is.EqualTo(TutorialSession.DeckChapter));
            Assert.That(lesson.PracticeTickets, Is.EqualTo(3));
            Assert.That(lesson.TryAdvance(), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.None), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.StartRun), Is.True);
            Assert.That(lesson.PracticeTickets, Is.Zero);
            Assert.That(lesson.TutorialRunStarted, Is.True);
            Assert.That(lesson.IsDeckBuildingLesson, Is.True);
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.DraftOffers));
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(LegendaryOffer));
            Assert.That(lesson.IsLegendaryOpeningOffer, Is.True);
            Assert.That(lesson.DraftCardIds, Is.Empty);
            Assert.That(lesson.PerformAction(TutorialAction.StartRun), Is.False);
            Assert.That(lesson.PracticeTickets, Is.Zero);
        }

        [Test]
        public void OfferPreviewMustCompleteBeforeFirstShortClickAndCannotPickACard()
        {
            var lesson = DeckBuilding();
            AdvanceToAction(lesson, TutorialAction.PreviewOffer);
            var offer = lesson.CurrentOfferCardIds.ToArray();
            Assert.That(lesson.TryAdvance(), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 0), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewOffer), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewOffer, -1), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewOffer, 3), Is.False);
            Assert.That(lesson.DraftCardIds, Is.Empty);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewOffer, 1), Is.True);
            Assert.That(lesson.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(offer));
            Assert.That(lesson.PerformAction(TutorialAction.RerollOffer), Is.False, "No reroll before the first pick in the lesson.");
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 2), Is.True);
            Assert.That(lesson.DraftCardIds, Is.EqualTo(new[] { offer[2] }));
            Assert.That(lesson.ManualPickCount, Is.EqualTo(1));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.RarityCommonUncommon));
            Assert.That(lesson.TryAdvance(), Is.True);
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.DeckList));
        }

        [Test]
        public void RerollPracticeNeedsTheButtonOnceAndSwapsOnlyTheSecondOffer()
        {
            var lesson = PickFirstCard();
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(SecondOffer));
            while (lesson.CurrentStep.Cue != TutorialCue.Reroll) Assert.That(lesson.TryAdvance(), Is.True);
            Assert.That(lesson.WaitingForAction, Is.True);
            Assert.That(lesson.PracticeRerollsRemaining, Is.EqualTo(TutorialSession.PracticeRerollLimit));
            Assert.That(lesson.TryAdvance(), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 0), Is.False);
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(SecondOffer));
            Assert.That(lesson.PerformAction(TutorialAction.RerollOffer), Is.True);
            Assert.That(lesson.PracticeRerollsUsed, Is.EqualTo(1));
            Assert.That(lesson.PracticeRerollsRemaining, Is.EqualTo(2));
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(RerolledOffer));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.ManualDraftPick));
            Assert.That(lesson.PerformAction(TutorialAction.RerollOffer), Is.False);
            Assert.That(lesson.PracticeRerollsUsed, Is.EqualTo(1));
            Assert.That(lesson.DraftCardIds.Count, Is.EqualTo(1));
        }

        [Test]
        public void TwoManualChoicesAreRequiredBeforeOnlyTheAutoCueFillsThirtyOne()
        {
            var lesson = SecondPick();
            Assert.That(lesson.PerformAction(TutorialAction.CompleteDeck), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 1), Is.True);
            Assert.That(lesson.ManualPickCount, Is.EqualTo(TutorialSession.ManualDraftPicks));
            Assert.That(lesson.DraftCardIds, Is.EqualTo(new[] { "BlueDragon", RerolledOffer[1] }));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.AutoDraft));
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 0), Is.False);
            Assert.That(lesson.TryAdvance(), Is.False);
            var manual = lesson.DraftCardIds.ToArray();
            Assert.That(lesson.PerformAction(TutorialAction.CompleteDeck), Is.True);
            Assert.That(lesson.DraftCardIds.Count, Is.EqualTo(33));
            Assert.That(lesson.DraftCardIds.Take(2), Is.EqualTo(manual));
            Assert.That(lesson.IsDraftReady, Is.True);
            Assert.That(lesson.IsLobbyLesson, Is.True);
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.GameModes));
            Assert.That(lesson.CurrentOfferCardIds, Is.Empty);
            Assert.That(lesson.TryAdvance(), Is.True);
            Assert.That(lesson.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.StartBattle));
            Assert.That(lesson.TryAdvance(), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.StartBattle), Is.True);
            Assert.That(lesson.PerformAction(TutorialAction.StartBattle), Is.False);
            Assert.That(lesson.Chapter, Is.EqualTo(TutorialSession.ResourceChapter));
            Assert.That(lesson.StepIndex, Is.EqualTo(TutorialSession.ThirdChapterStep));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.MulliganIntro));
            Assert.That(lesson.PracticeBattleStarted, Is.True);
            Assert.That(lesson.PerformAction(TutorialAction.CompleteDeck), Is.False);
        }

        [Test]
        public void EveryChoiceBranchUsesRealCardsAndPreservesDraftLimitsDeterministically()
        {
            var catalog = Catalog();
            for (var branch = 0; branch < 9; branch++)
            {
                var choices = new[] { branch % 3, branch / 3 };
                var lesson = Finish(choices, catalog);
                var replay = Finish(choices, catalog);
                Assert.That(lesson.DraftCardIds, Is.EqualTo(replay.DraftCardIds), "Branch " + branch);
                Assert.That(lesson.DraftCardIds.Count, Is.EqualTo(DraftDeckState.TargetDeckSize));
                var legendaryCount = 0;
                foreach (var group in lesson.DraftCardIds.GroupBy(id => id))
                {
                    Assert.That(catalog.TryGetCardAsset(group.Key, out var card), Is.True, group.Key);
                    Assert.That(group.Count(), Is.LessThanOrEqualTo(DraftDeckState.GetMaxCopies(card.Rarity)), group.Key);
                    if (card.Rarity == CardRarity.Legendary) legendaryCount += group.Count();
                }
                Assert.That(legendaryCount, Is.EqualTo(1));
                Assert.That(lesson.DraftCardIds[0], Is.EqualTo(LegendaryOffer[choices[0]]));
                Assert.That(lesson.DraftCardIds[1], Is.EqualTo(RerolledOffer[choices[1]]));
                Assert.That(lesson.PracticeTickets, Is.Zero);
                Assert.That(lesson.PracticeRerollsUsed, Is.EqualTo(1));
            }
        }

        [Test]
        public void DirectResourceTopicStartsAtMulliganWithoutSpendingTickets()
        {
            var lesson = new TutorialSession();
            Assert.That(lesson.SelectChapter(TutorialSession.ResourceChapter), Is.True);
            Assert.That(lesson.StepIndex, Is.EqualTo(TutorialSession.ThirdChapterStep));
            Assert.That(lesson.Chapter, Is.EqualTo(TutorialSession.ResourceChapter));
            Assert.That(lesson.TutorialRunStarted, Is.False);
            Assert.That(lesson.PracticeTickets, Is.EqualTo(3));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.MulliganIntro));
            Assert.That(lesson.PracticeBattleStarted, Is.True);
            Assert.That(lesson.IsBattleLesson, Is.True);
            AdvanceToAction(lesson, TutorialAction.SelectMulliganCard);
        }

        [Test]
        public void CombatTopicContinuesInTheSameBattleAndShopTopicHasNoRequiredPractice()
        {
            var lesson = new TutorialSession();
            Assert.That(lesson.SelectChapter(TutorialSession.CombatChapter), Is.True);
            Assert.That(lesson.StepIndex, Is.EqualTo(TutorialSession.FourthChapterStep));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.CombatAttackLimit));
            Assert.That(lesson.PracticeBattleStarted, Is.True);
            Assert.That(lesson.IsBattleLesson, Is.True);

            Assert.That(lesson.SelectChapter(TutorialSession.ShopChapter), Is.True);
            Assert.That(lesson.StepIndex, Is.EqualTo(TutorialSession.FifthChapterStep));
            Assert.That(lesson.PracticeBattleStarted, Is.False);
            var cues = new List<TutorialCue>();
            while (true)
            {
                cues.Add(lesson.CurrentStep.Cue);
                Assert.That(lesson.WaitingForAction, Is.False, lesson.CurrentStep.Cue.ToString());
                if (lesson.IsComplete) break;
                Assert.That(lesson.TryAdvance(), Is.True);
            }
            Assert.That(cues, Is.EqualTo(new[] { TutorialCue.ShopIntro, TutorialCue.ShopPacks, TutorialCue.CollectionIntro,
                TutorialCue.CollectionDetail, TutorialCue.UpgradeMaximum, TutorialCue.TutorialConclusion }));
            Assert.That(lesson.UpgradePractice.Level, Is.Zero, "Topic 4 explains upgrades without upgrading.");
        }

        [Test]
        public void RestartAndFreshSessionAreIdenticalAfterCompletedPracticeAndExit()
        {
            var lesson = Finish(new[] { 2, 1 });
            lesson.Skip(); lesson.Restart();
            var fresh = new TutorialSession();
            Assert.That(lesson.StepIndex, Is.EqualTo(fresh.StepIndex));
            Assert.That(lesson.PracticeTickets, Is.EqualTo(fresh.PracticeTickets));
            Assert.That(lesson.IsComplete, Is.False); Assert.That(lesson.IsExited, Is.False);
            Assert.That(lesson.TutorialRunStarted, Is.False);
            Assert.That(lesson.ManualPickCount, Is.Zero);
            Assert.That(lesson.PracticeRerollsUsed, Is.Zero);
            Assert.That(lesson.PracticeBattleStarted, Is.False);
            Assert.That(lesson.DraftCardIds, Is.Empty); Assert.That(lesson.CurrentOfferCardIds, Is.Empty);
            for (var i = 0; i < TutorialSession.SecondChapterStep; i++)
            {
                Assert.That(lesson.CurrentStep.Dialogue, Is.EqualTo(fresh.CurrentStep.Dialogue));
                Assert.That(lesson.TryAdvance(), Is.EqualTo(fresh.TryAdvance()));
            }
        }

        [Test]
        public void ChapterSelectionDiscardsLocalProgressAndOneStartsWithTheIntroduction()
        {
            var lesson = Finish(new[] { 0, 2 });
            Assert.That(lesson.SelectChapter(1), Is.True);
            Assert.That(lesson.StepIndex, Is.Zero);
            Assert.That(lesson.Chapter, Is.EqualTo(TutorialSession.CardChapter));
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.Introduction));
            Assert.That(lesson.PracticeTickets, Is.EqualTo(3)); Assert.That(lesson.IsComplete, Is.False);
            Assert.That(lesson.TutorialRunStarted, Is.False); Assert.That(lesson.DraftCardIds, Is.Empty);
            Assert.That(lesson.PracticeRerollsUsed, Is.Zero);
            Assert.That(lesson.CurrentOfferCardIds, Is.Empty);
            Assert.That(lesson.SelectChapter(2), Is.True);
            Assert.That(lesson.CurrentStep.Cue, Is.EqualTo(TutorialCue.StartPractice));
            Assert.That(lesson.DraftCardIds, Is.Empty);
        }

        [TestCase(0)] [TestCase(-1)] [TestCase(7)] [TestCase(6)]
        public void UnavailableChapterNeverChangesProgressOrLocalDeck(int chapter)
        {
            var lesson = SecondPick();
            var step = lesson.StepIndex; var cards = lesson.DraftCardIds.ToArray(); var offer = lesson.CurrentOfferCardIds.ToArray();
            Assert.That(lesson.SelectChapter(chapter), Is.False);
            Assert.That(lesson.StepIndex, Is.EqualTo(step)); Assert.That(lesson.PracticeTickets, Is.Zero);
            Assert.That(lesson.DraftCardIds, Is.EqualTo(cards)); Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(offer));
        }

        [TestCase(TutorialAction.PreviewPond)] [TestCase(TutorialAction.StartBattle)]
        [TestCase(TutorialAction.StartRun)] [TestCase(TutorialAction.PreviewOffer)]
        [TestCase(TutorialAction.RerollOffer)] [TestCase(TutorialAction.CompleteDeck)]
        [TestCase(TutorialAction.EndTurn)] [TestCase(TutorialAction.FinishPracticeBattle)]
        public void SkipStopsEveryPendingPracticeWithoutSpendingOrCompleting(TutorialAction pending)
        {
            var lesson = new TutorialSession();
            while (lesson.CurrentStep.RequiredAction != pending)
            {
                if (lesson.WaitingForAction)
                    Assert.That(lesson.PerformAction(lesson.CurrentStep.RequiredAction, lesson.IsCardExample ? 1 : 0), Is.True);
                else Assert.That(lesson.TryAdvance(), Is.True);
            }
            var cards = lesson.DraftCardIds.ToArray(); var tickets = lesson.PracticeTickets; var rerolls = lesson.PracticeRerollsUsed;
            lesson.Skip();
            Assert.That(lesson.IsExited, Is.True); Assert.That(lesson.TryAdvance(), Is.False);
            Assert.That(lesson.PerformAction(pending, 0), Is.False);
            Assert.That(lesson.PracticeTickets, Is.EqualTo(tickets));
            Assert.That(lesson.PracticeRerollsUsed, Is.EqualTo(rerolls));
            Assert.That(lesson.DraftCardIds, Is.EqualTo(cards)); Assert.That(lesson.IsComplete, Is.False);
        }

        [Test]
        public void ReturnedCardsAreReadOnlyAndEarlierDeckSnapshotsStayUnchanged()
        {
            var lesson = DeckBuilding();
            var originalOffer = lesson.CurrentOfferCardIds;
            Assert.Throws<NotSupportedException>(() => ((IList<string>)originalOffer)[0] = "UnknownCard");
            AdvanceToAction(lesson, TutorialAction.PreviewOffer);
            lesson.PerformAction(TutorialAction.PreviewOffer, 0);
            lesson.PerformAction(TutorialAction.PickCard, 0);
            var oneCard = lesson.DraftCardIds;
            Assert.Throws<NotSupportedException>(() => ((IList<string>)oneCard).Add("UnknownCard"));
            AdvanceToAction(lesson, TutorialAction.RerollOffer);
            lesson.PerformAction(TutorialAction.RerollOffer);
            Assert.Throws<NotSupportedException>(() => ((IList<string>)lesson.CurrentOfferCardIds)[0] = "UnknownCard");
            lesson.PerformAction(TutorialAction.PickCard, 0);
            Assert.That(oneCard.Count, Is.EqualTo(1));
            Assert.That(lesson.DraftCardIds.Count, Is.EqualTo(2));
            Assert.That(originalOffer, Is.EqualTo(LegendaryOffer));
        }

        [Test]
        public void InvalidPickIndexOrWrongActionDoesNotChangeOfferDeckOrProgress()
        {
            var lesson = SecondPick();
            var step = lesson.StepIndex; var cards = lesson.DraftCardIds.ToArray(); var offer = lesson.CurrentOfferCardIds.ToArray();
            foreach (var index in new[] { -1, 3, int.MaxValue })
                Assert.That(lesson.PerformAction(TutorialAction.PickCard, index), Is.False);
            Assert.That(lesson.PerformAction((TutorialAction)99, 0), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.StartRun), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.RerollOffer), Is.False);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewDeck, 0), Is.False);
            Assert.That(lesson.StepIndex, Is.EqualTo(step)); Assert.That(lesson.DraftCardIds, Is.EqualTo(cards));
            Assert.That(lesson.CurrentOfferCardIds, Is.EqualTo(offer)); Assert.That(lesson.ManualPickCount, Is.EqualTo(1));
        }

        private static CardDefinitionCatalogAsset Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }
        private static TutorialSession DeckBuilding()
        {
            var lesson = new TutorialSession();
            Assert.That(lesson.SelectChapter(TutorialSession.DeckChapter), Is.True);
            AdvanceToAction(lesson, TutorialAction.StartRun);
            Assert.That(lesson.PerformAction(TutorialAction.StartRun), Is.True);
            return lesson;
        }
        private static TutorialSession PickFirstCard()
        {
            var lesson = DeckBuilding(); AdvanceToAction(lesson, TutorialAction.PreviewOffer);
            Assert.That(lesson.PerformAction(TutorialAction.PreviewOffer, 0), Is.True);
            Assert.That(lesson.PerformAction(TutorialAction.PickCard, 0), Is.True); return lesson;
        }
        private static TutorialSession SecondPick()
        {
            var lesson = PickFirstCard(); AdvanceToAction(lesson, TutorialAction.RerollOffer);
            Assert.That(lesson.PerformAction(TutorialAction.RerollOffer), Is.True);
            Assert.That(lesson.CurrentStep.RequiredAction, Is.EqualTo(TutorialAction.PickCard));
            return lesson;
        }
        private static void AdvanceToAction(TutorialSession lesson, TutorialAction action)
        {
            for (var attempts = 0; !lesson.WaitingForAction && attempts < lesson.StepCount; attempts++)
                Assert.That(lesson.TryAdvance(), Is.True);
            Assert.That(lesson.CurrentStep.RequiredAction, Is.EqualTo(action));
        }
        // Walks the whole local lesson. Battle and other scene actions are reported complete by presentation;
        // here the session alone is exercised.
        private static void RunToEnd(TutorialSession lesson, int[] choices, Action<int, int> visit = null,
            CardDefinitionCatalogAsset catalog = null)
        {
            var nextChoice = 0;
            for (var attempts = 0; attempts < lesson.StepCount * 2; attempts++)
            {
                visit?.Invoke(lesson.StepIndex, lesson.Chapter);
                if (lesson.IsComplete) break;
                if (!lesson.WaitingForAction) { Assert.That(lesson.TryAdvance(), Is.True); continue; }
                if (lesson.CurrentStep.RequiredAction == TutorialAction.PickCard)
                {
                    var offer = lesson.CurrentOfferCardIds;
                    Assert.That(offer.Count, Is.EqualTo(3)); Assert.That(offer.Distinct().Count(), Is.EqualTo(3));
                    if (catalog != null)
                        foreach (var id in offer)
                        {
                            Assert.That(catalog.TryGetCardAsset(id, out var card), Is.True, id);
                            Assert.That(card.Rarity == CardRarity.Legendary, Is.EqualTo(nextChoice == 0), id);
                        }
                    Assert.That(lesson.PerformAction(TutorialAction.PickCard, choices[nextChoice++]), Is.True);
                }
                else Assert.That(lesson.PerformAction(lesson.CurrentStep.RequiredAction, lesson.IsCardExample ? 1 : 0), Is.True,
                    lesson.CurrentStep.RequiredAction.ToString());
            }
            Assert.That(lesson.IsComplete, Is.True); Assert.That(nextChoice, Is.EqualTo(TutorialSession.ManualDraftPicks));
        }
        private static TutorialSession Finish(int[] choices, CardDefinitionCatalogAsset catalog = null)
        {
            var lesson = new TutorialSession();
            RunToEnd(lesson, choices, null, catalog);
            return lesson;
        }
    }
}
