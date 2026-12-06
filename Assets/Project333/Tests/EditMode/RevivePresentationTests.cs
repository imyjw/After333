using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 소생 must read as a death: the Death clip plays first, then the unit stands back up on its tile.
    public sealed class RevivePresentationTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags StaticHidden = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void SnapshotComparison_TreatsReviveInPlaceAsDeath_ButNotEndureOrPlainDamage()
        {
            var state = Battle();
            var skeleton = Unit(state, "Skeleton", new TileCoord(0, 0));
            var goblin = Unit(state, "Goblin", new TileCoord(1, 0));
            var before = Capture(state);

            skeleton.CurrentHp = 0;
            goblin.CurrentHp = 4; // Plain damage, still alive.
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(skeleton.CurrentHp, Is.EqualTo(1));
            Assert.That(skeleton.ReviveUsed, Is.True);
            var after = Capture(state);

            Assert.That(DidDie(before, after, skeleton.RuntimeId), Is.True, "Revive in place still plays Death.");
            Assert.That(DidDie(before, after, goblin.RuntimeId), Is.False);

            // A later, real death of the already-revived skeleton is detected by HP/removal as before.
            var secondBefore = Capture(state);
            skeleton.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(DidDie(secondBefore, Capture(state), skeleton.RuntimeId), Is.True);
        }

        // Online battles have no OccupantRemoved for a revived unit; a lethal DamageApplied on a
        // revive-capable unit still on its tile is treated as a death (user report 2026-11-22).
        [Test]
        public void OnlineLethalHit_OnReviveOrPhoenixUnit_CountsAsDeath()
        {
            var state = Battle();
            var skeleton = Unit(state, "Skeleton", new TileCoord(0, 0));
            var archer = Unit(state, "SkeletonArcher", new TileCoord(1, 0));
            var goblin = Unit(state, "Goblin", new TileCoord(3, 0));
            var phoenix = new UnitState(Guid.NewGuid().ToString(), PhoenixRules.CardId, PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 30, 20, true, false, 0, hasFlying: true);
            state.PlayerBoard.Place(phoenix.Position, phoenix);

            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(skeleton, skeleton.RuntimeId), Is.True);
            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(archer, archer.RuntimeId), Is.True);
            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(phoenix, phoenix.RuntimeId), Is.True);
            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(goblin, goblin.RuntimeId), Is.False);
            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(skeleton, "other-runtime-id"), Is.False);
            Assert.That(BattleBootstrapper.IsRevivalCapableOccupant(null, skeleton.RuntimeId), Is.False);
        }

        [Test]
        public void SnapshotComparison_TreatsPhoenixRevivalAsDeath()
        {
            var state = Battle();
            var phoenix = new UnitState(Guid.NewGuid().ToString(), PhoenixRules.CardId, PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 30, 20, true, false, 0, hasFlying: true);
            state.PlayerBoard.Place(phoenix.Position, phoenix);
            var before = Capture(state);
            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(phoenix.CurrentHp, Is.EqualTo(phoenix.MaxHp), "Phoenix revives at full HP.");
            Assert.That(DidDie(before, Capture(state), phoenix.RuntimeId), Is.True, "Phoenix revival still plays Death.");

            var host = new GameObject("PhoenixRevivePresentationTile");
            try
            {
                var tile = host.AddComponent<TileView>();
                var view = host.AddComponent<TileTextView>();
                typeof(TileTextView).GetField("_tileView", Hidden)!.SetValue(view, tile);
                tile.Present(phoenix);
                SetDeathPresentation(view, phoenix.RuntimeId);
                Assert.That(TryRevive(view, phoenix.RuntimeId), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DeathPresentation_RevivesOnlyAliveRevivedOccupantWithSameRuntimeId()
        {
            var host = new GameObject("RevivePresentationTile");
            try
            {
                var tile = host.AddComponent<TileView>();
                var view = host.AddComponent<TileTextView>();
                typeof(TileTextView).GetField("_tileView", Hidden)!.SetValue(view, tile);

                var state = Battle();
                var skeleton = Unit(state, "Skeleton", new TileCoord(0, 0));
                tile.Present(skeleton);
                SetDeathPresentation(view, skeleton.RuntimeId);

                Assert.That(TryRevive(view, skeleton.RuntimeId), Is.False, "Not revived yet.");

                skeleton.CurrentHp = 0;
                OccupantDestructionService.ResolveDefeatedOccupants(state);
                Assert.That(TryRevive(view, "other-runtime"), Is.False);
                Assert.That(TryRevive(view, skeleton.RuntimeId), Is.True, "Revived unit stands back up.");

                skeleton.CurrentHp = 0; // Second, real death: never revive the pose.
                SetDeathPresentation(view, skeleton.RuntimeId);
                Assert.That(TryRevive(view, skeleton.RuntimeId), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static bool TryRevive(TileTextView view, string runtimeId) =>
            (bool)typeof(TileTextView).GetMethod("TryReviveFromDeathPresentation", Hidden)!.Invoke(view, new object[] { runtimeId });

        private static void SetDeathPresentation(TileTextView view, string runtimeId)
        {
            typeof(TileTextView).GetField("_isDeathPresentation", Hidden)!.SetValue(view, true);
            typeof(TileTextView).GetField("_lastVisualRuntimeId", Hidden)!.SetValue(view, runtimeId);
        }

        private static object Capture(BattleState state) =>
            typeof(BattleBootstrapper).GetMethod("CaptureBattleSnapshot", StaticHidden)!.Invoke(null, new object[] { state });

        private static bool DidDie(object before, object after, string runtimeId)
        {
            object Find(object snapshot) => snapshot.GetType().GetMethod("FindByRuntimeId")!.Invoke(snapshot, new object[] { runtimeId });
            return (bool)typeof(BattleBootstrapper).GetMethod("DidDie", StaticHidden)!.Invoke(null, new[] { Find(before), Find(after) });
        }

        private static UnitState Unit(BattleState state, string cardId, TileCoord coord)
        {
            var unit = new UnitState(Guid.NewGuid().ToString(), cardId, PlayerId.Player, coord, AttackType.Melee, 10, 10, true, false, 0);
            state.PlayerBoard.Place(coord, unit);
            return unit;
        }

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
