#nullable enable
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Services
{
    internal static class AiMovementPolicy
    {
        internal const int WoundedHpPercent = 30;
        private const double MoveCost = 4;
        private const double MovedCoverPenalty = 25;

        internal static bool IsWounded(OccupantState unit) =>
            unit.Kind != OccupantKind.Building && unit.IsAlive && !unit.IsSealbound &&
            unit.CurrentHp < unit.MaxHp &&
            (long)unit.CurrentHp * 100 <= (long)unit.MaxHp * WoundedHpPercent;

        internal static double ProtectionValue(OccupantState? unit)
        {
            if (unit == null || !unit.IsAlive || unit.IsSealbound) return 0;
            if (AiPositionEvaluator.IsResourceProducer(unit))
                return unit.Kind == OccupantKind.Building ? 60 : 50;
            if (AiPositionEvaluator.IsRangedThreat(unit)) return 30;
            return IsWounded(unit) ? 20 : 0;
        }

        // Geometry only admits a candidate. Shared turn resolution must confirm a real survival gain.
        internal static bool IsHazardEscapeCandidate(BattleState state, MoveOccupantCommand move)
        {
            var unit = state.AIBoard.GetOccupant(move.From);
            if (unit == null || !unit.IsAlive || !unit.CanMove || unit.CannotMoveDueToState ||
                move.From == move.To || state.AIBoard.GetOccupant(move.To) != null) return false;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect.IsExpired) continue;
                if (effect.EffectId == BiochemicalBombRules.EffectId && effect.OwnerId == PlayerId.Player &&
                    (effect.TargetStartColumn == BiochemicalBombRules.LeftAreaStartColumn ||
                     effect.TargetStartColumn == BiochemicalBombRules.RightAreaStartColumn) &&
                    BiochemicalBombRules.ContainsColumn(effect.TargetStartColumn, move.From.Column) &&
                    !BiochemicalBombRules.ContainsColumn(effect.TargetStartColumn, move.To.Column)) return true;
                if (effect.EffectId == "firewall" &&
                    (effect.TargetsOwnerBoard ? effect.OwnerId == PlayerId.AI : effect.OwnerId == PlayerId.Player) &&
                    move.From.Row == effect.TargetRow && move.To.Row != effect.TargetRow) return true;
                if (effect.EffectId == WhitePhosphorusGrenadeRules.EffectId && effect.RemainingTriggers > 0 &&
                    (effect.TargetsOwnerBoard ? effect.OwnerId == PlayerId.AI : effect.OwnerId == PlayerId.Player) &&
                    WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, move.From.Column) &&
                    !WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, move.To.Column)) return true;
            }
            return false;
        }

        internal static bool ImprovesEscapeSurvival(BattleState before, MoveOccupantCommand move,
            BattleState staying, BattleState escaping)
        {
            var unit = before.AIBoard.GetOccupant(move.From);
            var survivor = escaping.AIBoard.GetOccupant(move.To);
            if (unit == null || survivor == null || survivor.RuntimeId != unit.RuntimeId || !survivor.IsAlive)
                return false;
            var original = staying.AIBoard.GetOccupant(move.From);
            return original == null || original.RuntimeId != unit.RuntimeId ||
                !original.IsAlive || survivor.CurrentHp > original.CurrentHp;
        }

        // An active tile hazard that resolves against the AI board at the next turn start.
        // Geometry only: actual damage, defenses and survival remain shared turn resolution.
        internal static bool IsAiTileHazard(BattleState state, TileCoord coord)
        {
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.RemainingTriggers <= 0) continue;
                if (effect.EffectId == BiochemicalBombRules.EffectId && effect.OwnerId == PlayerId.Player &&
                    (effect.TargetStartColumn == BiochemicalBombRules.LeftAreaStartColumn ||
                     effect.TargetStartColumn == BiochemicalBombRules.RightAreaStartColumn) &&
                    BiochemicalBombRules.ContainsColumn(effect.TargetStartColumn, coord.Column)) return true;
                if (effect.EffectId == "firewall" &&
                    (effect.TargetsOwnerBoard ? effect.OwnerId == PlayerId.AI : effect.OwnerId == PlayerId.Player) &&
                    coord.Row == effect.TargetRow) return true;
                if (effect.EffectId == WhitePhosphorusGrenadeRules.EffectId &&
                    (effect.TargetsOwnerBoard ? effect.OwnerId == PlayerId.AI : effect.OwnerId == PlayerId.Player) &&
                    WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, coord.Column)) return true;
            }
            return false;
        }

        internal static bool HasSafeEmptyTile(BattleState state)
        {
            for (var row = 0; row < BoardState.RowCount; row++)
                for (var column = 0; column < BoardState.ColumnCount; column++)
                {
                    var coord = new TileCoord(column, row);
                    if (state.AIBoard.GetOccupant(coord) == null && !IsAiTileHazard(state, coord)) return true;
                }
            return false;
        }

        // User policy (2026-10-26): while a safe empty tile exists, a movable non-master AI unit
        // must not end the turn inside a tile hazard. The planner still verifies a real survival gain.
        internal static List<MoveOccupantCommand> RequiredHazardEscapes(BattleState state)
        {
            var moves = new List<MoveOccupantCommand>();
            if (!HasSafeEmptyTile(state)) return moves;
            var safe = new List<TileCoord>();
            for (var row = 0; row < BoardState.RowCount; row++)
                for (var column = 0; column < BoardState.ColumnCount; column++)
                {
                    var coord = new TileCoord(column, row);
                    if (state.AIBoard.GetOccupant(coord) == null && !IsAiTileHazard(state, coord)) safe.Add(coord);
                }
            for (var row = 0; row < BoardState.RowCount; row++)
                for (var column = 0; column < BoardState.ColumnCount; column++)
                {
                    var from = new TileCoord(column, row);
                    var unit = state.AIBoard.GetOccupant(from);
                    if (unit == null || unit.Kind == OccupantKind.Master || !unit.IsAlive || !unit.CanMove ||
                        unit.CannotMoveDueToState || !IsAiTileHazard(state, from)) continue;
                    foreach (var to in safe) moves.Add(new MoveOccupantCommand(from, to));
                }
            return moves;
        }

        internal static double Score(BattleState state, MoveOccupantCommand move) =>
            ScoreCore(state, move, null);

        // Only reward cover that survives shared turn resolution.
        internal static double ScoreBeforeTurnStart(BattleState state, MoveOccupantCommand move, BattleState projected) =>
            ScoreCore(state, move, projected.AIBoard);

        // The guard still protects during the opponent's main phase, even if its end-turn aura
        // later removes that guard. Only the protected non-Master's survival limits this bonus.
        internal static double ScoreWithSurvivalForecast(BattleState before, MoveOccupantCommand move,
            BattleState near, BoardState futureAiBoard) =>
            ScoreCore(before, move, near.AIBoard, futureAiBoard);

        // Distinct names preserve legacy reflection callers and unknown-card exact scores.
        internal static double ScoreUsingCardCosts(BattleState state, MoveOccupantCommand move,
            AiProducerProtectionPolicy policy) => ScoreCore(state, move, null, null, policy);

        internal static double ScoreForPlanningBeforeTurnStart(BattleState state, MoveOccupantCommand move,
            BattleState projected, AiProducerProtectionPolicy policy) =>
            ScoreCore(state, move, projected.AIBoard, null, policy, true);

        internal static double ScoreForPlanningWithSurvivalForecast(BattleState state, MoveOccupantCommand move,
            BattleState near, BoardState futureAiBoard, AiProducerProtectionPolicy policy) =>
            ScoreCore(state, move, near.AIBoard, futureAiBoard, policy, true);

        private static double ScoreCore(BattleState state, MoveOccupantCommand move,
            BoardState? projectedBoard, BoardState? futureTargetBoard = null,
            AiProducerProtectionPolicy? policy = null, bool knownProducerCreditInState = false)
        {
            var board = state.AIBoard;
            var moving = board.GetOccupant(move.From);
            var swapped = board.GetOccupant(move.To);
            if (moving == null || move.From == move.To) return -MoveCost;
            double score = -MoveCost;
            var movedExistingCover = false;
            double producerCoverDelta = 0;
            foreach (var target in board.EnumerateOccupants())
            {
                var value = policy == null ? ProtectionValue(target) : policy.ProtectionValue(target, state);
                if (value <= 0) continue;
                var knownProducer = policy != null && policy.TryGetProducerCost(target, out _);
                var beforeCover = Cover(board, target.Position);
                var afterPosition = ReferenceEquals(target, moving) ? move.To :
                    ReferenceEquals(target, swapped) ? move.From : target.Position;
                var afterFront = afterPosition.Row == 1
                    ? At(new TileCoord(afterPosition.Column, 0)) : null;
                var afterCover = Blocks(afterFront) ? afterFront : null;
                // Reward new cover only, never exchanging one safe slot for another.
                if (beforeCover == null && afterCover != null && ProtectionValue(afterCover) == 0)
                {
                    var coverValue = policy == null ? value : policy.CoverValue(target, afterCover, state);
                    var gain = projectedBoard == null ? coverValue :
                        SurvivingProtectionValue(target, afterPosition, afterCover, projectedBoard, coverValue,
                            futureTargetBoard, policy, state);
                    if (knownProducer) producerCoverDelta += gain;
                    // The evaluator carries known-producer cover as a state value exactly once.
                    // Keep legacy bonuses for all other roles and missing metadata.
                    if (!knownProducerCreditInState || policy == null || !policy.TryGetProducerCost(target, out _))
                        score += gain;
                }
                if (beforeCover != null && afterCover == null)
                {
                    if (knownProducer && policy!.PrioritizeByOutput)
                    {
                        // Output ranking: lose exactly the value the new cover gains elsewhere is weighed against; the
                        // evaluator carries producer cover as state value during planning, so only gate candidates here.
                        producerCoverDelta -= value;
                        if (!knownProducerCreditInState) score -= value;
                    }
                    else score -= value * 2;
                    movedExistingCover = true;
                }
                // Count both occupants of a swap: moving the rear card can pull its guard out too.
                if (beforeCover != null &&
                    (ReferenceEquals(beforeCover, moving) || ReferenceEquals(beforeCover, swapped)))
                {
                    score -= MovedCoverPenalty;
                    movedExistingCover = true;
                }
            }
            if (HasActivePowerSatellite(board))
            {
                var exemptionDelta = PowerSatelliteExemptionDelta(board, moving, move.To) +
                    PowerSatelliteExemptionDelta(board, swapped, move.From);
                // Known upkeep exemption is already carried in AiPositionEvaluator state value during planning.
                // Apply full delta for candidate gating, and only negative penalties during planning.
                if (!knownProducerCreditInState || exemptionDelta < 0)
                    score += exemptionDelta;
            }
            var blueDragonDelta = BlueDragonAimDelta(state, moving, swapped, move);
            if (blueDragonDelta != 0 && (!knownProducerCreditInState || blueDragonDelta < 0))
                score += blueDragonDelta;
            var r320Delta = R320AlignmentDelta(state, board, moving, swapped, move);
            if (r320Delta != 0 && (!knownProducerCreditInState || r320Delta < 0))
                score += r320Delta;
            // The evaluator carries Piercing exposure as state value during planning; here it only gates candidates.
            if (!knownProducerCreditInState && policy != null && policy.PiercingAwareness)
                score += PiercingEscapeDelta(state, board, moving, swapped, move);
            var isEmergencyMasterSave = IsEmergencyMasterProtectionMove(state, move);
            if (!knownProducerCreditInState)
                score += MasterFrontBlockDelta(state, board, moving, swapped, move);
            if (isEmergencyMasterSave)
            {
                // When AI Master faces fatal/critical (<80 HP) ground-melee damage, never let legacy
                // rear-cover penalties block generating or exploring the life-saving retreat/block move.
                // Real cover trade-offs remain evaluated in AiPositionEvaluator + 2-Ply opponent reply.
                return !knownProducerCreditInState ? System.Math.Max(score, 20.0) : System.Math.Max(0.0, score);
            }
            // Expensive new production cannot justify stealing an established protector.
            // A genuine hazard escape can still be simulated with these retained penalties.
            // Under the output ranking a guard may move from a lesser producer to a greater one.
            var upgradesProducerCover = policy != null && policy.PrioritizeByOutput && producerCoverDelta > 0;
            return policy != null && movedExistingCover && !upgradesProducerCover ? System.Math.Min(0, score) : score;

            OccupantState? At(TileCoord coord) => coord == move.From ? swapped :
                coord == move.To ? moving : board.GetOccupant(coord);
        }

        internal static bool GainsTacticalPositioning(BattleState state, MoveOccupantCommand move)
        {
            if (GainsPowerSatelliteExemption(state, move)) return true;
            var board = state.AIBoard;
            var moving = board.GetOccupant(move.From);
            if (moving == null || move.From == move.To) return false;
            var swapped = board.GetOccupant(move.To);
            return BlueDragonAimDelta(state, moving, swapped, move) > 0 ||
                R320AlignmentDelta(state, board, moving, swapped, move) > 0 ||
                MasterFrontBlockDelta(state, board, moving, swapped, move) > 0;
        }

        internal static bool GainsPowerSatelliteExemption(BattleState state, MoveOccupantCommand move)
        {
            var board = state.AIBoard;
            if (!HasActivePowerSatellite(board)) return false;
            var moving = board.GetOccupant(move.From);
            if (moving == null || move.From == move.To) return false;
            var swapped = board.GetOccupant(move.To);
            return PowerSatelliteExemptionDelta(board, moving, move.To) +
                PowerSatelliteExemptionDelta(board, swapped, move.From) > 0;
        }

        private static double BlueDragonAimDelta(BattleState state, OccupantState moving, OccupantState? swapped, MoveOccupantCommand move)
        {
            double delta = 0;
            if (IsActiveBlueDragon(moving) && !IsAiTileHazard(state, move.To))
                delta += BlueDragonColumnScore(state, move.To.Column) - BlueDragonColumnScore(state, move.From.Column);
            if (swapped != null && IsActiveBlueDragon(swapped) && !IsAiTileHazard(state, move.From))
                delta += BlueDragonColumnScore(state, move.From.Column) - BlueDragonColumnScore(state, move.To.Column);
            return delta >= 6.0 || delta <= -6.0 ? delta : 0;
        }

        private static bool IsActiveBlueDragon(OccupantState unit) =>
            unit.IsAlive && !unit.IsSealbound && !unit.EffectsSuppressed && unit.CardId == "BlueDragon";

        private static double BlueDragonColumnScore(BattleState state, int aiColumn)
        {
            var oppCol = BoardState.ColumnCount - 1 - aiColumn;
            double total = 0;
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var enemy = state.PlayerBoard.GetOccupant(new TileCoord(oppCol, row));
                if (enemy == null || !enemy.IsAlive) continue;
                if (AiPositionEvaluator.IsTileUnderActiveHazard(state, PlayerId.Player, enemy.Position))
                    total += 18.0;
                if (enemy is MasterState)
                {
                    if (enemy.Attack >= 15) total += 6.0;
                    else total += 2.0;
                }
                else if (enemy.Attack > 0)
                {
                    var threat = 6.0 + System.Math.Min(12.0, enemy.Attack * System.Math.Max(1, enemy.EffectiveHitsPerAttack) * 0.2);
                    total += enemy.IsFrozen ? threat * 0.45 : threat;
                }
                else if (AiPositionEvaluator.IsResourceProducer(enemy))
                {
                    total += 5.0;
                }
            }
            return total;
        }

        private static double R320AlignmentDelta(BattleState state, BoardState board, OccupantState moving, OccupantState? swapped, MoveOccupantCommand move)
        {
            // Fast path: skip if AI has no active R-320 on board.
            var hasActiveR320 = false;
            foreach (var occ in board.EnumerateOccupants())
            {
                if (R320Rules.IsR320(occ) && occ.IsAlive && !occ.IsSealbound && !occ.CannotActivate)
                {
                    hasActiveR320 = true;
                    break;
                }
            }
            if (!hasActiveR320) return 0;
            if (IsAiTileHazard(state, move.To) || (swapped != null && IsAiTileHazard(state, move.From))) return 0;

            double before = 0, after = 0;
            foreach (var occ in board.EnumerateOccupants())
            {
                if (!R320Rules.IsR320(occ) || !occ.IsAlive || occ.IsSealbound || occ.CannotActivate) continue;
                var canUseNow = occ.LastActiveEffectTurnNumber != state.TurnNumber;
                before += ScoreR320Partner(board.GetOccupant(R320Rules.GetOppositeRowCoord(occ.Position)), canUseNow);

                var afterPos = ReferenceEquals(occ, moving) ? move.To : ReferenceEquals(occ, swapped) ? move.From : occ.Position;
                var oppCoord = R320Rules.GetOppositeRowCoord(afterPos);
                var afterPartner = oppCoord == move.From ? swapped : oppCoord == move.To ? moving : board.GetOccupant(oppCoord);
                after += ScoreR320Partner(afterPartner, canUseNow);
            }
            var delta = after - before;
            return delta >= 8.0 ? delta : delta <= -10.0 ? delta : 0;
        }

        private static double ScoreR320Partner(OccupantState? partner, bool canUseThisTurn)
        {
            if (partner == null || !R320Rules.IsEligibleRepairTarget(partner)) return 0;
            if (partner.CurrentHp < partner.MaxHp)
                return canUseThisTurn ? 22.0 : 12.0;
            return partner.MaxHp >= 25 ? 10.0 : 0;
        }

        internal static double PiercingEscapeDelta(BattleState state, BoardState board, OccupantState moving,
            OccupantState? swapped, MoveOccupantCommand move)
        {
            var anyPiercer = false;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy != null && enemy.HasActivePiercing && AiPositionEvaluator.EnemyCanAttackNextTurn(state, enemy))
                {
                    anyPiercer = true;
                    break;
                }
            }
            if (!anyPiercer) return 0;
            OccupantState? After(TileCoord coord) =>
                coord == move.From ? swapped : coord == move.To ? moving : board.GetOccupant(coord);
            var delta = PiercedDoomValue(state, board.GetOccupant) - PiercedDoomValue(state, After);
            return delta > 0 ? System.Math.Min(30, delta * 0.5) : delta < 0 ? System.Math.Max(-30, delta * 0.5) : 0;
        }

        // Value of non-master AI occupants an enemy Piercing attack would kill through the other row of their column.
        private static double PiercedDoomValue(BattleState state, System.Func<TileCoord, OccupantState?> at)
        {
            double total = 0;
            for (var column = 0; column < BoardState.ColumnCount; column++)
            {
                var frontCoord = new TileCoord(column, 0);
                var rearCoord = new TileCoord(column, 1);
                var front = at(frontCoord);
                var rear = at(rearCoord);
                if (front == null || rear == null || !front.IsAlive || !rear.IsAlive) continue;
                total += DoomedThroughPiercing(state, at, front, frontCoord, rear) + DoomedThroughPiercing(state, at, rear, rearCoord, front);
            }
            return total;
        }

        private static double DoomedThroughPiercing(BattleState state, System.Func<TileCoord, OccupantState?> at,
            OccupantState attacked, TileCoord attackedCoord, OccupantState pierced)
        {
            if (pierced is MasterState || pierced.IsSealbound || pierced.IsInvincible || pierced.CanTriggerEndure ||
                attacked.IsHiding || attacked.IsSealbound) return 0;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !AttackService.CanPierceFromTargetRow(enemy, attackedCoord.Row) ||
                    !AiPositionEvaluator.EnemyCanAttackNextTurn(state, enemy)) continue;
                var reaches = enemy.AttackType == AttackType.Ranged || enemy.HasActiveFlying || attackedCoord.Row == 0;
                if (!reaches)
                {
                    var guard = at(new TileCoord(attackedCoord.Column, 0));
                    reaches = guard == null || !guard.IsAlive || guard.DoesNotBlockFrontRow;
                }
                if (!reaches) continue;
                var raw = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, enemy.Attack, enemy.DamageType);
                var damage = DamageResolutionRules.ResolveIncomingDamage(pierced, raw, enemy.DamageType,
                    DamageResolutionRules.ShouldHalveForFlying(enemy, pierced), false) *
                    System.Math.Max(1, enemy.EffectiveHitsPerAttack) * System.Math.Min(2, System.Math.Max(1, enemy.EffectiveMaxAttacksPerTurn));
                if (damage >= pierced.CurrentHp) return AiPositionEvaluator.QuickOccupantValue(pierced);
            }
            return 0;
        }

        internal static int ComputeExposedGroundMeleeMasterThreat(BattleState state)
        {
            var master = state.AI.Master;
            if (!master.IsAlive) return 0;
            var board = state.AIBoard;
            if (master.Position.Row == 1 && Blocks(board.GetOccupant(new TileCoord(master.Position.Column, 0))))
                return 0;
            var total = 0;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !enemy.IsAlive || enemy.CannotAttack || enemy.AttackType != AttackType.Melee ||
                    enemy.HasActiveFlying || enemy.HasActivePiercing || enemy.IsUnderHuanShu || enemy.Attack <= 0)
                    continue;
                var raw = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, enemy.Attack, enemy.DamageType);
                var perHit = DamageResolutionRules.ResolveIncomingDamage(
                    master, raw, enemy.DamageType, false, enemy.IsHiding);
                if (perHit <= 0) continue;
                total += perHit * System.Math.Max(1, enemy.EffectiveHitsPerAttack) *
                    System.Math.Min(2, enemy.EffectiveMaxAttacksPerTurn);
            }
            return total;
        }

        internal static bool IsMasterSurvivalEmergency(BattleState state)
        {
            var threat = ComputeExposedGroundMeleeMasterThreat(state);
            return threat >= 20 && state.AI.Master.CurrentHp - threat < 80;
        }

        internal static bool IsEmergencyMasterProtectionMove(BattleState state, MoveOccupantCommand move)
        {
            if (!IsMasterSurvivalEmergency(state)) return false;
            var board = state.AIBoard;
            var moving = board.GetOccupant(move.From);
            if (moving == null || !moving.IsAlive || !moving.CanMove || moving.CannotMoveDueToState || move.From == move.To)
                return false;
            var swapped = board.GetOccupant(move.To);
            if (swapped != null && (!swapped.IsAlive || !swapped.CanMove || swapped.CannotMoveDueToState))
                return false;
            var master = state.AI.Master;
            var afterMasterPos = ReferenceEquals(moving, master) ? move.To
                : ReferenceEquals(swapped, master) ? move.From : master.Position;
            if (afterMasterPos.Row != 1 || IsAiTileHazard(state, afterMasterPos)) return false;
            var frontCoord = new TileCoord(afterMasterPos.Column, 0);
            var afterFront = frontCoord == move.From ? swapped : frontCoord == move.To ? moving : board.GetOccupant(frontCoord);
            return Blocks(afterFront);
        }

        private static double MasterFrontBlockDelta(BattleState state, BoardState board, OccupantState moving, OccupantState? swapped, MoveOccupantCommand move)
        {
            var master = state.AI.Master;
            if (!master.IsAlive) return 0;

            // Only propose master-blocking or master-retreat moves when an enemy ground-melee attacker threatens >= 20 damage.
            var hasHeavyGroundMeleeThreat = false;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !enemy.IsAlive || enemy.CannotAttack || enemy.AttackType != AttackType.Melee ||
                    enemy.HasActiveFlying || enemy.HasActivePiercing)
                    continue;
                if (enemy.Attack * System.Math.Max(1, enemy.EffectiveHitsPerAttack) >= 20)
                {
                    hasHeavyGroundMeleeThreat = true;
                    break;
                }
            }
            if (!hasHeavyGroundMeleeThreat) return 0;

            // Case 1: Master is in back row; slide a healthy non-producer unit directly in front of Master.
            if (master.Position.Row == 1)
            {
                if (swapped != null || moving.Kind != OccupantKind.Unit || !Blocks(moving) ||
                    ProtectionValue(moving) > 0 || moving.CurrentHp < 20)
                    return 0;
                var frontCoord = new TileCoord(master.Position.Column, 0);
                if (move.To != frontCoord || IsAiTileHazard(state, frontCoord)) return 0;
                if (Blocks(board.GetOccupant(frontCoord))) return 0;
                return 12.0;
            }

            // Case 2: Master stepped into the front row earlier and is no longer protecting a valuable rear ally.
            // Allow retreating Master into a safe back-row slot behind an existing healthy front-row blocker
            // (unit or building), or swapping front-row Master with a healthy non-producer unit directly behind it.
            if (master.Position.Row == 0)
            {
                var rearBehindMaster = board.GetOccupant(new TileCoord(master.Position.Column, 1));
                if (ProtectionValue(rearBehindMaster) > 0) return 0;

                // 2a: Master retreats to empty back-row slot (col, 1) behind a healthy front-row blocker (col, 0).
                if (ReferenceEquals(moving, master) && swapped == null && move.To.Row == 1 &&
                    !IsAiTileHazard(state, move.To))
                {
                    var guard = board.GetOccupant(new TileCoord(move.To.Column, 0));
                    if (guard != null && !ReferenceEquals(guard, master) &&
                        (guard.Kind == OccupantKind.Unit || guard.Kind == OccupantKind.Building) &&
                        Blocks(guard) && ProtectionValue(guard) == 0 && guard.CurrentHp >= 20)
                    {
                        return 14.0;
                    }
                }

                // 2b: Swap front-row Master with a healthy non-producer unit in back row (same column -> blocker steps front, Master steps back).
                if (swapped != null && move.From.Column == move.To.Column &&
                    !IsAiTileHazard(state, move.From) && !IsAiTileHazard(state, move.To))
                {
                    OccupantState? blocker = null;
                    if (ReferenceEquals(moving, master) && move.To.Row == 1) blocker = swapped;
                    else if (ReferenceEquals(swapped, master) && move.From.Row == 1) blocker = moving;
                    if (blocker != null && blocker.Kind == OccupantKind.Unit && Blocks(blocker) &&
                        ProtectionValue(blocker) == 0 && blocker.CurrentHp >= 20)
                    {
                        return 14.0;
                    }
                }
            }

            return 0;
        }

        private static bool HasActivePowerSatellite(BoardState board)
        {
            foreach (var occ in board.EnumerateOccupants())
                if (PowerSatelliteRules.IsActiveSource(occ)) return true;
            return false;
        }

        private static bool IsAdjacentToActivePowerSatellite(BoardState board, TileCoord coord, OccupantState occupant)
        {
            foreach (var candidate in board.EnumerateOccupants())
            {
                if (candidate == null || ReferenceEquals(candidate, occupant) || !PowerSatelliteRules.IsActiveSource(candidate))
                    continue;
                if (PowerSatelliteRules.AreAdjacent(candidate.Position, coord))
                    return true;
            }
            return false;
        }

        private static double PowerSatelliteExemptionDelta(BoardState board, OccupantState? occupant, TileCoord afterPos)
        {
            if (occupant == null || !occupant.IsAlive || occupant.IsSealbound)
                return 0;
            var scienceUpkeep = occupant is UnitState scienceUnit ? scienceUnit.SciencePowerUpkeep
                : occupant is BuildingState scienceBuilding ? scienceBuilding.SciencePowerUpkeep : 0;
            if (scienceUpkeep <= 0)
                return 0;
            var wasExempt = IsAdjacentToActivePowerSatellite(board, occupant.Position, occupant);
            var nowExempt = IsAdjacentToActivePowerSatellite(board, afterPos, occupant);
            if (!wasExempt && nowExempt)
                return scienceUpkeep * 14.0 + (occupant.IsDrained ? 10.0 : 0.0);
            if (wasExempt && !nowExempt)
                return -scienceUpkeep * 18.0;
            return 0;
        }

        private static double SurvivingProtectionValue(OccupantState target, TileCoord afterPosition,
            OccupantState guard, BoardState projectedBoard, double originalValue, BoardState? futureTargetBoard,
            AiProducerProtectionPolicy? policy = null, BattleState? state = null)
        {
            var projectedTarget = projectedBoard.GetOccupant(afterPosition);
            var projectedGuard = projectedBoard.GetOccupant(new TileCoord(afterPosition.Column, 0));
            if (projectedTarget == null || projectedTarget.RuntimeId != target.RuntimeId ||
                projectedGuard == null || projectedGuard.RuntimeId != guard.RuntimeId || !Blocks(projectedGuard))
                return 0;
            if (futureTargetBoard != null && target.Kind != OccupantKind.Master)
            {
                var futureTarget = futureTargetBoard.GetOccupant(afterPosition);
                if (futureTarget == null || futureTarget.RuntimeId != target.RuntimeId || !futureTarget.IsAlive)
                    return 0;
            }
            // Recheck the protected role too: a dead, sealed, or no-longer-wounded target earns no bonus.
            return System.Math.Min(originalValue, policy == null ? ProtectionValue(projectedTarget) :
                policy.CoverValue(projectedTarget, projectedGuard, state));
        }

        private static OccupantState? Cover(BoardState board, TileCoord rear)
        {
            if (rear.Row != 1) return null;
            var front = board.GetOccupant(new TileCoord(rear.Column, 0));
            return Blocks(front) ? front : null;
        }

        private static bool Blocks(OccupantState? unit) =>
            unit != null && unit.IsAlive && !unit.DoesNotBlockFrontRow;
    }
}
