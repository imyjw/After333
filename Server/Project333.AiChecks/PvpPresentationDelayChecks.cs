using System.Net.WebSockets;
using System.Reflection;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Messages;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Command = Project333.PvpServer.Messages.ClientBattleCommandMessage;
using CommandType = Project333.PvpServer.Messages.OnlineBattleCommandType;
using Seat = Project333.PvpServer.Messages.PlayerIdDto;

// CC-20261211-05: rough PvP turn timer compensation for the watching player's presentation backlog.
// Offline: an in-memory BattleSession only (no listener, network, database, accounts or AI search).
internal static class PvpPresentationDelayChecks
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly Type BacklogType = typeof(BattleSession).Assembly
        .GetType("Project333.PvpServer.BattleSessions.PvpPresentationBacklog", throwOnError: true)!;

    public static void Run()
    {
        var checks = new (string Name, Action Body)[]
        {
            ("estimate per action", CheckEstimates),
            ("drain over time and cap", CheckDrainAndCap),
            ("pvp end turn delays the next deadline", () => CheckEndTurnDeadline(useServerAi: false)),
            ("server AI battles are unchanged", () => CheckEndTurnDeadline(useServerAi: true)),
        };
        var failures = 0;
        foreach (var (name, body) in checks)
        {
            try { body(); Console.WriteLine("PASS pvp presentation delay: " + name); }
            catch (Exception error) { failures++; Console.WriteLine("FAIL pvp presentation delay: " + name + ": " + error.Message); }
        }

        Console.WriteLine($"PvP presentation delay checks: {checks.Length - failures}/{checks.Length} passed. Offline; no DB/listener/network/account.");
        if (failures > 0) Environment.ExitCode = 1;
    }

    static void CheckEstimates()
    {
        Require(Estimate(Seat.AI, Event(BattleEventType.SpellCast, Seat.AI), Event(BattleEventType.DamageApplied, Seat.AI)) == 3.0, "spell 3 s");
        Require(Estimate(Seat.AI, Event(BattleEventType.CardPlayed, Seat.AI)) == 2.0, "summon 2 s");
        Require(Estimate(Seat.AI, Event(BattleEventType.TrapInstalled, Seat.AI)) == 2.0, "trap install holds a reveal like a card");
        Require(Estimate(Seat.AI, Event(BattleEventType.AttackStarted, Seat.AI)) == 1.2, "attack 1.2 s");
        Require(Estimate(Seat.AI, Event(BattleEventType.OccupantMoved, Seat.AI)) == 0.3, "move 0.3 s");
        Require(Estimate(Seat.AI, Event(BattleEventType.CardPlayed, Seat.Player)) == 0, "only the actor's own actions count");
        Require(Estimate(Seat.AI, Event(BattleEventType.CardDrawn, Seat.AI)) == 0, "draws are not presentation actions");
    }

    static void CheckDrainAndCap()
    {
        var backlog = Activator.CreateInstance(BacklogType, nonPublic: true)!;
        var start = DateTimeOffset.UtcNow;
        Add(backlog, start, BattleEventType.SpellCast);
        Add(backlog, start, BattleEventType.SpellCast);
        Add(backlog, start, BattleEventType.CardPlayed);
        var taken = Take(backlog, start.AddSeconds(2));
        Require(Math.Abs(taken.TotalSeconds - 6.0) < 0.001, $"3+3+2 minus 2 s of watching = 6 s, got {taken.TotalSeconds}");
        Require(Take(backlog, start.AddSeconds(2)) == TimeSpan.Zero, "a new turn starts from zero");

        for (var i = 0; i < 6; i++) Add(backlog, start, BattleEventType.SpellCast);
        Require(Take(backlog, start) == TimeSpan.FromSeconds(10), "capped at 10 s");

        Add(backlog, start, BattleEventType.CardPlayed);
        Require(Take(backlog, start.AddSeconds(30)) == TimeSpan.Zero, "slow play fully drains");
    }

    static void CheckEndTurnDeadline(bool useServerAi)
    {
        var session = new BattleSession("offline-pvp-delay-" + Guid.NewGuid().ToString("N"), useServerAi,
            new RandomFirstPlayerSelector(new FixedRandom(0)));
        var a = new BattleClientConnection("offline-a", new NullSocket()) { PlayerToken = "a" };
        var b = new BattleClientConnection("offline-b", new NullSocket()) { PlayerToken = "b" };
        a.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin", 33));
        b.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin", 33));
        Require(session.TryAddConnection(a, out _) && (useServerAi || session.TryAddConnection(b, out _)) &&
                session.TryStartBattleIfReady(out _), "fixture must start");
        session.ApplyCommand(new Command { ActorId = Seat.Player, CommandType = CommandType.PassMulligan });
        if (!useServerAi) session.ApplyCommand(new Command { ActorId = Seat.AI, CommandType = CommandType.PassMulligan });

        var flow = (BattleFlowController)typeof(BattleSession).GetField("_battleFlowController", Hidden)!.GetValue(session)!;
        var active = flow.CurrentBattleState!.ActivePlayerId == PlayerId.Player ? Seat.Player : Seat.AI;

        // Two spells just before ending the turn: the watcher's screen trails by about 6 s.
        var backlog = typeof(BattleSession).GetField("_pvpPresentationBacklog", Hidden)!.GetValue(session)!;
        var now = DateTimeOffset.UtcNow;
        Add(backlog, now, BattleEventType.SpellCast, active);
        Add(backlog, now, BattleEventType.SpellCast, active);
        if (useServerAi)
        {
            // Whoever moves first, the handover delay in a server AI battle is always zero (own estimate there).
            var delay = (TimeSpan)typeof(BattleSession).GetMethod("TakePvpPresentationDelayLocked", Hidden)!.Invoke(session, null)!;
            Require(delay == TimeSpan.Zero, $"server AI battles keep their own estimate (got {delay.TotalSeconds:0.00} s)");
            return;
        }

        var before = DateTimeOffset.UtcNow;
        session.ApplyCommand(new Command { ActorId = active, CommandType = CommandType.EndTurn, ExpectedTurnNumber = flow.CurrentBattleState.TurnNumber });
        var deadline = (DateTimeOffset)typeof(BattleSession).GetField("_turnTimerDeadlineUtc", Hidden)!.GetValue(session)!;
        var extra = (deadline - before).TotalSeconds - 73.0;
        Require(extra > 5.0 && extra < 6.5, $"next PvP deadline should be about 6 s later (extra {extra:0.00} s)");
    }

    static double Estimate(Seat actor, params BattleEventDto[] events) =>
        (double)BacklogType.GetMethod("EstimateSeconds", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { events.ToList(), actor })!;

    static void Add(object backlog, DateTimeOffset now, BattleEventType type, Seat actor = Seat.AI) =>
        BacklogType.GetMethod("Add", Hidden)!.Invoke(backlog, new object[] { new List<BattleEventDto> { Event(type, actor) }, actor, now });

    static TimeSpan Take(object backlog, DateTimeOffset now) =>
        (TimeSpan)BacklogType.GetMethod("Take", Hidden)!.Invoke(backlog, new object[] { now })!;

    static BattleEventDto Event(BattleEventType type, Seat source) => new() { EventType = type, SourceOwnerId = source };

    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    sealed class FixedRandom(int first) : Random { public override int Next(int maxValue) => first; }

    sealed class NullSocket : WebSocket
    {
        public override WebSocketState State => WebSocketState.Open;
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override string? SubProtocol => null;
        public override void Abort() { }
        public override void Dispose() { }
        public override Task CloseAsync(WebSocketCloseStatus status, string? reason, CancellationToken token) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus status, string? reason, CancellationToken token) => Task.CompletedTask;
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> bytes, CancellationToken token) => throw new NotSupportedException();
        public override Task SendAsync(ArraySegment<byte> bytes, WebSocketMessageType type, bool endOfMessage, CancellationToken token) => Task.CompletedTask;
    }
}
