using Project333.Runtime.Application.Services;

namespace Project333.PvpServer.BattleSessions;

/// <summary>
/// Bounded concurrency and adaptive CPU budget gate for Lightsail server AI turns.
/// Keeps AI strong under normal load while gracefully trimming search depth/time
/// if many concurrent AI battles happen simultaneously on a low-spec VPS.
/// </summary>
public static class AiConcurrencyGate
{
    private static readonly int MaxConcurrentSearches = Math.Clamp(Environment.ProcessorCount, 2, 4);
    private static readonly SemaphoreSlim Gate = new(MaxConcurrentSearches, MaxConcurrentSearches);
    private static int _queuedCount;
    private static int _runningCount;

    /// <summary>Searches currently waiting for a slot or running.</summary>
    public static int CurrentQueuedCount => Volatile.Read(ref _queuedCount);

    /// <summary>Searches currently holding a slot.</summary>
    public static int CurrentRunningCount => Volatile.Read(ref _runningCount);

    // Note: Gate.Wait() blocks the calling thread-pool thread while all slots are busy. The callers
    // (BattleSession server AI turn) are synchronous today; converting them to WaitAsync is left as follow-up.
    public static T RunWithAdaptiveBudget<T>(Func<AiSearchOptions, T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Interlocked.Increment(ref _queuedCount);
        Gate.Wait();
        Interlocked.Increment(ref _runningCount);
        try
        {
            // Budget tier follows the searches that are still waiting at the moment this one gets its slot.
            // Running searches are excluded: a free slot means no contention, whatever ran before.
            var options = ResolveAdaptiveOptions(CountWaiting(Volatile.Read(ref _queuedCount), Volatile.Read(ref _runningCount)));
            return action(options);
        }
        finally
        {
            Interlocked.Decrement(ref _runningCount);
            Interlocked.Decrement(ref _queuedCount);
            Gate.Release();
        }
    }

    /// <summary>Searches waiting for a slot, given the total in the gate and those holding a slot.</summary>
    public static int CountWaiting(int queuedOrRunning, int running) => Math.Max(0, queuedOrRunning - running);

    public static AiSearchOptions ResolveAdaptiveOptions(int waitingAhead)
    {
        if (waitingAhead >= 5)
        {
            // Peak load protection: ultra-light CPU budget while preserving lethal solver, plan cache, and neural value.
            return new AiSearchOptions
            {
                MaxDepth = 3,
                BeamWidth = 4,
                MaxSimulations = 450,
                MaxMilliseconds = 45,
                EnableLethalSolver = true,
                EnableOpponentReply = false,
                OpponentReplyTopK = 0,
                EnableTurnPlanCache = true,
                UseSingleSampleForDeterministic = true,
                UseEnhancedEvaluation = true,
                NeuralValueWeight = 95.0,
                NeuralReplyValueWeight = 0.0,
                UseNeuralPolicyOrdering = true,
                UseDynamicPhaseNeuralBlend = false
            };
        }

        if (waitingAhead >= 2)
        {
            // Moderate load: balanced 2-Ply reply + blunder guard + neural hybrid value/policy.
            return new AiSearchOptions
            {
                MaxDepth = 4,
                BeamWidth = 5,
                MaxSimulations = 800,
                MaxMilliseconds = 80,
                EnableLethalSolver = true,
                EnableOpponentReply = true,
                OpponentReplyTopK = 3,
                EnableTurnPlanCache = true,
                UseSingleSampleForDeterministic = true,
                UseEnhancedEvaluation = true,
                OpponentReplyBlunderThreshold = 25.0,
                OpponentReplyWeight = 0.35,
                NeuralValueWeight = 130.0,
                NeuralReplyValueWeight = 50.0,
                UseNeuralPolicyOrdering = true,
                UseDynamicPhaseNeuralBlend = false
            };
        }

        // Normal load: full Phase-2 Neural Hybrid planner (5-ply x 6-beam + Depth-8 Lethal + 2-Ply Blunder/Neural Minimax).
        return new AiSearchOptions
        {
            MaxDepth = 5,
            BeamWidth = 6,
            MaxSimulations = 1600,
            MaxMilliseconds = 140,
            EnableLethalSolver = true,
            EnableOpponentReply = true,
            OpponentReplyTopK = 6,
            EnableTurnPlanCache = true,
            UseSingleSampleForDeterministic = true,
            UseEnhancedEvaluation = true,
            OpponentReplyBlunderThreshold = 25.0,
            OpponentReplyWeight = 0.40,
            NeuralValueWeight = 160.0,
            NeuralReplyValueWeight = 65.0,
            UseNeuralPolicyOrdering = true,
            UseDynamicPhaseNeuralBlend = false
        };
    }
}
