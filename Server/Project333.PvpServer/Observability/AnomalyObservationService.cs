using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Project333.PvpServer.BattleResults;

namespace Project333.PvpServer.Observability;

/// <summary>
/// Observe-only anomaly aggregation service (Security Stage 3).
/// Records strictly server-verified outcomes across battle command rejections, economy/pack/upgrade
/// receipts, sustained repeated-action cadence, human-vs-human PvP match skew, rewarded ad callbacks,
/// and (Stage 4) mobile app integrity checks.
/// Never blocks game loops or DB transactions, never mutates gameplay/wallet/win-loss state,
/// and never logs PII or raw credentials.
/// </summary>
public sealed class AnomalyObservationService : BackgroundService
{
    public const int CurrentSchemaVersion = 1;
    private const int MaxChannelCapacity = 512;
    private const int MaxCadenceTimestampsPerBucket = 64;

    private readonly AnomalyObservationSettings _settings;
    private readonly IAnomalyLogSink _sink;
    private readonly TimeProvider _timeProvider;
    private readonly byte[] _hmacKey;
    private readonly object _gate = new();
    private readonly Channel<AnomalyObservationEvent>? _channel;

    private readonly Dictionary<string, AccountWindowState> _accounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PvpPairWindowState> _pairs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _activeHumanPvpAccounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _rewardedAdWindowCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _excludedBattleWindowCounts = new(StringComparer.Ordinal);

    private DateTimeOffset _globalWindowStartUtc;
    private DateTimeOffset _rateMinuteStartUtc;
    private int _eventsThisMinute;

    private long _enqueuedEvents;
    private long _writtenEvents;
    private long _writeFailures;
    private long _rateLimitedEvents;
    private long _droppedEvents;
    private long _evictedAccounts;
    private long _evictedPairs;

    public AnomalyObservationService(
        AnomalyObservationSettings settings,
        IAnomalyLogSink? sink = null,
        TimeProvider? timeProvider = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _sink = sink ?? new FileAnomalyLogSink(settings.LogDirectory, settings.RetentionDays, _timeProvider);
        _hmacKey = string.IsNullOrWhiteSpace(settings.HashSalt)
            ? RandomNumberGenerator.GetBytes(32)
            : SHA256.HashData(Encoding.UTF8.GetBytes("33OR3-anomaly-key:" + settings.HashSalt));

        var now = _timeProvider.GetUtcNow();
        _globalWindowStartUtc = now;
        _rateMinuteStartUtc = now;

        if (_settings.Enabled)
        {
            _channel = Channel.CreateBounded<AnomalyObservationEvent>(new BoundedChannelOptions(MaxChannelCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.DropOldest
            });
        }
    }

    public AnomalyObservationSettings Settings => _settings;

    public bool Enabled => _settings.Enabled;

    public AnomalyObservationDiagnostics GetDiagnostics()
    {
        lock (_gate)
        {
            return new AnomalyObservationDiagnostics(
                _settings.Enabled,
                Volatile.Read(ref _enqueuedEvents),
                Volatile.Read(ref _writtenEvents),
                Volatile.Read(ref _writeFailures),
                Volatile.Read(ref _rateLimitedEvents),
                Volatile.Read(ref _droppedEvents),
                Volatile.Read(ref _evictedAccounts),
                Volatile.Read(ref _evictedPairs),
                _accounts.Count,
                _pairs.Count);
        }
    }

    /// <summary>
    /// Computes a restricted server-internal opaque account handle (acct_&lt;16hex&gt;)
    /// for cross-event/pair correlation without exposing account UUIDs, emails, nicknames, or IPs.
    /// </summary>
    public string? FormatAccountRef(Guid? accountId)
    {
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
        {
            return null;
        }

        return ComputeOpaqueHandle(accountId.Value.ToString("N"));
    }

    public string? FormatAccountRef(string? rawAccountId)
    {
        if (string.IsNullOrWhiteSpace(rawAccountId))
        {
            return null;
        }

        var trimmed = rawAccountId.Trim();
        var canonical = Guid.TryParse(trimmed, out var parsed) && parsed != Guid.Empty
            ? parsed.ToString("N")
            : trimmed.ToLowerInvariant();
        return ComputeOpaqueHandle(canonical);
    }

    public static BattleCommandRejectionCategory ClassifyBattleCommandRejection(
        string? rejectionCode,
        string? rejectionMessage,
        bool isSessionReplaced,
        bool isDuplicateSequence,
        bool isWithinReconnectWindow)
    {
        if (isSessionReplaced || string.Equals(rejectionCode, "session_replaced", StringComparison.OrdinalIgnoreCase))
        {
            return BattleCommandRejectionCategory.SessionReplaced;
        }

        if (isDuplicateSequence)
        {
            return BattleCommandRejectionCategory.DuplicateSequence;
        }

        if (!string.IsNullOrWhiteSpace(rejectionMessage) &&
            (rejectionMessage.Contains("이전 턴", StringComparison.Ordinal) ||
             rejectionMessage.Contains("previous turn", StringComparison.OrdinalIgnoreCase)))
        {
            return BattleCommandRejectionCategory.StaleTurn;
        }

        if (isWithinReconnectWindow)
        {
            return BattleCommandRejectionCategory.ReconnectWindow;
        }

        return rejectionCode switch
        {
            "join_required" or "actor_mismatch" or "ai_seat_server_controlled" or
            "player_token_mismatch" or "account_mismatch" or "invalid_json" or
            "unsupported_message" or "battle_not_started" or "message_rate_limited" or
            "join_rate_limited" or "battle_participant_mismatch" =>
                BattleCommandRejectionCategory.ProtocolOrIdentity,
            _ => BattleCommandRejectionCategory.RuleViolation
        };
    }

