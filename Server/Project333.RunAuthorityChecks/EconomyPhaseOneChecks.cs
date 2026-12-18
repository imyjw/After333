using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.AccountOperations;
using Project333.PvpServer.Auth;
using Project333.PvpServer.Economy;
using Project333.PvpServer.Shop;

// Economy phase 1 (CC-20261213-02, docs/economy_design.md §14) against the fresh isolated database only:
// the economy config the app shows, required purchase prices, 5-card packs with earlier 10-card receipts
// still replaying, and the 신규 마스터 기프트 for new accounts.
static class EconomyPhaseOneChecks
{
    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration configuration,
        Action<string> pass, CancellationToken ct)
    {
        Require(db.Database == "after333_run_authority" && db.Host == "127.0.0.1" && db.Port == 15439,
            "Economy checks require the isolated authority database.");

        var config = await Send(http, null, HttpMethod.Get, "/economy/config", null, ct);
        Require(config.Status == HttpStatusCode.OK, "Economy config must be readable without an account.");
        var costs = Field(config.Body, "upgradeCosts").EnumerateArray()
            .Select(c => (From: Int(c, "levelFrom"), To: Int(c, "levelTo"), Copies: Int(c, "copies"),
                Gold: Long(c, "gold"), Stardust: Long(c, "stardust"))).ToArray();
        Require(costs.SequenceEqual(new[] { (0, 1, 3, 10L, 1L), (1, 2, 10, 100L, 5L), (2, 3, 30, 333L, 20L) }),
            "Economy config must carry the charged upgrade costs 3/10/30, 10/100/333, 1/5/20 (migration 0034).");
        var daily = Field(config.Body, "dailyDungeon");
        Require(Long(config.Body, "cardPackGoldCost") == 33 && Int(config.Body, "cardPackCardCount") == 5
            && Long(config.Body, "stardustGoldCost") == 50
            && Long(config.Body, "ticketGoldCost") == EconomyRules.TicketPurchaseGoldCost(configuration)
            // The isolated script runs the server with PROJECT333_RUN_REWARD_RESOURCE_GOLD_PER_WIN=3; the code default is 10.
            && Long(config.Body, "runGoldPerWin") == 3 && EconomyRules.DefaultRunRewardGoldPerWin == 10
            && EconomyRules.RunCardPackCount(0) == 0 && EconomyRules.RunCardPackCount(1) == 1 && EconomyRules.RunCardPackCount(2) == 1
            && EconomyRules.RunCardPackCount(3) == 2 && EconomyRules.RunCardPackCount(33) == 17
            && Int(config.Body, "runStardustWinsPerReward") == 3
            && Long(daily, "goldReward") == 33 && Int(daily, "cardPackCards") == 5
            && Long(daily, "stardustReward") == 1 && Int(daily, "ticketReward") == 1,
            "Economy config must match the server's shop prices and rewards: " + config.Body.GetRawText());
        if (string.IsNullOrWhiteSpace(configuration["PROJECT333_REWARDED_AD_COOLDOWN_SECONDS"]))
            Require(Int(config.Body, "rewardedAdCooldownSeconds") == 5, "Default rewarded-ad cooldown is 5 seconds.");
        pass("economy config reports upgrade costs 3/10/30 · 10/100/333 · 1/5/20, a 5-card 33-gold pack, 50-gold Stardust and daily rewards");

        var account = await Register(http, "economy-gift", ct);
        var token = account.SessionToken;
        var id = account.Account.Id;
        var inbox = await Send(http, token, HttpMethod.Get, "/gifts", null, ct);
        var welcome = Field(inbox.Body, "gifts").EnumerateArray()
            .Where(g => Field(g, "giftId").GetString() == GuestAuthService.NewMasterGiftId.ToString("D")).ToArray();
        Require(inbox.Status == HttpStatusCode.OK && welcome.Length == 1
            && Field(welcome[0], "title").GetString() == "신규 마스터 기프트"
            && string.IsNullOrEmpty(TryString(welcome[0], "message"))
            && Int(welcome[0], "tickets") == 3 && Long(welcome[0], "resourceGold") == 333 && Long(welcome[0], "stardust") == 3
            && TryString(welcome[0], "expiresAtUtc") == null && Field(welcome[0], "status").GetString() == "unclaimed"
            && await Scalar(db, "select count(*) from gift_inbox where account_id=@id", ct, ("id", id)) == 1,
            "A new account must start with exactly one unclaimed 신규 마스터 기프트 (3 tickets, 333 gold, 3 Stardust, no expiry, no message).");
        var before = await Wallet(db, id, ct);
        var claim = await Send(http, token, HttpMethod.Post, "/gifts/" + GuestAuthService.NewMasterGiftId + "/claim", new { }, ct);
        var after = await Wallet(db, id, ct);
        Require(claim.Status == HttpStatusCode.OK
            && after == before with { Gold = before.Gold + 333, Tickets = before.Tickets + 3, Stardust = before.Stardust + 3 },
            "Claiming the 신규 마스터 기프트 must grant 3 tickets, 333 gold and 3 Stardust.");
        var again = await Send(http, token, HttpMethod.Post, "/gifts/" + GuestAuthService.NewMasterGiftId + "/claim", new { }, ct);
        Require(again.Status == HttpStatusCode.OK && await Wallet(db, id, ct) == after,
            "A second claim of the 신규 마스터 기프트 must not pay again.");
        var me = await Send(http, token, HttpMethod.Get, "/me", null, ct);
        Require(me.Status == HttpStatusCode.OK && Int(Field(me.Body, "economy"), "version") == EconomyConfigService.ConfigVersion,
            "/me must carry the economy config for the app.");
        pass("new accounts get one 신규 마스터 기프트 (3 tickets · 333 gold · 3 Stardust, no expiry or message) paid once; /me carries the economy config");

        var walletBeforePacks = await Wallet(db, id, ct);
        var missing = await Send(http, token, HttpMethod.Post, "/shop/purchase-card-pack", new { requestId = Guid.NewGuid().ToString("D") }, ct);
        var stale = await Send(http, token, HttpMethod.Post, "/shop/purchase-card-pack",
            new { requestId = Guid.NewGuid().ToString("D"), expectedUnitGoldCost = 10 }, ct);
        Require((int)missing.Status == 409 && ErrorCode(missing.Body) == "client_update_required"
            && (int)stale.Status == 409 && ErrorCode(stale.Body) == "price_changed"
            && await Wallet(db, id, ct) == walletBeforePacks
            && await Scalar(db, "select count(*) from account_operation_receipts where account_id=@id", ct, ("id", id)) == 0,
            "A card pack request without the shown price or with a stale price must be refused before any charge.");
        var ticketMissing = await Send(http, token, HttpMethod.Post, "/wallet/purchase-ticket",
            new { requestId = Guid.NewGuid().ToString("D"), ticketCount = 1 }, ct);
        var stardustStale = await Send(http, token, HttpMethod.Post, "/wallet/purchase-stardust",
            new { requestId = Guid.NewGuid().ToString("D"), stardustCount = 1, expectedUnitGoldCost = 33 }, ct);
        Require((int)ticketMissing.Status == 409 && ErrorCode(ticketMissing.Body) == "client_update_required"
            && (int)stardustStale.Status == 409 && ErrorCode(stardustStale.Body) == "price_changed"
            && await Wallet(db, id, ct) == walletBeforePacks,
            "Ticket and Stardust purchases without the shown price or with a stale price must not charge.");
        pass("card pack, ticket and Stardust requests from an old app (no price) or with a stale price are refused before any charge");

        var packId = Guid.NewGuid().ToString("D");
        var paid = await Send(http, token, HttpMethod.Post, "/shop/purchase-card-pack", new { requestId = packId, expectedUnitGoldCost = 33 }, ct);
        var cards = Field(paid.Body, "cardIds").EnumerateArray().Select(c => c.GetString()!).ToArray();
        Require(paid.Status == HttpStatusCode.OK && cards.Length == 0 && Long(paid.Body, "resourceGoldCost") == 33
            && Field(paid.Body, "packId").GetString() == EconomyRules.GeneralCardPackKind
            && Int(paid.Body, "packCount") == 1
            && await Wallet(db, id, ct) == walletBeforePacks with { Gold = walletBeforePacks.Gold - 33 }
            && await Scalar(db, "select coalesce(quantity,0) from user_pack_inventory where account_id=@id and pack_id=@pack", ct,
                ("id", id), ("pack", EconomyRules.GeneralCardPackKind)) == 1
            && await Scalar(db, "select coalesce(sum(pack_count_delta),0) from account_transactions where account_id=@id and source_id=@r", ct,
                ("id", id), ("r", Guid.Parse(packId))) == 1,
            "A shop card pack must cost 33 gold and grant 1 unopened general_5 pack in user_pack_inventory (AG-20261213-02).");
        var replay = await Send(http, token, HttpMethod.Post, "/shop/purchase-card-pack", new { requestId = packId }, ct);
        var lookup = await Send(http, token, HttpMethod.Get, "/shop/card-pack-purchases/" + packId, null, ct);
        Require(replay.Status == HttpStatusCode.OK && Field(replay.Body, "replayed").GetBoolean()
            && Field(replay.Body, "packId").GetString() == EconomyRules.GeneralCardPackKind
            && Int(replay.Body, "packCount") == 1
            && lookup.Status == HttpStatusCode.OK
            && Field(lookup.Body, "packId").GetString() == EconomyRules.GeneralCardPackKind
            && await Wallet(db, id, ct) == walletBeforePacks with { Gold = walletBeforePacks.Gold - 33 }
            && await Scalar(db, "select coalesce(quantity,0) from user_pack_inventory where account_id=@id and pack_id=@pack", ct,
                ("id", id), ("pack", EconomyRules.GeneralCardPackKind)) == 1,
            "A committed pack purchase must replay (even without a price, as an old app retry) without charging or granting a second pack.");
        pass("a card pack costs 33 gold for 1 unopened pack in inventory; committed purchases replay without a second charge");

        // A purchase committed before this change: 10 cards under the earlier product key.
        var legacyId = Guid.NewGuid();
        var legacyCards = new[] { "firebolt", "Goblin", "A-301", "Goblin", "Meteor", "firebolt", "Goblin", "A-301", "Meteor", "firebolt" };
        await using (var transaction = await db.BeginTransactionAsync(ct))
        {
            await AccountOperationReceipt.SaveAsync(db, transaction, id, legacyId, CardPackService.OperationType,
                "{\"ProductId\":\"CardPack10\"}",
                new PurchaseCardPackResponse(legacyId.ToString("D"), false, 33, account.Account, account.Wallet, legacyCards), ct);
            await Ledger(db, transaction, id, legacyId, null, 0, -33, ct);
            foreach (var group in legacyCards.GroupBy(c => c, StringComparer.Ordinal))
                await Ledger(db, transaction, id, legacyId, group.Key, group.Count(), 0, ct);
            await transaction.CommitAsync(ct);
        }
        var legacy = await Send(http, token, HttpMethod.Get, "/shop/card-pack-purchases/" + legacyId, null, ct);
        Require(legacy.Status == HttpStatusCode.OK
            && Field(legacy.Body, "cardIds").EnumerateArray().Select(c => c.GetString()).SequenceEqual(legacyCards)
            && Long(legacy.Body, "resourceGoldCost") == 33,
            "An earlier 10-card receipt must still restore with its own 10 cards.");
        pass("a card pack receipt committed before the change (10 cards, earlier product key) still restores its original 10 cards");
    }

    private sealed record WalletRow(long Gold, int Tickets, long Stardust);

    private static async Task<GameIdAuthResponse> Register(HttpClient http, string label, CancellationToken ct)
    {
        var response = await Send(http, null, HttpMethod.Post, "/auth/register", new
            { gameId = "economy." + Guid.NewGuid().ToString("N")[..12], password = "Synthetic_Only_333!", displayName = label, clientVersion = "0.1.0-dev" }, ct);
        Require(response.Status == HttpStatusCode.OK, "Synthetic economy account registration failed: " + response.Status);
        return JsonSerializer.Deserialize<GameIdAuthResponse>(response.Body.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private static async Task<WalletRow> Wallet(NpgsqlConnection db, Guid accountId, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("select resource_gold,tickets,stardust from user_wallets where account_id=@id", db);
        command.Parameters.AddWithValue("id", accountId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        Require(await reader.ReadAsync(ct), "Wallet missing.");
        return new WalletRow(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2));
    }

    private static async Task Ledger(NpgsqlConnection db, NpgsqlTransaction transaction, Guid accountId, Guid requestId,
        string? cardId, int count, long gold, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("""
            insert into account_transactions(account_id,transaction_type,resource_gold_delta,card_id,card_count_delta,source_table,source_id)
            values(@id,'purchase',@gold,@card,@count,'account_operation_receipts',@request)
            """, db, transaction);
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("gold", gold);
        command.Parameters.AddWithValue("card", NpgsqlTypes.NpgsqlDbType.Text, cardId == null ? DBNull.Value : cardId);
        command.Parameters.AddWithValue("count", count);
        command.Parameters.AddWithValue("request", requestId);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<long> Scalar(NpgsqlConnection db, string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, db);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return Convert.ToInt64(await command.ExecuteScalarAsync(ct));
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpClient http, string? token, HttpMethod method,
        string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        return (response.StatusCode, string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<JsonElement>(text));
    }

    private static JsonElement Field(JsonElement value, string name) =>
        value.EnumerateObject().First(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
    private static string? TryString(JsonElement value, string name)
    {
        foreach (var property in value.EnumerateObject())
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                return property.Value.ValueKind == JsonValueKind.Null ? null : property.Value.GetString();
        return null;
    }
    private static int Int(JsonElement value, string name) => Field(value, name).GetInt32();
    private static long Long(JsonElement value, string name) => Field(value, name).GetInt64();
    private static string? ErrorCode(JsonElement body) =>
        body.ValueKind == JsonValueKind.Object && (body.TryGetProperty("error", out var e) || body.TryGetProperty("Error", out e))
            ? Field(e, "code").GetString() : null;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
