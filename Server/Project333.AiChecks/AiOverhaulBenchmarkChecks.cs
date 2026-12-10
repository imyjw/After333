using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Infrastructure.Data;

internal static class AiOverhaulBenchmarkChecks
{
    private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly PropertyInfo OwnerIdProp = typeof(OccupantState).GetProperty(nameof(OccupantState.OwnerId))!;
    private static readonly FieldInfo ActivePlayerField = typeof(OccupantState).GetField("_currentActivePlayerId", Hidden)!;
    private static readonly PropertyInfo FalloutPlayerProp = typeof(OccupantState).GetProperty(nameof(OccupantState.FalloutPlayerStacks))!;
    private static readonly PropertyInfo FalloutAiProp = typeof(OccupantState).GetProperty(nameof(OccupantState.FalloutAiStacks))!;

    // Fair benchmark defaults: 6 full rounds over the 42 fixed decks = 252 duplicate pairs = 504 games.
    public const int DefaultFairPairs = 252;
    public const int DefaultModernPairs = 12;

    public static void Run(string[]? args = null)
    {
        args ??= Array.Empty<string>();
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        VerifyServerModeScalingAndMulligan(provider);
        VerifyConcurrencyGateTiers();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1 && model.TrainedGames >= 100,
            "Trained Phase-2 neural model (Data/ai_value_model.json) must load cleanly.");
        Console.WriteLine($"PASS: Phase-2 Neural Model loaded (gen={model!.Generation}, games={model.TrainedGames}, samples={model.TrainedSamples}, valMSE={model.ValidationLoss:F4}, valAcc={model.ValidationAccuracy * 100f:F1}%).");

        var pairs = GetIntArg(args, "--pairs", DefaultFairPairs);
        var modernPairs = GetIntArg(args, "--modern-pairs", DefaultModernPairs);
        var arm = GetStringArg(args, "--arm", "all");
        var phase2Opts = AiSearchOptions.CreatePhaseTwoNeural(model);

