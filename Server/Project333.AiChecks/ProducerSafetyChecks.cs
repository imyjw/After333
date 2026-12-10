using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// CC-20261210-06: the AI does not place a resource producer that a visible enemy attacker it cannot stop destroys
// before the producer's first turn-start production. Real shared rules resolve every command.
internal static class ProducerSafetyChecks
{
    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        var failures = new List<string>();

        // 1. Reported case: Elf Elder (30 ranged) is ready; Mana Spring (20 HP) would die before producing.
        var exposed = Play(provider, model, "ManaPond", new ResourceSet(6, 0, 0, 0), enemy: ("ElfElder", AttackType.Ranged, 30, 25), aiRanged: null);
        Console.WriteLine($"  Mana Spring vs ready Elf Elder: {string.Join(" -> ", exposed)}");
        var exposedOff = Play(provider, model, "ManaPond", new ResourceSet(6, 0, 0, 0), enemy: ("ElfElder", AttackType.Ranged, 30, 25), aiRanged: null, feature: false);
        Console.WriteLine($"    (discount off) {string.Join(" -> ", exposedOff)}");
        if (exposed.Any(x => x.StartsWith("building ManaPond", StringComparison.Ordinal)))
            failures.Add("Mana Spring summoned into a ready Elf Elder that destroys it before it produces: " + string.Join(" -> ", exposed));

        // 2. The AI can remove the threat first (a ready 30-ranged unit kills the 25 HP Elf Elder): then the producer is safe.
        var cleared = Play(provider, model, "ManaPond", new ResourceSet(6, 0, 0, 0), enemy: ("ElfElder", AttackType.Ranged, 30, 25), aiRanged: ("ElfElder", 30, 25));
        Console.WriteLine($"  Mana Spring after killing the Elf Elder: {string.Join(" -> ", cleared)}");
        if (!cleared.Any(x => x.StartsWith("building ManaPond", StringComparison.Ordinal)))
            failures.Add("With the threat removable the producer should still be placed: " + string.Join(" -> ", cleared));

        // 3. The visible attacker cannot kill it (10 ranged vs a 20 HP Caravan): summon as usual.
        var survives = Play(provider, model, "MerchantCaravan", new ResourceSet(0, 5, 0, 0), enemy: ("ElfLongbowScout", AttackType.Ranged, 10, 20), aiRanged: null);
        Console.WriteLine($"  Caravan vs 10-ranged scout: {string.Join(" -> ", survives)}");
        if (!survives.Any(x => x.StartsWith("building MerchantCaravan", StringComparison.Ordinal)))
            failures.Add("A producer that survives the visible attacker should still be placed: " + string.Join(" -> ", survives));

        if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
        Console.WriteLine("PASS ProducerSafety: no producer into an unstoppable visible killer; still placed when it survives or the threat is removed first.");
    }

    private static List<string> Play(ICardDefinitionProvider provider, AiNeuralValueModel? model, string producer, ResourceSet resources,
        (string Id, AttackType Type, int Atk, int Hp) enemy, (string Id, int Atk, int Hp)? aiRanged, bool feature = true)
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
        var threat = new UnitState("enemy-threat", enemy.Id, PlayerId.Player, new TileCoord(3, 1), enemy.Type, enemy.Atk, enemy.Hp, true, false, 0);
        state.PlayerBoard.Place(threat.Position, threat);
        if (aiRanged.HasValue)
        {
            var shooter = new UnitState("ai-shooter", aiRanged.Value.Id, PlayerId.AI, new TileCoord(0, 1), AttackType.Ranged, aiRanged.Value.Atk, aiRanged.Value.Hp, true, false, 0);
            shooter.HasSummoningSickness = false;
            shooter.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(shooter.Position, shooter);
        }
        state.AI.Hand.Add(producer);
        state.AI.Resources.Add(resources);

        var options = AiSearchOptions.CreatePhaseTwoNeural(model);
        options.DiscountExposedFreshProducers = feature;
        var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
        var log = new List<string>();
        for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) { log.Add("end turn"); break; }
            log.Add(command switch
            {
                PlayBuildingCardCommand b => $"building {b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row}",
                PlayUnitCardCommand u => $"unit {u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
                AttackCommand a => $"attack {state.AIBoard.GetOccupant(a.AttackerCoord)?.CardId}->{state.PlayerBoard.GetOccupant(a.TargetCoord)?.CardId ?? "master"}",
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
