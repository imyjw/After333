using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Cards;

// Shared by run rewards and shop packs. Only upgradeable, reward-enabled non-Master cards are eligible.
public static class RewardCardEligibility
{
    public static bool IsRewardableCard(JsonCardDefinitionRecord? card)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.Id) || !card.IncludeInRewards ||
            string.Equals(card.Id, "Master", StringComparison.OrdinalIgnoreCase))
            return false;
        try
        {
            var definition = card.ToDefinition();
            return CardUpgradeRules.IsCardUpgradeable(definition);
        }
        catch (Exception) { return false; }
    }
}
