using Npgsql;
using Project333.PvpServer.AccountOperations;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Economy;
using Project333.PvpServer.Persistence.Db;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.Cards;

// ExpectedUnitGoldCost is the per-copy price the app showed; it is required.
public sealed record PurchaseCardCopiesRequest(string? CardId, int? Quantity, string? RequestId = null,
    long? ExpectedUnitGoldCost = null);

public sealed record PurchaseCardCopiesResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    OwnedCardDto Card,
    int Quantity,
    long UnitGoldCost,
    long ResourceGoldCost,
    string RequestId,
    bool Replayed = false);

public sealed class CardCopyPurchaseServiceException(string code, string message, int statusCode = 409) : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}

/// <summary>
/// Direct card copy purchase (CC-20261213-03, docs/economy_design.md §5): any reward-eligible card can be bought
/// for account gold by rarity (Common 10, Uncommon 20, Rare 30, Unique 50, Legendary 100 per copy), but never
/// beyond the copies that card still needs for Lv.3. Same wallet-first lock order and receipts as the shop.
/// </summary>
public sealed class CardCopyPurchaseService
{
    public const string OperationType = "card_copy_purchase";
    private readonly DbConnectionFactory _connectionFactory;
    private readonly JsonCardDefinitionDatabase _database;

    public CardCopyPurchaseService(DbConnectionFactory connectionFactory)
        : this(connectionFactory, PrototypeCardDefinitions.LoadCardDefinitionDatabase()) { }

    public CardCopyPurchaseService(DbConnectionFactory connectionFactory, JsonCardDefinitionDatabase database)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public bool IsDatabaseConfigured => _connectionFactory.IsConfigured;

    public async Task<PurchaseCardCopiesResponse> PurchaseAsync(AuthenticatedAccount account,
        PurchaseCardCopiesRequest? request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(request?.RequestId);
        var quantity = request?.Quantity ?? 0;
        if (quantity <= 0 || quantity > EconomyRules.MaxCopyPurchaseQuantity)
            throw new CardCopyPurchaseServiceException("invalid_copy_quantity",
                $"Quantity must be between 1 and {EconomyRules.MaxCopyPurchaseQuantity}.", 400);
        var card = ResolvePurchasableCard(request?.CardId);
        var unitGoldCost = EconomyRules.CopyGoldCost(card.Rarity);

        await using var connection = await _connectionFactory.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        var wallet = await AccountOperationReceipt.LockWalletAsync(connection, transaction, account.Account.Id, ct);
        var fingerprint = System.Text.Json.JsonSerializer.Serialize(new { CardId = card.Id, Quantity = quantity });
        var previous = await AccountOperationReceipt.FindAsync<PurchaseCardCopiesResponse>(connection, transaction,
            account.Account.Id, requestId, OperationType, fingerprint, ct);
        if (previous != null)
        {
            var current = await LoadOwnedAsync(connection, transaction, account.Account.Id, card.Id, lockRow: false, ct);
            await transaction.CommitAsync(ct);
            // Price and quantity describe the original purchase; wallet and card describe the current state.
            return previous with { Account = account.Account, Wallet = wallet, Card = current, Replayed = true };
        }

        var priceProblem = EconomyRules.CheckExpectedUnitPrice(request?.ExpectedUnitGoldCost, unitGoldCost);
        if (priceProblem == EconomyRules.ClientUpdateRequiredCode)
            throw new CardCopyPurchaseServiceException(priceProblem, "앱을 최신 버전으로 업데이트한 뒤 다시 시도해 주세요.");
        if (priceProblem != null)
            throw new CardCopyPurchaseServiceException(priceProblem,
                $"카드 가격이 장당 골드 {unitGoldCost}(으)로 바뀌었습니다. 가격을 확인한 뒤 다시 시도해 주세요.");

        var owned = await LoadOwnedAsync(connection, transaction, account.Account.Id, card.Id, lockRow: true, ct);
        var costs = await CardCopyGrants.LoadCopyCostsAsync(connection, transaction, ct);
        var remaining = CardCopyGrants.RemainingCopiesToMax(owned.UpgradeLevel, owned.CopyCount, costs);
        if (remaining <= 0)
            throw new CardCopyPurchaseServiceException("card_copies_complete", "이 카드는 Lv.3까지 필요한 카드를 모두 모았습니다.");
        if (quantity > remaining)
            throw new CardCopyPurchaseServiceException("copy_purchase_exceeds_need",
                $"Lv.3까지 더 필요한 카드는 {remaining}장입니다.");

        var resourceGoldCost = checked(unitGoldCost * quantity);
        await using (var spend = new NpgsqlCommand("""
            update user_wallets set resource_gold=resource_gold-@cost, updated_at=now()
            where account_id=@id and resource_gold>=@cost returning resource_gold,tickets,stardust
            """, connection, transaction))
        {
            spend.Parameters.AddWithValue("id", account.Account.Id);
            spend.Parameters.AddWithValue("cost", resourceGoldCost);
            await using var reader = await spend.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                throw new CardCopyPurchaseServiceException("insufficient_resource_gold",
                    $"카드 {quantity}장 구매에는 골드 {resourceGoldCost}개가 필요합니다.");
            wallet = new WalletDto(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2));
        }

