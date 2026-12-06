using System;

namespace Project333.Runtime.Domain.Cards
{
    public static class GaebangBeggarRules
    {
        public const string CardId = "GaebangBeggar";
        public const string DisplayName = "개방 거지";
        public const string EffectText = "상대 마스터에게 피해를 입힐 시 골드+1";
        public const int QiCost = 2;
        public const int BaseAttack = 10;
        public const int BaseHealth = 5;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int MasterDamageGoldGain = 1;

        public static bool IsGaebangBeggar(OccupantState occupant)
        {
            return occupant != null &&
                   occupant.Kind == OccupantKind.Unit &&
                   string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);
        }
    }
}
