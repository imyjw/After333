using System;
using System.Collections.Generic;
using System.Text;

namespace Project333.Runtime.Presentation.Tutorial
{
    /// <summary>
    /// Splits Korean intro tutorial dialogue into compact 1-2 line pages without truncating
    /// or altering a single character of the authored script.
    /// </summary>
    public static class IntroDialoguePaginator
    {
        public const int DefaultMaxCharsPerPage = 44;

        public static IReadOnlyList<string> Split(string dialogue, int maxCharsPerPage = DefaultMaxCharsPerPage)
        {
            if (string.IsNullOrWhiteSpace(dialogue))
            {
                return Array.Empty<string>();
            }

            var limit = maxCharsPerPage < 20 ? 20 : maxCharsPerPage;
            var sentences = ExtractSentences(dialogue);
            if (sentences.Count == 0)
            {
                return Array.Empty<string>();
            }

            var pages = new List<string>(sentences.Count);
            var current = new StringBuilder();

            for (var i = 0; i < sentences.Count; i++)
            {
                var sentence = sentences[i];
                if (string.IsNullOrWhiteSpace(sentence)) continue;

                // Split an individual overly long sentence at a natural comma pause if available,
                // keeping every original character intact.
                if (sentence.Length > limit + 14)
                {
                    if (current.Length > 0)
                    {
                        pages.Add(current.ToString());
                        current.Clear();
                    }

                    AppendSplitAtCommaIfBalanced(sentence, limit, pages);
                    continue;
                }

                if (current.Length == 0)
                {
                    current.Append(sentence);
                }
                else if (current.Length + 1 + sentence.Length <= limit)
                {
                    current.Append(' ').Append(sentence);
                }
                else
                {
                    pages.Add(current.ToString());
                    current.Clear();
                    current.Append(sentence);
                }
            }

            if (current.Length > 0)
            {
                pages.Add(current.ToString());
            }

            return pages;
        }

        private static List<string> ExtractSentences(string dialogue)
        {
            var result = new List<string>(4);
            var paragraphs = dialogue.Replace("\r\n", "\n").Split('\n');
            for (var p = 0; p < paragraphs.Length; p++)
            {
                var paragraph = paragraphs[p].Trim();
                if (paragraph.Length == 0) continue;

                var start = 0;
                for (var i = 0; i < paragraph.Length; i++)
                {
                    var ch = paragraph[i];
                    var isSentenceEnd = ch == '.' || ch == '!' || ch == '?';
                    if (!isSentenceEnd) continue;

                    var next = i + 1;
                    if (next < paragraph.Length && paragraph[next] == ' ')
                    {
                        var piece = paragraph.Substring(start, next - start).Trim();
                        if (piece.Length > 0) result.Add(piece);
                        start = next + 1;
                        while (start < paragraph.Length && paragraph[start] == ' ') start++;
                        i = start - 1;
                    }
                }

                if (start < paragraph.Length)
                {
                    var tail = paragraph.Substring(start).Trim();
                    if (tail.Length > 0) result.Add(tail);
                }
            }

            return result;
        }

        private static void AppendSplitAtCommaIfBalanced(string sentence, int limit, List<string> pages)
        {
            var midpoint = sentence.Length / 2;
            var bestComma = -1;
            var bestDist = int.MaxValue;

            for (var i = 10; i < sentence.Length - 10; i++)
            {
                if (sentence[i] != ',') continue;
                var dist = Math.Abs(i - midpoint);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestComma = i;
                }
            }

            if (bestComma > 0 && bestComma + 1 <= limit + 16 && sentence.Length - (bestComma + 1) <= limit + 16)
            {
                var left = sentence.Substring(0, bestComma + 1).Trim();
                var right = sentence.Substring(bestComma + 1).Trim();
                if (left.Length > 0 && right.Length > 0)
                {
                    pages.Add(left);
                    pages.Add(right);
                    return;
                }
            }

            pages.Add(sentence);
        }
    }
}
