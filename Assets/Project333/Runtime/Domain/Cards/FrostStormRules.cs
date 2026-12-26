using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 서리폭풍 (user-confirmed 2026-12-26): Fantasy Rare untargeted spell costing 8 mana.
    // Immediately summons up to 3 Frost units onto the caster's empty tiles (front row first,
    // then back row; castable whenever at least 1 empty tile exists, uncastable on a full board).
    // Does not trigger hand-play SummonTrap. Upgradeable (Lv.0..3): base effect value 0, +1 per
    // level-up, directly matching the summoned Frost units' upgrade level (Lv.0 -> 10/40,
    // Lv.1 -> 11/41, Lv.2 -> 13/43, Lv.3 -> 16/46).
    public static class FrostStormRules
    {
        public const string CardId = "FrostStorm";
        public const string DisplayName = "서리폭풍";
        public const string EffectId = "frost_storm";
        public const int ManaCost = 8;
        public const int SummonCount = 3;
        public const int BaseEffectAmount = 0;
        public const int MaxUpgradeLevel = SpellUpgradeRules.MaxLevel;
        public const string EffectDescription = "프로스트를 3마리 소환한다.";
        public const string NoEmptyTileErrorMessage = "서리폭풍을 사용하려면 내 전장에 빈 타일이 필요합니다.";

        public static int GetSummonedFrostLevel(int baseEffectAmount, int upgradeLevel)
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
            if (battleState == null)
            {
                return false;
            }

            var board = battleState.GetBoard(casterId);
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                for (var column = 0; column < BoardState.ColumnCount; column++)
                {
                    if (board.IsEmpty(new TileCoord(column, row)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Front row (row 0, col 0..4) first, then back row (row 1, col 0..4), up to SummonCount (3).
        public static List<TileCoord> FindSummonCoords(BattleState battleState, PlayerId casterId)
        {
            var results = new List<TileCoord>(SummonCount);
            if (battleState == null)
            {
                return results;
            }

            var board = battleState.GetBoard(casterId);
            for (var row = 0; row < BoardState.RowCount && results.Count < SummonCount; row++)
            {
                for (var column = 0; column < BoardState.ColumnCount && results.Count < SummonCount; column++)
                {
                    var coord = new TileCoord(column, row);
                    if (board.IsEmpty(coord))
                    {
                        results.Add(coord);
                    }
                }
            }

            return results;
        }
    }
}
