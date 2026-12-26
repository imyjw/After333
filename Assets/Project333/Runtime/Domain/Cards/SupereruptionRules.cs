using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 대분화 (user-confirmed 2026-12-26): Fantasy Rare untargeted spell costing 8 mana.
    // Immediately summons up to 3 Ignis units onto the caster's empty tiles (front row first,
    // then back row; castable whenever at least 1 empty tile exists, uncastable on a full board).
    // Does not trigger hand-play SummonTrap. Upgradeable (Lv.0..3): base effect value 0, +1 per
    // level-up, directly matching the summoned Ignis units' upgrade level (Lv.0 -> 45/20,
    // Lv.1 -> 46/21, Lv.2 -> 48/23, Lv.3 -> 51/26).
    public static class SupereruptionRules
    {
        public const string CardId = "Supereruption";
        public const string DisplayName = "대분화";
        public const string EffectId = "supereruption";
        public const string SummonedUnitCardId = "Ignis";
        public const int ManaCost = 8;
        public const int SummonCount = 3;
        public const int BaseEffectAmount = 0;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "이그니스를 3마리 소환한다.";
        public const string NoEmptyTileErrorMessage = "대분화를 사용하려면 내 전장에 빈 타일이 필요합니다.";

        public static int GetSummonedIgnisLevel(int baseEffectAmount, int upgradeLevel)
        {
            if (baseEffectAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseEffectAmount));
            }

            var normalizedLevel = upgradeLevel < 0 || upgradeLevel > MaxUpgradeLevel ? 0 : upgradeLevel;
            return baseEffectAmount + normalizedLevel;
        }

        public static bool CanCast(BattleState battleState, PlayerId casterId)
        {
            return FrostStormRules.CanCast(battleState, casterId);
        }

        // Front row (row 0, col 0..4) first, then back row (row 1, col 0..4), up to SummonCount (3).
        public static List<TileCoord> FindSummonCoords(BattleState battleState, PlayerId casterId)
        {
            return FrostStormRules.FindSummonCoords(battleState, casterId);
        }
    }
}
