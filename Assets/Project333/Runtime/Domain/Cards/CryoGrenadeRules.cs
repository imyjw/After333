using System;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public static class CryoGrenadeRules
    {
        public const string CardId = "CryoGrenade";
        public const string DisplayName = "빙결 수류탄";
        public const string EffectId = "cryo_grenade";
        public const int PowerCost = 1;
        public const int FreezeTurnEnds = 2;
        public const int AreaWidth = 2;
        public const int MaxStartColumn = BoardState.ColumnCount - AreaWidth;
        public const string EffectDescription = "2×2타일을 선택한다. 선택한 타일에 2턴동안 빙결을 부여한다.";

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
