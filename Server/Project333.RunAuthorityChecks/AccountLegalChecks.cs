using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.Persistence.Db;

// 2026-12-09 (CC-20261209-02): terms/privacy consent records and in-app account deletion.
// Accounts are created through the kept server Game ID API (the app itself is Google-only).
static class AccountLegalChecks
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    const string Password = "Synthetic_Only_333!";

    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration configuration,
        Action<string> pass, CancellationToken ct)
    {
        Require(await Scalar<bool>(db, "select exists(select 1 from schema_migrations where version='0028_account_consents_and_deletion');", ct),
            "Migration 0028 must be applied.");
        var service = new GuestAuthService(new DbConnectionFactory(configuration), new AuthTokenService(),
            new GoogleIdentityTokenValidator(configuration), configuration);
        var legal = service.LegalDocuments;

        var a = await service.RegisterGameIdAsync(
            new("legal." + Guid.NewGuid().ToString("N")[..12], Password, "Legal fixture", "0.1.0-dev"), Context(), ct);
        var initial = await service.GetConsentStatusAsync(Bearer(a.SessionToken), ct);
        Require(!initial.IsCurrent && initial.AcceptedTermsVersion == "" && initial.RequiredTermsVersion == legal.TermsVersion,
            "A new account has no consent until it agrees.");
        await Expect("invalid_consent", () => service.RecordConsentAsync(Bearer(a.SessionToken),
            new("old-version", legal.PrivacyVersion, true, "0.1.0-dev"), ct));
        await Expect("invalid_consent", () => service.RecordConsentAsync(Bearer(a.SessionToken),
            new(legal.TermsVersion, legal.PrivacyVersion, false, "0.1.0-dev"), ct));
        await Expect("invalid_consent", () => service.RecordConsentAsync(Bearer(a.SessionToken), null, ct));
        Require(await Count(db, "account_consents", a.Account.Id, ct) == 0, "Rejected agreements store nothing.");
        var agreed = await service.RecordConsentAsync(Bearer(a.SessionToken),
            new(legal.TermsVersion, legal.PrivacyVersion, true, "0.1.0-dev"), ct);
        Require(agreed.IsCurrent && agreed.AgeConfirmed && agreed.AcceptedPrivacyVersion == legal.PrivacyVersion &&
                DateTimeOffset.TryParse(agreed.AgreedAtUtc, out _),
            "A current agreement is stored with its versions and time.");
        Require(await Count(db, "account_consents", a.Account.Id, ct) == 1, "Exactly one consent row is stored.");
        pass("consent requires the current terms/privacy versions and the age confirmation; a valid agreement is stored once with versions and time");

        using (var status = await http.GetAsync("/server/status", ct))
        {
            using var document = JsonDocument.Parse(await status.Content.ReadAsStringAsync(ct));
            var legalJson = document.RootElement.GetProperty("Legal");
            Require(legalJson.GetProperty("TermsUrl").GetString() == LegalDocumentSettings.DefaultTermsUrl &&
                    legalJson.GetProperty("PrivacyVersion").GetString() == legal.PrivacyVersion,
                "/server/status publishes the current legal versions and page addresses before sign-in.");
        }

        using (var request = new HttpRequestMessage(HttpMethod.Get, "/account/consent"))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            using var response = await http.SendAsync(request, ct);
            var body = await response.Content.ReadFromJsonAsync<ConsentStatusResponse>(Json, ct);
            Require(response.StatusCode == HttpStatusCode.OK && body?.IsCurrent == true, "GET /account/consent reports the stored agreement.");
        }

        using (var request = new HttpRequestMessage(HttpMethod.Post, "/account/delete") { Content = JsonContent.Create(new { Confirmation = "yes" }) })
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            using var response = await http.SendAsync(request, ct);
            Require(response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadAsStringAsync(ct)).Contains("invalid_confirmation"),
                "Deletion without the fixed confirmation word is refused.");
        }
        pass("public status shows legal versions/URLs; consent status is readable over HTTP; deletion without confirmation is rejected");

        // An unfinished battle blocks deletion and leaves the account untouched.
        var matchId = Guid.NewGuid();
        await Execute(db, """
            insert into pvp_matches (id, match_id, match_status) values (@match, @matchText, 'active');
            insert into pvp_match_players (match_id, seat, account_id, runtime_player_id) values (@match, 'PlayerA', @id, 'Player');
            """, ct, ("match", matchId), ("matchText", "legal-" + matchId.ToString("N")), ("id", a.Account.Id));
        await Expect("battle_in_progress", () => service.DeleteAccountAsync(Bearer(a.SessionToken), new("DELETE"), ct));
        Require(await Scalar<string>(db, $"select account_status from accounts where id='{a.Account.Id}';", ct) == "active",
            "A refused deletion keeps the account active.");
        await Execute(db, "update pvp_matches set match_status='canceled', ended_reason='server_cancel', completed_at=now() where id=@match;", ct, ("match", matchId));
        pass("an unfinished battle blocks account deletion without changing the account");

        await Execute(db, """
            update user_wallets set resource_gold = 77, tickets = 5 where account_id = @id;
            insert into user_card_collection (account_id, card_id, copy_count, upgrade_level) values (@id, 'Goblin', 4, 1);
            """, ct, ("id", a.Account.Id));
        var deleted = await service.DeleteAccountAsync(Bearer(a.SessionToken), new(GuestAuthService.AccountDeletionConfirmation), ct);
        Require(deleted.Deleted, "Deletion reports success.");
        Require(await Scalar<string>(db, $"select account_status || '|' || display_name || '|' || (deleted_at is not null)::text from accounts where id='{a.Account.Id}';", ct)
                == "deleted|탈퇴한 사용자|true", "The account row becomes an anonymous deleted account.");
        Require(await Count(db, "auth_identities", a.Account.Id, ct) == 0 && await Count(db, "auth_sessions", a.Account.Id, ct) == 0 &&
                await Count(db, "auth_refresh_tokens", a.Account.Id, ct) == 0,
            "Sign-in identities, sessions (IP/user agent) and refresh tokens are removed.");
        Require(await Count(db, "user_card_collection", a.Account.Id, ct) == 0 &&
                await Scalar<string>(db, $"select resource_gold || '|' || tickets from user_wallets where account_id='{a.Account.Id}';", ct) == "0|0",
            "Collection and wallet are emptied.");
        Require(await Scalar<string>(db, $"""
                select coalesce(sum(resource_gold_delta),0) || '|' || coalesce(sum(ticket_delta),0) || '|' || coalesce(sum(card_count_delta),0)
                from account_transactions where account_id='{a.Account.Id}' and source_table='account_deletion';
                """, ct) == "-77|-5|-4", "Wallet and collection removals are written to the ledger.");
        Require(await Count(db, "account_consents", a.Account.Id, ct) == 1, "The consent history stays as anonymous evidence.");
        await Expect("invalid_session_token", () => service.GetCurrentAccountAsync(Bearer(a.SessionToken), ct));
        await Expect("invalid_refresh_token", () => service.RefreshSessionAsync(new(a.RefreshToken, "0.1.0-dev"), Context(), ct));
        pass("deletion anonymizes the account, removes identities/sessions, empties wallet and collection with ledger rows, keeps consent history and invalidates old tokens");
    }

    static DefaultHttpContext Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.UserAgent = "Account-legal-fixture";
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        return context;
    }

    static string Bearer(string token) => "Bearer " + token;

    static async Task Expect(string code, Func<Task> operation)
    {
        try { await operation(); }
        catch (AuthServiceException ex) when (ex.Code == code) { return; }
        catch (AuthServiceException ex) { throw new InvalidOperationException($"Expected auth error {code}, got {ex.Code}."); }
        throw new InvalidOperationException("Expected auth error " + code + ".");
    }

    static async Task<long> Count(NpgsqlConnection db, string table, Guid accountId, CancellationToken ct) =>
        await Scalar<long>(db, $"select count(*) from {table} where account_id='{accountId}';", ct);

    static async Task<T> Scalar<T>(NpgsqlConnection db, string sql, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, db);
        return (T)(await command.ExecuteScalarAsync(ct))!;
    }

    static async Task Execute(NpgsqlConnection db, string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, db);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync(ct);
    }

    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
