using System.Reflection;
using System.Text.Json;
using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.PvpServer.Messages;
using Project333.Runtime.Infrastructure.Data;

internal static class ActiveEffectChecks
{
    public static void Run()
    {
        var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] {
            new BuildingCardDefinition("PowerPlant", "발전소", new Project333.Runtime.Domain.Resources.ResourceSet(0,0,1,0), false, 0, 30)
        });
        var capture=typeof(BattleSession).GetMethod("CreateOccupantSnapshot",BindingFlags.NonPublic|BindingFlags.Static)!;
        var restore=typeof(BattleSession).GetMethod("RestoreOccupant",BindingFlags.NonPublic|BindingFlags.Static)!;
        foreach(var owner in new[]{PlayerId.Player,PlayerId.AI})
        {
            var deck=Enumerable.Repeat("Goblin",33).ToArray();
            var flow=PrototypeCardDefinitions.CreateBattleFlowController(provider);
            var state=new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck,deck,owner));
            state.SetPhase(PhaseType.Main);
            flow.RestoreBattleState(state);
            var plant=new BuildingState("active-server","PowerPlant",owner,new TileCoord(0,0),false,0,30);
            state.GetBoard(owner).Place(plant.Position,plant);
            var session=new BattleSession("active-offline",false);
            typeof(BattleSession).GetField("_battleFlowController",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(session,flow);
            typeof(BattleSession).GetField("_cardDefinitionProvider",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(session,provider);
            var command=new ClientBattleCommandMessage {
                ActorId=owner==PlayerId.Player?PlayerIdDto.Player:PlayerIdDto.AI,
                CommandType=OnlineBattleCommandType.ActivateEffect,
                SourceCoord=new TileCoordDto {Column=0,Row=0},OccupantRuntimeId=plant.RuntimeId
            };
            var logs = (List<Project333.Runtime.Application.Online.BattleCombatLogEntryDto>)typeof(BattleSession)
                .GetField("_combatLogRecords", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            var resources=state.GetPlayer(owner).Resources;
            resources.Spend(resources.Clone());
            if(!ActiveEffectService.CanOfferActivation(state,owner,plant.Position) || ActiveEffectService.CanActivate(state,owner,plant.Position))
                throw new Exception("No-gold active must be visible but unavailable to AI.");
            try {session.ApplyCommand(command);throw new Exception("No-gold active was accepted.");}
            catch(InvalidOperationException ex) { if(ex.Message!="자원이 부족합니다.") throw; }
            if(resources.Gold!=0 || resources.Power!=0 || plant.LastActiveEffectTurnNumber!=-1)
                throw new Exception("No-gold rejection changed resources or usage.");
            if (logs.Count != 0) throw new Exception("Rejected no-gold active wrote a combat log.");
            resources.Add(new Project333.Runtime.Domain.Resources.ResourceSet(0,0,0,3));
            var before=state.GetPlayer(owner).Resources.Gold;
            session.ApplyCommand(command);
            if(state.GetPlayer(owner).Resources.Gold!=before-1||state.GetPlayer(owner).Resources.Power!=2)
                throw new Exception("Server active must atomically spend 1 gold and grant 2 power.");
            var activeLog = logs.Single(entry => entry.EntryType == Project333.Runtime.Application.Online.BattleCombatLogEntryType.ActiveEffectActivated);
            if (activeLog.SourceOwnerId != owner || activeLog.SourceCardId != "PowerPlant" ||
                activeLog.SourceCoord?.Column != 0 || activeLog.SourceCoord.Row != 0)
                throw new Exception("Active log lost source identity, ownership or coordinates.");
            if (logs.Count != 3 || logs[1].ResourceType != Project333.Runtime.Application.Online.BattleCombatLogResourceType.Gold ||
                logs[1].Amount != 1 || logs[2].ResourceType != Project333.Runtime.Application.Online.BattleCombatLogResourceType.Power || logs[2].Amount != 2)
                throw new Exception("Active spend/gain logs were lost on the eventless command path.");
            var persisted = JsonSerializer.Deserialize<BattleSessionPersistenceSnapshot>(
                JsonSerializer.Serialize(session.CreatePersistenceSnapshot("active-log-check")))!;
            if (persisted.CombatLogEntries!.Count != 3 || persisted.CombatLogEntries[0].EntryType != activeLog.EntryType)
                throw new Exception("Persistence snapshot lost active combat history.");
            try {session.ApplyCommand(command);throw new Exception("Duplicate active was accepted.");}
            catch(InvalidOperationException){}
            if(state.GetPlayer(owner).Resources.Gold!=before-1||state.GetPlayer(owner).Resources.Power!=2)
                throw new Exception("Rejected duplicate changed resources.");
            if (logs.Count != 3) throw new Exception("Rejected duplicate wrote combat history.");
            var snapshot=(BattleSessionOccupantSnapshot)capture.Invoke(null,new object[]{plant})!;
            var saved=JsonSerializer.Deserialize<BattleSessionOccupantSnapshot>(JsonSerializer.Serialize(snapshot))!;
            var restored=(BuildingState)restore.Invoke(null,new object[]{saved,owner,provider})!;
            if(restored.LastActiveEffectTurnNumber!=state.TurnNumber)throw new Exception("Snapshot lost active usage.");
            state.GetBoard(owner).Remove(plant.Position);
            state.GetBoard(owner).Place(restored.Position,restored);
            if(ActiveEffectService.CanActivate(state,owner,restored.Position))throw new Exception("Restore refreshed active.");
            state.RestoreRuntimeState(state.TurnNumber+2,owner,PhaseType.Main);
            // The AI dispatch path must emit the same successful activation record.
            typeof(BattleSession).GetMethod("AppendRuntimeCommandEvents", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(session, new object[] { new List<BattleEventDto>(), owner,
                    new Project333.Runtime.Application.Commands.ActivateEffectCommand(restored.Position, restored.RuntimeId) });
            if (logs.Count(entry => entry.EntryType == Project333.Runtime.Application.Online.BattleCombatLogEntryType.ActiveEffectActivated) != 2)
                throw new Exception("AI dispatch did not log successful activation exactly once.");
            if(state.GetPlayer(owner).Resources.Power!=4)throw new Exception("Next owner turn did not refresh active.");
        }
        Console.WriteLine("PASS Active effects: server command dispatch, both seats, duplicate rejection, JSON persistence and next-turn refresh.");
        RunR320RepairChecks();
    }

    private static void RunR320RepairChecks()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider);
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, owner));
            state.SetPhase(PhaseType.Main);
            flow.RestoreBattleState(state);
            var r320 = new UnitState("r320-server", R320Rules.CardId, owner, new TileCoord(1, 1),
                AttackType.Melee, 3, 20, true, false, 0, races: new[] { UnitRace.Robot });
            var target = new UnitState("target-robot", "A-111", owner, new TileCoord(1, 0),
                AttackType.Melee, 13, 30, true, true, 1, races: new[] { UnitRace.Robot });
            target.CurrentHp = 5;
            state.GetBoard(owner).Place(r320.Position, r320);
            state.GetBoard(owner).Place(target.Position, target);
            var session = new BattleSession("r320-active-offline", false);
            typeof(BattleSession).GetField("_battleFlowController", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, flow);
            typeof(BattleSession).GetField("_cardDefinitionProvider", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, provider);
            var resources = state.GetPlayer(owner).Resources;
            resources.Spend(resources.Clone());
            resources.Add(new Project333.Runtime.Domain.Resources.ResourceSet(0, 0, 2, 0));
            var command = new ClientBattleCommandMessage
            {
                ActorId = owner == PlayerId.Player ? PlayerIdDto.Player : PlayerIdDto.AI,
                CommandType = OnlineBattleCommandType.ActivateEffect,
                SourceCoord = new TileCoordDto { Column = 1, Row = 1 },
                OccupantRuntimeId = r320.RuntimeId
            };
            var events = session.ApplyCommand(command);
            if (resources.Power != 2 || target.CurrentHp != 25) // 2026-12-06: repair is free
                throw new Exception($"R-320 repair failed on seat {owner}: power={resources.Power}, hp={target.CurrentHp}");
            var repairEvent = events.Single(e =>
                e.EventType == BattleEventType.AreaSpellEffectTriggered &&
                e.EffectId == R320Rules.RepairEffectId);
            if (repairEvent.TargetCoords == null || repairEvent.TargetCoords.Count != 2 ||
                repairEvent.TargetCoords[0].Column != 1 || repairEvent.TargetCoords[0].Row != 1 ||
                repairEvent.TargetCoords[1].Column != 1 || repairEvent.TargetCoords[1].Row != 0)
                throw new Exception("R-320 AreaSpellEffectTriggered did not carry [source, target] coords.");
            var healEvent = events.Single(e => e.EventType == BattleEventType.HealingApplied);
            if (healEvent.Amount != 20 || healEvent.SourceCardId != R320Rules.CardId)
                throw new Exception("R-320 HealingApplied event did not report +20 from R-320.");
            try { session.ApplyCommand(command); throw new Exception("Duplicate R-320 repair accepted."); }
            catch (InvalidOperationException) { }
        }
        Console.WriteLine("PASS R-320 active repair: both seats, free (no Power spend), +20 heal, repair/healing events, duplicate rejection.");
        RunGigaFactoryChecks();
    }

    private static void RunGigaFactoryChecks()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider);
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, owner));
            state.SetPhase(PhaseType.Main);
            flow.RestoreBattleState(state);
            var factory = new BuildingState("giga-server", GigaFactoryRules.CardId, owner, new TileCoord(0, 1), false, 0, 20);
            state.GetBoard(owner).Place(factory.Position, factory);
            var session = new BattleSession("giga-active-offline", false);
            typeof(BattleSession).GetField("_battleFlowController", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, flow);
            typeof(BattleSession).GetField("_cardDefinitionProvider", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, provider);
            var resources = state.GetPlayer(owner).Resources;
            resources.Spend(resources.Clone());

            var command = new ClientBattleCommandMessage
            {
                ActorId = owner == PlayerId.Player ? PlayerIdDto.Player : PlayerIdDto.AI,
                CommandType = OnlineBattleCommandType.ActivateEffect,
                SourceCoord = new TileCoordDto { Column = 0, Row = 1 },
                OccupantRuntimeId = factory.RuntimeId,
                HasTarget = true,
                TargetCoord = new TileCoordDto { Column = 1, Row = 0 }
            };

            // Reject when Power 1 is missing
            try { session.ApplyCommand(command); throw new Exception("GigaFactory accepted without power."); }
            catch (InvalidOperationException ex) { if (ex.Message != "자원이 부족합니다.") throw; }

            // Reject when no allied Robot is on board
            resources.Add(new Project333.Runtime.Domain.Resources.ResourceSet(0, 0, 2, 0));
            try { session.ApplyCommand(command); throw new Exception("GigaFactory accepted without robot."); }
            catch (InvalidOperationException ex) { if (ex.Message != GigaFactoryRules.MissingRobotFailureMessage) throw; }

            // Place allied Robot A-112 and activate
            var robot = new UnitState("a112-server", "A-112", owner, new TileCoord(1, 0),
                AttackType.Melee, 60, 40, true, true, 1, races: new[] { UnitRace.Robot });
            state.GetBoard(owner).Place(robot.Position, robot);
            var handCountBefore = state.GetPlayer(owner).Hand.Count;
            session.ApplyCommand(command);
            if (resources.Power != 1 || state.GetPlayer(owner).Hand.Count != handCountBefore + 1 ||
                !state.GetPlayer(owner).Hand.Contains("A-112"))
                throw new Exception($"GigaFactory copy failed on seat {owner}: power={resources.Power}, hand={state.GetPlayer(owner).Hand.Count}");

            // Duplicate same-turn rejected
            try { session.ApplyCommand(command); throw new Exception("Duplicate GigaFactory activation accepted."); }
            catch (InvalidOperationException) { }
        }
        Console.WriteLine("PASS GigaFactory active copy: both seats, power/robot precondition rejections, targeted copy to hand, duplicate rejection.");
    }
}
