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
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class StalactiteMilkTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/StalactiteMilk.asset";

        [Test]
        public void StalactiteMilk_MatchesConfirmedMetadataUpgradeAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == StalactiteMilkRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("영약:공청석유"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.Cost.Qi, Is.EqualTo(5));
            Assert.That(record.EffectId, Is.EqualTo(StalactiteMilkRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(StalactiteMilkRules.EffectDescription));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(StalactiteMilkRules.CardId));
            Assert.That(Resources.Load<Texture2D>("Project333/CardArtwork/StalactiteMilk"), Is.Not.Null);

            var definition = jsonDatabase.CreateProvider().GetRequired(StalactiteMilkRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget((ScriptedSpellCardDefinition)definition), Is.True);
        }

        [Test]
        public void StalactiteMilk_FullyHealsAndClearsAllStatusDebuffsOnOwnOrEnemyUnit()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(StalactiteMilkRules.CardId);
            state.Player.Hand.Add(StalactiteMilkRules.CardId);

            var ally = new UnitState(
                "ally-unit", "ShaolinAbbot", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 50, true, false, 0, hasEndure: true, races: new[] { UnitRace.Human });
            ally.CurrentHp = 12;
            ally.ApplyErasure();
            ally.ApplyStun(2);
            ally.ApplyFreeze(2);
            ally.ApplyHuanShu();
            ally.RestoreFallout(1, 0);
            state.PlayerBoard.Place(ally.Position, ally);
            var cheonra = new PersistentEffectState(
                "CheonraJimang", PlayerId.AI, "cheonra_jimang", 1, "next_turn",
                new ResourceSet(), ownerTurnStartsRemaining: 1,
                targetRuntimeId: ally.RuntimeId, targetRow: ally.Position.Row);
            state.PersistentEffects.Add(cheonra);

            var spellService = new SpellService(provider);
            spellService.CastScriptedSpell(state, PlayerId.Player, StalactiteMilkRules.CardId, PlayerId.Player, ally.Position);

            Assert.That(ally.CurrentHp, Is.EqualTo(50));
            Assert.That(ally.IsStunned, Is.False);
            Assert.That(ally.IsFrozen, Is.False);
            Assert.That(ally.IsUnderHuanShu, Is.False);
            Assert.That(ally.FalloutStacks, Is.EqualTo(0));
            Assert.That(ally.IsErasure, Is.False);
            Assert.That(cheonra.IsExpired, Is.True);
            Assert.That(state.ValuePopupEvents.Any(e => e.IsHealing && e.Amount == 38), Is.True);

            // Can also target an enemy non-hiding unit and clear Drained + Stun.
            var enemy = new UnitState(
                "enemy-unit", "A-111", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 20, 20, true, true, 1, races: new[] { UnitRace.Robot });
            enemy.CurrentHp = 5;
            enemy.IsDrained = true;
            enemy.ApplyStun(2);
            state.AIBoard.Place(enemy.Position, enemy);

            spellService.CastScriptedSpell(state, PlayerId.Player, StalactiteMilkRules.CardId, PlayerId.AI, enemy.Position);

            Assert.That(enemy.CurrentHp, Is.EqualTo(20));
            Assert.That(enemy.IsDrained, Is.False);
            Assert.That(enemy.IsStunned, Is.False);
        }

        [Test]
        public void StalactiteMilk_RejectsMasterBuildingSealboundAndEnemyHiding()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(StalactiteMilkRules.CardId);

            var building = new BuildingState("ally-plant", "PowerPlant", PlayerId.Player, new TileCoord(0, 0), false, 0, 20);
            var sealedUnit = new UnitState("ally-sealed", "Goblin", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 20, 20, true, false, 0);
            sealedUnit.RestoreSuppressionStates(false, false, true, 2, false);
            var enemyHiding = new UnitState("enemy-assassin", "Assassin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 40, 10, true, false, 0, hasHiding: true);
            var ownHiding = new UnitState("ally-assassin", "Assassin", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 40, 10, true, false, 0, hasHiding: true);

            state.PlayerBoard.Place(building.Position, building);
            state.PlayerBoard.Place(sealedUnit.Position, sealedUnit);
            state.PlayerBoard.Place(ownHiding.Position, ownHiding);
            state.AIBoard.Place(enemyHiding.Position, enemyHiding);

            var spellService = new SpellService(provider);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, state.Player.Master.Position), Is.False);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, state.AI.Master.Position), Is.False);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, building.Position), Is.False);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, sealedUnit.Position), Is.False);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyHiding.Position), Is.False);
            Assert.That(StalactiteMilkRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, ownHiding.Position), Is.True);

            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, StalactiteMilkRules.CardId, PlayerId.Player, state.Player.Master.Position));
            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(state, PlayerId.Player, StalactiteMilkRules.CardId, PlayerId.Player, building.Position));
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
