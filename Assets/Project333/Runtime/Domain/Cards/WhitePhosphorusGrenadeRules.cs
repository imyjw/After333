using System;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class WhitePhosphorusGrenadeRules
    {
        public const string CardId = "WhitePhosphorusGrenade";
        public const string DisplayName = "백린 수류탄";
        public const string EffectId = "white_phosphorus_grenade";
        public const string TurnEndBurnEffectId = "white_phosphorus_burn";
        public const int PowerCost = 3;
        public const int BaseDamage = 20;
        public const int TriggerCount = 10;
        public const int AreaWidth = 2;
        public const int MaxStartColumn = BoardState.ColumnCount - AreaWidth;
        public const string EffectDescription = "2×2타일을 선택한다. 선택한 타일에 10턴 동안 턴 종료 시 물리 데미지를 입힌다.";

        public static bool IsValidTargetStart(TileCoord coord)
        {
            return coord.Row == 0 &&
                   coord.Column >= 0 &&
                   coord.Column <= MaxStartColumn;
        }

        public static int ResolveStartColumnFromHoveredColumn(int hoveredColumn)
        {
            return Math.Max(0, Math.Min(MaxStartColumn, hoveredColumn));
        }

        public static bool ContainsColumn(int startColumn, int column)
        {
            return column >= startColumn && column < startColumn + AreaWidth;
        }
    }
}
