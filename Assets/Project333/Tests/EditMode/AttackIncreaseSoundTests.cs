using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // User request 2026-11-22: play the buff sound when any summon's or master's attack increases, on either side.
    public sealed class AttackIncreaseSoundTests
    {
        private static readonly TileCoord MasterCoord = new TileCoord(2, 1);

        [Test]
        public void AttackIncreaseSoundClip_IsLoadableFromResources()
        {
            Assert.That(Resources.Load<AudioClip>("Project333/Audio/Common/AttackIncrease"), Is.Not.Null);
        }

        [Test]
        public void Observe_ReportsAttackIncreaseForSummonsAndMastersOnBothSides()
        {
            var host = new GameObject("AttackIncreaseSoundTest");
            try
            {
                var vfx = host.AddComponent<OccupantStatIncreaseVfx>();
                var board = host.AddComponent<BoardPresenter>();
                var state = State(out var playerMaster);
                var ally = new UnitState("ally-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                    AttackType.Melee, 10, 40, true, false, 0);
                var enemy = new UnitState("enemy-goblin", "Goblin", PlayerId.AI, new TileCoord(1, 0),
                    AttackType.Melee, 10, 40, true, false, 0);
                state.PlayerBoard.Place(ally.Position, ally);
                state.AIBoard.Place(enemy.Position, enemy);

                Assert.That(vfx.Observe(state, board), Is.False, "first state is the baseline");

                ally.ApplyCombatStatBuff("hp-only", attackBonus: 0, maxHpBonus: 10);
                Assert.That(vfx.Observe(state, board), Is.False, "max HP only is not an attack increase");

                playerMaster.ApplyCombatStatBuff("master", attackBonus: 5, maxHpBonus: 0);
                Assert.That(vfx.Observe(state, board), Is.True, "master attack increase also plays");

                ally.ApplyCombatStatBuff("attack", attackBonus: 5, maxHpBonus: 0);
                Assert.That(vfx.Observe(state, board), Is.True);
                Assert.That(vfx.Observe(state, board), Is.False, "no change");

                enemy.ApplyCombatStatBuff("enemy-attack", attackBonus: 3, maxHpBonus: 0);
                Assert.That(vfx.Observe(state, board), Is.True, "opponent summons also count");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static BattleState State(out MasterState playerMaster)
        {
            playerMaster = new MasterState("player-master", PlayerId.Player, MasterCoord, 3, 333);
            var aiMaster = new MasterState("ai-master", PlayerId.AI, MasterCoord, 3, 333);
            var player = new PlayerState(PlayerId.Player, new ResourceSet(),
                new DeckState(Enumerable.Repeat("x", 3)), new HandState(), new DiscardState(), playerMaster);
            var ai = new PlayerState(PlayerId.AI, new ResourceSet(),
                new DeckState(Enumerable.Repeat("x", 3)), new HandState(), new DiscardState(), aiMaster);
            var playerBoard = new BoardState(); playerBoard.Place(MasterCoord, playerMaster);
            var aiBoard = new BoardState(); aiBoard.Place(MasterCoord, aiMaster);
            var state = new BattleState(player, ai, playerBoard, aiBoard);
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
