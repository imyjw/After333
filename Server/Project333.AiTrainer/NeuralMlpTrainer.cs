using Project333.Runtime.Application.Services;

namespace Project333.AiTrainer;

/// <summary>
/// Pure-C# AdamW mini-batch trainer for the Phase-3 Residual Value MLP (176->128->128[Res 0.5]->1, LeakyReLU 0.05, BCE loss)
/// and State-Conditioned Search-Distilled Policy MLP (44->48->1, LeakyReLU 0.05, BCE loss).
/// Uses game-grouped 90/10 train/validation splits (zero data leakage), cosine LR annealing,
/// inverted dropout, AdamW weight decay, gradient clipping, best-valBCE checkpointing, and Early Stopping.
/// </summary>
internal static class NeuralMlpTrainer
{
    public const int Hidden1 = 128;
    public const int Hidden2 = 128;
    public const int PolicyHidden = 48;
    public const int MulliganHidden = 48;
    public const float LeakySlope = 0.05f;
    public const float ResidualScale = 0.50f;

    public static AiNeuralValueModel Train(
        List<ValueSample> valueSamples,
        List<ActionSample> actionSamples,
        List<MulliganSample>? mulliganSamples,
        int generation,
        int totalGamesAccumulated,
        int epochs = 40,
        int batchSize = 256,
        float initialLr = 1.6e-3f,
        float weightDecay = 9.0e-4f,
        float dropoutRate = 0.20f,
        int seed = 20261208)
    {
        const int InSize = AiStateFeatureExtractor.FeatureCount;
        const int ActIn = AiStateFeatureExtractor.ActionFeatureCount;
        const int ValuePatience = 7;
        const int ValueMinEpochs = 10;
        var rng = new Random(seed + generation * 997);

        // 90/10 split strictly by GameId to guarantee zero state leakage between train and validation.
        var trainVal = new List<ValueSample>(valueSamples.Count);
        var validVal = new List<ValueSample>(valueSamples.Count / 9 + 1);
        foreach (var s in valueSamples)
        {
            if (Math.Abs(s.GameId) % 10 == 0) validVal.Add(s);
            else trainVal.Add(s);
        }
        if (validVal.Count == 0 && trainVal.Count > 10)
        {
            validVal.AddRange(trainVal.GetRange(trainVal.Count - 10, 10));
            trainVal.RemoveRange(trainVal.Count - 10, 10);
        }

        // Train Phase-3 Residual Value MLP (176 -> 128 -> 128[Res 0.5] -> 1) with LeakyReLU(0.05) + BCE loss
        var w1 = InitHeLeaky(Hidden1 * InSize, InSize, LeakySlope, rng);
        var b1 = new float[Hidden1];
        var w2 = InitHeLeaky(Hidden2 * Hidden1, Hidden1, LeakySlope, rng);
        var b2 = new float[Hidden2];
        var w3 = InitXavier(Hidden2, Hidden2, rng);
        var b3 = new float[1];

        var optW1 = new AdamState(w1.Length);
        var optB1 = new AdamState(b1.Length);
        var optW2 = new AdamState(w2.Length);
        var optB2 = new AdamState(b2.Length);
        var optW3 = new AdamState(w3.Length);
        var optB3 = new AdamState(1);

        var gw1 = new float[w1.Length];
        var gb1 = new float[b1.Length];
        var gw2 = new float[w2.Length];
        var gb2 = new float[b2.Length];
        var gw3 = new float[w3.Length];
        var gb3 = new float[1];

        var h1 = new float[Hidden1];
        var dAct1 = new float[Hidden1];
        var h2 = new float[Hidden2];
        var dAct2 = new float[Hidden2];
        var dh2 = new float[Hidden2];
        var dh1 = new float[Hidden1];

        float bestValBce = float.MaxValue;
        float bestValMse = float.MaxValue;
        float bestValAcc = 0f;
        float[] bestW1 = (float[])w1.Clone(), bestB1 = (float[])b1.Clone();
        float[] bestW2 = (float[])w2.Clone(), bestB2 = (float[])b2.Clone();
        float[] bestW3 = (float[])w3.Clone();
        float bestB3 = 0f;

        var order = Enumerable.Range(0, trainVal.Count).ToArray();
        var adamStep = 0;
        var invKeep = dropoutRate > 0f && dropoutRate < 0.9f ? 1f / (1f - dropoutRate) : 1f;
        var noImproveEpochs = 0;

        for (var epoch = 0; epoch < epochs; epoch++)
        {
            Shuffle(order, rng);
            var progress = (float)epoch / Math.Max(1, epochs - 1);
            var lr = initialLr * (0.08f + 0.92f * 0.5f * (1f + MathF.Cos(MathF.PI * progress)));

            double epochBce = 0;
            for (var start = 0; start < order.Length; start += batchSize)
            {
                var end = Math.Min(order.Length, start + batchSize);
                var bs = end - start;
                Array.Clear(gw1); Array.Clear(gb1);
                Array.Clear(gw2); Array.Clear(gb2);
                Array.Clear(gw3); gb3[0] = 0f;

                for (var idx = start; idx < end; idx++)
                {
                    var sample = trainVal[order[idx]];
                    var x = sample.Features;

                    // Layer 1 Forward: LeakyReLU(0.05) + exact inverted dropout mask
                    for (var i = 0; i < Hidden1; i++)
                    {
                        var s = b1[i];
                        var row = i * InSize;
                        for (var j = 0; j < InSize; j++) s += w1[row + j] * x[j];
                        if (dropoutRate > 0f && rng.NextSingle() < dropoutRate)
                        {
                            h1[i] = 0f;
                            dAct1[i] = 0f;
                        }
                        else if (s > 0f)
                        {
                            h1[i] = s * invKeep;
                            dAct1[i] = invKeep;
                        }
                        else
                        {
                            h1[i] = s * LeakySlope * invKeep;
                            dAct1[i] = LeakySlope * invKeep;
                        }
                    }

                    // Layer 2 Forward: Residual Skip h2[i] = act2[i] + ResidualScale * h1[i]
                    var outRaw = b3[0];
                    for (var i = 0; i < Hidden2; i++)
                    {
                        var s = b2[i];
                        var row = i * Hidden1;
                        for (var j = 0; j < Hidden1; j++) s += w2[row + j] * h1[j];
                        float act2;
                        if (dropoutRate > 0f && rng.NextSingle() < dropoutRate)
                        {
                            act2 = 0f;
                            dAct2[i] = 0f;
                        }
                        else if (s > 0f)
                        {
                            act2 = s * invKeep;
                            dAct2[i] = invKeep;
                        }
                        else
                        {
                            act2 = s * LeakySlope * invKeep;
                            dAct2[i] = LeakySlope * invKeep;
                        }
                        var val = act2 + ResidualScale * h1[i];
                        h2[i] = val;
                        outRaw += w3[i] * val;
                    }

                    var pred = MathF.Tanh(outRaw);
                    var target = sample.Target;
                    epochBce += BinaryCrossEntropyTanh(pred, target);

                    // Exact BCE gradient w.r.t. outRaw: d/d(outRaw) BCE(sigmoid(2*outRaw), (t+1)/2) = tanh(outRaw) - t
                    // Eliminates tanh saturation vanishing gradients on confident mispredictions!
                    var dOut = pred - target;
                    gb3[0] += dOut;

                    // Backward through Output + Residual Skip highway
                    for (var i = 0; i < Hidden2; i++)
                    {
                        gw3[i] += dOut * h2[i];
                        var dH2i = dOut * w3[i];
                        dh2[i] = dAct2[i] != 0f ? dH2i * dAct2[i] : 0f;
                        // Direct residual skip gradient to h1[i]
                        dh1[i] = dH2i * ResidualScale;
                    }

                    for (var i = 0; i < Hidden2; i++)
                    {
                        var g = dh2[i];
                        if (g == 0f) continue;
                        gb2[i] += g;
                        var row = i * Hidden1;
                        for (var j = 0; j < Hidden1; j++)
                        {
                            gw2[row + j] += g * h1[j];
                            dh1[j] += g * w2[row + j];
                        }
                    }

                    for (var i = 0; i < Hidden1; i++)
                    {
                        if (dAct1[i] == 0f) continue;
                        var g = dh1[i] * dAct1[i];
                        if (g == 0f) continue;
                        gb1[i] += g;
                        var row = i * InSize;
                        for (var j = 0; j < InSize; j++)
                        {
                            var xj = x[j];
                            if (xj != 0f) gw1[row + j] += g * xj;
                        }
                    }
                }

                adamStep++;
                var invBs = 1f / bs;
                AdamUpdate(w1, gw1, optW1, invBs, lr, weightDecay, adamStep);
                AdamUpdate(b1, gb1, optB1, invBs, lr, 0f, adamStep);
                AdamUpdate(w2, gw2, optW2, invBs, lr, weightDecay, adamStep);
                AdamUpdate(b2, gb2, optB2, invBs, lr, 0f, adamStep);
                AdamUpdate(w3, gw3, optW3, invBs, lr, weightDecay, adamStep);
                AdamUpdate(b3, gb3, optB3, invBs, lr, 0f, adamStep);
            }

            // Evaluate on held-out validation games (track both BCE and MSE for apples-to-apples comparison)
            double valBceSum = 0;
            double valMseSum = 0;
            var valCorrect = 0;
            var valDecisive = 0;
            foreach (var sample in validVal)
            {
                var x = sample.Features;
                for (var i = 0; i < Hidden1; i++)
                {
                    var s = b1[i];
                    var row = i * InSize;
                    for (var j = 0; j < InSize; j++) s += w1[row + j] * x[j];
                    h1[i] = s > 0f ? s : s * LeakySlope;
                }
                var outRaw = b3[0];
                for (var i = 0; i < Hidden2; i++)
                {
                    var s = b2[i];
                    var row = i * Hidden1;
                    for (var j = 0; j < Hidden1; j++) s += w2[row + j] * h1[j];
                    var a = (s > 0f ? s : s * LeakySlope) + ResidualScale * h1[i];
                    outRaw += w3[i] * a;
                }
                var pred = MathF.Tanh(outRaw);
                valBceSum += BinaryCrossEntropyTanh(pred, sample.Target);
                var d = pred - sample.Target;
                valMseSum += d * d;
                if (MathF.Abs(sample.Target) >= 0.25f)
                {
                    valDecisive++;
                    if ((pred >= 0f) == (sample.Target >= 0f)) valCorrect++;
                }
            }

            var valBce = (float)(valBceSum / Math.Max(1, validVal.Count));
            var valMse = (float)(valMseSum / Math.Max(1, validVal.Count));
            var valAcc = valDecisive > 0 ? (float)valCorrect / valDecisive : 0.5f;
            if (valBce < bestValBce - 1e-5f)
            {
                bestValBce = valBce;
                bestValMse = valMse;
                bestValAcc = valAcc;
                Array.Copy(w1, bestW1, w1.Length);
                Array.Copy(b1, bestB1, b1.Length);
                Array.Copy(w2, bestW2, w2.Length);
                Array.Copy(b2, bestB2, b2.Length);
                Array.Copy(w3, bestW3, w3.Length);
                bestB3 = b3[0];
                noImproveEpochs = 0;
            }
            else
            {
                noImproveEpochs++;
            }

            var shouldStop = epoch + 1 >= ValueMinEpochs && noImproveEpochs >= ValuePatience;
            if (epoch == 0 || epoch == epochs - 1 || (epoch + 1) % 7 == 0 || shouldStop)
            {
                Console.WriteLine($"    [Value Epoch {epoch + 1,2}/{epochs}] trainBCE={epochBce / Math.Max(1, trainVal.Count):F4} | valBCE={valBce:F4} (best={bestValBce:F4}) | valMSE={valMse:F4} | valSignAcc={valAcc * 100f:F1}% | lr={lr:E2}{(shouldStop ? " [EARLY STOP]" : string.Empty)}");
            }
            if (shouldStop) break;
        }

        // Train State-Conditioned Search-Distilled Policy MLP (44 -> 48 -> 1, LeakyReLU 0.05, BCE loss)
        var (pw1, pb1, pw2, pb2) = TrainPolicyHead(actionSamples, ActIn, PolicyHidden, rng);

        // Train Learned Opening-Hand Mulligan MLP (48 -> 48 -> 1, LeakyReLU 0.05, BCE loss)
        var mulIn = 0;
        var mulH = 0;
        float[]? mw1 = null;
        float[]? mb1 = null;
        float[]? mw2 = null;
        float mb2 = 0f;
        float mulValAcc = 0f;
        if (mulliganSamples != null && mulliganSamples.Count >= 64)
        {
            mulIn = AiMulliganPolicy.MulliganFeatureCount;
            mulH = MulliganHidden;
            (mw1, mb1, mw2, mb2, mulValAcc) = TrainMulliganHead(mulliganSamples, mulIn, mulH, rng);
        }

        return new AiNeuralValueModel(
            inputSize: InSize,
            hidden1Size: Hidden1,
            hidden2Size: Hidden2,
            w1: bestW1,
            b1: bestB1,
            w2: bestW2,
            b2: bestB2,
            w3: bestW3,
            b3: bestB3,
            actionInputSize: ActIn,
            policyHiddenSize: PolicyHidden,
            pw1: pw1,
            pb1: pb1,
            pw2: pw2,
            pb2: pb2,
            generation: generation,
            trainedGames: totalGamesAccumulated,
            trainedSamples: valueSamples.Count,
            validationLoss: bestValMse,
            validationAccuracy: bestValAcc,
            createdUtc: DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            leakySlope: LeakySlope,
            residualScale: ResidualScale,
            mulliganInputSize: mulIn,
            mulliganHiddenSize: mulH,
            mw1: mw1,
            mb1: mb1,
            mw2: mw2,
            mb2: mb2,
            mulliganValidationAccuracy: mulValAcc);
    }