    public static EconomyObservationOutcome ClassifyEconomyError(string? errorCode)
    {
        return errorCode switch
        {
            "operation_cancelled" => EconomyObservationOutcome.Cancelled,
            "insufficient_resource_gold" or "insufficient_stardust" or "insufficient_card_copies" or
            "insufficient_card_packs" or "max_level_reached" or "card_copies_complete" or
            "copy_purchase_exceeds_need" or "reward_already_claimed" or "gift_already_claimed" or
            "gift_expired" or "gift_not_found" or "card_not_owned" =>
                EconomyObservationOutcome.ExpectedRejection,
            "price_changed" or "client_update_required" or "card_upgrade_conflict" or
            "request_id_conflict" or "invalid_request_id" or "invalid_pack_count" or
            "invalid_ticket_count" or "invalid_stardust_count" or "invalid_copy_quantity" or
            "invalid_expected_upgrade_level" or "invalid_pack_id" or "invalid_pack_open_count" or
            "card_not_upgradeable" or "card_not_purchasable" =>
                EconomyObservationOutcome.PriceOrStateMismatch,
            _ => EconomyObservationOutcome.ExpectedRejection
        };
    }

    public static RewardedAdObservationCategory ClassifyRewardedAdCallback(string? resultCode, bool rewardGranted)
    {
        if (rewardGranted || string.Equals(resultCode, "granted", StringComparison.OrdinalIgnoreCase))
        {
            return RewardedAdObservationCategory.Granted;
        }

        return resultCode switch
        {
            "already_granted" or "duplicate_event" => RewardedAdObservationCategory.DuplicateOrRetry,
            "daily_limit_reached" or "reward_cooldown" => RewardedAdObservationCategory.DailyLimitOrCooldown,
            "callback_not_configured" or "missing_event_id" or "missing_user_id" or
            "missing_dynamic_user_id" or "missing_rewards" or "missing_timestamp" or
            "missing_signature" or "invalid_reward_amount" or "invalid_callback_signature" or
            "invalid_callback_timestamp" or "callback_outside_attempt" or "invalid_callback_fields" or
            "callback_processing_timeout" =>
                RewardedAdObservationCategory.ValidationRejected,
            _ => RewardedAdObservationCategory.BindingRejected
        };
    }

    public void RecordBattleCommandRejection(
        string? accountId,
        BattleCommandRejectionCategory category,
        string? reasonCode,
        string? commandType = null)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var accountRef = FormatAccountRef(accountId) ?? "acct_anonymous";
            var safeReason = SanitizeCode(reasonCode, "unknown");
            var safeCategory = ToSnakeCase(category.ToString());
            var safeCommand = SanitizeCode(commandType, "unknown");

