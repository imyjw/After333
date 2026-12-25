using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Project333.Runtime.Presentation.Hand;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Localization
{
    [Flags]
    public enum CardFaceEffectDisplayFlags
    {
        None = 0,
        StrikethroughAll = 1 << 0,
        StrikethroughRevive = 1 << 1,
        GrantedFlying = 1 << 2,
        GrantedLifeSteal = 1 << 3,
        GrantedBerserker = 1 << 4,
        GrantedRevive = 1 << 5,
    }

    /// <summary>
    /// Attaches a localized TextMeshPro SDF text layer (Name, Race, Effect with inline resource icons
    /// and rich-text keyword emphasis) directly over a text-free blank card sprite for pilot cards,
    /// and restores fallback artwork cleanly whenever the UI slot is reused for a non-pilot card.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardLocalizedFaceOverlay : MonoBehaviour
    {
        private const string StrikethroughOpenTag = "<color=#B52020><s><color=#635B52>";
        private const string StrikethroughCloseTag = "</color></s></color>";
        private const string GrantedTraitOpenTag = "<color=#126B30><b>";
        private const string GrantedTraitCloseTag = "</b></color>";

        private static readonly Regex BoldReviveKeywordPattern = new Regex(
            @"<b>(?:소생|Revive)</b>",
            RegexOptions.Compiled);
        private static readonly Regex PlainReviveKeywordPattern = new Regex(
            @"소생|\bRevive\b",
            RegexOptions.Compiled);
        public const string LayerObjectName = "CardFaceTextLayer";
        public const string NameTextObjectName = "NameText";
        public const string RaceTextObjectName = "RaceText";
        public const string EffectTextObjectName = "EffectText";

        private readonly struct EffectBoxSpec
        {
            public EffectBoxSpec(
                Vector2 anchorMin,
                Vector2 anchorMax,
                bool hasLeftNotch,
                bool hasRightNotch,
                float notchTopUvY,
                float notchLeftUvX,
                float notchRightUvX,
                string notchMarginTag)
            {
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                HasLeftNotch = hasLeftNotch;
                HasRightNotch = hasRightNotch;
                NotchTopUvY = notchTopUvY;
                NotchLeftUvX = notchLeftUvX;
                NotchRightUvX = notchRightUvX;
                NotchMarginTag = notchMarginTag;
            }

            public Vector2 AnchorMin { get; }
            public Vector2 AnchorMax { get; }
            public bool HasLeftNotch { get; }
            public bool HasRightNotch { get; }
            public float NotchTopUvY { get; }
            public float NotchLeftUvX { get; }
            public float NotchRightUvX { get; }
            public string NotchMarginTag { get; }
            public bool HasAnyNotch => HasLeftNotch || HasRightNotch;
        }

        // Normalized coordinates measured on the 768x1024 blank card templates (bottom-left origin UV).
        private static readonly Vector2 NameAnchorMin = new Vector2(0.342f, 0.862f);
        private static readonly Vector2 NameAnchorMax = new Vector2(0.940f, 0.956f);
        private static readonly Vector2 RaceAnchorMin = new Vector2(0.415f, 0.373f);
        private static readonly Vector2 RaceAnchorMax = new Vector2(0.585f, 0.408f);

        // 1. Unit / Building: avoids bottom-left ATK fist & bottom-right HP heart below y=0.143.
        private static readonly EffectBoxSpec UnitOrBuildingEffectBox = new EffectBoxSpec(
            anchorMin: new Vector2(0.088f, 0.068f),
            anchorMax: new Vector2(0.912f, 0.348f),
            hasLeftNotch: true,
            hasRightNotch: true,
            notchTopUvY: 0.143f,
            notchLeftUvX: 0.188f,
            notchRightUvX: 0.804f,
            notchMarginTag: "<margin-left=12.5%><margin-right=13.5%>");

        // 2. Spell with stat badge: avoids bottom-left magic staff below y=0.143; right side stays wide open.
        private static readonly EffectBoxSpec SpellWithStatEffectBox = new EffectBoxSpec(
            anchorMin: new Vector2(0.088f, 0.068f),
            anchorMax: new Vector2(0.912f, 0.354f),
            hasLeftNotch: true,
            hasRightNotch: false,
            notchTopUvY: 0.143f,
            notchLeftUvX: 0.188f,
            notchRightUvX: 0.912f,
            notchMarginTag: "<margin-left=12.5%>");

        // 3. Spell without stat badge: full wide bottom parchment rectangle (no corner cutouts).
        private static readonly EffectBoxSpec SpellWithoutStatEffectBox = new EffectBoxSpec(
            anchorMin: new Vector2(0.088f, 0.068f),
            anchorMax: new Vector2(0.912f, 0.354f),
            hasLeftNotch: false,
            hasRightNotch: false,
            notchTopUvY: 0.068f,
            notchLeftUvX: 0.088f,
            notchRightUvX: 0.912f,
            notchMarginTag: string.Empty);

        private static readonly Color BaseInkColor = new Color(0.08f, 0.07f, 0.06f, 1f);

        private Image _artworkImage;
        private RectTransform _layerRoot;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _raceText;
        private TextMeshProUGUI _effectText;

        private string _activeCardId = string.Empty;
        private Sprite _fallbackSprite;
        private Sprite _blankSprite;
        private bool _isActivePilot;
        private GameLanguage _activatedLanguage = GameLanguage.Korean;
        private Rect _lastSyncedParentRect;
        private Vector2 _lastSyncedPivot;
        private Color _lastSyncedArtworkColor = Color.clear;
        private int _lastVisibleEffectLength;
        private string _baseFormattedEffect = string.Empty;
        private CardEffectBoxKind _activeEffectBoxKind = CardEffectBoxKind.UnitOrBuilding;
        private CardFaceEffectDisplayFlags _effectDisplayFlags = CardFaceEffectDisplayFlags.None;
        private bool _effectNotchDirty;

        public bool IsActivePilot => _isActivePilot;
        public string ActiveCardId => _activeCardId;
        public CardEffectBoxKind ActiveEffectBoxKind => _activeEffectBoxKind;
        public CardFaceEffectDisplayFlags EffectDisplayFlags => _effectDisplayFlags;
        public RectTransform LayerRoot => _layerRoot;
        public TMP_Text NameText => _nameText;
        public TMP_Text RaceText => _raceText;
        public TMP_Text EffectText => _effectText;
        internal int TextApplyCount { get; private set; }

        public static void Apply(Image artworkImage, string cardId, Sprite fallbackOriginalSprite)
        {
            Apply(artworkImage, cardId, fallbackOriginalSprite, CardFaceEffectDisplayFlags.None);
        }

        public static void Apply(
            Image artworkImage,
            string cardId,
            Sprite fallbackOriginalSprite,
            CardFaceEffectDisplayFlags effectDisplayFlags)
        {
            if (artworkImage == null)
            {
                return;
            }

            var trimmedCardId = string.IsNullOrWhiteSpace(cardId) ? string.Empty : cardId.Trim();
            var existing = artworkImage.GetComponent<CardLocalizedFaceOverlay>();
            if (existing != null &&
                trimmedCardId.Length > 0 &&
                existing.IsSameActiveCard(artworkImage, trimmedCardId, fallbackOriginalSprite, effectDisplayFlags))
            {
                if (existing._blankSprite != null && artworkImage.sprite != existing._blankSprite)
                {
                    artworkImage.sprite = existing._blankSprite;
                }

                existing.SyncLayoutAndColor(force: false);
                return;
            }

            Sprite blankSprite = null;
            LocalizedCardFaceText faceText = default;
            var hasPilot = trimmedCardId.Length > 0 &&
                           After333Localization.TryGetBlankCardArtwork(trimmedCardId, out blankSprite) &&
                           After333Localization.TryGetCardFaceText(trimmedCardId, out faceText);

            if (!hasPilot)
            {
                if (artworkImage.sprite != fallbackOriginalSprite)
                {
                    artworkImage.sprite = fallbackOriginalSprite;
                }

                if (existing != null && existing._isActivePilot)
                {
                    existing.Deactivate();
                }

                return;
            }

            if (existing == null)
            {
                existing = artworkImage.gameObject.AddComponent<CardLocalizedFaceOverlay>();
            }

            existing.Activate(artworkImage, trimmedCardId, blankSprite, fallbackOriginalSprite, faceText, effectDisplayFlags);
        }

        public static void SetEffectDisplayFlags(Image artworkImage, CardFaceEffectDisplayFlags effectDisplayFlags)
        {
            if (artworkImage == null)
            {
                return;
            }

            var existing = artworkImage.GetComponent<CardLocalizedFaceOverlay>();
            if (existing == null || !existing._isActivePilot || existing._effectDisplayFlags == effectDisplayFlags)
            {
                return;
            }

            existing._effectDisplayFlags = effectDisplayFlags;
            existing.RefreshTextFromCurrentLanguage();
            existing.SyncLayoutAndColor(force: true);
        }

        public static void Clear(Image artworkImage)
        {
            if (artworkImage == null)
            {
                return;
            }

            var existing = artworkImage.GetComponent<CardLocalizedFaceOverlay>();
            if (existing != null && existing._isActivePilot)
            {
                existing.Deactivate();
            }
        }

        private bool IsSameActiveCard(
            Image artworkImage,
            string trimmedCardId,
            Sprite fallbackSprite,
            CardFaceEffectDisplayFlags effectDisplayFlags)
        {
            if (!_isActivePilot ||
                _artworkImage != artworkImage ||
                _layerRoot == null ||
                !_layerRoot.gameObject.activeSelf ||
                _blankSprite == null ||
                _activatedLanguage != After333Localization.CurrentLanguage ||
                _effectDisplayFlags != effectDisplayFlags ||
                !string.Equals(_activeCardId, trimmedCardId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            _fallbackSprite = fallbackSprite;
            return true;
        }

        private void OnEnable()
        {
            if (_isActivePilot)
            {
                SubscribeLanguageChanged();
                RefreshTextFromCurrentLanguage();
                SyncLayoutAndColor(force: true);
            }
        }

        private void OnDisable()
        {
            UnsubscribeLanguageChanged();
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
        }

        private void SubscribeLanguageChanged()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
        }

        private void UnsubscribeLanguageChanged()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_isActivePilot)
            {
                SyncLayoutAndColor(force: true);
            }
        }

        private void LateUpdate()
        {
            if (!_isActivePilot || _artworkImage == null)
            {
                return;
            }

            if (_artworkImage.sprite != _blankSprite && _blankSprite != null)
            {
                _artworkImage.sprite = _blankSprite;
            }

            SyncLayoutAndColor(force: false);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (!_isActivePilot)
            {
                return;
            }

            RefreshTextFromCurrentLanguage();
            SyncLayoutAndColor(force: true);
        }

        private void Activate(
            Image artworkImage,
            string cardId,
            Sprite blankSprite,
            Sprite fallbackSprite,
            LocalizedCardFaceText faceText,
            CardFaceEffectDisplayFlags effectDisplayFlags)
        {
            _artworkImage = artworkImage;
            _activeCardId = cardId;
            _blankSprite = blankSprite;
            _fallbackSprite = fallbackSprite;
            _isActivePilot = true;
            _activatedLanguage = After333Localization.CurrentLanguage;
            _effectDisplayFlags = effectDisplayFlags;

            if (_artworkImage.sprite != _blankSprite)
            {
                _artworkImage.sprite = _blankSprite;
            }

            EnsureLayerHierarchy();
            if (_layerRoot != null)
            {
                if (!_layerRoot.gameObject.activeSelf)
                {
                    _layerRoot.gameObject.SetActive(true);
                }

                if (_layerRoot.GetSiblingIndex() != 0)
                {
                    _layerRoot.SetAsFirstSibling();
                }
            }

            ApplyTextContent(faceText);
            SyncLayoutAndColor(force: true);
            SubscribeLanguageChanged();
        }

        private void Deactivate()
        {
            UnsubscribeLanguageChanged();
            _isActivePilot = false;
            _activeCardId = string.Empty;
            _blankSprite = null;
            _fallbackSprite = null;
            _lastVisibleEffectLength = 0;
            _baseFormattedEffect = string.Empty;
            _effectDisplayFlags = CardFaceEffectDisplayFlags.None;
            _effectNotchDirty = false;

            if (_layerRoot != null && _layerRoot.gameObject.activeSelf)
            {
                _layerRoot.gameObject.SetActive(false);
            }
        }

        private void RefreshTextFromCurrentLanguage()
        {
            if (this == null || !_isActivePilot || string.IsNullOrWhiteSpace(_activeCardId))
            {
                return;
            }

            if (After333Localization.TryGetCardFaceText(_activeCardId, out var faceText))
            {
                _activatedLanguage = After333Localization.CurrentLanguage;
                ApplyTextContent(faceText);
            }
            else if (_artworkImage != null)
            {
                _artworkImage.sprite = _fallbackSprite;
                Deactivate();
            }
        }

        private void EnsureLayerHierarchy()
        {
            if (_artworkImage == null)
            {
                return;
            }

            var parent = _artworkImage.rectTransform;
            if (_layerRoot == null)
            {
                var existing = parent.Find(LayerObjectName) as RectTransform;
                if (existing != null)
                {
                    _layerRoot = existing;
                }
                else
                {
                    var go = new GameObject(LayerObjectName, typeof(RectTransform));
                    _layerRoot = go.GetComponent<RectTransform>();
                    _layerRoot.SetParent(parent, false);
                }
            }

            var fontAsset = CardFaceTmpResources.CardFontAsset;
            var spriteAsset = CardFaceTmpResources.ResourceIconSpriteAsset;
            // Single-line Name/Race use Capline + NoWrap so descenders ('q', 'g', 'p', 'y') never push a title upward.
            // Multi-line Effect uses Midline (Geometry) + Normal wrap so 1-5 line blocks center cleanly in the cutout.
            _nameText = EnsureChildText(_nameText, NameTextObjectName, NameAnchorMin, NameAnchorMax, fontAsset, null, FontStyles.Bold, TextAlignmentOptions.Capline, TextWrappingModes.NoWrap, 0f);
            _raceText = EnsureChildText(_raceText, RaceTextObjectName, RaceAnchorMin, RaceAnchorMax, fontAsset, null, FontStyles.Bold, TextAlignmentOptions.Capline, TextWrappingModes.NoWrap, 0f);
            var effectSpec = ResolveEffectBoxSpec(_activeEffectBoxKind);
            _effectText = EnsureChildText(_effectText, EffectTextObjectName, effectSpec.AnchorMin, effectSpec.AnchorMax, fontAsset, spriteAsset, FontStyles.Normal, TextAlignmentOptions.Midline, TextWrappingModes.Normal, 6f);
        }

        private TextMeshProUGUI EnsureChildText(
            TextMeshProUGUI current,
            string objectName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            TMP_FontAsset fontAsset,
            TMP_SpriteAsset spriteAsset,
            FontStyles fontStyle,
            TextAlignmentOptions alignment,
            TextWrappingModes wrappingMode,
            float lineSpacing)
        {
            if (current == null && _layerRoot != null)
            {
                var found = _layerRoot.Find(objectName);
                if (found != null)
                {
                    current = found.GetComponent<TextMeshProUGUI>();
                    if (current == null)
                    {
                        if (UnityEngine.Application.isPlaying) Destroy(found.gameObject);
                        else DestroyImmediate(found.gameObject);
                    }
                }
            }

            if (current == null)
            {
                var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(_layerRoot, false);
                current = go.GetComponent<TextMeshProUGUI>();
            }

            var textRect = current.rectTransform;
            textRect.anchorMin = anchorMin;
            textRect.anchorMax = anchorMax;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            textRect.localScale = Vector3.one;
            textRect.localRotation = Quaternion.identity;

            if (fontAsset != null)
            {
                current.font = fontAsset;
            }

            current.spriteAsset = spriteAsset;
            current.fontStyle = fontStyle;
            current.alignment = alignment;
            current.textWrappingMode = wrappingMode;
            current.overflowMode = TextOverflowModes.Truncate;
            current.enableAutoSizing = true;
            current.lineSpacing = lineSpacing;
            current.margin = Vector4.zero;
            current.extraPadding = true;
            current.richText = true;
            current.raycastTarget = false;
            return current;
        }

        private void ApplyTextContent(LocalizedCardFaceText faceText)
        {
            TextApplyCount++;
            if (_nameText != null)
            {
                _nameText.text = faceText.Name;
            }

            if (_raceText != null)
            {
                _raceText.text = faceText.Race;
                _raceText.gameObject.SetActive(faceText.HasRace);
            }

            var rawEffect = faceText.Effect ?? string.Empty;
            _activeEffectBoxKind = faceText.EffectBoxKind;
            var formattedEffect = CardFaceTmpResources.FormatRichText(rawEffect);
            _baseFormattedEffect = ApplyEffectDisplayFlags(formattedEffect, _effectDisplayFlags, _activatedLanguage);
            // Keep Korean words and sentence endings together in the three offer slots only.
            if (_activatedLanguage == GameLanguage.Korean && GetComponentInParent<Draft.DraftOverlayPresenter>() != null)
                _baseFormattedEffect = Regex.Replace(_baseFormattedEffect, @"[가-힣]{2,}[.,]?", "<nobr>$0</nobr>");
            var grantedSummary = BuildGrantedTraitsText(_effectDisplayFlags, _activatedLanguage);
            var lengthSource = string.IsNullOrEmpty(grantedSummary)
                ? rawEffect
                : string.IsNullOrEmpty(rawEffect)
                    ? grantedSummary
                    : rawEffect + "\n" + grantedSummary;
            _lastVisibleEffectLength = CardFaceTmpResources.MeasureVisibleLength(lengthSource);
            _effectNotchDirty = true;
            if (_effectText != null)
            {
                var spec = ResolveEffectBoxSpec(_activeEffectBoxKind);
                var effectRect = _effectText.rectTransform;
                effectRect.anchorMin = spec.AnchorMin;
                effectRect.anchorMax = spec.AnchorMax;
                effectRect.offsetMin = Vector2.zero;
                effectRect.offsetMax = Vector2.zero;

                // Boldness is controlled strictly by explicit <b>...</b> tags in localization JSON
                // so short non-keyword sentences never auto-bold and long English keywords stay bold.
                _effectText.fontStyle = FontStyles.Normal;
                _effectText.text = _baseFormattedEffect;
            }
        }

        public void SyncLayoutAndColor(bool force)
        {
            if (!_isActivePilot || _artworkImage == null || _layerRoot == null)
            {
                return;
            }

            var parentRectTransform = _artworkImage.rectTransform;
            var parentRect = parentRectTransform.rect;
            var parentPivot = parentRectTransform.pivot;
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
                    _effectNotchDirty = true;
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

                UpdateFontBounds(cardHeight);
            }

            if (_effectNotchDirty && parentRect.width > 1f && parentRect.height > 1f)
            {
                _effectNotchDirty = !ApplySteppedNotchWrapIfNeeded();
            }

            if (colorChanged)
            {
                _lastSyncedArtworkColor = artColor;
                var ink = new Color(
                    BaseInkColor.r * artColor.r,
                    BaseInkColor.g * artColor.g,
                    BaseInkColor.b * artColor.b,
                    BaseInkColor.a * artColor.a);
                if (_nameText != null) _nameText.color = ink;
                if (_raceText != null) _raceText.color = ink;
                if (_effectText != null) _effectText.color = ink;
            }
        }

        public static string ApplyEffectDisplayFlags(string formattedEffect, CardFaceEffectDisplayFlags flags)
        {
            return ApplyEffectDisplayFlags(formattedEffect, flags, After333Localization.CurrentLanguage);
        }

        public static string ApplyEffectDisplayFlags(
            string formattedEffect,
            CardFaceEffectDisplayFlags flags,
            GameLanguage language)
        {
            var baseText = formattedEffect ?? string.Empty;
            if (flags == CardFaceEffectDisplayFlags.None)
            {
                return baseText;
            }

            var grantedSummary = BuildGrantedTraitsText(flags, language);
            if ((flags & CardFaceEffectDisplayFlags.StrikethroughAll) != 0)
            {
                var combined = string.IsNullOrEmpty(grantedSummary)
                    ? baseText
                    : string.IsNullOrEmpty(baseText)
                        ? "<b>" + grantedSummary + "</b>"
                        : baseText + "\n<b>" + grantedSummary + "</b>";
                return string.IsNullOrEmpty(combined)
                    ? string.Empty
                    : StrikethroughOpenTag + combined + StrikethroughCloseTag;
            }

            if ((flags & CardFaceEffectDisplayFlags.StrikethroughRevive) != 0 && !string.IsNullOrEmpty(baseText))
            {
                var replacedBold = BoldReviveKeywordPattern.Replace(
                    baseText,
                    StrikethroughOpenTag + "$0" + StrikethroughCloseTag);
                baseText = !string.Equals(replacedBold, baseText, StringComparison.Ordinal)
                    ? replacedBold
                    : PlainReviveKeywordPattern.Replace(
                        baseText,
                        StrikethroughOpenTag + "$0" + StrikethroughCloseTag);
            }

            if (string.IsNullOrEmpty(grantedSummary))
            {
                return baseText;
            }

            var grantedSegment = GrantedTraitOpenTag + grantedSummary + GrantedTraitCloseTag;
            return string.IsNullOrEmpty(baseText)
                ? grantedSegment
                : baseText + "\n" + grantedSegment;
        }

        private static string BuildGrantedTraitsText(CardFaceEffectDisplayFlags flags, GameLanguage language)
        {
            var hasAny = (flags & (
                CardFaceEffectDisplayFlags.GrantedFlying |
                CardFaceEffectDisplayFlags.GrantedLifeSteal |
                CardFaceEffectDisplayFlags.GrantedBerserker |
                CardFaceEffectDisplayFlags.GrantedRevive)) != 0;
            if (!hasAny)
            {
                return string.Empty;
            }

            var isEn = language == GameLanguage.English;
            var parts = new List<string>(4);
            if ((flags & CardFaceEffectDisplayFlags.GrantedFlying) != 0)
            {
                parts.Add(isEn ? "Flying" : "비행");
            }

            if ((flags & CardFaceEffectDisplayFlags.GrantedLifeSteal) != 0)
            {
                parts.Add(isEn ? "Lifesteal" : "흡혈");
            }

            if ((flags & CardFaceEffectDisplayFlags.GrantedBerserker) != 0)
            {
                parts.Add(isEn ? "Berserker" : "버서커");
            }

            if ((flags & CardFaceEffectDisplayFlags.GrantedRevive) != 0)
            {
                parts.Add(isEn ? "Revive" : "소생");
            }

            return string.Join(", ", parts);
        }

        private static EffectBoxSpec ResolveEffectBoxSpec(CardEffectBoxKind kind)
        {
            switch (kind)
            {
                case CardEffectBoxKind.SpellWithStat:
                    return SpellWithStatEffectBox;
                case CardEffectBoxKind.SpellWithoutStat:
                    return SpellWithoutStatEffectBox;
                default:
                    return UnitOrBuildingEffectBox;
            }
        }

        /// <summary>
        /// Reflows only the lines of EffectText that enter active bottom-corner badge cutouts
        /// (both corners for Unit/Building, left corner only for SpellWithStat, none for SpellWithoutStat).
        /// </summary>
        internal bool ApplySteppedNotchWrapIfNeeded()
        {
            if (_effectText == null || string.IsNullOrEmpty(_baseFormattedEffect))
            {
                return true;
            }

            var spec = ResolveEffectBoxSpec(_activeEffectBoxKind);
            if (!spec.HasAnyNotch)
            {
                if (_effectText.text != _baseFormattedEffect)
                {
                    _effectText.text = _baseFormattedEffect;
                }

                return true;
            }

            var effectRect = _effectText.rectTransform.rect;
            if (effectRect.width <= 1f || effectRect.height <= 1f)
            {
                return false;
            }

            var notchTopRatio = (spec.NotchTopUvY - spec.AnchorMin.y) / (spec.AnchorMax.y - spec.AnchorMin.y);
            var notchLeftRatio = (spec.NotchLeftUvX - spec.AnchorMin.x) / (spec.AnchorMax.x - spec.AnchorMin.x);
            var notchRightRatio = (spec.NotchRightUvX - spec.AnchorMin.x) / (spec.AnchorMax.x - spec.AnchorMin.x);

            var notchTopY = effectRect.yMin + effectRect.height * notchTopRatio;
            var notchLeftX = effectRect.xMin + effectRect.width * notchLeftRatio;
            var notchRightX = effectRect.xMin + effectRect.width * notchRightRatio;

            _effectText.text = _baseFormattedEffect;
            _effectText.ForceMeshUpdate(ignoreActiveState: true);

            var splitCharIndex = FindFirstNotchIntrusionCharIndex(
                _effectText.textInfo, spec, notchTopY, notchLeftX, notchRightX, out var splitLine);
            if (splitCharIndex < 0)
            {
                return true;
            }

            // Up to 2 passes in case narrowing the lower lines increases line count and shifts the line above into the notch.
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var candidate = InsertNotchMarginAt(
                    _baseFormattedEffect, splitCharIndex, spec.NotchMarginTag, insertNewline: splitLine > 0);
                _effectText.text = candidate;
                _effectText.ForceMeshUpdate(ignoreActiveState: true);

                var nextCharIndex = FindFirstNotchIntrusionCharIndex(
                    _effectText.textInfo, spec, notchTopY, notchLeftX, notchRightX, out var nextLine);
                if (nextCharIndex < 0 || nextLine >= splitLine)
                {
                    break;
                }

                // Map the earlier intruding line's char index (which lies before our injected tag, so indices match _baseFormattedEffect).
                splitCharIndex = nextCharIndex;
                splitLine = nextLine;
            }

            return true;
        }

        private static int FindFirstNotchIntrusionCharIndex(
            TMP_TextInfo textInfo,
            EffectBoxSpec spec,
            float notchTopY,
            float notchLeftX,
            float notchRightX,
            out int intrudingLine)
        {
            intrudingLine = -1;
            if (textInfo == null || textInfo.lineInfo == null || textInfo.characterInfo == null)
            {
                return -1;
            }

            var lineCount = textInfo.lineCount;
            for (var i = 0; i < lineCount; i++)
            {
                var line = textInfo.lineInfo[i];
                if (line.characterCount <= 0)
                {
                    continue;
                }

                var lineBottomY = Mathf.Min(line.descender, line.lineExtents.min.y);
                if (lineBottomY >= notchTopY)
                {
                    continue;
                }

                var hitsLeft = spec.HasLeftNotch && line.lineExtents.min.x < notchLeftX;
                var hitsRight = spec.HasRightNotch && line.lineExtents.max.x > notchRightX;
                if (!hitsLeft && !hitsRight)
                {
                    continue;
                }

                var firstChar = line.firstCharacterIndex;
                if (firstChar >= 0 && firstChar < textInfo.characterCount)
                {
                    intrudingLine = i;
                    return textInfo.characterInfo[firstChar].index;
                }
            }

            return -1;
        }

        private static string InsertNotchMarginAt(string baseText, int stringIndex, string marginTag, bool insertNewline)
        {
            var clamped = Mathf.Clamp(stringIndex, 0, baseText.Length);
            if (!insertNewline || clamped == 0)
            {
                return marginTag + baseText;
            }

            var leftEnd = clamped;
            while (leftEnd > 0 && baseText[leftEnd - 1] == ' ')
            {
                leftEnd--;
            }

            var rightStart = clamped;
            while (rightStart < baseText.Length && baseText[rightStart] == ' ')
            {
                rightStart++;
            }

            var alreadyAtLineStart = false;
            for (var p = leftEnd - 1; p >= 0; p--)
            {
                if (baseText[p] == '\n')
                {
                    alreadyAtLineStart = true;
                    break;
                }

                if (baseText[p] == '>')
                {
                    var open = baseText.LastIndexOf('<', p);
                    if (open >= 0)
                    {
                        p = open;
                        continue;
                    }
                }

                break;
            }

            var prefix = baseText.Substring(0, leftEnd);
            var suffix = baseText.Substring(rightStart);
            var separator = alreadyAtLineStart ? string.Empty : "\n";
            return prefix + separator + marginTag + suffix;
        }

        private void UpdateFontBounds(float renderedCardHeight)
        {
            var safeHeight = Mathf.Max(64f, renderedCardHeight);

            if (_nameText != null)
            {
                var maxSize = Mathf.Max(8f, safeHeight * 0.068f);
                var minSize = Mathf.Clamp(safeHeight * 0.024f, 5f, maxSize);
                _nameText.fontSizeMax = maxSize;
                _nameText.fontSizeMin = minSize;
                _nameText.fontSize = maxSize;
            }

            if (_raceText != null)
            {
                var maxSize = Mathf.Max(6f, safeHeight * 0.029f);
                var minSize = Mathf.Clamp(safeHeight * 0.015f, 5f, maxSize);
                _raceText.fontSizeMax = maxSize;
                _raceText.fontSizeMin = minSize;
                _raceText.fontSize = maxSize;
            }

            if (_effectText != null)
            {
                var len = _lastVisibleEffectLength;
                // <=8 chars: 6.6%, 9..22 chars: 5.4%, >=23 chars: 5.4%
                var ratio = len <= 8 ? 0.066f
                    : len <= 22 ? 0.054f
                    : 0.054f;
                var maxSize = Mathf.Max(8f, safeHeight * ratio);
                var minSize = Mathf.Clamp(safeHeight * 0.020f, 5f, maxSize);
                _effectText.fontSizeMax = maxSize;
                _effectText.fontSizeMin = minSize;
                _effectText.fontSize = maxSize;
            }
        }
    }
}
