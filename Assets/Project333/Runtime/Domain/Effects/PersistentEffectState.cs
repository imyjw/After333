using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Effects
{
    public sealed class PersistentEffectState
    {
        public PersistentEffectState(
            string sourceCardId,
            PlayerId ownerId,
            string effectId,
            int appliedTurn,
            string endConditionText,
            ResourceSet turnStartResourceGain,
            int ownerTurnStartsRemaining = 0,
            string targetRuntimeId = null,
            int targetRow = -1,
            int remainingTriggers = 0,
            int effectDamage = 0,
            DamageType effectDamageType = DamageType.None,
            bool targetsOwnerBoard = false,
            int capturedSpellPower = 0,
            int targetStartColumn = -1,
            int spellPowerBonus = 0,
            int totalTriggers = 0)
        {
            if (spellPowerBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spellPowerBonus));
            }

            if (capturedSpellPower < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capturedSpellPower));
            }

            SourceCardId = sourceCardId;
            OwnerId = ownerId;
            EffectId = effectId;
            AppliedTurn = appliedTurn;
            EndConditionText = endConditionText;
            TurnStartResourceGain = turnStartResourceGain ?? new ResourceSet();
            OwnerTurnStartsRemaining = ownerTurnStartsRemaining;
            TargetRuntimeId = targetRuntimeId;
            TargetRow = targetRow;
            RemainingTriggers = remainingTriggers;
            EffectDamage = effectDamage;
            EffectDamageType = effectDamageType;
            TargetsOwnerBoard = targetsOwnerBoard;
            CapturedSpellPower = capturedSpellPower;
            TargetStartColumn = targetStartColumn;
            SpellPowerBonus = spellPowerBonus;
            TotalTriggers = totalTriggers < 0 ? 0 : totalTriggers;
        }

        public string SourceCardId { get; }

        public PlayerId OwnerId { get; }

        public string EffectId { get; }

        public int AppliedTurn { get; }

        public string EndConditionText { get; }

        public ResourceSet TurnStartResourceGain { get; }

        public int OwnerTurnStartsRemaining { get; private set; }

        public string TargetRuntimeId { get; }

        public int TargetRow { get; }

        public int RemainingTriggers { get; private set; }

        public int EffectDamage { get; }

        public DamageType EffectDamageType { get; }

        public bool TargetsOwnerBoard { get; }

        // Legacy snapshot field only. Damage uses the owner's live SpellPower at resolution.
        public int CapturedSpellPower { get; }

        public int TargetStartColumn { get; }

        // Owner-wide SpellPower granted while active (ManaPotion stores its upgraded amount).
        public int SpellPowerBonus { get; }

        // Fixed total trigger count shown in the combat log as "(n/total)". 0 = unknown, not shown.
        public int TotalTriggers { get; }

        public bool IsExpired { get; private set; }

        public void ResolveOwnerTurnStart()
        {
            if (IsExpired || OwnerTurnStartsRemaining <= 0)
            {
                return;
            }

            OwnerTurnStartsRemaining -= 1;
            if (OwnerTurnStartsRemaining == 0)
            {
                Expire();
            }
        }

        public void Expire()
        {
            IsExpired = true;
        }

        public void ResolveTrigger()
        {
            if (IsExpired || RemainingTriggers <= 0)
            {
                return;
            }

            RemainingTriggers -= 1;
            if (RemainingTriggers == 0)
            {
                Expire();
            }
        }

        public void RestoreRuntimeState(
            int ownerTurnStartsRemaining,
            bool isExpired,
            int remainingTriggers = -1)
        {
            OwnerTurnStartsRemaining = ownerTurnStartsRemaining < 0 ? 0 : ownerTurnStartsRemaining;
            if (remainingTriggers >= 0)
            {
                RemainingTriggers = remainingTriggers;
            }

            IsExpired = isExpired;
        }
    }
}