            AnomalyObservationEvent? immediateEvent = null;
            lock (_gate)
            {
                var state = GetOrCreateAccountStateLocked(accountRef, now);
                RollAccountWindowIfNeededLocked(state, now);
                Increment(state.BattleRejectionsByCategory, safeCategory);
                Increment(state.BattleRejectionsByReason, safeReason);
                state.HasPendingBattleRejections = true;

                // Only escalate immediately for non-benign categories (RuleViolation / ProtocolOrIdentity).
                var nonBenignCount =
                    GetCount(state.BattleRejectionsByCategory, "rule_violation") +
                    GetCount(state.BattleRejectionsByCategory, "protocol_or_identity");
                if (category is BattleCommandRejectionCategory.RuleViolation or BattleCommandRejectionCategory.ProtocolOrIdentity &&
                    nonBenignCount >= _settings.BattleRejectionSummaryThreshold &&
                    !state.BattleRejectionBurstEmittedInWindow)
                {
                    state.BattleRejectionBurstEmittedInWindow = true;
                    state.HasPendingBattleRejections = false;
                    var counts = new Dictionary<string, long>(state.BattleRejectionsByCategory, StringComparer.Ordinal);
                    var metrics = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["last_reason"] = safeReason,
                        ["last_command"] = safeCommand,
                        ["non_benign_total"] = nonBenignCount,
                        ["transient_total"] =
                            GetCount(state.BattleRejectionsByCategory, "stale_turn") +
                            GetCount(state.BattleRejectionsByCategory, "reconnect_window") +
                            GetCount(state.BattleRejectionsByCategory, "duplicate_sequence") +
                            GetCount(state.BattleRejectionsByCategory, "session_replaced")
                    };
                    immediateEvent = BuildEvent(
                        now,
                        "battle_command_rejection",
                        "battle_command_reject_burst_observed",
                        accountRef,
                        null,
                        counts,
                        metrics);
                }
            }

            if (immediateEvent != null)
            {
                TryEnqueueEvent(immediateEvent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] battle rejection observe skipped: {ex.GetType().Name}");
        }
    }

    public void RecordEconomyOutcome(
        Guid accountId,
        EconomyOperationKind kind,
        EconomyObservationOutcome outcome,
        string? reasonCode = null,
        long goldDelta = 0,
        int ticketDelta = 0,
        long stardustDelta = 0,
        int packDelta = 0,
        int cardCopyDelta = 0)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        try
        {
            var effectiveOutcome = outcome;
            var effectiveReason = SanitizeCode(reasonCode, ToSnakeCase(outcome.ToString()));

            // Verify authoritative balance invariants without ever blocking or reversing a committed transaction.
            if (outcome == EconomyObservationOutcome.NormalApplied &&
                IsEconomyInvariantViolated(kind, goldDelta, ticketDelta, stardustDelta, packDelta, cardCopyDelta))
            {
                effectiveOutcome = EconomyObservationOutcome.BalanceInvariantAnomaly;
                effectiveReason = "delta_sign_or_bound_anomaly";
            }

            var now = _timeProvider.GetUtcNow();
            var accountRef = FormatAccountRef(accountId) ?? "acct_anonymous";
            var kindKey = ToSnakeCase(kind.ToString());
            var outcomeKey = ToSnakeCase(effectiveOutcome.ToString());
            var compositeKey = $"{kindKey}:{outcomeKey}";

            AnomalyObservationEvent? immediateEvent = null;
            lock (_gate)
            {
                var state = GetOrCreateAccountStateLocked(accountRef, now);
                RollAccountWindowIfNeededLocked(state, now);
                Increment(state.EconomyCounts, compositeKey);
                state.HasPendingEconomySummary = true;

                // Normal purchases, gifts, dungeon/run rewards, and idempotent replays are NEVER flagged as anomalous grants.
                if (effectiveOutcome is EconomyObservationOutcome.PriceOrStateMismatch or EconomyObservationOutcome.BalanceInvariantAnomaly)
                {
                    var counts = new Dictionary<string, long>(StringComparer.Ordinal)
                    {
                        [compositeKey] = state.EconomyCounts[compositeKey]
                    };
                    var metrics = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["operation"] = kindKey,
                        ["outcome"] = outcomeKey,
                        ["reason"] = effectiveReason,
                        ["gold_delta"] = goldDelta,
                        ["ticket_delta"] = ticketDelta,
                        ["stardust_delta"] = stardustDelta,
                        ["pack_delta"] = packDelta,
                        ["card_copy_delta"] = cardCopyDelta
                    };
                    immediateEvent = BuildEvent(
                        now,
                        "economy_transaction",
                        effectiveOutcome == EconomyObservationOutcome.BalanceInvariantAnomaly
                            ? "economy_invariant_anomaly_observed"
                            : "economy_mismatch_observed",
                        accountRef,
                        null,
                        counts,
                        metrics);
                }
            }

            if (immediateEvent != null)
            {
                TryEnqueueEvent(immediateEvent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] economy observe skipped: {ex.GetType().Name}");
        }
    }

    public void RecordRepeatedAction(string? accountId, string actionKind)
    {
        if (!_settings.Enabled || string.IsNullOrWhiteSpace(accountId))
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var accountRef = FormatAccountRef(accountId);
            if (accountRef == null)
            {
                return;
            }

            var safeKind = SanitizeCode(actionKind, "action");
            AnomalyObservationEvent? cadenceEvent = null;

            lock (_gate)
            {
                var state = GetOrCreateAccountStateLocked(accountRef, now);
                RollAccountWindowIfNeededLocked(state, now);

                if (!state.ActionTimestamps.TryGetValue(safeKind, out var queue))
                {
                    if (state.ActionTimestamps.Count >= 8)
                    {
                        return;
                    }

                    queue = new Queue<DateTimeOffset>(MaxCadenceTimestampsPerBucket);
                    state.ActionTimestamps[safeKind] = queue;
                }

                var maxAge = TimeSpan.FromSeconds(Math.Max(_settings.WindowSeconds, _settings.AutomationMinSpanSeconds * 2));
                while (queue.Count > 0 && now - queue.Peek() > maxAge)
                {
                    queue.Dequeue();
                }

                while (queue.Count >= MaxCadenceTimestampsPerBucket)
                {
                    queue.Dequeue();
                }

                queue.Enqueue(now);

                // Require sustained multi-sample window before emitting any cadence observation.
                if (queue.Count >= _settings.AutomationMinSamples + 1 &&
                    (!state.LastAutomationEmitUtc.TryGetValue(safeKind, out var lastEmit) ||
                     now - lastEmit >= TimeSpan.FromSeconds(_settings.WindowSeconds)))
                {
                    var samples = queue.ToArray();
                    var spanSeconds = (samples[^1] - samples[0]).TotalSeconds;
                    if (spanSeconds >= _settings.AutomationMinSpanSeconds)
                    {
                        var intervalCount = samples.Length - 1;
                        double sum = 0;
                        var intervals = new double[intervalCount];
                        for (var i = 0; i < intervalCount; i++)
                        {
                            var dt = (samples[i + 1] - samples[i]).TotalSeconds;
                            intervals[i] = dt;
                            sum += dt;
                        }

                        var mean = sum / intervalCount;
                        if (mean >= 0.05 && mean <= 30.0)
                        {
                            double sqDiffSum = 0;
                            for (var i = 0; i < intervalCount; i++)
                            {
                                var diff = intervals[i] - mean;
                                sqDiffSum += diff * diff;
                            }

                            var stddev = Math.Sqrt(sqDiffSum / intervalCount);
                            var cv = stddev / mean;
                            if (cv <= _settings.AutomationMaxCv)
                            {
                                state.LastAutomationEmitUtc[safeKind] = now;
                                cadenceEvent = BuildEvent(
                                    now,
                                    "automation_cadence",
                                    "automation_cadence_observed",
                                    accountRef,
                                    null,
                                    new Dictionary<string, long>(StringComparer.Ordinal)
                                    {
                                        ["interval_samples"] = intervalCount
                                    },
                                    new Dictionary<string, object>(StringComparer.Ordinal)
                                    {
                                        ["action_kind"] = safeKind,
                                        ["span_seconds"] = Math.Round(spanSeconds, 2),
                                        ["mean_interval_ms"] = Math.Round(mean * 1000.0, 1),
                                        ["stddev_interval_ms"] = Math.Round(stddev * 1000.0, 1),
                                        ["cv"] = Math.Round(cv, 4)
                                    });
                            }
                        }
                    }
                }
            }

            if (cadenceEvent != null)
            {
                TryEnqueueEvent(cadenceEvent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] cadence observe skipped: {ex.GetType().Name}");
        }
    }

    public void RecordBattleOutcome(BattleResult result, bool appliedToDatabase, bool isPractice = false)
    {
        if (!_settings.Enabled || result == null)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            AnomalyObservationEvent? skewEvent = null;

            lock (_gate)
            {
                if (isPractice)
                {
                    Increment(_excludedBattleWindowCounts, "practice");
                    return;
                }

                if (result.AiChallengeAttemptId.HasValue)
                {
                    Increment(_excludedBattleWindowCounts, "ai_challenge");
                    return;
                }

                if (result.UseServerAiOpponent)
                {
                    Increment(_excludedBattleWindowCounts, "ai_fallback");
                    return;
                }

                if (!appliedToDatabase)
                {
                    Increment(_excludedBattleWindowCounts, "canceled_or_replayed");
                    return;
                }

                if (string.Equals(result.EndedReason, "reconnect_timeout", StringComparison.OrdinalIgnoreCase))
                {
                    Increment(_excludedBattleWindowCounts, "reconnect_timeout");
                    return;
                }

                if (result.Runs == null || result.Runs.Count != 2)
                {
                    Increment(_excludedBattleWindowCounts, "incomplete_participants");
                    return;
                }

                var ref0 = FormatAccountRef(result.Runs[0].AccountId);
                var ref1 = FormatAccountRef(result.Runs[1].AccountId);
                if (ref0 == null || ref1 == null || string.Equals(ref0, ref1, StringComparison.Ordinal))
                {
                    Increment(_excludedBattleWindowCounts, "invalid_participants");
                    return;
                }

                var collusionWindow = TimeSpan.FromHours(_settings.CollusionWindowHours);
                PruneActiveHumanPoolLocked(now, collusionWindow);
                _activeHumanPvpAccounts[ref0] = now;
                _activeHumanPvpAccounts[ref1] = now;
                while (_activeHumanPvpAccounts.Count > _settings.MaxTrackedAccounts)
                {
                    EvictOldestTimestampLocked(_activeHumanPvpAccounts);
                }

                var canonicalOrder = string.CompareOrdinal(ref0, ref1) < 0;
                var sideA = canonicalOrder ? ref0 : ref1;
                var sideB = canonicalOrder ? ref1 : ref0;
                var pairKey = $"{sideA}|{sideB}";

                var sideAWon = !result.IsDraw && (canonicalOrder ? result.Runs[0].Won : result.Runs[1].Won);
                var sideBWon = !result.IsDraw && (canonicalOrder ? result.Runs[1].Won : result.Runs[0].Won);
                var isForfeit = string.Equals(result.EndedReason, "forfeit", StringComparison.OrdinalIgnoreCase);

                var pairState = GetOrCreatePairStateLocked(pairKey, sideA, sideB, now);
                pairState.PruneOlderThan(now - collusionWindow);
                pairState.Matches.Add(new PvpPairMatchEntry(now, sideAWon, sideBWon, result.IsDraw, isForfeit));
                if (pairState.Matches.Count > 128)
                {
                    pairState.Matches.RemoveAt(0);
                }

                var totalMatches = pairState.Matches.Count;
                var sideAWins = 0;
                var sideBWins = 0;
                var draws = 0;
                var forfeits = 0;
                for (var i = 0; i < pairState.Matches.Count; i++)
                {
                    var m = pairState.Matches[i];
                    if (m.SideAWon) sideAWins++;
                    else if (m.SideBWon) sideBWins++;
                    else if (m.IsDraw) draws++;
                    if (m.IsForfeit) forfeits++;
                }

                var decidedMatches = sideAWins + sideBWins;
                var dominantWins = Math.Max(sideAWins, sideBWins);
                var dominantRatio = decidedMatches > 0 ? (double)dominantWins / decidedMatches : 0.0;
                var activePoolSize = _activeHumanPvpAccounts.Count;
                var smallPoolContext = activePoolSize <= _settings.CollusionSmallPoolAccounts;

                if (decidedMatches >= _settings.CollusionMinPairMatches &&
                    dominantRatio >= _settings.CollusionMinWinRatio &&
                    (!pairState.LastEmitUtc.HasValue ||
                     now - pairState.LastEmitUtc.Value >= TimeSpan.FromSeconds(_settings.WindowSeconds) ||
                     totalMatches - pairState.LastEmitMatchCount >= _settings.CollusionMinPairMatches))
                {
                    pairState.LastEmitUtc = now;
                    pairState.LastEmitMatchCount = totalMatches;
                    skewEvent = BuildEvent(
                        now,
                        "pvp_pair_match",
                        "pvp_pair_skew_observed",
                        sideA,
                        sideB,
                        new Dictionary<string, long>(StringComparer.Ordinal)
                        {
                            ["pair_total_matches"] = totalMatches,
                            ["pair_decided_matches"] = decidedMatches,
                            ["pair_normal_matches"] = totalMatches - forfeits,
                            ["pair_forfeit_matches"] = forfeits,
                            ["pair_draw_matches"] = draws,
                            ["side_a_wins"] = sideAWins,
                            ["side_b_wins"] = sideBWins
                        },
                        new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["dominant_win_ratio"] = Math.Round(dominantRatio, 4),
                            ["active_human_pvp_accounts"] = activePoolSize,
                            ["small_pool_context"] = smallPoolContext,
                            ["collusion_window_hours"] = _settings.CollusionWindowHours
                        });
                }
            }

            if (skewEvent != null)
            {
                TryEnqueueEvent(skewEvent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] battle outcome observe skipped: {ex.GetType().Name}");
        }
    }

    public void RecordRewardedAdCallback(Guid? accountId, string? resultCode, bool rewardGranted)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var category = ClassifyRewardedAdCallback(resultCode, rewardGranted);
            var safeCode = SanitizeCode(resultCode, "unknown");
            var categoryKey = ToSnakeCase(category.ToString());
            var accountRef = FormatAccountRef(accountId);

            AnomalyObservationEvent? immediateEvent = null;
            lock (_gate)
            {
                Increment(_rewardedAdWindowCounts, categoryKey);
                Increment(_rewardedAdWindowCounts, $"code:{safeCode}");

                if (_rewardedAdWindowCounts[$"code:{safeCode}"] == 1 &&
                    category is RewardedAdObservationCategory.ValidationRejected or RewardedAdObservationCategory.BindingRejected)
                {
                    immediateEvent = BuildEvent(
                        now,
                        "rewarded_ad_callback",
                        "rewarded_ad_rejection_observed",
                        accountRef,
                        null,
                        new Dictionary<string, long>(StringComparer.Ordinal)
                        {
                            [categoryKey] = _rewardedAdWindowCounts[categoryKey]
                        },
                        new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["category"] = categoryKey,
                            ["result_code"] = safeCode,
                            ["reward_granted"] = rewardGranted
                        });
                }
            }

            if (immediateEvent != null)
            {
                TryEnqueueEvent(immediateEvent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] rewarded ad observe skipped: {ex.GetType().Name}");
        }
    }

    public void RecordRewardedAdAttempt(Guid accountId, string? status, string? reasonCode)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        try
        {
            var safeStatus = SanitizeCode(status, "unknown");
            var safeReason = SanitizeCode(reasonCode, "none");
            lock (_gate)
            {
                Increment(_rewardedAdWindowCounts, $"attempt:{safeStatus}");
                if (!string.IsNullOrEmpty(reasonCode))
                {
                    Increment(_rewardedAdWindowCounts, $"attempt_reason:{safeReason}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] rewarded ad attempt observe skipped: {ex.GetType().Name}");
        }
    }

    /// <summary>
    /// Shared observation entrypoint for Stage 4 Android Play Integrity verification results.
    /// Never stores raw integrity tokens, device IDs, or credentials.
    /// </summary>
    public void RecordAppIntegrityObservation(
        Guid? accountId,
        string trigger,
        string outcome,
        string? reasonCode = null,
        string? appRecognitionVerdict = null,
        string? deviceRecognitionVerdict = null,
        string? licensingVerdict = null,
        string? platform = null,
        string? statusBucket = null)
    {
        if (!_settings.Enabled)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var accountRef = FormatAccountRef(accountId);
            var metrics = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["trigger"] = SanitizeCode(trigger, "unknown"),
                ["outcome"] = SanitizeCode(outcome, "unknown"),
                ["reason"] = SanitizeCode(reasonCode, "none"),
                ["platform"] = SanitizeCode(platform, "unknown")
            };
            if (!string.IsNullOrWhiteSpace(statusBucket))
                metrics["status_bucket"] = SanitizeCode(statusBucket, "unknown");
            if (!string.IsNullOrWhiteSpace(appRecognitionVerdict))
                metrics["app_recognition"] = SanitizeCode(appRecognitionVerdict, "unknown");
            if (!string.IsNullOrWhiteSpace(deviceRecognitionVerdict))
                metrics["device_recognition"] = SanitizeCode(deviceRecognitionVerdict, "unknown");
            if (!string.IsNullOrWhiteSpace(licensingVerdict))
                metrics["licensing"] = SanitizeCode(licensingVerdict, "unknown");

            var entry = BuildEvent(
                now,
                "app_integrity",
                "app_integrity_observed",
                accountRef,
                null,
                new Dictionary<string, long>(StringComparer.Ordinal)
                {
                    [SanitizeCode(outcome, "unknown")] = 1
                },
                metrics);
            TryEnqueueEvent(entry);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[anomaly] app integrity observe skipped: {ex.GetType().Name}");
        }
    }

    /// <summary>
    /// Emits aggregated window summaries and drains all pending events to the sink.
    /// Safe to call during graceful shutdown and deterministic tests.
    /// </summary>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled || _channel == null)
        {
            return;
        }

        try
        {
            EmitPendingSummaries();
            await DrainAvailableAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _writeFailures);
            Console.WriteLine($"[anomaly] flush failed: {ex.GetType().Name}");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled || _channel == null)
        {
            return;
        }

        using var flushTimer = new PeriodicTimer(TimeSpan.FromSeconds(_settings.FlushIntervalSeconds));
        var readerTask = ConsumeChannelAsync(stoppingToken);
        try
        {
            while (await flushTimer.WaitForNextTickAsync(stoppingToken))
            {
                EmitPendingSummaries();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            EmitPendingSummaries();
            _channel.Writer.TryComplete();
            try
            {
                await readerTask;
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task ConsumeChannelAsync(CancellationToken stoppingToken)
    {
        if (_channel == null)
        {
            return;
        }

        try
        {
            await foreach (var entry in _channel.Reader.ReadAllAsync(CancellationToken.None))
            {
                await WriteSafelyAsync(entry, stoppingToken.IsCancellationRequested ? CancellationToken.None : stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task DrainAvailableAsync(CancellationToken cancellationToken)
    {
        if (_channel == null)
        {
            return;
        }

        while (_channel.Reader.TryRead(out var entry))
        {
            await WriteSafelyAsync(entry, cancellationToken);
        }
    }

    private async Task WriteSafelyAsync(AnomalyObservationEvent entry, CancellationToken cancellationToken)
    {
        try
        {
            await _sink.WriteAsync(entry, cancellationToken);
            Interlocked.Increment(ref _writtenEvents);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _writeFailures);
            Console.WriteLine($"[anomaly] log write failed: {ex.GetType().Name}");
        }
    }

    private void EmitPendingSummaries()
    {
        var pending = new List<AnomalyObservationEvent>();
        var now = _timeProvider.GetUtcNow();

        lock (_gate)
        {
            foreach (var state in _accounts.Values)
            {
                if (state.HasPendingBattleRejections && state.BattleRejectionsByCategory.Count > 0)
                {
                    pending.Add(BuildEvent(
                        now,
                        "battle_command_rejection",
                        "battle_command_reject_summary",
                        state.AccountRef,
                        null,
                        new Dictionary<string, long>(state.BattleRejectionsByCategory, StringComparer.Ordinal),
                        new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["distinct_reasons"] = state.BattleRejectionsByReason.Count
                        }));
                    state.HasPendingBattleRejections = false;
                }

                if (state.HasPendingEconomySummary && state.EconomyCounts.Count > 0)
                {
                    pending.Add(BuildEvent(
                        now,
                        "economy_transaction",
                        "economy_summary",
                        state.AccountRef,
                        null,
                        new Dictionary<string, long>(state.EconomyCounts, StringComparer.Ordinal),
                        null));
                    state.HasPendingEconomySummary = false;
                }

                if (now - state.WindowStartUtc >= TimeSpan.FromSeconds(_settings.WindowSeconds))
                {
                    state.ResetWindow(now);
                }
            }

            if (_rewardedAdWindowCounts.Count > 0)
            {
                pending.Add(BuildEvent(
                    now,
                    "rewarded_ad_callback",
                    "rewarded_ad_summary",
                    null,
                    null,
                    new Dictionary<string, long>(_rewardedAdWindowCounts, StringComparer.Ordinal),
                    null));
                _rewardedAdWindowCounts.Clear();
            }

            if (_excludedBattleWindowCounts.Count > 0)
            {
                pending.Add(BuildEvent(
                    now,
                    "pvp_pair_match",
                    "battle_excluded_summary",
                    null,
                    null,
                    new Dictionary<string, long>(_excludedBattleWindowCounts, StringComparer.Ordinal),
                    new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["active_human_pvp_accounts"] = _activeHumanPvpAccounts.Count
                    }));
                _excludedBattleWindowCounts.Clear();
            }

            if (now - _globalWindowStartUtc >= TimeSpan.FromSeconds(_settings.WindowSeconds))
            {
                _globalWindowStartUtc = now;
            }
        }

        foreach (var entry in pending)
        {
            TryEnqueueEvent(entry);
        }
    }

    private void TryEnqueueEvent(AnomalyObservationEvent entry)
    {
        if (!_settings.Enabled || _channel == null)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        lock (_gate)
        {
            if (now - _rateMinuteStartUtc >= TimeSpan.FromMinutes(1))
            {
                _rateMinuteStartUtc = now;
                _eventsThisMinute = 0;
            }

            if (_eventsThisMinute >= _settings.MaxEventsPerMinute)
            {
                Interlocked.Increment(ref _rateLimitedEvents);
                return;
            }

            _eventsThisMinute++;
        }

        if (_channel.Writer.TryWrite(entry))
        {
            Interlocked.Increment(ref _enqueuedEvents);
        }
        else
        {
            Interlocked.Increment(ref _droppedEvents);
        }
    }

    private AnomalyObservationEvent BuildEvent(
        DateTimeOffset timeUtc,
        string category,
        string eventName,
        string? accountRef,
        string? peerAccountRef,
        IReadOnlyDictionary<string, long>? counts,
        IReadOnlyDictionary<string, object>? metrics)
    {
        return new AnomalyObservationEvent(
            CurrentSchemaVersion,
            timeUtc,
            category,
            eventName,
            ObservationOnly: true,
            accountRef,
            peerAccountRef,
            _settings.WindowSeconds,
            counts,
            metrics);
    }

    private AccountWindowState GetOrCreateAccountStateLocked(string accountRef, DateTimeOffset now)
    {
        if (_accounts.TryGetValue(accountRef, out var existing))
        {
            existing.LastSeenUtc = now;
            return existing;
        }

        while (_accounts.Count >= _settings.MaxTrackedAccounts)
        {
            string? oldestKey = null;
            var oldestTime = DateTimeOffset.MaxValue;
            foreach (var pair in _accounts)
            {
                if (pair.Value.LastSeenUtc < oldestTime)
                {
                    oldestTime = pair.Value.LastSeenUtc;
                    oldestKey = pair.Key;
                }
            }

            if (oldestKey == null) break;
            _accounts.Remove(oldestKey);
            Interlocked.Increment(ref _evictedAccounts);
        }

        var created = new AccountWindowState(accountRef, now);
        _accounts[accountRef] = created;
        return created;
    }

    private PvpPairWindowState GetOrCreatePairStateLocked(string pairKey, string sideA, string sideB, DateTimeOffset now)
    {
        if (_pairs.TryGetValue(pairKey, out var existing))
        {
            existing.LastSeenUtc = now;
            return existing;
        }

        while (_pairs.Count >= _settings.MaxTrackedPairs)
        {
            string? oldestKey = null;
            var oldestTime = DateTimeOffset.MaxValue;
            foreach (var pair in _pairs)
            {
                if (pair.Value.LastSeenUtc < oldestTime)
                {
                    oldestTime = pair.Value.LastSeenUtc;
                    oldestKey = pair.Key;
                }
            }

            if (oldestKey == null) break;
            _pairs.Remove(oldestKey);
            Interlocked.Increment(ref _evictedPairs);
        }

        var created = new PvpPairWindowState(sideA, sideB, now);
        _pairs[pairKey] = created;
        return created;
    }

    private void RollAccountWindowIfNeededLocked(AccountWindowState state, DateTimeOffset now)
    {
        if (now - state.WindowStartUtc >= TimeSpan.FromSeconds(_settings.WindowSeconds))
        {
            state.ResetWindow(now);
        }
    }

    private void PruneActiveHumanPoolLocked(DateTimeOffset now, TimeSpan window)
    {
        var cutoff = now - window;
        List<string>? expired = null;
        foreach (var pair in _activeHumanPvpAccounts)
        {
            if (pair.Value < cutoff)
            {
                expired ??= new List<string>();
                expired.Add(pair.Key);
            }
        }

        if (expired == null) return;
        foreach (var key in expired)
        {
            _activeHumanPvpAccounts.Remove(key);
        }
    }

    private static void EvictOldestTimestampLocked(Dictionary<string, DateTimeOffset> map)
    {
        string? oldestKey = null;
        var oldestTime = DateTimeOffset.MaxValue;
        foreach (var pair in map)
        {
            if (pair.Value < oldestTime)
            {
                oldestTime = pair.Value;
                oldestKey = pair.Key;
            }
        }

        if (oldestKey != null)
        {
            map.Remove(oldestKey);
        }
    }

    private static bool IsEconomyInvariantViolated(
        EconomyOperationKind kind,
        long goldDelta,
        int ticketDelta,
        long stardustDelta,
        int packDelta,
        int cardCopyDelta)
    {
        return kind switch
        {
            EconomyOperationKind.TicketPurchase => goldDelta > 0 || ticketDelta <= 0,
            EconomyOperationKind.StardustPurchase => goldDelta > 0 || stardustDelta <= 0,
            EconomyOperationKind.CardPackPurchase => goldDelta > 0 || packDelta <= 0,
            EconomyOperationKind.CardCopyPurchase => goldDelta > 0 || cardCopyDelta <= 0,
            EconomyOperationKind.CardPackOpen => packDelta >= 0 || goldDelta < 0 || cardCopyDelta < 0,
            EconomyOperationKind.CardUpgrade => goldDelta > 0 || stardustDelta > 0 || cardCopyDelta > 0,
            EconomyOperationKind.GiftClaim or EconomyOperationKind.RunRewardClaim or
            EconomyOperationKind.BonusDungeonReward or EconomyOperationKind.DailyDungeonReward =>
                goldDelta < 0 || ticketDelta < 0 || stardustDelta < 0 || packDelta < 0 || cardCopyDelta < 0,
            _ => false
        };
    }

    private string ComputeOpaqueHandle(string normalizedInput)
    {
        var hash = HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(normalizedInput));
        return "acct_" + Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }

    private static void Increment(Dictionary<string, long> map, string key)
    {
        if (map.TryGetValue(key, out var existing))
        {
            map[key] = existing + 1;
        }
        else if (map.Count < 32)
        {
            map[key] = 1;
        }
    }

    private static long GetCount(Dictionary<string, long> map, string key) =>
        map.TryGetValue(key, out var value) ? value : 0;

    private static string SanitizeCode(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        var trimmed = raw.Trim();
        var sb = new StringBuilder(Math.Min(48, trimmed.Length));
        for (var i = 0; i < trimmed.Length && sb.Length < 48; i++)
        {
            var c = trimmed[i];
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
            {
                sb.Append(c);
            }
            else if (c >= 'A' && c <= 'Z')
            {
                sb.Append(char.ToLowerInvariant(c));
            }
            else if (c is ' ' or '.')
            {
                sb.Append('_');
            }
        }

        return sb.Length > 0 ? sb.ToString() : fallback;
    }

    private static string ToSnakeCase(string pascalName)
    {
        if (string.IsNullOrWhiteSpace(pascalName)) return "unknown";
        var sb = new StringBuilder(pascalName.Length + 6);
        for (var i = 0; i < pascalName.Length; i++)
        {
            var c = pascalName[i];
            if (char.IsUpper(c))
            {
                if (i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private sealed class AccountWindowState
    {
        public AccountWindowState(string accountRef, DateTimeOffset now)
        {
            AccountRef = accountRef;
            WindowStartUtc = now;
            LastSeenUtc = now;
        }

        public string AccountRef { get; }
        public DateTimeOffset WindowStartUtc { get; private set; }
        public DateTimeOffset LastSeenUtc { get; set; }
        public bool HasPendingBattleRejections { get; set; }
        public bool BattleRejectionBurstEmittedInWindow { get; set; }
        public bool HasPendingEconomySummary { get; set; }
        public Dictionary<string, long> BattleRejectionsByCategory { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, long> BattleRejectionsByReason { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, long> EconomyCounts { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, Queue<DateTimeOffset>> ActionTimestamps { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, DateTimeOffset> LastAutomationEmitUtc { get; } = new(StringComparer.Ordinal);

        public void ResetWindow(DateTimeOffset now)
        {
            WindowStartUtc = now;
            HasPendingBattleRejections = false;
            BattleRejectionBurstEmittedInWindow = false;
            HasPendingEconomySummary = false;
            BattleRejectionsByCategory.Clear();
            BattleRejectionsByReason.Clear();
            EconomyCounts.Clear();
        }
    }

    private readonly record struct PvpPairMatchEntry(
        DateTimeOffset CompletedUtc,
        bool SideAWon,
        bool SideBWon,
        bool IsDraw,
        bool IsForfeit);

    private sealed class PvpPairWindowState
    {
        public PvpPairWindowState(string sideA, string sideB, DateTimeOffset now)
        {
            SideA = sideA;
            SideB = sideB;
            LastSeenUtc = now;
        }

        public string SideA { get; }
        public string SideB { get; }
        public DateTimeOffset LastSeenUtc { get; set; }
        public DateTimeOffset? LastEmitUtc { get; set; }
        public int LastEmitMatchCount { get; set; }
        public List<PvpPairMatchEntry> Matches { get; } = new();

        public void PruneOlderThan(DateTimeOffset cutoffUtc)
        {
            var removeCount = 0;
            while (removeCount < Matches.Count && Matches[removeCount].CompletedUtc < cutoffUtc)
            {
                removeCount++;
            }

            if (removeCount > 0)
            {
                Matches.RemoveRange(0, removeCount);
            }
        }
    }
}
