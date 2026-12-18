using System.Reflection;
using System.Text.Json;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Messages;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using ClientCommand=Project333.PvpServer.Messages.ClientBattleCommandMessage;
using CommandType=Project333.PvpServer.Messages.OnlineBattleCommandType;

// CC-20261218-05 (offline: fake sockets, in-memory session). A draw into a full hand discards the card; the
// combat log names it for both seats (user decision: public), and nothing reaches the hand.
internal static class HandFullDiscardChecks
{
    public static void Run()
    {
        using var socketA=new DeckCheckSocket();using var socketB=new DeckCheckSocket();
        var a=new BattleClientConnection("discard-a",socketA){PlayerToken="a"};
        var b=new BattleClientConnection("discard-b",socketB){PlayerToken="b"};
        a.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin",33));b.PlayerDeckCardIds.AddRange(Enumerable.Repeat("Goblin",33));
        var session=new BattleSession("hand-full-discard",false);
        Require(session.TryAddConnection(a,out _)&&session.TryAddConnection(b,out _),"Seats");
        Require(session.TryStartBattleIfReady(out _),"Start");
        var state=State(session);
        state.RestoreRuntimeState(4,PlayerId.AI,PhaseType.Main);
        while(state.Player.Hand.Count<state.Player.MaxHandSize) state.Player.Hand.Add("Goblin");
        var handBefore=state.Player.Hand.Count;var deckBefore=state.Player.Deck.Count;

        session.ApplyCommand(new ClientCommand{ActorId=PlayerIdDto.AI,CommandType=CommandType.EndTurn});

        Require(state.ActivePlayerId==PlayerId.Player,"Player's turn started");
        Require(state.Player.Hand.Count==handBefore,"A full hand stays full");
        Require(state.Player.Deck.Count==deckBefore-1,"The discarded card left the deck");
        Require(state.DiscardedDrawEvents.Count==0,"The session consumed the discard record");
        var record=session.CreatePersistenceSnapshot("discard").CombatLogEntries!.LastOrDefault(e=>e.EntryType==BattleCombatLogEntryType.HandFullDiscarded);
        Require(record!=null&&record.SourceOwnerId==PlayerId.Player&&record.SourceCardId=="Goblin"&&record.SourcePreview?.CardId=="Goblin","Discard log record");
        foreach(var viewer in new[]{a,b})
        {
            var seen=session.CreateStateViewEnvelope(viewer).StateView!.CombatLogEntries.Last(e=>e.EntryType==BattleCombatLogEntryType.HandFullDiscarded);
            Require(seen.SourceCardId=="Goblin"&&seen.SourcePreview?.CardId=="Goblin","Both seats see the discarded card");
        }
        Require(!session.CreatePersistenceSnapshot("discard-draws").CombatLogEntries!.Any(e=>e.EntryType==BattleCombatLogEntryType.CardDrawn&&string.IsNullOrEmpty(e.SourceCardId)),
            "A discarded turn-start draw is not logged as a draw");

        var saved=JsonSerializer.Deserialize<BattleSessionPersistenceSnapshot>(JsonSerializer.Serialize(session.CreatePersistenceSnapshot("discard-json")))!;
        var restored=new BattleSession(session.MatchId,false);
        Require(restored.RestoreFromPersistenceSnapshot(saved),"Restore");
        Require(restored.CreatePersistenceSnapshot("discard-restored").CombatLogEntries!.Any(e=>e.EntryType==BattleCombatLogEntryType.HandFullDiscarded&&e.SourceCardId=="Goblin"),"Reconnect history keeps the discard");
        Console.WriteLine("PASS hand-full-discard: turn-start draw into a full hand is discarded and logged publicly (5 checks)");
    }

    private static BattleState State(BattleSession session)=>((BattleFlowController)typeof(BattleSession).GetField("_battleFlowController",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(session)!).CurrentBattleState!;
    private static void Require(bool condition,string message){if(!condition)throw new Exception("FAIL hand-full-discard: "+message);}
}
