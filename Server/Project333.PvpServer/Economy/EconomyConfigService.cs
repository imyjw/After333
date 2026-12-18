using Npgsql;
using Project333.PvpServer.Ads;
using Project333.PvpServer.DailyDungeon;
using Project333.PvpServer.Persistence.Db;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Economy;

public sealed record EconomyUpgradeCostDto(int LevelFrom, int LevelTo, int Copies, long Gold, long Stardust);

public sealed record EconomyDailyDungeonDto(long GoldReward, int CardPackCards, long StardustReward, int TicketReward);

// Per-rarity gold (CC-20261213-03): direct copy purchase price and the gold a spare copy turns into.
public sealed record EconomyRarityGoldDto(long Common, long Uncommon, long Rare, long Unique, long Legendary);

/// <summary>
/// Economy numbers the app displays (CC-20261213-02). The app shows these instead of its own constants,
/// so a server-side price change never leaves the app showing a stale price.
/// </summary>
public sealed record EconomyConfigDto(
    int Version,
    IReadOnlyList<EconomyUpgradeCostDto> UpgradeCosts,
    long CardPackGoldCost,
    int CardPackCardCount,
    long StardustGoldCost,
    long TicketGoldCost,
    long RunGoldPerWin,
    int RunStardustWinsPerReward,
    EconomyDailyDungeonDto DailyDungeon,
    int RewardedAdDailyLimit,
    int RewardedAdCooldownSeconds,
    EconomyRarityGoldDto? CopyGold = null,
    EconomyRarityGoldDto? SurplusCopyGold = null);

public sealed class EconomyConfigService
{
    public const int ConfigVersion = 2;
    private static readonly TimeSpan UpgradeCostCacheDuration = TimeSpan.FromSeconds(30);
    private readonly DbConnectionFactory _connectionFactory;
    private readonly IConfiguration _configuration;
    private readonly RewardedAdService _rewardedAds;
    private readonly object _cacheLock = new();
    private IReadOnlyList<EconomyUpgradeCostDto>? _cachedUpgradeCosts;
    private DateTimeOffset _cachedAt;

    public EconomyConfigService(DbConnectionFactory connectionFactory, IConfiguration configuration, RewardedAdService rewardedAds)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _rewardedAds = rewardedAds ?? throw new ArgumentNullException(nameof(rewardedAds));
    }

    public async Task<EconomyConfigDto> GetConfigAsync(CancellationToken cancellationToken)
    {
        var upgradeCosts = await LoadUpgradeCostsAsync(cancellationToken);
        return new EconomyConfigDto(
            ConfigVersion,
            upgradeCosts,
            EconomyRules.CardPackGoldCost,
            EconomyRules.CardPackCardCount,
            EconomyRules.StardustPurchaseGoldCost,
            EconomyRules.TicketPurchaseGoldCost(_configuration),
            EconomyRules.RunRewardGoldPerWin(_configuration),
            Runs.RunStartService.RunStardustWinsPerReward,
            new EconomyDailyDungeonDto(
                DailyDungeonSchedule.GoldReward,
                DailyDungeonSchedule.CardPackCards,
                DailyDungeonSchedule.StardustReward,
                DailyDungeonSchedule.TicketReward),
            _rewardedAds.DailyLimit,
            _rewardedAds.CooldownSeconds,
            RarityGold(EconomyRules.CopyGoldCost),
            RarityGold(EconomyRules.SurplusCopyGold));
    }

    private static EconomyRarityGoldDto RarityGold(Func<CardRarity, long> gold) => new(
        gold(CardRarity.Common), gold(CardRarity.Uncommon), gold(CardRarity.Rare), gold(CardRarity.Unique), gold(CardRarity.Legendary));

    // The server charges upgrades from card_upgrade_costs, so the app must see the same rows.
    private async Task<IReadOnlyList<EconomyUpgradeCostDto>> LoadUpgradeCostsAsync(CancellationToken cancellationToken)
    {
        lock (_cacheLock)
        {
            if (_cachedUpgradeCosts != null && DateTimeOffset.UtcNow - _cachedAt < UpgradeCostCacheDuration)
                return _cachedUpgradeCosts;
        }

        IReadOnlyList<EconomyUpgradeCostDto> costs;
        if (_connectionFactory.IsConfigured)
        {
            var rows = new List<EconomyUpgradeCostDto>();
            await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand("""
                select level_from, level_to, required_copy_count, required_resource_gold, required_stardust
                from card_upgrade_costs
                order by level_from, level_to;
                """, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                rows.Add(new EconomyUpgradeCostDto(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                    reader.GetInt64(3), reader.GetInt64(4)));
            costs = rows.Count > 0 ? rows : DefaultUpgradeCosts();
        }
        else
        {
            costs = DefaultUpgradeCosts();
        }

        lock (_cacheLock)
        {
            _cachedUpgradeCosts = costs;
            _cachedAt = DateTimeOffset.UtcNow;
        }

        return costs;
    }

    public static IReadOnlyList<EconomyUpgradeCostDto> DefaultUpgradeCosts()
    {
        var costs = new List<EconomyUpgradeCostDto>();
        for (var level = 0; level < CardUpgradeRules.MaxLevel; level++)
        {
            if (CardUpgradeRules.TryGetNextUpgradeCost(level, out var cost))
                costs.Add(new EconomyUpgradeCostDto(cost.LevelFrom, cost.LevelTo, cost.RequiredCopyCount,
                    cost.RequiredResourceGold, cost.RequiredStardust));
        }

        return costs;
    }
}
