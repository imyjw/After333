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
    public sealed class LifeInjectorTests
    {
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/LifeInjector.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_NativeAsset_AndUpgradeSchedule_MatchConfirmedSpec()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(card => card.Id == LifeInjectorRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(LifeInjectorRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(LifeInjectorRules.PowerCost));
            Assert.That(record.Cost.Mana, Is.EqualTo(0));
            Assert.That(record.Cost.Qi, Is.EqualTo(0));
            Assert.That(record.Cost.Gold, Is.EqualTo(0));
            Assert.That(record.EffectId, Is.EqualTo(LifeInjectorRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(LifeInjectorRules.EffectDescription));
            Assert.That(record.EffectAmount, Is.EqualTo(LifeInjectorRules.BaseEffectAmount));
            Assert.That(record.Damage, Is.EqualTo(0));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));

            var definition = database.CreateProvider().GetRequired(LifeInjectorRules.CardId) as ScriptedSpellCardDefinition;
            Assert.That(definition, Is.Not.Null);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(definition), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.False);

            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var expectedBonus = 10 + level * (level + 1) / 2; // User 2026-12-11: +1/+2/+3 per level, summed.
                Assert.That(LifeInjectorRules.GetHealthBonus(definition.EffectAmount, level), Is.EqualTo(expectedBonus));
                Assert.That(CardStatDisplay.TryCreate(definition, level, out var stats), Is.True);
                Assert.That(stats.Attack, Is.EqualTo(expectedBonus));
                Assert.That(stats.HasHp, Is.False);
                Assert.That(CardStatDisplay.GetEffectText(definition, record.EffectText, level),
                    Is.EqualTo($"선택한 유닛의 최대 체력을 {expectedBonus} 증가시킨다."));
            }

            var upgradeTable = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(upgradeTable.IsUpgradeable, Is.True);
            Assert.That(upgradeTable.EffectLabel, Is.EqualTo("최대 체력 증가량"));
            Assert.That(upgradeTable.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));
            Assert.That(upgradeTable.Rows.All(r => r.EffectIncrease == r.Level && r.AttackIncrease == 0 && r.HpIncrease == 0), Is.True, "User 2026-12-11: Lv.N adds N.");

            var artwork = Resources.Load<Sprite>("Project333/CardArtwork/LifeInjector");
            Assert.That(artwork, Is.Not.Null);

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = asset.ToDefinition() as ScriptedSpellCardDefinition;
            Assert.That(native, Is.Not.Null);
            Assert.That(native.CardId, Is.EqualTo(LifeInjectorRules.CardId));
            Assert.That(native.DisplayName, Is.EqualTo(LifeInjectorRules.DisplayName));
            Assert.That(native.Cost.Power, Is.EqualTo(LifeInjectorRules.PowerCost));
            Assert.That(native.EffectId, Is.EqualTo(LifeInjectorRules.EffectId));
            Assert.That(native.EffectAmount, Is.EqualTo(LifeInjectorRules.BaseEffectAmount));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(card => card == asset), Is.True);
        }

        [Test]
        public void CastLifeInjector_IncreasesMaxHpAndCurrentHp_OnDamagedMasterAndUnits_WithStackingAndUpgrade()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath)).CreateProvider();
            var state = CreateMainPhaseBattle();
            state.Player.Resources.Add(new ResourceSet(mana: 0, qi: 0, power: 12, gold: 0));
            var h1 = state.Player.Hand.Add(LifeInjectorRules.CardId);
            var h2 = state.Player.Hand.Add(LifeInjectorRules.CardId);
            var h3 = state.Player.Hand.Add(LifeInjectorRules.CardId);
            var h4 = state.Player.Hand.Add(LifeInjectorRules.CardId);

            // User example: Master at 280/333 -> Lv.0 LifeInjector (+10) -> 290/343.
            state.Player.Master.CurrentHp = 280;
            Assert.That(state.Player.Master.CurrentHp, Is.EqualTo(280));
            Assert.That(state.Player.Master.MaxHp, Is.EqualTo(333));

            var baseSpellService = new SpellService(provider, new FixedUpgradeLevelProvider(0));
            baseSpellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                PlayerId.Player, state.Player.Master.Position, h1.RuntimeId);
            Assert.That(state.Player.Master.CurrentHp, Is.EqualTo(290));
            Assert.That(state.Player.Master.MaxHp, Is.EqualTo(343));

            var masterTooltips = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state);
            Assert.That(masterTooltips.Select(e => e.Title), Does.Contain("라이프 인젝터: 체력 +10"));

            var allyUnit = new UnitState("ally-unit", "A-111", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 13, 20, true, true, 1, races: new[] { UnitRace.Robot });
            allyUnit.CurrentHp = 13; // 13/20
            var enemyUnit = new UnitState("enemy-unit", "Goblin", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 20, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state.PlayerBoard.Place(allyUnit.Position, allyUnit);
            state.AIBoard.Place(enemyUnit.Position, enemyUnit);

            var upgradedSpellService = new SpellService(provider, new FixedUpgradeLevelProvider(2)); // Lv.2 -> +13 (10 + 1 + 2)
            upgradedSpellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                PlayerId.Player, allyUnit.Position, h2.RuntimeId);
            Assert.That(allyUnit.CurrentHp, Is.EqualTo(26));
            Assert.That(allyUnit.MaxHp, Is.EqualTo(33));

            // Stack a second Lv.2 cast on the same allied unit.
            upgradedSpellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                PlayerId.Player, allyUnit.Position, h3.RuntimeId);
            Assert.That(allyUnit.CurrentHp, Is.EqualTo(39));
            Assert.That(allyUnit.MaxHp, Is.EqualTo(46));

            var attached = OccupantStatusTooltipCatalog.BuildAttached(null, allyUnit, state);
            Assert.That(attached.Select(e => e.Title), Does.Contain("라이프 인젝터: 체력 +26"));

            // Also legal on an enemy unit (or enemy Master).
            upgradedSpellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                PlayerId.AI, enemyUnit.Position, h4.RuntimeId);
            Assert.That(enemyUnit.CurrentHp, Is.EqualTo(33));
            Assert.That(enemyUnit.MaxHp, Is.EqualTo(33));

            // Erasure restores MaxHp to OriginalMaxHp and clamps CurrentHp.
            allyUnit.ApplyErasure();
            Assert.That(allyUnit.MaxHp, Is.EqualTo(20));
            Assert.That(allyUnit.CurrentHp, Is.EqualTo(20));
        }

        [Test]
        public void CastLifeInjector_RejectsBuildingSealboundEnemyHidingAndEmptyTiles()
        {
            var jsonPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(jsonPath)).CreateProvider();
            var state = CreateMainPhaseBattle();
            state.Player.Resources.Add(new ResourceSet(mana: 0, qi: 0, power: 10, gold: 0));
            var handCard = state.Player.Hand.Add(LifeInjectorRules.CardId);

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
                spellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                    PlayerId.Player, new TileCoord(4, 0), handCard.RuntimeId));
            // Building
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                    PlayerId.Player, building.Position, handCard.RuntimeId));
            // Sealed unit
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                    PlayerId.Player, sealedUnit.Position, handCard.RuntimeId));
            // Hidden enemy unit
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, LifeInjectorRules.CardId,
                    PlayerId.AI, enemyHidden.Position, handCard.RuntimeId));

            Assert.That(state.Player.Hand.Contains(LifeInjectorRules.CardId, handCard.RuntimeId), Is.True);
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
