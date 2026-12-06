using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    // Bug 2026-11-30: lists the player scrolls through kept losing the reading position.
    public sealed class ScrollReadingPositionTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void CombatLog_TrimmedOldLinesKeepTheLineBeingReadInPlace()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var textGo = new GameObject("Log", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TMP_Text>();
            text.font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Regular SDF.asset");
            text.fontSize = 30;
            text.rectTransform.sizeDelta = new Vector2(900, 300);
            var viewGo = new GameObject("View");
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            try
            {
                view.SetLog(Lines(0, 33));
                var scroll = text.GetComponentInParent<ScrollRect>(true);
                Assert.That(scroll, Is.Not.Null);
                // Run the queued "follow the newest line" layout synchronously (no coroutines in EditMode).
                var follow = (IEnumerator)typeof(CombatLogTextView).GetMethod("ScrollToBottomAfterLayout", Hidden).Invoke(view, null);
                while (follow.MoveNext()) { }
                var content = scroll.content;
                var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                Assert.That(content.rect.height, Is.GreaterThan(viewport.rect.height * 2f));

                // The player scrolls up to read older entries.
                var readingOffset = (content.rect.height - viewport.rect.height) * 0.5f;
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, readingOffset);
                var heightBefore = content.rect.height;

                // Two new entries arrive; the 33-entry cap drops the two oldest.
                var removed = view.MeasureTrimmedLeadingHeight(Lines(0, 33), Lines(2, 33));
                Assert.That(removed, Is.GreaterThan(0f));
                view.SetLog(Lines(2, 33));

                Assert.That(content.anchoredPosition.y, Is.EqualTo(readingOffset - removed).Within(0.5f),
                    "The text being read stays where it was instead of sliding away.");
                Assert.That(content.rect.height, Is.EqualTo(heightBefore).Within(1f), "Same line count, same height.");

                // An entry that only appends grows the content without moving the reading position.
                var offsetBeforeAppend = content.anchoredPosition.y;
                view.SetLog(Lines(2, 34));
                Assert.That(content.anchoredPosition.y, Is.EqualTo(offsetBeforeAppend).Within(0.5f));
                Assert.That(content.rect.height, Is.GreaterThan(heightBefore), "New lines must be reachable.");
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
            }
        }

        private static string Lines(int first, int count) =>
            string.Join("\n", Enumerable.Range(first, count).Select(i => $"전투 기록 {i}번째 줄"));
    }
}
