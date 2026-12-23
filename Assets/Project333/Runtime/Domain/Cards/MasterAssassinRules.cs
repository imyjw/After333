using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class MasterAssassinRules
    {
        public const string CardId = "MasterAssassin";
        public const string DisplayName = "살문주";
        public const string EffectText = "출정: 선택한 유닛에게 30 물리 데미지를 입힌다.\n다른 유닛을 처치 시 1 골드를 얻고 은신한다.";
        public const string SpecialEffectText = "출정";
        public const int DeployPhysicalDamage = 30;
        public const int QiCost = 7;
        public const int BaseAttack = 35;
        public const int BaseHealth = 20;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int KillGoldGain = 1;

        public static bool IsMasterAssassin(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
