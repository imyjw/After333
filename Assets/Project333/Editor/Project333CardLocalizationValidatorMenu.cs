using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEditor;
using UnityEngine;

namespace Project333.Editor
{
    public static class Project333CardLocalizationValidatorMenu
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string LocalizationDirPath = "Assets/Project333/Resources/Project333/Localization";
        private const string CardArtworkDirPath = "Assets/Project333/Resources/Project333/CardArtwork";

        private static readonly Regex CurlyTokenPattern = new Regex(@"\{([^}]+)\}", RegexOptions.Compiled);
        private static readonly Regex PlaceholderIndexPattern = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);
        private static readonly HashSet<string> ValidIconTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "gold", "mana", "qi", "power", "pdef", "mdef",
        };
        private static readonly HashSet<string> SpecialArtworkIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Master",
        };
        private static readonly HashSet<string> NonCardFrontArtworkIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "OpponentCardBack",
            "OpponentCardBack2",
            "TrapHidden",
        };

        [Serializable]
        private sealed class CatalogFileDto
        {
            public string language;
            public CardEntryDto[] cards;
        }

        [Serializable]
        private sealed class CardEntryDto
        {
            public string id;
            public string name;
            public string race;
            public string effect;
            public string effectBox;
        }

        [Serializable]
        private sealed class UiCatalogFileDto
        {
            public string language;
            public UiEntryDto[] entries;
        }

        [Serializable]
        private sealed class UiEntryDto
        {
            public string key;
            public string value;
        }

        [MenuItem("Tools/Project333/Localization/Validate Card Localization")]
        public static void ValidateCardLocalization()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var report = RunValidation(errors, warnings);

            if (errors.Count == 0)
            {
                Debug.Log(report);
                EditorUtility.DisplayDialog(
                    "33OR3 Card Localization",
                    $"Validation passed (Errors: 0, Warnings: {warnings.Count}).\nCheck Console for coverage details.",
                    "OK");
            }
            else
            {
                Debug.LogError(report);
                EditorUtility.DisplayDialog(
                    "33OR3 Card Localization",
                    $"Validation found {errors.Count} error(s) and {warnings.Count} warning(s).\nCheck Console for details.",
                    "OK");
            }
        }

        [MenuItem("Tools/Project333/Localization/Validate UI Localization")]
        public static void ValidateUiLocalization()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var report = RunUiValidation(errors, warnings);

            if (errors.Count == 0)
            {
                Debug.Log(report);
                EditorUtility.DisplayDialog(
                    "33OR3 UI Localization",
                    $"UI validation passed (Errors: 0, Warnings: {warnings.Count}).\nCheck Console for details.",
                    "OK");
            }
            else
            {
                Debug.LogError(report);
                EditorUtility.DisplayDialog(
                    "33OR3 UI Localization",
                    $"UI validation found {errors.Count} error(s) and {warnings.Count} warning(s).\nCheck Console for details.",
                    "OK");
            }
        }

        public static string RunUiValidation(List<string> errors, List<string> warnings)
        {
            var root = Directory.GetCurrentDirectory();
            var koPath = Path.Combine(root, LocalizationDirPath, "ui_ko.json");
            var enPath = Path.Combine(root, LocalizationDirPath, "ui_en.json");

            var koEntries = LoadUiCatalogFile(koPath, "ko", errors);
            var enEntries = LoadUiCatalogFile(enPath, "en", errors);

            var allKeys = new HashSet<string>(koEntries.Keys, StringComparer.Ordinal);
            allKeys.UnionWith(enEntries.Keys);

            foreach (var key in allKeys)
            {
                var hasKo = koEntries.TryGetValue(key, out var koVal);
                var hasEn = enEntries.TryGetValue(key, out var enVal);
                if (!hasKo)
                {
                    errors.Add($"Missing KO UI string for key '{key}' in ui_ko.json.");
                    continue;
                }

                if (!hasEn)
                {
                    errors.Add($"Missing EN UI string for key '{key}' in ui_en.json.");
                    continue;
                }

                if (string.IsNullOrEmpty(koVal))
                {
                    errors.Add($"[ko] Empty UI string value for key '{key}'.");
                }

                if (string.IsNullOrEmpty(enVal))
                {
                    errors.Add($"[en] Empty UI string value for key '{key}'.");
                }

                var koPh = ExtractPlaceholderIndices(koVal);
                var enPh = ExtractPlaceholderIndices(enVal);
                if (!koPh.SetEquals(enPh))
                {
                    errors.Add($"Placeholder mismatch for UI key '{key}': ko={{{string.Join(",", koPh)}}} vs en={{{string.Join(",", enPh)}}}.");
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"33OR3 UI Localization Validation — Keys: {allKeys.Count} (KO={koEntries.Count}, EN={enEntries.Count})");
            sb.AppendLine($"Errors: {errors.Count}, Warnings: {warnings.Count}");
            foreach (var err in errors) sb.AppendLine($"[ERROR] {err}");
            foreach (var warn in warnings) sb.AppendLine($"[WARN] {warn}");
            return sb.ToString();
        }

        private static Dictionary<string, string> LoadUiCatalogFile(string path, string expectedLang, List<string> errors)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!File.Exists(path))
            {
                errors.Add($"Missing UI localization file: {path}");
                return result;
            }

            var dto = JsonUtility.FromJson<UiCatalogFileDto>(File.ReadAllText(path));
            if (dto == null || dto.entries == null)
            {
                errors.Add($"Failed to parse UI localization JSON: {path}");
                return result;
            }

            if (!string.Equals(dto.language, expectedLang, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"UI localization file '{Path.GetFileName(path)}' declares language '{dto.language}', expected '{expectedLang}'.");
            }

            for (var i = 0; i < dto.entries.Length; i++)
            {
                var entry = dto.entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                {
                    errors.Add($"Empty key at index {i} in {Path.GetFileName(path)}.");
                    continue;
                }

                var key = entry.key.Trim();
                if (result.ContainsKey(key))
                {
                    errors.Add($"Duplicate UI key '{key}' in {Path.GetFileName(path)}.");
                    continue;
                }

                result[key] = entry.value ?? string.Empty;
            }

            return result;
        }

        private static HashSet<string> ExtractPlaceholderIndices(string text)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return set;
            var matches = PlaceholderIndexPattern.Matches(text);
            for (var i = 0; i < matches.Count; i++)
            {
                set.Add(matches[i].Groups[1].Value);
            }
            return set;
        }

        public static string RunValidation(List<string> errors, List<string> warnings)
        {
            var root = Directory.GetCurrentDirectory();
            var cardsAbsolute = Path.Combine(root, CardsJsonPath);
            var koAbsolute = Path.Combine(root, LocalizationDirPath, "cards_ko.json");
            var enAbsolute = Path.Combine(root, LocalizationDirPath, "cards_en.json");
            var artworkDirAbsolute = Path.Combine(root, CardArtworkDirPath);
            var atlasAbsolute = Path.Combine(root, LocalizationDirPath, "CardResourceIconsAtlas.png");
            if (!File.Exists(atlasAbsolute))
            {
                errors.Add($"Missing inline icon atlas: {LocalizationDirPath}/CardResourceIconsAtlas.png");
            }

            var canonicalIds = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
            var activeIds = new HashSet<string>(StringComparer.Ordinal);
            if (!File.Exists(cardsAbsolute))
            {
                errors.Add($"Missing {CardsJsonPath}");
            }
            else
            {
                var db = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(cardsAbsolute));
                var defs = db.ToDefinitions();
                var origArtStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (Directory.Exists(artworkDirAbsolute))
                {
                    foreach (var artFile in Directory.GetFiles(artworkDirAbsolute, "*.png"))
                    {
                        var stem = Path.GetFileNameWithoutExtension(artFile);
                        if (!NonCardFrontArtworkIds.Contains(stem))
                        {
                            origArtStems.Add(stem);
                        }
                    }
                }

                for (var i = 0; i < defs.Count; i++)
                {
                    var def = defs[i];
                    if (def == null || string.IsNullOrWhiteSpace(def.CardId)) continue;
                    canonicalIds[def.CardId] = def;
                    if (def.IncludeInDraft || origArtStems.Contains(def.CardId))
                    {
                        activeIds.Add(def.CardId);
                    }
                }
            }

            var koEntries = LoadCatalogFile(koAbsolute, "ko", errors);
            var enEntries = LoadCatalogFile(enAbsolute, "en", errors);

            // Exact-case filename index for Android Resources.Load safety.
            var blankFilesExact = new HashSet<string>(StringComparer.Ordinal);
            if (Directory.Exists(artworkDirAbsolute))
            {
                foreach (var file in Directory.GetFiles(artworkDirAbsolute, "*.png"))
                {
                    var stem = Path.GetFileNameWithoutExtension(file);
                    if (!NonCardFrontArtworkIds.Contains(stem))
                    {
                        blankFilesExact.Add(stem);
                    }
                }
            }

            var allLocalizedIds = new HashSet<string>(koEntries.Keys, StringComparer.OrdinalIgnoreCase);
            allLocalizedIds.UnionWith(enEntries.Keys);

            foreach (var id in allLocalizedIds)
            {
                string canonical;
                if (canonicalIds.TryGetValue(id, out var def))
                {
                    canonical = def.CardId;
                }
                else if (SpecialArtworkIds.Contains(id))
                {
                    canonical = "Master";
                }
                else
                {
                    errors.Add($"Unknown CardId in localization JSON: '{id}' (not in cards.json).");
                    continue;
                }
                if (!koEntries.TryGetValue(id, out var ko))
                {
                    errors.Add($"Missing KO entry in cards_ko.json for '{canonical}'.");
                }
                else
                {
                    ValidateEntry("ko", canonical, ko, errors);
                }

                if (!enEntries.TryGetValue(id, out var en))
                {
                    errors.Add($"Missing EN entry in cards_en.json for '{canonical}'.");
                }
                else
                {
                    ValidateEntry("en", canonical, en, errors);
                }

                if (!blankFilesExact.Contains(canonical))
                {
                    errors.Add($"Missing exact-case blank PNG for '{canonical}' at {CardArtworkDirPath}/{canonical}.png (required for Android).");
                }
            }

            foreach (var blankStem in blankFilesExact)
            {
                if (!allLocalizedIds.Contains(blankStem))
                {
                    warnings.Add($"Card PNG '{blankStem}.png' exists in CardArtwork/ but has no localization JSON entry yet.");
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"33OR3 Card Localization Validation — Registered: {allLocalizedIds.Count} / {activeIds.Count} active cards");
            sb.AppendLine($"Errors: {errors.Count}, Warnings: {warnings.Count}");
            foreach (var err in errors) sb.AppendLine($"[ERROR] {err}");
            foreach (var warn in warnings) sb.AppendLine($"[WARN] {warn}");
            return sb.ToString();
        }

        private static Dictionary<string, CardEntryDto> LoadCatalogFile(string path, string expectedLang, List<string> errors)
        {
            var result = new Dictionary<string, CardEntryDto>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path))
            {
                errors.Add($"Missing localization file: {path}");
                return result;
            }

            var dto = JsonUtility.FromJson<CatalogFileDto>(File.ReadAllText(path));
            if (dto == null || dto.cards == null)
            {
                errors.Add($"Failed to parse localization JSON: {path}");
                return result;
            }

            if (!string.Equals(dto.language, expectedLang, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Localization file '{Path.GetFileName(path)}' declares language '{dto.language}', expected '{expectedLang}'.");
            }

            for (var i = 0; i < dto.cards.Length; i++)
            {
                var entry = dto.cards[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.id))
                {
                    errors.Add($"Empty id at index {i} in {Path.GetFileName(path)}.");
                    continue;
                }

                if (result.ContainsKey(entry.id))
                {
                    errors.Add($"Duplicate CardId '{entry.id}' in {Path.GetFileName(path)}.");
                    continue;
                }

                result[entry.id] = entry;
            }

            return result;
        }

        private static void ValidateEntry(string lang, string canonicalId, CardEntryDto entry, List<string> errors)
        {
            if (!string.Equals(entry.id, canonicalId, StringComparison.Ordinal))
            {
                errors.Add($"[{lang}] CardId casing mismatch: '{entry.id}' vs canonical '{canonicalId}'.");
            }

            if (string.IsNullOrWhiteSpace(entry.name))
            {
                errors.Add($"[{lang}] '{canonicalId}' has empty name.");
            }

            var effect = entry.effect ?? string.Empty;
            var matches = CurlyTokenPattern.Matches(effect);
            for (var i = 0; i < matches.Count; i++)
            {
                var token = matches[i].Groups[1].Value;
                if (!ValidIconTokens.Contains(token))
                {
                    errors.Add($"[{lang}] '{canonicalId}' uses unknown icon token '{{{token}}}'.");
                }
            }

            CheckBalancedTag(lang, canonicalId, effect, "<b>", "</b>", errors);
            CheckBalancedColorTags(lang, canonicalId, effect, errors);
        }

        private static void CheckBalancedTag(string lang, string cardId, string text, string openTag, string closeTag, List<string> errors)
        {
            var openCount = CountOccurrences(text, openTag);
            var closeCount = CountOccurrences(text, closeTag);
            if (openCount != closeCount)
            {
                errors.Add($"[{lang}] '{cardId}' has unbalanced {openTag}/{closeTag} tags ({openCount} vs {closeCount}).");
            }
        }

        private static void CheckBalancedColorTags(string lang, string cardId, string text, List<string> errors)
        {
            var openCount = CountOccurrences(text, "<color=");
            var closeCount = CountOccurrences(text, "</color>");
            if (openCount != closeCount)
            {
                errors.Add($"[{lang}] '{cardId}' has unbalanced <color=>/</color> tags ({openCount} vs {closeCount}).");
            }
        }

        private static int CountOccurrences(string source, string value)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(value)) return 0;
            var count = 0;
            var index = 0;
            while ((index = source.IndexOf(value, index, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
