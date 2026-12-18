using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleResults;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Challenges;
using Project333.PvpServer.Messages;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Runs;
using Project333.Runtime.Application.Online;

static class AiChallengeChecks
{
    private sealed record Fixture(Guid Account, Guid Run, Guid Deck);

    public static async Task Run(NpgsqlConnection db, IConfiguration configuration, Action<string> pass, CancellationToken ct)
    {
        Require(db.Database == "after333_run_authority" && db.Host == "127.0.0.1" && db.Port == 15439,
            "AI challenge checks require the isolated authority database.");
        var service = new AiChallengeService(new DbConnectionFactory(configuration));
        var store = new BattleResultStore(new DbConnectionFactory(configuration));
        var owner = await Create(db, ct);
        var other = await Create(db, ct);
        await CheckRunEligibility(db, service, other, ct);
        Require((await service.GetStatusAsync(owner.Account, ct)) is { RunLimit: 1, RemainingAttempts: 1 } initial
            && initial.RunId == owner.Run && initial.PendingAttempt == null,
            "A complete active run must expose its own one-attempt Bonus Dungeon quota.");
        pass("Bonus Dungeon requires the current complete run deck; drafting, ended, archived and incomplete decks have no usable quota");

        var request = Request(owner);
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => service.StartAsync(owner.Account, request, ct)));
        var first = responses[0];
        Require(responses.All(x => x.AttemptId == first.AttemptId && x.RemainingAttempts == 0)
            && responses.Count(x => !x.Replayed) == 1, "Concurrent button requests must consume the run's single attempt once.");
        var secondClick = Request(owner);
        var alias = await service.StartAsync(owner.Account, secondClick, ct);
        Require(alias.AttemptId == first.AttemptId && alias.Replayed && alias.RemainingAttempts == 0,
            "A second click with a distinct request ID must reuse the pending attempt.");
        Require(await service.FindAttemptAsync(other.Account, first.AttemptId, ct) == null,
            "Another account must not read the challenge attempt.");
        await Reject(() => service.StartAsync(owner.Account, request with { DeckId = other.Deck.ToString() }, ct),
            "ai_challenge_request_conflict");
        await Reject(() => service.StartAsync(other.Account, request, ct), "ai_challenge_deck_invalid");
        Require((await service.GetStatusAsync(other.Account, ct)).RemainingAttempts == 1,
            "An invalid run/deck must not consume an attempt.");
        pass("parallel starts, distinct double-click keys and request replays use one durable admission; foreign decks fail without charging");

        await service.MarkBattleJoinedAsync(owner.Account, first.AttemptId, first.MatchId, ct);
        var win = Result(owner, first, won: true);
        var wrongRun = win with { ResultId = Guid.NewGuid(), Runs = new[]
            { new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA,
                owner.Account.ToString(), other.Run.ToString(), owner.Deck.ToString(), true) } };
        await Invalid(() => store.ApplyAsync(wrongRun, ct));
        Require(await Scalar(db, "select count(*) from battle_result_receipts where result_id=@id", ct, ("id", wrongRun.ResultId)) == 0,
            "A mismatched result receipt must roll back.");
        await Invalid(() => store.ApplyAsync(win with { ResultId = Guid.NewGuid(), AiChallengeAttemptId = null }, ct));
        // Failure after the run-win and attempt UPDATEs but before wallet/ledger commit rolls everything back.
        await Sql(db, """
            create function ai_challenge_test_fail_credit() returns trigger language plpgsql as $body$
            begin if new.source_table='ai_challenge_attempts' then raise exception 'synthetic challenge credit failure'; end if;
            return new; end; $body$;
            create trigger ai_challenge_test_fail_credit before insert on account_transactions
            for each row execute function ai_challenge_test_fail_credit();
            """, ct);
        try
        {
            var failed = false;
            try { await store.ApplyAsync(win, ct); } catch (PostgresException ex) when (ex.SqlState == "P0001") { failed = true; }
            Require(failed && await Gold(db, owner.Account, ct) == 0
                && (await service.FindAttemptAsync(owner.Account, first.AttemptId, ct))?.Status == "active"
                && await RunScore(db, owner, ct) == 0
                && await Scalar(db, "select count(*) from battle_result_receipts where result_id=@id", ct, ("id", win.ResultId)) == 0,
                "Run win, attempt completion, receipt, wallet and ledger must roll back together.");
        }
        finally
        {
            await Sql(db, "drop trigger ai_challenge_test_fail_credit on account_transactions; drop function ai_challenge_test_fail_credit();", ct);
        }
        var applied = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => store.ApplyAsync(win, ct)));
        var settled = await service.FindAttemptAsync(owner.Account, first.AttemptId, ct);
        Require(applied.Count(x => x) == 1 && await Gold(db, owner.Account, ct) == 10
            && settled is { Status: "completed", RewardGold: 10, Won: true, RunWinAwarded: true } && settled.ResultId == win.ResultId
            && await Scalar(db, "select count(*) from account_transactions where account_id=@account and source_table='ai_challenge_attempts'", ct,
                ("account", owner.Account)) == 1, "A victory must grant exactly ten gold once, including concurrent result replays.");
        Require(await RunScore(db, owner, ct) == 100
            && await Scalar(db, "select count(*) from draft_runs where id=@run and status='in_progress'", ct, ("run", owner.Run)) == 1,
            "A Bonus Dungeon victory must add exactly one win to its run once.");
        Require((await service.StartAsync(owner.Account, secondClick, ct)) is { Replayed: true, Status: "completed", RemainingAttempts: 0 },
            "The second click's persisted alias must still replay after completion, not charge a new attempt.");
        pass("result bindings and rollback are enforced; concurrent winning-result delivery pays 10 gold and one run win exactly once");

        await Reject(() => service.StartAsync(owner.Account, Request(owner), ct), "ai_challenge_run_limit");
        Require((await new AiChallengeService(new DbConnectionFactory(configuration)).GetStatusAsync(owner.Account, ct)).RemainingAttempts == 0,
            "A new service instance must read the persisted run quota.");
        foreach (var (draw, reason) in new[] { (true, "normal"), (false, "reconnect_timeout") })
        {
            var f = await Create(db, ct);
            var attempt = await service.StartAsync(f.Account, Request(f), ct);
            await service.MarkBattleJoinedAsync(f.Account, attempt.AttemptId, attempt.MatchId, ct);
            await store.ApplyAsync(Result(f, attempt, false, draw, reason), ct);
            await Reject(() => service.StartAsync(f.Account, Request(f), ct), "ai_challenge_run_limit");
            Require(await Gold(db, f.Account, ct) == 0 && await RunScore(db, f, ct) == 0
                && (await service.FindAttemptAsync(f.Account, attempt.AttemptId, ct)) is { Status: "completed", RunWinAwarded: false }
                && await Scalar(db, "select count(*) from battle_run_results where account_id=@account", ct, ("account", f.Account)) == 0
                && await Scalar(db, "select count(*) from reward_grants where account_id=@account", ct, ("account", f.Account)) == 0,
                "A draw or reconnect-timeout loss consumes the attempt, grants nothing and never adds a run loss.");
        }
        Require(await Scalar(db, "select count(*) from battle_run_results where account_id=@account", ct, ("account", owner.Account)) == 0
            && await Scalar(db, "select count(*) from reward_grants where account_id=@account", ct, ("account", owner.Account)) == 0,
            "A Bonus Dungeon win changes only the run wins, not run receipts or run rewards.");
        pass("one admission exhausts the run quota; draw/timeout loss pay zero and add no run loss");

        var nearComplete = await Create(db, ct);
        await Sql(db, "update draft_runs set wins=32,losses=2,status='in_progress' where id=@run", ct, ("run", nearComplete.Run));
        var finalAttempt = await service.StartAsync(nearComplete.Account, Request(nearComplete), ct);
        await service.MarkBattleJoinedAsync(nearComplete.Account, finalAttempt.AttemptId, finalAttempt.MatchId, ct);
        await store.ApplyAsync(Result(nearComplete, finalAttempt, true), ct);
        Require(await RunScore(db, nearComplete, ct) == 3302
            && await Scalar(db, "select count(*) from draft_runs where id=@run and status='completed' and ended_reason='wins_33' and completed_at is not null",
                ct, ("run", nearComplete.Run)) == 1,
            "A 33rd win from the Bonus Dungeon completes the run like a normal battle win.");
        var endedRun = await Create(db, ct);
        var endedAttempt = await service.StartAsync(endedRun.Account, Request(endedRun), ct);
        await service.MarkBattleJoinedAsync(endedRun.Account, endedAttempt.AttemptId, endedAttempt.MatchId, ct);
        await Sql(db, "update draft_runs set status='abandoned',ended_reason='abandoned' where id=@run", ct, ("run", endedRun.Run));
        await store.ApplyAsync(Result(endedRun, endedAttempt, true), ct);
        Require(await Gold(db, endedRun.Account, ct) == 10 && await RunScore(db, endedRun, ct) == 0
            && (await service.FindAttemptAsync(endedRun.Account, endedAttempt.AttemptId, ct)) is { Status: "completed", Won: true, RunWinAwarded: false },
            "A win settled after its run ended grants only the gold.");
        pass("a 33rd Bonus Dungeon win completes the run; a win after the run ended grants only gold");

        // Move only synthetic audit dates: crossing a day boundary cannot reset this run's quota.
        await Sql(db, "update ai_challenge_attempts set challenge_day=challenge_day-1, created_at=created_at-interval '1 day' where account_id=@account", ct,
            ("account", owner.Account));
        Require((await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 0,
            "An earlier-day attempt from the same run must still count after midnight.");
        await Reject(() => service.StartAsync(owner.Account, Request(owner), ct), "ai_challenge_run_limit");
        var oldReplay = await service.StartAsync(owner.Account, request, ct);
        Require(oldReplay.Replayed && oldReplay.AttemptId == first.AttemptId && oldReplay.RemainingAttempts == 0,
            "A previous-day request replay must return the original attempt and exhausted original run quota.");
        // Runs from the three-attempt era can already exceed one; retain those rows and clamp usable capacity to zero.
        await Sql(db, """
            insert into ai_challenge_attempts(id,account_id,request_id,run_id,deck_id,match_id,challenge_day,status,ended_reason,completed_at)
                values(@id,@account,@request,@run,@deck,@match,current_date-2,'canceled','join_failed',clock_timestamp());
            """, ct, ("id", Guid.NewGuid()), ("account", owner.Account), ("request", Guid.NewGuid()),
            ("run", owner.Run), ("deck", owner.Deck), ("match", "challenge-legacy-" + Guid.NewGuid().ToString("N")));
        Require((await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 0
            && await Scalar(db, "select count(*) from ai_challenge_attempts where account_id=@account and run_id=@run and refunded_at is null", ct,
                ("account", owner.Account), ("run", owner.Run)) == 2,
            "Legacy usage over one must remain intact and expose zero remaining attempts.");
        pass("midnight and service recreation do not restore the attempt; legacy run usage over one is retained and clamped to zero");

        var previousRun = owner;
        owner = await StartPaidRun(db, configuration, service, owner, ct);
        Require((await service.GetStatusAsync(owner.Account, ct)) is { RunLimit: 1, RemainingAttempts: 1 } nextRun
            && nextRun.RunId == owner.Run && owner.Run != previousRun.Run,
            "A new paid run on the same day must have its own attempt.");
        oldReplay = await service.StartAsync(owner.Account, secondClick, ct);
        Require(oldReplay.Replayed && oldReplay.RunId == previousRun.Run && oldReplay.RemainingAttempts == 0
            && (await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 1,
            "Replaying an earlier run request must not borrow or consume the new run quota.");
        await Reject(() => service.StartAsync(owner.Account, Request(previousRun), ct), "ai_challenge_deck_invalid");
        pass("a three-ticket run and 33 authoritative draft picks create a fresh quota; completed-run replays remain bound to their original run");

        var canceled = await service.StartAsync(owner.Account, Request(owner), ct);
        await service.MarkBattleJoinedAsync(owner.Account, canceled.AttemptId, canceled.MatchId, ct);
        Require(await service.CancelAsync(owner.Account, canceled.AttemptId, true, "server_cancel", ct)
            && !await service.CancelAsync(owner.Account, canceled.AttemptId, true, "server_cancel", ct)
            && (await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 1,
            "A server cancellation refunds exactly its original run attempt once.");
        var stale = Result(owner, canceled, true);
        Require(!await store.ApplyAsync(stale, ct)
            && await Scalar(db, "select count(*) from battle_result_receipts where result_id=@id", ct, ("id", stale.ResultId)) == 0
            && await Gold(db, owner.Account, ct) == 10 && await RunScore(db, owner, ct) == 0,
            "Canceled attempts reject stale rewards and run wins and roll back their receipt.");
        await Invalid(() => service.CancelAsync(owner.Account, canceled.AttemptId, true, "join_failed", ct));
        var earlierDayPending = await service.StartAsync(owner.Account, Request(owner), ct);
        await Sql(db, "update ai_challenge_attempts set challenge_day=challenge_day-1 where id=@id", ct, ("id", earlierDayPending.AttemptId));
        Require(await service.CancelAsync(owner.Account, earlierDayPending.AttemptId, true, "server_cancel", ct)
            && (await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 1,
            "Refunding an earlier-day attempt restores only its original run and never exceeds one attempt.");
        var pendingResult = await service.StartAsync(owner.Account, Request(owner), ct);
        await service.MarkBattleJoinedAsync(owner.Account, pendingResult.AttemptId, pendingResult.MatchId, ct);
        await service.CancelStaleOnStartupAsync(true, ct, new[] { pendingResult.AttemptId });
        Require((await service.FindAttemptAsync(owner.Account, pendingResult.AttemptId, ct))?.Status == "active"
            && (await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 0,
            "A durable result awaiting replay must not be canceled/refunded at startup.");
        Require(await service.CancelStaleOnStartupAsync(true, ct) == 1
            && (await service.GetStatusAsync(owner.Account, ct)).RemainingAttempts == 1,
            "A truly unfinished server-startup battle is canceled and refunds its original run.");
        pass("server interruption refunds once in the original run; stale results cannot revive it and unreplayed final results remain protected");

        // An old run can be canceled after a new run is visible; its refund must not add new-run capacity.
        var originalOtherRun = other;
        var originalOtherRequest = Request(other);
        var originalOtherAttempt = await service.StartAsync(other.Account, originalOtherRequest, ct);
        await Sql(db, "update draft_runs set status='completed',reward_claimed_at=clock_timestamp() where id=@run", ct,
            ("run", other.Run));
        other = await CreateReadyRun(db, other.Account, ct);
        Require((await service.GetStatusAsync(other.Account, ct)).RemainingAttempts == 1,
            "A previous-run pending attempt cannot reduce the current run's independent quota.");
        Require(await service.CancelAsync(other.Account, originalOtherAttempt.AttemptId, true, "server_cancel", ct)
            && (await service.GetStatusAsync(other.Account, ct)).RemainingAttempts == 1,
            "Refunding a previous-run attempt cannot create a second current-run attempt.");
        var originalOtherReplay = await service.StartAsync(other.Account, originalOtherRequest, ct);
        Require(originalOtherReplay is { Replayed: true, Status: "canceled", RemainingAttempts: 1 }
            && originalOtherReplay.RunId == originalOtherRun.Run,
            "The canceled old request must retain its old run binding and that run's restored quota.");
        var joinFailed = await service.StartAsync(other.Account, Request(other), ct);
        Require(await service.CancelAsync(other.Account, joinFailed.AttemptId, false, "join_failed", ct)
            && (await service.GetStatusAsync(other.Account, ct)).RemainingAttempts == 0,
            "A join failure without a server refund still consumes the attempt in its original run.");
        pass("previous-run cancellation cannot increase the new run quota; canceled request replay and non-refunded join failures retain their original binding");

    }

    private static AiChallengeStartRequest Request(Fixture f) => new(Guid.NewGuid(), f.Run.ToString(), f.Deck.ToString());

    private static BattleResult Result(Fixture f, AiChallengeStartResponse attempt, bool won, bool draw = false, string reason = "normal") =>
        new BattleResult(Guid.NewGuid(), attempt.MatchId, true, draw,
            draw ? OnlineBattleSeatId.None : won ? OnlineBattleSeatId.PlayerA : OnlineBattleSeatId.ServerAI, reason,
            new[] { new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA,
                f.Account.ToString(), f.Run.ToString(), f.Deck.ToString(), won) })
            { AiChallengeAttemptId = attempt.AttemptId };

    private static async Task CheckRunEligibility(NpgsqlConnection db, AiChallengeService service, Fixture f, CancellationToken ct)
    {
        foreach (var status in new[] { "drafting", "completed", "abandoned" })
        {
            await Sql(db, "update draft_runs set status=@status where id=@run", ct, ("status", status), ("run", f.Run));
            var unavailable = await service.GetStatusAsync(f.Account, ct);
            Require(unavailable.RunLimit == 1 && unavailable.RunId == null && unavailable.RemainingAttempts == 0,
                $"A {status} run must not expose a Bonus Dungeon quota.");
            await Reject(() => service.StartAsync(f.Account, Request(f), ct), "ai_challenge_deck_invalid");
        }
        await Sql(db, "update draft_runs set status='ready' where id=@run; update decks set is_archived=true where id=@deck;", ct,
            ("run", f.Run), ("deck", f.Deck));
        Require((await service.GetStatusAsync(f.Account, ct)).RunId == null,
            "An archived deck cannot expose a current run quota.");
        await Reject(() => service.StartAsync(f.Account, Request(f), ct), "ai_challenge_deck_invalid");
        await Sql(db, "update decks set is_archived=false where id=@deck; delete from deck_cards where deck_id=@deck and slot_index=32;", ct,
            ("deck", f.Deck));
        Require((await service.GetStatusAsync(f.Account, ct)).RemainingAttempts == 0,
            "An incomplete run deck has no usable quota.");
        await Reject(() => service.StartAsync(f.Account, Request(f), ct), "ai_challenge_deck_invalid");
        await Sql(db, """
            insert into deck_cards(deck_id,slot_index,card_id) values(@deck,32,'fixture-card');
            update draft_runs set status='in_progress' where id=@run;
            insert into draft_runs(account_id,status,mode,started_at) values(@account,'abandoned','pve',clock_timestamp()+interval '1 day');
            """, ct, ("deck", f.Deck), ("run", f.Run), ("account", f.Account));
        Require((await service.GetStatusAsync(f.Account, ct)) is { RemainingAttempts: 1 } usable && usable.RunId == f.Run,
            "An in-progress complete run remains usable even behind newer abandoned history.");
    }

    private static async Task<Fixture> StartPaidRun(NpgsqlConnection db, IConfiguration configuration,
        AiChallengeService challenge, Fixture previous, CancellationToken ct)
    {
        // Lifecycle and ticket top-ups affect only this runner's synthetic fixture account.
        await Sql(db, """
            update draft_runs set status='completed',reward_claimed_at=clock_timestamp() where id=@run;
            update user_wallets set tickets=3 where account_id=@account;
            """, ct, ("run", previous.Run), ("account", previous.Account));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [DbConnectionFactory.ConnectionStringKey] = configuration[DbConnectionFactory.ConnectionStringKey],
            ["PROJECT333_DRAFT_RUN_TICKET_COST"] = "3",
        }).Build();
        var runs = new RunStartService(new DbConnectionFactory(config), config);
        var account = new AuthenticatedAccount(new AuthAccountDto(previous.Account, "challenge-test", "registered"),
            new WalletDto(await Gold(db, previous.Account, ct), 3), new CollectionSummaryDto(0, Array.Empty<OwnedCardDto>()));
        var started = await runs.StartDraftRunAsync(account, new StartRunRequest("pve"), ct);
        Require(started.ActiveRun.TicketCostPaid == 3 && started.Wallet.Tickets == 0
            && await Scalar(db, "select count(*) from account_transactions where account_id=@account and source_id=@run and transaction_type='ticket_spend' and ticket_delta=-3", ct,
                ("account", previous.Account), ("run", started.ActiveRun.Id)) == 1,
            "The new run must atomically spend three tickets once.");
        Require((await challenge.GetStatusAsync(previous.Account, ct)) is { RunId: null, RemainingAttempts: 0 },
            "A paid run must finish its draft before Bonus Dungeon is available.");
        var offer = started.CurrentOfferCardIds;
        SelectDraftCardResponse? selected = null;
        for (var index = 0; index < 33; index++)
        {
            selected = await runs.SelectAuthoritativeDraftCardAsync(account,
                new SelectDraftCardRequest(started.ActiveRun.Id.ToString(), offer[0], index), ct);
            offer = selected.CurrentOfferCardIds;
        }
        Require(selected is { IsComplete: true, Deck.CardCount: 33 }, "Thirty-three authoritative picks must complete the new run deck.");
        return new Fixture(previous.Account, selected!.ActiveRun.Id, selected.Deck!.Id);
    }

    private static async Task<Fixture> Create(NpgsqlConnection db, CancellationToken ct)
    {
        var account = Guid.NewGuid();
        await Sql(db, """
            insert into accounts(id,display_name,account_kind) values (@account,'challenge-test','registered');
            insert into user_wallets(account_id) values (@account);
            """, ct, ("account", account));
        return await CreateReadyRun(db, account, ct);
    }

    private static async Task<Fixture> CreateReadyRun(NpgsqlConnection db, Guid account, CancellationToken ct)
    {
        var f = new Fixture(account, Guid.NewGuid(), Guid.NewGuid());
        await Sql(db, """
            insert into draft_runs(id,account_id,status,mode,ticket_cost_paid) values (@run,@account,'ready','pve',3);
            insert into decks(id,account_id,name,deck_type,source_run_id,card_definition_version)
                values (@deck,@account,'challenge-test','draft_run',@run,'test');
            insert into deck_cards(deck_id,slot_index,card_id) select @deck,i,'fixture-card' from generate_series(0,32) i;
            update draft_runs set completed_deck_id=@deck where id=@run;
            """, ct, ("account", f.Account), ("run", f.Run), ("deck", f.Deck));
        return f;
    }

    private static Task<long> Gold(NpgsqlConnection db, Guid account, CancellationToken ct) =>
        Scalar(db, "select resource_gold from user_wallets where account_id=@account", ct, ("account", account));

    private static Task<long> RunScore(NpgsqlConnection db, Fixture f, CancellationToken ct) =>
        Scalar(db, "select wins*100+losses from draft_runs where id=@run", ct, ("run", f.Run));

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

    private static async Task Invalid(Func<Task> action)
    {
        try { await action(); }
        catch (InvalidOperationException) { return; }
        throw new Exception("Expected an invalid result or cancellation rejection.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
