using Npgsql;
using Project333.Runtime.Application.Accounts;

namespace Project333.PvpServer.Auth;

public sealed record NicknameChangeResult(
    AccountProfileResponse Profile,
    string PreviousNickname,
    bool WasRequired);

// 2026-12-10 (CC-20261210-01): every account chooses a nickname before playing. Nicknames may
// repeat (accounts.player_code tells accounts apart); a chosen nickname can change once per 30 days.
public sealed partial class GuestAuthService
{
    // Off by default: the app shipped before this feature has no nickname window, so the server
    // only refuses run / Bonus Dungeon starts once the new app is out and this is set to true.
    public const string NicknameEnforcementSetting = "PROJECT333_REQUIRE_NICKNAME";

    public bool IsNicknameEnforced => IsEnabledSetting(_configuration[NicknameEnforcementSetting]);

    public async Task<AccountProfileResponse> GetAccountProfileAsync(
        string? authorizationHeader,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);
        var profile = await LoadAccountProfileAsync(connection, transaction, account.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return profile;
    }

    public async Task<NicknameChangeResult> SetNicknameAsync(
        string? authorizationHeader,
        NicknameRequest? request,
        CancellationToken cancellationToken)
    {
        if (!NicknameRules.TryNormalize(request?.Nickname ?? string.Empty, out var nickname, out var errorCode, out _))
        {
            throw new AuthServiceException(
                errorCode,
                errorCode == NicknameRules.NotAllowedCode
                    ? "The nickname contains a word that cannot be used."
                    : $"A nickname must be {NicknameRules.MinLength}-{NicknameRules.MaxLength} Korean letters, English letters or digits.");
        }

        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);

        const string lockSql = """
            select display_name,
                   nickname_set_at is null,
                   nickname_changed_at + make_interval(days => @cooldownDays) > now()
            from accounts
            where id = @id
            for update;
            """;
        string previousNickname;
        bool wasRequired;
        bool inCooldown;
        await using (var lockCommand = new NpgsqlCommand(lockSql, connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("id", account.Id);
            lockCommand.Parameters.AddWithValue("cooldownDays", NicknameRules.ChangeCooldownDays);
            await using var reader = await lockCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new AuthServiceException("invalid_session_token", "Session token is invalid, expired, or revoked.");
            }

            previousNickname = reader.GetString(0);
            wasRequired = reader.GetBoolean(1);
            inCooldown = !reader.IsDBNull(2) && reader.GetBoolean(2);
        }

        // A first choice (or one an operator reset) is always allowed; later changes keep the cooldown.
        if (!wasRequired)
        {
            if (string.Equals(previousNickname, nickname, StringComparison.Ordinal))
            {
                throw new AuthServiceException("nickname_unchanged", "This is already the current nickname.");
            }

            if (inCooldown)
            {
                throw new AuthServiceException(
                    "nickname_change_cooldown",
                    $"A nickname can change once every {NicknameRules.ChangeCooldownDays} days.");
            }
        }

        const string updateSql = """
            update accounts
               set display_name = @nickname,
                   nickname_set_at = now(),
                   nickname_changed_at = now(),
                   updated_at = now()
             where id = @id;
            """;
        await using (var updateCommand = new NpgsqlCommand(updateSql, connection, transaction))
        {
            updateCommand.Parameters.AddWithValue("id", account.Id);
            updateCommand.Parameters.AddWithValue("nickname", nickname);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        var profile = await LoadAccountProfileAsync(connection, transaction, account.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new NicknameChangeResult(profile, previousNickname, wasRequired);
    }

    // Server-side backstop for run and Bonus Dungeon starts (only while PROJECT333_REQUIRE_NICKNAME is on).
    public async Task EnsureNicknameChosenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        if (!IsNicknameEnforced) return;
        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "select nickname_set_at is null from accounts where id = @id;",
            connection);
        command.Parameters.AddWithValue("id", accountId);
        if (await command.ExecuteScalarAsync(cancellationToken) is true)
        {
            throw new AuthServiceException("nickname_required", "Choose a nickname before starting a game.");
        }
    }

    private async Task<AccountProfileResponse> LoadAccountProfileAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            select display_name,
                   nickname_set_at is null,
                   player_code,
                   case
                       when nickname_set_at is not null
                            and nickname_changed_at + make_interval(days => @cooldownDays) > now()
                       then nickname_changed_at + make_interval(days => @cooldownDays)
                   end
            from accounts
            where id = @id;
            """;
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("cooldownDays", NicknameRules.ChangeCooldownDays);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new AuthServiceException("invalid_session_token", "Session token is invalid, expired, or revoked.");
        }

        var nickname = reader.GetString(0);
        var required = reader.GetBoolean(1);
        return new AccountProfileResponse(
            required ? string.Empty : nickname,
            required,
            reader.GetString(2),
            reader.IsDBNull(3) ? string.Empty : ReadUtcDateTimeOffset(reader, 3).ToString("O"),
            NicknameRules.ChangeCooldownDays,
            IsNicknameEnforced);
    }

    private static bool IsEnabledSetting(string? value)
    {
        return value != null &&
               (value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) ||
                value.Trim() == "1" ||
                value.Trim().Equals("yes", StringComparison.OrdinalIgnoreCase));
    }
}
