using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Settings
{
    /// <summary>
    /// Shared Gothic Grimoire wood & illuminated parchment pixel-art theme
    /// used exclusively by GlobalSettingsMenuController's four modal screens
    /// (Main Menu, Settings [General/Combat Log], Account Management, Confirmation).
    /// </summary>
    public static class SettingsGrimoireTheme
    {
        public enum ButtonStyle
        {
            Emerald,
            Parchment,
            Crimson,
            Close
        }

        private const string ResourcePrefix = "Project333/UI/Settings/";

        public static readonly Color InkDark = new Color(0.18f, 0.105f, 0.06f, 1f);
        public static readonly Color InkMuted = new Color(0.36f, 0.24f, 0.145f, 1f);
        public static readonly Color InkTabInactive = new Color(0.25f, 0.16f, 0.095f, 1f);
        public static readonly Color IvoryText = new Color(0.99f, 0.965f, 0.895f, 1f);
        public static readonly Color BackdropColor = new Color(0.015f, 0.012f, 0.010f, 0.74f);

        private static readonly Color DarkTextShadow = new Color(0.08f, 0.04f, 0.02f, 0.85f);
        private static readonly Color ParchmentHeaderEmboss = new Color(0.98f, 0.93f, 0.80f, 0.70f);
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        public static Sprite WoodFrame => LoadSprite("SettingsWoodFrame");
        public static Sprite ParchmentPage => LoadSprite("SettingsParchmentPage");
        public static Sprite HeaderPlaque => LoadSprite("SettingsHeaderPlaque");
        public static Sprite HeaderCrest => LoadSprite("SettingsHeaderCrest");
        public static Sprite TabActive => LoadSprite("SettingsTabActive");
        public static Sprite TabInactive => LoadSprite("SettingsTabInactive");
        public static Sprite ParchmentDivider => LoadSprite("SettingsParchmentDivider");
        public static Sprite ButtonEmerald => LoadSprite("SettingsButtonEmerald");
        public static Sprite ButtonParchment => LoadSprite("SettingsButtonParchment");
        public static Sprite ButtonCrimson => LoadSprite("SettingsButtonCrimson");
        public static Sprite CloseButtonSprite => LoadSprite("SettingsCloseButton");
        public static Sprite SliderTrack => LoadSprite("SettingsSliderTrack");
        public static Sprite SliderFill => LoadSprite("SettingsSliderFill");
        public static Sprite SliderHandle => LoadSprite("SettingsSliderHandle");
        public static Sprite RecordInset => LoadSprite("SettingsRecordInset");

        public static Sprite LoadIcon(string iconName)
        {
            return string.IsNullOrEmpty(iconName) ? null : LoadSprite(iconName);
        }

        private static Sprite LoadSprite(string name)
        {
            if (SpriteCache.TryGetValue(name, out var cached) && cached != null)
            {
                return cached;
            }

            var loaded = Resources.Load<Sprite>(ResourcePrefix + name);
            if (loaded != null)
            {
                SpriteCache[name] = loaded;
            }

            return loaded;
        }

        public static void StyleBackdrop(Image backdrop)
        {
            if (backdrop == null)
            {
                return;
            }

            backdrop.color = BackdropColor;
            backdrop.raycastTarget = true;
        }

        public static void StyleWoodPanel(RectTransform panel)
        {
            if (panel == null)
            {
                return;
            }

            var image = panel.GetComponent<Image>();
            if (image == null)
            {
                image = panel.gameObject.AddComponent<Image>();
            }

            image.overrideSprite = null;
            image.sprite = WoodFrame;
            image.type = WoodFrame != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            image.preserveAspect = false;
            image.color = WoodFrame != null ? Color.white : new Color(0.28f, 0.17f, 0.10f, 0.99f);
            image.raycastTarget = true;
            DisableOutline(image);
        }

        public static Image EnsureParchmentPage(
            RectTransform panel,
            float left,
            float bottom,
            float right,
            float top)
        {
            var image = EnsureDecorativeImage(panel, "ParchmentPage", ParchmentPage, Image.Type.Sliced, false);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            image.color = ParchmentPage != null ? Color.white : new Color(0.93f, 0.87f, 0.72f, 1f);
            rect.SetAsFirstSibling();
            return image;
        }

        public static void EnsureGothicHeader(
            RectTransform panel,
            Text titleText,
            float plaqueWidth,
            float plaqueHeight,
            float plaqueTopOffset,
            int fontSize)
        {
            if (panel == null)
            {
                return;
            }

            var plaque = EnsureDecorativeImage(panel, "HeaderPlaque", HeaderPlaque, Image.Type.Sliced, false);
            PlaceTopCentered(plaque.rectTransform, 0f, plaqueTopOffset, plaqueWidth, plaqueHeight);
            plaque.color = HeaderPlaque != null ? Color.white : new Color(0.92f, 0.85f, 0.70f, 1f);

            var crest = EnsureDecorativeImage(panel, "HeaderCrest", HeaderCrest, Image.Type.Simple, true);
            PlaceTopCentered(crest.rectTransform, 0f, plaqueTopOffset - 16f, 72f, 28f);
            crest.color = Color.white;
            crest.gameObject.SetActive(HeaderCrest != null);

            if (titleText != null)
            {
                StyleText(titleText, fontSize, InkDark, TextAnchor.MiddleCenter, FontStyle.Normal, ParchmentHeaderEmboss, new Vector2(0f, -1f));
                PlaceTopCentered(titleText.rectTransform, 0f, plaqueTopOffset + 4f, Mathf.Max(180f, plaqueWidth - 108f), plaqueHeight - 8f);
                titleText.resizeTextForBestFit = true;
                titleText.resizeTextMinSize = 20;
                titleText.resizeTextMaxSize = fontSize;
                titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                titleText.verticalOverflow = VerticalWrapMode.Truncate;
                // Keep Plaque -> Crest -> TitleText above the wood frame and parchment top edge.
                plaque.transform.SetAsLastSibling();
                crest.transform.SetAsLastSibling();
                titleText.transform.SetAsLastSibling();
            }
        }

        public static Image EnsureSectionDivider(RectTransform panel, float y, float width)
        {
            var divider = EnsureDecorativeImage(panel, "SectionDivider", ParchmentDivider, Image.Type.Simple, false);
            PlaceTopCentered(divider.rectTransform, 0f, y, width, 24f);
            divider.color = Color.white;
            return divider;
        }

        public static Image EnsureRowIcon(RectTransform panel, string objectName, string iconName, float x, float y, float size = 34f)
        {
            var sprite = LoadIcon(iconName);
            var icon = EnsureDecorativeImage(panel, objectName, sprite, Image.Type.Simple, true);
            PlaceTopCentered(icon.rectTransform, x, y, size, size);
            icon.color = Color.white;
            icon.gameObject.SetActive(sprite != null);
            return icon;
        }

        public static Image EnsureRecordInset(RectTransform recordRoot)
        {
            var inset = EnsureDecorativeImage(recordRoot, "RecordInset", RecordInset, Image.Type.Sliced, false);
            var rect = inset.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            inset.color = RecordInset != null ? Color.white : new Color(0.24f, 0.15f, 0.09f, 1f);
            rect.SetAsFirstSibling();
            return inset;
        }

        public static void StyleButton(Button button, ButtonStyle style, int fontSize = 26)
        {
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                Sprite sprite;
                bool sliced = true;
                switch (style)
                {
                    case ButtonStyle.Emerald:
                        sprite = ButtonEmerald;
                        break;
                    case ButtonStyle.Crimson:
                        sprite = ButtonCrimson;
                        break;
                    case ButtonStyle.Close:
                        sprite = CloseButtonSprite;
                        sliced = false;
                        break;
                    default:
                        sprite = ButtonParchment;
                        break;
                }

                image.overrideSprite = null;
                image.sprite = sprite;
                image.type = (sliced && sprite != null) ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f;
                image.preserveAspect = false;
                image.color = Color.white;
                image.raycastTarget = true;
                DisableOutline(image);
            }

            ApplyTactileColorBlock(button);

            var isLightText = style != ButtonStyle.Parchment;
            var textColor = isLightText ? IvoryText : InkDark;
            var shadowColor = isLightText ? DarkTextShadow : (Color?)null;
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                StyleText(label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Normal, shadowColor, new Vector2(0f, -2f));
            }
        }

        public static void StyleTabButton(Button button, bool selected, int fontSize = 25)
        {
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                var sprite = selected ? TabActive : TabInactive;
                image.overrideSprite = null;
                image.sprite = sprite;
                image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f;
                image.preserveAspect = false;
                image.color = Color.white;
                image.raycastTarget = true;
                DisableOutline(image);
            }

            ApplyTactileColorBlock(button);

            var textColor = selected ? InkDark : InkTabInactive;
            var shadowColor = selected ? ParchmentHeaderEmboss : (Color?)null;
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                StyleText(label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Normal, shadowColor, new Vector2(0f, -1f));
                var rect = label.rectTransform;
                rect.offsetMin = new Vector2(12f, selected ? 2f : 6f);
                rect.offsetMax = new Vector2(-12f, selected ? -10f : -4f);
            }
        }

        public static void StyleSlider(Slider slider)
        {
            if (slider == null)
            {
                return;
            }

            var sliderRect = (RectTransform)slider.transform;

            var bgTransform = sliderRect.Find("Background");
            if (bgTransform != null && bgTransform.TryGetComponent<Image>(out var bgImage))
            {
                bgImage.overrideSprite = null;
                bgImage.sprite = SliderTrack;
                bgImage.type = SliderTrack != null ? Image.Type.Sliced : Image.Type.Simple;
                bgImage.pixelsPerUnitMultiplier = 1f;
                bgImage.color = Color.white;
                bgImage.raycastTarget = true;
                DisableOutline(bgImage);
                var bgRect = bgImage.rectTransform;
                bgRect.anchorMin = new Vector2(0f, 0.26f);
                bgRect.anchorMax = new Vector2(1f, 0.74f);
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;
            }

            var fillArea = sliderRect.Find("Fill Area") as RectTransform;
            if (fillArea != null)
            {
                fillArea.anchorMin = new Vector2(0f, 0.26f);
                fillArea.anchorMax = new Vector2(1f, 0.74f);
                fillArea.offsetMin = new Vector2(8f, 0f);
                fillArea.offsetMax = new Vector2(-8f, 0f);
            }

            if (slider.fillRect != null && slider.fillRect.TryGetComponent<Image>(out var fillImage))
            {
                fillImage.overrideSprite = null;
                fillImage.sprite = SliderFill;
                fillImage.type = SliderFill != null ? Image.Type.Sliced : Image.Type.Simple;
                fillImage.pixelsPerUnitMultiplier = 1f;
                fillImage.color = Color.white;
                fillImage.raycastTarget = false;
                DisableOutline(fillImage);
            }

            var handleArea = sliderRect.Find("Handle Slide Area") as RectTransform;
            if (handleArea != null)
            {
                handleArea.anchorMin = Vector2.zero;
                handleArea.anchorMax = Vector2.one;
                handleArea.offsetMin = new Vector2(14f, 0f);
                handleArea.offsetMax = new Vector2(-14f, 0f);
            }

            if (slider.handleRect != null && slider.handleRect.TryGetComponent<Image>(out var handleImage))
            {
                handleImage.overrideSprite = null;
                handleImage.sprite = SliderHandle;
                handleImage.type = Image.Type.Simple;
                handleImage.preserveAspect = false;
                handleImage.color = Color.white;
                handleImage.raycastTarget = true;
                DisableOutline(handleImage);
                // Plain vertical brushed-brass bar handle (26x44 on a 58px slider).
                slider.handleRect.sizeDelta = new Vector2(26f, -14f);
                slider.handleRect.anchoredPosition = Vector2.zero;
            }

            slider.transition = Selectable.Transition.ColorTint;
            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.99f, 0.94f, 1f);
            colors.pressedColor = new Color(0.86f, 0.80f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.65f, 0.60f, 0.55f, 0.8f);
            slider.colors = colors;
        }

        public static void StyleText(
            Text text,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle fontStyle = FontStyle.Normal,
            Color? shadowColor = null,
            Vector2? shadowOffset = null)
        {
            if (text == null)
            {
                return;
            }

            if (NoticeTheme.Font != null)
            {
                text.font = NoticeTheme.Font;
            }

            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;

            var shadow = text.GetComponent<Shadow>();
            if (shadowColor.HasValue)
            {
                if (shadow == null)
                {
                    shadow = text.gameObject.AddComponent<Shadow>();
                }

                shadow.enabled = true;
                shadow.effectColor = shadowColor.Value;
                shadow.effectDistance = shadowOffset ?? new Vector2(0f, -2f);
                shadow.useGraphicAlpha = true;
            }
            else if (shadow != null)
            {
                shadow.enabled = false;
            }
        }

        private static void ApplyTactileColorBlock(Button button)
        {
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.985f, 0.94f, 1f);
            colors.pressedColor = new Color(0.82f, 0.77f, 0.71f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.62f, 0.58f, 0.54f, 0.78f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
        }

        private static void DisableOutline(Graphic graphic)
        {
            if (graphic == null)
            {
                return;
            }

            var outline = graphic.GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = false;
            }
        }

        private static Image EnsureDecorativeImage(
            RectTransform parent,
            string objectName,
            Sprite sprite,
            Image.Type imageType,
            bool preserveAspect)
        {
            Image image = null;
            if (parent.Find(objectName) is RectTransform existing)
            {
                image = existing.GetComponent<Image>();
            }

            if (image == null)
            {
                var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                image = go.GetComponent<Image>();
            }

            image.overrideSprite = null;
            image.sprite = sprite;
            image.type = sprite != null ? imageType : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            DisableOutline(image);
            return image;
        }

        private static void PlaceTopCentered(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
