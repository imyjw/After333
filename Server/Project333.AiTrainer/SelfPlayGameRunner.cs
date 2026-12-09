using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Project333.PvpServer.BattleSessions;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.AiTrainer;

internal sealed record ValueSample(int GameId, float[] Features, float Target);
internal sealed record ActionSample(int GameId, float[] ActionFeatures, float Target);
internal sealed record MulliganSample(int GameId, float[] Features, float Target);

internal sealed record SelfPlayBatch(
    List<ValueSample> ValueSamples,
    List<ActionSample> ActionSamples,
    List<MulliganSample> MulliganSamples,
    int GamesPlayed,
    int DecisiveGames,
    double AverageTurns,
    double ElapsedSeconds,
    int FixedDeckGames = 0,
    int SimDraftGames = 0,
    int PlayerDraftGames = 0);

internal sealed record ArenaSummary(
    int CandidateWins,
    int BaselineWins,
    int Draws,
    double WinRatePercent,
    double CandidateAvgTurnMs,
    double BaselineAvgTurnMs,
    double ElapsedSeconds);

internal static class SelfPlayGameRunner
{
    private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly PropertyInfo OwnerIdProp = typeof(OccupantState).GetProperty(nameof(OccupantState.OwnerId))!;
    private static readonly FieldInfo ActivePlayerField = typeof(OccupantState).GetField("_currentActivePlayerId", Hidden)!;
    private static readonly PropertyInfo FalloutPlayerProp = typeof(OccupantState).GetProperty(nameof(OccupantState.FalloutPlayerStacks))!;
    private static readonly PropertyInfo FalloutAiProp = typeof(OccupantState).GetProperty(nameof(OccupantState.FalloutAiStacks))!;
    // Same offsets as AiOverhaulBenchmarkChecks.FairDeckOffsets: each round pairs deck i with deck i+offset.
    private static readonly int[] ArenaDeckOffsets = { 13, 5, 19, 11, 17, 7, 3, 9, 15, 1, 21, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 };

