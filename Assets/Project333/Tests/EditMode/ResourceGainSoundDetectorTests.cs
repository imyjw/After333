using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Presentation.Battle;

namespace Project333.Tests.EditMode
{
    // User request 2026-11-22: play the resource gain sound whenever resources are gained.
    public sealed class ResourceGainSoundDetectorTests
    {
        private static readonly TileCoord MasterCoord = new TileCoord(2, 1);

        private static BattleState State(int turnNumber)
        {
            var playerMaster = new MasterState("player-master", PlayerId.Player, MasterCoord, 3, 333);
            var aiMaster = new MasterState("ai-master", PlayerId.AI, MasterCoord, 3, 333);
            var player = new PlayerState(PlayerId.Player, new ResourceSet(),
                new DeckState(Enumerable.Repeat("x", 3)), new HandState(), new DiscardState(), playerMaster);
            var ai = new PlayerState(PlayerId.AI, new ResourceSet(),
                new DeckState(Enumerable.Repeat("x", 3)), new HandState(), new DiscardState(), aiMaster);
            var playerBoard = new BoardState(); playerBoard.Place(MasterCoord, playerMaster);
            var aiBoard = new BoardState(); aiBoard.Place(MasterCoord, aiMaster);
            var state = new BattleState(player, ai, playerBoard, aiBoard);
            state.RestoreRuntimeState(turnNumber, PlayerId.Player, PhaseType.Main);
            return state;
        }

        [Test]
        public void OwnGain_IsDetected_OpponentGainSpendingAndBaselineAreNot()
        {
            var detector = new ResourceGainSoundDetector();
            var state = State(3);
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 4));
            Assert.That(detector.Observe(state), Is.False, "first state is only the baseline");
            Assert.That(detector.Observe(state), Is.False, "no change");

            state.Player.Resources.Spend(new ResourceSet(0, 0, 0, 2));
            Assert.That(detector.Observe(state), Is.False, "spending is not a gain");

            state.Player.Resources.Add(new ResourceSet(3, 0, 0, 0));
            Assert.That(detector.Observe(state), Is.True, "player mana production");

            state.AI.Resources.Add(new ResourceSet(0, 1, 0, 3));
            Assert.That(detector.Observe(state), Is.False, "opponent gains are silent (user decision 2026-11-22)");

            // Spend gold and gain power in the same update still counts as a gain.
            state.Player.Resources.Spend(new ResourceSet(0, 0, 0, 2));
            state.Player.Resources.Add(new ResourceSet(0, 0, 1, 0));
            Assert.That(detector.Observe(state), Is.True);
        }

        [Test]
        public void NullStateOrNewBattle_ResetsBaseline()
        {
            var detector = new ResourceGainSoundDetector();
            var first = State(9);
            detector.Observe(first);

            var newBattle = State(1);
            newBattle.Player.Resources.Add(new ResourceSet(0, 0, 0, 4));
            Assert.That(detector.Observe(newBattle), Is.False, "lower turn number starts a new baseline");

            detector.Observe(null);
            var afterNull = State(2);
            afterNull.Player.Resources.Add(new ResourceSet(0, 0, 0, 9));
            Assert.That(detector.Observe(afterNull), Is.False);
        }
    }
}
