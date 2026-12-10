#nullable enable
using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    // Immutable card metadata for this planner, never battle truth or a global lookup.
    internal sealed class AiProducerProtectionPolicy
    {
        private readonly Dictionary<string, long> _costs = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<long, int> _ranks = new Dictionary<long, int>();
        private readonly Dictionary<string, CardDefinition> _definitions = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);

        /// <summary>CC-20261210-07: let moves that take a unit out of an enemy Piercing kill become search candidates.</summary>
        internal bool PiercingAwareness { get; set; }

        /// <summary>
        /// CC-20261210-08: rank producers by what losing them costs instead of printed cost: per-turn output first, then
        /// Gold or a civilization resource the AI hand needs, then lower HP, printed cost only as the last tie-break; a
        /// destruction-effect producer (Nuclear Power Plant blast) drops in priority when its blast would hurt the
        /// opponent more than the AI, and rises otherwise.
        /// Also lets a guard move from a lesser producer to a greater one.
        /// </summary>
        internal bool PrioritizeByOutput { get; set; }

        internal AiProducerProtectionPolicy(ICardDefinitionProvider provider)
        {
            var costs = new SortedSet<long>();
            foreach (var card in provider.GetAll())
            {
                if (card != null) _definitions[card.CardId] = card;
                if (card == null || (card.CardType != CardType.Unit && card.CardType != CardType.Building)) continue;
                var cost = card.Cost;
                if (cost == null || cost.Mana < 0 || cost.Qi < 0 || cost.Power < 0 || cost.Gold < 0) continue;
                var total = (long)cost.Mana + cost.Qi + cost.Power + cost.Gold;
                _costs[card.CardId] = total;
                costs.Add(total);
            }
            var rank = 0;
            foreach (var cost in costs) _ranks[cost] = rank++;
        }

        internal bool TryGetProducerCost(OccupantState? target, out long cost)
        {
            cost = 0;
            return target != null && target.IsAlive && !target.IsSealbound &&
                AiPositionEvaluator.IsResourceProducer(target) && _costs.TryGetValue(target.CardId, out cost);
        }

        internal double ProtectionValue(OccupantState? target, BattleState? state = null)
        {
            if (!TryGetProducerCost(target, out var cost)) return AiMovementPolicy.ProtectionValue(target);
            return PrioritizeByOutput && state != null ? 60 + 8 * ProducerPriority(target!, state) : 60 + 10 * _ranks[cost];
        }

        internal double CoverValue(OccupantState target, OccupantState guard, BattleState? state = null)
        {
            var value = ProtectionValue(target, state);
            if (!TryGetProducerCost(target, out var cost)) return value;
            var rank = PrioritizeByOutput && state != null ? (int)Math.Round(ProducerPriority(target, state)) : _ranks[cost];
            // Less than one cost step: HP quality cannot reverse printed-cost priority.
            // Multiplying increasing cost and current-HP factors pairs stronger tanks with dearer producers.
            return value + 8.0 * (rank + 1) / (rank + 2) * TankHp(guard) / (TankHp(guard) + 30.0);
        }

        // Ordering key for focus/move ordering: priority (scaled) under the output ranking, printed cost otherwise.
        private long PriorityKey(OccupantState target, long cost, BattleState state) =>
            PrioritizeByOutput ? (long)Math.Round(ProducerPriority(target, state) * 100) : cost;

        /// <summary>Protection priority of an AI producer (higher = guard it first). See <see cref="PrioritizeByOutput"/>.</summary>
        internal double ProducerPriority(OccupantState producer, BattleState state)
        {
            var gain = producer.TurnStartResourceGain;
            // 1. Per-turn output in the evaluator's resource weights (Gold covers any shortfall, so it weighs most).
            var priority = gain == null ? 0.0 : gain.Gold * 4.0 + gain.Mana * 3.0 + gain.Qi * 3.0 + gain.Power * 2.0;
            priority += Math.Max(0, producer.EffectiveSpellPower) * 0.1;
            // 2. Gold, or a civilization resource a card in hand still needs.
            if (gain != null)
            {
                if (gain.Gold > 0) priority += 1.5;
                else if (HandNeeds(state, gain)) priority += 1.5;
            }
            // 3. Fragile producers a little first (up to +1.5 below 30 HP).
            priority += (30 - Math.Min(30, Math.Max(0, producer.CurrentHp))) * 0.05;
            // 4. Last tie-break, printed cost (the 2026-10-01 rule), too small to reverse any step above (max +0.4).
            if (_costs.TryGetValue(producer.CardId, out var printedCost)) priority += 0.04 * Math.Min(10, printedCost);
            // A destruction effect makes its loss situational.
            if (OccupantDestructionService.HasActiveDestructionEffect(producer))
                priority -= BlastNetForAi(state, producer) / 10.0;
            return Math.Max(0, priority);
        }

        private bool HandNeeds(BattleState state, ResourceSet gain)
        {
            foreach (var card in state.AI.Hand.Cards)
            {
                if (card == null || !_definitions.TryGetValue(card.CardId, out var definition) || definition.Cost == null) continue;
                var cost = definition.Cost;
                if ((gain.Mana > 0 && cost.Mana > 0) || (gain.Qi > 0 && cost.Qi > 0) || (gain.Power > 0 && cost.Power > 0)) return true;
            }
            return false;
        }

        // Positive when the blast of this producer's destruction hurts the opponent's board more than the AI's.
        internal static double BlastNetForAi(BattleState state, OccupantState producer)
        {
            var amount = LegacyRules.GetAmount(producer.CardId);
            if (amount <= 0) return 0;
            return BoardBlastLoss(state.PlayerBoard, amount, null) - BoardBlastLoss(state.AIBoard, amount, producer);
        }

        private static double BoardBlastLoss(BoardState board, int amount, OccupantState? exclude)
        {
            double loss = 0;
            foreach (var occupant in board.EnumerateOccupants())
            {
                if (occupant == null || ReferenceEquals(occupant, exclude) || !occupant.IsAlive || occupant.IsInvincible || occupant.IsSealbound) continue;
                var damage = DamageResolutionRules.ResolveIncomingDamage(occupant, amount, DamageType.Physical);
                if (damage <= 0) continue;
                if (occupant is MasterState) loss += damage * 0.8;
                else if (damage >= occupant.CurrentHp && !occupant.CanTriggerEndure) loss += AiPositionEvaluator.QuickOccupantValue(occupant);
                else loss += damage * 0.55;
            }
            return loss;
        }

        internal static int TankHp(OccupantState guard) =>
            guard.Kind == OccupantKind.Unit && guard.AttackType == AttackType.Melee && guard.CanMove &&
            !guard.CannotMoveDueToState && !guard.DoesNotBlockFrontRow && guard.IsAlive &&
            AiMovementPolicy.ProtectionValue(guard) == 0 ? Math.Max(0, guard.CurrentHp) : 0;

        internal AiProducerProtectionFocus? CreateFocus(BattleState state, MoveOccupantCommand move)
        {
            var board = state.AIBoard;
            var moving = board.GetOccupant(move.From);
            var swapped = board.GetOccupant(move.To);
            if (moving == null) return null;
            AiProducerProtectionFocus? best = null;
            foreach (var target in board.EnumerateOccupants())
            {
                if (!TryGetProducerCost(target, out var cost) || Cover(board, target.Position) != null) continue;
                var position = ReferenceEquals(target, moving) ? move.To :
                    ReferenceEquals(target, swapped) ? move.From : target.Position;
                if (position.Row != 1) continue;
                var coord = new TileCoord(position.Column, 0);
                var guard = coord == move.From ? swapped : coord == move.To ? moving : board.GetOccupant(coord);
                if (guard == null || !guard.IsAlive || guard.DoesNotBlockFrontRow ||
                    AiMovementPolicy.ProtectionValue(guard) > 0) continue;
                var hp = TankHp(guard);
                var key = PriorityKey(target, cost, state);
                if (best == null || key > best.Cost || (key == best.Cost && hp > best.GuardHp))
                    best = new AiProducerProtectionFocus(key, hp, target.RuntimeId, guard.RuntimeId, position);
            }
            return best;
        }

        // Keep all non-protection slots and priority groups fixed. Equal pairs keep coordinate insertion order.
        internal void OrderProtectionMoves(BattleState state, List<AiAction> actions)
        {
            for (var start = 0; start < actions.Count;)
            {
                var end = start + 1;
                while (end < actions.Count && actions[end].Priority == actions[start].Priority) end++;
                var slots = new List<int>();
                var moves = new List<ProtectionMoveOrder>();
                for (var index = start; index < end; index++)
                {
                    if (actions[index].Commands[0] is not MoveOccupantCommand move) continue;
                    var focus = CreateFocus(state, move);
                    if (focus == null) continue;
                    slots.Add(index);
                    moves.Add(new ProtectionMoveOrder(index, actions[index], focus));
                }
                moves.Sort((a, b) => a.Focus.Cost != b.Focus.Cost ? b.Focus.Cost.CompareTo(a.Focus.Cost) :
                    a.Focus.GuardHp != b.Focus.GuardHp ? b.Focus.GuardHp.CompareTo(a.Focus.GuardHp) :
                    a.Index.CompareTo(b.Index));
                for (var index = 0; index < slots.Count; index++) actions[slots[index]] = moves[index].Action;
                start = end;
            }
        }

        private sealed class ProtectionMoveOrder
        {
            internal readonly int Index;
            internal readonly AiAction Action;
            internal readonly AiProducerProtectionFocus Focus;
            internal ProtectionMoveOrder(int index, AiAction action, AiProducerProtectionFocus focus)
            { Index = index; Action = action; Focus = focus; }
        }

        internal static bool IsValidFocus(AiProducerProtectionFocus focus, BoardState near, BoardState? future)
        {
            var target = near.GetOccupant(focus.Position);
            var guard = Cover(near, focus.Position);
            if (target == null || !target.IsAlive || target.IsSealbound || !AiPositionEvaluator.IsResourceProducer(target) ||
                target.RuntimeId != focus.TargetId || guard == null || guard.RuntimeId != focus.GuardId) return false;
            if (future == null) return true;
            var futureTarget = future.GetOccupant(focus.Position);
            // Existing policy credits a guard during enemy main even if a later end effect destroys it.
            return futureTarget != null && futureTarget.IsAlive && futureTarget.RuntimeId == focus.TargetId;
        }

        private static OccupantState? Cover(BoardState board, TileCoord position)
        {
            if (position.Row != 1) return null;
            var guard = board.GetOccupant(new TileCoord(position.Column, 0));
            return guard != null && guard.IsAlive && !guard.DoesNotBlockFrontRow ? guard : null;
        }
    }

    internal sealed class AiProducerProtectionFocus
    {
        internal readonly long Cost;
        internal readonly int GuardHp;
        internal readonly string TargetId, GuardId;
        internal readonly TileCoord Position;
        internal AiProducerProtectionFocus(long cost, int guardHp, string targetId, string guardId, TileCoord position)
        { Cost = cost; GuardHp = guardHp; TargetId = targetId; GuardId = guardId; Position = position; }
    }
}
