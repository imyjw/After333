using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.Gifts;
using Project333.PvpServer.Persistence.Db;
using Project333.Runtime.Application.Accounts;

// 2026-12-10 (CC-20261210-01): required nickname, permanent player code, 30-day change cooldown,
// operator reset and the PROJECT333_REQUIRE_NICKNAME run-start backstop.
static class AccountNicknameChecks
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    const string Password = "Synthetic_Only_333!";

    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration configuration,
        Action<string> pass, CancellationToken ct)
    {
        Require(await Scalar<bool>(db, "select exists(select 1 from schema_migrations where version='0029_account_nicknames');", ct),
            "Migration 0029 must be applied.");
        var service = new GuestAuthService(new DbConnectionFactory(configuration), new AuthTokenService(),
            new GoogleIdentityTokenValidator(configuration), configuration);

        var a = await Register(service, ct);
        var b = await Register(service, ct);
        var profileA = await service.GetAccountProfileAsync(Bearer(a.SessionToken), ct);
        var profileB = await service.GetAccountProfileAsync(Bearer(b.SessionToken), ct);
        Require(profileA.NicknameRequired && profileA.Nickname == "" && profileA.NicknameChangeAvailableAtUtc == "" &&
                !profileA.NicknameEnforced && profileA.NicknameChangeCooldownDays == NicknameRules.ChangeCooldownDays,
            "A new account must choose a nickname; enforcement is off by default.");
        Require(NicknameRules.IsValidPlayerCode(profileA.PlayerCode) && NicknameRules.IsValidPlayerCode(profileB.PlayerCode) &&
                profileA.PlayerCode != profileB.PlayerCode,
            "Every account gets its own 8-character player code without confusable characters.");
        using (var request = new HttpRequestMessage(HttpMethod.Get, "/account/profile"))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            using var response = await http.SendAsync(request, ct);
            var body = await response.Content.ReadFromJsonAsync<AccountProfileResponse>(Json, ct);
            Require(response.StatusCode == HttpStatusCode.OK && body?.PlayerCode == profileA.PlayerCode && body.NicknameRequired,
                "GET /account/profile reports the player code and the missing nickname.");
        }
        pass("new accounts start without a nickname and with a unique permanent player code; GET /account/profile reports it");

        foreach (var (nickname, code) in new[]
                 {
                     ("a", NicknameRules.InvalidNicknameCode),
                     ("가나다라마바사아자차카", NicknameRules.InvalidNicknameCode),
                     ("닉 네임", NicknameRules.InvalidNicknameCode),
                     ("닉네임!", NicknameRules.InvalidNicknameCode),
                     ("ㅋㅋㅋ", NicknameRules.InvalidNicknameCode),
                     ("운영자1", NicknameRules.NotAllowedCode),
                     ("Fu1ck", NicknameRules.NotAllowedCode),
                     ("GM", NicknameRules.NotAllowedCode),
                 })
        {
            await Expect(code, () => service.SetNicknameAsync(Bearer(a.SessionToken), new(nickname), ct));
        }
        await Expect(NicknameRules.InvalidNicknameCode, () => service.SetNicknameAsync(Bearer(a.SessionToken), null, ct));
        Require(await Scalar<bool>(db, $"select nickname_set_at is null from accounts where id='{a.Account.Id}';", ct),
            "Rejected nicknames store nothing.");
        using (var request = new HttpRequestMessage(HttpMethod.Post, "/account/nickname") { Content = JsonContent.Create(new { Nickname = "닉 네임" }) })
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            using var response = await http.SendAsync(request, ct);
            Require(response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadAsStringAsync(ct)).Contains("invalid_nickname"),
                "POST /account/nickname rejects an invalid nickname with 400.");
        }
        pass("length (2-10), characters (Korean syllables/English/digits) and blocked words are enforced by the server");

        using (var request = new HttpRequestMessage(HttpMethod.Post, "/account/nickname") { Content = JsonContent.Create(new { Nickname = "  용사A1  " }) })
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            using var response = await http.SendAsync(request, ct);
            var body = await response.Content.ReadFromJsonAsync<AccountProfileResponse>(Json, ct);
            Require(response.StatusCode == HttpStatusCode.OK && body is { NicknameRequired: false, Nickname: "용사A1" } &&
                    DateTimeOffset.TryParse(body.NicknameChangeAvailableAtUtc, out var availableAt) &&
                    availableAt > DateTimeOffset.UtcNow.AddDays(29) && availableAt < DateTimeOffset.UtcNow.AddDays(31),
                "Choosing a nickname over HTTP stores it trimmed and starts the 30-day change cooldown.");
        }
        var sameNameB = await service.SetNicknameAsync(Bearer(b.SessionToken), new("용사A1"), ct);
        Require(sameNameB.WasRequired && sameNameB.Profile.Nickname == "용사A1" && sameNameB.Profile.PlayerCode == profileB.PlayerCode,
            "Two accounts may share a nickname; their player codes still differ.");
        Require(await Scalar<string>(db, $"select display_name from accounts where id='{a.Account.Id}';", ct) == "용사A1",
            "The nickname is stored as the account display name.");
        var current = await service.GetCurrentAccountAsync(Bearer(a.SessionToken), ct);
        Require(current.Account.DisplayName == "용사A1", "The account DTO shows the nickname.");
        pass("a valid nickname is stored as display_name, duplicates are allowed, and the cooldown end is reported");

        async Task<OnboardingResponse> Intro(string token, string? action = null)
        {
            using var request = new HttpRequestMessage(action == null ? HttpMethod.Get : HttpMethod.Post, "/account/onboarding");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (action != null) request.Content = JsonContent.Create(new { action });
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<OnboardingResponse>(Json, ct))!;
        }

        using (var anonymous = await http.GetAsync("/account/onboarding", ct))
            Require(anonymous.StatusCode == HttpStatusCode.Unauthorized, "Onboarding requires a valid session.");
        using (var bad = new HttpRequestMessage(HttpMethod.Post, "/account/onboarding"))
        {
            bad.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a.SessionToken);
            bad.Content = JsonContent.Create(new { action = "Reset" });
            using var response = await http.SendAsync(bad, ct);
            Require(response.StatusCode == HttpStatusCode.BadRequest, "Clients cannot reset onboarding.");
        }
        Require(await Intro(a.SessionToken) is { Status: "NotStarted", GuideSeen: false, HasUnclaimedGift: true },
            "A new player should see the existing gift.");
        Require((await Intro(a.SessionToken, "Completed")).Status == "NotStarted", "Cannot finish before starting.");
        Require((await Intro(a.SessionToken, "Start")).Status == "InProgress" &&
                (await Intro(a.SessionToken)).Status == "InProgress", "An interrupted lesson must survive a new request.");
        Require((await Intro(b.SessionToken)).Status == "NotStarted", "Account B must not inherit account A's lesson.");
        await Task.WhenAll(Intro(a.SessionToken, "Completed"), Intro(a.SessionToken, "GuideSeen"));
        Require(await Intro(a.SessionToken, "Start") is { Status: "Completed", GuideSeen: true, HasUnclaimedGift: true },
            "Racing updates must merge and late starts must not reopen completed lessons.");
        Require((await Intro(a.SessionToken, "Skipped")).Status == "Completed", "First final state wins.");
        await Intro(b.SessionToken, "Start");
        await Intro(b.SessionToken, "Skipped");
        Require(await Intro(b.SessionToken, "Completed") is { Status: "Skipped", GuideSeen: false, HasUnclaimedGift: true },
            "Skipping is permanent and does not change the real guide or grant a reward.");
        await Execute(db, "update gift_inbox set claimed_at = now() where account_id = @id and gift_id = @gift",
            ct, ("id", b.Account.Id), ("gift", GuestAuthService.NewMasterGiftId));
        Require(!(await Intro(b.SessionToken)).HasUnclaimedGift, "Claimed gift must disappear from the intro.");
        pass("onboarding HTTP authorization, isolation, interrupted/repeated writes, independent guide and gift availability");

        await Expect("nickname_unchanged", () => service.SetNicknameAsync(Bearer(a.SessionToken), new("용사A1"), ct));
        await Expect("nickname_change_cooldown", () => service.SetNicknameAsync(Bearer(a.SessionToken), new("새이름"), ct));
        await Execute(db, "update accounts set nickname_changed_at = now() - interval '31 days' where id = @id;", ct, ("id", a.Account.Id));
        Require((await service.GetAccountProfileAsync(Bearer(a.SessionToken), ct)).NicknameChangeAvailableAtUtc == "",
            "After 30 days the profile reports the change as available.");
        var changed = await service.SetNicknameAsync(Bearer(a.SessionToken), new("새이름"), ct);
        Require(!changed.WasRequired && changed.PreviousNickname == "용사A1" && changed.Profile.Nickname == "새이름" &&
                changed.Profile.NicknameChangeAvailableAtUtc != "",
            "A change after the cooldown succeeds and starts a new cooldown.");
        pass("the same nickname is refused, a change inside 30 days is refused, and a change after 30 days succeeds");

        // Operator reset (docs/account_nickname.md): the account must choose again, ignoring the cooldown.
        await Execute(db, $"update accounts set nickname_set_at = null, display_name = '{NicknameRules.Placeholder}' where player_code = @code;", ct,
            ("code", profileA.PlayerCode));
        var reset = await service.GetAccountProfileAsync(Bearer(a.SessionToken), ct);
        Require(reset.NicknameRequired && reset.Nickname == "" && reset.NicknameChangeAvailableAtUtc == "",
            "An operator reset asks for a new nickname.");
        var rechosen = await service.SetNicknameAsync(Bearer(a.SessionToken), new("다시정함"), ct);
        Require(rechosen.WasRequired && rechosen.Profile.Nickname == "다시정함", "A reset nickname can be chosen again at once.");
        pass("an operator reset by player code makes the account choose again without waiting for the cooldown");

        var enforcedConfiguration = new ConfigurationBuilder()
            .AddConfiguration(configuration)
            .AddInMemoryCollection(new Dictionary<string, string?> { [GuestAuthService.NicknameEnforcementSetting] = "true" })
            .Build();
        var enforced = new GuestAuthService(new DbConnectionFactory(enforcedConfiguration), new AuthTokenService(),
            new GoogleIdentityTokenValidator(enforcedConfiguration), enforcedConfiguration);
        var c = await Register(service, ct);
        await service.EnsureNicknameChosenAsync(c.Account.Id, ct);
        await Expect("nickname_required", () => enforced.EnsureNicknameChosenAsync(c.Account.Id, ct));
        await enforced.EnsureNicknameChosenAsync(a.Account.Id, ct);
        Require((await enforced.GetAccountProfileAsync(Bearer(c.SessionToken), ct)).NicknameEnforced,
            "The profile reports when the server enforces nicknames.");
        pass("with PROJECT333_REQUIRE_NICKNAME the server refuses run starts for accounts without a nickname; off by default");

        var gifts = new GiftInboxService(new DbConnectionFactory(configuration));
        var found = await gifts.FindAccountsAsync("#" + profileB.PlayerCode.ToLowerInvariant(), 10, ct);
        Require(found.Count == 1 && found[0].AccountId == b.Account.Id && found[0].PlayerCode == profileB.PlayerCode,
            "The gift tool finds an account by its player code.");
        pass("the operator gift tool finds accounts by player code (with or without #) and shows it");

        // A local Game ID session must not carry into the Google-only deployment profile.
        var local = await Register(service, ct);
        var publicService = new GuestAuthService(new DbConnectionFactory(configuration), new AuthTokenService(),
            new GoogleIdentityTokenValidator(configuration), configuration,
            security: new Project333.PvpServer.Security.ServerSecurityPolicy(LocalTools: false));
        var refresh = new RefreshAuthRequest(local.RefreshToken, "0.1.0-dev");
        await Expect("invalid_session_token", () => publicService.ValidateSessionAsync(Bearer(local.SessionToken), ct));
        await Expect("invalid_refresh_token", () => publicService.RefreshSessionAsync(refresh, Context(), ct));
        await Execute(db, """
            insert into auth_identities (account_id, provider, provider_user_id, normalized_provider_user_id)
            values (@id, 'google', @subject, @subject);
            """, ct, ("id", local.Account.Id), ("subject", "fixture-" + Guid.NewGuid().ToString("N")));
        await publicService.ValidateSessionAsync(Bearer(local.SessionToken), ct);
        var renewed = await publicService.RefreshSessionAsync(refresh, Context(), ct);
        await publicService.LogoutAsync(Bearer(renewed.SessionToken), new LogoutAuthRequest(renewed.RefreshToken), ct);
        await Expect("invalid_session_token", () => publicService.ValidateSessionAsync(Bearer(renewed.SessionToken), ct));
        pass("Google-only deployment checks active identity on access and refresh, and accepts logout");

    }

    static Task<GameIdAuthResponse> Register(GuestAuthService service, CancellationToken ct) =>
        service.RegisterGameIdAsync(new("nick." + Guid.NewGuid().ToString("N")[..12], Password, "Nickname fixture", "0.1.0-dev"),
            Context(), ct);

    static DefaultHttpContext Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.UserAgent = "Account-nickname-fixture";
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
