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
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 벽곡단, user-confirmed 2026-11-23: 체력 포션 heal rules, Murim, Qi 1, heal 10 (체력 포션 is 20 since its revision).
    public sealed class FastingPillTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [Test]
        public void JsonNativeCatalogArtworkUpgradeAndDisplayAgree()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == FastingPillRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("벽곡단"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft && record.IncludeInRewards, Is.True);
            Assert.That(record.EffectText, Is.EqualTo("선택한 유닛의 체력을 회복한다."));

            var shared = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(FastingPillRules.CardId);
            var potion = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(HPPotionRules.CardId);
            Assert.That(shared.Cost.Qi, Is.EqualTo(1));
            Assert.That(shared.Cost.Mana + shared.Cost.Gold + shared.Cost.Power, Is.Zero);
            Assert.That(shared.EffectAmount, Is.EqualTo(10), "keeps its own heal when 체력 포션 changes");
            Assert.That(potion.EffectAmount, Is.EqualTo(20));
            Assert.That(CardUpgradeRules.IsCardUpgradeable(shared), Is.True);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(shared), Is.True);

            Assert.That(CardStatDisplay.TryCreate(shared, 0, out var level0), Is.True);
            Assert.That(level0.Attack, Is.EqualTo(10));
            Assert.That(CardStatDisplay.TryCreate(shared, 3, out var level3), Is.True);
            Assert.That(level3.Attack, Is.EqualTo(16));
            Assert.That(CardStatDisplay.GetEffectText(shared, record.EffectText, 3),
                Is.EqualTo("선택한 유닛의 체력을 16 회복한다."));
            var table = OwnedCardsUpgradeTableData.Build(shared);
            Assert.That(table.IsUpgradeable, Is.True);
            Assert.That(table.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/FastingPill.asset");
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.EffectId, Is.EqualTo(FastingPillRules.EffectId));
            Assert.That(native.Cost.Qi, Is.EqualTo(1));
            Assert.That(native.EffectAmount, Is.EqualTo(10));
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == FastingPillRules.CardId), Is.EqualTo(1));
            Assert.That(CardArtworkLibrary.TryGetArtwork(FastingPillRules.CardId, out _), Is.True);
        }

        [TestCase(PlayerId.Player, false)]
        [TestCase(PlayerId.AI, false)]
        [TestCase(PlayerId.Player, true)]
        [TestCase(PlayerId.AI, true)]
        public void HealsOwnOrEnemyUnitOrMasterByLevelAmountForQi1(PlayerId targetOwner, bool master)
        {
            var state = State();
            OccupantState target;
            if (master) target = state.GetPlayer(targetOwner).Master;
            else
            {
                target = new UnitState("target", "Goblin", targetOwner, new TileCoord(0, 0), AttackType.Melee, 20, 50, true, false, 0);
                state.GetBoard(targetOwner).Place(target.Position, target);
            }
            target.CurrentHp = target.MaxHp - 30;
            state.Player.Resources.Add(new ResourceSet(0, 1, 0, 0));
            state.Player.Hand.Add(FastingPillRules.CardId, "pill", false);
            var levels = new InMemoryCardUpgradeLevelProvider();
            levels.SetUpgradeLevel(PlayerId.Player, FastingPillRules.CardId, 2);
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            new SpellService(provider, levels).CastScriptedSpell(state, PlayerId.Player, FastingPillRules.CardId,
                targetOwner, target.Position, "pill");

            Assert.That(target.CurrentHp, Is.EqualTo(target.MaxHp - 17), "10 + 1 + 2 at level 2 (user 2026-12-11)");
            Assert.That(state.Player.Resources.Qi, Is.Zero);
            var popup = state.ValuePopupEvents.Single();
            Assert.That(popup.IsHealing, Is.True);
            Assert.That(popup.SourceCardId, Is.EqualTo(FastingPillRules.CardId));
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.ClearValuePopupEvents();
            return state;
        }
    }
}
