using System;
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

namespace Project333.Tests.EditMode
{
    public sealed class MurimGrandStrategistTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/MurimGrandStrategist.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Unit/MurimGrandStrategist/MurimGrandStrategist.controller";

        private static UnitState CreateStrategist(string runtimeId, TileCoord pos, PlayerId owner = PlayerId.Player)
        {
            return new UnitState(
                runtimeId,
                MurimGrandStrategistRules.CardId,
                owner,
                pos,
                AttackType.Melee,
                MurimGrandStrategistRules.BaseAttack,
                MurimGrandStrategistRules.BaseHealth,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                turnStartResourceGain: new ResourceSet(),
                maxAttacksPerTurn: 1,
                damageType: DamageType.Physical,
                races: new[] { UnitRace.Human });
        }

        private static UnitState CreateAllyUnit(string runtimeId, string cardId, TileCoord pos, int attack, int hp, PlayerId owner = PlayerId.Player, params UnitRace[] races)
        {
            return new UnitState(
                runtimeId,
                cardId,
                owner,
                pos,
                AttackType.Melee,
                attack,
                hp,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                turnStartResourceGain: new ResourceSet(),
                maxAttacksPerTurn: 1,
                damageType: DamageType.Physical,
                races: races);
        }

        [Test]
        public void CanonicalDefinition_Catalog_UnitAssets_AndUpgrades_MatchUserSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(c => c.Id == MurimGrandStrategistRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("무림맹 총군사"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.Cost.Qi, Is.EqualTo(8), "2026-11-30: 기 7 → 8");
            Assert.That(record.Cost.Mana, Is.Zero);
            Assert.That(record.Cost.Power, Is.Zero);
            Assert.That(record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(3));
            Assert.That(record.Health, Is.EqualTo(20));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.Zero);
            Assert.That(record.MagicDefense, Is.Zero);
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Human }));
            Assert.That(record.EffectText, Is.EqualTo("내 유닛들(마스터 포함)의 공격력+20"));

            var definition = database.CreateProvider().GetRequired(MurimGrandStrategistRules.CardId) as UnitCardDefinition;
            Assert.That(definition, Is.Not.Null);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(MurimGrandStrategistRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(3));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));

            var cardAsset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(MurimGrandStrategistRules.CardId));
            Assert.That(cardAsset.DisplayName, Is.EqualTo("무림맹 총군사"));
            Assert.That(cardAsset.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(cardAsset.BoardSprite, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(cardAsset.BoardAnimatorController), Is.EqualTo(ControllerPath));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == MurimGrandStrategistRules.CardId), Is.True);
        }

        [Test]
        public void Aura_BuffsAllFriendlyUnitsSelfAndMaster_StacksAcrossMultipleSources_AndExcludesBuildingsAndEnemies()
        {
            var playerBoard = new BoardState();
            var aiBoard = new BoardState();

            var master = new MasterState("master_p", PlayerId.Player, new TileCoord(2, 1), 3, 333);
            var building = new BuildingState("pond_1", "ManaPond", PlayerId.Player, new TileCoord(0, 1), false, 0, 20, new ResourceSet());
            var goblin = CreateAllyUnit("gob_1", "Goblin", new TileCoord(1, 0), 10, 10, PlayerId.Player, UnitRace.Goblin);
            var enemyGoblin = CreateAllyUnit("gob_ai", "Goblin", new TileCoord(1, 0), 10, 10, PlayerId.AI, UnitRace.Goblin);
            var strategist1 = CreateStrategist("mgs_1", new TileCoord(0, 0), PlayerId.Player);
            var strategist2 = CreateStrategist("mgs_2", new TileCoord(3, 0), PlayerId.Player);

            playerBoard.Place(new TileCoord(2, 1), master);
            playerBoard.Place(new TileCoord(0, 1), building);
            playerBoard.Place(new TileCoord(1, 0), goblin);
            aiBoard.Place(new TileCoord(1, 0), enemyGoblin);

            // Summon first MurimGrandStrategist -> +20 to all friendly units (including self)
            playerBoard.Place(new TileCoord(0, 0), strategist1);
            Assert.That(goblin.Attack, Is.EqualTo(30));
            Assert.That(strategist1.Attack, Is.EqualTo(23));
            // User decision 2026-11-30: the own master also receives the aura.
            Assert.That(master.Attack, Is.EqualTo(23), "The own master receives the aura.");
            Assert.That(building.Attack, Is.EqualTo(0), "Building must not receive unit attack aura.");
            Assert.That(enemyGoblin.Attack, Is.EqualTo(10), "Enemy unit must not receive friendly aura.");

            // Unit summoned later also immediately receives the live aura
            var lateUnit = CreateAllyUnit("orc_1", "OrcWarrior", new TileCoord(2, 0), 20, 30, PlayerId.Player, UnitRace.Orc);
            playerBoard.Place(new TileCoord(2, 0), lateUnit);
            Assert.That(lateUnit.Attack, Is.EqualTo(40));

            // Summon second MurimGrandStrategist -> stacks to +40!
            playerBoard.Place(new TileCoord(3, 0), strategist2);
            Assert.That(goblin.Attack, Is.EqualTo(50));
            Assert.That(lateUnit.Attack, Is.EqualTo(60));
            Assert.That(strategist1.Attack, Is.EqualTo(43));
            Assert.That(strategist2.Attack, Is.EqualTo(43));
            Assert.That(master.Attack, Is.EqualTo(43), "The master's aura stacks per source too.");

            var tooltips = OccupantStatusTooltipCatalog.BuildAttached(null, goblin, null);
            Assert.That(tooltips.Any(t => t.Title == "무림맹 총군사 ×2: 공격력 +40"), Is.True,
                "Stacked MurimGrandStrategist buff should display combined stack count in tooltip.");

            // Removing one strategist removes only its +20 contribution
            playerBoard.Remove(new TileCoord(3, 0));
            Assert.That(goblin.Attack, Is.EqualTo(30));
            Assert.That(lateUnit.Attack, Is.EqualTo(40));
            Assert.That(strategist1.Attack, Is.EqualTo(23));
            Assert.That(strategist2.Attack, Is.EqualTo(3));
            Assert.That(master.Attack, Is.EqualTo(23));

            // Suppressing the remaining strategist (Erasure) removes its aura too
            strategist1.ApplyErasure();
            Assert.That(goblin.Attack, Is.EqualTo(10));
            Assert.That(lateUnit.Attack, Is.EqualTo(20));
            Assert.That(strategist1.Attack, Is.EqualTo(3));
            Assert.That(master.Attack, Is.EqualTo(3), "Suppressing the last source removes the master's bonus.");
        }

        // 2026-11-30: the master's aura bonus must also reach the online client through the state view.
        [Test]
        public void Aura_OnMasterSurvivesOnlineStateViewProjection()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            var strategist = CreateStrategist("mgs_online", new TileCoord(0, 0), PlayerId.Player);
            state.PlayerBoard.Place(strategist.Position, strategist);
            Assert.That(state.Player.Master.Attack, Is.EqualTo(23));

            var view = new Project333.Runtime.Application.Online.BattleStateViewFactory().CreateForPlayer(state, "mgs-match", PlayerId.Player);
            var projected = Project333.Runtime.Application.Online.BattleStateViewProjector.CreateLocalPerspectiveState(view);
            Assert.That(projected.Player.Master.Attack, Is.EqualTo(23));
            Assert.That(projected.AI.Master.Attack, Is.EqualTo(3), "The enemy master gets nothing.");
        }

        [Test]
        public void Aura_RecipientErasureRemovesExistingLiveAuraWithoutReapplyingFromSameSource()
        {
            var board = new BoardState();
            var strategist = CreateStrategist("mgs_1", new TileCoord(0, 0), PlayerId.Player);
            var ally = CreateAllyUnit("gob_1", "Goblin", new TileCoord(1, 0), 10, 10, PlayerId.Player, UnitRace.Goblin);
            board.Place(new TileCoord(0, 0), strategist);
            board.Place(new TileCoord(1, 0), ally);
            Assert.That(ally.Attack, Is.EqualTo(30));

            ally.ApplyErasure();
            Assert.That(ally.Attack, Is.EqualTo(10));
            Assert.That(strategist.Attack, Is.EqualTo(23));
        }
    }
}
