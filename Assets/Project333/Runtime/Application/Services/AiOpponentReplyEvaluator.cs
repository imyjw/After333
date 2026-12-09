#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// 2-Ply Adversarial Opponent Reply Evaluator.
    /// Starting from a projected state where AI has ended its turn and Opponent is in Main phase,
    /// simulates Opponent's best greedy sequence of PUBLIC BOARD actions (visible unit attacks
    /// and public board actives, strictly never peeking at hidden hand/deck/traps), followed by
    /// Opponent's EndTurn (resolving RedDragon, BlueDragon, WhitePhosphorusGrenade, etc.).
    /// </summary>
    internal sealed class AiOpponentReplyEvaluator
    {
        private const int MaxOpponentActions = 5;
        private const int ReplyBeamWidth = 2;
        private const int MaxCandidatesPerOpponentStep = 5;

        private readonly AiActionGenerator _generator;
        private readonly AiBattleSimulation _simulation;
        private readonly AiPositionEvaluator _evaluator;

        public AiOpponentReplyEvaluator(
            AiActionGenerator generator,
            AiBattleSimulation simulation,
            AiPositionEvaluator evaluator)
        {
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        }

        public bool TryEvaluate(
            BattleState projectedPlayerMain,
            int ownMasterExposureHp,
            Stopwatch watch,
            int maxSimulations,
            double maxMilliseconds,
            ref int simulationCounter,
            out double postReplyScore,
            out bool opponentFoundBoardLethal,
            out BattleState? postReplyState)
        {
            postReplyScore = 0;
            opponentFoundBoardLethal = false;
            postReplyState = null;
            if (projectedPlayerMain == null || projectedPlayerMain.IsEnded ||
                projectedPlayerMain.ActivePlayerId != PlayerId.Player ||
                projectedPlayerMain.Phase != PhaseType.Main)
            {
                return false;
            }
            if (simulationCounter >= maxSimulations || watch.Elapsed.TotalMilliseconds >= maxMilliseconds)
            {
                return false;
            }

            var current = projectedPlayerMain;
            var baselineOwnMasterHp = projectedPlayerMain.AI.Master.CurrentHp;
            var baselineEnemyMasterHp = projectedPlayerMain.Player.Master.CurrentHp;

            // Fast dedicated opponent multi-hit board-lethal check: catches focus-fire lines
            // where opponent breaks a front-row blocker/shielder across 2+ attacks then kills AI Master.
            if (TryDetectFocusedOpponentBoardLethal(current, watch, maxSimulations, maxMilliseconds, ref simulationCounter))
            {
                opponentFoundBoardLethal = true;
                postReplyScore = -1000000;
                return true;
            }

            var currentScore = ScoreForAi(current, baselineOwnMasterHp, baselineEnemyMasterHp, ownMasterExposureHp);
            var worstOverallState = current;
            var worstOverallScore = currentScore;

            // Lightweight 2-Beam opponent reply search catches 2-hit blocker breaks, Endure/Phoenix pops,
            // and BlueDragon aim repositions that 1-step greedy search misses.
            var frontier = new List<(BattleState State, double Score)> { (current, currentScore) };
            for (var step = 0; step < MaxOpponentActions && frontier.Count > 0; step++)
            {
                if (simulationCounter >= maxSimulations || watch.Elapsed.TotalMilliseconds >= maxMilliseconds)
                {
                    break;
                }

                var nextCandidates = new List<(BattleState State, double Score)>();
                var seenKeys = new HashSet<string>(StringComparer.Ordinal);

                for (var pIdx = 0; pIdx < frontier.Count; pIdx++)
                {
                    var parent = frontier[pIdx];
                    if (parent.State.IsEnded || parent.State.ActivePlayerId != PlayerId.Player ||
                        simulationCounter >= maxSimulations || watch.Elapsed.TotalMilliseconds >= maxMilliseconds)
                    {
                        continue;
                    }

                    var actions = _generator.GeneratePublicBoardActions(parent.State, PlayerId.Player);
                    if (actions.Count == 0) continue;

                    SortOpponentActions(parent.State, actions);
                    var limit = Math.Min(actions.Count, MaxCandidatesPerOpponentStep);

                    for (var i = 0; i < limit; i++)
                    {
                        if (simulationCounter >= maxSimulations || watch.Elapsed.TotalMilliseconds >= maxMilliseconds)
                        {
                            // If budget ran out before opponent's very first reply step could finish,
                            // report incomplete so callers never treat this candidate as 0-threat.
                            if (step == 0) return false;
                            break;
                        }
                        simulationCounter++;
                        var after = _simulation.ApplyForPlayer(parent.State, PlayerId.Player, actions[i], 0);
                        if (after == null) continue;

                        if (after.IsEnded && after.Result.HasWinner && after.Result.Winner == PlayerId.Player)
                        {
                            opponentFoundBoardLethal = true;
                            postReplyScore = -1000000;
                            return true;
                        }

                        var score = ScoreForAi(after, baselineOwnMasterHp, baselineEnemyMasterHp, ownMasterExposureHp);
                        // Allow BlueDragon aim moves or Endure/Phoenix setup hits that worsen AI even slightly,
                        // as well as profitable attacks that immediately reduce AI's score.
                        var isSetupHit = actions[i].Commands[0] is MoveOccupantCommand ||
                            (actions[i].Commands[0] is AttackCommand setupAtk &&
                             parent.State.AIBoard.GetOccupant(setupAtk.TargetCoord) is OccupantState setupDef &&
                             (setupDef.CanTriggerEndure || (setupDef.CardId == PhoenixRules.CardId && !setupDef.ReviveUsed) ||
                              setupDef.HasActiveShielder));
                        if (score < parent.Score - 0.5 || (isSetupHit && score <= parent.Score + 6.0 && step < MaxOpponentActions - 1))
                        {
                            var key = AiBattleStateCopy.PositionKey(after);
                            if (seenKeys.Add(key))
                            {
                                nextCandidates.Add((after, score));
                                if (score < worstOverallScore)
                                {
                                    worstOverallScore = score;
                                    worstOverallState = after;
                                }
                            }
                        }
                    }
                }

                if (nextCandidates.Count == 0) break;
                nextCandidates.Sort((a, b) => a.Score.CompareTo(b.Score));
                frontier.Clear();
                for (var i = 0; i < Math.Min(ReplyBeamWidth, nextCandidates.Count); i++)
                    frontier.Add(nextCandidates[i]);
            }

            // Measure opponent's public-board combat/active heuristic score before EndTurn so we never
            // double-count RedDragon/BlueDragon/WhitePhosphorus effects already scored by Expand.
            current = worstOverallState;
            postReplyState = current;
            postReplyScore = worstOverallScore;

            // Resolve Opponent's EndTurn both to detect combined attack + end-turn board lethal
            // (RedDragon / WhitePhosphorus / Fallout) AND to feed the true post-EndTurn state
            // (including RedDragon damage & BlueDragon freeze) into the Neural Value head.
            if (!current.IsEnded && current.ActivePlayerId == PlayerId.Player &&
                simulationCounter < maxSimulations && watch.Elapsed.TotalMilliseconds < maxMilliseconds)
            {
                simulationCounter++;
                var afterEnd = _simulation.ProjectOpponentTurnEnd(current, 0);
                if (afterEnd.IsEnded && afterEnd.Result.HasWinner && afterEnd.Result.Winner == PlayerId.Player)
                {
                    opponentFoundBoardLethal = true;
                    postReplyScore = -1000000;
                    return true;
                }
                if (!afterEnd.IsEnded)
                {
                    postReplyState = afterEnd;
                }
            }

            return true;
        }

        private bool TryDetectFocusedOpponentBoardLethal(
            BattleState initial,
            Stopwatch watch,
            int maxSimulations,
            double maxMilliseconds,
            ref int simulationCounter)
        {
            var aiMasterHp = initial.AI.Master.CurrentHp;
            if (aiMasterHp <= 0) return true;

            // Fast O(board) upper-bound gate: skip with 0 sims if opponent public board cannot possibly kill AI Master.
            var spellPower = SpellPowerRules.GetTotal(initial, PlayerId.Player);
            var upperDmg = initial.AIBoard.FalloutStacks * NuclearRules.FalloutDamage;
            foreach (var unit in initial.PlayerBoard.EnumerateOccupants())
            {
                if (unit == null || !unit.IsAlive) continue;
                if (!unit.EffectsSuppressed && unit.CardId == "RedDragon") upperDmg += 20 + spellPower;
                if (unit.CannotAttack || unit.HasSummoningSickness || unit.RemainingAttacksThisTurn <= 0 || unit.Attack <= 0) continue;
                var perHit = unit.Attack + (unit.DamageType == DamageType.Magic ? spellPower : 0);
                if (unit.IsHiding) perHit *= 2;
                upperDmg += perHit * Math.Max(1, unit.EffectiveHitsPerAttack) * Math.Max(1, unit.RemainingAttacksThisTurn);
            }
            var aiMasterCol = initial.AI.Master.Position.Column;
            foreach (var eff in initial.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.RemainingTriggers <= 0) continue;
                if (!string.Equals(eff.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal)) continue;
                var targetOwner = eff.TargetsOwnerBoard ? eff.OwnerId : initial.GetOpponent(eff.OwnerId).Id;
                if (targetOwner == PlayerId.AI && WhitePhosphorusGrenadeRules.ContainsColumn(eff.TargetStartColumn, aiMasterCol))
                    upperDmg += Math.Max(WhitePhosphorusGrenadeRules.BaseDamage, eff.EffectDamage);
            }
            if (upperDmg < aiMasterHp) return false;

            // Focused blitz: attack AI Master directly whenever legal; otherwise focus-fire AI Master's
            // front-row blocker or active Shielder using the best available attacker.
            var state = initial;
            for (var step = 0; step < MaxOpponentActions; step++)
            {
                if (state.IsEnded || state.ActivePlayerId != PlayerId.Player ||
                    simulationCounter >= maxSimulations || watch.Elapsed.TotalMilliseconds >= maxMilliseconds)
                {
                    break;
                }

                var actions = _generator.GeneratePublicBoardActions(state, PlayerId.Player);
                if (actions.Count == 0) break;

                var masterPos = state.AI.Master.Position;
                var frontMasterCoord = new Project333.Runtime.Domain.Board.TileCoord(masterPos.Column, 0);
                AiAction? bestMasterHit = null;
                double bestMasterScore = double.NegativeInfinity;
                AiAction? bestBlockerHit = null;
                double bestBlockerScore = double.NegativeInfinity;

                for (var i = 0; i < actions.Count; i++)
                {
                    var act = actions[i];
                    if (act.Commands.Length == 0 || !(act.Commands[0] is AttackCommand atk)) continue;
                    var attacker = state.PlayerBoard.GetOccupant(atk.AttackerCoord);
                    var defender = state.AIBoard.GetOccupant(atk.TargetCoord);
                    if (attacker == null || defender == null || attacker.IsUnderHuanShu) continue;
                    var rawPacket = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, attacker.Attack, attacker.DamageType);
                    var perHit = DamageResolutionRules.ResolveIncomingDamage(
                        defender,
                        rawPacket,
                        attacker.DamageType,
                        DamageResolutionRules.ShouldHalveForFlying(attacker, defender),
                        attacker.IsHiding,
                        DamageResolutionRules.GetTargetDamageMultiplier(attacker, defender));
                    var estDmg = perHit * Math.Max(1, attacker.EffectiveHitsPerAttack);
                    if (estDmg <= 0) continue;

                    if (defender is MasterState)
                    {
                        var sc = estDmg + (attacker.AttackType == AttackType.Ranged ? 5 : 0);
                        if (sc > bestMasterScore) { bestMasterScore = sc; bestMasterHit = act; }
                    }
                    else if (atk.TargetCoord.Equals(frontMasterCoord) || defender.HasActiveShielder)
                    {
                        // Prefer clearing blockers with melee/least-overkill attackers so ranged/big hits remain for Master.
                        var kills = estDmg >= defender.CurrentHp && !defender.CanTriggerEndure;
                        var overkill = Math.Max(0, estDmg - defender.CurrentHp);
                        var sc = (kills ? 1000.0 : 0.0) + estDmg * 2.0 - overkill * 0.5
                            + (attacker.AttackType == AttackType.Melee ? 20.0 : 0.0)
                            + (defender.HasActiveShielder ? 50.0 : 0.0);
                        if (sc > bestBlockerScore) { bestBlockerScore = sc; bestBlockerHit = act; }
                    }
                }

                var chosen = bestMasterHit ?? bestBlockerHit;
                if (chosen == null) break;

                simulationCounter++;
                var next = _simulation.ApplyForPlayer(state, PlayerId.Player, chosen, 0);
                if (next == null) break;
                if (next.IsEnded && next.Result.HasWinner && next.Result.Winner == PlayerId.Player) return true;
                state = next;
            }

            if (!state.IsEnded && state.ActivePlayerId == PlayerId.Player &&
                simulationCounter < maxSimulations && watch.Elapsed.TotalMilliseconds < maxMilliseconds)
            {
                simulationCounter++;
                var afterEnd = _simulation.ProjectOpponentTurnEnd(state, 0);
                if (afterEnd.IsEnded && afterEnd.Result.HasWinner && afterEnd.Result.Winner == PlayerId.Player) return true;
            }

            return false;
        }

        private double ScoreForAi(BattleState state, int baselineOwnMasterHp, int baselineEnemyMasterHp, int ownMasterExposureHp)
        {
            if (state.IsEnded)
            {
                return _evaluator.Evaluate(state);
            }

            var boardScore = _evaluator.EvaluateForPlanning(state, ownMasterExposureHp);
            var ownMasterDelta = state.AI.Master.CurrentHp < baselineOwnMasterHp
                ? EvaluatePiecewiseOwnMasterReplyLoss(baselineOwnMasterHp, state.AI.Master.CurrentHp)
                : _evaluator.EvaluateOwnMasterHpChangeUsingBand(
                    ownMasterExposureHp, baselineOwnMasterHp, state.AI.Master.CurrentHp);
            var enemyMasterDelta = _evaluator.EvaluateEnemyMasterHpChange(baselineEnemyMasterHp, state.Player.Master.CurrentHp);
            return boardScore + ownMasterDelta + enemyMasterDelta;
        }

        // Exact piecewise integration of the existing Master HP bands (0.8 / 0.84 / 1.2 / 3.0) for opponent-turn damage.
        // Identical to single-band pricing within any band, while accurately pricing band-crossing hits (e.g. 100 -> 10 HP)
        // so the 2-Ply adversary correctly recognizes near-lethal Master attacks over trading into a regular unit.
        private static double EvaluatePiecewiseOwnMasterReplyLoss(int beforeHp, int afterHp)
        {
            var cur = Math.Max(0, beforeHp);
            var after = Math.Max(0, afterHp);
            if (after >= cur) return 0;
            double loss = 0;
            if (cur > 250)
            {
                var d = cur - Math.Max(after, 250);
                if (d > 0) { loss += d * 0.8; cur -= d; }
            }
            if (cur > 150)
            {
                var d = cur - Math.Max(after, 150);
                if (d > 0) { loss += d * 0.84; cur -= d; }
            }
            if (cur > 80)
            {
                var d = cur - Math.Max(after, 80);
                if (d > 0) { loss += d * 1.2; cur -= d; }
            }
            if (cur > after)
            {
                loss += (cur - after) * 3.0;
            }
            return -loss;
        }

        private static void SortOpponentActions(BattleState state, List<AiAction> actions)
        {
            actions.Sort((a, b) => EstimateOpponentPriority(state, b).CompareTo(EstimateOpponentPriority(state, a)));
        }

        private static double EstimateOpponentPriority(BattleState state, AiAction action)
        {
            if (action.Commands.Length == 0) return 0;
            if (action.Commands[0] is MoveOccupantCommand) return 115;
            if (action.Commands[0] is AttackCommand attack)
            {
                var attacker = state.PlayerBoard.GetOccupant(attack.AttackerCoord);
                var target = state.AIBoard.GetOccupant(attack.TargetCoord);
                if (attacker == null || target == null) return 0;
                var rawPacket = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, attacker.Attack, attacker.DamageType);
                var perHit = DamageResolutionRules.ResolveIncomingDamage(
                    target,
                    rawPacket,
                    attacker.DamageType,
                    DamageResolutionRules.ShouldHalveForFlying(attacker, target),
                    attacker.IsHiding,
                    DamageResolutionRules.GetTargetDamageMultiplier(attacker, target));
                var damage = perHit * Math.Max(1, attacker.EffectiveHitsPerAttack);
                if (damage <= 0) return -10;
                if (target is MasterState)
                {
                    return damage >= target.CurrentHp ? 10000 : 120 + damage;
                }

                var kills = damage >= target.CurrentHp && !target.CanTriggerEndure && !target.IsInvincible;
                double value = target.Attack * Math.Max(1, target.EffectiveHitsPerAttack) * 1.3 + target.CurrentHp * 0.4;
                if (AiPositionEvaluator.IsResourceProducer(target) ||
                    AiPositionEvaluator.IsActivePowerSatelliteWithUpkeepAlly(state.AIBoard, target)) value += 60;
                if (target.CardId == OrcWarchiefRules.CardId || target.CardId == OrcChieftainRules.CardId ||
                    target.CardId == "RedDragon" || target.CardId == "BlueDragon" ||
                    target.CardId == "SkyBattleship" || HeroRules.IsHero(target)) value += 55;
                if (OccupantDestructionService.HasActiveDestructionEffect(target) || R320Rules.IsR320(target)) value += 35;
                // Prefer kills where opponent attacker survives cleanly using exact counter damage.
                var takesCounter = target.Attack > 0 && !target.CannotCounterattack && target.AttackType == attacker.AttackType;
                var counterPerHit = takesCounter
                    ? DamageResolutionRules.ResolveIncomingDamage(
                        attacker,
                        SpellPowerRules.ApplyCurrent(state, PlayerId.AI, target.Attack, target.DamageType),
                        target.DamageType,
                        DamageResolutionRules.ShouldHalveForFlying(target, attacker),
                        false,
                        DamageResolutionRules.GetTargetDamageMultiplier(target, attacker))
                    : 0;
                var survives = !takesCounter ||
                    counterPerHit * Math.Max(1, target.EffectiveHitsPerAttack) < attacker.CurrentHp ||
                    attacker.CanTriggerEndure;
                return (kills ? 200 : 50) + (survives ? 80 : 0) + value;
            }

            return action.Priority;
        }
    }
}