    private static (float[] MW1, float[] MB1, float[] MW2, float MB2, float ValAcc) TrainMulliganHead(
        List<MulliganSample> samples,
        int inSize,
        int hSize,
        Random rng)
    {
        var mw1 = InitHeLeaky(hSize * inSize, inSize, LeakySlope, rng);
        var mb1 = new float[hSize];
        var mw2 = InitXavier(hSize, hSize, rng);
        var mb2 = new float[1];

        var trainSet = new List<MulliganSample>(samples.Count);
        var validSet = new List<MulliganSample>(samples.Count / 9 + 1);
        foreach (var s in samples)
        {
            if (Math.Abs(s.GameId) % 10 == 0) validSet.Add(s);
            else trainSet.Add(s);
        }
        if (validSet.Count == 0 && trainSet.Count > 16)
        {
            validSet.AddRange(trainSet.GetRange(trainSet.Count - 16, 16));
            trainSet.RemoveRange(trainSet.Count - 16, 16);
        }

        var optW1 = new AdamState(mw1.Length);
        var optB1 = new AdamState(mb1.Length);
        var optW2 = new AdamState(mw2.Length);
        var optB2 = new AdamState(1);

        var gw1 = new float[mw1.Length];
        var gb1 = new float[mb1.Length];
        var gw2 = new float[mw2.Length];
        var gb2 = new float[1];
        var h = new float[hSize];
        var dAct = new float[hSize];

        float bestValBce = float.MaxValue;
        float bestValAcc = 0.5f;
        float[] bestMw1 = (float[])mw1.Clone(), bestMb1 = (float[])mb1.Clone(), bestMw2 = (float[])mw2.Clone();
        float bestMb2 = 0f;

        var order = Enumerable.Range(0, trainSet.Count).ToArray();
        const int Epochs = 32;
        const int BatchSize = 128;
        const float Dropout = 0.22f;
        const float InvKeep = 1f / (1f - Dropout);
        const int Patience = 7;
        var step = 0;
        var noImprove = 0;

        for (var epoch = 0; epoch < Epochs; epoch++)
        {
            Shuffle(order, rng);
            var progress = (float)epoch / Math.Max(1, Epochs - 1);
            var lr = 1.4e-3f * (0.1f + 0.9f * 0.5f * (1f + MathF.Cos(MathF.PI * progress)));
            for (var start = 0; start < order.Length; start += BatchSize)
            {
                var end = Math.Min(order.Length, start + BatchSize);
                var bs = end - start;
                Array.Clear(gw1); Array.Clear(gb1); Array.Clear(gw2); gb2[0] = 0f;

                for (var idx = start; idx < end; idx++)
                {
                    var sample = trainSet[order[idx]];
                    var x = sample.Features;
                    var outRaw = mb2[0];
                    for (var i = 0; i < hSize; i++)
                    {
                        var s = mb1[i];
                        var row = i * inSize;
                        for (var j = 0; j < inSize; j++) s += mw1[row + j] * x[j];
                        float a;
                        if (rng.NextSingle() < Dropout)
                        {
                            a = 0f;
                            dAct[i] = 0f;
                        }
                        else if (s > 0f)
                        {
                            a = s * InvKeep;
                            dAct[i] = InvKeep;
                        }
                        else
                        {
                            a = s * LeakySlope * InvKeep;
                            dAct[i] = LeakySlope * InvKeep;
                        }
                        h[i] = a;
                        outRaw += mw2[i] * a;
                    }
                    var pred = MathF.Tanh(outRaw);
                    var dOut = pred - sample.Target;
                    gb2[0] += dOut;
                    for (var i = 0; i < hSize; i++)
                    {
                        gw2[i] += dOut * h[i];
                        if (dAct[i] == 0f) continue;
                        var g = dOut * mw2[i] * dAct[i];
                        gb1[i] += g;
                        var row = i * inSize;
                        for (var j = 0; j < inSize; j++)
                        {
                            var xj = x[j];
                            if (xj != 0f) gw1[row + j] += g * xj;
                        }
                    }
                }

                step++;
                var inv = 1f / bs;
                AdamUpdate(mw1, gw1, optW1, inv, lr, 1.2e-3f, step);
                AdamUpdate(mb1, gb1, optB1, inv, lr, 0f, step);
                AdamUpdate(mw2, gw2, optW2, inv, lr, 1.2e-3f, step);
                AdamUpdate(mb2, gb2, optB2, inv, lr, 0f, step);
            }

            double valBceSum = 0;
            var valCorrect = 0;
            foreach (var sample in validSet)
            {
                var x = sample.Features;
                var outRaw = mb2[0];
                for (var i = 0; i < hSize; i++)
                {
                    var s = mb1[i];
                    var row = i * inSize;
                    for (var j = 0; j < inSize; j++) s += mw1[row + j] * x[j];
                    var a = s > 0f ? s : s * LeakySlope;
                    outRaw += mw2[i] * a;
                }
                var pred = MathF.Tanh(outRaw);
                valBceSum += BinaryCrossEntropyTanh(pred, sample.Target);
                if ((pred >= 0f) == (sample.Target >= 0f)) valCorrect++;
            }

            var valBce = (float)(valBceSum / Math.Max(1, validSet.Count));
            var valAcc = (float)valCorrect / Math.Max(1, validSet.Count);
            if (valBce < bestValBce - 1e-5f)
            {
                bestValBce = valBce;
                bestValAcc = valAcc;
                Array.Copy(mw1, bestMw1, mw1.Length);
                Array.Copy(mb1, bestMb1, mb1.Length);
                Array.Copy(mw2, bestMw2, mw2.Length);
                bestMb2 = mb2[0];
                noImprove = 0;
            }
            else
            {
                noImprove++;
                if (epoch >= 8 && noImprove >= Patience) break;
            }
        }

        Console.WriteLine($"    [Mulligan Head {inSize}->{hSize}->1] bestMulliganValBCE={bestValBce:F4} | mulliganSignAcc={bestValAcc * 100f:F1}% ({samples.Count} samples)");
        return (bestMw1, bestMb1, bestMw2, bestMb2, bestValAcc);
    }

