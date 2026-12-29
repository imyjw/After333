using System.Globalization;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Hand;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Displays bottom-left (ATK / spell effect magnitude) and bottom-right (HP / weapon durability) stat numbers
    /// directly over a card artwork Image at the exact badge coordinates shared with Battle, Draft, and Previews
    /// (<see cref="HandCardStatOverlayLayout"/> + <see cref="CardStatDisplay"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardFaceStatOverlay : MonoBehaviour
    {
        public const string LayerObjectName = "CardFaceStatLayer";
        public const string LeftStatObjectName = "LeftStatText";
        public const string RightStatObjectName = "RightStatText";

        private Image _artworkImage;
        private RectTransform _layerRoot;
        private Text _leftText;
        private Text _rightText;
        private Outline _leftOutline;
        private Outline _rightOutline;

        private bool _isActive;
        private bool _hasRightStat;
        private Rect _lastSyncedParentRect;
        private Vector2 _lastSyncedPivot;
        private Color _lastSyncedArtworkColor = Color.clear;

        public bool IsActive => _isActive;
        public Text LeftStatText => _leftText;
        public Text RightStatText => _rightText;

        public static void Apply(Image artworkImage, CardDefinition definition, int upgradeLevel, Font font = null)
        {
            if (artworkImage == null) return;

            var existing = artworkImage.GetComponent<OwnedCardFaceStatOverlay>();
            if (definition == null || artworkImage.sprite == null ||
                !CardStatDisplay.TryCreate(definition, upgradeLevel, out var stats))
            {
                if (existing != null) existing.Deactivate();
                return;
            }

            if (existing == null) existing = artworkImage.gameObject.AddComponent<OwnedCardFaceStatOverlay>();
            existing.Activate(artworkImage, stats, font);
        }

        public static void Clear(Image artworkImage)
        {
            if (artworkImage == null) return;
            var existing = artworkImage.GetComponent<OwnedCardFaceStatOverlay>();
            if (existing != null) existing.Deactivate();
        }

        private void Activate(Image artworkImage, CardStatDisplay stats, Font font)
        {
            _artworkImage = artworkImage;
            EnsureHierarchy(font);

            _isActive = true;
            _hasRightStat = stats.HasHp;

            if (_layerRoot != null)
            {
                _layerRoot.gameObject.SetActive(true);
                _layerRoot.SetAsLastSibling();
            }

            if (_leftText != null)
            {
                _leftText.text = stats.Attack.ToString(CultureInfo.InvariantCulture);
                _leftText.gameObject.SetActive(true);
            }

            if (_rightText != null)
            {
                _rightText.text = stats.HasHp ? stats.Hp.ToString(CultureInfo.InvariantCulture) : string.Empty;
                _rightText.gameObject.SetActive(stats.HasHp);
            }

            SyncLayoutAndColor(force: true);
        }

        private void Deactivate()
        {
            _isActive = false;
            _hasRightStat = false;
            if (_layerRoot != null) _layerRoot.gameObject.SetActive(false);
        }

        private void EnsureHierarchy(Font font)
        {
            if (_artworkImage == null) return;
            var resolvedFont = ResolveStatFont(font);

            if (_layerRoot == null)
            {
                var existingLayer = _artworkImage.transform.Find(LayerObjectName) as RectTransform;
                if (existingLayer != null)
                {
                    _layerRoot = existingLayer;
                }
                else
                {
                    var layerObj = new GameObject(LayerObjectName, typeof(RectTransform));
                    _layerRoot = (RectTransform)layerObj.transform;
                    _layerRoot.SetParent(_artworkImage.transform, false);
                }
            }

            _leftText = EnsureStatText(_layerRoot, LeftStatObjectName, HandCardStatOverlayLayout.DefaultAttackPosition,
                resolvedFont, out _leftOutline);
            _rightText = EnsureStatText(_layerRoot, RightStatObjectName, HandCardStatOverlayLayout.DefaultHpPosition,
                resolvedFont, out _rightOutline);
        }

        private static Text EnsureStatText(
            RectTransform parent,
            string objectName,
            Vector2 normalizedPosition,
            Font font,
            out Outline outline)
        {
            var rect = parent.Find(objectName) as RectTransform;
            if (rect == null)
            {
                var obj = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(Outline));
                rect = (RectTransform)obj.transform;
                rect.SetParent(parent, false);
            }

            rect.anchorMin = normalizedPosition;
            rect.anchorMax = normalizedPosition;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(100f, 60f);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
            if (font != null) text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;

            outline = rect.GetComponent<Outline>() ?? rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
            return text;
        }

        private static Font ResolveStatFont(Font preferred)
        {
            if (preferred != null) return preferred;
            return NoticeTheme.Font ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void OnEnable()
        {
            if (_isActive) SyncLayoutAndColor(force: true);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_isActive) SyncLayoutAndColor(force: false);
        }

        private void LateUpdate()
        {
            if (_isActive) SyncLayoutAndColor(force: false);
        }

        public void SyncLayoutAndColor(bool force)
        {
            if (!_isActive || _artworkImage == null || _layerRoot == null) return;

            var parentRt = _artworkImage.rectTransform;
            var parentRect = parentRt.rect;
            var parentPivot = parentRt.pivot;
            var artColor = _artworkImage.color;

            var rectChanged = force || parentRect != _lastSyncedParentRect || parentPivot != _lastSyncedPivot;
            var colorChanged = force || artColor != _lastSyncedArtworkColor;

            if (rectChanged)
            {
                _lastSyncedParentRect = parentRect;
                _lastSyncedPivot = parentPivot;

                float cardHeight;
                if (parentRect.width > 1f && parentRect.height > 1f)
                {
                    var rendered = HandCardStatOverlayLayout.CalculateRenderedSpriteRect(_artworkImage);
                    _layerRoot.anchorMin = parentPivot;
                    _layerRoot.anchorMax = parentPivot;
                    _layerRoot.pivot = new Vector2(0.5f, 0.5f);
                    _layerRoot.anchoredPosition = rendered.center;
                    _layerRoot.sizeDelta = rendered.size;
                    _layerRoot.localScale = Vector3.one;
                    _layerRoot.localRotation = Quaternion.identity;
                    cardHeight = rendered.height;
                }
                else
                {
                    _layerRoot.anchorMin = Vector2.zero;
                    _layerRoot.anchorMax = Vector2.one;
                    _layerRoot.pivot = new Vector2(0.5f, 0.5f);
                    _layerRoot.offsetMin = Vector2.zero;
                    _layerRoot.offsetMax = Vector2.zero;
                    _layerRoot.localScale = Vector3.one;
                    _layerRoot.localRotation = Quaternion.identity;
                    cardHeight = 320f;
                }

                var fontSize = HandCardStatOverlayLayout.CalculateScaledFontSize(36, cardHeight, 528f);
                var outlineDist = Mathf.Clamp(cardHeight / 220f, 1.25f, 2.2f);
                if (_leftText != null) _leftText.fontSize = fontSize;
                if (_rightText != null) _rightText.fontSize = fontSize;
                if (_leftOutline != null) _leftOutline.effectDistance = new Vector2(outlineDist, -outlineDist);
                if (_rightOutline != null) _rightOutline.effectDistance = new Vector2(outlineDist, -outlineDist);
            }

            if (colorChanged)
            {
                _lastSyncedArtworkColor = artColor;
                var tint = new Color(artColor.r, artColor.g, artColor.b, artColor.a);
                if (_leftText != null) _leftText.color = tint;
                if (_rightText != null) _rightText.color = tint;
            }

            if (_rightText != null && _rightText.gameObject.activeSelf != _hasRightStat)
                _rightText.gameObject.SetActive(_hasRightStat);
        }
    }
}
