using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class SkyBattleshipTests
    {
        private const string CardId = "SkyBattleship";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/SkyBattleship.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_AndNativeAsset_MatchConfirmedSpec()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(card => card.Id == CardId);
            Assert.That(record.DisplayName, Is.EqualTo("공중전함"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(10));
            Assert.That(record.Cost.Mana, Is.EqualTo(0));
            Assert.That(record.Cost.Qi, Is.EqualTo(0));
            Assert.That(record.Cost.Gold, Is.EqualTo(0));
            Assert.That(record.Attack, Is.EqualTo(100));
            Assert.That(record.Health, Is.EqualTo(90));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasFlying, Is.True);
            Assert.That(record.IsScience, Is.True);
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(3));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var definition = database.CreateProvider().GetRequired(CardId) as UnitCardDefinition;
            Assert.That(definition, Is.Not.Null);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.Rarity, Is.EqualTo(CardRarity.Unique));
            var native = asset.ToDefinition() as UnitCardDefinition;
            Assert.That(native, Is.Not.Null);
            Assert.That(native.DisplayName, Is.EqualTo("공중전함"));
            Assert.That(native.Cost.Power, Is.EqualTo(10));
            Assert.That(native.Attack, Is.EqualTo(100));
            Assert.That(native.Health, Is.EqualTo(90));
            Assert.That(native.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(native.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(native.HasFlying, Is.True);
            Assert.That(native.IsScience, Is.True);
            Assert.That(native.SciencePowerUpkeep, Is.EqualTo(3));
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(card => card == asset), Is.True);
        }

        [Test]
        public void StandardUpgradeSchedule_MatchesConfirmedLevels1To3()
        {
            var expectedAttack = 100;
            var expectedHp = 90;
            for (var level = 1; level <= CardUpgradeRules.MaxLevel; level++)
            {
                if (level == 3)
                {
                    expectedAttack += 3;
                }
                else
                {
                    expectedHp += 3;
                }

                Assert.That(CardLevelStatRules.ApplyAttackBonus(CardId, 100, level), Is.EqualTo(expectedAttack), $"Lv.{level} ATK");
                Assert.That(CardLevelStatRules.ApplyHpBonus(CardId, 90, level), Is.EqualTo(expectedHp), $"Lv.{level} HP");
            }

            Assert.That(expectedAttack, Is.EqualTo(103));
            Assert.That(expectedHp, Is.EqualTo(96));
        }

        [Test]
        public void SpecialEffectTooltips_IncludeFlyingPowerUpkeepAndDrained()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var definition = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath))
                .CreateProvider().GetRequired(CardId);

            var tooltips = OccupantSpecialEffectTooltipCatalog.Build(definition);
            var titles = tooltips.Select(t => t.Title).ToArray();

            Assert.That(titles, Does.Contain("비행"));
            Assert.That(titles, Does.Contain("전력소모: 3"));
            Assert.That(titles, Does.Contain("방전"));
        }

        [Test]
        public void ScienceUpkeepThree_DrainsWhenInsufficientPowerAndGold_AndIsEligibleForEmp()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath)).CreateProvider();
            var definition = (UnitCardDefinition)provider.GetRequired(CardId);

            var unit = new UnitState(
                runtimeId: "sky-1",
                cardId: definition.CardId,
                ownerId: PlayerId.Player,
                position: new TileCoord(0, 1),
                attackType: definition.AttackType,
                damageType: definition.DamageType,
                attack: definition.Attack,
                maxHp: definition.Health,
                canMove: definition.CanMove,
                isScience: definition.IsScience,
                sciencePowerUpkeep: definition.SciencePowerUpkeep,
                races: definition.Races,
                hasFlying: definition.HasFlying);

            Assert.That(EmpRules.IsAffectedTarget(unit), Is.True);
            Assert.That(unit.HasRace(UnitRace.Robot), Is.True);

            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(
                Enumerable.Range(0, 20).Select(i => $"P-{i}").ToArray(),
                Enumerable.Range(0, 20).Select(i => $"A-{i}").ToArray(),
                PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.TurnStart);
            state.Player.Resources.Spend(new ResourceSet(0, 0, 0, state.Player.Resources.Gold));
            state.Player.Resources.Add(new ResourceSet(0, 0, power: 2, gold: 0));
            state.PlayerBoard.Place(unit.Position, unit);

            new ScienceUpkeepService().ResolveUpkeep(state);

            Assert.That(unit.IsDrained, Is.True);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(2));
        }
    }
}
