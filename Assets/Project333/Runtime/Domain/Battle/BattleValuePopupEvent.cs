#nullable enable

using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Domain.Battle
{
    public enum BattleValueChangeCause
    {
        Unknown = 0,
        NormalAttack = 1,
        Counterattack = 2,
        LifeSteal = 3,
        Spell = 4,
        BlueDragon = 5,
        RedDragon = 6,
        DeckExhaustion = 7,
        Firewall = 9,
        Piercing = 10,
        NuclearPowerPlant = 11,
        BiochemicalBomb = 12,
        Fallout = 13,
        GreenDragon = 14,
        Deploy = 15
    }

    public sealed class BattleValuePopupEvent
    {
        public BattleValuePopupEvent(string runtimeId, PlayerId ownerId, TileCoord coord, bool isHealing, int amount)
            : this(
                runtimeId,
                ownerId,
                coord,
                isHealing,
                amount,
                ownerId,
                string.Empty,
                string.Empty,
                BattleValueChangeCause.Unknown,
                DamageType.None,
                0,
                0,
                false)
        {
        }

        public BattleValuePopupEvent(
            string runtimeId,
            PlayerId ownerId,
            TileCoord coord,
            bool isHealing,
            int amount,
            PlayerId sourceOwnerId,
            string? sourceRuntimeId,
            string? sourceCardId,
            BattleValueChangeCause cause,
            DamageType damageType,
            int hpBefore,
            int hpAfter,
            bool isInvinciblePrevented = false,
            bool isCritical = false,
            bool isEndureTriggered = false,
            bool isBlocked = false)
        {
            RuntimeId = runtimeId ?? string.Empty;
            OwnerId = ownerId;
            Coord = coord;
            IsHealing = isHealing;
            Amount = amount < 0 ? 0 : amount;
            SourceOwnerId = sourceOwnerId;
            SourceRuntimeId = sourceRuntimeId ?? string.Empty;
            SourceCardId = sourceCardId ?? string.Empty;
            Cause = cause;
            DamageType = damageType;
            HpBefore = hpBefore < 0 ? 0 : hpBefore;
            HpAfter = hpAfter < 0 ? 0 : hpAfter;
            IsInvinciblePrevented = isInvinciblePrevented;
            IsCritical = isCritical && !isHealing;
            IsEndureTriggered = isEndureTriggered && !isHealing;
            IsBlocked = isBlocked && !isHealing && Amount == 0 && !isInvinciblePrevented && !IsEndureTriggered;
        }

        public string RuntimeId { get; }

        public PlayerId OwnerId { get; }

        public TileCoord Coord { get; }

        public bool IsHealing { get; }

        public int Amount { get; }

        public PlayerId SourceOwnerId { get; }

        public string SourceRuntimeId { get; }

        public string SourceCardId { get; }

        public BattleValueChangeCause Cause { get; }

        public DamageType DamageType { get; }

        public int HpBefore { get; }

        public int HpAfter { get; }

        public bool IsInvinciblePrevented { get; }

        // Normal-attack damage dealt from Hiding (치명타). Presentation only; the amount already includes it.
        public bool IsCritical { get; }

        // 불굴 triggered by this packet (the unit stayed at HP 1). Kept even when no HP was lost (2026-11-27).
        public bool IsEndureTriggered { get; }

        // A damage packet that hit but removed no HP (defence, Sealbound...). Shown as a grey "0" (2026-11-27).
        public bool IsBlocked { get; }

        // Every damage packet is worth showing: real HP change, Invincible, Endure or a blocked "0".
        public bool HasPresentationValue => Amount > 0 || IsInvinciblePrevented || IsEndureTriggered || IsBlocked;

        // Fixed-count multi-trigger effects (Firewall, bombs...): which trigger of how many produced this packet.
        // 0 = not part of such an effect. Combat log only (2026-12-03).
        public int TriggerIndex { get; private set; }

        public int TriggerCount { get; private set; }

        public void AssignTriggerProgress(int triggerIndex, int triggerCount)
        {
            if (triggerCount <= 0 || triggerIndex < 1 || triggerIndex > triggerCount)
            {
                TriggerIndex = 0;
                TriggerCount = 0;
                return;
            }

            TriggerIndex = triggerIndex;
            TriggerCount = triggerCount;
        }
    }
}
