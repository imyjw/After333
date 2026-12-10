using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// CC-20261209-08: the AI disables a melee defender's counterattack (stun/freeze) before a melee attack that would
// otherwise trade into the simultaneous counter, e.g. a hidden Assassin killing and re-hiding. Real shared rules.
internal static class CounterDisableChecks
{
    private static int LastAttackerHp;

    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        var failures = new List<string>();

        foreach (var (attackerId, attack, hp, spell, resources, targetAtk, targetHp) in new[]
        {
            ("Assassin", 25, 10, "AcupointSeal", new ResourceSet(0, 1, 0, 0), 30, 50),
            ("Assassin", 25, 10, "CryoGrenade", new ResourceSet(0, 0, 1, 0), 30, 50),
            ("MasterAssassin", 35, 20, "AcupointSeal", new ResourceSet(0, 1, 0, 0), 30, 70),
            ("MasterAssassin", 35, 20, "CryoGrenade", new ResourceSet(0, 0, 1, 0), 30, 70),
        })
        {
            var log = PlayTurn(provider, model, attackerId, attack, hp, hiding: true, spell, resources, targetAtk, targetHp,
                out var attackerAlive, out var attackerHidden, out var targetDead);
            Console.WriteLine($"  {attackerId} + {spell}: {string.Join(" -> ", log)} | attacker alive={attackerAlive} hidden={attackerHidden} target dead={targetDead}");
            if (!(attackerAlive && attackerHidden && targetDead))
                failures.Add($"{attackerId} + {spell} did not disable, kill and re-hide: {string.Join(" -> ", log)}");
        }

        // General melee: a 40/40 melee unit attacking a 30/60 melee defender takes 30 back unless it is stunned first.
        var general = PlayTurn(provider, model, "Troll", 40, 40, hiding: false, "AcupointSeal", new ResourceSet(0, 1, 0, 0), 30, 60,
            out var trollAlive, out _, out _, attackerHpAfter: out var trollHp);
        Console.WriteLine($"  Troll + AcupointSeal: {string.Join(" -> ", general)} | Troll HP after={trollHp}");
        if (!(trollAlive && trollHp == 40)) failures.Add("Melee attacker did not stun the defender before attacking: " + string.Join(" -> ", general));

        // Busy turn: several playable cards and enemy units, so the 1-cost disable spell competes for beam slots.
        foreach (var (attackerId, attack, hp) in new[] { ("Assassin", 25, 10), ("MasterAssassin", 35, 20) })
        {
            var busy = PlayBusyTurn(provider, model, attackerId, attack, hp, out var alive, out var hidden, out var killed);
            Console.WriteLine($"  busy {attackerId}: {string.Join(" -> ", busy)} | alive={alive} hidden={hidden} killedTarget={killed}");
            if (!(alive && hidden && killed)) failures.Add($"busy {attackerId} did not disable, kill and re-hide: {string.Join(" -> ", busy)}");
            foreach (var (combos, value) in new[] { (false, true), (true, false), (false, false) })
            {
                var variant = PlayBusyTurn(provider, model, attackerId, attack, hp, out var a2, out var h2, out var k2, combos, value);
                Console.WriteLine($"    (combos={combos}, assassinValue={value}) {string.Join(" -> ", variant)} | alive={a2} hidden={h2} killedTarget={k2}");
            }
        }

        // Busy turn, ordinary melee attacker (no Hiding): a 40/40 Troll can only kill the 40/40 Ogre by trading itself
        // into the simultaneous counter, unless the Ogre is stunned first. The enemy master's column is blocked.
        foreach (var (combos, label) in new[] { (true, "combos on "), (false, "combos off") })
        {
            var busyTroll = PlayBusyMeleeTurn(provider, model, combos, out var busyTrollAlive, out var ogreDead);
            Console.WriteLine($"  busy Troll ({label}): {string.Join(" -> ", busyTroll)} | Troll alive={busyTrollAlive} Ogre dead={ogreDead}");
            if (combos && !(busyTrollAlive && ogreDead))
                failures.Add("Busy ordinary melee attacker did not stun the defender before killing it: " + string.Join(" -> ", busyTroll));
        }

