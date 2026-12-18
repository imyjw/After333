using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using Project333.PvpServer.AccountOperations;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Economy;
using Project333.PvpServer.Persistence.Db;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Shop;

/// <summary>
/// Authoritative unopened card-pack inventory and opening service (AG-20261213-02).
/// Cards are drawn ONLY when opened here via CardPackService.DrawCardIds, using strict lock ordering
/// (user_wallets -> user_pack_inventory -> user_card_collection) and idempotent operation receipts.
/// </summary>
public sealed class PackInventoryService
{
    public const string OperationType = "pack_open";
    public const int MaxBatchOpenCount = 50;

    private static readonly Dictionary<string, int> CanonicalPackOrder = EconomyRules.AllCardPackKinds
        .Select((id, index) => (id, index))
        .ToDictionary(pair => pair.id, pair => pair.index, StringComparer.OrdinalIgnoreCase);

    private readonly DbConnectionFactory _connectionFactory;
    private readonly JsonCardDefinitionDatabase _database;

    public PackInventoryService(DbConnectionFactory connectionFactory)
        : this(connectionFactory, PrototypeCardDefinitions.LoadCardDefinitionDatabase()) { }

    public PackInventoryService(DbConnectionFactory connectionFactory, JsonCardDefinitionDatabase database)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool IsDatabaseConfigured => _connectionFactory.IsConfigured;

