using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// CC-20261209-07: the AI infers the opponent's hidden trap from public resources and leads with expendable
// attackers/summons. Real shared rules resolve every command, including the armed trap; no server or database.
internal static class TrapInferenceChecks
{
    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();

        // 1. The reported example: opponent Power 2 + Gold 2 with one hidden trap (here Reactive Armour).
        //    Payable candidates: Iron Dome, Reactive Armour (Power 4), Mirror Field, Rebounding Qi, Summon Trap.
        var withInference = PlayAttackTurn(provider, model, inferTraps: true, armedTrap: "ExplosiveReactiveArmour", out var ruledOut);
        var withoutInference = PlayAttackTurn(provider, model, inferTraps: false, armedTrap: "ExplosiveReactiveArmour", out _);
        Console.WriteLine($"  Trap inference ON : {string.Join(" -> ", withInference)}");
        Console.WriteLine($"  Trap inference OFF: {string.Join(" -> ", withoutInference)}");
        Console.WriteLine($"  Ruled out before the trap fired: {string.Join(", ", ruledOut.OrderBy(x => x))}");
        Require(withInference.Count > 0 && withInference[0].StartsWith("attack SkeletonArcher", StringComparison.Ordinal),
            "With a payable Iron Dome / Mirror Field / Rebounding Qi the first master attack must be the expendable Skeleton Archer.");
        var tankIndex = withInference.FindIndex(x => x.StartsWith("attack Tank", StringComparison.Ordinal));
        Require(tankIndex > 0, "The Tank must still attack after the probe ruled out the traps that destroy or hurt it.");
        Require(ruledOut.Contains("IronDome") && ruledOut.Contains("TrapMirrorField") && ruledOut.Contains("ReboundingQi"),
            "A ranged master attack that did not set off the trap rules out Iron Dome, Mirror Field and Rebounding Qi.");
        var golemIndex = withInference.FindIndex(x => x.StartsWith("attack Golem", StringComparison.Ordinal));
        Require(golemIndex > tankIndex, "The cheap Golem takes the remaining melee risk (Reactive Armour) after the Tank.");

        // 1b. Same board, but the hidden trap really is Iron Dome: the Archer probe sets it off, then the Tank is safe.
        var ironDome = PlayAttackTurn(provider, model, inferTraps: true, armedTrap: "IronDome", out _);
        Console.WriteLine($"  Iron Dome armed   : {string.Join(" -> ", ironDome)}");
        Require(ironDome.Count > 0 && ironDome[0].StartsWith("attack SkeletonArcher", StringComparison.Ordinal) &&
                ironDome[0].EndsWith("[trap fired]", StringComparison.Ordinal),
            "The expendable Skeleton Archer must be the one that sets off Iron Dome.");
        Require(ironDome.Any(x => x.StartsWith("attack Tank", StringComparison.Ordinal) && !x.EndsWith("[trap fired]", StringComparison.Ordinal)),
            "After the probe consumed Iron Dome the Tank attacks safely.");

        // 2. Summon order: only Summon Trap is payable (Gold 1, 20 Physical to the summoned unit). The Troll (60 HP,
        //    10 physical defense) shrugs it off for 10, while the Goblin (20 HP) would die, so the Troll goes first.
        var summons = PlaySummonTurn(provider, model, inferTraps: true);
        var summonsOff = PlaySummonTurn(provider, model, inferTraps: false);
        Console.WriteLine($"  Summon order ON : {string.Join(" -> ", summons)}");
        Console.WriteLine($"  Summon order OFF: {string.Join(" -> ", summonsOff)}");
        Require(summons.Count >= 2 && summons[0].Contains("Troll", StringComparison.Ordinal),
            "With a payable Summon Trap the unit that survives its 20 damage (Troll) is summoned before the Goblin it would kill.");

