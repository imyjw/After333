using System;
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
    public sealed class AiNeuralModelTests
    {
        private static ICardDefinitionProvider LoadRealProvider()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath,
                "Project333/Resources/Project333/Data/cards.json"));
            return JsonCardDefinitionDatabase.FromJson(json).CreateProvider();
        }

        private static BattleState CreateCleanMainState()
        {
            var deck = Enumerable.Repeat("Goblin", 25).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.AI));
            state.SetPhase(PhaseType.Main);
            foreach (var p in new[] { state.Player, state.AI })
            {
                foreach (var id in p.Hand.CardIds.ToArray()) p.Hand.Remove(id);
                p.Resources.Spend(p.Resources.Clone());
                p.Master.RemainingAttacksThisTurn = 0;
            }
            return state;
        }

        private static AiNeuralValueModel CreateSyntheticModel()
        {
            var rng = new System.Random(42);
            float[] Make(int n, float scale)
            {
                var arr = new float[n];
                for (var i = 0; i < n; i++) arr[i] = (float)((rng.NextDouble() * 2.0 - 1.0) * scale);
                return arr;
            }

            const int In = AiStateFeatureExtractor.FeatureCount;
            const int H1 = 32;
            const int H2 = 32;
            const int AIn = AiStateFeatureExtractor.ActionFeatureCount;
            const int PH = 16;
            return new AiNeuralValueModel(
                In, H1, H2,
                Make(H1 * In, 0.15f), new float[H1],
                Make(H2 * H1, 0.15f), new float[H2],
                Make(H2, 0.15f), 0.05f,
                AIn, PH,
                Make(PH * AIn, 0.15f), new float[PH],
                Make(PH, 0.15f), -0.02f,
                generation: 2,
                trainedGames: 1200,
                trainedSamples: 35000,
                validationLoss: 0.42f,
                validationAccuracy: 0.78f,
                createdUtc: "2026-12-08T00:00:00Z",
                leakySlope: 0.05f,
                residualScale: 0.50f);
        }

        [Test]
        public void FeatureExtractor_IsBoundedAndStrictlyInvariantToHiddenOpponentHandAndDeck()
        {
            var provider = LoadRealProvider();
            var targeting = new TargetingService();
            var stateA = CreateCleanMainState();
            stateA.AI.Resources.Add(new ResourceSet(3, 2, 1, 5));
            stateA.AI.Hand.Add("Goblin");
            stateA.Player.Hand.Add("RedDragon");
            stateA.Player.Hand.Add("Meteor");

            var stateB = AiBattleStateCopy.Create(stateA);
            stateB.Player.Hand.Remove("RedDragon");
            stateB.Player.Hand.Remove("Meteor");
            stateB.Player.Hand.Add("Skeleton");
            stateB.Player.Hand.Add("Zombie");
            while (stateB.Player.Deck.TryDraw(out _)) { }
            for (var i = 0; i < stateA.Player.Deck.Count; i++) stateB.Player.Deck.AddToTop("OrcWarchief");

            var obsA = AiBattleStateCopy.Create(stateA, hidePrivateZones: true);
            var obsB = AiBattleStateCopy.Create(stateB, hidePrivateZones: true);

            var fA = new float[AiStateFeatureExtractor.FeatureCount];
            var fB = new float[AiStateFeatureExtractor.FeatureCount];
            AiStateFeatureExtractor.Extract(obsA, provider, targeting, fA);
            AiStateFeatureExtractor.Extract(obsB, provider, targeting, fB);

            for (var i = 0; i < fA.Length; i++)
            {
                Assert.That(float.IsNaN(fA[i]) || float.IsInfinity(fA[i]), Is.False, $"Feature {i} must be finite.");
                Assert.That(fA[i], Is.InRange(-1.0001f, 1.0001f), $"Feature {i} out of normalized range.");
                Assert.That(fB[i], Is.EqualTo(fA[i]).Within(0.000001f),
                    $"Feature {i} leaked hidden opponent hand/deck identity.");
            }

            // Also verify 28-dim action feature extractor is bounded and strictly invariant to hidden opponent hand/deck.
            var aA = new float[AiStateFeatureExtractor.ActionFeatureCount];
            var aB = new float[AiStateFeatureExtractor.ActionFeatureCount];
            var playCmd = new PlayUnitCardCommand("Goblin", new TileCoord(0, 0), stateA.AI.Hand.Cards[0].RuntimeId);
            AiStateFeatureExtractor.ExtractActionFeatures(obsA, playCmd, provider, aA);
            AiStateFeatureExtractor.ExtractActionFeatures(obsB, playCmd, provider, aB);
            for (var i = 0; i < aA.Length; i++)
            {
                Assert.That(float.IsNaN(aA[i]) || float.IsInfinity(aA[i]), Is.False, $"Action feature {i} must be finite.");
                Assert.That(aA[i], Is.InRange(-1.0001f, 1.0001f), $"Action feature {i} out of normalized range.");
                Assert.That(aB[i], Is.EqualTo(aA[i]).Within(0.000001f),
                    $"Action feature {i} leaked hidden opponent hand/deck identity.");
            }
        }

        [Test]
        public void FeatureExtractor_OnRawUnmaskedState_IgnoresHiddenOpponentHandDeckAndTrapIdentity()
        {
            // The masked test above cannot fail on extractor reads of hidden zones, because masking already
            // removed them. Feed the raw states directly so the extractor itself must ignore hidden identities.
            var provider = LoadRealProvider();
            var targeting = new TargetingService();
            var stateA = CreateCleanMainState();
            stateA.AI.Resources.Add(new ResourceSet(3, 2, 1, 5));
            stateA.AI.Hand.Add("Goblin");
            stateA.Player.Hand.Add("RedDragon");
            stateA.Player.Hand.Add("Meteor");
            stateA.ArmedTraps.Add(new ArmedTrapState("opp-trap", PlayerId.Player, "SummonTrap",
                TrapTriggerType.EnemyUnitSummoned, TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 2, 0), 1, 0, false, 30));

            var stateB = AiBattleStateCopy.Create(stateA);
            stateB.Player.Hand.Remove("RedDragon");
            stateB.Player.Hand.Remove("Meteor");
            stateB.Player.Hand.Add("Skeleton");
            stateB.Player.Hand.Add("Zombie");
            foreach (var deck in new[] { stateB.Player.Deck, stateB.AI.Deck })
            {
                var count = deck.Count;
                while (deck.TryDraw(out _)) { }
                for (var i = 0; i < count; i++) deck.AddToTop(i % 2 == 0 ? "OrcWarchief" : "Nuclear");
            }
            stateB.ArmedTraps.Clear();
            stateB.ArmedTraps.Add(new ArmedTrapState("opp-trap", PlayerId.Player, TrapMirrorFieldCardRules.CardId,
                TrapTriggerType.EnemyUnitAttacksUnit, TrapEffectType.ReflectAttackerAttackAsMagic,
                new ResourceSet(2, 0, 0, 0), 1));

            var fA = new float[AiStateFeatureExtractor.FeatureCount];
            var fB = new float[AiStateFeatureExtractor.FeatureCount];
            AiStateFeatureExtractor.Extract(stateA, provider, targeting, fA);
            AiStateFeatureExtractor.Extract(stateB, provider, targeting, fB);
            for (var i = 0; i < fA.Length; i++)
            {
                Assert.That(fB[i], Is.EqualTo(fA[i]).Within(0.000001f),
                    $"Raw-state feature {i} read hidden opponent hand/deck/trap identity.");
            }

            var aA = new float[AiStateFeatureExtractor.ActionFeatureCount];
            var aB = new float[AiStateFeatureExtractor.ActionFeatureCount];
            var playCmd = new PlayUnitCardCommand("Goblin", new TileCoord(0, 0), stateA.AI.Hand.Cards[0].RuntimeId);
            AiStateFeatureExtractor.ExtractActionFeatures(stateA, playCmd, provider, aA);
            AiStateFeatureExtractor.ExtractActionFeatures(stateB, playCmd, provider, aB);
            for (var i = 0; i < aA.Length; i++)
            {
                Assert.That(aB[i], Is.EqualTo(aA[i]).Within(0.000001f),
                    $"Raw-state action feature {i} read hidden opponent hand/deck/trap identity.");
            }
        }

        [Test]
        public void PhaseTwoNeuralDecision_IgnoresHiddenOpponentHandDeckAndTrapIdentity()
        {
            // End-to-end with neural value, reply value and policy ordering enabled (AiPlanningTests covers the
            // legacy option set only). Simulation-bounded budget keeps both searches deterministic.
            var provider = LoadRealProvider();
            var model = CreateSyntheticModel();
            var state = CreateCleanMainState();
            state.AI.Resources.Add(new ResourceSet(0, 0, 0, 6));
            state.AI.Hand.Add("Goblin");
            var attacker = new UnitState("ai-a", "OrcWarrior", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 20, 40, true, false, 0);
            attacker.HasSummoningSickness = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(attacker.Position, attacker);
            var defender = new UnitState("pl-d", "OrcWarrior", PlayerId.Player, new TileCoord(3, 0),
                AttackType.Melee, 15, 25, true, false, 0);
            state.PlayerBoard.Place(defender.Position, defender);
            state.Player.Hand.Add("Meteor");
            state.ArmedTraps.Add(new ArmedTrapState("opp-trap", PlayerId.Player, "SummonTrap",
                TrapTriggerType.EnemyUnitSummoned, TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 2, 0), 1, 0, false, 30));

            var other = AiBattleStateCopy.Create(state);
            other.Player.Hand.Remove("Meteor");
            other.Player.Hand.Add("Goblin");
            foreach (var deck in new[] { other.Player.Deck, other.AI.Deck })
            {
                var count = deck.Count;
                while (deck.TryDraw(out _)) { }
                for (var i = 0; i < count; i++) deck.AddToTop("Nuclear");
            }
            other.ArmedTraps.Clear();
            other.ArmedTraps.Add(new ArmedTrapState("opp-trap", PlayerId.Player, TrapMirrorFieldCardRules.CardId,
                TrapTriggerType.EnemyUnitAttacksUnit, TrapEffectType.ReflectAttackerAttackAsMagic,
                new ResourceSet(2, 0, 0, 0), 1));

            AiDecisionService NewPlanner()
            {
                var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
                opts.MaxSimulations = 400;
                opts.MaxMilliseconds = 20000;
                return new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, opts);
            }

            var first = NewPlanner().GetNextCommand(state);
            var second = NewPlanner().GetNextCommand(other);
            Assert.That(DescribeCommand(second), Is.EqualTo(DescribeCommand(first)),
                "Hidden opponent hand/deck/trap identity changed the Phase-2 neural decision.");
        }

        private static string DescribeCommand(IBattleCommand command) => command switch
        {
            AttackCommand a => $"A:{a.AttackerCoord}->{a.TargetCoord}",
            PlayUnitCardCommand u => $"U:{u.CardId}@{u.TargetCoord}",
            PlayBuildingCardCommand b => $"B:{b.CardId}@{b.TargetCoord}",
            MoveOccupantCommand m => $"M:{m.From}->{m.To}",
            CastDamageSpellCommand d => $"D:{d.CardId}->{d.TargetOwnerId}:{d.TargetCoord}",
            _ => command.GetType().Name
        };

        [Test]
        public void NeuralValueModel_JsonRoundTrip_PreservesMetadataAndPredictions()
        {
            var original = CreateSyntheticModel();
            var json = original.ToJson();
            var restored = AiNeuralValueModel.FromJson(json);

            Assert.That(restored.Generation, Is.EqualTo(original.Generation));
            Assert.That(restored.TrainedGames, Is.EqualTo(original.TrainedGames));
            Assert.That(restored.TrainedSamples, Is.EqualTo(original.TrainedSamples));
            Assert.That(restored.ValidationAccuracy, Is.EqualTo(original.ValidationAccuracy).Within(0.001f));
            Assert.That(restored.LeakySlope, Is.EqualTo(original.LeakySlope).Within(0.0001f));
            Assert.That(restored.ResidualScale, Is.EqualTo(original.ResidualScale).Within(0.0001f));

            var feat = new float[AiStateFeatureExtractor.FeatureCount];
            var aFeat = new float[AiStateFeatureExtractor.ActionFeatureCount];
            for (var i = 0; i < feat.Length; i++) feat[i] = (i % 7) * 0.1f;
            for (var i = 0; i < aFeat.Length; i++) aFeat[i] = (i % 5) * 0.15f;

            var v1 = original.EvaluateValue(feat, new float[original.Hidden1Size], new float[original.Hidden2Size]);
            var v2 = restored.EvaluateValue(feat, new float[restored.Hidden1Size], new float[restored.Hidden2Size]);
            Assert.That(v2, Is.EqualTo(v1).Within(0.001f));

            var p1 = original.EvaluateActionPrior(aFeat, new float[original.PolicyHiddenSize]);
            var p2 = restored.EvaluateActionPrior(aFeat, new float[restored.PolicyHiddenSize]);
            Assert.That(p2, Is.EqualTo(p1).Within(0.001f));
        }

        [Test]
        public void DecisionService_WithPhaseTwoNeural_RespectsLethalAndNeverMutatesState()
        {
            var provider = LoadRealProvider();
            var model = CreateSyntheticModel();
            var state = CreateCleanMainState();
            state.Player.Master.CurrentHp = 15;
            var attacker = new UnitState("ai-kill", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 20, 40, true, false, 0);
            attacker.HasSummoningSickness = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(attacker.Position, attacker);

            var beforeKey = AiBattleStateCopy.PositionKey(state);
            var planner = new AiDecisionService(
                provider,
                new TargetingService(),
                ZeroCardUpgradeLevelProvider.Instance,
                AiSearchOptions.CreatePhaseTwoNeural(model));

            var cmd = planner.GetNextCommand(state);
            Assert.That(AiBattleStateCopy.PositionKey(state), Is.EqualTo(beforeKey), "Neural planning must never mutate live state.");
            Assert.That(cmd, Is.TypeOf<AttackCommand>());
            Assert.That(((AttackCommand)cmd).TargetCoord, Is.EqualTo(state.Player.Master.Position));
            Assert.That(planner.LastSimulationCount, Is.LessThanOrEqualTo(1200));
        }

        [Test]
        public void TrainedModelAsset_LoadsAndRanksWinningBoardHigherThanLosingBoard()
        {
            var modelPath = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/ai_value_model.json");
            Assert.That(File.Exists(modelPath), Is.True, "Trained neural model asset must exist in Resources/Project333/Data.");

            var model = AiNeuralValueModel.TryLoadFromFile(modelPath);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Generation, Is.GreaterThanOrEqualTo(1));
            Assert.That(model.TrainedGames, Is.GreaterThanOrEqualTo(100));
            Assert.That(model.ValidationAccuracy, Is.GreaterThan(0.60f));

            var provider = LoadRealProvider();
            var targeting = new TargetingService();
            var h1 = new float[model.Hidden1Size];
            var h2 = new float[model.Hidden2Size];
            var feat = new float[AiStateFeatureExtractor.FeatureCount];

            // Clearly winning board for AI
            var winning = CreateCleanMainState();
            winning.AI.Master.CurrentHp = 310;
            winning.Player.Master.CurrentHp = 45;
            winning.AI.Resources.Add(new ResourceSet(5, 0, 0, 8));
            for (var col = 0; col < 3; col++)
            {
                var u = new UnitState($"w-{col}", "OrcWarchief", PlayerId.AI, new TileCoord(col, 0),
                    AttackType.Melee, 50, 70, true, false, 0);
                u.HasSummoningSickness = false;
                u.RemainingAttacksThisTurn = 1;
                winning.AIBoard.Place(u.Position, u);
            }
            AiStateFeatureExtractor.Extract(winning, provider, targeting, feat);
            var winVal = model.EvaluateValue(feat, h1, h2);

            // Clearly losing board for AI
            var losing = CreateCleanMainState();
            losing.AI.Master.CurrentHp = 45;
            losing.Player.Master.CurrentHp = 310;
            losing.Player.Resources.Add(new ResourceSet(5, 0, 0, 8));
            for (var col = 0; col < 3; col++)
            {
                var u = new UnitState($"l-{col}", "OrcWarchief", PlayerId.Player, new TileCoord(col, 0),
                    AttackType.Melee, 50, 70, true, false, 0);
                u.HasSummoningSickness = false;
                u.RemainingAttacksThisTurn = 1;
                losing.PlayerBoard.Place(u.Position, u);
            }
            AiStateFeatureExtractor.Extract(losing, provider, targeting, feat);
            var loseVal = model.EvaluateValue(feat, h1, h2);

            Assert.That(winVal, Is.GreaterThan(loseVal + 0.5f),
                $"Trained Value MLP should strongly distinguish winning ({winVal:F3}) vs losing ({loseVal:F3}) boards.");
        }

        [Test]
        public void FeatureExtractor_Extended184Dims_CapturesSpatialColumnsUpkeepArchetypeAndPackageEThreats()
        {
            Assert.That(AiStateFeatureExtractor.FeatureCount, Is.EqualTo(184));
            Assert.That(AiStateFeatureExtractor.LegacyFeatureCount176, Is.EqualTo(176));
            Assert.That(AiStateFeatureExtractor.ActionFeatureCount, Is.EqualTo(44));
            var provider = LoadRealProvider();
            var targeting = new TargetingService();

            var safe = CreateCleanMainState();
            safe.AI.Resources.Add(new ResourceSet(0, 0, 8, 0));
            var safeTank = new UnitState("t-safe", "Tank", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Ranged, 40, 60, false, true, sciencePowerUpkeep: 2);
            safe.AIBoard.Place(safeTank.Position, safeTank);

            var draining = CreateCleanMainState();
            var drainShip = new UnitState("s-drain", "SkyBattleship", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Ranged, 50, 90, false, true, sciencePowerUpkeep: 3);
            var drainTank = new UnitState("t-drain", "Tank", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Ranged, 40, 60, false, true, sciencePowerUpkeep: 2);
            var enemyRed = new UnitState("e-red", "RedDragon", PlayerId.Player, new TileCoord(4, 0),
                AttackType.Melee, 50, 80, false, false, 0);
            draining.AIBoard.Place(drainShip.Position, drainShip);
            draining.AIBoard.Place(drainTank.Position, drainTank);
            draining.PlayerBoard.Place(enemyRed.Position, enemyRed);

            var fSafe = new float[AiStateFeatureExtractor.FeatureCount];
            var fDrain = new float[AiStateFeatureExtractor.FeatureCount];
            AiStateFeatureExtractor.Extract(safe, provider, targeting, fSafe);
            AiStateFeatureExtractor.Extract(draining, provider, targeting, fDrain);

            Assert.That(fDrain[88], Is.GreaterThan(fSafe[88]), "Feature 88 must track total Science power upkeep.");
            Assert.That(fSafe[89], Is.EqualTo(0f).Within(0.001f), "Sufficient power must have zero upkeep deficit.");
            Assert.That(fDrain[89], Is.GreaterThan(0.5f), "Feature 89 must spike when Science upkeep exceeds available power.");
            Assert.That(fDrain[116], Is.EqualTo(1.0f).Within(0.001f), "Feature 116 must encode AI SkyBattleship/Tank presence.");
            Assert.That(fDrain[124], Is.EqualTo(0.5f).Within(0.001f), "Feature 124 must encode opponent RedDragon presence.");
            // Spatial column 0 (AI col 0 faces Opp col 4): AI SkyBattleship at (0,0) vs Opp RedDragon at (4,0)!
            Assert.That(fDrain[136], Is.GreaterThan(0.8f), "Feature 136 must encode AI col-0 front toughness.");
            Assert.That(fDrain[138], Is.GreaterThan(0.8f), "Feature 138 must encode facing Opp col-4 front toughness.");

            // Package E [176..183]: TimedBomb+NuclearPowerPlant chain, public Murim/Science/Fantasy threats, affordable trap defense
            var threatState = CreateCleanMainState();
            threatState.RestoreRuntimeState(18, PlayerId.AI, PhaseType.Main);
            threatState.Player.Hand.Add("Goblin");
            threatState.Player.Hand.Add("Skeleton");
            threatState.Player.Hand.Add("Zombie");
            threatState.Player.Resources.Add(new ResourceSet(10, 10, 15, 0));
            var aiHero = new UnitState("ai-h", "Hero", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 90, 90, true, false, 0);
            var aiNpp = new BuildingState("ai-npp", NuclearPowerPlantRules.CardId, PlayerId.AI, new TileCoord(1, 1),
                canAttack: false, attack: 0, maxHp: 30, damageType: DamageType.None);
            threatState.AIBoard.Place(aiHero.Position, aiHero);
            threatState.AIBoard.Place(aiNpp.Position, aiNpp);
            threatState.PersistentEffects.Add(new Project333.Runtime.Domain.Effects.PersistentEffectState(
                TimedBombRules.CardId, PlayerId.Player, TimedBombRules.EffectId,
                16, "Detonates next turn", new ResourceSet(),
                remainingTriggers: 1, effectDamage: TimedBombRules.BaseDamage,
                effectDamageType: DamageType.Physical, totalTriggers: 3));
            threatState.ArmedTraps.Add(new ArmedTrapState("st-aff", PlayerId.AI, "SummonTrap",
                TrapTriggerType.EnemyUnitSummoned, TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 2, 0), 10, 0, false, 30));
            threatState.AI.Resources.Add(new ResourceSet(0, 0, 2, 0));

            var fThreat = new float[AiStateFeatureExtractor.FeatureCount];
            AiStateFeatureExtractor.Extract(threatState, provider, targeting, fThreat);
            Assert.That(fThreat[176], Is.GreaterThan(0.5f), "Feature 176 must spike for imminent TimedBomb + NuclearPowerPlant chain (33+30=63).");
            Assert.That(fThreat[178], Is.GreaterThan(0.8f), "Feature 178 must capture public Murim Gu threat against huge AI Hero.");
            Assert.That(fThreat[179], Is.GreaterThan(0.8f), "Feature 179 must capture public Science Nuclear threat readiness.");
            Assert.That(fThreat[180], Is.GreaterThan(0.5f), "Feature 180 must capture public Fantasy Meteor/Dragon threat readiness.");
            Assert.That(fThreat[182], Is.GreaterThan(0.2f), "Feature 182 must reward affordable armed trap readiness.");
            Assert.That(fThreat[183], Is.GreaterThan(0.5f), "Feature 183 must encode game phase progression.");

            // Backward compatibility: legacy 176-dim models (Gen 18) must deserialize and evaluate cleanly against 184-dim feature arrays.
            const int Legacy176 = AiStateFeatureExtractor.LegacyFeatureCount176;
            const int H1 = 16;
            const int H2 = 16;
            const int AIn = AiStateFeatureExtractor.ActionFeatureCount;
            const int PH = 8;
            var legacy176 = new AiNeuralValueModel(
                Legacy176, H1, H2,
                new float[H1 * Legacy176], new float[H1],
                new float[H2 * H1], new float[H2],
                new float[H2], 0.1f,
                AIn, PH,
                new float[PH * AIn], new float[PH],
                new float[PH], 0.0f,
                generation: 18, leakySlope: 0.05f, residualScale: 0.50f);
            var restoredLegacy = AiNeuralValueModel.FromJson(legacy176.ToJson());
            Assert.That(restoredLegacy.InputSize, Is.EqualTo(176));
            var legacyVal = restoredLegacy.EvaluateValue(fThreat, new float[H1], new float[H2]);
            Assert.That(float.IsNaN(legacyVal) || float.IsInfinity(legacyVal), Is.False);
            Assert.That(restoredLegacy.HasMulliganHead, Is.False);
        }

        [Test]
        public void PackageF_LearnedMulliganHead_RoundTripsJson_Evaluates32Subsets_AndFallsBackCleanly()
        {
            var provider = LoadRealProvider();
            const int In = AiStateFeatureExtractor.FeatureCount;
            const int H1 = 8;
            const int H2 = 8;
            const int ActIn = AiStateFeatureExtractor.ActionFeatureCount;
            const int PH = 4;
            const int MulIn = AiMulliganPolicy.MulliganFeatureCount;
            const int MulH = 8;

            // Construct a deterministic Mulligan Head that strongly rewards keeping draw engines (feature [40])
            // and keeping T1 playable cards (feature [4]), while penalizing keeping heavy unplayable cards (feature [14]).
            var mw1 = new float[MulH * MulIn];
            var mb1 = new float[MulH];
            var mw2 = new float[MulH];
            mw1[0 * MulIn + 40] = 3.0f;  // draw engine kept
            mw1[1 * MulIn + 4] = 2.0f;   // T1 playable kept
            mw1[2 * MulIn + 14] = 3.0f;  // heavy unplayable kept
            mw2[0] = 1.5f;
            mw2[1] = 1.0f;
            mw2[2] = -2.5f;

            var model = new AiNeuralValueModel(
                In, H1, H2,
                new float[H1 * In], new float[H1],
                new float[H2 * H1], new float[H2],
                new float[H2], 0f,
                ActIn, PH,
                new float[PH * ActIn], new float[PH],
                new float[PH], 0f,
                generation: 29,
                trainedGames: 44400,
                trainedSamples: 1000,
                validationLoss: 0.25f,
                validationAccuracy: 0.78f,
                leakySlope: 0.05f,
                residualScale: 0.50f,
                mulliganInputSize: MulIn,
                mulliganHiddenSize: MulH,
                mw1: mw1,
                mb1: mb1,
                mw2: mw2,
                mb2: 0f,
                mulliganValidationAccuracy: 0.62f);

            var restored = AiNeuralValueModel.FromJson(model.ToJson());
            Assert.That(restored.HasMulliganHead, Is.True);
            Assert.That(restored.MulliganInputSize, Is.EqualTo(MulIn));
            Assert.That(restored.MulliganHiddenSize, Is.EqualTo(MulH));
            Assert.That(restored.MulliganValidationAccuracy, Is.EqualTo(0.62f).Within(1e-4f));

            var policy = new AiMulliganPolicy();
            var hand = new[] { "FlyingEye", "Goblin", "RedDragon", "Nuclear", "Meteor" };
            var deck = new[] { "Goblin", "OrcWarrior", "FlyingEye", "ManaWeaver", "GoldMiner" };

            var features = new float[MulIn];
            AiMulliganPolicy.ExtractOpeningSubsetFeatures(hand, 0b00011, isFirstPlayer: true, provider, deck, features);
            Assert.That(features[0], Is.EqualTo(1f));
            Assert.That(features[40], Is.GreaterThan(0f));
            var score = restored.EvaluateMulliganSubset(features, new float[MulH]);
            Assert.That(score, Is.GreaterThan(0.5f));

            var replace = policy.SelectCardsToReplace(hand, isFirstPlayer: true, provider, deck, restored);
            Assert.That(replace, Does.Not.Contain("FlyingEye"));
            Assert.That(replace, Does.Contain("RedDragon"));
            Assert.That(replace, Does.Contain("Nuclear"));

            // Legacy model without mulligan head falls back transparently to heuristic without throwing.
            var legacyModel = new AiNeuralValueModel(
                In, H1, H2,
                new float[H1 * In], new float[H1],
                new float[H2 * H1], new float[H2],
                new float[H2], 0f,
                ActIn, PH,
                new float[PH * ActIn], new float[PH],
                new float[PH], 0f);
            Assert.That(legacyModel.HasMulliganHead, Is.False);
            var fallback = policy.SelectCardsToReplace(hand, isFirstPlayer: true, provider, deck, legacyModel);
            var heuristic = policy.SelectCardsToReplace(hand, isFirstPlayer: true, provider);
            Assert.That(fallback, Is.EqualTo(heuristic));
        }
    }
}
