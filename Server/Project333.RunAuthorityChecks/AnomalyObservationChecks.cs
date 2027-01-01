using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.BattleResults;
using Project333.PvpServer.BattleSessions;
using Project333.PvpServer.Cards;
using Project333.PvpServer.Messages;
using Project333.PvpServer.Observability;
using Project333.PvpServer.Persistence.Db;
using Project333.PvpServer.Shop;
using Project333.Runtime.Application.Online;

internal static class AnomalyObservationChecks
{
    public static async Task Run(CancellationToken ct = default)
    {
        await CheckDisabledModeDoesNothing(ct);
        await CheckBattleCommandRejectionClassificationAndWindowBoundary(ct);
        await CheckEconomyNormalReplayCancelMismatchAndInvariant(ct);
        await CheckAutomationSustainedCadenceVsHumanAndBurst(ct);
        await CheckPvpCollusionExclusionSmallPoolAndTimeBoundary(ct);
        await CheckRewardedAdClassification(ct);
        await CheckConcurrencyFailureEvictionRateLimitFileSeparationAndPii(ct);
        Console.WriteLine("PASS: Stage 3 anomaly observation synthetic suite (all 7 groups)");
    }

    /// <summary>
    /// Verifies against the fresh isolated PostgreSQL database that identical shop/pack/upgrade
    /// and battle-result inputs produce byte-for-byte identical balances, grant counts, and win/loss
    /// outcomes with observation ON vs OFF (including when the observation log sink throws).
    /// </summary>
    public static async Task RunDbInvarianceAsync(
        NpgsqlConnection db,
        IConfiguration configuration,
        CancellationToken ct)
    {
        var dbFactory = new DbConnectionFactory(configuration);
        var accountOff = await CreateSeededAccountAsync(db, "inv_off", ct);
        var accountOn = await CreateSeededAccountAsync(db, "inv_on", ct);
        var accountFailSink = await CreateSeededAccountAsync(db, "inv_fail", ct);

        var sinkOn = new InMemoryAnomalySink();
        var observerOff = new AnomalyObservationService(BuildSettings(enabled: false), new InMemoryAnomalySink());
        var observerOn = new AnomalyObservationService(BuildSettings(enabled: true), sinkOn);
        var observerFailing = new AnomalyObservationService(BuildSettings(enabled: true), new FailingAnomalySink());

        var resOff = await RunIdenticalEconomyAndBattleSequenceAsync(db, dbFactory, accountOff, observerOff, ct);
        var resOn = await RunIdenticalEconomyAndBattleSequenceAsync(db, dbFactory, accountOn, observerOn, ct);
        var resFail = await RunIdenticalEconomyAndBattleSequenceAsync(db, dbFactory, accountFailSink, observerFailing, ct);

        Require(resOff == resOn, $"Observation ON altered authoritative state: off={resOff} on={resOn}");
        Require(resOff == resFail, $"Failing anomaly sink altered authoritative state: off={resOff} fail={resFail}");

        await observerOn.FlushAsync(ct);
        await observerFailing.FlushAsync(ct);
        Require(sinkOn.Events.Count > 0, "Expected observation events when enabled.");
        Require(observerFailing.GetDiagnostics().WriteFailures > 0, "Expected recorded sink write failures.");
        Require(observerOff.GetDiagnostics().WrittenEvents == 0, "Disabled observer must write zero events.");
        Console.WriteLine("PASS: Stage 3 DB invariance (identical balances, pack/upgrade grants, and win/loss with observation ON/OFF/failing sink)");
    }

    private static async Task CheckDisabledModeDoesNothing(CancellationToken ct)
    {
        var sink = new InMemoryAnomalySink();
        var svc = new AnomalyObservationService(BuildSettings(enabled: false), sink);
        var a = Guid.NewGuid();
        svc.RecordBattleCommandRejection(a.ToString("D"), BattleCommandRejectionCategory.RuleViolation, "rule_fail");
        svc.RecordEconomyOutcome(a, EconomyOperationKind.TicketPurchase, EconomyObservationOutcome.PriceOrStateMismatch, "price_changed");
        svc.RecordRewardedAdCallback(a, "invalid_callback_signature", false);
        await svc.FlushAsync(ct);
        var diag = svc.GetDiagnostics();
        Require(!diag.Enabled && diag.EnqueuedEvents == 0 && diag.WrittenEvents == 0 && sink.Events.IsEmpty);
    }

