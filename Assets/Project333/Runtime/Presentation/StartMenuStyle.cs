using Project333.Runtime.Presentation.PackOpening;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Decorations use the same nine-slices as the main icon buttons. They never own input.
    internal static class StartMenuStyle
    {
        public static readonly Color Gold = new Color32(255, 214, 129, 255);
        public static readonly Color Surface = new Color32(23, 32, 51, 223);
        public static readonly Color Badge = new Color32(205, 58, 43, 255);

        public static void Frame(Image plate)
        {
            if (plate == null) return;
            if (plate.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            CardPackRoundedUiSprites.ApplyRoundedFill(plate, Surface);
            CardPackRoundedUiSprites.EnsureRoundedBorder(plate.rectTransform, "StartRim",
                new Color(0.84f, 0.70f, 0.38f, 0.82f)).transform.SetAsFirstSibling();
        }

        public static void PressTint(Button button)
        {
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1f, .96f, .87f);
            colors.pressedColor = new Color(.6f, .72f, .9f);
            button.colors = colors;
        }

        public static Image Decoration(Transform parent, string name, Vector2 anchor,
            Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            var existing = parent.Find(name);
            var image = existing != null ? existing.GetComponent<Image>() :
                new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            if (existing == null) rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            image.color = color;
            return image;
        }
    }
}
