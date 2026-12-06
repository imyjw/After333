using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // Immediate single-target heal for any own or enemy Unit or Master.
    public static class HPPotionRules
    {
        public const string CardId = "HPPotion";
        public const string DisplayName = "체력 포션";
        public const string EffectId = "hp_potion";
        // User revision 2026-11-23: Mana 3, heal 20 (was Mana 1, heal 10).
        public const int ManaCost = 3;
        public const int BaseEffectAmount = 20;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "선택한 유닛의 체력을 회복한다.";

        public static int GetHealAmount(int baseAmount, int upgradeLevel)
        {
            if (baseAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseAmount));
            }

            return SpellUpgradeRules.ApplyLevelBonus(baseAmount, upgradeLevel);
        }

        public static string DescribeEffect(int heal) => $"선택한 유닛의 체력을 {heal} 회복한다.";

        public static bool IsLegalTarget(
            BattleState state,
            PlayerId casterId,
            PlayerId targetOwnerId,
            TileCoord targetCoord)
        {
            if (state == null ||
                (casterId != PlayerId.Player && casterId != PlayerId.AI) ||
                (targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI))
            {
                return false;
            }

            var board = state.GetBoard(targetOwnerId);
            if (!board.IsInside(targetCoord))
            {
                return false;
            }

            var target = board.GetOccupant(targetCoord);
            return target != null &&
                   target.IsAlive &&
                   (target.Kind == OccupantKind.Unit || target.Kind == OccupantKind.Master) &&
                   !target.IsSealbound &&
                   (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
