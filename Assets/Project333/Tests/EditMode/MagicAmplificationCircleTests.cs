using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // User-confirmed 2026-11-22: MagicAmplificationCircle is now a non-attacking SpellPower Building.
    public sealed class MagicAmplificationCircleTests
    {
        private const string CardId = MagicAmplificationCircleRules.CardId;
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/MagicAmplificationCircle.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        private static JsonCardDefinitionDatabase Database() => JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));

        private static BattleState State()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            return state;
        }

        private static BuildingState Summon(BattleState state, int column, int level = 0)
        {
            state.Player.Hand.Add(CardId);
            state.Player.Resources.Add(new ResourceSet(MagicAmplificationCircleRules.ManaCost, 0, 0, 0));
            var levels = new InMemoryCardUpgradeLevelProvider();
            levels.SetUpgradeLevel(PlayerId.Player, CardId, level);
            return new PlayCardService(Database().CreateProvider(), new SummonService(), levels)
                .PlayBuildingCard(state, PlayerId.Player, CardId, new TileCoord(column, 1));
        }

        [Test]
        public void Definition_IsCommonFantasyBuildingWithSpellPowerAndHpOnlyUpgrades()
        {
            var database = Database();
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == CardId);
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Building));
            Assert.That(record.DisplayName, Is.EqualTo("마법 증폭진"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.Cost.Mana, Is.EqualTo(2));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);

            var definition = (BuildingCardDefinition)database.CreateProvider().GetRequired(CardId);
            Assert.That(definition.CanAttack, Is.False);
            Assert.That(definition.Attack, Is.Zero);
            Assert.That(definition.Health, Is.EqualTo(10));
            Assert.That(definition.PhysicalDefense, Is.Zero);
            Assert.That(definition.MagicDefense, Is.Zero);
            Assert.That(definition.SpellPower, Is.EqualTo(10));
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(CardId, level);
                Assert.That(bonus.HpBonus, Is.EqualTo(level * (level + 1) / 2), "HP +1/+2/+3, summed (user 2026-12-11).");
                Assert.That(bonus.AttackBonus, Is.Zero, "No ATK increase at any level.");
            }

            var asset = AssetDatabase.LoadAssetAtPath<BuildingCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null, "The native asset keeps its path/GUID but is now a Building asset.");
            var native = (BuildingCardDefinition)asset.ToDefinition();
            Assert.That(native.Health, Is.EqualTo(10));
            Assert.That(native.SpellPower, Is.EqualTo(10));
            Assert.That(native.CanAttack, Is.False);
            Assert.That(native.Cost.Mana, Is.EqualTo(2));
            Assert.That(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath).Cards.Any(card => card == asset), Is.True);
            Assert.That(OwnedCardsUpgradeTableData.Build(definition).IsUpgradeable, Is.True);
        }

        [TestCase(0, 10)]
        [TestCase(3, 16)]
        public void SummonedBuilding_AddsSpellPowerWhileActiveAndStacks(int level, int hp)
        {
            var state = State();
            var first = Summon(state, 0, level);
            Assert.That(first.MaxHp, Is.EqualTo(hp));
            Assert.That(first.CanAttackAsBuilding, Is.False);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(10));
            Assert.That(SpellPowerRules.ApplyCurrent(state, PlayerId.Player, 20, DamageType.Magic), Is.EqualTo(30));
            Assert.That(SpellPowerRules.ApplyCurrent(state, PlayerId.Player, 20, DamageType.Physical), Is.EqualTo(20));
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.AI), Is.Zero);

            Summon(state, 1, level);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(20), "Two circles add together.");

            new EndTurnService().EndTurn(state);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(20), "Building SpellPower is not a turn buff.");

            first.IsDrained = true;
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(10), "A suppressed circle provides none.");
        }

        [Test]
        public void Tooltip_ShowsSpellPowerOnTheBuilding()
        {
            var state = State();
            var circle = Summon(state, 0);
            var titles = OccupantSpecialEffectTooltipCatalog.Build(Database().CreateProvider().GetRequired(CardId), circle)
                .Select(entry => entry.Title);
            Assert.That(titles, Has.Member("주문력 +10"));
        }

        [Test]
        public void LegacySpellTurnBuff_FromOlderSnapshotsStillTotalsAndExpires()
        {
            var state = State();
            state.PersistentEffects.Add(new PersistentEffectState(CardId, PlayerId.Player,
                MagicAmplificationCircleRules.EffectId, state.TurnNumber, "내 턴 종료 시", new ResourceSet()));
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(10));
            new EndTurnService().EndTurn(state);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.Zero);
        }
    }
}
