using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.BattleResults;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Challenges;
using Project333.PvpServer.DailyDungeon;
using Project333.PvpServer.Messages;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Runs;
using Project333.Runtime.Application.Online;

// Daily Dungeon (요일 던전, CC-20261212-08): deck-building, three admissions per Korean day, rewards by kind,
// midnight boundaries and server-cancel refunds against the fresh isolated database only.
static class DailyDungeonChecks
{
    public static async Task Run(NpgsqlConnection db, IConfiguration configuration, Action<string> pass, CancellationToken ct)
    {
        Require(db.Database == "after333_run_authority" && db.Host == "127.0.0.1" && db.Port == 15439,
            "Daily Dungeon checks require the isolated authority database.");
        var factory = new DbConnectionFactory(configuration);
        var challenges = new AiChallengeService(factory);
        var daily = new DailyDungeonService(factory, challenges);
        var store = new BattleResultStore(factory);
        var account = await CreateAccount(db, ct);

        var empty = await daily.GetStatusAsync(account, ct);
        var today = DateOnly.Parse(empty.DungeonDay);
        Require(empty.Draft == null && empty.RemainingAttempts == 3 && empty.AttemptLimit == 3
            && empty.RewardKind == DailyDungeonSchedule.RewardKind(today)
            && empty.NextResetUtc == DailyDungeonSchedule.NextResetUtc(today),
            "A new account sees today's dungeon, three attempts and no deck, without a paid run or tickets.");
        await Reject(() => challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            Guid.NewGuid().ToString(), Guid.NewGuid().ToString()), ct), "daily_dungeon_deck_invalid");
        pass("Daily Dungeon status needs no run or tickets; entering without today's deck fails without charging");

        var started = await daily.StartDraftAsync(account, ct);
        var again = await daily.StartDraftAsync(account, ct);
        Require(!started.Replayed && again.Replayed && again.Draft.DraftId == started.Draft.DraftId
            && started.Draft.Status == "drafting" && started.Draft.CurrentOfferCardIds.Count == 3
            && started.Draft.RerollLimit == 3, "Deck-building starts once per day with a three-card opening offer.");
        var draftId = started.Draft.DraftId;
        var rerollRequest = new DailyDungeonRerollRequest(draftId.ToString(), 0, 0, Guid.NewGuid().ToString("D"));
        var rerolled = await daily.RerollAsync(account, rerollRequest, ct);
        var rerollReplay = await daily.RerollAsync(account, rerollRequest, ct);
        Require(!rerolled.Replayed && rerolled.Draft.RerollsUsed == 1 && rerollReplay.Replayed && rerollReplay.Draft.RerollsUsed == 1,
            "A reroll is applied once and a resent request replays it.");
        await Reject(() => daily.RerollAsync(account, new DailyDungeonRerollRequest(draftId.ToString(), 0, 0,
            Guid.NewGuid().ToString("D")), ct), "stale_draft_reroll");
        var offer = rerolled.Draft.CurrentOfferCardIds;
        DailyDungeonDraftResponse? picked = null;
        for (var index = 0; index < 33; index++)
        {
            picked = await daily.SelectAsync(account, new DailyDungeonSelectRequest(draftId.ToString(), offer[0], index), ct);
            offer = picked.Draft.CurrentOfferCardIds;
        }
        Require(picked!.Draft.Status == "ready" && picked.Draft.DeckId.HasValue && picked.Draft.PickCardIds.Count == 33,
            "Thirty-three picks complete today's Daily Dungeon deck.");
        var deckId = picked.Draft.DeckId!.Value;
        var lastReplay = await daily.SelectAsync(account,
            new DailyDungeonSelectRequest(draftId.ToString(), picked.Draft.PickCardIds[32], 32), ct);
        Require(lastReplay.Replayed && lastReplay.Draft.DeckId == deckId, "A resent final pick replays the completed deck.");
        Require(await Scalar(db, "select count(*) from deck_cards c join decks d on d.id=c.deck_id where d.id=@deck and d.deck_type='daily_dungeon' and d.source_run_id is null",
                ct, ("deck", deckId)) == 33
            && await Scalar(db, "select count(*) from draft_runs where account_id=@account", ct, ("account", account)) == 0,
            "The Daily Dungeon deck is stored apart from draft_runs.");
        await Reject(() => daily.SelectAsync(account, new DailyDungeonSelectRequest(draftId.ToString(), offer.FirstOrDefault() ?? "x", 33), ct),
            "stale_draft_pick_index");
        pass("one daily deck: opening offer, three rerolls with request replay, 33 picks, deck stored without a paid run");

        var request = new DailyDungeonStartRequest(Guid.NewGuid(), draftId.ToString(), deckId.ToString());
        var starts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => challenges.StartDailyAsync(account, request, ct)));
        var first = starts[0];
        Require(starts.All(s => s.AttemptId == first.AttemptId && s.RemainingAttempts == 2) && starts.Count(s => !s.Replayed) == 1
            && first.RewardKind == DailyDungeonSchedule.RewardKind(today),
            "Concurrent entries consume one daily attempt and fix today's reward kind.");
        var alias = await challenges.StartDailyAsync(account, request with { RequestId = Guid.NewGuid() }, ct);
        Require(alias.Replayed && alias.AttemptId == first.AttemptId, "A second click reuses the reserved daily attempt.");
        Require((await challenges.HasPendingAttemptAsync(account, ct))
            && (await challenges.GetStatusAsync(account, ct)).PendingAttempt == null,
            "A reserved Daily Dungeon blocks matchmaking but is not reported as a Bonus Dungeon reservation.");
        pass("parallel daily entries consume one attempt; the reservation blocks other battles and is not a Bonus Dungeon");

        var rewards = new[] { DailyDungeonSchedule.Gold, DailyDungeonSchedule.CardPack, DailyDungeonSchedule.Stardust };
        var attemptIds = new List<Guid> { first.AttemptId };
        for (var i = 0; i < rewards.Length; i++)
        {
            var attemptId = attemptIds[i];
            // Synthetic: exercise each reward kind regardless of today's weekday.
            await Sql(db, "update ai_challenge_attempts set daily_reward_kind=@kind where id=@id", ct,
                ("kind", rewards[i]), ("id", attemptId));
            var attempt = await challenges.FindAttemptAsync(account, attemptId, ct);
            await challenges.MarkBattleJoinedAsync(account, attemptId, attempt!.MatchId, ct);
            var before = await Wallet(db, account, ct);
            var cardsBefore = await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@account", ct, ("account", account));
            var win = Result(account, attempt, draftId, deckId, true);
            var applied = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => store.ApplyAsync(win, ct)));
            var after = await Wallet(db, account, ct);
            var cardsAfter = await Scalar(db, "select coalesce(sum(copy_count),0) from user_card_collection where account_id=@account", ct, ("account", account));
            var settled = await challenges.FindAttemptAsync(account, attemptId, ct);
            Require(applied.Count(x => x) == 1 && settled is { Status: "completed", Won: true }, "A daily win settles exactly once.");
            switch (rewards[i])
            {
                case DailyDungeonSchedule.Gold:
                    Require(after.Gold - before.Gold == 33 && after.Tickets == before.Tickets && after.Stardust == before.Stardust
                        && settled!.RewardGold == 33, "A gold dungeon win pays exactly 33 gold.");
                    break;
                case DailyDungeonSchedule.CardPack:
                    Require(after == before && cardsAfter == cardsBefore
                        && settled!.RewardCardIds == null
                        && settled.RewardPackId == Project333.PvpServer.Economy.EconomyRules.GeneralCardPackKind
                        && await Scalar(db, "select coalesce(quantity,0) from user_pack_inventory where account_id=@account and pack_id=@pack",
                            ct, ("account", account), ("pack", Project333.PvpServer.Economy.EconomyRules.GeneralCardPackKind)) == 1,
                        "A card dungeon win credits 1 unopened general_5 pack into user_pack_inventory without drawing yet (AG-20261213-02).");
                    break;
                case DailyDungeonSchedule.Stardust:
                    Require(after.Stardust - before.Stardust == 1 && after.Gold == before.Gold && settled!.RewardStardust == 1,
                        "A Stardust dungeon win pays exactly 1 Stardust.");
                    break;
            }
            Require(await Scalar(db, "select count(*) from account_transactions where source_table='ai_challenge_attempts' and source_id=@id",
                ct, ("id", attemptId)) == 1, "Each daily win writes one wallet/pack ledger row.");
            if (i + 1 < rewards.Length)
                attemptIds.Add((await challenges.StartDailyAsync(account,
                    new DailyDungeonStartRequest(Guid.NewGuid(), draftId.ToString(), deckId.ToString()), ct)).AttemptId);
        }
        await Reject(() => challenges.StartDailyAsync(account,
            new DailyDungeonStartRequest(Guid.NewGuid(), draftId.ToString(), deckId.ToString()), ct), "daily_dungeon_limit");
        Require(await Scalar(db, "select count(*) from battle_run_results where account_id=@account", ct, ("account", account)) == 0
            && await Scalar(db, "select count(*) from reward_grants where account_id=@account", ct, ("account", account)) == 0,
            "Daily wins never write run results or run rewards.");
        var ledger = await daily.GetStatusAsync(account, ct);
        Require(ledger.History.Select(row => row.Amount).SequenceEqual(new long[] { 33, 1, 1 }) &&
            ledger.History.All(row => row.Outcome == "win") && ledger.Week.SequenceEqual(
                new[] { "gold", "card_pack", "stardust", "gold", "card_pack", "stardust", "tickets" }),
            "History must contain only settled grants in admission order and the Monday-first schedule.");
        pass("daily wins pay gold 33 / a 5-card pack / Stardust 1 exactly once; three admissions exhaust the day");

        // Midnight: yesterday's deck and attempts no longer count; a reservation keeps its own day.
        await Sql(db, """
            update ai_challenge_attempts set challenge_day=challenge_day-1 where account_id=@account;
            update daily_dungeon_drafts set dungeon_day=dungeon_day-1 where account_id=@account;
            """, ct, ("account", account));
        var nextDay = await daily.GetStatusAsync(account, ct);
        Require(nextDay.Draft == null && nextDay.RemainingAttempts == 3 && nextDay.History.Count == 0, "After midnight the deck is reset and three attempts return.");
        await Reject(() => challenges.StartDailyAsync(account,
            new DailyDungeonStartRequest(Guid.NewGuid(), draftId.ToString(), deckId.ToString()), ct), "daily_dungeon_deck_invalid");
        var secondDraft = (await daily.StartDraftAsync(account, ct)).Draft;
        Require(secondDraft.DraftId != draftId && secondDraft.RerollsUsed == 0, "A new day builds a new deck with fresh rerolls.");
        // Two days back: yesterday already holds the first deck (one deck per account per day).
        await Sql(db, "update daily_dungeon_drafts set dungeon_day=dungeon_day-2 where id=@id", ct, ("id", secondDraft.DraftId));
        await Reject(() => daily.SelectAsync(account, new DailyDungeonSelectRequest(secondDraft.DraftId.ToString(),
            secondDraft.CurrentOfferCardIds[0], 0), ct), "daily_dungeon_day_changed");
        await Sql(db, "update daily_dungeon_drafts set dungeon_day=dungeon_day+2 where id=@id", ct, ("id", secondDraft.DraftId));
        offer = secondDraft.CurrentOfferCardIds;
        for (var index = 0; index < 33; index++)
        {
            picked = await daily.SelectAsync(account, new DailyDungeonSelectRequest(secondDraft.DraftId.ToString(), offer[0], index), ct);
            offer = picked.Draft.CurrentOfferCardIds;
        }
        var deck2 = picked!.Draft.DeckId!.Value;
        pass("midnight resets the daily deck and attempts; yesterday's deck cannot enter and an unfinished deck stops at midnight");

        var ticketStart = await challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            secondDraft.DraftId.ToString(), deck2.ToString()), ct);
        await Sql(db, "update ai_challenge_attempts set daily_reward_kind='tickets' where id=@id", ct, ("id", ticketStart.AttemptId));
        var ticketAttempt = await challenges.FindAttemptAsync(account, ticketStart.AttemptId, ct);
        await challenges.MarkBattleJoinedAsync(account, ticketStart.AttemptId, ticketAttempt!.MatchId, ct);
        // An attempt admitted before midnight settles with its own reward after the day changed.
        await Sql(db, "update ai_challenge_attempts set challenge_day=challenge_day-1 where id=@id", ct, ("id", ticketStart.AttemptId));
        var beforeTickets = await Wallet(db, account, ct);
        await store.ApplyAsync(Result(account, ticketAttempt, secondDraft.DraftId, deck2, true), ct);
        Require((await Wallet(db, account, ct)).Tickets - beforeTickets.Tickets == 1,
            "A ticket dungeon win pays 1 ticket (CC-20261213-02), even when the battle ends after midnight.");
        Require((await daily.GetStatusAsync(account, ct)).RemainingAttempts == 3,
            "An attempt admitted on the previous day is counted on that day, not today.");

        var loss = await challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            secondDraft.DraftId.ToString(), deck2.ToString()), ct);
        var lossAttempt = await challenges.FindAttemptAsync(account, loss.AttemptId, ct);
        await challenges.MarkBattleJoinedAsync(account, loss.AttemptId, lossAttempt!.MatchId, ct);
        var beforeLoss = await Wallet(db, account, ct);
        await store.ApplyAsync(Result(account, lossAttempt, secondDraft.DraftId, deck2, false), ct);
        Require(await Wallet(db, account, ct) == beforeLoss && (await daily.GetStatusAsync(account, ct)).RemainingAttempts == 2,
            "A daily loss pays nothing and uses the attempt.");
        var canceled = await challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            secondDraft.DraftId.ToString(), deck2.ToString()), ct);
        Require(canceled.RemainingAttempts == 1 && await challenges.CancelAsync(account, canceled.AttemptId, true, "server_cancel", ct)
            && (await daily.GetStatusAsync(account, ct)).RemainingAttempts == 2,
            "A server cancellation refunds the attempt to its own day.");
        var yesterdayPending = await challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            secondDraft.DraftId.ToString(), deck2.ToString()), ct);
        await Sql(db, "update ai_challenge_attempts set challenge_day=challenge_day-1 where id=@id", ct, ("id", yesterdayPending.AttemptId));
        Require(await challenges.CancelAsync(account, yesterdayPending.AttemptId, true, "server_cancel", ct)
            && (await daily.GetStatusAsync(account, ct)).RemainingAttempts == 2,
            "Refunding a previous-day attempt never adds an attempt to today.");
        var tie = await challenges.StartDailyAsync(account, new DailyDungeonStartRequest(Guid.NewGuid(),
            secondDraft.DraftId.ToString(), deck2.ToString()), ct);
        var opponent = await challenges.FindAttemptAsync(account, tie.AttemptId, ct);
        await challenges.MarkBattleJoinedAsync(account, tie.AttemptId, opponent!.MatchId, ct);
        await store.ApplyAsync(Result(account, opponent, secondDraft.DraftId, deck2, false) with
            { IsDraw = true, WinnerSeat = OnlineBattleSeatId.None }, ct);
        var history = (await daily.GetStatusAsync(account, ct)).History;
        Require(history.Select(x => x.Outcome).SequenceEqual(new[] { "loss", "draw" }) &&
            history.All(x => x.Amount == 0) && (await challenges.FindAttemptAsync(account, tie.AttemptId, ct))!.IsDraw,
            "Draws, losses and refunds must remain distinct.");
        pass("ticket 1 for a battle that ends after midnight; loss pays nothing; server-cancel refunds only the attempt's own day");
    }

    private sealed record WalletRow(long Gold, int Tickets, long Stardust);

    private static BattleResult Result(Guid account, AiChallengeAttemptDto attempt, Guid draftId, Guid deckId, bool won) =>
        new BattleResult(Guid.NewGuid(), attempt.MatchId, true, false,
            won ? OnlineBattleSeatId.PlayerA : OnlineBattleSeatId.ServerAI, "normal",
            new[] { new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA,
                account.ToString(), draftId.ToString(), deckId.ToString(), won) })
            { AiChallengeAttemptId = attempt.AttemptId };

    private static async Task<Guid> CreateAccount(NpgsqlConnection db, CancellationToken ct)
    {
        var account = Guid.NewGuid();
        await Sql(db, """
            insert into accounts(id,display_name,account_kind) values (@account,'daily-test','registered');
            insert into user_wallets(account_id) values (@account);
            """, ct, ("account", account));
        return account;
    }

    private static async Task<WalletRow> Wallet(NpgsqlConnection db, Guid account, CancellationToken ct)
    {
        await using var c = new NpgsqlCommand("select resource_gold,tickets,stardust from user_wallets where account_id=@account", db);
        c.Parameters.AddWithValue("account", account);
        await using var r = await c.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return new WalletRow(r.GetInt64(0), r.GetInt32(1), r.GetInt64(2));
    }

    private static async Task<long> Scalar(NpgsqlConnection db, string sql, CancellationToken ct, params (string Key, object Value)[] p)
    {
        await using var c = new NpgsqlCommand(sql, db);
        foreach (var v in p) c.Parameters.AddWithValue(v.Key, v.Value);
        return Convert.ToInt64(await c.ExecuteScalarAsync(ct));
    }

    private static async Task Sql(NpgsqlConnection db, string sql, CancellationToken ct, params (string Key, object Value)[] p)
    {
        await using var c = new NpgsqlCommand(sql, db);
        foreach (var v in p) c.Parameters.AddWithValue(v.Key, v.Value);
        await c.ExecuteNonQueryAsync(ct);
    }

    private static async Task Reject(Func<Task> action, string code)
    {
        try { await action(); }
        catch (RunServiceException ex) when (ex.Code == code) { return; }
        throw new Exception("Expected service rejection: " + code);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
