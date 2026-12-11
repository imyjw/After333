using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Presentation.Battle
{
    // 2026-12-11 user decision (CC-20261211-05): a newly summoned occupant's tile gets the golden locate ring
    // (TileTextView.PlayCombatLogLocatePulse, 2 s, two blinks) at the moment the occupant is actually drawn.
    // Only the opponent's side is marked (their summons and occupants created there by effects: summon trap,
    // random box, production, replicate...); the player's own new occupants never ring (later user decision).
    // "New" = a non-master RuntimeId never seen on that board in this battle.
    // The first presented state, a reconnect restore and a tutorial practice reset are baselines (no ring).
    // Moves/swaps, in-place revives and transforms keep their RuntimeId, so they never ring.
    public sealed class SummonLocatePulseObserver
    {
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        private bool _hasBaseline;
        private bool _suppressNextState;

        public void Reset()
        {
            _seen.Clear();
            _hasBaseline = false;
            _suppressNextState = false;
        }

        // The next presented state is a restore (first view, reconnect): remember it without ringing.
        public void SuppressNextState() => _suppressNextState = true;

        // Returns how many tiles were asked to ring.
        public int Observe(BattleState state, BoardPresenter board)
        {
            if (state == null || board == null) return 0;
            var announce = _hasBaseline && !_suppressNextState;
            _hasBaseline = true;
            _suppressNextState = false;
            // The player's board is still recorded, so nothing of theirs rings later either.
            ObserveBoard(state.PlayerBoard, board.PlayerTileViews, announce: false);
            return ObserveBoard(state.AIBoard, board.AITileViews, announce);
        }

        private int ObserveBoard(BoardState boardState, TileView[] tiles, bool announce)
        {
            if (boardState == null) return 0;
            var count = 0;
            foreach (var occupant in boardState.EnumerateOccupants())
            {
                if (occupant == null || occupant is MasterState || !occupant.IsAlive ||
                    string.IsNullOrEmpty(occupant.RuntimeId)) continue;
                if (!_seen.Add(occupant.OwnerId + ":" + occupant.RuntimeId) || !announce) continue;
                var view = FindView(tiles, occupant.RuntimeId);
                if (view == null) continue;
                view.QueueSummonLocatePulse(occupant.RuntimeId); // rings when the occupant is first drawn
                count++;
            }

            return count;
        }

        private static TileTextView FindView(TileView[] tiles, string runtimeId)
        {
            if (tiles == null) return null;
            foreach (var tile in tiles)
            {
                if (tile == null || !string.Equals(tile.CurrentOccupantRuntimeId, runtimeId, StringComparison.Ordinal)) continue;
                return tile.GetComponent<TileTextView>();
            }

            return null;
        }
    }
}
