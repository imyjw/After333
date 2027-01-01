using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;

static class RewardCallbackChecks
{
    public static async Task Run(HttpClient http, NpgsqlConnection db, JsonElement account,
        Func<string, object, string?, Task<JsonElement>> post, Action<string> pass, CancellationToken ct)
    {
        if (db.Database != "after333_run_authority" || db.Host != "127.0.0.1" || db.Port != 15439 ||
            http.BaseAddress != new Uri("http://127.0.0.1:17339"))
            throw new InvalidOperationException("Local synthetic fixtures only.");
        const string user = "SyntheticAdUser333";
        const string key = "loopback-callback-fixture";
        const string app = "fixture333";
        const string marker = "synthetic-reward-private-marker";
        var id = account.Field("account").Field("id").GetGuid();
        var token = account.Field("sessionToken").GetString()!;
        var now = DateTimeOffset.UtcNow;
        static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);
        async Task<JsonElement> Start() =>
            await post("/ads/rewarded-ticket/attempt", new { providerUserId = user }, token);

        async Task Check(JsonElement attempt, string suffix, string timestamp, HttpStatusCode expected,
            string? placement = null, string appKey = app, bool invalid = false, bool duplicate = false)
        {
            var eventId = marker + suffix;
            var dynamicId = attempt.Field("dynamicUserId").GetString();
            var name = placement ?? attempt.Field("placement").GetString();
            var signature = invalid ? "invalid" : Convert.ToHexString(MD5.HashData(
                Encoding.UTF8.GetBytes(timestamp + eventId + user + "1" + key)));
            var path = $"/ads/levelplay/rewarded-callback?userId={user}&rewards=1&dynamicUserId={dynamicId}" +
                $"&eventId={eventId}&timestamp={timestamp}&signature={signature}&appKey={appKey}&placementName={Uri.EscapeDataString(name!)}";
            using var response = await http.GetAsync(path + (duplicate ? "&timestamp=1" : ""), ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode != expected || (expected == HttpStatusCode.OK ? body != eventId + ":OK" :
                body.Contains(marker) || body.Contains(dynamicId!) || body.Contains(user)))
                throw new InvalidOperationException($"Callback fixture {suffix}: expected {expected}, got {response.StatusCode}.");
        }

        async Task<int> Tickets()
        {
            await using var q = new NpgsqlCommand("select tickets from user_wallets where account_id=@id", db);
            q.Parameters.AddWithValue("id", id);
            return Convert.ToInt32(await q.ExecuteScalarAsync(ct));
        }
        // The loopback server acts as the one trusted proxy. Only the rightmost
        // address is accepted and does not share capacity with another address.
        for (var i = 0; i < 25; i++)
        {
            using var probe = new HttpRequestMessage(HttpMethod.Get,
                "/ads/levelplay/rewarded-callback?eventId=" + marker);
            probe.Headers.Add("X-Forwarded-For", $"192.0.2.{i + 1}, 198.51.100.8");
            using var response = await http.SendAsync(probe, ct);
            if (i < 24 ? response.StatusCode != HttpStatusCode.BadRequest :
                response.StatusCode != HttpStatusCode.TooManyRequests || response.Headers.RetryAfter == null)
                throw new InvalidOperationException("Unexpected callback IP admission or Retry-After.");
        }
        pass("isolated HTTP callback limit returns 429 with Retry-After, trusting only the nearest forwarded address");
        var baseline = await Tickets();
        var first = await Start();
        await Check(first, "invalid", Time(now), HttpStatusCode.Unauthorized, invalid: true);
        await Check(first, "duplicateParam", Time(now), HttpStatusCode.BadRequest, duplicate: true);
        await Check(first, "placement", Time(now), HttpStatusCode.BadRequest, placement: "other");
        await Check(first, "app", Time(now), HttpStatusCode.BadRequest, appKey: "other");
        await Check(first, "badTime", "notATime", HttpStatusCode.BadRequest);
        await Check(first, "badCalendar", "202713321235", HttpStatusCode.BadRequest);
        await Check(first, "future", Time(now.AddHours(1)), HttpStatusCode.BadRequest);
        await Check(first, "early", Time(now.AddHours(-1)), HttpStatusCode.BadRequest);
        if (await Tickets() != baseline) throw new InvalidOperationException("Invalid callback mutated wallet.");
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Check(first, "valid", Time(now), HttpStatusCode.OK)));
        if (await Tickets() != baseline + 1) throw new InvalidOperationException("Simultaneous deliveries were not idempotent.");
        pass("reward callback rejects invalid time, signature, app, placement and duplicate fields; concurrent delivery credits once");

        var old = await Start();
        await using (var expire = new NpgsqlCommand("""
            update rewarded_ad_attempts set created_at=now()-interval '7 days 10 minutes',
                expires_at=now()-interval '7 days' where id=@id and account_id=@owner;
            """, db))
        {
            expire.Parameters.AddWithValue("id", old.Field("attemptId").GetGuid());
            expire.Parameters.AddWithValue("owner", id);
            if (await expire.ExecuteNonQueryAsync(ct) != 1) throw new InvalidOperationException("Missing test attempt.");
        }
        var current = await Start();
        await Check(old, "late", Time(now), HttpStatusCode.BadRequest);
        await Check(old, "delayed", Time(now.AddDays(-7).AddMinutes(-5)), HttpStatusCode.OK);
        await Check(old, "delayed", Time(now.AddDays(-7).AddMinutes(-5)), HttpStatusCode.OK);
        await Check(current, "valid", now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), HttpStatusCode.OK);
        if (await Tickets() != baseline + 2) throw new InvalidOperationException("Delayed or duplicate callback count mismatch.");
        await Check(current, "current", now.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture), HttpStatusCode.OK);
        if (await Tickets() != baseline + 3) throw new InvalidOperationException("Delayed reward interfered with a newer attempt.");
        pass("7-day delayed signed reward survives expiry without invalidating a newer ad; duplicate event cannot pay twice");
    }
}