    public static SelfPlayBatch GenerateGames(
        ICardDefinitionProvider provider,
        IReadOnlyList<PveAiDeck> decks,
        AiNeuralValueModel? teacherModel,
        int gameCount,
        int baseSeed,
        int workerCount,
        double teacherValueWeight = 140.0,
        double teacherReplyWeight = 55.0,
        IReadOnlyList<AiNeuralValueModel>? historicalPool = null,
        DraftDeckPool? draftPool = null)
    {
        var wall = Stopwatch.StartNew();
        var valueBag = new ConcurrentBag<List<ValueSample>>();
        var actionBag = new ConcurrentBag<List<ActionSample>>();
        var mulliganBag = new ConcurrentBag<List<MulliganSample>>();
        var decisiveCount = 0;
        var totalTurns = 0;
        var fixedDeckGames = 0;
        var simDraftGames = 0;
        var playerDraftGames = 0;

        Parallel.For(0, gameCount, new ParallelOptions { MaxDegreeOfParallelism = workerCount }, gameIdx =>
        {
            var seed = baseSeed + gameIdx * 97 + 13;
            var rng = new Random(seed);
            // Package E3 — 3-Tier Mixed Draft Self-Play:
            //   When real player decks are loaded: 55% Fixed 42 vs Fixed 42 | 25% Fixed 42 vs Real-Weights Sim Draft | 20% Fixed 42 vs Real Player Draft
            //   Fallback (no player decks file):   70% Fixed 42 vs Fixed 42 | 30% Fixed 42 vs Real-Weights Sim Draft
            IReadOnlyList<string> deckACards;
            IReadOnlyList<string> deckBCards;
            var slot20 = gameIdx % 20;
            // Which seat gets the fixed deck must not follow gameIdx parity: the league buckets below pick the
            // non-champion seat by parity, which used to hand the champion the drafted/real deck every time.
            var fixedDeckInPlayerSeat = ((gameIdx / 20) % 2) == 0;
            var hasRealPlayerDecks = draftPool != null && draftPool.HasPlayerDecks;
            var fixedCutoff = hasRealPlayerDecks ? 11 : (draftPool != null ? 14 : 20);
            var simDraftCutoff = hasRealPlayerDecks ? 16 : 20;

            if (slot20 < fixedCutoff || draftPool == null)
            {
                // Stratified 42-deck pairing so every fixed deck (including all 9 Machine decks) gets uniform coverage.
                deckACards = decks[gameIdx % decks.Count].CardIds;
                deckBCards = decks[(gameIdx / decks.Count * 7 + rng.Next(decks.Count)) % decks.Count].CardIds;
                Interlocked.Increment(ref fixedDeckGames);
            }
            else if (slot20 < simDraftCutoff)
            {
                var fixedDeck = decks[gameIdx % decks.Count].CardIds;
                var draftRng = new Random(unchecked((seed + 1337) * 73856093 ^ (gameIdx * 19349663)));
                var simDraft = draftPool.BuildSimulatedDraftDeck(gameIdx, draftRng, out _);
                if (fixedDeckInPlayerSeat) { deckACards = fixedDeck; deckBCards = simDraft; }
                else { deckACards = simDraft; deckBCards = fixedDeck; }
                Interlocked.Increment(ref simDraftGames);
            }
            else
            {
                var fixedDeck = decks[gameIdx % decks.Count].CardIds;
                var playerDeck = draftPool.SamplePlayerDeck(rng);
                if (fixedDeckInPlayerSeat) { deckACards = fixedDeck; deckBCards = playerDeck; }
                else { deckACards = playerDeck; deckBCards = fixedDeck; }
                Interlocked.Increment(ref playerDraftGames);
            }

            var firstIsAi = ((gameIdx / 2) % 2) == 0;
            // Mix upgrade levels (Lv.1 Gold Dungeon + Lv.1..3 Normal Battle) for generalization.
            var upgradeLevel = (gameIdx % 3) + 1;

            // Phase-3 League Self-Play:
            //   70% Champion vs Champion
            //   20% Champion vs Historical Pool (prevents style forgetting / cyclic drift)
            //   10% Champion vs Package-C Phase-1 Heuristic (sharpens dominance over pure heuristic)
            AiNeuralValueModel? aiModel = teacherModel;
            AiNeuralValueModel? plModel = teacherModel;
            var recordAiPolicy = true;
            var recordPlPolicy = true;
            var bucket = gameIdx % 10;
            if (bucket == 7 || bucket == 8)
            {
                if (historicalPool != null && historicalPool.Count > 0)
                {
                    var hist = historicalPool[rng.Next(historicalPool.Count)];
                    if ((gameIdx % 2) == 0) { plModel = hist; recordPlPolicy = false; }
                    else { aiModel = hist; recordAiPolicy = false; }
                }
            }
            else if (bucket == 9)
            {
                if ((gameIdx % 2) == 0) { plModel = null; recordPlPolicy = false; }
                else { aiModel = null; recordAiPolicy = false; }
            }

            var (vSamples, aSamples, mSamples, decisive, turns) = PlayTrainingGame(
                provider, deckACards, deckBCards, firstIsAi, upgradeLevel, seed,
                teacherModel, aiModel, plModel, recordAiPolicy, recordPlPolicy,
                teacherValueWeight, teacherReplyWeight, gameIdx);

            valueBag.Add(vSamples);
            actionBag.Add(aSamples);
            mulliganBag.Add(mSamples);
            if (decisive) Interlocked.Increment(ref decisiveCount);
            Interlocked.Add(ref totalTurns, turns);
        });

        var allValues = new List<ValueSample>(gameCount * 28);
        foreach (var list in valueBag) allValues.AddRange(list);
        var allActions = new List<ActionSample>(gameCount * 40);
        foreach (var list in actionBag) allActions.AddRange(list);
        var allMulligans = new List<MulliganSample>(gameCount * 2);
        foreach (var list in mulliganBag) allMulligans.AddRange(list);

        return new SelfPlayBatch(
            allValues,
            allActions,
            allMulligans,
            gameCount,
            decisiveCount,
            gameCount > 0 ? (double)totalTurns / gameCount : 0,
            wall.Elapsed.TotalSeconds,
            fixedDeckGames,
            simDraftGames,
            playerDraftGames);
    }

