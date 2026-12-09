using System.Diagnostics;
using System.Text;
using Project333.AiTrainer;
using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Services;

// Offline Self-Play Trainer for After333 Phase-2 Neural Value/Policy AI.
// Runs locally on CPU using the exact live game rules & 42 fixed decks from pve_ai_decks.json.
// Never opens a socket, touches a database, or affects production.

int generations = GetIntArg(args, "--generations", 3);
int gamesPerGen = GetIntArg(args, "--games-per-gen", 1200);
int arenaPairs = GetIntArg(args, "--arena-pairs", 42); // one full duplicate round over the 42 fixed decks
int workers = GetIntArg(args, "--workers", Math.Max(2, Environment.ProcessorCount - 1));
string outputPath = GetStringArg(args, "--output",
    Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
        "Assets", "Project333", "Resources", "Project333", "Data", AiNeuralValueModel.DefaultFileName)));

var db = PrototypeCardDefinitions.LoadCardDefinitionDatabase();
var provider = db.CreateProvider();
var catalog = PveAiDeckCatalog.Default;
var decks = catalog.Decks;
string playerDecksPath = GetStringArg(args, "--player-decks", string.Empty);
var draftPool = new DraftDeckPool(db, playerDecksPath);

Console.WriteLine("======================================================================");
Console.WriteLine($"After333 Offline Self-Play Trainer (Package F — 184/44/48 Residual+BCE+LearnedMulligan MLP)");
Console.WriteLine($"  Decks       : {decks.Count} fixed decks from pve_ai_decks.json");
Console.WriteLine(draftPool.HasPlayerDecks
    ? $"  Draft Mix   : 55% Fixed 42 | 25% Real-Weights Sim Draft | 20% Real Player Draft ({draftPool.ValidatedPlayerDeckCount} validated, {draftPool.SkippedPlayerDeckCount} skipped)"
    : $"  Draft Mix   : 70% Fixed 42 | 30% Real-Weights Sim Draft (no --player-decks loaded)");
Console.WriteLine($"  Generations : {generations} x {gamesPerGen} self-play games/gen ({workers} CPU workers)");
Console.WriteLine($"  Arena Gate  : {arenaPairs * 2} mirrored games/gen ({arenaPairs} pairs)");
Console.WriteLine($"  Output      : {outputPath}");
Console.WriteLine("======================================================================");

var totalWatch = Stopwatch.StartNew();
var replayValues = new List<ValueSample>(gamesPerGen * 40);
var replayActions = new List<ActionSample>(gamesPerGen * 50);
var replayMulligans = new List<MulliganSample>(gamesPerGen * 4);
const int MaxReplayValues = 380000;
const int MaxReplayActions = 480000;
const int MaxReplayMulligans = 40000;
string prevModelPath = GetStringArg(args, "--compare-prev", string.Empty);
string warmStartPath = GetStringArg(args, "--warm-start", string.Empty);
string leaguePathsArg = GetStringArg(args, "--league", string.Empty);

