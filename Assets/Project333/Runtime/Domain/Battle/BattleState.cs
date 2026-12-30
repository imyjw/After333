using System.Collections.Generic;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Battle
{
    public sealed class BattleState
    {
        public BattleState(
            PlayerState player,
            PlayerState ai,
            BoardState playerBoard,
            BoardState aiBoard)
        {
            Player = player;
            AI = ai;
            PlayerBoard = playerBoard;
            AIBoard = aiBoard;
            PlayerBoard.BindOwnerResources(Player.Resources, AI.Resources);
            AIBoard.BindOwnerResources(Player.Resources, AI.Resources);
            PersistentEffects = new List<PersistentEffectState>();
            ArmedTraps = new List<ArmedTrapState>();
            TrapEvents = new List<BattleTrapEvent>();
            WeaponEvents = new List<BattleWeaponEvent>();
            ForcedAttackSteps = new List<BattleForcedAttackStep>();
            ValuePopupEvents = new List<BattleValuePopupEvent>();
            CardDrawEvents = new List<BattleCardDrawEvent>();
            DiscardedDrawEvents = new List<BattleCardDrawEvent>();
            CardGenerationEvents = new List<BattleCardGenerationEvent>();
            ResourceChangeEvents = new List<BattleResourceChangeEvent>();
            AreaSpellEffectEvents = new List<BattleAreaSpellEffectEvent>();
            TimedBombCountdownEvents = new List<BattleTimedBombCountdownEvent>();
            PersistentTriggerEvents = new List<BattlePersistentTriggerEvent>();
            Counters = new BattleCounters();
            Result = new BattleResultState();
            Phase = PhaseType.BattleStart;
            ActivePlayerId = PlayerId.Player;
            TurnNumber = 0;
            SynchronizeOccupantTurnContext();
        }

        public int TurnNumber { get; private set; }

        public PlayerId ActivePlayerId { get; private set; }

        public PhaseType Phase { get; private set; }

        public BattleResultState Result { get; }

        public PlayerState Player { get; }

        public PlayerState AI { get; }

        public BoardState PlayerBoard { get; }

        public BoardState AIBoard { get; }

        public List<PersistentEffectState> PersistentEffects { get; }

        // Ordered private zone; opponent projections expose only HiddenTrapCount.
        public List<ArmedTrapState> ArmedTraps { get; }

        public List<BattleTrapEvent> TrapEvents { get; }

        public List<BattleWeaponEvent> WeaponEvents { get; }

        public List<BattleForcedAttackStep> ForcedAttackSteps { get; }

        public List<BattleValuePopupEvent> ValuePopupEvents { get; }

        public List<BattleCardDrawEvent> CardDrawEvents { get; }

        // Draws that found the hand full: the card left the deck and was discarded (user 2026-12-18,
        // CC-20261218-05). Kept apart from CardDrawEvents so no draw animation or draw count uses them.
        public List<BattleCardDrawEvent> DiscardedDrawEvents { get; }

        public List<BattleCardGenerationEvent> CardGenerationEvents { get; }

        public List<BattleResourceChangeEvent> ResourceChangeEvents { get; }

        public List<BattleAreaSpellEffectEvent> AreaSpellEffectEvents { get; }

        // Presentation-only events; persistent effect order remains the stable bomb identity.
        public List<BattleTimedBombCountdownEvent> TimedBombCountdownEvents { get; }

        // Authoritative fixed-count multi-trigger ticks that did not emit a damage log (or turn-end status ticks like ClosedDoorTraining).
        public List<BattlePersistentTriggerEvent> PersistentTriggerEvents { get; }

        public BattleCounters Counters { get; }

        public BattleAttackResolution LastAttackResolution { get; private set; }

        // Transient pre-trap presentation snapshot, never projected or persisted as battle truth.
        public OccupantState LastSummonedOccupant { get; private set; } = null!;
        public int LastSummonedAttack { get; private set; }

        public bool IsEnded => Result.HasResult;

        public int GetArmedTrapCount(PlayerId ownerId)
        {
            if (ownerId != PlayerId.Player && ownerId != PlayerId.AI)
                throw new System.ArgumentOutOfRangeException(nameof(ownerId));
            long count = GetPlayer(ownerId).HiddenTrapCount;
            foreach (var trap in ArmedTraps)
                if (trap != null && trap.OwnerId == ownerId) count++;
            return (int)System.Math.Min(int.MaxValue, count);
        }

        public PlayerState GetPlayer(PlayerId playerId)
        {
            return playerId == PlayerId.Player ? Player : AI;
        }

        public PlayerState GetOpponent(PlayerId playerId)
        {
            return playerId == PlayerId.Player ? AI : Player;
        }

        public BoardState GetBoard(PlayerId playerId)
        {
            return playerId == PlayerId.Player ? PlayerBoard : AIBoard;
        }

        public BoardState GetOpponentBoard(PlayerId playerId)
        {
            return playerId == PlayerId.Player ? AIBoard : PlayerBoard;
        }

        public void StartNextTurn(PlayerId activePlayerId)
        {
            ActivePlayerId = activePlayerId;
            TurnNumber += 1;
            Phase = PhaseType.TurnStart;
            SynchronizeOccupantTurnContext();
        }

        public void SetActivePlayer(PlayerId activePlayerId)
        {
            ActivePlayerId = activePlayerId;
            SynchronizeOccupantTurnContext();
        }

        public void SetPhase(PhaseType phase)
        {
            Phase = phase;
        }

        public void RestoreRuntimeState(int turnNumber, PlayerId activePlayerId, PhaseType phase)
        {
            TurnNumber = turnNumber < 0 ? 0 : turnNumber;
            ActivePlayerId = activePlayerId;
            Phase = phase;
            SynchronizeOccupantTurnContext();
        }

        public void ResolveInvincibleTurnEnd(PlayerId endingPlayerId)
        {
            ResolveInvincibleTurnEnd(PlayerBoard, endingPlayerId);
            ResolveInvincibleTurnEnd(AIBoard, endingPlayerId);
        }

        public void EndBattle(PlayerId winner)
        {
            Result.SetWinner(winner);
            Phase = PhaseType.Ended;
        }

        public void EndBattleAsDraw()
        {
            Result.SetDraw();
            Phase = PhaseType.Ended;
        }

        public void RecordSummonedOccupant(OccupantState occupant)
        {
            LastSummonedAttack = occupant?.Attack ?? 0;
            LastSummonedOccupant = occupant == null ? null! : occupant.CloneDetached();
        }

        public void ClearSummonedOccupant()
        {
            LastSummonedOccupant = null!;
            LastSummonedAttack = 0;
        }

        public void ClearTrapEvents() => TrapEvents.Clear();

        public void RecordTrapEvent(BattleTrapEvent trapEvent)
        {
            if (trapEvent != null) TrapEvents.Add(trapEvent);
        }

        public void ClearWeaponEvents() => WeaponEvents.Clear();

        public void RecordWeaponEvent(BattleWeaponEvent weaponEvent)
        {
            if (weaponEvent != null) WeaponEvents.Add(weaponEvent);
        }

        public void ClearForcedAttackSteps() => ForcedAttackSteps.Clear();

        public void RecordForcedAttackStep(BattleForcedAttackStep step)
        {
            if (step != null) ForcedAttackSteps.Add(step);
        }

        public void ClearValuePopupEvents()
        {
            ValuePopupEvents.Clear();
        }

        public void RecordAttackResolution(BattleAttackResolution resolution)
        {
            LastAttackResolution = resolution;
        }

        public void ClearAttackResolution()
        {
            LastAttackResolution = null;
        }

        public void ClearCardGenerationEvents()
        {
            CardGenerationEvents.Clear();
        }

        public void ClearCardDrawEvents()
        {
            CardDrawEvents.Clear();
        }

        public void RecordCardDraw(PlayerId ownerId)
        {
            RecordCardDraw(ownerId, string.Empty, string.Empty);
        }

        public void RecordCardDraw(PlayerId ownerId, string sourceCardId, string drawnCardId = "")
        {
            CardDrawEvents.Add(new BattleCardDrawEvent(ownerId, sourceCardId, drawnCardId));
        }

        public void RecordDiscardedDraw(PlayerId ownerId, string sourceCardId, string discardedCardId)
        {
            DiscardedDrawEvents.Add(new BattleCardDrawEvent(ownerId, sourceCardId, discardedCardId));
        }

        public void ClearDiscardedDrawEvents()
        {
            DiscardedDrawEvents.Clear();
        }

        public void RecordCardGeneration(BattleCardGenerationEvent generationEvent)
        {
            if (generationEvent != null)
            {
                CardGenerationEvents.Add(generationEvent);
            }
        }

        public void ClearResourceChangeEvents()
        {
            ResourceChangeEvents.Clear();
        }

        public void RecordResourceChange(BattleResourceChangeEvent resourceChangeEvent)
        {
            if (resourceChangeEvent != null)
            {
                ResourceChangeEvents.Add(resourceChangeEvent);
            }
        }

        public void ClearAreaSpellEffectEvents()
        {
            AreaSpellEffectEvents.Clear();
        }

        public void RecordAreaSpellEffect(BattleAreaSpellEffectEvent areaSpellEffectEvent)
        {
            if (areaSpellEffectEvent != null)
            {
                AreaSpellEffectEvents.Add(areaSpellEffectEvent);
            }
        }

        public void ClearTimedBombCountdownEvents() => TimedBombCountdownEvents.Clear();

        public void RecordTimedBombCountdown(BattleTimedBombCountdownEvent countdownEvent)
        {
            if (countdownEvent != null) TimedBombCountdownEvents.Add(countdownEvent);
        }

        public void ClearPersistentTriggerEvents() => PersistentTriggerEvents.Clear();

        public void RecordPersistentTriggerEvent(BattlePersistentTriggerEvent triggerEvent)
        {
            if (triggerEvent != null) PersistentTriggerEvents.Add(triggerEvent);
        }

        private void SynchronizeOccupantTurnContext()
        {
            SynchronizeOccupantTurnContext(PlayerBoard);
            SynchronizeOccupantTurnContext(AIBoard);
        }

        private void SynchronizeOccupantTurnContext(BoardState board)
        {
            foreach (var occupant in board.EnumerateOccupants())
            {
                occupant?.SetBattleTurnContext(ActivePlayerId, TurnNumber);
            }
        }

        private static void ResolveInvincibleTurnEnd(BoardState board, PlayerId endingPlayerId)
        {
            foreach (var occupant in board.EnumerateOccupants())
            {
                occupant?.ResolveInvincibleTurnEnd(endingPlayerId);
            }
        }
    }

    public sealed class BattleResourceChangeEvent
    {
        public BattleResourceChangeEvent(
            PlayerId ownerId,
            string sourceCardId,
            ResourceSet gained)
            : this(ownerId, sourceCardId, gained, new ResourceSet())
        {
        }

        public BattleResourceChangeEvent(
            PlayerId ownerId,
            string sourceCardId,
            ResourceSet gained,
            ResourceSet spent)
        {
            OwnerId = ownerId;
            SourceCardId = sourceCardId ?? string.Empty;
            Gained = gained == null
                ? throw new System.ArgumentNullException(nameof(gained))
                : gained.Clone();
            Spent = spent == null
                ? throw new System.ArgumentNullException(nameof(spent))
                : spent.Clone();
        }

        public PlayerId OwnerId { get; }

        public string SourceCardId { get; }

        public ResourceSet Gained { get; }

        public ResourceSet Spent { get; }

        // Fixed-count persistent resource effects (만년설삼, 초소형 발전기): "(n/total)" in the combat log.
        // 폐관수련 instead carries (remaining turn ends, 7). 0 = not part of such an effect (2026-12-03).
        public int TriggerIndex { get; private set; }

        public int TriggerCount { get; private set; }

        public BattleResourceChangeEvent WithTriggerProgress(int triggerIndex, int triggerCount)
        {
            if (triggerCount > 0 && triggerIndex >= 1 && triggerIndex <= triggerCount)
            {
                TriggerIndex = triggerIndex;
                TriggerCount = triggerCount;
            }

            return this;
        }
    }

    public sealed class BattleTimedBombCountdownEvent
    {
        public BattleTimedBombCountdownEvent(int effectIndex, string sourceCardId, PlayerId sourceOwnerId,
            PlayerId targetOwnerId, int remainingTriggersBefore, int remainingTriggersAfter, int valuePopupEventIndex,
            int valuePopupEventEndIndex = -1, int totalTriggers = 0)
        {
            TotalTriggers = totalTriggers < 0 ? 0 : totalTriggers;
            EffectIndex = effectIndex;
            SourceCardId = sourceCardId ?? string.Empty;
            SourceOwnerId = sourceOwnerId;
            TargetOwnerId = targetOwnerId;
            RemainingTriggersBefore = remainingTriggersBefore;
            RemainingTriggersAfter = remainingTriggersAfter;
            ValuePopupEventIndex = valuePopupEventIndex;
            ValuePopupEventEndIndex = valuePopupEventEndIndex < 0 ? valuePopupEventIndex : valuePopupEventEndIndex;
        }

        public int EffectIndex { get; }
        public string SourceCardId { get; }
        public PlayerId SourceOwnerId { get; }
        public PlayerId TargetOwnerId { get; }
        public int RemainingTriggersBefore { get; }
        public int RemainingTriggersAfter { get; }
        // Countdown length captured at cast; 0 = unknown (combat log shows no "(n/total)").
        public int TotalTriggers { get; }
        // Keeps each countdown before its own damage packets when several bombs resolve together.
        public int ValuePopupEventIndex { get; }
        // Exclusive raw-popup boundary; later upkeep, fallout and area effects are outside this bomb.
        public int ValuePopupEventEndIndex { get; }
    }

    public sealed class BattlePersistentTriggerEvent
    {
        public BattlePersistentTriggerEvent(
            string sourceCardId,
            PlayerId sourceOwnerId,
            int triggerIndex,
            int triggerCount,
            bool isTurnEnd)
        {
            SourceCardId = sourceCardId ?? string.Empty;
            SourceOwnerId = sourceOwnerId;
            TriggerIndex = triggerIndex;
            TriggerCount = triggerCount;
            IsTurnEnd = isTurnEnd;
        }

        public string SourceCardId { get; }
        public PlayerId SourceOwnerId { get; }
        public int TriggerIndex { get; }
        public int TriggerCount { get; }
        public bool IsTurnEnd { get; }
    }

    public sealed class BattleAreaSpellEffectEvent
    {
        public BattleAreaSpellEffectEvent(
            string effectId,
            string sourceCardId,
            PlayerId sourceOwnerId,
            PlayerId targetOwnerId,
            IEnumerable<TileCoord> targetCoords,
            int valuePopupEventIndex = 0)
        {
            EffectId = effectId ?? string.Empty;
            SourceCardId = sourceCardId ?? string.Empty;
            SourceOwnerId = sourceOwnerId;
            TargetOwnerId = targetOwnerId;
            TargetCoords = targetCoords == null
                ? throw new System.ArgumentNullException(nameof(targetCoords))
                : new List<TileCoord>(targetCoords);
            ValuePopupEventIndex = valuePopupEventIndex;
        }

        public string EffectId { get; }

        public string SourceCardId { get; }

        public PlayerId SourceOwnerId { get; }

        public PlayerId TargetOwnerId { get; }

        public IReadOnlyList<TileCoord> TargetCoords { get; }

        // The area cue belongs immediately before its first raw damage packet.
        public int ValuePopupEventIndex { get; }
    }

    public sealed class BattleAttackResolution
    {
        public BattleAttackResolution(
            PlayerId attackerOwnerId,
            TileCoord attackerCoord,
            string attackerRuntimeId,
            string attackerCardId,
            PlayerId declaredTargetOwnerId,
            TileCoord declaredTargetCoord,
            PlayerId resolvedTargetOwnerId,
            TileCoord resolvedTargetCoord,
            string resolvedTargetRuntimeId,
            string resolvedTargetCardId,
            bool wasHuanShuRedirected,
            bool wasCancelledByTrap = false,
            bool wasRedirectedByTrap = false)
        {
            AttackerOwnerId = attackerOwnerId;
            AttackerCoord = attackerCoord;
            AttackerRuntimeId = attackerRuntimeId ?? string.Empty;
            AttackerCardId = attackerCardId ?? string.Empty;
            DeclaredTargetOwnerId = declaredTargetOwnerId;
            DeclaredTargetCoord = declaredTargetCoord;
            ResolvedTargetOwnerId = resolvedTargetOwnerId;
            ResolvedTargetCoord = resolvedTargetCoord;
            ResolvedTargetRuntimeId = resolvedTargetRuntimeId ?? string.Empty;
            ResolvedTargetCardId = resolvedTargetCardId ?? string.Empty;
            WasHuanShuRedirected = wasHuanShuRedirected;
            WasCancelledByTrap = wasCancelledByTrap;
            WasRedirectedByTrap = wasRedirectedByTrap;
        }

        public PlayerId AttackerOwnerId { get; }
        public TileCoord AttackerCoord { get; }
        public string AttackerRuntimeId { get; }
        public string AttackerCardId { get; }
        public PlayerId DeclaredTargetOwnerId { get; }
        public TileCoord DeclaredTargetCoord { get; }
        public PlayerId ResolvedTargetOwnerId { get; }
        public TileCoord ResolvedTargetCoord { get; }
        public string ResolvedTargetRuntimeId { get; }
        public string ResolvedTargetCardId { get; }
        public bool WasHuanShuRedirected { get; }
        public bool WasCancelledByTrap { get; }
        public bool WasRedirectedByTrap { get; }
    }
}
