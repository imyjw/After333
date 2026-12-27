using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Challenges;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Runs;

namespace Project333.PvpServer.DailyDungeon;

/// <summary>
/// Daily Dungeon deck-building and status (CC-20261212-08). One 33-card deck per account per Korean day, built with
/// the same offer rules as the paid run (Legendary opening, copy limits, 3 rerolls) and stored apart from draft_runs.
/// </summary>
public sealed class DailyDungeonService
{
    private readonly DbConnectionFactory _connectionFactory;
    private readonly AiChallengeService _challenges;
    private readonly ServerDraftOfferGenerator _offers;

    public DailyDungeonService(DbConnectionFactory connectionFactory, AiChallengeService challenges)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _challenges = challenges ?? throw new ArgumentNullException(nameof(challenges));
        _offers = new ServerDraftOfferGenerator(PrototypeCardDefinitions.LoadCardDefinitionDatabase());
    }

    public bool IsDatabaseConfigured => _connectionFactory.IsConfigured;

    public async Task<DailyDungeonStatusResponse> GetStatusAsync(Guid accountId, CancellationToken ct)
    {
        DateTimeOffset now;
        DailyDungeonDraftDto? draft;
        await using (var db = await _connectionFactory.OpenConnectionAsync(ct))
        {
            now = await ReadClockAsync(db, null, ct);
            draft = await LoadDraftAsync(db, null, accountId, DailyDungeonSchedule.KoreanDay(now), forUpdate: false, ct);
        }
        var today = DailyDungeonSchedule.KoreanDay(now);
        var (remaining, pending, history) = await _challenges.GetDailyUsageAsync(accountId, today, ct);
        var reward = DailyDungeonSchedule.RewardKind(today);
        return new DailyDungeonStatusResponse(today.ToString("yyyy-MM-dd"), today.DayOfWeek.ToString(), reward,
            DailyDungeonSchedule.RewardAmount(reward), DailyDungeonSchedule.NextResetUtc(today), now.ToUniversalTime(),
            DailyDungeonSchedule.DailyAttemptLimit, remaining, draft, pending, history,
            Enumerable.Range(0, 7).Select(i => DailyDungeonSchedule.RewardKind(
                today.AddDays(i - ((int)today.DayOfWeek + 6) % 7))).ToArray());
    }

    public async Task<DailyDungeonDraftResponse> StartDraftAsync(Guid accountId, CancellationToken ct)
    {
        await using var db = await _connectionFactory.OpenConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        await LockAccountAsync(db, tx, accountId, ct);
        var today = DailyDungeonSchedule.KoreanDay(await ReadClockAsync(db, tx, ct));
        var existing = await LoadDraftAsync(db, tx, accountId, today, forUpdate: true, ct);
        if (existing != null)
        {
            await tx.CommitAsync(ct);
            return new DailyDungeonDraftResponse(existing, true);
        }

        var seed = RandomNumberGenerator.GetInt32(int.MaxValue);
        var offer = _offers.CreateOffer(seed, Array.Empty<string>());
        await using (var insert = new NpgsqlCommand("""
            insert into daily_dungeon_drafts(id,account_id,dungeon_day,status,draft_seed,current_offer_card_ids)
            values (@id,@account,@day,'drafting',@seed,cast(@offer as jsonb));
            """, db, tx))
        {
            insert.Parameters.AddWithValue("id", Guid.NewGuid());
            insert.Parameters.AddWithValue("account", accountId);
            insert.Parameters.AddWithValue("day", today);
            insert.Parameters.AddWithValue("seed", seed);
            insert.Parameters.AddWithValue("offer", JsonSerializer.Serialize(offer));
            await insert.ExecuteNonQueryAsync(ct);
        }
        var created = await LoadDraftAsync(db, tx, accountId, today, forUpdate: false, ct)
            ?? throw new RunServiceException("daily_dungeon_draft_unavailable", "The Daily Dungeon deck could not be created.");
        await tx.CommitAsync(ct);
        return new DailyDungeonDraftResponse(created, false);
    }

    public async Task<DailyDungeonDraftResponse> SelectAsync(Guid accountId, DailyDungeonSelectRequest? request,
        CancellationToken ct)
    {
        if (request == null || !Guid.TryParse(request.DraftId, out var draftId))
            throw new RunServiceException("daily_dungeon_request_invalid", "The Daily Dungeon deck ID is required.");
        await using var db = await _connectionFactory.OpenConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        await LockAccountAsync(db, tx, accountId, ct);
        var row = await LoadTodayDraftRowAsync(db, tx, accountId, draftId, ct);
        var picks = row.Picks.ToList();
        if (request.PickIndex < picks.Count)
        {
            // A resent selection for an already saved pick replays it; anything else is stale.
            if (string.Equals(picks[request.PickIndex], request.CardId?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var replay = await LoadDraftAsync(db, tx, accountId, row.Day, forUpdate: false, ct);
                await tx.CommitAsync(ct);
                return new DailyDungeonDraftResponse(replay!, true);
            }
            throw new RunServiceException("stale_draft_pick_index", "The Daily Dungeon deck changed. Refresh it.");
        }
        if (row.Status != "drafting" || request.PickIndex != picks.Count)
            throw new RunServiceException("stale_draft_pick_index", "The Daily Dungeon deck changed. Refresh it.");

        var selected = _offers.ResolveSelectedCard(row.Offer, request.CardId);
        picks.Add(selected);
        if (picks.Count < ServerDraftOfferGenerator.DeckSize)
        {
            var next = _offers.CreateOfferFromSavedPicks(row.Seed, picks);
            await SaveDraftAsync(db, tx, draftId, picks, next, row.RerollsUsed, ct);
        }
        else
        {
            var deck = _offers.ValidateSavedCompletedDeck(picks);
            var deckId = Guid.NewGuid();
            await using (var insertDeck = new NpgsqlCommand("""
                insert into decks(id,account_id,name,deck_type,source_run_id,card_definition_version)
                values (@id,@account,@name,'daily_dungeon',null,'daily-dungeon');
                """, db, tx))
            {
                insertDeck.Parameters.AddWithValue("id", deckId);
                insertDeck.Parameters.AddWithValue("account", accountId);
                insertDeck.Parameters.AddWithValue("name", "Daily Dungeon " + row.Day.ToString("yyyy-MM-dd"));
                await insertDeck.ExecuteNonQueryAsync(ct);
            }
            for (var slot = 0; slot < deck.Count; slot++)
            {
                await using var card = new NpgsqlCommand(
                    "insert into deck_cards(deck_id,slot_index,card_id) values (@deck,@slot,@card);", db, tx);
                card.Parameters.AddWithValue("deck", deckId);
                card.Parameters.AddWithValue("slot", slot);
                card.Parameters.AddWithValue("card", deck[slot]);
                await card.ExecuteNonQueryAsync(ct);
            }
            await using var complete = new NpgsqlCommand("""
                update daily_dungeon_drafts set picks=cast(@picks as jsonb), current_offer_card_ids='[]'::jsonb,
                    status='ready', deck_id=@deck, completed_at=clock_timestamp(), updated_at=clock_timestamp()
                where id=@id;
                """, db, tx);
            complete.Parameters.AddWithValue("id", draftId);
            complete.Parameters.AddWithValue("picks", JsonSerializer.Serialize(picks));
            complete.Parameters.AddWithValue("deck", deckId);
            await complete.ExecuteNonQueryAsync(ct);
        }
        var saved = await LoadDraftAsync(db, tx, accountId, row.Day, forUpdate: false, ct);
        await tx.CommitAsync(ct);
        return new DailyDungeonDraftResponse(saved!, false);
    }

    public async Task<DailyDungeonDraftResponse> RerollAsync(Guid accountId, DailyDungeonRerollRequest? request,
        CancellationToken ct)
    {
        if (request == null || !Guid.TryParse(request.DraftId, out var draftId) ||
            !Guid.TryParseExact(request.RequestId, "D", out var requestId) || requestId == Guid.Empty)
            throw new RunServiceException("daily_dungeon_request_invalid", "The Daily Dungeon deck ID and request ID are required.");
        await using var db = await _connectionFactory.OpenConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        await LockAccountAsync(db, tx, accountId, ct);
        var row = await LoadTodayDraftRowAsync(db, tx, accountId, draftId, ct);
        await using (var previous = new NpgsqlCommand(
            "select 1 from daily_dungeon_draft_rerolls where draft_id=@draft and request_id=@request;", db, tx))
        {
            previous.Parameters.AddWithValue("draft", draftId);
            previous.Parameters.AddWithValue("request", requestId);
            if (await previous.ExecuteScalarAsync(ct) != null)
            {
                var replay = await LoadDraftAsync(db, tx, accountId, row.Day, forUpdate: false, ct);
                await tx.CommitAsync(ct);
                return new DailyDungeonDraftResponse(replay!, true);
            }
        }
        if (row.Status != "drafting" || request.PickIndex != row.Picks.Count)
            throw new RunServiceException("stale_draft_pick_index", "The Daily Dungeon deck changed. Refresh it.");
        if (request.RerollsUsed != row.RerollsUsed)
            throw new RunServiceException("stale_draft_reroll", "The Daily Dungeon reroll count changed. Refresh it.");
        if (row.RerollsUsed >= DailyDungeonSchedule.DraftRerollLimit)
            throw new RunServiceException("draft_reroll_limit_reached", "All three rerolls for today's Daily Dungeon deck have been used.");

        var rerollNumber = row.RerollsUsed + 1;
        var offer = _offers.CreateRerollOfferFromSavedPicks(row.Seed, row.Picks, rerollNumber);
        await using (var record = new NpgsqlCommand("""
            insert into daily_dungeon_draft_rerolls(draft_id,reroll_index,pick_index,request_id,discarded_offer_card_ids,new_offer_card_ids)
            values (@draft,@index,@pick,@request,cast(@discarded as jsonb),cast(@offer as jsonb));
            """, db, tx))
        {
            record.Parameters.AddWithValue("draft", draftId);
            record.Parameters.AddWithValue("index", row.RerollsUsed);
            record.Parameters.AddWithValue("pick", row.Picks.Count);
            record.Parameters.AddWithValue("request", requestId);
            record.Parameters.AddWithValue("discarded", JsonSerializer.Serialize(row.Offer));
            record.Parameters.AddWithValue("offer", JsonSerializer.Serialize(offer));
            await record.ExecuteNonQueryAsync(ct);
        }
        await SaveDraftAsync(db, tx, draftId, row.Picks, offer, rerollNumber, ct);
        var saved = await LoadDraftAsync(db, tx, accountId, row.Day, forUpdate: false, ct);
        await tx.CommitAsync(ct);
        return new DailyDungeonDraftResponse(saved!, false);
    }

    /// <summary>The battle deck for a Daily Dungeon admission. Not limited to today: a reserved attempt keeps its day.</summary>
    public async Task<IReadOnlyList<string>> LoadBattleDeckCardIdsAsync(AuthenticatedAccount account, string? draftId,
        string? deckId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (!Guid.TryParse(draftId, out var draft) || !Guid.TryParse(deckId, out var deck))
            throw new RunServiceException("battle_deck_not_found", "The Daily Dungeon deck was not found.");
        await using var db = await _connectionFactory.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            select c.card_id from daily_dungeon_drafts d
            join decks k on k.id=d.deck_id and k.account_id=d.account_id and k.deck_type='daily_dungeon'
            join deck_cards c on c.deck_id=k.id
            where d.id=@draft and d.account_id=@account and d.deck_id=@deck and d.status='ready'
            order by c.slot_index;
            """, db);
        command.Parameters.AddWithValue("draft", draft);
        command.Parameters.AddWithValue("account", account.Account.Id);
        command.Parameters.AddWithValue("deck", deck);
        var cards = new List<string>(ServerDraftOfferGenerator.DeckSize);
        await using (var reader = await command.ExecuteReaderAsync(ct))
            while (await reader.ReadAsync(ct)) cards.Add(reader.GetString(0));
        if (cards.Count != ServerDraftOfferGenerator.DeckSize)
            throw new RunServiceException("battle_deck_not_found", "The Daily Dungeon deck was not found or is incomplete.");
        return cards;
    }

    private sealed record DraftRow(Guid Id, DateOnly Day, string Status, int Seed, IReadOnlyList<string> Picks,
        IReadOnlyList<string> Offer, int RerollsUsed);

    private static async Task<DraftRow> LoadTodayDraftRowAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        Guid accountId, Guid draftId, CancellationToken ct)
    {
        var today = DailyDungeonSchedule.KoreanDay(await ReadClockAsync(db, tx, ct));
        await using var command = new NpgsqlCommand("""
            select id,dungeon_day,status,draft_seed,picks::text,current_offer_card_ids::text,rerolls_used
            from daily_dungeon_drafts where id=@id and account_id=@account for update;
            """, db, tx);
        command.Parameters.AddWithValue("id", draftId);
        command.Parameters.AddWithValue("account", accountId);
        DraftRow row;
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct))
                throw new RunServiceException("daily_dungeon_draft_not_found", "The Daily Dungeon deck was not found.");
            row = new DraftRow(reader.GetGuid(0), DateOnly.FromDateTime(reader.GetDateTime(1)), reader.GetString(2),
                reader.GetInt32(3), ParseIds(reader.GetString(4)), ParseIds(reader.GetString(5)), reader.GetInt32(6));
        }
        // After midnight yesterday's unfinished deck is discarded: the client must start today's deck.
        if (row.Day != today)
            throw new RunServiceException("daily_dungeon_day_changed", "The Daily Dungeon changed at midnight. Build today's deck.");
        return row;
    }

    private static async Task<DailyDungeonDraftDto?> LoadDraftAsync(NpgsqlConnection db, NpgsqlTransaction? tx,
        Guid accountId, DateOnly day, bool forUpdate, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            "select id,dungeon_day,status,picks::text,current_offer_card_ids::text,rerolls_used,deck_id " +
            "from daily_dungeon_drafts where account_id=@account and dungeon_day=@day" + (forUpdate ? " for update;" : ";"),
            db, tx);
        command.Parameters.AddWithValue("account", accountId);
        command.Parameters.AddWithValue("day", day);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new DailyDungeonDraftDto(reader.GetGuid(0), DateOnly.FromDateTime(reader.GetDateTime(1)).ToString("yyyy-MM-dd"),
            reader.GetString(2), ParseIds(reader.GetString(3)), ParseIds(reader.GetString(4)), reader.GetInt32(5),
            DailyDungeonSchedule.DraftRerollLimit, reader.IsDBNull(6) ? null : reader.GetGuid(6));
    }

    private static async Task SaveDraftAsync(NpgsqlConnection db, NpgsqlTransaction tx, Guid draftId,
        IReadOnlyList<string> picks, IReadOnlyList<string> offer, int rerollsUsed, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("""
            update daily_dungeon_drafts set picks=cast(@picks as jsonb), current_offer_card_ids=cast(@offer as jsonb),
                rerolls_used=@rerolls, updated_at=clock_timestamp()
            where id=@id;
            """, db, tx);
        command.Parameters.AddWithValue("id", draftId);
        command.Parameters.AddWithValue("picks", JsonSerializer.Serialize(picks));
        command.Parameters.AddWithValue("offer", JsonSerializer.Serialize(offer));
        command.Parameters.AddWithValue("rerolls", rerollsUsed);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static IReadOnlyList<string> ParseIds(string json) =>
        JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>();

    // Serializes one account's deck-building writes (wallet row lock, same order as other account operations).
    private static async Task LockAccountAsync(NpgsqlConnection db, NpgsqlTransaction tx, Guid accountId, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("""
            select w.account_id from user_wallets w join accounts a on a.id=w.account_id
            where w.account_id=@account and a.account_status='active' and not a.is_banned for update of w;
            """, db, tx);
        command.Parameters.AddWithValue("account", accountId);
        if (await command.ExecuteScalarAsync(ct) is not Guid)
            throw new RunServiceException("daily_dungeon_account_unavailable", "The account is unavailable.");
    }

    private static async Task<DateTimeOffset> ReadClockAsync(NpgsqlConnection db, NpgsqlTransaction? tx, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("select clock_timestamp();", db, tx);
        return new DateTimeOffset((DateTime)(await command.ExecuteScalarAsync(ct))!);
    }
}