    private static (List<ValueSample>, List<ActionSample>, List<MulliganSample>, bool, int) PlayTrainingGame(
        ICardDefinitionProvider provider,
        IReadOnlyList<string> deckA,
        IReadOnlyList<string> deckB,
        bool firstIsAi,
        int upgradeLevel,
        int seed,
        AiNeuralValueModel? valueTeacherModel,
        AiNeuralValueModel? aiSeatModel,
        AiNeuralValueModel? plSeatModel,
        bool recordAiPolicy,
        bool recordPlPolicy,
        double teacherValueWeight,
        double teacherReplyWeight,
        int gameId)
    {
        var shuffledA = ShuffleCopy(deckA, new Random(seed));
        var shuffledB = ShuffleCopy(deckB, new Random(seed + 31));
        var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

        var upgrades = BuildSymmetricUpgrades(shuffledA, shuffledB, provider, upgradeLevel);
        var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider, upgrades);
        flow.StartBattle(new BattleSetupRequest(shuffledA, shuffledB, firstPlayer, aiMulliganEnabled: true));
        var state = flow.CurrentBattleState!;

        var mulligan = new AiMulliganPolicy();
        var mulliganRng = new Random(seed + 409);

        var aiOpeningHand = new List<string>(state.AI.Hand.CardIds);
        var aiRemainingDeck = new List<string>(state.AI.Deck.CardIds);
        var aiKeepMask = mulligan.SelectKeepMaskForTraining(
            aiOpeningHand, firstPlayer == PlayerId.AI, provider, aiRemainingDeck, aiSeatModel, mulliganRng, explorationProbability: 0.30);
        var aiMulliganFeats = new float[AiMulliganPolicy.MulliganFeatureCount];
        AiMulliganPolicy.ExtractOpeningSubsetFeatures(
            aiOpeningHand, aiKeepMask, firstPlayer == PlayerId.AI, provider, aiRemainingDeck, aiMulliganFeats);
        var aiRep = AiMulliganPolicy.MaskToReplaceList(aiOpeningHand, aiKeepMask);
        if (aiRep.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiRep, new SystemDeckShuffler(new Random(seed + 101)));
        else flow.PassMulligan(PlayerId.AI);

        var plOpeningHand = new List<string>(state.Player.Hand.CardIds);
        var plRemainingDeck = new List<string>(state.Player.Deck.CardIds);
        var plKeepMask = mulligan.SelectKeepMaskForTraining(
            plOpeningHand, firstPlayer == PlayerId.Player, provider, plRemainingDeck, plSeatModel, mulliganRng, explorationProbability: 0.30);
        var plMulliganFeats = new float[AiMulliganPolicy.MulliganFeatureCount];
        AiMulliganPolicy.ExtractOpeningSubsetFeatures(
            plOpeningHand, plKeepMask, firstPlayer == PlayerId.Player, provider, plRemainingDeck, plMulliganFeats);
        var plRep = AiMulliganPolicy.MaskToReplaceList(plOpeningHand, plKeepMask);
        if (plRep.Count > 0) flow.ApplyMulligan(PlayerId.Player, plRep, new SystemDeckShuffler(new Random(seed + 202)));
        else flow.PassMulligan(PlayerId.Player);

        if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

        var aiOpts = CreateSelfPlayOptions(aiSeatModel, teacherValueWeight, teacherReplyWeight, seed + 501);
        var plOpts = CreateSelfPlayOptions(plSeatModel, teacherValueWeight, teacherReplyWeight, seed + 701);

        var targeting = new TargetingService();
        var aiPlanner = new AiDecisionService(provider, targeting, upgrades, aiOpts);
        var plPlanner = new AiDecisionService(provider, targeting, upgrades, plOpts);

        var teacherModel = valueTeacherModel;
        var rawValueRecords = new List<(PlayerId Seat, int Turn, float[] Features, float TeacherV)>(96);
        var rawActionRecords = new List<(PlayerId Seat, float[] Features, bool IsChosen)>(160);
        var h1Scratch = teacherModel != null ? new float[teacherModel.Hidden1Size] : Array.Empty<float>();
        var h2Scratch = teacherModel != null ? new float[teacherModel.Hidden2Size] : Array.Empty<float>();
        var rng = new Random(seed + 999);

