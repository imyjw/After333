using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using static Project333.Runtime.Application.Tutorial.IntroTutorialBattle;

namespace Project333.Tests.EditMode
{
    public sealed class IntroTutorialTests
    {
        private CardDefinitionCatalogAsset _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
        }

        private static void Proceed(IntroTutorialSession s, IntroCue cue)
        {
            Assert.That(s.Cue, Is.EqualTo(cue));
            Assert.That(s.TryProceed(cue), Is.True, cue.ToString());
            Assert.That(s.TryProceed(cue), Is.False, "Stale callback " + cue);
        }

        private IntroTutorialSession Start(int first, int second, bool gift)
        {
            var s = new IntroTutorialSession(gift);
            Assert.That(s.TryPick("BlueDragon"), Is.False);
            Proceed(s, IntroCue.Welcome);
            Proceed(s, IntroCue.StartRun);
            Assert.That(s.Offer, Is.EqualTo(new[] { "BlueDragon", "RedDragon", "Nuclear" }));
            var legendary = s.Offer[first];
            Assert.That(s.TryPick(legendary), Is.True);
            Assert.That(s.TryPick(legendary), Is.False);
            Assert.That(s.Offer, Is.EqualTo(new[] { "Goblin", "ManaWeaver", "SkeletonArcher" }));
            var chosen = s.Offer[second];
            Assert.That(s.TryPick(chosen), Is.True);
            Assert.That(s.DraftCardIds, Is.EqualTo(new[] { legendary, chosen }));
            Proceed(s, IntroCue.CompleteDeck);
            Assert.That(s.DraftCardIds.Take(2), Is.EqualTo(new[] { legendary, chosen }));
            Assert.That(s.DraftCardIds.Count, Is.EqualTo(DraftDeckState.TargetDeckSize));
            foreach (var group in s.DraftCardIds.GroupBy(id => id))
            {
                Assert.That(_catalog.TryGetCardAsset(group.Key, out var asset), Is.True, group.Key);
                Assert.That(asset.ToDefinition().IncludeInDraft, Is.True, group.Key);
                Assert.That(group.Count(), Is.LessThanOrEqualTo(DraftDeckState.GetMaxCopies(asset.Rarity)), group.Key);
                Assert.That(asset.Rarity == CardRarity.Legendary, Is.EqualTo(group.Key == legendary), group.Key);
            }
            Assert.That(s.TryStartBattle(_catalog.CreateProvider()), Is.True);
            Assert.That(s.TryStartBattle(_catalog.CreateProvider()), Is.False);
            var b = s.Battle.State;
            Assert.That(b.Player.Deck.CardIds.Concat(b.Player.Hand.CardIds), Is.EquivalentTo(s.DraftCardIds));
            Assert.That(b.Player.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(b.AI.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(3));
            Assert.That(b.AI.Resources.Gold, Is.EqualTo(4));
            Assert.That(b.Player.Hand.CardIds, Is.EqualTo(new[] { "ManaWeaver", "Goblin", "ManaPond", "SkyBattleship", "GaebangChief" }));
            return s;
        }

        [Test]
        public void SkipStopsCommandsAndFreshRunDoesNotInheritProgress()
        {
            var s = Start(1, 1, true);
            Assert.That(s.TrySkip(), Is.True);
            Assert.That(s.Status, Is.EqualTo(IntroTutorialStatus.Skipped));
            Assert.That(s.TrySetMulligan("Goblin", true), Is.False);
            Assert.That(s.TrySkip(), Is.False);
            var fresh = new IntroTutorialSession();
            Assert.That(fresh.Cue, Is.EqualTo(IntroCue.Welcome));
            Assert.That(fresh.Battle, Is.Null);
            Assert.That(fresh.DraftCardIds, Is.Empty);
            Assert.That(fresh.HasUnclaimedGift, Is.False);
            Assert.That(new TutorialSession().StepCount, Is.EqualTo(77));
        }

        [Test]
        public void AllDecksReachVictory([Values(0, 1, 2)] int first, [Values(0, 1, 2)] int second,
            [Values(true, false)] bool spellFirst)
        {
            bool gift = first == 1;
            var s = Start(first, second, gift);
            var b = s.Battle.State;
            Assert.That(s.TrySetMulligan("ManaWeaver", true), Is.False);
            Assert.That(s.TrySetMulligan("Goblin", true), Is.True);
            Assert.That(s.TryConfirmMulligan(new[] { "Goblin", "ManaPond" }), Is.False);
            Assert.That(s.TrySetMulligan("Goblin", false), Is.True);
            Assert.That(s.TryConfirmMulligan(new[] { "Goblin" }), Is.False);
            Assert.That(s.TrySetMulligan("Goblin", true), Is.True);
            Assert.That(s.TryConfirmMulligan(new[] { "Goblin" }), Is.True);
            Assert.That(b.Player.Hand.CardIds, Is.EqualTo(new[] { "ManaWeaver", "ManaPond", "SkyBattleship",
                "GaebangChief", "SkeletonArcher", "ManaShield" }));
            Proceed(s, IntroCue.Goal);
            Proceed(s, IntroCue.Boards);
            Proceed(s, IntroCue.Resources);

            var hand = b.Player.Hand;
            var weaver = hand.GetCardForPlay("ManaWeaver").RuntimeId;
            Assert.That(s.TrySelectWeaver("other"), Is.False);
            Assert.That(s.TryExecute(new PlayUnitCardCommand("ManaWeaver", WeaverTile, "other")), Is.False);
            if (second != 0)
            {
                Assert.That(s.TrySelectWeaver(weaver), Is.True);
                Assert.That(s.TryCancelSelection(), Is.True);
                Assert.That(s.TrySelectWeaver(weaver), Is.True);
            }
            Assert.That(s.TryExecute(new PlayUnitCardCommand("ManaWeaver", ArcherTile, weaver)), Is.False);
            Assert.That(s.TryExecute(new PlayUnitCardCommand("ManaWeaver", WeaverTile, weaver)), Is.True);
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(1));
            Assert.That(b.Player.Resources.Mana, Is.Zero);
            Proceed(s, IntroCue.EndFirst);
            Assert.That(b.ActivePlayerId, Is.EqualTo(PlayerId.AI));
            Proceed(s, IntroCue.EnemyGoblin);
            Assert.That(b.AI.Resources.Gold, Is.EqualTo(2));
            Proceed(s, IntroCue.AfterGoblin);
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(4));
            Assert.That(b.Player.Resources.Mana, Is.EqualTo(1));
            Assert.That(hand.CardIds.Last(), Is.EqualTo("PlasmaShield"));
            Proceed(s, IntroCue.Income);