    public async Task<IReadOnlyList<PackInventoryItemDto>> GetInventoryForAccountAsync(
        Guid accountId, CancellationToken ct)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        return await LoadInventoryAsync(connection, null, accountId, ct);
    }

    public async Task<PackInventoryResponse> GetInventoryAsync(
        AuthenticatedAccount account, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        var packs = await LoadInventoryAsync(connection, null, account.Account.Id, ct);
        return new PackInventoryResponse(account.Account, account.Wallet, packs, packs.Sum(p => p.Quantity));
    }

    public static async Task GrantPacksAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        string packId,
        int quantity,
        CancellationToken ct)
    {
        if (quantity <= 0) return;
        await using var command = new NpgsqlCommand("""
            insert into user_pack_inventory(account_id, pack_id, quantity)
            values (@accountId, @packId, @quantity)
            on conflict (account_id, pack_id) do update
            set quantity = user_pack_inventory.quantity + excluded.quantity,
                updated_at = now();
            """, connection, transaction);
        command.Parameters.AddWithValue("accountId", accountId);
        command.Parameters.AddWithValue("packId", packId);
        command.Parameters.AddWithValue("quantity", quantity);
        await command.ExecuteNonQueryAsync(ct);
    }

    public static async Task<IReadOnlyList<PackInventoryItemDto>> LoadInventoryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid accountId,
        CancellationToken ct)
    {
        var items = new List<PackInventoryItemDto>();
        await using var command = new NpgsqlCommand("""
            select pack_id, quantity
            from user_pack_inventory
            where account_id = @accountId and quantity > 0;
            """, connection, transaction);
        command.Parameters.AddWithValue("accountId", accountId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var packId = reader.GetString(0);
            var quantity = reader.GetInt32(1);
            if (!string.IsNullOrWhiteSpace(packId) && quantity > 0)
                items.Add(new PackInventoryItemDto(packId, quantity));
        }

        return items
            .OrderBy(item => CanonicalPackOrder.TryGetValue(item.PackId, out var order) ? order : int.MaxValue)
            .ThenBy(item => item.PackId, StringComparer.Ordinal)
            .ToArray();
    }

    public async Task<OpenCardPackResponse> OpenAsync(
        AuthenticatedAccount account,
        OpenCardPackRequest? request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(request?.RequestId);
        var packId = request?.PackId?.Trim() ?? string.Empty;
        if (!EconomyRules.TryResolveCardPackSpec(packId, out _, out _))
            throw new CardPackServiceException("invalid_pack_id", "알 수 없는 카드팩 종류입니다.", 400);
        var count = request?.Count ?? 1;
        if (count < 1 || count > MaxBatchOpenCount)
            throw new CardPackServiceException("invalid_pack_open_count", $"한 번에 열 수 있는 카드팩 수는 1~{MaxBatchOpenCount}개입니다.", 400);

        var fingerprint = BuildFingerprint(packId, count);

        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);

        // Strict lock order: user_wallets -> receipt check -> user_pack_inventory -> user_card_collection.
        var wallet = await AccountOperationReceipt.LockWalletAsync(connection, transaction, account.Account.Id, ct);
        var existing = await LoadReceiptAsync(connection, transaction, account.Account.Id, requestId, fingerprint, ct);
        if (existing != null)
        {
            var currentInventory = await LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
            var currentRemaining = currentInventory
                .FirstOrDefault(item => string.Equals(item.PackId, existing.PackId, StringComparison.OrdinalIgnoreCase))
                ?.Quantity ?? 0;
            await transaction.CommitAsync(ct);
            return existing with
            {
                Replayed = true,
                Account = account.Account,
                Wallet = wallet,
                RemainingPackCount = currentRemaining,
                PackInventory = currentInventory,
            };
        }

        int remainingAfterDebit;
        await using (var debit = new NpgsqlCommand("""
            update user_pack_inventory
            set quantity = quantity - @count, updated_at = now()
            where account_id = @accountId and pack_id = @packId and quantity >= @count
            returning quantity;
            """, connection, transaction))
        {
            debit.Parameters.AddWithValue("accountId", account.Account.Id);
            debit.Parameters.AddWithValue("packId", packId);
            debit.Parameters.AddWithValue("count", count);
            var scalar = await debit.ExecuteScalarAsync(ct);
            if (scalar is not int remaining)
                throw new CardPackServiceException("insufficient_card_packs", "보유한 카드팩이 부족합니다.", 409);
            remainingAfterDebit = remaining;
        }

        // Draw cards for each pack in the batch through the single CardPackService path.
        var drawnPacks = new List<IReadOnlyList<string>>(count);
        var allCardIds = new List<string>(count * EconomyRules.CardPackCardCount);
        for (var i = 0; i < count; i++)
        {
            var drawn = CardPackService.DrawCardIds(_database, packId);
            drawnPacks.Add(drawn);
            allCardIds.AddRange(drawn);
        }

        // Snapshot before-state of drawn cards while locking user_card_collection (wallet already locked).
        var copyCosts = await CardCopyGrants.LoadCopyCostsAsync(connection, transaction, ct);
        var beforeCollection = await LoadLockedBeforeCollectionAsync(connection, transaction, account.Account.Id, allCardIds, ct);

        var plan = await CardCopyGrants.PlanAsync(
            connection, transaction, account.Account.Id,
            CardCopyGrants.CountCopies(allCardIds), _database, ct);

        // Compute exact per-card reveal results in draw order (NEW!, +1, or spare-copy gold conversion).
        var cardDefs = (_database.Cards ?? new List<JsonCardDefinitionRecord>())
            .Where(card => card != null && !string.IsNullOrWhiteSpace(card.Id))
            .GroupBy(card => card.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var runningCopies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var runningLevels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var runningRemainingNeed = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var seenInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cardId in allCardIds.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            beforeCollection.TryGetValue(cardId, out var row);
            runningCopies[cardId] = row.Copies;
            runningLevels[cardId] = row.Level;
            var hasRate = cardDefs.TryGetValue(cardId, out var def) && EconomyRules.SurplusCopyGold(def.Rarity) > 0;
            runningRemainingNeed[cardId] = hasRate
                ? CardCopyGrants.RemainingCopiesToMax(row.Level, row.Copies, copyCosts)
                : int.MaxValue;
        }

        var packEntries = new List<OpenedPackBatchEntryDto>(count);
        foreach (var drawn in drawnPacks)
        {
            var cardResults = new List<OpenedCardResultDto>(drawn.Count);
            foreach (var cardId in drawn)
            {
                var copiesBefore = runningCopies[cardId];
                var levelBefore = runningLevels[cardId];
                var isNew = copiesBefore == 0 && levelBefore == 0 && seenInBatch.Add(cardId);
                var need = runningRemainingNeed[cardId];
                if (need > 0)
                {
                    if (need != int.MaxValue) runningRemainingNeed[cardId] = need - 1;
                    runningCopies[cardId] = copiesBefore + 1;
                    cardResults.Add(new OpenedCardResultDto(cardId, isNew, copiesBefore, levelBefore, false, 0));
                }
                else
                {
                    var gold = cardDefs.TryGetValue(cardId, out var def) ? EconomyRules.SurplusCopyGold(def.Rarity) : 0;
                    cardResults.Add(new OpenedCardResultDto(cardId, false, copiesBefore, levelBefore, true, gold));
                }
            }
            packEntries.Add(new OpenedPackBatchEntryDto(packId, cardResults));
        }

        // Apply spare-copy gold to wallet if any copies converted.
        if (plan.ConvertedGold > 0)
        {
            await using var creditGold = new NpgsqlCommand("""
                update user_wallets
                set resource_gold = resource_gold + @surplus, updated_at = now()
                where account_id = @accountId
                returning resource_gold, tickets, stardust;
                """, connection, transaction);
            creditGold.Parameters.AddWithValue("accountId", account.Account.Id);
            creditGold.Parameters.AddWithValue("surplus", plan.ConvertedGold);
            await using var reader = await creditGold.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                throw new CardPackServiceException("wallet_not_found", "계정 지갑을 찾을 수 없습니다.");
            wallet = new WalletDto(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2));
        }

        // Persist permanent pack_openings audit row.
        Guid openingId;
        await using (var insertOpening = new NpgsqlCommand("""
            insert into pack_openings(
                account_id, pack_id, granted_cards, request_id, opened_count, surplus_gold_delta, surplus_conversions)
            values (
                @accountId, @packId, cast(@grantedCards as jsonb), @requestId, @openedCount, @surplusGold, cast(@conversions as jsonb))
            returning id;
            """, connection, transaction))
        {
            insertOpening.Parameters.AddWithValue("accountId", account.Account.Id);
            insertOpening.Parameters.AddWithValue("packId", packId);
            insertOpening.Parameters.AddWithValue("grantedCards", JsonSerializer.Serialize(allCardIds));
            insertOpening.Parameters.AddWithValue("requestId", requestId);
            insertOpening.Parameters.AddWithValue("openedCount", count);
            insertOpening.Parameters.AddWithValue("surplusGold", plan.ConvertedGold);
            insertOpening.Parameters.AddWithValue("conversions", JsonSerializer.Serialize(plan.Converted));
            openingId = (Guid)(await insertOpening.ExecuteScalarAsync(ct))!;
        }

        // Ledger: pack consumption (-count).
        await using (var packLedger = new NpgsqlCommand("""
            insert into account_transactions(
                account_id, transaction_type, pack_id, pack_count_delta, source_table, source_id)
            values (@accountId, 'pack_open', @packId, @packDelta, 'pack_openings', @openingId);
            """, connection, transaction))
        {
            packLedger.Parameters.AddWithValue("accountId", account.Account.Id);
            packLedger.Parameters.AddWithValue("packId", packId);
            packLedger.Parameters.AddWithValue("packDelta", -count);
            packLedger.Parameters.AddWithValue("openingId", openingId);
            await packLedger.ExecuteNonQueryAsync(ct);
        }

        // Apply kept card copies to collection + ledger.
        foreach (var group in plan.Granted.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            await using var grant = new NpgsqlCommand("""
                insert into user_card_collection(account_id, card_id, copy_count, upgrade_level)
                values (@accountId, @cardId, @count, 0)
                on conflict (account_id, card_id) do update
                set copy_count = user_card_collection.copy_count + excluded.copy_count,
                    updated_at = now();
                insert into account_transactions(
                    account_id, transaction_type, card_id, card_count_delta, source_table, source_id)
                values (@accountId, 'pack_open', @cardId, @count, 'pack_openings', @openingId);
                """, connection, transaction);
            grant.Parameters.AddWithValue("accountId", account.Account.Id);
            grant.Parameters.AddWithValue("cardId", group.Key);
            grant.Parameters.AddWithValue("count", group.Value);
            grant.Parameters.AddWithValue("openingId", openingId);
            await grant.ExecuteNonQueryAsync(ct);
        }

        await CardCopyGrants.WriteConversionLedgerAsync(
            connection, transaction, account.Account.Id, plan.Converted, "pack_openings", openingId, ct);

        var inventoryAfter = await LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
        var response = new OpenCardPackResponse(
            requestId.ToString("D"),
            false,
            packId,
            count,
            account.Account,
            wallet,
            packEntries,
            allCardIds,
            plan.ConvertedGold,
            plan.Converted,
            remainingAfterDebit,
            inventoryAfter);

        await AccountOperationReceipt.SaveAsync(
            connection, transaction, account.Account.Id, requestId, OperationType, fingerprint, response, ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    public async Task<OpenCardPackResponse> GetOpeningAsync(
        AuthenticatedAccount account,
        string? rawRequestId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(rawRequestId);
        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        var wallet = await AccountOperationReceipt.LockWalletAsync(connection, transaction, account.Account.Id, ct);
        var original = await LoadReceiptByIdAsync(connection, transaction, account.Account.Id, requestId, ct)
            ?? throw new CardPackServiceException("card_pack_opening_not_found", "카드팩 개봉 내역이 없습니다.", 404);
        var inventory = await LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
        var remaining = inventory
            .FirstOrDefault(item => string.Equals(item.PackId, original.PackId, StringComparison.OrdinalIgnoreCase))
            ?.Quantity ?? 0;
        await transaction.CommitAsync(ct);
        return original with
        {
            Replayed = true,
            Account = account.Account,
            Wallet = wallet,
            RemainingPackCount = remaining,
            PackInventory = inventory,
        };
    }

    private static string BuildFingerprint(string packId, int count) =>
        JsonSerializer.Serialize(new { PackId = packId, Count = count });

    private static async Task<Dictionary<string, (int Copies, int Level)>> LoadLockedBeforeCollectionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        IReadOnlyList<string> cardIds,
        CancellationToken ct)
    {
        var result = new Dictionary<string, (int Copies, int Level)>(StringComparer.OrdinalIgnoreCase);
        var distinct = cardIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (distinct.Length == 0) return result;

        await using var command = new NpgsqlCommand("""
            select card_id, copy_count, upgrade_level
            from user_card_collection
            where account_id = @accountId and lower(card_id) = any(@ids)
            order by card_id
            for update;
            """, connection, transaction);
        command.Parameters.AddWithValue("accountId", accountId);
        command.Parameters.AddWithValue("ids", distinct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            result[reader.GetString(0)] = (reader.GetInt32(1), reader.GetInt32(2));
        return result;
    }

    private static async Task<OpenCardPackResponse?> LoadReceiptAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        Guid requestId,
        string fingerprint,
        CancellationToken ct)
    {
        OpenCardPackResponse? receipt;
        try
        {
            receipt = await AccountOperationReceipt.FindAsync<OpenCardPackResponse>(
                connection, transaction, accountId, requestId, OperationType, fingerprint, ct);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or NotSupportedException)
        {
            throw ReceiptUnavailable();
        }
        ValidateStoredReceipt(receipt, accountId, requestId);
        return receipt;
    }

    private static async Task<OpenCardPackResponse?> LoadReceiptByIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        Guid requestId,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("""
            select operation_type, response_json::text
            from account_operation_receipts
            where account_id = @id and request_id = @request;
            """, connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("request", requestId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        if (reader.GetString(0) != OperationType)
            throw new AccountOperationException("request_id_conflict", "RequestId already belongs to a different operation.");
        OpenCardPackResponse? receipt;
        try
        {
            receipt = JsonSerializer.Deserialize<OpenCardPackResponse>(reader.GetString(1));
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw ReceiptUnavailable();
        }
        ValidateStoredReceipt(receipt, accountId, requestId);
        return receipt ?? throw ReceiptUnavailable();
    }

    private static void ValidateStoredReceipt(OpenCardPackResponse? receipt, Guid accountId, Guid requestId)
    {
        if (receipt == null) return;
        if (!Guid.TryParseExact(receipt.RequestId, "D", out var storedId) || storedId != requestId ||
            receipt.Account == null || receipt.Account.Id != accountId || receipt.Wallet == null ||
            string.IsNullOrWhiteSpace(receipt.PackId) || receipt.OpenedCount <= 0 ||
            receipt.CardIds == null || receipt.CardIds.Count != receipt.OpenedCount * EconomyRules.CardPackCardCount ||
            receipt.Packs == null || receipt.Packs.Count != receipt.OpenedCount)
            throw ReceiptUnavailable();
    }

    private static CardPackServiceException ReceiptUnavailable() =>
        new("card_pack_receipt_unavailable", "카드팩 개봉 내역을 확인하지 못했습니다.", 500);
}