        var safety = 0;
        var completedTurns = 0;
        const int MaxTurns = 46;
        while (!state.IsEnded && state.TurnNumber <= MaxTurns && ++safety < 1200)
        {
            if (state.Phase == PhaseType.TurnStart)
            {
                flow.ResolveTurnStart();

                // B1: End-of-turn-only sampling + exact 2x symmetric perspective augmentation!
                // Capturing immediately after ResolveTurnStart() aligns 100% with live inference
                // (prevActor view == candidate.ProjectedState; nextActor view == postReplyState),
                // eliminating mid-turn unspent-resource noise and enforcing zero-sum calibration.
                if (completedTurns >= 1 && !state.IsEnded && rawValueRecords.Count < 96)
                {
                    var nextActor = state.ActivePlayerId;
                    var prevActor = Swap(nextActor);

                    var prevObs = prevActor == PlayerId.AI
                        ? AiBattleStateCopy.Create(state, hidePrivateZones: true)
                        : AiBattleStateCopy.Create(SwapPerspective(state), hidePrivateZones: true);
                    var prevFeats = new float[AiStateFeatureExtractor.FeatureCount];
                    AiStateFeatureExtractor.Extract(prevObs, provider, targeting, prevFeats);
                    var prevTv = teacherModel != null ? teacherModel.EvaluateValue(prevFeats, h1Scratch, h2Scratch) : 0f;
                    rawValueRecords.Add((prevActor, state.TurnNumber, prevFeats, prevTv));

                    var nextObs = nextActor == PlayerId.AI
                        ? AiBattleStateCopy.Create(state, hidePrivateZones: true)
                        : AiBattleStateCopy.Create(SwapPerspective(state), hidePrivateZones: true);
                    var nextFeats = new float[AiStateFeatureExtractor.FeatureCount];
                    AiStateFeatureExtractor.Extract(nextObs, provider, targeting, nextFeats);
                    var nextTv = teacherModel != null ? teacherModel.EvaluateValue(nextFeats, h1Scratch, h2Scratch) : 0f;
                    rawValueRecords.Add((nextActor, state.TurnNumber, nextFeats, nextTv));
                }
                continue;
            }
            if (state.Phase != PhaseType.Main) break;

            var actor = state.ActivePlayerId;
            var planner = actor == PlayerId.AI ? aiPlanner : plPlanner;

            BattleState actingView;
            IBattleCommand actingCmd;
            IBattleCommand liveCmd;

            if (actor == PlayerId.AI)
            {
                actingView = AiBattleStateCopy.Create(state, hidePrivateZones: true);
                actingCmd = planner.GetNextCommand(state);
                liveCmd = actingCmd;
            }
            else
            {
                var mirrored = SwapPerspective(state);
                actingView = AiBattleStateCopy.Create(mirrored, hidePrivateZones: true);
                actingCmd = planner.GetNextCommand(mirrored);
                liveCmd = SwapCommand(actingCmd);
            }

            // B2/D2: Search-distilled contrastive Policy sampling from Champion seat(s) only.
            var recordPolicyForActor = actor == PlayerId.AI ? recordAiPolicy : recordPlPolicy;
            if (recordPolicyForActor && !(actingCmd is EndTurnCommand) && rawActionRecords.Count < 152)
            {
                var af = new float[AiStateFeatureExtractor.ActionFeatureCount];
                AiStateFeatureExtractor.ExtractActionFeatures(actingView, actingCmd, provider, af);
                rawActionRecords.Add((actor, af, true));

                var chosenKey = DescribeCommandKey(actingCmd);
                var candidates = planner.GenerateCandidateFirstCommands(actingView);
                if (candidates.Count > 1)
                {
                    var rejectedCount = 0;
                    // Reservoir-like randomized scan over up to 3 distinct rejected legal alternatives.
                    var startOffset = rng.Next(candidates.Count);
                    for (var cIdx = 0; cIdx < candidates.Count && rejectedCount < 3 && rawActionRecords.Count < 156; cIdx++)
                    {
                        var alt = candidates[(startOffset + cIdx) % candidates.Count];
                        if (string.Equals(DescribeCommandKey(alt), chosenKey, StringComparison.Ordinal)) continue;
                        var altAf = new float[AiStateFeatureExtractor.ActionFeatureCount];
                        AiStateFeatureExtractor.ExtractActionFeatures(actingView, alt, provider, altAf);
                        rawActionRecords.Add((actor, altAf, false));
                        rejectedCount++;
                    }
                }
            }

            flow.ExecuteCommand(actor, liveCmd);
            if (state.ActivePlayerId != actor || state.Phase == PhaseType.TurnStart)
            {
                completedTurns++;
            }
        }

