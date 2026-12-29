using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Rich text for the owned-card effect box (user 2026-12-02): larger section headers, and colored, slightly larger
    /// keywords and damage numbers. Input is the plain model text; nothing here changes card rules.
    /// </summary>
    public static class OwnedCardEffectTextFormatter
    {
        public const int BodySize = 26;
        public const int HeaderSize = 32;
        public const int HighlightSize = 29;
        public const string HeaderColor = "#FFE9A8";
        public const string KeywordColor = "#8CF0FF";
        public const string DamageColor = "#FFB347";
        private static readonly string KeywordPrefix = "<size=" + HighlightSize + "><color=" + KeywordColor + ">";
        private const string KeywordSuffix = "</color></size>";

        // Battle keywords shown in tooltips/special effects (Korean + English); longest alternatives first.
        private static readonly Regex s_highlight = new Regex(
            @"(?<keyword>\d+연타|추가 공격 \d+|전력 ?소모|속공|비행|은신|치명타|관통|불굴|쉴더|흡혈|버서커|무적|소생|복제|출정|정화|유산|방전|빙결|스턴|낙진|침묵|트랩|무기|액티브|주문력" +
            @"|\b(?:Double Strike|Triple Strike|Quad Strike|Extra Attack \d+|Power Upkeep|Spell Power|Indomitable|Lifesteal|Berserker|Invincible|Replicate|Piercing|Shielder|Critical|Stealth|Drained|Fallout|Silenced|Silence|Produce|Flying|Revive|Deploy|Purify|Legacy|Frozen|Weapon|Active|Rush|Stun|Trap)\b)" +
            @"|(?<damage>(?<=(?:데미지|피해)\s?)\d+|\d+(?=(?:의\s?)?\s?(?:물리 |마법 |고정 )?(?:데미지|피해))|\d+(?=\s?(?:piercing )?(?:physical |magic |fixed )?damage\b))",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static string Format(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return string.Empty;
            var lines = plainText.Replace("\r\n", "\n").Split('\n');
            var builder = new StringBuilder(plainText.Length * 2);
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0) builder.Append('\n');
                var line = Escape(lines[i]);
                if (string.IsNullOrWhiteSpace(line) && i > 0 && i < lines.Length - 1)
                {
                    // Compact paragraph gap so short multi-section cards (e.g. Red Dragon + Flying) fit without scrolling.
                    builder.Append("<size=8> </size>");
                    continue;
                }
                if (IsHeader(lines[i]))
                {
                    // Headers stay bold; keywords and damage numbers keep color and size only (user 2026-12-02).
                    builder.Append("<size=").Append(HeaderSize).Append("><color=").Append(HeaderColor).Append("><b>")
                        .Append(line).Append("</b></color></size>");
                    continue;
                }

                builder.Append(s_highlight.Replace(line, match =>
                {
                    var keyword = match.Groups["keyword"].Success;
                    return "<size=" + HighlightSize + "><color=" + (keyword ? KeywordColor : DamageColor) + ">" + match.Value + "</color></size>";
                }));
            }

            return "<size=" + BodySize + ">" + builder + "</size>";
        }

        public static bool IsHeader(string line)
        {
            var trimmed = (line ?? string.Empty).Trim();
            return trimmed == "효과" || trimmed == "효과 (기본 수치)" || trimmed == "특수효과" ||
                   trimmed == "Effect" || trimmed == "Effect (Base)" || trimmed == "Special Effect";
        }

        /// <summary>Finds [start, end) character ranges of highlighted keywords inside formatted rich text.</summary>
        public static void FindHighlightedKeywordRanges(string formattedRichText, List<Vector2Int> results)
        {
            if (results == null) return;
            results.Clear();
            if (string.IsNullOrEmpty(formattedRichText)) return;

            var cursor = 0;
            while (cursor < formattedRichText.Length)
            {
                var startTag = formattedRichText.IndexOf(KeywordPrefix, cursor, System.StringComparison.Ordinal);
                if (startTag < 0) break;
                var contentStart = startTag + KeywordPrefix.Length;
                var endTag = formattedRichText.IndexOf(KeywordSuffix, contentStart, System.StringComparison.Ordinal);
                if (endTag < 0) break;
                if (endTag > contentStart) results.Add(new Vector2Int(contentStart, endTag));
                cursor = endTag + KeywordSuffix.Length;
            }
        }

        // Card prose never uses markup; neutralize a stray '<' so it cannot open a rich-text tag.
        private static string Escape(string text) => (text ?? string.Empty).Replace("<", "‹");
    }
}
