using Npgsql;
using Project333.PvpServer.DailyDungeon;

namespace Project333.PvpServer.Challenges;

/// <summary>
/// Daily Dungeon admissions (CC-20261212-08). Same durable admission/replay/cancellation flow as the Bonus
/// Dungeon, but bound to the account's Daily Dungeon deck and limited to three per Korean calendar day.
/// The day and the reward kind are fixed when the admission is accepted.
/// </summary>
public sealed partial class AiChallengeService
{
    public async Task<DailyDungeonStartResponse> StartDailyAsync(
        Guid accountId, DailyDungeonStartRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (accountId == Guid.Empty || request.RequestId == Guid.Empty ||
            !Guid.TryParse(request.DraftId, out var draftId) || draftId == Guid.Empty ||
            !Guid.TryParse(request.DeckId, out var deckId) || deckId == Guid.Empty)
            throw Error("daily_dungeon_request_invalid", "A request ID and today's Daily Dungeon deck are required.");

        await using var db = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        await LockMatchmakingAsync(db, tx, cancellationToken);
        await LockWalletAsync(db, tx, accountId, cancellationToken);
        var now = await ReadClockAsync(db, tx, cancellationToken);
        var today = DailyDungeonSchedule.KoreanDay(now);

        var previous = await ReadAttemptAsync(db, tx, accountId, requestId: request.RequestId, cancellationToken: cancellationToken);
        if (previous != null)
        {
            EnsureDailyBinding(previous, draftId, deckId);
            var replay = await DailyResponseAsync(db, tx, accountId, previous, true, cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return replay;
        }

        var pending = await ReadAttemptAsync(db, tx, accountId, pendingOnly: true, cancellationToken: cancellationToken);
        if (pending != null)
        {
            if (pending.Kind != DailyKind)
                throw Error("ai_challenge_pending", "Finish the reserved Bonus Dungeon battle first.");
            EnsureDailyBinding(pending, draftId, deckId);
            await SaveRequestAsync(db, tx, accountId, request.RequestId, pending.AttemptId, cancellationToken);
            var replay = await DailyResponseAsync(db, tx, accountId, pending, true, cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return replay;
        }

        await using (var valid = new NpgsqlCommand("""
            select count(*) from daily_dungeon_drafts d join decks k on k.id=d.deck_id
            where d.id=@draft and d.account_id=@account and d.dungeon_day=@today and d.status='ready'
              and d.deck_id=@deck and k.account_id=@account and k.deck_type='daily_dungeon'
              and (select count(*) from deck_cards where deck_id=k.id)=33;
            """, db, tx))
        {
            valid.Parameters.AddWithValue("draft", draftId);
            valid.Parameters.AddWithValue("account", accountId);
            valid.Parameters.AddWithValue("today", today);
            valid.Parameters.AddWithValue("deck", deckId);
            if ((long)(await valid.ExecuteScalarAsync(cancellationToken))! != 1)
                throw Error("daily_dungeon_deck_invalid", "The Daily Dungeon requires today's completed 33-card deck.");
        }
        if (await IsBattleBusyAsync(db, tx, accountId, now, cancellationToken))
            throw Error("battle_already_active", "Finish or reconnect to the current battle before entering the Daily Dungeon.");
        if (await DailyRemainingAsync(db, tx, accountId, today, cancellationToken) <= 0)
            throw Error("daily_dungeon_limit", "All three Daily Dungeon attempts for today have been used.");

        var rewardKind = DailyDungeonSchedule.RewardKind(today);
        var attemptId = Guid.NewGuid();
        var matchId = "challenge-" + Guid.NewGuid().ToString("N");
        await using (var insert = new NpgsqlCommand("""
            insert into ai_challenge_attempts(id,account_id,request_id,run_id,deck_id,match_id,challenge_day,created_at,
                challenge_kind,daily_draft_id,daily_reward_kind)
            values (@id,@account,@request,null,@deck,@match,@day,@now,'daily',@draft,@reward);
            """, db, tx))
        {
            insert.Parameters.AddWithValue("id", attemptId);
            insert.Parameters.AddWithValue("account", accountId);
            insert.Parameters.AddWithValue("request", request.RequestId);
            insert.Parameters.AddWithValue("deck", deckId);
            insert.Parameters.AddWithValue("match", matchId);
            insert.Parameters.AddWithValue("day", today);
            insert.Parameters.AddWithValue("now", now);
            insert.Parameters.AddWithValue("draft", draftId);
            insert.Parameters.AddWithValue("reward", rewardKind);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await SaveRequestAsync(db, tx, accountId, request.RequestId, attemptId, cancellationToken);
        var attempt = new AiChallengeAttemptDto(attemptId, matchId, draftId, deckId, "reserved",
            Kind: DailyKind, DailyRewardKind: rewardKind);
        var response = await DailyResponseAsync(db, tx, accountId, attempt, false, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return response;
    }

    /// <summary>Remaining attempts for the Korean day and the reserved/active Daily Dungeon attempt, if any.</summary>
    public async Task<(int Remaining, AiChallengeAttemptDto? Pending, List<DailyOutcome> History)> GetDailyUsageAsync(
        Guid accountId, DateOnly koreanDay, CancellationToken cancellationToken)
    {
        await using var db = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var remaining = await DailyRemainingAsync(db, tx, accountId, koreanDay, cancellationToken);
        var pending = await ReadAttemptAsync(db, tx, accountId, pendingOnly: true,
            cancellationToken: cancellationToken, kind: DailyKind);
        // A draw and a defeat both have won=false. Read the authoritative match receipt.
        var history = new List<DailyOutcome>();
        await using var query = new NpgsqlCommand("""
            select a.id, case when a.won then 'win' when r.payload->>'IsDraw'='true' then 'draw' else 'loss' end,
                   a.daily_reward_kind,
                   case when not a.won then 0 when daily_reward_kind='gold' then resource_gold_awarded
                        when daily_reward_kind='stardust' then stardust_awarded
                        when daily_reward_kind='tickets' then tickets_awarded
                        when pack_id_awarded is not null or pack_card_ids is not null then 1 else 0 end::bigint
            from ai_challenge_attempts a left join battle_result_receipts r on r.result_id=a.result_id
            where a.account_id=@account and challenge_kind='daily' and challenge_day=@day
              and status='completed' and refunded_at is null
            order by a.created_at,a.id
            """, db, tx);
        query.Parameters.AddWithValue("account", accountId);
        query.Parameters.AddWithValue("day", koreanDay);
        await using (var rows = await query.ExecuteReaderAsync(cancellationToken))
            while (await rows.ReadAsync(cancellationToken))
                history.Add(new DailyOutcome(rows.GetGuid(0), rows.GetString(1), rows.GetString(2), rows.GetInt64(3)));
        await tx.CommitAsync(cancellationToken);
        return (remaining, pending, history);
    }

    private async Task<DailyDungeonStartResponse> DailyResponseAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        Guid account, AiChallengeAttemptDto attempt, bool replayed, CancellationToken ct)
    {
        // The attempt keeps its own admission day; remaining attempts are counted for that day.
        DateOnly day;
        await using (var command = new NpgsqlCommand(
            "select challenge_day from ai_challenge_attempts where id=@id;", db, tx))
        {
            command.Parameters.AddWithValue("id", attempt.AttemptId);
            day = (await command.ExecuteScalarAsync(ct)) is DateTime date
                ? DateOnly.FromDateTime(date)
                : DailyDungeonSchedule.KoreanDay(await ReadClockAsync(db, tx, ct));
        }
        return new DailyDungeonStartResponse(attempt.AttemptId, attempt.MatchId, attempt.RunId, attempt.DeckId,
            attempt.Status, attempt.DailyRewardKind ?? string.Empty,
            await DailyRemainingAsync(db, tx, account, day, ct), replayed);
    }

    private static async Task<int> DailyRemainingAsync(NpgsqlConnection db, NpgsqlTransaction tx, Guid account,
        DateOnly day, CancellationToken ct)
    {
        await using var count = new NpgsqlCommand("""
            select count(*) from ai_challenge_attempts
            where account_id=@account and challenge_kind='daily' and challenge_day=@day and refunded_at is null;
            """, db, tx);
        count.Parameters.AddWithValue("account", account);
        count.Parameters.AddWithValue("day", day);
        return Math.Max(0, DailyDungeonSchedule.DailyAttemptLimit - checked((int)(long)(await count.ExecuteScalarAsync(ct))!));
    }

    private static async Task<bool> IsBattleBusyAsync(NpgsqlConnection db, NpgsqlTransaction tx, Guid account,
        DateTimeOffset now, CancellationToken ct)
    {
        await using var busy = new NpgsqlCommand("""
            select exists(select 1 from pvp_match_reservations
                    where account_id=@account and expires_at>@now)
                or exists(select 1 from pvp_match_queue where account_id=@account and queue_status='queued'
                    and (expires_at is null or expires_at>@now))
                or exists(select 1 from pvp_match_players p join pvp_matches m on m.id=p.match_id
                    where p.account_id=@account and m.match_status in ('waiting','active','reconnect_grace')
                      and (m.opponent_kind<>'ai' or m.ai_fallback_account_id=@account)
                      and (exists(select 1 from pvp_match_connections c
                          where c.match_id=m.id and c.account_id=@account and c.connection_status='active')
                          or (m.match_status in ('active','reconnect_grace') and p.reconnect_deadline_at>@now)));
            """, db, tx);
        busy.Parameters.AddWithValue("account", account);
        busy.Parameters.AddWithValue("now", now);
        return await busy.ExecuteScalarAsync(ct) is true;
    }

    private static void EnsureDailyBinding(AiChallengeAttemptDto attempt, Guid draftId, Guid deckId)
    {
        if (attempt.Kind != DailyKind || attempt.RunId != draftId || attempt.DeckId != deckId)
            throw Error("ai_challenge_request_conflict", "A Daily Dungeon request cannot be reused with another deck or dungeon.");
    }
}