        // Determine final outcome from PlayerId.AI perspective (+1 AI win, -1 Player win, 0 draw).
        float aiOutcome = 0f;
        var decisive = false;
        if (state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner)
        {
            aiOutcome = state.Result.Winner == PlayerId.AI ? 1f : -1f;
            decisive = true;
        }
        else if (!state.IsEnded)
        {
            var hpDiff = state.AI.Master.CurrentHp - state.Player.Master.CurrentHp;
            if (Math.Abs(hpDiff) >= 35)
            {
                aiOutcome = Math.Clamp(hpDiff / 160f, -0.85f, 0.85f);
            }
        }

        var finalTurn = Math.Max(1, state.TurnNumber);
        var valueSamples = new List<ValueSample>(rawValueRecords.Count);
        for (var i = 0; i < rawValueRecords.Count; i++)
        {
            var rec = rawValueRecords[i];
            var seatOutcome = rec.Seat == PlayerId.AI ? aiOutcome : -aiOutcome;
            var remaining = Math.Max(0, finalTurn - rec.Turn);
            var discounted = seatOutcome * MathF.Pow(0.988f, remaining);

            // TD(lambda) blend with teacher value from next same-seat turn boundary when teacher exists.
            float target = discounted;
            if (teacherModel != null)
            {
                var nextIdx = -1;
                for (var k = i + 1; k < rawValueRecords.Count; k++)
                {
                    if (rawValueRecords[k].Seat == rec.Seat && rawValueRecords[k].Turn > rec.Turn) { nextIdx = k; break; }
                }
                if (nextIdx >= 0)
                {
                    target = 0.75f * discounted + 0.25f * rawValueRecords[nextIdx].TeacherV;
                }
            }
            valueSamples.Add(new ValueSample(gameId, rec.Features, Math.Clamp(target, -1f, 1f)));
        }

        // B2: Search-distilled contrastive Policy targets (chosen moves always outrank rejected alternatives).
        var actionSamples = new List<ActionSample>(rawActionRecords.Count);
        foreach (var rec in rawActionRecords)
        {
            float target;
            if (decisive)
            {
                var won = (rec.Seat == PlayerId.AI) ? (aiOutcome > 0f) : (aiOutcome < 0f);
                target = rec.IsChosen
                    ? (won ? 0.90f : 0.30f)
                    : (won ? -0.85f : -0.60f);
            }
            else
            {
                target = rec.IsChosen ? 0.45f : -0.65f;
            }
            actionSamples.Add(new ActionSample(gameId, rec.Features, target));
        }

        var mulliganSamples = new List<MulliganSample>(2);
        if (decisive || Math.Abs(aiOutcome) >= 0.25f)
        {
            // Variance-reduced mulligan supervision: 65% true game outcome + 35% early-horizon (T3-T4) teacher V
            // so the mulligan head captures both opening board tempo and long-term win conversion.
            float aiEarlyV = 0f, plEarlyV = 0f;
            var hasAiEarly = false;
            var hasPlEarly = false;
            if (teacherModel != null)
            {
                for (var i = 0; i < rawValueRecords.Count; i++)
                {
                    var rec = rawValueRecords[i];
                    if (rec.Turn >= 3 && rec.Turn <= 5)
                    {
                        if (rec.Seat == PlayerId.AI && !hasAiEarly) { aiEarlyV = rec.TeacherV; hasAiEarly = true; }
                        else if (rec.Seat == PlayerId.Player && !hasPlEarly) { plEarlyV = rec.TeacherV; hasPlEarly = true; }
                    }
                }
            }
            var aiMulliganTarget = hasAiEarly ? Math.Clamp(0.65f * aiOutcome + 0.35f * aiEarlyV, -1f, 1f) : aiOutcome;
            var plMulliganTarget = hasPlEarly ? Math.Clamp(0.65f * (-aiOutcome) + 0.35f * plEarlyV, -1f, 1f) : -aiOutcome;
            mulliganSamples.Add(new MulliganSample(gameId, aiMulliganFeats, aiMulliganTarget));
            mulliganSamples.Add(new MulliganSample(gameId, plMulliganFeats, plMulliganTarget));
        }