    private static (float[] PW1, float[] PB1, float[] PW2, float PB2) TrainPolicyHead(
        List<ActionSample> samples,
        int inSize,
        int hSize,
        Random rng)
    {
        var pw1 = InitHeLeaky(hSize * inSize, inSize, LeakySlope, rng);
        var pb1 = new float[hSize];
        var pw2 = InitXavier(hSize, hSize, rng);
        var pb2 = new float[1];
        if (samples.Count < 32) return (pw1, pb1, pw2, pb2[0]);

        var trainAct = new List<ActionSample>(samples.Count);
        var validAct = new List<ActionSample>(samples.Count / 9 + 1);
        foreach (var s in samples)
        {
            if (Math.Abs(s.GameId) % 10 == 0) validAct.Add(s);
            else trainAct.Add(s);
        }
        if (validAct.Count == 0 && trainAct.Count > 16)
        {
            validAct.AddRange(trainAct.GetRange(trainAct.Count - 16, 16));
            trainAct.RemoveRange(trainAct.Count - 16, 16);
        }

        var optW1 = new AdamState(pw1.Length);
        var optB1 = new AdamState(pb1.Length);
        var optW2 = new AdamState(pw2.Length);
        var optB2 = new AdamState(1);

        var gw1 = new float[pw1.Length];
        var gb1 = new float[pb1.Length];
        var gw2 = new float[pw2.Length];
        var gb2 = new float[1];
        var h = new float[hSize];
        var dAct = new float[hSize];

        float bestValBce = float.MaxValue;
        float bestValAcc = 0f;
        float[] bestPw1 = (float[])pw1.Clone(), bestPb1 = (float[])pb1.Clone(), bestPw2 = (float[])pw2.Clone();
        float bestPb2 = 0f;

        var order = Enumerable.Range(0, trainAct.Count).ToArray();
        const int Epochs = 26;
        const int BatchSize = 256;
        const float Dropout = 0.12f;
        const float InvKeep = 1f / (1f - Dropout);
        const int Patience = 5;
        var step = 0;
        var noImprove = 0;

        for (var epoch = 0; epoch < Epochs; epoch++)
        {
            Shuffle(order, rng);
            var progress = (float)epoch / Math.Max(1, Epochs - 1);
            var lr = 1.8e-3f * (0.1f + 0.9f * 0.5f * (1f + MathF.Cos(MathF.PI * progress)));
            for (var start = 0; start < order.Length; start += BatchSize)
            {
                var end = Math.Min(order.Length, start + BatchSize);
                var bs = end - start;
                Array.Clear(gw1); Array.Clear(gb1); Array.Clear(gw2); gb2[0] = 0f;

                for (var idx = start; idx < end; idx++)
                {
                    var sample = trainAct[order[idx]];
                    var x = sample.ActionFeatures;
                    var outRaw = pb2[0];
                    for (var i = 0; i < hSize; i++)
                    {
                        var s = pb1[i];
                        var row = i * inSize;
                        for (var j = 0; j < inSize; j++) s += pw1[row + j] * x[j];
                        float a;
                        if (rng.NextSingle() < Dropout)
                        {
                            a = 0f;
                            dAct[i] = 0f;
                        }
                        else if (s > 0f)
                        {
                            a = s * InvKeep;
                            dAct[i] = InvKeep;
                        }
                        else
                        {
                            a = s * LeakySlope * InvKeep;
                            dAct[i] = LeakySlope * InvKeep;
                        }
                        h[i] = a;
                        outRaw += pw2[i] * a;
                    }
                    var pred = MathF.Tanh(outRaw);
                    var dOut = pred - sample.Target; // Exact BCE gradient
                    gb2[0] += dOut;
                    for (var i = 0; i < hSize; i++)
                    {
                        gw2[i] += dOut * h[i];
                        if (dAct[i] == 0f) continue;
                        var g = dOut * pw2[i] * dAct[i];
                        gb1[i] += g;
                        var row = i * inSize;
                        for (var j = 0; j < inSize; j++)
                        {
                            var xj = x[j];
                            if (xj != 0f) gw1[row + j] += g * xj;
                        }
                    }
                }

                step++;
                var inv = 1f / bs;
                AdamUpdate(pw1, gw1, optW1, inv, lr, 4e-4f, step);
                AdamUpdate(pb1, gb1, optB1, inv, lr, 0f, step);
                AdamUpdate(pw2, gw2, optW2, inv, lr, 4e-4f, step);
                AdamUpdate(pb2, gb2, optB2, inv, lr, 0f, step);
            }

            double valBceSum = 0;
            var valCorrect = 0;
            foreach (var sample in validAct)
            {
                var x = sample.ActionFeatures;
                var outRaw = pb2[0];
                for (var i = 0; i < hSize; i++)
                {
                    var s = pb1[i];
                    var row = i * inSize;
                    for (var j = 0; j < inSize; j++) s += pw1[row + j] * x[j];
                    var a = s > 0f ? s : s * LeakySlope;
                    outRaw += pw2[i] * a;
                }
                var pred = MathF.Tanh(outRaw);
                valBceSum += BinaryCrossEntropyTanh(pred, sample.Target);
                if ((pred >= 0f) == (sample.Target >= 0f)) valCorrect++;
            }

            var valBce = (float)(valBceSum / Math.Max(1, validAct.Count));
            var valAcc = (float)valCorrect / Math.Max(1, validAct.Count);
            if (valBce < bestValBce - 1e-5f)
            {
                bestValBce = valBce;
                bestValAcc = valAcc;
                Array.Copy(pw1, bestPw1, pw1.Length);
                Array.Copy(pb1, bestPb1, pb1.Length);
                Array.Copy(pw2, bestPw2, pw2.Length);
                bestPb2 = pb2[0];
                noImprove = 0;
            }
            else
            {
                noImprove++;
                if (epoch >= 6 && noImprove >= Patience) break;
            }
        }

        Console.WriteLine($"    [Policy Head {inSize}->{hSize}->1] bestPolicyValBCE={bestValBce:F4} | policySignAcc={bestValAcc * 100f:F1}% ({samples.Count} samples)");
        return (bestPw1, bestPb1, bestPw2, bestPb2);
    }

