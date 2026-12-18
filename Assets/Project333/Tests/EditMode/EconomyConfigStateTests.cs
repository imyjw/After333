using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // CC-20261213-02: the app shows the server's economy numbers (sent with /me) instead of its own constants.
    public sealed class EconomyConfigStateTests
    {
        [SetUp]
        public void SetUp() => EconomyConfigState.ResetForTests();

        [TearDown]
        public void TearDown() => EconomyConfigState.ResetForTests();

        [Test]
        public void Defaults_MatchPhaseOneEconomy()
        {
            Assert.That(EconomyConfigState.HasServerConfig, Is.False);
            Assert.That(EconomyConfigState.CardPackGoldCost, Is.EqualTo(33));
            Assert.That(EconomyConfigState.CardPackCardCount, Is.EqualTo(5));
            Assert.That(EconomyConfigState.StardustGoldCost, Is.EqualTo(50));
            Assert.That(EconomyConfigState.TicketGoldCost, Is.EqualTo(3));
            Assert.That(EconomyConfigState.DailyDungeonPackCards, Is.EqualTo(5));
            Assert.That(EconomyConfigState.DailyDungeonTickets, Is.EqualTo(1));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(0, out var lv1), Is.True);
            Assert.That((lv1.RequiredCopyCount, lv1.RequiredResourceGold, lv1.RequiredStardust), Is.EqualTo((3, 10L, 1L)));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(2, out var lv3), Is.True);
            Assert.That((lv3.RequiredCopyCount, lv3.RequiredResourceGold, lv3.RequiredStardust), Is.EqualTo((30, 333L, 20L)));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(3, out _), Is.False);
        }

        [Test]
        public void ServerConfig_ReplacesShownPricesAndUpgradeCosts()
        {
            var json = "{\"Version\":1,\"UpgradeCosts\":[{\"LevelFrom\":0,\"LevelTo\":1,\"Copies\":4,\"Gold\":12,\"Stardust\":2}," +
                       "{\"LevelFrom\":1,\"LevelTo\":2,\"Copies\":11,\"Gold\":110,\"Stardust\":6}]," +
                       "\"CardPackGoldCost\":40,\"CardPackCardCount\":5,\"StardustGoldCost\":60,\"TicketGoldCost\":333," +
                       "\"DailyDungeon\":{\"GoldReward\":30,\"CardPackCards\":5,\"StardustReward\":2,\"TicketReward\":1}}";
            EconomyConfigState.Apply(JsonUtility.FromJson<EconomyConfigDto>(json));

            Assert.That(EconomyConfigState.HasServerConfig, Is.True);
            Assert.That(EconomyConfigState.CardPackGoldCost, Is.EqualTo(40));
            Assert.That(EconomyConfigState.StardustGoldCost, Is.EqualTo(60));
            Assert.That(EconomyConfigState.TicketGoldCost, Is.EqualTo(333));
            Assert.That(EconomyConfigState.DailyDungeonGold, Is.EqualTo(30));
            Assert.That(EconomyConfigState.DailyDungeonStardust, Is.EqualTo(2));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(0, out var lv1), Is.True);
            Assert.That((lv1.RequiredCopyCount, lv1.RequiredResourceGold, lv1.RequiredStardust), Is.EqualTo((4, 12L, 2L)));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(1, out var lv2), Is.True);
            Assert.That((lv2.RequiredCopyCount, lv2.RequiredResourceGold, lv2.RequiredStardust), Is.EqualTo((11, 110L, 6L)));
            // A level the server did not send keeps the built-in cost.
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(2, out var lv3), Is.True);
            Assert.That(lv3.RequiredCopyCount, Is.EqualTo(30));
        }

        // CC-20261213-03: direct copy prices, spare-copy gold and the copies still needed for Lv.3.
        [Test]
        public void CopyPricesSpareGoldAndRemainingCopies_FollowDefaultsThenServer()
        {
            Assert.That(EconomyConfigState.CopyGoldCost(Project333.Runtime.Infrastructure.Data.CardRarity.Common), Is.EqualTo(10));
            Assert.That(EconomyConfigState.CopyGoldCost(Project333.Runtime.Infrastructure.Data.CardRarity.Legendary), Is.EqualTo(100));
            Assert.That(EconomyConfigState.SurplusCopyGold(Project333.Runtime.Infrastructure.Data.CardRarity.Unique), Is.EqualTo(5));
            Assert.That(EconomyConfigState.RemainingCopiesToMax(0, 0), Is.EqualTo(43));
            Assert.That(EconomyConfigState.RemainingCopiesToMax(0, 40), Is.EqualTo(3));
            Assert.That(EconomyConfigState.RemainingCopiesToMax(2, 12), Is.EqualTo(18));
            Assert.That(EconomyConfigState.RemainingCopiesToMax(1, 99), Is.Zero, "Never below zero.");
            Assert.That(EconomyConfigState.RemainingCopiesToMax(3, 0), Is.Zero, "Max level needs nothing.");

            EconomyConfigState.Apply(JsonUtility.FromJson<EconomyConfigDto>(
                "{\"Version\":2,\"CopyGold\":{\"Common\":12,\"Uncommon\":22,\"Rare\":33,\"Unique\":55,\"Legendary\":111}," +
                "\"SurplusCopyGold\":{\"Common\":2,\"Uncommon\":3,\"Rare\":4,\"Unique\":6,\"Legendary\":11}}"));
            Assert.That(EconomyConfigState.CopyGoldCost(Project333.Runtime.Infrastructure.Data.CardRarity.Rare), Is.EqualTo(33));
            Assert.That(EconomyConfigState.SurplusCopyGold(Project333.Runtime.Infrastructure.Data.CardRarity.Legendary), Is.EqualTo(11));
            EconomyConfigState.Reset();
            Assert.That(EconomyConfigState.CopyGoldCost(Project333.Runtime.Infrastructure.Data.CardRarity.Rare), Is.EqualTo(30));
        }

        [Test]
        public void SpareCopyConversion_DescribesCopiesAndGold()
        {
            var conversions = new[]
            {
                new CardCopyConversionDto { CardId = "Goblin", Copies = 2, Gold = 2 },
                new CardCopyConversionDto { CardId = "RedDragon", Copies = 1, Gold = 10 },
            };
            Assert.That(CardCopyConversionDto.TotalCopies(conversions), Is.EqualTo(3));
            Assert.That(CardCopyConversionDto.Describe(conversions, 12), Is.EqualTo("완성 카드 3장 → 골드 +12"));
            Assert.That(CardCopyConversionDto.Describe(null, 0), Is.Empty);
        }

        [Test]
        public void Reset_DropsThePreviousServersNumbers()
        {
            // AccountSessionState.ClearSavedSession (logout, account switch) calls this so a later login to another
            // server never shows the previous server's prices before its own /me arrives.
            EconomyConfigState.Apply(JsonUtility.FromJson<EconomyConfigDto>(
                "{\"Version\":1,\"TicketGoldCost\":333,\"UpgradeCosts\":[{\"LevelFrom\":0,\"LevelTo\":1,\"Copies\":4,\"Gold\":12,\"Stardust\":2}]}"));
            Assert.That(EconomyConfigState.TicketGoldCost, Is.EqualTo(333));
            EconomyConfigState.Reset();
            Assert.That(EconomyConfigState.HasServerConfig, Is.False);
            Assert.That(EconomyConfigState.TicketGoldCost, Is.EqualTo(3));
            Assert.That(EconomyConfigState.TryGetNextUpgradeCost(0, out var lv1), Is.True);
            Assert.That(lv1.RequiredCopyCount, Is.EqualTo(3));
        }

        [Test]
        public void MissingOrEmptyConfig_IsIgnored()
        {
            EconomyConfigState.Apply(null);
            // JsonUtility materializes an empty object for an absent field.
            EconomyConfigState.Apply(JsonUtility.FromJson<EconomyConfigDto>("{}"));
            Assert.That(EconomyConfigState.HasServerConfig, Is.False);
            Assert.That(EconomyConfigState.CardPackGoldCost, Is.EqualTo(33));

            var me = JsonUtility.FromJson<MeResponse>("{\"Economy\":{\"Version\":1,\"TicketGoldCost\":7}}");
            Assert.That(me.ResolvedEconomy, Is.Not.Null);
            EconomyConfigState.Apply(me.ResolvedEconomy);
            Assert.That(EconomyConfigState.TicketGoldCost, Is.EqualTo(7));
            Assert.That(EconomyConfigState.CardPackGoldCost, Is.EqualTo(33), "Values the server left out fall back to the defaults.");
        }
    }
}
