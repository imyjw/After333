using System.Net.WebSockets;
using System.Reflection;
using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Command = Project333.PvpServer.Messages.ClientBattleCommandMessage;
using CommandType = Project333.PvpServer.Messages.OnlineBattleCommandType;
using Seat = Project333.PvpServer.Messages.PlayerIdDto;

// CC-20261219-06: two timeouts in a row without any action give that player 10 s turns; acting again restores 73 s.
// Offline: a real BattleSession with two connections, deadlines moved into the past; no network, DB or AI search.
internal static class IdleTurnChecks
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Run()
    {
        var failures = new List<string>();
        var passed = 0;
        foreach (var (name, check) in new (string, Action)[]
                 {
                     ("two idle timeouts shorten the next turns to 10 s", TwoIdleTimeoutsShortenTurns),
                     ("acting during a short turn restores 73 s at once", ActingRestoresNormalTurn),
                     ("a timeout after acting does not count", TimeoutAfterActingDoesNotCount),
                     ("the opponent's turns stay normal", OpponentUnaffected),
                 })
        {
            try { check(); passed++; Console.WriteLine("PASS idle turn " + name); }
            catch (Exception error) { failures.Add(name + ": " + error.Message); Console.WriteLine("FAIL idle turn " + failures[^1]); }
        }
        Console.WriteLine($"Idle turn checks: {passed}/4 passed.");
        if (failures.Count > 0) Environment.ExitCode = 1;
    }

    sealed class Fixture
    {
        public readonly BattleSession Session;
        public Fixture()
        {
            Session = new BattleSession("offline-idle-" + Guid.NewGuid().ToString("N"), false,
                new RandomFirstPlayerSelector(new FixedRandom(0)));
            var a = new BattleClientConnection("offline-a", new NullSocket()) { PlayerToken = "a" };
            var b = new BattleClientConnection("offline-b", new NullSocket()) { PlayerToken = "b" };
            a.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin", 33));
            b.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin", 33));
            Require(Session.TryAddConnection(a, out _) && Session.TryAddConnection(b, out _) && Session.TryStartBattleIfReady(out _), "Fixture must start.");
            Session.ApplyCommand(new Command { ActorId = Seat.Player, CommandType = CommandType.PassMulligan });
            Session.ApplyCommand(new Command { ActorId = Seat.AI, CommandType = CommandType.PassMulligan });
        }

        BattleState State => ((BattleFlowController)typeof(BattleSession).GetField("_battleFlowController", Hidden)!.GetValue(Session)!).CurrentBattleState!;
        public PlayerId Active => State.ActivePlayerId;
        public int TurnNumber => State.TurnNumber;
        static Seat ToSeat(PlayerId id) => id == PlayerId.Player ? Seat.Player : Seat.AI;

        public double TurnLengthSeconds
        {
            get
            {
                var start = (DateTimeOffset)typeof(BattleSession).GetField("_turnTimerStartUtc", Hidden)!.GetValue(Session)!;
                var deadline = (DateTimeOffset)typeof(BattleSession).GetField("_turnTimerDeadlineUtc", Hidden)!.GetValue(Session)!;
                return Math.Round((deadline - start).TotalSeconds, 1);
            }
        }

        public int ViewDurationSeconds
        {
            get
            {
                var view = new Project333.Runtime.Application.Online.BattleStateViewDto();
                typeof(BattleSession).GetMethod("ApplyTurnTimer", Hidden)!.Invoke(Session, new object[] { view });
                return view.TurnTimerDurationSeconds;
            }
        }

        // Moves the deadline into the past and lets the production timeout path end the turn.
        public void TimeOut()
        {
            typeof(BattleSession).GetField("_turnTimerDeadlineUtc", Hidden)!.SetValue(Session, DateTimeOffset.UtcNow.AddSeconds(-1));
            Require(Session.TryGetCurrentTurnTimer(out var seat, out var version, out var deadline), "Timer missing.");
            Require(Session.TryCreateTurnTimeoutEnvelope(seat, version, deadline, out _), "Timeout did not end the turn.");
        }

        public void EndTurn() =>
            Session.ApplyCommand(new Command { ActorId = ToSeat(Active), CommandType = CommandType.EndTurn, ExpectedTurnNumber = TurnNumber });

        // A command that the rules reject still shows the player is there.
        public void TryInvalidAttack()
        {
            try
            {
                Session.ApplyCommand(new Command
                {
                    ActorId = ToSeat(Active), CommandType = CommandType.Attack, ExpectedTurnNumber = TurnNumber,
                    SourceCoord = new Project333.PvpServer.Messages.TileCoordDto { Column = 4, Row = 0 },
                    TargetCoord = new Project333.PvpServer.Messages.TileCoordDto { Column = 4, Row = 0 }
                });
            }
            catch (Exception) { }
        }
    }

    static void TwoIdleTimeoutsShortenTurns()
    {
        var f = new Fixture();
        var idle = f.Active;
        Require(f.TurnLengthSeconds == 73, "Normal turn first.");
        f.TimeOut(); f.EndTurn();
        Require(f.Active == idle && f.TurnLengthSeconds == 73, "One idle timeout keeps 73 s.");
        f.TimeOut(); f.EndTurn();
        Require(f.Active == idle, "Back to the idle player.");
        Require(f.TurnLengthSeconds == 10, $"Two idle timeouts give 10 s, got {f.TurnLengthSeconds}.");
        Require(f.ViewDurationSeconds == 10, $"State view reports the 10 s turn, got {f.ViewDurationSeconds}.");
        f.TimeOut(); f.EndTurn();
        Require(f.TurnLengthSeconds == 10, "Stays short while still idle.");
    }

    static void ActingRestoresNormalTurn()
    {
        var f = new Fixture();
        var idle = f.Active;
        f.TimeOut(); f.EndTurn(); f.TimeOut(); f.EndTurn();
        Require(f.Active == idle && f.TurnLengthSeconds == 10, "Short turn set up.");
        Require(f.Session.TryGetCurrentTurnTimer(out _, out var shortVersion, out _), "Timer missing.");
        f.TryInvalidAttack();
        Require(f.TurnLengthSeconds == 73, $"The current turn goes back to 73 s, got {f.TurnLengthSeconds}.");
        Require(f.Session.TryGetCurrentTurnTimer(out _, out var restoredVersion, out _) && restoredVersion != shortVersion,
            "The pending 10 s timeout must be invalidated.");
        Require(f.Session.GetIdleTimeoutStreak(idle) == 0, "Streak cleared.");
        f.EndTurn(); f.EndTurn();
        Require(f.Active == idle && f.TurnLengthSeconds == 73, "Later turns are normal too.");
    }

    static void TimeoutAfterActingDoesNotCount()
    {
        var f = new Fixture();
        var slow = f.Active;
        f.TimeOut(); f.EndTurn();
        f.TryInvalidAttack(); f.TimeOut(); f.EndTurn();
        Require(f.Active == slow && f.TurnLengthSeconds == 73, "Acting then timing out is a slow turn, not an idle one.");
        Require(f.Session.GetIdleTimeoutStreak(slow) == 0, "Streak reset by the action.");
    }

    static void OpponentUnaffected()
    {
        var f = new Fixture();
        var idle = f.Active;
        f.TimeOut(); f.EndTurn(); f.TimeOut();
        Require(f.Active != idle && f.TurnLengthSeconds == 73, "The other player's turn stays 73 s.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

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