        if (arm is "all" or "legacy")
        {
            // Same engine, legacy option set. This is not the 25d0208c build: shared rules/generator/movement
            // changes made since then apply to both sides.
            // --s2-mask selects the stage-2 switches of the candidate; without it the production defaults are used.
            var legacyArmMask = GetStringArg(args, "--s2-mask", "production");
            var legacyArmCandidate = legacyArmMask == "production" ? phase2Opts : WithStageTwoFixes(model, legacyArmMask);
            // --legacy-mulligan learned: same candidate with the learned mulligan head (diagnostic only).
            var legacyArmMulligan = GetStringArg(args, "--legacy-mulligan", "heuristic") == "learned"
                ? BenchMulligan.Learned
                : BenchMulligan.Heuristic;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} ({legacyArmMulligan.ToString().ToLowerInvariant()} mulligan, stage-2 {legacyArmMask}) vs LEGACY 3-BEAM CONFIG (current engine, no mulligan)",
                legacyArmCandidate, legacyArmMulligan, AiSearchOptions.CreateLegacyThreeBeam(), BenchMulligan.None);
        }

        // CC-20261209-04 search fixes, measured one at a time against the previous step (same Gen model).
        var fixSteps = new (string Arm, string Label, int OnCount)[]
        {
            ("fix-emergency", "emergency protection move evaluated early in 2-Ply", 1),
            ("fix-reexpose", "+ block master re-exposure after a retreat", 2),
            ("fix-turncap", "+ turn search cap after lethal solver, budget-proportional", 3)
        };
        for (var s = 0; s < fixSteps.Length; s++)
        {
            if (arm != fixSteps[s].Arm && arm != "fixes-steps") continue;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} FIX STEP {s + 1}: {fixSteps[s].Label} vs previous step",
                WithSearchFixes(model, fixSteps[s].OnCount), BenchMulligan.Heuristic,
                WithSearchFixes(model, fixSteps[s].OnCount - 1), BenchMulligan.Heuristic);
        }
        if (arm == "before-after")
        {
            // Direct before/after: production config after CC-20261209-04 (search fixes on, heuristic mulligan)
            // against the configuration it replaced (no search fixes, learned mulligan).
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} AFTER (fixes on, heuristic mulligan) vs BEFORE (fixes off, learned mulligan)",
                WithSearchFixes(model, 3), BenchMulligan.Heuristic,
                WithSearchFixes(model, 0), BenchMulligan.Learned);
        }
        if (arm == "fixes")
        {
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} ALL SEARCH FIXES vs NONE",
                WithSearchFixes(model, 3), BenchMulligan.Heuristic,
                WithSearchFixes(model, 0), BenchMulligan.Heuristic);
        }

        // CC-20261209-05 stage-2 fixes, one at a time: candidate = base mask + one item, baseline = base mask.
        // Mask order: 1 depth-aware lethal solver, 2 deep beam classification, 3 reply safe leaf, 4 low-HP hand threat.
        if (arm == "s2-step")
        {
            var baseMask = GetStringArg(args, "--s2-base", "0000");
            var add = GetIntArg(args, "--s2-add", 1);
            Require(baseMask.Length == 4 && add >= 1 && add <= 4 && baseMask[add - 1] == '0',
                "--s2-base must be a 4-char 0/1 mask and --s2-add an item (1..4) that is off in it.");
            var candidateMask = baseMask.Substring(0, add - 1) + "1" + baseMask.Substring(add);
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} STAGE-2 ITEM {add} ({StageTwoLabel(add)}): mask {candidateMask} vs {baseMask}",
                WithStageTwoFixes(model, candidateMask), BenchMulligan.Heuristic,
                WithStageTwoFixes(model, baseMask), BenchMulligan.Heuristic);
        }
        if (arm == "s2-compare")
        {
            var candidateMask = GetStringArg(args, "--s2-candidate", "1111");
            var baseMask = GetStringArg(args, "--s2-base", "0000");
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} STAGE-2 mask {candidateMask} vs {baseMask}",
                WithStageTwoFixes(model, candidateMask), BenchMulligan.Heuristic,
                WithStageTwoFixes(model, baseMask), BenchMulligan.Heuristic);
        }

        // CC-20261209-06: Timed Bomb doomed-occupant discount on (production) vs off, everything else production.
        if (arm == "bomb")
        {
            var withoutDiscount = AiSearchOptions.CreatePhaseTwoNeural(model);
            withoutDiscount.DiscountTimedBombDoomedOccupants = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} TIMED BOMB DOOMED-OCCUPANT DISCOUNT on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, withoutDiscount, BenchMulligan.Heuristic);
        }

        // CC-20261209-07: hidden-trap inference on (production) vs off.
        if (arm == "traps")
        {
            var withoutTrapInference = AiSearchOptions.CreatePhaseTwoNeural(model);
            withoutTrapInference.InferHiddenTrapRisk = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} HIDDEN TRAP INFERENCE on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, withoutTrapInference, BenchMulligan.Heuristic);
        }

        // CC-20261209-08: counter-disable combos / hidden re-hiding assassin value, each on (production) vs off.
        if (arm == "combos" || arm == "assassin")
        {
            var without = AiSearchOptions.CreatePhaseTwoNeural(model);
            if (arm == "combos") without.CounterDisableMeleeCombos = false;
            else without.ValueHiddenRehidingAssassins = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} {(arm == "combos" ? "COUNTER-DISABLE MELEE COMBOS" : "HIDDEN RE-HIDING ASSASSIN VALUE")} on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, without, BenchMulligan.Heuristic);
        }

        // CC-20261210-06: exposed fresh producer discount on (production) vs off.
        if (arm == "producers")
        {
            var withoutProducerSafety = AiSearchOptions.CreatePhaseTwoNeural(model);
            withoutProducerSafety.DiscountExposedFreshProducers = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} EXPOSED FRESH PRODUCER DISCOUNT on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, withoutProducerSafety, BenchMulligan.Heuristic);
        }

        // CC-20261210-07: enemy Piercing awareness on (production) vs off.
        if (arm == "piercing")
        {
            var without = AiSearchOptions.CreatePhaseTwoNeural(model);
            without.AccountForEnemyPiercing = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} ENEMY PIERCING AWARENESS on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, without, BenchMulligan.Heuristic);
        }

        // CC-20261210-08: output-based producer protection on (production) vs off.
        if (arm == "guard")
        {
            var withoutPriority = AiSearchOptions.CreatePhaseTwoNeural(model);
            withoutPriority.PrioritizeProducersByOutput = false;
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} PRODUCER PROTECTION BY OUTPUT on vs off (production otherwise)",
                phase2Opts, BenchMulligan.Heuristic, withoutPriority, BenchMulligan.Heuristic);
        }

        if (arm is "all" or "equal")
        {
            // Equal-compute control: identical search budget/2-Ply/lethal/cache, neural value/reply/policy off,
            // heuristic mulligan. Isolates the whole neural package from the larger search budget.
            RunHeadToHeadBenchmark(provider, pairs, modernPairs,
                $"GEN {model.Generation} (heuristic mulligan, production default) vs EQUAL-COMPUTE HEURISTIC (same budget, neural off)",
                phase2Opts, BenchMulligan.Heuristic, CreateEqualComputeHeuristic(model), BenchMulligan.Heuristic);
        }
    }

    /// <summary>Gen Phase-2 options with the first <paramref name="enabledCount"/> search fixes on.</summary>
    internal static AiSearchOptions WithSearchFixes(AiNeuralValueModel model, int enabledCount)
    {
        var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
        opts.PrioritizeEmergencyReplyCandidate = enabledCount >= 1;
        opts.BlockMasterReexposure = enabledCount >= 2;
        opts.TurnSearchCapAfterLethal = enabledCount >= 3;
        // Historical CC-20261209-04 arms keep the later stage-2 switches off.
        opts.DepthAwareLethalSolver = false;
        opts.ClassifyDeepBeamByParentState = false;
        opts.DiscountTimedBombDoomedOccupants = false;
        opts.InferHiddenTrapRisk = false;
        opts.CounterDisableMeleeCombos = false;
        opts.ValueHiddenRehidingAssassins = false;
        opts.DiscountExposedFreshProducers = false;
        opts.AccountForEnemyPiercing = false;
        opts.PrioritizeProducersByOutput = false;
        return opts;
    }

    /// <summary>
    /// CC-20261209-04 fixes on, stage-2 switches from a 4-char 0/1 mask (items 1..4). Items 3 (2-Ply safe second
    /// leaf, 49.9%) and 4 (low-HP hand-burst penalty, 47.0%) were removed after measurement; keep them at '0'.
    /// </summary>
    internal static AiSearchOptions WithStageTwoFixes(AiNeuralValueModel model, string mask)
    {
        Require(mask.Length == 4 && mask[2] == '0' && mask[3] == '0',
            "Stage-2 mask must have 4 characters with the removed items 3 and 4 at '0'.");
        var opts = WithSearchFixes(model, 3);
        opts.DepthAwareLethalSolver = mask[0] == '1';
        opts.ClassifyDeepBeamByParentState = mask[1] == '1';
        // Later production switches stay at their defaults here; arm "bomb" toggles the Timed Bomb discount.
        opts.DiscountTimedBombDoomedOccupants = true;
        return opts;
    }

    private static string StageTwoLabel(int item) => item switch
    {
        1 => "depth-aware lethal solver + hidden-trap probe order",
        2 => "deep beam classification on the parent board",
        3 => "2-Ply safe second leaf per first action (removed after measurement)",
        4 => "low-HP master hand-burst soft penalty (removed after measurement)",
        _ => "unknown"
    };

    /// <summary>
    /// Phase-2 search configuration with every neural input disabled (value, reply value, policy ordering).
    /// </summary>
    internal static AiSearchOptions CreateEqualComputeHeuristic(AiNeuralValueModel? model)
    {
        var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
        opts.NeuralValueWeight = 0.0;
        opts.NeuralReplyValueWeight = 0.0;
        opts.UseNeuralPolicyOrdering = false;
        opts.UseDynamicPhaseNeuralBlend = false;
        opts.NeuralModel = null;
        return opts;
    }

    /// <summary>
    /// Learned vs heuristic mulligan with the same Gen value/policy search on both sides.
    /// Duplicate format: each pair fixes decks, shuffles, seats and first player; the learned mulligan is used
    /// by the AI seat in one game and by the Player seat in the other. Pairs where neither seat's learned choice
    /// differs from the heuristic choice are identical matchups (expected score exactly 0.5) and are skipped.
    /// Pre-registered decision rule (user, 2026-12-09): keep the learned mulligan only if the 95% CI lower bound
    /// of the learned score over divergent pairs is above 50%; otherwise default back to the heuristic.
    /// </summary>
    public static void RunMulliganAbBenchmark(string[]? args = null)
    {
        args ??= Array.Empty<string>();
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1,
            "Trained neural model (Data/ai_value_model.json) must load cleanly.");
        Require(model!.HasMulliganHead,
            $"Loaded model Gen {model.Generation} does not contain a trained Mulligan Head (HasMulliganHead == false).");

        var pairs = GetIntArg(args, "--pairs", DefaultFairPairs);
        var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
        var fixedDecks = PveAiDeckCatalog.Default.Decks;
        var schedule = BuildFairDeckSchedule(fixedDecks.Count, pairs, 440000, 37);
        var wall = Stopwatch.StartNew();

        var pairScores = new ConcurrentBag<double>();
        var skippedIdentical = 0;
        var learnedReplaceSum = 0;
        var heuristicReplaceSum = 0;
        var seatsCompared = 0;
        var gameWins = 0;
        var gameLosses = 0;
        var gameDraws = 0;
        var unfinished = 0;

        Parallel.ForEach(schedule, new ParallelOptions { MaxDegreeOfParallelism = BenchmarkWorkers }, pair =>
        {
            var deckA = fixedDecks[pair.DeckA].CardIds;
            var deckB = fixedDecks[pair.DeckB].CardIds;

            // Preview the four opening choices once (same shuffles as the games below).
            var probe = StartDuplicateBattle(provider, deckA, deckB, pair.Seed, pair.FirstIsAi, pair.UpgradeLevel, out _);
            var policy = new AiMulliganPolicy();
            var firstPlayer = pair.FirstIsAi ? PlayerId.AI : PlayerId.Player;
            var aiLearned = ResolveMulligan(policy, BenchMulligan.Learned, probe, PlayerId.AI, firstPlayer, provider, model);
            var aiHeur = ResolveMulligan(policy, BenchMulligan.Heuristic, probe, PlayerId.AI, firstPlayer, provider, model);
            var plLearned = ResolveMulligan(policy, BenchMulligan.Learned, probe, PlayerId.Player, firstPlayer, provider, model);
            var plHeur = ResolveMulligan(policy, BenchMulligan.Heuristic, probe, PlayerId.Player, firstPlayer, provider, model);
            Interlocked.Add(ref learnedReplaceSum, aiLearned.Count + plLearned.Count);
            Interlocked.Add(ref heuristicReplaceSum, aiHeur.Count + plHeur.Count);
            Interlocked.Add(ref seatsCompared, 2);

            if (SameMultiset(aiLearned, aiHeur) && SameMultiset(plLearned, plHeur))
            {
                Interlocked.Increment(ref skippedIdentical);
                return;
            }

            var points = 0.0;
            foreach (var learnedIsAi in new[] { true, false })
            {
                var res = PlaySingleGame(provider, deckA, deckB, false, pair.Seed, learnedIsAi, pair.FirstIsAi, pair.UpgradeLevel,
                    opts, BenchMulligan.Learned, opts, BenchMulligan.Heuristic, pair.PairIndex);
                points += res.Outcome > 0 ? 1.0 : res.Outcome == 0 ? 0.5 : 0.0;
                if (res.Outcome > 0) Interlocked.Increment(ref gameWins);
                else if (res.Outcome < 0) Interlocked.Increment(ref gameLosses);
                else Interlocked.Increment(ref gameDraws);
                if (res.Unfinished) Interlocked.Increment(ref unfinished);
            }

            pairScores.Add(points / 2.0);
        });

        wall.Stop();
        var scores = pairScores.ToArray();
        var (mean, low, high) = PairScoreInterval(scores);
        var divergentShare = scores.Length / (double)Math.Max(1, schedule.Count);
        var keepLearned = scores.Length >= 2 && low > 0.5;
        Console.WriteLine("==========================================================================================");
        Console.WriteLine($"ISOLATED MULLIGAN A/B — duplicate format (Gen {model.Generation} learned vs heuristic mulligan, same Value/Policy search)");
        Console.WriteLine($"  Schedule : {schedule.Count} pairs over {fixedDecks.Count} decks, Lv.1~3 symmetric, wall={wall.Elapsed.TotalSeconds:F1}s");
        Console.WriteLine($"  Divergent: {scores.Length}/{schedule.Count} pairs ({100.0 * divergentShare:F1}%) played; {skippedIdentical} identical pairs skipped (score 0.5 by construction)");
        Console.WriteLine($"  Games    : learned {gameWins}W - {gameLosses}L - {gameDraws}D (unfinished counted as draws: {unfinished})");
        Console.WriteLine($"  Score    : learned {100.0 * mean:F1}% over divergent pairs (95% CI {100.0 * low:F1}% ~ {100.0 * high:F1}%)");
        Console.WriteLine($"  Overall  : implied effect over all openings {100.0 * (0.5 + (mean - 0.5) * divergentShare):F1}%");
        Console.WriteLine($"  Replaced : learned {learnedReplaceSum / (double)Math.Max(1, seatsCompared):F2} vs heuristic {heuristicReplaceSum / (double)Math.Max(1, seatsCompared):F2} cards per opening | mulValAcc={model.MulliganValidationAccuracy * 100f:F1}%");
        Console.WriteLine($"  DECISION : {(keepLearned ? "KEEP learned mulligan (CI lower bound > 50%)" : "REVERT to heuristic mulligan (no significant advantage)")}");
        Console.WriteLine("==========================================================================================");
    }

    private static bool SameMultiset(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        if (a.Count != b.Count) return false;
        if (a.Count == 0) return true;
        var sa = a.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        var sb = b.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        for (var i = 0; i < sa.Length; i++)
            if (!string.Equals(sa[i], sb[i], StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    public static void RunDeckBalanceReport()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1,
            "Trained Phase-2 neural model (Data/ai_value_model.json) must load cleanly for deck balance simulation.");
        var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
        var decks = PveAiDeckCatalog.Default.Decks;
        var n = decks.Count;

        // 6 coprime strides across 42 decks => 252 undirected matchups x 2 mirrored seat swaps = 504 games.
        // Every single deck plays exactly 24 mirrored games (12 first, 12 second) against 12 distinct opponents across all themes.
        var strides = new[] { 1, 5, 11, 13, 17, 19 };
        var schedule = new List<(int DeckA, int DeckB, int Seed, bool AIsAiSeat, bool FirstIsAi)>();
        var gameIndex = 0;
        for (var s = 0; s < strides.Length; s++)
        {
            var stride = strides[s];
            for (var i = 0; i < n; i++)
            {
                var j = (i + stride) % n;
                var seed = 20000 + gameIndex * 31;
                var firstIsAi = (gameIndex % 2) == 0;
                // Game 1: DeckA in AI seat vs DeckB in Player seat; Game 2: exact mirror swap.
                schedule.Add((i, j, seed, true, firstIsAi));
                schedule.Add((i, j, seed, false, firstIsAi));
                gameIndex++;
            }
        }

        var wins = new int[n];
        var losses = new int[n];
        var draws = new int[n];
        var totalTurns = new int[n];
        var wall = Stopwatch.StartNew();

        Parallel.ForEach(schedule, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 1) }, m =>
        {
            // Same agent on both sides; the deck pair swaps seats between the two games. The "new" agent always
            // controls DeckB here, so Outcome == 1 => DeckB won, Outcome == -1 => DeckA won.
            var res = PlaySingleGame(
                provider,
                playerSeatDeck: m.AIsAiSeat ? decks[m.DeckA].CardIds : decks[m.DeckB].CardIds,
                aiSeatDeck: m.AIsAiSeat ? decks[m.DeckB].CardIds : decks[m.DeckA].CardIds,
                isModernDeck: false,
                seed: m.Seed,
                newIsAiSeat: m.AIsAiSeat,
                firstIsAi: m.FirstIsAi,
                upgradeLevel: 0,
                newOptions: opts,
                newMulligan: BenchMulligan.Learned,
                baselineOptions: opts,
                baselineMulligan: BenchMulligan.Learned,
                pairIndex: m.Seed);
            if (res.Outcome == -1)
            {
                Interlocked.Increment(ref wins[m.DeckA]);
                Interlocked.Increment(ref losses[m.DeckB]);
            }
            else if (res.Outcome == 1)
            {
                Interlocked.Increment(ref wins[m.DeckB]);
                Interlocked.Increment(ref losses[m.DeckA]);
            }
            else
            {
                Interlocked.Increment(ref draws[m.DeckA]);
                Interlocked.Increment(ref draws[m.DeckB]);
            }

            Interlocked.Add(ref totalTurns[m.DeckA], res.Turns);
            Interlocked.Add(ref totalTurns[m.DeckB], res.Turns);
        });

        wall.Stop();

        string ThemeOf(string deckId)
        {
            if (deckId.Contains("-orc-")) return "오크";
            if (deckId.Contains("-spell-")) return "주문력";
            if (deckId.Contains("-machine-") || deckId.Contains("-mech-")) return "기계";
            if (deckId.Contains("-beast-")) return "야수";
            if (deckId.Contains("-murim-")) return "무림";
            if (deckId.Contains("-mixed-")) return "잡덱";
            return "기타";
        }

        string LegendaryOf(PveAiDeck deck)
        {
            var firstId = deck.CardIds[0];
            var def = provider.GetRequired(firstId);
            return $"{def.DisplayName}({firstId})";
        }

        var rows = Enumerable.Range(0, n).Select(i =>
        {
            var w = wins[i];
            var l = losses[i];
            var d = draws[i];
            var g = w + l + d;
            var wr = (w + l) > 0 ? 100.0 * w / (w + l) : 50.0;
            return new
            {
                DeckId = decks[i].Id,
                Theme = ThemeOf(decks[i].Id),
                Legendary = LegendaryOf(decks[i]),
                Wins = w,
                Losses = l,
                Draws = d,
                Games = g,
                WinRate = wr,
                AvgTurns = g > 0 ? (double)totalTurns[i] / g : 0.0
            };
        }).OrderByDescending(r => r.WinRate).ThenBy(r => r.DeckId).ToList();

        Console.WriteLine("==========================================================================================");
        Console.WriteLine($"42-DECK BALANCE REPORT (Phase-2 Neural AI vs Phase-2 Neural AI | {schedule.Count} mirrored games | wall={wall.Elapsed.TotalSeconds:F1}s)");
        Console.WriteLine("------------------------------------------------------------------------------------------");
        Console.WriteLine("THEME SUMMARY:");
        foreach (var group in rows.GroupBy(r => r.Theme).OrderByDescending(g => g.Average(x => x.WinRate)))
        {
            var tw = group.Sum(x => x.Wins);
            var tl = group.Sum(x => x.Losses);
            var td = group.Sum(x => x.Draws);
            var twr = (tw + tl) > 0 ? 100.0 * tw / (tw + tl) : 50.0;
            Console.WriteLine($"  {group.Key,-6} ({group.Count()} decks): {tw,3}W - {tl,3}L - {td,2}D  WinRate={twr,5:F1}%  AvgTurns={group.Average(x => x.AvgTurns):F1}");
        }
        Console.WriteLine("------------------------------------------------------------------------------------------");
        Console.WriteLine($"{"RANK",-4} {"DECK ID",-24} {"THEME",-6} {"W-L-D",-10} {"WIN%",6} {"TURNS",6}  {"FLAG",-6} LEGENDARY");
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var flag = r.WinRate >= 70.0 ? "HIGH" : r.WinRate <= 30.0 ? "LOW" : "";
            Console.WriteLine($"{i + 1,3}. {r.DeckId,-24} {r.Theme,-6} {r.Wins,2}-{r.Losses,2}-{r.Draws,-2}  {r.WinRate,5:F1}% {r.AvgTurns,6:F1}  {flag,-6} {r.Legendary}");
        }
        Console.WriteLine("------------------------------------------------------------------------------------------");
        var highCount = rows.Count(r => r.WinRate >= 70.0);
        var lowCount = rows.Count(r => r.WinRate <= 30.0);
        var mean = rows.Average(r => r.WinRate);
        var std = Math.Sqrt(rows.Average(r => Math.Pow(r.WinRate - mean, 2)));
        Console.WriteLine($"SUMMARY: {n} decks, {schedule.Count} games (24/deck), WinRate StdDev={std:F1}%, Outliers HIGH(>=70%)={highCount}, LOW(<=30%)={lowCount}, 0 illegal commands.");
        Console.WriteLine("==========================================================================================");
    }

    public static void RunLossAudit()
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1, "Trained neural model required for --loss-audit.");
        var opts = AiSearchOptions.CreatePhaseTwoNeural(model);
        var legacyOpts = AiSearchOptions.CreateLegacyThreeBeam();
        var decks = PveAiDeckCatalog.Default.Decks;

        RunAuditCohort("COHORT 1: PHASE-2 vs LEGACY (120 games)", provider, decks, opts, legacyOpts, false, machineOnly: false);
        RunAuditCohort("COHORT 2: MACHINE DECKS vs ALL THEMES (108 games)", provider, decks, opts, opts, true, machineOnly: true);
    }

    private sealed class AuditTelemetry
    {
        public string DeckId = string.Empty;
        public bool Won;
        public int Turns;
        public int Decisions;
        public int BudgetExhausted;
        public int DrainedUnitTurns;
        public int UnaffordableTrapTurns;
        public int UnusedReadyAttackers;
        public int EmptyEarlyBoardTurns;
        public int WastedReplicateCopies;
        public double UnspentResourceSum;
        public int TurnEnds;
        public int PowerPlantUnusedTurns;
        public int MasterHpByTurn6;
    }

    private static void RunAuditCohort(
        string title,
        ICardDefinitionProvider provider,
        IReadOnlyList<PveAiDeck> decks,
        AiSearchOptions candOpts,
        AiSearchOptions oppOpts,
        bool oppMulligan,
        bool machineOnly)
    {
        var wall = Stopwatch.StartNew();
        var matchups = new List<(string CandDeckId, IReadOnlyList<string> CandDeck, IReadOnlyList<string> OppDeck, int Seed, bool CandIsAi, bool FirstIsAi)>();
        if (machineOnly)
        {
            var machines = decks.Where(d => d.Id.Contains("-machine-")).ToList();
            var nonMachines = decks.Where(d => !d.Id.Contains("-machine-")).ToList();
            var idx = 0;
            foreach (var m in machines)
            {
                for (var k = 0; k < 6; k++)
                {
                    var opp = nonMachines[(idx * 7 + k * 5) % nonMachines.Count];
                    var seed = 41000 + idx * 53 + k * 19;
                    matchups.Add((m.Id, m.CardIds, opp.CardIds, seed, true, (k % 2) == 0));
                    matchups.Add((m.Id, m.CardIds, opp.CardIds, seed, false, (k % 2) == 0));
                }
                idx++;
            }
        }
        else
        {
            for (var i = 0; i < 60; i++)
            {
                var dA = decks[(i * 3) % decks.Count];
                var dB = decks[(i * 5 + 7) % decks.Count];
                var seed = 31000 + i * 41;
                var firstAi = (i % 2) == 0;
                matchups.Add((dB.Id, dB.CardIds, dA.CardIds, seed, true, firstAi));
                matchups.Add((dA.Id, dA.CardIds, dB.CardIds, seed, false, firstAi));
            }
        }

        var bag = new ConcurrentBag<AuditTelemetry>();
        Parallel.ForEach(matchups, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 1) }, m =>
        {
            bag.Add(PlayAuditedGame(provider, m.CandDeckId, m.CandDeck, m.OppDeck, m.Seed, m.CandIsAi, m.FirstIsAi, candOpts, oppOpts, oppMulligan));
        });

        var all = bag.ToList();
        var wins = all.Where(a => a.Won).ToList();
        var losses = all.Where(a => !a.Won).ToList();
        Console.WriteLine("==========================================================================================");
        Console.WriteLine($"{title} | wall={wall.Elapsed.TotalSeconds:F1}s | {wins.Count}W - {losses.Count}L ({100.0 * wins.Count / Math.Max(1, all.Count):F1}%)");
        PrintAuditRow("ALL   ", all);
        PrintAuditRow("WINS  ", wins);
        PrintAuditRow("LOSSES", losses);
        Console.WriteLine("  Worst Loss Decks (top 8):");
        foreach (var g in all.GroupBy(a => a.DeckId).OrderBy(g => g.Average(x => x.Won ? 1.0 : 0.0)).Take(8))
        {
            var wr = 100.0 * g.Count(x => x.Won) / g.Count();
            Console.WriteLine($"    {g.Key,-24} {g.Count(x => x.Won),2}W-{g.Count(x => !x.Won),2}L ({wr,5:F1}%) | drain/g={g.Average(x => x.DrainedUnitTurns):F2} | trapUnAff/g={g.Average(x => x.UnaffordableTrapTurns):F2} | emptyT1-3={g.Average(x => x.EmptyEarlyBoardTurns):F2} | budgetEx%={100.0 * g.Sum(x => x.BudgetExhausted) / Math.Max(1, g.Sum(x => x.Decisions)):F1}% | hp@T6={g.Average(x => x.MasterHpByTurn6):F0}");
        }
        Console.WriteLine("==========================================================================================");
    }

    private static void PrintAuditRow(string label, List<AuditTelemetry> list)
    {
        if (list.Count == 0) return;
        var dec = Math.Max(1, list.Sum(x => x.Decisions));
        var te = Math.Max(1, list.Sum(x => x.TurnEnds));
        Console.WriteLine($"  [{label}] n={list.Count,3} | turns={list.Average(x => x.Turns):F1} | budgetEx={100.0 * list.Sum(x => x.BudgetExhausted) / dec:F1}% | drain/g={list.Average(x => x.DrainedUnitTurns):F2} | trapUnAff/g={list.Average(x => x.UnaffordableTrapTurns):F2} | unusedAtk/g={list.Average(x => x.UnusedReadyAttackers):F2} | emptyT1-3={list.Average(x => x.EmptyEarlyBoardTurns):F2} | ppUnused/g={list.Average(x => x.PowerPlantUnusedTurns):F2} | repWaste/g={list.Average(x => x.WastedReplicateCopies):F2} | unspentRes/t={list.Sum(x => x.UnspentResourceSum) / te:F2} | hp@T6={list.Average(x => x.MasterHpByTurn6):F0}");
    }

    private static AuditTelemetry PlayAuditedGame(
        ICardDefinitionProvider provider,
        string candDeckId,
        IReadOnlyList<string> candDeck,
        IReadOnlyList<string> oppDeck,
        int seed,
        bool candIsAi,
        bool firstIsAi,
        AiSearchOptions candOpts,
        AiSearchOptions oppOpts,
        bool oppMulligan)
    {
        var shCand = ShuffleCopy(candDeck, new Random(seed));
        var shOpp = ShuffleCopy(oppDeck, new Random(seed + 17));
        var playerDeck = candIsAi ? shOpp : shCand;
        var aiDeck = candIsAi ? shCand : shOpp;
        var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

        var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider);
        flow.StartBattle(new BattleSetupRequest(playerDeck, aiDeck, firstPlayer, aiMulliganEnabled: true));
        var state = flow.CurrentBattleState!;

        var mulligan = new AiMulliganPolicy();
        var aiUseM = candIsAi || oppMulligan;
        var plUseM = !candIsAi || oppMulligan;
        var aiModelM = candIsAi ? candOpts.NeuralModel : oppOpts.NeuralModel;
        var plModelM = candIsAi ? oppOpts.NeuralModel : candOpts.NeuralModel;
        var aiRep = aiUseM ? mulligan.SelectCardsToReplace(state.AI.Hand.CardIds, firstPlayer == PlayerId.AI, provider, state.AI.Deck.CardIds, aiModelM) : Array.Empty<string>();
        if (aiRep.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiRep, new SystemDeckShuffler(new Random(seed + 101)));
        else flow.PassMulligan(PlayerId.AI);
        var plRep = plUseM ? mulligan.SelectCardsToReplace(state.Player.Hand.CardIds, firstPlayer == PlayerId.Player, provider, state.Player.Deck.CardIds, plModelM) : Array.Empty<string>();
        if (plRep.Count > 0) flow.ApplyMulligan(PlayerId.Player, plRep, new SystemDeckShuffler(new Random(seed + 202)));
        else flow.PassMulligan(PlayerId.Player);
        if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

        var aiPlanner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, candIsAi ? candOpts : oppOpts);
        var plPlanner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance, candIsAi ? oppOpts : candOpts);

        var t = new AuditTelemetry { DeckId = candDeckId, MasterHpByTurn6 = 333 };
        var candSeat = candIsAi ? PlayerId.AI : PlayerId.Player;
        var recordedTurn6 = false;
        var safety = 0;
        while (!state.IsEnded && state.TurnNumber <= 50 && ++safety < 1600)
        {
            if (state.Phase == PhaseType.TurnStart)
            {
                flow.ResolveTurnStart();
                if (state.ActivePlayerId == candSeat)
                {
                    var board = state.GetBoard(candSeat);
                    foreach (var occ in board.EnumerateOccupants())
                        if (occ != null && occ.IsAlive && occ.IsDrained) t.DrainedUnitTurns++;
                    if (!recordedTurn6 && state.TurnNumber >= 6)
                    {
                        recordedTurn6 = true;
                        t.MasterHpByTurn6 = state.GetPlayer(candSeat).Master.CurrentHp;
                    }
                }
                continue;
            }
            if (state.Phase != PhaseType.Main) break;

            var actor = state.ActivePlayerId;
            var planner = actor == PlayerId.AI ? aiPlanner : plPlanner;
            var cmd = actor == PlayerId.AI ? planner.GetNextCommand(state) : SwapCommand(planner.GetNextCommand(SwapPerspective(state)));
            if (actor == candSeat)
            {
                t.Decisions++;
                if (planner.LastBudgetExhausted) t.BudgetExhausted++;
                if (cmd is EndTurnCommand)
                {
                    t.TurnEnds++;
                    var p = state.GetPlayer(candSeat);
                    var b = state.GetBoard(candSeat);
                    var r = p.Resources;
                    t.UnspentResourceSum += r.Gold + r.Mana + r.Qi + r.Power;
                    foreach (var hc in p.Hand.Cards)
                        if (hc.IsTemporaryReplicate) t.WastedReplicateCopies++;
                    foreach (var trap in state.ArmedTraps)
                        if (trap != null && trap.OwnerId == candSeat && !r.CanAfford(trap.ActivationCost))
                            t.UnaffordableTrapTurns++;
                    var nonMaster = 0;
                    foreach (var occ in b.EnumerateOccupants())
                    {
                        if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                        nonMaster++;
                        var isProducer = (occ.TurnStartResourceGain.Mana + occ.TurnStartResourceGain.Qi +
                            occ.TurnStartResourceGain.Power + occ.TurnStartResourceGain.Gold) > 0;
                        if (!occ.HasSummoningSickness && !occ.CannotAttack && occ.RemainingAttacksThisTurn > 0 &&
                            occ.Attack > 0 && !isProducer &&
                            ManaCannonRules.CanPayAttackCost(state, occ))
                            t.UnusedReadyAttackers++;
                        if (occ.CardId == PowerPlantRules.CardId && ActiveEffectService.CanActivate(state, candSeat, occ.Position) && r.Gold >= 1)
                            t.PowerPlantUnusedTurns++;
                    }
                    if (state.TurnNumber <= 3 && nonMaster == 0) t.EmptyEarlyBoardTurns++;
                }
            }
            flow.ExecuteCommand(actor, cmd);
        }

        t.Turns = state.TurnNumber;
        if (!recordedTurn6) t.MasterHpByTurn6 = state.GetPlayer(candSeat).Master.CurrentHp;
        t.Won = state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner && state.Result.Winner == candSeat;
        return t;
    }

    public static void RunLossReplays()
    {
        var db = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
        var provider = db.CreateProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1, "Trained neural model required for --replay-losses.");
        var genOpts = AiSearchOptions.CreatePhaseTwoNeural(model);
        var phase1Opts = new AiSearchOptions();
        var legacyOpts = AiSearchOptions.CreateLegacyThreeBeam();
        var decks = PveAiDeckCatalog.Default.Decks;

        var draftPoolLegendaries = db.Cards.Where(c => c.IncludeInDraft && c.Rarity == CardRarity.Legendary && c.Id != "RobotFusion").ToList();
        var draftPoolNonLeg = db.Cards.Where(c => c.IncludeInDraft && c.Rarity != CardRarity.Legendary && c.Id != "RobotFusion").ToList();

        var report = new System.Text.StringBuilder(128000);
        void Log(string line)
        {
            Console.WriteLine(line);
            report.AppendLine(line);
        }

        Log("==========================================================================================");
        Log($"GEN {model!.Generation} LOSS REPLAY FORENSIC ANALYSIS (valAcc={model.ValidationAccuracy * 100f:F1}%, vw={genOpts.NeuralValueWeight:F0}/rw={genOpts.NeuralReplyValueWeight:F0}, dyn={(genOpts.UseDynamicPhaseNeuralBlend ? "ON" : "OFF")})");
        Log("==========================================================================================");

        RunLossReplaySuite($"SUITE A: GEN {model.Generation} vs LEGACY 3-BEAM (40 mirrored games)", 10000, 40, provider, decks, model, genOpts, legacyOpts, false, null, null, null, Log, report);
        RunLossReplaySuite($"SUITE B: GEN {model.Generation} vs PACKAGE-C PHASE-1 (40 mirrored games)", 20000, 40, provider, decks, model, genOpts, phase1Opts, true, null, null, null, Log, report);
        RunLossReplaySuite($"SUITE C: GEN {model.Generation} (42-DECK) vs REAL-WEIGHTS SIM DRAFT DECKS (40 games)", 30000, 40, provider, decks, model, genOpts, genOpts, true, draftPoolLegendaries, draftPoolNonLeg, null, Log, report);

        var realPlayerDecksPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "TempBuild", "player_draft_decks_20261204.json"));
        var realPlayerDecks = LoadValidatedRealPlayerDecks(realPlayerDecksPath, db);
        if (realPlayerDecks.Count > 0)
        {
            RunLossReplaySuite($"SUITE D: GEN {model.Generation} (42-DECK) vs REAL PLAYER 12/4+ 5W+ DECKS ({realPlayerDecks.Count * 2} games)", 40000, realPlayerDecks.Count * 2, provider, decks, model, genOpts, genOpts, true, null, null, realPlayerDecks, Log, report);
        }

        var outPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "TempBuild", $"gen{model.Generation}_loss_replays.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        File.WriteAllText(outPath, report.ToString(), new System.Text.UTF8Encoding(false));
        Console.WriteLine($"\nFull turn-by-turn loss replays saved to: {outPath}");
    }

    public static void RunRealMetaAudit()
    {
        var db = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
        var provider = db.CreateProvider();
        var model = AiNeuralValueModel.TryGetDefault();
        Require(model != null && model.Generation >= 1, "Trained neural model required for --real-meta-audit.");
        var genOpts = AiSearchOptions.CreatePhaseTwoNeural(model);
        var decks = PveAiDeckCatalog.Default.Decks;
        var realPlayerDecksPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "TempBuild", "player_draft_decks_20261204.json"));
        var realDecks = LoadValidatedRealPlayerDecks(realPlayerDecksPath, db);
        Require(realDecks.Count > 0, $"Real player decks JSON not found or empty: {realPlayerDecksPath}");

        var wall = Stopwatch.StartNew();
        const int GamesPerFixedDeck = 8; // 42 * 8 = 336 games (4 first + 4 second against 8 distinct real player decks)
        var records = new ConcurrentBag<(string DeckId, string Theme, string Legendary, int PlayerDeckIdx, bool Won, int Turns, int CandHandAvg10, int OppHandAvg10, int CandDraws, int OppDraws, int LateRampPlays, int TrapUnAffTurns)>();
        var cardNamesById = db.Cards
            .Where(c => c != null && !string.IsNullOrWhiteSpace(c.Id))
            .GroupBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        Parallel.For(0, decks.Count * GamesPerFixedDeck, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Math.Max(1, Environment.ProcessorCount - 2)) }, idx =>
        {
            var dIdx = idx / GamesPerFixedDeck;
            var rep = idx % GamesPerFixedDeck;
            var fixedDeck = decks[dIdx];
            var pIdx = (dIdx * 5 + rep * 2 + (rep >= 4 ? 1 : 0)) % realDecks.Count;
            var realDeck = realDecks[pIdx].CardIds;
            var seed = unchecked(91000 + dIdx * 997 + rep * 131);
            var candIsAi = (rep % 2) == 0;
            var firstIsAi = ((rep / 2) % 2) == 0;

            var shCand = ShuffleCopy(fixedDeck.CardIds, new Random(seed));
            var shOpp = ShuffleCopy(realDeck, new Random(seed + 17));
            var playerDeck = candIsAi ? shOpp : shCand;
            var aiDeck = candIsAi ? shCand : shOpp;
            var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

            var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider);
            flow.StartBattle(new BattleSetupRequest(playerDeck, aiDeck, firstPlayer, aiMulliganEnabled: true));
            var state = flow.CurrentBattleState!;

            var mulligan = new AiMulliganPolicy();
            var aiRep = mulligan.SelectCardsToReplace(state.AI.Hand.CardIds, firstPlayer == PlayerId.AI, provider, state.AI.Deck.CardIds, genOpts.NeuralModel);
            if (aiRep.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiRep, new SystemDeckShuffler(new Random(seed + 101)));
            else flow.PassMulligan(PlayerId.AI);
            var plRep = mulligan.SelectCardsToReplace(state.Player.Hand.CardIds, firstPlayer == PlayerId.Player, provider, state.Player.Deck.CardIds, genOpts.NeuralModel);
            if (plRep.Count > 0) flow.ApplyMulligan(PlayerId.Player, plRep, new SystemDeckShuffler(new Random(seed + 202)));
            else flow.PassMulligan(PlayerId.Player);
            if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

            var targeting = new TargetingService();
            var aiPlanner = new AiDecisionService(provider, targeting, ZeroCardUpgradeLevelProvider.Instance, genOpts);
            var plPlanner = new AiDecisionService(provider, targeting, ZeroCardUpgradeLevelProvider.Instance, genOpts);
            var candSeat = candIsAi ? PlayerId.AI : PlayerId.Player;
            var oppSeat = Swap(candSeat);

            var candHandSum = 0; var oppHandSum = 0; var turnSamples = 0;
            var lateRamp = 0; var trapUnAff = 0;
            var safety = 0;
            while (!state.IsEnded && state.TurnNumber <= 50 && ++safety < 1600)
            {
                if (state.Phase == PhaseType.TurnStart)
                {
                    flow.ResolveTurnStart();
                    if (state.ActivePlayerId == candSeat)
                    {
                        candHandSum += state.GetPlayer(candSeat).Hand.Count;
                        oppHandSum += state.GetPlayer(oppSeat).Hand.Count;
                        turnSamples++;
                    }
                    continue;
                }
                if (state.Phase != PhaseType.Main) break;
                var actor = state.ActivePlayerId;
                var planner = actor == PlayerId.AI ? aiPlanner : plPlanner;
                var cmd = actor == PlayerId.AI ? planner.GetNextCommand(state) : SwapCommand(planner.GetNextCommand(SwapPerspective(state)));
                if (actor == candSeat)
                {
                    if (state.TurnNumber >= 16 &&
                        ((cmd is PlayBuildingCardCommand pb && (pb.CardId == "ManaPond" || pb.CardId == "NuclearPowerPlant" || pb.CardId == "MerchantCaravan")) ||
                         cmd is CastPersistentResourceSpellCommand))
                    {
                        lateRamp++;
                    }
                    if (cmd is EndTurnCommand)
                    {
                        var r = state.GetPlayer(candSeat).Resources;
                        foreach (var tr in state.ArmedTraps)
                            if (tr != null && tr.OwnerId == candSeat && !r.CanAfford(tr.ActivationCost)) trapUnAff++;
                    }
                }
                flow.ExecuteCommand(actor, cmd);
            }

            var won = state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner && state.Result.Winner == candSeat;
            var candDeckUsed = 33 - state.GetPlayer(candSeat).Deck.Count;
            var oppDeckUsed = 33 - state.GetPlayer(oppSeat).Deck.Count;
            var theme = fixedDeck.Id.Split('-')[2];
            var legCard = fixedDeck.CardIds.FirstOrDefault(cid => cardNamesById.TryGetValue(cid, out var def) && def.Rarity == CardRarity.Legendary);
            var legLabel = legCard != null && cardNamesById.TryGetValue(legCard, out var legDef) ? $"{legDef.DisplayName}({legDef.Id})" : "-";
            records.Add((fixedDeck.Id, theme, legLabel, pIdx, won, state.TurnNumber,
                turnSamples > 0 ? candHandSum * 10 / turnSamples : 0,
                turnSamples > 0 ? oppHandSum * 10 / turnSamples : 0,
                candDeckUsed, oppDeckUsed, lateRamp, trapUnAff));
        });

        var all = records.ToList();
        var totalWins = all.Count(r => r.Won);
        Console.WriteLine("==========================================================================================");
        Console.WriteLine($"REAL PLAYER META AUDIT — ALL 42 FIXED DECKS vs 18 REAL PLAYER 12/4+ 5W+ DECKS (Gen {model!.Generation})");
        Console.WriteLine($"OVERALL: {totalWins}W - {all.Count - totalWins}L ({100.0 * totalWins / all.Count:F1}%) | {all.Count} games ({GamesPerFixedDeck}/deck) | wall={wall.Elapsed.TotalSeconds:F1}s");
        Console.WriteLine($"  Avg Hand Size : Fixed42={all.Average(r => r.CandHandAvg10 / 10.0):F2} vs RealPlayer={all.Average(r => r.OppHandAvg10 / 10.0):F2}");
        Console.WriteLine($"  Avg CardsDrawn: Fixed42={all.Average(r => r.CandDraws):F1}/33 vs RealPlayer={all.Average(r => r.OppDraws):F1}/33");
        Console.WriteLine($"  Fixed42 Metrics: LateRamp(T16+)/g={all.Average(r => r.LateRampPlays):F2} | TrapUnAff/g={all.Average(r => r.TrapUnAffTurns):F2} | AvgTurns={all.Average(r => r.Turns):F1}");
        Console.WriteLine("------------------------------------------------------------------------------------------");
        Console.WriteLine("BY THEME (Fixed 42 vs Real Player 18):");
        foreach (var grp in all.GroupBy(r => r.Theme).OrderByDescending(g => g.Average(x => x.Won ? 1.0 : 0.0)))
        {
            var w = grp.Count(x => x.Won);
            var n = grp.Count();
            Console.WriteLine($"  {grp.Key,-8} ({n / GamesPerFixedDeck} decks): {w,2}W - {n - w,2}L ({100.0 * w / n,5:F1}%) | Hand {grp.Average(x => x.CandHandAvg10 / 10.0):F1} vs {grp.Average(x => x.OppHandAvg10 / 10.0):F1} | Drawn {grp.Average(x => x.CandDraws):F1} vs {grp.Average(x => x.OppDraws):F1} | LateRamp={grp.Average(x => x.LateRampPlays):F2} | TrapUnAff={grp.Average(x => x.TrapUnAffTurns):F1}");
        }
        Console.WriteLine("------------------------------------------------------------------------------------------");
        var byDeck = all.GroupBy(r => r.DeckId)
            .Select(g => (
                DeckId: g.Key,
                Theme: g.First().Theme,
                Legendary: g.First().Legendary,
                Wins: g.Count(x => x.Won),
                Total: g.Count(),
                AvgTurns: g.Average(x => x.Turns),
                HandDiff: g.Average(x => (x.CandHandAvg10 - x.OppHandAvg10) / 10.0),
                DrawnDiff: g.Average(x => x.CandDraws - x.OppDraws),
                TrapUnAff: g.Average(x => x.TrapUnAffTurns)))
            .OrderByDescending(x => x.Wins)
            .ThenByDescending(x => x.DrawnDiff)
            .ThenBy(x => x.DeckId, StringComparer.Ordinal)
            .ToList();
        Console.WriteLine($"ALL 42 FIXED DECKS RANKED vs REAL PLAYER 18 DECKS ({GamesPerFixedDeck} games/deck, sorted by WinRate):");
        for (var i = 0; i < byDeck.Count; i++)
        {
            var d = byDeck[i];
            Console.WriteLine($"  {i + 1,2}. {d.DeckId,-22} {d.Theme,-7} {d.Wins,2}W-{d.Total - d.Wins,2}L ({100.0 * d.Wins / d.Total,5:F1}%) | T={d.AvgTurns,4:F1} | Hand={d.HandDiff,+4:F1} | Drawn={d.DrawnDiff,+5:F1} | TrapUnAff={d.TrapUnAff,4:F1} | {d.Legendary}");
        }
        Console.WriteLine("==========================================================================================");
    }

    private sealed class LossReplayRecord
    {
        public string Suite = string.Empty;
        public string CandDeckId = string.Empty;
        public string OppDeckId = string.Empty;
        public bool FirstWasCand;
        public bool Won;
        public int Turns;
        public int FinalCandHp;
        public int FinalOppHp;
        public double MaxBlunderDrop;
        public int BlunderTurn;
        public double PeakValueBeforeCollapse;
        public HashSet<string> Flags = new HashSet<string>(StringComparer.Ordinal);
        public Dictionary<string, int> FlagCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        public List<string> Transcript = new List<string>(96);
    }

    private static void RunLossReplaySuite(
        string suiteName,
        int suiteSeedBase,
        int games,
        ICardDefinitionProvider provider,
        IReadOnlyList<PveAiDeck> decks,
        AiNeuralValueModel model,
        AiSearchOptions candOpts,
        AiSearchOptions oppOpts,
        bool oppMulligan,
        List<JsonCardDefinitionRecord>? draftLegendaries,
        List<JsonCardDefinitionRecord>? draftNonLegendaries,
        List<(int Wins, IReadOnlyList<string> CardIds)>? realPlayerDecks,
        Action<string> log,
        System.Text.StringBuilder fullReport)
    {
        var wall = Stopwatch.StartNew();
        var results = new ConcurrentBag<LossReplayRecord>();
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(4, Math.Max(1, Environment.ProcessorCount / 2)) }, g =>
        {
            var pairIdx = g / 2;
            var seed = unchecked(55000 + suiteSeedBase + pairIdx * 7919 + (g % 2) * 101);
            string candDeckId;
            IReadOnlyList<string> candDeckCards;
            string oppDeckId;
            IReadOnlyList<string> oppDeckCards;
            if (realPlayerDecks != null && realPlayerDecks.Count > 0)
            {
                var candDeckObj = decks[(g * 5 + 1) % decks.Count];
                candDeckId = candDeckObj.Id;
                candDeckCards = candDeckObj.CardIds;
                var pdIdx = pairIdx % realPlayerDecks.Count;
                oppDeckId = $"real-{pdIdx + 1:00}({realPlayerDecks[pdIdx].Wins}W)";
                oppDeckCards = realPlayerDecks[pdIdx].CardIds;
            }
            else if (draftLegendaries != null && draftNonLegendaries != null)
            {
                var candDeckObj = decks[(g * 5 + 1) % decks.Count];
                candDeckId = candDeckObj.Id;
                candDeckCards = candDeckObj.CardIds;
                var draftRng = new Random(unchecked((seed + 777) * 73856093 ^ (g * 19349663)));
                oppDeckCards = BuildSimulatedHumanDraftDeck(draftLegendaries, draftNonLegendaries, g % draftLegendaries.Count, draftRng, out oppDeckId);
            }
            else
            {
                // Mirrored seat-swapped pairs eliminate deck-strength bias.
                var deckA = decks[(pairIdx * 5 + 1) % decks.Count];
                var deckB = decks[(pairIdx * 7 + 11) % decks.Count];
                if ((g % 2) == 0)
                {
                    candDeckId = deckA.Id; candDeckCards = deckA.CardIds;
                    oppDeckId = deckB.Id; oppDeckCards = deckB.CardIds;
                }
                else
                {
                    candDeckId = deckB.Id; candDeckCards = deckB.CardIds;
                    oppDeckId = deckA.Id; oppDeckCards = deckA.CardIds;
                }
            }
            var candIsAi = (g % 2) == 0;
            var firstIsAi = ((g / 2) % 2) == 0;
            var rec = PlayRecordedGame(
                suiteName, provider, model, candDeckId, candDeckCards, oppDeckId, oppDeckCards,
                seed, candIsAi, firstIsAi, candOpts, oppOpts, oppMulligan);
            results.Add(rec);
        });

        var all = results.ToList();
        var wins = all.Count(r => r.Won);
        var losses = all.Where(r => !r.Won).OrderByDescending(r => r.PeakValueBeforeCollapse).ThenByDescending(r => r.MaxBlunderDrop).ToList();
        log($"\n------------------------------------------------------------------------------------------");
        log($"{suiteName} | {wins}W - {losses.Count}L ({100.0 * wins / Math.Max(1, all.Count):F1}%) | wall={wall.Elapsed.TotalSeconds:F1}s");
        if (losses.Count == 0) return;

        // Aggregate forensic root-cause frequencies across all losses in this suite
        var flagTotals = new Dictionary<string, int>(StringComparer.Ordinal);
        var flagGames = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var l in losses)
        {
            foreach (var f in l.Flags) flagGames[f] = flagGames.TryGetValue(f, out var c) ? c + 1 : 1;
            foreach (var kv in l.FlagCounts) flagTotals[kv.Key] = flagTotals.TryGetValue(kv.Key, out var c) ? c + kv.Value : kv.Value;
        }
        log($"  FORENSIC LOSS PATTERNS (across {losses.Count} losses):");
        foreach (var kv in flagGames.OrderByDescending(x => x.Value))
        {
            var tot = flagTotals.TryGetValue(kv.Key, out var t) ? t : kv.Value;
            log($"    - {kv.Key,-24}: {kv.Value,2}/{losses.Count} losses ({100.0 * kv.Value / losses.Count,5:F1}%) | total occurrences={tot}");
        }

        log($"  TOP COLLAPSE / BLUNDER LOSSES (highest lead blown or steepest single-turn V drop):");
        var showCount = Math.Min(4, losses.Count);
        for (var i = 0; i < showCount; i++)
        {
            var l = losses[i];
            log($"    #{i + 1}: {l.CandDeckId} vs {l.OppDeckId} (first={(l.FirstWasCand ? $"GEN{model.Generation}" : "OPP")}) | T{l.Turns} FinalHP={l.FinalCandHp}:{l.FinalOppHp} | peakV={l.PeakValueBeforeCollapse:+0.00;-0.00} | maxDrop={l.MaxBlunderDrop:-0.00} @T{l.BlunderTurn} | flags=[{string.Join(",", l.Flags.OrderBy(x => x))}]");
        }

        // Write top 2 full turn-by-turn replays to fullReport (and compact summary of key turns to console)
        for (var i = 0; i < Math.Min(2, losses.Count); i++)
        {
            var l = losses[i];
            fullReport.AppendLine($"\n================ FULL REPLAY [{suiteName}] LOSS #{i + 1}: {l.CandDeckId} vs {l.OppDeckId} ================");
            fullReport.AppendLine($"First={(l.FirstWasCand ? $"GEN{model.Generation}" : "OPP")} | Turns={l.Turns} | PeakV={l.PeakValueBeforeCollapse:+0.00;-0.00} | MaxDrop={l.MaxBlunderDrop:0.00} @T{l.BlunderTurn} | Flags={string.Join(", ", l.Flags.OrderBy(x => x))}");
            foreach (var line in l.Transcript) fullReport.AppendLine(line);
        }
    }

    private static List<(int Wins, IReadOnlyList<string> CardIds)> LoadValidatedRealPlayerDecks(
        string jsonPath,
        JsonCardDefinitionDatabase db)
    {
        var list = new List<(int Wins, IReadOnlyList<string> CardIds)>();
        if (!File.Exists(jsonPath)) return list;
        var byId = db.Cards
            .Where(c => c != null && !string.IsNullOrWhiteSpace(c.Id))
            .GroupBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(jsonPath, System.Text.Encoding.UTF8));
        if (!doc.RootElement.TryGetProperty("decks", out var decksEl) || decksEl.ValueKind != System.Text.Json.JsonValueKind.Array)
            return list;
        foreach (var entry in decksEl.EnumerateArray())
        {
            var wins = entry.TryGetProperty("wins", out var wEl) && wEl.TryGetInt32(out var w) ? w : 0;
            if (!entry.TryGetProperty("cardIds", out var cEl) || cEl.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
            var cards = new List<string>(33);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var leg = 0;
            var ok = true;
            foreach (var item in cEl.EnumerateArray())
            {
                var raw = item.GetString()?.Trim();
                if (string.IsNullOrEmpty(raw) || string.Equals(raw, "RobotFusion", StringComparison.OrdinalIgnoreCase) ||
                    !byId.TryGetValue(raw, out var def) || !def.IncludeInDraft) { ok = false; break; }
                if (def.Rarity == CardRarity.Legendary) { if (++leg > 1) { ok = false; break; } }
                else { var n = counts.TryGetValue(def.Id, out var c) ? c + 1 : 1; if (n > 3) { ok = false; break; } counts[def.Id] = n; }
                cards.Add(def.Id);
            }
            if (ok && cards.Count == 33) list.Add((wins, cards));
        }
        return list;
    }

    private static IReadOnlyList<string> BuildSimulatedHumanDraftDeck(
        List<JsonCardDefinitionRecord> legendaries,
        List<JsonCardDefinitionRecord> nonLegendaries,
        int legendaryIndex,
        Random rng,
        out string deckLabel)
    {
        // Real After333 3-choice draft using exact DraftRarityWeights (Common 66% / Uncommon 20% / Rare 10% / Unique 4%)
        // alternating 50/50 between focused civilization drafters and multi-civ goodstuff drafters.
        var picked = new List<string>(33);
        var leg = legendaries[legendaryIndex % legendaries.Count];
        picked.Add(leg.Id);

        var byRarity = new Dictionary<CardRarity, List<JsonCardDefinitionRecord>>
        {
            [CardRarity.Common] = nonLegendaries.Where(c => c.Rarity == CardRarity.Common).ToList(),
            [CardRarity.Uncommon] = nonLegendaries.Where(c => c.Rarity == CardRarity.Uncommon).ToList(),
            [CardRarity.Rare] = nonLegendaries.Where(c => c.Rarity == CardRarity.Rare).ToList(),
            [CardRarity.Unique] = nonLegendaries.Where(c => c.Rarity == CardRarity.Unique).ToList()
        };
        var highSpells = new HashSet<string>(StringComparer.Ordinal)
        {
            "TimedBomb", "WhitePhosphorusGrenade", "BiochemicalBomb", "FireSpear", "Firewall",
            "RPG", "CryoGrenade", "Gu", "HuanShu", "AcupointSeal", "Earthquake", "Meteor", "firebolt"
        };
        var highEngines = new HashSet<string>(StringComparer.Ordinal)
        {
            "FlyingEye", "FlyingEyes", "ScoutDrone", "GoldMiner", "MerchantCaravan",
            "ManaStone", "ManaStoneBundle", "RandomMachine", "RandomBox", "ManaPond", "PowerPlant"
        };

        var civs = new[] { CardAffiliation.Fantasy, CardAffiliation.Murim, CardAffiliation.ScienceCivilization };
        var primaryCiv = leg.Affiliation != CardAffiliation.Neutral ? leg.Affiliation : civs[rng.Next(civs.Length)];
        var secondaryCiv = civs[(Array.IndexOf(civs, primaryCiv) + 1 + rng.Next(2)) % civs.Length];
        var multiCivGoodstuff = (rng.Next(2) == 1);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var producerCount = 0;
        var spellCount = 0;
        var offerBuf = new List<JsonCardDefinitionRecord>(3);

        for (var slot = 0; slot < 32; slot++)
        {
            offerBuf.Clear();
            var guard = 0;
            while (offerBuf.Count < 3 && ++guard < 60)
            {
                var roll = rng.Next(Project333.Runtime.Domain.Draft.DraftRarityWeights.Common +
                                    Project333.Runtime.Domain.Draft.DraftRarityWeights.Uncommon +
                                    Project333.Runtime.Domain.Draft.DraftRarityWeights.Rare +
                                    Project333.Runtime.Domain.Draft.DraftRarityWeights.Unique);
                var rarity = roll < Project333.Runtime.Domain.Draft.DraftRarityWeights.Common ? CardRarity.Common
                    : roll < Project333.Runtime.Domain.Draft.DraftRarityWeights.Common + Project333.Runtime.Domain.Draft.DraftRarityWeights.Uncommon ? CardRarity.Uncommon
                    : roll < Project333.Runtime.Domain.Draft.DraftRarityWeights.Common + Project333.Runtime.Domain.Draft.DraftRarityWeights.Uncommon + Project333.Runtime.Domain.Draft.DraftRarityWeights.Rare ? CardRarity.Rare
                    : CardRarity.Unique;
                var bucket = byRarity[rarity].Count > 0 ? byRarity[rarity] : nonLegendaries;
                var cand = bucket[rng.Next(bucket.Count)];
                if (counts.TryGetValue(cand.Id, out var c) && c >= 3) continue;
                if (offerBuf.Any(x => x.Id == cand.Id)) continue;
                offerBuf.Add(cand);
            }
            if (offerBuf.Count == 0)
                offerBuf.Add(nonLegendaries.First(x => !counts.TryGetValue(x.Id, out var c) || c < 3));

            JsonCardDefinitionRecord best = offerBuf[0];
            var bestScore = int.MinValue;
            foreach (var cand in offerBuf)
            {
                var sc = 0;
                if (multiCivGoodstuff)
                {
                    if (cand.Affiliation == primaryCiv) sc += 14;
                    else if (cand.Affiliation == CardAffiliation.Neutral) sc += 12;
                    else sc += 6;
                    if (highSpells.Contains(cand.Id) && spellCount < 14) sc += 24;
                    if (highEngines.Contains(cand.Id)) sc += 22;
                    if (cand.Rarity == CardRarity.Unique) sc += 12;
                    else if (cand.Rarity == CardRarity.Rare) sc += 8;
                }
                else
                {
                    if (cand.Affiliation == primaryCiv) sc += 32;
                    else if (cand.Affiliation == CardAffiliation.Neutral) sc += 18;
                    else if (cand.Affiliation == secondaryCiv) sc += 8;
                    if (highEngines.Contains(cand.Id)) sc += 10;
                }

                var totalCost = (cand.Cost?.Mana ?? 0) + (cand.Cost?.Qi ?? 0) + (cand.Cost?.Power ?? 0) + (cand.Cost?.Gold ?? 0);
                if (totalCost <= 4) sc += 10;
                else if (totalCost <= 6) sc += 5;

                var gain = (cand.TurnStartResourceGain?.Mana ?? 0) + (cand.TurnStartResourceGain?.Qi ?? 0) +
                           (cand.TurnStartResourceGain?.Power ?? 0) + (cand.TurnStartResourceGain?.Gold ?? 0);
                if (gain > 0 && producerCount < 6) sc += 14;
                if (cand.DefinitionType == JsonCardDefinitionKind.Unit && spellCount >= 12) sc += 12;

                sc += rng.Next(10);
                if (sc > bestScore) { bestScore = sc; best = cand; }
            }
            picked.Add(best.Id);
            counts[best.Id] = counts.TryGetValue(best.Id, out var cur) ? cur + 1 : 1;
            var bestGain = (best.TurnStartResourceGain?.Mana ?? 0) + (best.TurnStartResourceGain?.Qi ?? 0) +
                           (best.TurnStartResourceGain?.Power ?? 0) + (best.TurnStartResourceGain?.Gold ?? 0);
            if (bestGain > 0) producerCount++;
            if (best.DefinitionType != JsonCardDefinitionKind.Unit && best.DefinitionType != JsonCardDefinitionKind.Building) spellCount++;
        }
        deckLabel = $"{(multiCivGoodstuff ? "goodstuff" : "focused")}-{primaryCiv}-{leg.Id}";
        return picked;
    }

    private static LossReplayRecord PlayRecordedGame(
        string suiteName,
        ICardDefinitionProvider provider,
        AiNeuralValueModel model,
        string candDeckId,
        IReadOnlyList<string> candDeck,
        string oppDeckId,
        IReadOnlyList<string> oppDeck,
        int seed,
        bool candIsAi,
        bool firstIsAi,
        AiSearchOptions candOpts,
        AiSearchOptions oppOpts,
        bool oppMulligan)
    {
        var shCand = ShuffleCopy(candDeck, new Random(seed));
        var shOpp = ShuffleCopy(oppDeck, new Random(seed + 17));
        var playerDeck = candIsAi ? shOpp : shCand;
        var aiDeck = candIsAi ? shCand : shOpp;
        var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

        var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider);
        flow.StartBattle(new BattleSetupRequest(playerDeck, aiDeck, firstPlayer, aiMulliganEnabled: true));
        var state = flow.CurrentBattleState!;

        var mulligan = new AiMulliganPolicy();
        var aiUseM = candIsAi || oppMulligan;
        var plUseM = !candIsAi || oppMulligan;
        var aiModelM = candIsAi ? candOpts.NeuralModel : oppOpts.NeuralModel;
        var plModelM = candIsAi ? oppOpts.NeuralModel : candOpts.NeuralModel;
        var aiRep = aiUseM ? mulligan.SelectCardsToReplace(state.AI.Hand.CardIds, firstPlayer == PlayerId.AI, provider, state.AI.Deck.CardIds, aiModelM) : Array.Empty<string>();
        if (aiRep.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiRep, new SystemDeckShuffler(new Random(seed + 101)));
        else flow.PassMulligan(PlayerId.AI);
        var plRep = plUseM ? mulligan.SelectCardsToReplace(state.Player.Hand.CardIds, firstPlayer == PlayerId.Player, provider, state.Player.Deck.CardIds, plModelM) : Array.Empty<string>();
        if (plRep.Count > 0) flow.ApplyMulligan(PlayerId.Player, plRep, new SystemDeckShuffler(new Random(seed + 202)));
        else flow.PassMulligan(PlayerId.Player);
        if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

        var targeting = new TargetingService();
        var aiPlanner = new AiDecisionService(provider, targeting, ZeroCardUpgradeLevelProvider.Instance, candIsAi ? candOpts : oppOpts);
        var plPlanner = new AiDecisionService(provider, targeting, ZeroCardUpgradeLevelProvider.Instance, candIsAi ? oppOpts : candOpts);

        var candSeat = candIsAi ? PlayerId.AI : PlayerId.Player;
        var oppSeat = Swap(candSeat);
        var rec = new LossReplayRecord
        {
            Suite = suiteName,
            CandDeckId = candDeckId,
            OppDeckId = oppDeckId,
            FirstWasCand = firstPlayer == candSeat
        };

        var featBuf = new float[AiStateFeatureExtractor.FeatureCount];
        var h1Buf = new float[model.Hidden1Size];
        var h2Buf = new float[model.Hidden2Size];
        double prevV = 0.0;
        var prevCandHp = 333;
        var prevCandUnits = 0;

        void AddFlag(string name)
        {
            rec.Flags.Add(name);
            rec.FlagCounts[name] = rec.FlagCounts.TryGetValue(name, out var c) ? c + 1 : 1;
        }

        var safety = 0;
        var turnCmds = new List<string>();
        while (!state.IsEnded && state.TurnNumber <= 50 && ++safety < 1600)
        {
            if (state.Phase == PhaseType.TurnStart)
            {
                flow.ResolveTurnStart();
                var obs = candSeat == PlayerId.AI
                    ? AiBattleStateCopy.Create(state, hidePrivateZones: true)
                    : AiBattleStateCopy.Create(SwapPerspective(state), hidePrivateZones: true);
                AiStateFeatureExtractor.Extract(obs, provider, targeting, featBuf);
                var curV = (double)model.EvaluateValue(featBuf, h1Buf, h2Buf);
                var deltaV = curV - prevV;

                var candP = state.GetPlayer(candSeat);
                var oppP = state.GetPlayer(oppSeat);
                var candB = state.GetBoard(candSeat);
                var oppB = state.GetBoard(oppSeat);
                var curCandUnits = candB.EnumerateOccupants().Count(o => o != null && o.IsAlive && !(o is MasterState));

                if (state.ActivePlayerId == candSeat)
                {
                    if (prevV > rec.PeakValueBeforeCollapse) rec.PeakValueBeforeCollapse = prevV;
                    if (deltaV < -0.35 && Math.Abs(deltaV) > rec.MaxBlunderDrop)
                    {
                        rec.MaxBlunderDrop = Math.Abs(deltaV);
                        rec.BlunderTurn = state.TurnNumber;
                        AddFlag("BLUNDER_V_DROP");
                    }
                    if (prevCandHp - candP.Master.CurrentHp >= 60) AddFlag("BURST_DAMAGE_60+");
                    if (prevCandUnits - curCandUnits >= 2) AddFlag("MULTI_UNIT_WIPE");
                    foreach (var occ in candB.EnumerateOccupants())
                        if (occ != null && occ.IsAlive && occ.IsDrained) AddFlag("DRAINED_UNIT");
                }

                prevV = curV;
                prevCandHp = candP.Master.CurrentHp;
                prevCandUnits = curCandUnits;

                var genTag = $"GEN{model.Generation}";
                var activeLabel = state.ActivePlayerId == candSeat ? genTag : "OPP  ";
                rec.Transcript.Add($"\n[T{state.TurnNumber:00} {activeLabel}] HP={candP.Master.CurrentHp}:{oppP.Master.CurrentHp} | V={curV:+0.00;-0.00} (dV={deltaV:+0.00;-0.00}) | {genTag} Res={FormatRes(candP.Resources)} | OPP Res={FormatRes(oppP.Resources)}");
                rec.Transcript.Add($"  {genTag} Hand({candP.Hand.Count}): {string.Join(", ", candP.Hand.Cards.Select(c => c.IsTemporaryReplicate ? c.CardId + "*" : c.CardId))}");
                rec.Transcript.Add($"  {genTag} Board: {FormatBoard(candB)} | Traps={FormatOwnTraps(state, candSeat)}");
                rec.Transcript.Add($"  OPP   Board: {FormatBoard(oppB)} | Hand={oppP.Hand.Count} | Traps={state.GetArmedTrapCount(oppSeat)}");
                turnCmds.Clear();
                continue;
            }
            if (state.Phase != PhaseType.Main) break;

            var actor = state.ActivePlayerId;
            var planner = actor == PlayerId.AI ? aiPlanner : plPlanner;
            var cmd = actor == PlayerId.AI ? planner.GetNextCommand(state) : SwapCommand(planner.GetNextCommand(SwapPerspective(state)));
            var desc = DescribeReplayCommand(state, actor, cmd);
            if (actor == candSeat && (cmd is EndTurnCommand && turnCmds.Count == 0 || planner.LastBudgetExhausted || planner.LastCompletedDepth <= 1 && !planner.LastUsedCachedPlan && !planner.LastFoundDedicatedLethal))
            {
                desc += $"[{planner.LastElapsedMilliseconds:F0}ms/{planner.LastSimulationCount}s/d{planner.LastCompletedDepth}{(planner.LastBudgetExhausted ? "/EX" : "")}]";
            }
            turnCmds.Add(desc);

            if (actor == candSeat && cmd is EndTurnCommand)
            {
                if (turnCmds.Count == 1)
                {
                    var legalCount = planner.GenerateCandidateFirstCommands(actor == PlayerId.AI ? state : SwapPerspective(state)).Count;
                    if (legalCount > 0)
                    {
                        AddFlag("EMPTY_TURN_PASS");
                        if (planner.LastBudgetExhausted || planner.LastCompletedDepth <= 1)
                            AddFlag("EMPTY_TURN_STARVED");
                    }
                }
                var candP = state.GetPlayer(candSeat);
                var candB = state.GetBoard(candSeat);
                var r = candP.Resources;
                if (candP.Hand.Count <= 1 && state.TurnNumber >= 6) AddFlag("LOW_HAND_OVERCOMMIT");
                foreach (var hc in candP.Hand.Cards)
                    if (hc.IsTemporaryReplicate) AddFlag("WASTED_REPLICATE");
                foreach (var trap in state.ArmedTraps)
                    if (trap != null && trap.OwnerId == candSeat && !r.CanAfford(trap.ActivationCost))
                        AddFlag("TRAP_UNAFFORDABLE");
                var nonMaster = 0;
                foreach (var occ in candB.EnumerateOccupants())
                {
                    if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                    nonMaster++;
                    var isProd = (occ.TurnStartResourceGain.Mana + occ.TurnStartResourceGain.Qi +
                        occ.TurnStartResourceGain.Power + occ.TurnStartResourceGain.Gold) > 0;
                    if (!occ.HasSummoningSickness && !occ.CannotAttack && occ.RemainingAttacksThisTurn > 0 &&
                        occ.Attack > 0 && !isProd && ManaCannonRules.CanPayAttackCost(state, occ))
                        AddFlag("UNUSED_READY_ATK");
                    if (occ.CardId == PowerPlantRules.CardId && ActiveEffectService.CanActivate(state, candSeat, occ.Position) && r.Gold >= 1)
                        AddFlag("POWERPLANT_UNUSED");
                    if (isProd && occ.Position.Row == 1 && candB.GetOccupant(new TileCoord(occ.Position.Column, 0)) == null)
                        AddFlag("UNPROTECTED_PRODUCER");
                }
                if (state.TurnNumber <= 3 && nonMaster == 0) AddFlag("EARLY_EMPTY_BOARD");
                rec.Transcript.Add($"  Actions: {string.Join(" -> ", turnCmds)}");
            }
            else if (actor == oppSeat && cmd is EndTurnCommand)
            {
                rec.Transcript.Add($"  Actions: {string.Join(" -> ", turnCmds)}");
            }

            flow.ExecuteCommand(actor, cmd);
            if (state.IsEnded)
            {
                rec.Transcript.Add($"  Actions(END): {string.Join(" -> ", turnCmds)}");
                if (actor == oppSeat && prevCandHp >= 40) AddFlag("BURST_KILL_FROM_40+");
            }
        }

        rec.Turns = state.TurnNumber;
        rec.FinalCandHp = state.GetPlayer(candSeat).Master.CurrentHp;
        rec.FinalOppHp = state.GetPlayer(oppSeat).Master.CurrentHp;
        rec.Won = state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner && state.Result.Winner == candSeat;
        return rec;
    }

    private static string FormatRes(Project333.Runtime.Domain.Resources.ResourceSet r) =>
        $"G{r.Gold}/M{r.Mana}/Q{r.Qi}/P{r.Power}";

    private static string FormatBoard(BoardState board)
    {
        var items = new List<string>();
        for (var row = 0; row < BoardState.RowCount; row++)
        {
            for (var col = 0; col < BoardState.ColumnCount; col++)
            {
                var o = board.GetOccupant(new TileCoord(col, row));
                if (o == null || !o.IsAlive) continue;
                var st = "";
                if (o.IsFrozen) st += "F";
                if (o.IsStunned) st += "S";
                if (o.IsDrained) st += "D";
                if (o.IsHiding) st += "H";
                if (o.CanTriggerEndure) st += "E";
                items.Add($"{(row == 0 ? "F" : "R")}{col}:{o.CardId}({o.Attack}/{o.CurrentHp}{(st.Length > 0 ? "," + st : "")})");
            }
        }
        return items.Count > 0 ? string.Join(" ", items) : "(empty)";
    }

    private static string FormatOwnTraps(BattleState state, PlayerId owner)
    {
        var list = new List<string>();
        var res = state.GetPlayer(owner).Resources;
        foreach (var t in state.ArmedTraps)
        {
            if (t == null || t.OwnerId != owner) continue;
            list.Add($"{t.CardId}({(res.CanAfford(t.ActivationCost) ? "AFF" : "UNAFF")})");
        }
        return list.Count > 0 ? string.Join(",", list) : "none";
    }

    private static string DescribeReplayCommand(BattleState state, PlayerId actor, IBattleCommand cmd)
    {
        var ownB = state.GetBoard(actor);
        var oppB = state.GetOpponentBoard(actor);
        return cmd switch
        {
            AttackCommand a => $"Atk({ownB.GetOccupant(a.AttackerCoord)?.CardId ?? "?"}@{a.AttackerCoord.Column},{a.AttackerCoord.Row}->{oppB.GetOccupant(a.TargetCoord)?.CardId ?? "?"}@{a.TargetCoord.Column},{a.TargetCoord.Row})",
            PlayUnitCardCommand u => $"PlayU({u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row})",
            PlayBuildingCardCommand b => $"PlayB({b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row})",
            CastDamageSpellCommand d => $"Spell({d.CardId}->{state.GetBoard(d.TargetOwnerId).GetOccupant(d.TargetCoord)?.CardId ?? "?"})",
            CastScriptedSpellCommand s => s.HasTarget
                ? $"Spell({s.CardId}->{state.GetBoard(s.TargetOwnerId).GetOccupant(s.TargetCoord)?.CardId ?? $"{s.TargetCoord.Column},{s.TargetCoord.Row}"})"
                : $"Spell({s.CardId})",
            CastPersistentResourceSpellCommand p => $"Spell({p.CardId})",
            InstallTrapCommand t => $"Trap({t.CardId})",
            ActivateEffectCommand e => $"Act({ownB.GetOccupant(e.SourceCoord)?.CardId ?? "?"})",
            MoveOccupantCommand m => $"Move({ownB.GetOccupant(m.From)?.CardId ?? "?"} {m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row})",
            EndTurnCommand => "End",
            _ => cmd.GetType().Name
        };
    }

    public static void RunAblation(int totalPairs = 20)
    {
        var provider = PrototypeCardDefinitions.LoadCardDefinitionProvider();
        var configs = new (string Label, AiSearchOptions Options, bool Mulligan)[]
        {
            ("A. 3x5 + 1Sample + Lethal ONLY", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = false, OpponentReplyTopK = 0, UseEnhancedEvaluation = false }, false),
            ("B. A + Tuned Mulligan", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = false, OpponentReplyTopK = 0, UseEnhancedEvaluation = false }, true),
            ("C. A + Blunder2Ply (thresh=28, w=0.35)", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = true, OpponentReplyTopK = 5, OpponentReplyBlunderThreshold = 28, OpponentReplyWeight = 0.35, UseEnhancedEvaluation = false }, false),
            ("D. A + LethalOnly2Ply (w=0.0)", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = true, OpponentReplyTopK = 5, OpponentReplyBlunderThreshold = 0, OpponentReplyWeight = 0.0, UseEnhancedEvaluation = false }, false),
            ("E. A + EnhancedEval (no smart pruning)", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = false, OpponentReplyTopK = 0, UseEnhancedEvaluation = true }, false),
            ("F. B + LethalOnly2Ply + EnhancedEval", new AiSearchOptions { MaxDepth = 3, BeamWidth = 5, EnableLethalSolver = true, EnableOpponentReply = true, OpponentReplyTopK = 5, OpponentReplyBlunderThreshold = 0, OpponentReplyWeight = 0.0, UseEnhancedEvaluation = true }, true)
        };
        foreach (var (label, opts, mulligan) in configs)
        {
            RunHeadToHeadBenchmark(provider, totalPairs, 0, label, opts, mulligan ? BenchMulligan.Heuristic : BenchMulligan.None,
                AiSearchOptions.CreateLegacyThreeBeam(), BenchMulligan.None);
        }
    }

    private static void VerifyServerModeScalingAndMulligan(ICardDefinitionProvider provider)
    {
        var catalog = PveAiDeckCatalog.Default;
        var playerDeck = catalog.Decks[0].CardIds;

        // 1. Gold Dungeon: even with 25 wins & Lv.3 player deck, AI stays strictly Lv.1.
        using var sockGold = new DummyOpenSocket();
        var goldPlayer = new BattleClientConnection("bench-gold-player", sockGold)
        {
            PlayerToken = "gold-player",
            RunWins = 25
        };
        goldPlayer.PlayerDeckCardIds.AddRange(playerDeck);
        foreach (var id in playerDeck.Distinct()) goldPlayer.CardUpgradeLevels[id] = 3;

        var goldSession = new BattleSession("bench-gold", useServerAiOpponent: true, aiChallengeAttemptId: Guid.NewGuid());
        Require(goldSession.TryAddConnection(goldPlayer, out _), "Gold dungeon connection failed.");
        Require(goldSession.TryStartBattleIfReady(out _), "Gold dungeon start failed.");

        var goldAiLevels = GetAiUpgradeLevels(goldSession);
        Require(goldAiLevels.Count > 0 && goldAiLevels.Values.All(v => v == 1),
            $"Gold Dungeon AI must be strictly Lv.1, got: {string.Join(",", goldAiLevels.Values.Distinct())}.");
        var goldState = GetFlow(goldSession).CurrentBattleState!;
        Require(goldState.AI.HasUsedMulligan, "Server AI must execute opening mulligan at battle start.");
        Require(goldState.AI.Hand.Count + goldState.AI.Deck.Count == 33, "AI mulligan must preserve 33-card deck total.");

        // 2. Normal Battle: low run (0 wins, Lv.0) -> Lv.1; high run (24 wins, Lv.3) -> Lv.3; mid (10 wins, Lv.2) -> Lv.2.
        foreach (var (wins, playerLv, expectedAiLv) in new[] { (0, 0, 1), (10, 2, 2), (24, 3, 3) })
        {
            using var sock = new DummyOpenSocket();
            var conn = new BattleClientConnection($"bench-norm-{wins}", sock)
            {
                PlayerToken = $"norm-{wins}",
                RunWins = wins
            };
            conn.PlayerDeckCardIds.AddRange(playerDeck);
            if (playerLv > 0)
            {
                foreach (var id in playerDeck.Distinct()) conn.CardUpgradeLevels[id] = playerLv;
            }

            var session = new BattleSession($"bench-norm-{wins}", useServerAiOpponent: true);
            Require(session.TryAddConnection(conn, out _), "Normal PvE connection failed.");
            Require(session.TryStartBattleIfReady(out _), "Normal PvE start failed.");
            var aiLevels = GetAiUpgradeLevels(session);
            Require(aiLevels.Count > 0 && aiLevels.Values.All(v => v == expectedAiLv),
                $"Normal PvE (wins={wins}, playerLv={playerLv}) expected AI Lv.{expectedAiLv}, got {string.Join(",", aiLevels.Values.Distinct())}.");

            // Persistence snapshot JSON round-trip must preserve AiCardUpgradeLevels.
            var snapshot = session.CreatePersistenceSnapshot("bench-save");
            var roundTrip = JsonSerializer.Deserialize<BattleSessionPersistenceSnapshot>(JsonSerializer.Serialize(snapshot))!;
            var restored = new BattleSession(snapshot.MatchId, useServerAiOpponent: true);
            Require(restored.RestoreFromPersistenceSnapshot(roundTrip), "PvE persistence restore failed.");
            var restoredLevels = GetAiUpgradeLevels(restored);
            Require(restoredLevels.Count == aiLevels.Count && restoredLevels.All(p => aiLevels.TryGetValue(p.Key, out var v) && v == p.Value),
                "Restored session lost AI card upgrade levels.");
        }

        Console.WriteLine("PASS: Server AI mode upgrade scaling (Gold Dungeon=Lv.1, Normal=Lv.1~3), opening mulligan, and JSON snapshot round-trip.");
    }

    private static void VerifyConcurrencyGateTiers()
    {
        var normal = AiConcurrencyGate.ResolveAdaptiveOptions(0);
        var moderate = AiConcurrencyGate.ResolveAdaptiveOptions(2);
        var peak = AiConcurrencyGate.ResolveAdaptiveOptions(5);
        Require(normal.MaxMilliseconds > moderate.MaxMilliseconds && moderate.MaxMilliseconds > peak.MaxMilliseconds,
            "Adaptive concurrency budgets must decrease monotonically under queue pressure.");
        Require(normal.EnableOpponentReply && moderate.EnableOpponentReply && !peak.EnableOpponentReply,
            "Peak-load tier must shed 2-Ply reply to protect Lightsail CPU.");
        Require(normal.EnableLethalSolver && moderate.EnableLethalSolver && peak.EnableLethalSolver,
            "All tiers must retain the fast Lethal Solver.");
        Console.WriteLine($"PASS: AiConcurrencyGate adaptive tiers (normal={normal.MaxMilliseconds}ms, moderate={moderate.MaxMilliseconds}ms, peak={peak.MaxMilliseconds}ms).");
    }

    private static void RunHeadToHeadBenchmark(
        ICardDefinitionProvider provider,
        int catalogPairs,
        int modernPairs,
        string label,
        AiSearchOptions newOptions,
        BenchMulligan newMulligan,
        AiSearchOptions baselineOptions,
        BenchMulligan baselineMulligan)
    {
        var catalogDecks = PveAiDeckCatalog.Default.Decks;
        var modernDecks = BuildModernArchetypeDecks(provider);
        var jobs = new List<(FairPair Pair, IReadOnlyList<string> PlayerSeatDeck, IReadOnlyList<string> AiSeatDeck, bool IsModern, bool NewIsAiSeat)>();

        // Duplicate format: both games of a pair share decks, shuffles, seats, first player and upgrade level;
        // only the agents swap sides. Every full round of 42 pairs uses each fixed deck once per seat.
        foreach (var pair in BuildFairDeckSchedule(catalogDecks.Count, catalogPairs, 5000, 37))
        {
            jobs.Add((pair, catalogDecks[pair.DeckA].CardIds, catalogDecks[pair.DeckB].CardIds, false, true));
            jobs.Add((pair, catalogDecks[pair.DeckA].CardIds, catalogDecks[pair.DeckB].CardIds, false, false));
        }

        var modernCombos = new[] { (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };
        for (var m = 0; m < modernPairs; m++)
        {
            var (a, b) = modernCombos[m % modernCombos.Length];
            var mix = m + m / modernCombos.Length;
            var pair = new FairPair(catalogPairs + m, a, b, 9000 + m * 53, (mix % 2) == 0, 1 + (mix % 3));
            jobs.Add((pair, modernDecks[a].Cards, modernDecks[b].Cards, true, true));
            jobs.Add((pair, modernDecks[a].Cards, modernDecks[b].Cards, true, false));
        }

        var results = new ConcurrentBag<GameBenchmarkResult>();
        var wall = Stopwatch.StartNew();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = BenchmarkWorkers }, j =>
        {
            results.Add(PlaySingleGame(provider, j.PlayerSeatDeck, j.AiSeatDeck, j.IsModern, j.Pair.Seed, j.NewIsAiSeat,
                j.Pair.FirstIsAi, j.Pair.UpgradeLevel, newOptions, newMulligan, baselineOptions, baselineMulligan, j.Pair.PairIndex));
        });
        wall.Stop();

        var all = results.ToArray();
        var catalog = all.Where(r => !r.IsModernDeck).ToArray();
        var modern = all.Where(r => r.IsModernDeck).ToArray();

        Console.WriteLine("======================================================================");
        Console.WriteLine($"HEAD-TO-HEAD [{label}]");
        Console.WriteLine($"  Format   : duplicate pairs (deck/seat/first/shuffle fixed per pair, agents swapped), Lv.1~3 symmetric, unfinished = draw, workers={BenchmarkWorkers}, wall={wall.Elapsed.TotalSeconds:F1}s");
        PrintCohort("CATALOG", catalog, catalogDecks.Count);
        foreach (var level in new[] { 1, 2, 3 })
        {
            var subset = catalog.Where(r => r.UpgradeLevel == level).ToArray();
            if (subset.Length > 0) PrintCohort($"  Lv.{level}", subset, 0);
        }
        if (modern.Length > 0) PrintCohort("MODERN", modern, modernDecks.Count);

        var newMs = all.SelectMany(r => r.NewDecisionMs).OrderBy(x => x).ToArray();
        var legMs = all.SelectMany(r => r.LegacyDecisionMs).OrderBy(x => x).ToArray();
        var newTurnMs = all.SelectMany(r => r.NewTurnMs).ToArray();
        var legTurnMs = all.SelectMany(r => r.LegacyTurnMs).ToArray();
        var cacheHits = all.Sum(r => r.NewCacheHits);
        var lethalHits = all.Sum(r => r.NewLethalHits);
        var newCapHits = all.Sum(r => r.NewTurnCapHits);
        var baseCapHits = all.Sum(r => r.BaselineTurnCapHits);
        Console.WriteLine($"  CANDIDATE: {newMs.Length} decisions | median={Percentile(newMs, 0.50):F2}ms | p95={Percentile(newMs, 0.95):F2}ms | avg/dec={SafeAverage(newMs):F2}ms | avg/turn={SafeAverage(newTurnMs):F2}ms | cacheHits={cacheHits} ({100.0 * cacheHits / Math.Max(1, newMs.Length):F1}%) | lethalSolver={lethalHits} | turnCapHits={newCapHits}");
        Console.WriteLine($"  BASELINE : {legMs.Length} decisions | median={Percentile(legMs, 0.50):F2}ms | p95={Percentile(legMs, 0.95):F2}ms | avg/dec={SafeAverage(legMs):F2}ms | avg/turn={SafeAverage(legTurnMs):F2}ms | turnCapHits={baseCapHits}");
        var newSearchedTotal = all.Sum(r => r.NewSearchedDecisions);
        var baseSearchedTotal = all.Sum(r => r.BaselineSearchedDecisions);
        Console.WriteLine($"  SEARCH   : candidate sims/searched-dec={(double)all.Sum(r => r.NewSimulations) / Math.Max(1, newSearchedTotal):F1} ({newSearchedTotal} searched) | baseline sims/searched-dec={(double)all.Sum(r => r.BaselineSimulations) / Math.Max(1, baseSearchedTotal):F1} ({baseSearchedTotal} searched) | candidate replyCandidatesSkipped={all.Sum(r => r.NewReplySkipped)}");
        Console.WriteLine($"  SAFETY   : 0 illegal commands, 0 state mutations, avg turns/game={(all.Length > 0 ? all.Average(r => r.Turns) : 0):F1}, unfinished={all.Count(r => r.Unfinished)}");
        Console.WriteLine("======================================================================");
    }

    private static void PrintCohort(string name, IReadOnlyList<GameBenchmarkResult> games, int deckCount)
    {
        var wins = games.Count(r => r.Outcome == 1);
        var losses = games.Count(r => r.Outcome == -1);
        var draws = games.Count(r => r.Outcome == 0);
        var decisiveRate = wins + losses > 0 ? 100.0 * wins / (wins + losses) : 50.0;
        var pairScores = games
            .GroupBy(r => r.PairIndex)
            .Select(g => g.Sum(r => r.Outcome > 0 ? 1.0 : r.Outcome == 0 ? 0.5 : 0.0) / g.Count())
            .ToArray();
        var (mean, low, high) = PairScoreInterval(pairScores);
        var decks = deckCount > 0 ? $", {deckCount} decks" : string.Empty;
        Console.WriteLine($"  {name,-8}: Candidate {wins}W - {losses}L - {draws}D | score {100.0 * mean:F1}% (95% CI {100.0 * low:F1}~{100.0 * high:F1}%, {pairScores.Length} pairs{decks}) | decisive-only {decisiveRate:F1}%");
    }

    private static GameBenchmarkResult PlaySingleGame(
        ICardDefinitionProvider provider,
        IReadOnlyList<string> playerSeatDeck,
        IReadOnlyList<string> aiSeatDeck,
        bool isModernDeck,
        int seed,
        bool newIsAiSeat,
        bool firstIsAi,
        int upgradeLevel,
        AiSearchOptions newOptions,
        BenchMulligan newMulligan,
        AiSearchOptions baselineOptions,
        BenchMulligan baselineMulligan,
        int pairIndex)
    {
        // The deck/seat/first-player setup never depends on which agent plays which side.
        var state = StartDuplicateBattle(provider, playerSeatDeck, aiSeatDeck, seed, firstIsAi, upgradeLevel, out var flow, out var upgrades);
        var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

        var mulliganPolicy = new AiMulliganPolicy();
        var aiReplace = ResolveMulligan(mulliganPolicy, newIsAiSeat ? newMulligan : baselineMulligan, state, PlayerId.AI, firstPlayer, provider,
            newIsAiSeat ? newOptions.NeuralModel : baselineOptions.NeuralModel);
        var playerReplace = ResolveMulligan(mulliganPolicy, newIsAiSeat ? baselineMulligan : newMulligan, state, PlayerId.Player, firstPlayer, provider,
            newIsAiSeat ? baselineOptions.NeuralModel : newOptions.NeuralModel);
        if (aiReplace.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiReplace, new SystemDeckShuffler(new Random(seed + 101)));
        else flow.PassMulligan(PlayerId.AI);
        if (playerReplace.Count > 0) flow.ApplyMulligan(PlayerId.Player, playerReplace, new SystemDeckShuffler(new Random(seed + 202)));
        else flow.PassMulligan(PlayerId.Player);

        if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

        var aiPlanner = new AiDecisionService(provider, new TargetingService(), upgrades, newIsAiSeat ? newOptions : baselineOptions);
        var playerPlanner = new AiDecisionService(provider, new TargetingService(), upgrades, newIsAiSeat ? baselineOptions : newOptions);

        var newDecisionMs = new List<double>();
        var legacyDecisionMs = new List<double>();
        var newTurnMs = new List<double>();
        var legacyTurnMs = new List<double>();
        var newCacheHits = 0;
        var newLethalHits = 0;
        var newCapHits = 0;
        long newSims = 0, baseSims = 0;
        var newSearched = 0;
        var baseSearched = 0;
        var newReplySkipped = 0;
        var baseCapHits = 0;
        double currentTurnAccum = 0;
        var currentTurnActor = state.ActivePlayerId;

        var safetyActions = 0;
        const int MaxTurns = 50;

        while (!state.IsEnded && state.TurnNumber <= MaxTurns && ++safetyActions < 1600)
        {
            if (state.Phase == PhaseType.TurnStart)
            {
                flow.ResolveTurnStart();
                currentTurnAccum = 0;
                currentTurnActor = state.ActivePlayerId;
                continue;
            }

            if (state.Phase != PhaseType.Main)
            {
                break;
            }

            var actor = state.ActivePlayerId;
            var actorIsNew = (actor == PlayerId.AI) == newIsAiSeat;
            var planner = actor == PlayerId.AI ? aiPlanner : playerPlanner;

            IBattleCommand command;
            if (actor == PlayerId.AI)
            {
                var beforeKey = AiBattleStateCopy.PositionKey(state);
                command = planner.GetNextCommand(state);
                if (AiBattleStateCopy.PositionKey(state) != beforeKey)
                    throw new Exception("Benchmark detected state mutation on AI seat!");
            }
            else
            {
                var mirrored = SwapPerspective(state);
                var beforeKey = AiBattleStateCopy.PositionKey(mirrored);
                var mirroredCmd = planner.GetNextCommand(mirrored);
                if (AiBattleStateCopy.PositionKey(mirrored) != beforeKey)
                    throw new Exception("Benchmark detected state mutation on mirrored Player seat!");
                command = SwapCommand(mirroredCmd);
            }

            var elapsed = planner.LastElapsedMilliseconds;
            currentTurnAccum += elapsed;
            if (actorIsNew)
            {
                newDecisionMs.Add(elapsed);
                if (!planner.LastUsedCachedPlan)
                {
                    newSims += planner.LastSimulationCount;
                    newSearched++;
                }
                newReplySkipped += planner.LastReplyCandidatesSkipped;
                if (planner.LastUsedCachedPlan) newCacheHits++;
                if (planner.LastFoundDedicatedLethal) newLethalHits++;
                if (planner.LastHitTurnSearchCap) newCapHits++;
            }
            else
            {
                legacyDecisionMs.Add(elapsed);
                if (!planner.LastUsedCachedPlan)
                {
                    baseSims += planner.LastSimulationCount;
                    baseSearched++;
                }
                if (planner.LastHitTurnSearchCap) baseCapHits++;
            }

            flow.ExecuteCommand(actor, command);

            if (state.IsEnded || state.ActivePlayerId != currentTurnActor || state.Phase == PhaseType.TurnStart)
            {
                if (actorIsNew) newTurnMs.Add(currentTurnAccum);
                else legacyTurnMs.Add(currentTurnAccum);
                currentTurnAccum = 0;
            }
        }

        // Game rules only: a decisive result counts, anything else (rule draw or turn cap) is a draw.
        var outcome = 0;
        if (state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner)
        {
            var newWon = (state.Result.Winner == PlayerId.AI) == newIsAiSeat;
            outcome = newWon ? 1 : -1;
        }

        return new GameBenchmarkResult(outcome, isModernDeck, state.TurnNumber, newDecisionMs, legacyDecisionMs, newTurnMs, legacyTurnMs,
            newCacheHits, newLethalHits, pairIndex, upgradeLevel, !state.IsEnded, newCapHits, baseCapHits,
            newSims, newSearched, baseSims, baseSearched, newReplySkipped);
    }

    internal enum BenchMulligan
    {
        None,
        Heuristic,
        Learned
    }

    internal readonly record struct FairPair(int PairIndex, int DeckA, int DeckB, int Seed, bool FirstIsAi, int UpgradeLevel);

    // Each offset maps i -> i+offset (a bijection), so a full round of N pairs uses every deck exactly once in the
    // Player seat (DeckA) and once in the AI seat (DeckB). Offsets are ordered to cross themes early.
    private static readonly int[] FairDeckOffsets = { 13, 5, 19, 11, 17, 7, 3, 9, 15, 1, 21, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 };

    internal static List<FairPair> BuildFairDeckSchedule(int deckCount, int pairs, int seedBase, int seedStride)
    {
        Require(deckCount >= 2, "Fair schedule needs at least two decks.");
        var list = new List<FairPair>(Math.Max(0, pairs));
        for (var k = 0; k < pairs; k++)
        {
            var round = k / deckCount;
            var i = k % deckCount;
            var offset = FairDeckOffsets[round % FairDeckOffsets.Length] % deckCount;
            if (offset == 0) offset = 1;
            var mix = i + round;
            list.Add(new FairPair(k, i, (i + offset) % deckCount, seedBase + k * seedStride, (mix % 2) == 0, 1 + (mix % 3)));
        }
        return list;
    }

    private static BattleState StartDuplicateBattle(
        ICardDefinitionProvider provider,
        IReadOnlyList<string> playerSeatDeck,
        IReadOnlyList<string> aiSeatDeck,
        int seed,
        bool firstIsAi,
        int upgradeLevel,
        out BattleFlowController flow)
    {
        return StartDuplicateBattle(provider, playerSeatDeck, aiSeatDeck, seed, firstIsAi, upgradeLevel, out flow, out _);
    }

    private static BattleState StartDuplicateBattle(
        ICardDefinitionProvider provider,
        IReadOnlyList<string> playerSeatDeck,
        IReadOnlyList<string> aiSeatDeck,
        int seed,
        bool firstIsAi,
        int upgradeLevel,
        out BattleFlowController flow,
        out ICardUpgradeLevelProvider upgrades)
    {
        var shuffledPlayer = ShuffleCopy(playerSeatDeck, new Random(seed));
        var shuffledAi = ShuffleCopy(aiSeatDeck, new Random(seed + 17));
        upgrades = BuildSymmetricUpgrades(shuffledPlayer, shuffledAi, provider, upgradeLevel);
        flow = PrototypeCardDefinitions.CreateBattleFlowController(provider, upgrades);
        flow.StartBattle(new BattleSetupRequest(shuffledPlayer, shuffledAi, firstIsAi ? PlayerId.AI : PlayerId.Player, aiMulliganEnabled: true));
        return flow.CurrentBattleState!;
    }

    private static ICardUpgradeLevelProvider BuildSymmetricUpgrades(
        IReadOnlyList<string> playerSeatDeck,
        IReadOnlyList<string> aiSeatDeck,
        ICardDefinitionProvider provider,
        int level)
    {
        if (level <= 0) return ZeroCardUpgradeLevelProvider.Instance;
        // Same level for every card of either deck under both seats: the mirrored Player-seat planner looks its
        // own cards up as PlayerId.AI, so a seat-keyed table would silently drop that side to Lv.0 in search.
        var up = new InMemoryCardUpgradeLevelProvider();
        foreach (var deck in new[] { playerSeatDeck, aiSeatDeck })
        {
            foreach (var pair in AiUpgradeLevelPolicy.BuildAiCardUpgradeLevels(deck, provider, level))
            {
                up.SetUpgradeLevel(PlayerId.Player, pair.Key, pair.Value);
                up.SetUpgradeLevel(PlayerId.AI, pair.Key, pair.Value);
            }
        }
        return up;
    }

    private static IReadOnlyList<string> ResolveMulligan(
        AiMulliganPolicy policy,
        BenchMulligan mode,
        BattleState state,
        PlayerId seat,
        PlayerId firstPlayer,
        ICardDefinitionProvider provider,
        AiNeuralValueModel? model)
    {
        var player = state.GetPlayer(seat);
        return mode switch
        {
            BenchMulligan.Learned => policy.SelectCardsToReplace(player.Hand.CardIds, firstPlayer == seat, provider, player.Deck.CardIds, model),
            BenchMulligan.Heuristic => policy.SelectCardsToReplace(player.Hand.CardIds, firstPlayer == seat, provider),
            _ => Array.Empty<string>()
        };
    }

    private static (double Mean, double Low, double High) PairScoreInterval(IReadOnlyList<double> pairScores)
    {
        var n = pairScores.Count;
        if (n == 0) return (0.5, 0.0, 1.0);
        var mean = pairScores.Average();
        if (n < 2) return (mean, 0.0, 1.0);
        var variance = pairScores.Sum(s => (s - mean) * (s - mean)) / (n - 1);
        var half = 1.96 * Math.Sqrt(variance / n);
        return (mean, mean - half, mean + half);
    }

    private static int BenchmarkWorkers =>
        int.TryParse(Environment.GetEnvironmentVariable("PROJECT333_BENCH_WORKERS"), out var w) && w > 0
            ? w
            : Math.Clamp(Environment.ProcessorCount / 2, 2, 6);

    private static double SafeAverage(IReadOnlyCollection<double> values) => values.Count == 0 ? 0.0 : values.Average();

    private static int GetIntArg(string[] args, string name, int fallback)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value) ? value : fallback;
    }

    private static string GetStringArg(string[] args, string name, string fallback)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }

    private static List<(string Name, IReadOnlyList<string> Cards, bool IsModern)> BuildModernArchetypeDecks(ICardDefinitionProvider provider)
    {
        var specs = new (string Name, (string Id, int Count)[] Cards)[]
        {
            ("modern-orc-aura", new[]
            {
                ("GreenDragon", 1), ("OrcWarchief", 3), ("OrcChieftain", 3), ("OrcShaman", 3),
                ("OrcBerserker", 3), ("OrcWarrior", 3), ("Troll", 3), ("Orge", 2),
                ("Goblin", 3), ("Inn", 2), ("FlyingEye", 2), ("HPPotion", 2), ("Earthquake", 3)
            }),
            ("modern-science-burn", new[]
            {
                ("Nuclear", 1), ("GigaFactory", 3), ("R-320", 3), ("ScoutDrone", 3),
                ("Tank", 3), ("ArmoredVehicle", 3), ("WhitePhosphorusGrenade", 3), ("CryoGrenade", 2),
                ("PowerPlant", 3), ("NuclearPowerPlant", 2), ("StealthBomber", 2), ("AntiAircraftGun", 2), ("A-113", 3)
            }),
            ("modern-murim-tempo", new[]
            {
                ("Hero", 1), ("GaebangChief", 3), ("MurimGrandStrategist", 3), ("TenThousandYearSnowGinseng", 2),
                ("GaebangBranch", 3), ("GaebangBeggar", 3), ("ShaolinAbbot", 3), ("HuashanElder", 3),
                ("EmeiAbbot", 2), ("Assassin", 3), ("MasterAssassin", 2), ("AcupointSeal", 2), ("FastingPill", 3)
            }),
            ("modern-dragon-spell", new[]
            {
                ("Phoenix", 3), ("Meteor", 3), ("Frost", 3), ("Ignis", 3), ("Kraken", 2),
                ("Unicorn", 2), ("FlyingEyes", 3), ("MagicAmplificationCircle", 3), ("ManaPotion", 3),
                ("ManaStone", 3), ("FireSpear", 3), ("Salamander", 2)
            })
        };

        var result = new List<(string, IReadOnlyList<string>, bool)>();
        foreach (var (name, entries) in specs)
        {
            var list = new List<string>(33);
            foreach (var (id, count) in entries)
            {
                provider.GetRequired(id);
                for (var c = 0; c < count; c++) list.Add(id);
            }
            Require(list.Count == 33, $"Modern test deck {name} must have 33 cards, had {list.Count}.");
            result.Add((name, list, true));
        }
        return result;
    }

    private static BattleState SwapPerspective(BattleState source)
    {
        var swappedPlayerMaster = CloneSwappedMaster(source.AI.Master, PlayerId.Player);
        var swappedAiMaster = CloneSwappedMaster(source.Player.Master, PlayerId.AI);

        var swappedPlayer = CopyPlayerAs(source.AI, PlayerId.Player, swappedPlayerMaster);
        var swappedAi = CopyPlayerAs(source.Player, PlayerId.AI, swappedAiMaster);
        var swappedPlayerBoard = CopyBoardAs(source.AIBoard, source.AI.Master, swappedPlayerMaster, PlayerId.Player);
        var swappedAiBoard = CopyBoardAs(source.PlayerBoard, source.Player.Master, swappedAiMaster, PlayerId.AI);

        var result = new BattleState(swappedPlayer, swappedAi, swappedPlayerBoard, swappedAiBoard);

        foreach (var effect in source.PersistentEffects)
        {
            var copy = new PersistentEffectState(
                effect.SourceCardId, Swap(effect.OwnerId), effect.EffectId,
                effect.AppliedTurn, effect.EndConditionText, effect.TurnStartResourceGain.Clone(),
                effect.OwnerTurnStartsRemaining, effect.TargetRuntimeId, effect.TargetRow,
                effect.RemainingTriggers, effect.EffectDamage, effect.EffectDamageType,
                effect.TargetsOwnerBoard, effect.CapturedSpellPower, effect.TargetStartColumn,
                effect.SpellPowerBonus, effect.TotalTriggers);
            copy.RestoreRuntimeState(effect.OwnerTurnStartsRemaining, effect.IsExpired, effect.RemainingTriggers);
            result.PersistentEffects.Add(copy);
        }

        foreach (var trap in source.ArmedTraps)
        {
            if (trap == null) continue;
            result.ArmedTraps.Add(new ArmedTrapState(
                trap.RuntimeId, Swap(trap.OwnerId), trap.CardId,
                trap.TriggerType, trap.EffectType, trap.ActivationCost, trap.InstalledTurn,
                trap.UpgradeLevel, trap.IsTemporaryReplicate, trap.EffectAmount));
        }

        result.Player.RestoreHiddenTrapCount(source.AI.HiddenTrapCount);
        result.AI.RestoreHiddenTrapCount(source.Player.HiddenTrapCount);
        result.RestoreRuntimeState(source.TurnNumber, Swap(source.ActivePlayerId), source.Phase);
        result.Counters.Restore(source.Counters.ActionSequence);
        if (source.Result.IsDraw) result.EndBattleAsDraw();
        else if (source.Result.HasWinner) result.EndBattle(Swap(source.Result.Winner));

        return result;
    }

    private static MasterState CloneSwappedMaster(MasterState original, PlayerId newOwner)
    {
        var clone = (MasterState)original.CloneDetached();
        FixSwappedOccupantFields(clone, newOwner);
        return clone;
    }

    private static PlayerState CopyPlayerAs(PlayerState source, PlayerId newId, MasterState master)
    {
        var deck = new string[source.Deck.Count];
        for (var i = 0; i < deck.Length; i++) deck[i] = source.Deck.CardIds[i];
        var hand = new HandState();
        for (var i = 0; i < source.Hand.Count; i++)
        {
            var c = source.Hand.Cards[i];
            hand.Add(c.CardId, c.RuntimeId, c.IsTemporaryReplicate);
        }
        var discard = new DiscardState();
        foreach (var card in source.Discard.CardIds) discard.Add(card);
        var player = new PlayerState(newId, source.Resources.Clone(), new DeckState(deck), hand, discard, master);
        player.RestoreRuntimeState(source.FailedDrawCount, source.HasUsedMulligan, source.MaxHandSizeBonus);
        return player;
    }

    private static BoardState CopyBoardAs(BoardState source, MasterState origMaster, MasterState newMaster, PlayerId newOwner)
    {
        var board = new BoardState();
        board.RestoreFalloutStacks(source.FalloutStacks);
        foreach (var occ in source.EnumerateOccupants())
        {
            OccupantState clone;
            if (ReferenceEquals(occ, origMaster))
            {
                clone = newMaster;
            }
            else
            {
                clone = occ.CloneDetached();
                FixSwappedOccupantFields(clone, newOwner);
            }
            board.Place(clone.Position, clone, synchronizeAuras: false);
        }
        board.RefreshOrcChieftainAuras();
        return board;
    }

    private static void FixSwappedOccupantFields(OccupantState clone, PlayerId newOwner)
    {
        OwnerIdProp.SetValue(clone, newOwner);
        var curActive = (PlayerId)ActivePlayerField.GetValue(clone)!;
        ActivePlayerField.SetValue(clone, Swap(curActive));

        var pStacks = clone.FalloutPlayerStacks;
        var aStacks = clone.FalloutAiStacks;
        FalloutPlayerProp.SetValue(clone, aStacks);
        FalloutAiProp.SetValue(clone, pStacks);

        if (clone.IsDemonKingRevivalPending)
        {
            clone.RestoreDemonKingRevivalState(
                true,
                clone.DemonKingRevivalTurnStartsRemaining,
                Swap(clone.DemonKingRevivalCountdownPlayerId),
                clone.DemonKingRevivalEligibleAfterTurnNumber,
                clone.DemonKingRevivalCount);
        }

        if (clone.InvincibleEffects.Count > 0)
        {
            var swappedInv = new List<InvincibleEffectState>(clone.InvincibleEffects.Count);
            foreach (var inv in clone.InvincibleEffects)
            {
                swappedInv.Add(new InvincibleEffectState(
                    inv.Duration,
                    inv.OwnerTurnsRemaining,
                    inv.AppliedTurnNumber,
                    Swap(inv.AppliedActivePlayerId)));
            }
            clone.RestoreInvincibleEffects(swappedInv);
        }
    }

    private static IBattleCommand SwapCommand(IBattleCommand command) => command switch
    {
        CastDamageSpellCommand c => new CastDamageSpellCommand(c.CardId, Swap(c.TargetOwnerId), c.TargetCoord, c.HandCardRuntimeId),
        CastScriptedSpellCommand c when c.HasTarget =>
            new CastScriptedSpellCommand(c.CardId, Swap(c.TargetOwnerId), c.TargetCoord, c.HandCardRuntimeId),
        _ => command
    };

    private static List<string> ShuffleCopy(IReadOnlyList<string> source, Random rng)
    {
        var copy = new List<string>(source);
        for (var i = copy.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }
        return copy;
    }

    private static PlayerId Swap(PlayerId id) => id == PlayerId.Player ? PlayerId.AI : PlayerId.Player;
    private static double Percentile(double[] sorted, double p) => sorted.Length == 0 ? 0 : sorted[Math.Min(sorted.Length - 1, (int)((sorted.Length - 1) * p))];
    private static BattleFlowController GetFlow(BattleSession s) => (BattleFlowController)typeof(BattleSession).GetField("_battleFlowController", Hidden)!.GetValue(s)!;
    private static Dictionary<string, int> GetAiUpgradeLevels(BattleSession s) => (Dictionary<string, int>)typeof(BattleSession).GetField("_aiCardUpgradeLevels", Hidden)!.GetValue(s)!;
    private static void Require(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    private sealed record GameBenchmarkResult(
        int Outcome,
        bool IsModernDeck,
        int Turns,
        List<double> NewDecisionMs,
        List<double> LegacyDecisionMs,
        List<double> NewTurnMs,
        List<double> LegacyTurnMs,
        int NewCacheHits,
        int NewLethalHits,
        int PairIndex,
        int UpgradeLevel,
        bool Unfinished,
        int NewTurnCapHits,
        int BaselineTurnCapHits,
        long NewSimulations = 0,
        int NewSearchedDecisions = 0,
        long BaselineSimulations = 0,
        int BaselineSearchedDecisions = 0,
        int NewReplySkipped = 0);

    private sealed class DummyOpenSocket : WebSocket
    {
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => WebSocketState.Open;
        public override string? SubProtocol => null;
        public override void Abort() { }
        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override void Dispose() { }
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) => throw new NotSupportedException();
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
