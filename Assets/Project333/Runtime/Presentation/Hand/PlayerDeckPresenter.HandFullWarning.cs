using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Hand
{
    public partial class PlayerDeckPresenter
    {
        public const string HandFullWarningIconName = "HandFullWarningIcon";
        public const string HandFullWarningTooltipName = "HandFullWarningTooltip";
        public const float HandFullHoldDelaySeconds = 0.35f;

        private const float WarningIconSize = 34f;
        private const float WarningTooltipWidth = 316f;
        private const float WarningTooltipHeight = 82f;

        private static readonly Color32 WarningFrameOutline = new Color32(18, 6, 4, 255);
        private static readonly Color32 WarningFrameRimMain = new Color32(236, 134, 48, 255);
        private static readonly Color32 WarningFrameRimHighlight = new Color32(255, 210, 108, 255);
        private static readonly Color32 WarningFrameRimShadow = new Color32(150, 56, 24, 255);
        private static readonly Color32 WarningFrameInnerTrench = new Color32(44, 16, 10, 245);
        private static readonly Color32 WarningFrameFillTop = new Color32(34, 18, 16, 242);
        private static readonly Color32 WarningFrameFillBottom = new Color32(18, 10, 12, 246);
        private static readonly Color WarningTitleColor = new Color(1f, 0.78f, 0.34f, 1f);
        private static readonly Color WarningBodyColor = new Color(0.97f, 0.94f, 0.89f, 1f);

        private static Sprite s_handFullWarningIconSprite;
        private static Sprite s_handFullWarningFrameSprite;

        private bool _isHandFullWarningActive;
        private Image _handFullWarningIcon;
        private RectTransform _handFullWarningTooltip;
        private TMP_Text _handFullWarningTitleText;
        private TMP_Text _handFullWarningBodyText;
        private DeckHoldRelay _deckHoldRelay;

        private bool _isHoldingDeckForWarning;
        private float _deckHoldStartedAt;
        private bool _isHandFullWarningTooltipVisible;
        private bool _suppressNextDeckClick;

        public bool IsHandFullWarningActive => !PresentsOpponentDeck && _isHandFullWarningActive;
        public bool IsHandFullWarningIconVisible =>
            !PresentsOpponentDeck && _handFullWarningIcon != null && _handFullWarningIcon.gameObject.activeSelf;
        public bool IsHandFullWarningTooltipVisible =>
            !PresentsOpponentDeck &&
            _isHandFullWarningTooltipVisible &&
            _handFullWarningTooltip != null &&
            _handFullWarningTooltip.gameObject.activeSelf;
        public string HandFullWarningTooltipMessage =>
            _handFullWarningTitleText == null || _handFullWarningBodyText == null
                ? string.Empty
                : _handFullWarningTitleText.text + "\n" + _handFullWarningBodyText.text;
        public RectTransform HandFullWarningIconRect =>
            _handFullWarningIcon != null ? _handFullWarningIcon.rectTransform : null;

        public void SetHandFullWarning(bool isHandFull)
        {
            if (PresentsOpponentDeck)
            {
                return;
            }

            _isHandFullWarningActive = isHandFull;
            EnsureVisualHierarchy();
            if (_handFullWarningIcon != null)
            {
                _handFullWarningIcon.gameObject.SetActive(_isHandFullWarningActive);
                if (_isHandFullWarningActive)
                {
                    _handFullWarningIcon.transform.SetAsLastSibling();
                    _handFullWarningIcon.rectTransform.localScale = Vector3.one;
                }
            }

            if (!_isHandFullWarningActive)
            {
                CancelHandFullHold();
            }
            else
            {
                UpdateHandFullWarningTooltipText();
            }
        }

        private void Update()
        {
            if (PresentsOpponentDeck)
            {
                return;
            }

            if (_isHoldingDeckForWarning && _isHandFullWarningActive && !_isHandFullWarningTooltipVisible)
            {
                AdvanceDeckHold(Time.unscaledTime);
            }

            if (_isHandFullWarningActive && _handFullWarningIcon != null && _handFullWarningIcon.gameObject.activeSelf &&
                UnityEngine.Application.isPlaying)
            {
                var pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3.2f);
                _handFullWarningIcon.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) CancelHandFullHold();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) CancelHandFullHold();
        }

        private void EnsureHandFullWarningVisuals()
        {
            if (PresentsOpponentDeck || _deckRoot == null)
            {
                return;
            }

            if (_touchTarget != null)
            {
                _deckHoldRelay = _touchTarget.GetComponent<DeckHoldRelay>();
                if (_deckHoldRelay == null)
                {
                    _deckHoldRelay = _touchTarget.gameObject.AddComponent<DeckHoldRelay>();
                    _deckHoldRelay.hideFlags = HideFlags.DontSave;
                }
                _deckHoldRelay.Bind(this);
            }

            if (_handFullWarningIcon == null)
            {
                var existingIcon = _deckRoot.Find(HandFullWarningIconName);
                GameObject iconObj;
                if (existingIcon != null)
                {
                    iconObj = existingIcon.gameObject;
                }
                else
                {
                    iconObj = new GameObject(HandFullWarningIconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconObj.hideFlags = HideFlags.DontSave;
                    iconObj.layer = _deckRoot.gameObject.layer;
                    iconObj.transform.SetParent(_deckRoot, false);
                }

                _handFullWarningIcon = iconObj.GetComponent<Image>();
                _handFullWarningIcon.sprite = GetHandFullWarningIconSprite();
                _handFullWarningIcon.preserveAspect = true;
                _handFullWarningIcon.color = Color.white;
                _handFullWarningIcon.raycastTarget = false;

                var iconRect = _handFullWarningIcon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 1f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(WarningIconSize, WarningIconSize);
                iconRect.anchoredPosition = new Vector2(4f, -4f);
                iconRect.localScale = Vector3.one;
                iconRect.localRotation = Quaternion.identity;
            }

            _handFullWarningIcon.gameObject.SetActive(_isHandFullWarningActive);
            if (_isHandFullWarningActive)
            {
                _handFullWarningIcon.transform.SetAsLastSibling();
            }

            if (_handFullWarningTooltip == null)
            {
                var existingTip = _deckRoot.Find(HandFullWarningTooltipName);
                GameObject tipObj;
                if (existingTip != null)
                {
                    tipObj = existingTip.gameObject;
                }
                else
                {
                    tipObj = new GameObject(
                        HandFullWarningTooltipName,
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image));
                    tipObj.hideFlags = HideFlags.DontSave;
                    tipObj.layer = _deckRoot.gameObject.layer;
                    tipObj.transform.SetParent(_deckRoot, false);
                }

                _handFullWarningTooltip = (RectTransform)tipObj.transform;
                _handFullWarningTooltip.anchorMin = new Vector2(1f, 1f);
                _handFullWarningTooltip.anchorMax = new Vector2(1f, 1f);
                _handFullWarningTooltip.pivot = new Vector2(1f, 0f);
                _handFullWarningTooltip.sizeDelta = new Vector2(WarningTooltipWidth, WarningTooltipHeight);
                _handFullWarningTooltip.anchoredPosition = new Vector2(0f, 16f);
                _handFullWarningTooltip.localScale = Vector3.one;
                _handFullWarningTooltip.localRotation = Quaternion.identity;

                var frameImage = tipObj.GetComponent<Image>();
                frameImage.sprite = GetHandFullWarningFrameSprite();
                frameImage.type = Image.Type.Sliced;
                frameImage.pixelsPerUnitMultiplier = 0.5f;
                frameImage.color = Color.white;
                frameImage.raycastTarget = false;

                _handFullWarningTitleText = CreateWarningLabel(_handFullWarningTooltip, "Title", 19f, FontStyles.Bold, WarningTitleColor, 16f, 28f);
                _handFullWarningBodyText = CreateWarningLabel(_handFullWarningTooltip, "Body", 16f, FontStyles.Normal, WarningBodyColor, -14f, 34f);

                _handFullWarningTooltip.gameObject.SetActive(false);
            }

            UpdateHandFullWarningTooltipText();
        }

        private void UpdateHandFullWarningTooltipText()
        {
            if (_handFullWarningTitleText == null || _handFullWarningBodyText == null)
            {
                return;
            }

            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _handFullWarningTitleText.text = After333Localization.T("battle.deck_hand_full_title");
            _handFullWarningBodyText.text = After333Localization.T("battle.deck_hand_full_body");
        }

        private bool ConsumeSuppressedClickAfterHandFullHold()
        {
            if (!_suppressNextDeckClick)
            {
                return false;
            }

            _suppressNextDeckClick = false;
            return true;
        }

        internal void HandleDeckPointerDown(PointerEventData eventData)
        {
            if (PresentsOpponentDeck || !_isHandFullWarningActive)
            {
                return;
            }

            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _isHoldingDeckForWarning = true;
            _deckHoldStartedAt = Time.unscaledTime;
            _suppressNextDeckClick = false;
        }

        internal void HandleDeckPointerUp()
        {
            var wasShowingWarning = _isHandFullWarningTooltipVisible;
            CancelHandFullHold();
            if (wasShowingWarning)
            {
                _suppressNextDeckClick = true;
            }
        }

        internal void HandleDeckPointerExit()
        {
            CancelHandFullHold();
        }

        internal void AdvanceDeckHold(float currentUnscaledTime)
        {
            if (!_isHoldingDeckForWarning || !_isHandFullWarningActive || _isHandFullWarningTooltipVisible)
            {
                return;
            }

            if (currentUnscaledTime - _deckHoldStartedAt < HandFullHoldDelaySeconds)
            {
                return;
            }

            ShowHandFullWarningTooltip();
        }

        private void ShowHandFullWarningTooltip()
        {
            EnsureHandFullWarningVisuals();
            if (_handFullWarningTooltip == null)
            {
                return;
            }

            HideDeckCountTooltip();
            UpdateHandFullWarningTooltipText();
            _isHandFullWarningTooltipVisible = true;
            _suppressNextDeckClick = true;
            _handFullWarningTooltip.gameObject.SetActive(true);
            _handFullWarningTooltip.SetAsLastSibling();
        }

        private void CancelHandFullHold()
        {
            _isHoldingDeckForWarning = false;
            _isHandFullWarningTooltipVisible = false;
            if (_handFullWarningTooltip != null && _handFullWarningTooltip.gameObject.activeSelf)
            {
                _handFullWarningTooltip.gameObject.SetActive(false);
            }
        }

        private static TMP_Text CreateWarningLabel(
            RectTransform parent,
            string childName,
            float fontSize,
            FontStyles fontStyle,
            Color color,
            float offsetY,
            float height)
        {
            var existing = parent.Find(childName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.hideFlags = HideFlags.DontSave;
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(14f, 0f);
            rt.offsetMax = new Vector2(-14f, 0f);
            rt.anchoredPosition = new Vector2(0f, offsetY);
            rt.sizeDelta = new Vector2(-28f, height);

            var tmp = go.GetComponent<TextMeshProUGUI>() ?? go.AddComponent<TextMeshProUGUI>();
            var font = CardFaceTmpResources.CardFontAsset;
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = fontSize;
            tmp.fontStyle = fontStyle;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(11f, fontSize - 5f);
            tmp.fontSizeMax = fontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite GetHandFullWarningIconSprite()
        {
            if (s_handFullWarningIconSprite != null) return s_handFullWarningIconSprite;
            var art = new[]
            {
                ".......#.......",
                "......#R#......",
                ".....#RHR#.....",
                ".....#RYR#.....",
                "....#RYHYR#....",
                "....#RYEYR#....",
                "...#RYYEYYR#...",
                "...#RYYEYYR#...",
                "..#RYYYEYYYR#..",
                "..#RYYYEYYYR#..",
                ".#RYYYYYYYYYR#.",
                ".#RYYYYEYYYYR#.",
                "#RYYYYYEYYYYYR#",
                "#RRRRRRRRRRRRR#",
                "###############",
            };
            const int w = 15, h = 15;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var outline = new Color32(26, 9, 6, 255);
            var rim = new Color32(232, 76, 44, 255);
            var yellow = new Color32(255, 190, 56, 255);
            var hi = new Color32(255, 243, 168, 255);
            var excl = new Color32(30, 11, 6, 255);
            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var ch = art[y][x];
                    var col = ch == '#' ? outline
                        : ch == 'R' ? rim
                        : ch == 'Y' ? yellow
                        : ch == 'H' ? hi
                        : ch == 'E' ? excl
                        : clear;
                    tex.SetPixel(x, h - 1 - y, col);
                }
            }
            tex.Apply(false, true);
            s_handFullWarningIconSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            s_handFullWarningIconSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_handFullWarningIconSprite;
        }

        private static Sprite GetHandFullWarningFrameSprite()
        {
            if (s_handFullWarningFrameSprite != null) return s_handFullWarningFrameSprite;
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;
                    Color32 c;
                    if (corner <= 1) c = clear;
                    else if (dx == 0 || dy == 0 || corner == 2) c = WarningFrameOutline;
                    else if (dx == 1 || dy == 1 || corner == 3)
                        c = (y >= size - 3 || x <= 2) ? WarningFrameRimHighlight
                            : (y <= 2 || x >= size - 3) ? WarningFrameRimShadow
                            : WarningFrameRimMain;
                    else if (dx == 2 || dy == 2) c = WarningFrameRimMain;
                    else if (dx == 3 || dy == 3) c = WarningFrameInnerTrench;
                    else c = Color32.Lerp(WarningFrameFillBottom, WarningFrameFillTop, Mathf.InverseLerp(4f, size - 5f, y));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, true);
            s_handFullWarningFrameSprite = Sprite.Create(
                tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            s_handFullWarningFrameSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_handFullWarningFrameSprite;
        }

        private sealed class DeckHoldRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            private PlayerDeckPresenter _owner;

            public void Bind(PlayerDeckPresenter owner) => _owner = owner;
            public void OnPointerDown(PointerEventData eventData) => _owner?.HandleDeckPointerDown(eventData);
            public void OnPointerUp(PointerEventData eventData) => _owner?.HandleDeckPointerUp();
            public void OnPointerExit(PointerEventData eventData) => _owner?.HandleDeckPointerExit();
        }
    }
}
