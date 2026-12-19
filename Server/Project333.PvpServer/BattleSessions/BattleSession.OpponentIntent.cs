using System.Diagnostics;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Infrastructure.Data;
using Project333.PvpServer.Messages;

namespace Project333.PvpServer.BattleSessions;

// Opponent intent phase 2 (user 2026-12-19, CC-20261219-11): in a battle between two people, what one player is
// about to do is relayed live to the other. Presentation only: never stored, never logged, never answered with an
// error, never changes the battle. The server, not the sending app, decides what may show:
// - a hand card becomes its slot index (the card itself stays hidden);
// - an arrow from a hand card shows only for a spell that is not a trap; units, buildings and traps only lift
//   (the summon tile mark was turned off by the user on 2026-12-19);
// - aims (arrows) only from the player whose Main-phase turn it is; a hand card lift and reading a summon
//   (Inspect) from either player during Main (lift on both turns: user 2026-12-19, CC-20261219-14).
// Each sender may relay about 10 a second; anything older, staler or invalid is dropped silently.
public sealed partial class BattleSession
{
    public const int OpponentIntentBurst = 10;
    public const double OpponentIntentPerSecond = 10.0;

    private readonly Dictionary<PlayerIdDto, OpponentIntentSenderState> _opponentIntentSenders = new();
    private long _opponentIntentRelaySequence;

    public bool TryCreateOpponentIntentRelay(
        BattleClientConnection sender,
        string? matchId,
        OpponentIntentDto? intent,
        out BattleClientConnection? recipient,
        out OnlineBattleEnvelope? envelope)
    {
        recipient = null;
        envelope = null;
        if (sender == null || intent == null || !sender.HasAssignedSeat || UseServerAiOpponent ||
            !string.Equals(matchId, MatchId, StringComparison.Ordinal))
            return false;

        lock (_gate)
        {
            var state = _battleFlowController?.CurrentBattleState;
            if (_serverShutdown || state == null || state.IsEnded) return false;
            if (!_connections.TryGetValue(sender.ConnectionId, out var registered) || !ReferenceEquals(registered, sender))
                return false;

            var seat = sender.AssignedSeatId;
            if (!_opponentIntentSenders.TryGetValue(seat, out var senderState) ||
                !string.Equals(senderState.ConnectionId, sender.ConnectionId, StringComparison.Ordinal))
            {
                // A new socket for this seat (reconnect) starts its own counter.
                senderState = new OpponentIntentSenderState(sender.ConnectionId);
                _opponentIntentSenders[seat] = senderState;
            }

            if (intent.Revision <= senderState.LastRevision || !senderState.TryTakeToken()) return false;
            senderState.LastRevision = intent.Revision;

            var relay = BuildOpponentIntentRelayLocked(state, ToRuntimePlayerId(seat), intent);
            if (relay == null) return false;

            var opponentSeat = seat == PlayerIdDto.Player ? PlayerIdDto.AI : PlayerIdDto.Player;
            recipient = _connections.Values.FirstOrDefault(connection =>
                connection.HasAssignedSeat && connection.AssignedSeatId == opponentSeat &&
                connection.SupportsOpponentIntent && connection.IsOpen);
            if (recipient == null) return false;

            relay.Revision = ++_opponentIntentRelaySequence;
            envelope = new OnlineBattleEnvelope
            {
                MessageType = OnlineBattleMessageType.OpponentIntent,
                MatchId = MatchId,
                Intent = relay
            };
            return true;
        }
    }

