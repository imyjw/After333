using System;
using System.Collections.Generic;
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
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 소생, user-confirmed 2026-11-22: once per battle, HP 1, Phoenix-like reset, death effects still resolve.
    public sealed class ReviveTests
    {
        [TestCase("Skeleton")]
        [TestCase("SkeletonArcher")]
        public void SkeletonCards_HaveOnlyReviveAndNoLegacy(string cardId)
        {
            var database = Database();
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == cardId);
            Assert.That(record.SpecialEffectText, Is.EqualTo("소생"));
            Assert.That(record.EffectText, Is.Empty);
            Assert.That(ReviveRules.HasRevive(cardId), Is.True);
            Assert.That(LegacyRules.HasLegacy(cardId), Is.False);

            var definition = database.CreateProvider().GetRequired(cardId);
            var preview = OccupantSpecialEffectTooltipCatalog.Build(definition).Select(entry => entry.Title).ToArray();
            Assert.That(preview, Does.Contain("소생"));
            Assert.That(preview, Does.Not.Contain("유산"));
        }

        [Test]
        public void LethalDamage_RevivesOnceAtHpOneWithResetState_ThenDiesNormally()
        {
            var state = Battle();
            var skeleton = Unit(state, PlayerId.Player, "Skeleton", new TileCoord(0, 0));
            skeleton.ApplyCombatStatBuff("fixture", attackBonus: 5, maxHpBonus: 5);
            skeleton.ApplyStun(2);
            skeleton.HasSummoningSickness = false;
            skeleton.RemainingAttacksThisTurn = 1;
            var handBefore = state.Player.Hand.Count;

            skeleton.CurrentHp = -3;
            OccupantDestructionService.ResolveDefeatedOccupants(state);

            Assert.That(state.PlayerBoard.GetOccupant(skeleton.Position), Is.SameAs(skeleton), "Stays on its tile.");
            Assert.That(skeleton.CurrentHp, Is.EqualTo(1));
            Assert.That(skeleton.ReviveUsed, Is.True);
            Assert.That(skeleton.BaseAttack, Is.EqualTo(10), "Temporary buffs reset to original stats.");
            Assert.That(skeleton.MaxHp, Is.EqualTo(10));
            Assert.That(skeleton.CombatStatBuffs, Is.Empty);
            Assert.That(skeleton.IsStunned, Is.False, "Debuffs are cleared.");
            Assert.That(skeleton.HasSummoningSickness, Is.True, "Cannot attack on the revival turn.");
            Assert.That(skeleton.RemainingAttacksThisTurn, Is.Zero);
            Assert.That(state.Player.Hand.Count, Is.EqualTo(handBefore), "The old draw Legacy no longer fires.");
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(null, skeleton).Select(e => e.Title), Does.Not.Contain("소생"));

            skeleton.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(skeleton.Position), Is.Null, "Second death removes it.");
        }

        [Test]
        public void DirectDestruction_AlsoRevives()
        {
            var state = Battle();
            var archer = Unit(state, PlayerId.AI, "SkeletonArcher", new TileCoord(1, 1));
            OccupantDestructionService.DestroyOccupant(state, PlayerId.AI, archer);
            Assert.That(state.AIBoard.GetOccupant(archer.Position), Is.SameAs(archer));
            Assert.That(archer.CurrentHp, Is.EqualTo(1));
            OccupantDestructionService.DestroyOccupant(state, PlayerId.AI, archer);
            Assert.That(state.AIBoard.GetOccupant(archer.Position), Is.Null);
        }

        [Test]
        public void SuppressedRevive_DoesNotTrigger()
        {
            var state = Battle();
            var erased = Unit(state, PlayerId.Player, "Skeleton", new TileCoord(0, 0));
            erased.ApplyErasure();
            Assert.That(erased.HasRevive, Is.False);
            var drained = Unit(state, PlayerId.Player, "Skeleton", new TileCoord(1, 0));
            drained.IsDrained = true;
            erased.CurrentHp = 0;
            drained.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(erased.Position), Is.Null);
            Assert.That(state.PlayerBoard.GetOccupant(drained.Position), Is.Null);
        }

        [Test]
        public void ReviveUsed_SurvivesOnlineViewAndAiCopy()
        {
            var state = Battle();
            var skeleton = Unit(state, PlayerId.Player, "Skeleton", new TileCoord(0, 0));
            skeleton.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(skeleton.ReviveUsed, Is.True);

            var view = new BattleStateViewFactory().CreateForPlayer(state, "revive", PlayerId.Player);
            Assert.That(view.Occupants.Single(o => o.RuntimeId == skeleton.RuntimeId).ReviveUsed, Is.True);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view).PlayerBoard.GetOccupant(skeleton.Position);
            Assert.That(projected.ReviveUsed, Is.True);
            Assert.That(AiBattleStateCopy.Create(state).PlayerBoard.GetOccupant(skeleton.Position).ReviveUsed, Is.True);
        }

        private static UnitState Unit(BattleState state, PlayerId owner, string cardId, TileCoord coord)
        {
            var unit = new UnitState(Guid.NewGuid().ToString(), cardId, owner, coord, AttackType.Melee, 10, 10, true, false, 0);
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
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
