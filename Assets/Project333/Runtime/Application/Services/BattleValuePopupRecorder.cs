#nullable enable

using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Services
{
    internal static class BattleValuePopupRecorder
    {
        // Marks the packets [startIndex, endIndex) as trigger n of a fixed-count effect whose
        // remaining counter is already updated for this trigger.
        public static void AssignTriggerProgress(
            BattleState battleState,
            int startIndex,
            int endIndex,
            int totalTriggers,
            int remainingAfterTrigger)
        {
            if (battleState?.ValuePopupEvents == null ||
                !TriggerProgress.TryResolve(totalTriggers, remainingAfterTrigger, out var triggerIndex))
            {
                return;
            }

            var end = Math.Min(endIndex, battleState.ValuePopupEvents.Count);
            for (var index = Math.Max(0, startIndex); index < end; index++)
            {
                battleState.ValuePopupEvents[index]?.AssignTriggerProgress(triggerIndex, totalTriggers);
            }
        }

        // User decision 2026-12-04: fixed-count multi-trigger spells must record a combat-log tick
        // even when no damage line was logged for that trigger (e.g. empty target zone).
        // 2026-12-08: blocked "0" and Invincible packets now get their own numbered damage lines,
        // so they count as logged; an Endure packet at HP 1 (no HP lost) still does not.
        public static void RecordTriggerFallbackIfNoDamageLogged(
            BattleState battleState,
            int startIndex,
            int endIndex,
            string? sourceCardId,
            PlayerId sourceOwnerId,
            int totalTriggers,
            int remainingAfterTrigger,
            bool isTurnEnd)
        {
            if (battleState == null ||
                string.IsNullOrWhiteSpace(sourceCardId) ||
                !TriggerProgress.TryResolve(totalTriggers, remainingAfterTrigger, out var triggerIndex))
            {
                return;
            }

            if (battleState.ValuePopupEvents != null)
            {
                var end = Math.Min(endIndex, battleState.ValuePopupEvents.Count);
                for (var index = Math.Max(0, startIndex); index < end; index++)
                {
                    var popup = battleState.ValuePopupEvents[index];
                    if (IsLoggedDamagePacket(popup))
                    {
                        return;
                    }
                }
            }

            battleState.RecordPersistentTriggerEvent(new BattlePersistentTriggerEvent(
                sourceCardId!,
                sourceOwnerId,
                triggerIndex,
                totalTriggers,
                isTurnEnd));
        }

        // Damage packets that produce a combat-log damage line (server BattleSession and tutorial recorder).
        public static bool IsLoggedDamagePacket(BattleValuePopupEvent? popup) =>
            popup != null && !popup.IsHealing &&
            (popup.Amount > 0 || popup.IsBlocked || popup.IsInvinciblePrevented);

        public static void RecordDamage(
            BattleState battleState,
            OccupantState occupant,
            int actualDamage,
            BattleValueChangeCause cause = BattleValueChangeCause.Unknown,
            DamageType damageType = DamageType.None,
            PlayerId? sourceOwnerId = null,
            string? sourceRuntimeId = null,
            string? sourceCardId = null,
            bool isCritical = false)
        {
            if (battleState == null || occupant == null || actualDamage < 0)
            {
                return;
            }

            var invinciblePrevented = actualDamage == 0 && occupant.IsInvincible;
            // User decision 2026-11-27: zero-damage packets are kept so players see the hit was blocked.
            // 불굴 at HP 1 also loses no HP but is shown and logged as an Endure trigger instead.
            var endureTriggered = occupant.ConsumeEndureTriggeredByLastDamage();
            var blocked = actualDamage == 0 && !invinciblePrevented && !endureTriggered;

            var hpAfter = Math.Max(0, occupant.CurrentHp);
            battleState.ValuePopupEvents.Add(new BattleValuePopupEvent(
                occupant.RuntimeId,
                occupant.OwnerId,
                occupant.Position,
                isHealing: false,
                amount: actualDamage,
                sourceOwnerId: sourceOwnerId ?? occupant.OwnerId,
                sourceRuntimeId: sourceRuntimeId,
                sourceCardId: sourceCardId,
                cause: cause,
                damageType: damageType,
                hpBefore: hpAfter + actualDamage,
                hpAfter: hpAfter,
                isInvinciblePrevented: invinciblePrevented,
                isCritical: isCritical && !invinciblePrevented && !blocked,
                isEndureTriggered: endureTriggered,
                isBlocked: blocked));
        }

        public static int HealAndRecord(
            BattleState battleState,
            OccupantState occupant,
            int requestedAmount,
            BattleValueChangeCause cause = BattleValueChangeCause.Unknown,
            PlayerId? sourceOwnerId = null,
            string? sourceRuntimeId = null,
            string? sourceCardId = null)
        {
            if (battleState == null || occupant == null || requestedAmount <= 0)
            {
                return 0;
            }

            var previousHp = occupant.CurrentHp;
            occupant.Heal(requestedAmount);
            var actualHealedAmount = occupant.CurrentHp - previousHp;
            if (actualHealedAmount > 0)
            {
                battleState.ValuePopupEvents.Add(new BattleValuePopupEvent(
                    occupant.RuntimeId,
                    occupant.OwnerId,
                    occupant.Position,
                    isHealing: true,
                    amount: actualHealedAmount,
                    sourceOwnerId: sourceOwnerId ?? occupant.OwnerId,
                    sourceRuntimeId: sourceRuntimeId,
                    sourceCardId: sourceCardId,
                    cause: cause,
                    damageType: DamageType.None,
                    hpBefore: previousHp,
                    hpAfter: occupant.CurrentHp));
            }

            return actualHealedAmount;
        }
    }
}