    private OpponentIntentDto? BuildOpponentIntentRelayLocked(BattleState state, PlayerId senderId, OpponentIntentDto intent)
    {
        var relay = new OpponentIntentDto { Kind = OpponentIntentKind.None, ExpectedTurnNumber = state.TurnNumber };
        if (intent.Kind == OpponentIntentKind.None) return relay;

        var isMain = state.Phase == PhaseType.Main;
        var isCurrentTurn = !intent.ExpectedTurnNumber.HasValue || intent.ExpectedTurnNumber.Value == state.TurnNumber;
        var isActing = isMain && isCurrentTurn && state.ActivePlayerId == senderId;
        switch (intent.Kind)
        {
            case OpponentIntentKind.HandSelect:
            case OpponentIntentKind.HandAim:
            {
                if (!isMain || !isCurrentTurn || string.IsNullOrWhiteSpace(intent.HandCardRuntimeId)) return null;
                var cards = state.GetPlayer(senderId).Hand.Cards;
                var slot = -1;
                for (var i = 0; i < cards.Count; i++)
                {
                    if (string.Equals(cards[i].RuntimeId, intent.HandCardRuntimeId, StringComparison.Ordinal))
                    {
                        slot = i;
                        break;
                    }
                }

                if (slot < 0) return null;
                relay.Kind = OpponentIntentKind.HandSelect;
                relay.HandSlotIndex = slot;
                if (intent.Kind == OpponentIntentKind.HandAim && isActing && IsAimableHandCard(cards[slot].CardId) &&
                    TryReadIntentTile(state, intent.TargetOwnerId, intent.TargetCoord, out var aimTile))
                {
                    relay.Kind = OpponentIntentKind.HandAim;
                    relay.TargetOwnerId = intent.TargetOwnerId;
                    relay.TargetCoord = new TileCoordDto { Column = aimTile.Column, Row = aimTile.Row };
                }

                return relay;
            }

            case OpponentIntentKind.UnitAim:
            {
                var senderSeat = senderId == PlayerId.Player ? PlayerIdDto.Player : PlayerIdDto.AI;
                if (!isActing ||
                    !TryReadIntentTile(state, senderSeat, intent.SourceCoord, out var source) ||
                    state.GetBoard(senderId).GetOccupant(source) == null ||
                    !TryReadIntentTile(state, intent.TargetOwnerId, intent.TargetCoord, out var target))
                    return null;
                relay.Kind = OpponentIntentKind.UnitAim;
                relay.SourceCoord = new TileCoordDto { Column = source.Column, Row = source.Row };
                relay.TargetOwnerId = intent.TargetOwnerId;
                relay.TargetCoord = new TileCoordDto { Column = target.Column, Row = target.Row };
                return relay;
            }

            case OpponentIntentKind.Inspect:
            {
                if (!isMain || !isCurrentTurn ||
                    !TryReadIntentTile(state, intent.TargetOwnerId, intent.TargetCoord, out var tile) ||
                    state.GetBoard(ToRuntimePlayerId(intent.TargetOwnerId)).GetOccupant(tile) == null)
                    return null;
                relay.Kind = OpponentIntentKind.Inspect;
                relay.TargetOwnerId = intent.TargetOwnerId;
                relay.TargetCoord = new TileCoordDto { Column = tile.Column, Row = tile.Row };
                return relay;
            }

            default:
                return null;
        }
    }

    private bool IsAimableHandCard(string cardId)
    {
        if (_cardDefinitionProvider == null || string.IsNullOrWhiteSpace(cardId)) return false;
        try
        {
            // Untargeted spells only lift, even those that may also be dropped on the enemy field (CC-20261219-15).
            return _cardDefinitionProvider.GetRequired(cardId) is SpellCardDefinition spell && !spell.HasTrap &&
                   !Project333.Runtime.Application.Services.SpellCardUseRules.IsUntargeted(spell);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private static bool TryReadIntentTile(BattleState state, PlayerIdDto ownerSeat, TileCoordDto? coord, out TileCoord tile)
    {
        tile = default;
        if (coord == null) return false;
        tile = new TileCoord(coord.Column, coord.Row);
        return state.GetBoard(ToRuntimePlayerId(ownerSeat)).IsInside(tile);
    }

    private sealed class OpponentIntentSenderState(string connectionId)
    {
        private double _tokens = OpponentIntentBurst;
        private long _updated = Stopwatch.GetTimestamp();

        public string ConnectionId { get; } = connectionId;

        public long LastRevision { get; set; }

        public bool TryTakeToken()
        {
            var now = Stopwatch.GetTimestamp();
            var elapsedSeconds = (now - _updated) / (double)Stopwatch.Frequency;
            _updated = now;
            _tokens = Math.Min(OpponentIntentBurst, _tokens + Math.Max(0, elapsedSeconds) * OpponentIntentPerSecond);
            if (_tokens < 1) return false;
            _tokens -= 1;
            return true;
        }
    }
}
