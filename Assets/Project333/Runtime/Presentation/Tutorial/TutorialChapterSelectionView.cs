using System;
using Project333.Runtime.Application.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    // CC-20261218-07 tutorial selection list (user decisions):
    // - The start scene's tutorial button opens it every time; the tutorial's own "튜토리얼 선택" opens the same list.
    // - One topic per line, top to bottom, titles only ("1. 게임 흐름과 덱 빌딩" ...). No "from the start" row:
    //   topic 1 begins with the introduction. A close button keeps the current screen.
    // Tutorial text stays Korean until the tutorial is localized (user deferral 2026-12-18).
    public static class TutorialChapterSelectionView
    {
        public const string ModalName = "TutorialSelectionModal";
        public const string PanelName = "ChapterList";
        public const string CloseButtonName = "CloseSelectionButton";
        public const string Title = "튜토리얼 선택";
        public static string ChapterButtonName(int chapter) => "Chapter" + chapter;
        public static string ChapterLabel(int chapter) => chapter + ". " + TutorialSession.ChapterTitles[chapter - 1];

        public static GameObject Show(RectTransform parent, Action<int> chapterSelected, Action closed)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            var shadeRect = Rect(parent, ModalName, Vector2.zero, Vector2.one);
            // The tutorial overlay already sorts above the start screen HUD.
            var owner = parent.GetComponentInParent<Canvas>();
            if (owner == null || owner.sortingOrder < NoticeTheme.StartPopupOrder)
                NoticeTheme.RaisePopup(shadeRect);
            var shade = shadeRect.gameObject.AddComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, .76f);
            var count = TutorialSession.ChapterCount;
            // Taller than wide: the list grows downward, one chapter per row.
            var panel = Rect(shadeRect, PanelName, new Vector2(.21f, .10f), new Vector2(.79f, .90f));
            NoticeTheme.Panel(panel.gameObject.AddComponent<Image>(), false);
            var title = Label(panel, "Title", Title, 40, new Color(.95f, .79f, .40f, 1f));
            Place(title.rectTransform, new Vector2(.05f, .86f), new Vector2(.95f, .97f));
            const float top = .83f, gap = .022f;
            var rowHeight = (top - .165f - gap * (count - 1)) / count;
            for (var i = 0; i < count; i++)
            {
                var chapter = i + 1;
                var button = MakeButton(panel, ChapterButtonName(chapter), ChapterLabel(chapter), () => chapterSelected?.Invoke(chapter));
                var rowTop = top - i * (rowHeight + gap);
                Place((RectTransform)button.transform, new Vector2(.08f, rowTop - rowHeight), new Vector2(.92f, rowTop));
                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 30; label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(28f, 2f);
            }
            var close = MakeButton(panel, CloseButtonName, "닫기", () => closed?.Invoke());
            Place((RectTransform)close.transform, new Vector2(.34f, .04f), new Vector2(.66f, .13f));
            return shadeRect.gameObject;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, min, max);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Text Label(Transform parent, string name, string content, int size, Color color)
        {
            var label = Rect(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            NoticeTheme.Text(label, size);
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = content; label.color = color; label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false; label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = size;
            return label;
        }

        private static Button MakeButton(Transform parent, string name, string text, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, name, Vector2.zero, Vector2.one);
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            var label = Label(rect, "Label", text, 29, Color.white);
            label.rectTransform.offsetMin = new Vector2(8f, 2f); label.rectTransform.offsetMax = new Vector2(-8f, -2f);
            NoticeTheme.Button(button);
            button.onClick.AddListener(action);
            return button;
        }
    }
}