        OwnedCardDto updated;
        await using (var grant = new NpgsqlCommand("""
            insert into user_card_collection(account_id,card_id,copy_count,upgrade_level)
            values(@id,@card,@count,0)
            on conflict(account_id,card_id) do update
            set copy_count=user_card_collection.copy_count+excluded.copy_count,updated_at=now()
            returning card_id,copy_count,upgrade_level
            """, connection, transaction))
        {
            grant.Parameters.AddWithValue("id", account.Account.Id);
            grant.Parameters.AddWithValue("card", owned.CardId);
            grant.Parameters.AddWithValue("count", quantity);
            await using var reader = await grant.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            updated = new OwnedCardDto(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2));
        }

        await using (var ledger = new NpgsqlCommand("""
            insert into account_transactions(account_id,transaction_type,resource_gold_delta,card_id,card_count_delta,source_table,source_id)
            values(@id,'purchase',@gold,@card,@count,'account_operation_receipts',@request)
            """, connection, transaction))
        {
            ledger.Parameters.AddWithValue("id", account.Account.Id);
            ledger.Parameters.AddWithValue("gold", -resourceGoldCost);
            ledger.Parameters.AddWithValue("card", owned.CardId);
            ledger.Parameters.AddWithValue("count", quantity);
            ledger.Parameters.AddWithValue("request", requestId);
            await ledger.ExecuteNonQueryAsync(ct);
        }

        var response = new PurchaseCardCopiesResponse(account.Account, wallet, updated, quantity, unitGoldCost,
            resourceGoldCost, requestId.ToString("D"));
        await AccountOperationReceipt.SaveAsync(connection, transaction, account.Account.Id, requestId,
            OperationType, fingerprint, response, ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    private JsonCardDefinitionRecord ResolvePurchasableCard(string? requestedCardId)
    {
        var id = requestedCardId?.Trim();
        if (string.IsNullOrWhiteSpace(id))
            throw new CardCopyPurchaseServiceException("invalid_card_id", "CardId is required.", 400);
        var card = (_database.Cards ?? new List<JsonCardDefinitionRecord>())
            .FirstOrDefault(c => c != null && string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
        if (card == null)
            throw new CardCopyPurchaseServiceException("card_definition_not_found", $"Card definition '{id}' was not found.", 404);
        if (!RewardCardEligibility.IsRewardableCard(card) || EconomyRules.CopyGoldCost(card.Rarity) <= 0)
            throw new CardCopyPurchaseServiceException("card_not_purchasable", "이 카드는 구매할 수 없습니다.");
        return card;
    }

    private static async Task<OwnedCardDto> LoadOwnedAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, string cardId, bool lockRow, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            "select card_id, copy_count, upgrade_level from user_card_collection where account_id=@id and lower(card_id)=lower(@card)"
            + (lockRow ? " for update" : string.Empty), connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("card", cardId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new OwnedCardDto(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2))
            : new OwnedCardDto(cardId, 0, 0);
    }
}
