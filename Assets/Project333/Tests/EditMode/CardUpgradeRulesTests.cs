using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class CardUpgradeRulesTests
    {
        private static readonly string[] ExpectedUpgradeableCardIds =
        {
            "A-111",
            "A-112",
            "A-113",
            "A-212",
            "A-301",
            "A-413",
            "AntiAircraftGun",
            "ArmoredVehicle",
            "Assassin",
            "BiochemicalBomb",
            "BioEnhancer",
            "BlueDragon",
            "Cerberus",
            "Daehwandan",
            "DemonKing",
            "Earthquake",
            "ElfLongbowScout",
            "ElfElder",
            "firebolt",
            "Firewall",
            "FireSpear",
            "FlyingEye",
            "FlyingEyes",
            "Frost",
            "Ignis",
            "Kraken",
            "GaebangBranch",
            "GigaFactory",
            "Goblin",
            "GreenDragon",
            "HPPotion",
            "GoldMiner",
            "Golem",
            "Gwangma",
            "GaebangBeggar",
            "GaebangChief",
            "Hero",
            "Inn",
            "ManaPond",
            "MagicAmplificationCircle",
            "ManaCannon",
            "ManaPotion",
            "MerchantCaravan",
            "ManaWeaver",
            "MasterAssassin",
            "Meteor",
            "Mimic",
            "MurimGrandStrategist",
            "Nuclear",
            "NuclearPowerPlant",
            "OrcBerserker",
            "OrcChieftain",
            "OrcShaman",
            "OrcWarchief",
            "OrcWarrior",
            "Orge",
            "Phoenix",
            "PowerPlant",
            "PowerSatellite",
            "R-320",
            "RandomMachine",
            "ReboundingQi",
            "ScoutDrone",
            "RPG",
            "WhitePhosphorusGrenade",
            "FastingPill",
            "RedDragon",
            "RobotFactory",
            "Salamander",
            "Sangun",
            "Shaolin_1st_Disciple",
            "Huashan_1st_Disciple",
            "Emei_1st_Disciple",
            "EmeiAbbot",
            "HuashanElder",
            "LifeInjector",
            "NanoMachine",
            "ShaolinAbbot",
            "Shieldbearer",
            "Skeleton",
            "SkeletonArcher",
            "SkyBattleship",
            "StealthBomber",
            "SummonTrap",
            "Tank",
            "TimedBomb",
            "Troll",
            "Unicorn",
            "Vampire",
            "Werewolf",
            "Zombie",
        };

        private static readonly string[] ExpectedNonUpgradeableCardIds =
        {
            "PlasmaShield",
            "ManaShield",
            "CheonraJimang",
            "Gu",
            "HuanShu",
            "ManaStone",
            "ManaStoneBundle",
            "Microreactor",
            "PowerBank",
            "TenThousandYearSnowGinseng",
            "TrapReturn",
            "TrapMirrorField",
            "ExplosiveReactiveArmour",
            "IronDome",
            "AcupointSeal",
            "Flashbang",
            "JarOfGreed",
            "KillingStar",
            "Jetpack",
            "StalactiteMilk",
            "EMP",
            "RandomBox",
            "ClosedDoorTraining",
            "StarAbsorbingTome",
            "CryoGrenade",
            "FormlessPoision",
            "IllusionArray",
        };

        // User 2026-12-01: max level 3; target Lv.1/2/3 cost 3/33/333 copies and account gold.
        [TestCase(1, 3)]
        [TestCase(2, 33)]
        [TestCase(3, 333)]
        public void TryGetNextUpgradeCost_AllTargetLevelsUseConfirmedSchedule(int targetLevel, int amount)
        {
            Assert.That(CardUpgradeRules.TryGetNextUpgradeCost(targetLevel - 1, out var cost), Is.True);
            Assert.That(cost.LevelFrom, Is.EqualTo(targetLevel - 1));
            Assert.That(cost.LevelTo, Is.EqualTo(targetLevel));
            Assert.That(cost.RequiredCopyCount, Is.EqualTo(amount));
            Assert.That(cost.RequiredResourceGold, Is.EqualTo(amount));
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void TryGetNextUpgradeCost_NegativeLevelRetainsFirstLevelNormalization(int currentLevel)
        {
            Assert.That(CardUpgradeRules.TryGetNextUpgradeCost(currentLevel, out var cost), Is.True);
            Assert.That(cost.LevelFrom, Is.EqualTo(0)); Assert.That(cost.LevelTo, Is.EqualTo(1));
            Assert.That(cost.RequiredCopyCount, Is.EqualTo(3)); Assert.That(cost.RequiredResourceGold, Is.EqualTo(3));
        }

        [TestCase(4)]
        [TestCase(13)]
        [TestCase(int.MaxValue)]
        public void TryGetNextUpgradeCost_OverMaxLevelCannotCharge(int currentLevel)
        {
            Assert.That(CardUpgradeRules.TryGetNextUpgradeCost(currentLevel, out var cost), Is.False);
            Assert.That(cost, Is.EqualTo(default(CardUpgradeCost)));
        }
        [Test]
        public void TryGetNextUpgradeCost_FromLevelZero_UsesTargetLevelCost()
        {
            var hasCost = CardUpgradeRules.TryGetNextUpgradeCost(0, out var cost);

            Assert.That(hasCost, Is.True);
            Assert.That(cost.LevelFrom, Is.EqualTo(0));
            Assert.That(cost.LevelTo, Is.EqualTo(1));
            Assert.That(cost.RequiredCopyCount, Is.EqualTo(3));
            Assert.That(cost.RequiredResourceGold, Is.EqualTo(3));
        }

        [Test]
        public void TryGetNextUpgradeCost_ToMaxLevel_UsesTargetLevelCost()
        {
            var hasCost = CardUpgradeRules.TryGetNextUpgradeCost(2, out var cost);

            Assert.That(CardUpgradeRules.MaxLevel, Is.EqualTo(3));
            Assert.That(hasCost, Is.True);
            Assert.That(cost.LevelFrom, Is.EqualTo(2));
            Assert.That(cost.LevelTo, Is.EqualTo(3));
            Assert.That(cost.RequiredCopyCount, Is.EqualTo(333));
            Assert.That(cost.RequiredResourceGold, Is.EqualTo(333));
        }

        [Test]
        public void TryGetNextUpgradeCost_AtMaxLevel_ReturnsFalse()
        {
            var hasCost = CardUpgradeRules.TryGetNextUpgradeCost(3, out _);

            Assert.That(hasCost, Is.False);
            Assert.That(CardUpgradeRules.IsMaxLevel(3), Is.True);
            Assert.That(CardUpgradeRules.IsMaxLevel(2), Is.False);
        }

        [TestCase(-1, 10)]
        [TestCase(0, 10)]
        [TestCase(1, 13)]
        [TestCase(3, 19)]
        [TestCase(4, 10)]
        [TestCase(13, 10)]
        [TestCase(99, 10)]
        public void ApplyDamageBonus_UsesLevelZeroOutsideSupportedRange(
            int upgradeLevel,
            int expectedDamage)
        {
            Assert.That(
                CardLevelSpellRules.ApplyDamageBonus(baseDamage: 10, upgradeLevel),
                Is.EqualTo(expectedDamage));
        }

        // Standard (user 2026-12-01): Lv.1 HP +3, Lv.2 HP +3, Lv.3 ATK +3.
        [TestCase(0, 0, 0)]
        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 3, 6)]
        public void CalculateBonus_UsesAttackBonusAtMilestoneLevels(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [Test]
        public void CalculateBonus_ClampsLevelsToSupportedRange()
        {
            var belowMinimum = CardLevelStatRules.CalculateBonus(-3);
            var aboveMaximum = CardLevelStatRules.CalculateBonus(99);

            Assert.That(belowMinimum.AttackBonus, Is.EqualTo(0));
            Assert.That(belowMinimum.HpBonus, Is.EqualTo(0));
            Assert.That(aboveMaximum.AttackBonus, Is.EqualTo(3));
            Assert.That(aboveMaximum.HpBonus, Is.EqualTo(6));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 3, 6)]
        public void CalculateBonus_A301_UsesStandardUnitMilestones(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus("A-301", upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 3, 6)]
        public void CalculateBonus_Werewolf_UsesStandardUnitMilestones(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(WerewolfRules.CardId, upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase("A-212", 1, 0, 3)]
        [TestCase("A-212", 2, 0, 6)]
        [TestCase("A-212", 3, 1, 6)]
        [TestCase("Cerberus", 3, 1, 6)]
        [TestCase("A-413", 1, 0, 3)]
        [TestCase("A-413", 3, 1, 6)]
        public void CalculateBonus_SmallAttackCards_GainHpThenOneAttack(
            string cardId,
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            // User 2026-12-01: A-212, Cerberus, A-413: Lv.1 HP +3, Lv.2 HP +3, Lv.3 ATK +1.
            var bonus = CardLevelStatRules.CalculateBonus(cardId, upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        // User 2026-12-01: Demon King and Hero follow the standard schedule.
        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 3, 6)]
        public void CalculateBonus_DemonKing_UsesTripleAttackBonusAtLevelThirteen(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(DemonKingRules.CardId, upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        // User 2026-12-01: Demon King and Hero follow the standard schedule.
        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 3, 6)]
        public void CalculateBonus_Hero_UsesTripleAttackBonusAtLevelThirteen(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(HeroRules.CardId, upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_RobotFactory_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus("RobotFactory", upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_GaebangBranch_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus("GaebangBranch", upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_MerchantCaravan_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(
                MerchantCaravanRules.CardId,
                upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_Inn_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(InnRules.CardId, upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_PowerPlant_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus("PowerPlant", upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase(1, 0, 3)]
        [TestCase(2, 0, 6)]
        [TestCase(3, 0, 9)]
        public void CalculateBonus_NuclearPowerPlant_GrantsOnlyHpAtEveryLevel(
            int upgradeLevel,
            int expectedAttackBonus,
            int expectedHpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(
                NuclearPowerPlantRules.CardId,
                upgradeLevel);

            Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(expectedHpBonus));
        }

        [TestCase("Cerberus")]
        [TestCase("ManaPond")]
        public void RequestedUpgradeProgression_AppliesEveryLevelToActualSummons(string cardId)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json")));
            var provider = database.CreateProvider();
            // User 2026-12-01: Cerberus Lv.1/2 HP +3, Lv.3 ATK +1; Mana Pond HP +3 at every level.
            var expectedAttacks = cardId == "Cerberus"
                ? new[] { 10, 10, 10, 11 }
                : new[] { 0, 0, 0, 0 };
            var expectedHealth = cardId == "Cerberus"
                ? new[] { 66, 69, 72, 72 }
                : new[] { 20, 23, 26, 29 };
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(cardId, level);
                Assert.That(bonus.AttackBonus, Is.EqualTo(expectedAttacks[level] - expectedAttacks[0]), $"{cardId} Lv.{level} ATK");
                Assert.That(bonus.HpBonus, Is.EqualTo(expectedHealth[level] - expectedHealth[0]), $"{cardId} Lv.{level} HP");
                var deck = Enumerable.Repeat("Goblin", 33).ToArray();
                var state = new BattleSetupService().CreateInitialState(
                    new BattleSetupRequest(deck, deck, PlayerId.Player));
                state.SetPhase(PhaseType.Main);
                state.Player.Resources.Add(new ResourceSet(10, 0, 0, 10));
                state.Player.Hand.Add(cardId);
                var levels = new InMemoryCardUpgradeLevelProvider();
                levels.SetUpgradeLevel(PlayerId.Player, cardId, level);
                var play = new PlayCardService(provider,
                    new SummonService(), levels);
                var coord = new TileCoord(0, 0);
                OccupantState occupant;
                if (cardId == "Cerberus")
                {
                    occupant = play.PlayUnitCard(state, PlayerId.Player, cardId, coord);
                    Assert.That(occupant.EffectiveHitsPerAttack, Is.EqualTo(3));
                }
                else
                {
                    var building = play.PlayBuildingCard(state, PlayerId.Player, cardId, coord);
                    occupant = building;
                    Assert.That(building.CanAttackAsBuilding, Is.False);
                    Assert.That(building.TurnStartResourceGain.Mana, Is.EqualTo(3));
                }
                Assert.That(occupant.Attack, Is.EqualTo(expectedAttacks[level]), $"Summoned {cardId} Lv.{level} ATK");
                Assert.That(occupant.MaxHp, Is.EqualTo(expectedHealth[level]), $"Summoned {cardId} Lv.{level} max HP");
                Assert.That(occupant.CurrentHp, Is.EqualTo(expectedHealth[level]), $"Summoned {cardId} Lv.{level} current HP");
            }
        }

        [Test]
        public void Nuclear_JsonDefinitionIsUpgradeableAndAddsThreeImmediateDamageAtEveryLevel()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json")));
            var record = database.Cards.Single(card => card.Id == NuclearRules.CardId);
            var definition = (ScriptedSpellCardDefinition)record.ToDefinition();

            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(definition.Damage, Is.EqualTo(100));
            Assert.That(definition.DamageType, Is.EqualTo(DamageType.Fixed));
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var damage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage, level);
                Assert.That(damage, Is.EqualTo(100 + 3 * level), $"Nuclear Lv.{level} immediate damage");
                if (level > 0)
                    Assert.That(damage - CardLevelSpellRules.ApplyDamageBonus(definition.Damage, level - 1), Is.EqualTo(3));
            }
            Assert.That(NuclearRules.FalloutDamage, Is.EqualTo(10), "Card upgrades do not increase fallout ticks.");
        }

        [Test]
        public void IsCardUpgradeable_CurrentCardsJson_MatchesLockedPolicy()
        {
            var path = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(path));
            var definitions = database.ToDefinitions();

            var upgradeableCardIds = definitions
                .Where(CardUpgradeRules.IsCardUpgradeable)
                .Select(definition => definition.CardId)
                .ToArray();
            var nonUpgradeableCardIds = definitions
                .Where(definition => !CardUpgradeRules.IsCardUpgradeable(definition))
                .Select(definition => definition.CardId)
                .ToArray();

            Assert.That(upgradeableCardIds, Is.EquivalentTo(ExpectedUpgradeableCardIds));
            Assert.That(nonUpgradeableCardIds, Is.EquivalentTo(ExpectedNonUpgradeableCardIds));
        }
    }
}
