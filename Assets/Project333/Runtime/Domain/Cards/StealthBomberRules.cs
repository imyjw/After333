using System;

namespace Project333.Runtime.Domain.Cards
{
    // 스텔스 폭격기 (user spec 2026-11-23; canMove updated 2026-11-26; upkeep updated 2026-11-28): science Uncommon unit, power 4, ATK 40 / HP 4,
    // ranged Physical, DEF 0/0, can move, Robot (기계). Hiding + Flying + power upkeep 2.
    // Effect: after its ordinary attack on a building, it re-enters Hiding (if still alive and not suppressed).
    public static class StealthBomberRules
    {
        public const string CardId = "StealthBomber";
        public const string DisplayName = "스텔스 폭격기";
        public const string EffectText = "건물을 공격하면 다시 은신한다.";
        public const string SpecialEffectText = "은신\n비행\n전력 소모:2";
        public const int PowerCost = 4;
        public const int PowerUpkeep = 2;
        public const int BaseAttack = 40;
        public const int BaseHealth = 4;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;

        public static bool IsStealthBomber(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }

        // The server-confirmed actual target (after HuanShu) decides; a trap-canceled attack never reaches here.
        public static bool ShouldReenterHidingAfterAttack(OccupantState attacker, OccupantState actualTarget)
        {
            return IsStealthBomber(attacker) &&
                   actualTarget != null &&
                   actualTarget.Kind == OccupantKind.Building &&
                   attacker.IsAlive &&
                   !attacker.EffectsSuppressed;
        }
    }
}
