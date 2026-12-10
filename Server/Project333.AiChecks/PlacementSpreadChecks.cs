using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// CC-20261210-07: the AI accounts for enemy Piercing (a fragile unit behind an attacked occupant dies to the opposite-row
// packet). The area-card spread from the same task was rolled back on request. Real shared rules resolve every command.
internal static class PlacementSpreadChecks
{
    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        var failures = new List<string>();

        // 1. Reported case: AI master on the front row, a 3 HP Huashan disciple right behind it, enemy Unicorn (Piercing) ready.
        foreach (var feature in new[] { true, false })
        {
            var log = PlayPiercingTurn(provider, model, feature, out var masterColumn, out var discipleColumn, out var discipleAttacked);
            Console.WriteLine($"  Piercing ({(feature ? "on " : "off")}): {string.Join(" -> ", log)} | master col={masterColumn} disciple col={discipleColumn} attacked={discipleAttacked}");
            if (feature && discipleColumn == masterColumn && !discipleAttacked)
                failures.Add("The 3 HP disciple stayed behind the master in front of a ready Piercing Unicorn: " + string.Join(" -> ", log));
        }

        if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
        Console.WriteLine("PASS PlacementSpread: fragile unit leaves the enemy Piercing line (area-card spread rolled back on request).");
    }

    private static List<string> PlayPiercingTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool feature,
        out int masterColumn, out int discipleColumn, out bool discipleAttacked)
    {
        var state = CreateState();
        state.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
        var disciple = new UnitState("ai-disciple", "Huashan_1st_Disciple", PlayerId.AI, new TileCoord(2, 1), AttackType.Melee, 20, 3, true, false, 0,
            hasPiercing: true);
        disciple.HasSummoningSickness = false;
        disciple.RemainingAttacksThisTurn = 1;
        state.AIBoard.Place(disciple.Position, disciple);
        var unicorn = new UnitState("enemy-unicorn", "Unicorn", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 20, 30, true, false, 0,
            hasPiercing: true);
        state.PlayerBoard.Place(unicorn.Position, unicorn);
        var log = Run(provider, model, state, feature, out discipleAttacked);
        masterColumn = state.AI.Master.Position.Column;
        var after = state.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "ai-disciple");
        discipleColumn = after?.Position.Column ?? -1;
        return log;
    }

    private static BattleState CreateState()
    {
        var deck = Enumerable.Repeat("Goblin", 20).ToArray();
        var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.AI));
        state.SetPhase(PhaseType.Main);
        foreach (var player in new[] { state.Player, state.AI })
        {
            foreach (var id in player.Hand.CardIds.ToArray()) player.Hand.Remove(id);
            player.Resources.Spend(player.Resources.Clone());
            player.Master.RemainingAttacksThisTurn = 0;
        }
        state.RestoreRuntimeState(10, PlayerId.AI, PhaseType.Main);
        state.Player.Hand.Add("Goblin");
        return state;
    }

    private static List<string> Run(ICardDefinitionProvider provider, AiNeuralValueModel? model, BattleState state, bool feature, out bool discipleAttacked)
    {
        var options = AiSearchOptions.CreatePhaseTwoNeural(model);
        options.AccountForEnemyPiercing = feature;
        var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
        var log = new List<string>();
        discipleAttacked = false;
        for (var step = 0; step < 8 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) { log.Add("end turn"); break; }
            if (command is AttackCommand attack && state.AIBoard.GetOccupant(attack.AttackerCoord)?.RuntimeId == "ai-disciple")
                discipleAttacked = true;
            log.Add(command switch
            {
                PlayUnitCardCommand u => $"unit {u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
                AttackCommand a => $"attack {state.AIBoard.GetOccupant(a.AttackerCoord)?.CardId}->{state.PlayerBoard.GetOccupant(a.TargetCoord)?.CardId ?? "?"}",
                MoveOccupantCommand m => $"move {m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}",
                _ => command.GetType().Name
            });
            var random = new Random(41);
            new BattleCommandProcessor(new PlayCardService(provider), new SpellService(provider), new MoveService(),
                    new AttackService(new TargetingService(), random.Next), new EndTurnService(random))
                .Execute(state, PlayerId.AI, command);
        }
        return log;
    }
}
