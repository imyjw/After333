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
using Project333.PvpServer.Shop;
using Project333.Runtime.Infrastructure.Data;

// Economy phase 3 (AG-20261213-01, docs/economy_design.md §8, §14) against the fresh isolated database only:
// win-milestone rarity card packs, rarity-only draws, per-card odds calculation, spare-copy conversion on
// rarity packs, opened_packs receipt replay and backward compatibility with legacy receipts.
static class EconomyPhaseThreeChecks
{
    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration configuration,
        Action<string> pass, CancellationToken ct)
    {
        Require(db.Database == "after333_run_authority" && db.Host == "127.0.0.1" && db.Port == 15439,
            "Economy checks require the isolated authority database.");

        var database = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
        var rewardable = database.Cards!.Where(RewardCardEligibility.IsRewardableCard)
            .ToDictionary(card => card.Id, StringComparer.OrdinalIgnoreCase);

        // 1. Per-card odds calculation from RewardCardEligibility for all 6 pack kinds.
        var generalOdds = CardPackService.CalculateCardProbabilities(database, EconomyRules.GeneralCardPackKind);
        Require(generalOdds.Count == rewardable.Count &&
                Math.Abs(generalOdds.Sum(o => o.Probability) - 1.0) < 1e-9 &&
                generalOdds.All(o => rewardable.ContainsKey(o.CardId)),
            "general_5 odds must cover every RewardCardEligibility card and sum to 1.0.");
        foreach (var (rarity, expectedWeight) in new[]
                 {
                     (CardRarity.Common, 0.40), (CardRarity.Uncommon, 0.30), (CardRarity.Rare, 0.18),
                     (CardRarity.Unique, 0.09), (CardRarity.Legendary, 0.03)
                 })
        {
            var raritySum = generalOdds.Where(o => o.Rarity == rarity).Sum(o => o.Probability);
            Require(Math.Abs(raritySum - expectedWeight) < 1e-9,
                $"general_5 rarity sum for {rarity} must equal {expectedWeight}, got {raritySum}.");
        }

        foreach (var (packKind, expectedRarity) in new[]
                 {
                     (EconomyRules.CommonCardPackKind, CardRarity.Common),
                     (EconomyRules.UncommonCardPackKind, CardRarity.Uncommon),
                     (EconomyRules.RareCardPackKind, CardRarity.Rare),
                     (EconomyRules.UniqueCardPackKind, CardRarity.Unique),
                     (EconomyRules.LegendaryCardPackKind, CardRarity.Legendary),
                 })
        {
            var odds = CardPackService.CalculateCardProbabilities(database, packKind);
            var expectedPoolCount = rewardable.Values.Count(c => c.Rarity == expectedRarity);
            Require(odds.Count == expectedPoolCount &&
                    odds.All(o => o.Rarity == expectedRarity && Math.Abs(o.Probability - 1.0 / expectedPoolCount) < 1e-9) &&
                    Math.Abs(odds.Sum(o => o.Probability) - 1.0) < 1e-9,
                $"{packKind} odds must contain only {expectedRarity} rewardable cards with uniform probability summing to 1.0.");
        }
        pass("per-card odds calculation covers general_5 and all five rarity_*_5 packs from RewardCardEligibility");

        // 2. Milestone pack counts across all key win thresholds (0, 1, 2, 3, 5, 7, 10, 13, 20, 30, 33).
        var expectedSchedule = new (int Wins, int General, int C, int U, int R, int Q, int L)[]
        {
            (0, 0, 0, 0, 0, 0, 0),
            (1, 1, 0, 0, 0, 0, 0),
            (2, 1, 0, 0, 0, 0, 0),
            (3, 2, 1, 0, 0, 0, 0),
            (5, 3, 1, 1, 0, 0, 0),
            (7, 4, 1, 1, 1, 0, 0),
            (10, 5, 1, 1, 1, 1, 0),
            (13, 7, 1, 1, 1, 1, 1),
            (20, 10, 1, 1, 1, 1, 2),
            (30, 15, 1, 1, 1, 1, 3),
            (33, 17, 1, 1, 1, 1, 5),
        };
        foreach (var row in expectedSchedule)
        {
            var kinds = EconomyRules.RunOpenedCardPackKinds(row.Wins);
            Require(CountKind(kinds, EconomyRules.GeneralCardPackKind) == row.General &&
                    CountKind(kinds, EconomyRules.CommonCardPackKind) == row.C &&
                    CountKind(kinds, EconomyRules.UncommonCardPackKind) == row.U &&
                    CountKind(kinds, EconomyRules.RareCardPackKind) == row.R &&
                    CountKind(kinds, EconomyRules.UniqueCardPackKind) == row.Q &&
                    CountKind(kinds, EconomyRules.LegendaryCardPackKind) == row.L,
                $"RunOpenedCardPackKinds({row.Wins}) mismatch.");
        }

        // Claim real runs via HTTP /runs/claim-rewards for key milestones (0, 2, 3, 5, 7, 10, 13, 20, 30, 33).
        // AG-20261213-02: run rewards credit unopened general + rarity packs into user_pack_inventory;
        // cards are drawn only when opened via POST /packs/open in the Card Pack Opening scene.
        var account = await Register(http, "economy-p3-runs", ct);
        var token = account.SessionToken;
        var accountId = account.Account.Id;
        var cumulativeExpected = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in expectedSchedule.Where(r => r.Wins is 0 or 2 or 3 or 5 or 7 or 10 or 13 or 20 or 30 or 33))
        {
            var runId = await SeedCompletedRun(db, accountId, row.Wins, row.Wins == 33 ? 0 : 3, ct);
            var claimed = await Send(http, token, HttpMethod.Post, "/runs/claim-rewards", new { runId = runId.ToString("D") }, ct);
            Require(claimed.Status == HttpStatusCode.OK, $"Claim for {row.Wins} wins failed: {claimed.Status}");
            var reward = Field(claimed.Body, "reward");
            var rewardId = Guid.Parse(Field(reward, "id").GetString()!);
            var packRewards = ReadIntMap(Field(reward, "packRewards"));
            var expectedTotalPacks = row.General + row.C + row.U + row.R + row.Q + row.L;
            Require(Field(reward, "cardRewardItems").GetArrayLength() == 0 &&
                    Field(reward, "openedPacks").GetArrayLength() == 0 &&
                    packRewards.Values.Sum() == expectedTotalPacks &&
                    GetCount(packRewards, EconomyRules.GeneralCardPackKind) == row.General &&
                    GetCount(packRewards, EconomyRules.CommonCardPackKind) == row.C &&
                    GetCount(packRewards, EconomyRules.UncommonCardPackKind) == row.U &&
                    GetCount(packRewards, EconomyRules.RareCardPackKind) == row.R &&
                    GetCount(packRewards, EconomyRules.UniqueCardPackKind) == row.Q &&
                    GetCount(packRewards, EconomyRules.LegendaryCardPackKind) == row.L,
                $"{row.Wins} wins must credit exact unopened pack counts into reward.packRewards.");

            foreach (var (packKind, qty) in packRewards)
                cumulativeExpected[packKind] = cumulativeExpected.TryGetValue(packKind, out var prev) ? prev + qty : qty;

            // Pack reward ledger rows match the credited packs.
            var ledgerPacks = await Scalar(db,
                "select coalesce(sum(pack_count_delta),0)::bigint from account_transactions where account_id=@id and transaction_type='reward' and source_table='reward_grants' and source_id=@grant",
                ct, ("id", accountId), ("grant", rewardId));
            Require(ledgerPacks == expectedTotalPacks,
                $"{row.Wins} wins must record {expectedTotalPacks} reward pack ledger deltas, got {ledgerPacks}.");
        }

        // Verify /me and /packs/inventory report exact accumulated unopened packs, and zero cards drawn before opening!
        var invResp = await Send(http, token, HttpMethod.Get, "/packs/inventory", null, ct);
        var meResp = await Send(http, token, HttpMethod.Get, "/me", null, ct);
        Require(invResp.Status == HttpStatusCode.OK && meResp.Status == HttpStatusCode.OK,
            "/packs/inventory and /me must succeed.");
        Require(await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@id", ct, ("id", accountId)) == 0,
            "No cards may be drawn into collection before opening packs in CardPackOpening.");
        var invMap = Field(invResp.Body, "packs").EnumerateArray()
            .ToDictionary(p => Field(p, "packId").GetString()!, p => Int(p, "quantity"), StringComparer.OrdinalIgnoreCase);
        var meInvMap = Field(meResp.Body, "packInventory").EnumerateArray()
            .ToDictionary(p => Field(p, "packId").GetString()!, p => Int(p, "quantity"), StringComparer.OrdinalIgnoreCase);
        foreach (var (packKind, expectedQty) in cumulativeExpected)
            Require(GetCount(invMap, packKind) == expectedQty && GetCount(meInvMap, packKind) == expectedQty,
                $"/packs/inventory and /me mismatch for {packKind}: expected {expectedQty}.");

        // Open 1 pack of each of the 6 kinds via POST /packs/open and verify rarity enforcement, idempotent replay, and GET lookup.
        foreach (var packKind in EconomyRules.AllCardPackKinds)
        {
            var openReqId = Guid.NewGuid().ToString("D");
            var beforeQty = GetCount(invMap, packKind);
            var opened = await Send(http, token, HttpMethod.Post, "/packs/open",
                new { packId = packKind, count = 1, requestId = openReqId }, ct);
            Require(opened.Status == HttpStatusCode.OK &&
                    !Field(opened.Body, "replayed").GetBoolean() &&
                    Int(opened.Body, "openedCount") == 1 &&
                    Int(opened.Body, "remainingPackCount") == beforeQty - 1,
                $"Opening 1 {packKind} must succeed and decrement remaining count.");
            var cardIds = Field(opened.Body, "cardIds").EnumerateArray().Select(c => c.GetString()!).ToArray();
            Require(cardIds.Length == 5, $"{packKind} must draw 5 cards.");
            Require(EconomyRules.TryResolveCardPackSpec(packKind, out var fixedRarity, out _), $"Unknown {packKind}");
            foreach (var cardId in cardIds)
            {
                Require(rewardable.TryGetValue(cardId, out var def), $"Card '{cardId}' is not rewardable.");
                if (fixedRarity.HasValue)
                    Require(def!.Rarity == fixedRarity.Value, $"{packKind} drew {cardId} ({def.Rarity}), expected {fixedRarity.Value}.");
            }
            var replayOpen = await Send(http, token, HttpMethod.Post, "/packs/open",
                new { packId = packKind, count = 1, requestId = openReqId }, ct);
            var lookupOpen = await Send(http, token, HttpMethod.Get, "/packs/openings/" + openReqId, null, ct);
            Require(replayOpen.Status == HttpStatusCode.OK && Field(replayOpen.Body, "replayed").GetBoolean() &&
                    Field(replayOpen.Body, "cardIds").EnumerateArray().Select(c => c.GetString()).SequenceEqual(cardIds) &&
                    Int(replayOpen.Body, "remainingPackCount") == beforeQty - 1 &&
                    lookupOpen.Status == HttpStatusCode.OK &&
                    Field(lookupOpen.Body, "cardIds").EnumerateArray().Select(c => c.GetString()).SequenceEqual(cardIds),
                $"Replaying/looking up {packKind} opening must return identical cards without consuming another pack.");
            invMap[packKind] = beforeQty - 1;
        }
        pass("run rewards credit exact general + cumulative rarity packs to inventory; opening each kind enforces rarity, decrements inventory and replays cleanly");

        // 3. Batch opening ("모두 열기") + spare-copy gold conversion on rarity packs + concurrency race on last pack.
        var convAccount = await Register(http, "economy-p3-conv", ct);
        var convToken = convAccount.SessionToken;
        var convId = convAccount.Account.Id;
        foreach (var card in rewardable.Values)
        {
            await Sql(db,
                "insert into user_card_collection(account_id,card_id,copy_count,upgrade_level) values(@id,@card,43,0) on conflict(account_id,card_id) do update set copy_count=43,upgrade_level=0",
                ct, ("id", convId), ("card", card.Id));
        }
        var walletBefore = await Scalar(db, "select resource_gold from user_wallets where account_id=@id", ct, ("id", convId));
        var run33 = await SeedCompletedRun(db, convId, 33, 0, ct);
        var claim33 = await Send(http, convToken, HttpMethod.Post, "/runs/claim-rewards", new { runId = run33.ToString("D") }, ct);
        Require(claim33.Status == HttpStatusCode.OK, "33-win claim must succeed.");
        var runGold33 = Long(Field(claim33.Body, "reward"), "resourceGoldDelta");

        // Batch open all 5 Legendary packs at once ("모두 열기"): 25 Legendary copies -> 250 gold!
        var batchReqId = Guid.NewGuid().ToString("D");
        var batchOpen = await Send(http, convToken, HttpMethod.Post, "/packs/open",
            new { packId = EconomyRules.LegendaryCardPackKind, count = 5, requestId = batchReqId }, ct);
        Require(batchOpen.Status == HttpStatusCode.OK &&
                Int(batchOpen.Body, "openedCount") == 5 &&
                Int(batchOpen.Body, "remainingPackCount") == 0 &&
                Field(batchOpen.Body, "cardIds").GetArrayLength() == 25 &&
                Long(batchOpen.Body, "surplusGold") == 250 &&
                Field(batchOpen.Body, "surplusConversions").EnumerateArray().Sum(c => Int(c, "copies")) == 25 &&
                await Scalar(db, "select resource_gold from user_wallets where account_id=@id", ct, ("id", convId)) ==
                    walletBefore + runGold33 + 250 &&
                await Scalar(db,
                    "select coalesce(sum(resource_gold_delta),0)::bigint from account_transactions where account_id=@id and transaction_type='surplus_conversion' and source_table='pack_openings'",
                    ct, ("id", convId)) == 250,
            "Batch opening 5 Legendary packs with complete collection must convert all 25 copies to 250 gold.");

        // Concurrent opens against 1 remaining Unique pack: exactly 1 succeeds, 7 fail with insufficient_card_packs.
        var raceTasks = Enumerable.Range(0, 8).Select(_ => Send(http, convToken, HttpMethod.Post, "/packs/open",
            new { packId = EconomyRules.UniqueCardPackKind, count = 1, requestId = Guid.NewGuid().ToString("D") }, ct));
        var raceResults = await Task.WhenAll(raceTasks);
        Require(raceResults.Count(r => r.Status == HttpStatusCode.OK) == 1 &&
                raceResults.Count(r => (int)r.Status == 409 && ErrorCode(r.Body) == "insufficient_card_packs") == 7 &&
                await Scalar(db, "select coalesce(quantity,0) from user_pack_inventory where account_id=@id and pack_id=@pack",
                    ct, ("id", convId), ("pack", EconomyRules.UniqueCardPackKind)) == 0,
            "Eight concurrent opens on 1 pack must allow exactly 1 open and reject 7 without negative inventory.");
        pass("batch opening converts spare rarity-pack copies to gold (5 Legendary packs = 250g) and concurrent opens prevent double-consumption");

        // 4. Legacy receipt (pre-0037 opened_packs and pre-0036 empty opened_packs) still replays cleanly; corrupt opened_packs fails closed.
        var legacyRun = await SeedCompletedRun(db, accountId, 5, 3, ct);
        var legacyGrant = await Send(http, token, HttpMethod.Post, "/runs/claim-rewards", new { runId = legacyRun.ToString("D") }, ct);
        Require(legacyGrant.Status == HttpStatusCode.OK, "Legacy seed claim must succeed.");
        var legacyGrantId = Guid.Parse(Field(Field(legacyGrant.Body, "reward"), "id").GetString()!);
        await Sql(db, "update reward_grants set opened_packs='[{\"PackKind\":\"general_5\",\"CardIds\":[\"Goblin\",\"Goblin\",\"Goblin\",\"Goblin\",\"Goblin\"]}]'::jsonb, card_rewards='{\"Goblin\":5}'::jsonb where id=@grant",
            ct, ("grant", legacyGrantId));
        var legacyPhase3Replay = await Send(http, token, HttpMethod.Post, "/runs/claim-rewards", new { runId = legacyRun.ToString("D") }, ct);
        Require(legacyPhase3Replay.Status == HttpStatusCode.OK &&
                Field(Field(legacyPhase3Replay.Body, "reward"), "openedPacks").GetArrayLength() == 1 &&
                Field(Field(legacyPhase3Replay.Body, "reward"), "cardRewardItems").GetArrayLength() == 1,
            "A legacy Phase-3 receipt with stored opened_packs must still replay cleanly.");

        await Sql(db, "update reward_grants set opened_packs='[]'::jsonb where id=@grant", ct, ("grant", legacyGrantId));
        var legacyReplay = await Send(http, token, HttpMethod.Post, "/runs/claim-rewards", new { runId = legacyRun.ToString("D") }, ct);
        Require(legacyReplay.Status == HttpStatusCode.OK &&
                Field(Field(legacyReplay.Body, "reward"), "openedPacks").GetArrayLength() == 0 &&
                Field(Field(legacyReplay.Body, "reward"), "cardRewardItems").GetArrayLength() > 0,
            "A legacy pre-0036 receipt with empty opened_packs must still replay cleanly.");

        await Sql(db, "update reward_grants set opened_packs='[{\"PackKind\":\"\",\"CardIds\":[\"Goblin\"]}]'::jsonb where id=@grant",
            ct, ("grant", legacyGrantId));
        var corruptReplay = await Send(http, token, HttpMethod.Post, "/runs/claim-rewards", new { runId = legacyRun.ToString("D") }, ct);
        Require((int)corruptReplay.Status == 409 && ErrorCode(corruptReplay.Body) == "reward_receipt_unavailable",
            "Corrupt opened_packs must fail closed with reward_receipt_unavailable.");
        await Sql(db, "update reward_grants set opened_packs='[]'::jsonb where id=@grant", ct, ("grant", legacyGrantId));
        pass("legacy receipts (pre-0036 and pre-0037 opened_packs) continue to replay and corrupt opened_packs fail closed");
    }

    private static Dictionary<string, int> ReadIntMap(JsonElement element) =>
        element.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32(), StringComparer.OrdinalIgnoreCase);

    private static int GetCount(IReadOnlyDictionary<string, int> map, string key) =>
        map.TryGetValue(key, out var count) ? count : 0;

    private static int CountKind(IEnumerable<string> kinds, string target) =>
        kinds.Count(k => string.Equals(k, target, StringComparison.OrdinalIgnoreCase));

    private static async Task<Guid> SeedCompletedRun(NpgsqlConnection db, Guid accountId, int wins, int losses, CancellationToken ct)
    {
        var runId = Guid.NewGuid();
        await using var command = new NpgsqlCommand("""
            insert into draft_runs(id, account_id, status, mode, wins, losses, ended_reason, completed_at)
            values (@runId, @accountId, 'completed', 'pve', @wins, @losses, @reason, now());
            """, db);
        command.Parameters.AddWithValue("runId", runId);
        command.Parameters.AddWithValue("accountId", accountId);
        command.Parameters.AddWithValue("wins", wins);
        command.Parameters.AddWithValue("losses", losses);
        command.Parameters.AddWithValue("reason", wins >= 33 ? "wins_33" : "losses_3");
        await command.ExecuteNonQueryAsync(ct);
        return runId;
    }

    private static async Task<GameIdAuthResponse> Register(HttpClient http, string label, CancellationToken ct)
    {
        var response = await Send(http, null, HttpMethod.Post, "/auth/register", new
        {
            gameId = "phase3." + Guid.NewGuid().ToString("N")[..12],
            password = "Synthetic_Only_333!",
            displayName = label,
            clientVersion = "0.1.0-dev"
        }, ct);
        Require(response.Status == HttpStatusCode.OK, "Synthetic phase 3 account registration failed: " + response.Status);
        return JsonSerializer.Deserialize<GameIdAuthResponse>(response.Body.GetRawText(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private static async Task Sql(NpgsqlConnection db, string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, db);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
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
