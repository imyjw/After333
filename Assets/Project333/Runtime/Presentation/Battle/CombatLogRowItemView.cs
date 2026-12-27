using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Presentation.OwnedCards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public readonly struct CombatLogRowVisualKey : IEquatable<CombatLogRowVisualKey>
    {
        public readonly string StableKey;
        public readonly CombatLogRowKind Kind;
        public readonly CombatLogRowOwner Owner;
        public readonly CombatLogRowTone Tone;
        public readonly CombatLogRowIcon Icon;
        public readonly string PrimaryText;
        public readonly string SecondaryText;
        public readonly string SourceBadgeText;
        public readonly Color32 SourceBadgeColor;
        public readonly CombatLogRowIcon SourceBadgeIcon;
        public readonly string BadgeText;
        public readonly Color32 BadgeColor;
        public readonly CombatLogRowIcon BadgeIcon;
        public readonly int ExtraBadgeCount;
        public readonly int ExtraBadgeHash;
        public readonly bool IsSubRow;
        public readonly bool IsKeyEvent;
        public readonly bool IsTurnCollapsed;
        public readonly string CollapsedSummaryText;
        public readonly bool HasHoldPreview;
        public readonly int WidthKey;
        public readonly int ScaleKey;
        public readonly int OpacityKey;

        public CombatLogRowVisualKey(CombatLogCompactRowModel model, int widthKey, int scaleKey, int opacityKey)
        {
            StableKey = model.StableKey ?? string.Empty;
            Kind = model.Kind;
            Owner = model.Owner;
            Tone = model.Tone;
            Icon = model.Icon;
            PrimaryText = model.PrimaryText ?? string.Empty;
            SecondaryText = model.SecondaryText ?? string.Empty;
            SourceBadgeText = model.SourceBadgeText ?? string.Empty;
            SourceBadgeColor = model.SourceBadgeColor;
            SourceBadgeIcon = model.SourceBadgeIcon;
            BadgeText = model.BadgeText ?? string.Empty;
            BadgeColor = model.BadgeColor;
            BadgeIcon = model.BadgeIcon;
            IsSubRow = model.IsSubRow;
            IsKeyEvent = model.IsKeyEvent;
            IsTurnCollapsed = model.IsTurnCollapsed;
            CollapsedSummaryText = model.CollapsedSummaryText ?? string.Empty;
            HasHoldPreview = model.HasHoldPreview;
            WidthKey = widthKey;
            ScaleKey = scaleKey;
            OpacityKey = opacityKey;

            var extras = model.ExtraBadgeSegments;
            ExtraBadgeCount = extras != null ? extras.Count : 0;
            unchecked
            {
                var h = 17;
                if (extras != null)
                {
                    for (var i = 0; i < extras.Count; i++)
                    {
                        var seg = extras[i];
                        h = h * 31 + (int)seg.Icon;
                        h = h * 31 + (seg.Text != null ? StringComparer.Ordinal.GetHashCode(seg.Text) : 0);
                        Color32 c = seg.Color;
                        h = h * 31 + ((c.r << 24) | (c.g << 16) | (c.b << 8) | c.a);
                    }
                }
                ExtraBadgeHash = h;
            }
        }

        public bool Equals(CombatLogRowVisualKey other)
        {
            return Kind == other.Kind &&
                   Owner == other.Owner &&
                   Tone == other.Tone &&
                   Icon == other.Icon &&
                   SourceBadgeIcon == other.SourceBadgeIcon &&
                   BadgeIcon == other.BadgeIcon &&
                   ExtraBadgeCount == other.ExtraBadgeCount &&
                   ExtraBadgeHash == other.ExtraBadgeHash &&
                   IsSubRow == other.IsSubRow &&
                   IsKeyEvent == other.IsKeyEvent &&
                   IsTurnCollapsed == other.IsTurnCollapsed &&
                   HasHoldPreview == other.HasHoldPreview &&
                   WidthKey == other.WidthKey &&
                   ScaleKey == other.ScaleKey &&
                   OpacityKey == other.OpacityKey &&
                   ColorsEqual(SourceBadgeColor, other.SourceBadgeColor) &&
                   ColorsEqual(BadgeColor, other.BadgeColor) &&
                   string.Equals(StableKey, other.StableKey, StringComparison.Ordinal) &&
                   string.Equals(PrimaryText, other.PrimaryText, StringComparison.Ordinal) &&
                   string.Equals(SecondaryText, other.SecondaryText, StringComparison.Ordinal) &&
                   string.Equals(SourceBadgeText, other.SourceBadgeText, StringComparison.Ordinal) &&
                   string.Equals(BadgeText, other.BadgeText, StringComparison.Ordinal) &&
                   string.Equals(CollapsedSummaryText, other.CollapsedSummaryText, StringComparison.Ordinal);
        }

        private static bool ColorsEqual(Color32 a, Color32 b) =>
            a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
    }

    /// <summary>
    /// Single compact card-style row in the battle combat log (user 2026-12-03, Option 2).
    /// Places badges directly beside their corresponding names/text (e.g. "고블린 [-3] → 마스터 [-20]"),
    /// and supports 0.25 s long-press card preview via CombatLogHoldTarget without capturing ScrollRect drags.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatLogRowItemView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float NormalRowHeight = 34f;
        public const float SubRowHeight = 30f;
        public const float TurnDividerHeight = 26f;
        public const float BannerHeight = 28f;

        private const float ContentLeftPadding = 12f;
        private const float ContentRightPadding = 8f;
        private const float SubRowIndent = 14f;
        private const float ContentSpacing = 5f;
        private const float NewEntryHighlightDuration = 0.45f;
        private const float NonPreviewBgAlphaMultiplier = 0.62f;

        private static readonly Color DefaultBgColor = new Color(.035f, .065f, .12f, .34f);
        private static readonly Color SubtleBgColor = new Color(.04f, .06f, .10f, .20f);
        private static readonly Color HighlightBgColor = new Color(.065f, .13f, .22f, .68f);
        private static readonly Color PressedBgColor = new Color(.22f, .28f, .38f, .95f);
        private static readonly Color NewEntryFlashColor = new Color(.10f, .26f, .44f, .94f);
        private static readonly Color BannerBgColor = new Color(.14f, .12f, .07f, .86f);
        private static readonly Color PlayerDividerBgColor = new Color(.04f, .17f, .33f, .90f);
        private static readonly Color OpponentDividerBgColor = new Color(.27f, .07f, .12f, .85f);
        private static readonly Color NeutralDividerBgColor = new Color(.16f, .14f, .09f, .52f);
        private static readonly Color BadgeBgColor = new Color(0f, 0f, 0f, .46f);
        private static readonly Color DividerLineColor = new Color(1f, 1f, 1f, .36f);
        private static readonly Color SubRowConnectorColor = new Color(.78f, .84f, .94f, .32f);

        private static readonly Dictionary<CombatLogRowIcon, Sprite> s_iconCache = new Dictionary<CombatLogRowIcon, Sprite>();

        private RectTransform _rect;
        private Image _background;
        private Image _accentBar;
        private Image _separator;
        private RectTransform _subRowConnectorV;
        private RectTransform _subRowConnectorH;
        private RectTransform _contentRow;
        private Image _actionIcon;
        private TMP_Text _primaryLabel;
        private LayoutElement _primaryLayout;
        private InlineBadgeView _sourceBadge;
        private TMP_Text _secondaryLabel;
        private LayoutElement _secondaryLayout;
        private InlineBadgeView _resultBadge;
        private RectTransform _dividerLeftLine;
        private RectTransform _dividerRightLine;
        private TMP_Text _dividerLabel;
        private Image _turnCollapseChevron;
        private RectTransform _turnCollapseChevronRect;

        private CombatLogHoldTarget _holdTarget;
        private BattleBootstrapper _historySource;
        private int _sourceIndex = -1;
        private bool _hasHoldPreview;
        private BattleCombatLogEntryDto _customHoldPreviewEntry;
        private CombatLogRowKind _rowKind;
        private string _turnGroupKey = string.Empty;
        private Action<string> _onTurnDividerTapped;
        private Action<IReadOnlyList<string>> _onRowTapped;
        private readonly List<string> _locateRuntimeIds = new List<string>();
        private Vector2 _pointerDownPos;
        private float _pointerDownAt;
        private bool _trackingTap;
        private string _lastBindSignature = string.Empty;
        private bool _hasVisualKey;
        private CombatLogRowVisualKey _lastVisualKey;
        private Color _baseBgColor = DefaultBgColor;
        private bool _isHeld;
        private float _newEntryHighlightRemaining;
        private readonly RectTransform[] _flowPlacedRects = new RectTransform[6];
        private readonly float[] _flowPlacedX = new float[6];
        private readonly float[] _flowPlacedY = new float[6];
        private readonly float[] _flowPlacedW = new float[6];
        private readonly float[] _flowPlacedH = new float[6];

        public float RowHeight { get; private set; } = NormalRowHeight;
        public bool IsHighlightActive => _newEntryHighlightRemaining > 0f;
        public bool IsMultiLine { get; private set; }
        public int BindCount { get; private set; }
        public string BoundStableKey => _hasVisualKey ? _lastVisualKey.StableKey : string.Empty;

        public bool MatchesBindSignature(string signature) =>
            !string.IsNullOrEmpty(signature) && string.Equals(_lastBindSignature, signature, StringComparison.Ordinal);

        public bool MatchesVisualKey(in CombatLogRowVisualKey key) =>
            _hasVisualKey && _lastVisualKey.Equals(key);

        public void SetVisualKey(in CombatLogRowVisualKey key)
        {
            _lastVisualKey = key;
            _hasVisualKey = true;
        }

        public void UpdateDynamicBindings(
            int sourceIndex,
            BattleCombatLogEntryDto customHoldPreviewEntry,
            IReadOnlyList<string> locateRuntimeIds,
            BattleBootstrapper historySource,
            CombatLogHoldTarget holdTarget,
            Action<string> onTurnDividerTapped,
            Action<IReadOnlyList<string>> onRowTapped,
            string turnGroupKey)
        {
            _sourceIndex = sourceIndex;
            _customHoldPreviewEntry = customHoldPreviewEntry;
            _historySource = historySource;
            _holdTarget = holdTarget;
            _onTurnDividerTapped = onTurnDividerTapped;
            _onRowTapped = onRowTapped;
            _turnGroupKey = turnGroupKey ?? string.Empty;

            _locateRuntimeIds.Clear();
            if (locateRuntimeIds != null)
            {
                for (var i = 0; i < locateRuntimeIds.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(locateRuntimeIds[i]))
                        _locateRuntimeIds.Add(locateRuntimeIds[i]);
                }
            }

            if (_background != null)
            {
                if (_rowKind == CombatLogRowKind.Normal)
                {
                    var wantsRaycast = _hasHoldPreview || (_onRowTapped != null && _locateRuntimeIds.Count > 0);
                    if (_background.raycastTarget != wantsRaycast) _background.raycastTarget = wantsRaycast;
                }
                else
                {
                    var wantsRaycast = _rowKind == CombatLogRowKind.TurnDivider &&
                                       !string.IsNullOrEmpty(_turnGroupKey) &&
                                       _onTurnDividerTapped != null;
                    if (_background.raycastTarget != wantsRaycast) _background.raycastTarget = wantsRaycast;
                }
            }
        }

        public void ResetBindSignature()
        {
            _lastBindSignature = string.Empty;
            _hasVisualKey = false;
            _lastVisualKey = default;
        }

        public static CombatLogRowItemView Create(Transform parent, TMP_FontAsset font, int layer)
        {
            var go = new GameObject("CombatLogRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(.5f, 1f);
            rect.sizeDelta = new Vector2(0f, NormalRowHeight);

            var view = go.AddComponent<CombatLogRowItemView>();
            view.BuildHierarchy(font, layer);
            return view;
        }

        private void BuildHierarchy(TMP_FontAsset font, int layer)
        {
            _rect = (RectTransform)transform;
            _background = GetComponent<Image>();
            _separator = MakeChild("Separator", _rect, layer, typeof(Image)).GetComponent<Image>();
            _separator.raycastTarget = false;
            _separator.color = new Color(.45f, .68f, .90f, .17f);
            _separator.rectTransform.anchorMin = Vector2.zero;
            _separator.rectTransform.anchorMax = Vector2.right;
            _separator.rectTransform.offsetMin = new Vector2(5f, -1f);
            _separator.rectTransform.offsetMax = new Vector2(-5f, 0f);
            _background.color = DefaultBgColor;
            _background.raycastTarget = true;

            // Left 4px team color strip
            var accentGo = MakeChild("AccentBar", _rect, layer, typeof(Image));
            var accentRect = (RectTransform)accentGo.transform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, .5f);
            accentRect.offsetMin = new Vector2(2f, 3f);
            accentRect.offsetMax = new Vector2(6f, -3f);
            _accentBar = accentGo.GetComponent<Image>();
            _accentBar.raycastTarget = false;

            // Subtle L-connector for indented sub-rows (area-spell / attack follow-up outcomes)
            var connVGo = MakeChild("SubRowConnectorV", _rect, layer, typeof(Image));
            _subRowConnectorV = (RectTransform)connVGo.transform;
            _subRowConnectorV.anchorMin = new Vector2(0f, .5f);
            _subRowConnectorV.anchorMax = new Vector2(0f, 1f);
            _subRowConnectorV.pivot = new Vector2(0f, 1f);
            _subRowConnectorV.offsetMin = new Vector2(6f, 0f);
            _subRowConnectorV.offsetMax = new Vector2(8f, 0f);
            var connVImg = connVGo.GetComponent<Image>();
            connVImg.color = SubRowConnectorColor;
            connVImg.raycastTarget = false;
            connVGo.SetActive(false);

            var connHGo = MakeChild("SubRowConnectorH", _rect, layer, typeof(Image));
            _subRowConnectorH = (RectTransform)connHGo.transform;
            _subRowConnectorH.anchorMin = new Vector2(0f, .5f);
            _subRowConnectorH.anchorMax = new Vector2(0f, .5f);
            _subRowConnectorH.pivot = new Vector2(0f, .5f);
            _subRowConnectorH.offsetMin = new Vector2(6f, -1f);
            _subRowConnectorH.offsetMax = new Vector2(14f, 1f);
            var connHImg = connHGo.GetComponent<Image>();
            connHImg.color = SubRowConnectorColor;
            connHImg.raycastTarget = false;
            connHGo.SetActive(false);

            // Direct flow-wrap layout: [Icon] [PrimaryText] [SourceBadge?] [SecondaryText?] [ResultBadge?]
            var rowGo = MakeChild("ContentRow", _rect, layer);
            _contentRow = (RectTransform)rowGo.transform;
            _contentRow.anchorMin = Vector2.zero;
            _contentRow.anchorMax = Vector2.one;
            _contentRow.offsetMin = new Vector2(ContentLeftPadding, 0f);
            _contentRow.offsetMax = new Vector2(-ContentRightPadding, 0f);

            // 1. Action icon (22x22)
            var iconGo = MakeChild("ActionIcon", _contentRow, layer, typeof(Image));
            _actionIcon = iconGo.GetComponent<Image>();
            _actionIcon.preserveAspect = true;
            _actionIcon.raycastTarget = false;
            ConfigureFlowChild(_actionIcon.rectTransform);

            // 2. Primary summary text
            var primaryGo = MakeChild("PrimaryText", _contentRow, layer, typeof(TextMeshProUGUI), typeof(LayoutElement));
            _primaryLabel = primaryGo.GetComponent<TMP_Text>();
            ConfigureLabel(_primaryLabel, font, 16.5f, TextAlignmentOptions.MidlineLeft, false);
            ConfigureFlowChild(_primaryLabel.rectTransform);
            _primaryLayout = primaryGo.GetComponent<LayoutElement>();
            _primaryLayout.preferredHeight = 26f;

            // 3. Inline source badge (e.g. attacker counterattack damage [-3] or [Skull])
            _sourceBadge = CreateInlineBadge("SourceBadge", _contentRow, font, layer);
            ConfigureFlowChild(_sourceBadge.Root);

            // 4. Secondary text (e.g. "→ 마스터" on attack rows)
            var secondaryGo = MakeChild("SecondaryText", _contentRow, layer, typeof(TextMeshProUGUI), typeof(LayoutElement));
            _secondaryLabel = secondaryGo.GetComponent<TMP_Text>();
            ConfigureLabel(_secondaryLabel, font, 16.5f, TextAlignmentOptions.MidlineLeft, false);
            ConfigureFlowChild(_secondaryLabel.rectTransform);
            _secondaryLayout = secondaryGo.GetComponent<LayoutElement>();
            _secondaryLayout.preferredHeight = 26f;
            secondaryGo.SetActive(false);

            // 5. Inline result badge (immediately right of the text!)
            _resultBadge = CreateInlineBadge("ResultBadge", _contentRow, font, layer);
            ConfigureFlowChild(_resultBadge.Root);

            // Turn divider / Banner visuals
            _dividerLeftLine = CreateDividerLine("DividerLeft", layer, 0f, .5f);
            _dividerRightLine = CreateDividerLine("DividerRight", layer, .5f, 1f);
            var dividerTextGo = MakeChild("DividerText", _rect, layer, typeof(TextMeshProUGUI));
            var dividerRect = (RectTransform)dividerTextGo.transform;
            dividerRect.anchorMin = Vector2.zero;
            dividerRect.anchorMax = Vector2.one;
            dividerRect.offsetMin = new Vector2(18f, 0f);
            dividerRect.offsetMax = new Vector2(-24f, 0f);
            _dividerLabel = dividerTextGo.GetComponent<TMP_Text>();
            ConfigureLabel(_dividerLabel, font, 15.5f, TextAlignmentOptions.Midline, false);

            // User 2026-12-04 (#2): crisp chevron indicator showing turn dividers are collapsible (▾ expanded / ▸ collapsed)
            var chevronGo = MakeChild("TurnCollapseChevron", _rect, layer, typeof(Image));
            _turnCollapseChevronRect = (RectTransform)chevronGo.transform;
            _turnCollapseChevronRect.anchorMin = new Vector2(1f, .5f);
            _turnCollapseChevronRect.anchorMax = new Vector2(1f, .5f);
            _turnCollapseChevronRect.pivot = new Vector2(.5f, .5f);
            _turnCollapseChevronRect.anchoredPosition = new Vector2(-15f, 0f);
            _turnCollapseChevronRect.sizeDelta = new Vector2(13f, 8f);
            _turnCollapseChevron = chevronGo.GetComponent<Image>();
            _turnCollapseChevron.sprite = OwnedCardRoundedSprites.DownChevron();
            _turnCollapseChevron.preserveAspect = true;
            _turnCollapseChevron.raycastTarget = false;
            chevronGo.SetActive(false);
        }

        public void Bind(
            CombatLogCompactRowModel model,
            TMP_FontAsset font,
            BattleBootstrapper historySource,
            CombatLogHoldTarget holdTarget,
            float availableRowWidth = 440f,
            float textScale = 1f,
            Action<string> onTurnDividerTapped = null,
            Action<IReadOnlyList<string>> onRowTapped = null,
            string bindSignature = null,
            float backgroundOpacityScale = 1f)
        {
            _historySource = historySource;
            _holdTarget = holdTarget;
            _sourceIndex = model.SourceIndex;
            _hasHoldPreview = model.HasHoldPreview;
            _customHoldPreviewEntry = model.CustomHoldPreviewEntry;
            _rowKind = model.Kind;
            _turnGroupKey = model.TurnGroupKey ?? string.Empty;
            _onTurnDividerTapped = onTurnDividerTapped;
            _onRowTapped = onRowTapped;
            _locateRuntimeIds.Clear();
            if (model.LocateRuntimeIds != null)
            {
                for (var i = 0; i < model.LocateRuntimeIds.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(model.LocateRuntimeIds[i]))
                        _locateRuntimeIds.Add(model.LocateRuntimeIds[i]);
                }
            }
            _lastBindSignature = bindSignature ?? string.Empty;
            _isHeld = false;
            _trackingTap = false;
            BindCount++;

            var clampedScale = Mathf.Clamp(textScale, 0.75f, 1.35f);
            _primaryLabel.fontSize = 16.5f * clampedScale;
            _secondaryLabel.fontSize = 16.5f * clampedScale;
            _dividerLabel.fontSize = 15.5f * clampedScale;
            _sourceBadge.SetFontSize(14.5f * clampedScale);
            _resultBadge.SetFontSize(14.5f * clampedScale);

            if (font != null)
            {
                if (_primaryLabel.font != font) _primaryLabel.font = font;
                if (_secondaryLabel.font != font) _secondaryLabel.font = font;
                if (_dividerLabel.font != font) _dividerLabel.font = font;
                _sourceBadge.SetFont(font);
                _resultBadge.SetFont(font);
            }

            _separator.gameObject.SetActive(model.Kind == CombatLogRowKind.Normal);
            if (model.Kind == CombatLogRowKind.TurnDivider || model.Kind == CombatLogRowKind.BattleBanner)
            {
                BindHeaderOrBanner(model, availableRowWidth, clampedScale, backgroundOpacityScale);
                return;
            }

            var isSubRow = model.IsSubRow;
            var leftIndent = isSubRow ? SubRowIndent : 0f;
            var minRowHeight = Mathf.Round((isSubRow ? SubRowHeight : NormalRowHeight) * clampedScale);

            _dividerLeftLine.gameObject.SetActive(false);
            _dividerRightLine.gameObject.SetActive(false);
            _dividerLabel.gameObject.SetActive(false);
            if (_turnCollapseChevron != null) _turnCollapseChevron.gameObject.SetActive(false);

            // User 2026-12-04 (#3): decisive key events (kills, trap triggers, endure, master hits) get a brighter,
            // fuller left color stripe; regular rows keep a calmer, softer stripe.
            _accentBar.gameObject.SetActive(true);
            var accentRect = (RectTransform)_accentBar.transform;
            var stripeWidth = model.IsKeyEvent ? 5.5f : 3.5f;
            accentRect.offsetMin = new Vector2(2f + leftIndent, model.IsKeyEvent ? 2f : 3f);
            accentRect.offsetMax = new Vector2(2f + leftIndent + stripeWidth, model.IsKeyEvent ? -2f : -3f);

            _subRowConnectorV.gameObject.SetActive(isSubRow);
            _subRowConnectorH.gameObject.SetActive(isSubRow);

            var rightPadding = ContentRightPadding;
            _contentRow.gameObject.SetActive(true);
            _contentRow.offsetMin = new Vector2(ContentLeftPadding + leftIndent, 0f);
            _contentRow.offsetMax = new Vector2(-rightPadding, 0f);

            _background.enabled = true;
            _background.raycastTarget = _hasHoldPreview || (_onRowTapped != null && _locateRuntimeIds.Count > 0);

            _baseBgColor = model.Tone == CombatLogRowTone.Highlight
                ? HighlightBgColor
                : (model.Tone == CombatLogRowTone.Subtle ? SubtleBgColor : DefaultBgColor);
            // User 2026-12-04: distinguish non-previewable rows with a softer, lighter background instead of an icon.
            var alphaMultiplier = (_hasHoldPreview ? 1f : NonPreviewBgAlphaMultiplier) * Mathf.Clamp(backgroundOpacityScale, 0.4f, 1.5f);
            _baseBgColor = new Color(_baseBgColor.r, _baseBgColor.g, _baseBgColor.b, Mathf.Clamp(_baseBgColor.a * alphaMultiplier, 0.14f, 0.96f));
            _newEntryHighlightRemaining = 0f;
            _background.color = _baseBgColor;

            var baseAccent = ResolveAccentColor(model.Owner);
            _accentBar.color = model.IsKeyEvent
                ? Color.Lerp(baseAccent, Color.white, 0.22f)
                : new Color(baseAccent.r, baseAccent.g, baseAccent.b, 0.88f);

            var textColor = model.Tone == CombatLogRowTone.Subtle
                ? new Color(.78f, .82f, .88f, .88f)
                : new Color(.95f, .97f, 1f, 1f);

            var baseLineHeight = Mathf.Round(24f * clampedScale);
            var lineSpacing = Mathf.Round(3f * clampedScale);
            var badgeHeight = Mathf.Round(22f * clampedScale);
            var iconSize = Mathf.Clamp(Mathf.Round(22f * clampedScale), 18f, 26f);

            var sprite = LoadIconSprite(model.Icon);
            var showIcon = sprite != null;
            _actionIcon.gameObject.SetActive(showIcon);
            if (showIcon)
            {
                _actionIcon.sprite = sprite;
                _actionIcon.color = model.Tone == CombatLogRowTone.Subtle ? new Color(1f, 1f, 1f, .72f) : Color.white;
            }

            var sourceBadgeW = _sourceBadge.Bind(model.SourceBadgeText, model.SourceBadgeColor, model.SourceBadgeIcon, null, badgeHeight);
            var resultBadgeW = _resultBadge.Bind(model.BadgeText, model.BadgeColor, model.BadgeIcon, model.ExtraBadgeSegments, badgeHeight);

            var hasPrimary = !string.IsNullOrEmpty(model.PrimaryText);
            var hasSecondary = !string.IsNullOrEmpty(model.SecondaryText);
            _primaryLabel.gameObject.SetActive(hasPrimary);
            _secondaryLabel.gameObject.SetActive(hasSecondary);

            var primaryPref = 0f;
            if (hasPrimary)
            {
                _primaryLabel.text = model.PrimaryText;
                _primaryLabel.color = textColor;
                primaryPref = MeasureLabelWidth(_primaryLabel, model.PrimaryText);
            }

            var secondaryPref = 0f;
            if (hasSecondary)
            {
                _secondaryLabel.text = model.SecondaryText;
                _secondaryLabel.color = textColor;
                secondaryPref = MeasureLabelWidth(_secondaryLabel, model.SecondaryText);
            }

            // User 2026-12-04: flow items across 1 line when they fit, or cleanly wrap to 2+ lines so text never clips.
            var rowInnerWidth = Mathf.Max(140f, availableRowWidth - (ContentLeftPadding + leftIndent) - rightPadding);
            var wrapIndentX = showIcon ? iconSize + ContentSpacing : 0f;
            var cursorX = 0f;
            var lineY = 0f;
            var currentLineH = baseLineHeight;
            var lineCount = 1;

            var placedCount = 0;

            void PlaceItem(RectTransform rect, float x, float y, float w, float h)
            {
                _flowPlacedRects[placedCount] = rect;
                _flowPlacedX[placedCount] = x;
                _flowPlacedY[placedCount] = y;
                _flowPlacedW[placedCount] = w;
                _flowPlacedH[placedCount] = h;
                placedCount++;
            }

            void BreakLine()
            {
                lineY += currentLineH + lineSpacing;
                cursorX = wrapIndentX;
                currentLineH = baseLineHeight;
                lineCount++;
            }

            if (showIcon)
            {
                var iconOffsetY = Mathf.Max(0f, (baseLineHeight - iconSize) * 0.5f);
                PlaceItem(_actionIcon.rectTransform, 0f, lineY + iconOffsetY, iconSize, iconSize);
                cursorX = wrapIndentX;
            }

            if (hasPrimary)
            {
                var maxOnLine = Mathf.Max(80f, rowInnerWidth - cursorX);
                if (primaryPref <= maxOnLine)
                {
                    _primaryLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    _primaryLabel.overflowMode = TextOverflowModes.Overflow;
                    _primaryLabel.alignment = TextAlignmentOptions.MidlineLeft;
                    PlaceItem(_primaryLabel.rectTransform, cursorX, lineY, primaryPref, baseLineHeight);
                    cursorX += primaryPref + ContentSpacing;
                }
                else
                {
                    _primaryLabel.textWrappingMode = TextWrappingModes.Normal;
                    _primaryLabel.overflowMode = TextOverflowModes.Overflow;
                    _primaryLabel.alignment = TextAlignmentOptions.TopLeft;
                    var wrappedH = MeasureWrappedHeight(_primaryLabel, model.PrimaryText, maxOnLine, baseLineHeight);
                    PlaceItem(_primaryLabel.rectTransform, cursorX, lineY, maxOnLine, wrappedH);
                    currentLineH = Mathf.Max(currentLineH, wrappedH);
                    if (wrappedH > baseLineHeight + 2f) lineCount++;
                    if (sourceBadgeW > 0f || hasSecondary || resultBadgeW > 0f)
                    {
                        BreakLine();
                    }
                    else
                    {
                        cursorX += maxOnLine + ContentSpacing;
                    }
                }
            }

            if (sourceBadgeW > 0f)
            {
                if (cursorX > wrapIndentX + 0.5f && cursorX + sourceBadgeW > rowInnerWidth)
                {
                    BreakLine();
                }

                var badgeOffsetY = Mathf.Max(0f, (baseLineHeight - badgeHeight) * 0.5f);
                PlaceItem(_sourceBadge.Root, cursorX, lineY + badgeOffsetY, sourceBadgeW, badgeHeight);
                cursorX += sourceBadgeW + ContentSpacing;
            }

            if (hasSecondary)
            {
                // Move the target and its result together when the pair fits on a fresh line.
                var pairWidth = secondaryPref + (resultBadgeW > 0f ? ContentSpacing + resultBadgeW : 0f);
                var requiredWidth = pairWidth <= rowInnerWidth - wrapIndentX ? pairWidth : secondaryPref;
                if (cursorX > wrapIndentX + 0.5f && cursorX + requiredWidth > rowInnerWidth)
                {
                    BreakLine();
                }

                var maxOnLine = Mathf.Max(80f, rowInnerWidth - cursorX);
                if (secondaryPref <= maxOnLine)
                {
                    _secondaryLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    _secondaryLabel.overflowMode = TextOverflowModes.Overflow;
                    _secondaryLabel.alignment = TextAlignmentOptions.MidlineLeft;
                    PlaceItem(_secondaryLabel.rectTransform, cursorX, lineY, secondaryPref, baseLineHeight);
                    cursorX += secondaryPref + ContentSpacing;
                }
                else
                {
                    _secondaryLabel.textWrappingMode = TextWrappingModes.Normal;
                    _secondaryLabel.overflowMode = TextOverflowModes.Overflow;
                    _secondaryLabel.alignment = TextAlignmentOptions.TopLeft;
                    var wrappedH = MeasureWrappedHeight(_secondaryLabel, model.SecondaryText, maxOnLine, baseLineHeight);
                    PlaceItem(_secondaryLabel.rectTransform, cursorX, lineY, maxOnLine, wrappedH);
                    currentLineH = Mathf.Max(currentLineH, wrappedH);
                    if (wrappedH > baseLineHeight + 2f) lineCount++;
                    if (resultBadgeW > 0f)
                    {
                        BreakLine();
                    }
                    else
                    {
                        cursorX += maxOnLine + ContentSpacing;
                    }
                }
            }

            if (resultBadgeW > 0f)
            {
                if (cursorX > wrapIndentX + 0.5f && cursorX + resultBadgeW > rowInnerWidth)
                {
                    BreakLine();
                }

                var badgeOffsetY = Mathf.Max(0f, (baseLineHeight - badgeHeight) * 0.5f);
                PlaceItem(_resultBadge.Root, cursorX, lineY + badgeOffsetY, resultBadgeW, badgeHeight);
            }

            var totalContentHeight = lineY + currentLineH;
            var verticalPad = lineCount > 1 ? 5f : 2f;
            RowHeight = Mathf.Max(minRowHeight, Mathf.Ceil(totalContentHeight + verticalPad * 2f));
            IsMultiLine = lineCount > 1 || RowHeight > minRowHeight + 2f;
            _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, RowHeight);

            var topShift = Mathf.Max(0f, (RowHeight - totalContentHeight) * 0.5f);
            for (var i = 0; i < placedCount; i++)
            {
                var r = _flowPlacedRects[i];
                r.anchoredPosition = new Vector2(_flowPlacedX[i], -(_flowPlacedY[i] + topShift));
                r.sizeDelta = new Vector2(_flowPlacedW[i], _flowPlacedH[i]);
            }
        }

        public void PlayNewEntryHighlight()
        {
            if (_background == null || !_background.enabled) return;
            _newEntryHighlightRemaining = NewEntryHighlightDuration;
            if (!_isHeld) _background.color = NewEntryFlashColor;
        }

        private void Update()
        {
            if (_newEntryHighlightRemaining <= 0f) return;
            _newEntryHighlightRemaining = Mathf.Max(0f, _newEntryHighlightRemaining - Time.unscaledDeltaTime);
            if (_background == null || !_background.enabled || _isHeld) return;
            var t = _newEntryHighlightRemaining / NewEntryHighlightDuration;
            _background.color = Color.Lerp(_baseBgColor, NewEntryFlashColor, t * t);
        }

        private void BindHeaderOrBanner(CombatLogCompactRowModel model, float availableRowWidth, float textScale, float backgroundOpacityScale)
        {
            var isBanner = model.Kind == CombatLogRowKind.BattleBanner;
            var minHeaderHeight = Mathf.Round((isBanner ? BannerHeight : TurnDividerHeight) * textScale);

            _accentBar.gameObject.SetActive(false);
            _subRowConnectorV.gameObject.SetActive(false);
            _subRowConnectorH.gameObject.SetActive(false);
            _contentRow.gameObject.SetActive(false);
            _newEntryHighlightRemaining = 0f;

            _background.enabled = true;
            _background.raycastTarget = !isBanner && !string.IsNullOrEmpty(_turnGroupKey) && _onTurnDividerTapped != null;
            var rawBg = isBanner
                ? BannerBgColor
                : (model.Owner == CombatLogRowOwner.Player
                    ? PlayerDividerBgColor
                    : (model.Owner == CombatLogRowOwner.Opponent ? OpponentDividerBgColor : NeutralDividerBgColor));
            var opacityMul = Mathf.Clamp(backgroundOpacityScale, 0.4f, 1.5f);
            _baseBgColor = new Color(rawBg.r, rawBg.g, rawBg.b, Mathf.Clamp(rawBg.a * opacityMul, 0.18f, 0.96f));
            _background.color = _baseBgColor;

            _dividerLabel.gameObject.SetActive(true);
            var dividerText = !isBanner && model.IsTurnCollapsed && !string.IsNullOrEmpty(model.CollapsedSummaryText)
                ? model.CollapsedSummaryText
                : model.PrimaryText;
            _dividerLabel.text = dividerText;
            _dividerLabel.fontStyle = FontStyles.Bold;
            var maxDividerW = Mathf.Max(120f, availableRowWidth - 42f);
            var dividerPrefW = MeasureLabelWidth(_dividerLabel, dividerText);
            if (dividerPrefW > maxDividerW)
            {
                _dividerLabel.textWrappingMode = TextWrappingModes.Normal;
                _dividerLabel.overflowMode = TextOverflowModes.Overflow;
                var wrappedH = MeasureWrappedHeight(_dividerLabel, dividerText, maxDividerW, Mathf.Round(20f * textScale));
                RowHeight = Mathf.Max(minHeaderHeight, Mathf.Ceil(wrappedH + 8f));
                IsMultiLine = true;
            }
            else
            {
                _dividerLabel.textWrappingMode = TextWrappingModes.NoWrap;
                _dividerLabel.overflowMode = TextOverflowModes.Overflow;
                RowHeight = minHeaderHeight;
                IsMultiLine = false;
            }
            _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, RowHeight);
            var labelColor = isBanner
                ? CombatLogCompactRowModel.NeutralAccentColor
                : (model.Owner == CombatLogRowOwner.Player
                    ? new Color(.45f, .84f, 1f, 1f)
                    : (model.Owner == CombatLogRowOwner.Opponent
                        ? new Color(1f, .61f, .57f, 1f)
                        : CombatLogCompactRowModel.NeutralAccentColor));
            _dividerLabel.color = labelColor;
            var ruleColor = new Color(labelColor.r, labelColor.g, labelColor.b, .8f);
            // Reserve room for the chevron and long localized turn titles.
            float gap = Mathf.Ceil(dividerPrefW / 2f) + 9f;
            bool showRules = !isBanner && !model.IsTurnCollapsed && availableRowWidth / 2f - gap > 34f;
            _dividerLeftLine.gameObject.SetActive(showRules);
            _dividerRightLine.gameObject.SetActive(showRules);
            if (showRules)
            {
                _dividerLeftLine.offsetMax = new Vector2(-gap - 3f, 1f);
                _dividerRightLine.offsetMin = new Vector2(gap - 3f, -1f);
                _dividerRightLine.offsetMax = new Vector2(-28f, 1f);
                _dividerLeftLine.GetComponent<Image>().color = ruleColor;
                _dividerRightLine.GetComponent<Image>().color = ruleColor;
            }

            if (_turnCollapseChevron != null)
            {
                var showChevron = !isBanner && !string.IsNullOrEmpty(_turnGroupKey);
                _turnCollapseChevron.gameObject.SetActive(showChevron);
                if (showChevron)
                {
                    _turnCollapseChevron.color = new Color(labelColor.r, labelColor.g, labelColor.b, 1f);
                    // 0° = pointing down (expanded ▾), +90° CCW = pointing right (collapsed ▸)
                    _turnCollapseChevronRect.localRotation = Quaternion.Euler(0f, 0f, model.IsTurnCollapsed ? 90f : 0f);
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            _pointerDownPos = eventData.position;
            _pointerDownAt = Time.unscaledTime;
            _trackingTap = true;

            if (_rowKind != CombatLogRowKind.Normal || !_hasHoldPreview || _holdTarget == null) return;
            var entry = _customHoldPreviewEntry;
            if (entry == null && _historySource != null)
            {
                _historySource.TryGetCombatLogAttackPreview(_sourceIndex, out entry);
            }

            if (entry != null && entry.HasHoldPreview)
            {
                _holdTarget.BeginEntryHold(entry, eventData, SetHeldHighlight);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            var wasTracking = _trackingTap;
            _trackingTap = false;
            if (_holdTarget != null) _holdTarget.OnPointerUp(eventData);
            if (!wasTracking || eventData == null || eventData.button != PointerEventData.InputButton.Left) return;

            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10;
            if ((eventData.position - _pointerDownPos).sqrMagnitude > threshold * threshold) return;

            if (_rowKind == CombatLogRowKind.TurnDivider && !string.IsNullOrEmpty(_turnGroupKey))
            {
                _onTurnDividerTapped?.Invoke(_turnGroupKey);
                return;
            }

            if (_rowKind == CombatLogRowKind.Normal &&
                _locateRuntimeIds.Count > 0 &&
                Time.unscaledTime - _pointerDownAt < CombatLogHoldTarget.HoldSeconds)
            {
                _onRowTapped?.Invoke(_locateRuntimeIds);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _trackingTap = false;
            if (_holdTarget != null) _holdTarget.OnPointerExit(eventData);
        }

        private void SetHeldHighlight(bool held)
        {
            _isHeld = held;
            if (_background != null && _background.enabled)
                _background.color = _isHeld ? PressedBgColor : _baseBgColor;
        }

        private static InlineBadgeView CreateInlineBadge(string name, Transform parent, TMP_FontAsset font, int layer)
        {
            var badgeGo = MakeChild(name, parent, layer, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var root = (RectTransform)badgeGo.transform;
            root.sizeDelta = new Vector2(36f, 22f);
            var bg = badgeGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(bg, CombatLogPixels.Badge);
            bg.color = BadgeBgColor;
            bg.raycastTarget = false;
            var layout = badgeGo.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 1, 1);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var rootLayout = badgeGo.GetComponent<LayoutElement>();
            rootLayout.preferredHeight = 22f;

            var skullGo = MakeChild("SkullIcon", root, layer, typeof(Image), typeof(LayoutElement));
            var skullIcon = skullGo.GetComponent<Image>();
            skullIcon.sprite = LoadIconSprite(CombatLogRowIcon.Skull);
            skullIcon.preserveAspect = true;
            skullIcon.raycastTarget = false;
            var skullLayout = skullGo.GetComponent<LayoutElement>();
            skullLayout.minWidth = 17f;
            skullLayout.preferredWidth = 17f;
            skullLayout.preferredHeight = 17f;
            skullGo.SetActive(false);

            var textGo = MakeChild("BadgeText", root, layer, typeof(TextMeshProUGUI), typeof(LayoutElement));
            var label = textGo.GetComponent<TMP_Text>();
            ConfigureLabel(label, font, 14.5f, TextAlignmentOptions.Midline, false);
            label.fontStyle = FontStyles.Bold;
            label.overflowMode = TextOverflowModes.Overflow;
            var labelLayout = textGo.GetComponent<LayoutElement>();
            labelLayout.preferredHeight = 20f;

            badgeGo.SetActive(false);
            return new InlineBadgeView(root, rootLayout, skullIcon, label, labelLayout, font, layer);
        }

        private static void ConfigureFlowChild(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
        }

        private static float MeasureLabelWidth(TMP_Text label, string text)
        {
            if (label == null || string.IsNullOrEmpty(text)) return 0f;
            var measured = label.GetPreferredValues(text).x;
            if (measured > 1f) return Mathf.Ceil(measured) + 4f;
            var plainLen = StripRichTextTagsLength(text);
            var fallback = plainLen * Mathf.Max(8f, label.fontSize * 0.62f);
            return Mathf.Ceil(fallback) + 2f;
        }

        private static float MeasureWrappedHeight(TMP_Text label, string text, float maxWidth, float minLineHeight)
        {
            if (label == null || string.IsNullOrEmpty(text)) return minLineHeight;
            var measured = label.GetPreferredValues(text, maxWidth, Mathf.Infinity).y;
            var singleW = MeasureLabelWidth(label, text);
            var estLines = Mathf.Max(1, Mathf.CeilToInt(singleW / Mathf.Max(40f, maxWidth)));
            var fallbackH = estLines * minLineHeight;
            return Mathf.Max(minLineHeight, Mathf.Ceil(Mathf.Max(measured, fallbackH)));
        }

        private static int StripRichTextTagsLength(string text)
        {
            var len = 0;
            var inTag = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '<') { inTag = true; continue; }
                if (c == '>') { inTag = false; continue; }
                if (!inTag) len++;
            }

            return len;
        }

        private RectTransform CreateDividerLine(string name, int layer, float xMin, float xMax)
        {
            var go = MakeChild(name, _rect, layer, typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(xMin, .5f);
            rect.anchorMax = new Vector2(xMax, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(6f, -.75f);
            rect.offsetMax = new Vector2(-6f, .75f);
            var img = go.GetComponent<Image>();
            img.color = DividerLineColor;
            img.raycastTarget = false;
            return rect;
        }

        private static GameObject MakeChild(string name, Transform parent, int layer, params Type[] components)
        {
            var types = new Type[components.Length + 2];
            types[0] = typeof(RectTransform);
            types[1] = typeof(CanvasRenderer);
            Array.Copy(components, 0, types, 2, components.Length);
            var go = new GameObject(name, types);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void ConfigureLabel(TMP_Text label, TMP_FontAsset font, float size, TextAlignmentOptions alignment, bool autoSize)
        {
            if (font != null) label.font = font;
            label.fontSize = size;
            label.enableAutoSizing = autoSize;
            if (autoSize)
            {
                label.fontSizeMin = 12.5f;
                label.fontSizeMax = size;
            }

            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = true;
            label.raycastTarget = false;
        }

        private static Color ResolveAccentColor(CombatLogRowOwner owner)
        {
            return owner switch
            {
                CombatLogRowOwner.Player => CombatLogCompactRowModel.PlayerAccentColor,
                CombatLogRowOwner.Opponent => CombatLogCompactRowModel.OpponentAccentColor,
                _ => CombatLogCompactRowModel.NeutralAccentColor
            };
        }

        public static Sprite LoadIconSprite(CombatLogRowIcon icon)
        {
            if (icon == CombatLogRowIcon.None) return null;
            if (s_iconCache.TryGetValue(icon, out var cached) && cached != null) return cached;

            var pixelIcon = CombatLogPixels.CreateIcon(icon);
            if (pixelIcon != null) return s_iconCache[icon] = pixelIcon;

            var path = icon switch
            {
                CombatLogRowIcon.Damage => "Project333/UI/CombatLog/DamageBurst",
                CombatLogRowIcon.Status => "Project333/UI/CombatLog/IconStatus",
                CombatLogRowIcon.Draw => "Project333/UI/CombatLog/IconDraw",
                CombatLogRowIcon.Buff => "Project333/UI/CombatLog/IconBuff",
                CombatLogRowIcon.Shield => "Project333/BattleUI/StatIcons/PhysicalDefense",
                CombatLogRowIcon.ResourceMana => "Project333/BattleUI/ResourceIcons/Mana",
                CombatLogRowIcon.ResourceQi => "Project333/BattleUI/ResourceIcons/Qi",
                CombatLogRowIcon.ResourcePower => "Project333/BattleUI/ResourceIcons/Power",
                CombatLogRowIcon.ResourceGold => AccountWalletView.GoldResourcePath,
                _ => null
            };
            if (string.IsNullOrEmpty(path)) return null;

            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                }
            }

            if (sprite != null) s_iconCache[icon] = sprite;
            return sprite;
        }

        private sealed class InlineBadgeView
        {
            private sealed class ExtraSegmentView
            {
                public GameObject Root;
                public LayoutElement RootLayout;
                public Image Icon;
                public TMP_Text Label;
                public LayoutElement LabelLayout;
            }

            private readonly RectTransform _root;
            private readonly LayoutElement _rootLayout;
            private readonly Image _skullIcon;
            private readonly Image _badgeBackground;
            private readonly TMP_Text _label;
            private readonly LayoutElement _labelLayout;
            private readonly int _layer;
            private TMP_FontAsset _font;
            private float _fontSize = 14.5f;
            private readonly List<ExtraSegmentView> _extraViews = new List<ExtraSegmentView>();

            public InlineBadgeView(
                RectTransform root,
                LayoutElement rootLayout,
                Image skullIcon,
                TMP_Text label,
                LayoutElement labelLayout,
                TMP_FontAsset font,
                int layer)
            {
                _root = root;
                _badgeBackground = root.GetComponent<Image>();
                _rootLayout = rootLayout;
                _skullIcon = skullIcon;
                _label = label;
                _labelLayout = labelLayout;
                _font = font;
                _layer = layer;
            }

            public RectTransform Root => _root;

            public void SetFont(TMP_FontAsset font)
            {
                if (font == null) return;
                _font = font;
                if (_label != null && _label.font != font) _label.font = font;
                for (var i = 0; i < _extraViews.Count; i++)
                {
                    if (_extraViews[i].Label != null && _extraViews[i].Label.font != font)
                        _extraViews[i].Label.font = font;
                }
            }

            public void SetFontSize(float fontSize)
            {
                _fontSize = fontSize;
                if (_label != null) _label.fontSize = fontSize;
                for (var i = 0; i < _extraViews.Count; i++)
                {
                    if (_extraViews[i].Label != null)
                        _extraViews[i].Label.fontSize = fontSize;
                }
            }

            private static Color BadgeStyle(string text, CombatLogRowIcon icon, ref Color ink)
            {
                if (icon is CombatLogRowIcon.ResourceMana or CombatLogRowIcon.ResourceQi or
                    CombatLogRowIcon.ResourcePower or CombatLogRowIcon.ResourceGold)
                {
                    if (string.IsNullOrEmpty(text) || text[0] != '+') return BadgeBgColor;
                    ink = new Color(1f, .87f, .43f);
                    return new Color(.32f, .21f, .04f, .94f);
                }
                if (ink == CombatLogCompactRowModel.DefenseBadgeColor)
                    return new Color(.05f, .22f, .42f, .94f);
                if (ink == CombatLogCompactRowModel.HealBadgeColor)
                    return new Color(.035f, .26f, .16f, .94f);
                if (icon == CombatLogRowIcon.Skull || ink == CombatLogCompactRowModel.DamageSummaryColor ||
                    (!string.IsNullOrEmpty(text) && text[0] == '-'))
                {
                    ink = CombatLogCompactRowModel.DamageSummaryColor;
                    return new Color(.35f, .055f, .09f, .94f);
                }
                return BadgeBgColor;
            }

            public float Bind(string text, Color color, CombatLogRowIcon icon, IReadOnlyList<CombatLogBadgeSegment> extraSegments = null, float badgeHeight = 22f)
            {
                var hasText = !string.IsNullOrEmpty(text);
                var iconSprite = LoadIconSprite(icon);
                var showIcon = iconSprite != null;
                var extraCount = extraSegments != null ? extraSegments.Count : 0;
                var show = hasText || showIcon || extraCount > 0;
                _root.gameObject.SetActive(show);
                if (!show)
                {
                    DeactivateExtras(0);
                    return 0f;
                }

                _badgeBackground.color = BadgeStyle(text, icon, ref color);
                _skullIcon.gameObject.SetActive(showIcon);
                if (showIcon)
                {
                    _skullIcon.sprite = iconSprite;
                }

                _label.gameObject.SetActive(hasText);
                var textW = 0f;
                if (hasText)
                {
                    _label.text = text;
                    _label.color = color;
                    _label.alignment = showIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
                    var measured = _label.GetPreferredValues(text).x;
                    textW = measured > 1f
                        ? Mathf.Ceil(measured) + 2f
                        : Mathf.Ceil(text.Length * Mathf.Max(6.5f, _fontSize * 0.52f)) + 2f;
                    _labelLayout.minWidth = textW;
                    _labelLayout.preferredWidth = textW;
                }

                var iconW = showIcon ? 17f : 0f;
                var activeDirectChildren = (showIcon ? 1 : 0) + (hasText ? 1 : 0);
                var contentW = iconW + textW;

                for (var i = 0; i < extraCount; i++)
                {
                    var seg = extraSegments[i];
                    var segView = GetOrCreateExtraView(i);
                    var segSprite = LoadIconSprite(seg.Icon);
                    var segHasIcon = segSprite != null;
                    var segHasText = !string.IsNullOrEmpty(seg.Text);
                    if (!segHasIcon && !segHasText)
                    {
                        segView.Root.SetActive(false);
                        continue;
                    }

                    segView.Root.SetActive(true);
                    segView.Icon.gameObject.SetActive(segHasIcon);
                    if (segHasIcon) segView.Icon.sprite = segSprite;

                    segView.Label.gameObject.SetActive(segHasText);
                    var segTextW = 0f;
                    if (segHasText)
                    {
                        segView.Label.text = seg.Text;
                        var ink = seg.Color;
                        BadgeStyle(seg.Text, seg.Icon, ref ink);
                        segView.Label.color = ink;
                        segView.Label.alignment = segHasIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
                        var measured = segView.Label.GetPreferredValues(seg.Text).x;
                        segTextW = measured > 1f
                            ? Mathf.Ceil(measured) + 2f
                            : Mathf.Ceil(seg.Text.Length * Mathf.Max(6.5f, _fontSize * 0.52f)) + 2f;
                        segView.LabelLayout.minWidth = segTextW;
                        segView.LabelLayout.preferredWidth = segTextW;
                    }

                    var segW = (segHasIcon ? 16f : 0f) + (segHasIcon && segHasText ? 1.5f : 0f) + segTextW;
                    segView.RootLayout.minWidth = segW;
                    segView.RootLayout.preferredWidth = segW;
                    activeDirectChildren++;
                    contentW += segW;
                }

                DeactivateExtras(extraCount);

                var gapsW = Mathf.Max(0, activeDirectChildren - 1) * 2f;
                var maxW = extraCount > 0 ? 240f : 152f;
                var totalW = Mathf.Clamp(12f + contentW + gapsW, 26f, maxW);
                _rootLayout.minWidth = totalW;
                _rootLayout.preferredWidth = totalW;
                _root.sizeDelta = new Vector2(totalW, badgeHeight);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
                return totalW;
            }

            private ExtraSegmentView GetOrCreateExtraView(int index)
            {
                while (_extraViews.Count <= index)
                {
                    var segGo = MakeChild($"ExtraSegment_{_extraViews.Count}", _root, _layer, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                    var segLayout = segGo.GetComponent<HorizontalLayoutGroup>();
                    segLayout.spacing = 1.5f;
                    segLayout.childAlignment = TextAnchor.MiddleCenter;
                    segLayout.childControlWidth = true;
                    segLayout.childControlHeight = true;
                    segLayout.childForceExpandWidth = false;
                    segLayout.childForceExpandHeight = false;
                    var segRootLayout = segGo.GetComponent<LayoutElement>();
                    segRootLayout.preferredHeight = 20f;

                    var iconGo = MakeChild("SegmentIcon", segGo.transform, _layer, typeof(Image), typeof(LayoutElement));
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    var iconLayout = iconGo.GetComponent<LayoutElement>();
                    iconLayout.minWidth = 16f;
                    iconLayout.preferredWidth = 16f;
                    iconLayout.preferredHeight = 16f;

                    var textGo = MakeChild("SegmentText", segGo.transform, _layer, typeof(TextMeshProUGUI), typeof(LayoutElement));
                    var label = textGo.GetComponent<TMP_Text>();
                    ConfigureLabel(label, _font, _fontSize, TextAlignmentOptions.Midline, false);
                    label.overflowMode = TextOverflowModes.Overflow;
                    var labelLayout = textGo.GetComponent<LayoutElement>();
                    labelLayout.preferredHeight = 20f;

                    _extraViews.Add(new ExtraSegmentView
                    {
                        Root = segGo,
                        RootLayout = segRootLayout,
                        Icon = iconImg,
                        Label = label,
                        LabelLayout = labelLayout
                    });
                }

                return _extraViews[index];
            }

            private void DeactivateExtras(int startIndex)
            {
                for (var i = startIndex; i < _extraViews.Count; i++)
                {
                    _extraViews[i].Root.SetActive(false);
                }
            }
        }
    }
}
