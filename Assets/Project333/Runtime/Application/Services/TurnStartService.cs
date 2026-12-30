using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    public sealed class TurnStartService
    {
        private const int BaseDrawCount = 1;
        private const int BaseGoldGain = 3;
        private const string CheonraJimangEffectId = "cheonra_jimang";
        private const string FirewallEffectId = "firewall";

        private static readonly object SharedRandomLock = new object();
        private static readonly Random SharedRandom = new Random();

        private readonly ScienceUpkeepService _scienceUpkeepService;
        private readonly RobotFactoryService _robotFactoryService;
        private readonly Func<int, int, int> _randomRange;

        public TurnStartService()
            : this(
                new ScienceUpkeepService(),
                new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())))
        {
        }

        public TurnStartService(ScienceUpkeepService scienceUpkeepService)
            : this(
                scienceUpkeepService,
                new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())))
        {
        }

        public TurnStartService(ICardDefinitionProvider cardDefinitionProvider)
            : this(new ScienceUpkeepService(), new RobotFactoryService(cardDefinitionProvider))
        {
        }

        public TurnStartService(
            ScienceUpkeepService scienceUpkeepService,
            RobotFactoryService robotFactoryService,
            Func<int, int, int> randomRange = null)
        {
            _scienceUpkeepService = scienceUpkeepService ?? throw new ArgumentNullException(nameof(scienceUpkeepService));
            _robotFactoryService = robotFactoryService ?? throw new ArgumentNullException(nameof(robotFactoryService));
            _randomRange = randomRange ?? NextSharedRandom;
        }

        private static int NextSharedRandom(int minInclusive, int maxExclusive)
        {
            lock (SharedRandomLock)
            {
                return SharedRandom.Next(minInclusive, maxExclusive);
            }
        }

        public void ResolveTurnStart(BattleState battleState)
        {
            if (battleState == null)
            {
                throw new ArgumentNullException(nameof(battleState));
            }

            if (battleState.Phase != PhaseType.TurnStart)
            {
                throw new InvalidOperationException("Turn start can only be resolved during the TurnStart phase.");
            }

            if (battleState.IsEnded)
            {
                return;
            }

            battleState.ClearCardGenerationEvents();
            battleState.ClearResourceChangeEvents();
            battleState.ClearWeaponEvents();
            battleState.ClearForcedAttackSteps();
            // The online flow serializes EndTurn and the following TurnStart together.
            // Preserve its pending Dragon activation until the event exporter consumes it.
            battleState.AreaSpellEffectEvents.RemoveAll(effect =>
                effect.EffectId != EndTurnService.RedDragonFlamesEffectId &&
                effect.EffectId != EndTurnService.BlueDragonIceBreathEffectId &&
                effect.EffectId != WhitePhosphorusGrenadeRules.TurnEndBurnEffectId);
            battleState.PersistentTriggerEvents.RemoveAll(trigger => trigger == null || !trigger.IsTurnEnd);
            battleState.ClearTimedBombCountdownEvents();

            var activePlayer = battleState.GetPlayer(battleState.ActivePlayerId);

            // Refresh readiness and grant base Gold even if a later start effect ends the battle.
            RefreshTurnStartState(battleState);
            GainBaseResources(battleState, activePlayer);

            // Direct destruction precedes persistent damage, regardless of their cast order.
            ResolveDestructionEffects(battleState);
            if (!battleState.IsEnded)
            {
                ResolveFallout(battleState);
                if (!battleState.IsEnded) ResolvePersistentDamageEffects(battleState);
            }

            // Only survivors produce resources; grants still precede Power/Gold upkeep.
            if (!battleState.IsEnded)
            {
                GainOccupantResources(battleState);
            }

            if (!battleState.IsEnded)
            {
                _scienceUpkeepService.ResolveUpkeep(battleState);
                OccupantDestructionService.ResolveDefeatedOccupants(battleState);
            }

            if (!battleState.IsEnded)
            {
                _robotFactoryService.Resolve(battleState);
            }

            if (!battleState.IsEnded)
            {
                BattleDrawService.DrawCards(activePlayer, battleState, BaseDrawCount);
                ResolveScoutDroneTurnStartDraws(battleState, activePlayer);
            }

            if (!battleState.IsEnded)
            {
                ResolveSealboundOwnerTurnStarts(battleState);
                OccupantDestructionService.ResolveDefeatedOccupants(battleState);
                if (!battleState.IsEnded) battleState.SetPhase(PhaseType.Main);
            }
        }

        private static void ResolveScoutDroneTurnStartDraws(BattleState battleState, PlayerState activePlayer)
        {
            var board = battleState.GetBoard(activePlayer.Id);
            if (board == null)
            {
                return;
            }

            foreach (var occupant in board.EnumerateOccupants())
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                if (ScoutDroneRules.CanTriggerTurnStartDraw(occupant))
                {
                    BattleDrawService.DrawCards(
                        activePlayer,
                        battleState,
                        ScoutDroneRules.TurnStartDrawCount,
                        ScoutDroneRules.CardId);
                }
                else if (FlyingEyeRules.CanTriggerTurnStartDraw(occupant))
                {
                    // 플라잉 아이 (2026-12-02): same timing, order and suppression as ScoutDrone.
                    BattleDrawService.DrawCards(
                        activePlayer,
                        battleState,
                        FlyingEyeRules.TurnStartDrawCount,
                        FlyingEyeRules.CardId);
                }
                else if (FlyingEyesRules.CanTriggerTurnStartDraw(occupant))
                {
                    // 플라잉 아이즈 (2026-12-02): draws 2 at the same timing.
                    BattleDrawService.DrawCards(
                        activePlayer,
                        battleState,
                        FlyingEyesRules.TurnStartDrawCount,
                        FlyingEyesRules.CardId);
                }
            }
        }

        private static void ResolveDestructionEffects(BattleState battleState)
        {
            var snapshot = new List<PersistentEffectState>(battleState.PersistentEffects);
            foreach (var persistentEffect in snapshot)
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                if (persistentEffect.IsExpired)
                {
                    continue;
                }

                if (persistentEffect.OwnerId == battleState.ActivePlayerId &&
                    string.Equals(persistentEffect.EffectId, CheonraJimangEffectId, StringComparison.Ordinal))
                {
                    ResolveCheonraJimang(battleState, persistentEffect);
                }
            }
        }

        private static void ResolveTimedBomb(BattleState battleState, PersistentEffectState effect, int effectIndex)
        {
            if (effect.RemainingTriggers <= 0)
            {
                effect.Expire();
                return;
            }

            var remainingTriggersBefore = effect.RemainingTriggers;
            var valuePopupEventIndex = battleState.ValuePopupEvents.Count;
            if (effect.RemainingTriggers > 1)
            {
                effect.ResolveTrigger();
                battleState.RecordTimedBombCountdown(new BattleTimedBombCountdownEvent(effectIndex,
                    effect.SourceCardId, effect.OwnerId, battleState.GetOpponent(effect.OwnerId).Id,
                    remainingTriggersBefore, effect.RemainingTriggers, valuePopupEventIndex, valuePopupEventIndex,
                    effect.TotalTriggers));
                return;
            }

            var targetPlayer = battleState.GetOpponent(effect.OwnerId);
            var targetBoard = battleState.GetBoard(targetPlayer.Id);
            var targets = new List<OccupantState>(targetBoard.EnumerateOccupants());
            var resolvedEffectDamage = SpellPowerRules.ApplyCurrent(
                battleState, effect.OwnerId, effect.EffectDamage, effect.EffectDamageType);

            foreach (var target in targets)
            {
                if (target.IsSealbound || targetBoard.GetOccupant(target.Position) != target)
                {
                    continue;
                }

                var actualDamage = DamageResolutionRules.ApplyEffectDamage(
                    target,
                    resolvedEffectDamage,
                    effect.EffectDamageType);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    target,
                    actualDamage,
                    BattleValueChangeCause.Spell,
                    effect.EffectDamageType,
                    effect.OwnerId,
                    sourceCardId: effect.SourceCardId);
            }

            effect.ResolveTrigger();
            var valuePopupEventEndIndex = battleState.ValuePopupEvents.Count;
            BattleValuePopupRecorder.AssignTriggerProgress(battleState, valuePopupEventIndex,
                valuePopupEventEndIndex, effect.TotalTriggers, effect.RemainingTriggers);
            BattleValuePopupRecorder.RecordTriggerFallbackIfNoDamageLogged(battleState, valuePopupEventIndex,
                valuePopupEventEndIndex, effect.SourceCardId, effect.OwnerId, effect.TotalTriggers,
                effect.RemainingTriggers, isTurnEnd: false);
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
            battleState.RecordTimedBombCountdown(new BattleTimedBombCountdownEvent(effectIndex,
                effect.SourceCardId, effect.OwnerId, targetPlayer.Id, remainingTriggersBefore,
                effect.RemainingTriggers, valuePopupEventIndex, valuePopupEventEndIndex,
                effect.TotalTriggers));
        }

        private static void ResolveCheonraJimang(BattleState battleState, PersistentEffectState persistentEffect)
        {
            if (!string.IsNullOrWhiteSpace(persistentEffect.TargetRuntimeId) &&
                TryFindOccupantByRuntimeId(battleState.PlayerBoard, persistentEffect.TargetRuntimeId, out var playerTarget))
            {
                if (!playerTarget.IsSealbound)
                {
                    OccupantDestructionService.DestroyOccupant(
                        battleState,
                        PlayerId.Player,
                        playerTarget);
                }
            }
            else if (!string.IsNullOrWhiteSpace(persistentEffect.TargetRuntimeId) &&
                     TryFindOccupantByRuntimeId(battleState.AIBoard, persistentEffect.TargetRuntimeId, out var aiTarget))
            {
                if (!aiTarget.IsSealbound)
                {
                    OccupantDestructionService.DestroyOccupant(
                        battleState,
                        PlayerId.AI,
                        aiTarget);
                }
            }

            persistentEffect.Expire();
        }

        private static bool TryFindOccupantByRuntimeId(BoardState boardState, string runtimeId, out OccupantState occupant)
        {
            foreach (var candidate in boardState.EnumerateOccupants())
            {
                if (candidate.RuntimeId == runtimeId)
                {
                    occupant = candidate;
                    return true;
                }
            }

            occupant = null;
            return false;
        }

        private static void ResolveFallout(BattleState battleState)
        {
            // Aggregate stacks into one fixed-damage packet; both boards tick on every turn start.
            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
            {
                foreach (var occupant in battleState.GetBoard(owner).EnumerateOccupants())
                {
                    if (!occupant.IsFalloutTarget || !occupant.IsAlive || occupant.IsSealbound || occupant.FalloutStacks <= 0) continue;
                    var damage = (int)Math.Min(int.MaxValue, (long)occupant.FalloutStacks * NuclearRules.FalloutDamage);
                    var actual = DamageResolutionRules.ApplyEffectDamage(occupant, damage, DamageType.Fixed);
                    BattleValuePopupRecorder.RecordDamage(battleState, occupant, actual, BattleValueChangeCause.Fallout,
                        DamageType.Fixed, sourceCardId: NuclearRules.CardId);
                }
            }
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private static void ResolvePersistentDamageEffects(BattleState battleState)
        {
            var effects = new List<PersistentEffectState>(battleState.PersistentEffects);
            // Timers precede tile hazards, preserving their existing relative priority.
            // Keep the original persistent-list index for the online countdown presentation.
            for (var effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                var effect = effects[effectIndex];
                if (effect != null && !effect.IsExpired &&
                    string.Equals(effect.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal))
                {
                    ResolveTimedBomb(battleState, effect, effectIndex);
                }
            }

            foreach (var effect in effects)
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                if (effect == null || effect.IsExpired || effect.RemainingTriggers <= 0)
                {
                    continue;
                }

                if (string.Equals(effect.EffectId, FirewallEffectId, StringComparison.Ordinal))
                {
                    ResolveFirewallEffect(battleState, effect);
                }
                else if (string.Equals(effect.EffectId, BiochemicalBombRules.EffectId, StringComparison.Ordinal))
                {
                    ResolveBiochemicalBombEffect(battleState, effect);
                }
            }
        }

        private static void ResolveFirewallEffect(BattleState battleState, PersistentEffectState effect)
        {
            FirewallEffectService.Apply(battleState, effect, isTurnStart: true);
        }

        private static void ResolveBiochemicalBombEffect(
            BattleState battleState,
            PersistentEffectState effect)
        {
            if (effect.TargetStartColumn != BiochemicalBombRules.LeftAreaStartColumn &&
                effect.TargetStartColumn != BiochemicalBombRules.RightAreaStartColumn)
            {
                effect.Expire();
                return;
            }

            var targetPlayer = battleState.GetOpponent(effect.OwnerId);
            var targetBoard = battleState.GetBoard(targetPlayer.Id);
            var resolvedEffectDamage = SpellPowerRules.ApplyCurrent(battleState, effect.OwnerId, effect.EffectDamage, effect.EffectDamageType);
            var targets = new List<OccupantState>();
            var targetCoords = new List<TileCoord>(BiochemicalBombRules.AreaWidth * BoardState.RowCount);
            for (var column = effect.TargetStartColumn;
                 column < effect.TargetStartColumn + BiochemicalBombRules.AreaWidth;
                 column++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var targetCoord = new TileCoord(column, row);
                    targetCoords.Add(targetCoord);
                    var target = targetBoard.GetOccupant(targetCoord);
                    if (target != null)
                    {
                        targets.Add(target);
                    }
                }
            }

            battleState.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                BiochemicalBombRules.EffectId,
                effect.SourceCardId,
                effect.OwnerId,
                targetPlayer.Id,
                targetCoords,
                battleState.ValuePopupEvents.Count));

            var popupStartIndex = battleState.ValuePopupEvents.Count;
            foreach (var target in targets)
            {
                if (target.IsSealbound || targetBoard.GetOccupant(target.Position) != target)
                {
                    continue;
                }

                var actualDamage = DamageResolutionRules.ApplyEffectDamage(
                    target,
                    resolvedEffectDamage,
                    effect.EffectDamageType);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    target,
                    actualDamage,
                    BattleValueChangeCause.BiochemicalBomb,
                    effect.EffectDamageType,
                    effect.OwnerId,
                    sourceCardId: effect.SourceCardId);
            }

            effect.ResolveTrigger();
            var popupEndIndex = battleState.ValuePopupEvents.Count;
            BattleValuePopupRecorder.AssignTriggerProgress(battleState, popupStartIndex,
                popupEndIndex, effect.TotalTriggers, effect.RemainingTriggers);
            BattleValuePopupRecorder.RecordTriggerFallbackIfNoDamageLogged(battleState, popupStartIndex,
                popupEndIndex, effect.SourceCardId, effect.OwnerId, effect.TotalTriggers,
                effect.RemainingTriggers, isTurnEnd: false);
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private static void RefreshTurnStartState(BattleState battleState)
        {
            var activeBoard = battleState.GetBoard(battleState.ActivePlayerId);

            foreach (var occupant in activeBoard.EnumerateOccupants())
            {
                occupant.WasSummonedThisTurn = false;
                if (occupant.IsSealbound)
                {
                    occupant.HasSummoningSickness = true;
                    occupant.RemainingAttacksThisTurn = 0;
                    continue;
                }

                occupant.HasSummoningSickness = false;
                occupant.RemainingAttacksThisTurn = occupant.EffectiveMaxAttacksPerTurn;
            }
        }

        private static void ResolveSealboundOwnerTurnStarts(BattleState battleState)
        {
            ResolveDemonKingRevivalTurnStarts(battleState, battleState.PlayerBoard);
            ResolveDemonKingRevivalTurnStarts(battleState, battleState.AIBoard);

            var activeBoard = battleState.GetBoard(battleState.ActivePlayerId);
            for (var column = 0; column < BoardState.ColumnCount; column++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var occupant = activeBoard.GetOccupant(new TileCoord(column, row));
                    if (occupant?.IsDemonKingRevivalPending != true)
                    {
                        occupant?.ResolveSealboundOwnerTurnStart();
                    }
                }
            }
        }

        private static void ResolveDemonKingRevivalTurnStarts(
            BattleState battleState,
            BoardState board)
        {
            for (var column = 0; column < BoardState.ColumnCount; column++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var occupant = board.GetOccupant(new TileCoord(column, row));
                    occupant?.ResolveDemonKingRevivalTurnStart(
                        battleState.ActivePlayerId,
                        battleState.TurnNumber);
                }
            }
        }

        private static void GainBaseResources(BattleState battleState, PlayerState playerState)
        {
            // Opening Gold is already assigned during battle setup; neither first turn adds base Gold.
            var goldGain = battleState.TurnNumber <= 2 ? 0 : BaseGoldGain;
            playerState.Resources.Add(new ResourceSet(
                mana: 0,
                qi: 0,
                power: 0,
                gold: goldGain));
        }

        private void GainOccupantResources(BattleState battleState)
        {
            var activePlayer = battleState.GetPlayer(battleState.ActivePlayerId);
            var activeBoard = battleState.GetBoard(battleState.ActivePlayerId);

            foreach (var occupant in activeBoard.EnumerateOccupants())
            {
                if (!occupant.IsAlive || occupant.EffectsSuppressed)
                {
                    continue;
                }

                if (string.Equals(occupant.CardId, RandomMachineRules.CardId, StringComparison.Ordinal))
                {
                    var roll = _randomRange(0, RandomMachineRules.TotalWeight);
                    var outcome = RandomMachineRules.ResolveOutcome(roll);
                    var randomGain = RandomMachineRules.CreateResourceGain(outcome);
                    activePlayer.Resources.Add(randomGain);
                    battleState.RecordResourceChange(new BattleResourceChangeEvent(
                        activePlayer.Id,
                        occupant.CardId,
                        gained: randomGain));
                    battleState.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                        RandomMachineRules.ToOutcomeToken(outcome),
                        occupant.CardId,
                        occupant.OwnerId,
                        occupant.OwnerId,
                        new[] { occupant.Position },
                        battleState.ValuePopupEvents.Count));
                    continue;
                }

                if (occupant.Kind == OccupantKind.Master && occupant.IsInClosedDoorTraining)
                {
                    // 폐관수련: 생산:기+2 at each of the owner's turn starts while it lasts.
                    var trainingGain = new ResourceSet(0, ClosedDoorTrainingRules.TurnStartQiGain, 0, 0);
                    activePlayer.Resources.Add(trainingGain);
                    var trainingEvent = new BattleResourceChangeEvent(
                        activePlayer.Id,
                        ClosedDoorTrainingRules.CardId,
                        gained: trainingGain);
                    if (ClosedDoorTrainingRules.TryGetTurnEndsProgress(
                            occupant.ClosedDoorTurnEndsRemaining, out var turnEndsElapsed))
                    {
                        // User decision 2026-12-04: shown as "(elapsed turn ends/7)" (2/7, 4/7, 6/7).
                        trainingEvent.WithTriggerProgress(turnEndsElapsed, ClosedDoorTrainingRules.TurnEnds);
                    }

                    battleState.RecordResourceChange(trainingEvent);
                }

                if (!HasAnyResourceGain(occupant.TurnStartResourceGain))
                {
                    continue;
                }

                var resourceGain = occupant.TurnStartResourceGain.Clone();
                activePlayer.Resources.Add(resourceGain);
                battleState.RecordResourceChange(new BattleResourceChangeEvent(
                    activePlayer.Id,
                    occupant.CardId,
                    gained: resourceGain));
            }

            foreach (var persistentEffect in battleState.PersistentEffects)
            {
                if (persistentEffect.IsExpired || persistentEffect.OwnerId != battleState.ActivePlayerId)
                {
                    continue;
                }

                if (HasAnyResourceGain(persistentEffect.TurnStartResourceGain))
                {
                    var resourceGain = persistentEffect.TurnStartResourceGain.Clone();
                    activePlayer.Resources.Add(resourceGain);
                    var resourceEvent = new BattleResourceChangeEvent(
                        activePlayer.Id,
                        persistentEffect.SourceCardId,
                        gained: resourceGain);
                    // This start consumes one of the remaining owner turn starts (resolved just below).
                    if (TriggerProgress.TryResolve(persistentEffect.TotalTriggers,
                            persistentEffect.OwnerTurnStartsRemaining - 1, out var triggerIndex))
                    {
                        resourceEvent.WithTriggerProgress(triggerIndex, persistentEffect.TotalTriggers);
                    }

                    battleState.RecordResourceChange(resourceEvent);
                }

                persistentEffect.ResolveOwnerTurnStart();
            }
        }

        private static bool HasAnyResourceGain(ResourceSet resourceSet)
        {
            return resourceSet.Mana > 0 ||
                   resourceSet.Qi > 0 ||
                   resourceSet.Power > 0 ||
                   resourceSet.Gold > 0;
        }
    }
}
