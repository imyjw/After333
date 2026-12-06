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
using UnityEditor;

namespace Project333.Tests.EditMode
{
    public sealed class FormlessPoisionTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/FormlessPoision.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void FormlessPoision_MatchesConfirmedMetadataCatalogAndUpgradeRules()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == FormlessPoisionRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("무형지독"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.Cost.Qi, Is.EqualTo(7));
            Assert.That(record.Cost.Mana, Is.EqualTo(0));
            Assert.That(record.Cost.Power, Is.EqualTo(0));
            Assert.That(record.Cost.Gold, Is.EqualTo(0));
            Assert.That(record.EffectId, Is.EqualTo(FormlessPoisionRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo("선택한 유닛(마스터 제외)을 파괴한다."));
            Assert.That(record.Damage, Is.EqualTo(0));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));

            var definition = database.CreateProvider().GetRequired(FormlessPoisionRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.False);

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(FormlessPoisionRules.CardId));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == FormlessPoisionRules.CardId), Is.EqualTo(1));
        }

        [Test]
        public void FormlessPoision_ImmediatelyDestroysSelectedEnemyOrAllyUnit_AndRejectsMasterBuildingAndHidingEnemy()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateMainPhaseBattle();
            state.Player.Resources.Add(new ResourceSet(0, 20, 0, 0));

            var enemyCoord = new TileCoord(1, 0);
            var allyCoord = new TileCoord(1, 0);
            var hidingCoord = new TileCoord(2, 0);
            var buildingCoord = new TileCoord(3, 1);

            var enemyTank = new UnitState(
                "enemy-tank", "Tank", PlayerId.AI, enemyCoord,
                AttackType.Ranged, 80, 80, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                hasEndure: true, damageType: DamageType.Physical, physicalDefense: 10);
            var allyUnit = new UnitState(
                "ally-unit", "Goblin", PlayerId.Player, allyCoord,
                AttackType.Melee, 20, 20, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var hidingEnemy = new UnitState(
                "enemy-hiding", "Assassin", PlayerId.AI, hidingCoord,
                AttackType.Melee, 25, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasHiding: true);
            var enemyBuilding = new BuildingState(
                "enemy-bldg", "ManaPond", PlayerId.AI, buildingCoord,
                canAttack: false, attack: 0, maxHp: 30, damageType: DamageType.None);

            state.AIBoard.Place(enemyCoord, enemyTank);
            state.PlayerBoard.Place(allyCoord, allyUnit);
            state.AIBoard.Place(hidingCoord, hidingEnemy);
            state.AIBoard.Place(buildingCoord, enemyBuilding);

            var spellService = new SpellService(provider);

            // Legal targets: enemy unit and ally unit.
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyCoord), Is.True);
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, allyCoord), Is.True);

            // Illegal targets: Masters, Buildings, hiding enemy units.
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, new TileCoord(2, 1)), Is.False);
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, new TileCoord(2, 1)), Is.False);
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, buildingCoord), Is.False);
            Assert.That(FormlessPoisionRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, hidingCoord), Is.False);

            // Cast on enemy unit (even with Endure and armor): immediately destroyed, costs Qi 7.
            state.Player.Hand.Add(FormlessPoisionRules.CardId);
            var qiBefore = state.Player.Resources.Qi;
            spellService.CastScriptedSpell(state, PlayerId.Player, FormlessPoisionRules.CardId, PlayerId.AI, enemyCoord);
            Assert.That(state.AIBoard.GetOccupant(enemyCoord), Is.Null);
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(qiBefore - 7));

            // Cast on ally unit: immediately destroyed.
            state.Player.Hand.Add(FormlessPoisionRules.CardId);
            spellService.CastScriptedSpell(state, PlayerId.Player, FormlessPoisionRules.CardId, PlayerId.Player, allyCoord);
            Assert.That(state.PlayerBoard.GetOccupant(allyCoord), Is.Null);

            // Cast on Master must throw.
            state.Player.Hand.Add(FormlessPoisionRules.CardId);
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, FormlessPoisionRules.CardId, PlayerId.AI, new TileCoord(2, 1)));
        }

        private static BattleState CreateMainPhaseBattle()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(2, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
