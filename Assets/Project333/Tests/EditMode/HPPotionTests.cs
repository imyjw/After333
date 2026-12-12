using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class HPPotionTests
    {
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/HPPotion.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_NativeAsset_AndUpgradeSchedule_MatchConfirmedSpec()
        {
            var database = Database();
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(card => card.Id == HPPotionRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(HPPotionRules.DisplayName));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.Cost.Mana, Is.EqualTo(HPPotionRules.ManaCost));
            Assert.That(record.EffectAmount, Is.EqualTo(HPPotionRules.BaseEffectAmount));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);

            var definition = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(HPPotionRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.False);
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                Assert.That(HPPotionRules.GetHealAmount(definition.EffectAmount, level), Is.EqualTo(20 + level * (level + 1) / 2));
            Assert.That(CardStatDisplay.TryCreate(definition, 2, out var stats), Is.True);
            Assert.That(stats.Attack, Is.EqualTo(23));
            var table = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(table.IsUpgradeable, Is.True);
            Assert.That(table.EffectLabel, Is.EqualTo("체력 회복량"));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.CardId, Is.EqualTo(HPPotionRules.CardId));
            Assert.That(native.EffectId, Is.EqualTo(HPPotionRules.EffectId));
            Assert.That(native.EffectAmount, Is.EqualTo(HPPotionRules.BaseEffectAmount));
            Assert.That(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath).Cards.Any(card => card == asset), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/HPPotion"), Is.Not.Null);
        }

        [TestCase(PlayerId.Player, false)]
        [TestCase(PlayerId.Player, true)]
        [TestCase(PlayerId.AI, false)]
        [TestCase(PlayerId.AI, true)]
        public void Cast_HealsOwnOrEnemyUnitAndMasterByUpgradedAmountCappedAtMaxHp(PlayerId targetOwner, bool master)
        {
            var state = Battle();
            state.Player.Resources.Add(new ResourceSet(6, 0, 0, 0));
            var first = state.Player.Hand.Add(HPPotionRules.CardId);
            var second = state.Player.Hand.Add(HPPotionRules.CardId);
            OccupantState target = master ? state.GetPlayer(targetOwner).Master : Unit(state, targetOwner, new TileCoord(0, 0));
            target.CurrentHp = target.MaxHp - 30;
            var service = Service(2); // Lv.2 -> 23 (20 + 1 + 2)

            service.CastScriptedSpell(state, PlayerId.Player, HPPotionRules.CardId, targetOwner, target.Position, first.RuntimeId);
            Assert.That(target.CurrentHp, Is.EqualTo(target.MaxHp - 7));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(3));

            service.CastScriptedSpell(state, PlayerId.Player, HPPotionRules.CardId, targetOwner, target.Position, second.RuntimeId);
            Assert.That(target.CurrentHp, Is.EqualTo(target.MaxHp), "Healing never exceeds Max HP.");
        }

        [Test]
        public void RejectsBuildingsSealboundEnemyHidingAndEmptyTilesWithoutConsumingTheCard()
        {
            var state = Battle();
            state.Player.Resources.Add(new ResourceSet(5, 0, 0, 0));
            var card = state.Player.Hand.Add(HPPotionRules.CardId);
            var building = new BuildingState("bld", "ManaPond", PlayerId.Player, new TileCoord(0, 0), false, 0, 30);
            state.PlayerBoard.Place(building.Position, building);
            var sealbound = Unit(state, PlayerId.AI, new TileCoord(1, 0));
            sealbound.EnterSealbound(2);
            var hiding = new UnitState("hiding", "hiding", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 10, 100, true, false, 0, hasHiding: true);
            state.AIBoard.Place(hiding.Position, hiding);
            var service = Service(0);

            foreach (var (owner, coord) in new[] { (PlayerId.Player, building.Position), (PlayerId.AI, sealbound.Position),
                         (PlayerId.AI, hiding.Position), (PlayerId.AI, new TileCoord(4, 0)) })
            {
                Assert.That(HPPotionRules.IsLegalTarget(state, PlayerId.Player, owner, coord), Is.False, coord.ToString());
                Assert.Throws<InvalidOperationException>(() =>
                    service.CastScriptedSpell(state, PlayerId.Player, HPPotionRules.CardId, owner, coord, card.RuntimeId));
            }

            Assert.That(state.Player.Hand.Contains(HPPotionRules.CardId, card.RuntimeId), Is.True);
            Assert.That(HPPotionRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, hiding.Position), Is.True,
                "The owner may target its own hidden unit.");
        }

        [Test]
        public void Ai_ProposesOnlyOwnDamagedTargets()
        {
            var state = Battle();
            var full = Unit(state, PlayerId.AI, new TileCoord(0, 0));
            var damaged = Unit(state, PlayerId.AI, new TileCoord(1, 0));
            damaged.CurrentHp = 40;
            var enemy = Unit(state, PlayerId.Player, new TileCoord(0, 0));
            enemy.CurrentHp = 10;
            state.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);
            state.AI.Resources.Add(new ResourceSet(5, 0, 0, 0));
            state.AI.Hand.Add(HPPotionRules.CardId);

            var casts = AiCommands(state).OfType<CastScriptedSpellCommand>()
                .Where(command => command.CardId == HPPotionRules.CardId).ToList();
            Assert.That(casts.Count, Is.EqualTo(1));
            Assert.That(casts[0].TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(casts[0].TargetCoord, Is.EqualTo(damaged.Position));
        }

        // AiActionGenerator is internal; reach it the same way StunFreezeStatusEffectTests does.
        private static IReadOnlyList<IBattleCommand> AiCommands(BattleState state)
        {
            var type = typeof(AiBattleStateCopy).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator");
            var generator = Activator.CreateInstance(type, new object[] { Database().CreateProvider(), new TargetingService() });
            var actions = (System.Collections.IEnumerable)type.GetMethod("Generate").Invoke(generator, new object[] { state });
            var result = new List<IBattleCommand>();
            foreach (var action in actions)
                result.AddRange((IBattleCommand[])action.GetType().GetField("Commands").GetValue(action));
            return result;
        }

        private static SpellService Service(int level) =>
            new SpellService(Database().CreateProvider(), new FixedUpgradeLevelProvider(level));

        private static UnitState Unit(BattleState state, PlayerId owner, TileCoord coord)
        {
            var unit = new UnitState(Guid.NewGuid().ToString(), "Goblin", owner, coord, AttackType.Melee, 10, 100, true, false, 0)
                { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }

        private static JsonCardDefinitionDatabase Database() =>
            JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json")));

        private static BattleState Battle()
        {
            var deck = new List<string>();
            for (var i = 0; i < 20; i++) deck.Add($"Card-{i}");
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