        return (valueSamples, actionSamples, mulliganSamples, decisive, finalTurn);
    }

    public static ArenaSummary RunArenaMatch(
        ICardDefinitionProvider provider,
        IReadOnlyList<PveAiDeck> decks,
        AiSearchOptions candidateOptions,
        bool candidateUseMulligan,
        AiSearchOptions baselineOptions,
        bool baselineUseMulligan,
        int pairs,
        int baseSeed,
        int workerCount,
        int upgradeLevel = 1)
    {
        var wall = Stopwatch.StartNew();
        // Duplicate format over all decks: a full round of decks.Count pairs uses every deck once in each seat
        // (offset i -> i+k is a bijection). Both games of a pair share decks, shuffles, seats and first player;
        // only the candidate/baseline agents swap sides. Use multiples of decks.Count for full coverage.
        var matchups = new List<(IReadOnlyList<string> DeckA, IReadOnlyList<string> DeckB, int Seed, bool CandIsAi, bool FirstIsAi)>(pairs * 2);
        for (var i = 0; i < pairs; i++)
        {
            var round = i / decks.Count;
            var slot = i % decks.Count;
            var offset = ArenaDeckOffsets[round % ArenaDeckOffsets.Length] % decks.Count;
            if (offset == 0) offset = 1;
            var deckA = decks[slot].CardIds;
            var deckB = decks[(slot + offset) % decks.Count].CardIds;
            var seed = baseSeed + i * 73;
            var firstIsAi = ((slot + round) % 2) == 0;
            matchups.Add((deckA, deckB, seed, true, firstIsAi));
            matchups.Add((deckA, deckB, seed, false, firstIsAi));
        }

        var candWins = 0;
        var baseWins = 0;
        var draws = 0;
        var candTurnMs = new ConcurrentBag<double>();
        var baseTurnMs = new ConcurrentBag<double>();

        Parallel.ForEach(matchups, new ParallelOptions { MaxDegreeOfParallelism = workerCount }, m =>
        {
            var (outcome, cTurns, bTurns) = PlayArenaGame(
                provider, m.DeckA, m.DeckB, m.Seed, m.CandIsAi, m.FirstIsAi, upgradeLevel,
                candidateOptions, candidateUseMulligan, baselineOptions, baselineUseMulligan);
            if (outcome > 0) Interlocked.Increment(ref candWins);
            else if (outcome < 0) Interlocked.Increment(ref baseWins);
            else Interlocked.Increment(ref draws);
            foreach (var t in cTurns) candTurnMs.Add(t);
            foreach (var t in bTurns) baseTurnMs.Add(t);
        });

        var dec = candWins + baseWins;
        var wr = dec > 0 ? 100.0 * candWins / dec : 50.0;
        return new ArenaSummary(
            candWins, baseWins, draws, wr,
            candTurnMs.IsEmpty ? 0 : candTurnMs.Average(),
            baseTurnMs.IsEmpty ? 0 : baseTurnMs.Average(),
            wall.Elapsed.TotalSeconds);
    }

    private static (int Outcome, List<double> CandTurnMs, List<double> BaseTurnMs) PlayArenaGame(
        ICardDefinitionProvider provider,
        IReadOnlyList<string> deckA,
        IReadOnlyList<string> deckB,
        int seed,
        bool candIsAiSeat,
        bool firstIsAi,
        int upgradeLevel,
        AiSearchOptions candOpts,
        bool candMulligan,
        AiSearchOptions baseOpts,
        bool baseMulligan)
    {
        // Deck A always sits in the Player seat and deck B in the AI seat; only the agents swap between the two
        // games of a pair, so neither agent is tied to one deck.
        var playerDeck = ShuffleCopy(deckA, new Random(seed));
        var aiDeck = ShuffleCopy(deckB, new Random(seed + 17));
        var firstPlayer = firstIsAi ? PlayerId.AI : PlayerId.Player;

        var upgrades = BuildSymmetricUpgrades(playerDeck, aiDeck, provider, upgradeLevel);
        var flow = PrototypeCardDefinitions.CreateBattleFlowController(provider, upgrades);
        flow.StartBattle(new BattleSetupRequest(playerDeck, aiDeck, firstPlayer, aiMulliganEnabled: true));
        var state = flow.CurrentBattleState!;

        var mulligan = new AiMulliganPolicy();
        var aiUseM = candIsAiSeat ? candMulligan : baseMulligan;
        var plUseM = candIsAiSeat ? baseMulligan : candMulligan;

        var aiRep = aiUseM
            ? mulligan.SelectCardsToReplace(state.AI.Hand.CardIds, firstPlayer == PlayerId.AI, provider, state.AI.Deck.CardIds, candIsAiSeat ? candOpts.NeuralModel : baseOpts.NeuralModel)
            : Array.Empty<string>();
        if (aiRep.Count > 0) flow.ApplyMulligan(PlayerId.AI, aiRep, new SystemDeckShuffler(new Random(seed + 101)));
        else flow.PassMulligan(PlayerId.AI);

        var plRep = plUseM
            ? mulligan.SelectCardsToReplace(state.Player.Hand.CardIds, firstPlayer == PlayerId.Player, provider, state.Player.Deck.CardIds, candIsAiSeat ? baseOpts.NeuralModel : candOpts.NeuralModel)
            : Array.Empty<string>();
        if (plRep.Count > 0) flow.ApplyMulligan(PlayerId.Player, plRep, new SystemDeckShuffler(new Random(seed + 202)));
        else flow.PassMulligan(PlayerId.Player);

        if (state.Phase == PhaseType.Mulligan) state.SetPhase(PhaseType.TurnStart);

        var aiPlanner = new AiDecisionService(provider, new TargetingService(), upgrades, candIsAiSeat ? candOpts : baseOpts);
        var plPlanner = new AiDecisionService(provider, new TargetingService(), upgrades, candIsAiSeat ? baseOpts : candOpts);

        var candTurns = new List<double>();
        var baseTurns = new List<double>();
        double turnAccum = 0;
        var curActor = state.ActivePlayerId;

        var safety = 0;
        while (!state.IsEnded && state.TurnNumber <= 50 && ++safety < 1600)
        {
            if (state.Phase == PhaseType.TurnStart)
            {
                flow.ResolveTurnStart();
                turnAccum = 0;
                curActor = state.ActivePlayerId;
                continue;
            }
            if (state.Phase != PhaseType.Main) break;

            var actor = state.ActivePlayerId;
            var actorIsCand = (actor == PlayerId.AI) == candIsAiSeat;
            var planner = actor == PlayerId.AI ? aiPlanner : plPlanner;

            IBattleCommand cmd = actor == PlayerId.AI
                ? planner.GetNextCommand(state)
                : SwapCommand(planner.GetNextCommand(SwapPerspective(state)));

            turnAccum += planner.LastElapsedMilliseconds;
            flow.ExecuteCommand(actor, cmd);

            if (state.IsEnded || state.ActivePlayerId != curActor || state.Phase == PhaseType.TurnStart)
            {
                if (actorIsCand) candTurns.Add(turnAccum);
                else baseTurns.Add(turnAccum);
                turnAccum = 0;
            }
        }

        // Game rules only: unfinished games (turn cap) are draws, no master-HP tiebreak.
        int outcome = 0;
        if (state.IsEnded && !state.Result.IsDraw && state.Result.HasWinner)
        {
            outcome = ((state.Result.Winner == PlayerId.AI) == candIsAiSeat) ? 1 : -1;
        }

        return (outcome, candTurns, baseTurns);
    }

    private static AiSearchOptions CreateSelfPlayOptions(
        AiNeuralValueModel? teacherModel,
        double valueWeight,
        double replyWeight,
        int explorationSeed)
    {
        return new AiSearchOptions
        {
            MaxDepth = 3,
            BeamWidth = 4,
            MaxSimulations = 280,
            MaxMilliseconds = 35,
            EnableLethalSolver = true,
            EnableOpponentReply = true,
            OpponentReplyTopK = 3,
            OpponentReplyWeight = 0.35,
            OpponentReplyBlunderThreshold = 25.0,
            EnableTurnPlanCache = false,
            UseSingleSampleForDeterministic = true,
            UseEnhancedEvaluation = true,
            NeuralModel = teacherModel,
            NeuralValueWeight = teacherModel != null ? valueWeight : 0.0,
            NeuralReplyValueWeight = teacherModel != null ? replyWeight : 0.0,
            UseNeuralPolicyOrdering = teacherModel != null,
            ExplorationNoise = 10.0,
            ExplorationSeed = explorationSeed
        };
    }

    private static string DescribeCommandKey(IBattleCommand cmd) => cmd switch
    {
        AttackCommand a => $"A:{a.AttackerCoord.Column},{a.AttackerCoord.Row}->{a.TargetCoord.Column},{a.TargetCoord.Row}",
        PlayUnitCardCommand u => $"U:{u.CardId}@{u.TargetCoord.Column},{u.TargetCoord.Row}",
        PlayBuildingCardCommand b => $"B:{b.CardId}@{b.TargetCoord.Column},{b.TargetCoord.Row}",
        CastDamageSpellCommand d => $"D:{d.CardId}->{d.TargetOwnerId}:{d.TargetCoord.Column},{d.TargetCoord.Row}",
        CastScriptedSpellCommand s => s.HasTarget
            ? $"S:{s.CardId}->{s.TargetOwnerId}:{s.TargetCoord.Column},{s.TargetCoord.Row}"
            : $"S:{s.CardId}",
        CastPersistentResourceSpellCommand p => $"P:{p.CardId}",
        InstallTrapCommand t => $"T:{t.CardId}",
        ActivateEffectCommand e => e.HasTarget
            ? $"E:{e.SourceCoord.Column},{e.SourceCoord.Row}->{e.TargetCoord.Column},{e.TargetCoord.Row}"
            : $"E:{e.SourceCoord.Column},{e.SourceCoord.Row}",
        MoveOccupantCommand m => $"M:{m.From.Column},{m.From.Row}->{m.To.Column},{m.To.Row}",
        _ => cmd.GetType().Name
    };

    private static InMemoryCardUpgradeLevelProvider BuildSymmetricUpgrades(
        IReadOnlyList<string> deckP,
        IReadOnlyList<string> deckA,
        ICardDefinitionProvider provider,
        int level)
    {
        var up = new InMemoryCardUpgradeLevelProvider();
        if (level <= 0) return up;
        // Same level for every card of either deck under both seats: the Player-seat planner searches a
        // perspective-swapped copy where its own cards belong to PlayerId.AI, so a seat-keyed table would
        // silently simulate that side at Lv.0 while the real game uses the target level.
        foreach (var deck in new[] { deckP, deckA })
        {
            foreach (var pair in AiUpgradeLevelPolicy.BuildAiCardUpgradeLevels(deck, provider, level))
            {
                up.SetUpgradeLevel(PlayerId.Player, pair.Key, pair.Value);
                up.SetUpgradeLevel(PlayerId.AI, pair.Key, pair.Value);
            }
        }
        return up;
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
            if (ReferenceEquals(occ, origMaster)) clone = newMaster;
            else { clone = occ.CloneDetached(); FixSwappedOccupantFields(clone, newOwner); }
            board.Place(clone.Position, clone, synchronizeAuras: false);
        }
        board.RefreshOrcChieftainAuras();
        return board;
    }

    private static void FixSwappedOccupantFields(OccupantState clone, PlayerId newOwner)
    {
        OwnerIdProp.SetValue(clone, newOwner);
        ActivePlayerField.SetValue(clone, Swap((PlayerId)ActivePlayerField.GetValue(clone)!));
        var pStacks = clone.FalloutPlayerStacks;
        var aStacks = clone.FalloutAiStacks;
        FalloutPlayerProp.SetValue(clone, aStacks);
        FalloutAiProp.SetValue(clone, pStacks);
        if (clone.IsDemonKingRevivalPending)
        {
            clone.RestoreDemonKingRevivalState(
                true, clone.DemonKingRevivalTurnStartsRemaining,
                Swap(clone.DemonKingRevivalCountdownPlayerId),
                clone.DemonKingRevivalEligibleAfterTurnNumber, clone.DemonKingRevivalCount);
        }
        if (clone.InvincibleEffects.Count > 0)
        {
            var swappedInv = new List<InvincibleEffectState>(clone.InvincibleEffects.Count);
            foreach (var inv in clone.InvincibleEffects)
                swappedInv.Add(new InvincibleEffectState(inv.Duration, inv.OwnerTurnsRemaining, inv.AppliedTurnNumber, Swap(inv.AppliedActivePlayerId)));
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

    private static PlayerId Swap(PlayerId id) => id == PlayerId.Player ? PlayerId.AI : PlayerId.Player;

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
}
