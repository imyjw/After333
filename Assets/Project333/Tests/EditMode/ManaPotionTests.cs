using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class ManaPotionTests
    {
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/ManaPotion.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_NativeAsset_AndUpgradeSchedule_MatchConfirmedSpec()
        {
            var database = Database();
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(card => card.Id == ManaPotionRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(ManaPotionRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.Cost.Mana, Is.EqualTo(ManaPotionRules.ManaCost));
            Assert.That(record.EffectAmount, Is.EqualTo(ManaPotionRules.BaseEffectAmount));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);

            var definition = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(ManaPotionRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.True);
            var preview = OccupantSpecialEffectTooltipCatalog.Build(definition);
            Assert.That(preview.Select(entry => entry.Title), Is.EqualTo(new[] { "주문력" }));
            Assert.That(preview[0].Description, Is.EqualTo("마법 데미지를 입힐 때, 주문력만큼 증폭된 마법 데미지를 입힙니다."));
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                Assert.That(ManaPotionRules.GetSpellPowerBonus(definition.EffectAmount, level), Is.EqualTo(10 + level * (level + 1) / 2));

            Assert.That(CardStatDisplay.TryCreate(definition, 2, out var stats), Is.True);
            Assert.That(stats.Attack, Is.EqualTo(13));
            var table = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(table.IsUpgradeable, Is.True);
            Assert.That(table.EffectLabel, Is.EqualTo("주문력 증가량"));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.CardId, Is.EqualTo(ManaPotionRules.CardId));
            Assert.That(native.EffectId, Is.EqualTo(ManaPotionRules.EffectId));
            Assert.That(native.EffectAmount, Is.EqualTo(ManaPotionRules.BaseEffectAmount));
            Assert.That(native.Cost.Mana, Is.EqualTo(ManaPotionRules.ManaCost));
            Assert.That(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath).Cards.Any(card => card == asset), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/ManaPotion"), Is.Not.Null);
        }

        [Test]
        public void Cast_StacksUpgradedSpellPowerUntilOwnTurnEnds()
        {
            var state = Battle();
            state.Player.Resources.Add(new ResourceSet(5, 0, 0, 0));
            var first = state.Player.Hand.Add(ManaPotionRules.CardId);
            var second = state.Player.Hand.Add(ManaPotionRules.CardId);
            var service = new SpellService(Database().CreateProvider(), new FixedUpgradeLevelProvider(3));

            service.CastScriptedSpell(state, PlayerId.Player, ManaPotionRules.CardId, first.RuntimeId);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(16));
            service.CastScriptedSpell(state, PlayerId.Player, ManaPotionRules.CardId, second.RuntimeId);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.EqualTo(32), "Each cast stacks.");
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.AI), Is.Zero, "Only the caster gains SpellPower.");
            Assert.That(SpellPowerRules.ApplyCurrent(state, PlayerId.Player, 20, DamageType.Magic), Is.EqualTo(52));
            Assert.That(SpellPowerRules.ApplyCurrent(state, PlayerId.Player, 20, DamageType.Physical), Is.EqualTo(20));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(3));

            var hand = OccupantStatusTooltipCatalog.BuildHandInfluences(state, PlayerId.Player);
            Assert.That(hand.Select(entry => entry.Title), Has.Member("마나포션: 주문력 +32"));
            var field = OccupantStatusTooltipCatalog.BuildInfluences(null, state.Player.Master, state);
            Assert.That(field.Select(entry => entry.Title), Has.Member("마나포션: 주문력 +32"));

            new EndTurnService().EndTurn(state);
            Assert.That(SpellPowerRules.GetTotal(state, PlayerId.Player), Is.Zero, "Expires when the caster's turn ends.");
        }

        [Test]
        public void SpellPowerBonusSurvivesOnlineViewAndAiCopy()
        {
            var state = Battle();
            state.Player.Resources.Add(new ResourceSet(1, 0, 0, 0));
            var card = state.Player.Hand.Add(ManaPotionRules.CardId);
            new SpellService(Database().CreateProvider(), new FixedUpgradeLevelProvider(3))
                .CastScriptedSpell(state, PlayerId.Player, ManaPotionRules.CardId, card.RuntimeId);

            var view = new BattleStateViewFactory().CreateForPlayer(state, "mana-potion", PlayerId.Player);
            Assert.That(view.PersistentEffects.Single(e => e.EffectId == ManaPotionRules.EffectId).SpellPowerBonus, Is.EqualTo(16));
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view);
            Assert.That(SpellPowerRules.GetTotal(projected, PlayerId.Player), Is.EqualTo(16));
            Assert.That(SpellPowerRules.GetTotal(AiBattleStateCopy.Create(state), PlayerId.Player), Is.EqualTo(16));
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
