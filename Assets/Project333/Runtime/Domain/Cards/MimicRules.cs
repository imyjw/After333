using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class MimicRules
    {
        public const string CardId = "Mimic";
        public const string DisplayName = "미믹";
        public const int ManaCost = 1;
        public const int BaseAttack = 30;
        public const int BaseHealth = 30;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int DeathOpponentGoldGain = 1;
        public const string EffectText = "파괴될 시, 상대에게 골드+1";

        public static bool IsMimic(OccupantState occupant) =>
            occupant is UnitState &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool HasActiveDeathGoldReward(OccupantState occupant) =>
            IsMimic(occupant) && !occupant.EffectsSuppressed;
    }
}
