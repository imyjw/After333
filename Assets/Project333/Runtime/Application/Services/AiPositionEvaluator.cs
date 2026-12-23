#nullable enable
using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    internal sealed class AiPositionEvaluator
    {
        private const double ProducerSurvivalValue = 50;
        private const double ProducerHpValue = 0.45;
        private const double RangedSurvivalValue = 18;
        private const double RangedHpValue = 0.30;
        private readonly TargetingService _targeting = new TargetingService();
        private readonly AiProducerProtectionPolicy? _protectionPolicy;
        private readonly bool _useEnhancedEvaluation;
        private readonly ICardDefinitionProvider? _provider;

        /// <summary>
        /// CC-20261209-06: an AI occupant that an opponent Timed Bomb destroys before the AI acts again (the bomb
        /// resolves before turn-start production) keeps no material value; only what it does before the blast
        /// (blocking during the opponent's turn, a rush attack, an on-summon effect) still counts.
        /// </summary>
        public bool DiscountTimedBombDoomedOccupants { get; set; }

        /// <summary>
        /// CC-20261209-08: a hidden Assassin / Master Assassin cannot be targeted and hides again after each kill, so while
        /// hidden it carries half of its critical strike as standing threat. Keeping it hidden (disable the counter, kill,
        /// re-hide) is then worth more than trading it into a counterattack.
        /// </summary>
        public bool ValueHiddenRehidingAssassins { get; set; }

        /// <summary>
        /// CC-20261210-06: a resource producer summoned this turn has not produced yet. If the opponent's visible attackers
        /// that can legally reach it on their next turn deal at least its HP, it keeps no material, production or cover
        /// value: placing it only pays its cost unless the threat is removed first.
        /// </summary>
        public bool DiscountExposedFreshProducers { get; set; }

        /// <summary>
        /// CC-20261210-07: a ready enemy Piercing attacker that can hit one occupant of an AI column also hits the other
        /// row of that column; charge the expected loss of that second occupant (60%; damage value for the master).
        /// </summary>
        public bool AccountForEnemyPiercing { get; set; }


        public AiPositionEvaluator() : this(null, true, null) { }
        internal AiPositionEvaluator(AiProducerProtectionPolicy? policy) : this(policy, true, null) { }
        internal AiPositionEvaluator(AiProducerProtectionPolicy? policy, bool useEnhancedEvaluation)
            : this(policy, useEnhancedEvaluation, null) { }
        internal AiPositionEvaluator(AiProducerProtectionPolicy? policy, bool useEnhancedEvaluation, ICardDefinitionProvider? provider)
        {
            _protectionPolicy = policy;
            _useEnhancedEvaluation = useEnhancedEvaluation;
            _provider = provider;
        }
        public double Evaluate(BattleState state) => EvaluateCore(state, null, null);

        // The immediate score must not reward occupants that the real turn transition removes.
        // Presence preserves Demon King revival even when its projected HP is zero.
        public double EvaluateBeforeTurnStart(BattleState state, BattleState projected) =>
            EvaluateCore(state, projected, null);

        // Only forecast continued AI board value. The opponent's unplayed turn is not a known outcome.
        public double EvaluateWithSurvivalForecast(BattleState state, BattleState projected, BoardState futureAiBoard) =>
            EvaluateCore(state, projected, futureAiBoard);

        // Freeze positioning risk at the start of a decision. Losing HP during a simulated
        // action must not add an exposure penalty on top of its explicit damage-band score.
        public double EvaluateForPlanning(BattleState state, int ownMasterExposureHp) =>
            EvaluateCore(state, null, null, ownMasterExposureHp);
        public double EvaluateBeforeTurnStartForPlanning(BattleState state, BattleState projected, int ownMasterExposureHp) =>
            EvaluateCore(state, projected, null, ownMasterExposureHp);
        public double EvaluateWithSurvivalForecastForPlanning(BattleState state, BattleState projected,
            BoardState futureAiBoard, int ownMasterExposureHp) =>
            EvaluateCore(state, projected, futureAiBoard, ownMasterExposureHp);

        public double EvaluateEnemyMasterHpChange(int beforeHp, int afterHp)
        {
            var before = Math.Max(0, beforeHp);
            var after = Math.Max(0, afterHp);
            var weight = before >= 250 ? 0.8 : before >= 150 ? 0.84 : before >= 80 ? 1.2 : 3.0;
            // Actual net HP change only: no reward for blocked damage or overkill.
            // Healing is a negative change, not a second damage reward.
            return (before - after) * weight;
        }

        // Use the same pre-action bands with the opposite sign for our own master.
        public double EvaluateOwnMasterHpChange(int beforeHp, int afterHp) =>
            -EvaluateEnemyMasterHpChange(beforeHp, afterHp);

        internal double EvaluateOwnMasterHpChangeUsingBand(int bandReferenceHp, int beforeHp, int afterHp)
        {
            var before = Math.Max(0, beforeHp);
            var after = Math.Max(0, afterHp);
            var reference = Math.Max(0, bandReferenceHp);
            var weight = reference >= 250 ? 0.8 : reference >= 150 ? 0.84 : reference >= 80 ? 1.2 : 3.0;
            return -(before - after) * weight;
        }

        // A soft reserve cost, carried along the search path rather than reset by EndTurn.
        public double EvaluateProducerAttack(BattleState before, BattleState after, IBattleCommand command)
        {
            if (command is not AttackCommand attack) return 0;
            var attacker = before.AIBoard.GetOccupant(attack.AttackerCoord);
            if (attacker == null || !IsResourceProducer(attacker)) return 0;
            var killed = false;
            var valuableKill = false;
            foreach (var enemy in before.PlayerBoard.EnumerateOccupants())
            {
                if (!enemy.IsAlive || enemy.Kind == OccupantKind.Master) continue;
                var remaining = after.PlayerBoard.GetOccupant(enemy.Position);
                // A revival seal is still enemy material, not a removed summon.
                if (remaining != null && remaining.RuntimeId == enemy.RuntimeId) continue;
                killed = true;
                valuableKill |= IsResourceProducer(enemy) ||
                    (enemy.Kind == OccupantKind.Unit && enemy.Attack >= 10 && enemy.CurrentHp <= enemy.Attack);
            }
            // Real counterattack losses and destruction chains remain in the board evaluation.
            // Only melee producers reserve attacks that remove no enemy.
            if (!killed) return attacker.AttackType == AttackType.Melee ? -120 : 0;
            return valuableKill ? -8 : -80;
        }

        private double HuanShuDisruptionValue(BattleState state, OccupantState unit, int ownMasterExposureHp)
        {
            if (!unit.IsAlive || unit.Attack <= 0) return 0;
            var attackPower = (double)unit.Attack * unit.EffectiveHitsPerAttack * Math.Min(2, unit.EffectiveMaxAttacksPerTurn);
            // Confusion disrupts attacks; it does not remove HP, production or spell power.
            var value = attackPower * 1.2;
            if (unit.IsSealbound) return value * 0.45;
            if (unit.IsDrained) return value * 0.3;
            if (unit.OwnerId != PlayerId.Player || unit.CannotAttack) return value;
            var master = state.AI.Master;
            if (!_targeting.CanTarget(state, unit.OwnerId, unit.Position, master.Position) ||
                ShielderService.ResolveForNormalAttack(state.AIBoard, master.Position, unit).IsProtected) return value;
            var raw = SpellPowerRules.ApplyCurrent(state, unit.OwnerId, unit.Attack, unit.DamageType);
            var damage = (double)DamageResolutionRules.ResolveIncomingDamage(master, raw, unit.DamageType,
                DamageResolutionRules.ShouldHalveForFlying(unit, master), unit.IsHiding) *
                unit.EffectiveHitsPerAttack * Math.Min(2, unit.EffectiveMaxAttacksPerTurn);
            if (damage <= 0 || ownMasterExposureHp > damage * 2) return value;
            var candidates = 0;
            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
                foreach (var target in state.GetBoard(owner).EnumerateOccupants())
                    if (target.RuntimeId != unit.RuntimeId && target.IsAlive && target.CanBeAffected &&
                        (target.OwnerId == unit.OwnerId || !target.IsHiding)) candidates++;
            // Emergency utility is probabilistic: HuanShu never guarantees master protection.
            var diversionChance = candidates > 1 ? 1.0 - 1.0 / candidates : 0;
            return value + 60 * diversionChance * Math.Min(1, damage / Math.Max(1, ownMasterExposureHp));
        }
        private double EvaluateCore(BattleState state, BattleState? projected, BoardState? futureAiBoard,
            int? ownMasterExposureHp = null)
        {
            if (state.IsEnded) return state.Result.IsDraw ? 0 : state.Result.Winner == PlayerId.AI ? 1000000 : -1000000;
            var referenceHp = ownMasterExposureHp ?? state.AI.Master.CurrentHp;
            var value = Side(state, PlayerId.AI, projected, futureAiBoard, referenceHp) -
                Side(state, PlayerId.Player, projected, futureAiBoard, referenceHp);

            return value + KnownOwnTrapValue(state);
        }

        private double KnownOwnTrapValue(BattleState state)
        {
            double value = 0;
            var enhancedLiveHand = _useEnhancedEvaluation && state.Player.Hand.Count >= 1;
            foreach (var trap in state.ArmedTraps)
            {
                if (trap == null || trap.OwnerId != PlayerId.AI) continue;
                var affordable = state.AI.Resources.CanAfford(trap.ActivationCost);
                // An armed free card remains useful even while saving its activation cost.
                // Enemy count is deliberately not assigned an invented trigger or card value.
                value += 8.0;
                if (trap.TriggerType == TrapTriggerType.EnemyUnitSummoned &&
                    trap.EffectType == TrapEffectType.DamageSummonedUnitPhysical)
                {
                    if (state.Player.Hand.Count >= 1 && affordable)
                        value += Math.Min(20, Math.Max(14, trap.EffectAmount * 0.45));
                    continue;
                }
                if (trap.TriggerType == TrapTriggerType.EnemyUnitAttacksOccupant &&
                    trap.EffectType == TrapEffectType.RedirectAttackToRandomEnemyOccupant)
                {
                    if (affordable)
                    {
                        var mirrorThreat = MirrorFieldThreatValue(state);
                        value += Math.Min(20, mirrorThreat * 0.25);
                        if (enhancedLiveHand && mirrorThreat >= 30)
                            value += Math.Min(12.0, mirrorThreat * 0.12);
                    }
                    continue;
                }
                if (trap.TriggerType == TrapTriggerType.EnemyUnitAttacksUnit &&
                    trap.EffectType == TrapEffectType.CancelAttackAndDamageAttackerPhysical)
                {
                    // 반탄강기 cancels an attack on any AI Unit/Master like Mirror Field, with fixed damage.
                    if (affordable)
                    {
                        var mirrorThreat = MirrorFieldThreatValue(state);
                        value += Math.Min(20, mirrorThreat * 0.25);
                        if (enhancedLiveHand && mirrorThreat >= 30)
                            value += Math.Min(12.0, mirrorThreat * 0.12);
                    }
                    continue;
                }
                if (trap.TriggerType == TrapTriggerType.EnemyUnitAttacksUnit &&
                    trap.EffectType == TrapEffectType.ReflectAttackerAttackAsMagic)
                {
                    if (affordable)
                    {
                        var mirrorThreat = MirrorFieldThreatValue(state);
                        value += Math.Min(20, mirrorThreat * 0.25);
                        if (enhancedLiveHand && mirrorThreat >= 30)
                            value += Math.Min(12.0, mirrorThreat * 0.12);
                    }
                    continue;
                }
                var requiresMelee = trap.TriggerType == TrapTriggerType.EnemyMeleeUnitAttacksMaster &&
                    trap.EffectType == TrapEffectType.DestroyAttacker;
                var requiresRanged = trap.TriggerType == TrapTriggerType.EnemyRangedUnitAttacksMaster &&
                    trap.EffectType == TrapEffectType.DestroyAttacker;
                var capturesMasterAttack = trap.TriggerType == TrapTriggerType.EnemyUnitAttacksMaster &&
                    (trap.EffectType == TrapEffectType.ReturnAttackerToHand ||
                     trap.EffectType == TrapEffectType.DestroyAttacker);
                if ((!requiresMelee && !requiresRanged && !capturesMasterAttack) ||
                    !affordable) continue;
                double largestThreat = 0;
                var master = state.AI.Master;
                foreach (var unit in state.PlayerBoard.EnumerateOccupants())
                {
                    if (unit.Kind != OccupantKind.Unit || !unit.IsAlive || unit.CannotAttack ||
                        (requiresMelee && unit.AttackType != AttackType.Melee) ||
                        (requiresRanged && unit.AttackType != AttackType.Ranged) ||
                        unit.Attack <= 0 || !_targeting.CanTarget(state, unit.OwnerId, unit.Position, master.Position)) continue;
                    var raw = SpellPowerRules.ApplyCurrent(state, unit.OwnerId, unit.Attack, unit.DamageType);
                    var damage = DamageResolutionRules.ResolveIncomingDamage(master, raw, unit.DamageType,
                        DamageResolutionRules.ShouldHalveForFlying(unit, master), unit.IsHiding);
                    largestThreat = Math.Max(largestThreat, Math.Min(master.CurrentHp, damage));
                }
                // Bounded prevention utility for known own traps; no future attack is assumed.
                // Only the shared service pays, returns or destroys, including revival/death effects.
                value += Math.Min(20, largestThreat * 0.25);
                if (enhancedLiveHand && largestThreat >= 20)
                {
                    var destroyBonus = trap.EffectType == TrapEffectType.DestroyAttacker ? 10.0 : 4.0;
                    value += Math.Min(26.0, largestThreat * 0.40) + destroyBonus;
                }
            }
            return value;
        }

        private double MirrorFieldThreatValue(BattleState state)
        {
            double largestThreat = 0;
            foreach (var attacker in state.PlayerBoard.EnumerateOccupants())
            {
                if (attacker.Kind == OccupantKind.Building || !attacker.IsAlive ||
                    attacker.CannotAttack || attacker.Attack <= 0) continue;
                // The reflected packet targets the attacker directly, just as in TrapService.
                var reflectedRaw = SpellPowerRules.ApplyCurrent(state, PlayerId.AI, attacker.Attack, DamageType.Magic);
                var reflected = DamageResolutionRules.ResolveIncomingDamage(attacker, reflectedRaw, DamageType.Magic);
                foreach (var coord in _targeting.GetLegalTargets(state, attacker.OwnerId, attacker.Position))
                {
                    var target = state.AIBoard.GetOccupant(coord);
                    if (target == null || target.Kind == OccupantKind.Building || !target.IsAlive) continue;
                    var incomingRaw = SpellPowerRules.ApplyCurrent(state, attacker.OwnerId, attacker.Attack, attacker.DamageType);
                    var incoming = DamageResolutionRules.ResolveIncomingDamage(target, incomingRaw, attacker.DamageType,
                        DamageResolutionRules.ShouldHalveForFlying(attacker, target), attacker.IsHiding,
                        DamageResolutionRules.GetTargetDamageMultiplier(attacker, target));
                    // Public potential only, bounded like Return; no opponent action is assumed to occur.
                    largestThreat = Math.Max(largestThreat,
                        Math.Min(target.CurrentHp, incoming) + Math.Min(attacker.CurrentHp, reflected));
                }
            }
            return largestThreat;
        }

        private double Side(BattleState state, PlayerId owner, BattleState? projected, BoardState? futureAiBoard,
            int ownMasterExposureHp)
        {
            var projectedAiBoard = projected?.AIBoard;
            var player = state.GetPlayer(owner);
            var board = state.GetBoard(owner);
            // Both masters' HP is scored once per transition using pre-action bands.
            double value = ResourceValue(player.Resources);
            // Permanent exposure also affects units not yet played, with diminishing marginal pressure.
            value -= 18 * Math.Log(1 + board.FalloutStacks);
            if (_useEnhancedEvaluation)
            {
                // Deck-out fatigue awareness in long control games.
                if (player.Deck.Count <= 3) value -= (4 - player.Deck.Count) * 3.5;
                if (player.FailedDrawCount > 0) value -= player.FailedDrawCount * 8.0;
                // Reward disciplined 1-turn saving when AI holds an unaffordable high-impact finisher
                // or needs Power for Science cards/upkeep (fixing PowerPlant 1G->2P activation),
                // and gently discourage clustering high-value units against public opponent AoE resources.
                if (owner == PlayerId.AI)
                {
                    value += BigFinisherReadinessValue(state, player, board);
                    value -= PublicAoESpreadPenalty(state, board);
                    if (AccountForEnemyPiercing) value -= EnemyPiercingExposurePenalty(state, board);
                    value -= PublicCivilizationHandThreatPenalty(state, board);
                }
            }
            var minMasterHp = Math.Min(ownMasterExposureHp, state.Player.Master.CurrentHp);
            var producerScale = _useEnhancedEvaluation && minMasterHp < 120
                ? 0.45 + 0.55 * (Math.Max(0, minMasterHp) / 120.0)
                : 1.0;
            var rampGainScale = 1.0;
            if (_useEnhancedEvaluation && owner == PlayerId.AI)
            {
                var oppVisibleBoardAttack = 0;
                foreach (var oppOcc in state.PlayerBoard.EnumerateOccupants())
                {
                    if (oppOcc == null || !oppOcc.IsAlive || oppOcc is MasterState || oppOcc.CannotAttack || oppOcc.Attack <= 0) continue;
                    oppVisibleBoardAttack += oppOcc.Attack * Math.Max(1, oppOcc.EffectiveHitsPerAttack) * Math.Min(2, oppOcc.EffectiveMaxAttacksPerTurn);
                }
                if (state.TurnNumber >= 17)
                {
                    var floor = state.TurnNumber >= 22 ? 0.15 : 0.35;
                    rampGainScale *= Math.Max(floor, 1.0 - (state.TurnNumber - 16) * 0.055);
                }
                if (oppVisibleBoardAttack >= 55)
                    rampGainScale *= Math.Max(0.45, 1.0 - (oppVisibleBoardAttack - 50) / 140.0);
            }
            foreach (var card in player.Hand.Cards) value += card.IsTemporaryReplicate ? 3 : 7;
            var aiBombDoomDamage = owner == PlayerId.AI ? TimedBombDoomDamageOnAi(state) : 0;
            foreach (var unit in board.EnumerateOccupants())
            {
                if (!unit.IsAlive && !unit.IsDemonKingRevivalPending) continue;
                if (!RemainsOnBoard(unit, projectedAiBoard) || !RemainsOnBoard(unit, futureAiBoard)) continue;
                var material = 12 + Math.Max(0, unit.Attack) * 1.35 * unit.EffectiveHitsPerAttack * Math.Min(2, unit.EffectiveMaxAttacksPerTurn)
                    + Math.Max(0, unit.CurrentHp) * 0.55;
                if (unit is MasterState) material = Math.Max(0, unit.Attack - 3) * 1.35;
                // State value, not a per-click reward: only real HP loss/removal earns target priority.
                // A ranged producer uses the higher producer role rather than stacking both bonuses.
                if (IsResourceProducer(unit)) material += ProducerSurvivalValue * producerScale * rampGainScale + Math.Max(0, unit.CurrentHp) * ProducerHpValue;
                else if (IsRangedThreat(unit)) material += RangedSurvivalValue + Math.Max(0, unit.CurrentHp) * RangedHpValue;
                if (unit.IsSealbound) material *= 0.45;
                else if (unit.IsDrained) material *= 0.3;
                else if (_useEnhancedEvaluation && unit.IsFrozen) material *= 0.52;
                else if (_useEnhancedEvaluation && unit.IsStunned) material *= 0.62;
                if (_useEnhancedEvaluation && unit is MasterState && unit.ClosedDoorTurnEndsRemaining > 0)
                {
                    // Master cannot attack while under Closed Door Training; mild self-lock cost.
                    material -= Math.Min(8, unit.ClosedDoorTurnEndsRemaining * 1.2);
                }
                if (!unit.EffectsSuppressed)
                {
                    material += GainValue(unit.TurnStartResourceGain) * 3 * rampGainScale;
                    material += unit.CanTriggerEndure ? 7 : 0;
                    material += unit.HasLifeSteal ? Math.Min(15, unit.Attack * 0.5) : 0;
                    material += unit.HasActiveShielder ? 7 : 0;
                    material += unit.HasActiveFlying ? 6 : 0;
                    material += unit.IsHiding ? 4 : 0;
                    if (ValueHiddenRehidingAssassins && unit.IsHiding &&
                        (AssassinRules.IsAssassin(unit) || MasterAssassinRules.IsMasterAssassin(unit)))
                        material += Math.Max(0, unit.Attack) * Math.Max(1, unit.EffectiveHitsPerAttack);
                    material += unit.HasActivePiercing ? 6 : 0;
                    material += unit.IsInvincible ? 12 : 0;
                    material += unit.EffectiveSpellPower * 4;
                    if (unit.CardId == "RobotFactory" || unit.CardId == "GaebangBranch") material += 14;
                    if (unit.CardId == GigaFactoryRules.CardId) material += 10;
                    if (unit.CardId == "PowerPlant")
                    {
                        var usedRecently = _useEnhancedEvaluation && unit.LastActiveEffectTurnNumber >= state.TurnNumber - 1;
                        material += (player.Resources.Gold > 0 || usedRecently) ? 7 : 1;
                    }
                    if (unit.CardId == RandomMachineRules.CardId)
                        material += GainValue(new ResourceSet(mana: 1, qi: 1, power: 1, gold: 0)) * 3 * rampGainScale;
                    if (unit.CardId == "Hero" || unit.CardId == "DemonKing") material += 18;
                    if (_useEnhancedEvaluation)
                    {
                        material += EvaluateExtendedCardTraits(state, board, owner, unit);
                    }
                }
                if (unit.IsUnderHuanShu) material -= Math.Min(Math.Max(0, material), HuanShuDisruptionValue(state, unit, ownMasterExposureHp));
                if (unit.IsFalloutTarget && unit.FalloutStacks > 0 && !unit.IsSealbound && !unit.IsInvincible)
                    material -= Math.Min(material * 0.5, (double)unit.FalloutStacks * NuclearRules.FalloutDamage);
                material += PlasmaShieldProtectionValue(state, unit);
                material += ManaShieldProtectionValue(state, unit);
                // Doomed before its next turn: no future material, and keeping it covered is worth nothing.
                var doomedByTimedBomb = (aiBombDoomDamage > 0 && IsDoomedByTimedBomb(unit, aiBombDoomDamage)) ||
                    (DiscountExposedFreshProducers && owner == PlayerId.AI && unit.WasSummonedThisTurn &&
                     IsResourceProducer(unit) && CanBeDestroyedBeforeItProduces(state, unit));
                if (doomedByTimedBomb) material = 0;
                value += material;
                var cover = doomedByTimedBomb ? 0
                    : owner == PlayerId.AI && projectedAiBoard != null
                    ? BackRowProtectionValue(projectedAiBoard.GetOccupant(unit.Position), projectedAiBoard, projected ?? state)
                    : BackRowProtectionValue(unit, board, state);
                if (rampGainScale < 0.999 && IsResourceProducer(unit))
                    cover *= (0.45 + 0.55 * rampGainScale);
                value += cover;
            }
            foreach (var effect in state.PersistentEffects)
            {
                if (effect.IsExpired || effect.OwnerId != owner) continue;
                var effectRampScale = owner == PlayerId.AI ? rampGainScale : 1.0;
                value += GainValue(effect.TurnStartResourceGain) * Math.Min(3, Math.Max(1, effect.OwnerTurnStartsRemaining)) * effectRampScale;
                if (effect.EffectDamage <= 0) continue;
                if (_useEnhancedEvaluation && string.Equals(effect.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal))
                {
                    // TimedBomb uses a countdown (RemainingTriggers == 1 detonates next turn start)
                    // and can chain-detonate NuclearPowerPlant; scored collectively below.
                    continue;
                }
                var targetBoard = effect.TargetsOwnerBoard ? board : state.GetOpponentBoard(owner);
                var sign = effect.TargetsOwnerBoard ? -1.0 : 1.0;
                if (_useEnhancedEvaluation && IsPositionalTileHazard(effect))
                {
                    var triggers = Math.Max(1, effect.RemainingTriggers);
                    foreach (var target in targetBoard.EnumerateOccupants())
                    {
                        if (!target.CanBeAffected || !target.IsAlive || target.IsInvincible || target.IsDemonKingRevivalPending ||
                            !RemainsOnBoard(target, projectedAiBoard)) continue;
                        if (!EffectHitsCoord(effect, target.Position)) continue;
                        var immobilized = !target.CanMove || target.CannotMoveDueToState;
                        if (!immobilized)
                        {
                            value += sign * Math.Min(target.CurrentHp, effect.EffectDamage) * 0.16 * Math.Min(2, triggers);
                            continue;
                        }
                        var lockedTicks = !target.CanMove
                            ? Math.Min(3, triggers)
                            : target.IsFrozen
                                ? Math.Min(3, Math.Max(1, Math.Min(triggers, Math.Max(1, target.FreezeTurnEndsRemaining))))
                                : Math.Min(2, triggers);
                        var trappedDamage = Math.Min(target.CurrentHp, effect.EffectDamage * lockedTicks);
                        var trappedScore = trappedDamage * 0.48;
                        var revivesOnDeath = !target.EffectsSuppressed &&
                            (DemonKingRules.IsDemonKing(target) || (target.CardId == PhoenixRules.CardId && !target.ReviveUsed));
                        if (!revivesOnDeath && effect.EffectDamage * lockedTicks >= target.CurrentHp && target.Kind != OccupantKind.Master)
                            trappedScore += 12.0 + (IsResourceProducer(target) || target.Attack >= 20 ? 10.0 : 0.0);
                        value += sign * trappedScore;
                    }
                    continue;
                }
                double pressure = 0;
                foreach (var target in targetBoard.EnumerateOccupants())
                {
                    if (!target.CanBeAffected || !target.IsAlive || !RemainsOnBoard(target, projectedAiBoard)) continue;
                    if (!EffectHitsCoord(effect, target.Position)) continue;
                    pressure += Math.Min(target.CurrentHp, effect.EffectDamage) * 0.16;
                }
                // Future occupancy is uncertain. Immediate triggers are resolved by the simulator, not estimated here.
                value += sign * pressure * Math.Min(2, Math.Max(1, effect.RemainingTriggers));
            }
            if (_useEnhancedEvaluation)
            {
                value += EvaluateTimedBombChainPressure(state, owner, projectedAiBoard, ownMasterExposureHp,
                    owner == PlayerId.Player ? TimedBombDoomDamageOnAi(state) : 0);
            }
            // Use the resolved board for threat geometry: a doomed guard cannot protect the master.
            var threatState = projected ?? state;
            var enemyId = threatState.GetOpponent(owner).Id;
            double exposure = 0;
            foreach (var enemy in threatState.GetOpponentBoard(owner).EnumerateOccupants())
            {
                if (!enemy.IsAlive || enemy.CannotAttack || enemy.Attack <= 0) continue;
                // Enemy attacks and our guards matter during the imminent enemy main phase.
                // Our future attacks must survive its end effects; keep master HP at the near horizon.
                if (!CanAttackAfterForecast(enemy, futureAiBoard)) continue;
                if (_targeting.CanTarget(threatState, enemyId, enemy.Position, threatState.GetPlayer(owner).Master.Position))
                    exposure += enemy.Attack * enemy.EffectiveHitsPerAttack * Math.Min(2, enemy.EffectiveMaxAttacksPerTurn);
            }
            // A positioning risk heuristic, not a second implementation of damage/armor rules.
            // Keep geometry value without a second HP-dependent damage reward or penalty.
            var exposureHp = owner == PlayerId.AI ? ownMasterExposureHp : 333;
            value -= exposure * (0.08 + 8.0 / (Math.Max(1, exposureHp) + 5));
            return value;
        }

        // A bounded estimate of HP protected from currently visible physical attackers.
        // Only this card's attributed armor contributes, preserving all previous no-shield scores.
        // It is not a prediction of the opponent's hand or a guarantee that it attacks this target.
        private double PlasmaShieldProtectionValue(BattleState state, OccupantState recipient)
        {
            if (!recipient.IsAlive || recipient.IsDrained || recipient.IsSealbound || recipient.IsInvincible) return 0;
            var shieldDefense = 0;
            foreach (var buff in recipient.CombatStatBuffs)
                if (buff.SourceCardId == PlasmaShieldRules.CardId) shieldDefense += buff.PhysicalDefenseBonus;
            if (shieldDefense <= 0) return 0;
            var defenseBeforeShield = Math.Max(0, recipient.PhysicalDefense - shieldDefense);
            double unprotectedDamage = 0, protectedDamage = 0;
            var board = state.GetBoard(recipient.OwnerId);
            foreach (var enemy in state.GetOpponentBoard(recipient.OwnerId).EnumerateOccupants())
            {
                if (!enemy.IsAlive || enemy.CannotAttack || enemy.Attack <= 0 || enemy.DamageType != DamageType.Physical ||
                    enemy.IsUnderHuanShu || (recipient.OwnerId == PlayerId.AI && enemy.IsHiding) ||
                    !_targeting.CanTarget(state, enemy.OwnerId, enemy.Position, recipient.Position) ||
                    ShielderService.ResolveForNormalAttack(board, recipient.Position, enemy).IsProtected) continue;
                var before = DamageResolutionRules.ResolveIncomingDamage(enemy.Attack, DamageType.Physical,
                    false, defenseBeforeShield, recipient.MagicDefense);
                var after = DamageResolutionRules.ResolveIncomingDamage(recipient, enemy.Attack, DamageType.Physical,
                    DamageResolutionRules.ShouldHalveForFlying(enemy, recipient), enemy.IsHiding);
                if (DamageResolutionRules.ShouldHalveForFlying(enemy, recipient)) before /= 2;
                before = DamageResolutionRules.ApplyCriticalMultiplier(before, enemy.IsHiding);
                var packets = enemy.EffectiveHitsPerAttack * Math.Min(2, enemy.EffectiveMaxAttacksPerTurn);
                unprotectedDamage += (double)before * packets;
                protectedDamage += (double)after * packets;
            }
            var hpAtRisk = Math.Max(0, recipient.CurrentHp - (recipient.CanTriggerEndure ? 1 : 0));
            var preventedHp = Math.Min(hpAtRisk, unprotectedDamage) - Math.Min(hpAtRisk, protectedDamage);
            var hpValue = IsResourceProducer(recipient) ? 0.55 + ProducerHpValue :
                IsRangedThreat(recipient) ? 0.55 + RangedHpValue : 0.55;
            return Math.Max(0, preventedHp) * hpValue;
        }

        // A bounded estimate of HP protected from currently visible magic attackers.
        // Only this card's attributed armor contributes, preserving all previous no-shield scores.
        // It is not a prediction of the opponent's hand or a guarantee that it attacks this target.
        private double ManaShieldProtectionValue(BattleState state, OccupantState recipient)
        {
            if (!recipient.IsAlive || recipient.IsDrained || recipient.IsSealbound || recipient.IsInvincible) return 0;
            var shieldDefense = 0;
            foreach (var buff in recipient.CombatStatBuffs)
                if (buff.SourceCardId == ManaShieldRules.CardId) shieldDefense += buff.MagicDefenseBonus;
            if (shieldDefense <= 0) return 0;
            var defenseBeforeShield = Math.Max(0, recipient.MagicDefense - shieldDefense);
            double unprotectedDamage = 0, protectedDamage = 0;
            var board = state.GetBoard(recipient.OwnerId);
            foreach (var enemy in state.GetOpponentBoard(recipient.OwnerId).EnumerateOccupants())
            {
                if (!enemy.IsAlive || enemy.CannotAttack || enemy.Attack <= 0 || enemy.DamageType != DamageType.Magic ||
                    enemy.IsUnderHuanShu || !ManaCannonRules.CanPayAttackCost(state, enemy) || (recipient.OwnerId == PlayerId.AI && enemy.IsHiding) ||
                    !_targeting.CanTarget(state, enemy.OwnerId, enemy.Position, recipient.Position) ||
                    ShielderService.ResolveForNormalAttack(board, recipient.Position, enemy).IsProtected) continue;
                var attackDamage = SpellPowerRules.ApplyCurrent(state, enemy.OwnerId, enemy.Attack, DamageType.Magic);
                var before = DamageResolutionRules.ResolveIncomingDamage(attackDamage, DamageType.Magic,
                    false, recipient.PhysicalDefense, defenseBeforeShield);
                var after = DamageResolutionRules.ResolveIncomingDamage(recipient, attackDamage, DamageType.Magic,
                    DamageResolutionRules.ShouldHalveForFlying(enemy, recipient), enemy.IsHiding);
                if (DamageResolutionRules.ShouldHalveForFlying(enemy, recipient)) before /= 2;
                before = DamageResolutionRules.ApplyCriticalMultiplier(before, enemy.IsHiding);
                var packets = enemy.EffectiveHitsPerAttack * Math.Min(2, enemy.EffectiveMaxAttacksPerTurn);
                unprotectedDamage += (double)before * packets;
                protectedDamage += (double)after * packets;
            }
            var hpAtRisk = Math.Max(0, recipient.CurrentHp - (recipient.CanTriggerEndure ? 1 : 0));
            var preventedHp = Math.Min(hpAtRisk, unprotectedDamage) - Math.Min(hpAtRisk, protectedDamage);
            var hpValue = IsResourceProducer(recipient) ? 0.55 + ProducerHpValue :
                IsRangedThreat(recipient) ? 0.55 + RangedHpValue : 0.55;
            return Math.Max(0, preventedHp) * hpValue;
        }

        private static bool CanAttackAfterForecast(OccupantState unit, BoardState? futureAiBoard)
        {
            if (futureAiBoard == null || unit.OwnerId != PlayerId.AI || unit is MasterState) return true;
            var futureUnit = futureAiBoard.GetOccupant(unit.Position);
            return futureUnit != null && futureUnit.RuntimeId == unit.RuntimeId &&
                futureUnit.IsAlive && !futureUnit.CannotAttack;
        }

        private static bool RemainsOnBoard(OccupantState unit, BoardState? projectedAiBoard)
        {
            if (projectedAiBoard == null || unit.OwnerId != PlayerId.AI || unit is MasterState) return true;
            var projectedUnit = projectedAiBoard.GetOccupant(unit.Position);
            return projectedUnit != null && projectedUnit.RuntimeId == unit.RuntimeId;
        }

        internal static bool IsPositionalTileHazard(PersistentEffectState? effect)
        {
            return effect != null && !effect.IsExpired && effect.EffectDamage > 0 && effect.RemainingTriggers > 0 &&
                (effect.TargetRow >= 0 || effect.TargetStartColumn >= 0);
        }

        internal static bool EffectHitsCoord(PersistentEffectState effect, TileCoord coord)
        {
            if (effect.TargetRow >= 0 && coord.Row != effect.TargetRow) return false;
            if (effect.TargetStartColumn >= 0)
            {
                return string.Equals(effect.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal)
                    ? WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, coord.Column)
                    : BiochemicalBombRules.ContainsColumn(effect.TargetStartColumn, coord.Column);
            }
            return true;
        }

        internal static bool IsTileUnderActiveHazard(BattleState state, PlayerId boardOwner, TileCoord coord)
        {
            foreach (var effect in state.PersistentEffects)
            {
                if (!IsPositionalTileHazard(effect)) continue;
                var affectedOwner = effect.TargetsOwnerBoard ? effect.OwnerId : state.GetOpponent(effect.OwnerId).Id;
                if (affectedOwner != boardOwner) continue;
                if (EffectHitsCoord(effect, coord)) return true;
            }
            return false;
        }

        internal static bool IsResourceProducer(OccupantState unit)
        {
            if (unit.Kind == OccupantKind.Master || unit.IsErasure) return false;
            var gain = unit.TurnStartResourceGain;
            return gain.Mana > 0 || gain.Qi > 0 || gain.Power > 0 || gain.Gold > 0 ||
                unit.CardId == PowerPlantRules.CardId ||
                unit.CardId == RandomMachineRules.CardId;
        }

        internal static bool IsActivePowerSatelliteWithUpkeepAlly(BoardState board, OccupantState unit)
        {
            if (!PowerSatelliteRules.IsActiveSource(unit)) return false;
            foreach (var ally in board.EnumerateOccupants())
            {
                if (ally == null || !ally.IsAlive || ally.IsSealbound || ReferenceEquals(ally, unit)) continue;
                var upkeep = ally is UnitState u ? u.SciencePowerUpkeep
                    : ally is BuildingState b ? b.SciencePowerUpkeep
                    : ally.EquippedWeaponSciencePowerUpkeep;
                if (upkeep > 0 && PowerSatelliteRules.AreAdjacent(unit.Position, ally.Position))
                    return true;
            }
            return false;
        }

        internal static bool IsRangedThreat(OccupantState unit)
        {
            return unit.Kind != OccupantKind.Master && unit.AttackType == AttackType.Ranged &&
                unit.Attack > 0 && unit.EffectiveMaxAttacksPerTurn > 0;
        }

        private double BackRowProtectionValue(OccupantState? unit, BoardState board, BattleState? state = null)
        {
            if (unit == null || !unit.IsAlive || unit.IsSealbound || unit.Position.Row != 1) return 0;
            var producer = IsResourceProducer(unit);
            var ranged = IsRangedThreat(unit);
            var wounded = AiMovementPolicy.IsWounded(unit);
            var rearValue = producer ? 6 : ranged ? 5 : wounded ? 3 : 0;
            var front = board.GetOccupant(new TileCoord(unit.Position.Column, 0));
            if (front == null || !front.IsAlive || front.DoesNotBlockFrontRow) return rearValue;
            if (unit.OwnerId == PlayerId.AI && _protectionPolicy != null &&
                _protectionPolicy.TryGetProducerCost(unit, out _))
                return rearValue + _protectionPolicy.CoverValue(unit, front, state);
            // This is ground-melee cover, not immunity to ranged/Flying/Piercing attacks.
            var coverValue = producer ? (unit.Kind == OccupantKind.Building ? 24 : 20) :
                ranged ? 12 : wounded ? 8 : unit.Kind == OccupantKind.Master ? 3 : 1;
            return rearValue + coverValue;
        }

        private static double EvaluateExtendedCardTraits(BattleState state, BoardState board, PlayerId owner, OccupantState unit)
        {
            double bonus = 0;
            // Draw engines (turn-start card advantage; avoid overvaluing when deck is nearly empty)
            var hasCardsToDraw = state.GetPlayer(owner).Deck.Count > 2;
            if (unit.CardId == ScoutDroneRules.CardId || unit.CardId == FlyingEyeRules.CardId)
                bonus += hasCardsToDraw ? 18 : 4;
            else if (unit.CardId == FlyingEyesRules.CardId)
                bonus += hasCardsToDraw ? 28 : 6;
            // Orc aura engines (high-priority synergy / removal targets)
            else if (unit.CardId == OrcChieftainRules.CardId ||
                     unit.CardId == OrcWarchiefRules.CardId ||
                     unit.CardId == OrcShamanRules.CardId)
            {
                var otherOrcs = 0;
                foreach (var ally in board.EnumerateOccupants())
                {
                    if (ally != null && ally.IsAlive && ally.RuntimeId != unit.RuntimeId &&
                        ally is UnitState u && u.HasRace(UnitRace.Orc))
                    {
                        otherOrcs++;
                    }
                }

                if (unit.CardId == OrcWarchiefRules.CardId) bonus += 16 + otherOrcs * 10;
                else if (unit.CardId == OrcChieftainRules.CardId) bonus += 12 + otherOrcs * 7;
                else bonus += 8 + otherOrcs * 4;
            }
            // End-turn / persistent threats and revive/control specialists
            else if (unit.CardId == "RedDragon") bonus += 22;
            else if (unit.CardId == "BlueDragon")
            {
                bonus += 16;
                var facingCol = BoardState.ColumnCount - 1 - unit.Position.Column;
                var oppId = state.GetOpponent(owner).Id;
                var oppBoard = state.GetOpponentBoard(owner);
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var facing = oppBoard.GetOccupant(new TileCoord(facingCol, row));
                    if (facing == null || !facing.IsAlive) continue;
                    if (facing.Attack > 0) bonus += 6;
                    if (facing.Attack * Math.Max(1, facing.EffectiveHitsPerAttack) >= 35 || IsResourceProducer(facing)) bonus += 6;
                    if (IsTileUnderActiveHazard(state, oppId, facing.Position)) bonus += 14;
                }
            }
            else if (unit.CardId == "GreenDragon") bonus += 14;
            else if (R320Rules.IsR320(unit))
            {
                var repairTarget = R320Rules.FindSameColumnRobotTarget(state, owner, unit.Position);
                if (repairTarget != null)
                {
                    bonus += 6;
                    if (repairTarget.CurrentHp < repairTarget.MaxHp) bonus += 10;
                }
            }
            else if (unit.CardId == WerewolfRules.CardId)
            {
                var otherWerewolves = 0;
                foreach (var ally in board.EnumerateOccupants())
                {
                    if (ally != null && ally.IsAlive && !ally.IsSealbound &&
                        ally.RuntimeId != unit.RuntimeId && ally.CardId == WerewolfRules.CardId)
                        otherWerewolves++;
                }
                bonus += otherWerewolves * 6;
            }
            else if (unit.CardId == InnRules.CardId) bonus += 10;
            else if (unit.CardId == PhoenixRules.CardId && !unit.ReviveUsed) bonus += 14;
            else if (unit.CardId == FrostRules.CardId) bonus += 9;
            else if (unit.CardId == "Kraken") bonus += 9;
            else if (unit.CardId == StealthBomberRules.CardId) bonus += 8;
            else if (unit.CardId == AntiAircraftGunRules.CardId)
            {
                foreach (var enemy in state.GetOpponentBoard(owner).EnumerateOccupants())
                {
                    if (enemy != null && enemy.IsAlive && enemy.HasActiveFlying) { bonus += 12; break; }
                }
            }
            else if (unit.CardId == MurimGrandStrategistRules.CardId) bonus += 10;
            else if (PowerSatelliteRules.IsActiveSource(unit))
            {
                // PowerSatellite produces no power alone: give modest setup value to the first copy,
                // sharp diminishing returns for extra copies, and reward safe rear-row slots with open neighbors.
                var hasEarlierSatellite = false;
                foreach (var other in board.EnumerateOccupants())
                {
                    if (other != null && !ReferenceEquals(other, unit) && PowerSatelliteRules.IsActiveSource(other) &&
                        (other.Position.Column < unit.Position.Column ||
                         (other.Position.Column == unit.Position.Column && other.Position.Row < unit.Position.Row)))
                    {
                        hasEarlierSatellite = true;
                        break;
                    }
                }

                bonus += hasEarlierSatellite ? 4.0 : 18.0;
                var emptyAdjacent = 0;
                var col = unit.Position.Column;
                var row = unit.Position.Row;
                if (col > 0 && board.GetOccupant(new TileCoord(col - 1, row)) == null) emptyAdjacent++;
                if (col + 1 < BoardState.ColumnCount && board.GetOccupant(new TileCoord(col + 1, row)) == null) emptyAdjacent++;
                if (row > 0 && board.GetOccupant(new TileCoord(col, row - 1)) == null) emptyAdjacent++;
                if (row + 1 < BoardState.RowCount && board.GetOccupant(new TileCoord(col, row + 1)) == null) emptyAdjacent++;
                bonus += emptyAdjacent * (hasEarlierSatellite ? 1.5 : 2.5);
                if (row == 1)
                {
                    bonus += 6.0;
                    var front = board.GetOccupant(new TileCoord(col, 0));
                    if (front != null && front.IsAlive && front.Kind != OccupantKind.Master && !front.DoesNotBlockFrontRow)
                        bonus += 10.0;
                }
            }

            // Score PowerSatellite upkeep exemption once per exempt occupant (avoids double-counting overlapping satellites).
            if (unit.Kind == OccupantKind.Master && unit.IsAlive && unit.HasEquippedWeapon)
            {
                var remainingCharges = Math.Min(3, unit.EquippedWeaponDurability);
                bonus += unit.EquippedWeaponAttackBonus * remainingCharges * 0.45;
                if (unit.AttackType == AttackType.Ranged)
                {
                    bonus += 6.0 * remainingCharges;
                }
                if (unit.HasWeaponLifeSteal)
                {
                    bonus += Math.Min(18.0, unit.EquippedWeaponAttackBonus * 0.25) * remainingCharges;
                }
                if (unit.HasWeaponPurify)
                {
                    bonus += 4.0 * remainingCharges;
                }
            }

            var scienceUpkeep = unit is UnitState scienceUnit ? scienceUnit.SciencePowerUpkeep
                : unit is BuildingState scienceBuilding ? scienceBuilding.SciencePowerUpkeep : 0;
            if (unit.IsAlive && !unit.IsSealbound && scienceUpkeep > 0 &&
                PowerSatelliteRules.IsUpkeepExempt(board, unit))
            {
                bonus += scienceUpkeep * 16.0;
                if (unit.IsDrained) bonus += 12.0;
            }

            return bonus;
        }

        private static double BigFinisherReadinessValue(BattleState state, PlayerState ai, BoardState aiBoard)
        {
            var res = ai.Resources;
            var manaGain = 0;
            var qiGain = 0;
            var powerGain = 0;
            var goldGain = 3; // Standard next-turn base gold income.
            var hasPowerPlant = false;
            var hasActiveSatelliteWithOpenNeighbor = false;
            var nonExemptScienceUpkeep = 0;
            foreach (var occ in aiBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ.EffectsSuppressed || occ.IsSealbound) continue;
                manaGain += occ.TurnStartResourceGain.Mana;
                qiGain += occ.TurnStartResourceGain.Qi;
                powerGain += occ.TurnStartResourceGain.Power;
                goldGain += occ.TurnStartResourceGain.Gold;
                if (occ.CardId == PowerPlantRules.CardId) hasPowerPlant = true;
                if (PowerSatelliteRules.IsActiveSource(occ) && HasOpenAdjacentTile(aiBoard, occ.Position))
                    hasActiveSatelliteWithOpenNeighbor = true;
                var upkeep = occ is UnitState su ? su.SciencePowerUpkeep : occ is BuildingState sb ? sb.SciencePowerUpkeep : 0;
                if (upkeep > 0 && !PowerSatelliteRules.IsUpkeepExempt(aiBoard, occ))
                    nonExemptScienceUpkeep += upkeep;
            }
            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.OwnerId != PlayerId.AI || eff.OwnerTurnStartsRemaining <= 0) continue;
                manaGain += eff.TurnStartResourceGain.Mana;
                qiGain += eff.TurnStartResourceGain.Qi;
                powerGain += eff.TurnStartResourceGain.Power;
                goldGain += eff.TurnStartResourceGain.Gold;
            }
            if (hasPowerPlant) powerGain += 1; // Net +1 total resource from 1G -> 2P conversion.

            var nowPowerBudget = res.Power + res.Gold;
            var nextPowerBudget = nowPowerBudget + powerGain + goldGain;
            var nowManaBudget = res.Mana + res.Gold;
            var nextManaBudget = nowManaBudget + manaGain + goldGain;
            var nowQiBudget = res.Qi + res.Gold;
            var nextQiBudget = nowQiBudget + qiGain + goldGain;

            var oppNonMasterUnits = 0;
            var oppHasHighValueUnit = false;
            foreach (var oppOcc in state.PlayerBoard.EnumerateOccupants())
            {
                if (oppOcc == null || !oppOcc.IsAlive || oppOcc is MasterState) continue;
                oppNonMasterUnits++;
                if (oppOcc.Kind == OccupantKind.Unit && !oppOcc.IsInvincible &&
                    (oppOcc.Attack * Math.Max(1, oppOcc.EffectiveHitsPerAttack) >= 35 || oppOcc.CurrentHp >= 50))
                {
                    oppHasHighValueUnit = true;
                }
            }

            double bonus = 0.0;
            var maxScienceHandNeed = 0;
            var holdsHeavyUpkeepSciUnit = false;
            var finisherBonus = 0.0;
            var enemyMaster = state.Player.Master;
            var enemyMasterHp = enemyMaster.CurrentHp;
            var enemyMasterVulnerable = enemyMaster.IsAlive && enemyMasterHp > 0 && !enemyMaster.IsInvincible;
            var aiSpellPower = SpellPowerRules.GetTotal(state, PlayerId.AI);
            for (var i = 0; i < ai.Hand.Count; i++)
            {
                var cardId = ai.Hand.Cards[i].CardId;
                switch (cardId)
                {
                    case "Nuclear":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 10);
                        if (enemyMasterVulnerable && NuclearRules.BaseDamage >= enemyMasterHp &&
                            nowPowerBudget < 15 && nextPowerBudget >= 15)
                            finisherBonus = Math.Max(finisherBonus, 55.0);
                        else if (oppNonMasterUnits >= 2 && nowPowerBudget < 15 && nextPowerBudget >= 15)
                            finisherBonus = Math.Max(finisherBonus, 12.0);
                        break;
                    case "SkyBattleship":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 10);
                        holdsHeavyUpkeepSciUnit = true;
                        if (nowPowerBudget < 10 && nextPowerBudget >= 10) finisherBonus = Math.Max(finisherBonus, 11.0);
                        break;
                    case "Tank":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 8);
                        holdsHeavyUpkeepSciUnit = true;
                        if (nowPowerBudget < 8 && nextPowerBudget >= 8) finisherBonus = Math.Max(finisherBonus, 9.0);
                        break;
                    case "StealthBomber":
                    case "A-212":
                    case "A-413":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 6);
                        holdsHeavyUpkeepSciUnit = true;
                        break;
                    case "WhitePhosphorusGrenade":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 4);
                        if (enemyMasterVulnerable && WhitePhosphorusGrenadeRules.BaseDamage >= enemyMasterHp &&
                            nowPowerBudget < 4 && nextPowerBudget >= 4)
                            finisherBonus = Math.Max(finisherBonus, 45.0);
                        break;
                    case "NuclearPowerPlant":
                    case "GigaFactory":
                    case "EMP":
                    case "BiochemicalBomb":
                    case "CryoGrenade":
                    case "PowerSatellite":
                        maxScienceHandNeed = Math.Max(maxScienceHandNeed, 4);
                        break;
                    case "RedDragon":
                        if (enemyMasterVulnerable && nowManaBudget < 10 && nextManaBudget >= 10 &&
                            DamageResolutionRules.ResolveIncomingDamage(enemyMaster, 20 + aiSpellPower, DamageType.Magic, false, false) >= enemyMasterHp)
                            finisherBonus = Math.Max(finisherBonus, 55.0);
                        else if (state.TurnNumber >= 6 && nowManaBudget < 10 && nextManaBudget >= 10)
                            finisherBonus = Math.Max(finisherBonus, 11.0);
                        break;
                    case "BlueDragon":
                    case "GreenDragon":
                        if (state.TurnNumber >= 6 && nowManaBudget < 9 && nextManaBudget >= 9)
                            finisherBonus = Math.Max(finisherBonus, 10.0);
                        break;
                    case "Meteor":
                        if (enemyMasterVulnerable && nowManaBudget < 7 && nextManaBudget >= 7 &&
                            DamageResolutionRules.ResolveIncomingDamage(enemyMaster, MeteorRules.BaseDamage + aiSpellPower, DamageType.Magic, false, false) >= enemyMasterHp)
                            finisherBonus = Math.Max(finisherBonus, 55.0);
                        else if (state.TurnNumber >= 6 && oppNonMasterUnits >= 2 && nowManaBudget >= 5 && nowManaBudget < 7 && nextManaBudget >= 7)
                            finisherBonus = Math.Max(finisherBonus, 8.0);
                        break;
                    case "FireSpear":
                        if (enemyMasterVulnerable && nowManaBudget < 4 && nextManaBudget >= 4 &&
                            DamageResolutionRules.ResolveIncomingDamage(enemyMaster, FireSpearRules.BaseDamage + aiSpellPower, DamageType.Magic, false, false) >= enemyMasterHp)
                            finisherBonus = Math.Max(finisherBonus, 45.0);
                        break;
                    case "Gu":
                        if (state.TurnNumber >= 6 && oppHasHighValueUnit && nowQiBudget < 10 && nextQiBudget >= 10)
                            finisherBonus = Math.Max(finisherBonus, 10.0);
                        break;
                    case "Gwangma":
                        if (state.TurnNumber >= 6 && nowQiBudget >= 5 && nowQiBudget < 8 && nextQiBudget >= 8)
                            finisherBonus = Math.Max(finisherBonus, 8.5);
                        break;
                    case "FormlessPoision":
                        if (state.TurnNumber >= 6 && oppHasHighValueUnit && nowQiBudget >= 5 && nowQiBudget < 7 && nextQiBudget >= 7)
                            finisherBonus = Math.Max(finisherBonus, 8.0);
                        break;
                    case "GaebangChief":
                        if (state.TurnNumber >= 6 && nowQiBudget >= 5 && nowQiBudget < 7 && nextQiBudget >= 7)
                            finisherBonus = Math.Max(finisherBonus, 7.5);
                        break;
                }
            }

            bonus += finisherBonus;

            // Science Power bridge: makes PowerPlant 1G->2P conversion net-positive (+2.95) whenever AI
            // actually has Science cards in hand or Science upkeep on board to fund, while staying 0 otherwise.
            var neededPower = Math.Min(10, maxScienceHandNeed + nonExemptScienceUpkeep);
            if (neededPower > 0)
            {
                bonus += Math.Min(12.0, Math.Min(neededPower, res.Power) * 1.6);
            }

            // Reward staging PowerSatellite with an open adjacent tile while holding a heavy Science upkeep unit.
            if (hasActiveSatelliteWithOpenNeighbor && holdsHeavyUpkeepSciUnit)
            {
                bonus += 6.0;
            }

            return bonus;
        }

        private static bool HasOpenAdjacentTile(BoardState board, TileCoord pos)
        {
            if (pos.Column > 0 && board.GetOccupant(new TileCoord(pos.Column - 1, pos.Row)) == null) return true;
            if (pos.Column + 1 < BoardState.ColumnCount && board.GetOccupant(new TileCoord(pos.Column + 1, pos.Row)) == null) return true;
            if (pos.Row > 0 && board.GetOccupant(new TileCoord(pos.Column, pos.Row - 1)) == null) return true;
            if (pos.Row + 1 < BoardState.RowCount && board.GetOccupant(new TileCoord(pos.Column, pos.Row + 1)) == null) return true;
            return false;
        }

        // Public-information-only AoE spread guard: gently discourages packing >2 non-master units into the
        // same 2-column zone or >3 into the same row when the opponent has public hand cards & AoE resources.
        private static double PublicAoESpreadPenalty(BattleState state, BoardState aiBoard)
        {
            var opp = state.Player;
            if (opp.Hand.Count < 2) return 0.0;
            var oppPower = opp.Resources.Power + opp.Resources.Gold;
            var oppMana = opp.Resources.Mana + opp.Resources.Gold;
            var risk2x2 = oppPower >= 3;
            var riskRow = oppMana >= 4;
            if (!risk2x2 && !riskRow) return 0.0;

            var colCounts = new int[BoardState.ColumnCount];
            var rowCounts = new int[BoardState.RowCount];
            var nonMasterTotal = 0;
            foreach (var occ in aiBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                colCounts[occ.Position.Column]++;
                rowCounts[occ.Position.Row]++;
                nonMasterTotal++;
            }
            if (nonMasterTotal < 3 || nonMasterTotal >= 7) return 0.0;

            double penalty = 0.0;
            if (risk2x2)
            {
                var maxWindow = 0;
                for (var c = 0; c < BoardState.ColumnCount - 1; c++)
                {
                    var w = colCounts[c] + colCounts[c + 1];
                    if (w > maxWindow) maxWindow = w;
                }
                if (maxWindow >= 4) penalty += (maxWindow - 3) * 3.0;
            }
            if (riskRow)
            {
                var maxRow = Math.Max(rowCounts[0], rowCounts[1]);
                if (maxRow >= 4) penalty += (maxRow - 3) * 2.5;
            }
            return penalty;
        }

        // Public-information-only civilization hand-threat awareness (strictly zero hidden-info leakage):
        // Uses ONLY opponent Hand.Count, public Resources, public Board, PersistentEffects, and public Discard.
        // Never reads live AI.Master.CurrentHp (preserving AiOwnMasterHpBandTests invariance) and stays 0 when
        // Player.Hand.Count == 0 (preserving AiTrapTests).
        private double PublicCivilizationHandThreatPenalty(BattleState state, BoardState aiBoard)
        {
            var opp = state.Player;
            if (opp.Hand.Count < 1) return 0.0;

            AiStateFeatureExtractor.DetectPublicOpponentCivilizationSignals(
                state, _provider, out var murimSig, out var sciSig, out var fantSig);
            var oppRes = opp.Resources;
            double penalty = 0.0;

            // 1. Public Murim Gu (10 Qi) over-concentration guard:
            // When opponent shows Murim signals + >= 10 Qi+Gold + an open tile to steal onto, mildly discourage
            // dumping extreme buffs onto a single non-invincible unit (>65% of AI board power).
            if (murimSig >= 0.5f && oppRes.Qi + oppRes.Gold >= 10)
            {
                var oppOccupied = 0;
                foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                    if (occ != null && occ.IsAlive) oppOccupied++;
                if (oppOccupied < BoardState.ColumnCount * BoardState.RowCount)
                {
                    double topUnitPower = 0.0;
                    double totalBoardPower = 0.0;
                    foreach (var occ in aiBoard.EnumerateOccupants())
                    {
                        if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                        var p = Math.Max(0, occ.Attack) * Math.Max(1, occ.EffectiveHitsPerAttack) +
                            Math.Max(0, occ.CurrentHp) * 0.5;
                        totalBoardPower += p;
                        if (occ.Kind == OccupantKind.Unit && !occ.IsInvincible && !occ.IsSealbound && p > topUnitPower)
                            topUnitPower = p;
                    }
                    if (topUnitPower >= 80.0 && totalBoardPower > 0.0 && topUnitPower >= totalBoardPower * 0.65)
                    {
                        penalty += Math.Min(16.0, (topUnitPower - 75.0) * 0.18);
                    }
                }
            }

            // 2. Public Science Nuclear (15 Power, 100 fixed AoE) over-swarm guard:
            if (opp.Hand.Count >= 2 && sciSig >= 0.5f && oppRes.Power + oppRes.Gold >= 15)
            {
                var fragileCount = 0;
                foreach (var occ in aiBoard.EnumerateOccupants())
                {
                    if (occ == null || !occ.IsAlive || occ is MasterState || occ.IsInvincible) continue;
                    if (occ.CurrentHp <= NuclearRules.BaseDamage) fragileCount++;
                }
                if (fragileCount >= 5)
                {
                    penalty += Math.Min(18.0, (fragileCount - 4) * 4.5);
                }
            }

            // 3. Public Fantasy Meteor (7 Mana, 40 magic AoE) fragile cluster guard:
            if (opp.Hand.Count >= 2 && fantSig >= 0.5f && oppRes.Mana + oppRes.Gold >= 7)
            {
                var meteorDoomed = 0;
                foreach (var occ in aiBoard.EnumerateOccupants())
                {
                    if (occ == null || !occ.IsAlive || occ is MasterState || occ.IsInvincible) continue;
                    if (occ.CurrentHp <= 40 && occ.MagicDefense < 20) meteorDoomed++;
                }
                if (meteorDoomed >= 4)
                {
                    penalty += Math.Min(14.0, (meteorDoomed - 3) * 3.5);
                }
            }

            return penalty;
        }

        internal static float ComputeImminentTimedBombDamageOnVictim(BattleState state, PlayerId casterOwner)
        {
            var imminentDmg = 0;
            var soonDmg = 0;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.OwnerId != casterOwner || effect.EffectDamage <= 0 ||
                    effect.RemainingTriggers <= 0 || !string.Equals(effect.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal))
                    continue;
                var dmg = SpellPowerRules.ApplyCurrent(state, casterOwner, effect.EffectDamage, effect.EffectDamageType);
                if (effect.RemainingTriggers == 1) imminentDmg += dmg;
                else if (effect.RemainingTriggers == 2) soonDmg += dmg;
            }
            if (imminentDmg == 0 && soonDmg == 0) return 0f;

            var victimBoard = state.GetOpponentBoard(casterOwner);
            float score = 0f;
            if (imminentDmg > 0) score += SimulateTimedBombVictimTotalDamage(victimBoard, imminentDmg);
            if (soonDmg > 0) score += SimulateTimedBombVictimTotalDamage(victimBoard, imminentDmg + soonDmg) * 0.45f
                - (imminentDmg > 0 ? SimulateTimedBombVictimTotalDamage(victimBoard, imminentDmg) * 0.45f : 0f);
            return score;
        }

        private static int SimulateTimedBombVictimTotalDamage(BoardState victimBoard, int basePhysicalDmg)
        {
            var totalDmg = basePhysicalDmg;
            var triggeredMask = 0;
            for (var iter = 0; iter < 3; iter++)
            {
                var added = 0;
                var idx = 0;
                foreach (var occ in victimBoard.EnumerateOccupants())
                {
                    idx++;
                    var bit = 1 << (idx & 30);
                    if ((triggeredMask & bit) != 0) continue;
                    if (occ == null || !occ.IsAlive || occ.IsInvincible || occ.IsSealbound || occ.IsDemonKingRevivalPending) continue;
                    if (!OccupantDestructionService.HasActiveDestructionEffect(occ)) continue;
                    var resolved = DamageResolutionRules.ResolveIncomingDamage(occ, totalDmg, DamageType.Physical);
                    if (resolved >= occ.CurrentHp)
                    {
                        triggeredMask |= bit;
                        added += LegacyRules.GetAmount(occ.CardId);
                    }
                }
                if (added <= 0) break;
                totalDmg += added;
            }
            return totalDmg;
        }

        // Total opponent Timed Bomb damage landing on the AI board before the AI acts again. Each bomb detonates at
        // its RemainingTriggers-th upcoming turn start; the AI's next turn start is the 2nd upcoming one during the
        // AI's own turn and the 1st during the opponent's. Zero unless the doomed-occupant discount is on.
        // (CC-20261209-07 measured the same discount for opponent occupants the AI's own bomb destroys at 46.9% and dropped
        // it: that blast lands at the opponent's turn start, which the planner's projected state already resolves.)
        internal int TimedBombDoomDamageOnAi(BattleState state)
        {
            if (!DiscountTimedBombDoomedOccupants || !_useEnhancedEvaluation || state.IsEnded) return 0;
            var limit = state.ActivePlayerId == PlayerId.AI ? 2 : 1;
            var total = 0;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.OwnerId != PlayerId.Player || effect.EffectDamage <= 0 ||
                    effect.RemainingTriggers <= 0 || effect.RemainingTriggers > limit ||
                    !string.Equals(effect.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal)) continue;
                total += SpellPowerRules.ApplyCurrent(state, PlayerId.Player, effect.EffectDamage, effect.EffectDamageType);
            }
            return total;
        }

        // Total damage the opponent's visible attackers can put on this AI occupant during their next turn: direct normal
        // attacks it can legally target (shared targeting, Shielder, defenses) plus Piercing through the unit in front.
        internal bool CanBeDestroyedBeforeItProduces(BattleState state, OccupantState producer)
        {
            if (!producer.IsAlive || producer.IsInvincible || producer.IsSealbound || producer.CanTriggerEndure) return false;
            var opponentActive = state.ActivePlayerId == PlayerId.Player;
            var front = producer.Position.Row == 1
                ? state.AIBoard.GetOccupant(new TileCoord(producer.Position.Column, 0))
                : null;
            var total = 0;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !enemy.IsAlive || enemy.Attack <= 0 || enemy.IsUnderHuanShu) continue;
                if (enemy is BuildingState building && !building.CanAttackAsBuilding) continue;
                // During the opponent's turn use its real state; from the AI's turn, statuses ending at this turn's end lapse.
                var ready = opponentActive
                    ? !enemy.CannotAttack
                    : !enemy.IsSealbound && !enemy.IsDrained && enemy.StunTurnEndsRemaining <= 1 &&
                      enemy.FreezeTurnEndsRemaining <= 1 && enemy.ClosedDoorTurnEndsRemaining <= 1;
                if (!ready) continue;
                var direct = _targeting.CanTarget(state, PlayerId.Player, enemy.Position, producer.Position) &&
                    !ShielderService.ResolveForNormalAttack(state.AIBoard, producer.Position, enemy).IsProtected;
                var pierces = !direct && enemy.HasActivePiercing && front != null && front.IsAlive &&
                    _targeting.CanTarget(state, PlayerId.Player, enemy.Position, front.Position);
                if (!direct && !pierces) continue;
                var raw = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, enemy.Attack, enemy.DamageType);
                var perHit = DamageResolutionRules.ResolveIncomingDamage(producer, raw, enemy.DamageType,
                    direct && DamageResolutionRules.ShouldHalveForFlying(enemy, producer), direct && enemy.IsHiding,
                    direct ? DamageResolutionRules.GetTargetDamageMultiplier(enemy, producer) : 1);
                total += perHit * Math.Max(1, enemy.EffectiveHitsPerAttack) * Math.Min(2, Math.Max(1, enemy.EffectiveMaxAttacksPerTurn));
                if (total >= producer.CurrentHp) return true;
            }
            return false;
        }

        // From the AI's turn, statuses that lapse at this turn's end do not stop the opponent's next attacks.
        internal static bool EnemyCanAttackNextTurn(BattleState state, OccupantState enemy)
        {
            if (enemy == null || !enemy.IsAlive || enemy.Attack <= 0 || enemy.IsUnderHuanShu) return false;
            if (enemy is BuildingState building && !building.CanAttackAsBuilding) return false;
            return state.ActivePlayerId == PlayerId.Player
                ? !enemy.CannotAttack
                : !enemy.IsSealbound && !enemy.IsDrained && enemy.StunTurnEndsRemaining <= 1 &&
                  enemy.FreezeTurnEndsRemaining <= 1 && enemy.ClosedDoorTurnEndsRemaining <= 1;
        }

        internal static double QuickOccupantValue(OccupantState occupant)
        {
            if (occupant is MasterState) return 25;
            var value = 12 + Math.Max(0, occupant.Attack) * 1.35 * Math.Max(1, occupant.EffectiveHitsPerAttack) *
                Math.Min(2, Math.Max(1, occupant.EffectiveMaxAttacksPerTurn)) + Math.Max(0, occupant.CurrentHp) * 0.55;
            if (IsResourceProducer(occupant)) value += ProducerSurvivalValue;
            else if (IsRangedThreat(occupant)) value += RangedSurvivalValue;
            return value;
        }

        internal double EnemyPiercingExposurePenalty(BattleState state, BoardState aiBoard)
        {
            double penalty = 0;
            for (var column = 0; column < BoardState.ColumnCount; column++)
            {
                var front = aiBoard.GetOccupant(new TileCoord(column, 0));
                var rear = aiBoard.GetOccupant(new TileCoord(column, 1));
                if (front == null || rear == null || !front.IsAlive || !rear.IsAlive) continue;
                // An attack on either row pierces into the other one.
                penalty += PiercedLoss(state, front, rear) + PiercedLoss(state, rear, front);
            }
            return penalty * 0.6;
        }

        private double PiercedLoss(BattleState state, OccupantState attacked, OccupantState pierced)
        {
            if (pierced.IsSealbound || pierced.IsInvincible) return 0;
            double worst = 0;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !AttackService.CanPierceFromTargetRow(enemy, attacked.Position.Row) ||
                    !EnemyCanAttackNextTurn(state, enemy) ||
                    !_targeting.CanTarget(state, PlayerId.Player, enemy.Position, attacked.Position)) continue;
                var raw = SpellPowerRules.ApplyCurrent(state, PlayerId.Player, enemy.Attack, enemy.DamageType);
                var damage = DamageResolutionRules.ResolveIncomingDamage(pierced, raw, enemy.DamageType,
                    DamageResolutionRules.ShouldHalveForFlying(enemy, pierced), false) *
                    Math.Max(1, enemy.EffectiveHitsPerAttack) * Math.Min(2, Math.Max(1, enemy.EffectiveMaxAttacksPerTurn));
                if (damage <= 0) continue;
                double loss;
                if (pierced is MasterState) loss = damage * 0.8;
                else if (damage >= pierced.CurrentHp && !pierced.CanTriggerEndure) loss = QuickOccupantValue(pierced);
                else loss = damage * 0.55;
                worst = Math.Max(worst, loss);
            }
            return worst;
        }

        // Same doom test as the wave loss below: a non-master occupant the blast kills outright.
        internal static bool IsDoomedByTimedBomb(OccupantState target, int physicalDamage)
        {
            if (target == null || target is MasterState || !target.IsAlive || !target.CanBeAffected || target.IsInvincible ||
                target.IsSealbound || target.IsDemonKingRevivalPending || target.CanTriggerEndure) return false;
            if (!target.EffectsSuppressed &&
                (DemonKingRules.IsDemonKing(target) || (target.CardId == PhoenixRules.CardId && !target.ReviveUsed))) return false;
            return DamageResolutionRules.ResolveIncomingDamage(target, physicalDamage, DamageType.Physical) >= target.CurrentHp;
        }

        private static double EvaluateTimedBombChainPressure(
            BattleState state,
            PlayerId casterOwner,
            BoardState? projectedAiBoard,
            int ownMasterExposureHp,
            int victimDoomDamage = 0)
        {
            var imminentDmg = 0;
            var soonDmg = 0;
            var distantDmg = 0;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.OwnerId != casterOwner || effect.EffectDamage <= 0 ||
                    effect.RemainingTriggers <= 0 || !string.Equals(effect.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal))
                    continue;
                var dmg = SpellPowerRules.ApplyCurrent(state, casterOwner, effect.EffectDamage, effect.EffectDamageType);
                if (effect.RemainingTriggers == 1) imminentDmg += dmg;
                else if (effect.RemainingTriggers == 2) soonDmg += dmg;
                else distantDmg += dmg;
            }
            if (imminentDmg == 0 && soonDmg == 0 && distantDmg == 0) return 0.0;

            var victimOwner = state.GetOpponent(casterOwner).Id;
            var victimBoard = state.GetBoard(victimOwner);
            var casterBoard = state.GetBoard(casterOwner);
            double total = 0.0;

            if (imminentDmg > 0)
            {
                total += ScoreTimedBombWave(victimBoard, casterBoard, victimOwner, casterOwner, imminentDmg, 1.0, projectedAiBoard, ownMasterExposureHp, victimDoomDamage);
            }
            if (soonDmg > 0)
            {
                total += ScoreTimedBombWave(victimBoard, casterBoard, victimOwner, casterOwner, imminentDmg + soonDmg, 0.45, projectedAiBoard, ownMasterExposureHp, victimDoomDamage)
                    - (imminentDmg > 0 ? ScoreTimedBombWave(victimBoard, casterBoard, victimOwner, casterOwner, imminentDmg, 0.45, projectedAiBoard, ownMasterExposureHp, victimDoomDamage) : 0.0);
            }
            if (distantDmg > 0)
            {
                foreach (var target in victimBoard.EnumerateOccupants())
                {
                    if (target == null || !target.CanBeAffected || !target.IsAlive || target.IsInvincible || target.IsSealbound) continue;
                    if (victimOwner == PlayerId.AI && !RemainsOnBoard(target, projectedAiBoard)) continue;
                    var resolved = DamageResolutionRules.ResolveIncomingDamage(target, distantDmg, DamageType.Physical);
                    var refHp = target is MasterState && victimOwner == PlayerId.AI ? ownMasterExposureHp : target.CurrentHp;
                    total += Math.Min(refHp, resolved) * 0.18;
                }
            }
            return total;
        }

        private static double ScoreTimedBombWave(
            BoardState victimBoard,
            BoardState casterBoard,
            PlayerId victimOwner,
            PlayerId casterOwner,
            int waveBombPhysicalDmg,
            double urgencyScale,
            BoardState? projectedAiBoard,
            int ownMasterExposureHp,
            int victimDoomDamage = 0)
        {
            // Simulate deterministic NuclearPowerPlant destruction chains triggered by this wave.
            var victimTotalDmg = waveBombPhysicalDmg;
            var casterCollateralDmg = 0;
            var triggeredMask = 0;
            for (var iter = 0; iter < 3; iter++)
            {
                var addedChain = 0;
                var idx = 0;
                foreach (var occ in victimBoard.EnumerateOccupants())
                {
                    idx++;
                    var bit = 1 << (idx & 30);
                    if ((triggeredMask & bit) != 0) continue;
                    if (occ == null || !occ.IsAlive || occ.IsInvincible || occ.IsSealbound || occ.IsDemonKingRevivalPending) continue;
                    if (victimOwner == PlayerId.AI && !RemainsOnBoard(occ, projectedAiBoard)) continue;
                    if (!OccupantDestructionService.HasActiveDestructionEffect(occ)) continue;
                    var resolved = DamageResolutionRules.ResolveIncomingDamage(occ, victimTotalDmg, DamageType.Physical);
                    if (resolved >= occ.CurrentHp)
                    {
                        triggeredMask |= bit;
                        addedChain += LegacyRules.GetAmount(occ.CardId);
                    }
                }
                if (casterCollateralDmg > 0)
                {
                    var cIdx = 12;
                    foreach (var occ in casterBoard.EnumerateOccupants())
                    {
                        cIdx++;
                        var bit = 1 << (cIdx & 30);
                        if ((triggeredMask & bit) != 0) continue;
                        if (occ == null || !occ.IsAlive || occ.IsInvincible || occ.IsSealbound || occ.IsDemonKingRevivalPending) continue;
                        if (casterOwner == PlayerId.AI && !RemainsOnBoard(occ, projectedAiBoard)) continue;
                        if (!OccupantDestructionService.HasActiveDestructionEffect(occ)) continue;
                        var resolved = DamageResolutionRules.ResolveIncomingDamage(occ, casterCollateralDmg, DamageType.Physical);
                        if (resolved >= occ.CurrentHp)
                        {
                            triggeredMask |= bit;
                            addedChain += LegacyRules.GetAmount(occ.CardId);
                        }
                    }
                }
                if (addedChain <= 0) break;
                victimTotalDmg += addedChain;
                casterCollateralDmg += addedChain;
            }

            var victimLoss = ScoreBoardWaveLoss(victimBoard, victimOwner, victimTotalDmg, victimTotalDmg > waveBombPhysicalDmg, projectedAiBoard, ownMasterExposureHp, victimDoomDamage);
            var casterLoss = casterCollateralDmg > 0
                ? ScoreBoardWaveLoss(casterBoard, casterOwner, casterCollateralDmg, true, projectedAiBoard, ownMasterExposureHp)
                : 0.0;
            return (victimLoss - casterLoss) * urgencyScale;
        }

        private static double ScoreBoardWaveLoss(
            BoardState targetBoard,
            PlayerId targetOwner,
            int totalPhysicalDmg,
            bool includesNuclearChain,
            BoardState? projectedAiBoard,
            int ownMasterExposureHp,
            int victimDoomDamage = 0)
        {
            double loss = 0.0;
            foreach (var target in targetBoard.EnumerateOccupants())
            {
                if (target == null || !target.CanBeAffected || !target.IsAlive || target.IsInvincible || target.IsSealbound || target.IsDemonKingRevivalPending)
                    continue;
                if (targetOwner == PlayerId.AI && !RemainsOnBoard(target, projectedAiBoard)) continue;
                // Its whole material value is already removed on the AI side; do not charge the loss twice.
                if (victimDoomDamage > 0 && IsDoomedByTimedBomb(target, victimDoomDamage)) continue;
                var resolved = DamageResolutionRules.ResolveIncomingDamage(target, totalPhysicalDmg, DamageType.Physical);
                if (resolved <= 0) continue;
                if (target is MasterState)
                {
                    var refHp = targetOwner == PlayerId.AI ? ownMasterExposureHp : Math.Max(1, target.CurrentHp);
                    var clamped = Math.Min(refHp, resolved);
                    loss += clamped * (0.42 + 16.0 / (Math.Max(1, refHp) + 15.0));
                    if (resolved >= refHp) loss += 140.0;
                    continue;
                }
                var revives = !target.EffectsSuppressed &&
                    (DemonKingRules.IsDemonKing(target) || (target.CardId == PhoenixRules.CardId && !target.ReviveUsed));
                var endures = target.CanTriggerEndure;
                if (!revives && !endures && resolved >= target.CurrentHp)
                {
                    // Unit/building is doomed before it can act on the victim's next turn.
                    loss += Math.Min(target.CurrentHp, resolved) * 0.65 +
                        (target.Attack >= 15 || IsResourceProducer(target) ? 18.0 : 8.0);
                    if (includesNuclearChain && OccupantDestructionService.HasActiveDestructionEffect(target))
                    {
                        loss += 20.0;
                    }
                }
                else
                {
                    loss += Math.Min(target.CurrentHp, resolved) * 0.22;
                }
            }
            return loss;
        }

        private static double ResourceValue(ResourceSet r)
        {
            return Currency(r.Gold, 4.0) + Currency(r.Mana, 3.0) + Currency(r.Qi, 3.0) + Currency(r.Power, 2.0);
        }
        private static double Currency(int amount, double weight) => weight * (Math.Min(12, amount) + Math.Max(0, amount - 12) * 0.2);
        private static double GainValue(ResourceSet r) => r.Mana * 3 + r.Qi * 3 + r.Power * 3 + r.Gold * 3.5;
    }
}
