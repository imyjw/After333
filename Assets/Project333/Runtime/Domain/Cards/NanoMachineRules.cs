using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class NanoMachineRules
    {
        public const string CardId = "NanoMachine";
        public const string DisplayName = "나노머신";
        public const string EffectId = "nano_machine";
        public const int PowerCost = 3;
        public const int BaseEffectAmount = 10;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "선택한 유닛(마스터 제외)은 내 턴 종료 시 체력을 회복한다.";

        public static int GetHealAmount(int baseAmount, int upgradeLevel)
        {
            if (baseAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseAmount));
            }

            return SpellUpgradeRules.ApplyLevelBonus(baseAmount, upgradeLevel);
        }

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
                   target.Kind == OccupantKind.Unit &&
                   !target.IsSealbound &&
                   (casterId == targetOwnerId || !target.IsHiding);
        }
    }
}