            Assert.That(s.TrySelectMaster(WeaverTile), Is.False);
            Assert.That(s.TrySelectMaster(MasterTile), Is.True);
            var hitGoblin = new AttackCommand(MasterTile, GoblinTile);
            Assert.That(s.TryExecute(hitGoblin), Is.False);
            Assert.That(s.TryExecute(new AttackCommand(MasterTile, MasterTile)), Is.True);
            Assert.That(b.Player.Master.RemainingAttacksThisTurn, Is.EqualTo(1));
            Assert.That(b.AI.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(s.TryExecute(hitGoblin), Is.True);
            Assert.That(s.Current.Dialogue, Is.Empty);
            Assert.That(b.Player.Master.CurrentHp, Is.EqualTo(313));
            Assert.That(b.AIBoard.GetOccupant(GoblinTile).CurrentHp, Is.EqualTo(17));
            Proceed(s, IntroCue.WaitForCounter);
            Assert.That(s.Current.Dialogue, Does.Contain("반격"));
            Proceed(s, IntroCue.Counter);

            var archer = hand.GetCardForPlay("SkeletonArcher").RuntimeId;
            Assert.That(s.TryExecute(new PlayUnitCardCommand("SkeletonArcher", ArcherTile, archer)), Is.True);
            Assert.That(b.Player.Resources.Mana, Is.Zero);
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(4));
            Assert.That(b.PlayerBoard.GetOccupant(ArcherTile).HasSummoningSickness, Is.True);
            var attack = new AttackCommand(ArcherTile, MasterTile);
            Assert.That(s.TryExecute(attack), Is.False);
            Proceed(s, IntroCue.Payment);
            Proceed(s, IntroCue.EndSecond);
            Proceed(s, IntroCue.EnemySpell);
            Assert.That(b.AI.Resources.Gold, Is.EqualTo(1));
            Assert.That(b.PlayerBoard.IsEmpty(WeaverTile), Is.True);
            Proceed(s, IntroCue.AfterSpell);
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(7));
            Assert.That(b.Player.Resources.Mana, Is.Zero);
            Assert.That(hand.CardIds.Last(), Is.EqualTo("firebolt"));
            Proceed(s, IntroCue.Spell);
            Assert.That(b.AI.Master.CurrentHp, Is.EqualTo(333));
            Proceed(s, IntroCue.Assist);
            Assert.That(b.AI.Master.CurrentHp, Is.EqualTo(20));

            var fireId = hand.GetCardForPlay("firebolt").RuntimeId;
            var spell = new CastDamageSpellCommand("firebolt", PlayerId.AI, MasterTile, fireId);
            Assert.That(s.TryExecute(new CastDamageSpellCommand("firebolt", PlayerId.Player, MasterTile, fireId)), Is.False);
            Assert.That(s.TryExecute(new AttackCommand(ArcherTile, GoblinTile)), Is.False);
            Assert.That(s.Allows(spell) && s.Allows(attack), Is.True);
            IBattleCommand firstHit = spellFirst ? (IBattleCommand)spell : attack;
            IBattleCommand last = spellFirst ? (IBattleCommand)attack : spell;
            Assert.That(s.TryExecute(firstHit), Is.True);
            Assert.That(b.AI.Master.CurrentHp, Is.EqualTo(10));
            Assert.That(s.TryExecute(firstHit), Is.False);
            Assert.That(s.TryExecute(last), Is.True);
            Assert.That(b.IsEnded, Is.True);
            Assert.That(b.Result.Winner, Is.EqualTo(PlayerId.Player));
            Assert.That(b.Player.Resources.Gold, Is.EqualTo(6));
            Assert.That(b.AIBoard.GetOccupant(GoblinTile).CurrentHp, Is.EqualTo(17));
            Proceed(s, IntroCue.WaitForVictory);
            Proceed(s, IntroCue.Victory);
            if (gift) Proceed(s, IntroCue.Gift);
            Assert.That(s.Status, Is.EqualTo(IntroTutorialStatus.Completed));
            Assert.That(s.TrySkip(), Is.False);
        }
    }
}