    private static float BinaryCrossEntropyTanh(float predTanh, float targetSigned)
    {
        var p = Math.Clamp(0.5f * (predTanh + 1f), 1e-6f, 1f - 1e-6f);
        var y = Math.Clamp(0.5f * (targetSigned + 1f), 0f, 1f);
        return -(y * MathF.Log(p) + (1f - y) * MathF.Log(1f - p));
    }

    private static void AdamUpdate(float[] w, float[] g, AdamState state, float invBatch, float lr, float wd, int step)
    {
        const float Beta1 = 0.9f;
        const float Beta2 = 0.999f;
        const float Eps = 1e-8f;
        var bc1 = 1f - MathF.Pow(Beta1, step);
        var bc2 = 1f - MathF.Pow(Beta2, step);
        var m = state.M;
        var v = state.V;

        for (var i = 0; i < w.Length; i++)
        {
            var grad = Math.Clamp(g[i] * invBatch, -1.0f, 1.0f);
            m[i] = Beta1 * m[i] + (1f - Beta1) * grad;
            v[i] = Beta2 * v[i] + (1f - Beta2) * grad * grad;
            var mHat = m[i] / bc1;
            var vHat = v[i] / bc2;
            if (wd > 0f) w[i] *= (1f - lr * wd);
            w[i] -= lr * mHat / (MathF.Sqrt(vHat) + Eps);
        }
    }

    private static float[] InitHeLeaky(int count, int fanIn, float slope, Random rng)
    {
        var std = MathF.Sqrt(2f / ((1f + slope * slope) * fanIn));
        var arr = new float[count];
        for (var i = 0; i < count; i++) arr[i] = (float)(NextGaussian(rng) * std);
        return arr;
    }

    private static float[] InitXavier(int count, int fanIn, Random rng)
    {
        var std = MathF.Sqrt(1f / fanIn);
        var arr = new float[count];
        for (var i = 0; i < count; i++) arr[i] = (float)(NextGaussian(rng) * std);
        return arr;
    }

    private static double NextGaussian(Random rng)
    {
        var u1 = Math.Max(1e-7, rng.NextDouble());
        var u2 = rng.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    private static void Shuffle(int[] arr, Random rng)
    {
        for (var i = arr.Length - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
    }

    private sealed class AdamState
    {
        public readonly float[] M;
        public readonly float[] V;
        public AdamState(int size) { M = new float[size]; V = new float[size]; }
    }
}