    private static async Task CheckBattleCommandRejectionClassificationAndWindowBoundary(CancellationToken ct)
    {
        var time = new SyntheticTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var sink = new InMemoryAnomalySink();
        var settings = BuildSettings(enabled: true, windowSeconds: 60, battleRejectThreshold: 3);
        var svc = new AnomalyObservationService(settings, sink, time);

        // Verify classifier distinguishes stale turn, reconnect, duplicate, session replacement, protocol, and rule.
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("command_rejected", "이전 턴의 명령은 실행할 수 없습니다.", false, false, false)
            == BattleCommandRejectionCategory.StaleTurn);
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("command_rejected", "any", false, true, false)
            == BattleCommandRejectionCategory.DuplicateSequence);
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("command_rejected", "any", false, false, true)
            == BattleCommandRejectionCategory.ReconnectWindow);
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("session_replaced", "replaced", true, false, false)
            == BattleCommandRejectionCategory.SessionReplaced);
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("actor_mismatch", "bad actor", false, false, false)
            == BattleCommandRejectionCategory.ProtocolOrIdentity);
        Require(AnomalyObservationService.ClassifyBattleCommandRejection("command_rejected", "Insufficient resources", false, false, false)
            == BattleCommandRejectionCategory.RuleViolation);

        var acc = Guid.NewGuid().ToString("D");
        // Transient rejections (stale turn / reconnect / duplicate / session replaced) must NOT trigger burst.
        for (var i = 0; i < 5; i++)
        {
            svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.StaleTurn, "command_rejected", "Attack");
            svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.ReconnectWindow, "command_rejected", "Attack");
            svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.DuplicateSequence, "command_rejected", "Attack");
            svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.SessionReplaced, "session_replaced", "Attack");
        }
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "battle_command_reject_burst_observed"),
            "Benign/transient rejections must never trigger a rejection burst.");
        Require(sink.Events.Any(e => e.EventName == "battle_command_reject_summary" &&
            e.Counts != null && e.Counts["stale_turn"] == 5 && e.Counts["reconnect_window"] == 5 &&
            e.Counts["duplicate_sequence"] == 5 && e.Counts["session_replaced"] == 5));

        // Non-benign rule violations hitting threshold (3) emit burst ONCE per window.
        sink.Clear();
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.RuleViolation, "command_rejected", "Attack");
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.RuleViolation, "command_rejected", "Attack");
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.ProtocolOrIdentity, "actor_mismatch", "Attack");
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.RuleViolation, "command_rejected", "Attack");
        await svc.FlushAsync(ct);
        Require(sink.Events.Count(e => e.EventName == "battle_command_reject_burst_observed") == 1,
            "Burst should emit once per window.");

        // Advance past window boundary -> fresh window resets counts and allows a new burst cleanly.
        sink.Clear();
        time.Advance(TimeSpan.FromSeconds(61));
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.RuleViolation, "command_rejected", "Attack");
        svc.RecordBattleCommandRejection(acc, BattleCommandRejectionCategory.RuleViolation, "command_rejected", "Attack");
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "battle_command_reject_burst_observed"),
            "Counts must reset across time window boundary.");
    }

    private static async Task CheckEconomyNormalReplayCancelMismatchAndInvariant(CancellationToken ct)
    {
        var time = new SyntheticTimeProvider(new DateTimeOffset(2026, 12, 31, 11, 0, 0, TimeSpan.Zero));
        var sink = new InMemoryAnomalySink();
        var svc = new AnomalyObservationService(BuildSettings(enabled: true), sink, time);
        var acc = Guid.NewGuid();

        // Normal purchases, gifts, dungeon/run rewards, and idempotent replays must NEVER fire mismatch/invariant alerts.
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.TicketPurchase, EconomyObservationOutcome.NormalApplied, "purchased", goldDelta: -9, ticketDelta: 3);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.TicketPurchase, EconomyObservationOutcome.IdempotentReplay, "replayed_receipt");
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardPackPurchase, EconomyObservationOutcome.NormalApplied, "purchased", goldDelta: -33, packDelta: 1);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardPackOpen, EconomyObservationOutcome.NormalApplied, "opened", goldDelta: 5, packDelta: -1, cardCopyDelta: 5);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardUpgrade, EconomyObservationOutcome.NormalApplied, "upgraded", goldDelta: -10, stardustDelta: -1, cardCopyDelta: -3);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.GiftClaim, EconomyObservationOutcome.NormalApplied, "claimed", goldDelta: 333, ticketDelta: 3, stardustDelta: 3);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.GiftClaim, EconomyObservationOutcome.IdempotentReplay, "already_claimed");
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.RunRewardClaim, EconomyObservationOutcome.NormalApplied, "claimed", goldDelta: 30, stardustDelta: 1, packDelta: 2);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.BonusDungeonReward, EconomyObservationOutcome.NormalApplied, "dungeon_win_reward", goldDelta: 10);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.DailyDungeonReward, EconomyObservationOutcome.NormalApplied, "dungeon_win_reward", packDelta: 1);
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardPackPurchase, EconomyObservationOutcome.Cancelled, "operation_cancelled");
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardPackPurchase, EconomyObservationOutcome.ExpectedRejection, "insufficient_resource_gold");
        await svc.FlushAsync(ct);

        Require(sink.Events.All(e => e.EventName == "economy_summary"),
            "Normal grants, replays, cancellations, and expected rejections must not emit anomaly events.");

        // Mismatch / conflict emits economy_mismatch_observed; impossible delta emits economy_invariant_anomaly_observed.
        sink.Clear();
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.CardPackPurchase, EconomyObservationOutcome.PriceOrStateMismatch, "price_changed");
        svc.RecordEconomyOutcome(acc, EconomyOperationKind.TicketPurchase, EconomyObservationOutcome.NormalApplied, "purchased", goldDelta: +10, ticketDelta: 1);
        await svc.FlushAsync(ct);
        Require(sink.Events.Any(e => e.EventName == "economy_mismatch_observed"));
        Require(sink.Events.Any(e => e.EventName == "economy_invariant_anomaly_observed"));
    }

    private static async Task CheckAutomationSustainedCadenceVsHumanAndBurst(CancellationToken ct)
    {
        var time = new SyntheticTimeProvider(new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));
        var sink = new InMemoryAnomalySink();
        var settings = BuildSettings(enabled: true, automationMinSamples: 10, automationMinSpanSeconds: 60, automationMaxCv: 0.15);
        var svc = new AnomalyObservationService(settings, sink, time);

        // 1) Short rapid burst (15 actions in 3 seconds): insufficient span -> must NOT emit.
        var burstAcc = Guid.NewGuid().ToString("D");
        for (var i = 0; i < 15; i++)
        {
            svc.RecordRepeatedAction(burstAcc, "battle_command");
            time.Advance(TimeSpan.FromMilliseconds(200));
        }
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "automation_cadence_observed"),
            "Brief fast inputs must not emit automation suspicion.");

        // 2) Long human-like session (15 actions over 100s with natural variance): high CV -> must NOT emit.
        var humanAcc = Guid.NewGuid().ToString("D");
        var humanIntervalsSec = new[] { 1.2, 9.5, 2.1, 14.0, 3.0, 0.8, 11.2, 4.5, 16.0, 2.0, 8.4, 1.5, 12.0, 5.2 };
        foreach (var sec in humanIntervalsSec)
        {
            svc.RecordRepeatedAction(humanAcc, "battle_command");
            time.Advance(TimeSpan.FromSeconds(sec));
        }
        svc.RecordRepeatedAction(humanAcc, "battle_command");
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "automation_cadence_observed"),
            "Long play duration with human timing variance must not emit automation suspicion.");

        // 3) Sustained mechanical repetition (12 actions over 66s at fixed 6.0s intervals): MUST emit once.
        var botAcc = Guid.NewGuid().ToString("D");
        for (var i = 0; i < 12; i++)
        {
            svc.RecordRepeatedAction(botAcc, "battle_command");
            time.Advance(TimeSpan.FromSeconds(6.0));
        }
        await svc.FlushAsync(ct);
        Require(sink.Events.Count(e => e.EventName == "automation_cadence_observed") == 1,
            "Sustained low-CV cadence must emit exactly one observation event.");
    }

    private static async Task CheckPvpCollusionExclusionSmallPoolAndTimeBoundary(CancellationToken ct)
    {
        var time = new SyntheticTimeProvider(new DateTimeOffset(2026, 12, 31, 13, 0, 0, TimeSpan.Zero));
        var sink = new InMemoryAnomalySink();
        var settings = BuildSettings(
            enabled: true,
            collusionWindowHours: 24,
            collusionMinPairMatches: 4,
            collusionMinWinRatio: 0.85,
            collusionSmallPoolAccounts: 6);
        var svc = new AnomalyObservationService(settings, sink, time);

        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        // Excluded battles: practice, AI fallback, Bonus/Daily challenge, canceled/unapplied, disconnect timeout.
        for (var i = 0; i < 5; i++)
        {
            svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: true, isPractice: true);
            svc.RecordBattleOutcome(MakeAiResult(a, challengeAttemptId: null), appliedToDatabase: true);
            svc.RecordBattleOutcome(MakeAiResult(a, challengeAttemptId: Guid.NewGuid()), appliedToDatabase: true);
            svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: false);
            svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true, endedReason: "reconnect_timeout"), appliedToDatabase: true);
        }
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "pvp_pair_skew_observed"),
            "Practice, AI, dungeon, canceled, and disconnect-timeout battles must never trigger collusion observation.");
        Require(sink.Events.Any(e => e.EventName == "battle_excluded_summary" &&
            e.Counts != null && e.Counts["practice"] == 5 && e.Counts["ai_fallback"] == 5 &&
            e.Counts["ai_challenge"] == 5 && e.Counts["canceled_or_replayed"] == 5 && e.Counts["reconnect_timeout"] == 5));

        // Small friend-test pool (2 distinct accounts, 4 human PvP wins 4-0) -> emits with small_pool_context = true!
        sink.Clear();
        for (var i = 0; i < 4; i++)
        {
            svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: true);
            time.Advance(TimeSpan.FromMinutes(3));
        }
        await svc.FlushAsync(ct);
        var smallPoolEvent = sink.Events.Single(e => e.EventName == "pvp_pair_skew_observed");
        Require(smallPoolEvent.Metrics != null &&
                Equals(smallPoolEvent.Metrics["small_pool_context"], true) &&
                Convert.ToInt32(smallPoolEvent.Metrics["active_human_pvp_accounts"]) == 2,
            "Small friend-group test pool must be explicitly marked small_pool_context=true.");

        // Advance past 24h collusion window -> prior 4 matches expire!
        sink.Clear();
        time.Advance(TimeSpan.FromHours(25));
        // Populate larger pool (> 6 distinct human accounts).
        for (var p = 0; p < 5; p++)
        {
            svc.RecordBattleOutcome(MakeHumanResult(Guid.NewGuid(), Guid.NewGuid(), aWon: true), appliedToDatabase: true);
        }
        // Only 1 fresh match between A and B -> must NOT emit (old matches expired).
        svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: true);
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "pvp_pair_skew_observed"),
            "Matches outside the 24h window must expire cleanly.");

        // Add 3 more fresh wins (total 4-0 in fresh window with >= 12 active human players) -> small_pool_context = false!
        for (var i = 0; i < 3; i++)
        {
            svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: true);
        }
        await svc.FlushAsync(ct);
        var largePoolEvent = sink.Events.Single(e => e.EventName == "pvp_pair_skew_observed");
        Require(largePoolEvent.Metrics != null &&
                Equals(largePoolEvent.Metrics["small_pool_context"], false) &&
                Convert.ToInt32(largePoolEvent.Metrics["active_human_pvp_accounts"]) >= 12);
    }

    private static async Task CheckRewardedAdClassification(CancellationToken ct)
    {
        var sink = new InMemoryAnomalySink();
        var svc = new AnomalyObservationService(BuildSettings(enabled: true), sink);
        var acc = Guid.NewGuid();

        svc.RecordRewardedAdAttempt(acc, "pending", null);
        svc.RecordRewardedAdCallback(acc, "granted", rewardGranted: true);
        svc.RecordRewardedAdCallback(acc, "already_granted", rewardGranted: false);
        svc.RecordRewardedAdCallback(acc, "duplicate_event", rewardGranted: false);
        svc.RecordRewardedAdCallback(acc, "daily_limit_reached", rewardGranted: false);
        await svc.FlushAsync(ct);
        Require(sink.Events.All(e => e.EventName != "rewarded_ad_rejection_observed"),
            "Granted, duplicate/retry, and daily limit outcomes must not emit rejection alerts.");
        var summary = sink.Events.Single(e => e.EventName == "rewarded_ad_summary");
        Require(summary.Counts != null && summary.Counts["granted"] == 1 &&
                summary.Counts["duplicate_or_retry"] == 2 && summary.Counts["daily_limit_or_cooldown"] == 1);

        sink.Clear();
        for (int i = 0; i < 50; i++)
            svc.RecordRewardedAdCallback(null, "invalid_callback_signature", rewardGranted: false);
        svc.RecordRewardedAdCallback(acc, "placement_mismatch", rewardGranted: false);
        await svc.FlushAsync(ct);
        Require(sink.Events.Count(e => e.EventName == "rewarded_ad_rejection_observed") == 2);
    }

    private static async Task CheckConcurrencyFailureEvictionRateLimitFileSeparationAndPii(CancellationToken ct)
    {
        // 1) Concurrency + max tracked cap eviction + output rate limit
        var time = new SyntheticTimeProvider(new DateTimeOffset(2026, 12, 31, 14, 0, 0, TimeSpan.Zero));
        var sink = new InMemoryAnomalySink();
        var cappedSettings = BuildSettings(enabled: true, maxTrackedAccounts: 16, maxTrackedPairs: 16, maxEventsPerMinute: 5);
        var svc = new AnomalyObservationService(cappedSettings, sink, time);

        var tasks = Enumerable.Range(0, 16).Select(worker => Task.Run(() =>
        {
            for (var i = 0; i < 4; i++)
            {
                var a = Guid.NewGuid();
                var b = Guid.NewGuid();
                svc.RecordEconomyOutcome(a, EconomyOperationKind.CardPackPurchase, EconomyObservationOutcome.PriceOrStateMismatch, "price_changed");
                svc.RecordBattleOutcome(MakeHumanResult(a, b, aWon: true), appliedToDatabase: true);
                svc.RecordBattleCommandRejection(a.ToString("D"), BattleCommandRejectionCategory.StaleTurn, "command_rejected");
                svc.RecordRewardedAdCallback(a, "granted", true);
            }
        }, ct)).ToArray();
        await Task.WhenAll(tasks);
        await svc.FlushAsync(ct);

        var diag = svc.GetDiagnostics();
        Require(diag.TrackedAccounts <= 16 && diag.EvictedAccounts > 0, $"Expected account cap eviction: {diag}");
        Require(diag.TrackedPairs <= 16 && diag.EvictedPairs > 0, $"Expected pair cap eviction: {diag}");
        Require(diag.RateLimitedEvents > 0 && sink.Events.Count <= 5, $"Expected per-minute output cap <= 5: count={sink.Events.Count}");

        // Next minute resets rate limit cleanly (emits immediate rejection + flushed summary).
        var beforeNextMinute = sink.Events.Count;
        time.Advance(TimeSpan.FromSeconds(61));
        svc.RecordRewardedAdCallback(null, "invalid_callback_signature", false);
        await svc.FlushAsync(ct);
        Require(sink.Events.Count > beforeNextMinute &&
                sink.Events.Skip(beforeNextMinute).Any(e => e.EventName == "rewarded_ad_rejection_observed"),
            $"Rate limit should reopen after 1 minute (before={beforeNextMinute}, after={sink.Events.Count}).");

        // 2) Failing sink never throws or impacts caller.
        var failSvc = new AnomalyObservationService(BuildSettings(enabled: true), new FailingAnomalySink(), time);
        failSvc.RecordRewardedAdCallback(null, "invalid_callback_signature", false);
        await failSvc.FlushAsync(ct);
        Require(failSvc.GetDiagnostics().WriteFailures >= 1 && failSvc.GetDiagnostics().WrittenEvents == 0,
            "Failing sink should record write failures without throwing or reporting success.");

        // 3) Separate anomaly_YYYYMMDD.jsonl file, retention cleanup preserves audit_*.jsonl, and strict PII scrubbing.
        var tempDir = Path.Combine(Path.GetTempPath(), "after333_anomaly_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var oldAnomaly = Path.Combine(tempDir, "anomaly_20250101.jsonl");
            var oldAudit = Path.Combine(tempDir, "audit_20250101.jsonl");
            await File.WriteAllTextAsync(oldAnomaly, "{}\n", ct);
            await File.WriteAllTextAsync(oldAudit, "{}\n", ct);
            File.SetLastWriteTimeUtc(oldAnomaly, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(oldAudit, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            var fileSink = new FileAnomalyLogSink(tempDir, retentionDays: 30, time);
            var fileSvc = new AnomalyObservationService(BuildSettings(enabled: true, logDir: tempDir), fileSink, time);
            var rawAccountId = Guid.Parse("11111111-2222-3333-4444-555555555555");
            // Feed strings containing PII/secret markers into reason/command slots to verify sanitizer blocks them.
            fileSvc.RecordEconomyOutcome(
                rawAccountId,
                EconomyOperationKind.CardPackPurchase,
                EconomyObservationOutcome.PriceOrStateMismatch,
                "user@example.com 203.0.113.99 Bearer_SecretJwtToken_XYZ");
            await fileSvc.FlushAsync(ct);

            var expectedPath = Path.Combine(tempDir, "anomaly_20261231.jsonl");
            Require(File.Exists(expectedPath), "Expected anomaly_YYYYMMDD.jsonl file.");
            Require(!File.Exists(oldAnomaly), "Expired anomaly file must be cleaned up by retention.");
            Require(File.Exists(oldAudit), "Regular AuditLogService audit_*.jsonl file must never be deleted by anomaly sink.");

            var written = await File.ReadAllTextAsync(expectedPath, ct);
            Require(!written.Contains(rawAccountId.ToString("D"), StringComparison.OrdinalIgnoreCase), "Raw account UUID must never appear.");
            Require(!written.Contains(rawAccountId.ToString("N"), StringComparison.OrdinalIgnoreCase), "Raw account hex must never appear.");
            Require(!written.Contains("user@example.com", StringComparison.OrdinalIgnoreCase), "Raw email must never appear.");
            Require(!written.Contains("203.0.113.99", StringComparison.OrdinalIgnoreCase), "Raw IP must never appear.");
            Require(!written.Contains("SecretJwtToken", StringComparison.Ordinal), "Raw token must never appear.");
            Require(written.Contains("\"AccountRef\":\"acct_", StringComparison.Ordinal), "Expected opaque acct_ handle.");
            Require(written.Contains("\"ObservationOnly\":true", StringComparison.Ordinal));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    private readonly record struct InvarianceOutcome(
        long Gold,
        int Tickets,
        long Stardust,
        int GeneralPacks,
        int OpenedCardsTotal,
        int GoblinLevel,
        int GoblinCopies,
        int RunWins,
        int RunLosses);

    private static async Task<AuthenticatedAccount> CreateSeededAccountAsync(NpgsqlConnection db, string suffix, CancellationToken ct)
    {
        var accountId = Guid.NewGuid();
        var gameId = $"anom_{suffix}_{accountId.ToString("N")[..8]}";
        await using var tx = await db.BeginTransactionAsync(ct);
        await using (var cmd = new NpgsqlCommand("""
            insert into accounts(id, account_kind, display_name, account_status)
            values (@id, 'guest', @name, 'active');
            insert into user_wallets(account_id, resource_gold, tickets, stardust)
            values (@id, 500, 10, 20);
            insert into user_card_collection(account_id, card_id, copy_count, upgrade_level)
            values (@id, 'Goblin', 5, 0);
            """, db, tx))
        {
            cmd.Parameters.AddWithValue("id", accountId);
            cmd.Parameters.AddWithValue("name", gameId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);

        return new AuthenticatedAccount(
            new AuthAccountDto(accountId, gameId, "guest"),
            new WalletDto(500, 10, 20),
            new CollectionSummaryDto(1, new[] { new OwnedCardDto("Goblin", 5, 0) }),
            Guid.NewGuid());
    }

    private static async Task<InvarianceOutcome> RunIdenticalEconomyAndBattleSequenceAsync(
        NpgsqlConnection db,
        DbConnectionFactory dbFactory,
        AuthenticatedAccount account,
        AnomalyObservationService observer,
        CancellationToken ct)
    {
        var packs = new CardPackService(dbFactory);
        var inventory = new PackInventoryService(dbFactory);
        var upgrades = new CardUpgradeService(dbFactory);

        // 1) Buy 2 packs + idempotent replay of same RequestId
        var packReqId = Guid.NewGuid().ToString("D");
        var p1 = await packs.PurchaseAsync(account, new PurchaseCardPackRequest(packReqId, CardPackService.ResourceGoldCost, 2), ct);
        observer.RecordEconomyOutcome(account.Account.Id, EconomyOperationKind.CardPackPurchase,
            EconomyObservationOutcome.NormalApplied, "purchased", goldDelta: -p1.ResourceGoldCost, packDelta: p1.PackCount);
        var p1Replay = await packs.PurchaseAsync(account, new PurchaseCardPackRequest(packReqId, CardPackService.ResourceGoldCost, 2), ct);
        observer.RecordEconomyOutcome(account.Account.Id, EconomyOperationKind.CardPackPurchase,
            p1Replay.Replayed ? EconomyObservationOutcome.IdempotentReplay : EconomyObservationOutcome.NormalApplied, "replayed_receipt");
        Require(p1Replay.Replayed);

        // 2) Upgrade Goblin Lv.0 -> Lv.1 + replay
        var upgReqId = Guid.NewGuid().ToString("D");
        var u1 = await upgrades.UpgradeCardAsync(account, new UpgradeCardRequest("Goblin", upgReqId, 0, 3, 10, 1), ct);
        observer.RecordEconomyOutcome(account.Account.Id, EconomyOperationKind.CardUpgrade,
            EconomyObservationOutcome.NormalApplied, "upgraded", goldDelta: -u1.UpgradeCost.RequiredResourceGold,
            stardustDelta: -u1.UpgradeCost.RequiredStardust, cardCopyDelta: -u1.UpgradeCost.RequiredCopyCount);
        var u1Replay = await upgrades.UpgradeCardAsync(account, new UpgradeCardRequest("Goblin", upgReqId, 0, 3, 10, 1), ct);
        Require(u1Replay.Replayed);

        // 3) Authoritative battle result win on a seeded run/deck through BattleResultStore with observer injected
        var runId = Guid.NewGuid();
        var deckId = Guid.NewGuid();
        await using (var seedRun = new NpgsqlCommand("""
            insert into draft_runs(id, account_id, mode, status, draft_seed, wins, losses, ticket_cost_paid)
            values (@run, @acc, 'pve', 'ready', 12345, 0, 0, 3);
            insert into decks(id, account_id, source_run_id, name, deck_type, card_definition_version)
            values (@deck, @acc, @run, 'inv_deck', 'draft_run', 'v1');
            update draft_runs set completed_deck_id=@deck where id=@run;
            """, db))
        {
            seedRun.Parameters.AddWithValue("run", runId);
            seedRun.Parameters.AddWithValue("acc", account.Account.Id);
            seedRun.Parameters.AddWithValue("deck", deckId);
            await seedRun.ExecuteNonQueryAsync(ct);
        }

        var store = new BattleResultStore(dbFactory, observer, security: new(LocalTools: true));
        var battleResult = new BattleResult(
            Guid.NewGuid(),
            "inv_match_" + runId.ToString("N")[..8],
            UseServerAiOpponent: true,
            IsDraw: false,
            WinnerSeat: OnlineBattleSeatId.PlayerA,
            EndedReason: "normal",
            new[] { new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA, account.Account.Id.ToString("D"), runId.ToString("D"), deckId.ToString("D"), true) });
        var applied = await store.ApplyAsync(battleResult, ct);
        Require(applied);
        observer.RecordBattleOutcome(battleResult, applied);

        var finalPacks = await inventory.GetInventoryForAccountAsync(account.Account.Id, ct);
        long gold = 0, stardust = 0;
        int tickets = 0, goblinLevel = 0, goblinCopies = 0, wins = 0, losses = 0;
        await using (var q = new NpgsqlCommand("""
            select w.resource_gold, w.tickets, w.stardust, c.upgrade_level, c.copy_count, r.wins, r.losses
            from user_wallets w
            join user_card_collection c on c.account_id = w.account_id and c.card_id = 'Goblin'
            join draft_runs r on r.id = @run
            where w.account_id = @acc;
            """, db))
        {
            q.Parameters.AddWithValue("acc", account.Account.Id);
            q.Parameters.AddWithValue("run", runId);
            await using var reader = await q.ExecuteReaderAsync(ct);
            Require(await reader.ReadAsync(ct));
            gold = reader.GetInt64(0);
            tickets = reader.GetInt32(1);
            stardust = reader.GetInt64(2);
            goblinLevel = reader.GetInt32(3);
            goblinCopies = reader.GetInt32(4);
            wins = reader.GetInt32(5);
            losses = reader.GetInt32(6);
        }

        return new InvarianceOutcome(
            gold,
            tickets,
            stardust,
            finalPacks.Sum(p => p.Quantity),
            0,
            goblinLevel,
            goblinCopies,
            wins,
            losses);
    }

    private static AnomalyObservationSettings BuildSettings(
        bool enabled,
        string? logDir = null,
        int windowSeconds = 300,
        int maxTrackedAccounts = 256,
        int maxTrackedPairs = 256,
        int maxEventsPerMinute = 1000,
        int automationMinSamples = 30,
        int automationMinSpanSeconds = 180,
        double automationMaxCv = 0.15,
        int collusionWindowHours = 24,
        int collusionMinPairMatches = 6,
        double collusionMinWinRatio = 0.85,
        int collusionSmallPoolAccounts = 10,
        int battleRejectThreshold = 5)
    {
        return new AnomalyObservationSettings(
            enabled,
            logDir ?? Path.Combine(Path.GetTempPath(), "after333_anomaly_unused"),
            30,
            windowSeconds,
            60,
            maxTrackedAccounts,
            maxTrackedPairs,
            maxEventsPerMinute,
            automationMinSamples,
            automationMinSpanSeconds,
            automationMaxCv,
            collusionWindowHours,
            collusionMinPairMatches,
            collusionMinWinRatio,
            collusionSmallPoolAccounts,
            battleRejectThreshold,
            5,
            HashSalt: "synthetic-test-salt");
    }

    private static BattleResult MakeHumanResult(Guid accountA, Guid accountB, bool aWon, string endedReason = "normal")
    {
        return new BattleResult(
            Guid.NewGuid(),
            "m_" + Guid.NewGuid().ToString("N")[..10],
            UseServerAiOpponent: false,
            IsDraw: false,
            WinnerSeat: aWon ? OnlineBattleSeatId.PlayerA : OnlineBattleSeatId.PlayerB,
            EndedReason: endedReason,
            new[]
            {
                new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA, accountA.ToString("D"), Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"), aWon),
                new BattleRunResultRecord(PlayerIdDto.AI, OnlineBattleSeatId.PlayerB, accountB.ToString("D"), Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"), !aWon)
            });
    }

    private static BattleResult MakeAiResult(Guid account, Guid? challengeAttemptId)
    {
        return new BattleResult(
            Guid.NewGuid(),
            "ai_" + Guid.NewGuid().ToString("N")[..10],
            UseServerAiOpponent: true,
            IsDraw: false,
            WinnerSeat: OnlineBattleSeatId.PlayerA,
            EndedReason: "normal",
            new[]
            {
                new BattleRunResultRecord(PlayerIdDto.Player, OnlineBattleSeatId.PlayerA, account.ToString("D"), Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"), true)
            })
        {
            AiChallengeAttemptId = challengeAttemptId
        };
    }

    private static void Require(bool ok, string? message = null)
    {
        if (!ok) throw new InvalidOperationException(message ?? "Anomaly observation check failed.");
    }

    private sealed class InMemoryAnomalySink : IAnomalyLogSink
    {
        public ConcurrentQueue<AnomalyObservationEvent> Events { get; } = new();

        public Task WriteAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken)
        {
            Events.Enqueue(entry);
            return Task.CompletedTask;
        }

        public void Clear()
        {
            while (Events.TryDequeue(out _)) { }
        }
    }

    private sealed class FailingAnomalySink : IAnomalyLogSink
    {
        public Task WriteAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken) =>
            throw new IOException("Simulated anomaly log write failure.");
    }

    private sealed class SyntheticTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public SyntheticTimeProvider(DateTimeOffset startUtc) => _utcNow = startUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow += delta;
    }
}
