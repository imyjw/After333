using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using Project333.PvpServer.AccountOperations;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Cards;
using Project333.PvpServer.Persistence.Db;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Shop;

public sealed class CardPackService
{
    // CC-20261213-02: 5 cards for 33 gold (was 10 cards). Receipts are checked against their own stored
    // cost and cards so earlier 10-card purchases still replay.
    public const long ResourceGoldCost = Economy.EconomyRules.CardPackGoldCost;
    public const int CardsPerPack = Economy.EconomyRules.CardPackCardCount;
    public const int MaxPurchaseCount = 100;
    public const int MaxReceiptCards = 10;
    public const string OperationType = "card_pack_purchase";
    // AG-20261213-02: Shop purchases now credit user_pack_inventory (general_5 + quantity) instead of drawing immediately.
    // Earlier CardPack5/CardPack10 immediate-draw receipts remain readable and replayable.
    private const string Fingerprint = "{\"ProductId\":\"CardPackInventory5\"}";
    private static readonly string[] ReceiptFingerprints = { Fingerprint, "{\"ProductId\":\"CardPack5\"}", "{\"ProductId\":\"CardPack10\"}" };
    private readonly DbConnectionFactory _connectionFactory;
    private readonly JsonCardDefinitionDatabase _database;
    private static readonly CardRarity[] Rarities =
        { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare, CardRarity.Unique, CardRarity.Legendary };

    public CardPackService(DbConnectionFactory connectionFactory)
        : this(connectionFactory, PrototypeCardDefinitions.LoadCardDefinitionDatabase()) { }

    public CardPackService(DbConnectionFactory connectionFactory, JsonCardDefinitionDatabase database)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool IsDatabaseConfigured => _connectionFactory.IsConfigured;

