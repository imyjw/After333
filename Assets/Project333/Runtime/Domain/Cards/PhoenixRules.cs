using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class PhoenixRules
    {
        public const string CardId = "Phoenix";
        public const string DisplayName = "불사조";
        public const string EffectText = "1턴에 1번, 사망 시 부활한다.";
        public const string SpecialEffectText = "비행";
        public const int GoldCost = 6;
        public const int BaseAttack = 30;
        public const int BaseHealth = 20;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;

        public static bool IsPhoenix(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
