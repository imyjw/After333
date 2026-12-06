using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class BioEnhancerRules
    {
        public const string CardId = "BioEnhancer";
        public const string DisplayName = "생체 강화제";
        public const string EffectId = "bio_enhancer";
        public const int PowerCost = 3;
        public const int BaseEffectAmount = 10;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "선택한 유닛(마스터 제외)의 공격력을 증가시킨다.";

        public static int GetAttackBonus(int baseAmount, int upgradeLevel)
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
