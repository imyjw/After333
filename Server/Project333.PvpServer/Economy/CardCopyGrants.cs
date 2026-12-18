using Npgsql;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Economy;

// A card's copies that went to the collection are not listed here; these copies became gold instead.
public sealed record CardCopyConversionDto(string CardId, int Copies, long Gold);

public sealed record CardCopyGrantPlan(
    IReadOnlyDictionary<string, int> Granted,
    IReadOnlyList<CardCopyConversionDto> Converted)
{
    public long ConvertedGold => Converted.Sum(c => c.Gold);
    public static CardCopyGrantPlan Empty { get; } = new(
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), Array.Empty<CardCopyConversionDto>());
}

/// <summary>
/// Spare-copy gold conversion (CC-20261213-03, docs/economy_design.md §6). A card needs only so many copies to
/// reach Lv.3 (3 + 10 + 30 under migration 0034). Random card rewards first fill what each card still needs;
/// the rest becomes gold by rarity (Common 1, Uncommon 2, Rare 3, Unique 5, Legendary 10).
/// Copies an account already held above the need before this change stay as they are.
/// Callers must lock user_wallets first: this locks the matching user_card_collection rows (wallet → collection).
/// </summary>
public static class CardCopyGrants
{
    public const string ConversionTransactionType = "surplus_conversion";

    public static IReadOnlyDictionary<string, int> CountCopies(IEnumerable<string> cardIds) =>
        cardIds.Where(id => !string.IsNullOrWhiteSpace(id)).GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

    /// <summary>Copies still needed to take a card from <paramref name="level"/> to the max level.</summary>
    public static int RemainingCopiesToMax(int level, int copyCount, IReadOnlyDictionary<int, int> copiesByLevelFrom)
    {
        var needed = 0;
        for (var from = Math.Max(0, level); from < CardUpgradeRules.MaxLevel; from++)
            needed += copiesByLevelFrom.TryGetValue(from, out var copies) ? copies : 0;
        return Math.Max(0, needed - Math.Max(0, copyCount));
    }

    public static async Task<IReadOnlyDictionary<int, int>> LoadCopyCostsAsync(NpgsqlConnection connection,
        NpgsqlTransaction transaction, CancellationToken ct)
    {
        var costs = new Dictionary<int, int>();
        await using var command = new NpgsqlCommand(
            "select level_from, required_copy_count from card_upgrade_costs where level_to = level_from + 1;",
            connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) costs[reader.GetInt32(0)] = reader.GetInt32(1);
        return costs;
    }

    public static async Task<CardCopyGrantPlan> PlanAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, IReadOnlyDictionary<string, int> drawnCopies, JsonCardDefinitionDatabase database, CancellationToken ct)
    {
        var drawn = drawnCopies.Where(pair => pair.Value > 0 && !string.IsNullOrWhiteSpace(pair.Key))
            .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.First().Key, group => group.Sum(pair => pair.Value), StringComparer.OrdinalIgnoreCase);
        if (drawn.Count == 0) return CardCopyGrantPlan.Empty;

        var costs = await LoadCopyCostsAsync(connection, transaction, ct);
        var owned = new Dictionary<string, (int Copies, int Level)>(StringComparer.OrdinalIgnoreCase);
        await using (var command = new NpgsqlCommand("""
            select card_id, copy_count, upgrade_level from user_card_collection
            where account_id=@account and lower(card_id) = any(@ids)
            order by card_id
            for update;
            """, connection, transaction))
        {
            command.Parameters.AddWithValue("account", accountId);
            command.Parameters.AddWithValue("ids", drawn.Keys.Select(id => id.ToLowerInvariant()).ToArray());
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) owned[reader.GetString(0)] = (reader.GetInt32(1), reader.GetInt32(2));
        }

        var records = (database.Cards ?? new List<JsonCardDefinitionRecord>())
            .Where(card => card != null && !string.IsNullOrWhiteSpace(card.Id))
            .GroupBy(card => card.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var granted = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var converted = new List<CardCopyConversionDto>();
        foreach (var (cardId, count) in drawn.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            owned.TryGetValue(cardId, out var row);
            // A card without a definition or a gold rate (should not happen for reward cards) keeps every copy.
            var hasRate = records.TryGetValue(cardId, out var record) && EconomyRules.SurplusCopyGold(record.Rarity) > 0;
            var need = hasRate ? RemainingCopiesToMax(row.Level, row.Copies, costs) : count;
            var grant = Math.Min(count, need);
            if (grant > 0) granted[cardId] = grant;
            var spare = count - grant;
            if (spare > 0) converted.Add(new CardCopyConversionDto(cardId, spare, spare * EconomyRules.SurplusCopyGold(record!.Rarity)));
        }

        return new CardCopyGrantPlan(granted, converted);
    }

    /// <summary>One 'surplus_conversion' ledger row per converted card (count 0, gold +N) under the reward's source.</summary>
    public static async Task WriteConversionLedgerAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, IReadOnlyList<CardCopyConversionDto> conversions, string sourceTable, Guid sourceId, CancellationToken ct)
    {
        foreach (var conversion in conversions)
        {
            await using var command = new NpgsqlCommand("""
                insert into account_transactions(account_id,transaction_type,resource_gold_delta,card_id,card_count_delta,source_table,source_id)
                values(@account,@type,@gold,@card,0,@source,@id);
                """, connection, transaction);
            command.Parameters.AddWithValue("account", accountId);
            command.Parameters.AddWithValue("type", ConversionTransactionType);
            command.Parameters.AddWithValue("gold", conversion.Gold);
            command.Parameters.AddWithValue("card", conversion.CardId);
            command.Parameters.AddWithValue("source", sourceTable);
            command.Parameters.AddWithValue("id", sourceId);
            await command.ExecuteNonQueryAsync(ct);
        }
    }
}
