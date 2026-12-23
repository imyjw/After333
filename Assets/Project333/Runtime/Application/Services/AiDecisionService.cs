#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    public sealed class AiSearchOptions
    {
        public int MaxDepth { get; set; } = 3;
        public int BeamWidth { get; set; } = 5;
        public int MaxSimulations { get; set; } = 1200;
        public int MaxMilliseconds { get; set; } = 100;
        public bool EnableLethalSolver { get; set; } = true;
        public bool EnableOpponentReply { get; set; } = true;
        public int OpponentReplyTopK { get; set; } = 5;
        public bool EnableTurnPlanCache { get; set; } = true;
        public bool UseSingleSampleForDeterministic { get; set; } = true;
        public bool UseEnhancedEvaluation { get; set; } = true;
        public double OpponentReplyBlunderThreshold { get; set; } = 0.0;
        public double OpponentReplyWeight { get; set; } = 0.0;
        public double NeuralValueWeight { get; set; } = 0.0;
        public double NeuralReplyValueWeight { get; set; } = 0.0;
        public bool UseNeuralPolicyOrdering { get; set; } = false;
        public bool UseDynamicPhaseNeuralBlend { get; set; } = false;
        public AiNeuralValueModel? NeuralModel { get; set; }
        public double ExplorationNoise { get; set; } = 0.0;
        public int ExplorationSeed { get; set; } = 0;

        // CC-20261209-04 search fixes, default on. Switches exist only so the offline benchmark can measure
        // each fix head-to-head against the previous behaviour in one process.
        public bool PrioritizeEmergencyReplyCandidate { get; set; } = true;
        public bool BlockMasterReexposure { get; set; } = true;
        public bool TurnSearchCapAfterLethal { get; set; } = true;

        // CC-20261209-05 search/evaluation fixes, default on; same benchmark-only switch pattern as above.
        public bool DepthAwareLethalSolver { get; set; } = true;
        public bool ClassifyDeepBeamByParentState { get; set; } = true;
        // CC-20261209-06: occupants an opponent Timed Bomb destroys before the AI acts again keep no material value.
        public bool DiscountTimedBombDoomedOccupants { get; set; } = true;
        // CC-20261209-07: infer the opponent's hidden traps from public resources and lead with expendable attackers/summons.
        public bool InferHiddenTrapRisk { get; set; } = true;
        // CC-20261209-08: pair counter-disabling spells with the melee attack they make safe; value hidden re-hiding assassins.
        public bool CounterDisableMeleeCombos { get; set; } = true;
        public bool ValueHiddenRehidingAssassins { get; set; } = true;
        // CC-20261210-06: a freshly summoned producer a visible enemy can destroy before it produces keeps no value.
        public bool DiscountExposedFreshProducers { get; set; } = true;
        // CC-20261210-07: enemy Piercing awareness (the area-card spread from the same task was rolled back on request).
        public bool AccountForEnemyPiercing { get; set; } = true;
        // CC-20261210-08: guard producers by output / needed resource / HP; destruction-effect producers situationally.
        public bool PrioritizeProducersByOutput { get; set; } = true;

        /// <summary>
        /// Phase-2 Neural Hybrid configuration combining tactical search with the Self-Play Value/Policy MLP.
        /// Gracefully falls back to Phase-1 heuristic if no model file is loaded.
        /// </summary>
        public static AiSearchOptions CreatePhaseTwoNeural(
            AiNeuralValueModel? model = null,
            double valueWeight = 160.0,
            double replyValueWeight = 65.0,
            bool useDynamicPhaseBlend = false)
        {
            return new AiSearchOptions
            {
                MaxDepth = 5,
                BeamWidth = 6,
                MaxSimulations = 1600,
                MaxMilliseconds = 140,
                EnableLethalSolver = true,
                EnableOpponentReply = true,
                OpponentReplyTopK = 6,
                EnableTurnPlanCache = true,
                UseSingleSampleForDeterministic = true,
                UseEnhancedEvaluation = true,
                OpponentReplyBlunderThreshold = 25.0,
                OpponentReplyWeight = 0.40,
                NeuralValueWeight = valueWeight,
                NeuralReplyValueWeight = replyValueWeight,
                UseNeuralPolicyOrdering = true,
                UseDynamicPhaseNeuralBlend = useDynamicPhaseBlend,
                NeuralModel = model
            };
        }

        /// <summary>
        /// Exact configuration of the previous 3-beam AI (pre-2026-12-06) for fair head-to-head benchmarking.
        /// </summary>
        public static AiSearchOptions CreateLegacyThreeBeam()
        {
            return new AiSearchOptions
            {
                MaxDepth = 3,
                BeamWidth = 5,
                MaxSimulations = 1200,
                MaxMilliseconds = 80,
                EnableLethalSolver = false,
                EnableOpponentReply = false,
                OpponentReplyTopK = 0,
                EnableTurnPlanCache = false,
                UseSingleSampleForDeterministic = false,
                UseEnhancedEvaluation = false,
                OpponentReplyBlunderThreshold = 0.0,
                OpponentReplyWeight = 0.0,
                NeuralValueWeight = 0.0,
                NeuralReplyValueWeight = 0.0,
                UseNeuralPolicyOrdering = false,
                // Keep the legacy baseline on the pre-CC-20261209-04 search behaviour.
                PrioritizeEmergencyReplyCandidate = false,
                BlockMasterReexposure = false,
                TurnSearchCapAfterLethal = false,
                DepthAwareLethalSolver = false,
                ClassifyDeepBeamByParentState = false,
                DiscountTimedBombDoomedOccupants = false,
                InferHiddenTrapRisk = false,
                CounterDisableMeleeCombos = false,
                ValueHiddenRehidingAssassins = false,
                DiscountExposedFreshProducers = false,
                AccountForEnemyPiercing = false,
                PrioritizeProducersByOutput = false
            };
        }

        internal AiSearchOptions ConstrainWith(AiSearchOptions cap)
        {
            var validatedCap = cap.CloneValidated();
            return new AiSearchOptions
            {
                MaxDepth = Math.Min(MaxDepth, validatedCap.MaxDepth),
                BeamWidth = Math.Min(BeamWidth, validatedCap.BeamWidth),
                MaxSimulations = Math.Min(MaxSimulations, validatedCap.MaxSimulations),
                MaxMilliseconds = Math.Min(MaxMilliseconds, validatedCap.MaxMilliseconds),
                EnableLethalSolver = EnableLethalSolver && validatedCap.EnableLethalSolver,
                EnableOpponentReply = EnableOpponentReply && validatedCap.EnableOpponentReply,
                OpponentReplyTopK = Math.Min(OpponentReplyTopK, validatedCap.OpponentReplyTopK),
                EnableTurnPlanCache = EnableTurnPlanCache && validatedCap.EnableTurnPlanCache,
                UseSingleSampleForDeterministic = UseSingleSampleForDeterministic && validatedCap.UseSingleSampleForDeterministic,
                UseEnhancedEvaluation = UseEnhancedEvaluation && validatedCap.UseEnhancedEvaluation,
                // A load cap may only make the blunder guard lighter: smaller weight, larger (more tolerant) threshold.
                OpponentReplyBlunderThreshold = Math.Max(OpponentReplyBlunderThreshold, validatedCap.OpponentReplyBlunderThreshold),
                OpponentReplyWeight = Math.Min(OpponentReplyWeight, validatedCap.OpponentReplyWeight),
                NeuralValueWeight = Math.Min(NeuralValueWeight, validatedCap.NeuralValueWeight),
                NeuralReplyValueWeight = Math.Min(NeuralReplyValueWeight, validatedCap.NeuralReplyValueWeight),
                UseNeuralPolicyOrdering = UseNeuralPolicyOrdering && validatedCap.UseNeuralPolicyOrdering,
                UseDynamicPhaseNeuralBlend = UseDynamicPhaseNeuralBlend && validatedCap.UseDynamicPhaseNeuralBlend,
                NeuralModel = NeuralModel ?? validatedCap.NeuralModel,
                ExplorationNoise = ExplorationNoise,
                ExplorationSeed = ExplorationSeed,
                PrioritizeEmergencyReplyCandidate = PrioritizeEmergencyReplyCandidate,
                BlockMasterReexposure = BlockMasterReexposure,
                TurnSearchCapAfterLethal = TurnSearchCapAfterLethal,
                DepthAwareLethalSolver = DepthAwareLethalSolver,
                ClassifyDeepBeamByParentState = ClassifyDeepBeamByParentState,
                DiscountTimedBombDoomedOccupants = DiscountTimedBombDoomedOccupants,
                InferHiddenTrapRisk = InferHiddenTrapRisk,
                CounterDisableMeleeCombos = CounterDisableMeleeCombos,
                ValueHiddenRehidingAssassins = ValueHiddenRehidingAssassins,
                DiscountExposedFreshProducers = DiscountExposedFreshProducers,
                AccountForEnemyPiercing = AccountForEnemyPiercing,
                PrioritizeProducersByOutput = PrioritizeProducersByOutput
            };
        }

        internal AiSearchOptions CloneValidated()
        {
            if (MaxDepth < 1 || MaxDepth > 6 || BeamWidth < 1 || MaxSimulations < 4 || MaxMilliseconds < 1)
                throw new ArgumentOutOfRangeException(nameof(AiSearchOptions));
            return new AiSearchOptions
            {
                MaxDepth = MaxDepth,
                BeamWidth = Math.Min(12, BeamWidth),
                MaxSimulations = MaxSimulations,
                MaxMilliseconds = MaxMilliseconds,
                EnableLethalSolver = EnableLethalSolver,
                EnableOpponentReply = EnableOpponentReply,
                OpponentReplyTopK = Math.Max(0, Math.Min(12, OpponentReplyTopK)),
                EnableTurnPlanCache = EnableTurnPlanCache,
                UseSingleSampleForDeterministic = UseSingleSampleForDeterministic,
                UseEnhancedEvaluation = UseEnhancedEvaluation,
                OpponentReplyBlunderThreshold = Math.Max(0.0, OpponentReplyBlunderThreshold),
                OpponentReplyWeight = Math.Max(0.0, Math.Min(1.0, OpponentReplyWeight)),
                NeuralValueWeight = Math.Max(0.0, NeuralValueWeight),
                NeuralReplyValueWeight = Math.Max(0.0, NeuralReplyValueWeight),
                UseNeuralPolicyOrdering = UseNeuralPolicyOrdering,
                UseDynamicPhaseNeuralBlend = UseDynamicPhaseNeuralBlend,
                NeuralModel = NeuralModel,
                ExplorationNoise = Math.Max(0.0, ExplorationNoise),
                ExplorationSeed = ExplorationSeed,
                PrioritizeEmergencyReplyCandidate = PrioritizeEmergencyReplyCandidate,
                BlockMasterReexposure = BlockMasterReexposure,
                TurnSearchCapAfterLethal = TurnSearchCapAfterLethal,
                DepthAwareLethalSolver = DepthAwareLethalSolver,
                ClassifyDeepBeamByParentState = ClassifyDeepBeamByParentState,
                DiscountTimedBombDoomedOccupants = DiscountTimedBombDoomedOccupants,
                InferHiddenTrapRisk = InferHiddenTrapRisk,
                CounterDisableMeleeCombos = CounterDisableMeleeCombos,
                ValueHiddenRehidingAssassins = ValueHiddenRehidingAssassins,
                DiscountExposedFreshProducers = DiscountExposedFreshProducers,
                AccountForEnemyPiercing = AccountForEnemyPiercing,
                PrioritizeProducersByOutput = PrioritizeProducersByOutput
            };
        }
    }

    /// <summary>
    /// Cumulative search statistics of one planner, for a one-line operational summary per server AI battle.
    /// Holds counts and timings only (no battle state, cards or account data). Thread-safe.
    /// </summary>
    public sealed class AiSearchTelemetry
    {
        private readonly object _sync = new object();
        private readonly List<double> _searchMilliseconds = new List<double>();
        private int _decisions;
        private int _cachedPlanDecisions;
        private int _budgetExhausted;
        private int _turnCapHits;
        private int _lethalFound;
        private int _replyRuns;
        private int _replyCandidatesSkipped;
        private int _maxSimulations;
        private long _totalSimulations;
        private long _completedDepthSum;
        private double _budgetMillisecondsSum;

        public int Decisions { get { lock (_sync) return _decisions; } }
        public int CachedPlanDecisions { get { lock (_sync) return _cachedPlanDecisions; } }
        public int BudgetExhausted { get { lock (_sync) return _budgetExhausted; } }
        public int TurnCapHits { get { lock (_sync) return _turnCapHits; } }
        public int ReplyRuns { get { lock (_sync) return _replyRuns; } }
        public int ReplyCandidatesSkipped { get { lock (_sync) return _replyCandidatesSkipped; } }
        public int MaxSimulations { get { lock (_sync) return _maxSimulations; } }
        public long TotalSimulations { get { lock (_sync) return _totalSimulations; } }

        internal void Record(int simulations, int completedDepth, double elapsedMilliseconds, int budgetMilliseconds,
            bool usedCachedPlan, bool budgetExhausted, bool hitTurnCap, bool foundLethal, bool replyRan, int replySkipped)
        {
            lock (_sync)
            {
                _decisions++;
                if (usedCachedPlan)
                {
                    _cachedPlanDecisions++;
                    return;
                }
                _totalSimulations += Math.Max(0, simulations);
                _maxSimulations = Math.Max(_maxSimulations, simulations);
                _completedDepthSum += Math.Max(0, completedDepth);
                _budgetMillisecondsSum += budgetMilliseconds;
                _searchMilliseconds.Add(elapsedMilliseconds);
                if (budgetExhausted) _budgetExhausted++;
                if (hitTurnCap) _turnCapHits++;
                if (foundLethal) _lethalFound++;
                if (replyRan) _replyRuns++;
                _replyCandidatesSkipped += Math.Max(0, replySkipped);
            }
        }

        /// <summary>Averages cover searched (non-cached) decisions; times are wall-clock milliseconds.</summary>
        public string FormatSummary()
        {
            lock (_sync)
            {
                var searched = _searchMilliseconds.Count;
                var sorted = _searchMilliseconds.ToArray();
                Array.Sort(sorted);
                double avgMs = 0, maxMs = 0;
                for (var i = 0; i < sorted.Length; i++) avgMs += sorted[i];
                if (searched > 0)
                {
                    avgMs /= searched;
                    maxMs = sorted[searched - 1];
                }
                var p95 = searched == 0 ? 0 : sorted[Math.Min(searched - 1, (int)Math.Ceiling(searched * 0.95) - 1)];
                var div = Math.Max(1, searched);
                return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "decisions={0} searched={1} cached={2} sims(avg/max)={3:F0}/{4} depth(avg)={5:F2} " +
                    "ms(avg/p95/max)={6:F1}/{7:F1}/{8:F1} budgetMs(avg)={9:F0} budgetEx={10} turnCap={11} lethal={12} " +
                    "replyRuns={13} replySkipped={14}",
                    _decisions, searched, _cachedPlanDecisions, (double)_totalSimulations / div, _maxSimulations,
                    (double)_completedDepthSum / div, avgMs, p95, maxMs, _budgetMillisecondsSum / div,
                    _budgetExhausted, _turnCapHits, _lethalFound, _replyRuns, _replyCandidatesSkipped);
            }
        }
    }

    /// <summary>
    /// CC-20261209-07: public-information model of the opponent's hidden traps. Candidates are the released trap
    /// definitions the opponent can pay for right now (Gold covers any shortfall), weighted by its public civilization
    /// signals and minus the types already ruled out this game. The search charges, for each candidate, the first action
    /// on a path that would set it off: presence probability x (effect loss + cancelled attack value - activation cost
    /// the opponent pays). Cheap or expendable probes therefore lead, and the risky action follows once the trap fired
    /// or was ruled out.
    /// </summary>
    internal sealed class AiTrapRiskModel
    {
        internal sealed class Candidate
        {
            public string CardId = string.Empty;
            public TrapTriggerType Trigger;
            public TrapEffectType Effect;
            public ResourceSet Cost = new ResourceSet();
            public int Amount;
            public double Presence;
            public int Bit;
        }

        private const double UnsignalledCivilizationWeight = 0.5;
        // A fired trap is a spent opponent card (the evaluator values a hand card at 7).
        private const double SpentTrapCardValue = 7.0;
        // A unit lost to a trap costs its replacement (card cost) plus a quarter of its board value; the trap is gone too.
        private const double LostBoardValueShare = 0.25;
        private readonly ICardDefinitionProvider _provider;
        private readonly List<TrapSpellCardDefinition> _definitions = new List<TrapSpellCardDefinition>();
        private readonly Dictionary<string, double> _cardCostValues = new Dictionary<string, double>(StringComparer.Ordinal);

        public AiTrapRiskModel(ICardDefinitionProvider provider)
        {
            _provider = provider;
            foreach (var definition in provider.GetAll())
            {
                if (definition is TrapSpellCardDefinition trap && trap.IncludeInDraft &&
                    trap.TriggerType != TrapTriggerType.None && trap.EffectType != TrapEffectType.None)
                    _definitions.Add(trap);
            }
        }

        public IReadOnlyList<TrapSpellCardDefinition> Definitions => _definitions;

        /// <summary>Null when the opponent has no hidden trap or none of the possible traps is payable.</summary>
        public List<Candidate>? BuildCandidates(BattleState observation, ICollection<string> ruledOut)
        {
            var hidden = observation.Player.HiddenTrapCount;
            if (hidden <= 0 || _definitions.Count == 0) return null;
            AiStateFeatureExtractor.DetectPublicOpponentCivilizationSignals(observation, _provider,
                out var murim, out var science, out var fantasy);
            var resources = observation.Player.Resources;
            var list = new List<Candidate>();
            var weights = new List<double>();
            double weightSum = 0;
            foreach (var definition in _definitions)
            {
                if (ruledOut.Contains(definition.CardId)) continue;
                var cost = definition.ActivationCost;
                if (!resources.CanAfford(cost)) continue;
                var weight = (cost.Mana > 0 && fantasy < 0.5f) || (cost.Qi > 0 && murim < 0.5f) ||
                             (cost.Power > 0 && science < 0.5f)
                    ? UnsignalledCivilizationWeight
                    : 1.0;
                list.Add(new Candidate
                {
                    CardId = definition.CardId, Trigger = definition.TriggerType, Effect = definition.EffectType,
                    Cost = cost, Amount = definition.Damage, Bit = 1 << list.Count
                });
                weights.Add(weight);
                weightSum += weight;
            }
            if (list.Count == 0 || weightSum <= 0) return null;
            for (var i = 0; i < list.Count; i++)
            {
                var single = weights[i] / weightSum;
                list[i].Presence = 1.0 - Math.Pow(1.0 - single, hidden);
            }
            return list;
        }

        // Mirrors TrapService.MatchesAcceptedAttack for the trap owner = Player, attacker = AI.
        public static bool MatchesAttack(Candidate trap, BattleState state, OccupantState attacker, OccupantState target)
        {
            if (attacker == null || target == null || !attacker.IsAlive || !target.IsAlive || attacker.IsUnderHuanShu) return false;
            var attackerIsUnit = attacker.Kind == OccupantKind.Unit;
            var targetIsMaster = target.Kind == OccupantKind.Master && ReferenceEquals(state.Player.Master, target);
            switch (trap.Trigger)
            {
                case TrapTriggerType.EnemyRangedUnitAttacksMaster:
                    return trap.Effect == TrapEffectType.DestroyAttacker && attackerIsUnit &&
                           attacker.AttackType == AttackType.Ranged && targetIsMaster;
                case TrapTriggerType.EnemyMeleeUnitAttacksMaster:
                    return trap.Effect == TrapEffectType.DestroyAttacker && attackerIsUnit &&
                           attacker.AttackType == AttackType.Melee && targetIsMaster;
                case TrapTriggerType.EnemyUnitAttacksMaster:
                    return (trap.Effect == TrapEffectType.ReturnAttackerToHand || trap.Effect == TrapEffectType.DestroyAttacker) &&
                           attackerIsUnit && targetIsMaster;
                case TrapTriggerType.EnemyUnitAttacksOccupant:
                    return trap.Effect == TrapEffectType.RedirectAttackToRandomEnemyOccupant && IsUnitOrMaster(attacker) &&
                           HasOtherOwnOccupant(state, attacker);
                case TrapTriggerType.EnemyUnitAttacksUnit:
                    return (trap.Effect == TrapEffectType.ReflectAttackerAttackAsMagic ||
                            trap.Effect == TrapEffectType.CancelAttackAndDamageAttackerPhysical) &&
                           IsUnitOrMaster(attacker) && IsUnitOrMaster(target);
                default:
                    return false;
            }
        }

        public static bool MatchesSummon(Candidate trap) =>
            trap.Trigger == TrapTriggerType.EnemyUnitSummoned && trap.Effect == TrapEffectType.DamageSummonedUnitPhysical;

        /// <summary>
        /// Loss (evaluator-like points) if this trap fires on the attack: the effect on our side plus the cancelled
        /// attack, net of what the opponent spends (activation cost and the trap card itself).
        /// </summary>
        public double AttackLoss(Candidate trap, BattleState before, BattleState after, OccupantState attacker, OccupantState target)
        {
            var effect = 0.0;
            switch (trap.Effect)
            {
                case TrapEffectType.DestroyAttacker:
                    effect = LostUnitValue(attacker);
                    break;
                case TrapEffectType.ReturnAttackerToHand:
                    var owner = before.AI;
                    effect = owner.Hand.Count < owner.MaxHandSize
                        ? CardCostValue(attacker.CardId) + OccupantValue(attacker) * 0.15
                        : LostUnitValue(attacker);
                    break;
                case TrapEffectType.CancelAttackAndDamageAttackerPhysical:
                    effect = DamageValue(attacker, DamageResolutionRules.ResolveIncomingDamage(attacker, Math.Max(0, trap.Amount), DamageType.Physical));
                    break;
                case TrapEffectType.ReflectAttackerAttackAsMagic:
                    var reflected = SpellPowerRules.ApplyCurrent(before, PlayerId.Player, Math.Max(0, attacker.Attack), DamageType.Magic);
                    effect = DamageValue(attacker, DamageResolutionRules.ResolveIncomingDamage(attacker, reflected, DamageType.Magic));
                    break;
                case TrapEffectType.RedirectAttackToRandomEnemyOccupant:
                    effect = RedirectValue(before, attacker);
                    break;
            }
            return effect + CancelledAttackValue(before, after, target) - OpponentSpend(trap, before);
        }

        public double SummonLoss(Candidate trap, BattleState before, OccupantState summoned) =>
            DamageValue(summoned, DamageResolutionRules.ResolveIncomingDamage(summoned, Math.Max(0, trap.Amount), DamageType.Physical)) -
            OpponentSpend(trap, before);

        private static double OpponentSpend(Candidate trap, BattleState before) =>
            ActivationCostValue(trap.Cost, before.Player.Resources) + SpentTrapCardValue;

        private double LostUnitValue(OccupantState unit) =>
            unit is MasterState ? 0 : CardCostValue(unit.CardId) + OccupantValue(unit) * LostBoardValueShare;

        private double CardCostValue(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return 0;
            if (_cardCostValues.TryGetValue(cardId, out var cached)) return cached;
            double value = 0;
            foreach (var definition in _provider.GetAll())
            {
                if (definition == null || !string.Equals(definition.CardId, cardId, StringComparison.Ordinal)) continue;
                var cost = definition.Cost;
                value = cost.Mana * 3.0 + cost.Qi * 3.0 + cost.Power * 2.0 + cost.Gold * 4.0;
                break;
            }
            _cardCostValues[cardId] = value;
            return value;
        }

        internal static double OccupantValue(OccupantState occupant)
        {
            if (occupant == null || occupant is MasterState) return 0;
            var value = 12 + Math.Max(0, occupant.Attack) * 1.35 * Math.Max(1, occupant.EffectiveHitsPerAttack) *
                Math.Min(2, Math.Max(1, occupant.EffectiveMaxAttacksPerTurn)) + Math.Max(0, occupant.CurrentHp) * 0.55;
            var gain = occupant.TurnStartResourceGain;
            if (gain != null && (gain.Mana > 0 || gain.Qi > 0 || gain.Power > 0 || gain.Gold > 0)) value += 20;
            return value;
        }

        private double DamageValue(OccupantState victim, int damage)
        {
            if (damage <= 0) return 0;
            if (victim is MasterState) return damage * 1.2;
            if (damage >= victim.CurrentHp && !victim.CanTriggerEndure && !victim.IsInvincible) return LostUnitValue(victim);
            return damage * 0.55;
        }

        private double RedirectValue(BattleState state, OccupantState attacker)
        {
            double total = 0;
            var count = 0;
            var raw = SpellPowerRules.ApplyCurrent(state, PlayerId.AI, Math.Max(0, attacker.Attack), attacker.DamageType);
            foreach (var own in state.AIBoard.EnumerateOccupants())
            {
                if (own == null || ReferenceEquals(own, attacker) || !own.IsAlive) continue;
                var damage = DamageResolutionRules.ResolveIncomingDamage(own, raw, attacker.DamageType) *
                    Math.Max(1, attacker.EffectiveHitsPerAttack);
                total += DamageValue(own, damage);
                count++;
            }
            return count == 0 ? 0 : total / count;
        }

        // What the attack would have achieved (it is cancelled when a trap fires).
        private static double CancelledAttackValue(BattleState before, BattleState after, OccupantState target)
        {
            if (after.IsEnded && after.Result.HasWinner && after.Result.Winner == PlayerId.AI) return 200;
            if (target is MasterState) return Math.Max(0, target.CurrentHp - after.Player.Master.CurrentHp) * 1.2;
            OccupantState? survivor = null;
            foreach (var occupant in after.PlayerBoard.EnumerateOccupants())
            {
                if (occupant != null && occupant.RuntimeId == target.RuntimeId) { survivor = occupant; break; }
            }
            if (survivor == null || !survivor.IsAlive) return OccupantValue(target);
            return Math.Max(0, target.CurrentHp - survivor.CurrentHp) * 0.55;
        }

        // The opponent's payment, Gold covering any shortfall, in the evaluator's resource weights.
        private static double ActivationCostValue(ResourceSet cost, ResourceSet available)
        {
            var mana = Math.Min(cost.Mana, available.Mana);
            var qi = Math.Min(cost.Qi, available.Qi);
            var power = Math.Min(cost.Power, available.Power);
            var gold = cost.Gold + (cost.Mana - mana) + (cost.Qi - qi) + (cost.Power - power);
            return mana * 3.0 + qi * 3.0 + power * 2.0 + gold * 4.0;
        }

        private static bool IsUnitOrMaster(OccupantState occupant) =>
            occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Master;

        private static bool HasOtherOwnOccupant(BattleState state, OccupantState attacker)
        {
            foreach (var own in state.GetBoard(attacker.OwnerId).EnumerateOccupants())
            {
                if (own != null && !ReferenceEquals(own, attacker) && own.IsAlive) return true;
            }
            return false;
        }
    }

    public sealed class AiDecisionService
    {
        private const double ScoreTieEpsilon = 0.0001;
        private const double OpponentBoardLethalPenalty = 500000.0;

        private readonly ICardDefinitionProvider _provider;
        private readonly TargetingService _targeting;
        private readonly AiActionGenerator _generator;
        private readonly AiBattleSimulation _simulation;
        private readonly AiPositionEvaluator _evaluator;
        private readonly AiProducerProtectionPolicy _protectionPolicy;
        private readonly AiLethalSolver _lethalSolver;
        private readonly AiOpponentReplyEvaluator _opponentReplyEvaluator;
        private readonly AiSearchOptions _defaultOptions;
        private readonly HashSet<string> _visited = new HashSet<string>();

        // CC-20261209-07 hidden-trap inference: per-decision candidates and per-game "ruled out" memory.
        private readonly AiTrapRiskModel _trapModel;
        private List<AiTrapRiskModel.Candidate>? _trapCandidates;
        private readonly HashSet<string> _trapRuledOut = new HashSet<string>(StringComparer.Ordinal);
        private int _trapMemoryHiddenCount;
        private PendingTrapTest? _pendingTrapTest;
        private BattleState? _decisionObservation;

        private sealed class PendingTrapTest
        {
            public int TurnNumber;
            public int HiddenBefore;
            public string PositionKeyBefore = string.Empty;
            public List<string> MatchedCardIds = new List<string>();
        }

        /// <summary>Trap card IDs ruled out so far this game (an applicable action did not set them off).</summary>
        public IReadOnlyCollection<string> RuledOutTrapCardIds => _trapRuledOut;

        // Pre-allocated zero-GC scratch buffers for pure-C# neural inference.
        private readonly float[] _featureScratch = new float[AiStateFeatureExtractor.FeatureCount];
        private readonly float[] _actionFeatureScratch = new float[AiStateFeatureExtractor.ActionFeatureCount];
        private float[] _h1Scratch = Array.Empty<float>();
        private float[] _h2Scratch = Array.Empty<float>();
        private float[] _pScratch = Array.Empty<float>();
        private AiNeuralValueModel? _activeModel;
        private Random? _explorationRandom;

        private AiSearchOptions _activeOptions;
        private int _searchSimLimit;
        private double _searchTimeLimit;
        private int _turn = -1;
        private int _decisions;
        private double _turnSearchMilliseconds;

        // Cached multi-step continuation plan within the same turn (0ms reuse when state matches prediction).
        private readonly Queue<CachedPlanStep> _cachedPlan = new Queue<CachedPlanStep>();
        private int _cachedPlanTurn = -1;

        public int LastSimulationCount { get; private set; }
        public int LastCompletedDepth { get; private set; }
        public double LastElapsedMilliseconds { get; private set; }
        public bool LastBudgetExhausted { get; private set; }
        public bool LastUsedCachedPlan { get; private set; }
        public bool LastFoundDedicatedLethal { get; private set; }
        /// <summary>True when the per-turn search time cap ended this decision (EndTurn or hazard escape only).</summary>
        public bool LastHitTurnSearchCap { get; private set; }
        /// <summary>True when this decision ran the 2-Ply opponent board reply rerank.</summary>
        public bool LastRanOpponentReply { get; private set; }
        /// <summary>Reply candidates left unevaluated because the reply budget ran out in this decision.</summary>
        public int LastReplyCandidatesSkipped { get; private set; }
        /// <summary>Cumulative statistics across every decision of this planner (one battle on the server).</summary>
        public AiSearchTelemetry Telemetry { get; } = new AiSearchTelemetry();

        // Per-turn wall-clock cap expressed as a multiple of the per-decision budget (650 ms at the 140 ms
        // normal tier), so lighter load tiers also spend proportionally less CPU per turn.
        private const double TurnSearchCapDecisionMultiple = 650.0 / 140.0;
        private const double LegacyTurnSearchCapMilliseconds = 650.0;

        internal static double ResolveTurnSearchCapMilliseconds(AiSearchOptions options) =>
            options.TurnSearchCapAfterLethal
                ? Math.Max(options.MaxMilliseconds, options.MaxMilliseconds * TurnSearchCapDecisionMultiple)
                : LegacyTurnSearchCapMilliseconds;

        public AiDecisionService(ICardDefinitionProvider provider) : this(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance) { }
        public AiDecisionService(ICardDefinitionProvider provider, ICardUpgradeLevelProvider levels) : this(provider, new TargetingService(), levels) { }
        public AiDecisionService(ICardDefinitionProvider provider, TargetingService targeting) : this(provider, targeting, ZeroCardUpgradeLevelProvider.Instance) { }
        public AiDecisionService(ICardDefinitionProvider provider, TargetingService targeting, ICardUpgradeLevelProvider levels)
            : this(provider, targeting, levels, new AiSearchOptions()) { }

        public AiDecisionService(ICardDefinitionProvider provider, TargetingService targeting, ICardUpgradeLevelProvider levels, AiSearchOptions options)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            if (targeting == null) throw new ArgumentNullException(nameof(targeting));
            if (options == null) throw new ArgumentOutOfRangeException(nameof(options));
            _provider = provider;
            _targeting = targeting;
            _defaultOptions = options.CloneValidated();
            _activeOptions = _defaultOptions;
            _searchSimLimit = _defaultOptions.MaxSimulations;
            _searchTimeLimit = _defaultOptions.MaxMilliseconds;
            ResolveActiveModel(_defaultOptions);
            if (_defaultOptions.ExplorationNoise > 0.0)
            {
                _explorationRandom = new Random(_defaultOptions.ExplorationSeed != 0 ? _defaultOptions.ExplorationSeed : 1337);
            }
            _protectionPolicy = new AiProducerProtectionPolicy(provider);
            _evaluator = new AiPositionEvaluator(_protectionPolicy, _defaultOptions.UseEnhancedEvaluation, provider);
            _generator = new AiActionGenerator(provider, targeting, _protectionPolicy, _defaultOptions.UseEnhancedEvaluation);
            _simulation = new AiBattleSimulation(provider, levels ?? ZeroCardUpgradeLevelProvider.Instance);
            _lethalSolver = new AiLethalSolver(provider, _generator, _simulation);
            _opponentReplyEvaluator = new AiOpponentReplyEvaluator(_generator, _simulation, _evaluator);
            _trapModel = new AiTrapRiskModel(provider);
        }

        public IBattleCommand GetNextCommand(BattleState battleState)
        {
            return GetNextCommand(battleState, null);
        }

        public IBattleCommand GetNextCommand(BattleState battleState, AiSearchOptions? budgetOverride)
        {
            _decisionObservation = null;
            var command = GetNextCommandCore(battleState, budgetOverride);
            RecordTrapTest(command);
            return command;
        }

        private IBattleCommand GetNextCommandCore(BattleState battleState, AiSearchOptions? budgetOverride)
        {
            if (battleState == null) throw new ArgumentNullException(nameof(battleState));
            if (battleState.ActivePlayerId != PlayerId.AI || battleState.Phase != PhaseType.Main || battleState.IsEnded)
                throw new InvalidOperationException("AI decisions require a live AI main phase.");

            _activeOptions = budgetOverride != null ? _defaultOptions.ConstrainWith(budgetOverride) : _defaultOptions;
            ResolveActiveModel(_activeOptions);
            _searchSimLimit = _activeOptions.MaxSimulations;
            _searchTimeLimit = _activeOptions.MaxMilliseconds;
            var watch = Stopwatch.StartNew();
            LastSimulationCount = 0;
            LastCompletedDepth = 0;
            LastBudgetExhausted = false;
            LastUsedCachedPlan = false;
            LastFoundDedicatedLethal = false;
            LastHitTurnSearchCap = false;
            LastRanOpponentReply = false;
            LastReplyCandidatesSkipped = 0;
            _lethalSolver.DepthAwareVisited = _activeOptions.DepthAwareLethalSolver;
            _evaluator.DiscountTimedBombDoomedOccupants = _activeOptions.DiscountTimedBombDoomedOccupants;
            _evaluator.ValueHiddenRehidingAssassins = _activeOptions.ValueHiddenRehidingAssassins;
            _evaluator.DiscountExposedFreshProducers = _activeOptions.DiscountExposedFreshProducers;
            _evaluator.AccountForEnemyPiercing = _activeOptions.AccountForEnemyPiercing;
            _protectionPolicy.PiercingAwareness = _activeOptions.AccountForEnemyPiercing;
            _protectionPolicy.PrioritizeByOutput = _activeOptions.PrioritizeProducersByOutput;
            _generator.GenerateCounterDisableCombos = _activeOptions.CounterDisableMeleeCombos;
            try
            {
                if (_turn != battleState.TurnNumber)
                {
                    _turn = battleState.TurnNumber;
                    _decisions = 0;
                    _turnSearchMilliseconds = 0;
                    _visited.Clear();
                    ClearCachedPlan();
                }

                if (++_decisions >= 64)
                {
                    ClearCachedPlan();
                    return new EndTurnCommand();
                }

                var observation = AiBattleStateCopy.Create(battleState, true);
                var currentPositionKey = AiBattleStateCopy.PositionKey(observation);
                _decisionObservation = observation;
                UpdateTrapMemory(observation, currentPositionKey);
                _trapCandidates = _activeOptions.InferHiddenTrapRisk ? _trapModel.BuildCandidates(observation, _trapRuledOut) : null;

                // Reuse cached continuation plan if the real state matched our exact deterministic prediction
                // and any referenced hand card runtime ID still exists in the live hand.
                if (_activeOptions.EnableTurnPlanCache &&
                    _cachedPlanTurn == battleState.TurnNumber &&
                    _cachedPlan.Count > 0)
                {
                    var nextStep = _cachedPlan.Peek();
                    var handCardValid = !(nextStep.Command is IHandCardCommand cachedHand &&
                        !string.IsNullOrEmpty(cachedHand.HandCardRuntimeId) &&
                        !battleState.AI.Hand.Contains(cachedHand.CardId, cachedHand.HandCardRuntimeId));
                    var activeSourceValid = !(nextStep.Command is ActivateEffectCommand cachedAct &&
                        !string.IsNullOrEmpty(cachedAct.OccupantRuntimeId) &&
                        (battleState.AIBoard.GetOccupant(cachedAct.SourceCoord) == null ||
                         !string.Equals(battleState.AIBoard.GetOccupant(cachedAct.SourceCoord).RuntimeId, cachedAct.OccupantRuntimeId, StringComparison.Ordinal)));
                    if (handCardValid && activeSourceValid &&
                        string.Equals(nextStep.ExpectedPositionKey, currentPositionKey, StringComparison.Ordinal))
                    {
                        _cachedPlan.Dequeue();
                        _visited.Add(currentPositionKey);
                        LastUsedCachedPlan = true;
                        return nextStep.Command;
                    }

                    ClearCachedPlan();
                }

                var root = new Node
                {
                    States = new[] { observation, observation },
                    Depth = 0,
                    MasterExposureHp = observation.AI.Master.CurrentHp
                };
                var turnSearchCapMs = ResolveTurnSearchCapMilliseconds(_activeOptions);
                if (!_activeOptions.TurnSearchCapAfterLethal && _turnSearchMilliseconds >= turnSearchCapMs)
                {
                    LastHitTurnSearchCap = true;
                    ClearCachedPlan();
                    return RequiredHazardEscape(root, watch) ?? new EndTurnCommand();
                }

                _visited.Add(currentPositionKey);

                // Phase 1: Dedicated Lethal Solver (up to 8 steps deep; 0 sims if upper-bound < enemy master HP).
                if (_activeOptions.EnableLethalSolver && _activeOptions.MaxSimulations >= 64)
                {
                    var simCounter = LastSimulationCount;
                    var lethalBudgetSims = Math.Min(140, _activeOptions.MaxSimulations / 4);
                    var lethalBudgetMs = Math.Min(24.0, _activeOptions.MaxMilliseconds * 0.20);
                    var lethalLine = _lethalSolver.TryFindGuaranteedLethal(
                        observation, watch, lethalBudgetSims, lethalBudgetMs, ref simCounter);
                    LastSimulationCount = simCounter;
                    if (lethalLine != null && lethalLine.Count > 0)
                    {
                        LastFoundDedicatedLethal = true;
                        if (_activeOptions.EnableTurnPlanCache && lethalLine.Count > 1)
                        {
                            CacheCommandSequence(observation, battleState.TurnNumber, lethalLine);
                        }
                        return lethalLine[0];
                    }
                }

                // The cheap lethal check above still runs after a long turn; only the full search is skipped.
                if (_activeOptions.TurnSearchCapAfterLethal && _turnSearchMilliseconds >= turnSearchCapMs)
                {
                    LastHitTurnSearchCap = true;
                    ClearCachedPlan();
                    return RequiredHazardEscape(root, watch) ?? new EndTurnCommand();
                }

                var end = new AiAction(-1, new EndTurnCommand());
                var best = Expand(root, end, watch);
                if (best == null) return RequiredHazardEscape(root, watch) ?? new EndTurnCommand();

                // Reserve a small slice of simulation budget for 2-Ply Opponent Board Reply on Top-K plans
                // only when the opponent actually has visible non-master threats or AI Master is low HP.
                var runOpponentReply = _activeOptions.EnableOpponentReply &&
                                       _activeOptions.MaxDepth >= 2 &&
                                       _activeOptions.OpponentReplyTopK > 0 &&
                                       _activeOptions.MaxSimulations >= 64 &&
                                       HasMeaningfulOpponentBoardThreat(observation);
                _searchSimLimit = runOpponentReply
                    ? Math.Max(48, _activeOptions.MaxSimulations - Math.Min(260, _activeOptions.MaxSimulations / 6))
                    : _activeOptions.MaxSimulations;
                _searchTimeLimit = runOpponentReply
                    ? Math.Max(10.0, _activeOptions.MaxMilliseconds * 0.82)
                    : _activeOptions.MaxMilliseconds;

                var bestByFirstAction = new Dictionary<string, Node>();
                var candidateKeysInOrder = new List<string>();
                RecordTopCandidate(bestByFirstAction, candidateKeysInOrder, best);

                var globalBestByPosKey = new Dictionary<string, double>();
                var beamStartSims = LastSimulationCount;
                var beamStartMs = watch.Elapsed.TotalMilliseconds;
                var remainingBeamSims = Math.Max(16, _searchSimLimit - beamStartSims);
                var remainingBeamMs = Math.Max(8.0, _searchTimeLimit - beamStartMs);
                var frontier = new List<Node> { root };
                for (var depth = 1; depth <= _activeOptions.MaxDepth && frontier.Count > 0; depth++)
                {
                    var next = new List<Node>();
                    var seen = new Dictionary<string, Node>();
                    var fraction = depth == _activeOptions.MaxDepth ? 1.0
                        : _activeOptions.MaxDepth >= 5
                            ? (depth == 1 ? 0.38 : depth == 2 ? 0.60 : depth == 3 ? 0.79 : 0.92)
                            : _activeOptions.MaxDepth >= 4
                                ? (depth == 1 ? 0.45 : depth == 2 ? 0.72 : 0.89)
                                : (depth == 1 ? 0.52 : depth == 2 ? 0.82 : 0.92);
                    var depthSimLimit = beamStartSims + remainingBeamSims * fraction;
                    var depthTimeLimit = beamStartMs + remainingBeamMs * fraction;
                    foreach (var parent in frontier)
                    {
                        if (parent.States[0].IsEnded || parent.States[0].ActivePlayerId != PlayerId.AI) continue;
                        var generated = _generator.Generate(parent.States[0]);
                        if (_activeModel != null && _activeOptions.UseNeuralPolicyOrdering && generated.Count > 2)
                        {
                            OrderActionsWithPolicyPrior(parent.States[0], generated, _activeModel);
                        }
                        foreach (var action in generated)
                        {
                            // Measure depth fractions from the remaining beam budget (after lethal solver)
                            // and never cut off depth-1 with 0 expanded actions while hard budget remains.
                            if ((depth > 1 || seen.Count > 0) &&
                                (LastSimulationCount >= depthSimLimit ||
                                 watch.Elapsed.TotalMilliseconds >= depthTimeLimit)) break;
                            if (!HasBudget(watch, _searchSimLimit, _searchTimeLimit)) break;
                            if (parent.Depth + action.Commands.Length > _activeOptions.MaxDepth) continue;
                            var node = Expand(parent, action, watch);
                            if (node == null) continue;
                            // Build each state key once; deterministic single-sample nodes share one state object.
                            var stateKey0 = AiBattleStateCopy.PositionKey(node.States[0]);
                            var stateKey1 = ReferenceEquals(node.States[0], node.States[1])
                                ? stateKey0
                                : AiBattleStateCopy.PositionKey(node.States[1]);
                            var key = stateKey0 + "|" + stateKey1;
                            if (_visited.Contains(stateKey0)) continue;
                            if (seen.TryGetValue(key, out var previous))
                            {
                                if (!IsPreferred(node, previous)) continue;
                                next.Remove(previous);
                            }
                            seen[key] = node;
                            if (IsPreferred(node, best)) best = node;
                            RecordTopCandidate(bestByFirstAction, candidateKeysInOrder, node);
                            // Cross-depth transposition pruning: skip expanding reordered paths (e.g. B->A)
                            // that arrive at an already-explored state with a strictly worse or equal score.
                            var dominatedAcrossDepths = depth >= 2 &&
                                globalBestByPosKey.TryGetValue(key, out var prevGlobalScore) &&
                                node.Score <= prevGlobalScore + ScoreTieEpsilon;
                            if (!dominatedAcrossDepths)
                            {
                                if (!globalBestByPosKey.TryGetValue(key, out var curGlobal) || node.Score > curGlobal)
                                    globalBestByPosKey[key] = node.Score;
                                if (!node.States[0].IsEnded && node.States[0].ActivePlayerId == PlayerId.AI) next.Add(node);
                            }
                        }
                    }
                    LastCompletedDepth = depth;
                    // Resolve otherwise equal attacks by target HP, then retain stable insertion order.
                    for (var i = 1; i < next.Count; i++)
                    {
                        var item = next[i];
                        var j = i - 1;
                        while (j >= 0 && IsPreferred(item, next[j])) { next[j + 1] = next[j]; j--; }
                        next[j + 1] = item;
                    }
                    frontier = DiverseBeam(next, depth, observation);
                }

                // Phase 2: 2-Ply Adversarial Opponent Board Reply on the Top-K distinct first-action plans.
                if (runOpponentReply && !IsImmediateAiWin(best) && bestByFirstAction.Count > 1 &&
                    LastSimulationCount < _activeOptions.MaxSimulations &&
                    watch.Elapsed.TotalMilliseconds < _activeOptions.MaxMilliseconds)
                {
                    LastRanOpponentReply = true;
                    best = RerankWithOpponentBoardReply(bestByFirstAction, candidateKeysInOrder, best, root.MasterExposureHp,
                        observation, AiMovementPolicy.IsMasterSurvivalEmergency(observation), watch);
                }

                // Offline Self-Play exploration only (disabled in production where ExplorationNoise == 0).
                if (_activeOptions.ExplorationNoise > 0.0 && _explorationRandom != null &&
                    !IsImmediateAiWin(best) && bestByFirstAction.Count > 1)
                {
                    best = SelectWithExploration(bestByFirstAction, candidateKeysInOrder, best);
                }

                var chosen = best.First ?? new EndTurnCommand();
                if (chosen is EndTurnCommand)
                {
                    ClearCachedPlan();
                    return RequiredHazardEscape(root, watch) ?? chosen;
                }

                // Cache verified deterministic continuation when the turn is proven complete:
                // either lethal finish, explicit EndTurn, OR search completed a strictly deeper layer
                // proving no further action improved on best.Path (eliminating EndTurn -0.25 tie blockage).
                if (_activeOptions.EnableTurnPlanCache &&
                    best.Path != null &&
                    best.Path.Count > 1 &&
                    best.IsDeterministicPath &&
                    (best.States[0].IsEnded ||
                     best.States[0].ActivePlayerId != PlayerId.AI ||
                     (best.Depth < _activeOptions.MaxDepth && LastCompletedDepth > best.Depth)))
                {
                    CacheCommandSequence(observation, battleState.TurnNumber, best.Path);
                }

                return chosen;
            }
            finally
            {
                LastElapsedMilliseconds = watch.Elapsed.TotalMilliseconds;
                _turnSearchMilliseconds += LastElapsedMilliseconds;
                LastBudgetExhausted = LastSimulationCount >= _activeOptions.MaxSimulations ||
                    LastElapsedMilliseconds >= _activeOptions.MaxMilliseconds;
                Telemetry.Record(LastSimulationCount, LastCompletedDepth, LastElapsedMilliseconds,
                    _activeOptions.MaxMilliseconds, LastUsedCachedPlan, LastBudgetExhausted, LastHitTurnSearchCap,
                    LastFoundDedicatedLethal, LastRanOpponentReply, LastReplyCandidatesSkipped);
            }
        }

        // An applicable attack/summon resolved this turn without consuming a hidden trap: no armed trap is of those types.
        private void UpdateTrapMemory(BattleState observation, string positionKey)
        {
            var hidden = observation.Player.HiddenTrapCount;
            var pending = _pendingTrapTest;
            _pendingTrapTest = null;
            if (hidden <= 0)
            {
                _trapRuledOut.Clear();
                _trapMemoryHiddenCount = 0;
                return;
            }
            if (hidden > _trapMemoryHiddenCount) _trapRuledOut.Clear();
            if (pending != null && observation.TurnNumber == pending.TurnNumber && hidden == pending.HiddenBefore &&
                !string.Equals(positionKey, pending.PositionKeyBefore, StringComparison.Ordinal))
            {
                foreach (var cardId in pending.MatchedCardIds) _trapRuledOut.Add(cardId);
            }
            _trapMemoryHiddenCount = hidden;
        }

        private void RecordTrapTest(IBattleCommand command)
        {
            var observation = _decisionObservation;
            _decisionObservation = null;
            if (observation == null || !_activeOptions.InferHiddenTrapRisk || observation.Player.HiddenTrapCount <= 0) return;
            var candidates = _trapModel.BuildCandidates(observation, _trapRuledOut);
            if (candidates == null) return;
            var matched = new List<string>();
            if (command is AttackCommand attack)
            {
                var attacker = observation.AIBoard.GetOccupant(attack.AttackerCoord);
                var target = observation.PlayerBoard.GetOccupant(attack.TargetCoord);
                if (attacker == null || target == null) return;
                foreach (var candidate in candidates)
                    if (AiTrapRiskModel.MatchesAttack(candidate, observation, attacker, target)) matched.Add(candidate.CardId);
            }
            else if (command is PlayUnitCardCommand)
            {
                foreach (var candidate in candidates)
                    if (AiTrapRiskModel.MatchesSummon(candidate)) matched.Add(candidate.CardId);
            }
            if (matched.Count == 0) return;
            _pendingTrapTest = new PendingTrapTest
            {
                TurnNumber = observation.TurnNumber,
                HiddenBefore = observation.Player.HiddenTrapCount,
                PositionKeyBefore = AiBattleStateCopy.PositionKey(observation),
                MatchedCardIds = matched
            };
        }

        // Expected loss of the first path action that would set off each not-yet-covered candidate.
        private void ApplyTrapRisk(Node parent, Node node, AiAction action)
        {
            var candidates = _trapCandidates;
            if (candidates == null || action.Commands.Length != 1) return;
            var before = parent.States[0];
            var after = node.States[0];
            var command = action.Commands[0];
            if (command is AttackCommand attack)
            {
                var attacker = before.AIBoard.GetOccupant(attack.AttackerCoord);
                var target = before.PlayerBoard.GetOccupant(attack.TargetCoord);
                if (attacker == null || target == null) return;
                foreach (var candidate in candidates)
                {
                    if ((node.TrapCoveredMask & candidate.Bit) != 0 ||
                        !AiTrapRiskModel.MatchesAttack(candidate, before, attacker, target)) continue;
                    node.TrapCoveredMask |= candidate.Bit;
                    node.TrapRiskPenalty += candidate.Presence *
                        Math.Max(0, _trapModel.AttackLoss(candidate, before, after, attacker, target));
                }
            }
            else if (command is PlayUnitCardCommand play)
            {
                var summoned = after.AIBoard.GetOccupant(play.TargetCoord);
                if (summoned == null || summoned.Kind != OccupantKind.Unit) return;
                foreach (var candidate in candidates)
                {
                    if ((node.TrapCoveredMask & candidate.Bit) != 0 || !AiTrapRiskModel.MatchesSummon(candidate)) continue;
                    node.TrapCoveredMask |= candidate.Bit;
                    node.TrapRiskPenalty += candidate.Presence * Math.Max(0, _trapModel.SummonLoss(candidate, before, summoned));
                }
            }
        }

        private Node RerankWithOpponentBoardReply(
            Dictionary<string, Node> bestByFirstAction,
            List<string> candidateKeysInOrder,
            Node currentBest,
            int ownMasterExposureHp,
            BattleState rootObservation,
            bool ensureMasterDefenseMove,
            Stopwatch watch)
        {
            // Preserve deterministic insertion order and stable-sort so ties never scramble
            // (for example, keeping rear-row producer placement ahead of equal-score front-row swaps).
            var pool = new List<Node>(candidateKeysInOrder.Count);
            for (var i = 0; i < candidateKeysInOrder.Count; i++)
            {
                if (bestByFirstAction.TryGetValue(candidateKeysInOrder[i], out var item))
                {
                    pool.Add(item);
                }
            }

            for (var i = 1; i < pool.Count; i++)
            {
                var item = pool[i];
                var j = i - 1;
                while (j >= 0 && IsPreferred(item, pool[j]))
                {
                    pool[j + 1] = pool[j];
                    j--;
                }
                pool[j + 1] = item;
            }

            var topK = new List<Node>(_activeOptions.OpponentReplyTopK + 2);
            topK.Add(currentBest);
            var endTurnAdded = currentBest.First is EndTurnCommand;
            // Always place EndTurn right after currentBest so both are reply-evaluated on equal footing
            // while budget is fresh, preventing late-loop budget expiry from biasing toward/against EndTurn.
            if (!endTurnAdded)
            {
                for (var i = 0; i < pool.Count; i++)
                {
                    if (pool[i].First is EndTurnCommand)
                    {
                        topK.Add(pool[i]);
                        endTurnAdded = true;
                        break;
                    }
                }
            }
            var targetCount = _activeOptions.OpponentReplyTopK + (endTurnAdded && !(currentBest.First is EndTurnCommand) ? 1 : 0);
            // In a master survival emergency, evaluate the best protection move right after currentBest/EndTurn,
            // while reply budget is fresh: appended last, it was the first candidate cut when the budget ran out.
            Node? earlyEmergency = null;
            if (ensureMasterDefenseMove && _activeOptions.PrioritizeEmergencyReplyCandidate &&
                !IsEmergencyProtectionCandidate(currentBest, rootObservation) &&
                !(topK.Count > 1 && IsEmergencyProtectionCandidate(topK[1], rootObservation)))
            {
                for (var i = 0; i < pool.Count; i++)
                {
                    if (ReferenceEquals(pool[i], currentBest) || !IsEmergencyProtectionCandidate(pool[i], rootObservation)) continue;
                    earlyEmergency = pool[i];
                    topK.Add(earlyEmergency);
                    targetCount++;
                    break;
                }
            }
            for (var i = 0; i < pool.Count && topK.Count < targetCount; i++)
            {
                if (ReferenceEquals(pool[i], currentBest) || ReferenceEquals(pool[i], earlyEmergency) ||
                    pool[i].First is EndTurnCommand) continue;
                topK.Add(pool[i]);
            }
            if (ensureMasterDefenseMove && !_activeOptions.PrioritizeEmergencyReplyCandidate)
            {
                var hasEmergencyMoveInTopK = false;
                for (var i = 0; i < topK.Count; i++)
                {
                    if (topK[i].First is MoveOccupantCommand move &&
                        AiMovementPolicy.IsEmergencyMasterProtectionMove(rootObservation, move))
                    {
                        hasEmergencyMoveInTopK = true;
                        break;
                    }
                }
                if (!hasEmergencyMoveInTopK)
                {
                    for (var i = 0; i < pool.Count; i++)
                    {
                        if (pool[i].First is MoveOccupantCommand move &&
                            AiMovementPolicy.IsEmergencyMasterProtectionMove(rootObservation, move))
                        {
                            topK.Add(pool[i]);
                            break;
                        }
                    }
                }
            }

            // Only apply 2-Ply reply adjustment if opponent actually has visible attackers or end-turn threats.
            var simCount = LastSimulationCount;
            Node? bestAfterReply = null;
            for (var i = 0; i < topK.Count; i++)
            {
                var candidate = topK[i];
                var adjusted = candidate.Score;
                if (!candidate.States[0].IsEnded && candidate.ProjectedState != null && !candidate.ProjectedState.IsEnded)
                {
                    var preReplyScore = _evaluator.EvaluateForPlanning(candidate.ProjectedState, ownMasterExposureHp);
                    if (!_opponentReplyEvaluator.TryEvaluate(
                        candidate.ProjectedState,
                        ownMasterExposureHp,
                        watch,
                        _activeOptions.MaxSimulations,
                        _activeOptions.MaxMilliseconds,
                        ref simCount,
                        out var postReplyScore,
                        out var opponentFoundBoardLethal,
                        out var postReplyState))
                    {
                        // Budget expired before this candidate's opponent reply completed.
                        // Stop reranking so an unevaluated candidate (0 opponent penalty) can never
                        // jump ahead of candidates that paid the full opponent-reply penalty.
                        LastReplyCandidatesSkipped = topK.Count - i;
                        break;
                    }

                    if (opponentFoundBoardLethal)
                    {
                        adjusted -= OpponentBoardLethalPenalty;
                    }
                    else
                    {
                        if (_activeModel != null && _activeOptions.NeuralReplyValueWeight > 0.0 && postReplyState != null)
                        {
                            var replyWeight = _activeOptions.NeuralReplyValueWeight *
                                (_activeOptions.UseDynamicPhaseNeuralBlend ? ComputePhaseNeuralScale(postReplyState, ownMasterExposureHp) : 1.0);
                            adjusted += replyWeight * EvaluateNeuralValue(postReplyState);
                        }
                        if (_activeOptions.OpponentReplyWeight > 0.0)
                        {
                            var rawDelta = postReplyScore - preReplyScore;
                            var threshold = _activeOptions.OpponentReplyBlunderThreshold;
                            if (rawDelta < -threshold)
                            {
                                adjusted += _activeOptions.OpponentReplyWeight * (rawDelta + threshold);
                            }
                        }
                    }
                }

                candidate.Score = adjusted;
                if (bestAfterReply == null || IsPreferred(candidate, bestAfterReply))
                {
                    bestAfterReply = candidate;
                }
            }

            LastSimulationCount = simCount;
            return bestAfterReply ?? currentBest;
        }

        private static bool MovedOutOfHazardToCoordInSearchPath(Node parent, TileCoord currentCoord)
        {
            if (parent.Path == null || parent.Path.Count == 0) return false;
            var state = parent.States[0];
            for (var i = parent.Path.Count - 1; i >= 0; i--)
            {
                if (parent.Path[i] is MoveOccupantCommand prevMove &&
                    prevMove.To.Equals(currentCoord) &&
                    !AiMovementPolicy.IsAiTileHazard(state, prevMove.To) &&
                    AiMovementPolicy.IsAiTileHazard(state, prevMove.From))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool WasSummonedInSearchPath(Node parent, TileCoord coord)
        {
            if (parent.Path == null) return false;
            for (var i = 0; i < parent.Path.Count; i++)
            {
                if (parent.Path[i] is PlayUnitCardCommand play && play.TargetCoord.Equals(coord))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsEmergencyProtectionCandidate(Node node, BattleState rootObservation) =>
            node.First is MoveOccupantCommand move && AiMovementPolicy.IsEmergencyMasterProtectionMove(rootObservation, move);

        // True when the move puts the AI master on the front row: the master moves itself forward,
        // or a front-row occupant swaps into the master's tile.
        private static bool MovesMasterToFrontRow(BattleState state, MoveOccupantCommand move)
        {
            var masterPosition = state.AI.Master.Position;
            if (move.From.Equals(masterPosition)) return move.To.Row == 0;
            return move.To.Equals(masterPosition) && move.From.Row == 0;
        }

        private static bool MovedToCoordInSearchPath(Node parent, TileCoord coord)
        {
            if (parent.Path == null) return false;
            for (var i = 0; i < parent.Path.Count; i++)
            {
                if (parent.Path[i] is MoveOccupantCommand prevMove && prevMove.To.Equals(coord))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasMeaningfulOpponentBoardThreat(BattleState state)
        {
            if (state.AI.Master.CurrentHp <= 45) return true;
            foreach (var occ in state.PlayerBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                if (occ.Attack > 0 && !occ.CannotAttack) return true;
                if (!occ.EffectsSuppressed && (occ.CardId == "RedDragon" || occ.CardId == "BlueDragon")) return true;
            }
            return false;
        }

        private void ResolveActiveModel(AiSearchOptions opts)
        {
            var wantsNeural = opts.NeuralValueWeight > 0.0 || opts.NeuralReplyValueWeight > 0.0 || opts.UseNeuralPolicyOrdering;
            if (!wantsNeural)
            {
                _activeModel = null;
                return;
            }
            var model = opts.NeuralModel ?? AiNeuralValueModel.TryGetDefault();
            if (model != null &&
                (model.InputSize > AiStateFeatureExtractor.FeatureCount ||
                 model.ActionInputSize > AiStateFeatureExtractor.ActionFeatureCount))
            {
                model = null;
            }
            _activeModel = model;
            if (model != null)
            {
                if (_h1Scratch.Length < model.Hidden1Size) _h1Scratch = new float[model.Hidden1Size];
                if (_h2Scratch.Length < model.Hidden2Size) _h2Scratch = new float[model.Hidden2Size];
                if (_pScratch.Length < model.PolicyHiddenSize) _pScratch = new float[model.PolicyHiddenSize];
            }
        }

        private double EvaluateNeuralValue(BattleState state)
        {
            var model = _activeModel;
            if (model == null) return 0.0;
            AiStateFeatureExtractor.Extract(state, _provider, _targeting, _featureScratch);
            return model.EvaluateValue(_featureScratch, _h1Scratch, _h2Scratch);
        }

        internal static double ComputePhaseNeuralScale(BattleState state, int ownMasterExposureHp)
        {
            // Uses frozen ownMasterExposureHp (never live AI.Master.CurrentHp) so master HP band tests stay invariant.
            var minHp = Math.Min(Math.Max(0, ownMasterExposureHp), Math.Max(0, state.Player.Master.CurrentHp));
            if (minHp < 90 || state.TurnNumber >= 18) return 0.80;
            if (state.TurnNumber <= 4 && minHp > 260) return 0.85;
            return 1.05;
        }

        private void OrderActionsWithPolicyPrior(BattleState state, List<AiAction> actions, AiNeuralValueModel model)
        {
            // Light stable nudge inside same broad action tier so Policy head prioritizes winningest
            // lines early in the search budget without overriding lethal/tactical/protection priorities.
            var count = actions.Count;
            var scores = new double[count];
            for (var i = 0; i < count; i++)
            {
                var action = actions[i];
                if (action.Commands.Length == 0 || action.Commands[0] is EndTurnCommand)
                {
                    scores[i] = action.Priority;
                    continue;
                }
                AiStateFeatureExtractor.ExtractActionFeatures(state, action.Commands[0], _provider, _actionFeatureScratch);
                var prior = model.EvaluateActionPrior(_actionFeatureScratch, _pScratch);
                scores[i] = action.Priority + prior * 4.5;
            }

            // Stable insertion sort preserving original order on ties.
            for (var i = 1; i < count; i++)
            {
                var act = actions[i];
                var sc = scores[i];
                var j = i - 1;
                while (j >= 0 && sc > scores[j] + 0.001)
                {
                    actions[j + 1] = actions[j];
                    scores[j + 1] = scores[j];
                    j--;
                }
                actions[j + 1] = act;
                scores[j + 1] = sc;
            }
        }

        private Node SelectWithExploration(
            Dictionary<string, Node> bestByFirstAction,
            List<string> candidateKeysInOrder,
            Node currentBest)
        {
            // Turn-based temperature schedule for Self-Play only (disabled when ExplorationNoise == 0):
            // high diversity in opening turns (1-4), balanced midgame (5-10), sharp endgame closing (11+).
            var turnScale = _turn <= 4 ? 1.40 : _turn <= 10 ? 1.00 : 0.45;
            var temp = _activeOptions.ExplorationNoise * turnScale;
            var rng = _explorationRandom!;
            var eligible = new List<Node>(4);
            for (var i = 0; i < candidateKeysInOrder.Count; i++)
            {
                if (!bestByFirstAction.TryGetValue(candidateKeysInOrder[i], out var node)) continue;
                if (node.Score >= currentBest.Score - temp * 2.5 && node.Score > -100000.0)
                {
                    eligible.Add(node);
                }
            }
            if (eligible.Count <= 1) return currentBest;

            eligible.Sort((a, b) => b.Score.CompareTo(a.Score));
            var cap = Math.Min(3, eligible.Count);
            var weights = new double[cap];
            double sum = 0;
            for (var i = 0; i < cap; i++)
            {
                var w = Math.Exp((eligible[i].Score - eligible[0].Score) / Math.Max(1.0, temp));
                weights[i] = w;
                sum += w;
            }
            var pick = rng.NextDouble() * sum;
            double acc = 0;
            for (var i = 0; i < cap; i++)
            {
                acc += weights[i];
                if (pick <= acc) return eligible[i];
            }
            return currentBest;
        }

        private static bool IsImmediateAiWin(Node node)
        {
            return node.States.Length > 0 &&
                   node.States[0].IsEnded &&
                   node.States[0].Result.HasWinner &&
                   node.States[0].Result.Winner == PlayerId.AI;
        }

        private static void RecordTopCandidate(
            Dictionary<string, Node> map,
            List<string> keysInOrder,
            Node candidate)
        {
            var key = BuildFirstCommandKey(candidate.First);
            if (!map.TryGetValue(key, out var existing))
            {
                map[key] = candidate;
                keysInOrder.Add(key);
            }
            else if (IsPreferred(candidate, existing))
            {
                map[key] = candidate;
            }
        }

        private static string BuildFirstCommandKey(IBattleCommand? cmd)
        {
            if (cmd == null) return "none";
            return cmd switch
            {
                EndTurnCommand => "end",
                AttackCommand a => $"atk:{a.AttackerCoord.Column},{a.AttackerCoord.Row}->{a.TargetCoord.Column},{a.TargetCoord.Row}",
                MoveOccupantCommand m => $"mov:{m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}",
                PlayUnitCardCommand u => u.HasDeployTarget
                    ? $"unit:{u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}->{u.DeployTargetOwnerId}:{u.DeployTargetCoord.Column},{u.DeployTargetCoord.Row}"
                    : $"unit:{u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
                PlayBuildingCardCommand b => b.HasDeployTarget
                    ? $"bld:{b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row}->{b.DeployTargetOwnerId}:{b.DeployTargetCoord.Column},{b.DeployTargetCoord.Row}"
                    : $"bld:{b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row}",
                CastDamageSpellCommand d => $"dmg:{d.CardId}->{d.TargetOwnerId}:{d.TargetCoord.Column},{d.TargetCoord.Row}",
                CastWeaponSpellCommand w => w.HasDeployTarget
                    ? $"wpn:{w.CardId}->{w.TargetOwnerId}:{w.TargetCoord.Column},{w.TargetCoord.Row}|dep:{w.DeployTargetOwnerId}:{w.DeployTargetCoord.Column},{w.DeployTargetCoord.Row}"
                    : $"wpn:{w.CardId}->{w.TargetOwnerId}:{w.TargetCoord.Column},{w.TargetCoord.Row}",
                CastScriptedSpellCommand s => s.HasTarget
                    ? $"scr:{s.CardId}->{s.TargetOwnerId}:{s.TargetCoord.Column},{s.TargetCoord.Row}"
                    : $"scr:{s.CardId}",
                InstallTrapCommand t => $"trap:{t.CardId}",
                CastPersistentResourceSpellCommand r => $"res:{r.CardId}",
                ActivateEffectCommand act => act.HasTarget
                    ? $"act:{act.SourceCoord.Column},{act.SourceCoord.Row}->{act.TargetCoord.Column},{act.TargetCoord.Row}"
                    : $"act:{act.SourceCoord.Column},{act.SourceCoord.Row}",
                _ => cmd.GetType().Name
            };
        }

        public List<IBattleCommand> GenerateCandidateFirstCommands(BattleState battleState)
        {
            if (battleState == null || battleState.IsEnded || battleState.ActivePlayerId != PlayerId.AI || battleState.Phase != PhaseType.Main)
                return new List<IBattleCommand>();
            var obs = AiBattleStateCopy.Create(battleState, hidePrivateZones: true);
            var generated = _generator.Generate(obs);
            var result = new List<IBattleCommand>(generated.Count);
            for (var i = 0; i < generated.Count; i++)
            {
                if (generated[i].Commands.Length > 0 && !(generated[i].Commands[0] is EndTurnCommand))
                    result.Add(generated[i].Commands[0]);
            }
            return result;
        }

        private void ClearCachedPlan()
        {
            _cachedPlan.Clear();
            _cachedPlanTurn = -1;
        }

        private void CacheCommandSequence(BattleState rootObservation, int turnNumber, List<IBattleCommand> sequence)
        {
            ClearCachedPlan();
            if (sequence == null || sequence.Count <= 1) return;

            var simState = rootObservation;
            for (var i = 0; i < sequence.Count - 1; i++)
            {
                var next = _simulation.Apply(simState, new AiAction(0, sequence[i]), 0);
                if (next == null || next.IsEnded || next.ActivePlayerId != PlayerId.AI || next.Phase != PhaseType.Main)
                {
                    break;
                }

                // Never cache a future hand-card or active-effect command whose runtime GUID did not exist in the root state
                // (e.g., temporary Replicate copies, newly drawn cards, or newly summoned PowerPlant/GigaFactory/R-320 get fresh live GUIDs).
                var nextCmd = sequence[i + 1];
                if (nextCmd is IHandCardCommand nextHand &&
                    !string.IsNullOrEmpty(nextHand.HandCardRuntimeId) &&
                    !rootObservation.AI.Hand.Contains(nextHand.CardId, nextHand.HandCardRuntimeId))
                {
                    break;
                }
                if (nextCmd is ActivateEffectCommand nextAct && !string.IsNullOrEmpty(nextAct.OccupantRuntimeId))
                {
                    var existedInRoot = false;
                    foreach (var rootOcc in rootObservation.AIBoard.EnumerateOccupants())
                    {
                        if (rootOcc != null && string.Equals(rootOcc.RuntimeId, nextAct.OccupantRuntimeId, StringComparison.Ordinal))
                        {
                            existedInRoot = true;
                            break;
                        }
                    }
                    if (!existedInRoot) break;
                }

                _cachedPlan.Enqueue(new CachedPlanStep(AiBattleStateCopy.PositionKey(next), nextCmd));
                simState = next;
            }

            if (_cachedPlan.Count > 0)
            {
                _cachedPlanTurn = turnNumber;
            }
        }

        // User policy (2026-10-26): before ending the turn, a movable non-master AI unit inside a
        // tile hazard moves to a safe empty tile. Shared simulation must confirm a real survival gain,
        // so invincible/sealed or unaffected units are not moved for nothing. Each escape removes one
        // unit from the hazard, so this bounded check runs even after the search budget is spent.
        private IBattleCommand? RequiredHazardEscape(Node root, Stopwatch watch)
        {
            var moves = AiMovementPolicy.RequiredHazardEscapes(root.States[0]);
            if (moves.Count == 0) return null;
            Node? best = null;
            _ignoreBudget = true;
            try
            {
                foreach (var move in moves)
                {
                    var node = Expand(root, new AiAction(96, move), watch);
                    if (node != null && (best == null || IsPreferred(node, best))) best = node;
                }
            }
            finally { _ignoreBudget = false; }
            return best?.First;
        }

        private bool _ignoreBudget;

        private Node? Expand(Node parent, AiAction action, Stopwatch watch)
        {
            var simLimit = _searchSimLimit;
            var timeLimit = _searchTimeLimit;

            // Prevent search-tree exploit:
            // 1) walking an occupant back into an active tile hazard after escaping a hazard earlier this turn;
            // 2) summoning a unit onto an empty tile and immediately moving that same unit to another empty tile;
            // 3) summoning a unit into a different column and moving a rear unit behind it when its own front was empty.
            if (action.Commands.Length == 1 &&
                action.Commands[0] is MoveOccupantCommand sameTurnMove)
            {
                // 4) stepping the master back to the front row (directly or through a swap) after it retreated
                //    earlier on the same path: that leaf would represent the retreat's first action with the
                //    exposure the retreat removed.
                if (_activeOptions.BlockMasterReexposure && parent.MasterRetreatedFromFront &&
                    MovesMasterToFrontRow(parent.States[0], sameTurnMove))
                {
                    return null;
                }
                if (AiMovementPolicy.IsAiTileHazard(parent.States[0], sameTurnMove.To) &&
                    MovedOutOfHazardToCoordInSearchPath(parent, sameTurnMove.From))
                {
                    return null;
                }
                if (parent.States[0].AIBoard.GetOccupant(sameTurnMove.To) == null)
                {
                    if (WasSummonedInSearchPath(parent, sameTurnMove.From) ||
                        MovedToCoordInSearchPath(parent, sameTurnMove.From))
                    {
                        return null;
                    }
                    if (sameTurnMove.From.Row == 1 && sameTurnMove.To.Row == 1 &&
                        WasSummonedInSearchPath(parent, new TileCoord(sameTurnMove.To.Column, 0)))
                    {
                        var ownFront = new TileCoord(sameTurnMove.From.Column, 0);
                        if (parent.States[0].AIBoard.GetOccupant(ownFront) == null &&
                            !AiMovementPolicy.IsAiTileHazard(parent.States[0], ownFront))
                        {
                            return null;
                        }
                    }
                }
            }

            var isRandomAction = _simulation.RequiresRandomSampling(parent.States[0], action);
            var singleSample = _activeOptions.UseSingleSampleForDeterministic &&
                               !isRandomAction &&
                               ReferenceEquals(parent.States[0], parent.States[1]);

            var node = new Node
            {
                First = parent.First ?? action.Commands[0],
                Last = action.Commands[action.Commands.Length - 1],
                LastParentState = parent.States[0],
                States = new BattleState[2],
                Depth = parent.Depth + action.Commands.Length,
                Cost = parent.Cost + action.Commands.Length * 0.25,
                Focus = parent.Focus,
                ProtectionFocus = parent.ProtectionFocus,
                MasterExposureHp = parent.MasterExposureHp,
                IsDeterministicPath = parent.IsDeterministicPath && !isRandomAction,
                MasterRetreatedFromFront = parent.MasterRetreatedFromFront,
                TrapCoveredMask = parent.TrapCoveredMask,
                TrapRiskPenalty = parent.TrapRiskPenalty
            };

            if (_activeOptions.EnableTurnPlanCache || parent.Depth == 0 || parent.Path != null)
            {
                var path = new List<IBattleCommand>((parent.Path?.Count ?? 0) + action.Commands.Length);
                if (parent.Path != null) path.AddRange(parent.Path);
                for (var c = 0; c < action.Commands.Length; c++) path.Add(action.Commands[c]);
                node.Path = path;
            }

            if (parent.First == null && action.Commands[0] is MoveOccupantCommand firstMove)
                node.ProtectionFocus = _protectionPolicy.CreateFocus(parent.States[0], firstMove);
            var protectionFocusIsValid = node.ProtectionFocus != null;
            var firstFocus = parent.First == null ? CreateAttackFocus(parent.States[0], action.Commands[0]) : null;
            var focusIsValid = firstFocus != null;
            double total = 0, worst = double.MaxValue;
            var sampleCount = singleSample ? 1 : 2;
            for (var sample = 0; sample < sampleCount; sample++)
            {
                double movementScore = 0;
                var escapeOnly = false;
                if (action.Commands[0] is MoveOccupantCommand move)
                {
                    movementScore = AiMovementPolicy.ScoreUsingCardCosts(parent.States[sample], move, _protectionPolicy);
                    escapeOnly = movementScore <= 0;
                    if (escapeOnly && !AiMovementPolicy.IsHazardEscapeCandidate(parent.States[sample], move)) return null;
                }
                if (!HasBudget(watch, simLimit, timeLimit)) return null;
                LastSimulationCount++;
                var after = _simulation.Apply(parent.States[sample], action, sample);
                if (after == null) return null;
                node.States[sample] = after;
                node.ActionPreferenceScores[sample] = parent.ActionPreferenceScores[sample] +
                    _evaluator.EvaluateProducerAttack(parent.States[sample], after, action.Commands[0]);
                node.EnemyMasterHpScores[sample] = parent.EnemyMasterHpScores[sample] +
                    _evaluator.EvaluateEnemyMasterHpChange(parent.States[sample].Player.Master.CurrentHp, after.Player.Master.CurrentHp);
                node.OwnMasterHpScores[sample] = parent.OwnMasterHpScores[sample] +
                    _evaluator.EvaluateOwnMasterHpChange(parent.States[sample].AI.Master.CurrentHp, after.AI.Master.CurrentHp);
                if (firstFocus != null)
                {
                    var targetAfter = after.PlayerBoard.GetOccupant(firstFocus.Target);
                    focusIsValid &= targetAfter == null ||
                        (targetAfter.RuntimeId == firstFocus.TargetRuntimeId && targetAfter.CurrentHp < firstFocus.Hp);
                }
                var projected = after;
                if (!after.IsEnded && after.ActivePlayerId == PlayerId.AI)
                {
                    if (!HasBudget(watch, simLimit, timeLimit)) return null;
                    LastSimulationCount++;
                    projected = _simulation.Apply(after, new AiAction(-1, new EndTurnCommand()), sample);
                    if (projected == null) return null;
                }
                if (sample == 0)
                {
                    node.ProjectedState = projected;
                }
                if (escapeOnly && action.Commands[0] is MoveOccupantCommand escape)
                {
                    if (!HasBudget(watch, simLimit, timeLimit)) return null;
                    LastSimulationCount++;
                    var staying = _simulation.Apply(parent.States[sample], new AiAction(-1, new EndTurnCommand()), sample);
                    if (staying == null || !AiMovementPolicy.ImprovesEscapeSurvival(
                        parent.States[sample], escape, staying, projected)) return null;
                }
                BattleState? survivalForecast = null;
                if (_simulation.HasOpponentTurnEndDamageRisk(projected))
                {
                    if (!HasBudget(watch, simLimit, timeLimit)) return null;
                    LastSimulationCount++;
                    survivalForecast = _simulation.ProjectOpponentTurnEnd(projected, sample);
                }
                // Compare every candidate at the same horizons. EndTurn already contains the
                // transition; its immediate term must use the state before that command.
                var immediate = action.Commands[0] is EndTurnCommand ? parent.States[sample] : after;
                var score = after.IsEnded ? _evaluator.Evaluate(after) :
                    projected.IsEnded ? _evaluator.Evaluate(projected) * 0.9 :
                    survivalForecast == null
                        ? _evaluator.EvaluateBeforeTurnStartForPlanning(immediate, projected, node.MasterExposureHp) * 0.25 +
                          _evaluator.EvaluateForPlanning(projected, node.MasterExposureHp) * 0.75
                        // Remove doomed future material from both terms, without treating a hypothetical
                        // opponent pass (or its terminal result) as a guaranteed attack or victory.
                        : _evaluator.EvaluateWithSurvivalForecastForPlanning(immediate, projected,
                            survivalForecast.AIBoard, node.MasterExposureHp) * 0.25 +
                          _evaluator.EvaluateWithSurvivalForecastForPlanning(projected, projected,
                            survivalForecast.AIBoard, node.MasterExposureHp) * 0.75;
                if (!after.IsEnded && !projected.IsEnded)
                {
                    if (action.Commands[0] is MoveOccupantCommand protectionMove)
                    {
                        movementScore = survivalForecast == null
                            ? AiMovementPolicy.ScoreForPlanningBeforeTurnStart(parent.States[sample], protectionMove, projected, _protectionPolicy)
                            : AiMovementPolicy.ScoreForPlanningWithSurvivalForecast(parent.States[sample], protectionMove,
                                projected, survivalForecast.AIBoard, _protectionPolicy);
                        // Escape has no flat bonus: keep movement/cover costs and compare resolved board value.
                        // Known-producer cover is already in state value; retain its -4 move cost.
                        if (!escapeOnly &&
                            (_protectionPolicy.CreateFocus(parent.States[sample], protectionMove) == null ||
                             AiMovementPolicy.IsEmergencyMasterProtectionMove(parent.States[sample], protectionMove)))
                            movementScore = Math.Max(0, movementScore);
                    }
                    // Only actual path changes are carried to children. A projected end turn
                    // must not be credited repeatedly at every search depth.
                    var immediateMasterScore = action.Commands[0] is EndTurnCommand
                        ? parent.EnemyMasterHpScores[sample] : node.EnemyMasterHpScores[sample];
                    var projectedMasterScore = node.EnemyMasterHpScores[sample] +
                        _evaluator.EvaluateEnemyMasterHpChange(after.Player.Master.CurrentHp, projected.Player.Master.CurrentHp);
                    var immediateOwnMasterScore = action.Commands[0] is EndTurnCommand
                        ? parent.OwnMasterHpScores[sample] : node.OwnMasterHpScores[sample];
                    var projectedOwnMasterScore = node.OwnMasterHpScores[sample] +
                        _evaluator.EvaluateOwnMasterHpChange(after.AI.Master.CurrentHp, projected.AI.Master.CurrentHp);
                    score += (immediateMasterScore + immediateOwnMasterScore) * 0.25 +
                        (projectedMasterScore + projectedOwnMasterScore) * 0.75;
                    score += movementScore + node.ActionPreferenceScores[sample];
                    if (_activeModel != null && _activeOptions.NeuralValueWeight > 0.0)
                    {
                        var evalState = survivalForecast ?? projected;
                        var neuralWeight = _activeOptions.NeuralValueWeight *
                            (_activeOptions.UseDynamicPhaseNeuralBlend ? ComputePhaseNeuralScale(evalState, node.MasterExposureHp) : 1.0);
                        score += neuralWeight * EvaluateNeuralValue(evalState);
                    }
                }
                if (node.ProtectionFocus != null)
                    protectionFocusIsValid &= AiProducerProtectionPolicy.IsValidFocus(node.ProtectionFocus,
                        projected.AIBoard, survivalForecast?.AIBoard);
                if (after.IsEnded || projected.IsEnded)
                {
                    protectionFocusIsValid = false;
                    focusIsValid = false;
                    node.Focus = null;
                }
                total += score;
                worst = Math.Min(worst, score);
            }

            if (!node.MasterRetreatedFromFront && action.Commands[0] is MoveOccupantCommand &&
                parent.States[0].AI.Master.Position.Row == 0 && node.States[0].AI.Master.Position.Row == 1)
            {
                node.MasterRetreatedFromFront = true;
            }

            if (singleSample)
            {
                node.States[1] = node.States[0];
                node.ActionPreferenceScores[1] = node.ActionPreferenceScores[0];
                node.EnemyMasterHpScores[1] = node.EnemyMasterHpScores[0];
                node.OwnMasterHpScores[1] = node.OwnMasterHpScores[0];
                total *= 2.0;
            }

            if (parent.First == null) node.Focus = focusIsValid ? firstFocus : null;
            if (!protectionFocusIsValid) node.ProtectionFocus = null;
            ApplyTrapRisk(parent, node, action);
            // Do not choose an optimistic random outcome and present it as a guaranteed kill.
            node.Score = total * 0.375 + worst * 0.25 - node.Cost - node.TrapRiskPenalty;
            return node;
        }

        private static bool IsPreferred(Node candidate, Node incumbent)
        {
            if (candidate.Score > incumbent.Score + ScoreTieEpsilon) return true;
            if (Math.Abs(candidate.Score - incumbent.Score) > ScoreTieEpsilon) return false;
            var protection = candidate.ProtectionFocus;
            var priorProtection = incumbent.ProtectionFocus;
            if (protection != null && priorProtection != null)
            {
                if (protection.Cost != priorProtection.Cost) return protection.Cost > priorProtection.Cost;
                if (protection.GuardHp != priorProtection.GuardHp) return protection.GuardHp > priorProtection.GuardHp;
            }
            var focus = candidate.Focus;
            var previous = incumbent.Focus;
            return focus != null && previous != null && focus.Attacker.Equals(previous.Attacker) &&
                focus.EquivalenceKey == previous.EquivalenceKey && focus.Hp < previous.Hp;
        }

        private static AttackFocus? CreateAttackFocus(BattleState before, IBattleCommand command)
        {
            if (command is not AttackCommand attack) return null;
            var attacker = before.AIBoard.GetOccupant(attack.AttackerCoord);
            var target = before.PlayerBoard.GetOccupant(attack.TargetCoord);
            if (attacker == null || attacker.IsUnderHuanShu || target == null ||
                target.Kind != OccupantKind.Unit || !target.IsAlive) return null;

            var key = new StringBuilder(AiBattleStateCopy.FocusTargetKey(target));
            for (var index = 0; index < before.PersistentEffects.Count; index++)
            {
                var effect = before.PersistentEffects[index];
                if (effect.IsExpired) continue;
                // Delayed destruction is not interchangeable with an unmarked target.
                if (effect.TargetRuntimeId == target.RuntimeId) return null;
                if (effect.EffectDamage <= 0) continue;
                var affectedOwner = effect.TargetsOwnerBoard ? effect.OwnerId : before.GetOpponent(effect.OwnerId).Id;
                if (affectedOwner != target.OwnerId ||
                    (effect.TargetRow >= 0 && effect.TargetRow != target.Position.Row)) continue;
                if (effect.TargetStartColumn >= 0)
                {
                    var matchesArea = string.Equals(effect.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal)
                        ? WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, target.Position.Column)
                        : BiochemicalBombRules.ContainsColumn(effect.TargetStartColumn, target.Position.Column);
                    if (!matchesArea) continue;
                }
                key.Append("|area:").Append(index);
            }
            return new AttackFocus
            {
                Attacker = attack.AttackerCoord, Target = attack.TargetCoord,
                TargetRuntimeId = target.RuntimeId, Hp = target.CurrentHp, EquivalenceKey = key.ToString()
            };
        }

        private sealed class AttackFocus
        {
            public TileCoord Attacker;
            public TileCoord Target;
            public string TargetRuntimeId = string.Empty;
            public string EquivalenceKey = string.Empty;
            public int Hp;
        }

        private sealed class CachedPlanStep
        {
            public readonly string ExpectedPositionKey;
            public readonly IBattleCommand Command;

            public CachedPlanStep(string expectedPositionKey, IBattleCommand command)
            {
                ExpectedPositionKey = expectedPositionKey;
                Command = command;
            }
        }

        private bool HasBudget(Stopwatch watch, int simLimit, double timeLimit) =>
            _ignoreBudget || (LastSimulationCount < simLimit && watch.Elapsed.TotalMilliseconds < timeLimit);

        private List<Node> DiverseBeam(List<Node> sorted, int depth, BattleState rootObservation)
        {
            var result = new List<Node>();
            var groups = new HashSet<string>();
            var enemyMasterPos = rootObservation.Player.Master.Position;
            foreach (var node in sorted)
            {
                var firstGroup = CommandGroupKey(node.First, rootObservation, enemyMasterPos);
                // The last command is classified on the board it was issued on, not the root board
                // (its target may have died or moved earlier on the path).
                var lastState = _activeOptions.ClassifyDeepBeamByParentState && node.LastParentState != null
                    ? node.LastParentState
                    : rootObservation;
                var group = depth <= 1
                    ? firstGroup
                    : firstGroup + ">" + CommandGroupKey(node.Last, lastState, lastState.Player.Master.Position);
                if (groups.Add(group)) result.Add(node);
                if (result.Count >= _activeOptions.BeamWidth) return result;
            }
            foreach (var node in sorted)
            {
                if (!result.Contains(node)) result.Add(node);
                if (result.Count >= _activeOptions.BeamWidth) break;
            }
            return result;
        }

        private static string CommandGroupKey(IBattleCommand? cmd, BattleState rootObservation, TileCoord enemyMasterPos)
        {
            if (cmd == null) return "none";
            if (cmd is IHandCardCommand hand) return "card:" + hand.CardId;
            if (cmd is AttackCommand atk)
            {
                var target = rootObservation.PlayerBoard.GetOccupant(atk.TargetCoord);
                if (target != null && (target.CanTriggerEndure ||
                    (target.CardId == PhoenixRules.CardId && !target.ReviveUsed && !target.EffectsSuppressed)))
                {
                    return "Attack:Endure";
                }
                return "AttackCommand";
            }
            if (cmd is MoveOccupantCommand move && AiMovementPolicy.IsEmergencyMasterProtectionMove(rootObservation, move))
                return "Move:MasterSave";
            return cmd.GetType().Name;
        }

        private sealed class Node
        {
            public BattleState[] States = Array.Empty<BattleState>();
            public BattleState? ProjectedState;
            public double[] ActionPreferenceScores = new double[2];
            public double[] EnemyMasterHpScores = new double[2];
            public double[] OwnMasterHpScores = new double[2];
            public int MasterExposureHp;
            public IBattleCommand? First;
            public IBattleCommand? Last;
            // State the last command was issued on (sample 0), for classifying it by the board it acted on.
            public BattleState? LastParentState;
            public List<IBattleCommand>? Path;
            public bool IsDeterministicPath = true;
            public int Depth;
            public double Cost;
            public double Score;
            public AttackFocus? Focus;
            public AiProducerProtectionFocus? ProtectionFocus;
            // Set once the master stepped from the front row to the rear row earlier on this search path.
            public bool MasterRetreatedFromFront;
            // Hidden-trap candidates already exposed by an earlier action on this path, and their summed expected loss.
            public int TrapCoveredMask;
            public double TrapRiskPenalty;
        }
    }
}
