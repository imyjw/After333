using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class AcidSlimeRules
    {
        public const string CardId = "AcidSlime";
        public const string DisplayName = "산성 슬라임";
        public const string EffectText = "출정: 상대방의 무기를 파괴한다.";
        public const string SpecialEffectText = "출정";
        public const int ManaCost = 3;
        public const int BaseAttack = 10;
        public const int BaseHealth = 10;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;

        public static bool IsAcidSlime(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
