#nullable enable
using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// User-confirmed 2026-12-06 AI upgrade level policy:
    /// - Gold Dungeon: all upgradeable AI cards are fixed at Lv.1.
    /// - Normal Battle (20s matchmaking AI fallback): scales dynamically Lv.1..Lv.3 based on
    ///   player's current run wins and the average upgrade level of upgradeable cards in the player's deck.
    /// Non-upgradeable cards always stay Lv.0.
    /// </summary>
    public static class AiUpgradeLevelPolicy
    {
        public const int GoldDungeonLevel = 1;
        public const int NormalBattleMinLevel = 1;
        public const int NormalBattleMaxLevel = CardUpgradeRules.MaxLevel; // 3

        public static int ResolveTargetLevel(
            bool isGoldDungeon,
            int playerRunWins,
            IReadOnlyList<string>? playerDeckCardIds,
            IReadOnlyDictionary<string, int>? playerCardUpgradeLevels,
            ICardDefinitionProvider cardDefinitionProvider)
        {
            if (isGoldDungeon)
            {
                return GoldDungeonLevel;
            }

            var deckAverageLevel = ComputePlayerDeckAverageUpgradeLevel(
                playerDeckCardIds,
                playerCardUpgradeLevels,
                cardDefinitionProvider);
            var clampedWins = Math.Max(0, playerRunWins);
            var winFactor = Math.Min(1.0, clampedWins / 20.0);
            var deckFactor = Math.Min(1.0, Math.Max(0.0, deckAverageLevel / CardUpgradeRules.MaxLevel));

            // Weighted blend (65% player deck average upgrade, 35% run win progress) mapped onto [1, 3].
            var rawLevel = NormalBattleMinLevel + (1.3 * deckFactor) + (0.7 * winFactor);
            var rounded = (int)Math.Round(rawLevel, MidpointRounding.AwayFromZero);
            return Math.Max(NormalBattleMinLevel, Math.Min(NormalBattleMaxLevel, rounded));
        }

        public static double ComputePlayerDeckAverageUpgradeLevel(
            IReadOnlyList<string>? playerDeckCardIds,
            IReadOnlyDictionary<string, int>? playerCardUpgradeLevels,
            ICardDefinitionProvider cardDefinitionProvider)
        {
            if (playerDeckCardIds == null || playerDeckCardIds.Count == 0 ||
                playerCardUpgradeLevels == null || playerCardUpgradeLevels.Count == 0 ||
                cardDefinitionProvider == null)
            {
                return 0.0;
            }

            var upgradeableCount = 0;
            var levelSum = 0;
            for (var i = 0; i < playerDeckCardIds.Count; i++)
            {
                var cardId = playerDeckCardIds[i];
                if (string.IsNullOrWhiteSpace(cardId)) continue;
                try
                {
                    var def = cardDefinitionProvider.GetRequired(cardId);
                    if (!CardUpgradeRules.IsCardUpgradeable(def)) continue;
                    upgradeableCount++;
                    if (playerCardUpgradeLevels.TryGetValue(cardId, out var lv) && lv > 0)
                    {
                        levelSum += Math.Min(CardUpgradeRules.MaxLevel, lv);
                    }
                }
                catch
                {
                    // Ignore unknown card IDs safely.
                }
            }

            return upgradeableCount > 0 ? (double)levelSum / upgradeableCount : 0.0;
        }

        public static Dictionary<string, int> BuildAiCardUpgradeLevels(
            IReadOnlyList<string>? aiDeckCardIds,
            ICardDefinitionProvider cardDefinitionProvider,
            int targetLevel)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var clampedLevel = Math.Max(0, Math.Min(CardUpgradeRules.MaxLevel, targetLevel));
            if (clampedLevel <= 0 || aiDeckCardIds == null || cardDefinitionProvider == null)
            {
                return result;
            }

            for (var i = 0; i < aiDeckCardIds.Count; i++)
            {
                var cardId = aiDeckCardIds[i];
                if (string.IsNullOrWhiteSpace(cardId) || result.ContainsKey(cardId)) continue;
                try
                {
                    var def = cardDefinitionProvider.GetRequired(cardId);
                    if (CardUpgradeRules.IsCardUpgradeable(def))
                    {
                        result[def.CardId] = clampedLevel;
                    }
                }
                catch
                {
                    // Ignore unknown card IDs safely.
                }
            }

            return result;
        }
    }
}
