using Npgsql;

namespace Project333.PvpServer.Auth;

public sealed record OnboardingRequest(string? Action);
public sealed record OnboardingResponse(string Status, bool GuideSeen, bool HasUnclaimedGift);

public sealed partial class GuestAuthService
{
    public async Task<OnboardingResponse> OnboardingAsync(
        string? authorizationHeader, string action, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);

        // Every write is monotone. A late start or duplicate finish cannot reopen a closed lesson.
        // PostgreSQL rechecks the predicates under the account row lock.
        if (action != "Read")
        {
            const string sql = """
                update accounts set
                    intro_status = case when @action = 'Start' then 'InProgress'
                        when @action = 'GuideSeen' then intro_status else @action end,
                    first_deck_guide_seen = first_deck_guide_seen or @action = 'GuideSeen'
                where id = @id and nickname_set_at is not null and (
                    (@action = 'Start' and intro_status = 'NotStarted') or
                    (@action in ('Skipped','Completed') and intro_status = 'InProgress') or
                    (@action = 'GuideSeen' and not first_deck_guide_seen));
                """;
            await using var update = new NpgsqlCommand(sql, connection, transaction);
            update.Parameters.AddWithValue("id", account.Id);
            update.Parameters.AddWithValue("action", action);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        const string query = """
            select a.intro_status, a.first_deck_guide_seen,
                exists (select 1 from gift_inbox i join gift_campaigns c on c.id = i.gift_id
                        where i.account_id = a.id and i.gift_id = @gift and i.claimed_at is null
                          and (c.expires_at is null or c.expires_at > now()))
            from accounts a where a.id = @id;
            """;
        await using var command = new NpgsqlCommand(query, connection, transaction);
        command.Parameters.AddWithValue("id", account.Id);
        command.Parameters.AddWithValue("gift", NewMasterGiftId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new AuthServiceException("account_not_found", "Account no longer exists.");
        var response = new OnboardingResponse(reader.GetString(0), reader.GetBoolean(1), reader.GetBoolean(2));
        await reader.CloseAsync();
        await transaction.CommitAsync(cancellationToken);
        return response;
    }
}
