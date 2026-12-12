using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class PowerSatelliteTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/PowerSatellite.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Building/PowerSatellite/PowerSatellite.controller";

        [Test]
        public void PowerSatellite_JsonAndUpgradeRules_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == PowerSatelliteRules.CardId);
            var provider = database.CreateProvider();
            var building = (BuildingCardDefinition)provider.GetRequired(PowerSatelliteRules.CardId);

            Assert.That(building.DisplayName, Is.EqualTo("발전 위성"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(building.Cost.Power, Is.EqualTo(3));
            Assert.That(building.Cost.Mana + building.Cost.Qi + building.Cost.Gold, Is.EqualTo(0));
            Assert.That(building.Health, Is.EqualTo(20));
            Assert.That(building.Attack, Is.EqualTo(0));
            Assert.That(building.CanAttack, Is.False);
            Assert.That(building.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(building.PhysicalDefense, Is.EqualTo(0));
            Assert.That(building.MagicDefense, Is.EqualTo(0));
            Assert.That(building.SciencePowerUpkeep, Is.EqualTo(0));
            Assert.That(record.SpecialEffectText, Is.EqualTo(PowerSatelliteRules.SpecialEffectText));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(building), Is.True);

            for (var lv = 1; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(PowerSatelliteRules.CardId, lv);
                Assert.That(bonus.AttackBonus, Is.EqualTo(0), $"Lv.{lv} ATK");
                Assert.That(bonus.HpBonus, Is.EqualTo(lv * (lv + 1) / 2), $"Lv.{lv} HP");
            }

            Assert.That(CardLevelStatRules.ApplyHpBonus(PowerSatelliteRules.CardId, building.Health, 3), Is.EqualTo(26));
        }

        [Test]
        public void PowerSatellite_NativeCardAssetAndController_AreRegisteredAndComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<BuildingCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(PowerSatelliteRules.CardId));
            Assert.That(cardAsset.ToDefinition().Cost.Power, Is.EqualTo(3));
            Assert.That(cardAsset.SpecialEffectText, Is.EqualTo(PowerSatelliteRules.SpecialEffectText));
            Assert.That(cardAsset.BoardSprite, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == PowerSatelliteRules.CardId), Is.True);

            var cardArt = Resources.Load<Sprite>("Project333/CardArtwork/PowerSatellite");
            Assert.That(cardArt, Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", PowerSatelliteRules.TransmitAnimationStateName, "BeAttacked", "Death" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                Assert.That(clip.isLooping, Is.EqualTo(stateName == "Idle"), $"Loop mismatch for '{stateName}'");
            }
        }

        [Test]
        public void PowerSatellite_ExemptsOrthogonallyAdjacentUpkeep_AndRestoresDrained()
        {
            var state = CreateBattleState(initialPower: 1);
            var board = state.PlayerBoard;

            // Place PowerSatellite at (2, 0)
            var sat = CreatePowerSatellite("sat-1", new TileCoord(2, 0));
            board.Place(sat.Position, sat);

            // Orthogonally adjacent science unit at (1, 0) — pre-marked Drained to verify restoration
            var leftUnit = CreateUpkeepUnit("u-left", new TileCoord(1, 0), upkeep: 2);
            leftUnit.IsDrained = true;
            board.Place(leftUnit.Position, leftUnit);

            // Orthogonally adjacent science building at (3, 0) — upkeep building should also be exempt
            var rightBuilding = new BuildingState(
                "b-right",
                "RobotFactory",
                PlayerId.Player,
                new TileCoord(3, 0),
                canAttack: false,
                attack: 0,
                maxHp: 50,
                damageType: DamageType.None,
                sciencePowerUpkeep: 1);
            board.Place(rightBuilding.Position, rightBuilding);

            // Diagonal science unit at (1, 1) — NOT orthogonally adjacent, must pay upkeep
            var diagUnit = CreateUpkeepUnit("u-diag", new TileCoord(1, 1), upkeep: 1);
            board.Place(diagUnit.Position, diagUnit);

            // Far science unit at (4, 1) — NOT adjacent, cannot afford after diagUnit spends 1 power -> Drained
            var farUnit = CreateUpkeepUnit("u-far", new TileCoord(4, 1), upkeep: 1);
            board.Place(farUnit.Position, farUnit);

            var upkeepService = new ScienceUpkeepService();
            upkeepService.ResolveUpkeep(state);

            Assert.That(leftUnit.IsDrained, Is.False, "Adjacent left unit should be exempt and restored from Drained.");
            Assert.That(rightBuilding.IsDrained, Is.False, "Adjacent right building should be exempt.");
            Assert.That(diagUnit.IsDrained, Is.False, "Diagonal unit is not adjacent and spends the 1 available power.");
            Assert.That(farUnit.IsDrained, Is.True, "Far unit cannot afford upkeep and becomes Drained.");
            Assert.That(state.Player.Resources.Power, Is.EqualTo(0), "Only the 1 power for diagUnit should be spent.");
        }

        [Test]
        public void PowerSatellite_WhenSuppressedOrSealbound_DoesNotExemptUpkeep()
        {
            var upkeepService = new ScienceUpkeepService();

            // 1. Erasure disables exemption
            var erasedState = CreateBattleState(initialPower: 0);
            var erasedSat = CreatePowerSatellite("sat-erased", new TileCoord(2, 0));
            erasedSat.ApplyErasure();
            erasedState.PlayerBoard.Place(erasedSat.Position, erasedSat);
            var adjUnit1 = CreateUpkeepUnit("u-adj-1", new TileCoord(1, 0), upkeep: 1);
            erasedState.PlayerBoard.Place(adjUnit1.Position, adjUnit1);

            upkeepService.ResolveUpkeep(erasedState);
            Assert.That(adjUnit1.IsDrained, Is.True, "Erased PowerSatellite must not exempt adjacent upkeep.");

            // 2. Sealbound disables exemption
            var sealedState = CreateBattleState(initialPower: 0);
            var sealedSat = CreatePowerSatellite("sat-sealed", new TileCoord(2, 0));
            sealedSat.EnterSealbound(1);
            sealedState.PlayerBoard.Place(sealedSat.Position, sealedSat);
            var adjUnit2 = CreateUpkeepUnit("u-adj-2", new TileCoord(1, 0), upkeep: 1);
            sealedState.PlayerBoard.Place(adjUnit2.Position, adjUnit2);

            upkeepService.ResolveUpkeep(sealedState);
            Assert.That(adjUnit2.IsDrained, Is.True, "Sealbound PowerSatellite must not exempt adjacent upkeep.");
        }

        private static BattleState CreateBattleState(int initialPower)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.TurnStart);
            // Clear starting gold so gold cannot substitute for power in upkeep tests
            if (state.Player.Resources.Gold > 0)
            {
                state.Player.Resources.Spend(new ResourceSet(0, 0, 0, state.Player.Resources.Gold));
            }
            if (initialPower > 0)
            {
                state.Player.Resources.Add(new ResourceSet(0, 0, initialPower, 0));
            }
            return state;
        }

        private static BuildingState CreatePowerSatellite(string runtimeId, TileCoord coord)
        {
            return new BuildingState(
                runtimeId,
                PowerSatelliteRules.CardId,
                PlayerId.Player,
                coord,
                canAttack: false,
                attack: 0,
                maxHp: PowerSatelliteRules.BaseHealth,
                damageType: DamageType.None,
                physicalDefense: 0,
                magicDefense: 0,
                sciencePowerUpkeep: 0);
        }

        private static UnitState CreateUpkeepUnit(string runtimeId, TileCoord coord, int upkeep)
        {
            return new UnitState(
                runtimeId,
                "Tank",
                PlayerId.Player,
                coord,
                AttackType.Ranged,
                60,
                60,
                canMove: true,
                isScience: true,
                sciencePowerUpkeep: upkeep,
                damageType: DamageType.Physical,
                physicalDefense: 10,
                magicDefense: 0,
                races: new[] { UnitRace.Robot });
        }
    }
}
