using Npgsql;

namespace Project333.PvpServer.Auth;

// 2026-12-09 (CC-20261209-02): terms/privacy consent records and in-app account deletion.
public sealed partial class GuestAuthService
{
    public const string AccountDeletionConfirmation = "DELETE";

    public LegalDocumentSettings LegalDocuments => LegalDocumentSettings.FromConfiguration(_configuration);

    public async Task<ConsentStatusResponse> GetConsentStatusAsync(
        string? authorizationHeader,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);
        var status = await LoadConsentStatusAsync(connection, transaction, account.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return status;
    }

    public async Task<ConsentStatusResponse> RecordConsentAsync(
        string? authorizationHeader,
        ConsentRequest? request,
        CancellationToken cancellationToken)
    {
        var legal = LegalDocuments;
        if (!IsCurrentConsent(request, legal))
        {
            throw new AuthServiceException(
                "invalid_consent",
                "Agree to the current terms of service and privacy policy and confirm you are 14 or older.");
        }

        await using var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);
        await InsertConsentAsync(connection, transaction, account.Id, legal, "consent_prompt", request!.ClientVersion, cancellationToken);
        var status = await LoadConsentStatusAsync(connection, transaction, account.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return status;
    }

    // Called inside the Google sign-in transaction. A stale or partial agreement is not stored;
    // the client then asks again through /account/consent.
    private async Task RecordLoginConsentIfCurrentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        ConsentRequest? consent,
        string? clientVersion,
        CancellationToken cancellationToken)
    {
        var legal = LegalDocuments;
        if (!IsCurrentConsent(consent, legal)) return;
        await InsertConsentAsync(connection, transaction, accountId, legal, "google_login", clientVersion, cancellationToken);
    }

    public async Task<AccountDeletionResponse> DeleteAccountAsync(
        string? authorizationHeader,
        AccountDeletionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request?.Confirmation, AccountDeletionConfirmation, StringComparison.Ordinal))
        {
            throw new AuthServiceException("invalid_confirmation", "Account deletion was not confirmed.");
        }

        Guid accountId;
        await using (var connection = await _connectionFactory.OpenConnectionAsync(cancellationToken))
        await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
        {
            var account = await RequireActiveSessionAccountAsync(connection, transaction, authorizationHeader, cancellationToken);
            accountId = account.Id;
            await ExecuteAsync(connection, transaction, "select id from accounts where id = @id for update;", accountId, cancellationToken);

            const string activeBattleSql = """
                select exists (
                    select 1
                    from pvp_match_players p
                    join pvp_matches m on m.id = p.match_id
                    where p.account_id = @id
                      and m.match_status in ('waiting', 'active', 'reconnect_grace'));
                """;
            await using (var command = new NpgsqlCommand(activeBattleSql, connection, transaction))
            {
                command.Parameters.AddWithValue("id", accountId);
                if (await command.ExecuteScalarAsync(cancellationToken) is true)
                {
                    throw new AuthServiceException(
                        "battle_in_progress",
                        "Finish the current battle before deleting the account.");
                }
            }

            await ExecuteAsync(connection, transaction, DeleteAccountDataSql, accountId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // Live battle/matchmaking transports drop the now-invalid sessions.
        NotifyLoginSessionsChanged(accountId);
        return new AccountDeletionResponse(true);
    }

    // Personal data goes; anonymous economy/battle history keeps its account reference.
    // Wallet and collection removals are written to the ledger like any other adjustment.
    private const string DeleteAccountDataSql = """
        insert into account_transactions (
            account_id, transaction_type, resource_gold_delta, ticket_delta, stardust_delta, source_table)
        select account_id, 'admin_adjustment', -resource_gold, -tickets, -stardust, 'account_deletion'
        from user_wallets
        where account_id = @id and (resource_gold <> 0 or tickets <> 0 or stardust <> 0);

        update user_wallets
        set resource_gold = 0, tickets = 0, stardust = 0, updated_at = now()
        where account_id = @id;

        insert into account_transactions (
            account_id, transaction_type, card_id, card_count_delta,
            upgrade_level_before, upgrade_level_after, source_table)
        select account_id, 'admin_adjustment', card_id, -copy_count, upgrade_level, null, 'account_deletion'
        from user_card_collection
        where account_id = @id;

        delete from user_card_collection where account_id = @id;

        insert into account_transactions (
            account_id, transaction_type, pack_id, pack_count_delta, source_table)
        select account_id, 'admin_adjustment', pack_id, -quantity, 'account_deletion'
        from user_pack_inventory
        where account_id = @id and quantity <> 0;

        delete from user_pack_inventory where account_id = @id;

        update draft_runs
        set status = 'abandoned',
            ended_reason = 'abandoned',
            completed_at = coalesce(completed_at, now()),
            updated_at = now()
        where account_id = @id and status in ('drafting', 'ready', 'in_progress');

        update pvp_match_queue
        set queue_status = 'canceled', canceled_at = now(), updated_at = now()
        where account_id = @id and queue_status = 'queued';

        update auth_identity_link_events set metadata = '{}'::jsonb where account_id = @id;

        delete from auth_identities where account_id = @id;

        -- Sessions hold IP address / user agent; refresh tokens cascade with them.
        delete from auth_sessions where account_id = @id;

        update accounts
        set display_name = '탈퇴한 사용자',
            account_status = 'deleted',
            active_login_family_id = null,
            deleted_at = now(),
            updated_at = now()
        where id = @id;
        """;

    private async Task<AccountRow> RequireActiveSessionAccountAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string? authorizationHeader,
        CancellationToken cancellationToken)
    {
        var sessionToken = ExtractBearerToken(authorizationHeader);
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            throw new AuthServiceException("missing_session_token", "Authorization bearer token is required.");
        }

        var session = await FindAccountBySessionAsync(
            connection,
            transaction,
            _tokenService.HashToken(sessionToken),
            cancellationToken);
        if (session?.IsReplaced == true) throw SessionReplaced();
        if (session == null || !session.IsValid)
        {
            throw new AuthServiceException("invalid_session_token", "Session token is invalid, expired, or revoked.");
        }

        EnsureLoginAccountActive(session.Account);
        return session.Account;
    }

    private async Task<ConsentStatusResponse> LoadConsentStatusAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var legal = LegalDocuments;
        const string sql = """
            select terms_version, privacy_version, age_confirmed, agreed_at
            from account_consents
            where account_id = @id
            order by agreed_at desc
            limit 1;
            """;
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var terms = string.Empty;
        var privacy = string.Empty;
        var age = false;
        var agreedAt = string.Empty;
        if (await reader.ReadAsync(cancellationToken))
        {
            terms = reader.GetString(0);
            privacy = reader.GetString(1);
            age = reader.GetBoolean(2);
            agreedAt = ReadUtcDateTimeOffset(reader, 3).ToString("O");
        }

        var isCurrent = age &&
                        string.Equals(terms, legal.TermsVersion, StringComparison.Ordinal) &&
                        string.Equals(privacy, legal.PrivacyVersion, StringComparison.Ordinal);
        return new ConsentStatusResponse(
            legal.TermsVersion,
            legal.PrivacyVersion,
            terms,
            privacy,
            age,
            agreedAt,
            isCurrent,
            legal.TermsUrl,
            legal.PrivacyUrl,
            legal.AccountDeletionUrl);
    }

    private static bool IsCurrentConsent(ConsentRequest? consent, LegalDocumentSettings legal)
    {
        return consent != null &&
               consent.AgeConfirmed &&
               string.Equals(consent.TermsVersion?.Trim(), legal.TermsVersion, StringComparison.Ordinal) &&
               string.Equals(consent.PrivacyVersion?.Trim(), legal.PrivacyVersion, StringComparison.Ordinal);
    }

    private static async Task InsertConsentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        LegalDocumentSettings legal,
        string source,
        string? clientVersion,
        CancellationToken cancellationToken)
    {
        const string sql = """
            insert into account_consents (
                account_id, terms_version, privacy_version, age_confirmed, source, client_version)
            values (@id, @terms, @privacy, true, @source, @clientVersion);
            """;
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("terms", legal.TermsVersion);
        command.Parameters.AddWithValue("privacy", legal.PrivacyVersion);
        command.Parameters.AddWithValue("source", source);
        command.Parameters.AddWithValue(
            "clientVersion",
            string.IsNullOrWhiteSpace(clientVersion) ? DBNull.Value : clientVersion.Trim());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", accountId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
