using Npgsql;
using Project333.PvpServer.AccountOperations;

namespace Project333.PvpServer.Auth;

// 2026-12-12 (CC-20261212-07): the shop sells Stardust (upgrade material) for account gold.
// Same wallet-first lock order and idempotent operation receipt as ticket purchases.
public sealed partial class GuestAuthService
{
    // CC-20261213-02: 50 gold (was 33).
    public const long StardustPurchaseGoldCost = Economy.EconomyRules.StardustPurchaseGoldCost;
    public const int StardustPurchaseMaxCount = 100;
    private const string StardustPurchaseOperation = "stardust_purchase";

    public async Task<PurchaseStardustResponse> PurchaseStardustAsync(
        AuthenticatedAccount account,
        PurchaseStardustRequest? request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(account);
        var requestId = AccountOperationReceipt.ParseRequestId(request?.RequestId);
        var count = request?.StardustCount ?? 1;
        if (count <= 0 || count > StardustPurchaseMaxCount)
            throw new AuthServiceException("invalid_stardust_count",
                $"Stardust purchase count must be between 1 and {StardustPurchaseMaxCount}.");

        var resourceGoldCost = checked(StardustPurchaseGoldCost * count);
        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        var currentWallet = await AccountOperationReceipt.LockWalletAsync(
            connection, transaction, account.Account.Id, cancellationToken);
        var fingerprint = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var previous = await AccountOperationReceipt.FindAsync<PurchaseStardustResponse>(connection, transaction,
            account.Account.Id, requestId, StardustPurchaseOperation, fingerprint, cancellationToken);
        if (previous != null)
        {
            await transaction.CommitAsync(cancellationToken);
            return previous with { Account = account.Account, Wallet = currentWallet, Replayed = true };
        }

        ThrowIfPriceMismatch(request?.ExpectedUnitGoldCost, StardustPurchaseGoldCost, "별의 조각");
        WalletDto wallet;
        await using (var spend = new NpgsqlCommand("""
            update user_wallets
               set resource_gold = resource_gold - @cost,
                   stardust = stardust + @count,
                   updated_at = now()
             where account_id = @accountId
               and resource_gold >= @cost
             returning resource_gold, tickets, stardust;
            """, connection, transaction))
        {
            spend.Parameters.AddWithValue("accountId", account.Account.Id);
            spend.Parameters.AddWithValue("cost", resourceGoldCost);
            spend.Parameters.AddWithValue("count", (long)count);
            await using var reader = await spend.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                throw new AuthServiceException("insufficient_resource_gold",
                    $"Not enough resource gold. Stardust purchase requires {resourceGoldCost} gold.");
            wallet = new WalletDto(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2));
        }

        await using (var ledger = new NpgsqlCommand("""
            insert into account_transactions(account_id, transaction_type, resource_gold_delta, stardust_delta, source_table)
            values (@accountId, 'purchase', @goldDelta, @stardustDelta, 'stardust_purchase');
            """, connection, transaction))
        {
            ledger.Parameters.AddWithValue("accountId", account.Account.Id);
            ledger.Parameters.AddWithValue("goldDelta", -resourceGoldCost);
            ledger.Parameters.AddWithValue("stardustDelta", (long)count);
            await ledger.ExecuteNonQueryAsync(cancellationToken);
        }

        var response = new PurchaseStardustResponse(
            account.Account, wallet, count, resourceGoldCost, requestId.ToString("D"));
        await AccountOperationReceipt.SaveAsync(connection, transaction, account.Account.Id, requestId,
            StardustPurchaseOperation, fingerprint, response, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    // CC-20261213-02: purchases carry the unit price the app showed. A missing price (old app) or a
    // different price is rejected before any charge. Replays of committed receipts are checked earlier.
    private static void ThrowIfPriceMismatch(long? expectedUnitGoldCost, long currentUnitGoldCost, string productName)
    {
        var problem = Economy.EconomyRules.CheckExpectedUnitPrice(expectedUnitGoldCost, currentUnitGoldCost);
        if (problem == Economy.EconomyRules.ClientUpdateRequiredCode)
            throw new AuthServiceException(problem, "앱을 최신 버전으로 업데이트한 뒤 다시 시도해 주세요.");
        if (problem != null)
            throw new AuthServiceException(problem,
                $"{productName} 가격이 골드 {currentUnitGoldCost}(으)로 바뀌었습니다. 가격을 확인한 뒤 다시 시도해 주세요.");
    }

    // CC-20261213-02 (docs/economy_design.md §9): every new account gets the 신규 마스터 기프트 once,
    // in the same transaction that creates the account. The campaign row comes from migration 0034.
    public static readonly Guid NewMasterGiftId = Guid.Parse("a3330000-0000-4000-8000-000000000001");

    private static async Task GrantNewMasterGiftAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            with granted as (
                insert into gift_inbox(gift_id, account_id, delivered_at)
                select c.id, @accountId, clock_timestamp()
                from gift_campaigns c
                where c.id = @giftId and c.auto_new_account
                on conflict (gift_id, account_id) do nothing
                returning gift_id
            )
            update gift_campaigns set recipient_count = recipient_count + 1
            where id in (select gift_id from granted);
            """, connection, transaction);
        command.Parameters.AddWithValue("accountId", accountId);
        command.Parameters.AddWithValue("giftId", NewMasterGiftId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
