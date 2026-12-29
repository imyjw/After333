using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // Landscape owned-card window content (user 2026-12-02), built from the current battle database.
    public sealed class OwnedCardDetailModelTests
    {
        private static IReadOnlyList<JsonCardDefinitionRecord> s_records;

        private static IReadOnlyList<JsonCardDefinitionRecord> Records =>
            s_records ?? (s_records = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards);

        private static OwnedCardDetailModel Build(string cardId, int copies = 0, int level = 0, long gold = 0,
            long stardust = long.MaxValue)
        {
            var record = Records.Single(card => card.Id == cardId);
            return OwnedCardDetailModel.Build(record.ToDefinition(), record.DisplayName, record.Rarity, record.Affiliation,
                record.EffectText, record.SpecialEffectText, copies, level, gold, stardust);
        }

        private static string[] Labels(OwnedCardDetailModel model) => model.StatCells.Select(cell => cell.Label).ToArray();
        private static string Value(OwnedCardDetailModel model, string label) => model.StatCells.Single(cell => cell.Label == label).Value;

        [Test]
        public void Unit_ShowsEightCellsInConfirmedOrderWithLevelledStats()
        {
            var model = Build("Kraken");
            Assert.That(model.Kind, Is.EqualTo(OwnedCardDetailKind.Unit));
            Assert.That(model.RarityLabel, Is.EqualTo("Uncommon"));
            Assert.That(model.DisplayName, Is.EqualTo("크라켄"));
            Assert.That(model.AffiliationLine, Is.EqualTo("중립 · 야수"));
            Assert.That(model.LevelText, Is.EqualTo("Lv.0"));
            Assert.That(Labels(model), Is.EqualTo(new[] { "공격력", "체력", "물리 방어력", "마법 방어력", "공격 방식", "피해 종류", "비용", "이동" }));
            Assert.That(model.StatCells.Select(cell => cell.Value).ToArray(),
                Is.EqualTo(new[] { "40", "50", "0", "0", "근거리", "물리", "골드 4", "가능" }));
            Assert.That(model.EffectText, Is.EqualTo("효과 없음"));

            var maxed = Build("Kraken", level: 3);
            Assert.That(Value(maxed, "공격력"), Is.EqualTo("46"), "Standard Lv.3 (2026-12-11): ATK +6.");
            Assert.That(Value(maxed, "체력"), Is.EqualTo("56"), "Standard Lv.3 (2026-12-11): HP +6.");
            Assert.That(maxed.LevelText, Is.EqualTo("Lv.3"));
        }

        [Test]
        public void EveryUnitAndBuilding_UsesItsTypeSpecificCells()
        {
            foreach (var record in Records.Where(card => card.DefinitionType == JsonCardDefinitionKind.Unit))
            {
                var model = Build(record.Id, level: 2);
                Assert.That(model.StatCells.Count, Is.EqualTo(8), record.Id);
                Assert.That(Value(model, "물리 방어력"), Is.EqualTo(record.PhysicalDefense.ToString()), record.Id);
                Assert.That(Value(model, "마법 방어력"), Is.EqualTo(record.MagicDefense.ToString()), record.Id);
                Assert.That(Value(model, "이동"), Is.EqualTo(record.CanMove ? "가능" : "불가능"), record.Id);
            }

            foreach (var record in Records.Where(card => card.DefinitionType == JsonCardDefinitionKind.Building))
            {
                var model = Build(record.Id, level: 3);
                Assert.That(model.Kind, Is.EqualTo(OwnedCardDetailKind.Building), record.Id);
                Assert.That(Labels(model), Is.EqualTo(new[] { "체력", "물리 방어력", "마법 방어력", "비용", "이동", "공격" }), record.Id);
                Assert.That(Value(model, "이동"), Is.EqualTo("불가능"), record.Id);
                // Only the non-attacking building window exists so far (user 2026-12-02).
                Assert.That(Value(model, "공격"), Is.EqualTo("불가능"), record.Id + ": an attacking building needs its own window.");
                Assert.That(model.AffiliationLine, Does.Not.Contain("·"), record.Id + ": buildings have no unit race.");
            }
        }

        [Test]
        public void MixedAndZeroCosts_ListEveryResourceWithIcons()
        {
            var cerberus = Build("Cerberus").StatCells.Single(cell => cell.Label == "비용");
            Assert.That(cerberus.IsCost, Is.True);
            Assert.That(cerberus.Value, Is.EqualTo("마나 3 + 골드 3"));
            Assert.That(cerberus.CostParts.Select(part => part.Resource).ToArray(),
                Is.EqualTo(new[] { OwnedCardCostResource.Mana, OwnedCardCostResource.Gold }));
            Assert.That(Value(Build("BiochemicalBomb"), "비용"), Is.EqualTo("전력 4 + 골드 1"));

            foreach (var trap in Records.Where(card => card.DefinitionType == JsonCardDefinitionKind.TrapSpell))
            {
                var cost = Build(trap.Id).StatCells[0];
                Assert.That(cost.Label, Is.EqualTo("비용"), trap.Id);
                Assert.That(cost.Value, Is.EqualTo("0"), trap.Id + ": traps are placed for free.");
                Assert.That(cost.CostParts, Is.Empty, trap.Id);
            }
        }

        [Test]
        public void Spells_ShowCostAndOnlyUpgradeableSpellsShowTheirEffectValue()
        {
            foreach (var record in Records.Where(card => card.DefinitionType != JsonCardDefinitionKind.Unit &&
                                                          card.DefinitionType != JsonCardDefinitionKind.Building &&
                                                          card.DefinitionType != JsonCardDefinitionKind.WeaponSpell))
            {
                var definition = record.ToDefinition();
                var model = Build(record.Id, level: 1);
                Assert.That(model.Kind, Is.EqualTo(OwnedCardDetailKind.Spell), record.Id);
                Assert.That(model.StatCells[0].Label, Is.EqualTo("비용"), record.Id);
                var table = OwnedCardsUpgradeTableData.Build(definition);
                var expectsValue = CardUpgradeRules.IsCardUpgradeable(definition);
                Assert.That(table.Rows.Count > 0, Is.EqualTo(expectsValue), record.Id);
                var effectCells = model.StatCells.Count(cell => !cell.IsCost);
                Assert.That(effectCells, Is.EqualTo(expectsValue ? 1 : 0), record.Id);
            }

            // Weapon spells show Attack, Durability, Attack Type, Damage Type, and Cost.
            foreach (var weaponRecord in Records.Where(card => card.DefinitionType == JsonCardDefinitionKind.WeaponSpell))
            {
                var model = Build(weaponRecord.Id, level: 1);
                Assert.That(model.Kind, Is.EqualTo(OwnedCardDetailKind.Spell), weaponRecord.Id);
                Assert.That(Labels(model), Is.EqualTo(new[] { "공격력", "내구도", "공격 방식", "피해 종류", "비용" }), weaponRecord.Id);
            }
        }

        // User 2026-12-11: Lv.0 -> Lv.1 adds +1.
        [TestCase("firebolt", "피해량 (마법)", 10, "피해량+1")]
        [TestCase("Nuclear", "피해량 (고정)", 100, "피해량+1")]
        [TestCase("Earthquake", "피해량 (물리)", 10, "피해량+1")]
        public void DamageSpell_ShowsLevelledDamageAndNextIncrease(string cardId, string label, int baseDamage, string increase)
        {
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                Assert.That(Value(Build(cardId, level: level), label), Is.EqualTo((baseDamage + level * (level + 1) / 2).ToString()), cardId + " Lv." + level);
            Assert.That(Build(cardId, 3, 0, 3).ButtonIncreaseText, Is.EqualTo(increase));
        }

        [Test]
        public void NonDamageSpells_UseEffectSpecificLabels()
        {
            Assert.That(Labels(Build("HPPotion")), Does.Contain("회복량"));
            Assert.That(Labels(Build("Daehwandan")), Does.Contain("마스터 공격력 증가"));
            Assert.That(Labels(Build("BioEnhancer")), Does.Contain("공격력 증가"));
            Assert.That(Labels(Build("LifeInjector")), Does.Contain("최대 체력 증가"));
            Assert.That(Labels(Build("ManaPotion")), Does.Contain("주문력 증가"));
            Assert.That(Build("HPPotion", 3, 0, 3).ButtonIncreaseText, Is.EqualTo("회복량+1"));
        }

        [Test]
        public void SummonTrap_ShowsFreeSetupUpgradedDamageAndActivationCost()
        {
            var model = Build("SummonTrap", level: 3);
            Assert.That(Labels(model), Is.EqualTo(new[] { "비용", "피해량 (물리)", "발동 비용" }));
            Assert.That(Value(model, "비용"), Is.EqualTo("0"));
            Assert.That(Value(model, "피해량 (물리)"), Is.EqualTo("26"));
            Assert.That(Value(model, "발동 비용"), Is.EqualTo("골드 1"));
            Assert.That(model.EffectText, Does.Contain("물리 데미지 26").And.Not.Contain("물리 데미지 20"));
        }

        [Test]
        public void LevelUpButton_ExplainsEveryState()
        {
            var shortCards = Build("Kraken", copies: 2, level: 0, gold: 100);
            Assert.That(shortCards.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.NotEnoughCards));
            Assert.That(shortCards.ButtonTitle, Is.EqualTo("카드 부족"));
            Assert.That(shortCards.ButtonIncreaseText, Is.EqualTo("공격력+1 체력+1")); // User 2026-12-11 standard
            Assert.That(shortCards.ButtonShowsGoldCost, Is.True);
            Assert.That(shortCards.RequiredGold, Is.EqualTo(10)); // 2026-12-13 costs: copies 3, gold 10, Stardust 1.
            Assert.That(shortCards.RequiredStardust, Is.EqualTo(1));
            Assert.That(shortCards.CopyProgressText, Is.EqualTo("보유 카드 2 / 3"));
            Assert.That(shortCards.CopyProgress, Is.EqualTo(2f / 3f).Within(.0001f));

            var shortGold = Build("Kraken", copies: 3, level: 0, gold: 9);
            Assert.That(shortGold.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.NotEnoughGold));
            Assert.That(shortGold.ButtonTitle, Is.EqualTo("골드 부족"));

            var shortStardust = Build("Kraken", copies: 3, level: 0, gold: 10, stardust: 0);
            Assert.That(shortStardust.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.NotEnoughStardust));
            Assert.That(shortStardust.ButtonTitle, Is.EqualTo("별의 조각 부족"));
            Assert.That(Build("Kraken", copies: 3, level: 0, gold: 10, stardust: 1).ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.Ready));

            var ready = Build("Kraken", copies: 10, level: 1, gold: 100, stardust: 5);
            Assert.That(ready.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.Ready));
            Assert.That(ready.ButtonTitle, Is.EqualTo("Level Up"));
            Assert.That(ready.ButtonIncreaseText, Is.EqualTo("공격력+2 체력+2"));
            Assert.That(ready.RequiredGold, Is.EqualTo(100));
            Assert.That(ready.RequiredStardust, Is.EqualTo(5));
            Assert.That(ready.CopyProgressText, Is.EqualTo("보유 카드 10 / 10"));

            Assert.That(Build("Kraken", 333, 2, 333).ButtonIncreaseText, Is.EqualTo("공격력+3 체력+3"));
            Assert.That(Build("Cerberus", 333, 2, 333).ButtonIncreaseText, Is.EqualTo("공격력+1 체력+3"));
            Assert.That(Build("ManaPond", 333, 2, 333).ButtonIncreaseText, Is.EqualTo("체력+3"));

            var max = Build("Kraken", copies: 7, level: 3, gold: 1000);
            Assert.That(max.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.MaxLevel));
            Assert.That(max.ButtonTitle, Is.EqualTo("MAX"));
            Assert.That(max.ButtonShowsGoldCost, Is.False);
            Assert.That(max.CopyProgressText, Is.EqualTo("보유 카드 7장 · MAX"));

            var locked = Build("Microreactor", copies: 100, level: 0, gold: 1000);
            Assert.That(locked.ButtonState, Is.EqualTo(OwnedCardUpgradeButtonState.NotUpgradeable));
            Assert.That(locked.ButtonTitle, Is.EqualTo("강화 불가"));
            Assert.That(locked.ShowsCopyProgressBar, Is.False);
            Assert.That(locked.CopyProgressText, Is.EqualTo("보유 카드 100장"));
        }

        [Test]
        public void UpgradedStatsKeepTheirBaseAndGain()
        {
            // User example 2026-12-02, values per 2026-12-11 schedule: Cerberus Lv.2 ATK 11(10+1), HP 69(66+3); Lv.3 ATK 12(10+2), HP 72(66+6).
            var lv2 = Build("Cerberus", level: 2);
            var hp2 = lv2.StatCells.Single(cell => cell.Label == "체력");
            Assert.That((hp2.Value, hp2.BaseValue, hp2.Bonus), Is.EqualTo(("69", 66, 3)));
            Assert.That(lv2.StatCells.Single(cell => cell.Label == "공격력").Bonus, Is.EqualTo(1));

            var lv3 = Build("Cerberus", level: 3);
            var attack3 = lv3.StatCells.Single(cell => cell.Label == "공격력");
            Assert.That((attack3.Value, attack3.BaseValue, attack3.Bonus), Is.EqualTo(("12", 10, 2)));
            Assert.That(lv3.StatCells.Single(cell => cell.Label == "체력").Bonus, Is.EqualTo(6));

            var building = Build("ManaPond", level: 3).StatCells.Single(cell => cell.Label == "체력");
            Assert.That(building.Bonus, Is.EqualTo(6));
            var spell = Build("firebolt", level: 2).StatCells.Single(cell => cell.Label == "피해량 (마법)");
            Assert.That((spell.Value, spell.BaseValue, spell.Bonus), Is.EqualTo(("13", 10, 3)));
            Assert.That(Build("Kraken").StatCells.Any(cell => cell.HasBonus), Is.False, "Lv.0 shows plain values.");
            Assert.That(Build("Kraken", level: 3).StatCells.Where(cell => cell.Label == "물리 방어력").All(cell => !cell.HasBonus), Is.True);
        }

        [Test]
        public void CardTypeChipNamesTheThreeKinds()
        {
            Assert.That(Build("Kraken").TypeLabel, Is.EqualTo("유닛"));
            Assert.That(Build("ManaPond").TypeLabel, Is.EqualTo("건물"));
            Assert.That(Build("firebolt").TypeLabel, Is.EqualTo("마법"));
            Assert.That(Build("SummonTrap").TypeLabel, Is.EqualTo("마법 · 트랩"));
        }

        [Test]
        public void CerberusSpecialEffectIsKorean()
        {
            var text = Build("Cerberus").EffectText;
            Assert.That(text, Does.Contain("3연타"));
            Assert.That(text, Does.Not.Contain("Triple Attack"));
        }

        [Test]
        public void NoCardShowsEnglishSpecialEffectText()
        {
            // User 2026-12-02: Berserker → 버서커, Endure → 불굴, Double Attack → 2연타, persistent-spell note in Korean.
            foreach (var record in Records)
            {
                // ATK/HP stay as the game's stat abbreviations.
                var text = (record.SpecialEffectText ?? string.Empty).Replace("ATK", string.Empty).Replace("HP", string.Empty);
                Assert.That(text, Does.Not.Match("[A-Za-z]{3,}"), record.Id);
            }
            Assert.That(Build("OrcWarchief").EffectText, Does.Contain("불굴"));
            Assert.That(Build("Gwangma").EffectText, Does.Contain("버서커").And.Contain("2연타"));
        }

        [Test]
        public void EffectFormatterSizesHeadersAndColorsKeywordsAndDamage()
        {
            var formatted = OwnedCardEffectTextFormatter.Format("효과\n대상 하나에게 마법 피해 10\n\n특수효과\n비행, 3연타");
            Assert.That(formatted, Does.StartWith("<size=" + OwnedCardEffectTextFormatter.BodySize + ">"));
            Assert.That(formatted, Does.Contain("<size=" + OwnedCardEffectTextFormatter.HeaderSize + "><color=" + OwnedCardEffectTextFormatter.HeaderColor + "><b>효과</b></color></size>"));
            Assert.That(formatted, Does.Contain("<color=" + OwnedCardEffectTextFormatter.HeaderColor + "><b>특수효과</b></color>"));
            Assert.That(formatted, Does.Contain("<color=" + OwnedCardEffectTextFormatter.DamageColor + ">10</color>"), "Damage numbers are not bold.");
            Assert.That(formatted, Does.Contain("<color=" + OwnedCardEffectTextFormatter.KeywordColor + ">비행</color>"));
            Assert.That(formatted, Does.Contain("<color=" + OwnedCardEffectTextFormatter.KeywordColor + ">3연타</color>"));
            Assert.That(formatted, Does.Not.Contain("<b>비행</b>"));
            Assert.That(OwnedCardEffectTextFormatter.Format("물리 데미지 29을 입힌다."), Does.Contain(">29</color>"));
            Assert.That(OwnedCardEffectTextFormatter.Format("상대방 타일 전체에 20 마법 피해"), Does.Contain(">20</color>"));
            Assert.That(OwnedCardEffectTextFormatter.Format("생산:마나+3"), Does.Not.Contain("<color"), "Production amounts are not damage.");
            Assert.That(OwnedCardEffectTextFormatter.Format("효과 없음"), Is.EqualTo("<size=" + OwnedCardEffectTextFormatter.BodySize + ">효과 없음</size>"));
        }

        [Test]
        public void RarityLabelsUseTheConfirmedEnglishNames()
        {
            Assert.That(OwnedCardDetailModel.FormatRarityLabel(CardRarity.Common), Is.EqualTo("Common"));
            Assert.That(OwnedCardDetailModel.FormatRarityLabel(CardRarity.Uncommon), Is.EqualTo("Uncommon"));
            Assert.That(OwnedCardDetailModel.FormatRarityLabel(CardRarity.Rare), Is.EqualTo("Rare"));
            Assert.That(OwnedCardDetailModel.FormatRarityLabel(CardRarity.Unique), Is.EqualTo("Unique"));
            Assert.That(OwnedCardDetailModel.FormatRarityLabel(CardRarity.Legendary), Is.EqualTo("Legendary"));
        }

        [Test]
        public void EffectText_KeepsLevelledWordingAndSections()
        {
            var nuclear = Build("Nuclear", level: 1);
            Assert.That(nuclear.EffectText, Does.StartWith("효과\n").Or.StartWith("효과\r\n"));
            Assert.That(nuclear.EffectText, Does.Contain("고정 데미지 101을 입힌다."));
            Assert.That(nuclear.EffectText, Does.Not.Contain("특수효과"));
            Assert.That(Build("firebolt", level: 3).EffectText,
                Does.StartWith("효과\n").Or.StartWith("효과\r\n").And.Contain("마법 피해 16").And.Not.Contain("(기본 수치)"));
            Assert.That(Build("firebolt", level: 0).EffectText,
                Does.Contain("마법 피해 10").And.Not.Contain("(기본 수치)"));
            Assert.That(Build("Firewall", level: 3).EffectText,
                Does.Contain("21 마법 데미지").And.Not.Contain("특수효과"));
        }
    }
}
