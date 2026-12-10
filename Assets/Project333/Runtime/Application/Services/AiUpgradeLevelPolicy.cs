#nullable enable
using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// AI upgrade level policy:
    /// - Gold Dungeon (user-confirmed 2026-12-10, CC-20261210-05): all upgradeable AI cards use
    ///   floor(average upgrade level of the upgradeable cards in the player's deck), Lv.0..Lv.3.
    ///   The AI is never above the player's deck average, so a player with no upgrades faces an
    ///   un-upgraded AI. Run wins are not considered.
    /// - Normal Battle (20s matchmaking AI fallback, user-confirmed 2026-12-10, CC-20261210-10):
    ///   target average = player's deck average + 0.125 per 5 run wins (0-4: +0, 5-9: +0.125, ...,
    ///   30+: +0.75), clamped to Lv.0..Lv.3. Upgradeable AI cards are split between floor(target) and
    ///   floor(target)+1 so that the copy-weighted AI average matches the target as closely as possible.
    ///   Which card IDs receive the higher level is chosen randomly per battle.
    /// Non-upgradeable cards always stay Lv.0.
    /// </summary>
    public static class AiUpgradeLevelPolicy
    {
        public const int GoldDungeonMinLevel = 0;
        public const int NormalBattleWinsPerStep = 5;
        public const double NormalBattleBonusPerStep = 0.125;
        public const int NormalBattleMaxSteps = 6; // 30+ wins => +0.75

        private const double Epsilon = 1e-9;

        public static int ResolveGoldDungeonLevel(
            IReadOnlyList<string>? playerDeckCardIds,
            IReadOnlyDictionary<string, int>? playerCardUpgradeLevels,
            ICardDefinitionProvider cardDefinitionProvider)
        {
            var deckAverageLevel = ComputePlayerDeckAverageUpgradeLevel(
                playerDeckCardIds,
                playerCardUpgradeLevels,
                cardDefinitionProvider);
            // Small epsilon guards against floating error (e.g. 2.9999999 for an all-Lv.3 subset average).
            var floored = (int)Math.Floor(deckAverageLevel + Epsilon);
            return Math.Max(GoldDungeonMinLevel, Math.Min(CardUpgradeRules.MaxLevel, floored));
        }

        public static double ResolveNormalBattleWinBonus(int playerRunWins)
        {
            var steps = Math.Min(NormalBattleMaxSteps, Math.Max(0, playerRunWins) / NormalBattleWinsPerStep);
            return steps * NormalBattleBonusPerStep;
        }

        public static double ResolveNormalBattleTargetAverage(
            int playerRunWins,
            IReadOnlyList<string>? playerDeckCardIds,
            IReadOnlyDictionary<string, int>? playerCardUpgradeLevels,
            ICardDefinitionProvider cardDefinitionProvider)
        {
            var deckAverageLevel = ComputePlayerDeckAverageUpgradeLevel(
                playerDeckCardIds,
                playerCardUpgradeLevels,
                cardDefinitionProvider);
            var target = deckAverageLevel + ResolveNormalBattleWinBonus(playerRunWins);
            return Math.Max(0.0, Math.Min(CardUpgradeRules.MaxLevel, target));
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

            var counts = CountUpgradeableCopies(aiDeckCardIds, cardDefinitionProvider, out _);
            foreach (var pair in counts)
            {
                result[pair.Key] = clampedLevel;
            }

            return result;
        }

        /// <summary>
        /// Splits upgradeable AI cards between floor(target) and floor(target)+1 so that the
        /// copy-weighted average is as close as possible to <paramref name="targetAverage"/>.
        /// Levels are per card ID, so all copies of one card share a level. Lv.0 entries are omitted.
        /// </summary>
        public static Dictionary<string, int> BuildProportionalAiCardUpgradeLevels(
            IReadOnlyList<string>? aiDeckCardIds,
            ICardDefinitionProvider cardDefinitionProvider,
            double targetAverage,
            Random random)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (aiDeckCardIds == null || cardDefinitionProvider == null || random == null)
            {
                return result;
            }

            var target = Math.Max(0.0, Math.Min(CardUpgradeRules.MaxLevel, targetAverage));
            var baseLevel = Math.Min(CardUpgradeRules.MaxLevel, (int)Math.Floor(target + Epsilon));
            var fraction = baseLevel >= CardUpgradeRules.MaxLevel ? 0.0 : Math.Max(0.0, target - baseLevel);

            var counts = CountUpgradeableCopies(aiDeckCardIds, cardDefinitionProvider, out var orderedIds);
            var totalCopies = 0;
            foreach (var pair in counts) totalCopies += pair.Value;
            if (totalCopies == 0)
            {
                return result;
            }

            var desiredUpperCopies = (int)Math.Round(fraction * totalCopies, MidpointRounding.AwayFromZero);

            // Random order per battle decides which card IDs receive the higher level.
            var shuffled = new List<string>(orderedIds);
            for (var i = shuffled.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var tmp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = tmp;
            }

            var upper = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var upperCopies = 0;
            // Pass 1: take IDs that fit without overshooting the desired copy count.
            for (var i = 0; i < shuffled.Count && upperCopies < desiredUpperCopies; i++)
            {
                var copies = counts[shuffled[i]];
                if (upperCopies + copies <= desiredUpperCopies)
                {
                    upper.Add(shuffled[i]);
                    upperCopies += copies;
                }
            }

            // Pass 2: if still short, add the ID that brings the count closest, only when it improves the gap.
            if (upperCopies < desiredUpperCopies)
            {
                string? bestId = null;
                var bestGap = desiredUpperCopies - upperCopies;
                for (var i = 0; i < shuffled.Count; i++)
                {
                    var id = shuffled[i];
                    if (upper.Contains(id)) continue;
                    var gap = Math.Abs(desiredUpperCopies - (upperCopies + counts[id]));
                    if (gap < bestGap)
                    {
                        bestGap = gap;
                        bestId = id;
                    }
                }

                if (bestId != null)
                {
                    upper.Add(bestId);
                }
            }

            for (var i = 0; i < orderedIds.Count; i++)
            {
                var id = orderedIds[i];
                var level = upper.Contains(id) ? baseLevel + 1 : baseLevel;
                level = Math.Min(CardUpgradeRules.MaxLevel, level);
                if (level > 0)
                {
                    result[id] = level;
                }
            }

            return result;
        }

        private static Dictionary<string, int> CountUpgradeableCopies(
            IReadOnlyList<string> aiDeckCardIds,
            ICardDefinitionProvider cardDefinitionProvider,
            out List<string> orderedIds)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            orderedIds = new List<string>();
            for (var i = 0; i < aiDeckCardIds.Count; i++)
            {
                var cardId = aiDeckCardIds[i];
                if (string.IsNullOrWhiteSpace(cardId)) continue;
                try
                {
                    var def = cardDefinitionProvider.GetRequired(cardId);
                    if (!CardUpgradeRules.IsCardUpgradeable(def)) continue;
                    if (counts.TryGetValue(def.CardId, out var existing))
                    {
                        counts[def.CardId] = existing + 1;
                    }
                    else
                    {
                        counts[def.CardId] = 1;
                        orderedIds.Add(def.CardId);
                    }
                }
                catch
                {
                    // Ignore unknown card IDs safely.
                }
            }

            return counts;
        }
    }
}
