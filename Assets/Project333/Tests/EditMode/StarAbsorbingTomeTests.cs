using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 비급:흡성대법, user-confirmed 2026-11-23 (see StarAbsorbingTomeRules).
    public sealed class StarAbsorbingTomeTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string LifeStealTooltip = "공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.";

        [Test]
        public void JsonNativeCatalogArtworkAndCardTooltipAgree()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == StarAbsorbingTomeRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("비급:흡성대법"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.EffectText, Is.EqualTo(StarAbsorbingTomeRules.EffectDescription));

            var shared = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(StarAbsorbingTomeRules.CardId);
            Assert.That(shared.Cost.Qi, Is.EqualTo(4));
            Assert.That(CardUpgradeRules.IsCardUpgradeable(shared), Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(shared), Is.True);
            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/StarAbsorbingTome.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.EffectText, Is.EqualTo(StarAbsorbingTomeRules.EffectDescription));
            Assert.That(((ScriptedSpellCardDefinition)asset.ToDefinition()).EffectId, Is.EqualTo(StarAbsorbingTomeRules.EffectId));
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == StarAbsorbingTomeRules.CardId), Is.EqualTo(1));
            Assert.That(CardArtworkLibrary.TryGetArtwork(StarAbsorbingTomeRules.CardId, out _), Is.True);

            var tooltip = OccupantSpecialEffectTooltipCatalog.Build(shared).Single(entry => entry.Title == "흡혈");
            Assert.That(tooltip.Description, Is.EqualTo(LifeStealTooltip));
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void UnitTargetCostsQi4AndGrantsLifeStealWithTooltip(PlayerId targetOwner)
        {
            var state = State();
            var unit = Unit(state, targetOwner, new TileCoord(0, 0), "target");
            state.Player.Resources.Add(new ResourceSet(0, 5, 0, 0));
            Cast(state, targetOwner, unit.Position);
            Assert.That(unit.HasLifeSteal && unit.HasGrantedLifeSteal, Is.True);
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(1), "a Unit target costs Qi 4");
            Assert.That(state.Player.Hand.Count, Is.Zero);
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(null, unit).Any(entry => entry.Title == "흡혈"), Is.True);
        }

        [Test]
        public void MasterTargetCostsQi8_ShortfallUsesGold_AndQi4IsNotEnough()
        {
            var state = State();
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));
            var master = state.Player.Master;
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, master.Position), Is.False,
                "Qi 4 cannot pay the Master price");
            Assert.Throws<InvalidOperationException>(() => Cast(state, PlayerId.Player, master.Position));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(4));

            state.Player.Resources.Add(new ResourceSet(0, 2, 0, 2));
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, master.Position), Is.True);
            Cast(state, PlayerId.Player, master.Position, addCard: false);
            Assert.That(master.HasLifeSteal, Is.True);
            Assert.That(state.Player.Resources.Qi + state.Player.Resources.Gold, Is.Zero, "Qi 8 with 2 paid in Gold");
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(null, master).Any(entry => entry.Title == "흡혈"), Is.True);
        }

        [Test]
        public void LifeStealMasterHealsAfterAttack_AndGrantSurvivesProjectionAndAiCopy()
        {
            var state = State();
            state.Player.Resources.Add(new ResourceSet(0, 8, 0, 0));
            var master = state.Player.Master;
            Cast(state, PlayerId.Player, master.Position);
            master.CurrentHp = 300;
            master.HasSummoningSickness = false;
            master.RemainingAttacksThisTurn = 1;
            var enemy = Unit(state, PlayerId.AI, new TileCoord(2, 0), "enemy", attack: 0);
            new AttackService().Attack(state, PlayerId.Player, master.Position, enemy.Position);
            Assert.That(master.CurrentHp, Is.EqualTo(303), "heals the 3 damage dealt");

            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(
                new BattleStateViewFactory().CreateForPlayer(state, "tome", PlayerId.Player));
            Assert.That(projected.Player.Master.HasLifeSteal && projected.Player.Master.HasGrantedLifeSteal, Is.True);
            Assert.That(AiBattleStateCopy.Create(state).Player.Master.HasLifeSteal, Is.True);
        }

        [Test]
        public void IllegalTargetsAndErasureClearTheGrant()
        {
            var state = State();
            state.Player.Resources.Add(new ResourceSet(0, 20, 0, 0));
            var innate = new UnitState("innate", "Vampire", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 15, 50,
                true, false, 0, hasLifeSteal: true);
            state.AIBoard.Place(innate.Position, innate);
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, innate.Position), Is.False, "already has 흡혈");
            var building = new BuildingState("wall", "Goblin", PlayerId.AI, new TileCoord(3, 0), false, 0, 10);
            state.AIBoard.Place(building.Position, building);
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, building.Position), Is.False);
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, new TileCoord(4, 0)), Is.False, "empty tile");

            var unit = Unit(state, PlayerId.Player, new TileCoord(0, 0), "granted");
            Cast(state, PlayerId.Player, unit.Position);
            Assert.That(StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, unit.Position), Is.False, "no stacking");
            unit.ApplyErasure();
            Assert.That(unit.HasLifeSteal, Is.False, "Erasure removes the granted 흡혈");
        }

        private static void Cast(BattleState state, PlayerId targetOwner, TileCoord coord, bool addCard = true)
        {
            if (addCard) state.Player.Hand.Add(StarAbsorbingTomeRules.CardId, "tome-" + Guid.NewGuid().ToString("N"), false);
            var card = state.Player.Hand.Cards.First(c => c.CardId == StarAbsorbingTomeRules.CardId);
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, StarAbsorbingTomeRules.CardId,
                targetOwner, coord, card.RuntimeId);
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            foreach (var card in state.Player.Hand.Cards.ToList()) state.Player.Hand.Remove(card.CardId, card.RuntimeId);
            return state;
        }

        private static UnitState Unit(BattleState state, PlayerId owner, TileCoord coord, string id, int attack = 20)
        {
            var unit = new UnitState(id, "Goblin", owner, coord, AttackType.Melee, attack, 50, true, false, 0);
            unit.HasSummoningSickness = false;
            unit.RemainingAttacksThisTurn = 1;
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }
    }
}