    public async Task<PurchaseCardPackResponse> PurchaseAsync(AuthenticatedAccount account,
        PurchaseCardPackRequest? request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(request?.RequestId);
        var count = request?.PackCount ?? 1;
        if (count < 1 || count > MaxPurchaseCount)
            throw new CardPackServiceException("invalid_pack_count", $"카드팩 구매 수량은 1~{MaxPurchaseCount}개입니다.", 400);
        var totalCost = checked(ResourceGoldCost * count);
        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        // Same lock/order as purchase, upgrade and durable operation resolution.
        var wallet = await AccountOperationReceipt.LockWalletAsync(connection, transaction, account.Account.Id, ct);
        var original = await LoadReceiptAsync(connection, transaction, account.Account.Id, requestId, ct);
        if (original != null)
        {
            // Pre-inventory draws also represented exactly one paid pack.
            if ((original.PackCount > 0 ? original.PackCount : 1) != count)
                throw new AccountOperationException("request_id_conflict", "RequestId already used for a different pack quantity.");
            var currentInventory = await PackInventoryService.LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
            await transaction.CommitAsync(ct);
            return original with { Replayed = true, Account = account.Account, Wallet = wallet, PackInventory = currentInventory };
        }
        var priceProblem = Economy.EconomyRules.CheckExpectedUnitPrice(request?.ExpectedUnitGoldCost, ResourceGoldCost);
        if (priceProblem == Economy.EconomyRules.ClientUpdateRequiredCode)
            throw new CardPackServiceException(priceProblem, "앱을 최신 버전으로 업데이트한 뒤 다시 시도해 주세요.");
        if (priceProblem != null)
            throw new CardPackServiceException(priceProblem, $"카드팩 가격이 골드 {ResourceGoldCost}(으)로 바뀌었습니다. 가격을 확인한 뒤 다시 시도해 주세요.");
        if (wallet.ResourceGold < totalCost)
            throw new CardPackServiceException("insufficient_resource_gold", $"카드팩 구매에는 골드 {totalCost}개가 필요합니다.");
        // Validate pack pool health before charging so the player can never buy an unopenable pack.
        _ = CalculateCardProbabilities(_database, Economy.EconomyRules.GeneralCardPackKind);

        await using (var spend = new NpgsqlCommand("""
            update user_wallets set resource_gold=resource_gold-@cost, updated_at=now()
            where account_id=@id and resource_gold>=@cost returning resource_gold,tickets,stardust
            """, connection, transaction))
        {
            spend.Parameters.AddWithValue("id", account.Account.Id);
            spend.Parameters.AddWithValue("cost", totalCost);
            await using var reader = await spend.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                throw new CardPackServiceException("insufficient_resource_gold", $"카드팩 구매에는 골드 {totalCost}개가 필요합니다.");
            wallet = new WalletDto(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2));
        }
        const string packId = Economy.EconomyRules.GeneralCardPackKind;
        await PackInventoryService.GrantPacksAsync(connection, transaction, account.Account.Id, packId, count, ct);
        await WritePackPurchaseLedgerAsync(connection, transaction, account.Account.Id, requestId, packId, count, -totalCost, ct);
        var inventory = await PackInventoryService.LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
        var response = new PurchaseCardPackResponse(
            requestId.ToString("D"),
            false,
            totalCost,
            account.Account,
            wallet,
            Array.Empty<string>(),
            0,
            Array.Empty<Economy.CardCopyConversionDto>(),
            packId,
            count,
            inventory);
        // Charge, pack inventory increment, ledger and receipt commit together.
        await AccountOperationReceipt.SaveAsync(connection, transaction, account.Account.Id, requestId,
            OperationType, Fingerprint, response, ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    public async Task<PurchaseCardPackResponse> GetPurchaseAsync(AuthenticatedAccount account,
        string? rawRequestId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(rawRequestId);
        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        var wallet = await AccountOperationReceipt.LockWalletAsync(connection, transaction, account.Account.Id, ct);
        var original = await LoadReceiptAsync(connection, transaction, account.Account.Id, requestId, ct)
            ?? throw new CardPackServiceException("card_pack_purchase_not_found", "카드팩 구매 내역이 없습니다.", 404);
        var inventory = await PackInventoryService.LoadInventoryAsync(connection, transaction, account.Account.Id, ct);
        await transaction.CommitAsync(ct);
        return original with { Replayed = true, Account = account.Account, Wallet = wallet, PackInventory = inventory };
    }

    public static CardRarity ResolveRarity(int roll)
    {
        if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
        return roll < 40 ? CardRarity.Common : roll < 70 ? CardRarity.Uncommon :
            roll < 88 ? CardRarity.Rare : roll < 97 ? CardRarity.Unique : CardRarity.Legendary;
    }

    public static int RarityWeightPercent(CardRarity rarity) => rarity switch
    {
        CardRarity.Common => 40,
        CardRarity.Uncommon => 30,
        CardRarity.Rare => 18,
        CardRarity.Unique => 9,
        CardRarity.Legendary => 3,
        _ => 0,
    };

    public static IReadOnlyList<string> DrawCardIds(JsonCardDefinitionDatabase database, Func<int, int>? next = null,
        int cardCount = CardsPerPack)
    {
        return DrawCardIdsCore(database, fixedRarity: null, cardCount, next);
    }

    // AG-20261213-01 (docs/economy_design.md §8): unified draw path for both general_5 and rarity_*_5 packs.
    public static IReadOnlyList<string> DrawCardIds(JsonCardDefinitionDatabase database, string packKind,
        Func<int, int>? next = null)
    {
        if (!Economy.EconomyRules.TryResolveCardPackSpec(packKind, out var fixedRarity, out var cardCount))
            throw new ArgumentException($"Unknown card pack kind '{packKind}'.", nameof(packKind));
        return DrawCardIdsCore(database, fixedRarity, cardCount, next);
    }

    // AG-20261213-01 (docs/economy_design.md §14): per-card drop probability for a pack kind using the
    // exact same RewardCardEligibility pool as DrawCardIds, ready for future cash-shop odds disclosure.
    public static IReadOnlyList<CardPackCardProbability> CalculateCardProbabilities(
        JsonCardDefinitionDatabase database, string packKind)
    {
        ArgumentNullException.ThrowIfNull(database);
        if (!Economy.EconomyRules.TryResolveCardPackSpec(packKind, out var fixedRarity, out _))
            throw new ArgumentException($"Unknown card pack kind '{packKind}'.", nameof(packKind));

        var pools = BuildEligiblePools(database);
        if (fixedRarity.HasValue)
        {
            var rarity = fixedRarity.Value;
            if (!pools.TryGetValue(rarity, out var pool) || pool.Length == 0)
                throw new CardPackServiceException("card_pack_pool_unavailable", "카드팩을 잠시 구매할 수 없습니다.", 503);
            var probability = 1.0 / pool.Length;
            return pool
                .OrderBy(card => card.Id, StringComparer.Ordinal)
                .Select(card => new CardPackCardProbability(card.Id, rarity, probability))
                .ToArray();
        }

        if (Rarities.Any(rarity => !pools.TryGetValue(rarity, out var pool) || pool.Length == 0))
            throw new CardPackServiceException("card_pack_pool_unavailable", "카드팩을 잠시 구매할 수 없습니다.", 503);

        var probabilities = new List<CardPackCardProbability>();
        foreach (var rarity in Rarities)
        {
            var pool = pools[rarity];
            var probability = (RarityWeightPercent(rarity) / 100.0) / pool.Length;
            foreach (var card in pool.OrderBy(c => c.Id, StringComparer.Ordinal))
                probabilities.Add(new CardPackCardProbability(card.Id, rarity, probability));
        }

        return probabilities;
    }

    private static IReadOnlyList<string> DrawCardIdsCore(JsonCardDefinitionDatabase database, CardRarity? fixedRarity,
        int cardCount, Func<int, int>? next)
    {
        ArgumentNullException.ThrowIfNull(database);
        if (cardCount <= 0) throw new ArgumentOutOfRangeException(nameof(cardCount));
        next ??= RandomNumberGenerator.GetInt32;
        var pools = BuildEligiblePools(database);
        if (fixedRarity.HasValue)
        {
            if (!pools.TryGetValue(fixedRarity.Value, out var fixedPool) || fixedPool.Length == 0)
                throw new CardPackServiceException("card_pack_pool_unavailable", "카드팩을 잠시 구매할 수 없습니다.", 503);
            var fixedResult = new string[cardCount];
            for (var index = 0; index < fixedResult.Length; index++)
            {
                var selected = next(fixedPool.Length);
                if (selected < 0 || selected >= fixedPool.Length) throw new ArgumentOutOfRangeException(nameof(next));
                fixedResult[index] = fixedPool[selected].Id;
            }
            return fixedResult;
        }

        // Never silently normalize away a promised rarity. Reject before any charge.
        if (Rarities.Any(rarity => !pools.TryGetValue(rarity, out var pool) || pool.Length == 0))
            throw new CardPackServiceException("card_pack_pool_unavailable", "카드팩을 잠시 구매할 수 없습니다.", 503);
        var result = new string[cardCount];
        for (var index = 0; index < result.Length; index++)
        {
            var pool = pools[ResolveRarity(next(100))];
            var selected = next(pool.Length);
            if (selected < 0 || selected >= pool.Length) throw new ArgumentOutOfRangeException(nameof(next));
            result[index] = pool[selected].Id;
        }
        return result;
    }

    private static Dictionary<CardRarity, JsonCardDefinitionRecord[]> BuildEligiblePools(JsonCardDefinitionDatabase database)
    {
        var eligible = (database.Cards ?? new List<JsonCardDefinitionRecord>())
            .Where(RewardCardEligibility.IsRewardableCard).ToArray();
        if (eligible.Select(card => card.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != eligible.Length)
            throw new CardPackServiceException("card_pack_pool_unavailable", "카드팩을 잠시 구매할 수 없습니다.", 503);
        return eligible.GroupBy(card => card.Rarity).ToDictionary(group => group.Key, group => group.ToArray());
    }

    private static async Task<PurchaseCardPackResponse?> LoadReceiptAsync(NpgsqlConnection connection,
        NpgsqlTransaction transaction, Guid accountId, Guid requestId, CancellationToken ct)
    {
        PurchaseCardPackResponse? receipt;
        try
        {
            receipt = await AccountOperationReceipt.FindAsync<PurchaseCardPackResponse>(connection, transaction,
                accountId, requestId, OperationType, ReceiptFingerprints, ct);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or NotSupportedException)
        { throw ReceiptUnavailable(); }
        if (receipt != null)
        {
            var isInventoryReceipt = receipt.PackCount > 0 && !string.IsNullOrWhiteSpace(receipt.PackId);
            if (!Guid.TryParseExact(receipt.RequestId, "D", out var storedId) || storedId != requestId ||
                receipt.Account == null || receipt.Account.Id != accountId || receipt.Wallet == null ||
                receipt.ResourceGoldCost <= 0 || receipt.Wallet.ResourceGold < 0 || receipt.Wallet.Tickets < 0 ||
                receipt.CardIds == null)
                throw ReceiptUnavailable();
            if (isInventoryReceipt)
            {
                if (receipt.CardIds.Count != 0) throw ReceiptUnavailable();
            }
            else if (receipt.CardIds.Count <= 0 || receipt.CardIds.Count > MaxReceiptCards ||
                receipt.CardIds.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 128 || id != id.Trim()))
            {
                throw ReceiptUnavailable();
            }
        }
        await VerifyReceiptLedgerAsync(connection, transaction, accountId, requestId, receipt, ct);
        // Current eligibility is deliberately not checked: a committed original draw must survive pool revisions.
        return receipt;
    }

    private static async Task VerifyReceiptLedgerAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, Guid requestId, PurchaseCardPackResponse? receipt, CancellationToken ct)
    {
        await using var query = new NpgsqlCommand("""
            select card_id,card_count_delta,resource_gold_delta,pack_id,pack_count_delta from account_transactions
            where account_id=@id and source_table='account_operation_receipts' and source_id=@request
            """, connection, transaction);
        query.Parameters.AddWithValue("id", accountId);
        query.Parameters.AddWithValue("request", requestId);
        await using var rows = await query.ExecuteReaderAsync(ct);
        var isInventoryReceipt = receipt != null && receipt.PackCount > 0 && !string.IsNullOrWhiteSpace(receipt.PackId);
        var grants = new Dictionary<string, int>(StringComparer.Ordinal);
        var conversionGold = new Dictionary<string, long>(StringComparer.Ordinal);
        var chargeCount = 0;
        var inventoryRowCount = 0;
        while (await rows.ReadAsync(ct))
        {
            // A payment whose receipt was removed must never become a new charge.
            if (receipt == null) throw ReceiptUnavailable();
            var gold = rows.GetInt64(2);
            if (isInventoryReceipt)
            {
                if (!rows.IsDBNull(0) || rows.IsDBNull(3) || rows.IsDBNull(4)) throw ReceiptUnavailable();
                if (gold != -receipt.ResourceGoldCost ||
                    !string.Equals(rows.GetString(3), receipt.PackId, StringComparison.Ordinal) ||
                    rows.GetInt32(4) != receipt.PackCount)
                    throw ReceiptUnavailable();
                inventoryRowCount++;
                continue;
            }
            if (rows.IsDBNull(1)) throw ReceiptUnavailable();
            var count = rows.GetInt32(1);
            if (rows.IsDBNull(0))
            {
                // The charge must match the receipt's own stored cost, not today's price.
                if (count != 0 || gold != -receipt.ResourceGoldCost) throw ReceiptUnavailable();
                chargeCount++;
            }
            else if (count == 0 && gold > 0)
            {
                // CC-20261213-03: a spare copy that became gold (count 0, gold +N).
                if (!conversionGold.TryAdd(rows.GetString(0), gold)) throw ReceiptUnavailable();
            }
            else
            {
                var id = rows.GetString(0);
                if (string.IsNullOrWhiteSpace(id) || count <= 0 || gold != 0 || !grants.TryAdd(id, count))
                    throw ReceiptUnavailable();
            }
        }
        if (receipt == null) return;
        if (isInventoryReceipt)
        {
            if (inventoryRowCount != 1) throw ReceiptUnavailable();
            return;
        }
        var expected = receipt.CardIds.GroupBy(id => id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var converted = new Dictionary<string, (int Copies, long Gold)>(StringComparer.Ordinal);
        foreach (var conversion in receipt.SurplusConversions ?? Array.Empty<Economy.CardCopyConversionDto>())
            if (conversion == null || conversion.Copies <= 0 || conversion.Gold <= 0 ||
                !converted.TryAdd(conversion.CardId, (conversion.Copies, conversion.Gold)))
                throw ReceiptUnavailable();
        // Every drawn copy either went to the collection or became gold, and the ledger matches the receipt.
        if (chargeCount != 1 || receipt.SurplusGold != converted.Values.Sum(c => c.Gold) ||
            grants.Keys.Concat(converted.Keys).Any(id => !expected.ContainsKey(id)) ||
            expected.Any(group => (grants.TryGetValue(group.Key, out var granted) ? granted : 0)
                + (converted.TryGetValue(group.Key, out var spare) ? spare.Copies : 0) != group.Value) ||
            conversionGold.Count != converted.Count ||
            converted.Any(pair => !conversionGold.TryGetValue(pair.Key, out var ledgerGold) || ledgerGold != pair.Value.Gold))
            throw ReceiptUnavailable();
    }

    private static CardPackServiceException ReceiptUnavailable() => new(
        "card_pack_receipt_unavailable", "카드팩 구매 내역을 확인할 수 없습니다.");

    private static async Task WritePackPurchaseLedgerAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, Guid requestId, string packId, int packCount, long goldDelta, CancellationToken ct)
    {
        await using var ledger = new NpgsqlCommand("""
            insert into account_transactions(account_id,transaction_type,resource_gold_delta,pack_id,pack_count_delta,source_table,source_id)
            values(@id,'purchase',@gold,@pack,@count,'account_operation_receipts',@request)
            """, connection, transaction);
        ledger.Parameters.AddWithValue("id", accountId);
        ledger.Parameters.AddWithValue("gold", goldDelta);
        ledger.Parameters.AddWithValue("pack", packId);
        ledger.Parameters.AddWithValue("count", packCount);
        ledger.Parameters.AddWithValue("request", requestId);
        await ledger.ExecuteNonQueryAsync(ct);
    }
}
