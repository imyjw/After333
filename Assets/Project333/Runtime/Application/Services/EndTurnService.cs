using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Application.Services
{
    public sealed class EndTurnService
    {
        private const string BlueDragonCardId = "BlueDragon";
        private const string GreenDragonCardId = "GreenDragon";
        private const string RedDragonCardId = "RedDragon";
        private const int BlueDragonFreezeTurnEnds = 2;
        private const int GreenDragonHealAmount = 33;
        private const int RedDragonDamageAmount = 20;
        public const string RedDragonFlamesEffectId = "redDragonEndFlames";
        public const string BlueDragonIceBreathEffectId = "blueDragonEndIceBreath";

        public EndTurnService()
        {
        }

        public EndTurnService(Random random)
        {
            // Retain the seeded-constructor contract used by AI simulations; turn end has no random effects.
            if (random == null) throw new ArgumentNullException(nameof(random));
        }

        public void EndTurn(BattleState battleState)
        {
            if (battleState == null)
            {
                throw new ArgumentNullException(nameof(battleState));
            }

            if (battleState.IsEnded)
            {
                return;
            }

            if (battleState.Phase != PhaseType.Main)
            {
                throw new InvalidOperationException("자신의 턴에만 턴을 종료할 수 있습니다.");
            }

            battleState.GetPlayer(battleState.ActivePlayerId).Hand.RemoveTemporaryReplicates();

            // A local presenter may retain the preceding turn's consumed cue. Each
            // accepted EndTurn creates a new ordered set; never infer it from a snapshot.
            battleState.AreaSpellEffectEvents.RemoveAll(effect =>
                effect.EffectId == RedDragonFlamesEffectId ||
                effect.EffectId == BlueDragonIceBreathEffectId ||
                effect.EffectId == WhitePhosphorusGrenadeRules.TurnEndBurnEffectId);
            battleState.ClearPersistentTriggerEvents();
            var endingPlayerId = battleState.ActivePlayerId;
            ResolveEndTurnOccupantEffects(battleState);
            if (!battleState.IsEnded)
            {
                ResolveWhitePhosphorusGrenadeEffects(battleState);
            }
            // Turn-end Magic effects still benefit; the next turn's damage must not.
            foreach (var effect in battleState.PersistentEffects)
            {
                if (effect.OwnerId == endingPlayerId &&
                    (string.Equals(effect.EffectId, MagicAmplificationCircleRules.EffectId, StringComparison.Ordinal) ||
                     string.Equals(effect.EffectId, ManaPotionRules.EffectId, StringComparison.Ordinal)))
                    effect.Expire();
            }
            if (battleState.IsEnded)
            {
                return;
            }

            battleState.ResolveInvincibleTurnEnd(endingPlayerId);
            ResolveActionDebuffsTurnEnd(battleState, battleState.PlayerBoard);
            ResolveActionDebuffsTurnEnd(battleState, battleState.AIBoard);
            battleState.SetPhase(PhaseType.TurnEnd);
            battleState.StartNextTurn(GetNextPlayerId(endingPlayerId));
        }

        private static void ResolveActionDebuffsTurnEnd(BattleState battleState, BoardState board)
        {
            foreach (var occupant in board.EnumerateOccupants())
            {
                var closedDoorBefore = occupant.ClosedDoorTurnEndsRemaining;
                occupant.ResolveActionDebuffsTurnEnd();
                if (closedDoorBefore > 0 && occupant.ClosedDoorTurnEndsRemaining < closedDoorBefore &&
                    ClosedDoorTrainingRules.TryGetTurnEndsProgress(
                        occupant.ClosedDoorTurnEndsRemaining,
                        out var triggerIndex))
                {
                    battleState.RecordPersistentTriggerEvent(new BattlePersistentTriggerEvent(
                        ClosedDoorTrainingRules.CardId,
                        occupant.OwnerId,
                        triggerIndex,
                        ClosedDoorTrainingRules.TurnEnds,
                        isTurnEnd: true));
                }
            }
        }

        private static void ResolveEndTurnOccupantEffects(BattleState battleState)
        {
            var activePlayerId = battleState.ActivePlayerId;
            var activeBoard = battleState.GetBoard(activePlayerId);
            var effectSources = new List<OccupantState>(activeBoard.EnumerateOccupants());

            foreach (var occupant in effectSources)
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                if (occupant == null ||
                    occupant.EffectsSuppressed ||
                    activeBoard.GetOccupant(occupant.Position) != occupant)
                {
                    continue;
                }

                switch (occupant.CardId)
                {
                    case BlueDragonCardId:
                        ResolveBlueDragonEffect(battleState, activePlayerId, occupant);
                        break;

                    case GreenDragonCardId:
                        ResolveDragonHealEffect(
                            battleState,
                            activePlayerId,
                            occupant,
                            BattleValueChangeCause.GreenDragon,
                            GreenDragonCardId);
                        break;

                    case RedDragonCardId:
                        ResolveRedDragonEffect(battleState, activePlayerId, occupant);
                        break;

                    case GaebangBranchRules.CardId:
                        ResolveGaebangBranchEffect(battleState, activePlayerId);
                        break;
                }

                if (!battleState.IsEnded &&
                    occupant.NanoMachineHealAmount > 0 &&
                    !occupant.EffectsSuppressed &&
                    occupant.CurrentHp > 0 &&
                    activeBoard.GetOccupant(occupant.Position) == occupant)
                {
                    BattleValuePopupRecorder.HealAndRecord(
                        battleState,
                        occupant,
                        occupant.NanoMachineHealAmount,
                        BattleValueChangeCause.Spell,
                        activePlayerId,
                        occupant.RuntimeId,
                        NanoMachineRules.CardId);
                }
            }
        }

        private static void ResolveGaebangBranchEffect(BattleState battleState, PlayerId ownerId)
        {
            var owner = battleState.GetPlayer(ownerId);
            if (owner.Resources.Gold != 0)
            {
                return;
            }

            BattleDrawService.DrawCards(
                owner,
                battleState,
                GaebangBranchRules.DrawCount,
                GaebangBranchRules.CardId);
        }

        private static void ResolveBlueDragonEffect(
            BattleState battleState,
            PlayerId ownerId,
            OccupantState source)
        {
            var opponentBoard = battleState.GetOpponentBoard(ownerId);
            // Mirrored boards face across opposite column indices: Player col 0 <-> Opponent col 4, etc.
            var facingColumn = BoardState.ColumnCount - 1 - source.Position.Column;
            var frozenAny = false;
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var target = opponentBoard.GetOccupant(new TileCoord(facingColumn, row));
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                target.ApplyFreeze(BlueDragonFreezeTurnEnds);
                frozenAny = true;
            }

            if (frozenAny)
            {
                battleState.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                    BlueDragonIceBreathEffectId,
                    BlueDragonCardId,
                    ownerId,
                    battleState.GetOpponent(ownerId).Id,
                    new[] { new TileCoord(facingColumn, 0), new TileCoord(facingColumn, 1) },
                    battleState.ValuePopupEvents.Count));
            }
        }

        private static void ResolveDragonHealEffect(
            BattleState battleState,
            PlayerId ownerId,
            OccupantState source,
            BattleValueChangeCause cause,
            string sourceCardId)
        {
            var alliedBoard = battleState.GetBoard(ownerId);
            foreach (var occupant in alliedBoard.EnumerateOccupants())
            {
                if (occupant.Kind == OccupantKind.Building ||
                    occupant.CurrentHp <= 0 ||
                    occupant.IsSealbound)
                {
                    continue;
                }

                BattleValuePopupRecorder.HealAndRecord(
                    battleState,
                    occupant,
                    GreenDragonHealAmount,
                    cause,
                    ownerId,
                    source?.RuntimeId,
                    sourceCardId);
            }
        }

        private static void ResolveRedDragonEffect(
            BattleState battleState,
            PlayerId ownerId,
            OccupantState source)
        {
            var enemyBoard = battleState.GetOpponentBoard(ownerId);
            var damagedOccupants = new List<OccupantState>(enemyBoard.EnumerateOccupants());
            var damage = SpellPowerRules.ApplyCurrent(battleState, ownerId, RedDragonDamageAmount, DamageType.Magic);
            var targetCoords = new List<TileCoord>(BoardState.ColumnCount * BoardState.RowCount);
            for (var row = 0; row < BoardState.RowCount; row++)
            for (var column = 0; column < BoardState.ColumnCount; column++)
                targetCoords.Add(new TileCoord(column, row));
            // Presentation-only activation precedes the existing damage packets,
            // including empty or fully protected fields and separate Dragon sources.
            battleState.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                RedDragonFlamesEffectId, RedDragonCardId, ownerId,
                battleState.GetOpponent(ownerId).Id, targetCoords, battleState.ValuePopupEvents.Count));

            foreach (var occupant in damagedOccupants)
            {
                if (enemyBoard.GetOccupant(occupant.Position) != occupant)
                {
                    continue;
                }

                if (occupant.IsSealbound)
                {
                    continue;
                }

                var actualDamage = DamageResolutionRules.ApplyEffectDamage(
                    occupant,
                    damage,
                    DamageType.Magic);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    occupant,
                    actualDamage,
                    BattleValueChangeCause.RedDragon,
                    DamageType.Magic,
                    ownerId,
                    source?.RuntimeId,
                    RedDragonCardId);
            }

            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private static void ResolveWhitePhosphorusGrenadeEffects(BattleState battleState)
        {
            var activeEffects = new List<Project333.Runtime.Domain.Effects.PersistentEffectState>();
            foreach (var effect in battleState.PersistentEffects)
            {
                if (effect != null &&
                    !effect.IsExpired &&
                    effect.RemainingTriggers > 0 &&
                    string.Equals(effect.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal))
                {
                    activeEffects.Add(effect);
                }
            }

            foreach (var effect in activeEffects)
            {
                if (battleState.IsEnded)
                {
                    return;
                }

                var startColumn = effect.TargetStartColumn;
                if (startColumn < 0 || startColumn > WhitePhosphorusGrenadeRules.MaxStartColumn)
                {
                    effect.ResolveTrigger();
                    continue;
                }

                var targetOwnerId = effect.TargetsOwnerBoard
                    ? effect.OwnerId
                    : battleState.GetOpponent(effect.OwnerId).Id;
                var targetBoard = battleState.GetBoard(targetOwnerId);
                var targetCoords = new List<TileCoord>(WhitePhosphorusGrenadeRules.AreaWidth * BoardState.RowCount);
                for (var row = 0; row < BoardState.RowCount; row++)
                for (var column = startColumn; column < startColumn + WhitePhosphorusGrenadeRules.AreaWidth; column++)
                    targetCoords.Add(new TileCoord(column, row));

                battleState.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                    WhitePhosphorusGrenadeRules.TurnEndBurnEffectId,
                    WhitePhosphorusGrenadeRules.CardId,
                    effect.OwnerId,
                    targetOwnerId,
                    targetCoords,
                    battleState.ValuePopupEvents.Count));

                var occupants = new List<OccupantState>();
                foreach (var coord in targetCoords)
                {
                    var occupant = targetBoard.GetOccupant(coord);
                    if (occupant != null && occupant.IsAlive && !occupant.IsSealbound)
                    {
                        occupants.Add(occupant);
                    }
                }

                var popupStartIndex = battleState.ValuePopupEvents.Count;
                foreach (var occupant in occupants)
                {
                    if (targetBoard.GetOccupant(occupant.Position) != occupant || occupant.IsSealbound || !occupant.IsAlive)
                    {
                        continue;
                    }

                    var actualDamage = DamageResolutionRules.ApplyEffectDamage(
                        occupant,
                        effect.EffectDamage,
                        DamageType.Physical);
                    BattleValuePopupRecorder.RecordDamage(
                        battleState,
                        occupant,
                        actualDamage,
                        BattleValueChangeCause.Spell,
                        DamageType.Physical,
                        effect.OwnerId,
                        null,
                        WhitePhosphorusGrenadeRules.CardId);
                }

                effect.ResolveTrigger();
                var popupEndIndex = battleState.ValuePopupEvents.Count;
                BattleValuePopupRecorder.AssignTriggerProgress(battleState, popupStartIndex,
                    popupEndIndex, effect.TotalTriggers, effect.RemainingTriggers);
                BattleValuePopupRecorder.RecordTriggerFallbackIfNoDamageLogged(battleState, popupStartIndex,
                    popupEndIndex, WhitePhosphorusGrenadeRules.CardId, effect.OwnerId, effect.TotalTriggers,
                    effect.RemainingTriggers, isTurnEnd: true);
                OccupantDestructionService.ResolveDefeatedOccupants(battleState);
            }
        }

        private static PlayerId GetNextPlayerId(PlayerId currentPlayerId)
        {
            return currentPlayerId == PlayerId.Player
                ? PlayerId.AI
                : PlayerId.Player;
        }

    }
}
