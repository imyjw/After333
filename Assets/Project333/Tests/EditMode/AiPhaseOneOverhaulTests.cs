using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class AiPhaseOneOverhaulTests
    {
        private static ICardDefinitionProvider LoadRealProvider()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath,
                "Project333/Resources/Project333/Data/cards.json"));
            return JsonCardDefinitionDatabase.FromJson(json).CreateProvider();
        }

        private static BattleState CreateCleanMainState(PlayerId activePlayer = PlayerId.AI)
        {
            var deck = Enumerable.Repeat("Goblin", 20).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, activePlayer));
            state.SetPhase(PhaseType.Main);
            foreach (var player in new[] { state.Player, state.AI })
            {
                foreach (var id in player.Hand.CardIds.ToArray()) player.Hand.Remove(id);
                player.Resources.Spend(player.Resources.Clone());
                player.Master.RemainingAttacksThisTurn = 0;
            }
            return state;
        }

        private static void Execute(BattleState state, ICardDefinitionProvider provider, IBattleCommand command)
        {
            new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(new TargetingService(), new System.Random(41).Next),
                new EndTurnService(new System.Random(41)))
                .Execute(state, PlayerId.AI, command);
        }

        [Test]
        public void MulliganPolicy_KeepsEconomyAndEarlyCurve_ReplacesHeavyAndDeadTurnOneSpells()
        {
            var provider = LoadRealProvider();
            var policy = new AiMulliganPolicy();
            var hand = new[] { "GoldMiner", "Goblin", "RedDragon", "Meteor", "Daehwandan" };

            var toReplace = policy.SelectCardsToReplace(hand, isFirstPlayer: true, provider);

            Assert.That(toReplace, Does.Not.Contain("GoldMiner"));
            Assert.That(toReplace, Does.Not.Contain("Goblin"));
            Assert.That(toReplace, Does.Contain("RedDragon"));
            Assert.That(toReplace, Does.Contain("Meteor"));
            Assert.That(toReplace, Does.Contain("Daehwandan"));
        }

        [Test]
        public void UpgradeLevelPolicy_GoldDungeonFloorsPlayerDeckAverage_NormalBattleScalesWithWinsAndDeck()
        {
            var provider = LoadRealProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var lv0 = new Dictionary<string, int>();
            var lv1 = new Dictionary<string, int> { ["Goblin"] = 1 };
            var lv2 = new Dictionary<string, int> { ["Goblin"] = 2 };
            var lv3 = new Dictionary<string, int> { ["Goblin"] = 3 };

            // Gold dungeon (CC-20261210-05): floor of the player's upgradeable-card average, Lv.0..Lv.3.
            // Run wins are ignored, and an un-upgraded player faces an un-upgraded AI.
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(deck, lv0, provider), Is.EqualTo(0));
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(deck, lv1, provider), Is.EqualTo(1));
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(deck, lv2, provider), Is.EqualTo(2));
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(deck, lv3, provider), Is.EqualTo(3));

            // Mixed deck: 17 Goblin + 16 Cerberus (both upgradeable). The AI never exceeds the average.
            var mixedDeck = Enumerable.Repeat("Goblin", 17).Concat(Enumerable.Repeat("Cerberus", 16)).ToArray();
            var fewUpgrades = new Dictionary<string, int> { ["Goblin"] = 1 }; // avg 17/33 = 0.52
            var mostlyHigh = new Dictionary<string, int> { ["Goblin"] = 3 }; // avg 51/33 = 1.55
            var nearMax = new Dictionary<string, int> { ["Goblin"] = 3, ["Cerberus"] = 2 }; // avg 83/33 = 2.52
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(mixedDeck, fewUpgrades, provider), Is.EqualTo(0));
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(mixedDeck, mostlyHigh, provider), Is.EqualTo(1));
            Assert.That(AiUpgradeLevelPolicy.ResolveGoldDungeonLevel(mixedDeck, nearMax, provider), Is.EqualTo(2));

            // Lv.0 target leaves every AI card un-upgraded.
            Assert.That(AiUpgradeLevelPolicy.BuildAiCardUpgradeLevels(deck, provider, 0), Is.Empty);

            // Normal battle target average (CC-20261210-10): player's average + 0.125 per 5 run wins, max +0.75, Lv.0..3.
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(0, deck, lv0, provider), Is.EqualTo(0.0).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(4, deck, lv0, provider), Is.EqualTo(0.0).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(5, deck, lv0, provider), Is.EqualTo(0.125).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(14, deck, lv1, provider), Is.EqualTo(1.25).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(29, deck, lv2, provider), Is.EqualTo(2.625).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(30, deck, lv0, provider), Is.EqualTo(0.75).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(32, deck, lv1, provider), Is.EqualTo(1.75).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(99, deck, lv1, provider), Is.EqualTo(1.75).Within(1e-9));
            Assert.That(AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(30, deck, lv3, provider), Is.EqualTo(3.0).Within(1e-9));

            // Non-upgradeable cards remain excluded (Lv.0), while upgradeable cards get targetLevel.
            var aiDeck = new[] { "Goblin", "PowerPlant", "ManaStone" };
            var built = AiUpgradeLevelPolicy.BuildAiCardUpgradeLevels(aiDeck, provider, 2);
            Assert.That(built["Goblin"], Is.EqualTo(2));
            Assert.That(built.ContainsKey("ManaStone"), Is.EqualTo(CardUpgradeRules.IsCardUpgradeable(provider.GetRequired("ManaStone"))));
        }

        [Test]
        public void UpgradeLevelPolicy_NormalBattleSplitsAiLevelsToMatchTargetAverage()
        {
            var provider = LoadRealProvider();
            // 11 distinct upgradeable cards x 3 copies = 33 cards.
            var upgradeableIds = provider.GetAll()
                .Where(CardUpgradeRules.IsCardUpgradeable)
                .Select(def => def.CardId)
                .OrderBy(id => id, StringComparer.Ordinal)
                .Take(11)
                .ToArray();
            Assert.That(upgradeableIds.Length, Is.EqualTo(11));
            var aiDeck = upgradeableIds.SelectMany(id => Enumerable.Repeat(id, 3)).ToArray();

            double CopyWeightedAverage(Dictionary<string, int> levels) =>
                aiDeck.Average(id => levels.TryGetValue(id, out var lv) ? lv : 0);

            // Integer targets: every upgradeable card at that level (Lv.0 entries omitted).
            Assert.That(AiUpgradeLevelPolicy.BuildProportionalAiCardUpgradeLevels(aiDeck, provider, 0.0, new System.Random(1)), Is.Empty);
            var allTwo = AiUpgradeLevelPolicy.BuildProportionalAiCardUpgradeLevels(aiDeck, provider, 2.0, new System.Random(1));
            Assert.That(upgradeableIds.All(id => allTwo[id] == 2), Is.True);
            var allThree = AiUpgradeLevelPolicy.BuildProportionalAiCardUpgradeLevels(aiDeck, provider, 3.0, new System.Random(1));
            Assert.That(upgradeableIds.All(id => allThree[id] == 3), Is.True);

            // Fractional targets: only floor/ceil levels are used and the copy-weighted average stays
            // within two copies (of 33) of the target, for several random seeds.
            foreach (var target in new[] { 0.125, 0.5, 0.75, 1.25, 1.5, 2.625 })
            {
                for (var seed = 0; seed < 20; seed++)
                {
                    var levels = AiUpgradeLevelPolicy.BuildProportionalAiCardUpgradeLevels(
                        aiDeck, provider, target, new System.Random(seed));
                    var floor = (int)Math.Floor(target);
                    Assert.That(upgradeableIds.All(id =>
                    {
                        var lv = levels.TryGetValue(id, out var v) ? v : 0;
                        return lv == floor || lv == floor + 1;
                    }), Is.True, $"target {target} seed {seed}: only Lv.{floor}/Lv.{floor + 1} expected");
                    Assert.That(CopyWeightedAverage(levels), Is.EqualTo(target).Within(2.0 / 33.0 + 1e-9),
                        $"target {target} seed {seed}");
                }
            }

            // Beginner protection: an un-upgraded player at 0-4 wins faces an un-upgraded AI.
            var beginnerTarget = AiUpgradeLevelPolicy.ResolveNormalBattleTargetAverage(
                3, Enumerable.Repeat("Goblin", 33).ToArray(), new Dictionary<string, int>(), provider);
            Assert.That(AiUpgradeLevelPolicy.BuildProportionalAiCardUpgradeLevels(aiDeck, provider, beginnerTarget, new System.Random(7)), Is.Empty);

            // Random choice of which IDs go up varies by seed (not always the same cards).
            var distinctSplits = Enumerable.Range(0, 20)
                .Select(seed => string.Join(",", AiUpgradeLevelPolicy
                    .BuildProportionalAiCardUpgradeLevels(aiDeck, provider, 1.5, new System.Random(seed))
                    .Where(pair => pair.Value == 2).Select(pair => pair.Key).OrderBy(k => k, StringComparer.Ordinal)))
                .Distinct()
                .Count();
            Assert.That(distinctSplits, Is.GreaterThan(1));
        }

        [Test]
        public void LethalSolver_FindsFiveStepLethalChainBeyondDepthThree()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 40;

            // Player has a front-row blocker at (2,0) with 20 HP protecting Master at (2,1).
            var blocker = new UnitState("enemy-blocker", "Goblin", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 0, 20, false, false, 0);
            state.PlayerBoard.Place(blocker.Position, blocker);

            // AI has 5 melee attackers (each 10 ATK): needs 2 hits to clear blocker + 4 hits = wait, make 5 attackers of 12 ATK (2 hits clear 20 HP + 3 hits = 36 -> make enemy master 36 HP!).
            state.Player.Master.CurrentHp = 36;
            for (var col = 0; col < 5; col++)
            {
                var u = new UnitState($"ai-{col}", "Goblin", PlayerId.AI, new TileCoord(col, 0),
                    AttackType.Melee, 12, 30, false, false, 0);
                u.HasSummoningSickness = false;
                u.RemainingAttacksThisTurn = 1;
                state.AIBoard.Place(u.Position, u);
            }

            var planner = new AiDecisionService(provider);
            for (var step = 0; step < 5 && !state.IsEnded; step++)
            {
                var cmd = planner.GetNextCommand(state);
                if (step == 0)
                {
                    Assert.That(planner.LastFoundDedicatedLethal, Is.True, "Dedicated lethal solver should find the 5-step lethal chain.");
                }
                else
                {
                    Assert.That(planner.LastUsedCachedPlan, Is.True, "Follow-up lethal steps should reuse the cached lethal plan at 0 simulations.");
                    Assert.That(planner.LastSimulationCount, Is.EqualTo(0));
                }
                Execute(state, provider, cmd);
            }

            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void OpponentReply_DefendsAgainstVisibleOpponentBoardLethal()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.AI.Master.CurrentHp = 25;
            state.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            state.AI.Hand.Add("Goblin");

            // Enemy has a huge melee attacker that will kill AI Master next turn unless AI places a front-row blocker at (2,0).
            var threat = new UnitState("enemy-boss", "Orge", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 30, 100, false, false, 0);
            threat.HasSummoningSickness = false;
            threat.RemainingAttacksThisTurn = 1;
            state.PlayerBoard.Place(threat.Position, threat);

            var planner = new AiDecisionService(provider);
            var cmd = planner.GetNextCommand(state);

            Assert.That(cmd, Is.TypeOf<PlayUnitCardCommand>());
            var play = (PlayUnitCardCommand)cmd;
            Assert.That(play.TargetCoord, Is.EqualTo(new TileCoord(2, 0)),
                "2-Ply opponent reply must block column 2 in front of the AI Master to prevent next-turn lethal.");
        }

        [Test]
        public void WhitePhosphorusGrenade_AiAvoidsSummoningIntoBurnZoneAndEscapesIt()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            // Active White Phosphorus Grenade burning columns 0..1 on AI board.
            state.PersistentEffects.Add(new PersistentEffectState(
                WhitePhosphorusGrenadeRules.CardId,
                PlayerId.Player,
                WhitePhosphorusGrenadeRules.EffectId,
                state.TurnNumber,
                "burn",
                new ResourceSet(),
                remainingTriggers: 3,
                effectDamage: 20,
                effectDamageType: DamageType.Fixed,
                targetStartColumn: 0));

            // Movable AI unit inside burn zone (columns 0..1) should escape to column >= 2 before ending turn.
            var trapped = new UnitState("ai-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 5, 15, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            trapped.HasSummoningSickness = false;
            trapped.RemainingAttacksThisTurn = 0;
            state.AIBoard.Place(trapped.Position, trapped);

            var planner = new AiDecisionService(provider);
            var cmd = planner.GetNextCommand(state);

            Assert.That(cmd, Is.TypeOf<MoveOccupantCommand>());
            var move = (MoveOccupantCommand)cmd;
            Assert.That(move.From, Is.EqualTo(new TileCoord(0, 0)));
            Assert.That(WhitePhosphorusGrenadeRules.ContainsColumn(0, move.To.Column), Is.False,
                "Unit must escape outside White Phosphorus Grenade columns 0..1.");
        }

        [Test]
        public void TurnPlanCache_InvalidatesAndReplansSafelyWhenLiveStateDiverges()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 20;

            var u1 = new UnitState("ai-1", "Goblin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 10, 30, false, false, 0);
            var u2 = new UnitState("ai-2", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 10, 30, false, false, 0);
            u1.HasSummoningSickness = false; u1.RemainingAttacksThisTurn = 1;
            u2.HasSummoningSickness = false; u2.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(u1.Position, u1);
            state.AIBoard.Place(u2.Position, u2);

            var planner = new AiDecisionService(provider);
            var first = planner.GetNextCommand(state);
            Execute(state, provider, first);

            // Simulate an unexpected external state change (e.g. enemy trap healed master or spawned a blocker).
            state.Player.Master.CurrentHp = 100;
            var second = planner.GetNextCommand(state);
            Assert.That(planner.LastUsedCachedPlan, Is.False, "Divergent state must invalidate cached continuation.");
            Assert.DoesNotThrow(() => Execute(state, provider, second));
        }

        [Test]
        public void LethalSolver_UsesFormlessPoisionToClearBlockerAndFinishMaster()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 30;
            state.AI.Resources.Add(new ResourceSet(0, FormlessPoisionRules.QiCost, 0, 0));
            state.AI.Hand.Add(FormlessPoisionRules.CardId);

            // Huge front-row blocker protects enemy Master at (2,1).
            var blocker = new UnitState("enemy-wall", "Orge", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 0, 200, false, false, 0);
            state.PlayerBoard.Place(blocker.Position, blocker);

            // AI melee attacker has exact lethal if the blocker is destroyed.
            var attacker = new UnitState("ai-striker", "Orge", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 30, 50, false, false, 0);
            attacker.HasSummoningSickness = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(attacker.Position, attacker);

            var planner = new AiDecisionService(provider);
            var first = planner.GetNextCommand(state);
            Assert.That(planner.LastFoundDedicatedLethal, Is.True);
            Assert.That(first, Is.TypeOf<CastScriptedSpellCommand>());
            var cast = (CastScriptedSpellCommand)first;
            Assert.That(cast.CardId, Is.EqualTo(FormlessPoisionRules.CardId));
            Assert.That(cast.TargetOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(cast.TargetCoord, Is.EqualTo(new TileCoord(2, 0)));

            Execute(state, provider, first);
            var second = planner.GetNextCommand(state);
            Execute(state, provider, second);

            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void LethalSolver_UsesGuToStealBlockerAndFinishMaster()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 30;
            state.AI.Resources.Add(new ResourceSet(0, GuRules.QiCost, 0, 0));
            state.AI.Hand.Add(GuRules.CardId);

            var blocker = new UnitState("enemy-wall", "Orge", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 0, 200, false, false, 0);
            state.PlayerBoard.Place(blocker.Position, blocker);

            var attacker = new UnitState("ai-striker", "Orge", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 30, 50, false, false, 0);
            attacker.HasSummoningSickness = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(attacker.Position, attacker);

            var planner = new AiDecisionService(provider);
            var first = planner.GetNextCommand(state);
            Assert.That(planner.LastFoundDedicatedLethal, Is.True);
            Assert.That(first, Is.TypeOf<CastScriptedSpellCommand>());
            var cast = (CastScriptedSpellCommand)first;
            Assert.That(cast.CardId, Is.EqualTo(GuRules.CardId));
            Assert.That(cast.TargetCoord, Is.EqualTo(new TileCoord(2, 0)));

            Execute(state, provider, first);
            var second = planner.GetNextCommand(state);
            Execute(state, provider, second);

            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void LethalSolver_UsesJetpackToBypassFrontRowBlockerAndFinishMaster()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 30;
            state.AI.Resources.Add(new ResourceSet(0, 0, JetpackRules.PowerCost, 0));
            state.AI.Hand.Add(JetpackRules.CardId);

            var blocker = new UnitState("enemy-wall", "Orge", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 0, 200, false, false, 0);
            state.PlayerBoard.Place(blocker.Position, blocker);

            var attacker = new UnitState("ai-striker", "Orge", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 30, 50, false, false, 0);
            attacker.HasSummoningSickness = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(attacker.Position, attacker);

            var planner = new AiDecisionService(provider);
            var first = planner.GetNextCommand(state);
            Assert.That(planner.LastFoundDedicatedLethal, Is.True);
            Assert.That(first, Is.TypeOf<CastScriptedSpellCommand>());
            var cast = (CastScriptedSpellCommand)first;
            Assert.That(cast.CardId, Is.EqualTo(JetpackRules.CardId));
            Assert.That(cast.TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(cast.TargetCoord, Is.EqualTo(new TileCoord(1, 0)));

            Execute(state, provider, first);
            var second = planner.GetNextCommand(state);
            Execute(state, provider, second);

            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void LethalSolver_UsesWhitePhosphorusGrenadeForEndTurnBurnLethal()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 18;
            state.AI.Resources.Add(new ResourceSet(0, 0, WhitePhosphorusGrenadeRules.PowerCost, 0));
            state.AI.Hand.Add(WhitePhosphorusGrenadeRules.CardId);

            var planner = new AiDecisionService(provider);
            var first = planner.GetNextCommand(state);
            Assert.That(planner.LastFoundDedicatedLethal, Is.True);
            Assert.That(first, Is.TypeOf<CastScriptedSpellCommand>());
            var cast = (CastScriptedSpellCommand)first;
            Assert.That(cast.CardId, Is.EqualTo(WhitePhosphorusGrenadeRules.CardId));
            Assert.That(WhitePhosphorusGrenadeRules.ContainsColumn(cast.TargetCoord.Column, state.Player.Master.Position.Column), Is.True);

            Execute(state, provider, first);
            var second = planner.GetNextCommand(state);
            Assert.That(second, Is.TypeOf<EndTurnCommand>());
            Execute(state, provider, second);

            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void ActionGenerator_SmartPruningSkipsEnemyShieldBuffsAndIllegalControlTargets()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.AI.Resources.Add(new ResourceSet(20, 20, 20, 20));
            state.AI.Hand.Add(ManaShieldRules.CardId);
            state.AI.Hand.Add(PlasmaShieldRules.CardId);
            state.AI.Hand.Add(GuRules.CardId);
            state.AI.Hand.Add(HuanShuRules.CardId);
            state.AI.Hand.Add("CheonraJimang");
            state.AI.Hand.Add(FireSpearRules.CardId);

            var ally = new UnitState("ai-u", "Goblin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 10, 20, false, false, 0);
            state.AIBoard.Place(ally.Position, ally);

            var enemyUnit = new UnitState("pl-u", "Goblin", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 10, 20, false, false, 0);
            var enemyBuilding = new BuildingState("pl-b", "PowerPlant", PlayerId.Player, new TileCoord(1, 0), canAttack: false, attack: 0, maxHp: 20);
            var hiddenEnemy = new UnitState("pl-h", "Goblin", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 10, 20, false, false, 0, hasHiding: true);
            state.PlayerBoard.Place(enemyUnit.Position, enemyUnit);
            state.PlayerBoard.Place(enemyBuilding.Position, enemyBuilding);
            state.PlayerBoard.Place(hiddenEnemy.Position, hiddenEnemy);

            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator")!;
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() })!;
            var actions = (System.Collections.IEnumerable)genType.GetMethod("Generate")!.Invoke(gen, new object[] { state })!;
            var commands = new List<CastScriptedSpellCommand>();
            foreach (var action in actions)
            {
                var cmds = (IBattleCommand[])action.GetType().GetField("Commands")!.GetValue(action)!;
                if (cmds.Length > 0 && cmds[0] is CastScriptedSpellCommand sc) commands.Add(sc);
            }

            // Shield spells must only target AI's own board, never enemy units/buildings.
            Assert.That(commands.Any(c => c.CardId == ManaShieldRules.CardId && c.TargetOwnerId == PlayerId.AI), Is.True);
            Assert.That(commands.Any(c => c.CardId == ManaShieldRules.CardId && c.TargetOwnerId == PlayerId.Player), Is.False);
            Assert.That(commands.Any(c => c.CardId == PlasmaShieldRules.CardId && c.TargetOwnerId == PlayerId.AI), Is.True);
            Assert.That(commands.Any(c => c.CardId == PlasmaShieldRules.CardId && c.TargetOwnerId == PlayerId.Player), Is.False);

            // Gu / HuanShu / CheonraJimang must skip enemy Master, Buildings, and Hidden units while keeping legal visible enemy units.
            foreach (var spellId in new[] { GuRules.CardId, HuanShuRules.CardId, "CheonraJimang" })
            {
                var spellCmds = commands.Where(c => c.CardId == spellId).ToList();
                Assert.That(spellCmds.Select(c => c.TargetCoord), Is.EqualTo(new[] { enemyUnit.Position }),
                    $"{spellId} should only propose legal visible enemy unit targets.");
            }

            // FireSpear on own board with no destruction-effect occupant is pruned; enemy columns remain.
            Assert.That(commands.Any(c => c.CardId == FireSpearRules.CardId && c.TargetOwnerId == PlayerId.AI), Is.False);
            Assert.That(commands.Any(c => c.CardId == FireSpearRules.CardId && c.TargetOwnerId == PlayerId.Player), Is.True);
        }

        [Test]
        public void OpponentReply_DetectsMultiHitFocusFireBoardLethalThroughBlocker()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.AI.Master.CurrentHp = 18;
            state.AI.Resources.Add(new ResourceSet(0, FormlessPoisionRules.QiCost, 0, 0));
            state.AI.Hand.Add(FormlessPoisionRules.CardId);

            // AI already has a 30-HP front-row blocker at (2,0) protecting Master at (2,1).
            var wall = new UnitState("ai-wall", "Orge", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 0, 30, false, false, 0);
            wall.RemainingAttacksThisTurn = 0;
            state.AIBoard.Place(wall.Position, wall);

            // Opponent has 3 melee attackers (20 ATK each): 2 hits break the 30-HP wall, 3rd hit kills 18-HP AI Master!
            for (var col = 0; col < 3; col++)
            {
                var enemy = new UnitState($"en-{col}", "OrcWarrior", PlayerId.Player, new TileCoord(col, 0),
                    AttackType.Melee, 20, 60, false, false, 0);
                enemy.HasSummoningSickness = false;
                enemy.RemainingAttacksThisTurn = 1;
                state.PlayerBoard.Place(enemy.Position, enemy);
            }

            // AI must destroy one of the 3 attackers with FormlessPoision instead of ending turn and dying to 3-hit focus fire.
            var planner = new AiDecisionService(provider);
            var cmd = planner.GetNextCommand(state);
            Assert.That(cmd, Is.TypeOf<CastScriptedSpellCommand>());
            Assert.That(((CastScriptedSpellCommand)cmd).CardId, Is.EqualTo(FormlessPoisionRules.CardId));
        }

        [Test]
        public void ActionGenerator_PrioritizesMultiHitBuffAndHighThreatRemoval()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.AI.Resources.Add(new ResourceSet(0, 10, 10, 0));
            state.AI.Hand.Add(BioEnhancerRules.CardId);
            state.AI.Hand.Add(FormlessPoisionRules.CardId);

            var plainAlly = new UnitState("ai-gob", "Goblin", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 10, 20, false, false, 0);
            var cerberus = new UnitState("ai-cerb", "Cerberus", PlayerId.AI, new TileCoord(4, 0),
                AttackType.Melee, 10, 30, false, false, 0, hitsPerAttack: 3);
            state.AIBoard.Place(plainAlly.Position, plainAlly);
            state.AIBoard.Place(cerberus.Position, cerberus);

            var smallEnemy = new UnitState("pl-gob", "Goblin", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 5, 10, false, false, 0);
            var dragon = new UnitState("pl-drg", "RedDragon", PlayerId.Player, new TileCoord(4, 0),
                AttackType.Ranged, 20, 60, false, false, 0);
            state.PlayerBoard.Place(smallEnemy.Position, smallEnemy);
            state.PlayerBoard.Place(dragon.Position, dragon);

            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator")!;
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() })!;
            var actions = (System.Collections.IEnumerable)genType.GetMethod("Generate")!.Invoke(gen, new object[] { state })!;
            var scripted = new List<CastScriptedSpellCommand>();
            foreach (var action in actions)
            {
                var cmds = (IBattleCommand[])action.GetType().GetField("Commands")!.GetValue(action)!;
                if (cmds.Length > 0 && cmds[0] is CastScriptedSpellCommand sc) scripted.Add(sc);
            }

            var firstBio = scripted.First(c => c.CardId == BioEnhancerRules.CardId);
            var firstPoison = scripted.First(c => c.CardId == FormlessPoisionRules.CardId);
            Assert.That(firstBio.TargetCoord, Is.EqualTo(cerberus.Position),
                "BioEnhancer should prioritize 3-hit Cerberus ahead of plain 1-hit Goblin.");
            Assert.That(firstPoison.TargetCoord, Is.EqualTo(dragon.Position),
                "FormlessPoision should prioritize RedDragon ahead of plain Goblin.");
        }

        [Test]
        public void MulliganPolicy_KeepsRandomBoxAndGuardsHeavyScienceUpkeepWithoutPower()
        {
            var provider = LoadRealProvider();
            var policy = new AiMulliganPolicy();

            // 2nd player (4 gold): RandomBox is free keep; BiochemicalBomb (turn-1 dead) & A-212 (upkeep 2 without power gen) replaced.
            var noPowerHand = new[] { "RandomBox", "BiochemicalBomb", "A-212", "Goblin", "OrcWarrior" };
            var replaceNoPower = policy.SelectCardsToReplace(noPowerHand, isFirstPlayer: false, provider);
            Assert.That(replaceNoPower, Does.Not.Contain("RandomBox"));
            Assert.That(replaceNoPower, Does.Contain("BiochemicalBomb"));
            // RandomBox counts as a power generator; test pure non-power hand separately for A-212 upkeep guard.
            var pureNoPowerHand = new[] { "Goblin", "A-212", "BiochemicalBomb", "Skeleton", "OrcWarrior" };
            var replacePure = policy.SelectCardsToReplace(pureNoPowerHand, isFirstPlayer: false, provider);
            Assert.That(replacePure, Does.Contain("A-212"));
            Assert.That(replacePure, Does.Contain("BiochemicalBomb"));

            // With PowerPlant present, A-212 is safe to keep as a Turn-2 curve unit.
            var withPowerHand = new[] { "PowerPlant", "A-212", "Goblin", "Skeleton", "OrcWarrior" };
            var replaceWithPower = policy.SelectCardsToReplace(withPowerHand, isFirstPlayer: false, provider);
            Assert.That(replaceWithPower, Does.Not.Contain("PowerPlant"));
            Assert.That(replaceWithPower, Does.Not.Contain("A-212"));

            // With PowerSatellite present, both PowerSatellite and A-212 are kept.
            var withSatelliteHand = new[] { PowerSatelliteRules.CardId, "A-212", "Goblin", "Skeleton", "OrcWarrior" };
            var replaceWithSatellite = policy.SelectCardsToReplace(withSatelliteHand, isFirstPlayer: false, provider);
            Assert.That(replaceWithSatellite, Does.Not.Contain(PowerSatelliteRules.CardId));
            Assert.That(replaceWithSatellite, Does.Not.Contain("A-212"));
        }

        [Test]
        public void PowerSatellite_AiSummonsHeavyUpkeepUnitAdjacentAndPlacesSatelliteAdjacent()
        {
            var provider = LoadRealProvider();
            var planner = new AiDecisionService(provider);

            // Case 1: PowerSatellite already on (1,1); AI summons SkyBattleship orthogonally adjacent to waive upkeep 3.
            var state1 = CreateCleanMainState();
            state1.AI.Resources.Add(new ResourceSet(0, 0, 12, 0));
            state1.AI.Hand.Add("SkyBattleship");
            var sat = new BuildingState("ai-sat", PowerSatelliteRules.CardId, PlayerId.AI, new TileCoord(1, 1),
                canAttack: false, attack: 0, maxHp: PowerSatelliteRules.BaseHealth, damageType: DamageType.None);
            state1.AIBoard.Place(sat.Position, sat);

            RunAiMainPhase(planner, provider, state1);
            var summonedShip = state1.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.CardId == "SkyBattleship");
            Assert.That(summonedShip, Is.Not.Null, "AI should summon SkyBattleship.");
            Assert.That(PowerSatelliteRules.IsUpkeepExempt(state1.AIBoard, summonedShip!), Is.True,
                $"Expected SkyBattleship adjacent to PowerSatellite at {sat.Position}, got {summonedShip!.Position}");

            // Case 2: SkyBattleship already on (0,1); AI places PowerSatellite orthogonally adjacent to waive upkeep 3.
            var state2 = CreateCleanMainState();
            state2.AI.Resources.Add(new ResourceSet(0, 0, 3, 0));
            state2.AI.Hand.Add(PowerSatelliteRules.CardId);
            var ship = new UnitState("ai-ship", "SkyBattleship", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Ranged, 100, 90, canMove: true, isScience: true, sciencePowerUpkeep: 3,
                damageType: DamageType.Physical, hasFlying: true, races: new[] { UnitRace.Robot });
            state2.AIBoard.Place(ship.Position, ship);

            RunAiMainPhase(planner, provider, state2);
            var summonedSat = state2.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.CardId == PowerSatelliteRules.CardId);
            Assert.That(summonedSat, Is.Not.Null, "AI should summon PowerSatellite.");
            Assert.That(PowerSatelliteRules.IsUpkeepExempt(state2.AIBoard, ship), Is.True,
                $"Expected PowerSatellite adjacent to SkyBattleship at {ship.Position}, got {summonedSat!.Position}");
        }

        [Test]
        public void PowerSatellite_AiMovesUpkeepUnitIntoAdjacencyToWaiveUpkeep()
        {
            var provider = LoadRealProvider();
            var planner = new AiDecisionService(provider);

            var state = CreateCleanMainState();
            // No power/gold left: without moving next to PowerSatellite, SkyBattleship drains next turn.
            var sat = new BuildingState("ai-sat", PowerSatelliteRules.CardId, PlayerId.AI, new TileCoord(1, 1),
                canAttack: false, attack: 0, maxHp: PowerSatelliteRules.BaseHealth, damageType: DamageType.None);
            state.AIBoard.Place(sat.Position, sat);
            var ship = new UnitState("ai-ship", "SkyBattleship", PlayerId.AI, new TileCoord(4, 1),
                AttackType.Ranged, 100, 90, canMove: true, isScience: true, sciencePowerUpkeep: 3,
                damageType: DamageType.Physical, hasFlying: true, races: new[] { UnitRace.Robot });
            ship.HasSummoningSickness = true; // Cannot attack this turn; best action is moving next to PowerSatellite.
            state.AIBoard.Place(ship.Position, ship);

            RunAiMainPhase(planner, provider, state);
            Assert.That(PowerSatelliteRules.IsUpkeepExempt(state.AIBoard, ship), Is.True,
                $"Expected SkyBattleship to move adjacent to PowerSatellite at {sat.Position}, ended at {ship.Position}");
        }

        private static void RunAiMainPhase(AiDecisionService planner, ICardDefinitionProvider provider, BattleState state)
        {
            for (var step = 0; step < 12; step++)
            {
                if (state.IsEnded || state.ActivePlayerId != PlayerId.AI || state.Phase != PhaseType.Main) break;
                var cmd = planner.GetNextCommand(state);
                if (cmd == null || cmd is EndTurnCommand) break;
                Execute(state, provider, cmd);
            }
        }

        [Test]
        public void TileHazardLockdown_ScoresFrozenTargetHigherAndPrioritizesCryoOnHazardColumn()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.AI.Resources.Add(new ResourceSet(0, 0, 5, 0));
            state.AI.Hand.Add(CryoGrenadeRules.CardId);

            // Two identical enemy units: one in burning columns 0..1, one outside in column 4.
            var burningEnemy = new UnitState("pl-burn", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 40, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var safeEnemy = new UnitState("pl-safe", "OrcWarrior", PlayerId.Player, new TileCoord(4, 0),
                AttackType.Melee, 20, 40, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            state.PlayerBoard.Place(burningEnemy.Position, burningEnemy);
            state.PlayerBoard.Place(safeEnemy.Position, safeEnemy);
            state.PersistentEffects.Add(new PersistentEffectState(
                WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, WhitePhosphorusGrenadeRules.EffectId,
                1, "10턴", new ResourceSet(0, 0, 0, 0), 0, remainingTriggers: 6,
                effectDamage: 20, effectDamageType: DamageType.Physical,
                targetsOwnerBoard: false, targetStartColumn: 0));

            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalMethod = evalType.GetMethod("Evaluate");
            var movableScore = (double)evalMethod.Invoke(eval, new object[] { state });
            burningEnemy.ApplyFreeze(2);
            var frozenScore = (double)evalMethod.Invoke(eval, new object[] { state });
            Assert.That(frozenScore, Is.GreaterThan(movableScore + 15.0),
                "Freezing an enemy inside White Phosphorus should sharply increase position value.");

            // Action generator should prioritize CryoGrenade on the active White Phosphorus column (startCol=0).
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator");
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var actions = (System.Collections.IEnumerable)genType.GetMethod("Generate").Invoke(gen, new object[] { state });
            CastScriptedSpellCommand firstCryo = null;
            foreach (var action in actions)
            {
                var cmds = (IBattleCommand[])action.GetType().GetField("Commands").GetValue(action);
                if (cmds.Length > 0 && cmds[0] is CastScriptedSpellCommand sc && sc.CardId == CryoGrenadeRules.CardId)
                {
                    firstCryo = sc;
                    break;
                }
            }
            Assert.That(firstCryo, Is.Not.Null);
            Assert.That(firstCryo.TargetCoord.Column, Is.EqualTo(0),
                "CryoGrenade should prioritize the column overlapping active White Phosphorus.");
        }

        [Test]
        public void TacticalMovement_BlueDragonAimsAtHazard_R320AlignsAndRepairs_TankGuardsMaster()
        {
            var provider = LoadRealProvider();
            var planner = new AiDecisionService(provider);

            // 1. BlueDragon moves to column 4 (facing enemy column 0) to freeze an enemy trapped in White Phosphorus.
            var blueState = CreateCleanMainState();
            blueState.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));
            var blue = new UnitState("ai-blue", "BlueDragon", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Ranged, 20, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasFlying: true);
            blue.HasSummoningSickness = true;
            blueState.AIBoard.Place(blue.Position, blue);
            var enemyCarry = new UnitState("pl-tank", "Tank", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Ranged, 60, 60, canMove: true, isScience: true, sciencePowerUpkeep: 2);
            blueState.PlayerBoard.Place(enemyCarry.Position, enemyCarry);
            blueState.PersistentEffects.Add(new PersistentEffectState(
                WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, WhitePhosphorusGrenadeRules.EffectId,
                1, "10턴", new ResourceSet(0, 0, 0, 0), 0, remainingTriggers: 6,
                effectDamage: 20, effectDamageType: DamageType.Physical,
                targetsOwnerBoard: false, targetStartColumn: 0));

            RunAiMainPhase(planner, provider, blueState);
            Assert.That(blue.Position.Column, Is.EqualTo(4),
                $"BlueDragon should align to column 4 (facing enemy column 0), ended at {blue.Position}.");

            // 2. R-320 moves into damaged Tank's column (col 3) and activates free +20 HP repair.
            var r320State = CreateCleanMainState();
            var r320 = new UnitState("ai-r320", R320Rules.CardId, PlayerId.AI, new TileCoord(0, 1),
                AttackType.Melee, 3, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0, races: new[] { UnitRace.Robot });
            r320.HasSummoningSickness = true;
            var damagedTank = new UnitState("ai-tank", "Tank", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Ranged, 60, 60, canMove: true, isScience: true, sciencePowerUpkeep: 2, races: new[] { UnitRace.Robot });
            damagedTank.HasSummoningSickness = true;
            damagedTank.CurrentHp = 30;
            r320State.AIBoard.Place(r320.Position, r320);
            r320State.AIBoard.Place(damagedTank.Position, damagedTank);

            RunAiMainPhase(planner, provider, r320State);
            Assert.That(damagedTank.CurrentHp, Is.EqualTo(50),
                $"R-320 should align with damaged Tank and repair +20 HP (expected 50, got {damagedTank.CurrentHp}).");

            // 3. With Master HP 200 (>30%) and heavy enemy melee threat, tanky melee unit proposes guarding (2,0).
            var guardState = CreateCleanMainState();
            guardState.AI.Master.CurrentHp = 200;
            var troll = new UnitState("ai-troll", "Troll", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 40, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var heavyEnemy = new UnitState("pl-heavy", "Troll", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 40, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            guardState.AIBoard.Place(troll.Position, troll);
            guardState.PlayerBoard.Place(heavyEnemy.Position, heavyEnemy);

            var movePolicyType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiMovementPolicy")!;
            var scoreMethod = movePolicyType.GetMethod("Score", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
            var guardMove = new MoveOccupantCommand(new TileCoord(0, 0), new TileCoord(2, 0));
            var guardScore = (double)scoreMethod.Invoke(null, new object[] { guardState, guardMove })!;
            Assert.That(guardScore, Is.GreaterThan(0), "Tanky melee unit should get positive score to block heavy melee threat in front of Master.");
        }

        [Test]
        public void SequencingAndExactDamage_ManaPotionFlashbangHeroAntiAircraftAndZeroDmg()
        {
            var provider = LoadRealProvider();
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator")!;
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() })!;
            var genMethod = genType.GetMethod("Generate")!;

            // 1. ManaPotion pruned when no magic damage exists; prioritized ahead of Fireball when magic spell is affordable.
            var noMagicState = CreateCleanMainState();
            noMagicState.AI.Resources.Add(new ResourceSet(5, 0, 0, 0));
            noMagicState.AI.Hand.Add(ManaPotionRules.CardId);
            var noMagicCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { noMagicState })!);
            Assert.That(noMagicCmds.OfType<CastScriptedSpellCommand>().Any(c => c.CardId == ManaPotionRules.CardId), Is.False,
                "ManaPotion should not be proposed when AI has no magic damage opportunity this turn.");

            var withMagicState = CreateCleanMainState();
            withMagicState.AI.Resources.Add(new ResourceSet(5, 0, 0, 0));
            withMagicState.AI.Hand.Add("firebolt");
            withMagicState.AI.Hand.Add(ManaPotionRules.CardId);
            var enemyGob = new UnitState("pl-gob", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            withMagicState.PlayerBoard.Place(enemyGob.Position, enemyGob);
            var withMagicCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { withMagicState })!);
            var potionIdx = withMagicCmds.FindIndex(c => c is CastScriptedSpellCommand sc && sc.CardId == ManaPotionRules.CardId);
            var fireboltUnitIdx = withMagicCmds.FindIndex(c => c is CastDamageSpellCommand dc && dc.TargetCoord == enemyGob.Position);
            Assert.That(potionIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(potionIdx, Is.LessThan(fireboltUnitIdx), "ManaPotion should be explored ahead of Fireball on enemy unit.");

            // 2. Flashbang precedes attacks when an enemy is hidden; Hero kill beats Goblin kill; AntiAircraftGun 3x vs Flying beats 0-dmg attack.
            var combatState = CreateCleanMainState();
            combatState.AI.Resources.Add(new ResourceSet(0, 0, 2, 0));
            combatState.AI.Hand.Add(FlashbangRules.CardId);
            var aiGob = new UnitState("ai-gob", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, canMove: true, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var aiHero = new UnitState("ai-hero", HeroRules.CardId, PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 33, 33, canMove: true, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var aiAa = new UnitState("ai-aa", AntiAircraftGunRules.CardId, PlayerId.AI, new TileCoord(3, 1),
                AttackType.Ranged, 20, 30, canMove: false, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            combatState.AIBoard.Place(aiGob.Position, aiGob);
            combatState.AIBoard.Place(aiHero.Position, aiHero);
            combatState.AIBoard.Place(aiAa.Position, aiAa);

            var hiddenEnemy = new UnitState("pl-assn", AssassinRules.CardId, PlayerId.Player, new TileCoord(0, 1),
                AttackType.Melee, 25, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasHiding: true);
            var lowEnemy = new UnitState("pl-low", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 5, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var flier = new UnitState("pl-fly", "SkyBattleship", PlayerId.Player, new TileCoord(3, 1),
                AttackType.Ranged, 100, 50, canMove: true, isScience: true, sciencePowerUpkeep: 3, hasFlying: true);
            var highArmor = new UnitState("pl-arm", "ArmoredVehicle", PlayerId.Player, new TileCoord(4, 0),
                AttackType.Melee, 15, 25, canMove: true, isScience: true, sciencePowerUpkeep: 1, physicalDefense: 20);
            combatState.PlayerBoard.Place(hiddenEnemy.Position, hiddenEnemy);
            combatState.PlayerBoard.Place(lowEnemy.Position, lowEnemy);
            combatState.PlayerBoard.Place(flier.Position, flier);
            combatState.PlayerBoard.Place(highArmor.Position, highArmor);

            var combatCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { combatState })!);
            var flashIdx = combatCmds.FindIndex(c => c is CastScriptedSpellCommand sc && sc.CardId == FlashbangRules.CardId);
            var heroKillIdx = combatCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == aiHero.Position && ac.TargetCoord == lowEnemy.Position);
            var gobKillIdx = combatCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == aiGob.Position && ac.TargetCoord == lowEnemy.Position);
            var aaFlierIdx = combatCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == aiAa.Position && ac.TargetCoord == flier.Position);
            var zeroDmgIdx = combatCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == aiGob.Position && ac.TargetCoord == highArmor.Position);
            Assert.That(flashIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(heroKillIdx, Is.LessThan(gobKillIdx), "Hero kill should be prioritized ahead of Goblin kill.");
            Assert.That(aaFlierIdx, Is.LessThan(zeroDmgIdx), "AntiAircraftGun 3x lethal on Flying should rank far ahead of 0-damage attack.");
        }

        [Test]
        public void CardSynergiesAndPublicTrapProbing_GigaFactoryKillingStarAndTrapProbe()
        {
            var provider = LoadRealProvider();
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator")!;
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() })!;
            var genMethod = genType.GetMethod("Generate")!;

            var state = CreateCleanMainState();
            state.AI.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.AI.Hand.Add(KillingStarRules.CardId);
            state.Player.RestoreHiddenTrapCount(1);

            var factory = new BuildingState("ai-giga", GigaFactoryRules.CardId, PlayerId.AI, new TileCoord(0, 1),
                canAttack: false, attack: 0, maxHp: 20, damageType: DamageType.None);
            var cheapBot = new UnitState("ai-111", "A-111", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 15, 15, canMove: true, isScience: true, sciencePowerUpkeep: 1, races: new[] { UnitRace.Robot })
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var ship = new UnitState("ai-ship", "SkyBattleship", PlayerId.AI, new TileCoord(1, 1),
                AttackType.Ranged, 100, 90, canMove: true, isScience: true, sciencePowerUpkeep: 3, hasFlying: true, races: new[] { UnitRace.Robot })
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var vamp = new UnitState("ai-vamp", "Vampire", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Melee, 20, 45, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasLifeSteal: true);
            var fragile = new UnitState("ai-frag", "Goblin", PlayerId.AI, new TileCoord(4, 0),
                AttackType.Melee, 5, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            state.AIBoard.Place(factory.Position, factory);
            state.AIBoard.Place(cheapBot.Position, cheapBot);
            state.AIBoard.Place(ship.Position, ship);
            state.AIBoard.Place(vamp.Position, vamp);
            state.AIBoard.Place(fragile.Position, fragile);

            var cmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { state })!);

            var firstGiga = cmds.OfType<ActivateEffectCommand>().First(c => c.SourceCoord == factory.Position);
            Assert.That(firstGiga.TargetCoord, Is.EqualTo(ship.Position),
                "GigaFactory should prioritize copying high-cost SkyBattleship over A-111.");

            var firstKillingStar = cmds.OfType<CastScriptedSpellCommand>().First(c => c.CardId == KillingStarRules.CardId);
            Assert.That(firstKillingStar.TargetCoord, Is.EqualTo(vamp.Position),
                "KillingStar should prioritize high-HP lifesteal Vampire over fragile 10-HP Goblin.");

            var cheapMasterIdx = cmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == cheapBot.Position && ac.TargetCoord == state.Player.Master.Position);
            var shipMasterIdx = cmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == ship.Position && ac.TargetCoord == state.Player.Master.Position);
            Assert.That(cheapMasterIdx, Is.LessThan(shipMasterIdx),
                "When opponent has a public armed trap and attack is non-lethal, cheaper A-111 should probe before SkyBattleship.");
        }

        private static List<IBattleCommand> ExtractCommands(System.Collections.IEnumerable actions)
        {
            var result = new List<IBattleCommand>();
            foreach (var action in actions)
            {
                var cmds = (IBattleCommand[])action.GetType().GetField("Commands")!.GetValue(action)!;
                if (cmds.Length > 0) result.Add(cmds[0]);
            }
            return result;
        }

        [Test]
        public void PackageA_LethalSolver_FindsCryoBypass_EmpBypass_AndInHandRedDragonLethal()
        {
            var provider = LoadRealProvider();
            var planner = new AiDecisionService(provider);

            // 1. CryoGrenade freezes front-row blocker at (2,0) -> DoesNotBlockFrontRow -> Melee kills Master!
            var cryoState = CreateCleanMainState();
            cryoState.Player.Master.CurrentHp = 30;
            cryoState.AI.Resources.Add(new ResourceSet(0, 0, 1, 0));
            cryoState.AI.Hand.Add(CryoGrenadeRules.CardId);
            var wall = new UnitState("pl-wall", "Golem", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 10, 100, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            cryoState.PlayerBoard.Place(wall.Position, wall);
            var melee = new UnitState("ai-troll", "Troll", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 40, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            cryoState.AIBoard.Place(melee.Position, melee);

            var cryoCmd = planner.GetNextCommand(cryoState);
            Assert.That(cryoCmd, Is.TypeOf<CastScriptedSpellCommand>());
            Assert.That(((CastScriptedSpellCommand)cryoCmd).CardId, Is.EqualTo(CryoGrenadeRules.CardId));
            Assert.That(planner.LastFoundDedicatedLethal, Is.True, "LethalSolver should find CryoGrenade blocker-bypass lethal.");

            // 2. EMP drains Science front-row blocker at (2,0) -> DoesNotBlockFrontRow -> Melee kills Master!
            var empState = CreateCleanMainState();
            empState.Player.Master.CurrentHp = 30;
            empState.AI.Resources.Add(new ResourceSet(0, 0, 1, 0));
            empState.AI.Hand.Add(EmpRules.CardId);
            var tankWall = new UnitState("pl-tank", "Tank", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Ranged, 60, 60, canMove: true, isScience: true, sciencePowerUpkeep: 2);
            empState.PlayerBoard.Place(tankWall.Position, tankWall);
            var melee2 = new UnitState("ai-troll2", "Troll", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 40, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            empState.AIBoard.Place(melee2.Position, melee2);

            var empCmd = planner.GetNextCommand(empState);
            Assert.That(empCmd, Is.TypeOf<CastScriptedSpellCommand>());
            Assert.That(((CastScriptedSpellCommand)empCmd).CardId, Is.EqualTo(EmpRules.CardId));
            Assert.That(planner.LastFoundDedicatedLethal, Is.True, "LethalSolver should find EMP blocker-bypass lethal.");

            // 3. In-hand RedDragon summoned for immediate EndTurn 20-damage lethal!
            var redState = CreateCleanMainState();
            redState.Player.Master.CurrentHp = 18;
            redState.AI.Resources.Add(new ResourceSet(12, 0, 0, 0));
            redState.AI.Hand.Add("RedDragon");
            var redCmd = planner.GetNextCommand(redState);
            Assert.That(redCmd, Is.TypeOf<PlayUnitCardCommand>());
            Assert.That(((PlayUnitCardCommand)redCmd).CardId, Is.EqualTo("RedDragon"));
            Assert.That(planner.LastFoundDedicatedLethal, Is.True, "LethalSolver should find in-hand RedDragon end-turn lethal.");
        }

        [Test]
        public void PackageA_EndureTwoHitOrdering_StrategicTilePruning_AndMacroEval()
        {
            var provider = LoadRealProvider();
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator");
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var genMethod = genType.GetMethod("Generate");

            // 1. Small lethal attacker (20 ATK) ranks ahead of giant attacker (60 ATK) when popping 15-HP Endure unit.
            var endureState = CreateCleanMainState();
            var smallAtk = new UnitState("ai-small", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 20, 40, canMove: true, isScience: false, sciencePowerUpkeep: 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var bigAtk = new UnitState("ai-big", "Tank", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Ranged, 60, 60, canMove: true, isScience: true, sciencePowerUpkeep: 2)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var endureEnemy = new UnitState("pl-endure", "ShaolinFirstDisciple", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 15, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasEndure: true);
            endureState.AIBoard.Place(smallAtk.Position, smallAtk);
            endureState.AIBoard.Place(bigAtk.Position, bigAtk);
            endureState.PlayerBoard.Place(endureEnemy.Position, endureEnemy);

            var endureCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { endureState }));
            var smallIdx = endureCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == smallAtk.Position && ac.TargetCoord == endureEnemy.Position);
            var bigIdx = endureCmds.FindIndex(c => c is AttackCommand ac && ac.AttackerCoord == bigAtk.Position && ac.TargetCoord == endureEnemy.Position);
            Assert.That(smallIdx, Is.LessThan(bigIdx), "Smaller attacker with low overkill should pop Endure before 60-ATK Tank.");

            // 2. Strategic tile pruning trims 9 empty tiles on blank board to <= 4 distinct placements for a plain unit.
            var emptyState = CreateCleanMainState();
            emptyState.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            emptyState.AI.Hand.Add("Goblin");
            var emptyCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { emptyState }));
            var goblinPlays = emptyCmds.OfType<PlayUnitCardCommand>().Count(c => c.CardId == "Goblin");
            Assert.That(goblinPlays, Is.GreaterThanOrEqualTo(2));
            Assert.That(goblinPlays, Is.LessThanOrEqualTo(4), "Plain unit on empty board should prune symmetric tiles.");

            // 3. Big-finisher 1-turn readiness bonus rewards holding Power 7 for 10-Power SkyBattleship (+3 next-turn Gold).
            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalMethod = evalType.GetMethod("Evaluate");

            var savingState = CreateCleanMainState();
            savingState.AI.Hand.Add("SkyBattleship");
            savingState.AI.Resources.Add(new ResourceSet(0, 0, 7, 0));
            var readyScore = (double)evalMethod.Invoke(eval, new object[] { savingState });

            var noShipState = CreateCleanMainState();
            noShipState.AI.Hand.Add("Goblin");
            noShipState.AI.Resources.Add(new ResourceSet(0, 0, 7, 0));
            var plainScore = (double)evalMethod.Invoke(eval, new object[] { noShipState });
            Assert.That(readyScore, Is.GreaterThan(plainScore + 8.0),
                "Holding 7 Power with 10-Power SkyBattleship in hand should gain 1-turn finisher readiness bonus.");
        }

        [Test]
        public void PackageC_PowerPlantBridge_SummonTrapReadiness_AndClosedDoorOrdering()
        {
            var provider = LoadRealProvider();

            // 1. PowerPlant active (1G -> 2P) is now chosen even when SkyBattleship cannot be played yet this turn.
            var ppState = CreateCleanMainState();
            ppState.AI.Resources.Add(new ResourceSet(0, 0, 2, 1));
            ppState.AI.Hand.Add("SkyBattleship");
            var pp = new BuildingState("ai-pp", PowerPlantRules.CardId, PlayerId.AI, new TileCoord(0, 1), false, 0, 20);
            var guard = new UnitState("ai-guard", "Goblin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 5, 20, true, false, 0);
            guard.RemainingAttacksThisTurn = 0;
            ppState.AIBoard.Place(pp.Position, pp);
            ppState.AIBoard.Place(guard.Position, guard);

            var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, new AiSearchOptions());
            var ppCmd = planner.GetNextCommand(ppState);
            Assert.That(ppCmd, Is.TypeOf<ActivateEffectCommand>(),
                "AI holding SkyBattleship should activate PowerPlant (1G -> 2P) to build Science Power.");

            // 2. SummonTrap activation readiness earns positive value when affordable and opponent holds hand cards.
            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalMethod = evalType.GetMethod("Evaluate");

            var trapAff = CreateCleanMainState();
            trapAff.Player.Hand.Add("Goblin");
            trapAff.AI.Resources.Add(new ResourceSet(0, 0, 2, 0));
            var baseAff = (double)evalMethod.Invoke(eval, new object[] { trapAff });
            trapAff.ArmedTraps.Add(new ArmedTrapState("st-1", PlayerId.AI, "SummonTrap",
                TrapTriggerType.EnemyUnitSummoned, TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 2, 0), 1, 0, false, 30));
            var withAff = (double)evalMethod.Invoke(eval, new object[] { trapAff });
            Assert.That(withAff - baseAff, Is.GreaterThan(18.0),
                "Affordable SummonTrap with opponent hand cards must earn activation readiness utility.");

            // 3. ClosedDoorTraining is ordered behind AI Master's attack when Master can still attack this turn.
            var cdState = CreateCleanMainState();
            cdState.AI.Resources.Add(new ResourceSet(0, 3, 0, 0));
            cdState.AI.Hand.Add("ClosedDoorTraining");
            cdState.AI.Master.RemainingAttacksThisTurn = 1;
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator");
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var genMethod = genType.GetMethod("Generate");
            var cdCmds = ExtractCommands((System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { cdState }));
            var masterAtkIdx = cdCmds.FindIndex(c => c is AttackCommand);
            var cdIdx = cdCmds.FindIndex(c => c is CastScriptedSpellCommand s && s.CardId == "ClosedDoorTraining");
            Assert.That(masterAtkIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(cdIdx, Is.GreaterThan(masterAtkIdx),
                "ClosedDoorTraining should be ordered after AI Master's available attack.");
        }

        [Test]
        public void Stage15Hotfix_LethalBudgetIsolation_TimedBombChain_TrapReadiness_AndNoHazardReEntry()
        {
            var provider = LoadRealProvider();

            // 1. Tight budget near-lethal board (Suite A Loss #1 reproduction):
            // Lethal solver runs but cannot kill through front-row Troll; Depth 1 must NOT starve into EndTurn.
            var tightState = CreateCleanMainState();
            tightState.RestoreRuntimeState(11, PlayerId.AI, PhaseType.Main);
            tightState.Player.Master.CurrentHp = 99;
            tightState.PlayerBoard.Move(new TileCoord(2, 1), new TileCoord(1, 1));
            var troll = new UnitState("pl-troll", "Troll", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 40, 60, true, false, 0);
            tightState.PlayerBoard.Place(troll.Position, troll);

            var hero = new UnitState("ai-hero", "Hero", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 33, 90, true, false, 0) { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            var elf = new UnitState("ai-elf", "ElfElder", PlayerId.AI, new TileCoord(2, 1),
                AttackType.Ranged, 30, 25, true, false, 0) { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            tightState.AIBoard.Move(new TileCoord(2, 1), new TileCoord(0, 1));
            tightState.AIBoard.Place(hero.Position, hero);
            tightState.AIBoard.Place(elf.Position, elf);
            tightState.AI.Resources.Add(new ResourceSet(0, 0, 0, 9));
            tightState.AI.Hand.Add("BioEnhancer");
            tightState.AI.Hand.Add("ManaStoneBundle");
            tightState.AI.Hand.Add("Troll");

            var tightOpts = new AiSearchOptions
            {
                MaxDepth = 5,
                BeamWidth = 6,
                MaxSimulations = 1600,
                MaxMilliseconds = 30,
                EnableLethalSolver = true,
                EnableOpponentReply = true,
                OpponentReplyTopK = 6,
                OpponentReplyBlunderThreshold = 25.0,
                OpponentReplyWeight = 0.40,
                UseEnhancedEvaluation = true
            };
            var tightPlanner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, tightOpts);
            var tightCmd = tightPlanner.GetNextCommand(tightState);
            Assert.That(tightCmd, Is.Not.TypeOf<EndTurnCommand>(),
                "Depth-1 beam search must not starve into EndTurn after lethal solver searches a blocked near-lethal board.");

            // 2. TimedBomb + NuclearPowerPlant chain awareness:
            // With enemy TimedBomb about to detonate (RemainingTriggers == 1) and AI Master at 45 HP,
            // playing a NuclearPowerPlant (30 HP -> chain-explodes for 33+30=63 lethal!) must NOT be chosen.
            var bombState = CreateCleanMainState();
            bombState.RestoreRuntimeState(20, PlayerId.AI, PhaseType.Main);
            bombState.AI.Master.CurrentHp = 45;
            bombState.AI.Resources.Add(new ResourceSet(0, 0, 0, 6));
            bombState.AI.Hand.Add(NuclearPowerPlantRules.CardId);
            bombState.PersistentEffects.Add(new PersistentEffectState(
                TimedBombRules.CardId, PlayerId.Player, TimedBombRules.EffectId,
                18, "Detonates next turn start", new ResourceSet(),
                remainingTriggers: 1, effectDamage: TimedBombRules.BaseDamage,
                effectDamageType: DamageType.Physical, totalTriggers: 3));

            var bombPlanner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, new AiSearchOptions());
            var bombCmd = bombPlanner.GetNextCommand(bombState);
            Assert.That(bombCmd, Is.Not.TypeOf<PlayBuildingCardCommand>(),
                "AI must not drop NuclearPowerPlant into an imminent enemy TimedBomb that chain-kills its Master.");

            // 3. Armed trap readiness + late-game crisis ramp discount:
            // On Turn 26 facing 90 visible melee attack with ExplosiveReactiveArmour armed and 6 Gold,
            // the planner (with 2-Ply reply + trap readiness + crisis ramp discount) must keep Gold
            // for ExplosiveReactiveArmour rather than blowing all 6 Gold on ManaPond.
            var trapCrisis = CreateCleanMainState();
            trapCrisis.RestoreRuntimeState(26, PlayerId.AI, PhaseType.Main);
            trapCrisis.Player.Hand.Add("Goblin");
            trapCrisis.AIBoard.Move(new TileCoord(2, 1), new TileCoord(0, 0));
            trapCrisis.AI.Master.CurrentHp = 130;
            for (var c = 1; c <= 3; c++)
            {
                var w = new UnitState($"pl-w{c}", "Werewolf", PlayerId.Player, new TileCoord(c, 0),
                    AttackType.Melee, 30, 30, true, false, 0)
                { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
                trapCrisis.PlayerBoard.Place(w.Position, w);
            }
            trapCrisis.ArmedTraps.Add(new ArmedTrapState("era-1", PlayerId.AI, ExplosiveReactiveArmourCardRules.CardId,
                TrapTriggerType.EnemyMeleeUnitAttacksMaster, TrapEffectType.DestroyAttacker,
                new ResourceSet(0, 0, ExplosiveReactiveArmourCardRules.ActivationPowerCost, 0), 10));
            trapCrisis.AI.Resources.Add(new ResourceSet(0, 0, 0, 6));
            trapCrisis.AI.Hand.Add("ManaPond");

            var crisisOpts = new AiSearchOptions
            {
                MaxDepth = 3,
                BeamWidth = 5,
                MaxSimulations = 1200,
                MaxMilliseconds = 140,
                EnableLethalSolver = true,
                EnableOpponentReply = true,
                OpponentReplyTopK = 5,
                OpponentReplyBlunderThreshold = 25.0,
                OpponentReplyWeight = 0.40,
                UseEnhancedEvaluation = true
            };
            var crisisPlanner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, crisisOpts);
            var crisisCmd = crisisPlanner.GetNextCommand(trapCrisis);
            Assert.That(crisisCmd, Is.Not.TypeOf<PlayBuildingCardCommand>(),
                "Under 90 melee threat on T26 with armed ExplosiveReactiveArmour, AI must not spend its last 6 Gold on ManaPond and disarm the trap.");
        }

        [Test]
        public void PackageE_PublicHandThreatGuard_DynamicPhaseBlend_AndMasterHpInvariance()
        {
            var provider = LoadRealProvider();
            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalPlanMethod = evalType.GetMethod("EvaluateForPlanning");

            // 1. Public Murim Gu over-concentration guard:
            // With Opponent holding a hand card + 10 Qi + open board tile, concentrating huge stats on 1 unit incurs penalty;
            // with Opponent Hand empty (0 cards), no penalty applies; and EvaluateForPlanning remains invariant to live AI Master HP.
            var guState = CreateCleanMainState();
            guState.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
            guState.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            var megaHero = new UnitState("ai-mega", "Hero", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 90, 90, true, false, 0);
            guState.AIBoard.Place(megaHero.Position, megaHero);

            var noHandScore = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            guState.Player.Hand.Add("Goblin");
            var withHandScore = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            // Adding 1 opponent hand card deducts 7.0 base hand card value PLUS the Murim Gu concentration penalty (> 8.0).
            Assert.That(noHandScore - withHandScore, Is.GreaterThan(15.0),
                "Public Murim 10-Qi Gu threat with live opponent hand must penalize single-unit over-concentration.");

            // Live AI.Master.CurrentHp change within same wounded-role band with frozen ownMasterExposureHp
            // must keep EvaluateForPlanning strictly invariant (matching AiOwnMasterHpBandTests).
            var frozenScoreHighHp = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            guState.AI.Master.CurrentHp = 149;
            var frozenScoreMidHp = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            Assert.That(frozenScoreMidHp, Is.EqualTo(frozenScoreHighHp).Within(1e-6),
                "Package E public hand-threat guard must remain strictly invariant to live AI.Master.CurrentHp when ownMasterExposureHp is frozen.");
            guState.AI.Master.CurrentHp = 90;
            var frozenScoreWounded90 = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            guState.AI.Master.CurrentHp = 40;
            var frozenScoreWounded40 = (double)evalPlanMethod.Invoke(eval, new object[] { guState, 250 });
            Assert.That(frozenScoreWounded40, Is.EqualTo(frozenScoreWounded90).Within(1e-6),
                "Package E public hand-threat guard must remain strictly invariant within the wounded master role.");

            // 2. Dynamic phase neural blend scaling (early 0.85, mid 1.05, endgame 0.80) using frozen exposure HP.
            var earlyState = CreateCleanMainState();
            earlyState.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);
            var midState = CreateCleanMainState();
            midState.RestoreRuntimeState(10, PlayerId.AI, PhaseType.Main);
            var lateState = CreateCleanMainState();
            lateState.RestoreRuntimeState(20, PlayerId.AI, PhaseType.Main);
            var lowHpState = CreateCleanMainState();
            lowHpState.RestoreRuntimeState(8, PlayerId.AI, PhaseType.Main);
            lowHpState.Player.Master.CurrentHp = 75;

            var scaleMethod = typeof(AiDecisionService).GetMethod("ComputePhaseNeuralScale",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That((double)scaleMethod.Invoke(null, new object[] { earlyState, 333 }), Is.EqualTo(0.85).Within(1e-6));
            Assert.That((double)scaleMethod.Invoke(null, new object[] { midState, 240 }), Is.EqualTo(1.05).Within(1e-6));
            Assert.That((double)scaleMethod.Invoke(null, new object[] { lateState, 240 }), Is.EqualTo(0.80).Within(1e-6));
            Assert.That((double)scaleMethod.Invoke(null, new object[] { lowHpState, 240 }), Is.EqualTo(0.80).Within(1e-6));
        }

        [Test]
        public void SuiteDTacticalFixes_DrawEnginePriority_QiFinisherSave_LateRampDecay_AndTrapMulligan()
        {
            var provider = LoadRealProvider();

            // 1. Draw engine removal priority: FormlessPoision targets FlyingEye (draw engine) ahead of plain 15-ATK Goblin.
            var drawState = CreateCleanMainState();
            drawState.AI.Resources.Add(new ResourceSet(0, 7, 0, 0));
            drawState.AI.Hand.Add(FormlessPoisionRules.CardId);
            var plain = new UnitState("pl-gob", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 15, 20, true, false, 0);
            var eye = new UnitState("pl-eye", FlyingEyeRules.CardId, PlayerId.Player, new TileCoord(4, 0),
                AttackType.Melee, 12, 12, true, false, 0);
            drawState.PlayerBoard.Place(plain.Position, plain);
            drawState.PlayerBoard.Place(eye.Position, eye);
            var genType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiActionGenerator");
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var cmds = ExtractCommands((System.Collections.IEnumerable)genType.GetMethod("Generate").Invoke(gen, new object[] { drawState }));
            var firstPoison = cmds.OfType<CastScriptedSpellCommand>().First(c => c.CardId == FormlessPoisionRules.CardId);
            Assert.That(firstPoison.TargetCoord, Is.EqualTo(eye.Position),
                "Active draw engines (FlyingEye/FlyingEyes/ScoutDrone) must be prioritized ahead of plain attackers.");

            // 2. Qi & real-cost Mana finisher 1-turn saving (only when turn >= 6 and real board targets exist):
            // Holding FormlessPoision (7 Qi) or Meteor (7 Mana) at 5 Gold (next turn = 8 >= 7) earns saving bonus.
            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalPlan = evalType.GetMethod("EvaluateForPlanning");
            BattleState MakeFinisherBoard()
            {
                var st = CreateCleanMainState();
                st.RestoreRuntimeState(10, PlayerId.AI, PhaseType.Main);
                st.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
                st.PlayerBoard.Place(new TileCoord(0, 0), new UnitState("pl-boss", "OrcChieftain", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 60, 80, true, false, 0));
                st.PlayerBoard.Place(new TileCoord(1, 0), new UnitState("pl-add", "OrcWarrior", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 20, 30, true, false, 0));
                return st;
            }
            var qiBase = MakeFinisherBoard();
            qiBase.AI.Hand.Add("Goblin");
            var qiBaseScore = (double)evalPlan.Invoke(eval, new object[] { qiBase, 300 });
            var qiHold = MakeFinisherBoard();
            qiHold.AI.Hand.Add(FormlessPoisionRules.CardId);
            var qiHoldScore = (double)evalPlan.Invoke(eval, new object[] { qiHold, 300 });
            Assert.That(qiHoldScore - qiBaseScore, Is.GreaterThan(6.0),
                "Holding FormlessPoision (7 Qi) at 5 Gold against a big enemy unit must earn BigFinisherReadiness saving bonus.");

            var metHold = MakeFinisherBoard();
            metHold.AI.Hand.Add(MeteorRules.CardId);
            var metHoldScore = (double)evalPlan.Invoke(eval, new object[] { metHold, 300 });
            Assert.That(metHoldScore - qiBaseScore, Is.GreaterThan(6.0),
                "Holding Meteor (real cost 7 Mana) at 5 Gold against 2+ enemies must earn BigFinisherReadiness saving bonus.");

            // On Turn 3 with empty enemy board, FormlessPoision must NOT tempt AI to hoard Gold and pass the turn.
            var earlyEmpty = CreateCleanMainState();
            earlyEmpty.RestoreRuntimeState(3, PlayerId.AI, PhaseType.Main);
            earlyEmpty.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            earlyEmpty.AI.Hand.Add("Goblin");
            var earlyBase = (double)evalPlan.Invoke(eval, new object[] { earlyEmpty, 300 });
            var earlyPoison = CreateCleanMainState();
            earlyPoison.RestoreRuntimeState(3, PlayerId.AI, PhaseType.Main);
            earlyPoison.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            earlyPoison.AI.Hand.Add(FormlessPoisionRules.CardId);
            Assert.That((double)evalPlan.Invoke(eval, new object[] { earlyPoison, 300 }), Is.EqualTo(earlyBase).Within(1e-6),
                "FormlessPoision must not grant hoarding bonus on Turn 3 against an empty enemy board.");

            // 3. Stronger Turn 17+ ramp decay applies to both producer buildings and PersistentResourceSpell (TenThousandYearSnowGinseng).
            var earlyRamp = CreateCleanMainState();
            earlyRamp.RestoreRuntimeState(4, PlayerId.AI, PhaseType.Main);
            var lateRamp = CreateCleanMainState();
            lateRamp.RestoreRuntimeState(26, PlayerId.AI, PhaseType.Main);
            var earlyBefore = (double)evalPlan.Invoke(eval, new object[] { earlyRamp, 300 });
            var lateBefore = (double)evalPlan.Invoke(eval, new object[] { lateRamp, 300 });
            var ginsengEarly = new PersistentEffectState(
                "TenThousandYearSnowGinseng", PlayerId.AI, "persistent_resource",
                4, "3 turns", new ResourceSet(0, 3, 0, 0), 3);
            var ginsengLate = new PersistentEffectState(
                "TenThousandYearSnowGinseng", PlayerId.AI, "persistent_resource",
                26, "3 turns", new ResourceSet(0, 3, 0, 0), 3);
            earlyRamp.PersistentEffects.Add(ginsengEarly);
            lateRamp.PersistentEffects.Add(ginsengLate);
            var earlyGain = (double)evalPlan.Invoke(eval, new object[] { earlyRamp, 300 }) - earlyBefore;
            var lateGain = (double)evalPlan.Invoke(eval, new object[] { lateRamp, 300 }) - lateBefore;
            Assert.That(lateGain, Is.LessThan(earlyGain * 0.5),
                "Turn 26 PersistentResourceSpell ramp gain must be sharply discounted relative to Turn 4.");

            // 4. Opening mulligan replaces reactive mid/late-game traps (IllusionArray, TrapMirrorField, IronDome)
            // while still allowing 1 cheap proactive SummonTrap.
            var mulligan = new AiMulliganPolicy();
            var trapHand = new[] { "IllusionArray", "TrapMirrorField", "IronDome", "SummonTrap", "Goblin" };
            var replaced = mulligan.SelectCardsToReplace(trapHand, isFirstPlayer: true, provider);
            Assert.That(replaced, Does.Contain("IllusionArray"));
            Assert.That(replaced, Does.Contain("TrapMirrorField"));
            Assert.That(replaced, Does.Contain("IronDome"));
            Assert.That(replaced, Does.Not.Contain("SummonTrap"));
            Assert.That(replaced, Does.Not.Contain("Goblin"));
        }

        [Test]
        public void PackageF_FrontRowMasterRetreat_AndNextTurnGuaranteedLethalHold()
        {
            var provider = LoadRealProvider();

            // 1. Master exposed in front row (2,0) with nothing valuable behind it should generate a tactical
            // retreat to (1,1) behind a healthy front-row blocker (1,0) when opponent has a heavy melee threat.
            var moveState = CreateCleanMainState();
            moveState.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
            var blocker = new UnitState("ai-troll", "Troll", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 40, 60, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            moveState.AIBoard.Place(blocker.Position, blocker);
            var threat = new UnitState("pl-warchief", OrcWarchiefRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 90, 70, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            moveState.PlayerBoard.Place(threat.Position, threat);

            var movePolicyType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiMovementPolicy");
            var gainsMethod = movePolicyType.GetMethod("GainsTacticalPositioning", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var retreatMove = new MoveOccupantCommand(new TileCoord(2, 0), new TileCoord(1, 1));
            var gained = (bool)gainsMethod.Invoke(null, new object[] { moveState, retreatMove });
            Assert.That(gained, Is.True,
                "Exposed front-row Master should gain tactical positioning by retreating behind a healthy front-row blocker.");

            // 2. Next-turn guaranteed direct lethal hold: holding 8 Gold + RedDragon(10) vs enemy Master HP 20
            // should earn a massive next-turn lethal readiness bonus over spending resources on unrelated ramp.
            var evalType = typeof(AiDecisionService).Assembly.GetType("Project333.Runtime.Application.Services.AiPositionEvaluator");
            var eval = Activator.CreateInstance(evalType);
            var evalPlan = evalType.GetMethod("EvaluateForPlanning");

            var holdState = CreateCleanMainState();
            holdState.RestoreRuntimeState(30, PlayerId.AI, PhaseType.Main);
            holdState.Player.Master.CurrentHp = 20;
            holdState.AI.Resources.Add(new ResourceSet(0, 0, 0, 8));
            holdState.AI.Hand.Add("RedDragon");
            var holdScore = (double)evalPlan.Invoke(eval, new object[] { holdState, 250 });

            var noLethalState = CreateCleanMainState();
            noLethalState.RestoreRuntimeState(30, PlayerId.AI, PhaseType.Main);
            noLethalState.Player.Master.CurrentHp = 20;
            noLethalState.AI.Resources.Add(new ResourceSet(0, 0, 0, 8));
            noLethalState.AI.Hand.Add("Goblin");
            var noLethalScore = (double)evalPlan.Invoke(eval, new object[] { noLethalState, 250 });

            Assert.That(holdScore - noLethalScore, Is.GreaterThan(45.0),
                "Holding 8 Gold with RedDragon(10) for guaranteed next-turn lethal against 20-HP Master must strongly outweigh normal play.");
        }

        [Test]
        public void EmergencyMasterProtection_RetreatsOrSwapsBehindBuildingRangedOrChumpBlocker_WhenThreatenedBelow80Hp()
        {
            var provider = LoadRealProvider();
            var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
            options.MaxMilliseconds = 10000;
            options.MaxSimulations = 4000;

            void PlaceOrcThreat(BattleState s, bool endureUsed = false)
            {
                var orc = new UnitState("pl-orc", OrcWarchiefRules.CardId, PlayerId.Player, new TileCoord(2, 0),
                    AttackType.Melee, 90, 70, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                    physicalDefense: 10, magicDefense: 10, hasEndure: true, races: new[] { UnitRace.Orc });
                orc.CurrentHp = 20;
                orc.EndureUsed = endureUsed;
                orc.HasSummoningSickness = false;
                orc.RemainingAttacksThisTurn = 1;
                s.PlayerBoard.Place(orc.Position, orc);
            }

            void RunAiTurn(BattleState s)
            {
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                for (var step = 0; step < 8 && !s.IsEnded && s.ActivePlayerId == PlayerId.AI; step++)
                {
                    var cmd = planner.GetNextCommand(s);
                    Execute(s, provider, cmd);
                    if (cmd is EndTurnCommand) break;
                }
            }

            // 1. Master 100 HP at front (2,0) with Rear PowerPlant (2,1) and Front Building (3,0) -> retreats behind Front Building.
            var s1 = CreateCleanMainState();
            s1.AI.Master.CurrentHp = 100;
            s1.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
            s1.Player.Master.CurrentHp = 180;
            s1.AIBoard.Place(new TileCoord(2, 1), new BuildingState("ai-rear-pp", PowerPlantRules.CardId, PlayerId.AI,
                new TileCoord(2, 1), false, 0, 40, new ResourceSet(0, 0, 1, 0)));
            s1.AIBoard.Place(new TileCoord(3, 0), new BuildingState("ai-front-pp", PowerPlantRules.CardId, PlayerId.AI,
                new TileCoord(3, 0), false, 0, 40, new ResourceSet(0, 0, 1, 0)));
            var tank1 = new UnitState("ai-tank", "Tank", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Ranged, 60, 60, true, true, 2, physicalDefense: 10);
            tank1.HasSummoningSickness = false;
            tank1.RemainingAttacksThisTurn = 1;
            s1.AIBoard.Place(tank1.Position, tank1);
            s1.AI.Resources.Add(new ResourceSet(0, 0, 4, 0));
            PlaceOrcThreat(s1, endureUsed: false);

            RunAiTurn(s1);
            Assert.That(s1.AI.Master.Position.Row, Is.EqualTo(1),
                "100-HP front-row Master facing 90-ATK Endure OrcWarchief must retreat to back row even if a rear producer was behind Master.");
            var guard1 = s1.AIBoard.GetOccupant(new TileCoord(s1.AI.Master.Position.Column, 0));
            Assert.That(guard1 != null && !guard1.DoesNotBlockFrontRow, Is.True,
                "Retreated Master must end behind a live front-row blocker.");

            // 2. Master 100 HP at front (2,0) with Tank behind it at (2,1) -> 2-Ply near-lethal penalty makes AI swap Tank in front of Master.
            var s2 = CreateCleanMainState();
            s2.AI.Master.CurrentHp = 100;
            s2.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
            s2.Player.Master.CurrentHp = 180;
            var tank2 = new UnitState("ai-tank2", "Tank", PlayerId.AI, new TileCoord(2, 1),
                AttackType.Ranged, 60, 60, true, true, 2, physicalDefense: 10);
            tank2.HasSummoningSickness = false;
            tank2.RemainingAttacksThisTurn = 1;
            s2.AIBoard.Place(tank2.Position, tank2);
            s2.AI.Resources.Add(new ResourceSet(0, 0, 4, 0));
            PlaceOrcThreat(s2, endureUsed: false);

            RunAiTurn(s2);
            Assert.That(s2.AI.Master.Position, Is.EqualTo(new TileCoord(2, 1)),
                "100-HP front-row Master facing 90-ATK OrcWarchief must swap behind Tank rather than dropping to 10 HP.");
            Assert.That(s2.AIBoard.GetOccupant(new TileCoord(2, 0))?.CardId, Is.EqualTo("Tank"));

            // 3. Master 80 HP at back (2,1) with Front Ranged Tank (0,0) -> slides Tank to (2,0) to prevent lethal.
            var s3 = CreateCleanMainState();
            s3.AI.Master.CurrentHp = 80;
            s3.Player.Master.CurrentHp = 180;
            var tank3 = new UnitState("ai-tank3", "Tank", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Ranged, 60, 60, true, true, 2, physicalDefense: 10);
            tank3.HasSummoningSickness = false;
            tank3.RemainingAttacksThisTurn = 1;
            s3.AIBoard.Place(tank3.Position, tank3);
            s3.AI.Resources.Add(new ResourceSet(0, 0, 4, 0));
            PlaceOrcThreat(s3, endureUsed: false);

            RunAiTurn(s3);
            Assert.That(s3.AI.Master.Position.Row, Is.EqualTo(1),
                "80-HP back-row Master must stay/end in back row.");
            Assert.That(s3.AIBoard.GetOccupant(new TileCoord(s3.AI.Master.Position.Column, 0))?.CardId, Is.EqualTo("Tank"),
                "80-HP back-row Master facing lethal 90-ATK ground melee must end behind Tank (either sliding Tank to (2,0) or moving Master to (0,1)).");
        }

        [Test]
        public void DiverseAttackBeam_FindsTwoHitEndureKillOnOrcWarchiefEvenWithFivePlayableCardsInHand()
        {
            var provider = LoadRealProvider();
            var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
            options.MaxMilliseconds = 10000;
            options.MaxSimulations = 1600;

            var state = CreateCleanMainState();
            state.AI.Master.CurrentHp = 100;
            state.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
            state.Player.Master.CurrentHp = 220;

            var tank = new UnitState("ai-tank", "Tank", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Ranged, 60, 60, true, true, 2, physicalDefense: 10);
            tank.HasSummoningSickness = false;
            tank.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(tank.Position, tank);

            var a301 = new UnitState("ai-a301", "A-301", PlayerId.AI, new TileCoord(1, 1),
                AttackType.Ranged, 30, 3, true, true, 1);
            a301.HasSummoningSickness = false;
            a301.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(a301.Position, a301);

            var orc = new UnitState("pl-orc", OrcWarchiefRules.CardId, PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 90, 70, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                physicalDefense: 10, magicDefense: 10, hasEndure: true, races: new[] { UnitRace.Orc });
            orc.CurrentHp = 20;
            orc.EndureUsed = false;
            orc.HasSummoningSickness = false;
            orc.RemainingAttacksThisTurn = 1;
            state.PlayerBoard.Place(orc.Position, orc);

            state.AI.Resources.Add(new ResourceSet(10, 10, 10, 10));
            state.AI.Hand.Add("Unicorn");
            state.AI.Hand.Add("HuashanElder");
            state.AI.Hand.Add("A-212");
            state.AI.Hand.Add("ManaPond");
            state.AI.Hand.Add("PowerPlant");

            var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
            for (var step = 0; step < 8 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
            {
                var cmd = planner.GetNextCommand(state);
                Execute(state, provider, cmd);
                if (cmd is EndTurnCommand) break;
            }

            var remainingOrc = state.PlayerBoard.GetOccupant(new TileCoord(2, 0));
            Assert.That(remainingOrc, Is.Null,
                "With Tank(60) + A-301(30) and 5 diverse hand cards, AI must still find the 2-hit Endure kill on 20-HP OrcWarchief.");
        }

        [Test]
        public void ConstrainWith_LoadCapLowersReplyWeightAndNeverTightensBlunderThreshold()
        {
            // CC-20261209-04: the Moderate load tier documents OpponentReplyWeight 0.35, but the cap used to
            // pass the default 0.40 through unchanged.
            var constrain = typeof(AiSearchOptions).GetMethod("ConstrainWith",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(constrain, Is.Not.Null);
            var normal = AiSearchOptions.CreatePhaseTwoNeural(model: null);
            var moderateCap = new AiSearchOptions
            {
                MaxDepth = 4, BeamWidth = 5, MaxSimulations = 800, MaxMilliseconds = 80,
                OpponentReplyTopK = 3, OpponentReplyWeight = 0.35, OpponentReplyBlunderThreshold = 25.0,
                NeuralValueWeight = 130.0, NeuralReplyValueWeight = 50.0, UseNeuralPolicyOrdering = true
            };
            var effective = (AiSearchOptions)constrain.Invoke(normal, new object[] { moderateCap });
            Assert.That(effective.OpponentReplyWeight, Is.EqualTo(0.35).Within(1e-9));
            Assert.That(effective.OpponentReplyBlunderThreshold, Is.EqualTo(25.0).Within(1e-9));

            moderateCap.OpponentReplyBlunderThreshold = 40.0;
            moderateCap.OpponentReplyWeight = 0.9;
            effective = (AiSearchOptions)constrain.Invoke(normal, new object[] { moderateCap });
            Assert.That(effective.OpponentReplyWeight, Is.EqualTo(0.40).Within(1e-9), "A cap must never raise the blunder weight.");
            Assert.That(effective.OpponentReplyBlunderThreshold, Is.EqualTo(40.0).Within(1e-9), "A cap may only make the guard more tolerant.");
        }

        [Test]
        public void TurnSearchCap_IsBudgetProportional_AndStillPlaysGuaranteedLethalAfterTheCap()
        {
            var resolve = typeof(AiDecisionService).GetMethod("ResolveTurnSearchCapMilliseconds",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(resolve, Is.Not.Null);
            var normal = AiSearchOptions.CreatePhaseTwoNeural(model: null);
            Assert.That((double)resolve.Invoke(null, new object[] { normal }), Is.EqualTo(650.0).Within(0.01));
            normal.MaxMilliseconds = 80;
            Assert.That((double)resolve.Invoke(null, new object[] { normal }), Is.EqualTo(80 * 650.0 / 140.0).Within(0.01));
            normal.TurnSearchCapAfterLethal = false;
            Assert.That((double)resolve.Invoke(null, new object[] { normal }), Is.EqualTo(650.0).Within(0.01), "Legacy switch keeps the fixed 650 ms cap.");

            IBattleCommand DecideAfterLongTurn(bool capAfterLethal)
            {
                var provider = LoadRealProvider();
                var state = CreateCleanMainState();
                state.Player.Master.CurrentHp = 15;
                var attacker = new UnitState("ai-kill", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0),
                    AttackType.Melee, 20, 40, true, false, 0);
                attacker.HasSummoningSickness = false;
                attacker.RemainingAttacksThisTurn = 1;
                state.AIBoard.Place(attacker.Position, attacker);
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.TurnSearchCapAfterLethal = capAfterLethal;
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(AiDecisionService).GetField("_turn", flags).SetValue(planner, state.TurnNumber);
                typeof(AiDecisionService).GetField("_turnSearchMilliseconds", flags).SetValue(planner, 5000.0);
                var command = planner.GetNextCommand(state);
                Assert.That(planner.LastHitTurnSearchCap, Is.EqualTo(!capAfterLethal),
                    "Only the legacy ordering should stop before the lethal check.");
                return command;
            }

            var fixedOrder = DecideAfterLongTurn(capAfterLethal: true);
            Assert.That(fixedOrder, Is.TypeOf<AttackCommand>(), "A spent turn budget must not skip a guaranteed lethal.");
            Assert.That(((AttackCommand)fixedOrder).TargetCoord, Is.EqualTo(new TileCoord(2, 1)));
            Assert.That(DecideAfterLongTurn(capAfterLethal: false), Is.TypeOf<EndTurnCommand>(),
                "Legacy ordering ended the turn before the lethal solver ran.");
        }

        [Test]
        public void MasterReexposureGuard_DetectsDirectAndSwapMovesOntoTheFrontRow()
        {
            var movesMasterToFront = typeof(AiDecisionService).GetMethod("MovesMasterToFrontRow",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(movesMasterToFront, Is.Not.Null);
            var state = CreateCleanMainState();
            var master = state.AI.Master.Position;
            Assert.That(master, Is.EqualTo(new TileCoord(2, 1)));
            bool Check(TileCoord from, TileCoord to) =>
                (bool)movesMasterToFront.Invoke(null, new object[] { state, new MoveOccupantCommand(from, to) });

            Assert.That(Check(master, new TileCoord(2, 0)), Is.True, "Master stepping forward.");
            Assert.That(Check(new TileCoord(2, 0), master), Is.True, "Front-row occupant swapping into the master's tile.");
            Assert.That(Check(master, new TileCoord(3, 1)), Is.False, "Sideways rear-row move keeps the master safe.");
            Assert.That(Check(new TileCoord(3, 1), master), Is.False, "Rear-row swap keeps the master on the rear row.");
            Assert.That(Check(new TileCoord(0, 1), new TileCoord(0, 0)), Is.False, "Moves not involving the master are ignored.");
        }

        // ---- CC-20261209-05 ----

        private const System.Reflection.BindingFlags HiddenMember =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        private static UnitState ReadyUnit(string id, string cardId, PlayerId owner, TileCoord at, AttackType type, int attack, int hp)
        {
            var unit = new UnitState(id, cardId, owner, at, type, attack, hp, true, false, 0);
            unit.HasSummoningSickness = false;
            unit.RemainingAttacksThisTurn = 1;
            return unit;
        }

        [Test]
        public void SearchTelemetry_CountsSearchedAndCachedDecisionsInOneSummaryLine()
        {
            // One planner per server battle accumulates the counts printed once when the battle ends.
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 36;
            var blocker = new UnitState("enemy-blocker", "Goblin", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 0, 20, false, false, 0);
            state.PlayerBoard.Place(blocker.Position, blocker);
            for (var col = 0; col < 5; col++)
            {
                var unit = ReadyUnit($"ai-{col}", "Goblin", PlayerId.AI, new TileCoord(col, 0), AttackType.Melee, 12, 30);
                state.AIBoard.Place(unit.Position, unit);
            }

            var planner = new AiDecisionService(provider);
            var decisions = 0;
            var cached = 0;
            var lethal = 0;
            while (!state.IsEnded && decisions < 8)
            {
                Execute(state, provider, planner.GetNextCommand(state));
                decisions++;
                // The lethal solver runs on a wall-clock budget, so count what each decision actually did.
                if (planner.LastUsedCachedPlan) cached++;
                if (planner.LastFoundDedicatedLethal) lethal++;
            }

            Assert.That(state.IsEnded, Is.True);
            Assert.That(cached, Is.GreaterThan(0), "Follow-up steps of the lethal line replay the cached plan.");
            var telemetry = planner.Telemetry;
            Assert.That(telemetry.Decisions, Is.EqualTo(decisions));
            Assert.That(telemetry.CachedPlanDecisions, Is.EqualTo(cached));
            Assert.That(telemetry.TotalSimulations, Is.GreaterThan(0));
            var summary = telemetry.FormatSummary();
            StringAssert.Contains($"decisions={decisions} searched={decisions - cached} cached={cached}", summary);
            StringAssert.Contains($"lethal={lethal}", summary);
            Assert.That(summary.Contains("\n"), Is.False, "The server prints the summary as a single log line.");
        }

        [Test]
        public void LethalSolver_DepthAwareRevisit_AndHiddenTrapProbeLeadsWithWeakestAttacker()
        {
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 45; // needs both attackers: 40 + 10
            var strong = ReadyUnit("ai-strong", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 40, 60);
            var weak = ReadyUnit("ai-weak", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 10, 20);
            state.AIBoard.Place(strong.Position, strong);
            state.AIBoard.Place(weak.Position, weak);

            var planner = new AiDecisionService(provider);
            var solver = typeof(AiDecisionService).GetField("_lethalSolver", HiddenMember).GetValue(planner);
            var solverType = solver.GetType();
            var depthAware = solverType.GetProperty("DepthAwareVisited");
            var search = solverType.GetMethod("Search", HiddenMember);

            bool SearchAfterDeeperVisit(bool aware, out List<IBattleCommand> found)
            {
                depthAware.SetValue(solver, aware);
                found = new List<IBattleCommand>();
                // The root was already searched with one action of depth left, as when first met deep in the tree.
                var visited = new Dictionary<string, int> { [AiBattleStateCopy.PositionKey(state)] = 1 };
                var args = new object[] { state, 0, 2, found, visited, System.Diagnostics.Stopwatch.StartNew(), 10000, 1e9, 0 };
                return (bool)search.Invoke(solver, args);
            }

            Assert.That(SearchAfterDeeperVisit(false, out _), Is.False, "The legacy visited set skips every revisit.");
            Assert.That(SearchAfterDeeperVisit(true, out var line), Is.True,
                "A revisit with more remaining depth than the earlier visit is searched again.");
            Assert.That(line.Count, Is.EqualTo(2));

            var lead = solverType.GetMethod("LeadWithWeakestAttackerAgainstHiddenTraps", HiddenMember);
            var masterCoord = state.Player.Master.Position;
            var strongFirst = new List<IBattleCommand>
            {
                new AttackCommand(strong.Position, masterCoord),
                new AttackCommand(weak.Position, masterCoord)
            };
            List<IBattleCommand> Lead() => (List<IBattleCommand>)lead.Invoke(solver, new object[] { state, strongFirst, 10000, 0 });

            Assert.That(Lead(), Is.SameAs(strongFirst), "Without hidden traps the solver's order is kept.");
            state.Player.RestoreHiddenTrapCount(1);
            var probed = Lead();
            Assert.That(((AttackCommand)probed[0]).AttackerCoord, Is.EqualTo(weak.Position),
                "A hidden trap should meet the weakest attacker first.");
            Assert.That(((AttackCommand)probed[1]).AttackerCoord, Is.EqualTo(strong.Position));
        }

        [Test]
        public void DiverseBeam_ClassifiesDeepLastCommandOnTheBoardItWasIssuedOn()
        {
            var provider = LoadRealProvider();
            var target = new TileCoord(1, 0);
            // Root board: an unrevived Phoenix (endure-like target). Later on the path it has been replaced.
            var root = CreateCleanMainState();
            root.PlayerBoard.Place(target, new UnitState("enemy-phoenix", PhoenixRules.CardId, PlayerId.Player, target,
                AttackType.Melee, 30, 20, true, false, 0));
            var later = CreateCleanMainState();
            later.PlayerBoard.Place(target, new UnitState("enemy-goblin", "Goblin", PlayerId.Player, target,
                AttackType.Melee, 10, 20, true, false, 0));

            var nodeType = typeof(AiDecisionService).GetNestedType("Node", System.Reflection.BindingFlags.NonPublic);
            object MakeNode(BattleState lastParent)
            {
                var node = Activator.CreateInstance(nodeType, true);
                nodeType.GetField("First").SetValue(node, new MoveOccupantCommand(new TileCoord(0, 1), new TileCoord(1, 1)));
                nodeType.GetField("Last").SetValue(node, new AttackCommand(new TileCoord(0, 0), target));
                nodeType.GetField("LastParentState").SetValue(node, lastParent);
                return node;
            }

            List<object> Beam(bool classifyOnParent)
            {
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.BeamWidth = 2;
                options.ClassifyDeepBeamByParentState = classifyOnParent;
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                var sorted = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(nodeType));
                sorted.Add(MakeNode(root));
                sorted.Add(MakeNode(root));
                sorted.Add(MakeNode(later));
                var beam = (System.Collections.IList)typeof(AiDecisionService).GetMethod("DiverseBeam", HiddenMember)
                    .Invoke(planner, new object[] { sorted, 2, root });
                return beam.Cast<object>().Select(n => (object)nodeType.GetField("LastParentState").GetValue(n)).ToList();
            }

            Assert.That(Beam(true), Is.EqualTo(new object[] { root, later }),
                "The attack on the replaced target is a different group, so it keeps a beam slot.");
            Assert.That(Beam(false), Is.EqualTo(new object[] { root, root }),
                "Legacy root-board classification merges both attacks into the endure group.");
        }

        // ---- CC-20261209-06 ----

        [Test]
        public void TimedBomb_AiDoesNotSummonWhatTheBombDestroysBeforeItActsAgain_UnlessItBlocksLethal()
        {
            var provider = LoadRealProvider();
            BattleState BombState()
            {
                // The opponent cast Timed Bomb last turn: two turn starts left during this AI turn, so it detonates
                // at the AI's next turn start, before turn-start production.
                var state = CreateCleanMainState();
                state.RestoreRuntimeState(9, PlayerId.AI, PhaseType.Main);
                state.PersistentEffects.Add(new PersistentEffectState(
                    TimedBombRules.CardId, PlayerId.Player, TimedBombRules.EffectId,
                    8, "Detonates at the third turn start after it is cast.", new ResourceSet(),
                    remainingTriggers: 2, effectDamage: TimedBombRules.BaseDamage,
                    effectDamageType: DamageType.Physical, totalTriggers: TimedBombRules.TurnStartsUntilDetonation));
                return state;
            }
            IBattleCommand Decide(BattleState state, bool discount)
            {
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.DiscountTimedBombDoomedOccupants = discount;
                return new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options)
                    .GetNextCommand(state);
            }
            bool IsCaravan(IBattleCommand command) =>
                command is PlayBuildingCardCommand building && building.CardId == "MerchantCaravan";

            var caravan = BombState();
            caravan.AI.Hand.Add("MerchantCaravan");
            caravan.AI.Resources.Add(new ResourceSet(0, 5, 0, 0));
            Assert.That(IsCaravan(Decide(caravan, discount: true)), Is.False,
                "Merchant Caravan (20 HP) dies to the bomb before its first Gold production.");
            Assert.That(IsCaravan(Decide(caravan, discount: false)), Is.True,
                "Without the discount the planner reproduces the reported summon (and covers the doomed producer).");

            var sturdy = BombState();
            sturdy.AI.Hand.Add("MerchantCaravan");
            sturdy.AI.Hand.Add("EmeiAbbot");
            sturdy.AI.Resources.Add(new ResourceSet(0, 5, 0, 0));
            var sturdyChoice = Decide(sturdy, discount: true);
            Assert.That(sturdyChoice, Is.TypeOf<PlayUnitCardCommand>());
            Assert.That(((PlayUnitCardCommand)sturdyChoice).CardId, Is.EqualTo("EmeiAbbot"),
                "A 50 HP summon survives the 33 damage blast and keeps its value.");

            var guard = BombState();
            guard.AI.Master.CurrentHp = 25;
            guard.AI.Hand.Add("Goblin");
            guard.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            guard.PlayerBoard.Place(new TileCoord(1, 0),
                ReadyUnit("enemy-brute", "Orge", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 30, 100));
            var guardChoice = Decide(guard, discount: true);
            Assert.That(guardChoice, Is.TypeOf<PlayUnitCardCommand>());
            Assert.That(((PlayUnitCardCommand)guardChoice).TargetCoord, Is.EqualTo(new TileCoord(2, 0)),
                "A doomed blocker is still worth summoning when it stops a visible board lethal this turn.");
        }

        // ---- CC-20261209-07 ----

        [Test]
        public void HiddenTrapInference_ProbesWithTheExpendableArcher_RulesOutTraps_ThenAttacksWithTheTank()
        {
            // Opponent ended its turn with Power 2 + Gold 2 and one hidden trap (really Reactive Armour). Payable
            // candidates: Iron Dome, Reactive Armour, Mirror Field, Rebounding Qi, Summon Trap.
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
            state.Player.Hand.Add("Goblin");
            state.Player.Resources.Add(new ResourceSet(0, 0, 2, 2));
            var armour = (TrapSpellCardDefinition)provider.GetRequired("ExplosiveReactiveArmour");
            state.ArmedTraps.Add(new ArmedTrapState("player-armour", PlayerId.Player, armour.CardId,
                armour.TriggerType, armour.EffectType, armour.ActivationCost, 11, 0, false, armour.Damage));
            var tank = new UnitState("ai-tank", "Tank", PlayerId.AI, new TileCoord(0, 1), AttackType.Ranged, 60, 60, true, true, 2,
                physicalDefense: 10);
            var archer = new UnitState("ai-archer", "SkeletonArcher", PlayerId.AI, new TileCoord(1, 1), AttackType.Ranged, 10, 3, true, false, 0);
            var golem = new UnitState("ai-golem", "Golem", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 20, 20, true, false, 0,
                physicalDefense: 3);
            foreach (var unit in new[] { tank, archer, golem })
            {
                unit.HasSummoningSickness = false;
                unit.RemainingAttacksThisTurn = 1;
                state.AIBoard.Place(unit.Position, unit);
            }

            var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance,
                AiSearchOptions.CreatePhaseTwoNeural(model: null));
            var attackers = new List<string>();
            var ruledOutBeforeTank = new List<string>();
            for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
            {
                var command = planner.GetNextCommand(state);
                if (!(command is AttackCommand attack)) break;
                var attacker = state.AIBoard.GetOccupant(attack.AttackerCoord);
                if (attacker.CardId == "Tank") ruledOutBeforeTank.AddRange(planner.RuledOutTrapCardIds);
                attackers.Add(attacker.CardId);
                Execute(state, provider, command);
            }

            Assert.That(attackers.FirstOrDefault(), Is.EqualTo("SkeletonArcher"),
                "Iron Dome / Mirror Field / Rebounding Qi would cripple the Tank, so the 1-mana Archer probes first.");
            Assert.That(attackers, Does.Contain("Tank"));
            Assert.That(ruledOutBeforeTank, Is.SupersetOf(new[] { "IronDome", "TrapMirrorField", "ReboundingQi" }),
                "The Archer's master attack did not set the trap off, so those three are ruled out before the Tank attacks.");
            Assert.That(state.AIBoard.GetOccupant(tank.Position)?.RuntimeId, Is.EqualTo("ai-tank"), "The Tank survives the turn.");
            Assert.That(state.GetArmedTrapCount(PlayerId.Player), Is.EqualTo(0),
                "The cheap Golem takes the remaining melee risk and spends the Reactive Armour.");
        }

        // ---- CC-20261209-08 ----

        [TestCase("Assassin", 25, 10)]
        [TestCase("MasterAssassin", 35, 20)]
        public void HiddenAssassin_StunsTheMeleeDefenderFirst_KillsAndHidesAgain_OnABusyTurn(string assassinId, int attack, int hp)
        {
            // Every enemy is melee, so an Assassin kill trades into the simultaneous counter unless it is disabled first.
            // Five other playable cards compete for the search beam.
            var provider = LoadRealProvider();
            var state = CreateCleanMainState();
            state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
            state.Player.Hand.Add("Goblin");
            var assassin = new UnitState("ai-assassin", assassinId, PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, attack, hp,
                true, false, 0, hasHiding: true);
            assassin.HasSummoningSickness = false;
            assassin.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(assassin.Position, assassin);
            state.AIBoard.Place(new TileCoord(3, 0), ReadyUnit("ai-guard", "OrcWarrior", PlayerId.AI, new TileCoord(3, 0), AttackType.Melee, 20, 40));
            state.PlayerBoard.Place(new TileCoord(1, 0), new UnitState("enemy-ogre", "Orge", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 30, attack * 2, true, false, 0));
            state.PlayerBoard.Place(new TileCoord(3, 0), new UnitState("enemy-troll", "Troll", PlayerId.Player, new TileCoord(3, 0),
                AttackType.Melee, 40, 60, true, false, 0, physicalDefense: 10));
            state.PlayerBoard.Place(new TileCoord(0, 0), new UnitState("enemy-brawler", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, attack * 2 - 10, true, false, 0));
            foreach (var card in new[] { "AcupointSeal", "Goblin", "Orge", "OrcWarrior", "ManaPotion", "Frost" }) state.AI.Hand.Add(card);
            state.AI.Resources.Add(new ResourceSet(9, 1, 0, 3));

            var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance,
                AiSearchOptions.CreatePhaseTwoNeural(model: null));
            var stunnedBeforeAssassinAttack = false;
            for (var step = 0; step < 10 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
            {
                var command = planner.GetNextCommand(state);
                if (command is EndTurnCommand) break;
                if (command is AttackCommand attackCommand &&
                    state.AIBoard.GetOccupant(attackCommand.AttackerCoord)?.RuntimeId == "ai-assassin")
                {
                    var defender = state.PlayerBoard.GetOccupant(attackCommand.TargetCoord);
                    stunnedBeforeAssassinAttack = defender != null && defender.CannotCounterattack;
                }
                Execute(state, provider, command);
            }

            var survivor = state.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "ai-assassin");
            Assert.That(stunnedBeforeAssassinAttack, Is.True, "The defender must be unable to counter when the Assassin strikes.");
            Assert.That(survivor, Is.Not.Null, "The Assassin survives its kill.");
            Assert.That(survivor.IsHiding, Is.True, "A kill hides the Assassin again.");
            Assert.That(state.PlayerBoard.EnumerateOccupants().Count(o => o.Kind == OccupantKind.Unit && o.IsAlive), Is.LessThan(3),
                "One of the melee enemies is gone.");
        }

        // ---- CC-20261210-06 ----

        [Test]
        public void FreshProducer_IsNotPlacedIntoAReadyRangedKiller_ButIsPlacedOnceTheKillerIsRemoved()
        {
            // Elf Elder (30 ranged) destroys a 20 HP Mana Spring before its first turn-start production.
            var provider = LoadRealProvider();
            BattleState Setup(bool aiCanKillElder)
            {
                var state = CreateCleanMainState();
                state.RestoreRuntimeState(10, PlayerId.AI, PhaseType.Main);
                state.Player.Hand.Add("Goblin");
                state.PlayerBoard.Place(new TileCoord(3, 1), new UnitState("enemy-elder", "ElfElder", PlayerId.Player, new TileCoord(3, 1),
                    AttackType.Ranged, 30, 25, true, false, 0));
                if (aiCanKillElder)
                    state.AIBoard.Place(new TileCoord(0, 1), ReadyUnit("ai-shooter", "ElfElder", PlayerId.AI, new TileCoord(0, 1), AttackType.Ranged, 30, 25));
                state.AI.Hand.Add("ManaPond");
                state.AI.Resources.Add(new ResourceSet(6, 0, 0, 0));
                return state;
            }
            List<IBattleCommand> PlayTurn(BattleState state, bool discount)
            {
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.DiscountExposedFreshProducers = discount;
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                var commands = new List<IBattleCommand>();
                for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
                {
                    var command = planner.GetNextCommand(state);
                    if (command is EndTurnCommand) break;
                    commands.Add(command);
                    Execute(state, provider, command);
                }
                return commands;
            }
            bool PlacesManaPond(List<IBattleCommand> commands) =>
                commands.Any(c => c is PlayBuildingCardCommand building && building.CardId == "ManaPond");

            Assert.That(PlacesManaPond(PlayTurn(Setup(aiCanKillElder: false), discount: true)), Is.False,
                "The Mana Spring would die to the Elf Elder before producing anything.");
            Assert.That(PlacesManaPond(PlayTurn(Setup(aiCanKillElder: false), discount: false)), Is.True,
                "Without the discount the planner reproduces the reported placement.");

            var cleared = Setup(aiCanKillElder: true);
            var clearedTurn = PlayTurn(cleared, discount: true);
            Assert.That(PlacesManaPond(clearedTurn), Is.True, "Once the AI removes the Elf Elder the producer is safe to place.");
            Assert.That(cleared.PlayerBoard.EnumerateOccupants().Any(o => o.RuntimeId == "enemy-elder" && o.IsAlive), Is.False);
        }

        // ---- CC-20261210-07 ----

        [Test]
        public void EnemyPiercing_FragileUnitDoesNotStayInTheAttackedMastersColumn()
        {
            // AI master on the front row with a 3 HP Huashan disciple right behind it; a ready enemy Unicorn pierces.
            var provider = LoadRealProvider();
            BattleState Setup()
            {
                var state = CreateCleanMainState();
                state.RestoreRuntimeState(10, PlayerId.AI, PhaseType.Main);
                state.Player.Hand.Add("Goblin");
                state.AIBoard.Move(new TileCoord(2, 1), new TileCoord(2, 0));
                var disciple = new UnitState("ai-disciple", "Huashan_1st_Disciple", PlayerId.AI, new TileCoord(2, 1), AttackType.Melee,
                    20, 3, true, false, 0, hasPiercing: true);
                disciple.HasSummoningSickness = false;
                disciple.RemainingAttacksThisTurn = 1;
                state.AIBoard.Place(disciple.Position, disciple);
                state.PlayerBoard.Place(new TileCoord(1, 0), new UnitState("enemy-unicorn", "Unicorn", PlayerId.Player, new TileCoord(1, 0),
                    AttackType.Melee, 20, 30, true, false, 0, hasPiercing: true));
                return state;
            }
            bool LeavesDiscipleExposed(bool feature)
            {
                var state = Setup();
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.AccountForEnemyPiercing = feature;
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                var attacked = false;
                for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
                {
                    var command = planner.GetNextCommand(state);
                    if (command is EndTurnCommand) break;
                    if (command is AttackCommand attack && state.AIBoard.GetOccupant(attack.AttackerCoord)?.RuntimeId == "ai-disciple")
                        attacked = true;
                    Execute(state, provider, command);
                }
                var disciple = state.AIBoard.EnumerateOccupants().FirstOrDefault(o => o.RuntimeId == "ai-disciple");
                return disciple != null && !attacked && disciple.Position.Column == state.AI.Master.Position.Column;
            }

            Assert.That(LeavesDiscipleExposed(feature: true), Is.False,
                "The Unicorn's attack on the master would pierce into the 3 HP disciple behind it.");
            Assert.That(LeavesDiscipleExposed(feature: false), Is.True, "Without the awareness the planner reproduces the reported end turn.");
        }

        // ---- CC-20261210-08 ----

        [Test]
        public void ProducerGuard_MasterMovesFromTheInnToTheGold3Caravan()
        {
            // The master guards the Inn (Qi 1, cost 2); the Caravan (Gold 3, cost 5) stands behind an empty front tile.
            var provider = LoadRealProvider();
            string GuardedProducer(bool feature)
            {
                var state = CreateCleanMainState();
                state.RestoreRuntimeState(12, PlayerId.AI, PhaseType.Main);
                state.Player.Hand.Add("Goblin");
                state.AIBoard.Move(new TileCoord(2, 1), new TileCoord(1, 0));
                state.AIBoard.Place(new TileCoord(1, 1), new BuildingState("ai-inn", "Inn", PlayerId.AI, new TileCoord(1, 1), canAttack: false,
                    attack: 0, maxHp: 23, turnStartResourceGain: new ResourceSet(0, 1, 0, 0), damageType: DamageType.None));
                state.AIBoard.Place(new TileCoord(3, 1), new BuildingState("ai-caravan", "MerchantCaravan", PlayerId.AI, new TileCoord(3, 1),
                    canAttack: false, attack: 0, maxHp: 23, turnStartResourceGain: new ResourceSet(0, 0, 0, 3), damageType: DamageType.None));
                foreach (var column in new[] { 1, 3 })
                    state.PlayerBoard.Place(new TileCoord(column, 0), new UnitState($"enemy-{column}", "Orge", PlayerId.Player,
                        new TileCoord(column, 0), AttackType.Melee, 30, 50, true, false, 0));
                var options = AiSearchOptions.CreatePhaseTwoNeural(model: null);
                options.PrioritizeProducersByOutput = feature;
                var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, options);
                for (var step = 0; step < 6 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
                {
                    var command = planner.GetNextCommand(state);
                    if (command is EndTurnCommand) break;
                    Execute(state, provider, command);
                }
                var master = state.AI.Master.Position;
                return master.Row == 0 ? state.AIBoard.GetOccupant(new TileCoord(master.Column, 1))?.CardId ?? "none" : "none";
            }

            Assert.That(GuardedProducer(feature: true), Is.EqualTo("MerchantCaravan"),
                "Gold 3 per turn outweighs Qi 1: the master should guard the Caravan.");
            Assert.That(GuardedProducer(feature: false), Is.EqualTo("Inn"),
                "Without the output ranking an established guard never moves (the reported behaviour).");
        }
    }
}
