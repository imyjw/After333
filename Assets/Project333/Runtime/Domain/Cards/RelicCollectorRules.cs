using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class RelicCollectorRules
    {
        public const string CardId = "RelicCollector";
        public const string DisplayName = "유물 수집가";
        public const string EffectText = "출정: 상대 마스터가 장착한 무기를 가져와 내 마스터에게 장착한다.";
        public const string SpecialEffectText = "속공\n출정";
        public const int GoldCost = 6;
        public const int BaseAttack = 25;
        public const int BaseHealth = 40;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;

        public static bool IsRelicCollector(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
