using Project333.Runtime.Infrastructure.Data;
using UnityEngine;

namespace Project333.Runtime.Presentation
{
    /// <summary>
    /// Shared rarity strip colors: owned-card window background and run deck rows, plus the DeckBuilding/Draft deck list strips
    /// (user 2026-12-02). Common grey, Uncommon green, Rare blue, Unique red, Legendary yellow.
    /// </summary>
    public static class CardRarityColors
    {
        public static Color Strip(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Uncommon: return new Color(.2f, .52f, .27f, 1f);
                case CardRarity.Rare: return new Color(.17f, .39f, .72f, 1f);
                case CardRarity.Unique: return new Color(.66f, .15f, .17f, 1f);
                case CardRarity.Legendary: return new Color(.8f, .64f, .13f, 1f);
                default: return new Color(.42f, .42f, .42f, 1f);
            }
        }
    }
}
