#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// Ultra-lightweight, zero-dependency, pure-C# 9.0 Policy + Value + Mulligan MLP model (Phase-3 Residual + State-Conditioned Policy + Learned Mulligan).
    /// Value network:    184 -> 128 (LeakyReLU) -> 128 (LeakyReLU + Residual Skip) -> 1 (Tanh / BCE-calibrated)
    ///                   (backward-compatible with 88/112/136/176-dim models)
    /// Policy network:   44 (28 Action + 16 State Context) -> 48 (LeakyReLU) -> 1 (Tanh)
    ///                   (backward-compatible with 16/28-dim models)
    /// Mulligan network: 48 (Opening Subset + Remaining Deck Profile) -> 48 (LeakyReLU) -> 1 (Tanh)
    ///                   (optional; older models without mulligan weights fall back to heuristic mulligan)
    /// Designed to run on a low-spec AWS Lightsail VPS with zero GPU, zero external ML libraries,
    /// and zero per-evaluation heap allocations.
    /// </summary>
    public sealed class AiNeuralValueModel
    {
        public const int CurrentSchemaVersion = 1;
        public const string DefaultFileName = "ai_value_model.json";

        private static readonly object DefaultLock = new object();
        // Read without the lock on the fast path: the flag is published (volatile write) only after the model
        // reference is assigned, so a reader that sees the flag also sees the loaded model.
        private static volatile AiNeuralValueModel? _defaultModel;
        private static volatile bool _defaultLoadAttempted;

        public int SchemaVersion { get; }
        public int Generation { get; }
        public int TrainedGames { get; }
        public int TrainedSamples { get; }
        public float ValidationLoss { get; }
        public float ValidationAccuracy { get; }
        public string CreatedUtc { get; }

        public int InputSize { get; }
        public int Hidden1Size { get; }
        public int Hidden2Size { get; }
        public int ActionInputSize { get; }
        public int PolicyHiddenSize { get; }
        public int MulliganInputSize { get; }
        public int MulliganHiddenSize { get; }
        public float MulliganValidationAccuracy { get; }
        public float LeakySlope { get; }
        public float ResidualScale { get; }

        public bool HasMulliganHead =>
            MulliganInputSize > 0 && MulliganHiddenSize > 0 &&
            MW1.Length == MulliganHiddenSize * MulliganInputSize &&
            MB1.Length == MulliganHiddenSize &&
            MW2.Length == MulliganHiddenSize;

        // Flat row-major weights for cache-friendly, zero-allocation forward passes.
        public float[] W1 { get; }
        public float[] B1 { get; }
        public float[] W2 { get; }
        public float[] B2 { get; }
        public float[] W3 { get; }
        public float B3 { get; }

        public float[] PW1 { get; }
        public float[] PB1 { get; }
        public float[] PW2 { get; }
        public float PB2 { get; }

        public float[] MW1 { get; }
        public float[] MB1 { get; }
        public float[] MW2 { get; }
        public float MB2 { get; }

        public AiNeuralValueModel(
            int inputSize,
            int hidden1Size,
            int hidden2Size,
            float[] w1,
            float[] b1,
            float[] w2,
            float[] b2,
            float[] w3,
            float b3,
            int actionInputSize,
            int policyHiddenSize,
            float[] pw1,
            float[] pb1,
            float[] pw2,
            float pb2,
            int generation = 0,
            int trainedGames = 0,
            int trainedSamples = 0,
            float validationLoss = 0f,
            float validationAccuracy = 0f,
            string? createdUtc = null,
            float leakySlope = 0f,
            float residualScale = 0f,
            int mulliganInputSize = 0,
            int mulliganHiddenSize = 0,
            float[]? mw1 = null,
            float[]? mb1 = null,
            float[]? mw2 = null,
            float mb2 = 0f,
            float mulliganValidationAccuracy = 0f)
        {
            if (inputSize <= 0 || hidden1Size <= 0 || hidden2Size <= 0)
                throw new ArgumentOutOfRangeException(nameof(inputSize));
            if (w1 == null || w1.Length != hidden1Size * inputSize) throw new ArgumentException("Invalid W1 length.");
            if (b1 == null || b1.Length != hidden1Size) throw new ArgumentException("Invalid B1 length.");
            if (w2 == null || w2.Length != hidden2Size * hidden1Size) throw new ArgumentException("Invalid W2 length.");
            if (b2 == null || b2.Length != hidden2Size) throw new ArgumentException("Invalid B2 length.");
            if (w3 == null || w3.Length != hidden2Size) throw new ArgumentException("Invalid W3 length.");
            if (actionInputSize <= 0 || policyHiddenSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(actionInputSize));
            if (pw1 == null || pw1.Length != policyHiddenSize * actionInputSize) throw new ArgumentException("Invalid PW1 length.");
            if (pb1 == null || pb1.Length != policyHiddenSize) throw new ArgumentException("Invalid PB1 length.");
            if (pw2 == null || pw2.Length != policyHiddenSize) throw new ArgumentException("Invalid PW2 length.");

            SchemaVersion = CurrentSchemaVersion;
            InputSize = inputSize;
            Hidden1Size = hidden1Size;
            Hidden2Size = hidden2Size;
            W1 = w1;
            B1 = b1;
            W2 = w2;
            B2 = b2;
            W3 = w3;
            B3 = b3;

            ActionInputSize = actionInputSize;
            PolicyHiddenSize = policyHiddenSize;
            PW1 = pw1;
            PB1 = pb1;
            PW2 = pw2;
            PB2 = pb2;

            Generation = generation;
            TrainedGames = trainedGames;
            TrainedSamples = trainedSamples;
            ValidationLoss = validationLoss;
            ValidationAccuracy = validationAccuracy;
            CreatedUtc = createdUtc ?? string.Empty;
            LeakySlope = leakySlope >= 0f && leakySlope <= 0.5f ? leakySlope : 0f;
            ResidualScale = (residualScale > 0f && residualScale <= 1.0f && hidden1Size == hidden2Size) ? residualScale : 0f;

            if (mulliganInputSize > 0 && mulliganHiddenSize > 0)
            {
                if (mw1 == null || mw1.Length != mulliganHiddenSize * mulliganInputSize)
                    throw new ArgumentException("Invalid MW1 length.");
                if (mb1 == null || mb1.Length != mulliganHiddenSize)
                    throw new ArgumentException("Invalid MB1 length.");
                if (mw2 == null || mw2.Length != mulliganHiddenSize)
                    throw new ArgumentException("Invalid MW2 length.");
                MulliganInputSize = mulliganInputSize;
                MulliganHiddenSize = mulliganHiddenSize;
                MW1 = mw1;
                MB1 = mb1;
                MW2 = mw2;
                MB2 = mb2;
                MulliganValidationAccuracy = mulliganValidationAccuracy;
            }
            else
            {
                MulliganInputSize = 0;
                MulliganHiddenSize = 0;
                MW1 = Array.Empty<float>();
                MB1 = Array.Empty<float>();
                MW2 = Array.Empty<float>();
                MB2 = 0f;
                MulliganValidationAccuracy = 0f;
            }
        }

        public static AiNeuralValueModel? TryGetDefault()
        {
            if (_defaultLoadAttempted) return _defaultModel;
            lock (DefaultLock)
            {
                if (_defaultLoadAttempted) return _defaultModel;
                var candidatePath = Path.Combine(AppContext.BaseDirectory, "Data", DefaultFileName);
                var loaded = TryLoadFromFile(candidatePath);
                _defaultModel = loaded;
                _defaultLoadAttempted = true;
                return loaded;
            }
        }

        public static void SetDefault(AiNeuralValueModel? model)
        {
            lock (DefaultLock)
            {
                _defaultModel = model;
                _defaultLoadAttempted = true;
            }
        }

        public static AiNeuralValueModel? TryLoadFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                return FromJson(json);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Zero-allocation value forward pass returning predicted win advantage in [-1, +1].
        /// </summary>
        public float EvaluateValue(float[] features, float[] h1Scratch, float[] h2Scratch)
        {
            var inSize = InputSize;
            var h1Size = Hidden1Size;
            var h2Size = Hidden2Size;
            var w1 = W1;
            var b1 = B1;
            var w2 = W2;
            var b2 = B2;
            var w3 = W3;
            var slope = LeakySlope;
            var resScale = ResidualScale;

            for (var i = 0; i < h1Size; i++)
            {
                var sum = b1[i];
                var row = i * inSize;
                for (var j = 0; j < inSize; j++)
                {
                    sum += w1[row + j] * features[j];
                }
                h1Scratch[i] = sum > 0f ? sum : sum * slope;
            }

            var outSum = B3;
            for (var i = 0; i < h2Size; i++)
            {
                var sum = b2[i];
                var row = i * h1Size;
                for (var j = 0; j < h1Size; j++)
                {
                    sum += w2[row + j] * h1Scratch[j];
                }
                var act = sum > 0f ? sum : sum * slope;
                if (resScale > 0f) act += resScale * h1Scratch[i];
                h2Scratch[i] = act;
                outSum += w3[i] * act;
            }

            return (float)Math.Tanh(outSum);
        }

        /// <summary>
        /// Zero-allocation action prior forward pass returning score in [-1, +1].
        /// </summary>
        public float EvaluateActionPrior(float[] actionFeatures, float[] pScratch)
        {
            var inSize = ActionInputSize;
            var hSize = PolicyHiddenSize;
            var pw1 = PW1;
            var pb1 = PB1;
            var pw2 = PW2;
            var slope = LeakySlope;

            var outSum = PB2;
            for (var i = 0; i < hSize; i++)
            {
                var sum = pb1[i];
                var row = i * inSize;
                for (var j = 0; j < inSize; j++)
                {
                    sum += pw1[row + j] * actionFeatures[j];
                }
                var act = sum > 0f ? sum : sum * slope;
                pScratch[i] = act;
                outSum += pw2[i] * act;
            }

            return (float)Math.Tanh(outSum);
        }

        /// <summary>
        /// Zero-allocation opening-hand mulligan subset forward pass returning predicted win advantage in [-1, +1].
        /// </summary>
        public float EvaluateMulliganSubset(float[] mulliganFeatures, float[] mScratch)
        {
            if (!HasMulliganHead) return 0f;
            var inSize = MulliganInputSize;
            var hSize = MulliganHiddenSize;
            var mw1 = MW1;
            var mb1 = MB1;
            var mw2 = MW2;
            var slope = LeakySlope;

            var outSum = MB2;
            for (var i = 0; i < hSize; i++)
            {
                var sum = mb1[i];
                var row = i * inSize;
                for (var j = 0; j < inSize; j++)
                {
                    sum += mw1[row + j] * mulliganFeatures[j];
                }
                var act = sum > 0f ? sum : sum * slope;
                mScratch[i] = act;
                outSum += mw2[i] * act;
            }

            return (float)Math.Tanh(outSum);
        }

        public string ToJson()
        {
            var sb = new StringBuilder(160000);
            sb.Append("{\n");
            sb.Append("  \"schemaVersion\": ").Append(SchemaVersion).Append(",\n");
            sb.Append("  \"generation\": ").Append(Generation).Append(",\n");
            sb.Append("  \"trainedGames\": ").Append(TrainedGames).Append(",\n");
            sb.Append("  \"trainedSamples\": ").Append(TrainedSamples).Append(",\n");
            sb.Append("  \"validationLoss\": ").Append(ValidationLoss.ToString("G6", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"validationAccuracy\": ").Append(ValidationAccuracy.ToString("G6", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"createdUtc\": \"").Append(EscapeJsonString(CreatedUtc)).Append("\",\n");
            sb.Append("  \"inputSize\": ").Append(InputSize).Append(",\n");
            sb.Append("  \"hidden1Size\": ").Append(Hidden1Size).Append(",\n");
            sb.Append("  \"hidden2Size\": ").Append(Hidden2Size).Append(",\n");
            sb.Append("  \"actionInputSize\": ").Append(ActionInputSize).Append(",\n");
            sb.Append("  \"policyHiddenSize\": ").Append(PolicyHiddenSize).Append(",\n");
            if (LeakySlope > 0f)
                sb.Append("  \"leakySlope\": ").Append(LeakySlope.ToString("G5", CultureInfo.InvariantCulture)).Append(",\n");
            if (ResidualScale > 0f)
                sb.Append("  \"residualScale\": ").Append(ResidualScale.ToString("G5", CultureInfo.InvariantCulture)).Append(",\n");
            if (HasMulliganHead)
            {
                sb.Append("  \"mulliganInputSize\": ").Append(MulliganInputSize).Append(",\n");
                sb.Append("  \"mulliganHiddenSize\": ").Append(MulliganHiddenSize).Append(",\n");
                sb.Append("  \"mulliganValidationAccuracy\": ").Append(MulliganValidationAccuracy.ToString("G6", CultureInfo.InvariantCulture)).Append(",\n");
            }
            AppendFloatArray(sb, "w1", W1, true);
            AppendFloatArray(sb, "b1", B1, true);
            AppendFloatArray(sb, "w2", W2, true);
            AppendFloatArray(sb, "b2", B2, true);
            AppendFloatArray(sb, "w3", W3, true);
            sb.Append("  \"b3\": ").Append(B3.ToString("G6", CultureInfo.InvariantCulture)).Append(",\n");
            AppendFloatArray(sb, "pw1", PW1, true);
            AppendFloatArray(sb, "pb1", PB1, true);
            AppendFloatArray(sb, "pw2", PW2, true);
            if (HasMulliganHead)
            {
                sb.Append("  \"pb2\": ").Append(PB2.ToString("G6", CultureInfo.InvariantCulture)).Append(",\n");
                AppendFloatArray(sb, "mw1", MW1, true);
                AppendFloatArray(sb, "mb1", MB1, true);
                AppendFloatArray(sb, "mw2", MW2, true);
                sb.Append("  \"mb2\": ").Append(MB2.ToString("G6", CultureInfo.InvariantCulture)).Append("\n");
            }
            else
            {
                sb.Append("  \"pb2\": ").Append(PB2.ToString("G6", CultureInfo.InvariantCulture)).Append("\n");
            }
            sb.Append("}\n");
            return sb.ToString();
        }

        public static AiNeuralValueModel FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Model JSON is empty.");
            var schemaVersion = ReadInt(json, "schemaVersion");
            if (schemaVersion != CurrentSchemaVersion)
                throw new InvalidOperationException($"Unsupported AI model schemaVersion: {schemaVersion}.");

            var inputSize = ReadInt(json, "inputSize");
            var hidden1Size = ReadInt(json, "hidden1Size");
            var hidden2Size = ReadInt(json, "hidden2Size");
            var actionInputSize = ReadInt(json, "actionInputSize");
            var policyHiddenSize = ReadInt(json, "policyHiddenSize");
            if ((inputSize != AiStateFeatureExtractor.FeatureCount &&
                 inputSize != AiStateFeatureExtractor.LegacyFeatureCount176 &&
                 inputSize != AiStateFeatureExtractor.LegacyFeatureCount136 &&
                 inputSize != AiStateFeatureExtractor.LegacyFeatureCount112 &&
                 inputSize != AiStateFeatureExtractor.LegacyFeatureCount) ||
                (actionInputSize != AiStateFeatureExtractor.ActionFeatureCount &&
                 actionInputSize != AiStateFeatureExtractor.LegacyActionFeatureCount28 &&
                 actionInputSize != AiStateFeatureExtractor.LegacyActionFeatureCount))
            {
                throw new InvalidOperationException("AI model feature dimensions do not match AiStateFeatureExtractor.");
            }

            var mulliganInputSize = TryReadInt(json, "mulliganInputSize", 0);
            var mulliganHiddenSize = TryReadInt(json, "mulliganHiddenSize", 0);
            float[]? mw1 = null;
            float[]? mb1 = null;
            float[]? mw2 = null;
            float mb2 = 0f;
            float mulliganValAcc = 0f;
            if (mulliganInputSize > 0 && mulliganHiddenSize > 0)
            {
                if (mulliganInputSize != AiMulliganPolicy.MulliganFeatureCount)
                    throw new InvalidOperationException("AI model mulliganInputSize does not match AiMulliganPolicy.");
                mw1 = ReadFloatArray(json, "mw1", mulliganHiddenSize * mulliganInputSize);
                mb1 = ReadFloatArray(json, "mb1", mulliganHiddenSize);
                mw2 = ReadFloatArray(json, "mw2", mulliganHiddenSize);
                mb2 = ReadFloat(json, "mb2");
                mulliganValAcc = TryReadFloat(json, "mulliganValidationAccuracy", 0f);
            }

            return new AiNeuralValueModel(
                inputSize: inputSize,
                hidden1Size: hidden1Size,
                hidden2Size: hidden2Size,
                w1: ReadFloatArray(json, "w1", hidden1Size * inputSize),
                b1: ReadFloatArray(json, "b1", hidden1Size),
                w2: ReadFloatArray(json, "w2", hidden2Size * hidden1Size),
                b2: ReadFloatArray(json, "b2", hidden2Size),
                w3: ReadFloatArray(json, "w3", hidden2Size),
                b3: ReadFloat(json, "b3"),
                actionInputSize: actionInputSize,
                policyHiddenSize: policyHiddenSize,
                pw1: ReadFloatArray(json, "pw1", policyHiddenSize * actionInputSize),
                pb1: ReadFloatArray(json, "pb1", policyHiddenSize),
                pw2: ReadFloatArray(json, "pw2", policyHiddenSize),
                pb2: ReadFloat(json, "pb2"),
                generation: TryReadInt(json, "generation", 0),
                trainedGames: TryReadInt(json, "trainedGames", 0),
                trainedSamples: TryReadInt(json, "trainedSamples", 0),
                validationLoss: TryReadFloat(json, "validationLoss", 0f),
                validationAccuracy: TryReadFloat(json, "validationAccuracy", 0f),
                createdUtc: TryReadString(json, "createdUtc", string.Empty),
                leakySlope: TryReadFloat(json, "leakySlope", 0f),
                residualScale: TryReadFloat(json, "residualScale", 0f),
                mulliganInputSize: mulliganInputSize,
                mulliganHiddenSize: mulliganHiddenSize,
                mw1: mw1,
                mb1: mb1,
                mw2: mw2,
                mb2: mb2,
                mulliganValidationAccuracy: mulliganValAcc);
        }

        private static void AppendFloatArray(StringBuilder sb, string name, float[] arr, bool trailingComma)
        {
            sb.Append("  \"").Append(name).Append("\": [");
            for (var i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                // Compact 4-5 significant digits keeps file size tiny (~110KB) with negligible precision loss.
                sb.Append(arr[i].ToString("G5", CultureInfo.InvariantCulture));
            }
            sb.Append(trailingComma ? "],\n" : "]\n");
        }

        private static string EscapeJsonString(string s) =>
            string.IsNullOrEmpty(s) ? string.Empty : s.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static int FindPropertyValueStart(string json, string key)
        {
            var token = "\"" + key + "\"";
            var idx = json.IndexOf(token, StringComparison.Ordinal);
            if (idx < 0) return -1;
            var colon = json.IndexOf(':', idx + token.Length);
            if (colon < 0) return -1;
            var pos = colon + 1;
            while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
            return pos < json.Length ? pos : -1;
        }

        private static int ReadInt(string json, string key)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0) throw new InvalidOperationException($"Missing JSON property '{key}'.");
            var end = pos;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-')) end++;
            return int.Parse(json.Substring(pos, end - pos), CultureInfo.InvariantCulture);
        }

        private static int TryReadInt(string json, string key, int fallback)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0) return fallback;
            var end = pos;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-')) end++;
            return int.TryParse(json.Substring(pos, end - pos), NumberStyles.Integer, CultureInfo.InvariantCulture, out var val) ? val : fallback;
        }

        private static float ReadFloat(string json, string key)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0) throw new InvalidOperationException($"Missing JSON property '{key}'.");
            var end = pos;
            while (end < json.Length && IsNumberChar(json[end])) end++;
            return float.Parse(json.Substring(pos, end - pos), CultureInfo.InvariantCulture);
        }

        private static float TryReadFloat(string json, string key, float fallback)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0) return fallback;
            var end = pos;
            while (end < json.Length && IsNumberChar(json[end])) end++;
            return float.TryParse(json.Substring(pos, end - pos), NumberStyles.Float, CultureInfo.InvariantCulture, out var val) ? val : fallback;
        }

        private static string TryReadString(string json, string key, string fallback)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0 || json[pos] != '"') return fallback;
            var start = pos + 1;
            var end = json.IndexOf('"', start);
            return end > start ? json.Substring(start, end - start) : fallback;
        }

        private static float[] ReadFloatArray(string json, string key, int expectedCount)
        {
            var pos = FindPropertyValueStart(json, key);
            if (pos < 0 || json[pos] != '[')
                throw new InvalidOperationException($"Missing JSON array '{key}'.");
            var close = json.IndexOf(']', pos + 1);
            if (close < 0) throw new InvalidOperationException($"Unterminated JSON array '{key}'.");

            var result = new float[expectedCount];
            var count = 0;
            var i = pos + 1;
            while (i < close)
            {
                while (i < close && (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
                if (i >= close) break;
                var start = i;
                while (i < close && IsNumberChar(json[i])) i++;
                if (count >= expectedCount)
                    throw new InvalidOperationException($"JSON array '{key}' exceeded expected length {expectedCount}.");
                result[count++] = float.Parse(json.Substring(start, i - start), CultureInfo.InvariantCulture);
            }

            if (count != expectedCount)
                throw new InvalidOperationException($"JSON array '{key}' had {count} elements, expected {expectedCount}.");
            return result;
        }

        private static bool IsNumberChar(char c) =>
            char.IsDigit(c) || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';
    }
}
