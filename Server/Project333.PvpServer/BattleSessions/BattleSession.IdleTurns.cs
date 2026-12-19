using Project333.Runtime.Domain.Battle;

namespace Project333.PvpServer.BattleSessions;

// Idle players (user 2026-12-19, CC-20261219-06): a player whose turn times out twice in a row without any
// action gets 10-second turns from then on, so an absent player no longer holds the match for 73 s every turn.
// The first action they send again (any battle command, even a rejected one) restores the normal timer at once,
// including the rest of the current turn. Timeouts after acting do not count and reset the streak.
public sealed partial class BattleSession
{
    internal static readonly TimeSpan IdleShortTurnDuration = TimeSpan.FromSeconds(10);
    internal const int IdleTimeoutsBeforeShortTurn = 2;

    private readonly Dictionary<PlayerId, int> _idleTimeoutStreaks = new Dictionary<PlayerId, int>();
    private bool _activeSeatActedThisTurn;
    private DateTimeOffset _turnTimerStartUtc;

    public int GetIdleTimeoutStreak(PlayerId playerId)
    {
        lock (_gate) return _idleTimeoutStreaks.TryGetValue(playerId, out var streak) ? streak : 0;
    }

    private bool IsOnShortTurnsLocked(PlayerId playerId) =>
        _idleTimeoutStreaks.TryGetValue(playerId, out var streak) && streak >= IdleTimeoutsBeforeShortTurn;

    private TimeSpan ResolveMainTurnDurationLocked(PlayerId activePlayerId) =>
        IsOnShortTurnsLocked(activePlayerId) ? IdleShortTurnDuration : TurnDuration;

    // The active player's real turn length, for the state view's timer display.
    private TimeSpan ResolveCurrentTurnDurationLocked(BattleState? battleState) =>
        battleState == null ? TurnDuration : ResolveMainTurnDurationLocked(battleState.ActivePlayerId);

    // Called with every command a seat sends, before it executes.
    private void NoteSeatActivityLocked(PlayerId actorId)
    {
        var battleState = _battleFlowController?.CurrentBattleState;
        if (battleState == null || battleState.IsEnded || battleState.Phase != PhaseType.Main ||
            battleState.ActivePlayerId != actorId)
        {
            return;
        }

        _activeSeatActedThisTurn = true;
        if (!IsOnShortTurnsLocked(actorId))
        {
            _idleTimeoutStreaks[actorId] = 0;
            return;
        }

        _idleTimeoutStreaks[actorId] = 0;
        // Back to the normal length for this turn too, counted from when it started.
        var normalDeadlineUtc = _turnTimerStartUtc.Add(TurnDuration);
        if (_turnTimerDeadlineUtc != default && normalDeadlineUtc > _turnTimerDeadlineUtc)
        {
            _turnTimerDeadlineUtc = normalDeadlineUtc;
            _turnTimerVersion += 1; // The pending 10 s callback must not end the restored turn.
        }

        Console.WriteLine($"[match:{MatchId}] {actorId} is active again; normal turn timer restored.");
    }

    // Called when a main-phase turn timer expires, before the automatic EndTurn.
    private void NoteTurnTimeoutLocked(PlayerId timedOutPlayerId)
    {
        if (UseServerAiOpponent && timedOutPlayerId == PlayerId.AI) return; // Only people idle.
        _idleTimeoutStreaks.TryGetValue(timedOutPlayerId, out var streak);
        _idleTimeoutStreaks[timedOutPlayerId] = _activeSeatActedThisTurn ? 0 : streak + 1;
        if (!_activeSeatActedThisTurn && streak + 1 == IdleTimeoutsBeforeShortTurn)
            Console.WriteLine($"[match:{MatchId}] {timedOutPlayerId} timed out twice without acting; turns shortened to {IdleShortTurnDuration.TotalSeconds:0}s.");
    }
}
