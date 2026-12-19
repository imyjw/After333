using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 생산, user-confirmed 2026-11-22: every turn-start producing summon shows 생산 and "생산:자원+n" text.
    public sealed class ProductionTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [TestCase("MerchantCaravan", "생산:골드+3")]
        [TestCase("Inn", "생산:기+1")]
        [TestCase("NuclearPowerPlant", "생산:전력+3. 유산: 전장 전체에 30의 물리 데미지를 입힌다.")]
        [TestCase("GoldMiner", "생산:골드+1")]
        [TestCase("ManaPond", "생산:마나+3")]
        [TestCase("ManaWeaver", "생산:마나+1")]
        public void ProducingSummon_UsesProductionWordingAndTooltip(string cardId, string effectText)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == cardId);
            Assert.That(record.EffectText, Is.EqualTo(effectText));

            var definition = database.CreateProvider().GetRequired(cardId);
            var tooltip = OccupantSpecialEffectTooltipCatalog.Build(definition).Single(entry => entry.Title == "생산");
            Assert.That(tooltip.Description, Is.EqualTo("내 턴 시작 시, 자원을 획득한다."));

            var native = AssetDatabase.LoadAssetAtPath<CardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/" + cardId + ".asset");
            Assert.That(native, Is.Not.Null);
            Assert.That(native.EffectText, Is.EqualTo(effectText));
        }

        [Test]
        public void EveryProducingSummon_IsCoveredAndNonProducersHaveNoTooltip()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var provider = database.CreateProvider();
            foreach (var record in database.Cards.Where(card =>
                         card.DefinitionType == JsonCardDefinitionKind.Unit || card.DefinitionType == JsonCardDefinitionKind.Building))
            {
                var gain = record.TurnStartResourceGain == null ? new ResourceSet()
                    : new ResourceSet(record.TurnStartResourceGain.Mana, record.TurnStartResourceGain.Qi,
                        record.TurnStartResourceGain.Power, record.TurnStartResourceGain.Gold);
                var titles = OccupantSpecialEffectTooltipCatalog.Build(provider.GetRequired(record.Id)).Select(e => e.Title).ToArray();
                if (ProductionRules.HasProduction(gain))
                {
                    Assert.That(record.EffectText, Does.StartWith(ProductionRules.Describe(gain)), record.Id);
                    Assert.That(titles, Does.Contain("생산"), record.Id);
                }
                else if (record.Id == RandomMachineRules.CardId)
                {
                    // Random production has no fixed TurnStartResourceGain but is still a 생산 card.
                    Assert.That(titles, Does.Contain("생산"), record.Id);
                }
                else
                {
                    Assert.That(titles, Does.Not.Contain("생산"), record.Id);
                }
            }
        }

        [TestCase("TenThousandYearSnowGinseng", "다음 내 3턴 동안 생산:기+3")]
        [TestCase("Microreactor", "다음 내 3턴 동안 생산:전력+1")]
        public void PersistentResourceSpell_UsesProductionWordingAndTooltip(string cardId, string effectText)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            Assert.That(database.Cards.Single(card => card.Id == cardId).EffectText, Is.EqualTo(effectText));
            var definition = database.CreateProvider().GetRequired(cardId);
            Assert.That(definition, Is.InstanceOf<PersistentResourceSpellCardDefinition>());
            var tooltip = OccupantSpecialEffectTooltipCatalog.Build(definition).Single(entry => entry.Title == "생산");
            Assert.That(tooltip.Description, Is.EqualTo("내 턴 시작 시, 자원을 획득한다."));
            var native = AssetDatabase.LoadAssetAtPath<CardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/" + cardId + ".asset");
            Assert.That(native.EffectText, Is.EqualTo(effectText));
        }

        [Test]
        public void Describe_JoinsSeveralResourcesInFixedOrder()
        {
            Assert.That(ProductionRules.Describe(new ResourceSet(1, 0, 0, 3)), Is.EqualTo("생산:마나+1, 골드+3"));
            Assert.That(ProductionRules.Describe(new ResourceSet()), Is.Empty);
        }
    }
}
