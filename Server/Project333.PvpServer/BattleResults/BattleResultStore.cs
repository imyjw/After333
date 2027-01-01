using Npgsql;
using NpgsqlTypes;
using Project333.PvpServer.Observability;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Challenges;
using Project333.PvpServer.Runs;
using Project333.PvpServer.Security;

namespace Project333.PvpServer.BattleResults;

public interface IBattleResultStore
{
    bool IsConfigured { get; }
    Task<bool> ApplyAsync(BattleResult result, CancellationToken cancellationToken);
}

// Only deterministic conflicts qualify for quarantine. Storage and unexpected failures retry.
public sealed class BattleResultConflictException(string message) : InvalidOperationException(message);

public sealed class BattleResultStore(
    DbConnectionFactory connectionFactory,
    AnomalyObservationService? anomalyObserver = null,
    ServerSecurityPolicy? security = null,
    ILogger<BattleResultStore>? logger = null) : IBattleResultStore
{
    public bool IsConfigured => connectionFactory.IsConfigured;

    private readonly record struct ChallengeRewardObservation(
        bool Applied,
        EconomyOperationKind Kind,
        Guid AccountId,
        long GoldDelta,
        int TicketDelta,
        long StardustDelta,
        int PackDelta);

    public async Task<bool> ApplyAsync(BattleResult result, CancellationToken cancellationToken)
    {
        result = result.ValidatedCopy();
        var payload = result.ToJson();
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var receipt = new NpgsqlCommand("""
            insert into battle_result_receipts(result_id, match_id, payload)
            values (@id, @match, @payload)
            on conflict (result_id) do nothing;
            """, connection, transaction))
        {
            receipt.Parameters.AddWithValue("id", result.ResultId);
            receipt.Parameters.AddWithValue("match", result.MatchId);
            receipt.Parameters.AddWithValue("payload", NpgsqlDbType.Jsonb, payload);
            if (await receipt.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                await using var existing = new NpgsqlCommand(
                    "select payload = @payload from battle_result_receipts where result_id = @id;", connection, transaction);
                existing.Parameters.AddWithValue("id", result.ResultId);
                existing.Parameters.AddWithValue("payload", NpgsqlDbType.Jsonb, payload);
                if (await existing.ExecuteScalarAsync(cancellationToken) is not true)
                    throw new BattleResultConflictException("A result ID cannot be reused with a different outcome or participant.");
                await transaction.CommitAsync(cancellationToken);
                return false;
            }
        }

        if (result.AiChallengeAttemptId.HasValue)
        {
            var challengeResult = await CompleteAiChallengeAsync(connection, transaction, result, cancellationToken);
            if (!challengeResult.Applied)
                return false;
            await transaction.CommitAsync(cancellationToken);
            if (challengeResult.GoldDelta > 0 || challengeResult.TicketDelta > 0 ||
                challengeResult.StardustDelta > 0 || challengeResult.PackDelta > 0)
            {
                anomalyObserver?.RecordEconomyOutcome(
                    challengeResult.AccountId,
                    challengeResult.Kind,
                    EconomyObservationOutcome.NormalApplied,
                    "dungeon_win_reward",
                    goldDelta: challengeResult.GoldDelta,
                    ticketDelta: challengeResult.TicketDelta,
                    stardustDelta: challengeResult.StardustDelta,
                    packDelta: challengeResult.PackDelta);
            }
            return true;
        }
        await using (var challenge = new NpgsqlCommand(
            "select exists(select 1 from ai_challenge_attempts where match_id=@match);", connection, transaction))
        {
            challenge.Parameters.AddWithValue("match", result.MatchId);
            if (await challenge.ExecuteScalarAsync(cancellationToken) is true)
                throw new BattleResultConflictException("A challenge result must include its authoritative attempt binding.");
        }

        var (matchId, canceled) = await LockPvpMatchAsync(connection, transaction, result, cancellationToken);
        if (canceled) return false; // Dispose rolls the new receipt back.
        // Stable ordering prevents opposing results on the same pair of runs from deadlocking.
        if (!result.IsDraw)
        foreach (var run in result.Runs.OrderBy(r => r.RunId, StringComparer.Ordinal))
        {
            await using var update = new NpgsqlCommand("""
                update draft_runs
                set wins = least(33, wins + @win),
                    losses = least(3, losses + @loss),
                    status = case when wins + @win >= 33 or losses + @loss >= 3 then 'completed' else 'in_progress' end,
                    ended_reason = case when wins + @win >= 33 then 'wins_33' when losses + @loss >= 3 then 'losses_3' else null end,
                    completed_at = case when wins + @win >= 33 or losses + @loss >= 3 then coalesce(completed_at, now()) else completed_at end,
                    updated_at = now()
                where id = @run and account_id = @account and completed_deck_id = @deck
                  and status in ('ready', 'in_progress');
                """, connection, transaction);
            update.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
            update.Parameters.AddWithValue("account", Guid.Parse(run.AccountId));
            update.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
            update.Parameters.AddWithValue("win", run.Won ? 1 : 0);
            update.Parameters.AddWithValue("loss", run.Won ? 0 : 1);
            if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                // Legacy abandon race: never reopen or reward the closed run. Only preserve
                // the peer's outcome after BOTH human seats have been verified against the DB.
                if (matchId.HasValue && !result.UseServerAiOpponent)
                {
                    await using var closed = new NpgsqlCommand("""
                        select 1 from draft_runs where id=@run and account_id=@account and completed_deck_id=@deck
                          and status='completed' and ended_reason='losses_3' and losses=3 for update;
                        """, connection, transaction);
                    closed.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
                    closed.Parameters.AddWithValue("account", Guid.Parse(run.AccountId));
                    closed.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
                    if (await closed.ExecuteScalarAsync(cancellationToken) is 1)
                    {
                        logger?.LogWarning("Result {ResultId}: previously closed seat {Seat} left unchanged.", result.ResultId, run.OnlineSeatId);
                        continue;
                    }
                }
                throw new RunServiceException("run_result_not_recorded",
                    "The result's bound account/run/deck is missing, mismatched or already completed.");
            }

            await using var seatReceipt = new NpgsqlCommand("""
                insert into battle_run_results(result_id, seat, account_id, run_id, deck_id, won)
                values (@id, @seat, @account, @run, @deck, @won);
                """, connection, transaction);
            seatReceipt.Parameters.AddWithValue("id", result.ResultId);
            seatReceipt.Parameters.AddWithValue("seat", run.OnlineSeatId.ToString());
            seatReceipt.Parameters.AddWithValue("account", Guid.Parse(run.AccountId));
            seatReceipt.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
            seatReceipt.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
            seatReceipt.Parameters.AddWithValue("won", run.Won);
            await seatReceipt.ExecuteNonQueryAsync(cancellationToken);
        }

        if (matchId.HasValue)
            await CompletePvpMatchAsync(connection, transaction, matchId.Value, result, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static async Task<ChallengeRewardObservation> CompleteAiChallengeAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        BattleResult result, CancellationToken cancellationToken)
    {
        var run = result.Runs.Single();
        var accountId = Guid.Parse(run.AccountId);
        var attemptId = result.AiChallengeAttemptId!.Value;
        // Use the same wallet-first ordering as all other account economy transactions.
        await using (var wallet = new NpgsqlCommand(
            "select account_id from user_wallets where account_id=@account for update;", connection, transaction))
        {
            wallet.Parameters.AddWithValue("account", accountId);
            if (await wallet.ExecuteScalarAsync(cancellationToken) is not Guid)
                throw new InvalidOperationException("The dungeon wallet is missing.");
        }
        string status, kind;
        string? dailyRewardKind;
        // Bonus Dungeon attempts bind the paid run and its deck; Daily Dungeon attempts (CC-20261212-08) bind the
        // daily draft and its deck. The battle result's RunId is the run or the daily draft, respectively.
        await using (var attempt = new NpgsqlCommand("""
            select a.status, a.challenge_kind, a.daily_reward_kind from ai_challenge_attempts a
            where a.id=@id and a.account_id=@account and a.match_id=@match
              and coalesce(a.run_id,a.daily_draft_id)=@run and a.deck_id=@deck
              and ((a.challenge_kind='bonus' and exists(
                        select 1 from draft_runs r join decks d on d.id=a.deck_id and d.account_id=a.account_id
                            and d.source_run_id=a.run_id
                        where r.id=a.run_id and r.account_id=a.account_id and r.completed_deck_id=a.deck_id))
                or (a.challenge_kind='daily' and exists(
                        select 1 from daily_dungeon_drafts dd
                        where dd.id=a.daily_draft_id and dd.account_id=a.account_id and dd.deck_id=a.deck_id)))
            for update of a;
            """, connection, transaction))
        {
            attempt.Parameters.AddWithValue("id", attemptId);
            attempt.Parameters.AddWithValue("account", accountId);
            attempt.Parameters.AddWithValue("match", result.MatchId);
            attempt.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
            attempt.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
            await using var reader = await attempt.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                throw new BattleResultConflictException("The challenge attempt/account/match/run/deck binding is invalid.");
            status = reader.GetString(0);
            kind = reader.GetString(1);
            dailyRewardKind = reader.IsDBNull(2) ? null : reader.GetString(2);
        }
        // A refunded, canceled attempt can never be revived by delayed result delivery.
        if (status == "canceled")
            return new ChallengeRewardObservation(false, EconomyOperationKind.BonusDungeonReward, accountId, 0, 0, 0, 0);
        if (status != "active")
            throw new BattleResultConflictException("Only a joined, unfinished dungeon battle can record a result.");
        if (kind == AiChallengeService.DailyKind)
            return await CompleteDailyDungeonAsync(connection, transaction, result, run.Won, accountId, attemptId,
                dailyRewardKind ?? throw new InvalidOperationException("A Daily Dungeon attempt has no reward kind."),
                cancellationToken);

        var reward = run.Won ? AiChallengeService.WinResourceGold : 0;
        // Bonus Dungeon (2026-12-12, CC-20261212-06): a win is also one win of the bound run. A loss or draw
        // never adds a run loss. If the run already ended, only the gold is granted.
        var runWinAwarded = false;
        if (run.Won)
        {
            await using var runWin = new NpgsqlCommand("""
                update draft_runs
                set wins = least(33, wins + 1),
                    status = case when wins + 1 >= 33 then 'completed' else 'in_progress' end,
                    ended_reason = case when wins + 1 >= 33 then 'wins_33' else ended_reason end,
                    completed_at = case when wins + 1 >= 33 then coalesce(completed_at, now()) else completed_at end,
                    updated_at = now()
                where id = @run and account_id = @account and completed_deck_id = @deck
                  and status in ('ready', 'in_progress');
                """, connection, transaction);
            runWin.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
            runWin.Parameters.AddWithValue("account", accountId);
            runWin.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
            runWinAwarded = await runWin.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        await using (var settle = new NpgsqlCommand("""
            update ai_challenge_attempts set status='completed', result_id=@result, won=@won,
                resource_gold_awarded=@reward, run_win_awarded=@runWin, ended_reason=@reason,
                completed_at=clock_timestamp()
            where id=@id;
            """, connection, transaction))
        {
            settle.Parameters.AddWithValue("id", attemptId);
            settle.Parameters.AddWithValue("result", result.ResultId);
            settle.Parameters.AddWithValue("won", run.Won);
            settle.Parameters.AddWithValue("reward", reward);
            settle.Parameters.AddWithValue("runWin", runWinAwarded);
            settle.Parameters.AddWithValue("reason", result.EndedReason);
            await settle.ExecuteNonQueryAsync(cancellationToken);
        }
        if (reward > 0)
        {
            await using var credit = new NpgsqlCommand("""
                update user_wallets set resource_gold=resource_gold+@reward, updated_at=clock_timestamp()
                where account_id=@account;
                insert into account_transactions(account_id,transaction_type,resource_gold_delta,ticket_delta,source_table,source_id)
                values (@account,'reward',@reward,0,'ai_challenge_attempts',@id);
                """, connection, transaction);
            credit.Parameters.AddWithValue("account", accountId);
            credit.Parameters.AddWithValue("reward", reward);
            credit.Parameters.AddWithValue("id", attemptId);
            await credit.ExecuteNonQueryAsync(cancellationToken);
        }
        // Deliberately no run losses, battle_run_results, reward_grants, collection, or ticket updates.
        return new ChallengeRewardObservation(true, EconomyOperationKind.BonusDungeonReward, accountId, reward, 0, 0, 0);
    }

    // Daily Dungeon win rewards: gold 33, one unopened general_5 card pack in user_pack_inventory (AG-20261213-02),
    // Stardust 1 or tickets 1, by the reward kind fixed at admission. Loss/draw: nothing. Never touches draft_runs.
    private static async Task<ChallengeRewardObservation> CompleteDailyDungeonAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        BattleResult result, bool won, Guid accountId, Guid attemptId, string rewardKind, CancellationToken cancellationToken)
    {
        long gold = 0, stardust = 0;
        var tickets = 0;
        string? awardedPackId = null;
        if (won)
        {
            switch (rewardKind)
            {
                case Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.Gold:
                    gold = Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.GoldReward; break;
                case Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.Stardust:
                    stardust = Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.StardustReward; break;
                case Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.Tickets:
                    tickets = Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.TicketReward; break;
                case Project333.PvpServer.DailyDungeon.DailyDungeonSchedule.CardPack:
                    awardedPackId = Project333.PvpServer.Economy.EconomyRules.GeneralCardPackKind;
                    break;
                default: throw new InvalidOperationException("Unknown Daily Dungeon reward kind.");
            }
        }
        await using (var settle = new NpgsqlCommand("""
            update ai_challenge_attempts set status='completed', result_id=@result, won=@won,
                resource_gold_awarded=@gold, tickets_awarded=@tickets, stardust_awarded=@stardust,
                pack_card_ids=null, pack_id_awarded=@packId, surplus_gold_awarded=0,
                surplus_conversions=null, ended_reason=@reason, completed_at=clock_timestamp()
            where id=@id;
            """, connection, transaction))
        {
            settle.Parameters.AddWithValue("id", attemptId);
            settle.Parameters.AddWithValue("result", result.ResultId);
            settle.Parameters.AddWithValue("won", won);
            settle.Parameters.AddWithValue("gold", gold);
            settle.Parameters.AddWithValue("tickets", tickets);
            settle.Parameters.AddWithValue("stardust", stardust);
            settle.Parameters.AddWithValue("packId", NpgsqlDbType.Text,
                awardedPackId == null ? DBNull.Value : awardedPackId);
            settle.Parameters.AddWithValue("reason", result.EndedReason);
            await settle.ExecuteNonQueryAsync(cancellationToken);
        }
        if (!won) return new ChallengeRewardObservation(true, EconomyOperationKind.DailyDungeonReward, accountId, 0, 0, 0, 0);
        await using (var credit = new NpgsqlCommand("""
            update user_wallets set resource_gold=resource_gold+@gold, tickets=tickets+@tickets,
                stardust=stardust+@stardust, updated_at=clock_timestamp()
            where account_id=@account;
            insert into account_transactions(account_id,transaction_type,resource_gold_delta,ticket_delta,stardust_delta,
                pack_id,pack_count_delta,source_table,source_id)
            values (@account,'reward',@gold,@tickets,@stardust,@packId,@packCount,'ai_challenge_attempts',@id);
            """, connection, transaction))
        {
            credit.Parameters.AddWithValue("account", accountId);
            credit.Parameters.AddWithValue("gold", gold);
            credit.Parameters.AddWithValue("tickets", tickets);
            credit.Parameters.AddWithValue("stardust", stardust);
            credit.Parameters.AddWithValue("packId", NpgsqlDbType.Text, awardedPackId == null ? DBNull.Value : awardedPackId);
            credit.Parameters.AddWithValue("packCount", NpgsqlDbType.Integer, awardedPackId == null ? DBNull.Value : 1);
            credit.Parameters.AddWithValue("id", attemptId);
            await credit.ExecuteNonQueryAsync(cancellationToken);
        }
        if (awardedPackId != null)
        {
            await Project333.PvpServer.Shop.PackInventoryService.GrantPacksAsync(
                connection, transaction, accountId, awardedPackId, 1, cancellationToken);
        }
        return new ChallengeRewardObservation(true, EconomyOperationKind.DailyDungeonReward, accountId,
            gold, tickets, stardust, awardedPackId != null ? 1 : 0);
    }

    private async Task<(Guid? Id, bool Canceled)> LockPvpMatchAsync(NpgsqlConnection connection,
        NpgsqlTransaction transaction, BattleResult result, CancellationToken cancellationToken)
    {
        Guid matchId;
        await using (var find = new NpgsqlCommand("""
            select id, match_status, opponent_kind, ai_fallback_account_id
            from pvp_matches where match_id=@match for update;
            """, connection, transaction))
        {
            find.Parameters.AddWithValue("match", result.MatchId);
            await using var reader = await find.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                if (security?.LocalTools == true) return (null, false);
                throw new BattleResultConflictException("Missing authoritative match.");
            }
            matchId = reader.GetGuid(0);
            if (reader.GetString(1) == "canceled") return (matchId, true);
            var ai = result.UseServerAiOpponent;
            if (reader.GetString(1) is not ("active" or "reconnect_grace") ||
                reader.GetString(2) != (ai ? "ai" : "human") ||
                result.Runs.Count != (ai ? 1 : 2) ||
                (ai && (reader.IsDBNull(3) || reader.GetGuid(3) != Guid.Parse(result.Runs[0].AccountId))))
                throw new BattleResultConflictException("Match status, mode or participants differ from the result.");
        }
        foreach (var run in result.Runs)
        {
            await using var check = new NpgsqlCommand("""
                select 1 from pvp_match_players p
                join draft_runs r on r.id=p.run_id and r.account_id=p.account_id and r.completed_deck_id=p.deck_id
                join decks d on d.id=p.deck_id and d.account_id=p.account_id and d.source_run_id=p.run_id
                where p.match_id=@match and p.seat=@seat and p.account_id=@account
                  and p.run_id=@run and p.deck_id=@deck and p.runtime_player_id=@runtime
                for update of p;
                """, connection, transaction);
            check.Parameters.AddWithValue("match", matchId);
            check.Parameters.AddWithValue("seat", run.OnlineSeatId.ToString());
            check.Parameters.AddWithValue("runtime", run.SeatId.ToString());
            check.Parameters.AddWithValue("account", Guid.Parse(run.AccountId));
            check.Parameters.AddWithValue("run", Guid.Parse(run.RunId));
            check.Parameters.AddWithValue("deck", Guid.Parse(run.DeckId));
            if (await check.ExecuteScalarAsync(cancellationToken) is not 1)
                throw new BattleResultConflictException("Persisted match participant differs from the server result.");
        }
        return (matchId, false);
    }

    private static async Task CompletePvpMatchAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid matchId, BattleResult result, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            update pvp_match_players
            set player_status = case when @draw then 'draw' when seat=@winner then 'winner' else 'loser' end,
                final_result = case when @draw then 'draw' when seat=@winner then 'win' else 'loss' end,
                reconnect_deadline_at=null, disconnected_at=null, last_seen_at=now()
            where match_id=@match and account_id=any(@participants);
            update pvp_match_connections
            set connection_status='closed', disconnected_at=coalesce(disconnected_at,now()), last_seen_at=now()
            where match_id=@match and connection_status='active';
            update pvp_matches
            set match_status='completed',
                winner_account_id=case when @draw then null else
                    (select account_id from pvp_match_players where match_id=@match and seat=@winner) end,
                ended_reason=@reason, completed_at=coalesce(completed_at,now()), updated_at=now()
            where id=@match;
            """, connection, transaction);
        command.Parameters.AddWithValue("match", matchId);
        command.Parameters.AddWithValue("winner", result.WinnerSeat.ToString());
        command.Parameters.AddWithValue("participants", NpgsqlDbType.Array | NpgsqlDbType.Uuid,
            result.Runs.Select(r => Guid.Parse(r.AccountId)).ToArray());
        command.Parameters.AddWithValue("draw", result.IsDraw);
        command.Parameters.AddWithValue("reason", result.EndedReason);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
