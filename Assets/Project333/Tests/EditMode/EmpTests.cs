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
    public sealed class EmpTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/EMP.asset";

        [Test]
        public void Emp_MatchesConfirmedMetadataUpgradeTooltipAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == EmpRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("EMP"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.Cost.Power, Is.EqualTo(1));
            Assert.That(record.EffectId, Is.EqualTo(EmpRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(EmpRules.EffectDescription));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(EmpRules.CardId));
            Assert.That(Resources.Load<Texture2D>("Project333/CardArtwork/EMP"), Is.Not.Null);

            var definition = jsonDatabase.CreateProvider().GetRequired(EmpRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget((ScriptedSpellCardDefinition)definition), Is.False);

            var tooltips = OccupantSpecialEffectTooltipCatalog.Build(definition);
            Assert.That(tooltips.Select(t => t.Title), Is.EqualTo(new[] { "전력소모", "방전" }));
            Assert.That(tooltips[0].Description, Does.Contain("전력을 지불해야한다").And.Contain("'방전' 디버프"));
        }

        [Test]
        public void Emp_DrainsOnlyOpponentPowerUpkeepUnitsAndBuildings()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 0, 2, 0));
            state.Player.Hand.Add(EmpRules.CardId);

            // Enemy summons:
            // 1. Power-upkeep unit (A-111, upkeep 1) -> SHOULD be drained.
            var enemyRobot = new UnitState("enemy-a111", "A-111", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, true, 1, races: new[] { UnitRace.Robot });
            // 2. Power-upkeep building (RobotFactory, upkeep 2) -> SHOULD be drained.
            var enemyFactory = new BuildingState("enemy-factory", "RobotFactory", PlayerId.AI, new TileCoord(1, 0),
                false, 0, 30, sciencePowerUpkeep: 2);
            // 3. Non-upkeep science building (PowerPlant, upkeep 0) -> should NOT be drained.
            var enemyPlant = new BuildingState("enemy-plant", "PowerPlant", PlayerId.AI, new TileCoord(2, 0),
                false, 0, 20, sciencePowerUpkeep: 0);
            // 4. Non-upkeep unit (Goblin, upkeep 0) -> should NOT be drained.
            var enemyGoblin = new UnitState("enemy-goblin", "Goblin", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Melee, 20, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            // 5. Erased or Sealbound power-upkeep unit -> should NOT be drained.
            var enemySealed = new UnitState("enemy-sealed", "A-111", PlayerId.AI, new TileCoord(4, 0),
                AttackType.Melee, 10, 20, true, true, 1, races: new[] { UnitRace.Robot });
            enemySealed.RestoreSuppressionStates(false, false, true, 2, false);
            var enemyErased = new UnitState("enemy-erased", "A-111", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Melee, 10, 20, true, true, 1, races: new[] { UnitRace.Robot });
            enemyErased.ApplyErasure();

            // Own power-upkeep unit -> should NOT be drained.
            var allyRobot = new UnitState("ally-a111", "A-111", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, true, 1, races: new[] { UnitRace.Robot });

            state.AIBoard.Place(enemyRobot.Position, enemyRobot);
            state.AIBoard.Place(enemyFactory.Position, enemyFactory);
            state.AIBoard.Place(enemyPlant.Position, enemyPlant);
            state.AIBoard.Place(enemyGoblin.Position, enemyGoblin);
            state.AIBoard.Place(enemySealed.Position, enemySealed);
            state.AIBoard.Place(enemyErased.Position, enemyErased);
            state.PlayerBoard.Place(allyRobot.Position, allyRobot);

            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, EmpRules.CardId);

            Assert.That(enemyRobot.IsDrained, Is.True);
            Assert.That(enemyFactory.IsDrained, Is.True);
            Assert.That(enemyPlant.IsDrained, Is.False);
            Assert.That(enemyGoblin.IsDrained, Is.False);
            Assert.That(enemySealed.IsDrained, Is.False);
            Assert.That(enemyErased.IsDrained, Is.False);
            Assert.That(state.AI.Master.IsDrained, Is.False);
            Assert.That(allyRobot.IsDrained, Is.False);
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