        Console.WriteLine("PASS TrapInference: payable-trap candidates from public resources, expendable probe first, ruled-out memory, trap-resistant summon first.");
    }

    private static List<string> PlayAttackTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool inferTraps,
        string armedTrap, out IReadOnlyCollection<string> ruledOut)
    {
        var state = CreateState();
        state.Player.Resources.Add(new ResourceSet(0, 0, 2, 2));
        Arm(state, provider, armedTrap);
        Place(state, new UnitState("ai-tank", "Tank", PlayerId.AI, new TileCoord(0, 1), AttackType.Ranged, 60, 60, true, true, 2,
            physicalDefense: 10));
        Place(state, new UnitState("ai-archer", "SkeletonArcher", PlayerId.AI, new TileCoord(1, 1), AttackType.Ranged, 10, 3, true, false, 0));
        Place(state, new UnitState("ai-golem", "Golem", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 20, 20, true, false, 0,
            physicalDefense: 3));
        state.AI.Master.RemainingAttacksThisTurn = 1;
        var planner = CreatePlanner(provider, model, inferTraps);
        var log = new List<string>();
        var snapshot = new List<string>();
        for (var step = 0; step < 8 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            // The memory empties once no hidden trap is left, so keep the latest non-empty snapshot.
            if (planner.RuledOutTrapCardIds.Count > 0) snapshot = planner.RuledOutTrapCardIds.ToList();
            if (command is EndTurnCommand) break;
            log.Add(Describe(state, command));
            var trapsBefore = state.GetArmedTrapCount(PlayerId.Player);
            Execute(state, provider, command);
            if (state.GetArmedTrapCount(PlayerId.Player) < trapsBefore) log[log.Count - 1] += " [trap fired]";
        }
        ruledOut = snapshot;
        return log;
    }

    private static List<string> PlaySummonTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool inferTraps)
    {
        var state = CreateState();
        state.Player.Resources.Add(new ResourceSet(0, 0, 0, 1));
        Arm(state, provider, "SummonTrap");
        state.AI.Hand.Add("Goblin");
        state.AI.Hand.Add("Troll");
        state.AI.Resources.Add(new ResourceSet(8, 0, 0, 0));
        var planner = CreatePlanner(provider, model, inferTraps);
        var log = new List<string>();
        for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) break;
            log.Add(Describe(state, command));
            Execute(state, provider, command);
        }
        return log;
    }

    private static AiDecisionService CreatePlanner(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool inferTraps)
    {
        var options = AiSearchOptions.CreatePhaseTwoNeural(model);
        options.InferHiddenTrapRisk = inferTraps;
        return new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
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
        state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
        state.Player.Hand.Add("Goblin");
        return state;
    }

    private static void Arm(BattleState state, ICardDefinitionProvider provider, string cardId)
    {
        var definition = (TrapSpellCardDefinition)provider.GetRequired(cardId);
        state.ArmedTraps.Add(new ArmedTrapState("player-trap-" + cardId, PlayerId.Player, cardId,
            definition.TriggerType, definition.EffectType, definition.ActivationCost, 11, 0, false, definition.Damage));
    }

    private static void Place(BattleState state, UnitState unit)
    {
        unit.HasSummoningSickness = false;
        unit.RemainingAttacksThisTurn = 1;
        state.AIBoard.Place(unit.Position, unit);
    }

    private static void Execute(BattleState state, ICardDefinitionProvider provider, IBattleCommand command)
    {
        var random = new Random(41);
        new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(new TargetingService(), random.Next),
                new EndTurnService(random))
            .Execute(state, PlayerId.AI, command);
    }

    private static string Describe(BattleState state, IBattleCommand command) => command switch
    {
        AttackCommand a => $"attack {state.AIBoard.GetOccupant(a.AttackerCoord)?.CardId ?? "?"}->{TargetName(state, a.TargetCoord)}",
        PlayUnitCardCommand u => $"summon {u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
        MoveOccupantCommand m => $"move {m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}",
        _ => command.GetType().Name
    };

    private static string TargetName(BattleState state, TileCoord coord)
    {
        var target = state.PlayerBoard.GetOccupant(coord);
        return target is MasterState ? "Master" : target?.CardId ?? "?";
    }

    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
