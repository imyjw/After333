using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Application.Services;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    public sealed class TutorialUpgradePracticeTests
    {
        private static CardDefinitionCatalogAsset Catalog => AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>("Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
        [Test]
        public void LocalUpgradeUsesSharedCostsAndHpScheduleWithoutChangingCardAssets()
        {
            Assert.That(Catalog.TryGetCardAsset("Goblin",out var asset),Is.True);
            var definition=asset.ToDefinition();var practice=new TutorialUpgradePractice();
            Assert.That(CardStatDisplay.TryCreate(definition,0,out var before),Is.True);
            Assert.That(CardStatDisplay.TryCreate(definition,1,out var after),Is.True);
            Assert.That(after.Hp,Is.EqualTo(before.Hp+1));Assert.That(after.Attack,Is.EqualTo(before.Attack+1)); // User 2026-12-11 standard Lv.1 ATK +1, HP +1.
            Assert.That(practice.TryUpgrade(Catalog.Cards.First(a=>a.CardId=="ManaPond").ToDefinition()),Is.False);
            Assert.That(practice.Gold,Is.EqualTo(10));Assert.That(practice.Stardust,Is.EqualTo(1));Assert.That(practice.Copies,Is.EqualTo(3)); // Lv.1 cost 2026-12-13 (CC-20261213-02).
            Assert.That(practice.TryUpgrade(definition),Is.True);
            Assert.That(practice.Level,Is.EqualTo(1));Assert.That(practice.Gold,Is.Zero);Assert.That(practice.Stardust,Is.Zero);Assert.That(practice.Copies,Is.Zero);
            Assert.That(practice.TryUpgrade(definition),Is.False);
            Assert.That(CardStatDisplay.TryCreate(definition,0,out var unchanged),Is.True);Assert.That(unchanged.Hp,Is.EqualTo(before.Hp));
        }
        [Test]
        public void ShopTopicExplainsWithoutPracticeAndEveryEntryResetsLessonInventory()
        {
            // CC-20261218-07: topic 4 explains the shop and owned cards; purchase, pack opening and upgrade practices were removed.
            var session=new TutorialSession();Assert.That(session.SelectChapter(TutorialSession.ShopChapter),Is.True);
            Assert.That(session.StepIndex,Is.EqualTo(TutorialSession.FourthChapterStep));Assert.That(session.PracticeBattleStarted,Is.False);
            while(!session.IsComplete)
            {
                Assert.That(session.WaitingForAction,Is.False,session.CurrentStep.Cue.ToString());
                Assert.That(session.PerformAction(TutorialAction.UpgradePracticeCard),Is.False);
                Assert.That(session.PerformAction(TutorialAction.PurchasePracticeCardPack),Is.False);
                Assert.That(session.TryAdvance(),Is.True);
            }
            Assert.That(session.CurrentStep.Cue,Is.EqualTo(TutorialCue.TutorialConclusion));
            Assert.That(session.UpgradePractice.Level,Is.Zero);Assert.That(session.UpgradePractice.Copies,Is.EqualTo(3));
            var old=session.UpgradePractice;session.SelectChapter(TutorialSession.ShopChapter);
            Assert.That(session.UpgradePractice,Is.Not.SameAs(old));Assert.That(session.UpgradePractice.Level,Is.Zero);Assert.That(session.UpgradePractice.Gold,Is.EqualTo(10));Assert.That(session.UpgradePractice.Stardust,Is.EqualTo(1));Assert.That(session.UpgradePractice.Copies,Is.EqualTo(3));
        }
    }
}
