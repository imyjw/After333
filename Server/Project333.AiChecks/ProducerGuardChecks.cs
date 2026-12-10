using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// CC-20261210-08: with one guard for several producers, the AI guards the one whose loss costs most (output, needed
// resource, HP), and treats a Nuclear Power Plant's blast situationally. Real shared rules resolve every command.
internal static class ProducerGuardChecks
{
    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        var failures = new List<string>();

        // 1. Reported case: the master guards the Inn (Qi 1); the Caravan (Gold 3) behind an empty front tile.
        foreach (var feature in new[] { true, false })
        {
            var guarded = Play(provider, model, feature, "MerchantCaravan", 23, aiSmallUnits: 0, enemyCount: 2, enemyHp: 50, out var log);
            Console.WriteLine($"  Inn vs Caravan ({(feature ? "on " : "off")}): {string.Join(" -> ", log)} | master guards {guarded}");
            if (feature && guarded != "MerchantCaravan")
                failures.Add("The master kept guarding the Inn instead of the Gold 3 Caravan: " + string.Join(" -> ", log));
        }

        // 2. Nuclear Power Plant whose blast (30 to every occupant) would wipe three 30 HP enemies and spare the AI:
        //    not worth guarding over the Inn.
        var invite = Play(provider, model, true, "NuclearPowerPlant", 30, aiSmallUnits: 0, enemyCount: 3, enemyHp: 30, out var inviteLog);
        Console.WriteLine($"  Nuclear plant, blast favours AI: {string.Join(" -> ", inviteLog)} | master guards {invite}");
        if (invite == "NuclearPowerPlant")
            failures.Add("The master moved to guard a Nuclear Power Plant whose destruction favours the AI: " + string.Join(" -> ", inviteLog));

        // 3. Same plant when its blast would mostly hit the AI's own small units: guard it over the Inn.
        var protect = Play(provider, model, true, "NuclearPowerPlant", 30, aiSmallUnits: 3, enemyCount: 1, enemyHp: 80, out var protectLog);
        Console.WriteLine($"  Nuclear plant, blast hurts AI: {string.Join(" -> ", protectLog)} | master guards {protect}");
        if (protect != "NuclearPowerPlant")
            failures.Add("The master did not guard a Nuclear Power Plant whose destruction would hurt the AI most: " + string.Join(" -> ", protectLog));

        if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
        Console.WriteLine("PASS ProducerGuard: guard follows producer output/need/HP; Nuclear plant guarded only when its blast would hurt the AI.");
    }

    // Master on (1,0) guards the Inn on (1,1); the second producer stands on (3,1) with (3,0) empty.
    private static string Play(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool feature, string secondProducer, int secondHp,
        int aiSmallUnits, int enemyCount, int enemyHp, out List<string> log)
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
        state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
        state.Player.Hand.Add("Goblin");
        state.AIBoard.Move(new TileCoord(2, 1), new TileCoord(1, 0));
        state.AIBoard.Place(new TileCoord(1, 1), new BuildingState("ai-inn", "Inn", PlayerId.AI, new TileCoord(1, 1), canAttack: false, attack: 0,
            maxHp: 23, turnStartResourceGain: new ResourceSet(0, 1, 0, 0), damageType: DamageType.None));
        var gain = secondProducer == "MerchantCaravan" ? new ResourceSet(0, 0, 0, 3) : new ResourceSet(0, 0, 3, 0);
        state.AIBoard.Place(new TileCoord(3, 1), new BuildingState("ai-second", secondProducer, PlayerId.AI, new TileCoord(3, 1), canAttack: false,
            attack: 0, maxHp: secondHp, turnStartResourceGain: gain, damageType: DamageType.None));
        foreach (var coord in new[] { new TileCoord(0, 1), new TileCoord(4, 1), new TileCoord(2, 1) }.Take(aiSmallUnits))
        {
            var unit = new UnitState($"ai-small-{coord.Column}", "Goblin", PlayerId.AI, coord, AttackType.Melee, 10, 20, false, false, 0);
            unit.HasSummoningSickness = false;
            state.AIBoard.Place(coord, unit);
        }
        foreach (var column in new[] { 1, 3, 0 }.Take(enemyCount))
        {
            var coord = new TileCoord(column, 0);
            state.PlayerBoard.Place(coord, new UnitState($"enemy-{column}", "Orge", PlayerId.Player, coord, AttackType.Melee, 30, enemyHp, true, false, 0));
        }

        var options = AiSearchOptions.CreatePhaseTwoNeural(model);
        options.PrioritizeProducersByOutput = feature;
        var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
        log = new List<string>();
        for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) { log.Add("end turn"); break; }
            log.Add(command is MoveOccupantCommand m ? $"move {m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}" : command.GetType().Name);
            var random = new Random(41);
            new BattleCommandProcessor(new PlayCardService(provider), new SpellService(provider), new MoveService(),
                    new AttackService(new TargetingService(), random.Next), new EndTurnService(random))
                .Execute(state, PlayerId.AI, command);
        }
        var master = state.AI.Master.Position;
        if (master.Row != 0) return "none";
        return state.AIBoard.GetOccupant(new TileCoord(master.Column, 1))?.CardId ?? "none";
    }
}
