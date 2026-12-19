using System.Reflection;
using Project333.PvpServer.BattleSessions;
using ServerEvent = Project333.PvpServer.Messages.BattleEventDto;
using ServerEventType = Project333.PvpServer.Messages.BattleEventType;
using ServerPlayerId = Project333.PvpServer.Messages.PlayerIdDto;
using ServerTile = Project333.PvpServer.Messages.TileCoordDto;

// CC-20261219-08: the app telegraphs server-AI actions (attack arrow 0.35 s; card play lift 0.25 s plus a target
// arrow or summon tile 0.35 s). The player's turn timer compensation must include that time; card plays keep 3 s.
internal static class AiTelegraphEstimateChecks
{
    public static void Run()
    {
        var estimate = typeof(BattleSession).Assembly.GetType("Program")!
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(method => method.Name.Contains("g__EstimateServerAiPresentationDelay|"));
        double Seconds(ServerEvent e) => ((TimeSpan)estimate.Invoke(null, new object[] { new[] { e } })!).TotalSeconds;
        var failures = 0;
        void Expect(string name, ServerEvent e, double expected)
        {
            var actual = Seconds(e);
            var ok = Math.Abs(actual - expected) < 0.00001;
            if (!ok) failures++;
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")} ai telegraph estimate {name}: {actual:0.###} s (expected {expected:0.###}).");
        }

        ServerEvent Ai(ServerEventType type, bool source = false, bool target = false) => new ServerEvent
        {
            EventType = type, SourceOwnerId = ServerPlayerId.AI,
            SourceCoord = source ? new ServerTile() : null, TargetCoord = target ? new ServerTile() : null
        };

        Expect("attack without tiles (unchanged)", Ai(ServerEventType.AttackStarted), 2.25);
        Expect("attack with tiles adds its arrow", Ai(ServerEventType.AttackStarted, source: true, target: true), 2.6);
        Expect("summon keeps the 3 s card pacing", Ai(ServerEventType.CardPlayed, target: true), 3.0);
        Expect("targeted spell keeps the 3 s card pacing", Ai(ServerEventType.SpellCast, target: true), 3.0);
        Expect("untargeted spell keeps the 3 s card pacing", Ai(ServerEventType.SpellCast), 3.0);
        Expect("move (unchanged)", Ai(ServerEventType.OccupantMoved), 1.35);
        Expect("turn start (unchanged)", Ai(ServerEventType.TurnStarted), 0.1);
        Console.WriteLine($"AI telegraph estimate checks: {7 - failures}/7 passed.");
        if (failures > 0) Environment.ExitCode = 1;
    }
}
