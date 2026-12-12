using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Runs;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;

// 2026-12-12 (CC-20261212-01): deck-building offer reroll — 3 per run, free, Legendary opening
// offer included, discarded cards may return. The server decides, saves and replays it.
static class DraftRerollChecks
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration config, Action<string> pass, CancellationToken ct)
    {
        Require(await Scalar<bool>(db, "select exists(select 1 from schema_migrations where version='0030_draft_offer_rerolls');", ct),
            "Migration 0030 must be applied.");
        // Match the isolated runner's ticket price; normal registration grants two tickets.
        config = new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(
            new Dictionary<string, string?> { ["PROJECT333_DRAFT_RUN_TICKET_COST"] = "1" }).Build();
        var catalog = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
        var rarity = catalog.Cards.ToDictionary(card => card.Id, card => card.Rarity, StringComparer.OrdinalIgnoreCase);
        RunStartService Service() => new(new DbConnectionFactory(config), config, catalog);

        var auth = await Register("reroll");
        var account = Account(auth);
        var start = await Service().StartDraftRunAsync(account, new StartRunRequest("pve"), ct);
        var runId = start.ActiveRun.Id;
        var id = runId.ToString();
        Require(start.DraftRerollsUsed == 0 && start.DraftRerollLimit == DraftRerollRules.MaxRerollsPerRun && DraftRerollRules.MaxRerollsPerRun == 3,
            "A new run must start with 0 of 3 rerolls used.");
        var state = await Service().GetAuthoritativeDraftStateAsync(account, new(id), ct);
        Require(state.DraftRerollsUsed == 0 && state.DraftRerollLimit == 3, "Draft state must report 0 of 3 rerolls used.");
        pass("a new run reports 0 of 3 draft rerolls on start and in draft state");

        // Legendary opening offer can be rerolled and counts toward the limit.
        var opening = start.CurrentOfferCardIds.ToArray();
        var firstRequest = Guid.NewGuid().ToString("D");
        var first = await Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, 0, firstRequest), ct);
        Require(!first.Replayed && first.DraftRerollsUsed == 1 && first.DraftRerollLimit == 3 && first.RequestId == firstRequest,
            "First reroll must commit as 1 of 3.");
        RequireOffer(first.CurrentOfferCardIds, rarity, legendary: true);
        Require(first.DraftPickCardIds.Count == 0, "A reroll must not add a pick.");
        Require(await Scalar<int>(db, $"select draft_rerolls_used from draft_runs where id='{runId}'", ct) == 1,
            "draft_runs.draft_rerolls_used was not saved.");
        Require(Ids(await Scalar<string>(db, $"select current_offer_card_ids::text from draft_runs where id='{runId}'", ct))
                .SequenceEqual(first.CurrentOfferCardIds), "The rerolled offer was not saved as the current offer.");
        Require(Ids(await Scalar<string>(db, $"select discarded_offer_card_ids::text from draft_run_rerolls where run_id='{runId}' and reroll_index=0 and pick_index=0", ct))
                .SequenceEqual(opening), "The discarded opening offer was not recorded.");
        pass("the Legendary opening offer rerolls into a saved Legendary offer (1/3) with the discarded offer recorded");

        // The same RequestId resent (including concurrently) never rerolls again.
        var beforeReplay = await Snapshot(db, runId, ct);
        foreach (var replay in await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
                     Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, 0, firstRequest), ct))))
        {
            Require(replay.Replayed && replay.DraftRerollsUsed == 1 && replay.CurrentOfferCardIds.SequenceEqual(first.CurrentOfferCardIds),
                "A resent reroll request must replay the committed state.");
        }
        Require(beforeReplay == await Snapshot(db, runId, ct), "A replayed reroll changed the run.");
        pass("resending the same reroll RequestId (also concurrently) replays without another reroll");

        // Stale expectations and invalid requests change nothing.
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, 0, Guid.NewGuid().ToString("D")), ct), "stale_draft_reroll");
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 1, 1, Guid.NewGuid().ToString("D")), ct), "stale_draft_pick_index");
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, 1, "not-a-uuid"), ct), "invalid_request_id");
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, 1, Guid.Empty.ToString("D")), ct), "invalid_request_id");
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 0, -1, Guid.NewGuid().ToString("D")), ct), "invalid_draft_reroll_count");
        var stranger = Account(await Register("rerollb"));
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(stranger, new(id, 0, 1, Guid.NewGuid().ToString("D")), ct), "run_not_found");
        Require(beforeReplay == await Snapshot(db, runId, ct), "A rejected reroll changed the run.");
        pass("stale reroll count/pick index, invalid RequestId and another account's run are rejected without changes");

        // Resume after restart: a new service instance returns the rerolled offer and count.
        var resumed = await Service().GetAuthoritativeDraftStateAsync(account, new(id), ct);
        Require(resumed.CurrentOfferCardIds.SequenceEqual(first.CurrentOfferCardIds) && resumed.DraftRerollsUsed == 1,
            "Resume must restore the rerolled offer and the used count.");
        pass("resume restores the rerolled offer and the 1/3 used count");

        // Picking from the rerolled offer records that offer.
        var pick = await Service().SelectAuthoritativeDraftCardAsync(account, new(id, first.CurrentOfferCardIds[1], 0), ct);
        Require(pick.DraftRerollsUsed == 1 && pick.DraftRerollLimit == 3 && pick.DraftPickCardIds.SequenceEqual(new[] { first.CurrentOfferCardIds[1] }),
            "Selecting from the rerolled offer failed.");
        Require(Ids(await Scalar<string>(db, $"select offered_card_ids::text from draft_run_picks where run_id='{runId}' and pick_index=0", ct))
                .SequenceEqual(first.CurrentOfferCardIds), "The pick did not record the rerolled offer.");
        pass("a card from the rerolled offer is selectable and the pick records the rerolled offer");

        // Two different requests racing on the same expected count: exactly one wins.
        var race = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            try { return (object)await Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 1, 1, Guid.NewGuid().ToString("D")), ct); }
            catch (RunServiceException ex) { return ex.Code; }
        }));
        var winners = race.OfType<RerollDraftOfferResponse>().ToArray();
        Require(winners.Length == 1 && race.OfType<string>().SingleOrDefault() == "stale_draft_reroll" && winners[0].DraftRerollsUsed == 2,
            "Concurrent rerolls must commit exactly once.");
        RequireOffer(winners[0].CurrentOfferCardIds, rarity, legendary: false);
        pass("two concurrent rerolls with the same expected count commit exactly once (2/3)");

        // Third reroll over HTTP (endpoint wiring), then the limit.
        var third = await PostReroll(auth.SessionToken, new(id, 1, 2, Guid.NewGuid().ToString("D")));
        Require(third.Status == HttpStatusCode.OK && third.Body!.DraftRerollsUsed == 3 && !third.Body.Replayed,
            "The /runs/reroll-draft-offer endpoint must commit the third reroll.");
        var thirdBody = third.Body!;
        RequireOffer(thirdBody.CurrentOfferCardIds, rarity, legendary: false);
        var beforeLimit = await Snapshot(db, runId, ct);
        var limited = await PostReroll(auth.SessionToken, new(id, 1, 3, Guid.NewGuid().ToString("D")));
        Require(limited.Status == HttpStatusCode.Conflict && limited.Raw.Contains("draft_reroll_limit_reached"),
            "A fourth reroll must be refused with 409 draft_reroll_limit_reached.");
        await Reject(() => Service().RerollAuthoritativeDraftOfferAsync(account, new(id, 1, 3, Guid.NewGuid().ToString("D")), ct), "draft_reroll_limit_reached");
        Require(beforeLimit == await Snapshot(db, runId, ct), "A refused reroll changed the run.");
        Require(await Scalar<long>(db, $"select count(*) from draft_run_rerolls where run_id='{runId}'", ct) == 3,
            "Exactly three reroll rows must exist.");
        pass("the HTTP endpoint commits the third reroll; a fourth is refused (409) with no change");

        var afterLimit = await Service().SelectAuthoritativeDraftCardAsync(account, new(id, thirdBody.CurrentOfferCardIds[0], 1), ct);
        Require(afterLimit.DraftRerollsUsed == 3 && afterLimit.DraftPickCardIds.Count == 2 && afterLimit.CurrentOfferCardIds.Count == 3,
            "Picking after the reroll limit must keep working with 3/3 used.");
        var other = await Service().StartDraftRunAsync(stranger, new StartRunRequest("pve"), ct);
        Require(other.DraftRerollsUsed == 0, "Reroll counts must be per run.");
        pass("picks continue after the limit and another run starts with its own 0/3");

        async Task<GameIdAuthResponse> Register(string label)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/register")
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    gameId = label + "." + Guid.NewGuid().ToString("N")[..10],
                    password = "Synthetic_Only_333!",
                    displayName = "draft-reroll-check",
                    clientVersion = "0.1.0-dev"
                }), Encoding.UTF8, "application/json")
            };
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return JsonSerializer.Deserialize<GameIdAuthResponse>(await response.Content.ReadAsStringAsync(ct), Json)!;
        }

        async Task<(HttpStatusCode Status, RerollDraftOfferResponse? Body, string Raw)> PostReroll(string token, RerollDraftOfferRequest body)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/runs/reroll-draft-offer")
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(request, ct);
            var raw = await response.Content.ReadAsStringAsync(ct);
            return (response.StatusCode,
                response.IsSuccessStatusCode ? JsonSerializer.Deserialize<RerollDraftOfferResponse>(raw, Json) : null,
                raw);
        }
    }

    static AuthenticatedAccount Account(GameIdAuthResponse auth) =>
        new(auth.Account, auth.Wallet, new CollectionSummaryDto(0, Array.Empty<OwnedCardDto>()));

    static void RequireOffer(IReadOnlyList<string> offer, IReadOnlyDictionary<string, CardRarity> rarity, bool legendary)
    {
        Require(offer.Count == 3 && offer.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3,
            "A rerolled offer must contain 3 distinct cards.");
        Require(offer.All(cardId => rarity.TryGetValue(cardId, out var value) && (value == CardRarity.Legendary) == legendary),
            legendary ? "A rerolled opening offer must contain only Legendary cards." : "A rerolled later offer must not contain Legendary cards.");
    }

    static IReadOnlyList<string> Ids(string json) => JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();

    static async Task<string> Snapshot(NpgsqlConnection db, Guid runId, CancellationToken ct) =>
        await Scalar<string>(db, $"select (select to_jsonb(r)::text from draft_runs r where id='{runId}') || (select coalesce(jsonb_agg(to_jsonb(x) order by x.reroll_index), '[]'::jsonb)::text from draft_run_rerolls x where run_id='{runId}') || (select count(*)::text from draft_run_picks where run_id='{runId}')", ct);

    static async Task<T> Scalar<T>(NpgsqlConnection db, string sql, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, db);
        return (T)(await command.ExecuteScalarAsync(ct))!;
    }

    static async Task Reject(Func<Task> action, string code)
    {
        try { await action(); }
        catch (RunServiceException ex) when (ex.Code == code) { return; }
        throw new Exception("Expected " + code);
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}
