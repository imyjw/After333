using System;

namespace Project333.Runtime.Domain.Cards
{
    // 프로스트 (user-confirmed 2026-11-30): after dealing actual damage with an ordinary attack or a
    // counterattack, the damaged occupant (unit, building or master) is frozen for 2 global turn ends.
    public static class FrostRules
    {
        public const string CardId = "Frost";
        public const string DisplayName = "프로스트";
        public const int ManaCost = 3;
        public const int BaseAttack = 10;
        public const int BaseHealth = 40;
        public const int FreezeTurnEnds = 2;
        public const string EffectText = "상대에게 피해를 입힌 후, 2턴 동안 빙결시킨다.";

        public static bool IsActiveSource(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal) &&
            !occupant.EffectsSuppressed;

        // Blocked/prevented hits (0 actual damage) do not freeze. Freeze itself ignores Sealbound recipients.
        public static void ApplyOnHitFreeze(OccupantState attacker, OccupantState damagedTarget, int actualDamage)
        {
            if (actualDamage <= 0 || damagedTarget == null || !IsActiveSource(attacker)) return;
            damagedTarget.ApplyFreeze(FreezeTurnEnds);
        }
    }
}
