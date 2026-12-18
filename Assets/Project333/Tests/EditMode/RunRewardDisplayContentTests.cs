using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;

namespace Project333.Tests.EditMode
{
    public sealed class RunRewardDisplayContentTests
    {
        [Test]
        public void ReceiptAmountsRemainSeparateFromCurrentWalletBalance()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 99,
                TicketDelta = 2,
            }, 33, 2, 12345);

            Assert.AreEqual("런 보상", content.Title);
            Assert.AreEqual("최종 기록  33승 · 2패", content.RecordText);
            Assert.AreEqual(99, content.GoldAmount);
            Assert.AreEqual("+99", content.GoldText);
            Assert.AreEqual(2, content.TicketAmount);
            Assert.AreEqual("+2", content.TicketText);
            Assert.AreEqual(12345, content.CurrentGold);
            Assert.AreEqual("보유 골드  12,345", content.CurrentGoldText);
            Assert.IsEmpty(content.EmptyMessage);
        }

        [Test]
        public void StardustRewardIsShownAndCountsAsAReward()
        {
            // 2026-12-12 (CC-20261212-07): one Stardust per three run wins, from the server receipt.
            var content = RunRewardDisplayContent.Build(new RewardGrantDto { StardustDelta = 3 }, 9, 3, 0);
            Assert.AreEqual(3, content.StardustAmount);
            Assert.AreEqual("+3", content.StardustText);
            Assert.IsEmpty(content.EmptyMessage, "A Stardust-only receipt is not an empty reward.");
            var none = RunRewardDisplayContent.Build(new RewardGrantDto(), 2, 3, 0);
            Assert.AreEqual(0, none.StardustAmount);
            Assert.IsEmpty(none.StardustText);
        }

        [Test]
        public void SpareCopyGoldIsShownAsItsOwnRow()
        {
            // CC-20261213-03: copies of cards that already had every copy for Lv.3 became gold.
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                SurplusGoldDelta = 13,
                SurplusConversions = new[]
                {
                    new CardCopyConversionDto { CardId = "Goblin", Copies = 3, Gold = 3 },
                    new CardCopyConversionDto { CardId = "RedDragon", Copies = 1, Gold = 10 },
                },
            }, 5, 3, 0);
            Assert.AreEqual(13, content.SurplusGold);
            Assert.AreEqual(4, content.SurplusCopies);
            Assert.AreEqual("완성 카드 4장 → 골드", content.SurplusRowLabel);
            Assert.AreEqual("+13", content.SurplusRowValue);
            Assert.IsEmpty(content.EmptyMessage, "A receipt whose cards all became gold is not empty.");
            Assert.IsEmpty(RunRewardDisplayContent.Build(new RewardGrantDto(), 2, 3, 0).SurplusRowLabel);
        }

        [Test]
        public void DuplicateCardIdsAreMergedWithoutMergingDifferentCardsWithSameName()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                CardRewardItems = new[]
                {
                    Item("OrcWarrior", 2), Item(" orcwarrior ", 3), Item("OrcBerserker", 1),
                },
            }, 2, 3, 6, _ => "오크");

            Assert.AreEqual(6, content.CardTotalCount);
            Assert.AreEqual(2, content.Rows.Count);
            Assert.AreEqual(5, content.Rows.Single(row => row.CardId == "OrcWarrior").Count);
            Assert.IsTrue(content.Rows.All(row => row.IsCard));
            Assert.AreEqual("카드 6장 · 2종", content.CardSummaryText);
        }

        [Test]
        public void InvalidItemsAreIgnoredAndMissingNamesUseCardId()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                CardRewardItems = new[]
                {
                    null, Item(null, 4), Item(" ", 2), Item("Zero", 0), Item("Negative", -2),
                    Item("Unknown", 1),
                },
            }, 1, 3, 3, _ => "  ");

            Assert.AreEqual(1, content.Rows.Count);
            Assert.AreEqual("Unknown", content.Rows[0].Label);
            Assert.AreEqual(1, content.CardTotalCount);
        }

        [Test]
        public void ZeroWinRewardHasReadableEmptyStateAndDoesNotInventTickets()
        {
            var content = RunRewardDisplayContent.Build(null, 0, 3, 0);

            Assert.AreEqual("최종 기록  0승 · 3패", content.RecordText);
            Assert.AreEqual("+0", content.GoldText);
            Assert.IsEmpty(content.TicketText);
            Assert.IsEmpty(content.Rows);
            Assert.AreEqual("획득 카드 없음", content.CardSummaryText);
            Assert.AreEqual("이번 런에서 획득한 보상이 없습니다.", content.EmptyMessage);
        }

        [Test]
        public void CamelCaseReceiptAndOptionalPacksRemainVisibleAfterCardRows()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                resourceGoldDelta = 6,
                ticketDelta = 1,
                cardRewardItems = new[] { new RewardItemDto { id = "Zeta", count = 2 } },
                packRewardItems = new[] { Item("Alpha", 1), Item("ALPHA", 2) },
            }, 2, 3, 9);

            Assert.AreEqual(6, content.GoldAmount);
            Assert.AreEqual(1, content.TicketAmount);
            Assert.AreEqual(2, content.CardTotalCount);
            Assert.AreEqual(2, content.Rows.Count);
            Assert.IsTrue(content.Rows[0].IsCard);
            Assert.IsFalse(content.Rows[1].IsCard);
            Assert.AreEqual(3, content.Rows[1].Count);
        }

        [Test]
        public void AllNinetyNineCopiesAcrossFortyOneKindsRemainVisible()
        {
            var items = Enumerable.Range(0, 99)
                .Select(index => Item($"Card{index % 41:D2}", 1)).ToArray();
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 99,
                CardRewardItems = items,
            }, 33, 0, 99, id => "길이가 아주 긴 카드 이름 " + id);

            Assert.AreEqual(99, content.CardTotalCount);
            Assert.AreEqual(41, content.Rows.Count);
            Assert.AreEqual(99, content.Rows.Sum(row => row.Count));
            Assert.AreEqual("카드 99장 · 41종", content.CardSummaryText);
            Assert.IsTrue(content.Rows.All(row => row.Label.StartsWith("길이가 아주 긴 카드 이름 ")));
            CollectionAssert.AreEqual(content.Rows.Select(row => row.Label).OrderBy(name => name, StringComparer.Ordinal),
                content.Rows.Select(row => row.Label));
        }

        [Test]
        public void LiteralMarkupCharactersArePreservedForNonRichTextLabels()
        {
            const string label = "<size=999><color=red>카드</color></size>";
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                CardRewardItems = new[] { Item("Literal", 1) },
            }, 1, 3, 3, _ => label);

            Assert.AreEqual(label, content.Rows[0].Label);
        }

        [Test]
        public void CountsUseLongWhenMergedAndCurrencyFormattingIsCultureIndependent()
        {
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                var content = RunRewardDisplayContent.Build(new RewardGrantDto
                {
                    ResourceGoldDelta = 12345,
                    CardRewardItems = new[] { Item("Large", int.MaxValue), Item("large", int.MaxValue) },
                }, 33, 0, 9876543);

                Assert.AreEqual(4294967294L, content.CardTotalCount);
                Assert.AreEqual(4294967294L, content.Rows[0].Count);
                Assert.AreEqual("+12,345", content.GoldText);
                Assert.AreEqual("보유 골드  9,876,543", content.CurrentGoldText);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Test]
        public void OpenedPacksGroupCardsByPackAndKeepCommonUncommonUnderstated()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 50,
                StardustDelta = 1,
                OpenedPacks = new[]
                {
                    new OpenedCardPackDto { PackKind = "general_5", CardIds = new[] { "Goblin", "Goblin", "OrcWarrior", "firebolt", "Skeleton" } },
                    new OpenedCardPackDto { PackKind = "general_5", CardIds = new[] { "Goblin", "Meteor", "OrcWarrior", "firebolt", "Skeleton" } },
                    new OpenedCardPackDto { PackKind = "rarity_common_5", CardIds = new[] { "Goblin", "Goblin", "Goblin", "Skeleton", "firebolt" } },
                    new OpenedCardPackDto { PackKind = "rarity_uncommon_5", CardIds = new[] { "OrcBerserker", "ManaCannon", "Earthquake", "OrcBerserker", "ManaCannon" } },
                    new OpenedCardPackDto { PackKind = "rarity_rare_5", CardIds = new[] { "ElfElder", "OrcChieftain", "ElfElder", "ElfElder", "OrcChieftain" } },
                    new OpenedCardPackDto { PackKind = "rarity_unique_5", CardIds = new[] { "Meteor", "GaebangChief", "Meteor", "Meteor", "GaebangChief" } },
                    new OpenedCardPackDto { PackKind = "rarity_legendary_5", CardIds = new[] { "RedDragon", "Nuclear", "RedDragon", "RedDragon", "Nuclear" } },
                },
                SurplusGoldDelta = 15,
                SurplusConversions = new[] { new CardCopyConversionDto { CardId = "RedDragon", Copies = 1, Gold = 10 }, new CardCopyConversionDto { CardId = "Meteor", Copies = 1, Gold = 5 } },
            }, 13, 3, 100, id => "카드-" + id);

            Assert.AreEqual(7, content.TotalPackCount);
            Assert.AreEqual(2, content.GeneralPackCount);
            Assert.AreEqual(5, content.RarityPackCount);
            Assert.AreEqual(35, content.CardTotalCount);
            Assert.AreEqual("카드팩 7개 (일반 2 · 희귀도 5) · 카드 35장", content.CardSummaryText);
            Assert.AreEqual("일반 카드팩 (1/2)", content.PackGroups[0].Title);
            Assert.AreEqual("일반 카드팩 (2/2)", content.PackGroups[1].Title);
            Assert.AreEqual("승수 달성 보너스 팩 (커먼 5장 확정)", content.PackGroups[2].Title);
            Assert.AreEqual("승수 달성 보너스 팩 (언커먼 5장 확정)", content.PackGroups[3].Title);
            Assert.AreEqual("레어 카드팩 (레어 5장 확정)", content.PackGroups[4].Title);
            Assert.AreEqual("유니크 카드팩 (유니크 5장 확정)", content.PackGroups[5].Title);
            Assert.AreEqual("전설 카드팩 (전설 5장 확정)", content.PackGroups[6].Title);
            Assert.AreEqual(2, content.PackGroups[0].Cards[0].Count);
            Assert.AreEqual("카드-Goblin", content.PackGroups[0].Cards[0].Label);
            Assert.AreEqual("완성 카드 2장 → 골드", content.SurplusRowLabel);
            Assert.AreEqual("+15", content.SurplusRowValue);
            Assert.IsEmpty(content.EmptyMessage);
        }

        [Test]
        public void ThirtyThreeWinOpenedPacksNumberRepeatedGeneralAndLegendaryPacksFor130Cards()
        {
            var packs = Enumerable.Range(0, 17)
                .Select(_ => new OpenedCardPackDto { packKind = "general_5", cardIds = new[] { "Goblin", "Skeleton", "firebolt", "OrcWarrior", "A-111" } })
                .Concat(new[]
                {
                    new OpenedCardPackDto { packKind = "rarity_common_5", cardIds = new[] { "Goblin", "Goblin", "Skeleton", "Skeleton", "firebolt" } },
                    new OpenedCardPackDto { packKind = "rarity_uncommon_5", cardIds = new[] { "OrcBerserker", "ManaCannon", "Earthquake", "ManaCannon", "Earthquake" } },
                    new OpenedCardPackDto { packKind = "rarity_rare_5", cardIds = new[] { "ElfElder", "OrcChieftain", "ElfElder", "OrcChieftain", "ElfElder" } },
                    new OpenedCardPackDto { packKind = "rarity_unique_5", cardIds = new[] { "Meteor", "GaebangChief", "Meteor", "GaebangChief", "Meteor" } },
                })
                .Concat(Enumerable.Range(0, 5).Select(_ => new OpenedCardPackDto
                {
                    packKind = "rarity_legendary_5",
                    cardIds = new[] { "RedDragon", "Nuclear", "RedDragon", "Nuclear", "RedDragon" },
                }))
                .ToArray();

            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                resourceGoldDelta = 330,
                stardustDelta = 11,
                openedPacks = packs,
            }, 33, 0, 500);

            Assert.AreEqual(26, content.TotalPackCount);
            Assert.AreEqual(17, content.GeneralPackCount);
            Assert.AreEqual(9, content.RarityPackCount);
            Assert.AreEqual(130, content.CardTotalCount);
            Assert.AreEqual("카드팩 26개 (일반 17 · 희귀도 9) · 카드 130장", content.CardSummaryText);
            Assert.AreEqual("일반 카드팩 (1/17)", content.PackGroups[0].Title);
            Assert.AreEqual("일반 카드팩 (17/17)", content.PackGroups[16].Title);
            Assert.AreEqual("전설 카드팩 (전설 5장 확정) (1/5)", content.PackGroups[21].Title);
            Assert.AreEqual("전설 카드팩 (전설 5장 확정) (5/5)", content.PackGroups[25].Title);
        }

        [Test]
        public void UnopenedPackRewardsDisplayCanonicalPackLabelsAndCountsForPackOpeningScene()
        {
            var content = RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 330,
                StardustDelta = 11,
                PackRewardItems = new[]
                {
                    Item("rarity_legendary_5", 5),
                    Item("general_5", 17),
                    Item("rarity_common_5", 1),
                    Item("rarity_uncommon_5", 1),
                    Item("rarity_rare_5", 1),
                    Item("rarity_unique_5", 1),
                },
            }, 33, 0, 500);

            Assert.IsTrue(content.HasUnopenedPackRewards);
            Assert.AreEqual(26, content.UnopenedPackTotalCount);
            Assert.AreEqual(17, content.UnopenedGeneralPackCount);
            Assert.AreEqual(9, content.UnopenedRarityPackCount);
            Assert.AreEqual("카드팩 26개 보관함 지급 (일반 17 · 희귀도 9)", content.CardSummaryText);
            Assert.AreEqual(6, content.Rows.Count);
            Assert.AreEqual("general_5", content.Rows[0].CardId);
            Assert.AreEqual("일반 카드팩", content.Rows[0].Label);
            Assert.AreEqual(17, content.Rows[0].Count);
            Assert.AreEqual("승수 달성 보너스 팩 (커먼 5장 확정)", content.Rows[1].Label);
            Assert.AreEqual("승수 달성 보너스 팩 (언커먼 5장 확정)", content.Rows[2].Label);
            Assert.AreEqual("레어 카드팩 (레어 5장 확정)", content.Rows[3].Label);
            Assert.AreEqual("유니크 카드팩 (유니크 5장 확정)", content.Rows[4].Label);
            Assert.AreEqual("전설 카드팩 (전설 5장 확정)", content.Rows[5].Label);
            Assert.AreEqual(5, content.Rows[5].Count);
            Assert.IsEmpty(content.EmptyMessage);
        }

        private static RewardItemDto Item(string id, int count)
        {
            return new RewardItemDto { Id = id, Count = count };
        }
    }
}
