using System.Collections.Generic;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    // 생산 (Production), user-confirmed 2026-11-22: the shared trait name for summons that gain
    // resources at their owner's turn start. Derived from TurnStartResourceGain; no new data flag.
    public static class ProductionRules
    {
        public const string Title = "생산";
        public const string TooltipDescription = "내 턴 시작 시, 자원을 획득한다.";

        public static bool HasProduction(ResourceSet gain) =>
            gain != null && (gain.Mana > 0 || gain.Qi > 0 || gain.Power > 0 || gain.Gold > 0);

        // Card effect wording, e.g. "생산:골드+3"; several resources are joined in mana/qi/power/gold order.
        public static string Describe(ResourceSet gain)
        {
            if (!HasProduction(gain)) return string.Empty;
            var parts = new List<string>();
            if (gain.Mana > 0) parts.Add("마나+" + gain.Mana);
            if (gain.Qi > 0) parts.Add("기+" + gain.Qi);
            if (gain.Power > 0) parts.Add("전력+" + gain.Power);
            if (gain.Gold > 0) parts.Add("골드+" + gain.Gold);
            return Title + ":" + string.Join(", ", parts);
        }
    }
}
