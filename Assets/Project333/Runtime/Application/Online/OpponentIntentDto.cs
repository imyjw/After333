using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Application.Online
{
    // CC-20261219-11 (opponent intent phase 2, user 2026-12-19): what a player is about to do, shown live to the
    // opponent in a battle between two people. Presentation only: it never changes the battle, is never stored, and
    // never names a hand card (the server turns the card into a slot index and decides whether a target may show).
    public enum OpponentIntentKind
    {
        None = 0,       // Nothing selected: the opponent's view clears.
        HandSelect = 1, // A hand card is selected or dragged: its card back lifts.
        HandAim = 2,    // A targeted spell is dragged over a tile: lifted card back + red arrow to that tile.
        UnitAim = 3,    // A summon is dragged over a tile: red arrow from it to that tile.
        Inspect = 4     // A summon is long-pressed to read it: a brief shadow under that summon.
    }

    public sealed class OpponentIntentDto
    {
        public OpponentIntentKind Kind { get; set; }

        // Sender: its own counter. Viewer: the server's relay counter; older ones are dropped.
        public long Revision { get; set; }

        public int? ExpectedTurnNumber { get; set; }

        // Sent by the acting app only. The server never relays it.
        public string HandCardRuntimeId { get; set; }

        // Filled by the server for the viewer: which card back lifts.
        public int HandSlotIndex { get; set; } = -1;

        public TileCoordDto SourceCoord { get; set; }

        // Seat-based on the wire, like command targets; the viewer turns it into its own perspective.
        public PlayerId TargetOwnerId { get; set; }

        public TileCoordDto TargetCoord { get; set; }
    }

    public interface IOnlineBattleIntentSender
    {
        void SendOpponentIntent(string matchId, OpponentIntentDto intent);
    }
}
