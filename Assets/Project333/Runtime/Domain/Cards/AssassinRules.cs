using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class AssassinRules
    {
        public const string CardId = "Assassin";
        public const string DisplayName = "살수";
        public const string EffectText = "출정: 선택한 유닛에게 10 물리 데미지를 입힌다.\n다른 유닛을 처치 시 은신한다.";
        public const string SpecialEffectText = "출정";
        public const int DeployPhysicalDamage = 10;
        public const int QiCost = 4;
        public const int BaseAttack = 25;
        public const int BaseHealth = 10;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;

        public static bool IsAssassin(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
