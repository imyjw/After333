using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Cards;
using Project333.PvpServer.Economy;
using Project333.Runtime.Infrastructure.Data;

// Economy phase 2 (CC-20261213-03, docs/economy_design.md §5, §6) against the fresh isolated database only:
// direct card copy purchase and spare-copy gold conversion.
static class EconomyPhaseTwoChecks
{
    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration configuration,
        Action<string> pass, CancellationToken ct)
    {
        Require(db.Database == "after333_run_authority" && db.Host == "127.0.0.1" && db.Port == 15439,
            "Economy checks require the isolated authority database.");
        var database = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
        var rewardable = database.Cards!.Where(RewardCardEligibility.IsRewardableCard).ToArray();
        var common = rewardable.First(c => c.Rarity == CardRarity.Common);
        var legendary = rewardable.First(c => c.Rarity == CardRarity.Legendary);
        var nonReward = database.Cards!.First(c => c != null && !string.IsNullOrWhiteSpace(c.Id) && !RewardCardEligibility.IsRewardableCard(c));

        var config = await Send(http, null, HttpMethod.Get, "/economy/config", null, ct);
        var copyGold = Field(config.Body, "copyGold");
        var spareGold = Field(config.Body, "surplusCopyGold");
        Require(config.Status == HttpStatusCode.OK && Int(config.Body, "version") == EconomyConfigService.ConfigVersion
            && Long(copyGold, "common") == 10 && Long(copyGold, "uncommon") == 20 && Long(copyGold, "rare") == 30
            && Long(copyGold, "unique") == 50 && Long(copyGold, "legendary") == 100
            && Long(spareGold, "common") == 1 && Long(spareGold, "uncommon") == 2 && Long(spareGold, "rare") == 3
            && Long(spareGold, "unique") == 5 && Long(spareGold, "legendary") == 10,
            "Economy config must carry copy prices 10/20/30/50/100 and spare-copy gold 1/2/3/5/10.");
        pass("economy config reports direct copy prices 10/20/30/50/100 and spare-copy gold 1/2/3/5/10 by rarity");

        var account = await Register(http, "economy-copies", ct);
        var token = account.SessionToken;
        var id = account.Account.Id;
        await Sql(db, "update user_wallets set resource_gold=5000 where account_id=@id", ct, ("id", id));
        var before = await Wallet(db, id, ct);
        async Task<(HttpStatusCode Status, JsonElement Body)> Buy(string cardId, int quantity, long? price, string? requestId = null) =>
            await Send(http, token, HttpMethod.Post, "/cards/purchase-copies", price.HasValue
                ? new { requestId = requestId ?? Guid.NewGuid().ToString("D"), cardId, quantity, expectedUnitGoldCost = price.Value }
                : new { requestId = requestId ?? Guid.NewGuid().ToString("D"), cardId, quantity }, ct);
        var noPrice = await Buy(common.Id, 1, null);
        var stale = await Buy(common.Id, 1, 5);
        var zero = await Buy(common.Id, 0, 10);
        var master = await Buy(nonReward.Id, 1, 10);
        Require((int)noPrice.Status == 409 && ErrorCode(noPrice.Body) == "client_update_required"
            && (int)stale.Status == 409 && ErrorCode(stale.Body) == "price_changed"
            && (int)zero.Status == 400 && ErrorCode(zero.Body) == "invalid_copy_quantity"
            && (int)master.Status == 409 && ErrorCode(master.Body) == "card_not_purchasable"
            && await Wallet(db, id, ct) == before && await Copies(db, id, common.Id, ct) == 0,
            "Copy purchases without the shown price, with a stale price, a zero quantity or a non-reward card must not charge: "
            + string.Join(", ", new[] { noPrice, stale, zero, master }.Select(r => (int)r.Status + "/" + ErrorCode(r.Body))));

        var buyId = Guid.NewGuid().ToString("D");
        var bought = await Buy(common.Id, 3, 10, buyId);
        Require(bought.Status == HttpStatusCode.OK && Int(bought.Body, "quantity") == 3 && Long(bought.Body, "resourceGoldCost") == 30
            && Int(Field(bought.Body, "card"), "copyCount") == 3
            && await Wallet(db, id, ct) == before - 30 && await Copies(db, id, common.Id, ct) == 3
            && await Scalar(db, "select count(*) from account_transactions where account_id=@id and source_id=@r and card_count_delta=3 and resource_gold_delta=-30",
                ct, ("id", id), ("r", Guid.Parse(buyId))) == 1,
            "Three common copies must cost 30 gold, add 3 copies and write one purchase ledger row.");
        var replay = await Buy(common.Id, 3, null, buyId);
        Require(replay.Status == HttpStatusCode.OK && Field(replay.Body, "replayed").GetBoolean()
            && await Wallet(db, id, ct) == before - 30 && await Copies(db, id, common.Id, ct) == 3,
            "A committed copy purchase must replay (even from an old app) without charging again.");
        var legendaryBuy = await Buy(legendary.Id, 2, 100);
        Require(legendaryBuy.Status == HttpStatusCode.OK && Long(legendaryBuy.Body, "resourceGoldCost") == 200
            && await Wallet(db, id, ct) == before - 230,
            "Legendary copies must cost 100 gold each.");
        pass("direct copy purchase charges the rarity price once, replays without charging and refuses old-app, stale, zero and non-reward requests");

        // 3 + 10 + 30 = 43 copies take a card from Lv.0 to Lv.3. At 40 copies only 3 more can be bought.
        await Sql(db, "update user_card_collection set copy_count=40,upgrade_level=0 where account_id=@id and card_id=@card", ct,
            ("id", id), ("card", common.Id));
        var tooMany = await Buy(common.Id, 4, 10);
        var exact = await Buy(common.Id, 3, 10);
        var complete = await Buy(common.Id, 1, 10);
        await Sql(db, "update user_card_collection set copy_count=12,upgrade_level=2 where account_id=@id and card_id=@card", ct,
            ("id", id), ("card", common.Id));
        var lv2 = await Buy(common.Id, 19, 10);
        var lv2Exact = await Buy(common.Id, 18, 10);
        Require((int)tooMany.Status == 409 && ErrorCode(tooMany.Body) == "copy_purchase_exceeds_need"
            && exact.Status == HttpStatusCode.OK && (int)complete.Status == 409 && ErrorCode(complete.Body) == "card_copies_complete"
            && (int)lv2.Status == 409 && ErrorCode(lv2.Body) == "copy_purchase_exceeds_need" && lv2Exact.Status == HttpStatusCode.OK,
            "Purchases must stop at the copies still needed for Lv.3 (40 held at Lv.0 → 3 more; 12 held at Lv.2 → 18 more).");
        pass("copy purchase never goes beyond the copies a card still needs for Lv.3 (43 total from Lv.0, 30 at Lv.2)");

        // Spare-copy conversion planning: a card one copy short keeps one and turns the rest into gold.
        await using (var transaction = await db.BeginTransactionAsync(ct))
        {
            await Sql(db, "update user_card_collection set copy_count=42,upgrade_level=0 where account_id=@id and card_id=@card", ct,
                ("id", id), ("card", legendary.Id), transaction);
            var plan = await CardCopyGrants.PlanAsync(db, transaction, id,
                new Dictionary<string, int> { [legendary.Id] = 3, [common.Id] = 2, ["Master"] = 1 }, database, ct);
            await transaction.RollbackAsync(ct);
            var legendaryConversion = plan.Converted.SingleOrDefault(c => c.CardId == legendary.Id);
            var commonConversion = plan.Converted.SingleOrDefault(c => c.CardId == common.Id);
            Require(plan.Granted.TryGetValue(legendary.Id, out var keptLegendary) && keptLegendary == 1
                && legendaryConversion is { Copies: 2, Gold: 20 }
                && !plan.Granted.ContainsKey(common.Id) && commonConversion is { Copies: 2, Gold: 2 }
                && plan.ConvertedGold == 22,
                "Conversion must fill the copies still needed and turn the rest into gold by rarity (legendary 10, common 1).");
        }
        pass("spare-copy planning fills what each card still needs and converts the rest (legendary 10 gold, common 1 gold per copy)");

        // Every reward card complete: buying a shop pack credits inventory, then opening it turns all 5 copies into gold.
        foreach (var card in rewardable)
            await Sql(db, "insert into user_card_collection(account_id,card_id,copy_count,upgrade_level) values(@id,@card,43,0) on conflict(account_id,card_id) do update set copy_count=43,upgrade_level=0",
                ct, ("id", id), ("card", card.Id));
        var collectionBefore = await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@id", ct, ("id", id));
        var goldBefore = (await Wallet(db, id, ct));
        var packId = Guid.NewGuid().ToString("D");
        var pack = await Send(http, token, HttpMethod.Post, "/shop/purchase-card-pack", new { requestId = packId, expectedUnitGoldCost = 33 }, ct);
        Require(pack.Status == HttpStatusCode.OK && Int(pack.Body, "packCount") == 1 && await Wallet(db, id, ct) == goldBefore - 33,
            "Buying a shop pack charges 33 gold and stores 1 unopened pack in inventory.");
        var openId = Guid.NewGuid().ToString("D");
        var opened = await Send(http, token, HttpMethod.Post, "/packs/open",
            new { packId = EconomyRules.GeneralCardPackKind, count = 1, requestId = openId }, ct);
        var packCards = Field(opened.Body, "cardIds").EnumerateArray().Select(c => c.GetString()!).ToArray();
        var expectedSpare = packCards.Sum(cardId => EconomyRules.SurplusCopyGold(rewardable.Single(r => r.Id == cardId).Rarity));
        var conversions = Field(opened.Body, "surplusConversions").EnumerateArray().ToArray();
        Require(opened.Status == HttpStatusCode.OK && packCards.Length == 5 && Long(opened.Body, "surplusGold") == expectedSpare
            && conversions.Sum(c => Int(c, "copies")) == 5
            && await Wallet(db, id, ct) == goldBefore - 33 + expectedSpare
            && await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@id", ct, ("id", id)) == collectionBefore
            && await Scalar(db, "select coalesce(sum(resource_gold_delta),0) from account_transactions where account_id=@id and source_table='pack_openings' and transaction_type='surplus_conversion'",
                ct, ("id", id)) == expectedSpare,
            "Opening a pack of complete cards must turn all 5 copies into gold by rarity with conversion ledger rows.");
        var lookup = await Send(http, token, HttpMethod.Get, "/packs/openings/" + openId, null, ct);
        Require(lookup.Status == HttpStatusCode.OK && Long(lookup.Body, "surplusGold") == expectedSpare
            && Field(lookup.Body, "cardIds").EnumerateArray().Select(c => c.GetString()).SequenceEqual(packCards),
            "An opening receipt with converted copies must still verify and restore.");
        pass("buying and opening a pack of cards that already have every copy for Lv.3 turns all 5 copies into gold; the receipt verifies and restores");
    }

    private static async Task<GameIdAuthResponse> Register(HttpClient http, string label, CancellationToken ct)
    {
        var response = await Send(http, null, HttpMethod.Post, "/auth/register", new
            { gameId = "copies." + Guid.NewGuid().ToString("N")[..12], password = "Synthetic_Only_333!", displayName = label, clientVersion = "0.1.0-dev" }, ct);
        Require(response.Status == HttpStatusCode.OK, "Synthetic economy account registration failed: " + response.Status);
        return JsonSerializer.Deserialize<GameIdAuthResponse>(response.Body.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private static async Task<long> Wallet(NpgsqlConnection db, Guid accountId, CancellationToken ct) =>
        await Scalar(db, "select resource_gold from user_wallets where account_id=@id", ct, ("id", accountId));

    private static async Task<long> Copies(NpgsqlConnection db, Guid accountId, string cardId, CancellationToken ct) =>
        await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@id and card_id=@card", ct,
            ("id", accountId), ("card", cardId));

    private static async Task Sql(NpgsqlConnection db, string sql, CancellationToken ct, (string Name, object Value) a,
        (string Name, object Value) b, NpgsqlTransaction? transaction = null)
    {
        await using var command = new NpgsqlCommand(sql, db, transaction);
        command.Parameters.AddWithValue(a.Name, a.Value);
        command.Parameters.AddWithValue(b.Name, b.Value);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task Sql(NpgsqlConnection db, string sql, CancellationToken ct, (string Name, object Value) a)
    {
        await using var command = new NpgsqlCommand(sql, db);
        command.Parameters.AddWithValue(a.Name, a.Value);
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
    private static int Int(JsonElement value, string name) => Field(value, name).GetInt32();
    private static long Long(JsonElement value, string name) => Field(value, name).GetInt64();
    private static string? ErrorCode(JsonElement body) =>
        body.ValueKind == JsonValueKind.Object && (body.TryGetProperty("error", out var e) || body.TryGetProperty("Error", out e))
            ? Field(e, "code").GetString() : null;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