AiNeuralValueModel? championModel = null;
var historicalLeague = new List<AiNeuralValueModel>();
int accumulatedGames = 0;
int startGenOffset = 0;
if (!string.IsNullOrWhiteSpace(warmStartPath) && File.Exists(warmStartPath))
{
    championModel = AiNeuralValueModel.FromJson(File.ReadAllText(warmStartPath, Encoding.UTF8));
    historicalLeague.Add(championModel);
    accumulatedGames = championModel.TrainedGames;
    startGenOffset = championModel.Generation;
    Console.WriteLine($"  Warm-Start  : Loaded Gen {championModel.Generation} ({championModel.InputSize}/{championModel.ActionInputSize}-dim, leaky={championModel.LeakySlope:F2}, res={championModel.ResidualScale:F2}, {championModel.TrainedGames} games) as initial teacher.");
}
if (!string.IsNullOrWhiteSpace(leaguePathsArg))
{
    foreach (var rawPath in leaguePathsArg.Split(';', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = rawPath.Trim();
        if (File.Exists(p))
        {
            var hm = AiNeuralValueModel.FromJson(File.ReadAllText(p, Encoding.UTF8));
            historicalLeague.Add(hm);
            Console.WriteLine($"  League Pool : Added Gen {hm.Generation} ({hm.InputSize}/{hm.ActionInputSize}-dim) from {Path.GetFileName(p)}.");
        }
    }
}
var phase1Baseline = new AiSearchOptions(); // Phase-1 tactical heuristic (NeuralValueWeight = 0)
var legacyBaseline = AiSearchOptions.CreateLegacyThreeBeam();

for (var gen = 1; gen <= generations; gen++)
{
    var globalGen = startGenOffset + gen;
    Console.WriteLine($"\n--- Generation {globalGen} (step {gen}/{generations}): Generating {gamesPerGen} League self-play games (teacher={(championModel == null ? "Phase-1 Heuristic" : $"Gen {championModel.Generation} Neural")}, leaguePool={historicalLeague.Count}) ---");
    var batch = SelfPlayGameRunner.GenerateGames(
        provider, decks, championModel, gamesPerGen,
        baseSeed: 100000 * globalGen + 7777, workerCount: workers,
        historicalPool: historicalLeague,
        draftPool: draftPool);
    accumulatedGames += batch.GamesPlayed;

    Console.WriteLine($"  Generated {batch.GamesPlayed} games (fixed={batch.FixedDeckGames}, simDraft={batch.SimDraftGames}, realPlayer={batch.PlayerDraftGames} | {batch.DecisiveGames} decisive, avg {batch.AverageTurns:F1} turns) in {batch.ElapsedSeconds:F1}s => {batch.ValueSamples.Count} value, {batch.ActionSamples.Count} action, {batch.MulliganSamples.Count} mulligan samples.");

    // Maintain a rolling multi-generation replay buffer so later generations stay grounded while sharpening strategy.
    replayValues.AddRange(batch.ValueSamples);
    if (replayValues.Count > MaxReplayValues)
        replayValues.RemoveRange(0, replayValues.Count - MaxReplayValues);
    replayActions.AddRange(batch.ActionSamples);
    if (replayActions.Count > MaxReplayActions)
        replayActions.RemoveRange(0, replayActions.Count - MaxReplayActions);
    replayMulligans.AddRange(batch.MulliganSamples);
    if (replayMulligans.Count > MaxReplayMulligans)
        replayMulligans.RemoveRange(0, replayMulligans.Count - MaxReplayMulligans);

    Console.WriteLine($"  Training Package-F Residual+BCE+Mulligan MLP on replay buffer ({replayValues.Count} value, {replayActions.Count} action, {replayMulligans.Count} mulligan samples)...");
    var trainWatch = Stopwatch.StartNew();
    var candidate = NeuralMlpTrainer.Train(
        replayValues, replayActions, replayMulligans, generation: globalGen, totalGamesAccumulated: accumulatedGames);
    Console.WriteLine($"  Training done in {trainWatch.Elapsed.TotalSeconds:F1}s | bestValMSE={candidate.ValidationLoss:F4} | valSignAcc={candidate.ValidationAccuracy * 100f:F1}% | mulliganAcc={candidate.MulliganValidationAccuracy * 100f:F1}%.");

    // Arena Gate vs Phase-1 Heuristic (and vs previous champion if one exists)
    var candOpts = AiSearchOptions.CreatePhaseTwoNeural(candidate, valueWeight: 160.0, replyValueWeight: 65.0);
    var vsPhase1 = SelfPlayGameRunner.RunArenaMatch(
        provider, decks, candOpts, true, phase1Baseline, true,
        pairs: arenaPairs, baseSeed: 700000 + globalGen * 1000, workerCount: Math.Min(workers, 6));
    Console.WriteLine($"  [Arena vs Phase-1]  Gen {globalGen}: {vsPhase1.CandidateWins}W - {vsPhase1.BaselineWins}L - {vsPhase1.Draws}D (WinRate={vsPhase1.WinRatePercent:F1}%) | avgTurn={vsPhase1.CandidateAvgTurnMs:F1}ms vs {vsPhase1.BaselineAvgTurnMs:F1}ms ({vsPhase1.ElapsedSeconds:F1}s)");

    if (championModel == null)
    {
        championModel = candidate;
        historicalLeague.Add(candidate);
        Console.WriteLine($"  => Promoted Gen {globalGen} as initial Neural Champion.");
    }
    else
    {
        var champOpts = AiSearchOptions.CreatePhaseTwoNeural(championModel, valueWeight: 160.0, replyValueWeight: 65.0);
        var vsChamp = SelfPlayGameRunner.RunArenaMatch(
            provider, decks, candOpts, true, champOpts, true,
            pairs: arenaPairs, baseSeed: 800000 + globalGen * 1000, workerCount: Math.Min(workers, 6));
        Console.WriteLine($"  [Arena vs Gen {championModel.Generation}] Gen {globalGen}: {vsChamp.CandidateWins}W - {vsChamp.BaselineWins}L - {vsChamp.Draws}D (WinRate={vsChamp.WinRatePercent:F1}%)");
        // Always allow a full-buffer model (gen >= 3, >= 3x samples) to replace an early small-buffer champion
        // if it stays competitive (>= 48.5%) and improves validation loss, preventing Gen-1 arena flukes from
        // discarding a 300k-sample final model.
        var prevChampValMse = championModel.ValidationLoss;
        var fullBufferUpgrade = gen >= 3 && candidate.TrainedSamples >= championModel.TrainedSamples * 2 &&
            candidate.ValidationLoss < prevChampValMse && vsChamp.WinRatePercent >= 48.5;
        if (vsChamp.WinRatePercent >= 50.0 || fullBufferUpgrade)
        {
            championModel = candidate;
            historicalLeague.Add(candidate);
            Console.WriteLine(fullBufferUpgrade && vsChamp.WinRatePercent < 50.0
                ? $"  => Promoted Gen {globalGen} (full-buffer valMSE {candidate.ValidationLoss:F4} < {prevChampValMse:F4}) as new Neural Champion!"
                : $"  => Promoted Gen {globalGen} as new Neural Champion!");
        }
        else
        {
            Console.WriteLine($"  => Kept Gen {championModel.Generation} as Champion.");
        }
    }
}

if (championModel == null) throw new Exception("Training failed to produce a champion model.");

// Weight & Dynamic Phase Blend calibration sweep on held-out seeds across all 42 real decks!
Console.WriteLine("\n--- Calibrating Neural Blend Weights (Static vs Dynamic Phase Blend) on Held-Out 42-Deck Matchups ---");
var bestValW = 160.0;
var bestRepW = 65.0;
var bestDyn = false;
var bestWr = -1.0;
foreach (var (vw, rw, dyn) in new[]
{
    (140.0, 55.0, false),
    (160.0, 65.0, false),
    (140.0, 55.0, true),
    (160.0, 65.0, true),
    (175.0, 70.0, true)
})
{
    var opts = AiSearchOptions.CreatePhaseTwoNeural(championModel, valueWeight: vw, replyValueWeight: rw, useDynamicPhaseBlend: dyn);
    var res = SelfPlayGameRunner.RunArenaMatch(
        provider, decks, opts, true, legacyBaseline, false,
        pairs: Math.Max(30, arenaPairs), baseSeed: 950000, workerCount: Math.Min(workers, 6));
    Console.WriteLine($"  [Blend vw={vw,3:F0}, rw={rw,2:F0}, dyn={(dyn ? "ON " : "OFF")} vs Legacy 3-Beam] {res.CandidateWins}W - {res.BaselineWins}L - {res.Draws}D (WinRate={res.WinRatePercent:F1}%) | avgTurn={res.CandidateAvgTurnMs:F1}ms vs {res.BaselineAvgTurnMs:F1}ms");
    if (res.WinRatePercent > bestWr)
    {
        bestWr = res.WinRatePercent;
        bestValW = vw;
        bestRepW = rw;
        bestDyn = dyn;
    }
}

if (!string.IsNullOrWhiteSpace(prevModelPath) && File.Exists(prevModelPath))
{
    var prevModel = AiNeuralValueModel.FromJson(File.ReadAllText(prevModelPath, Encoding.UTF8));
    var prevOpts = AiSearchOptions.CreatePhaseTwoNeural(prevModel, valueWeight: 160.0, replyValueWeight: 65.0, useDynamicPhaseBlend: false);
    Console.WriteLine($"\n--- Head-to-Head vs Previous Saved Model ({Path.GetFileName(prevModelPath)}, Gen {prevModel.Generation}, {prevModel.TrainedGames} games) ---");
    foreach (var dyn in new[] { false, true })
    {
        var newOpts = AiSearchOptions.CreatePhaseTwoNeural(championModel, valueWeight: 160.0, replyValueWeight: 65.0, useDynamicPhaseBlend: dyn);
        var vsPrev = SelfPlayGameRunner.RunArenaMatch(
            provider, decks, newOpts, true, prevOpts, true,
            pairs: Math.Max(50, arenaPairs), baseSeed: 980000, workerCount: Math.Min(workers, 6));
        Console.WriteLine($"  [NEW Gen {championModel.Generation} (dyn={(dyn ? "ON " : "OFF")}) vs PREV Gen {prevModel.Generation}] {vsPrev.CandidateWins}W - {vsPrev.BaselineWins}L - {vsPrev.Draws}D (WinRate={vsPrev.WinRatePercent:F1}%) | avgTurn={vsPrev.CandidateAvgTurnMs:F1}ms vs {vsPrev.BaselineAvgTurnMs:F1}ms ({vsPrev.ElapsedSeconds:F1}s)");
    }
}

var outDir = Path.GetDirectoryName(outputPath);
if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);
var json = championModel.ToJson();
File.WriteAllText(outputPath, json, new UTF8Encoding(false));
var roundTrip = AiNeuralValueModel.FromJson(File.ReadAllText(outputPath, Encoding.UTF8));
Console.WriteLine($"\nSaved verified model to {outputPath} ({new FileInfo(outputPath).Length / 1024.0:F1} KB, Gen {roundTrip.Generation}, {roundTrip.InputSize}/{roundTrip.ActionInputSize}/{roundTrip.MulliganInputSize}-dim, leaky={roundTrip.LeakySlope:F2}, res={roundTrip.ResidualScale:F2}, {roundTrip.TrainedGames} games, valMSE={roundTrip.ValidationLoss:F4}, valAcc={roundTrip.ValidationAccuracy * 100f:F1}%, mulAcc={roundTrip.MulliganValidationAccuracy * 100f:F1}%).");
Console.WriteLine($"Recommended blend: NeuralValueWeight={bestValW:F0}, NeuralReplyValueWeight={bestRepW:F0}, UseDynamicPhaseNeuralBlend={bestDyn} (Legacy WinRate={bestWr:F1}%).");
Console.WriteLine($"Total training wall time: {totalWatch.Elapsed.TotalSeconds:F1}s.");

static int GetIntArg(string[] args, string flag, int fallback)
{
    for (var i = 0; i < args.Length - 1; i++)
        if (args[i] == flag && int.TryParse(args[i + 1], out var v)) return v;
    return fallback;
}

static string GetStringArg(string[] args, string flag, string fallback)
{
    for (var i = 0; i < args.Length - 1; i++)
        if (args[i] == flag && !string.IsNullOrWhiteSpace(args[i + 1])) return args[i + 1];
    return fallback;
}
