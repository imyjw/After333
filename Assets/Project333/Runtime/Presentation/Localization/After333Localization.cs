using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Localization
{
    public enum GameLanguage
    {
        Korean = 0,
        English = 1,
    }

    /// <summary>
    /// Three card effect text box layouts matching the three physical card frame silhouettes:
    /// 1) Unit/Building (bottom-left ATK + bottom-right HP cutouts),
    /// 2) Spell with stat badge (bottom-left wand cutout only),
    /// 3) Spell without stat badge (full wide bottom rectangle).
    /// </summary>
    public enum CardEffectBoxKind
    {
        UnitOrBuilding = 0,
        SpellWithStat = 1,
        SpellWithoutStat = 2,
    }

    public readonly struct LocalizedCardFaceText
    {
        public LocalizedCardFaceText(
            string cardId,
            string name,
            string race,
            string effect,
            CardEffectBoxKind effectBoxKind = CardEffectBoxKind.UnitOrBuilding)
        {
            CardId = cardId ?? string.Empty;
            Name = name ?? string.Empty;
            Race = race ?? string.Empty;
            Effect = effect ?? string.Empty;
            EffectBoxKind = effectBoxKind;
        }

        public string CardId { get; }
        public string Name { get; }
        public string Race { get; }
        public string Effect { get; }
        public CardEffectBoxKind EffectBoxKind { get; }
        public bool HasRace => !string.IsNullOrWhiteSpace(Race);
    }

    /// <summary>
    /// Runtime language state and per-language card localization loader.
    /// Reads Resources/Project333/Localization/cards_{ko,en}.json and single-base blank card artwork
    /// from Resources/Project333/CardArtwork/&lt;CanonicalCardId&gt;.png.
    /// Defaults to Korean and seamlessly falls back for any unregistered card.
    /// </summary>
    public static class After333Localization
    {
        public const string LanguagePrefsKey = "After333.Language";
        private const string LocalizationResourcePrefix = "Project333/Localization/cards_";
        private const string UiLocalizationResourcePrefix = "Project333/Localization/ui_";
        private const string CardDatabaseResourcePath = "Project333/Data/cards";
        private const string BlankArtworkResourceFolder = "Project333/CardArtwork/";
        private static readonly Regex RichTagPattern = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex TokenFollowedByValuePattern = new Regex(
            @"\{(gold|mana|qi|power|pdef|mdef)\}(?=[0-9+\-])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TokenPlainPattern = new Regex(
            @"\{(gold|mana|qi|power|pdef|mdef)\}",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        [Serializable]
        private sealed class LanguageCardCatalogDto
        {
            public string language;
            public LanguageCardEntryDto[] cards;
        }

        [Serializable]
        private sealed class LanguageCardEntryDto
        {
            public string id;
            public string name;
            public string race;
            public string effect;
            public string effectBox;
        }

        [Serializable]
        private sealed class UiStringCatalogDto
        {
            public string language;
            public UiStringEntryDto[] entries;
        }

        [Serializable]
        private sealed class UiStringEntryDto
        {
            public string key;
            public string value;
        }

        private static bool _initialized;
        private static bool _suppressPersistenceForTests;
        private static GameLanguage _currentLanguage = GameLanguage.Korean;

        private static bool _catalogsLoaded;
        private static bool _uiCatalogsLoaded;
        private static bool _cardDatabaseLoaded;

        private static readonly Dictionary<GameLanguage, Dictionary<string, LanguageCardEntryDto>> EntriesByLanguage =
            new Dictionary<GameLanguage, Dictionary<string, LanguageCardEntryDto>>();
        private static readonly Dictionary<GameLanguage, Dictionary<string, string>> UiStringsByLanguage =
            new Dictionary<GameLanguage, Dictionary<string, string>>();
        private static readonly Dictionary<GameLanguage, ReverseUiCatalog> ReverseUiCatalogs =
            new Dictionary<GameLanguage, ReverseUiCatalog>();
        private static readonly HashSet<string> RegisteredUiKeys =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> RegisteredUiKeyList = new List<string>();
        private static readonly HashSet<string> RegisteredCardIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> RegisteredCardIdList = new List<string>();

        private static readonly Dictionary<string, CardEffectBoxKind> EffectBoxKindById =
            new Dictionary<string, CardEffectBoxKind>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> CanonicalCardIdById =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Sprite> BlankArtworkCache =
            new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        // Looks a displayed string up by its value, so text that is already on screen (status lines, error
        // messages) or that comes from Unity-free shared battle rules can be shown in the current language.
        private sealed class ReverseUiTemplate
        {
            public string Key;
            public Regex Pattern;
            public int ArgumentCount;
            public int LiteralLength;
        }

        private sealed class ReverseUiCatalog
        {
            public readonly Dictionary<string, List<string>> KeysByValue =
                new Dictionary<string, List<string>>(StringComparer.Ordinal);
            public readonly List<ReverseUiTemplate> Templates = new List<ReverseUiTemplate>();
        }

        private const int MinimumTemplateLiteralLength = 2;
        private const int MaximumRelocalizeDepth = 3;
        private static readonly Regex UiPlaceholderPattern =
            new Regex(@"\{(\d+)(?:[,:][^{}]*)?\}", RegexOptions.Compiled);

        public static event Action<GameLanguage> LanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        public static bool IsEnglish => CurrentLanguage == GameLanguage.English;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad()
        {
            _suppressPersistenceForTests = false;
            ReloadFromPrefs();
        }

        public static string GetLanguageCode(GameLanguage language)
        {
            switch (language)
            {
                case GameLanguage.English:
                    return "en";
                default:
                    return "ko";
            }
        }

        public static void ReloadFromPrefs()
        {
            var raw = PlayerPrefs.GetInt(LanguagePrefsKey, (int)GameLanguage.Korean);
            var resolved = Enum.IsDefined(typeof(GameLanguage), raw)
                ? (GameLanguage)raw
                : GameLanguage.Korean;
            _initialized = true;
            var changed = _currentLanguage != resolved;
            _currentLanguage = resolved;
            if (changed)
            {
                InvokeLanguageChanged(_currentLanguage);
            }
        }

        public static void SetLanguage(GameLanguage language, bool persist = true)
        {
            EnsureInitialized();
            var normalized = Enum.IsDefined(typeof(GameLanguage), language)
                ? language
                : GameLanguage.Korean;
            var changed = _currentLanguage != normalized;
            _currentLanguage = normalized;

            if (persist && !_suppressPersistenceForTests && !TutorialRuntimeIsolation.IsActive)
            {
                PlayerPrefs.SetInt(LanguagePrefsKey, (int)_currentLanguage);
            }

            if (changed)
            {
                InvokeLanguageChanged(_currentLanguage);
            }
        }

        private static void InvokeLanguageChanged(GameLanguage language)
        {
            var handlers = LanguageChanged;
            if (handlers == null)
            {
                return;
            }

            foreach (var raw in handlers.GetInvocationList())
            {
                var callback = (Action<GameLanguage>)raw;
                if (callback.Target is UnityEngine.Object unityTarget && unityTarget == null)
                {
                    LanguageChanged -= callback;
                    continue;
                }

                callback.Invoke(language);
            }
        }

        public static void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == GameLanguage.Korean
                ? GameLanguage.English
                : GameLanguage.Korean);
        }

        public static void Save()
        {
            if (_suppressPersistenceForTests || TutorialRuntimeIsolation.IsActive)
            {
                return;
            }

            EnsureInitialized();
            PlayerPrefs.SetInt(LanguagePrefsKey, (int)_currentLanguage);
            PlayerPrefs.Save();
        }

        public static IReadOnlyList<string> GetRegisteredCardIds()
        {
            EnsureCatalogsLoaded();
            return RegisteredCardIdList;
        }

        public static IReadOnlyList<string> GetRegisteredUiKeys()
        {
            EnsureUiCatalogsLoaded();
            return RegisteredUiKeyList;
        }

        public static bool TryGetUiString(string key, GameLanguage language, out string value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            EnsureUiCatalogsLoaded();
            var trimmed = key.Trim();
            if (UiStringsByLanguage.TryGetValue(language, out var table) &&
                table != null &&
                table.TryGetValue(trimmed, out var found) &&
                found != null)
            {
                value = found;
                return true;
            }

            return false;
        }

        public static string T(string key, string fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return fallback ?? string.Empty;
            }

            var lang = CurrentLanguage;
            if (TryGetUiString(key, lang, out var localized))
            {
                return localized;
            }

            if (lang != GameLanguage.Korean && TryGetUiString(key, GameLanguage.Korean, out var koFallback))
            {
                return koFallback;
            }

            return fallback ?? key;
        }

        public static string FormatSurplusConversionNote(int totalCopies, long gold)
        {
            if (gold <= 0) return string.Empty;
            return Tf("common.surplus_conversion", totalCopies, gold);
        }

        public static string Tf(string key, params object[] args)
        {
            var template = T(key, key);
            if (args == null || args.Length == 0)
            {
                return template;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        /// <summary>
        /// Re-renders a UI string that is already displayed in another language with the current language.
        /// Unknown text (player names, raw server text, English-only diagnostics) is returned unchanged.
        /// <paramref name="preferredKeyPrefixes"/> decides between keys that share the same value.
        /// </summary>
        public static string Relocalize(string displayedText, params string[] preferredKeyPrefixes)
        {
            if (string.IsNullOrWhiteSpace(displayedText))
            {
                return displayedText;
            }

            var target = CurrentLanguage;
            foreach (GameLanguage source in Enum.GetValues(typeof(GameLanguage)))
            {
                if (source != target &&
                    TryRelocalize(displayedText, source, target, preferredKeyPrefixes, 0, out var localized))
                {
                    return localized;
                }
            }

            return displayedText;
        }

        /// <summary>
        /// Localizes Korean text produced by Unity-free shared code (battle rules also linked by the server)
        /// or sent by the server. Korean mode always returns the original text untouched.
        /// </summary>
        public static string LocalizeKoreanMessage(string koreanText, params string[] preferredKeyPrefixes)
        {
            if (string.IsNullOrWhiteSpace(koreanText) || CurrentLanguage == GameLanguage.Korean)
            {
                return koreanText;
            }

            return TryRelocalize(koreanText, GameLanguage.Korean, CurrentLanguage, preferredKeyPrefixes, 0, out var localized)
                ? localized
                : koreanText;
        }

        /// <summary>
        /// Serialized Inspector labels: the stock text follows the language, a custom text set in the Editor is kept.
        /// </summary>
        public static string LocalizeAuthored(string authoredText, string key)
        {
            return string.IsNullOrWhiteSpace(authoredText) || IsStockText(authoredText, key)
                ? T(key, authoredText)
                : authoredText;
        }

        /// <summary>
        /// Text objects whose wording lives only in the scene file. The scene itself is never edited; a label that
        /// still shows the stock wording is switched at runtime and a custom wording is left alone.
        /// </summary>
        public static void ApplySceneLabel(Text label, string key)
        {
            if (label != null && IsStockText(label.text, key))
            {
                label.text = T(key, label.text);
            }
        }

        /// <summary>True when the text is the catalog wording of this key in any language.</summary>
        public static bool IsStockText(string text, string key)
        {
            foreach (GameLanguage language in Enum.GetValues(typeof(GameLanguage)))
            {
                if (TryGetUiString(key, language, out var value) && string.Equals(value, text, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryRelocalize(
            string text,
            GameLanguage source,
            GameLanguage target,
            string[] preferredKeyPrefixes,
            int depth,
            out string localized)
        {
            localized = null;
            if (depth >= MaximumRelocalizeDepth)
            {
                return false;
            }

            var catalog = GetReverseUiCatalog(source);
            if (catalog.KeysByValue.TryGetValue(text, out var keys) &&
                TryGetUiString(SelectPreferredKey(keys, preferredKeyPrefixes), target, out localized))
            {
                return true;
            }

            ReverseUiTemplate bestTemplate = null;
            Match bestMatch = null;
            foreach (var template in catalog.Templates)
            {
                // Sorted by literal length: after the first hit only an equally specific preferred key can win.
                if (bestTemplate != null &&
                    (template.LiteralLength < bestTemplate.LiteralLength || HasPreferredPrefix(bestTemplate.Key, preferredKeyPrefixes)))
                {
                    break;
                }

                if (bestTemplate != null && !HasPreferredPrefix(template.Key, preferredKeyPrefixes))
                {
                    continue;
                }

                var match = template.Pattern.Match(text);
                if (match.Success)
                {
                    bestTemplate = template;
                    bestMatch = match;
                }
            }

            if (bestTemplate == null || !TryGetUiString(bestTemplate.Key, target, out var targetTemplate))
            {
                return false;
            }

            var arguments = new object[bestTemplate.ArgumentCount];
            for (var i = 0; i < arguments.Length; i++)
            {
                var captured = bestMatch.Groups["a" + i.ToString(CultureInfo.InvariantCulture)].Value;
                arguments[i] = TryRelocalize(captured, source, target, preferredKeyPrefixes, depth + 1, out var nested)
                    ? nested
                    : captured;
            }

            try
            {
                localized = string.Format(CultureInfo.InvariantCulture, targetTemplate, arguments);
                return true;
            }
            catch (FormatException)
            {
                localized = null;
                return false;
            }
        }

        private static string SelectPreferredKey(List<string> keys, string[] preferredKeyPrefixes)
        {
            for (var i = 0; i < keys.Count; i++)
            {
                if (HasPreferredPrefix(keys[i], preferredKeyPrefixes))
                {
                    return keys[i];
                }
            }

            return keys[0];
        }

        private static bool HasPreferredPrefix(string key, string[] preferredKeyPrefixes)
        {
            if (preferredKeyPrefixes == null)
            {
                return false;
            }

            for (var i = 0; i < preferredKeyPrefixes.Length; i++)
            {
                if (!string.IsNullOrEmpty(preferredKeyPrefixes[i]) &&
                    key.StartsWith(preferredKeyPrefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static ReverseUiCatalog GetReverseUiCatalog(GameLanguage language)
        {
            EnsureUiCatalogsLoaded();
            if (ReverseUiCatalogs.TryGetValue(language, out var existing))
            {
                return existing;
            }

            var catalog = new ReverseUiCatalog();
            ReverseUiCatalogs[language] = catalog;
            if (!UiStringsByLanguage.TryGetValue(language, out var table) || table == null)
            {
                return catalog;
            }

            for (var i = 0; i < RegisteredUiKeyList.Count; i++)
            {
                var key = RegisteredUiKeyList[i];
                if (!table.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (!catalog.KeysByValue.TryGetValue(value, out var keys))
                {
                    keys = new List<string>(1);
                    catalog.KeysByValue[value] = keys;
                }

                keys.Add(key);
                if (TryCreateReverseTemplate(key, value, out var template))
                {
                    catalog.Templates.Add(template);
                }
            }

            catalog.Templates.Sort((left, right) =>
            {
                var order = right.LiteralLength.CompareTo(left.LiteralLength);
                return order != 0 ? order : string.CompareOrdinal(left.Key, right.Key);
            });
            return catalog;
        }

        private static bool TryCreateReverseTemplate(string key, string value, out ReverseUiTemplate template)
        {
            template = null;
            var placeholders = UiPlaceholderPattern.Matches(value);
            if (placeholders.Count == 0 || value.Contains("{{") || value.Contains("}}"))
            {
                return false;
            }

            var pattern = new StringBuilder("\\A");
            var seen = new HashSet<int>();
            var argumentCount = 0;
            var literalLength = 0;
            var position = 0;
            for (var i = 0; i <= placeholders.Count; i++)
            {
                var literalEnd = i < placeholders.Count ? placeholders[i].Index : value.Length;
                var literal = value.Substring(position, literalEnd - position);
                for (var c = 0; c < literal.Length; c++)
                {
                    if (char.IsLetterOrDigit(literal[c])) literalLength++;
                }

                pattern.Append(Regex.Escape(literal));
                if (i == placeholders.Count)
                {
                    break;
                }

                var index = int.Parse(placeholders[i].Groups[1].Value, CultureInfo.InvariantCulture);
                var groupName = "a" + index.ToString(CultureInfo.InvariantCulture);
                pattern.Append(seen.Add(index) ? "(?<" + groupName + ">.*?)" : "\\k<" + groupName + ">");
                argumentCount = Math.Max(argumentCount, index + 1);
                position = placeholders[i].Index + placeholders[i].Length;
            }

            if (literalLength < MinimumTemplateLiteralLength)
            {
                return false;
            }

            pattern.Append("\\z");
            template = new ReverseUiTemplate
            {
                Key = key,
                Pattern = new Regex(pattern.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant),
                ArgumentCount = argumentCount,
                LiteralLength = literalLength,
            };
            return true;
        }

        public static bool HasLocalizedCardFace(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            EnsureCatalogsLoaded();
            return RegisteredCardIds.Contains(cardId.Trim());
        }

        public static bool IsPilotCard(string cardId)
        {
            return HasLocalizedCardFace(cardId);
        }

        public static string GetCanonicalCardId(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return string.Empty;
            }

            var trimmed = cardId.Trim();
            EnsureCardDatabaseLoaded();
            if (CanonicalCardIdById.TryGetValue(trimmed, out var canonical) && !string.IsNullOrWhiteSpace(canonical))
            {
                return canonical;
            }

            EnsureCatalogsLoaded();
            if (TryGetLanguageEntry(GameLanguage.Korean, trimmed, out var koEntry) && !string.IsNullOrWhiteSpace(koEntry.id))
            {
                return koEntry.id.Trim();
            }

            if (TryGetLanguageEntry(GameLanguage.English, trimmed, out var enEntry) && !string.IsNullOrWhiteSpace(enEntry.id))
            {
                return enEntry.id.Trim();
            }

            return trimmed;
        }

        public static bool TryGetLocalizedCardName(string cardId, out string name)
        {
            return TryGetLocalizedCardName(cardId, CurrentLanguage, out name);
        }

        public static bool TryGetLocalizedCardName(string cardId, GameLanguage language, out string name)
        {
            name = null;
            if (!TryGetCardFaceText(cardId, language, out var face) || string.IsNullOrWhiteSpace(face.Name))
            {
                return false;
            }

            name = face.Name;
            return true;
        }

        public static string GetLocalizedCardName(string cardId, string fallbackName)
        {
            return TryGetLocalizedCardName(cardId, out var localized)
                ? localized
                : fallbackName;
        }

        /// <summary>
        /// Resolves a card's display name for UI lists, tooltips, detail panels, and combat logs.
        /// In Korean mode, preserves the caller's canonical Korean fallback (if provided) so spacing
        /// in existing UI/logs remains identical; in English/other languages, uses the localized catalog.
        /// </summary>
        public static string ResolveUiCardName(string cardId, string koreanFallback = null)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return koreanFallback ?? string.Empty;
            }

            var trimmed = cardId.Trim();
            if (CurrentLanguage == GameLanguage.Korean)
            {
                if (!string.IsNullOrWhiteSpace(koreanFallback))
                {
                    return koreanFallback;
                }

                if (string.Equals(trimmed, "Master", StringComparison.OrdinalIgnoreCase))
                {
                    return "마스터";
                }

                return TryGetLocalizedCardName(trimmed, GameLanguage.Korean, out var koName)
                    ? koName
                    : trimmed;
            }

            if (TryGetLocalizedCardName(trimmed, CurrentLanguage, out var localized))
            {
                return localized;
            }

            if (string.Equals(trimmed, "Master", StringComparison.OrdinalIgnoreCase))
            {
                return "Master";
            }

            return !string.IsNullOrWhiteSpace(koreanFallback) ? koreanFallback : trimmed;
        }

        public static bool TryGetLocalizedCardEffectPlainText(string cardId, GameLanguage language, out string plainEffect)
        {
            plainEffect = string.Empty;
            if (!TryGetCardFaceText(cardId, language, out var face))
            {
                return false;
            }

            var raw = face.Effect ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                plainEffect = string.Empty;
                return true;
            }

            var stripped = RichTagPattern.Replace(raw, string.Empty);
            stripped = stripped.Replace("{mdef}{pdef}", language == GameLanguage.English ? "Magic/Physical Def " : "마법·물리 방어력 ");
            stripped = stripped.Replace("{pdef}{mdef}", language == GameLanguage.English ? "Physical/Magic Def " : "물리·마법 방어력 ");
            stripped = TokenFollowedByValuePattern.Replace(stripped, match => ResolvePlainIconToken(match.Groups[1].Value, language) + " ");
            stripped = TokenPlainPattern.Replace(stripped, match => ResolvePlainIconToken(match.Groups[1].Value, language));
            plainEffect = stripped.Replace("\r\n", "\n").Trim();
            return true;
        }

        private static string ResolvePlainIconToken(string token, GameLanguage language)
        {
            var isEn = language == GameLanguage.English;
            switch ((token ?? string.Empty).ToLowerInvariant())
            {
                case "gold": return isEn ? "Gold" : "골드";
                case "mana": return isEn ? "Mana" : "마나";
                case "qi": return isEn ? "Qi" : "기";
                case "power": return isEn ? "Power" : "전력";
                case "pdef": return isEn ? "Physical Def" : "물리 방어력";
                case "mdef": return isEn ? "Magic Def" : "마법 방어력";
                default: return token ?? string.Empty;
            }
        }

        public static string GetLocalizedAffiliation(CardAffiliation affiliation)
        {
            return GetLocalizedAffiliation(affiliation, CurrentLanguage);
        }

        public static string GetLocalizedAffiliation(CardAffiliation affiliation, GameLanguage language)
        {
            if (language == GameLanguage.English)
            {
                switch (affiliation)
                {
                    case CardAffiliation.Murim: return "Murim";
                    case CardAffiliation.Fantasy: return "Fantasy";
                    case CardAffiliation.ScienceCivilization: return "Science";
                    case CardAffiliation.Neutral: return "Neutral";
                    default: return affiliation.ToString();
                }
            }

            switch (affiliation)
            {
                case CardAffiliation.Murim: return "무림";
                case CardAffiliation.Fantasy: return "판타지";
                case CardAffiliation.ScienceCivilization: return "과학문명";
                case CardAffiliation.Neutral: return "중립";
                default: return affiliation.ToString();
            }
        }

        public static string GetLocalizedRarity(CardRarity rarity)
        {
            return GetLocalizedRarity(rarity, CurrentLanguage);
        }

        public static string GetLocalizedRarity(CardRarity rarity, GameLanguage language)
        {
            if (language == GameLanguage.English)
            {
                switch (rarity)
                {
                    case CardRarity.Common: return "Common";
                    case CardRarity.Uncommon: return "Uncommon";
                    case CardRarity.Rare: return "Rare";
                    case CardRarity.Unique: return "Unique";
                    case CardRarity.Legendary: return "Legendary";
                    default: return rarity.ToString();
                }
            }

            switch (rarity)
            {
                case CardRarity.Common: return "커먼";
                case CardRarity.Uncommon: return "언커먼";
                case CardRarity.Rare: return "레어";
                case CardRarity.Unique: return "유니크";
                case CardRarity.Legendary: return "전설";
                default: return rarity.ToString();
            }
        }

        public static string GetLocalizedRace(UnitRace race)
        {
            return GetLocalizedRace(race, CurrentLanguage);
        }

        public static string GetLocalizedRace(UnitRace race, GameLanguage language)
        {
            if (language == GameLanguage.English)
            {
                switch (race)
                {
                    case UnitRace.Robot: return "Machine";
                    case UnitRace.Goblin: return "Goblin";
                    case UnitRace.Human: return "Human";
                    case UnitRace.Dragon: return "Dragon";
                    case UnitRace.Vampire: return "Vampire";
                    case UnitRace.Undead: return "Undead";
                    case UnitRace.Orc: return "Orc";
                    case UnitRace.Beast: return "Beast";
                    case UnitRace.Elf: return "Elf";
                    case UnitRace.Elemental: return "Elemental";
                    default: return race.ToString();
                }
            }

            switch (race)
            {
                case UnitRace.Robot: return "기계";
                case UnitRace.Goblin: return "고블린";
                case UnitRace.Human: return "인간";
                case UnitRace.Dragon: return "드래곤";
                case UnitRace.Vampire: return "뱀파이어";
                case UnitRace.Undead: return "언데드";
                case UnitRace.Orc: return "오크";
                case UnitRace.Beast: return "야수";
                case UnitRace.Elf: return "엘프";
                case UnitRace.Elemental: return "정령";
                default: return race.ToString();
            }
        }

        public static bool TryGetCardFaceText(string cardId, out LocalizedCardFaceText text)
        {
            return TryGetCardFaceText(cardId, CurrentLanguage, out text);
        }

        public static bool TryGetCardFaceText(string cardId, GameLanguage language, out LocalizedCardFaceText text)
        {
            text = default;
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            EnsureCatalogsLoaded();
            var trimmed = cardId.Trim();

            LanguageCardEntryDto entry = null;
            if (!TryGetLanguageEntry(language, trimmed, out entry) || entry == null)
            {
                // Graceful fallback to Korean canonical text if another language entry is missing.
                if (language == GameLanguage.Korean || !TryGetLanguageEntry(GameLanguage.Korean, trimmed, out entry) || entry == null)
                {
                    return false;
                }
            }

            var canonicalId = GetCanonicalCardId(entry.id ?? trimmed);
            var effectBoxKind = ResolveEffectBoxKind(canonicalId);
            text = new LocalizedCardFaceText(canonicalId, entry.name, entry.race, entry.effect, effectBoxKind);
            return true;
        }

        public static CardEffectBoxKind ResolveEffectBoxKind(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return CardEffectBoxKind.UnitOrBuilding;
            }

            var trimmed = cardId.Trim();
            EnsureCatalogsLoaded();
            if (TryGetLanguageEntry(CurrentLanguage, trimmed, out var curEntry) &&
                curEntry != null &&
                TryParseEffectBoxOverride(curEntry.effectBox, out var curOverridden))
            {
                return curOverridden;
            }

            if (TryGetLanguageEntry(GameLanguage.Korean, trimmed, out var koEntry) &&
                koEntry != null &&
                TryParseEffectBoxOverride(koEntry.effectBox, out var koOverridden))
            {
                return koOverridden;
            }

            EnsureCardDatabaseLoaded();
            if (EffectBoxKindById.TryGetValue(trimmed, out var resolved))
            {
                return resolved;
            }

            return CardEffectBoxKind.UnitOrBuilding;
        }

        public static bool TryGetBlankCardArtwork(string cardId, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            EnsureCatalogsLoaded();
            var trimmed = cardId.Trim();
            if (!RegisteredCardIds.Contains(trimmed))
            {
                return false;
            }

            // Always resolve exact canonical CardId casing for case-sensitive Android Resources.Load.
            var canonicalId = GetCanonicalCardId(trimmed);
            if (BlankArtworkCache.TryGetValue(canonicalId, out var cached))
            {
                if (cached != null)
                {
                    sprite = cached;
                    return true;
                }

                BlankArtworkCache.Remove(canonicalId);
            }

            var loaded = Resources.Load<Sprite>(BlankArtworkResourceFolder + canonicalId);
            if (loaded == null)
            {
                return false;
            }

            BlankArtworkCache[canonicalId] = loaded;
            sprite = loaded;
            return true;
        }

        public static void ResetForTests(GameLanguage language = GameLanguage.Korean)
        {
            _suppressPersistenceForTests = true;
            _initialized = true;
            var changed = _currentLanguage != language;
            _currentLanguage = language;
            _catalogsLoaded = false;
            _uiCatalogsLoaded = false;
            _cardDatabaseLoaded = false;
            EntriesByLanguage.Clear();
            UiStringsByLanguage.Clear();
            ReverseUiCatalogs.Clear();
            RegisteredUiKeys.Clear();
            RegisteredUiKeyList.Clear();
            RegisteredCardIds.Clear();
            RegisteredCardIdList.Clear();
            EffectBoxKindById.Clear();
            CanonicalCardIdById.Clear();
            BlankArtworkCache.Clear();
            if (changed)
            {
                LanguageChanged?.Invoke(_currentLanguage);
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            ReloadFromPrefs();
        }

        private static void EnsureCatalogsLoaded()
        {
            if (_catalogsLoaded)
            {
                return;
            }

            _catalogsLoaded = true;
            EntriesByLanguage.Clear();
            RegisteredCardIds.Clear();
            RegisteredCardIdList.Clear();

            LoadLanguageCatalog(GameLanguage.Korean);
            LoadLanguageCatalog(GameLanguage.English);
        }

        private static void EnsureUiCatalogsLoaded()
        {
            if (_uiCatalogsLoaded)
            {
                return;
            }

            _uiCatalogsLoaded = true;
            UiStringsByLanguage.Clear();
            ReverseUiCatalogs.Clear();
            RegisteredUiKeys.Clear();
            RegisteredUiKeyList.Clear();

            LoadUiLanguageCatalog(GameLanguage.Korean);
            LoadUiLanguageCatalog(GameLanguage.English);
        }

        private static void LoadUiLanguageCatalog(GameLanguage language)
        {
            var table = new Dictionary<string, string>(StringComparer.Ordinal);
            UiStringsByLanguage[language] = table;

            var path = UiLocalizationResourcePrefix + GetLanguageCode(language);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return;
            }

            var catalog = JsonUtility.FromJson<UiStringCatalogDto>(asset.text);
            if (catalog == null || catalog.entries == null)
            {
                return;
            }

            for (var i = 0; i < catalog.entries.Length; i++)
            {
                var entry = catalog.entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                {
                    continue;
                }

                var key = entry.key.Trim();
                table[key] = entry.value ?? string.Empty;
                if (RegisteredUiKeys.Add(key))
                {
                    RegisteredUiKeyList.Add(key);
                }
            }
        }

        private static void LoadLanguageCatalog(GameLanguage language)
        {
            var table = new Dictionary<string, LanguageCardEntryDto>(StringComparer.OrdinalIgnoreCase);
            EntriesByLanguage[language] = table;

            var path = LocalizationResourcePrefix + GetLanguageCode(language);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return;
            }

            var catalog = JsonUtility.FromJson<LanguageCardCatalogDto>(asset.text);
            if (catalog == null || catalog.cards == null)
            {
                return;
            }

            for (var i = 0; i < catalog.cards.Length; i++)
            {
                var entry = catalog.cards[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.id))
                {
                    continue;
                }

                var id = entry.id.Trim();
                table[id] = entry;
                if (RegisteredCardIds.Add(id))
                {
                    RegisteredCardIdList.Add(id);
                }
            }
        }

        private static bool TryGetLanguageEntry(GameLanguage language, string cardId, out LanguageCardEntryDto entry)
        {
            entry = null;
            return EntriesByLanguage.TryGetValue(language, out var table) &&
                   table != null &&
                   table.TryGetValue(cardId, out entry);
        }

        private static bool TryParseEffectBoxOverride(string raw, out CardEffectBoxKind kind)
        {
            kind = CardEffectBoxKind.UnitOrBuilding;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            switch (raw.Trim().ToLowerInvariant())
            {
                case "unit_building":
                case "unitorbuilding":
                    kind = CardEffectBoxKind.UnitOrBuilding;
                    return true;
                case "spell_stat":
                case "spellwithstat":
                    kind = CardEffectBoxKind.SpellWithStat;
                    return true;
                case "spell_plain":
                case "spellwithoutstat":
                    kind = CardEffectBoxKind.SpellWithoutStat;
                    return true;
                default:
                    return false;
            }
        }

        private static void EnsureCardDatabaseLoaded()
        {
            if (_cardDatabaseLoaded)
            {
                return;
            }

            _cardDatabaseLoaded = true;
            EffectBoxKindById.Clear();
            CanonicalCardIdById.Clear();

            var asset = Resources.Load<TextAsset>(CardDatabaseResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return;
            }

            var database = JsonCardDefinitionDatabase.FromJson(asset.text);
            var definitions = database.ToDefinitions();
            for (var i = 0; i < definitions.Count; i++)
            {
                var def = definitions[i];
                if (def == null || string.IsNullOrWhiteSpace(def.CardId))
                {
                    continue;
                }

                var canonical = def.CardId.Trim();
                CanonicalCardIdById[canonical] = canonical;

                CardEffectBoxKind kind;
                if (def is UnitCardDefinition || def is BuildingCardDefinition || def is WeaponSpellCardDefinition)
                {
                    kind = CardEffectBoxKind.UnitOrBuilding;
                }
                else if (CardStatDisplay.TryCreate(def, 0, out var stats) && !stats.HasHp)
                {
                    kind = CardEffectBoxKind.SpellWithStat;
                }
                else
                {
                    kind = CardEffectBoxKind.SpellWithoutStat;
                }

                EffectBoxKindById[canonical] = kind;
            }
        }
    }
}