        if (failures.Count > 0) throw new Exception(string.Join(Environment.NewLine, failures));
        Console.WriteLine("PASS CounterDisable: stun/freeze before a melee attack into a counter (Assassin/Master Assassin re-hide, general melee).");
    }

    private static List<string> PlayBusyTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, string attackerId, int attack, int hp,
        out bool attackerAlive, out bool attackerHidden, out bool targetDead, bool combos = true, bool assassinValue = true)
    {
        var state = CreateState();
        var assassin = new UnitState("ai-attacker", attackerId, PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, attack, hp, true, false, 0,
            hasHiding: attackerId.Contains("Assassin"));
        Ready(assassin);
        state.AIBoard.Place(assassin.Position, assassin);
        var guard = new UnitState("ai-guard", "OrcWarrior", PlayerId.AI, new TileCoord(3, 0), AttackType.Melee, 20, 40, true, false, 0);
        Ready(guard);
        state.AIBoard.Place(guard.Position, guard);
        var target = new UnitState("enemy-target", "Orge", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 30, attack * 2, true, false, 0);
        state.PlayerBoard.Place(target.Position, target);
        state.PlayerBoard.Place(new TileCoord(3, 0), new UnitState("enemy-wall", "Troll", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 40, 60, true, false, 0,
            physicalDefense: 10));
        // Every enemy is melee, so any Assassin kill trades into the simultaneous counter unless it is disabled first.
        state.PlayerBoard.Place(new TileCoord(0, 0), new UnitState("enemy-brawler", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 20, attack * 2 - 10, true, false, 0));
        foreach (var card in new[] { "AcupointSeal", "Goblin", "Orge", "OrcWarrior", "ManaPotion", "Frost" }) state.AI.Hand.Add(card);
        state.AI.Resources.Add(new ResourceSet(9, 1, 0, 3));
        var log = Run(provider, model, state, combos, assassinValue);
        var after = state.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "ai-attacker");
        attackerAlive = after != null && after.IsAlive;
        attackerHidden = attackerAlive && after!.IsHiding;
        LastAttackerHp = attackerAlive ? after!.CurrentHp : 0;
        targetDead = !state.PlayerBoard.EnumerateOccupants().Any(o => (o.RuntimeId == "enemy-target" || o.RuntimeId == "enemy-brawler") && o.IsAlive) ||
                     state.PlayerBoard.EnumerateOccupants().Count(o => (o.RuntimeId == "enemy-target" || o.RuntimeId == "enemy-brawler") && o.IsAlive) < 2;
        return log;
    }

    private static List<string> PlayBusyMeleeTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, bool combos,
        out bool attackerAlive, out bool ogreDead)
    {
        var state = CreateState();
        var troll = new UnitState("ai-attacker", "Troll", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 40, 40, true, false, 0);
        Ready(troll);
        state.AIBoard.Place(troll.Position, troll);
        state.PlayerBoard.Place(new TileCoord(1, 0), new UnitState("enemy-target", "Orge", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 40, 40, true, false, 0));
        state.PlayerBoard.Place(new TileCoord(2, 0), new UnitState("enemy-guard", "Troll", PlayerId.Player, new TileCoord(2, 0), AttackType.Melee, 40, 60, true, false, 0,
            physicalDefense: 10));
        state.PlayerBoard.Place(new TileCoord(3, 0), new UnitState("enemy-brawler", "OrcWarrior", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 20, 60, true, false, 0));
        foreach (var card in new[] { "AcupointSeal", "Goblin", "Orge", "OrcWarrior", "ManaPotion", "Frost" }) state.AI.Hand.Add(card);
        state.AI.Resources.Add(new ResourceSet(9, 1, 0, 3));
        var log = Run(provider, model, state, combos, true);
        attackerAlive = state.AIBoard.EnumerateOccupants().Any(o => o.RuntimeId == "ai-attacker" && o.IsAlive);
        ogreDead = !state.PlayerBoard.EnumerateOccupants().Any(o => o.RuntimeId == "enemy-target" && o.IsAlive);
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
        state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
        state.Player.Hand.Add("Goblin");
        return state;
    }

    private static void Ready(UnitState unit)
    {
        unit.HasSummoningSickness = false;
        unit.RemainingAttacksThisTurn = 1;
    }

    private static List<string> Run(ICardDefinitionProvider provider, AiNeuralValueModel? model, BattleState state,
        bool combos = true, bool assassinValue = true)
    {
        var options = AiSearchOptions.CreatePhaseTwoNeural(model);
        options.CounterDisableMeleeCombos = combos;
        options.ValueHiddenRehidingAssassins = assassinValue;
        var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
        var log = new List<string>();
        for (var step = 0; step < 10 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) break;
            log.Add(command switch
            {
                AttackCommand a => $"attack {state.AIBoard.GetOccupant(a.AttackerCoord)?.CardId}->{state.PlayerBoard.GetOccupant(a.TargetCoord)?.CardId ?? "?"}",
                CastScriptedSpellCommand s => $"cast {s.CardId}" + (s.HasTarget ? $"->{state.GetBoard(s.TargetOwnerId).GetOccupant(s.TargetCoord)?.CardId}" : ""),
                PlayUnitCardCommand u => $"summon {u.CardId}",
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

    private static List<string> PlayTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, string attackerId, int attack, int hp,
        bool hiding, string spell, ResourceSet resources, int targetAtk, int targetHp,
        out bool attackerAlive, out bool attackerHidden, out bool targetDead)
        => PlayTurn(provider, model, attackerId, attack, hp, hiding, spell, resources, targetAtk, targetHp,
            out attackerAlive, out attackerHidden, out targetDead, out _);

    private static List<string> PlayTurn(ICardDefinitionProvider provider, AiNeuralValueModel? model, string attackerId, int attack, int hp,
        bool hiding, string spell, ResourceSet resources, int targetAtk, int targetHp,
        out bool attackerAlive, out bool attackerHidden, out bool targetDead, out int attackerHpAfter)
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
        var attacker = new UnitState("ai-attacker", attackerId, PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, attack, hp, true, false, 0,
            hasHiding: hiding);
        attacker.HasSummoningSickness = false;
        attacker.RemainingAttacksThisTurn = 1;
        state.AIBoard.Place(attacker.Position, attacker);
        var target = new UnitState("enemy-target", "Orge", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, targetAtk, targetHp, true, false, 0);
        target.HasSummoningSickness = false;
        state.PlayerBoard.Place(target.Position, target);
        state.AI.Hand.Add(spell);
        state.AI.Resources.Add(resources);

        var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance,
            AiSearchOptions.CreatePhaseTwoNeural(model));
        var log = new List<string>();
        for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
        {
            var command = planner.GetNextCommand(state);
            if (command is EndTurnCommand) break;
            log.Add(command switch
            {
                AttackCommand a => $"attack {state.AIBoard.GetOccupant(a.AttackerCoord)?.CardId}->{state.PlayerBoard.GetOccupant(a.TargetCoord)?.CardId ?? "?"}",
                CastScriptedSpellCommand s => $"cast {s.CardId}",
                MoveOccupantCommand m => $"move {m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}",
                _ => command.GetType().Name
            });
            var random = new Random(41);
            new BattleCommandProcessor(new PlayCardService(provider), new SpellService(provider), new MoveService(),
                    new AttackService(new TargetingService(), random.Next), new EndTurnService(random))
                .Execute(state, PlayerId.AI, command);
        }
        var after = state.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "ai-attacker");
        attackerAlive = after != null && after.IsAlive;
        attackerHidden = attackerAlive && after!.IsHiding;
        attackerHpAfter = attackerAlive ? after!.CurrentHp : 0;
        var targetAfter = state.PlayerBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "enemy-target");
        targetDead = targetAfter == null || !targetAfter.IsAlive;
        return log;
    }
}
