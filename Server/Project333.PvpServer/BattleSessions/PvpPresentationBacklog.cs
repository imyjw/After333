using Project333.PvpServer.Messages;

namespace Project333.PvpServer.BattleSessions;

// 2026-12-11 user decision (CC-20261211-05): rough PvP turn timer compensation.
// The server resolves a human's action instantly, but the watching opponent's screen shows it one by one
// (opponent card reveal queue, the 1 s spell lead, attack motions). Without compensation the watcher's
// 73 s turn starts while their screen is still catching up. This keeps a rough running estimate of how far
// the watcher's screen trails: each action adds a fixed guess, real time drains it (the watcher's screen
// keeps presenting meanwhile), and the remainder at turn handover delays the next turn's deadline (capped).
// Server AI battles use their own estimate (Program.EstimateServerAiPresentationDelay) and never use this.
internal sealed class PvpPresentationBacklog
{
    internal const double SpellSeconds = 3.0;
    internal const double CardPlaySeconds = 2.0;
    internal const double AttackSeconds = 1.2;
    internal const double MoveSeconds = 0.3;
    internal static readonly TimeSpan Cap = TimeSpan.FromSeconds(10);

    private double _seconds;
    private DateTimeOffset _updatedUtc;

    internal double CurrentSeconds => _seconds;

    // One command's events. Only the acting player's own actions count: the watcher sees those late.
    internal static double EstimateSeconds(IReadOnlyList<BattleEventDto>? battleEvents, PlayerIdDto actorId)
    {
        if (battleEvents == null || battleEvents.Count == 0) return 0;
        var hasSpell = false;
        var hasCardPlay = false;
        var hasAttack = false;
        var hasMove = false;
        foreach (var battleEvent in battleEvents)
        {
            if (battleEvent == null || battleEvent.SourceOwnerId != actorId) continue;
            switch (battleEvent.EventType)
            {
                case BattleEventType.SpellCast:
                    hasSpell = true;
                    break;
                case BattleEventType.CardPlayed:
                case BattleEventType.TrapInstalled: // its "?" reveal holds the watcher's reveal queue like a card
                    hasCardPlay = true;
                    break;
                case BattleEventType.AttackStarted:
                    hasAttack = true;
                    break;
                case BattleEventType.OccupantMoved:
                    hasMove = true;
                    break;
            }
        }

        return hasSpell ? SpellSeconds
            : hasCardPlay ? CardPlaySeconds
            : hasAttack ? AttackSeconds
            : hasMove ? MoveSeconds
            : 0;
    }

    internal void Add(IReadOnlyList<BattleEventDto>? battleEvents, PlayerIdDto actorId, DateTimeOffset nowUtc)
    {
        Drain(nowUtc);
        _seconds = Math.Min(Cap.TotalSeconds, _seconds + EstimateSeconds(battleEvents, actorId));
    }

    // The delay for the next turn's deadline; the estimate starts over for the new turn.
    internal TimeSpan Take(DateTimeOffset nowUtc)
    {
        Drain(nowUtc);
        var delay = TimeSpan.FromSeconds(Math.Min(Cap.TotalSeconds, _seconds));
        _seconds = 0;
        return delay;
    }

    internal void Clear()
    {
        _seconds = 0;
        _updatedUtc = default;
    }

    private void Drain(DateTimeOffset nowUtc)
    {
        if (_updatedUtc != default && nowUtc > _updatedUtc)
            _seconds = Math.Max(0, _seconds - (nowUtc - _updatedUtc).TotalSeconds);
        _updatedUtc = nowUtc;
    }
}
