using System;
using System.Collections.Generic;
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
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class BioEnhancerTests
    {
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/BioEnhancer.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_NativeAsset_AndUpgradeSchedule_MatchConfirmedSpec()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(card => card.Id == BioEnhancerRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(BioEnhancerRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(BioEnhancerRules.PowerCost));
            Assert.That(record.Cost.Mana, Is.EqualTo(0));
            Assert.That(record.Cost.Qi, Is.EqualTo(0));
            Assert.That(record.Cost.Gold, Is.EqualTo(0));
            Assert.That(record.EffectId, Is.EqualTo(BioEnhancerRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(BioEnhancerRules.EffectDescription));
            Assert.That(record.EffectAmount, Is.EqualTo(BioEnhancerRules.BaseEffectAmount));
            Assert.That(record.Damage, Is.EqualTo(0));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));

            var definition = database.CreateProvider().GetRequired(BioEnhancerRules.CardId) as ScriptedSpellCardDefinition;
            Assert.That(definition, Is.Not.Null);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(definition), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.False);

            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var expectedBonus = 10 + level * (level + 1) / 2; // User 2026-12-11: +1/+2/+3 per level, summed.
                Assert.That(BioEnhancerRules.GetAttackBonus(definition.EffectAmount, level), Is.EqualTo(expectedBonus));
                Assert.That(CardStatDisplay.TryCreate(definition, level, out var stats), Is.True);
                Assert.That(stats.Attack, Is.EqualTo(expectedBonus));
                Assert.That(stats.HasHp, Is.False);
                Assert.That(CardStatDisplay.GetEffectText(definition, record.EffectText, level),
                    Is.EqualTo($"선택한 유닛(마스터 제외)의 공격력을 {expectedBonus} 증가시킨다."));
            }

            var upgradeTable = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(upgradeTable.IsUpgradeable, Is.True);
            Assert.That(upgradeTable.EffectLabel, Is.EqualTo("공격력 증가량"));
            Assert.That(upgradeTable.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));
            Assert.That(upgradeTable.Rows.All(r => r.EffectIncrease == r.Level && r.AttackIncrease == 0 && r.HpIncrease == 0), Is.True, "User 2026-12-11: Lv.N adds N.");

            var artwork = Resources.Load<Sprite>("Project333/CardArtwork/BioEnhancer");
            Assert.That(artwork, Is.Not.Null);

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = asset.ToDefinition() as ScriptedSpellCardDefinition;
            Assert.That(native, Is.Not.Null);
            Assert.That(native.CardId, Is.EqualTo(BioEnhancerRules.CardId));
            Assert.That(native.DisplayName, Is.EqualTo(BioEnhancerRules.DisplayName));
            Assert.That(native.Cost.Power, Is.EqualTo(BioEnhancerRules.PowerCost));
            Assert.That(native.EffectId, Is.EqualTo(BioEnhancerRules.EffectId));
            Assert.That(native.EffectAmount, Is.EqualTo(BioEnhancerRules.BaseEffectAmount));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(card => card == asset), Is.True);
        }

        [Test]
        public void CastBioEnhancer_GrantsStackableAttackBuffToOwnAndEnemyUnits_WithUpgradeAndTooltip_AndClearsOnErasure()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath)).CreateProvider();
            var state = CreateMainPhaseBattle();
            state.Player.Resources.Add(new ResourceSet(mana: 0, qi: 0, power: 9, gold: 0));
            var h1 = state.Player.Hand.Add(BioEnhancerRules.CardId);
            var h2 = state.Player.Hand.Add(BioEnhancerRules.CardId);
            var h3 = state.Player.Hand.Add(BioEnhancerRules.CardId);

            var allyUnit = new UnitState("ally-unit", "A-111", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 13, 13, true, true, 1, races: new[] { UnitRace.Robot });
            var enemyUnit = new UnitState("enemy-unit", "Goblin", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 20, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state.PlayerBoard.Place(allyUnit.Position, allyUnit);
            state.AIBoard.Place(enemyUnit.Position, enemyUnit);

            var spellService = new SpellService(provider, new FixedUpgradeLevelProvider(2)); // Lv.2 -> +13 (10 + 1 + 2)
            spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                PlayerId.Player, allyUnit.Position, h1.RuntimeId);
            Assert.That(allyUnit.Attack, Is.EqualTo(26));

            // Stack a second cast on the same allied unit.
            spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                PlayerId.Player, allyUnit.Position, h2.RuntimeId);
            Assert.That(allyUnit.Attack, Is.EqualTo(39));

            var attached = OccupantStatusTooltipCatalog.BuildAttached(null, allyUnit, state);
            Assert.That(attached.Select(e => e.Title), Does.Contain("생체 강화제: 공격력 +26"));

            // Also legal on an enemy non-hidden unit.
            spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                PlayerId.AI, enemyUnit.Position, h3.RuntimeId);
            Assert.That(enemyUnit.Attack, Is.EqualTo(33));

            // Erasure removes the combat stat buff.
            allyUnit.ApplyErasure();
            Assert.That(allyUnit.Attack, Is.EqualTo(13));
        }

        [Test]
        public void CastBioEnhancer_RejectsMasterBuildingSealboundEnemyHidingAndEmptyTiles()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath)).CreateProvider();
            var state = CreateMainPhaseBattle();
            state.Player.Resources.Add(new ResourceSet(mana: 0, qi: 0, power: 10, gold: 0));
            var handCard = state.Player.Hand.Add(BioEnhancerRules.CardId);

            var building = new BuildingState("b1", "PowerPlant", PlayerId.Player, new TileCoord(0, 0),
                false, 0, 30, damageType: DamageType.None);
            var sealedUnit = new UnitState("s1", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 20, 20, true, false, 0);
            sealedUnit.EnterSealbound(2);
            var enemyHidden = new UnitState("h1", "Assassin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 40, 10, true, false, 0, hasHiding: true);
            state.PlayerBoard.Place(building.Position, building);
            state.PlayerBoard.Place(sealedUnit.Position, sealedUnit);
            state.AIBoard.Place(enemyHidden.Position, enemyHidden);

            var spellService = new SpellService(provider);

            // Empty tile
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.Player, new TileCoord(4, 0), handCard.RuntimeId));
            // Own Master
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.Player, state.Player.Master.Position, handCard.RuntimeId));
            // Enemy Master
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.AI, state.AI.Master.Position, handCard.RuntimeId));
            // Building
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.Player, building.Position, handCard.RuntimeId));
            // Sealed unit
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.Player, sealedUnit.Position, handCard.RuntimeId));
            // Hidden enemy unit
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, BioEnhancerRules.CardId,
                    PlayerId.AI, enemyHidden.Position, handCard.RuntimeId));

            Assert.That(state.Player.Hand.Contains(BioEnhancerRules.CardId, handCard.RuntimeId), Is.True);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(10));
        }

        private static BattleState CreateMainPhaseBattle()
        {
            var deck = new List<string>();
            for (var i = 0; i < 20; i++)
            {
                deck.Add($"Card-{i}");
            }

            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }

        private sealed class FixedUpgradeLevelProvider : ICardUpgradeLevelProvider
        {
            private readonly int _level;
            public FixedUpgradeLevelProvider(int level) => _level = level;
            public int GetUpgradeLevel(PlayerId ownerId, string cardId) => _level;
        }
    }
}
