using System.Net.WebSockets;
using System.Reflection;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Messages;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Command = Project333.PvpServer.Messages.ClientBattleCommandMessage;
using CommandType = Project333.PvpServer.Messages.OnlineBattleCommandType;
using Seat = Project333.PvpServer.Messages.PlayerIdDto;
using Tile = Project333.PvpServer.Messages.TileCoordDto;

// CC-20261219-11: the opponent-intent relay of a battle between two people (presentation only).
// Offline: a real BattleSession with two connections; no network, DB or AI search.
internal static class OpponentIntentRelayChecks
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Run()
    {
        var failures = new List<string>();
        var passed = 0;
        var checks = new (string, Action)[]
        {
            ("a selected hand card reaches only the opponent, as a slot index without the card", HandSelectRelaysSlotOnly),
            ("a unit card never shows a target (no summon tile)", UnitCardAimShowsNoTile),
            ("a targeted spell shows its tile; a tile off the board does not", TargetedSpellShowsTile),
            ("a trap never shows a target", TrapShowsNoTile),
            ("untargeted spells (EMP, Earthquake) never show a target", UntargetedSpellShowsNoTile),
            ("arrows only from the player whose turn it is; a hand card lift from either", OnlyActingPlayerAims),
            ("a summon aim needs the sender's own summon at the source", UnitAimNeedsOwnSummon),
            ("reading a summon relays from either player; an empty tile does not", InspectNeedsSummon),
            ("older, stale-turn and unsupported relays are dropped; None clears", DropsOldStaleAndUnsupported),
            ("about 10 a second per player", RateLimited),
            ("battles against the server AI relay nothing", NoRelayAgainstServerAi),
            ("every server message announces the relay to apps", EveryMessageAnnouncesSupport),
        };
        foreach (var (name, check) in checks)
        {
            try { check(); passed++; Console.WriteLine("PASS opponent intent " + name); }
            catch (Exception error) { failures.Add(name + ": " + error.Message); Console.WriteLine("FAIL opponent intent " + failures[^1]); }
        }

        Console.WriteLine($"Opponent intent relay checks: {passed}/{checks.Length} passed.");
        if (failures.Count > 0) Environment.ExitCode = 1;
    }

    sealed class Fixture
    {
        public readonly BattleSession Session;
        public readonly BattleClientConnection A;
        public readonly BattleClientConnection B;
        long _revision;

        public Fixture(string deckCardId, bool serverAi = false, bool bSupportsIntent = true)
        {
            Session = new BattleSession("offline-intent-" + Guid.NewGuid().ToString("N"), serverAi,
                new RandomFirstPlayerSelector(new FixedRandom(0)));
            A = new BattleClientConnection("offline-a", new NullSocket()) { PlayerToken = "a", SupportsOpponentIntent = true };
            B = new BattleClientConnection("offline-b", new NullSocket()) { PlayerToken = "b", SupportsOpponentIntent = bSupportsIntent };
            A.PlayerDeckCardIds.AddRange(Enumerable.Repeat(deckCardId, 33));
            B.PlayerDeckCardIds.AddRange(Enumerable.Repeat(deckCardId, 33));
            Require(Session.TryAddConnection(A, out _), "A joins.");
            if (!serverAi) Require(Session.TryAddConnection(B, out _), "B joins.");
            Require(Session.TryStartBattleIfReady(out _), "Fixture must start.");
            Session.ApplyCommand(new Command { ActorId = Seat.Player, CommandType = CommandType.PassMulligan });
            if (!serverAi) Session.ApplyCommand(new Command { ActorId = Seat.AI, CommandType = CommandType.PassMulligan });
        }

        public BattleState State => ((BattleFlowController)typeof(BattleSession).GetField("_battleFlowController", Hidden)!.GetValue(Session)!).CurrentBattleState!;
        public BattleClientConnection Acting => SeatOf(A) == State.ActivePlayerId ? A : B;
        public BattleClientConnection Waiting => ReferenceEquals(Acting, A) ? B : A;
        public static PlayerId SeatOf(BattleClientConnection c) => c.AssignedSeatId == Seat.Player ? PlayerId.Player : PlayerId.AI;
        public string HandRuntimeId(BattleClientConnection c, int slot) => State.GetPlayer(SeatOf(c)).Hand.Cards[slot].RuntimeId;

        public OpponentIntentDto Intent(OpponentIntentKind kind, string? hand = null, Tile? source = null, Seat owner = Seat.Player,
            Tile? target = null, int? turn = -1, long? revision = null) => new()
        {
            Kind = kind, HandCardRuntimeId = hand, SourceCoord = source, TargetOwnerId = owner, TargetCoord = target,
            ExpectedTurnNumber = turn == -1 ? State.TurnNumber : turn, Revision = revision ?? ++_revision
        };

        public bool Relay(BattleClientConnection sender, OpponentIntentDto intent, out BattleClientConnection? recipient, out OpponentIntentDto? relayed)
        {
            var ok = Session.TryCreateOpponentIntentRelay(sender, Session.MatchId, intent, out recipient, out var envelope);
            relayed = envelope?.Intent;
            if (ok) Require(envelope!.MessageType == OnlineBattleMessageType.OpponentIntent, "Relayed as OpponentIntent.");
            return ok;
        }

        public void PlaceUnit(BattleClientConnection c, int column, int row)
        {
            var hand = State.GetPlayer(SeatOf(c)).Hand.Cards[0];
            Session.ApplyCommand(new Command
            {
                ActorId = c.AssignedSeatId, CommandType = CommandType.PlayUnitCard, ExpectedTurnNumber = State.TurnNumber,
                CardId = hand.CardId, HandCardRuntimeId = hand.RuntimeId, TargetCoord = new Tile { Column = column, Row = row }, HasTarget = true
            });
        }

        public void EndTurn() => Session.ApplyCommand(new Command
            { ActorId = Acting.AssignedSeatId, CommandType = CommandType.EndTurn, ExpectedTurnNumber = State.TurnNumber });
    }

    static Tile T(int column, int row) => new() { Column = column, Row = row };

    static void HandSelectRelaysSlotOnly()
    {
        var f = new Fixture("Goblin");
        var acting = f.Acting;
        Require(f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, f.HandRuntimeId(acting, 2)), out var to, out var relayed), "Relayed.");
        Require(ReferenceEquals(to, f.Waiting), "Only to the opponent.");
        Require(relayed!.Kind == OpponentIntentKind.HandSelect && relayed.HandSlotIndex == 2, $"Slot 2, got {relayed.Kind} {relayed.HandSlotIndex}.");
        Require(relayed.HandCardRuntimeId == null, "The hand card runtime id is never relayed.");
        Require(relayed.ExpectedTurnNumber == f.State.TurnNumber && relayed.Revision > 0, "Stamped with the turn and the relay counter.");
        Require(!f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, "not-in-hand"), out _, out _), "Unknown hand card dropped.");
    }

    static void UnitCardAimShowsNoTile()
    {
        var f = new Fixture("Goblin");
        var opponentSeat = f.Waiting.AssignedSeatId;
        Require(f.Relay(f.Acting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Acting, 0), owner: opponentSeat, target: T(2, 0)),
            out _, out var relayed), "Relayed.");
        Require(relayed!.Kind == OpponentIntentKind.HandSelect && relayed.TargetCoord == null, "A unit only lifts its card back.");
    }

    static void TargetedSpellShowsTile()
    {
        var f = new Fixture("firebolt");
        var opponentSeat = f.Waiting.AssignedSeatId;
        Require(f.Relay(f.Acting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Acting, 1), owner: opponentSeat, target: T(2, 1)),
            out _, out var relayed), "Relayed.");
        Require(relayed!.Kind == OpponentIntentKind.HandAim && relayed.HandSlotIndex == 1 && relayed.TargetOwnerId == opponentSeat &&
                relayed.TargetCoord is { Column: 2, Row: 1 }, "Lifted card back plus its target tile.");
        Require(f.Relay(f.Acting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Acting, 1), owner: opponentSeat, target: T(9, 0)),
            out _, out relayed), "Relayed.");
        Require(relayed!.Kind == OpponentIntentKind.HandSelect && relayed.TargetCoord == null, "Off the board: only the lift.");
    }

    static void TrapShowsNoTile()
    {
        var f = new Fixture("TrapReturn");
        Require(f.Relay(f.Acting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Acting, 0), owner: f.Acting.AssignedSeatId, target: T(1, 0)),
            out _, out var relayed), "Relayed.");
        Require(relayed!.Kind == OpponentIntentKind.HandSelect && relayed.TargetCoord == null, "A trap only lifts its card back.");
    }

    static void UntargetedSpellShowsNoTile()
    {
        foreach (var cardId in new[] { "EMP", "Earthquake" })
        {
            var f = new Fixture(cardId);
            Require(f.Relay(f.Acting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Acting, 0), owner: f.Waiting.AssignedSeatId, target: T(2, 0)),
                out _, out var relayed), cardId + " relayed.");
            Require(relayed!.Kind == OpponentIntentKind.HandSelect && relayed.TargetCoord == null, cardId + " only lifts its card back.");
        }
    }

    static void OnlyActingPlayerAims()
    {
        var f = new Fixture("Goblin");
        Require(f.Relay(f.Waiting, f.Intent(OpponentIntentKind.HandSelect, f.HandRuntimeId(f.Waiting, 1)), out var to, out var lifted) &&
                ReferenceEquals(to, f.Acting) && lifted!.Kind == OpponentIntentKind.HandSelect && lifted.HandSlotIndex == 1,
            "The waiting player's hand card lift reaches the acting player.");
        Require(f.Relay(f.Waiting, f.Intent(OpponentIntentKind.HandAim, f.HandRuntimeId(f.Waiting, 1), owner: f.Acting.AssignedSeatId, target: T(2, 0)),
                out _, out var aimed) && aimed!.Kind == OpponentIntentKind.HandSelect && aimed.TargetCoord == null,
            "Off turn, an aim becomes only the lift.");
        Require(!f.Relay(f.Waiting, f.Intent(OpponentIntentKind.UnitAim, source: T(2, 1), owner: f.Acting.AssignedSeatId, target: T(2, 1)), out _, out _),
            "The waiting player's summon aim is dropped.");
    }

    static void UnitAimNeedsOwnSummon()
    {
        var f = new Fixture("Goblin");
        var acting = f.Acting;
        var opponentSeat = f.Waiting.AssignedSeatId;
        Require(!f.Relay(acting, f.Intent(OpponentIntentKind.UnitAim, source: T(0, 0), owner: opponentSeat, target: T(2, 0)), out _, out _),
            "No summon at the source: dropped.");
        f.PlaceUnit(acting, 0, 0);
        Require(f.Relay(acting, f.Intent(OpponentIntentKind.UnitAim, source: T(0, 0), owner: opponentSeat, target: T(2, 0)), out var to, out var relayed),
            "Relayed once the summon is there.");
        Require(ReferenceEquals(to, f.Waiting) && relayed!.Kind == OpponentIntentKind.UnitAim &&
                relayed.SourceCoord is { Column: 0, Row: 0 } && relayed.TargetCoord is { Column: 2, Row: 0 } && relayed.TargetOwnerId == opponentSeat,
            "Arrow from the summon to the tile.");
    }

    static void InspectNeedsSummon()
    {
        var f = new Fixture("Goblin");
        var acting = f.Acting;
        f.PlaceUnit(acting, 3, 0);
        var waiting = f.Waiting;
        Require(f.Relay(waiting, f.Intent(OpponentIntentKind.Inspect, owner: acting.AssignedSeatId, target: T(3, 0)), out var to, out var relayed),
            "The waiting player reading a summon is relayed.");
        Require(ReferenceEquals(to, acting) && relayed!.Kind == OpponentIntentKind.Inspect && relayed.TargetCoord is { Column: 3, Row: 0 },
            "To the acting player, at that summon.");
        Require(!f.Relay(waiting, f.Intent(OpponentIntentKind.Inspect, owner: acting.AssignedSeatId, target: T(4, 1)), out _, out _),
            "An empty tile is dropped.");
    }

    static void DropsOldStaleAndUnsupported()
    {
        var f = new Fixture("Goblin");
        var acting = f.Acting;
        var hand = f.HandRuntimeId(acting, 0);
        Require(f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, hand, revision: 5), out _, out _), "Revision 5 relayed.");
        Require(!f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, hand, revision: 4), out _, out _), "Revision 4 dropped.");
        Require(!f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, hand, turn: f.State.TurnNumber - 1, revision: 6), out _, out _),
            "A previous turn's intent dropped.");
        Require(f.Relay(acting, f.Intent(OpponentIntentKind.None, revision: 7), out _, out var cleared) && cleared!.Kind == OpponentIntentKind.None,
            "None clears.");

        var old = new Fixture("Goblin", bSupportsIntent: false);
        if (!ReferenceEquals(old.Acting, old.A)) old.EndTurn();
        Require(ReferenceEquals(old.Acting, old.A), "A is acting.");
        Require(!old.Relay(old.A, old.Intent(OpponentIntentKind.HandSelect, old.HandRuntimeId(old.A, 0)), out _, out _),
            "An app that did not declare support never receives intents.");
    }

    static void RateLimited()
    {
        var f = new Fixture("Goblin");
        var acting = f.Acting;
        var relayedCount = 0;
        for (var i = 0; i < 40; i++)
            if (f.Relay(acting, f.Intent(OpponentIntentKind.HandSelect, f.HandRuntimeId(acting, i % 3)), out _, out _)) relayedCount++;
        Require(relayedCount <= BattleSession.OpponentIntentBurst + 2, $"Burst capped, got {relayedCount}.");
        Require(relayedCount >= BattleSession.OpponentIntentBurst - 1, $"The burst itself goes through, got {relayedCount}.");
    }

    static void NoRelayAgainstServerAi()
    {
        var f = new Fixture("Goblin", serverAi: true);
        Require(!f.Session.TryCreateOpponentIntentRelay(f.A, f.Session.MatchId,
            new OpponentIntentDto { Kind = OpponentIntentKind.Inspect, Revision = 1 }, out _, out _), "Nothing to relay to.");
    }

    // CC-20261219-12: apps send intents only after the server says it relays them; older servers never do.
    static void EveryMessageAnnouncesSupport()
    {
        var socket = new CapturingSocket();
        var connection = new BattleClientConnection("offline-capture", socket);
        var options = new System.Text.Json.JsonSerializerOptions();
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        connection.SendEnvelopeAsync(() => new OnlineBattleEnvelope { MessageType = OnlineBattleMessageType.KeepAlive }, options, CancellationToken.None)
            .GetAwaiter().GetResult();
        Require(socket.LastText.Contains("\"SupportsOpponentIntent\":true"), "KeepAlive carries SupportsOpponentIntent=true, got " + socket.LastText);
    }

    sealed class CapturingSocket : WebSocket
    {
        public string LastText = string.Empty;
        public override WebSocketState State => WebSocketState.Open;
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override string? SubProtocol => null;
        public override void Abort() { }
        public override void Dispose() { }
        public override Task CloseAsync(WebSocketCloseStatus status, string? reason, CancellationToken token) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus status, string? reason, CancellationToken token) => Task.CompletedTask;
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> bytes, CancellationToken token) => throw new NotSupportedException();
        public override Task SendAsync(ArraySegment<byte> bytes, WebSocketMessageType type, bool endOfMessage, CancellationToken token)
        {
            LastText = System.Text.Encoding.UTF8.GetString(bytes.Array!, bytes.Offset, bytes.Count);
            return Task.CompletedTask;
        }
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
