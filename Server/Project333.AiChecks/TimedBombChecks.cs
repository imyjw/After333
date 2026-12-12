using System.Reflection;
using System.Text.Json;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Messages;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

// Command/event/persistence checks only; no listener, database or operating accounts.
internal static class TimedBombChecks
{
    private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Run()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
        {
            CheckCountdownAndRestoration(provider, owner);
            CheckInterleavedDetonations(provider, owner);
            CheckMixedAreaEffects(provider, owner, false);
            CheckMixedAreaEffects(provider, owner, true);
            CheckLethalStopsLaterBomb(provider, owner);
        }
        CheckAiAvoidsDoomedSummons(provider);
        Console.WriteLine("PASS TimedBomb: both casters, 3-2-1-0 global turn starts, stored upgrade damage, exact wire counts/caster/identity, multiple-bomb/mixed-fallout-area damage order, lethal stop, full JSON/both views and no transient replay.");
    }

    private static void CheckCountdownAndRestoration(ICardDefinitionProvider provider, PlayerId owner)
    {
        var fixture = CreateFixture(provider, owner);
        var cast = Cast(fixture.Session, fixture.State, owner);
        Require(cast.Count(e => e.EventType == BattleEventType.SpellCast) == 1 &&
            !cast.Any(e => e.EventType == BattleEventType.TimedBombCountdown), "Cast must display 3 without an immediate countdown tick.");
        var first = EndTurn(fixture.Session, owner);
        CheckTick(first.Single(e => e.EventType == BattleEventType.TimedBombCountdown), owner, 1, 3, 2);
        Require(!first.Any(e => e.EventType == BattleEventType.DamageApplied && e.SourceCardId == TimedBombRules.CardId),
            "First countdown dealt damage.");
        Require(fixture.State.TimedBombCountdownEvents.Count == 0, "Server failed to consume its transient countdown events.");
        var snapshot = fixture.Session.CreatePersistenceSnapshot("timed-bomb-check");
        foreach (var view in new[] { snapshot.PlayerView!, snapshot.AiView! })
            Require(view.PersistentEffects.Count == 2 && view.PersistentEffects[0].IsExpired &&
                view.PersistentEffects[1].RemainingTriggers == 2 && view.PersistentEffects[1].OwnerId == owner,
                "Both viewer snapshots must preserve the expired slot and countdown/caster.");
        var restoredSession = new BattleSession(snapshot.MatchId, false);
        Require(restoredSession.RestoreFromPersistenceSnapshot(JsonSerializer.Deserialize<BattleSessionPersistenceSnapshot>(
            JsonSerializer.Serialize(snapshot))!), "Full TimedBomb session JSON restoration failed.");
        var restored = GetFlow(restoredSession).CurrentBattleState;
        Require(restored.PersistentEffects.Count == 2 && restored.PersistentEffects[0].IsExpired &&
            restored.PersistentEffects[1].RemainingTriggers == 2 && restored.TimedBombCountdownEvents.Count == 0,
            "Restoration lost stable effect indices or replayed a transient countdown.");
        var second = EndTurn(restoredSession, restored.ActivePlayerId);
        CheckTick(second.Single(e => e.EventType == BattleEventType.TimedBombCountdown), owner, 1, 2, 1);
        var hpBefore = restored.GetOpponent(owner).Master.CurrentHp;
        var third = EndTurn(restoredSession, restored.ActivePlayerId);
        CheckTick(third.Single(e => e.EventType == BattleEventType.TimedBombCountdown), owner, 1, 1, 0);
        var tickIndex = third.ToList().FindIndex(e => e.EventType == BattleEventType.TimedBombCountdown);
        var damageIndex = third.ToList().FindIndex(e => e.EventType == BattleEventType.DamageApplied && e.SourceCardId == TimedBombRules.CardId);
        Require(damageIndex > tickIndex && restored.GetOpponent(owner).Master.CurrentHp == hpBefore - 36 &&
            restored.PersistentEffects[1].IsExpired, "Detonation order or stored level-two physical damage changed after recovery.");
        var repeated = new List<BattleEventDto>();
        typeof(BattleSession).GetMethod("AppendValuePopupEvents", PrivateInstance)!.Invoke(restoredSession,
            new object[] { repeated, ToDto(owner) });
        Require(repeated.Count == 0, "Consumed countdown/damage events were emitted twice.");
    }

    private static void CheckInterleavedDetonations(ICardDefinitionProvider provider, PlayerId owner)
    {
        var fixture = CreateFixture(provider, owner);
        Cast(fixture.Session, fixture.State, owner); Cast(fixture.Session, fixture.State, owner);
        fixture.State.PersistentEffects[1].RestoreRuntimeState(0, false, 1);
        fixture.State.PersistentEffects[2].RestoreRuntimeState(0, false, 1);
        var enemy = fixture.State.GetOpponent(owner).Id;
        var target = new UnitState("target", "Goblin", enemy, new TileCoord(0, 0), AttackType.Melee, 1, 200, true, false, 0);
        fixture.State.GetBoard(enemy).Place(target.Position, target);
        var events = EndTurn(fixture.Session, owner).Where(e => e.EventType == BattleEventType.TimedBombCountdown ||
            (e.EventType == BattleEventType.DamageApplied && e.SourceCardId == TimedBombRules.CardId)).ToArray();
        Require(events.Length == 6, "Two bombs must each emit one countdown and two target damage packets.");
        CheckTick(events[0], owner, 1, 1, 0);
        Require(events[1].EventType == BattleEventType.DamageApplied && events[2].EventType == BattleEventType.DamageApplied,
            "First bomb damage must remain between its own cue and the next bomb's cue.");
        CheckTick(events[3], owner, 2, 1, 0);
        Require(events[4].EventType == BattleEventType.DamageApplied && events[5].EventType == BattleEventType.DamageApplied &&
            target.CurrentHp == 128, "Second bomb packet order or independent damage changed."); // 2 x Lv.2 (33 + 3)
    }

    private static void CheckMixedAreaEffects(ICardDefinitionProvider provider, PlayerId owner, bool detonate)
    {
        var fixture = CreateFixture(provider, owner);
        // Turn-start order (battle_rules.md / nuclear_fallout.md, 2026-10-26): fallout -> TimedBomb -> Firewall/Biochem in cast order.
        fixture.State.PersistentEffects.Add(new PersistentEffectState("Firewall", owner, "firewall",
            fixture.State.TurnNumber, "", new ResourceSet(), targetRow: 0, remainingTriggers: 2,
            effectDamage: 10, effectDamageType: DamageType.Magic));
        fixture.State.PersistentEffects.Add(new PersistentEffectState(BiochemicalBombRules.CardId, owner,
            BiochemicalBombRules.EffectId, fixture.State.TurnNumber, "", new ResourceSet(),
            remainingTriggers: 2, effectDamage: 25, effectDamageType: DamageType.Fixed,
            targetStartColumn: BiochemicalBombRules.LeftAreaStartColumn));
        Cast(fixture.Session, fixture.State, owner);
        if (detonate) fixture.State.PersistentEffects[3].RestoreRuntimeState(0, false, 1);
        var enemy = fixture.State.GetOpponent(owner).Id;
        var target = new UnitState("mixed-target", "Goblin", enemy, new TileCoord(0, 0), AttackType.Melee,
            1, 200, true, false, 0);
        fixture.State.GetBoard(enemy).Place(target.Position, target);
        fixture.State.GetBoard(enemy).AddFalloutStack();
        var events = EndTurn(fixture.Session, owner).Where(e => e.EventType == BattleEventType.TimedBombCountdown ||
            e.EventType == BattleEventType.AreaSpellEffectTriggered ||
            (e.EventType == BattleEventType.DamageApplied && new[] { TimedBombRules.CardId, NuclearRules.CardId,
                "Firewall", BiochemicalBombRules.CardId }.Contains(e.SourceCardId))).ToArray();
        CheckTick(events.Single(e => e.EventType == BattleEventType.TimedBombCountdown), owner, 3,
            detonate ? 1 : 3, detonate ? 0 : 2);
        var expected = new List<string> { "damage:Nuclear", "damage:Nuclear", "countdown" };
        if (detonate) expected.AddRange(new[] { "damage:TimedBomb", "damage:TimedBomb" });
        expected.AddRange(new[] { "area:firewall", "damage:Firewall",
            "area:biochemical_bomb", "damage:BiochemicalBomb", "damage:BiochemicalBomb" });
        var actual = events.Select(e => e.EventType == BattleEventType.TimedBombCountdown ? "countdown" :
            e.EventType == BattleEventType.AreaSpellEffectTriggered ? "area:" + e.EffectId : "damage:" + e.SourceCardId);
        Require(actual.SequenceEqual(expected), "Mixed effects lost fallout/countdown/bomb damage/area cue-damage order: " +
            string.Join(", ", actual));
        Require(target.CurrentHp == 200 - (detonate ? 36 : 0) - 10 - 10 - 25 &&
            fixture.State.GetOpponent(owner).Master.CurrentHp == 333 - (detonate ? 36 : 0) - 10 - 25, // Lv.2 bomb 33 + 3 (user 2026-12-11)
            "Mixed presentation events changed battle damage.");
        Require(events.Where(e => e.EventType == BattleEventType.AreaSpellEffectTriggered).All(e =>
            e.SourceOwnerId == ToDto(owner) && e.TargetOwnerId == ToDto(enemy)), "Mixed area cue lost caster/target seat.");
        Require(fixture.State.TimedBombCountdownEvents.Count == 0 && fixture.State.AreaSpellEffectEvents.Count == 0 &&
            fixture.State.ValuePopupEvents.Count == 0, "Mixed turn retained transient presentation events.");
    }

    private static void CheckLethalStopsLaterBomb(ICardDefinitionProvider provider, PlayerId owner)
    {
        var fixture = CreateFixture(provider, owner);
        Cast(fixture.Session, fixture.State, owner); Cast(fixture.Session, fixture.State, owner);
        fixture.State.PersistentEffects[1].RestoreRuntimeState(0, false, 1);
        fixture.State.GetOpponent(owner).Master.CurrentHp = 20;
        var events = EndTurn(fixture.Session, owner);
        Require(events.Count(e => e.EventType == BattleEventType.TimedBombCountdown) == 1 &&
            events.Single(e => e.EventType == BattleEventType.TimedBombCountdown).EffectIndex == 1 &&
            fixture.State.PersistentEffects[2].RemainingTriggers == 3 && fixture.State.Result.Winner == owner,
            "A lethal first bomb must not count down or animate a later unresolved bomb.");
    }

    private static void CheckTick(BattleEventDto tick, PlayerId owner, int index, int before, int after)
    {
        Require(tick.EventType == BattleEventType.TimedBombCountdown && tick.EffectIndex == index &&
            tick.RuntimeId == TimedBombRules.EffectId + ":" + index && tick.CardId == TimedBombRules.CardId &&
            tick.SourceCardId == TimedBombRules.CardId && tick.EffectId == TimedBombRules.EffectId &&
            tick.SourceOwnerId == ToDto(owner) && tick.TargetOwnerId == ToDto(owner == PlayerId.Player ? PlayerId.AI : PlayerId.Player) &&
            tick.RemainingTriggersBefore == before && tick.RemainingTriggersAfter == after,
            "TimedBomb countdown lost typed counts, stable identity or actual caster/target seat.");
        var roundTrip = JsonSerializer.Deserialize<BattleEventDto>(JsonSerializer.Serialize(tick))!;
        Require(roundTrip.EffectIndex == index && roundTrip.RemainingTriggersBefore == before &&
            roundTrip.RemainingTriggersAfter == after, "Countdown fields did not survive wire JSON.");
    }

    private static (BattleSession Session, BattleState State) CreateFixture(ICardDefinitionProvider provider, PlayerId owner)
    {
        var deck = Enumerable.Repeat("Goblin", 33).ToArray();
        var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, owner));
        state.SetPhase(PhaseType.Main);
        var old = new PersistentEffectState("old", owner, "old", 0, "", new ResourceSet());
        old.Expire(); state.PersistentEffects.Add(old);
        var upgrades = new InMemoryCardUpgradeLevelProvider(); upgrades.SetUpgradeLevel(owner, TimedBombRules.CardId, 2);
        var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider, upgrades); flow.RestoreBattleState(state);
        var session = new BattleSession("timed-bomb-check-" + owner, false);
        typeof(BattleSession).GetField("_battleFlowController", PrivateInstance)!.SetValue(session, flow);
        typeof(BattleSession).GetField("_cardDefinitionProvider", PrivateInstance)!.SetValue(session, provider);
        typeof(BattleSession).GetField("_cardDisplayUpgradeLevels", PrivateInstance)!.SetValue(session, upgrades);
        return (session, state);
    }

    private static IReadOnlyList<BattleEventDto> Cast(BattleSession session, BattleState state, PlayerId owner)
    {
        var card = state.GetPlayer(owner).Hand.Add(TimedBombRules.CardId);
        state.GetPlayer(owner).Resources.Add(new ResourceSet(0, 0, 3, 0));
        return session.ApplyCommand(new ClientBattleCommandMessage { ActorId = ToDto(owner),
            CommandType = OnlineBattleCommandType.CastScriptedSpell, CardId = TimedBombRules.CardId, HandCardRuntimeId = card.RuntimeId });
    }

    private static IReadOnlyList<BattleEventDto> EndTurn(BattleSession session, PlayerId owner) => session.ApplyCommand(
        new ClientBattleCommandMessage { ActorId = ToDto(owner), CommandType = OnlineBattleCommandType.EndTurn });
    private static BattleFlowController GetFlow(BattleSession session) =>
        (BattleFlowController)typeof(BattleSession).GetField("_battleFlowController", PrivateInstance)!.GetValue(session)!;
    private static PlayerIdDto ToDto(PlayerId owner) => owner == PlayerId.Player ? PlayerIdDto.Player : PlayerIdDto.AI;
    // CC-20261209-06: the AI must not spend its turn summoning what the opponent's Timed Bomb destroys before the
    // AI acts again, unless the summon is needed now (blocking a visible board lethal).
    private static void CheckAiAvoidsDoomedSummons(ICardDefinitionProvider provider)
    {
        var model = AiNeuralValueModel.TryGetDefault();
        IBattleCommand Decide(BattleState state, bool discount)
        {
            var options = AiSearchOptions.CreatePhaseTwoNeural(model);
            options.DiscountTimedBombDoomedOccupants = discount;
            return new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options)
                .GetNextCommand(AiBattleStateCopy.Create(state, hidePrivateZones: true));
        }
        static string Describe(IBattleCommand c) => c switch
        {
            PlayBuildingCardCommand b => $"building {b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row}",
            PlayUnitCardCommand u => $"unit {u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
            CastDamageSpellCommand d => $"spell {d.CardId}->{d.TargetCoord.Column},{d.TargetCoord.Row}",
            _ => c.GetType().Name
        };

        // 1. The reported case: the opponent just cast a bomb (2 turn starts left during the AI turn) and the AI
        //    holds Merchant Caravan (20 HP building). The caravan dies before its first Gold production.
        var caravan = CreateDoomedSummonState(bombTriggersLeft: 2);
        caravan.AI.Hand.Add("MerchantCaravan");
        caravan.AI.Resources.Add(new ResourceSet(0, 5, 0, 0));
        var withDiscount = Decide(caravan, true);
        var withoutDiscount = Decide(caravan, false);
        Require(!(withDiscount is PlayBuildingCardCommand b1 && b1.CardId == "MerchantCaravan"),
            "AI summoned Merchant Caravan into an opponent Timed Bomb that destroys it before it produces: " + Describe(withDiscount));
        Console.WriteLine($"  TimedBomb AI: caravan into a 2-left bomb -> {Describe(withDiscount)} (discount off: {Describe(withoutDiscount)})");

        // 2. A summon that survives the blast (Emei Abbot, 50 HP) is still preferred over the doomed caravan.
        var sturdy = CreateDoomedSummonState(bombTriggersLeft: 2);
        sturdy.AI.Hand.Add("MerchantCaravan");
        sturdy.AI.Hand.Add("EmeiAbbot");
        sturdy.AI.Resources.Add(new ResourceSet(0, 5, 0, 0));
        var sturdyChoice = Decide(sturdy, true);
        Require(!(sturdyChoice is PlayBuildingCardCommand b2 && b2.CardId == "MerchantCaravan"),
            "AI chose the doomed caravan over a summon that survives the bomb: " + Describe(sturdyChoice));
        Console.WriteLine($"  TimedBomb AI: caravan or Emei Abbot -> {Describe(sturdyChoice)}");

        // 3. A spell with real value now is used instead of the doomed caravan.
        var spell = CreateDoomedSummonState(bombTriggersLeft: 2);
        spell.AI.Hand.Add("MerchantCaravan");
        spell.AI.Hand.Add("RPG");
        spell.AI.Resources.Add(new ResourceSet(0, 5, 4, 0));
        var archer = new UnitState("enemy-archer", "ElfLongbowScout", PlayerId.Player, new TileCoord(1, 1), AttackType.Ranged, 20, 40, true, false, 0);
        spell.PlayerBoard.Place(archer.Position, archer);
        var spellChoice = Decide(spell, true);
        Require(!(spellChoice is PlayBuildingCardCommand b3 && b3.CardId == "MerchantCaravan"),
            "AI spent its turn on the doomed caravan instead of the useful spell: " + Describe(spellChoice));
        Console.WriteLine($"  TimedBomb AI: caravan or RPG on a 40 HP archer -> {Describe(spellChoice)}");

        // 5. Opposite direction: the AI's own bomb lands at the opponent's next turn start (1 left during the AI turn), so
        //    the opponent's 20 HP unit dies before it can act. The planner's projected state already resolves that blast
        //    (CC-20261209-07 measured an extra evaluator discount at 46.9% and dropped it), so RPG is not spent on it.
        var own = CreateDoomedSummonState(bombTriggersLeft: 3);
        own.PersistentEffects.Clear();
        own.PersistentEffects.Add(new PersistentEffectState(
            TimedBombRules.CardId, PlayerId.AI, TimedBombRules.EffectId,
            7, "Detonates at the third turn start after it is cast.", new ResourceSet(),
            remainingTriggers: 1, effectDamage: TimedBombRules.BaseDamage,
            effectDamageType: DamageType.Physical, totalTriggers: TimedBombRules.TurnStartsUntilDetonation));
        own.AI.Hand.Add("RPG");
        own.AI.Resources.Add(new ResourceSet(0, 0, 4, 0));
        var doomedEnemy = new UnitState("enemy-doomed", "Goblin", PlayerId.Player, new TileCoord(1, 1), AttackType.Ranged, 10, 20, true, false, 0);
        own.PlayerBoard.Place(doomedEnemy.Position, doomedEnemy);
        var ownChoice = Decide(own, true);
        Require(!(ownChoice is CastDamageSpellCommand rpg && rpg.TargetCoord == doomedEnemy.Position),
            "AI spent RPG on an opponent unit its own Timed Bomb destroys before that unit can act: " + Describe(ownChoice));
        Console.WriteLine($"  TimedBomb AI: own bomb dooms the target -> {Describe(ownChoice)}");

        // 4. Needed summon: a doomed blocker still saves the master from a visible board lethal this turn.
        var guard = CreateDoomedSummonState(bombTriggersLeft: 2);
        guard.AI.Master.CurrentHp = 25;
        guard.AI.Hand.Add("Goblin");
        guard.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
        var brute = new UnitState("enemy-brute", "Orge", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 30, 100, false, false, 0);
        brute.HasSummoningSickness = false;
        brute.RemainingAttacksThisTurn = 1;
        guard.PlayerBoard.Place(brute.Position, brute);
        var guardChoice = Decide(guard, true);
        Require(guardChoice is PlayUnitCardCommand g && g.TargetCoord == new TileCoord(2, 0),
            "A doomed blocker must still be summoned in front of the master against a visible board lethal: " + Describe(guardChoice));
        Console.WriteLine($"  TimedBomb AI: lethal guard under a bomb -> {Describe(guardChoice)}");
    }

    private static BattleState CreateDoomedSummonState(int bombTriggersLeft)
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
        state.RestoreRuntimeState(9, PlayerId.AI, PhaseType.Main);
        state.PersistentEffects.Add(new PersistentEffectState(
            TimedBombRules.CardId, PlayerId.Player, TimedBombRules.EffectId,
            8, "Detonates at the third turn start after it is cast.", new ResourceSet(),
            remainingTriggers: bombTriggersLeft, effectDamage: TimedBombRules.BaseDamage,
            effectDamageType: DamageType.Physical, totalTriggers: TimedBombRules.TurnStartsUntilDetonation));
        return state;
    }

    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
