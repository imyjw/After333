using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 벽곡단, user-confirmed 2026-11-23: same heal rules as 체력 포션 (immediate single-target heal, +1 per level,
    // own/enemy Unit or Master), Murim, Qi 1, heal 10. Keeps its own amount when 체력 포션 is rebalanced.
    public static class FastingPillRules
    {
        public const string CardId = "FastingPill";
        public const string DisplayName = "벽곡단";
        public const string EffectId = "fasting_pill";
        public const int QiCost = 1;
        public const int BaseEffectAmount = 10;
        public const string EffectDescription = HPPotionRules.EffectDescription;

        public static int GetHealAmount(int baseAmount, int upgradeLevel) =>
            HPPotionRules.GetHealAmount(baseAmount, upgradeLevel);

        public static bool IsLegalTarget(BattleState state, PlayerId casterId, PlayerId targetOwnerId, TileCoord targetCoord) =>
            HPPotionRules.IsLegalTarget(state, casterId, targetOwnerId, targetCoord);

        // Both heal cards share every heal rule; only their card identity differs.
        public static bool IsHealCard(string cardId, string effectId) =>
            (cardId == HPPotionRules.CardId && effectId == HPPotionRules.EffectId) ||
            (cardId == CardId && effectId == EffectId);
    }
}
